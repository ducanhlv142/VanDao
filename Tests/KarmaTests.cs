using System;
using System.Collections.Generic;
using System.IO;
using VanDao.Core;

static partial class CoreTests
{
    static GameFlow OnRoad(string seed = "road1") { GameFlow f = Field(seed); f.RoadsAlive = true; f.Autopilot = null; Calm(f.World); return f; }
    /// <summary>Straight into one meeting, and up to whoever stands there.</summary>
    static RoadMeeting MeetOn(GameFlow f, string story, string act)
    {
        World w = f.World; HushAll(f); w.RehearseStand(OpenRoadSpot(w)); w.PlayerHp = w.MaxHp; w.RehearseRoad(story, act); w.RehearseStand(w.Road.People[0].Position + new Vec2(0, -1.1f)); Frames(f, 1);
        return w.Road;
    }
    static Vec2 OpenRoadSpot(World w)
    {
        for (float y = 8; y < w.Floor.Y - 8; y += 1.5f) for (float x = 8; x < w.Floor.X - 8; x += 1.5f) { var at = new Vec2(x, y); if (w.LandMap.Ground.Solid.TrueForAll(c => Vec2.Distance(c.Position, at) > c.Radius + 6) && w.LandMap.Lairs.TrueForAll(l => Vec2.Distance(l.at, at) > 15) && new List<Vec2>(w.LandMap.Ground.Gates.Values).TrueForAll(g => Vec2.Distance(g, at) > 8)) return at; }
        throw new Exception("no open field");
    }
    static RoadOption OptionOf(List<RoadOption> list, string id) => list.Find(o => o.Id == id) ?? throw new Exception("no answer " + id);
    static void Pick(GameFlow f, string id) { string text = f.T(OptionOf(f.World.Road.End == null ? f.World.Road.Act.Options : f.World.Road.End.Options, id).Text); foreach (TalkOption o in f.TalkOptions) if (o.Text == text) { o.Pick(); return; } throw new Exception("not offered: " + id); }
    static void Greet(GameFlow f) { Whole(f.InteractPrompt); f.Press(GameAction.Interact); Equal(GameScreen.Talk, f.Screen, "a board"); Whole(f.TalkLine); }
    static void HearOut(GameFlow f) { for (int i = 0; i < 400 && f.Screen == GameScreen.Play; i++) f.Update(0.02); Equal(GameScreen.Talk, f.Screen, "it is told"); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); }

    static void RoadMeets()
    {
        GameFlow f = OnRoad(); World w = f.World; w.Wayfarers = true;
        var seen = new HashSet<string>(); int walked = 0, met = 0;
        Vec2 a = OpenRoadSpot(w), b = a + new Vec2(4, 0); Vec2 goal = b;
        w.RehearseStand(a);
        for (int i = 0; i < 90000 && met < 6; i++)
        {
            HushAll(f); if (w.Hunted) w.RehearseStand(a);
            if (Vec2.Distance(w.PlayerPos, goal) < 0.3f) goal = goal.X == b.X ? a : b;
            w.Tick(new PlayerInput { Move = (goal - w.PlayerPos).NormalizedOr(new Vec2(1, 0)), AimPoint = goal }); walked += World.TickMs;
            if (w.Road != null && w.Road.Story.Id == World.FameStory) { w.RehearseStand(a + new Vec2(0, 60)); for (int k = 0; k < 5 && w.Road != null; k++) w.Tick(default); w.RehearseStand(a); continue; } // they are counted elsewhere
            if (w.Road == null) continue;
            if (met == 0) Check(walked >= w.Karma.FirstMs - 10 && walked < w.Karma.FirstMs + 30000, "the first one comes early: " + walked);
            Check(Vec2.Distance(w.Road.At, w.PlayerPos) >= w.Karma.Near - 0.1f && Vec2.Distance(w.Road.At, w.PlayerPos) <= w.Karma.Far + 0.1f, "in sight, not underfoot"); Check(w.Road.Act.Lands.Contains(w.Place), "not from here");
            seen.Add(w.Road.Story.Id); met++;
            RoadMeeting m = w.Road; w.RehearseStand(m.People[0].Position + new Vec2(0, -1)); RoadOption o = m.Act.Options.Find(x => x.Play == RoadPlay.None && w.CanAnswer(x)) ?? m.Act.Options[0];
            RoadEnd e = w.Answer(o); if (e == null) { w.RehearseRoadEnd("poor"); e = w.HearRoad(); }
            while (e.Options.Count > 0) e = w.Answer(e.Options.Find(x => w.CanAnswer(x)));
            Equal(RoadPhase.Over, w.Road.Phase, "over"); Equal(met, w.RoadCount, "counted");
            w.RehearseStand(a); goal = b; w.RehearseRoad("bout", "spear", a + new Vec2(0, 60)); w.Tick(default);
            for (int k = 0; k < 5 && w.Road != null; k++) w.Tick(default); Check(w.Road == null, "whoever is far away is gone");
        }
        Equal(6, met, "people met"); Check(seen.Count >= 4, "always the same: " + string.Join(",", seen));
        // Nobody comes when nobody asked for it, and nobody comes to somebody who stands still.
        w = OnRoad("still").World; w.Wayfarers = true; for (int i = 0; i < 20000; i++) w.Tick(default); Check(w.Road == null && w.RoadMs == 0, "came to one who stands");
        w = Field("empty").World; for (int i = 0; i < 20000; i++) w.Tick(new PlayerInput { Move = new Vec2(i / 100 % 2 * 2 - 1, 0) }); Check(w.Road == null && w.RoadMs == 0, "an empty road");
    }

    /// <summary>Every way through every story ends, and everything on the way has words.</summary>
    static void RoadStories()
    {
        GameFlow f = OnRoad(); World w = f.World; KarmaDef d = w.Karma; int ends = 0, acts = 0;
        w.RehearseStand(OpenRoadSpot(w));
        foreach (RoadStory s in d.Stories)
        {
            if (!s.Repeats) { Whole(f.T("road." + s.Id + ".name")); Whole(f.T("road." + s.Id + ".closed")); }
            var reached = new HashSet<string> { s.First }; if (s.Late != null) reached.Add(s.Late);
            foreach (RoadAct a in s.Acts)
            {
                acts++; foreach (string k in new[] { "", ".who", ".bark" }) Whole(f.T(a.Text + k));
                Check(a.Options.Exists(o => o.NeedsCoins == 0 && o.NeedsYears == 0 && o.NeedsItem == null), a.Text + ": nothing for a poor man");
                void Go(List<RoadOption> options) { foreach (RoadOption o in options) { Whole(f.T(o.Text)); foreach (RoadEnd e in new[] { o.Good, o.Fair, o.Poor }) { if (e == null) continue; ends++; Whole(f.T(e.Text)); if (e.Next != null) { reached.Add(e.Next); Whole(f.T("road." + s.Id + "." + e.Next + ".owed")); } if (s.Repeats) Check(e.Next == null && e.Kind == ThreadKind.None, "ties nobody"); if (e.Options.Count > 0) Check(e.Coins <= 0 && e.Item == null && e.Years <= 0, e.Text + ": given twice"); if (e.Coins < 0 && o.Play == RoadPlay.None) Check(o.NeedsCoins >= -e.Coins, e.Text + ": owes more than was asked"); Go(e.Options); } } }
                Go(a.Options);
                foreach (RoadPersonDef p in a.People) if (p.Look != "player") Whole(VanDao.Wardrobe.Wayfarer(p.Look).Body);
            }
            if (!s.Repeats) foreach (RoadAct a in s.Acts) Check(reached.Contains(a.Id), a.Text + " is never reached");
        }
        Check(acts > 30 && ends > 90, acts + " " + ends);
        foreach (FoeDef x in d.Foes) foreach (string k in new[] { "ui.foe." + x.Id, "ui.foe." + x.Id + ".gone", "ui.foe." + x.Id + ".hint", "ui.shade.beast." + x.Id }) Whole(f.T(k));
        // All of them, one after another, through the boards, always taking a different answer.
        int turn = 0;
        foreach (RoadStory s in d.Stories)
        {
            if (s.Repeats) continue;
            string act = s.First;
            for (int step = 0; act != null && step < 6; step++)
            {
                MeetOn(f, s.Id, act); Greet(f); int guard = 0;
                while (w.Road != null && w.Road.Phase != RoadPhase.Over && guard++ < 6)
                {
                    if (f.TalkOptions.Count == 0) throw new Exception("stuck in " + act);
                    f.TalkOptions[turn++ % f.TalkOptions.Count].Pick();
                    if (f.Screen == GameScreen.Play && w.RoadPlaying) { w.RehearseRoadEnd(turn % 3 == 0 ? "good" : turn % 3 == 1 ? "fair" : "poor"); HearOut(f); }
                    Whole(f.TalkLine);
                }
                f.Press(GameAction.Back); act = w.Ties.Find(t => t.Story == s.Id)?.Act;
            }
            Check(w.Closed.ContainsKey(s.Id), s.Id + " never ends");
        }
        Check(w.LedgerFull && w.Ties.Count == 0, "the book is full");
        f.Press(GameAction.Ledger); Whole(f.TalkLine); Check(w.Bag.Exists(i => i.Def.Id == d.LastItem), "the last page"); f.Press(GameAction.Back);
        f.Press(GameAction.Ledger); Whole(f.TalkLine); f.TalkOptions[0].Pick(); Whole(f.TalkLine); foreach (RoadStory s in d.Stories) if (!s.Repeats) Check(f.TalkLine.Contains(f.T("road." + s.Id + ".name")), "not in the book: " + s.Id); f.Press(GameAction.Back);
    }

    static void RoadDuel()
    {
        GameFlow f = OnRoad(); World w = f.World;
        RoadMeeting m = MeetOn(f, "granny", "2t"); Greet(f); Pick(f, "fight");
        Check(w.RoadDuelling && w.Hunted && w.Foe.Id == "road.bandit" && m.People[0].Hidden && !m.People[1].Hidden && !w.IsSafePoint, "the first of them"); Whole(f.InteractPrompt == null ? "x" : f.InteractPrompt);
        for (int n = 0; n < 2; n++) { for (int i = 0; i < 600 && w.ShadeHp > 0 && w.Hunted; i++) { w.PlayerHp = w.MaxHp; w.RehearseStand(w.ShadePos + new Vec2(-1, 0)); f.AimPoint = w.ShadePos; f.Press(GameAction.SlotLeft); Frames(f, 5); } if (n == 0) { Check(m.People[0].Down && !m.People[0].Hidden && w.RoadPlaying, "one down"); for (int i = 0; i < 400 && !w.Hunted; i++) Frames(f, 1); Equal("road.brute", w.Foe.Id, "then his brother"); } }
        int coins = w.Coins; HearOut(f); Check(w.Coins == coins + 4 && f.TalkLine.StartsWith(f.T("road.granny.2t.fight.good")), "won"); f.Press(GameAction.Back); Equal(ThreadKind.Bond, w.Closed["granny"], "closed"); Check(w.IsSafePoint && !w.Hunted && w.PlayerAlive, "peace");
        // Losing costs what they say it costs, and nobody is carried off.
        MeetOn(f, "sitter", "2r"); Greet(f); Pick(f, "fight"); int day = w.Day; Vec2 at = w.PlayerPos;
        for (int i = 0; i < 4000 && w.RoadPlaying; i++) { w.PlayerHp = 1; w.RehearseStand(w.ShadePos + new Vec2(-0.9f, 0)); Frames(f, 1); }
        Check(w.PlayerAlive && w.PlayerHp == Math.Max(1, w.MaxHp / 3) && w.Day == day && !w.Hunted && Vec2.Distance(at, w.PlayerPos) < 6, "beaten, not killed"); HearOut(f); Check(f.TalkLine.StartsWith(f.T("road.sitter.2r.fight.poor")), "lost"); f.Press(GameAction.Back);
        // Running away is losing.
        MeetOn(f, "bout", "monk"); Greet(f); Pick(f, "bout"); w.RehearseStand(w.Road.At + new Vec2(w.Karma.Leave + 2, 0)); Frames(f, 2); Check(!w.RoadPlaying && !w.Hunted, "left"); HearOut(f); f.Press(GameAction.Back); Check(!w.Closed.ContainsKey("bout"), "in no book");
        // They grow with the player.
        int hp = w.Karma.Foe("road.monk").Hp; w.Realm = Realm.Core; MeetOn(f, "bout", "monk"); Greet(f); Pick(f, "bout"); Equal(hp * (100 + w.Karma.FoeHpPercent * (int)Realm.Core) / 100, w.ShadeHp, "a better one");
    }

    static void RoadChase()
    {
        GameFlow f = OnRoad(); World w = f.World; int caught = 0, lost = 0; int slow = 0;
        for (int n = 0; n < 6; n++)
        {
            RoadMeeting m = MeetOn(f, "fruit", "1"); Greet(f); Pick(f, "chase"); RoadPerson kid = m.People[1]; long from = w.TimeMs;
            while (w.RoadPlaying) { HushAll(f); if (w.Hunted) break; f.Move = (kid.Position - w.PlayerPos).NormalizedOr(new Vec2(1, 0)); Frames(f, 1); }
            f.Move = Vec2.Zero; if (w.Road.End == m.Doing.Good) { caught++; slow = Math.Max(slow, (int)(w.TimeMs - from)); } HearOut(f); if (w.Road.End.Options.Count > 0) f.TalkOptions[n % 2].Pick(); f.Press(GameAction.Back); w.Ties.Clear();
        }
        Check(caught >= 5 && slow < w.Karma.ChaseMs, "running straight after: " + caught + " " + slow);
        { MeetOn(f, "fruit", "1"); Greet(f); Pick(f, "chase"); while (w.RoadPlaying) Frames(f, 1); if (w.Road.End == w.Road.Doing.Poor) lost++; Equal(1, lost, "standing still"); HearOut(f); f.Press(GameAction.Back); w.Ties.Clear(); }
        RoadMeeting c = MeetOn(f, "fruit", "1"); Greet(f); Pick(f, "chase"); f.AimPoint = c.People[1].Position; w.RehearseStand(c.People[1].Position + new Vec2(-1.2f, 0)); f.AimPoint = c.People[1].Position; f.Press(GameAction.SlotLeft); Frames(f, 20); Check(c.End == c.Doing.Fair, "the blade was quicker"); HearOut(f); Equal(ThreadKind.Grudge, w.Ties[0].Kind, "that is remembered");
    }

    static void RoadGuard()
    {
        GameFlow f = OnRoad(); World w = f.World; var how = new List<int>();
        for (int realm = 0; realm < 3; realm++)
        {
            w.Realm = (Realm)realm; RoadMeeting m = MeetOn(f, "sitter", "1"); Greet(f); Pick(f, "guard"); Vec2 him = m.People[0].Position; int last = 0; long from = w.TimeMs;
            // Not a quick hand: looks up five times a second, or only twice, goes for the nearest and swings when it is near enough.
            RoadMote near = null;
            while (w.RoadPlaying)
            {
                HushAll(f); if (last++ % (realm == 1 ? 24 : 12) == 0) { near = null; foreach (RoadMote o in m.Motes) if (o.GoneMs == 0 && (near == null || Vec2.Distance(o.Position, him) < Vec2.Distance(near.Position, him))) near = o; }
                Vec2 to = near == null ? him + new Vec2(0, -1) : near.Position; Vec2 way = to - w.PlayerPos; f.Move = way.Length > 1.1f ? way.NormalizedOr(Vec2.Zero) : Vec2.Zero;
                if (near != null) { f.AimPoint = near.Position; if (way.Length < 1.4f && near.GoneMs == 0) f.Press(GameAction.SlotLeft); }
                Frames(f, 1);
            }
            f.Move = Vec2.Zero; how.Add(m.Harm); Check(m.End != m.Doing.Poor, "realm " + realm + ": " + m.Harm + " came through"); Check(w.TimeMs - from < 45000, "too long: " + (w.TimeMs - from)); HearOut(f); f.Press(GameAction.Back); w.Ties.Clear();
        }
        Console.WriteLine("      (tà khí lọt khi có người chắn: " + string.Join(", ", how) + ")");
        RoadMeeting idle = MeetOn(f, "sitter", "1"); Greet(f); Pick(f, "guard"); w.RehearseStand(idle.People[0].Position + new Vec2(2, 0)); while (w.RoadPlaying) { HushAll(f); Frames(f, 1); } Check(idle.End == idle.Doing.Poor && idle.Harm > w.Karma.GuardFair, "nobody guarded"); HearOut(f); f.Press(GameAction.Back); Equal(ThreadKind.Debt, w.Ties[0].Kind, "owed"); w.Ties.Clear();
        MeetOn(f, "sitter", "1"); Greet(f); Pick(f, "rob"); Check(w.Ties[0].Kind == ThreadKind.Grudge && f.TalkLine.Contains(f.T("ui.road.tied.grudge")), "robbed");
    }

    static void RoadEscort()
    {
        GameFlow f = OnRoad(); World w = f.World; RoadMeeting m = MeetOn(f, "granny", "1"); Greet(f); Pick(f, "walk");
        Check(w.RoadLeading && w.IsSafePoint && new List<(string id, string name, Vec2 at, bool seen)>(f.Marks()).Exists(x => x.id == "road"), "it is on the map"); Whole(f.ErrandLine);
        float far = Vec2.Distance(m.Goal, m.People[0].Position); Check(far > 8 && far < 60, "far enough: " + far);
        var way = w.LandMap.Ways(tuning.PlayerRadius, w.Floor); List<Vec2> path = null; bool called = false; long from = w.TimeMs;
        while (w.RoadPlaying && w.TimeMs - from < 120000)
        {
            HushAll(f); if (w.Hunted) { w.RehearseStand(m.People[0].Position); }
            if (path == null) path = way.Find(w.PlayerPos, m.Goal); while (path.Count > 0 && Vec2.Distance(path[0], w.PlayerPos) < 0.3f) path.RemoveAt(0); Vec2 to = path.Count > 0 ? path[0] : m.Goal; f.Move = Vec2.Distance(w.PlayerPos, m.People[0].Position) < 5 ? (to - w.PlayerPos).NormalizedOr(Vec2.Zero) : Vec2.Zero; Frames(f, 1); called |= f.Message == f.T("ui.road.called");
        }
        f.Move = Vec2.Zero; Check(m.End == m.Doing.Good, "she never got there: " + Vec2.Distance(w.PlayerPos, m.Goal)); HearOut(f); f.Press(GameAction.Back); w.Ties.Clear();
        m = MeetOn(f, "granny", "1"); Greet(f); Pick(f, "walk"); w.RehearseStand(m.People[0].Position + new Vec2(w.Karma.EscortFar + 1, 0)); Frames(f, 2); Check(m.End == m.Doing.Poor, "left behind"); HearOut(f); Equal("2t", w.Ties[0].Act, "her sons hear of it");
    }

    static void RoadCups()
    {
        GameFlow f = OnRoad(); World w = f.World;
        for (int level = 1; level <= 3; level++)
        {
            w.Coins = 20; RoadMeeting m = MeetOn(f, "cups", level.ToString()); Greet(f); Pick(f, "play"); Check(w.PebbleShown && m.Pebble >= 0, "it is shown first"); Vec2 stone = w.BowlAt(Array.IndexOf(m.Bowls, m.Pebble)); int swaps = 0; long from = w.TimeMs;
            while (!w.BowlsStill) { foreach (GameEvent e in w.Events) if (e.Kind == EventKind.BowlsSwapped) swaps++; w.Tick(default); }
            Equal(w.Karma.CupSwaps + w.Karma.CupSwapsMore * (level - 1), swaps, "moves"); Check(w.TimeMs - from < 12000, "it drags on");
            int under = Array.IndexOf(m.Bowls, m.Pebble); Check(level < 3 == under >= 0 && w.InSleeve == level > 2, "where it went");
            Vec2 to = level < 3 ? w.BowlAt(under) + new Vec2(0, -0.3f) : m.People[0].Position + new Vec2(0, 0.6f); w.RehearseStand(to); Equal(level < 3 ? under : 3, w.BowlInReach, "in reach"); int coins = w.Coins; Whole(f.InteractPrompt); f.Press(GameAction.Interact); HearOut(f); Check(m.End == m.Doing.Good && w.Coins == coins + m.End.Coins, "a good eye"); f.Press(GameAction.Back);
        }
        Check(w.Closed["cups"] == ThreadKind.Grace && w.Bag.Exists(i => i.Def.Id == "charm.pebble"), "closed");
        RoadMeeting b = MeetOn(f, "cupsagain", "1"); Greet(f); Pick(f, "play"); while (!w.BowlsStill) w.Tick(default); w.RehearseStand(w.BowlAt((Array.IndexOf(b.Bowls, b.Pebble) + 1) % 3) + new Vec2(0, -0.3f)); int had = w.Coins; f.Press(GameAction.Interact); HearOut(f); Equal(had - 4, w.Coins, "a bad eye");
    }

    static void RoadTies()
    {
        GameFlow f = OnRoad(); World w = f.World; KarmaDef d = w.Karma; w.RehearseStand(OpenRoadSpot(w));
        w.Ties.Add(new KarmaThread { Story = "chased", Act = "2b", Kind = ThreadKind.Debt, Day = w.Day, Gap = 8, Meetings = 0 }); KarmaThread t = w.Ties[0];
        Check(!w.IsRipe(t), "too soon"); w.PassDays(8); Check(w.IsRipe(t) && w.ActOf(t).Id == "2b", "ripe"); w.PassDays(World.YearDays * d.LateYears); Equal("late", w.ActOf(t).Id, "a lifetime later");
        w.Ties.Add(new KarmaThread { Story = "umbrella", Act = "2", Kind = ThreadKind.Debt, Day = 0, Gap = 6 }); Equal("2", w.ActOf(w.Ties[1]).Id, "she has no age");
        // Heaven counts them too.
        w.Ties.Clear(); int calm = w.BoltsToCome; w.Closed["fruit"] = ThreadKind.Grudge; Equal(calm + 1, w.BoltsToCome, "one grudge"); w.Closed["bag"] = w.Closed["face"] = ThreadKind.Grudge; Equal(calm + d.BoltsMost, w.BoltsToCome, "no more than that"); f.Press(GameAction.Ledger); Check(f.TalkLine.Contains(string.Format(f.T("ui.road.storm"), 3, d.BoltsMost)), "it is said"); f.Press(GameAction.Back);
        w.Closed["cups"] = w.Closed["kid"] = ThreadKind.Grace; Equal(2, w.GracesLeft, "two are thankful");
        // Another land, and they are gone.
        w.Closed.Clear(); MeetOn(f, "kid", "1"); Check(w.Road != null, "there"); w.RehearseStand(w.LandMap.Ground.Gates[Place.Landing]); f.World.WalkTo(Place.Landing); Check(w.Place == Place.Landing && w.Road == null, "left behind");
        for (int i = 0; i < 6000; i++) w.Tick(new PlayerInput { Move = new Vec2(i / 100 % 2 * 2 - 1, 0) }); Check(w.Road == null, "not in a village");
    }

    static void RoadStorm()
    {
        World w = AtVein(); w.Closed["cups"] = w.Closed["kid"] = ThreadKind.Grace; int bolts = 0, shielded = 0; w.BreakThrough(); Check(w.Storming, "a storm");
        for (int i = 0; i < 30000 && w.Storming; i++) { w.Tick(default); foreach (GameEvent e in w.Events) { if (e.Kind == EventKind.BoltStruck) bolts++; if (e.Kind == EventKind.GraceShielded) shielded++; } }
        Check(bolts > 0 && shielded == 1 && w.GracesLeft == 1, "one storm, one of them: " + bolts + " " + shielded + " " + w.GracesLeft);
    }

    static void RoadSaved() => WithStore(store =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v34.json"), store.MainPath, true); // written by the version before
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.AtPlain && w.DreamRuns == 1 && w.RoadCount == 0 && w.Ties.Count == 0 && w.Closed.Count == 0, "who was there");
        MeetOn(f, "sitter", "1"); Greet(f); Pick(f, "pass"); f.Press(GameAction.Back); MeetOn(f, "bag", "2t"); Greet(f); Pick(f, "lie"); f.Press(GameAction.Back); w.GreatHere.At = Vec2.Zero; Quiet4(f); w.GreatHere.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving"); string text = File.ReadAllText(store.MainPath);
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); w = f.World; Check(w.RoadCount == 2 && w.Ties.Count == 1 && w.Ties[0].Act == "2l" && w.Ties[0].Kind == ThreadKind.Debt && w.Closed["bag"] == ThreadKind.Grudge, "forgotten"); Equal(text, SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), "changed");
        void Bad(string from, string to, string what) { Check(text.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(text.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"act\": \"2l\"", "\"act\": \"9\"", "an act nobody wrote"); Bad("\"story\": \"sitter\"", "\"story\": \"bout\"", "nobody is tied to them"); Bad("\"graces\": 0", "\"graces\": 1", "more than were owed"); Bad("\"kind\": \"Debt\"", "\"kind\": \"Love\"", "no such thread");
    });

    static void RoadData()
    {
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"next\": \"2a\"", "\"next\": \"7\"", "leads nowhere"); Bad("\"foe\": \"road.mirror\"", "\"foe\": \"road.nobody\"", "nobody to fight"); Bad("\"firstMs\": 42000", "\"firstMs\": 42005", "half a tick"); Bad("\"play\": \"Chase\"", "\"play\": \"Dance\"", "no such thing"); Bad("\"afterStory\": \"cups\"", "\"afterStory\": \"plates\"", "after nothing"); Bad("\"look\": \"road.hermit\", \"x\": 0, \"y\": 0, \"pose\": \"sit\"", "\"look\": \"road.hermit\", \"x\": 0, \"y\": 0, \"pose\": \"fly\"", "nobody can");
        FolkCatalog folk = FolkCatalog.Parse(json.Replace("\"item\": \"charm.pebble\"", "\"item\": \"charm.dragon\""), tuning, Words()); Throws<DataException>(() => ItemCatalog.Parse(Data().Items, tuning, folk), "a thing nobody made");
        string drawn = File.ReadAllText(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")); foreach (string k in "mat bowl pebble sign parcel tea baskets baskets_empty baskets_last mound shrine umbrella mote".Split(' ')) Check(drawn.Contains("\"road_" + k + "\""), "not drawn: road_" + k);
        GameFlow f = OnRoad(); foreach (string k in new[] { "called", "struck", "cut", "elsewhere", "play.duel", "play.chase", "play.guard", "play.escort", "play.cups" }) Whole(f.T("ui.road." + k)); foreach (ThreadKind k in Enum.GetValues(typeof(ThreadKind))) { string x = k.ToString().ToLowerInvariant(); Whole(f.T("ui.road.kind." + x)); Whole(f.T("ui.road.closed." + x)); if (k != ThreadKind.None) Whole(f.T("ui.road.tied." + x)); }
    }
}
