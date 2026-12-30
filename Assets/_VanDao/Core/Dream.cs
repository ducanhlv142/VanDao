using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    public enum DreamFamily { Lamp, Shadow, Water, Wind, Debt }
    public enum DreamLaw { None, /* the floor pulls one way, then the other */ Current, /* what the player did comes after them */ Echo, /* standing in it costs blood, and only what falls gives some back */ Hunger, /* it goes on only while the player does */ Still, /* what the light rests on breaks easily */ Beam, /* everything happens on the other side too */ Mirror }
    public enum DreamRoom { Waves, Lamp, Shards, Falling, Quiet, Knot }
    public enum DreamPhase { /* the first light, before anything */ Start, Play, Gift, Doors, /* the knot is open and waits for a choice */ End }
    public enum KnotKind { Giant, Crowd, Threads }
    public enum DreamEnd { None, Told, Slept, Taken }

    /// <summary>One thing out of a dream that stays with the player until they wake.</summary>
    public sealed class BoonDef
    {
        public string Id;
        public DreamFamily Family;
        /// <summary>Set for the ones that only come to somebody who already holds both.</summary>
        public DreamFamily? Second;
        /// <summary>The one that has to be held first, or null.</summary>
        public string Needs;
        /// <summary>What it is worth. The text says these numbers.</summary>
        public int A, B;
    }

    /// <summary>Somebody whose pillow can be slept on.</summary>
    public sealed class DreamerDef { public string Trade, Boon, Item; public DreamLaw Law; public KnotKind Knot; }

    public sealed class ShapeDef
    {
        public float Speed, Range, Size;
        /// <summary>In cuts, before the depth is counted.</summary>
        public float Hits;
        /// <summary>Of all the health the player has.</summary>
        public int Percent, WindupMs, RecoverMs;
    }

    /// <summary>A woman who buys and sells pillows, and what is inside them.</summary>
    public sealed class DreamDef
    {
        public const string Trade = "pillowseller", Nobody = "nobody", Own = "own";
        public const int Rooms = 5;
        public VillagerDef Seller;
        public readonly List<DreamerDef> Dreamers = new List<DreamerDef>();
        public readonly List<BoonDef> Boons = new List<BoonDef>();
        public readonly ShapeDef[] Shapes = new ShapeDef[(int)ShapeKind.Peg + 1];
        public int Deepest, HpPercent, DamagePercent, GraceMs, StruckMs, LampMs, LampHits, ShardMs, Shards, ShardsEnough, FallingMs, FallEveryMs, FallWarnMs, FallPercent, SpawnMs;
        public float FallWide;
        public int FlowMs, CalmMs, EchoMs, EchoPercent, HungerMs, HungerFeeds, StillPercent, BeamTurn, BeamAngle, LitPercent, DarkPercent;
        public float Flow;
        public int RoomSand, KnotSand, QuietHeal, QuietCost, GuideSand, RerollSand, FourthSand, PracticeSand, Practice, SettledForOwn, DeepForSecond, YearCost, SeatYears;
        public readonly List<(string item, int sand)> Wares = new List<(string, int)>();
        public string OwnItem;

        public DreamerDef Of(string trade) => Dreamers.Find(d => d.Trade == trade);
        public BoonDef Boon(string id) => Boons.Find(b => b.Id == id);

        public static DreamDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person)
        {
            var d = new DreamDef { Seller = person(o.Object("person")) };
            if (d.Seller.Trade != Trade) throw new DataException(o.Where + ".person: is not the " + Trade);
            T Word<T>(JsonObject p, string key) where T : struct { string s = p.String(key); return Enum.TryParse(s, out T v) && v.ToString() == s ? v : throw new DataException(p.Where + "." + key + ": no such thing as " + s); }
            int Ticks(JsonObject p, string key) { int ms = p.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            foreach (object raw in o.List("boons"))
            {
                var p = new JsonObject(raw, o.Where + ".boons[" + d.Boons.Count + "]");
                var b = new BoonDef { Id = p.String("id"), Family = Word<DreamFamily>(p, "family"), A = p.Int("a", 0, 100000), B = p.Int("b", 0, 100000) };
                if (p.Has("second")) b.Second = Word<DreamFamily>(p, "second");
                if (p.Has("needs")) { b.Needs = p.String("needs"); if (d.Boon(b.Needs) == null) throw new DataException(p.Where + ".needs: no boon " + b.Needs); }
                p.Done();
                if (d.Boon(b.Id) != null || Array.IndexOf(DreamBoons.All, b.Id) < 0) throw new DataException(p.Where + ".id: " + b.Id + " twice, or nobody knows what it does");
                d.Boons.Add(b);
            }
            if (d.Boons.Count != DreamBoons.All.Length) throw new DataException(o.Where + ".boons: some are missing");
            foreach (object raw in o.List("dreamers"))
            {
                var p = new JsonObject(raw, o.Where + ".dreamers[" + d.Dreamers.Count + "]");
                var x = new DreamerDef { Trade = p.String("trade"), Law = Word<DreamLaw>(p, "law"), Knot = Word<KnotKind>(p, "knot"), Boon = p.String("boon"), Item = p.String("item") };
                p.Done();
                if (d.Boon(x.Boon) == null) throw new DataException(p.Where + ".boon: no boon " + x.Boon);
                if (x.Law == DreamLaw.None || d.Dreamers.Exists(y => y.Trade == x.Trade || y.Law == x.Law)) throw new DataException(p.Where + ": every dreamer has a law of their own");
                d.Dreamers.Add(x);
            }
            JsonObject t = o.Object("shapes");
            for (int i = 0; i < d.Shapes.Length; i++)
            {
                JsonObject p = t.Object(((ShapeKind)i).ToString().ToLowerInvariant());
                d.Shapes[i] = new ShapeDef { Hits = p.Float("hits", 0.5f, 200), Speed = p.Float("speed", 0, 10), Range = p.Float("range", 0, 12), Size = p.Float("size", 0.2f, 2), Percent = p.Int("percent", 0, 100), WindupMs = Ticks(p, "windupMs"), RecoverMs = Ticks(p, "recoverMs") };
                p.Done();
            }
            t.Done();
            t = o.Object("rooms");
            d.Deepest = t.Int("deepest", 1, 20); d.HpPercent = t.Int("hpPercent", 0, 200); d.DamagePercent = t.Int("damagePercent", 0, 200); d.GraceMs = Ticks(t, "graceMs"); d.StruckMs = Ticks(t, "struckMs"); d.SpawnMs = Ticks(t, "spawnMs");
            d.LampMs = Ticks(t, "lampMs"); d.LampHits = t.Int("lampHits", 1, 100); d.ShardMs = Ticks(t, "shardMs"); d.Shards = t.Int("shards", 1, 30); d.ShardsEnough = t.Int("shardsEnough", 1, d.Shards);
            d.FallingMs = Ticks(t, "fallingMs"); d.FallEveryMs = Ticks(t, "fallEveryMs"); d.FallWarnMs = Ticks(t, "fallWarnMs"); d.FallPercent = t.Int("fallPercent", 1, 100); d.FallWide = t.Float("fallWide", 0.3f, 4); d.QuietHeal = t.Int("quietHeal", 1, 100); d.QuietCost = t.Int("quietCost", 1, 90);
            t.Done();
            t = o.Object("laws");
            d.FlowMs = Ticks(t, "flowMs"); d.CalmMs = Ticks(t, "calmMs"); d.Flow = t.Float("flow", 0, 5); d.EchoMs = Ticks(t, "echoMs"); d.EchoPercent = t.Int("echoPercent", 0, 100); d.HungerMs = Ticks(t, "hungerMs"); d.HungerFeeds = t.Int("hungerFeeds", 0, 100);
            d.StillPercent = t.Int("stillPercent", 1, 100); d.BeamTurn = t.Int("beamTurn", 1, 360); d.BeamAngle = t.Int("beamAngle", 5, 180); d.LitPercent = t.Int("litPercent", 100, 400); d.DarkPercent = t.Int("darkPercent", 1, 100);
            if (d.CalmMs >= d.FlowMs) throw new DataException(t.Where + ".calmMs: it would never flow");
            t.Done();
            t = o.Object("sand");
            d.RoomSand = t.Int("room", 0, 100); d.KnotSand = t.Int("knot", 0, 100); d.GuideSand = t.Int("guide", 1, 1000); d.RerollSand = t.Int("reroll", 1, 1000); d.FourthSand = t.Int("fourth", 1, 1000); d.PracticeSand = t.Int("practiceCost", 1, 1000); d.Practice = t.Int("practice", 1, 100);
            d.SettledForOwn = t.Int("settledForOwn", 0, d.Dreamers.Count); d.DeepForSecond = t.Int("deepForSecond", 1, d.Deepest); d.YearCost = t.Int("yearCost", 1, 100); d.SeatYears = t.Int("seatYears", 1, 100); d.OwnItem = t.String("ownItem");
            foreach (object raw in t.List("wares")) { var p = new JsonObject(raw, t.Where + ".wares[" + d.Wares.Count + "]"); d.Wares.Add((p.String("item"), p.Int("sand", 1, 1000))); p.Done(); }
            t.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>What each thing out of a dream is called in the rules. The numbers are in the data.</summary>
    public static class DreamBoons
    {
        public const string Burn = "lamp.burn", Spread = "lamp.spread", Heat = "lamp.heat", Hearth = "lamp.hearth",
            Double = "shadow.double", Answer = "shadow.answer", Veil = "shadow.veil", Twice = "shadow.twice",
            Pull = "water.pull", Ring = "water.ring", Rest = "water.rest", Heavy = "water.heavy",
            Crescent = "wind.crescent", Quick = "wind.quick", Stride = "wind.stride", Turn = "wind.turn",
            Edge = "debt.edge", Brink = "debt.brink", Year = "debt.year", Greed = "debt.greed",
            Kindled = "duo.lampshadow", Storm = "duo.waterwind", Bellows = "duo.lampwind", Interest = "duo.shadowdebt", Ripple = "duo.waterdebt";
        public static readonly string[] All = { Burn, Spread, Heat, Hearth, Double, Answer, Veil, Twice, Pull, Ring, Rest, Heavy, Crescent, Quick, Stride, Turn, Edge, Brink, Year, Greed, Kindled, Storm, Bellows, Interest, Ripple };
    }

    public sealed class DreamDoor { public Vec2 At; public DreamRoom Room; public DreamFamily Family; }

    /// <summary>One night on somebody's pillow. Nothing of it is kept except the sand.</summary>
    public sealed class DreamRun
    {
        public string Of;
        public int Depth, Room, Sand, Number;
        public DreamRoom Kind;
        public DreamPhase Phase;
        public KnotKind Knot;
        /// <summary>One law as a rule, two far down.</summary>
        public readonly List<DreamLaw> Laws = new List<DreamLaw>();
        public readonly List<string> Boons = new List<string>();
        public DreamFamily Family;
        /// <summary>What the light of this room holds out.</summary>
        public readonly List<string> Offer = new List<string>();
        public readonly List<DreamDoor> Doors = new List<DreamDoor>();
        public readonly List<Shape> Shapes = new List<Shape>();
        public readonly List<DreamOrb> Orbs = new List<DreamOrb>();
        public readonly List<DreamFall> Falls = new List<DreamFall>();
        public readonly List<DreamWave> Waves = new List<DreamWave>();
        /// <summary>Doubles that wait to strike, and other things of the player's that take a moment.</summary>
        public readonly List<DreamWork> Works = new List<DreamWork>();
        /// <summary>Time as the dream counts it. It can run slower than the player's.</summary>
        public long Clock { get; internal set; }
        public long PhaseMs { get; internal set; }
        /// <summary>How long this room still goes on, for the rooms that end by themselves. In dream time.</summary>
        public long UntilMs { get; internal set; }
        public int LampHp, LampMost, Shard = -1, Caught, Missed, Left;
        public Vec2 ShardAt;
        public long ShardGoneMs;
        /// <summary>The room was lived through but what it asked for was lost.</summary>
        public bool Failed;
        public bool QuietSeen, YearSpent, Rerolled;
        public Vec2 Push;
        public Vec2? EchoAt;
        public Vec2 EchoFacing;
        public float BeamAngle;
        internal int hpBefore, qiBefore;
        internal long clockMicro, nextSpawnMs, nextFallMs, nextHungerMs, safeMs = -1, graceMs = -1, answerMs = -1;
        internal int landed, slashes;
        internal long evadedMs = -1;
        /// <summary>Set on the blow that ends it. The dream lets go at the end of the tick, not in the middle of one.</summary>
        internal bool fallen, cutNow;
        internal readonly List<(Vec2 at, Vec2 facing, bool cut)> Trail = new List<(Vec2, Vec2, bool)>();
        public bool Has(string boon) => Boons.Contains(boon);
        public bool Under(DreamLaw law) => Phase == DreamPhase.Play && Laws.Contains(law);
        public int CountOf(DreamFamily f) => Boons.FindAll(b => b.StartsWith(f.ToString().ToLowerInvariant() + ".", StringComparison.Ordinal)).Count;
    }

    /// <summary>Other people's dreams: how one gets in, the row of rooms, what is carried from one to the next, and what comes of it.</summary>
    public sealed partial class World
    {
        public DreamDef Dreams => Wilds?.Dream;
        /// <summary>Null while awake.</summary>
        public DreamRun Dream { get; private set; }
        public bool Dreaming => Dream != null;
        public int DreamSand { get; internal set; }
        public int DreamRuns { get; internal set; }
        /// <summary>The deepest that was dreamt to the end.</summary>
        public int DreamDeep { get; internal set; }
        public static readonly Vec2 DreamMiddle = new Vec2(9, 4.6f), DreamDoorway = new Vec2(9, 1.1f);
        static readonly Vec2 LeftDoor = new Vec2(5.2f, 7.6f), RightDoor = new Vec2(12.8f, 7.6f), LastDoor = new Vec2(9, 7.6f);

        // ---- the woman with the pillows ----

        public bool IsPillowSeller(string id) => Dreams != null && id == Dreams.Seller.Id;
        (PlainMap land, Vec2 at) pillows;
        /// <summary>Near the market, out of its noise. Found apart and after everything else, so nothing in an older world moves.</summary>
        public Vec2 PillowsAt
        {
            get
            {
                PlainMap m = PlainLand;
                if (ReferenceEquals(pillows.land, m)) return pillows.at;
                WildMap g = m.Ground;
                var floor = new Vec2(Plain.Width, Plain.Height);
                var r = new StableRandom(Seed, "plain", "pillows");
                var busy = new List<(Vec2 at, float far)> { (UpdraftAt, 5), (StairAt, 5), (FordAt, 5), (CampAt, 5) };
                foreach (Vec2 p in g.Gates.Values) busy.Add((p, 4));
                foreach (LandmarkDef l in Plain.Landmarks) busy.Add((g.Points[l.Id], l.Clear + 2));
                foreach (Vec2 p in g.Nooks) busy.Add((p, 3));
                foreach (var l in m.Lairs) busy.Add((l.at, 7));
                foreach (Vec2 p in VeinOf(Place.Plain).Eyes) busy.Add((p, 4));
                HerbMap herbs = HerbsOf(Place.Plain);
                busy.Add((herbs.Furnace, 4));
                foreach (var b in herbs.Beds) busy.Add((b.at, 3));
                foreach (string t in FeudDef.Trades) busy.Add((FeudCamp(t), 5));
                foreach (InsightPlace p in Insight.Places) if (p.Land == Place.Plain) busy.Add((SpotOf(p), 4));
                busy.Add((InsightSpot(Place.Plain, InsightDef.Stall), 4)); busy.Add((InsightSpot(Place.Plain, InsightDef.Seat), 4));
                foreach (string id in OldBeastSpots(Place.Plain)) busy.Add((BeastSpot(Place.Plain, id), 5));
                foreach (CompanionDef k in Beasts.Kinds) if (k.Land == Place.Plain && k.IsLater && !k.Roams && !k.Rare) busy.Add((BeastSpot(Place.Plain, k.Id), 6));
                Vec2 market = g.Points[PlainDef.Market];
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.99, Math.Max(0, i - 200)); // whatever is asked for, it ends
                    double turn = r.Next(3600) * Math.PI / 1800;
                    Vec2 at = market + new Vec2((float)Math.Cos(turn), (float)Math.Sin(turn)) * (7 + r.Cm(5 + Math.Min(40, i / 40)));
                    if (at.X < 2.5f || at.Y < 2.5f || at.X > floor.X - 2.5f || at.Y > floor.Y - 2.5f) continue;
                    if (busy.Exists(b => Vec2.Distance(b.at, at) < b.far * slack) || g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 1.2f * slack)) continue;
                    if (!g.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                    pillows = (m, at);
                    return at;
                }
            }
        }

        string PersonAt(string trade) => Villagers.Find(v => v.Def.Trade == trade)?.Def.Id ?? WildFolk.Find(v => v.Def.Trade == trade)?.Def.Id;
        /// <summary>free, took, open, or gone when that person is not there to leave a pillow any more.</summary>
        public string DreamerState(string trade) => Heard.Contains("dream.free." + trade) ? "free" : Heard.Contains("dream.took." + trade) ? "took" : PersonAt(trade) is string id && !IsHeir(id) && !HasGone(id) ? "open" : "gone";
        public int DreamersSettled { get { int n = 0; foreach (DreamerDef d in Dreams.Dreamers) if (DreamerState(d.Trade) == "free" || DreamerState(d.Trade) == "took") n++; return n; } }
        public DreamEnd HerEnd => Heard.Contains("dream_end.told") ? DreamEnd.Told : Heard.Contains("dream_end.slept") ? DreamEnd.Slept : Heard.Contains("dream_end.taken") ? DreamEnd.Taken : DreamEnd.None;
        /// <summary>Nobody else's pillow is left, and enough of them were seen to the end.</summary>
        public bool HerPillowOut => Dreams != null && HerEnd == DreamEnd.None && !IsHeir(Dreams.Seller.Id) && DreamersSettled >= Dreams.SettledForOwn && Dreams.Dreamers.TrueForAll(d => DreamerState(d.Trade) != "open");
        public int DeepestNow => Dreams == null ? 0 : Math.Min(Dreams.Deepest, DreamDeep + 1);
        /// <summary>Whoever has slept on more pillows sinks deeper into the next.</summary>
        public int DepthOf(string whose) => Math.Min(Dreams.Deepest, whose == DreamDef.Own ? 3 : 1 + DreamersSettled / 2);
        /// <summary>Somebody dreamt of her door from the outside, and the player was there.</summary>
        public bool KnowsTheDoor => DreamerState("porter") == "free" || DreamerState("porter") == "took";
        /// <summary>What lies on the mat today: three at most, others tomorrow.</summary>
        public List<string> PillowsToday
        {
            get
            {
                List<DreamerDef> open = Dreams.Dreamers.FindAll(d => DreamerState(d.Trade) == "open");
                var today = new List<string>();
                for (int i = 0; i < Math.Min(3, open.Count); i++) today.Add(open[(Day + i) % open.Count].Trade);
                return today;
            }
        }
        public bool CanSleepOn(string whose) => Free && AtPlain && Dreams != null && Vec2.Distance(PlayerPos, PersonOf(Dreams.Seller.Id).Position) <= Tuning.TalkRange + 0.6f && (whose == DreamDef.Nobody || whose == DreamDef.Own && HerPillowOut || Dreams.Of(whose) != null && DreamerState(whose) == "open");

        /// <summary>Lies down. The body stays with the woman, and she sees to it that nobody comes near.</summary>
        public void FallAsleep(string whose, int depth)
        {
            if (!CanSleepOn(whose)) return;
            depth = whose == DreamDef.Nobody ? Math.Max(1, Math.Min(DeepestNow, depth)) : DepthOf(whose);
            DreamRuns++;
            Sleep(whose, depth, DreamRuns);
        }

        void Sleep(string whose, int depth, int number)
        {
            var d = new DreamRun { Of = whose, Depth = depth, Number = number, hpBefore = PlayerHp, qiBefore = QiMilli };
            Dream = d;
            DreamerDef who = Dreams.Of(whose);
            StableRandom r = DreamDice("who");
            d.Knot = who?.Knot ?? (whose == DreamDef.Own ? KnotKind.Giant : (KnotKind)r.Next(3));
            d.Family = (DreamFamily)r.Next(5);
            PlayerHp = MaxHp;
            QiMilli = MaxQi * 1000;
            d.Phase = DreamPhase.Start;
            foreach (DreamerDef x in Dreams.Dreamers) if (DreamerState(x.Trade) == "free") d.Offer.Add(x.Boon);
            while (d.Offer.Count > 4) d.Offer.RemoveAt(r.Next(d.Offer.Count));
            d.Room = 0;
            LawsFor();
            maps[Place.Dream] = DrawDream();
            ComeTo(Place.Dream);
            PlayerPos = DreamDoorway;
            PlayerFacing = new Vec2(0, 1);
            Emit(EventKind.DreamBegan, PlayerPos, depth, whose);
            if (d.Offer.Count == 0) OpenRoom(FirstKind(), d.Family);
        }

        /// <summary>For automatic runs and tests: asleep at once, wherever the player is on the plain.</summary>
        public void RehearseDream(string whose, int depth, int number = 1) { if (Dreaming) return; DreamRuns++; Sleep(whose, depth, number); }
        public void RehearseBoon(string id) { if (Dreaming && !Dream.Has(id)) Dream.Boons.Add(id); }
        public void RehearseRoom(DreamRoom kind) { if (Dreaming) { if (kind == DreamRoom.Knot) Dream.Room = DreamDef.Rooms; OpenRoom(kind, Dream.Family); } }
        public void RehearseClear() { if (Dreaming && Dream.Phase == DreamPhase.Play) RoomDone(); }

        StableRandom DreamDice(string matter) => new StableRandom(Seed, "dream", Dream.Of + "." + Dream.Depth + "." + Dream.Number, matter + "." + Dream.Room);

        void LawsFor()
        {
            DreamRun d = Dream;
            d.Laws.Clear();
            var all = new List<DreamLaw> { DreamLaw.Current, DreamLaw.Echo, DreamLaw.Hunger, DreamLaw.Still, DreamLaw.Beam, DreamLaw.Mirror };
            if (Dreams.Of(d.Of) is DreamerDef who) d.Laws.Add(who.Law);
            else
            {
                // In hers the law is never the same twice. In nobody's it is one for the whole night.
                StableRandom r = d.Of == DreamDef.Own ? DreamDice("law") : new StableRandom(Seed, "dream", d.Of + "." + d.Depth + "." + d.Number, "law");
                d.Laws.Add(d.Of == DreamDef.Own ? all[(d.Room + new StableRandom(Seed, "dream", "own", "law").Next(6)) % 6] : all[r.Next(6)]);
            }
            if (d.Depth < Dreams.DeepForSecond || d.Of == DreamDef.Own) return;
            all.Remove(d.Laws[0]);
            d.Laws.Add(all[new StableRandom(Seed, "dream", d.Of + "." + d.Depth + "." + d.Number, "second").Next(5)]);
        }

        // ---- the rooms ----

        WildMap DrawDream()
        {
            var m = new WildMap();
            m.Gates[Place.Plain] = DreamDoorway;
            StableRandom r = DreamDice("floor");
            int want = Dream.Kind == DreamRoom.Knot ? 2 : 2 + r.Next(5);
            for (int i = 0; m.Solid.Count < want && i < 200; i++)
            {
                var c = new Column { Position = new Vec2(1.6f + r.Cm(14.8f), 1.4f + r.Cm(5.8f)), Radius = 0.34f + r.Cm(0.26f) };
                bool clear = Vec2.Distance(c.Position, DreamMiddle) > 2.4f && Vec2.Distance(c.Position, DreamDoorway) > 1.8f;
                foreach (Vec2 p in new[] { LeftDoor, RightDoor, LastDoor }) clear &= Vec2.Distance(c.Position, p) > 1.6f;
                if (clear && !m.Solid.Exists(x => Vec2.Distance(x.Position, c.Position) < x.Radius + c.Radius + 1.5f)) m.Solid.Add(c);
            }
            return m;
        }

        DreamRoom FirstKind() => new[] { DreamRoom.Waves, DreamRoom.Waves, DreamRoom.Lamp }[DreamDice("first").Next(3)];

        void OpenRoom(DreamRoom kind, DreamFamily family)
        {
            DreamRun d = Dream;
            d.Room++;
            d.Kind = kind;
            d.Family = family;
            d.Phase = DreamPhase.Play;
            d.Offer.Clear(); d.Doors.Clear(); d.Shapes.Clear(); d.Orbs.Clear(); d.Falls.Clear(); d.Waves.Clear(); d.Works.Clear(); d.Trail.Clear();
            d.EchoAt = null; d.Push = Vec2.Zero;
            d.Failed = d.Rerolled = false;
            d.Clock = d.clockMicro = d.UntilMs = 0;
            d.PhaseMs = TimeMs;
            d.Caught = d.Missed = 0; d.Shard = -1; d.Left = 0;
            d.nextSpawnMs = 900; d.nextFallMs = 1200; d.nextHungerMs = Dreams.HungerMs;
            LawsFor();
            maps[Place.Dream] = DrawDream();
            Begin(PlayerAction.None);
            Sword = SwordLeg.None;
            Waves.Clear();
            ClearArts();
            PlayerPos = DreamDoorway;
            PlayerFacing = new Vec2(0, 1);
            int more = d.Room / 2 + (d.Depth + 1) / 2;
            switch (kind)
            {
                case DreamRoom.Waves: d.Left = 4 + more + d.Room / 3; break;
                case DreamRoom.Lamp: d.LampMost = d.LampHp = Dreams.LampHits; d.UntilMs = Dreams.LampMs; break;
                case DreamRoom.Shards: d.Left = 2; NextShard(); break;
                case DreamRoom.Falling: d.UntilMs = Dreams.FallingMs; d.Left = d.Depth / 2; break;
                case DreamRoom.Quiet: d.QuietSeen = true; d.Phase = DreamPhase.Gift; break;
                case DreamRoom.Knot: TieKnot(); break;
            }
            Emit(EventKind.DreamRoomOpened, PlayerPos, d.Room, kind.ToString().ToLowerInvariant());
        }

        void NextShard()
        {
            DreamRun d = Dream;
            d.Shard++;
            StableRandom r = DreamDice("shard." + d.Shard);
            for (int i = 0; ; i++)
            {
                var at = new Vec2(1.2f + r.Cm(15.6f), 1.1f + r.Cm(6.4f));
                if (i < 200 && (Vec2.Distance(at, PlayerPos) < 3.2f || Vec2.Distance(at, PlayerPos) > 7.5f) || Map(Place.Dream).Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.6f)) continue;
                d.ShardAt = at;
                break;
            }
            d.ShardGoneMs = d.Clock + Dreams.ShardMs;
        }

        void TickDream()
        {
            if (!Dreaming)
            {
                if (AtPlain && Dreams != null && Way != null && !Hunted && Vec2.Distance(PlayerPos, PillowsAt) <= 5 && Heard.Add("seen.pillows")) Emit(EventKind.PlaceFound, PillowsAt, 0, "pillows");
                return;
            }
            RunDream();
            if (Dream.fallen) WakeUp("fallen");
        }

        void RunDream()
        {
            DreamRun d = Dream;
            if (d.fallen) return;
            if (d.Phase != DreamPhase.Play) { d.Works.Clear(); return; }
            int pace = d.Under(DreamLaw.Still) && !PlayerMoving && Action == PlayerAction.None ? Dreams.StillPercent : 100;
            d.clockMicro += TickMs * 10L * pace;
            long before = d.Clock;
            d.Clock = d.clockMicro / 1000;
            float dt = (d.Clock - before) / 1000f;
            TickLaws(dt);
            TickWorks();
            TickOrbs(dt);
            TickFalls();
            TickRings(dt);
            foreach (Shape s in new List<Shape>(d.Shapes)) if (s.Alive) TickShape(s, dt);
            KeepApart();
            d.Shapes.RemoveAll(s => !s.Alive && TimeMs - s.GoneMs > 900);
            if (d.fallen) return;
            switch (d.Kind)
            {
                case DreamRoom.Waves:
                    if (d.Left > 0 && d.Clock >= d.nextSpawnMs && StillUp < 3 + (d.Depth + 1) / 2)
                    {
                        // They come a few at a time, and the next few do not wait for the last of these.
                        int come = Math.Min(d.Left, Math.Max(1, Math.Min(3, 3 + (d.Depth + 1) / 2 - StillUp)));
                        for (int i = 0; i < come; i++) { d.Left--; Rise(DreamDice("wave." + d.Left)); }
                        d.nextSpawnMs = d.Clock + Dreams.SpawnMs;
                    }
                    if (d.Left == 0 && StillUp == 0) RoomDone();
                    break;
                case DreamRoom.Lamp:
                    if (d.Clock >= d.UntilMs) { RoomDone(); break; }
                    if (d.Clock >= d.nextSpawnMs && d.UntilMs - d.Clock > 2500 && StillUp < 4 + d.Depth / 2) { d.Left++; Rise(DreamDice("lamp." + d.Left)); d.nextSpawnMs = d.Clock + Dreams.SpawnMs * 100 / (90 + 10 * d.Room); }
                    break;
                case DreamRoom.Shards:
                    if (d.Left > 0 && d.Clock >= d.nextSpawnMs) { d.Left--; Rise(DreamDice("shards." + d.Left)); d.nextSpawnMs = d.Clock + Dreams.SpawnMs; }
                    if (Vec2.Distance(PlayerPos, d.ShardAt) <= 0.8f) { d.Caught++; Emit(EventKind.ShardCaught, d.ShardAt, d.Caught); }
                    else if (d.Clock >= d.ShardGoneMs) { d.Missed++; Emit(EventKind.ShardFaded, d.ShardAt, d.Missed); }
                    else break;
                    if (d.Shard + 1 < Dreams.Shards) { NextShard(); break; }
                    d.Failed = d.Caught < Dreams.ShardsEnough;
                    if (d.Caught == Dreams.Shards) d.Sand += Dreams.RoomSand;
                    RoomDone();
                    break;
                case DreamRoom.Falling:
                    if (d.Clock >= d.UntilMs) { RoomDone(); break; }
                    if (d.Left > 0 && d.Clock >= d.nextSpawnMs) { d.Left--; Rise(DreamDice("fall." + d.Left), ShapeKind.Caller); d.nextSpawnMs = d.Clock + Dreams.SpawnMs * 2; }
                    if (d.Clock >= d.nextFallMs)
                    {
                        d.nextFallMs = d.Clock + Math.Max(180, Dreams.FallEveryMs * 100 / (92 + 8 * d.Room + 6 * d.Depth));
                        StableRandom r = DreamDice("star." + d.Clock);
                        // Every third one is meant for where the player is going.
                        bool meant = r.Next(3) == 0;
                        Vec2 at = meant ? PlayerPos + (PlayerMoving ? PlayerFacing * 0.8f : Vec2.Zero) : new Vec2(0.8f + r.Cm(16.4f), 0.7f + r.Cm(7.2f));
                        AddFall(at, Dreams.FallWide * (meant ? 1 : 0.8f + r.Next(50) / 100f), Dreams.FallWarnMs);
                    }
                    break;
                case DreamRoom.Knot: TickKnot(); break;
            }
        }

        void AddFall(Vec2 at, float wide, int warnMs)
        {
            Dream.Falls.Add(new DreamFall { At = at, Wide = wide, FromMs = Dream.Clock, LandsMs = Dream.Clock + warnMs });
            Emit(EventKind.StarWarned, at, (int)(wide * 100));
        }

        /// <summary>Whatever this room was, it is over.</summary>
        void RoomDone()
        {
            DreamRun d = Dream;
            foreach (Shape s in d.Shapes) if (s.Alive) { s.State = ShapeState.Gone; s.GoneMs = TimeMs; }
            d.Orbs.Clear(); d.Falls.Clear(); d.Waves.Clear(); d.Works.Clear();
            d.EchoAt = null; d.Push = Vec2.Zero;
            d.PhaseMs = TimeMs;
            bool knot = d.Kind == DreamRoom.Knot;
            int sand = knot ? Dreams.KnotSand + 2 * d.Depth : d.Failed ? 1 : Dreams.RoomSand + d.Depth;
            if (d.Has(DreamBoons.Greed)) sand += (sand * Dreams.Boon(DreamBoons.Greed).A + 99) / 100;
            d.Sand += sand;
            if (d.Has(DreamBoons.Rest)) PlayerHp = Math.Min(MaxHp, PlayerHp + MaxHp * Dreams.Boon(DreamBoons.Rest).A / 100);
            Emit(d.Failed ? EventKind.DreamRoomLost : EventKind.DreamRoomCleared, PlayerPos, sand, d.Kind.ToString().ToLowerInvariant());
            if (knot) { d.Phase = DreamPhase.End; if (d.Depth > DreamDeep) DreamDeep = d.Depth; return; }
            if (d.Failed) { OpenDoors(); return; }
            d.Phase = DreamPhase.Gift;
            MakeOffer("gift");
        }

        /// <summary>Two of the family the door promised, one of anything. What needs two families comes sooner or later to whoever holds both.</summary>
        void MakeOffer(string matter)
        {
            DreamRun d = Dream;
            d.Offer.Clear();
            StableRandom r = DreamDice(matter);
            int many = Heard.Contains("dream_up.fourth") ? 4 : 3;
            List<BoonDef> Ready(Predicate<BoonDef> which) => Dreams.Boons.FindAll(b => !d.Has(b.Id) && !d.Offer.Contains(b.Id) && (b.Needs == null || d.Has(b.Needs)) && which(b));
            List<BoonDef> pairs = Ready(b => b.Second != null && d.CountOf(b.Family) > 0 && d.CountOf(b.Second.Value) > 0);
            if (pairs.Count > 0 && r.Next(100) < 45) d.Offer.Add(pairs[r.Next(pairs.Count)].Id);
            while (d.Offer.Count < many)
            {
                List<BoonDef> from = d.Offer.Count < 2 ? Ready(b => b.Second == null && b.Family == d.Family) : null;
                if (from == null || from.Count == 0) from = Ready(b => b.Second == null);
                if (from.Count == 0) break;
                d.Offer.Add(from[r.Next(from.Count)].Id);
            }
        }

        public int NobodyTale(int count) => (new StableRandom(Seed, "dream", DreamDef.Nobody + "." + Dream.Number, "tale").Next(count) + Dream.Room * 3) % count;

        void OpenDoors()
        {
            DreamRun d = Dream;
            d.Phase = DreamPhase.Doors;
            d.PhaseMs = TimeMs;
            d.Offer.Clear();
            d.Doors.Clear();
            if (d.Room >= DreamDef.Rooms) { d.Doors.Add(new DreamDoor { At = LastDoor, Room = DreamRoom.Knot, Family = d.Family }); return; }
            StableRandom r = DreamDice("doors");
            var kinds = new List<DreamRoom> { DreamRoom.Waves, DreamRoom.Lamp, DreamRoom.Shards, DreamRoom.Falling };
            kinds.Remove(d.Kind);
            if (d.Kind == DreamRoom.Waves) kinds.Add(DreamRoom.Waves); // the plain fight may come twice, nothing else does
            if (!d.QuietSeen && d.Room >= 2) kinds.Add(DreamRoom.Quiet);
            var families = new List<DreamFamily> { DreamFamily.Lamp, DreamFamily.Shadow, DreamFamily.Water, DreamFamily.Wind, DreamFamily.Debt };
            foreach (Vec2 at in new[] { LeftDoor, RightDoor })
            {
                DreamRoom kind = kinds[r.Next(kinds.Count)]; kinds.Remove(kind);
                DreamFamily family = families[r.Next(families.Count)]; families.Remove(family);
                d.Doors.Add(new DreamDoor { At = at, Room = kind, Family = family });
            }
        }

        // ---- a hand in the dream ----

        /// <summary>What can be reached in a dream: "light", "rest", "door.0", "door.1", "wake", "end", or null.</summary>
        public string DreamThing
        {
            get
            {
                if (!Dreaming || !PlayerAlive || Dream.Phase == DreamPhase.Play) return null;
                DreamRun d = Dream;
                bool Near(Vec2 at) => Vec2.Distance(PlayerPos, at) <= 1.4f;
                if (d.Phase == DreamPhase.Doors)
                {
                    for (int i = 0; i < d.Doors.Count; i++) if (Near(d.Doors[i].At)) return "door." + i;
                    return Near(DreamDoorway) ? "wake" : null;
                }
                return !Near(DreamMiddle) ? null : d.Phase == DreamPhase.End ? "end" : d.Kind == DreamRoom.Quiet && d.Room > 0 ? "rest" : "light";
            }
        }

        public void TakeBoon(string id)
        {
            if (DreamThing != "light" || id != null && !Dream.Offer.Contains(id)) return;
            GiveBoon(id);
            if (Dream.Phase == DreamPhase.Start) OpenRoom(FirstKind(), Dream.Family); else OpenDoors();
        }

        void GiveBoon(string id)
        {
            if (id == null) return;
            int most = MaxHp;
            Dream.Boons.Add(id);
            PlayerHp = Math.Max(1, Math.Min(PlayerHp, MaxHp) - (id == DreamBoons.Edge ? Math.Max(0, most - MaxHp) / 2 : 0));
            Emit(EventKind.DreamGift, PlayerPos, Dream.Boons.Count, id);
        }

        public bool CanReroll => DreamThing == "light" && Dream.Phase == DreamPhase.Gift && Heard.Contains("dream_up.reroll") && !Dream.Rerolled;
        public void RerollOffer() { if (CanReroll) { MakeOffer("again"); Dream.Rerolled = true; } }

        /// <summary>heal, boon or sand: a quiet room gives one of them.</summary>
        public string RestInDream(string how)
        {
            if (DreamThing != "rest") return null;
            DreamRun d = Dream;
            string came = how;
            if (how == "heal") PlayerHp = Math.Min(MaxHp, PlayerHp + MaxHp * Dreams.QuietHeal / 100);
            else if (how == "boon")
            {
                PlayerHp = Math.Max(1, PlayerHp - MaxHp * Dreams.QuietCost / 100);
                MakeOffer("rest");
                if (d.Offer.Count > 0) { came = d.Offer[0]; GiveBoon(came); }
            }
            else { bool won = DreamDice("coin").Next(100) < 55; came = won ? "won" : "lost"; d.Sand = won ? d.Sand * 2 : d.Sand / 2; }
            OpenDoors();
            return came;
        }

        public void GoThrough(int door)
        {
            if (DreamThing != "door." + door) return;
            DreamDoor to = Dream.Doors[door];
            OpenRoom(to.Room, to.Family);
        }

        // ---- waking ----

        public void WakeEarly() { if (DreamThing == "wake") WakeUp("early"); }

        /// <summary>The body is where it was. One night has gone by, and what happened in there did not happen to it.</summary>
        void WakeUp(string how)
        {
            DreamRun d = Dream;
            int kept = how == "fallen" && !Heard.Contains("dream_up.guide") ? (d.Sand + 1) / 2 : d.Sand;
            Dream = null;
            Begin(PlayerAction.None);
            Sword = SwordLeg.None;
            ComeTo(Place.Plain);
            maps.Remove(Place.Dream);
            PlayerPos = Resolve(PillowsAt + new Vec2(-0.9f, -0.35f), Tuning.PlayerRadius);
            PlayerHp = Math.Max(1, Math.Min(MaxHp, d.hpBefore));
            QiMilli = Math.Min(MaxQi * 1000, d.qiBefore);
            DashReadyMs = SkillReadyMs = TimeMs;
            HurtUntilMs = TimeMs;
            PassDays(1);
            DreamSand += kept;
            Heard.Add("dream_woke");
            Emit(EventKind.DreamWoke, PlayerPos, kept, how);
        }

        void DreamDown() { Dream.fallen = true; }

        /// <summary>One more stands there for whoever would rather owe a year.</summary>
        bool OwesAYear()
        {
            if (!Dreaming || Dream.YearSpent || !Dream.Has(DreamBoons.Year) || Years <= Dreams.YearCost) return false;
            Dream.YearSpent = true;
            Years -= Dreams.YearCost;
            PlayerHp = Math.Max(1, MaxHp * Dreams.Boon(DreamBoons.Year).A / 100);
            Dream.graceMs = TimeMs + 1500;
            Emit(EventKind.LastStood, PlayerPos);
            return true;
        }

        /// <summary>True when what the player does here is remembered: a dreamer of their own, not settled before.</summary>
        public bool KnotAsks => Dreaming && Dream.Phase == DreamPhase.End && (Dream.Of == DreamDef.Own || Dreams.Of(Dream.Of) != null && DreamerState(Dream.Of) == "open");
        /// <summary>Loosens the knot, or takes what it was tied around. The second leaves a hole.</summary>
        public void SettleDreamer(bool take)
        {
            if (DreamThing != "end" || Dream.Of == DreamDef.Own || !KnotAsks) return;
            DreamerDef who = Dreams.Of(Dream.Of);
            Heard.Add((take ? "dream.took." : "dream.free.") + who.Trade);
            if (take) { if (Goods != null) Gain(who.Item, "found", null); }
            else Dream.Sand += Dreams.KnotSand;
            WakeUp("whole");
        }
        public void LeaveKnot() { if (DreamThing == "end" && !KnotAsks) WakeUp("whole"); }
        public void SettleHer(DreamEnd how)
        {
            if (DreamThing != "end" || Dream.Of != DreamDef.Own || how == DreamEnd.None || how == DreamEnd.Told && !KnowsTheDoor || how == DreamEnd.Taken && Years <= Dreams.SeatYears) return;
            Heard.Add("dream_end." + how.ToString().ToLowerInvariant());
            if (how == DreamEnd.Told && Goods != null) Gain(Dreams.OwnItem, "given", Dreams.Seller.Id);
            if (how == DreamEnd.Taken) { Years -= Dreams.SeatYears; foreach (string up in new[] { "guide", "reroll", "fourth" }) Heard.Add("dream_up." + up); }
            WakeUp("whole");
        }

        // ---- what sand buys ----

        public int UpgradeCost(string up) => up == "guide" ? Dreams.GuideSand : up == "reroll" ? Dreams.RerollSand : Dreams.FourthSand;
        public bool HasUpgrade(string up) => Heard.Contains("dream_up." + up);
        bool AtPillows => Free && AtPlain && Dreams != null && Vec2.Distance(PlayerPos, PillowsAt) <= Tuning.TalkRange + 0.8f;
        public bool CanUpgrade(string up) => AtPillows && !HasUpgrade(up) && DreamSand >= UpgradeCost(up);
        public void BuyUpgrade(string up) { if (CanUpgrade(up)) { DreamSand -= UpgradeCost(up); Heard.Add("dream_up." + up); } }
        public bool WareSold(int i) => Heard.Contains("dream_ware." + i);
        public bool CanBuyWare(int i) => AtPillows && Goods != null && !WareSold(i) && DreamSand >= Dreams.Wares[i].sand;
        public void BuyWare(int i) { if (CanBuyWare(i)) { DreamSand -= Dreams.Wares[i].sand; Heard.Add("dream_ware." + i); Gain(Dreams.Wares[i].item, "bought", Dreams.Seller.Id); } }
        public bool CanBurnSand => AtPillows && Realm < Realm.Soul && Progress < FullProgress && DreamSand >= Dreams.PracticeSand;
        public void BurnSand() { if (CanBurnSand) { DreamSand -= Dreams.PracticeSand; Progress = Math.Min(FullProgress, Progress + Dreams.Practice * 1000); } }
    }
}
