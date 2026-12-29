using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static readonly string[] GreatIds = { "tiger", "serpent", "fox" };
    /// <summary>In the land of one of them, a few steps from where it sleeps, at an hour when it is there.</summary>
    static GameFlow Beast(Place land, string seed = "w1", float away = 9, string save = "no-such-folder/slot.json") { GameFlow f = Over(land, seed, save); f.Autopilot = Idle; Meet(f, away); return f; }
    /// <summary>For the tests of everything else in a land: whoever owns it is somewhere else for good.</summary>
    static void Tame(World w) { GreatState g = w.GreatHere; g.Phase = GreatPhase.Down; g.Day = w.Day; g.At = new Vec2(-50, -50); }
    static void Meet(GameFlow f, float away = 9) { World w = f.World; w.PlayerHp = w.MaxHp; w.RehearseQi(); w.RehearseGreat(away); Frames(f, 1); Check(w.FightsGreat && w.Shade == ShadePhase.Idle, "nobody is there in " + w.Place); }
    static void Step(GameFlow f, Func<World, PlayerInput> hands, Func<World, bool> until, int most = 3000) { World w = f.World; f.Autopilot = hands; for (int i = 0; i < most && !until(w); i++) f.Update(0.01); f.Autopilot = Idle; Check(until(w), "it never came to that: " + w.Shade + " " + w.GreatBlow?.Id + " " + w.ShadeHp); }
    /// <summary>Awake, with the wanted blow just begun, from the given distance.</summary>
    static void Begin(GameFlow f, string blow, float away) { World w = f.World; if (w.Shade == ShadePhase.Idle) w.WakeBeast(); w.PlayerHp = w.MaxHp; Vec2 at = OpenBeside(w, away); w.PlayerPos = at; w.RehearseBlow(blow); }
    static Vec2 OpenBeside(World w, float away) { for (int k = 0; k < 24; k++) { double a = k * Math.PI / 12; Vec2 at = w.ShadePos + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * away; if (at.X > 1 && at.Y > 1 && at.X < w.Floor.X - 1 && at.Y < w.Floor.Y - 1 && w.Columns.All(c => Geometry.DistancePointSegment(c.Position, w.ShadePos, at) > c.Radius + 0.6f)) return at; } throw new CheckFailed("nowhere open round " + w.ShadePos); }

    /// <summary>Somebody who has played a while. Slow is how many ms pass before they see what is coming; blind is how often, in a hundred, they do not see it at all. Wise ones use the ground.</summary>
    static Func<World, PlayerInput> Hunter(int seed, int slow, int blind, bool wise)
    {
        var r = new Random(seed); long seen = -1; bool misses = false;
        return w =>
        {
            Vec2 to = w.ShadePos - w.PlayerPos; float d = to.Length; Vec2 there = to.NormalizedOr(new Vec2(1, 0)), side = new Vec2(-there.Y, there.X);
            PlayerInput Move(Vec2 v, Command c = Command.None) => new PlayerInput { AimPoint = w.ShadePos, Move = v, Press = c };
            if (w.Shade == ShadePhase.Telegraph)
            {
                if (seen != w.ShadePhaseMs) { seen = w.ShadePhaseMs; misses = r.Next(100) < blind; }
                GreatBlow b = w.GreatBlow;
                if (!misses && w.ShadeElapsedMs >= slow)
                {
                    bool late = w.ShadeElapsedMs > b.TelegraphMs - 170;
                    if (b.Break > 0) return Move(d > 1.5f ? there : Vec2.Zero, d < 1.8f ? Command.Slash : Command.None);
                    if (b.Shape == GreatShape.Fan) return Move(there * -1, late && d < b.Range + 0.4f ? Command.Dash : Command.None);
                    if (b.Shape == GreatShape.Lane) return Move(side, late ? Command.Dash : Command.None);
                    Vec2 off = w.PlayerPos - w.ShadeAim; if (off.Length > b.Range + 0.4f) return Move(Vec2.Zero);
                    return Move(off.Length < 0.2f ? side : off.NormalizedOr(side), late ? Command.Dash : Command.None);
                }
            }
            if (w.GreatHidden) { if (w.GreatUnder) return Move(wise ? Dry(w) : side); return d < 1.9f ? Move(Vec2.Zero, Command.Slash) : Move(Vec2.Zero); }
            if (wise && w.AtCoast && !w.GreatStranded && w.DepthAt(w.PlayerPos) > 0) return Move(Dry(w));
            if (w.Images.Count > 0 && !wise && w.Images.Any(i => Vec2.Distance(i, w.PlayerPos) < d)) { Vec2 at = w.Images.OrderBy(i => Vec2.Distance(i, w.PlayerPos)).First(); return new PlayerInput { AimPoint = at, Move = Vec2.Distance(at, w.PlayerPos) > 1.4f ? (at - w.PlayerPos).NormalizedOr(side) : Vec2.Zero, Press = Vec2.Distance(at, w.PlayerPos) < 1.6f ? Command.Slash : Command.None }; }
            return Move(d > 1.5f ? there : Vec2.Zero, d < 1.9f ? Command.Slash : Command.None);
        };
    }
    static Vec2 Dry(World w) { Vec2 best = new Vec2(0, 1); float high = -9; for (int k = 0; k < 16; k++) { double a = k * Math.PI / 8; var v = new Vec2((float)Math.Cos(a), (float)Math.Sin(a)); float h = w.LandMap.Tide.HeightAt(w.PlayerPos + v * 2.5f); if (h > high) { high = h; best = v; } } return best; }

    static long TimeToDraw(string seed, Place land)
    {
        World w = Started(seed: seed).World; w.Place = land; w.VeinOf(land); w.HerbsOf(land); if (land == Place.Plain) Check(w.CampAt.X > 0, "camp");
        GC.Collect(); GC.WaitForPendingFinalizers();
        var clock = System.Diagnostics.Stopwatch.StartNew(); w.GreatMapOf(land); return clock.ElapsedMilliseconds;
    }

    static void GreatMaps()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); long worst = 0; float nearest = 999, farthest = 0;
        for (int n = 0; n < 60; n++)
        {
            World w = Started(seed: "map" + n).World;
            foreach (Place land in Wide)
            {
                w.Place = land; PlainMap g = w.LandMap; w.VeinOf(land); w.HerbsOf(land); if (land == Place.Plain) Check(w.CampAt.X > 0, "camp"); long before = clock.ElapsedMilliseconds; GreatMap m = w.GreatMapOf(land); long took = clock.ElapsedMilliseconds - before;
                // One slow reading may be the machine doing something else. The same map drawn again from nothing tells the two apart: a map that really is slow stays slow.
                for (int again = 0; again < 4 && took >= 700; again++) took = Math.Min(took, TimeToDraw("map" + n, land));
                worst = Math.Max(worst, took); string where = " on " + land + " in map" + n;
                Check(ReferenceEquals(m, w.GreatMapOf(land)), "drawn twice"); Check(m.Dens.Count == 3 && m.Traces.All(t => t.Count == 3), "too few" + where);
                Check(g.Ground.AllReached(m.Dens.Concat(m.Traces.SelectMany(t => t)).ToList(), w.Floor, tuning.PlayerRadius), "cannot be walked to" + where);
                Vec2 hub = g.Ground.Points[w.Land.Def.Hub];
                var things = g.Ground.Points.Values.Concat(g.Ground.Gates.Values).Concat(g.Ground.Nooks).Concat(w.VeinOf(land).Eyes).Concat(w.HerbsOf(land).Beds.Select(b => b.at)).Append(w.HerbsOf(land).Furnace).ToList(); if (land == Place.Plain) things.Add(w.CampAt);
                foreach (var t in m.Traces) { foreach (Vec2 at in t) { foreach (Vec2 p in things) Check(Vec2.Distance(p, at) > 1.4f, "two things in one place" + where); if (land == Place.Coast) Check(g.Tide.HeightAt(at) > w.Coast.LowWater, "under water at low tide" + where); } for (int i = 0; i < 2; i++) for (int k = i + 1; k < 3; k++) Check(Vec2.Distance(t[i], t[k]) > World.WildReach * 2, "two marks in one place" + where); }
                foreach (Vec2 den in m.Dens)
                {
                    nearest = Math.Min(nearest, Vec2.Distance(den, hub)); farthest = Math.Max(farthest, Vec2.Distance(den, hub));
                    Check(g.Ground.Solid.All(c => Vec2.Distance(c.Position, den) > c.Radius + 0.6f) && g.Lairs.All(l => Vec2.Distance(l.at, den) > 5) && things.All(p => Vec2.Distance(p, den) > 2.5f), "a bad den" + where);
                    if (land == Place.Coast) Check(g.Tide.HeightAt(den) < w.Coast.LowWater, "no water left in its pool" + where);
                }
            }
        }
        Check(nearest > 8, "it sleeps in the village: " + nearest); Check(worst < 700, "drawing takes " + worst + " ms"); Console.WriteLine("      (180 bản đồ, chỗ nằm cách làng " + nearest.ToString("0") + " tới " + farthest.ToString("0") + ", vẽ lâu nhất " + worst + " ms)");
        // It moves on, and in time through all three.
        World v = Started().World; v.Place = Place.Plain; var dens = new HashSet<Vec2>(); int moved = 0; Vec2 last = v.GreatDen(Place.Plain); for (int d = 0; d < 120; d++) { int left = v.GreatMovesIn; v.PassDays(1); Vec2 now = v.GreatDen(Place.Plain); if (!now.Equals(last)) { moved++; Equal(1, left, "it said it would stay"); } dens.Add(last = now); } Equal(3, dens.Count, "dens in use"); Check(moved > 6, "it never moves");
    }

    static void GreatTrail()
    {
        foreach (Place land in Wide)
        {
            GameFlow f = Over(land); World w = f.World; GreatDef d = w.Greats.Of(land); string teller = w.Land.Def.People.Find(v => v.Trade == d.TellerTrade).Id;
            if (land == Place.Town) At(f, TownHour.Day); Check(f.GreatMarks().Count() == 0 && (f.ErrandLine == null || !f.ErrandLine.Contains(f.T("ui.great.unknown." + d.Id))), "known before it is told"); Equal(-1, w.TracesRead(land), "nobody said anything");
            string said = Tell(f, teller, "talk.ask.great"); Whole(said); Check(said.StartsWith(f.T("talk." + d.TellerTrade + ".great")) && said.Contains(f.T("ui.dir." + w.DirectionTo(w.GreatTraces(land)[0]))), "says nothing of use: " + said); CloseBoard(f);
            Check(!Asks(f, teller, "talk.ask.great") && !Asks(f, teller, "talk.ask.great_again"), "asked twice"); Equal(1, f.GreatMarks().Count(), "marks");
            for (int i = 0; i < 3; i++)
            {
                Quiet(f); Vec2 at = w.GreatNext(land).Value; Equal(w.GreatTraces(land)[i], at, "next"); Check(f.ErrandLine.Contains(f.T("ui.dir." + w.DirectionTo(at))), "todo: " + f.ErrandLine); Whole(f.ErrandLine);
                Stand(f, at); Equal("trace." + i, w.WildThing, "at a mark on " + land); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Equal(i + 1, w.TracesRead(land), "read"); Whole(f.Message); Check(f.Message.StartsWith(f.T("ui.great." + d.Id + ".trace_" + i)) && f.Message.Contains(f.T("ui.dir." + w.DirectionTo(w.GreatNext(land).Value))), "what it says: " + f.Message);
            }
            Check(w.KnowsDen(land) && f.GreatMarks().Single().den, "still looking"); Equal(w.GreatDen(land), w.GreatNext(land).Value, "the den");
            if (land != Place.Plain) { if (land == Place.Town) At(f, TownHour.Day); else w.WaitTide(TidePhase.High); Frames(f, 1); Check(!w.GreatIsHome && f.ErrandLine.Contains(f.T(land == Place.Town ? "ui.great.todo_night" : "ui.great.todo_tide")), "when: " + f.ErrandLine); Stand(f, w.GreatDen(land) + new Vec2(0, 1)); Check(!w.FightsGreat, "there at the wrong hour"); Quiet(f); }
            int period = w.GreatMovesIn; w.PassDays(period); Quiet(f); if (land == Place.Town) At(f, TownHour.Day); Equal(-1, w.TracesRead(land), "a cold trail"); Check(f.GreatMarks().Count() == 0, "a mark that leads nowhere"); Whole(Tell(f, teller, "talk.ask.great_again")); CloseBoard(f); Equal(0, w.TracesRead(land), "a new one");
            // Whoever stumbles on the last mark first has still found the last mark.
            GameFlow g = Over(land); World x = g.World; Stand(g, x.GreatTraces(land)[2]); g.Press(GameAction.Interact); Check(x.KnowsDen(land), "the last mark is not enough");
        }
    }
    static bool Asks(GameFlow f, string who, string key) { Stand(f, f.World.PersonOf(who).Position + new Vec2(-0.5f, -0.6f)); f.Press(GameAction.Interact); bool yes = Offers(f, key); Check(f.TalkOptions.Count <= 6, "too many"); CloseBoard(f); return yes; }

    static void GreatMeeting()
    {
        foreach (Place land in Wide)
        {
            GameFlow f = Beast(land, away: 12); World w = f.World; string id = w.GreatHere.Def.Id; Equal(f.T("ui.great." + id + ".near"), f.Message, "nothing goes quiet"); Check(w.IsSafePoint, "already in it");
            // It warns, whoever steps back is let go, whoever stays is not.
            w.RehearseGreat(6); Step(f, Idle, x => f.Message == f.T("ui.great." + id + ".warns"), 100); Step(f, Idle, x => x.Shade != ShadePhase.Idle || true, 1); for (int i = 0; i < 100; i++) f.Update(0.01); Equal(ShadePhase.Idle, w.Shade, "no patience"); w.RehearseGreat(12); for (int i = 0; i < 400; i++) f.Update(0.01); Equal(ShadePhase.Idle, w.Shade, "comes after whoever stepped back");
            w.RehearseGreat(6); Step(f, Idle, x => x.Hunted, 400); Equal(f.T("ui.shade.beast." + id), f.Message, "it says nothing"); Whole(f.TrialLine); Check(w.KnowsGreat(id), "met and not known");
            // Running works, and it keeps its wounds.
            w.RehearseWound(w.Foe.Hp / 2); Frames(f, 1); int left = w.ShadeHp; w.PlayerPos = w.ShadePos + (w.Floor * 0.5f - w.ShadePos).NormalizedOr(new Vec2(1, 0)) * 16; Step(f, x => { x.PlayerHp = x.MaxHp; if (x.Hunted) x.PlayerPos = x.ShadePos + (x.Floor * 0.5f - x.ShadePos).NormalizedOr(new Vec2(1, 0)) * 16; return Idle(x); }, x => !x.Hunted, 2000); Equal(left, w.GreatOf(id).Hp, "it healed at once");
            w.PassDays(2); Check(w.GreatOf(id).Hp > left && w.GreatOf(id).Hp < w.GreatOf(id).Def.Foe.Hp, "two days of rest: " + w.GreatOf(id).Hp); Meet(f); Equal(w.GreatOf(id).Hp, w.ShadeHp, "what it has left");
            // Struck asleep, it costs it twice and holds it.
            int hp = w.ShadeHp; w.PlayerPos = OpenBeside(w, 1.2f); w.RehearseQi(); f.Autopilot = x => new PlayerInput { AimPoint = x.ShadePos, Press = Command.Slash }; for (int i = 0; i < 60 && w.ShadeHp == hp; i++) f.Update(0.01); f.Autopilot = Idle; Check(hp - w.ShadeHp >= 36 && w.FoeHeld && w.Hunted, "an ambush worth nothing: " + (hp - w.ShadeHp));
            // Whoever loses is found, as ever.
            int day = w.Day; Step(f, Idle, x => !x.Hunted, 6000); Check(w.Day > day && w.PlayerHp > 0 && w.PlayerAlive && !w.InTrial, "nobody came"); Whole(f.Message);
        }
        // The small ones wait their turn, and nobody is met twice at once.
        World p = Beast(Place.Plain).World; Check(p.NearLair == -1 && p.Foe.Id == "tiger", "two at once"); Check(!p.CanSettleGreat, "over before it began");
    }

    static void GreatBlows()
    {
        foreach (Place land in Wide)
        {
            GreatDef d = Started().World.Greats.Of(land);
            foreach (GreatBlow b in d.Blows)
            {
                bool under = b.Shape == GreatShape.Rise; float from = under ? 0.6f : b.Near > 0 ? b.Near + 1 : 1.3f;
                // Standing still is hit, and exactly for what it says.
                GameFlow f = Beast(land); World w = f.World; Begin(f, b.Id, from); int hp = w.PlayerHp; Step(f, Idle, x => x.Shade == ShadePhase.Recover, 300); Equal(hp - b.Damage, w.PlayerHp, b.Id + " on somebody who stands still");
                Check(b.TelegraphMs >= 450, b.Id + " gives nobody time");
                // Walking out of it, with a third of a second to notice. Fans are for the dash.
                f = Beast(land); w = f.World; Begin(f, b.Id, from); hp = w.PlayerHp; Func<World, PlayerInput> careful = Hunter(1, 300, 0, false); Step(f, x => { PlayerInput i = careful(x); if (b.Break > 0) i.Press = Command.None; if (b.Break > 0) i.Move = (x.PlayerPos - x.ShadePos).NormalizedOr(new Vec2(1, 0)); return i; }, x => x.Shade != ShadePhase.Telegraph, 300); Equal(hp, w.PlayerHp, b.Id + " cannot be got away from");
            }
        }
        // Enough blows and it does not finish.
        GameFlow g = Beast(Place.Plain); World v = g.World; Begin(g, "roar", 1.3f); int whole = v.PlayerHp; Step(g, Hunter(1, 100, 0, false), x => x.Shade == ShadePhase.Recover, 300); Check(v.PlayerHp == whole && v.FoeHeld && g.Message == g.T("ui.great.trick.broken"), "it roars on");
        // A lane ends at a stone.
        g = Beast(Place.Coast); v = g.World; if (v.Shade == ShadePhase.Idle) v.WakeBeast(); Column post = v.LandMap.Ground.Solid.First(c => c.Radius >= 0.3f && c.Position.X > 4 && c.Position.X < v.Floor.X - 4 && c.Position.Y > 4 && c.Position.Y < v.Floor.Y - 4); v.ShadePos = post.Position + new Vec2(-2, 0); v.PlayerPos = post.Position + new Vec2(1.6f, 0); v.RehearseBlow("jet"); whole = v.PlayerHp; Step(g, Idle, x => x.Shade == ShadePhase.Recover, 200); Equal(whole, v.PlayerHp, "through a stone");
    }

    static void GreatTricks()
    {
        // The one in the grass: gone from sight, betrayed by the grass, dazed when it is hit there.
        GameFlow f = Beast(Place.Plain); World w = f.World; w.WakeBeast(); w.PlayerPos = OpenBeside(w, 5); w.RehearseTrick(); int stirred = 0; Step(f, x => { stirred += x.GreatHidden ? 1 : 0; return Idle(x); }, x => x.GreatHidden, 60); Whole(f.TrialLine); Equal(f.T("ui.great.trick.hide"), f.Message, "said"); Step(f, Idle, x => x.Shade == ShadePhase.Telegraph, 400); Check(!w.GreatHidden && w.GreatBlow.Id == "leap", "how it comes out");
        f = Beast(Place.Plain); w = f.World; w.WakeBeast(); w.PlayerPos = OpenBeside(w, 5); w.RehearseTrick(); Step(f, Idle, x => x.GreatHidden, 60); int hp = w.ShadeHp; w.DamageShade(20); Check(!w.GreatHidden && w.FoeHeld && hp - w.ShadeHp == 30, "nothing for a good eye");
        // It jumps at where somebody was. With a tree in between, it meets the tree.
        f = Beast(Place.Plain); w = f.World; w.WakeBeast(); Column tree = w.LandMap.Ground.Solid.First(c => c.Radius >= 0.25f && c.Position.X > 5 && c.Position.X < w.Floor.X - 5 && c.Position.Y > 5 && c.Position.Y < w.Floor.Y - 5 && w.LandMap.Ground.Solid.All(o => ReferenceEquals(o, c) || Vec2.Distance(o.Position, c.Position) > 3.4f)); w.ShadePos = tree.Position + new Vec2(-2.5f, 0); w.PlayerPos = tree.Position + new Vec2(1.5f, 0); w.RehearseBlow("leap"); hp = w.PlayerHp; Step(f, Idle, x => x.Shade == ShadePhase.Recover, 200); Check(w.PlayerHp == hp && w.FoeHeld && f.Message == f.T("ui.great.trick.crash"), "it goes through trees"); Check(w.ShadePos.X < tree.Position.X, "it went through");

        // The one in the water: out of reach below, no farther than the water, and slow on sand.
        f = Beast(Place.Coast); w = f.World; w.WakeBeast(); Vec2 pool = w.GreatDen(Place.Coast); w.ShadePos = pool; w.PlayerPos = pool + new Vec2(0.4f, 0); if (w.DepthAt(w.PlayerPos) <= 0.02f) w.PlayerPos = pool; w.RehearseTrick(); Step(f, Idle, x => x.GreatUnder, 60); hp = w.ShadeHp; w.DamageShade(50); Equal(hp, w.ShadeHp, "hit under water"); Whole(f.TrialLine); Step(f, Idle, x => x.Shade == ShadePhase.Telegraph, 400); Check(w.GreatBlow.Id == "rise" && w.GreatUnder, "how it comes up"); Vec2 mark = w.ShadeAim; Step(f, Idle, x => x.Shade == ShadePhase.Recover, 200); Check(!w.GreatUnder && Vec2.Distance(w.ShadePos, mark) < 0.8f, "it came up somewhere else");
        w.ShadePos = DryPlace(w); w.PlayerPos = OpenBeside(w, 3); Step(f, x => { x.PlayerHp = x.MaxHp; return Idle(x); }, x => x.GreatStranded, 700); hp = w.ShadeHp; w.DamageShade(20); Equal(30, hp - w.ShadeHp, "out of the water"); Whole(f.TrialLine); w.RehearseTrick(); for (int i = 0; i < 40; i++) f.Update(0.01); Check(!w.GreatHidden, "dives into sand");

        // The one with the lamps: three of it, two of them smoke.
        f = Beast(Place.Town); w = f.World; w.WakeBeast(); w.PlayerPos = OpenBeside(w, 4); w.RehearseTrick(); Step(f, Idle, x => x.Images.Count == 2, 60); Whole(f.TrialLine); for (int i = 0; i < 60; i++) f.Update(0.01); w.PlayerHp = w.MaxHp;
        if (w.Images.Count > 0) { w.RehearseQi(); int qi = w.QiMilli, n = w.Images.Count; w.PlayerPos = w.ShadePos + (w.PlayerPos - w.ShadePos).NormalizedOr(new Vec2(1, 0)) * 1.3f; hp = w.ShadeHp; f.Autopilot = x => { Vec2 away = x.PlayerPos + (x.PlayerPos - x.ShadePos).NormalizedOr(new Vec2(1, 0)) * 1.2f; if (x.Images.Count == n) x.Images[0] = away; return new PlayerInput { AimPoint = away, Press = Command.Slash }; }; for (int i = 0; i < 40 && w.Images.Count == n; i++) f.Update(0.01); f.Autopilot = Idle; Check(w.Images.Count < n && w.ShadeHp == hp && w.QiMilli < qi, "smoke costs nothing: " + w.Images.Count + "/" + n + " " + (hp - w.ShadeHp) + " " + (qi - w.QiMilli) + " " + w.PlayerHp); }
        w.PlayerHp = w.MaxHp; f = Beast(Place.Town); w = f.World; w.WakeBeast(); w.PlayerPos = OpenBeside(w, 4); w.RehearseTrick(); Step(f, Idle, x => x.Images.Count == 2, 60); w.DamageShade(10); Check(w.Images.Count == 0 && w.FoeHeld && f.World.Hunted, "found out and it goes on");
        // Smoke hurts nobody, whatever it does.
        f = Beast(Place.Town); w = f.World; w.WakeBeast(); w.PlayerPos = OpenBeside(w, 6.5f); w.RehearseTrick(); Step(f, Idle, x => x.Images.Count == 2, 60); w.Images[0] = w.PlayerPos + new Vec2(1, 0); w.RehearseBlow("claw"); hp = w.PlayerHp; Step(f, Idle, x => x.Shade == ShadePhase.Recover, 100); Equal(hp, w.PlayerHp, "smoke with claws");
        // Next to a lit lamp there is only one of it, and at dawn there is none.
        f = Beast(Place.Town); w = f.World; w.WakeBeast(); int lantern = w.LandMap.Props.IndexOf("town_lantern"); Check(lantern >= 0, "no lamp in the whole town"); w.ShadePos = w.LandMap.Ground.Solid[lantern].Position + new Vec2(0, 1.2f); w.PlayerPos = OpenBeside(w, 4); w.RehearseTrick(); for (int i = 0; i < 40; i++) f.Update(0.01); Check(w.Images.Count == 0, "smoke in the light");
        w.PlayerHp = w.MaxHp; w.TownMs = 0; Step(f, x => { x.PlayerHp = x.MaxHp; return Idle(x); }, x => !x.Hunted, 800); Check(!w.FightsGreat, "a fox at noon"); Check(w.GreatHere.Phase == GreatPhase.Abroad, "gone for good");
        // The watch has other things to do while it is out there.
        f = Beast(Place.Town); w = f.World; w.WakeBeast(); Frames(f, 5); Check(w.Watch.Count == 0, "lanterns in the middle of it");
    }
    static Vec2 DryPlace(World w) { for (float y = 4; y < w.Floor.Y - 4; y++) for (float x = 4; x < w.Floor.X - 4; x++) { var at = new Vec2(x, y); if (w.DepthAt(at) < -0.15f && w.DepthAt(at) > -0.6f && Vec2.Distance(at, w.GreatDen(Place.Coast)) < 14 && w.Columns.All(c => Vec2.Distance(c.Position, at) > c.Radius + 1)) return at; } throw new CheckFailed("no dry place"); }

    static void GreatHunts()
    {
        int easy = 0; const int N = 12; var says = new List<string>();
        foreach (Place land in Wide)
        {
            string line = "      " + land + ":";
            for (int kind = 0; kind < 3; kind++) // clumsy, steady, knows its ways
            {
                int won = 0, hurt = 0; long ms = 0; var felled = new Dictionary<string, int>();
                for (int n = 0; n < N; n++)
                {
                    GameFlow f = Beast(land, "hunt" + n); World w = f.World; w.PlayerPos = OpenBeside(w, 4); w.WakeBeast(); long start = w.TimeMs; int before = w.PlayerHp, low = before;
                    f.Autopilot = Hunter(n, kind == 0 ? 330 : 220, kind == 0 ? 40 : 12, kind == 2); for (int i = 0; i < 18000 && w.Hunted; i++) { f.Update(0.01); if (w.Hunted) low = w.PlayerHp; } f.Autopilot = Idle;
                    Check(!w.Hunted, "for ever: " + land + " hunt" + n + " " + w.ShadeHp + " " + w.Shade + " " + Vec2.Distance(w.PlayerPos, w.ShadePos));
                    ms += w.TimeMs - start; hurt += before - low; if (w.GreatHere.Phase == GreatPhase.Down) { won++; Check(w.CanSettleGreat && f.Screen == GameScreen.Talk, "no question"); } else { string by = w.LastBlow ?? "?"; felled[by] = felled.TryGetValue(by, out int k) ? k + 1 : 1; }
                }
                line += " " + new[] { "vụng", "đều tay", "biết nết" }[kind] + " thắng " + won + "/" + N + ", " + ms / N / 1000 + " giây, mất " + hurt / N + " máu" + (felled.Count > 0 ? " (" + string.Join(" ", felled.Select(x => x.Key + " " + x.Value)) + ")" : "") + ";";
                Console.WriteLine(line); line = "       "; if (kind == 0) easy += won == N ? 1 : 0; if (kind == 2) Check(won >= N * 3 / 5, "too hard even for whoever knows it on " + land + ": " + won);
            }
        }
    }

    static void Fell(GameFlow f) { World w = f.World; if (w.Shade == ShadePhase.Idle) w.WakeBeast(); w.RehearseWound(1); w.PlayerHp = w.MaxHp; w.PlayerPos = OpenBeside(w, 1.1f); f.Autopilot = x => { x.PlayerHp = x.MaxHp; return new PlayerInput { AimPoint = x.ShadePos, Move = Vec2.Distance(x.ShadePos, x.PlayerPos) > 1.2f ? (x.ShadePos - x.PlayerPos).NormalizedOr(new Vec2(1, 0)) : Vec2.Zero, Press = Command.Slash }; }; for (int i = 0; i < 1500 && w.Hunted; i++) f.Update(0.01); f.Autopilot = Idle; Frames(f, 1); Equal(GreatPhase.Down, w.GreatHere.Phase, "it stands"); Equal(GameScreen.Talk, f.Screen, "no question"); Whole(f.TalkLine); Equal(3, f.TalkOptions.Count, "ways"); }
    static void GreatEnds()
    {
        foreach (Place land in Wide)
            foreach (bool slay in new[] { true, false })
            {
                GameFlow f = Beast(land); World w = f.World; GreatDef d = w.GreatHere.Def; w.QiMilli = 0; Fell(f); Check(!w.InTrial && w.NearLair < 0 && !w.ShadeHere, "still in it");
                // Later is an answer too, until the day is over.
                Choose(f, "ui.great.do_later"); CloseBoard(f); Frames(f, 60); Check(w.IsSafePoint && f.ErrandLine.Contains(f.T("ui.foe." + d.Id)) && f.GreatMarks().Count() == 1, "forgotten: " + f.ErrandLine); w.PlayerPos = w.GreatHere.At + new Vec2(0.4f, 0); Frames(f, 1); Equal("great", w.WildThing, "lying there"); Whole(f.InteractPrompt);
                w.PassDays(1); Check(w.GreatHere.Phase == GreatPhase.Abroad && w.GreatHere.Hp < d.Foe.Hp * 0.6f && w.GreatHere.Hp > d.Foe.Hp * 0.3f, "it lies there for ever: " + w.GreatHere.Hp);
                Meet(f); Fell(f); CloseBoard(f); Frames(f, 60); w.PlayerPos = w.GreatHere.At + new Vec2(0.4f, 0); Frames(f, 1); w.QiMilli = 0; int learned = w.Progress; f.Press(GameAction.Interact); Choose(f, "ui.great." + d.Id + (slay ? ".do_end" : ".do_spare")); Equal(f.T("ui.great." + d.Id + (slay ? ".ended" : ".spared")), f.TalkLine, "how it ended"); CloseBoard(f);
                Equal(slay ? GreatPhase.Slain : GreatPhase.Friend, w.GreatHere.Phase, "the end"); Check(w.Bag.Exists(i => i.Def.Id == d.PrizeId) == slay && w.Progress > learned == slay && w.QiMilli > 0 == slay, "what it leaves");
                w.SettleGreat(!slay); Equal(slay ? GreatPhase.Slain : GreatPhase.Friend, w.GreatHere.Phase, "twice"); Quiet(f); w.RehearseGreat(5); Frames(f, 3); Check(!w.FightsGreat && f.GreatMarks().Count() == 0 && w.GreatTraces(land).Count == 0, "still about"); w.PassDays(40); Equal(slay ? GreatPhase.Slain : GreatPhase.Friend, w.GreatHere.Phase, "it came back");
                Quiet(f); if (land == Place.Town) At(f, TownHour.Day); string teller = w.Land.Def.People.Find(v => v.Trade == d.TellerTrade).Id; int coins = w.Coins; Equal(f.T("talk.great." + d.Id + (slay ? "_slain" : "_friend")), Tell(f, teller, "talk.ask.great_over"), "the news"); CloseBoard(f); Equal(coins + (slay ? 18 : 12), w.Coins, "thanks"); Check(!Asks(f, teller, "talk.ask.great_over") && !Asks(f, teller, "talk.ask.great"), "paid twice");
                if (land == Place.Town) { At(f, TownHour.Night); if (w.Watch.Count > 0) { w.Watch[0].State = WatchState.Walk; Check(w.SightOf(w.Watch[0]) < w.Town.See == !slay, "how far they see"); } continue; }
                // The small ones: sooner back, or no longer anybody's enemy.
                int lair = Enumerable.Range(0, w.LandMap.Lairs.Count).First(i => !w.IsLairAsleep(i)); w.LairDays[lair] = w.Day; int days = 0; while (w.IsLairEmpty(lair)) { w.PassDays(1); days++; } Equal(slay ? w.Land.Def.LairDays / 2 : w.Land.Def.LairDays, days, "days until something lives there again on " + land);
                if (land == Place.Coast) w.TideMs = 0; w.PlayerHp = w.MaxHp; w.PlayerPos = w.LandMap.Lairs[lair].at + new Vec2(1.2f, 0); Frames(f, 30); Equal(slay, w.Hunted, "what the small ones make of it on " + land); if (!slay) { w.DamageShade(5); Check(w.Hunted, "lets itself be killed"); }
            }
        // The one who was pushed back into the water does not forget it.
        GameFlow g = Beast(Place.Coast); World v = g.World; float Wade() { v.WaitTide(TidePhase.High); Vec2 at = default; for (float x = 6; x < v.Floor.X - 6 && at.X == 0; x += 0.5f) for (float y = 6; y < v.Floor.Y - 6; y += 0.5f) { var p = new Vec2(x, y); if (v.DepthAt(p) > 0.05f && v.DepthAt(p) < 0.18f && v.DepthAt(p - new Vec2(0, 1.4f)) > 0.05f && v.DepthAt(p - new Vec2(0, 1.4f)) < 0.2f && v.Columns.All(c => Vec2.Distance(c.Position, p) > 3)) { at = p; break; } } Check(at.X > 0, "nowhere to wade"); v.PlayerPos = at; g.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos, Move = new Vec2(0, -1) }; for (int i = 0; i < 25; i++) g.Update(0.01); g.Autopilot = Idle; return Vec2.Distance(at, v.PlayerPos); }
        float slow = Wade(); Quiet(g); Meet(g); Fell(g); Choose(g, "ui.great.serpent.do_spare"); CloseBoard(g); Frames(g, 60); Check(Wade() > slow * 1.15f, "the water is as heavy as before");
    }

    static void GreatYears()
    {
        foreach (int years in new[] { 1, 10, 100 })
            foreach (string id in GreatIds)
            {
                GameFlow f = Inside("t0", Kind); World w = f.World; GreatState g = w.GreatOf(id); w.Hear("great_known." + id); ShutDoor(f, years, false); CloseBoard(f); Check(g.Phase == GreatPhase.Abroad && g.Hp == g.Def.Foe.Hp, "years do not heal");
                w.Slain[Place.Slope] = w.Day; w.Slain[Place.Forest] = w.Day; Go(f, Place.Slope); Go(f, Place.Plain); Visit(f, g.Def.Land); if (w.InTown) At(f, TownHour.Day);
                string teller = w.Land.Def.People.Find(v => v.Trade == g.Def.TellerTrade).Id; if (years == 100) Check(w.IsHeir(teller), "a hundred and fifty"); Whole(Tell(f, teller, "talk.ask.great_again")); CloseBoard(f); Meet(f); Fell(f); Choose(f, "ui.great." + id + ".do_spare"); CloseBoard(f); Frames(f, 60); Quiet(f); if (w.InTown) At(f, TownHour.Day); Whole(Tell(f, teller, "talk.ask.great_over")); CloseBoard(f);
            }
    }

    static void GreatWords()
    {
        GameFlow f = Started(); World w = f.World;
        foreach (string id in GreatIds)
        {
            foreach (string k in new[] { "near", "warns", "trace_0", "trace_1", "trace_2", "down", "choice", "do_end", "do_spare", "ended", "spared" }) Whole(f.T("ui.great." + id + "." + k));
            foreach (string k in new[] { "", ".hint", ".gone" }) Whole(f.T("ui.foe." + id + k)); foreach (string k in new[] { "talk.heir.great_" + id, "talk.great." + id + "_slain", "talk.great." + id + "_friend", "ui.great.unknown." + id, "ui.shade.beast." + id }) Whole(f.T(k));
            GreatDef d = w.Greats.Find(id); Whole(f.T("talk." + d.TellerTrade + ".great")); Whole(f.T("item." + d.PrizeId)); Whole(f.T("item." + d.PrizeId + ".story")); Check(w.Goods.Find(d.PrizeId).Price == 0, "for sale");
        }
        foreach (string k in new[] { "hide", "dive", "images", "strand", "crash", "caught", "found", "image", "faded", "broken" }) Whole(f.T("ui.great.trick." + k)); foreach (string k in new[] { "ui.foe.tiger.hint_hidden", "ui.foe.serpent.hint_hidden", "ui.foe.serpent.hint_strand", "ui.foe.fox.hint_images", "ui.prompt.great", "ui.prompt.trace", "ui.great.mark_trace", "ui.great.mark_den" }) Whole(f.T(k));
        var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        var want = GreatIds.SelectMany(id => new[] { "foe_" + id, "foe_" + id + "_1", "foe_" + id + "_wind", "foe_" + id + "_hit", "foe_" + id + "_down", "trace_" + id + "_0", "trace_" + id + "_1", "trace_" + id + "_2", w.Goods.Find(w.Greats.Find(id).PrizeId).Icon }).Concat(new[] { "foe_fox_image", "great_ripple", "great_rustle", "great_flame" }).Where(n => !drawn.Contains(n)).ToList(); Check(want.Count == 0, "not drawn: " + string.Join(", ", want));
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"land\": \"Plain\", \"trick\": \"Hide\"", "\"land\": \"Cave\", \"trick\": \"Hide\"", "a tiger in a cave"); Bad("\"land\": \"Plain\", \"trick\": \"Hide\"", "\"land\": \"Plain\", \"trick\": \"Dive\"", "dives into a field"); Bad("\"land\": \"Town\", \"trick\": \"Images\"", "\"land\": \"Plain\", \"trick\": \"Images\"", "two in one land"); Bad("\"teller\": \"noodle\"", "\"teller\": \"king\"", "nobody tells"); Bad("\"warnMs\": 1800", "\"warnMs\": 1805", "half a tick"); Bad("\"shape\": \"Lane\"", "\"shape\": \"Ring\"", "a ring with a width"); Bad("\"shape\": \"Rise\"", "\"shape\": \"Ring\"", "nothing to come up with"); Bad("\"leashGap\": 14", "\"leashGap\": 12", "gives up before it is met"); Bad("\"id\": \"leap\"", "\"id\": \"swipe\"", "two of one name");
        Throws<DataException>(() => ItemCatalog.Parse(Data().Items.Replace("\"id\": \"belt.serpent\"", "\"id\": \"belt.snake\""), tuning, Folk()), "a prize that is nothing");
    }

    static void GreatSaved() => WithStore(store =>
    {
        // Written by the version before the three, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v21.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World;
        Check(w.AtCoast && w.Day == 1 && w.Coins == 37 && w.ExploreCount == 26 && w.LandMap.Ground.Solid.Count == 134 && w.CratesHeld == 1 && w.HaulRun == 0 && Vec2.Distance(w.PlayerPos, new Vec2(14.375f, 46.669f)) < 0.01f, "the old save lost something: " + w.Place + " " + w.Day + " " + w.Coins + " " + w.ExploreCount + " " + w.PlayerPos);
        foreach (string id in GreatIds) Check(w.GreatOf(id).Phase == GreatPhase.Abroad && w.GreatOf(id).Hp == w.GreatOf(id).Def.Foe.Hp && !w.KnowsGreat(id), "somebody was there before"); Frames(f, 2);
        void Again(string where) { CloseBoard(f); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where + ": " + f.Message); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        Quiet(f); Stand(f, w.GreatTraces(Place.Coast)[0]); f.Press(GameAction.Interact); Vec2 next = w.GreatNext(Place.Coast).Value; Again("on the trail"); Check(w.TracesRead(Place.Coast) == 1 && w.GreatNext(Place.Coast).Value.Equals(next), "the trail after loading");
        Quiet(f); Meet(f); w.WakeBeast(); w.RehearseWound(300); f.Update(0.01); f.Press(GameAction.Save); Check(f.Message != f.T("ui.save.done"), "saved in the middle of it"); Fell(f); Choose(f, "ui.great.do_later"); CloseBoard(f); Frames(f, 60); Vec2 at = w.GreatHere.At; Again("with it lying there"); Check(w.GreatHere.Phase == GreatPhase.Down && Vec2.Distance(w.GreatHere.At, at) < 0.01f, "where it lies");
        string json = File.ReadAllText(store.MainPath); void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"phase\": \"Down\"", "\"phase\": \"Asleep\"", "an unknown state"); Bad("\"serpent\": {", "\"worm\": {", "an unknown beast");
        w.PlayerPos = w.GreatHere.At + new Vec2(0.4f, 0); Frames(f, 1); f.Press(GameAction.Interact); Choose(f, "ui.great.serpent.do_end"); CloseBoard(f); Again("after it ended"); Check(w.GreatHere.Phase == GreatPhase.Slain && w.Bag.Exists(i => i.Def.Id == "belt.serpent"), "after loading");
    });
}
