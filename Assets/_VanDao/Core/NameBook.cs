using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Why a person is called this. Only Birth is always there; the rest need a reason in their life.</summary>
    public enum NameKind { Birth, Milk, Courtesy, Dharma, DaoTitle, Honorific, Nickname, Alias }

    public sealed class NameEntry
    {
        public NameKind Kind;
        public string Text, Reason;
        public long FromDay;
        /// <summary>Exclusive. Null while still in use.</summary>
        public long? UntilDay;
        public bool ActiveOn(long day) => day >= FromDay && (UntilDay == null || day < UntilDay);
    }

    public sealed class PersonNames
    {
        public string PersonId, GroupId, FamilyId = "", Surname = "", Given = "", Origin;
        public int Generation;
        public readonly List<NameEntry> Entries = new List<NameEntry>();
        public string BirthName => Entries[0].Text;
        public NameEntry On(NameKind kind, long day) => Entries.FindLast(e => e.Kind == kind && e.ActiveOn(day));
    }

    /// <summary>What the naming needs to know about someone being born into the world.</summary>
    public sealed class NameRequest
    {
        public string PersonId;
        /// <summary>Where the family comes from, not where the person happens to live.</summary>
        public string RegionId;
        /// <summary>People who meet each other. Full names repeat inside a group only when nothing else is left.</summary>
        public string GroupId;
        /// <summary>Null for someone whose family does not matter yet.</summary>
        public string FamilyId;
        /// <summary>Set for a child who keeps another family's surname: adopted, or named after the mother's side.</summary>
        public string SurnameFamilyId;
        public int Generation;
        public Gender Gender;
        public long BornOnDay;
    }

    /// <summary>
    /// Every name in one world. A name is chosen once, written down, and never rolled again: not after a load,
    /// a century of seclusion, or a bigger word list. The person id is the identity; the name never is.
    /// </summary>
    public sealed class NameBook
    {
        public const int GeneratorVersion = 1;
        const int TriesInStyle = 10, TriesAnyStyle = 20;
        /// <summary>A child does not carry a syllable of a parent, grandparent or great-grandparent.</summary>
        const int TabooGenerations = 3;

        /// <summary>A family, or a temple line: whoever shares a generation word.</summary>
        sealed class Lineage
        {
            public string Id, RegionId, Surname;
            public NameStyle Style;
            public readonly SortedDictionary<int, string> Words = new SortedDictionary<int, string>();
        }

        sealed class Known { public string SubjectId, Text, Source; public NameKind Kind; public long Day; }

        public readonly string WorldSeed;
        readonly NameCatalog catalog;
        readonly SortedDictionary<string, PersonNames> people = new SortedDictionary<string, PersonNames>(StringComparer.Ordinal);
        readonly SortedDictionary<string, Lineage> lineages = new SortedDictionary<string, Lineage>(StringComparer.Ordinal);
        readonly SortedDictionary<string, List<Known>> knowledge = new SortedDictionary<string, List<Known>>(StringComparer.Ordinal);
        readonly Dictionary<string, List<PersonNames>> kin = new Dictionary<string, List<PersonNames>>();
        readonly Dictionary<string, HashSet<string>> taken = new Dictionary<string, HashSet<string>>();

        public NameBook(string worldSeed, NameCatalog catalog) { WorldSeed = worldSeed; this.catalog = catalog; }

        public IEnumerable<PersonNames> People => people.Values;
        public bool Has(string personId) => people.ContainsKey(personId);
        public PersonNames Of(string personId) => people.TryGetValue(personId, out PersonNames p) ? p : throw new ArgumentException("no such person: " + personId);

        StableRandom Stream(string what, string id) => new StableRandom(WorldSeed, GeneratorVersion.ToString(), what, id);

        HashSet<string> TakenIn(string group)
        {
            if (!taken.TryGetValue(group, out HashSet<string> set)) taken[group] = set = new HashSet<string>();
            return set;
        }

        // ---- giving names ----

        /// <summary>A name the author or the player chose. Reserve these before generating the people around them.</summary>
        public PersonNames Reserve(NameRequest q, string surname, string given)
        {
            surname = NameText.Clean(surname);
            given = NameText.Clean(given);
            if (given == "") throw new ArgumentException("a name cannot be empty");
            if (q.FamilyId != null && surname != "" && !lineages.ContainsKey(q.FamilyId))
                lineages[q.FamilyId] = new Lineage { Id = q.FamilyId, RegionId = q.RegionId, Surname = surname, Style = StyleOf(q.RegionId, q.FamilyId) };
            return Register(q, surname, given, "authored");
        }

        /// <summary>Elders first, then by id, so the order of the list never matters.</summary>
        public void Generate(IEnumerable<NameRequest> requests)
        {
            var list = new List<NameRequest>(requests);
            list.Sort((a, b) => a.Generation != b.Generation ? a.Generation.CompareTo(b.Generation) : string.CompareOrdinal(a.PersonId, b.PersonId));
            foreach (NameRequest q in list) Generate(q);
        }

        public PersonNames Generate(NameRequest q)
        {
            if (people.ContainsKey(q.PersonId)) throw new ArgumentException("already named: " + q.PersonId);
            Lineage family = Family(q.FamilyId ?? "family.of." + q.PersonId, q.RegionId, q.FamilyId != null);
            string surname = q.SurnameFamilyId == null ? family.Surname : Family(q.SurnameFamilyId, q.RegionId, true).Surname;
            return Register(q, surname, PickGiven(q, family, surname), "generated");
        }

        /// <summary>
        /// Somebody born into the family of a person already in the book: a child one generation on, or a brother or sister with 0.
        /// A person whose family did not matter until now founds one with the surname they already have.
        /// </summary>
        public PersonNames GenerateKin(NameRequest q, string relativeId, int generations)
        {
            PersonNames p = Of(relativeId);
            if (p.FamilyId == "")
            {
                p.FamilyId = "family.of." + relativeId;
                Kin(p.FamilyId).Add(p);
            }
            if (!lineages.ContainsKey(p.FamilyId)) lineages[p.FamilyId] = new Lineage { Id = p.FamilyId, RegionId = q.RegionId, Surname = p.Surname, Style = StyleOf(q.RegionId, p.FamilyId) };
            q.FamilyId = p.FamilyId;
            q.Generation = p.Generation + generations;
            return Generate(q);
        }

        PersonNames Register(NameRequest q, string surname, string given, string origin)
        {
            if (people.ContainsKey(q.PersonId)) throw new ArgumentException("already named: " + q.PersonId);
            var p = new PersonNames { PersonId = q.PersonId, GroupId = q.GroupId, FamilyId = q.FamilyId ?? "", Generation = q.Generation, Surname = surname, Given = given, Origin = origin };
            p.Entries.Add(new NameEntry { Kind = NameKind.Birth, Text = NameText.Clean(surname + " " + given), FromDay = q.BornOnDay, Reason = "birth" });
            Remember(p);
            return p;
        }

        void Remember(PersonNames p)
        {
            people[p.PersonId] = p;
            TakenIn(p.GroupId).Add(NameText.Key(p.BirthName));
            if (p.FamilyId != "") Kin(p.FamilyId).Add(p);
        }

        List<PersonNames> Kin(string familyId)
        {
            if (!kin.TryGetValue(familyId, out List<PersonNames> list)) kin[familyId] = list = new List<PersonNames>();
            return list;
        }

        NameStyle StyleOf(string regionId, string familyId)
        {
            NameRegion region = catalog.Region(regionId);
            int roll = Stream("style", familyId).Next(100);
            return roll < region.SinglePercent ? NameStyle.Single : roll < region.SinglePercent + region.PairPercent ? NameStyle.Pair : NameStyle.Generation;
        }

        Lineage Family(string id, string regionId, bool keep)
        {
            if (lineages.TryGetValue(id, out Lineage known)) return known;
            NameRegion region = catalog.Region(regionId);
            var family = new Lineage { Id = id, RegionId = regionId, Surname = region.Surnames[Weighted(Stream("surname", id), region.SurnameWeights)], Style = StyleOf(regionId, id) };
            if (keep) lineages[id] = family;
            return family;
        }

        /// <summary>Lets the author decide that a family keeps generation words. The surname is still the world's to choose.</summary>
        public void Found(string familyId, string regionId, NameStyle style) => Family(familyId, regionId, true).Style = style;

        static int Weighted(StableRandom random, IReadOnlyList<int> weights)
        {
            int total = 0;
            foreach (int w in weights) total += w;
            int roll = random.Next(total), i = 0;
            while (roll >= weights[i]) roll -= weights[i++];
            return i;
        }

        /// <summary>The word a whole generation shares. Written down with the family, so a bigger word list cannot split siblings.</summary>
        GenerationWord WordOf(Lineage line, int generation, List<GenerationWord> from)
        {
            if (line.Words.TryGetValue(generation, out string known)) return from.Find(w => w.Text == known) ?? new GenerationWord { Text = known }; // the word may have left the list since
            StableRandom random = Stream("generation." + generation, line.Id);
            int start = random.Next(from.Count);
            GenerationWord pick = from[start];
            for (int i = 0; i < from.Count; i++)
            {
                GenerationWord w = from[(start + i) % from.Count];
                if (line.Words.ContainsValue(w.Text) || (line.Surname != null && NameText.ShareSyllable(line.Surname, w.Text)) || UsedByElders(line.Id, generation, w.Text)) continue;
                pick = w;
                break;
            }
            line.Words[generation] = pick.Text;
            return pick;
        }

        string PickGiven(NameRequest q, Lineage family, string surname)
        {
            HashSet<string> group = TakenIn(q.GroupId);
            StableRandom random = Stream("given", q.PersonId);
            for (int i = 0; i < TriesInStyle + TriesAnyStyle; i++)
            {
                string given = Roll(ref random, q, family, i < TriesInStyle ? family.Style : (NameStyle)random.Next(3));
                if (given != null && Allowed(q, surname, given) && !group.Contains(NameText.Key(surname + " " + given))) return given;
            }
            // The dice are out of luck: walk the whole vetted list once from a fixed place. A repeat beats an invented or numbered name.
            var all = new List<string>();
            foreach (NamePart p in catalog.Singles) if (p.Fits(q.Gender)) all.Add(p.Text);
            foreach (string id in Sorted(catalog.Pairs.Keys)) foreach (NamePart p in catalog.Pairs[id]) if (p.Fits(q.Gender)) all.Add(p.Text);
            int start = random.Next(all.Count);
            string repeat = null;
            for (int i = 0; i < all.Count; i++)
            {
                string given = all[(start + i) % all.Count];
                if (!Allowed(q, surname, given)) continue;
                if (!group.Contains(NameText.Key(surname + " " + given))) return given;
                repeat = repeat ?? given;
            }
            return repeat ?? all[start]; // a house that has used up every syllable breaks the taboo before it goes without a name
        }

        string Roll(ref StableRandom random, NameRequest q, Lineage family, NameStyle style)
        {
            if (style == NameStyle.Single) return random.Pick(catalog.Singles.FindAll(p => p.Fits(q.Gender))).Text;
            if (style == NameStyle.Generation)
            {
                GenerationWord word = WordOf(family, q.Generation, catalog.Generations);
                List<NamePart> with = word.With.FindAll(p => p.Fits(q.Gender));
                return with.Count == 0 ? null : word.Text + " " + random.Pick(with).Text;
            }
            NameRegion region = catalog.Region(q.RegionId);
            List<string> ids = Sorted(region.GroupWeights.Keys);
            int roll = 0;
            foreach (string id in ids) roll += region.GroupWeights[id];
            roll = random.Next(roll);
            int n = 0;
            while (roll >= region.GroupWeights[ids[n]]) roll -= region.GroupWeights[ids[n++]];
            return random.Pick(catalog.Pairs[ids[n]].FindAll(p => p.Fits(q.Gender))).Text;
        }

        static List<string> Sorted(IEnumerable<string> keys) { var l = new List<string>(keys); l.Sort(StringComparer.Ordinal); return l; }

        bool Allowed(NameRequest q, string surname, string given) =>
            !catalog.Avoids(surname + " " + given) && !NameText.ShareSyllable(surname, given)
            && (q.FamilyId == null || !UsedByElders(q.FamilyId, q.Generation, given));

        bool UsedByElders(string familyId, int generation, string given)
        {
            foreach (PersonNames p in Kin(familyId))
                if (p.Generation < generation && generation - p.Generation <= TabooGenerations && NameText.ShareSyllable(p.Given, given)) return true;
            return false;
        }

        // ---- names that come later in life ----

        /// <summary>What the family calls a small child. Unique among brothers and sisters while the list lasts.</summary>
        public string GiveMilkName(string personId, string regionId, Gender gender)
        {
            PersonNames p = Of(personId);
            List<NamePart> all = catalog.Region(regionId).MilkNames.FindAll(m => m.Fits(gender));
            int start = Stream("milk", personId).Next(all.Count);
            string pick = all[start].Text;
            for (int i = 0; i < all.Count; i++)
            {
                string text = all[(start + i) % all.Count].Text;
                bool used = false;
                if (p.FamilyId != "") foreach (PersonNames o in Kin(p.FamilyId)) used |= o.Entries.Exists(e => e.Kind == NameKind.Milk && e.Text == text);
                if (used) continue;
                pick = text;
                break;
            }
            return Add(personId, NameKind.Milk, pick, p.Entries[0].FromDay, "family").Text;
        }

        /// <summary>Everyone ordained in the same generation of a temple shares a word, and that makes them no kin.</summary>
        public string GiveDharmaName(string personId, string templeId, int generation, long day)
        {
            if (!lineages.TryGetValue(templeId, out Lineage line)) lineages[templeId] = line = new Lineage { Id = templeId, RegionId = "", Surname = null, Style = NameStyle.Generation };
            GenerationWord word = WordOf(line, generation, catalog.Dharma);
            if (word.With.Count == 0) throw new DataException("names.dharma: the word " + word.Text + " is gone, but " + templeId + " still uses it");
            int start = Stream("dharma", personId).Next(word.With.Count);
            string pick = null;
            for (int i = 0; i < word.With.Count && pick == null; i++)
            {
                string text = word.Text + " " + word.With[(start + i) % word.With.Count].Text;
                bool used = text == word.Text + " " + word.Text;
                foreach (PersonNames o in people.Values) used |= o.Entries.Exists(e => e.Kind == NameKind.Dharma && e.Reason == templeId && e.Text == text);
                if (!used) pick = text;
            }
            return Add(personId, NameKind.Dharma, pick ?? word.Text + " " + word.With[start].Text, day, templeId).Text;
        }

        /// <summary>A title to offer a cultivator. Nothing is written down until they take it with Add.</summary>
        public string SuggestDaoTitle(string personId, bool wandering, int attempt = 0)
        {
            StableRandom random = Stream("dao." + attempt, personId);
            return random.Pick(catalog.Pairs[random.Pick(catalog.TitleGroups)]).Text + " " + random.Pick(wandering ? catalog.WanderingTitles : catalog.OrdainedTitles);
        }

        /// <summary>
        /// Adds a name with its cause: an office, an ordination, an event people talk about. A new title, office or
        /// dharma name ends the old one; the old one stays in the book, because old journals still use it.
        /// </summary>
        public NameEntry Add(string personId, NameKind kind, string text, long day, string reason)
        {
            if (kind == NameKind.Birth) throw new ArgumentException("nobody is born twice");
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("a name needs a reason");
            PersonNames p = Of(personId);
            var entry = new NameEntry { Kind = kind, Text = NameText.Clean(text), FromDay = day, Reason = reason };
            if (entry.Text == "") throw new ArgumentException("a name cannot be empty");
            if (kind == NameKind.DaoTitle || kind == NameKind.Honorific || kind == NameKind.Dharma) End(personId, kind, day);
            p.Entries.Add(entry);
            return entry;
        }

        /// <summary>Leaving an office or a temple.</summary>
        public void End(string personId, NameKind kind, long day)
        {
            foreach (NameEntry e in Of(personId).Entries) if (e.Kind == kind && e.UntilDay == null) e.UntilDay = Math.Max(day, e.FromDay);
        }

        /// <summary>For the history of the world: the name as it was on that day.</summary>
        public string InJournal(string personId, long day)
        {
            PersonNames p = Of(personId);
            foreach (NameKind kind in new[] { NameKind.Honorific, NameKind.DaoTitle, NameKind.Dharma })
                if (p.On(kind, day) is NameEntry e) return e.Text;
            return p.BirthName;
        }

        // ---- who knows which name ----

        List<Known> KnownTo(string observerId)
        {
            if (!knowledge.TryGetValue(observerId, out List<Known> list)) knowledge[observerId] = list = new List<Known>();
            return list;
        }

        /// <summary>The observer now links this name to this person. A claimed name need not be true: impostors are allowed.</summary>
        public void Learn(string observerId, string subjectId, NameKind kind, string text, string source, long day)
        {
            Of(subjectId);
            text = NameText.Clean(text);
            List<Known> list = KnownTo(observerId);
            list.RemoveAll(k => k.SubjectId == subjectId && k.Kind == kind && (k.Text == text || k.Day <= day && kind != NameKind.Alias && kind != NameKind.Nickname));
            list.Add(new Known { SubjectId = subjectId, Kind = kind, Text = text, Source = source, Day = day });
        }

        /// <summary>
        /// What the observer calls this person, from the observer's own knowledge only. A stranger gets the role anyone
        /// can see, such as "chủ đò". An old title stays in use until the observer hears of the new one.
        /// </summary>
        public string CallBy(string observerId, string subjectId, string visibleRole)
        {
            if (knowledge.TryGetValue(observerId, out List<Known> list))
                foreach (NameKind kind in new[] { NameKind.Honorific, NameKind.DaoTitle, NameKind.Dharma, NameKind.Birth, NameKind.Courtesy, NameKind.Alias, NameKind.Nickname, NameKind.Milk })
                    if (list.FindLast(k => k.SubjectId == subjectId && k.Kind == kind) is Known k2) return k2.Text;
            return visibleRole;
        }

        /// <summary>
        /// Labels for several people on screen at once. Two with the same label get a trait the observer knows about them.
        /// If that does not help either, the label stays the same and the picture has to tell them apart: never a number.
        /// </summary>
        public List<string> LabelsFor(string observerId, IReadOnlyList<(string subjectId, string visibleRole, IReadOnlyList<string> knownTraits)> present)
        {
            var labels = new List<string>();
            foreach (var p in present) labels.Add(CallBy(observerId, p.subjectId, p.visibleRole));
            var result = new List<string>(labels);
            for (int i = 0; i < present.Count; i++)
                foreach (string trait in present[i].knownTraits)
                {
                    bool clash = false, helps = true;
                    for (int j = 0; j < present.Count; j++)
                    {
                        if (j == i || NameText.Key(labels[j]) != NameText.Key(labels[i])) continue;
                        clash = true;
                        foreach (string other in present[j].knownTraits) if (NameText.Key(other) == NameText.Key(trait)) helps = false;
                    }
                    if (!clash) break;
                    if (!helps) continue;
                    result[i] = labels[i] + " (" + trait + ")";
                    break;
                }
            return result;
        }

        /// <summary>True once the observer has any name for this person.</summary>
        public bool Knows(string observerId, string subjectId) => knowledge.TryGetValue(observerId, out List<Known> list) && list.Exists(k => k.SubjectId == subjectId);

        /// <summary>Finds people by the names this observer knows, typed with or without accents.</summary>
        public List<string> Search(string observerId, string typed)
        {
            var found = new List<string>();
            string fold = NameText.Fold(typed), key = NameText.Key(typed);
            if (fold == "" || !knowledge.TryGetValue(observerId, out List<Known> list)) return found;
            bool accented = fold != key;
            foreach (Known k in list)
                if ((accented ? NameText.Key(k.Text).Contains(key) : NameText.Fold(k.Text).Contains(fold)) && !found.Contains(k.SubjectId)) found.Add(k.SubjectId);
            found.Sort(StringComparer.Ordinal);
            return found;
        }

        // ---- saving ----

        public Dictionary<string, object> Write()
        {
            var folk = new List<object>();
            foreach (PersonNames p in people.Values)
            {
                var names = new List<object>();
                foreach (NameEntry e in p.Entries)
                {
                    var name = new Dictionary<string, object> { ["kind"] = e.Kind.ToString(), ["text"] = e.Text, ["fromDay"] = e.FromDay, ["reason"] = e.Reason };
                    if (e.UntilDay != null) name["untilDay"] = e.UntilDay.Value;
                    names.Add(name);
                }
                folk.Add(new Dictionary<string, object>
                {
                    ["id"] = p.PersonId, ["groupId"] = p.GroupId, ["familyId"] = p.FamilyId, ["generation"] = p.Generation,
                    ["surname"] = p.Surname, ["given"] = p.Given, ["origin"] = p.Origin, ["names"] = names
                });
            }
            var lines = new List<object>();
            foreach (Lineage l in lineages.Values)
            {
                var words = new List<object>();
                foreach (var w in l.Words) words.Add(new Dictionary<string, object> { ["generation"] = w.Key, ["text"] = w.Value });
                lines.Add(new Dictionary<string, object> { ["id"] = l.Id, ["regionId"] = l.RegionId, ["surname"] = l.Surname ?? "", ["style"] = l.Style.ToString(), ["words"] = words });
            }
            var heard = new List<object>();
            foreach (var o in knowledge)
                foreach (Known k in o.Value)
                    heard.Add(new Dictionary<string, object> { ["observerId"] = o.Key, ["subjectId"] = k.SubjectId, ["kind"] = k.Kind.ToString(), ["text"] = k.Text, ["source"] = k.Source, ["day"] = k.Day });
            return new Dictionary<string, object>
            {
                ["generator"] = GeneratorVersion, ["wordList"] = catalog.Version, ["worldSeed"] = WorldSeed,
                ["people"] = folk, ["lineages"] = lines, ["known"] = heard
            };
        }

        static T Read<T>(JsonObject o, string key) where T : struct
        {
            string s = o.String(key);
            return Enum.IsDefined(typeof(T), s) ? (T)Enum.Parse(typeof(T), s) : throw new DataException(o.Where + "." + key + ": unknown " + s);
        }

        public static NameBook Read(object saved, NameCatalog catalog)
        {
            const long MaxDay = 1L << 40;
            var root = new JsonObject(saved, "save.names");
            root.Int("generator", 1, GeneratorVersion);
            root.Int("wordList", 1, 1000000);
            var book = new NameBook(root.String("worldSeed"), catalog);
            int n = 0;
            foreach (object raw in root.List("people"))
            {
                var o = new JsonObject(raw, "save.names.people[" + n++ + "]");
                var p = new PersonNames
                {
                    PersonId = o.String("id"), GroupId = o.String("groupId"), FamilyId = o.String("familyId"), Generation = o.Int("generation", -1000000, 1000000),
                    Surname = o.String("surname"), Given = o.String("given"), Origin = o.String("origin")
                };
                foreach (object rawName in o.List("names"))
                {
                    var e = new JsonObject(rawName, o.Where + ".names[" + p.Entries.Count + "]");
                    long from = e.Long("fromDay", -MaxDay, MaxDay);
                    long? until = e.Has("untilDay") ? e.Long("untilDay", from, MaxDay) : (long?)null;
                    p.Entries.Add(new NameEntry { Kind = Read<NameKind>(e, "kind"), Text = e.String("text"), FromDay = from, UntilDay = until, Reason = e.String("reason") });
                    e.Done();
                }
                o.Done();
                if (p.Entries.Count == 0 || p.Entries[0].Kind != NameKind.Birth) throw new DataException(o.Where + ".names: the birth name must come first");
                if (book.people.ContainsKey(p.PersonId)) throw new DataException(o.Where + ".id: duplicate " + p.PersonId);
                book.Remember(p);
            }
            n = 0;
            foreach (object raw in root.List("lineages"))
            {
                var o = new JsonObject(raw, "save.names.lineages[" + n++ + "]");
                string surname = o.String("surname");
                var l = new Lineage { Id = o.String("id"), RegionId = o.String("regionId"), Surname = surname == "" ? null : surname, Style = Read<NameStyle>(o, "style") };
                foreach (object rawWord in o.List("words"))
                {
                    var w = new JsonObject(rawWord, o.Where + ".words[" + l.Words.Count + "]");
                    l.Words.Add(w.Int("generation", -1000000, 1000000), w.String("text"));
                    w.Done();
                }
                o.Done();
                if (book.lineages.ContainsKey(l.Id)) throw new DataException(o.Where + ".id: duplicate " + l.Id);
                book.lineages[l.Id] = l;
            }
            n = 0;
            foreach (object raw in root.List("known"))
            {
                var o = new JsonObject(raw, "save.names.known[" + n++ + "]");
                var k = new Known { SubjectId = o.String("subjectId"), Kind = Read<NameKind>(o, "kind"), Text = o.String("text"), Source = o.String("source"), Day = o.Long("day", -MaxDay, MaxDay) };
                if (!book.people.ContainsKey(k.SubjectId)) throw new DataException(o.Where + ".subjectId: nobody has the id " + k.SubjectId);
                book.KnownTo(o.String("observerId")).Add(k);
                o.Done();
            }
            root.Done();
            return book;
        }
    }
}
