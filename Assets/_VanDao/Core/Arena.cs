using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>What is different on the stage this time. Narrow: less room from the start. Posts: things to run into. Touch: whoever lands enough blows first. Wind: a gust now and then, for both.</summary>
    public enum ArenaRule { Plain, Narrow, Posts, Touch, Wind }
    public enum ArenaPhase { Rest, Watch, Fight, Over }

    /// <summary>A regular of the stage. What they are called there is handed down, so somebody answers to it in a hundred years as well.</summary>
    public sealed class ArenaHand
    {
        public string Id;
        public Element Element;
        public FoeDef Foe;
        /// <summary>How often in a hundred they get out of the way of a blow from somebody else.</summary>
        public int Slip;
    }

    public sealed class ArenaDef
    {
        public const string Boy = "boy", Second = "second";
        public int EveryDays, OpenDays, WaitCoins, RestPercent, WatchPercent, RoundPercent, ReadPercent, AchePercent, Outs, OutMs, Touches, TouchMs, HoldMs, ShrinkMs, GustEveryMs, GustWarnMs, GustMs, OpenMs, OpenPercent, Trials, HousePercent, OldYears;
        public float Radius, NarrowRadius, LeastRadius, GustSpeed;
        public readonly List<int> Stakes = new List<int>(), Purses = new List<int>();
        /// <summary>What anybody still standing has got in them against the player, by round.</summary>
        public readonly List<int> Tough = new List<int>(), Hard = new List<int>();
        public readonly List<ArenaHand> Hands = new List<ArenaHand>();
        /// <summary>For whoever is left standing: one of what is still there.</summary>
        public readonly List<string> Prizes = new List<string>();
        public string BoyItem, ToldItem, KeptItem;
        public IEnumerable<string> Items { get { foreach (string s in Prizes) yield return s; yield return BoyItem; yield return ToldItem; yield return KeptItem; } }
        public ArenaHand Hand(string id) => Hands.Find(h => h.Id == id);

        public static ArenaDef Parse(JsonObject o)
        {
            var d = new ArenaDef();
            JsonObject t = o.Object("numbers");
            int N(string key, int min, int max) => t.Int(key, min, max);
            int Ticks(string key) { int ms = t.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(t.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.EveryDays = N("everyDays", 2, 360); d.OpenDays = N("openDays", 1, d.EveryDays); d.WaitCoins = N("waitCoins", 0, 100);
            d.RestPercent = N("restPercent", 0, 100); d.WatchPercent = N("watchPercent", 0, 100); d.RoundPercent = N("roundPercent", 0, 100); d.ReadPercent = N("readPercent", 0, 100); d.AchePercent = N("achePercent", 10, 100);
            d.Outs = N("outs", 1, 5); d.OutMs = Ticks("outMs"); d.Touches = N("touches", 1, 20); d.TouchMs = Ticks("touchMs");
            d.HoldMs = Ticks("holdMs"); d.ShrinkMs = Ticks("shrinkMs"); d.GustEveryMs = Ticks("gustEveryMs"); d.GustWarnMs = Ticks("gustWarnMs"); d.GustMs = Ticks("gustMs"); d.OpenMs = Ticks("openMs"); d.OpenPercent = N("openPercent", 10, 100);
            if (d.GustWarnMs + d.GustMs >= d.GustEveryMs) throw new DataException(t.Where + ".gustEveryMs: it would never stop blowing");
            d.Trials = N("trials", 1, 50); d.HousePercent = N("housePercent", 0, 50); d.OldYears = N("oldYears", 1, 1000);
            d.Radius = t.Float("radius", 2, 4.4f); d.NarrowRadius = t.Float("narrowRadius", 2, d.Radius); d.LeastRadius = t.Float("leastRadius", 1.5f, d.NarrowRadius); d.GustSpeed = t.Float("gustSpeed", 0.5f, 10);
            void Row(string key, List<int> into) { foreach (object x in t.List(key)) into.Add(x is double v && v == Math.Floor(v) && v > 0 && v <= 1000 ? (int)v : throw new DataException(t.Where + "." + key + ": must hold whole numbers")); }
            Row("stakes", d.Stakes); Row("purses", d.Purses); Row("toughPercent", d.Tough); Row("hardPercent", d.Hard);
            if (d.Purses.Count != 3 || d.Tough.Count != 3 || d.Hard.Count != 3 || d.Stakes.Count == 0 || d.Stakes.Count > 3) throw new DataException(t.Where + ": three purses, three rounds, one to three stakes");
            d.BoyItem = t.String("boyItem"); d.ToldItem = t.String("toldItem"); d.KeptItem = t.String("keptItem");
            t.Done();
            foreach (object raw in o.List("hands"))
            {
                var p = new JsonObject(raw, o.Where + ".hands[" + d.Hands.Count + "]");
                string e = p.String("element");
                var h = new ArenaHand { Id = p.String("id"), Element = Enum.TryParse(e, out Element v) && v.ToString() == e ? v : throw new DataException(p.Where + ".element: unknown value " + e), Slip = p.Int("slip", 0, 90), Foe = FoeDef.Read(p.Object("foe")) };
                if (h.Foe.Id != "hand." + h.Id) throw new DataException(p.Where + ".foe.id: is not this person");
                if (d.Hand(h.Id) != null) throw new DataException(p.Where + ".id: twice " + h.Id);
                p.Done();
                d.Hands.Add(h);
            }
            if (d.Hand(Boy) == null || d.Hand(Second) == null || d.Hands.Count < 9) throw new DataException(o.Where + ".hands: not enough to fill the list without the two who may stay away");
            foreach (object raw in o.List("prizes")) d.Prizes.Add(raw as string ?? throw new DataException(o.Where + ".prizes: must hold names"));
            o.Done();
            return d;
        }

        /// <summary>It holds for a while and then draws in, so that nobody can run for ever.</summary>
        public float RadiusAt(ArenaRule rule, long ms)
        {
            float full = rule == ArenaRule.Narrow ? NarrowRadius : Radius;
            return ms <= HoldMs ? full : Math.Max(LeastRadius, full - (full - LeastRadius) * Math.Min(1, (ms - HoldMs) / (float)ShrinkMs));
        }
        /// <summary>Where the next gust comes from, as a direction, and how it stands: -1 none in sight, 0 to 1 while the flags turn, 2 while it blows.</summary>
        public Vec2 GustWay(int gusts, long ms) { double a = ((gusts & 0xffff) + ms / GustEveryMs * 137) % 360 * Math.PI / 180; return new Vec2((float)Math.Cos(a), (float)Math.Sin(a) * 0.8f); }
        public float GustState(ArenaRule rule, long ms)
        {
            if (rule != ArenaRule.Wind) return -1;
            long at = ms % GustEveryMs, blow = GustEveryMs - GustMs, warn = blow - GustWarnMs;
            return at >= blow ? 2 : at >= warn ? (at - warn) / (float)GustWarnMs : -1;
        }
        public Vec2 WindAt(ArenaRule rule, long ms, int gusts) => GustState(rule, ms) == 2 ? GustWay(gusts, ms) * GustSpeed : Vec2.Zero;
    }

    /// <summary>Somebody on the list of one meeting.</summary>
    public sealed class ArenaEntrant
    {
        /// <summary>"player", "hand.fox" for a regular, or the id of somebody from outside.</summary>
        public string Id;
        public ArenaHand Hand;
        public Element Element;
        public FoeDef Foe;
        public int Slip = 40;
        /// <summary>What is left of them when they step up, in hundredths.</summary>
        public int Fit = 100;
        /// <summary>Hides that something hurts. Only talking to them shows it.</summary>
        public bool Aches, Spoken;
        /// <summary>The player has seen them fight today.</summary>
        public bool Read;
        public int Wins;
        public bool Out;
        public bool IsPlayer => Id == World.PlayerId;
        public bool Is(string hand) => Hand != null && Hand.Id == hand;
    }

    public sealed class ArenaMatch
    {
        public ArenaEntrant A, B, Winner;
        public string How;
        /// <summary>What comes back for a hundred, by whom the money is on.</summary>
        public int PayA, PayB;
        public int Stake;
        public ArenaEntrant StakeOn;
        internal int throwNo;
        public bool Mine => A.IsPlayer || B.IsPlayer;
        public ArenaEntrant Loser => Winner == null ? null : Winner == A ? B : A;
        public ArenaEntrant Foe => A.IsPlayer ? B : A;
    }

    /// <summary>One meeting: eight people, three rounds. Never saved, whoever has stepped in stays until it is over or walks out.</summary>
    public sealed class ArenaDay
    {
        public int Cycle, Round;
        public ArenaRule Rule;
        public ArenaPhase Phase;
        public readonly List<ArenaEntrant> List = new List<ArenaEntrant>();
        /// <summary>By round: four, two, one.</summary>
        public readonly List<ArenaMatch>[] Rounds = { new List<ArenaMatch>(), new List<ArenaMatch>(), new List<ArenaMatch>() };
        public ArenaMatch Now => Phase == ArenaPhase.Over ? null : Rounds[Round].Find(m => m.Winner == null);
        public ArenaEntrant Me => List[0];
        public ArenaEntrant Champion => Rounds[2].Count == 1 ? Rounds[2][0].Winner : null;
        public StageBout Show;
        public long BeganMs;
        /// <summary>In the player's own bout.</summary>
        public int MyOuts, FoeOuts, MyTouches, FoeTouches;
        public int Won, Lost;
        /// <summary>The player has given their word to lose the bout that is next.</summary>
        public bool Promised;
        public bool PrizeTaken;
        internal int gusts, outMs, myHp, foeHp;
        internal long myTouchMs, foeTouchMs;
        public ArenaEntrant Of(string id) => List.Find(e => e.Id == id);
    }

    /// <summary>The stage on the plain, where people who cultivate measure themselves every so many days.</summary>
    public sealed partial class World
    {
        public const string ArenaSpot = "arena";
        public static readonly Vec2 RingAt = new Vec2(9, 4.4f), ArenaDoor = new Vec2(1.1f, 0.9f), DrumAt = new Vec2(2.6f, 7.2f), RollAt = new Vec2(1.5f, 4.3f), BenchAt = new Vec2(16.3f, 6.6f), HealerAt = new Vec2(16.9f, 7.4f);
        /// <summary>Where those who wait stand.</summary>
        public static readonly Vec2[] ArenaPlaces = { new Vec2(14.7f, 0.9f), new Vec2(15.9f, 1.5f), new Vec2(17.1f, 2.1f), new Vec2(15.5f, 2.9f), new Vec2(16.7f, 3.6f), new Vec2(15.3f, 4.5f), new Vec2(16.7f, 5.1f) };
        static readonly Vec2[] PostsAt = { new Vec2(-1.75f, 1.25f), new Vec2(1.75f, 1.25f), new Vec2(-1.75f, -1.25f), new Vec2(1.75f, -1.25f) };
        public const float PostRadius = 0.32f;

        public ArenaDef Arena => Wilds?.Arena;
        public ArenaDay Contest { get; private set; }
        public bool AtArena => Place == Place.Arena;
        /// <summary>Somewhere of its own that is over once it is left: no saving, no beast at one's side, no weather.</summary>
        public bool SetApart => AtMarket || AtArena;
        /// <summary>Who the player faces on the stage right now, or null.</summary>
        public ArenaEntrant ArenaFoe { get; private set; }
        void ResetArena() { Contest = null; ArenaFoe = null; openUntilMs = 0; }

        // ---- what is remembered: marks among what was heard, so that no save has to change ----

        int Tally(string mark) { foreach (string s in Heard) if (s.StartsWith(mark, StringComparison.Ordinal) && int.TryParse(s.Substring(mark.Length), out int n)) return n; return 0; }
        void SetTally(string mark, int n) { Heard.RemoveWhere(s => s.StartsWith(mark, StringComparison.Ordinal)); Heard.Add(mark + n); }
        public int ArenaVisits => Tally("arena.visits.");
        public int ArenaTitles => Tally("arena.titles.");
        /// <summary>How far the player got the last time: 0 for the first round, 3 for all of it, -1 for never having been there.</summary>
        public int ArenaLast => Tally("arena.last.") - 1;
        /// <summary>How the matter between the two ended: told, kept, named, late, or null.</summary>
        public string DrumEnd { get { foreach (string s in Heard) if (s.StartsWith("arena.end.", StringComparison.Ordinal)) return s.Substring(10); return Arena != null && Day >= Arena.OldYears * YearDays ? "late" : null; } }
        /// <summary>What became of the boy: gave, broke, fair, lost, or null.</summary>
        public string BoyWay { get { foreach (string s in new[] { "gave", "broke", "fair", "lost" }) if (Heard.Contains("arena.boy." + s)) return s; return null; } }
        /// <summary>Who won, by meeting, the latest first.</summary>
        public List<(int cycle, string who)> ArenaRoll
        {
            get
            {
                var all = new List<(int, string)>();
                foreach (string s in Heard) if (s.StartsWith("arena.champ.", StringComparison.Ordinal)) { string rest = s.Substring(12); int dot = rest.IndexOf('.'); if (dot > 0 && int.TryParse(rest.Substring(0, dot), out int c)) all.Add((c, rest.Substring(dot + 1))); }
                all.Sort((a, b) => b.Item1.CompareTo(a.Item1));
                return all;
            }
        }

        // ---- where and when ----

        public int ArenaCycle => Day / Arena.EveryDays;
        public bool ArenaDone => ArenaVisits > 0 && Tally("arena.cycle.") == ArenaCycle;
        public bool ArenaOpen => Arena != null && Day % Arena.EveryDays < Arena.OpenDays && !ArenaDone;
        /// <summary>0 while it is on.</summary>
        public int DaysToArena => ArenaOpen ? 0 : Arena.EveryDays - Day % Arena.EveryDays;
        public ArenaRule RuleOf(int cycle) => ArenaVisits == 0 ? ArenaRule.Plain : (ArenaRule)new StableRandom(Seed, "arena", "rule." + cycle).Next(5);

        PlainMap arenaMap;
        Vec2 arenaAt;
        /// <summary>The steps up to it, on the plain. Drawn last and from dice of its own, so nothing in an older world moves.</summary>
        public Vec2 ArenaAt
        {
            get
            {
                PlainMap m = MapOf(StateOf(Place.Plain));
                if (ReferenceEquals(arenaMap, m)) return arenaAt;
                LandDef def = StateOf(Place.Plain).Def;
                var floor = new Vec2(def.Width, def.Height);
                var r = new StableRandom(Seed, "arena", "spot");
                List<(Vec2 at, float far)> busy = TakenGround(Place.Plain);
                foreach (string lie in LieNames(Place.Plain)) busy.Add((LieSpot(Place.Plain, lie), 5));
                for (int i = 0; i < CampsInLand; i++) busy.Add((CampSpotIn(Place.Plain, i), 4.5f));
                if (Stele != null) { var (man, stone) = SteleSpots(Place.Plain); busy.Add((man, 5)); busy.Add((stone, 5)); }
                List<List<Vec2>> carts = CartsIn(Place.Plain);
                for (int n = 0; ; n++)
                {
                    float slack = (float)Math.Pow(0.994, Math.Max(0, n - 300)); // whatever is asked for, it ends
                    var at = new Vec2(4 + r.Cm(floor.X - 8), 4 + r.Cm(floor.Y - 8));
                    if (busy.Exists(b => Vec2.Distance(b.at, at) < b.far * slack) || !IsRoomAt(m, floor, at, 1.6f * slack) || m.FromRoad(at) < 2 * slack || m.FromRoad(at) > 7 / slack) continue;
                    if (carts.Exists(way => { for (int k = 1; k < way.Count; k++) if (Geometry.DistancePointSegment(at, way[k - 1], way[k]) < 3.4f * slack) return true; return false; })) continue;
                    if (!m.Ground.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                    arenaMap = m;
                    return arenaAt = at;
                }
            }
        }

        void ReachForArena(Action<string, Vec2> reach) { if (Arena != null && AtPlain) reach(ArenaSpot, ArenaAt); }
        void SeeArena()
        {
            if (Arena == null || !AtPlain || Hunted || Heard.Contains("seen." + ArenaSpot) || Vec2.Distance(ArenaAt, PlayerPos) > 6) return;
            Heard.Add("seen." + ArenaSpot);
            Emit(EventKind.PlaceFound, ArenaAt, 0, ArenaSpot);
        }

        public bool CanWaitForArena => Free && AtPlain && Arena != null && !ArenaOpen && Coins >= Arena.WaitCoins;
        public void WaitForArena() { if (!CanWaitForArena) return; Coins -= Arena.WaitCoins; PassDays(DaysToArena); }
        /// <summary>It takes some qi of one's own.</summary>
        public bool CanStandInRing => Way != null && Adepts != null;
        public bool CanEnterArena => Free && AtPlain && ArenaOpen && Way != null && Adepts != null && Vec2.Distance(PlayerPos, ArenaAt) <= 3;
        public void EnterArena() { if (CanEnterArena) StepIn(); }
        /// <summary>For tests and automatic runs, on whatever day it is.</summary>
        public void RehearseArena(ArenaRule? rule = null) { if (AtPlain && Arena != null) StepIn(rule); }
        public void RehearseEntrant(string hand, int at) { ArenaDay c = Contest; int now = c.List.FindIndex(e => e.Is(hand)); ArenaEntrant moved = now < 0 ? EntrantOf(Arena.Hand(hand)) : c.List[now]; if (now < 0) c.List[at] = moved; else { c.List[now] = c.List[at]; c.List[at] = moved; } c.Rounds[0].Clear(); Pair(c, c.List); }
        public void RehearseArenaEnd() { if (ArenaFoe != null) EndSpar("won"); }
        public void RehearseArenaBlow(int hp) { if (ArenaFoe != null) ShadeHp = hp; }

        // ---- the list ----

        Realm StageRealm => Realm > Realm.Soul ? Realm.Soul : Realm;
        ArenaEntrant EntrantOf(ArenaHand h) => new ArenaEntrant { Id = "hand." + h.Id, Hand = h, Element = h.Element, Foe = h.Foe, Slip = h.Slip };
        ArenaEntrant EntrantOf(string id, FoeDef foe) => new ArenaEntrant { Id = id, Element = ElementOfPerson(id), Foe = foe, Slip = 45 };

        /// <summary>The player first, whoever has reason to stand across from them next to them, and the one who is always second as far away as the list allows.</summary>
        void StepIn(ArenaRule? rule = null)
        {
            var c = new ArenaDay { Cycle = ArenaCycle, Rule = rule ?? RuleOf(ArenaCycle) };
            var r = new StableRandom(Seed, "arena", "list." + c.Cycle);
            c.gusts = r.Next(360);
            string end = DrumEnd;
            var pool = new List<ArenaEntrant>();
            // At most three come from outside: people met on the road, and those who sit at the veins.
            var outside = new List<ArenaEntrant>();
            foreach (Fellow f in Fellows) if (!f.Gone && !IsHurt(f) && !IsPreparing(f) && FellowStage(f, Day) / 100 >= (int)StageRealm) outside.Add(EntrantOf(f.Def.Person.Id, f.Def.Foe));
            if (Veins != null) foreach (RivalDef x in Veins.Rivals) if (!IsHeir(x.Person.Id) && RealmOfPerson(x.Person.Id) >= StageRealm && HasSeenPerson(x)) outside.Add(EntrantOf(x.Person.Id, x.Foe));
            for (int i = 0; i < 3 && outside.Count > 0; i++) { ArenaEntrant e = outside[r.Next(outside.Count)]; outside.Remove(e); pool.Add(e); }
            bool boyComes = BoyWay == null ? ArenaVisits > 0 && end != "late" : !Heard.Contains("arena.boy.done"), secondComes = end != "named" && end != "late";
            var hands = new List<ArenaHand>(Arena.Hands.FindAll(h => h.Id != ArenaDef.Boy && h.Id != ArenaDef.Second));
            int need = 7 - pool.Count - (boyComes ? 1 : 0) - (secondComes ? 1 : 0);
            for (; need > 0; need--) { ArenaHand h = hands[r.Next(hands.Count)]; hands.Remove(h); pool.Insert(r.Next(pool.Count + 1), EntrantOf(h)); }
            c.List.Add(new ArenaEntrant { Id = PlayerId, Foe = Way.Shade });
            if (boyComes) c.List.Add(EntrantOf(Arena.Hand(ArenaDef.Boy)));
            c.List.AddRange(pool);
            if (secondComes) c.List.Insert(4 + r.Next(Math.Max(1, c.List.Count - 3)), EntrantOf(Arena.Hand(ArenaDef.Second)));
            // One of them hides something. Never the two whose bouts are about something else.
            List<ArenaEntrant> may = c.List.FindAll(e => !e.IsPlayer && !e.Is(ArenaDef.Boy) && !e.Is(ArenaDef.Second));
            ArenaEntrant sore = may[r.Next(may.Count)];
            sore.Aches = true;
            sore.Fit = Arena.AchePercent;
            Contest = c;
            Pair(c, c.List);
            maps[Place.Arena] = DrawArena();
            ComeTo(Place.Arena);
            PlayerPos = ArenaDoor;
            PlayerFacing = new Vec2(0, 1);
            Heard.Add("been.Arena");
            PlayerHp = MaxHp; // somebody looks after everybody at the door
            Emit(EventKind.ArenaEntered, PlayerPos, 0, c.Rule.ToString().ToLowerInvariant());
        }
        bool HasSeenPerson(RivalDef r) => HasWalked(r.Land);

        WildMap DrawArena()
        {
            var m = new WildMap();
            m.Gates[Place.Plain] = ArenaDoor;
            m.Points["drum"] = DrumAt + new Vec2(0, -0.95f);
            m.Points["roll"] = RollAt + new Vec2(0.2f, -0.75f);
            m.Points["bench"] = BenchAt + new Vec2(-0.3f, -0.55f);
            void Block(Vec2 at, float radius) => m.Solid.Add(new Column { Position = at, Radius = radius });
            Block(DrumAt, 0.6f); Block(RollAt, 0.35f); Block(BenchAt, 0.35f); Block(BenchAt + new Vec2(0.7f, 0), 0.35f);
            if (Contest.Rule == ArenaRule.Posts) foreach (Vec2 p in PostsAt) Block(RingAt + p, PostRadius);
            return m;
        }
        public List<Column> ArenaPosts => Contest != null && Contest.Rule == ArenaRule.Posts ? Map(Place.Arena).Solid.FindAll(c => Vec2.Distance(c.Position, RingAt) < 3) : new List<Column>();

        void Pair(ArenaDay c, List<ArenaEntrant> left)
        {
            List<ArenaMatch> into = c.Rounds[c.Round];
            for (int i = 0; i + 1 < left.Count; i += 2) into.Add(new ArenaMatch { A = left[i], B = left[i + 1] });
            ArenaMatch mine = into.Find(m => m.Mine);
            if (mine != null) { into.Remove(mine); into.Add(mine); } // one's own comes last, so there is always somebody to watch first
            foreach (ArenaMatch m in into) if (!m.Mine) Settle(m);
        }

        // ---- those of the others ----

        bool Yielding(ArenaMatch m, out ArenaEntrant who)
        {
            who = m.A.Is(ArenaDef.Second) ? m.A : m.B.Is(ArenaDef.Second) ? m.B : null;
            return who != null && DrumEnd != "told";
        }

        /// <summary>The same two on the same day always make the same bout. "told" is what the crowd goes by, which knows nothing of a sore shoulder.</summary>
        StageBout BoutOf(ArenaMatch m, int throwNo, bool crowd = false)
        {
            FoeDef Own(ArenaEntrant e) { FoeDef f = GrownFoe(e.Foe); if (e.Is(ArenaDef.Second)) f.Hp = f.Hp * 5 / 4; return f; }
            int fitA = m.A.Fit, fitB = m.B.Fit;
            if (crowd) { if (m.A.Aches) m.A.Fit = fitA * 100 / Arena.AchePercent; if (m.B.Aches) m.B.Fit = fitB * 100 / Arena.AchePercent; }
            bool yields = Yielding(m, out ArenaEntrant second) && Contest.Round == 2;
            var b = new StageBout(Arena, Adepts, m.A, m.B, Own(m.A), Own(m.B), StageRealm, Contest.Rule, ArenaPostsFor(Contest.Rule), new StableRandom(Seed, "arena", "bout." + Contest.Cycle + "." + m.A.Id + "." + m.B.Id + "." + throwNo), Contest.gusts, yields ? second : null);
            m.A.Fit = fitA; m.B.Fit = fitB;
            return b;
        }
        static List<Column> ArenaPostsFor(ArenaRule rule) { var all = new List<Column>(); if (rule == ArenaRule.Posts) foreach (Vec2 p in PostsAt) all.Add(new Column { Position = RingAt + p, Radius = PostRadius }); return all; }

        /// <summary>What the crowd would pay on either, and which throw of the dice counts.</summary>
        const int MostPay = 420;
        void Settle(ArenaMatch m)
        {
            int a = 0;
            for (int i = 0; i < Arena.Trials; i++) { StageBout b = BoutOf(m, 1000 + i, true); b.RunOut(); if (b.Winner == b.A) a++; }
            int Pay(int wins) => Math.Max(105, Math.Min(MostPay, (100 - Arena.HousePercent) * (Arena.Trials * 6 / 5) / (wins + Arena.Trials / 10))); // nobody down there is quite sure, so nobody gets rich on an outsider
            m.PayA = Pay(a); m.PayB = Pay(Arena.Trials - a);
            m.throwNo = 0;
            if (!Yielding(m, out ArenaEntrant second)) return;
            // He gets to the last round every time. Nobody has ever asked how.
            bool should = Contest.Round < 2;
            m.PayA = should == (second == m.A) ? 105 : MostPay; m.PayB = should == (second == m.B) ? 105 : MostPay; // everybody knows how far he gets
            for (int i = 0; i < 60; i++) { StageBout b = BoutOf(m, i); b.RunOut(); if ((b.Winner.Who == second) == should) { m.throwNo = i; return; } }
            m.throwNo = -1;
        }

        public bool CanStake(int coins) => Contest?.Phase == ArenaPhase.Rest && Contest.Now != null && !Contest.Now.Mine && Contest.Now.Stake == 0 && Coins >= coins;
        public void Stake(ArenaEntrant on, int coins)
        {
            if (!CanStake(coins) || on != Contest.Now.A && on != Contest.Now.B) return;
            Coins -= coins;
            Contest.Now.Stake = coins;
            Contest.Now.StakeOn = on;
        }
        public bool CanWatchBout => Contest?.Phase == ArenaPhase.Rest && Contest.Now != null && !Contest.Now.Mine;
        /// <summary>One sees how they do it, and that is worth something later.</summary>
        public void WatchBout()
        {
            if (!CanWatchBout) return;
            ArenaMatch m = Contest.Now;
            Contest.Show = BoutOf(m, Math.Max(0, m.throwNo));
            Contest.Show.Tell = (kind, at, amount, tag) => Emit(kind, at, amount, tag);
            Contest.Phase = ArenaPhase.Watch;
            Contest.BeganMs = TimeMs;
            m.A.Read = m.B.Read = true;
            Emit(EventKind.ArenaDrum, DrumAt, 1);
        }
        /// <summary>Eyes shut on the bench while others fight. Good for the body, and one learns nothing.</summary>
        public void RestThrough()
        {
            if (!CanWatchBout) return;
            StageBout b = BoutOf(Contest.Now, Math.Max(0, Contest.Now.throwNo));
            b.RunOut();
            Mend(Arena.RestPercent);
            BoutDone(b);
        }
        void Mend(int percent) { if (!Contest.Me.Out) PlayerHp = Math.Min(MaxHp, PlayerHp + MaxHp * percent / 100); }
        /// <summary>Not to the end.</summary>
        public void LookAway() { if (Contest?.Phase != ArenaPhase.Watch) return; StageBout b = Contest.Show; b.RunOut(); Mend(Arena.WatchPercent); BoutDone(b); }

        void BoutDone(StageBout b)
        {
            ArenaDay c = Contest;
            ArenaMatch m = c.Now;
            ArenaEntrant won = b.Winner.Who;
            if (m.throwNo < 0 && Yielding(m, out ArenaEntrant second)) won = (c.Round < 2) == (second == m.A) ? m.A : m.B;
            c.Show = null;
            c.Phase = ArenaPhase.Rest;
            if (c.Round == 2 && m.Winner == null && Yielding(m, out ArenaEntrant one)) { Heard.Add("arena.beat"); if (one.Read) Heard.Add("arena.open"); }
            if (m.Stake > 0)
            {
                if (m.StakeOn == won) { int back = m.Stake * (won == m.A ? m.PayA : m.PayB) / 100; Coins += back; c.Won += back - m.Stake; Emit(EventKind.ArenaPaid, PlayerPos, back, "won"); }
                else { c.Lost += m.Stake; Emit(EventKind.ArenaPaid, PlayerPos, m.Stake, "lost"); }
            }
            // Whoever wins carries home what it cost.
            float left = won == b.A.Who ? b.A.Left : b.B.Left;
            won.Fit = Math.Max(30, Math.Min(won.Fit, 55 + (int)(45 * left)));
            Decide(m, won, b.How);
        }

        void Decide(ArenaMatch m, ArenaEntrant won, string how)
        {
            ArenaDay c = Contest;
            m.Winner = won;
            m.How = how;
            won.Wins++;
            m.Loser.Out = true;
            if (c.Rounds[c.Round].Exists(x => x.Winner == null)) return;
            if (c.Round == 2) { CloseArena(); return; }
            // In the order of the list, so that everybody can see from the start who may meet whom.
            var left = c.List.FindAll(e => !e.Out);
            c.Round++;
            Pair(c, left);
            Mend(Arena.RoundPercent);
            Emit(EventKind.ArenaDrum, DrumAt, 3);
        }

        void CloseArena()
        {
            ArenaDay c = Contest;
            c.Phase = ArenaPhase.Over;
            Heard.RemoveWhere(s => s.StartsWith("arena.champ." + c.Cycle + ".", StringComparison.Ordinal));
            Heard.Add("arena.champ." + c.Cycle + "." + c.Champion.Id);
            List<(int cycle, string who)> all = ArenaRoll;
            for (int i = 5; i < all.Count; i++) Heard.Remove("arena.champ." + all[i].cycle + "." + all[i].who);
            Coins += PurseOf(c.Me.Wins);
            SetTally("arena.last.", c.Me.Wins + 1);
            if (c.Champion.IsPlayer) SetTally("arena.titles.", ArenaTitles + 1);
            Emit(EventKind.ArenaOver, DrumAt, c.Me.Wins, c.Champion.Id);
        }
        /// <summary>By bouts won. Nothing for the first round.</summary>
        public int PurseOf(int wins) => wins <= 0 ? 0 : Arena.Purses[Math.Min(3, wins) - 1];

        /// <summary>What still lies on the red cloth.</summary>
        public List<string> PrizesLeft => Arena.Prizes.FindAll(id => !Heard.Contains("arena.prize." + id));
        public bool CanTakePrize => Contest?.Phase == ArenaPhase.Over && Contest.Champion.IsPlayer && !Contest.PrizeTaken && PrizesLeft.Count > 0 && Goods != null;
        public Item TakePrize(string id)
        {
            if (!CanTakePrize || !PrizesLeft.Contains(id)) return null;
            Contest.PrizeTaken = true;
            Heard.Add("arena.prize." + id);
            return Gain(id, "won", null);
        }

        // ---- the player's own ----

        public bool CanStepUp => Contest?.Phase == ArenaPhase.Rest && Contest.Now != null && Contest.Now.Mine;
        public void StepUp()
        {
            if (!CanStepUp) return;
            ArenaDay c = Contest;
            ArenaEntrant e = c.Now.Foe;
            StartTrial();
            QiMilli = MaxQi * 1000;
            rivalFoe = StageFoe(e);
            ArenaFoe = e;
            Sparring = true;
            c.Phase = ArenaPhase.Fight;
            c.BeganMs = TimeMs;
            c.MyOuts = c.FoeOuts = c.MyTouches = c.FoeTouches = c.outMs = 0;
            c.myTouchMs = c.foeTouchMs = -10000;
            openUntilMs = 0;
            opened = struckNow = foeThrew = false;
            Realm realm = e.Is(ArenaDef.Second) && DrumEnd == "told" ? (Realm)Math.Min((int)Realm.Soul, (int)StageRealm + 1) : StageRealm; // everybody ties their qi down to whoever is lowest
            FightAs(new AdeptDef { Who = e.Id, Element = e.Element }, realm);
            CallShade();
            ShadeHp = Math.Max(1, Foe.Hp * e.Fit / 100);
            Line();
            c.myHp = PlayerHp; c.foeHp = ShadeHp;
            Emit(EventKind.ArenaDrum, DrumAt, 1);
        }
        FoeDef StageFoe(ArenaEntrant e)
        {
            FoeDef f = GrownFoe(e.Foe);
            f.Hp = f.Hp * Arena.Tough[Contest.Round] / 100;
            f.Damage = f.Damage * Arena.Hard[Contest.Round] / 100;
            return f;
        }
        void Line()
        {
            PlayerPos = Resolve(RingAt + new Vec2(-2.4f, 0), Tuning.PlayerRadius);
            ShadePos = Resolve(RingAt + new Vec2(2.4f, 0), Tuning.DuelistRadius);
            PlayerFacing = new Vec2(1, 0);
            ShadeFacing = new Vec2(-1, 0);
            FoeShots.Clear(); FoeMarks.Clear();
        }

        public float RingRadius => Contest == null ? 0 : Contest.Show != null ? Contest.Show.Radius : Arena.RadiusAt(Contest.Rule, Contest.Phase == ArenaPhase.Fight ? TimeMs - Contest.BeganMs : 0);
        long StageMs => Contest.Show != null ? Contest.Show.TimeMs : TimeMs - Contest.BeganMs;
        public float GustNow => Contest == null || Contest.Phase != ArenaPhase.Fight && Contest.Phase != ArenaPhase.Watch ? -1 : Arena.GustState(Contest.Rule, StageMs);
        public Vec2 GustWay => Arena.GustWay(Contest.gusts, StageMs);
        /// <summary>How long the player has stood outside the ring, 0 to 1.</summary>
        public float OutShare => Contest == null || Contest.Phase != ArenaPhase.Fight ? 0 : Contest.outMs / (float)Arena.OutMs;

        long openUntilMs;
        bool opened, struckNow, foeThrew;
        int openHp;
        /// <summary>He stands there with his arms down and waits for it.</summary>
        public bool FoeOpen => ArenaFoe != null && openUntilMs > 0;

        void HoldBackArena(ref PlayerInput input)
        {
            if (!AtArena || Contest.Phase == ArenaPhase.Fight) return;
            if (input.Press != Command.Dash) input.Press = Command.None; // the drum has not called
            input.Draw = false;
        }

        void TickArena()
        {
            SeeArena();
            if (!AtArena || Contest == null) return;
            if (Contest.Phase == ArenaPhase.Watch)
            {
                StageBout b = Contest.Show;
                b.Tick();
                if (Arena.GustState(Contest.Rule, b.TimeMs) == 2 && Arena.GustState(Contest.Rule, b.TimeMs - TickMs) != 2) Emit(EventKind.ArenaGust, RingAt);
                if (b.Over) { Mend(Arena.WatchPercent); BoutDone(b); }
                KeepOffStage();
                return;
            }
            if (Contest.Phase != ArenaPhase.Fight || !InTrial || !ShadeHere) return;
            ArenaDay c = Contest;
            if (WatchTheOpening()) return;
            if (c.Rule == ArenaRule.Touch && CountTouches()) return;
            float r = RingRadius;
            if (GustNow == 2)
            {
                Vec2 by = GustWay * (Arena.GustSpeed * Dt);
                PlayerPos = Resolve(PlayerPos + by, Tuning.PlayerRadius);
                ShadePos = Resolve(ShadePos + by, Tuning.DuelistRadius);
                if (Arena.GustState(c.Rule, StageMs - TickMs) != 2) Emit(EventKind.ArenaGust, RingAt);
            }
            // They mind the line, except when they have thrown themselves at somebody or the wind has them.
            Vec2 off = ShadePos - RingAt;
            bool threw = foeThrew;
            foeThrew = Shade == ShadePhase.Rush;
            if (off.Length > r && Shade != ShadePhase.Rush)
            {
                if (threw && Shade == ShadePhase.Recover || GustNow == 2) { c.FoeOuts++; Stepped(ShadePos, c.FoeOuts, "foe"); if (c.FoeOuts >= Arena.Outs) EndSpar("won"); else Again(); return; }
                ShadePos = Resolve(RingAt + off * ((r - 0.02f) / off.Length), Tuning.DuelistRadius);
            }
            if (Vec2.Distance(PlayerPos, RingAt) <= r) { c.outMs = Math.Max(0, c.outMs - 2 * TickMs); return; }
            if ((c.outMs += TickMs) < Arena.OutMs) return;
            c.MyOuts++;
            Stepped(PlayerPos, c.MyOuts, "player");
            if (c.MyOuts >= Arena.Outs) EndSpar("lost"); else Again();
        }
        void Stepped(Vec2 at, int times, string who) => Emit(EventKind.ArenaOut, at, times, who);
        void Again()
        {
            Contest.outMs = 0;
            Line();
            SetShade(ShadePhase.Recover);
        }
        void KeepOffStage()
        {
            Vec2 off = PlayerPos - RingAt;
            float edge = Arena.Radius + 0.35f;
            if (off.Length < edge) PlayerPos = Resolve(RingAt + off.NormalizedOr(new Vec2(-1, 0)) * edge, Tuning.PlayerRadius);
        }

        /// <summary>One blow, one touch, however much of it came through.</summary>
        bool CountTouches()
        {
            ArenaDay c = Contest;
            bool hit = ShadeHp < c.foeHp, hurt = PlayerHp < c.myHp;
            c.foeHp = ShadeHp; c.myHp = PlayerHp;
            if (hit && TimeMs - c.myTouchMs >= Arena.TouchMs) { c.myTouchMs = TimeMs; c.MyTouches++; Emit(EventKind.ArenaTouch, ShadePos, c.MyTouches, "player"); }
            if (hurt && TimeMs - c.foeTouchMs >= Arena.TouchMs) { c.foeTouchMs = TimeMs; c.FoeTouches++; Emit(EventKind.ArenaTouch, PlayerPos, c.FoeTouches, "foe"); }
            if (c.MyTouches >= Arena.Touches) { EndSpar("won"); return true; }
            if (c.FoeTouches >= Arena.Touches) { EndSpar("lost"); return true; }
            return false;
        }

        /// <summary>Half beaten, the one who is always second lowers his arms. What the player does then is the whole bout.</summary>
        bool WatchTheOpening()
        {
            if (!ArenaFoe.Is(ArenaDef.Second) || DrumEnd == "told") return false;
            if (!opened)
            {
                if (ShadeHp * 2 > Foe.Hp || Shade == ShadePhase.Rush) return false;
                opened = true;
                openUntilMs = TimeMs + Arena.OpenMs;
                openHp = ShadeHp;
                FoeShots.Clear(); FoeMarks.Clear();
                SetShade(ShadePhase.Recover);
                foeHeldUntilMs = openUntilMs;
                Heard.Add("arena.open");
                Emit(EventKind.ArenaOpened, ShadePos);
                return true;
            }
            if (openUntilMs == 0) return false;
            if (ShadeHp < openHp) { openUntilMs = 0; struckNow = true; Heard.Add("arena.struck"); EndSpar("won"); return true; }
            if (TimeMs < openUntilMs) return true;
            // Nobody has ever let it pass.
            openUntilMs = 0;
            Heard.Add("arena.waited");
            rivalFoe = StageFoe(ArenaFoe);
            FightAs(new AdeptDef { Who = ArenaFoe.Id, Element = ArenaFoe.Element }, (Realm)Math.Min((int)Realm.Soul, (int)StageRealm + 1));
            ShadeHp = Math.Max(ShadeHp, rivalFoe.Hp * Arena.OpenPercent / 100);
            Contest.foeHp = ShadeHp;
            SetShade(ShadePhase.Chase);
            Emit(EventKind.ArenaStands, ShadePos);
            return true;
        }

        /// <summary>Called by EndSpar for a bout on the stage.</summary>
        void StageOver(string how)
        {
            ArenaDay c = Contest;
            ArenaEntrant foe = ArenaFoe;
            ArenaMatch m = c.Now;
            bool won = how == "won";
            string by = won && c.FoeOuts >= Arena.Outs || !won && c.MyOuts >= Arena.Outs ? "out" : c.Rule == ArenaRule.Touch && (won ? c.MyTouches : c.FoeTouches) >= Arena.Touches ? "touch" : "down";
            foe.Fit = Math.Max(30, Math.Min(foe.Fit, 55 + 45 * ShadeHp / Math.Max(1, Foe.Hp)));
            EndTrial();
            ArenaFoe = null;
            openUntilMs = 0;
            c.Phase = ArenaPhase.Rest;
            if (!won) PlayerHp = Math.Max(1, Math.Max(PlayerHp, MaxHp / 4));
            QiMilli = MaxQi * 1000;
            KeepOffStage();
            if (won)
            {
                Learn("fight", Gates.BoutGain);
                if (FellowOf(foe.Id) is Fellow f) { f.Met = true; f.Trust++; }
            }
            if (foe.Is(ArenaDef.Boy) && BoyWay == null) MarkBoy(c.Promised ? won ? "broke" : "gave" : won ? "fair" : "lost");
            c.Promised = false;
            if (c.Round == 2 && foe.Is(ArenaDef.Second) && DrumEnd == null) Heard.Add("arena.beat");
            Decide(m, won ? c.Me : foe, by);
            Emit(EventKind.ArenaDecided, PlayerPos, 0, struckNow ? "struck" : how);
            opened = false;
        }
        /// <summary>Without raising a hand.</summary>
        public void GiveIn()
        {
            if (!CanStepUp) return;
            ArenaMatch m = Contest.Now;
            if (m.Foe.Is(ArenaDef.Boy) && BoyWay == null) MarkBoy(Contest.Promised ? "gave" : "lost");
            Contest.Promised = false;
            Decide(m, m.Foe, "given");
            Emit(EventKind.ArenaDecided, PlayerPos, 0, "given");
        }

        public bool CanLeaveArena => AtArena && Contest.Phase != ArenaPhase.Fight && Contest.Phase != ArenaPhase.Watch;
        /// <summary>Whoever walks out while still on the list has lost. The rest goes on without them.</summary>
        public void LeaveArena()
        {
            if (!CanLeaveArena) return;
            for (int i = 0; i < 20 && Contest.Phase != ArenaPhase.Over; i++) if (CanStepUp) GiveIn(); else RestThrough();
            ArenaDay c = Contest;
            SetTally("arena.visits.", ArenaVisits + 1);
            SetTally("arena.cycle.", c.Cycle);
            ComeTo(Place.Plain);
            maps.Remove(Place.Arena);
            Contest = null;
            PlayerPos = Resolve(ArenaAt + new Vec2(0, -1.2f), Tuning.PlayerRadius);
            PlayerFacing = new Vec2(0, -1);
            PassDays(1);
            Emit(EventKind.ArenaLeft, PlayerPos, c.Me.Wins, c.Champion?.Id);
        }

        // ---- a hand's reach ----

        /// <summary>"door", "drum", "roll", "bench", "one." and the id of somebody, or null.</summary>
        public string ArenaThing
        {
            get
            {
                if (!AtArena || Contest.Phase == ArenaPhase.Fight || Contest.Phase == ArenaPhase.Watch || Action != PlayerAction.None) return null;
                string near = null;
                float best = 1.1f;
                void Try(string id, Vec2 at) { float d = Vec2.Distance(PlayerPos, at); if (d <= best) { best = d; near = id; } }
                Try("door", ArenaDoor);
                foreach (var p in Map(Place).Points) Try(p.Key, p.Value);
                for (int i = 1; i < Contest.List.Count; i++) if (!Contest.List[i].Out || i % 2 == 0 || Contest.List[i].Is(ArenaDef.Second) || Contest.List[i].Is(ArenaDef.Boy)) Try("one." + Contest.List[i].Id, ArenaPlaces[i - 1]);
                return near;
            }
        }
        /// <summary>Some of those who are out go home.</summary>
        public bool StillThere(int i) => i > 0 && Contest != null && i < Contest.List.Count && (!Contest.List[i].Out || i % 2 == 0 || Contest.List[i].Is(ArenaDef.Second) || Contest.List[i].Is(ArenaDef.Boy));

        // ---- the boy, and the two who say nothing ----

        public bool BoyPleads => Contest != null && BoyWay == null && !Contest.Promised && CanStepUp && Contest.Now.Foe.Is(ArenaDef.Boy);
        /// <summary>The meeting at which it was settled between them, or -1.</summary>
        public int BoyCycle => Tally("arena.boycycle.") - 1;
        void MarkBoy(string how) { Heard.Add("arena.boy." + how); SetTally("arena.boycycle.", Contest.Cycle + 1); }
        public void PromiseBoy() { if (BoyPleads) Contest.Promised = true; }
        /// <summary>True when he gives something away for it. It is over between them either way.</summary>
        public bool SettleBoy(bool honest)
        {
            if (BoyWay == null || !Heard.Add("arena.boy.done")) return false;
            if (!honest || BoyWay == "broke" || Goods == null) return false;
            Gain(Arena.BoyItem, "won", null);
            return true;
        }

        /// <summary>Both have told the player their half.</summary>
        public bool KnowsBothHalves => Heard.Contains("arena.hers") && Heard.Contains("arena.his");
        /// <summary>Whoever saw the stick hang in the air, and read what is under the names, is somebody she does not lie to.</summary>
        public bool CanHearHer => DrumEnd == null && (Heard.Contains("arena.waited") || Heard.Contains("arena.beat") && Heard.Contains("arena.roll"));
        public bool CanHearHim => DrumEnd == null && (Heard.Contains("arena.waited") || Heard.Contains("arena.hers") && Heard.Contains("arena.open"));
        public bool CanEndDrum => DrumEnd == null && KnowsBothHalves;
        /// <summary>told: each hears the other's half. kept: neither does. named: everybody does.</summary>
        public void EndDrum(string how)
        {
            if (!CanEndDrum || how != "told" && how != "kept" && how != "named") return;
            Heard.Add("arena.end." + how);
            if (Goods != null) Gain(how == "told" ? Arena.ToldItem : Arena.KeptItem, "given_stage", null);
        }
    }
}
