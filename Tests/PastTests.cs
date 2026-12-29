using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

/// <summary>The player's own story over the three wide lands, and what stays when it is told.</summary>
static partial class CoreTests
{
    static readonly string[] PastEnds = { World.PastAnswered, World.PastKept, World.PastGiven };
    static bool OffersNow(GameFlow f, string key) => f.TalkOptions.Any(o => o.Text.StartsWith(f.T(key).Split('{')[0]));

    /// <summary>Outside the dike, somebody from somewhere, with the mound behind them. lamp: "" not named yet, "lender" or "self".</summary>
    static GameFlow WithPast(string origin, string lamp = "", string seed = "w1", string save = "no-such-folder/slot.json")
    {
        GameFlow f = Over(Place.Plain, seed, save); World w = f.World;
        w.BecomeOrigin(origin);
        w.Hear("kin_no"); w.Hear("lender"); w.LearnOfTemple();
        if (lamp != "") { w.Hear("lamp_paid"); w.NameLamp(lamp == "lender"); Check(w.LenderGone == (lamp == "self"), "the lamp"); }
        return f;
    }
    static void SeeGrave(GameFlow f, bool takes) { World w = f.World; w.Hear("saw_grave"); w.Hear("mound_told"); w.Hear(takes ? "grave_took" : "grave_left"); }

    static void FindClue(GameFlow f, string clue)
    {
        World w = f.World;
        if (clue == "past.knock") { Out2(f, Place.Plain); OpenEye(f, 0, "ui.past.do_knock"); }
        else if (clue == "past.sea") { Out2(f, Place.Coast); Spring(f); Quiet(f); TouchSea(f, "steps", "ui.past.do_sea"); }
        else { Out2(f, Place.Town); Knock(f, "archive", "ui.past.do_book"); Check(f.TalkLine.Contains(f.Session.Names.Of(w.Origin.LenderId).BirthName), "nobody signed"); }
        Whole(f.TalkLine); CloseBoard(f);
        Check(w.Heard.Contains(clue), clue + " was not learned");
    }

    static void KnockThree(GameFlow f)
    {
        World w = f.World; Home(f);
        var heard = new List<GameEvent>(); Action listen = () => heard.AddRange(w.Events.Where(e => e.Kind == EventKind.Murmured)); f.AfterTick += listen;
        Stand(f, w.Opening.Dock.Grave + new Vec2(-0.3f, 0.5f)); Check(w.PastWaits && w.AtGrave, "nothing waits there");
        Frames(f, 130); Equal("1 2 3", string.Join(" ", heard.Select(e => e.Tag.Substring("bark.past.knock_".Length))), "three from below"); foreach (GameEvent e in heard) Whole(f.BarkFor(e));
        for (int i = 0; i < 3; i++) { Equal(i, w.Knocks, "knocks"); Whole(f.InteractPrompt); Check(f.InteractPrompt.Contains(i + "/3"), "count"); f.Press(GameAction.Interact); if (i < 2) { Equal(GameScreen.Play, f.Screen, "too early"); Frames(f, 2); } }
        f.AfterTick -= listen;
        Equal(GameScreen.Talk, f.Screen, "nobody came"); Whole(f.TalkLine);
    }

    static void EndIt(GameFlow f, string end)
    {
        KnockThree(f);
        foreach (string ask in new[] { "who", "me", "why" }) { Equal(1, f.TalkOptions.Count, "one thing to ask"); Choose(f, "ui.past.ask_" + ask); }
        Equal(4, f.TalkOptions.Count, "ways to go"); foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
        Choose(f, "ui.past.do_" + end); Check(f.World.PastHow == end && !f.World.PastWaits, "not settled: " + f.World.PastHow);
        Whole(f.TalkLine);
    }

    static void TypeName(GameFlow f, string name) { for (int i = 0; i < 30; i++) f.Type("\b"); f.Type(name); f.Press(GameAction.Interact); }

    static void PastWay()
    {
        var orders = new[] { new[] { 0, 1, 2 }, new[] { 2, 1, 0 }, new[] { 1, 2, 0 } }; int turn = 0;
        foreach (string origin in Origins)
            foreach (string lamp in new[] { "", "lender", "self" })
            {
                string end = PastEnds[turn % 3 == 0 ? turn / 3 : (turn + turn / 3) % 3]; int[] order = orders[turn % 3]; turn++;
                GameFlow f = WithPast(origin, lamp); World w = f.World;
                // Not before the mound: none of it would mean anything.
                OpenEye(f, 0); Check(!OffersNow(f, "ui.past.do_knock"), "too early"); CloseBoard(f);
                Check(f.ErrandLine.Contains(f.T("ui.story.grave")), "where it begins: " + f.ErrandLine);
                SeeGrave(f, turn % 2 == 0);
                Check(f.ErrandLine.Contains(f.T("ui.past.todo_knock")), "the nearest first: " + f.ErrandLine);
                for (int i = 0; i < 3; i++)
                {
                    Equal(i, w.PastCluesFound, "clues"); Check(!w.PastWaits, "too early");
                    FindClue(f, World.PastClues[order[i]]); Whole(f.ErrandLine);
                }
                Check(f.ErrandLine.Contains(f.T("ui.past.todo_grave")), "what now: " + f.ErrandLine);
                int years = w.Years;
                EndIt(f, end);
                Equal(years - (end == World.PastKept ? w.Opening.Past.KeepYears : 0), w.Years, "the price");
                Check(!w.CanNameLamp && w.LenderGone == (lamp == "self") && w.Watched == (end != World.PastGiven), "who still watches");
                if (end == World.PastGiven)
                {
                    Choose(f, "ui.past.do_name"); Equal(GameScreen.Naming, f.Screen, "no board to write on"); Equal(f.T("ui.naming.self"), f.NamingTitle, "whose name");
                    Equal(3, f.Suggestions.Select(s => s.Name).Distinct().Count(), "offers"); f.Press(GameAction.Back);
                    Stand(f, w.Opening.Dock.Grave + new Vec2(-0.3f, 0.5f)); f.Press(GameAction.Interact); Choose(f, "ui.past.do_name");
                    TypeName(f, "Trần Lại Gần"); Equal(GameScreen.Talk, f.Screen, "not taken"); Check(f.HasOwnName && f.PlayerName == "Trần Lại Gần" && f.TalkLine.Contains("Trần Lại Gần"), "called " + f.PlayerName);
                }
                CloseBoard(f);
                Stand(f, w.Opening.Dock.Grave + new Vec2(-0.3f, 0.5f)); Equal(f.T("ui.prompt.grave"), f.InteractPrompt, "still knocking"); f.Press(GameAction.Interact); Equal(f.T("ui.past.after_" + end), f.TalkLine, "afterwards"); CloseBoard(f);
                Check(f.ErrandLine.Contains(f.T("ui.past.todo_abbot")), "it leads nowhere: " + f.ErrandLine);
                foreach (string who in new[] { World.FerrymanId, w.Opening.Dock.BookId }) { string ask = who == World.FerrymanId ? "talk.ask.past_her" : "talk.ask.past_fisher"; Whole(Tell(f, who, ask)); Check(!Offered(f, who, ask), "twice"); }
            }
    }

    static void PastPeople()
    {
        foreach (string end in PastEnds)
        {
            GameFlow f = WithPast("boat_child", end == World.PastKept ? "self" : ""); World w = f.World;
            string healer = Trade(w, "healer");
            Home(f); Check(!Offered(f, healer, "talk.ask.past_pulse"), "too early");
            SeeGrave(f, true); Whole(Tell(f, healer, "talk.ask.past_pulse"));
            FindClue(f, "past.knock"); if (end != World.PastGiven) Whole(AskRival(f, "tinker", "talk.ask.past_piece"));
            FindClue(f, "past.book");
            Home(f); if (end == World.PastGiven) w.Hear("rift_saw.0");
            Row(f, Place.Temple); Whole(Choose(f, Abbot, "talk.ask.matters", "talk.ask.past_strands")); Row(f, Place.Landing);
            FindClue(f, "past.sea"); EndIt(f, end); if (f.Screen == GameScreen.Talk) CloseBoard(f);
            if (end == World.PastGiven) { Check(!Offered(f, World.FerrymanId, "talk.ask.past_her"), "told before there is a name"); }
            Whole(AskRival(f, "tinker", "talk.ask.past_tinker"));
            Visit(f, Place.Coast); Whole(AskRival(f, "talismanist", end == World.PastAnswered ? "talk.ask.past_talismanist" : null)); Home(f);
            Row(f, Place.Temple); string told = Choose(f, Abbot, "talk.ask.matters", "talk.ask.past_abbot"); Check(told.Contains(f.T("talk.abbot.past_lead")), "no way on"); Row(f, Place.Landing);
            // The way on: only to be tried by whoever has been told about it.
            Out2(f, Place.Plain); Stand(f, w.CampAt + new Vec2(0, -0.5f)); Check(w.CampFound && f.ErrandLine.Contains(f.T("ui.past.todo_crate")), "what now: " + f.ErrandLine);
            f.Press(GameAction.Interact); Choose(f, "ui.past.do_crate"); Equal(f.T("ui.past.crate"), f.TalkLine, "the crate"); CloseBoard(f);
            f.Press(GameAction.Interact); Check(!OffersNow(f, "ui.past.do_crate"), "twice"); CloseBoard(f); Check(!(f.ErrandLine ?? "").Contains(f.T("ui.past.todo_crate")), "still to do");
        }
        void Row(GameFlow f, Place to) { f.World.Coins = Math.Max(f.World.Coins, 50); f.World.TravelTo(to); Equal(to, f.World.Place, "rowed"); Frames(f, 2); }
    }

    /// <summary>Whatever else has been settled out there, each of the three can still be found.</summary>
    static void PastAnyWorld()
    {
        foreach (string iron in new[] { "pulled", "kept", "seated" })
        {
            GameFlow f = WithPast("river_blood"); World w = f.World; SeeGrave(f, false);
            foreach (string flag in new[] { "vein_end." + iron, iron == "kept" ? "sea_end.home" : "sea_end.dark", iron == "pulled" ? "town_end.told" : "town_end.kept" }) w.Hear(flag);
            if (iron != "seated") FindClue(f, "past.knock");
            else
            {
                string who = Rival(w, "swordsman"); Quiet(f); Check(w.SitterAt(Place.Plain, 0) == who, "nobody sits there");
                Whole(Tell(f, who, "talk.ask.past_knock")); Check(w.Heard.Contains("past.knock"), "not heard through her");
            }
            FindClue(f, "past.sea"); FindClue(f, "past.book"); Check(!f.TalkLine.Contains("["), "text"); EndIt(f, World.PastAnswered); CloseBoard(f);
        }
        // By night the archive is shut; sitting by a flooded eye or far away nothing is heard.
        GameFlow g = WithPast("boat_child"); SeeGrave(g, true); Out2(g, Place.Town); Knock(g, "archive", null, TownHour.Night); Check(!OffersNow(g, "ui.past.do_book"), "read in the dark"); CloseBoard(g);
        // Too few years left to keep a lamp: the other ways stay.
        g = WithPast("boat_child"); SeeGrave(g, true); foreach (string c in World.PastClues) g.World.Hear(c); g.World.Years = g.World.Opening.Past.KeepYears; KnockThree(g);
        foreach (string ask in new[] { "who", "me", "why" }) Choose(g, "ui.past.ask_" + ask); Check(!OffersNow(g, "ui.past.do_kept") && g.TalkOptions.Count == 3, "paid with years nobody has");
        Choose(g, "ui.past.do_wait"); Equal(GameScreen.Play, g.Screen, "waiting"); Check(g.World.PastWaits && g.World.Knocks == 3, "waiting ended it"); g.Press(GameAction.Interact); Equal(GameScreen.Talk, g.Screen, "sitting still, nobody has to knock again"); CloseBoard(g);
        Stand(g, new Vec2(20, 5)); Equal(0, g.World.Knocks, "gone away");
    }

    static void PastStays()
    {
        World After(string end, string lamp = "") { GameFlow f = WithPast("boat_child", lamp); f.World.Hear("past_end." + end); return f.World; }
        // Answered: the land looks back, and the sea gives back.
        foreach (string end in PastEnds)
        {
            World w = After(end); w.QiMilli = w.MaxQi * 1000; int full = w.QiMilli; Equal(null, w.ToggleGaze(), "looking");
            for (int i = 0; i < 200; i++) w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); Equal(end == World.PastAnswered, w.QiMilli == full, end + ": what looking costs"); Check(w.Gazing, "stopped");
        }
        foreach (string end in PastEnds)
        {
            GameFlow f = Shore(); World w = f.World; w.BecomeOrigin("boat_child"); w.Hear("past_end." + end); w.Coins = 20; w.LairDays.Clear(); while (w.SpringIn != 3) w.PassDays(1); w.TideMs = 0;
            int man = w.LandMap.Lairs.FindIndex(l => l.foe == "drowned"), day = w.Day; Equal(end == World.PastAnswered, w.IsLairAsleep(man), end + ": who stands up");
            w.PlayerPos = w.LandMap.Lairs[man].at; for (int i = 0; i < 6000 && w.Day == day && Vec2.Distance(w.PlayerPos, w.LandMap.Lairs[man].at) < 2; i++) { StillSea(w); w.TideMs = w.Coast.PhaseMs[0] + w.Coast.PhaseMs[1]; w.PlayerHp = w.MaxHp; w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); }
            Equal(end == World.PastAnswered, w.Day == day && w.Coins == 20, end + ": what the sea keeps"); Check(w.PlayerAlive, "drowned");
        }
        // Kept: once a day somebody stands up first.
        foreach (string lamp in new[] { "lender", "self" })
        {
            World w = After(World.PastKept, lamp); w.LairDays.Clear(); int day = w.Day; Vec2 at = w.LandMap.Lairs[0].at; w.PlayerPos = at + new Vec2(at.X > w.Floor.X / 2 ? -1.5f : 1.5f, 0);
            var log = new List<GameEvent>();
            for (int i = 0; i < 9000 && w.Day == day; i++) { if (w.Hunted && w.PlayerHp > 1 && !log.Any(e => e.Kind == EventKind.RiverSaved)) w.PlayerHp = 1; w.Tick(new PlayerInput { AimPoint = w.ShadePos }); log.AddRange(w.Events); }
            GameEvent stood = log.Single(e => e.Kind == EventKind.RiverSaved); Equal(lamp == "self" ? "small" : "lender", stood.Tag, "who stood up");
            Check(w.Day > day && !w.Heard.Contains("guard_spent") && log.Count(e => e.Kind == EventKind.PlayerHit && e.TimeMs > stood.TimeMs) > 0, "never fell after that, or nobody comes tomorrow");
        }
        // Given back: nobody watches, and nothing holds back either.
        int Learned(World w) { w.Heard.Add("eye." + World.EyeId(Place.Plain, 1)); int before = w.Progress; w.PlayerPos = w.VeinOf(Place.Plain).Eyes[1]; while (w.SitterAt(Place.Plain, 1) != null) w.PassDays(1); Calm(w); w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); Check(w.SitAtEye(1, false) > 0, "did not sit"); return w.Progress - before; }
        int kept = Learned(After(World.PastKept)), free = Learned(After(World.PastGiven)); Check(Math.Abs(free - kept * 1.25) <= 1.5, "learned " + free + " against " + kept);
    }

    static void PastName()
    {
        GameFlow f = WithPast("fallen_disciple"); World w = f.World; w.Hear("past_end.given");
        void Board_() { Home(f); Stand(f, w.Opening.Dock.Grave + new Vec2(-0.3f, 0.5f)); f.Press(GameAction.Interact); Choose(f, "ui.past.do_name"); }
        Check(f.PlayerName == null && !f.HasOwnName, "has a name"); Board_();
        TypeName(f, "a"); Equal("short", f.NamingProblem, "one letter"); TypeName(f, new string('a', 40)); Check(f.PlayerName == new string('a', GameFlow.MaxNameLetters), "somebody who never had a name: " + f.PlayerName); CloseBoard(f);

        // With a name already: the old one is gone from use, not from the book.
        f = WithPast("fallen_disciple"); w = f.World; w.Hear("past_end.given"); f.Session.Names.Reserve(new NameRequest { PersonId = World.PlayerId, RegionId = "region.ben_tro", GroupId = "player" }, "", "Lê Cũ"); Equal("Lê Cũ", f.PlayerName, "first name");
        Board_(); TypeName(f, "lê cũ"); Equal("given", f.NamingProblem, "the same again"); Whole(f.T("ui.naming.given")); f.Press(GameAction.SwapOutfit); f.Press(GameAction.Choice1); string offered = f.Suggestions.Count == 3 && f.TypedName == f.Suggestions[0].Name ? "yes" : f.TypedName; Check(offered == "yes" || offered == "lê cũ", offered);
        TypeName(f, "Lê Mới"); Equal("Lê Mới", f.PlayerName, "new name"); CloseBoard(f);
        Check(Tell(f, World.FerrymanId, "talk.ask.past_her").Contains("Lê Mới"), "she uses the old one"); Equal("Lê Cũ", f.Session.Names.Of(World.PlayerId).BirthName, "the book forgot");
    }

    static void PastSaved() => WithStore(store =>
    {
        // A real save from before any of this, and a life that never said where it came from.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v20.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World;
        void Again(string where) { CloseBoard(f); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where + ": " + f.Message); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        Quiet(f); Home(f);
        if (w.Origin == null) { Whole(Tell(f, World.FerrymanId, null)); Choose(f, World.FerrymanId, "talk.ask.recall", "talk.ask.origin.river_blood"); }
        Check(w.Storied, "no beginning"); w.Hear("kin_no"); w.Hear("lamp_named"); w.Hear("named_self"); Check((f.ErrandLine ?? "").Contains(f.T("ui.story.grave")), "not told about the mound: " + f.ErrandLine);
        void Sit() { Stand(f, w.Opening.Dock.Grave + new Vec2(-0.3f, 0.5f)); Check(w.AtGrave, "no grave here"); f.Press(GameAction.Interact); Whole(f.TalkLine); }
        Sit(); CloseBoard(f); Whole(Tell(f, w.Opening.Dock.BookId, "talk.ask.grave")); Again("before choosing"); Sit(); f.Press(GameAction.Choice2); CloseBoard(f);
        FindClue(f, "past.book"); Again("one clue"); FindClue(f, "past.sea"); FindClue(f, "past.knock"); Again("all of them"); EndIt(f, World.PastGiven); Choose(f, "ui.past.do_name"); TypeName(f, "Không Còn Lạ"); Again("the end");
        Check(w.PastHow == World.PastGiven && f.PlayerName == "Không Còn Lạ" && f.HasOwnName, "after loading: " + f.PlayerName);
    });

    /// <summary>A hundred years behind a door: other people, the same book, the same mound.</summary>
    static void PastYears()
    {
        foreach (bool remembers in new[] { true, false })
        {
            GameFlow f = Inside("t1", x => { Cruel(x); if (remembers) x.BecomeOrigin("fallen_disciple"); }); World w = f.World; ShutDoor(f, 100, false); CloseBoard(f);
            Go(f, Place.Slope); Go(f, Place.Forest); Go(f, Place.Landing); Frames(f, 300); w.Coins = 500; string book = w.Opening.Dock.BookId; Check(w.IsHeir(World.FerrymanId) && w.IsHeir(book), "nobody died");
            if (!remembers) { Vec2 her = w.FerrymanAt + new Vec2(0, -0.9f); Stand(f, her); f.Press(GameAction.Interact); Choose(f, "talk.ask.recall"); Equal(3, f.TalkOptions.Count, "where from"); Choose(f, "talk.ask.origin.boat_child"); CloseBoard(f); }
            Check(w.Storied, "no beginning"); Stand(f, w.Opening.Dock.Grave + new Vec2(-0.3f, 0.5f)); f.Press(GameAction.Interact); Whole(f.TalkLine); CloseBoard(f);
            Stand(f, w.WhereIs(book) + new Vec2(0.5f, -0.6f)); Equal(book, w.TalkPartner, "who has the book"); f.Press(GameAction.Interact); Choose(f, "talk.ask.grave"); Equal(f.T("talk.heir.grave"), f.TalkLine, "what is left in it"); CloseBoard(f);
            Stand(f, w.Opening.Dock.Grave + new Vec2(-0.3f, 0.5f)); f.Press(GameAction.Interact); f.Press(GameAction.Choice1); CloseBoard(f); Check(w.Heard.Contains("grave_took"), "not settled");
            foreach (string c in World.PastClues) FindClue(f, c);
            EndIt(f, World.PastKept); CloseBoard(f); AskEverything(f, World.FerrymanId); AskEverything(f, book);
        }
    }

    static void PastWords()
    {
        GameFlow f = Flow(); var needed = new List<string>();
        foreach (string o in Origins) needed.AddRange(new[] { "ui.past.meet." + o, "ui.past.night." + o });
        foreach (string e in PastEnds) { needed.AddRange(new[] { "ui.past.do_", "ui.past.end_", "ui.past.after_", "talk.luc_nghi.past_", "talk.fisher.past_", "talk.abbot.past_" }.Select(k => k + e)); needed.AddRange(new[] { ".near", ".gone" }.Select(k => "ui.past.end_" + e + k)); }
        needed.AddRange(new[] { "nailed", "pulled", "kept" }.Select(k => "ui.past.knock." + k)); needed.AddRange(new[] { "strands", "strands_spent", "strands_seen", "strands_pour", "past_lead" }.Select(k => "talk.abbot." + k));
        needed.AddRange(new[] { "ui.past.stood.lender", "ui.past.stood.small", "ui.coast.swept.known", "talk.tinker.past_after", "talk.tinker.past_piece_late", "ui.past.todo_sea", "ui.past.todo_sea_now", "ui.past.sea_after", "ui.story.recall" });
        Equal("", string.Join(", ", needed.Where(k => !f.HasText(k))), "missing text");
        string folk = File.ReadAllText(Path.Combine(dataDir, "folk.p1.json")); void Bad(string from, string to) { Check(folk.Contains(from), "no " + from); GameData d = Data(); d.Folk = folk.Replace(from, to); Throws<DataException>(() => new GameFlow(d, "no-such-folder/slot.json"), to); }
        Bad("\"knockMs\": 480", "\"knockMs\": 485"); Bad("\"knockEveryMs\": 4800", "\"knockEveryMs\": 1000"); Bad("\"keepYears\": 5", "\"keepYears\": -1"); Bad("\"freePercent\": 125", "\"freePercent\": 90");
    }
}
