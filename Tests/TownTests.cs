using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static string Citizen(World w, string trade) => w.Town.Who(trade);

    /// <summary>In the town, in the morning.</summary>
    static GameFlow Streets(string seed = "w1", string save = "no-such-folder/slot.json")
    {
        GameFlow f = Field(seed, save);
        Go(f, Place.Town);
        Whole(f.Message);
        At(f, TownHour.Day);
        return f;
    }

    static int MsOf(World w, TownHour hour) => hour == TownHour.Day ? 0 : hour == TownHour.Dusk ? w.Town.HourMs[0] : w.Town.HourMs[0] + w.Town.HourMs[1];
    static void At(GameFlow f, TownHour hour) { f.World.TownMs = MsOf(f.World, hour); f.World.Watch.Clear(); Frames(f, 1); }
    static void Knock(GameFlow f, string thing, string option = null, TownHour hour = TownHour.Day) { At(f, hour); Touch(f, thing, option); }
    static string AskTown(GameFlow f, string trade, string option) { At(f, trade == "fence" ? TownHour.Night : TownHour.Day); return Tell(f, Citizen(f.World, trade), option); }

    static void TownMaps()
    {
        var shapes = new HashSet<string>(); int worst = 0, wood = 0;
        for (int i = 0; i < 60; i++)
        {
            World w = Started(seed: "map" + i).World;
            Vec2 up = w.PlainLand.Ground.Gates[Place.Town];
            Check(up.Y > w.Plain.Height - 3, "the road up starts in the middle of the field");
            w.Place = Place.Town;
            PlainMap m = w.LandMap; WildMap g = m.Ground; TownDef d = w.Town;
            worst = Math.Max(worst, g.Attempts); wood += g.Solid.Count; shapes.Add(string.Join(";", g.Points.Values));
            Equal(8, g.Points.Count, "landmarks"); Equal(d.Nooks, g.Nooks.Count, "hollows"); Equal(0, m.Lairs.Count, "lairs"); Equal(m.Props.Count, g.Solid.Count, "pictures"); Equal(1, g.Gates.Count, "gates");
            var all = g.Gates.Values.Concat(g.Points.Values).Concat(g.Nooks).ToList();
            Check(g.AllReached(all, w.Floor, tuning.PlayerRadius), "cut off in map" + i);
            foreach (Vec2 a in all) Check(all.Count(b => Vec2.Distance(a, b) < World.WildReach) == 1, "two things in one place");
            w.PlayerPos = g.Points["inn"]; w.Tick(new PlayerInput { AimPoint = w.PlayerPos });
            foreach (VillagerDef v in d.People)
            {
                w.TownMs = MsOf(w, v.Trade == "fence" ? TownHour.Night : TownHour.Day); w.Tick(new PlayerInput { AimPoint = w.PlayerPos });
                Vec2 at = w.PersonOf(v.Id).Position;
                Check(g.Solid.All(c => Vec2.Distance(c.Position, at) > c.Radius + 0.35f), v.Trade + " stands inside something");
                Check(g.Points.Values.All(p => Vec2.Distance(p, at) > tuning.TalkRange), v.Trade + " is in the way");
            }
            // Every round can be walked, and the first man passes the archive.
            var way = new WayFinder(g, w.Floor, tuning.PlayerRadius); List<List<string>> rounds = w.Rounds();
            Equal(d.Watchmen, rounds.Count, "men"); Check(rounds[0].Contains("archive"), "nobody minds the archive");
            foreach (List<string> r in rounds)
            {
                Equal(3, r.Distinct().Count(), "a round");
                for (int k = 0; k < 3; k++)
                {
                    Vec2 a = g.Points[r[k]], b = g.Points[r[(k + 1) % 3]]; List<Vec2> path = way.Find(a, b);
                    Check(path.Count > 0 && Vec2.Distance(path[path.Count - 1], b) < 0.8f, "no way from " + r[k] + " in map" + i);
                    float far = 0; foreach (Vec2 p in path) { Check(g.Solid.All(c => Geometry.DistancePointSegment(c.Position, a, p) > c.Radius + 0.2f), "through a wall in map" + i); far += Vec2.Distance(a, p); a = p; }
                    Check(far < Vec2.Distance(g.Points[r[k]], b) * 1.8f + 4, "a long way round: " + far);
                }
            }
        }
        Equal(60, shapes.Count, "the same town again");
        Check(wood / 60 > 110, "a village, not a town: " + wood / 60);
        Console.WriteLine("      (60 trấn, phải vẽ lại nhiều nhất " + worst + " lần, trung bình " + wood / 60 + " vật chắn)");
    }

    static void TownWalk()
    {
        double worst = 0, sum = 0;
        for (int i = 0; i < 3; i++)
        {
            GameFlow f = Streets("w" + i); World w = f.World; WildMap g = w.LandMap.Ground;
            void Walk(Vec2 to)
            {
                int day = w.Day; long from = w.TimeMs; w.TownMs = 0;
                foreach (Vec2 p in Route(w, w.PlayerPos, to)) for (int k = 0; k < 4000 && Vec2.Distance(w.PlayerPos, p) > 0.12f; k++) { f.Autopilot = x => new PlayerInput { Move = (p - x.PlayerPos).NormalizedOr(Vec2.Zero), AimPoint = p }; f.Update(0.01); }
                f.Autopilot = Idle; f.Update(0.01);
                Check(Vec2.Distance(w.PlayerPos, to) < 0.4f && w.Day == day && w.Hour == TownHour.Day, "never arrived");
                double s = (w.TimeMs - from) / 1000.0; worst = Math.Max(worst, s); sum += s;
            }
            var left = new List<string>(g.Points.Keys);
            while (left.Count > 0)
            {
                string next = left.OrderBy(p => Vec2.Distance(g.Points[p], w.PlayerPos)).First(); left.Remove(next);
                Walk(g.Points[next]); Check(w.HasSeen(next), "walked through " + next); Equal(next, w.WildThing, "what is here"); Whole(f.InteractPrompt); Whole(f.TownLine);
                f.Press(GameAction.Interact); Whole(f.TalkTitle); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f);
            }
            Equal(8, f.Marks().Count(m => m.seen && m.id != "pool" && m.id != "poster"), "marks"); foreach (var m in f.Marks()) Whole(m.name);
            Check(f.MapNote.StartsWith(f.T("ui.map.land.town")), "the wrong map: " + f.MapNote);
            Walk(g.Gates[Place.Plain]); f.Press(GameAction.Interact); Equal(Place.Plain, w.Place, "back out"); Equal("gate.Town", w.WildThing, "standing where one came out");
        }
        Console.WriteLine("      (đi hết tám mốc rồi về mất trung bình " + (int)(sum / 3) + " giây, chặng dài nhất " + (int)worst + " giây)");
    }

    static void TownHours()
    {
        GameFlow f = Streets(); World w = f.World; TownDef d = w.Town; int day = w.Day; var log = new List<string>();
        float dark = w.Darkness; Check(dark == 0, "dark in the morning");
        w.TownMs = 0;
        for (int t = 0; t < d.CycleMs; t += World.TickMs)
        {
            w.PlayerPos = d.Entry; w.Tick(new PlayerInput { AimPoint = w.PlayerPos });
            foreach (GameEvent e in w.Events) if (e.Kind == EventKind.HourTurned) { log.Add(e.Tag); Whole(f.T("ui.town.turned." + e.Tag)); }
            if (t % 5000 == 0) Whole(f.TownLine);
            if (w.TownMs > 0) { Check(Math.Abs(w.Darkness - dark) < 0.01f, "the light jumped"); } dark = w.Darkness;
            if (w.Hour != TownHour.Night) Check(w.Watch.Count == 0, "out before the drum"); else if (w.TownMs > MsOf(w, TownHour.Night) + 20) Equal(d.Watchmen, w.Watch.Count, "the watch");
        }
        Equal("dusk,night,day", string.Join(",", log), "the order"); Equal(0, w.TownMs, "a round"); Equal(day + 1, w.Day, "a day"); Check(w.Watch.Count == 0, "out in the morning");
        // The clock stands still anywhere else, and a day anywhere brings nobody a night.
        At(f, TownHour.Dusk); int ms = w.TownMs; Go(f, Place.Plain); Calm(w); Check(f.TownLine == null && w.Darkness == 0, "night in the fields"); Frames(f, 200); Check(w.TownMs - ms < 50, "ran on"); Go(f, Place.Town); Check(w.Hour == TownHour.Dusk, "another hour");
        // Waiting costs no day, sleeping does and ends in the morning.
        day = w.Day; w.Coins = 20; w.PlayerHp = 5; Knock(f, "inn", "ui.town.wait.night"); Check(w.Hour == TownHour.Night && w.Day == day, "waited"); Whole(f.Message);
        Frames(f, 300); Check(w.Watch.Count == d.Watchmen && w.Sheltered && !w.Chased && w.Caught == 0, "not a guest"); Whole(f.TownLine);
        Knock(f, "inn", "ui.town.inn.sleep", TownHour.Night); Whole(f.TalkLine); CloseBoard(f); Check(w.Day == day + 1 && w.Hour == TownHour.Day && w.PlayerHp == w.MaxHp && w.Coins == 20 - d.BedCoins, "a bed");
        // Who is up when.
        foreach (TownHour h in new[] { TownHour.Day, TownHour.Dusk, TownHour.Night }) { At(f, h); foreach (VillagerDef v in d.People) Equal(v.Trade == "fence" ? h == TownHour.Night : v.Trade == "innkeeper" || v.Trade == "captain" || h != TownHour.Night, w.IsHere(w.PersonOf(v.Id)), v.Trade + " by " + h); }
    }

    static Watchman Alone(World w, Vec2 at, Vec2 facing)
    {
        for (int i = w.Watch.Count - 1; i > 0; i--) w.Watch.RemoveAt(i);
        Watchman m = w.Watch[0]; m.Position = at; m.Facing = facing; m.State = WatchState.Walk; m.NoticedMs = 0; m.WaitMs = 100000; m.Path.Clear(); return m;
    }

    static void TownWatch()
    {
        GameFlow f = Streets(); World w = f.World; TownDef d = w.Town; WildMap g = w.LandMap.Ground;
        // An open place: 9 units free ahead.
        Vec2 eye = default; for (float x = 6; x < d.Width - 16 && eye.X == 0; x += 0.5f) for (float y = 5; y < d.Height - 5; y += 0.5f) { var p = new Vec2(x, y); if (g.Solid.All(c => Geometry.DistancePointSegment(c.Position, p, p + new Vec2(9, 0)) > c.Radius + 0.8f) && Vec2.Distance(p, g.Points["inn"]) > 12 && Vec2.Distance(p, g.Points["cellar"]) > 12) { eye = p; break; } }
        Check(eye.X > 0, "no open street");
        var east = new Vec2(1, 0);
        // Returns the time until he runs, or -1. He stands still and looks east.
        int Until(Vec2 at, Vec2 facing, int most, bool walk = false, PlayerAction? act = null)
        {
            At(f, TownHour.Night); w.PlayerPos = at; Frames(f, 1); Watchman m = Alone(w, eye, facing);
            for (int t = 0; t < most; t += World.TickMs)
            {
                m.Position = eye; if (m.State == WatchState.Walk) { m.Facing = facing; m.WaitMs = 100000; }
                w.PlayerPos = at; w.Tick(new PlayerInput { AimPoint = at + east, Move = walk ? new Vec2(0, t / 100 % 2 == 0 ? 1 : -1) : Vec2.Zero, Press = act == PlayerAction.Dash && t % 1500 == 0 ? Command.Dash : Command.None });
                if (m.State == WatchState.Chase) return t;
            }
            return -1;
        }
        int near = Until(eye + east * 2.5f, east, 4000), far = Until(eye + east * 6.5f, east, 4000);
        Check(near > 200 && far > near * 1.5f, "seen after " + near + " and " + far);
        Equal(-1, Until(eye + east * 9, east, 4000), "seen from too far"); Equal(-1, Until(eye + east * 3, new Vec2(-1, 0), 2500), "eyes in his back");
        // Quietly behind him nothing happens; walking there makes him turn round.
        Check(Until(eye + east * 2.2f, new Vec2(-1, 0), 6000, true) > 0, "deaf"); Equal(-1, Until(eye + east * 4.5f, new Vec2(-1, 0), 2500, true), "hears a mouse"); Check(Until(eye + east * 4.5f, new Vec2(-1, 0), 9000, false, PlayerAction.Dash) > 0, "somebody runs past him");
        // Things that help.
        void Wear(string id) { At(f, TownHour.Day); Item i = w.Bag.Find(x => x.Def.Id == id) ?? w.Gain(id, "found", null); if (!w.IsWorn(i)) w.Wear(i); Check(w.IsWorn(i), id); }
        void Bare(string id) { At(f, TownHour.Day); Item i = w.Bag.Find(x => x.Def.Id == id); w.TakeOff((GearSlot)i.Def.Slot); Check(!w.IsWorn(i), id); }
        Wear("robe.black"); Equal(-1, Until(eye + east * 6.5f, east, 4000), "black at night"); Wear("feet.cloth"); Equal(-1, Until(eye + east * 2.2f, new Vec2(-1, 0), 4000, true), "soft shoes");
        // The watch bows to a red lamp, a temple coat, or a paper, and never else.
        foreach (string id in new[] { World.RedLamp, "robe.disciple" }) { Wear(id); Equal(-1, Until(eye + east * 2.5f, east, 4000), id); Whole(f.TownLine); Check(f.TownLine.Contains(f.T("ui.town.hour.excused")), "not told"); if (id == World.RedLamp) Bare(id); else Wear("robe.road"); }
        Check(Until(eye + east * 2.5f, east, 4000) > 0, "still excused");
        w.Gain(World.NightPass, "given", null); Equal("pass", w.Excuse, "a pass in the pocket"); At(f, TownHour.Night); w.PlayerPos = eye + east * 2; Frames(f, 1); Alone(w, eye, east); Frames(f, 5); Whole(f.Message); Check(f.Message.Contains(f.T("ui.town.greets.pass")), f.Message);
        foreach (string k in new[] { "robe", "lamp" }) Whole(f.T("ui.town.greets." + k));
        w.Bag.RemoveAll(i => i.Def.Id == World.NightPass);
        // A wall in between.
        Column wall = null; Vec2 from = default, to2 = default; foreach (Column c in g.Solid) { from = c.Position - east * (c.Radius + 1); to2 = c.Position + east * (c.Radius + 1); if (g.Solid.All(o => o == c || Vec2.Distance(o.Position, from) > o.Radius + 1 && Vec2.Distance(o.Position, to2) > o.Radius + 1) && from.X > 2 && to2.X < d.Width - 2 && c.Radius > 0.8f && Vec2.Distance(c.Position, g.Points["inn"]) > 6 && Vec2.Distance(c.Position, g.Points["cellar"]) > 6) { wall = c; break; } }
        Check(wall != null, "no house stands alone"); eye = from; Equal(-1, Until(to2, east, 4000), "through a house");
    }

    static void TownChase()
    {
        GameFlow f = Streets(save: TempSave()); World w = f.World; TownDef d = w.Town; WildMap g = w.LandMap.Ground; w.Coins = 30;
        // Standing still: caught. First a warning, then fines that grow, then work.
        void Stay() { At(f, TownHour.Night); int n = w.Caught; Vec2 at = g.Points["stage"]; w.PlayerPos = at; Frames(f, 1); Watchman m = Alone(w, at + new Vec2(3, -0.5f), new Vec2(-1, 0)); m.State = WatchState.Look; m.LastSeen = at; for (int k = 0; k < 3000 && w.Caught == n; k++) Frames(f, 1); Equal(n + 1, w.Caught, "never caught"); Whole(f.Message); Check(w.Hour == TownHour.Day && !w.Chased && w.IsSafePoint && w.PlayerAlive, "after"); }
        int day = w.Day; Stay(); Check(w.Coins == 30 && w.Day == day + 1 && Vec2.Distance(w.PlayerPos, g.Points["inn"]) < 1, "a warning"); Check(f.Message.Contains(f.T("ui.town.caught.warned")), f.Message);
        int c = 30; foreach (int times in new[] { 1, 2, 3, 3 }) { Stay(); if (c >= d.FineCoins * times) { c -= d.FineCoins * times; Equal(c, w.Coins, "fine " + times); } else Equal(c, w.Coins, "fined all the same"); Check(Vec2.Distance(w.PlayerPos, g.Points["watch"]) < 1, "brought elsewhere"); }
        w.Coins = 0; day = w.Day; Stay(); Check(w.Coins == 0 && w.Day == day + 2, "worked it off"); Check(AskTown(f, "captain", null).EndsWith(f.T("talk.captain.again")), "he forgot");
        // While they run nothing can be done but leave, and dawn ends it.
        void Hunt() { At(f, TownHour.Night); w.PlayerPos = g.Gates[Place.Plain]; Frames(f, 1); Watchman m = Alone(w, w.PlayerPos + new Vec2(0, 6), new Vec2(0, -1)); m.LastSeen = w.PlayerPos; m.State = WatchState.Chase; Frames(f, 2); Check(w.Chased, "no chase"); }
        Hunt(); Check(!w.IsSafePoint, "safe"); Whole(f.TownLine); Whole(f.InteractPrompt); f.Press(GameAction.Save); Equal(f.T("ui.save.waiting"), f.Message, "saved in a chase");
        f.Press(GameAction.Interact); Equal(Place.Plain, w.Place, "did not get out"); Check(!w.Chased && w.Watch.Count == 0, "followed out"); Whole(f.Message); Calm(w); Go(f, Place.Town); Frames(f, 2); Check(!w.Chased, "waited at the gate");
        Hunt(); w.TownMs = d.CycleMs - 20; Frames(f, 4); Check(!w.Chased && w.Hour == TownHour.Day, "still running by day");
        // One night after another: somebody who only walks the roads, and somebody who runs for the next corner once seen.
        int seen = 0, nights = 24, away = 0; double free = 0;
        for (int i = 0; i < nights; i++)
        {
            GameFlow h = Streets("n" + i % 8); World x = h.World; At(h, TownHour.Night); WildMap y = x.LandMap.Ground; var way = new WayFinder(y, x.Floor, tuning.PlayerRadius);
            var spots = y.Points.Where(p => p.Key != "cellar" && p.Key != "gap").Select(p => p.Value).ToList();
            x.PlayerPos = y.Points["inn"]; Vec2 goal = spots[(i / 8 + 1) % spots.Count]; List<Vec2> path = way.Find(x.PlayerPos, goal); int step = 0; long begun = -1; int before = x.Caught; bool done = false, runs = false;
            for (int k = 0; k < 9000 && x.Hour == TownHour.Night && x.Caught == before && !done; k++)
            {
                if (x.Chased && !runs) { runs = true; seen++; begun = x.TimeMs; }
                if (runs && !x.Chased) { away++; free += (x.TimeMs - begun) / 1000.0; done = true; break; }
                if (runs && k % 40 == 0) { Watchman by = x.Watch.Where(m => m.State == WatchState.Chase).OrderBy(m => Vec2.Distance(m.Position, x.PlayerPos)).First(); var run = y.Solid.Where(s => s.Radius > 0.8f && Vec2.Distance(s.Position, x.PlayerPos) < 14).Select(s => s.Position + (s.Position - by.Position).NormalizedOr(new Vec2(1, 0)) * (s.Radius + 0.6f)).Where(p => p.X > 1 && p.Y > 1 && p.X < x.Floor.X - 1 && p.Y < x.Floor.Y - 1 && y.Solid.All(s => Vec2.Distance(s.Position, p) > s.Radius + 0.35f)).OrderBy(p => Vec2.Distance(p, x.PlayerPos) - 0.8f * Vec2.Distance(p, by.Position)).ToList(); if (run.Count > 0) { path = way.Find(x.PlayerPos, run[0]); step = 0; } }
                while (step < path.Count && Vec2.Distance(path[step], x.PlayerPos) < 0.25f) step++;
                if (step >= path.Count && !runs) { goal = spots[(k + i) % spots.Count]; path = way.Find(x.PlayerPos, goal); step = 0; }
                Vec2 dir = step < path.Count ? (path[step] - x.PlayerPos).NormalizedOr(Vec2.Zero) : Vec2.Zero;
                x.Tick(new PlayerInput { Move = dir, AimPoint = x.PlayerPos + dir, Press = runs && k % 130 == 0 ? Command.Dash : Command.None });
            }
        }
        Console.WriteLine("      (" + nights + " đêm đi lại không để ý: bị thấy " + seen + " đêm, chạy thoát " + away + ", mất trung bình " + (away == 0 ? 0 : (int)(free / away)) + " giây)");
        Check(seen >= nights / 3, "the watch sees nothing: " + seen); Check(away * 2 >= seen, "nobody gets away: " + away + "/" + seen); 
    }

    static void TownFinds()
    {
        var seen = new HashSet<string>(); var worlds = new HashSet<string>();
        for (int i = 0; i < 80; i++)
        {
            World w = Started(seed: "f" + i).World; var here = w.Spots.Where(s => s.Def.Place == Place.Town && s.Def.Nook >= 0).ToList();
            Equal(w.Town.Nooks, here.Count, "hollows"); Check(here.All(s => !s.Empty), "an empty hollow"); foreach (SpotState s in here) seen.UnionWith(s.Items);
            worlds.Add(string.Join(";", here.Select(s => string.Join(",", s.Items)))); var unique = w.Spots.SelectMany(s => s.Items).Where(id => w.Goods.Find(id).Slot != null).ToList(); Equal(unique.Count, unique.Distinct().Count(), "one thing in two places");
        }
        Check(worlds.Count > 75, "only " + worlds.Count + " kinds of world"); foreach (Bundle b in Started().World.Goods.TownBundles) foreach (string id in b.Items) Check(seen.Contains(id), id + " never turns up");
        GameFlow f = Streets(); World x = f.World;
        for (int i = 0; i < x.Town.Nooks; i++)
        {
            At(f, TownHour.Day); Stand(f, x.LandMap.Ground.Nooks[i]); SpotState s = x.SpotInReach; Check(s != null && s.Def.Nook == i, "nothing in hollow " + i); Whole(f.InteractPrompt);
            f.Press(GameAction.Interact); Whole(f.TalkLine); for (int k = 0; k < 6 && f.Screen == GameScreen.Talk && !s.Empty; k++) f.Press(GameAction.Choice1); CloseBoard(f); Check(s.Empty, "something stayed behind in " + s.Def.Id);
        }
    }

    static void TownPeople()
    {
        GameFlow f = Streets(); World w = f.World; TownDef d = w.Town; w.Coins = 200;
        foreach (VillagerDef v in d.People) { w.Bag.RemoveAll(i => i.Def.Cargo); At(f, v.Trade == "fence" ? TownHour.Night : TownHour.Day); AskEverything(f, v.Id); Whole(f.LabelOf(v.Id)); }
        Check(w.KnowsRounds, "she kept the rounds to herself");
        f = Streets(); w = f.World; w.Coins = 60; string smith = Citizen(w, "lanternsmith"), inn = Citizen(w, "innkeeper"), fence = Citizen(w, "fence"); int day = w.Day;
        Knock(f, "watch", "ui.town.watch.sweep"); Check(w.Coins == 60 + d.SweepCoins && w.Day == day + 1, "a day's work"); Whole(f.Message);
        w.Coins = 60; Check(w.WaresOf(smith).Count == 1 && w.Buy(smith, w.Goods.Find(World.RedLamp)) && w.Coins == 44, "the red lamp");
        // Her goods are only there at night, and the cook's shelf fills up again.
        At(f, TownHour.Day); SpotState cloth = w.Spots.Find(s => s.Def.OwnerId == fence); Check(!w.IsHere(cloth), "goods by daylight"); At(f, TownHour.Night); Check(w.IsHere(cloth) && w.WaresOf(fence).Count == 3, "nothing at night");
        At(f, TownHour.Day); w.PlayerPos = w.PersonOf(inn).Position + new Vec2(1.1f, 0.5f); Frames(f, 1); SpotState shelf = w.SpotInReach; Equal(inn, shelf?.Def.OwnerId, "the counter");
        Check(w.Take(shelf, "heal.rice").Contains(inn) && w.Shuns(inn), "he looked away"); Whole(AskTown(f, "innkeeper", null)); w.PassDays(1); AskTown(f, "innkeeper", "talk.ask.give_back"); Check(!w.Shuns(inn), "still owed"); w.PassDays(d.StockDays); Check(shelf.Items.Contains("heal.rice"), "an empty shelf");
        // The rounds, for nothing, to whoever dares to walk in at night.
        Check(!w.KnowsRounds, "knows already"); Knock(f, "watch", "ui.town.watch.roster", TownHour.Night); Check(w.KnowsRounds, "read nothing"); CloseBoard(f); Knock(f, "watch", null, TownHour.Night); Check(f.TalkOptions.All(o => o.Text != f.T("ui.town.watch.roster")), "twice"); CloseBoard(f);
        // Three evenings, three plays, and something is left on the bench.
        var plays = new HashSet<string>();
        for (int k = 0; k < 3; k++) { Check(!w.PuppetWaits, "too early"); Knock(f, "stage", "ui.town.stage.sit", k == 0 ? TownHour.Dusk : TownHour.Night); plays.Add(f.TalkLine); CloseBoard(f); w.PassDays(1); }
        Equal(3, plays.Count, "the same play"); Knock(f, "stage", "ui.town.stage.puppet"); CloseBoard(f); Check(w.Bag.Exists(i => i.Def.Id == World.Puppet) && !w.PuppetWaits, "no puppet");
        foreach (int n in new[] { 0, 1, 2 }) { Knock(f, "copyhouse", "ui.town.copyhouse.read"); CloseBoard(f); w.PassDays(1); }
        // Every bed tells of a place, until there is nothing left to tell.
        var told = new HashSet<string>(); w.Coins = 100; w.Heard.RemoveWhere(h => h.StartsWith("seen.") || h.StartsWith("told.")); for (int k = 0; k < 10; k++) { Knock(f, "inn", "ui.town.inn.sleep"); told.Add(f.TalkLine); CloseBoard(f); } Check(told.Count >= 5, "only " + told.Count + " rumours: " + string.Join("|", told));
        // The cuff.
        int years = w.Years; AskTown(f, "lanternsmith", null); Check(!w.CanOpenCuff, "no coat, no cuff"); w.Gain("robe.disciple", "lent", null); Whole(AskTown(f, "lanternsmith", "talk.ask.cuff")); Check(w.Years == years + d.CuffYears && w.Heard.Contains("cuff_open") && !w.CanOpenCuff, "the cuff");
    }

    static void TownStory()
    {
        GameFlow Ready(bool knows = true)
        {
            GameFlow f = Streets(); World w = f.World; w.Coins = 60;
            Equal(null, f.T("ui.town.todo_whose") == f.ErrandLine ? "too early" : null, "what now");
            Knock(f, "archive", "ui.town.archive.ask"); CloseBoard(f); Equal(f.T("ui.town.todo_night"), f.ErrandLine, "what now");
            Knock(f, "archive"); Check(f.TalkOptions.All(o => o.Text != f.T("ui.town.archive.window")), "in by daylight"); CloseBoard(f);
            Knock(f, "archive", "ui.town.archive.window", TownHour.Night); CloseBoard(f); Check(w.HoldsOrder, "no order"); Equal(f.T("ui.town.todo_whose"), f.ErrandLine, "what now");
            Whole(AskTown(f, "scribe", "talk.ask.whose_thumb")); Knock(f, "gap"); Check(f.TalkLine.Contains(f.T("ui.town.gap.known")), "the gap"); CloseBoard(f);
            Knock(f, "watch", "ui.town.watch.book"); CloseBoard(f); Equal(f.T("ui.town.todo_him"), f.ErrandLine, "what now");
            if (knows) { Whole(AskTown(f, "captain", "talk.ask.thumb")); Equal(f.T("ui.town.todo_choose"), f.ErrandLine, "what now"); }
            return f;
        }
        void After(GameFlow f, string end)
        {
            World w = f.World; TownDef d = w.Town; string captain = Citizen(w, "captain"); bool lifted = end != "kept";
            Check(w.TownSettled && w.CurfewLifted == lifted && !w.HoldsOrder && f.ErrandLine != f.T("ui.town.todo_choose"), end); Equal(end == "told" ? d.BadBedCoins : d.BedCoins, w.TownBedPrice, "a bed");
            foreach (string id in new[] { World.InkRing, World.NightPass, World.Clapper }) Equal(id == (end == "told" ? World.InkRing : end == "kept" ? World.NightPass : World.Clapper), w.Bag.Exists(i => i.Def.Id == id), id);
            At(f, TownHour.Night); w.PlayerPos = w.LandMap.Ground.Points["stage"]; Frames(f, 100); Equal(lifted ? 0 : d.Watchmen, w.Watch.Count, "who walks at night"); Whole(f.TownLine); Check(lifted || w.Excuse == "pass", "no pass"); At(f, TownHour.Day);
            Equal(!lifted, w.IsHere(w.PersonOf(captain)), "the captain"); Equal(end == "told", w.IsHere(w.PersonOf(Citizen(w, "fence"))), "the cellar by day");
            foreach (VillagerDef v in d.People) { At(f, v.Trade == "fence" ? TownHour.Night : TownHour.Day); if (w.IsHere(w.PersonOf(v.Id))) { if (lifted) Check(AskTown(f, v.Trade, null).EndsWith(f.T("talk." + v.Trade + "." + end)), v.Trade); AskEverything(f, v.Id); } }
            foreach (string p in w.LandMap.Ground.Points.Keys) foreach (TownHour h in new[] { TownHour.Day, TownHour.Night }) { Knock(f, p, null, h); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); }
            // What it is worth to those who paid for it.
            w.Hear("lamp_owned"); Go(f, Place.Plain); Calm(w); Frames(f, 1);
            if (lifted) Whole(Ask(f, "dikekeeper", "talk.ask.order_dike")); else { Ask(f, "dikekeeper", null); }
            Go(f, Place.Coast); if (w.Heard.Contains("captain_owned")) Whole(AskSea(f, "lampman", "talk.ask.purse")); Go(f, Place.Plain); Calm(w); Go(f, Place.Landing);
            if (lifted) Whole(Tell(f, World.FerrymanId, "talk.ask.order_her")); else { f.Press(GameAction.Interact); CloseBoard(f); }
        }
        GameFlow a = Ready(false); Whole(AskTown(a, "scribe", "talk.ask.post")); After(a, "told");
        a = Ready(); Whole(AskTown(a, "scribe", "talk.ask.post")); After(a, "told");
        a = Ready(); Check(AskTown(a, "captain", null).Length > 0 && !a.World.CanTellHim, "knows nobody"); Whole(AskTown(a, "captain", "talk.ask.give_order")); Check(AskTown(a, "captain", null).EndsWith(a.T("talk.captain.kept")), "after"); After(a, "kept");
        foreach (string how in new[] { "owned_up", "pier_girl" }) { a = Ready(); a.World.Hear(how); Whole(AskTown(a, "captain", "talk.ask.one_lived")); After(a, "walked"); }
    }

    static void TownYears()
    {
        foreach (int years in new[] { 1, 10, 100 })
            foreach (string end in new[] { null, "told", "kept", "walked" })
            {
                if (end != null && years == 10) continue;
                GameFlow f = Inside("t0", Kind); World w = f.World;
                w.Hear("has_order"); if (end != null) { w.Hear("town_end." + end); if (end != "kept") w.Hear("gone." + Citizen(w, "captain")); }
                ShutDoor(f, years, false); CloseBoard(f);
                w.Slain[Place.Slope] = w.Day; Go(f, Place.Slope); Calm(w); Go(f, Place.Plain); Calm(w); Go(f, Place.Town); At(f, TownHour.Day); w.Coins = 200; w.Gain("robe.disciple", "lent", null);
                foreach (string p in w.LandMap.Ground.Points.Keys) { Knock(f, p); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); }
                if (years == 100) Check(w.Town.People.All(v => w.IsHeir(v.Id) || w.HasGone(v.Id)), "nobody died in a hundred years");
                if (years == 100 && end == null) { Whole(AskTown(f, "scribe", "talk.ask.post")); Check(w.CurfewLifted, "nobody pastes it any more"); }
                foreach (VillagerDef v in w.Town.People) { At(f, v.Trade == "fence" ? TownHour.Night : TownHour.Day); if (!w.IsHere(w.PersonOf(v.Id))) { Check(v.Trade == "captain" && w.CurfewLifted, v.Trade + " is gone"); continue; } AskEverything(f, v.Id); }
            }
    }

    static void TownWords()
    {
        GameFlow f = Foot(); World w = f.World; TownDef d = w.Town;
        foreach (LandmarkDef l in d.Landmarks) { Whole(f.T("ui.mark." + l.Id)); Whole(f.T("ui.mark." + l.Id + ".first")); Whole(f.T("ui.prompt.wild." + l.Id)); Whole(f.T("ui.town." + l.Id + ".text")); if (l.Id != "cellar") Whole(f.T("ui.town.rumour." + l.Id).Replace("{0}", "")); if (l.Id != "gap") Whole(f.T("ui.town." + l.Id + ".night")); }
        foreach (VillagerDef v in d.People) foreach (string k in new[] { "name", "no_name", "waiting", "told", "walked" }) Whole(f.T("talk." + v.Trade + "." + k).Replace("{self}", ""));
        foreach (string k in new[] { "ui.map.gate.town", "ui.map.legend.rounds", "ui.wild.inn", "ui.town.seen", "ui.town.lost", "ui.town.turned.night_free" }) Whole(f.T(k));
        string art = Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json");
        var drawn = new HashSet<string>(File.ReadAllLines(art).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        var want = d.Landmarks.SelectMany(l => l.Bodies).Concat(d.Wood).Select(b => b.Prop).Concat(w.Goods.Spots.Where(s => s.Place == Place.Town).Select(s => s.Prop)).Concat(new[] { "town_redlamp", "town_mark_ask", "town_mark_see" }).Distinct().Where(n => !drawn.Contains(n)).ToList();
        Check(want.Count == 0, "not drawn: " + string.Join(", ", want));
        string json = Data().Folk;
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"archive\", \"clear\"", "\"id\": \"attic\", \"clear\"", "a landmark that is missing");
        Bad("\"duskMs\": 20000", "\"duskMs\": 20005", "time that is no whole tick");
        Bad("\"chaseSpeed\": 4.3", "\"chaseSpeed\": 6", "a watch nobody can outrun");
        Bad("\"trade\": \"fence\"", "\"trade\": \"scribe\"", "a trade nobody has");
    }

    static void TownSaved() => WithStore(store =>
    {
        // Written by the version before the town, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v16.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World;
        Check(w.AtCoast && w.TideMs == 90000 && w.ExploreCount == 258 && w.Heard.Contains("calf_saved") && w.Coins == 40 && w.LandMap.Ground.Solid.Count == 134 && Vec2.Distance(w.PlayerPos, new Vec2(8.54f, 25.22f)) < 0.01f, "the old save lost something");
        var gates = w.PlainLand.Ground.Gates; Check(w.PlainLand.Ground.Solid.Count == 176 && Vec2.Distance(gates[Place.Coast], new Vec2(59.81f, 1.03f)) < 0.01f && Vec2.Distance(gates[Place.Slope], new Vec2(95.2f, 32.21f)) < 0.01f && gates.ContainsKey(Place.Town), "the plain was drawn anew");
        Check(w.TownMs == 0 && w.Caught == 0 && w.Spots.Where(s => s.Def.Place == Place.Town).All(s => !s.Empty), "the town is not new"); foreach (VillagerDef v in w.Town.People) Check(f.Session.Names.Has(v.Id), v.Trade + " has no name");
        void Again(string where) { CloseBoard(f); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        StillSea(w); Go(f, Place.Plain); Calm(w); Go(f, Place.Town); At(f, TownHour.Day); Knock(f, "gap"); CloseBoard(f); w.Caught = 2; At(f, TownHour.Night); w.PlayerPos = w.LandMap.Ground.Points["cellar"]; Frames(f, 50);
        int ms = w.TownMs, known = w.ExploreCount; Again("in the town at night"); Check(w.InTown && w.TownMs == ms && w.Caught == 2 && w.ExploreCount == known && w.Heard.Contains("clue.gap"), "the town after loading"); Frames(f, 2); Equal(w.Town.Watchmen, w.Watch.Count, "nobody walks after loading");
        string json = File.ReadAllText(store.MainPath); void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"townMs\": " + ms, "\"townMs\": 9990000", "an hour that is not"); Bad("\"caught\": 2", "\"caught\": -2", "caught less than never");
    });
}
