using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>What people make of a deed. Warm: they are glad of it. Fierce: they step aside, or come to try. Odd: they shake their heads. Shady: they count their coins.</summary>
    public enum FameTone { Warm, Fierce, Odd, Shady }

    /// <summary>Something the player did that is worth telling, and how to see that it was done.</summary>
    public sealed class Deed
    {
        public string Id;
        public Place Land;
        public int Weight;
        public FameTone Tone;
        public Func<World, bool> Done;
        public Deed(string id, Place land, int weight, FameTone tone, Func<World, bool> done) { Id = id; Land = land; Weight = weight; Tone = tone; Done = done; }
    }

    /// <summary>How fast talk travels, what it costs or saves, and what a notice on a board leads to.</summary>
    public sealed class FameDef
    {
        public const string Teller = "storyteller", Namesake = "namesake", Hunter = "road.hunter", Challenger = "road.challenger";
        public static readonly string[] Ends = { "own", "lend", "taken" };
        public VillagerDef TellerPerson, NamesakePerson;
        public int StepDays, OldYears, OldWeight, WarmPercent, ShadyPercent, QuietDays, HushCoins, NoteDays, StickLands, LiveYears, PriceWeight, CalmMs;
        public int PostDays, FinePercent, FineLeast, HunterDays, WorkDays, WorkCoins, RoadMs, MurmurMs, RoadDays, GiftCoins;
        public readonly SortedDictionary<string, string> EndItems = new SortedDictionary<string, string>(StringComparer.Ordinal);
        public IEnumerable<string> Items => EndItems.Values;

        public static FameDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person)
        {
            var d = new FameDef { TellerPerson = person(o.Object("teller")), NamesakePerson = person(o.Object("namesake")) };
            if (d.TellerPerson.Trade != Teller) throw new DataException(o.Where + ".teller: is not the " + Teller);
            if (d.NamesakePerson.Trade != Namesake) throw new DataException(o.Where + ".namesake: is not the " + Namesake);
            JsonObject t = o.Object("talk");
            d.StepDays = t.Int("stepDays", 1, 100); d.OldYears = t.Int("oldYears", 1, 1000); d.OldWeight = t.Int("oldWeight", 1, 10); d.WarmPercent = t.Int("warmPercent", 50, 100); d.ShadyPercent = t.Int("shadyPercent", 100, 300);
            d.QuietDays = t.Int("quietDays", 1, 100); d.HushCoins = t.Int("hushCoins", 0, 1000); d.NoteDays = t.Int("noteDays", 0, 100); d.StickLands = t.Int("stickLands", 1, 6); d.LiveYears = t.Int("liveYears", 1, 100); d.PriceWeight = t.Int("priceWeight", 1, 10);
            t.Done();
            t = o.Object("wanted");
            d.PostDays = t.Int("postDays", 1, 100); d.FinePercent = t.Int("finePercent", 0, 500); d.FineLeast = t.Int("fineLeast", 0, 1000); d.HunterDays = t.Int("hunterDays", 1, 100); d.WorkDays = t.Int("workDays", 1, 100); d.WorkCoins = t.Int("workCoins", 1, 1000);
            t.Done();
            t = o.Object("road");
            int Ticks(string key) { int ms = t.Int(key, World.TickMs, 6000000); return ms % World.TickMs == 0 ? ms : throw new DataException(t.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.RoadMs = Ticks("roadMs"); d.MurmurMs = Ticks("murmurMs"); d.CalmMs = Ticks("calmMs"); d.RoadDays = t.Int("roadDays", 0, 100); d.GiftCoins = t.Int("giftCoins", 0, 100);
            t.Done();
            t = o.Object("ends");
            foreach (string end in Ends) d.EndItems[end] = t.String(end);
            t.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>A notice with somebody's description on it: what the thief had on, and what has to be paid.</summary>
    public sealed class WantedCase
    {
        public string Owner;
        public int Owed, Fine;
        /// <summary>Weapon, robe and head as they were seen. An empty one was not there.</summary>
        public string[] Wore;
        public int Sum => Owed + Fine;
    }

    /// <summary>
    /// What is told about the player, land by land, and what is held against them. All of it is marks in Heard, so older saves open as they are;
    /// whatever was done before this was written is told from the day such a save is opened.
    /// </summary>
    public sealed partial class World
    {
        public const string PosterSpot = "poster", FameStory = "fame";
        public static readonly Place[] PosterLands = { Place.Plain, Place.Coast, Place.Town };
        public static readonly Place[] FameLands = { Place.Plain, Place.Coast, Place.Town, Place.Sky, Place.Mount, Place.Nether };
        public FameDef Fame => Wilds?.Fame;
        public bool IsTeller(string id) => Fame != null && id == Fame.TellerPerson.Id;
        public bool IsNamesake(string id) => Fame != null && id == Fame.NamesakePerson.Id;

        static bool Slew(World w, Place p) => w.GreatIn(p)?.Phase == GreatPhase.Slain;
        static bool Guarded(World w, Place p) => w.Heard.Contains("fame.keeper." + p);
        public static readonly Deed[] Deeds =
        {
            new Deed("tiger_slain", Place.Plain, 5, FameTone.Fierce, w => Slew(w, Place.Plain)),
            new Deed("tiger_friend", Place.Plain, 5, FameTone.Warm, w => w.IsFriendOf(Place.Plain)),
            new Deed("serpent_slain", Place.Coast, 5, FameTone.Fierce, w => Slew(w, Place.Coast)),
            new Deed("serpent_friend", Place.Coast, 5, FameTone.Warm, w => w.IsFriendOf(Place.Coast)),
            new Deed("fox_slain", Place.Town, 5, FameTone.Fierce, w => Slew(w, Place.Town)),
            new Deed("fox_friend", Place.Town, 5, FameTone.Warm, w => w.IsFriendOf(Place.Town)),
            new Deed("taotie", Place.Plain, 6, FameTone.Fierce, w => Guarded(w, Place.Plain)),
            new Deed("hydra", Place.Coast, 6, FameTone.Fierce, w => Guarded(w, Place.Coast)),
            new Deed("fenrir", Place.Mount, 7, FameTone.Fierce, w => Guarded(w, Place.Mount)),
            new Deed("cerberus", Place.Nether, 7, FameTone.Fierce, w => Guarded(w, Place.Nether)),
            new Deed("duelist_dead", Place.Plain, 3, FameTone.Fierce, w => w.DuelistKilled),
            new Deed("duelist_peace", Place.Plain, 2, FameTone.Warm, w => w.Duelist == DuelistState.Peace || w.Duelist == DuelistState.Gone),
            new Deed("arena", Place.Plain, 4, FameTone.Fierce, w => w.ArenaTitles >= 1),
            new Deed("arena_again", Place.Plain, 6, FameTone.Fierce, w => w.ArenaTitles >= 3),
            new Deed("unbeaten", Place.Plain, 4, FameTone.Fierce, w => w.Tally("fame.duels.") >= 3),
            new Deed("wrong_man", Place.Plain, 3, FameTone.Shady, w => w.Heard.Contains("plain_end.wrong")),
            new Deed("grudges", Place.Plain, 3, FameTone.Shady, w => w.Karma != null && w.ClosedAs(ThreadKind.Grudge) >= 2),
            new Deed("graces", Place.Plain, 3, FameTone.Warm, w => w.Karma != null && w.ClosedAs(ThreadKind.Grace) >= 3),
            new Deed("calf_saved", Place.Coast, 3, FameTone.Warm, w => w.Heard.Contains("calf_saved")),
            new Deed("calf_sold", Place.Coast, 3, FameTone.Shady, w => w.Heard.Contains("calf_sold")),
            new Deed("fish", Place.Coast, 3, FameTone.Odd, w => w.Angler != null && w.KindsCaught >= 18),
            new Deed("curfew", Place.Town, 5, FameTone.Warm, w => w.CurfewLifted),
            new Deed("thief", Place.Town, 4, FameTone.Shady, w => w.Tally("fame.cases.") >= 2),
            new Deed("race", Place.Sky, 2, FameTone.Odd, w => w.Heard.Contains("race_won")),
            new Deed("gate", Place.Mount, 5, FameTone.Warm, w => w.GateRaised),
            new Deed("messages", Place.Nether, 4, FameTone.Odd, w => w.RepliesHeard >= 2),
            new Deed("foundation", Place.Plain, 2, FameTone.Odd, w => w.Realm >= Realm.Foundation),
            new Deed("core", Place.Plain, 3, FameTone.Odd, w => w.Realm >= Realm.Core),
            new Deed("soul", Place.Plain, 5, FameTone.Odd, w => w.Realm >= Realm.Soul),
            new Deed("spirit", Place.Plain, 7, FameTone.Odd, w => w.Realm >= Realm.Spirit),
            new Deed("shelter", Place.Plain, 3, FameTone.Warm, w => w.HurtsRight >= 6),
            new Deed("lent", Place.Coast, 6, FameTone.Warm, w => w.NamesakeEnd == "lend")
        };
        public static Deed DeedOf(string id) => Array.Find(Deeds, d => d.Id == id);

        // ---- what was done, and how far it has been told ----

        /// <summary>The day it was first told of, or -1.</summary>
        public int DeedDay(Deed d) => MarkedDay("fame.did." + d.Id + ".");
        /// <summary>true, grand or hush once somebody was asked to tell it that way. Null: as it comes.</summary>
        public string ToldAs(Deed d) => MarkedWord("fame.as." + d.Id + ".");
        public void TellAs(Deed d, string how)
        {
            if (Array.IndexOf(new[] { "true", "grand", "hush" }, how) < 0) return;
            Heard.RemoveWhere(s => s.StartsWith("fame.as." + d.Id + ".", StringComparison.Ordinal));
            Heard.Add("fame.as." + d.Id + "." + how);
        }

        /// <summary>How many lands a story has to cross. All of them meet on the plain.</summary>
        public static int StepsBetween(Place a, Place b) => a == b ? 0 : (a == Place.Plain || b == Place.Plain ? 1 : 2) + (a == Place.Nether || b == Place.Nether ? 1 : 0);
        /// <summary>The day it is told there, or -1 when it was never done.</summary>
        public int HeardIn(Deed d, Place land) { int day = DeedDay(d); return day < 0 ? -1 : day + StepsBetween(d.Land, land) * Fame.StepDays; }

        public int WeightOf(Deed d) => d.Weight + (ToldAs(d) == "grand" ? 1 : 0);
        /// <summary>Told as it was, even a bad thing has its reasons.</summary>
        public FameTone ToneOf(Deed d) => d.Tone == FameTone.Shady && ToldAs(d) == "true" ? FameTone.Odd : d.Tone;
        /// <summary>Whether they still tell it in that land today.</summary>
        public bool IsTold(Deed d, Place land)
        {
            if (Fame == null) return false;
            int day = HeardIn(d, land);
            if (day < 0 || Day < day || ToldAs(d) == "hush") return false;
            if (Day - day > Fame.OldYears * YearDays && WeightOf(d) < Fame.OldWeight) return false; // nobody is left who cared
            return d.Tone != FameTone.Fierce || Day >= Tally("fame.quiet.");
        }
        /// <summary>What the player is known for there: the heaviest thing, and of two alike the newer one.</summary>
        public Deed NameIn(Place land)
        {
            Deed best = null;
            if (Fame != null)
                foreach (Deed d in Deeds)
                    if (IsTold(d, land) && (best == null || WeightOf(d) > WeightOf(best) || WeightOf(d) == WeightOf(best) && DeedDay(d) >= DeedDay(best))) best = d;
            return best;
        }
        /// <summary>The name that has stuck: the same in enough lands at once.</summary>
        public Deed StuckName
        {
            get
            {
                if (Fame == null) return null;
                foreach (Place at in FameLands)
                {
                    Deed d = NameIn(at);
                    int n = 0;
                    if (d != null) foreach (Place p in FameLands) if (NameIn(p) == d) n++;
                    if (d != null && n >= Fame.StickLands) return d;
                }
                return null;
            }
        }

        /// <summary>What a thing costs the player there, in percent.</summary>
        public int FamePercent(Place land)
        {
            if (Fame == null) return 100;
            if (Wanted.Count > 0 && Recognised && Array.IndexOf(PosterLands, land) >= 0) return Fame.ShadyPercent;
            Deed d = NameIn(land);
            return d == null || WeightOf(d) < Fame.PriceWeight ? 100 : ToneOf(d) == FameTone.Warm ? Fame.WarmPercent : ToneOf(d) == FameTone.Shady ? Fame.ShadyPercent : 100;
        }
        /// <summary>What this person asks of this player for a thing today.</summary>
        public int AskingPrice(string from, ItemDef d) => Wilds != null && LandOf(from) is LandDef land && FamePercent(land.Place) is int p && p != 100 ? Share(PriceOf(from, d), p) : PriceOf(from, d);

        void DaysOfFame()
        {
            if (Fame == null) return;
            PostNotices();
            if (NamesakeEnd is null && MarkedDay("fame.since_her.") is int met && met >= 0 && Day - met > Fame.LiveYears * YearDays) Heard.Add("gone." + Fame.NamesakePerson.Id);
            if (Day > Fame.LiveYears * YearDays) Heard.Add("gone." + Fame.TellerPerson.Id); // his road ends too
        }

        void NoteDeeds()
        {
            foreach (Place land in FameLands) if (KeeperIn(land)?.Phase == GreatPhase.Slain) Heard.Add("fame.keeper." + land); // another one may sit there later
            foreach (Deed d in Deeds) if (DeedDay(d) < 0 && d.Done(this)) Heard.Add("fame.did." + d.Id + "." + Day);
        }

        // ---- where the boards stand ----

        readonly Dictionary<Place, (PlainMap map, Vec2 man, Vec2 board)> posters = new Dictionary<Place, (PlainMap, Vec2, Vec2)>();
        void ResetFame() { posters.Clear(); fameMs = murmurMs = calmMs = 0; }

        /// <summary>Where the board of a land stands, and where somebody could stand beside it. Drawn after everything else and from dice of its own, so nothing in an older world moves.</summary>
        public (Vec2 man, Vec2 board) PosterIn(Place land)
        {
            PlainMap m = MapOf(StateOf(land));
            if (posters.TryGetValue(land, out var known) && ReferenceEquals(known.map, m)) return (known.man, known.board);
            LandDef def = StateOf(land).Def;
            var floor = new Vec2(def.Width, def.Height);
            var r = new StableRandom(Seed, "fame", def.Key);
            List<(Vec2 at, float far)> busy = LateGround(land);
            for (int i = 0; i < CampsInLand; i++) busy.Add((CampSpotIn(land, i), 4));
            if (Stele != null && Array.IndexOf(SteleLands, land) >= 0) { var (man, stone) = SteleSpots(land); busy.Add((man, 4)); busy.Add((stone, 4)); }
            if (Arena != null && land == Place.Plain) busy.Add((ArenaAt, 6));
            if (Angler?.In(land) != null) { var (stand, side) = PoolIn(land); busy.Add((stand, 4)); busy.Add((PoolMiddle(land), 6)); if (land == Place.Coast) busy.Add((stand + BesidePool(side), 4)); }
            List<List<Vec2>> carts = CartsIn(land);
            for (int n = 0; ; n++)
            {
                float slack = (float)Math.Pow(0.996, Math.Max(0, n - 1500)); // whatever is asked for, it ends
                bool Good(Vec2 p, float room) => p.X > 2.5f && p.Y > 2.5f && p.X < floor.X - 2.5f && p.Y < floor.Y - 2.5f && !busy.Exists(b => Vec2.Distance(b.at, p) < b.far * slack) && (m.Tide == null || m.Tide.HeightAt(p) >= 1 - (1 - slack) * 0.1f) && IsRoomAt(m, floor, p, room * slack)
                    && !carts.Exists(way => { for (int k = 1; k < way.Count; k++) if (Geometry.DistancePointSegment(p, way[k - 1], way[k]) < 3.2f * slack) return true; return false; });
                var board = new Vec2(3.5f + r.Cm(floor.X - 7), 3.5f + r.Cm(floor.Y - 7));
                if (m.FromRoad(board) > 6 / slack || m.FromRoad(board) < 1.4f * slack || !Good(board, 1.1f)) continue; // by the road, where people read
                for (int k = 0; k < 2; k++)
                {
                    Vec2 man = board + new Vec2(k == 0 ? 2.9f : -2.9f, -0.2f);
                    if (!Good(man, 0.7f) || !m.Ground.AllReached(new List<Vec2> { board + new Vec2(0, -0.7f), man }, floor, Tuning.PlayerRadius)) continue;
                    posters[land] = (m, man, board);
                    return (man, board);
                }
            }
        }
        public bool HasPoster => Fame != null && InLand && Array.IndexOf(PosterLands, Place) >= 0;
        void ReachForPoster(Action<string, Vec2> reach) { if (HasPoster) reach(PosterSpot, PosterIn(Place).board); }
        /// <summary>The one who tells stands on the plain, the one who uses the name under the board by the sea.</summary>
        Vec2 FamePersonSpot(string id) => PosterIn(IsTeller(id) ? Place.Plain : Place.Coast).man;

        // ---- notices ----

        /// <summary>What a witness could say of the thief: what was really worn, never what was only put on for show.</summary>
        string[] Wearing => new[] { Worn(GearSlot.Weapon)?.Def.Id ?? "", Worn(GearSlot.Robe)?.Def.Id ?? "", Worn(GearSlot.Head)?.Def.Id ?? "" };
        void RememberThief(string owner)
        {
            if (Fame == null) return;
            Heard.RemoveWhere(s => s.StartsWith("fame.wore." + owner + "|", StringComparison.Ordinal));
            Heard.Add("fame.wore." + owner + "|" + string.Join("|", Wearing));
        }

        void PostNotices()
        {
            Heard.RemoveWhere(s => s.StartsWith("fame.since.", StringComparison.Ordinal) && !Owed.ContainsKey(s.Substring(11, s.LastIndexOf('.') - 11)) || s.StartsWith("fame.case.", StringComparison.Ordinal) && !Owed.ContainsKey(s.Substring(10)));
            if (Goods == null) return;
            foreach (string owner in new List<string>(Owed.Keys))
            {
                if (!Accuses(owner, owner) || Heard.Contains("fame.case." + owner)) continue;
                int since = MarkedDay("fame.since." + owner + ".");
                if (since < 0) Heard.Add("fame.since." + owner + "." + Day);
                else if (Day - since >= Fame.PostDays)
                {
                    if (MarkedWord("fame.wore." + owner + "|") == null) RememberThief(owner); // robbed before anybody wrote such things down
                    Heard.Add("fame.case." + owner);
                    SetTally("fame.cases.", Tally("fame.cases.") + 1);
                    Emit(EventKind.NoticePosted, PlayerPos, 0, owner);
                }
            }
        }

        /// <summary>The same, only counted: whoever draws asks for it every frame.</summary>
        public int WantedCount { get { int n = 0; if (Fame != null) foreach (string owner in Owed.Keys) if (Heard.Contains("fame.case." + owner)) n++; return n; } }
        public int NoticesSoFar => Tally("fame.cases.");
        /// <summary>Everything that hangs on the boards today.</summary>
        public List<WantedCase> Wanted
        {
            get
            {
                var list = new List<WantedCase>();
                if (Fame != null)
                    foreach (var kv in Owed)
                        if (Heard.Contains("fame.case." + kv.Key))
                            list.Add(new WantedCase { Owner = kv.Key, Owed = kv.Value, Fine = Math.Max(Fame.FineLeast, kv.Value * Fame.FinePercent / 100), Wore = (MarkedWord("fame.wore." + kv.Key + "|") ?? "||").Split('|') });
                return list;
            }
        }
        /// <summary>How many of the three things on that notice the player has on now.</summary>
        public int Likeness(WantedCase c) { string[] now = Wearing; int n = 0; for (int i = 0; i < 3; i++) if (now[i] == c.Wore[i]) n++; return n; }
        public const int EnoughAlike = 2;
        public bool Recognised => Wanted.Exists(c => Likeness(c) >= EnoughAlike);
        public int WantedSum { get { int n = 0; foreach (WantedCase c in Wanted) n += c.Sum; return n; } }
        public int WantedWork => Math.Max(Fame.WorkDays, (WantedSum + Fame.WorkCoins - 1) / Fame.WorkCoins);

        public bool AtPoster => HasPoster && Free && Vec2.Distance(PosterIn(Place).board, PlayerPos) <= WildReach + 0.3f;
        public bool PayNotice(WantedCase c)
        {
            if (!AtPoster || !Owed.ContainsKey(c.Owner) || Coins < c.Sum) return false;
            Coins -= c.Sum;
            Settled(c.Owner);
            return true;
        }
        void Settled(string owner)
        {
            foreach (Item i in Bag) if (i.How == "stolen" && i.FromId == owner) i.How = "bought";
            MadeGood(owner);
            Heard.Remove("fame.case." + owner);
        }

        // ---- on the way ----

        int fameMs, murmurMs, murmurs, calmMs;
        Place calmIn;
        void TickFame()
        {
            if (Fame == null || OnRiver) return;
            if (KnowsPlain && TimeMs % 500 == 0) NoteDeeds(); // nobody carries anything further before there is somewhere to carry it
            calmMs = InLand && Place == calmIn && PlayerAlive && !Hunted && !Chased && IsSafePoint ? calmMs + TickMs : 0;
            calmIn = Place;
            if (!InLand || !PlayerAlive || Hunted || Chased) return;
            if (TimeMs % 250 == 0) { SeePoster(); HearName(); }
            if (!Wayfarers) return;
            if ((murmurMs += TickMs) >= Fame.MurmurMs) Murmur();
            if (Karma == null || Goods == null || Road != null || !RoadQuiet || !PlayerMoving || (fameMs += TickMs) < Fame.RoadMs) return;
            fameMs -= 1500; // no room here, a little further on
            if (Day - Tally("fame.road.") + 1 < Fame.RoadDays && Tally("fame.road.") > 0) return;
            if (FameMeeting() is RoadStory s && RoadSpot(new StableRandom(Seed, "fame", "road." + TimeMs)) is Vec2 at) MeetFame(s, at);
        }

        void SeePoster()
        {
            if (!HasPoster || Heard.Contains("seen.poster." + Place)) return;
            var (man, board) = PosterIn(Place);
            if (Vec2.Distance(board, PlayerPos) > 5) return;
            Heard.Add("seen.poster." + Place);
            if (Place == Place.Plain) Heard.Add("seen." + FameDef.Teller);
            Emit(EventKind.PlaceFound, board, 0, "poster." + Place.ToString().ToLowerInvariant());
        }

        /// <summary>The first time the player walks through a land under a new name.</summary>
        void HearName()
        {
            if (calmMs < Fame.CalmMs || !(NameIn(Place) is Deed d) || GreatHere != null && Stirs(GreatHere) || KeeperHere != null && Stirs(KeeperHere)) return;
            if (!Heard.Add("fame.called." + Place + "." + d.Id)) return;
            if (MarkedDay("fame.first." + Place + ".") < 0) Heard.Add("fame.first." + Place + "." + Day);
            Emit(EventKind.FameHeard, PlayerPos, 0, d.Id);
            if (StuckName != null && Heard.Add("fame.stuck") && CanGrow) Take("deed", 150);
        }

        void Murmur()
        {
            if (!(NameIn(Place) is Deed d)) return;
            foreach (Villager v in WildFolk)
            {
                if (!IsHere(v) || Vec2.Distance(v.Position, PlayerPos) > 5.5f || Vec2.Distance(v.Position, PlayerPos) < 1.8f || Shuns(v.Def.Id) || IsNamesake(v.Def.Id)) continue;
                murmurMs = 0;
                Emit(EventKind.FameMurmured, v.Position, murmurs++, d.Id);
                return;
            }
        }

        RoadStory FameMeeting()
        {
            if (Wanted.Count > 0 && Recognised && Day >= Tally("fame.hunter.")) return HunterStory();
            if (!(NameIn(Place) is Deed d)) return null;
            if (ToldAs(d) == null) return TaleStory(d);
            return ToneOf(d) == FameTone.Fierce ? ChallengeStory(d) : ToneOf(d) == FameTone.Warm ? GiftStory() : null;
        }
        void MeetFame(RoadStory s, Vec2 at)
        {
            fameMs = 0;
            SetTally("fame.road.", Day + 1);
            Meet(s, s.Acts[0], at);
        }
        /// <summary>The deed they came about.</summary>
        public Deed RoadDeed { get; private set; }

        static (RoadStory, RoadAct) FameAct(string id, params RoadPersonDef[] people)
        {
            var s = new RoadStory { Id = FameStory, Repeats = true, First = id };
            var a = new RoadAct { Id = id, Text = "road.fame." + id };
            a.Lands.AddRange(RoadLands);
            a.People.AddRange(people);
            s.Acts.Add(a);
            return (s, a);
        }
        static RoadOption FameSay(RoadAct a, string id, RoadEnd good, int coins = 0)
        {
            good.Text = a.Text + "." + id;
            var o = new RoadOption { Id = id, Text = a.Text + ".do_" + id, Good = good, NeedsCoins = coins };
            a.Options.Add(o);
            return o;
        }
        static void FameFight(RoadAct a, string foe, RoadEnd good, RoadEnd poor) { RoadOption f = FameSay(a, "fight", good); f.Play = RoadPlay.Duel; f.Foe = foe; good.Text += ".good"; poor.Text = a.Text + ".fight.poor"; f.Poor = poor; }

        /// <summary>Somebody who tells the player what the player did.</summary>
        RoadStory TaleStory(Deed d)
        {
            RoadDeed = d;
            string who = new[] { "road.courier", "road.girl", "road.fruitman", "road.plain" }[new StableRandom(Seed, "fame", "tale." + d.Id).Next(4)];
            var (s, a) = FameAct("tale", new RoadPersonDef { Look = who, Pose = "stand" });
            FameSay(a, "true", new RoadEnd { Practice = 40 });
            FameSay(a, "grand", new RoadEnd());
            FameSay(a, "hush", new RoadEnd());
            FameSay(a, "listen", new RoadEnd());
            return s;
        }
        RoadStory ChallengeStory(Deed d)
        {
            RoadDeed = d;
            var (s, a) = FameAct("challenge", new RoadPersonDef { Look = FameDef.Challenger, Pose = "stand" });
            FameFight(a, FameDef.Challenger, new RoadEnd { Practice = 80 }, new RoadEnd());
            FameSay(a, "refuse", new RoadEnd());
            FameSay(a, "teach", new RoadEnd { Practice = 20 });
            return s;
        }
        RoadStory GiftStory()
        {
            var (s, a) = FameAct("gift", new RoadPersonDef { Look = "road.granny", Pose = "stand" });
            FameSay(a, "take", new RoadEnd { Item = "heal.rice" });
            FameSay(a, "coins", new RoadEnd { Coins = -Fame.GiftCoins, Practice = 60 }, Fame.GiftCoins);
            FameSay(a, "leave", new RoadEnd());
            return s;
        }
        RoadStory HunterStory()
        {
            int sum = WantedSum;
            var (s, a) = FameAct("hunter", new RoadPersonDef { Look = FameDef.Hunter, Pose = "stand" });
            FameSay(a, "pay", new RoadEnd { Coins = -sum }, sum);
            FameSay(a, "go", new RoadEnd { Days = WantedWork });
            // The robe is what is seen from afar. Whoever has another one on can say that half the road looks like that.
            string robe = Wearing[1];
            if (!Wanted.Exists(c => Likeness(c) >= EnoughAlike && c.Wore[1] == robe)) FameSay(a, "deny", new RoadEnd());
            FameFight(a, FameDef.Hunter, new RoadEnd(), new RoadEnd { Days = WantedWork });
            return s;
        }

        void FameRoadEnds(RoadEnd e)
        {
            string how = e.Text.Substring("road.fame.".Length);
            switch (how)
            {
                case "tale.true": case "tale.grand": case "tale.hush": if (RoadDeed != null) TellAs(RoadDeed, how.Substring(5)); break;
                case "challenge.fight.good": SetTally("fame.duels.", Tally("fame.duels.") + 1); break;
                case "challenge.fight.poor": SetTally("fame.quiet.", Day + Fame.QuietDays); break;
                case "hunter.pay": case "hunter.go": case "hunter.fight.poor": foreach (WantedCase c in Wanted) Settled(c.Owner); break;
                case "hunter.fight.good": case "hunter.deny": SetTally("fame.hunter.", Day + Fame.HunterDays); break;
            }
            RoadDeed = null;
        }
        public void RehearseFame(string act)
        {
            Deed d = NameIn(Place) ?? Deeds[0];
            Road = null;
            RoadStory s = act == "tale" ? TaleStory(d) : act == "challenge" ? ChallengeStory(d) : act == "gift" ? GiftStory() : HunterStory();
            for (int i = 0; i < 200; i++) if (RoadSpot(new StableRandom(Seed, "fame", "rehearse." + i)) is Vec2 at) { MeetFame(s, at); return; }
        }
        /// <summary>Hangs a notice as if days had gone by.</summary>
        public void RehearseWanted(string owner, int coins)
        {
            Robbed(owner, coins, new List<string>());
            Note(owner, "told_theft", "saw", PlayerId, owner);
            Heard.Add("fame.since." + owner + "." + (Day - Fame.PostDays));
            PostNotices();
        }

        /// <summary>Something is gone. known: and the owner knows whose hands it was in.</summary>
        public void RehearseTheft(string owner, int coins, bool known) { Robbed(owner, coins, new List<string>()); if (known) Note(owner, "knew_stolen", "saw", PlayerId, owner); }

        // ---- somebody else under the same name ----

        /// <summary>A few words of thanks on a board, for something the player never did.</summary>
        public bool NoteWaits(Place land) => Fame != null && !Heard.Contains("fame.note." + land) && MarkedDay("fame.first." + land + ".") is int day && day >= 0 && Day - day >= Fame.NoteDays;
        public int NotesRead { get { int n = 0; foreach (Place p in PosterLands) if (Heard.Contains("fame.note." + p)) n++; return n; } }
        public string NamesakeEnd => MarkedWord("fame.end.");
        public bool NamesakeHere => Fame != null && NotesRead >= 2 && NamesakeEnd != "taken";
        /// <summary>True the first time.</summary>
        public bool MetNamesake() { if (MarkedDay("fame.since_her.") >= 0) return false; Heard.Add("fame.since_her." + Day); return true; }
        public void PayTeller(int coins) => Coins = Math.Max(0, Coins - coins);
        public bool FameSaid(string what) => Heard.Contains("fame.said." + what);
        /// <summary>Whoever has laid the notice beside the tale knows that both are the same words.</summary>
        public bool KnowsTheWords => Heard.Contains("fame.sheet") && FameSaid("oldtale") && FameSaid("scribe") && FameSaid("lightning");
        public bool CanEndNamesake(string how) => NamesakeEnd == null && FameSaid("why") && (how == "own" ? KnowsTheWords : how == "lend" || how == "taken");
        public bool EndNamesake(string how)
        {
            if (Goods == null || !CanEndNamesake(how)) return false;
            Heard.Add("fame.end." + how);
            Heard.Add("fame.ended." + Day);
            Gain(Fame.EndItems[how], "given", how == "own" ? Fame.TellerPerson.Id : Fame.NamesakePerson.Id);
            if (CanGrow) Take("deed", 400);
            return true;
        }
    }
}
