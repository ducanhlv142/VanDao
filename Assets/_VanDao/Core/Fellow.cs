using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Somebody else who is on the way up. They do not wait for the player.</summary>
    public sealed class FellowDef
    {
        public VillagerDef Person;
        /// <summary>How far they have come, how many hundredths a hundred days bring, and where it ends for them. See AdeptDef.</summary>
        public int Stage, Pace, Top;
        public Element Element;
        /// <summary>How many wide lands the player has to have set foot in before they turn up.</summary>
        public int Lands;
        /// <summary>Above 0: somebody who only sets out after so many years, and only when fewer are left in their realm than there were at first. That way the lower realms never stand empty.</summary>
        public int Year;
        /// <summary>Whether they know how things are cooked together.</summary>
        public bool Cooks;
        public readonly List<Place> Roams = new List<Place>();
        /// <summary>How they fight with bare hands and steel, under whatever they have learned.</summary>
        public FoeDef Foe;
    }

    public sealed class FellowsDef
    {
        public readonly List<FellowDef> All = new List<FellowDef>();
        public int StayDays, ArriveDays, PrepDays, HurtDays, TalkDays, LeastDays, WardPercent, TrustToTell;
        /// <summary>By the realm they leave: how often it goes well, and how often the one it did not go well for is dead.</summary>
        public readonly int[] Chance = new int[4], Death = new int[4];
        /// <summary>By the realm they stand in: how many years after they turned up they are not seen any more.</summary>
        public readonly int[] LastYears = new int[5];

        public static FellowsDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person, Func<JsonObject, FoeDef> foe)
        {
            var d = new FellowsDef();
            T Word<T>(string s, string where) where T : struct => Enum.TryParse(s, out T v) && v.ToString() == s ? v : throw new DataException(where + ": unknown value " + s);
            foreach (object raw in o.List("list"))
            {
                var p = new JsonObject(raw, o.Where + ".list[" + d.All.Count + "]");
                var f = new FellowDef { Person = person(p.Object("person")), Stage = p.Int("stage", 0, 499), Pace = p.Int("pace", 1, 1000), Element = Word<Element>(p.String("element"), p.Where + ".element"), Lands = p.Int("lands", 1, 6), Year = p.Has("year") ? p.Int("year", 1, 1000) : 0, Cooks = p.Has("cooks") && p.Bool("cooks"), Foe = foe(p.Object("foe")) };
                f.Top = p.Int("top", f.Stage, 499);
                foreach (object s in p.List("roams")) f.Roams.Add(Word<Place>(s as string ?? "", p.Where + ".roams"));
                if (f.Roams.Count == 0 || f.Roams.Exists(x => x == Place.Nether || !World.IsWide(x))) throw new DataException(p.Where + ".roams: nobody walks there");
                if (f.Foe.Id != "rival." + f.Person.Trade) throw new DataException(p.Where + ".foe.id: is not this person");
                if (d.All.Exists(x => x.Person.Trade == f.Person.Trade)) throw new DataException(p.Where + ".person.trade: twice " + f.Person.Trade);
                p.Done();
                d.All.Add(f);
            }
            void Row(string key, int[] into) { List<object> all = o.List(key); if (all.Count != into.Length) throw new DataException(o.Where + "." + key + ": wrong length"); for (int i = 0; i < all.Count; i++) into[i] = all[i] is double v && v == Math.Floor(v) && v >= 0 && v <= 1000 ? (int)v : throw new DataException(o.Where + "." + key + ": must hold whole numbers"); }
            Row("chance", d.Chance); Row("death", d.Death); Row("lastYears", d.LastYears);
            int N(string key, int min) => o.Int(key, min, 10000);
            d.StayDays = N("stayDays", 1); d.ArriveDays = N("arriveDays", 1); d.PrepDays = N("prepDays", 1); d.HurtDays = N("hurtDays", 1); d.TalkDays = N("talkDays", 1); d.LeastDays = N("leastDays", 1); d.WardPercent = N("wardPercent", 0); d.TrustToTell = N("trustToTell", 0);
            o.Done();
            return d;
        }
    }

    /// <summary>One of them in this world.</summary>
    public sealed class Fellow
    {
        public readonly FellowDef Def;
        public Fellow(FellowDef def) { Def = def; }
        /// <summary>The day they turned up; the stage they had on the day From; the day they try the next gate, or -1.</summary>
        public int Since, Base, From, TryDay = -1, HurtUntil, Trust, TalkDay = -1, Reached;
        /// <summary>Warded: carries a pill the player gave them for the next storm. Helped: the player once stood by them, and they do not forget it.</summary>
        public bool Met, Warded, Helped;
        /// <summary>What became of the last try: through, hurt, dead; or old for whoever stopped coming. Null before the first.</summary>
        public string Last;
        public int LastDay = -1;
        /// <summary>Where the stones lie.</summary>
        public Place Fell;
        public int FellAt;
        public bool Gone => Last == "dead" || Last == "old";
    }

    /// <summary>
    /// Others on the same way. The further the player gets around, the more of them there are to meet, and the higher ones only show up where few people get to.
    /// They grow, try their gates on a day of their own, and it does not always go well.
    /// </summary>
    public sealed partial class World
    {
        public FellowsDef FellowBook => Wilds?.Fellows;
        /// <summary>Whoever has turned up, gone or not, in the order they came.</summary>
        public readonly List<Fellow> Fellows = new List<Fellow>();
        public bool IsFellow(string id) => FellowBook != null && FellowBook.All.Exists(f => f.Person.Id == id);
        /// <summary>Null for everybody else, and for one who has not turned up yet.</summary>
        public Fellow FellowOf(string id) => Fellows.Find(f => f.Def.Person.Id == id);

        static readonly Place[] WideLands = { Place.Plain, Place.Coast, Place.Town, Place.Sky, Place.Mount, Place.Nether };
        public static bool IsWide(Place p) => Array.IndexOf(WideLands, p) >= 0;
        bool HasWalked(Place p) => (p == Place.Coast ? coastState : p == Place.Town ? townState : p == Place.Sky ? skyState : p == Place.Mount ? mountState : p == Place.Nether ? netherState : plainState)?.Known > 0;
        public int LandsWalked { get { int n = 0; foreach (Place p in WideLands) if (HasWalked(p)) n++; return n; } }

        int fellowsTurn;
        void ResetFellows() { Fellows.Clear(); fellowPinned = null; campSpots.Clear(); fellowsTurn++; }

        // ---- how far they are ----

        int FellowStage(Fellow f, int day) => Math.Max(f.Base, Math.Min(Math.Min(f.Base / 100 * 100 + 99, f.Def.Top), f.Base + Math.Max(0, day - f.From) * PaceOf(f) / 100)); // nobody falls back, whatever the book said of them once
        /// <summary>Every realm takes four times as long as the one before, so that there are fewer the higher one looks.</summary>
        static int PaceOf(Fellow f) => Math.Max(1, f.Def.Pace >> 2 * f.Reached);
        public bool IsHurt(Fellow f) => !f.Gone && Day < f.HurtUntil;
        /// <summary>The day is close, and there is nothing else on their mind.</summary>
        public bool IsPreparing(Fellow f) => !f.Gone && f.TryDay >= 0 && f.TryDay - Day <= FellowBook.PrepDays;

        void SetTryDay(Fellow f, int day)
        {
            int realm = f.Base / 100;
            f.TryDay = -1;
            if (realm > 3 || (realm + 1) * 100 > f.Def.Top) return; // some have come as far as they will
            int full = Math.Max(f.From, day) + ((realm * 100 + 99 - f.Base) * 100 + PaceOf(f) - 1) / PaceOf(f);
            f.TryDay = Math.Max(full, day + FellowBook.LeastDays) + Fate("fellow.day." + f.Def.Person.Trade + "." + day, 20);
        }

        void DaysOfFellows(int from, int to)
        {
            if (FellowBook == null || Way == null) return;
            int lands = LandsWalked;
            for (int day = from + 1; day <= to; day++)
            {
                if (Fellows.Count < FellowBook.All.Count && (Fellows.Count == 0 || day - Fellows[Fellows.Count - 1].Since >= FellowBook.ArriveDays))
                    if (FellowBook.All.Find(x => x.Lands <= lands && FellowOf(x.Person.Id) == null && x.Roams.Exists(HasWalked) && (x.Year == 0 || day >= x.Year * YearDays && IsThin(x.Stage / 100, lands, day))) is FellowDef next)
                    {
                        var f = new Fellow(next) { Since = day, Base = next.Stage, From = day };
                        SetTryDay(f, day);
                        Fellows.Add(f);
                        fellowsTurn++;
                    }
                foreach (Fellow f in Fellows)
                {
                    if (f.Gone) continue;
                    if (f.TryDay >= 0 && f.TryDay <= day) FaceStorm(f, day);
                    else if (day - f.Since > FellowBook.LastYears[Math.Min(4, f.Base / 100)] * YearDays) Close(f, "old", day);
                }
            }
        }

        /// <summary>Fewer in one realm now than the lands the player has seen had to begin with.</summary>
        bool IsThin(int realm, int lands, int day) =>
            Fellows.FindAll(f => !f.Gone && FellowStage(f, day) / 100 == realm).Count < FellowBook.All.FindAll(x => x.Year == 0 && x.Lands <= lands && x.Stage / 100 == realm).Count;

        /// <summary>Their storm, somewhere the player is not looking. What was given to them beforehand is worth more than luck.</summary>
        void FaceStorm(Fellow f, int day)
        {
            FellowsDef d = FellowBook;
            string trade = f.Def.Person.Trade;
            int realm = f.Base / 100;
            bool warded = f.Warded;
            f.Warded = false;
            if (Fate("fellow.storm." + trade + "." + day, 100) < d.Chance[realm] + (warded ? d.WardPercent : 0))
            {
                f.Base = (realm + 1) * 100; f.From = day; f.Reached++;
                Close(f, "through", day);
                SetTryDay(f, day);
            }
            else if (!warded && Fate("fellow.fall." + trade + "." + day, 100) < d.Death[realm])
            {
                if (FellowsAt(day).TryGetValue(f.Def.Person.Id, out var spot)) { f.Fell = spot.land; f.FellAt = spot.at; } else { f.Fell = f.Def.Roams.Find(HasWalked); f.FellAt = 0; }
                Close(f, "dead", day);
            }
            else
            {
                f.HurtUntil = day + d.HurtDays;
                f.Base = realm * 100 + Math.Min(40, f.Base % 100); f.From = f.HurtUntil;
                Close(f, "hurt", day);
                SetTryDay(f, f.HurtUntil);
            }
        }

        void Close(Fellow f, string how, int day)
        {
            f.Last = how;
            f.LastDay = day;
            if (f.Gone) { f.TryDay = -1; Heard.Add("gone." + f.Def.Person.Id); }
            fellowsTurn++;
            if (f.Met) Emit(EventKind.FellowNews, PlayerPos, 0, f.Def.Person.Id);
        }

        // ---- where they are ----

        public const int CampsInLand = 5;
        readonly Dictionary<Place, (PlainMap map, List<Vec2> at)> campSpots = new Dictionary<Place, (PlainMap, List<Vec2>)>();

        /// <summary>Places to sit down for a few days, away from everything else that has a place. Drawn last and apart, so nothing in an older world moves.</summary>
        public Vec2 CampSpotIn(Place land, int i)
        {
            PlainMap m = MapOf(StateOf(land));
            if (campSpots.TryGetValue(land, out var known) && ReferenceEquals(known.map, m)) return known.at[i];
            LandDef def = StateOf(land).Def;
            var floor = new Vec2(def.Width, def.Height);
            var r = new StableRandom(Seed, "fellows", def.Key);
            List<(Vec2 at, float far)> busy = TakenGround(land);
            foreach (string lie in LieNames(land)) busy.Add((LieSpot(land, lie), 5));
            List<List<Vec2>> carts = CartsIn(land);
            var spots = new List<Vec2>();
            for (int n = 0; spots.Count < CampsInLand; n++)
            {
                float slack = (float)Math.Pow(0.994, Math.Max(0, n - 300));
                var at = new Vec2(3.5f + r.Cm(floor.X - 7), 3.5f + r.Cm(floor.Y - 7));
                if (busy.Exists(b => Vec2.Distance(b.at, at) < b.far * slack) || spots.Exists(s => Vec2.Distance(s, at) < 12 * slack)) continue;
                if (m.Tide != null && m.Tide.HeightAt(at) < 1 - (1 - slack) * 0.1f || !IsRoomAt(m, floor, at, 0.8f * slack)) continue;
                // Close enough to a road to be met, not on it.
                if (land != Place.Sky && (m.FromRoad(at) < 1.6f * slack || m.FromRoad(at) > 7 / slack)) continue;
                if (carts.Exists(way => { for (int k = 1; k < way.Count; k++) if (Geometry.DistancePointSegment(at, way[k - 1], way[k]) < 3.2f * slack) return true; return false; })) continue;
                if (!m.Ground.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                spots.Add(at);
            }
            campSpots[land] = (m, spots);
            return spots[i];
        }

        (int turn, int stay, int walked) campKey = (-1, -1, -1);
        Dictionary<string, (Place land, int at)> campNow;
        /// <summary>Who sits where on a day. They move on every few days, and no two sit down in the same place.</summary>
        Dictionary<string, (Place land, int at)> FellowsAt(int day)
        {
            int walked = 0;
            foreach (Place p in WideLands) if (HasWalked(p)) walked |= 1 << (int)p;
            var key = (fellowsTurn, day / FellowBook.StayDays, walked);
            if (campNow != null && key == campKey) return campNow;
            var all = new Dictionary<string, (Place land, int at)>();
            var taken = new HashSet<(Place, int)>();
            foreach (Fellow f in Fellows) if (f.Last == "dead") taken.Add((f.Fell, f.FellAt));
            if (fellowPinned != null && InLand) for (int i = 0; i < CampsInLand; i++) if (taken.Add((Place, i))) { all[fellowPinned] = (Place, i); break; }
            foreach (Fellow f in Fellows)
            {
                if (all.ContainsKey(f.Def.Person.Id)) continue;
                List<Place> open = f.Def.Roams.FindAll(HasWalked);
                if (f.Gone || open.Count == 0) continue;
                int first = Fate("fellow.camp." + f.Def.Person.Trade + "." + key.Item2, open.Count * CampsInLand);
                for (int n = 0; n < open.Count * CampsInLand; n++)
                {
                    int k = (first + n) % (open.Count * CampsInLand);
                    if (!taken.Add((open[k / CampsInLand], k % CampsInLand))) continue;
                    all[f.Def.Person.Id] = (open[k / CampsInLand], k % CampsInLand);
                    break;
                }
            }
            campKey = key;
            return campNow = all;
        }

        /// <summary>The land somebody is in today, or null while nobody knows.</summary>
        public Place? FellowLand(string id) => FellowsAt(Day).TryGetValue(id, out var s) ? s.land : (Place?)null;
        bool FellowHere(string id) => InLand && RivalId != id && FellowLand(id) == Place;
        Vec2 FellowSpot(string id) => FellowsAt(Day).TryGetValue(id, out var s) ? CampSpotIn(s.land, s.at) : new Vec2(0, 0);

        // ---- between them and the player ----

        public void MeetFellow(string id) { if (FellowOf(id) is Fellow f) f.Met = true; }

        /// <summary>To the first knockdown. They do not hold back quite as far as others do.</summary>
        public bool CanSparWith(string id) => Free && InLand && !CurfewOn && FellowOf(id) is Fellow f && !IsHurt(f) && !IsPreparing(f) && IsHere(PersonOf(id));
        public void SparWith(string id)
        {
            if (!CanSparWith(id)) return;
            Fellow f = FellowOf(id);
            BeginBout(id, f.Def.Foe);
            FightAs(AdeptOf(id), (Realm)Math.Min(Math.Min(FellowStage(f, Day) / 100, (int)Realm + 1), (int)Realm.Soul));
            CallBout(id);
        }

        /// <summary>What two people who cultivate talk about: which of the five feeds which, and which holds which down.</summary>
        public sealed class DebateAsk { public int Kind; public Element About; public readonly List<Element> Answers = new List<Element>(); internal Element Right; }
        public bool CanDebate(string id) => FellowOf(id) is Fellow f && !IsHurt(f) && (f.TalkDay < 0 || Day - f.TalkDay >= FellowBook.TalkDays);
        /// <summary>The same question until it is answered.</summary>
        public DebateAsk Debate(string id)
        {
            if (!CanDebate(id)) return null;
            Fellow f = FellowOf(id);
            var r = new StableRandom(Seed, "debate", f.Def.Person.Trade + "." + f.TalkDay);
            var q = new DebateAsk { Kind = r.Next(3), About = (Element)r.Next(5) };
            // In the order wood, fire, earth, metal, water each feeds the next and holds down the one after that.
            q.Right = (Element)(((int)q.About + (q.Kind == 0 ? 1 : q.Kind == 1 ? 2 : 3)) % 5);
            q.Answers.Add(q.Right);
            while (q.Answers.Count < 3) { var e = (Element)r.Next(5); if (e != q.About && !q.Answers.Contains(e)) q.Answers.Insert(r.Next(q.Answers.Count + 1), e); }
            return q;
        }
        public bool AnswerDebate(string id, Element answer)
        {
            DebateAsk q = Debate(id);
            if (q == null) return false;
            Fellow f = FellowOf(id);
            bool right = answer == q.Right;
            f.TalkDay = Day;
            if (right) f.Trust++;
            Learn("talk", right ? Gates.TalkGain : Gates.TalkGain / 3);
            return right;
        }

        const string WardPill = "pill.barrier", HealPill = "pill.mend";
        public bool CanWard(string id) => FellowOf(id) is Fellow f && IsPreparing(f) && !f.Warded && Bag.Exists(i => i.Def.Id == WardPill);
        public void Ward(string id)
        {
            if (!CanWard(id)) return;
            Fellow f = FellowOf(id);
            Lose(Bag.Find(i => i.Def.Id == WardPill));
            f.Warded = f.Helped = true;
            f.Trust += 3;
            Learn("deed", Gates.HelpGain);
        }
        public bool CanNurse(string id) => FellowOf(id) is Fellow f && IsHurt(f) && Bag.Exists(i => i.Def.Id == HealPill);
        public void Nurse(string id)
        {
            if (!CanNurse(id)) return;
            Fellow f = FellowOf(id);
            Lose(Bag.Find(i => i.Def.Id == HealPill));
            f.HurtUntil = f.From = Day;
            SetTryDay(f, Day);
            f.Helped = true;
            f.Trust += 2;
            Learn("deed", Gates.HelpGain);
        }

        /// <summary>Whoever was helped once stands guard, as long as they are up to it.</summary>
        string FellowGuard => Fellows.Find(f => f.Helped && !f.Gone && !IsHurt(f) && FellowStage(f, Day) / 100 >= (int)Realm)?.Def.Person.Id;

        /// <summary>They have been where the player wants to go. "no" until there is trust.</summary>
        public bool CanAskFellow(string id) => FellowOf(id) is Fellow f && Gate != null && Gate.Lines > 0 && FellowStage(f, Day) / 100 > (int)Realm && !HasLine(Realm, "fellow");
        public string AskFellow(string id)
        {
            if (!CanAskFellow(id)) return null;
            if (FellowOf(id).Trust < FellowBook.TrustToTell) return "no";
            HearLine(Realm, "fellow");
            return "line";
        }

        /// <summary>A recipe they would tell now, or null.</summary>
        public string RecipeFrom(string id) => FellowOf(id) is Fellow f && f.Def.Cooks && f.Trust >= 2 && Alchemy != null ? Realm >= Realm.Foundation && !KnowsRecipe("pill.core") ? "pill.core" : Realm >= Realm.Core && !KnowsRecipe("pill.infant") ? "pill.infant" : null : null;
        public void LearnFrom(string id) { if (RecipeFrom(id) is string pill) Heard.Add("recipe." + pill); }

        /// <summary>The last thing that happened to one of the others, or null.</summary>
        public Fellow LatestNews(string from) { Fellow best = null; foreach (Fellow f in Fellows) if (f.Def.Person.Id != from && f.Last != null && (best == null || f.LastDay > best.LastDay)) best = f; return best; }

        // ---- the ones it did not go well for ----

        void ReachForCairns(Action<string, Vec2> reach) { foreach (Fellow f in Fellows) if (f.Last == "dead" && f.Fell == Place) reach("cairn." + f.Def.Person.Trade, CampSpotIn(f.Fell, f.FellAt)); }
        /// <summary>The gate they died at has the realm they stood in. Reading what they left counts as having heard it from them.</summary>
        public Realm CairnGate(Fellow f) => (Realm)(f.Base / 100);
        public bool ReadCairn(Fellow f)
        {
            if (f.Last != "dead" || !Heard.Add("cairn." + f.Def.Person.Trade)) return false;
            Realm gate = CairnGate(f);
            if (gate == Realm.Foundation || gate == Realm.Core) HearLine(gate, "letter");
            Learn("deed", Gates.HelpGain);
            return true;
        }

        /// <summary>For the start-up check: this one has only just turned up, in the land the player is in, whatever the day says. Null lets go again.</summary>
        public void RehearseFellow(string trade)
        {
            FellowDef d = FellowBook?.All.Find(x => x.Person.Trade == trade);
            if (d != null) { Fellows.RemoveAll(x => x.Def == d); Heard.Remove("gone." + d.Person.Id); }
            if (d != null) { var f = new Fellow(d) { Since = Day, Base = d.Stage, From = Day }; SetTryDay(f, Day); Fellows.Add(f); }
            fellowPinned = d?.Person.Id;
            fellowsTurn++;
            TickWildFolk();
        }
        string fellowPinned;
    }

    // The others in words.
    public sealed partial class GameFlow
    {
        const string DebateTopic = "debate";
        static bool IsCairn(string thing) => thing.StartsWith("cairn.", StringComparison.Ordinal);

        string FellowLine(string id)
        {
            World w = World;
            Fellow f = w.FellowOf(id);
            if (f == null) return null;
            bool first = !f.Met;
            w.MeetFellow(id);
            string key = "talk." + f.Def.Person.Trade + ".";
            if (w.IsHurt(f)) return T(key + "hurt");
            if (w.IsPreparing(f)) return T(f.Warded ? "talk.fellow.warded" : key + "prep");
            return T(key + (first || f.Last != "through" ? "waiting" : "through"));
        }

        void FellowOptions(string id, List<TalkOption> list)
        {
            World w = World;
            Fellow f = w.FellowOf(id);
            if (f == null || w.OnRiver || topic != null) return;
            void Do(string text, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act(), next) }); }
            string key = "talk." + f.Def.Person.Trade + ".";
            if (w.CanWard(id)) Do(T("talk.ask.fellow_ward"), () => { w.Ward(id); return T("talk.fellow.ward"); });
            if (w.CanNurse(id)) Do(T("talk.ask.fellow_nurse"), () => { w.Nurse(id); return T("talk.fellow.nurse"); });
            if (w.CanAskFellow(id))
            {
                int gate = (int)w.Realm;
                Do(Fill(T("talk.ask.gate"), RealmName(w.Realm + 1)), () => w.AskFellow(id) == "line" ? T("line." + gate + ".fellow") + "\n\n" + Fill(T("ui.gate.heard"), RealmName(w.Realm + 1), w.LinesHeard(w.Realm).Count, w.LinesNeeded) : T("talk.fellow.gate_no"));
            }
            if (w.RecipeFrom(id) is string pill) Do(T("talk.ask.fellow_recipe"), () => { w.LearnFrom(id); return T("talk.fellow.recipe_" + pill.Substring(5)); });
            if (w.CanDebate(id)) Do(T("talk.ask.debate"), () => { World.DebateAsk q = w.Debate(id); return T("talk.fellow.debate") + "\n\n" + Fill(T("ui.debate." + q.Kind), ElementWord(q.About)); }, DebateTopic);
            if (w.CanSparWith(id) && list.Count < MaxOptions) list.Add(new TalkOption { Text = T("talk.ask.bout"), Pick = () => { Open(GameScreen.Play); w.SparWith(id); } });
            if (w.LatestNews(id) is Fellow other) Do(T("talk.ask.fellow_news"), () => Fill(T("talk.fellow.news_" + other.Last), Capital(LabelOf(other.Def.Person.Id)), RealmName((Realm)(other.Base / 100))));
        }

        void DebateOptions(string id, List<TalkOption> list)
        {
            World w = World;
            World.DebateAsk q = w.Debate(id);
            if (q == null) return;
            foreach (Element e in q.Answers)
            {
                Element said = e;
                list.Add(new TalkOption { Text = ElementWord(e), Pick = () =>
                {
                    bool right = w.AnswerDebate(id, said);
                    SetLine(T(right ? "talk.fellow.debate_right" : "talk.fellow.debate_wrong") + "\n\n" + Fill(T("ui.debate.is_" + q.Kind), ElementWord(q.About), ElementWord(q.Right)));
                } });
            }
        }
        string ElementWord(Element e) => T("ui.element." + e.ToString().ToLowerInvariant());

        void TouchCairn(string thing)
        {
            World w = World;
            Fellow f = w.Fellows.Find(x => x.Def.Person.Trade == thing.Substring(6));
            if (f == null) return;
            bool first = w.ReadCairn(f);
            Realm gate = w.CairnGate(f);
            string text = Fill(T("ui.cairn.text"), LabelOf(f.Def.Person.Id), RealmName(gate + 1)) + "\n\n" + T(gate == Realm.Foundation || gate == Realm.Core ? "line." + (int)gate + ".letter" : "ui.cairn.short");
            Board("ui.mark.cairn", text + (first ? "\n\n" + T("ui.cairn.stone") : ""), new List<TalkOption> { new TalkOption { Text = T("ui.land.leave"), Pick = () => Open(GameScreen.Play) } });
        }

        void SayFromFellows(GameEvent e)
        {
            if (e.Kind != EventKind.FellowNews || World.FellowOf(e.Tag) is not Fellow f || f.Last == null) return;
            Message = Fill(T("ui.fellow.news_" + f.Last), Capital(LabelOf(e.Tag)));
            MessageLeft = 6;
        }
    }
}
