using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>One thing a breakthrough asks for, as the board at the vein lists it.</summary>
    public sealed class GateNeed
    {
        /// <summary>"ui.need.&lt;id&gt;" is what it is called, "ui.need.&lt;id&gt;.how" where to look for it.</summary>
        public string Id;
        public object[] Args = new object[0];
        /// <summary>Must: without it nobody gets through. Otherwise it only makes the storm kinder.</summary>
        public bool Met, Must;
    }

    /// <summary>What stands between one realm and the next.</summary>
    public sealed class GateDef
    {
        /// <summary>How many different people's words about it have to be put together, and how many of those who might know do know in one world.</summary>
        public int Lines, Knowing, Questions, FailPercent, FailYears, FailDays, ScarDays;
        /// <summary>What the next realm can be built round. Any one of them will do, and each leaves its own mark.</summary>
        public readonly List<string> Seeds = new List<string>();
        /// <summary>Trades that may know something.</summary>
        public readonly List<string> Holders = new List<string>();
    }

    /// <summary>The ways up, and how far each of them carries.</summary>
    public sealed class GatesDef
    {
        /// <summary>Every way tu vi can grow. The order is the one the page shows.</summary>
        public static readonly string[] Ways = { "sit", "pill", "craft", "fight", "insight", "deed", "teach", "talk" };
        public const string Pill = "pill", Breath = "breath", Iron = "iron", Sand = "sand";
        static readonly string[] SeedKinds = { Pill, Breath, Iron, Sand };

        /// <summary>By the realm one stands in.</summary>
        public readonly GateDef[] Gates = new GateDef[4];
        /// <summary>Hundredths of a realm one way carries before it slows down, by way and realm.</summary>
        public readonly Dictionary<string, int[]> Caps = new Dictionary<string, int[]>();
        public readonly int[] RootBolts = new int[4];
        /// <summary>Past its cap a way goes on at SlowPercent for another WornPercent of that cap, and after that it all but stands still.</summary>
        public int SlowPercent, WornPercent, CrawlPercent, CountsFrom, RashBolts, HeartGood, HeartBad, OnceMost, LeastBolts, ScarPercent, SandCost, PillQi, BreathBurst, IronFadeMs, InfantSoul, SandQi, BreathHp;
        public int CraftGain, CraftTurnGain, BoutGain, InsightGain, RipeGain, HelpGain, LessonGain, SectGain, TalkGain;

        public static GatesDef Parse(JsonObject o)
        {
            var d = new GatesDef();
            foreach (object raw in o.List("list"))
            {
                int n = Array.IndexOf(d.Gates, null);
                if (n < 0) throw new DataException(o.Where + ".list: too many");
                var p = new JsonObject(raw, o.Where + ".list[" + n + "]");
                var g = new GateDef
                {
                    Lines = p.Int("lines", 0, 20), Knowing = p.Int("knowing", 0, 20), Questions = p.Int("questions", 0, 6), FailPercent = p.Int("failPercent", 0, 100), FailYears = p.Int("failYears", 0, 1000), FailDays = p.Int("failDays", 0, 1000), ScarDays = p.Int("scarDays", 0, 10000)
                };
                foreach (object s in p.List("seeds")) g.Seeds.Add(Array.IndexOf(SeedKinds, s) >= 0 ? (string)s : throw new DataException(p.Where + ".seeds: nothing is built round " + s));
                foreach (object s in p.List("holders")) g.Holders.Add(s as string ?? throw new DataException(p.Where + ".holders: must hold text"));
                if (g.Knowing > g.Holders.Count || g.Lines > g.Knowing) throw new DataException(p.Where + ".lines: more than anybody knows");
                p.Done();
                d.Gates[n] = g;
            }
            if (Array.IndexOf(d.Gates, null) >= 0) throw new DataException(o.Where + ".list: one for each realm but the last");
            JsonObject c = o.Object("caps");
            foreach (string way in Ways)
            {
                List<object> all = c.List(way);
                if (all.Count != d.Gates.Length) throw new DataException(c.Where + "." + way + ": one for each realm but the last");
                d.Caps[way] = all.ConvertAll(x => { double v = x is long l ? l : x is double f ? f : -1; return v >= 1 && v <= 100 && v == Math.Floor(v) ? (int)v : throw new DataException(c.Where + "." + way + ": must hold whole numbers from 1 to 100"); }).ToArray();
            }
            c.Done();
            JsonObject t = o.Object("numbers");
            int N(string key, int min = 0) => t.Int(key, min, 100000);
            d.RootBolts[0] = N("rootFloating"); d.RootBolts[2] = -N("rootFirm"); d.RootBolts[3] = -N("rootDeep");
            d.SlowPercent = N("slowPercent", 1); d.WornPercent = N("wornPercent"); d.CrawlPercent = t.Int("crawlPercent", 1, d.SlowPercent); d.CountsFrom = N("countsFrom", 1); d.RashBolts = N("rashBolts"); d.HeartGood = N("heartGood"); d.HeartBad = N("heartBad"); d.OnceMost = N("onceMost"); d.LeastBolts = N("leastBolts", 1); d.ScarPercent = t.Int("scarPercent", 0, 90);
            d.SandCost = N("sandCost", 1); d.PillQi = N("pillQi"); d.BreathBurst = N("breathBurst"); d.IronFadeMs = N("ironFadeMs"); d.InfantSoul = N("infantSoul"); d.SandQi = N("sandQi"); d.BreathHp = N("breathHp");
            if (d.IronFadeMs % World.TickMs != 0) throw new DataException(t.Where + ".ironFadeMs: must be a multiple of " + World.TickMs + " ms");
            d.CraftGain = N("craftGain"); d.CraftTurnGain = N("craftTurnGain"); d.BoutGain = N("boutGain"); d.InsightGain = N("insightGain"); d.RipeGain = N("ripeGain"); d.HelpGain = N("helpGain"); d.LessonGain = N("lessonGain"); d.SectGain = N("sectGain"); d.TalkGain = N("talkGain");
            t.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>
    /// Tu vi and where it came from, and what a gate asks for. No one way goes all the way up: whoever only swallows pills has thin ground under them, whoever tried many things stands firm.
    /// Nothing here is rolled for. What helps is known beforehand, and the rest is in the player's own hands.
    /// </summary>
    public sealed partial class World
    {
        GatesDef Gates => Way?.Gates;
        /// <summary>What lies ahead of the realm one stands in, or null at the top and in a bare fight.</summary>
        public GateDef Gate => Gates == null || (int)Realm >= Gates.Gates.Length ? null : Gates.Gates[(int)Realm];

        // ---- how tu vi grows ----

        /// <summary>Thousandths of a hundredth, by way, within the realm one stands in.</summary>
        internal readonly SortedDictionary<string, int> Growth = new SortedDictionary<string, int>(StringComparer.Ordinal);
        public int GrownBy(string way) => Growth.TryGetValue(way, out int n) ? n : 0;
        public int CapOf(string way) => Gate == null ? 0 : Gates.Caps[way][(int)Realm] * 1000;
        public bool IsSpent(string way) => Gate != null && GrownBy(way) >= CapOf(way);
        /// <summary>As far as one way can sensibly be taken in this realm. Beyond it there is only crawling.</summary>
        public int EndOf(string way) => CapOf(way) + (int)((long)CapOf(way) * (Gates?.WornPercent ?? 0) / 100);
        public bool IsWornOut(string way) => Gate != null && GrownBy(way) >= EndOf(way);

        /// <summary>Everything that makes tu vi goes through here. Past what one way can carry it only trickles, and then it crawls.</summary>
        internal int Grow(string way, int milli)
        {
            if (!CanGrow || milli <= 0) return 0;
            int had = GrownBy(way), got = milli;
            if (Gate != null)
            {
                int quick = Math.Min(milli, Math.Max(0, CapOf(way) - had));
                long rest = milli - quick;
                int slow = (int)Math.Min(rest * Gates.SlowPercent / 100, Math.Max(0, EndOf(way) - had - quick));
                got = quick + slow + (sitting ? 0 : (int)(Math.Max(0, rest - slow * 100L / Gates.SlowPercent) * Gates.CrawlPercent / 100)); // behind a shut door nobody gets further than sitting goes
            }
            got = Math.Min(got, FullProgress - Progress);
            Progress += got;
            Growth[way] = had + got;
            return got;
        }

        /// <summary>For things that teach the same to everybody: the higher one stands, the less of the way it is.</summary>
        int Learn(string way, int hundredths) => Way == null ? 0 : Grow(way, hundredths * 10 * Way.Realms[(int)Realm].PracticePercent);

        /// <summary>Things that hand over so many hundredths of a realm at once: a pill, sand, a night by the road. The same thing is worth less to whoever stands higher.</summary>
        public int GiftOf(int hundredths) => Way == null ? 0 : hundredths * 10 * Way.Realms[(int)Realm].GiftPercent;
        int Take(string way, int hundredths) => Grow(way, GiftOf(hundredths));

        /// <summary>How many ways have really carried something in this realm.</summary>
        public int WaysWalked { get { int n = 0; if (Gates != null) foreach (var kv in Growth) if (kv.Value >= Gates.CountsFrom * 1000) n++; return n; } }
        int FloatingMilli { get { int all = 0; foreach (var kv in Growth) all += kv.Value; return 2 * GrownBy(GatesDef.Pill) - all; } }
        /// <summary>0: more than half came out of pills and floats. 1: one way only. 2: firm. 3: deep.</summary>
        public int RootLevel => FloatingMilli > 0 ? 0 : Math.Max(1, Math.Min(3, WaysWalked));

        public bool CanLetSettle => QuietAtVein && CanGrow && RootLevel == 0;
        /// <summary>Breathes out what the pills left floating. It costs tu vi, and what stays is one's own.</summary>
        public int LetSettle()
        {
            if (!CanLetSettle) return 0;
            int gone = Math.Min(FloatingMilli, Math.Min(Progress, GrownBy(GatesDef.Pill)));
            Growth[GatesDef.Pill] -= gone;
            Progress -= gone;
            PassDays(1);
            return gone;
        }

        // ---- a body that fell ----

        /// <summary>Until this day the body carries what a storm did to it.</summary>
        public int ScarUntil { get; internal set; }
        public bool Scarred => Day < ScarUntil;
        public int ScarDaysLeft => Math.Max(0, ScarUntil - Day);
        int WithScar(int hp) => Scarred && Gates != null ? hp - hp * Gates.ScarPercent / 100 : hp;

        // ---- what others know ----

        static string LineKey(Realm gate, string who) => "line." + (int)gate + "." + who;
        /// <summary>Whose words the player has, for one gate.</summary>
        public List<string> LinesHeard(Realm gate)
        {
            var all = new List<string>();
            string start = LineKey(gate, "");
            foreach (string h in Heard) if (h.StartsWith(start, StringComparison.Ordinal)) all.Add(h.Substring(start.Length));
            return all;
        }
        internal void HearLine(Realm gate, string who) => Heard.Add(LineKey(gate, who));
        public bool HasLine(Realm gate, string who) => Heard.Contains(LineKey(gate, who));

        /// <summary>Few have been through, and in every world it is somebody else who listened well.</summary>
        public bool ReallyKnows(Realm gate, string trade)
        {
            GateDef g = Gates.Gates[(int)gate];
            var all = new List<string>(g.Holders);
            var r = new StableRandom(Seed, "gate", gate.ToString());
            for (int i = 0; i < g.Knowing; i++)
            {
                int k = r.Next(all.Count);
                if (all[k] == trade) return true;
                all.RemoveAt(k);
            }
            return false;
        }

        /// <summary>Somebody worth asking now: they might know, and have not been asked to the end.</summary>
        public bool CanAskTheWay(string id)
        {
            if (Gate == null || !Free) return false; // an heir has it from whoever sat there before
            string trade = PersonOf(id)?.Def.Trade;
            return Gate.Holders.Contains(trade) && !HasLine(Realm, trade) && !Heard.Contains(BlankKey(trade));
        }
        string BlankKey(string trade) => "blank." + (int)Realm + "." + trade;

        /// <summary>How many people have to be heard. Whoever has gone, or can no longer be won over, is not asked for: a life lived another way never shuts a gate for good.</summary>
        public int LinesNeeded
        {
            get
            {
                if (Gate == null || Gate.Lines == 0) return 0;
                int can = 0;
                foreach (string trade in Gate.Holders) if (HasLine(Realm, trade) || ReallyKnows(Realm, trade) && StillTells(trade)) can++;
                return Math.Min(Gate.Lines, Math.Max(LinesHeard(Realm).Count, can));
            }
        }
        bool StillTells(string trade)
        {
            Villager v = TempleFolk.Find(x => x.Def.Trade == trade) ?? WildFolk.Find(x => x.Def.Trade == trade) ?? Villagers.Find(x => x.Def.Trade == trade);
            if (v == null || HasGone(v.Def.Id)) return false;
            if (WouldShare(trade)) return true;
            switch (trade)
            {
                case "abbot": return false;
                case "swordsman": case "talismanist": case "tinker": return !IsHeir(v.Def.Id);
                case "swordelder": case "pillelder": return !FeudOver || FeudEnd == "joined" && trade == "pillelder";
                case "beastkeeper": return KeeperEnd != "come";
                default: return true;
            }
        }

        /// <summary>What each of them wants to see first. Nobody gives this away to a stranger.</summary>
        public bool WouldShare(string trade)
        {
            switch (trade)
            {
                case "abbot": return Disciple && Watches >= 3 || LeadsSect;
                case "wanderer": return Coins >= ShareCoins;
                case "swordsman": case "talismanist": case "tinker": return Heard.Contains("bout." + trade);
                case "pillelder": return Realm == Realm.Foundation ? RecipesKnown >= 4 : Heard.Contains("three_turns");
                case "swordelder": return Heard.Contains("feud_helped");
                case "beastkeeper": return Beasts != null && Companions.Exists(c => HeartsOf(c) >= 2);
                case "pillowseller": return DreamRuns >= 4;
                case "cranekeeper": return Heard.Contains("race_won");
                default: return false;
            }
        }
        public const int ShareCoins = 12;
        public int RecipesKnown { get { int n = 0; if (Alchemy != null) foreach (PillDef p in Alchemy.Pills) if (KnowsRecipe(p.Id)) n++; return n; } }

        /// <summary>"no": they want something first. "blank": they do not know either. "line": they told.</summary>
        public string AskTheWay(string id)
        {
            if (!CanAskTheWay(id)) return null;
            string trade = PersonOf(id).Def.Trade;
            if (!WouldShare(trade)) return "no";
            if (!ReallyKnows(Realm, trade)) { Heard.Add(BlankKey(trade)); return "blank"; }
            if (trade == "wanderer") Coins -= ShareCoins;
            HearLine(Realm, trade);
            return "line";
        }

        // ---- what the next realm is built round ----

        /// <summary>What each realm above the first was built round, by the realm it was built from. Null: nothing, or nobody wrote it down.</summary>
        public readonly string[] Seeds = new string[4];
        static readonly string[] SeedPills = { null, "pill.core", "pill.infant", null };
        public static string SeedPill(Realm from) => SeedPills[(int)from];

        /// <summary>How many of the great beasts have been settled with, one way or the other.</summary>
        public int GreatsSettled { get { int n = 0; if (Greats != null) foreach (GreatDef d in Greats.All) if (GreatOf(d.Id).Phase == GreatPhase.Slain || GreatOf(d.Id).Phase == GreatPhase.Friend) n++; return n; } }

        bool HoldsSeed(string seed)
        {
            switch (seed)
            {
                case GatesDef.Pill: return SeedPills[(int)Realm] is string pill && Bag.Exists(i => i.Def.Id == pill);
                // For a core, a breath from one of the big ones. For the child, from somebody who grew up beside the player.
                case GatesDef.Breath: return Realm == Realm.Foundation ? Greats != null && GreatsSettled > 0 : Beasts != null && Companions.Exists(c => StageOf(c) >= 2 && HeartsOf(c) >= 3);
                case GatesDef.Iron: return Veins != null && NailsSeen > 0 && LandsOpened > 0;
                case GatesDef.Sand: return DreamSand >= Gates.SandCost;
                default: return false;
            }
        }
        public List<string> SeedsHeld => Gate == null ? new List<string>() : Gate.Seeds.FindAll(HoldsSeed);

        /// <summary>Where there are no things there is nothing to build round either.</summary>
        bool SeedsAsked => Gate != null && Gate.Seeds.Count > 0 && Goods != null;

        void SpendSeed(string seed)
        {
            Seeds[(int)Realm] = seed; // it only counts once the storm is through, see Ascend
            if (seed == GatesDef.Pill && Bag.FindAll(i => i.Def.Id == SeedPills[(int)Realm]) is List<Item> pills && pills.Count > 0) { pills.Sort((a, b) => b.Turns.CompareTo(a.Turns)); Lose(pills[0]); }
            if (seed == GatesDef.Sand) DreamSand -= Gates.SandCost;
        }

        bool BuiltRound(Realm from, string seed) => Gates != null && Realm > from && Seeds[(int)from] == seed;
        int SeedQi => (BuiltRound(Realm.Foundation, GatesDef.Pill) ? Gates.PillQi : 0) + (BuiltRound(Realm.Core, GatesDef.Sand) ? Gates.SandQi : 0);
        int SeedHp => BuiltRound(Realm.Core, GatesDef.Breath) ? Gates.BreathHp : 0;
        int SeedSoul => BuiltRound(Realm.Core, GatesDef.Pill) ? Gates.InfantSoul : 0;
        /// <summary>What one breath of the core tears off, and how long it keeps.</summary>
        public int BurstPerCharge => Way.BurstDamage + (BuiltRound(Realm.Foundation, GatesDef.Breath) ? Gates.BreathBurst : 0);
        int ChargeKeepsMs => Way.ChargeFadeMs + (BuiltRound(Realm.Foundation, GatesDef.Iron) ? Gates.IronFadeMs : 0);

        // ---- the list ----

        /// <summary>Everything this gate asks for and everything that would help, the hard ones first.</summary>
        public List<GateNeed> GateNeeds
        {
            get
            {
                var all = new List<GateNeed>();
                if (Gate == null) return all;
                void Add(string id, bool met, bool must, params object[] args) => all.Add(new GateNeed { Id = id, Met = met, Must = must, Args = args });
                Add("progress", Progress >= FullProgress, true, Progress / 1000);
                Add("pages", Pages >= FullPages, true, Pages, FullPages);
                if (Realm == Realm.Core && Souls != null) Add("lands", LandsOpened >= Souls.Lands, true, LandsOpened, Souls.Lands);
                if (LinesNeeded > 0) Add("lines", LinesHeard(Realm).Count >= LinesNeeded, true, Math.Min(LinesNeeded, LinesHeard(Realm).Count), LinesNeeded);
                if (SeedsAsked) Add("seed." + (int)Realm, SeedsHeld.Count > 0, true);
                if (Realm == Realm.Soul) NeedsOfSpirit(all);
                Add("root", RootLevel >= 2, false);
                Add("ward", HasPill, false);
                Add("guard", GuardId != null, false);
                Add("whole", !Scarred, false, ScarDaysLeft);
                Add("years", Years - Gate.FailYears >= (Paths?.LeastYears ?? 1), false, Gate.FailYears);
                return all;
            }
        }

        /// <summary>The way from the fourth realm to the fifth has conditions of its own.</summary>
        void NeedsOfSpirit(List<GateNeed> list)
        {
            void Must(string id, bool met, params object[] args) => list.Add(new GateNeed { Id = id, Met = met, Must = true, Args = args });
            if (Terrain == null || !Heard.Contains("way_told")) { Must("spirit", KnowsWayUp); return; } // hardly anybody has been there, so nobody can say what it takes before somebody has
            Must("trust", TrustingLands >= Terrain.TrustedLands, Math.Min(TrustingLands, Terrain.TrustedLands), Terrain.TrustedLands);
            Must("nodebt", LandsOwed.Count == 0, LandsOwed.Count);
            Must("breath", Heard.Contains("ground_breathed"));
        }

        bool HasNeeds(Predicate<GateNeed> except) => GateNeeds.TrueForAll(n => n.Met || !n.Must || except != null && except(n));
        /// <summary>Hurrying makes up for missing qi and for a missing seed. For what nobody told there is no hurrying.</summary>
        static bool CanDoWithout(GateNeed n) => n.Id == "progress" || n.Id.StartsWith("seed.", StringComparison.Ordinal);

        // ---- the questions before the storm ----

        /// <summary>Things the voice says about whoever sits there. Some are true. Only somebody who remembers their own life can tell.</summary>
        static readonly string[] Charges = { "killed", "years", "roof", "left", "fell", "grudge", "pills", "beaten", "rich", "stole", "scar", "alone", "sect", "dream" };
        internal bool IsTrueOfPlayer(string charge)
        {
            bool Abbot(string kind) => Paths != null && Remembers(PersonOf(Paths.AbbotId).Memories, kind);
            switch (charge)
            {
                case "killed": return DuelistKilled;
                case "years": return Abbot("sold_years");
                case "roof": return Disciple;
                case "left": return Abbot("left");
                case "fell": return FailedTrials > 0;
                case "grudge": return Grudges > 0;
                case "pills": return RootLevel == 0;
                case "beaten": return Veins != null && Veins.Rivals.Exists(r => Heard.Contains("bout." + r.Person.Trade));
                case "rich": return Coins >= 30;
                case "stole": return Bag.Exists(i => i.How == "stolen");
                case "scar": return Scarred;
                case "alone": return GuardId == null;
                case "sect": return Sect != null;
                default: return DreamRuns > 0;
            }
        }

        int heartDay = -1;
        readonly Dictionary<string, bool> heartAnswers = new Dictionary<string, bool>();
        /// <summary>What is asked today, in order. Getting up and sitting down again does not change it.</summary>
        public List<string> HeartAsks
        {
            get
            {
                var asks = new List<string>();
                if (Gate == null) return asks;
                var left = new List<string>(Charges);
                StableRandom r = Chance("heart." + (int)Realm + "." + FailedTrials);
                // One that is true comes for certain: whoever only ever says no should not get through on that.
                List<string> real = left.FindAll(IsTrueOfPlayer);
                if (real.Count > 0 && Gate.Questions > 0) { string sure = real[r.Next(real.Count)]; asks.Add(sure); left.Remove(sure); }
                while (asks.Count < Gate.Questions) { int k = r.Next(left.Count); asks.Insert(r.Next(asks.Count + 1), left[k]); left.RemoveAt(k); }
                return asks;
            }
        }
        /// <summary>The next question, or null when everything has been answered.</summary>
        public string HeartAsk { get { if (heartDay != Day) heartAnswers.Clear(); return HeartAsks.Find(a => !heartAnswers.ContainsKey(a)); } }
        public bool AnswerHeart(string ask, bool yes)
        {
            if (HeartAsk != ask) return false;
            heartDay = Day;
            return heartAnswers[ask] = yes == IsTrueOfPlayer(ask);
        }
        public int HeartWrong { get { int n = 0; if (heartDay == Day) foreach (var kv in heartAnswers) if (!kv.Value) n++; return n; } }
        int HeartRight { get { int n = 0; if (heartDay == Day) foreach (var kv in heartAnswers) if (kv.Value) n++; return n; } }

        /// <summary>How the storm differs from the one in the book, for good or bad. Each part so the board can name it.</summary>
        public int RootBolts => Gates == null ? 0 : Gates.RootBolts[RootLevel];
        public int HeartBolts => Gates == null ? 0 : HeartWrong * Gates.HeartBad - HeartRight * Gates.HeartGood;
        /// <summary>Whoever fell here once knows where the ground gives way.</summary>
        public int FellHere { get; internal set; }
        public int OnceBolts => Gates == null ? 0 : -Math.Min(Gates.OnceMost, FellHere);
        public int RashBolts => !SeedsAsked || SeedsHeld.Count > 0 ? 0 : Gates.RashBolts;
        int GateBolts => RootBolts + HeartBolts + OnceBolts + RashBolts;
    }

    // The gates in words: the list at the vein, the questions, whoever knows a little, and the page about one's own realm.
    public sealed partial class GameFlow
    {
        string NeedLine(GateNeed n) => T(n.Met ? "ui.need.have" : n.Must ? "ui.need.lack" : "ui.need.could") + Fill(T("ui.need." + n.Id), n.Args);

        /// <summary>First what is missing and where to look, then what is there.</summary>
        string NeedsText(bool how)
        {
            List<GateNeed> all = World.GateNeeds;
            var lines = new List<string>();
            foreach (GateNeed n in all) if (!n.Met && n.Must) lines.Add(NeedLine(n) + (how ? " " + T("ui.need." + n.Id + ".how") : ""));
            foreach (GateNeed n in all) if (n.Met) lines.Add(NeedLine(n));
            foreach (GateNeed n in all) if (!n.Met && !n.Must) lines.Add(NeedLine(n) + (how ? " " + T("ui.need." + n.Id + ".how") : ""));
            return string.Join("\n", lines);
        }

        /// <summary>The first hard thing that is missing, as a hint, or null.</summary>
        string GateHint { get { GateNeed n = World.GateNeeds.Find(x => x.Must && !x.Met && x.Id != "progress" && x.Id != "pages" && x.Id != "lands"); return n == null ? null : Fill(T("ui.need." + n.Id), n.Args) + " " + T("ui.need." + n.Id + ".how"); } }

        /// <summary>One question after another, then the storm.</summary>
        void SitBeforeStorm(string seed)
        {
            World w = World;
            string ask = w.HeartAsk;
            if (ask == null) { Open(GameScreen.Play); w.BreakThrough(seed); return; }
            var list = new List<TalkOption>();
            void Answer(string key, bool yes) => list.Add(new TalkOption { Text = T(key), Pick = () =>
            {
                bool right = w.AnswerHeart(ask, yes);
                Board("ui.heart", T(right ? "ui.heart.right" : "ui.heart.wrong"), new List<TalkOption> { new TalkOption { Text = T(w.HeartAsk == null ? "ui.heart.storm" : "ui.heart.next"), Pick = () => SitBeforeStorm(seed) }, new TalkOption { Text = T("ui.vein.leave"), Pick = () => Open(GameScreen.Play) } });
            } });
            Answer("ui.heart.yes", true);
            Answer("ui.heart.no", false);
            list.Add(new TalkOption { Text = T("ui.vein.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.heart", T(w.HeartWrong > 0 ? "ui.heart.again_bad" : "ui.heart.intro") + "\n\n" + T("ui.heart." + ask), list);
        }

        /// <summary>Asking about the next gate. Placed before everything else somebody might say, because it is rare.</summary>
        void GateOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (topic != null || w.OnRiver || id == VanDao.Core.World.FerrymanId || id == Him || id == Her || !w.CanAskTheWay(id) || list.Count >= MaxOptions) return;
            string trade = w.PersonOf(id).Def.Trade;
            int gate = (int)w.Realm;
            list.Add(new TalkOption { Text = Fill(T("talk.ask.gate"), RealmName(w.Realm + 1)), Pick = () =>
            {
                string how = w.AskTheWay(id);
                string reply = how == "line" ? T("line." + gate + "." + trade) + "\n\n" + Fill(T("ui.gate.heard"), RealmName(w.Realm + 1), w.LinesHeard(w.Realm).Count, w.LinesNeeded) : how == "blank" ? T("talk.gate.blank") : Fill(T("talk." + trade + ".gate_no"), VanDao.Core.World.ShareCoins);
                SetLine(reply);
            } });
        }

        /// <summary>Why this storm is longer or shorter than the one everybody talks about.</summary>
        string BoltsText
        {
            get
            {
                World w = World;
                var parts = new List<string>();
                void Part(string id, int n) { if (n != 0) parts.Add(Fill(T("ui.bolts." + id), n > 0 ? "+" + n : n.ToString(System.Globalization.CultureInfo.InvariantCulture))); }
                Part(w.RootBolts > 0 ? "floating" : "root", w.RootBolts); Part("once", w.OnceBolts); Part("rash", w.RashBolts); Part("heart", w.HeartBolts);
                return T("ui.root." + w.RootLevel) + (parts.Count == 0 ? "" : " " + string.Join(", ", parts) + ".");
            }
        }

        // ---- the page ----

        /// <summary>Early, middle or late in a realm, or full.</summary>
        public string StageName(int progress) => T(progress >= VanDao.Core.World.FullProgress ? "realm.stage.full" : progress >= 67000 ? "realm.stage.late" : progress >= 34000 ? "realm.stage.middle" : "realm.stage.early");
        public string RealmAndStage => RealmName(World.Realm) + (World.CanGrow ? " " + StageName(World.Progress) : "");

        void OpenRealm()
        {
            World w = World;
            if (w.Way == null || w.Paths == null) { Say("ui.realm.none", 2); return; }
            var list = new List<TalkOption>();
            void Turn(string key, Func<string> text) => list.Add(new TalkOption { Text = T(key), Pick = () => { string s = text(); List<TalkOption> same = list; Board("ui.realm", s, same); } });
            if (w.CanGrow) Turn("ui.realm.gate", () => Fill(T("ui.realm.gate_text"), RealmName(w.Realm + 1)) + "\n\n" + NeedsText(true));
            Turn("ui.realm.ways", WaysText);
            Turn("ui.realm.gifts", GiftsText);
            if (w.Gate != null && w.LinesHeard(w.Realm).Count > 0) Turn("ui.realm.lines", () => string.Join("\n\n", w.LinesHeard(w.Realm).ConvertAll(x => T("line." + (int)w.Realm + "." + (text.ContainsKey("line." + (int)w.Realm + "." + x) ? x : "letter")))));
            if (w.Hurts.Count + w.Scars.Count > 0) Turn("ui.hurt.page", BodyText);
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
            string body = RealmAndStage + ". " + (w.CanGrow ? Fill(T("ui.path.progress"), w.Progress / 1000) + " " + T("ui.root." + w.RootLevel) : T("ui.path.summit"));
            if (w.Scarred) body += "\n\n" + Fill(T("ui.realm.scar"), w.ScarDaysLeft, w.Way.Gates.ScarPercent);
            Board("ui.realm", body, list);
        }

        /// <summary>Thousandths as the player reads them: 8, or 3,6.</summary>
        static string Hundredths(int milli) => (milli / 100 / 10m).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        string WaysText()
        {
            World w = World;
            var lines = new List<string>();
            foreach (string way in GatesDef.Ways)
            {
                int grown = w.GrownBy(way);
                lines.Add(T("ui.way." + way) + ": " + (grown == 0 ? T("ui.way.none") : Fill(T(w.IsWornOut(way) ? "ui.way.out" : w.IsSpent(way) ? "ui.way.worn" : "ui.way.some"), Math.Max(1, grown / 1000))));
            }
            return T("ui.way.rule") + "\n\n" + string.Join("\n", lines);
        }

        int SeedWorth(Realm from, string seed)
        {
            GatesDef g = World.Way.Gates;
            if (from == Realm.Foundation) return seed == GatesDef.Pill ? g.PillQi : seed == GatesDef.Breath ? g.BreathBurst : g.IronFadeMs / 1000;
            return seed == GatesDef.Pill ? g.InfantSoul : seed == GatesDef.Sand ? g.SandQi : g.BreathHp;
        }

        string GiftsText()
        {
            World w = World;
            var lines = new List<string>();
            for (Realm r = Realm.Qi; r <= w.Realm; r++)
            {
                string line = RealmName(r) + ": " + T("ui.gift." + r.ToString().ToLowerInvariant());
                if (r > Realm.Qi && w.Seeds[(int)r - 1] is string seed) line += " " + Fill(T("ui.seed." + ((int)r - 1) + "." + seed + ".mark"), SeedWorth(r - 1, seed));
                lines.Add(line);
            }
            if (w.CanGrow) lines.Add(T("ui.gift.next") + " " + RealmName(w.Realm + 1) + ": " + T("ui.gift." + (w.Realm + 1).ToString().ToLowerInvariant() + ".rumour"));
            return string.Join("\n\n", lines);
        }
    }
}
