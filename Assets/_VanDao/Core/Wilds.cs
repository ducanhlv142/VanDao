using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    public enum RootState { Growing, Carried, Healer, Own, Herbalist, Seeker }
    public enum PatientState { Waiting, Well, Weak, Dead }

    /// <summary>What one place in the wilds is made of. Where each thing stands is decided by the seed, see World.Map.</summary>
    public sealed class WildPlaceDef
    {
        public int Columns, Nooks;
        public float RadiusMin, RadiusMax;
        /// <summary>Ways out. Those without a position are put somewhere by the seed.</summary>
        public readonly List<(Place to, Vec2? at)> Gates = new List<(Place, Vec2?)>();
        public readonly List<string> Points = new List<string>();
    }

    public sealed class WildsDef
    {
        public readonly Dictionary<Place, WildPlaceDef> Places = new Dictionary<Place, WildPlaceDef>();
        public readonly List<VillagerDef> People = new List<VillagerDef>();
        public readonly List<FoeDef> Foes = new List<FoeDef>();
        public string CollierId, SeekerId;
        public Vec2 LandingGate, SeekerInside;
        public TrialDef Storm;
        public PierDef Pier;
        public PlainDef Plain;
        public CoastDef Coast;
        public TownDef Town;
        public SkyDef Sky;
        public MountDef Mount;
        public NetherDef Nether;
        public DreamDef Dream;
        public KarmaDef Karma;
        public MarketDef Market;
        public AdeptsDef Adepts;
        public TerrainDef Terrain;
        public SteleDef Stele;
        public ArenaDef Arena;
        public HomeDef Home;
        public AnglingDef Angling;
        public FameDef Fame;
        public HurtDef Hurts;
        public FellowsDef Fellows;
        public VeinsDef Veins;
        public AlchemyDef Alchemy;
        public HaulDef Haul;
        public GreatsDef Greats;
        public FeudDef Feud;
        public SoulDef Soul;
        public InsightDef Insight;
        public CompanionsDef Beasts;
        public int BeastDays, RootDaysMin, RootDaysMore, PatientDays, WakeDays, RootCoins, LabourDays, KilnCoins, SeatDensity, SeatDays, RootProgress, SubPowder, SubDays, DownDays, DownCoins, RiftPeriod, RiftOpenDays, RiftDownDays, RiftYears, RiftProgress;

        public FoeDef Foe(string id) => Foes.Find(f => f.Id == id);

        public static WildsDef Parse(JsonObject o, CombatTuning tuning, Func<JsonObject, VillagerDef> person)
        {
            var d = new WildsDef();
            Vec2 Point(JsonObject p) => new Vec2(p.Float("x", 0.3f, tuning.Width - 0.3f), p.Float("y", 0.3f, tuning.WaterEdgeY - 0.3f));
            Place Wild(string s, string where) => Enum.TryParse(s, out Place p) && p.ToString() == s && p != Place.Crossing ? p : throw new DataException(where + ": no place " + s);
            int Ticks(JsonObject p, string key) { int ms = p.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            Vec2 Of(string key) { JsonObject p = o.Object(key); Vec2 v = Point(p); p.Done(); return v; }
            d.Pier = PierDef.Parse(o.Object("pier"), tuning);
            { JsonObject p = o.Object("landingGate"); d.LandingGate = new Vec2(p.Float("x", 0.3f, 99), p.Float("y", 0.3f, tuning.WaterEdgeY - 0.3f)); p.Done(); } // at the far end of the dock, see FolkCatalog
            d.SeekerInside = Of("seekerInside");
            JsonObject all = o.Object("places");
            foreach (string key in all.Keys)
            {
                JsonObject p = all.Object(key);
                var w = new WildPlaceDef { Columns = p.Int("columns", 0, 30), RadiusMin = p.Float("radiusMin", 0.2f, 2), RadiusMax = p.Float("radiusMax", 0.2f, 2), Nooks = p.Int("nooks", 0, 10) };
                foreach (object raw in p.List("gates"))
                {
                    var g = new JsonObject(raw, p.Where + ".gates[" + w.Gates.Count + "]");
                    w.Gates.Add((Wild(g.String("to"), g.Where), g.Has("x") ? Point(g) : (Vec2?)null));
                    g.Done();
                }
                if (w.Gates.Count == 0 || w.Gates[0].at == null) throw new DataException(p.Where + ".gates: the first way out needs a position");
                foreach (object raw in p.List("points")) w.Points.Add(raw as string ?? throw new DataException(p.Where + ".points: must hold text"));
                p.Done();
                Place place = Wild(key, all.Where);
                if (place < Place.Crossing || place >= Place.Dream) throw new DataException(all.Where + ": " + key + " is not in the wilds");
                d.Places[place] = w;
            }
            all.Done();
            foreach (Place p in new[] { Place.Forest, Place.Slope, Place.Cave, Place.Rift }) if (!d.Places.ContainsKey(p)) throw new DataException(o.Where + ".places: " + p + " is missing");
            foreach (object raw in o.List("people")) d.People.Add(person(new JsonObject(raw, o.Where + ".people[" + d.People.Count + "]")));
            d.Plain = PlainDef.Parse(o.Object("plain"), tuning, person);
            d.People.AddRange(d.Plain.People);
            d.Coast = CoastDef.Parse(o.Object("coast"), tuning, person);
            d.People.AddRange(d.Coast.People);
            d.Town = TownDef.Parse(o.Object("town"), tuning, person);
            d.People.AddRange(d.Town.People);
            d.Sky = SkyDef.Parse(o.Object("sky"), tuning, person);
            d.Veins = VeinsDef.Parse(o.Object("veins"), person, p => { FoeDef x = FoeDef.Read(p); p.Done(); return x; });
            foreach (RivalDef r in d.Veins.Rivals) d.People.Add(r.Person);
            d.People.AddRange(d.Sky.People);
            d.Alchemy = AlchemyDef.Parse(o.Object("alchemy"), d.People, trade => trade == "healer"); // she lives at the landing
            d.Haul = HaulDef.Parse(o.Object("haul"), d.People, trade => trade == "healer" || trade == "porter");
            d.Greats = GreatsDef.Parse(o.Object("greats"), new LandDef[] { d.Plain, d.Coast, d.Town });
            d.Feud = FeudDef.Parse(o.Object("feud"), person);
            d.People.AddRange(d.Feud.People);
            d.Soul = SoulDef.Parse(o.Object("soul"), person, (land, id) => (land == Place.Plain ? (LandDef)d.Plain : land == Place.Coast ? d.Coast : d.Town).Landmarks.Exists(l => l.Id == id));
            d.People.Add(d.Soul.Borrower);
            d.Insight = InsightDef.Parse(o.Object("insight"), person);
            d.People.AddRange(d.Insight.People);
            d.Beasts = CompanionsDef.Parse(o.Object("beasts"), person);
            d.People.Add(d.Beasts.Keeper);
            d.Mount = MountDef.Parse(o.Object("mount"), tuning, person);
            d.People.AddRange(d.Mount.People);
            foreach (PupilDef p in d.Mount.Pupils) d.People.Add(p.Person);
            d.Nether = NetherDef.Parse(o.Object("nether"), tuning, person);
            d.People.AddRange(d.Nether.People);
            d.People.AddRange(d.Nether.Late);
            d.Dream = DreamDef.Parse(o.Object("dream"), person);
            d.People.Add(d.Dream.Seller);
            d.Karma = KarmaDef.Parse(o.Object("karma"));
            d.Market = MarketDef.Parse(o.Object("market"));
            if (d.Karma.Foe(World.MaskFoe) == null) throw new DataException(o.Where + ".karma.foes: nobody is " + World.MaskFoe);
            if (d.Town.HourMs.Length == 0 || !d.Town.People.Exists(v => v.Trade == "fence")) throw new DataException(o.Where + ".town.people: nobody sits on the trapdoor");
            d.Adepts = AdeptsDef.Parse(o.Object("adepts"));
            d.Terrain = TerrainDef.Parse(o.Object("terrain"), person);
            d.People.Add(d.Terrain.Teacher);
            d.Stele = SteleDef.Parse(o.Object("stele"), person);
            d.People.Add(d.Stele.Person);
            d.Arena = ArenaDef.Parse(o.Object("arena"));
            d.Home = HomeDef.Parse(o.Object("home"), d.Alchemy, trade => World.LandingGivers.Contains(trade) || d.People.Exists(v => v.Trade == trade));
            d.Angling = AnglingDef.Parse(o.Object("angling"), person);
            d.People.Add(d.Angling.Person);
            d.Fame = FameDef.Parse(o.Object("fame"), person);
            d.People.Add(d.Fame.TellerPerson);
            d.People.Add(d.Fame.NamesakePerson);
            d.Hurts = HurtDef.Parse(o.Object("hurts"), person);
            d.People.Add(d.Hurts.Person);
            d.Fellows = FellowsDef.Parse(o.Object("fellows"), person, p => { FoeDef x = FoeDef.Read(p); p.Done(); return x; });
            foreach (FellowDef f in d.Fellows.All)
            {
                d.People.Add(f.Person);
                d.Adepts.People.Add(f.Person.Trade, new AdeptDef { Who = f.Person.Trade, Stage = f.Stage, Pace = f.Pace, Top = f.Top, Element = f.Element });
            }
            foreach (DreamerDef x in d.Dream.Dreamers) if (x.Trade != "fisher" && x.Trade != "porter" && !d.People.Exists(v => v.Trade == x.Trade)) throw new DataException(o.Where + ".dream.dreamers: nobody is the " + x.Trade);
            string Who(string trade) => (d.People.Find(v => v.Trade == trade) ?? throw new DataException(o.Where + ".people: nobody is the " + trade)).Id;
            d.CollierId = Who("collier");
            d.SeekerId = Who("seeker");
            foreach (object raw in o.List("foes"))
            {
                var f = new JsonObject(raw, o.Where + ".foes[" + d.Foes.Count + "]");
                FoeDef x = FoeDef.Read(f);
                f.Done();
                d.Foes.Add(x);
            }
            foreach (LandDef land in new LandDef[] { d.Plain, d.Coast, d.Town, d.Sky, d.Mount, d.Nether }) foreach (string id in land.Lairs) if (d.Foe(id) == null) throw new DataException(o.Where + "." + land.Key + ".lairs: no foe " + id);
            foreach (string id in new[] { "boar", "wisp", "stone", "mirror", World.Bandit }) if (d.Foe(id) == null) throw new DataException(o.Where + ".foes: no " + id);
            JsonObject s = o.Object("storm");
            d.Storm = new TrialDef { Bolts = s.Int("bolts", 1, 100), FirstGapMs = Ticks(s, "firstGapMs"), LastGapMs = Ticks(s, "lastGapMs"), Damage = s.Int("damage", 0, 100000) };
            s.Done();
            JsonObject n = o.Object("numbers");
            int N(string key, int min = 0) => n.Int(key, min, 100000);
            d.BeastDays = N("beastDays", 1); d.RootDaysMin = N("rootDaysMin", 1); d.RootDaysMore = N("rootDaysMore", 1); d.PatientDays = N("patientDays", 1); d.WakeDays = N("wakeDays"); d.RootCoins = N("rootCoins"); d.LabourDays = N("labourDays", 1);
            d.KilnCoins = N("kilnCoins"); d.SeatDensity = N("seatDensity"); d.SeatDays = N("seatDays", 1); d.RootProgress = N("rootProgress"); d.SubPowder = N("subPowder", 1); d.SubDays = N("subDays", 1); d.DownDays = N("downDays", 1); d.DownCoins = N("downCoins");
            d.RiftPeriod = N("riftPeriod", 1); d.RiftOpenDays = N("riftOpenDays", 1); d.RiftDownDays = N("riftDownDays", 1); d.RiftYears = N("riftYears"); d.RiftProgress = N("riftProgress");
            n.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>One place in one world. The same seed always draws the same map, so a save only needs the seed.</summary>
    public sealed class WildMap
    {
        public readonly List<Column> Solid = new List<Column>();
        public readonly List<Vec2> Nooks = new List<Vec2>(), Seats = new List<Vec2>();
        public readonly Dictionary<Place, Vec2> Gates = new Dictionary<Place, Vec2>();
        public readonly Dictionary<string, Vec2> Points = new Dictionary<string, Vec2>();
        public int Attempts;

        const float Apart = 2.4f, LairApart = 4.8f, Cell = 0.3f;

        public static WildMap Draw(string seed, Place place, WildPlaceDef def, List<Vec2> taken, CombatTuning tuning)
        {
            for (int attempt = 0; ; attempt++)
            {
                var r = new StableRandom(seed, "map", place.ToString(), attempt.ToString(CultureInfo.InvariantCulture));
                float slack = attempt < 60 ? 1 : (float)Math.Pow(0.97, attempt - 60); // whatever is asked for, it ends
                var m = new WildMap { Attempts = attempt };
                var busy = new List<Vec2>(taken);
                foreach (var g in def.Gates) if (g.at is Vec2 at) busy.Add(at);
                bool Put(out Vec2 v, float fromGates)
                {
                    for (int i = 0; i < 60; i++)
                    {
                        v = new Vec2(1.4f + r.Cm(tuning.Width - 2.8f), 1.3f + r.Cm(tuning.WaterEdgeY - 2.6f));
                        Vec2 at = v;
                        bool ok = !busy.Exists(b => Vec2.Distance(b, at) < Apart * slack);
                        if (ok && fromGates > 0) { foreach (Vec2 g in m.Gates.Values) ok &= Vec2.Distance(g, at) >= fromGates * slack; foreach (Vec2 g in taken) ok &= Vec2.Distance(g, at) >= fromGates * slack; }
                        if (ok) { busy.Add(v); return true; }
                    }
                    v = Vec2.Zero;
                    return false;
                }
                bool whole = true;
                foreach (var g in def.Gates) if (g.at is Vec2 at) m.Gates[g.to] = at; else { whole &= Put(out Vec2 v, 0); m.Gates[g.to] = v; }
                foreach (string p in def.Points) { whole &= Put(out Vec2 v, p == "lair" ? LairApart : 0); m.Points[p] = v; if (p == "seat") m.Seats.Add(v); }
                for (int i = 0; i < def.Nooks; i++) { whole &= Put(out Vec2 v, 0); m.Nooks.Add(v); }
                if (!whole) continue;
                for (int i = 0, tries = 0; i < def.Columns && tries < 400; tries++)
                {
                    var c = new Column { Position = new Vec2(0.8f + r.Cm(tuning.Width - 1.6f), 0.8f + r.Cm(tuning.WaterEdgeY - 1.6f)), Radius = def.RadiusMin + (float)((float)(r.Next(101) / 100f) * (float)(def.RadiusMax - def.RadiusMin)) };
                    if (busy.Exists(b => Vec2.Distance(b, c.Position) < c.Radius + 0.75f) || m.Solid.Exists(x => Vec2.Distance(x.Position, c.Position) < c.Radius + x.Radius + 0.9f)) continue;
                    m.Solid.Add(c);
                    i++;
                }
                if (m.AllReached(busy, new Vec2(tuning.Width, tuning.WaterEdgeY), tuning.PlayerRadius)) return m;
            }
        }

        /// <summary>One more way out of a map that is already drawn, somewhere free. Drawn apart, so nothing else in an older world moves.</summary>
        public void OpenGate(string seed, Place from, Place to, List<Vec2> taken, CombatTuning tuning) { var all = new Vec2(tuning.Width, tuning.WaterEdgeY); OpenGate(seed, from, to, taken, tuning, new Vec2(0.7f, 0.7f), new Vec2(all.X - 1.4f, all.Y - 1.4f), all); }

        /// <summary>The same inside a part of a floor of any size.</summary>
        public void OpenGate(string seed, Place from, Place to, List<Vec2> taken, CombatTuning tuning, Vec2 corner, Vec2 size, Vec2 floor)
        {
            var r = new StableRandom(seed, "gate", from.ToString(), to.ToString());
            var busy = new List<Vec2>(taken);
            busy.AddRange(Gates.Values); busy.AddRange(Points.Values); busy.AddRange(Nooks);
            for (int i = 0; ; i++)
            {
                float apart = 2 * (float)Math.Pow(0.99, Math.Max(0, i - 80));
                var at = new Vec2(corner.X + r.Cm(size.X), corner.Y + r.Cm(size.Y));
                if (busy.Exists(b => Vec2.Distance(b, at) < apart) || Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.75f) || !AllReached(new List<Vec2> { at }, floor, tuning.PlayerRadius)) continue;
                Gates[to] = at;
                return;
            }
        }

        /// <summary>Walks the whole floor from the first way in. A map where something cannot be walked to is never used.</summary>
        public bool AllReached(List<Vec2> places, Vec2 floor, float radius)
        {
            int w = (int)(floor.X / Cell), h = (int)(floor.Y / Cell);
            Vec2 At(int x, int y) => new Vec2((x + 0.5f) * Cell, (y + 0.5f) * Cell);
            // Each solid thing marks the few cells round it. Asking every cell about every thing took a second on the wide lands.
            var shut = new bool[w, h];
            foreach (Column c in Solid)
            {
                float reach = c.Radius + radius + 0.05f;
                int x1 = Math.Min(w - 1, (int)((c.Position.X + reach) / Cell) + 1), y1 = Math.Min(h - 1, (int)((c.Position.Y + reach) / Cell) + 1);
                for (int x = Math.Max(0, (int)((c.Position.X - reach) / Cell) - 1); x <= x1; x++)
                    for (int y = Math.Max(0, (int)((c.Position.Y - reach) / Cell) - 1); y <= y1; y++)
                        if (Vec2.Distance(c.Position, At(x, y)) < reach) shut[x, y] = true;
            }
            bool Open(int x, int y) { Vec2 p = At(x, y); return p.X >= radius && p.X <= floor.X - radius && p.Y >= radius && p.Y <= floor.Y - radius && !shut[x, y]; }
            var seen = new bool[w, h];
            var next = new Queue<(int x, int y)>();
            void Step(int x, int y) { if (x < 0 || y < 0 || x >= w || y >= h || seen[x, y] || !Open(x, y)) return; seen[x, y] = true; next.Enqueue((x, y)); }
            foreach (Vec2 g in Gates.Values) { Step((int)(g.X / Cell), (int)(g.Y / Cell)); break; }
            while (next.Count > 0) { var (x, y) = next.Dequeue(); Step(x + 1, y); Step(x - 1, y); Step(x, y + 1); Step(x, y - 1); }
            return places.TrueForAll(p => seen[Math.Min(w - 1, (int)(p.X / Cell)), Math.Min(h - 1, (int)(p.Y / Cell))]);
        }
    }

    /// <summary>
    /// The way up from the landing: a wood, a mountainside, a cave somebody lived in, and a crack in the rock that is not always open.
    /// What stands where, what lives there, what is found and what is true about it all come from the seed.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Null in a bare fight.</summary>
        public WildsDef Wilds { get; private set; }
        public readonly List<Villager> WildFolk = new List<Villager>();
        readonly Dictionary<Place, WildMap> maps = new Dictionary<Place, WildMap>();
        public readonly SortedDictionary<Place, int> Slain = new SortedDictionary<Place, int>();
        public RootState Root { get; internal set; }
        public PatientState Patient { get; internal set; }
        /// <summary>The day somebody else will have taken the root, and the day the patient cannot wait any longer. -1 until the player has heard of either.</summary>
        public int RootDay { get; internal set; } = -1;
        public int PatientDay { get; internal set; } = -1;

        public bool InWilds => Place > Place.Crossing;
        public bool InRift => Place == Place.Rift;
        /// <summary>Something that lives here is after the player.</summary>
        public bool Hunted { get; private set; }
        FoeDef beast;
        bool rifting;

        void SettleWilds(WildsDef def)
        {
            Wilds = def;
            foreach (VillagerDef v in def.People) WildFolk.Add(new Villager(v));
            SettleMount();
        }

        // ---- what this world is like ----

        int Fate(string matter, int count) => new StableRandom(Seed, "wilds", matter).Next(count);
        /// <summary>0: a deer in a snare. 1: a small grave. 2: a pack somebody left.</summary>
        public int ForestEvent => Fate("event", 3);
        /// <summary>What the rift asks for. 0: one's own reflection. 1: the one who guards it. 2: a storm.</summary>
        public int RiftKind => Fate("rift", 3);
        public int Tenant => Fate("tenant", 3);
        RootState Taker => Fate("taker", 2) == 0 || Heard.Contains("seeker_gone") ? RootState.Herbalist : RootState.Seeker;
        public FoeDef BeastOf(Place p) => p != Place.Forest && p != Place.Slope ? null : Wilds.Foe((Fate("beast", 2) == 0) == (p == Place.Forest) ? "boar" : "wisp");

        public WildMap Map(Place p)
        {
            if (maps.TryGetValue(p, out WildMap m)) return m;
            if (p == Place.Pier) return maps[p] = Pier.Map();
            if (p >= Place.Plain) return maps[p] = MapOf(StateOf(p)).Ground;
            var taken = new List<Vec2>();
            foreach (Villager v in WildFolk)
                if (p == Place.Forest && v.Def.Id == Wilds.CollierId || p == Place.Slope && v.Def.Id == Wilds.SeekerId) taken.Add(v.Def.Work);
            if (p == Place.Cave) taken.Add(Wilds.SeekerInside);
            m = maps[p] = WildMap.Draw(Seed, p, Wilds.Places[p], taken, Tuning);
            if (p == Place.Slope) m.OpenGate(Seed, p, Place.Plain, taken, Tuning);
            return m;
        }

        /// <summary>Which bundle lies in which hollow. There are more bundles than hollows, so every world lacks something.</summary>
        void DealWilds()
        {
            maps.Clear();
            plainState = coastState = townState = skyState = mountState = netherState = shownLand = null;
            ResetMount();
            ResetNether();
            ResetKarma();
            ResetTerrain();
            ResetStele();
            ResetMarket();
            ResetArena();
            ResetHome();
            ResetAngling();
            ResetFame();
            ResetHurts();
            ResetFellows();
            Dream = null; DreamSand = DreamRuns = DreamDeep = 0;
            if (Goods == null || Wilds == null) return;
            Deal(Goods.Bundles, new StableRandom(Seed, "wilds", "finds"), Place.Crossing);
            Deal(Goods.PlainBundles, new StableRandom(Seed, "plain", "finds"), Place.Plain);
            Deal(Goods.CoastBundles, new StableRandom(Seed, "coast", "finds"), Place.Coast);
            Deal(Goods.TownBundles, new StableRandom(Seed, "town", "finds"), Place.Town);
            Deal(Goods.SkyBundles, new StableRandom(Seed, "sky", "finds"), Place.Sky);
            Deal(Goods.MountBundles, new StableRandom(Seed, "mount", "finds"), Place.Mount);
            Deal(Goods.NetherBundles, new StableRandom(Seed, "nether", "finds"), Place.Nether);
        }

        /// <summary>For one wide land, or for everything on the way up the mountain.</summary>
        void Deal(List<Bundle> bundles, StableRandom r, Place land)
        {
            var left = new List<Bundle>(bundles);
            foreach (SpotState s in Spots)
            {
                if (s.Def.Nook < 0 || (s.Def.Place >= Place.Plain ? s.Def.Place : Place.Crossing) != land) continue;
                int i = r.Next(left.Count);
                s.Items.Clear();
                s.Items.AddRange(left[i].Items);
                s.Coins = left[i].Coins;
                left.RemoveAt(i);
            }
        }

        bool IsInWilds(Villager v) => IsFellow(v.Def.Id) ? FellowHere(v.Def.Id) : PupilOf(v.Def.Id) is Pupil pupil ? PupilHere(pupil) : v.Def.Trade == NetherDef.DikeSon && DikeEmpty ? false : IsLate(v.Def.Id) ? LateHere(v.Def.Id) : LandOf(v.Def.Id) is LandDef land ? Place == land.Place && !HasGone(v.Def.Id) && !(IsAngler(v.Def.Id) && AnglerAway) && !(IsNamesake(v.Def.Id) && !NamesakeHere) && (!IsCarter(v.Def.Id) || CartHere) && (land != Town || IsUp(v.Def)) && (!IsFeudFolk(v.Def.Id) || FeudBegun) && (!IsBorrower(v.Def.Id) || BorrowEnd == "called") && (Veins.Rival(v.Def.Id) is null || RivalId != v.Def.Id && SitterAt(Place, SeatOf(Veins.Rival(v.Def.Id))) != null) : v.Def.Id == Wilds.CollierId ? Place == Place.Forest : !Heard.Contains("seeker_gone") && Place == (Heard.Contains("seeker_in") ? Place.Cave : Place.Slope);

        void TickWildFolk()
        {
            if (!InWilds) return;
            foreach (Villager v in WildFolk)
            {
                if (!IsHere(v)) continue;
                if (PupilOf(v.Def.Id) is Pupil p && (p.Moving || p == Lesson?.With || NightOn)) { v.Position = p.Position; v.Facing = p.Facing; v.Moving = p.Moving; continue; }
                v.Moving = false;
                v.Position = InLand ? LandSpotOf(v.Def) : Place == Place.Cave ? Wilds.SeekerInside : v.Def.Work;
                Vec2 to = PlayerPos - v.Position;
                v.Facing = v.Def.Id == Insight.Sitter.Id && TeaEnd != "turned" ? new Vec2(0, 1) : to.Length <= Tuning.TalkRange && !IsCarter(v.Def.Id) ? to.NormalizedOr(v.Facing) : IsCarter(v.Def.Id) ? CartHeading : new Vec2(0, -1); // he watches the road, not his back
            }
        }

        // ---- walking ----

        public const float WildReach = 1.1f;
        public bool CaveOpen => Heard.Contains("cave_open");
        public int RiftOpensIn { get { for (int i = 0; ; i++) if ((Day + i + Fate("phase", Wilds.RiftPeriod)) % Wilds.RiftPeriod < Math.Min(Wilds.RiftPeriod, Wilds.RiftOpenDays)) return i; } }
        public bool RiftOpen => RiftOpensIn == 0;

        /// <summary>Running from a beast is allowed. Leaving in the middle of a trial is not.</summary>
        public bool CanWalk => Wilds != null && PlayerAlive && Action == PlayerAction.None && Sword == SwordLeg.None && (Hunted ? !rifting && Place != Place.Rift : Chased || IsSafePoint) && Duelist != DuelistState.Idle && Sister != SisterState.Following;

        internal Dictionary<Place, Vec2> GatesHere => AtLanding ? landingGates ??= new Dictionary<Place, Vec2> { [Place.Forest] = Wilds.LandingGate, [Place.Pier] = Pier.LandingGate, [Place.Plain] = Plain.LandingGate } : Map(Place).Gates;
        Dictionary<Place, Vec2> landingGates;
        public bool CanWalkTo(Place to) => CanWalk && (AtLanding || InWilds) && GatesHere.ContainsKey(to) && (to != Place.Cave || CaveOpen) && (to != Place.Rift || RiftOpen);

        public void WalkTo(Place to)
        {
            if (!CanWalkTo(to) || Vec2.Distance(PlayerPos, GatesHere[to]) > WildReach) return;
            bool over = AtNether;
            ComeTo(to);
            if (over) PassDays(Nether.BackDays); // it was longer than it seemed
        }

        void ComeTo(Place to)
        {
            LeaveHome();
            LeaveHaul();
            LeaveRoad();
            LeaveTerrain();
            LeaveReading();
            QuietArray();
            QuietMount();
            QuietNether();
            Place from = Place;
            if (Shade != ShadePhase.None) SetShade(ShadePhase.None);
            beast = null;
            Hunted = false;
            lair = -1;
            Watch.Clear();
            Place = to;
            Flew = false;
            QuietSteed();
            Gazing = Riding = false;
            Waves.Clear();
            ClearArts();
            Vec2 gate = GatesHere.TryGetValue(from, out Vec2 back) ? back : new List<Vec2>(GatesHere.Values)[0];
            PlayerFacing = (Floor * 0.5f - gate).NormalizedOr(new Vec2(1, 0));
            PlayerPos = Resolve(gate + PlayerFacing * 0.5f, Tuning.PlayerRadius);
            if (to == Place.Plain && from == Place.Sky) PlayerPos = Resolve(UpdraftAt + new Vec2(0, -0.6f), Tuning.PlayerRadius);
            if (to == Place.Plain && from == Place.Mount) PlayerPos = Resolve(StairAt + new Vec2(0.7f, -0.3f), Tuning.PlayerRadius);
            if (to == Place.Plain && from == Place.Nether) PlayerPos = Resolve(FordAt + new Vec2(0.7f, -0.5f), Tuning.PlayerRadius);
            PlayerMoving = false;
            buffered = Command.None;
            if (to < Place.Dream) Heard.Add("been." + to); // the wide lands remember by their maps
            if (to == Place.Forest) HearOfRoot();
            if (to == Place.Cave) ComeHome();
            TickWildFolk(); // everybody is already where they belong
            MeetBeast();
        }

        /// <summary>What a hand can reach here besides chests and people: "gate.Forest", "root", "event", "seat", "wall", "heart", or null.</summary>
        public string WildThing
        {
            get
            {
                if (Wilds == null || !AtLanding && !InWilds || !CanWalk) return null;
                string near = null;
                float best = WildReach;
                void Try(string id, Vec2 at) { if (IsSunk(at)) return; float d = Vec2.Distance(PlayerPos, at); if (d <= best) { best = d; near = id; } }
                foreach (var g in GatesHere) Try("gate." + g.Key, g.Value);
                if (AtPier)
                {
                    foreach (var p in Map(Place).Points) if (!Hunted || p.Key.StartsWith("seal", StringComparison.Ordinal)) Try(p.Key, p.Value);
                    return near ?? (!Hunted && Vec2.Distance(PlayerPos, WardenAt) <= Pier.TalkReach ? "warden" : null);
                }
                if (InWilds && !Hunted && !Chased)
                    foreach (var p in Map(Place).Points)
                        if (p.Key == "lair" || p.Key == "root" && Root != RootState.Growing && (Heard.Contains("root_trace") || Root != RootState.Herbalist && Root != RootState.Seeker) || p.Key == "event" && EventDone || p.Key == "heart" && Heard.Contains("rift_done") && !RiftGiftWaits) continue;
                        else Try(p.Key, p.Value);
                ReachForHome(Try);
                if (AtPlain && Sky != null && Way != null && !Hunted) Try("updraft", UpdraftAt);
                if (AtPlain && Mount != null && Way != null && !Hunted) Try("stair", StairAt);
                if (AtPlain && Nether != null && Way != null && !Hunted) Try("ford", FordAt);
                if (AtMount && !Hunted) ReachForStones(Try);
                if (AtNether && !Hunted) ReachForPosts(Try);
                if (OverVein && Veins != null && !Hunted && !Chased)
                {
                    List<Vec2> eyes = VeinOf(Place).Eyes;
                    for (int i = 0; i < eyes.Count; i++) if (HasFound(Place, i)) Try("eye." + i, eyes[i]);
                    if (Alchemy != null) ReachForHerbs(Try);
                    ReachForHaul(Try);
                    ReachForGreat(Try);
                    if (near == null) ReachForBeasts(Try);
                    if (near == null) ReachForInsight(Try); // whatever else lies there comes first
                }
                if (InLand && !Hunted && !Chased && near == null) { ReachForTerrain(Try); ReachForStele(Try); ReachForArena(Try); ReachForPool(Try); ReachForPoster(Try); ReachForTent(Try); ReachForCairns(Try); }
                if (InLand && !Hunted && !Chased) ReachForCritters(Try);
                if (InLand && Greats != null && Beasts != null && !Hunted) { ReachForFortune(Try); ReachForSphinx(Try); }
                return near;
            }
        }

        bool Reaches(string thing) => WildThing == thing;
        public bool AtSeat => Free && Place == Place.Cave && Vec2.Distance(PlayerPos, Map(Place.Cave).Points["seat"]) <= WildReach;

        // ---- what lives here ----

        internal void MeetBeast(bool loaded = false)
        {
            if (AtPier) { MeetWarden(); return; }
            if (InLand) { exploredFrom = loaded ? CellHere : -1; TickLand(); return; } // a save is what was seen, not what could be seen from there
            if (!InWilds || Way == null || BeastOf(Place) == null || Slain.TryGetValue(Place, out int day) && Day - day < Wilds.BeastDays) return;
            beast = BeastOf(Place);
            ShadeHp = beast.Hp;
            ShadePos = Map(Place).Points["lair"];
            ShadeFacing = new Vec2(-1, 0);
            SetShade(ShadePhase.Idle);
        }

        internal void WakeBeast()
        {
            TrialHits = Charge = 0;
            if (FightsWarden) WardenWakes();
            if (FightsGreat) Heard.Add("great_known." + beast.Id);
            SetShade(ShadePhase.Chase);
            Emit(EventKind.ShadeCame, ShadePos, 0, "beast." + beast.Id);
        }

        /// <summary>It is behind the player before the blade is back.</summary>
        void Blink()
        {
            Vec2 away = (PlayerPos - ShadePos).NormalizedOr(new Vec2(1, 0)), best = ShadePos;
            foreach (Vec2 way in new[] { away, new Vec2(-away.Y, away.X), new Vec2(away.Y, -away.X), away * -1 })
            {
                Vec2 at = Resolve(PlayerPos + way * 4.4f, Tuning.DuelistRadius);
                if (AtSky && LandMap.Sky.Nearest(at, out _) != LandMap.Sky.Nearest(ShadePos, out _)) continue; // not to another island, where no blade reaches it
                if (Vec2.Distance(at, PlayerPos) > Vec2.Distance(best, PlayerPos) + 0.05f) best = at;
            }
            ShadePos = best;
            SetShade(ShadePhase.Chase);
        }

        void BeastDown(FoeDef fallen)
        {
            if (fallen == Pier?.Foe) { WardenKneels(); return; }
            if (fallen.Move == "great") { GreatFalls(fallen); return; }
            bool trial = rifting;
            Hunted = rifting = false;
            beast = null;
            if (RoadDuelling) { RoadFoeDown(); return; }
            if (CreditorOn) { CreditorDown(); return; }
            if (RaidOn) { FighterDown(); return; }
            if (trial) { RiftWon(); return; }
            if (InLand) { LairDown(fallen); return; }
            Slain[Place] = Day;
            Heard.Add("slew." + fallen.Id);
            if (fallen.Id == "boar" && Goods != null) Gain("heal.meat", "found", null);
            if (fallen.Id == "wisp") QiMilli = MaxQi * 1000; // what it was made of goes somewhere
        }

        /// <summary>Nobody dies up here either, but somebody has to carry the player down, and that takes days.</summary>
        void WildDown()
        {
            if (AtPier) { PierDown(); return; }
            if (InLand) { LandDown(); return; }
            bool rift = Place == Place.Rift, held = GuardId != null, deer = Heard.Contains("event_yes") && ForestEvent == 0;
            EndTrial();
            PassDays(rift ? held ? 1 : Wilds.RiftDownDays : deer ? 1 : Wilds.DownDays);
            if (rift && !held) Years = Math.Max(1, Years - 1);
            if (!rift && !deer) { Coins -= Math.Min(Coins, Wilds.DownCoins); Heard.Add("carried"); }
            ComeTo(rift ? Place.Slope : Place.Landing);
            PlayerHp = Math.Max(1, MaxHp / 3);
            Emit(EventKind.TrialEnded, PlayerPos, 0, rift ? held ? "wild_rift_held" : "wild_rift_alone" : deer ? "wild_deer" : "wild_carried");
        }

        // ---- the root ----

        internal void HearOfRoot()
        {
            if (RootDay >= 0 || Wilds == null) return;
            RootDay = Day + Wilds.RootDaysMin + Fate("root", Wilds.RootDaysMore);
            PatientDay = RootDay + Wilds.PatientDays;
        }

        void DaysOfWilds()
        {
            if (Wilds == null || RootDay < 0) return;
            if (Root == RootState.Growing && Day >= RootDay) Root = Taker;
            if (Patient == PatientState.Waiting && Day >= PatientDay) { Patient = PatientState.Dead; PatientDay = Day; }
        }

        public void PickRoot() { if (Reaches("root") && Root == RootState.Growing) Root = RootState.Carried; }
        public void SeeRootGone() { if (Reaches("root")) Heard.Add("root_trace"); }

        bool Holds(RootState who) => Free && Root == who;
        public bool CanBuyRoot(RootState from) => Holds(from) && Coins >= Wilds.RootCoins;
        public void BuyRoot(RootState from) { if (CanBuyRoot(from)) { Coins -= Wilds.RootCoins; Root = RootState.Carried; } }
        public void WorkForRoot(RootState from) { if (Holds(from)) { Root = RootState.Carried; PassDays(Wilds.LabourDays); } }
        /// <summary>He gives it away only to somebody he has seen put a sword down.</summary>
        public bool AskForRoot() { if (!Holds(RootState.Herbalist) || !Remembers(MemoriesOf(Herbalist), "saw_peace")) return false; Root = RootState.Carried; return true; }
        string Herbalist => Villagers.Find(v => v.Def.Trade == "herbalist")?.Def.Id;

        public bool CanGiveRoot => Holds(RootState.Carried) && Patient == PatientState.Waiting;
        public bool CanGiveSubstitute => Free && Patient == PatientState.Waiting && Heard.Contains("sub_ready");
        public void Cure(bool root)
        {
            if (root ? !CanGiveRoot : !CanGiveSubstitute) return;
            if (root) Root = RootState.Healer;
            Patient = root ? PatientState.Well : PatientState.Weak;
            PatientDay = Day;
        }
        /// <summary>There is something to be told about the person across the river.</summary>
        public bool PatientHasNews => RootDay >= 0 && Patient != PatientState.Waiting && Heard.Contains("root_asked") && !Heard.Contains("patient_told") && (Patient == PatientState.Dead || Day >= PatientDay + Wilds.WakeDays);

        // ---- the cave ----

        public bool HasGlove => Goods != null && Bag.Exists(i => i.Def.Id == "hands.glove");
        public void OpenCave() { if (Free) Heard.Add("cave_open"); }
        public void GiveGlove() { if (Free && Bag.Find(i => i.Def.Id == "hands.glove") is Item g) { Lose(g); Heard.Add("glove_given"); OpenCave(); } }
        public bool ColdCollier => ForestEvent == 1 && Heard.Contains("event_no");

        /// <summary>One day at the kiln. He talks to people who work, and to people who robbed a grave he talks a day later.</summary>
        public void Kiln()
        {
            if (!Free) return;
            Coins += Wilds.KilnCoins;
            PassDays(1);
            if (ColdCollier && Heard.Add("kiln_once")) return;
            Heard.Add("kiln_done");
        }

        public bool CanSitInCave => AtSeat && CanPractise;
        /// <summary>Walls help, but it is somebody at the mouth who keeps the qi from turning.</summary>
        public bool SitInCave()
        {
            if (!CanSitInCave) return false;
            bool turned = !Heard.Contains("seeker_in") && !Watched && Chance("cave").Next(100) < Paths.BacklashPercent;
            Practise(Wilds.SeatDensity, Wilds.SeatDays, turned ? 50 : 100);
            PassDays(Wilds.SeatDays);
            if (turned) PlayerHp = Math.Max(1, PlayerHp - Paths.BacklashHp);
            return turned;
        }
        public void RestInCave() { if (AtSeat) PassDays(1); }

        public bool CanEatRoot => AtSeat && Root == RootState.Carried && CanGrow;
        public void EatRoot()
        {
            if (!CanEatRoot) return;
            Root = RootState.Own;
            HasPill = true;
            Take("pill", Wilds.RootProgress);
            PassDays(1);
        }

        int Powders => Goods == null ? 0 : Bag.FindAll(i => i.Def.Id == "heal.powder").Count;
        public bool KnowsSubstitute => Heard.Contains("sub_recipe") && !Heard.Contains("sub_ready") && Patient == PatientState.Waiting;
        public bool CanBrew => AtSeat && KnowsSubstitute && Powders >= Wilds.SubPowder;
        public void Brew()
        {
            if (!CanBrew) return;
            for (int i = 0; i < Wilds.SubPowder; i++) Lose(Bag.Find(x => x.Def.Id == "heal.powder"));
            Heard.Add("sub_ready");
            PassDays(Wilds.SubDays);
        }

        // ---- something small in the wood ----

        public bool EventDone => Heard.Contains("event_yes") || Heard.Contains("event_no");
        public void AnswerEvent(bool yes)
        {
            if (!Reaches("event") || EventDone) return;
            Heard.Add(yes ? "event_yes" : "event_no");
            if (yes) return;
            if (ForestEvent == 0) Coins += 4;
            else if (ForestEvent == 1 && Goods != null) { Gain("heal.rice", "found", null); Gain("heal.rice", "found", null); }
            else if (ForestEvent == 2) Coins += 6;
        }
        public bool CanDeliverPack => Free && ForestEvent == 2 && Heard.Contains("event_yes") && !Heard.Contains("pack_given");
        public void DeliverPack() { if (CanDeliverPack) { Heard.Add("pack_given"); Coins += 5; } }

        // ---- for the automatic run only ----

        public void RehearseWilds() { Heard.Add("cave_open"); while (!RiftOpen) PassDays(1); }
        public void RehearseGate(Place to) => RehearseStand(GatesHere[to]);
        public void RehearseStand(Vec2 at) => PlayerPos = Resolve(at, Tuning.PlayerRadius);
        public void RehearseHealth() => PlayerHp = MaxHp;
        public void RehearseQi() => QiMilli = MaxQi * 1000;
        /// <summary>To a bed of herbs, at a moment when it is open. The one that wants the sight still has to be looked at.</summary>
        public void RehearseBed(int i)
        {
            (HerbDef herb, Vec2 at) = HerbsOf(Place).Beds[i];
            if (InTown && Hour == TownHour.Night && herb.Need != HerbNeed.Night) PassDays(1);
            if (InTown) { WaitHour(herb.Need == HerbNeed.Night ? TownHour.Night : TownHour.Dusk); Watch.Clear(); }
            for (int k = 0; k < LandMap.Lairs.Count; k++) LairDays[k] = Day;
            if (AtCoast) WaitTide(TidePhase.Low);
            if (herb.Need == HerbNeed.Tide)
            {
                int round = 0;
                foreach (int ms in Coast.PhaseMs) round += ms;
                while (TideMs < round - 100 && !(DepthAt(at) > 0.02f && !IsSunk(at))) TideMs += 100;
            }
            RehearseQi();
            RehearseStand(at);
        }
        /// <summary>To an eye that is known, open and has nobody at it.</summary>
        public void RehearseEye(int i)
        {
            Heard.Add("eye." + EyeId(Place, i));
            for (int k = 0; k < 60; k++)
            {
                if (AtCoast) WaitTide(TidePhase.Low);
                if (InTown && Hour == TownHour.Night) PassDays(1);
                if (InTown) WaitHour(TownHour.Dusk);
                if (AtPlain) LairDays[DrinkerOf(i)] = Day;
                if (ShutAt(Place, i)) EyeFlags.Remove(EyeId(Place, i));
                if (i == 0 || StateOfEye(Place, i) == EyeState.Open && SitterAt(Place, i) == null) break;
                PassDays(1);
            }
            RehearseQi();
            RehearseStand(VeinOf(Place).Eyes[i]);
        }

        // ---- the rift ----

        public bool CanEnterTrial => Free && InRift && !Heard.Contains("rift_done") && Reaches("heart");
        public void BeginRift()
        {
            if (!CanEnterTrial) return;
            StartTrial();
            rifting = true;
            if (RiftKind == 2)
            {
                pillWorking = false;
                boltsAll = BoltsLeft = Wilds.Storm.Bolts;
                Storming = true;
                nextBoltMs = TimeMs + Wilds.Storm.FirstGapMs;
                trialEndMs = -1;
                Emit(EventKind.StormCame, PlayerPos, boltsAll);
                return;
            }
            beast = Wilds.Foe(RiftKind == 0 ? "mirror" : "stone");
            ShadeHp = beast.Hp;
            ShadePos = Resolve(PlayerPos + new Vec2(PlayerPos.X > Tuning.Width / 2 ? -4 : 4, 0.6f), Tuning.DuelistRadius);
            WakeBeast();
        }

        void RiftWon()
        {
            Heard.Add("rift_done");
            Heard.Add("rift_saw." + RiftKind);
            PlayerHp = Math.Min(MaxHp, PlayerHp + MaxHp / 2);
            Emit(EventKind.TrialEnded, PlayerPos, 0, "rift_won");
        }

        public bool RiftGiftWaits => InRift && Heard.Contains("rift_done") && !Heard.Contains("rift_gift");
        /// <summary>One of three, once.</summary>
        public void TakeRiftGift(string what)
        {
            if (!RiftGiftWaits) return;
            Heard.Add("rift_gift");
            if (what == "charm") Gain(ItemCatalog.RiftCharm, "found", null);
            else if (what == "years") Years += Wilds.RiftYears;
            else Take("deed", Wilds.RiftProgress);
        }
    }

    /// <summary>Boards, prompts and talk that belong to the way up the mountain.</summary>
    public sealed partial class GameFlow
    {
        static string PlaceKey(Place p) => p.ToString().ToLowerInvariant();

        string WildPrompt(string thing)
        {
            if (World.AtPier && !thing.StartsWith("gate.", StringComparison.Ordinal)) return PierPrompt(thing);
            if (thing.StartsWith("eye.", StringComparison.Ordinal)) return T("ui.prompt.eye") + T(EyeKey(World.Place, thing[4] - '0'));
            if (IsHaulThing(thing)) return HaulPrompt(thing);
            if (IsGreatThing(thing)) return GreatPrompt(thing);
            if (IsFaunaThing(thing)) return FaunaPrompt(thing);
            if (IsInsightThing(thing)) return InsightPrompt(thing);
            if (IsTerrainThing(thing)) return TerrainPrompt(thing);
            if (IsSteleThing(thing)) return StelePrompt(thing);
            if (thing == VanDao.Core.World.ArenaSpot) return ArenaSpotPrompt;
            if (IsHomeThing(thing)) return HomePrompt(thing);
            if (thing == VanDao.Core.World.PoolSpot) return PoolPrompt;
            if (IsTentThing(thing)) return TentPrompt(thing);
            if (thing == VanDao.Core.World.PosterSpot) return T(World.NoteWaits(World.Place) ? "ui.prompt.poster.note" : World.Wanted.Count > 0 ? "ui.prompt.poster.wanted" : "ui.prompt.poster");
            if (IsCairn(thing)) return T("ui.prompt.cairn");
            if (IsOldThing(thing)) return T("ui.prompt.beast." + thing.Substring(9));
            if (thing == "furnace" || thing.StartsWith("herb.", StringComparison.Ordinal)) return AlchemyPrompt(thing);
            if (thing.StartsWith("mstone.", StringComparison.Ordinal)) return T("ui.prompt.wild.mstone_" + World.Stones[thing[7] - '0'].ToString().ToLowerInvariant());
            if (thing.StartsWith("npost.", StringComparison.Ordinal)) return T("ui.prompt.wild.npost");
            if (!thing.StartsWith("gate.", StringComparison.Ordinal)) return T(thing == "event" ? "ui.prompt.wild.event_" + World.ForestEvent : thing == "root" && World.Root != RootState.Growing ? "ui.prompt.wild.root_gone" : "ui.prompt.wild." + thing);
            var to = (Place)Enum.Parse(typeof(Place), thing.Substring(5));
            string key = to == Place.Cave && !World.CaveOpen || to == Place.Rift && !World.RiftOpen ? ".shut" : World.Hunted || World.Chased ? ".flee" : "";
            if (World.AtSky) return T("ui.prompt.wild.to_plain_sky");
            if (World.AtMount) return T("ui.prompt.wild.to_plain_mount");
            if (World.AtNether) return T("ui.prompt.wild.to_plain_nether");
            return T("ui.prompt.wild.to_" + PlaceKey(to)) + (key == "" ? "" : " " + T(key == ".shut" ? "ui.prompt.wild.shut" : "ui.prompt.wild.flee"));
        }

        void TouchWild(string thing)
        {
            World w = World;
            WildsDef d = w.Wilds;
            if (w.AtPier && !thing.StartsWith("gate.", StringComparison.Ordinal)) { TouchPier(thing); return; }
            if (thing.StartsWith("eye.", StringComparison.Ordinal)) { TouchEye(thing[4] - '0'); return; }
            if (IsHaulThing(thing)) { TouchHaul(thing); return; }
            if (IsGreatThing(thing)) { TouchGreat(thing); return; }
            if (IsFaunaThing(thing)) { TouchFauna(thing); return; }
            if (IsInsightThing(thing)) { TouchInsight(thing); return; }
            if (IsTerrainThing(thing)) { TouchTerrain(thing); return; }
            if (IsSteleThing(thing)) { TouchStele(thing); return; }
            if (thing == VanDao.Core.World.ArenaSpot) { TouchArenaSpot(); return; }
            if (IsHomeThing(thing)) { TouchHome(thing); return; }
            if (thing == VanDao.Core.World.PoolSpot) { OpenPool(); return; }
            if (thing == VanDao.Core.World.PosterSpot) { OpenPoster(); return; }
            if (IsTentThing(thing)) { TouchTent(thing); return; }
            if (IsCairn(thing)) { TouchCairn(thing); return; }
            if (IsOldThing(thing)) { TouchOldThing(thing.Substring(9)); return; }
            if (thing == "furnace" || thing.StartsWith("herb.", StringComparison.Ordinal)) { TouchAlchemy(thing); return; }
            if (thing == "updraft") { TouchUpdraft(); return; }
            if (thing == "stair") { TouchStair(); return; }
            if (thing == "ford") { TouchFord(); return; }
            if (w.AtNether && !thing.StartsWith("gate.", StringComparison.Ordinal)) { TouchNether(thing); return; }
            if (w.AtMount && !thing.StartsWith("gate.", StringComparison.Ordinal)) { TouchMount(thing); return; }
            if (w.AtSky && !thing.StartsWith("gate.", StringComparison.Ordinal)) { TouchSky(thing); return; }
            if (w.AtPlain && !thing.StartsWith("gate.", StringComparison.Ordinal)) { TouchPlain(thing); return; }
            if (w.AtCoast && !thing.StartsWith("gate.", StringComparison.Ordinal)) { TouchCoast(thing); return; }
            if (w.InTown && !thing.StartsWith("gate.", StringComparison.Ordinal)) { TouchTown(thing); return; }
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            void Leave(string key = "ui.wild.leave") => Do(T(key), () => { });
            switch (thing)
            {
                case "root":
                    if (w.Root != RootState.Growing) { w.SeeRootGone(); Board("ui.root", T("ui.root.gone." + w.Root.ToString().ToLowerInvariant()), list); return; }
                    Do(T("ui.root.pick"), () => { w.PickRoot(); Say("ui.root.picked", 6); });
                    Leave("ui.root.leave");
                    Board("ui.root", Fill(T("ui.root.text"), Math.Max(1, w.RootDay - w.Day)), list);
                    return;
                case "event":
                    string e = "ui.event_" + w.ForestEvent;
                    Do(T(e + ".do_yes"), () => { w.AnswerEvent(true); Narrate(e, e + ".yes"); });
                    Do(T(e + ".do_no"), () => { w.AnswerEvent(false); Narrate(e, e + ".no"); });
                    Leave();
                    Board(e, T(e + ".text"), list);
                    return;
                case "wall":
                    w.Heard.Add("saw_wall");
                    Board("ui.wall", T("ui.wall.text") + "\n\n" + T("ui.wall.tenant_" + w.Tenant), list);
                    return;
                case "seat": OpenSeat(); return;
                case "heart":
                    if (w.RiftGiftWaits) { OpenGift(); return; }
                    string k = "ui.rift.kind_" + w.RiftKind;
                    Do(T("ui.rift.begin"), w.BeginRift);
                    Leave();
                    Board("ui.rift", T(k) + "\n\n" + (w.GuardId == null ? Fill(T("ui.rift.alone"), d.RiftDownDays) : Fill(T("ui.rift.guarded"), LabelOf(w.GuardId))), list);
                    return;
            }
            var to = (Place)Enum.Parse(typeof(Place), thing.Substring(5));
            if (to == Place.Cave && !w.CaveOpen)
            {
                void Way(string key) => Do(T("ui.cave." + key), () => { w.OpenCave(); Narrate("ui.cave", "ui.cave." + key + ".done"); });
                if (w.HasGlove) Way("glove");
                if (w.Heard.Contains("kiln_done")) Way("smoke");
                if (w.Realm >= Realm.Foundation) Way("push");
                Leave();
                w.Heard.Add("saw_door");
                Board("ui.cave", T("ui.cave.text") + (list.Count == 1 ? "\n\n" + T("ui.cave.stuck") : ""), list);
                return;
            }
            if (to == Place.Rift && !w.RiftOpen) { Board("ui.rift", Fill(T("ui.rift.shut"), w.RiftOpensIn), list); return; }
            bool fled = w.Hunted || w.Chased, fromPier = w.AtPier, fromSky = w.AtSky, fromMount = w.AtMount, fromNether = w.AtNether;
            Place from = w.Place;
            w.WalkTo(to);
            if (w.Place != to) return;
            Say(fromSky ? "ui.sky.down_again" : fromMount ? "ui.mount.down_again" : fromNether ? "ui.nether.back_again" : fled ? fromPier ? "ui.wild.fled_pier" : "ui.wild.fled" : "ui.wild.enter." + PlaceKey(to), 4);
            SayHome(from);
        }

        void OpenSeat()
        {
            World w = World;
            WildsDef d = w.Wilds;
            var list = new List<TalkOption>();
            void Do(string text, Action act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } }); }
            if (w.CanEatRoot) Do(T("ui.seat.eat"), () => { w.EatRoot(); Say("ui.seat.eaten", 7, " " + Fill(T("ui.path.progress"), w.Progress / 1000)); });
            if (w.CanBrew) Do(Fill(T("ui.seat.brew"), d.SubPowder, d.SubDays), () => { w.Brew(); Say("ui.seat.brewed", 6); });
            if (w.CanSitInCave) Do(Fill(T("ui.seat.sit"), d.SeatDays), () => { bool turned = w.SitInCave(); Say(turned ? "ui.path.backlash" : "ui.seat.sat", 4, " " + Fill(T("ui.path.progress"), w.Progress / 1000)); });
            if (w.CanSpar) Do(T("ui.vein.spar"), w.Spar);
            if (w.Seclusion != null && list.Count < MaxOptions - 1) list.Add(new TalkOption { Text = T("ui.seat.seclude"), Pick = OpenSeclusion });
            if (list.Count < MaxOptions - 1) Do(T("ui.seat.rest"), () => { w.RestInCave(); Say("ui.seat.rested", 4); });
            Do(T("ui.vein.leave"), () => { });
            string text = T("ui.seat.text") + " " + T(w.Heard.Contains("seeker_in") ? "ui.seat.guarded" : "ui.seat.alone");
            if (w.KnowsSubstitute && !w.CanBrew) text += "\n" + Fill(T("ui.seat.need"), d.SubPowder);
            Board("ui.seat", text, list);
        }

        void OpenGift()
        {
            World w = World;
            var list = new List<TalkOption>();
            foreach (string what in new[] { "charm", "years", "qi" })
                list.Add(new TalkOption { Text = Fill(T("ui.rift.gift." + what), w.Wilds.RiftYears, Hundredths(w.GiftOf(w.Wilds.RiftProgress))), Pick = () => { w.TakeRiftGift(what); Open(GameScreen.Play); Say("ui.rift.took." + what, 6); } });
            Board("ui.rift", T("ui.rift.saw_" + w.RiftKind) + "\n\n" + T("ui.rift.choose"), list);
        }

        /// <summary>What the mountain has left unfinished, in one line, or null.</summary>
        string WildTodo
        {
            get
            {
                World w = World;
                if (w.Wilds == null || w.OnRiver) return null;
                if (w.RiftGiftWaits) return T("ui.wild.todo.gift");
                if (w.Root == RootState.Carried) return w.Patient == PatientState.Waiting && w.Heard.Contains("root_asked") ? Fill(T("ui.wild.todo.root"), Math.Max(1, w.PatientDay - w.Day)) : T("ui.wild.todo.root_idle");
                if (w.CanGiveSubstitute) return T("ui.wild.todo.sub");
                if (w.PatientHasNews) return T("ui.wild.todo.news");
                return PlainTodo;
            }
        }

        /// <summary>Once she knows about her brother, that is what she talks about.</summary>
        string BrotherLine { get { foreach (string how in new[] { "well", "weak", "dead" }) if (World.Heard.Contains("brother_" + how)) return "talk.luc_nghi.brother_" + how + ".after"; return null; } }

        string WildLine(string id)
        {
            World w = World;
            if (w.Wilds == null) return null;
            if (AfterDream(id) is string morning) return morning; // said once, so it goes before everything they say every day
            if (CarterLine(id) is string carter) return carter;
            if (PlainLine(id) is string plain) return plain;
            if (CoastLine(id) is string sea) return sea;
            if (TownPersonLine(id) is string town) return town;
            if (SkyPersonLine(id) is string air) return air;
            if (RivalLine(id) is string rival) return rival;
            if (FeudLine(id) is string feud) return feud;
            if (SoulLine(id) is string soul) return soul;
            if (TeaLine(id) is string tea) return tea;
            if (KeeperLine(id) is string yard) return yard;
            if (MountPersonLine(id) is string house) return house;
            if (NetherPersonLine(id) is string shore) return shore;
            if (PillowLine(id) is string night) return night;
            if (SoilLine(id) is string soil) return soil;
            if (SteleLine(id) is string cutter) return cutter;
            if (AnglerLine(id) is string rod) return rod;
            if (FameLine(id) is string told) return told;
            if (DresserLine(id) is string cloth) return cloth;
            if (FellowLine(id) is string fellow) return fellow;
            if (id == w.Wilds.CollierId) return T(w.ColdCollier && !w.Heard.Contains("kiln_done") ? "talk.collier.cold" : w.Heard.Contains("kiln_done") ? "talk.collier.after" : "talk.collier.waiting");
            if (id == w.Wilds.SeekerId) return T(w.Heard.Contains("seeker_in") ? "talk.seeker.home" : w.CaveOpen ? "talk.seeker.open" : "talk.seeker.waiting");
            if (w.PersonOf(id).Def.Trade != "herbalist") return null;
            if (w.Heard.Contains("carried") && w.Heard.Add("carried_told")) return T("talk.herbalist.carried");
            return w.Root == RootState.Herbalist && w.Heard.Add("root_shown") ? T("talk.herbalist.root") : null;
        }

        void WildOptions(string id, List<TalkOption> list)
        {
            World w = World;
            WildsDef d = w.Wilds;
            if (d == null || w.OnRiver || topic != null) return;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }

            if (id == VanDao.Core.World.FerrymanId)
            {
                if (!w.AtLanding || w.IsHeir(id)) return;
                bool told = w.Heard.Contains("brother_well") || w.Heard.Contains("brother_weak") || w.Heard.Contains("brother_dead");
                string how = w.Patient.ToString().ToLowerInvariant();
                if (w.Heard.Contains("patient_told") && !told)
                {
                    Once(true, "brother_" + how, "talk.ask.brother_" + how, "talk.luc_nghi.brother_" + how);
                    if (how == "dead") Once(true, "brother_hidden", "talk.ask.brother_hidden", "talk.luc_nghi.brother_hidden");
                }
                Once(w.Heard.Contains("rift_saw.2"), "told_child", "talk.ask.child", "talk.luc_nghi.child");
                return;
            }
            if (id == Him || id == Her || d.Plain.People.Exists(v => v.Id == id) || d.Coast.People.Exists(v => v.Id == id) || d.Town.People.Exists(v => v.Id == id) || d.Sky.People.Exists(v => v.Id == id) || d.Veins.Rival(id) != null || d.Feud.People.Exists(v => v.Id == id) || d.Soul.Borrower.Id == id || w.IsTeaPerson(id) || w.IsKeeper(id) || w.IsPupil(id) || d.Mount.People.Exists(v => v.Id == id) || w.IsNetherFolk(id) || w.IsPillowSeller(id) || w.IsSoilBearer(id) || w.IsStonecutter(id) || w.IsAngler(id) || w.IsTeller(id) || w.IsNamesake(id) || w.IsFellow(id)) return;
            string trade = w.PersonOf(id).Def.Trade;
            if (w.IsHeir(id))
            {
                // Somebody new does the same work. What was between the player and the old one ended with the old one.
                if (id == d.CollierId) Do(Fill(T("talk.ask.kiln"), d.KilnCoins), () => { w.Kiln(); return T("talk.heir.kiln"); });
                return;
            }
            if (trade == "healer")
            {
                if (!w.Heard.Contains("root_asked") && w.Patient == PatientState.Waiting) Do(T("talk.ask.patient"), () => { w.HearOfRoot(); w.Hear("root_asked"); return Fill(T("talk.healer.patient"), Math.Max(1, w.PatientDay - w.Day)); });
                if (w.CanGiveRoot) Do(T("talk.ask.give_root"), () => { w.HearOfRoot(); w.Hear("root_asked"); w.Cure(true); return T("talk.healer.root"); });
                if (w.CanGiveSubstitute) Do(T("talk.ask.give_sub"), () => { w.Cure(false); return T("talk.healer.sub"); });
                if (w.PatientHasNews) Do(T("talk.ask.patient_now"), () => { w.Hear("patient_told"); return T("talk.healer.patient_" + w.Patient.ToString().ToLowerInvariant()); });
            }
            if (trade == "herbalist")
            {
                Once(true, "forest_told", "talk.ask.forest", "talk.herbalist.forest");
                if (w.Root == RootState.Herbalist) RootOffers(RootState.Herbalist);
            }
            if (trade == "porter" && w.CanDeliverPack) Do(T("talk.ask.pack"), () => { w.DeliverPack(); return T("talk.porter.pack"); });
            if (id == w.Paths.AbbotId) return;
            if (id == w.Paths.WandererId) { Once(w.Heard.Contains("rift_saw.1"), "told_guard", "talk.ask.stone_guard", "talk.wanderer.stone_guard"); return; }
            if (id == d.CollierId)
            {
                Once(true, "cave_known", "talk.ask.cave", "talk.collier.cave");
                Do(Fill(T("talk.ask.kiln"), d.KilnCoins), () => { bool before = w.Heard.Contains("kiln_done"); w.Kiln(); return T(before ? "talk.collier.kiln_again" : w.Heard.Contains("kiln_done") ? "talk.collier.kiln" : "talk.collier.kiln_cold"); });
                Once(w.RootDay >= 0 && w.Heard.Contains("root_asked") && w.Patient == PatientState.Waiting && w.Heard.Contains("kiln_done"), "sub_recipe", "talk.ask.substitute", "talk.collier.substitute");
                Once(w.KnowsArt(Command.Lightning) || w.Goods != null && w.Bag.Exists(i => i.Def.Id == "book.lightning"), "charcoal_line", "talk.ask.charcoal", "talk.collier.charcoal");
                Once(w.Heard.Contains("event_yes") && w.ForestEvent == 1, "grave_told", "talk.ask.grave", "talk.collier.grave");
            }
            if (id != d.SeekerId) return;
            if (w.Root == RootState.Seeker) RootOffers(RootState.Seeker);
            if (w.HasGlove && !w.Heard.Contains("glove_given")) Do(T("talk.ask.give_glove"), () => { w.GiveGlove(); return T("talk.seeker.glove"); });
            if (w.CaveOpen && !w.Heard.Contains("seeker_in"))
            {
                Once(true, "seeker_in", "talk.ask.share_cave", "talk.seeker.stays");
                if (w.Root != RootState.Seeker) Once(true, "seeker_gone", "talk.ask.keep_cave", "talk.seeker.leaves");
            }
            Once(w.Heard.Contains("saw_wall"), "tenant_told", "talk.ask.tenant", "talk.seeker.tenant_" + w.Tenant);
            Once(w.Origin?.Id == "fallen_disciple", "half_book", "talk.ask.half_book", "talk.seeker.half_book");

            void RootOffers(RootState from)
            {
                if (w.CanBuyRoot(from)) Do(Fill(T("talk.ask.root_buy"), d.RootCoins), () => { w.BuyRoot(from); return T("talk." + trade + ".root_sold"); });
                Do(Fill(T("talk.ask.root_work"), d.LabourDays), () => { w.WorkForRoot(from); return T("talk." + trade + ".root_worked"); });
                if (from == RootState.Herbalist && w.Heard.Contains("root_asked") && !w.Heard.Contains("root_refused")) Do(T("talk.ask.root_please"), () => { if (w.AskForRoot()) return T("talk.herbalist.root_given"); w.Hear("root_refused"); return T("talk.herbalist.root_refused"); });
            }
        }
    }
}
