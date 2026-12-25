using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static string Slots(SkillBar b) => string.Join(" ", Enumerable.Range(0, SkillBar.Count).Select(i => b[i] ?? "-"));

    static void BarLearnsAndFires()
    {
        GameFlow f = Started();
        const string First = "qi.draw - - - - - - - - - sword.slash sword.returning_wind body.dash";
        Equal(First, Slots(f.Bar), "a new player's bar");
        f.Move = Vec2.Zero;
        f.AimPoint = f.World.PlayerPos + new Vec2(0, -3);
        f.Press(GameAction.SlotLeft); Frames(f, 2);
        Equal(PlayerAction.SlashWindup, f.World.Action, "left button");
        Frames(f, 60);
        f.Press(GameAction.SlotSwift); Frames(f, 2);
        Equal(PlayerAction.Dash, f.World.Action, "dash key");
        SkillFace dash = f.FaceOf(SkillBook.Find(SkillBook.Dash));
        Check(!dash.Ready && dash.Cooling > 0.9f && dash.LeftMs > 1000, "the dash slot does not cool");
        Frames(f, 90);
        Check(f.FaceOf(SkillBook.Find(SkillBook.Dash)).Ready, "the dash slot never came back");
        f.Press(GameAction.Choice5); Frames(f, 2);
        Check(f.World.Action == PlayerAction.None && f.Message == f.T("ui.slot.empty"), "an empty slot did something");

        f.World.Realm = Realm.Foundation; Frames(f, 1);
        Equal(SkillBook.Circuit, f.Bar[1], "a learned skill has no slot");
        f.Press(GameAction.Choice2); Frames(f, 2);
        Equal(Circuit.Shell, f.World.Circuit, "key 2 turned nothing");
        f.Press(GameAction.Circuit); Frames(f, 2);
        Equal(Circuit.Edge, f.World.Circuit, "X stopped working");
        f.World.Realm = Realm.Core; Frames(f, 1);
        Equal(SkillBook.Core, f.Bar[2], "the core has no slot");
        foreach (BarSkill s in SkillBook.All) { Whole(f.NameOf(s)); Whole(f.NoteOf(s)); }

        f.Restart(); // the way it was arranged stays, what was learned does not
        Check(f.Bar[1] == SkillBook.Circuit && f.SkillAt(1) == null, "a skill nobody has learned works");
    }

    static void BarRearranged()
    {
        GameFlow f = Started();
        f.Press(GameAction.Skills);
        Equal(GameScreen.Skills, f.Screen, "K");
        long time = f.World.TimeMs;
        Equal(SkillBook.Slash, f.Picked.Id, "first choice");
        f.Press(GameAction.SwapOutfit);
        Equal(SkillBook.ReturningWind, f.Picked.Id, "next choice");
        f.Press(GameAction.Choice10);
        Check(f.Bar[9] == SkillBook.ReturningWind && f.Bar[SkillBar.Right] == null, "key 0");
        f.Press(GameAction.Choice1);
        Check(f.Bar[0] == SkillBook.ReturningWind && f.Bar[9] == SkillBook.Draw, "two skills trade places");
        f.Grab(SkillBook.Find(SkillBook.Dash), -1); f.Drop(SkillBar.Right);
        Check(f.Bar[SkillBar.Right] == SkillBook.Dash && f.Bar[SkillBar.Swift] == null && f.Picked.Id == SkillBook.Dash, "dragged from the list");
        f.Grab(null, SkillBar.Right); f.Drop(4);
        Check(f.Bar[4] == SkillBook.Dash && f.Bar[SkillBar.Right] == null, "dragged from slot to slot");
        f.Grab(null, 6); f.Drop(6);
        Equal(6, f.Bar.SlotOf(SkillBook.Dash), "a click puts the chosen skill there");
        f.Grab(null, 6); f.Drop(-1);
        Equal(6, f.Bar.SlotOf(SkillBook.Dash), "dropped on nothing");
        f.Empty(SkillBar.Left);
        Check(f.Bar[SkillBar.Left] == null, "emptied");
        for (int i = 0; i < 20; i++) { f.Press(GameAction.SwapOutfit); Check(f.Picked.Known(f.World), "offers " + f.Picked.Id + " before it is learned"); }
        Frames(f, 10);
        Equal(time, f.World.TimeMs, "time ran behind the board");
        f.Press(GameAction.Skills);
        Equal(GameScreen.Play, f.Screen, "closed");
        Frames(f, 10);
        Check(f.Bar.SlotOf(SkillBook.Slash) < 0, "a skill that was taken off came back");
        f.Press(GameAction.SlotLeft); Frames(f, 2);
        Equal(PlayerAction.None, f.World.Action, "an emptied button still cuts");
        f.Press(GameAction.Choice1); Frames(f, 2);
        Equal(PlayerAction.CastWindup, f.World.Action, "the sword under key 1");
        f.Empty(0); f.Grab(null, 0); f.Drop(3);
        Equal(SkillBook.ReturningWind, f.Bar[0], "the board worked while closed");
    }

    static void BarHeldKey()
    {
        GameFlow f = Started();
        Frames(f, 3);
        f.Press(GameAction.Choice1); f.HeldSlots = 1; Frames(f, 5);
        Check(f.World.Drawing, "holding key 1 draws nothing");
        f.HeldSlots = 0; Frames(f, 2);
        Check(!f.World.Drawing, "still drawing after the key came up");
        f.HeldSlots = 1; Frames(f, 5);
        Check(!f.World.Drawing, "a key that was down before counts");
        f.Press(GameAction.Choice1); Frames(f, 3);
        f.Press(GameAction.Back); f.Press(GameAction.Back); Frames(f, 3);
        Check(!f.World.Drawing, "drawing went on through a pause");
        f.Draw = true; Frames(f, 3);
        Check(f.World.Drawing, "F stopped working");
    }

    static void BarSaved() => WithStore(store =>
    {
        GameFlow f = Started(store.MainPath);
        f.Press(GameAction.Skills);
        f.Press(GameAction.Choice7);
        f.Empty(SkillBar.Swift);
        f.Press(GameAction.Skills);
        f.Press(GameAction.Back);
        f.Press(GameAction.Choice1);
        Check(!f.ShowKeys, "the setting did not turn");
        f.Press(GameAction.Back);
        f.Press(GameAction.Save);
        Equal(f.T("ui.save.done"), f.Message, "saving");
        var g = new GameFlow(Data(), store.MainPath, "another");
        Check(!g.ShowKeys, "the setting was forgotten");
        g.Press(GameAction.Load); Frames(g, 5);
        Equal(Slots(f.Bar), Slots(g.Bar), "loaded");
        Check(g.Bar[6] == SkillBook.Slash && g.Bar[SkillBar.Swift] == null, "arranged");

        string text = File.ReadAllText(store.MainPath);
        Throws<DataException>(() => SaveCodec.Read(text.Replace("\"qi.draw\"", "\"qi.nothing\""), tuning, wind, Folk(), Words()), "an unknown skill");
        Throws<DataException>(() => SaveCodec.Read(text.Replace("\"qi.draw\"", "\"sword.slash\""), tuning, wind, Folk(), Words()), "one skill twice");

        File.WriteAllText(Path.Combine(Path.GetDirectoryName(store.MainPath), "settings.json"), "{ broken");
        Check(new GameFlow(Data(), store.MainPath).ShowKeys, "a broken settings file");

        // Written by the version before the bar, not made up here.
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v7.json"), store.MainPath, true);
        GameFlow old = Started(store.MainPath);
        old.Press(GameAction.Load);
        Equal(old.T("ui.load.done"), old.Message, "the old save");
        Equal("qi.draw qi.circuit qi.core - - - - - - - sword.slash sword.returning_wind body.dash", Slots(old.Bar), "the old save's bar");
        Equal(Realm.Core, old.World.Realm, "the old save's realm");
    });
}
