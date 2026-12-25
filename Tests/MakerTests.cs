using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao;
using VanDao.Core;

static partial class CoreTests
{
    static GameFlow AtMaker(string save = "no-such-folder/slot.json")
    {
        var f = new GameFlow(Data(), save, "w1");
        f.NewLife();
        Equal(GameScreen.Help, f.Screen, "the first screen");
        f.Type("w"); // the key that closes the help is not the first letter of a name
        f.Press(GameAction.Back);
        Check(f.Screen == GameScreen.Maker && f.MakesNewLife && f.TypedName == "" && f.MakerRow == 0, "nobody asked who it is");
        return f;
    }

    static void MakerNewLife()
    {
        GameFlow f = AtMaker();
        f.Press(GameAction.Interact);
        Check(f.Screen == GameScreen.Maker && f.NamingProblem == "short", "a life without a name");
        f.Press(GameAction.Back);
        Equal(GameScreen.Help, f.Screen, "back");
        f.Press(GameAction.Back);

        // Every row goes round in both directions, and shows words.
        for (int row = 1; row < GameFlow.MakerRows; row++)
        {
            f.Press(GameAction.Down);
            Equal(row, f.MakerRow, "row");
            string first = f.MakerValue(row);
            var seen = new HashSet<string>();
            do { Whole(f.MakerValue(row)); seen.Add(f.MakerValue(row)); f.Press(GameAction.Next); } while (f.MakerValue(row) != first && seen.Count < 50);
            Equal(f.Catalog.Parts.Count(p => p.Slot == CosmeticCatalog.Slots[row - 1]), seen.Count, "choices in row " + row);
            f.Press(GameAction.Prev);
            Check(f.MakerValue(row) != first, "no way back in row " + row);
            f.Press(GameAction.Next);
        }
        f.Press(GameAction.Down);
        Equal(0, f.MakerRow, "after the last row");
        var offers = new HashSet<string>();
        for (int i = 0; i < 40; i++) { f.Press(GameAction.SwapOutfit); offers.Add(f.TypedName); Check(FactionCatalog.Problem(f.TypedName, new string[0]) == null && f.TypedName.Length <= GameFlow.MaxNameLetters, "offered " + f.TypedName); }
        Check(offers.Count > 20, "always the same names");

        f.Turn(1, 1);
        f.Turn(2, 1);
        Check(f.Session.Appearance.SexId == "sex.male" && f.Draft.SexId == "sex.female", "changed before it was decided");
        f.Type(new string('\b', 40) + " Lý  An ");
        f.Press(GameAction.Interact);
        Check(f.Screen == GameScreen.Play && f.World.OnRiver && f.PlayerName == "Lý An" && f.Session.Appearance.SexId == "sex.female" && f.Session.Appearance.FaceId == "face.sharp", "who went aboard: " + f.PlayerName);

        // She does not know the name until she is told.
        NameBook names = f.Session.Names;
        Check(!names.Knows(World.FerrymanId, World.PlayerId), "she read it off a face");
        Walk(f, f.World.FerrymanAt + new Vec2(-0.5f, 0));
        f.Autopilot = Idle;
        f.Press(GameAction.Interact);
        Check(f.TalkOptions.All(o => !o.Text.Contains("Lý An")), "introduced before she asked");
        f.TalkOptions[0].Pick();
        TalkOption me = f.TalkOptions.First(o => o.Text.Contains("Lý An"));
        me.Pick();
        Check(f.TalkLine.Contains("Lý An") && names.Knows(World.FerrymanId, World.PlayerId) && !names.Knows(Fisher, World.PlayerId) && f.TalkOptions.All(o => o.Text != me.Text), "being told: " + f.TalkLine);
        f.Press(GameAction.Interact);
        for (int i = 0; i < 6000 && !f.World.CanLand; i++) Frames(f, 1);
        f.Press(GameAction.Interact);
        Check(f.TalkingTo == World.FerrymanId && f.TalkLine.Contains("Lý An"), "forgotten on the way: " + f.TalkLine);
        f.Press(GameAction.Interact);

        // The same afternoon again keeps the person, a new life starts from the person as they are.
        f.World.Arrive();
        f.Restart();
        Check(f.PlayerName == "Lý An" && f.Session.Appearance.SexId == "sex.female" && f.Session.Names.Knows(World.FerrymanId, World.PlayerId), "a retry made somebody else");
        World before = f.World;
        f.Press(GameAction.Back);
        f.Press(GameAction.Retry);
        Check(f.Screen == GameScreen.Maker && f.TypedName == "Lý An" && f.Draft.SexId == "sex.female", "starting over");
        f.Press(GameAction.Back);
        Check(f.Screen == GameScreen.Pause && ReferenceEquals(before, f.World), "looking is not starting over");
        f.Press(GameAction.Retry);
        f.Press(GameAction.Interact);
        Check(f.World.OnRiver && f.World.Origin == null && f.PlayerName == "Lý An" && !f.Session.Names.Knows(World.FerrymanId, World.PlayerId), "a new life");
        f.Press(GameAction.Help);
        f.Press(GameAction.Back);
        Equal(GameScreen.Play, f.Screen, "asked again after reading the help");
    }

    /// <summary>What Unikey sends for "Nguyễn Vạn Đạo": backspaces for the letters it takes back, then the finished ones.</summary>
    static void MakerTyping()
    {
        const string wanted = "Nguyễn Vạn Đạo";
        var ways = new Dictionary<string, string>
        {
            ["telex, finished letters"] = "Nguye\bên\b\bễn Van\b\bạn D\bĐao\b\bạo",
            ["vni, tone at the end of the word"] = "Nguyen\b\bên\b\bễn Van\b\bạn D\bĐao\b\bạo",
            ["tones as marks of their own"] = "Nguye\be\u0302n\b\b\be\u0302\u0303n Van\b\ba\u0323n D\bĐao\b\ba\u0323o",
            ["tone sent after its letter"] = "Nguyê\u0303n Va\u0323n Đa\u0323o"
        };
        foreach (var way in ways)
        {
            GameFlow f = AtMaker();
            foreach (char c in way.Value) f.Type(c.ToString());
            Equal(wanted, f.TypedName, way.Key);
            f.Press(GameAction.Interact);
            Equal(wanted, f.PlayerName, way.Key + ", kept");
        }
        GameFlow g = AtMaker();
        g.Type("\u0301 1An\r\n\t\u001b2");
        Equal(" An", g.TypedName, "things that are not letters");
        g.Type(new string('â', 60));
        Equal(GameFlow.MaxNameLetters, g.TypedName.Length, "length");
        g.Type("\bâ");
        g.Type("\u0301");
        Check(g.TypedName.EndsWith("ấ"), "a tone on the last letter that fits");
    }

    static void MakerSaved() => WithStore(store =>
    {
        GameFlow f = AtMaker(store.MainPath);
        f.Type("Trần Độ");
        for (int row = 1; row < GameFlow.MakerRows; row++) f.Turn(row, -1);
        f.Press(GameAction.Interact);
        AppearanceRecipe chosen = f.Session.Appearance.Clone();
        f.World.BecomeOrigin("boat_child");
        f.World.Arrive();
        f.Press(GameAction.Save);
        Equal(f.T("ui.save.done"), f.Message, "saving");
        string first = File.ReadAllText(store.MainPath);
        GameFlow g = AtMaker(store.MainPath);
        g.Press(GameAction.Load);
        Check(g.Screen == GameScreen.Play && g.PlayerName == "Trần Độ" && CosmeticCatalog.Slots.All(s => g.Session.Appearance[s] == chosen[s]), "somebody else came back");
        g.Press(GameAction.Save);
        Equal(first, File.ReadAllText(store.MainPath), "saved again");

        // Written by the version before this screen, not made up here.
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v8.json"), store.MainPath, true);
        GameFlow old = AtMaker(store.MainPath);
        old.Press(GameAction.Load);
        Equal(old.T("ui.load.done"), old.Message, "the old save");
        AppearanceRecipe a = old.Session.Appearance;
        World w = old.World;
        Check(old.PlayerName == null && a.OuterId == "outer.wide_sleeve" && a.HairId == "hair.topknot" && w.Origin.Id == "fallen_disciple" && w.Pages == 1 && w.Years == w.Paths.StartYears - 6, "the old save lost something it had");
        Check(Wardrobe.Player(old.Catalog, a).Equals(Wardrobe.Self(true, true)), "the old save looks like somebody else");
        old.Press(GameAction.Inventory);
        old.Press(GameAction.SwapOutfit);
        old.Press(GameAction.Choice4);
        Check(old.Screen == GameScreen.Maker && !old.MakesNewLife, "no way to get a name");
        old.Type("Lê Vô Danh");
        old.Turn(2, 1);
        old.Press(GameAction.Interact);
        Check(old.Screen == GameScreen.Wardrobe && ReferenceEquals(w, old.World) && old.PlayerName == "Lê Vô Danh" && a.FaceId == "face.sharp" && a.HairId == "hair.topknot", "named later");
        old.Press(GameAction.Choice4);
        Equal(GameScreen.Wardrobe, old.Screen, "a name is chosen once");
        old.Press(GameAction.Save);
        old.Press(GameAction.Load);
        Equal("Lê Vô Danh", old.PlayerName, "kept");
    });

    static void MakerOnlyLooks()
    {
        CosmeticCatalog cat = Flow().Catalog;
        string art = Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json");
        var drawn = new HashSet<string>(File.ReadAllLines(art).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        var missing = new SortedSet<string>();
        List<string> Ids(string slot) => cat.Parts.Where(p => p.Slot == slot).Select(p => p.Id).ToList();
        foreach (string sex in Ids("sex")) foreach (string face in Ids("face")) foreach (string hair in Ids("hair")) foreach (string outer in Ids("outer"))
        {
            Look k = Wardrobe.Player(cat, new AppearanceRecipe { SexId = sex, FaceId = face, HairId = hair, OuterId = outer });
            foreach (Facing facing in Enum.GetValues(typeof(Facing)))
                for (Slot s = 0; s < Slot.Count; s++)
                {
                    string name = Puppet.SpriteOf(s, k, facing);
                    if (name != null && !drawn.Contains(name) && (!Puppet.Optional(s) || s == Slot.Eyes)) missing.Add(name);
                    if (s == Slot.Head && facing != Facing.Back && !drawn.Contains(name + "_shut")) missing.Add(name + "_shut");
                }
        }
        Equal("", string.Join(", ", missing), "never drawn");
        foreach (string slot in CosmeticCatalog.Slots)
            Equal(Ids(slot).Count, Ids(slot).Select(id => { var a = new AppearanceRecipe(); a[slot] = id; return Wardrobe.Player(cat, a); }).Distinct().Count(), "choices of " + slot + " that look the same");
    }
}
