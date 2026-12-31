using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The house that buys years, the prices everybody pays, and what a small sect costs to keep.</summary>
    public sealed class PathsDef
    {
        public readonly List<Column> Columns = new List<Column>();
        public readonly List<Vec2> Lamps = new List<Vec2>();
        public readonly List<VillagerDef> People = new List<VillagerDef>();
        public Vec2 Vein, StudentSpot;
        public string AbbotId, NoviceId, WandererId, TempleName;

        public int WatchMs, GustFirstMs, GustLastMs, GutterMs, SteadyMs, RelightMs, PassLamps;
        public float LampReach;

        public int StartCoins, StartYears, LeastYears, HaulMin, HaulMax, PageCoins, PageMerit, InnerWatches, YearCoins, RoomCoins, RoomMerit, WatchCoins, LampCoins, LampMerit, LeaveCoins, LeaveYears;
        public int RoomDensity, VeinDensity, SiteDensity, VeinDays, BacklashPercent, BacklashHp, RestHp;
        public int FoundCoins, DepositCoins, PeriodDays, Upkeep, RawIncome, TaughtIncome, RetreatPeriods, StartTrust, PaidTrust, TaughtTrust, UnpaidTrust, WarnTrust;

        public static PathsDef Parse(JsonObject o, CombatTuning tuning, Func<JsonObject, VillagerDef> person)
        {
            var d = new PathsDef();
            Vec2 Point(JsonObject p) => new Vec2(p.Float("x", 0.3f, tuning.Width - 0.3f), p.Float("y", 0.3f, tuning.WaterEdgeY - 0.3f));
            Vec2 Spot(string key) { JsonObject p = o.Object(key); Vec2 v = Point(p); p.Done(); return v; }
            int Ticks(JsonObject p, string key) { int ms = p.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }

            d.TempleName = o.String("templeName");
            d.Vein = Spot("vein");
            d.StudentSpot = Spot("studentSpot");
            int n = 0;
            foreach (object raw in o.List("columns"))
            {
                var p = new JsonObject(raw, o.Where + ".columns[" + n++ + "]");
                d.Columns.Add(new Column { Position = Point(p), Radius = p.Float("radius", 0.2f, 5) });
                p.Done();
            }
            n = 0;
            foreach (object raw in o.List("lamps")) { var p = new JsonObject(raw, o.Where + ".lamps[" + n++ + "]"); d.Lamps.Add(Point(p)); p.Done(); }
            if (d.Lamps.Count < 3) throw new DataException(o.Where + ".lamps: too few to be worth watching");
            n = 0;
            foreach (object raw in o.List("people")) d.People.Add(person(new JsonObject(raw, o.Where + ".people[" + n++ + "]")));
            string Of(string trade) => (d.People.Find(v => v.Trade == trade) ?? throw new DataException(o.Where + ".people: nobody is the " + trade)).Id;
            d.AbbotId = Of("abbot");
            d.NoviceId = Of("novice");
            d.WandererId = Of("wanderer");

            JsonObject w = o.Object("watch");
            d.WatchMs = Ticks(w, "lengthMs");
            d.GustFirstMs = Ticks(w, "firstGustMs");
            d.GustLastMs = Ticks(w, "lastGustMs");
            d.GutterMs = Ticks(w, "gutterMs");
            d.SteadyMs = Ticks(w, "steadyMs");
            d.RelightMs = Ticks(w, "relightMs");
            d.LampReach = w.Float("reach", 0.5f, 5);
            d.PassLamps = w.Int("passLamps", 1, d.Lamps.Count);
            w.Done();

            JsonObject e = o.Object("prices");
            int Price(string key) => e.Int(key, 0, 100000);
            d.StartCoins = Price("startCoins"); d.StartYears = Price("startYears"); d.LeastYears = e.Int("leastYears", 1, 1000);
            d.HaulMin = Price("haulMin"); d.HaulMax = e.Int("haulMax", d.HaulMin, 100000);
            d.PageCoins = Price("pageCoins"); d.PageMerit = Price("pageMerit"); d.InnerWatches = Price("innerWatches");
            d.YearCoins = Price("yearCoins"); d.RoomCoins = Price("roomCoins"); d.RoomMerit = Price("roomMerit"); d.WatchCoins = Price("watchCoins");
            d.LampCoins = Price("lampCoins"); d.LampMerit = Price("lampMerit"); d.LeaveCoins = Price("leaveCoins"); d.LeaveYears = Price("leaveYears");
            e.Done();

            JsonObject q = o.Object("practice");
            d.RoomDensity = q.Int("room", 1, 100); d.VeinDensity = q.Int("vein", 1, 100); d.SiteDensity = q.Int("site", 1, 100);
            d.VeinDays = q.Int("veinDays", 1, 100); d.BacklashPercent = q.Int("backlashPercent", 0, 100); d.BacklashHp = q.Int("backlashHp", 0, 100000); d.RestHp = q.Int("restHpPerDay", 0, 100000);
            q.Done();

            JsonObject s = o.Object("sect");
            d.FoundCoins = s.Int("foundCoins", 0, 100000); d.DepositCoins = s.Int("depositCoins", 1, 100000); d.PeriodDays = s.Int("periodDays", 2, 1000); d.Upkeep = s.Int("upkeep", 0, 100000);
            d.RawIncome = s.Int("rawIncome", 0, 100000); d.TaughtIncome = s.Int("taughtIncome", 0, 100000); d.RetreatPeriods = s.Int("retreatPeriods", 1, 100);
            d.StartTrust = s.Int("startTrust", 1, 100); d.PaidTrust = s.Int("paidTrust", 0, 100); d.TaughtTrust = s.Int("taughtTrust", 0, 100); d.UnpaidTrust = s.Int("unpaidTrust", 0, 100); d.WarnTrust = s.Int("warnTrust", 0, 100);
            s.Done();
            o.Done();
            return d;
        }
    }

    public sealed class LedgerEntry { public int Day, Amount; public string Kind; }

    /// <summary>A sect the player founded. It keeps its id and name whoever leads it.</summary>
    public sealed class Sect
    {
        public const string Id = "faction.player.first";
        public string Name, KindId, Reason, LeaderId;
        public int FoundedDay, Trust, Periods;
        public bool Taught;
        /// <summary>Every coin that came or went. The treasury is nothing but the sum of it.</summary>
        public readonly List<LedgerEntry> Ledger = new List<LedgerEntry>();
        public int Treasury { get { int sum = 0; foreach (LedgerEntry e in Ledger) sum += e.Amount; return sum; } }
    }

    public sealed class TempleLamp { public bool Lit = true; public long GutterFromMs = -1; public bool Guttering => Lit && GutterFromMs >= 0; }

    public enum PeriodResult { Paid, Unpaid, StudentLeft }

    /// <summary>
    /// Days, money and years, and the three ways to belong: to nobody, to a house, to one's own.
    /// Everybody practises by the same formula; the paths differ only in what it takes to get a place, the pages and the time.
    /// </summary>
    public sealed partial class World
    {
        public const int FullPages = 3, FullProgress = 100000;

        /// <summary>Null in a bare fight.</summary>
        public PathsDef Paths { get; private set; }
        /// <summary>Which world this is. Chance is asked by seed, day and matter, so loading again does not change an answer.</summary>
        public string Seed { get => seed; internal set { seed = value; DealWilds(); } }
        string seed = "";
        public readonly List<Villager> TempleFolk = new List<Villager>();

        public int Day { get; internal set; }
        public int Coins { get; internal set; }
        public int Years { get; internal set; }
        public int Progress { get; internal set; }
        public int Pages { get; internal set; }
        public int Merit { get; internal set; }
        public int Watches { get; internal set; }
        public bool Disciple { get; internal set; }
        public bool TrialPassed { get; internal set; }
        public bool RulesRead { get; internal set; }
        public bool GiftTaken { get; internal set; }
        public bool KnowsTemple { get; internal set; }
        public bool KnowsVein { get; internal set; }
        public bool KnowsFounding { get; internal set; }
        public bool HasHerLamp { get; internal set; }
        public bool HerLampGiven { get; internal set; }
        /// <summary>Small things somebody let slip. Each one lets the player ask somebody else about it later.</summary>
        public readonly SortedSet<string> Heard = new SortedSet<string>(StringComparer.Ordinal);
        /// <summary>Who learns from the player, before and after there is a sect.</summary>
        public string StudentId { get; internal set; }
        public Sect Sect { get; internal set; }

        public bool ReadyToAscend => CanGrow && HasNeeds(null);
        public bool LeadsSect => Sect != null && Sect.LeaderId == PlayerId;

        void SettlePaths(PathsDef def)
        {
            Paths = def;
            Coins = def.StartCoins;
            Years = def.StartYears;
            foreach (VillagerDef v in def.People) TempleFolk.Add(new Villager(v));
        }

        public bool IsHere(Villager v) => Place == Place.Reeds || OnRiver ? false : WildFolk.Contains(v) ? IsInWilds(v) : InWilds ? false : TempleFolk.Contains(v) ? (v.Def.Id == StudentId) == AtLanding : AtLanding;

        /// <summary>After a load or a change of heart: a student from the temple lives at the landing.</summary>
        internal void PlaceStudent() { foreach (Villager v in TempleFolk) v.Position = v.Def.Id == StudentId ? Paths.StudentSpot : v.Def.Work; }

        void TickTempleFolk()
        {
            foreach (Villager v in TempleFolk)
            {
                if (!IsHere(v)) continue;
                Vec2 to = PlayerPos - v.Position;
                v.Facing = to.Length <= Tuning.TalkRange ? to.NormalizedOr(v.Facing) : new Vec2(0, -1);
            }
        }

        // ---- time and practice ----

        StableRandom Chance(string matter) => new StableRandom(Seed, matter, Day.ToString(System.Globalization.CultureInfo.InvariantCulture));

        /// <summary>For automatic runs.</summary>
        public void RehearseDays(int days) => PassDays(days);

        internal void PassDays(int days)
        {
            Years = Math.Max(1, Years - ((Day + days) / 360 - Day / 360));
            Day += days;
            if (days > 0) Heard.Remove("guard_spent");
            DaysOfGoods(Day - days, Day);
            DaysOfWilds();
            DaysOfPier();
            DaysOfPlain(Day - days, Day);
            DaysOfCoast(Day - days, Day);
            DaysOfTown(Day - days, Day);
            DaysOfSky(Day - days, Day);
            DaysOfAlchemy(Day - days, Day);
            DaysOfHaul(Day - days, Day);
            DaysOfGreats(Day - days, Day);
            DaysOfFeud(Day - days, Day);
            DaysOfMount(Day - days, Day);
            DaysOfMountShelf(Day - days, Day);
            DaysOfBeasts(days);
            DaysOfFellows(Day - days, Day);
            DaysOfStele();
            DaysOfFame();
            DaysOfHurts(days);
            DaysOfHome();
            PlayerHp = Math.Min(MaxHp, PlayerHp + days * Paths.RestHp);
            QiMilli = MaxQi * 1000;
        }

        /// <summary>The one formula, whoever sits and wherever: how thick the qi is, and how much of the method they hold.</summary>
        int Practise(int density, int days, int percent = 100, string way = "sit")
        {
            percent = percent * LearnPercent / 100;
            if (Way != null) percent = percent * Way.Realms[(int)Realm].PracticePercent / 100;
            return Grow(way, (int)Math.Min(FullProgress * 100L, (long)density * 1000 * days * (1 + Pages) / (1 + FullPages) * percent / 100));
        }

        internal bool Free => Paths != null && PlayerAlive && IsSafePoint;
        public bool CanPractise => Free && CanGrow && Progress < FullProgress;

        public void LearnOfTemple() => KnowsTemple = true;
        public void LearnOfVein() => KnowsVein = true;
        public void LearnOfFounding() => KnowsFounding = true;

        /// <summary>A day of carrying. Returns the wage.</summary>
        public int Haul()
        {
            if (!Free) return 0;
            int wage = Paths.HaulMin + Chance("haul").Next(Paths.HaulMax - Paths.HaulMin + 1);
            if (Heard.Contains("brother_well")) wage += 2; // two people carry more than two loads
            PassDays(1);
            Coins += wage;
            Hauls++;
            return wage;
        }

        public bool AtVein => Paths != null && Place == Place.Reeds && KnowsVein && Vec2.Distance(PlayerPos, Paths.Vein) <= 1.2f;
        public bool CanSitAtVein => AtVein && CanPractise && Sister != SisterState.Fleeing && Sister != SisterState.Coming;

        /// <summary>Open ground, no walls, nobody on guard. Sometimes the qi turns.</summary>
        public bool SitAtVein(out bool backlash)
        {
            backlash = false;
            if (!CanSitAtVein) return false;
            backlash = Chance("vein").Next(100) < Paths.BacklashPercent && !Watched;
            Practise(Paths.VeinDensity, Paths.VeinDays, backlash ? 50 : 100);
            PassDays(Paths.VeinDays);
            if (backlash) PlayerHp = Math.Max(1, PlayerHp - Paths.BacklashHp);
            return true;
        }

        public bool CanUseRoom => CanPractise && (Disciple ? Merit >= Paths.RoomMerit : Coins >= Paths.RoomCoins);
        public void UseRoom()
        {
            if (!CanUseRoom) return;
            if (Disciple) Merit -= Paths.RoomMerit; else Coins -= Paths.RoomCoins;
            Practise(Paths.RoomDensity, 1);
            PassDays(1);
        }

        public bool CanBuyPage => Free && Pages < FullPages && Coins >= Paths.PageCoins;
        public void BuyPage() { if (CanBuyPage) { Coins -= Paths.PageCoins; Pages++; } }

        /// <summary>The house keeps its last page for people who have sat through enough nights.</summary>
        public bool PageIsKeptBack => !Heard.Contains("told_abbot") && Pages == FullPages - 1 && Watches < Paths.InnerWatches;
        public bool CanCopyPage => Free && Disciple && Pages < FullPages && Merit >= Paths.PageMerit && !PageIsKeptBack;
        public void CopyPage() { if (CanCopyPage) { Merit -= Paths.PageMerit; Pages++; } }

        public bool CanSellYear => Free && !TempleRenamed && Years > Paths.LeastYears;
        public void SellYear()
        {
            if (!CanSellYear) return;
            Years--;
            Coins += Paths.YearCoins;
            TempleRemembers("sold_years");
        }

        public void Hear(string what)
        {
            if (Paths == null || !Heard.Add(what)) return;
            if (what == "told_abbot") TempleRemembers(what);
        }

        void TempleRemembers(string kind)
        {
            Villager abbot = PersonOf(Paths.AbbotId);
            Remember(abbot.Memories, Paths.AbbotId, kind, "saw", PlayerId, PlayerId);
        }

        // ---- the night watch ----

        public readonly List<TempleLamp> TempleLamps = new List<TempleLamp>();
        public bool Watching { get; private set; }
        public long WatchFromMs { get; private set; }
        public int LampsLit { get { int n = 0; foreach (TempleLamp l in TempleLamps) if (l.Lit) n++; return n; } }
        public int WatchLeftMs => Watching ? (int)(WatchFromMs + Paths.WatchMs - TimeMs) : 0;
        /// <summary>The lamp in the player's hands, or -1.</summary>
        public int TendingLamp { get; private set; } = -1;
        public int TendingLampMs { get; private set; }
        long nextGustMs;
        int gust;

        public bool CanWatch => Free && Place == Place.Temple && (Disciple || RulesRead && !TrialPassed && !LeadsSect);

        public void StartWatch()
        {
            if (!CanWatch) return;
            TempleLamps.Clear();
            for (int i = 0; i < Paths.Lamps.Count; i++) TempleLamps.Add(new TempleLamp());
            Watching = true;
            WatchFromMs = TimeMs;
            nextGustMs = TimeMs + Paths.GustFirstMs;
            gust = 0;
            buffered = Command.None;
            Emit(EventKind.WatchStarted, PlayerPos);
        }

        /// <summary>The nearest lamp that needs a hand, within reach, or -1.</summary>
        public int LampInNeed
        {
            get
            {
                if (!Watching || Place != Place.Temple) return -1;
                int best = -1;
                float near = Paths.LampReach;
                for (int i = 0; i < TempleLamps.Count; i++)
                {
                    float d = Vec2.Distance(PlayerPos, Paths.Lamps[i]);
                    if ((TempleLamps[i].Guttering || !TempleLamps[i].Lit) && d <= near) { near = d; best = i; }
                }
                return best;
            }
        }

        bool TryTendTempleLamp()
        {
            int i = LampInNeed;
            if (i < 0) return false;
            TendingLamp = i;
            TendingLampMs = Quicker(TempleLamps[i].Lit ? Paths.SteadyMs : Paths.RelightMs);
            PlayerFacing = (Paths.Lamps[i] - PlayerPos).NormalizedOr(PlayerFacing);
            Begin(PlayerAction.TendLamp);
            Emit(EventKind.LampTendStarted, Paths.Lamps[i], 0, PlayerId);
            return true;
        }

        void FinishTempleLamp()
        {
            TempleLamp l = TempleLamps[TendingLamp];
            l.Lit = true;
            l.GutterFromMs = -1;
            Emit(EventKind.TempleLampLit, Paths.Lamps[TendingLamp], TendingLamp);
            TendingLamp = -1;
        }

        void TickWatch()
        {
            if (!Watching) return;
            if (TimeMs >= nextGustMs)
            {
                var calm = new List<int>();
                for (int i = 0; i < TempleLamps.Count; i++) if (TempleLamps[i].Lit && !TempleLamps[i].Guttering) calm.Add(i);
                if (calm.Count > 0)
                {
                    int i = calm[Chance("gust." + gust).Next(calm.Count)];
                    TempleLamps[i].GutterFromMs = TimeMs;
                    Emit(EventKind.TempleLampGutters, Paths.Lamps[i], i);
                }
                gust++;
                // The wind rises towards morning.
                long gone = TimeMs - WatchFromMs;
                nextGustMs = TimeMs + Math.Max(TickMs, Paths.GustFirstMs + (Paths.GustLastMs - Paths.GustFirstMs) * gone / Paths.WatchMs);
            }
            for (int i = 0; i < TempleLamps.Count; i++)
            {
                TempleLamp l = TempleLamps[i];
                if (l.Guttering && Shelled && Vec2.Distance(Paths.Lamps[i], PlayerPos) <= Way.ShellReach) { l.GutterFromMs += TickMs; continue; } // no wind gets past the circuit
                if (!l.Guttering || TimeMs - l.GutterFromMs < Paths.GutterMs || i == TendingLamp && Action == PlayerAction.TendLamp) continue;
                l.Lit = false;
                l.GutterFromMs = -1;
                Emit(EventKind.TempleLampOut, Paths.Lamps[i], i);
            }
            if (TimeMs - WatchFromMs >= Paths.WatchMs) EndWatch(LampsLit);
        }

        internal void EndWatch(int lit)
        {
            Watching = false;
            TendingLamp = -1;
            if (Action == PlayerAction.TendLamp) Begin(PlayerAction.None);
            PassDays(1);
            if (Disciple) { Merit += lit; Coins += Paths.WatchCoins; Watches++; }
            else if (lit >= Paths.PassLamps) TrialPassed = true;
            Emit(EventKind.WatchEnded, PlayerPos, lit, Disciple ? "duty" : TrialPassed ? "passed" : "failed");
        }

        // ---- belonging to the house ----

        public void ReadRules() { if (Free) RulesRead = true; }
        public bool CanJoin => Free && RulesRead && TrialPassed && !Disciple && !LeadsSect && (StudentId == null || Sect != null);

        public void Join()
        {
            if (!CanJoin) return;
            Disciple = true;
            if (!GiftTaken) { GiftTaken = true; if (Pages < FullPages) Pages++; } // a first page is given once, not once per joining
            LendRobe();
            TempleRemembers("joined");
        }

        public bool CanLeave(bool withYears) => Free && Disciple && (withYears ? !TempleRenamed && Years - Paths.LeaveYears >= Paths.LeastYears : Coins >= Paths.LeaveCoins);

        /// <summary>What was learned stays learned. Merit is the house's own money and stays with the house.</summary>
        public void Leave(bool withYears)
        {
            if (!CanLeave(withYears)) return;
            if (withYears) Years -= Paths.LeaveYears; else Coins -= Paths.LeaveCoins;
            Disciple = false;
            Merit = 0;
            ReturnRobe();
            TempleRemembers("left");
        }

        /// <summary>Her years are still burning on a shelf. The house sells everything, this too.</summary>
        public bool KnowsHerLamp => Paths != null && Sister >= SisterState.Met && Sister != SisterState.Gone && Sister != SisterState.Leaving && !HasHerLamp && !HerLampGiven;
        public bool CanRedeemLamp => Free && KnowsHerLamp && (Disciple ? Merit >= Paths.LampMerit : Coins >= Paths.LampCoins);
        public void RedeemLamp()
        {
            if (!CanRedeemLamp) return;
            if (Disciple) Merit -= Paths.LampMerit; else Coins -= Paths.LampCoins;
            HasHerLamp = true;
            TempleRemembers("redeemed_lamp");
        }

        public void GiveHerLamp()
        {
            if (!HasHerLamp) return;
            HasHerLamp = false;
            HerLampGiven = true;
            Remember(SisterBody.Memories, SisterId, "given_lamp", "saw", PlayerId, PlayerId);
        }

        // ---- a house of one's own ----

        public bool CanTakeStudent => Free && KnowsFounding && Pages >= FullPages && !Disciple && StudentId == null && (Sect == null || LeadsSect);
        /// <summary>Nobody follows a person they saw strike a turned back, or one who let them go hungry.</summary>
        public bool WouldFollow(string id) => !Shuns(id) && !PersonOf(id).Memories.Exists(m => (m.Kind == "saw_struck_unready" || m.Kind == "tale_saw_struck_unready" || m.Kind == "went_unpaid") && m.SubjectId == PlayerId);

        public bool TakeStudent(string id)
        {
            if (!CanTakeStudent || !WouldFollow(id)) return false;
            StudentId = id;
            PlaceStudent();
            if (Sect != null) { Sect.Trust = Paths.StartTrust; Sect.Taught = false; }
            return true;
        }

        public void ReleaseStudent() { if (Free && StudentId != null && Sect == null) { StudentId = null; PlaceStudent(); } }

        public bool CanFound => Free && AtLanding && Sect == null && StudentId != null && !Disciple && Pages >= FullPages && Coins >= Paths.FoundCoins;

        public void Found(string name, string kindId, string reason)
        {
            if (!CanFound) return;
            Sect = new Sect { Name = NameText.Clean(name), KindId = kindId, Reason = reason, LeaderId = PlayerId, FoundedDay = Day, Trust = Paths.StartTrust };
            Coins -= Paths.FoundCoins;
            Book("founding", Paths.FoundCoins);
        }

        void Book(string kind, int amount) => Sect.Ledger.Add(new LedgerEntry { Day = Day, Kind = kind, Amount = amount });
        bool Runs => Free && LeadsSect && StudentId != null;

        public bool CanTeach => Runs && !Sect.Taught;
        public void Teach() { if (CanTeach) { PassDays(1); Sect.Taught = true; Learn("teach", Gates?.SectGain ?? 0); Sect.Trust = Math.Min(100, Sect.Trust + Paths.TaughtTrust); } }

        public bool CanDeposit => Runs && Coins >= Paths.DepositCoins;
        public void Deposit() { if (CanDeposit) { Coins -= Paths.DepositCoins; Book("deposit", Paths.DepositCoins); } }

        /// <summary>What the student brings in, then what the house eats. An unpaid period is remembered.</summary>
        PeriodResult Settle(int sittingDays)
        {
            Practise(Paths.SiteDensity, sittingDays);
            PassDays(Paths.PeriodDays);
            Sect.Periods++;
            Book("income", Sect.Taught ? Paths.TaughtIncome : Paths.RawIncome);
            if (Sect.Treasury >= Paths.Upkeep)
            {
                Book("upkeep", -Paths.Upkeep);
                Sect.Trust = Math.Min(100, Sect.Trust + Paths.PaidTrust);
                return PeriodResult.Paid;
            }
            if (Sect.Treasury > 0) Book("upkeep_part", -Sect.Treasury);
            Sect.Trust = Math.Max(0, Sect.Trust - Paths.UnpaidTrust);
            if (Sect.Trust > 0) return PeriodResult.Unpaid;
            Remember(PersonOf(StudentId).Memories, StudentId, "went_unpaid", "saw", PlayerId, PlayerId);
            StudentId = null;
            Sect.Taught = false;
            PlaceStudent();
            return PeriodResult.StudentLeft;
        }

        public bool CanRunPeriod => Runs;
        /// <summary>Half the time goes to the house, half to one's own practice.</summary>
        public PeriodResult RunPeriod() => CanRunPeriod ? Settle(Paths.PeriodDays / 2) : PeriodResult.Unpaid;

        public bool CanRetreat => Runs && CanGrow && Sect.Taught && Sect.Periods > 0 && Progress < FullProgress;
        /// <summary>The student holds the keys. Trouble worth waking for ends the retreat early.</summary>
        public PeriodResult Retreat(out int days)
        {
            days = 0;
            PeriodResult r = PeriodResult.Paid;
            if (!CanRetreat) return PeriodResult.Unpaid;
            for (int i = 0; i < Paths.RetreatPeriods && r == PeriodResult.Paid && Progress < FullProgress; i++) { r = Settle(Paths.PeriodDays); days += Paths.PeriodDays; }
            return r;
        }

        /// <summary>The sect goes on under the student. The player stays its founder and is free to go anywhere.</summary>
        public void HandOver() { if (Runs && Sect.Taught) Sect.LeaderId = StudentId; }
    }
}
