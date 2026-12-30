using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>When a place has something to say.</summary>
    public enum InsightHour { Any, ThirdDay, HighTide, LowTide, Day, Dusk, Night }

    public sealed class InsightPlace { public string Id, ArtId; public Place Land; public InsightHour When; public Command Command; public Element Element => World.ElementOf(Command); }

    /// <summary>Places where somebody once sat long enough to understand something, and the two people who know about it.</summary>
    public sealed class InsightDef
    {
        public const string Stall = "stall", Seat = "seat";
        public VillagerDef TeaSeller, Sitter;
        public readonly List<InsightPlace> Places = new List<InsightPlace>();
        public int WarmMs, GraspMs, RipeGraspMs, LimitMs, SlipPercent, RipeSpeedPercent, Days, TeaCoins, PrintsFrom;
        public float Reach, FindAt;

        public InsightPlace Of(string artId) => Places.Find(p => p.ArtId == artId);
        public IEnumerable<VillagerDef> People { get { yield return TeaSeller; yield return Sitter; } }

        public static InsightDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person)
        {
            var d = new InsightDef { TeaSeller = person(o.Object("teaSeller")), Sitter = person(o.Object("sitter")) };
            foreach (object raw in o.List("places"))
            {
                var p = new JsonObject(raw, o.Where + ".places[" + d.Places.Count + "]");
                T Word<T>(string key) where T : struct { string s = p.String(key); return Enum.TryParse(s, out T v) && v.ToString() == s ? v : throw new DataException(p.Where + "." + key + ": unknown value " + s); }
                var x = new InsightPlace { Id = p.String("id"), ArtId = p.String("artId"), Land = Word<Place>("land"), When = Word<InsightHour>("when") };
                int at = Array.IndexOf(ArtCatalog.Ids, x.ArtId);
                if (at < 0 || !World.IsSpell(ArtCatalog.First + at)) throw new DataException(p.Where + ".artId: no such spell " + x.ArtId);
                x.Command = ArtCatalog.First + at;
                if (d.Places.Exists(y => y.Id == x.Id || y.ArtId == x.ArtId)) throw new DataException(p.Where + ": twice the same");
                bool sea = x.When == InsightHour.HighTide || x.When == InsightHour.LowTide, clock = x.When >= InsightHour.Day;
                if (x.Land != Place.Plain && x.Land != Place.Coast && x.Land != Place.Town || sea && x.Land != Place.Coast || clock && x.Land != Place.Town) throw new DataException(p.Where + ": that moment never comes in " + x.Land);
                p.Done();
                d.Places.Add(x);
            }
            JsonObject n = o.Object("numbers");
            int Ticks(string key) { int ms = n.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(n.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.WarmMs = Ticks("warmMs"); d.GraspMs = Ticks("graspMs"); d.RipeGraspMs = Ticks("ripeGraspMs"); d.LimitMs = Ticks("limitMs");
            d.SlipPercent = n.Int("slipPercent", 0, 100); d.RipeSpeedPercent = n.Int("ripeSpeedPercent", 100, 200); d.Days = n.Int("days", 0, 100); d.TeaCoins = n.Int("teaCoins", 0, 1000); d.PrintsFrom = n.Int("printsFrom", 1, 10);
            d.Reach = n.Float("reach", 0.1f, 3); d.FindAt = n.Float("findAt", 1, 10);
            if (d.WarmMs + Math.Max(d.GraspMs, d.RipeGraspMs) >= d.LimitMs) throw new DataException(n.Where + ".limitMs: nobody could be that quick");
            n.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>Sitting still and following one thing with nothing but the eye.</summary>
    public sealed class Trance
    {
        public InsightPlace Place;
        /// <summary>0 for the first time here, else the way a ripe spell is to grow.</summary>
        public int Branch, GraspMs, Hp;
        public long BeganMs;
        public Vec2 Spark;
        public bool Held;
    }

    public sealed partial class World
    {
        public const string TeaCup = "charm.teacup", GrassRing = "ring.sittinggrass", TeaCloth = "belt.teacloth";
        static readonly string[] TeaEnds = { "turned", "farewell", "quiet" };

        public InsightDef Insight => Wilds?.Insight;
        public Trance Trance { get; private set; }

        // ---- where ----

        readonly Dictionary<Place, Dictionary<string, Vec2>> insightSpots = new Dictionary<Place, Dictionary<string, Vec2>>();
        readonly Dictionary<Place, PlainMap> insightSpotsOn = new Dictionary<Place, PlainMap>();

        public Vec2 SpotOf(InsightPlace p) => InsightSpot(p.Land, p.Id);

        /// <summary>Drawn after everything else and apart, so nothing in an older world moves.</summary>
        public Vec2 InsightSpot(Place land, string id)
        {
            PlainMap m = MapOf(StateOf(land));
            if (insightSpotsOn.TryGetValue(land, out PlainMap on) && ReferenceEquals(on, m)) return insightSpots[land][id];
            WildMap g = m.Ground;
            LandDef def = StateOf(land).Def;
            HerbMap herbs = HerbsOf(land);
            List<Vec2> eyes = VeinOf(land).Eyes;
            var floor = new Vec2(def.Width, def.Height);
            var r = new StableRandom(Seed, "insight", def.Key);
            var taken = new List<Vec2>();
            if (land == Place.Plain) { taken.Add(CampAt); taken.Add(UpdraftAt); foreach (string t in FeudDef.Trades) taken.Add(FeudCamp(t)); }
            var spots = new Dictionary<string, Vec2>();
            var wanted = new List<string>();
            if (land == Place.Plain) { wanted.Add(InsightDef.Seat); wanted.Add(InsightDef.Stall); }
            foreach (InsightPlace p in Insight.Places) if (p.Land == land) wanted.Add(p.Id);
            for (int k = 0; k < wanted.Count; k++)
            {
                string want = wanted[k];
                InsightHour when = Insight.Places.Find(p => p.Id == want)?.When ?? InsightHour.Any;
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.995, Math.Max(0, i - 200)); // whatever is asked for, it ends
                    var at = new Vec2(3 + r.Cm(floor.X - 6), 3 + r.Cm(floor.Y - 6));
                    if (want == InsightDef.Seat && at.Y < 10) continue; // room for a stall
                    if (want == InsightDef.Stall) { float d = Vec2.Distance(at, spots[InsightDef.Seat]); if (i > 2500) { spots.Clear(); k = -1; break; } if (d < 4 || d > 8 || at.Y > spots[InsightDef.Seat].Y - 1) continue; } // behind the back of whoever sits there; if there is no room for her, he sits somewhere else
                    if (m.Tide != null) { float h = m.Tide.HeightAt(at), room = (1 - slack) * 0.1f; if (when == InsightHour.LowTide ? h < 0.3f - room || h > 0.6f + room : h < 1 - room) continue; }
                    bool free = !g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.9f + 0.8f * slack) && !def.Landmarks.Exists(l => Vec2.Distance(g.Points[l.Id], at) < l.Clear + 2.5f * slack) && !m.Lairs.Exists(l => Vec2.Distance(l.at, at) < 7 * slack)
                        && !g.Nooks.Exists(p => Vec2.Distance(p, at) < 3 * slack) && !eyes.Exists(p => Vec2.Distance(p, at) < 3 + 2 * slack) && !herbs.Beds.Exists(b => Vec2.Distance(b.at, at) < 2.6f) && Vec2.Distance(herbs.Furnace, at) >= 3 + slack && !taken.Exists(p => Vec2.Distance(p, at) < 4 + 2 * slack)
                        && (want == InsightDef.Stall ? m.FromRoad(at) <= 12 / slack : m.FromRoad(at) >= 1.2f * slack);
                    foreach (Vec2 p in g.Gates.Values) free &= Vec2.Distance(p, at) >= 4;
                    foreach (var s in spots) free &= Vec2.Distance(s.Value, at) >= (want == InsightDef.Stall ? 4 : 11) * slack;
                    if (!free || !g.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                    spots[want] = at;
                    break;
                }
            }
            insightSpots[land] = spots;
            insightSpotsOn[land] = m;
            return spots[id];
        }

        public bool IsTeaPerson(string id) => IsTeaFolk(id);
        bool IsTeaFolk(string id) => Insight != null && (id == Insight.TeaSeller.Id || id == Insight.Sitter.Id);
        /// <summary>He sits where he has always sat, until somebody tells him to turn round.</summary>
        Vec2 TeaSpotOf(string id) => id == Insight.TeaSeller.Id ? InsightSpot(Place.Plain, InsightDef.Stall) : TeaEnd == "turned" ? InsightSpot(Place.Plain, InsightDef.Stall) + new Vec2(1.7f, -0.7f) : InsightSpot(Place.Plain, InsightDef.Seat);

        // ---- finding them ----

        public bool HasFound(InsightPlace p) => Heard.Contains("insight.found." + p.Id);
        public bool HasHeardOf(InsightPlace p) => !HasFound(p) && Heard.Contains("insight.told." + p.Id);
        public int InsightsFound { get { int n = 0; foreach (InsightPlace p in Insight.Places) if (HasFound(p)) n++; return n; } }
        public int InsightsWon { get { int n = 0; foreach (InsightPlace p in Insight.Places) if (KnowsArt(p.Command)) n++; return n; } }

        public bool IsTheHour(InsightPlace p)
        {
            switch (p.When)
            {
                case InsightHour.ThirdDay: return Day % 3 == 0;
                case InsightHour.HighTide: return Tide == TidePhase.High;
                case InsightHour.LowTide: return Tide == TidePhase.Low;
                case InsightHour.Day: return Hour == TownHour.Day;
                case InsightHour.Dusk: return Hour == TownHour.Dusk;
                case InsightHour.Night: return Hour == TownHour.Night;
                default: return true;
            }
        }

        void ReachForInsight(Action<string, Vec2> reach)
        {
            if (Insight == null || Arts == null) return;
            foreach (InsightPlace p in Insight.Places) if (p.Land == Place && HasFound(p)) reach("insight." + p.Id, SpotOf(p));
        }

        void TickInsight()
        {
            if (Insight == null || Arts == null || !OverVein || Hunted) return;
            foreach (InsightPlace p in Insight.Places)
            {
                if (p.Land != Place || HasFound(p)) continue;
                Vec2 at = SpotOf(p);
                if (Vec2.Distance(at, PlayerPos) > Insight.FindAt || IsSunk(at)) continue;
                Heard.Add("insight.found." + p.Id);
                Emit(EventKind.InsightFound, at, InsightsFound, p.Id);
            }
        }

        // ---- sitting there ----

        /// <summary>null when nothing is in the way: "hour", "known" or "busy".</summary>
        public string WhyNotSit(InsightPlace p, int way = 0) => !Free || !Reaches("insight." + p.Id) ? "busy" : (way == 0) == KnowsArt(p.Command) || way > 0 && (!IsRipe(p.Command) || BranchOf(p.Command) == way) ? "known" : !IsTheHour(p) ? "hour" : null;

        public void SitDown(InsightPlace p, int way = 0)
        {
            if (WhyNotSit(p, way) != null) return;
            Gazing = false;
            PlayerPos = SpotOf(p);
            Trance = new Trance { Place = p, Branch = way, BeganMs = TimeMs, Hp = PlayerHp, Spark = PlayerPos + SparkPath(p.Element, 0) };
            PlayerMoving = false;
        }

        public int GraspNeeded => Trance.Branch > 0 ? Insight.RipeGraspMs : Insight.GraspMs;
        public int TranceLeftMs => (int)Math.Max(0, Trance.BeganMs + Insight.LimitMs - TimeMs);

        /// <summary>Each element moves its own way. Seconds in, offset from whoever sits there out.</summary>
        public static Vec2 SparkPath(Element e, double t)
        {
            Vec2 Round(double a, double far) => new Vec2((float)(Math.Cos(a) * far), (float)(Math.Sin(a) * far));
            Vec2 Between(Vec2 a, Vec2 b, double k) => a + (b - a) * (float)k;
            switch (e)
            {
                case Element.Wood: return Round(0.5 + 0.95 * t, 1.6 + 0.6 * Math.Sin(0.6 * t)); // a tendril looking for something to hold
                case Element.Fire: // rests, then leaps
                {
                    Vec2 Ember(int k) => Round(k * 1.9 - (k % 3) * 0.7, k % 2 == 0 ? 1.4 : 2.1);
                    int n = (int)(t / 1.25);
                    double in1 = t / 1.25 - n, move = Math.Max(0, (in1 - 0.35) / 0.65);
                    return Between(Ember(n), Ember(n + 1), move * move * (3 - 2 * move));
                }
                case Element.Earth: // four corners, and a pause at each
                {
                    Vec2 Corner(int k) => new Vec2((k + 1) / 2 % 2 == 0 ? -1.4f : 1.4f, k / 2 % 2 == 0 ? -1.1f : 1.1f);
                    int n = (int)(t / 2);
                    return Between(Corner(n), Corner(n + 1), Math.Min(1, (t / 2 - n) / 0.8));
                }
                case Element.Metal: // straight, and never where it was going
                {
                    Vec2 Point(int k) => Round(Math.PI / 2 + k * 2 * 2 * Math.PI / 5, 1.8);
                    int n = (int)(t / 1.6);
                    return Between(Point(n), Point(n + 1), t / 1.6 - n);
                }
                default: return new Vec2((float)(2.1 * Math.Sin(0.75 * t)), (float)(1.1 * Math.Sin(1.5 * t)));
            }
        }

        public void RiseUp() { if (Trance != null) EndTrance("rose"); }
        void EndTrance(string how) { InsightPlace p = Trance.Place; Trance = null; Emit(EventKind.TranceLost, PlayerPos, 0, how); }

        /// <summary>Whoever sits there has no hands and no feet, only a glance.</summary>
        void TickTrance(ref PlayerInput input)
        {
            Trance t = Trance;
            if (t == null) return;
            if (!PlayerAlive || PlayerHp < t.Hp || Hunted || Chased || Place != t.Place.Land) { EndTrance("broken"); return; }
            if (input.Move.LengthSq > 0.04f || input.Press == Command.Dash) { EndTrance("rose"); return; }
            Vec2 eye = input.AimPoint;
            input = new PlayerInput { AimPoint = PlayerPos + PlayerFacing };
            long since = TimeMs - t.BeganMs;
            if (since == TickMs) Emit(EventKind.TranceBegan, PlayerPos, t.Branch, t.Place.Id);
            double moving = Math.Max(0, since - Insight.WarmMs) / 1000.0 * (t.Branch > 0 ? Insight.RipeSpeedPercent : 100) / 100;
            t.Spark = PlayerPos + SparkPath(t.Place.Element, moving);
            t.Held = Vec2.Distance(eye, t.Spark) <= Insight.Reach;
            if (since < Insight.WarmMs) return;
            t.GraspMs = t.Held ? t.GraspMs + TickMs : Math.Max(0, t.GraspMs - TickMs * Insight.SlipPercent / 100);
            if (t.GraspMs >= GraspNeeded)
            {
                Trance = null;
                if (t.Branch > 0) branch[t.Place.Command - ArtCatalog.First] = t.Branch; else LearnArt(t.Place.Command);
                Learn("insight", t.Branch > 0 ? Gates?.RipeGain ?? 0 : Gates?.InsightGain ?? 0);
                PassDays(Insight.Days);
                PlayerHp = MaxHp;
                QiMilli = MaxQi * 1000;
                Emit(EventKind.InsightWon, PlayerPos, t.Branch, t.Place.Id);
            }
            else if (since >= Insight.LimitMs) EndTrance("faded");
        }

        // ---- the stall ----

        public bool CanBuyTea => Free && Insight != null && Coins >= Insight.TeaCoins;
        /// <summary>Which place she talks about, or null when there is none left to talk about.</summary>
        public InsightPlace BuyTea()
        {
            if (!CanBuyTea) return null;
            Coins -= Insight.TeaCoins;
            QiMilli = MaxQi * 1000;
            InsightPlace next = Insight.Places.Find(p => !HasFound(p) && !HasHeardOf(p));
            if (next != null) Heard.Add("insight.told." + next.Id);
            return next;
        }

        public bool SeesPrints => Insight != null && InsightsFound >= Insight.PrintsFrom;
        /// <summary>At least one spell of each element.</summary>
        public bool HasAllFive { get { for (int e = 0; e < 5; e++) if (!KnowsArt(FirstSpell + 2 * e) && !KnowsArt(FirstSpell + 2 * e + 1)) return false; return true; } }
        public string TeaEnd => Array.Find(TeaEnds, e => Heard.Contains("tea_end." + e));
        public bool CanSitBehind => Free && Insight != null && HasAllFive && Heard.Contains("tea_prints") && TeaEnd == null && !Heard.Contains("sat_behind") && !IsHeir(Insight.Sitter.Id);
        public bool CanEndTea => Free && Insight != null && Heard.Contains("tea_owned") && TeaEnd == null;
        public void EndTea(string how)
        {
            if (!CanEndTea || Array.IndexOf(TeaEnds, how) < 0) return;
            Heard.Add("tea_end." + how);
            if (how == "farewell") { Heard.Add("gone." + Insight.Sitter.Id); PassDays(1); }
            if (Goods != null) Gain(PrizeOfTea(how), "given", Insight.TeaSeller.Id);
            TickWildFolk();
        }
        public static string PrizeOfTea(string how) => how == "turned" ? TeaCup : how == "farewell" ? GrassRing : TeaCloth;
    }

    /// <summary>What there is to understand, in words.</summary>
    public sealed partial class GameFlow
    {
        static bool IsInsightThing(string thing) => thing.StartsWith("insight.", StringComparison.Ordinal);
        InsightPlace InsightOf(string thing) => World.Insight.Places.Find(p => p.Id == thing.Substring(8));
        string InsightPrompt(string thing) => T("ui.prompt.insight") + T("ui.insight.name." + InsightOf(thing).Id);

        void TouchInsight(string thing)
        {
            World w = World;
            InsightPlace p = InsightOf(thing);
            string text = T("ui.insight.text." + p.Id);
            if (w.Heard.Add("insight.seen." + p.Id) || !w.KnowsArt(p.Command)) text += "\n\n" + T("ui.insight.prints_" + Math.Min(4, w.InsightsFound));
            var list = new List<TalkOption>();
            void Sit(string words, int way) => list.Add(new TalkOption { Text = words, Pick = () => { Open(GameScreen.Play); w.SitDown(p, way); } });
            string spell = T("ability." + p.ArtId);
            if (!w.KnowsArt(p.Command))
            {
                if (w.WhyNotSit(p) == null) Sit(T("ui.insight.sit"), 0);
                else if (!w.IsTheHour(p)) text += "\n\n" + T("ui.insight.when." + p.When.ToString().ToLowerInvariant());
            }
            else if (w.IsRipe(p.Command))
            {
                text += "\n\n" + Fill(T("ui.insight.ripe"), spell) + (w.BranchOf(p.Command) > 0 ? " " + Fill(T("ui.insight.grown"), T("ui.branch." + p.ArtId + "." + w.BranchOf(p.Command))) : "");
                if (!w.IsTheHour(p)) text += "\n\n" + T("ui.insight.when." + p.When.ToString().ToLowerInvariant());
                for (int way = 1; way <= 2; way++) if (w.WhyNotSit(p, way) == null) Sit(T("ui.insight.grow") + T("ui.branch." + p.ArtId + "." + way), way);
            }
            else text += "\n\n" + Fill(T("ui.insight.unripe"), spell, w.PracticeOf(p.Command), w.Elements.Ripe);
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.insight.name." + p.Id, text, list);
        }

        void SayFromInsight(GameEvent e)
        {
            World w = World;
            switch (e.Kind)
            {
                case EventKind.InsightFound: if (MessageLeft > 0.5f) break; Message = T("ui.insight.found") + " " + T("ui.insight.name." + e.Tag) + "."; MessageLeft = 6; break;
                case EventKind.TranceBegan: Say("ui.insight.began", 5); break;
                case EventKind.TranceLost: Say("ui.insight.lost_" + e.Tag, 4); break;
                case EventKind.InsightWon:
                    InsightPlace p = w.Insight.Places.Find(x => x.Id == e.Tag);
                    Bar.Meet(w);
                    string text = e.Amount > 0 ? Fill(T("ui.insight.grew"), T("ability." + p.ArtId), T("ui.branch." + p.ArtId + "." + e.Amount))
                        : T("ui.insight.won." + p.Id) + "\n\n" + T("ui.art.learned") + T("ability." + p.ArtId) + ". " + NoteOf(SkillBook.Find(p.ArtId)) + (Bar.SlotOf(p.ArtId) < 0 ? " " + T("ui.art.full") : "") + (w.InsightsWon == 2 ? "\n\n" + T("ui.insight.cycle") : "");
                    Board("ui.insight.name." + p.Id, text, new List<TalkOption>());
                    break;
                case EventKind.WheelTurned: Say("ui.spell.wheel", 4); break;
                case EventKind.SpellRipe: Say("ui.spell.ripe", 8, T("ability." + e.Tag) + ". " + T("ui.spell.ripe_where") + T("ui.insight.name." + w.Insight.Of(e.Tag).Id) + "."); break;
                case EventKind.ElementMet: if (w.Heard.Add(e.Amount > 0 ? "spell_over" : "spell_feeds")) Say(e.Amount > 0 ? "ui.spell.over" : "ui.spell.feeds", 7); break;
            }
        }

        /// <summary>How far a spell has come, or null for anything else.</summary>
        public string RipeLine(BarSkill s)
        {
            World w = World;
            if (!VanDao.Core.World.IsSpell(s.Command) || w.Elements == null) return null;
            string line = T("ui.element." + VanDao.Core.World.ElementOf(s.Command).ToString().ToLowerInvariant()) + ". ";
            return line + (w.BranchOf(s.Command) > 0 ? T("ui.branch." + s.Id + "." + w.BranchOf(s.Command)) : Fill(T("ui.spell.practice"), w.PracticeOf(s.Command), w.Elements.Ripe));
        }

        /// <summary>What the foe is made of, for behind its name.</summary>
        public string NatureMark => World.Arts != null && World.Insight != null && World.InsightsWon > 0 && World.FoeNature is Element e ? " · " + T("ui.element." + e.ToString().ToLowerInvariant()) : "";

        string TranceHint => World.Trance is Trance t ? Fill(T("ui.insight.hint"), 100 * t.GraspMs / World.GraspNeeded, (World.TranceLeftMs + 999) / 1000) : null;

        string InsightTodo
        {
            get
            {
                World w = World;
                if (w.Insight == null || !w.OverVein) return null;
                if (w.CanSitBehind) return T("ui.insight.todo_sitter");
                if (w.TeaEnd == null && (w.Heard.Contains("tea_owned") || w.Heard.Contains("sat_behind"))) return T("ui.insight.todo_tea");
                InsightPlace open = w.Insight.Places.Find(p => p.Land == w.Place && w.HasFound(p) && !w.KnowsArt(p.Command));
                if (open != null) return T("ui.insight.name." + open.Id) + ". " + T(w.IsTheHour(open) ? "ui.insight.todo_now" : "ui.insight.when." + open.When.ToString().ToLowerInvariant());
                InsightPlace grown = w.Insight.Places.Find(p => p.Land == w.Place && w.IsRipe(p.Command) && w.BranchOf(p.Command) == 0);
                return grown == null ? null : Fill(T("ui.insight.todo_ripe"), T("ability." + grown.ArtId), T("ui.insight.name." + grown.Id));
            }
        }

        internal string InsightTodoLine => InsightTodo ?? "";

        string TeaLine(string id)
        {
            World w = World;
            if (!w.IsTeaPerson(id)) return null;
            if (id == w.Insight.Sitter.Id) return T(w.TeaEnd == "turned" ? "talk.sitter.after" : "talk.sitter.waiting");
            return T(w.TeaEnd is string end ? "talk.teaseller.after_" + end : w.Heard.Contains("tea_owned") ? "talk.teaseller.owned" : "talk.teaseller.waiting" + (w.InsightsFound >= 6 ? "_3" : w.InsightsFound >= w.Insight.PrintsFrom ? "_2" : ""));
        }

        void TeaOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Insight == null || topic != null || w.OnRiver || w.IsHeir(id)) return;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }
            string trade = w.PersonOf(id)?.Def.Trade;
            if (id == w.Insight.Sitter.Id)
            {
                Once(w.TeaEnd == null, "sitter_asked", "talk.ask.sitter", "talk.sitter.silent");
                if (w.CanSitBehind) Do(T("talk.ask.sit_behind"), () => { w.Hear("sat_behind"); return T("talk.sitter.behind"); });
                Once(w.TeaEnd == "turned", "sitter_forty", "talk.ask.sitter_forty", "talk.sitter.forty");
                return;
            }
            if (id == w.Insight.TeaSeller.Id)
            {
                if (w.CanEndTea) foreach (string how in new[] { "turned", "farewell", "quiet" }) list.Add(new TalkOption { Text = T("talk.ask.tea_" + how), Pick = () => { w.EndTea(how); SetLine(T("talk.teaseller.end_" + how) + "\n\n" + Fill(T("ui.insight.gift"), NameOf(w.Goods.Find(VanDao.Core.World.PrizeOfTea(how))))); } });
                Once(w.Heard.Contains("sat_behind"), "tea_owned", "talk.ask.tea_owned", "talk.teaseller.owns");
                if (w.CanBuyTea) Do(Fill(T("talk.ask.tea"), w.Insight.TeaCoins), () =>
                {
                    InsightPlace p = w.BuyTea();
                    if (p == null) return T("talk.teaseller.tea_none");
                    return T("talk.teaseller.tea_" + (w.Insight.Places.IndexOf(p) % 5)) + " " + T("ui.insight.rumour." + p.Id) + (p.Land == w.Place ? " " + Fill(T("ui.insight.that_way"), T("ui.dir." + w.DirectionTo(w.SpotOf(p)))) : "");
                });
                Once(true, "tea_sitter", "talk.ask.tea_sitter", "talk.teaseller.sitter");
                Once(w.SeesPrints, "tea_prints", "talk.ask.tea_prints", "talk.teaseller.prints");
                return;
            }
            if (trade == "abbot") Once(w.Heard.Contains("tea_sitter"), "sitter_abbot", "talk.ask.sitter_abbot", "talk.abbot.sitter");
            if (trade == "wanderer") Once(w.Heard.Contains("tea_sitter"), "sitter_wanderer", "talk.ask.sitter_wanderer", "talk.wanderer.sitter");
        }

        /// <summary>For the map: places found or heard of that still have something to give.</summary>
        public IEnumerable<(string name, Vec2 at, bool found)> InsightMarks()
        {
            World w = World;
            if (w.Insight == null || w.Arts == null || !w.KnowsLand) yield break;
            foreach (InsightPlace p in w.Insight.Places)
                if (p.Land == w.Land.Def.Place && (w.HasFound(p) || w.HasHeardOf(p)) && (!w.KnowsArt(p.Command) || w.IsRipe(p.Command) && w.BranchOf(p.Command) == 0)) yield return (T("ui.insight.name." + p.Id), w.SpotOf(p), w.HasFound(p));
        }
    }
}
