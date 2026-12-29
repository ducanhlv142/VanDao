using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>What there is to see from outside a body: the soul, its cord, those who are lost, and what comes for the one that is empty.</summary>
    public sealed partial class StageView
    {
        const int CordPoints = 26, MostLost = 4, MostSoulThings = 12;
        static readonly Color SoulQi = new Color(0.72f, 0.96f, 1), SoulSky = new Color(0.46f, 0.56f, 0.86f), GhostTint = new Color(0.72f, 0.96f, 1, 0.80f), WarnRed = new Color(1, 0.46f, 0.36f);
        FigureRig soulRig;
        readonly FigureRig[] lostRigs = new FigureRig[MostLost];
        readonly Vector2[] lostLast = new Vector2[MostLost];
        readonly float[] lostStride = new float[MostLost];
        readonly List<SpriteRenderer> soulThings = new List<SpriteRenderer>();
        readonly LineRenderer[] crowLines = new LineRenderer[2], seams = new LineRenderer[3];
        LineRenderer cord, bodyRing, soulArc, childRing, leapA, leapB, homeRing;
        FanMesh borrowerFan, borrowerFill;
        readonly Vector3[] cordAt = new Vector3[CordPoints];
        Transform soulRoot;
        Vector2 soulAt;
        float strideSoul, soulArcAge = 9, soulArcAngle, outside;
        bool soulShown;

        void MakeSoul(Transform people, Transform fx)
        {
            soulRoot = people;
            soulRig = FigureRig.Create(bank, "Soul", people);
            for (int i = 0; i < MostLost; i++) lostRigs[i] = FigureRig.Create(bank, "Lost " + i, people);
            for (int i = 0; i < MostSoulThings; i++) soulThings.Add(bank.Make("soul_note", people, 0, false));
            LineRenderer Line(string name, int order, bool loop) => Lines.Make(name, fx, bank.flat, order, loop);
            cord = Line("Cord", ArcOrder - 2, false);
            bodyRing = Line("Empty body", DangerEdgeOrder, true);
            homeRing = Line("Way home", DangerEdgeOrder, true);
            soulArc = Line("Thought", ArcOrder, false);
            childRing = Line("Child", DangerEdgeOrder, true);
            leapA = Line("Leap edge", DangerEdgeOrder + 1, false);
            leapB = Line("Leap edge", DangerEdgeOrder + 1, false);
            for (int i = 0; i < crowLines.Length; i++) crowLines[i] = Line("Crow " + i, DangerEdgeOrder + 1, false);
            for (int i = 0; i < seams.Length; i++) seams[i] = Line("Seam " + i, ArcOrder, false);
            borrowerFan = new FanMesh("Borrowed blow", fx, bank.flat, DangerFillOrder);
            borrowerFill = new FanMesh("Borrowed blow fill", fx, bank.flat, DangerFillOrder + 1);
            HideSoul();
        }

        void HideSoul()
        {
            if (soulRig.gameObject.activeSelf) soulRig.gameObject.SetActive(false);
            foreach (FigureRig r in lostRigs) if (r.gameObject.activeSelf) r.gameObject.SetActive(false);
            foreach (SpriteRenderer r in soulThings) r.enabled = false;
            HideSoulLines();
            cord.enabled = false;
            soulShown = false;
        }

        void HideSoulLines()
        {
            bodyRing.enabled = homeRing.enabled = soulArc.enabled = childRing.enabled = leapA.enabled = leapB.enabled = false;
            foreach (LineRenderer r in crowLines) r.enabled = false;
            foreach (LineRenderer r in seams) r.enabled = false;
            borrowerFan.Hide();
            borrowerFill.Hide();
        }

        /// <summary>What the camera and the light follow.</summary>
        Vector2 SelfAt(World w) => w.SoulOut ? soulShown ? soulAt : w.SoulPos.ToUnity() : playerAt;

        /// <summary>Nobody is in it: the hands hang, or somebody else is using them.</summary>
        void PoseBody(World w, ref Pose p)
        {
            if (!w.SoulOut || !w.PlayerAlive) return;
            if (w.Borrower == BorrowerState.None) { p.HasBlade = false; p.Tending = true; return; }
            if (w.Borrower == BorrowerState.Kneeling) { p.HasBlade = false; p.Tending = true; p.Lean = 8; return; }
            p.HasBlade = w.Borrower != BorrowerState.Walking;
            bool winds = w.Borrower == BorrowerState.Winding;
            Swing.Pose(ref p, AngleOf(w.BorrowerDir), winds ? Mathf.Clamp01(w.BorrowerMs / (float)w.BorrowerWind) : -1, w.Borrower == BorrowerState.Leaping || w.Borrower == BorrowerState.Open && w.BorrowerMs < 260 ? Mathf.Clamp01(w.BorrowerMs / 140f) : -1);
            if (w.Borrower == BorrowerState.Open) p.Lean = Mathf.Sin(time * 22) * 6;
        }

        void ShowSoul(World w, float dt)
        {
            outside = Mathf.MoveTowards(outside, w.SoulOut ? 1 : 0, dt * 3);
            soulArcAge += dt;
            if (w.Souls == null || !w.SoulOut) { if (soulShown) HideSoul(); return; }
            bool came = !soulShown;
            soulShown = true;
            Vector2 before = soulAt, real = w.SoulPos.ToUnity();
            soulAt = came || snap ? real : Vector2.Lerp(soulAt, real, 1 - Mathf.Exp(-30 * Time.deltaTime));
            strideSoul += came ? 0 : Vector2.Distance(before, soulAt) * 3;
            if (!soulRig.gameObject.activeSelf) soulRig.gameObject.SetActive(true);
            soulRig.Dress(Wardrobe.Player(flow.Catalog, flow.Session.Appearance, w));
            float thin = w.Soul == SoulPhase.Out ? Mathf.Clamp01(w.SoulMilli / (w.SoulMost * 400f)) : 1; // it can be seen running out
            soulRig.Tint(new Color(0.72f, 0.96f, 1, w.SoulDashing ? 0.5f : 0.52f + 0.32f * thin));
            soulRig.Lift = 0.28f + 0.06f * Mathf.Sin(time * 2.4f);
            soulRig.Show(soulAt + new Vector2(0, soulRig.Lift), OrderAt(soulAt.y) + 1, new Pose { Facing = FigureRig.FacingOf(w.SoulFacing.ToUnity()), Moving = w.SoulMoving, Stride = strideSoul, Time = time, HasBlade = false, Reaching = soulArcAge < 0.16f, BladeAngle = soulArcAngle });
            HideSoulLines();
            ShowCord(w);
            if (soulArcAge < 0.2f) ShowThought(w);
            int n = 0;
            ShowLost(w, came, ref n);
            foreach (Wraith g in w.Wraiths)
            {
                if (n >= MostSoulThings) break;
                Vector2 at = g.Position.ToUnity();
                SpriteRenderer r = soulThings[n++];
                Put(r, (int)(time * 3 + at.x) % 2 == 0 ? "soul_wraith" : "soul_wraith_1", at + new Vector2(0, 0.12f * Mathf.Sin(time * 2 + at.x)), OrderAt(at.y) + 1, w.PlayerPos.X < g.Position.X);
                r.color = new Color(1, 1, 1, g.Leaving ? Mathf.Clamp01(1 - (w.TimeMs - g.LeftMs) / 1200f) : w.TimeMs < g.StunnedUntilMs ? 0.5f : 0.95f);
            }
            int line = 0;
            foreach (Crow c in w.Crows)
            {
                if (n >= MostSoulThings) break;
                Vector2 at = c.Position.ToUnity();
                SpriteRenderer r = soulThings[n++];
                Put(r, c.Diving || (int)(time * 9 + c.Number) % 2 == 0 ? "soul_crow_1" : "soul_crow", at + new Vector2(0, 0.9f), WeatherOrder - 1, c.Dir.X < 0);
                r.color = Color.white;
                if (!c.Aiming || line >= crowLines.Length) continue;
                bool locked = c.PhaseMs + w.Souls.CrowAimMs - w.TimeMs <= w.Souls.CrowLockMs;
                Edge(crowLines[line++], at, at + c.Dir.ToUnity() * 10, locked ? 0.09f : 0.05f, locked ? Color.white : WarnRed);
            }
            foreach (Core.Vec2 s in w.Shards)
            {
                if (n >= MostSoulThings) break;
                Put(soulThings[n], "soul_shard", s.ToUnity() + new Vector2(0, 0.2f + 0.08f * Mathf.Sin(time * 6 + s.X)), OrderAt(s.Y) + 1);
                soulThings[n++].color = Color.white;
            }
            if (w.Incensed && n < MostSoulThings) { Put(soulThings[n], "soul_incense", playerAt + new Vector2(0.62f, -0.05f), OrderAt(playerAt.y) + 1, (int)(time * 2) % 2 == 0); soulThings[n++].color = Color.white; }
            if (w.AtPlain && w.CampFound && w.SoulsHelped > 0 && w.BorrowEnd != "sewn" && n < MostSoulThings) { Vector2 lid = w.CampAt.ToUnity() + new Vector2(0.1f, 0.5f); Put(soulThings[n], "soul_crate_child", lid, OrderAt(w.CampAt.Y) + 2); soulThings[n++].color = new Color(1, 1, 1, 0.9f); }
            for (int i = n; i < soulThings.Count; i++) soulThings[i].enabled = false;
            ShowEmptyBody(w);
            ShowBorrower(w);
        }

        void ShowCord(World w)
        {
            // It hangs loose close by and is pulled straight far away.
            Vector2 from = playerAt + Vector2.up * 0.9f, to = soulAt + Vector2.up * 1.1f, along = to - from;
            float far = along.magnitude, slack = Mathf.Lerp(0.5f, 0.04f, far / w.Souls.Cord);
            Vector2 side = far < 0.01f ? Vector2.up : new Vector2(-along.y, along.x) / far;
            for (int i = 0; i < CordPoints; i++)
            {
                float k = i / (CordPoints - 1f);
                cordAt[i] = from + along * k + side * (Mathf.Sin(k * Mathf.PI * 3 + time * 1.7f) * Mathf.Sin(k * Mathf.PI) * slack);
            }
            cord.positionCount = CordPoints;
            cord.SetPositions(cordAt);
            bool tight = far > w.Souls.FarFrom;
            cord.startWidth = 0.09f;
            cord.endWidth = 0.045f;
            cord.startColor = new Color(0.86f, 0.98f, 1, 0.9f);
            cord.endColor = tight ? new Color(1, 0.72f, 0.60f, 0.75f + 0.2f * Mathf.Sin(time * 9)) : new Color(0.55f, 0.88f, 1, 0.65f);
            cord.enabled = true;
        }

        void ShowThought(World w)
        {
            float k = soulArcAge / 0.2f, half = w.Souls.BladeArc * Mathf.Deg2Rad / 2;
            for (int i = 0; i < arc.Length; i++) arc[i] = soulAt + Vector2.up * 0.5f + Turn(Mathf.Lerp(soulArcAngle - half, soulArcAngle + half, i / (arc.Length - 1f))) * (w.Souls.BladeRange * (0.72f + 0.28f * k));
            soulArc.positionCount = arc.Length;
            soulArc.SetPositions(arc);
            soulArc.startWidth = soulArc.endWidth = 0.2f * (1 - k);
            soulArc.startColor = soulArc.endColor = new Color(0.86f, 1, 1, 1 - k);
            soulArc.enabled = true;
        }

        static Look LostLook(LostDef d) => Wardrobe.Runner(d.Kind == LostKind.Hide ? 2 : d.Land == Place.Plain ? 0 : 1);

        void ShowLost(World w, bool came, ref int n)
        {
            for (int i = 0; i < MostLost; i++)
            {
                LostSoul l = i < w.Lost.Count ? w.Lost[i] : null;
                bool person = l != null && l.Def.Kind != LostKind.Echo;
                if (lostRigs[i].gameObject.activeSelf != person) lostRigs[i].gameObject.SetActive(person);
                if (l == null) continue;
                Vector2 at = l.Position.ToUnity();
                if (!person)
                {
                    if (n >= MostSoulThings) continue;
                    Put(soulThings[n], (int)(time * 2.5f) % 2 == 0 ? "soul_note" : "soul_note_1", at + new Vector2(0, 0.7f), OrderAt(at.y) + 1);
                    float left = l.Step == 0 ? 1 : 1 - Mathf.Clamp01((w.TimeMs - l.StepMs) / (float)w.Souls.NoteMs);
                    soulThings[n++].color = new Color(1, 1, 1, 0.3f + 0.7f * left); // it fades as the sound does
                    if (!childRing.enabled) Lines.Ellipse(childRing, at, 0.9f, 0.6f, 0.05f, SoulQi, Mathf.Max(0.05f, left));
                    continue;
                }
                Vector2 was = lostLast[i];
                if (came || snap || Vector2.Distance(was, at) > 3) was = lostLast[i] = at;
                lostLast[i] = Vector2.Lerp(was, at, 1 - Mathf.Exp(-22 * Time.deltaTime));
                float gone = Vector2.Distance(was, lostLast[i]);
                lostStride[i] += gone * 4.2f;
                bool child = l.Def.Kind == LostKind.Hide, looks = child && w.ChildLooks, near = child && Core.Vec2.Distance(l.Position, w.SoulPos) <= w.Souls.ChildSees;
                lostRigs[i].Dress(LostLook(l.Def));
                lostRigs[i].Tint(l.HeldUntilMs > w.TimeMs ? new Color(1, 0.72f, 0.70f, 0.7f) : GhostTint);
                lostRigs[i].Show(lostLast[i], OrderAt(at.y), new Pose { Facing = child && !looks ? Facing.Back : FigureRig.FacingOf(l.Facing.ToUnity()), Moving = gone > 1e-4f, Stride = lostStride[i], Time = time + i * 1.7f });
                if (near)
                {
                    float warn = looks ? 1 : Mathf.Clamp01(1 - w.ChildLooksIn / (float)w.Souls.ChildFreeMs); // closes before it turns round
                    Lines.Ellipse(childRing, at, 1.1f, 0.74f, looks ? 0.11f : 0.05f, looks ? WarnRed : JadeQi, Mathf.Max(0.05f, warn));
                }
                if (l.Following)
                {
                    Vector2 home = w.LandMap.Ground.Points[l.Def.Home].ToUnity();
                    Lines.Ellipse(homeRing, home, w.Souls.HomeReach, w.Souls.HomeReach * 0.7f, 0.07f, new Color(1, 0.86f, 0.52f, 0.7f + 0.3f * Mathf.Sin(time * 4)));
                }
            }
        }

        void ShowEmptyBody(World w)
        {
            if (w.StormWantsHome || w.Soul == SoulPhase.Cast && w.Shards.Count == 0) { float r = 0.9f + 0.3f * Mathf.Sin(time * 9); Lines.Ellipse(bodyRing, playerAt, r, r * 0.66f, 0.1f, GoldQi); return; }
            if (w.Borrower != BorrowerState.None) return;
            if (w.Taking > 0) Lines.Ellipse(bodyRing, playerAt, 0.95f, 0.64f, 0.12f, WarnRed, Mathf.Max(0.05f, w.Taking));
            else if (w.Incensed) Lines.Ellipse(bodyRing, playerAt, 1.2f, 0.8f, 0.05f, new Color(1, 0.80f, 0.50f, 0.8f), Mathf.Max(0.05f, w.IncenseLeftMs / (float)w.Souls.IncenseMs));
        }

        void ShowBorrower(World w)
        {
            if (w.Borrower == BorrowerState.Winding)
            {
                float done = Mathf.Clamp01(w.BorrowerMs / (float)w.BorrowerWind);
                bool locked = w.BorrowerWind - w.BorrowerMs <= w.Souls.BorrowerLockMs;
                Color c = locked ? Color.white : WarnRed;
                if (w.BorrowerBlow == BorrowerBlow.Leap)
                {
                    Vector2 dir = w.BorrowerDir.ToUnity(), side = new Vector2(-dir.y, dir.x) * 0.9f, end = playerAt + dir * w.Souls.BorrowerLeap;
                    Edge(leapA, playerAt + side, end + side, locked ? 0.09f : 0.05f, c);
                    Edge(leapB, playerAt - side, end - side, locked ? 0.09f : 0.05f, c);
                    return;
                }
                bool whirl = w.BorrowerBlow == BorrowerBlow.Whirl;
                float reach = whirl ? w.Souls.BorrowerWhirl : w.Souls.BorrowerCut, half = whirl ? Mathf.PI : 60 * Mathf.Deg2Rad, aim = AngleOf(w.BorrowerDir);
                for (int i = 0; i < FanMesh.Rays; i++)
                {
                    borrowerFan.Inner[i] = borrowerFill.Inner[i] = 0;
                    borrowerFan.Outer[i] = reach;
                    borrowerFill.Outer[i] = reach * done;
                    borrowerFan.Alpha[i] = 0.26f;
                    borrowerFill.Alpha[i] = 0.4f;
                }
                borrowerFan.Show(playerAt, aim - half, aim + half, c, c);
                borrowerFill.Show(playerAt, aim - half, aim + half, WarnRed, WarnRed);
            }
            if (w.Borrower != BorrowerState.Open) return;
            // The stitches light up while it is off balance.
            for (int i = 0; i < seams.Length; i++)
            {
                Vector2 a = playerAt + new Vector2(-0.34f + i * 0.08f, 0.5f + i * 0.42f), b = playerAt + new Vector2(0.34f - i * 0.05f, 0.72f + i * 0.42f);
                Edge(seams[i], a, b, 0.06f + 0.05f * Mathf.Abs(Mathf.Sin(time * 14)), new Color(1, 0.42f, 0.42f));
            }
            float ring = 0.8f + 0.12f * Mathf.Sin(time * 12);
            Lines.Ellipse(bodyRing, playerAt, ring, ring * 0.66f, 0.09f, GoldQi);
        }

        void SoulEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.SoulLeft: case EventKind.SoulCast: Wave(at, 1.8f, SoulQi); bits.Burst(Bit.Qi, 26, at + Vector2.up * Body, 2, 0.8f, 0.12f); if (e.Kind == EventKind.SoulCast) Hit(0.1f, 0.14f); break;
                case EventKind.SoulCameHome: Wave(at, e.Tag == "saved" ? 3.4f : 1.2f, e.Tag == "saved" ? GoldQi : SoulQi); bits.Burst(e.Tag == "saved" ? Bit.Gold : Bit.Qi, e.Tag == "saved" ? 40 : 12, at + Vector2.up * Body, 1.8f, 0.6f, 0.12f); if (e.Tag == "taken" || e.Tag == "whole") { snap = true; prevPlayer = w.PlayerPos; } break;
                case EventKind.SoulDashed: bits.Burst(Bit.Qi, 12, at + Vector2.up * Body, 1, 0.5f, 0.11f); break;
                case EventKind.SoulStruck: soulArcAge = 0; soulArcAngle = AngleOf(w.SoulFacing); break;
                case EventKind.SoulHurt: bits.Burst(Bit.Qi, 24, at + Vector2.up * Body, 3, 0.5f, 0.13f); Hit(0.06f, 0.12f); break;
                case EventKind.WraithCame: bits.Burst(Bit.Shade, 10, at + Vector2.up * Body, 1, 0.8f, 0.3f); break;
                case EventKind.WraithCut: case EventKind.CrowCut: bits.Burst(Bit.Shade, 16, at + Vector2.up * Body, 2.4f, 0.5f, 0.26f); Hit(0.04f, 0.06f); break;
                case EventKind.WraithEnters: shake = Mathf.Max(shake, 0.06f); break;
                case EventKind.LostPecked: bits.Burst(Bit.Feather, 7, at + Vector2.up * Body, 1.6f, 0.7f, 0.5f); break;
                case EventKind.LostHome: Wave(at, 4, GoldQi); bits.Burst(Bit.Gold, 40, at + Vector2.up * 0.4f, 2, 1.6f, 0.12f); break;
                case EventKind.EchoHeard: Wave(at, 1.6f, SoulQi); break;
                case EventKind.ShardTaken: Wave(at, 0.8f, SoulQi); bits.Burst(Bit.Qi, 14, at, 1.6f, 0.5f, 0.12f); break;
                case EventKind.ChildFled: case EventKind.LostFled: bits.Burst(Bit.Mist, 14, at + Vector2.up * 0.4f, 1.6f, 0.6f, 0.2f); break;
                case EventKind.MindHeard: Wave(at, 0.9f, Violet); break;
                case EventKind.BorrowerStands: Wave(at, 2.4f, WarnRed); shake = Mathf.Max(shake, 0.12f); break;
                case EventKind.BorrowerStrikes: bits.Burst(Bit.Spark, 10, at + Vector2.up * Body, 2.6f, 0.35f, 0.1f); if (e.Amount == (int)BorrowerBlow.Whirl) Wave(at, w.Souls.BorrowerWhirl, WarnRed); shake = Mathf.Max(shake, 0.05f); break;
                case EventKind.ThreadSevered: bits.Burst(Bit.Gold, 22, at + Vector2.up * Body, 3, 0.6f, 0.13f); Hit(0.08f, 0.1f); break;
                case EventKind.BorrowerKneels: Wave(at, 4, GoldQi); break;
            }
        }
    }
}
