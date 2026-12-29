using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

/// <summary>The fourth realm: out of the body and back, those who are lost, what comes for an empty body, and the third storm.</summary>
static partial class CoreTests
{
    static GameFlow Soulful(Place land = Place.Plain, string seed = "w1", string save = "no-such-folder/slot.json") { GameFlow f = Over(land, seed, save); f.World.RehearseSoul(); Hold(f); Frames(f, 1); return f; }
    /// <summary>Nothing but the soul's own business: no beasts, no tide, no watch.</summary>
    static void Hold(GameFlow f) { World w = f.World; Tame(w); if (w.AtPlain) Calm(w); else if (w.AtCoast) StillSea(w); else { w.TownMs = MsOf(w, TownHour.Dusk); w.Watch.Clear(); } }
    static Vec2 Clear(World w, Vec2 at) { for (int r = 0; r < 40; r++) for (int k = 0; k < 16; k++) { double a = k * Math.PI / 8; Vec2 p = at + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (r * 0.4f); if (p.X < 1.5f || p.Y < 1.5f || p.X > w.Floor.X - 1.5f || p.Y > w.Floor.Y - 1.5f) continue; if (!w.LandMap.Ground.Solid.Exists(c => Vec2.Distance(c.Position, p) < c.Radius + 0.5f) && !w.IsSunk(p)) return p; } throw new CheckFailed("no room at " + at.X + "," + at.Y); }
    static void Leave(GameFlow f, Vec2 at) { World w = f.World; if (w.SoulOut) { w.CallSoulHome(); f.Autopilot = Idle; Frames(f, 180); CloseBoard(f); } Hold(f); Stand(f, Clear(w, at)); w.PlayerHp = w.MaxHp; w.SoulMilli = w.SoulMost * 1000; f.Press(GameAction.Soul); Equal(SoulPhase.Out, w.Soul, "did not leave: " + w.WhyNotLeave); Frames(f, 1); Whole(f.Message); }
    static PlayerInput SoulGo(World w, Vec2 to, float near = 0.3f, bool strike = false) => new PlayerInput { AimPoint = to, Move = Vec2.Distance(w.SoulPos, to) > near ? (to - w.SoulPos).NormalizedOr(Vec2.Zero) : Vec2.Zero, Press = strike ? Command.Slash : Command.None };
    static Vec2 LoneSpot(World w) { for (int i = 0; i < 400; i++) { var p = new Vec2(8 + i * 7 % (int)(w.Floor.X - 16), 6 + i * 11 % (int)(w.Floor.Y - 12)); if (w.WildFolk.TrueForAll(v => !w.IsHere(v) || Vec2.Distance(v.Position, p) > 7) && Vec2.Distance(p, w.CampAt) > 6) return Clear(w, p); } throw new CheckFailed("crowded"); }

    /// <summary>Somebody who looks after their body first, then the one they came for. Slow: how long before they see a thing.</summary>
    static Func<World, PlayerInput> SoulHands(string id, int slowMs = 300) => w =>
    {
        if (w.Soul != SoulPhase.Out) return Idle(w);
        Wraith g = w.Wraiths.Where(x => !x.Leaving && Vec2.Distance(x.Position, w.PlayerPos) < 5).OrderBy(x => Vec2.Distance(x.Position, w.PlayerPos)).FirstOrDefault();
        if (g != null) return SoulGo(w, g.Position, 1.2f, Vec2.Distance(g.Position, w.SoulPos) < 2.2f);
        LostSoul l = w.Lost.Find(x => x.Def.Id == id);
        if (l == null) return Idle(w);
        if (l.Def.Kind == LostKind.Lead && l.Following)
        {
            Crow c = w.Crows.Where(x => (x.Aiming || x.Diving) && w.TimeMs - x.PhaseMs >= (x.Aiming ? slowMs : 0)).OrderBy(x => Vec2.Distance(x.Position, w.SoulPos)).FirstOrDefault();
            if (c != null && Vec2.Distance(c.Position, l.Position) < 7) return SoulGo(w, c.Position, 1.4f, Vec2.Distance(c.Position, w.SoulPos) < 2.3f);
            Vec2 home = w.LandMap.Ground.Points[l.Def.Home];
            return Vec2.Distance(w.SoulPos, l.Position) > 3 ? SoulGo(w, l.Position) : SoulGo(w, l.Position + (home - l.Position).NormalizedOr(Vec2.Zero) * 2.4f);
        }
        if (l.Def.Kind == LostKind.Hide && Vec2.Distance(w.SoulPos, l.Position) < w.Souls.ChildSees + 1 && (w.ChildLooks || w.ChildLooksIn < slowMs / 2)) return new PlayerInput { AimPoint = l.Position };
        return SoulGo(w, l.Position);
    };
    static bool Rescue(GameFlow f, string id, Func<World, PlayerInput> hands, out double seconds, out int left)
    {
        World w = f.World; LostDef d = w.Souls.Lost.Find(x => x.Id == id); Visit(f, d.Land);
        Vec2 at = w.SpotsOf(d)[0] + new Vec2(w.SpotsOf(d)[0].X > w.Floor.X / 2 ? -12 : 12, 0); if (d.Home != null) at = (w.SpotsOf(d)[0] + w.LandMap.Ground.Points[d.Home]) * 0.5f;
        Leave(f, at); long from = w.TimeMs; f.Autopilot = hands; left = 0;
        for (int i = 0; i < 12000 && w.Soul == SoulPhase.Out && !w.IsHelped(d); i++) { f.Update(0.01); left = w.SoulMilli / 1000; }
        seconds = (w.TimeMs - from) / 1000.0; f.Autopilot = Idle; if (f.Screen == GameScreen.Talk) { Whole(f.TalkLine); CloseBoard(f); }
        return w.IsHelped(d);
    }

    static void SoulWalks() => WithStore(store =>
    {
        GameFlow f = Over(Place.Plain, "w1", store.MainPath); World w = f.World; Tame(w);
        f.Press(GameAction.Soul); Check(!w.SoulOut, "a soul at the first realm"); Equal(f.T("ui.soul.no_realm"), f.Message, "why not");
        w.RehearseSoul(); Check(w.HasSoulArt && w.SoulMost >= 100 && w.SoulMilli == w.SoulMost * 1000, "nothing to walk with");
        Vec2 at = LoneSpot(w); Leave(f, at); Vec2 body = w.PlayerPos; Equal(f.T("ui.soul.first"), f.Message, "the first time"); Whole(f.TrialLine);
        // Trees do not stop it, the cord does, and the body stays.
        var tree = w.LandMap.Ground.Solid.OrderBy(c => Vec2.Distance(c.Position, body)).First();
        f.Autopilot = x => SoulGo(x, tree.Position, 0.05f); Frames(f, 240); Check(Vec2.Distance(w.SoulPos, tree.Position) < 0.4f, "a tree stopped it");
        Check(Vec2.Distance(w.PlayerPos, body) < 0.01f && w.Action == PlayerAction.None, "the body went along");
        f.Press(GameAction.Inventory); Equal(GameScreen.Play, f.Screen, "a soul opened a bag"); f.Press(GameAction.Map); Equal(GameScreen.Map, f.Screen, "the map"); Check(f.SoulMarks().Any(m => m.name == f.T("ui.soul.body")), "no body on the map"); f.Press(GameAction.Back);
        w.GreatHere.At = Vec2.Zero; f.Press(GameAction.Save); Check(f.Message != f.T("ui.save.done"), "saved outside the body");
        w.Wraiths.Clear(); f.Autopilot = x => { x.Wraiths.Clear(); return SoulGo(x, body + new Vec2(body.X > w.Floor.X / 2 ? -80 : 80, 0)); }; Frames(f, 420); Check(Vec2.Distance(w.SoulPos, body) <= w.Souls.Cord + 0.01f, "past the end of the cord");
        // It wears out, faster far away, and mends at home.
        f.Autopilot = x => { x.Wraiths.Clear(); return Idle(x); }; int milli = w.SoulMilli; Frames(f, 120); int far = milli - w.SoulMilli; f.Autopilot = x => { x.Wraiths.Clear(); return SoulGo(x, body); }; Frames(f, 360); milli = w.SoulMilli; Frames(f, 120); int near = milli - w.SoulMilli;
        if (Vec2.Distance(w.SoulPos, body) < 5) Check(far > near && near > 0, "distance costs nothing: " + far + " and " + near);
        f.Press(GameAction.Soul); Equal(SoulPhase.Homing, w.Soul, "called"); f.Autopilot = Idle; Frames(f, 120); Check(!w.SoulOut, "never came home"); milli = w.SoulMilli; Frames(f, 120); Check(w.SoulMilli > milli, "it does not mend");
        // Used up: thrown back with less of everything.
        Leave(f, at); w.SoulMilli = 400; Frames(f, 60); Check(!w.SoulOut && w.SoulMilli < 5000 && w.PlayerHp < w.MaxHp && w.PlayerHp > 0, "spent"); Equal(f.T("ui.soul.back_spent"), f.Message, "spent, in words"); f.Press(GameAction.Soul); Equal(f.T("ui.soul.no_weak"), f.Message, "too weak");
        // Not on the landing.
        Calm(w); Go(f, Place.Landing); w.SoulMilli = w.SoulMost * 1000; f.Press(GameAction.Soul); Check(!w.SoulOut, "out on the landing"); Equal(f.T("ui.soul.no_where"), f.Message, "where");
    });

    static void SoulEmptyBody()
    {
        GameFlow f = Soulful(); World w = f.World; w.Coins = 12; Vec2 at = LoneSpot(w);
        Func<World, PlayerInput> away = x => SoulGo(x, x.PlayerPos + new Vec2(x.PlayerPos.X > x.Floor.X / 2 ? -9 : 9, 0));
        // Nobody minds it: something wants it, and gets a day.
        Leave(f, at); int day = w.Day; f.Autopilot = away; for (int i = 0; i < 6000 && w.SoulOut; i++) { f.Update(0.01); if (w.SoulOut) Whole(f.TrialLine); }
        Check(!w.SoulOut && w.Day == day + 1 && w.Coins == 7, "nobody took it"); Equal(GameScreen.Talk, f.Screen, "and nothing was said"); Whole(f.TalkLine); CloseBoard(f); Check(!w.LandMap.Ground.Solid.Exists(c => Vec2.Distance(c.Position, w.PlayerPos) < c.Radius), "left inside a tree");
        // Two cuts and it goes. A cut from the other side of a wall counts too.
        Leave(f, at); f.Autopilot = SoulHands("nobody"); int cut = 0; day = w.Day; for (int i = 0; i < 4500 && w.SoulOut; i++) { f.Update(0.01); cut += w.Events.Count(e => e.Kind == EventKind.WraithCut && e.Amount == 0); } Check(cut >= 2 && w.Day == day, "could not defend it: " + cut); 
        // Incense keeps them off for a while, somebody living for as long as they stand there.
        Calm(w); Out2(f, Place.Plain); Hold(f); w.Coins = 40; string who = Out(w, "peddler"); if (w.PersonOf(who) != null && w.WildFolk.Exists(v => v.Def.Id == who && w.IsHere(v))) { Whole(Tell(f, who, null)); CloseBoard(f); }
        for (int i = 0; i < 8; i++) w.BuyIncense(); Check(w.Incense == Math.Min(w.Souls.IncenseMost, 10) && w.Coins == 40 - w.Incense * w.Souls.IncenseCoins, "incense: " + w.Incense);
        int sticks = w.Incense; Leave(f, at); Check(w.Incense == sticks - 1 && w.Incensed, "not lit"); f.Autopilot = away; Frames(f, 60 * 30); Check(w.SoulOut && w.Wraiths.Count == 0, "came through the smoke"); f.Press(GameAction.Soul); Frames(f, 120);
        Hold(f); Frames(f, 2); Villager v0 = w.WildFolk.Find(v => v.Def.Trade == "dikekeeper" && w.IsHere(v)); Leave(f, v0.Position + new Vec2(0.4f, -0.8f)); Check(w.BodyGuarded && w.Incense == sticks - 1, "burnt for nothing"); f.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos, Move = Vec2.Zero }; Frames(f, 60 * 30); Check(w.Wraiths.Count == 0 && w.SoulOut, "came past the living");
    }

    static void SoulLost()
    {
        var seen = new HashSet<string>(); var time = new Dictionary<LostKind, List<double>>(); var least = new Dictionary<LostKind, int>(); int tries = 0, done = 0;
        foreach (string seed in new[] { "w1", "w2", "w3", "w4", "w5", "w6" })
        {
            GameFlow f = Soulful(Place.Plain, seed); World w = f.World;
            foreach (LostDef l in w.Souls.Lost)
            {
                bool ok = false; for (int t = 0; t < 3 && !ok; t++)
                {
                    tries++; ok = Rescue(f, l.Id, SoulHands(l.Id), out double sec, out int left); if (!ok) continue;
                    done++; if (!time.TryGetValue(l.Kind, out List<double> all)) { time[l.Kind] = all = new List<double>(); least[l.Kind] = 999; } all.Add(sec); least[l.Kind] = Math.Min(least[l.Kind], left);
                }
                Check(ok, seed + ": " + l.Id + " is still lost");
            }
            Check(w.SoulsHelped == 9 && w.Bag.Exists(i => i.Def.Id == World.NineCloth), "all nine and nothing to show"); Check(Wide.All(w.IsQuiet), "still restless"); seen.Add(string.Join(";", w.Souls.Lost.Select(l => (int)w.SpotsOf(l)[0].X)));
        }
        Equal(6, seen.Count, "every world loses people in the same place");
        Console.WriteLine("      (" + tries + " lần xuất hồn, đưa về được " + done + "; " + string.Join(", ", time.Select(p => p.Key + " trung bình " + p.Value.Average().ToString("0") + " s, lâu nhất " + p.Value.Max().ToString("0") + " s, hồn lực còn ít nhất " + least[p.Key])) + ")");
        // Whoever does not mind the rules gets nowhere: runs while the child looks, never cuts a crow.
        GameFlow g = Soulful(); LostDef child = g.World.Souls.Lost.Find(l => l.Kind == LostKind.Hide && l.Land == Place.Plain), led = g.World.Souls.Lost.Find(l => l.Kind == LostKind.Lead && l.Land == Place.Plain);
        Check(!Rescue(g, child.Id, x => x.Lost.Find(l => l.Def == child) is LostSoul c && x.Wraiths.Count(e => { e.Leaving = true; return false; }) == 0 ? SoulGo(x, c.Position) : Idle(x), out _, out _), "ran straight up to the child"); Equal(GameScreen.Play, g.Screen, "open");
        g = Soulful(); int fled = 0; World u = g.World; led = u.Souls.Lost.Find(l => l.Id == led.Id); Leave(g, (u.SpotsOf(led)[0] + u.LandMap.Ground.Points[led.Home]) * 0.5f);
        g.Autopilot = x => { x.Wraiths.Clear(); LostSoul l = x.Lost.Find(y => y.Def == led); if (l == null) return Idle(x); return !l.Following || Vec2.Distance(x.SoulPos, l.Position) > 3 ? SoulGo(x, l.Position) : SoulGo(x, l.Position + (x.LandMap.Ground.Points[led.Home] - l.Position).NormalizedOr(Vec2.Zero) * 2.4f); };
        int pecks = 0; for (int i = 0; i < 9000 && u.SoulOut && !u.IsHelped(led); i++) { g.Update(0.01); pecks += u.Events.Count(e => e.Kind == EventKind.LostPecked); fled += u.Events.Count(e => e.Kind == EventKind.LostFled); } Check(pecks >= 2, "the crows did nothing: " + pecks);
        Console.WriteLine("      (dắt mà không chém quạ: bị mổ " + pecks + " lần, bỏ chạy " + fled + " lần, về được: " + u.IsHelped(led) + ")");
    }

    static void SoulSpots()
    {
        double worst = 0; var watch = new System.Diagnostics.Stopwatch();
        for (int s = 0; s < 12; s++)
        {
            GameFlow f = Over(Place.Plain, "m" + s); World w = f.World; string before = SaveCodec.Write(new GameSession { World = w });
            watch.Restart(); foreach (LostDef l in w.Souls.Lost) w.SpotsOf(l); worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds);
            foreach (LostDef l in w.Souls.Lost) { List<Vec2> at = w.SpotsOf(l); Equal(l.Kind == LostKind.Lead ? 1 : l.Kind == LostKind.Echo ? 6 : 4, at.Count, "places"); foreach (Vec2 p in at) Check(Vec2.Distance(p, at[0]) < w.Souls.Cord && p.X > 1 && p.Y > 1, l.Id + " out of reach"); }
            var again = Over(Place.Plain, "m" + s).World; foreach (LostDef l in again.Souls.Lost.AsEnumerable().Reverse()) if (l.Land == Place.Plain) break; foreach (LostDef l in again.Souls.Lost) Check(Vec2.Distance(again.SpotsOf(l)[0], w.SpotsOf(l)[0]) < 0.001f, "moved");
            Equal(before, SaveCodec.Write(new GameSession { World = w }), "looking for them changed the world");
        }
        Console.WriteLine("      (tìm chỗ cho chín người lâu nhất " + worst.ToString("0") + " ms)");
    }

    /// <summary>Hangs beside one of the living until it has heard what there is.</summary>
    static string Overhear(GameFlow f, string trade)
    {
        World w = f.World; Villager v = w.WildFolk.Find(x => x.Def.Trade == trade && w.IsHere(x)); if (v == null) return null;
        Leave(f, v.Position + new Vec2(0.4f, -0.8f)); string heard = null; f.Autopilot = x => { x.Wraiths.Clear(); Villager y = x.WildFolk.Find(z => z.Def.Trade == trade); return y == null ? Idle(x) : SoulGo(x, y.Position, 0.1f); };
        for (int i = 0; i < 500 && heard == null; i++) { f.Update(0.01); heard = w.Events.Where(e => e.Kind == EventKind.MindHeard && e.Tag.EndsWith("." + trade)).Select(e => e.Tag).FirstOrDefault(); }
        if (heard != null) Whole(f.Message); f.Autopilot = Idle; if (w.SoulOut) f.Press(GameAction.Soul); Frames(f, 120); return heard;
    }

    static void SoulMinds()
    {
        GameFlow f = Soulful(); World w = f.World; var seen = new HashSet<string>();
        foreach (Place land in Wide) { Visit(f, land); foreach (string t in World.MindTrades) { if (w.InTown) { w.TownMs = MsOf(w, t == "fence" ? TownHour.Night : TownHour.Dusk); w.Watch.Clear(); } Frames(f, 1); if (!seen.Contains(t) && Overhear(f, t) is string h) { Equal("mind." + t, h, "first what they think"); seen.Add(t); } } }
        Check(seen.Count >= World.MindTrades.Length - 2, "never heard: " + string.Join(", ", World.MindTrades.Where(t => !seen.Contains(t)))); Equal(0, w.KnotsSeen, "seen before knowing what to look for");
        w.Hear("soul.home.plain.water"); foreach (Place land in Wide) { Visit(f, land); foreach (string t in SoulDef.KnotTrades) if (!w.Heard.Contains("knot." + t) && Overhear(f, t) is string h) Equal("knot." + t, h, "then what is tied to them"); }
        Equal(3, w.KnotsSeen, "threads"); foreach (Place land in Wide) { Visit(f, land); foreach (string t in SoulDef.KnotTrades) { Villager v = w.WildFolk.Find(x => x.Def.Trade == t && w.IsHere(x)); if (v == null) continue; Hold(f); Frames(f, 2); Whole(Tell(f, v.Def.Id, "talk.ask.knot")); CloseBoard(f); } }
        // Then the camp, with the child nobody else sees.
        Visit(f, Place.Plain); Hold(f); w.Hear("camp_found"); Check(!w.BorrowerComes, "too early"); Leave(f, w.CampAt + new Vec2(-3, -1)); f.Autopilot = x => { x.Wraiths.Clear(); return SoulGo(x, x.CampAt + new Vec2(-0.9f, 0.9f), 0.1f); }; Frames(f, 240); Check(w.Heard.Contains("crate_child") && w.BorrowerComes, "nobody in the crate"); if (f.Screen == GameScreen.Talk) { Whole(f.TalkLine); CloseBoard(f); }
    }

    static Func<World, PlayerInput> AgainstIt(int slowMs) => w =>
    {
        if (w.Soul != SoulPhase.Out) return Idle(w);
        Vec2 to = w.SoulPos - w.PlayerPos; float gap = to.Length; Vec2 off = to.NormalizedOr(new Vec2(1, 0));
        PlayerInput Run(Vec2 dir, bool dash) => new PlayerInput { AimPoint = w.SoulPos + dir, Move = dir, Press = dash ? Command.Dash : Command.None };
        switch (w.Borrower)
        {
            case BorrowerState.Winding:
                if (w.BorrowerMs < slowMs) return Idle(w);
                if (w.BorrowerBlow == BorrowerBlow.Leap) { var side = new Vec2(-w.BorrowerDir.Y, w.BorrowerDir.X); return Run(side, w.BorrowerMs > w.BorrowerWind - 120); }
                return gap > 3.4f ? Idle(w) : Run(off, w.BorrowerMs > w.BorrowerWind - 120);
            case BorrowerState.Leaping: return Run(new Vec2(-w.BorrowerDir.Y, w.BorrowerDir.X), false);
            case BorrowerState.Open: return w.BorrowerMs < slowMs ? Idle(w) : SoulGo(w, w.PlayerPos, 1.4f, gap < 2.4f);
            case BorrowerState.Stalking: return Idle(w);
            default: return SoulGo(w, w.PlayerPos, 2);
        }
    };
    static bool FaceIt(GameFlow f, Func<World, PlayerInput> hands, out double sec)
    {
        World w = f.World; w.RehearseBorrower(); Leave(f, w.CampAt + new Vec2(w.CampAt.X > w.Floor.X / 2 ? -12 : 12, 0));
        f.Autopilot = x => SoulGo(x, x.PlayerPos + new Vec2(0, x.PlayerPos.Y > 10 ? -6 : 6)); for (int i = 0; i < 3000 && w.Borrower == BorrowerState.None; i++) f.Update(0.01); Equal(BorrowerState.Walking, w.Borrower, "it did not stand up"); Whole(f.Message); Whole(f.TrialLine); f.Press(GameAction.Soul); Check(w.SoulOut && w.Borrower != BorrowerState.None, "went home past it");
        long from = w.TimeMs; f.Autopilot = hands; for (int i = 0; i < 12000 && w.Soul == SoulPhase.Out && w.Borrower != BorrowerState.Kneeling; i++) f.Update(0.01); sec = (w.TimeMs - from) / 1000.0; f.Autopilot = Idle; return w.Borrower == BorrowerState.Kneeling;
    }

    static void SoulBorrower()
    {
        foreach (int slow in new[] { 200, 350, 500 })
        {
            int won = 0, soul = 0; double time = 0;
            for (int s = 1; s <= 5; s++) { GameFlow f = Soulful(Place.Plain, "w" + s); World w = f.World; if (FaceIt(f, AgainstIt(slow), out double t)) { won++; soul += w.SoulMilli / 1000; time += t; } else CloseBoard(f); }
            Console.WriteLine("      (chậm " + slow + " ms: thắng " + won + "/5, " + (won == 0 ? "" : (time / won).ToString("0") + " s, còn " + soul / won + " hồn lực") + ")"); if (slow <= 350) Check(won >= 4, "too hard for quick hands: " + won);
        }
        GameFlow g = Soulful(); World v = g.World; v.Coins = 9; int day = v.Day; Check(!FaceIt(g, x => SoulGo(x, x.PlayerPos, 0.2f, true), out double lost) && v.Day == day + 1 && v.Heard.Contains("borrower_met") && v.BorrowEnd == null, "standing in every blow wins"); Equal(GameScreen.Talk, g.Screen, "nothing said"); Whole(g.TalkLine); CloseBoard(g);
        foreach (string how in new[] { "lent", "called", "sewn" })
        {
            GameFlow f = Soulful(); World w = f.World; w.Years = 40; day = w.Day; Check(FaceIt(f, AgainstIt(200), out _), "lost to it"); Equal(GameScreen.Talk, f.Screen, "it says nothing"); Whole(f.TalkLine); Equal(3, f.TalkOptions.Count, "ways to end it"); foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
            CloseBoard(f); f.Press(GameAction.Interact); Equal(GameScreen.Talk, f.Screen, "asked again"); int at = Array.IndexOf(new[] { "lent", "called", "sewn" }, how); f.Press(GameAction.Choice1 + at); Equal(how, w.BorrowEnd, "the end"); Whole(f.TalkLine); CloseBoard(f); Check(!w.SoulOut && w.PlayerAlive, "still out");
            string gift = how == "lent" ? World.DoubleThread : how == "called" ? World.CalledRing : World.SoulNeedle; Check(w.Bag.Exists(i => i.Def.Id == gift), "no gift"); Equal(how == "called" ? 30 : 40, w.Years, "years"); if (how == "lent") Equal(day + 1, w.Day, "a day");
            string id = w.Souls.Borrower.Id; bool there = w.WildFolk.Exists(p => p.Def.Id == id && w.IsHere(p)); Console.WriteLine("      (" + at + ": " + (there ? "ở lại" : "đi") + ")");
            if (there) { Hold(f); for (int i = 0; i < 4; i++) AskEverything(f, id); }
            Leave(f, LoneSpot(w)); Equal(how != "sewn", w.BodyGuarded, "who keeps the body"); f.Press(GameAction.Soul); Frames(f, 60); w.PassDays(365); Tame(w); Calm(w); Frames(f, 5); Equal(how, w.BorrowEnd, "a year later"); Check(!w.BorrowerComes, "comes back");
        }
    }

    static void SoulThrownOut()
    {
        GameFlow f = Soulful(); World w = f.World; Vec2 at = LoneSpot(w); Stand(f, at); w.PlayerHp = 1; w.DamagePlayer(500, "test");
        Frames(f, 1); Equal(SoulPhase.Cast, w.Soul, "just died"); Check(w.PlayerAlive && w.Shards.Count == 3, "nothing to gather"); Whole(f.TrialLine);
        f.Autopilot = x => SoulGo(x, x.Shards.Count > 0 ? x.Shards.OrderBy(s => Vec2.Distance(s, x.SoulPos)).First() : x.PlayerPos, 0.05f); long from = w.TimeMs; for (int i = 0; i < 800 && w.SoulOut; i++) f.Update(0.01);
        Check(w.PlayerAlive && w.PlayerHp >= w.MaxHp * 30 / 100, "not saved"); Console.WriteLine("      (gom ba mảnh rồi về mất " + (w.TimeMs - from) / 1000.0 + " s trong " + w.Souls.CastMs / 1000 + " s)"); Equal(f.T("ui.soul.back_saved"), f.Message, "saved");
        w.PlayerHp = 1; w.DamagePlayer(500, "test"); Check(!w.PlayerAlive && !w.SoulOut, "twice in a day"); 
        f = Soulful(); w = f.World; Stand(f, at); w.PlayerHp = 1; w.DamagePlayer(500, "test"); f.Autopilot = Idle; for (int i = 0; i < 700 && w.SoulOut; i++) f.Update(0.01); Check(!w.PlayerAlive, "lying there was enough");
        f = Over(Place.Plain); w = f.World; w.RehearseQi(); Tame(w); w.PlayerHp = 1; w.DamagePlayer(500, "test"); Check(!w.PlayerAlive && !w.SoulOut, "without the art");
    }

    static PlayerInput SoulStormwise(World w)
    {
        if (w.Soul != SoulPhase.Storm) return Stormwise(w);
        if (w.StormWantsHome) return SoulGo(w, w.PlayerPos, 0.1f);
        Bolt near = w.Bolts.Find(b => b.Locked && Vec2.Distance(b.Position, w.SoulPos) < w.Way.BoltRadius + 0.3f); if (near != null) return SoulGo(w, w.SoulPos + (w.SoulPos - near.Position).NormalizedOr((new Vec2(10, 3) - w.SoulPos).NormalizedOr(new Vec2(1, 0))) * 3);
        if (Vec2.Distance(w.SoulPos, w.PlayerPos) < 3) return SoulGo(w, w.PlayerPos + (w.SoulPos - w.PlayerPos).NormalizedOr(new Vec2(1, 0)) * 4); // keep the marks off the body
        Spark s = w.Sparks.Where(x => Vec2.Distance(x.Position, w.PlayerPos) > 2.5f).OrderBy(x => Vec2.Distance(x.Position, w.SoulPos)).FirstOrDefault(); return s == null ? Idle(w) : SoulGo(w, s.Position, 0.4f);
    }

    static void SoulStorm()
    {
        World w = AtVein(Realm.Core); Check(!w.ReadyToAscend && !w.KnowsWayOut, "a soul that knows nowhere"); 
        World Ready() { World x = AtVein(Realm.Core); foreach (Place land in Wide) x.Heard.Add("open." + World.EyeId(land, 0)); Equal(3, x.LandsOpened, "lands"); Check(x.ReadyToAscend, "not ready"); return x; }
        w = Ready(); string g = Weather(w, SoulStormwise); Console.WriteLine("      (lôi kiếp Core: người biết né: " + g + ", trúng " + w.TrialHits + ", hút " + w.SparksTaken + ")"); Check(w.Realm == Realm.Soul && !w.SoulOut && w.HasSoulArt && w.SoulMilli == w.SoulMost * 1000 && w.Grades[2] != Grade.None, "did not ascend: " + g);
        w = Ready(); g = Weather(w, Idle); Check(w.Realm == Realm.Core && !w.SoulOut, "standing still: " + g);
        // Past the lightning and too proud to go home: pulled in, and it shows for good.
        w = Ready(); g = Weather(w, x => { x.PlayerHp = Math.Max(x.PlayerHp, 60); return x.StormWantsHome ? SoulGo(x, x.PlayerPos + new Vec2(4, 0)) : SoulStormwise(x); }); Equal(Realm.Soul, w.Realm, "late but there"); Equal(Grade.Flawed, w.Grades[2], "late and flawless");
    }

    static void SoulWords()
    {
        GameFlow f = Soulful(); World w = f.World;
        foreach (LostDef l in w.Souls.Lost) foreach (string k in new[] { "met.", "done.", "name." }) Whole(f.T("ui.soul." + k + l.Id));
        foreach (string t in World.MindTrades) Whole(f.T("ui.soul.mind." + t)); foreach (string t in SoulDef.KnotTrades) { Whole(f.T("ui.soul.knot." + t)); Whole(f.T("talk." + t + ".seam")); } Whole(f.T("talk.abbot.seam"));
        foreach (string k in new[] { "first", "left", "left_incense", "left_guarded", "back_moved", "back_spent", "back_saved", "cast", "cast_storm", "wraith_in", "how_lead", "how_echo", "how_hide", "borrower_speaks", "borrower_speaks_past", "borrower_up", "borrower_turns", "borrower_again", "todo_borrower", "todo_knots", "todo_plain", "todo_crate", "todo_camp", "shut", "no_busy", "taken_0", "taken_1", "taken_2", "taken_3", "taken_4", "taken_borrowed" }) Whole(f.T("ui.soul." + k));
        foreach (string id in new[] { World.DoubleThread, World.CalledRing, World.SoulNeedle, World.NineCloth }) { Whole(f.T("item." + id)); Whole(f.T("item." + id + ".story")); }
        var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3])); foreach (string n in new[] { "soul_wraith", "soul_wraith_1", "soul_crow", "soul_crow_1", "soul_note", "soul_note_1", "soul_shard", "soul_crate_child", "soul_incense" }) Check(drawn.Contains(n), "not drawn: " + n);
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"castMs\": 6000", "\"castMs\": 6005", "half a tick"); Bad("\"home\": \"beacon\"", "\"home\": \"nowhere\"", "home to nowhere"); Bad("\"id\": \"plain.pestle\"", "\"id\": \"plain.water\"", "two of one"); Bad("\"crowLockMs\": 250", "\"crowLockMs\": 2500", "a lock longer than its warning"); Bad("\"cord\": 34", "\"cord\": 20", "a cord too short"); Bad("\"shardAt\": 3.4", "\"shardAt\": 3.4, \"extra\": 1", "a word too many");
    }

    static void SoulSaved() => WithStore(store =>
    {
        // Written by the version before the fourth realm, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v24.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World;
        Check(w.AtPlain && w.Day == 6 && w.ExploreCount == 70 && w.LandMap.Ground.Solid.Count == 176 && w.CampFound && w.FeudTurn == 1 && w.Realm == Realm.Core && w.PlayerHp == 160 && w.Grades[0] == Grade.Sound && w.Grades[1] == Grade.Perfect && w.Grades[2] == Grade.None && Vec2.Distance(w.PlayerPos, new Vec2(32.5f, 17.67f)) < 0.01f, "the old world: " + w.Day + " " + w.ExploreCount + " " + w.PlayerHp + " " + w.PlayerPos.X);
        Check(w.SoulMilli == 0 && w.Incense == 0 && w.CastDay == -1 && w.SoulsHelped == 0 && !w.HasSoulArt, "a soul out of nowhere");
        void Again(string where) { CloseBoard(f); Hold(f); w.GreatHere.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where + ": " + f.Message); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        Again("before"); w.RehearseSoul(); w.Coins = 30; w.BuyIncense(); w.BuyIncense(); w.SoulMilli = 47000; Again("after"); Check(w.Incense == 2 && w.SoulMilli >= 47000 && w.SoulMilli < 48000 && w.HasSoulArt, "what was kept");
        Check(Rescue(f, "plain.water", SoulHands("plain.water"), out _, out _), "nobody led home in an older world"); if (w.SoulOut) { f.Press(GameAction.Soul); Frames(f, 120); } Again("one is home"); Equal(1, w.SoulsHelped, "home"); w.CastDay = w.Day; Again("thrown out once"); Equal(w.Day, w.CastDay, "day");
        string json = File.ReadAllText(store.MainPath); void Bad(string pattern, string to, string what) { Check(System.Text.RegularExpressions.Regex.IsMatch(json, pattern), "no " + pattern); Throws<DataException>(() => SaveCodec.Read(System.Text.RegularExpressions.Regex.Replace(json, pattern, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"incense\": \\d+", "\"incense\": 99", "a cartload of incense"); Bad("\"milli\": \\d+", "\"milli\": 9999999", "too much soul");
        w.RehearseBorrower(); Check(FaceIt(f, AgainstIt(200), out _), "lost to it"); f.Press(GameAction.Save); CloseBoard(f); f.Press(GameAction.Interact); f.Press(GameAction.Choice1); Check(!w.SoulOut, "still out");
    });
}
