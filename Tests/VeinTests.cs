using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static readonly Place[] Wide = { Place.Plain, Place.Coast, Place.Town };
    static string Rival(World w, string trade) => w.Veins.Who(trade);

    /// <summary>Straight into one of the wide lands, when everything there is quiet.</summary>
    static GameFlow Over(Place land, string seed = "w1", string save = "no-such-folder/slot.json")
    {
        GameFlow f = land == Place.Coast ? Shore(seed, save) : land == Place.Town ? Streets(seed, save) : Field(seed, save);
        Quiet(f);
        return f;
    }
    static void Quiet(GameFlow f)
    {
        World w = f.World;
        if (w.Place == Place.Plain) Calm(w); else if (w.AtCoast) StillSea(w); else if (w.InTown) { w.TownMs = MsOf(w, TownHour.Dusk); w.Watch.Clear(); }
        w.PlayerHp = w.MaxHp; w.QiMilli = w.MaxQi * 1000;
        Frames(f, 1);
    }
    static void Visit(GameFlow f, Place land)
    {
        World w = f.World;
        if (w.Place == land) { Quiet(f); return; }
        if (w.Place != Place.Plain) Go(f, Place.Plain);
        Calm(w);
        if (land != Place.Plain) Go(f, land);
        Quiet(f);
    }
    /// <summary>To the eye, in open water of time: nobody else there if a stranger is not wanted.</summary>
    static void AtEye(GameFlow f, int i, bool alone = true)
    {
        World w = f.World;
        w.Hear("eye." + World.EyeId(w.Place, i));
        for (int k = 0; alone && w.SitterAt(w.Place, i) != null && k < 60; k++) w.PassDays(1);
        Quiet(f);
        Stand(f, w.VeinOf(w.Place).Eyes[i]);
    }
    static void OpenEye(GameFlow f, int i, string option = null) { AtEye(f, i); Equal("eye." + i, f.World.WildThing, "in reach"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); if (option != null) Choose(f, option); }
    static string AskRival(GameFlow f, string trade, string option) { Visit(f, f.World.Veins.Rival(Rival(f.World, trade)).Land); return Tell(f, Rival(f.World, trade), option); }

    static void VeinMaps()
    {
        var shapes = new HashSet<string>(); float shortest = 1000;
        for (int n = 0; n < 60; n++)
        {
            World w = Started(seed: "map" + n).World;
            foreach (Place land in Wide)
            {
                w.Place = land;
                VeinMap m = w.VeinOf(land); PlainMap g = w.LandMap;
                Equal(w.Veins.Eyes, m.Eyes.Count, "eyes"); shapes.Add(land + string.Join(";", m.Eyes));
                Check(ReferenceEquals(m, w.VeinOf(land)), "drawn twice");
                Check(g.Ground.AllReached(m.Eyes.Concat(g.Ground.Gates.Values).ToList(), w.Floor, tuning.PlayerRadius), "an eye cut off on " + land + " in map" + n);
                foreach (Vec2 e in m.Eyes)
                {
                    Check(g.Ground.Solid.All(c => Vec2.Distance(c.Position, e) > c.Radius + 1), "an eye under something");
                    foreach (Vec2 p in g.Ground.Points.Values.Concat(g.Ground.Gates.Values).Concat(g.Ground.Nooks)) Check(Vec2.Distance(p, e) > World.WildReach, "two things in one place on " + land + " in map" + n);
                    foreach (Vec2 o in m.Eyes) if (!o.Equals(e)) shortest = Math.Min(shortest, Vec2.Distance(o, e));
                    if (g.Tide != null) Check(g.Tide.HeightAt(e) < w.Coast.HighWater, "an eye that never gets wet");
                }
                Equal(m.Eyes.Count - 1 + g.Ground.Gates.Count, m.Threads.Count, "threads");
                foreach (var t in m.Threads) Check(m.Eyes.Exists(e => Vec2.Distance(e, t.way[0]) < 0.01f), "a thread from nowhere");
            }
        }
        Equal(180, shapes.Count, "the same vein again"); Check(shortest > 8, "eyes next to each other: " + shortest);
        Console.WriteLine("      (60 thế giới, hai linh nhãn gần nhau nhất " + shortest.ToString("0.0") + ")");
    }

    static void VeinGaze()
    {
        foreach (Place land in Wide)
        {
            GameFlow f = Over(land); World w = f.World;
            Check(w.Heard.Contains("vein_felt"), "nobody said a word about it"); Equal(0, f.EyeMarks().Count(), "known before it is seen");
            Vec2 e = w.VeinOf(land).Eyes[1]; Stand(f, e); Check(w.WildThing != "eye.1" && w.CurrentsHere.Count == 0, "found without looking");
            int hub = w.QiMilli; f.Press(GameAction.Gaze); Check(w.Gazing, "does not look"); Frames(f, 30);
            Equal("eye.1", w.WildThing, "not found on " + land); Whole(f.Message); Check(f.EyeMarks().Single().name == f.T("ui.eye." + World.EyeId(land, 1)), "the map"); Check(w.QiMilli < hub, "costs nothing");
            int given = 0; foreach (Vec2 at in w.CurrentsHere) { Check(w.InCurrent, "not in it"); given++; } Equal(1, given, "what gives something"); // the view asks the second while it walks through the first
            f.Press(GameAction.Gaze); Check(!w.Gazing, "cannot stop");
            w.QiMilli = 3000; f.Press(GameAction.Gaze); Frames(f, 200); Check(!w.Gazing && w.QiMilli >= 0, "goes on for nothing"); Equal(f.T("ui.eye.dim"), f.Message, "why it stopped");
            w.QiMilli = 0; f.Press(GameAction.Gaze); Check(!w.Gazing, "from nothing"); Equal(f.T("ui.refused.no_qi"), f.Message, "why not");
            Quiet(f); Stand(f, w.VeinOf(land).Eyes[0]); f.Press(GameAction.Gaze); Frames(f, 2); Equal(f.T("ui.eye.found_nailed"), f.Message, "the nail");
        }
        GameFlow a = Foot(); a.Press(GameAction.Gaze); Check(!a.World.Gazing, "in the landing"); Equal(a.T("ui.refused.gaze_here"), a.Message, "why not here");
        a = Over(Place.Town); a.Press(GameAction.Gaze); Go(a, Place.Plain); Check(!a.World.Gazing, "still looking after the gate");
    }

    static void VeinSit()
    {
        foreach (Place land in Wide)
        {
            GameFlow f = Over(land); World w = f.World; w.Realm = Realm.Qi; w.RehearsePeace();
            // A nailed one gives nothing.
            OpenEye(f, 0); Check(!f.TalkOptions.Any(o => o.Text.StartsWith(f.T("ui.eye.sit").Split('{')[0])), "sits on a nail"); CloseBoard(f); Equal(0, w.SitAtEye(0, false), "by hand");
            // Each land shuts them its own way.
            AtEye(f, 1);
            if (land == Place.Plain) { w.LairDays.Remove(w.DrinkerOf(1)); Equal(EyeState.Drunk, w.StateOfEye(land, 1), "the beast"); Calm(w); }
            if (land == Place.Coast) { w.TideMs = w.Coast.PhaseMs[0] + w.Coast.PhaseMs[1]; Equal(EyeState.Sunk, w.StateOfEye(land, 1), "the sea"); Check(w.WildThing != "eye.1", "through the water"); StillSea(w); }
            if (land == Place.Town) { w.TownMs = 0; Equal(EyeState.Asleep, w.StateOfEye(land, 1), "the feet"); f.Press(GameAction.Interact); Check(!f.TalkOptions.Any(o => o.Text.StartsWith("Ngồi")), "sits by day"); CloseBoard(f); }
            // Open: days pass, the body heals, the realm comes closer, and then it is empty for a while.
            OpenEye(f, 1); w.PlayerHp = 10; int day = w.Day, before = w.Progress; Choose(f, "ui.eye.sit"); Whole(f.Message);
            Equal(day + w.Veins.SitDays, w.Day, "days"); Equal(w.MaxHp, w.PlayerHp, "the body"); Check(w.Progress > before && w.HasOpened(land, 1), "nothing gained on " + land); Check(f.Message.Contains(f.T("ui.eye.opened")), "the way");
            Quiet(f); Equal(EyeState.Resting, w.StateOfEye(land, 1), "at once again"); Equal(0, w.SitAtEye(1, false), "from an empty one"); w.PassDays(w.Veins.RestDays); Quiet(f); Equal(EyeState.Open, w.StateOfEye(land, 1), "never fills");
        }
        // Better than walking home to the usual place, but no shortcut past the whole path.
        GameFlow g = Over(Place.Plain); World x = g.World; AtEye(g, 1); x.SitAtEye(1, false); int gain = x.Progress * 100 / World.FullProgress; Check(gain >= 3 && gain <= 10, "one sitting is worth " + gain + "%");
        Console.WriteLine("      (một lần ngồi hai ngày, chưa có trang tâm pháp nào, được " + gain + "% tu vi)");
    }

    static void VeinWays()
    {
        GameFlow f = Over(Place.Plain); World w = f.World; w.RehearsePeace();
        void Sit(int i) { AtEye(f, i); w.SitAtEye(i, false); Quiet(f); }
        Sit(1); Equal(0, w.WaysAlong().Count, "a way to itself"); OpenEye(f, 1); Check(!f.TalkOptions.Any(o => o.Text == T2(f, "ui.eye.go", w.Veins.TravelQi)), "a way to nowhere"); CloseBoard(f);
        Sit(2); Visit(f, Place.Town); Sit(1); Visit(f, Place.Coast); Sit(2); Equal(3, w.WaysAlong().Count, "ways from the shore");
        int day = w.Day, came = w.VeinArrivals; OpenEye(f, 2, "ui.eye.go"); Equal(3, f.TalkOptions.Count, "lands and staying"); foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
        Choose(f, "ui.eye.ways.plain"); int qi = w.QiMilli; Choose(f, "ui.eye.plain.2"); Equal(GameScreen.Play, f.Screen, "still talking"); Equal(Place.Plain, w.Place, "came up"); Check(Vec2.Distance(w.PlayerPos, w.VeinOf(Place.Plain).Eyes[2]) < 1, "somewhere else"); Equal(day, w.Day, "days"); Equal(came + 1, w.VeinArrivals, "told the picture"); Check(w.QiMilli <= qi - w.Veins.TravelQi * 1000 + 1000, "for nothing");
        // And on, within one land.
        Quiet(f); AtEye(f, 2, false); w.GoAlong(Place.Plain, 1); Check(Vec2.Distance(w.PlayerPos, w.VeinOf(Place.Plain).Eyes[1]) < 1, "within the land");
        Quiet(f); AtEye(f, 1, false); w.QiMilli = 1000; w.GoAlong(Place.Town, 1); Equal(Place.Plain, w.Place, "without qi"); Quiet(f); w.GoAlong(Place.Town, 2); Equal(Place.Plain, w.Place, "to one never sat at");
        w.GoAlong(Place.Town, 1); Equal(Place.Town, w.Place, "to the town"); Frames(f, 20); Check(w.PlayerAlive && w.LandMap.Ground.Solid.All(c => Vec2.Distance(c.Position, w.PlayerPos) > c.Radius), "came up in a wall");
    }
    static string T2(GameFlow f, string key, int n) => f.T(key).Replace("{0}", n.ToString());

    static void VeinRide()
    {
        GameFlow f = Over(Place.Plain); World w = f.World;
        f.Press(GameAction.Ride); Check(!w.Riding, "without a foundation"); Equal(f.T("ui.refused.ride_realm"), f.Message, "why not");
        void Grown(World x) { x.Realm = Realm.Foundation; x.Circuit = Circuit.Edge; x.Grades[0] = Grade.Sound; x.QiMilli = x.MaxQi * 1000; }
        Grown(w); f.Press(GameAction.Ride); Check(w.Riding, "does not rise: " + f.Message);
        // Straight across, over whatever is in the way.
        Vec2 from = new Vec2(4, 20); w.PlayerPos = from; f.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Move = new Vec2(1, 0) }; Frames(f, 60);
        float flown = w.PlayerPos.X - from.X; Check(flown > tuning.PlayerSpeed * w.Veins.RideSpeed * 0.95f, "slow: " + flown); Equal(20f, w.PlayerPos.Y, "pushed aside"); Check(!w.IsSafePoint, "saves in the air");
        // Down beside, never inside.
        foreach (var c in w.LandMap.Ground.Solid.Take(40)) { if (!w.Riding) { w.QiMilli = w.MaxQi * 1000; w.ToggleRide(); } w.PlayerPos = c.Position; f.Autopilot = Idle; f.Press(GameAction.Interact); Check(!w.Riding && w.Columns.All(k => Vec2.Distance(k.Position, w.PlayerPos) >= k.Radius + tuning.PlayerRadius - 0.01f), "came down in a tree"); }
        // Whatever sleeps down there does not wake, unless it burns upwards.
        w.LairDays.Clear(); w.QiMilli = w.MaxQi * 1000; w.ToggleRide(); int low = w.PlainLand.Lairs.FindIndex(l => w.Wilds.Foe(l.foe).Move != "burst"); w.PlayerPos = w.PlainLand.Lairs[low].at; Frames(f, 30); Check(w.Riding && !w.InTrial, "woken from above");
        // Strikes from the ground, runs dry, falls when hit.
        Calm(w); f.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Press = Command.Slash }; Frames(f, 3); Check(!w.Riding, "strikes from the air"); f.Autopilot = Idle; Frames(f, 60);
        w.QiMilli = w.Veins.RideLeast * 1000; w.ToggleRide(); Check(w.Riding, "again"); Frames(f, 60 * 3); Check(!w.Riding && w.QiMilli >= 0, "flies on nothing"); w.QiMilli = 0; f.Press(GameAction.Ride); Equal(f.T("ui.refused.no_qi"), f.Message, "from nothing");
        // Over the sea, not over the roofs.
        Quiet(f); Go(f, Place.Coast); Quiet(f); w.TideMs = w.Coast.PhaseMs[0] + w.Coast.PhaseMs[1]; w.ToggleRide(); Check(w.Riding, "over the sea"); w.PlayerPos = new Vec2(w.Coast.Width / 2, 3); int day = w.Day; Frames(f, 100); Check(w.Riding && w.Day == day, "swept off the sword");
        StillSea(w); w.ToggleRide(); Go(f, Place.Plain); Quiet(f); Go(f, Place.Town); Quiet(f); f.Press(GameAction.Ride); Check(!w.Riding, "over the roofs"); Equal(f.T("ui.refused.ride_town"), f.Message, "the law");
        Go(f, Place.Plain); Quiet(f); w.ToggleRide(); Stand(f, w.LandMap.Ground.Gates[Place.Town]); f.Press(GameAction.Interact); Check(!w.Riding && w.Place == Place.Plain, "through the gate in the air"); f.Press(GameAction.Interact); Equal(Place.Town, w.Place, "on foot");
    }

    static void VeinBouts()
    {
        string told = "";
        foreach (Realm realm in new[] { Realm.Qi, Realm.Core })
            foreach (string trade in new[] { "swordsman", "talismanist", "tinker" })
            {
                GameFlow f = Foot(); World w = f.World; w.Realm = realm; Stand(f, w.Plain.LandingGate); f.Press(GameAction.Interact); string id = Rival(w, trade);
                Visit(f, w.Veins.Rival(id).Land); w.PlayerHp = 60; w.Coins = 30; int day = w.Day;
                void Begin() { Whole(Tell2(f, id)); w.PlayerHp = 60; Choose(f, "talk.ask.bout"); Check(w.Sparring && w.RivalId == id && w.ShadeHere, "no bout with the " + trade); Whole(f.Message); Whole(f.TrialLine); Whole(f.T("ui.foe." + w.Foe.Id)); }
                // To stand still is to lose, and to lose costs nothing.
                Begin(); f.Autopilot = Idle; for (int i = 0; i < 9000 && w.InTrial; i++) { if (w.AtCoast) w.TideMs = 0; Frames(f, 1); }
                Check(!w.InTrial && w.PlayerAlive && w.RivalId == null && w.Day == day && w.Coins == 30 && !w.HasWon(id), "lost more than a bout"); Whole(f.Message); Equal(60, w.PlayerHp, "hurt afterwards");
                // Who watches the other's hands wins, and is given one thing once.
                Quiet(f); Begin(); w.PlayerHp = w.MaxHp; int hits = 0; Func<World, PlayerInput> hands = Sparrer(180); f.Autopilot = x => { if (x.AtCoast) x.TideMs = 0; hits = Math.Max(hits, x.TrialHits); return hands(x); }; for (int i = 0; i < 6000 && w.InTrial; i++) Frames(f, 1); Equal(f.T("ui.storm.spar_bout_won_first"), f.Message, "after the first"); f.Autopilot = Idle; Frames(f, 40);
                Check(w.HasWon(id) && w.Bag.Exists(b => b.Def.Id == w.Veins.Rival(id).PrizeId), "a careful player lost to the " + trade); if (realm == Realm.Core) told += trade + " " + hits + " đòn  ";
                Quiet(f); Begin(); w.DamageShade(100000); Frames(f, 2); Check(!w.InTrial, "goes on"); Equal(1, w.Bag.Count(i => i.Def.Id == w.Veins.Rival(id).PrizeId), "a prize each time"); Check(w.IsSafePoint, "still fighting");
            }
        Console.WriteLine("      (người biết né: " + told + ")");
        // Sharing an eye: half before the bout, all of it after.
        int Shared(bool won)
        {
            GameFlow f = Over(Place.Plain); World w = f.World; string id = Rival(w, "swordsman"); if (won) w.Hear("bout.swordsman");
            Whole(Tell2(f, id)); int before = w.Progress; Choose(f, won ? "talk.ask.sit_full" : "talk.ask.sit_share"); return w.Progress - before;
        }
        int half = Shared(false), full = Shared(true); Check(half > 0 && full >= half * 2 - 2, "half " + half + ", all " + full);
        // They move about, and never sit in a nail.
        GameFlow g = Over(Place.Plain); var seats = new HashSet<int>(); for (int k = 0; k < 40; k++) { for (int i = 0; i < 3; i++) if (g.World.SitterAt(Place.Plain, i) != null) seats.Add(i); g.World.PassDays(1); }
        Check(seats.SetEquals(new[] { 1, 2 }), "sits at " + string.Join(",", seats));
    }
    static string Tell2(GameFlow f, string id) { Quiet(f); Vec2 at = f.World.PersonOf(id).Position; Stand(f, at + new Vec2(-0.5f, -0.6f)); Equal(id, f.World.TalkPartner, "who would answer"); f.Press(GameAction.Interact); return f.TalkLine; }

    static void VeinStory()
    {
        void See(GameFlow f, Place land) { Visit(f, land); OpenEye(f, 0); CloseBoard(f); }
        foreach (string end in new[] { "pulled", "kept", "seated" })
            foreach (Place last in Wide)
            {
                GameFlow f = Over(Place.Plain); World w = f.World; Check(!(f.ErrandLine ?? "").Contains(f.T("ui.nail.todo_choose")), "too early");
                foreach (Place land in Wide.Where(p => p != last)) { See(f, land); Check(!w.AllNailsSeen && (f.ErrandLine ?? "").Contains(f.T("ui.nail.todo_find").Split('{')[0]), "what to do next"); }
                Visit(f, last); OpenEye(f, 0); Check(f.TalkOptions.Any(o => o.Text == f.T("ui.nail.do_pulled")) && f.TalkOptions.Any(o => o.Text == f.T("ui.nail.do_kept")), "no choice"); Check(!f.TalkOptions.Any(o => o.Text == f.T("ui.nail.do_seated")), "a third way nobody mentioned"); CloseBoard(f);
                Check((f.ErrandLine ?? "").Contains(f.T("ui.nail.todo_choose")), "todo"); w.SettleVein("seated"); Check(!w.VeinSettled, "settled out of turn");
                if (end == "seated")
                {
                    Whole(AskRival(f, "tinker", "talk.ask.left_hand")); Check((f.ErrandLine ?? "").Contains(f.T("ui.nail.todo_ask")), "todo after owning up");
                    foreach (string t in new[] { "tinker", "swordsman", "talismanist" })
                    {
                        Equal(true, AskRival(f, t, "talk.ask.seat").Length > 0, t); Check(!w.Heard.Contains("seat." + t), "says yes to anybody"); w.Hear("bout." + t); Check(AskRival(f, t, "talk.ask.seat").EndsWith(f.T("talk." + t + ".seat_yes")), "says no to " + t);
                    }
                    Check(w.CanSeat && (f.ErrandLine ?? "").Contains(f.T("ui.nail.todo_seat")), "all three");
                }
                Visit(f, last); OpenEye(f, 0, "ui.nail.do_" + end); Whole(f.TalkLine); CloseBoard(f);
                Check(w.VeinSettled && w.Heard.Contains("vein_end." + end), "not settled"); foreach (string id in new[] { World.NailRing, World.HammerBelt, World.VeinSeed }) Equal(id == (end == "pulled" ? World.NailRing : end == "kept" ? World.HammerBelt : World.VeinSeed), w.Bag.Exists(b => b.Def.Id == id), id);
                Check(!(f.ErrandLine ?? "").Contains("Đã thấy đủ đinh"), "still to do");
                foreach (Place land in Wide) { Visit(f, land); AtEye(f, 0, false); Equal(end == "kept" ? EyeState.Nailed : EyeState.Open, w.StateOfEye(land, 0), "the middle of " + land); if (end == "seated") Check(w.SitterAt(land, 0) != null, "nobody keeps watch"); Check(!w.AtNail, "again"); }
                foreach (string t in new[] { "swordsman", "talismanist", "tinker" }) { Check(AskRival(f, t, null).EndsWith(f.T("talk." + t + "." + end)), t + " has nothing to say"); AskEverything(f, Rival(w, t)); CloseBoard(f); if (w.InTrial) w.DamageShade(100000); Quiet(f); }
                Visit(f, Place.Coast); Whole(AskSea(f, "diver", "talk.ask.vein_end"));
            }
        // What it does to the land.
        int Gain(string end) { GameFlow f = Over(Place.Plain); World w = f.World; if (end != null) w.Hear("vein_end." + end); AtEye(f, 1); return w.SitAtEye(1, false); }
        Check(Gain("kept") < Gain(null) && Gain(null) < Gain("seated") && Gain("seated") < Gain("pulled"), "all the same");
        int Rest(string end) { GameFlow f = Over(Place.Plain); World w = f.World; if (end != null) w.Hear("vein_end." + end); w.LairDays.Clear(); w.LairDays[0] = w.Day; int n = 0; while (w.IsLairEmpty(0) && n < 200) { w.PassDays(1); n++; } return n; }
        Check(Rest("pulled") < Rest(null) && Rest(null) < Rest("kept"), "the beasts do not notice");
    }

    static void VeinYears()
    {
        foreach (int years in new[] { 1, 10, 100 })
            foreach (string end in new[] { null, "pulled", "kept", "seated" })
            {
                if (end != null && years == 10) continue;
                GameFlow f = Inside("t0", Kind); World w = f.World;
                foreach (Place land in Wide) { w.Hear("nail." + land.ToString().ToLowerInvariant()); for (int i = 0; i < 3; i++) { w.Hear("eye." + World.EyeId(land, i)); if (i > 0) w.Hear("open." + World.EyeId(land, i)); } } if (end != null) w.Hear("vein_end." + end);
                ShutDoor(f, years, false); CloseBoard(f); w.Slain[Place.Slope] = w.Day; Go(f, Place.Slope); Calm(w); Go(f, Place.Plain); Quiet(f);
                foreach (RivalDef r in w.Veins.Rivals)
                {
                    Visit(f, r.Land); if (w.HasGone(r.Person.Id)) continue;
                    if (years == 100) Check(w.IsHeir(r.Person.Id), r.Person.Trade + " is a hundred years older"); AskEverything(f, r.Person.Id); CloseBoard(f); if (w.InTrial) w.DamageShade(100000); Quiet(f);
                    for (int i = 0; i < 3; i++) { AtEye(f, i, false); if (w.EyeHere != i) { Check(w.SitterAt(r.Land, i) != null, "an eye is gone"); continue; } f.Press(GameAction.Interact); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); }
                }
            }
    }

    static void VeinWords()
    {
        GameFlow f = Started(); World w = f.World;
        foreach (Place land in Wide) for (int i = 0; i < w.Veins.Eyes; i++) { Whole(f.T("ui.eye." + World.EyeId(land, i))); Whole(f.T("ui.eye." + World.EyeId(land, i) + ".text")); }
        foreach (EyeState s in Enum.GetValues(typeof(EyeState))) Whole(f.T("ui.eye.state." + s.ToString().ToLowerInvariant()));
        foreach (string k in new[] { "gaze_here", "ride_realm", "ride_town", "ride_here", "ride_fight" }) Whole(f.T("ui.refused." + k));
        foreach (string k in new[] { "ui.ride.empty", "ui.ride.hit", "ui.prompt.alight", "ui.eye.ways.weak", "ui.eye.came_up" }) Whole(f.T(k));
        foreach (string e in new[] { "pulled", "kept", "seated" }) foreach (string who in new[] { "abbot", "diver" }) Whole(f.T("talk." + who + ".vein_" + e));
        foreach (RivalDef r in w.Veins.Rivals)
        {
            foreach (string k in new[] { "name", "no_name", "waiting", "beaten", "pulled", "kept", "seated", "nail", "vein", "seat_yes", "seat_no" }) Whole(f.T("talk." + r.Person.Trade + "." + k).Replace("{self}", ""));
            foreach (string k in new[] { "role." + r.Person.Trade, "ui.shade." + r.Foe.Id, "ui.foe." + r.Foe.Id, "talk.heir." + r.Person.Trade }) Whole(f.T(k)); Check(w.Goods.Find(r.PrizeId) != null, "no such prize");
        }
        var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        var want = new[] { "vein_nail", "vein_nail_deep", "vein_ring_plain", "vein_ring_coast", "vein_ring_town", "vein_glow" }.Where(n => !drawn.Contains(n)).ToList(); Check(want.Count == 0, "not drawn: " + string.Join(", ", want));
        string json = Data().Folk;
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"land\": \"Coast\"", "\"land\": \"Plain\"", "two in one land"); Bad("\"land\": \"Coast\"", "\"land\": \"Cave\"", "a land that is not wide"); Bad("\"id\": \"rival.tinker\"", "\"id\": \"rival.cook\"", "a foe that is somebody else"); Bad("\"wetFrom\": 0.34", "\"wetFrom\": 0.9", "no room between the tides"); Bad("\"trade\": \"tinker\"", "\"trade\": \"baker\"", "nobody drove the nails");
    }

    static void VeinSaved() => WithStore(store =>
    {
        // Written by the version before the veins, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v17.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World;
        Check(w.InTown && w.TownMs == 5040 && w.ExploreCount == 69 && w.Heard.Contains("clue.gap") && w.Coins == 31 && w.LandMap.Ground.Solid.Count == 169 && w.PlainLand.Ground.Solid.Count == 176 && Vec2.Distance(w.PlayerPos, new Vec2(64.32f, 24.9f)) < 0.01f, "the old save lost something");
        foreach (RivalDef r in w.Veins.Rivals) Check(f.Session.Names.Has(r.Person.Id), r.Person.Trade + " has no name"); Check(w.EyeDays.Count == 0 && !w.VeinSettled, "the vein is not new");
        void Again(string where) { CloseBoard(f); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        Quiet(f); AtEye(f, 1); w.SitAtEye(1, false); w.Hear("bout.tinker"); int day = w.EyeDays["town.1"]; Vec2 eye = w.VeinOf(Place.Town).Eyes[1]; Quiet(f); Again("at an eye");
        Check(w.EyeDays["town.1"] == day && w.HasOpened(Place.Town, 1) && w.HasWon(Rival(w, "tinker")) && w.VeinOf(Place.Town).Eyes[1].Equals(eye) && w.StateOfEye(Place.Town, 1) == EyeState.Resting, "the eye after loading");
        string json = File.ReadAllText(store.MainPath); void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"town.1\": " + day, "\"town.9\": " + day, "an eye that is not"); Bad("\"town.1\": " + day, "\"town.1\": 9999", "a day that has not come");
    });
}
