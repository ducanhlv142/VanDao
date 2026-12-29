using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Whose flags stand round an eye.</summary>
    public enum Side { None, Blade, Cup, Player }

    /// <summary>The five, in the order in which one feeds the next. Each overcomes the one after the next.</summary>
    public enum Element { Wood, Fire, Earth, Metal, Water }

    /// <summary>What a flag does when its turn comes.</summary>
    public sealed class FlagBlow { public int Damage, WarnMs; public float Reach, Wide; }

    /// <summary>Two houses that want the same water, the flags they plant round it, and the woman who sews for both.</summary>
    public sealed class FeudDef
    {
        public static readonly string[] Trades = { "swordelder", "pillelder", "flagmaker" };
        public readonly List<VillagerDef> People = new List<VillagerDef>();
        public readonly FlagBlow[] Blows = new FlagBlow[5];
        public float Radius, Least, LeaveAt, HandSpeed, HandsFrom, FlagReach, SlowFactor, Push;
        public int WakeMs, LockMs, BeatMs, HasteMs, BreakAt, Rebound, MendMs, StunMs, MendsEach, SlowMs, HoldMs, PullMs;
        public readonly List<(int ms, int hands)> Waves = new List<(int, int)>();
        public int WaitDays, TurnDays, TireDays, StrengthMost, StrengthFrom, OddsPercent, OwnLostPercent, DownDays, KitCoins, KitsMost, PassCoins, PassDays, PlantCoins, HoldCoins, OwnPercent, JoinedPercent, LeaveTurns, CornerPercent;
        public string Who(string trade) => People.Find(v => v.Trade == trade).Id;

        public static FeudDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person)
        {
            var d = new FeudDef();
            foreach (object raw in o.List("people")) d.People.Add(person(new JsonObject(raw, o.Where + ".people[" + d.People.Count + "]")));
            foreach (string trade in Trades) if (d.People.FindAll(v => v.Trade == trade).Count != 1) throw new DataException(o.Where + ".people: there must be one " + trade);
            if (d.People.Count != Trades.Length) throw new DataException(o.Where + ".people: somebody has no business here");
            JsonObject a = o.Object("array");
            int Ticks(JsonObject p, string key, int least = World.TickMs) { int ms = p.Int(key, least, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.Least = a.Float("least", 1.8f, 4); d.Radius = a.Float("radius", d.Least, 5); d.LeaveAt = a.Float("leaveAt", 0.5f, 10); d.FlagReach = a.Float("flagReach", 0.5f, 6); d.SlowFactor = a.Float("slowFactor", 0.1f, 1); d.Push = a.Float("push", 0, 4);
            d.WakeMs = Ticks(a, "wakeMs"); d.BeatMs = Ticks(a, "beatMs", 800); d.LockMs = Ticks(a, "lockMs", 100); d.HasteMs = Ticks(a, "hasteMs", 0); d.BreakAt = a.Int("breakAt", 1, 3); d.Rebound = a.Int("rebound", 0, 1000); d.SlowMs = Ticks(a, "slowMs");
            d.MendMs = Ticks(a, "mendMs"); d.StunMs = Ticks(a, "stunMs"); d.MendsEach = a.Int("mendsEach", 0, 10); d.HandSpeed = a.Float("handSpeed", 0.5f, 8); d.HandsFrom = a.Float("handsFrom", 0.5f, 10); d.PullMs = Ticks(a, "pullMs"); d.HoldMs = Ticks(a, "holdMs");
            foreach (object raw in a.List("waves"))
            {
                var p = new JsonObject(raw, a.Where + ".waves[" + d.Waves.Count + "]");
                d.Waves.Add((Ticks(p, "ms"), p.Int("hands", 1, 6)));
                p.Done();
            }
            if (d.Waves.Count == 0 || d.Waves.Exists(w => w.ms >= d.HoldMs)) throw new DataException(a.Where + ".waves: nobody comes in time");
            JsonObject blows = a.Object("blows");
            for (int i = 0; i < 5; i++)
            {
                JsonObject p = blows.Object(((Element)i).ToString().ToLowerInvariant());
                d.Blows[i] = new FlagBlow { Damage = p.Int("damage", 0, 1000), WarnMs = Ticks(p, "warnMs", 300), Reach = p.Float("reach", 0.3f, 20), Wide = p.Float("wide", 0, 360) };
                if (d.Blows[i].WarnMs < d.LockMs) throw new DataException(p.Where + ".warnMs: shorter than its lock");
                if (d.Blows[i].WarnMs > d.BeatMs - 2 * d.HasteMs) throw new DataException(p.Where + ".warnMs: longer than its own turn");
                p.Done();
            }
            blows.Done();
            a.Done();
            JsonObject n = o.Object("numbers");
            int N(string key, int min = 1, int max = 100000) => n.Int(key, min, max);
            d.WaitDays = N("waitDays"); d.TurnDays = N("turnDays"); d.TireDays = N("tireDays", d.TurnDays); d.StrengthMost = N("strengthMost", 4, 100); d.StrengthFrom = N("strengthFrom", 2, d.StrengthMost); d.OddsPercent = N("oddsPercent", 0, 50); d.OwnLostPercent = N("ownLostPercent", 0, 100);
            d.DownDays = N("downDays", 0); d.KitCoins = N("kitCoins"); d.KitsMost = N("kitsMost", 1, 9); d.PassCoins = N("passCoins"); d.PassDays = N("passDays"); d.PlantCoins = N("plantCoins", 0); d.HoldCoins = N("holdCoins", 0); d.OwnPercent = N("ownPercent", 0); d.JoinedPercent = N("joinedPercent", 0); d.LeaveTurns = N("leaveTurns", 1, 20); d.CornerPercent = N("cornerPercent", 0, 50);
            n.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>Something a flag is about to do, or has just done.</summary>
    public sealed class FlagStrike { public Element Element; public Vec2 From, At, Dir; public float Reach, Wide; public long FromMs, LockMs, HitMs; public bool Done; internal Vec2 Beside; }

    /// <summary>Somebody who raises fallen flags, or who has come to pull them up. They do not fight.</summary>
    public sealed class FlagHand
    {
        public Vec2 Position, Facing;
        public int Who, Flag = -1, WorkMs, Raised, Hits;
        public bool Pulls, Leaving, Gone;
        public long StunnedUntilMs;
        internal long LeftMs;
    }

    /// <summary>Waking: a foot is inside and there is still time to step back. Fighting: against the player. Holding: for the player.</summary>
    public enum ArrayPhase { None, Waking, Fighting, Holding }

    public sealed partial class World
    {
        public const string OathBlade = "weapon.oathblade", CinderBelt = "belt.cinder", FiveFlag = "charm.fiveflag", StakeRing = "ring.stake";
        static readonly string[] FeudEnds = { "blade", "cup", "joined", "none" };

        public FeudDef Feud => Wilds?.Feud;

        // ---- the quarrel, which goes on whether anybody looks or not ----

        /// <summary>The day both come. -1 until the player has sat at an eye once.</summary>
        public int FeudDay { get; internal set; } = -1;
        /// <summary>The last attack that is over, counted from 1.</summary>
        public int FeudTurn { get; internal set; }
        internal readonly SortedDictionary<string, Side> EyeFlags = new SortedDictionary<string, Side>(StringComparer.Ordinal);
        internal readonly int[] Strength = new int[3], Broke = new int[3], Bare = new int[3]; // by Side: Blade and Cup
        public string BladeName { get; internal set; }
        public string CupName { get; internal set; }
        /// <summary>Which house has given the player a token, if any.</summary>
        public Side Banner { get; internal set; }
        public int PassUntil { get; internal set; } = -1;
        /// <summary>Sets of the player's own flags, rolled up.</summary>
        public int Kits { get; internal set; }
        /// <summary>What came of the last attack: took, failed, own_lost, own_kept, and where. Null before the first.</summary>
        public string FeudNews { get; internal set; }
        public string FeudNewsEye { get; internal set; }
        public Side FeudNewsSide { get; internal set; }

        public bool FeudBegun => Heard.Contains("feud_on");
        public string FeudEnd => Array.Find(FeudEnds, e => Heard.Contains("feud_end." + e));
        public bool FeudOver => FeudEnd != null;
        public bool FeudOpen => FeudBegun && !FeudOver;
        public int StrengthOf(Side s) => s == Side.Blade || s == Side.Cup ? Strength[(int)s] : 0;
        public int BrokenOf(Side s) => s == Side.Blade || s == Side.Cup ? Broke[(int)s] : 0;
        static Side Other(Side s) => s == Side.Blade ? Side.Cup : Side.Blade;
        public Side SideOf(string person) => Feud == null ? Side.None : person == Feud.Who("swordelder") ? Side.Blade : person == Feud.Who("pillelder") ? Side.Cup : Side.None;
        bool IsFeudFolk(string id) => Feud != null && Feud.People.Exists(v => v.Id == id);

        public Side FlagsAt(Place land, int i) => EyeFlags.TryGetValue(EyeId(land, i), out Side s) ? s : Side.None;
        public int EyesOf(Side s) { int n = 0; foreach (Side x in EyeFlags.Values) if (x == s) n++; return n; }
        /// <summary>Whether these flags let the player through.</summary>
        public bool LetsIn(Side s) => s == Side.None || s == Side.Player || s == Banner || s == Side.Cup && Day <= PassUntil;
        bool ShutAt(Place land, int i) => !LetsIn(FlagsAt(land, i)) && SitterAt(land, i) == null;

        /// <summary>Every eye anybody fights over. The one with the nail is nobody's.</summary>
        List<(Place land, int i)> Contested()
        {
            var all = new List<(Place, int)>();
            foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Town }) for (int i = 1; i < Veins.Eyes; i++) all.Add((land, i));
            return all;
        }

        int EyeRestAt(Place land, int i) => FlagsAt(land, i) == Side.Player ? Math.Max(1, EyeRest / 2) : FeudEnd == "cup" ? Math.Max(1, EyeRest * 2 / 3) : EyeRest;
        int FeudPercent(Place land, int i) => Feud == null ? 0 : (FlagsAt(land, i) == Side.Player ? Feud.OwnPercent : 0) + (FeudEnd == "joined" ? Feud.JoinedPercent : 0);
        /// <summary>Whoever holds an eye keeps the beasts away from it.</summary>
        bool KeptQuiet(int lair)
        {
            if (!AtPlain || EyeFlags.Count == 0) return false;
            for (int i = 1; i < Veins.Eyes; i++) if (FlagsAt(Place.Plain, i) != Side.None && DrinkerOf(i) == lair) return true;
            return false;
        }

        void DaysOfFeud(int from, int to)
        {
            if (Feud == null || FeudOver) return;
            Summon(from);
            if (FeudDay < 0 || truce) return;
            for (int day = Math.Max(from + 1, FeudDay); day <= to && !FeudOver; day++)
            {
                if (!FeudBegun) FlagsArrive();
                int turn = (day - FeudDay) / Feud.TurnDays;
                if (turn > FeudTurn && (day - FeudDay) % Feud.TurnDays == 0) TakeTurn(turn);
            }
        }
        void Summon(int day) { if (FeudDay < 0 && !truce) foreach (string s in Heard) if (s.StartsWith("open.", StringComparison.Ordinal)) { FeudDay = day + Feud.WaitDays; return; } }

        /// <summary>Two eyes each, and in the fields one of either.</summary>
        void FlagsArrive()
        {
            Heard.Add("feud_on");
            Strength[1] = Strength[2] = Feud.StrengthFrom;
            foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Town })
            {
                bool one = land != Place.Town;
                int at = 1 + Fate("feud.first." + land, Veins.Eyes - 1);
                Side s = Fate("feud.side", 2) == 0 == (land == Place.Coast) ? Side.Blade : Side.Cup;
                if (land == Place.Plain && Veins.Eyes > 2) { EyeFlags[EyeId(land, at)] = Side.Blade; EyeFlags[EyeId(land, at % (Veins.Eyes - 1) + 1)] = Side.Cup; }
                else EyeFlags[EyeId(land, at)] = one ? s : Other(EyeFlagsOn(Place.Coast));
            }
        }
        Side EyeFlagsOn(Place land) { for (int i = 1; i < Veins.Eyes; i++) if (FlagsAt(land, i) != Side.None) return FlagsAt(land, i); return Side.Cup; }

        /// <summary>Who will go for which eye next. It follows from how things stand, so whoever changes how things stand changes this too.</summary>
        public (Side side, Place land, int i)? Plan(int turn)
        {
            if (!FeudOpen) return null;
            Side s = Fate("feud.turn." + turn, 2) == 0 ? Side.Blade : Side.Cup;
            if (StrengthOf(s) < 2) s = Other(s);
            if (StrengthOf(s) < 2) return null;
            var goals = new List<(Place land, int i)>();
            foreach (var e in Contested())
            {
                Side held = FlagsAt(e.land, e.i);
                if (held == s || held == Side.Player && s == Banner) continue;
                for (int k = held == Side.None ? 3 : held == Side.Player ? 1 : 2; k > 0; k--) goals.Add(e);
            }
            if (goals.Count == 0) return null;
            var goal = goals[Fate("feud.goal." + turn, goals.Count)];
            return (s, goal.land, goal.i);
        }
        public int NextTurn => FeudTurn + 1;
        public int NextTurnDay => FeudDay + NextTurn * Feud.TurnDays;

        void TakeTurn(int turn)
        {
            if (EyesOf(Side.Blade) + EyesOf(Side.Cup) == 0) { EndFeud("none"); return; }
            if (Plan(turn) is ValueTuple<Side, Place, int> p)
            {
                Side s = p.Item1, held = FlagsAt(p.Item2, p.Item3);
                bool took;
                if (held == Side.None) took = true;
                else if (held == Side.Player) { took = Fate("feud.roll." + turn, 100) < Feud.OwnLostPercent; if (!took) Weaken(s, 1); }
                else { took = Fate("feud.roll." + turn, 100) < Math.Max(15, Math.Min(85, 50 + (StrengthOf(s) - StrengthOf(held)) * Feud.OddsPercent - (EyesOf(held) == 1 ? Feud.CornerPercent : 0))); Weaken(took ? held : s, 1); }
                Report(p, held == Side.Player ? took ? "own_lost" : "own_kept" : took ? "took" : "failed");
                if (took) EyeFlags[EyeId(p.Item2, p.Item3)] = s;
            }
            FeudTurn = turn;
            foreach (Side s in new[] { Side.Blade, Side.Cup })
            {
                if (EyesOf(s) >= 2 && turn % 3 == 0) Strength[(int)s] = Math.Min(Feud.StrengthMost, Strength[(int)s] + 1);
                Bare[(int)s] = EyesOf(s) == 0 ? Bare[(int)s] + 1 : 0;
            }
            bool blade = Bare[1] < Feud.LeaveTurns, cup = Bare[2] < Feud.LeaveTurns;
            if (!blade || !cup) EndFeud(blade ? "blade" : cup ? "cup" : "none");
            else if (turn * Feud.TurnDays >= Feud.TireDays) EndFeud(EyesOf(Side.Blade) * 100 + Strength[1] >= EyesOf(Side.Cup) * 100 + Strength[2] ? "blade" : "cup");
        }
        void Weaken(Side s, int by) => Strength[(int)s] = Math.Max(0, Strength[(int)s] - by);
        void Report((Side side, Place land, int i) p, string how) { FeudNews = how; FeudNewsEye = EyeId(p.land, p.i); FeudNewsSide = p.side; }

        void EndFeud(string how)
        {
            Heard.Add("feud_end." + how);
            if (Broke[1] + Broke[2] == 0 && !Heard.Contains("feud_helped") && how != "joined") Heard.Add("feud_alone");
            if (Banner != Side.None) Heard.Add("feud_was." + (Banner == Side.Blade ? "blade" : "cup"));
            Banner = Side.None;
            PassUntil = -1;
            foreach (string id in new List<string>(EyeFlags.Keys)) if (EyeFlags[id] != Side.Player) EyeFlags.Remove(id);
            if (how == "cup" || how == "none") Heard.Add("gone." + Feud.Who("swordelder"));
            if (how == "blade" || how == "none") Heard.Add("gone." + Feud.Who("pillelder"));
            QuietArray();
        }

        // ---- what the player can do about it ----

        public bool CanTakeBanner(Side s) => Free && FeudOpen && Banner == Side.None && BrokenOf(s) <= BrokenOf(Other(s));
        public void TakeBanner(Side s) { if (CanTakeBanner(s)) { Banner = s; Heard.Add("feud_helped"); } }
        public void ReturnBanner() { if (Free) Banner = Side.None; }
        public bool CanBuyPass => Free && FeudOpen && Banner != Side.Cup && Day > PassUntil && Coins >= Feud.PassCoins;
        public void BuyPass() { if (CanBuyPass) { Coins -= Feud.PassCoins; PassUntil = Day + Feud.PassDays; } }
        public bool CanBuyKit => Free && FeudBegun && Kits < Feud.KitsMost && Coins >= Feud.KitCoins;
        public void BuyKit() { if (CanBuyKit) { Coins -= Feud.KitCoins; Kits++; } }
        public bool ReadsArrays => Heard.Contains("array_taught");

        bool AtContested(int i) => Free && OverVein && Feud != null && i > 0 && EyeBeside == i;
        public bool CanPlant(int i, Side s) => AtContested(i) && FlagsAt(Place, i) == Side.None && (s == Side.Player ? FeudBegun && Kits > 0 : FeudOpen && s != Side.None && s == Banner);
        public void Plant(int i, Side s)
        {
            if (!CanPlant(i, s)) return;
            EyeFlags[EyeId(Place, i)] = s;
            if (s == Side.Player) { Kits--; return; }
            Coins += Feud.PlantCoins;
            Strength[(int)s] = Math.Min(Feud.StrengthMost, Strength[(int)s] + 1);
        }
        public bool CanTakeUp(int i) => AtContested(i) && FlagsAt(Place, i) == Side.Player;
        public void TakeUp(int i) { if (CanTakeUp(i)) { EyeFlags.Remove(EyeId(Place, i)); Kits = Math.Min(Feud.KitsMost, Kits + 1); } }

        /// <summary>The attack is close enough to wait for it here.</summary>
        public bool CanHold(int i) => AtContested(i) && Way != null && Batch == null && !Riding && !CurfewOn && FlagsAt(Place, i) is Side s && (s == Side.Player || s != Side.None && s == Banner)
            && NextTurnDay - Day <= 1 && Plan(NextTurn) is ValueTuple<Side, Place, int> p && p.Item2 == Place && p.Item3 == i;

        // ---- what is sewn into the hems ----

        public bool HemKnown(Side s) => Heard.Contains("hem." + (s == Side.Blade ? "blade" : "cup"));
        /// <summary>A flag of this house is within reach of a hand: a torn one, or one of a host.</summary>
        public bool CanReadHem(int i, Side s) => AtContested(i) && FeudBegun && !HemKnown(s) && (Heard.Contains("torn." + (s == Side.Blade ? "blade" : "cup")) && FlagsAt(Place, i) == Side.None || FlagsAt(Place, i) == s && LetsIn(s));
        public bool CanListen(int i) => AtContested(i) && FeudOpen && !Heard.Contains("feud_voice") && (HemKnown(Side.Blade) || HemKnown(Side.Cup));
        public bool CanJoinHouses => Free && FeudOpen && Heard.Contains("owned.blade") && Heard.Contains("owned.cup") && Heard.Contains("feud_voice") && Heard.Contains("maker_told");
        public void JoinHouses() { if (!CanJoinHouses) return; EndFeud("joined"); if (Goods != null) Gain(FiveFlag, "given", Feud.Who("flagmaker")); }
        /// <summary>What somebody still has for the player now that it is over, or null.</summary>
        public string FeudPrize(string id) => Goods == null || !FeudOver || Heard.Contains("feud_paid") ? null
            : FeudEnd == "blade" && SideOf(id) == Side.Blade && Heard.Contains("feud_was.blade") ? OathBlade
            : FeudEnd == "cup" && SideOf(id) == Side.Cup && Heard.Contains("feud_was.cup") ? CinderBelt
            : FeudEnd == "none" && id == Feud.Who("flagmaker") && !Heard.Contains("feud_alone") ? StakeRing : null;
        public void TakeFeudPrize(string id) { if (Free && FeudPrize(id) is string prize) { Heard.Add("feud_paid"); Gain(prize, "given", id); } }

        // ---- where they camp ----

        readonly Vec2[] feudCamps = new Vec2[3];
        PlainMap feudCampsOn;
        /// <summary>One for each house, and the cart of the one who sews. Drawn after everything else and apart, so nothing in an older world moves.</summary>
        public Vec2 FeudCamp(string trade)
        {
            PlainMap m = PlainLand;
            if (!ReferenceEquals(feudCampsOn, m))
            {
                WildMap g = m.Ground;
                HerbMap herbs = HerbsOf(Place.Plain);
                List<Vec2> eyes = VeinOf(Place.Plain).Eyes;
                Vec2 thieves = CampAt, wind = UpdraftAt;
                var floor = new Vec2(Plain.Width, Plain.Height);
                var r = new StableRandom(Seed, "plain", "feud");
                for (int k = 0; k < 3; k++)
                    for (int i = 0; ; i++)
                    {
                        float slack = (float)Math.Pow(0.995, Math.Max(0, i - 200));
                        var at = new Vec2(3.5f + r.Cm(floor.X - 7), 3 + r.Cm(floor.Y - 6.5f));
                        bool free = !g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.9f + 1.1f * slack) && !Plain.Landmarks.Exists(l => Vec2.Distance(g.Points[l.Id], at) < l.Clear + 3 * slack)
                            && m.FromRoad(at) >= 1.2f + 1.3f * slack && m.FromRoad(at) <= 9 / slack && !m.Lairs.Exists(l => Vec2.Distance(l.at, at) < 7 * slack) && !g.Nooks.Exists(p => Vec2.Distance(p, at) < 3) && !eyes.Exists(p => Vec2.Distance(p, at) < 3.5f + 3 * slack)
                            && !herbs.Beds.Exists(b => Vec2.Distance(b.at, at) < 3) && Vec2.Distance(herbs.Furnace, at) >= 4 && Vec2.Distance(thieves, at) >= 5 && Vec2.Distance(wind, at) >= 4;
                        foreach (Vec2 p in g.Gates.Values) free &= Vec2.Distance(p, at) >= 4;
                        for (int j = 0; j < k; j++) free &= Vec2.Distance(feudCamps[j], at) >= (k == 1 ? 18 : 7) * slack;
                        if (!free || !g.AllReached(new List<Vec2> { at, at + CampSpot }, floor, Tuning.PlayerRadius)) continue;
                        feudCamps[k] = at;
                        break;
                    }
                feudCampsOn = m;
            }
            return feudCamps[Array.IndexOf(FeudDef.Trades, trade)];
        }
        /// <summary>They stand in front of what is theirs.</summary>
        static readonly Vec2 CampSpot = new Vec2(0.2f, -0.9f);

        // ---- five flags ----

        public ArrayPhase Phase { get; private set; }
        public bool ArrayOn => Phase == ArrayPhase.Fighting || Phase == ArrayPhase.Holding;
        /// <summary>Which eye of this land it stands round, and whose it is.</summary>
        public int ArrayEye { get; private set; } = -1;
        public Side ArraySide { get; private set; }
        public readonly bool[] FlagUp = new bool[5];
        /// <summary>Cut once already. The second time it falls.</summary>
        public readonly bool[] FlagTorn = new bool[5];
        /// <summary>The one whose turn it is, or -1.</summary>
        public int Lit { get; private set; } = -1;
        public readonly List<FlagStrike> FlagStrikes = new List<FlagStrike>();
        public readonly List<FlagHand> Hands = new List<FlagHand>();
        public int FlagsStanding { get { int n = 0; foreach (bool up in FlagUp) if (up) n++; return n; } }
        /// <summary>How long it has been going on.</summary>
        public int ArrayMs { get; private set; }
        int beatLeftMs, waveNext;
        long reboundUntilMs;
        internal long SlowedUntilMs;
        public bool Rooted => TimeMs < SlowedUntilMs;
        /// <summary>The one that the burning one overcomes: it will hang as soon as that one has spent itself. -1 when it has fallen already.</summary>
        public int NextOpen => Phase == ArrayPhase.Fighting && Lit >= 0 && FlagUp[(Lit + 2) % 5] ? (Lit + 2) % 5 : -1;
        /// <summary>The only flag a blade can cut now.</summary>
        public int OpenFlag => Phase == ArrayPhase.Fighting && TimeMs >= opensMs ? NextOpen : -1;
        long opensMs;

        readonly Dictionary<string, (PlainMap land, Vec2[] at)> flagSpots = new Dictionary<string, (PlainMap, Vec2[])>();
        /// <summary>As wide as the ground allows, never inside a tree.</summary>
        public Vec2[] FlagSpots(Place land, int i)
        {
            PlainMap m = MapOf(StateOf(land));
            string id = EyeId(land, i);
            if (flagSpots.TryGetValue(id, out var known) && ReferenceEquals(known.land, m)) return known.at;
            Vec2 eye = VeinOf(land).Eyes[i];
            LandDef def = StateOf(land).Def;
            var at = new Vec2[5];
            for (float wide = Feud.Radius; ; wide -= 0.2f)
            {
                bool last = wide - 0.2f < Feud.Least, free = true;
                for (int k = 0; k < 5; k++)
                {
                    double a = Math.PI / 2 - k * Math.PI * 2 / 5; // clockwise from the top, in the order in which they feed each other
                    Vec2 p = at[k] = eye + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * wide;
                    free &= p.X > 0.6f && p.Y > 0.6f && p.X < def.Width - 0.6f && p.Y < def.Height - 0.6f && !m.Ground.Solid.Exists(c => Vec2.Distance(c.Position, p) < c.Radius + 0.4f);
                }
                if (free || last) break;
            }
            flagSpots[id] = (m, at);
            return at;
        }
        float WideOf(int i) => Vec2.Distance(FlagSpots(Place, i)[0], VeinOf(Place).Eyes[i]);

        void QuietArray()
        {
            Phase = ArrayPhase.None;
            ArrayEye = Lit = -1;
            ArraySide = Side.None;
            FlagStrikes.Clear();
            Hands.Clear();
            SlowedUntilMs = 0;
        }

        bool WouldWake(int i) => ShutAt(Place, i) && !IsEyeSunk(Place, i) && Vec2.Distance(PlayerPos, VeinOf(Place).Eyes[i]) <= WideOf(i) - 0.2f;

        void TickFeud()
        {
            if (Feud == null) return;
            if (FeudDay < 0) Summon(Day);
            if (!OverVein || Way == null || !PlayerAlive) { if (Phase != ArrayPhase.None) QuietArray(); return; }
            if (FeudBegun && !FeudOver && Heard.Add("feud_seen")) Emit(EventKind.FeudBegan, PlayerPos);
            switch (Phase)
            {
                case ArrayPhase.None:
                    if (InTrial || Chased || Riding || RaidOn || Batch != null) return;
                    for (int i = 1; i < Veins.Eyes; i++)
                    {
                        if (!WouldWake(i)) continue;
                        Phase = ArrayPhase.Waking; ArrayEye = i; ArraySide = FlagsAt(Place, i); ArrayMs = 0;
                        for (int k = 0; k < 5; k++) FlagUp[k] = true;
                        Emit(EventKind.ArrayWakes, VeinOf(Place).Eyes[i], i, "warn");
                        return;
                    }
                    return;
                case ArrayPhase.Waking:
                    if (InTrial || Chased || Riding || RaidOn || !WouldWake(ArrayEye)) { QuietArray(); return; }
                    ArrayMs += TickMs;
                    if (ArrayMs >= Feud.WakeMs) Raise(ArrayPhase.Fighting);
                    return;
            }
            ArrayMs += TickMs;
            if (Vec2.Distance(PlayerPos, VeinOf(Place).Eyes[ArrayEye]) > WideOf(ArrayEye) + Feud.LeaveAt)
            {
                if (Phase == ArrayPhase.Holding) { HoldDone(false); return; }
                Emit(EventKind.ArrayEnded, PlayerPos, ArrayEye, "left");
                QuietArray();
                return;
            }
            TickStrikes();
            if (!ArrayOn) return;
            beatLeftMs -= TickMs;
            if (beatLeftMs <= 0) NextFlag();
            TickHands();
            if (Phase == ArrayPhase.Holding && ArrayMs >= Feud.HoldMs) HoldDone(true);
        }

        void Raise(ArrayPhase phase)
        {
            LeaveLair();
            Gazing = Gazing && phase == ArrayPhase.Fighting;
            Phase = phase;
            ArrayMs = waveNext = 0;
            Lit = -1;
            beatLeftMs = 600;
            FlagStrikes.Clear();
            Hands.Clear();
            for (int k = 0; k < 5; k++) { FlagUp[k] = true; FlagTorn[k] = false; }
            TrialHits = 0;
            Emit(EventKind.ArrayWakes, VeinOf(Place).Eyes[ArrayEye], ArrayEye, phase == ArrayPhase.Fighting ? "fight" : "hold");
            // A house in good health sends two to mind its flags.
            if (phase == ArrayPhase.Fighting) for (int n = StrengthOf(ArraySide) >= Feud.StrengthFrom ? 2 : 1; n > 0; n--) Hands.Add(NewHand(n, false));
        }

        FlagHand NewHand(int who, bool pulls)
        {
            Vec2 eye = VeinOf(Place).Eyes[ArrayEye];
            double a = Math.PI * 2 * Fate("feud.hand." + FeudTurn + "." + ArrayEye + "." + who, 100) / 100;
            Vec2 at = eye + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (WideOf(ArrayEye) + Feud.HandsFrom);
            return new FlagHand { Position = Resolve(at, Tuning.DuelistRadius), Facing = (eye - at).NormalizedOr(new Vec2(0, -1)), Who = who, Pulls = pulls };
        }

        /// <summary>One house lets each flag feed the next. The other goes by which one breaks which.</summary>
        void NextFlag()
        {
            int step = ArraySide == Side.Blade ? 2 : 1;
            for (int k = 0; k < 5; k++) { Lit = Lit < 0 ? 0 : (Lit + step) % 5; if (FlagUp[Lit]) break; }
            beatLeftMs = Feud.BeatMs - Feud.HasteMs * Math.Min(2, 5 - FlagsStanding);
            Vec2 from = FlagSpots(Place, ArrayEye)[Lit];
            Emit(EventKind.FlagLit, from, Lit, ArraySide.ToString().ToLowerInvariant());
            if (Phase == ArrayPhase.Holding)
            {
                // For once they burn for the player, but only at whoever comes near.
                FlagHand near = null;
                foreach (FlagHand h in Hands) if (!h.Leaving && !h.Gone && Vec2.Distance(h.Position, from) <= Feud.FlagReach && (near == null || Vec2.Distance(h.Position, from) < Vec2.Distance(near.Position, from))) near = h;
                if (near != null) { near.StunnedUntilMs = TimeMs + Feud.StunMs / 2; near.WorkMs = 0; Emit(EventKind.HandStruck, near.Position, near.Who, "flag"); }
                return;
            }
            var e = (Element)Lit;
            FlagBlow b = Feud.Blows[Lit];
            opensMs = TimeMs + b.WarnMs;
            for (int k = e == Element.Fire ? -1 : 0; k <= (e == Element.Fire ? 1 : 0); k++)
            {
                var s = new FlagStrike { Element = e, From = from, Reach = b.Reach, Wide = b.Wide, FromMs = TimeMs, HitMs = TimeMs + b.WarnMs, LockMs = TimeMs + b.WarnMs - Feud.LockMs, Beside = new Vec2(k * b.Reach * 1.7f, 0) };
                Aim(s);
                FlagStrikes.Add(s);
            }
        }

        /// <summary>It follows the player until it is locked. After that, whoever has moved has moved.</summary>
        void Aim(FlagStrike s)
        {
            Vec2 eye = VeinOf(Place).Eyes[ArrayEye];
            s.Dir = (PlayerPos - s.From).NormalizedOr(eye - s.From);
            s.At = s.Element == Element.Earth ? eye : s.Element == Element.Metal || s.Element == Element.Water ? s.From : PlayerPos + new Vec2(-s.Dir.Y, s.Dir.X) * s.Beside.X;
        }

        public static bool Touches(FlagStrike s, Vec2 at)
        {
            switch (s.Element)
            {
                case Element.Earth: { float d = Vec2.Distance(s.At, at); return d > s.Wide && d <= s.Reach; }
                case Element.Metal: return Geometry.DistancePointSegment(at, s.From, s.From + s.Dir * s.Reach) <= s.Wide;
                case Element.Water: return Geometry.InArc(s.From, s.Dir, s.Reach, s.Wide, at);
                default: return Vec2.Distance(s.At, at) <= s.Reach;
            }
        }

        void TickStrikes()
        {
            bool hit = false; // three fires at once still burn once
            for (int i = 0; i < FlagStrikes.Count; i++)
            {
                FlagStrike s = FlagStrikes[i];
                if (s.Done) { if (TimeMs > s.HitMs + 300) FlagStrikes.RemoveAt(i--); continue; }
                if (TimeMs < s.LockMs) Aim(s);
                if (TimeMs < s.HitMs) continue;
                s.Done = true;
                Emit(EventKind.FlagStruck, s.At, (int)s.Element);
                if (hit || !Touches(s, PlayerPos)) continue;
                hit = true;
                if (PlayerInvulnerable) { Evaded(); continue; }
                if (s.Element == Element.Wood) SlowedUntilMs = TimeMs + Feud.SlowMs;
                if (s.Element == Element.Water) PlayerPos = Resolve(PlayerPos + s.Dir * Feud.Push, Tuning.PlayerRadius);
                DamagePlayer(Feud.Blows[(int)s.Element].Damage, "array." + s.Element.ToString().ToLowerInvariant());
                if (!ArrayOn) return;
            }
        }

        /// <summary>A blade among the flags. Only one of them gives way at a time; the rest give back.</summary>
        void StrikeFlags(Func<Vec2, bool> reaches)
        {
            if (!ArrayOn) return;
            foreach (FlagHand h in Hands)
            {
                if (h.Gone || h.Leaving || TimeMs < h.StunnedUntilMs || !reaches(h.Position)) continue;
                h.WorkMs = 0;
                h.StunnedUntilMs = TimeMs + Feud.StunMs;
                if (h.Pulls || ++h.Hits >= 2) { h.Leaving = true; h.LeftMs = TimeMs; h.StunnedUntilMs = 0; }
                Emit(EventKind.HandStruck, h.Position, h.Who, h.Leaving ? "leaves" : "");
            }
            if (Phase != ArrayPhase.Fighting) return;
            Vec2[] at = FlagSpots(Place, ArrayEye);
            int open = OpenFlag;
            if (open >= 0 && reaches(at[open]))
            {
                bool falls = FlagTorn[open];
                FlagTorn[open] = true;
                FlagUp[open] = !falls;
                opensMs = long.MaxValue; // it straightens again until its next turn
                Emit(EventKind.FlagCut, at[open], open, falls ? "" : "torn");
                reboundUntilMs = TimeMs + 500;
                if (5 - FlagsStanding >= Feud.BreakAt) BreakArray();
                return;
            }
            if (TimeMs < reboundUntilMs) return;
            for (int k = 0; k < 5; k++)
            {
                if (!FlagUp[k] || !reaches(at[k])) continue;
                reboundUntilMs = TimeMs + 500;
                Emit(EventKind.FlagRebound, at[k], k);
                if (PlayerInvulnerable) Evaded(); else DamagePlayer(Feud.Rebound, "array.rebound");
                return;
            }
        }

        void BreakArray()
        {
            Side s = ArraySide;
            int eye = ArrayEye;
            EyeFlags.Remove(EyeId(Place, eye));
            Broke[(int)s]++;
            Weaken(s, 1);
            Heard.Add("torn." + (s == Side.Blade ? "blade" : "cup"));
            QuietArray();
            Emit(EventKind.ArrayEnded, VeinOf(Place).Eyes[eye], eye, "broken");
        }

        /// <summary>It does not kill. It puts people outside.</summary>
        void ArrayDown()
        {
            Vec2 eye = VeinOf(Place).Eyes[ArrayEye], away = (PlayerPos - eye).NormalizedOr(new Vec2(0, -1));
            float wide = WideOf(ArrayEye) + 1.4f;
            int i = ArrayEye;
            EndTrial();
            QuietArray();
            Vec2 best = PlayerPos;
            for (int k = 0; k < 12; k++)
            {
                double a = Math.Atan2(away.Y, away.X) + k * Math.PI / 6;
                Vec2 at = eye + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * wide;
                if (Vec2.Distance(best = Resolve(at, Tuning.PlayerRadius), at) < 0.05f) break;
            }
            PlayerPos = best;
            PassDays(Feud.DownDays);
            PlayerHp = Math.Max(1, MaxHp / 3);
            Emit(EventKind.ArrayEnded, PlayerPos, i, "down");
        }

        // ---- the other way round ----

        public void HoldEye(int i)
        {
            if (!CanHold(i)) return;
            ArrayEye = i;
            ArraySide = FlagsAt(Place, i);
            Heard.Add("feud_helped");
            Raise(ArrayPhase.Holding);
        }

        void TickHands()
        {
            Vec2[] at = FlagSpots(Place, ArrayEye);
            if (Phase == ArrayPhase.Holding && waveNext < Feud.Waves.Count && ArrayMs >= Feud.Waves[waveNext].ms)
            {
                for (int n = Feud.Waves[waveNext].hands; n > 0; n--) Hands.Add(NewHand(waveNext * 10 + n, true));
                waveNext++;
                Emit(EventKind.HandsCame, at[0], waveNext);
            }
            Vec2 eye = VeinOf(Place).Eyes[ArrayEye];
            foreach (FlagHand h in Hands)
            {
                if (h.Gone) continue;
                if (h.Leaving)
                {
                    h.Position = StepTowards(h.Position, h.Position + (h.Position - eye).NormalizedOr(new Vec2(1, 0)) * 3, Feud.HandSpeed * 1.4f * Dt, Tuning.DuelistRadius, ref h.Facing);
                    h.Gone = TimeMs - h.LeftMs > 2500;
                    continue;
                }
                if (TimeMs < h.StunnedUntilMs) continue;
                if (h.Flag >= 0 && FlagUp[h.Flag] != h.Pulls) { h.Flag = -1; h.WorkMs = 0; }
                if (h.Flag < 0 && (h.Pulls || h.Raised < Feud.MendsEach))
                    for (int k = 0; k < 5; k++)
                        if (FlagUp[k] == h.Pulls && !Hands.Exists(x => x != h && !x.Leaving && x.Flag == k) && (h.Flag < 0 || Vec2.Distance(at[k], h.Position) < Vec2.Distance(at[h.Flag], h.Position))) h.Flag = k;
                if (h.Flag < 0) { h.Facing = (eye - h.Position).NormalizedOr(h.Facing); continue; }
                if (Vec2.Distance(h.Position, at[h.Flag]) > 0.75f) { h.Position = StepTowards(h.Position, at[h.Flag], Feud.HandSpeed * Dt, Tuning.DuelistRadius, ref h.Facing); h.WorkMs = 0; continue; }
                h.WorkMs += TickMs;
                if (h.WorkMs < (h.Pulls ? Feud.PullMs : Feud.MendMs)) continue;
                h.WorkMs = 0;
                FlagUp[h.Flag] = !h.Pulls;
                FlagTorn[h.Flag] = false;
                h.Raised++;
                Emit(h.Pulls ? EventKind.FlagCut : EventKind.FlagRaised, at[h.Flag], h.Flag);
                h.Flag = -1;
                if (h.Pulls && 5 - FlagsStanding >= Feud.BreakAt) { HoldDone(false); return; }
            }
        }

        void HoldDone(bool kept)
        {
            var p = Plan(NextTurn).Value;
            int eye = ArrayEye;
            Side mine = ArraySide;
            FeudTurn = NextTurn;
            if (kept)
            {
                Weaken(p.side, 2);
                Report(p, mine == Side.Player ? "own_kept" : "failed");
                if (mine != Side.Player) { Strength[(int)mine] = Math.Min(Feud.StrengthMost, Strength[(int)mine] + 1); Coins += Feud.HoldCoins; }
            }
            else { EyeFlags[EyeId(p.land, p.i)] = p.side; Report(p, mine == Side.Player ? "own_lost" : "took"); }
            QuietArray();
            Emit(EventKind.ArrayEnded, VeinOf(Place).Eyes[eye], eye, kept ? "kept" : "lost");
        }

        // ---- for the automatic run only ----

        /// <summary>Nobody comes for anything for as long as this run lasts.</summary>
        public void RehearsePeace() { QuietArray(); EyeFlags.Clear(); truce = true; } // no day is changed, for the run also saves
        bool truce;
        public void RehearseFeud() { if (Feud == null) return; truce = false; FeudDay = Day; if (!FeudBegun && !FeudOver) FlagsArrive(); }
        /// <summary>One's own flags round the first eye here, with somebody on the way to pull them up.</summary>
        public void RehearseHold()
        {
            if (Plan(NextTurn) is not (Side by, Place land, int i) || land != Place) { land = Place; i = 1; }
            EyeFlags[EyeId(Place, i)] = Side.Player;
            PlayerPos = VeinOf(Place).Eyes[i];
            ArrayEye = i;
            ArraySide = Side.Player;
            Raise(ArrayPhase.Holding);
        }
        public int RehearseArray(Side s)
        {
            int free = 1;
            while (free < Veins.Eyes - 1 && SitterAt(Place, free) != null) free++; // flags hang while somebody sits between them
            EyeFlags[EyeId(Place, free)] = s;
            return free;
        }
    }

    /// <summary>The quarrel in words.</summary>
    public sealed partial class GameFlow
    {
        static string SideKey(Side s) => s.ToString().ToLowerInvariant();
        /// <summary>What a house is called. Made up once, then kept with the world.</summary>
        /// <summary>Who holds what the player has found, and where the three of them stay.</summary>
        public IEnumerable<(string name, Vec2 at, Side side)> FeudMarks()
        {
            World w = World;
            if (w.Feud == null || !w.FeudBegun || !w.InLand || w.AtSky) yield break;
            for (int i = 1; i < w.Veins.Eyes; i++)
                if (w.HasFound(w.Place, i) && w.FlagsAt(w.Place, i) is Side s && s != Side.None) yield return (Fill(T("ui.feud.map_" + s.ToString().ToLowerInvariant()), HouseName(s)), w.VeinOf(w.Place).Eyes[i] + new Vec2(0, 2), s);
            if (!w.AtPlain) yield break;
            yield return (Fill(T("ui.feud.camp"), HouseName(Side.Blade)), w.FeudCamp("swordelder"), Side.Blade);
            yield return (Fill(T("ui.feud.camp"), HouseName(Side.Cup)), w.FeudCamp("pillelder"), Side.Cup);
            yield return (T("ui.feud.maker"), w.FeudCamp("flagmaker"), Side.None);
        }

        public string HouseName(Side s)
        {
            World w = World;
            if (s == Side.Player) return T("ui.feud.side_player");
            if (w.BladeName == null || w.CupName == null)
            {
                var taken = new List<string>(TakenNames);
                if (w.Sect != null) taken.Add(w.Sect.Name);
                w.BladeName = words.Factions.Generate(Session.Names.WorldSeed, "feud.blade", "sword", words.Region("region.van_tan"), taken)?.Name ?? T("ui.feud.side_blade");
                taken.Add(w.BladeName);
                w.CupName = words.Factions.Generate(Session.Names.WorldSeed, "feud.cup", "medicine", words.Region("region.cuu_do"), taken)?.Name ?? T("ui.feud.side_cup");
            }
            return s == Side.Blade ? w.BladeName : w.CupName;
        }

        string EyeNameOf(string id) => T("ui.eye." + id) + " (" + T("ui.map.land." + id.Split('.')[0]) + ")";

        void SayFromFeud(GameEvent e)
        {
            World w = World;
            void Tell(string key, float s) { Message = Speak(T(key), null); MessageLeft = s; }
            if (e.Kind == EventKind.FeudBegan) Tell("ui.feud.began", 10);
            else if (e.Kind == EventKind.ArrayWakes) { if (e.Tag == "warn") Say("ui.feud.warns", 2.5f); else if (e.Tag == "hold") Say("ui.feud.hold_began", 6); else if (w.Heard.Add("array_met")) Say("ui.feud.first", 9); }
            else if (e.Kind == EventKind.FlagRebound) Say("ui.feud.rebound", 2.5f);
            else if (e.Kind == EventKind.ArrayEnded) Say("ui.feud.array_" + e.Tag, e.Tag == "left" ? 3 : 7);
        }

        string FeudHint
        {
            get
            {
                World w = World;
                if (w.Phase == ArrayPhase.Holding) return Fill(T("ui.feud.hint_hold"), Math.Max(0, (w.Feud.HoldMs - w.ArrayMs + 999) / 1000), w.FlagsStanding);
                if (w.Lit < 0) return T("ui.feud.hint_wait");
                string lit = T("ui.feud.element_" + w.Lit);
                return w.ReadsArrays && w.NextOpen >= 0 ? Fill(T("ui.feud.hint_read"), lit, T("ui.feud.element_" + w.NextOpen), w.FlagsStanding - 2) : Fill(T("ui.feud.hint"), lit, w.FlagsStanding - 2);
            }
        }

        /// <summary>What there is to do about the flags at this eye.</summary>
        string EyeFlagsText(int i)
        {
            World w = World;
            Side s = w.Feud == null ? Side.None : w.FlagsAt(w.Place, i);
            return s == Side.None ? "" : "\n\n" + (s == Side.Player ? T("ui.feud.at_own") : Fill(T(s == w.Banner ? "ui.feud.at_ally" : w.SitterAt(w.Place, i) != null ? "ui.feud.at_shared" : "ui.feud.at_other"), HouseName(s)));
        }
        void EyeFlagOptions(int i, string title, List<TalkOption> list)
        {
            World w = World;
            if (w.Feud == null || i == 0) return;
            void Do(string text, Action act) { if (list.Count < MaxOptions - 1) list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } }); }
            void Read(string key) => Board(title, Speak(T(key), null), new List<TalkOption>());
            foreach (Side s in new[] { Side.Blade, Side.Cup })
            {
                string k = SideKey(s);
                if (w.CanReadHem(i, s)) Do(Fill(T("ui.feud.do_hem"), HouseName(s)), () => { w.Hear("hem." + k); Read("ui.feud.hem_" + k + (w.HemKnown(s == Side.Blade ? Side.Cup : Side.Blade) ? "_both" : "")); });
                if (w.CanPlant(i, s)) Do(Fill(T("ui.feud.do_plant"), HouseName(s)), () => { w.Plant(i, s); Say("ui.feud.planted", 5, " " + Fill(T("ui.feud.coins"), w.Feud.PlantCoins)); });
            }
            if (w.CanListen(i)) Do(T("ui.feud.do_listen"), () => { w.Hear("feud_voice"); Read("ui.feud.voice"); });
            if (w.CanHold(i)) Do(T("ui.feud.do_hold"), () => w.HoldEye(i));
            if (w.CanPlant(i, Side.Player)) Do(T("ui.feud.do_own"), () => { w.Plant(i, Side.Player); Say("ui.feud.owned", 6); });
            if (w.CanTakeUp(i)) Do(T("ui.feud.do_take_up"), () => { w.TakeUp(i); Say("ui.feud.taken_up", 4); });
        }

        /// <summary>How the quarrel stands, as somebody in it would count it.</summary>
        string FeudLedger()
        {
            World w = World;
            string How(Side s) => T("ui.feud.strength_" + (w.StrengthOf(s) >= 6 ? "high" : w.StrengthOf(s) >= 3 ? "fair" : "low"));
            string text = "";
            foreach (Side s in new[] { Side.Blade, Side.Cup }) text += Fill(T("ui.feud.ledger"), HouseName(s), w.EyesOf(s), How(s)) + "\n";
            if (w.EyesOf(Side.Player) > 0) text += Fill(T("ui.feud.ledger_own"), w.EyesOf(Side.Player)) + "\n";
            if (w.FeudNews != null) text += "\n" + Fill(T("ui.feud.news_" + w.FeudNews), HouseName(w.FeudNewsSide), EyeNameOf(w.FeudNewsEye));
            if (w.Plan(w.NextTurn) is ValueTuple<Side, Place, int> p) text += "\n" + Fill(T("ui.feud.next"), Math.Max(1, w.NextTurnDay - w.Day), HouseName(p.Item1), EyeNameOf(VanDao.Core.World.EyeId(p.Item2, p.Item3)));
            return text;
        }

        string FeudLine(string id)
        {
            World w = World;
            if (w.Feud == null || !w.Feud.People.Exists(v => v.Id == id)) return null;
            string trade = w.PersonOf(id).Def.Trade, key = "talk." + trade + ".";
            if (w.FeudOver) return T(key + "end_" + w.FeudEnd);
            Side s = w.SideOf(id);
            if (s == Side.None) return T(key + (w.Heard.Contains("maker_told") ? "told" : "waiting"));
            if (w.Heard.Contains("owned." + SideKey(s))) return T(key + "owned_after");
            return T(key + (w.Banner == s ? "guest" : w.Banner != Side.None ? "foe" : w.BrokenOf(s) > w.BrokenOf(s == Side.Blade ? Side.Cup : Side.Blade) ? "broke" : "waiting"));
        }

        void FeudOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Feud == null || topic != null || w.OnRiver) return;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }
            string trade = w.PersonOf(id)?.Def.Trade;
            if (!w.Feud.People.Exists(v => v.Id == id))
            {
                if (w.IsHeir(id) || trade != "swordsman" && trade != "abbot" && trade != "peddler" && trade != "talismanist") return;
                Once(w.FeudOpen, "feud_asked." + trade, "talk.ask.feud", "talk." + trade + ".feud");
                Once(w.FeudOver && trade != "peddler" && trade != "talismanist", "feud_over_asked." + trade, "talk.ask.feud_over", "talk." + trade + ".feud_" + w.FeudEnd);
                return;
            }
            string key = "talk." + trade + ".";
            if (w.FeudPrize(id) != null) Do(T("talk.ask.feud_prize"), () => { w.TakeFeudPrize(id); return T(key + "prize"); });
            Side s = w.SideOf(id);
            if (s == Side.None)
            {
                if (w.CanJoinHouses) list.Add(new TalkOption { Text = T("talk.ask.feud_join"), Pick = () => { w.JoinHouses(); Open(GameScreen.Play); Board("ui.feud.joined", Speak(T("ui.feud.joined.text"), id), new List<TalkOption>()); } });
                Once(true, "array_taught", "talk.ask.array", "talk.flagmaker.array");
                if (w.CanBuyKit) Do(Fill(T("talk.ask.kit"), w.Feud.KitCoins), () => { w.BuyKit(); return T("talk.flagmaker.kit"); });
                Once(w.HemKnown(Side.Blade) && w.HemKnown(Side.Cup) || w.Heard.Contains("feud_voice"), "maker_told", "talk.ask.hem_who", "talk.flagmaker.owned");
                Once(w.FeudOpen, "maker_why", "talk.ask.both_sides", "talk.flagmaker.why");
                return;
            }
            if (w.FeudOver) return;
            Side other = s == Side.Blade ? Side.Cup : Side.Blade;
            Once(w.HemKnown(other), "owned." + SideKey(s), "talk.ask.hem", key + "owned");
            if (w.CanTakeBanner(s)) Do(T("talk.ask.banner"), () => { w.TakeBanner(s); return T(key + "banner"); });
            if (w.Banner == s) Do(T("talk.ask.unbanner"), () => { w.ReturnBanner(); return T(key + "unbanner"); });
            if (s == Side.Cup && w.CanBuyPass) Do(Fill(T("talk.ask.pass"), w.Feud.PassCoins, w.Feud.PassDays), () => { w.BuyPass(); return T(key + "pass"); });
            Do(T("talk.ask.feud_ledger"), FeudLedger);
            Once(true, "feud_why." + SideKey(s), "talk.ask.feud_why", key + "why");
        }

        string FeudTodo
        {
            get
            {
                World w = World;
                if (w.Feud == null || !w.FeudOpen) return null;
                if (w.CanJoinHouses) return T("ui.feud.todo_join");
                if (w.NextTurnDay - w.Day <= 1 && w.Plan(w.NextTurn) is ValueTuple<Side, Place, int> p && w.FlagsAt(p.Item2, p.Item3) is Side held && held != Side.None && (held == Side.Player || held == w.Banner)) return Fill(T("ui.feud.todo_hold"), EyeNameOf(VanDao.Core.World.EyeId(p.Item2, p.Item3)));
                if (w.Banner != Side.None) return Fill(T("ui.feud.todo_guest"), HouseName(w.Banner));
                if (w.HemKnown(Side.Blade) || w.HemKnown(Side.Cup)) return T(w.Heard.Contains("feud_voice") ? "ui.feud.todo_ask" : "ui.feud.todo_hem");
                return null;
            }
        }
    }
}
