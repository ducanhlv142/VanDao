using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>What one wide land lends, and who comes for it when it is not given back.</summary>
    public sealed class LandForce
    {
        public Place Land;
        /// <summary>The land's own name in the data and in the words: plain, coast, town, mount, sky, nether.</summary>
        public string Key;
        public int Damage, HoldMs;
        public float Radius;
        public FoeDef Creditor;
    }

    /// <summary>Borrowing from the ground: a pattern of steps, something heavy to carry, and a debt.</summary>
    public sealed class TerrainDef
    {
        public const string Trade = "soilbearer";
        public VillagerDef Teacher;
        public readonly List<LandForce> Forces = new List<LandForce>();
        public readonly int[] Room = new int[5];
        public float Reach, StepRadius, StepFar, SkyFar, Leave, DriftFar, RingSpeed, RingWidth, RockRadius, CreditorLeave;
        public int Steps, Faults, StepMs, SkyStepMs, DriftMs, RingEveryMs, BellMs, RockEveryMs, RockFallMs, ShowMs, RockDamage;
        public int TrustMost, TrustedAt, TrustPercent, RealmPercent, MixPercent, DueDays, ReturnQi, Density, DrawQi, DrawMs, DrawPercent, CreditorYears, CreditorHpPercent, CreditorDamagePercent;
        public int TrustedLands, BreathEvery, BreathSteps, BreathFaults;
        public int GreatEvery, GreatWarnMs, GreatPercent, LastPercent, GreatSparks;
        public float GreatRadius;
        public string LiftItem, EnterItem, WaitItem;
        public int EnterYears, SupperDays;

        public LandForce Of(Place land) => Forces.Find(f => f.Land == land);

        public static TerrainDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person)
        {
            var d = new TerrainDef { Teacher = person(o.Object("person")) };
            if (d.Teacher.Trade != Trade) throw new DataException(o.Where + ".person: is not the " + Trade);
            int Ticks(JsonObject p, string key, int min = World.TickMs) { int ms = p.Int(key, min, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            foreach (object raw in o.List("forces"))
            {
                var p = new JsonObject(raw, o.Where + ".forces[" + d.Forces.Count + "]");
                string land = p.String("land");
                if (d.Forces.Count >= World.LendingLands.Length || World.LendingLands[d.Forces.Count].ToString() != land) throw new DataException(p.Where + ".land: the lands are listed in order, and " + land + " is not next");
                var f = new LandForce { Land = World.LendingLands[d.Forces.Count], Key = land.ToLowerInvariant(), Damage = p.Int("damage", 0, 100000), HoldMs = Ticks(p, "holdMs", 0), Radius = p.Float("radius", 0.5f, 20) };
                JsonObject c = p.Object("creditor");
                f.Creditor = FoeDef.Read(c);
                c.Done();
                if (f.Creditor.Id != World.CreditorFoe + f.Key) throw new DataException(p.Where + ".creditor.id: is not " + World.CreditorFoe + f.Key);
                p.Done();
                d.Forces.Add(f);
            }
            if (d.Forces.Count != World.LendingLands.Length) throw new DataException(o.Where + ".forces: a land is missing");
            JsonObject t = o.Object("steps");
            d.Steps = t.Int("count", 2, 20); d.Faults = t.Int("faults", 0, 20); d.StepMs = Ticks(t, "stepMs"); d.SkyStepMs = Ticks(t, "skyStepMs"); d.Reach = t.Float("reach", 0.5f, 3); d.StepRadius = t.Float("radius", 0.2f, 2); d.StepFar = t.Float("far", 1, 5); d.SkyFar = t.Float("skyFar", 1, 6); d.Leave = t.Float("leave", 4, 20);
            d.DriftFar = t.Float("driftFar", 0, 3); d.DriftMs = Ticks(t, "driftMs"); d.RingEveryMs = Ticks(t, "ringEveryMs"); d.RingSpeed = t.Float("ringSpeed", 0.5f, 10); d.RingWidth = t.Float("ringWidth", 0.05f, 1); d.BellMs = Ticks(t, "bellMs");
            d.RockEveryMs = Ticks(t, "rockEveryMs"); d.RockFallMs = Ticks(t, "rockFallMs"); d.RockRadius = t.Float("rockRadius", 0.2f, 3); d.RockDamage = t.Int("rockDamage", 0, 1000); d.ShowMs = Ticks(t, "showMs");
            t.Done();
            t = o.Object("debt");
            int n = 0;
            foreach (object raw in t.List("room")) { if (n >= 5 || !(raw is double x) || x != Math.Floor(x) || x < 0 || x > 6) throw new DataException(t.Where + ".room: one whole number for each realm"); d.Room[n++] = (int)x; }
            if (n != 5) throw new DataException(t.Where + ".room: one whole number for each realm");
            d.TrustMost = t.Int("trustMost", 1, 20); d.TrustedAt = t.Int("trustedAt", 1, d.TrustMost); d.TrustPercent = t.Int("trustPercent", 0, 100); d.RealmPercent = t.Int("realmPercent", 0, 200); d.MixPercent = t.Int("mixPercent", 0, 200); d.DueDays = t.Int("dueDays", 1, 1000); d.ReturnQi = t.Int("returnQi", 0, 1000); d.Density = t.Int("density", 0, 1000);
            d.DrawQi = t.Int("drawQi", 0, 1000); d.DrawMs = Ticks(t, "drawMs"); d.DrawPercent = t.Int("drawPercent", 1, 300);
            d.CreditorYears = t.Int("creditorYears", 0, 100); d.CreditorHpPercent = t.Int("creditorHpPercent", 0, 500); d.CreditorDamagePercent = t.Int("creditorDamagePercent", 0, 500); d.CreditorLeave = t.Float("creditorLeave", 8, 60);
            t.Done();
            t = o.Object("breath");
            d.TrustedLands = t.Int("trustedLands", 1, 6); d.BreathEvery = t.Int("everyDays", 2, 1000); d.BreathSteps = t.Int("steps", 2, 30); d.BreathFaults = t.Int("faults", 0, 20);
            t.Done();
            t = o.Object("storm");
            d.GreatEvery = t.Int("greatEvery", 2, 50); d.GreatWarnMs = Ticks(t, "greatWarnMs"); d.GreatRadius = t.Float("greatRadius", 0.5f, 10); d.GreatPercent = t.Int("greatPercent", 100, 1000); d.LastPercent = t.Int("lastPercent", 100, 1000); d.GreatSparks = t.Int("greatSparks", 0, 10);
            t.Done();
            t = o.Object("hill");
            d.LiftItem = t.String("liftItem"); d.EnterItem = t.String("enterItem"); d.WaitItem = t.String("waitItem"); d.EnterYears = t.Int("enterYears", 0, 100); d.SupperDays = t.Int("supperDays", 1, 1000);
            t.Done();
            o.Done();
            return d;
        }
    }

    public enum TreadKind { Borrow, Return, Breath }
    /// <summary>The steps somebody walks on the ground to be listened to. Never saved.</summary>
    public sealed class Treading
    {
        public Place Land;
        public TreadKind Kind;
        public Vec2 Middle;
        /// <summary>Where the steps are. In the wind of the plain they do not stay there, see World.StepAt.</summary>
        public readonly List<Vec2> Steps = new List<Vec2>();
        public int Next, Faults, FaultsLeft;
        public long BeganMs, StepMs;
        /// <summary>Until then the steps are only shown, one after the other.</summary>
        public long ShownUntilMs;
        public readonly List<(Vec2 at, long fallMs)> Rocks = new List<(Vec2, long)>();
        internal long nextMs, spareMs;
        internal long ringMs = -1;
        internal bool ringPassed;
        public bool Showing(long now) => now < ShownUntilMs;
        /// <summary>When the ring of water left the middle, or -1.</summary>
        public long RingMs => ringMs;
        public long BellMs => nextMs;
    }

    /// <summary>A piece of land that has been let go and is doing what it does.</summary>
    public sealed class LandWork
    {
        public Place Land;
        public Vec2 At, Way;
        public long StartMs, StrikeMs, GoneMs;
        public int Percent;
        public float Reach;
        /// <summary>How many of its blows have landed on whoever stands against the player.</summary>
        public int Blows;
        internal readonly HashSet<int> done = new HashSet<int>();
    }

    /// <summary>
    /// The ground lends its weight to whoever walks its pattern, and wants it back. Six lands, six patterns, six things that happen when it is let go.
    /// In the fifth realm it answers without being asked, wherever the player stands.
    /// </summary>
    public sealed partial class World
    {
        public const string CreditorFoe = "land.";
        public const int LiesInLand = 2;
        public static readonly Place[] LendingLands = { Place.Plain, Place.Coast, Place.Town, Place.Mount, Place.Sky, Place.Nether };
        public TerrainDef Terrain => Wilds?.Terrain;
        /// <summary>What the player carries, the oldest first.</summary>
        public readonly List<Place> LandsHeld = new List<Place>();
        /// <summary>Since which day something is owed to which land.</summary>
        public readonly SortedDictionary<Place, int> LandsOwed = new SortedDictionary<Place, int>();
        public readonly SortedDictionary<Place, int> LandTrust = new SortedDictionary<Place, int>();
        /// <summary>On which day a land last took something back, and on which it last sent somebody.</summary>
        internal readonly SortedDictionary<Place, int> TrustDay = new SortedDictionary<Place, int>(), CreditorDay = new SortedDictionary<Place, int>();
        internal int BreathSpentDay = -1;
        public Treading Tread { get; private set; }
        public readonly List<LandWork> LandWorks = new List<LandWork>();
        /// <summary>Whoever a land has sent is here and wants it back.</summary>
        public bool CreditorOn { get; private set; }
        Place creditorOf;
        long landReadyMs, liftedUntilMs;
        int breathToldDay = -1;
        bool wantsLand;

        void ResetTerrain()
        {
            LandsHeld.Clear(); LandsOwed.Clear(); LandTrust.Clear(); TrustDay.Clear(); CreditorDay.Clear(); lieSpots.Clear(); LandWorks.Clear();
            Tread = null; CreditorOn = wantsLand = false; BreathSpentDay = breathToldDay = -1; landReadyMs = liftedUntilMs = 0;
        }

        void LeaveTerrain()
        {
            Tread = null;
            LandWorks.Clear();
            liftedUntilMs = 0;
            if (CreditorOn) { CreditorOn = false; DropFighter(); }
        }

        public bool KnowsBorrowing => Terrain != null && Heard.Contains("land_taught");
        public bool CanLearnBorrowing => Terrain != null && !KnowsBorrowing && HasCircuit;
        public int LandRoom => Terrain == null ? 0 : Terrain.Room[(int)Realm];
        public int TrustOf(Place land) => LandTrust.TryGetValue(land, out int t) ? t : 0;
        public bool Trusts(Place land) => Terrain != null && TrustOf(land) >= Terrain.TrustedAt;
        public int TrustingLands { get { int n = 0; foreach (Place p in LendingLands) if (Trusts(p)) n++; return n; } }
        public int DaysOwed(Place land) => LandsOwed.TryGetValue(land, out int since) ? Day - since : 0;
        /// <summary>Which of the six the ground here belongs to, on the wide lands and off them.</summary>
        public Place GroundOf(Place p) => p >= Place.Plain && Array.IndexOf(LendingLands, p) >= 0 ? p : p == Place.Landing || p == Place.Reeds || p == Place.Pier || p == Place.Crossing ? Place.Coast : p == Place.Temple ? Place.Town : Place.Mount;

        // ---- where the ground listens ----

        readonly Dictionary<Place, (PlainMap map, Dictionary<string, Vec2> at)> lieSpots = new Dictionary<Place, (PlainMap, Dictionary<string, Vec2>)>();
        public const string TeacherSpot = "teacher", MoundSpot = "bmound", StoneSpot = "bstone", HollowSpot = "bhollow";
        static string[] LieNames(Place land) => land == Place.Plain ? new[] { "lie.0", "lie.1", TeacherSpot, MoundSpot } : land == Place.Town ? new[] { "lie.0", "lie.1", StoneSpot } : land == Place.Mount ? new[] { "lie.0", "lie.1", HollowSpot } : new[] { "lie.0", "lie.1" };

        /// <summary>Open ground on every side for a stride. Drawn after everything else and apart, so nothing in an older world moves.</summary>
        public Vec2 LieSpot(Place land, string id)
        {
            PlainMap m = MapOf(StateOf(land));
            if (lieSpots.TryGetValue(land, out var known) && ReferenceEquals(known.map, m)) return known.at[id];
            WildMap g = m.Ground;
            LandDef def = StateOf(land).Def;
            var floor = new Vec2(def.Width, def.Height);
            var r = new StableRandom(Seed, "terrain", def.Key);
            List<(Vec2 at, float far)> busy = TakenGround(land);
            List<List<Vec2>> carts = CartsIn(land);
            var spots = new Dictionary<string, Vec2>();
            foreach (string id2 in LieNames(land))
            {
                bool lie = id2.StartsWith("lie.", StringComparison.Ordinal);
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.994, Math.Max(0, i - 300)); // whatever is asked for, it ends
                    var at = new Vec2(3.5f + r.Cm(floor.X - 7), 3.5f + r.Cm(floor.Y - 7));
                    if (busy.Exists(b => Vec2.Distance(b.at, at) < b.far * slack)) continue;
                    if (id2 == TeacherSpot && Vec2.Distance(at, g.Points[PlainDef.Market]) > 22 / slack) continue;
                    bool clash = false;
                    foreach (var s in spots) clash |= Vec2.Distance(s.Value, at) < (lie ? 16 : 8) * slack;
                    if (clash || m.Tide != null && m.Tide.HeightAt(at) < 1 - (1 - slack) * 0.1f || !IsRoomAt(m, floor, at, 0.8f * slack)) continue;
                    foreach (List<Vec2> way in carts) for (int k = 1; k < way.Count; k++) clash |= Geometry.DistancePointSegment(at, way[k - 1], way[k]) < 3.2f * slack;
                    if (clash) continue;
                    if (lie && land != Place.Sky && land != Place.Nether && m.FromRoad(at) < 1.5f * slack) continue;
                    if (lie) { int open = 0; for (int k = 0; k < 12; k++) if (IsRoomAt(m, floor, at + Turned(new Vec2(2.2f, 0), (float)(k * Math.PI / 6)), 0.45f)) open++; if (open < 10 * slack) continue; }
                    if (!g.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                    spots[id2] = at;
                    break;
                }
            }
            lieSpots[land] = (m, spots);
            return spots[id];
        }

        /// <summary>Everything in a land that has a place of its own, and how much room it wants.</summary>
        List<(Vec2 at, float far)> TakenGround(Place land)
        {
            PlainMap m = MapOf(StateOf(land));
            WildMap g = m.Ground;
            LandDef def = StateOf(land).Def;
            var busy = new List<(Vec2 at, float far)>();
            foreach (Vec2 p in g.Gates.Values) busy.Add((p, 5));
            foreach (Vec2 p in g.Nooks) busy.Add((p, 3.5f));
            foreach (var l in m.Lairs) busy.Add((l.at, 9));
            foreach (LandmarkDef l in def.Landmarks) busy.Add((g.Points[l.Id], l.Clear + 2.5f));
            if (land < Place.Sky)
            {
                foreach (Vec2 p in VeinOf(land).Eyes) busy.Add((p, 5));
                foreach (InsightPlace p in Insight.Places) if (p.Land == land) busy.Add((SpotOf(p), 5));
                HerbMap herbs = HerbsOf(land);
                busy.Add((herbs.Furnace, 5));
                foreach (var b in herbs.Beds) busy.Add((b.at, 3.5f));
                foreach (string old in OldBeastSpots(land)) busy.Add((BeastSpot(land, old), 7));
            }
            if (land == Place.Plain)
            {
                foreach (Vec2 p in new[] { UpdraftAt, StairAt, FordAt, CampAt, PillowsAt, InsightSpot(Place.Plain, InsightDef.Stall), InsightSpot(Place.Plain, InsightDef.Seat) }) busy.Add((p, 5));
                foreach (string t in FeudDef.Trades) busy.Add((FeudCamp(t), 5));
            }
            if (land == Place.Mount) foreach (Vec2 p in StoneAt) busy.Add((p, 4));
            return busy;
        }
        /// <summary>The same, and what bites besides: for whatever came to a land after its great ones. Those who were there before them stay where older worlds know them.</summary>
        List<(Vec2 at, float far)> LateGround(Place land)
        {
            List<(Vec2 at, float far)> busy = TakenGround(land);
            foreach (string lie in LieNames(land)) busy.Add((LieSpot(land, lie), 5));
            if (KeeperIn(land) != null) busy.Add((WardSpot(land), 13)); // out of its sight, with room to step back
            if (GreatIn(land) != null)
            {
                GreatMap g = GreatMapOf(land);
                foreach (Vec2 den in g.Dens) busy.Add((den, 12));
                foreach (List<Vec2> way in g.Traces) foreach (Vec2 p in way) busy.Add((p, 3));
            }
            if (land < Place.Sky) for (int i = 0; i < VeinOf(land).Eyes.Count; i++) foreach (Vec2 flag in FlagSpots(land, i)) busy.Add((flag, 3.5f));
            foreach (CompanionDef k in Beasts.Kinds) if (k.Land == land && !k.Roams && k.Bond != BondKind.Story) busy.Add((BeastSpot(land, k.Id), 7));
            return busy;
        }
        /// <summary>Whoever stands where a cart goes by gets in the way of its driver.</summary>
        List<List<Vec2>> CartsIn(Place land) => land == Place.Plain && Carting != null ? new List<List<Vec2>>(CartRoutes) : new List<List<Vec2>>();

        static bool IsRoomAt(PlainMap m, Vec2 floor, Vec2 p, float room) => p.X > room && p.Y > room && p.X < floor.X - room && p.Y < floor.Y - room && !m.Ground.Solid.Exists(c => Vec2.Distance(c.Position, p) < c.Radius + room) && (m.Sky == null || m.Sky.Edge(p) <= -room);

        /// <summary>Which of the two here is closest, or -1.</summary>
        public int LieNear(float within)
        {
            if (Terrain == null || !InLand) return -1;
            int best = -1;
            for (int i = 0; i < LiesInLand; i++) { float d = Vec2.Distance(LieSpot(Place, "lie." + i), PlayerPos); if (d <= within) { within = d; best = i; } }
            return best;
        }
        public bool HasFoundLie(Place land, int i) => Heard.Contains("lie." + land.ToString().ToLowerInvariant() + "." + i);

        void ReachForTerrain(Action<string, Vec2> reach)
        {
            if (Terrain == null || Tread != null) return;
            if (KnowsBorrowing) for (int i = 0; i < LiesInLand; i++) reach("lie." + i, LieSpot(Place, "lie." + i));
            if (AtPlain) reach(MoundSpot, LieSpot(Place, MoundSpot));
            if (InTown) reach(StoneSpot, LieSpot(Place, StoneSpot));
            if (AtMount) reach(HollowSpot, LieSpot(Place, HollowSpot));
        }

        // ---- walking the pattern ----

        /// <summary>Why the ground does not lend here now: full, held, owed; or null.</summary>
        public string WhyNotBorrow => !KnowsBorrowing || Terrain.Of(Place) == null ? "none" : LandsOwed.ContainsKey(Place) ? "owed" : LandsHeld.Contains(Place) ? "held" : LandsHeld.Count >= LandRoom ? "full" : null;
        public bool AtLie => Free && KnowsBorrowing && InLand && LieNear(WildReach + 0.05f) >= 0;
        public bool CanBorrow => AtLie && WhyNotBorrow == null;
        public bool CanRepayLand => AtLie && LandsOwed.ContainsKey(Place) && QiMilli >= Terrain.ReturnQi * 1000;
        public void Borrow() { if (CanBorrow) StartTread(TreadKind.Borrow); }
        public void RepayLand() { if (CanRepayLand) StartTread(TreadKind.Return); }

        // Once in a long while the ground breathes. Only somebody it knows is let near enough to notice, and it has to be found by going there.
        int BreathTurn => (Day + Fate("breath.phase", Terrain.BreathEvery)) / Terrain.BreathEvery;
        public bool ReadyForBreath => Terrain != null && Realm == Realm.Soul && !Heard.Contains("ground_breathed") && TrustingLands >= Terrain.TrustedLands && LandsOwed.Count == 0;
        /// <summary>The land that breathes today, or null. One of those that trust the player, for two days.</summary>
        public Place? BreathingLand
        {
            get
            {
                if (!ReadyForBreath || BreathSpentDay >= 0 && Day - BreathSpentDay < 2 || (Day + Fate("breath.phase", Terrain.BreathEvery)) % Terrain.BreathEvery >= 2) return null;
                var open = new List<Place>();
                foreach (Place p in LendingLands) if (Trusts(p)) open.Add(p);
                return open[Fate("breath." + BreathTurn, open.Count)];
            }
        }
        public int BreathLie => Fate("breath.lie." + BreathTurn, LiesInLand);
        public bool BreathesHere => InLand && BreathingLand == Place;
        public bool CanBreatheAlong => AtLie && BreathesHere && LieNear(WildReach + 0.05f) == BreathLie;
        public void BreatheAlong() { if (CanBreatheAlong) StartTread(TreadKind.Breath); }

        void StartTread(TreadKind kind)
        {
            TerrainDef d = Terrain;
            int lie = LieNear(WildReach + 0.05f);
            var t = new Treading { Land = Place, Kind = kind, Middle = LieSpot(Place, "lie." + lie), BeganMs = TimeMs, StepMs = TimeMs, FaultsLeft = kind == TreadKind.Breath ? d.BreathFaults : d.Faults };
            PlanSteps(t, kind == TreadKind.Breath ? d.BreathSteps : d.Steps, new StableRandom(Seed, "tread", Place + "." + lie + "." + TimeMs.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            t.spareMs = Place == Place.Sky ? 900 : 0; // time to look up before the first one goes
            if (Place == Place.Nether) t.ShownUntilMs = TimeMs + d.ShowMs * t.Steps.Count + d.ShowMs;
            t.nextMs = Math.Max(TimeMs, t.ShownUntilMs) + (Place == Place.Town ? d.BellMs : Place == Place.Mount ? d.RockEveryMs : d.RingEveryMs / 2);
            t.nextMs = t.nextMs / TickMs * TickMs;
            t.StepMs = Math.Max(TimeMs, t.ShownUntilMs) + t.spareMs;
            Tread = t;
            Emit(EventKind.TreadBegan, t.Middle, t.Steps.Count, kind.ToString().ToLowerInvariant());
        }

        void PlanSteps(Treading t, int count, StableRandom r)
        {
            PlainMap m = LandMap;
            float far = t.Land == Place.Sky ? Terrain.SkyFar : Terrain.StepFar, round = far * 1.15f, room = Tuning.PlayerRadius + 0.1f;
            Vec2 last = t.Middle;
            for (int n = 0; n < count; n++)
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.985, Math.Max(0, i - 60));
                    Vec2 at = t.Middle + Turned(new Vec2(r.Cm(round), 0), (float)(r.Next(3600) * Math.PI / 1800));
                    float step = Vec2.Distance(at, last);
                    if (step < far * 0.62f * slack || step > far || !IsRoomAt(m, Floor, at, room)) continue;
                    if (t.Steps.Exists(s => Vec2.Distance(s, at) < Terrain.StepRadius * 2.1f * slack)) continue; // none on top of another
                    bool blocked = false;
                    for (float k = 0.25f; k < 1; k += 0.25f) blocked |= !IsRoomAt(m, Floor, last + (at - last) * k, Tuning.PlayerRadius * slack);
                    if (blocked && i < 400 || i < 1000 && !m.Ground.AllReached(new List<Vec2> { at }, Floor, Tuning.PlayerRadius)) continue;
                    t.Steps.Add(at);
                    last = at;
                    break;
                }
        }

        /// <summary>Where a step is right now.</summary>
        public Vec2 StepAt(Treading t, int i)
        {
            if (t.Land != Place.Plain || i < t.Next) return t.Steps[i];
            double turn = (TimeMs - t.BeganMs) * 2 * Math.PI / Terrain.DriftMs + i * 1.7;
            return t.Steps[i] + new Vec2((float)Math.Sin(turn), 0.35f * (float)Math.Cos(turn)) * Terrain.DriftFar;
        }
        bool OnStep(Treading t, int i) => i >= 0 && i < t.Steps.Count && Vec2.Distance(StepAt(t, i), PlayerPos) <= Terrain.StepRadius;

        void RunTread()
        {
            Treading t = Tread;
            if (t == null) return;
            if (!PlayerAlive || InTrial || t.Land != Place || Astride != null || Vec2.Distance(PlayerPos, t.Middle) > Terrain.Leave) { BreakTread("left"); return; }
            if (t.Showing(TimeMs)) return;
            TerrainDef d = Terrain;
            switch (t.Land)
            {
                case Place.Town:
                    if (TimeMs < t.nextMs) return;
                    t.nextMs += d.BellMs;
                    Emit(EventKind.TreadBell, t.Middle, t.Next);
                    if (OnStep(t, t.Next)) StepTaken();
                    else if (!OnStep(t, t.Next - 1) && TimeMs - t.BeganMs > d.BellMs) Falter("bell"); // the first bell is only for listening
                    return;
                case Place.Mount:
                    for (int i = t.Rocks.Count - 1; i >= 0; i--)
                    {
                        if (TimeMs < t.Rocks[i].fallMs) continue;
                        Vec2 at = t.Rocks[i].at;
                        t.Rocks.RemoveAt(i);
                        Emit(EventKind.TreadRockFell, at);
                        if (Vec2.Distance(at, PlayerPos) > d.RockRadius || PlayerInvulnerable) continue;
                        PlayerHp = Math.Max(1, PlayerHp - d.RockDamage); // the mountain is only showing where not to stand
                        Falter("rock");
                        if (Tread == null) return;
                    }
                    if (TimeMs >= t.nextMs) { t.nextMs += d.RockEveryMs; t.Rocks.Add((PlayerPos, TimeMs + d.RockFallMs)); }
                    break;
                case Place.Coast:
                    if (t.ringMs < 0 && TimeMs >= t.nextMs) { t.ringMs = TimeMs; t.nextMs += d.RingEveryMs; t.ringPassed = false; Emit(EventKind.TreadRing, t.Middle); }
                    if (t.ringMs < 0) break;
                    float ring = (TimeMs - t.ringMs) / 1000f * d.RingSpeed;
                    if (!t.ringPassed && Math.Abs(Vec2.Distance(PlayerPos, t.Middle) - ring) <= d.RingWidth)
                    {
                        t.ringPassed = true;
                        if (!OnStep(t, t.Next - 1) && !OnStep(t, t.Next) && !(t.Next == 0 && Vec2.Distance(PlayerPos, t.Middle) <= WildReach + 0.3f) && Action != PlayerAction.Dash) { Falter("ring"); if (Tread == null) return; }
                    }
                    if (ring > d.Leave) t.ringMs = -1;
                    break;
                case Place.Nether:
                    for (int i = t.Next + 1; i < t.Steps.Count; i++)
                        if (OnStep(t, i) && !OnStep(t, t.Next)) { if (TimeMs - t.spareMs > 900) { t.spareMs = TimeMs; Falter("wrong"); if (Tread == null) return; } break; }
                    break;
            }
            if (OnStep(t, t.Next)) { StepTaken(); return; }
            int time = t.Land == Place.Sky ? d.SkyStepMs : t.Land == Place.Nether ? d.StepMs * 2 : d.StepMs;
            if (TimeMs - t.StepMs > time) { t.StepMs = TimeMs; Falter("slow"); }
        }

        void StepTaken()
        {
            Treading t = Tread;
            t.Next++;
            t.StepMs = TimeMs;
            Emit(EventKind.TreadStep, t.Steps[t.Next - 1], t.Next);
            if (t.Next < t.Steps.Count) return;
            Tread = null;
            TerrainDef d = Terrain;
            switch (t.Kind)
            {
                case TreadKind.Borrow:
                    LandsHeld.Add(t.Land);
                    Emit(EventKind.LandLent, t.Middle, LandsHeld.Count, Terrain.Of(t.Land).Key);
                    break;
                case TreadKind.Return:
                    QiMilli = Math.Max(0, QiMilli - d.ReturnQi * 1000);
                    LandsOwed.Remove(t.Land);
                    bool first = !TrustDay.TryGetValue(t.Land, out int day) || day != Day;
                    if (first) { TrustDay[t.Land] = Day; LandTrust[t.Land] = Math.Min(d.TrustMost, TrustOf(t.Land) + 1); if (CanGrow) Practise(d.Density, 1, 100, "deed"); }
                    Emit(EventKind.LandRepaid, t.Middle, TrustOf(t.Land), first ? Terrain.Of(t.Land).Key : "again");
                    break;
                default:
                    Heard.Add("ground_breathed");
                    Emit(EventKind.GroundBreathed, t.Middle, 0, Terrain.Of(t.Land).Key);
                    break;
            }
        }

        void Falter(string why)
        {
            Treading t = Tread;
            t.Faults++;
            Emit(EventKind.TreadFault, PlayerPos, t.FaultsLeft - t.Faults, why);
            if (t.Faults > t.FaultsLeft) BreakTread("faults");
        }

        void BreakTread(string why)
        {
            if (Tread.Kind == TreadKind.Breath) BreathSpentDay = Day; // it will not hold its breath for anybody
            Emit(EventKind.TreadBroken, PlayerPos, 0, Tread.Kind == TreadKind.Breath ? "breath" : why);
            Tread = null;
        }

        // ---- letting go ----

        public bool Lifted => TimeMs < liftedUntilMs;
        float LandStride => Lifted ? 1.45f : 1;
        /// <summary>In the fifth realm the ground under the feet answers, wherever that is.</summary>
        public bool DrawsGround => Terrain != null && Realm >= Realm.Spirit;
        public int LandWaitMs => (int)Math.Max(0, landReadyMs - TimeMs);
        /// <summary>Lets go of what is carried. The hand is heard on the next tick, like every other command.</summary>
        public void LooseLands() => wantsLand = true;

        void TryLoose()
        {
            wantsLand = false;
            if (Terrain == null || !KnowsBorrowing && !DrawsGround) return;
            if (Storming) { CatchBolt(); return; }
            if (!PlayerAlive || SoulOut || Dreaming || OnRiver || Riding || Rod != null || Batch != null || Trance != null || Tread != null || Action == PlayerAction.Dead) return;
            if (LandsHeld.Count == 0)
            {
                if (!DrawsGround) { Refuse("land_none"); return; }
                if (LandWaitMs > 0) { Refuse("land_wait"); return; }
                if (QiMilli < Terrain.DrawQi * 1000) { Refuse("land_qi"); return; }
                QiMilli -= Terrain.DrawQi * 1000;
                landReadyMs = TimeMs + Terrain.DrawMs;
                Unleash(GroundOf(Place), Terrain.DrawPercent, 0);
                return;
            }
            if (Saddled) StepDown();
            // Below the fifth realm one after the other. In it, all of them at once, and they lean on each other.
            int n = DrawsGround ? LandsHeld.Count : 1;
            for (int i = 0; i < n; i++)
            {
                Place land = LandsHeld[0];
                LandsHeld.RemoveAt(0);
                if (!LandsOwed.ContainsKey(land)) LandsOwed[land] = Day;
                Unleash(land, 100 + (n - 1) * Terrain.MixPercent, i * 350);
            }
            if (n > 1) Emit(EventKind.LandsMixed, PlayerPos, n);
        }

        int LandPower(Place land, int percent) => percent * (100 + Terrain.RealmPercent * Math.Max(0, (int)Realm - 1) + Terrain.TrustPercent * TrustOf(land)) / 100;

        void Unleash(Place land, int percent, int delayMs)
        {
            LandForce f = Terrain.Of(land);
            Vec2 way = (aimAt - PlayerPos).NormalizedOr(PlayerFacing);
            long from = TimeMs + delayMs;
            var k = new LandWork { Land = land, Way = way, Percent = LandPower(land, percent), StartMs = from, StrikeMs = from, GoneMs = from + 900, At = PlayerPos, Reach = f.Radius };
            switch (land)
            {
                case Place.Plain: k.GoneMs = from + (int)(f.Radius / GrassSpeed * 1000) / TickMs * TickMs; break;
                case Place.Coast: k.At = CastPoint(6); k.StrikeMs = from + 900; k.GoneMs = from + 1500; break;
                case Place.Town: k.GoneMs = from + 2 * TollMs + 600; break;
                case Place.Mount: k.At = CastPoint(7); k.StrikeMs = from + 750; k.GoneMs = from + 2600; break;
                case Place.Sky: liftedUntilMs = Math.Max(liftedUntilMs, from + LiftMs); k.StrikeMs = from + LiftMs; k.GoneMs = from + LiftMs + 500; break;
                case Place.Nether: k.GoneMs = from + NightMs; break;
            }
            LandWorks.Add(k);
            Emit(EventKind.LandLoosed, k.At, k.Percent, f.Key);
        }

        public const float GrassSpeed = 9, GrassHalf = 1.9f;
        public const int TollMs = 700, LiftMs = 1500, NightMs = 5000;
        const int NightGain = 35;

        /// <summary>Everything a land strikes with goes through here: whoever stands against the player, and all the small ones in the same place.</summary>
        void LandStrikes(LandWork k, int blow, Func<Vec2, bool> reaches, int share, int holdMs)
        {
            if (!k.done.Add(blow)) return;
            StrikeRunners(reaches);
            if (!EnemyAt(out Vec2 foe) || GreatUnder || !reaches(foe)) return;
            k.Blows++;
            int amount = Terrain.Of(k.Land).Damage * k.Percent / 100 * share / 100;
            if (amount > 0 && !StrikeFoe(amount, "land." + Terrain.Of(k.Land).Key)) return;
            if (holdMs > 0 && EnemyAt(out _)) HoldFoe(holdMs);
        }

        /// <summary>What weighs less than a mountain can be moved by one.</summary>
        void ShoveFoe(Vec2 by) { if (ShadeHere && !FightsGreat && !FightsWarden) ShadePos = Resolve(ShadePos + by, Tuning.DuelistRadius); }

        void RunLandWorks()
        {
            for (int i = 0; i < LandWorks.Count; i++)
            {
                LandWork k = LandWorks[i];
                if (TimeMs < k.StartMs) continue;
                LandForce f = Terrain.Of(k.Land);
                float girth = Tuning.DuelistRadius + FoeGirth;
                switch (k.Land)
                {
                    case Place.Plain:
                    {
                        float front = (TimeMs - k.StartMs) / 1000f * GrassSpeed;
                        bool In(Vec2 p) { Vec2 d = p - k.At; float along = d.X * k.Way.X + d.Y * k.Way.Y, aside = Math.Abs(d.X * k.Way.Y - d.Y * k.Way.X); return along <= front + girth && along >= front - 1.2f && aside <= GrassHalf + girth; }
                        StrikeRunners(In);
                        if (EnemyAt(out Vec2 foe) && In(foe)) { LandStrikes(k, 0, In, 100, f.HoldMs); ShoveFoe(k.Way * (GrassSpeed * Dt)); }
                        break;
                    }
                    case Place.Coast:
                        if (TimeMs < k.StrikeMs) { if (EnemyAt(out Vec2 pulled) && Vec2.Distance(pulled, k.At) <= k.Reach && Vec2.Distance(pulled, k.At) > 0.3f) ShoveFoe((k.At - pulled).NormalizedOr(Vec2.Zero) * (3.6f * Dt)); }
                        else if (!k.done.Contains(0)) { LandStrikes(k, 0, p => Vec2.Distance(p, k.At) <= k.Reach + girth, 100, f.HoldMs); foeWetUntilMs = Math.Max(foeWetUntilMs, TimeMs + 5000); Emit(EventKind.LandStruck, k.At, k.Blows, f.Key); }
                        break;
                    case Place.Town:
                        for (int n = 0; n < 3; n++) if (TimeMs >= k.StartMs + n * TollMs && !k.done.Contains(n)) { k.At = PlayerPos; LandStrikes(k, n, p => Vec2.Distance(p, k.At) <= k.Reach + girth, 34, f.HoldMs); Emit(EventKind.LandStruck, k.At, k.Blows, f.Key); }
                        break;
                    case Place.Mount:
                        if (TimeMs >= k.StrikeMs && !k.done.Contains(0)) { LandStrikes(k, 0, p => Vec2.Distance(p, k.At) <= k.Reach + girth, 100, f.HoldMs); Emit(EventKind.LandStruck, k.At, k.Blows, f.Key); }
                        break;
                    case Place.Sky:
                        if (TimeMs >= k.StrikeMs && !k.done.Contains(0)) { k.At = EnemyAt(out Vec2 below) && Vec2.Distance(below, PlayerPos) <= 9 ? below : PlayerPos; LandStrikes(k, 0, p => Vec2.Distance(p, k.At) <= k.Reach + girth, 100, f.HoldMs); Emit(EventKind.LandStruck, k.At, k.Blows, f.Key); }
                        break;
                    case Place.Nether:
                        if (!k.done.Contains(0)) LandStrikes(k, 0, p => Vec2.Distance(p, k.At) <= k.Reach + girth, 100, f.HoldMs);
                        break;
                }
                if (TimeMs >= k.GoneMs) { LandWorks.Remove(k); i--; }
            }
        }

        /// <summary>Whoever cannot see their own hands does not guard with them.</summary>
        int Benighted(int amount, Vec2 at) => LandWorks.Exists(k => k.Land == Place.Nether && TimeMs >= k.StartMs && Vec2.Distance(k.At, at) <= k.Reach) ? amount + amount * NightGain / 100 : amount;

        // ---- whoever comes for it ----

        bool IsDue(Place land) => LandsOwed.ContainsKey(land) && DaysOwed(land) >= Terrain.DueDays;
        public bool DueHere => Terrain != null && InLand && IsDue(Place);

        void TickCreditor()
        {
            if (CreditorOn)
            {
                if (!Hunted) CreditorOn = false; // something else took its place
                else if (Vec2.Distance(PlayerPos, ShadePos) > Terrain.CreditorLeave) { CreditorOn = false; Emit(EventKind.ShadeLost, ShadePos, 0, beast.Id); DropFighter(); }
                return;
            }
            if (!DueHere || !PlayerMoving || !Free || Road != null || Escorting || AtMount && NightOn || CreditorDay.TryGetValue(Place, out int day) && day == Day) return;
            LandForce f = Terrain.Of(Place);
            PlainMap m = LandMap;
            for (int i = 0; i < 16; i++)
            {
                Vec2 at = PlayerPos + Turned(PlayerFacing.NormalizedOr(new Vec2(1, 0)) * 4.6f, (float)((i % 2 == 0 ? 1 : -1) * (i / 2) * Math.PI / 8));
                if (!IsRoomAt(m, Floor, at, 0.6f) || !LineClear(PlayerPos, at) || LandMap.Lairs.Exists(l => Vec2.Distance(l.at, at) < 6)) continue;
                CreditorDay[Place] = Day;
                LeaveLair();
                int grown = (int)Realm;
                FoeDef c = f.Creditor;
                beast = new FoeDef { Id = c.Id, Move = c.Move, Hp = c.Hp * (100 + Terrain.CreditorHpPercent * grown) / 100, Damage = c.Damage * (100 + Terrain.CreditorDamagePercent * grown) / 100, TelegraphMs = c.TelegraphMs, RecoverMs = c.RecoverMs, Speed = c.Speed, Range = c.Range, Arc = c.Arc, Sight = c.Sight, Rush = c.Rush };
                ShadeHp = beast.Hp;
                ShadePos = at;
                creditorOf = Place;
                CreditorOn = true;
                WakeBeast();
                return;
            }
        }

        /// <summary>A debt beaten off is gone, but the land remembers how.</summary>
        void CreditorDown()
        {
            CreditorOn = false;
            lair = -1;
            LandsOwed.Remove(creditorOf);
            LandTrust[creditorOf] = Math.Max(0, TrustOf(creditorOf) - 1);
            Emit(EventKind.CreditorSettled, ShadePos, 0, "beaten");
        }

        /// <summary>It wants what it came for and nothing more.</summary>
        void CreditorTakes()
        {
            CreditorOn = false;
            DropFighter();
            LandsOwed.Remove(creditorOf);
            Years = Math.Max(1, Years - Terrain.CreditorYears);
            PlayerHp = Math.Max(1, MaxHp / 3);
            Emit(EventKind.CreditorSettled, PlayerPos, Terrain.CreditorYears, "taken");
        }

        void TickTerrain()
        {
            if (Terrain == null || Way == null) return;
            if (wantsLand) TryLoose();
            RunLandWorks();
            RunTread();
            if (!InLand) return;
            if (Hunted || Critters.Exists(c => c.Mood == FaunaMood.Stalk || c.Mood == FaunaMood.Crouch || c.Mood == FaunaMood.Pounce)) { TickCreditor(); return; } // a warning comes first, the view later
            if (KnowsBorrowing)
            {
                int near = LieNear(4.5f);
                if (near >= 0 && Heard.Add("lie." + Place.ToString().ToLowerInvariant() + "." + near)) Emit(EventKind.LieFound, LieSpot(Place, "lie." + near), 0, Terrain.Of(Place).Key);
                if (BreathesHere && breathToldDay != Day) { breathToldDay = Day; Emit(EventKind.GroundStirs, PlayerPos, 0, Terrain.Of(Place).Key); }
            }
            foreach (string spot in new[] { MoundSpot, StoneSpot, HollowSpot })
                if ((spot == MoundSpot ? AtPlain : spot == StoneSpot ? InTown : AtMount) && !Heard.Contains("seen." + spot) && Vec2.Distance(LieSpot(Place, spot), PlayerPos) <= 4) { Heard.Add("seen." + spot); Emit(EventKind.PlaceFound, LieSpot(Place, spot), 0, spot); }
            if (AtPlain && !Heard.Contains("seen.soilbearer") && Vec2.Distance(LieSpot(Place, TeacherSpot), PlayerPos) <= 5) { Heard.Add("seen.soilbearer"); Emit(EventKind.PlaceFound, LieSpot(Place, TeacherSpot), 0, "soilbearer"); }
            TickCreditor();
        }

        // ---- the fourth storm ----

        public bool AscendsToSpirit => Storming && !rifting && Realm == Realm.Soul && Terrain != null;
        int aidsSpent;
        /// <summary>How often the ground still catches a great bolt: once for every land that trusts the player.</summary>
        public int StormAids => Terrain == null ? 0 : Math.Max(0, TrustingLands - aidsSpent);
        BoltSize SizeOf(int number) => !AscendsToSpirit ? BoltSize.Plain : BoltsLeft == 0 ? BoltSize.Last : number % Terrain.GreatEvery == 0 ? BoltSize.Great : BoltSize.Plain;
        public float RadiusOf(Bolt b) => b.Size == BoltSize.Last ? 99 : b.Size == BoltSize.Great ? Terrain.GreatRadius : Way.BoltRadius;
        int WeightOf(Bolt b) => b.Size == BoltSize.Last ? Trial.Damage * Terrain.LastPercent / 100 : b.Size == BoltSize.Great ? Trial.Damage * Terrain.GreatPercent / 100 : Trial.Damage;

        /// <summary>The land takes it, and what it cannot hold comes up again as sparks.</summary>
        void CatchBolt()
        {
            if (!AscendsToSpirit) return;
            Bolt b = Bolts.Find(x => x.Size != BoltSize.Plain);
            if (b == null) { Refuse("land_no_bolt"); return; }
            if (StormAids == 0) { Refuse("land_no_aid"); return; }
            Place land = LendingLands[0];
            int n = 0;
            foreach (Place p in LendingLands) if (Trusts(p) && n++ == aidsSpent) land = p;
            aidsSpent++;
            Bolts.Remove(b);
            for (int i = 0; i < Terrain.GreatSparks; i++) Sparks.Add(new Spark { Position = Resolve(PlayerPos + Turned(new Vec2(0.7f, 0), (float)(i * 2 * Math.PI / Math.Max(1, Terrain.GreatSparks))), 0.1f), GoneMs = TimeMs + Way.SparkMs });
            Emit(EventKind.LandCaught, b.Position, StormAims(b), Terrain.Of(land).Key);
        }
        static int StormAims(Bolt b) => b.Size == BoltSize.Last ? 2 : 1;

        // ---- under the hill ----

        /// <summary>What became of the evening under the hill: lifted, entered, waited, or null.</summary>
        public string HillEnd => Heard.Contains("hill_end.lifted") ? "lifted" : Heard.Contains("hill_end.entered") ? "entered" : Heard.Contains("hill_end.waited") ? "waited" : null;
        public int HillClues { get { int n = 0; foreach (string s in new[] { "mound", "stone", "hollow" }) if (Heard.Contains("hill." + s)) n++; return n; } }
        public bool HillOwned => Heard.Contains("hill_owned");
        bool TeacherHere => Terrain != null && !IsHeir(Terrain.Teacher.Id) && !HasGone(Terrain.Teacher.Id);
        public bool IsSoilBearer(string id) => Terrain != null && id == Terrain.Teacher.Id;
        public bool CanLiftHill => HillOwned && HillEnd == null && AtPlain && Free && Reaches(MoundSpot) && LandsHeld.Contains(Place.Mount);
        public bool CanEnterHill => HillOwned && HillEnd == null && AtPlain && Free && Reaches(MoundSpot) && TeacherHere && TrustOf(Place.Plain) > 0 && Years > Terrain.EnterYears;
        public bool CanWaitHill => HillOwned && HillEnd == null && TeacherHere && Free;

        public bool EndHill(string how)
        {
            if (how == "lifted" ? !CanLiftHill : how == "entered" ? !CanEnterHill : !CanWaitHill) return false;
            Heard.Add("hill_end." + how);
            if (how == "lifted")
            {
                // It is not owed to the mountain: this is the one that was missing there.
                LandsHeld.Remove(Place.Mount);
                LandTrust[Place.Mount] = Terrain.TrustMost;
                Gain(Terrain.LiftItem, "given", Terrain.Teacher.Id);
            }
            else if (how == "entered")
            {
                Years = Math.Max(1, Years - Terrain.EnterYears);
                Heard.Add("gone." + Terrain.Teacher.Id);
                LandTrust[Place.Plain] = Terrain.TrustMost;
                Gain(Terrain.EnterItem, "given", Terrain.Teacher.Id);
            }
            else
            {
                foreach (Place p in LendingLands) if (TrustOf(p) > 0) LandTrust[p] = Math.Min(Terrain.TrustMost, TrustOf(p) + 1);
                Gain(Terrain.WaitItem, "given", Terrain.Teacher.Id);
            }
            return true;
        }

        /// <summary>A house that has been let out from under a hill sets one bowl more than it needs.</summary>
        public bool CanSup => HillEnd == "lifted" && AtPlain && Free && Reaches(MoundSpot) && (SupperDay < 0 || Day - SupperDay >= Terrain.SupperDays);
        public int SupperDay { get; internal set; } = -1;
        public void Sup() { if (!CanSup) return; SupperDay = Day; PassDays(1); SupperDay = Day; PlayerHp = MaxHp; QiMilli = MaxQi * 1000; }

        // ---- for tests and for the run that plays by itself ----

        public void RehearseBorrowing() { Heard.Add("land_taught"); Heard.Add("seen.soilbearer"); }
        public void RehearseLie(int i) => RehearseStand(LieSpot(Place, "lie." + i));
        public void RehearseHeld(Place land) { if (!LandsHeld.Contains(land)) LandsHeld.Add(land); }
        public void RehearseTrust(Place land, int trust) => LandTrust[land] = trust;
        public void RehearseCreditor() { LandsOwed[Place] = Day - Terrain.DueDays; CreditorDay.Remove(Place); }
        public void RehearseLandReady() => landReadyMs = 0;
        public void RehearseTreadDone() { while (Tread != null) { Tread.ShownUntilMs = 0; StepTaken(); } }
    }
}
