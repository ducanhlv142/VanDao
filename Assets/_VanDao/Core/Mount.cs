using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    public enum PupilState { Unseen, /* at the gate, asking */ Waiting, Home, Errand, /* somewhere down there, and not coming back alone */ Stuck, /* turned away, or gone by themselves; they come back once */ Away }
    public enum PupilJob { Rest, Field, Gate, Books, Herbs }
    public enum ClimberKind { Thief, Brute, Torch }
    public enum WardStone { None, Root, Thunder, Mirror }
    /// <summary>How one lesson is going: the ring closes, the thrust is locked, the thrust has come.</summary>
    public enum BeatPhase { Rest, Aim, Lock, Struck }

    /// <summary>Somebody who may one day come up the steps. How they move is who they are.</summary>
    public sealed class PupilDef
    {
        public VillagerDef Person;
        public int WarnMs, GapMs, FeintPercent, SecondMs;
        public float Reach, Wide, Lead;
        public string Id => Person.Id;
        /// <summary>For keys of text and pictures: "ox", "storm", "pot", "exam", "quiet".</summary>
        public string Key => Person.Trade.Substring(6);
    }

    public sealed class Pupil
    {
        public PupilDef Def;
        public PupilState State;
        public PupilJob Job;
        public int Skill, Trust, Since = -1, LessonDay = -1, ErrandDay = -1;
        public Place ErrandTo;
        /// <summary>The landmark down there where something went wrong, or null.</summary>
        public string ErrandAt;
        public int Stage => Skill >= 7 ? 2 : Skill >= 3 ? 1 : 0;

        // where they walk; a save puts them where they belong
        public Vec2 Position, Facing = new Vec2(0, -1);
        public bool Moving;
        internal readonly List<Vec2> Way = new List<Vec2>();
        internal Vec2 Goal;
        internal bool Placed;
        /// <summary>In a night on the mountain: when this one can strike again.</summary>
        public long ReadyMs, StruckMs = -100000;
    }

    /// <summary>A mountain with steps cut into it, and a gate that nobody has gone through for thirty-one years.</summary>
    public sealed class MountDef : LandDef
    {
        public const string Gate = "mgate", Spring = "mspring", Field = "mfield", Yard = "myard", Rooms = "mrooms", Books = "mbooks", Hall = "mhall", Bell = "mbell", Shrine = "mshrine";
        public const string Mender = "stepmender", Cook = "mountaincook";
        public override Place Place => Place.Mount;
        public override string Hub => Gate;
        public override Place EntryFrom => Place.Plain;
        public readonly List<PupilDef> Pupils = new List<PupilDef>();
        /// <summary>How far up each wall of rock runs, 0 to 1, and how it is laid.</summary>
        public readonly List<float> Walls = new List<float>();
        public float WallApart, WallRadius, WallGap, WallWave;
        public int RaiseCoins, FirstDays, ArriveDays, RiceStart, RiceMost, FieldRice, RiceCoins, RiceBag, InsightMost, HerbDays, HerbMost, TrustStart, GrowDays;
        public int Beats, BeatsPass, LockMs, StageWarnPercent, LessonInsight;
        public int ErrandDays, StuckDays, TroublePercent, ErrandCoins;
        public int RaidDays, RaidWaitDays, RaidPupils, Climbers, MoreClimbers, MostClimbers, ClimbGapMs, RaidAllowed, RaidCoins, Stones, HoldMs, PupilReadyMs, PupilSkillMs, SlamMs, SlamDamage, RootPercent, ThunderMs, MirrorMs, MirrorBackMs, BellMs;
        public float ThiefSpeed, BruteSpeed, TorchSpeed, StoneReach, PupilReach, SlamReach, PupilSpeed;
        public int RestHp;

        public static MountDef Parse(JsonObject o, CombatTuning tuning, Func<JsonObject, VillagerDef> person)
        {
            var d = new MountDef();
            d.ReadLand(o, tuning, person, new[] { Gate, Spring, Field, Yard, Rooms, Books, Hall, Bell, Shrine }, new[] { Mender, Cook });
            int Ticks(JsonObject p, string key) { int ms = p.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            JsonObject t = o.Object("walls");
            foreach (object raw in t.List("at")) d.Walls.Add(raw is double at && at > 0 && at < 1 ? (float)at : throw new DataException(t.Where + ".at: must be between 0 and 1"));
            d.WallApart = t.Float("apart", 0.5f, 4); d.WallRadius = t.Float("radius", 0.3f, 3); d.WallGap = t.Float("gap", 1, 6); d.WallWave = t.Float("wave", 0, 4);
            if (d.WallApart > d.WallRadius * 2) throw new DataException(t.Where + ".apart: anybody could walk through");
            t.Done();
            int n = 0;
            foreach (object raw in o.List("pupils"))
            {
                var p = new JsonObject(raw, o.Where + ".pupils[" + n++ + "]");
                var x = new PupilDef { Person = person(p.Object("person")), WarnMs = Ticks(p, "warnMs"), GapMs = Ticks(p, "gapMs"), FeintPercent = p.Int("feintPercent", 0, 90), SecondMs = p.Int("secondMs", 0, 2000), Reach = p.Float("reach", 1, 6), Wide = p.Float("wide", 0.1f, 2), Lead = p.Float("lead", 0, 1) };
                if (!x.Person.Trade.StartsWith("pupil_", StringComparison.Ordinal) || d.Pupils.Exists(q => q.Key == x.Key)) throw new DataException(p.Where + ".person.trade: must be pupil_ and something new");
                if (x.SecondMs % World.TickMs != 0) throw new DataException(p.Where + ".secondMs: must be a multiple of " + World.TickMs + " ms");
                p.Done();
                d.Pupils.Add(x);
            }
            if (d.Pupils.Count == 0 || d.Pupils.Count > World.PupilSpots.Length) throw new DataException(o.Where + ".pupils: 1 to " + World.PupilSpots.Length);
            t = o.Object("lesson");
            d.Beats = t.Int("beats", 1, 20); d.BeatsPass = t.Int("pass", 1, d.Beats); d.LockMs = Ticks(t, "lockMs"); d.StageWarnPercent = t.Int("stageWarnPercent", 50, 100); d.LessonInsight = t.Int("insight", 1, 100);
            foreach (PupilDef x in d.Pupils) if (x.WarnMs * d.StageWarnPercent / 100 * d.StageWarnPercent / 100 <= d.LockMs) throw new DataException(t.Where + ".lockMs: longer than the whole thrust of " + x.Key);
            t.Done();
            t = o.Object("night");
            d.RaidDays = t.Int("everyDays", 1, 1000); d.RaidWaitDays = t.Int("waitDays", 1, 1000); d.RaidPupils = t.Int("pupils", 1, d.Pupils.Count); d.Climbers = t.Int("climbers", 1, 60); d.MoreClimbers = t.Int("more", 0, 20); d.MostClimbers = t.Int("most", d.Climbers, 60); d.ClimbGapMs = Ticks(t, "gapMs"); d.RaidAllowed = t.Int("allowed", 0, 60); d.RaidCoins = t.Int("coins", 0, 1000);
            d.Stones = t.Int("stones", 0, World.StoneSpots); d.StoneReach = t.Float("stoneReach", 0.5f, 6); d.RootPercent = t.Int("rootPercent", 1, 100); d.ThunderMs = Ticks(t, "thunderMs"); d.MirrorMs = Ticks(t, "mirrorMs"); d.MirrorBackMs = Ticks(t, "mirrorBackMs");
            d.PupilReach = t.Float("pupilReach", 0.5f, 6); d.PupilReadyMs = Ticks(t, "pupilReadyMs"); d.PupilSkillMs = Ticks(t, "pupilSkillMs"); d.HoldMs = Ticks(t, "holdMs");
            if (d.PupilReadyMs <= d.PupilSkillMs * World.SkillMost) throw new DataException(t.Where + ".pupilSkillMs: they would never stop");
            d.ThiefSpeed = t.Float("thief", 0.5f, 10); d.BruteSpeed = t.Float("brute", 0.5f, 10); d.TorchSpeed = t.Float("torch", 0.5f, 10); d.SlamReach = t.Float("slamReach", 0.5f, 5); d.SlamMs = Ticks(t, "slamMs"); d.SlamDamage = t.Int("slamDamage", 0, 1000); d.BellMs = Ticks(t, "bellMs");
            t.Done();
            JsonObject m = o.Object("numbers");
            d.ReadPace(m);
            d.RaiseCoins = N(m, "raiseCoins"); d.FirstDays = N(m, "firstDays", 1); d.ArriveDays = N(m, "arriveDays", 1); d.RiceStart = N(m, "riceStart"); d.RiceMost = N(m, "riceMost", 1); d.FieldRice = N(m, "fieldRice"); d.RiceCoins = N(m, "riceCoins"); d.RiceBag = N(m, "riceBag", 1);
            d.InsightMost = N(m, "insightMost"); d.HerbDays = N(m, "herbDays", 1); d.HerbMost = N(m, "herbMost"); d.TrustStart = m.Int("trustStart", 1, World.TrustMost); d.GrowDays = N(m, "growDays", 1);
            d.ErrandDays = N(m, "errandDays", 1); d.StuckDays = N(m, "stuckDays", 1); d.TroublePercent = m.Int("troublePercent", 0, 100); d.ErrandCoins = N(m, "errandCoins"); d.PupilSpeed = m.Float("pupilSpeed", 0.5f, 10); d.RestHp = N(m, "restHp");
            m.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>One of those who climb at night. They want what is left of the old house, not anybody's life.</summary>
    public sealed class Climber
    {
        public ClimberKind Kind;
        public int Who, Hits;
        /// <summary>Which of the ways up.</summary>
        public int Way;
        /// <summary>How far along the steps.</summary>
        public float Along;
        public Vec2 Position, Facing = new Vec2(0, 1);
        public long HeldUntilMs, BackUntilMs, SlamAtMs = -1, HurtMs = -100000, NextSlamMs, MirrorReadyMs;
        public bool Leaving, Gone, Through;
        internal long struckMs = -100000;
    }

    /// <summary>The gate, the five who come up to it, the lessons, and the nights somebody else comes up.</summary>
    public sealed partial class World
    {
        public const int SkillMost = 9, TrustMost = 10, StoneSpots = 6;
        /// <summary>Where each of them stands at a landmark, so that no two stand on each other.</summary>
        public static readonly Vec2[] PupilSpots = { new Vec2(-2.7f, -0.7f), new Vec2(2.7f, -0.7f), new Vec2(-1.5f, -1.9f), new Vec2(1.5f, -1.9f), new Vec2(0, -2.8f) };
        public const string NightBand = "head.nightwatch", HouseRobe = "robe.sonmon", ReturnShoes = "feet.thirtysix", MasterBelt = "belt.oldmaster", StonePestle = "weapon.pestle";

        public MountDef Mount => Wilds?.Mount;
        public bool AtMount => Place == Place.Mount;
        public readonly List<Pupil> Pupils = new List<Pupil>();
        public Pupil PupilOf(string id) => Pupils.Find(p => p.Def.Id == id);
        public bool IsPupil(string id) => PupilOf(id) != null;
        public List<Pupil> PupilsHome => Pupils.FindAll(p => p.State == PupilState.Home);
        public int Rice { get; internal set; }
        public int Insights { get; internal set; }
        public int HerbShelf { get; internal set; }
        /// <summary>The day the gate went up again, the day the next one comes, and the day somebody comes at night. -1 while there is none.</summary>
        public int RaisedDay { get; internal set; } = -1;
        public int NextPupilDay { get; internal set; } = -1;
        public int NextRaidDay { get; internal set; } = -1;
        public int NightsHeld { get; internal set; }
        public int NightsLost { get; internal set; }
        public readonly WardStone[] Stones = new WardStone[StoneSpots];
        public bool GateRaised => RaisedDay >= 0;

        void SettleMount()
        {
            Pupils.Clear();
            if (Mount == null) return;
            foreach (PupilDef d in Mount.Pupils) Pupils.Add(new Pupil { Def = d });
        }

        /// <summary>Everything the mountain remembers, forgotten. A new world starts here.</summary>
        void ResetMount()
        {
            QuietMount();
            foreach (Pupil p in Pupils) { p.State = PupilState.Unseen; p.Job = PupilJob.Rest; p.Skill = p.Trust = 0; p.Since = p.LessonDay = p.ErrandDay = -1; p.ErrandAt = null; p.Placed = false; }
            Array.Clear(Stones, 0, Stones.Length);
            Rice = Insights = HerbShelf = NightsHeld = NightsLost = 0;
            RaisedDay = NextPupilDay = NextRaidDay = -1;
        }

        void QuietMount() { Lesson = null; NightOn = false; Climbing.Clear(); }

        // ---- the way up ----

        (PlainMap land, Vec2 at) stair;
        /// <summary>Where the old steps begin, at the left edge of the fields. Found apart and after everything else, so nothing in an older world moves.</summary>
        public Vec2 StairAt
        {
            get
            {
                PlainMap m = PlainLand;
                if (ReferenceEquals(stair.land, m)) return stair.at;
                WildMap g = m.Ground;
                var floor = new Vec2(Plain.Width, Plain.Height);
                var r = new StableRandom(Seed, "plain", "stair");
                HerbMap herbs = Alchemy == null ? null : HerbsOf(Place.Plain);
                var busy = new List<(Vec2 at, float far)> { (UpdraftAt, 5) };
                foreach (Vec2 p in g.Gates.Values) busy.Add((p, 5));
                foreach (LandmarkDef l in Plain.Landmarks) busy.Add((g.Points[l.Id], l.Clear + 1.5f));
                foreach (Vec2 p in g.Nooks) busy.Add((p, 3));
                foreach (var l in m.Lairs) busy.Add((l.at, 7));
                if (Veins != null) foreach (Vec2 p in VeinOf(Place.Plain).Eyes) busy.Add((p, 4));
                if (herbs != null) { busy.Add((herbs.Furnace, 4)); foreach (var b in herbs.Beds) busy.Add((b.at, 3)); }
                if (Carting != null) busy.Add((CampAt, 6));
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.99, Math.Max(0, i - 100)); // whatever is asked for, it ends
                    var at = new Vec2(1.2f + r.Cm(2.6f + Math.Min(20, i / 60)), (float)(floor.Y * 0.1f) + r.Cm((float)(floor.Y * 0.8f)));
                    if (busy.Exists(b => Vec2.Distance(b.at, at) < b.far * slack) || g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 1.1f * slack)) continue;
                    if (!g.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                    stair = (m, at);
                    return at;
                }
            }
        }
        public void ClimbStair() { if (Free && AtPlain && Reaches("stair")) ComeTo(Place.Mount); }

        // ---- the gate ----

        /// <summary>Returns why not, or null.</summary>
        public string WhyNotRaise => GateRaised ? "done" : !HasCircuit ? "realm" : Disciple ? "house" : Coins < Mount.RaiseCoins ? "poor" : null;
        public bool CanRaise => Free && Reaches(MountDef.Hall) && WhyNotRaise == null;
        public void RaiseGate()
        {
            if (!CanRaise) return;
            Coins -= Mount.RaiseCoins;
            RaisedDay = Day;
            NextPupilDay = Day + Mount.FirstDays;
            Rice = Mount.RiceStart;
            TickWildFolk();
        }

        /// <summary>Who comes when. Another order in every world.</summary>
        internal List<Pupil> PupilOrder()
        {
            var left = new List<Pupil>(Pupils);
            var order = new List<Pupil>();
            var r = new StableRandom(Seed, "mount", "pupils");
            while (left.Count > 0) { int i = r.Next(left.Count); order.Add(left[i]); left.RemoveAt(i); }
            return order;
        }

        /// <summary>The one who stands at the gate and asks, or null.</summary>
        public Pupil AtGate => Pupils.Find(p => p.State == PupilState.Waiting);
        void CallNext()
        {
            if (!GateRaised || NextPupilDay < 0 || Day < NextPupilDay || AtGate != null) return;
            List<Pupil> order = PupilOrder();
            Pupil next = order.Find(p => p.State == PupilState.Unseen) ?? order.Find(p => p.State == PupilState.Away);
            if (next == null) { NextPupilDay = -1; return; }
            next.State = PupilState.Waiting;
            next.Placed = false;
            NextPupilDay = -1;
        }

        public bool CanTakeIn(string id) => Free && AtMount && PupilOf(id)?.State == PupilState.Waiting;
        public void TakeIn(string id, bool yes)
        {
            if (!CanTakeIn(id)) return;
            Pupil p = PupilOf(id);
            p.State = yes ? PupilState.Home : PupilState.Away;
            if (yes)
            {
                p.Job = PupilJob.Rest;
                p.Trust = Mount.TrustStart;
                if (p.Since < 0) p.Since = Day;
                if (NextRaidDay < 0 && PupilsHome.Count >= Mount.RaidPupils) NextRaidDay = Day + Mount.RaidDays;
            }
            if (Pupils.Exists(x => x.State == PupilState.Unseen || x.State == PupilState.Away)) NextPupilDay = Day + Mount.ArriveDays;
        }

        public bool CanSetJob(string id) => Free && AtMount && PupilOf(id)?.State == PupilState.Home;
        public void SetJob(string id, PupilJob job) { if (CanSetJob(id)) { PupilOf(id).Job = job; TickWildFolk(); } }

        static string PostFor(PupilJob job) => job == PupilJob.Field ? MountDef.Field : job == PupilJob.Gate ? MountDef.Gate : job == PupilJob.Books ? MountDef.Books : job == PupilJob.Herbs ? MountDef.Spring : MountDef.Rooms;

        // ---- days ----

        /// <summary>What happened while days went by, told when somebody is there to hear it: a key and up to two things to fill in.</summary>
        public readonly List<(string key, string who, string what)> MountNews = new List<(string, string, string)>();
        void Tell(string key, string who = null, string what = null) { if (MountNews.Count < 12) MountNews.Add((key, who, what)); }

        void DaysOfMount(int from, int to)
        {
            if (Mount == null || !GateRaised || sitting) return;
            if (to - from >= Mount.GrowDays) { MountAlone(from, to); return; }
            for (int day = from + 1; day <= to; day++)
            {
                int hungry = 0;
                foreach (Pupil p in Pupils)
                {
                    if (p.State == PupilState.Home)
                    {
                        if (p.Job == PupilJob.Field) Rice = Math.Min(Mount.RiceMost, Rice + Mount.FieldRice + p.Stage);
                        else if (p.Job == PupilJob.Books) Insights = Math.Min(Mount.InsightMost, Insights + 1);
                        else if (p.Job == PupilJob.Herbs && day % Mount.HerbDays == 0) HerbShelf = Math.Min(Mount.HerbMost, HerbShelf + 1);
                        else if (p.Job == PupilJob.Rest && Rice > 0 && day % 2 == 0 && p.Trust < Mount.TrustStart + 1) p.Trust++;
                    }
                    else if (p.State == PupilState.Errand && day >= p.ErrandDay) ComeBack(p, day);
                    else if (p.State == PupilState.Stuck && day >= p.ErrandDay + Mount.StuckDays) { p.State = PupilState.Home; p.ErrandAt = null; p.Placed = false; Trusts(p, -3); Tell("alone", p.Def.Id); }
                }
                foreach (Pupil p in Pupils)
                {
                    if (p.State != PupilState.Home) continue;
                    if (Rice > 0) { Rice--; continue; }
                    hungry++;
                    Trusts(p, -1);
                    if (p.Trust > 0) continue;
                    p.State = PupilState.Away;
                    Tell("left", p.Def.Id);
                    if (NextPupilDay < 0) NextPupilDay = day + Mount.ArriveDays * 2;
                }
                if (hungry > 0 && day == to) Tell("hungry");
                if (NextRaidDay >= 0 && day >= NextRaidDay + Mount.RaidWaitDays) NightWithout(day);
            }
            CallNext();
        }

        /// <summary>Nobody waits thirty years for a meal. Whoever is left alone long enough learns to look after the house.</summary>
        void MountAlone(int from, int to)
        {
            if (Mount == null || !GateRaised) return;
            int years = (to - from) / Mount.GrowDays;
            foreach (Pupil p in Pupils)
            {
                if ((p.State == PupilState.Errand || p.State == PupilState.Stuck) && to >= p.ErrandDay) { p.State = PupilState.Home; p.ErrandAt = null; }
                if (p.State == PupilState.Home) { p.Skill = Math.Min(SkillMost, p.Skill + years); p.Placed = false; }
            }
            Rice = Math.Max(Rice, Mount.RiceStart);
            if (NextRaidDay >= 0) NextRaidDay = Math.Max(NextRaidDay, to + Mount.RaidDays);
            if (years > 0) Tell("grown");
            CallNext();
        }

        void Trusts(Pupil p, int more) => p.Trust = Math.Max(0, Math.Min(TrustMost, p.Trust + more));

        // ---- errands down the mountain ----

        static readonly Place[] ErrandLands = { Place.Plain, Place.Coast, Place.Town };
        public bool CanSend(string id) => CanSetJob(id) && !RaidDue;
        public void Send(string id, Place to)
        {
            if (!CanSend(id) || Array.IndexOf(ErrandLands, to) < 0) return;
            Pupil p = PupilOf(id);
            p.State = PupilState.Errand;
            p.ErrandTo = to;
            p.ErrandAt = null;
            p.ErrandDay = Day + Mount.ErrandDays;
            TickWildFolk();
        }

        void ComeBack(Pupil p, int day)
        {
            LandDef land = StateOf(p.ErrandTo).Def;
            // The first trip goes well, or nobody would ever send anybody. After that it depends on who went.
            bool been = Heard.Contains("sent." + p.Def.Key);
            Heard.Add("sent." + p.Def.Key);
            if (been && p.ErrandTo != Place.Town && Fate("errand." + p.Def.Key + "." + day, 100) < Mount.TroublePercent - 3 * p.Skill)
            {
                List<LandmarkDef> dry = land.Landmarks.FindAll(l => l.Id != land.Hub && l.Id != PlainDef.Sluice && (l.Rise == null || l.Rise >= 1.1f));
                p.State = PupilState.Stuck;
                p.ErrandAt = dry[Fate("stuck." + p.Def.Key + "." + day, dry.Count)].Id;
                Heard.Add("told." + p.ErrandAt);
                p.Placed = false;
                Tell("stuck", p.Def.Id, p.ErrandAt);
                return;
            }
            p.State = PupilState.Home;
            p.Placed = false;
            LandmarkDef news = land.Landmarks.Find(l => !HasSeen(l.Id) && !Heard.Contains("told." + l.Id));
            Coins += Mount.ErrandCoins + p.Stage * 2 + (news == null ? Mount.ErrandCoins : 0);
            Trusts(p, 1);
            if (news != null) Heard.Add("told." + news.Id);
            Tell(news != null ? "news" : "coins", p.Def.Id, news?.Id);
        }

        public bool CanFetch(string id) => Free && PupilOf(id) is Pupil p && p.State == PupilState.Stuck && Place == p.ErrandTo;
        public void Fetch(string id)
        {
            if (!CanFetch(id)) return;
            Pupil p = PupilOf(id);
            p.State = PupilState.Home;
            p.ErrandAt = null;
            p.Placed = false;
            Trusts(p, 3);
            p.Skill = Math.Min(SkillMost, p.Skill + 1);
            Heard.Add("fetched." + p.Def.Key);
        }

        // ---- the house ----

        public bool CanBuyRice => Free && AtMount && GateRaised && Coins >= Mount.RiceCoins && Rice < Mount.RiceMost;
        public void BuyRice() { if (CanBuyRice) { Coins -= Mount.RiceCoins; Rice = Math.Min(Mount.RiceMost, Rice + Mount.RiceBag); } }
        public bool CanRestAtRooms => Free && Reaches(MountDef.Rooms);
        public void RestAtRooms() { if (CanRestAtRooms) { PassDays(1); PlayerHp = Math.Min(MaxHp, PlayerHp + Mount.RestHp); QiMilli = MaxQi * 1000; } }
        public bool CanTakeHerbs => Free && Reaches(MountDef.Spring) && HerbShelf > 0 && Goods != null;
        public int TakeHerbs() { if (!CanTakeHerbs) return 0; int n = HerbShelf; for (; HerbShelf > 0; HerbShelf--) Gain("heal.powder", "found", null); return n; }
        public bool AllGrown => Pupils.Count > 0 && Pupils.TrueForAll(p => p.Stage == 2);
        public bool CanTakeRobe => Free && Reaches(MountDef.Hall) && AllGrown && Goods != null && !Heard.Contains("robe_given");
        public void TakeRobe() { if (CanTakeRobe && Heard.Add("robe_given")) Gain(HouseRobe, "given", null); }

        void DaysOfMountShelf(int from, int to)
        {
            if (Mount == null || Goods == null || to / 4 == from / 4) return;
            SpotState shelf = SpotOf(Mount.Who(MountDef.Cook));
            if (shelf != null && !shelf.Items.Contains("heal.rice")) shelf.Items.Add("heal.rice");
        }

        // ---- a lesson ----

        /// <summary>One lesson: five thrusts with a wooden sword. Whoever teaches only has to not be there, and only at the last moment.</summary>
        public sealed class LessonState
        {
            public Pupil With;
            public BeatPhase Phase;
            public int Beat, Good;
            /// <summary>The thrust: where it comes from, which way, and when it lands.</summary>
            public Vec2 From, Dir;
            public long FromMs, HitMs;
            public bool Second;
            internal long nextMs;
            internal bool feint, failed;
            internal int n;
        }
        public LessonState Lesson { get; private set; }
        public bool CanTeachAtYard(string id) => Free && Reaches(MountDef.Yard) && PupilOf(id) is Pupil p && p.State == PupilState.Home && p.LessonDay != Day && p.Skill < SkillMost;

        public void BeginLesson(string id)
        {
            if (!CanTeachAtYard(id)) return;
            Pupil p = PupilOf(id);
            p.LessonDay = Day;
            p.Way.Clear();
            Vec2 yard = LandMap.Ground.Points[MountDef.Yard];
            PlayerPos = Resolve(yard + new Vec2(-1.2f, -1.2f), Tuning.PlayerRadius);
            p.Position = Resolve(yard + new Vec2(1.4f, -1.2f), Tuning.PlayerRadius);
            Lesson = new LessonState { With = p, nextMs = TimeMs + 900 };
            Emit(EventKind.LessonBegan, p.Position, 0, p.Def.Key);
        }

        /// <summary>For the picture: how nearly the ring has closed, 0 to 1.</summary>
        public float LessonRing => Lesson == null || Lesson.Phase != BeatPhase.Aim && Lesson.Phase != BeatPhase.Lock ? 0 : Math.Min(1, (TimeMs - Lesson.FromMs) / (float)(Lesson.HitMs - Lesson.FromMs));
        public int LessonWarn(Pupil p) { int ms = p.Def.WarnMs; for (int i = 0; i < p.Stage; i++) ms = ms * Mount.StageWarnPercent / 100; return ms / TickMs * TickMs; }

        /// <summary>Hands that teach do not strike back.</summary>
        void HoldBack(ref PlayerInput input)
        {
            if (Lesson == null || input.Press == Command.None || input.Press == Command.Dash) return;
            input.Press = Command.None;
            Refuse("lesson");
        }

        void TickLesson()
        {
            LessonState l = Lesson;
            if (l == null) return;
            Pupil p = l.With;
            PupilDef d = p.Def;
            Vec2 to = PlayerPos - p.Position;
            if (l.Phase == BeatPhase.Rest || l.Phase == BeatPhase.Aim)
            {
                // They keep the distance a thrust needs, wherever the teacher goes.
                float gap = to.Length - d.Reach * 0.62f;
                p.Facing = to.NormalizedOr(p.Facing);
                p.Moving = Math.Abs(gap) > 0.15f;
                if (p.Moving) p.Position = Resolve(p.Position + p.Facing * (Math.Sign(gap) * Math.Min(Math.Abs(gap), Mount.PupilSpeed * 1.2f * Dt)), Tuning.PlayerRadius);
            }
            else p.Moving = false;
            switch (l.Phase)
            {
                case BeatPhase.Rest:
                    if (TimeMs < l.nextMs) return;
                    if (l.Beat >= Mount.Beats) { EndLesson(); return; }
                    l.n++;
                    l.feint = Fate("feint." + d.Key + "." + p.LessonDay + "." + l.n, 100) < d.FeintPercent && l.n - l.Beat <= 4;
                    l.failed = false;
                    Aim(l, LessonWarn(p));
                    return;
                case BeatPhase.Aim:
                    l.Dir = Lead(p);
                    l.From = p.Position;
                    // Somebody who is not sure lets the point drop halfway and starts again.
                    if (l.feint && TimeMs - l.FromMs >= (l.HitMs - l.FromMs) * 0.55f) { l.Phase = BeatPhase.Rest; l.nextMs = TimeMs + d.GapMs / 2; Emit(EventKind.ThrustFeigned, p.Position, 0, d.Key); return; }
                    // Whoever jumps before there is anything to jump from is waited for.
                    if (Action == PlayerAction.Dash && !l.Second) l.HitMs = Math.Max(l.HitMs, TimeMs + 800);
                    if (TimeMs >= l.HitMs - Mount.LockMs) { l.Phase = BeatPhase.Lock; if (!l.Second && Vec2.Distance(PlayerPos, p.Position) > d.Reach + 0.3f) l.failed = true; Emit(EventKind.ThrustLocked, p.Position, l.Second ? 2 : 1, d.Key); }
                    return;
                case BeatPhase.Lock:
                    if (TimeMs < l.HitMs) return;
                    bool hit = !PlayerInvulnerable && Geometry.DistancePointSegment(PlayerPos, l.From, l.From + l.Dir * d.Reach) <= d.Wide + Tuning.PlayerRadius;
                    p.Position = Resolve(p.Position + l.Dir * (d.Reach * 0.3f), Tuning.PlayerRadius);
                    l.Phase = BeatPhase.Struck;
                    l.nextMs = TimeMs + 260;
                    bool far = l.failed && !hit;
                    if (hit) { l.failed = true; HurtUntilMs = TimeMs + Tuning.HurtMs / 2; }
                    if (d.SecondMs > 0 && !l.Second && !l.failed) {
                        // The second one comes with a step: whoever got out of the way of the first is not out of the way.
                        Vec2 after = PlayerPos - p.Position;
                        float step = Math.Min(1.2f, after.Length - d.Reach * 0.62f);
                        if (step > 0) p.Position = Resolve(p.Position + after.NormalizedOr(l.Dir) * step, Tuning.PlayerRadius);
                        l.Second = true; Emit(EventKind.ThrustLanded, l.From, 0, "first"); Aim(l, Math.Max(d.SecondMs, Mount.LockMs + TickMs)); return; }
                    l.Second = false;
                    l.Beat++;
                    if (!l.failed) l.Good++;
                    Emit(EventKind.ThrustLanded, l.From, l.Good, hit ? "hit" : far ? "far" : "good");
                    return;
                case BeatPhase.Struck:
                    if (TimeMs < l.nextMs) return;
                    l.Phase = BeatPhase.Rest;
                    l.nextMs = TimeMs + d.GapMs;
                    return;
            }
        }

        void Aim(LessonState l, int ms) { l.Phase = BeatPhase.Aim; l.FromMs = TimeMs; l.HitMs = TimeMs + ms; l.From = l.With.Position; Emit(EventKind.ThrustRaised, l.From, ms, l.With.Def.Key); }

        Vec2 lessonLast;
        /// <summary>One of them does not look at where the teacher is, but at where the teacher is going.</summary>
        Vec2 Lead(Pupil p)
        {
            Vec2 speed = (PlayerPos - lessonLast) * (1 / Dt);
            lessonLast = PlayerPos;
            if (speed.Length > 12) speed = Vec2.Zero;
            return (PlayerPos + speed * (p.Def.Lead * Mount.LockMs / 1000f) - p.Position).NormalizedOr(p.Facing);
        }

        void EndLesson()
        {
            LessonState l = Lesson;
            Lesson = null;
            l.With.Moving = false;
            int more = l.Good >= Mount.Beats ? 2 : l.Good >= Mount.BeatsPass ? 1 : 0;
            if (more > 0 && Insights >= Mount.LessonInsight) { Insights -= Mount.LessonInsight; more++; }
            if (more > 0 && Heard.Contains("mount_end.taught")) more++;
            int before = l.With.Stage;
            l.With.Skill = Math.Min(SkillMost, l.With.Skill + more);
            Trusts(l.With, more > 0 ? 1 : 0);
            if (more > 0) Learn("teach", Gates?.LessonGain ?? 0);
            Emit(EventKind.LessonEnded, l.With.Position, more, l.With.Stage > before ? "stage" : more > 0 ? "good" : "none");
        }

        // ---- a night on the mountain ----

        public bool RaidDue => GateRaised && NextRaidDay >= 0 && Day >= NextRaidDay && PupilsHome.Count >= Mount.RaidPupils;
        public bool NightOn { get; private set; }
        public readonly List<Climber> Climbing = new List<Climber>();
        public int NightTotal { get; private set; }
        public int NightTaken { get; private set; }
        public int NightCame { get; private set; }
        public bool BellUsed { get; private set; }
        long nextClimbMs;

        /// <summary>Three ways lead up at night: through the gate, across the fields and along the water. Further up they are one.</summary>
        public static readonly string[] NightFrom = { MountDef.Gate, MountDef.Field, MountDef.Spring };
        PlainMap stepsOn;
        readonly List<List<Vec2>> stepWays = new List<List<Vec2>>();
        readonly List<float> stepFars = new List<float>();
        Vec2[] stoneAt, nightPosts;
        void LaySteps()
        {
            PlainMap m = MapOf(StateOf(Place.Mount));
            if (ReferenceEquals(stepsOn, m)) return;
            stepsOn = m;
            stepWays.Clear();
            stepFars.Clear();
            WildMap g = m.Ground;
            var floor = new Vec2(Mount.Width, Mount.Height);
            WayFinder ways = m.Ways(0.4f, floor);
            foreach (string start in NightFrom)
            {
                List<Vec2> road = m.ByRoad(g.Points[start], g.Points[MountDef.Hall], floor);
                var way = new List<Vec2> { road[0] };
                for (int i = 1; i < road.Count; i++)
                {
                    Vec2 to = road[i];
                    if (i < road.Count - 1 && g.Solid.Exists(c => Vec2.Distance(c.Position, to) < c.Radius + 0.5f)) continue; // the next bend will do
                    way.AddRange(ways.Find(way[way.Count - 1], to));
                }
                float far = 0;
                for (int i = 1; i < way.Count; i++) far += Vec2.Distance(way[i - 1], way[i]);
                stepWays.Add(way);
                stepFars.Add(far);
            }
            var taken = new List<Vec2>();
            Vec2 Beside(int way, float part, float side)
            {
                Vec2 at = Vec2.Zero;
                for (float more = 0; more < 0.4f; more += 0.02f)
                {
                    at = StepAt(way, stepFars[way] * (part + more > 0.96f ? part - more : part + more), out Vec2 ahead);
                    var across = new Vec2(-ahead.Y, ahead.X);
                    foreach (float k in new[] { side, -side, side * 0.6f, -side * 0.6f })
                    {
                        Vec2 p = at + across * k;
                        p = new Vec2((float)(Math.Round((double)p.X * 100) / 100), (float)(Math.Round((double)p.Y * 100) / 100));
                        if (p.X <= 1 || p.Y <= 1 || p.X >= floor.X - 1 || p.Y >= floor.Y - 1 || taken.Exists(t => Vec2.Distance(t, p) < 2) || g.Solid.Exists(c => Vec2.Distance(c.Position, p) < c.Radius + 0.45f)) continue;
                        if (Array.Exists(PupilSpots, x => Vec2.Distance(g.Points[MountDef.Gate] + x, p) < 1.5f) || !g.AllReached(new List<Vec2> { p }, floor, Tuning.PlayerRadius)) continue;
                        taken.Add(p);
                        return p;
                    }
                }
                return at;
            }
            var places = new[] { (0, 0.36f), (1, 0.36f), (2, 0.36f), (0, 0.62f), (0, 0.76f), (0, 0.90f) };
            stoneAt = new Vec2[StoneSpots];
            for (int i = 0; i < StoneSpots; i++) stoneAt[i] = Beside(places[i].Item1, places[i].Item2, i % 2 == 0 ? 1.4f : -1.4f);
            nightPosts = new Vec2[Pupils.Count];
            for (int i = 0; i < nightPosts.Length; i++) nightPosts[i] = Beside(0, 0.46f + 0.46f * i / Math.Max(1, nightPosts.Length - 1), i % 2 == 0 ? -1.1f : 1.1f);
        }
        public List<Vec2> StepWay(int way) { LaySteps(); return stepWays[way]; }
        public float StepFar(int way) { LaySteps(); return stepFars[way]; }
        public Vec2[] StoneAt { get { LaySteps(); return stoneAt; } }
        /// <summary>Where each pupil waits at night, from below upward.</summary>
        public Vec2[] NightPosts { get { LaySteps(); return nightPosts; } }
        public Vec2 StepAt(int which, float far, out Vec2 heading)
        {
            LaySteps();
            List<Vec2> way = stepWays[which];
            heading = new Vec2(0, 1);
            for (int i = 1; i < way.Count; i++)
            {
                float piece = Vec2.Distance(way[i - 1], way[i]);
                if (piece < 0.001f) continue;
                heading = (way[i] - way[i - 1]).NormalizedOr(heading);
                if (far <= piece || i == way.Count - 1) return way[i - 1] + heading * Math.Max(0, Math.Min(far, piece));
                far -= piece;
            }
            return way[way.Count - 1];
        }
        /// <summary>How far a climber still has to go.</summary>
        public float LeftFor(Climber c) => StepFar(c.Way) - c.Along;

        public int StonesSet { get { int n = 0; foreach (WardStone s in Stones) if (s != WardStone.None) n++; return n; } }
        /// <summary>Turns one of the old stones to its next face: bare, root, thunder, mirror. Only so many can be awake.</summary>
        public WardStone TurnStone(int i)
        {
            if (!Free || !GateRaised || !Reaches("mstone." + i)) return WardStone.None;
            Stones[i] = Stones[i] == WardStone.None && StonesSet >= Mount.Stones ? WardStone.None : (WardStone)(((int)Stones[i] + 1) % 4);
            return Stones[i];
        }

        void ReachForStones(Action<string, Vec2> reach)
        {
            if (!GateRaised || NightOn) return;
            for (int i = 0; i < StoneSpots; i++) reach("mstone." + i, StoneAt[i]);
        }

        public int ClimbersOf(int nights) => Math.Max(3, Math.Min(Mount.MostClimbers, Mount.Climbers + nights * Mount.MoreClimbers) - (Heard.Contains("mount_end.swept") ? 2 : 0));
        public bool CanBeginNight => Free && RaidDue && Reaches(MountDef.Bell);
        public void BeginNight()
        {
            if (!CanBeginNight) return;
            NightOn = true;
            BellUsed = false;
            Climbing.Clear();
            NightTotal = ClimbersOf(NightsHeld);
            NightTaken = NightCame = 0;
            nextClimbMs = TimeMs + 2500;
            foreach (Pupil p in Pupils) { p.ReadyMs = 0; p.StruckMs = -100000; if (p.State == PupilState.Home) { p.Placed = false; } }
            Gazing = false;
            LeaveLair();
            Emit(EventKind.NightBegan, StepWay(0)[0], NightTotal);
        }

        /// <summary>The first few only run. After that come those who do not mind being hit, and those who carry fire.</summary>
        ClimberKind KindOf(int i) { int k = Fate("climber." + NightsHeld + "." + i, 10); return i < 3 ? ClimberKind.Thief : i % 4 == 3 || k < 2 ? ClimberKind.Brute : k > 6 ? ClimberKind.Torch : ClimberKind.Thief; }
        public static int HitsOf(ClimberKind k) => k == ClimberKind.Brute ? 3 : k == ClimberKind.Torch ? 2 : 1;
        float SpeedOf(Climber c) => (c.Kind == ClimberKind.Brute ? Mount.BruteSpeed : c.Kind == ClimberKind.Torch ? Mount.TorchSpeed : Mount.ThiefSpeed) * Math.Max(0.8f, Math.Min(1.4f, StepFar(c.Way) / 60)); // a long climb is climbed faster

        void TickNight()
        {
            if (!NightOn) return;
            if (NightCame < NightTotal && TimeMs >= nextClimbMs)
            {
                ClimberKind k = KindOf(NightCame);
                // Whoever comes together comes the same way, and never twice from the same side.
                // Once they know the mountain, each of the three takes a way of its own.
                int band = NightsHeld >= 2 ? NightCame : NightCame / 3, way = band == 0 ? 0 : (band + Fate("ways." + NightsHeld, 2)) % 3;
                Climbing.Add(new Climber { Kind = k, Who = NightCame, Hits = HitsOf(k), Way = way, Position = StepWay(way)[0] });
                NightCame++;
                // They come in twos and threes, and then there is time to breathe.
                int gapMs = Mount.ClimbGapMs * (100 - 6 * Math.Min(8, NightsHeld)) / 100;
                nextClimbMs = TimeMs + (NightCame % 3 == 0 ? gapMs * 2 : gapMs * 2 / 5) / TickMs * TickMs;
                Emit(EventKind.ClimberCame, StepWay(way)[0], way, NightCame % 3 == 1 ? "first" : "");
            }
            foreach (Climber c in Climbing)
            {
                if (c.Gone) continue;
                if (TimeMs < c.HeldUntilMs) continue;
                if (c.Kind == ClimberKind.Brute && !c.Leaving && Slams(c)) { if (!NightOn) return; continue; } // that blow may have ended the night
                float speed = SpeedOf(c) * (c.Leaving ? 1.7f : 1);
                bool back = c.Leaving || TimeMs < c.BackUntilMs;
                for (int i = 0; i < StoneSpots && !c.Leaving; i++)
                {
                    if (Stones[i] == WardStone.None || Vec2.Distance(StoneAt[i], c.Position) > Mount.StoneReach) continue;
                    if (Stones[i] == WardStone.Root) speed = speed * Mount.RootPercent / 100;
                    else if (Stones[i] == WardStone.Thunder && TimeMs >= stoneReadyMs[i]) { stoneReadyMs[i] = TimeMs + Mount.ThunderMs; Emit(EventKind.StoneWoke, StoneAt[i], i, "thunder"); HitClimber(c, 1, "stone"); }
                    else if (Stones[i] == WardStone.Mirror && TimeMs >= stoneReadyMs[i] && TimeMs >= c.MirrorReadyMs) { stoneReadyMs[i] = TimeMs + Mount.MirrorMs; c.MirrorReadyMs = TimeMs + Mount.MirrorMs * 3; c.BackUntilMs = TimeMs + Mount.MirrorBackMs; Emit(EventKind.StoneWoke, StoneAt[i], i, "mirror"); }
                }
                c.Along = Math.Max(0, c.Along + (back ? -speed : speed) * Dt);
                Vec2 was = c.Position;
                c.Position = StepAt(c.Way, c.Along, out Vec2 ahead) + Aside(c, ahead);
                c.Facing = (c.Position - was).NormalizedOr(back ? ahead * -1 : ahead);
                if (c.Leaving && c.Along <= 0) c.Gone = true;
                if (c.Leaving || LeftFor(c) > 1.5f) continue;
                c.Gone = c.Through = true;
                NightTaken++;
                if (c.Kind == ClimberKind.Thief) Coins -= Math.Min(Coins, 2); else Rice = Math.Max(0, Rice - (c.Kind == ClimberKind.Torch ? 3 : 2));
                Emit(EventKind.ClimberThrough, c.Position, NightTaken, c.Kind.ToString().ToLowerInvariant());
            }
            PupilsStrike();
            if (NightTaken > Mount.RaidAllowed) EndNight(false);
            else if (NightCame == NightTotal && Climbing.TrueForAll(c => c.Gone || c.Leaving)) EndNight(true);
        }
        readonly long[] stoneReadyMs = new long[StoneSpots];

        /// <summary>Two people do not climb in each other's footsteps.</summary>
        static Vec2 Aside(Climber c, Vec2 ahead) => new Vec2(-ahead.Y, ahead.X) * ((c.Who % 3 - 1) * 0.35f);

        /// <summary>The strong ones do not run past somebody. True while this one stands and swings.</summary>
        bool Slams(Climber c)
        {
            if (c.SlamAtMs >= 0)
            {
                if (TimeMs < c.SlamAtMs) return true;
                c.SlamAtMs = -1;
                c.NextSlamMs = TimeMs + 2200;
                Emit(EventKind.ClimberSlams, c.Position, 1);
                if (PlayerAlive && Vec2.Distance(PlayerPos, c.Position) <= Mount.SlamReach) { if (PlayerInvulnerable) Evaded(); else DamagePlayer(Mount.SlamDamage, "climber.slam"); }
                return true;
            }
            if (!PlayerAlive || TimeMs < c.NextSlamMs || Vec2.Distance(PlayerPos, c.Position) > Mount.SlamReach * 0.85f) return false;
            c.SlamAtMs = TimeMs + Mount.SlamMs;
            c.Facing = (PlayerPos - c.Position).NormalizedOr(c.Facing);
            Emit(EventKind.ClimberSlams, c.Position, 0);
            return true;
        }

        public int PupilReady(Pupil p) => (Mount.PupilReadyMs - Mount.PupilSkillMs * p.Skill) * (p.Job == PupilJob.Gate ? 60 : 100) / 100 / TickMs * TickMs;
        void PupilsStrike()
        {
            foreach (Pupil p in Pupils)
            {
                if (p.State != PupilState.Home || p.Moving || TimeMs < p.ReadyMs) continue;
                Climber near = null;
                foreach (Climber c in Climbing) if (!c.Gone && !c.Leaving && Vec2.Distance(c.Position, p.Position) <= Mount.PupilReach && (near == null || LeftFor(c) < LeftFor(near))) near = c;
                if (near == null) continue;
                p.ReadyMs = TimeMs + PupilReady(p);
                p.StruckMs = TimeMs;
                p.Facing = (near.Position - p.Position).NormalizedOr(p.Facing);
                Emit(EventKind.PupilStruck, p.Position, p.Stage, p.Def.Key);
                near.HeldUntilMs = Math.Max(near.HeldUntilMs, TimeMs + Mount.HoldMs);
                HitClimber(near, p.Stage == 2 ? 2 : 1, "pupil");
            }
        }

        void HitClimber(Climber c, int hits, string by)
        {
            if (c.Gone || c.Leaving) return;
            c.Hits -= hits;
            c.HurtMs = TimeMs;
            if (c.Hits <= 0) { c.Leaving = true; c.SlamAtMs = -1; c.HeldUntilMs = TimeMs + 200; }
            else c.HeldUntilMs = Math.Max(c.HeldUntilMs, TimeMs + 260);
            Emit(EventKind.ClimberHit, c.Position, Math.Max(0, c.Hits), by);
        }

        /// <summary>A blade that reaches somebody on the steps. One sweep counts once.</summary>
        void StrikeClimbers(Func<Vec2, bool> reaches)
        {
            if (!NightOn) return;
            foreach (Climber c in Climbing)
            {
                if (c.Gone || c.Leaving || TimeMs - c.struckMs < 180 || !reaches(c.Position)) continue;
                c.struckMs = TimeMs;
                if (c.SlamAtMs >= 0 && c.Hits > 1) c.SlamAtMs += 100; // a blow slows the arm, it does not stop it
                HitClimber(c, 1, "blade");
            }
        }

        public bool BellRings => Heard.Contains("mount_end.rung");
        public bool CanRingNow => NightOn && BellRings && !BellUsed && PlayerAlive && Vec2.Distance(PlayerPos, LandMap.Ground.Points[MountDef.Bell]) <= WildReach + 1;
        public void RingNow()
        {
            if (!CanRingNow) return;
            BellUsed = true;
            foreach (Climber c in Climbing) if (!c.Gone && !c.Leaving) { c.HeldUntilMs = TimeMs + Mount.BellMs; c.SlamAtMs = -1; }
            Emit(EventKind.MountBell, LandMap.Ground.Points[MountDef.Bell]);
        }

        void EndNight(bool held)
        {
            NightOn = false;
            NextRaidDay = Day + Mount.RaidDays;
            foreach (Pupil p in Pupils) if (p.State == PupilState.Home) { Trusts(p, held ? 1 : -1); p.Way.Clear(); p.Goal = Vec2.Zero; }
            bool first = false;
            int coins = 0;
            if (held)
            {
                coins = Mount.RaidCoins + 2 * Math.Min(6, NightsHeld) + (NightTaken == 0 ? Mount.RaidCoins : 0);
                Coins += coins;
                NightsHeld++;
                first = Heard.Add("night_won");
                if (first && Goods != null) Gain(NightBand, "found", null);
            }
            else NightsLost++;
            Emit(EventKind.NightEnded, PlayerPos, coins, held ? first ? "first" : NightTaken == 0 ? "clean" : "held" : "lost");
            Climbing.Clear();
        }

        /// <summary>Whoever is carried off the steps was not there for the rest of the night.</summary>
        void NightLost() { if (NightOn) EndNight(false); }

        /// <summary>Nobody rang and nobody led. What the house is worth without its head.</summary>
        void NightWithout(int day)
        {
            int strong = StonesSet;
            foreach (Pupil p in PupilsHome) strong += (2 + p.Skill) * (p.Job == PupilJob.Gate ? 3 : 2);
            bool held = PupilsHome.Count >= Mount.RaidPupils && strong >= ClimbersOf(NightsHeld) * 3;
            if (held) { NightsHeld++; Coins += Mount.RaidCoins / 2; }
            else { NightsLost++; Rice = Math.Max(0, Rice - 4); Coins -= Math.Min(Coins, 5); foreach (Pupil p in PupilsHome) Trusts(p, -1); }
            NextRaidDay = day + Mount.RaidDays;
            Tell(held ? "night_held" : "night_lost");
        }

        // ---- who stands where ----

        /// <summary>Where one of them belongs right now.</summary>
        Vec2 PupilPlace(Pupil p)
        {
            int i = Pupils.IndexOf(p);
            if (p.State == PupilState.Stuck) return MapOf(StateOf(p.ErrandTo)).Ground.Points[p.ErrandAt] + new Vec2(1.3f, -0.8f);
            if (NightOn) return NightPosts[i];
            Vec2 at = MapOf(StateOf(Place.Mount)).Ground.Points[p.State == PupilState.Waiting ? MountDef.Gate : PostFor(p.Job)];
            return p.State == PupilState.Waiting ? at + new Vec2(0, -1.4f) : at + PupilSpots[i];
        }

        bool PupilHere(Pupil p) => p.State == PupilState.Stuck ? Place == p.ErrandTo : AtMount && (p.State == PupilState.Waiting || p.State == PupilState.Home);

        void TickPupils()
        {
            if (Mount == null) return;
            foreach (Pupil p in Pupils)
            {
                if (!PupilHere(p)) { p.Placed = false; continue; }
                if (Lesson?.With == p) continue;
                Vec2 goal = PupilPlace(p);
                if (!p.Placed)
                {
                    p.Placed = true;
                    p.Goal = goal;
                    p.Way.Clear();
                    p.Position = Resolve(goal, Tuning.PlayerRadius);
                    p.Moving = false;
                    p.Facing = new Vec2(0, -1);
                }
                if (Vec2.Distance(goal, p.Goal) > 0.05f)
                {
                    p.Goal = goal;
                    p.Way.Clear();
                    p.Way.AddRange(LandMap.Ways(0.35f, Floor).Find(p.Position, goal));
                }
                p.Moving = p.Way.Count > 0;
                if (!p.Moving) continue;
                float step = Mount.PupilSpeed * (NightOn ? 1.6f : 1) * Dt;
                Vec2 to = p.Way[0] - p.Position;
                p.Facing = to.NormalizedOr(p.Facing);
                if (to.Length <= step) { p.Position = p.Way[0]; p.Way.RemoveAt(0); } else p.Position += p.Facing * step;
            }
        }

        void TickMount()
        {
            if (Mount == null || !AtMount) { if (Lesson != null || NightOn) QuietMount(); return; }
            if (!PlayerAlive) return;
            CallNext();
            TickLesson();
            TickNight();
        }

        // ---- the old man who mends the steps ----

        public static readonly string[] MountClues = { MountDef.Shrine, MountDef.Bell, MountDef.Rooms };
        public int MountCluesFound { get { int n = 0; foreach (string c in MountClues) if (Heard.Contains("clue." + c)) n++; return n; } }
        public string MountEnd => Heard.Contains("mount_end.rung") ? "rung" : Heard.Contains("mount_end.taught") ? "taught" : Heard.Contains("mount_end.swept") ? "swept" : null;
        public bool MenderOwned => Heard.Contains("mender_owned");
        /// <summary>What each way of ending asks for, besides the truth.</summary>
        public bool CanEndMount(string how) => Free && AtMount && MenderOwned && MountEnd == null && (how == "rung" ? NightsHeld > 0 : how == "taught" ? Pupils.FindAll(p => p.State == PupilState.Home && p.Stage > 0).Count >= 2 : how == "swept");
        public static string PrizeOfMount(string how) => how == "rung" ? ReturnShoes : how == "taught" ? MasterBelt : StonePestle;
        public void EndMount(string how)
        {
            if (!CanEndMount(how)) return;
            Heard.Add("mount_end." + how);
            string mender = Mount.Who(MountDef.Mender);
            if (how == "rung") Heard.Add("gone." + mender);
            if (Goods != null) Gain(PrizeOfMount(how), how == "rung" ? "found" : "given", how == "rung" ? null : mender);
            TickWildFolk();
        }

        // ---- for automatic runs and previews only ----

        public void RehearseMount() { if (!AtPlain) ComeTo(Place.Plain); ComeTo(Place.Mount); QiMilli = MaxQi * 1000; }
        public void RehearsePupils(int skill)
        {
            if (!GateRaised) { RaisedDay = Day; Rice = Mount.RiceMost; }
            foreach (Pupil p in Pupils) { p.State = PupilState.Home; p.Trust = Mount.TrustStart; p.Skill = skill; p.Since = Day; p.Placed = false; }
            NextPupilDay = -1;
            if (NextRaidDay < 0) NextRaidDay = Day + Mount.RaidDays;
        }
        public void RehearseNightDue() => NextRaidDay = Day;
        public void RehearseStone(int i, WardStone s) => Stones[i] = s;
    }
}
