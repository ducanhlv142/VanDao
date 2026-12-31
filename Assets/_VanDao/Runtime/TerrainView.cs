using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Where the ground listens, the steps that have to be trodden there, and a land let go. Reads all of it and changes nothing.</summary>
    public sealed partial class StageView
    {
        static readonly Color StepGold = new Color(1, 0.90f, 0.62f), RockOrange = new Color(1, 0.70f, 0.30f), RingWhite = new Color(1, 0.97f, 0.88f), TideLight = new Color(0.84f, 0.96f, 0.96f), TollGold = new Color(0.96f, 0.83f, 0.46f), OwedRed = new Color(0.86f, 0.52f, 0.50f), DarkViolet = new Color(0.58f, 0.52f, 0.86f);
        readonly List<SpriteRenderer> landThings = new List<SpriteRenderer>();
        readonly List<LineRenderer> landRings = new List<LineRenderer>();
        Transform landRoot, landFx;
        int landUsed, landRingUsed;
        float landLift, landAir;

        void MakeTerrain(Transform people, Transform fx) { landRoot = people; landFx = fx; }

        SpriteRenderer LandThing(string picture, Vector2 at, int order, bool lit = true)
        {
            if (landUsed == landThings.Count) landThings.Add(bank.Make(picture, landRoot, 0));
            SpriteRenderer r = landThings[landUsed++];
            r.sharedMaterial = lit ? bank.lit : bank.unlit;
            r.color = Color.white;
            Put(r, picture, at, order);
            return r;
        }

        void LandRing(Vector2 at, float r, float width, Color c, float share = 1)
        {
            if (landRingUsed == landRings.Count) landRings.Add(Lines.Make("Land ring", landFx, bank.flat, DangerEdgeOrder, true));
            Lines.Ellipse(landRings[landRingUsed++], at, r, r, width, c, Mathf.Clamp(share, 0.03f, 1));
        }

        void ShowTerrain(World w, float dt)
        {
            landUsed = landRingUsed = 0;
            landLift = snap ? w.Lifted ? 0.7f : 0 : Mathf.MoveTowards(landLift, w.Lifted ? 0.7f + 0.06f * Mathf.Sin(time * 5) : 0, dt * (w.Lifted ? 4 : 6));
            ShowStele(w);
            ShowArenaSpot(w);
            ShowHome(w, dt);
            ShowAngling(w, dt);
            ShowFame(w);
            ShowTent(w);
            if (w.Terrain != null && !w.OnRiver)
            {
                if (w.InLand) { ShowLies(w, dt); ShowHillThings(w); }
                if (w.InLand) foreach (Fellow f in w.Fellows) if (f.Last == "dead" && f.Fell == w.Place) { Vector2 at = w.CampSpotIn(f.Fell, f.FellAt).ToUnity(); if (Vector2.Distance(at, playerAt) < 18) LandThing("fellow_cairn", at, OrderAt(at.y)); }
                if (w.Tread != null && w.Tread.Land == w.Place) ShowTread(w, w.Tread, dt);
                foreach (LandWork k in w.LandWorks) if (w.TimeMs >= k.StartMs) ShowLandWork(w, k, dt);
            }
            for (int i = landUsed; i < landThings.Count; i++) landThings[i].enabled = false;
            for (int i = landRingUsed; i < landRings.Count; i++) landRings[i].enabled = false;
        }

        // ---- what lies there ----

        void ShowLies(World w, float dt)
        {
            if (!w.KnowsBorrowing) return; // nobody sees it who has not been shown how to look
            for (int i = 0; i < World.LiesInLand; i++)
            {
                Vector2 at = w.LieSpot(w.Place, "lie." + i).ToUnity();
                if (Vector2.Distance(at, playerAt) > 16) continue;
                bool owed = w.LandsOwed.ContainsKey(w.Place), breathes = w.BreathesHere && w.BreathLie == i;
                LandThing("land_lie", at, StainOrder + 1).color = owed ? OwedRed : Color.white;
                if (!breathes) continue;
                float beat = time * 0.28f % 1; // slow, like somebody asleep
                LandRing(at, 0.5f + 1.7f * beat, 0.05f, new Color(StepGold.r, StepGold.g, StepGold.b, 0.8f * (1 - beat)));
                if (dt <= 0) continue;
                for (landAir += dt * 7; landAir > 1; landAir--) bits.Spawn(Bit.Gold, at + new Vector2(bits.Range(-1.1f, 1.1f), bits.Range(-0.6f, 0.6f)), new Vector2(0, 0.6f), 1.3f, 0.08f);
            }
        }

        void ShowHillThings(World w)
        {
            string end = w.HillEnd;
            void Stands(string spot, string picture, bool flat = false)
            {
                Vector2 at = w.LieSpot(w.Place, spot).ToUnity();
                if (Vector2.Distance(at, playerAt) < 18) LandThing(picture, at, flat ? StainOrder + 1 : OrderAt(at.y));
            }
            if (w.AtPlain) Stands(World.MoundSpot, end == "lifted" ? "land_hamlet" : "land_mound");
            else if (w.InTown) Stands(World.StoneSpot, "land_stone");
            else if (w.AtMount) { if (end == "lifted") Stands(World.HollowSpot, "land_mound"); else Stands(World.HollowSpot, "land_hollow", true); }
        }

        // ---- the steps ----

        void ShowTread(World w, Treading t, float dt)
        {
            TerrainDef d = w.Terrain;
            long now = w.TimeMs;
            Vector2 middle = t.Middle.ToUnity();
            bool dark = t.Land == Place.Nether, showing = t.Showing(now);
            int shown = showing ? (int)((now - t.BeganMs) / d.ShowMs) : -1;
            for (int i = 0; i < t.Steps.Count; i++)
            {
                bool next = showing ? i == shown : i == t.Next && !dark, done = i < t.Next;
                SpriteRenderer r = LandThing(done ? "land_step_done" : next ? "land_step_next" : "land_step", w.StepAt(t, i).ToUnity(), StainOrder + (next ? 3 : 2), false);
                if (!done && !next) r.color = new Color(1, 1, 1, i == t.Next + 1 && !dark ? 0.75f : 0.45f);
            }
            if (showing || t.Next >= t.Steps.Count) return;
            Vector2 goal = w.StepAt(t, t.Next).ToUnity();
            switch (t.Land)
            {
                case Place.Sky: // it does not wait: the ring is what is left of it
                    LandRing(goal, d.StepRadius + 0.12f, 0.06f, StepGold, 1 - Mathf.Clamp01((now - t.StepMs) / (float)d.SkyStepMs));
                    break;
                case Place.Town: // be there when the ring closes, that is when it tolls
                {
                    float left = Mathf.Clamp01((t.BellMs - now) / (float)d.BellMs);
                    LandRing(goal, d.StepRadius + 1.3f * left, 0.05f, left < 0.2f ? RingWhite : TollGold);
                    LandThing("land_bell", middle + new Vector2(0.12f * Mathf.Sin(left * Mathf.PI * 2), 2.3f), WeatherOrder - 1, false);
                    break;
                }
                case Place.Coast:
                    if (t.RingMs < 0) { LandRing(middle, 0.35f + 0.05f * Mathf.Sin(time * 9), 0.05f, TideLight); break; }
                    LandRing(middle, (now - t.RingMs) / 1000f * d.RingSpeed + 0.02f, 0.10f, TideLight);
                    break;
                case Place.Mount:
                    foreach (var (at, fallMs) in t.Rocks)
                    {
                        float left = Mathf.Clamp01((fallMs - now) / (float)d.RockFallMs);
                        Vector2 p = at.ToUnity();
                        LandRing(p, d.RockRadius, left < 0.3f ? 0.075f : 0.05f, left < 0.3f ? RingWhite : RockOrange);
                        if (left < 0.6f) LandThing("land_rock", p + new Vector2(0, 7 * left), OrderAt(p.y) + 1);
                    }
                    break;
            }
            if (dt > 0 && bits.Range(0, 1) < 0.2f) bits.Spawn(Bit.Qi, middle + new Vector2(bits.Range(-0.8f, 0.8f), bits.Range(-0.3f, 0.3f)), new Vector2(0, 0.7f), 0.8f, 0.08f);
        }

        // ---- a land let go ----

        void ShowLandWork(World w, LandWork k, float dt)
        {
            Vector2 at = k.At.ToUnity(), way = k.Way.ToUnity(), across = new Vector2(-way.y, way.x);
            float since = (w.TimeMs - k.StartMs) / 1000f, after = (w.TimeMs - k.StrikeMs) / 1000f, ready = k.StrikeMs > k.StartMs ? Mathf.Clamp01((w.TimeMs - k.StartMs) / (float)(k.StrikeMs - k.StartMs)) : 1;
            float going = Mathf.Clamp01((k.GoneMs - w.TimeMs) / 350f);
            switch (k.Land)
            {
                case Place.Plain:
                    for (int row = 0; row < 3; row++)
                    {
                        float front = since * World.GrassSpeed - row * 0.6f;
                        if (front < 0) continue;
                        for (int i = -2; i <= 2; i++)
                        {
                            Vector2 p = at + way * front + across * ((i + row * 0.4f) * World.GrassHalf / 2.4f);
                            LandThing("land_grass", p + new Vector2(0, -0.08f * row), OrderAt(p.y)).color = new Color(1, 1, 1, (1 - row * 0.3f) * going);
                            if (row == 0 && dt > 0 && bits.Range(0, 1) < 0.3f) bits.Spawn(Bit.Mist, p, new Vector2(bits.Range(-0.5f, 0.5f), 0.9f), 0.4f, 0.14f);
                        }
                    }
                    break;
                case Place.Coast:
                    if (after < 0) { LandRing(at, k.Reach, 0.05f, TideLight); LandRing(at, k.Reach * (1 - ready) + 0.05f, 0.05f, new Color(0.54f, 0.80f, 0.84f)); }
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3 + since * 1.1f, r = after < 0 ? k.Reach * Mathf.Lerp(0.95f, 0.22f, ready * ready) : k.Reach * Mathf.Lerp(0.22f, 1, Mathf.Clamp01(after / 0.45f));
                        Vector2 p = at + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.8f);
                        SpriteRenderer s = LandThing("land_wave", p, OrderAt(p.y));
                        s.flipX = p.x > at.x == after < 0;
                        s.color = new Color(1, 1, 1, going);
                    }
                    break;
                case Place.Town:
                    for (int n = 0; n < 3; n++)
                    {
                        float age = since - n * World.TollMs / 1000f;
                        if (age < 0 || age > 0.65f) continue;
                        LandRing(playerAt, k.Reach * Mathf.Sqrt(age / 0.65f) + 0.05f, 0.11f * (1 - age), new Color(TollGold.r, TollGold.g, TollGold.b, 1 - age / 0.75f));
                    }
                    LandThing("land_bell", playerAt + new Vector2(0.1f * Mathf.Sin(since * 9), 2.4f), WeatherOrder - 1, false).color = new Color(1, 1, 1, going);
                    break;
                case Place.Mount:
                    if (after < 0) { LandRing(at, k.Reach, 0.06f, ready > 0.6f ? RingWhite : RockOrange); LandRing(at, k.Reach * ready + 0.05f, 0.05f, RockOrange); }
                    LandThing("land_hill", at + new Vector2(0, -0.8f + 9 * (1 - ready * ready)), OrderAt(at.y - 0.8f)).color = new Color(1, 1, 1, after < 0 ? Mathf.Clamp01(ready * 3) : going);
                    break;
                case Place.Sky:
                    if (after < 0 || after > 0.4f) break;
                    LandThing("land_bolt", at, WeatherOrder, false).color = new Color(1, 1, 1, 1 - after / 0.4f);
                    break;
                case Place.Nether:
                {
                    float open = Mathf.Clamp01(since / 0.4f);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * Mathf.PI / 3 + time * 0.15f, r = i == 6 ? 0 : k.Reach * 0.58f * open;
                        LandThing("land_night", at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, StainOrder + 4, false).color = new Color(1, 1, 1, 0.8f * open * going);
                    }
                    LandRing(at, k.Reach * open + 0.05f, 0.04f, new Color(DarkViolet.r, DarkViolet.g, DarkViolet.b, 0.7f * going));
                    break;
                }
            }
        }

        static Color LandLight(string key) => key == "plain" ? new Color(0.68f, 0.86f, 0.46f) : key == "coast" ? TideLight : key == "town" ? TollGold : key == "mount" ? new Color(0.76f, 0.72f, 0.84f) : key == "sky" ? new Color(0.72f, 0.86f, 1) : DarkViolet;

        void LandEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity(), body = at + Vector2.up * Body;
            switch (e.Kind)
            {
                case EventKind.LieFound: Wave(at, 2.2f, LandLight(e.Tag)); bits.Burst(Bit.Qi, 16, at + Vector2.up * 0.2f, 1.6f, 1, 0.1f); break;
                case EventKind.TreadBegan: Wave(at, 3, StepGold); break;
                case EventKind.TreadStep: Wave(at, 0.9f, StepGold); bits.Burst(Bit.Gold, 7, at + Vector2.up * 0.1f, 1.2f, 0.5f, 0.09f); break;
                case EventKind.TreadFault: bits.Burst(Bit.Shade, 8, at + Vector2.up * 0.2f, 1.4f, 0.5f, 0.2f); shake = Mathf.Max(shake, 0.05f); break;
                case EventKind.TreadBroken: bits.Burst(Bit.Shade, 18, at + Vector2.up * 0.2f, 2, 0.8f, 0.26f); shake = Mathf.Max(shake, 0.07f); break;
                case EventKind.TreadRockFell: bits.Burst(Bit.Mist, 12, at + Vector2.up * 0.1f, 2.4f, 0.5f, 0.2f); shake = Mathf.Max(shake, 0.05f); break;
                case EventKind.LandLent: case EventKind.LandRepaid: Wave(at, 4, e.Tag == "again" ? StepGold : LandLight(e.Tag)); bits.Burst(Bit.Gold, 26, body, 2.2f, 1, 0.12f); break;
                case EventKind.LandLoosed: Wave(SelfAt(w), 1.8f, LandLight(e.Tag)); shake = Mathf.Max(shake, 0.05f); break;
                case EventKind.LandStruck:
                    if (e.Tag == "mount") { bits.Burst(Bit.Mist, 34, at + Vector2.up * 0.1f, 4.5f, 0.8f, 0.34f); Wave(at, 4, LandLight(e.Tag)); Hit(0.06f, 0.24f); }
                    else if (e.Tag == "sky") { Lightning(at); bits.Burst(Bit.Spark, 20, at + Vector2.up * 0.2f, 4, 0.5f, 0.14f); Hit(0.05f, 0.16f); }
                    else if (e.Tag == "coast") { bits.Burst(Bit.Splash, 26, at + Vector2.up * 0.1f, 4, 0.6f, 0.12f); shake = Mathf.Max(shake, 0.1f); }
                    else shake = Mathf.Max(shake, 0.06f);
                    break;
                case EventKind.LandsMixed: Wave(at, 6, GoldQi); bits.Burst(Bit.Gold, 40, body, 4, 1, 0.13f); Hit(0.05f, 0.14f); break;
                case EventKind.LandCaught: Wave(SelfAt(w), 5, LandLight(e.Tag)); bits.Burst(Bit.Gold, 34, SelfAt(w) + Vector2.up * Body, 3.4f, 0.9f, 0.13f); boltFlash = 1; Hit(0.05f, 0.14f); break;
                case EventKind.GroundStirs: Wave(at, 7, StepGold); shake = Mathf.Max(shake, 0.05f); break;
                case EventKind.GroundBreathed: Wave(at, 8, GoldQi); bits.Burst(Bit.Gold, 60, body, 4, 1.6f, 0.14f); shake = Mathf.Max(shake, 0.12f); break;
                case EventKind.CreditorSettled: Wave(at, 2.6f, e.Tag == "taken" ? OwedRed : StepGold); break;
            }
        }
    }
}
