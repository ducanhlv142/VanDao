using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    public enum ShapeKind { /* walks up and sweeps */ Cutter, /* keeps away and lets things go */ Caller, /* comes in a straight line */ Rusher, /* slow, and strikes the floor */ Heavy, /* does nothing itself, and as long as it cries another is hard to hurt */ Weeper,
        /* the knots */ Giant, Crowd, Core, /* what a thread is tied to */ Peg }
    public enum ShapeState { Rise, Walk, Windup, Act, Recover, Gone }

    /// <summary>Something in a dream. All its times are in the time of the dream, only the cuts are counted in the player's.</summary>
    public sealed class Shape
    {
        public ShapeKind Kind;
        public ShapeState State;
        public Vec2 Position, Facing = new Vec2(0, -1);
        public int Hp, HpMost, Look;
        public long StateMs;
        /// <summary>In the player's time, for the picture.</summary>
        public long GoneMs, StruckMs = -1000;
        /// <summary>The one a weeper cries for.</summary>
        public Shape Guards;
        /// <summary>Of the six, the one that throws a shadow.</summary>
        public bool Real;
        /// <summary>The knot in the middle, while nothing ties it.</summary>
        public bool Open;
        /// <summary>Which of its blows it is at. A giant has three.</summary>
        public int Step;
        public long SlowMs = -1, StunMs = -1;
        public int Burns;
        public bool Moving;
        internal long nextBurnMs, nextActMs;
        internal float gone, turn;
        internal bool done;
        internal int summoned;
        public bool Alive => State != ShapeState.Gone;
        public bool Melee => Kind == ShapeKind.Cutter || Kind == ShapeKind.Rusher || Kind == ShapeKind.Heavy || Kind == ShapeKind.Crowd;
    }

    public sealed class DreamOrb { public Vec2 At, Dir; public float Gone; /* turned round by the player */ public bool Mine; }
    public sealed class DreamFall { public Vec2 At; public float Wide; public long FromMs, LandsMs; }
    /// <summary>A ring that runs outward with one gap in it.</summary>
    public sealed class DreamWave { public Vec2 From; public float Radius, Gap; internal bool done; }
    public enum DreamWorkKind { /* the shadow a dash left standing */ Double, /* one of the six that was not the one */ Burst }
    public sealed class DreamWork { public DreamWorkKind Kind; public Vec2 At; public long FromMs, AtMs; public bool Again; }

    /// <summary>What moves in a dream, what breaks it, and what the six laws and the things picked up on the way do to both.</summary>
    public sealed partial class World
    {
        public const float GapWide = 38, OrbSpeed = 4.2f, OrbSize = 0.22f, ThreadWide = 0.26f, LaneWide = 0.55f, RingSpeed = 4.4f, BurstWide = 1.5f;
        const int BurnTimes = 3, BurnMs = 500, SlowMs = 1200, OpenMs = 6500;
        Vec2 dreamHitFrom;
        int cutMore, cutPower = -1;

        int StillUp { get { int n = 0; foreach (Shape s in Dream.Shapes) if (s.Alive) n++; return n; } }
        ShapeDef Of(Shape s) => Dreams.Shapes[(int)s.Kind];
        public static Vec2 MirrorOf(Vec2 at) => new Vec2(18 - at.X, 8.6f - at.Y);
        BoonDef Held(string id) => Dreaming && Dream.Has(id) ? Dreams.Boon(id) : null;

        // ---- what the player's own numbers become ----

        int DreamHp => Held(DreamBoons.Edge) is BoonDef b ? -b.B : 0;
        float DreamStride => Held(DreamBoons.Stride) is BoonDef b ? 1 + b.A / 100f : 1;
        int DreamDash(int ms) => Held(DreamBoons.Quick) is BoonDef b ? Math.Max(Tuning.DashMs, ms * (100 - b.A) / 100 / TickMs * TickMs) : ms;
        bool DreamVeiled => Held(DreamBoons.Veil) is BoonDef b && TimeMs - dashEndedMs < b.A;

        void DreamDashed()
        {
            if (Dream.Phase == DreamPhase.Play && Dream.Has(DreamBoons.Double)) Dream.Works.Add(new DreamWork { Kind = DreamWorkKind.Double, At = PlayerPos, FromMs = TimeMs, AtMs = TimeMs + 500 });
        }

        void DreamEvaded()
        {
            DreamRun d = Dream;
            if (TimeMs < d.evadedMs) return;
            d.evadedMs = TimeMs + 400;
            if (Held(DreamBoons.Answer) is BoonDef a) d.answerMs = TimeMs + a.B;
            if (Held(DreamBoons.Interest) is BoonDef h) PlayerHp = Math.Min(MaxHp, PlayerHp + h.A);
        }

        // ---- striking ----

        bool CutInDream(float range, float arc, int more)
        {
            cutMore = more;
            cutPower = -1;
            sweeping = true;
            Func<Vec2, bool> reaches = at => Geometry.InArc(PlayerPos, PlayerFacing, range + 0.25f, arc, at) && LineClear(PlayerPos, at);
            StrikeDream(reaches);
            sweeping = false;
            CutIce(PlayerPos, PlayerFacing, range, arc, true);
            bool landed = cutPower >= 0;
            DreamCutDone(landed);
            return landed;
        }

        /// <summary>After one sweep of the blade: what the sweep itself sets off.</summary>
        void DreamCutDone(bool landed)
        {
            DreamRun d = Dream;
            cutPower = -1;
            if (d.Phase != DreamPhase.Play) return;
            d.cutNow = true;
            d.slashes++;
            if (Held(DreamBoons.Crescent) is BoonDef c && d.slashes % 3 == 0) Crescent(PlayerFacing, c.A);
            if (!landed) return;
            d.answerMs = -1;
            d.landed++;
            if (Held(DreamBoons.Ring) is BoonDef r && d.landed % r.B == 0) WaterRing(r.A);
        }

        void Crescent(Vec2 way, int percent)
        {
            Vec2 from = PlayerPos, to = PlayerPos + way * 5;
            Emit(EventKind.CrescentCut, from, (int)(Math.Atan2(way.Y, way.X) * 180 / Math.PI));
            StrikeShapes(p => Geometry.DistancePointSegment(p, from, to) <= 0.6f, SlashDamage * percent / 100, false);
        }

        void WaterRing(int percent)
        {
            Vec2 from = PlayerPos;
            Emit(EventKind.RingCut, from);
            StrikeShapes(p => Vec2.Distance(p, from) <= 2.2f, SlashDamage * percent / 100, false);
            if (Held(DreamBoons.Storm) is BoonDef s) foreach (Vec2 way in new[] { new Vec2(1, 0), new Vec2(-1, 0), new Vec2(0, 1), new Vec2(0, -1) }) Crescent(way, s.A);
        }

        /// <summary>Whatever of the player's sweeps over the floor. A blade counts in full, everything else in part.</summary>
        void StrikeDream(Func<Vec2, bool> reaches)
        {
            if (!Dreaming || Dream.Phase != DreamPhase.Play) return;
            if (sweeping)
            {
                foreach (DreamOrb o in new List<DreamOrb>(Dream.Orbs))
                {
                    if (o.Mine || !reaches(o.At)) continue;
                    if (Dream.Has(DreamBoons.Turn)) { o.Mine = true; o.Gone = 0; Shape near = Nearest(o.At, s => true); o.Dir = near == null ? o.Dir * -1 : (near.Position - o.At).NormalizedOr(o.Dir * -1); }
                    else Dream.Orbs.Remove(o);
                    Emit(EventKind.OrbCut, o.At);
                }
                StrikeShapes(reaches, -1, true);
            }
            else StrikeShapes(reaches, SlashDamage * 60 / 100, false, true);
        }
        /// <summary>For the arts that strike once and hard.</summary>
        void StrikeDream(Func<Vec2, bool> reaches, int amount, int holdMs)
        {
            if (!Dreaming || Dream.Phase != DreamPhase.Play) return;
            StrikeShapes(reaches, amount, false);
            if (holdMs > 0) foreach (Shape s in Dream.Shapes) if (s.Alive && s.Kind < ShapeKind.Giant && reaches(s.Position)) Stun(s, holdMs);
        }
        bool sweeping;

        /// <summary>True when it reached at least one. An amount of -1 is the blade's own.</summary>
        bool StrikeShapes(Func<Vec2, bool> reaches, int amount, bool blade, bool lingering = false)
        {
            DreamRun d = Dream;
            bool any = false, mirror = d.Laws.Contains(DreamLaw.Mirror);
            foreach (Shape s in new List<Shape>(d.Shapes))
            {
                if (!s.Alive || !(reaches(s.Position) || mirror && reaches(MirrorOf(s.Position)))) continue;
                if (lingering && TimeMs - s.StruckMs < Dreams.StruckMs) continue;
                if (blade && cutPower < 0) { cutPower = CutPower() + cutMore; CutLanded(); }
                Strike(s, blade ? cutPower : amount, blade);
                any = true;
            }
            return any;
        }

        void Strike(Shape s, int amount, bool blade)
        {
            DreamRun d = Dream;
            s.StruckMs = TimeMs;
            if (s.Kind == ShapeKind.Crowd) { StrikeOneOfSix(s); return; }
            if (s.Kind == ShapeKind.Peg)
            {
                s.Hp--;
                Emit(EventKind.ShapeHit, s.Position, 1, "peg");
                if (s.Hp > 0) return;
                Fell(s);
                if (d.Shapes.Exists(x => x.Alive && x.Kind == ShapeKind.Peg)) return;
                Shape core = d.Shapes.Find(x => x.Kind == ShapeKind.Core && x.Alive);
                if (core == null) return;
                core.Open = true;
                Turn(core, ShapeState.Recover);
                Emit(EventKind.KnotLoosed, core.Position);
                return;
            }
            if (s.Kind == ShapeKind.Core && !s.Open) { Emit(EventKind.ShapeHit, s.Position, 0, "tied"); return; }
            int percent = 100;
            if (Held(DreamBoons.Edge) is BoonDef e && blade) percent += e.A;
            if (Held(DreamBoons.Brink) is BoonDef k && PlayerHp * 100 < MaxHp * k.B) percent += k.A;
            if (Held(DreamBoons.Heat) is BoonDef h && s.Burns > 0) percent += h.A;
            if (Held(DreamBoons.Heavy) is BoonDef w && d.Clock < s.SlowMs) percent += w.A;
            if (blade && TimeMs < d.answerMs) percent += 100;
            if (d.Laws.Contains(DreamLaw.Beam)) percent = percent * (InBeam(s.Position) ? Dreams.LitPercent : Dreams.DarkPercent) / 100;
            if (IsGuarded(s)) percent = percent * 30 / 100;
            if (blade)
            {
                if (d.Has(DreamBoons.Burn)) Ignite(s);
                Vec2 to = (PlayerPos - s.Position).NormalizedOr(Vec2.Zero);
                if (Held(DreamBoons.Pull) is BoonDef) { s.SlowMs = d.Clock + SlowMs; if (s.Kind < ShapeKind.Giant && Vec2.Distance(PlayerPos, s.Position) > 1) s.Position = Resolve(s.Position + to * 0.6f, Of(s).Size); }
                else if (s.Kind < ShapeKind.Giant && s.Kind != ShapeKind.Heavy && !PlayerInvulnerable) s.Position = Resolve(s.Position - to * 0.22f, Of(s).Size);
                if (s.Kind == ShapeKind.Caller && s.State == ShapeState.Windup) Turn(s, ShapeState.Recover);
            }
            Hurt(s, Math.Max(1, amount * percent / 100), blade ? "blade" : "");
        }

        void Hurt(Shape s, int amount, string how)
        {
            s.Hp = Math.Max(0, s.Hp - amount);
            Emit(EventKind.ShapeHit, s.Position, amount, how);
            if (s.Hp == 0) Fell(s);
        }

        void Ignite(Shape s) { if (s.Kind == ShapeKind.Peg || s.Kind == ShapeKind.Crowd) return; if (s.Burns == 0) s.nextBurnMs = TimeMs + BurnMs; s.Burns = BurnTimes; }
        bool IsGuarded(Shape s) => Dream.Shapes.Exists(w => w.Alive && w.Kind == ShapeKind.Weeper && w.Guards == s && w.State != ShapeState.Rise);
        public bool InBeam(Vec2 at)
        {
            if (!Dreaming) return false;
            Vec2 to = at - DreamMiddle;
            if (to.Length < 0.7f) return true;
            double turn = Dream.BeamAngle * Math.PI / 180;
            return Vec2.Dot(to.NormalizedOr(Vec2.Zero), new Vec2((float)Math.Cos(turn), (float)Math.Sin(turn))) >= Math.Cos(Dreams.BeamAngle * Math.PI / 360);
        }

        void Fell(Shape s)
        {
            DreamRun d = Dream;
            bool burning = s.Burns > 0;
            s.State = ShapeState.Gone;
            s.GoneMs = TimeMs;
            Emit(EventKind.ShapeFell, s.Position, d.Shapes.FindAll(x => x.Alive).Count, s.Kind.ToString().ToLowerInvariant());
            if (s.Kind == ShapeKind.Peg) return;
            if (d.Laws.Contains(DreamLaw.Hunger)) PlayerHp = Math.Min(MaxHp, PlayerHp + Dreams.HungerFeeds);
            if (burning && Held(DreamBoons.Hearth) is BoonDef h) PlayerHp = Math.Min(MaxHp, PlayerHp + h.A);
            if (burning && d.Has(DreamBoons.Spread)) foreach (Shape x in d.Shapes) if (x.Alive && Vec2.Distance(x.Position, s.Position) <= 2.5f) Ignite(x);
            if (s.Kind == ShapeKind.Weeper) foreach (Shape x in d.Shapes) if (x.Alive && x.Kind < ShapeKind.Giant) Stun(x, 1000);
            if (s.Kind == ShapeKind.Giant) foreach (Shape x in d.Shapes) if (x.Alive) { x.State = ShapeState.Gone; x.GoneMs = TimeMs; }
        }

        void Stun(Shape s, int ms) { if (s.State != ShapeState.Rise) Turn(s, ShapeState.Recover); s.StunMs = Math.Max(s.StunMs, Dream.Clock + ms); }
        void Turn(Shape s, ShapeState state) { s.State = state; s.StateMs = Dream.Clock; s.done = false; s.gone = 0; }
        Shape Nearest(Vec2 at, Predicate<Shape> which) { Shape best = null; foreach (Shape s in Dream.Shapes) if (s.Alive && which(s) && (best == null || Vec2.Distance(s.Position, at) < Vec2.Distance(best.Position, at))) best = s; return best; }

        // ---- being struck ----

        /// <summary>Whatever reaches the player here. Under the mirror it also reaches them from across the room.</summary>
        bool ReachesPlayer(Func<Vec2, bool> reaches) => reaches(PlayerPos) || Dream.Under(DreamLaw.Mirror) && reaches(MirrorOf(PlayerPos));

        void DreamHit(Vec2 from, int percent, string cause)
        {
            DreamRun d = Dream;
            if (d.fallen || TimeMs < d.graceMs) return;
            if (PlayerInvulnerable) { if (TimeMs >= d.evadedMs) Evaded(); return; }
            int amount = MaxHp * percent * (100 + Dreams.DamagePercent * (d.Depth - 1)) / 10000;
            if (Held(DreamBoons.Greed) is BoonDef g) amount += amount * g.B / 100;
            d.graceMs = TimeMs + Dreams.GraceMs;
            dreamHitFrom = from;
            DamagePlayer(Math.Max(1, amount), "dream." + cause);
            if (!d.fallen && Held(DreamBoons.Ripple) is BoonDef r) WaterRing(r.A);
        }

        // ---- the laws ----

        void TickLaws(float dt)
        {
            DreamRun d = Dream;
            if (d.Under(DreamLaw.Beam)) d.BeamAngle = d.Clock * Dreams.BeamTurn / 1000f % 360;
            d.Push = Vec2.Zero;
            if (d.Under(DreamLaw.Current) && d.Clock % Dreams.FlowMs >= Dreams.CalmMs)
            {
                d.Push = new Vec2(d.Clock / Dreams.FlowMs % 2 == 0 ? Dreams.Flow : -Dreams.Flow, 0);
                if (Action != PlayerAction.Dash) PlayerPos = Resolve(PlayerPos + d.Push * dt, Tuning.PlayerRadius);
                foreach (Shape s in d.Shapes) if (s.Alive && s.Kind < ShapeKind.Giant && s.State != ShapeState.Act) s.Position = Resolve(s.Position + d.Push * (dt * 0.6f), Of(s).Size);
            }
            if (d.Under(DreamLaw.Hunger) && d.Clock >= d.nextHungerMs) { d.nextHungerMs += Dreams.HungerMs; if (PlayerHp > 1) PlayerHp--; }
            if (d.Under(DreamLaw.Echo))
            {
                d.Trail.Add((PlayerPos, PlayerFacing, d.cutNow));
                if (d.Trail.Count > Dreams.EchoMs / TickMs)
                {
                    (Vec2 at, Vec2 facing, bool cut) = d.Trail[0];
                    d.Trail.RemoveAt(0);
                    d.EchoAt = at; d.EchoFacing = facing;
                    if (cut)
                    {
                        Emit(EventKind.EchoStruck, at, (int)(Math.Atan2(facing.Y, facing.X) * 180 / Math.PI));
                        StrikeShapes(p => Geometry.InArc(at, facing, SlashRange, SlashArc, p), SlashDamage / 2, false);
                    }
                    if (Vec2.Distance(at, PlayerPos) < 0.5f) DreamHit(at, Dreams.EchoPercent, "echo");
                }
            }
            d.cutNow = false;
        }

        // ---- things in the air and on the floor ----

        void TickWorks()
        {
            DreamRun d = Dream;
            foreach (DreamWork w in new List<DreamWork>(d.Works))
            {
                if (TimeMs < w.AtMs) continue;
                d.Works.Remove(w);
                if (w.Kind == DreamWorkKind.Burst)
                {
                    Emit(EventKind.StarFell, w.At, (int)(BurstWide * 100));
                    if (ReachesPlayer(p => Vec2.Distance(p, w.At) <= BurstWide)) DreamHit(w.At, Dreams.FallPercent, "burst");
                    continue;
                }
                Emit(EventKind.DoubleCut, w.At);
                bool lit = d.Has(DreamBoons.Kindled);
                foreach (Shape s in d.Shapes) if (lit && s.Alive && Vec2.Distance(s.Position, w.At) <= 1.7f) Ignite(s);
                StrikeShapes(p => Vec2.Distance(p, w.At) <= 1.7f, SlashDamage * Dreams.Boon(DreamBoons.Double).A / 100, false);
                if (d.Has(DreamBoons.Twice) && !w.Again) d.Works.Add(new DreamWork { Kind = w.Kind, At = w.At, FromMs = TimeMs, AtMs = TimeMs + 350, Again = true });
            }
            foreach (Shape s in new List<Shape>(d.Shapes))
            {
                if (!s.Alive || s.Burns == 0 || TimeMs < s.nextBurnMs) continue;
                s.Burns--;
                s.nextBurnMs = TimeMs + (d.Has(DreamBoons.Bellows) ? BurnMs / 2 : BurnMs);
                Hurt(s, Math.Max(1, SlashDamage * (Dreams.Boon(DreamBoons.Burn).A + (Held(DreamBoons.Bellows)?.A ?? 0)) / 100), "burn");
            }
        }

        void TickOrbs(float dt)
        {
            DreamRun d = Dream;
            for (int i = d.Orbs.Count - 1; i >= 0; i--)
            {
                DreamOrb o = d.Orbs[i];
                float step = OrbSpeed * (o.Mine ? 2.2f : 1) * dt;
                o.At += o.Dir * step + (o.Mine ? Vec2.Zero : d.Push * (dt * 0.5f));
                o.Gone += step;
                bool lost = o.Gone > 16 || o.At.X < 0 || o.At.Y < 0 || o.At.X > Floor.X || o.At.Y > Floor.Y || Map(Place.Dream).Solid.Exists(c => Vec2.Distance(c.Position, o.At) < c.Radius + OrbSize * 0.6f);
                if (!lost && o.Mine) { Shape hit = Nearest(o.At, s => true); if (hit != null && Vec2.Distance(hit.Position, o.At) < Of(hit).Size + OrbSize) { StrikeShapes(p => Vec2.Distance(p, o.At) < 0.75f, SlashDamage * Dreams.Boon(DreamBoons.Turn).A / 100, false); lost = true; } }
                else if (!lost && ReachesPlayer(p => Vec2.Distance(p, o.At) < Tuning.PlayerRadius + OrbSize)) { bool safe = PlayerInvulnerable; DreamHit(o.At, Dreams.Shapes[(int)ShapeKind.Caller].Percent, "orb"); lost = !safe; }
                if (lost && i < d.Orbs.Count && d.Orbs[i] == o) d.Orbs.RemoveAt(i);
                if (d.fallen) return;
            }
        }

        void TickFalls()
        {
            DreamRun d = Dream;
            foreach (DreamFall f in d.Falls.FindAll(f => d.Clock >= f.LandsMs))
            {
                d.Falls.Remove(f);
                Emit(EventKind.StarFell, f.At, (int)(f.Wide * 100));
                if (ReachesPlayer(p => Vec2.Distance(p, f.At) <= f.Wide)) DreamHit(f.At, Dreams.FallPercent, "star");
            }
        }

        void TickRings(float dt)
        {
            DreamRun d = Dream;
            foreach (DreamWave w in d.Waves)
            {
                w.Radius += RingSpeed * dt;
                if (w.done || !ReachesPlayer(p => Math.Abs(Vec2.Distance(p, w.From) - w.Radius) < 0.24f && !InGap(w, p))) continue;
                w.done = true;
                DreamHit(w.From, Dreams.Shapes[(int)ShapeKind.Giant].Percent, "ring");
            }
            d.Waves.RemoveAll(w => w.Radius > 15);
        }
        public static bool InGap(DreamWave w, Vec2 at)
        {
            Vec2 to = (at - w.From).NormalizedOr(new Vec2(1, 0));
            double turn = w.Gap * Math.PI / 180;
            return Vec2.Dot(to, new Vec2((float)Math.Cos(turn), (float)Math.Sin(turn))) >= Math.Cos(GapWide * Math.PI / 360);
        }

        // ---- shapes ----

        int HpOf(ShapeKind kind) => Math.Max(1, (int)(Dreams.Shapes[(int)kind].Hits * (10 + SlashDamage * 0.5f) * (100 + Dreams.HpPercent * (Dream.Depth - 1)) / 100));

        Shape AddShape(ShapeKind kind, Vec2 at)
        {
            int hp = kind == ShapeKind.Peg ? (int)Dreams.Shapes[(int)kind].Hits : HpOf(kind);
            var s = new Shape { Kind = kind, Position = at, Hp = hp, HpMost = hp, StateMs = Dream.Clock, Look = Dream.Shapes.Count + Dream.Room * 7, Facing = (PlayerPos - at).NormalizedOr(new Vec2(0, -1)) };
            Dream.Shapes.Add(s);
            Emit(EventKind.ShapeRose, at, 0, kind.ToString().ToLowerInvariant());
            return s;
        }
        /// <summary>For automatic runs and tests: one of them, here, already awake.</summary>
        public Shape RehearseShape(ShapeKind kind, Vec2 at) { Shape s = AddShape(kind, at); s.State = ShapeState.Walk; return s; }

        void Rise(StableRandom r, ShapeKind? wanted = null)
        {
            DreamRun d = Dream;
            int deep = d.Room + d.Depth;
            ShapeKind kind = wanted ?? ShapeKind.Cutter;
            if (wanted == null)
            {
                int caller = 22, rusher = deep >= 3 ? 22 : 8, heavy = deep >= 4 ? 16 : 0, weeper = deep >= 5 && !d.Shapes.Exists(s => s.Alive && s.Kind == ShapeKind.Weeper) ? 12 : 0;
                int at = r.Next(44 + caller + rusher + heavy + weeper);
                if ((at -= 44) >= 0) { kind = ShapeKind.Caller; if ((at -= caller) >= 0) { kind = ShapeKind.Rusher; if ((at -= rusher) >= 0) { kind = ShapeKind.Heavy; if (at - heavy >= 0) kind = ShapeKind.Weeper; } } }
            }
            AddShape(kind, FreeSpot(r, 3.6f));
        }

        Vec2 FreeSpot(StableRandom r, float fromPlayer)
        {
            for (int i = 0; ; i++)
            {
                var at = new Vec2(1 + r.Cm(16), 1 + r.Cm(6.6f));
                if (i < 100 && (Vec2.Distance(at, PlayerPos) < fromPlayer || Vec2.Distance(at, DreamMiddle) < 1.5f || Dream.Shapes.Exists(s => s.Alive && Vec2.Distance(s.Position, at) < 1))) continue;
                if (i < 200 && Map(Place.Dream).Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.6f)) continue;
                return Resolve(at, 0.4f);
            }
        }

        /// <summary>In the room with the lamp most of them come for the lamp. Whoever stands close to them is closer.</summary>
        Vec2 GoalOf(Shape s) => Dream.Kind == DreamRoom.Lamp && s.Kind != ShapeKind.Caller && s.Kind != ShapeKind.Weeper && (Vec2.Distance(PlayerPos, s.Position) > 1.9f || !PlayerAlive) ? DreamMiddle : PlayerPos;

        void TickShape(Shape s, float dt)
        {
            DreamRun d = Dream;
            ShapeDef def = Of(s);
            long at = d.Clock - s.StateMs;
            s.Moving = false;
            if (s.State == ShapeState.Rise) { if (at >= 700) Turn(s, ShapeState.Walk); return; }
            if (d.Clock < s.StunMs) return;
            if (s.Kind == ShapeKind.Giant) { TickGiant(s, def, at, dt); return; }
            if (s.Kind == ShapeKind.Core) { TickCore(s, def, at); return; }
            if (s.Kind == ShapeKind.Peg) return; // the knot carries them round
            float speed = def.Speed * (d.Clock < s.SlowMs ? 0.6f : 1);
            Vec2 goal = GoalOf(s), to = goal - s.Position;
            switch (s.State)
            {
                case ShapeState.Walk:
                    if (s.Kind == ShapeKind.Weeper) { Weep(s, speed, dt); return; }
                    if (s.Kind == ShapeKind.Crowd) { if (s.Real || at < 1600) { Circle(s, speed, dt); return; } }
                    bool near = to.Length <= def.Range && (s.Kind == ShapeKind.Heavy || LineClear(s.Position, goal));
                    if (near && (!s.Melee || Striking < 2 + (d.Depth + d.Room) / 4) && d.Clock >= s.nextActMs) { s.Facing = to.NormalizedOr(s.Facing); Turn(s, ShapeState.Windup); Emit(EventKind.ShapeWinds, s.Position, def.WindupMs, s.Kind.ToString().ToLowerInvariant()); return; }
                    if (s.Kind == ShapeKind.Caller && to.Length < 3.2f) Walk(s, s.Position - to, speed, dt);
                    else if (to.Length > def.Range * 0.8f || !near) Walk(s, goal, speed, dt);
                    else Circle(s, speed * 0.6f, dt);
                    return;
                case ShapeState.Windup:
                    // It looks at the player until the last third. After that it strikes where it was looking.
                    if (at < def.WindupMs * 2 / 3) s.Facing = to.NormalizedOr(s.Facing);
                    if (at < def.WindupMs) return;
                    Turn(s, ShapeState.Act);
                    if (s.Kind == ShapeKind.Rusher) { Emit(EventKind.ShapeStrikes, s.Position, 0, "rusher"); return; }
                    if (s.Kind == ShapeKind.Caller) LetGo(s, d.Depth >= 3 ? 3 : 1);
                    else if (s.Kind == ShapeKind.Heavy) ShapeBlow(s, p => Vec2.Distance(p, s.Position) <= def.Range + 0.35f, def.Percent, "heavy");
                    else ShapeBlow(s, p => Geometry.InArc(s.Position, s.Facing, def.Range + 0.45f, 110, p), def.Percent, "cutter");
                    Turn(s, ShapeState.Recover);
                    return;
                case ShapeState.Act: // only a rusher takes its time over it
                    float step = 9.5f * dt;
                    Vec2 next = Resolve(s.Position + s.Facing * step, def.Size);
                    s.gone += step;
                    s.Moving = true;
                    if (!s.done) Lane(s, s.Position, next, def.Percent);
                    bool stopped = Vec2.Distance(next, s.Position) < step * 0.4f;
                    s.Position = next;
                    if (stopped || s.gone >= 5.5f) Turn(s, ShapeState.Recover);
                    return;
                case ShapeState.Recover:
                    if (at < def.RecoverMs) return;
                    s.nextActMs = d.Clock + 200 + (s.Look * 137 + d.Clock) % 500;
                    Turn(s, ShapeState.Walk);
                    return;
            }
        }

        int Striking { get { int n = 0; foreach (Shape s in Dream.Shapes) if (s.Alive && s.Melee && (s.State == ShapeState.Windup || s.State == ShapeState.Act)) n++; return n; } }

        void Walk(Shape s, Vec2 goal, float speed, float dt)
        {
            Vec2 facing = s.Facing;
            s.Position = StepTowards(s.Position, goal, speed * dt, Of(s).Size, ref facing);
            s.Facing = facing;
            s.Moving = true;
        }
        void Circle(Shape s, float speed, float dt)
        {
            Vec2 to = PlayerPos - s.Position, side = new Vec2(-to.Y, to.X).NormalizedOr(new Vec2(1, 0)) * (s.Look % 2 == 0 ? 1 : -1);
            Walk(s, s.Position + side + to.NormalizedOr(Vec2.Zero) * (to.Length > 4 ? 0.6f : to.Length < 2.2f ? -0.6f : 0), speed * 0.7f, dt);
            s.Facing = to.NormalizedOr(s.Facing);
        }

        /// <summary>One blow: at the player, and at the lamp if there is one and it is under it.</summary>
        void ShapeBlow(Shape s, Func<Vec2, bool> reaches, int percent, string cause)
        {
            Emit(EventKind.ShapeStrikes, s.Position, 0, cause);
            if (Dream.Kind == DreamRoom.Lamp && reaches(DreamMiddle)) HurtLamp();
            if (ReachesPlayer(p => reaches(p) && (cause == "heavy" || cause == "giant" || LineClear(s.Position, p)))) DreamHit(s.Position, percent, cause);
        }

        void Lane(Shape s, Vec2 from, Vec2 to, int percent)
        {
            if (Dream.Kind == DreamRoom.Lamp && Geometry.DistancePointSegment(DreamMiddle, from, to) < LaneWide) { s.done = true; HurtLamp(); }
            if (!ReachesPlayer(p => Geometry.DistancePointSegment(p, from, to) < LaneWide)) return;
            s.done = true;
            DreamHit(from, percent, "rusher");
        }

        void HurtLamp()
        {
            DreamRun d = Dream;
            if (d.LampHp <= 0) return;
            d.LampHp--;
            Emit(EventKind.LampHurt, DreamMiddle, d.LampHp);
            if (d.LampHp == 0) d.Failed = true;
        }

        void LetGo(Shape s, int many)
        {
            Emit(EventKind.OrbLoosed, s.Position, many);
            for (int i = 0; i < many; i++) LooseOrb(s.Position, Math.Atan2(s.Facing.Y, s.Facing.X) + (i - (many - 1) / 2.0) * 0.32);
        }
        void LooseOrb(Vec2 from, double turn) { var way = new Vec2((float)Math.Cos(turn), (float)Math.Sin(turn)); Dream.Orbs.Add(new DreamOrb { At = from + way * 0.5f, Dir = way }); }

        void Weep(Shape s, float speed, float dt)
        {
            if (s.Guards == null || !s.Guards.Alive) s.Guards = Nearest(s.Position, x => x != s && x.Kind != ShapeKind.Weeper);
            Vec2 away = s.Position - PlayerPos;
            if (away.Length < 4) Walk(s, s.Position + away.NormalizedOr(new Vec2(1, 0)) + (s.Position.X < 1.5f || s.Position.X > 16.5f ? new Vec2(0, s.Position.Y > 4.3f ? -2 : 2) : Vec2.Zero), speed, dt);
            else if (s.Guards != null && Vec2.Distance(s.Position, s.Guards.Position) > 5) Walk(s, s.Guards.Position, speed * 0.6f, dt);
            else s.Facing = (PlayerPos - s.Position).NormalizedOr(s.Facing);
        }

        void KeepApart()
        {
            List<Shape> all = Dream.Shapes;
            for (int i = 0; i < all.Count; i++)
                for (int k = i + 1; k < all.Count; k++)
                {
                    Shape a = all[i], b = all[k];
                    if (!a.Alive || !b.Alive || a.Kind >= ShapeKind.Core || b.Kind >= ShapeKind.Core || a.State == ShapeState.Act || b.State == ShapeState.Act) continue;
                    Vec2 to = b.Position - a.Position;
                    float need = Of(a).Size + Of(b).Size;
                    if (to.Length >= need) continue;
                    Vec2 push = to.NormalizedOr(new Vec2(i % 2 == 0 ? 1 : -1, 0.3f)) * Math.Min(0.03f, (need - to.Length) / 2);
                    if (a.Kind != ShapeKind.Giant) a.Position = Resolve(a.Position - push, Of(a).Size);
                    if (b.Kind != ShapeKind.Giant) b.Position = Resolve(b.Position + push, Of(b).Size);
                }
        }

        // ---- the knots ----

        public int KnotNeeds => 3 + (Dream != null && Dream.Depth >= 4 ? 1 : 0);

        void TieKnot()
        {
            DreamRun d = Dream;
            if (d.Of == DreamDef.Nobody || d.Of == DreamDef.Own) d.Knot = d.Of == DreamDef.Own ? KnotKind.Giant : d.Knot;
            if (d.Knot == KnotKind.Giant) AddShape(ShapeKind.Giant, new Vec2(9, 6));
            else if (d.Knot == KnotKind.Crowd) SixAgain();
            else { AddShape(ShapeKind.Core, DreamMiddle); TiePegs(4); }
            Emit(EventKind.KnotTied, DreamMiddle, d.Depth, d.Knot.ToString().ToLowerInvariant());
        }

        void TickKnot()
        {
            DreamRun d = Dream;
            if (d.Knot == KnotKind.Crowd)
            {
                if (d.Caught >= KnotNeeds) { RoomDone(); return; }
                if (!d.Shapes.Exists(s => s.Alive && s.Real) && d.Clock >= d.nextSpawnMs) SixAgain();
                return;
            }
            if (d.Knot == KnotKind.Threads) CarryPegs();
            if (d.Phase == DreamPhase.Play && !d.Shapes.Exists(s => s.Alive && (s.Kind == ShapeKind.Giant || s.Kind == ShapeKind.Core))) RoomDone();
        }

        /// <summary>Six who look the same. Only one of them stands on the floor.</summary>
        void SixAgain()
        {
            DreamRun d = Dream;
            foreach (Shape s in d.Shapes) if (s.Alive) { s.State = ShapeState.Gone; s.GoneMs = TimeMs; }
            StableRandom r = DreamDice("six." + d.Caught + "." + d.Missed);
            int real = r.Next(6), turn = r.Next(360);
            for (int i = 0; i < 6; i++)
            {
                double a = (turn + i * 60) * Math.PI / 180;
                Shape s = AddShape(ShapeKind.Crowd, Resolve(DreamMiddle + new Vec2((float)Math.Cos(a) * 4.6f, (float)Math.Sin(a) * 2.5f), Dreams.Shapes[(int)ShapeKind.Crowd].Size));
                s.Real = i == real;
                s.nextActMs = d.Clock + 1200 + r.Next(2400);
                s.Look = i;
            }
        }

        void StrikeOneOfSix(Shape s)
        {
            DreamRun d = Dream;
            if (s.State == ShapeState.Rise) return;
            s.State = ShapeState.Gone;
            s.GoneMs = TimeMs;
            if (!s.Real)
            {
                d.Missed++;
                Emit(EventKind.ShapeFell, s.Position, 0, "false");
                d.Works.Add(new DreamWork { Kind = DreamWorkKind.Burst, At = s.Position, FromMs = TimeMs, AtMs = TimeMs + 600 });
                return;
            }
            d.Caught++;
            Emit(EventKind.KnotLoosed, s.Position, d.Caught, "true");
            foreach (Shape x in d.Shapes) if (x.Alive) { x.State = ShapeState.Gone; x.GoneMs = TimeMs; }
            d.nextSpawnMs = d.Clock + 900;
        }

        void TickGiant(Shape s, ShapeDef def, long at, float dt)
        {
            DreamRun d = Dream;
            float speed = def.Speed * (d.Clock < s.SlowMs ? 0.75f : 1);
            Vec2 to = PlayerPos - s.Position;
            int calls = s.Hp * 100 <= s.HpMost * 50 ? s.Hp * 100 <= s.HpMost * 25 && d.Depth >= 3 ? 2 : 1 : 0;
            if (s.summoned < calls) { s.summoned++; for (int i = 0; i < 2; i++) AddShape(ShapeKind.Cutter, FreeSpot(DreamDice("called." + s.summoned + "." + i), 3)); }
            switch (s.State)
            {
                case ShapeState.Walk:
                    if (at < 500 || to.Length > 2 && at < 1100) { Walk(s, PlayerPos, speed, dt); return; }
                    if (to.Length > 2.2f) s.turn++; // counted only from afar, or running up and striking would leave no turn for the ring
                    s.Step = to.Length <= 2.2f ? 0 : (int)s.turn % 2 == 0 ? 1 : 2; // the floor when close, else a ring and a run by turns
                    s.Facing = to.NormalizedOr(s.Facing);
                    Turn(s, ShapeState.Windup);
                    Emit(EventKind.ShapeWinds, s.Position, def.WindupMs, "giant." + s.Step);
                    return;
                case ShapeState.Windup:
                    if (at < def.WindupMs * 2 / 3) s.Facing = to.NormalizedOr(s.Facing);
                    if (at < def.WindupMs) return;
                    Turn(s, ShapeState.Act);
                    if (s.Step == 0) { ShapeBlow(s, p => Vec2.Distance(p, s.Position) <= def.Range + 0.35f, def.Percent * 5 / 4, "giant"); Turn(s, ShapeState.Recover); }
                    else if (s.Step == 1)
                    {
                        Emit(EventKind.ShapeStrikes, s.Position, 0, "ring");
                        // The gap is never straight ahead, and never so far round that nobody could get there.
                        double turn = Math.Atan2(to.Y, to.X) * 180 / Math.PI + (DreamDice("gap." + d.Clock).Next(2) == 0 ? 45 : -45);
                        d.Waves.Add(new DreamWave { From = s.Position, Gap = (float)turn });
                        Turn(s, ShapeState.Recover);
                    }
                    else Emit(EventKind.ShapeStrikes, s.Position, 0, "rusher");
                    return;
                case ShapeState.Act:
                    float step = 8.5f * dt;
                    Vec2 next = Resolve(s.Position + s.Facing * step, def.Size);
                    s.gone += step; s.Moving = true;
                    if (!s.done) Lane(s, s.Position, next, def.Percent);
                    bool stopped = Vec2.Distance(next, s.Position) < step * 0.4f;
                    s.Position = next;
                    if (stopped || s.gone >= 7) Turn(s, ShapeState.Recover);
                    return;
                default:
                    if (at >= def.RecoverMs) Turn(s, ShapeState.Walk);
                    return;
            }
        }

        void TiePegs(int many)
        {
            Dream.Left = many;
            for (int i = 0; i < many; i++) { Shape p = AddShape(ShapeKind.Peg, DreamMiddle); p.turn = 45 + i * 360f / many; }
            CarryPegs();
        }

        void CarryPegs()
        {
            DreamRun d = Dream;
            Shape core = d.Shapes.Find(s => s.Kind == ShapeKind.Core && s.Alive);
            if (core == null) return;
            foreach (Shape p in d.Shapes)
            {
                if (p.Kind != ShapeKind.Peg || !p.Alive) continue;
                double a = (p.turn + d.Clock * Dreams.Shapes[(int)ShapeKind.Peg].Speed * 10 / 1000f) * Math.PI / 180;
                p.Position = DreamMiddle + new Vec2((float)Math.Cos(a) * 6.4f, (float)Math.Sin(a) * 3);
                if (p.State == ShapeState.Rise) continue;
                Vec2 at = p.Position;
                if (ReachesPlayer(q => Vec2.Distance(q, core.Position) > 0.5f && Geometry.DistancePointSegment(q, core.Position, at) < ThreadWide)) DreamHit(PlayerPos, Dreams.Shapes[(int)ShapeKind.Peg].Percent, "thread");
            }
        }

        void TickCore(Shape s, ShapeDef def, long at)
        {
            DreamRun d = Dream;
            if (s.Open)
            {
                if (at < OpenMs) return;
                s.Open = false;
                TiePegs(Math.Max(2, d.Left - 1));
                Turn(s, ShapeState.Walk);
                Emit(EventKind.KnotTied, s.Position, d.Depth, "threads");
                return;
            }
            if (s.State != ShapeState.Windup) { if (at >= def.RecoverMs) { Turn(s, ShapeState.Windup); Emit(EventKind.ShapeWinds, s.Position, def.WindupMs, "core"); } return; }
            if (at < def.WindupMs) return;
            int many = 6 + d.Depth;
            Emit(EventKind.OrbLoosed, s.Position, many);
            double turn = d.Clock / 700.0;
            for (int i = 0; i < many; i++) LooseOrb(s.Position, turn + i * Math.PI * 2 / many);
            Turn(s, ShapeState.Walk);
        }
    }
}
