using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static string Isler(World w, string trade) => w.Sky.Who(trade);
    static void Founded(World w) { w.Realm = Realm.Foundation; w.Circuit = Circuit.Edge; w.Grades[0] = Grade.Sound; w.QiMilli = w.MaxQi * 1000; }

    /// <summary>Up the column of wind by hand, with nothing awake up there.</summary>
    static GameFlow Aloft(string seed = "w1", string save = "no-such-folder/slot.json") { GameFlow f = Field(seed, save); Founded(f.World); Up(f); return f; }
    static void Up(GameFlow f)
    {
        World w = f.World; Tame(w); Calm(w); w.QiMilli = w.MaxQi * 1000;
        Stand(f, w.UpdraftAt); Equal("updraft", w.WildThing, "the column"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); Choose(f, "ui.sky.rise");
        Equal(Place.Sky, w.Place, "above"); Whole(f.Message); Hush(f);
    }
    static void Hush(GameFlow f) { World w = f.World; for (int i = 0; i < w.LandMap.Lairs.Count; i++) w.LairDays[i] = w.Day; w.PlayerHp = w.MaxHp; w.QiMilli = w.MaxQi * 1000; f.Autopilot = Idle; Frames(f, 1); }
    static void TouchSky(GameFlow f, string thing, string option = null) { Hush(f); Touch(f, thing, option); }
    static string AskSky(GameFlow f, string trade, string option) { Hush(f); return Tell(f, Isler(f.World, trade), option); }
    static PlayerInput Glide(World w, Vec2 to, Command press = Command.None) => new PlayerInput { AimPoint = to, Move = (to - w.PlayerPos).NormalizedOr(Vec2.Zero), Press = press };
    /// <summary>On the sword over a place, at rest.</summary>
    static void RideAt(GameFlow f, Vec2 at) { World w = f.World; Hush(f); if (!w.Riding) { w.PlayerPos = w.LandMap.Ground.Points["mooring"]; f.Press(GameAction.Ride); Check(w.Riding, "not on the sword: " + f.Message); } w.PlayerPos = at; }
    static void Land(GameFlow f) { World w = f.World; if (!w.Riding) return; w.PlayerPos = w.LandMap.Ground.Points["mooring"]; f.Press(GameAction.Ride); Check(!w.Riding, "still up"); }
    static Vec2 Gap(World w) { for (int i = 0; ; i++) { var at = new Vec2(20 + i * 7.3f % 60, 12 + i * 3.7f % 36); if (w.LandMap.Sky.Edge(at) > 1.5f && w.WindAt(at).LengthSq == 0) return at; } }

    static void SkyMaps()
    {
        var shapes = new HashSet<string>(); int worst = 0, wood = 0; double ground = 0;
        for (int i = 0; i < 60; i++)
        {
            World w = Started(seed: "map" + i).World; PlainMap plain = w.PlainLand; int solid = plain.Ground.Solid.Count, gates = plain.Ground.Gates.Count;
            Vec2 up = w.UpdraftAt; Check(plain.Ground.Solid.Count == solid && plain.Ground.Gates.Count == gates, "the column moved the fields");
            Check(plain.Ground.AllReached(new List<Vec2> { up }, new Vec2(w.Plain.Width, w.Plain.Height), tuning.PlayerRadius) && plain.Ground.Points.Values.All(p => Vec2.Distance(p, up) > 3), "nobody gets to the column");
            Check(w.VeinOf(Place.Plain).Eyes.Concat(new[] { w.HerbsOf(Place.Plain).Furnace }).Concat(plain.Ground.Nooks).All(p => Vec2.Distance(p, up) > World.WildReach * 2), "two things in one place");
            w.Place = Place.Sky; PlainMap m = w.LandMap; WildMap g = m.Ground; SkyDef d = w.Sky;
            worst = Math.Max(worst, g.Attempts); wood += g.Solid.Count; shapes.Add(string.Join(";", g.Points.Values));
            Equal(7, g.Points.Count, "landmarks"); Equal(d.Nooks, g.Nooks.Count, "hollows"); Equal(3, m.Lairs.Count, "lairs"); Equal(m.Props.Count, g.Solid.Count, "pictures"); Equal(1 + 7 + 3 + d.Nooks, m.Sky.Isles.Count, "islands");
            var all = g.Gates.Values.Concat(g.Points.Values).Concat(g.Nooks).Concat(m.Lairs.Select(l => l.at)).ToList();
            foreach (Vec2 at in all) Check(m.Sky.Edge(at) < -1, "over the edge at " + at + " in map" + i);
            foreach (Vec2 at in g.Points.Values.Concat(g.Nooks)) Check(all.Count(b => Vec2.Distance(at, b) < World.WildReach) == 1, "two things in one place");
            for (int k = 0; k < g.Solid.Count; k++) Check(m.Sky.Edge(g.Solid[k].Position) < -0.2f, m.Props[k] + " hangs in the air in map" + i);
            w.PlayerPos = g.Points["mooring"]; w.Tick(new PlayerInput { AimPoint = w.PlayerPos });
            foreach (VillagerDef v in d.People)
            {
                Vec2 at = w.PersonOf(v.Id).Position;
                Check(m.Sky.Edge(at) < -0.5f && g.Solid.All(c => Vec2.Distance(c.Position, at) > c.Radius + 0.35f), v.Trade + " stands where nobody can in map" + i);
                Check(g.Points.Values.All(p => Vec2.Distance(p, at) > tuning.TalkRange), v.Trade + " is in the way");
            }
            int dry = 0; for (int x = 0; x < (int)d.Width; x++) for (int y = 0; y < (int)d.Height; y++) if (m.Sky.Edge(new Vec2(x + 0.5f, y + 0.5f)) < 0) dry++;
            ground += dry / (d.Width * d.Height);
            Check(w.Motes.Count > 12, "nothing in the wind"); Check(w.Motes.All(p => p.X > 0 && p.Y > 0 && p.X < d.Width && p.Y < d.Height), "outside the sky");
        }
        Equal(60, shapes.Count, "the same islands again"); Check(ground / 60 > 0.1 && ground / 60 < 0.35, "not islands: " + ground / 60);
        Console.WriteLine("      (60 biển mây, phải vẽ lại nhiều nhất " + worst + " lần, đảo chiếm " + (ground / 60 * 100).ToString("F0") + "% bầu trời, trung bình " + wood / 60 + " vật chắn)");
    }

    static void SkyEdges()
    {
        GameFlow f = Aloft(); World w = f.World; SkyGround sky = w.LandMap.Sky; float over = float.MinValue;
        // Nobody walks or dashes off, whichever way they go.
        foreach (Isle isle in sky.Isles)
            for (int k = 0; k < 12; k++)
            {
                Hush(f); w.PlayerPos = isle.At; double a = k * Math.PI / 6; var way = new Vec2((float)Math.Cos(a), (float)Math.Sin(a)); int n = 0;
                f.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos + way, Move = way, Press = n++ % 40 == 30 ? Command.Dash : Command.None };
                for (int i = 0; i < 260; i++) { f.Update(0.01); over = Math.Max(over, sky.Edge(w.PlayerPos)); }
            }
        Check(over <= -tuning.PlayerRadius + 0.01f, "over the edge by " + over);
        // What lives there does not leave its island either, and somebody on a sword is rid of it.
        for (int i = 0; i < w.LandMap.Lairs.Count; i++)
        {
            Hush(f); Land(f); w.LairDays.Remove(i); Vec2 den = w.LandMap.Lairs[i].at; w.PlayerPos = den + new Vec2(1.6f, 0); Frames(f, 2); w.WakeBeast(); Check(w.Hunted, "nobody came"); Whole(f.TrialLine);
            string who = w.Foe.Id; f.Press(GameAction.Ride); Check(w.Riding && w.Hunted, "no way to run from a " + who);
            for (int k = 0; k < 900 && w.Hunted; k++) { Vec2 to = den + new Vec2(14, 0); f.Autopilot = x => Glide(x, to); w.PlayerHp = w.MaxHp; w.QiMilli = w.MaxQi * 1000; f.Update(0.01); if (w.ShadeHere) Check(sky.Edge(w.ShadePos) < 0, who + " walks on nothing"); }
            Check(!w.Hunted && w.AtSky, "it never gave up");
        }
        // One that blinks stays on its own island, however close the next one is.
        int close = 0, fled = 0;
        for (int s = 0; s < 6; s++)
        {
            GameFlow g = Aloft("map" + s); World v = g.World;
            for (int i = 0; i < v.LandMap.Lairs.Count; i++)
            {
                Hush(g); v.LairDays.Remove(i); Vec2 den = v.LandMap.Lairs[i].at; v.PlayerPos = den + new Vec2(1.6f, 0); Frames(g, 2); v.WakeBeast(); Isle home = v.LandMap.Sky.IsleAt(den);
                g.Autopilot = x => { Vec2 d = x.ShadePos - x.PlayerPos; bool near = d.Length < x.Tuning.SlashRange; return new PlayerInput { AimPoint = x.ShadePos, Move = d.Length > 1.2f ? d.NormalizedOr(Vec2.Zero) : Vec2.Zero, Press = near && x.Action == PlayerAction.None ? Command.Slash : Command.None }; };
                for (int k = 0; k < 6000 && v.Hunted; k++) { v.PlayerHp = v.MaxHp; g.Update(0.01); if (v.ShadeHere && v.LandMap.Sky.IsleAt(v.ShadePos) != home) fled++; }
                close++; Check(!v.Hunted, v.Foe.Id + " could not be caught, map" + s);
            }
        }
        Check(close == 18 && fled == 0, "left its island " + fled + " times");
        // Beaten by one of them: somebody finds the player and ties a rope to their foot.
        Hush(f); Land(f);
        w.LairDays.Remove(0); w.PlayerPos = w.LandMap.Lairs[0].at + new Vec2(1.5f, 0); Frames(f, 2); w.WakeBeast(); w.PlayerHp = 1; f.Autopilot = Idle; for (int k = 0; k < 1500 && w.Hunted; k++) f.Update(0.01);
        Check(w.AtSky && !w.Hunted && Vec2.Distance(w.PlayerPos, w.LandMap.Ground.Points["mooring"]) < 2, "not found"); Whole(f.Message);
    }

    static void SkyRide()
    {
        // Too early, too laden, too tired.
        GameFlow f = Field(); World w = f.World; Tame(w);
        void Refused(string why) { Calm(w); Stand(f, w.UpdraftAt); f.Press(GameAction.Interact); Check(f.TalkLine.EndsWith(f.T("ui.sky.updraft_" + why)) && f.TalkOptions.Count == 1, "let up although " + why); CloseBoard(f); w.Rise(); Equal(Place.Plain, w.Place, why); }
        Refused("realm"); Founded(w); w.QiMilli = 1000; w.QiRegenFromMs = w.TimeMs + 100000; Refused("qi"); w.QiMilli = w.MaxQi * 1000;
        Item crate = w.Gain("cargo.rice", "found", null); Refused("laden"); w.Bag.Remove(crate); Up(f);
        // Over nothing one can neither get down nor strike.
        Vec2 gap = Gap(w); RideAt(f, gap); Frames(f, 1); Check(w.OverVoid, "ground"); Whole(f.SkyLine); f.Press(GameAction.Ride); Check(w.Riding, "stepped off"); Equal(f.T("ui.refused.ride_void"), f.Message, "why");
        f.Autopilot = x => new PlayerInput { AimPoint = gap, Press = Command.Slash }; f.Update(0.01); Check(w.Riding && w.Action == PlayerAction.None, "struck from the sword"); f.Autopilot = Idle;
        f.Press(GameAction.Gaze); Equal(f.T("ui.refused.gaze_sky"), f.Message, "a vein in the air"); Check(!w.IsSafePoint, "safe");
        // The open sky costs, the stream does not, and it carries.
        w.QiMilli = w.MaxQi * 1000; w.QiRegenFromMs = 0; int qi = w.QiMilli; for (int i = 0; i < 100; i++) { w.PlayerPos = gap; w.SkyMarks.Clear(); f.Update(0.01); } Equal(w.Sky.RideQi * 1000, qi - w.QiMilli, "a second in the open");
        Vec2[] road = w.LandMap.Roads[0]; Vec2 mid = (road[1] + road[2]) * 0.5f; RideAt(f, mid); Vec2 wind = w.WindAt(mid); Check(wind.Length > 0.9f, "no wind"); qi = w.QiMilli; Frames(f, 30); Check(w.InStream && w.QiMilli >= qi, "the stream costs"); Whole(f.SkyLine);
        Vec2 went = w.PlayerPos - mid; Check(went.Length > 1 && (went.X * wind.X + went.Y * wind.Y) / went.Length > 0.9f, "carried the wrong way");
        int turned = 0; for (int day = 0; day < 40; day++) { int before = w.StreamWay(0); w.PassDays(1); if (w.StreamWay(0) != before) turned++; } Check(turned > 3, "the wind never turns");
        // A drop of qi, once, and later again.
        Hush(f); Vec2 drop = w.Motes[3]; RideAt(f, drop); w.QiMilli = 20000; f.Update(0.01); Check(w.QiMilli >= (20 + w.Sky.MoteQi) * 1000 - 100 && !w.MoteHere(3), "nothing in it"); for (int i = 0; i < 2600 && !w.MoteHere(3); i++) { w.PlayerPos = gap; w.QiMilli = 50000; w.PlayerHp = w.MaxHp; w.SkyMarks.Clear(); f.Update(0.01); } Check(w.MoteHere(3), "gone for good");
        // The push.
        RideAt(f, gap); w.DashReadyMs = 0; f.Autopilot = x => new PlayerInput { AimPoint = gap + new Vec2(5, 0), Press = Command.Dash }; f.Update(0.01); Check(w.Surging && w.Riding, "no push"); f.Autopilot = Idle; for (int i = 0; i < 30; i++) f.Update(0.01); Check(w.PlayerPos.X - gap.X > 2.5f && !w.Surging, "went " + (w.PlayerPos.X - gap.X));
        // Out of qi: over an island one lands, over nothing one falls, and it costs a day and half the health.
        Vec2 home = w.LandMap.Ground.Nooks[0]; RideAt(f, home); w.QiMilli = 60; Frames(f, 3); Check(!w.Riding && w.AtSky, "not down"); Hush(f);
        RideAt(f, gap); w.QiMilli = 60; int hp = w.PlayerHp; int today = w.Day; Frames(f, 3); Check(w.AtPlain && !w.Riding && w.Day == today + 1 && w.PlayerHp >= hp / 2 - 1 && w.PlayerHp <= hp / 2 + 1, "after the fall: " + w.Place + " " + w.PlayerHp); Equal(f.T("ui.sky.fell_empty"), f.Message, "what is said"); Check(w.PlainLand.Ground.Solid.All(c => Vec2.Distance(c.Position, w.PlayerPos) > c.Radius), "inside something");
        // And the same column down.
        Up(f); Stand(f, w.LandMap.Ground.Gates[Place.Plain]); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Check(w.AtPlain && Vec2.Distance(w.PlayerPos, w.UpdraftAt) < 1.2f, "came down somewhere else"); Whole(f.Message); Check(f.SkyLine == null, "still flying");
        w.Hear("told.updraft"); Check(f.Marks().Any(m => m.id == "updraft"), "not on the map"); Whole(f.MapNote);
    }

    static void SkyStorms()
    {
        int struckIdle = 0, struckTurning = 0, marks = 0;
        for (int i = 0; i < 12; i++)
            foreach (bool turns in new[] { false, true })
            {
                GameFlow f = Aloft("w" + i % 4); World w = f.World; RideAt(f, w.CloudAt(0)); var r = new Random(i); double a = r.NextDouble() * 6.28; Vec2 way = new Vec2((float)Math.Cos(a), (float)Math.Sin(a)); int cloud = i % 3; long turnedAt = 0;
                f.Autopilot = x =>
                {
                    Vec2 back = x.CloudAt(cloud) - x.PlayerPos; if (back.Length > 5) way = back.NormalizedOr(way);
                    // A hand that needs a quarter of a second to see the ring and then turns a corner.
                    if (turns && x.SkyMarks.Exists(m => m.StrikeMs - x.TimeMs < x.Sky.CloudWarnMs - 250 && Vec2.Distance(m.At, x.PlayerPos + way * 8 * ((m.StrikeMs - x.TimeMs) / 1000f)) < 2.6f) && x.TimeMs - turnedAt > 350) { way = new Vec2(-way.Y, way.X); turnedAt = x.TimeMs; }
                    return new PlayerInput { AimPoint = x.PlayerPos + way, Move = way };
                };
                for (int k = 0; k < 2000 && w.AtSky; k++) { w.QiMilli = w.MaxQi * 1000; w.PlayerHp = w.MaxHp; f.Update(0.01); marks += w.Events.Count(e => e.Kind == EventKind.CloudWarns); int hit = w.Events.Count(e => e.Kind == EventKind.PlayerHit); if (turns) struckTurning += hit; else struckIdle += hit; if (!w.Riding && w.AtSky) RideAt(f, w.CloudAt(cloud)); }
            }
        Check(struckIdle >= 20, "straight ahead is safe: " + struckIdle); Check(struckTurning * 3 <= struckIdle, "turning does not help: " + struckTurning + " and " + struckIdle);
        Console.WriteLine("      (bay thẳng dưới mây dông trúng " + struckIdle + " lần, biết đổi hướng trúng " + struckTurning + " lần, " + marks + " lần báo)");
        // On the ground they do not care. A push saves whoever sits in the ring, and too little health is a fall, not a death.
        GameFlow g = Aloft(); World x2 = g.World; Hush(g); for (int k = 0; k < 6000; k++) { g.Update(0.01); Check(x2.SkyMarks.Count == 0, "struck at somebody on foot"); }
        Vec2 gap = Gap(x2);
        void Ring() { RideAt(g, gap); x2.SkyMarks.Clear(); x2.SkyMarks.Add(new SkyMark { At = gap, StrikeMs = x2.TimeMs + 100 }); }
        Ring(); int hp = x2.PlayerHp, qi = x2.QiMilli; for (int k = 0; k < 12; k++) { x2.PlayerPos = gap; g.Update(0.01); } Check(x2.PlayerHp == hp - x2.Sky.CloudHp && x2.QiMilli < qi - 11000 && x2.Riding, "what it does");
        Ring(); x2.DashReadyMs = 0; g.Autopilot = y => new PlayerInput { AimPoint = gap + new Vec2(1, 0), Press = Command.Dash }; hp = x2.PlayerHp; for (int k = 0; k < 12; k++) { x2.PlayerPos = gap; g.Update(0.01); } Equal(hp, x2.PlayerHp, "struck in the middle of a push"); g.Autopilot = Idle;
        for (int k = 0; k < 40; k++) { x2.PlayerPos = gap; x2.SkyMarks.Clear(); g.Update(0.01); }
        Ring(); x2.PlayerHp = 5; for (int k = 0; k < 12 && x2.AtSky; k++) { x2.PlayerPos = gap; g.Update(0.01); } Check(x2.AtPlain && x2.PlayerAlive, "dead"); Equal(g.T("ui.sky.fell_struck"), g.Message, "what is said");
    }

    static void SkyKites()
    {
        double sum = 0, worst = 0; int n = 0;
        for (int i = 0; i < 5; i++)
        {
            GameFlow f = Aloft("w" + i); World w = f.World; Frames(f, 2); Equal(3, w.Kites.Count, "kites");
            for (int k = 0; k < 3; k++)
            {
                Vec2 start = w.LandMap.Ground.Points["mooring"]; RideAt(f, start); int ms = 0; SkyKite kite = w.Kites[k];
                f.Autopilot = x => Glide(x, kite.At);
                for (; ms < 90000 && !w.HasCaught(k); ms += 10) { w.QiMilli = w.MaxQi * 1000; w.PlayerHp = w.MaxHp; w.SkyMarks.Clear(); f.Update(0.01); Check(kite.At.X >= 0 && kite.At.Y >= 0 && kite.At.X <= w.Sky.Width && kite.At.Y <= w.Sky.Height, "out of the sky"); }
                Check(w.HasCaught(k), "never caught"); Whole(f.Message); sum += ms / 1000.0; worst = Math.Max(worst, ms / 1000.0); n++;
            }
            Equal(3, w.LettersHeld, "letters");
        }
        Check(worst < 60, "one kite took " + worst);
        // From the ground they are only something to look at.
        GameFlow g = Aloft(); World y = g.World; Frames(g, 1); for (int k = 0; k < 200; k++) { y.Kites[0].At = y.PlayerPos; g.Update(0.01); } Check(!y.HasCaught(0), "caught standing");
        Console.WriteLine("      (tay máy đuổi diều trung bình " + (sum / n).ToString("F1") + " giây, lâu nhất " + worst.ToString("F1") + " giây)");
    }

    static void SkyRaceRun()
    {
        int won = 0; double margin = 0;
        for (int i = 0; i < 6; i++)
        {
            GameFlow f = Aloft("w" + i); World w = f.World; TouchSky(f, "cranes", "ui.sky.cranes.race"); Check(w.Racing && w.Riding && w.RaceRings.Count == 7, "no race"); Whole(f.SkyLine);
            f.Autopilot = x => Glide(x, x.RaceRings[Math.Min(x.RaceRing, x.RaceRings.Count - 1)]); double ahead = 0;
            for (int k = 0; k < 9000 && w.Racing; k++) { w.PlayerHp = w.MaxHp; w.SkyMarks.Clear(); ahead = w.RaceDone - w.CraneDone; f.Update(0.01); }
            Check(!w.Racing, "it never ended"); Check(w.AtSky, "fell out of the race in w" + i); if (w.Heard.Contains("race_won")) { won++; margin += ahead; } Whole(f.Message);
        }
        Check(won >= 5, "a straight flight round the rings wins only " + won);
        Console.WriteLine("      (tay máy bay thẳng từng vòng thắng hạc " + won + "/6, hơn trung bình " + (margin / won * 100).ToString("F0") + "% đường)");
        GameFlow g = Aloft(); World y = g.World; TouchSky(g, "cranes", "ui.sky.cranes.race"); Vec2 start = y.PlayerPos; for (int k = 0; k < 9000 && y.Racing; k++) { y.QiMilli = y.MaxQi * 1000; y.PlayerPos = start; y.PlayerHp = y.MaxHp; y.SkyMarks.Clear(); g.Update(0.01); } Equal(g.T("ui.sky.race_lost"), g.Message, "sat it out"); Check(!y.Bag.Exists(b => b.Def.Id == World.CraneShoes), "shoes for nothing");
        // Getting off is giving up, and a win pays the shoes once and coins once a day.
        void Win() { TouchSky(g, "cranes", "ui.sky.cranes.race"); for (int k = 0; k < 40 && y.Racing; k++) { y.PlayerPos = y.RaceRings[y.RaceRing]; y.SkyMarks.Clear(); g.Update(0.01); } Check(!y.Racing, "all rings"); y.PlayerPos = y.LandMap.Ground.Points["cranes"]; g.Press(GameAction.Ride); Check(!y.Riding, "down"); }
        Hush(g); y.PlayerPos = start; g.Press(GameAction.Ride); Check(!y.Riding, "down"); TouchSky(g, "cranes", "ui.sky.cranes.race"); y.PlayerPos = start; g.Press(GameAction.Ride); Frames(g, 2); Check(!y.Racing, "still racing on foot");
        Win(); Check(y.Bag.Count(b => b.Def.Id == World.CraneShoes) == 1, "no shoes"); int coins = y.Coins; Win(); Equal(coins, y.Coins, "twice in a day"); y.PassDays(1); Win(); Equal(coins + y.Sky.RaceCoins, y.Coins, "the next day"); Equal(1, y.Bag.Count(b => b.Def.Id == World.CraneShoes), "shoes again");
    }

    static void SkyFinds()
    {
        var seen = new HashSet<string>(); var worlds = new HashSet<string>();
        for (int i = 0; i < 80; i++)
        {
            World w = Started(seed: "f" + i).World; var here = w.Spots.Where(s => s.Def.Place == Place.Sky && s.Def.Nook >= 0).ToList();
            Equal(w.Sky.Nooks, here.Count, "hollows"); Check(here.All(s => !s.Empty), "an empty hollow"); foreach (SpotState s in here) seen.UnionWith(s.Items); worlds.Add(string.Join(";", here.Select(s => string.Join(",", s.Items))));
        }
        Check(worlds.Count > 75, "only " + worlds.Count + " kinds of world"); foreach (Bundle b in Started().World.Goods.SkyBundles) foreach (string id in b.Items) Check(seen.Contains(id), id + " never turns up");
        GameFlow f = Aloft(); World x = f.World;
        for (int i = 0; i < x.Sky.Nooks; i++)
        {
            Hush(f); Stand(f, x.LandMap.Ground.Nooks[i]); SpotState s = x.SpotInReach; Check(s != null && s.Def.Nook == i, "nothing in hollow " + i); Whole(f.InteractPrompt);
            f.Press(GameAction.Interact); Whole(f.TalkLine); for (int k = 0; k < 6 && f.Screen == GameScreen.Talk && !s.Empty; k++) f.Press(GameAction.Choice1); CloseBoard(f); Check(s.Empty, "something stayed behind in " + s.Def.Id);
        }
        // Things that can be done.
        TouchSky(f, "mooring"); x.PlayerHp = 5; Choose(f, "ui.sky.mooring.rest"); Equal(x.MaxHp, x.PlayerHp, "a night"); int more = x.Progress; TouchSky(f, "cloudpool", "ui.sky.cloudpool.sit"); Check(x.Progress > more, "the pool gives nothing"); int known = x.ExploreCount; TouchSky(f, "skybell", "ui.sky.skybell.look"); CloseBoard(f); Check(x.ExploreCount > known, "nothing seen from the bell");
        // The shelf fills up, and up there somebody minds too.
        SpotState shelf = x.SpotOf(Isler(x, "anchorer")); shelf.Items.Clear(); x.PassDays(x.Sky.StockDays); Equal(2, shelf.Items.Count, "the shelf");
    }

    static GameFlow WithLetters(string seed = "w1") { GameFlow f = Aloft(seed); f.World.RehearseLetters(); return f; }
    static void HandOver(GameFlow f, string trade, int letter)
    {
        World w = f.World; Hush(f); Stand(f, w.PersonOf(Isler(w, trade)).Position + new Vec2(-0.5f, -0.6f)); f.Press(GameAction.Interact); Choose(f, "talk.ask.letter"); Choose(f, "talk.ask.letter_" + letter);
        Equal(f.T((w.HabitOf(trade) == letter ? "talk.sky.right_" : "talk.sky.wrong_") + letter), f.TalkLine, "what it does to them"); CloseBoard(f);
    }
    static void HandAll(GameFlow f, bool right) { World w = f.World; for (int i = 0; i < 3; i++) { string t = World.Forgetters[i]; HandOver(f, t, right ? w.HabitOf(t) : i == 2 ? Enumerable.Range(0, 3).First(w.HoldsLetter) : Enumerable.Range(0, 3).First(k => w.HoldsLetter(k) && k != w.HabitOf(t))); } }

    static void SkyStory()
    {
        var ways = new HashSet<string>(); for (int i = 0; i < 60; i++) { World x = Started(seed: "h" + i).World; int[] h = World.Forgetters.Select(x.HabitOf).ToArray(); Equal(3, h.Distinct().Count(), "a letter for everybody"); ways.Add(string.Join("", h)); } Equal(6, ways.Count, "kinds of world");
        foreach (string end in new[] { "down", "down_wrong", "burned", "held" })
        {
            GameFlow f = Aloft(); World w = f.World; Check(f.ErrandLine == null || !f.ErrandLine.Contains("diều"), "told too early");
            TouchSky(f, "skyroot"); Equal(1, f.TalkOptions.Count, "nothing to decide yet"); CloseBoard(f);
            Whole(AskSky(f, "anchorer", "talk.ask.kites")); Equal(f.T("ui.sky.todo_catch").Replace("{0}", "0"), f.ErrandLine, "what to do"); w.RehearseLetters(); Equal(f.T("ui.sky.todo_give").Replace("{0}", "3"), f.ErrandLine, "what to do now");
            for (int i = 0; i < 3; i++) { TouchSky(f, "letterhouse"); Choose(f, "ui.sky.letterhouse.read".Replace("read", "read")); Whole(f.TalkLine); CloseBoard(f); }
            foreach (string t in World.Forgetters) Equal(f.T("talk.sky.habit_" + w.HabitOf(t)), AskSky(f, t, "talk.ask.habit"), "what their hands do");
            Stand(f, w.PersonOf(Isler(w, "sweeper")).Position + new Vec2(-0.5f, -0.6f)); f.Press(GameAction.Interact); Check(f.TalkOptions.All(o => o.Text != f.T("talk.ask.who_cut")), "asked before anybody read anything"); CloseBoard(f);
            HandAll(f, end != "down_wrong"); Equal(end != "down_wrong", w.AllRight, "right"); Check(w.AllGiven && w.LettersHeld == 0, "given"); foreach (string t in World.Forgetters) Whole(AskSky(f, t, null));
            Equal(f.T("ui.sky.todo_sweeper"), f.ErrandLine, "who to ask"); Whole(AskSky(f, "sweeper", "talk.ask.who_cut")); Whole(AskSky(f, "sweeper", "talk.ask.last_form")); Check(w.Bag.Exists(b => b.Def.Id == World.LastPage), "no page"); Equal(f.T("ui.sky.todo_root"), f.ErrandLine, "where to go");
            TouchSky(f, "skyroot"); Equal(end == "down_wrong" ? 3 : 4, f.TalkOptions.Count, "ways to end it"); string how = end.Split('_')[0]; Choose(f, "ui.sky.skyroot.do_" + how); Equal(f.T("ui.sky.skyroot.end_" + end), f.TalkLine, "how it ends"); CloseBoard(f);
            Check(w.SkySettled && f.ErrandLine != f.T("ui.sky.todo_root"), "still open"); Check(w.Bag.Exists(b => b.Def.Id == (how == "down" ? World.AnchorBelt : how == "burned" ? World.AshCharm : World.SkeinRobe)), "nothing in the hand");
            Equal(how == "burned" ? w.Sky.Clouds + w.Sky.MoreClouds : 0, w.CloudCount, "clouds"); Equal(how == "down" ? w.Sky.SlowPush : how == "burned" ? w.Sky.FastPush : w.Sky.StreamPush, w.StreamPush, "the wind");
            foreach (string p in w.LandMap.Ground.Points.Keys) { TouchSky(f, p); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); } foreach (VillagerDef v in w.Sky.People) { Hush(f); AskEverything(f, v.Id); }
            Hush(f); Check(Vec2.Distance(w.PersonOf(Isler(w, "sweeper")).Position, w.LandMap.Ground.Points[how == "held" ? "skyroot" : "letterhouse"]) < 5, "where he is"); w.SettleSky("burned"); Check(how == "burned" == w.SkyBurned, "twice");
            // What they say about it below.
            Stand(f, w.LandMap.Ground.Gates[Place.Plain]); f.Press(GameAction.Interact); Calm(w); Go(f, Place.Landing); Equal(f.T("talk.luc_nghi.sky_" + how), Tell(f, World.FerrymanId, "talk.ask.sky_end"), "the ferry");
        }
        // One letter read is enough to be told the truth, and then it can be burned. Letters that are not handed out burn as well.
        GameFlow g = WithLetters(); World y = g.World; HandOver(g, "gatechild", y.HabitOf("gatechild")); TouchSky(g, "skyroot"); CloseBoard(g); Whole(AskSky(g, "sweeper", "talk.ask.who_cut")); TouchSky(g, "skyroot"); Equal(2, g.TalkOptions.Count, "only one way"); Choose(g, "ui.sky.skyroot.do_burned"); CloseBoard(g); Check(y.LettersHeld == 0, "paper left"); Frames(g, 200);
        // Whoever carries goods between the fields knows where hats fall upwards.
        g = Field(); y = g.World; Tame(y); Founded(y); Whole(Ask(g, "peddler", "talk.ask.updraft")); Check(y.HasHeardOf("updraft") && g.Marks().Any(m => m.id == "updraft" && !m.seen), "not marked");
    }

    static void SkyYears()
    {
        foreach (int years in new[] { 1, 10, 100 })
            foreach (string end in new[] { null, "sky_end.down", "sky_end.burned", "sky_end.held" })
            {
                if (end != null && years != 100) continue;
                GameFlow f = Inside("t0", Kind); World w = f.World; Founded(w); if (end != null) w.Hear(end); else { w.Hear("kites_told"); w.RehearseLetters(); }
                ShutDoor(f, years, false); CloseBoard(f); w.RehearseRise(); Hush(f); w.Coins = 200;
                foreach (VillagerDef v in w.Sky.People) { Hush(f); Check(w.IsHere(w.PersonOf(v.Id)), v.Trade); AskEverything(f, v.Id); }
                if (years == 100) Check(w.Sky.People.All(v => w.IsHeir(v.Id)), "nobody died in a hundred years");
                foreach (string p in w.LandMap.Ground.Points.Keys) { TouchSky(f, p); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); } if (f.ErrandLine != null) Whole(f.ErrandLine);
                if (years == 100 && end == null) { TouchSky(f, "skyroot"); Equal(3, f.TalkOptions.Count, "with nobody left to give a letter to"); Choose(f, "ui.sky.skyroot.do_burned"); CloseBoard(f); }
            }
    }

    static void SkyWords()
    {
        GameFlow f = Foot(); World w = f.World; SkyDef d = w.Sky;
        foreach (string id in d.Landmarks.Select(l => l.Id).Append("updraft")) { Whole(f.T("ui.mark." + id)); Whole(f.T("ui.mark." + id + ".first")); Whole(f.T("ui.prompt.wild." + id)); }
        foreach (string id in d.Lairs) { Whole(f.T("ui.shade.beast." + id)); foreach (string k in new[] { "", ".hint", ".gone" }) Whole(f.T("ui.foe." + id + k)); }
        foreach (string k in new[] { "ui.sky.cloud", "ui.sky.kite_fled", "ui.sky.race_first", "ui.sky.race_won", "ui.sky.race_behind", "ui.sky.over_land", "ui.wild.mooring", "ui.map.land.sky", "ui.sky.skyroot.end_down_wrong", "talk.sky.down_wrong", "talk.sky.wrong" }) Whole(f.T(k).Replace("{0}", "").Replace("{1}", ""));
        foreach (string who in new[] { "luc_nghi", "abbot" }) foreach (string how in new[] { "down", "burned", "held" }) Whole(f.T("talk." + who + ".sky_" + how));
        var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        var want = d.Landmarks.SelectMany(l => l.Bodies).Concat(d.Wood).Select(b => b.Prop).Concat(w.Goods.Spots.Where(s => s.Place == Place.Sky).Select(s => s.Prop)).Concat(d.Lairs.Select(l => "foe_" + l)).Concat(new[] { "ground_sky", "sky_cloud", "sky_storm", "sky_mote", "sky_kite", "sky_crane", "sky_crane_1", "sky_ring", "sky_updraft" }).Distinct().Where(n => !drawn.Contains(n)).ToList(); Check(want.Count == 0, "not drawn: " + string.Join(", ", want));
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"skyroot\", \"clear\"", "\"id\": \"roots\", \"clear\"", "a landmark that is missing"); Bad("\"warnMs\": 900,", "\"warnMs\": 905,", "half a tick"); Bad("\"rim\": 1.7", "\"rim\": 0", "no rim"); Bad("\"trade\": \"sweeper\"", "\"trade\": \"broom\"", "nobody sweeps");
        Throws<DataException>(() => ItemCatalog.Parse(Data().Items.Replace("\"id\": \"robe.skein\"", "\"id\": \"robe.wool\""), tuning, Folk()), "an end that gives nothing");
    }

    static void SkySaved() => WithStore(store =>
    {
        // Written by the version before the islands, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v22.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World;
        Check(w.AtPlain && w.Day == 0 && w.Coins == 41 && w.ExploreCount == 57 && w.LandMap.Ground.Solid.Count == 176 && w.Realm == Realm.Foundation && Vec2.Distance(w.PlayerPos, new Vec2(35.35f, 51.486f)) < 0.01f, "the old save lost something");
        Check(w.RaceDay == -1 && w.Spots.Where(s => s.Def.Place == Place.Sky).All(s => !s.Empty), "the islands are not new"); foreach (VillagerDef v in w.Sky.People) Check(f.Session.Names.Has(v.Id), v.Trade + " has no name");
        void Again(string where) { CloseBoard(f); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where + ": " + f.Message); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        Frames(f, 2); Vec2 column = w.UpdraftAt; w.GreatHere.At = Vec2.Zero; Up(f); GreatState tiger = w.GreatOf("tiger"); tiger.At = Vec2.Zero; tiger.Phase = GreatPhase.Abroad; w.RaceDay = w.Day; w.LairDays.Remove(1); w.RehearseLetters(); HandOver(f, "anchorer", 0); Stand(f, w.LandMap.Ground.Points["skybell"]); w.LairDays.Remove(1); int known = w.ExploreCount; string marks = string.Join(",", f.Marks()); Vec2 here = w.PlayerPos; tiger.At = Vec2.Zero;
        Again("on an island"); Check(w.AtSky && w.ExploreCount == known && w.RaceDay == w.Day && !w.IsLairEmpty(1) && w.IsLairEmpty(0) && w.LetterOf("anchorer") == 0 && w.LettersHeld == 2 && Vec2.Distance(here, w.PlayerPos) < 0.01f, "the islands after loading"); Equal(marks, string.Join(",", f.Marks()), "the map"); Equal(column, w.UpdraftAt, "the column");
        // On the sword there is no saving, only later.
        RideAt(f, Gap(w)); f.Press(GameAction.Save); Check(f.Message != f.T("ui.save.done"), "saved in the air"); w.PlayerPos = w.LandMap.Ground.Points["mooring"]; f.Press(GameAction.Ride); Frames(f, 2); Equal(f.T("ui.save.done"), f.Message, "saved on landing");
        string json = File.ReadAllText(store.MainPath); void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); } Bad("\"raceDay\": 0", "\"raceDay\": 99999", "a race that has not been run");
    });
}
