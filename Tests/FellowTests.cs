using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using VanDao.Core;

/// <summary>Others on the same way: who turns up when, what becomes of them, and what they are to the player.</summary>
static partial class CoreTests
{
    static GameFlow Among(string seed = "w1", int days = 0, Realm realm = Realm.Foundation)
    {
        GameFlow f = Field(seed); Grow(f.World, realm); f.Autopilot = Idle; if (days > 0) f.World.PassDays(days); return f;
    }
    static Fellow Named(World w, string trade) => w.Fellows.Find(x => x.Def.Person.Trade == trade);
    /// <summary>One of them stands here now, for certain.</summary>
    static string Beside(GameFlow f, string trade)
    {
        World w = f.World; for (int i = 0; i < 400; i++) { if (Named(w, trade) is Fellow x && w.FellowLand(x.Def.Person.Id) == Place.Plain) { HushAll(f); w.RehearseStand(w.PersonOf(x.Def.Person.Id).Position + new Vec2(0.4f, -0.8f)); w.Tick(default); w.RehearseStand(w.PersonOf(x.Def.Person.Id).Position + new Vec2(0.4f, -0.8f)); HushAll(f); return x.Def.Person.Id; } w.PassDays(1); }
        throw new Exception(trade + " never came");
    }

    static void FellowsCome()
    {
        World w = Among().World; Equal(1, w.LandsWalked, "lands"); w.PassDays(60);
        Check(w.Fellows.Count == w.FellowBook.All.Count(x => x.Lands <= 1 && x.Year == 0) && w.Fellows.TrueForAll(x => x.Def.Stage < 100), "one land, and only beginners: " + w.Fellows.Count);
        var sizes = new List<int> { w.Fellows.Count }; var tops = new List<int> { w.Fellows.Max(x => x.Def.Stage / 100) };
        foreach (Place p in new[] { Place.Coast, Place.Town, Place.Mount, Place.Sky, Place.Nether }) { w.StateOf(p).Explore(new Vec2(20, 20), 6); w.PassDays(20); sizes.Add(w.Fellows.Count); tops.Add(w.Fellows.Max(x => x.Def.Stage / 100)); }
        Equal(6, w.LandsWalked, "all of them"); Equal(w.FellowBook.All.Count(x => x.Year == 0), w.Fellows.Count, "everybody"); Check(tops.SequenceEqual(tops.OrderBy(x => x)) && tops.Last() == 3 && sizes[2] > sizes[0], "higher ones later: " + string.Join(" ", sizes) + " / " + string.Join(" ", tops));
        int[] by = new int[5]; foreach (FellowDef d in w.FellowBook.All) by[d.Stage / 100]++; Check(by[0] >= by[1] && by[1] >= by[2] && by[2] >= by[3], "fewer the higher"); Console.WriteLine("      (số người: " + string.Join(", ", sizes) + "; theo cảnh giới: " + string.Join(", ", by) + ")");

        // Nobody sits on anybody, everybody can be walked up to, and they do not stay for ever.
        var seen = new HashSet<string>(); foreach (string seed in new[] { "w1", "w2", "w3" })
        {
            World x = Among(seed).World; foreach (Place p in new[] { Place.Coast, Place.Town, Place.Mount, Place.Sky }) x.StateOf(p).Explore(new Vec2(20, 20), 6); x.PassDays(60);
            for (int k = 0; k < 6; k++) { x.PassDays(6); var spots = x.Fellows.Where(z => !z.Gone).Select(z => (x.FellowLand(z.Def.Person.Id), z)).ToList(); Check(spots.TrueForAll(s => s.Item1 != null && s.z.Def.Roams.Contains(s.Item1.Value)), "nowhere"); seen.Add(seed + string.Join(",", spots.Select(s => s.Item1))); }
            foreach (Place p in new[] { Place.Plain, Place.Coast, Place.Town, Place.Mount, Place.Sky }) { var at = Enumerable.Range(0, World.CampsInLand).Select(i => x.CampSpotIn(p, i)).ToList(); for (int i = 0; i < at.Count; i++) for (int j = 0; j < i; j++) Check(Vec2.Distance(at[i], at[j]) > 3, "on top of each other in " + p); Check(at.TrueForAll(a => !x.MapOf(x.StateOf(p)).Ground.Solid.Exists(c => Vec2.Distance(c.Position, a) < c.Radius + 0.5f)), "in a rock in " + p); }
        }
        Check(seen.Count > 9, "they never move");
        // What the walk through the real game does, without the pictures.
        GameFlow g = Among("w1"); World y = g.World; foreach (FellowDef d in y.FellowBook.All) { HushAll(g); y.RehearseFellow(d.Person.Trade); y.RehearseStand(y.PersonOf(d.Person.Id).Position + new Vec2(0.5f, -0.8f)); HushAll(g); for (int i = 0; i < 4; i++) y.Tick(default); g.Press(GameAction.Interact); Equal(d.Person.Id, g.TalkingTo, "beside " + d.Person.Trade); Whole(g.TalkLine); CloseBoard(g); }
        y.RehearseFellow(null); foreach (string who in new[] { "wanderer", "pillelder", "tinker", "swordelder", "cranekeeper" }) { HushAll(g); y.RehearseBout(who, Realm.Soul); for (int i = 0; i < 900 && y.InTrial; i++) { y.PlayerHp = y.MaxHp; y.Tick(default); } y.RehearseBoutEnd(); Check(!y.InTrial && y.FoeShots.Count + y.FoeMarks.Count == 0, "still flying after " + who); for (int i = 0; i < 400 && !y.IsSafePoint; i++) y.Tick(default); }
        World bare = new World(tuning, wind); Check(bare.Fellows.Count == 0 && !bare.IsFellow("x") && bare.FellowBook == null, "a bare fight");
    }

    static void FellowsTry()
    {
        var ends = new Dictionary<string, int>(); int cairns = 0, higher = 0;
        for (int s = 0; s < 14; s++)
        {
            World w = Among("try" + s).World; w.StateOf(Place.Coast).Explore(new Vec2(20, 20), 6); w.StateOf(Place.Town).Explore(new Vec2(20, 20), 6);
            for (int i = 0; i < 40; i++) { w.PassDays(20); foreach (Fellow f in w.Fellows) { int stage = w.StageOfPerson(f.Def.Person.Id); Check(stage >= 0 && stage <= f.Def.Top, "stage " + stage); Check(f.Last != "dead" || w.HasGone(f.Def.Person.Id) && w.FellowLand(f.Def.Person.Id) == null, "still about"); } }
            foreach (Fellow f in w.Fellows) { if (f.Last != null) ends[f.Last] = ends.TryGetValue(f.Last, out int n) ? n + 1 : 1; if (f.Last == "dead") cairns++; if (f.Reached > 0) higher++; }
        }
        Console.WriteLine("      (sau 800 ngày, 14 thế giới: " + string.Join(", ", ends.OrderBy(x => x.Key).Select(x => x.Key + " " + x.Value)) + ")");
        Check(ends.ContainsKey("through") && ends.ContainsKey("hurt") && ends.ContainsKey("dead") && higher > cairns / 2, "it always ends the same");
        // A century is no trouble, and nobody lives for ever.
        World old = Among("w1").World; old.Years = 5000; old.PassDays(60 * World.YearDays); Check(old.Fellows.TrueForAll(f => f.Base >= 100 || f.Gone || f.Def.Year > 0), "a beginner for sixty years");
        // What is given beforehand counts for more than luck.
        int with = 0, without = 0, died = 0; for (int s = 0; s < 40; s++) foreach (bool warded in new[] { false, true })
        {
            World w = Among("ward" + s, 6).World; Fellow f = w.Fellows[0]; f.TryDay = w.Day + 1; f.Warded = warded; w.PassDays(1); if (f.Last == "through") { if (warded) with++; else without++; } if (warded && f.Gone) died++;
        }
        Check(with > without && died == 0, "a gift changes nothing: " + with + " and " + without);
    }

    static void FellowsTalk()
    {
        GameFlow f = Among("w1", 12); World w = f.World; string id = Beside(f, "youngsword"); Fellow him = w.FellowOf(id); w.ElementOfPerson(id);
        Check(w.IsHere(w.PersonOf(id)), "not here"); Whole(Tell(f, id, null)); Check(him.Met, "not met"); CloseBoard(f);

        // A talk about the five: right brings more than wrong, once in a while.
        int had = w.GrownBy("talk"); w.Progress = 0; World.DebateAsk q = w.Debate(id); Check(q.Answers.Count == 3 && q.Answers.Contains(q.Right) && !q.Answers.Contains(q.About) && w.Debate(id).Right == q.Right, "the question");
        Check(w.AnswerDebate(id, q.Right) && him.Trust == 1 && w.GrownBy("talk") > had && !w.CanDebate(id), "right"); int won = w.GrownBy("talk") - had; w.PassDays(w.FellowBook.TalkDays); had = w.GrownBy("talk"); q = w.Debate(id); if (q == null) { him.HurtUntil = 0; him.TryDay = w.Day + 99; q = w.Debate(id); }
        Check(!w.AnswerDebate(id, q.Answers.Find(e => e != q.Right)) && him.Trust == 1 && w.GrownBy("talk") - had < won, "wrong");
        foreach (Element e in Enum.GetValues(typeof(Element))) foreach (int k in new[] { 0, 1, 2 }) Check(f.HasText("ui.element." + e.ToString().ToLowerInvariant()) && f.HasText("ui.debate.is_" + k), "words");

        // A bout, and what it leaves behind.
        him.TryDay = w.Day + 99; id = Beside(f, "youngsword"); Check(w.CanSparWith(id), "no bout"); int hp = w.PlayerHp; w.SparWith(id); Check(w.Sparring && w.RivalId == id && !w.IsHere(w.PersonOf(id)) && w.FoeRealm != null && w.FoeElement == Element.Metal, "a fighter like the others");
        Whole(f.FoeArtLine); for (int i = 0; i < 200 && w.InTrial; i++) { w.DamageShade(60); w.Tick(default); } Check(!w.InTrial && w.HasWon(id) && him.Trust == 2 && w.IsHere(w.PersonOf(id)) && w.PlayerHp == hp, "won");

        // Before the storm: a pill, and somebody who does not forget it.
        him.TryDay = w.Day + 5; Check(w.IsPreparing(him) && !w.CanSparWith(id) && !w.CanWard(id), "getting ready"); w.Gain("pill.barrier", "found", null); Check(w.CanWard(id), "a pill"); w.Ward(id); Check(him.Warded && him.Trust == 5 && !w.Bag.Exists(i => i.Def.Id == "pill.barrier"), "given");
        w.Heard.Remove("seeker_in"); w.Disciple = false; w.Heard.Remove("shard_writer"); him.Base = 150; Equal(id, w.GuardId, "somebody stands guard"); him.HurtUntil = w.Day + 10; Check(w.GuardId != id && !w.CanDebate(id), "not like that"); w.Gain("pill.mend", "found", null); w.Nurse(id); Check(!w.IsHurt(him) && him.Trust == 7, "on their feet");

        // They have been there. They tell it to a friend.
        him.Base = 250; him.From = w.Day; him.Trust = 0; Check(w.CanAskFellow(id) && w.AskFellow(id) == "no" && w.LinesHeard(Realm.Foundation).Count == 0, "to a stranger"); him.Trust = 3; Equal("line", w.AskFellow(id), "to a friend"); Check(w.HasLine(Realm.Foundation, "fellow") && !w.CanAskFellow(id), "heard");
        Fellow cook = new Fellow(w.FellowBook.All.Find(x => x.Cooks)) { Since = w.Day, Base = 130, From = w.Day, Trust = 2 }; w.Fellows.Add(cook); string c = cook.Def.Person.Id; Equal("pill.core", w.RecipeFrom(c), "a recipe"); w.LearnFrom(c); Check(w.KnowsRecipe("pill.core") && w.RecipeFrom(c) == null, "learned");

        // One who does not come back leaves a word for whoever is next.
        him.Base = 160; him.Warded = false; Fellow dead = null; for (int s = 0; s < 60 && dead == null; s++) { him.Last = null; him.TryDay = w.Day + 1; w.PassDays(1); if (him.Last == "dead") dead = him; else { him.Base = 160; him.HurtUntil = 0; } }
        Check(dead != null, "never"); w.StateOf(Place.Plain); if (him.Fell == Place.Plain) { HushAll(f); w.RehearseStand(w.CampSpotIn(him.Fell, him.FellAt) + new Vec2(0.5f, -0.5f)); HushAll(f); Equal("cairn.youngsword", w.WildThing, "stones"); }
        Check(w.ReadCairn(him) && w.HasLine(Realm.Foundation, "letter") && !w.ReadCairn(him) && w.GuardId != id, "the letter");
    }

    static void FellowsSaved() => WithStore(store =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v35.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.Fellows.Count == 0 && w.LandsWalked > 0 && w.PersonOf("npc.duong.youngsword") != null, "who was there");
        f.Autopilot = Idle; w.PassDays(40); Check(w.Fellows.Count > 0, "nobody turns up in an old world"); Fellow x = w.Fellows[0]; x.Last = "dead"; x.LastDay = w.Day; x.Fell = Place.Plain; x.FellAt = 2; x.TryDay = -1; x.Trust = 4; x.Helped = true; w.Heard.Add("gone." + x.Def.Person.Id);
        w.PlayerHp = w.MaxHp; HushAll(f); w.GreatHere.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving"); string text = File.ReadAllText(store.MainPath);
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); World v = f.World; Check(v.Fellows.Count == w.Fellows.Count && v.Fellows[0].Fell == Place.Plain && v.Fellows[0].FellAt == 2 && v.Fellows[0].Trust == 4, "forgotten");
        foreach (Fellow y in w.Fellows) if (!y.Gone) Equal(w.FellowLand(y.Def.Person.Id), v.FellowLand(y.Def.Person.Id), "sits somewhere else"); Equal(text, SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), "changed");
        var older = Json.Parse(text) as Dictionary<string, object>; older["schema"] = 38.0; (older["wilds"] as Dictionary<string, object>).Remove("fellows"); (older["wilds"] as Dictionary<string, object>).Remove("market"); Check(SaveCodec.Read(Json.Write(older), tuning, wind, WithArts(), Words()).World.Fellows.Count == 0, "one from before");
        void Bad(string from, string to, string what) { Check(text.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(text.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"who\": \"youngsword\"", "\"who\": \"nobody\"", "nobody"); Bad("\"fell\": \"Plain\"", "\"fell\": \"Reeds\"", "not there"); Bad("\"last\": \"dead\"", "\"last\": \"bored\"", "no such end"); Bad("\"fellAt\": 2", "\"fellAt\": 7", "no such place");
    });

    static void FellowsData()
    {
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"rival.youngsword\"", "\"id\": \"rival.somebody\"", "somebody else"); Bad("\"roams\": [\"Sky\", \"Mount\"]", "\"roams\": [\"Reeds\"]", "nobody walks there"); Bad("\"chance\": [75, 55, 40, 25]", "\"chance\": [75, 55, 40]", "a realm is missing"); Bad("\"stayDays\": 6", "\"stayDays\": 0", "never sits down");
        GameFlow f = Among("w1", 3); World w = f.World; string words = File.ReadAllText(Path.Combine(dataDir, "text.vi.json")), drawn = File.ReadAllText(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")), code = File.ReadAllText(Path.Combine(dataDir, "..", "Core", "Fellow.cs"));
        foreach (FellowDef d in w.FellowBook.All) { foreach (string k in new[] { "name", "no_name", "waiting", "through", "prep", "hurt" }) Whole(f.T("talk." + d.Person.Trade + "." + k).Replace("{self}", "")); foreach (string k in new[] { "role.", "ui.foe.rival.", "ui.shade.rival." }) Whole(f.T(k + d.Person.Trade)); }
        foreach (Match m in Regex.Matches(code, "\"((?:ui|talk)\\.[a-z_.]+[a-z])\"")) Check(words.Contains("\"" + m.Groups[1].Value + "\":"), "no words: " + m.Groups[1].Value);
        foreach (string k in "through hurt dead old".Split(' ')) { Check(f.HasText("talk.fellow.news_" + k) && f.HasText("ui.fellow.news_" + k), k); } foreach (string k in "talk.fellow.recipe_core talk.fellow.recipe_infant line.1.fellow line.2.fellow ui.debate.0 ui.debate.1 ui.debate.2".Split(' ')) Check(f.HasText(k), k);
        foreach (string k in "adept_shot_wood adept_shot_fire adept_shot_earth adept_shot_metal adept_shot_water adept_fall_wood adept_fall_fire adept_fall_earth adept_fall_metal adept_fall_water adept_bead adept_child adept_child_1 fellow_cairn fellow_umbrella fellow_gourd fellow_stove fellow_board fellow_salt fellow_map fellow_chart".Split(' ')) Check(drawn.Contains("\"" + k + "\""), "not drawn: " + k);
    }
}
