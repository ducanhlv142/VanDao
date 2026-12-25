using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    const string BenTro = "region.ben_tro", VanTan = "region.van_tan", CuuDo = "region.cuu_do";
    static string NameJson => File.ReadAllText(Path.Combine(dataDir, "names.p1.json"));
    static NameCatalog Words() => NameCatalog.Parse(NameJson);

    static NameRequest Person(string id, string region = BenTro, string family = null, int generation = 0, Gender gender = Gender.Male, string group = "ben_tro", string surnameFrom = null) =>
        new NameRequest { PersonId = id, RegionId = region, FamilyId = family, Generation = generation, Gender = gender, GroupId = group, SurnameFamilyId = surnameFrom };

    /// <summary>A village of 200: families of three generations plus people passing through.</summary>
    static List<NameRequest> Village(string group)
    {
        var all = new List<NameRequest>();
        for (int i = 0; i < 200; i++)
        {
            string region = i % 10 < 6 ? BenTro : i % 10 < 8 ? VanTan : CuuDo;
            string family = i % 10 == 9 ? null : "family." + group + "." + region + "." + i / 40;
            all.Add(Person("npc." + group + "." + i.ToString("000"), region, family, family == null ? 0 : i / 3 % 3, i % 2 == 0 ? Gender.Male : Gender.Female, group));
        }
        return all;
    }

    static NameBook Named(string seed, IEnumerable<NameRequest> people) { var b = new NameBook(seed, Words()); b.Generate(people); return b; }
    static string Listing(NameBook b) => string.Join("\n", b.People.Select(p => p.PersonId + " " + p.BirthName));

    static void NamesStable()
    {
        List<NameRequest> village = Village("ben_tro");
        string first = Listing(Named("s1", village));
        Equal(first, Listing(Named("s1", village)), "second run");
        var rng = new Random(7);
        Equal(first, Listing(Named("s1", village.OrderBy(x => rng.Next()).ToList())), "shuffled");
        Check(first != Listing(Named("s2", village)), "another world has the same people");
        // Someone new in another village moves nobody here.
        var more = village.Concat(new[] { Person("npc.a_stranger", VanTan, null, 0, Gender.Female, "elsewhere") });
        Equal(first, string.Join("\n", Listing(Named("s1", more)).Split('\n').Where(l => !l.StartsWith("npc.a_stranger"))), "after adding someone elsewhere");
    }

    static void NamesTenSeeds()
    {
        NameCatalog cat = Words();
        Check(cat.Avoids("Dư Thừa Chí") && cat.Avoids("tô hoài nam") && !cat.Avoids("Dư Chí"), "avoid list");
        var regionOf = Village("ben_tro").ToDictionary(q => q.PersonId, q => q.RegionId);
        var surnames = new Dictionary<string, int>();
        int families = 0, repeats = 0, single = 0;
        var allNames = new HashSet<string>();
        for (int seed = 0; seed < 10; seed++)
        {
            NameBook b = Named("seed-" + seed, Village("ben_tro"));
            var seen = new HashSet<string>();
            foreach (PersonNames p in b.People)
            {
                if (!seen.Add(NameText.Key(p.BirthName))) repeats++;
                allNames.Add(p.BirthName);
                if (NameText.Syllables(p.Given).Length == 1) single++;
                Equal(NameText.Clean(p.BirthName), p.BirthName, "spelling");
                Check(!cat.Avoids(p.BirthName), "on the avoid list: " + p.BirthName);
                Check(!NameText.ShareSyllable(p.Surname, p.Given), "repeats itself: " + p.BirthName);
                Check(cat.Region(regionOf[p.PersonId]).Surnames.Contains(p.Surname), p.BirthName + " is not from " + regionOf[p.PersonId]);
                Check(!p.BirthName.Any(c => char.IsDigit(c)), "number in a name: " + p.BirthName);
            }
            foreach (var f in b.People.Where(p => p.FamilyId != "").GroupBy(p => p.FamilyId))
            {
                Equal(1, f.Select(p => p.Surname).Distinct().Count(), "one surname in " + f.Key);
                surnames[f.First().Surname] = surnames.TryGetValue(f.First().Surname, out int n) ? n + 1 : 1;
                families++;
            }
        }
        Equal(0, repeats, "same full name twice in one village");
        Check(surnames.Count >= 12, "only " + surnames.Count + " surnames in " + families + " families");
        Check(single > 300 && single < 1500, "single-syllable names: " + single + " of 2000");
        Console.WriteLine("      (2000 người, " + allNames.Count + " tên khác nhau, " + single + " tên một âm, " + surnames.Count + " họ trong " + families + " nhà)");
    }

    /// <summary>First family from this region that keeps generation words in this world.</summary>
    static string FamilyWithWords(string seed)
    {
        for (int i = 0; ; i++)
        {
            NameBook b = Named(seed, new[] { Person("a", CuuDo, "f" + i), Person("b", CuuDo, "f" + i), Person("c", CuuDo, "f" + i) });
            string[] first = b.People.Select(p => p.Given.Split(' ')[0]).Distinct().ToArray();
            if (first.Length == 1 && b.People.All(p => p.Given.Contains(" "))) return "f" + i;
        }
    }

    static void NamesFamily()
    {
        string f = FamilyWithWords("s");
        var people = new List<NameRequest>();
        for (int g = 0; g < 5; g++) for (int i = 0; i < 4; i++) people.Add(Person("g" + g + "." + i, CuuDo, f, g, i % 2 == 0 ? Gender.Male : Gender.Female));
        NameBook b = Named("s", people);
        var words = new List<string>();
        for (int g = 0; g < 5; g++)
        {
            List<string> given = b.People.Where(p => p.Generation == g).Select(p => p.Given).ToList();
            Equal(4, given.Distinct().Count(), "siblings with one name: " + string.Join(", ", given));
            Check(given.Count(x => x.Split(' ')[0] == given[0].Split(' ')[0]) >= 3, "no shared word: " + string.Join(", ", given));
            words.Add(given.GroupBy(x => x.Split(' ')[0]).OrderByDescending(x => x.Count()).First().Key);
        }
        Equal(5, words.Distinct().Count(), "words of five generations: " + string.Join(", ", words));
        foreach (PersonNames child in b.People) foreach (PersonNames elder in b.People)
            if (elder.Generation < child.Generation && child.Generation - elder.Generation <= 3)
                Check(!NameText.ShareSyllable(child.Given, elder.Given), child.BirthName + " carries a syllable of " + elder.BirthName);
        // A brother born after the family was written down still gets the same word.
        PersonNames late = b.Generate(Person("g2.late", CuuDo, f, 2));
        Equal(words[2], late.Given.Split(' ')[0], "late brother " + late.BirthName);
        // Milk names differ inside the house, and the grown-up name stays what it was.
        var milk = b.People.Where(p => p.Generation == 2).Select(p => p.PersonId).ToList().Select(id => b.GiveMilkName(id, CuuDo, Gender.Male)).ToList();
        Equal(milk.Count, milk.Distinct().Count(), "milk names " + string.Join(", ", milk));
        Equal(late.Surname + " " + late.Given, late.BirthName, "birth name after a milk name");
    }

    static void NamesAdopted()
    {
        var b = new NameBook("s", Words());
        b.Reserve(Person("father", CuuDo, "family.md"), "Mộ Dung", "Kính");
        b.Reserve(Person("mother", BenTro, "family.luc"), "Lục", "Uyển");
        PersonNames own = b.Generate(Person("child", CuuDo, "family.md", 1));
        PersonNames taken = b.Generate(Person("adopted", CuuDo, "family.md", 1, Gender.Male, "ben_tro", "family.luc"));
        Equal("Mộ Dung", own.Surname, "two-syllable surname");
        Equal("Mộ Dung " + own.Given, own.BirthName, "full name");
        Equal("Lục", taken.Surname, "kept surname");
        Equal("family.md", taken.FamilyId, "family of the adopted child");
        Check(!NameText.ShareSyllable(taken.Given, "Kính"), "adopted child ignores the taboo of the house");
    }

    static void NamesReserved()
    {
        foreach (string seed in new[] { "a", "b", "c", "d", "e" })
        {
            var b = new NameBook(seed, Words());
            foreach (var (id, surname, given) in new[] { (World.FerrymanId, "Lục", "Nghi"), ("npc.diep_tao", "Diệp", "Tảo"), ("npc.ta_nghiem", "Tạ", "Nghiêm") })
                b.Reserve(Person(id, BenTro, "family." + id), surname, given);
            b.Generate(Village("ben_tro"));
            Equal("Lục Nghi", b.Of(World.FerrymanId).BirthName, "author's name");
            foreach (string name in new[] { "Lục Nghi", "Diệp Tảo", "Tạ Nghiêm" }) Equal(1, b.People.Count(p => p.BirthName == name), name);
            // Her younger sibling belongs to her house.
            PersonNames kin = b.Generate(Person("npc.luc_nghi.sibling", BenTro, "family." + World.FerrymanId));
            Equal("Lục", kin.Surname, "sibling");
        }
    }

    static void NamesSaved()
    {
        NameBook b = Named("s", Village("ben_tro"));
        b.GiveDharmaName("npc.ben_tro.007", "temple.tinh_uyen", 3, 400);
        b.Add("npc.ben_tro.008", NameKind.Nickname, "Kiếm Một Tay", 500, "event.duel_at_the_bridge");
        b.Learn("char.player", "npc.ben_tro.008", NameKind.Nickname, "Kiếm Một Tay", "tavern", 501);
        string text = Json.Write(b.Write()), before = Listing(b);
        Equal(text, Json.Write(NameBook.Read(Json.Parse(text), Words()).Write()), "written, read and written again");

        // The next version of the game has a longer word list, in another order.
        var bigger = (Dictionary<string, object>)Json.Parse(NameJson);
        bigger["version"] = 2.0;
        foreach (object r in (List<object>)bigger["regions"]) ((List<object>)((Dictionary<string, object>)r)["surnames"]).Insert(0, new Dictionary<string, object> { ["text"] = "Đinh", ["weight"] = 50.0 });
        ((List<object>)bigger["generations"]).Reverse();
        ((List<object>)bigger["singles"]).Insert(0, new Dictionary<string, object> { ["text"] = "Đoan", ["for"] = "any" });
        NameBook later = NameBook.Read(Json.Parse(text), NameCatalog.Parse(Json.Write(bigger)));
        Equal(before, Listing(later), "somebody was renamed by an update");
        foreach (var family in b.People.Where(p => p.FamilyId != "").GroupBy(p => p.FamilyId).Take(12))
        {
            string region = Village("ben_tro").First(q => q.FamilyId == family.Key).RegionId;
            PersonNames baby = later.Generate(Person(family.Key + ".baby", region, family.Key, 3));
            Equal(family.First().Surname, baby.Surname, "surname of a child born after the update");
        }
        Equal(later.People.Count(), later.People.Select(p => NameText.Key(p.BirthName)).Distinct().Count(), "names after the update");
        Equal("Kiếm Một Tay", later.CallBy("char.player", "npc.ben_tro.008", "người lạ"), "what the player had heard");
        Throws<DataException>(() => NameBook.Read(Json.Parse(text.Replace("\"observerId\": \"char.player\",\n      \"subjectId\": \"npc.ben_tro.008\"", "\"observerId\": \"char.player\",\n      \"subjectId\": \"npc.nobody\"")), Words()), "knowledge about nobody");
    }

    static void NamesExhausted()
    {
        var b = new NameBook("s", Words());
        b.Reserve(Person("elder", BenTro, "family.small"), "Lục", "Kính");
        var crowd = Enumerable.Range(0, 400).Select(i => Person("kid." + i.ToString("000"), BenTro, "family.small", 1)).ToList();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        b.Generate(crowd);
        Check(clock.ElapsedMilliseconds < 4000, "took " + clock.ElapsedMilliseconds + " ms");
        int distinct = b.People.Select(p => p.BirthName).Distinct().Count();
        Check(distinct > 40 && distinct < 401, "distinct names " + distinct);
        Equal(401, b.People.Select(p => p.PersonId).Distinct().Count(), "people");
        Check(b.People.All(p => p.Surname == "Lục" && !p.BirthName.Any(char.IsDigit)), "a number or a stranger's surname");
        // Two people with one name stay two people.
        var twins = b.People.GroupBy(p => p.BirthName).First(g => g.Count() > 1).ToList();
        b.Add(twins[0].PersonId, NameKind.Honorific, "Lục trưởng lão", 10, "office.elder");
        Equal("Lục trưởng lão", b.InJournal(twins[0].PersonId, 11), "the one with the office");
        Equal(twins[1].BirthName, b.InJournal(twins[1].PersonId, 11), "the namesake");
    }

    static void NamesOverTime()
    {
        var b = new NameBook("s", Words());
        b.Reserve(Person("npc.x", BenTro, "family.luc"), "Lục", "Hoài Cẩn");
        b.Add("npc.x", NameKind.DaoTitle, "Quy Chu tán nhân", 100, "chose it at the ferry");
        b.Learn("npc.friend", "npc.x", NameKind.DaoTitle, "Quy Chu tán nhân", "npc.x", 100);
        b.Add("npc.x", NameKind.DaoTitle, "Tĩnh Xuyên chân nhân", 36500, "ordained");
        Equal("Lục Hoài Cẩn", b.InJournal("npc.x", 50), "before any title");
        Equal("Quy Chu tán nhân", b.InJournal("npc.x", 36499), "old journal");
        Equal("Tĩnh Xuyên chân nhân", b.InJournal("npc.x", 36500), "new journal");
        Equal("Quy Chu tán nhân", b.CallBy("npc.friend", "npc.x", "đạo nhân"), "a friend who has not heard");
        b.Learn("npc.friend", "npc.x", NameKind.DaoTitle, "Tĩnh Xuyên chân nhân", "letter", 36600);
        Equal("Tĩnh Xuyên chân nhân", b.CallBy("npc.friend", "npc.x", "đạo nhân"), "after the letter");
        b.Add("npc.x", NameKind.Honorific, "Lục trưởng lão", 36700, "office.elder");
        b.End("npc.x", NameKind.Honorific, 40000);
        Equal("Lục trưởng lão", b.InJournal("npc.x", 39999), "in office");
        Equal("Tĩnh Xuyên chân nhân", b.InJournal("npc.x", 40000), "after leaving office");
        Equal(4, b.Of("npc.x").Entries.Count, "entries kept");
        Throws<ArgumentException>(() => b.Add("npc.x", NameKind.Nickname, "Kiếm Một Tay", 1, ""), "a nickname from nowhere");
        // Two disciples of one temple share a word and are no kin. The title on offer is stable and written nowhere.
        b.Generate(Person("npc.y", VanTan));
        string one = b.GiveDharmaName("npc.x", "temple", 7, 1), two = b.GiveDharmaName("npc.y", "temple", 7, 1);
        Check(one != two && one.Split(' ')[0] == two.Split(' ')[0], one + " and " + two);
        Check(b.Of("npc.y").FamilyId == "", "a temple made them kin");
        Equal(b.SuggestDaoTitle("npc.y", true), b.SuggestDaoTitle("npc.y", true), "suggestion");
        Check(b.Of("npc.y").Entries.All(e => e.Kind != NameKind.DaoTitle), "a suggestion was written down");
    }

    static void NamesKnown()
    {
        var b = new NameBook("s", Words());
        b.Reserve(Person("npc.real", BenTro, "family.luc"), "Lục", "Hoài Cẩn");
        b.Reserve(Person("npc.fake", VanTan, "family.on"), "Ôn", "Triệt");
        Equal("người chèo đò", b.CallBy("char.player", "npc.real", "người chèo đò"), "a stranger's name was known");
        b.Learn("char.player", "npc.real", NameKind.Birth, "Lục Hoài Cẩn", "npc.real", 1);
        b.Learn("char.player", "npc.fake", NameKind.Birth, "Lục Hoài Cẩn", "npc.fake", 2); // he lies
        Equal("Ôn Triệt", b.Of("npc.fake").BirthName, "a lie changed the truth");
        Equal("người bán thuốc", b.CallBy("npc.other", "npc.fake", "người bán thuốc"), "someone who was not told");
        var none = new string[0];
        List<string> l = b.LabelsFor("char.player", new (string, string, IReadOnlyList<string>)[] { ("npc.real", "", new[] { "chèo đò" }), ("npc.fake", "", new[] { "bán thuốc" }) });
        Equal("Lục Hoài Cẩn (chèo đò)|Lục Hoài Cẩn (bán thuốc)", string.Join("|", l), "labels");
        l = b.LabelsFor("char.player", new (string, string, IReadOnlyList<string>)[] { ("npc.real", "", new[] { "ở Bến Tro", "chèo đò" }), ("npc.fake", "", new[] { "ở Bến Tro" }) });
        Equal("Lục Hoài Cẩn (chèo đò)|Lục Hoài Cẩn", string.Join("|", l), "a trait both share tells nobody apart");
        l = b.LabelsFor("char.player", new (string, string, IReadOnlyList<string>)[] { ("npc.real", "", none), ("npc.fake", "", none) });
        Equal("Lục Hoài Cẩn|Lục Hoài Cẩn", string.Join("|", l), "invented a difference");
        b.Learn("char.player", "npc.fake", NameKind.Birth, "Ôn Triệt", "npc.witness", 9);
        Equal("Ôn Triệt", b.CallBy("char.player", "npc.fake", ""), "after the truth came out");
    }

    static void NamesSearch()
    {
        Equal("luc hoai can", NameText.Fold("  LỤC  Hoài Cẩn "), "fold");
        Equal("dinh dong quy", NameText.Fold("Đinh Đông Quỳ"), "đ");
        Equal(NameText.Key("Lu\u0323c Nghi"), NameText.Key("Lục nghi"), "two ways to type one letter");
        var b = new NameBook("s", Words());
        b.Reserve(Person("npc.a", BenTro, "f"), "Lục", "Hoài Cẩn");
        b.Reserve(Person("npc.b", BenTro, "g"), "Lực", "Hoài Nam");
        b.Reserve(Person("npc.c", BenTro, "f"), "Lục", "Hoài An");
        b.Learn("char.player", "npc.a", NameKind.Birth, "Lục Hoài Cẩn", "x", 1);
        b.Learn("char.player", "npc.b", NameKind.Birth, "Lực Hoài Nam", "x", 1);
        Equal("npc.a,npc.b", string.Join(",", b.Search("char.player", "luc hoai")), "without accents, and only people the player knows");
        Equal("npc.a", string.Join(",", b.Search("char.player", "lục")), "with accents");
        Equal("", string.Join(",", b.Search("char.player", " ")), "nothing typed");
    }

    static void NamesBadData()
    {
        foreach (var (from, to, where) in new[]
        {
            ("\"weight\": 24", "\"weight\": 0", "names.regions[0].surnames[0].weight"),
            ("\"river_tales\": 5", "\"river_tale\": 5", "river_tale"),
            ("{\"text\": \"Lan\", \"for\": \"f\"}, {\"text\": \"Nhu\"", "{\"text\": \"Vi\", \"for\": \"f\"}, {\"text\": \"Nhu\"", "duplicate Vi"),
            ("\"single\": 45", "\"single\": 46", "stylePercent"),
            ("\"text\": \"Vân Khê\"", "\"text\": \"Vân  Khê\"", "names.groups[0].pairs[0].text"),
            ("\"text\": \"Vân Khê\"", "\"text\": \"Khê\"", "2 syllable"),
            ("\"version\": 1", "\"version\": 1, \"fate\": \"boss\"", "names.fate")
        })
        {
            string json = NameJson, bad = json.Substring(0, json.IndexOf(from)) + to + json.Substring(json.IndexOf(from) + from.Length);
            Check(Throws<DataException>(() => NameCatalog.Parse(bad), where).Message.Contains(where), "message does not name " + where);
        }
    }

    /// <summary>For reading by eye: Tools\test.ps1 names [seed]</summary>
    static void NameSample(string seed)
    {
        foreach (string region in new[] { BenTro, VanTan, CuuDo })
        {
            Console.WriteLine("\n" + region + ", seed " + seed);
            var b = new NameBook(seed, Words());
            for (int f = 0; f < 8; f++)
            {
                for (int g = 0; g < 2; g++) for (int i = 0; i < 4; i++) b.Generate(Person(region + f + g + i, region, "house." + f, g, i % 2 == 0 ? Gender.Male : Gender.Female));
                Console.WriteLine("  " + string.Join(", ", b.People.Where(p => p.FamilyId == "house." + f && p.Generation == 0).Select(p => p.BirthName))
                    + "  |  con: " + string.Join(", ", b.People.Where(p => p.FamilyId == "house." + f && p.Generation == 1).Select(p => p.Given)));
            }
            Console.WriteLine("  đạo hiệu gợi ý: " + string.Join(", ", Enumerable.Range(0, 6).Select(i => b.SuggestDaoTitle(region + "00" + i % 4, i % 2 == 0, i))));
        }
        var t = new NameBook(seed, Words());
        for (int i = 0; i < 6; i++) { t.Generate(Person("m" + i)); t.GiveDharmaName("m" + i, "temple", 1, 1); }
        Console.WriteLine("\n  pháp danh một lứa: " + string.Join(", ", t.People.Select(p => p.Entries[1].Text)));
    }
}
