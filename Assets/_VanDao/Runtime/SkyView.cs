using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The islands over the sea of cloud, and all that moves between them. IslePainter paints the ground, SkyGround in the rules says how far it goes.</summary>
    public sealed partial class StageView
    {
        static readonly Color CloudSky = new Color(0.93f, 0.94f, 0.98f), RiseWhite = new Color(0.90f, 0.98f, 1);
        const int SeaWide = 4, SeaHigh = 3, Banks = 16, Streaks = 40, SeaTile = 16;
        /// <summary>How much of the way of the camera the sea and the banks go along with it. The farther below, the more.</summary>
        const float SeaFollows = 0.45f, BankFollows = 0.2f, BankWide = 40, BankHigh = 27;

        struct Streak { public int Road, Leg; public float Along, Side, Age; }

        Transform heaven;
        PlainMap heavenOf;
        readonly SpriteRenderer[] sea = new SpriteRenderer[SeaWide * SeaHigh], banks = new SpriteRenderer[Banks];
        readonly Vector2[] bankAt = new Vector2[Banks];
        readonly List<SpriteRenderer> isleViews = new List<SpriteRenderer>(), moteViews = new List<SpriteRenderer>(), ringViews = new List<SpriteRenderer>(), stormViews = new List<SpriteRenderer>();
        readonly List<Texture2D> isleTextures = new List<Texture2D>();
        readonly List<LineRenderer> streamBeds = new List<LineRenderer>(), markDone = new List<LineRenderer>(), markEdge = new List<LineRenderer>();
        readonly LineRenderer[] streakLines = new LineRenderer[Streaks];
        readonly Streak[] streaks = new Streak[Streaks];
        readonly SpriteRenderer[] kiteViews = new SpriteRenderer[3];
        readonly float[] stormFlash = new float[24];
        SpriteRenderer craneView, column;
        LineRenderer skyBolt;
        float boltLeft, bankTime;

        void MakeSky(Transform fx)
        {
            heaven = new GameObject("Heaven").transform;
            heaven.SetParent(wilds, false);
            for (int i = 0; i < sea.Length; i++) sea[i] = bank.Make("ground_sky", heaven, GroundOrder);
            for (int i = 0; i < Banks; i++)
            {
                banks[i] = bank.Make("sky_cloud" + (i % 3 == 0 ? "" : "_" + i % 3), heaven, GroundOrder + 1);
                bankAt[i] = new Vector2(i * 23.7f % BankWide, i * 10.3f % BankHigh);
                banks[i].flipX = i % 2 == 1;
            }
            for (int i = 0; i < Streaks; i++) { streakLines[i] = Lines.Make("Streak", heaven, bank.flat, ArcOrder - 6, false); streakLines[i].positionCount = 2; streaks[i].Age = 9; }
            for (int i = 0; i < kiteViews.Length; i++) kiteViews[i] = bank.Make("sky_kite", heaven, ArcOrder - 2);
            craneView = bank.Make("sky_crane", heaven, ArcOrder - 1);
            skyBolt = Lines.Make("Out of the cloud", heaven, bank.flat, ArcOrder + 6, false);
            skyBolt.enabled = false;
            column = bank.Make("sky_updraft", wilds, 0, false);
            column.enabled = false;
            heaven.gameObject.SetActive(false);
        }

        void ResetSky(World w)
        {
            heaven.gameObject.SetActive(w.AtSky);
            column.enabled = w.AtPlain;
            boltLeft = 0;
            if (w.AtPlain) { Vector2 up = w.UpdraftAt.ToUnity(); column.transform.localPosition = up; column.sortingOrder = OrderAt(up.y); }
            if (!w.AtSky || heavenOf == w.LandMap) return;
            heavenOf = w.LandMap;
            foreach (Texture2D t in isleTextures) if (t != null) Destroy(t);
            isleTextures.Clear();
            List<Isle> isles = heavenOf.Sky.Isles;
            while (isleViews.Count < isles.Count) isleViews.Add(bank.Make("ground_sky", heaven, 0));
            for (int i = 0; i < isleViews.Count; i++)
            {
                if (isleViews[i].sprite != null && isleViews[i].sprite.texture.name == "isle") Destroy(isleViews[i].sprite);
                isleViews[i].enabled = false;
                isleViews[i].sprite = null;
            }
            // What hangs under the far ones lies behind the near ones.
            var far = new List<int>();
            for (int i = 0; i < isles.Count; i++) { far.Add(i); isleTextures.Add(null); }
            far.Sort((a, b) => isles[b].At.Y.CompareTo(isles[a].At.Y));
            for (int k = 0; k < far.Count; k++) isleViews[far[k]].sortingOrder = GroundOrder + 10 + k;

            List<Core.Vec2[]> roads = heavenOf.Roads;
            while (streamBeds.Count < roads.Count) streamBeds.Add(Lines.Make("Stream", heaven, bank.flat, GroundOrder + 3, false));
            for (int i = 0; i < streamBeds.Count; i++)
            {
                streamBeds[i].enabled = i < roads.Count;
                if (i >= roads.Count) continue;
                streamBeds[i].positionCount = roads[i].Length;
                for (int k = 0; k < roads[i].Length; k++) streamBeds[i].SetPosition(k, roads[i][k].ToUnity());
                streamBeds[i].startWidth = streamBeds[i].endWidth = w.Sky.StreamWide * 2;
                streamBeds[i].startColor = streamBeds[i].endColor = new Color(1, 1, 1, 0.20f);
            }
            for (int i = moteViews.Count; i < w.Motes.Count; i++) moteViews.Add(bank.Make("sky_mote", heaven, ArcOrder - 5, false));
            for (int i = 0; i < moteViews.Count; i++) moteViews[i].enabled = false;
        }

        /// <summary>One island a frame, the nearest first. Those that can be seen at once are there before the dark lifts.</summary>
        void PaintIsles(World w)
        {
            List<Isle> isles = heavenOf.Sky.Isles;
            for (;;)
            {
                int best = -1; float near = float.MaxValue;
                for (int i = 0; i < isles.Count; i++)
                {
                    if (isleTextures[i] != null) continue;
                    float d = Vector2.Distance(isles[i].At.ToUnity(), playerAt) - isles[i].Radius;
                    if (d < near) { near = d; best = i; }
                }
                if (best < 0) return;
                PixelCanvas c = IslePainter.Paint(isles[best], best, out Core.Vec2 corner);
                var t = new Texture2D(c.W, c.H, TextureFormat.RGBA32, false) { name = "isle", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var dots = new Color32[c.W * c.H];
                for (int y = 0; y < c.H; y++)
                    for (int x = 0; x < c.W; x++)
                    {
                        uint p = c.Px[(c.H - 1 - y) * c.W + x]; // a texture starts at its lower edge
                        dots[y * c.W + x] = new Color32((byte)(p >> 16), (byte)(p >> 8), (byte)p, (byte)(p >> 24));
                    }
                t.SetPixels32(dots);
                t.Apply(false, true);
                isleTextures[best] = t;
                isleViews[best].sprite = Sprite.Create(t, new Rect(0, 0, c.W, c.H), Vector2.zero, IslePainter.Ppu, 0, SpriteMeshType.FullRect);
                isleViews[best].transform.localPosition = corner.ToUnity();
                isleViews[best].enabled = true;
                if (near > 16) return;
            }
        }

        static float Dots(float v) => Mathf.Round(v * PixelScreen.PerUnit) / PixelScreen.PerUnit;

        void ShowSky(World w, float dt)
        {
            if (column.enabled) column.sprite = bank.Get("sky_updraft" + Frame(3, 7));
            if (!w.AtSky) return;
            PaintIsles(w);
            // The sea is far below: it hangs back when the picture moves, and it goes its own way.
            bankTime += dt;
            var middle = new Vector2(view.transform.position.x, view.transform.position.y);
            Vector2 shift = middle * SeaFollows + new Vector2(bankTime * 0.10f, bankTime * 0.03f);
            float left = Mathf.Floor((middle.x - 16 - shift.x) / SeaTile) * SeaTile + shift.x, low = Mathf.Floor((middle.y - 9 - shift.y) / SeaTile) * SeaTile + shift.y;
            for (int i = 0; i < sea.Length; i++) sea[i].transform.localPosition = new Vector3(Dots(left + i % SeaWide * SeaTile), Dots(low + i / SeaWide * SeaTile), 0);
            for (int i = 0; i < Banks; i++)
            {
                Vector2 at = bankAt[i] + middle * BankFollows + new Vector2(bankTime * (0.28f + 0.05f * (i % 4)), 0) - middle;
                banks[i].transform.localPosition = new Vector3(Dots(middle.x + Mathf.Repeat(at.x, BankWide) - BankWide / 2), Dots(middle.y + Mathf.Repeat(at.y, BankHigh) - BankHigh / 2), 0);
            }
            Vector2 up = new Vector2(0, RideHigh * RideHigh * 3.2f); // whoever rides is drawn this high over where the rules have them, so what they meet is too
            ShowStreams(w, dt, up);
            for (int i = 0; i < moteViews.Count; i++)
            {
                moteViews[i].enabled = i < w.Motes.Count && w.MoteHere(i);
                if (moteViews[i].enabled) moteViews[i].transform.localPosition = w.Motes[i].ToUnity() + up + new Vector2(0, 0.08f * Mathf.Sin(time * 2.4f + i));
            }
            for (int i = 0; i < kiteViews.Length; i++)
            {
                SkyKite k = i < w.Kites.Count ? w.Kites[i] : null;
                kiteViews[i].enabled = k != null && !w.HasCaught(k.Letter) && !w.SkySettled;
                if (!kiteViews[i].enabled) continue;
                bool flees = k.Phase == KitePhase.Flee, tired = k.Phase == KitePhase.Tired;
                kiteViews[i].sprite = bank.Get((int)(time * (flees ? 9 : 3) + i) % 2 == 0 ? "sky_kite" : "sky_kite_1");
                kiteViews[i].flipX = k.Way.X < 0;
                kiteViews[i].color = tired ? new Color(0.80f, 0.82f, 0.92f) : Color.white;
                kiteViews[i].transform.localPosition = k.At.ToUnity() + up + new Vector2(0, tired ? -0.12f + 0.03f * Mathf.Sin(time * 14) : 0.12f * Mathf.Sin(time * 2.1f + i * 2));
            }
            ShowStorms(w, dt, up);
            ShowRace(w, up);
        }

        string Frame(int frames, float perSecond) { int f = (int)(time * perSecond) % frames; return f == 0 ? "" : "_" + f; }

        /// <summary>Which way the wind goes is told by what it carries.</summary>
        void ShowStreams(World w, float dt, Vector2 up)
        {
            List<Core.Vec2[]> roads = heavenOf.Roads;
            float pace = 3 + w.StreamPush * 1.6f;
            for (int i = 0; i < Streaks; i++)
            {
                ref Streak s = ref streaks[i];
                s.Age += dt;
                if (s.Age > 1.1f)
                {
                    s.Age = bits.Range(0, 0.5f);
                    streakLines[i].enabled = false;
                    // Only where it can be seen.
                    for (int tries = 0; tries < 12; tries++)
                    {
                        s.Road = (int)bits.Range(0, roads.Count - 0.01f);
                        s.Leg = 1 + (int)bits.Range(0, roads[s.Road].Length - 1.01f);
                        s.Along = bits.Range(0, 1);
                        s.Side = bits.Range(-1, 1) * w.Sky.StreamWide * 0.85f;
                        if ((StreakAt(roads, s, 0) - playerAt).sqrMagnitude < 260) { streakLines[i].enabled = true; break; }
                    }
                    if (!streakLines[i].enabled) continue;
                }
                if (!streakLines[i].enabled) continue;
                Core.Vec2 a = roads[s.Road][s.Leg - 1], b = roads[s.Road][s.Leg];
                float way = w.StreamWay(s.Road) / Mathf.Max(0.1f, Core.Vec2.Distance(a, b));
                s.Along += way * pace * dt;
                float show = Mathf.Sin(Mathf.Clamp01(s.Age / 1.1f) * Mathf.PI);
                streakLines[i].SetPosition(0, StreakAt(roads, s, -way * 1.3f) + up);
                streakLines[i].SetPosition(1, StreakAt(roads, s, 0) + up);
                streakLines[i].startWidth = streakLines[i].endWidth = 0.045f;
                streakLines[i].startColor = new Color(1, 1, 1, 0);
                streakLines[i].endColor = new Color(1, 1, 1, 0.9f * show);
            }
            if (!w.InStream || dt <= 0) return;
            Core.Vec2 wind = w.WindAt(w.PlayerPos);
            if (bits.Range(0, 1) < dt * 26) bits.Spawn(Bit.Mist, playerAt + up + new Vector2(bits.Range(-0.6f, 0.6f), bits.Range(-0.3f, 1)), wind.ToUnity() * 5, 0.35f, 0.12f);
        }

        static Vector2 StreakAt(List<Core.Vec2[]> roads, in Streak s, float ahead)
        {
            Vector2 a = roads[s.Road][s.Leg - 1].ToUnity(), b = roads[s.Road][s.Leg].ToUnity(), way = (b - a).normalized;
            return Vector2.LerpUnclamped(a, b, s.Along + ahead) + new Vector2(-way.y, way.x) * s.Side;
        }

        void ShowStorms(World w, float dt, Vector2 up)
        {
            while (stormViews.Count < w.CloudCount) stormViews.Add(bank.Make("sky_storm", heaven, ArcOrder + 4));
            for (int i = 0; i < stormViews.Count; i++)
            {
                stormViews[i].enabled = i < w.CloudCount;
                if (i >= w.CloudCount) continue;
                Vector2 at = w.CloudAt(i).ToUnity();
                float flash = stormFlash[i % stormFlash.Length] = Mathf.Max(0, stormFlash[i % stormFlash.Length] - dt * 1.6f), near = Vector2.Distance(at, playerAt);
                stormViews[i].transform.localPosition = StormAt(at) + new Vector2(0, 0.06f * Mathf.Sin(time + i));
                stormViews[i].flipX = i % 2 == 1;
                // It hides nobody: the nearer, the thinner.
                Color c = Color.Lerp(Color.white, new Color(1.5f, 1.45f, 1.25f), flash);
                c.a = Mathf.Lerp(0.45f, 0.94f, Mathf.Clamp01((near - 1.5f) / 3));
                stormViews[i].color = c;
                if (dt > 0 && near < 16 && bits.Range(0, 1) < dt * 14) bits.Spawn(Bit.Qi, StormAt(at) + new Vector2(bits.Range(-2, 2), -0.8f), new Vector2(-0.4f, -5), 0.4f, 0.06f);
            }
            while (markDone.Count < w.SkyMarks.Count) { markDone.Add(Lines.Make("Mark closing", heaven, bank.flat, DangerEdgeOrder, true)); markEdge.Add(Lines.Make("Mark edge", heaven, bank.flat, DangerEdgeOrder + 1, true)); }
            for (int i = 0; i < markEdge.Count; i++)
            {
                markEdge[i].enabled = markDone[i].enabled = i < w.SkyMarks.Count;
                if (i >= w.SkyMarks.Count) continue;
                SkyMark m = w.SkyMarks[i];
                float r = w.Sky.CloudReach, rest = Mathf.Clamp01((m.StrikeMs - w.TimeMs) / (float)w.Sky.CloudWarnMs);
                Lines.Ellipse(markEdge[i], m.At.ToUnity() + up, r, r, rest < 0.3f ? 0.09f : 0.055f, rest < 0.3f ? new Color(1, 0.97f, 0.88f) : new Color(1, 0.62f, 0.20f));
                Lines.Ellipse(markDone[i], m.At.ToUnity() + up, r * (1 - rest) + 0.02f, r * (1 - rest) + 0.02f, 0.05f, new Color(1, 0.50f, 0.16f, 0.85f));
            }
            boltLeft -= dt;
            skyBolt.enabled = boltLeft > 0;
            if (skyBolt.enabled) skyBolt.startColor = skyBolt.endColor = new Color(1, 0.98f, 0.86f, Mathf.Clamp01(boltLeft / 0.12f));
        }

        static Vector2 StormAt(Vector2 at) => at + new Vector2(0, 4.2f);

        void ShowRace(World w, Vector2 up)
        {
            while (ringViews.Count < 3) ringViews.Add(bank.Make("sky_ring", heaven, ArcOrder - 4, false));
            for (int i = 0; i < ringViews.Count; i++)
            {
                int n = w.RaceRing + i;
                ringViews[i].enabled = w.Racing && n < w.RaceRings.Count;
                if (!ringViews[i].enabled) continue;
                ringViews[i].sprite = bank.Get(i == 0 ? "sky_ring" : "sky_ring_far");
                ringViews[i].transform.localPosition = w.RaceRings[n].ToUnity() + up;
                ringViews[i].color = new Color(1, 1, 1, i == 0 ? 0.85f + 0.15f * Mathf.Sin(time * 6) : 0.7f);
            }
            craneView.enabled = w.Racing;
            if (!w.Racing) return;
            Vector2 at = w.CraneAt.ToUnity() + up + new Vector2(0, 0.5f);
            float gone = at.x - craneView.transform.localPosition.x;
            if (Mathf.Abs(gone) > 0.005f) craneView.flipX = gone < 0;
            craneView.sprite = bank.Get((int)(time * 4) % 2 == 0 ? "sky_crane" : "sky_crane_1");
            craneView.transform.localPosition = at;
        }

        void SkyEvent(GameEvent e, World w)
        {
            Vector2 up = new Vector2(0, RideHigh * RideHigh * 3.2f), at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.Surged: bits.Burst(Bit.Mist, 14, at + up, 2.2f, 0.45f, 0.2f); Wave(at + up, 1.2f, RiseWhite); break;
                case EventKind.MoteTaken: bits.Burst(Bit.Qi, 12, at + up, 2, 0.5f, 0.1f); break;
                case EventKind.SkyFell: snap = true; prevPlayer = w.PlayerPos; bits.Burst(Bit.Mist, 26, at, 2.6f, 0.9f, 0.26f); shake = Mathf.Max(shake, 0.25f); break;
                case EventKind.CloudWarns: stormFlash[e.Amount % stormFlash.Length] = 1; break;
                case EventKind.CloudStruck: Strike(at + up, w); break;
                case EventKind.KiteFled: bits.Burst(Bit.Feather, 4, at + up, 1.2f, 0.6f, 0.5f); break;
                case EventKind.KiteCaught: bits.Burst(Bit.Gold, 22, at + up, 2.2f, 0.8f, 0.11f); Wave(at + up, 1.8f, GoldQi); break;
                case EventKind.RingPassed: Wave(at + up, 2, GoldQi); bits.Burst(Bit.Gold, 16, at + up, 3, 0.6f, 0.1f); break;
                case EventKind.RaceEnded: bits.Burst(Bit.Feather, 14, at + up, 2.4f, 1, 0.7f); break;
            }
        }

        void Strike(Vector2 at, World w)
        {
            Vector2 from = at + new Vector2(0.6f, 7);
            float least = float.MaxValue;
            for (int i = 0; i < w.CloudCount; i++) { Vector2 c = StormAt(w.CloudAt(i).ToUnity()); float d = (c - at).sqrMagnitude; if (d < least) { least = d; from = c + new Vector2(0, -0.6f); } }
            const int Bends = 8;
            skyBolt.positionCount = Bends;
            for (int i = 0; i < Bends; i++) { float t = i / (Bends - 1f); skyBolt.SetPosition(i, Vector2.Lerp(from, at, t) + (i == 0 || i == Bends - 1 ? Vector2.zero : new Vector2(bits.Range(-0.5f, 0.5f), bits.Range(-0.2f, 0.2f)))); }
            skyBolt.startWidth = 0.09f;
            skyBolt.endWidth = 0.17f;
            boltLeft = 0.24f;
            bits.Burst(Bit.Spark, 20, at, 4, 0.4f, 0.11f);
            boltFlash = Mathf.Max(boltFlash, 0.4f);
            shake = Mathf.Max(shake, 0.10f);
        }
    }
}
