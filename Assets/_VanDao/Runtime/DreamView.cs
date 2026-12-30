using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Inside a dream: what walks there, what is about to land and where, the laws made visible, and the ways on. Reads the run and changes nothing in it.</summary>
    public sealed partial class StageView
    {
        static readonly Color DreamSky = new Color(0.80f, 0.80f, 0.96f), WarnWarm = new Color(1, 0.56f, 0.22f), WarnHot = new Color(1, 0.95f, 0.82f), OwnLight = new Color(0.62f, 0.92f, 1), YarnRed = new Color(1, 0.55f, 0.64f), TearBlue = new Color(0.60f, 0.76f, 1);
        static readonly Color[] FamilyLight = { new Color(1, 0.72f, 0.36f), new Color(0.72f, 0.58f, 1), new Color(0.40f, 0.80f, 1), new Color(0.62f, 1, 0.76f), new Color(1, 0.42f, 0.44f) };
        const int DreamLights = 8, FlowMarks = 26, RingPoints = 44;

        sealed class DreamBody { public FigureRig Rig; public Shape Who; public Vector2 Last; public float Stride; }

        Transform dreamRoot, dreamPeople, dreamFx;
        (DreamRun run, WildMap map, DreamPhase phase) dreamOf; // the map and not the number: two rooms in a row can carry the same one
        bool dreamShown;
        readonly List<DreamBody> dreamBodies = new List<DreamBody>();
        readonly List<SpriteRenderer> dreamThings = new List<SpriteRenderer>();
        readonly List<LineRenderer> dreamLines = new List<LineRenderer>(), dreamRings = new List<LineRenderer>();
        readonly List<FanMesh> dreamFans = new List<FanMesh>();
        readonly List<FigureRig> dreamSelves = new List<FigureRig>();
        readonly List<Light2D> dreamLights = new List<Light2D>();
        readonly Vector3[] gapRing = new Vector3[RingPoints];
        readonly Vector2[] flowMarks = new Vector2[FlowMarks];
        FigureRig sleeper;
        int thingsUsed, linesUsed, ringsUsed, fansUsed, selvesUsed, lightsUsed;

        void MakeDream(Transform people, Transform fx)
        {
            wildGround[Place.Dream] = bank.Make("ground_dream", wilds, GroundOrder);
            dreamRoot = new GameObject("Dream").transform;
            dreamRoot.SetParent(wilds, false);
            dreamPeople = people;
            dreamFx = fx;
            sleeper = FigureRig.Create(bank, "Sleeper", people);
            sleeper.gameObject.SetActive(false);
            for (int i = 0; i < DreamLights; i++) dreamLights.Add(LightAt(dreamRoot, Color.white));
            for (int i = 0; i < FlowMarks; i++) flowMarks[i] = new Vector2(i * 7.31f % 18, 0.4f + i * 3.17f % 7.8f);
        }

        void HideDream()
        {
            foreach (DreamBody b in dreamBodies) { b.Who = null; if (b.Rig.gameObject.activeSelf) b.Rig.gameObject.SetActive(false); }
            sleeper.gameObject.SetActive(false);
            thingsUsed = linesUsed = ringsUsed = fansUsed = selvesUsed = lightsUsed = 0;
            HideUnused();
            dreamShown = false;
        }

        void HideUnused()
        {
            for (int i = thingsUsed; i < dreamThings.Count; i++) dreamThings[i].enabled = false;
            for (int i = linesUsed; i < dreamLines.Count; i++) dreamLines[i].enabled = false;
            for (int i = ringsUsed; i < dreamRings.Count; i++) dreamRings[i].enabled = false;
            for (int i = fansUsed; i < dreamFans.Count; i++) dreamFans[i].Hide();
            for (int i = selvesUsed; i < dreamSelves.Count; i++) if (dreamSelves[i].gameObject.activeSelf) dreamSelves[i].gameObject.SetActive(false);
            for (int i = lightsUsed; i < dreamLights.Count; i++) dreamLights[i].enabled = false;
        }

        /// <summary>Another room is another floor plan, though the place is the same.</summary>
        bool DreamTurned(World w) => w.Dreaming && (dreamOf.run != w.Dream || dreamOf.map != w.Map(Place.Dream));

        // ---- one more of each, when there is none to spare ----

        SpriteRenderer DreamThing(string picture, Vector2 at, int order, bool lit = true)
        {
            if (thingsUsed == dreamThings.Count) dreamThings.Add(bank.Make(picture, dreamRoot, 0));
            SpriteRenderer r = dreamThings[thingsUsed++];
            r.sharedMaterial = lit ? bank.lit : bank.unlit;
            r.color = Color.white;
            r.transform.localRotation = Quaternion.identity;
            Put(r, picture, at, order);
            r.enabled = true;
            return r;
        }

        LineRenderer DreamLine(Vector2 from, Vector2 to, float wide, Color c, int order)
        {
            if (linesUsed == dreamLines.Count) dreamLines.Add(Lines.Make("Dream line " + linesUsed, dreamFx, bank.flat, 0, false));
            LineRenderer r = dreamLines[linesUsed++];
            r.positionCount = 2;
            r.SetPosition(0, from);
            r.SetPosition(1, to);
            r.startWidth = r.endWidth = wide;
            r.startColor = r.endColor = c;
            r.sortingOrder = order;
            r.enabled = true;
            return r;
        }

        LineRenderer DreamRing()
        {
            if (ringsUsed == dreamRings.Count) dreamRings.Add(Lines.Make("Dream ring " + ringsUsed, dreamFx, bank.flat, DangerEdgeOrder + 1, true));
            return dreamRings[ringsUsed++];
        }

        void DreamFan(Vector2 at, float from, float to, float reach, float alpha, Color c)
        {
            if (fansUsed == dreamFans.Count) dreamFans.Add(new FanMesh("Dream fan " + fansUsed, dreamFx, bank.flat, DangerFillOrder + 1));
            FanMesh f = dreamFans[fansUsed++];
            for (int i = 0; i < FanMesh.Rays; i++) { f.Inner[i] = 0; f.Outer[i] = reach; f.Alpha[i] = alpha; }
            f.Show(at, from, to, c, c);
        }

        void DreamLight(Vector2 at, float radius, Color c, float strength = 1)
        {
            if (lightsUsed == dreamLights.Count) return;
            Light2D l = dreamLights[lightsUsed++];
            l.transform.localPosition = at;
            l.pointLightOuterRadius = radius;
            l.color = c;
            l.intensity = strength * (1 + 0.05f * Mathf.Sin(time * 5.3f + at.x * 7));
            l.enabled = true;
        }

        // ---- what is about to land. Under the mirror each of these lands on the other side as well ----

        bool mirrored;
        static Vector2 Across(Vector2 at) => World.MirrorOf(at.ToCore()).ToUnity();
        static Color Edge(float done) => Color.Lerp(WarnWarm, WarnHot, done);

        void WarnCircle(Vector2 at, float reach, float done)
        {
            for (int side = 0; side < (mirrored ? 2 : 1); side++)
            {
                Vector2 p = side == 0 ? at : Across(at);
                DreamFan(p, 0, Mathf.PI * 2, reach, 0.16f, WarnWarm);
                DreamFan(p, 0, Mathf.PI * 2, reach * done, 0.34f, WarnWarm);
                Lines.Ellipse(DreamRing(), p, reach, reach, 0.04f + 0.04f * done, Edge(done));
            }
        }

        void WarnFan(Vector2 at, float aim, float arc, float reach, float done)
        {
            for (int side = 0; side < (mirrored ? 2 : 1); side++)
            {
                Vector2 p = side == 0 ? at : Across(at);
                float a = side == 0 ? aim : aim + Mathf.PI, half = arc * Mathf.Deg2Rad / 2;
                DreamFan(p, a - half, a + half, reach, 0.20f, WarnWarm);
                DreamFan(p, a - half, a + half, reach * done, 0.42f, WarnWarm);
                DreamLine(p, p + Turn(a - half) * reach, 0.04f, Edge(done), DangerEdgeOrder);
                DreamLine(p, p + Turn(a + half) * reach, 0.04f, Edge(done), DangerEdgeOrder);
            }
        }

        void WarnLane(Vector2 at, float aim, float length, float wide, float done)
        {
            for (int side = 0; side < (mirrored ? 2 : 1); side++)
            {
                Vector2 p = side == 0 ? at : Across(at), way = Turn(side == 0 ? aim : aim + Mathf.PI), across = new Vector2(-way.y, way.x) * wide;
                DreamLine(p, p + way * length, wide * 2, new Color(WarnWarm.r, WarnWarm.g, WarnWarm.b, 0.16f + 0.26f * done), DangerFillOrder + 1);
                foreach (int m in new[] { -1, 1 }) DreamLine(p + across * m, p + across * m + way * length, 0.04f, Edge(done), DangerEdgeOrder);
            }
        }

        // ---- the frame ----

        void ShowDream(World w, float dt)
        {
            if (!w.Dreaming) { if (dreamShown) HideDream(); return; }
            dreamShown = true;
            DreamRun d = w.Dream;
            dreamOf = (d, w.Map(Place.Dream), d.Phase);
            mirrored = d.Under(DreamLaw.Mirror);
            thingsUsed = linesUsed = ringsUsed = fansUsed = selvesUsed = lightsUsed = 0;
            ShowLaws(w, d, dt);
            ShowRoom(w, d);
            ShowDreamt(w, d);
            ShowFlying(w, d);
            HideUnused();
        }

        void ShowLaws(World w, DreamRun d, float dt)
        {
            // The floor itself says how the time runs, and whose night it is.
            SpriteRenderer floor = wildGround[Place.Dream];
            Color tone = d.Laws.Count == 0 ? Color.white : d.Laws[0] == DreamLaw.Current ? new Color(0.78f, 0.98f, 1) : d.Laws[0] == DreamLaw.Echo ? new Color(0.92f, 0.84f, 1) : d.Laws[0] == DreamLaw.Hunger ? new Color(1, 0.80f, 0.76f) : d.Laws[0] == DreamLaw.Still ? new Color(0.82f, 0.90f, 0.94f) : d.Laws[0] == DreamLaw.Beam ? new Color(0.62f, 0.62f, 0.78f) : new Color(0.98f, 0.96f, 1);
            if (d.Under(DreamLaw.Still) && !w.PlayerMoving && w.Action == PlayerAction.None) tone = Color.Lerp(tone, new Color(0.46f, 0.50f, 0.60f), 0.75f);
            floor.color = snap ? tone : Color.Lerp(floor.color, tone, 1 - Mathf.Exp(-9 * dt));

            if (d.Under(DreamLaw.Current))
            {
                // Before it pulls, short marks already lie the way it will go.
                float way = d.Clock / w.Dreams.FlowMs % 2 == 0 ? 1 : -1, pull = Mathf.Abs(d.Push.X) / w.Dreams.Flow, into = d.Clock % w.Dreams.FlowMs / (float)w.Dreams.CalmMs;
                for (int i = 0; i < FlowMarks; i++)
                {
                    flowMarks[i].x = Mathf.Repeat(flowMarks[i].x + 1 + way * pull * (2.4f + i % 4 * 0.5f) * dt, 20) - 1;
                    float l = pull > 0 ? 0.9f + i % 3 * 0.35f : 0.25f, alpha = pull > 0 ? 0.55f : 0.25f + 0.35f * Mathf.Clamp01(into);
                    DreamLine(flowMarks[i], flowMarks[i] + new Vector2(-way * l, 0), 0.045f, new Color(0.72f, 0.94f, 1, alpha), StainOrder + 1);
                    if (pull == 0) { DreamLine(flowMarks[i], flowMarks[i] + new Vector2(-way * 0.12f, 0.1f), 0.045f, new Color(0.72f, 0.94f, 1, alpha), StainOrder + 1); DreamLine(flowMarks[i], flowMarks[i] + new Vector2(-way * 0.12f, -0.1f), 0.045f, new Color(0.72f, 0.94f, 1, alpha), StainOrder + 1); }
                }
            }
            if (d.Under(DreamLaw.Beam))
            {
                Vector2 middle = World.DreamMiddle.ToUnity();
                float a = d.BeamAngle * Mathf.Deg2Rad, half = w.Dreams.BeamAngle * Mathf.Deg2Rad / 2;
                DreamFan(middle, a - half, a + half, 11, 0.24f, new Color(1, 0.93f, 0.70f));
                DreamFan(middle, 0, Mathf.PI * 2, 0.7f, 0.24f, new Color(1, 0.93f, 0.70f));
                foreach (int m in new[] { -1, 1 }) DreamLine(middle, middle + Turn(a + half * m) * 11, 0.04f, new Color(1, 0.93f, 0.70f, 0.55f), StainOrder + 2);
                for (int i = 1; i < 4; i++) DreamLight(middle + Turn(a) * (i * 2.1f), 1.2f + i * 0.9f, new Color(1, 0.93f, 0.70f), 0.8f);
            }
            if (d.Under(DreamLaw.Echo) && d.EchoAt.HasValue) Self(w, d.EchoAt.Value.ToUnity(), d.EchoFacing, new Color(0.62f, 0.42f, 0.86f, 0.72f), true);
            if (mirrored)
            {
                Self(w, Across(playerAt), new Core.Vec2(-w.PlayerFacing.X, -w.PlayerFacing.Y), new Color(0.74f, 0.88f, 1, 0.42f), w.PlayerMoving);
                DreamRingMark(World.MirrorOf(World.DreamMiddle).ToUnity() * 0.5f + World.DreamMiddle.ToUnity() * 0.5f, 0.22f, new Color(0.8f, 0.9f, 1, 0.6f));
            }
        }

        void DreamRingMark(Vector2 at, float size, Color c, float share = 1) => Lines.Ellipse(DreamRing(), at, size, size * 0.71f, 0.05f, c, share);

        /// <summary>The player once more: as they were a moment ago, on the other side, or left standing by a dash.</summary>
        void Self(World w, Vector2 at, Core.Vec2 facing, Color tint, bool moving)
        {
            if (selvesUsed == dreamSelves.Count) dreamSelves.Add(FigureRig.Create(bank, "Self " + selvesUsed, dreamPeople));
            FigureRig r = dreamSelves[selvesUsed++];
            if (!r.gameObject.activeSelf) r.gameObject.SetActive(true);
            r.Dress(Wardrobe.Player(flow.Catalog, flow.Session.Appearance, w));
            r.Tint(tint);
            Facing f = FigureRig.FacingOf(facing.ToUnity());
            r.Show(at, OrderAt(at.y) - 1, new Pose { Facing = f, Moving = moving, Stride = stridePlayer, Time = time, HasBlade = true, BladeAngle = FigureRig.RestAngle(f) });
        }

        void ShowRoom(World w, DreamRun d)
        {
            Vector2 middle = World.DreamMiddle.ToUnity();
            int beat = (int)(time * 6) % 3;
            bool asleepHere = d.Phase == DreamPhase.End;
            if (sleeper.gameObject.activeSelf != asleepHere) { sleeper.gameObject.SetActive(asleepHere); if (asleepHere) sleeper.Dress(Wardrobe.Dreamt(ShapeKind.Crowd, 0, d.Of)); }
            if (asleepHere)
            {
                sleeper.Show(middle, OrderAt(middle.y), new Pose { Facing = Facing.Front, Time = time, Tending = true });
                DreamLight(middle + Vector2.up * 0.6f, 4.2f, FamilyLight[0]);
                DreamRingMark(middle, 0.7f + 0.05f * Mathf.Sin(time * 3), new Color(1, 0.90f, 0.66f, 0.8f));
            }
            if (d.Phase == DreamPhase.Start || d.Phase == DreamPhase.Gift)
            {
                bool quiet = d.Kind == DreamRoom.Quiet && d.Room > 0;
                Color c = quiet ? new Color(0.80f, 0.86f, 1) : FamilyLight[(int)d.Family];
                if (quiet) DreamThing("dream_bed", middle + new Vector2(0, 0.35f), OrderAt(middle.y + 0.35f));
                else DreamThing("dream_light_" + beat, middle + new Vector2(0, 0.08f * Mathf.Sin(time * 2)), OrderAt(middle.y), false);
                DreamLight(middle + Vector2.up * 0.6f, 4.6f, c, 1.2f);
                DreamRingMark(middle, 0.55f + 0.06f * Mathf.Sin(time * 3), new Color(c.r, c.g, c.b, 0.85f));
            }
            else if (d.Kind == DreamRoom.Quiet) DreamThing("dream_bed_used", middle + new Vector2(0, 0.35f), OrderAt(middle.y + 0.35f));
            foreach (DreamDoor o in d.Doors)
            {
                Vector2 at = o.At.ToUnity();
                Color c = FamilyLight[(int)o.Family];
                DreamThing("dream_door", at + new Vector2(0, 0.25f), OrderAt(at.y + 0.25f));
                DreamThing("dream_sign_" + o.Room.ToString().ToLowerInvariant(), at + new Vector2(0, 2.35f + 0.04f * Mathf.Sin(time * 2 + at.x)), OrderAt(at.y), false);
                DreamRingMark(at, 0.6f + 0.05f * Mathf.Sin(time * 3), new Color(c.r, c.g, c.b, 0.9f));
                DreamLight(at + Vector2.up * 0.7f, 3.4f, c, 1.3f);
            }
            if (d.Phase == DreamPhase.Doors) { Vector2 back = World.DreamDoorway.ToUnity(); DreamRingMark(back, 0.5f, new Color(1, 1, 1, 0.45f + 0.15f * Mathf.Sin(time * 2))); DreamLight(back, 1.8f, Color.white, 0.6f); }
            if (d.Phase != DreamPhase.Play)
            {
                if (d.Kind == DreamRoom.Lamp && d.Phase == DreamPhase.Doors) LampStands(d, middle);
                return;
            }
            if (d.Kind == DreamRoom.Lamp) LampStands(d, middle);
            if (d.Kind == DreamRoom.Shards && d.Shard >= 0)
            {
                Vector2 at = d.ShardAt.ToUnity();
                float left = Mathf.Clamp01((d.ShardGoneMs - d.Clock) / (float)w.Dreams.ShardMs);
                SpriteRenderer r = DreamThing("dream_shard_" + new[] { 0, 1, 2, 1 }[(int)(time * 7) % 4], at + new Vector2(0, 0.08f * Mathf.Sin(time * 3)), OrderAt(at.y), false);
                r.color = new Color(1, 1, 1, left < 0.3f && (int)(time * 10) % 2 == 0 ? 0.45f : 1);
                Lines.Ellipse(DreamRing(), at, 0.8f, 0.8f, 0.06f, left < 0.3f ? new Color(1, 0.6f, 0.5f) : new Color(0.62f, 0.94f, 1), Mathf.Clamp(left, 0.03f, 0.999f));
                DreamLight(at + Vector2.up * 0.5f, 2.6f, new Color(0.62f, 0.94f, 1));
            }
        }

        void LampStands(DreamRun d, Vector2 middle)
        {
            int left = d.LampHp <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(3 * d.LampHp / (float)Mathf.Max(1, d.LampMost)), 1, 3);
            DreamThing("dream_lamp_" + left, middle, OrderAt(middle.y));
            if (left > 0) DreamLight(middle + Vector2.up * 0.9f, 2.4f + left * 0.9f, left == 1 ? new Color(0.62f, 0.80f, 1) : new Color(1, 0.78f, 0.46f), 1.2f);
        }

        DreamBody BodyOf(Shape s, DreamRun d)
        {
            DreamBody free = null;
            foreach (DreamBody b in dreamBodies) { if (b.Who == s) return b; if (b.Who == null) free = free ?? b; }
            if (free == null) dreamBodies.Add(free = new DreamBody { Rig = FigureRig.Create(bank, "Shape " + dreamBodies.Count, dreamPeople) });
            free.Who = s;
            free.Last = s.Position.ToUnity();
            free.Stride = s.Look;
            free.Rig.OverNothing = s.Kind == ShapeKind.Crowd && !s.Real;
            free.Rig.Dress(Wardrobe.Dreamt(s.Kind, s.Look, d.Of));
            free.Rig.gameObject.SetActive(true);
            return free;
        }

        void ShowDreamt(World w, DreamRun d)
        {
            foreach (DreamBody b in dreamBodies) if (b.Who != null && !d.Shapes.Contains(b.Who)) { b.Who = null; b.Rig.gameObject.SetActive(false); }
            foreach (Shape s in d.Shapes)
            {
                ShapeDef def = w.Dreams.Shapes[(int)s.Kind];
                float here = s.State == ShapeState.Rise ? Mathf.Clamp01((d.Clock - s.StateMs) / 700f) : s.Alive ? 1 : 1 - Mathf.Clamp01((w.TimeMs - s.GoneMs) / 700f);
                bool winds = s.State == ShapeState.Windup, held = d.Clock < s.StunMs, struck = w.TimeMs - s.StruckMs < 80;
                float done = winds ? Mathf.Clamp01((d.Clock - s.StateMs) / (float)def.WindupMs) : 1, aim = AngleOf(s.Facing);
                Vector2 at = s.Position.ToUnity();
                if (winds || s.State == ShapeState.Act) Warn(s, def, at, aim, done, winds);
                Color c = Color.white;
                if (s.Burns > 0) c = Color.Lerp(c, new Color(1, 0.62f, 0.34f), 0.4f + 0.25f * Mathf.Sin(time * 18));
                else if (d.Clock < s.SlowMs) c = new Color(0.60f, 0.84f, 1);
                if (held) c = Color.Lerp(c, new Color(0.7f, 0.7f, 0.8f), 0.6f);
                if (d.Under(DreamLaw.Beam)) c = w.InBeam(s.Position) ? Color.Lerp(c, new Color(1, 0.97f, 0.84f), 0.5f) : new Color(c.r * 0.62f, c.g * 0.62f, c.b * 0.74f, c.a);
                c.a = here;
                if (s.Burns > 0 && (int)(time * 12) != (int)((time - Time.deltaTime) * 12)) bits.Burst(Bit.Spark, 1, at + Vector2.up * Body, 0.8f, 0.4f, 0.08f);
                if (s.Kind >= ShapeKind.Giant && s.Kind != ShapeKind.Crowd) { ShowGreatShape(s, d, at, winds, struck, c); continue; }

                DreamBody b = BodyOf(s, d);
                Vector2 before = b.Last;
                b.Last = snap ? at : Vector2.Lerp(before, at, 1 - Mathf.Exp(-22 * Time.deltaTime));
                float gone = Vector2.Distance(before, b.Last);
                b.Stride += gone * 4.2f;
                Facing facing = FigureRig.FacingOf(s.Facing.ToUnity());
                float side = facing == Facing.Left ? 1 : -1, lean = struck ? 14 * side : winds ? s.Kind == ShapeKind.Rusher ? -16 * side : 8 * side : held ? 10 * Mathf.Sin(time * 16) : s.State == ShapeState.Act ? 18 * -side : 0;
                b.Rig.Tint(c);
                b.Rig.Lift = s.State == ShapeState.Rise ? 0 : !s.Alive ? 0.6f * (1 - here) : s.Kind == ShapeKind.Caller || s.Kind == ShapeKind.Weeper ? 0.08f + 0.05f * Mathf.Sin(time * 2 + s.Look) : 0;
                var p = new Pose { Facing = facing, Moving = gone > 1e-4f, Stride = b.Stride, Time = time + s.Look * 0.7f, Flash = struck, Lean = lean, Reaching = winds && s.Kind != ShapeKind.Cutter, Tending = s.Kind == ShapeKind.Weeper || s.State == ShapeState.Rise };
                if (s.Kind == ShapeKind.Cutter) { p.HasBlade = true; p.BladeAngle = winds ? aim + Mathf.Lerp(0.6f, 2.2f, done) : s.State == ShapeState.Recover && d.Clock - s.StateMs < 160 ? aim - 1.2f : FigureRig.RestAngle(facing); }
                b.Rig.Show(b.Last + new Vector2(0, b.Rig.Lift - (s.State == ShapeState.Rise ? 0.35f * (1 - here) : 0)), OrderAt(b.Last.y), p);
                if (s.Kind == ShapeKind.Weeper && s.Alive && s.Guards != null && s.Guards.Alive)
                {
                    // Whoever it cries for is held by a thread of tears, so that the eye finds the way back.
                    Vector2 to = s.Guards.Position.ToUnity();
                    DreamLine(b.Last + Vector2.up * 0.9f, to + Vector2.up * 0.7f, 0.05f, new Color(TearBlue.r, TearBlue.g, TearBlue.b, 0.55f + 0.25f * Mathf.Sin(time * 6)), DangerEdgeOrder);
                    Lines.Ellipse(DreamRing(), to, 0.62f, 0.44f, 0.05f, TearBlue);
                }
            }
        }

        void Warn(Shape s, ShapeDef def, Vector2 at, float aim, float done, bool winds)
        {
            switch (s.Kind)
            {
                case ShapeKind.Cutter: case ShapeKind.Crowd: if (winds) WarnFan(at, aim, 110, def.Range + 0.45f, done); break;
                case ShapeKind.Heavy: if (winds) WarnCircle(at, def.Range + 0.35f, done); break;
                case ShapeKind.Rusher: if (winds) WarnLane(at, aim, 5.5f, World.LaneWide, done); break;
                case ShapeKind.Caller: if (winds) DreamLine(at, at + Turn(aim) * (1.4f + 5 * done), 0.05f, new Color(1, 0.56f, 0.70f, 0.3f + 0.5f * done), DangerEdgeOrder); break;
                case ShapeKind.Core: if (winds) Lines.Ellipse(DreamRing(), at, 1.4f - 0.7f * done, 1.4f - 0.7f * done, 0.06f, new Color(1, 0.56f, 0.70f)); break;
                case ShapeKind.Giant:
                    if (!winds) break;
                    if (s.Step == 0) WarnCircle(at, def.Range + 0.35f, done);
                    else if (s.Step == 2) WarnLane(at, aim, 7, World.LaneWide, done);
                    else for (int i = 0; i < 2; i++) Lines.Ellipse(DreamRing(), at, 0.8f + (done + i * 0.5f) % 1 * 1.4f, 0.8f + (done + i * 0.5f) % 1 * 1.4f, 0.05f, new Color(0.80f, 0.74f, 1));
                    break;
            }
        }

        /// <summary>The ones too large or too round to be painted as a person.</summary>
        void ShowGreatShape(Shape s, DreamRun d, Vector2 at, bool winds, bool struck, Color c)
        {
            string picture = s.Kind == ShapeKind.Peg ? "dream_peg" : s.Kind == ShapeKind.Core ? s.Open ? "dream_core_open" : "dream_core" : s.Step == 2 && (winds || s.State == ShapeState.Act) ? "dream_giant_2" : winds ? "dream_giant_1" : "dream_giant_0";
            Vector2 shift = winds ? new Vector2(Mathf.Sin(time * 50) * 0.03f, 0) : s.Kind == ShapeKind.Giant ? new Vector2(0, s.Moving ? Mathf.Abs(Mathf.Sin(time * 5)) * 0.08f : 0) : Vector2.zero;
            SpriteRenderer r = DreamThing(picture, at + shift, OrderAt(at.y));
            r.flipX = s.Kind == ShapeKind.Giant && s.Facing.X < 0;
            r.color = struck ? new Color(1, 0.72f, 0.72f, c.a) : c;
            if (s.Kind == ShapeKind.Core && s.Alive) DreamLight(at + Vector2.up * 0.8f, s.Open ? 3.6f : 2.2f, YarnRed, s.Open ? 1.4f : 0.8f);
            if (s.Kind != ShapeKind.Peg || !s.Alive) return;
            Shape core = d.Shapes.Find(x => x.Kind == ShapeKind.Core && x.Alive);
            if (core == null) return;
            // Where the thread lies on the floor is where it cuts. While the peg still rises it does not, and is pale.
            bool sharp = s.State != ShapeState.Rise;
            Vector2 from = core.Position.ToUnity();
            for (int side = 0; side < (mirrored ? 2 : 1); side++)
            {
                Vector2 a = side == 0 ? from : Across(from), b = side == 0 ? at : Across(at);
                if (sharp) DreamLine(a, b, World.ThreadWide * 2, new Color(YarnRed.r, YarnRed.g, YarnRed.b, 0.18f), DangerFillOrder + 1);
                DreamLine(a, b, 0.07f, new Color(YarnRed.r, YarnRed.g, YarnRed.b, sharp ? 0.95f : 0.3f), DangerEdgeOrder);
            }
        }

        void ShowFlying(World w, DreamRun d)
        {
            foreach (DreamFall f in d.Falls)
            {
                float done = Mathf.Clamp01((d.Clock - f.FromMs) / (float)Mathf.Max(1, f.LandsMs - f.FromMs));
                Vector2 at = f.At.ToUnity();
                WarnCircle(at, f.Wide, done);
                for (int side = 0; side < (mirrored ? 2 : 1); side++) DreamThing("dream_star", (side == 0 ? at : Across(at)) + new Vector2(0, 9 * (1 - done) * (1 - done)), ParticleOrder, false).color = new Color(1, 1, 1, Mathf.Clamp01(done * 3 - 1));
            }
            foreach (DreamOrb o in d.Orbs)
            {
                Vector2 at = o.At.ToUnity();
                DreamThing(o.Mine ? "dream_orb_mine" : "dream_orb", at, DangerEdgeOrder + 2, false);
                if (mirrored && !o.Mine) DreamThing("dream_orb", Across(at), DangerEdgeOrder + 2, false).color = new Color(1, 1, 1, 0.7f);
            }
            foreach (DreamWave v in d.Waves)
                for (int side = 0; side < (mirrored ? 2 : 1); side++)
                {
                    // It is drawn with its hole in it, and the hole has two bright ends.
                    float gap = v.Gap * Mathf.Deg2Rad + side * Mathf.PI, half = World.GapWide * Mathf.Deg2Rad / 2;
                    Vector2 from = side == 0 ? v.From.ToUnity() : Across(v.From.ToUnity());
                    LineRenderer r = DreamRing();
                    for (int i = 0; i < RingPoints; i++) gapRing[i] = from + Turn(gap + half + (Mathf.PI * 2 - half * 2) * i / (RingPoints - 1)) * v.Radius;
                    r.loop = false;
                    r.positionCount = RingPoints;
                    r.SetPositions(gapRing);
                    r.startWidth = r.endWidth = 0.22f;
                    r.startColor = r.endColor = new Color(0.86f, 0.74f, 1, 0.9f * Mathf.Clamp01((15 - v.Radius) / 3));
                    r.enabled = true;
                    foreach (int m in new[] { -1, 1 }) DreamLine(from + Turn(gap + half * m) * Mathf.Max(0, v.Radius - 0.4f), from + Turn(gap + half * m) * (v.Radius + 0.4f), 0.1f, Color.white, DangerEdgeOrder + 1);
                }
            foreach (DreamWork x in d.Works)
            {
                Vector2 at = x.At.ToUnity();
                float done = Mathf.Clamp01((w.TimeMs - x.FromMs) / (float)Mathf.Max(1, x.AtMs - x.FromMs));
                if (x.Kind == DreamWorkKind.Burst) WarnCircle(at, World.BurstWide, done);
                else { Self(w, at, w.PlayerFacing, new Color(OwnLight.r, OwnLight.g, OwnLight.b, 0.7f), false); Lines.Ellipse(DreamRing(), at, 1.7f * done, 1.7f * done, 0.04f, new Color(OwnLight.r, OwnLight.g, OwnLight.b, 0.6f)); }
            }
        }

        void DreamEvent(GameEvent e)
        {
            Vector2 at = e.Position.ToUnity(), chest = at + Vector2.up * Body;
            switch (e.Kind)
            {
                case EventKind.DreamGift: Wave(at, 1.8f, NameLight); bits.Burst(Bit.Gold, 26, chest, 1.8f, 1, 0.12f); break;
                case EventKind.DreamRoomCleared: Wave(at, 4, NameLight); break;
                case EventKind.DreamRoomLost: bits.Burst(Bit.Shade, 24, chest, 1.8f, 0.9f, 0.3f); break;
                case EventKind.DreamWoke: Wave(at, 2.4f, Color.white); bits.Burst(Bit.Feather, 16, chest, 1.6f, 1.2f, 0.5f); break;
                case EventKind.ShapeRose: bits.Burst(Bit.Shade, 10, at + Vector2.up * 0.2f, 0.9f, 0.6f, 0.26f); break;
                case EventKind.ShapeStrikes: if (e.Tag == "heavy" || e.Tag == "giant" || e.Tag == "ring") { bits.Burst(Bit.Mist, 14, at + Vector2.up * 0.1f, 3, 0.5f, 0.22f); shake = Mathf.Max(shake, e.Tag == "heavy" ? 0.06f : 0.12f); } break;
                case EventKind.ShapeHit:
                    if (e.Tag == "burn") { bits.Burst(Bit.Spark, 4, chest, 1.2f, 0.4f, 0.09f); break; }
                    if (e.Tag == "tied") { bits.Burst(Bit.Spark, 6, chest, 1.6f, 0.3f, 0.09f); break; }
                    bits.Burst(Bit.Shade, 7, chest, 2, 0.4f, 0.22f); bits.Burst(Bit.Spark, 4, chest, 2.2f, 0.3f, 0.09f); if (e.Tag == "blade" || e.Tag == "peg") Hit(0.04f, 0.05f); break;
                case EventKind.ShapeFell: bits.Burst(Bit.Shade, 18, chest, 2.4f, 0.8f, 0.3f); bits.Burst(Bit.Feather, 5, chest, 1.6f, 0.9f, 0.4f); if (e.Tag == "giant" || e.Tag == "core") { Wave(at, 5, NameLight); Hit(0.12f, 0.16f); } else Hit(0.05f, 0.07f); break;
                case EventKind.OrbCut: bits.Burst(Bit.Spark, 9, at, 2.4f, 0.3f, 0.1f); break;
                case EventKind.StarFell: bits.Burst(Bit.Gold, 12, at + Vector2.up * 0.1f, 3, 0.45f, 0.11f); shake = Mathf.Max(shake, 0.03f); break;
                case EventKind.ShardCaught: Wave(at, 1.2f, OwnLight); bits.Burst(Bit.Qi, 18, at + Vector2.up * 0.4f, 1.8f, 0.7f, 0.12f); break;
                case EventKind.ShardFaded: bits.Burst(Bit.Shade, 10, at + Vector2.up * 0.4f, 0.8f, 0.7f, 0.2f); break;
                case EventKind.LampHurt: bits.Burst(Bit.Spark, 16, at + Vector2.up * 0.9f, 2.4f, 0.5f, 0.12f); shake = Mathf.Max(shake, 0.08f); break;
                case EventKind.DoubleCut: Wave(at, 1.7f, OwnLight); bits.Burst(Bit.Qi, 12, chest, 2.4f, 0.4f, 0.12f); break;
                case EventKind.RingCut: Wave(at, 2.2f, FamilyLight[(int)DreamFamily.Water]); bits.Burst(Bit.Splash, 14, at + Vector2.up * 0.3f, 3, 0.5f, 0.16f); break;
                case EventKind.CrescentCut: { Vector2 way = Turn(e.Amount * Mathf.Deg2Rad); for (int i = 1; i <= 10; i++) bits.Spawn(Bit.Qi, at + way * (i * 0.5f) + Vector2.up * 0.4f, way * 2.4f, 0.16f + i * 0.03f, 0.22f); break; }
                case EventKind.EchoStruck: { Vector2 way = Turn(e.Amount * Mathf.Deg2Rad); for (int i = -3; i <= 3; i++) bits.Spawn(Bit.Shade, at + Turn(e.Amount * Mathf.Deg2Rad + i * 0.25f) * 1.1f + Vector2.up * 0.4f, way, 0.3f, 0.24f); break; }
                case EventKind.KnotTied: Wave(at, 3.4f, YarnRed); shake = Mathf.Max(shake, 0.08f); break;
                case EventKind.KnotLoosed: Wave(at, 3, YarnRed); bits.Burst(Bit.Gold, 26, chest, 2.4f, 0.9f, 0.12f); Hit(0.08f, 0.1f); break;
            }
        }
    }
}
