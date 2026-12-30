using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao;
using VanDao.Core;

static partial class CoreTests
{
    static readonly string[] PupilKeys = { "ox", "storm", "pot", "exam", "quiet" };
    static Pupil PupilBy(World w, string key) => w.Pupils.Find(p => p.Def.Key == key);

    /// <summary>Up the old steps by hand, with nothing awake on the way.</summary>
    static GameFlow OnMount(string seed = "w1", string save = "no-such-folder/slot.json") { GameFlow f = Field(seed, save); Founded(f.World); ClimbUp(f); return f; }
    static void ClimbUp(GameFlow f)
    {
        World w = f.World; Tame(w); Calm(w);
        Stand(f, w.StairAt); Equal("stair", w.WildThing, "the old steps"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); Choose(f, "ui.mount.climb");
        Equal(Place.Mount, w.Place, "up there"); Equal(f.T("ui.wild.enter.mount"), f.Message, "what is said"); Hush(f);
    }
    static GameFlow WithGate(string seed = "w1", string save = "no-such-folder/slot.json") { GameFlow f = OnMount(seed, save); f.World.Coins = 100; TouchMount(f, "mhall", "ui.mount.raise"); CloseBoard(f); return f; }
    static void TouchMount(GameFlow f, string thing, string option = null) { Hush(f); f.World.MountNews.Clear(); Touch(f, thing, option); }
    static string AskMount(GameFlow f, string id, string option) { Hush(f); Frames(f, 900, 60); return Tell(f, id, option); }
    static string Mender(World w) => w.Mount.Who(MountDef.Mender);
    static string MountCook(World w) => w.Mount.Who(MountDef.Cook);

    static void MountMaps()
    {
        var gate = new object(); float shortest = 999, longest = 0;
        System.Threading.Tasks.Parallel.For(0, 40, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, n =>
        {
            World w = Started(seed: "map" + n).World; MountDef d = w.Mount; w.Place = Place.Mount; PlainMap m = w.LandMap; WildMap g = m.Ground; string at = " in map" + n;
            Equal(d.Landmarks.Count, g.Points.Count, "landmarks" + at); Equal(d.Nooks, g.Nooks.Count, "hollows" + at); Equal(d.Lairs.Count + 1, m.Lairs.Count, "lairs" + at);
            Check(g.Points.Values.Concat(g.Nooks).Concat(m.Lairs.Select(l => l.at)).All(p => !g.Solid.Exists(c => Vec2.Distance(c.Position, p) < c.Radius + tuning.PlayerRadius)), "something stands in the rock" + at);
            // The walls hold: with their gaps shut there is no way from the gate up to the hall.
            foreach (float wall in d.Walls) { int stones = 0; for (int i = 0; i < g.Solid.Count; i++) if (m.Props[i] == "mount_cliff" && Math.Abs(g.Solid[i].Position.Y - d.Height * wall) < 3) stones++; Check(stones >= 24, "only " + stones + " rocks in a wall" + at); }
            Check(g.Points[MountDef.Gate].Y < g.Points[MountDef.Yard].Y && g.Points[MountDef.Yard].Y < g.Points[MountDef.Hall].Y, "the order of things" + at);
            for (int u = 0; u < 3; u++) for (int i = 1; i < w.StepWay(u).Count; i++) { Vec2 a = w.StepWay(u)[i - 1], b = w.StepWay(u)[i]; for (float k = 0; k <= 1; k += 0.05f) Check(!g.Solid.Exists(c => Vec2.Distance(c.Position, a + (b - a) * k) < c.Radius + 0.05f), "the steps go through rock" + at); }
            for (int u = 0; u < 3; u++) Check(Vec2.Distance(w.StepWay(u)[0], g.Points[World.NightFrom[u]]) < 0.1f && Vec2.Distance(w.StepWay(u).Last(), g.Points[MountDef.Hall]) < 0.1f, "where the steps go" + at);
            for (int i = 0; i < World.StoneSpots; i++) for (int k = 0; k < i; k++) Check(Vec2.Distance(w.StoneAt[i], w.StoneAt[k]) > 1.5f, "two stones in one place" + at);
            Check(g.AllReached(w.StoneAt.Concat(w.NightPosts).ToList(), new Vec2(d.Width, d.Height), tuning.PlayerRadius), "a stone nobody can walk to" + at);
            foreach (string id in new[] { MountDef.Gate, MountDef.Spring, MountDef.Field, MountDef.Rooms, MountDef.Books }) foreach (Vec2 spot in World.PupilSpots) Check(!g.Solid.Exists(c => Vec2.Distance(c.Position, g.Points[id] + spot) < c.Radius + 0.3f), "nobody could stand at " + id + at);
            w.Place = Place.Plain; Vec2 s = w.StairAt; Check(s.X < 6 && w.PlainLand.Ground.AllReached(new List<Vec2> { s }, new Vec2(w.Plain.Width, w.Plain.Height), tuning.PlayerRadius) && Vec2.Distance(s, w.UpdraftAt) > 3 && w.PlainLand.Ground.Gates.Values.All(p => Vec2.Distance(p, s) > 3), "the foot of the steps" + at);
            lock (gate) { shortest = Math.Min(shortest, w.StepFar(0)); longest = Math.Max(longest, w.StepFar(0)); }
        });
        Console.WriteLine("      (bậc đá từ cổng lên điện dài " + shortest.ToString("0") + " tới " + longest.ToString("0") + ")");
    }

    static void MountGate()
    {
        GameFlow f = Field(); World w = f.World; Tame(w); Whole(Ask(f, "peddler", "talk.ask.stair")); Check(f.Marks().Any(m => m.id == "stair" && !m.seen), "not on the map");
        ClimbUp(f); Check(f.MapNote.StartsWith(f.T("ui.map.land.mount")), "no map"); Equal("gaze_mount", w.ToggleGaze(), "no vein here"); Check(f.HasText("ui.refused.gaze_mount") && f.HasText("ui.refused.ride_mount"), "no word for it");
        w.Coins = 100; TouchMount(f, "mhall"); Check(f.TalkLine.Contains(f.T("ui.mount.cannot_realm")), "too early"); Equal(1, f.TalkOptions.Count, "offered too early"); CloseBoard(f);
        Founded(w); Equal("ride_mount", w.ToggleRide(), "over a gate that is shut"); w.Coins = 3; TouchMount(f, "mhall"); Equal(1, f.TalkOptions.Count, "offered to somebody poor"); CloseBoard(f);
        w.Coins = 100; TouchMount(f, "mhall", "ui.mount.raise"); Equal(100 - w.Mount.RaiseCoins, w.Coins, "what it costs"); Check(w.GateRaised && w.AtGate == null, "raised"); CloseBoard(f);
        TouchMount(f, "mgate"); Check(f.TalkLine.Contains(f.HouseCalled), "the name on the gate"); CloseBoard(f); Check(w.ToggleRide() == null && w.Riding, "still not allowed to fly"); w.ToggleRide();
        w.PassDays(w.Mount.FirstDays); Frames(f, 2); Pupil first = w.AtGate; Check(first != null, "nobody came"); Equal(f.T("ui.mount.todo_gate"), f.ErrandLine, "what to do");
        Whole(AskMount(f, first.Def.Id, "talk.ask.why_come")); Whole(AskMount(f, first.Def.Id, "talk.ask.turn_away")); Equal(PupilState.Away, first.State, "turned away");
        // Everybody comes once, and whoever was turned away comes again after the others.
        var came = new List<Pupil> { first };
        for (int i = 0; i < 5; i++)
        {
            w.PassDays(w.Mount.ArriveDays); Frames(f, 2); w.MountNews.Clear(); Pupil p = w.AtGate; Check(p != null, "nobody came after " + i); came.Add(p); Whole(AskMount(f, p.Def.Id, null));
            Whole(AskMount(f, p.Def.Id, "talk.ask.take_in")); Equal(PupilState.Home, p.State, "taken in"); w.Rice = w.Mount.RiceMost; if (w.RaidDue) w.NextRaidDay = w.Day + 5;
        }
        Check(came.Take(5).Distinct().Count() == 5 && came[5] == first, "who came: " + string.Join(" ", came.Select(p => p.Def.Key))); w.PassDays(1); Check(w.AtGate == null && w.NextPupilDay == -1, "one too many");
        Check(Enumerable.Range(0, 30).Select(i => string.Join("", Started(seed: "o" + i).World.PupilOrder().Select(p => p.Def.Key))).Distinct().Count() > 15, "always the same order");
        // A sect gives the gate its name; somebody of another house may not raise one.
        World x = Started().World; Founded(x); Check(x.WhyNotRaise != "house" && !x.GateRaised, "a new world has no gate");
    }

    static void MountDays()
    {
        GameFlow f = WithGate(); World w = f.World; w.RehearsePupils(0); w.NextRaidDay = -1; Hush(f); w.Rice = 10;
        foreach (string key in PupilKeys) { Pupil p = PupilBy(w, key); Whole(AskMount(f, p.Def.Id, null)); }
        void Work(string key, string job) { Pupil p = PupilBy(w, key); Hush(f); Frames(f, 1200); Stand(f, p.Position + new Vec2(-0.5f, -0.6f)); f.Press(GameAction.Interact); Choose(f, "talk.ask.job"); Equal(6, f.TalkOptions.Count, "jobs"); Choose(f, "talk.ask.job_" + job); CloseBoard(f); }
        Work("ox", "field"); Work("pot", "field"); Work("exam", "books"); Work("storm", "gate"); Work("quiet", "herbs");
        Vec2 field = w.LandMap.Ground.Points["mfield"]; Hush(f); Stand(f, w.LandMap.Ground.Points["mspring"]); Frames(f, 60 * 90); Check(Vec2.Distance(PupilBy(w, "ox").Position, field) < 4 && !PupilBy(w, "ox").Moving, "he never got to the field"); Check(Vec2.Distance(PupilBy(w, "storm").Position, w.LandMap.Ground.Points["mgate"]) < 4, "nobody at the gate");
        int rice = w.Rice; w.PassDays(3); Equal(rice + 3 * (2 * w.Mount.FieldRice - 5), w.Rice, "rice"); Equal(3, w.Insights, "what was read"); Equal(1, w.HerbShelf, "herbs"); w.MountNews.Clear();
        TouchMount(f, "mspring", "ui.mount.take_herbs"); Check(w.HerbShelf == 0 && w.Bag.Count(b => b.Def.Id == "heal.powder") == 1, "herbs in the bag"); foreach (string p in w.LandMap.Ground.Points.Keys) { TouchMount(f, p); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); }
        int coins = w.Coins; rice = w.Rice; Whole(AskMount(f, MountCook(w), "talk.ask.rice")); Equal(coins - w.Mount.RiceCoins, w.Coins, "what rice costs"); Equal(rice + w.Mount.RiceBag, w.Rice, "more rice");
        // Without rice they wait a while, and then they go.
        foreach (Pupil p in w.Pupils) p.Job = PupilJob.Rest; w.Rice = 0; int trust = PupilBy(w, "ox").Trust; w.PassDays(1); Check(PupilBy(w, "ox").Trust < trust, "nobody minds being hungry"); Hush(f); Frames(f, 400); Whole(f.Message); Check(w.MountNews.Count == 0, "not told"); w.PassDays(12); Check(w.Pupils.All(p => p.State == PupilState.Away || p.State == PupilState.Waiting) && w.Pupils.Count(p => p.State == PupilState.Away) >= 4, "they stay for nothing");
        w.Rice = 30; w.PassDays(8); Frames(f, 2); Check(w.AtGate != null, "nobody comes back"); Whole(Tell(f, w.AtGate.Def.Id, null)); Check(w.AtGate.Since >= 0, "they were here");
        // A long time alone makes them grow, not starve.
        w.RehearsePupils(1); w.Rice = 0; w.PassDays(3600); Check(w.Pupils.All(p => p.State == PupilState.Home && p.Skill == World.SkillMost), "ten years"); Check(!w.RaidDue, "a night straight away");
        TouchMount(f, "mhall", "ui.mount.robe"); Check(w.Bag.Exists(b => b.Def.Id == World.HouseRobe), "no robe"); CloseBoard(f); TouchMount(f, "mhall"); Equal(1, f.TalkOptions.Count, "a second robe"); CloseBoard(f);
        foreach (string key in PupilKeys) for (int i = 0; i < 3; i++) Whole(AskMount(f, PupilBy(w, key).Def.Id, "talk.ask.pupil_tale_" + i));
    }

    static void MountErrands()
    {
        int stuck = 0, told = 0, trips = 0;
        for (int n = 0; n < 6; n++)
        {
            GameFlow f = WithGate("e" + n); World w = f.World; w.RehearsePupils(0); w.Rice = 40; w.NextRaidDay = -1;
            foreach (string key in PupilKeys)
                foreach (string to in new[] { "plain", "coast", "town", "plain", "coast" })
                {
                    Pupil p = PupilBy(w, key); if (p.State != PupilState.Home) continue;
                    w.Rice = 40; w.MountNews.Clear(); if (!w.AtMount) { w.RehearseMount(); } Hush(f); Frames(f, 1); if (trips < 5) { Frames(f, 600); Stand(f, p.Position + new Vec2(-0.5f, -0.6f)); f.Press(GameAction.Interact); Choose(f, "talk.ask.errand"); Choose(f, "ui.map.land." + to); Whole(f.TalkLine); CloseBoard(f); } else w.Send(p.Def.Id, (Place)Enum.Parse(typeof(Place), char.ToUpper(to[0]) + to.Substring(1)));
                    Equal(PupilState.Errand, p.State, "not sent"); Check(!w.IsHere(w.PersonOf(p.Def.Id)), "still here"); trips++; int coins = w.Coins; w.PassDays(w.Mount.ErrandDays); Check(w.MountNews.Count == 1, "no word of it");
                    if (p.State == PupilState.Home) { Check(w.Coins > coins, "nothing earned"); if (w.MountNews[0].key == "news") { told++; Check(w.Heard.Contains("told." + w.MountNews[0].what), "a place that is not marked"); } continue; }
                    stuck++; Equal(PupilState.Stuck, p.State, "where is " + key); Whole(f.ErrandLine);
                    if (stuck % 3 == 0) { int trust = p.Trust; w.PassDays(w.Mount.StuckDays); Check(p.State == PupilState.Home && p.Trust < trust, "never came back alone"); continue; }
                    // Somebody has to go and get them.
                    if (!w.AtPlain) { Hush(f); Stand(f, w.LandMap.Ground.Gates[Place.Plain]); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Equal(Place.Plain, w.Place, "down again"); Equal(f.T("ui.mount.down_again"), f.Message, "what is said"); Check(Vec2.Distance(w.PlayerPos, w.StairAt) < 2, "came out somewhere else"); }
                    Hush3(f); if (p.ErrandTo == Place.Coast) { w.RehearseGate(Place.Coast); Frames(f, 1); Hush3(f); f.Press(GameAction.Interact); Equal(Place.Coast, w.Place, "the shore"); Hush3(f); }
                    Frames(f, 1); int skill = p.Skill; Check(w.IsHere(w.PersonOf(p.Def.Id)), key + " is not at " + p.ErrandAt); Hush3(f); Whole(Tell(f, p.Def.Id, "talk.ask.fetch")); Check(p.State == PupilState.Home && p.Skill == skill + 1, "not fetched");
                    if (w.AtCoast) { w.RehearseGate(Place.Plain); Hush3(f); f.Press(GameAction.Interact); CloseBoard(f); Check(w.AtPlain, "back over the fields"); Hush3(f); } else CloseBoard(f);
                }
        }
        Check(told > 10 && stuck > 8 && stuck < trips / 2, trips + " trips, " + told + " with news, " + stuck + " stuck"); Console.WriteLine("      (" + trips + " chuyến xuống núi, " + told + " lần có tin, " + stuck + " lần phải đi đón)");
    }

    /// <summary>Hands for a lesson. They see the ring late, and move when so much of it is left.</summary>
    static Func<World, PlayerInput> TeachHands(int leftMs, bool walks, int late = 0)
    {
    Vec2 chosen = Vec2.Zero; long of = -1;
    return w =>
    {
        var input = new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0) }; World.LessonState l = w.Lesson; if (l == null) return input;
        if (l.Phase != BeatPhase.Aim && l.Phase != BeatPhase.Lock) return input;
        Vec2 toMe = (w.PlayerPos - l.With.Position).NormalizedOr(new Vec2(1, 0)); var side = new Vec2(-toMe.Y, toMe.X); Vec2 middle = w.LandMap.Ground.Points[MountDef.Yard] + new Vec2(0, -1.2f); if (Vec2.Distance(w.PlayerPos + side, middle) > Vec2.Distance(w.PlayerPos - side, middle)) side *= -1;
        if (l.HitMs - w.TimeMs + late > (w.TimeMs < w.DashReadyMs ? Math.Max(460, leftMs) : leftMs)) return input;
        if (of != l.HitMs) { of = l.HitMs; chosen = side; } else side = chosen; // one way out, not to and fro
        input.Move = side; if (!walks) input.Press = Command.Dash; return input;
    };
    }
    static void Lessons()
    {
        var lines = new List<string>(); int rushed = 0, waited = 0;
        foreach (string key in PupilKeys)
            foreach (int skill in new[] { 0, 8 })
            {
                int Run(Func<World, PlayerInput> hands, out string tag, out int better)
                {
                    GameFlow f = WithGate("w1"); World w = f.World; w.RehearsePupils(skill); w.NextRaidDay = -1; Pupil p = PupilBy(w, key); Hush(f);
                    TouchMount(f, "myard"); int n = f.TalkOptions.ToList().FindIndex(o => o.Text.Contains(f.LabelOf(p.Def.Id)) || o.Text.ToLowerInvariant().Contains(f.LabelOf(p.Def.Id).ToLowerInvariant())); Check(n >= 0, key + " is not offered"); f.Press(GameAction.Choice1 + n); Check(w.Lesson != null && f.Screen == GameScreen.Play, "no lesson"); Whole(f.MountLine);
                    f.Autopilot = hands; int good = 0; tag = null; int hp = w.PlayerHp;
                    for (int i = 0; i < 9000 && w.Lesson != null; i++) { f.Update(0.01); foreach (GameEvent e in w.Events) { if (Environment.GetEnvironmentVariable("TRACE") == key) if (e.Kind.ToString().StartsWith("Thrust") || e.Kind.ToString().StartsWith("Dash")) Console.WriteLine(w.TimeMs + " " + e.Kind + " " + e.Amount + " " + e.Tag + " gap " + Vec2.Distance(w.PlayerPos, p.Position) + " me " + w.PlayerPos.X + "," + w.PlayerPos.Y + " " + w.Action); if (e.Kind == EventKind.ThrustLanded) good = e.Amount; if (e.Kind == EventKind.LessonEnded) tag = e.Tag; } }
                    Check(tag != null, key + ": the lesson never ended"); Equal(hp, w.PlayerHp, "a wooden sword that kills"); Whole(f.Message); better = p.Skill - skill; f.Autopilot = Idle; Frames(f, 40); Check(!w.CanTeachAtYard(p.Def.Id), "twice in one day"); return good;
                }
                int late = Run(TeachHands(280, false), out _, out int up); int step = Run(TeachHands(430, true), out _, out _); int early = Run(TeachHands(5000, false), out _, out _); int none = Run(Idle, out string bad, out int nothing);
                Check(late >= 4, key + " " + skill + ": a dash at the last moment only got " + late); Check(up >= 1, key + ": nothing learned"); Check(none == 0 && nothing == 0 && bad == "none", key + ": standing still got " + none); rushed += early; waited += late;
                lines.Add(key + (skill > 5 ? "+" : "") + " " + late + "/" + step + "/" + early);
            }
        Console.WriteLine("      (tránh đúng trong 5 nhát, lướt sát/bước sát/hấp tấp: " + string.Join(", ", lines) + ")"); Check(rushed <= waited * 3 / 4, "rushing does as well as waiting: " + rushed + "/" + waited);
        // Nobody strikes a pupil, and what was read goes into the lesson.
        GameFlow g = WithGate(); World y = g.World; y.RehearsePupils(0); y.NextRaidDay = -1; y.Insights = 5; TouchMount(g, "myard", null); g.Press(GameAction.Choice1); g.Autopilot = w => { PlayerInput i = TeachHands(280, false)(w); if (i.Press == Command.None) i.Press = Command.Slash; return i; }; bool refused = false;
        int before = y.Pupils.Sum(p => p.Skill); for (int i = 0; i < 9000 && y.Lesson != null; i++) { g.Update(0.01); refused |= y.Events.Any(e => e.Kind == EventKind.CommandRefused && e.Tag == "lesson"); Check(!y.Events.Any(e => e.Kind == EventKind.SlashStarted), "struck a pupil"); } Check(refused, "nothing was said"); Equal(3, y.Insights, "what was read is used"); Check(y.Pupils.Sum(p => p.Skill) >= before + 2, "it did not help");
    }

    /// <summary>Hands for a night: to whoever is furthest up, and strike; out of the way of the big ones.</summary>
    static Func<World, PlayerInput> DefendSlowly(int late)
    {
        // Sees everything late, and does not strike as fast as the blade allows.
        var seen = new Queue<PlayerInput>(); long next = 0;
        return w => { PlayerInput now = Defend(w); seen.Enqueue(now); PlayerInput old = seen.Count > late / 10 ? seen.Dequeue() : new PlayerInput { AimPoint = now.AimPoint }; if (old.Press == Command.Slash) { if (w.TimeMs < next) old.Press = Command.None; else next = w.TimeMs + 700; } return old; };
    }
    static PlayerInput Defend(World w)
    {
        Climber best = null; foreach (Climber c in w.Climbing) if (!c.Gone && !c.Leaving && (best == null || w.LeftFor(c) < w.LeftFor(best))) best = c;
        Vec2 to = best == null ? w.StepAt(0, w.StepFar(0) * 0.7f, out _) : best.Position; Vec2 d = to - w.PlayerPos; var input = new PlayerInput { AimPoint = to };
        Climber slam = w.Climbing.Find(c => c.SlamAtMs >= 0 && c.SlamAtMs - w.TimeMs < 260 && Vec2.Distance(c.Position, w.PlayerPos) < w.Mount.SlamReach + 0.2f);
        if (slam != null) { input.Move = (w.PlayerPos - slam.Position).NormalizedOr(new Vec2(1, 0)); input.Press = Command.Dash; return input; }
        if (d.Length > 1.2f) { List<Vec2> way = w.LandMap.Ways(0.35f, w.Floor).Find(w.PlayerPos, to); input.Move = ((way.Count > 0 ? way[0] : to) - w.PlayerPos).NormalizedOr(Vec2.Zero); }
        if (best != null && d.Length < 1.7f) input.Press = Command.Slash; return input;
    }

    static void Nights()
    {
        string[] ways = { "một mình không đá", "hai đệ tử mới", "năm đệ tử và đá trận", "không ai động tay", "một mình, đêm thứ bảy", "năm đệ tử và đá, đêm thứ bảy" }; var won = new int[6]; var taken = new int[6]; var secs = new double[6]; var hurt = new int[6]; var gate = new object(); const int Worlds = 8;
        System.Threading.Tasks.Parallel.For(0, Worlds * 6, k =>
        {
            int way = k / Worlds; GameFlow f = WithGate("n" + k % Worlds); World w = f.World; w.RehearsePupils(way == 2 || way == 5 ? 4 : 0); if (way > 3) w.NightsHeld = 6;
            if (way == 2 || way == 5) { TouchMount(f, "mbell"); CloseBoard(f); foreach (int i in new[] { 1, 3, 4 }) { Hush(f); Stand(f, w.StoneAt[i]); if (w.WildThing != "mstone." + i || w.TalkPartner != null || w.SpotInReach != null) { w.RehearseStone(i, (WardStone)(1 + i % 3)); continue; } Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.Message); Check(w.Stones[i] == WardStone.Root, "a stone that sleeps"); w.RehearseStone(i, (WardStone)(1 + i % 3)); } Equal(3, w.StonesSet, "stones"); }
            else for (int i = way == 1 ? 2 : 0; i < 5; i++) { if (way == 1) w.Pupils[i].State = PupilState.Away; else if (i >= 2) w.Pupils[i].State = PupilState.Away; else w.Pupils[i].Skill = 0; }
            w.RehearseNightDue(); Whole(f.ErrandLine); TouchMount(f, "mbell", "ui.mount.night_start"); Check(w.NightOn && f.Screen == GameScreen.Play, "no night"); Whole(f.MountLine); Check(!w.IsSafePoint, "a safe night");
            if (way == 0 || way == 3 || way == 4) foreach (Pupil p in w.Pupils) p.State = PupilState.Away; f.Autopilot = way == 3 ? Idle : DefendSlowly(250); long from = w.TimeMs; string tag = null; int hp = w.PlayerHp;
            for (int i = 0; i < 30000 && w.NightOn; i++) { f.Update(0.01); foreach (GameEvent e in w.Events) { if (e.Kind == EventKind.NightEnded) tag = e.Tag; if (e.Kind == EventKind.PlayerHit) lock (gate) hurt[way]++; } if (f.Screen == GameScreen.Play && w.NightOn) { if (i % 50 == 0) Whole(f.MountLine); } }
            Check(tag != null, "the night never ended: way " + way + " came " + w.NightCame + "/" + w.NightTotal + " screen " + f.Screen + " alive " + w.PlayerAlive + " " + w.Place + " " + string.Join(";", w.Climbing.Where(c => !c.Gone).Select(c => c.Kind + " " + c.Along + "/" + w.StepFar(c.Way) + " " + c.Leaving + " " + c.HeldUntilMs + " " + c.SlamAtMs)) + " now " + w.TimeMs); Whole(f.Message); Check(w.NextRaidDay >= w.Day && w.NextRaidDay <= w.Day + w.Mount.RaidDays && w.IsSafePoint || w.Action != PlayerAction.None || w.Sword != SwordLeg.None, "not over"); if (tag == "first" || tag == "clean") Check(w.Bag.Exists(b => b.Def.Id == World.NightBand), "nothing dropped");
            lock (gate) { if (tag != "lost") won[way]++; taken[way] += w.NightTaken; secs[way] += (w.TimeMs - from) / 1000.0; }
        });
        for (int i = 0; i < 6; i++) Console.WriteLine("      " + ways[i] + ": giữ được " + won[i] + "/" + Worlds + ", lọt " + (taken[i] / (float)Worlds).ToString("0.0") + ", " + (secs[i] / Worlds).ToString("0") + " giây, trúng đòn " + hurt[i]);
        Check(won[3] == 0, "nobody had to do anything"); Check(won[2] == Worlds, "five pupils and three stones were not enough"); Check(won[1] >= Worlds / 2, "too hard with two"); Check(taken[2] <= taken[1], "stones do not help");
        // Nobody can walk away from it, whoever falls loses the night, and whoever stays away for days hears about it.
        GameFlow g = WithGate(); World y = g.World; y.RehearsePupils(0); y.RehearseNightDue(); TouchMount(g, "mbell", "ui.mount.night_start"); Frames(g, 200); Check(!y.CanWalk, "walked away"); for (int i = 0; i < 5 && y.NightOn; i++) y.DamagePlayer(100000, "climber.slam"); Frames(g, 60); Check(y.AtMount && y.PlayerAlive && !y.NightOn && y.NightsLost == 1 && Vec2.Distance(y.PlayerPos, y.LandMap.Ground.Points[MountDef.Gate]) < 2, "after falling: " + y.Place + " " + y.NightOn);
        foreach (int skill in new[] { 0, 9 }) { y.RehearsePupils(skill); y.RehearseNightDue(); y.MountNews.Clear(); y.Rice = 40; int held = y.NightsHeld; y.PassDays(y.Mount.RaidWaitDays + 1); Check(y.MountNews.Any(n => n.key == (skill == 0 ? "night_lost" : "night_held")), "skill " + skill + ": " + string.Join(",", y.MountNews.Select(n => n.key))); Equal(skill == 9, y.NightsHeld > held, "held"); }
        // The bell, once it rings, stops everybody once a night.
        y.Hear("mount_end.rung"); y.RehearsePupils(0); y.RehearseNightDue(); TouchMount(g, "mbell", "ui.mount.night_start"); g.Autopilot = w => new PlayerInput { AimPoint = w.PlayerPos }; Frames(g, 60 * 7); y.PlayerPos = y.LandMap.Ground.Points[MountDef.Bell]; Frames(g, 1); Equal(g.T("ui.prompt.ring_now"), g.InteractPrompt, "the rope"); g.Press(GameAction.Interact); Climber far = y.Climbing.First(c => !c.Gone && !c.Leaving); float along = far.Along; Frames(g, 60); Equal(along, far.Along, "they went on"); Check(!y.CanRingNow, "twice in a night");
    }

    static void MountStory()
    {
        foreach (string end in new[] { "rung", "taught", "swept" })
        {
            GameFlow f = OnMount(); World w = f.World; w.Coins = 100; Check(AskMount(f, Mender(w), "talk.ask.mount_steps").Contains("đầm"), "the steps"); Check(f.ErrandLine != null, "nothing to do");
            Whole(AskMount(f, MountCook(w), "talk.ask.mount_house")); Whole(AskMount(f, MountCook(w), "talk.ask.mount_mender"));
            TouchMount(f, "mhall", "ui.mount.raise"); CloseBoard(f); w.RehearsePupils(end == "taught" ? 4 : 0); w.Rice = 40; w.NextRaidDay = -1; Whole(AskMount(f, Mender(w), "talk.ask.mount_climbers"));
            foreach (string c in World.MountClues) { Hush(f); Stand(f, w.PersonOf(Mender(w)).Position + new Vec2(-0.5f, -0.6f)); f.Press(GameAction.Interact); Check(f.TalkOptions.All(o => o.Text != f.T("talk.ask.mount_owned")), "asked too early"); CloseBoard(f); TouchMount(f, c); CloseBoard(f); }
            Equal(3, w.MountCluesFound, "clues"); Equal(f.T("ui.mount.todo_mender"), f.ErrandLine, "who to ask"); Whole(AskMount(f, MountCook(w), "talk.ask.mount_shoes")); Whole(AskMount(f, Mender(w), "talk.ask.mount_bell")); Whole(AskMount(f, Mender(w), "talk.ask.mount_owned"));
            Check(w.MenderOwned, "he said nothing"); Equal(f.T("ui.mount.todo_end"), f.ErrandLine, "what now"); Whole(AskMount(f, MountCook(w), "talk.ask.mount_knew")); foreach (string key in PupilKeys) Whole(AskMount(f, PupilBy(w, key).Def.Id, "talk.ask.pupil_mender"));
            if (end == "rung") { Whole(AskMount(f, Mender(w), "talk.ask.mount_wait_rung")); Check(!w.CanEndMount("rung"), "before anybody held the mountain"); w.NightsHeld = 1; w.Hear("town_end.told"); if (w.CurfewLifted) Whole(AskMount(f, Mender(w), "talk.ask.mount_cut")); }
            if (end == "swept") Whole(AskMount(f, Mender(w), "talk.ask.mount_wait_taught"));
            string gift = World.PrizeOfMount(end); Check(AskMount(f, Mender(w), "talk.ask.mount_" + end).StartsWith(f.T("talk.stepmender.end_" + end).Substring(0, 20)), "how it ends"); Equal(end, w.MountEnd, "the end"); Check(w.Bag.Exists(b => b.Def.Id == gift), "nothing in the hand"); foreach (string o in new[] { "rung", "taught", "swept" }) Check(!w.CanEndMount(o), "twice");
            Frames(f, 2); Equal(end != "rung", w.IsHere(w.PersonOf(Mender(w))), "is he there"); foreach (string p in w.LandMap.Ground.Points.Keys) { TouchMount(f, p); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); } if (end != "rung") AskEverything(f, Mender(w)); Hush(f); AskEverything(f, MountCook(w)); Equal(end == "swept" ? w.Mount.Climbers - 2 : w.Mount.Climbers, w.ClimbersOf(0), "who still climbs");
            // Who else has something to say.
            w.Place = Place.Temple; Frames(f, 1); w.Place = Place.Mount; Whole(f.T("talk.abbot.mount_" + end)); Hush(f); Stand(f, w.LandMap.Ground.Gates[Place.Plain]); f.Press(GameAction.Interact); Equal(Place.Plain, w.Place, "down"); Hush3(f); Whole(Ask(f, "dikekeeper", "talk.ask.mount_dike"));
        }
    }

    static void MountYears()
    {
        foreach (int years in new[] { 1, 10, 100 })
            foreach (string end in new[] { null, "mount_end.rung", "mount_end.taught", "mount_end.swept" })
            {
                if (end != null && years != 100) continue;
                GameFlow f = Inside("t0", Kind); World w = f.World; Founded(w); w.RehearsePupils(2); if (end != null) { w.Hear("mender_owned"); w.Hear(end); if (end.EndsWith("rung")) w.Hear("gone." + Mender(w)); }
                ShutDoor(f, years, false); CloseBoard(f); w.RehearseMount(); Hush(f); w.Coins = 200; Frames(f, 5);
                foreach (VillagerDef v in w.Mount.People.Concat(w.Mount.Pupils.Select(p => p.Person))) { if (!w.IsHere(w.PersonOf(v.Id))) { Check(v.Trade == MountDef.Mender && end == "mount_end.rung", v.Trade + " is not here after " + years); continue; } Hush(f); AskEverything(f, v.Id); }
                if (years == 100) Check(w.IsHeir(MountCook(w)) && !w.IsHeir(Mender(w)), "who is still alive");
                foreach (string p in w.LandMap.Ground.Points.Keys) { TouchMount(f, p); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); } if (f.ErrandLine != null) Whole(f.ErrandLine);
            }
    }

    static IEnumerable<string> MountPictures(World w)
    {
        MountDef d = w.Mount;
        w.Place = Place.Mount; foreach (PlainTile t in MountGround.Of(w.LandMap, d)) yield return t.Picture;
        foreach (string s in d.Landmarks.SelectMany(l => l.Bodies).Concat(d.Wood).Select(b => b.Prop).Concat(w.Goods.Spots.Where(s => s.Place == Place.Mount).Select(s => s.Prop)).Concat(d.Lairs.Select(l => "foe_" + l))) yield return s;
        foreach (string s in new[] { "mount_cliff", "mount_stair", "mount_wardstone", "mount_wardstone_root", "mount_wardstone_thunder", "mount_wardstone_mirror" }) yield return s;
    }
    static void MountWords()
    {
        GameFlow f = Foot(); World w = f.World; MountDef d = w.Mount;
        foreach (string id in d.Landmarks.Select(l => l.Id)) { Whole(f.T("ui.mark." + id)); Whole(f.T("ui.mark." + id + ".first")); Whole(f.T("ui.prompt.wild." + id)); Whole(f.T("ui.mount." + id + ".text").Replace("{0}", "")); }
        foreach (string id in d.Lairs) { Whole(f.T("ui.shade.beast." + id)); foreach (string k in new[] { "", ".hint", ".gone" }) Whole(f.T("ui.foe." + id + k)); }
        string source = string.Concat(new[] { "Mount.cs", "MountTalk.cs" }.Select(x => File.ReadAllText(Path.Combine(dataDir, "..", "Core", x))));
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(source, "\"((?:ui|talk)\\.[a-z0-9_.]+[a-z0-9])\"")) if (!m.Groups[1].Value.EndsWith("_")) Check(f.HasText(m.Groups[1].Value) || m.Groups[1].Value.Split('.').Length < 3, "no words for " + m.Groups[1].Value);
        foreach (string key in PupilKeys) foreach (string k in new[] { "name", "no_name", "waiting", "back", "why", "taken", "turned", "home_0", "home_1", "home_2", "tale_0", "tale_1", "tale_2", "stuck", "fetched", "mender" }) Whole(f.T("talk.pupil_" + key + "." + k).Replace("{self}", ""));
        foreach (string k in new[] { "grown", "alone", "left", "hungry", "stuck", "news", "coins", "night_held", "night_lost" }) Whole(f.T("ui.mount.news." + k).Replace("{0}", "").Replace("{1}", ""));
        foreach (string k in new[] { "thrust_good", "thrust_hit", "thrust_far", "lesson_good", "lesson_none", "lesson_stage", "night_first", "night_clean", "night_held", "night_lost", "through_thief", "through_brute", "through_torch", "stone_none", "stone_root", "stone_thunder", "stone_mirror", "trust_low", "trust_fair", "trust_high" }) Whole(f.T("ui.mount." + k));
        var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3])); var want = MountPictures(w).Distinct().Where(n => !drawn.Contains(n)).ToList(); Check(want.Count == 0, "not drawn: " + string.Join(", ", want));
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"mhall\", \"clear\"", "\"id\": \"hall\", \"clear\"", "a landmark that is missing"); Bad("\"warnMs\": 620,", "\"warnMs\": 625,", "half a tick"); Bad("\"lockMs\": 320", "\"lockMs\": 600", "locked before it is raised"); Bad("\"apart\": 1.5", "\"apart\": 2.5", "a wall with holes"); Bad("\"trade\": \"pupil_quiet\"", "\"trade\": \"pupil_ox\"", "twice the same"); Bad("\"trade\": \"stepmender\"", "\"trade\": \"mason\"", "nobody mends the steps");
        Throws<DataException>(() => ItemCatalog.Parse(Data().Items.Replace("\"id\": \"feet.thirtysix\"", "\"id\": \"feet.thirtyfive\""), tuning, Folk()), "an end that gives nothing");
    }

    static void MountSaved() => WithStore(store =>
    {
        // Written by the version before the mountain, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v27.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.AtPlain && w.Day == 3 && w.Companions.Count == 1 && w.Companions[0].Name == "Rơm Vàng" && w.LandMap.Ground.Solid.Count == 176 && !w.GateRaised && w.Pupils.All(p => p.State == PupilState.Unseen), "the old world"); foreach (Pupil p in w.Pupils) Check(f.Session.Names.Has(p.Def.Id), p.Def.Key + " has no name");
        void Again(string where) { CloseBoard(f); Hush(f); foreach (GreatState g in w.KnownGreats()) g.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        Founded(w); ClimbUp(f); Again("before the gate"); Check(w.AtMount, "not on the mountain"); w.Coins = 100; TouchMount(f, "mhall", "ui.mount.raise"); w = f.World; Again("raised"); w.PassDays(1); Frames(f, 2); string who = w.AtGate.Def.Key; Again("somebody waits"); Equal(who, w.AtGate.Def.Key, "somebody else waits");
        w.RehearsePupils(3); PupilBy(w, "ox").Job = PupilJob.Field; w.Send(PupilBy(w, "pot").Def.Id, Place.Coast); PupilBy(w, "exam").State = PupilState.Stuck; PupilBy(w, "exam").ErrandTo = Place.Plain; PupilBy(w, "exam").ErrandAt = "well"; w.RehearseStone(2, WardStone.Mirror); w.Rice = 17; w.NightsHeld = 2; w.Insights = 4;
        Again("a full house"); Check(PupilBy(w, "ox").Job == PupilJob.Field && PupilBy(w, "ox").Skill == 3 && PupilBy(w, "pot").State == PupilState.Errand && PupilBy(w, "exam").ErrandAt == "well" && w.Stones[2] == WardStone.Mirror && w.Rice == 17 && w.NightsHeld == 2 && w.Insights == 4, "the house after loading"); Frames(f, 2); Check(Vec2.Distance(PupilBy(w, "ox").Position, w.LandMap.Ground.Points["mfield"]) < 4, "he is not at work");
        TouchMount(f, "myard", null); f.Press(GameAction.Choice1); Check(w.Lesson != null, "no lesson"); f.Press(GameAction.Save); Check(f.Message != f.T("ui.save.done"), "saved in the middle of a lesson"); f.Autopilot = Idle; Frames(f, 60 * 40);
        string json = File.ReadAllText(store.MainPath); void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); } Bad("\"errandAt\": \"well\"", "\"errandAt\": \"moon\"", "nobody can be there"); Bad("\"state\": \"Stuck\"", "\"state\": \"Home\"", "at home and lost"); Bad("\"Mirror\"", "\"Mud\"", "no such stone"); Bad("\"rice\": 17", "\"rice\": 1700", "too much rice");
    });
}
