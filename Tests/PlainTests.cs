using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static string Out(World w, string trade) => w.Plain.Who(trade);

    /// <summary>Outside the dike, with every lair empty so that nothing comes running into a test about something else.</summary>
    static GameFlow Field(string seed = "w1", string save = "no-such-folder/slot.json")
    {
        GameFlow f = Foot(seed, save);
        World w = f.World;
        Stand(f, w.Plain.LandingGate);
        Equal("gate.Plain", w.WildThing, "the way out of the landing");
        Whole(f.InteractPrompt);
        f.Press(GameAction.Interact);
        Equal(Place.Plain, w.Place, "outside the dike");
        Whole(f.Message);
        Calm(w);
        Frames(f, 2);
        return f;
    }

    static void Calm(World w) { for (int i = 0; i < w.PlainLand.Lairs.Count; i++) w.LairDays[i] = w.Day; }
    static string SeedOf(string stranger) => SeedWhere(w => w.Stranger == Out(w, stranger));
    /// <summary>Says something out in the field, where the only people are out in the field too.</summary>
    static string Ask(GameFlow f, string trade, string option) { Calm(f.World); Frames(f, 1); return Tell(f, Out(f.World, trade), option); }

    static void PlainMaps()
    {
        var shapes = new HashSet<string>();
        int worst = 0;
        float farthest = 0;
        for (int i = 0; i < 60; i++)
        {
            World w = Started(seed: "map" + i).World;
            PlainMap m = w.PlainLand;
            WildMap g = m.Ground;
            var floor = new Vec2(w.Plain.Width, w.Plain.Height);
            worst = Math.Max(worst, g.Attempts);
            shapes.Add(string.Join(";", g.Points.Values));
            Equal(9, g.Points.Count, "landmarks"); Equal(w.Plain.Nooks, g.Nooks.Count, "hollows"); Equal(4, m.Lairs.Count, "lairs"); Equal(m.Props.Count, g.Solid.Count, "pictures");
            Check(g.Solid.Count > 60, "a bare plain: " + g.Solid.Count);
            var all = g.Gates.Values.Concat(g.Points.Values).Concat(g.Nooks).ToList();
            Check(g.AllReached(all.Concat(m.Lairs.Select(l => l.at)).ToList(), floor, tuning.PlayerRadius), "cut off in map" + i);
            foreach (Vec2 a in all)
            {
                Check(a.X > 0.3f && a.X < floor.X - 0.3f && a.Y > 0.3f && a.Y < floor.Y - 0.3f, "outside");
                Check(g.Solid.All(c => Vec2.Distance(c.Position, a) > c.Radius + tuning.PlayerRadius), "inside something in map" + i);
                Check(all.Count(b => Vec2.Distance(a, b) < World.WildReach) == 1, "two things in one place");
                foreach (var l in m.Lairs) Check(Vec2.Distance(l.at, a) > 2 && (!g.Points.ContainsValue(a) || Vec2.Distance(l.at, a) > w.Wilds.Foe(l.foe).Sight), "a beast next door in map" + i);
            }
            foreach (Vec2[] road in m.Roads) Check(road.All(p => p.X > 0 && p.Y > 0 && p.X < floor.X && p.Y < floor.Y), "a road off the land");
            for (int s = 0; s < g.Solid.Count; s++) if (w.Plain.Wood.Exists(x => x.Prop == m.Props[s])) Check(m.FromRoad(g.Solid[s].Position) > g.Solid[s].Radius + tuning.PlayerRadius, "something grows on a road");
            // The people stand on open ground, wherever they are.
            w.Place = Place.Plain; w.PlayerPos = g.Points[PlainDef.Market]; w.Tick(new PlayerInput { AimPoint = w.PlayerPos });
            foreach (VillagerDef v in w.Plain.People)
            {
                Vec2 at = w.PersonOf(v.Id).Position;
                Check(g.Solid.All(c => Vec2.Distance(c.Position, at) > c.Radius + 0.35f), v.Trade + " stands inside something");
                Check(v.Trade == "carter" || g.Points.Values.All(p => Vec2.Distance(p, at) > tuning.TalkRange), v.Trade + " is in the way"); // the carter moves on by himself
            }
            foreach (Vec2 p in g.Points.Values) farthest = Math.Max(farthest, Vec2.Distance(p, w.Plain.Entry));
        }
        Equal(60, shapes.Count, "the same land again");
        Console.WriteLine("      (60 cánh đồng, phải vẽ lại nhiều nhất " + worst + " lần, mốc xa nhất " + (int)farthest + " bước)");
        World a1 = Started(seed: "map7").World, b1 = Started(seed: "map7").World;
        b1.Map(Place.Slope);
        Equal(string.Join(";", a1.PlainLand.Ground.Solid.Select(c => c.Position)), string.Join(";", b1.PlainLand.Ground.Solid.Select(c => c.Position)), "same seed");
    }

    static void PlainWalk()
    {
        GameFlow f = Foot();
        World w = f.World;
        f.Press(GameAction.Map);
        Equal(GameScreen.Map, f.Screen, "the map"); Whole(f.MapNote); Equal(0, f.Marks().Count(), "marks before going");
        f.Press(GameAction.Map); Equal(GameScreen.Play, f.Screen, "closing");
        f = Field(); w = f.World;
        Check(w.KnowsPlain && w.ExploreCount > 10 && w.ExploreCount < w.ExploreColumns * w.ExploreRows / 4, "known at once: " + w.ExploreCount);
        // On foot along the road, as a player would, all the way through every landmark and out on the far side.
        PlainMap m = w.PlainLand;
        double Walk(Vec2 to)
        {
            // Finds a way round what stands there on a coarse grid.
            long from = w.TimeMs;
            foreach (Vec2 p in Route(w, w.PlayerPos, to))
                for (int i = 0; i < 4000 && Vec2.Distance(w.PlayerPos, p) > 0.12f; i++) { Tame(w); f.Autopilot = x => new PlayerInput { Move = (p - x.PlayerPos).NormalizedOr(Vec2.Zero), AimPoint = p }; f.Update(0.01); }
            f.Autopilot = Idle; f.Update(0.01);
            Check(Vec2.Distance(w.PlayerPos, to) < 0.4f, "never arrived, " + Vec2.Distance(w.PlayerPos, to) + " away");
            return (w.TimeMs - from) / 1000.0;
        }
        double all = 0;
        foreach (var p in m.Ground.Points)
        {
            all += Walk(p.Value);
            Check(w.HasSeen(p.Key), "walked through " + p.Key + " without noticing");
            Equal(p.Key, w.WildThing, "what is here"); Whole(f.InteractPrompt);
            f.Press(GameAction.Interact); Equal(GameScreen.Talk, f.Screen, p.Key); Whole(f.TalkTitle); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
            CloseBoard(f);
        }
        all += Walk(m.Ground.Gates[Place.Slope]);
        Equal(9, f.Marks().Count(x => x.seen && w.Plain.Landmarks.Exists(l => l.Id == x.id)), "marks"); foreach (var x in f.Marks()) Whole(x.name);
        Whole(f.MapNote);
        Console.WriteLine("      (đi bộ qua cả chín mốc hết " + (int)all + " giây, thấy " + w.ExploreCount * 100 / (w.ExploreColumns * w.ExploreRows) + "% cánh đồng)");
        f.Press(GameAction.Interact);
        Equal(Place.Slope, w.Place, "out on the mountain"); Whole(f.Message);
        Equal("gate.Plain", w.WildThing, "standing where one came out");
        w.Slain[Place.Slope] = w.Day; w.Slain[Place.Forest] = w.Day;
        f.Press(GameAction.Interact);
        Equal(Place.Plain, w.Place, "and back");
        Check(Vec2.Distance(w.PlayerPos, m.Ground.Gates[Place.Slope]) < 1, "came out somewhere else");
        // Faster than anywhere else, but only there and only in peace.
        float Pace(GameFlow g) { World x = g.World; Vec2 a = x.PlayerPos; g.Autopilot = y => new PlayerInput { Move = new Vec2(0, a.Y > x.Floor.Y / 2 ? -1 : 1), AimPoint = a }; for (int i = 0; i < 20; i++) g.Update(0.01); g.Autopilot = Idle; return Vec2.Distance(a, x.PlayerPos); }
        Stand(f, m.Ground.Points["tower"]);
        float far = Pace(f);
        GameFlow h = Foot(); Stand(h, new Vec2(4, 4));
        { float times = far / Pace(h); Check(Math.Abs(times - w.Plain.Stride) < 0.03f, "stride " + times); }
        // The camera has edges to hold on to: nobody walks off the land.
        foreach (Vec2 at in new[] { new Vec2(-50, -50), new Vec2(500, 500) }) { w.RehearseStand(at); Check(w.PlayerPos.X >= 0 && w.PlayerPos.Y >= 0 && w.PlayerPos.X <= w.Floor.X && w.PlayerPos.Y <= w.Floor.Y, "off the land"); }
    }

    static List<Vec2> Route(World w, Vec2 from, Vec2 to)
    {
        const float Cell = 0.5f;
        var solid = new List<Column>(w.Map(w.Place).Solid); if (w.InLand) solid.AddRange(w.PoolShut(w.Place));
        int cols = (int)(w.Floor.X / Cell), rows = (int)(w.Floor.Y / Cell);
        (int, int) Of(Vec2 p) => (Math.Min(cols - 1, (int)(p.X / Cell)), Math.Min(rows - 1, (int)(p.Y / Cell)));
        Vec2 At((int x, int y) c) => new Vec2((c.x + 0.5f) * Cell, (c.y + 0.5f) * Cell);
        var came = new Dictionary<(int, int), (int, int)> { [Of(to)] = Of(to) };
        var next = new Queue<(int, int)>(); next.Enqueue(Of(to));
        while (next.Count > 0 && !came.ContainsKey(Of(from)))
        {
            var (x, y) = next.Dequeue();
            foreach (var n in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                if (n.Item1 >= 0 && n.Item2 >= 0 && n.Item1 < cols && n.Item2 < rows && !came.ContainsKey(n) && (n == Of(from) || solid.All(c => Vec2.Distance(c.Position, At(n)) > c.Radius + tuning.PlayerRadius + 0.05f))) { came[n] = (x, y); next.Enqueue(n); }
        }
        Check(came.ContainsKey(Of(from)), "no way there");
        var path = new List<Vec2>();
        for (var c = Of(from); came[c] != c; c = came[c]) path.Add(At(c));
        path.Add(to);
        return path;
    }

    static void PlainLairs()
    {
        GameFlow f = Field();
        World w = f.World;
        w.LairDays.Clear();
        for (int i = 0; i < w.PlainLand.Lairs.Count; i++)
        {
            var (at, foe) = w.PlainLand.Lairs[i];
            FoeDef def = w.Wilds.Foe(foe);
            f.Autopilot = Idle; w.PlayerHp = w.MaxHp;
            w.PlayerPos = at + new Vec2(def.Sight + 1.5f, 0); Frames(f, 2);
            Check(w.NearLair == i && w.Foe.Id == foe && w.Shade == ShadePhase.Idle && !w.Hunted, "nothing lives in " + i);
            Check(Vec2.Distance(w.ShadePos, at) < 0.01f, "not at home");
            // It wakes, it gives up when the player is far enough, and it is whole again after that.
            w.PlayerPos = at + new Vec2(0, -def.Sight * 0.6f);
            for (int k = 0; k < 600 && !w.Hunted; k++) { w.PlayerHp = w.MaxHp; Frames(f, 1); }
            Check(w.Hunted && !w.IsSafePoint, foe + " sleeps on"); Whole(f.Message); Whole(f.TrialLine);
            w.DamageShade(4);
            f.Autopilot = x => { x.PlayerHp = x.MaxHp; x.PlayerPos = at + (at.X > w.Plain.Width / 2 ? new Vec2(-18, 0) : new Vec2(18, 0)); return new PlayerInput { AimPoint = at }; };
            for (int k = 0; k < 2000 && w.Hunted; k++) Frames(f, 1);
            Check(!w.Hunted && w.PlayerAlive, foe + " never gives up");
            f.Autopilot = Idle; w.PlayerPos = at + new Vec2(def.Sight + 1.5f, 0); Frames(f, 2);
            Equal(def.Hp, w.ShadeHp, "it kept its wound");
            int coins = w.Coins, bag = w.Bag.Count;
            w.WakeBeast();
            for (int k = 0; k < 500 && w.NearLair == i; k++) w.DamageShade(20);
            Frames(f, 2);
            Check(w.IsLairEmpty(i) && w.NearLair != i && w.Heard.Contains("slew." + foe) && !w.Hunted, foe + " is still there");
            Check(foe == "wisp" || w.Coins > coins || w.Bag.Count > bag, foe + " left nothing");
            Whole(f.T("ui.foe." + foe + ".gone"));
        }
        Equal(ShadePhase.None, w.Shade, "somebody is left");
        w.PassDays(w.Plain.LairDays); Frames(f, 2);
        Equal(ShadePhase.Idle, w.Shade, "nobody moved in");
        // Losing costs days, not the life, and one wakes up among people.
        int day = w.Day; w.Coins = 10;
        w.PlayerPos = w.PlainLand.Lairs[0].at + new Vec2(1, 0); Frames(f, 2);
        f.Autopilot = x => { if (x.Hunted && x.PlayerHp > 1) x.PlayerHp = 1; return new PlayerInput { AimPoint = x.ShadePos }; };
        for (int k = 0; k < 6000 && w.Day == day; k++) Frames(f, 1);
        Equal(day + w.Plain.DownDays, w.Day, "days"); Equal(10 - w.Plain.DownCoins, w.Coins, "coins");
        Check(w.PlayerAlive && w.AtPlain && Vec2.Distance(w.PlayerPos, w.PlainLand.Ground.Points["market"]) < 1 && !w.Hunted, "left in the field"); Whole(f.Message);
    }

    static void PlainFinds()
    {
        var seen = new HashSet<string>();
        var worlds = new HashSet<string>();
        for (int i = 0; i < 80; i++)
        {
            World w = Started(seed: "f" + i).World;
            var here = w.Spots.Where(s => s.Def.Place == Place.Plain && s.Def.Nook >= 0).ToList();
            Equal(w.Plain.Nooks, here.Count, "hollows"); Check(here.All(s => !s.Empty), "an empty hollow");
            foreach (SpotState s in here) seen.UnionWith(s.Items);
            worlds.Add(string.Join(";", here.Select(s => string.Join(",", s.Items))));
            var unique = w.Spots.SelectMany(s => s.Items).Where(id => w.Goods.Find(id).Slot != null).ToList();
            Equal(unique.Count, unique.Distinct().Count(), "one thing in two places");
        }
        Check(worlds.Count > 75, "only " + worlds.Count + " kinds of world");
        foreach (Bundle b in Started().World.Goods.PlainBundles) foreach (string id in b.Items) Check(seen.Contains(id), id + " never turns up");
        GameFlow f = Field();
        World x = f.World;
        for (int i = 0; i < x.Plain.Nooks; i++)
        {
            Stand(f, x.PlainLand.Ground.Nooks[i]);
            SpotState s = x.SpotInReach;
            Check(s != null && s.Def.Nook == i, "nothing in hollow " + i); Whole(f.InteractPrompt);
            f.Press(GameAction.Interact); Whole(f.TalkLine);
            for (int k = 0; k < 6 && f.Screen == GameScreen.Talk && !s.Empty; k++) f.Press(GameAction.Choice1);
            CloseBoard(f);
            Check(s.Empty, "something stayed behind in " + s.Def.Id);
        }
    }

    static void PlainPeople()
    {
        GameFlow f = Field();
        World w = f.World;
        w.Coins = 200;
        foreach (string t in new[] { "dikekeeper", "noodle", "thatcher", "drummer", "peddler" }) { AskEverything(f, Out(w, t)); Calm(w); Whole(f.LabelOf(Out(w, t))); }
        // The peddler is always somewhere, not always at the same place, and never where others live.
        var stops = new HashSet<string>();
        for (int i = 0; i < 40; i++) { stops.Add(w.PeddlerAt); w.PassDays(w.Plain.PeddlerDays); }
        Check(stops.Count >= 4 && !stops.Contains("market") && !stops.Contains("sluice"), "stops: " + string.Join(", ", stops));
        // Buying from somebody who walks about, stealing from somebody who does not.
        f = Field(); w = f.World; w.Coins = 60;
        string pole = Out(w, "peddler"), cook = Out(w, "noodle");
        Check(w.WaresOf(pole).Count >= 3 && w.WaresOf(cook).Count == 2, "wares");
        Check(w.Buy(pole, w.Goods.Find("hands.net")) && w.Coins == 47, "buying");
        w.PlayerPos = w.PersonOf(cook).Position + new Vec2(1.1f, 0.5f); Frames(f, 1);
        SpotState stall = w.SpotInReach;
        Equal(cook, stall?.Def.OwnerId, "the stall");
        List<string> saw = w.Take(stall, "heal.meat");
        Check(saw.Contains(cook) && w.Shuns(cook) && w.WaresOf(cook).Count == 0, "she looked away");
        Whole(Ask(f, "noodle", null));
        w.PassDays(1); Frames(f, 1);
        Tell(f, cook, "talk.ask.give_back");
        Check(!w.Shuns(cook) && w.OwedTo(cook) == 0, "still owed");
        w.PassDays(w.Plain.StockDays); Equal(2, stall.Items.Count(x => x == "heal.rice"), "nothing baked");
        // A night under a roof, and what people there talk about.
        w.PlayerHp = 5; w.Coins = 100;
        int heard = f.Marks().Count(), day = w.Day;
        Touch(f, "market", "ui.plain.market.sleep");
        Check(w.PlayerHp == w.MaxHp && w.Day == day + 1 && w.Coins == 100 - w.Plain.InnCoins, "a bad night"); Whole(f.TalkLine);
        Equal(heard + 1, f.Marks().Count(), "nobody talked");
        for (int i = 0; i < 12; i++) { CloseBoard(f); Calm(w); Touch(f, "market", "ui.plain.market.sleep"); Whole(f.TalkLine); }
        Equal(9, f.Marks().Count(), "the gossip never ends");
        CloseBoard(f);
        GameFlow g = Field();
        int cells = g.World.ExploreCount;
        Touch(g, "tower", "ui.plain.tower.climb"); Whole(g.TalkLine); CloseBoard(g);
        Check(g.World.ExploreCount > cells + 100, "nothing to see up there");
        g.World.Coins = 10; Whole(Ask(g, "peddler", "talk.ask.news")); Check(g.World.KnowsLairs && g.World.Coins == 10 - g.World.Plain.NewsCoins, "news");
        int before = g.World.Progress; Touch(g, "lotus", "ui.plain.lotus.sit"); Check(g.World.Progress > before && g.World.Day == g.World.Plain.LotusDays, "sitting"); Whole(g.Message);
        Whole(Ask(g, "drummer", "talk.ask.drum")); Check(g.World.Heard.Contains("drum_done"), "the drum");
        Whole(Ask(g, "drummer", "talk.ask.gift")); Check(g.World.Bag.Exists(i => i.Def.Id == "belt.drum"), "the belt");
        g.World.Hear("slew.scarecrow"); Whole(Ask(g, "thatcher", "talk.ask.gift")); Check(g.World.Bag.Exists(i => i.Def.Id == "robe.raincoat"), "the cloak");
    }

    static void PlainSmall()
    {
        foreach (bool kept in new[] { true, false })
        {
            GameFlow f = Field(); World w = f.World; w.Coins = 20;
            Touch(f, "banyan", kept ? "ui.plain.banyan.do_yes" : "ui.plain.banyan.do_no"); CloseBoard(f);
            Equal(kept ? 20 : 23, w.Coins, "coins"); Equal(kept ? 0 : w.Plain.BadInnCoins, w.InnPrice, "what a bed costs");
            Whole(Ask(f, "noodle", "talk.ask.wish"));
            Touch(f, "banyan"); Equal(1, f.TalkOptions.Count, "twice"); CloseBoard(f);
            Touch(f, "market", kept ? "ui.plain.market.sleep_free" : "ui.plain.market.sleep"); CloseBoard(f);
        }
        // Three ways to meet the family in the kiln, and one where nobody does anything.
        foreach (string way in new[] { "food", "coins", "sold", "nothing" })
        {
            GameFlow f = Field(); World w = f.World; w.Coins = 20;
            Equal("hiding", w.KilnState, "before anybody came");
            if (way == "food") w.Gain("heal.rice", "found", null);
            Touch(f, "kiln", way == "food" ? "ui.plain.kiln.do_food" : way == "coins" ? "ui.plain.kiln.do_coins" : null); CloseBoard(f);
            if (way == "sold") Whole(Ask(f, "drummer", "talk.ask.report"));
            Equal(way == "coins" ? 20 - w.Plain.KilnCoins : way == "sold" ? 20 + w.Plain.ReportCoins : 20, w.Coins, way);
            Equal(way == "sold" ? "sold" : way == "nothing" ? "hiding" : "fed", w.KilnState, way);
            Touch(f, "kiln"); CloseBoard(f);
            w.PassDays(w.Plain.KilnDays); Calm(w);
            Equal(way == "sold" ? "sold" : way == "nothing" ? "empty" : "left", w.KilnState, way + ", later");
            bool gift = way == "food" || way == "coins";
            Touch(f, "kiln", gift ? "ui.plain.kiln.do_kite" : null); CloseBoard(f);
            Equal(gift, w.Bag.Exists(i => i.Def.Id == World.PaperKite), "the kite, " + way);
            if (gift) { Equal("empty", w.KilnState, "after"); Touch(f, "kiln"); CloseBoard(f); }
            Check(!w.CanReport, "nobody is there to report");
        }
    }

    static void PlainCount()
    {
        var habits = new Dictionary<string, string>(); // what the three places say, per world
        foreach (string who in World.Suspects)
        {
            string seed = SeedOf(who);
            GameFlow Start() { GameFlow f = Field(seed); f.World.Coins = 50; Whole(Ask(f, "dikekeeper", "talk.ask.count")); Check(f.World.CountOpen && f.ErrandLine == f.T("ui.plain.todo"), "nobody asked: " + f.ErrandLine); return f; }
            void Look(GameFlow f, int n = 3)
            {
                for (int i = 0; i < n; i++) { Calm(f.World); Touch(f, World.CluePlaces[i]); CloseBoard(f); }
                Equal(n, f.World.Clues3, "clues"); Whole(f.ErrandLine);
            }
            GameFlow a = Field(seed);
            Touch(a, "roof"); Equal(a.T("ui.plain.roof.text"), a.TalkLine, "told before anybody asked"); CloseBoard(a); Equal(0, a.World.Clues3, "a clue to nothing");
            a = Start();
            Check(!a.World.CanConfront(Out(a.World, who)), "without having seen anything");
            Look(a);
            habits[who] = string.Join(" ", World.CluePlaces.Select(p => a.World.ClueSpeaks(p)));
            Equal(2, World.CluePlaces.Count(a.World.ClueSpeaks), "habits");
            foreach (string t in World.Suspects) { Whole(Ask(a, t, "talk.ask.eye")); Whole(Ask(a, t, "talk.ask.flood_night")); }

            // Asked face to face, promised, and told to nobody.
            string line = Ask(a, who, "talk.ask.confront");
            Equal(a.T("talk." + who + ".owns"), line, "the confession"); Check(a.World.OwnedUp && !a.World.CanConfront(Out(a.World, who)), "owned up");
            Whole(Ask(a, who, "talk.ask.promise"));
            string save = SaveCodec.Write(a.Session);
            void Verdict(GameFlow f, string option, string id, string want)
            {
                Calm(f.World);
                World w = f.World;
                Stand(f, w.PersonOf(Out(w, "dikekeeper")).Position + new Vec2(-0.5f, -0.6f));
                f.Press(GameAction.Interact); Choose(f, "talk.ask.verdict");
                Equal(5, f.TalkOptions.Count, "answers");
                int n = id == null ? option == null ? 4 : 3 : Array.IndexOf(World.Suspects, id);
                foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
                f.Press(GameAction.Choice1 + n); Equal(f.T(want), f.TalkLine, "the answer"); CloseBoard(f);
                Whole(Ask(f, "dikekeeper", null));
            }
            Verdict(a, null, null, "talk.dikekeeper.wait"); Check(a.World.CountOpen, "waiting is not an answer");
            Verdict(a, "none", null, "talk.dikekeeper.end_none");
            Check(a.World.CountClosed && a.ErrandLine != a.T("ui.plain.todo_all"), "still open");
            Whole(Ask(a, who, "talk.ask.kept_quiet")); Check(a.World.Bag.Exists(i => i.Def.Id == World.BoatKnot && i.How == "given"), "no thanks");
            Go(a, Place.Landing); Whole(Tell(a, World.FerrymanId, "talk.ask.passenger"));

            // The same promise, broken.
            GameFlow b = Start(); Look(b, 2); Ask(b, who, "talk.ask.confront"); Ask(b, who, "talk.ask.promise");
            Verdict(b, null, who, "talk.dikekeeper.end_right_broken");
            Check(b.World.HasGone(Out(b.World, who)) && b.World.Bag.Exists(i => i.Def.Id == World.SluiceKey), "stayed after that");
            Frames(b, 2); Check(!b.World.IsHere(b.World.PersonOf(Out(b.World, who))), "still at the market");
            // Told without ever speaking to them.
            GameFlow c = Start(); Look(c, 1); Verdict(c, null, who, "talk.dikekeeper.end_right"); Whole(Ask(c, who, null));
            // The wrong one, to their face and then into the book.
            string other = World.Suspects.First(t => t != who);
            GameFlow d = Start(); Look(d, 2); Equal(d.T("talk." + other + ".hurt"), Ask(d, other, "talk.ask.confront"), "hurt"); Whole(Ask(d, other, null));
            Check(!d.World.OwnedUp && !World.Suspects.Any(t => d.World.CanConfront(Out(d.World, t))), "people still answer");
            Verdict(d, null, other, "talk.dikekeeper.end_wrong"); Whole(Ask(d, other, null)); Equal(d.World.Plain.BadInnCoins, d.World.InnPrice, "the price");
            // Nobody, without knowing who: somebody saw it anyway.
            GameFlow e = Start(); Look(e, 1); Verdict(e, "none", null, "talk.dikekeeper.end_none");
            Touch(e, "graves", "ui.plain.graves.do_knot"); CloseBoard(e); Check(e.World.Bag.Exists(i => i.Def.Id == World.BoatKnot && i.How == "found"), "the mound"); Touch(e, "graves"); Equal(1, e.TalkOptions.Count, "twice"); CloseBoard(e);
        }
        Equal(3, habits.Values.Distinct().Count(), "two of them would look the same");
    }

    static void PlainYears()
    {
        foreach (int years in new[] { 1, 10, 100 })
        {
            GameFlow f = Inside("t0", Kind);
            World w = f.World;
            w.Hear("count_asked");
            ShutDoor(f, years, false); CloseBoard(f);
            w.Slain[Place.Slope] = w.Day;
            Go(f, Place.Slope); Calm(w); Go(f, Place.Plain); Calm(w); Frames(f, 2);
            w.Coins = 200;
            foreach (VillagerDef v in w.Plain.People) { Check(w.IsHere(w.PersonOf(v.Id)), v.Trade); AskEverything(f, v.Id); Calm(w); }
            if (years == 100) { Check(w.CountLost && !w.CountOpen && w.Plain.People.All(v => w.IsHeir(v.Id)), "nobody died in a hundred years"); }
            foreach (string p in w.PlainLand.Ground.Points.Keys) { Calm(w); Touch(f, p); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); }
        }
    }

    static void PlainWords()
    {
        GameFlow f = Foot();
        World w = f.World;
        foreach (LandmarkDef l in w.Plain.Landmarks)
        {
            Whole(f.T("ui.mark." + l.Id)); Whole(f.T("ui.mark." + l.Id + ".first"));
            if (l.Id != PlainDef.Market) Whole(f.T("ui.plain.rumour." + l.Id).Replace("{0}", ""));
        }
        foreach (FoeDef d in w.Wilds.Foes) { Whole(f.T("ui.foe." + d.Id)); Whole(f.T("ui.foe." + d.Id + ".hint")); Whole(f.T("ui.foe." + d.Id + ".gone")); }
        foreach (string id in w.Plain.Lairs) Whole(f.T("ui.shade.beast." + id));
        foreach (string t in World.Suspects) foreach (string k in new[] { "eye", "night", "owns", "hurt", "promise", "knot", "known", "wronged", "written_true", "written_false" }) Whole(f.T("talk." + t + "." + k));
        foreach (string k in new[] { "legend", "close", "gate.landing", "gate.slope" }) Whole(f.T("ui.map." + k));
        string art = Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json");
        var drawn = new HashSet<string>(File.ReadAllLines(art).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        var want = w.Plain.Landmarks.SelectMany(l => l.Bodies).Concat(w.Plain.Wood).Select(b => b.Prop).Concat(new[] { "foe_buffalo", "foe_scarecrow" }).Distinct().Where(n => !drawn.Contains(n)).ToList();
        Check(want.Count == 0, "not drawn: " + string.Join(", ", want));
        string json = Data().Folk;
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"lotus\", \"clear\"", "\"id\": \"moon\", \"clear\"", "a landmark that is missing");
        Bad("\"lairs\": [\"buffalo\"", "\"lairs\": [\"dragon\"", "a beast nobody knows");
        Bad("\"home\": \"sluice\"", "\"home\": \"moon\"", "a home that is nowhere");
        Bad("{\"x\": 0, \"y\": 2.5, \"radius\": 1.3", "{\"x\": 0, \"y\": 1.0, \"radius\": 1.3", "a house on top of the door");
        json = Data().Items;
        void BadItems(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => ItemCatalog.Parse(json.Replace(from, to), tuning, Folk()), what); }
        BadItems("{\"id\": \"plain.trap\", \"prop\": \"loot_jar\"}", "{\"id\": \"plain.jar\", \"prop\": \"loot_jar\"}", "two hollows of one name");
        BadItems("\"ownerId\": \"npc.ngoai_de.noodle\", \"prop\"", "\"ownerId\": \"npc.van_tan.collier\", \"prop\"", "a stall of somebody from elsewhere");
    }

    static void PlainSaved() => WithStore(store =>
    {
        // Written by the version before the plain, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v14.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another");
        f.Press(GameAction.Load);
        Equal(f.T("ui.load.done"), f.Message, "the old save");
        World w = f.World;
        Check(w.Place == Place.Forest && w.Day == 371 && w.Coins == 170 && w.Years == 229 && w.Retreats == 1 && w.Sect?.Name == "Gió Bến" && w.Realm == Realm.Core, "the old save lost something");
        Check(!w.KnowsPlain && w.LairDays.Count == 0 && w.KilnDay < 0 && w.Spots.Where(s => s.Def.Place == Place.Plain).All(s => !s.Empty), "the plain is not new");
        foreach (VillagerDef v in w.Plain.People) Check(f.Session.Names.Has(v.Id), v.Trade + " has no name");
        void Again(string where)
        {
            CloseBoard(f);
            f.Press(GameAction.Save);
            Equal(f.T("ui.save.done"), f.Message, "saving " + where);
            string text = File.ReadAllText(store.MainPath);
            f = Started(store.MainPath, "another");
            f.Press(GameAction.Load);
            Equal(f.T("ui.load.done"), f.Message, "loading " + where);
            Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where);
            w = f.World;
        }
        w.Slain[Place.Slope] = w.Day;
        Go(f, Place.Slope); Again("at a mountain with one more gate");
        Go(f, Place.Plain); Calm(w); Frames(f, 2);
        Ask(f, "dikekeeper", "talk.ask.count");
        Touch(f, "kiln"); CloseBoard(f);
        Stand(f, w.PlainLand.Ground.Points["lotus"]);
        w.LairDays.Remove(2); Frames(f, 2);
        int known = w.ExploreCount, day = w.KilnDay; Vec2 here = w.PlayerPos; string marks = string.Join(",", f.Marks());
        Again("in the field");
        Check(w.AtPlain && w.ExploreCount == known && w.KilnDay == day && day >= 0 && w.CountOpen && Vec2.Distance(here, w.PlayerPos) < 0.01f, "the field after loading");
        Equal(marks, string.Join(",", f.Marks()), "the map");
        Frames(f, 2);
        Check(w.NearLair == 2 && w.Shade == ShadePhase.Idle && w.IsLairEmpty(0), "the lairs after loading");
        string json = File.ReadAllText(store.MainPath);
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"explored\": \"", "\"explored\": \"0", "the map of another land");
        Bad("\"kilnDay\": ", "\"kilnDay\": 9", "a day that has not come");
        Bad("\"lairs\": {", "\"lairs\": {\"9\": 1,", "a lair there is none of");
    });
}
