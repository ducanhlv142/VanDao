using System.Collections.Generic;
using System.Linq;

namespace VanDao.Core
{
    /// <summary>Someone with a trade and a place to be. Holds no fighting numbers: nothing here can hurt or be hurt yet.</summary>
    public sealed class VillagerDef
    {
        public string Id, Trade, RegionId;
        public Gender Gender;
        public Vec2 Work, Shelter;
        public float Sight, Hearing, Speed;
        /// <summary>Kinds of memory after which this person will not give a name to the player.</summary>
        public readonly List<string> KeepsNameAfter = new List<string>();
    }

    public sealed class Villager
    {
        public readonly VillagerDef Def;
        public Vec2 Position { get; internal set; }
        public Vec2 Facing { get; internal set; } = new Vec2(0, -1);
        public bool Moving { get; internal set; }
        public bool AtWork => !Moving && Vec2.Distance(Position, Def.Work) < 0.05f;
        public readonly List<NpcMemory> Memories = new List<NpcMemory>();
        public Villager(VillagerDef def) { Def = def; Position = def.Work; }
    }

    /// <summary>Who lives around the landing, and which of them the author has named.</summary>
    public sealed class FolkCatalog
    {
        public string GroupId;
        public SearchDef Search;
        public PathsDef Paths;
        public OpeningDef Opening;
        public CultivationDef Way;
        public WildsDef Wilds;
        public SeclusionDef Seclusion;
        /// <summary>Things to find, or null in a world without any. Read after the people, because things belong to them.</summary>
        public ItemCatalog Goods;
        public ArtCatalog Arts;
        public readonly List<VillagerDef> Villagers = new List<VillagerDef>();
        readonly List<(NameRequest who, string surname, string given)> authored = new List<(NameRequest, string, string)>();
        readonly List<NameRequest> kin = new List<NameRequest>();

        public static FolkCatalog Parse(string json, CombatTuning tuning, NameCatalog words)
        {
            var cat = new FolkCatalog();
            var ids = new HashSet<string>();
            var root = new JsonObject(Json.Parse(json), "folk");
            root.Int("version", 1, 1);
            cat.GroupId = root.String("groupId");

            string NewId(JsonObject o) { string id = o.String("id"); return ids.Add(id) ? id : throw new DataException(o.Where + ".id: duplicate " + id); }
            string Region(JsonObject o) => words.Region(o.String("regionId")).Id;
            Gender Sex(JsonObject o)
            {
                string s = o.String("gender");
                return s == "m" ? Gender.Male : s == "f" ? Gender.Female : throw new DataException(o.Where + ".gender: expected m or f");
            }
            Vec2 Spot(JsonObject o, string key)
            {
                JsonObject p = o.Object(key);
                var v = new Vec2(p.Float("x", 0.3f, tuning.Width - 0.3f), p.Float("y", 0.3f, tuning.WaterEdgeY - 0.3f));
                p.Done();
                return v;
            }

            int n = 0;
            foreach (object raw in root.List("authored"))
            {
                var o = new JsonObject(raw, "folk.authored[" + n++ + "]");
                cat.authored.Add((new NameRequest { PersonId = NewId(o), RegionId = Region(o), FamilyId = o.String("familyId"), GroupId = cat.GroupId }, o.String("surname"), o.String("given")));
                o.Done();
            }
            n = 0;
            foreach (object raw in root.List("kin"))
            {
                var o = new JsonObject(raw, "folk.kin[" + n++ + "]");
                cat.kin.Add(new NameRequest { PersonId = NewId(o), RegionId = Region(o), FamilyId = o.String("familyId"), GroupId = cat.GroupId, Gender = Sex(o), Generation = o.Int("generation", -100, 100) });
                o.Done();
            }
            VillagerDef Person(JsonObject o)
            {
                var v = new VillagerDef
                {
                    Id = cat.authored.Exists(a => a.who.PersonId == o.String("id")) || cat.kin.Exists(k => k.PersonId == o.String("id")) ? o.String("id") : NewId(o), Trade = o.String("trade"), RegionId = Region(o), Gender = Sex(o), Work = Spot(o, "work"), Shelter = Spot(o, "shelter"),
                    Sight = o.Float("sightRange", 0, 100), Hearing = o.Float("hearingRange", 0, 100), Speed = o.Float("speed", 0.1f, 10)
                };
                foreach (object kind in o.List("keepsNameAfter"))
                    v.KeepsNameAfter.Add(System.Array.IndexOf(TalkLines.Kinds, kind as string) >= 0 ? (string)kind : throw new DataException(o.Where + ".keepsNameAfter: unknown memory " + kind));
                foreach (Column c in tuning.Columns) // they walk a straight line between the two
                    if (Geometry.DistancePointSegment(c.Position, v.Work, v.Shelter) < c.Radius + 0.3f) throw new DataException(o.Where + ": a column stands between work and shelter");
                o.Done();
                return v;
            }
            n = 0;
            foreach (object raw in root.List("villagers")) cat.Villagers.Add(Person(new JsonObject(raw, "folk.villagers[" + n++ + "]")));
            cat.Search = SearchDef.Parse(root.Object("search"), tuning, Person);
            if (cat.Search.Sister.Id != World.SisterId) throw new DataException("folk.search.sister.id: expected " + World.SisterId);
            cat.Paths = PathsDef.Parse(root.Object("paths"), tuning, Person);
            cat.Way = CultivationDef.Parse(root.Object("cultivation"), tuning);
            cat.Opening = OpeningDef.Parse(root.Object("opening"), tuning, id => cat.Villagers.Exists(v => v.Id == id), id => cat.authored.Exists(a => a.who.PersonId == id));
            cat.Wilds = WildsDef.Parse(root.Object("wilds"), tuning, Person);
            if (cat.Wilds.LandingGate.X > cat.Opening.Dock.Width - 0.3f) throw new DataException("folk.wilds.landingGate: past the end of the dock");
            cat.Seclusion = SeclusionDef.Parse(root.Object("seclusion"), words, id => id == World.FerrymanId || id == World.DuelistId || id == World.SisterId || cat.Villagers.Concat(cat.Paths.People).Concat(cat.Wilds.People).Any(v => v.Id == id));
            root.Done();
            return cat;
        }

        /// <summary>Names everybody here once for this world. Kin share a generation word, so a name can lead to a brother or sister.</summary>
        public NameBook NewBook(string worldSeed, NameCatalog words)
        {
            var book = new NameBook(worldSeed, words);
            foreach (var a in authored) book.Reserve(a.who, a.surname, a.given);
            foreach (NameRequest q in kin) book.Found(q.FamilyId, q.RegionId, NameStyle.Generation);
            book.Generate(kin);
            MoveIn(book);
            return book;
        }

        /// <summary>Names whoever the book has not met: everybody in a new world, or people who arrived after an old save was made.</summary>
        public void MoveIn(NameBook book)
        {
            foreach (var a in authored) if (!book.Has(a.who.PersonId)) book.Reserve(a.who, a.surname, a.given);
            void Name(List<VillagerDef> people)
            {
                var rest = new List<NameRequest>();
                foreach (VillagerDef v in people) if (!book.Has(v.Id)) rest.Add(new NameRequest { PersonId = v.Id, RegionId = v.RegionId, GroupId = GroupId, Gender = v.Gender });
                book.Generate(rest);
            }
            Name(Villagers);
            Name(Paths.People); // after the landing, so nobody there is called something else because of them
            Name(Wilds.People);
        }
    }

    public static class TalkLines
    {
        /// <summary>Everything a witness can remember about a fight, the worst first: it outweighs the rest.</summary>
        public static readonly string[] Kinds = { "saw_struck_unready", "saw_kill", "saw_flight", "saw_peace", "heard_fight" };

        /// <summary>Picks a line from the speaker's own memories only. The world state is deliberately not a parameter.</summary>
        public static string Key(string speaker, IReadOnlyList<NpcMemory> memories)
        {
            foreach (string kind in Kinds)
                foreach (NpcMemory m in memories)
                    if (m.Kind == kind && (m.Source == "heard" || m.SubjectId == World.PlayerId)) return "talk." + speaker + "." + kind;
            return "talk." + speaker + ".waiting";
        }
    }
}
