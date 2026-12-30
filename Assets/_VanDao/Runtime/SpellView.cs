using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>What the ten spells leave in the world, the five elements round the feet, the places where a spell is understood and whoever sits there. Reads the world, changes nothing.</summary>
    public sealed partial class StageView
    {
        const int MostWorks = 26, MostWorkRings = 10, MostNeedles = 11;
        internal static readonly Color[] ElementInk = { new Color(0.52f, 0.86f, 0.46f), new Color(1, 0.52f, 0.28f), new Color(0.86f, 0.68f, 0.44f), new Color(0.90f, 0.94f, 1), new Color(0.42f, 0.72f, 1) };

        /// <summary>One thing standing on the ground of a wide land. Tall ones turn half clear when somebody is behind them.</summary>
        sealed class Seat { public SpriteRenderer View; public Vector2 At; public bool Tall; public Core.Vec2 Spot; public InsightPlace Place; public string Role; }

        readonly SpriteRenderer[] works = new SpriteRenderer[MostWorks], needles = new SpriteRenderer[MostNeedles], wheelBeads = new SpriteRenderer[5];
        readonly LineRenderer[] workRings = new LineRenderer[MostWorkRings];
        readonly Vector2[] needleFrom = new Vector2[MostNeedles], needleTo = new Vector2[MostNeedles];
        readonly List<Seat> seats = new List<Seat>();
        LineRenderer sparkReach, sparkGrasp, sparkTrail;
        SpriteRenderer insightSpark;
        Transform spellFx, spellPeople;
        PlainMap seatsOn;
        readonly Vector3[] trailAt = new Vector3[14];
        int worksShown, ringsShown;
        float needleAge = 9, spellFlow, wheelShown;

        void MakeSpells(Transform people, Transform fx)
        {
            spellFx = fx;
            spellPeople = people;
            for (int i = 0; i < MostWorks; i++) works[i] = bank.Make("spell_seed", people, 0, false);
            for (int i = 0; i < MostWorkRings; i++) workRings[i] = Lines.Make("Spell ring", fx, bank.flat, ShadowOrder + 1, true);
            for (int i = 0; i < MostNeedles; i++) needles[i] = bank.Make("spell_needle", fx, ArcOrder, false);
            for (int i = 0; i < 5; i++) { wheelBeads[i] = bank.Make("dot", fx, ShadowOrder + 4, false); wheelBeads[i].color = ElementInk[i]; }
            insightSpark = bank.Make("insight_spark", fx, WeatherOrder + 2, false);
            sparkReach = Lines.Make("Spark reach", fx, bank.flat, WeatherOrder, true);
            sparkGrasp = Lines.Make("Spark grasp", fx, bank.flat, WeatherOrder + 1, false);
            sparkTrail = Lines.Make("Spark trail", fx, bank.flat, WeatherOrder, false);
            HideSpells();
        }

        void HideSpells()
        {
            foreach (SpriteRenderer r in works) r.enabled = false;
            foreach (SpriteRenderer r in needles) r.enabled = false;
            foreach (SpriteRenderer r in wheelBeads) r.enabled = false;
            foreach (LineRenderer r in workRings) r.enabled = false;
            foreach (Seat s in seats) s.View.enabled = false;
            insightSpark.enabled = sparkReach.enabled = sparkGrasp.enabled = sparkTrail.enabled = false;
            needleAge = 9;
            wheelShown = 0;
            seatsOn = null;
        }

        static Color Inked(Color c, float a) => new Color(c.r, c.g, c.b, a);

        void SpellEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.SpellFed: Wave(at, 0.7f + 0.2f * e.Amount, ElementInk[(int)Named(e.Tag)]); break;
                case EventKind.WheelTurned:
                    Wave(at, 3.4f, Color.white);
                    for (int i = 0; i < 5; i++) bits.Burst(i == 1 ? Bit.Spark : i == 2 ? Bit.Gold : Bit.Qi, 10, at + Turn(i * Mathf.PI * 0.4f) * 0.8f + Vector2.up * 0.4f, 2.4f, 0.8f, 0.12f);
                    Hit(0.05f, 0.08f);
                    break;
                case EventKind.ElementMet: bits.Burst(e.Amount > 0 ? Bit.Gold : Bit.Mist, e.Amount > 0 ? 12 : 6, at + Vector2.up * Body, e.Amount > 0 ? 3 : 1, 0.4f, 0.11f); break;
                case EventKind.SpellRipe: Wave(at, 1.8f, GoldQi); break;
                case EventKind.SnareSprung: bits.Burst(Bit.Mist, 8, at + Vector2.up * 0.1f, 1.6f, 0.4f, 0.16f); Hit(0.03f, 0.05f); break;
                case EventKind.SnareBurned: bits.Burst(Bit.Spark, 26, at + Vector2.up * 0.4f, 3.4f, 0.6f, 0.13f); Wave(at, 1.4f, ElementInk[1]); Hit(0.05f, 0.09f); break;
                case EventKind.SaplingBreathed: if (e.Amount > 0) { Wave(at, w.Arts[Command.Sapling].Radius, Inked(ElementInk[0], 0.5f)); bits.Burst(Bit.Gold, 6, playerAt + Vector2.up * Body, 0.7f, 0.7f, 0.09f); } break;
                case EventKind.LotusQuenched: bits.Burst(Bit.Mist, 34, at + Vector2.up * 0.3f, 3.6f, 0.9f, 0.30f); Wave(at, 2, Color.white); Hit(0.06f, 0.14f); break;
                case EventKind.BirdStruck: bits.Burst(Bit.Spark, 12, at + Vector2.up * Body, 2.6f, 0.35f, 0.11f); break;
                case EventKind.PillarRose: bits.Burst(Bit.Mist, 16, at + Vector2.up * 0.1f, 2, 0.5f, 0.2f); Hit(0.03f, 0.10f); break;
                case EventKind.PillarFell: for (int i = 1; i <= 4; i++) bits.Burst(Bit.Mist, 6, Vector2.Lerp(playerAt, at, 0.4f + i * 0.15f) + Vector2.up * 0.1f, 1.6f, 0.5f, 0.2f); Hit(0.05f, 0.18f); break;
                case EventKind.BellRang: Wave(at + Vector2.up * 0.4f, w.Arts[Command.Bell].Radius, GoldQi); bits.Burst(Bit.Gold, 18, at + Vector2.up * Body, 3.4f, 0.4f, 0.11f); Hit(0.06f, 0.12f); break;
                case EventKind.MoonBroke: bits.Burst(Bit.Qi, 22, at + Vector2.up * 0.4f, 3.2f, 0.5f, 0.12f); Wave(at, 1.8f, ElementInk[4]); break;
                case EventKind.InsightFound: Wave(at, 2.2f, Inked(GoldQi, 0.8f)); break;
                case EventKind.InsightWon: Wave(at, 4, w.Insight.Places.Find(p => p.Id == e.Tag) is InsightPlace won ? ElementInk[(int)won.Element] : GoldQi); bits.Burst(Bit.Qi, 40, at + Vector2.up * Body, 3, 1.3f, 0.13f); break;
                case EventKind.TranceLost: bits.Burst(Bit.Mist, 8, at + Vector2.up * Body, 1, 0.6f, 0.16f); break;
            }
        }

        static Element Named(string tag) { for (Element e = Element.Wood; e < Element.Water; e++) if (e.ToString().ToLowerInvariant() == tag) return e; return Element.Water; }

        /// <summary>Needles are gone in a blink: only this remembers them.</summary>
        void ThrowNeedles(World w)
        {
            ArtDef a = w.Arts[Command.Needles];
            int way = w.BranchOf(Command.Needles), n = Mathf.Min(MostNeedles, way == 1 ? a.Gain + 4 : a.Gain);
            float aim = AngleOf(w.PlayerFacing), half = a.Arc * (way == 2 ? 0.25f : 0.5f) * Mathf.Deg2Rad, far = a.Range * (way == 2 ? 1.6f : 1);
            for (int i = 0; i < MostNeedles; i++)
            {
                needles[i].enabled = i < n;
                if (i >= n) continue;
                float angle = aim + (n == 1 ? 0 : Mathf.Lerp(-half, half, i / (n - 1f)));
                needleFrom[i] = playerAt + Vector2.up * 0.9f + Turn(angle) * 0.5f;
                needleTo[i] = playerAt + Vector2.up * 0.7f + Turn(angle) * far;
                needles[i].transform.localRotation = Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg);
            }
            needleAge = 0;
        }

        SpriteRenderer Work(string picture, Vector2 at, int order, Color c, bool flip = false, bool isLit = false, float turn = 0)
        {
            if (worksShown >= MostWorks) return null;
            SpriteRenderer r = works[worksShown++];
            Put(r, picture, at, order, flip);
            r.sharedMaterial = isLit ? bank.lit : bank.unlit;
            r.transform.localRotation = Quaternion.Euler(0, 0, turn);
            r.color = c;
            r.enabled = true;
            return r;
        }

        void WorkRing(Vector2 at, float r, float width, Color c, float share = 1) { if (ringsShown < MostWorkRings) Lines.Ellipse(workRings[ringsShown++], at, r, r, width, c, share); }

        void ShowSpells(World w, float dt)
        {
            if (w.Arts?.Elements == null) return;
            worksShown = ringsShown = 0;
            bool pulse = false;
            for (spellFlow += dt; spellFlow > 0.08f; spellFlow -= 0.08f) pulse = true;
            foreach (SpellWork s in w.Works) ShowWork(w, s, pulse);
            for (int i = worksShown; i < MostWorks; i++) works[i].enabled = false;
            for (int i = ringsShown; i < MostWorkRings; i++) workRings[i].enabled = false;

            if (needleAge < 9)
            {
                needleAge += dt;
                float k = needleAge / 0.16f;
                for (int i = 0; i < MostNeedles; i++) { needles[i].transform.localPosition = Vector2.Lerp(needleFrom[i], needleTo[i], k); needles[i].color = new Color(1, 1, 1, Mathf.Clamp01(3 - 2 * k)); if (k >= 1.5f) needles[i].enabled = false; }
                if (k >= 1.5f) needleAge = 9;
            }
            if (w.FoeNeedled && pulse && w.ShadeHere) bits.Spawn(Bit.Spark, w.ShadePos.ToUnity() + new Vector2(bits.Range(-0.3f, 0.3f), bits.Range(0.4f, 1.2f)), Vector2.up * 0.3f, 0.2f, 0.06f);
            ShowWheel(w, dt);
            ShowSeats(w);
            ShowTrance(w, pulse);
        }

        void ShowWork(World w, SpellWork s, bool pulse)
        {
            Vector2 at = s.Position.ToUnity();
            float age = (w.TimeMs - s.BornMs) / 1000f, left = (s.GoneMs - w.TimeMs) / 1000f, fade = left < 0.8f ? 0.35f + 0.65f * Mathf.Clamp01(left / 0.8f) : 1; // it can be seen running out
            Color ink = ElementInk[(int)World.ElementOf(s.Kind)], clear = new Color(1, 1, 1, fade);
            string beat = (int)(time * 4 + at.x) % 2 == 0 ? "" : "_1";
            switch (s.Kind)
            {
                case Command.Snare:
                    if (s.Sprung) Work("spell_vines" + beat, at, OrderAt(at.y - 0.1f), clear, false, true);
                    else { Work("spell_seed", at, OrderAt(at.y), clear, false, true); WorkRing(at, s.Radius, 0.035f, Inked(ink, (0.35f + 0.15f * Mathf.Sin(time * 4)) * fade)); }
                    break;
                case Command.Sapling:
                    Work("spell_sapling" + ((int)(time * 2) % 2 == 0 ? "" : "_1"), at, OrderAt(at.y), clear, false, true);
                    WorkRing(at, s.Radius, s.Sprung ? 0.07f : 0.035f, Inked(s.Sprung ? Color.Lerp(ink, ElementInk[4], 0.4f) : ink, 0.45f * fade));
                    if (pulse && bits.Range(0, 1) < 0.35f) bits.Spawn(Bit.Gold, at + new Vector2(bits.Range(-0.5f, 0.5f), 1.2f), new Vector2(bits.Range(-0.3f, 0.3f), -0.5f), 0.9f, 0.07f);
                    break;
                case Command.Lotus:
                    Work("spell_lotus" + ((int)(time * 7) % 2 == 0 ? "" : "_1"), at, OrderAt(at.y - 0.2f), clear);
                    WorkRing(at, s.Radius, 0.06f, Inked(ink, 0.75f * fade)); // it burns whoever cast it as well, so its edge is plain to see
                    if (pulse) bits.Spawn(Bit.Spark, at + Turn(bits.Range(0, 6.28f)) * bits.Range(0, s.Radius), Vector2.up * bits.Range(0.8f, 1.8f), 0.6f, 0.09f);
                    break;
                case Command.Crows when s.Loose:
                    Work("spell_crow" + ((int)(time * 14) % 2 == 0 ? "" : "_1"), at + Vector2.up * 0.8f, OrderAt(at.y) + 2, Color.white, s.Dir.X < 0);
                    if (pulse) bits.Spawn(Bit.Spark, at + Vector2.up * 0.8f, Vector2.zero, 0.3f, 0.10f);
                    break;
                case Command.Crows:
                    for (int k = s.Left; k > 0; k--)
                    {
                        float a = k * 2.1f + w.TimeMs / 400f; // where the rules let each of them go
                        Vector2 round = Turn(a) * 0.9f;
                        Work("spell_crow" + ((int)(time * 9 + k) % 2 == 0 ? "" : "_1"), playerAt + new Vector2(round.x, round.y * 0.45f + 1.0f), OrderAt(playerAt.y + round.y), clear, Mathf.Sin(a) > 0);
                    }
                    break;
                case Command.Pillar:
                    if (s.Loose) { float a = AngleOf(s.Dir); Work("spell_pillar_down", at, OrderAt(Mathf.Min(at.y, s.From.Y)) - 1, clear, false, true, a * Mathf.Rad2Deg); break; }
                    float up = Mathf.Clamp01(age / 0.12f), shiver = left < 1 ? Mathf.Sin(time * 50) * 0.02f : 0;
                    SpriteRenderer rock = Work("spell_pillar", at + new Vector2(shiver, -0.5f * (1 - up)), OrderAt(at.y), clear, false, true);
                    if (rock != null && playerAt.y > at.y && playerAt.y < at.y + 1.6f && Mathf.Abs(playerAt.x - at.x) < 0.7f) rock.color = new Color(1, 1, 1, 0.45f);
                    break;
                case Command.Weight:
                    WorkRing(at, s.Radius, 0.07f, Inked(ink, 0.7f * fade));
                    WorkRing(at, s.Radius * (1 - age * 0.8f % 1), 0.04f, Inked(ink, 0.45f * fade)); // always falling inwards
                    if (pulse) for (int i = 0; i < 2; i++) bits.Spawn(Bit.Gold, at + Turn(bits.Range(0, 6.28f)) * bits.Range(0, s.Radius) + Vector2.up * 1.2f, Vector2.down * 3.2f, 0.36f, 0.10f);
                    break;
                case Command.Bell:
                    Work("spell_bell", playerAt + Vector2.down * 0.05f, OrderAt(playerAt.y) + 2, new Color(1, 1, 1, (0.5f + 0.1f * Mathf.Sin(time * 5)) * fade));
                    WorkRing(playerAt, 0.66f, s.Left > 1 ? 0.10f : 0.05f, Inked(GoldQi, 0.8f * fade));
                    break;
                case Command.Tide:
                    var along = s.Dir.ToUnity();
                    var across = new Vector2(-along.y, along.x);
                    int n = Mathf.Max(2, Mathf.RoundToInt(2 * s.Radius));
                    for (int i = 0; i < n; i++) { Vector2 p = at + across * (((i + 0.5f) / n * 2 - 1) * s.Radius); Work("spell_wave" + (((int)(time * 9) + i) % 2 == 0 ? "" : "_1"), p + Vector2.down * 0.15f, OrderAt(p.y - 0.15f), new Color(1, 1, 1, 0.9f), along.x < 0, true); }
                    if (pulse) bits.Spawn(Bit.Splash, at + across * bits.Range(-s.Radius, s.Radius), -along * 1.4f + Vector2.up, 0.4f, 0.12f);
                    break;
                default:
                    Work("spell_moon", at, ShadowOrder + 2, clear, (int)(time * 2) % 2 == 0);
                    WorkRing(at, 0.95f + 0.2f * Mathf.Sin(time * 3), s.Left > 1 ? 0.06f : 0.035f, Inked(ink, 0.5f * fade));
                    if (pulse) bits.Spawn(Bit.Qi, at + new Vector2(bits.Range(-0.6f, 0.6f), 0), Vector2.up * 0.9f, 0.8f, 0.08f);
                    break;
            }
        }

        /// <summary>Five beads round the feet: how far the chain has come, and which element is fed by the last.</summary>
        void ShowWheel(World w, float dt)
        {
            wheelShown = Mathf.MoveTowards(wheelShown, (w.WheelOn || w.Chain > 0) && w.PlayerAlive ? 1 : 0, dt * 4);
            for (int i = 0; i < 5; i++)
            {
                wheelBeads[i].enabled = wheelShown > 0;
                if (wheelShown <= 0) continue;
                bool next = w.WheelOn || w.FedNext == (Element)i, done = !w.WheelOn && w.FedNext is Element f && ((int)f - i + 5) % 5 >= 1 && ((int)f - i + 5) % 5 <= w.Chain;
                float a = Mathf.PI / 2 - i * Mathf.PI * 0.4f + (w.WheelOn ? time * 2.4f : 0), size = next ? 0.17f + 0.04f * Mathf.Sin(time * 8) : 0.11f;
                wheelBeads[i].transform.localPosition = playerAt + new Vector2(Mathf.Cos(a) * 0.72f, Mathf.Sin(a) * 0.34f);
                wheelBeads[i].transform.localScale = Vector3.one * size;
                wheelBeads[i].color = Inked(ElementInk[i], wheelShown * (next ? 1 : done ? 0.75f : 0.25f));
            }
        }

        // ---- the places ----

        static bool IsTallSeat(string id) => id != "stubble" && id != "seedling" && id != "pool";

        /// <summary>They only change with the map.</summary>
        void LaySeats(World w)
        {
            seatsOn = w.LandMap;
            foreach (Seat s in seats) s.View.enabled = false;
            int n = 0;
            void Add(string role, string picture, Core.Vec2 spot, float up, bool tall, InsightPlace place)
            {
                if (n == seats.Count) seats.Add(new Seat { View = bank.Make("insight_prints", spellPeople, 0) });
                Seat s = seats[n++];
                s.Role = role; s.Spot = spot; s.Tall = tall; s.Place = place; s.At = spot.ToUnity() + Vector2.up * up;
                Put(s.View, picture, s.At, tall ? OrderAt(s.At.y) : StainOrder + (role == "prints" ? 2 : 1));
                s.View.color = Color.white;
            }
            foreach (InsightPlace p in w.Insight.Places)
            {
                if (p.Land != w.Place) continue;
                bool tall = IsTallSeat(p.Id);
                Add("place", "insight_" + p.Id, w.SpotOf(p), tall ? 0.8f : 0.95f, tall, p);
                Add("prints", "insight_prints", w.SpotOf(p), 0, false, p);
            }
            if (w.Place == Place.Plain)
            {
                Add("stall", "tea_stall", w.InsightSpot(Place.Plain, InsightDef.Stall), 0.35f, true, null);
                Add("seat", "insight_prints", w.InsightSpot(Place.Plain, InsightDef.Seat), -0.05f, false, null);
                Add("stone", "tea_stone", w.InsightSpot(Place.Plain, InsightDef.Seat), 0, true, null);
            }
            for (int i = n; i < seats.Count; i++) seats[i].Role = null;
        }

        void ShowSeats(World w)
        {
            if (w.Insight == null || !w.InLand || !w.OverVein) { if (seatsOn != null) { seatsOn = null; foreach (Seat s in seats) s.View.enabled = false; } return; }
            if (!ReferenceEquals(seatsOn, w.LandMap)) LaySeats(w);
            foreach (Seat s in seats)
            {
                if (s.Role == null) continue;
                bool on = !w.IsSunk(s.Spot);
                if (s.Role == "stone") on = w.TeaEnd == "farewell";
                if (s.Role == "seat") on = w.TeaEnd == "turned";
                s.View.enabled = on;
                if (!on) continue;
                if (s.Role == "prints")
                {
                    bool looked = gaze > 0.3f || w.Heard.Contains("insight.seen." + s.Place.Id);
                    s.View.sprite = bank.Get(looked ? "insight_prints_both" : "insight_prints");
                }
                bool hides = s.Tall && playerAt.y > s.At.y && playerAt.y < s.At.y + 2.6f && Mathf.Abs(playerAt.x - s.At.x) < 1.2f;
                Color c = s.View.color;
                c.a = Mathf.MoveTowards(c.a, hides ? 0.42f : 1, Time.unscaledDeltaTime * 5);
                s.View.color = c;
                // With the sight open, the qi of such a place turns slowly round it, in its own colour.
                if (gaze > 0.3f && s.Role == "place" && ringsShown < MostWorkRings && Vector2.Distance(playerAt, s.At) < 14) WorkRing(s.Spot.ToUnity(), 1.1f + 0.15f * Mathf.Sin(time * 1.7f + s.At.x), 0.06f, Inked(ElementInk[(int)s.Place.Element], 0.7f * gaze));
            }
        }

        // ---- sitting there ----

        void ShowTrance(World w, bool pulse)
        {
            Trance t = w.Trance;
            insightSpark.enabled = sparkReach.enabled = sparkTrail.enabled = t != null;
            if (t == null) { sparkGrasp.enabled = false; return; }
            Vector2 at = t.Spark.ToUnity();
            Color ink = ElementInk[(int)t.Place.Element];
            insightSpark.transform.localPosition = at;
            insightSpark.color = Color.Lerp(ink, Color.white, t.Held ? 0.85f : 0.35f);
            Lines.Ellipse(sparkReach, at, w.Insight.Reach, w.Insight.Reach, t.Held ? 0.06f : 0.03f, Inked(t.Held ? Color.white : ink, t.Held ? 0.9f : 0.55f));
            float grasp = Mathf.Clamp01(t.GraspMs / (float)w.GraspNeeded);
            sparkGrasp.enabled = grasp > 0.02f;
            if (sparkGrasp.enabled) Lines.Ellipse(sparkGrasp, playerAt + Vector2.up * 0.1f, 0.85f, 0.38f, 0.09f, ink, grasp);
            bool fresh = w.TimeMs - t.BeganMs < 60;
            for (int i = trailAt.Length - 1; i > 0; i--) trailAt[i] = fresh ? (Vector3)at : Vector3.Lerp(trailAt[i], trailAt[i - 1], 1 - Mathf.Exp(-22 * Time.deltaTime));
            trailAt[0] = at;
            sparkTrail.loop = false;
            sparkTrail.positionCount = trailAt.Length;
            sparkTrail.SetPositions(trailAt);
            sparkTrail.startWidth = 0.12f;
            sparkTrail.endWidth = 0.02f;
            sparkTrail.startColor = Inked(ink, 0.7f);
            sparkTrail.endColor = Inked(ink, 0);
            if (pulse && t.Held) bits.Spawn(Bit.Qi, at, (playerAt + Vector2.up * Body - at) * 1.2f, 0.7f, 0.08f);
        }
    }
}
