using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>One kind of organisation and the ways its name may be put together. {0} is the root, {1} the place.</summary>
    public sealed class FactionKind
    {
        public string Id;
        public bool FromSurname;
        public readonly List<string> Forms = new List<string>();
    }

    /// <summary>A word a founder could have had a reason to choose. The reason is kept, so a member can still tell it.</summary>
    public sealed class FactionRoot
    {
        public string Text, Reason;
        public readonly List<string> Kinds = new List<string>(), Regions = new List<string>();
    }

    public sealed class FactionName
    {
        public string KindId, RegionId, Name, Short, Reason;
    }

    /// <summary>Names for sects, gangs, trading houses. A stream of its own, so nothing here can touch a fight or a person's name.</summary>
    public sealed class FactionCatalog
    {
        public const int MinLetters = 2, MaxLetters = 24;
        public readonly List<FactionKind> Kinds = new List<FactionKind>();
        public readonly List<FactionRoot> Roots = new List<FactionRoot>();
        readonly Dictionary<string, string> places = new Dictionary<string, string>();
        readonly HashSet<string> avoid = new HashSet<string>();

        internal static FactionCatalog Parse(JsonObject o, NameCatalog words)
        {
            var cat = new FactionCatalog();
            var typeWords = new HashSet<string>();
            string Clean(string s, string where) => s.Length > 0 && s == NameText.Clean(s) ? s : throw new DataException(where + ": '" + s + "' is not clean NFC text");
            int n = 0;
            foreach (object raw in o.List("kinds"))
            {
                var k = new JsonObject(raw, o.Where + ".kinds[" + n++ + "]");
                var kind = new FactionKind { Id = k.String("id"), FromSurname = k.Bool("fromSurname") };
                if (cat.Kinds.Exists(x => x.Id == kind.Id)) throw new DataException(k.Where + ".id: duplicate " + kind.Id);
                foreach (object f in k.List("forms"))
                {
                    string form = Clean(f as string ?? "", k.Where + ".forms");
                    if (!form.Contains("{0}")) throw new DataException(k.Where + ".forms: '" + form + "' has no place for the root");
                    kind.Forms.Add(form);
                    foreach (string s in NameText.Syllables(form.Replace("{0}", "").Replace("{1}", "").Trim())) if (s != "") typeWords.Add(s);
                }
                if (kind.Forms.Count == 0) throw new DataException(k.Where + ".forms: is empty");
                k.Done();
                cat.Kinds.Add(kind);
            }
            JsonObject p = o.Object("places");
            foreach (NameRegion r in words.Regions) cat.places[r.Id] = Clean(p.String(r.Id), p.Where + "." + r.Id);
            p.Done();
            n = 0;
            foreach (object raw in o.List("roots"))
            {
                var r = new JsonObject(raw, o.Where + ".roots[" + n++ + "]");
                var root = new FactionRoot { Text = Clean(r.String("text"), r.Where + ".text"), Reason = Clean(r.String("reason"), r.Where + ".reason") };
                foreach (string s in NameText.Syllables(root.Text)) if (typeWords.Contains(s)) throw new DataException(r.Where + ".text: '" + root.Text + "' already says what kind of group it is");
                if (cat.Roots.Exists(x => NameText.Key(x.Text) == NameText.Key(root.Text))) throw new DataException(r.Where + ".text: duplicate " + root.Text);
                foreach (object k in r.List("kinds")) root.Kinds.Add(cat.Kinds.Exists(x => x.Id == k as string) ? (string)k : throw new DataException(r.Where + ".kinds: unknown kind " + k));
                foreach (object k in r.List("regions")) root.Regions.Add(words.Region(k as string).Id);
                r.Done();
                cat.Roots.Add(root);
            }
            foreach (object raw in o.List("avoid")) cat.avoid.Add(NameText.Key(Clean(raw as string ?? "", o.Where + ".avoid")));
            o.Done();
            return cat;
        }

        /// <summary>One name for a group of this kind, or null when every fitting word is used up. "taken" holds the names already in use around here.</summary>
        public FactionName Generate(string seed, string id, string kindId, NameRegion region, IReadOnlyCollection<string> taken, int attempt = 0)
        {
            FactionKind kind = Kinds.Find(k => k.Id == kindId) ?? throw new ArgumentException("no such kind: " + kindId);
            var random = new StableRandom(seed, "faction", id, kindId, attempt.ToString(System.Globalization.CultureInfo.InvariantCulture));
            var options = new List<FactionName>();
            void Add(string root, string reason)
            {
                foreach (string form in kind.Forms)
                {
                    string name = form.Replace("{0}", root).Replace("{1}", places[region.Id]);
                    if (avoid.Contains(NameText.Key(name)) || avoid.Contains(NameText.Key(root)) || Clash(name, root, taken)) continue;
                    options.Add(new FactionName { KindId = kindId, RegionId = region.Id, Name = name, Short = root, Reason = reason.Replace("{1}", places[region.Id]) });
                }
            }
            if (kind.FromSurname) foreach (string s in region.Surnames) Add(s, "Họ " + s + " ở {1} đứng tên, con cháu giữ.");
            else foreach (FactionRoot r in Roots) if (r.Kinds.Contains(kindId) && (r.Regions.Count == 0 || r.Regions.Contains(region.Id))) Add(r.Text, r.Reason);
            return options.Count == 0 ? null : random.Pick(options);
        }

        /// <summary>Two groups that trade with each other are not told apart by the last word alone, so the root has to differ too.</summary>
        static bool Clash(string name, string root, IReadOnlyCollection<string> taken)
        {
            string key = " " + NameText.Key(root) + " ", full = NameText.Fold(name);
            foreach (string t in taken) if (NameText.Fold(t) == full || (" " + NameText.Key(t) + " ").Contains(key)) return true;
            return false;
        }

        /// <summary>What is wrong with a name somebody typed: "short", "long", "letters", "taken", or null when it can be used.</summary>
        public static string Problem(string typed, IEnumerable<string> taken)
        {
            string name = NameText.Clean(typed);
            if (name.Length < MinLetters) return "short";
            if (name.Length > MaxLetters) return "long";
            foreach (char c in name) if (!char.IsLetter(c) && c != ' ') return "letters";
            foreach (string t in taken) if (NameText.Fold(t) == NameText.Fold(name)) return "taken";
            return null;
        }

        /// <summary>The kind a typed name says it is, or the fallback.</summary>
        public string KindOf(string name, string fallback)
        {
            string key = " " + NameText.Key(name) + " ";
            string best = null;
            int length = 0;
            foreach (FactionKind k in Kinds)
                foreach (string form in k.Forms)
                {
                    string word = NameText.Key(form.Replace("{0}", "").Replace("{1}", ""));
                    if (word.Length > length && key.Contains(" " + word + " ")) { best = k.Id; length = word.Length; }
                }
            return best ?? fallback;
        }
    }
}
