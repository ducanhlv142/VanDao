using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The mountain by day and on the nights somebody climbs it: the floors, the stones beside the steps, a lesson in the yard. MountGround says what lies where.</summary>
    public sealed partial class StageView
    {
        static readonly Color HillSky = new Color(0.92f, 0.95f, 0.97f), HillNight = new Color(0.32f, 0.37f, 0.60f), HillLamp = new Color(1, 0.74f, 0.42f), Bronze = new Color(1, 0.82f, 0.50f);
        static readonly Color[] WardQi = { Color.clear, new Color(0.48f, 0.90f, 0.56f), new Color(0.78f, 0.74f, 1), new Color(0.58f, 0.92f, 1) };
        const int HillLights = 14, SlamRings = 6;

        sealed class NightBody { public FigureRig Rig; public Vector2 Last; public float Stride; public Core.Climber Who; }

        Transform hillside;
        PlainMap hillOf;
        readonly List<SpriteRenderer> hillTiles = new List<SpriteRenderer>();
        readonly SpriteRenderer[] wardStones = new SpriteRenderer[Core.World.StoneSpots];
        readonly LineRenderer[] wardRings = new LineRenderer[Core.World.StoneSpots], slamEdge = new LineRenderer[SlamRings], slamFill = new LineRenderer[SlamRings];
        readonly float[] wardFlash = new float[Core.World.StoneSpots];
        readonly List<(Vector2 at, float radius)> hillLamps = new List<(Vector2, float)>(), hillLit = new List<(Vector2, float)>();
        readonly List<Light2D> hillLights = new List<Light2D>();
        readonly List<NightBody> nightBodies = new List<NightBody>();
        SpriteRenderer stairFoot;
        LineRenderer lessonRing, lessonGoal, laneLeft, laneRight, laneTip;
        Transform nightRoot;
        /// <summary>How dark it is up here, 0 to 1. Only for the eye: the rules know nothing of it.</summary>
        float hillDark;
        bool hillShown;

        void MakeMount(Transform people, Transform fx)
        {
            nightRoot = people;
            hillside = new GameObject("Hillside").transform;
            hillside.SetParent(wilds, false);
            hillside.gameObject.SetActive(false);
            stairFoot = bank.Make("mount_stair", wilds, 0, false);
            for (int i = 0; i < wardStones.Length; i++) { wardStones[i] = bank.Make("mount_wardstone", people, 0); wardRings[i] = Lines.Make("Ward " + i, fx, bank.flat, StainOrder + 2, true); }
            for (int i = 0; i < SlamRings; i++) { slamEdge[i] = Lines.Make("Slam " + i, fx, bank.flat, DangerEdgeOrder + 1, true); slamFill[i] = Lines.Make("Slam fill " + i, fx, bank.flat, DangerEdgeOrder, true); }
            for (int i = 0; i < HillLights; i++) hillLights.Add(LightAt(hillside, HillLamp));
            lessonRing = Lines.Make("Lesson", fx, bank.flat, DangerEdgeOrder + 1, true);
            lessonGoal = Lines.Make("Lesson end", fx, bank.flat, DangerEdgeOrder, true);
            laneLeft = Lines.Make("Thrust left", fx, bank.flat, DangerEdgeOrder, false);
            laneRight = Lines.Make("Thrust right", fx, bank.flat, DangerEdgeOrder, false);
            laneTip = Lines.Make("Thrust tip", fx, bank.flat, DangerEdgeOrder, false);
            HideMount();
        }

        void HideMount()
        {
            foreach (SpriteRenderer r in wardStones) r.enabled = false;
            foreach (LineRenderer r in wardRings) r.enabled = false;
            foreach (NightBody b in nightBodies) { b.Who = null; if (b.Rig.gameObject.activeSelf) b.Rig.gameObject.SetActive(false); }
            HideHillLines();
            hillShown = false;
        }

        void HideHillLines()
        {
            lessonRing.enabled = lessonGoal.enabled = laneLeft.enabled = laneRight.enabled = laneTip.enabled = false;
            for (int i = 0; i < SlamRings; i++) slamEdge[i].enabled = slamFill[i].enabled = false;
        }

        /// <summary>After the place or the world has changed.</summary>
        void ResetMount(World w)
        {
            HideMount();
            hillside.gameObject.SetActive(w.AtMount);
            stairFoot.enabled = w.AtPlain && w.Mount != null;
            if (stairFoot.enabled) { Vector2 foot = w.StairAt.ToUnity() + new Vector2(0, 0.5f); stairFoot.transform.localPosition = foot; stairFoot.sortingOrder = OrderAt(foot.y); }
            hillDark = w.AtMount && w.NightOn ? 1 : 0;
            System.Array.Clear(wardFlash, 0, wardFlash.Length);
            if (!w.AtMount || hillOf == w.LandMap) return;
            hillOf = w.LandMap;
            List<PlainTile> tiles = MountGround.Of(hillOf, w.Mount);
            for (int i = 0; i < tiles.Count; i++)
            {
                if (i == hillTiles.Count) hillTiles.Add(bank.Make(tiles[i].Picture, hillside, 0));
                SpriteRenderer r = hillTiles[i];
                r.sprite = bank.Get(tiles[i].Picture);
                r.sortingOrder = GroundOrder + tiles[i].Layer;
                r.transform.localPosition = tiles[i].At.ToUnity();
                r.enabled = true;
            }
            for (int i = tiles.Count; i < hillTiles.Count; i++) hillTiles[i].enabled = false;
            hillLamps.Clear();
            for (int i = 0; i < hillOf.Props.Count; i++)
            {
                (Core.Vec2 at, float radius) = MountGround.LampOf(hillOf.Props[i]);
                if (radius > 0) hillLamps.Add((hillOf.Ground.Solid[i].Position.ToUnity() + at.ToUnity(), radius));
            }
        }

        void ShowMount(World w, float dt)
        {
            if (!w.AtMount) { if (hillShown) HideMount(); return; }
            hillShown = true;
            hillDark = Mathf.MoveTowards(hillDark, w.NightOn ? 1 : 0, dt * 0.6f);
            hillLit.Clear();
            for (int i = 0; i < wardStones.Length; i++)
            {
                wardStones[i].enabled = w.GateRaised;
                wardFlash[i] = Mathf.Max(0, wardFlash[i] - dt * 2.2f);
                wardRings[i].enabled = false;
                if (!w.GateRaised) continue;
                WardStone face = w.Stones[i];
                Vector2 at = w.StoneAt[i].ToUnity();
                Put(wardStones[i], face == WardStone.None ? "mount_wardstone" : "mount_wardstone_" + face.ToString().ToLowerInvariant(), at, OrderAt(at.y));
                if (face == WardStone.None) continue;
                hillLit.Add((at + new Vector2(0, 0.5f), 1.8f));
                // How far it reaches is worth knowing while choosing its face, and while it works.
                float near = Mathf.Clamp01(1 - (Vector2.Distance(playerAt, at) - 1.2f) / 2), seen = Mathf.Max(w.NightOn ? 0.30f : near * 0.5f, wardFlash[i]);
                if (seen <= 0.02f) continue;
                Color qi = WardQi[(int)face];
                qi.a = seen;
                Lines.Ellipse(wardRings[i], at, w.Mount.StoneReach, w.Mount.StoneReach, 0.04f + 0.08f * wardFlash[i], qi);
            }
            HideHillLines();
            ShowLesson(w);
            ShowClimbers(w);
            hillLit.AddRange(hillLamps);
            if (hillDark > 0) hillLit.Sort((a, b) => (a.at - playerAt).sqrMagnitude.CompareTo((b.at - playerAt).sqrMagnitude));
            for (int i = 0; i < hillLights.Count; i++)
            {
                Light2D l = hillLights[i];
                l.enabled = hillDark > 0.02f && i < hillLit.Count;
                if (!l.enabled) continue;
                l.transform.localPosition = hillLit[i].at;
                l.pointLightOuterRadius = hillLit[i].radius;
                l.intensity = hillDark * (1 + 0.06f * Mathf.Sin(time * 5.3f + hillLit[i].at.x * 7));
            }
            playerLight.intensity = Mathf.Lerp(0.42f, 0.8f, hillDark);
        }

        /// <summary>The ring closes on the pupil, and shuts when the thrust comes. While it still turns after the teacher the lane is pale. Then it is held, and bright.</summary>
        void ShowLesson(World w)
        {
            World.LessonState l = w.Lesson;
            if (l == null || l.Phase != BeatPhase.Aim && l.Phase != BeatPhase.Lock) return;
            bool locked = l.Phase == BeatPhase.Lock;
            PupilDef d = l.With.Def;
            Vector2 from = l.With.Position.ToUnity(), dir = l.Dir.ToUnity(), side = new Vector2(-dir.y, dir.x) * d.Wide, end = from + dir * d.Reach;
            Color ink = locked ? new Color(1, 0.95f, 0.70f, 0.95f) : new Color(1, 0.80f, 0.58f, 0.40f);
            float wide = locked ? 0.08f : 0.045f, r = Mathf.Lerp(1.25f, 0.42f, w.LessonRing);
            Edge(laneLeft, from + side, end + side, wide, ink);
            Edge(laneRight, from - side, end - side, wide, ink);
            Edge(laneTip, end + side, end - side, wide, ink);
            Lines.Ellipse(lessonGoal, from, 0.42f, 0.30f, 0.04f, new Color(1, 1, 1, 0.45f));
            Lines.Ellipse(lessonRing, from, r, r * 0.71f, locked ? 0.08f : 0.05f, locked ? new Color(1, 0.62f, 0.36f) : new Color(1, 0.90f, 0.66f));
        }

        void ShowClimbers(World w)
        {
            int rings = 0;
            for (int i = 0; i < w.Climbing.Count || i < nightBodies.Count; i++)
            {
                Core.Climber c = i < w.Climbing.Count ? w.Climbing[i] : null;
                bool here = c != null && !c.Gone;
                if (i == nightBodies.Count) nightBodies.Add(new NightBody { Rig = FigureRig.Create(bank, "Climber " + i, nightRoot) });
                NightBody b = nightBodies[i];
                if (b.Rig.gameObject.activeSelf != here) b.Rig.gameObject.SetActive(here);
                if (!here) { b.Who = null; continue; }
                Vector2 at = c.Position.ToUnity();
                bool came = b.Who != c;
                if (came) { b.Who = c; b.Rig.Dress(Wardrobe.Climber(c.Kind, c.Who)); }
                if (came || snap) b.Last = at;
                Vector2 before = b.Last;
                b.Last = Vector2.Lerp(before, at, 1 - Mathf.Exp(-22 * Time.deltaTime));
                float gone = Vector2.Distance(before, b.Last);
                b.Stride += gone * 4.2f;
                Facing facing = FigureRig.FacingOf(c.Facing.ToUnity());
                bool winds = c.SlamAtMs >= 0, hurt = w.TimeMs - c.HurtMs < 240, held = w.TimeMs < c.HeldUntilMs;
                float lean = (hurt ? 16 : winds ? -14 * Mathf.Clamp01(1 - (c.SlamAtMs - w.TimeMs) / (float)w.Mount.SlamMs) : held ? 6 : 0) * (facing == Facing.Left ? 1 : -1);
                b.Rig.Show(b.Last, OrderAt(b.Last.y), new Pose { Facing = facing, Moving = gone > 1e-4f, Stride = b.Stride, Time = time + i * 0.7f, Lean = lean, Reaching = winds, Flash = hurt && w.TimeMs - c.HurtMs < 70 });
                if (c.Kind == ClimberKind.Torch) hillLit.Add((b.Last + new Vector2(facing == Facing.Left ? -0.3f : 0.3f, 1.7f), 2.8f));
                if (!winds || rings == SlamRings) continue;
                float done = Mathf.Clamp01(1 - (c.SlamAtMs - w.TimeMs) / (float)w.Mount.SlamMs), reach = w.Mount.SlamReach;
                Lines.Ellipse(slamEdge[rings], b.Last, reach, reach, 0.06f, new Color(1, 0.46f, 0.34f));
                Lines.Ellipse(slamFill[rings++], b.Last, reach * done, reach * done, 0.04f, new Color(1, 0.62f, 0.46f, 0.8f));
            }
        }

        /// <summary>In a lesson and at night a pupil holds a wooden sword.</summary>
        void ArmPupil(World w, Villager v, Local one, ref Pose p)
        {
            if (!w.AtMount || !(w.PupilOf(v.Def.Id) is Pupil pupil)) return;
            World.LessonState l = w.Lesson;
            bool teaches = l != null && l.With == pupil, armed = teaches || w.NightOn;
            one.Rig.Dress(armed ? Wardrobe.InTheYard(v.Def.Trade) : one.Work.Look);
            if (!armed) return;
            p.HasBlade = true;
            p.Tending = false;
            p.BladeAngle = FigureRig.RestAngle(p.Facing);
            if (teaches && l.Phase != BeatPhase.Rest)
            {
                float aim = Mathf.Atan2(l.Dir.Y, l.Dir.X), left = p.Facing == Facing.Left ? 1 : -1;
                p.BladeAngle = aim;
                p.Lean = l.Phase == BeatPhase.Struck ? 12 * left : -7 * w.LessonRing * left;
                p.Reaching = l.Phase == BeatPhase.Struck;
            }
            else if (w.TimeMs - pupil.StruckMs < 260)
            {
                float t = (w.TimeMs - pupil.StruckMs) / 260f;
                p.BladeAngle = Mathf.Atan2(pupil.Facing.Y, pupil.Facing.X) + Mathf.Lerp(1.3f, -1.1f, t) * (p.Facing == Facing.Left ? -1 : 1);
                p.Lean = 10 * (1 - t) * (p.Facing == Facing.Left ? 1 : -1);
            }
        }

        void MountEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity(), chest = at + Vector2.up * Body;
            switch (e.Kind)
            {
                case EventKind.LessonBegan: Wave(at, 1.4f, Bronze); break;
                case EventKind.ThrustFeigned: bits.Burst(Bit.Mist, 6, at, 1, 0.4f, 0.12f); break;
                case EventKind.ThrustLanded:
                    if (e.Tag == "hit") { bits.Burst(Bit.Spark, 12, playerAt + Vector2.up * Body, 2, 0.4f, 0.16f); Hit(0.04f, 0.05f); }
                    else if (e.Tag == "good") { bits.Burst(Bit.Gold, 10, playerAt + Vector2.up * Body, 1.6f, 0.6f, 0.11f); Wave(playerAt, 0.7f, Bronze); }
                    else if (e.Tag == "far") bits.Burst(Bit.Mist, 6, at, 1, 0.4f, 0.14f);
                    break;
                case EventKind.LessonEnded: if (e.Amount > 0) { Wave(at, 2.2f, JadeQi); bits.Burst(Bit.Qi, 24, chest, 1.8f, 0.9f, 0.12f); } break;
                case EventKind.NightBegan: shake = Mathf.Max(shake, 0.05f); break;
                case EventKind.ClimberCame: bits.Burst(Bit.Mist, 5, at, 0.8f, 0.5f, 0.16f); break;
                case EventKind.ClimberHit: bits.Burst(Bit.Spark, e.Tag == "blade" ? 12 : 8, chest, 2.2f, 0.4f, 0.18f); if (e.Tag == "blade") Hit(0.04f, 0.06f); break;
                case EventKind.ClimberSlams: if (e.Amount == 0) break; Wave(at, w.Mount.SlamReach, new Color(1, 0.6f, 0.42f)); bits.Burst(Bit.Mist, 16, at, 2.4f, 0.5f, 0.2f); shake = Mathf.Max(shake, 0.08f); break;
                case EventKind.ClimberThrough: bits.Burst(Bit.Shade, 12, chest, 1.4f, 0.7f, 0.2f); shake = Mathf.Max(shake, 0.05f); break;
                case EventKind.StoneWoke:
                    if (e.Amount >= 0 && e.Amount < wardFlash.Length) wardFlash[e.Amount] = 1;
                    Color qi = WardQi[(int)(e.Tag == "thunder" ? WardStone.Thunder : WardStone.Mirror)];
                    Wave(at, w.Mount.StoneReach, qi);
                    bits.Burst(e.Tag == "thunder" ? Bit.Spark : Bit.Qi, 14, at + Vector2.up * 0.6f, 2.4f, 0.5f, 0.14f);
                    break;
                case EventKind.PupilStruck: Sparks(chest, Mathf.Atan2(w.PlayerPos.Y - e.Position.Y, w.PlayerPos.X - e.Position.X) + Mathf.PI, 0.4f); break;
                case EventKind.MountBell: for (int i = 1; i <= 3; i++) Wave(at + Vector2.up, 3.5f * i, Bronze); bits.Burst(Bit.Gold, 40, at + Vector2.up * 1.6f, 3.4f, 1.2f, 0.13f); shake = Mathf.Max(shake, 0.14f); break;
                case EventKind.NightEnded:
                    if (e.Tag == "lost") { bits.Burst(Bit.Mist, 24, at, 2, 0.8f, 0.24f); break; }
                    Wave(at, 5, GoldQi);
                    bits.Burst(Bit.Gold, 50, at + Vector2.up * 0.3f, 4, 1.2f, 0.13f);
                    break;
            }
        }
    }
}
