using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The stage on the plain: who waits, who fights, the chalk line, the wind, and the people who came to look. Reads the day and changes nothing in it.</summary>
    public sealed partial class StageView
    {
        static readonly Color Chalk = new Color(0.98f, 0.95f, 0.86f), ChalkHot = new Color(1, 0.36f, 0.26f), GustInk = new Color(0.80f, 0.94f, 1);
        static readonly Vector2[] FlagsAt = { new Vector2(4.1f, 8.1f), new Vector2(13.9f, 8.1f), new Vector2(3.9f, 0.7f), new Vector2(14, 0.5f) };
        static readonly Vector2[] CrowdAt = { new Vector2(6.1f, 8.75f), new Vector2(9.3f, 8.85f), new Vector2(12.3f, 8.75f) };

        Transform arenaRoot;
        FigureRig drummer;
        FigureRig[] entrants;
        readonly SpriteRenderer[] arenaFlags = new SpriteRenderer[FlagsAt.Length], arenaCrowd = new SpriteRenderer[CrowdAt.Length], arenaPosts = new SpriteRenderer[4];
        LineRenderer arenaRing, arenaWind;
        readonly LineRenderer[] arenaTell = new LineRenderer[4];
        readonly Vector2[] entrantLast = new Vector2[7];
        readonly float[] entrantStride = new float[7], entrantHit = new float[7], entrantBlow = new float[7];
        readonly List<(string id, Vector2 at)> arenaHeads = new List<(string, Vector2)>();
        float crowdJump, drumAge = 9;
        FigureRig plainDrummer;

        static Look EntrantLook(World w, string id) => id.StartsWith("hand.", System.StringComparison.Ordinal) ? Wardrobe.Wayfarer("road.a_" + id.Substring(5)) : Wardrobe.Person(w, id);

        void MakeArena(Transform people, Transform fx)
        {
            wildGround[Place.Arena] = bank.Make("ground_arena", wilds, GroundOrder);
            arenaRoot = new GameObject("Arena").transform;
            arenaRoot.SetParent(wilds, false);
            void Stand(string picture, Vector2 at) => Put(bank.Make(picture, arenaRoot, 0), picture, at, OrderAt(at.y));
            Stand("arena_drum", World.DrumAt.ToUnity());
            Stand("arena_cloth", World.DrumAt.ToUnity() + new Vector2(-1.5f, -0.5f));
            Stand("arena_roll", World.RollAt.ToUnity());
            Stand("arena_bench", World.BenchAt.ToUnity() + new Vector2(0.35f, 0));
            for (int i = 0; i < arenaFlags.Length; i++) arenaFlags[i] = bank.Make("arena_flag", arenaRoot, OrderAt(FlagsAt[i].y));
            for (int i = 0; i < arenaCrowd.Length; i++) arenaCrowd[i] = bank.Make("arena_crowd", arenaRoot, OrderAt(CrowdAt[i].y));
            for (int i = 0; i < arenaPosts.Length; i++) arenaPosts[i] = bank.Make("arena_post", arenaRoot, 0);
            arenaRing = Lines.Make("Chalk", fx, bank.flat, ShadowOrder + 1, true);
            arenaWind = Lines.Make("Gust", fx, bank.flat, ShadowOrder + 1, false);
            for (int i = 0; i < arenaTell.Length; i++) arenaTell[i] = Lines.Make("Stage tell", fx, bank.flat, ShadowOrder + 3, true);
            drummer = FigureRig.Create(bank, "Drummer", people);
            plainDrummer = FigureRig.Create(bank, "Drummer outside", people);
            entrants = new FigureRig[entrantLast.Length];
            for (int i = 0; i < entrants.Length; i++) { entrants[i] = FigureRig.Create(bank, "Entrant " + i, people); entrants[i].gameObject.SetActive(false); }
            drummer.gameObject.SetActive(false);
            plainDrummer.gameObject.SetActive(false);
            arenaRoot.gameObject.SetActive(false);
        }

        static Look DrummerLook(World w) => w.DrumEnd == "late" ? w.BoyWay == null ? Wardrobe.Wayfarer("road.plain") : GrownBoy() : Wardrobe.Wayfarer("road.a_drum");
        static Look GrownBoy() { Look k = Wardrobe.Wayfarer("road.a_boy"); k.Tall = 1.02f; k.Broad = 0.98f; k.Weapon = null; k.Scabbard = false; return k; }

        /// <summary>What can be seen of it from the plain.</summary>
        void ShowArenaSpot(World w)
        {
            bool near = w.Arena != null && w.AtPlain && !w.Dreaming && Vector2.Distance(w.ArenaAt.ToUnity(), playerAt) < 20, open = near && w.ArenaOpen;
            if (plainDrummer.gameObject.activeSelf != open) plainDrummer.gameObject.SetActive(open);
            if (!near) return;
            Vector2 at = w.ArenaAt.ToUnity();
            LandThing("arena_stage", at + new Vector2(0, 0.35f), OrderAt(at.y + 0.35f));
            if (!open) return;
            foreach (int side in new[] { -1, 1 })
            {
                Vector2 pole = at + new Vector2(side * 1.95f, 0.2f);
                LandThing((int)(time * 4 + side) % 2 == 0 ? "arena_flag" : "arena_flag_1", pole, OrderAt(pole.y));
            }
            Vector2 stands = at + new Vector2(1.25f, 0.05f);
            plainDrummer.Dress(DrummerLook(w));
            plainDrummer.Show(stands, OrderAt(stands.y), new Pose { Facing = Facing.Front, Time = time });
        }

        void ShowArena(World w, float dt)
        {
            ArenaDay c = w.Contest;
            bool here = w.AtArena && c != null;
            arenaHeads.Clear();
            if (arenaRoot.gameObject.activeSelf != here) { arenaRoot.gameObject.SetActive(here); drummer.gameObject.SetActive(here); foreach (FigureRig r in entrants) r.gameObject.SetActive(false); }
            arenaRing.enabled = arenaWind.enabled = false;
            foreach (LineRenderer l in arenaTell) l.enabled = false;
            if (!here) return;
            StageBout show = c.Show;
            drumAge += dt;
            crowdJump = Mathf.Max(0, crowdJump - dt * 2.4f);

            // The line, and what the flags say about the wind.
            Vector2 mid = World.RingAt.ToUnity();
            float r0 = w.RingRadius, late = w.OutShare;
            Lines.Ellipse(arenaRing, mid, r0, r0, late > 0 ? 0.11f : 0.07f, Color.Lerp(new Color(Chalk.r, Chalk.g, Chalk.b, 0.85f), ChalkHot, late > 0 ? 0.4f + 0.6f * late : 0));
            float gust = w.GustNow;
            Vector2 way = w.GustWay.ToUnity();
            bool blows = gust >= 1.5f, warns = gust >= 0 && !blows;
            for (int i = 0; i < arenaFlags.Length; i++)
            {
                Put(arenaFlags[i], (int)(time * (blows ? 12 : warns ? 7 : 3) + i) % 2 == 0 ? "arena_flag" : "arena_flag_1", FlagsAt[i], OrderAt(FlagsAt[i].y));
                arenaFlags[i].flipX = gust >= 0 && way.x < 0;
            }
            if (warns)
            {
                arenaWind.positionCount = 2;
                arenaWind.SetPosition(0, mid - way * r0 * 0.9f);
                arenaWind.SetPosition(1, mid + way * r0 * Mathf.Lerp(-0.6f, 0.9f, gust));
                arenaWind.startWidth = 0.3f; arenaWind.endWidth = 1.4f;
                arenaWind.startColor = new Color(GustInk.r, GustInk.g, GustInk.b, 0.05f); arenaWind.endColor = new Color(GustInk.r, GustInk.g, GustInk.b, 0.20f + 0.25f * gust);
                arenaWind.enabled = true;
            }
            if (blows && dt > 0) for (int i = 0; i < 3; i++) bits.Spawn(Bit.Mist, mid + new Vector2(bits.Range(-r0, r0), bits.Range(-r0, r0) * 0.9f) - way, way * 9, 0.4f, 0.16f);

            List<Column> posts = w.ArenaPosts;
            for (int i = 0; i < arenaPosts.Length; i++)
            {
                arenaPosts[i].enabled = i < posts.Count;
                if (i < posts.Count) Put(arenaPosts[i], "arena_post", posts[i].Position.ToUnity(), OrderAt(posts[i].Position.Y));
            }
            for (int i = 0; i < arenaCrowd.Length; i++) Put(arenaCrowd[i], "arena_crowd" + (i == 0 ? "" : "_" + i), CrowdAt[i] + new Vector2(0, 0.10f * crowdJump * Mathf.Abs(Mathf.Sin(time * 11 + i * 1.3f))), OrderAt(CrowdAt[i].y));

            drummer.Dress(DrummerLook(w));
            Vector2 behind = World.DrumAt.ToUnity() + new Vector2(0.15f, 0.42f);
            drummer.Show(behind, OrderAt(behind.y), new Pose { Facing = Facing.Front, Time = time, Tending = drumAge < 0.9f, Reaching = drumAge < 0.25f });

            for (int i = 1; i < c.List.Count && i <= entrants.Length; i++)
            {
                int k = i - 1;
                ArenaEntrant e = c.List[i];
                StageFighter f = show == null ? null : show.A.Who == e ? show.A : show.B.Who == e ? show.B : null;
                bool seen = f != null || w.ArenaFoe != e && w.StillThere(i); // whoever faces the player is drawn as every foe is
                if (entrants[k].gameObject.activeSelf != seen) entrants[k].gameObject.SetActive(seen);
                if (!seen) continue;
                entrants[k].Dress(EntrantLook(w, e.Id));
                entrantHit[k] = Mathf.Max(0, entrantHit[k] - dt); entrantBlow[k] += dt;
                Vector2 at = f != null ? f.Pos.ToUnity() : World.ArenaPlaces[k].ToUnity();
                float gone = Vector2.Distance(at, entrantLast[k]);
                if (gone < 1) entrantStride[k] += gone * 4.2f;
                entrantLast[k] = at;
                if (f == null)
                {
                    bool watches = show != null || w.ArenaFoe != null;
                    entrants[k].Show(at, OrderAt(at.y), new Pose { Facing = watches ? Facing.Left : Facing.Front, Time = time + i * 1.7f, Wounds = e.Out ? 2 : e.Fit < 75 ? 1 : 0, Seated = e.Out });
                }
                else
                {
                    float aim = AngleOf(f.Facing);
                    long since = show.TimeMs - f.PhaseMs;
                    var p = new Pose { Facing = FigureRig.FacingOf(f.Facing.ToUnity()), Stride = entrantStride[k], Moving = f.Phase == ShadePhase.Chase && gone > 1e-4f, Time = time, HasBlade = !f.Open && EntrantLook(w, e.Id).Weapon != null, Flash = entrantHit[k] > 0, Reaching = !f.Open && f.Now.Move != "cut" && f.Phase == ShadePhase.Telegraph };
                    if (!f.Open) Swing.Pose(ref p, aim, f.Phase == ShadePhase.Telegraph ? Mathf.Min(1, since / 300f) : -1, f.Phase == ShadePhase.Recover && entrantBlow[k] < 0.5f ? entrantBlow[k] / 0.14f : -1);
                    entrants[k].Show(at, OrderAt(at.y), p);
                    int line = f == show.A ? 0 : 2;
                    if (f.Phase == ShadePhase.Telegraph)
                    {
                        float done = Mathf.Clamp01(since / (float)f.Now.TelegraphMs), pull = Mathf.Lerp(1.2f, 0.35f, done);
                        Lines.Ellipse(arenaTell[line], at, pull, pull, 0.05f, Inked(ElementInk[(int)e.Element], 0.35f + 0.6f * done));
                        if (f.Now.Move == "burst" || f.Now.Move == "nova") Lines.Ellipse(arenaTell[line + 1], f.Aim.ToUnity(), f.Now.Range, f.Now.Range, 0.06f, new Color(1, 0.62f, 0.26f, 0.4f + 0.5f * done));
                    }
                }
                if (e.Spoken || f != null) arenaHeads.Add((e.Id, at));
            }
            if (w.ArenaFoe != null) arenaHeads.Add((w.ArenaFoe.Id, w.ShadePos.ToUnity()));
        }

        void ArenaEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            ArenaDay c = w.Contest;
            void Mark(float[] into, float value) { if (c?.Show == null) return; StageFighter f = Core.Vec2.Distance(c.Show.A.Pos, e.Position) < Core.Vec2.Distance(c.Show.B.Pos, e.Position) ? c.Show.A : c.Show.B; int k = c.List.IndexOf(f.Who) - 1; if (k >= 0 && k < into.Length) into[k] = value; }
            switch (e.Kind)
            {
                case EventKind.ArenaDrum: drumAge = 0; crowdJump = Mathf.Max(crowdJump, 0.6f); break;
                case EventKind.ArenaBlow: Mark(entrantBlow, 0); if (e.Tag == "burst" || e.Tag == "nova") { Wave(at, 1.8f, ElementInk[e.Amount]); bits.Burst(BitOf(e.Amount), 16, at + Vector2.up * 0.2f, 3, 0.4f, 0.12f); } break;
                case EventKind.ArenaHit: Mark(entrantHit, 0.12f); bits.Burst(Bit.Spark, 9, at + Vector2.up * Body, 2.4f, 0.4f, 0.12f); shake = Mathf.Max(shake, 0.03f); crowdJump = Mathf.Max(crowdJump, 0.5f); break;
                case EventKind.ArenaTouch: Wave(at, 0.8f, e.Tag == "player" ? JadeQi : ChalkHot); crowdJump = Mathf.Max(crowdJump, 0.5f); break;
                case EventKind.ArenaOut: Wave(at, 1.6f, ChalkHot); bits.Burst(Bit.Mist, 14, at + Vector2.up * 0.1f, 2, 0.6f, 0.2f); crowdJump = 1; drumAge = 0; break;
                case EventKind.ArenaGust: shake = Mathf.Max(shake, 0.05f); break;
                case EventKind.ArenaDecided: crowdJump = 1; drumAge = 0; break;
                case EventKind.ArenaOver: crowdJump = 1; drumAge = 0; bits.Burst(Bit.Gold, 40, World.RingAt.ToUnity() + Vector2.up * 1.5f, 5, 1.2f, 0.12f); break;
            }
        }
    }
}
