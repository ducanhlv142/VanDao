using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>
    /// One learned art. What the shared numbers mean differs a little from art to art:
    /// Damage is the blow (for the stance: the percent it turns aside), Gain is what a full charge, a wet target or each point of force adds
    /// (for the stance: force won), LastMs how long the thing stands (for lightning: until it falls), HoldMs how long somebody is held, wet, or pushes before it breaks.
    /// </summary>
    public sealed class ArtDef
    {
        public string Id;
        public Command Command;
        public int Qi, WindupMs, RecoveryMs, CooldownMs, Damage, Gain, LastMs, HoldMs;
        public float MoveFactor, Range, Radius, Arc;
    }

    /// <summary>Somebody who teaches an art, what must be true first and what it costs.</summary>
    public sealed class LessonDef { public ArtDef Art; public string FromId, Need; public int Coins, Merit, Days; }

    public sealed class ArtCatalog
    {
        /// <summary>In the order of the commands, from Command.HiddenEdge on.</summary>
        public static readonly string[] Ids =
        {
            "sword.hidden_edge", "sword.shadow_swap", "sword.three_stars",
            "talisman.water", "talisman.lightning", "talisman.ice_mirror", "talisman.reverse",
            "body.sink_mountain", "body.break_gate", "body.quake_step", "body.mend_blood",
            "wood.snare", "wood.sapling", "fire.lotus", "fire.crows", "earth.pillar", "earth.weight", "metal.needles", "metal.bell", "water.tide", "water.moon"
        };
        public const Command First = Command.HiddenEdge;

        public readonly ArtDef[] Arts = new ArtDef[Ids.Length];
        public readonly List<LessonDef> Lessons = new List<LessonDef>();
        public ElementRules Elements;

        public ArtDef this[Command c] => c >= First && (int)(c - First) < Arts.Length ? Arts[c - First] : null;
        public ArtDef Find(string id) => Array.Find(Arts, a => a.Id == id);

        /// <summary>Reads the parts of the abilities file that AbilityDef leaves alone. Books and teachers come from the folk.</summary>
        public static ArtCatalog Parse(string json, FolkCatalog folk)
        {
            var cat = new ArtCatalog();
            var root = new JsonObject(Json.Parse(json), "abilities");
            root.Ignore("abilities");
            int n = 0;
            foreach (object raw in root.List("arts"))
            {
                var o = new JsonObject(raw, "abilities.arts[" + n++ + "]");
                string id = o.String("id");
                int at = Array.IndexOf(Ids, id);
                if (at < 0) throw new DataException(o.Where + ".id: no such art " + id);
                if (cat.Arts[at] != null) throw new DataException(o.Where + ".id: duplicate " + id);
                int Whole(string key) => o.Has(key) ? o.Int(key, 0, 100000) : 0;
                int Ticks(string key) { int ms = o.Has(key) ? o.Int(key, 0, 600000) : 0; return ms % World.TickMs == 0 ? ms : throw new DataException(o.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
                float Length(string key, float max) => o.Has(key) ? o.Float(key, 0.05f, max) : 0;
                cat.Arts[at] = new ArtDef
                {
                    Id = id, Command = First + at, Qi = Whole("qi"), Damage = Whole("damage"), Gain = Whole("gain"),
                    WindupMs = Ticks("windupMs"), RecoveryMs = Ticks("recoveryMs"), CooldownMs = Ticks("cooldownMs"), LastMs = Ticks("lastMs"), HoldMs = Ticks("holdMs"),
                    Range = Length("range", 20), Radius = Length("radius", 10), Arc = Length("arcDegrees", 360), MoveFactor = o.Has("moveFactor") ? o.Float("moveFactor", 0, 1) : 0.35f
                };
                o.Done();
            }
            for (int i = 0; i < Ids.Length; i++) if (cat.Arts[i] == null) throw new DataException("abilities.arts: " + Ids[i] + " is missing");
            ArtDef Known(string id, string where) => cat.Find(id) ?? throw new DataException(where + ": no such art " + id);
            n = 0;
            foreach (object raw in root.List("lessons"))
            {
                var o = new JsonObject(raw, "abilities.lessons[" + n++ + "]");
                var l = new LessonDef { Art = Known(o.String("artId"), o.Where), FromId = o.String("fromId"), Need = o.StringOrNull("need"), Coins = o.Int("coins", 0, 100000), Merit = o.Int("merit", 0, 100000), Days = o.Int("days", 0, 1000) };
                if (l.FromId != World.FerrymanId && l.FromId != World.DuelistId && !folk.Villagers.Exists(v => v.Id == l.FromId) && !folk.Paths.People.Exists(v => v.Id == l.FromId)) throw new DataException(o.Where + ".fromId: nobody is " + l.FromId);
                o.Done();
                cat.Lessons.Add(l);
            }
            cat.Elements = ElementRules.Parse(root.Object("elements"), folk);
            root.Done();
            if (folk.Goods != null) foreach (ItemDef d in folk.Goods.Items) if (d.Teaches != null) Known(d.Teaches, "items." + d.Id + ".teaches");
            foreach (ArtDef a in cat.Arts)
                if (!cat.Lessons.Exists(l => l.Art == a) && (folk.Goods == null || !folk.Goods.Items.Exists(d => d.Teaches == a.Id)) && folk.Wilds?.Insight.Of(a.Id) == null) throw new DataException("abilities: " + a.Id + " cannot be learned anywhere");
            return cat;
        }
    }

    /// <summary>A sword of qi standing in the ground.</summary>
    public sealed class Stake { public Vec2 Position; public long GoneMs; }

    /// <summary>Water drawn on the ground. It carries lightning to whoever stands in it, the one who drew it too.</summary>
    public sealed class WaterStrip { public Vec2 From, To; public long GoneMs; public bool Frozen, Reversed; }

    public sealed class IceWall { public Vec2 Middle, Across; public long GoneMs; public readonly List<Column> Blocks = new List<Column>(); }

    public sealed class CalledBolt { public Vec2 Position; public long StrikeMs; }

    /// <summary>
    /// The arts besides the flying sword. Swords hold a place, talismans prepare the ground, the body trades blows for force.
    /// Nothing here runs in a world without arts, so a bare fight stays the same to the tick.
    /// </summary>
    public sealed partial class World
    {
        public const int MaxForce = 5, MaxJumps = 2, MaxStrips = 3, GatherMs = 800, IceBlocks = 5;
        const int ForceFadeMs = 4000, RootMs = 1200, StanceGraceMs = 250;
        const float IceBlockRadius = 0.28f, IceBlockGap = 0.5f, PullSpeed = 2.2f, WaterDrag = 0.7f, WetJump = 1.2f, NearestIce = 0.9f;

        /// <summary>Null in a bare fight.</summary>
        public ArtCatalog Arts { get; private set; }
        readonly bool[] knownArts = new bool[ArtCatalog.Ids.Length];
        readonly long[] artReadyMs = new long[ArtCatalog.Ids.Length];

        /// <summary>The art under way, from its first moment until the hands are free again.</summary>
        public ArtDef Casting { get; private set; }
        int artRestMs;
        Vec2 aimAt;

        public Stake Marker { get; private set; }
        public readonly List<Stake> Stars = new List<Stake>();
        public bool StarsClosed { get; private set; }
        public readonly List<WaterStrip> Strips = new List<WaterStrip>();
        public readonly List<CalledBolt> Calls = new List<CalledBolt>();
        public IceWall Ice { get; private set; }
        List<Column> columnsWithIce;
        List<Column> columnsUnderIce;

        /// <summary>What a body wins by standing its ground and landing cuts. It fades when nothing happens.</summary>
        public int Force { get; private set; }
        long forceFadesMs, foeHeldUntilMs, foeRootedUntilMs, foeWetUntilMs;
        int foePushMs;

        public bool FoeWet => TimeMs < foeWetUntilMs;
        public bool FoeRooted => TimeMs < foeRootedUntilMs;
        public bool FoeHeld => TimeMs < foeHeldUntilMs;

        // ---- learning ----

        public bool KnowsArt(Command c) => c >= ArtCatalog.First && (int)(c - ArtCatalog.First) < knownArts.Length && knownArts[c - ArtCatalog.First];
        public long ArtReadyAt(Command c) => artReadyMs[c - ArtCatalog.First];
        internal void RestoreArt(Command c, long readyMs) { knownArts[c - ArtCatalog.First] = true; artReadyMs[c - ArtCatalog.First] = readyMs; }
        bool KnowsBody => KnowsArt(Command.SinkMountain) || KnowsArt(Command.BreakGate) || KnowsArt(Command.QuakeStep) || KnowsArt(Command.MendBlood);

        internal bool LearnArt(Command c)
        {
            if (Arts == null || Arts[c] == null || KnowsArt(c)) return false;
            knownArts[c - ArtCatalog.First] = true;
            return true;
        }

        /// <summary>What this person would teach right now, whether or not it can be paid.</summary>
        public List<LessonDef> LessonsFrom(string id) =>
            Arts == null || !Free || Shuns(id) ? new List<LessonDef>() : Arts.Lessons.FindAll(l => l.FromId == id && !KnowsArt(l.Art.Command) && Meets(l.Need, id));

        /// <summary>The house takes merit from its own people and coins from everybody else.</summary>
        public bool PaysInMerit(LessonDef l) => l.Merit > 0 && Disciple;
        public bool CanLearn(LessonDef l) => LessonsFrom(l.FromId).Contains(l) && (PaysInMerit(l) ? Merit >= l.Merit : Coins >= l.Coins);

        public bool Learn(LessonDef l)
        {
            if (!CanLearn(l)) return false;
            if (PaysInMerit(l)) Merit -= l.Merit; else Coins -= l.Coins;
            PassDays(l.Days);
            return LearnArt(l.Art.Command);
        }

        public bool CanRead(Item i) => Arts != null && Free && Bag.Contains(i) && i.Def.Teaches != null && !KnowsArt(Arts.Find(i.Def.Teaches).Command);
        /// <summary>A day over one sheet. It is used up: what is left of it is in the reader.</summary>
        public void Read(Item i)
        {
            if (!CanRead(i)) return;
            LearnArt(Arts.Find(i.Def.Teaches).Command);
            Lose(i);
            PassDays(1);
        }

#if VANDAO_DEV
        /// <summary>For the start-up check only: every art, ready, with force to spend.</summary>
        public void RehearseArts() { foreach (ArtDef a in Arts.Arts) { LearnArt(a.Command); artReadyMs[a.Command - ArtCatalog.First] = 0; } QiMilli = MaxQi * 1000; GainForce(MaxForce); }
#endif

        /// <summary>For the tests.</summary>
        internal void RehearseForce(int n) { Force = n; forceFadesMs = TimeMs + ForceFadeMs; }
        internal void Settled(FolkCatalog folk) => Arts = folk.Arts;

        // ---- starting ----

        void TryArt(Vec2 aim)
        {
            ArtDef a = Arts?[buffered];
            if (a == null || !KnowsArt(a.Command) || OnRiver) { buffered = Command.None; return; }
            if (Rests(a)) { Refuse("cooldown"); return; }
            if (QiMilli < QiCost(a)) { Refuse("no_qi"); return; }
            if (a.Command == Command.HiddenEdge && Sword != SwordLeg.None) { Refuse("sword_away"); return; }
            if ((a.Command == Command.BreakGate || a.Command == Command.MendBlood) && Force == 0) { Refuse("no_force"); return; }
            if (a.Command == Command.MendBlood && PlayerHp >= MaxHp) { Refuse("unhurt"); return; }
            if (a.Command == Command.Reverse && !Readable(out _, out _, out _)) { Refuse("nothing_to_read"); return; }
            buffered = Command.None;
            PlayerFacing = aim;
            Casting = a;
            Begin(a.Command == Command.HiddenEdge ? PlayerAction.Sheathed : a.Command == Command.SinkMountain ? PlayerAction.Braced : PlayerAction.ArtWindup);
            if (Action == PlayerAction.Braced) Cool(a);
            Emit(EventKind.ArtStarted, PlayerPos, 0, a.Id);
        }

        void Cool(ArtDef a) => artReadyMs[a.Command - ArtCatalog.First] = TimeMs + a.CooldownMs;

        /// <summary>Like the flying sword, an art is paid for when it leaves the hand.</summary>
        void Pay(ArtDef a)
        {
            if (a.Qi == 0) return;
            QiMilli -= QiCost(a);
            QiRegenFromMs = TimeMs + Tuning.QiRegenDelayMs;
        }

        void Rest(int ms) { artRestMs = ms; Begin(PlayerAction.ArtRecovery); }

        void RunArt(PlayerInput input, Vec2 aim)
        {
            aimAt = input.AimPoint;
            switch (Action)
            {
                case PlayerAction.ArtWindup when ActionElapsedMs >= Casting.WindupMs:
                    if (QiMilli < QiCost(Casting)) { LoseArt(); break; } // the shell drank it meanwhile
                    Rest(ReleaseArt(Casting));
                    break;
                case PlayerAction.ArtRecovery when ActionElapsedMs >= artRestMs:
                case PlayerAction.Braced when ActionElapsedMs >= Casting.LastMs:
                    Begin(PlayerAction.None);
                    break;
                case PlayerAction.Sheathed:
                    PlayerFacing = aim;
                    if (buffered == Command.HiddenEdge || buffered == Command.Slash) { buffered = Command.None; DrawEdge(Casting); }
                    else if (ActionElapsedMs >= Casting.LastMs || ActionElapsedMs > StanceGraceMs && input.Move.LengthSq > 0.01f) LoseArt();
                    break;
            }
        }

        void LoseArt()
        {
            Emit(EventKind.ArtLost, PlayerPos, 0, Casting.Id);
            Begin(PlayerAction.None);
        }

        /// <summary>Does it, and returns how long the hands are busy afterwards.</summary>
        int ReleaseArt(ArtDef a)
        {
            int rest = a.RecoveryMs;
            if (IsSpell(a.Command)) { Emit(EventKind.ArtReleased, CastSpell(a), 0, a.Id); return rest; }
            Vec2 at = PlayerPos;
            switch (a.Command)
            {
                case Command.ShadowSwap:
                    Pay(a);
                    if (!Swap(a)) { Marker = new Stake { Position = CastPoint(a.Range), GoneMs = TimeMs + a.LastMs }; at = Marker.Position; }
                    else Cool(a);
                    break;
                case Command.ThreeStars:
                    Pay(a);
                    at = PlantStar(a);
                    break;
                case Command.Water:
                    Pay(a); Cool(a);
                    Vec2 way = (aimAt - PlayerPos).NormalizedOr(PlayerFacing);
                    AddStrip(PlayerPos + way * 0.6f, CastPoint(a.Range, PlayerPos + way * a.Range), a.LastMs);
                    break;
                case Command.Lightning:
                    Pay(a); Cool(a);
                    at = CastPoint(a.Range);
                    Calls.Add(new CalledBolt { Position = at, StrikeMs = TimeMs + a.LastMs });
                    break;
                case Command.IceMirror:
                    Pay(a); Cool(a);
                    RaiseIce(a);
                    at = Ice.Middle;
                    break;
                case Command.Reverse:
                    if (!Readable(out Bolt bolt, out IceWall ice, out WaterStrip strip)) { Emit(EventKind.ArtLost, PlayerPos, 0, a.Id); return rest; } // it was gone before the last word: nothing is paid
                    Pay(a); Cool(a);
                    at = TurnOver(a, bolt, ice, strip);
                    break;
                case Command.BreakGate:
                    Cool(a);
                    int force = Force;
                    Force = 0;
                    if (Strikes(a, a.Damage + a.Gain * force)) rest = 250; // a miss leaves the whole side open
                    break;
                case Command.QuakeStep:
                    Pay(a); Cool(a);
                    Quake(a);
                    break;
                case Command.MendBlood:
                    Cool(a);
                    int healed = Math.Min(MaxHp - PlayerHp, a.Gain * Force);
                    Force = 0;
                    PlayerHp += healed;
                    Emit(EventKind.ArtReleased, PlayerPos, healed, a.Id);
                    return rest;
            }
            Emit(EventKind.ArtReleased, at, 0, a.Id);
            return rest;
        }

        /// <summary>Where the aim falls: within range, on this side of anything solid.</summary>
        Vec2 CastPoint(float range) => CastPoint(range, aimAt);
        Vec2 CastPoint(float range, Vec2 goal)
        {
            Vec2 to = goal - PlayerPos, way = to.NormalizedOr(PlayerFacing), last = PlayerPos;
            float far = Math.Min(range, to.Length);
            for (float d = 0.1f; d <= far + 1e-3f; d += 0.1f)
            {
                Vec2 p = PlayerPos + way * d;
                if (p.X < 0.2f || p.X > Floor.X - 0.2f || p.Y < 0.2f || p.Y > Floor.Y - 0.2f) break;
                bool solid = false;
                foreach (Column c in Columns) solid |= Vec2.Distance(p, c.Position) < c.Radius + 0.1f;
                if (solid) break;
                last = p;
            }
            return last;
        }

        // ---- whoever stands against the player ----

        bool FoeAt(out Vec2 at)
        {
            at = ShadeHere ? ShadePos : DuelistPos;
            return ShadeHere || AtLanding && DuelistAlive;
        }

        /// <summary>What lies on the ground does nothing to a man who has put his sabre down.</summary>
        bool EnemyAt(out Vec2 at) => FoeAt(out at) && (ShadeHere || Duelist != DuelistState.Peace);

        /// <summary>False when somebody at peace turned it aside.</summary>
        bool StrikeFoe(int amount, string cause)
        {
            if (ShadeHere) { DamageShade(amount); return true; }
            if (!AtLanding || !DuelistAlive || CatchesBlow(false, true)) return false;
            DamageDuelist(amount, cause);
            return true;
        }

        /// <summary>Breaks off whatever he was doing and leaves him open. A man at his lamp is not in a stance that could be broken.</summary>
        void HoldFoe(int ms)
        {
            if (!EnemyAt(out Vec2 at) || GreatUnder) return;
            if (ShadeHere) { SetShade(ShadePhase.Recover); GreatHidden = followUp = false; pullMs = 0; }
            else if (Duelist == DuelistState.ToLamp || Duelist == DuelistState.TendLamp) return;
            else SetDuelist(DuelistState.Recover);
            if (FightsWarden) ms = Math.Min(ms, Pier.HoldMost);
            if (FightsGreat) ms = Math.Min(ms, Greats.HoldMostMs);
            foeHeldUntilMs = FightsWarden || FightsGreat ? Math.Max(foeHeldUntilMs, TimeMs + ms) : TimeMs + ms;
            Emit(EventKind.FoeHeld, at, ms);
        }

        /// <summary>How a foe walks: slower in water, not at all in ice, and against a wall only until it breaks.</summary>
        Vec2 FoeStep(Vec2 from, Vec2 goal, float step, float radius, ref Vec2 facing)
        {
            if (Arts == null || !ShadeHere && Duelist == DuelistState.Peace) return StepTowards(from, goal, step, radius, ref facing);
            if (FoeRooted) { facing = (goal - from).NormalizedOr(facing); return from; }
            if (Strips.Exists(s => !s.Frozen && InStrip(s, from))) step *= WaterDrag;
            if (Pull(from) != null) step *= WeighedFoe;
            Vec2 next = StepTowards(from, goal, step, radius, ref facing);
            if (StarsClosed)
                for (int i = 0; i < 3; i++)
                {
                    if (!Geometry.Cross(from, next, Stars[i].Position, Stars[(i + 1) % 3].Position)) continue;
                    foePushMs += TickMs;
                    if (foePushMs >= Arts[Command.ThreeStars].HoldMs) BreakStar(from);
                    return from;
                }
            if (Ice != null && Ice.Blocks.Exists(c => Vec2.Distance(c.Position, from) <= c.Radius + radius + 0.08f) && Ice.Blocks.Exists(c => Geometry.DistancePointSegment(c.Position, from, goal) < c.Radius + radius))
            {
                foePushMs += TickMs;
                if (foePushMs >= Arts[Command.IceMirror].HoldMs) Shatter(from, false);
            }
            return next;
        }

        // ---- swords that hold a place ----

        /// <summary>Drawn on the beat, in the moment his blow is already decided, the edge breaks it and is always full.</summary>
        void DrawEdge(ArtDef a)
        {
            if (QiMilli < a.Qi * 1000) { LoseArt(); return; }
            Pay(a); Cool(a);
            bool onBeat = ShadeHere ? Shade == ShadePhase.Telegraph && ShadeElapsedMs >= FoeTelegraphMs - Tuning.LockMs : AtLanding && Duelist == DuelistState.Telegraph && DuelistLocked;
            int more = a.Damage - Tuning.SlashDamage + (onBeat ? a.Gain : (int)(a.Gain * Math.Min(GatherMs, ActionElapsedMs) / GatherMs));
            Rest(a.RecoveryMs);
            Emit(EventKind.ArtReleased, PlayerPos, onBeat ? 1 : 0, a.Id);
            ThrowWave();
            if (Cut(a.Range + Fx(Effect.SlashRangeCm) / 100f, a.Arc, more, "art.hidden_edge") && onBeat) HoldFoe(a.HoldMs);
        }

        /// <summary>
        /// Trades places with a sword: the one the aim points at, else the one planted for it, else the one in the air.
        /// A planted one is used up, a star moves the corner of its triangle, and the flying one starts home from the other side.
        /// </summary>
        bool Swap(ArtDef a)
        {
            Vec2 here = PlayerPos;
            Stake star = null;
            float best = a.Radius;
            foreach (Stake s in Stars) if (Vec2.Distance(s.Position, aimAt) <= best) { best = Vec2.Distance(s.Position, aimAt); star = s; }
            if (Marker != null && Vec2.Distance(Marker.Position, aimAt) <= best) star = null;
            if (star != null) { PlayerPos = star.Position; star.Position = here; }
            else if (Marker != null) { PlayerPos = Marker.Position; Marker = null; }
            else if (Sword != SwordLeg.None)
            {
                PlayerPos = SwordPos;
                SwordPos = here;
                Sword = SwordLeg.Back;
                swordHitThisLeg = false;
            }
            else return false;
            PlayerPos = Resolve(PlayerPos, Tuning.PlayerRadius);
            return true;
        }

        Vec2 PlantStar(ArtDef a)
        {
            if (StarsClosed || Stars.Count == 3) { Stars.Clear(); StarsClosed = false; }
            Vec2 at = CastPoint(a.Range);
            Stars.Add(new Stake { Position = at, GoneMs = TimeMs + 8000 });
            if (Stars.Count < 3) return at;
            StarsClosed = true;
            foePushMs = 0;
            Cool(a);
            foreach (Stake s in Stars) s.GoneMs = TimeMs + a.LastMs;
            Emit(EventKind.StarsClosed, (Stars[0].Position + Stars[1].Position + Stars[2].Position) * (1 / 3f));
            { Vec2 s0 = Stars[0].Position, s1 = Stars[1].Position, s2 = Stars[2].Position; StrikeDream(at => Geometry.InTriangle(at, s0, s1, s2), a.Damage, a.HoldMs); }
            if (EnemyAt(out Vec2 foe) && Geometry.InTriangle(foe, Stars[0].Position, Stars[1].Position, Stars[2].Position)) StrikeFoe(a.Damage, "art.three_stars");
            return at;
        }

        void BreakStar(Vec2 from)
        {
            Stake near = Stars[0];
            foreach (Stake s in Stars) if (Vec2.Distance(s.Position, from) < Vec2.Distance(near.Position, from)) near = s;
            Stars.Remove(near);
            StarsClosed = false;
            foePushMs = 0;
            Emit(EventKind.StarBroken, near.Position);
        }

        // ---- talismans that prepare the ground ----

        public float StripHalf => Arts[Command.Water].Radius;
        bool InStrip(WaterStrip s, Vec2 p) => Geometry.DistancePointSegment(p, s.From, s.To) <= StripHalf;

        void AddStrip(Vec2 from, Vec2 to, int lastMs)
        {
            if (Strips.Count == MaxStrips) Strips.RemoveAt(0);
            Strips.Add(new WaterStrip { From = from, To = to, GoneMs = TimeMs + lastMs });
        }

        /// <summary>The water a bolt runs through from here, at most a few strips far.</summary>
        List<WaterStrip> Charged(Vec2 at, float reach)
        {
            var live = Strips.FindAll(s => !s.Frozen && Geometry.DistancePointSegment(at, s.From, s.To) <= reach + StripHalf);
            int from = 0;
            for (int jump = 0; jump < MaxJumps; jump++)
            {
                int to = live.Count;
                for (int i = from; i < to; i++)
                    foreach (WaterStrip s in Strips)
                        if (!s.Frozen && !live.Contains(s) && Geometry.DistanceSegments(s.From, s.To, live[i].From, live[i].To) <= 2 * StripHalf) live.Add(s);
                from = to;
            }
            return live;
        }

        void Fall(CalledBolt b)
        {
            ArtDef a = Arts[Command.Lightning];
            bool trial = InTrial;
            Emit(EventKind.LightningFell, b.Position);
            List<WaterStrip> live = Charged(b.Position, a.Radius);
            StrikeDream(at => Vec2.Distance(at, b.Position) <= a.Radius || live.Exists(s => InStrip(s, at)), a.Damage, a.HoldMs);
            if (FoeAt(out Vec2 foe))
            {
                float far = Vec2.Distance(foe, b.Position);
                bool wet = FoeWet || FoeNeedled;
                if (far <= a.Radius + (wet ? WetJump : 0) || live.Exists(s => InStrip(s, foe)))
                    if (StrikeFoe(a.Damage + (wet ? a.Gain : 0), "art.lightning") && wet) HoldFoe(a.HoldMs);
            }
            if (trial != InTrial) return; // it ended a sparring, and that heals everything
            if (PlayerAlive && !PlayerInvulnerable && live.Exists(s => InStrip(s, PlayerPos))) DamagePlayer(a.Damage / 2, "art.lightning");
        }

        /// <summary>Heaven's own bolt in the player's water: it finds whoever stands in it.</summary>
        bool WaterCarries(Vec2 at)
        {
            if (Arts == null || Strips.Count == 0) return false;
            List<WaterStrip> live = Charged(at, Way.BoltRadius);
            if (ShadeHere && live.Exists(s => InStrip(s, ShadePos))) DamageShade(Arts[Command.Lightning].Damage);
            return live.Exists(s => InStrip(s, PlayerPos));
        }

        void RaiseIce(ArtDef a)
        {
            DropIce();
            Vec2 way = (aimAt - PlayerPos).NormalizedOr(PlayerFacing), at = CastPoint(a.Range);
            if (Vec2.Distance(at, PlayerPos) < NearestIce) at = PlayerPos + way * NearestIce;
            Ice = new IceWall { Middle = at, Across = new Vec2(-way.Y, way.X), GoneMs = TimeMs + a.LastMs };
            for (int i = 0; i < IceBlocks; i++) Ice.Blocks.Add(new Column { Position = at + Ice.Across * ((i - (IceBlocks - 1) / 2f) * IceBlockGap), Radius = IceBlockRadius });
            foePushMs = 0;
            columnsUnderIce = null; // the solid things are counted again
            // Ice over water runs along all of it and takes hold of the feet in it.
            foreach (WaterStrip s in Strips)
            {
                if (s.Frozen || Geometry.DistanceSegments(s.From, s.To, IceEnd(-1), IceEnd(1)) > StripHalf + IceBlockRadius) continue;
                s.Frozen = true;
                s.Reversed = false;
                s.GoneMs = TimeMs + a.LastMs;
                if (EnemyAt(out Vec2 foe) && InStrip(s, foe)) { foeRootedUntilMs = TimeMs + RootMs; Emit(EventKind.FoeHeld, foe, RootMs, "ice"); }
            }
        }

        Vec2 IceEnd(int side) => Ice.Middle + Ice.Across * (side * (IceBlocks - 1) / 2f * IceBlockGap);

        void DropIce() { Ice = null; columnsWithIce = columnsUnderIce = null; }

        List<Column> WithIce(List<Column> solid)
        {
            SpellWork pillar = Works.Count == 0 ? null : Standing;
            if (Ice == null && pillar == null) return solid;
            if (columnsUnderIce != solid)
            {
                columnsWithIce = new List<Column>(solid);
                if (Ice != null) columnsWithIce.AddRange(Ice.Blocks);
                if (pillar != null) columnsWithIce.Add(new Column { Position = pillar.Position, Radius = PillarRadius });
                columnsUnderIce = solid;
            }
            return columnsWithIce;
        }

        /// <summary>The pieces fly away from whoever broke it, so a wall is a weapon for the one who hits it first.</summary>
        void Shatter(Vec2 from, bool byPlayer)
        {
            if (Ice == null) return;
            ArtDef a = Arts[Command.IceMirror];
            Vec2 middle = Ice.Middle, one = IceEnd(-1), two = IceEnd(1), through = new Vec2(-Ice.Across.Y, Ice.Across.X);
            if (Vec2.Dot(from - middle, through) > 0) through = through * -1;
            DropIce();
            foePushMs = 0;
            Emit(EventKind.IceBroken, middle, 0, byPlayer ? "player" : "foe");
            bool Hit(Vec2 p) => Vec2.Dot(p - middle, through) > 0 && Geometry.DistancePointSegment(p, one, two) <= a.Radius;
            if (byPlayer) { StrikeDream(Hit, a.Damage, 0); if (EnemyAt(out Vec2 foe) && Hit(foe)) StrikeFoe(a.Damage, "art.ice"); return; }
            if (!PlayerAlive || !Hit(PlayerPos)) return;
            iceFrom = middle;
            if (PlayerInvulnerable) Evaded(); else DamagePlayer(a.Damage, "art.ice");
        }
        Vec2 iceFrom;

        void TouchIce(Vec2 at, float radius, bool byPlayer)
        {
            if (Ice != null && Ice.Blocks.Exists(c => Vec2.Distance(c.Position, at) <= c.Radius + radius + 0.02f)) Shatter(byPlayer ? PlayerPos : at, byPlayer);
        }

        void CutIce(Vec2 from, Vec2 facing, float range, float arc, bool byPlayer)
        {
            if (Ice != null && Ice.Blocks.Exists(c => Geometry.InArc(from, facing, range + c.Radius, arc, c.Position))) Shatter(from, byPlayer);
        }

        /// <summary>Something written that can be turned over: heaven's mark first, then the nearest work of one's own.</summary>
        bool Readable(out Bolt bolt, out IceWall ice, out WaterStrip strip)
        {
            bolt = Bolts.Count > 0 ? Bolts[0] : null;
            ice = null;
            strip = null;
            if (bolt != null) return true;
            float best = Arts[Command.Reverse].Radius;
            foreach (WaterStrip s in Strips) { float d = Geometry.DistancePointSegment(aimAt, s.From, s.To); if (d <= best) { best = d; strip = s; } }
            if (Ice != null && Geometry.DistancePointSegment(aimAt, IceEnd(-1), IceEnd(1)) <= best) { ice = Ice; strip = null; }
            return ice != null || strip != null;
        }

        Vec2 TurnOver(ArtDef a, Bolt bolt, IceWall ice, WaterStrip strip)
        {
            if (bolt != null) // it was coming down; now it lies there to be taken
            {
                Bolts.Remove(bolt);
                Sparks.Add(new Spark { Position = bolt.Position, GoneMs = TimeMs + Way.SparkMs });
                return bolt.Position;
            }
            if (ice != null)
            {
                Vec2 one = IceEnd(-1), two = IceEnd(1);
                DropIce();
                AddStrip(one, two, Arts[Command.Water].LastMs);
                return ice.Middle;
            }
            if (strip.Frozen) strip.Frozen = false; else strip.Reversed = !strip.Reversed;
            strip.GoneMs = Math.Max(strip.GoneMs, TimeMs + a.LastMs);
            return (strip.From + strip.To) * 0.5f;
        }

        // ---- a body that trades blows for force ----

        void GainForce(int n)
        {
            if (!KnowsBody) return;
            Force = Math.Min(MaxForce, Force + n);
            forceFadesMs = TimeMs + ForceFadeMs;
        }

        /// <summary>True when the blow meets the stance from the front. Nothing braces against the sky or against water.</summary>
        bool BracedAgainst(string cause)
        {
            if (Action != PlayerAction.Braced || cause == "storm" || cause == "art.lightning" || cause == "art.lotus" || cause == "warden.flood") return false;
            Vec2 from = cause.StartsWith("dream.", StringComparison.Ordinal) ? dreamHitFrom : cause == "shade" || cause.StartsWith("warden", StringComparison.Ordinal) || cause.StartsWith("great.", StringComparison.Ordinal) ? ShadePos : cause == "art.ice" ? iceFrom : DuelistPos;
            return Geometry.InArc(PlayerPos, PlayerFacing, 100, Casting.Arc, from);
        }

        int Braced(int amount)
        {
            GainForce(Casting.Gain);
            Emit(EventKind.BraceHeld, PlayerPos, Force);
            return amount - amount * Casting.Damage / 100;
        }

        bool Strikes(ArtDef a, int amount)
        {
            StrikeDream(at => Geometry.InArc(PlayerPos, PlayerFacing, a.Range, a.Arc, at) && LineClear(PlayerPos, at), amount, a.HoldMs);
            bool hit = FoeAt(out Vec2 foe) && Geometry.InArc(PlayerPos, PlayerFacing, a.Range, a.Arc, foe) && LineClear(PlayerPos, foe) && StrikeFoe(amount, "art.break_gate");
            if (hit) HoldFoe(a.HoldMs);
            CutIce(PlayerPos, PlayerFacing, a.Range, a.Arc, true);
            return hit;
        }

        /// <summary>Through the ground, so walls do not matter. A shade hardly touches the ground: it is hit for half and not shaken.</summary>
        void Quake(ArtDef a)
        {
            StrikeDream(at => Vec2.Distance(at, PlayerPos) <= a.Radius, a.Damage, a.HoldMs);
            if (EnemyAt(out Vec2 foe) && Vec2.Distance(foe, PlayerPos) <= a.Radius)
            {
                if (ShadeHere) DamageShade(a.Damage / 2);
                else { StrikeFoe(a.Damage, "art.quake"); if (DuelistAlive) HoldFoe(a.HoldMs); }
            }
            TouchIce(PlayerPos, a.Radius, true);
        }

        // ---- every tick ----

        void TickArts()
        {
            if (Arts == null) return;
            if (Force > 0 && TimeMs >= forceFadesMs) { Force--; forceFadesMs = TimeMs + ForceFadeMs; }
            if (Marker != null && TimeMs >= Marker.GoneMs) Marker = null;
            if (Stars.RemoveAll(s => TimeMs >= s.GoneMs) > 0) StarsClosed = false;
            Strips.RemoveAll(s => TimeMs >= s.GoneMs);
            if (Ice != null && TimeMs >= Ice.GoneMs) DropIce();
            if (EnemyAt(out Vec2 foe))
                foreach (WaterStrip s in Strips)
                {
                    if (s.Frozen || !InStrip(s, foe)) continue;
                    foeWetUntilMs = TimeMs + Arts[Command.Water].HoldMs;
                    if (!s.Reversed || Vec2.Distance(foe, s.From) < 0.2f) continue;
                    foe = Resolve(foe + (s.From - foe).NormalizedOr(Vec2.Zero) * (PullSpeed * Dt), Tuning.DuelistRadius);
                    if (ShadeHere) ShadePos = foe; else DuelistPos = foe;
                }
            for (int i = Calls.Count - 1; i >= 0 && i < Calls.Count; i--)
            {
                CalledBolt b = Calls[i];
                if (TimeMs < b.StrikeMs) continue;
                Calls.RemoveAt(i);
                Fall(b);
            }
            if (Works.Count > 0) TickSpells();
        }

        /// <summary>Nothing drawn on the ground follows to another place or outlives a trial.</summary>
        void ClearArts()
        {
            Marker = null;
            Stars.Clear();
            StarsClosed = false;
            Strips.Clear();
            Calls.Clear();
            DropIce();
            ClearSpells();
            Force = foePushMs = 0;
            foeHeldUntilMs = foeRootedUntilMs = foeWetUntilMs = 0;
        }
    }

    // Learning, and what an art looks like on the bar.
    public sealed partial class GameFlow
    {
        void FaceOfArt(ArtDef a, ref SkillFace f)
        {
            World w = World;
            f.LeftMs = w.KnowsArt(a.Command) ? w.LeftOf(a) : 0;
            f.Cooling = a.CooldownMs > 0 ? Math.Min(1, f.LeftMs / (float)a.CooldownMs) : 0;
            f.NoQi = w.LacksQi(a);
            f.Active = w.Casting == a && (w.Action == PlayerAction.ArtWindup || w.Action == PlayerAction.Sheathed || w.Action == PlayerAction.Braced);
            f.Ready = f.LeftMs == 0 && !f.NoQi;
            switch (a.Command)
            {
                case Command.HiddenEdge: f.Ready &= w.Sword == SwordLeg.None; break;
                case Command.ShadowSwap: f.Active |= w.Marker != null; break;
                case Command.ThreeStars: f.Charges = w.Stars.Count; f.MaxCharges = 3; f.Active |= w.StarsClosed; break;
                case Command.BreakGate: case Command.MendBlood: f.Charges = w.Force; f.MaxCharges = VanDao.Core.World.MaxForce; f.Ready &= w.Force > 0; break;
            }
        }

        /// <summary>Says what was learned, and what to do when no key is free for it.</summary>
        void Learned(string id)
        {
            Bar.Meet(World);
            Say("ui.art.learned", 6, T("ability." + id) + "." + (Bar.SlotOf(id) < 0 ? " " + T("ui.art.full") : ""));
        }

        void SayFromArts(GameEvent e) { if (e.Kind == EventKind.ArtLearned) Learned(e.Tag); }

        void ReadPicked(Item i)
        {
            if (!World.CanRead(i)) { Say("ui.bag.known_art"); return; }
            World.Read(i);
            Learned(i.Def.Teaches);
            PickedItem = World.Worn(GearSlot.Weapon);
        }

        void LessonOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.OnRiver) return;
            List<LessonDef> lessons = w.LessonsFrom(id);
            if (topic == "lessons")
            {
                foreach (LessonDef l in lessons)
                {
                    string price = w.PaysInMerit(l) ? Fill(T("ui.lesson.merit"), l.Merit) : l.Coins > 0 ? Fill(T("ui.lesson.coins"), l.Coins) : T("ui.lesson.free");
                    list.Add(new TalkOption
                    {
                        Text = Fill(T("talk.ask.lesson"), T("ability." + l.Art.Id), price, l.Days),
                        Pick = () =>
                        {
                            bool done = w.Learn(l);
                            if (done) Learned(l.Art.Id);
                            SetLine(T(done ? w.IsHeir(id) ? "talk.heir.lesson" : "talk.lesson." + l.Art.Id : "talk.lesson.poor"), done ? null : "lessons");
                        }
                    });
                }
                list.Add(new TalkOption { Text = T("talk.ask.back"), Pick = () => SetLine(T("talk.lesson.later")) });
                return;
            }
            // The abbot keeps such things for when somebody asks about more than a bed.
            if (lessons.Count == 0 || list.Count >= MaxOptions || topic != (id == w.Paths?.AbbotId ? "talk" : null)) return;
            string line = T(w.IsHeir(id) ? "talk.heir.lessons" : "talk.lessons." + TradeOf(id));
            foreach (LessonDef l in lessons) line += "\n" + T("ability." + l.Art.Id) + ": " + NoteOf(SkillBook.Find(l.Art.Id));
            list.Add(new TalkOption { Text = T("talk.ask.lessons"), Pick = () => SetLine(line, "lessons") });
        }
    }
}
