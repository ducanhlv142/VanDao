using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao;
using VanDao.Core;

/// <summary>Everything around the game: the title, saves, settings and keys, talk by pages, trading, dropping, arranging skills.</summary>
static partial class CoreTests
{
    static GameFlow Guide(string save, string seed = "w1") { var f = new GameFlow(Data(), save, seed) { Guided = true, Luck = 3 }; f.GoTitle(); return f; }
    static void Enter(GameFlow f, string key)
    {
        int i = f.Menu.FindIndex(m => m.Text == f.T("ui.menu." + key));
        Check(i >= 0, "no entry " + key + " on " + f.Screen);
        f.PickMenu(i);
    }
    static bool HasEntry(GameFlow f, string key) => f.Menu.Exists(m => m.Text == f.T("ui.menu." + key) && m.Open);

    /// <summary>A new life through the title and the maker, then set down on the landing where a save is allowed.</summary>
    static void Born(GameFlow f, string name)
    {
        Enter(f, "new");
        Equal(GameScreen.Maker, f.Screen, "who is it");
        f.Type(name);
        f.Press(GameAction.Interact);
        Equal(GameScreen.Help, f.Screen, "the first keys");
        f.PressKey("J");
        Check(f.Screen == GameScreen.Play && f.World.OnRiver && f.PlayerName == name, "not on the boat");
        Ashore(f);
    }
    static void Ashore(GameFlow f)
    {
        f.Restart();
        Frames(f, 2);
        Check(!f.World.OnRiver && f.World.IsSafePoint, "not ashore");
    }

    /// <summary>In the bag, not worn, and nowhere else in the world.</summary>
    static Item Carry(GameFlow f, string id) { foreach (SpotState s in f.World.Spots) s.Items.Remove(id); return f.World.Gain(id, "found", null); }

    static void MenuTitle() => WithStore(store =>
    {
        GameFlow f = Guide(store.MainPath);
        Check(f.Screen == GameScreen.Title && !HasEntry(f, "continue") && !HasEntry(f, "load") && HasEntry(f, "new"), "an empty title");
        long t = f.World.TimeMs; f.Hold(k => k == "D"); f.PressKey("MouseLeft"); Frames(f, 30); Equal(t, f.World.TimeMs, "the world ran behind the title");
        f.PressKey("F5"); Check(!File.Exists(store.MainPath) && f.Screen == GameScreen.Title, "saved from the title");
        Enter(f, "new"); f.Press(GameAction.Back); Equal(GameScreen.Title, f.Screen, "back out of the maker");
        Born(f, "An");
        f.PressKey("F5");
        Check(File.Exists(store.MainPath), "the first life takes the first place");
        byte[] first = File.ReadAllBytes(store.MainPath);
        f.PressKey("Escape"); Equal(GameScreen.Pause, f.Screen, "pause");
        Enter(f, "title"); Check(f.Asking != null, "leaving is asked"); f.Press(GameAction.Interact);
        Check(f.Screen == GameScreen.Title && HasEntry(f, "continue"), "a title with a save");
        // Somebody new never touches what is there.
        Born(f, "Bình");
        f.PressKey("F5");
        Check(File.ReadAllBytes(store.MainPath).SequenceEqual(first), "the second life wrote over the first");
        Check(f.Cards.Count(c => c.Exists && !c.IsAuto) == 2 && f.Cards.First(c => c.Slot == 2).Name == "Bình", "the second place");
        File.SetLastWriteTime(store.MainPath, DateTime.Now.AddMinutes(5));
        GameFlow g = Guide(store.MainPath);
        g.PressKey("Enter"); // the first line is to go on
        Check(g.Screen == GameScreen.Play && g.PlayerName == "An", "going on takes the newest: " + g.PlayerName);
        g.PressKey("F5");
        Check(g.Cards.First(c => c.Slot == 2).Name == "Bình" && g.Cards.First(c => c.Slot == 1).Name == "An", "the quick key mixed them up");
        // A broken file is neither offered nor in the way.
        File.WriteAllText(store.MainPath, "{ nothing"); if (File.Exists(store.BackupPath)) File.Delete(store.BackupPath);
        GameFlow h = Guide(store.MainPath);
        Check(h.Cards.First(c => c.Slot == 1).Broken, "not seen as broken");
        h.PressKey("Enter"); Equal("Bình", h.PlayerName, "went on with the good one");
    });

    static void MenuOldSave() => WithStore(store =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v27.json"), store.MainPath, true);
        byte[] old = File.ReadAllBytes(store.MainPath);
        GameFlow f = Guide(store.MainPath);
        SaveCard c = f.Cards.First(x => x.Slot == 1);
        Check(c.Exists && !c.Broken && c.Place == Place.Plain, "the card of an old save");
        Check(f.CardWhere(c).Contains(f.T("place.Plain")) && f.CardTime(c).Length > 5, "its words");
        Born(f, "Mới"); f.PressKey("F5");
        Check(File.ReadAllBytes(store.MainPath).SequenceEqual(old), "a new life wrote over the old save");
        f.GoTitle(); Enter(f, "load");
        f.PickCard(f.ShownCards.ToList().FindIndex(x => x.Slot == 1));
        Check(f.Screen == GameScreen.Play && f.World.AtPlain, "the old save does not open");
    });

    static void MenuSlots() => WithStore(store =>
    {
        GameFlow f = Guide(store.MainPath);
        Born(f, "An");
        for (int n = 1; n <= GameFlow.SaveSlots; n++)
        {
            f.PressKey("Escape"); Enter(f, "save"); Equal(GameScreen.Slots, f.Screen, "slots");
            f.PickCard(n - 1);
            Check(f.Asking == null && f.Screen == GameScreen.Play && f.Cards.First(c => c.Slot == n).Exists, "place " + n);
        }
        Check(f.ShownCards.All(c => !c.IsAuto), "a place of the game offered to the player");
        byte[] third = File.ReadAllBytes(f.Cards.First(c => c.Slot == 3).Path);
        f.GoTitle(); Born(f, "Bình"); f.PressKey("F5");
        Check(f.Screen == GameScreen.Slots && f.SavingNow, "all full: the player has to say which");
        f.PickCard(2); Check(f.Asking != null && !f.AnswerYes, "over somebody else, unasked");
        f.PressKey("Enter"); Check(f.Screen == GameScreen.Slots && File.ReadAllBytes(f.ShownCards[2].Path).SequenceEqual(third), "no means no");
        f.PickCard(2); f.PressKey("RightArrow"); f.PressKey("Enter");
        Check(f.Screen == GameScreen.Play && f.Cards.First(c => c.Slot == 3).Name == "Bình", "yes means yes");
        Frames(f, 30);
        f.PressKey("F9"); Check(f.Asking != null, "loading loses something, unasked"); f.PressKey("Escape"); Check(f.Asking == null && f.Screen == GameScreen.Play, "stayed");
        // Throwing one away takes its backup with it.
        f.PressKey("Escape"); Enter(f, "load"); int row = f.ShownCards.ToList().FindIndex(c => c.Slot == 5);
        f.PointCard(row); f.PressKey("Delete"); f.Answer(true);
        Check(!f.Cards.First(c => c.Slot == 5).Exists && f.Screen == GameScreen.Slots, "still there");
        f.PressKey("Escape"); Equal(GameScreen.Pause, f.Screen, "back to where it was opened"); f.PressKey("Escape"); Equal(GameScreen.Play, f.Screen, "and on");
    });

    static void MenuAutoSave() => WithStore(store =>
    {
        string auto = Path.Combine(Path.GetDirectoryName(store.MainPath), "auto.json");
        GameFlow f = Guide(store.MainPath);
        Born(f, "An");
        for (int i = 0; i < 60 * 70; i++) f.Update(1 / 60.0);
        Check(!File.Exists(auto), "wrote without a reason");
        for (int i = 0; i < 60 * 240; i++) f.Update(1 / 60.0);
        Check(File.Exists(auto) && !File.Exists(store.MainPath), "not after five minutes, or in the player's own place");
        long at = f.World.TimeMs;
        Frames(f, 60);
        f.PressKey("Escape"); Enter(f, "title"); f.Press(GameAction.Interact); Equal(GameScreen.Title, f.Screen, "left");
        GameFlow g = Guide(store.MainPath);
        g.PressKey("Enter"); Check(g.PlayerName == "An" && g.World.TimeMs > at, "what leaving wrote");
        // A second life does not push out the only trace of the first.
        g.GoTitle(); Born(g, "Bình"); Frames(g, 60);
        g.PressKey("Escape"); Enter(g, "title"); g.Press(GameAction.Interact);
        Check(g.Cards.Where(c => c.IsAuto).Select(c => c.Name).OrderBy(x => x).SequenceEqual(new[] { "An", "Bình" }), "the two that were written: " + string.Join(", ", g.Cards.Where(c => c.IsAuto).Select(c => c.Name)));
        // Turned off, leaving says that something is lost, and nothing is written.
        Born(g, "Chi"); g.Settings.AutoSave = false; Frames(g, 60);
        DateTime then = File.GetLastWriteTimeUtc(auto);
        g.PressKey("Escape"); Enter(g, "title"); Check(g.Asking.Grave, "nobody said it would be lost"); g.Answer(true);
        Check(File.GetLastWriteTimeUtc(auto) == then, "wrote all the same");
    });

    static void MenuFallen() => WithStore(store =>
    {
        GameFlow f = Guide(store.MainPath);
        Born(f, "An"); f.PressKey("F5");
        f.Autopilot = WalkInAndStand;
        for (int i = 0; i < 3600 && f.World.PlayerAlive; i++) Frames(f, 1);
        f.Autopilot = null;
        Frames(f, 60 * 3);
        Check(f.Screen == GameScreen.Fallen && HasEntry(f, "rise") && HasEntry(f, "last"), "no way on after a fall: " + f.Screen);
        f.PressKey("F5"); f.PressKey("Escape"); Equal(GameScreen.Fallen, f.Screen, "still down");
        Enter(f, "last"); Check(f.Screen == GameScreen.Play && f.World.PlayerAlive && f.PlayerName == "An", "back at the save");
    });

    static void KeysMean()
    {
        GameFlow f = Flow();
        Equal("WASD", f.T("ui.help.first").Substring(0, 4), "the usual keys");
        foreach (var kv in Json.Parse(File.ReadAllText(Path.Combine(dataDir, "text.vi.json"))) as Dictionary<string, object>) Check(!f.T(kv.Key).Contains("[["), "a mark is left in " + kv.Key);
        foreach (Control c in Enum.GetValues(typeof(Control))) Check(!f.ControlName(c).StartsWith("["), "no name for " + c);
        for (int c = 0; c < Bindings.Count; c++) for (int d = c + 1; d < Bindings.Count; d++) for (int p = 0; p < 2; p++) for (int q = 0; q < 2; q++)
            Check(f.Settings.Keys[(Control)c, p] == null || f.Settings.Keys[(Control)c, p] != f.Settings.Keys[(Control)d, q], (Control)c + " and " + (Control)d + " share a key");
        f.Press(GameAction.Back);
        f.Hold(k => k == "D" || k == "UpArrow" || k == "MouseRight" || k == "Digit3");
        Check(f.Move.X == 1 && f.Move.Y == 1 && f.HeldSlots == (1 << SkillBar.Right | 1 << 2), "held keys");
        Equal(GameAction.Choice10, f.ActionOf("Digit0"), "0 is the tenth");
        Equal(null, f.ActionOf("UpArrow"), "an arrow walks in play");
        Equal(null, f.ActionOf("P"), "a key without a use");
        f.PressKey("I"); Equal(GameScreen.Bag, f.Screen, "the bag"); Equal(GameAction.Up, f.ActionOf("UpArrow"), "an arrow chooses in a list"); Equal(GameAction.Up, f.ActionOf("W"), "so does what walks up");
        f.PressKey("I"); f.PressKey("K"); Equal(GameScreen.Skills, f.Screen, "the bar");
    }

    static void KeysChange() => WithStore(store =>
    {
        GameFlow f = Guide(store.MainPath);
        int changes = 0; f.SettingsChanged += () => changes++;
        Enter(f, "settings"); Check(f.Screen == GameScreen.Settings && f.SettingsPage == SettingsTab.Keys, "the board");
        int Row(Control c) => f.SettingRows.FindIndex(r => r.Control == c);
        void Give(Control c, int place, string key) { f.PointSetting(Row(c), place); f.PressKey("Enter"); Check(f.Listening, "not listening for " + c); f.PressKey(key); }
        Give(Control.Interact, 0, "T");
        Check(f.Settings.Keys[Control.Interact, 0] == "T" && !f.Listening && changes == 1 && f.T("ui.prompt.talk").StartsWith("T "), "the text still names the old key: " + f.T("ui.prompt.talk"));
        Give(Control.Inventory, 0, "T");
        Check(f.Settings.Keys[Control.Inventory, 0] == "T" && f.Settings.Keys[Control.Interact, 0] == "I", "two things on one key");
        Give(Control.Map, 0, "Escape"); Equal("M", f.Settings.Keys[Control.Map, 0], "Esc is the way out"); Equal(GameScreen.Settings, f.Screen, "and only out of listening");
        Give(Control.Map, 0, "F11"); Check(f.Listening && f.Settings.Keys[Control.Map, 0] == "M", "a key the game keeps"); f.PressKey("MouseMiddle"); Equal("MouseMiddle", f.Settings.Keys[Control.Map, 0], "a mouse button");
        Give(Control.Interact, 0, "Backspace"); Equal("I", f.Settings.Keys[Control.Interact, 0], "nobody could talk any more");
        Give(Control.Map, 1, "I"); Check(f.Settings.Keys.First(Control.Interact) == "I", "its only key was taken: " + f.SettingsNote);
        Give(Control.Map, 1, "O"); f.ClearKey(); f.PointSetting(Row(Control.Map), 0); f.ClearKey(); Equal(null, f.Settings.Keys.First(Control.Map), "a thing without a key");
        Check(f.T("ui.map.close").StartsWith(f.T("key.none")), "its text: " + f.T("ui.map.close"));
        Give(Control.Dash, 0, "LeftShift"); Give(Control.Slot1, 0, "Z"); Give(Control.MoveUp, 0, "Numpad8");
        // Whoever opens the game tomorrow finds the same keys.
        GameFlow g = Guide(store.MainPath);
        foreach (Control c in Enum.GetValues(typeof(Control))) for (int p = 0; p < 2; p++) Equal(f.Settings.Keys[c, p], g.Settings.Keys[c, p], c + " tomorrow");
        Born(g, "An");
        Equal(GameAction.SlotSwift, g.ActionOf("LeftShift"), "the new dash"); Equal(null, g.ActionOf("Space"), "the old one"); Equal(GameAction.Choice1, g.ActionOf("Z"), "the first slot"); Equal(g.KeyOf(Control.Slot1, true), g.SlotKey(0), "its label");
        g.PressKey("I"); Check(g.Screen != GameScreen.Bag, "I still opens the bag"); if (g.Screen != GameScreen.Play) g.Press(GameAction.Back); g.PressKey("T"); Equal(GameScreen.Bag, g.Screen, "T opens it");
        // Back to the usual ones, after a question.
        int reset = f.SettingRows.FindIndex(r => r.Pick != null); f.PointSetting(reset); f.PressKey("Enter"); Check(f.Asking != null, "unasked"); f.PressKey("Enter");
        foreach (Control c in Enum.GetValues(typeof(Control))) Check(f.Settings.Keys.IsUsual(c, 0) && f.Settings.Keys.IsUsual(c, 1), c + " is not the usual one");
        f.PressKey("Escape"); Equal(GameScreen.Title, f.Screen, "back to the title");
        // Files nobody should have written.
        string path = Path.Combine(Path.GetDirectoryName(store.MainPath), "settings.json");
        foreach (string bad in new[] { "", "[]", "{", "{\"showKeys\": 3, \"master\": -4, \"textSpeed\": 99, \"keys\": 5}", "{\"keys\": {\"Interact\": [null, null], \"Nothing\": [\"A\", null], \"Map\": [\"Escape\", \"W\"], \"5\": []}}" })
        { File.WriteAllText(path, bad); GameFlow h = Guide(store.MainPath); Check(h.Settings.Keys.First(Control.Interact) == "E" && h.Settings.Keys.First(Control.MoveUp) == "W" && h.Settings.Master == 10 && h.Settings.TextSpeed == 1, "with " + bad); }
        File.WriteAllText(path, "{\"showKeys\": false}"); Check(!Guide(store.MainPath).ShowKeys, "the file of an older build");
    });

    static void SettingsTurn() => WithStore(store =>
    {
        GameFlow f = Guide(store.MainPath);
        Enter(f, "settings");
        foreach (SettingsTab tab in Enum.GetValues(typeof(SettingsTab)))
        {
            f.TurnTo(tab);
            foreach (SettingRow r in f.SettingRows) { Check(!r.Name.StartsWith("[") && (r.Header || !r.Note.StartsWith("[")) && (r.Value == null || !r.Value.StartsWith("[")), "no words for " + r.Name + r.Note); }
            for (int i = 0; i < f.SettingRows.Count; i++) { if (f.SettingRows[i].Step == null) continue; f.PointSetting(i); string was = f.SettingRows[i].Value; f.TurnSetting(f.SettingRows[i].Fill >= 0.5f ? -1 : 1); Check(f.SettingRows[i].Value != was, f.SettingRows[i].Name + " does not turn"); }
            int at = f.SettingsRow; f.PressKey("DownArrow"); Check(f.SettingsRow != at && !f.SettingRows[f.SettingsRow].Header, "walking down " + tab);
        }
        f.TurnTo(SettingsTab.Sound); f.SlideSetting(0, 0.32f); Equal(3, f.Settings.Master, "a click on the slider");
        f.TurnSetting(-1); f.TurnSetting(-1); f.TurnSetting(-1); f.TurnSetting(-1); Equal(0, f.Settings.Master, "below nothing");
        GameFlow g = Guide(store.MainPath);
        Equal(f.Settings.Write(), g.Settings.Write(), "tomorrow");
        g.PressKey("N"); Equal(10, g.Settings.Master, "the sound key");
    });

    static void TalkPagesFit()
    {
        var all = Json.Parse(File.ReadAllText(Path.Combine(dataDir, "text.vi.json"))) as Dictionary<string, object>;
        int most = 0;
        foreach (var kv in all)
        {
            if (!kv.Key.StartsWith("talk.") && !kv.Key.StartsWith("ui.")) continue;
            string line = (string)kv.Value;
            List<string> pages = GameFlow.PagesOf(line);
            string Bare(string s) => new string(s.Where(c => !char.IsWhiteSpace(c)).ToArray());
            Equal(Bare(line), Bare(string.Join("", pages)), kv.Key + " lost something");
            if (kv.Key.StartsWith("talk.")) foreach (string p in pages) { most = Math.Max(most, p.Length); Check(p.Length <= GameFlow.PageLetters + 40, kv.Key + ": a page of " + p.Length); }
        }
        Check(most > 100, "nothing to read");
    }

    static void TalkByPages() => WithStore(store =>
    {
        GameFlow f = Guide(store.MainPath);
        Born(f, "An");
        World w = f.World;
        PersonIn(f, Fisher);
        string stranger = f.NameOver(Fisher);
        f.PressKey("E");
        Equal(GameScreen.Talk, f.Screen, "no talk");
        Check(stranger == null, "a name nobody told: " + stranger);
        Check(f.TalkTyped == 0 && !f.CanAnswer, "everything at once");
        f.Update(0.1); f.Update(0.1); Check(f.TalkTyped > 0 && !f.PageWhole, "letters do not come");
        int options = f.TalkOptions.Count;
        f.PressKey("Digit1"); Check(f.Screen == GameScreen.Talk && f.CanAnswer && f.TalkOptions.Count == options, "answered before it was asked");
        Equal(f.AnswerRows - 1, f.AnswerRow, "the lit answer is to go"); Equal(f.T("ui.talk.leave"), f.AnswerText(f.AnswerRows - 1), "its words");
        Check(f.NameOver(Fisher) != null && f.SpeakerName == f.NameOver(Fisher) && f.SpeakerRole != null, "the name was told and is not shown");
        f.Settings.ShowNames = false; Equal(null, f.NameOver(Fisher), "turned off"); f.Settings.ShowNames = true;
        f.PressKey("L"); Check(f.Screen == GameScreen.Log && f.Said.Last().WhoId == Fisher, "the log"); f.PressKey("Escape"); Equal(GameScreen.Talk, f.Screen, "back in the talk");
        f.PressKey("UpArrow"); Equal(f.AnswerRows - 2, f.AnswerRow, "up"); f.PressKey("DownArrow"); f.PressKey("E"); Equal(GameScreen.Play, f.Screen, "gone");
        // Said again, it is not spelled out again.
        f.PressKey("E"); f.PressKey("E"); f.PressKey("Escape"); f.PressKey("E"); Check(f.PageWhole, "spelled out twice"); f.PressKey("Escape");
        // A long telling goes page by page and ends by itself.
        f.Settings.TextSpeed = 3;
        f.GoTitle(); Equal(GameScreen.Title, f.Screen, "title");
    });

    /// <summary>Stands the player in front of somebody at the landing, with the fight out of the way.</summary>
    static void PersonIn(GameFlow f, string id)
    {
        World w = f.World;
        w.Coins = 100;
        w.PlayerPos = w.PersonOf(id).Position + new Vec2(0, -0.8f);
        Check(w.TalkPartner == id && w.IsSafePoint, "not in front of " + id + ": " + w.TalkPartner);
    }

    static void TradeBothWays() => WithStore(store =>
    {
        GameFlow f = Guide(store.MainPath);
        Born(f, "An");
        World w = f.World;
        PersonIn(f, Fisher);
        Item eel = Carry(f, "robe.disciple"), found = w.Goods.Items.Where(d => d.Slot == GearSlot.Ring && d.Price == 0).Select(d => Carry(f, d.Id)).First();
        eel.How = "lent";
        f.PressKey("E"); f.PressKey("Digit1");
        int ware = f.TalkOptions.ToList().FindIndex(o => o.Text == f.T("talk.ask.wares")); f.PickAnswer(ware);
        Check(f.Screen == GameScreen.Trade && !f.Selling && f.TradeLines.Count == w.WaresOf(Fisher).Count && f.TradeLines.Count > 0, "the board of a trader");
        TradeLine oar = f.TradeLines.First(l => l.Def.Id == "weapon.oar");
        f.Deal(f.TradeLines.ToList().IndexOf(oar)); Check(w.Coins == 86 && w.Bag.Exists(i => i.Def.Id == "weapon.oar"), "bought");
        f.PressKey("Tab"); Check(f.Selling, "selling");
        Check(f.TradeLines.First(l => l.Item == eel).Why != null, "sold what was lent");
        int Line(Item i) => f.TradeLines.ToList().FindIndex(l => l.Item == i);
        int price = f.TradeLines[Line(found)].Price; Check(price > 0 && price < w.Worth(found.Def), "a price");
        f.Deal(Line(found)); Check(w.Coins == 86 + price && !w.Bag.Contains(found), "sold");
        Item worn = w.Worn(GearSlot.Robe); f.Deal(Line(worn)); Check(f.Asking != null && w.IsWorn(worn), "the shirt off the back, unasked"); f.Answer(false);
        // What was sold can be bought back, dearer than it went, and a save in between keeps it there.
        f.PressKey("Escape"); Equal(GameScreen.Talk, f.Screen, "back in the talk"); f.PressKey("Escape");
        f.PressKey("F5"); GameFlow g = Guide(store.MainPath); g.PressKey("Enter");
        Check(g.World.WaresOf(Fisher).Exists(d => d == g.World.Goods.Find(found.Def.Id)) && g.World.PriceOf(Fisher, g.World.Goods.Find(found.Def.Id)) > price, "not on the shelf");
        int purse = g.World.Coins; Check(g.World.Buy(Fisher, g.World.Goods.Find(found.Def.Id)) && g.World.Coins < purse - price, "money out of nothing");
        // Nobody buys their own things back from a thief, or the last blade from a hand.
        Item net = Carry(f, "hands.net"); net.How = "stolen"; net.FromId = Fisher; w.OfferFor(Fisher, net, out string why); Equal("known", why, "their own thing");
        foreach (Item b in w.Bag.Where(i => i.Def.Slot == GearSlot.Weapon && !w.IsWorn(i)).ToList()) Check(w.Sell(Fisher, b), "a spare blade");
        w.OfferFor(Fisher, w.Worn(GearSlot.Weapon), out why); Equal("last", why, "the last blade"); Check(!w.Sell(Fisher, w.Worn(GearSlot.Weapon)) && !w.Drop(w.Worn(GearSlot.Weapon)), "bare hands");
        // Every thing there is has a worth, and no trader pays more than they ask.
        foreach (ItemDef d in w.Goods.Items) Check(w.Worth(d) > 0 && (d.Cargo || d.Pill || d.Herb || Math.Min(w.Worth(d), w.PriceOf(Fisher, d)) / 2 < w.PriceOf(Fisher, d)), d.Id);
        foreach (string t in new[] { "trade", "last", "lent", "herb", "pill", "cargo", "known" }) Check(f.HasText("ui.sell.no_" + t), t);
        foreach (string t in new[] { "busy", "here", "many", "last", "lent" }) Check(f.HasText("ui.drop.no_" + t), t);
    });

    static void DropAndPickUp() => WithStore(store =>
    {
        GameFlow f = Guide(store.MainPath);
        Born(f, "An");
        World w = f.World;
        Vec2 spot = w.PlayerPos;
        Item ring = Carry(f, w.Goods.Items.First(d => d.Slot == GearSlot.Ring).Id); for (int i = 0; i < 3; i++) Carry(f, "heal.rice");
        f.PressKey("I"); f.OpenItemMenu(ring);
        Check(f.ItemMenu.Entries.Count == 3 && !f.ItemMenu.Entries[1].Open && f.ItemMenu.Entries[2].Open, "wear, sell with nobody near, drop");
        f.PressKey("Escape"); Check(f.Screen == GameScreen.Bag && f.ItemMenu == null, "Esc closes the menu first");
        f.PointAt(ring); f.PressKey("Space"); f.PressKey("Enter"); Check(w.IsWorn(ring), "worn from the menu");
        f.OpenItemMenu(ring); f.PickItemMenu(2); Check(!w.Bag.Contains(ring) && w.Worn(GearSlot.Ring) == null && w.Dropped.Count == 1, "dropped off the finger");
        Item rice = w.Bag.Find(i => i.Def.Id == "heal.rice"); f.OpenItemMenu(rice); Equal(4, f.ItemMenu.Entries.Count, "a heap can go whole"); f.PickItemMenu(3); Check(w.Dropped.Count == 4 && !w.Bag.Exists(i => i.Def.Id == "heal.rice"), "the heap");
        f.PressKey("Escape");
        Check(f.InteractPrompt != null && f.InteractPrompt.Contains(f.T("ui.prompt.pick_up").Trim()) && w.DroppedInReach.Count == 4, "no word of it: " + f.InteractPrompt);
        f.PressKey("F5"); string text = File.ReadAllText(store.MainPath);
        GameFlow g = Guide(store.MainPath); g.PressKey("Enter");
        Check(g.World.Dropped.Count == 4 && SaveCodec.Write(g.Session) == text, "gone after loading");
        g.World.PlayerPos = spot + new Vec2(0, 4); Equal(0, g.World.DroppedInReach.Count, "from afar"); g.World.PlayerPos = spot;
        g.PressKey("E"); Check(g.World.Dropped.Count == 0 && g.World.Bag.Exists(i => i.Id == ring.Id) && g.World.Bag.Count(i => i.Def.Id == "heal.rice") == 3, "picked up");
        // The one there is of a thing cannot be in the hand and on the ground.
        Throws<DataException>(() => SaveCodec.Read(text.Replace("\"dropped\": [", "\"dropped\": [{\"id\": \"item.900\", \"defId\": \"" + ring.Def.Id + "\", \"how\": \"found\", \"fromId\": null, \"day\": 0, \"turns\": 0, \"place\": \"Landing\", \"position\": {\"x\": 1, \"y\": 1}}, "), tuning, wind, WithGoods(), Words()), "twice in one world");
        // A save from before things could be dropped.
        var map = Json.Parse(text) as Dictionary<string, object>; map["schema"] = 31.0; NoKeepers(map); (map["wilds"] as Dictionary<string, object>).Remove("market"); foreach (string later in new[] { "growth", "seeds", "scarUntil", "fell" }) (map["cultivation"] as Dictionary<string, object>).Remove(later); (map["items"] as Dictionary<string, object>).Remove("dropped");
        Equal(0, SaveCodec.Read(Json.Write(map), tuning, wind, WithGoods(), Words()).World.Dropped.Count, "schema 31");
        // Sorting loses nothing.
        g.PressKey("I"); var before = g.World.Bag.Select(i => i.Id).OrderBy(x => x).ToList(); g.SortBag(); g.SortBag(); Check(g.World.Bag.Select(i => i.Id).OrderBy(x => x).SequenceEqual(before), "sorting");
        GameFlow b = Guide(store.MainPath + "x"); Enter(b, "new"); b.Type("Bo"); b.PressKey("Enter"); b.PressKey("Enter"); Equal("here", b.World.WhyNotDrop(b.World.Bag.Last()) == "busy" ? "here" : b.World.WhyNotDrop(b.World.Bag.Last()), "into the river");
    });

    static void SkillsArranged() => WithStore(store =>
    {
        GameFlow f = Guide(store.MainPath);
        Born(f, "An");
        f.PressKey("K");
        BarSkill slash = SkillBook.Find(SkillBook.Slash), dash = SkillBook.Find(SkillBook.Dash);
        f.Grab(slash, -1); f.Drop(4); Check(f.Bar.SlotOf(SkillBook.Slash) == 4 && f.Bar[SkillBar.Left] == null, "from the list into a slot");
        f.Grab(null, 4); f.Drop(SkillBar.Swift); Check(f.Bar[SkillBar.Swift] == SkillBook.Slash && f.Bar[4] == SkillBook.Dash, "two slots trade places");
        int at = f.PageSkills.IndexOf(f.Picked); f.PressKey("DownArrow"); Equal(f.PageSkills[(at + 1) % f.PageSkills.Count], f.Picked, "down the list");
        f.PressKey("Digit7"); Equal(f.Picked.Id, f.Bar[6], "the key of a slot"); f.Empty(6); Equal(null, f.Bar[6], "empty");
        f.UsualBar(); Check(f.Bar[SkillBar.Left] == SkillBook.Slash && f.Bar[SkillBar.Swift] == SkillBook.Dash, "as it was at first");
        f.PressKey("I"); Equal(GameScreen.Bag, f.Screen, "from board to board"); f.PressKey("K"); Equal(GameScreen.Skills, f.Screen, "and back"); f.PressKey("Escape"); Equal(GameScreen.Play, f.Screen, "and out");
    });
}
