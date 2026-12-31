using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace VanDao.Core
{
    /// <summary>Everything one save slot holds. Appearance sits beside the world, never inside it.</summary>
    public sealed class GameSession
    {
        public World World;
        public AppearanceRecipe Appearance = new AppearanceRecipe();
        public SkillBar Bar = new SkillBar();
        /// <summary>Who is called what, and who knows it. Null in saves from before the landing had people.</summary>
        public NameBook Names;
    }

    public sealed class NewerSaveException : Exception
    {
        public NewerSaveException(string message) : base(message) { }
    }

    public static class SaveCodec
    {
        public const int Schema = 40; // 2 added duelist.warned, 3 added villagers and names, 4 added search, 5 added paths, 6 added origin, 7 added cultivation, 8 added the skill bar, 9 added the body, 10 added things, 11 added arts, 12 added the wilds, 13 added the old pier, 14 added seclusion and the history of the world, 15 added the plain, 16 added the coast, 17 added the town, 18 added the veins, 19 added which gear is hidden, 20 added alchemy, 21 added the cart, 22 added the three great beasts, 23 added the islands, 24 added the two houses at the eyes, 25 added the soul, 26 added how far each spell has come, 27 added companions, 28 added the mountain with the old gate, 29 added the far bank, 30 belongs to the settings, 31 added what a companion thinks and gathers, 32 added what lies on the ground, 33 added those that keep something, 34 added the dreams, 35 added what is tied on the road, 36 was never written, 37 added how tu vi grew, what each realm was built round and the scar of a storm, 38 added what the ground lends, 39 added the others on the way, 40 added the market under the cellar
        public const string Content = "p0";
        const long MaxTime = 1L << 50;

        static Dictionary<string, object> Point(Vec2 v) => new Dictionary<string, object> { ["x"] = v.X, ["y"] = v.Y };

        public static string Write(GameSession s)
        {
            World w = s.World;
            if (!w.IsSafePoint) throw new InvalidOperationException("Not at a safe point");
            var wounds = new List<object>();
            foreach (Wound x in w.Wounds)
                wounds.Add(new Dictionary<string, object> { ["id"] = x.Id, ["cause"] = x.Cause, ["timeMs"] = x.TimeMs, ["damage"] = x.Damage });
            var folk = new List<object>();
            foreach (Villager v in w.Villagers)
                folk.Add(new Dictionary<string, object> { ["id"] = v.Def.Id, ["position"] = Point(v.Position), ["memories"] = Memories(v.Memories) });
            return Json.Write(new Dictionary<string, object>
            {
                ["schema"] = Schema,
                ["content"] = Content,
                ["timeMs"] = w.TimeMs,
                ["player"] = new Dictionary<string, object>
                {
                    ["id"] = World.PlayerId, ["position"] = Point(w.PlayerPos), ["facing"] = Point(w.PlayerFacing), ["hp"] = w.PlayerHp,
                    ["qiMilli"] = w.QiMilli, ["qiRegenFromMs"] = w.QiRegenFromMs, ["dashReadyMs"] = w.DashReadyMs, ["skillReadyMs"] = w.SkillReadyMs,
                    ["wounds"] = wounds
                },
                ["duelist"] = new Dictionary<string, object>
                {
                    ["id"] = World.DuelistId, ["position"] = Point(w.DuelistPos), ["facing"] = Point(w.DuelistFacing), ["hp"] = w.DuelistHp, ["dead"] = w.DuelistKilled,
                    ["peace"] = w.Duelist == DuelistState.Peace || w.Duelist == DuelistState.Gone, ["betrayed"] = w.DuelistBetrayed, ["warned"] = w.DuelistWarned
                },
                ["lampLit"] = w.LampLit,
                ["ferryman"] = new Dictionary<string, object> { ["id"] = World.FerrymanId, ["memories"] = Memories(w.FerrymanMemories) },
                ["villagers"] = folk,
                ["names"] = s.Names?.Write(),
                ["search"] = SearchOf(w),
                ["paths"] = PathsOf(w),
                ["origin"] = w.Origin?.Id,
                ["cultivation"] = CultivationOf(w),
                ["items"] = ItemsOf(w),
                ["arts"] = ArtsOf(w),
                ["wilds"] = WildsOf(w),
                ["seclusion"] = SeclusionOf(w),
                ["bar"] = s.Bar.Write(),
                ["lastFight"] = w.LastFight == null ? null : new Dictionary<string, object>
                {
                    ["outcome"] = w.LastFight.Outcome, ["timeMs"] = w.LastFight.TimeMs, ["hitsTaken"] = w.LastFight.HitsTaken
                },
                ["appearance"] = new Dictionary<string, object>
                {
                    ["sexId"] = s.Appearance.SexId, ["faceId"] = s.Appearance.FaceId, ["skinId"] = s.Appearance.SkinId, ["buildId"] = s.Appearance.BuildId,
                    ["outerId"] = s.Appearance.OuterId, ["hairId"] = s.Appearance.HairId, ["returningWindSkinId"] = s.Appearance.ReturningWindSkinId,
                    ["coversRobe"] = s.Appearance.CoversRobe, ["hidesHead"] = s.Appearance.HidesHead
                }
            });
        }

        static Dictionary<string, object> SearchOf(World w) => w.Search == null ? null : new Dictionary<string, object>
        {
            ["place"] = w.Place.ToString(), ["strip"] = w.HasStrip, ["clues"] = new List<object>(w.Clues),
            ["duelist"] = new Dictionary<string, object> { ["memories"] = Memories(w.DuelistMemories) },
            ["sister"] = new Dictionary<string, object>
            {
                ["state"] = w.Sister.ToString(), ["spot"] = w.SisterSpot, ["flights"] = w.SisterFlights, ["position"] = Point(w.SisterBody.Position), ["memories"] = Memories(w.SisterBody.Memories)
            }
        };

        static List<object> ArtsOf(World w)
        {
            if (w.Arts == null) return null;
            var list = new List<object>();
            foreach (ArtDef a in w.Arts.Arts) if (w.KnowsArt(a.Command)) list.Add(new Dictionary<string, object> { ["id"] = a.Id, ["readyMs"] = w.ArtReadyAt(a.Command) });
            return list;
        }

        static void ReadArts(List<object> all, World w)
        {
            int n = 0;
            foreach (object item in all)
            {
                var o = new JsonObject(item, "save.arts[" + n++ + "]");
                string id = o.String("id");
                ArtDef a = w.Arts.Find(id) ?? throw new DataException(o.Where + ".id: no such art " + id);
                if (w.KnowsArt(a.Command)) throw new DataException(o.Where + ".id: duplicate " + id);
                w.RestoreArt(a.Command, o.Long("readyMs", 0, MaxTime));
                o.Done();
            }
        }

        static Dictionary<string, object> WildsOf(World w)
        {
            if (w.Wilds == null) return null;
            var folk = new List<object>();
            foreach (Villager v in w.WildFolk) folk.Add(new Dictionary<string, object> { ["id"] = v.Def.Id, ["memories"] = Memories(v.Memories) });
            var slain = new Dictionary<string, object>();
            foreach (var kv in w.Slain) slain[kv.Key.ToString()] = kv.Value;
            return new Dictionary<string, object> { ["root"] = w.Root.ToString(), ["rootDay"] = w.RootDay, ["patient"] = w.Patient.ToString(), ["patientDay"] = w.PatientDay, ["slain"] = slain, ["people"] = folk,
                ["pier"] = new Dictionary<string, object> { ["warden"] = w.Warden.ToString(), ["day"] = w.PierDay, ["lampBroken"] = w.GuideLampBroken, ["hasRing"] = w.WardenHasRing },
                ["plain"] = PlainOf(w), ["coast"] = CoastOf(w), ["town"] = TownOf(w), ["veins"] = VeinsOf(w), ["alchemy"] = AlchemyOf(w), ["haul"] = HaulOf(w), ["greats"] = GreatsOf(w), ["sky"] = SkyOf(w), ["mount"] = MountOf(w), ["nether"] = NetherOf(w), ["karma"] = KarmaOf(w), ["market"] = MarketOf(w), ["terrain"] = TerrainOf(w), ["fellows"] = FellowsOf(w), ["dream"] = new Dictionary<string, object> { ["sand"] = w.DreamSand, ["runs"] = w.DreamRuns, ["deep"] = w.DreamDeep }, ["feud"] = FeudOf(w), ["soul"] = new Dictionary<string, object> { ["milli"] = w.SoulMilli, ["incense"] = w.Incense, ["castDay"] = w.CastDay }, ["spells"] = SpellsOf(w), ["beasts"] = BeastsOf(w) };
        }

        static Dictionary<string, object> MarketOf(World w)
        {
            var gone = new Dictionary<string, object>();
            foreach (var kv in w.MarketGone) gone[kv.Key] = new Dictionary<string, object> { ["guest"] = kv.Value.Guest, ["day"] = kv.Value.Day };
            MarketTail t = w.Tail;
            return new Dictionary<string, object>
            {
                ["nights"] = w.MarketNights, ["hush"] = w.MarketHush, ["stoneDay"] = w.StoneDay, ["stonesCut"] = w.StonesCut, ["got"] = new List<object>(w.MarketGot), ["gone"] = gone,
                ["tail"] = t == null ? null : new Dictionary<string, object> { ["guest"] = t.Guest, ["item"] = t.Item, ["price"] = t.Price, ["day"] = t.Day, ["mine"] = t.Mine }
            };
        }

        static void ReadMarket(JsonObject o, World w)
        {
            string Thing(string id, string where) => w.Goods?.Find(id) is ItemDef d && (d.Slot != null || d.Teaches != null) ? id : throw new DataException(where + ": nothing to sell called " + id);
            string Guest(string id, string where) => id == null || w.Market.Guest(id) != null ? id : throw new DataException(where + ": nobody wears " + id);
            w.MarketNights = o.Int("nights", 0, 1000000000); w.MarketHush = o.Int("hush", 0, 1000000000);
            w.StoneDay = o.Int("stoneDay", -1, w.Day); w.StonesCut = o.Int("stonesCut", 0, w.Market.StonesPerNight);
            foreach (object raw in o.List("got")) w.MarketGot.Add(Thing(raw as string, o.Where + ".got"));
            JsonObject gone = o.Object("gone");
            foreach (string id in gone.Keys)
            {
                JsonObject p = gone.Object(id);
                w.MarketGone[Thing(id, gone.Where)] = new MarketAway { Guest = Guest(p.StringOrNull("guest"), p.Where + ".guest"), Day = p.Int("day", 0, int.MaxValue) };
                p.Done();
            }
            if (o.IsNull("tail")) o.Ignore("tail");
            else
            {
                JsonObject p = o.Object("tail");
                w.Tail = new MarketTail { Guest = Guest(p.String("guest"), p.Where + ".guest"), Item = Thing(p.String("item"), p.Where + ".item"), Price = p.Int("price", 1, 1000000), Day = p.Int("day", 0, int.MaxValue), Mine = p.Bool("mine") };
                p.Done();
            }
            o.Done();
        }

        static Dictionary<string, object> KarmaOf(World w)
        {
            var open = new List<object>();
            foreach (KarmaThread t in w.Ties) open.Add(new Dictionary<string, object> { ["story"] = t.Story, ["act"] = t.Act, ["kind"] = t.Kind.ToString(), ["day"] = t.Day, ["gap"] = t.Gap, ["meetings"] = t.Meetings });
            var closed = new Dictionary<string, object>();
            foreach (var kv in w.Closed) closed[kv.Key] = kv.Value.ToString();
            return new Dictionary<string, object> { ["roadMs"] = w.RoadMs, ["count"] = w.RoadCount, ["graces"] = w.GracesSpent, ["open"] = open, ["closed"] = closed };
        }

        static void ReadKarma(JsonObject o, World w)
        {
            ThreadKind Kind(JsonObject at, string key) => Enum.TryParse(at.String(key), out ThreadKind k) && k.ToString() == at.String(key) ? k : throw new DataException(at.Where + "." + key + ": no such thread");
            w.RoadMs = o.Int("roadMs", 0, 100000000) / World.TickMs * World.TickMs;
            w.RoadCount = o.Int("count", 0, 1000000000);
            JsonObject closed = o.Object("closed");
            foreach (string id in closed.Keys)
            {
                if (!(w.Karma.Story(id) is RoadStory s) || s.Repeats) throw new DataException(closed.Where + ": no such story " + id);
                w.Closed[id] = Kind(closed, id);
            }
            foreach (object raw in o.List("open"))
            {
                var p = new JsonObject(raw, o.Where + ".open[" + w.Ties.Count + "]");
                var t = new KarmaThread { Story = p.String("story"), Act = p.String("act"), Kind = Kind(p, "kind"), Day = p.Int("day", 0, w.Day), Gap = p.Int("gap", 0, 1000), Meetings = p.Int("meetings", 0, w.RoadCount) };
                p.Done();
                if (!(w.Karma.Story(t.Story) is RoadStory s) || s.Repeats || s.Act(t.Act) == null || w.Closed.ContainsKey(t.Story) || w.Ties.Exists(x => x.Story == t.Story)) throw new DataException(p.Where + ": no such matter is open");
                w.Ties.Add(t);
            }
            w.GracesSpent = o.Int("graces", 0, w.ClosedAs(ThreadKind.Grace));
            o.Done();
        }

        static Dictionary<string, object> TerrainOf(World w)
        {
            Dictionary<string, object> By(SortedDictionary<Place, int> days) { var all = new Dictionary<string, object>(); foreach (var kv in days) all[kv.Key.ToString()] = kv.Value; return all; }
            var held = new List<object>();
            foreach (Place p in w.LandsHeld) held.Add(p.ToString());
            return new Dictionary<string, object> { ["held"] = held, ["owed"] = By(w.LandsOwed), ["trust"] = By(w.LandTrust), ["trustDay"] = By(w.TrustDay), ["creditorDay"] = By(w.CreditorDay), ["breathSpent"] = w.BreathSpentDay, ["supper"] = w.SupperDay };
        }

        static void ReadTerrain(JsonObject o, World w)
        {
            Place Land(string s, string where) => Enum.TryParse(s, out Place p) && p.ToString() == s && Array.IndexOf(World.LendingLands, p) >= 0 ? p : throw new DataException(where + ": no land lends anything called " + s);
            void By(string key, SortedDictionary<Place, int> into, int min, int max) { JsonObject p = o.Object(key); foreach (string k in p.Keys) into[Land(k, p.Where)] = p.Int(k, min, max); p.Done(); }
            foreach (object raw in o.List("held")) { Place p = Land(raw as string ?? "", o.Where + ".held"); if (w.LandsHeld.Contains(p)) throw new DataException(o.Where + ".held: twice: " + p); w.LandsHeld.Add(p); }
            if (w.LandsHeld.Count > w.LandRoom) throw new DataException(o.Where + ".held: more than anybody can carry");
            By("owed", w.LandsOwed, 0, w.Day); By("trust", w.LandTrust, 0, w.Terrain.TrustMost); By("trustDay", w.TrustDay, 0, w.Day); By("creditorDay", w.CreditorDay, 0, w.Day);
            w.BreathSpentDay = o.Int("breathSpent", -1, w.Day);
            w.SupperDay = o.Int("supper", -1, w.Day);
            o.Done();
        }

        static List<object> FellowsOf(World w)
        {
            var all = new List<object>();
            foreach (Fellow f in w.Fellows)
                all.Add(new Dictionary<string, object>
                {
                    ["who"] = f.Def.Person.Trade, ["since"] = f.Since, ["base"] = f.Base, ["from"] = f.From, ["tryDay"] = f.TryDay, ["hurtUntil"] = f.HurtUntil, ["trust"] = f.Trust, ["talkDay"] = f.TalkDay, ["reached"] = f.Reached,
                    ["met"] = f.Met, ["warded"] = f.Warded, ["helped"] = f.Helped, ["last"] = f.Last, ["lastDay"] = f.LastDay, ["fell"] = f.Last == "dead" ? f.Fell.ToString() : null, ["fellAt"] = f.FellAt
                });
            return all;
        }

        static void ReadFellows(JsonObject wilds, World w)
        {
            const int Far = 100000000;
            foreach (object raw in wilds.List("fellows"))
            {
                var o = new JsonObject(raw, wilds.Where + ".fellows[" + w.Fellows.Count + "]");
                string who = o.String("who");
                FellowDef d = w.FellowBook.All.Find(x => x.Person.Trade == who) ?? throw new DataException(o.Where + ".who: nobody is the " + who);
                if (w.FellowOf(d.Person.Id) != null) throw new DataException(o.Where + ".who: twice " + who);
                var f = new Fellow(d)
                {
                    Since = o.Int("since", 0, w.Day), Base = o.Int("base", 0, 499), From = o.Int("from", 0, Far), TryDay = o.Int("tryDay", -1, Far), HurtUntil = o.Int("hurtUntil", 0, Far), Trust = o.Int("trust", 0, Far), TalkDay = o.Int("talkDay", -1, w.Day), Reached = o.Int("reached", 0, 4),
                    Met = o.Bool("met"), Warded = o.Bool("warded"), Helped = o.Bool("helped"), Last = o.StringOrNull("last"), LastDay = o.Int("lastDay", -1, w.Day)
                };
                if (f.Last != null && Array.IndexOf(new[] { "through", "hurt", "dead", "old" }, f.Last) < 0) throw new DataException(o.Where + ".last: unknown value " + f.Last);
                string fell = o.StringOrNull("fell");
                f.FellAt = o.Int("fellAt", 0, World.CampsInLand - 1);
                if (f.Last == "dead") f.Fell = d.Roams.Find(p => p.ToString() == fell);
                if (f.Last == "dead" && !d.Roams.Contains(f.Fell)) throw new DataException(o.Where + ".fell: not a place for them");
                o.Done();
                w.Fellows.Add(f);
            }
        }

        static Dictionary<string, object> LandOf(LandState land)
        {
            var lairs = new Dictionary<string, object>();
            foreach (var kv in land.LairDays) lairs[kv.Key.ToString(CultureInfo.InvariantCulture)] = kv.Value;
            return new Dictionary<string, object> { ["explored"] = land.WriteExplored(), ["lairs"] = lairs };
        }

        static void ReadLand(JsonObject o, LandState land, int today)
        {
            land.ReadExplored(o.String("explored"), o.Where + ".explored");
            JsonObject lairs = o.Object("lairs");
            foreach (string key in lairs.Keys) land.LairDays[int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out int i) && i <= land.Def.Lairs.Count ? i : throw new DataException(lairs.Where + ": no such lair " + key)] = lairs.Int(key, 0, today);
            lairs.Done();
        }

        static Dictionary<string, object> PlainOf(World w)
        {
            Dictionary<string, object> d = LandOf(w.StateOf(Place.Plain));
            d["kilnDay"] = w.KilnDay;
            return d;
        }

        static void ReadPlain(JsonObject o, World w)
        {
            ReadLand(o, w.StateOf(Place.Plain), w.Day);
            w.KilnDay = o.Int("kilnDay", -1, w.Day);
            o.Done();
        }

        static Dictionary<string, object> CoastOf(World w)
        {
            Dictionary<string, object> d = LandOf(w.StateOf(Place.Coast));
            d["tideMs"] = w.TideMs; d["calfDay"] = w.CalfDay; d["netDay"] = w.NetDay;
            return d;
        }

        static void ReadCoast(JsonObject o, World w)
        {
            ReadLand(o, w.StateOf(Place.Coast), w.Day);
            w.TideMs = o.Int("tideMs", 0, w.Coast.CycleMs - 1);
            if (w.TideMs % World.TickMs != 0) throw new DataException(o.Where + ".tideMs: must be a multiple of " + World.TickMs + " ms");
            w.CalfDay = o.Int("calfDay", -1, w.Day);
            w.NetDay = o.Int("netDay", -1, w.Day);
            o.Done();
        }

        static Dictionary<string, object> TownOf(World w)
        {
            Dictionary<string, object> d = LandOf(w.StateOf(Place.Town));
            d["townMs"] = w.TownMs; d["caught"] = w.Caught;
            return d;
        }

        static void ReadTown(JsonObject o, World w)
        {
            ReadLand(o, w.StateOf(Place.Town), w.Day);
            w.TownMs = o.Int("townMs", 0, w.Town.CycleMs - 1);
            if (w.TownMs % World.TickMs != 0) throw new DataException(o.Where + ".townMs: must be a multiple of " + World.TickMs + " ms");
            w.Caught = o.Int("caught", 0, 1000000000);
            o.Done();
        }

        static Dictionary<string, object> SkyOf(World w)
        {
            Dictionary<string, object> d = LandOf(w.StateOf(Place.Sky));
            d["raceDay"] = w.RaceDay;
            return d;
        }

        static void ReadSky(JsonObject o, World w)
        {
            ReadLand(o, w.StateOf(Place.Sky), w.Day);
            w.RaceDay = o.Int("raceDay", -1, w.Day);
            o.Done();
        }

        static Dictionary<string, object> NetherOf(World w)
        {
            Dictionary<string, object> d = LandOf(w.StateOf(Place.Nether));
            d["warmth"] = w.WarmthMilli; d["names"] = w.NamesCalled; d["endDay"] = w.NetherDay;
            return d;
        }

        static void ReadNether(JsonObject o, World w)
        {
            ReadLand(o, w.StateOf(Place.Nether), w.Day);
            w.WarmthMilli = o.Int("warmth", 0, w.WarmthMost); w.NamesCalled = o.Int("names", 0, 1000000000); w.NetherDay = o.Int("endDay", -1, w.Day);
            if (w.NetherDay >= 0 != (w.NetherEnd != null)) throw new DataException(o.Where + ".endDay: does not fit how it ended");
            o.Done();
        }

        static Dictionary<string, object> MountOf(World w)
        {
            Dictionary<string, object> d = LandOf(w.StateOf(Place.Mount));
            var pupils = new Dictionary<string, object>();
            foreach (Pupil p in w.Pupils) pupils[p.Def.Key] = new Dictionary<string, object> { ["state"] = p.State.ToString(), ["job"] = p.Job.ToString(), ["skill"] = p.Skill, ["trust"] = p.Trust, ["since"] = p.Since, ["lessonDay"] = p.LessonDay, ["errandDay"] = p.ErrandDay, ["errandTo"] = p.ErrandTo.ToString(), ["errandAt"] = p.ErrandAt };
            var stones = new List<object>();
            foreach (WardStone s in w.Stones) stones.Add(s.ToString());
            d["raisedDay"] = w.RaisedDay; d["nextPupilDay"] = w.NextPupilDay; d["nextRaidDay"] = w.NextRaidDay; d["rice"] = w.Rice; d["insights"] = w.Insights; d["herbs"] = w.HerbShelf; d["held"] = w.NightsHeld; d["lost"] = w.NightsLost; d["stones"] = stones; d["pupils"] = pupils;
            return d;
        }

        static void ReadMount(JsonObject o, World w)
        {
            const int Many = 1000000000;
            MountDef d = w.Mount;
            ReadLand(o, w.StateOf(Place.Mount), w.Day);
            w.RaisedDay = o.Int("raisedDay", -1, w.Day); w.NextPupilDay = o.Int("nextPupilDay", -1, Many); w.NextRaidDay = o.Int("nextRaidDay", -1, Many);
            w.Rice = o.Int("rice", 0, d.RiceMost); w.Insights = o.Int("insights", 0, d.InsightMost); w.HerbShelf = o.Int("herbs", 0, d.HerbMost); w.NightsHeld = o.Int("held", 0, Many); w.NightsLost = o.Int("lost", 0, Many);
            int n = 0;
            foreach (object raw in o.List("stones")) { if (n >= w.Stones.Length || !Enum.TryParse(raw as string, out WardStone s) || s.ToString() != (string)raw) throw new DataException(o.Where + ".stones[" + n + "]: no such stone"); w.Stones[n++] = s; }
            if (n != w.Stones.Length || w.StonesSet > d.Stones) throw new DataException(o.Where + ".stones: not as many as there are");
            JsonObject all = o.Object("pupils");
            foreach (Pupil p in w.Pupils)
            {
                JsonObject x = all.Object(p.Def.Key);
                p.State = Word<PupilState>(x, "state"); p.Job = Word<PupilJob>(x, "job");
                p.Skill = x.Int("skill", 0, World.SkillMost); p.Trust = x.Int("trust", 0, World.TrustMost); p.Since = x.Int("since", -1, w.Day); p.LessonDay = x.Int("lessonDay", -1, w.Day); p.ErrandDay = x.Int("errandDay", -1, Many);
                p.ErrandTo = Word<Place>(x, "errandTo"); p.ErrandAt = x.StringOrNull("errandAt");
                if (p.State != PupilState.Unseen && w.RaisedDay < 0) throw new DataException(x.Where + ".state: there is no gate to come to");
                bool away = p.State == PupilState.Errand || p.State == PupilState.Stuck;
                if (away && (p.ErrandTo < Place.Plain || p.ErrandTo > Place.Town) || p.State == PupilState.Stuck != (p.ErrandAt != null) || p.ErrandAt != null && w.StateOf(p.ErrandTo).Def.Landmark(p.ErrandAt) == null) throw new DataException(x.Where + ".errandAt: nobody could be there");
                x.Done();
            }
            all.Done();
            if (w.Pupils.FindAll(p => p.State == PupilState.Waiting).Count > 1) throw new DataException(o.Where + ".pupils: only one of them waits at the gate");
            o.Done();
        }

        static Dictionary<string, object> VeinsOf(World w)
        {
            var d = new Dictionary<string, object>();
            foreach (var kv in w.EyeDays) d[kv.Key] = kv.Value;
            return d;
        }

        static void ReadVeins(JsonObject o, World w)
        {
            foreach (string key in o.Keys)
            {
                bool real = false;
                foreach (RivalDef r in w.Veins.Rivals) for (int i = 0; i < w.Veins.Eyes; i++) real |= key == World.EyeId(r.Land, i);
                if (!real) throw new DataException(o.Where + ": no such eye " + key);
                w.EyeDays[key] = o.Int(key, 0, w.Day);
            }
            o.Done();
        }

        static Dictionary<string, object> AlchemyOf(World w)
        {
            if (w.Alchemy == null) return null;
            Dictionary<string, object> beds = new Dictionary<string, object>(), orders = new Dictionary<string, object>();
            foreach (var kv in w.BedDays) beds[kv.Key] = kv.Value;
            foreach (var kv in w.OrderDays) orders[kv.Key] = kv.Value;
            return new Dictionary<string, object> { ["toxin"] = w.Toxin, ["beds"] = beds, ["orders"] = orders, ["pillId"] = w.ActivePill?.Id, ["pillTurns"] = w.ActiveTurns, ["pillLeftMs"] = w.ActivePill == null ? 0 : w.PillUntilMs - w.TimeMs };
        }

        static void ReadAlchemy(JsonObject o, World w)
        {
            if (w.Alchemy == null) throw new DataException(o.Where + ": there is no alchemy here");
            w.Toxin = o.Int("toxin", 0, 1000);
            JsonObject beds = o.Object("beds"), orders = o.Object("orders");
            foreach (string key in beds.Keys)
            {
                bool real = false;
                for (Place p = Place.Plain; p <= Place.Town; p++) for (int i = 0; i < w.HerbsOf(p).Beds.Count; i++) real |= key == World.EyeId(p, i);
                if (!real) throw new DataException(beds.Where + ": no such bed " + key);
                w.BedDays[key] = beds.Int(key, 0, w.Day);
            }
            beds.Done();
            foreach (string key in orders.Keys) w.OrderDays[w.Alchemy.Buyers.Exists(b => b.Trade == key) ? key : throw new DataException(orders.Where + ": nobody buys as " + key)] = orders.Int(key, 0, w.Day);
            orders.Done();
            string pill = o.StringOrNull("pillId");
            int turns = o.Int("pillTurns", pill == null ? 0 : 1, pill == null ? 0 : 3), left = o.Int("pillLeftMs", 0, 100000000);
            if (left % World.TickMs != 0) throw new DataException(o.Where + ".pillLeftMs: must be a multiple of " + World.TickMs + " ms");
            if (pill != null)
            {
                PillDef p = w.Alchemy.Pill(pill);
                if (p == null || p.LastMs == 0) throw new DataException(o.Where + ".pillId: nothing that lasts: " + pill);
                w.RestorePill(p, turns, w.TimeMs + left);
            }
            o.Done();
        }

        static Dictionary<string, object> HaulOf(World w)
        {
            if (w.Carting == null) return null;
            var stock = new Dictionary<string, object>();
            foreach (var kv in w.Stock) stock[kv.Key] = kv.Value;
            var loose = new List<object>();
            foreach (Vec2 v in w.Loose) loose.Add(Point(v));
            return new Dictionary<string, object> { ["stock"] = stock, ["run"] = w.HaulRun, ["cart"] = w.Cart.ToString(), ["aboard"] = w.Aboard, ["along"] = w.CartAlong, ["ms"] = w.HaulMs, ["ambushPast"] = w.AmbushPast, ["escorting"] = w.Escorting, ["loose"] = loose, ["campCrates"] = w.CampCrates };
        }

        static void ReadHaul(JsonObject o, World w)
        {
            if (w.Carting == null) throw new DataException(o.Where + ": there is no cart here");
            JsonObject stock = o.Object("stock");
            foreach (string key in stock.Keys) w.Stock[w.Carting.Good(key) != null ? key : throw new DataException(stock.Where + ": nobody carries " + key)] = stock.Int(key, 0, w.Carting.StockMost);
            stock.Done();
            w.HaulRun = o.Int("run", -1, w.Day / w.Carting.EveryDays);
            w.Cart = Word<CartPhase>(o, "cart");
            if (w.Cart == CartPhase.Raided || w.HaulRun < 0 && w.Cart != CartPhase.Done) throw new DataException(o.Where + ".cart: cannot be " + w.Cart + " here");
            w.Aboard = o.Int("aboard", 0, w.Carting.Crates);
            w.CartAlong = o.Float("along", 0, 1000);
            w.HaulMs = o.Int("ms", 0, 600000);
            if (w.HaulMs % World.TickMs != 0) throw new DataException(o.Where + ".ms: must be a multiple of " + World.TickMs + " ms");
            w.AmbushPast = o.Bool("ambushPast");
            w.Escorting = o.Bool("escorting");
            int n = 0;
            foreach (object raw in o.List("loose"))
            {
                var p = new JsonObject(raw, o.Where + ".loose[" + n++ + "]");
                w.Loose.Add(new Vec2(p.Float("x", 0, w.Plain.Width), p.Float("y", 0, w.Plain.Height)));
                p.Done();
            }
            if (w.Aboard + n > w.Carting.Crates) throw new DataException(o.Where + ".loose: more crates than were loaded");
            w.CampCrates = o.Int("campCrates", 0, 1000000000);
            o.Done();
        }

        static Dictionary<string, object> GreatsOf(World w)
        {
            if (w.Greats == null) return null;
            var d = new Dictionary<string, object>();
            foreach (GreatState g in w.KnownGreats()) d[g.Def.Id] = new Dictionary<string, object> { ["phase"] = g.Phase.ToString(), ["hp"] = g.Hp, ["day"] = g.Day, ["at"] = Point(g.At), ["run"] = g.Run, ["read"] = g.Read };
            return d;
        }

        static void ReadGreats(JsonObject o, World w, int schema)
        {
            if (w.Greats == null) throw new DataException(o.Where + ": there is nothing of the kind here");
            foreach (GreatState g in w.KnownGreats())
            {
                if (g.Def.Keeps && schema < 33) continue;
                JsonObject p = o.Object(g.Def.Id), at = p.Object("at");
                LandDef land = w.StateOf(g.Def.Land).Def;
                g.Phase = Word<GreatPhase>(p, "phase");
                g.Hp = p.Int("hp", 1, g.Def.Foe.Hp);
                g.Day = p.Int("day", g.Phase == GreatPhase.Abroad ? -1 : 0, w.Day);
                g.At = new Vec2(at.Float("x", 0, land.Width), at.Float("y", 0, land.Height));
                g.Run = p.Int("run", -1, w.Day / w.Greats.MoveDays);
                g.Read = p.Int("read", 0, w.Greats.Traces);
                at.Done();
                p.Done();
            }
            o.Done();
        }

        static void ReadWilds(JsonObject o, World w, HashSet<string> ids, int schema)
        {
            const int Many = 1000000000;
            w.Root = Word<RootState>(o, "root");
            w.RootDay = o.Int("rootDay", -1, Many);
            w.Patient = Word<PatientState>(o, "patient");
            w.PatientDay = o.Int("patientDay", -1, Many);
            if (w.RootDay < 0 != w.PatientDay < 0 || w.RootDay < 0 && (w.Root != RootState.Growing || w.Patient != PatientState.Waiting)) throw new DataException(o.Where + ".rootDay: nobody has heard of the root yet");
            JsonObject slain = o.Object("slain");
            foreach (string key in slain.Keys) w.Slain[Enum.TryParse(key, out Place p) && p > Place.Crossing && p < Place.Plain ? p : throw new DataException(slain.Where + ": no such place " + key)] = slain.Int(key, 0, w.Day);
            slain.Done();
            int n = 0;
            foreach (object item in o.List("people"))
            {
                var p = new JsonObject(item, o.Where + ".people[" + n++ + "]");
                string id = p.String("id");
                ReadMemories(p, ids, w.TimeMs, (w.WildFolk.Find(v => v.Def.Id == id) ?? new Villager(new VillagerDef { Id = id })).Memories);
                p.Done();
            }
            if (schema >= 13)
            {
                JsonObject p = o.Object("pier");
                w.Warden = Word<WardenState>(p, "warden");
                w.PierDay = p.Int("day", -1, w.Day);
                w.GuideLampBroken = p.Bool("lampBroken");
                w.WardenHasRing = p.Bool("hasRing");
                if (w.PierDay < 0 && (w.Warden != WardenState.Standing || w.GuideLampBroken || w.WardenHasRing)) throw new DataException(p.Where + ".day: nobody has been there");
                if (w.WardenHasRing && (w.Warden > WardenState.Kneeling || w.Goods != null && (w.Bag.Exists(i => i.Def.Id == World.BoatRing) || w.Spots.Exists(s => s.Items.Contains(World.BoatRing))))) throw new DataException(p.Where + ".hasRing: it is somewhere else");
                p.Done();
            }
            if (schema >= 15) ReadPlain(o.Object("plain"), w);
            if (schema >= 16) ReadCoast(o.Object("coast"), w);
            if (schema >= 17) ReadTown(o.Object("town"), w);
            if (schema >= 18) ReadVeins(o.Object("veins"), w);
            if (schema >= 20) { if (o.IsNull("alchemy")) o.Ignore("alchemy"); else ReadAlchemy(o.Object("alchemy"), w); }
            if (schema >= 21) { if (o.IsNull("haul")) o.Ignore("haul"); else ReadHaul(o.Object("haul"), w); }
            if (schema >= 22) { if (o.IsNull("greats")) o.Ignore("greats"); else ReadGreats(o.Object("greats"), w, schema); }
            if (schema >= 23) ReadSky(o.Object("sky"), w);
            if (schema >= 24) ReadFeud(o.Object("feud"), w);
            if (schema >= 25)
            {
                JsonObject s = o.Object("soul");
                w.SoulMilli = s.Int("milli", 0, w.HasSoulArt ? w.SoulMost * 1000 : 0); w.Incense = s.Int("incense", 0, w.Souls.IncenseMost); w.CastDay = s.Int("castDay", -1, w.Day);
                s.Done();
            }
            if (schema >= 26) ReadSpells(o.Object("spells"), w);
            if (schema >= 27) ReadBeasts(o.Object("beasts"), w, schema);
            if (schema >= 28) ReadMount(o.Object("mount"), w);
            if (schema >= 29) ReadNether(o.Object("nether"), w);
            if (schema >= 35) ReadKarma(o.Object("karma"), w);
            if (schema >= 38) ReadTerrain(o.Object("terrain"), w);
            if (schema >= 39) ReadFellows(o, w);
            if (schema >= 40) ReadMarket(o.Object("market"), w);
            if (schema >= 34)
            {
                JsonObject d = o.Object("dream");
                w.DreamSand = d.Int("sand", 0, 1000000000); w.DreamRuns = d.Int("runs", 0, 1000000000); w.DreamDeep = d.Int("deep", 0, Math.Min(w.Dreams.Deepest, w.DreamRuns));
                d.Done();
            }
            o.Done();
        }

        static Dictionary<string, object> BeastsOf(World w)
        {
            var all = new List<object>();
            foreach (Companion c in w.Companions) all.Add(new Dictionary<string, object> { ["id"] = c.Def.Id, ["name"] = c.Name, ["growth"] = c.Growth, ["fedDay"] = c.FedDay, ["trust"] = c.Trust, ["dao"] = c.Dao, ["formed"] = c.Formed, ["strokeDay"] = c.StrokeDay, ["savedDay"] = c.SavedDay });
            var shy = new Dictionary<string, object>();
            foreach (var kv in w.ShyDays) shy[kv.Key] = kv.Value;
            return new Dictionary<string, object> { ["walking"] = w.Walking?.Def.Id, ["feedDay"] = w.FeedDay, ["shy"] = shy, ["companions"] = all };
        }

        static void ReadBeasts(JsonObject o, World w, int schema)
        {
            CompanionsDef d = w.Beasts;
            foreach (object raw in o.List("companions"))
            {
                var p = new JsonObject(raw, o.Where + ".companions[" + w.Companions.Count + "]");
                var c = new Companion { Def = d.Of(p.String("id")), Name = p.StringOrNull("name"), Growth = p.Int("growth", 0, 100000), FedDay = p.Int("fedDay", -1, w.Day) };
                if (c.Def == null || c.Growth > d.Need(c.Def, 1)) throw new DataException(p.Where + ".growth: more than there is, or a kind nobody knows");
                if (schema >= 31)
                {
                    c.Trust = p.Int("trust", 0, World.TrustFull); c.Dao = p.Int("dao", 0, d.Kin.DaoNeed); c.Formed = p.Bool("formed"); c.StrokeDay = p.Int("strokeDay", -1, w.Day); c.SavedDay = p.Int("savedDay", -1, w.Day);
                    if (c.Growth < d.Need(c.Def, 1) && (c.Dao > 0 || c.Formed)) throw new DataException(p.Where + ".dao: too young for that");
                }
                else c.Trust = Math.Min(d.Kin.Hearts[1], c.Growth * d.Kin.FeedTrust * 2); // it was fed that often by the same hand
                if (c.Def == null || w.CompanionOf(c.Def.Id) != null) throw new DataException(p.Where + ".id: unknown or twice");
                if (c.Def.Bond == BondKind.Story != (c.Def.Id == CompanionsDef.Dog && w.KeeperEnd == "come")) throw new DataException(p.Where + ".id: it never came along");
                if (c.Name != null && FactionCatalog.Problem(c.Name, new string[0]) != null) throw new DataException(p.Where + ".name: not a name");
                p.Done();
                w.Companions.Add(c);
            }
            string walking = o.StringOrNull("walking");
            if (walking != null) w.Walking = w.CompanionOf(walking) ?? throw new DataException(o.Where + ".walking: nobody of that kind is here");
            w.FeedDay = o.Int("feedDay", -1000, w.Day);
            JsonObject shy = o.Object("shy");
            foreach (string id in shy.Keys) w.ShyDays[d.Of(id) != null ? id : throw new DataException(shy.Where + ": no such beast " + id)] = shy.Int(id, 0, w.Day);
            shy.Done();
            o.Done();
        }

        static Dictionary<string, object> SpellsOf(World w)
        {
            var all = new Dictionary<string, object>();
            if (w.Arts != null) foreach (ArtDef a in w.Arts.Arts) if (World.IsSpell(a.Command) && w.KnowsArt(a.Command)) all[a.Id] = new Dictionary<string, object> { ["practice"] = w.PracticeOf(a.Command), ["branch"] = w.BranchOf(a.Command) };
            return all;
        }

        /// <summary>After the arts: only a spell that is known can have come anywhere.</summary>
        static void ReadSpells(JsonObject o, World w)
        {
            foreach (string id in o.Keys)
            {
                ArtDef a = w.Arts?.Find(id);
                if (a == null || !World.IsSpell(a.Command) || !w.KnowsArt(a.Command)) throw new DataException(o.Where + ": no such spell is known: " + id);
                JsonObject s = o.Object(id);
                int n = s.Int("practice", 0, w.Elements.Ripe), way = s.Int("branch", 0, 2);
                if (way > 0 && n < w.Elements.Ripe) throw new DataException(s.Where + ".branch: it is not ripe");
                w.RestoreSpell(a.Command, n, way);
                s.Done();
            }
            o.Done();
        }

        static Dictionary<string, object> FeudOf(World w)
        {
            var eyes = new Dictionary<string, object>();
            foreach (var kv in w.EyeFlags) eyes[kv.Key] = kv.Value.ToString();
            return new Dictionary<string, object>
            {
                ["day"] = w.FeudDay, ["turn"] = w.FeudTurn, ["blade"] = w.Strength[1], ["cup"] = w.Strength[2], ["bladeBroken"] = w.Broke[1], ["cupBroken"] = w.Broke[2], ["bladeBare"] = w.Bare[1], ["cupBare"] = w.Bare[2],
                ["bladeName"] = w.BladeName, ["cupName"] = w.CupName, ["banner"] = w.Banner.ToString(), ["passUntil"] = w.PassUntil, ["kits"] = w.Kits, ["news"] = w.FeudNews, ["newsEye"] = w.FeudNewsEye, ["newsSide"] = w.FeudNewsSide.ToString(), ["eyes"] = eyes
            };
        }

        static void ReadFeud(JsonObject o, World w)
        {
            const int Many = 1000000000;
            FeudDef d = w.Feud;
            w.FeudDay = o.Int("day", -1, w.Day + d.WaitDays);
            w.FeudTurn = o.Int("turn", 0, Many);
            for (int s = 1; s <= 2; s++)
            {
                string k = s == 1 ? "blade" : "cup";
                w.Strength[s] = o.Int(k, 0, d.StrengthMost); w.Broke[s] = o.Int(k + "Broken", 0, Many); w.Bare[s] = o.Int(k + "Bare", 0, Many);
            }
            w.BladeName = o.StringOrNull("bladeName"); w.CupName = o.StringOrNull("cupName");
            if ((w.BladeName == null) != (w.CupName == null)) throw new DataException(o.Where + ".cupName: only one of them has a name");
            w.Banner = Word<Side>(o, "banner");
            if (w.Banner == Side.Player || w.Banner != Side.None && !w.FeudOpen) throw new DataException(o.Where + ".banner: nobody gives that away");
            w.PassUntil = o.Int("passUntil", -1, w.Day + d.PassDays);
            w.Kits = o.Int("kits", 0, d.KitsMost);
            JsonObject eyes = o.Object("eyes");
            bool Real(string id) { foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Town }) for (int i = 1; i < w.Veins.Eyes; i++) if (World.EyeId(land, i) == id) return true; return false; }
            foreach (string id in eyes.Keys)
            {
                Side s = Word<Side>(eyes, id);
                if (!Real(id) || s == Side.None || !w.FeudBegun || w.FeudOver && s != Side.Player) throw new DataException(eyes.Where + "." + id + ": no flags can stand there");
                w.EyeFlags[id] = s;
            }
            eyes.Done();
            w.FeudNews = o.StringOrNull("news"); w.FeudNewsEye = o.StringOrNull("newsEye"); w.FeudNewsSide = Word<Side>(o, "newsSide");
            if (w.FeudNews != null && (Array.IndexOf(new[] { "took", "failed", "own_lost", "own_kept" }, w.FeudNews) < 0 || w.FeudNewsEye == null || !Real(w.FeudNewsEye) || w.FeudNewsSide != Side.Blade && w.FeudNewsSide != Side.Cup)) throw new DataException(o.Where + ".news: nobody would say that");
            o.Done();
        }

        static Dictionary<string, object> SeclusionOf(World w)
        {
            if (w.Seclusion == null) return null;
            List<object> chronicle = new List<object>(), holders = new List<object>();
            foreach (Happening h in w.Chronicle) chronicle.Add(new Dictionary<string, object> { ["day"] = h.Day, ["kind"] = h.Kind, ["personId"] = h.PersonId, ["otherId"] = h.OtherId });
            foreach (var kv in w.Holdings) holders.Add(new Dictionary<string, object> { ["postId"] = kv.Key, ["personId"] = kv.Value.PersonId, ["nth"] = kv.Value.Nth, ["since"] = kv.Value.Since });
            return new Dictionary<string, object>
            {
                ["longest"] = w.LongestRetreat, ["count"] = w.Retreats, ["fare"] = w.Fare, ["sabreWith"] = w.SabreWith, ["duelistGone"] = w.Duelist == DuelistState.Gone, ["duelistBuried"] = w.DuelistBuried,
                ["holders"] = holders, ["chronicle"] = chronicle
            };
        }

        static void ReadSeclusion(JsonObject o, World w, NameBook names)
        {
            const int Many = 1000000000;
            string Person(JsonObject p, string key)
            {
                string id = p.StringOrNull(key);
                if (id != null && id != World.PlayerId && names != null && !names.Has(id)) throw new DataException(p.Where + "." + key + ": nobody is called " + id);
                return id;
            }
            w.LongestRetreat = o.Int("longest", 0, Many);
            w.Retreats = o.Int("count", 0, Many);
            w.Fare = o.Int("fare", 0, Many);
            w.SabreWith = o.StringOrNull("sabreWith");
            if (w.SabreWith != null && w.SabreWith != World.SisterId && !w.Villagers.Exists(v => v.Def.Id == w.SabreWith)) throw new DataException(o.Where + ".sabreWith: " + w.SabreWith + " is not here");
            if (w.SabreWith != null && w.Goods != null && (w.Bag.Exists(i => i.Def.Id == World.Sabre) || w.Spots.Exists(s => s.Items.Contains(World.Sabre)))) throw new DataException(o.Where + ".sabreWith: it is somewhere else");
            if (o.Bool("duelistGone")) w.Duelist = w.Duelist == DuelistState.Peace ? DuelistState.Gone : throw new DataException(o.Where + ".duelistGone: he did not make peace");
            w.DuelistBuried = o.Bool("duelistBuried");
            if (w.DuelistBuried && !w.DuelistKilled) throw new DataException(o.Where + ".duelistBuried: nobody killed him");
            int n = 0;
            foreach (object raw in o.List("holders"))
            {
                var p = new JsonObject(raw, o.Where + ".holders[" + n++ + "]");
                string post = p.String("postId");
                var h = new Holding { PersonId = Person(p, "personId"), Nth = p.Int("nth", 0, 1000), Since = p.Int("since", 0, w.Day) };
                if (w.Seclusion.Life(post)?.Heirs != true || w.Holdings.ContainsKey(post) || h.PersonId != (h.Nth == 0 ? post : post + ".heir" + h.Nth)) throw new DataException(p.Where + ".personId: " + h.PersonId + " cannot stand there");
                w.Holdings[post] = h;
                p.Done();
            }
            n = 0;
            int before = 0;
            foreach (object raw in o.List("chronicle"))
            {
                var p = new JsonObject(raw, o.Where + ".chronicle[" + n++ + "]");
                var h = new Happening { Day = p.Int("day", before, w.Day), Kind = p.String("kind"), PersonId = Person(p, "personId"), OtherId = Person(p, "otherId") };
                if (Array.IndexOf(World.HappeningKinds, h.Kind) < 0) throw new DataException(p.Where + ".kind: unknown value " + h.Kind);
                before = h.Day;
                w.Chronicle.Add(h);
                p.Done();
            }
            o.Done();
        }

        static T Word<T>(JsonObject o, string key) where T : struct
        {
            string s = o.String(key);
            return Enum.TryParse(s, out T v) && v.ToString() == s && Enum.IsDefined(typeof(T), v) ? v : throw new DataException(o.Where + "." + key + ": unknown value " + s);
        }

        static void ReadSearch(JsonObject o, World w, HashSet<string> ids)
        {
            w.Place = Word<Place>(o, "place");
            w.HasStrip = o.Bool("strip");
            if (w.OnRiver) throw new DataException(o.Where + ".place: nothing is saved on the river");
            if (w.Place != Place.Landing && w.Duelist == DuelistState.Idle) throw new DataException(o.Where + ".place: nobody would have rowed there");
            foreach (object clue in o.List("clues")) w.Clues.Add(clue as string ?? throw new DataException(o.Where + ".clues: expected text"));
            JsonObject d = o.Object("duelist"), s = o.Object("sister");
            ReadMemories(d, ids, w.TimeMs, w.DuelistMemories);
            d.Done();
            w.Sister = Word<SisterState>(s, "state");
            w.SisterSpot = s.Int("spot", 0, w.Search.Spots.Count - 1);
            w.SisterFlights = s.Int("flights", 0, 1000);
            w.SisterBody.Position = ReadPoint(s, "position", 0, 1000);
            ReadMemories(s, ids, w.TimeMs, w.SisterBody.Memories);
            s.Done();
            o.Done();
        }

        static Dictionary<string, object> CultivationOf(World w)
        {
            if (w.Way == null) return null;
            var grades = new List<object>();
            for (int i = 0; i < (int)w.Realm; i++) grades.Add(w.Grades[i].ToString());
            var seeds = new List<object>();
            for (int i = 0; i < (int)w.Realm; i++) seeds.Add(w.Seeds[i] ?? "");
            var growth = new Dictionary<string, object>();
            foreach (var kv in w.Growth) growth[kv.Key] = kv.Value;
            return new Dictionary<string, object> { ["realm"] = w.Realm.ToString(), ["grades"] = grades, ["circuit"] = w.Circuit.ToString(), ["pill"] = w.HasPill, ["failed"] = w.FailedTrials, ["growth"] = growth, ["seeds"] = seeds, ["scarUntil"] = w.ScarUntil, ["fell"] = w.FellHere };
        }

        static void ReadCultivation(JsonObject o, World w, int schema)
        {
            w.Realm = Word<Realm>(o, "realm");
            w.Circuit = Word<Circuit>(o, "circuit");
            w.HasPill = o.Bool("pill");
            w.FailedTrials = o.Int("failed", 0, 1000000000);
            int n = 0;
            foreach (object item in o.List("grades"))
                w.Grades[n < w.Grades.Length ? n++ : throw new DataException(o.Where + ".grades: too many")] = item is string s && Enum.TryParse(s, out Grade g) && g.ToString() == s && g != Grade.None ? g : throw new DataException(o.Where + ".grades: unknown value " + item);
            if (n != (int)w.Realm) throw new DataException(o.Where + ".grades: do not match the realm");
            if (schema >= 37)
            {
                w.ScarUntil = o.Int("scarUntil", 0, 1000000000);
                w.FellHere = o.Int("fell", 0, w.FailedTrials);
                n = 0;
                foreach (object item in o.List("seeds"))
                {
                    if (n >= (int)w.Realm || !(item is string s) || s != "" && !w.Way.Gates.Gates[n].Seeds.Contains(s)) throw new DataException(o.Where + ".seeds: nothing is built round " + item);
                    w.Seeds[n++] = s == "" ? null : s;
                }
                if (n != (int)w.Realm) throw new DataException(o.Where + ".seeds: do not match the realm");
                JsonObject g = o.Object("growth");
                foreach (string way in GatesDef.Ways) if (g.Has(way)) w.Growth[way] = g.Int(way, 0, World.FullProgress);
                g.Done();
            }
            // Nobody wrote down where it came from before. Whoever has it sat for it.
            else if (w.Progress > 0) w.Growth["sit"] = w.Progress;
            o.Done();
        }

        static Dictionary<string, object> ItemsOf(World w)
        {
            if (w.Goods == null) return null;
            List<object> bag = new List<object>(), spots = new List<object>(), owed = new List<object>(), dropped = new List<object>();
            Dictionary<string, object> One(Item i) => new Dictionary<string, object> { ["id"] = i.Id, ["defId"] = i.Def.Id, ["how"] = i.How, ["fromId"] = i.FromId, ["day"] = i.Day, ["turns"] = i.Turns };
            foreach (Item i in w.Bag) { Dictionary<string, object> o = One(i); o["worn"] = w.IsWorn(i); bag.Add(o); }
            foreach (DroppedThing d in w.Dropped) { Dictionary<string, object> o = One(d.Item); o["place"] = d.Place.ToString(); o["position"] = Point(d.Position); dropped.Add(o); }
            foreach (SpotState s in w.Spots) spots.Add(new Dictionary<string, object> { ["id"] = s.Def.Id, ["coins"] = s.Coins, ["items"] = new List<object>(s.Items) });
            foreach (var kv in w.Owed) owed.Add(new Dictionary<string, object> { ["ownerId"] = kv.Key, ["coins"] = kv.Value });
            return new Dictionary<string, object> { ["made"] = w.ItemsMade, ["hauls"] = w.Hauls, ["stoodDay"] = w.StoodDay, ["bag"] = bag, ["spots"] = spots, ["owed"] = owed, ["given"] = new List<object>(w.Given), ["dropped"] = dropped };
        }

        /// <summary>Places the save has never heard of keep what they start with. A thing there is one of can only be in one place.</summary>
        static void ReadItems(JsonObject o, World w, HashSet<string> ids, int schema)
        {
            const int Many = 1000000000;
            var seen = new HashSet<string>();
            ItemDef Known(string id, string where)
            {
                ItemDef d = w.Goods.Find(id) ?? throw new DataException(where + ": no such item " + id);
                return d.Slot == null && d.Teaches == null || seen.Add(id) ? d : throw new DataException(where + ": " + id + " is in two places");
            }
            Item One(JsonObject p)
            {
                var i = new Item { Id = p.String("id"), Def = Known(p.String("defId"), p.Where), How = p.String("how"), FromId = p.StringOrNull("fromId"), Day = p.Int("day", 0, w.Day), Turns = schema >= 20 ? p.Int("turns", 0, 3) : 0 };
                if (i.Turns > 0 != i.Def.Pill) throw new DataException(p.Where + ".turns: only a pill has them");
                if (!ids.Add(i.Id)) throw new DataException(p.Where + ".id: duplicate " + i.Id);
                if (Array.IndexOf(World.WaysToGet, i.How) < 0) throw new DataException(p.Where + ".how: unknown value " + i.How);
                return i;
            }
            w.ForgetItems();
            w.ItemsMade = o.Int("made", 0, Many);
            w.Hauls = o.Int("hauls", 0, Many);
            w.StoodDay = o.Int("stoodDay", -1, w.Day);
            int n = 0;
            foreach (object raw in o.List("bag"))
            {
                var p = new JsonObject(raw, o.Where + ".bag[" + n++ + "]");
                Item i = One(p);
                w.Bag.Add(i);
                if (p.Bool("worn"))
                {
                    if (!(i.Def.Slot is GearSlot slot) || w.Worn(slot) != null) throw new DataException(p.Where + ".worn: there is no room for it");
                    w.PutOn(i);
                }
                p.Done();
            }
            if (w.Worn(GearSlot.Weapon) == null) throw new DataException(o.Where + ".bag: nothing in hand");
            n = 0;
            foreach (object raw in o.List("spots"))
            {
                var p = new JsonObject(raw, o.Where + ".spots[" + n++ + "]");
                string id = p.String("id");
                SpotState s = w.Spots.Find(x => x.Def.Id == id) ?? throw new DataException(p.Where + ".id: no such place " + id);
                s.Coins = p.Int("coins", 0, Many);
                s.Items.Clear();
                foreach (object item in p.List("items")) s.Items.Add(Known(item as string, p.Where + ".items").Id);
                p.Done();
            }
            n = 0;
            foreach (object raw in o.List("owed"))
            {
                var p = new JsonObject(raw, o.Where + ".owed[" + n++ + "]");
                string owner = p.String("ownerId");
                if (w.SpotOf(owner) == null && !w.CanBeRobbedOnTheRoad(owner) || w.Owed.ContainsKey(owner)) throw new DataException(p.Where + ".ownerId: " + owner + " cannot be owed anything");
                w.Owed[owner] = p.Int("coins", 1, Many);
                p.Done();
            }
            foreach (object raw in o.List("given")) w.Given.Add(raw as string ?? throw new DataException(o.Where + ".given: must hold text"));
            n = 0;
            if (schema >= 32)
                foreach (object raw in o.List("dropped"))
                {
                    var p = new JsonObject(raw, o.Where + ".dropped[" + n++ + "]");
                    string place = p.String("place");
                    w.Dropped.Add(new DroppedThing { Item = One(p), Place = Enum.TryParse(place, out Place at) && at.ToString() == place ? at : throw new DataException(p.Where + ".place: no place " + place), Position = ReadPoint(p, "position", 0, 1000) });
                    p.Done();
                }
            o.Done();
        }

        static Dictionary<string, object> PathsOf(World w)
        {
            if (w.Paths == null) return null;
            var folk = new List<object>();
            foreach (Villager v in w.TempleFolk) folk.Add(new Dictionary<string, object> { ["id"] = v.Def.Id, ["memories"] = Memories(v.Memories) });
            Dictionary<string, object> sect = null;
            if (w.Sect != null)
            {
                var ledger = new List<object>();
                foreach (LedgerEntry e in w.Sect.Ledger) ledger.Add(new Dictionary<string, object> { ["day"] = e.Day, ["kind"] = e.Kind, ["amount"] = e.Amount });
                sect = new Dictionary<string, object>
                {
                    ["id"] = Sect.Id, ["name"] = w.Sect.Name, ["kind"] = w.Sect.KindId, ["reason"] = w.Sect.Reason, ["leaderId"] = w.Sect.LeaderId, ["foundedDay"] = w.Sect.FoundedDay,
                    ["trust"] = w.Sect.Trust, ["periods"] = w.Sect.Periods, ["taught"] = w.Sect.Taught, ["ledger"] = ledger
                };
            }
            return new Dictionary<string, object>
            {
                ["day"] = w.Day, ["coins"] = w.Coins, ["years"] = w.Years, ["progress"] = w.Progress, ["pages"] = w.Pages, ["merit"] = w.Merit, ["watches"] = w.Watches,
                ["disciple"] = w.Disciple, ["trialPassed"] = w.TrialPassed, ["rulesRead"] = w.RulesRead, ["giftTaken"] = w.GiftTaken,
                ["knowsTemple"] = w.KnowsTemple, ["knowsVein"] = w.KnowsVein, ["knowsFounding"] = w.KnowsFounding, ["hasHerLamp"] = w.HasHerLamp, ["herLampGiven"] = w.HerLampGiven,
                ["studentId"] = w.StudentId, ["heard"] = new List<object>(w.Heard), ["people"] = folk, ["sect"] = sect
            };
        }

        static void ReadPaths(JsonObject o, World w, HashSet<string> ids)
        {
            const int Many = 1000000000;
            w.Day = o.Int("day", 0, Many);
            w.Coins = o.Int("coins", 0, Many);
            w.Years = o.Int("years", 1, Many);
            w.Progress = o.Int("progress", 0, World.FullProgress);
            w.Pages = o.Int("pages", 0, World.FullPages);
            w.Merit = o.Int("merit", 0, Many);
            w.Watches = o.Int("watches", 0, Many);
            w.Disciple = o.Bool("disciple"); w.TrialPassed = o.Bool("trialPassed"); w.RulesRead = o.Bool("rulesRead"); w.GiftTaken = o.Bool("giftTaken");
            w.KnowsTemple = o.Bool("knowsTemple"); w.KnowsVein = o.Bool("knowsVein"); w.KnowsFounding = o.Bool("knowsFounding");
            w.HasHerLamp = o.Bool("hasHerLamp"); w.HerLampGiven = o.Bool("herLampGiven");
            string student = o.Has("studentId") ? o.StringOrNull("studentId") : null;
            if (student != null && w.PersonOf(student) == null) throw new DataException(o.Where + ".studentId: nobody is called " + student);
            w.StudentId = student;
            foreach (object item in o.List("heard")) w.Heard.Add(item as string ?? throw new DataException(o.Where + ".heard: must hold text"));
            w.ReadHurts(); // a burnt body holds less, and that is asked for further down
            int n = 0;
            foreach (object item in o.List("people"))
            {
                var p = new JsonObject(item, o.Where + ".people[" + n++ + "]");
                string id = p.String("id");
                ReadMemories(p, ids, w.TimeMs, (w.TempleFolk.Find(v => v.Def.Id == id) ?? new Villager(new VillagerDef { Id = id })).Memories);
                p.Done();
            }
            if (o.IsNull("sect")) o.Ignore("sect");
            else
            {
                JsonObject s = o.Object("sect");
                SameId(s, Sect.Id);
                w.Sect = new Sect
                {
                    Name = s.String("name"), KindId = s.String("kind"), Reason = s.String("reason"), LeaderId = s.String("leaderId"), FoundedDay = s.Int("foundedDay", 0, w.Day),
                    Trust = s.Int("trust", 0, 100), Periods = s.Int("periods", 0, Many), Taught = s.Bool("taught")
                };
                n = 0;
                foreach (object item in s.List("ledger"))
                {
                    var e = new JsonObject(item, s.Where + ".ledger[" + n++ + "]");
                    w.Sect.Ledger.Add(new LedgerEntry { Day = e.Int("day", 0, w.Day), Kind = e.String("kind"), Amount = e.Int("amount", -Many, Many) });
                    e.Done();
                }
                if (w.Sect.Treasury < 0) throw new DataException(s.Where + ".ledger: adds up to less than nothing");
                if (w.Sect.LeaderId != World.PlayerId && w.Sect.LeaderId != student) throw new DataException(s.Where + ".leaderId: " + w.Sect.LeaderId + " does not belong to it");
                s.Done();
            }
            if (w.Disciple && w.LeadsSect) throw new DataException(o.Where + ": a disciple of one house and the head of another");
            w.PlaceStudent();
            o.Done();
        }

        static List<object> Memories(List<NpcMemory> all)
        {
            var list = new List<object>();
            foreach (NpcMemory m in all)
                list.Add(new Dictionary<string, object>
                {
                    ["id"] = m.Id, ["kind"] = m.Kind, ["subjectId"] = m.SubjectId, ["objectId"] = m.ObjectId,
                    ["source"] = m.Source, ["timeMs"] = m.TimeMs, ["position"] = Point(m.Position)
                });
            return list;
        }

        static void ReadMemories(JsonObject owner, HashSet<string> ids, long now, List<NpcMemory> into)
        {
            int n = 0;
            foreach (object item in owner.List("memories"))
            {
                var o = new JsonObject(item, owner.Where + ".memories[" + n++ + "]");
                var map = (Dictionary<string, object>)item;
                var m = new NpcMemory
                {
                    Id = o.String("id"), Kind = o.String("kind"), SubjectId = TextOrNull(o, map, "subjectId"), ObjectId = TextOrNull(o, map, "objectId"),
                    Source = o.String("source"), TimeMs = o.Long("timeMs", 0, now), Position = ReadPoint(o, "position", 0, 1000)
                };
                o.Done();
                if (!ids.Add(m.Id)) throw new DataException(o.Where + ".id: duplicate " + m.Id);
                into.Add(m);
            }
        }

        static Vec2 ReadPoint(JsonObject parent, string key, float min, float max)
        {
            JsonObject o = parent.Object(key);
            var v = new Vec2(o.Float("x", min, max), o.Float("y", min, max));
            o.Done();
            return v;
        }

        /// <summary>Checked but never re-normalised: that would change the last digit and the save would no longer read back the same.</summary>
        static Vec2 ReadDirection(JsonObject parent, string key)
        {
            Vec2 v = ReadPoint(parent, key, -1.001f, 1.001f);
            if (Math.Abs(v.Length - 1) > 0.001f) throw new DataException(parent.Where + "." + key + ": is not a direction");
            return v;
        }

        static string TextOrNull(JsonObject o, Dictionary<string, object> raw, string key)
        {
            if (!raw.TryGetValue(key, out object v) || v != null) return o.String(key);
            o.Ignore(key);
            return null;
        }

        static void SameId(JsonObject o, string expected)
        {
            string id = o.String("id");
            if (id != expected) throw new DataException(o.Where + ".id: expected " + expected + ", found " + id);
        }

        public static GameSession Read(string json, CombatTuning tuning, AbilityDef skill, FolkCatalog people = null, NameCatalog words = null)
        {
            var raw = Json.Parse(json) as Dictionary<string, object>;
            var root = new JsonObject(raw, "save");
            int schema = root.Int("schema", 1, int.MaxValue);
            if (schema > Schema) throw new NewerSaveException("save.schema: " + schema + " is newer than " + Schema);
            root.String("content");

            var w = new World(tuning, skill) { TimeMs = root.Long("timeMs", 0, MaxTime) };
            JsonObject p = root.Object("player");
            SameId(p, World.PlayerId);
            w.PlayerPos = ReadPoint(p, "position", 0, 1000);
            w.PlayerFacing = ReadDirection(p, "facing");
            int hp = p.Int("hp", 1, int.MaxValue);
            int qi = p.Int("qiMilli", 0, int.MaxValue);
            w.QiRegenFromMs = p.Long("qiRegenFromMs", 0, MaxTime);
            w.DashReadyMs = p.Long("dashReadyMs", 0, MaxTime);
            w.SkillReadyMs = p.Long("skillReadyMs", 0, MaxTime);
            var ids = new HashSet<string>();
            int n = 0;
            foreach (object item in p.List("wounds"))
            {
                var o = new JsonObject(item, "save.player.wounds[" + n++ + "]");
                var x = new Wound { Id = o.String("id"), Cause = o.String("cause"), TimeMs = o.Long("timeMs", 0, w.TimeMs), Damage = o.Int("damage", 0, int.MaxValue) };
                o.Done();
                if (!ids.Add(x.Id)) throw new DataException(o.Where + ".id: duplicate " + x.Id);
                w.Wounds.Add(x);
            }
            p.Done();

            JsonObject d = root.Object("duelist");
            SameId(d, World.DuelistId);
            w.DuelistPos = ReadPoint(d, "position", 0, 1000);
            w.DuelistFacing = ReadDirection(d, "facing");
            bool dead = d.Bool("dead");
            w.DuelistHp = d.Int("hp", dead ? 0 : 1, dead ? 0 : tuning.DuelistMaxHp);
            bool peace = d.Bool("peace");
            if (dead && peace) throw new DataException("save.duelist: dead and at peace at once");
            w.Duelist = dead ? DuelistState.Dead : peace ? DuelistState.Peace : DuelistState.Idle;
            w.DuelistBetrayed = d.Bool("betrayed");
            w.DuelistWarned = schema >= 2 && d.Bool("warned");
            w.LampLit = root.Bool("lampLit");
            d.Done();

            JsonObject f = root.Object("ferryman");
            SameId(f, World.FerrymanId);
            ReadMemories(f, ids, w.TimeMs, w.FerrymanMemories);
            f.Done();

            if (people != null) w.Settle(people);
            NameBook names = null;
            if (schema >= 3)
            {
                n = 0;
                foreach (object item in root.List("villagers"))
                {
                    var o = new JsonObject(item, "save.villagers[" + n++ + "]");
                    string id = o.String("id");
                    Villager v = w.Villagers.Find(x => x.Def.Id == id) ?? new Villager(new VillagerDef { Id = id }); // moved away in this version: checked, then left out
                    v.Position = ReadPoint(o, "position", 0, 1000);
                    ReadMemories(o, ids, w.TimeMs, v.Memories);
                    o.Done();
                }
                if (raw.TryGetValue("names", out object book) && book != null && words != null) { names = NameBook.Read(book, words); people?.MoveIn(names); }
                root.Ignore("names");
            }
            if (schema >= 4)
            {
                if (w.Search != null && raw.TryGetValue("search", out object found) && found != null) ReadSearch(root.Object("search"), w, ids);
                else root.Ignore("search");
            }
            w.Seed = names?.WorldSeed ?? "";
            if (schema >= 5)
            {
                if (w.Paths != null && raw.TryGetValue("paths", out object way) && way != null) ReadPaths(root.Object("paths"), w, ids);
                else root.Ignore("paths");
            }
            if (schema >= 6)
            {
                string origin = TextOrNull(root, raw, "origin");
                if (origin != null && w.Opening != null) w.RestoreOrigin(origin);
            }
            if (schema >= 7)
            {
                if (w.Way != null && raw.TryGetValue("cultivation", out object grown) && grown != null) ReadCultivation(root.Object("cultivation"), w, schema);
                else root.Ignore("cultivation");
            }
            if (schema >= 10 && w.Goods != null && raw.TryGetValue("items", out object things) && things != null) ReadItems(root.Object("items"), w, ids, schema);
            else { if (schema >= 10) root.Ignore("items"); w.CatchUp(); }
            if (schema >= 11)
            {
                if (w.Arts != null && raw.TryGetValue("arts", out object learned) && learned != null) ReadArts(root.List("arts"), w);
                else root.Ignore("arts");
            }
            if (schema >= 12)
            {
                if (w.Wilds != null && raw.TryGetValue("wilds", out object woods) && woods != null) ReadWilds(root.Object("wilds"), w, ids, schema);
                else root.Ignore("wilds");
            }
            if (schema >= 14)
            {
                if (w.Seclusion != null && raw.TryGetValue("seclusion", out object shut) && shut != null) ReadSeclusion(root.Object("seclusion"), w, names);
                else root.Ignore("seclusion");
            }
            w.PlayerHp = hp; // only now is it known how much this body can hold
            w.QiMilli = qi;
            SkillBar bar = schema >= 8 ? SkillBar.Read(root.Object("bar")) : new SkillBar(); // an older save gets every known skill in its usual place
            if (w.PlayerHp > w.MaxHp || w.QiMilli > w.MaxQi * 1000) throw new DataException("save.player: more health or qi than this realm holds");
            if (w.Place == Place.Temple && !w.KnowsTemple || w.Place == Place.Reeds && !w.HasStrip && !w.KnowsVein || w.InWilds && (w.Wilds == null || w.Sister == SisterState.Following) || w.Place == Place.Cave && !w.CaveOpen) throw new DataException("save.search.place: nobody would have rowed there");

            if (raw.TryGetValue("lastFight", out object fight) && fight != null)
            {
                JsonObject o = root.Object("lastFight");
                w.LastFight = new FightResult { Outcome = o.String("outcome"), TimeMs = o.Long("timeMs", 0, w.TimeMs), HitsTaken = o.Int("hitsTaken", 0, int.MaxValue) };
                o.Done();
            }
            w.MeetBeast(true); // what lives here is where it always is
            JsonObject a = root.Object("appearance");
            var look = new AppearanceRecipe { OuterId = a.String("outerId"), HairId = a.String("hairId"), ReturningWindSkinId = a.String("returningWindSkinId") };
            if (schema >= 9) { look.SexId = a.String("sexId"); look.FaceId = a.String("faceId"); look.SkinId = a.String("skinId"); look.BuildId = a.String("buildId"); } // an older save keeps the one body there was
            if (schema >= 19) { look.CoversRobe = a.Bool("coversRobe"); look.HidesHead = a.Bool("hidesHead"); }
            a.Done();
            if (fight == null) root.Ignore("lastFight");
            root.Done();
            return new GameSession { World = w, Appearance = look, Bar = bar, Names = names };
        }
    }

    public sealed class LoadResult
    {
        public GameSession Session;
        public bool FromBackup;
        public string Problem;
    }

    /// <summary>One slot, one backup. The previous good file survives every failed write.</summary>
    public sealed class SaveStore
    {
        readonly CombatTuning tuning;
        readonly AbilityDef skill;
        readonly FolkCatalog people;
        readonly NameCatalog words;
        public string MainPath { get; }
        public string BackupPath => MainPath + ".bak";
        public string TempPath => MainPath + ".tmp";

        public SaveStore(string mainPath, CombatTuning tuning, AbilityDef skill, FolkCatalog people = null, NameCatalog words = null)
        {
            MainPath = mainPath;
            this.tuning = tuning;
            this.skill = skill;
            this.people = people;
            this.words = words;
        }

        GameSession ReadFile(string path) => SaveCodec.Read(File.ReadAllText(path, Encoding.UTF8), tuning, skill, people, words);

        /// <summary>A save the player asks for is read back before it takes the old one's place. One the game writes by itself skips that, so that nothing stutters.</summary>
        public void Save(GameSession session, bool careful = true)
        {
            string text = SaveCodec.Write(session);
            bool mainIsGood = false;
            if (File.Exists(MainPath) && !careful) mainIsGood = true;
            else if (File.Exists(MainPath))
            {
                try { ReadFile(MainPath); mainIsGood = true; }
                catch (DataException) { /* damaged main file: do not let it replace the good backup */ }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(MainPath)));
            byte[] bytes = new UTF8Encoding(false).GetBytes(text);
            using (var fs = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(true);
            }
            if (careful && SaveCodec.Write(ReadFile(TempPath)) != text) throw new IOException("The new save did not read back the same");

            if (!File.Exists(MainPath)) File.Move(TempPath, MainPath);
            else File.Replace(TempPath, MainPath, mainIsGood ? BackupPath : null);
        }

        /// <summary>Returns null when there is no save. A newer save throws instead of falling back to an older one.</summary>
        public LoadResult Load()
        {
            string problem = null;
            if (File.Exists(MainPath))
            {
                try { return new LoadResult { Session = ReadFile(MainPath) }; }
                catch (Exception e) when (e is DataException || e is IOException) { problem = e.Message; }
            }
            if (File.Exists(BackupPath))
                return new LoadResult { Session = ReadFile(BackupPath), FromBackup = true, Problem = problem ?? "main save is missing" };
            if (problem != null) throw new DataException(problem);
            return null;
        }
    }
}
