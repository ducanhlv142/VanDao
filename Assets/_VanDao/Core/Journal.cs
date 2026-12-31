using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    public enum BookPage { Open, Told, People, Learned }

    /// <summary>One line in the player's own book. It is written from the world as it stands, so it is never out of date and needs no place in a save.</summary>
    public sealed class BookEntry
    {
        public string Id, Title, Body;
        /// <summary>Where one would go for it, or null when nobody could say.</summary>
        public Place? Where;
        /// <summary>The exact spot, asked for only while the player stands in that place. May answer null.</summary>
        public Func<Vec2?> At;
        public bool Fresh;
    }

    /// <summary>Something people tell to whoever asks what is new.</summary>
    public sealed class Rumour
    {
        public string Id;
        public Place Where;
        /// <summary>The mark it puts on the map, or null.</summary>
        public string Mark;
        public string[] Tellers;
        /// <summary>Still news to this player, and of some use to them.</summary>
        public Func<World, bool> Open;
        public Func<World, Vec2?> At;
    }

    // The way from anywhere to anywhere, and which line of the book is being followed.
    public sealed partial class World
    {
        static readonly (Place a, Place b)[] Ways =
        {
            (Place.Landing, Place.Plain), (Place.Landing, Place.Forest), (Place.Landing, Place.Pier), (Place.Landing, Place.Reeds), (Place.Landing, Place.Temple),
            (Place.Forest, Place.Slope), (Place.Slope, Place.Cave), (Place.Slope, Place.Rift), (Place.Slope, Place.Plain),
            (Place.Plain, Place.Coast), (Place.Plain, Place.Town), (Place.Plain, Place.Sky), (Place.Plain, Place.Mount), (Place.Plain, Place.Nether)
        };

        static Place? Across((Place a, Place b) way, Place from) => way.a == from ? way.b : way.b == from ? way.a : (Place?)null;

        /// <summary>The next place on the shortest way there, or null when no way leads on foot or by boat.</summary>
        public static Place? NextStep(Place from, Place to)
        {
            if (from == to) return null;
            var towards = new Dictionary<Place, Place> { [to] = to }; // laid from the far end, so what is written at a place is where to go next
            var open = new Queue<Place>();
            open.Enqueue(to);
            while (open.Count > 0)
            {
                Place at = open.Dequeue();
                foreach (var way in Ways)
                    if (Across(way, at) is Place next && !towards.ContainsKey(next))
                    {
                        towards[next] = at;
                        if (next == from) return at;
                        open.Enqueue(next);
                    }
            }
            return null;
        }

        static bool ByBoat(Place p) => p == Place.Reeds || p == Place.Temple;
        /// <summary>Is the way between these two the ferry?</summary>
        public static bool IsFerry(Place from, Place to) => ByBoat(from) || ByBoat(to);

        /// <summary>Where the player has to stand to go on to the next place.</summary>
        public Vec2? WayOut(Place next)
        {
            if (Wilds == null || OnRiver || Dreaming || SetApart) return null;
            if (IsFerry(Place, next)) return FerrymanAt;
            if (AtPlain && next == Place.Sky) return UpdraftAt;
            if (AtPlain && next == Place.Mount) return StairAt;
            if (AtPlain && next == Place.Nether) return FordAt;
            return GatesHere.TryGetValue(next, out Vec2 gate) ? gate : (Vec2?)null;
        }

        public bool HasBeen(Place p) =>
            p == Place || p == Place.Landing || (p >= Place.Plain ? StateOf(p).Known > 0
            : p == Place.Market ? Heard.Contains("seen.market") : p == Place.Temple ? KnowsTemple && (RulesRead || Heard.Contains("been.Temple"))
            : Heard.Contains("been." + p) || p == Place.Forest && RootDay >= 0 || p == Place.Pier && PierDay >= 0);

        const string Pin = "pin:";
        /// <summary>The line of the book the player follows, or null.</summary>
        public string Pinned { get { foreach (string s in Heard) if (s.StartsWith(Pin, StringComparison.Ordinal)) return s.Substring(Pin.Length); return null; } }
        public void FollowLine(string id)
        {
            if (Pinned is string old) Heard.Remove(Pin + old);
            if (id != null) Heard.Add(Pin + id);
        }
    }

    /// <summary>The player's own book: what is open, what people tell, who was met, what was learned. It gathers what every other part already knows.</summary>
    public sealed partial class GameFlow
    {
        // ---- what is still open ----

        List<BookEntry> OpenLines()
        {
            World w = World;
            var list = new List<BookEntry>();
            void Add(string id, string body, Place? where = null, Func<Vec2?> at = null, string title = null)
            {
                if (!string.IsNullOrEmpty(body)) list.Add(new BookEntry { Id = id, Title = title ?? T("ui.lead." + id), Body = body, Where = where, At = at });
            }
            if (w.OnRiver || w.Paths == null || !w.PlayerAlive) return list;
            Func<Vec2?> Mark(string id) => () => w.InLand && w.LandMap.Ground.Points.TryGetValue(id, out Vec2 p) ? p : (Vec2?)null;
            Func<Vec2?> Person(string id) => () => id == null ? null : w.HolderOf(id) == null ? null : SpotOfPerson(id);
            Func<Vec2?> Spot(Func<Vec2> at) => () => at();
            string Of(List<VillagerDef> people, string trade) => people.Find(v => v.Trade == trade)?.Id;
            string healer = w.Villagers.Find(v => v.Def.Trade == "healer")?.Def.Id;

            // The brother and the sister.
            if (OnErrand && w.Sister < SisterState.Met) Add("sister", T(w.Place == Place.Reeds ? "ui.errand.search" : w.KnowsWhereToLook ? "ui.errand.boat" : "ui.errand.ask"), w.KnowsWhereToLook ? Place.Reeds : Place.Landing);
            else if (OnErrand && w.Sister == SisterState.Met && !SheIsAnswered) Add("sister", T("ui.errand.talk") + LabelOf(Her), Place.Reeds, Person(Her));
            else if (OnErrand && w.Sister == SisterState.Met && w.DuelistAlive && !HeHeard("told_truth") && !HeHeard("told_not_found")) Add("sister", T("ui.errand.report") + LabelOf(Him), Place.Landing, Person(Him));

            // The player's own.
            if (w.Origin != null && DockLine == null)
            {
                if (w.KinPending) Add("kin", T("ui.story.kin." + w.Origin.Id), Place.Landing, Person(w.Origin.KinId));
                if (w.Heard.Contains("lamp_paid") && !w.Heard.Contains("lamp_named"))
                {
                    bool ready = w.Heard.Contains("lender") || w.IsHeir(w.Origin.KinId);
                    Add("lamp", T(ready ? "ui.story.lamp" : "ui.story.lender"), ready ? Place.Temple : Place.Landing, Person(ready ? w.Paths.AbbotId : w.Origin.KinId));
                }
                if (GraveLine is string grave) Add("grave", grave, Place.Landing, w.CanAskOfGrave ? Person(Of(w.Villagers.ConvertAll(v => v.Def), "fisher")) : Spot(() => w.Opening.Dock.Grave));
                if (PastStep is string step)
                {
                    bool sea = step == "sea" || step == "sea_now";
                    Place? where = step == "abbot" ? Place.Temple : step == "crate" ? Place.Plain : step == "grave" ? Place.Landing : sea ? Place.Coast : step == "book" ? Place.Town : (Place?)null;
                    Add("past", PastLine, where, step == "abbot" ? Person(w.Paths.AbbotId) : step == "crate" ? Spot(() => w.CampAt) : step == "grave" ? Spot(() => w.Opening.Dock.Grave) : sea ? Mark(CoastDef.Steps) : step == "book" ? Mark(TownDef.Archive) : (Func<Vec2?>)null);
                }
                if (w.Plain != null && !w.KnowsPlain) Add("outside", T("ui.story.outside"), Place.Plain);
            }

            // The mountain.
            if (w.Wilds != null)
            {
                if (w.RiftGiftWaits) Add("gift", T("ui.wild.todo.gift"), Place.Rift);
                else if (w.HasBeen(Place.Slope) && !w.Heard.Contains("rift_done")) Add("rift", w.RiftOpen ? T("ui.lead.rift.open") : Fill(T("ui.lead.rift.shut"), w.RiftOpensIn), Place.Rift);
                if (w.Root == RootState.Carried) Add("root", w.Patient == PatientState.Waiting && w.Heard.Contains("root_asked") ? Fill(T("ui.wild.todo.root"), Math.Max(1, w.PatientDay - w.Day)) : T("ui.wild.todo.root_idle"), Place.Landing, Person(healer));
                else if (w.Patient == PatientState.Waiting && w.Heard.Contains("sub_ready")) Add("root", T("ui.wild.todo.sub"), Place.Landing, Person(healer));
                else if (w.PatientHasNews) Add("root", T("ui.wild.todo.news"), Place.Landing, Person(healer));
                if (w.Pier != null && w.PierDay >= 0 && (w.Warden == WardenState.Standing || w.Warden == WardenState.Kneeling)) Add("pier", T("ui.lead.pier.body"), Place.Pier);
            }
            if (w.Plain == null) return list;

            // The wide lands, one after another.
            if (w.Carting != null)
            {
                if (HaulTodo is string load && !w.Escorting) { Place to = w.Carting.Good(w.Bag.Find(i => i.Def.Cargo).Def.Id).To; Add("crate", load, to); }
                if (HaulStoryTodo is string smoke) Add("camp", smoke, Place.Plain, w.Heard.Contains("carter_owned") || w.CampFound ? (Func<Vec2?>)(() => w.CartHere ? w.CartPos : w.CampAt) : Spot(() => w.CampAt));
            }
            if (w.CountOpen) Add("count", PlainCountLine, Place.Plain, w.Clues3 == 3 ? Mark(PlainDef.Sluice) : null);
            if (CoastTodo is string word) Add("steps", word, w.CarriesHerWord ? Place.Coast : Place.Landing, w.CarriesHerWord ? Mark(CoastDef.Steps) : Person(VanDao.Core.World.FerrymanId));
            if (TownTodo is string order)
            {
                bool him = w.HoldsOrder && !w.Heard.Contains("captain_owned") && w.KnowsWhose;
                Add("order", order, Place.Town, him ? Person(w.Town.Who("captain")) : w.HoldsOrder ? null : Mark(TownDef.Archive));
            }
            if (VeinTodo is string nail) Add("nails", nail);
            if (AlchemyTodo is string brew) Add("furnaces", brew, w.AllMarksRead && !w.KnowsWhoseFurnace ? Place.Landing : (Place?)null, Person(healer));
            if (SkyTodo is string kite) Add("letters", kite, Place.Sky, w.LettersCaught == 3 && w.KnowsCut ? Mark(SkyDef.Root) : null);
            if (FeudTodo is string flags)
            {
                if (w.NextTurnDay - w.Day <= 1 && w.Plan(w.NextTurn) is ValueTuple<Side, Place, int> p && w.FlagsAt(p.Item2, p.Item3) is Side held && held != Side.None && (held == Side.Player || held == w.Banner)) Add("feud", flags, p.Item2, Spot(() => w.VeinOf(p.Item2).Eyes[p.Item3]));
                else Add("feud", flags, w.Banner == Side.None ? Place.Plain : (Place?)null, Spot(() => w.FeudCamp("flagmaker")));
            }
            if (w.Mount != null && w.HasBeen(Place.Mount))
            {
                string house = MountTodoFrom(true);
                Pupil lost = w.Pupils.Find(x => x.State == PupilState.Stuck);
                if (house == null && !w.GateRaised) house = Fill(T("ui.lead.mount.raise"), w.Mount.RaiseCoins);
                Add("mount", house, lost != null ? lost.ErrandTo : Place.Mount, lost != null ? Mark(lost.ErrandAt) : w.RaidDue ? Mark(MountDef.Bell) : !w.GateRaised ? Mark(MountDef.Hall) : w.AtGate != null ? Mark("mgate") : w.MenderOwned || w.MountCluesFound == 3 ? Person(Of(w.Mount.People, "stepmender")) : null);
            }
            if (w.Nether != null && w.HasBeen(Place.Nether))
            {
                foreach (var m in VanDao.Core.World.Messages)
                    if (w.MessageState(m.dead) == "asked" && w.LivingFor(m.dead) is string living) Add("word." + m.dead, Fill(T("ui.nether.todo_tell"), Capital(LabelOf(living))), PlaceOfPerson(living), Person(living), T("ui.lead.word"));
                Add("nether", NetherTodoFrom(true) is string far && !far.StartsWith(T("ui.nether.todo_tell").Split('{')[0], StringComparison.Ordinal) ? far : null, Place.Nether);
            }
            foreach (Place land in AllLands)
            {
                if (!w.HasBeen(land)) continue;
                string name = T("place." + land);
                if (w.GreatIn(land) is GreatState g && (g.Phase == GreatPhase.Down || w.TracesRead(land) >= 0))
                {
                    string beast = GreatName(g.Def.Id);
                    Add("great." + land, land == w.Place ? GreatTodo : g.Phase == GreatPhase.Down ? Fill(T("ui.great.todo_down"), T("ui.foe." + g.Def.Id)) : Fill(T(w.KnowsDen(land) ? "ui.lead.great.den" : "ui.lead.great.trace"), beast, name, w.GreatMovesIn), land, () => g.Phase == GreatPhase.Down ? g.At : w.GreatNext(land), Fill(T("ui.lead.great"), beast));
                }
                if (w.HasSoulArt && w.Souls.Lost.Exists(l => l.Land == land) && !w.IsQuiet(land)) Add("lost." + land, Fill(T("ui.lead.lost.body"), w.Souls.Lost.FindAll(l => l.Land == land && !w.IsHelped(l)).Count, name), land, null, Fill(T("ui.lead.lost"), name));
            }
            if (w.HasSoulArt && w.BorrowEnd == null && w.KnotsSeen > 0 && w.SoulsHelped > 0) Add("knots", T(w.BorrowerComes ? "ui.soul.todo_borrower" : w.KnotsSeen < SoulDef.KnotTrades.Length ? "ui.soul.todo_knots" : w.Heard.Contains("crate_child") ? "ui.soul.todo_plain" : w.CampFound ? "ui.soul.todo_crate" : "ui.soul.todo_camp"));

            if (w.Insight != null)
            {
                foreach (InsightPlace p in w.Insight.Places)
                {
                    bool found = w.HasFound(p), ripe = w.IsRipe(p.Command) && w.BranchOf(p.Command) == 0;
                    if (!found && !w.HasHeardOf(p) || w.KnowsArt(p.Command) && !ripe) continue;
                    string spot = T("ui.insight.name." + p.Id);
                    Add("insight." + p.Id, ripe ? Fill(T("ui.insight.todo_ripe"), T("ability." + p.ArtId), spot) : !found ? T("ui.lead.insight.told") : T(p.Land == w.Place && w.IsTheHour(p) ? "ui.insight.todo_now" : "ui.insight.when." + p.When.ToString().ToLowerInvariant()), p.Land, Spot(() => w.SpotOf(p)), spot);
                }
                if (w.TeaEnd == null && (w.Heard.Contains("tea_owned") || w.Heard.Contains("sat_behind"))) Add("tea", T("ui.insight.todo_tea"), Place.Plain, Spot(() => w.InsightSpot(Place.Plain, InsightDef.Stall)));
                else if (w.TeaEnd == null && w.HasAllFive && w.Heard.Contains("tea_prints") && !w.IsHeir(w.Insight.Sitter.Id)) Add("tea", T("ui.insight.todo_sitter"), Place.Plain, Person(w.Insight.Sitter.Id));
            }
            if (w.Beasts != null)
            {
                if (w.KeeperEnd == null && !w.IsHeir(w.Beasts.Keeper.Id) && (w.Heard.Contains("keeper_owned") || w.BeastCluesFound == 3)) Add("keeper", T(w.Heard.Contains("keeper_owned") ? "ui.beast.todo_end" : "ui.beast.todo_keeper"), Place.Plain, Person(w.Beasts.Keeper.Id));
                foreach (CompanionDef k in w.Beasts.Kinds)
                    if (k.Bond != BondKind.Story && !k.Roams && w.HasMet(k.Id) && w.CompanionOf(k.Id) == null) Add("beast." + k.Id, T(w.IsShy(k.Id) ? "ui.beast.todo_shy" : "ui.beast.todo." + k.Id), k.Land, Spot(() => w.BeastSpot(k.Land, k.Id)), Capital(T("ui.beast.kind." + k.Id)));
            }
            if (w.Karma != null && w.Ties.Count > 0) Add("ties", Fill(T("ui.lead.ties.body"), w.Ties.Count));
            if (w.Terrain != null && w.LandsOwed.Count > 0) Add("debt", Fill(T("ui.path.way_up_debt"), LandList(w.LandsOwed.Keys)));
            if (SteleTodo is string stone) Add("stele", stone, w.StonecutterLand, Spot(() => w.SteleWaits && w.SteleShownDay >= 0 ? w.SteleSpots(Place.Mount).stone : w.SteleSpots(w.StonecutterLand ?? Place.Plain).man));
            if (ArenaTodo is string stage) Add("arena", stage, Place.Plain, Spot(() => w.ArenaAt));
            if (HomeTodo is string home) Add("home", home, Place.Cave, Spot(() => w.PuppetHere ? w.PuppetAt : w.CornerAt));
            if (AnglerTodo is string fish) { Place at = AnglerTodoAt; Add("fish", fish, at, Spot(() => w.PrizeDue > 0 || w.Tags == 6 ? w.PersonOf(w.Angler.Person.Id).Position : w.PoolIn(at).stand)); }
            if (WantedTodo is string sheet) Add("wanted", sheet, World.Place == Place.Coast || World.Place == Place.Town ? World.Place : Place.Plain, Spot(() => w.PosterIn(w.Place == Place.Coast || w.Place == Place.Town ? w.Place : Place.Plain).board));
            if (NamesakeTodo is (string twin, Place by)) Add("namesake", twin, by, Spot(() => w.PosterIn(by).board));
            if (HurtTodo is string sore) Add("hurt", sore, w.DresserHere && w.HasSeen(HurtDef.Dresser) && !w.NeedsDressing ? Place.Plain : (Place?)null, w.DresserHere && w.HasSeen(HurtDef.Dresser) && !w.NeedsDressing ? Spot(() => w.TentAt) : null);
            if (DresserTodo is string cloth) Add("dresser", cloth, Place.Plain, Spot(() => w.TentAt));
            if (w.KnowsTemple || w.Day > 0) Add("way", PathHint);
            return list;
        }

        static readonly Place[] AllLands = { Place.Plain, Place.Coast, Place.Town, Place.Sky, Place.Mount, Place.Nether };

        // ---- what people tell ----

        public static readonly Rumour[] Rumours =
        {
            new Rumour { Id = "plain", Where = Place.Plain, Tellers = new[] { "porter", "fisher", "healer", "herbalist" }, Open = w => !w.KnowsPlain },
            new Rumour { Id = "forest", Where = Place.Forest, Tellers = new[] { "herbalist", "healer", "porter" }, Open = w => !w.HasBeen(Place.Forest) },
            new Rumour { Id = "pier", Where = Place.Pier, Tellers = new[] { "fisher", "porter" }, Open = w => w.Pier != null && w.PierDay < 0 },
            new Rumour { Id = "rift", Where = Place.Rift, Tellers = new[] { "collier", "seeker", "herbalist" }, Open = w => !w.HasBeen(Place.Slope) },
            new Rumour { Id = "town", Where = Place.Town, Tellers = new[] { "noodle", "thatcher", "drummer", "saltmaker" }, Open = w => w.Town != null && !w.HasBeen(Place.Town) },
            new Rumour { Id = "coast", Where = Place.Coast, Tellers = new[] { "dikekeeper", "noodle", "peddler", "innkeeper" }, Open = w => w.Coast != null && !w.HasBeen(Place.Coast) },
            new Rumour { Id = "veins", Where = Place.Plain, Tellers = new[] { "drummer", "dikekeeper", "healer", "scribe" }, Open = w => w.Veins != null && !AnyHeard(w, "eye.") },
            new Rumour { Id = "ducks", Where = Place.Plain, Tellers = new[] { "noodle", "dikekeeper", "thatcher" }, Open = w => w.Beasts != null && w.Companions.Count == 0 && !w.IsHeir(w.Beasts.Keeper.Id), At = w => w.BeastSpot(Place.Plain, CompanionsDef.Hut) },
            new Rumour { Id = "furnace", Where = Place.Plain, Tellers = new[] { "thatcher", "peddler", "lampman", "scribe" }, Open = w => w.Alchemy != null && w.MarksRead == 0 && !AnyHeard(w, "craft."), At = w => w.HerbsOf(Place.Plain).Furnace },
            new Rumour { Id = "tea", Where = Place.Plain, Tellers = new[] { "drummer", "dikekeeper", "saltmaker", "tinker" }, Open = w => w.Insight != null && w.InsightsFound == 0 && w.TeaEnd == null, At = w => w.InsightSpot(Place.Plain, InsightDef.Stall) },
            new Rumour { Id = "stair", Where = Place.Mount, Mark = "stair", Tellers = new[] { "dikekeeper", "herbalist", "scribe", "swordsman" }, Open = w => w.Mount != null && w.KnowsPlain && !w.HasBeen(Place.Mount) },
            new Rumour { Id = "pillows", Where = Place.Plain, Mark = "pillows", Tellers = new[] { "porter", "lampman", "lanternsmith" }, Open = w => w.Dreams != null && w.KnowsPlain && !w.HasSeen("pillows"), At = w => w.PillowsAt },
            new Rumour { Id = "ford", Where = Place.Nether, Mark = "ford", Tellers = new[] { "thatcher", "shrinekeeper", "diver" }, Open = w => w.Nether != null && w.KnowsPlain && !w.HasBeen(Place.Nether) },
            new Rumour { Id = "market", Where = Place.Town, Mark = TownDef.Cellar, Tellers = new[] { "innkeeper", "lanternsmith", "tinker" }, Open = w => w.Market != null && w.HasBeen(Place.Town) && !w.HasBeen(Place.Market), At = w => w.LandMap.Ground.Points[TownDef.Cellar] },
            new Rumour { Id = "updraft", Where = Place.Sky, Mark = "updraft", Tellers = new[] { "swordsman", "talismanist", "drummer" }, Open = w => w.Sky != null && w.KnowsPlain && w.Realm >= Realm.Foundation && !w.HasBeen(Place.Sky) },
            new Rumour { Id = "soil", Where = Place.Plain, Mark = "soilbearer", Tellers = new[] { "dikekeeper", "swordsman", "scribe" }, Open = w => w.Terrain != null && w.HasCircuit && !w.HasSeen("soilbearer") && !w.HasGone(w.Terrain.Teacher.Id), At = w => w.LieSpot(Place.Plain, VanDao.Core.World.TeacherSpot) },
            new Rumour { Id = "stele", Where = Place.Plain, Mark = "stonecutter", Tellers = new[] { "noodle", "porter", "thatcher", "dikekeeper" }, Open = w => w.Stele != null && w.KnowsPlain && w.SteleStage == 0 && !w.HasSeen("stonecutter"), At = w => w.SteleSpots(Place.Plain).man },
            new Rumour { Id = "arena", Where = Place.Plain, Mark = VanDao.Core.World.ArenaSpot, Tellers = new[] { "dikekeeper", "noodle", "swordsman", "innkeeper" }, Open = w => w.Arena != null && w.KnowsPlain && !w.HasSeen(VanDao.Core.World.ArenaSpot), At = w => w.ArenaAt },
            new Rumour { Id = "fish", Where = Place.Coast, Mark = "angler", Tellers = new[] { "fisher", "noodle", "saltmaker", "innkeeper", "peddler" }, Open = w => w.Angler != null && w.KnowsPlain && !w.HasSeen("angler"), At = w => w.PoolIn(Place.Coast).stand },
            new Rumour { Id = "teller", Where = Place.Plain, Mark = FameDef.Teller, Tellers = new[] { "noodle", "porter", "dikekeeper", "innkeeper", "saltmaker" }, Open = w => w.Fame != null && w.KnowsPlain && !w.HasSeen(FameDef.Teller) && !w.HasGone(w.Fame.TellerPerson.Id), At = w => w.PosterIn(Place.Plain).board },
            new Rumour { Id = "dresser", Where = Place.Plain, Mark = HurtDef.Dresser, Tellers = new[] { "healer", "porter", "thatcher", "dikekeeper", "drummer" }, Open = w => w.HurtRules != null && w.KnowsPlain && !w.HasSeen(HurtDef.Dresser) && !w.HasGone(w.HurtRules.Person.Id), At = w => w.TentAt }
        };

        static bool AnyHeard(World w, string start) { foreach (string s in w.Heard) if (s.StartsWith(start, StringComparison.Ordinal)) return true; return false; }

        readonly HashSet<string> askedToday = new HashSet<string>();
        int askedOn = -1;

        /// <summary>What this person could tell that the player has neither heard nor seen, or null. One thing a day from each.</summary>
        internal Rumour NewsFrom(string id)
        {
            World w = World;
            if (w.Wilds == null || w.OnRiver || w.PersonOf(id) is null) return null;
            if (askedOn != w.Day) { askedOn = w.Day; askedToday.Clear(); }
            if (askedToday.Contains(id)) return null;
            string trade = w.PersonOf(id).Def.Trade;
            return Array.Find(Rumours, r => Array.IndexOf(r.Tellers, trade) >= 0 && !w.Heard.Contains("rumour." + r.Id) && r.Open(w));
        }

        void NewsOptions(string id, List<TalkOption> list)
        {
            if (topic != null || list.Count >= MaxOptions || World.IsHeir(id) || !(NewsFrom(id) is Rumour r)) return;
            list.Add(new TalkOption
            {
                Text = T("talk.ask.rumour"),
                Pick = () => SetLine(TakeNews(id, r))
            });
        }
        /// <summary>It is written down, and this person has told enough for one day.</summary>
        string TakeNews(string id, Rumour r)
        {
            World.Hear("rumour." + r.Id);
            if (r.Mark != null && !World.HasSeen(r.Mark)) World.Hear("told." + r.Mark);
            askedToday.Add(id);
            Say("ui.book.noted", 4);
            return T("talk.rumour." + r.Id);
        }

        List<BookEntry> ToldLines()
        {
            World w = World;
            var list = new List<BookEntry>();
            if (w.Wilds == null) return list;
            foreach (Rumour r in Rumours)
                if (w.Heard.Contains("rumour." + r.Id) && r.Open(w)) list.Add(new BookEntry { Id = "rumour." + r.Id, Title = T("ui.news." + r.Id), Body = T("ui.news." + r.Id + ".body"), Where = r.Where, At = r.At == null ? (Func<Vec2?>)null : () => r.At(w) });
            return list;
        }

        // ---- who was met ----

        /// <summary>Where somebody is to be found, as far as anybody could know. Null for those who are always on the road, or gone.</summary>
        Place? PlaceOfPerson(string id)
        {
            World w = World;
            if (id == VanDao.Core.World.FerrymanId) return Place.Landing;
            if (id == Him) return w.DuelistAlive ? Place.Landing : (Place?)null;
            if (id == Her) return w.Sister == SisterState.Home ? Place.Landing : w.Sister < SisterState.Following ? Place.Reeds : (Place?)null;
            if (w.HasGone(id) || w.IsFellow(id) || w.IsAngler(id) && w.AnglerAway || w.IsNamesake(id) && !w.NamesakeHere) return null;
            if (w.Villagers.Exists(v => v.Def.Id == id)) return Place.Landing;
            if (w.TempleFolk.Exists(v => v.Def.Id == id)) return id == w.StudentId ? Place.Landing : Place.Temple;
            if (w.Wilds == null) return null;
            if (id == w.Wilds.CollierId) return Place.Forest;
            if (id == w.Wilds.SeekerId) return w.Heard.Contains("seeker_gone") ? (Place?)null : w.Heard.Contains("seeker_in") ? Place.Cave : Place.Slope;
            return w.LandOf(id)?.Place;
        }

        Vec2? SpotOfPerson(string id)
        {
            World w = World;
            if (id == VanDao.Core.World.FerrymanId) return w.FerrymanAt;
            if (id == Him) return w.DuelistAlive && w.AtLanding ? w.DuelistPos : (Vec2?)null;
            if (id == Her) return w.SisterInSight ? w.SisterBody.Position : (Vec2?)null;
            Villager v = w.PersonOf(id);
            return v != null && w.IsHere(v) ? v.Position : (Vec2?)null;
        }

        IEnumerable<string> EverybodyThereIs()
        {
            World w = World;
            yield return VanDao.Core.World.FerrymanId;
            yield return Him;
            if (w.SisterBody != null) yield return Her;
            foreach (List<Villager> group in new[] { w.Villagers, w.TempleFolk, w.WildFolk }) foreach (Villager v in group) yield return v.Def.Id;
        }

        List<BookEntry> PeopleLines()
        {
            World w = World;
            var list = new List<BookEntry>();
            foreach (string id in EverybodyThereIs())
            {
                if (!Session.Names.Knows(VanDao.Core.World.PlayerId, w.HolderOf(id))) continue;
                Place? where = PlaceOfPerson(id);
                bool dead = id == Him && w.DuelistKilled;
                string role = Capital(RoleOf(id)), body = role + ". " + (dead ? T("ui.who.dead") : where is Place p ? T("place." + p) + (HomeOf(id, p) is string home ? ", " + home : "") + "." : T(w.IsFellow(id) ? "ui.who.roams" : "ui.who.gone"));
                if (w.IsHeir(id)) body += " " + T("ui.who.heir");
                List<NpcMemory> kept = id == VanDao.Core.World.FerrymanId ? w.FerrymanMemories : id == Him ? w.DuelistMemories : w.PersonOf(id).Memories;
                if (!dead)
                {
                    foreach (string kind in KeptKinds)
                        if (kept.Exists(m => m.Kind == kind && (m.SubjectId == VanDao.Core.World.PlayerId || m.Source == "heard"))) { body += "\n\n" + T("ui.who.kept." + kind); break; }
                    if (w.OwedTo(id) > 0) body += "\n\n" + Fill(T("ui.who.owed"), w.OwedTo(id));
                    else if (id != VanDao.Core.World.FerrymanId && id != Him && w.Shuns(id)) body += "\n\n" + T("ui.who.shuns");
                    if (w.Goods != null && w.SpotOf(id) != null) body += "\n\n" + T("ui.who.sells");
                    if (w.Alchemy != null && w.Alchemy.Buyers.Exists(b => b.Trade == w.PersonOf(id)?.Def.Trade)) body += "\n\n" + T("ui.who.pills");
                }
                if (LastWordsOf(id) is string said) body += "\n\n" + T("ui.who.said") + " “" + said + "”";
                list.Add(new BookEntry { Id = "who." + id, Title = LabelOf(id), Body = body, Where = where, At = () => SpotOfPerson(id) });
            }
            return list;
        }

        /// <summary>What a person may hold against the player or for them, the heaviest first.</summary>
        static readonly string[] KeptKinds = { "found_out", "saw_struck_unready", "saw_kill", "went_unpaid", "saw_flight", "given_lamp", "saw_return", "kin_yes", "kin_no", "saw_peace", "heard_fight" };

        string HomeOf(string id, Place p)
        {
            LandDef land = p >= Place.Plain ? World.StateOf(p).Def : null;
            return land != null && land.Homes.TryGetValue(id, out string home) && HasText("ui.mark." + home) ? T("ui.mark." + home) : null;
        }

        string LastWordsOf(string id)
        {
            const int Most = 170;
            for (int i = Said.Count - 1; i >= 0; i--)
                if (Said[i].WhoId == id && !Said[i].Mine)
                {
                    string s = Said[i].Text.Replace('\n', ' ');
                    if (s.Length <= Most) return s;
                    int cut = s.LastIndexOf(' ', Most);
                    return s.Substring(0, cut > 0 ? cut : Most) + "…";
                }
            return null;
        }

        // ---- what was learned ----

        /// <summary>One page for each thing there is to do, there from the moment the player meets it.</summary>
        public static readonly (string id, Func<World, bool> known)[] Lessons =
        {
            ("fight", w => true),
            ("people", w => !w.OnRiver),
            ("gear", w => !w.OnRiver && w.Goods != null),
            ("way", w => w.KnowsTemple || w.KnowsVein || w.Day > 0),
            ("gates", w => w.Way?.Gates != null && w.Progress >= VanDao.Core.World.FullProgress / 2),
            ("arts", w => w.Arts != null && Array.Exists(ArtCatalog.Ids, a => w.KnowsArt(ArtCatalog.First + Array.IndexOf(ArtCatalog.Ids, a)))),
            ("wilds", w => w.HasBeen(Place.Forest)),
            ("seclusion", w => w.CaveOpen && w.HasBeen(Place.Cave)),
            ("lands", w => w.KnowsPlain),
            ("road", w => w.Karma != null && w.RoadCount > 0),
            ("veins", w => w.Veins != null && AnyHeard(w, "eye.")),
            ("alchemy", w => w.Alchemy != null && (w.BedDays.Count > 0 || w.MarksRead > 0 || AnyHeard(w, "craft."))),
            ("haul", w => w.Heard.Contains("haul_seen")),
            ("tide", w => w.Coast != null && w.HasBeen(Place.Coast)),
            ("curfew", w => w.Town != null && w.HasBeen(Place.Town)),
            ("great", w => w.Greats != null && AnyHeard(w, "great_known.")),
            ("feud", w => w.Feud != null && w.FeudBegun),
            ("insight", w => w.Insight != null && w.InsightsFound > 0),
            ("companions", w => w.Beasts != null && (w.Companions.Count > 0 || AnyHeard(w, "beast.met."))),
            ("steeds", w => w.Beasts != null && w.Companions.Exists(c => c.Def.Steed != null)),
            ("dreams", w => w.HasSeen("pillows")),
            ("market", w => w.Heard.Contains("seen.market")),
            ("arena", w => w.Heard.Contains("been.Arena")),
            ("home", w => w.HasHome),
            ("fame", w => AnyHeard(w, "fame.called.")),
            ("wanted", w => w.NoticesSoFar > 0),
            ("hurts", w => w.Hurts.Count > 0 || w.Scars.Count > 0),
            ("tent", w => w.HasSeen(HurtDef.Dresser)),
            ("fish", w => w.Heard.Contains("fish.tried")),
            ("ride", w => w.HasCircuit),
            ("sky", w => w.Sky != null && w.HasBeen(Place.Sky)),
            ("mount", w => w.Mount != null && w.HasBeen(Place.Mount)),
            ("force", w => w.KnowsBorrowing),
            ("nether", w => w.Nether != null && w.HasBeen(Place.Nether)),
            ("stele", w => w.Heard.Contains("stele.told")),
            ("fellows", w => w.Fellows.Exists(f => f.Met)),
            ("soul", w => w.HasSoulArt)
        };

        readonly HashSet<string> freshPages = new HashSet<string>();

        List<BookEntry> LearnedLines()
        {
            var list = new List<BookEntry>();
            foreach (var l in Lessons) if (l.known(World)) list.Add(new BookEntry { Id = "page." + l.id, Title = T("ui.page." + l.id), Body = T("ui.page." + l.id + ".body"), Fresh = freshPages.Contains(l.id) });
            return list;
        }

        // ---- the book itself ----

        List<BookEntry> openCache;
        World cacheOf;
        long cacheMs;
        int cacheHeard;
        Place cachePlace;

        /// <summary>The open lines, a quarter of a second old at most. The corner of the screen asks for them every frame.</summary>
        List<BookEntry> OpenNow
        {
            get
            {
                World w = World;
                if (openCache != null && cacheOf == w && cachePlace == w.Place && cacheHeard == w.Heard.Count && w.TimeMs >= cacheMs && w.TimeMs - cacheMs < 250) return openCache;
                cacheOf = w; cachePlace = w.Place; cacheHeard = w.Heard.Count; cacheMs = w.TimeMs;
                return openCache = OpenLines();
            }
        }

        public BookPage BookPage { get; private set; }
        public int BookRow { get; private set; }
        public IReadOnlyList<BookEntry> BookLines { get; private set; } = new BookEntry[0];
        public BookEntry BookEntry => BookRow < BookLines.Count ? BookLines[BookRow] : null;
        readonly int[] pageCounts = new int[4];
        /// <summary>How much stands on each page, counted when a page is turned.</summary>
        public int CountOf(BookPage page) => pageCounts[(int)page];

        List<BookEntry> LinesOf(BookPage page) => page == BookPage.Open ? OpenLines() : page == BookPage.Told ? ToldLines() : page == BookPage.People ? PeopleLines() : LearnedLines();

        void OpenBook()
        {
            if (World.OnRiver || World.Dreaming || !World.PlayerAlive) return;
            Open(GameScreen.Book);
            TurnPage(freshPages.Count > 0 && BookPage != BookPage.Learned && OpenNow.Count == 0 ? BookPage.Learned : BookPage);
        }

        public void TurnPage(BookPage to)
        {
            BookPage = to;
            for (int i = 0; i < pageCounts.Length; i++) { List<BookEntry> lines = LinesOf((BookPage)i); pageCounts[i] = lines.Count; if (i == (int)to) BookLines = lines; }
            string pinned = World.Pinned;
            int at = -1;
            for (int i = 0; i < BookLines.Count; i++) if (BookLines[i].Id == pinned || at < 0 && BookLines[i].Fresh) at = i;
            BookRow = Math.Max(0, at);
            ReadLine();
        }

        public void PointLine(int row)
        {
            if (row < 0 || row >= BookLines.Count) return;
            BookRow = row;
            ReadLine();
        }

        void ReadLine() { if (BookEntry is BookEntry e && e.Id.StartsWith("page.", StringComparison.Ordinal)) freshPages.Remove(e.Id.Substring(5)); }

        /// <summary>Everything but a page of lessons can be followed: the corner shows it and an arrow points there.</summary>
        public bool CanFollow(BookEntry e) => e != null && BookPage != BookPage.Learned && (BookPage == BookPage.Open || e.Where != null);

        public void FollowLine()
        {
            if (!CanFollow(BookEntry)) return;
            World.FollowLine(World.Pinned == BookEntry.Id ? null : BookEntry.Id);
            following = null;
            followedTitle = null;
            Say(World.Pinned == null ? "ui.book.unpinned" : "ui.book.pinned", 3);
        }

        void PressBook(GameAction a)
        {
            const int Pages = 4;
            switch (a)
            {
                case GameAction.Book: case GameAction.Back: Open(GameScreen.Play); break;
                case GameAction.Up: PointLine(BookRow > 0 ? BookRow - 1 : BookLines.Count - 1); break;
                case GameAction.Down: PointLine(BookRow < BookLines.Count - 1 ? BookRow + 1 : 0); break;
                case GameAction.Prev: TurnPage((BookPage)(((int)BookPage + Pages - 1) % Pages)); break;
                case GameAction.Next: case GameAction.SwapOutfit: TurnPage((BookPage)(((int)BookPage + 1) % Pages)); break;
                case GameAction.Choice1: case GameAction.Choice2: case GameAction.Choice3: case GameAction.Choice4: TurnPage((BookPage)(a - GameAction.Choice1)); break;
                case GameAction.Interact: FollowLine(); break;
                case GameAction.Inventory: if (Guided) TurnBoard(GameScreen.Bag); break;
                case GameAction.Skills: if (Guided) TurnBoard(GameScreen.Skills); break;
                case GameAction.Map: if (Guided) TurnBoard(GameScreen.Map); break;
            }
        }

        // ---- following a line ----

        BookEntry following;
        /// <summary>What it was called when it was last seen, for the stroke through it.</summary>
        string followedTitle;
        long missingFromMs = -1;

        /// <summary>The line being followed, as it stands now, or null.</summary>
        public BookEntry Followed
        {
            get
            {
                string id = World.Pinned;
                if (id == null) return null;
                if (following != null && following.Id == id && !id.StartsWith("rumour.", StringComparison.Ordinal) && !id.StartsWith("who.", StringComparison.Ordinal)) return OpenNow.Find(e => e.Id == id);
                if (following?.Id == id) return following;
                foreach (BookPage page in new[] { BookPage.Open, BookPage.Told, BookPage.People })
                    if (LinesOf(page).Find(e => e.Id == id) is BookEntry e) return following = e;
                return null;
            }
        }

        /// <summary>Where the arrow points in the place the player is in, or null.</summary>
        public Vec2? GuidePoint
        {
            get
            {
                World w = World;
                if (Screen != GameScreen.Play && Screen != GameScreen.Map || w.OnRiver || w.SoulOut || w.Dreaming || w.SetApart || w.RoadPlaying || !(Followed is BookEntry e) || !(e.Where is Place where)) return null;
                return where == w.Place ? e.At?.Invoke() : VanDao.Core.World.NextStep(w.Place, where) is Place next ? w.WayOut(next) : null;
            }
        }

        /// <summary>The same in words.</summary>
        public string GuideTo(BookEntry e)
        {
            World w = World;
            if (e?.Where is Place where)
            {
                string There(Vec2 at)
                {
                    float far = Vec2.Distance(w.PlayerPos, at);
                    return far < 2.2f ? T("ui.book.here") : Fill(T("ui.book.way"), T("ui.dir." + w.DirectionTo(at)), Math.Max(5, (int)Math.Round(far * 1.4f / 5) * 5));
                }
                if (where == w.Place) return e.At?.Invoke() is Vec2 at ? There(at) : T("ui.book.about");
                if (VanDao.Core.World.NextStep(w.Place, where) is Place next && w.WayOut(next) is Vec2 gate)
                    return (VanDao.Core.World.IsFerry(w.Place, next) ? Fill(T("ui.book.ferry"), T("place." + where)) : next == where ? Fill(T("ui.book.to"), T("place." + where)) : Fill(T("ui.book.through"), T("place." + where), T("place." + next))) + " " + There(gate);
                return Fill(T("ui.book.at"), T("place." + where));
            }
            return null;
        }

        /// <summary>For the corner of the screen.</summary>
        string PinLine => Followed is BookEntry e ? (e.Id.StartsWith("who.", StringComparison.Ordinal) ? Fill(T("ui.book.find"), e.Title) : e.Id.StartsWith("rumour.", StringComparison.Ordinal) ? e.Title : e.Body) + (GuideTo(e) is string way ? "\n" + way : "") : null;

        /// <summary>For the map: the spot in that land the followed line leads to.</summary>
        public Vec2? GuideOnMap => World.InLand ? GuidePoint : null;

        /// <summary>One quiet line that says there is more than what stands in the corner.</summary>
        public string BookHint
        {
            get
            {
                World w = World;
                if (!Guided || Screen != GameScreen.Play || w.OnRiver || w.Dreaming || w.SetApart || w.InTrial || w.RoadPlaying) return null;
                int open = OpenNow.Count;
                return freshPages.Count > 0 ? Fill(T("ui.book.hint_fresh"), freshPages.Count) : open > 1 ? Fill(T("ui.book.hint"), open) : null;
            }
        }

        string PlainCountLine => World.Clues3 == 0 ? T("ui.plain.todo") : World.Clues3 < 3 ? Fill(T("ui.plain.todo_clues"), World.Clues3) : T("ui.plain.todo_all");

        // ---- what gets written by itself ----

        double bookIn;
        World bookOf;

        /// <summary>Twice a second: a page for whatever was met for the first time, and a stroke through what is over.</summary>
        void KeepBook(double seconds)
        {
            World w = World;
            if (!Guided || Screen != GameScreen.Play || w.Wilds == null) return;
            if (bookOf != w) { bookOf = w; freshPages.Clear(); following = null; followedTitle = null; missingFromMs = -1; askedToday.Clear(); bookIn = 0; }
            if ((bookIn -= seconds) > 0) return;
            bookIn = 0.5;
            bool first = w.Heard.Add("book"); // a life begun before there was a book knows what it knows
            foreach (var l in Lessons)
            {
                if (w.Heard.Contains("page." + l.id) || !l.known(w)) continue;
                if (!first && (MessageLeft > 0 || w.InTrial || w.Hunted)) continue; // there is time for it afterwards
                w.Heard.Add("page." + l.id);
                if (first) continue;
                freshPages.Add(l.id);
                Message = Fill(T("ui.book.learned"), T("ui.page." + l.id));
                MessageLeft = 4;
            }
            if (w.Pinned == null || w.Dreaming || w.SetApart || w.OnRiver) return;
            BookEntry was = following;
            if (was != null && was.Id.StartsWith("who.", StringComparison.Ordinal) && was.Where == w.Place && was.At() is Vec2 at && Vec2.Distance(at, w.PlayerPos) <= Tuning.TalkRange) { w.FollowLine(null); return; }
            if (was != null) followedTitle = was.Title;
            if (was != null && (was.Id.StartsWith("rumour.", StringComparison.Ordinal) || was.Id.StartsWith("who.", StringComparison.Ordinal))) following = null; // look it up again: a rumour is settled, and people move
            if (Followed != null || !w.Free) { missingFromMs = -1; return; }
            if (missingFromMs < 0) { missingFromMs = w.TimeMs; return; }
            if (w.TimeMs - missingFromMs < 1500) return;
            missingFromMs = -1;
            w.FollowLine(null);
            if (followedTitle != null) { Message = Fill(T("ui.book.struck"), followedTitle); MessageLeft = 5; }
            followedTitle = null;
        }
    }
}
