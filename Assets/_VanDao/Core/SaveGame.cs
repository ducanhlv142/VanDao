using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace VanDao.Core
{
    /// <summary>Everything one save slot holds. Appearance sits beside the world, never inside it.</summary>
    public sealed class GameSession
    {
        public World World;
        public AppearanceRecipe Appearance = new AppearanceRecipe();
        /// <summary>Who is called what, and who knows it. Null in saves from before the landing had people.</summary>
        public NameBook Names;
    }

    public sealed class NewerSaveException : Exception
    {
        public NewerSaveException(string message) : base(message) { }
    }

    public static class SaveCodec
    {
        public const int Schema = 4; // 2 added duelist.warned, 3 added villagers and names, 4 added search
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
                    ["id"] = World.DuelistId, ["position"] = Point(w.DuelistPos), ["facing"] = Point(w.DuelistFacing), ["hp"] = w.DuelistHp, ["dead"] = !w.DuelistAlive,
                    ["peace"] = w.Duelist == DuelistState.Peace, ["betrayed"] = w.DuelistBetrayed, ["warned"] = w.DuelistWarned
                },
                ["lampLit"] = w.LampLit,
                ["ferryman"] = new Dictionary<string, object> { ["id"] = World.FerrymanId, ["memories"] = Memories(w.FerrymanMemories) },
                ["villagers"] = folk,
                ["names"] = s.Names?.Write(),
                ["search"] = SearchOf(w),
                ["lastFight"] = w.LastFight == null ? null : new Dictionary<string, object>
                {
                    ["outcome"] = w.LastFight.Outcome, ["timeMs"] = w.LastFight.TimeMs, ["hitsTaken"] = w.LastFight.HitsTaken
                },
                ["appearance"] = new Dictionary<string, object>
                {
                    ["outerId"] = s.Appearance.OuterId, ["hairId"] = s.Appearance.HairId, ["returningWindSkinId"] = s.Appearance.ReturningWindSkinId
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

        static T Word<T>(JsonObject o, string key) where T : struct
        {
            string s = o.String(key);
            return Enum.TryParse(s, out T v) && v.ToString() == s && Enum.IsDefined(typeof(T), v) ? v : throw new DataException(o.Where + "." + key + ": unknown value " + s);
        }

        static void ReadSearch(JsonObject o, World w, HashSet<string> ids)
        {
            w.Place = Word<Place>(o, "place");
            w.HasStrip = o.Bool("strip");
            if (w.Place == Place.Reeds && (!w.HasStrip || w.Duelist == DuelistState.Idle)) throw new DataException(o.Where + ".place: nobody would have rowed there");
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
            w.PlayerHp = p.Int("hp", 1, tuning.PlayerMaxHp);
            w.QiMilli = p.Int("qiMilli", 0, tuning.MaxQi * 1000);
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

            if (raw.TryGetValue("lastFight", out object fight) && fight != null)
            {
                JsonObject o = root.Object("lastFight");
                w.LastFight = new FightResult { Outcome = o.String("outcome"), TimeMs = o.Long("timeMs", 0, w.TimeMs), HitsTaken = o.Int("hitsTaken", 0, int.MaxValue) };
                o.Done();
            }
            JsonObject a = root.Object("appearance");
            var look = new AppearanceRecipe { OuterId = a.String("outerId"), HairId = a.String("hairId"), ReturningWindSkinId = a.String("returningWindSkinId") };
            a.Done();
            if (fight == null) root.Ignore("lastFight");
            root.Done();
            return new GameSession { World = w, Appearance = look, Names = names };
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

        public void Save(GameSession session)
        {
            string text = SaveCodec.Write(session);
            bool mainIsGood = false;
            if (File.Exists(MainPath))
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
            if (SaveCodec.Write(ReadFile(TempPath)) != text) throw new IOException("The new save did not read back the same");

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
