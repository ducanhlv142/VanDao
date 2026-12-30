using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao;
using VanDao.Core;

static partial class CoreTests
{
    /// <summary>Over the dry ford by hand, with nothing awake on the way.</summary>
    static GameFlow OverThere(string seed = "w1", string save = "no-such-folder/slot.json") { GameFlow f = Field(seed, save); f.World.Coins = 50; Cross(f); return f; }
    static void Cross(GameFlow f)
    {
        World w = f.World; Tame(w); Calm(w); int coins = w.Coins, fare = w.FareOver;
        Stand(f, w.FordAt); Equal("ford", w.WildThing, "the red boat"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); Choose(f, fare == 0 ? "ui.nether.cross_free" : "ui.nether.cross");
        Equal(Place.Nether, w.Place, "over there"); Equal(coins - fare, w.Coins, "the fare"); Whole(f.Message); Still(f);
    }
    /// <summary>Every lair empty, nobody without a name about, and a warm hand.</summary>
    static void Still(GameFlow f) { Hush(f); f.World.Crowd.Clear(); f.World.RehearseWarmth(); if (f.World.LampCovered) f.World.CoverLamp(); }
    static void Homewards(GameFlow f) { World w = f.World; Still(f); int day = w.Day; Stand(f, w.LandMap.Ground.Gates[Place.Plain]); Equal("gate.Plain", w.WildThing, "the boat back"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Equal(Place.Plain, w.Place, "back"); Equal(day + w.Nether.BackDays, w.Day, "days"); Equal(f.T("ui.nether.back_again"), f.Message, "what is said"); Check(Vec2.Distance(w.PlayerPos, w.FordAt) < 2, "came out elsewhere"); Tame(w); Calm(w); Frames(f, 2); }
    static void TouchNether(GameFlow f, string thing, string option = null) { Still(f); Touch(f, thing, option); }
    static string AskDead(GameFlow f, string trade, string option) { Still(f); return Tell(f, f.World.Nether.Who(trade), option); }
    static bool DeadOffers(GameFlow f, string trade, string key) { Still(f); return Asks(f, f.World.Nether.Who(trade), key); }
    static readonly string[] Dead = { NetherDef.Rower, NetherDef.LanternMother, NetherDef.DikeSon, NetherDef.NetMaker, NetherDef.Clerk };
    /// <summary>Somewhere dark and open, with room on every side.</summary>
    static Vec2 InTheDark(World w)
    {
        PlainMap m = w.LandMap;
        for (float y = 8; y < w.Nether.Height - 8; y += 1) for (float x = 8; x < w.Nether.Width - 8; x += 1) { var p = new Vec2(x, y); if (!w.InLight(p) && m.Ground.Solid.All(c => Vec2.Distance(c.Position, p) > c.Radius + 3) && m.Ground.Points.Values.All(q => Vec2.Distance(p, q) > 7) && w.PostAt.All(q => Vec2.Distance(p, q) > 6) && m.Lairs.All(l => Vec2.Distance(l.at, p) > 7)) return p; }
        throw new CheckFailed("no dark place");
    }

    static void NetherMaps() => System.Threading.Tasks.Parallel.For(0, 40, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, n =>
    {
        World w = Started(seed: "map" + n).World; NetherDef d = w.Nether; w.Place = Place.Nether; PlainMap m = w.LandMap; WildMap g = m.Ground; string at = " in map" + n; var floor = new Vec2(d.Width, d.Height);
        Equal(d.Landmarks.Count, g.Points.Count, "landmarks" + at); Equal(d.Nooks, g.Nooks.Count, "hollows" + at); Equal(d.Lairs.Count + 1, m.Lairs.Count, "lairs" + at);
        Equal(d.Posts, w.PostAt.Length, "posts" + at); Check(g.AllReached(w.PostAt.ToList(), floor, tuning.PlayerRadius), "a post nobody can walk to" + at);
        for (int i = 0; i < d.Posts; i++) { Check(!w.InLight(w.PostAt[i]) || Vec2.Distance(w.PostAt[i], g.Points[NetherDef.House]) < d.PostLight, "a post where it is light" + at); Check(g.Solid.All(c => Vec2.Distance(c.Position, w.PostAt[i]) > c.Radius + 0.5f), "a post inside something" + at); for (int k = 0; k < i; k++) Check(Vec2.Distance(w.PostAt[i], w.PostAt[k]) > 7, "two posts side by side" + at); }
        foreach (VillagerDef v in d.People) if (v.Trade != NetherDef.Rower) { Vec2 p = g.Points[d.Homes[v.Id]] + v.Work - new Vec2(tuning.Width / 2, tuning.WaterEdgeY / 2); Check(g.Solid.All(c => Vec2.Distance(c.Position, p) > c.Radius + 0.3f), v.Trade + " stands inside something" + at); }
        w.Place = Place.Plain; Vec2 s = w.FordAt; Check(w.PlainLand.Ground.AllReached(new List<Vec2> { s }, new Vec2(w.Plain.Width, w.Plain.Height), tuning.PlayerRadius) && Vec2.Distance(s, w.StairAt) > 3 && w.PlainLand.Ground.Gates.Values.All(p => Vec2.Distance(p, s) > 2.5f) && Vec2.Distance(s, w.PlainLand.Ground.Points["roof"]) < 25, "the ford" + at);
    });

    static void NetherWay()
    {
        GameFlow f = Field(); World w = f.World; Tame(w); Whole(Ask(f, "peddler", "talk.ask.ford")); Check(f.Marks().Any(m => m.id == "ford" && !m.seen), "not on the map");
        w.Coins = 0; Stand(f, w.FordAt); f.Press(GameAction.Interact); Equal(1, f.TalkOptions.Count, "a free ride"); CloseBoard(f); Check(f.Marks().Any(m => m.id == "ford" && m.seen), "seen"); w.Coins = 10; Cross(f); Equal(f.T("ui.nether.enter_first"), f.Message, "the first time");
        Check(f.MapNote.StartsWith(f.T("ui.map.land.nether")), "no map"); Check(!w.OverVein && w.WhyNotLeave != null, "this is no land of veins"); Founded(w); Equal("ride_nether", w.ToggleRide(), "no wind"); Check(f.HasText("ui.refused.ride_nether"), "no word for it");
        f.Press(GameAction.Gaze); Check(w.LampCovered && !w.Gazing, "V covers the lamp"); Frames(f, 2); Whole(f.Message); Check(f.NetherLine.StartsWith(f.T("ui.nether.line_covered").Split('{')[0]), "the line"); f.Press(GameAction.Gaze); Check(!w.LampCovered, "V uncovers it"); Frames(f, 2); Whole(f.NetherLine);
        Homewards(f); Check(f.NetherLine == null, "the line stays"); Cross(f); Equal(f.T("ui.wild.enter.nether"), f.Message, "the second time");
        // Whoever wears the lamp made for this boat rides free.
        Homewards(f); w.PutOn(w.Gain(World.RedLamp, "found", null)); w.Coins = 0; Equal(0, w.FareOver, "the fare"); Cross(f);
        // Falling over there is waking at the market.
        Stand(f, w.LandMap.Ground.Points[NetherDef.Market]); Stand(f, InTheDark(w)); w.RehearseStand(w.LandMap.Lairs[0].at + new Vec2(2, 0)); w.LairDays.Clear(); Frames(f, 3); w.WakeBeast(); for (int i = 0; i < 5 && w.AtNether && w.Hunted; i++) w.DamagePlayer(100000, "beast"); Frames(f, 30); Check(w.AtNether && w.PlayerAlive && Vec2.Distance(w.PlayerPos, w.LandMap.Ground.Points[NetherDef.Market]) < 2, "after falling: " + w.Place);
    }

    static void NetherLamp()
    {
        GameFlow f = OverThere(); World w = f.World; NetherDef d = w.Nether; Vec2 dark = InTheDark(w);
        Stand(f, dark); w.RehearseWarmth(); int full = w.WarmthMilli; Equal(d.WarmMs, full, "how long"); Frames(f, 120); w.Crowd.Clear(); Equal(full - 2000, w.WarmthMilli, "two seconds in the open"); w.CoverLamp(); int now = w.WarmthMilli; Frames(f, 60); Equal(now - d.CoverPercent * 10, w.WarmthMilli, "a covered lamp warms less"); w.CoverLamp();
        w.WarmthMilli = d.ColdMs + 100; w.Crowd.Clear(); Frames(f, 30); Equal(f.T("ui.nether.cold"), f.Message, "the warning");
        // In somebody else's light the hand gets warm again.
        Stand(f, w.LandMap.Ground.Points[NetherDef.Market]); now = w.WarmthMilli; Frames(f, 60); Check(w.WarmthMilli > now + 9000, "the stove is cold"); w.PlayerHp = 10; w.Coins = 5; TouchNether(f, NetherDef.Market); w.PlayerHp = 10; CloseBoard(f); w.PlayerHp = 10; f.Press(GameAction.Interact); Choose(f, "ui.nether.broth"); Equal(10 + d.BrothHp, w.PlayerHp, "the broth");
        for (int i = 0; i < d.Posts; i++) { Still(f); Stand(f, w.PostAt[i]); Equal("npost." + i, w.WildThing, "the post"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.Message); Check(w.IsPostLit(i) && w.InLight(w.PostAt[i] + new Vec2(1, 0)), "it stays dark"); Equal(i + 1, w.PostsLit, "how many"); Check(w.WildThing != "npost." + i, "twice"); Equal(d.WarmMs + (i + 1) * d.LampWarmMs, w.WarmthMost, "warmth"); }
        Check(w.Bag.Exists(b => b.Def.Id == World.HandLamp), "nothing for all of them");
        // Whoever forgets to look at their hand is carried back.
        w.Coins = 9; int day = w.Day; Stand(f, dark); w.Crowd.Clear(); w.WarmthMilli = 50; Frames(f, 12); Check(w.AtPlain && w.PlayerAlive && w.Day == day + d.FaintDays && w.Coins == 9 - d.FaintCoins, "fainted: " + w.Place + " " + (w.Day - day) + " " + w.Coins); Whole(f.Message); Equal(f.T("ui.nether.faint"), f.Message, "what is said"); Check(w.IsSafePoint, "stuck");
    }

    static void NamelessMet()
    {
        GameFlow f = OverThere(); World w = f.World; NetherDef d = w.Nether; Vec2 dark = InTheDark(w);
        foreach (NamelessKind kind in Enum.GetValues(typeof(NamelessKind)))
        {
            // Standing still with the lamp on a face is enough. How long it takes depends on whose face it is.
            Stand(f, dark); Still(f); Nameless x = w.RehearseNameless(kind, dark + new Vec2(2.5f, 0)); f.Autopilot = y => new PlayerInput { AimPoint = x.Position }; int before = w.NamesCalled; long from = w.TimeMs; w.WarmthMilli = 30000;
            for (int i = 0; i < 600 && x.State != NamelessState.Gone; i++) f.Update(0.01); Check(x.Named && w.NamesCalled == before + 1, kind + " did not remember: " + x.State); Check(w.TimeMs - from <= d.Kinds[(int)kind].NameMs + 100, kind + " took " + (w.TimeMs - from)); Check(w.WarmthMilli > 30000, "no warmth for it"); Whole(f.Message);
            // With the lamp covered, or while walking about, nobody remembers anything.
            Still(f); Stand(f, dark); x = w.RehearseNameless(kind, dark + new Vec2(2.5f, 0)); w.CoverLamp(); f.Autopilot = y => new PlayerInput { AimPoint = x.Position }; for (int i = 0; i < 500; i++) f.Update(0.01); Check(!x.Named && x.State == NamelessState.Cling, kind + " with a covered lamp: " + x.State); Whole(f.NetherLine);
            Equal(1, w.ClingingNow, "who holds on"); int warm = w.WarmthMilli; for (int i = 0; i < 100; i++) f.Update(0.01); Check(warm - w.WarmthMilli >= 1000 * (d.CoverPercent + d.ClingPercent) / 100 - 60, "a cold hand takes nothing");
            f.Autopilot = Idle; w.CoverLamp(); f.Autopilot = y => new PlayerInput { AimPoint = dark, Move = new Vec2(-1, 0), Press = Command.Dash }; for (int i = 0; i < 20 && x.State == NamelessState.Cling; i++) f.Update(0.01); Equal(NamelessState.Stunned, x.State, "a dash does not shake it off"); f.Autopilot = Idle; Frames(f, 30);
        }
        // A blade only scatters them.
        Stand(f, dark); Still(f); Nameless cut = w.RehearseNameless(NamelessKind.Drifter, dark + new Vec2(1.2f, 0)); int called = w.NamesCalled; f.Autopilot = y => new PlayerInput { AimPoint = cut.Position, Press = Command.Slash }; for (int i = 0; i < 100 && cut.State != NamelessState.Gone; i++) f.Update(0.01); Check(cut.State == NamelessState.Gone && !cut.Named && w.NamesCalled == called, "cut"); f.Autopilot = Idle;
        // Light of a place is not theirs, and nobody comes from nowhere.
        Vec2 market = w.LandMap.Ground.Points[NetherDef.Market]; Stand(f, market); Still(f); Nameless near = w.RehearseNameless(NamelessKind.Runner, market + new Vec2(d.HubLight - 0.5f, 0)); Frames(f, 400); Check(w.ClingingNow == 0 && !w.InLight(near.Position) || near.State == NamelessState.Gone, "it came to the stove");
        Stand(f, dark); Still(f); int most = 0; f.Autopilot = Idle; for (int i = 0; i < 4500 && w.AtNether; i++) { int had = w.Crowd.Count; f.Update(0.01); if (w.Crowd.Count > had) Check(Vec2.Distance(w.Crowd.Last().Position, w.PlayerPos) > d.SpawnFrom - 0.5f, "out of nowhere"); most = Math.Max(most, w.Crowd.Count); } Check(most >= 2 && most <= d.Most + 1, "how many came: " + most);
        if (!w.AtNether) { Tame(w); Calm(w); w.Coins = 9; Cross(f); }
        // The clerk and what he has.
        foreach (int i in new[] { 0, 1, 2 }) { Check(!DeadOffers(f, NetherDef.Clerk, "talk.ask.nname_take"), "too early"); w.RehearseNames(d.Rewards[i]); int years = w.Years; Frames(f, 1); Equal(f.T("ui.nether.todo_names"), f.ErrandLine, "what to do"); Equal(f.T("talk.nameclerk.reward_" + i), AskDead(f, NetherDef.Clerk, "talk.ask.nname_take"), "prize " + i); if (i == 1) Equal(years + 3, w.Years, "years"); }
        Check(w.Bag.Exists(b => b.Def.Id == World.NameCord) && w.Bag.Exists(b => b.Def.Id == World.NameRobe), "nothing in the hand");
    }

    static void NetherWords()
    {
        GameFlow f = OverThere(); World w = f.World; NetherDef d = w.Nether;
        foreach (string p in d.Landmarks.Select(l => l.Id)) { Whole(f.T("ui.mark." + p)); Whole(f.T("ui.mark." + p + ".first")); Whole(f.T("ui.prompt.wild." + p)); Whole(f.T("ui.nether." + p + ".text")); }
        foreach (string id in d.Lairs) { Whole(f.T("ui.shade.beast." + id)); foreach (string k in new[] { "", ".hint", ".gone" }) Whole(f.T("ui.foe." + id + k)); }
        string source = string.Concat(new[] { "Nether.cs", "NetherTalk.cs" }.Select(x => File.ReadAllText(Path.Combine(dataDir, "..", "Core", x))));
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(source, "\"((?:ui|talk|bark)\\.[a-z0-9_.]+[a-z0-9])\"")) Check(f.HasText(m.Groups[1].Value) || m.Groups[1].Value.Split('.').Length < 3, "no words for " + m.Groups[1].Value);
        for (int i = 0; i < 8; i++) Whole(f.T("ui.nether.name_" + i));
        foreach (string t in Dead.Concat(new[] { NetherDef.LateGrown, NetherDef.LateChild })) { Whole(f.T("role." + t)); foreach (string k in new[] { "waiting", "no_name" }) Whole(f.T("talk." + t + "." + k)); Check(f.T("talk." + t + ".name").Contains("{self}"), "no name for " + t); Check(f.HasText("talk.after." + t), "nothing after years: " + t); }
        foreach (var m in World.Messages) foreach (string k in new[] { "asks", "asked", "told", "hears", "done", "late", "what" }) Whole(f.T("talk." + m.dead + "." + k)); for (int i = 0; i < World.KidCount; i++) { Whole(f.T("talk.latechild.kid_" + i)); Whole(f.T("ui.nether.kid_" + i)); }
        foreach (string e in new[] { "home", "spread", "stay" }) { foreach (string p in World.NetherClues.Concat(new[] { NetherDef.House })) Whole(f.T("ui.nether." + p + "." + e)); foreach (string t in new[] { "dikekeeper", "captain", "abbot" }) Whole(f.T("talk." + t + ".nether_" + e)); Check(f.T("ui.nether.end_" + e).Contains("{rower}"), "she is not in it"); }
        Whole(f.T("ui.wild." + d.Hub)); var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3])); var want = NetherPictures(w).Distinct().Where(n => !drawn.Contains(n)).ToList(); Check(want.Count == 0, "not drawn: " + string.Join(", ", want));
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"nhouse\", \"clear\"", "\"id\": \"nhouze\", \"clear\"", "a landmark that is missing"); Bad("\"warmMs\": 60000", "\"warmMs\": 60005", "half a tick"); Bad("\"seeCovered\": 2.2", "\"seeCovered\": 12", "covering does nothing"); Bad("\"rewards\": [5, 12, 20]", "\"rewards\": [5, 5, 20]", "prizes out of order"); Bad("\"trade\": \"rower\"", "\"trade\": \"mason\"", "nobody rows"); Bad("\"coldMs\": 15000", "\"coldMs\": 60000", "always cold");
        Throws<DataException>(() => ItemCatalog.Parse(Data().Items.Replace("\"id\": \"feet.fiveprints\"", "\"id\": \"feet.sixprints\""), tuning, Folk()), "an end that gives nothing");
    }
    static IEnumerable<string> NetherPictures(World w)
    {
        NetherDef d = w.Nether; w.Place = Place.Nether; foreach (PlainTile t in NetherGround.Of(w.LandMap, d)) yield return t.Picture;
        foreach (string s in d.Landmarks.SelectMany(l => l.Bodies).Concat(d.Wood).Select(b => b.Prop).Concat(w.Goods.Spots.Where(s => s.Place == Place.Nether).Select(s => s.Prop)).Concat(d.Lairs.Select(l => "foe_" + l))) yield return s;
        foreach (string s in NetherGround.Others) yield return s;
    }

    static void NetherMessages()
    {
        GameFlow f = OverThere(); World w = f.World; int warm = w.WarmthMost;
        foreach (var m in World.Messages) { Equal("none", w.MessageState(m.dead), "at first"); Check(AskDead(f, m.dead, "talk.ask.nmsg_take").Length > 60, "what to say"); Equal("asked", w.MessageState(m.dead), "taken"); AskDead(f, m.dead, "talk.ask.nwhat_" + m.dead); }
        foreach (var m in World.Messages)
        {
            string living = w.LivingFor(m.dead); Check(living != null, m.living + " is nowhere"); Homewards(f); Whole(f.ErrandLine); Place at = m.living == "lanternsmith" ? Place.Town : m.living == MountDef.Cook ? Place.Mount : Place.Landing;
            if (at == Place.Town) { Visit(f, Place.Town); Whole(AskTown(f, m.living, "talk.ask.nmsg_" + m.dead)); Visit(f, Place.Plain); }
            else if (at == Place.Mount) { ClimbUp(f); Whole(AskMount(f, living, "talk.ask.nmsg_" + m.dead)); Hush(f); Stand(f, w.LandMap.Ground.Gates[Place.Plain]); f.Press(GameAction.Interact); }
            else { Go(f, Place.Landing); Whole(Tell(f, living, "talk.ask.nmsg_" + m.dead)); CloseBoard(f); Go(f, Place.Plain); }
            Equal("told", w.MessageState(m.dead), m.living + " did not hear it"); w.Coins = 9; Cross(f); Whole(f.ErrandLine); Check(AskDead(f, m.dead, "talk.ask.nmsg_reply").StartsWith(f.T("talk." + m.dead + ".hears")), "the answer"); warm += w.Nether.ReplyWarmMs; Equal(warm, w.WarmthMost, "a warmer hand");
        }
        // Those who went home with the bell left their shovels.
        w.Hear("mount_end.rung"); Frames(f, 2); Check(!w.IsHere(w.PersonOf(w.Nether.Who(NetherDef.DikeSon))), "he still digs"); TouchNether(f, NetherDef.Dike); Equal(f.T("ui.nether.nwall.rung"), f.TalkLine, "the empty dike"); CloseBoard(f);
        // The man from the landing, for whoever killed him.
        TouchNether(f, NetherDef.Hill); Equal(1, f.TalkOptions.Count, "somebody sits there"); CloseBoard(f);
        foreach (bool sorry in new[] { true, false }) { GameFlow g = OverThere(); World y = g.World; y.Duelist = DuelistState.Dead; Equal("duelist", y.ShadeOf, "whose shape"); TouchNether(g, NetherDef.Hill, sorry ? "ui.nether.nhill.do_sorry" : "ui.nether.nhill.do_proud"); Check(y.KnowsArt(Command.HiddenEdge) && !y.HeWaitsHere && y.ShadeOf != "duelist", "settled"); CloseBoard(g); TouchNether(g, NetherDef.Hill); Equal(1, g.TalkOptions.Count, "twice"); CloseBoard(g); }
    }

    /// <summary>Walks to a point by the paths, and turns the lamp on whoever comes near. React says how long it takes to notice.</summary>
    static Func<World, PlayerInput> Leader(Vec2 goal, int react)
    {
        List<Vec2> way = null; int left = 0; Vec2 look = goal; long wait = 0; Nameless on = null;
        return w =>
        {
            if (way == null || left-- <= 0) { way = w.LandMap.Ways(0.4f, w.Floor).Find(w.PlayerPos, goal); left = 100; }
            Nameless near = null; float best = 3.2f;
            foreach (Nameless x in w.Crowd) { if (x.State == NamelessState.Gone || x.State == NamelessState.Drift) continue; float d = Vec2.Distance(x.Position, w.PlayerPos) - (x.Kid >= 0 ? 20 : 0); if (d < best) { best = d; near = x; } }
            if (near != on) { on = near; wait = w.TimeMs + react; }
            if (w.ClingingNow > 0 && w.TimeMs >= wait) return new PlayerInput { AimPoint = goal, Move = (way.Count > 0 ? way[0] - w.PlayerPos : new Vec2(0, -1)).NormalizedOr(new Vec2(0, -1)), Press = Command.Dash };
            if (near != null && w.TimeMs >= wait && !w.InLight(w.PlayerPos)) { bool far = Vec2.Distance(near.Position, w.PlayerPos) > 2.6f; if (!far) return new PlayerInput { AimPoint = near.Position }; if (near.Kid >= 0) return new PlayerInput { AimPoint = near.Position, Move = (near.Position - w.PlayerPos).NormalizedOr(new Vec2(1, 0)) }; }
            while (way.Count > 0 && Vec2.Distance(way[0], w.PlayerPos) < 0.3f) way.RemoveAt(0);
            Vec2 to = way.Count > 0 ? way[0] : goal; return new PlayerInput { AimPoint = to, Move = Vec2.Distance(to, w.PlayerPos) < 0.1f ? Vec2.Zero : (to - w.PlayerPos).NormalizedOr(new Vec2(1, 0)) };
        };
    }
    static void ToHouse(GameFlow f, string end)
    {
        World w = f.World; TouchNether(f, NetherDef.House); Equal(1, f.TalkOptions.Count, "it opened"); CloseBoard(f); foreach (string c in World.NetherClues) { Check(!DeadOffers(f, NetherDef.Rower, "talk.ask.rower_owned"), "asked too early"); TouchNether(f, c); CloseBoard(f); }
        Equal(3, w.NetherCluesFound, "clues"); Equal(f.T("ui.nether.todo_rower"), f.ErrandLine, "who to ask"); AskDead(f, NetherDef.Clerk, "talk.ask.nclerk_five"); AskDead(f, NetherDef.LanternMother, "talk.ask.nmother_red"); foreach (string o in new[] { "who", "lamp", "smoke", "owned" }) Whole(AskDead(f, NetherDef.Rower, "talk.ask.rower_" + o)); Check(w.RowerOwned, "she said nothing"); Equal(f.T("ui.nether.todo_house"), f.ErrandLine, "where now");
        TouchNether(f, NetherDef.House, "ui.nether.do_open"); Check(w.KidsMet, "nobody spoke"); CloseBoard(f); Equal(f.T("ui.nether.todo_choose"), f.ErrandLine, "what now");
    }

    static void NetherStory()
    {
        foreach (string end in new[] { "home", "spread", "stay" })
        {
            GameFlow f = OverThere("w2"); World w = f.World; w.Years = 60; ToHouse(f, end); int years = w.Years;
            if (end == "stay") { Check(!w.CanEndNether("stay"), "in the dark"); w.RehearsePosts(w.Nether.StayPosts); TouchNether(f, NetherDef.House, "ui.nether.do_stay"); Whole(f.TalkLine); CloseBoard(f); }
            else
            {
                if (end == "spread") { w.Years = 10; TouchNether(f, NetherDef.House); Check(f.TalkOptions.Count == 2, "years nobody has"); CloseBoard(f); w.Years = years; }
                TouchNether(f, NetherDef.House, "ui.nether.do_" + end); Choose(f, "ui.nether.do_lead"); Check(w.Leading && w.Kids.Count == World.KidCount && !w.IsSafePoint, "nobody follows"); Whole(f.NetherLine); Equal(f.T("ui.nether.todo_escort"), f.ErrandLine, "what to do");
                f.Press(GameAction.Interact); Choose(f, "ui.nether.do_turn_back"); Check(!w.Leading && w.IsSafePoint, "they did not go back"); TouchNether(f, NetherDef.House, "ui.nether.do_" + end); Choose(f, "ui.nether.do_lead");
                w.RehearsePosts(8); f.Autopilot = Leader(w.Nether.Entry, 250); for (int i = 0; i < 24000 && w.Leading && f.Screen == GameScreen.Play; i++) f.Update(0.01); f.Autopilot = Idle; Equal(GameScreen.Talk, f.Screen, "nobody arrived: " + w.Place + " " + w.PlayerPos.X + "," + w.PlayerPos.Y + " with " + w.KidsWithMe); Whole(f.TalkLine); CloseBoard(f);
            }
            Equal(end, w.NetherEnd, "the end"); Equal(end == "spread" ? years - w.Nether.SpreadYears : years, w.Years, "years"); Check(w.Bag.Exists(b => b.Def.Id == World.PrizeOfNether(end)), "nothing in the hand"); foreach (string o in new[] { "home", "spread", "stay" }) Check(!w.CanEndNether(o), "twice"); Check(w.IsSafePoint, "stuck");
            Whole(AskDead(f, NetherDef.Rower, "talk.ask.rower_knew")); foreach (string p in w.LandMap.Ground.Points.Keys.ToList()) { TouchNether(f, p); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); } foreach (string t in Dead) { Still(f); AskEverything(f, w.Nether.Who(t)); CloseBoard(f); }
            Homewards(f); Whole(Ask(f, "dikekeeper", "talk.ask.nether_end")); VillagerDef late = w.Nether.Late.Find(v => v.Trade == (end == "home" ? NetherDef.LateGrown : NetherDef.LateChild)); foreach (VillagerDef v in w.Nether.Late) Equal(end != "stay" && v == late, w.IsHere(w.PersonOf(v.Id)), v.Trade + " after " + end);
            if (end != "stay") { Tame(w); Calm(w); AskEverything(f, late.Id); CloseBoard(f); if (end == "spread") { Whole(Tell(f, late.Id, "talk.ask.late_kids")); } CloseBoard(f); }
            Visit(f, Place.Town); if (w.IsHere(w.PersonOf(w.Town.Who("captain")))) Whole(AskTown(f, "captain", "talk.ask.nether_end"));
        }
    }

    static void NetherEscort()
    {
        const int Worlds = 8; string[] ways = { "tay chậm 0,25 giây, chưa châm trụ nào", "tay chậm 0,5 giây, chưa châm trụ nào", "tay chậm 0,25 giây, đủ tám trụ", "chỉ cắm đầu đi" }; var made = new int[4]; var ran = new int[4]; var secs = new double[4]; var far = new double[4]; var gate = new object();
        System.Threading.Tasks.Parallel.For(0, ways.Length * Worlds, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, n =>
        {
            int way = n % ways.Length; GameFlow f = Field("map" + n / ways.Length); World w = f.World; w.RehearseNether(); w.RehearseKids(); if (way == 2) w.RehearsePosts(8); w.Years = 60; Still(f); w.PlayerPos = w.LandMap.Ground.Points[NetherDef.House]; Frames(f, 4); w.LeadThem("home"); Check(w.Leading, "not leaving: " + w.WildThing + " " + w.PlayerAlive + " " + w.IsSafePoint + " " + w.Place + " " + w.Years + " " + w.KidsMet);
            var walk = Leader(w.Nether.Entry, way == 1 ? 500 : 250); var back = Leader(w.LandMap.Ground.Points[NetherDef.House], 250); bool fetch = false; long from = w.TimeMs; int lost = 0;
            f.Autopilot = x => { if (x.KidsWithMe < World.KidCount && way != 3) fetch = true; else fetch = false; if (way == 3) { var ways2 = x.LandMap.Ways(0.4f, x.Floor).Find(x.PlayerPos, x.Nether.Entry); Vec2 to = ways2.Count > 0 ? ways2[0] : x.Nether.Entry; return new PlayerInput { AimPoint = to, Move = (to - x.PlayerPos).NormalizedOr(new Vec2(0, -1)) }; } return fetch ? back(x) : walk(x); };
            for (int i = 0; i < 18000 && w.Leading && w.AtNether; i++) { f.Update(0.01); foreach (GameEvent e in w.Events) if (e.Kind == EventKind.KidRan) lost++; }
            lock (gate) { if (w.NetherEnd == "home") made[way]++; ran[way] += lost; secs[way] += (w.TimeMs - from) / 1000.0 / Worlds; far[way] += Vec2.Distance(w.LandMap.Ground.Points.TryGetValue(NetherDef.House, out Vec2 h) ? h : Vec2.Zero, w.Nether.Entry) / Worlds; }
        });
        for (int i = 0; i < 4; i++) Console.WriteLine("      " + ways[i] + ": tới bến " + made[i] + "/" + Worlds + ", " + ran[i] + " lần có đứa chạy về, " + secs[i].ToString("0") + " giây");
        Check(made[0] >= Worlds / 2 && made[2] >= made[0] - 1, "too hard");
    }

    static void NetherYears()
    {
        foreach (int years in new[] { 1, 10, 100 })
            foreach (string end in new[] { null, "home", "spread", "stay" })
            {
                if (end != null && years == 1) continue;
                GameFlow f = Inside("t0", Kind); World w = f.World; w.Hear("nmsg.dikeson.asked"); if (end != null) { w.RehearseKids(); w.Hear("nether_end." + end); w.NetherDay = w.Day; }
                ShutDoor(f, years, false); CloseBoard(f); w.RehearseNether(); Still(f); w.Coins = 200; Frames(f, 5); foreach (string t in Dead) { Still(f); Check(!w.IsHeir(w.Nether.Who(t)), "the dead have no heirs"); AskEverything(f, w.Nether.Who(t)); CloseBoard(f); }
                foreach (string p in w.LandMap.Ground.Points.Keys.ToList()) { TouchNether(f, p); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); CloseBoard(f); } if (f.ErrandLine != null) Whole(f.ErrandLine);
                if (years == 100) Equal(null, w.LivingFor(NetherDef.DikeSon), "she is still alive"); w.RehearseMount(); w.Place = Place.Plain; Tame(w); Calm(w); Frames(f, 2); foreach (VillagerDef v in w.Nether.Late) Equal(years < 45 && (v.Trade == NetherDef.LateGrown ? end == "home" : end == "spread"), w.IsHere(w.PersonOf(v.Id)), v.Trade + " after " + years + " years and " + end);
            }
    }

    static void NetherSaved() => WithStore(store =>
    {
        // Written by the version before the far bank, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v28.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.AtPlain && w.GateRaised && w.PupilsHome.Count == 5 && w.LandMap.Ground.Solid.Count == 176 && w.NamesCalled == 0 && w.PostsLit == 0 && w.NetherEnd == null, "the old world"); foreach (VillagerDef v in w.Nether.People.Concat(w.Nether.Late)) Check(f.Session.Names.Has(v.Id), v.Trade + " has no name");
        void Again(string where) { CloseBoard(f); foreach (GreatState g in w.KnownGreats()) g.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        w.Coins = 50; Cross(f); Again("over there"); Check(w.AtNether, "not over there"); w.RehearsePosts(3); w.RehearseNames(7); w.WarmthMilli = 23450; AskDead(f, NetherDef.NetMaker, "talk.ask.nmsg_take"); w.WarmthMilli = 23450; Again("in the middle"); Check(w.PostsLit == 3 && w.NamesCalled == 7 && w.WarmthMilli == 23450 && w.MessageState(NetherDef.NetMaker) == "asked", "what was done over there");
        w.RehearseKids(); w.RehearsePosts(5); TouchNether(f, NetherDef.House, "ui.nether.do_stay"); CloseBoard(f); Again("after the end"); Equal("stay", w.NetherEnd, "how it ended"); Homewards(f); Again("back on this side");
        string json = File.ReadAllText(store.MainPath); void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); } Bad("\"names\": 7", "\"names\": -7", "names nobody has"); Bad("\"warmth\": ", "\"warmth\": 9", "too warm"); Bad("\"endDay\": ", "\"endDay\": -", "an end without a day");
    });
}
