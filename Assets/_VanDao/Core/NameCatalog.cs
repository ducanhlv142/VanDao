using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VanDao.Core
{
    public enum Gender { Male, Female }
    public enum NameStyle { Single, Pair, Generation }

    /// <summary>One spelling, one key. Names are shown as written, compared by Key and searched by Fold.</summary>
    public static class NameText
    {
        public static string Clean(string s) => string.Join(" ", s.Normalize(NormalizationForm.FormC).Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        public static string Key(string s) => Clean(s).ToLowerInvariant();

        /// <summary>"Lục Hoài Cẩn" becomes "luc hoai can".</summary>
        public static string Fold(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in Key(s).Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c == 'đ' ? 'd' : c);
            return sb.ToString();
        }

        public static string[] Syllables(string s) => Key(s).Split(' ');

        public static bool ShareSyllable(string a, string b)
        {
            foreach (string x in Syllables(a)) if (Array.IndexOf(Syllables(b), x) >= 0) return true;
            return false;
        }
    }

    /// <summary>A stream of its own for every question asked about the world, so nothing depends on who was asked first.</summary>
    public struct StableRandom
    {
        ulong state;

        public StableRandom(params string[] parts)
        {
            state = 14695981039346656037UL;
            foreach (string part in parts)
            {
                foreach (byte b in Encoding.UTF8.GetBytes(part)) state = (state ^ b) * 1099511628211UL;
                state = (state ^ 0xFF) * 1099511628211UL; // "ab","c" is not "a","bc"
            }
        }

        public int Next(int count)
        {
            state += 0x9E3779B97F4A7C15UL;
            ulong z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return (int)((z ^ (z >> 31)) % (ulong)count);
        }

        /// <summary>Somewhere from 0 up to the range, by hundredths. The casts look idle but drop the digits Unity's runtime would keep, which could turn 8920 into 8919 and draw another map.</summary>
        public float Cm(float range) => (float)(Next((int)(float)((float)range * 100f)) / 100f);

        public T Pick<T>(IReadOnlyList<T> items) => items[Next(items.Count)];
    }

    public sealed class NamePart
    {
        public string Text;
        public bool ForMale, ForFemale;
        public bool Fits(Gender g) => g == Gender.Male ? ForMale : ForFemale;
    }

    public sealed class GenerationWord
    {
        public string Text;
        public List<NamePart> With = new List<NamePart>();
    }

    public sealed class NameRegion
    {
        public string Id, NameKey;
        public List<string> Surnames = new List<string>();
        public List<int> SurnameWeights = new List<int>();
        public Dictionary<string, int> GroupWeights = new Dictionary<string, int>();
        public int SinglePercent, PairPercent;
        public List<NamePart> MilkNames = new List<NamePart>();
    }

    /// <summary>Vetted words by region. Nothing here knows about talent, good, evil or fate, so a name cannot give them away.</summary>
    public sealed class NameCatalog
    {
        public int Version;
        public readonly Dictionary<string, List<NamePart>> Pairs = new Dictionary<string, List<NamePart>>();
        public readonly List<NamePart> Singles = new List<NamePart>();
        public readonly List<GenerationWord> Generations = new List<GenerationWord>();
        public readonly List<GenerationWord> Dharma = new List<GenerationWord>();
        public readonly List<string> WanderingTitles = new List<string>(), OrdainedTitles = new List<string>();
        public readonly List<NameRegion> Regions = new List<NameRegion>();
        public readonly List<string> TitleGroups = new List<string>();
        public FactionCatalog Factions;
        readonly HashSet<string> avoid = new HashSet<string>();

        /// <summary>
        /// Names of real or famous people, and surnames that turn into a word with what follows: "Dư" and "Thừa"
        /// make "superfluous". An entry blocks every name that begins with its syllables.
        /// </summary>
        public bool Avoids(string fullName)
        {
            string[] s = NameText.Syllables(fullName);
            for (int n = 1; n <= s.Length; n++) if (avoid.Contains(string.Join(" ", s, 0, n))) return true;
            return false;
        }

        public NameRegion Region(string id) => Regions.Find(r => r.Id == id) ?? throw new DataException("names.regions: unknown region " + id);

        public static NameCatalog Parse(string json)
        {
            var cat = new NameCatalog();
            var root = new JsonObject(Json.Parse(json), "names");
            cat.Version = root.Int("version", 1, 1000000);
            int n = 0;
            foreach (object raw in root.List("groups"))
            {
                var o = new JsonObject(raw, "names.groups[" + n++ + "]");
                string id = o.String("id");
                if (cat.Pairs.ContainsKey(id)) throw new DataException(o.Where + ".id: duplicate " + id);
                cat.Pairs[id] = Parts(o, "pairs", 2, true);
                o.Done();
            }
            cat.Singles.AddRange(Parts(root, "singles", 1, true));
            Words(root, "generations", cat.Generations, true);
            Words(root, "dharma", cat.Dharma, false);
            JsonObject titles = root.Object("daoTitles");
            foreach (string id in Texts(titles, "groups", 0))
                cat.TitleGroups.Add(cat.Pairs.ContainsKey(id) ? id : throw new DataException(titles.Where + ".groups: unknown group " + id));
            cat.WanderingTitles.AddRange(Texts(titles, "wandering", 0));
            cat.OrdainedTitles.AddRange(Texts(titles, "ordained", 0));
            titles.Done();
            n = 0;
            foreach (object raw in root.List("regions")) cat.Regions.Add(ReadRegion(cat, new JsonObject(raw, "names.regions[" + n++ + "]")));
            if (cat.Regions.Count == 0) throw new DataException("names.regions: is empty");
            foreach (string s in Texts(root, "avoid", 0)) cat.avoid.Add(NameText.Key(s));
            cat.Factions = FactionCatalog.Parse(root.Object("factions"), cat);
            root.Done();
            return cat;
        }

        static NameRegion ReadRegion(NameCatalog cat, JsonObject o)
        {
            var r = new NameRegion { Id = o.String("id"), NameKey = o.String("nameKey") };
            if (cat.Regions.Exists(x => x.Id == r.Id)) throw new DataException(o.Where + ".id: duplicate " + r.Id);
            int n = 0;
            foreach (object raw in o.List("surnames"))
            {
                var s = new JsonObject(raw, o.Where + ".surnames[" + n++ + "]");
                string text = Text(s.String("text"), s.Where + ".text", 0);
                if (r.Surnames.Contains(text)) throw new DataException(s.Where + ".text: duplicate " + text);
                r.Surnames.Add(text);
                r.SurnameWeights.Add(s.Int("weight", 1, 10000));
                s.Done();
            }
            if (r.Surnames.Count == 0) throw new DataException(o.Where + ".surnames: is empty");
            JsonObject g = o.Object("groupWeights");
            foreach (string id in cat.Pairs.Keys)
                if (g.Has(id)) r.GroupWeights[id] = g.Int(id, 1, 10000);
            g.Done(); // a weight for a group that does not exist stops here
            if (r.GroupWeights.Count == 0) throw new DataException(o.Where + ".groupWeights: is empty");
            JsonObject st = o.Object("stylePercent");
            r.SinglePercent = st.Int("single", 0, 100);
            r.PairPercent = st.Int("pair", 0, 100);
            if (r.SinglePercent + r.PairPercent + st.Int("generation", 0, 100) != 100) throw new DataException(st.Where + ": does not add up to 100");
            st.Done();
            r.MilkNames.AddRange(Parts(o, "milkNames", 0, true));
            o.Done();
            return r;
        }

        static string Text(string s, string where, int syllables)
        {
            if (s.Length == 0 || s != NameText.Clean(s)) throw new DataException(where + ": '" + s + "' is not clean NFC text");
            if (syllables > 0 && NameText.Syllables(s).Length != syllables) throw new DataException(where + ": '" + s + "' should have " + syllables + " syllable(s)");
            return s;
        }

        static List<string> Texts(JsonObject o, string key, int syllables)
        {
            var result = new List<string>();
            var seen = new HashSet<string>();
            foreach (object raw in o.List(key))
            {
                string where = o.Where + "." + key + "[" + result.Count + "]";
                string s = Text(raw as string ?? throw new DataException(where + ": expected text"), where, syllables);
                if (!seen.Add(NameText.Key(s))) throw new DataException(where + ": duplicate " + s);
                result.Add(s);
            }
            if (result.Count == 0) throw new DataException(o.Where + "." + key + ": is empty");
            return result;
        }

        static List<NamePart> Parts(JsonObject o, string key, int syllables, bool bothGenders)
        {
            var result = new List<NamePart>();
            var seen = new HashSet<string>();
            foreach (object raw in o.List(key))
            {
                var p = new JsonObject(raw, o.Where + "." + key + "[" + result.Count + "]");
                string who = p.String("for");
                if (who != "m" && who != "f" && who != "any") throw new DataException(p.Where + ".for: expected m, f or any");
                var part = new NamePart { Text = Text(p.String("text"), p.Where + ".text", syllables), ForMale = who != "f", ForFemale = who != "m" };
                p.Done();
                if (!seen.Add(NameText.Key(part.Text))) throw new DataException(p.Where + ".text: duplicate " + part.Text);
                result.Add(part);
            }
            if (bothGenders && !(result.Exists(p => p.ForMale) && result.Exists(p => p.ForFemale))) throw new DataException(o.Where + "." + key + ": needs names for both men and women");
            return result;
        }

        static void Words(JsonObject o, string key, List<GenerationWord> into, bool gendered)
        {
            int n = 0;
            foreach (object raw in o.List(key))
            {
                var w = new JsonObject(raw, o.Where + "." + key + "[" + n++ + "]");
                var word = new GenerationWord { Text = Text(w.String("text"), w.Where + ".text", 1) };
                if (gendered) word.With.AddRange(Parts(w, "with", 1, true));
                else foreach (string s in Texts(w, "with", 1)) word.With.Add(new NamePart { Text = s, ForMale = true, ForFemale = true });
                w.Done();
                if (into.Exists(x => x.Text == word.Text)) throw new DataException(w.Where + ".text: duplicate " + word.Text);
                into.Add(word);
            }
            if (into.Count == 0) throw new DataException(o.Where + "." + key + ": is empty");
        }
    }
}
