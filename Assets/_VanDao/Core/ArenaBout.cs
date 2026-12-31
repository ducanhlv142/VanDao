using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>One of the two on the stage while the player looks on.</summary>
    public sealed class StageFighter
    {
        public ArenaEntrant Who;
        /// <summary>Own hands and steel, before anything learned is added.</summary>
        public FoeDef Own, Now;
        public AdeptMove Art;
        public Vec2 Pos, Facing, Aim;
        public ShadePhase Phase = ShadePhase.Chase;
        public long PhaseMs, SlipMs = -10000, StruckMs = -10000, HeldMs;
        public int Hp, Shield, Outs, Touches;
        /// <summary>Stands there with nothing in front of the chest, and waits.</summary>
        public bool Open;
        internal readonly List<AdeptMove> kit = new List<AdeptMove>();
        internal int beat, volley;
        internal bool raised, opened, rushHit;
        internal float rushed;
        internal Vec2 slip;
        internal long touchMs = -10000;
        public float Left => Hp / (float)Own.Hp;
    }

    /// <summary>
    /// Two others on the stage. It runs by itself from its own dice, so the same two on the same day always end the same way, whether anybody watches or not.
    /// </summary>
    public sealed class StageBout
    {
        public const int MostMs = 100000;
        const float Body = 0.35f;
        public readonly StageFighter A, B;
        public readonly ArenaRule Rule;
        public readonly Realm Realm;
        /// <summary>Nobody meant this one to be won by the second of the two: see ArenaDef.Second.</summary>
        public readonly StageFighter Yields;
        public readonly List<FoeShot> Shots = new List<FoeShot>();
        public readonly List<FoeMark> Marks = new List<FoeMark>();
        public long TimeMs { get; private set; }
        public StageFighter Winner { get; private set; }
        /// <summary>down, out, touch or time.</summary>
        public string How { get; private set; }
        public bool Over => Winner != null;
        /// <summary>What is seen and heard, or null while nobody looks.</summary>
        public Action<EventKind, Vec2, int, string> Tell;
        readonly ArenaDef arena;
        readonly AdeptsDef adepts;
        StableRandom dice;
        readonly int gusts;
        readonly List<Column> posts;
        readonly Dictionary<object, StageFighter> from = new Dictionary<object, StageFighter>();

        public StageBout(ArenaDef arena, AdeptsDef adepts, ArenaEntrant a, ArenaEntrant b, FoeDef ownA, FoeDef ownB, Realm realm, ArenaRule rule, List<Column> posts, StableRandom dice, int gusts, ArenaEntrant yields = null)
        {
            this.arena = arena; this.adepts = adepts; this.dice = dice; this.posts = posts; this.gusts = gusts;
            Rule = rule; Realm = realm;
            A = Ready(a, ownA, -1); B = Ready(b, ownB, 1);
            Yields = yields == null ? null : yields == a ? A : B;
            Next(A); Next(B);
        }

        StageFighter Ready(ArenaEntrant e, FoeDef own, int side)
        {
            var f = new StageFighter { Who = e, Own = own, Now = own, Pos = World.RingAt + new Vec2(2.4f * side, 0), Facing = new Vec2(-side, 0), Hp = Math.Max(1, own.Hp * e.Fit / 100), Shield = adepts.Shield[(int)Realm] };
            f.kit.AddRange(World.KitOf(adepts, e.Element, Realm));
            return f;
        }

        public StageFighter Other(StageFighter f) => f == A ? B : A;
        public float Radius => arena.RadiusAt(Rule, TimeMs);

        void Set(StageFighter f, ShadePhase p)
        {
            f.Phase = p; f.PhaseMs = TimeMs;
            if (p == ShadePhase.Chase) Next(f);
            if (p == ShadePhase.Telegraph) f.raised = true;
        }
        void Next(StageFighter f)
        {
            if (f.beat > 0 && !f.raised) return;
            f.raised = false;
            f.Art = World.NextOf(f.kit, Realm, f.beat++);
            f.Now = World.Learned(f.Own, f.Art, Realm, adepts);
        }

        public void Tick()
        {
            if (Over) return;
            TimeMs += World.TickMs;
            TickOne(A); if (Over) return;
            TickOne(B); if (Over) return;
            TickAir(); if (Over) return;
            Vec2 wind = arena.WindAt(Rule, TimeMs, gusts);
            foreach (StageFighter f in new[] { A, B })
            {
                if (wind.LengthSq > 0) f.Pos += wind * (World.TickMs / 1000f);
                Edge(f); if (Over) return;
            }
            if (TimeMs >= MostMs) End(A.Left >= B.Left ? A : B, "time");
        }

        /// <summary>Whatever is left of it, at once.</summary>
        public void RunOut() { Tell = null; while (!Over) Tick(); }

        void TickOne(StageFighter f)
        {
            StageFighter o = Other(f);
            FoeDef foe = f.Now;
            Vec2 to = o.Pos - f.Pos;
            long gone = TimeMs - f.PhaseMs;
            if (f.Open) { f.Facing = to.NormalizedOr(f.Facing); if (gone > 6000) End(o, "open"); return; }
            if (TimeMs - f.SlipMs < 180) { f.Pos = Room(f.Pos + f.slip * (7.5f * World.TickMs / 1000f), true); return; }
            switch (f.Phase)
            {
                case ShadePhase.Chase:
                    bool far = World.IsFar(foe.Move);
                    bool ready = foe.Move == "charge" ? to.Length <= foe.Range * 0.85f && gone >= 400 : far ? to.Length <= foe.Range * 0.85f && gone >= 300 : foe.Move == "burst" ? to.Length <= 6 && gone >= 700 : to.Length <= foe.Range * 0.8f;
                    f.Facing = to.NormalizedOr(f.Facing);
                    if (ready) { f.Aim = foe.Move == "nova" ? f.Pos : o.Pos; Set(f, ShadePhase.Telegraph); break; }
                    if (to.Length > 0.9f) f.Pos = Room(f.Pos + f.Facing * (foe.Speed * World.TickMs / 1000f), true);
                    break;
                case ShadePhase.Telegraph:
                    if (gone < foe.TelegraphMs) break;
                    if (World.IsFar(foe.Move)) { Release(f, o); Set(f, ShadePhase.Recover); break; }
                    if (foe.Move == "charge") { f.rushed = 0; f.rushHit = false; Set(f, ShadePhase.Rush); break; }
                    bool burst = foe.Move == "burst" || foe.Move == "nova";
                    Tell?.Invoke(EventKind.ArenaBlow, burst ? f.Aim : f.Pos, (int)f.Who.Element, foe.Move);
                    Set(f, ShadePhase.Recover);
                    if (burst ? Vec2.Distance(f.Aim, o.Pos) <= foe.Range : Geometry.InArc(f.Pos, f.Facing, foe.Range, foe.Arc, o.Pos)) Strike(o, f, foe.Damage);
                    break;
                case ShadePhase.Rush:
                    float step = foe.Rush * World.TickMs / 1000f;
                    Vec2 next = Room(f.Pos + f.Facing * step, false);
                    bool crashed = Vec2.Distance(next, f.Pos) < step * 0.5f;
                    f.Pos = next; f.rushed += step;
                    if (!f.rushHit && Vec2.Distance(f.Pos, o.Pos) <= 1) { f.rushHit = true; Strike(o, f, foe.Damage); if (Over) return; }
                    if (crashed) f.HeldMs = TimeMs + foe.RecoverMs * 2;
                    if (crashed || f.rushed >= foe.Range) Set(f, ShadePhase.Recover);
                    break;
                case ShadePhase.Recover:
                    if (gone >= foe.RecoverMs && TimeMs >= f.HeldMs) Set(f, ShadePhase.Chase);
                    break;
            }
        }

        void Release(StageFighter f, StageFighter o)
        {
            Tell?.Invoke(EventKind.FoeArt, f.Pos, (int)f.Who.Element, f.Art.Id);
            f.volley++;
            foreach (FoeShot s in World.ShotsOf(f.Art, f.Now.Damage, f.Pos, f.Facing, TimeMs, f.volley)) { Shots.Add(s); from[s] = f; }
            foreach (FoeMark m in World.MarksOf(f.Art, f.Now.Damage, f.Pos, f.Facing, o.Pos, TimeMs)) { Marks.Add(m); from[m] = f; }
        }

        void TickAir()
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                if (i >= Shots.Count) continue;
                FoeShot s = Shots[i];
                StageFighter by = from[s], o = Other(by);
                float step = s.Speed * World.TickMs / 1000f;
                s.Position += s.Direction * step;
                s.Left -= step;
                bool hits = Vec2.Distance(s.Position, o.Pos) <= s.Radius + Body;
                if (!hits && s.Left > 0 && !posts.Exists(c => Vec2.Distance(c.Position, s.Position) < c.Radius)) continue;
                Shots.RemoveAt(i); from.Remove(s);
                Tell?.Invoke(EventKind.FoeShotEnded, s.Position, (int)s.Element, hits ? "hit" : "gone");
                if (!hits) continue;
                Shots.RemoveAll(x => x.Volley == s.Volley && from[x] == by && from.Remove(x));
                Strike(o, by, s.Damage);
                if (Over) return;
            }
            for (int i = 0; i < Marks.Count; i++)
            {
                FoeMark m = Marks[i];
                if (TimeMs < m.StrikeMs) continue;
                StageFighter by = from[m], o = Other(by);
                Marks.RemoveAt(i--); from.Remove(m);
                Tell?.Invoke(EventKind.FoeMarkStruck, m.Position, (int)m.Element, null);
                if (Vec2.Distance(m.Position, o.Pos) <= m.Radius) Strike(o, by, m.Damage);
                if (Over) return;
            }
        }

        void Strike(StageFighter o, StageFighter by, int damage)
        {
            if (TimeMs - o.SlipMs < 260) return;
            if (!o.Open && o.Phase != ShadePhase.Rush && dice.Next(100) < o.Who.Slip)
            {
                Vec2 away = (o.Pos - by.Pos).NormalizedOr(new Vec2(1, 0));
                o.slip = new Vec2(-away.Y, away.X) * (Vec2.Dot(new Vec2(-away.Y, away.X), World.RingAt - o.Pos) >= 0 ? 1 : -1);
                o.SlipMs = TimeMs;
                return;
            }
            o.StruckMs = TimeMs;
            int taken = Math.Min(o.Shield, damage);
            o.Shield -= taken;
            damage -= taken;
            Tell?.Invoke(taken > 0 ? o.Shield > 0 ? EventKind.FoeShieldHit : EventKind.FoeShieldBroke : EventKind.ArenaHit, o.Pos, taken + damage, o == A ? "a" : "b");
            if (damage <= 0) return;
            o.Hp = Math.Max(0, o.Hp - damage);
            if (o.Open || o.Hp == 0) { End(by, o.Open ? "open" : "down"); return; }
            if (Rule == ArenaRule.Touch && TimeMs - by.touchMs >= arena.TouchMs) { by.touchMs = TimeMs; if (++by.Touches >= arena.Touches) { End(by, "touch"); return; } }
            if (o != Yields || o.opened || o.Hp * 2 > o.Own.Hp) return;
            o.opened = o.Open = true;
            Set(o, ShadePhase.Recover);
            Tell?.Invoke(EventKind.ArenaOpened, o.Pos, 0, null);
        }

        Vec2 Room(Vec2 p, bool careful)
        {
            foreach (Column c in posts) { Vec2 d = p - c.Position; float min = c.Radius + Body; if (d.Length < min) p = c.Position + d.NormalizedOr(new Vec2(0, 1)) * min; }
            Vec2 off = p - World.RingAt;
            if (careful && off.Length > Radius - 0.15f) p = World.RingAt + off.NormalizedOr(new Vec2(1, 0)) * (Radius - 0.15f);
            return p;
        }

        void Edge(StageFighter f)
        {
            if (f.Phase == ShadePhase.Rush || Vec2.Distance(f.Pos, World.RingAt) <= Radius) return;
            f.Outs++;
            Tell?.Invoke(EventKind.ArenaOut, f.Pos, f.Outs, f == A ? "a" : "b");
            if (f.Outs >= arena.Outs) { End(Other(f), "out"); return; }
            foreach (StageFighter x in new[] { A, B }) { x.Pos = World.RingAt + new Vec2(x == A ? -1.6f : 1.6f, 0); if (!x.Open) Set(x, ShadePhase.Recover); }
            Shots.Clear(); Marks.Clear(); from.Clear();
        }

        void End(StageFighter who, string how)
        {
            Winner = who; How = how;
            Shots.Clear(); Marks.Clear();
            Tell?.Invoke(EventKind.ArenaDecided, who.Pos, 0, how);
        }
    }
}
