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
        if (f.Screen == GameScreen.Play) Walk(f, f.World.FerrymanAt + new Vec2(-0.5f, 0));
        f.Autopilot = Idle;
        if (f.Screen == GameScreen.Play) f.Press(GameAction.Interact); // on the river she may have spoken first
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

    /// <summary>Answers a foe the way a careful player does: out of the marked ground, then back in.</summary>
    static PlayerInput Careful(World w)
    {
        if (!w.ShadeHere) return Idle(w);
        Vec2 to = w.ShadePos - w.PlayerPos;
        bool raised = w.Shade == ShadePhase.Telegraph && to.Length < w.Foe.Range + 0.5f;
        return new PlayerInput { AimPoint = w.ShadePos, Move = raised ? to * -1 : to.Length > 1.2f ? to : Vec2.Zero, Press = raised ? w.ShadeElapsedMs > 500 ? Command.Dash : Command.None : to.Length < 1.5f && w.Action == PlayerAction.None ? Command.Slash : Command.None };
    }

    static void River(GameFlow f, Func<World, bool> until, Func<World, PlayerInput> hands = null)
    {
        f.Autopilot = hands ?? Careful;
        for (int i = 0; i < 9000 && !until(f.World); i++) { Frames(f, 1); if (f.Screen == GameScreen.Talk) f.Press(GameAction.Interact); }
        Check(until(f.World), "the river stopped at " + f.World.Beat);
        f.Autopilot = Idle;
    }

    static GameFlow Ashore(string origin, bool hide, string save = "no-such-folder/slot.json")
    {
        GameFlow f = OnBoat(save);
        World w = f.World;
        TellLuc(f, "talk.ask.origin." + origin);
        Equal(origin, w.Origin.Id, "origin");
        River(f, x => x.RedInSight);
        Whole(f.ErrandLine);
        if (hide) { Touch(f, RiverThing.Lantern, w.Opening.Lantern); Check(w.LanternCovered, "still bright"); }
        River(f, x => x.CanLand);
        Check(w.Heard.Contains("red_hid") == hide && w.Heard.Contains("red_saw") != hide, "what the red boat saw");
        Touch(f, RiverThing.Shore, w.Opening.Bow);
        Check(w.AtLanding && w.PlayerPos.Equals(w.Origin.Start) && w.Duelist == DuelistState.Idle && w.IsSafePoint, "not ashore in peace");
        return f;
    }

    static void OpeningBoat()
    {
        GameFlow f = OnBoat();
        World w = f.World;
        Equal(f.T("ui.help.first"), f.HelpText, "the first page of keys");
        River(f, x => x.TimeMs > x.Opening.AskAfterMs);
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
        River(f, x => x.RedInSight);
        Touch(f, RiverThing.Lantern, w.Opening.Lantern);
        Touch(f, RiverThing.Lantern, w.Opening.Lantern);
        River(f, x => x.CanLand);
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
                Equal(f.T("ui.dock.walk"), f.ErrandLine, "what to do");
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
                Equal(f.T("ui.story.kin." + origin) + "\n" + f.T("ui.story.outside"), f.ErrandLine, "what to do");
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
                Grave(f, yes);
                Equal(f.T("ui.past.todo_book") + "\n" + f.T("ui.story.outside"), f.ErrandLine, "still something to do");
            }
    }

    static void Grave(GameFlow f, bool takes)
    {
        World w = f.World;
        void Sit() { Walk(f, w.Opening.Dock.Grave + new Vec2(-0.3f, 0.5f)); f.Autopilot = Idle; Check(w.AtGrave, "no grave here"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); }
        string fisher = w.Opening.Dock.BookId;
        Check(!Offered(f, fisher, "talk.ask.grave"), "asked about something never seen");
        Sit(); Check(f.TalkOptions.Count == 0, "too early"); f.Press(GameAction.Interact);
        Whole(Choose(f, fisher, "talk.ask.grave"));
        Check(!Offered(f, fisher, "talk.ask.grave") && w.GraveWaits, "told twice");
        Sit(); Equal(2, f.TalkOptions.Count, "what to do about it");
        f.Press(takes ? GameAction.Choice1 : GameAction.Choice2); Whole(f.TalkLine); f.Press(GameAction.Interact);
        Check(w.Heard.Contains(takes ? "grave_took" : "grave_left") && !w.GraveWaits, "nothing settled");
        Sit(); Check(f.TalkOptions.Count == 0, "settled twice"); f.Press(GameAction.Interact);
    }

    /// <summary>Hidden or not, idle or awake, the boat comes in, and nobody is lost on the way.</summary>
    static void OpeningRiver()
    {
        foreach (bool hide in new[] { true, false })
        {
            GameFlow f = OnBoat();
            World w = f.World;
            var log = new List<GameEvent>();
            f.AfterTick += () => log.AddRange(f.World.Events);
            River(f, x => x.TimeMs > x.Opening.AskAfterMs + 100);
            Equal(1, Count(log, EventKind.FerrymanAsks), "she asks once");
            Frames(f, 600);
            Equal(RiverBeat.Boarding, w.Beat, "went on without an answer");
            TellLuc(f, "talk.ask.origin.boat_child");
            River(f, x => x.ShadeHere, Idle);
            Check(w.BoatHeld && !w.IsSafePoint && w.ThingInReach == RiverThing.None && Vec2.Distance(w.PlayerPos, w.ShadePos) > 2, "no fight, or too near");
            Whole(f.TrialLine);
            Equal("bark.river.echo.boat_child", log.Single(e => e.Kind == EventKind.Murmured).Tag, "whose words come back");
            River(f, x => x.Beat == RiverBeat.Calm, Idle); // hands in the lap: hit until somebody else stands up
            Check(w.Heard.Contains("river_saved") && w.PlayerHp == w.Opening.SavedHp && w.PlayerAlive && !w.ShadeHere && w.Wounds.Count == 0, "drowned");
            Touch(f, RiverThing.Seat, w.Opening.Seat);
            Touch(f, RiverThing.Bundle, w.Opening.Bundle);
            long at = w.TimeMs;
            River(f, x => x.RedInSight);
            Check(w.TimeMs - at <= w.Opening.CalmMinMs, "made to wait with nothing left to look at");
            if (hide) Touch(f, RiverThing.Lantern, w.Opening.Lantern);
            River(f, x => x.CanLand);
            Equal(hide ? 2 : 1, Count(log, EventKind.ShadeCame), "who climbed aboard");
            Check(!w.LanternCovered && Count(log, EventKind.RedBoatGone) == 1, "still dark");
            Touch(f, RiverThing.Shore, w.Opening.Bow);
            Check(w.PlayerHp == w.MaxHp && w.QiMilli == w.MaxQi * 1000 && w.Heard.Contains("river_saved"), "came ashore hurt");
        }
        // Whoever only stands there still arrives, in a time nobody falls asleep in.
        GameFlow g = OnBoat();
        River(g, x => x.TimeMs > x.Opening.AskAfterMs + 100);
        TellLuc(g, "talk.ask.origin.river_blood");
        River(g, x => x.CanLand, Idle);
        Check(g.World.TimeMs < 90000, "a long night: " + g.World.TimeMs);
    }

    static GameFlow OnDock() { GameFlow f = Ashore("boat_child", false); Walk(f, new Vec2(20.4f, 5.4f)); f.Autopilot = Idle; Frames(f, 60); return f; }

    static void OpeningLine()
    {
        GameFlow f = OnDock();
        World w = f.World;
        Check(w.HasCalled && w.HoldsDock, "he said nothing");
        Walk(f, new Vec2(16.9f, 3.6f)); f.Autopilot = Idle; Frames(f, 200);
        Check(w.HoldsDock && w.PlayerHp == w.MaxHp && Math.Abs(w.DuelistPos.Y - 3.6f) < 0.3f && w.IsSafePoint, "he does not keep his line");
        Equal(World.DuelistId, w.TalkPartner, "who answers over the line");
        f.Press(GameAction.Interact);
        Whole(f.TalkLine); Equal(2, f.TalkOptions.Count, "what can be said, " + string.Join(" / ", f.TalkOptions.Select(o => o.Text)));
        void Say(string key) { int n = f.TalkOptions.ToList().FindIndex(o => o.Text == f.T(key)); Check(n >= 0, key + " was not offered"); f.Press(GameAction.Choice1 + n); Whole(f.TalkLine); }
        Say("talk.ask.hold_why"); Say("talk.ask.hold_nobody");
        Check(w.HoldTemper == 1 && w.HoldsDock, "the truth started a fight");
        f.Press(GameAction.Interact); Frames(f, 30);
        Check(w.HoldsDock, "attacked for the truth");
        var log = new List<GameEvent>();
        f.AfterTick += () => log.AddRange(f.World.Events);
        f.Press(GameAction.Interact); Say("talk.ask.hold_move"); f.Press(GameAction.Interact);
        Frames(f, 10);
        Check(!w.HoldsDock && w.Duelist != DuelistState.Idle && log.Any(e => e.Kind == EventKind.DuelistCalled && e.Tag == "sorry"), "told to move and he stood there");

        foreach (string how in new[] { "lie", "cross", "struck" })
        {
            f = OnDock(); w = f.World; log = new List<GameEvent>();
            f.AfterTick += () => log.AddRange(f.World.Events);
            if (how == "lie")
            {
                Walk(f, new Vec2(17, 5)); f.Autopilot = Idle; Frames(f, 60); f.Press(GameAction.Interact);
                Say("talk.ask.hold_why"); Say("talk.ask.hold_lie"); f.Press(GameAction.Interact);
                Equal(-1, w.HoldTemper, "temper");
            }
            else if (how == "cross") f.Autopilot = x => new PlayerInput { AimPoint = x.DuelistPos, Move = new Vec2(-1, 0) };
            else f.Autopilot = x => new PlayerInput { AimPoint = x.DuelistPos, Move = x.PlayerPos.X > 18 ? new Vec2(-1, 0) : Vec2.Zero, Press = x.PlayerPos.X <= 18 ? Command.Skill : Command.None };
            for (int i = 0; i < 600 && w.Duelist == DuelistState.Idle; i++) Frames(f, 1);
            Frames(f, 5);
            GameEvent said = log.Last(e => e.Kind == EventKind.DuelistCalled);
            Equal(how == "lie" ? "lied" : how, said.Tag, "what he shouts");
            Whole(f.BarkFor(said));
        }
        // Nobody with a past to ask about: the old fight, on sight.
        World bare = new World(tuning, wind);
        Check(!bare.Storied && bare.Floor.X == tuning.Width, "a bare fight on the long dock");
    }

    static void OpeningFight()
    {
        // The lunge: seen coming, dodged to the side, and stopped by a column.
        GameFlow f = OnDock(); World w = f.World;
        var log = new List<GameEvent>();
        f.AfterTick += () => log.AddRange(f.World.Events);
        f.Autopilot = x => new PlayerInput { AimPoint = x.DuelistPos, Move = x.HasFought ? Vec2.Zero : new Vec2(-1, 0) };
        for (int i = 0; i < 2400 && Count(log, EventKind.DuelistLunged) == 0 && w.PlayerAlive; i++) { if (w.HasFought && w.Duelist == DuelistState.Chase) w.PlayerPos = w.DuelistPos + new Vec2(4.2f, 0); Frames(f, 1); }
        GameEvent raised = log.First(e => e.Kind == EventKind.TelegraphStarted && e.Tag == "lunge"), went = log.First(e => e.Kind == EventKind.DuelistLunged);
        Equal((long)w.Opening.Dock.LungeMs, went.TimeMs - raised.TimeMs, "warning before the lunge");
        int hp = w.PlayerHp; Frames(f, 60);
        Equal(hp - w.Opening.Dock.LungeDamage, w.PlayerHp, "the lunge");
        Column post = w.Columns.First(c => Vec2.Distance(c.Position, new Vec2(22.4f, 4.6f)) < 0.1f);
        f = OnDock(); w = f.World; log.Clear(); f.AfterTick += () => log.AddRange(f.World.Events);
        w.PlayerPos = new Vec2(23.4f, 5.9f); w.DuelistPos = new Vec2(19.6f, 4.6f); w.AnswerHim(0, true); w.DuelistHp = 60;
        f.Autopilot = x => new PlayerInput { AimPoint = x.DuelistPos };
        for (int i = 0; i < 100 && w.Duelist != DuelistState.Telegraph; i++) Frames(f, 1);
        Equal(DuelistMove.Lunge, w.HisMove, "his move from afar"); w.PlayerPos = post.Position + new Vec2(1, 0);
        for (int i = 0; i < 600 && Count(log, EventKind.FoeHeld) == 0 && w.PlayerAlive; i++) Frames(f, 1);
        Check(log.Any(e => e.Kind == EventKind.FoeHeld && e.Tag == "crash") && w.PlayerHp == w.MaxHp, "a post did not stop him");
        Frames(f, 60); Equal(DuelistState.Recover, w.Duelist, "back on his feet at once");

        // The wind: everybody gets to see him turn, even the one who only hits.
        foreach (string then in new[] { "light", "strike", "wait" })
        {
            f = OnDock(); w = f.World; log = new List<GameEvent>(); var seen = log; f.AfterTick += () => seen.AddRange(f.World.Events);
            w.AnswerHim(0, true);
            f.Autopilot = x => { x.PlayerHp = x.MaxHp; return Hunt(x); };
            for (int i = 0; i < 3600 && !w.LampBlownOut; i++) Frames(f, 1);
            Check(w.LampBlownOut && w.DuelistAlive && w.DuelistHp >= 1, "no wind, or he fell before it");
            for (int i = 0; i < 300 && w.Duelist != DuelistState.ToLamp; i++) Frames(f, 1);
            Equal(DuelistState.ToLamp, w.Duelist, "he did not turn"); Equal(f.T("ui.dock.turned"), f.Message, "nobody said why"); Equal(f.T("ui.dock.dark"), f.ErrandLine, "what now");
            Frames(f, 30); Check(!w.DuelistBetrayed && w.DuelistAlive, "a blow already on its way counted as a stab in the back");
            if (then == "light")
            {
                f.Autopilot = x => new PlayerInput { AimPoint = tuning.Lamp, Move = x.Action == PlayerAction.TendLamp || Vec2.Distance(x.PlayerPos, tuning.Lamp) < 1.1f ? Vec2.Zero : tuning.Lamp - x.PlayerPos, Press = x.CanTendLamp && x.Action == PlayerAction.None ? Command.Tend : Command.None };
                for (int i = 0; i < 900 && !w.LampLit; i++) Frames(f, 1);
                Equal(DuelistState.Peace, w.Duelist, "too slow for a kindness");
            }
            else if (then == "strike") { for (int i = 0; i < 900 && w.DuelistAlive; i++) Frames(f, 1); Check(w.DuelistBetrayed && !w.DuelistAlive, "no harm done"); }
            else { f.Autopilot = Idle; for (int i = 0; i < 1200 && !w.LampLit; i++) Frames(f, 1); Check(w.LampLit && w.Duelist == DuelistState.Chase && !w.LampBlownOut, "he did not come back"); }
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
        foreach (string o in Origins) needed.AddRange(new[] { "bark.river.echo.", "ui.grave.text.", "talk.fisher.grave." }.Select(k => k + o));
        foreach (string b in new[] { "grip", "seat", "let_go", "dark", "near" }) needed.Add("bark.river." + b);
        foreach (string b in new[] { "call", "cross", "struck", "lied", "sorry" }) needed.Add("bark.duelist." + b);
        needed.AddRange(Folk().Opening.Dock.Murmurs.Select(m => m.Key));
        needed.AddRange(new[] { "ui.river.red_hid", "ui.river.red_saw", "ui.river.bundle.none" });
        Equal("", string.Join(", ", needed.Where(k => !f.HasText(k))), "missing text");
    }
}
