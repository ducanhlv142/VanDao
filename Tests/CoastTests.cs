using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static string Sea(World w, string trade) => w.Coast.Who(trade);

    /// <summary>Down on the flats at low water, with every lair empty.</summary>
    static GameFlow Shore(string seed = "w1", string save = "no-such-folder/slot.json")
    {
        GameFlow f = Field(seed, save);
        Go(f, Place.Coast);
        Whole(f.Message);
        StillSea(f.World); Frames(f, 2);
        return f;
    }

    /// <summary>Low water, and nothing that bites.</summary>
    static void StillSea(World w) { w.TideMs = 0; for (int i = 0; i < w.LandMap.Lairs.Count; i++) w.LairDays[i] = w.Day; }
    static string AskSea(GameFlow f, string trade, string option) { StillSea(f.World); Frames(f, 1); return Tell(f, Sea(f.World, trade), option); }
    static void TouchSea(GameFlow f, string thing, string option = null) { StillSea(f.World); Touch(f, thing, option); }
    static void Spring(GameFlow f) { while (f.World.SpringIn > 0) f.World.PassDays(1); StillSea(f.World); }

    static void CoastMaps()
    {
        var shapes = new HashSet<string>();
        int worst = 0;
        float wet = 0, sea = 0, cells = 0;
        for (int i = 0; i < 60; i++)
        {
            World w = Started(seed: "map" + i).World;
            w.Place = Place.Coast;
            PlainMap m = w.LandMap;
            WildMap g = m.Ground;
            CoastDef d = w.Coast;
            var floor = new Vec2(d.Width, d.Height);
            worst = Math.Max(worst, g.Attempts);
            shapes.Add(string.Join(";", g.Points.Values));
            Equal(7, g.Points.Count, "landmarks"); Equal(d.Nooks, g.Nooks.Count, "hollows"); Equal(3, m.Lairs.Count, "lairs"); Equal(m.Props.Count, g.Solid.Count, "pictures"); Equal(1, g.Gates.Count, "gates");
            Check(g.Solid.Count > 60, "a bare shore: " + g.Solid.Count);
            var all = g.Gates.Values.Concat(g.Points.Values).Concat(g.Nooks).ToList();
            Check(g.AllReached(all.Concat(m.Lairs.Select(l => l.at)).ToList(), floor, tuning.PlayerRadius), "cut off in map" + i);
            foreach (Vec2 a in all) Check(all.Count(b => Vec2.Distance(a, b) < World.WildReach) == 1, "two things in one place");
            // High ground is high, low ground low, and only the steps need the lowest water of all.
            float High(Vec2 p) => m.Tide.HeightAt(p);
            foreach (string dry in new[] { "saltworks", "beacon", "shrine" }) for (int k = 0; k < 8; k++) Check(High(g.Points[dry] + new Vec2((float)Math.Cos(k * 0.785) * 1.2f, (float)Math.Sin(k * 0.785) * 1.2f)) > d.HighWater, dry + " drowns in map" + i);
            Check(High(d.Entry) > d.LooseHigh, "the way in drowns in map" + i);
            Check(m.Tide.Hummocks.Count >= 3, "nowhere to stand in map" + i);
            foreach (Vec2 h in m.Tide.Hummocks) Check(High(h) > d.HighWater, "a hummock that drowns");
            foreach (var p in g.Points) if (p.Key != "steps") Check(High(p.Value) > d.LowWater - d.Deep, p.Key + " is always under water");
            Check(d.LowWater - High(g.Points["steps"]) > d.Deep && d.SpringLow <= High(g.Points["steps"]), "the steps in map" + i);
            foreach (string low in new[] { "wreck", "stakes", "mangrove" }) Check(High(g.Points[low]) < d.HighWater - d.Deep, low + " stays dry in map" + i);
            foreach (Vec2 n in g.Nooks) Check(High(n) > d.LowWater - d.Deep || Vec2.Distance(n, g.Points["steps"]) < 8, "a hollow nobody reaches in map" + i);
            foreach (var l in m.Lairs) Check(d.Wet.Contains(l.foe) ? High(l.at) <= d.LowWater : High(l.at) < 1.2f, l.foe + " lies wrong in map" + i);
            for (int s = 0; s < g.Solid.Count; s++) { PlainBody b = d.Wood.Find(x => x.Prop == m.Props[s]); if (b?.Dry is bool want) Check(High(g.Solid[s].Position) >= 1 == want, b.Prop + " grows in the wrong place"); }
            for (float x = 1; x < floor.X; x += 2) for (float y = 1; y < floor.Y; y += 2) { cells++; float h = High(new Vec2(x, y)); if (h < d.HighWater) sea++; if (h < d.LowWater) wet++; }
            // The people stand on open, dry ground at high water.
            w.TideMs = d.PhaseMs[0] + d.PhaseMs[1]; w.PlayerPos = g.Points["saltworks"]; w.Tick(new PlayerInput { AimPoint = w.PlayerPos });
            foreach (VillagerDef v in d.People)
            {
                Vec2 at = w.PersonOf(v.Id).Position;
                Check(g.Solid.All(c => Vec2.Distance(c.Position, at) > c.Radius + 0.35f), v.Trade + " stands inside something");
                Check(g.Points.Values.All(p => Vec2.Distance(p, at) > tuning.TalkRange), v.Trade + " is in the way");
                Check(w.DepthAt(at) <= 0, v.Trade + " stands in the water in map" + i);
            }
        }
        Equal(60, shapes.Count, "the same shore again");
        Check(sea / cells > 0.45f && sea / cells < 0.75f && wet / cells < 0.2f, "tide covers " + sea / cells + ", low water " + wet / cells);
        Console.WriteLine("      (60 bãi, phải vẽ lại nhiều nhất " + worst + " lần, nước lớn ngập " + (int)(sea / cells * 100) + "%, nước ròng còn ngập " + (int)(wet / cells * 100) + "%)");
    }

    static void CoastWalk()
    {
        double worst = 0, sum = 0;
        for (int i = 0; i < 4; i++)
        {
            GameFlow f = Shore("w" + i);
            World w = f.World;
            Spring(f);
            WildMap g = w.LandMap.Ground;
            void Walk(Vec2 to)
            {
                StillSea(w); Tame(w);
                int day = w.Day; long from = w.TimeMs;
                foreach (Vec2 p in Route(w, w.PlayerPos, to))
                    for (int k = 0; k < 4000 && Vec2.Distance(w.PlayerPos, p) > 0.12f; k++) { f.Autopilot = x => new PlayerInput { Move = (p - x.PlayerPos).NormalizedOr(Vec2.Zero), AimPoint = p }; f.Update(0.01); }
                f.Autopilot = Idle; f.Update(0.01);
                Check(Vec2.Distance(w.PlayerPos, to) < 0.4f && w.Day == day, "never arrived");
                double s = (w.TimeMs - from) / 1000.0; worst = Math.Max(worst, s); sum += s;
                Check(w.Tide == TidePhase.Low, "the water came back on the way: " + s);
            }
            var left = new List<string>(g.Points.Keys);
            while (left.Count > 0)
            {
                string next = left.OrderBy(p => Vec2.Distance(g.Points[p], w.PlayerPos)).First(); left.Remove(next);
                Walk(g.Points[next]);
                Check(w.HasSeen(next), "walked through " + next); Equal(next, w.WildThing, "what is here"); Whole(f.InteractPrompt); Whole(f.TideLine);
                f.Press(GameAction.Interact); Whole(f.TalkTitle); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
                CloseBoard(f);
            }
            Equal(7, f.Marks().Count(m => m.seen && m.id != "pool" && m.id != "poster"), "marks"); foreach (var m in f.Marks()) Whole(m.name);
            Whole(f.MapNote); Check(f.MapNote.StartsWith(f.T("ui.map.land.coast")), "the wrong map: " + f.MapNote);
            Walk(g.Gates[Place.Plain]);
            f.Press(GameAction.Interact); Equal(Place.Plain, w.Place, "back up"); Whole(f.Message);
            Check(f.MapNote.StartsWith(f.T("ui.map.land.plain")), "the map did not change");
            Equal("gate.Coast", w.WildThing, "standing where one came out");
        }
        Console.WriteLine("      (đi hết bảy mốc rồi về mất trung bình " + (int)(sum / 4) + " giây, chặng dài nhất " + (int)worst + " giây)");
    }

    static void CoastTide()
    {
        GameFlow f = Shore(); World w = f.World; CoastDef d = w.Coast;
        while (w.SpringIn != 3) w.PassDays(1);
        // One whole tide, in order, never jumping.
        float before = w.WaterLevel; var log = new List<string>();
        for (int t = 0; t < d.CycleMs; t += World.TickMs)
        {
            w.PlayerPos = d.Entry; w.Tick(new PlayerInput { AimPoint = w.PlayerPos });
            foreach (GameEvent e in w.Events) if (e.Kind == EventKind.TideTurned) log.Add(e.Tag);
            Check(Math.Abs(w.WaterLevel - before) < 0.005f, "the water jumped"); before = w.WaterLevel;
            Check(w.WaterLevel >= d.LowWater - 0.001f && w.WaterLevel <= d.HighWater + 0.001f, "level " + w.WaterLevel);
        }
        Equal("rising,high,falling,low", string.Join(",", log), "the order"); Equal(0, w.TideMs, "a round");
        Check(w.Going == 0, "taken on dry land");

        // Out on the flats when it comes: slower, then swept, and it costs what it says.
        Vec2 deep = w.LandMap.Ground.Points["wreck"];
        int High() => d.PhaseMs[0] + d.PhaseMs[1];
        void Out(GameFlow g) { StillSea(g.World); Stand(g, deep); g.World.TideMs = High(); }
        w.Coins = 10; w.PlayerHp = w.MaxHp; int day = w.Day;
        Out(f); int ms = 0;
        for (; ms < 20000 && w.Day == day; ms += World.TickMs) { w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); if (ms == 1000) Check(w.Going > 0.2f && w.IsSunk(w.PlayerPos), "no warning"); }
        Check(Math.Abs(ms - d.SweptMs) <= 20, "taken after " + ms);
        Check(w.Day == day + 1 && w.Coins == 10 - d.DownCoins && w.PlayerHp == w.MaxHp / 2 && w.PlayerAlive, "what it took");
        Check(Vec2.Distance(w.PlayerPos, w.LandMap.Ground.Points["saltworks"]) < 1 && w.TideMs < 100, "washed up elsewhere");
        Out(f); Frames(f, 1); Whole(f.Message); Whole(f.TideLine); Check(f.TideLine.Contains(f.T("ui.tide.deep")), "nothing said");
        for (int k = 0; k < 600 && w.Going > 0; k++) Frames(f, 1);
        Whole(f.Message);
        // Climbing out in time gives the breath back.
        Out(f); for (int k = 0; k < 200; k++) w.Tick(new PlayerInput { AimPoint = w.PlayerPos });
        Check(w.Going > 0.4f, "no hurry"); w.PlayerPos = d.Entry; for (int k = 0; k < 200; k++) w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); Check(w.Going == 0, "never breathes");
        // Something that floats buys time and keeps the pace.
        float Pace() { Vec2 a = w.PlayerPos; w.Tick(new PlayerInput { Move = new Vec2(1, 0), AimPoint = a }); w.Tick(new PlayerInput { Move = new Vec2(1, 0), AimPoint = a }); return Vec2.Distance(a, w.PlayerPos); }
        Vec2 shallow = default; for (float x = 5; x < d.Width - 5 && shallow.X == 0; x += 0.5f) for (float y = 5; y < d.Height; y += 0.5f) { var p = new Vec2(x, y); float h = d.LowWater - w.LandMap.Tide.HeightAt(p); if (h > 0.05f && h < 0.1f && w.LandMap.Ground.Solid.All(c => Vec2.Distance(c.Position, p) > c.Radius + 1)) { shallow = p; break; } }
        Check(shallow.X > 0, "no puddle anywhere");
        StillSea(w); w.PlayerPos = shallow; float slow = Pace();
        w.Gain("belt.floats", "found", null); Item belt = w.Bag.Find(i => i.Def.Id == "belt.floats"); w.Wear(belt); Check(w.IsWorn(belt), "not worn");
        w.PlayerPos = shallow; float quick = Pace(); Check(Math.Abs(slow / quick - d.WadeFactor) < 0.05f, "wading " + slow / quick);
        day = w.Day; Out(f); for (ms = 0; ms < 20000 && w.Day == day; ms += World.TickMs) w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); Check(Math.Abs(ms - d.SweptMs - d.FloatMs) <= 20, "floated for " + ms);
        // Whoever has a foundation stands on it as long as there is qi.
        w.Realm = Realm.Foundation; w.QiMilli = w.MaxQi * 1000; day = w.Day; Out(f); w.QiMilli = 20000; int left = w.QiMilli;
        for (int k = 0; k < 200; k++) w.Tick(new PlayerInput { AimPoint = w.PlayerPos });
        Check(w.QiMilli < left && w.StandsOnWater && w.Going == 0, "sank at once "); Check(f.TideLine.Contains(f.T("ui.tide.stand")), "not told");
        for (int k = 0; k < 4000 && w.Day == day; k++) { w.TideMs = High(); w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); } Equal(day + 1, w.Day, "stands there for ever");
        // Twice every ten days it goes out farther, and the board at the salt works says when.
        int springs = 0; for (int k = 0; k < 40; k++) { if (w.SpringIn == 0) { springs++; Check(w.WaterLevel == d.SpringLow, "spring"); } w.PassDays(1); } Equal(8, springs, "springs in forty days");
        // Waiting costs no day.
        day = w.Day; Out(f); Stand(f, w.LandMap.Ground.Points["shrine"]); w.TideMs = High(); f.Press(GameAction.Interact); Choose(f, "ui.coast.wait"); Check(w.Tide == TidePhase.Low && w.Day == day, "waited too long"); Whole(f.Message);
    }

    static void CoastLairs()
    {
        // Seen from the hub: which of them is awake depends on the water.
        string seed = "w1";
        GameFlow f = Shore(seed); World w = f.World; CoastDef d = w.Coast; w.LairDays.Clear();
        while (w.SpringIn != 3) w.PassDays(1);
        for (int i = 0; i < w.LandMap.Lairs.Count; i++)
        {
            var (at, foe) = w.LandMap.Lairs[i];
            FoeDef def = w.Wilds.Foe(foe); bool wet = d.Wet.Contains(foe);
            // Awake: in the pool while the pool holds water, on the flats while they are dry.
            void Come(float away) { Tame(w); f.Autopilot = Idle; w.PlayerHp = w.MaxHp; w.TideMs = 0; w.PlayerPos = at + new Vec2(at.X > d.Width / 2 ? -away : away, 0); Frames(f, 2); }
            Come(def.Sight + 1.2f);
            Check(w.NearLair == i && w.Foe.Id == foe && w.Shade == ShadePhase.Idle, "nothing lives in " + i + ", " + foe);
            Come(def.Sight * 0.6f);
            for (int k = 0; k < 600 && !w.Hunted; k++) { w.PlayerHp = w.MaxHp; Frames(f, 1); }
            Check(w.Hunted, foe + " sleeps on"); Whole(f.Message); Whole(f.TrialLine);
            int coins = w.Coins, bag = w.Bag.Count;
            for (int k = 0; k < 500 && w.NearLair == i; k++) w.DamageShade(20);
            Frames(f, 2);
            Check(w.IsLairEmpty(i) && !w.Hunted && w.Heard.Contains("slew." + foe) && (w.Coins > coins || w.Bag.Count > bag), foe + " left nothing");
        }
        Check(w.LandMap.Lairs.Select(l => l.foe).Distinct().Count() == 2, "only one kind");
        // At high water the crabs are gone; at the lowest water the pools are dry.
        w.PassDays(d.LairDays);
        int crab = w.LandMap.Lairs.FindIndex(l => l.foe == "crab"), man = w.LandMap.Lairs.FindIndex(l => l.foe == "drowned");
        if (w.LandMap.Tide.HeightAt(w.LandMap.Lairs[crab].at) < d.HighWater - d.Deep) { w.TideMs = d.PhaseMs[0] + d.PhaseMs[1]; w.PlayerPos = w.LandMap.Lairs[crab].at; w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); Check(w.NearLair != crab, "a crab under water"); }
        Spring(f); w.LairDays.Clear(); w.PlayerPos = w.LandMap.Lairs[man].at; w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); Check(w.NearLair != man, "stands up out of dry mud");
        // Losing: found, carried in, some days gone.
        while (w.SpringIn != 3) w.PassDays(1);
        w.LairDays.Clear(); w.Coins = 10; int day = w.Day; w.PlayerPos = w.LandMap.Lairs[man].at + new Vec2(1, 0); Frames(f, 2);
        f.Autopilot = x => { x.TideMs = 0; if (x.Hunted && x.PlayerHp > 1) x.PlayerHp = 1; return new PlayerInput { AimPoint = x.ShadePos }; };
        for (int k = 0; k < 6000 && w.Day == day; k++) Frames(f, 1);
        Equal(day + d.DownDays, w.Day, "days"); Equal(10 - d.DownCoins, w.Coins, "coins"); Check(w.PlayerAlive && w.AtCoast && Vec2.Distance(w.PlayerPos, w.LandMap.Ground.Points["saltworks"]) < 1 && !w.Hunted, "left outside"); Whole(f.Message);
        // A careful player beats both. The same hand as in the forest.
        string told = "";
        foreach (string foe in new[] { "crab", "drowned" })
        {
            GameFlow g = Shore(seed); World x = g.World; while (x.SpringIn != 3) x.PassDays(1); Tame(x);
            int n = x.LandMap.Lairs.FindIndex(l => l.foe == foe); StillSea(x); x.LairDays.Remove(n); x.PlayerHp = x.MaxHp;
            Vec2 at = x.LandMap.Lairs[n].at; x.PlayerPos = at + new Vec2(at.X > d.Width / 2 ? -3.2f : 3.2f, 0); Frames(g, 2); if (!x.Hunted) x.DamageShade(1);
            List<GameEvent> log = RunUntil(x, y => !y.InTrial, Hunter, 75000);
            Check(x.IsLairEmpty(n), "a careful player lost to " + foe); told += foe + " " + log.Count(e => e.Kind == EventKind.PlayerHit) + " đòn, " + x.TideMs / 1000 + " giây  ";
        }
        Console.WriteLine("      (người biết né: " + told + ")");
        // Fighting out there too long: the water ends it.
        { GameFlow g = Shore(seed); World x = g.World; Tame(x); int n = x.LandMap.Lairs.FindIndex(l => l.foe == "drowned"); x.LairDays.Remove(n); x.PlayerPos = x.LandMap.Lairs[n].at + new Vec2(2, 0); Frames(g, 2); x.DamageShade(1); day = x.Day;
          for (int k = 0; k < 2000 && x.Day == day; k++) { x.TideMs = d.PhaseMs[0] + d.PhaseMs[1]; x.PlayerHp = x.MaxHp; x.Tick(new PlayerInput { AimPoint = x.PlayerPos }); }
          Check(x.Day == day + 1 && !x.Hunted && !x.InTrial && x.PlayerAlive, "swept off and still in the fight"); }
    }

    static void CoastFinds()
    {
        var seen = new HashSet<string>(); var worlds = new HashSet<string>();
        for (int i = 0; i < 80; i++)
        {
            World w = Started(seed: "f" + i).World;
            var here = w.Spots.Where(s => s.Def.Place == Place.Coast && s.Def.Nook >= 0).ToList();
            Equal(w.Coast.Nooks, here.Count, "hollows"); Check(here.All(s => !s.Empty), "an empty hollow");
            foreach (SpotState s in here) seen.UnionWith(s.Items);
            worlds.Add(string.Join(";", here.Select(s => string.Join(",", s.Items))));
            var unique = w.Spots.SelectMany(s => s.Items).Where(id => w.Goods.Find(id).Slot != null).ToList(); Equal(unique.Count, unique.Distinct().Count(), "one thing in two places");
        }
        Check(worlds.Count > 75, "only " + worlds.Count + " kinds of world");
        foreach (Bundle b in Started().World.Goods.CoastBundles) foreach (string id in b.Items) Check(seen.Contains(id), id + " never turns up");
        GameFlow f = Shore(); World x = f.World; int under = 0;
        for (int i = 0; i < x.Coast.Nooks; i++)
        {
            Vec2 at = x.LandMap.Ground.Nooks[i];
            Spring(f); Stand(f, at);
            SpotState s = x.SpotInReach; Check(s != null && s.Def.Nook == i, "nothing in hollow " + i); Whole(f.InteractPrompt);
            x.TideMs = x.Coast.PhaseMs[0] + x.Coast.PhaseMs[1]; if (x.IsSunk(at)) { under++; Check(x.SpotInReach == null, "reached through the water"); }
            StillSea(x); f.Press(GameAction.Interact); Whole(f.TalkLine);
            for (int k = 0; k < 6 && f.Screen == GameScreen.Talk && !s.Empty; k++) f.Press(GameAction.Choice1);
            CloseBoard(f); Check(s.Empty, "something stayed behind in " + s.Def.Id);
        }
        Check(under > 0, "the tide hides nothing");
        int hidden = 0, all = 0;
        for (int i = 0; i < 40; i++) { World w = Started(seed: "f" + i).World; w.Place = Place.Coast; w.TideMs = w.Coast.PhaseMs[0] + w.Coast.PhaseMs[1]; foreach (Vec2 at in w.LandMap.Ground.Nooks) { all++; if (w.IsSunk(at)) hidden++; } }
        Check(hidden * 3 > all, "high water hides only " + hidden + " of " + all + " hollows");
    }

    static void CoastPeople()
    {
        GameFlow f = Shore(); World w = f.World; CoastDef d = w.Coast; w.Coins = 200;
        foreach (VillagerDef v in d.People) { StillSea(w); Frames(f, 1); AskEverything(f, v.Id); StillSea(w); Whole(f.LabelOf(v.Id)); }
        // The diver goes in with the water.
        Vec2 low = w.PersonOf(Sea(w, "diver")).Position; w.PlayerPos = d.Entry; w.TideMs = d.PhaseMs[0] + d.PhaseMs[1]; w.Tick(new PlayerInput { AimPoint = d.Entry });
        w.Tick(new PlayerInput { AimPoint = d.Entry });
        Vec2 high = w.PersonOf(Sea(w, "diver")).Position; Check(Vec2.Distance(low, high) > 5 && w.DepthAt(high) <= 0, "she drowned");
        // Work, a bed, wares, theft.
        f = Shore(); w = f.World; w.Coins = 40; string salt = Sea(w, "saltmaker"); int day = w.Day;
        TouchSea(f, "saltworks", "ui.coast.saltworks.rake"); Check(w.Coins == 40 + d.RakeCoins && w.Day == day + 1, "a day's work"); Whole(f.Message);
        w.PlayerHp = 5; TouchSea(f, "saltworks", "ui.coast.saltworks.sleep"); Check(w.PlayerHp == w.MaxHp && w.Coins == 40 + d.RakeCoins - d.BedCoins, "a bed");
        w.Coins = 40; Check(w.WaresOf(salt).Count == 4 && w.Buy(salt, w.Goods.Find("feet.stilts")) && w.Coins == 30, "stilts");
        StillSea(w); w.PlayerPos = w.PersonOf(salt).Position + new Vec2(1.1f, 0.5f); Frames(f, 1);
        SpotState shed = w.SpotInReach; Equal(salt, shed?.Def.OwnerId, "the shed");
        Check(w.Take(shed, "heal.rice").Contains(salt) && w.Shuns(salt) && w.WaresOf(salt).Count == 0, "she looked away"); Whole(AskSea(f, "saltmaker", null));
        w.PassDays(1); StillSea(w); Frames(f, 1); AskSea(f, "saltmaker", "talk.ask.give_back"); Check(!w.Shuns(salt), "still owed");
        w.PassDays(d.StockDays); Check(shed.Items.Contains("heal.rice"), "nothing new in the shed");
        // The net: once a day, not always the same.
        var hauls = new HashSet<int>();
        for (int k = 0; k < 30; k++) { StillSea(w); Stand(f, w.LandMap.Ground.Points["stakes"]); int what = w.EmptyNet(); Check(what >= 0 && w.EmptyNet() == -1, "twice in a day"); Whole(f.T("ui.coast.stakes.net_" + what)); hauls.Add(what); w.PassDays(1); }
        Equal(4, hauls.Count, "always the same fish");
        TouchSea(f, "stakes", "ui.coast.stakes.net"); CloseBoard(f); TouchSea(f, "stakes"); Equal(1, f.TalkOptions.Count, "twice"); CloseBoard(f);
        // The hold, once, for one whole tide and no day.
        day = w.Day; TouchSea(f, "wreck", "ui.coast.wreck.climb"); CloseBoard(f);
        Check(w.Day == day && w.Bag.Exists(i => i.Def.Id == World.Compass) && w.HasHeardOf("steps"), "the hold"); TouchSea(f, "wreck"); Equal(1, f.TalkOptions.Count, "twice"); CloseBoard(f);
        int cells = w.ExploreCount; TouchSea(f, "beacon", "ui.coast.beacon.climb"); CloseBoard(f); Check(w.ExploreCount > cells + 60, "nothing to see up there");
        // Why there is no light, and what it takes.
        f = Shore(); w = f.World; w.Coins = 30;
        Whole(AskSea(f, "lampman", "talk.ask.dark_lamp")); TouchSea(f, "beacon", "ui.coast.beacon.book"); CloseBoard(f);
        Whole(AskSea(f, "lampman", "talk.ask.torn_page")); Whole(AskSea(f, "saltmaker", "talk.ask.oil")); Equal(30 - d.OilCoins, w.Coins, "oil");
        Whole(AskSea(f, "lampman", "talk.ask.light")); Check(w.BeaconLit && !w.HasOil, "still dark"); TouchSea(f, "beacon"); Equal(f.T("ui.coast.beacon.lit"), f.TalkLine, "the tower"); CloseBoard(f); Whole(AskSea(f, "lampman", null));
        Whole(AskSea(f, "diver", "talk.ask.coast_lairs")); Check(w.KnowsLairs, "marks"); Go(f, Place.Plain); Check(!w.KnowsLairs, "she knows the plain as well");
    }

    static void CoastCalf()
    {
        foreach (string way in new[] { "kept", "cut", "nothing" })
        {
            GameFlow f = Shore(); World w = f.World; CoastDef d = w.Coast; w.Coins = 10; w.PlayerHp = w.MaxHp; int day = w.Day;
            TouchSea(f, "mangrove", way == "kept" ? "ui.coast.mangrove.do_keep" : way == "cut" ? "ui.coast.mangrove.do_cut" : null); CloseBoard(f);
            Equal(way == "cut" ? 10 + d.CalfCoins : 10, w.Coins, way); Equal(way == "cut", w.HasOil, "oil, " + way); Equal(way == "kept" ? w.MaxHp - d.CalfHp : w.MaxHp, w.PlayerHp, "strength, " + way); Equal(day, w.Day, "days");
            w.PassDays(d.CalfDays);
            Equal(way == "kept" ? "saved" : way == "cut" ? "sold" : "dead", w.CalfState, "later");
            TouchSea(f, "mangrove"); Equal(1, f.TalkOptions.Count, "twice"); CloseBoard(f);
            Equal(way == "cut", AskSea(f, "shrinekeeper", null).EndsWith(f.T("talk.shrinekeeper.cold")), "what the keeper thinks");
            if (way == "kept") { Whole(AskSea(f, "diver", "talk.ask.gift")); Check(w.Bag.Exists(i => i.Def.Id == "hands.diver"), "the gift"); }
            // The sea remembers.
            StillSea(w); Stand(f, w.LandMap.Ground.Points["wreck"]); day = w.Day; int coins = w.Coins; w.TideMs = d.PhaseMs[0] + d.PhaseMs[1]; string said = null;
            for (int k = 0; k < 600 && said == null; k++) { w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); foreach (GameEvent e in w.Events) if (e.Kind == EventKind.SweptAway) said = e.Tag; }
            Equal(way == "kept" ? "carried" : "washed", said, way); Equal(way == "kept" ? day : day + 1, w.Day, "days"); Equal(way == "kept" ? coins : coins - d.DownCoins, w.Coins, "coins"); Check(w.Depth <= 0, "left in the water");
        }
    }

    static void CoastSteps()
    {
        GameFlow Ready(bool word, string shoe = null)
        {
            GameFlow f = Shore(); World w = f.World; w.Coins = 40;
            if (word)
            {
                TouchSea(f, "shrine"); CloseBoard(f);
                Whole(AskSea(f, "shrinekeeper", "talk.ask.shoes")); Whole(AskSea(f, "shrinekeeper", "talk.ask.one_shoe")); Equal(f.T("ui.coast.todo_shoe"), f.ErrandLine, "what now");
                Go(f, Place.Plain); Calm(w); Go(f, Place.Landing); Whole(Tell(f, World.FerrymanId, "talk.ask.shoe")); Check(w.CarriesHerWord, "no word"); Whole(f.ErrandLine);
                Go(f, Place.Plain); Calm(w); Go(f, Place.Coast);
            }
            Spring(f);
            return f;
        }
        void After(GameFlow f, bool home)
        {
            World w = f.World; CoastDef d = w.Coast;
            Check(w.TideLoose && w.HighWater == d.LooseHigh, "nothing changed"); Equal(d.LooseRakeCoins, w.RakePay, "the fields");
            Check(w.Bag.Exists(i => i.Def.Id == (home ? World.SedgeShoes : World.SeaLamp)) && !w.Bag.Exists(i => i.Def.Id == (home ? World.SeaLamp : World.SedgeShoes)), "what is left");
            Spring(f); TouchSea(f, "steps"); Equal(f.T("ui.coast.steps.after"), f.TalkLine, "still there"); Equal(1, f.TalkOptions.Count, "again"); CloseBoard(f);
            foreach (VillagerDef v in d.People) Check(AskSea(f, v.Trade, null).EndsWith(f.T("talk." + v.Trade + ".loose")), v.Trade);
            foreach (string p in w.LandMap.Ground.Points.Keys) if (p != "steps") { TouchSea(f, p); CloseBoard(f); }
            // The lamp makes up for it.
            TouchSea(f, "beacon", "ui.coast.beacon.book"); CloseBoard(f); AskSea(f, "lampman", "talk.ask.dark_lamp"); AskSea(f, "lampman", "talk.ask.torn_page"); w.Coins = 20; AskSea(f, "saltmaker", "talk.ask.oil"); AskSea(f, "lampman", "talk.ask.light");
            Equal(d.RakeCoins, w.RakePay, "the lamp warns nobody");
            foreach (VillagerDef v in d.People) Check(AskSea(f, v.Trade, null).EndsWith(f.T("talk." + v.Trade + ".bank")), v.Trade + ", with a lamp");
            Go(f, Place.Plain); Calm(w); Go(f, Place.Landing); Whole(Tell(f, World.FerrymanId, home ? "talk.ask.father_home" : "talk.ask.father_dark"));
        }

        GameFlow a = Shore(); while (a.World.SpringIn != 4) a.World.PassDays(1); StillSea(a.World); a.World.PlayerPos = a.World.LandMap.Ground.Points["steps"]; Frames(a, 1); Check(a.World.WildThing != "steps", "reached at an ordinary low tide");
        // By her word.
        a = Ready(true); Equal(a.T("ui.coast.todo_now"), a.ErrandLine, "today"); TouchSea(a, "steps"); Check(a.World.Heard.Contains("met_below"), "not met"); CloseBoard(a); Whole(AskSea(a, "diver", "talk.ask.met_below"));
        TouchSea(a, "steps", "ui.coast.steps.do_word"); Equal(a.T("ui.coast.steps.home"), a.TalkLine, "home"); CloseBoard(a); After(a, true);
        // Asked to wait first.
        a = Ready(true); TouchSea(a, "steps", "ui.coast.steps.do_wait"); CloseBoard(a); Check(!a.World.TideLoose, "waiting ended it"); TouchSea(a, "steps", "ui.coast.steps.do_word"); Equal(a.T("ui.coast.steps.home_late"), a.TalkLine, "home, late"); CloseBoard(a);
        // Without proof nobody is believed, and then only the lamp is left.
        a = Ready(false); TouchSea(a, "steps"); Equal(3, a.TalkOptions.Count, "nothing to say yet"); CloseBoard(a); a.World.Hear("pier_girl"); Check(a.World.KnowsTheGirl, "knows");
        TouchSea(a, "steps", "ui.coast.steps.do_say"); Equal(a.T("ui.coast.steps.unbelieved"), a.TalkLine, "said"); CloseBoard(a); Check(!a.World.TideLoose, "believed");
        TouchSea(a, "steps", "ui.coast.steps.do_blow"); CloseBoard(a); After(a, false);
        // With her word in the pocket and the lamp blown out all the same.
        a = Ready(true); TouchSea(a, "steps", "ui.coast.steps.do_blow"); CloseBoard(a); Go(a, Place.Plain); Calm(a.World); Go(a, Place.Landing); Equal(a.T("talk.luc_nghi.father_dark_word"), Tell(a, World.FerrymanId, "talk.ask.father_dark"), "what she says");
        // Whoever cut up the calf has to take the shoe.
        a = Shore(); TouchSea(a, "mangrove", "ui.coast.mangrove.do_cut"); CloseBoard(a); TouchSea(a, "shrine", "ui.coast.shrine.take"); CloseBoard(a); Check(a.World.Heard.Contains("has_shoe"), "no shoe"); TouchSea(a, "shrine"); Check(a.TalkOptions.All(o => o.Text != a.T("ui.coast.shrine.take")), "twice"); CloseBoard(a);
    }

    static void CoastYears()
    {
        foreach (int years in new[] { 1, 10, 100 })
            foreach (string end in new[] { null, "sea_end.home", "sea_end.dark" })
            {
                if (end != null && years == 10) continue;
                GameFlow f = Inside("t0", Kind); World w = f.World;
                if (end != null) w.Hear(end);
                ShutDoor(f, years, false); CloseBoard(f);
                w.Slain[Place.Slope] = w.Day; Go(f, Place.Slope); Calm(w); Go(f, Place.Plain); Calm(w); Go(f, Place.Coast); StillSea(w); Frames(f, 2);
                w.Coins = 200;
                foreach (VillagerDef v in w.Coast.People) { StillSea(w); Frames(f, 1); Check(w.IsHere(w.PersonOf(v.Id)), v.Trade); AskEverything(f, v.Id); }
                if (years == 100) Check(w.Coast.People.All(v => w.IsHeir(v.Id)), "nobody died in a hundred years");
                Spring(f);
                foreach (string p in w.LandMap.Ground.Points.Keys) { TouchSea(f, p); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); }
                if (years < 100 || end != null) continue;
                // Whoever took over the tower lights the lamp without a story.
                if (!w.BeaconLit) { if (!w.HasOil) AskSea(f, "saltmaker", "talk.ask.oil"); Whole(AskSea(f, "lampman", "talk.ask.light")); }
                Check(w.BeaconLit, "nobody lights it any more");
            }
    }

    static void CoastWords()
    {
        GameFlow f = Foot(); World w = f.World; CoastDef d = w.Coast;
        foreach (LandmarkDef l in d.Landmarks) { Whole(f.T("ui.mark." + l.Id)); Whole(f.T("ui.mark." + l.Id + ".first")); Whole(f.T("ui.prompt.wild." + l.Id)); }
        foreach (string id in d.Lairs) Whole(f.T("ui.shade.beast." + id));
        foreach (VillagerDef v in d.People) foreach (string k in new[] { "name", "no_name", "waiting", "loose", "bank" }) Whole(f.T("talk." + v.Trade + "." + k).Replace("{self}", ""));
        foreach (string p in new[] { "low", "rising", "high", "falling" }) Whole(f.T("ui.tide." + p).Replace("{0}", ""));
        foreach (string k in new[] { "ui.map.gate.plain", "ui.map.gate.coast", "ui.wild.saltworks", "ui.coast.steps.again", "ui.coast.mangrove.dead" }) Whole(f.T(k));
        string art = Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json");
        var drawn = new HashSet<string>(File.ReadAllLines(art).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        var want = d.Landmarks.SelectMany(l => l.Bodies).Concat(d.Wood).Select(b => b.Prop).Concat(new[] { "foe_crab", "foe_drowned", "ground_pier", "coast_glow", "coast_calf" }).Concat(w.Wilds.Places.Keys.Select(p => "ground_" + p.ToString().ToLowerInvariant())).Distinct().Where(n => !drawn.Contains(n)).ToList();
        Check(want.Count == 0, "not drawn: " + string.Join(", ", want));
        string json = Data().Folk;
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"steps\", \"clear\"", "\"id\": \"stairs\", \"clear\"", "a landmark that is missing");
        Bad("\"high\": 0.97", "\"high\": 0.2", "a tide that never comes in");
        Bad("\"wet\": [\"drowned\"]", "\"wet\": [\"boar\"]", "a wet beast with no lair");
        Bad("\"risingMs\": 30000", "\"risingMs\": 30005", "time that is no whole tick");
        Bad("\"rise\": 0.02, \"from\": 0, \"to\": 0.26", "\"rise\": 0.02, \"from\": 0.3, \"to\": 0.26", "a band with no room");
        json = Data().Items;
        Check(json.Contains("\"id\": \"coast.bundle\""), "no bundle"); Throws<DataException>(() => ItemCatalog.Parse(json.Replace("\"id\": \"coast.bundle\"", "\"id\": \"coast.jar\""), tuning, Folk()), "two hollows of one name");
    }

    static void CoastSaved() => WithStore(store =>
    {
        // Written by the version before the coast, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v15.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another");
        f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save");
        World w = f.World;
        Check(w.Place == Place.Plain && w.Clues3 == 3 && w.CountOpen && w.Heard.Contains("wish_kept") && w.ExploreCount == 524 && w.LairDays.Count == w.LandMap.Lairs.Count - 1, "the old save lost something");
        Check(Vec2.Distance(w.PlayerPos, new Vec2(80.69f, 31.56f)) < 0.01f && w.LandMap.Ground.Solid.Count == 176, "the plain was drawn anew");
        Check(w.TideMs == 0 && w.CalfDay < 0 && w.Spots.Where(s => s.Def.Place == Place.Coast).All(s => !s.Empty), "the coast is not new");
        foreach (VillagerDef v in w.Coast.People) Check(f.Session.Names.Has(v.Id), v.Trade + " has no name");
        void Again(string where)
        {
            CloseBoard(f); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where);
            string text = File.ReadAllText(store.MainPath);
            f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where);
            Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World;
        }
        Calm(w); Frames(f, 2); Again("in the field");
        Go(f, Place.Coast); StillSea(w); Frames(f, 2);
        TouchSea(f, "mangrove"); CloseBoard(f); TouchSea(f, "stakes", "ui.coast.stakes.net"); CloseBoard(f);
        Stand(f, w.LandMap.Ground.Points["shrine"]); w.TideMs = 90000; w.LairDays.Remove(1);
        int known = w.ExploreCount; Vec2 here = w.PlayerPos; string marks = string.Join(",", f.Marks());
        Again("on the coast");
        Check(w.AtCoast && w.ExploreCount == known && w.TideMs == 90000 && w.CalfDay == w.Day && !w.CanEmptyNet && w.NetDay == w.Day && !w.IsLairEmpty(1) && w.IsLairEmpty(0) && Vec2.Distance(here, w.PlayerPos) < 0.01f, "the coast after loading");
        Equal(marks, string.Join(",", f.Marks()), "the map");
        string json = File.ReadAllText(store.MainPath);
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"tideMs\": 90000", "\"tideMs\": 9990000", "a tide that is not"); Bad("\"calfDay\": ", "\"calfDay\": 9", "a day that has not come");
    });
}
