using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static readonly string[] Origins = { "boat_child", "fallen_disciple", "river_blood" };

    static GameFlow OnBoat(string save = "no-such-folder/slot.json")
    {
        var f = new GameFlow(Data(), save, "w1");
        f.BeginStory();
        Equal(GameScreen.Help, f.Screen, "the first screen");
        f.Press(GameAction.Back);
        Check(f.World.OnRiver && f.World.Origin == null && f.StandingLine == null, "not on the boat");
        return f;
    }

    static void Whole(string line) => Check(line.Length > 0 && !line.Contains("{") && !line.Contains("["), "unfinished line: " + line);

    /// <summary>Walks to a thing on the boat and uses it. Returns what the board then says, if it opened.</summary>
    static string Touch(GameFlow f, RiverThing what, Vec2 at)
    {
        Walk(f, at);
        f.Autopilot = Idle;
        Equal(what, f.World.ThingInReach, "within reach");
        Whole(f.InteractPrompt);
        f.Press(GameAction.Interact);
        if (f.Screen != GameScreen.Talk) return null;
        Check(f.TalkingTo == null && f.TalkTitle.Length > 0 && f.TalkOptions.Count == 0, "somebody answered");
        string s = f.TalkLine;
        Whole(s);
        f.Press(GameAction.Interact);
        Equal(GameScreen.Play, f.Screen, "after looking");
        return s;
    }

    static string TellLuc(GameFlow f, string option)
    {
        Walk(f, f.World.FerrymanAt + new Vec2(-0.5f, 0));
        f.Autopilot = Idle;
        f.Press(GameAction.Interact);
        Equal(World.FerrymanId, f.TalkingTo, "who answers");
        Whole(f.TalkLine);
        int n = f.TalkOptions.ToList().FindIndex(o => o.Text == f.T(option));
        Check(n >= 0, option + " was not offered");
        f.Press(GameAction.Choice1 + n);
        string s = f.TalkLine;
        Whole(s);
        f.Press(GameAction.Interact);
        return s;
    }

    static GameFlow Ashore(string origin, bool hide, string save = "no-such-folder/slot.json")
    {
        GameFlow f = OnBoat(save);
        World w = f.World;
        TellLuc(f, "talk.ask.origin." + origin);
        Equal(origin, w.Origin.Id, "origin");
        for (int i = 0; i < 3000 && !w.RedInSight; i++) Frames(f, 1);
        Whole(f.ErrandLine);
        if (hide) { Touch(f, RiverThing.Lantern, w.Opening.Lantern); Check(w.LanternCovered, "still bright"); }
        for (int i = 0; i < 3000 && !w.CanLand; i++) Frames(f, 1);
        Check(w.Heard.Contains("red_hid") == hide && w.Heard.Contains("red_saw") != hide, "what the red boat saw");
        Touch(f, RiverThing.Shore, w.Opening.Bow);
        Check(w.AtLanding && w.PlayerPos.Equals(w.Origin.Start) && w.Duelist == DuelistState.Idle && w.IsSafePoint, "not ashore in peace");
        return f;
    }

    static void OpeningBoat()
    {
        GameFlow f = OnBoat();
        World w = f.World;
        foreach (Vec2 way in new[] { new Vec2(1, 1), new Vec2(-1, -1) })
        {
            f.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos + way, Move = way, Press = Command.Dash };
            Frames(f, 300);
            Check(w.PlayerPos.X >= w.Opening.DeckMin.X && w.PlayerPos.X <= w.Opening.DeckMax.X && w.PlayerPos.Y >= w.Opening.DeckMin.Y && w.PlayerPos.Y <= w.Opening.DeckMax.Y, "fell in at " + w.PlayerPos);
        }
        Check(!w.CanLand && w.RedBoat < 0, "the river moved on before anybody spoke");
        string before = Touch(f, RiverThing.Bundle, w.Opening.Bundle);
        Touch(f, RiverThing.Seat, w.Opening.Seat);
        Touch(f, RiverThing.Mark, w.Opening.Mark);
        foreach (Place to in Enum.GetValues(typeof(Place))) Check(!w.CanTravelTo(to), "rowed away to " + to);
        f.Press(GameAction.Save);
        Equal(f.T("ui.save.river"), f.Message, "saving on the river");

        TellLuc(f, "talk.ask.origin.silent");
        Check(w.Origin != null, "the river did not decide");
        Check(Touch(f, RiverThing.Bundle, w.Opening.Bundle) != before, "the bundle says nothing new");
        TellLuc(f, "talk.ask.mark");

        // Covered and uncovered again before they come close is not covered.
        for (int i = 0; i < 3000 && !w.RedInSight; i++) Frames(f, 1);
        Touch(f, RiverThing.Lantern, w.Opening.Lantern);
        Touch(f, RiverThing.Lantern, w.Opening.Lantern);
        for (int i = 0; i < 3000 && !w.CanLand; i++) Frames(f, 1);
        Check(w.Heard.Contains("red_saw"), "hidden by a lamp that was burning");
        f.Press(GameAction.Back);
        f.Press(GameAction.Retry);
        Check(f.World.OnRiver && f.World.Origin == null && f.Screen == GameScreen.Play, "starting over did not start on the boat");
        Check(Enumerable.Range(1, 60).Select(t => { var x = Settled(); x.TimeMs = t * 370; return x.OriginByChance(); }).Distinct().Count() == 3, "chance never picks somebody");
    }

    static void OpeningOrigins()
    {
        foreach (string origin in Origins)
            foreach (bool yes in new[] { true, false })
            {
                GameFlow f = Ashore(origin, yes);
                World w = f.World;
                OriginDef o = w.Origin;
                Equal(w.Paths.StartCoins + (yes ? w.Opening.HiddenCoins : 0), w.Coins, origin + " coins");
                Equal(w.Paths.StartYears, w.Years, origin + " years");
                Equal(f.T("ui.story.kin." + origin), f.ErrandLine, "what to do");
                Frames(f, 120);
                Equal(DuelistState.Idle, w.Duelist, "attacked while standing where the story put them");

                // Losing the first fight gives back the same afternoon, not another life.
                f.Autopilot = x => x.Wounds.Count == 0 || x.PlayerAlive ? Aim(x, Command.None, x.Duelist == DuelistState.Idle ? (x.DuelistPos - x.PlayerPos).NormalizedOr(Vec2.Zero) : Vec2.Zero) : Idle(x);
                for (int i = 0; i < 6000 && f.World.PlayerAlive; i++) Frames(f, 1);
                Check(!f.World.PlayerAlive, "survived standing still");
                f.Press(GameAction.Retry);
                Check(!ReferenceEquals(w, f.World) && f.World.Origin == o && f.World.AtLanding && f.World.PlayerPos.Equals(o.Start) && f.World.Coins == w.Coins && f.World.Heard.SetEquals(w.Heard), "a retry changed who they are");
                w = f.World;

                MakePeace(f);
                f.Autopilot = Idle;
                Frames(f, 300);
                w.PlayerHp = 100;
                int coins = w.Coins, hp = w.PlayerHp;
                string kin = "talk.kin." + origin;
                if (!yes) Choose(f, o.KinId, kin + ".open", kin + ".say_no"); else Choose(f, o.KinId, kin + ".open", kin + ".say_yes");
                Check(!w.KinPending && w.Coins == coins + (yes ? o.YesGain - o.YesCoins : 0) && w.PlayerHp == hp - (yes ? o.YesHp : 0), origin + ": the price");
                Equal(yes, Offered(f, o.KinId, "talk.ask.lender." + origin), origin + ": the rest of the story at once");

                if (!yes)
                {
                    // Seen by the red boat: Luc Nghi can read what they threw.
                    Pick(f, World.FerrymanId, "talk.ask.red_paper");
                    Check(w.KnowsTemple, "the paper names nothing");
                }
                else Pick(f, Herbalist, "talk.ask.temple");
                Pick(f, World.FerrymanId, "talk.ask.to_temple");
                Ask(f, Abbot); // the first time he says his name as well
                Equal(f.T(yes ? "talk.abbot.waiting" : "talk.abbot.expected"), Ask(f, Abbot), "whether they were expected");
                Choose(f, Novice, "talk.ask.novice_age");
                Equal(yes, Offered(f, Novice, "talk.ask.red_boat"), "a boat without a light");
                if (yes) Choose(f, Novice, "talk.ask.red_boat");
                Choose(f, Abbot, "talk.ask.matters", "talk.ask.nameless_lamp");
                Check(w.CanNameLamp && !w.CanNameLender, "a name nobody has told them");

                Pick(f, World.FerrymanId, "talk.ask.landing");
                Equal(f.T("ui.story.lender"), f.ErrandLine, "whom to ask");
                Choose(f, o.KinId, "talk.ask.lender." + origin);
                string lender = f.Session.Names.Of(o.LenderId).BirthName;
                Pick(f, World.FerrymanId, "talk.ask.to_temple");
                int years = w.Years;
                Choose(f, Abbot, "talk.ask.matters", "talk.ask.wick", "talk.ask.name_later");
                Check(w.CanNameLender, "waiting closed the matter");
                string line = Choose(f, Abbot, "talk.ask.matters", "talk.ask.wick", yes ? "talk.ask.name_lender" : "talk.ask.name_self");
                Check(yes == line.Contains(lender) && w.Watched == yes && w.Years == years + (yes ? 0 : w.Opening.LampYears) && !w.CanNameLamp, origin + ": naming, " + line);
                Pick(f, World.FerrymanId, "talk.ask.landing");
                Choose(f, World.FerrymanId, "talk.ask.boat_now");
                Check(f.ErrandLine == null, "still something to do: " + f.ErrandLine);
            }
    }

    static void OpeningGivesAndTakes()
    {
        World As(string origin) { World w = Settled(); w.BecomeOrigin(origin); return w; }
        foreach (string origin in Origins)
        {
            World a = As(origin), b = Settled();
            Check(a.Coins == b.Coins && a.Years == b.Years && a.Pages == b.Pages && a.KnowsVein == b.KnowsVein && a.KnowsTemple == b.KnowsTemple && a.MaxHp == b.MaxHp && a.PlayerHp == b.PlayerHp && a.MaxQi == b.MaxQi && a.QiMilli == b.QiMilli && a.Realm == b.Realm && a.Progress == b.Progress, origin + " starts with more or less than others");
        }
        World twice = As("boat_child");
        int had = twice.Coins;
        twice.BecomeOrigin("river_blood");
        Check(twice.Origin.Id == "boat_child" && twice.Coins == had, "two pasts");

        int Sat(string origin, bool room)
        {
            World w = As(origin);
            w.Coins = 100;
            if (room) { w.UseRoom(); return w.Progress; }
            w.LearnOfVein(); w.TravelTo(Place.Reeds); w.PlayerPos = w.Paths.Vein;
            w.SitAtVein(out bool _);
            return w.Progress;
        }
        foreach (bool room in new[] { true, false }) Check(Sat("river_blood", room) > 0 && Origins.Select(o => Sat(o, room)).Distinct().Count() == 1, "blood changes how fast somebody learns");
        World d = As("fallen_disciple");
        d.ReadRules(); d.TrialPassed = true; d.Join();
        Equal(1, d.Pages, "the first page is still given");

        int Turned(bool named)
        {
            World w = As("boat_child");
            w.Heard.Add("lamp_paid"); w.Heard.Add("lender");
            if (named) w.NameLamp(true); w.LearnOfVein();
            w.TravelTo(Place.Reeds);
            w.PlayerPos = w.Paths.Vein;
            int n = 0;
            for (int i = 0; i < 60 && w.CanSitAtVein; i++) { w.SitAtVein(out bool backlash); if (backlash) n++; }
            return n;
        }
        Check(Turned(false) > 0, "never turned at all");
        Equal(0, Turned(true), "nobody kept watch");
    }

    static void OpeningSaved() => WithStore(store =>
    {
        GameFlow f = Ashore("river_blood", false, store.MainPath);
        f.Press(GameAction.Save);
        Equal(f.T("ui.save.done"), f.Message, "saving ashore");
        string first = File.ReadAllText(store.MainPath);
        var g = new GameFlow(Data(), store.MainPath, "another");
        g.BeginStory();
        g.Press(GameAction.Load);
        Check(g.World.Origin.Id == "river_blood" && g.World.Coins == f.World.Coins && g.World.Years == f.World.Years && g.World.Heard.Contains("red_saw"), "somebody else came back");
        g.Press(GameAction.Save);
        Equal(first, File.ReadAllText(store.MainPath), "saved again");
        Throws<DataException>(() => SaveCodec.Read(first.Replace("\"river_blood\"", "\"nobody\""), tuning, wind, Folk(), Words()), "an unknown origin");
        Throws<DataException>(() => SaveCodec.Read(first.Replace("\"Landing\"", "\"Crossing\""), tuning, wind, Folk(), Words()), "a save on the river");

        // Written by the version before the boat, not made up here.
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v5.json"), store.MainPath, true);
        var old = new GameFlow(Data(), store.MainPath, "w3");
        old.BeginStory();
        old.Press(GameAction.Load);
        World w = old.World;
        Check(w.Origin == null && w.AtLanding && w.HasStrip && w.KnowsTemple && w.KnowsVein && w.RulesRead && w.Day == 1 && old.Message == old.T("ui.load.done"), "the old save: " + old.Message);
        int coins = w.Coins;
        Choose(old, World.FerrymanId, "talk.ask.recall", "talk.ask.origin.fallen_disciple");
        Check(w.Origin.Id == "fallen_disciple" && w.Pages == 0 && w.Coins == coins, "remembering");
        Choose(old, Porter, "talk.kin.fallen_disciple.open", "talk.kin.fallen_disciple.say_no");
        old.Press(GameAction.Save);
        old.Press(GameAction.Load);
        Check(old.World.Origin.Id == "fallen_disciple" && !old.World.KinPending, "forgotten again");
    });

    static void OpeningText()
    {
        GameFlow f = Flow();
        var needed = new List<string>();
        foreach (string o in Origins)
            needed.AddRange(new[] { "ui.river.bundle.", "ui.river.arrive.", "ui.story.kin.", "talk.river.told.", "talk.luc_nghi.recall.", "talk.luc_nghi.boat_two.", "talk.ask.origin.", "talk.ask.lender." }.Select(k => k + o)
                .Concat(new[] { "meet", "open", "ask", "say_yes", "say_no", "yes", "no", "lender" }.Select(k => "talk.kin." + o + "." + k)));
        foreach (string t in new[] { "bundle", "mark", "seat", "lantern", "uncover", "shore" }) needed.Add("ui.prompt.river." + t);
        needed.AddRange(new[] { "ui.river.red_hid", "ui.river.red_saw", "ui.river.bundle.none" });
        Equal("", string.Join(", ", needed.Where(k => !f.HasText(k))), "missing text");
    }
}
