using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>How a young beast lets somebody near: by being crept up on, by being played with, by being followed, or not at all. The later ones are in Kin.cs.</summary>
    public enum BondKind { Creep, Catch, Trail, Story, Buck, Breathe, Push, Chase, Echo, Dodge, Swim, Pet }
    public enum WildMood { Calm, Perk, Watch, Hop, Play, Walk, Halt }
    /// <summary>What the one at the player's side is doing. Everything after Point is an order in a fight.</summary>
    public enum AllyAct { Follow, Point, Dive, Splash, Taunt, Bark, Ram, Rain, Shield, Crow, Mend, Roll, Wave, Blaze }

    public sealed class CompanionDef
    {
        public string Id, Food;
        public Place Land;
        public BondKind Bond;
        public int Qi, CooldownMs, Damage, HoldMs;
        /// <summary>Null for those nobody could sit on.</summary>
        public SteedDef Steed;
        /// <summary>One people tell stories about. It has no place of its own: some days it is somewhere, nearly always it is not.</summary>
        public bool Rare;
        /// <summary>Another shape and colour of that one. Whatever is not said of it is said of the other. Null for the first of its line.</summary>
        public CompanionDef Of;
        public CompanionDef Line => Of == null ? this : Of.Line;
        public bool IsPet => Bond == BondKind.Pet;
        /// <summary>Nowhere to be found by going back there.</summary>
        public bool Roams => Rare || IsPet;
        public bool IsLater => Bond > BondKind.Story && !IsPet;
    }

    public sealed class CompanionsDef
    {
        public const string Hut = "hut", Bowl = "bowl", Leash = "leash", Weasel = "weasel", Otter = "otter", Cat = "lampcat", Dog = "dog", Horse = "reedhorse", Toad = "raintoad", Turtle = "stoneturtle", Rooster = "rooster", Deer = "mossdeer", Pangolin = "pangolin", Carp = "cloudcarp";
        public const string Fox = "ninetails", Unicorn = "unicorn", Tiger = "whitetiger", Wolf = "moonwolf", Dragon = "azuredragon", Phoenix = "phoenix", Kunpeng = "kunpeng", Pegasus = "pegasus", Griffin = "griffin", Sleipnir = "sleipnir", EmberFox = "emberfox", NightFox = "nightfox", FrostFox = "frostfox", BlossomFox = "blossomfox", JadeFox = "jadefox", GoldFox = "goldfox", GoldDragon = "golddragon", WhiteDragon = "whitedragon", RedDragon = "reddragon", BlackDragon = "blackdragon", YingLong = "yinglong", Wyrm = "wyrm", FrostWyrm = "frostwyrm", BlackWarrior = "xuanwu", Elephant = "ninetusk", RedMane = "ninemane", Nghe = "nghe", LacBird = "lacbird", RainbowDeer = "ninedeer", Quetzal = "quetzal", Capybara = "capybara", Owlet = "owlet", Hedgehog = "hedgehog", Rabbit = "rabbit", Panda = "redpanda", Tabby = "tabby", Duckling = "duckling";
        static readonly Dictionary<string, (Place land, BondKind bond)> Known = new Dictionary<string, (Place, BondKind)>
        {
            [Weasel] = (Place.Plain, BondKind.Creep), [Otter] = (Place.Coast, BondKind.Catch), [Cat] = (Place.Town, BondKind.Trail), [Dog] = (Place.Plain, BondKind.Story), [Horse] = (Place.Plain, BondKind.Buck), [Toad] = (Place.Plain, BondKind.Breathe),
            [Turtle] = (Place.Coast, BondKind.Push), [Rooster] = (Place.Town, BondKind.Chase), [Deer] = (Place.Mount, BondKind.Echo), [Pangolin] = (Place.Mount, BondKind.Dodge), [Carp] = (Place.Sky, BondKind.Swim),
            [Fox] = (Place.Plain, BondKind.Chase), [Unicorn] = (Place.Plain, BondKind.Echo), [Sleipnir] = (Place.Plain, BondKind.Buck), [Phoenix] = (Place.Coast, BondKind.Breathe), [Pegasus] = (Place.Coast, BondKind.Buck), [Tiger] = (Place.Mount, BondKind.Dodge), [Wolf] = (Place.Mount, BondKind.Echo), [Griffin] = (Place.Mount, BondKind.Dodge), [Dragon] = (Place.Sky, BondKind.Swim), [Kunpeng] = (Place.Sky, BondKind.Swim),
            [EmberFox] = (Place.Plain, BondKind.Dodge), [NightFox] = (Place.Town, BondKind.Chase), [FrostFox] = (Place.Mount, BondKind.Dodge), [BlossomFox] = (Place.Coast, BondKind.Echo), [JadeFox] = (Place.Mount, BondKind.Echo), [GoldFox] = (Place.Coast, BondKind.Chase), [GoldDragon] = (Place.Sky, BondKind.Swim), [WhiteDragon] = (Place.Coast, BondKind.Breathe), [RedDragon] = (Place.Plain, BondKind.Dodge), [BlackDragon] = (Place.Mount, BondKind.Dodge), [YingLong] = (Place.Sky, BondKind.Swim), [Wyrm] = (Place.Mount, BondKind.Buck), [FrostWyrm] = (Place.Coast, BondKind.Buck),
            [BlackWarrior] = (Place.Coast, BondKind.Breathe), [Elephant] = (Place.Plain, BondKind.Buck), [RedMane] = (Place.Mount, BondKind.Buck), [Nghe] = (Place.Town, BondKind.Chase), [LacBird] = (Place.Coast, BondKind.Echo), [RainbowDeer] = (Place.Mount, BondKind.Echo), [Quetzal] = (Place.Sky, BondKind.Swim),
            [Capybara] = (Place.Coast, BondKind.Pet), [Owlet] = (Place.Town, BondKind.Pet), [Hedgehog] = (Place.Plain, BondKind.Pet), [Rabbit] = (Place.Plain, BondKind.Pet), [Duckling] = (Place.Coast, BondKind.Pet), [Tabby] = (Place.Town, BondKind.Pet), [Panda] = (Place.Mount, BondKind.Pet)
        };
        public KinDef Kin;
        public FaunaBook Fauna;
        public VillagerDef Keeper;
        public readonly List<CompanionDef> Kinds = new List<CompanionDef>();
        public int[] Grow = new int[2], StagePercent = new int[4];
        public float FindAt, TouchAt, WaryAt, HopFar, PlayAt, CatchReach, TrailSpeed, TrailNear, TrailFar, OrderReach, SniffReach, FollowSpeed;
        public int DigMinMs, DigMoreMs, PerkMs, WatchMs, GraceMs, Scares, FlightMs, FlightLessMs, CatchesNeeded, MissesMost, TrailMs, WalkMs, HaltMs, PatienceMs, PointMs, FeedDays, SeenPercent;

        /// <summary>How well it has to be fed before it comes into its next age. What lives for a thousand years is in no hurry.</summary>
        public int Need(CompanionDef k, int age) => Grow[age] * (k.Rare ? Fauna.SlowGrow : 1);
        public CompanionDef Of(string id) => Kinds.Find(k => k.Id == id);

        public static CompanionsDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person)
        {
            var d = new CompanionsDef { Keeper = person(o.Object("keeper")) };
            int Ticks(JsonObject n, string key, int least = World.TickMs) { int ms = n.Int(key, least, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(n.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            foreach (object raw in o.List("kinds"))
            {
                var p = new JsonObject(raw, o.Where + ".kinds[" + d.Kinds.Count + "]");
                T Word<T>(string key) where T : struct { string s = p.String(key); return Enum.TryParse(s, out T v) && v.ToString() == s ? v : throw new DataException(p.Where + "." + key + ": unknown value " + s); }
                var k = new CompanionDef { Id = p.String("id"), Food = p.String("food"), Land = Word<Place>("land"), Bond = Word<BondKind>("bond"), Qi = p.Int("qi", 0, 100), CooldownMs = Ticks(p, "cooldownMs", 1000), Damage = p.Int("damage", 0, 100), HoldMs = Ticks(p, "holdMs") };
                if (!Known.TryGetValue(k.Id, out var known) || d.Of(k.Id) != null) throw new DataException(p.Where + ".id: unknown or twice: " + k.Id);
                if (k.Land != known.land || k.Bond != known.bond) throw new DataException(p.Where + ".land: it could never be met in " + k.Land);
                if (p.Has("rare")) k.Rare = p.Bool("rare");
                if (p.Has("of")) { k.Of = d.Of(p.String("of")); if (k.Of == null || !k.Rare || !k.Of.Rare) throw new DataException(p.Where + ".of: there is no line like that"); }
                if (k.Rare && (!p.Has("steed") || !k.IsLater)) throw new DataException(p.Where + ".rare: nobody tells stories about that");
                if (p.Has("steed"))
                {
                    JsonObject t = p.Object("steed");
                    string burst = t.String("burst");
                    k.Steed = new SteedDef { Stride = t.Float("stride", 1, 4), BurstSpeed = t.Float("burstSpeed", 0, 30), BurstMs = Ticks(t, "burstMs"), RestMs = Ticks(t, "restMs"), Burst = Enum.TryParse(burst, out BurstKind b) && b.ToString() == burst ? b : throw new DataException(t.Where + ".burst: unknown value " + burst) };
                    if (t.Has("realm")) k.Steed.Realm = (Realm)t.Int("realm", 0, 3);
                    if (k.Steed.RestMs <= k.Steed.BurstMs) throw new DataException(t.Where + ".restMs: it would never stop");
                    t.Done();
                }
                p.Done();
                d.Kinds.Add(k);
            }
            if (d.Kinds.Count != Known.Count) throw new DataException(o.Where + ".kinds: expected " + Known.Count);
            d.Kin = KinDef.Parse(o.Object("kin"));
            d.Fauna = FaunaBook.Parse(o.Object("fauna"), d);
            JsonObject m = o.Object("numbers");
            float F(string key, float most) => m.Float(key, 0.1f, most);
            for (int i = 0; i < 2; i++) d.Grow[i] = m.Int("grow" + (i + 1), 1, 100);
            for (int i = 0; i < 4; i++) d.StagePercent[i] = m.Int("stage" + (i + 1) + "Percent", 50, 300);
            if (d.Grow[1] <= d.Grow[0]) throw new DataException(m.Where + ".grow2: must be more than grow1");
            d.FindAt = F("findAt", 14); d.TouchAt = F("touchAt", 3); d.WaryAt = F("waryAt", 14); d.HopFar = F("hopFar", 12); d.PlayAt = F("playAt", 6); d.CatchReach = F("catchReach", 2);
            d.TrailSpeed = F("trailSpeed", 6); d.TrailNear = F("trailNear", 4); d.TrailFar = F("trailFar", 14); d.OrderReach = F("orderReach", 14); d.SniffReach = F("sniffReach", 20); d.FollowSpeed = F("followSpeed", 10);
            d.DigMinMs = Ticks(m, "digMinMs"); d.DigMoreMs = Ticks(m, "digMoreMs"); d.PerkMs = Ticks(m, "perkMs"); d.WatchMs = Ticks(m, "watchMs"); d.GraceMs = Ticks(m, "graceMs"); d.FlightMs = Ticks(m, "flightMs"); d.FlightLessMs = Ticks(m, "flightLessMs");
            d.TrailMs = Ticks(m, "trailMs"); d.WalkMs = Ticks(m, "walkMs"); d.HaltMs = Ticks(m, "haltMs"); d.PatienceMs = Ticks(m, "patienceMs"); d.PointMs = Ticks(m, "pointMs");
            d.Scares = m.Int("scares", 1, 10); d.CatchesNeeded = m.Int("catches", 1, 20); d.MissesMost = m.Int("misses", 1, 20); d.FeedDays = m.Int("feedDays", 1, 100); d.SeenPercent = m.Int("seenPercent", 10, 100);
            if (d.GraceMs >= d.WatchMs) throw new DataException(m.Where + ".graceMs: it would never notice anybody");
            if (d.TrailNear >= d.TrailFar || d.TouchAt >= d.WaryAt) throw new DataException(m.Where + ": near is farther than far");
            if (d.FlightMs - d.FlightLessMs * (d.CatchesNeeded - 1) < 400) throw new DataException(m.Where + ".flightLessMs: nobody could be that quick");
            m.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>One that has chosen to come along.</summary>
    public sealed class Companion
    {
        public CompanionDef Def;
        /// <summary>Null until somebody gives it one.</summary>
        public string Name;
        public int Growth, FedDay = -1;
        /// <summary>How much it thinks of the player, what it has gathered sitting by itself, and the last days it was stroked and stood in front.</summary>
        public int Trust, Dao, StrokeDay = -1, SavedDay = -1;
        /// <summary>It has been under its own lightning and has a core.</summary>
        public bool Formed;
    }

    /// <summary>The young one that lives in this land and belongs to nobody.</summary>
    public sealed class Wildling
    {
        public CompanionDef Def;
        public Vec2 Position, Home, Facing = new Vec2(1, 0), HopFrom, HopTo;
        public WildMood Mood;
        public long MoodFromMs;
        public int Step, Score, Slips, PatienceMs, SpanMs;
        public bool Moving, Engaged;
        /// <summary>Where the pebble comes down.</summary>
        public Vec2 Mark;
        public bool Thrown;
        internal readonly List<Vec2> Path = new List<Vec2>();
        /// <summary>Which of the four ways it throws or calls, and what it has called so far.</summary>
        public int Way = -1, Heard;
        public readonly List<int> Calls = new List<int>();
        /// <summary>How far it leans out of its place while it shows a step.</summary>
        public Vec2 Lean;
        internal long RestUntilMs;
        internal int Kept;
    }

    /// <summary>Young beasts that can be won over, the one that walks along, and the man who keeps an empty yard.</summary>
    public sealed partial class World
    {
        public const string DogBowl = "charm.dogbowl", ShortLeash = "ring.shortleash", OldCollar = "belt.oldcollar";
        static readonly string[] KeeperEnds = { "stay", "rest", "come" };
        const int DiveMs = 450, SecondDiveMs = 1300, SplashAtMs = 350, BarkAtMs = 260, HopMs = 420, ThrowPauseMs = 520;

        public CompanionsDef Beasts => Wilds?.Beasts;
        public readonly List<Companion> Companions = new List<Companion>();
        public Companion Walking { get; internal set; }
        internal readonly SortedDictionary<string, int> ShyDays = new SortedDictionary<string, int>(StringComparer.Ordinal);
        internal int FeedDay = -1000;

        public Companion CompanionOf(string id) => Companions.Find(c => c.Def.Id == id);
        /// <summary>0 young, 1 grown, 2 awake: it understands what is said. 3 it has a core of its own.</summary>
        public int StageOf(Companion c) => c.Formed ? 3 : c.Growth >= Beasts.Need(c.Def, 1) ? 2 : c.Growth >= Beasts.Need(c.Def, 0) ? 1 : 0;
        bool Beside(string id) => AllyHere && Walking.Def.Id == id;

        // ---- where ----

        readonly Dictionary<Place, Dictionary<string, Vec2>> beastSpots = new Dictionary<Place, Dictionary<string, Vec2>>();
        readonly Dictionary<Place, PlainMap> beastSpotsOn = new Dictionary<Place, PlainMap>();

        /// <summary>Drawn after everything else and apart, so nothing in an older world moves.</summary>
        public Vec2 BeastSpot(Place land, string id)
        {
            if (Beasts.Of(id)?.Rare == true) { if (RareToday?.Id != id && rare.id != id) throw new InvalidOperationException(id + " is not about today"); return rare.at; }
            if (Beasts.Of(id)?.IsLater == true) return KinSpot(land, id);
            PlainMap m = MapOf(StateOf(land));
            if (beastSpotsOn.TryGetValue(land, out PlainMap on) && ReferenceEquals(on, m)) return beastSpots[land][id];
            WildMap g = m.Ground;
            LandDef def = StateOf(land).Def;
            HerbMap herbs = HerbsOf(land);
            var floor = new Vec2(def.Width, def.Height);
            var r = new StableRandom(Seed, "beasts", def.Key);
            var taken = new List<Vec2>(VeinOf(land).Eyes);
            foreach (InsightPlace p in Insight.Places) if (p.Land == land) taken.Add(SpotOf(p));
            foreach (var b in herbs.Beds) taken.Add(b.at);
            taken.Add(herbs.Furnace);
            if (land == Place.Plain) { taken.Add(CampAt); taken.Add(UpdraftAt); taken.Add(InsightSpot(land, InsightDef.Seat)); taken.Add(InsightSpot(land, InsightDef.Stall)); foreach (string t in FeudDef.Trades) taken.Add(FeudCamp(t)); }
            var spots = new Dictionary<string, Vec2>();
            foreach (string want in OldBeastSpots(land))
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.995, Math.Max(0, i - 200)); // whatever is asked for, it ends
                    var at = new Vec2(4 + r.Cm(floor.X - 8), 4 + r.Cm(floor.Y - 8));
                    if (m.Tide != null && m.Tide.HeightAt(at) < 1 - (1 - slack) * 0.1f) continue;
                    float room = want == CompanionsDef.Hut ? 1.7f : 1;
                    bool free = !g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.5f + room * slack) && !def.Landmarks.Exists(l => Vec2.Distance(g.Points[l.Id], at) < l.Clear + 2.5f * slack) && !m.Lairs.Exists(l => Vec2.Distance(l.at, at) < 8 * slack)
                        && !g.Nooks.Exists(p => Vec2.Distance(p, at) < 3 * slack) && !taken.Exists(p => Vec2.Distance(p, at) < 2.6f + 2 * slack) && m.FromRoad(at) >= 1.4f * slack;
                    foreach (Vec2 p in g.Gates.Values) free &= Vec2.Distance(p, at) >= 4;
                    foreach (var s in spots) free &= Vec2.Distance(s.Value, at) >= 13 * slack;
                    if (!free || !g.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                    spots[want] = at;
                    break;
                }
            beastSpots[land] = spots;
            beastSpotsOn[land] = m;
            return spots[id];
        }

        static string[] OldBeastSpots(Place land) => land == Place.Plain ? new[] { CompanionsDef.Hut, CompanionsDef.Weasel, CompanionsDef.Bowl } : land == Place.Coast ? new[] { CompanionsDef.Otter, CompanionsDef.Leash } : new[] { CompanionsDef.Cat };

        public bool IsKeeper(string id) => Beasts != null && id == Beasts.Keeper.Id;
        Vec2 KeeperSpot => BeastSpot(Place.Plain, CompanionsDef.Hut) + new Vec2(0.35f, -0.8f); // out of the door, never in it

        // ---- meeting one ----

        public Wildling Wild { get; private set; }
        public bool HasMet(string kind) => Heard.Contains("beast.met." + kind);
        public bool HasHeardOfBeast(string kind) => !HasMet(kind) && Heard.Contains("beast.told." + kind);
        /// <summary>It was frightened off today.</summary>
        public bool IsShy(string kind) => ShyDays.TryGetValue(kind, out int day) && Day <= day;

        void SetMood(Wildling b, WildMood mood) { b.Mood = mood; b.MoodFromMs = TimeMs; }

        void TickWildling()
        {
            CompanionDef d = !InLand || !PlayerAlive || SoulOut || RaidOn || ArrayOn || Hunted || Chased || NightOn || KinStorm != null ? null : NearestWild();
            if (d == null) { Wild = null; return; }
            if (Wild == null || Wild.Def != d)
            {
                Vec2 at = BeastSpot(Place, d.Id);
                Wild = new Wildling { Def = d, Position = at, Home = at, MoodFromMs = TimeMs, SpanMs = Beasts.DigMinMs, PatienceMs = Beasts.PatienceMs };
            }
            Wildling b = Wild;
            b.Moving = false;
            float far = Vec2.Distance(b.Position, PlayerPos);
            if (d.Rare) { if (RareLooksDown(b, far)) return; }
            else if (far <= Beasts.FindAt && !FightsGreat && Heard.Add("beast.met." + d.Id)) Emit(EventKind.BeastFound, b.Position, 0, d.Id);
            if (Trance != null || Batch != null || Rod != null) return;
            if (d.Bond == BondKind.Swim) { TickLater(b, far); return; }
            if (Riding || Astride != null) { if (b.Engaged) LetBe(b); return; }
            if (d.IsLater) TickLater(b, far);
            else if (d.Bond == BondKind.Creep) TickCreep(b, far);
            else if (d.Bond == BondKind.Catch) TickCatch(b, far);
            else TickTrail(b, far);
        }

        /// <summary>It digs, and looks up. Whoever moves while it looks was never a tree.</summary>
        void TickCreep(Wildling b, float far)
        {
            long since = TimeMs - b.MoodFromMs;
            b.Engaged = far <= Beasts.WaryAt;
            if (b.Mood == WildMood.Hop)
            {
                b.Moving = true;
                b.Position = b.HopFrom + (b.HopTo - b.HopFrom) * Math.Min(1, since / (float)HopMs);
                if (since >= HopMs) { b.SpanMs = 200; SetMood(b, WildMood.Calm); } // it looks round soon after a fright
                return;
            }
            Vec2 to = PlayerPos - b.Position;
            if (b.Engaged && (Action == PlayerAction.Dash || Action != PlayerAction.None && far < Beasts.WaryAt * 0.7f || b.Mood == WildMood.Watch && since >= Beasts.GraceMs && PlayerMoving)) { Startle(b); return; }
            switch (b.Mood)
            {
                case WildMood.Calm:
                    if (far <= Beasts.TouchAt) { Befriend(b); return; }
                    if (since < b.SpanMs) return;
                    SetMood(b, WildMood.Perk);
                    if (b.Engaged) Emit(EventKind.BeastPerks, b.Position, 0, b.Def.Id);
                    return;
                case WildMood.Perk:
                    if (since >= Beasts.PerkMs) SetMood(b, WildMood.Watch);
                    return;
                default:
                    b.Facing = to.NormalizedOr(b.Facing);
                    if (since < Beasts.WatchMs) return;
                    b.Step++;
                    b.SpanMs = Beasts.DigMinMs + new StableRandom(Seed, "beast." + b.Def.Id, Day + "." + b.Step).Next(Beasts.DigMoreMs / TickMs + 1) * TickMs;
                    SetMood(b, WildMood.Calm);
                    return;
            }
        }

        void Startle(Wildling b)
        {
            if (++b.Slips >= Beasts.Scares) { WalkOff(b, "gone"); return; }
            Vec2 best = b.Position;
            float good = float.MinValue;
            for (int i = 0; i < 12; i++)
            {
                double a = i * Math.PI / 6;
                Vec2 at = Resolve(b.Position + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * Beasts.HopFar, 0.3f);
                if (IsSunk(at) || AtCoast && DepthAt(at) > 0) continue;
                float worth = Vec2.Distance(at, PlayerPos) - 0.7f * Vec2.Distance(at, b.Home);
                if (worth > good) { good = worth; best = at; }
            }
            b.HopFrom = b.Position;
            b.HopTo = best;
            b.Facing = (best - b.Position).NormalizedOr(b.Facing);
            SetMood(b, WildMood.Hop);
            Emit(EventKind.BeastStartled, b.Position, Beasts.Scares - b.Slips, b.Def.Id);
        }

        /// <summary>It throws a pebble and wants it caught.</summary>
        void TickCatch(Wildling b, float far)
        {
            long since = TimeMs - b.MoodFromMs;
            b.Facing = far < Beasts.FindAt ? (PlayerPos - b.Position).NormalizedOr(b.Facing) : b.Facing;
            if (!b.Engaged)
            {
                if (far > Beasts.PlayAt) return;
                b.Engaged = true;
                b.Score = b.Slips = 0;
                SetMood(b, WildMood.Play);
                Emit(EventKind.BeastPlays, b.Position, 0, b.Def.Id);
                return;
            }
            if (far > Beasts.WaryAt) { b.Engaged = b.Thrown = false; SetMood(b, WildMood.Calm); return; }
            if (!b.Thrown)
            {
                if (since < (b.Step == 0 ? 2 * ThrowPauseMs : ThrowPauseMs)) return;
                var r = new StableRandom(Seed, "beast." + b.Def.Id, Day + "." + b.Step++);
                Vec2 mark = PlayerPos;
                for (int i = 0; i < 10; i++)
                {
                    double a = r.Next(360) * Math.PI / 180;
                    mark = PlayerPos + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (1.5f + r.Next(80) / 100f);
                    if (Vec2.Distance(Resolve(mark, Tuning.PlayerRadius), mark) < 0.01f && !(DepthAt(mark) > 0.02f) && Vec2.Distance(mark, b.Position) > 1 && Vec2.Distance(mark, b.Home) < Beasts.WaryAt * 0.7f) break;
                }
                b.Mark = Resolve(mark, Tuning.PlayerRadius);
                b.SpanMs = Beasts.FlightMs - Beasts.FlightLessMs * b.Score;
                b.Thrown = true;
                SetMood(b, WildMood.Play);
                Emit(EventKind.PebbleThrown, b.Mark, b.SpanMs, b.Def.Id);
                return;
            }
            if (since < b.SpanMs) return;
            b.Thrown = false;
            SetMood(b, WildMood.Play);
            bool caught = Vec2.Distance(PlayerPos, b.Mark) <= Beasts.CatchReach;
            if (caught) b.Score++; else b.Slips++;
            Emit(caught ? EventKind.PebbleCaught : EventKind.PebbleMissed, b.Mark, caught ? b.Score : Beasts.MissesMost - b.Slips, b.Def.Id);
            if (b.Score >= Beasts.CatchesNeeded) Befriend(b);
            else if (b.Slips >= Beasts.MissesMost) WalkOff(b, "bored");
        }

        /// <summary>It walks its own round and looks back. Too near is rude, too far is dull.</summary>
        void TickTrail(Wildling b, float far)
        {
            long since = TimeMs - b.MoodFromMs;
            if (!b.Engaged)
            {
                b.Facing = far < Beasts.FindAt ? (PlayerPos - b.Position).NormalizedOr(b.Facing) : b.Facing;
                if (far > Beasts.TrailNear + 1.6f) return;
                b.Engaged = true;
                SetMood(b, WildMood.Walk);
                Emit(EventKind.BeastPlays, b.Position, 0, b.Def.Id);
            }
            if (b.Path.Count == 0)
            {
                var marks = new List<Vec2>();
                foreach (LandmarkDef l in Town.Landmarks) { Vec2 p = LandMap.Ground.Points[l.Id] + new Vec2(0, -1.2f); if (Vec2.Distance(p, b.Position) > 9) marks.Add(p); }
                List<Vec2> way = Streets.Find(b.Position, marks[new StableRandom(Seed, "beast." + b.Def.Id, Day + "." + b.Step++).Next(marks.Count)]);
                b.Path.AddRange(way.Count == 0 ? new List<Vec2> { b.Position } : way);
            }
            bool near = far < Beasts.TrailNear, late = far > Beasts.TrailFar;
            if (near || late) { b.PatienceMs -= near ? 2 * TickMs : TickMs; if (b.PatienceMs <= 0) { WalkOff(b, near ? "crowded" : "lost"); return; } }
            else { b.PatienceMs = Math.Min(Beasts.PatienceMs, b.PatienceMs + TickMs / 2); b.Score += TickMs; }
            if (b.Score >= Beasts.TrailMs) { Befriend(b); return; }
            if (b.Mood == WildMood.Halt)
            {
                b.Facing = (PlayerPos - b.Position).NormalizedOr(b.Facing);
                if (since >= Beasts.HaltMs && !late) SetMood(b, WildMood.Walk);
                return;
            }
            if (since >= Beasts.WalkMs || late) { SetMood(b, WildMood.Halt); Emit(EventKind.BeastPerks, b.Position, 0, b.Def.Id); return; }
            float left = Beasts.TrailSpeed * Dt;
            b.Moving = true;
            while (b.Path.Count > 0 && left > 0)
            {
                Vec2 to = b.Path[0] - b.Position;
                if (to.Length <= left) { left -= to.Length; b.Position = b.Path[0]; b.Path.RemoveAt(0); continue; }
                b.Facing = to.NormalizedOr(b.Facing);
                b.Position += b.Facing * left;
                left = 0;
            }
        }

        /// <summary>Whether whoever just left was one of those that are not there again tomorrow.</summary>
        public bool LastFledRare { get; private set; }
        void WalkOff(Wildling b, string how)
        {
            ShyDays[b.Def.Id] = Day;
            LastFledRare = b.Def.Rare;
            Wild = null;
            Emit(EventKind.BeastFled, b.Position, 0, how);
        }

        void Befriend(Wildling b)
        {
            // One that nobody came for has grown up by itself, and joins as what it is.
            Join(b.Def, WildAge == 0 ? 0 : Beasts.Need(b.Def, WildAge - 1), b.Position, b.Facing);
        }

        void Join(CompanionDef d, int growth, Vec2 at, Vec2 facing)
        {
            Wild = null;
            var c = new Companion { Def = d, Growth = growth };
            Companions.Add(c);
            Walking = c;
            AllyPos = at;
            AllyFacing = facing;
            SetAlly(AllyAct.Follow);
            allyPlace = Place;
            Emit(EventKind.BeastJoined, at, Companions.Count, d.Id);
        }

        // ---- the one that walks along ----

        public Vec2 AllyPos { get; private set; }
        public Vec2 AllyFacing { get; private set; } = new Vec2(1, 0);
        public bool AllyMoving { get; private set; }
        public AllyAct Ally { get; private set; }
        public long AllyActMs => TimeMs - allyFromMs;
        public long AllyReadyMs { get; private set; }
        public bool AllyHere => Walking != null && !Dreaming && !SetApart && PlayerAlive && !OnRiver && !Storming && !InRift;
        /// <summary>Under the ground: nothing of it shows but the earth.</summary>
        public bool AllyUnder => Ally == AllyAct.Dive && (AllyActMs < DiveMs || StageOf(Walking) >= 2 && AllyActMs > DiveMs + 350 && AllyActMs < SecondDiveMs);
        long allyFromMs;
        Vec2 allyFrom, allyGoal;
        Place allyPlace;
        readonly HashSet<string> smelled = new HashSet<string>();

        void SetAlly(AllyAct act) { Ally = act; allyFromMs = TimeMs; allyFrom = AllyPos; }

        void TickCompanions()
        {
            if (Beasts == null) return;
            TickFauna();
            TickWildling();
            AllyMoving = false;
            if (!AllyHere) { Ally = AllyAct.Follow; if (KinStorm != null) KinStorm = null; return; }
            TickTrust();
            if (KinStorm != null) { TickKinStorm(); return; }
            if (Saddled) { AllyPos = PlayerPos; AllyFacing = SteedFacing; allyPlace = Place; if (Ally != AllyAct.Follow) SetAlly(AllyAct.Follow); return; }
            if (allyPlace != Place || Vec2.Distance(AllyPos, PlayerPos) > 16)
            {
                allyPlace = Place;
                AllyPos = Resolve(PlayerPos - PlayerFacing * 0.9f, 0.2f);
                SetAlly(AllyAct.Follow);
            }
            if (Riding) { AllyPos = PlayerPos - PlayerFacing * 0.35f; AllyFacing = PlayerFacing; if (Ally != AllyAct.Follow) SetAlly(AllyAct.Follow); return; }
            switch (Ally)
            {
                case AllyAct.Follow: TickFollow(); break;
                case AllyAct.Point:
                    if (Vec2.Distance(AllyPos, allyGoal) > 0.6f) AllyGo(allyGoal, Beasts.FollowSpeed * 1.15f);
                    else AllyFacing = (PlayerPos - AllyPos).NormalizedOr(AllyFacing);
                    if (AllyActMs >= Beasts.PointMs || Vec2.Distance(PlayerPos, allyGoal) < 1) SetAlly(AllyAct.Follow);
                    break;
                default: TickOrder(); break;
            }
            if (Ally == AllyAct.Follow) ActAlone();
            Nose();
        }

        void AllyGo(Vec2 goal, float speed)
        {
            Vec2 to = goal - AllyPos;
            if (to.Length < 0.05f) return;
            AllyFacing = to.NormalizedOr(AllyFacing);
            Vec2 next = AllyPos + AllyFacing * Math.Min(to.Length, speed * Dt);
            AllyPos = Vec2.Distance(AllyPos, PlayerPos) > 7 && Ally == AllyAct.Follow ? next : Resolve(next, 0.2f); // a tree does not keep it for long
            AllyMoving = true;
        }

        void TickFollow()
        {
            Vec2 side = new Vec2(-PlayerFacing.Y, PlayerFacing.X), goal = PlayerPos - PlayerFacing * 0.8f + side * 0.6f;
            float far = Vec2.Distance(AllyPos, PlayerPos);
            if (far > 1.7f || allyRuns) { allyRuns = Vec2.Distance(AllyPos, goal) > 0.3f; AllyGo(goal, Beasts.FollowSpeed * (far > 1.2f ? Math.Min(2.2f, 0.7f + far * 0.18f) : 0.5f)); }
            else AllyFacing = PlayerMoving ? PlayerFacing : AllyFacing;
        }
        bool allyRuns;

        /// <summary>A weasel notices by itself where something was put away. The others have to be asked.</summary>
        void Nose()
        {
            if (Ally != AllyAct.Follow || Hunted || !InLand) return;
            if (ClueNear(9) is string clue) { if (smelled.Add("clue." + clue)) Emit(EventKind.BeastSmells, BeastSpot(Place, clue), 1, Walking.Def.Id); return; }
            if (Beside(CompanionsDef.Weasel) && Goods != null)
                foreach (SpotState s in Spots)
                {
                    if (s.Def.Place != Place || s.Def.Nook < 0 || s.Empty || Vec2.Distance(SpotAt(s), AllyPos) > 8 || !smelled.Add(Place + "." + s.Def.Nook)) continue;
                    Emit(EventKind.BeastSmells, SpotAt(s), 0, Walking.Def.Id);
                    return;
                }
            if (Beside(CompanionsDef.Cat) && AtPlain && !Heard.Contains("beast.clue.shadow") && !SoulOut && PersonOf(Beasts.Keeper.Id) is Villager v && IsHere(v) && !IsHeir(v.Def.Id) && Vec2.Distance(v.Position, PlayerPos) < 2.6f)
            {
                Heard.Add("beast.clue.shadow");
                Emit(EventKind.BeastShadow, v.Position);
            }
        }

        /// <summary>Something old that only this one of them can find, or null.</summary>
        string ClueNear(float reach)
        {
            string clue = Beside(CompanionsDef.Weasel) && AtPlain ? CompanionsDef.Bowl : Beside(CompanionsDef.Otter) && AtCoast ? CompanionsDef.Leash : null;
            return clue != null && !Heard.Contains("beast.clue." + clue) && Vec2.Distance(PlayerPos, BeastSpot(Place, clue)) <= reach ? clue : null;
        }

        void ReachForBeasts(Action<string, Vec2> reach) { if (Beasts != null && AllyHere && ClueNear(3) is string clue) reach("oldthing." + clue, BeastSpot(Place, clue)); }
        /// <summary>For whoever draws it: what the one at the side has its nose to, or null.</summary>
        public string OldThing => Beasts != null && AllyHere ? ClueNear(9) : null;
        public void DigUp(string clue) { if (Reaches("oldthing." + clue)) Heard.Add("beast.clue." + clue); }

        // ---- orders ----

        bool FoeAwake(out Vec2 at) => EnemyAt(out at) && !GreatUnder && (ShadeHere ? Shade != ShadePhase.Idle : Duelist != DuelistState.Idle);

        void OrderAlly()
        {
            if (!AllyHere || SoulOut || Ally > AllyAct.Point) { Refuse(AllyHere ? "beast_busy" : "no_beast"); return; }
            if (TimeMs < AllyReadyMs) { Refuse("beast_tired"); return; }
            CompanionDef d = Walking.Def;
            if (!FoeAwake(out Vec2 foe) || Vec2.Distance(foe, PlayerPos) > Beasts.OrderReach) { SendLooking(); return; }
            if (d.IsPet) { Refuse("beast_small"); return; }
            if (KinStorm != null || Astride != null) { Refuse("beast_busy"); return; }
            if (QiMilli < OrderQi(d) * 1000) { Refuse("no_qi"); return; }
            buffered = Command.None;
            QiMilli -= OrderQi(d) * 1000;
            QiRegenFromMs = TimeMs + Tuning.QiRegenDelayMs;
            AllyReadyMs = TimeMs + d.CooldownMs;
            SetAlly(ActOf(d));
            Emit(EventKind.BeastOrdered, AllyPos, 0, d.Id);
        }
        int OrderQi(CompanionDef d) => HeartsOf(Walking) == 4 ? 0 : d.Qi;
        static AllyAct ActOf(CompanionDef d)
        {
            switch (d.Id)
            {
                case CompanionsDef.Weasel: return AllyAct.Dive;
                case CompanionsDef.Otter: return AllyAct.Splash;
                case CompanionsDef.Cat: return AllyAct.Taunt;
                case CompanionsDef.Horse: return AllyAct.Ram;
                case CompanionsDef.Toad: return AllyAct.Rain;
                case CompanionsDef.Turtle: return AllyAct.Shield;
                case CompanionsDef.Rooster: return AllyAct.Crow;
                case CompanionsDef.Deer: return AllyAct.Mend;
                case CompanionsDef.Pangolin: return AllyAct.Roll;
                case CompanionsDef.EmberFox:
                case CompanionsDef.GoldFox:
                case CompanionsDef.RedDragon:
                case CompanionsDef.Wyrm: return AllyAct.Blaze;
                case CompanionsDef.NightFox: return AllyAct.Crow;
                case CompanionsDef.FrostFox:
                case CompanionsDef.FrostWyrm: return AllyAct.Splash;
                case CompanionsDef.BlossomFox:
                case CompanionsDef.GoldDragon: return AllyAct.Mend;
                case CompanionsDef.BlackWarrior:
                case CompanionsDef.JadeFox: return AllyAct.Shield;
                case CompanionsDef.Elephant: return AllyAct.Ram;
                case CompanionsDef.RedMane: return AllyAct.Blaze;
                case CompanionsDef.Nghe:
                case CompanionsDef.LacBird: return AllyAct.Crow;
                case CompanionsDef.RainbowDeer: return AllyAct.Mend;
                case CompanionsDef.Quetzal: return AllyAct.Wave;
                case CompanionsDef.WhiteDragon:
                case CompanionsDef.YingLong: return AllyAct.Wave;
                case CompanionsDef.BlackDragon: return AllyAct.Rain;
                case CompanionsDef.Carp:
                case CompanionsDef.Kunpeng: return AllyAct.Wave;
                case CompanionsDef.Fox:
                case CompanionsDef.Phoenix: return AllyAct.Blaze;
                case CompanionsDef.Dragon:
                case CompanionsDef.Sleipnir: return AllyAct.Rain;
                case CompanionsDef.Unicorn:
                case CompanionsDef.Pegasus: return AllyAct.Mend;
                case CompanionsDef.Tiger:
                case CompanionsDef.Griffin: return AllyAct.Ram;
                case CompanionsDef.Wolf: return AllyAct.Crow;
                default: return AllyAct.Bark;
            }
        }

        int Raised(int n) => n * Beasts.StagePercent[StageOf(Walking)] / 100;

        void TickOrder()
        {
            CompanionDef d = Walking.Def;
            if (!FoeAwake(out Vec2 foe)) { SetAlly(AllyAct.Follow); return; }
            bool awake = StageOf(Walking) >= 2;
            long ms = AllyActMs;
            void Bite(int amount, int hold)
            {
                Emit(EventKind.BeastStruck, foe, amount, d.Id);
                if (amount > 0) Trusts(Walking, Kin.FightTrust);
                if (StrikeFoe(Raised(amount), "beast." + d.Id) && hold > 0 && FoeAwake(out _)) HoldFoe(Raised(hold));
            }
            switch (Ally)
            {
                case AllyAct.Dive:
                    if (ms <= DiveMs) AllyPos = allyFrom + (foe - allyFrom) * (ms / (float)DiveMs);
                    if (ms == DiveMs) Bite(d.Damage, d.HoldMs);
                    else if (ms == SecondDiveMs && awake) { AllyPos = foe; Bite(d.Damage, 0); }
                    else if (ms >= (awake ? SecondDiveMs : DiveMs) + 300) SetAlly(AllyAct.Follow);
                    break;
                case AllyAct.Splash:
                    if (Vec2.Distance(AllyPos, foe) > 2.2f) AllyGo(foe, Beasts.FollowSpeed * 1.6f); else AllyFacing = (foe - AllyPos).NormalizedOr(AllyFacing);
                    if (ms == SplashAtMs)
                    {
                        Vec2 along = (foe - AllyPos).NormalizedOr(new Vec2(1, 0));
                        if (Arts != null) AddStrip(foe - along * 1.8f, foe + along * 1.8f, Raised(5000) / TickMs * TickMs);
                        foeWetUntilMs = Math.Max(foeWetUntilMs, TimeMs + Raised(5000));
                        Bite(d.Damage, awake ? d.HoldMs : 0);
                    }
                    else if (ms >= SplashAtMs + 300) SetAlly(AllyAct.Follow);
                    break;
                case AllyAct.Taunt:
                {
                    // Round and round, always just out of reach.
                    float turn = (float)(ms / 1000.0 * 2.6);
                    Vec2 off = allyFrom - foe;
                    float a0 = (float)Math.Atan2(off.Y, off.X) + turn;
                    AllyGo(foe + new Vec2((float)Math.Cos(a0), (float)Math.Sin(a0)) * 2.4f, Beasts.FollowSpeed * 1.8f);
                    if (ms == 200 && !Lures) Bite(0, d.HoldMs / 4);
                    if (ms < Raised(d.HoldMs)) break;
                    Bite(awake ? d.Damage * 2 : d.Damage, 0);
                    SetAlly(AllyAct.Follow);
                    break;
                }
                case AllyAct.Bark:
                    AllyFacing = (foe - AllyPos).NormalizedOr(AllyFacing);
                    if (ms == BarkAtMs)
                    {
                        bool raised = ShadeHere ? Shade == ShadePhase.Telegraph : Duelist == DuelistState.Telegraph;
                        Bite(raised ? d.Damage * 2 : d.Damage, raised ? d.HoldMs : d.HoldMs / 2);
                        if (awake) DashReadyMs = Math.Min(DashReadyMs, TimeMs);
                    }
                    else if (ms >= BarkAtMs + 300) SetAlly(AllyAct.Follow);
                    break;
                default: TickLaterOrder(foe, awake, ms, Bite); break;
            }
        }

        /// <summary>A common foe goes for the cat while it dances. The great ones only look round once.</summary>
        bool Lures => ShadeHere && !FightsGreat && !FightsWarden;
        bool Taunting => AllyHere && Ally == AllyAct.Taunt && AllyActMs > 200 && Lures;

        /// <summary>Nobody to fight: it goes and looks for something.</summary>
        void SendLooking()
        {
            buffered = Command.None;
            AllyReadyMs = TimeMs + 2000;
            float reach = Beasts.SniffReach * Beasts.StagePercent[StageOf(Walking)] / 100, best = reach;
            if (Walking.Def.Id == CompanionsDef.Cat && CurfewOn)
            {
                Watchman near = null;
                foreach (Watchman m in Watch) { float d = Vec2.Distance(m.Position, PlayerPos); if (d < best) { best = d; near = m; } }
                if (near != null)
                {
                    // It lets itself be seen on the far side of him.
                    Vec2 away = Resolve(near.Position + (near.Position - PlayerPos).NormalizedOr(new Vec2(1, 0)) * 5, 0.3f);
                    near.State = WatchState.Search;
                    near.LastSeen = away;
                    near.WaitMs = Town.SearchMs;
                    near.NoticedMs = 0;
                    near.Path.Clear();
                    allyGoal = away;
                    AllyReadyMs = TimeMs + Walking.Def.CooldownMs;
                    SetAlly(AllyAct.Point);
                    Emit(EventKind.BeastPoints, away, 2, Walking.Def.Id);
                    return;
                }
            }
            bool found = false;
            void Try(Vec2 at) { float d = Vec2.Distance(at, PlayerPos); if (d < best && !IsSunk(at)) { best = d; allyGoal = at; found = true; } }
            if (InLand && ClueNear(reach) is string clue) Try(BeastSpot(Place, clue));
            else if (Goods != null) foreach (SpotState s in Spots) if (s.Def.Place == Place && s.Def.Nook >= 0 && !s.Empty) Try(SpotAt(s));
            if (!found) { Emit(EventKind.BeastPoints, AllyPos, 0, Walking.Def.Id); return; }
            SetAlly(AllyAct.Point);
            Emit(EventKind.BeastPoints, allyGoal, 1, Walking.Def.Id);
        }

        // ---- looking after them ----

        public bool CanTendBeasts => Free && Beasts != null && !OnRiver && !Hunted && Companions.Count > 0;
        public void CallAlong(Companion c)
        {
            if (!CanTendBeasts || c != null && !Companions.Contains(c)) return;
            Walking = c;
            if (c == null) return;
            allyPlace = Place;
            AllyPos = Resolve(PlayerPos - PlayerFacing * 1.4f, 0.2f);
            SetAlly(AllyAct.Follow);
        }

        /// <summary>What it would eat of what is carried: what it likes best first.</summary>
        public Item MealFor(Companion c) => Goods == null ? null : Bag.Find(i => i.Def.Id == c.Def.Food) ?? Ration ?? Bag.Find(i => i.How == "fished" && i.Def.Heal > 0);
        public bool CanFeed(Companion c) => CanTendBeasts && c.FedDay < Day && MealFor(c) != null;
        /// <summary>True when it has come into another age.</summary>
        public bool Feed(Companion c)
        {
            if (!CanFeed(c)) return false;
            Item meal = MealFor(c);
            int before = StageOf(c);
            c.Growth = Math.Min(Beasts.Need(c.Def, 1), c.Growth + (meal.Def.Id == c.Def.Food ? 2 : 1));
            c.FedDay = Day;
            Trusts(c, meal.Def.Id == c.Def.Food ? 2 * Kin.FeedTrust : Kin.FeedTrust);
            Lose(meal);
            return StageOf(c) > before;
        }

        // ---- the keeper ----

        public int BeastCluesFound { get { int n = 0; foreach (string s in new[] { "bowl", "leash", "shadow" }) if (Heard.Contains("beast.clue." + s)) n++; return n; } }
        public string KeeperEnd => Array.Find(KeeperEnds, e => Heard.Contains("keeper_end." + e));
        public bool CanEndKeeper => Free && Beasts != null && Heard.Contains("keeper_owned") && KeeperEnd == null && !IsHeir(Beasts.Keeper.Id);
        public static string PrizeOfKeeper(string how) => how == "stay" ? ShortLeash : how == "rest" ? DogBowl : OldCollar;
        public void EndKeeper(string how, string name = null)
        {
            if (!CanEndKeeper || Array.IndexOf(KeeperEnds, how) < 0) return;
            Heard.Add("keeper_end." + how);
            if (how != "stay") { Heard.Add("gone." + Beasts.Keeper.Id); }
            if (how == "rest") PassDays(1);
            if (Goods != null) Gain(PrizeOfKeeper(how), "given", Beasts.Keeper.Id);
            if (how == "come")
            {
                var c = new Companion { Def = Beasts.Of(CompanionsDef.Dog), Name = name, Growth = Beasts.Grow[0] };
                Companions.Add(c);
                Vec2 at = KeeperSpot;
                CallAlong(c);
                if (Walking == c) AllyPos = at;
            }
            TickWildFolk();
        }
        /// <summary>Next kind he would talk about: one that is not here yet.</summary>
        public CompanionDef TellOfBeast()
        {
            CompanionDef d = Beasts.Kinds.Find(k => k.Bond != BondKind.Story && !k.Roams && CompanionOf(k.Id) == null && !HasMet(k.Id) && !HasHeardOfBeast(k.Id)) ?? Beasts.Kinds.Find(k => k.Bond != BondKind.Story && !k.Roams && CompanionOf(k.Id) == null);
            if (d != null) Heard.Add("beast.told." + d.Id);
            return d;
        }
        public bool CanTakeFeed => Free && Goods != null && KeeperEnd == "stay" && Day >= FeedDay + Beasts.FeedDays;
        public void TakeFeed() { if (!CanTakeFeed) return; FeedDay = Day; Gain("heal.meat", "given", Beasts.Keeper.Id); }

        // ---- for tests, previews and the automatic run ----

        public Companion RehearseCompanion(string id, int growth)
        {
            Companion c = CompanionOf(id);
            if (c == null) Companions.Add(c = new Companion { Def = Beasts.Of(id) });
            c.Growth = Math.Min(Beasts.Need(c.Def, 1), growth);
            Walking = c;
            allyPlace = Place;
            AllyPos = Resolve(PlayerPos - PlayerFacing * 0.9f, 0.2f);
            SetAlly(AllyAct.Follow);
            AllyReadyMs = 0;
            return c;
        }
        public void RehearseAlly(AllyAct act) => SetAlly(act);
        public void RehearseNoShy() => ShyDays.Clear();
    }
}
