using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    public enum BurstKind { Charge, Shell, Leap, Soar }

    /// <summary>What a kind is like to sit on.</summary>
    public sealed class SteedDef
    {
        public float Stride, BurstSpeed;
        public int BurstMs, RestMs;
        public BurstKind Burst;
        /// <summary>Whom it would carry at all. One that somebody raised has other reasons.</summary>
        public Realm Realm;
        public bool Flies => Burst == BurstKind.Soar;
    }

    /// <summary>The numbers of the seven later ways to be let near, of trust, and of a beast under its own lightning.</summary>
    public sealed class KinDef
    {
        public int[] Hearts = new int[4];
        public int StrokeTrust, FeedTrust, FightTrust, WalkTrust, WalkMs, DaoNeed, DaoLost, OldDays, WiseDays, ShieldPercent, ShieldRestMs, OwnRest;
        public int BuckMs, BuckLessMs, BuckHits, BuckSlips, InMs, OutMs, Breaths, BreathPercent, BreathSlips, PushMs, RunMs, PantMs, Touches, ChaseMs, StepMs, Rounds, EchoSlips, EchoWaitMs, AimMs, LockMs, RollMs, Rolls, RollHits, SwimMs, SwimRoundMs;
        public float PushSpeed, PushFar, RunSpeed, RunFear, RollFar, RollWide, SwimWide, SwimHigh, SwimNear, SwimFar;
        public int Bolts, BoltGapMs, BoltWarnMs, BoltDamage, BoltHits;
        public float BoltReach, TrialRoom;

        public static KinDef Parse(JsonObject o)
        {
            var d = new KinDef();
            int N(string key, int least = 1) => o.Int(key, least, 1000000);
            int Ms(string key) { int ms = N(key, World.TickMs); return ms % World.TickMs == 0 ? ms : throw new DataException(o.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            float F(string key) => o.Float(key, 0.1f, 60);
            for (int i = 0; i < 4; i++) { d.Hearts[i] = N("heart" + (i + 1)); if (d.Hearts[i] > World.TrustFull || i > 0 && d.Hearts[i] <= d.Hearts[i - 1]) throw new DataException(o.Where + ".heart" + (i + 1) + ": must be more than the one before, and at most " + World.TrustFull); }
            d.StrokeTrust = N("strokeTrust", 0); d.FeedTrust = N("feedTrust", 0); d.FightTrust = N("fightTrust", 0); d.WalkTrust = N("walkTrust", 0); d.WalkMs = Ms("walkMs"); d.DaoNeed = N("daoNeed"); d.DaoLost = N("daoLost", 0); d.OldDays = N("oldDays"); d.WiseDays = N("wiseDays");
            if (d.WiseDays <= d.OldDays) throw new DataException(o.Where + ".wiseDays: must be more than oldDays");
            d.ShieldPercent = o.Int("shieldPercent", 1, 100); d.ShieldRestMs = Ms("shieldRestMs"); d.OwnRest = N("ownRest");
            d.BuckMs = Ms("buckMs"); d.BuckLessMs = Ms("buckLessMs"); d.BuckHits = N("buckHits"); d.BuckSlips = N("buckSlips"); if (d.BuckMs - d.BuckLessMs * (d.BuckHits - 1) < 400) throw new DataException(o.Where + ".buckLessMs: nobody could be that quick");
            d.InMs = Ms("inMs"); d.OutMs = Ms("outMs"); d.Breaths = N("breaths"); d.BreathPercent = o.Int("breathPercent", 1, 100); d.BreathSlips = N("breathSlips");
            d.PushMs = Ms("pushMs"); d.PushSpeed = F("pushSpeed"); d.PushFar = F("pushFar");
            d.RunMs = Ms("runMs"); d.PantMs = Ms("pantMs"); d.Touches = N("touches"); d.ChaseMs = Ms("chaseMs"); d.RunSpeed = F("runSpeed"); d.RunFear = F("runFear");
            d.StepMs = Ms("stepMs"); d.Rounds = N("rounds"); d.EchoSlips = N("echoSlips"); d.EchoWaitMs = Ms("echoWaitMs");
            d.AimMs = Ms("aimMs"); d.LockMs = Ms("lockMs"); d.RollMs = Ms("rollMs"); d.Rolls = N("rolls"); d.RollHits = N("rollHits"); d.RollFar = F("rollFar"); d.RollWide = F("rollWide"); if (d.LockMs >= d.AimMs) throw new DataException(o.Where + ".lockMs: longer than the whole aim");
            d.SwimMs = Ms("swimMs"); d.SwimRoundMs = Ms("swimRoundMs"); d.SwimWide = F("swimWide"); d.SwimHigh = F("swimHigh"); d.SwimNear = F("swimNear"); d.SwimFar = F("swimFar"); if (d.SwimNear >= d.SwimFar) throw new DataException(o.Where + ".swimNear: near is farther than far");
            d.Bolts = N("bolts"); d.BoltGapMs = Ms("boltGapMs"); d.BoltWarnMs = Ms("boltWarnMs"); d.BoltDamage = N("boltDamage"); d.BoltHits = N("boltHits"); d.BoltReach = F("boltReach"); d.TrialRoom = F("trialRoom");
            o.Done();
            return d;
        }
    }

    /// <summary>One stroke that is on its way down while a beast sits under its own storm.</summary>
    public sealed class KinBolt { public Vec2 At; public bool AtPlayer; public long StrikeMs; }

    /// <summary>A beast crossing over. Somebody may stand where the lightning wants to be.</summary>
    public sealed class KinTrial
    {
        public Companion Who;
        public Vec2 At;
        public int Hits, Sent;
        public long NextMs;
        public readonly List<KinBolt> Bolts = new List<KinBolt>();
        public int Left(KinDef d) => d.Bolts - Sent + Bolts.Count;
    }

    /// <summary>The later kinds: how each lets somebody near, how trust grows, how they sit under heaven like anybody else, and how it is to ride one.</summary>
    public sealed partial class World
    {
        public const int TrustFull = 100;
        public static readonly Vec2[] FourWays = { new Vec2(0, 1), new Vec2(1, 0), new Vec2(0, -1), new Vec2(-1, 0) };
        KinDef Kin => Beasts.Kin;

        // ---- where the later kinds live ----

        readonly Dictionary<Place, (PlainMap map, Dictionary<string, Vec2> at)> kinSpots = new Dictionary<Place, (PlainMap, Dictionary<string, Vec2>)>();

        /// <summary>Found after everything else in the land and apart from it, so nothing in an older world moves.</summary>
        Vec2 KinSpot(Place land, string id)
        {
            PlainMap m = MapOf(StateOf(land));
            if (kinSpots.TryGetValue(land, out var known) && ReferenceEquals(known.map, m)) return known.at[id];
            WildMap g = m.Ground;
            LandDef def = StateOf(land).Def;
            var floor = new Vec2(def.Width, def.Height);
            var r = new StableRandom(Seed, "kin", def.Key);
            var busy = new List<(Vec2 at, float far)>();
            foreach (Vec2 p in g.Gates.Values) busy.Add((p, 5));
            foreach (Vec2 p in g.Nooks) busy.Add((p, 3));
            foreach (var l in m.Lairs) busy.Add((l.at, 8));
            foreach (LandmarkDef l in def.Landmarks) busy.Add((g.Points[l.Id], l.Clear + 2.5f));
            if (land < Place.Sky)
            {
                foreach (Vec2 p in VeinOf(land).Eyes) busy.Add((p, 4));
                foreach (InsightPlace p in Insight.Places) if (p.Land == land) busy.Add((SpotOf(p), 4));
                HerbMap herbs = HerbsOf(land);
                busy.Add((herbs.Furnace, 4));
                foreach (var b in herbs.Beds) busy.Add((b.at, 3.5f));
                foreach (string old in OldBeastSpots(land)) busy.Add((BeastSpot(land, old), 9));
            }
            if (land == Place.Plain) { busy.Add((CampAt, 5)); busy.Add((UpdraftAt, 5)); busy.Add((StairAt, 5)); if (Wilds.Nether != null) busy.Add((FordAt, 5)); foreach (string t in FeudDef.Trades) busy.Add((FeudCamp(t), 5)); }
            if (land == Place.Mount) foreach (Vec2 p in StoneAt) busy.Add((p, 3));
            var spots = new Dictionary<string, Vec2>();
            foreach (CompanionDef k in Beasts.Kinds)
            {
                if (k.Land != land || !k.IsLater || k.Roams) continue;
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.995, Math.Max(0, i - 200)); // whatever is asked for, it ends
                    var at = new Vec2(4 + r.Cm(floor.X - 8), 4 + r.Cm(floor.Y - 8));
                    bool free = !busy.Exists(b => Vec2.Distance(b.at, at) < b.far * slack);
                    foreach (var s in spots) free &= Vec2.Distance(s.Value, at) >= 12 * slack;
                    if (!free) continue;
                    if (k.Bond == BondKind.Swim)
                    {
                        // It swims round and round over nothing at all.
                        if (at.X < Beasts.Kin.SwimWide + 1 || at.Y < Beasts.Kin.SwimHigh + 1 || at.X > floor.X - Beasts.Kin.SwimWide - 1 || at.Y > floor.Y - Beasts.Kin.SwimHigh - 1 || m.Sky.Edge(at) < 2 * slack) continue;
                    }
                    else
                    {
                        if (m.Tide != null && m.Tide.HeightAt(at) < 1 - (1 - slack) * 0.1f) continue;
                        if (g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.5f + 0.9f * slack) || m.FromRoad(at) < 1.6f * slack || !g.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                    }
                    spots[k.Id] = at;
                    break;
                }
            }
            kinSpots[land] = (m, spots);
            return spots[id];
        }

        /// <summary>How long a wild one has already been at it when it is met. The years do not only pass for people.</summary>
        public int WildAge => Wild != null && Wild.Def.Rare ? rare.grown ? 1 : 0 : Day >= Kin.WiseDays ? 2 : Day >= Kin.OldDays ? 1 : 0;

        /// <summary>The one of them that is nearest, out of those that could be met here at this hour.</summary>
        CompanionDef NearestWild()
        {
            if (Wild != null && Wild.Engaged && Wild.Def.Land == Place && MayMeet(Wild.Def)) return Wild.Def;
            CompanionDef best = null;
            float near = float.MaxValue;
            foreach (CompanionDef k in Beasts.Kinds)
            {
                if (k.Land != Place || !MayMeet(k) || k.Rare && RareToday != k) continue;
                float d = Vec2.Distance(BeastSpot(Place, k.Id), PlayerPos);
                if (d < near) { near = d; best = k; }
            }
            return best;
        }
        bool MayMeet(CompanionDef k) => k.Bond != BondKind.Story && !k.IsPet && CompanionOf(k.Id) == null && !IsShy(k.Id) && (k.Bond != BondKind.Trail || Hour == TownHour.Night) && (k.Bond != BondKind.Chase || k.Rare || Hour == TownHour.Day);

        // ---- seven more ways ----

        /// <summary>On the back of one that has not agreed to it yet.</summary>
        public bool OnWild => Wild != null && Wild.Def.Bond == BondKind.Buck && Wild.Engaged;
        /// <summary>It waits for an answer, and nobody walks while answering.</summary>
        public bool Answering => Wild != null && Wild.Def.Bond == BondKind.Echo && Wild.Engaged && Wild.Mood == WildMood.Watch;
        Vec2 tameMove;
        bool tameDraw;
        int tameWay = -1;

        /// <summary>What the hands do while a beast is being won goes to the beast first.</summary>
        void TickTaming(ref PlayerInput input)
        {
            tameMove = input.Move;
            tameDraw = input.Draw;
            if (Wild == null || !PlayerAlive || !OnWild && !Answering) { if (Wild == null || !Answering) tameWay = WayOf(input.Move); return; }
            if (input.Press == Command.Dash) { LetBe(Wild); return; }
            input = new PlayerInput { AimPoint = OnWild ? PlayerPos + Wild.Facing : Wild.Position, Draw = false };
        }

        static int WayOf(Vec2 move) => move.Length < 0.5f ? -1 : Math.Abs(move.Y) >= Math.Abs(move.X) ? move.Y > 0 ? 0 : 2 : move.X > 0 ? 1 : 3;

        /// <summary>Nobody was rude, nobody is cross. It goes back to what it was doing.</summary>
        void LetBe(Wildling b)
        {
            b.Engaged = b.Thrown = false;
            b.Score = b.Slips = 0;
            b.RestUntilMs = TimeMs + 1200;
            SetMood(b, WildMood.Calm);
        }

        void Slip(Wildling b, int most, string how)
        {
            b.Slips++;
            if (b.Slips >= most) WalkOff(b, how); else Emit(EventKind.TameSlip, b.Position, most - b.Slips, b.Def.Id);
        }
        void Gained(Wildling b, int need)
        {
            b.Score++;
            if (b.Score >= need) Befriend(b); else Emit(EventKind.TameStep, b.Position, need - b.Score, b.Def.Id);
        }
        void Meet(Wildling b, WildMood mood)
        {
            b.Engaged = true;
            b.Score = b.Slips = b.Step = 0;
            b.PatienceMs = b.Def.Bond == BondKind.Push ? Kin.PushMs : b.Def.Bond == BondKind.Chase ? Kin.ChaseMs : Beasts.PatienceMs;
            SetMood(b, mood);
            Emit(EventKind.BeastPlays, b.Position, 0, b.Def.Id);
        }
        StableRandom TameChance(Wildling b, int step) => new StableRandom(Seed, "beast." + b.Def.Id, Day + "." + step);

        void TickLater(Wildling b, float far)
        {
            if (TimeMs < b.RestUntilMs) return;
            long since = TimeMs - b.MoodFromMs;
            if (!b.Engaged && far < Beasts.FindAt && b.Def.Bond != BondKind.Swim) b.Facing = (PlayerPos - b.Position).NormalizedOr(b.Facing);
            switch (b.Def.Bond)
            {
                case BondKind.Buck: TickBuck(b, far, since); break;
                case BondKind.Breathe: TickBreathe(b, far, since); break;
                case BondKind.Push: TickPush(b, far); break;
                case BondKind.Chase: TickChase(b, far, since); break;
                case BondKind.Echo: TickEcho(b, far, since); break;
                case BondKind.Dodge: TickDodge(b, far, since); break;
                case BondKind.Swim: TickSwim(b, far); break;
            }
        }

        /// <summary>It throws one way, and whoever sits on it has to lean the other.</summary>
        void TickBuck(Wildling b, float far, long since)
        {
            if (!b.Engaged)
            {
                if (far > Beasts.TouchAt || Action != PlayerAction.None) return;
                Meet(b, WildMood.Watch);
                b.SpanMs = 900; // a moment to find out what happened
                b.Way = -1;
                return;
            }
            PlayerMoving = false;
            if (b.Mood == WildMood.Watch)
            {
                if (since >= b.SpanMs)
                {
                    b.Way = TameChance(b, b.Step++).Next(4);
                    b.SpanMs = Kin.BuckMs - Kin.BuckLessMs * b.Score;
                    b.Facing = FourWays[b.Way];
                    SetMood(b, WildMood.Hop);
                }
            }
            else
            {
                b.Moving = true;
                b.Position = Resolve(b.Position + FourWays[b.Way] * (2.2f * Dt), 0.5f);
                if (since >= b.SpanMs)
                {
                    bool held = WayOf(tameMove) == (b.Way + 2) % 4;
                    b.Way = -1;
                    b.SpanMs = 260;
                    SetMood(b, WildMood.Watch);
                    if (held) Gained(b, Kin.BuckHits); else Slip(b, Kin.BuckSlips, "thrown");
                }
            }
            PlayerPos = Resolve(b.Position, Tuning.PlayerRadius);
        }

        /// <summary>It breathes the way people sit and breathe, only it has been doing so for longer.</summary>
        void TickBreathe(Wildling b, float far, long since)
        {
            if (!b.Engaged) { if (far <= Beasts.PlayAt) Meet(b, WildMood.Play); return; }
            if (far > Beasts.WaryAt * 0.7f) { LetBe(b); return; }
            // Play is in, Halt is out. The first round is only for listening.
            bool drawsIn = b.Mood == WildMood.Play;
            if (tameDraw == drawsIn) b.Kept++;
            if (since < (drawsIn ? Kin.InMs : Kin.OutMs)) return;
            SetMood(b, drawsIn ? WildMood.Halt : WildMood.Play);
            if (drawsIn) return;
            bool together = b.Kept * TickMs * 100 >= (Kin.InMs + Kin.OutMs) * Kin.BreathPercent;
            b.Kept = 0;
            if (b.Step++ == 0) return;
            if (together) Gained(b, Kin.Breaths); else Slip(b, Kin.BreathSlips, "hushed");
        }

        /// <summary>On its back in the sun, with the water in sight.</summary>
        void TickPush(Wildling b, float far)
        {
            if (!b.Thrown) { b.Mark = PoolFor(b.Home); b.Thrown = true; }
            if (!b.Engaged) { if (far <= Beasts.PlayAt) Meet(b, WildMood.Halt); return; }
            if (far > Beasts.WaryAt * 1.6f) { b.Engaged = false; SetMood(b, WildMood.Calm); return; }
            b.PatienceMs -= TickMs;
            if (b.PatienceMs <= 0) { WalkOff(b, "tide"); return; }
            Vec2 to = b.Position - PlayerPos;
            if (far > 0.95f || !PlayerMoving || Vec2.Dot(to.NormalizedOr(FourWays[0]), tameMove) <= 0.2f) return;
            b.Moving = true;
            b.Position = Resolve(b.Position + to.NormalizedOr(FourWays[0]) * (Kin.PushSpeed * Dt), 0.45f);
            // Whoever pushes is held up by what they push.
            Vec2 back = PlayerPos - b.Position;
            if (back.Length < 0.8f) PlayerPos = Resolve(b.Position + back.NormalizedOr(FourWays[2]) * 0.8f, Tuning.PlayerRadius);
            if (Vec2.Distance(b.Position, b.Mark) <= 0.8f) Befriend(b);
        }

        /// <summary>A pool the tide has left, with nothing between it and there.</summary>
        Vec2 PoolFor(Vec2 home)
        {
            var r = new StableRandom(Seed, "beast.pool", Day.ToString(System.Globalization.CultureInfo.InvariantCulture));
            int turn = r.Next(32);
            Vec2 best = home + FourWays[2] * 2;
            float room = -1;
            for (int i = 0; i < 32; i++)
            {
                double a = (turn + i) * Math.PI / 16;
                var way = new Vec2((float)Math.Cos(a), (float)Math.Sin(a));
                Vec2 at = home + way * Kin.PushFar;
                if (at.X < 1.5f || at.Y < 1.5f || at.X > Floor.X - 1.5f || at.Y > Floor.Y - 1.5f) continue;
                float near = 2;
                foreach (Column c in Columns) near = Math.Min(near, Geometry.DistancePointSegment(c.Position, home, at) - c.Radius);
                if (near > room + 0.01f) { room = near; best = at; }
            }
            return best;
        }

        /// <summary>It has crowed at the wrong hour all its life and is used to being chased for it.</summary>
        /// <summary>One with nine tails is not caught in three.</summary>
        public int TouchesFor(CompanionDef d) => Kin.Touches + (d.Rare ? 2 : 0);
        void TickChase(Wildling b, float far, long since)
        {
            if (!b.Engaged) { if (far <= Kin.RunFear) Meet(b, WildMood.Walk); return; }
            if (far > Beasts.WaryAt * 1.8f) { LetBe(b); return; }
            b.PatienceMs -= TickMs;
            if (b.PatienceMs <= 0) { WalkOff(b, "roof"); return; }
            if (b.Mood == WildMood.Hop)
            {
                b.Moving = true;
                b.Position = b.HopFrom + (b.HopTo - b.HopFrom) * Math.Min(1, since / (float)HopMs);
                if (since >= HopMs) SetMood(b, WildMood.Walk);
                return;
            }
            if (far <= Beasts.TouchAt * 0.8f)
            {
                if (b.Score + 1 >= TouchesFor(b.Def)) { Befriend(b); return; }
                b.HopFrom = b.Position;
                b.HopTo = AwayFrom(b, b.Def.Rare ? 5 : 3.4f);
                b.Facing = (b.HopTo - b.HopFrom).NormalizedOr(b.Facing);
                Gained(b, TouchesFor(b.Def));
                SetMood(b, WildMood.Hop);
                return;
            }
            if (b.Mood == WildMood.Halt) { b.Facing = (PlayerPos - b.Position).NormalizedOr(b.Facing); if (since >= Kin.PantMs) SetMood(b, WildMood.Walk); return; }
            if (since >= Kin.RunMs) { SetMood(b, WildMood.Halt); return; }
            if (far > Kin.RunFear * 1.6f) { b.Facing = (PlayerPos - b.Position).NormalizedOr(b.Facing); return; } // it waits, or there is no fun in it
            if (since % 150 == 0 || b.Path.Count == 0) { b.Path.Clear(); b.Path.Add(AwayFrom(b, 1.6f)); }
            Vec2 to = b.Path[0] - b.Position;
            b.Moving = true;
            b.Facing = to.NormalizedOr(b.Facing);
            b.Position = Resolve(b.Position + b.Facing * (Kin.RunSpeed * (b.Def.Rare ? 1.1f : 1) * Dt), 0.25f);
        }

        Vec2 AwayFrom(Wildling b, float step)
        {
            Vec2 best = b.Position;
            float good = float.MinValue;
            for (int i = 0; i < 16; i++)
            {
                double a = i * Math.PI / 8;
                Vec2 at = Resolve(b.Position + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * step, 0.25f);
                float worth = 1.4f * Vec2.Distance(at, PlayerPos) + Vec2.Distance(at, b.Position) - 0.12f * Vec2.Distance(at, b.Home);
                if (worth > good) { good = worth; best = at; }
            }
            return best;
        }

        /// <summary>It steps, and waits to see whether anybody was watching.</summary>
        void TickEcho(Wildling b, float far, long since)
        {
            if (!b.Engaged)
            {
                if (far > Beasts.PlayAt) return;
                Meet(b, WildMood.Halt);
                return;
            }
            if (far > Beasts.WaryAt) { LetBe(b); return; }
            int steps = 3 + b.Score;
            if (b.Mood == WildMood.Halt)
            {
                if (since < 700) return;
                b.Calls.Clear();
                StableRandom r = TameChance(b, b.Step++);
                for (int i = 0; i < steps; i++) { int way = r.Next(4); if (i > 0 && way == b.Calls[i - 1]) way = (way + 1 + r.Next(3)) % 4; b.Calls.Add(way); }
                b.Way = -1;
                SetMood(b, WildMood.Hop);
                return;
            }
            if (b.Mood == WildMood.Hop)
            {
                int now = (int)(since / Kin.StepMs);
                if (now >= steps) { b.Way = -1; b.Heard = 0; tameWay = WayOf(tameMove); SetMood(b, WildMood.Watch); return; }
                if (now != b.Way) { b.Way = now; Emit(EventKind.TameCall, b.Position, b.Calls[now], b.Def.Id); }
                float k = since % Kin.StepMs / (float)Kin.StepMs;
                b.Moving = true;
                b.Lean = FourWays[b.Calls[now]] * (0.7f * (float)Math.Sin(k * Math.PI));
                return;
            }
            // Its turn is over. Only a new press counts as an answer.
            b.Lean = Vec2.Zero;
            int held = WayOf(tameMove);
            bool fresh = held >= 0 && held != tameWay;
            tameWay = held;
            if (!fresh) { if (since < Kin.EchoWaitMs) return; Repeat(); return; }
            Emit(EventKind.TameAnswer, PlayerPos, held, held == b.Calls[b.Heard] ? "yes" : "no");
            if (held != b.Calls[b.Heard]) { Repeat(); return; }
            b.MoodFromMs = TimeMs;
            if (++b.Heard < steps) return;
            SetMood(b, WildMood.Halt);
            Gained(b, Kin.Rounds);

            void Repeat() { SetMood(b, WildMood.Halt); Slip(b, Kin.EchoSlips, "bowed"); }
        }

        /// <summary>It is a ball, and it has decided that the player is the pins.</summary>
        void TickDodge(Wildling b, float far, long since)
        {
            if (!b.Engaged) { if (far <= Beasts.PlayAt + 1) { Meet(b, WildMood.Halt); b.Step = 0; } return; }
            if (far > Beasts.WaryAt * 1.3f) { LetBe(b); return; }
            if (Action == PlayerAction.SlashWindup && far < 2.5f) { WalkOff(b, "struck"); return; }
            switch (b.Mood)
            {
                case WildMood.Halt:
                    if (since < 550) return;
                    b.Kept = 0;
                    SetMood(b, WildMood.Perk);
                    Emit(EventKind.BeastPerks, b.Position, 0, b.Def.Id);
                    return;
                case WildMood.Perk:
                    if (since <= Kin.LockMs) { b.Facing = (PlayerPos - b.Position).NormalizedOr(b.Facing); b.HopFrom = b.Position; b.HopTo = b.Position + b.Facing * Kin.RollFar; }
                    if (since >= Kin.AimMs) SetMood(b, WildMood.Hop);
                    return;
                default:
                    b.Moving = true;
                    b.Position = Resolve(b.Position + b.Facing * (Kin.RollFar * TickMs / Kin.RollMs), 0.3f);
                    if (b.Kept == 0 && Vec2.Distance(b.Position, PlayerPos) < Kin.RollWide && !PlayerInvulnerable) { b.Kept = 1; HurtUntilMs = Math.Max(HurtUntilMs, TimeMs + 300); }
                    if (since < Kin.RollMs) return;
                    SetMood(b, WildMood.Halt);
                    if (b.Kept == 0) Gained(b, Kin.Rolls); else Slip(b, Kin.RollHits, "won");
                    return;
            }
        }

        /// <summary>It swims its round in the open air. Whoever flies stays in its wake.</summary>
        void TickSwim(Wildling b, float far)
        {
            b.Step += TickMs;
            double a = b.Step * 2 * Math.PI / Kin.SwimRoundMs;
            var to = new Vec2(b.Home.X + Kin.SwimWide * (float)Math.Cos(a), b.Home.Y + Kin.SwimHigh * (float)Math.Sin(2 * a));
            b.Facing = (to - b.Position).NormalizedOr(b.Facing);
            b.Position = to;
            b.Moving = true;
            if (!Riding) { b.Engaged = false; return; }
            if (!b.Engaged)
            {
                if (far > Beasts.PlayAt) return;
                int at = b.Step;
                Meet(b, WildMood.Walk);
                b.Step = at;
                return;
            }
            if (far > Kin.SwimFar * 2.5f) { b.Engaged = false; return; }
            bool near = far < Kin.SwimNear, late = far > Kin.SwimFar;
            if (near || late) { b.PatienceMs -= near ? TickMs * 2 : TickMs; if (b.PatienceMs <= 0) WalkOff(b, near ? "splashed" : "clouds"); return; }
            b.PatienceMs = Math.Min(Beasts.PatienceMs, b.PatienceMs + TickMs / 2);
            b.Score += TickMs;
            if (b.Score >= Kin.SwimMs) Befriend(b);
        }

        // ---- trust ----

        /// <summary>0 a stranger that comes along, 1 used to each other, 2 a friend, 3 would stand in front, 4 needs no words.</summary>
        public int HeartsOf(Companion c) { int n = 0; while (n < 4 && c.Trust >= Kin.Hearts[n]) n++; return n; }
        public int NextHeart(Companion c) { int n = HeartsOf(c); return n == 4 ? TrustFull : Kin.Hearts[n]; }

        void Trusts(Companion c, int more)
        {
            int before = HeartsOf(c);
            c.Trust = Math.Min(TrustFull, c.Trust + more);
            if (HeartsOf(c) > before) Emit(EventKind.BeastTrusts, c == Walking ? AllyPos : PlayerPos, HeartsOf(c), c.Def.Id);
        }

        int besideMs;
        void TickTrust()
        {
            if (!AllyHere || !PlayerMoving) return;
            besideMs += TickMs;
            if (besideMs < Kin.WalkMs) return;
            besideMs = 0;
            Trusts(Walking, Kin.WalkTrust);
        }

        public bool CanStroke(Companion c) => CanTendBeasts && c.StrokeDay < Day;
        /// <summary>Once a day it counts. After that it is only pleasant.</summary>
        public void Stroke(Companion c) { if (!CanStroke(c)) return; c.StrokeDay = Day; Trusts(c, Kin.StrokeTrust); }

        /// <summary>A friend does not wait to be asked, but it takes its time.</summary>
        long ownReadyMs;
        void ActAlone()
        {
            if (Walking.Def.IsPet || HeartsOf(Walking) < 2 || TimeMs < ownReadyMs || TimeMs < AllyReadyMs || SoulOut || KinStorm != null || !FoeAwake(out Vec2 foe) || Vec2.Distance(foe, PlayerPos) > Beasts.OrderReach) return;
            if (ownReadyMs == 0) { ownReadyMs = TimeMs + 2500; return; }
            ownReadyMs = TimeMs + Walking.Def.CooldownMs * Kin.OwnRest;
            SetAlly(ActOf(Walking.Def));
            Emit(EventKind.BeastOrdered, AllyPos, 1, Walking.Def.Id);
        }

        /// <summary>The blow that would have been the last one lands on something else. Once a day.</summary>
        bool BeastShields()
        {
            if (Beasts == null || InTrial && !Hunted || Storming || !AllyHere || Walking.Def.IsPet || HeartsOf(Walking) < 3 || Walking.SavedDay == Day || SoulOut) return false;
            Walking.SavedDay = Day;
            PlayerHp = Math.Max(1, MaxHp * Kin.ShieldPercent / 100);
            AllyPos = Resolve(PlayerPos + PlayerFacing * 0.6f, 0.2f);
            SetAlly(AllyAct.Follow);
            AllyReadyMs = TimeMs + Kin.ShieldRestMs;
            HoldFoe(1500);
            Emit(EventKind.BeastShields, AllyPos, 0, Walking.Def.Id);
            return true;
        }

        const int RamMs = 420, RainAtMs = 900, RainAgainMs = 1700, CrowAtMs = 520, MendAtMs = 600, RollHitMs = 380, WaveAtMs = 480;
        long shieldUntilMs;
        /// <summary>The turtle stands in front. The next blow is its business.</summary>
        public bool TurtleGuards => TimeMs < shieldUntilMs && AllyHere && ActOf(Walking.Def) == AllyAct.Shield;
        bool TurtleTakes(string cause)
        {
            if (!TurtleGuards || cause == "bolt" || cause == "cloud") return false;
            shieldUntilMs = StageOf(Walking) >= 2 && Ally == AllyAct.Shield && !shieldTwice ? shieldUntilMs : TimeMs;
            shieldTwice = true;
            Emit(EventKind.BeastStruck, AllyPos, 0, Walking.Def.Id);
            return true;
        }
        bool shieldTwice;

        void TickLaterOrder(Vec2 foe, bool awake, long ms, Action<int, int> bite)
        {
            CompanionDef d = Walking.Def;
            Vec2 to = foe - AllyPos;
            switch (Ally)
            {
                case AllyAct.Ram:
                case AllyAct.Wave:
                {
                    // Straight through and out on the other side. The carp takes the sea along.
                    long at = Ally == AllyAct.Ram ? RamMs : WaveAtMs;
                    if (ms <= at) { AllyPos = allyFrom + (foe - allyFrom) * (ms / (float)at); AllyFacing = to.NormalizedOr(AllyFacing); AllyMoving = true; }
                    if (ms == at)
                    {
                        if (Ally == AllyAct.Wave) { Vec2 along = AllyFacing; if (Arts != null) AddStrip(foe - along * 2.2f, foe + along * 2.2f, Raised(5000) / TickMs * TickMs); foeWetUntilMs = Math.Max(foeWetUntilMs, TimeMs + Raised(5000)); }
                        bite(d.Damage, d.HoldMs);
                    }
                    else if (awake && ms == at + 600) bite(d.Damage / 2, 0);
                    else if (ms > at && ms < at + 300) AllyGo(AllyPos + AllyFacing, Beasts.FollowSpeed * 1.8f);
                    else if (ms >= at + (awake ? 700 : 350)) SetAlly(AllyAct.Follow);
                    break;
                }
                case AllyAct.Rain:
                    AllyFacing = to.NormalizedOr(AllyFacing);
                    if (ms == 300) { foeWetUntilMs = Math.Max(foeWetUntilMs, TimeMs + Raised(6000)); if (Arts != null) AddStrip(foe + new Vec2(-1.2f, 0), foe + new Vec2(1.2f, 0), Raised(6000) / TickMs * TickMs); }
                    if (ms == RainAtMs || awake && ms == RainAgainMs) { Emit(EventKind.BoltStruck, foe); bite(d.Damage, ms == RainAtMs ? d.HoldMs : 0); }
                    else if (ms >= (awake ? RainAgainMs : RainAtMs) + 300) SetAlly(AllyAct.Follow);
                    break;
                case AllyAct.Blaze:
                    // One breath of it, and then it goes on burning by itself.
                    AllyFacing = to.NormalizedOr(AllyFacing);
                    if (ms == 420) bite(d.Damage, d.HoldMs);
                    else if (ms > 420 && ms <= (awake ? 2420 : 1620) && (ms - 420) % 400 == 0) bite(Math.Max(1, d.Damage / 4), 0);
                    else if (ms > (awake ? 2600 : 1800)) SetAlly(AllyAct.Follow);
                    break;
                case AllyAct.Shield:
                    if (ms == TickMs) { shieldUntilMs = TimeMs + Raised(d.HoldMs); shieldTwice = false; }
                    if (Vec2.Distance(PlayerPos + (foe - PlayerPos).NormalizedOr(PlayerFacing) * 0.8f, AllyPos) > 0.15f) AllyGo(PlayerPos + (foe - PlayerPos).NormalizedOr(PlayerFacing) * 0.8f, Beasts.FollowSpeed * 2.2f);
                    AllyFacing = to.NormalizedOr(AllyFacing);
                    if (ms == 400 && to.Length < 6) bite(d.Damage, 0);
                    if (TimeMs >= shieldUntilMs && ms > 500) SetAlly(AllyAct.Follow);
                    break;
                case AllyAct.Crow:
                    AllyFacing = to.NormalizedOr(AllyFacing);
                    if (ms == CrowAtMs) { bite(ShadeHere && !FightsWarden ? d.Damage * 3 / 2 : d.Damage, d.HoldMs); if (awake) QiMilli = Math.Min(MaxQi * 1000, QiMilli + 12000); }
                    else if (ms >= CrowAtMs + 400) SetAlly(AllyAct.Follow);
                    break;
                case AllyAct.Mend:
                    AllyFacing = (PlayerPos - AllyPos).NormalizedOr(AllyFacing);
                    if (ms == MendAtMs) { int more = Math.Min(Raised(MaxHp * 12 / 100), MaxHp - PlayerHp); PlayerHp += more; Emit(EventKind.BeastMends, PlayerPos, more, d.Id); bite(d.Damage, awake ? d.HoldMs : d.HoldMs / 2); }
                    else if (ms >= MendAtMs + 300) SetAlly(AllyAct.Follow);
                    break;
                case AllyAct.Roll:
                {
                    // Back and forth, like something that has forgotten how to stop.
                    int turns = awake ? 4 : 3, turn = (int)((ms - TickMs) / RollHitMs);
                    long part = (ms - TickMs) % RollHitMs + TickMs;
                    if (part == TickMs) { allyFrom = AllyPos; allyGoal = foe + (foe - AllyPos).NormalizedOr(AllyFacing) * 1.6f; }
                    if (turn >= turns) { SetAlly(AllyAct.Follow); break; }
                    AllyFacing = (allyGoal - allyFrom).NormalizedOr(AllyFacing);
                    AllyPos = Resolve(allyFrom + (allyGoal - allyFrom) * (part / (float)RollHitMs), 0.2f);
                    AllyMoving = true;
                    if (part == RollHitMs / 2 / TickMs * TickMs) bite(d.Damage, turn == turns - 1 ? d.HoldMs : 0);
                    break;
                }
            }
        }

        // ---- a beast sits under heaven like anybody else ----

        public bool KnowsSitting(Companion c) => StageOf(c) >= 2;
        void DaysOfBeasts(int days)
        {
            if (Beasts == null || days <= 0) return;
            foreach (Companion c in Companions)
            {
                bool knew = KnowsSitting(c);
                if (days >= 30) c.Growth = Math.Min(Beasts.Need(c.Def, 1), c.Growth + days / 30); // nobody starves out there, they only grow without anybody seeing it
                if (knew && !c.Formed) c.Dao = (int)Math.Min(Kin.DaoNeed, c.Dao + (long)days * (c == Walking ? 2 : 1));
            }
        }
        /// <summary>Whatever falls while it stands there leaves some qi behind, and nobody else wants it.</summary>
        void BeastFeeds() { if (Beasts != null && AllyHere && KnowsSitting(Walking) && !Walking.Formed) Walking.Dao = Math.Min(Kin.DaoNeed, Walking.Dao + 1); }

        public KinTrial KinStorm { get; private set; }
        /// <summary>Returns why not, or null.</summary>
        public string WhyNotCross(Companion c) => c.Formed ? "done" : !KnowsSitting(c) || c.Dao < Kin.DaoNeed ? "dao" : HeartsOf(c) < 3 ? "trust" : !InLand || InTown || AtSky ? "roof" : c != Walking || !AllyHere ? "away" : null;
        public void Cross(Companion c)
        {
            if (!CanTendBeasts || WhyNotCross(c) != null) return;
            PlayerHp = MaxHp;
            KinStorm = new KinTrial { Who = c, At = AllyPos = Resolve(PlayerPos + new Vec2(0, 1.2f), 0.5f), NextMs = TimeMs + 1600 };
            SetAlly(AllyAct.Follow);
            Emit(EventKind.KinStormCame, AllyPos, Kin.Bolts, c.Def.Id);
        }

        void EndKinStorm(string how)
        {
            Companion c = KinStorm.Who;
            KinStorm = null;
            if (how == "done") { c.Formed = true; Trusts(c, 10); }
            else c.Dao = Math.Max(0, c.Dao - Kin.DaoLost);
            Emit(EventKind.KinStormEnded, AllyPos, how == "done" ? 1 : 0, how);
        }

        void TickKinStorm()
        {
            KinTrial t = KinStorm;
            if (t == null) return;
            if (!InLand || !AllyHere || t.Who != Walking) { KinStorm = null; return; }
            AllyPos = t.At;
            if (Vec2.Distance(PlayerPos, t.At) > Kin.TrialRoom) { EndKinStorm("left"); return; }
            if (t.Sent < Kin.Bolts && TimeMs >= t.NextMs)
            {
                var r = new StableRandom(Seed, "kinstorm", Day + "." + t.Who.Def.Id + "." + t.Sent);
                bool mine = t.Sent % 3 == 2;
                double a = r.Next(360) * Math.PI / 180;
                Vec2 at = mine ? PlayerPos : Resolve(t.At + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (1.1f + r.Next(70) / 100f), Tuning.PlayerRadius);
                t.Bolts.Add(new KinBolt { At = at, AtPlayer = mine, StrikeMs = TimeMs + Kin.BoltWarnMs });
                t.Sent++;
                t.NextMs = TimeMs + Kin.BoltGapMs;
                Emit(EventKind.KinBoltAimed, at, 0, mine ? "player" : "beast");
            }
            for (int i = 0; i < t.Bolts.Count; i++)
            {
                KinBolt b = t.Bolts[i];
                if (TimeMs < b.StrikeMs) continue;
                t.Bolts.RemoveAt(i--);
                Emit(EventKind.BoltStruck, b.At);
                bool under = Vec2.Distance(b.At, PlayerPos) <= Kin.BoltReach;
                if (under && !(b.AtPlayer && PlayerInvulnerable))
                {
                    // A dash gets out of the way of one's own. Standing in for somebody else is another matter.
                    if (PlayerHp <= Kin.BoltDamage) { PlayerHp = 1; EndKinStorm("fell"); return; }
                    PlayerHp -= Kin.BoltDamage;
                    HurtUntilMs = TimeMs + Tuning.HurtMs / 2;
                    Emit(EventKind.KinBoltTaken, b.At, Kin.BoltDamage, b.AtPlayer ? "player" : "beast");
                }
                else if (!b.AtPlayer)
                {
                    t.Hits++;
                    Emit(EventKind.KinBoltHurt, t.At, Kin.BoltHits - t.Hits, t.Who.Def.Id);
                    if (t.Hits >= Kin.BoltHits) { EndKinStorm("down"); return; }
                }
            }
            if (t.Sent >= Kin.Bolts && t.Bolts.Count == 0) EndKinStorm("done");
        }

        // ---- riding one ----

        /// <summary>The one the player sits on, in the air or on the ground.</summary>
        public Companion Astride { get; private set; }
        /// <summary>On its back with its feet on the ground.</summary>
        public bool Saddled => Astride != null && !Riding;
        public bool Bursting => Astride != null && TimeMs < burstUntilMs;
        long burstUntilMs;
        Vec2 burstWay;
        bool burstHit;
        /// <summary>Which way it faces. It looks where it goes, not where the player looks.</summary>
        public Vec2 SteedFacing { get; private set; } = new Vec2(1, 0);

        float SteedStride => Astride.Def.Steed.Stride * (Astride.Formed ? 1.12f : 1) * (Astride.Def.Steed.Burst == BurstKind.Shell && AtCoast && Depth > 0.03f ? 1.7f : 1);
        bool SteedSwims => Saddled && Astride.Def.Steed.Burst == BurstKind.Shell;

        /// <summary>The one that would come if somebody whistled: whoever walks along, or the first that can carry.</summary>
        public Companion SteedToCall => Walking?.Def.Steed != null ? Walking : Companions.Find(c => c.Def.Steed != null && WhyNotCarry(c) == null) ?? Companions.Find(c => c.Def.Steed != null);
        /// <summary>Returns why it would not, or null.</summary>
        public string WhyNotCarry(Companion c) => c?.Def.Steed == null ? "steed_none" : StageOf(c) < 1 ? "steed_young" : HeartsOf(c) < 1 ? "steed_shy" : Realm < c.Def.Steed.Realm ? "steed_realm_" + (int)c.Def.Steed.Realm : null;

        /// <summary>Returns why not, or null.</summary>
        public string ToggleSteed(Companion c = null)
        {
            if (Astride != null) { if (Riding && OverVoid) return "ride_void"; StepDown(); return null; }
            if (Beasts == null) return "steed_none";
            if (Riding) return "steed_sword";
            c ??= SteedToCall;
            if (WhyNotCarry(c) is string why) return why;
            if (!InLand) return "steed_here";
            if (InTown) return "steed_town";
            if (AtNether) return "steed_nether";
            if (AtSky && !c.Def.Steed.Flies) return "steed_sky";
            if (AtMount && c.Def.Steed.Flies && !GateRaised) return "ride_mount";
            if (CratesHeld > 0) return "steed_laden";
            if (!Free || KinStorm != null || Hunted) return "steed_fight";
            if (c != Walking) CallAlong(c);
            Astride = c;
            burstUntilMs = 0;
            if (c.Def.Steed.Flies) riding = true;
            SteedFacing = PlayerFacing;
            Emit(EventKind.SteedMounted, PlayerPos, 0, c.Def.Id);
            return null;
        }

        /// <summary>Feet on the ground again, on the nearest piece of it that is free.</summary>
        void StepDown(string how = null)
        {
            if (Astride == null) return;
            string id = Astride.Def.Id;
            Astride = null;
            if (Riding) Alight();
            burstUntilMs = 0;
            PlayerPos = NearestFit(PlayerPos);
            AllyPos = Resolve(PlayerPos + new Vec2(0.7f, 0.1f), 0.2f);
            SetAlly(AllyAct.Follow);
            DashReadyMs = Math.Min(DashReadyMs, TimeMs + DashCooldownMs);
            Emit(EventKind.SteedLeft, PlayerPos, 0, how ?? id);
        }

        void SteedBurst(Vec2 move, Vec2 aim)
        {
            if (TimeMs < DashReadyMs) return; // stays buffered: it may become ready inside the window
            buffered = Command.None;
            SteedDef s = Astride.Def.Steed;
            burstWay = move.NormalizedOr(s.Burst == BurstKind.Shell ? Vec2.Zero : aim);
            burstUntilMs = TimeMs + s.BurstMs;
            burstHit = false;
            DashReadyMs = TimeMs + s.RestMs;
            Emit(EventKind.SteedBurst, PlayerPos, s.BurstMs, Astride.Def.Id);
        }

        /// <summary>Called while the player moves. True when the burst has moved them already.</summary>
        bool TickBurst()
        {
            if (!Bursting) return false;
            SteedDef s = Astride.Def.Steed;
            PlayerMoving = true;
            Vec2 next = PlayerPos + burstWay * (s.BurstSpeed * Dt);
            if (s.Burst == BurstKind.Charge && !burstHit && FoeAwake(out Vec2 foe) && Vec2.Distance(foe, PlayerPos) < 1.3f + FoeGirth)
            {
                burstHit = true;
                Emit(EventKind.BeastStruck, foe, Astride.Def.Damage, Astride.Def.Id);
                if (StrikeFoe(Raised(Astride.Def.Damage), "beast." + Astride.Def.Id) && FoeAwake(out _)) HoldFoe(Raised(Astride.Def.HoldMs));
            }
            bool over = s.Burst == BurstKind.Leap || Riding;
            PlayerPos = over ? Above(next) : Resolve(next, Tuning.PlayerRadius);
            if (s.Burst == BurstKind.Leap && TimeMs + TickMs >= burstUntilMs) PlayerPos = NearestFit(PlayerPos);
            return true;
        }

        /// <summary>In the shell, in the air or already past: nothing lands. Otherwise whoever is hit is thrown.</summary>
        bool SteedTakes()
        {
            if (Bursting && Astride.Def.Steed.Burst != BurstKind.Charge) { Emit(EventKind.CoreGuarded, PlayerPos); return true; }
            return false;
        }
        void ThrownOff() { if (Saddled && !SteedSwims) StepDown("hit"); }

        void QuietSteed() { if (Astride != null) { Astride = null; riding = false; } burstUntilMs = 0; KinStorm = null; }

        // ---- for tests, previews and the automatic run ----

        public Companion RehearseKin(string id, int growth, int trust, bool formed = false, int dao = 0)
        {
            Companion c = RehearseCompanion(id, growth);
            c.Trust = trust;
            c.Formed = formed;
            c.Dao = formed ? Kin.DaoNeed : dao;
            return c;
        }
    }
}
