using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using VanDao.Core;

/// <summary>One's own cave.</summary>
static partial class CoreTests
{
    static GameFlow Homed(string seed = "w1", string save = "no-such-folder/slot.json")
    {
        GameFlow f = Foot(seed, save); World w = f.World; w.Coins = 100;
        Go(f, Place.Forest); Go(f, Place.Slope); w.Heard.Add("cave_open"); Go(f, Place.Cave); CloseBoard(f); f.Autopilot = Idle; return f;
    }
    /// <summary>Out of the door and back, that many days later.</summary>
    static void OutAndBack(GameFlow f, int days) { Shut(f); Go(f, Place.Slope); f.World.PassDays(days); Go(f, Place.Cave); f.Autopilot = Idle; Shut(f); }
    /// <summary>The first free spot for it that is far enough from, or near enough to, somewhere.</summary>
    static HomePiece Put(World w, string id, Vec2 near, float least = 0, float most = 99, Func<World, bool> fits = null)
    {
        for (float y = 0.8f; y < w.Floor.Y - 0.6f; y += 0.15f)
            for (float x = 0.9f; x < w.Floor.X - 0.9f; x += 0.15f)
            {
                var at = new Vec2(x, y); float d = Vec2.Distance(at, near);
                if (d < least || d > most || !w.RehearsePiece(id, at)) continue;
                if (fits == null || fits(w)) return w.PieceAt(id);
            }
        throw new Exception("no room for " + id);
    }
    static Vec2 Seat(World w) => w.Map(Place.Cave).Points["seat"];
    static void ToHome(GameFlow f, string thing)
    {
        World w = f.World; Shut(f); Vec2 at = thing == World.HomeCorner ? w.CornerAt : thing == World.HomeGuest ? w.GuestAt : thing == World.HomePuppet ? w.PuppetAt : thing == World.HomeTrace ? w.CrackAt : w.PieceAt(thing.Substring(5)).At;
        for (int i = 0; i < 16; i++) { double a = i * Math.PI / 8; Vec2 p = at + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (i == 0 ? 0 : 0.75f); if (p.X < 0.4f || p.Y < 0.4f || p.X > w.Floor.X - 0.4f || p.Y > w.Floor.Y - 0.4f || w.Columns.Exists(c => Vec2.Distance(c.Position, p) < c.Radius + 0.3f)) continue; Stand(f, p); if (w.WildThing == thing && w.SpotInReach == null) break; }
        Equal(thing, w.WildThing, "in reach"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); if (f.Screen == GameScreen.Talk) { Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); Check(f.TalkOptions.Count <= 6, "too many answers"); }
    }

    static string HomeLine(GameFlow f) { Shut(f); f.Press(GameAction.Log); f.TurnPage(BookPage.Open); string s = f.BookLines.FirstOrDefault(l => l.Id == "home")?.Body; f.Press(GameAction.Back); Equal(GameScreen.Play, f.Screen, "the book shuts"); return s; }

    static void HomeAsked()
    {
        GameFlow f = Homed(); World w = f.World; Check(w.HasHome, "whose cave"); Whole(f.Message); Equal(f.T("ui.home.news.bare"), f.Message, "nothing in it");
        ToHome(f, World.HomeCorner); Equal(f.T("ui.home.corner.none"), f.TalkLine, "an empty corner"); Shut(f);
        Check(HomeLine(f) != null, "not in the book");
        Go(f, Place.Slope); Go(f, Place.Forest); Go(f, Place.Landing); string porter = Trade(w, "porter");
        w.Coins = 1; Tell(f, porter, "talk.ask.home"); Equal(f.T("talk.home.short"), f.TalkLine, "too dear"); Check(!w.Owns("jar"), "for nothing"); CloseBoard(f);
        w.Coins = 10; Tell(f, porter, "talk.ask.home"); Equal(f.T("talk.porter.home"), f.TalkLine, "what he says"); Check(w.Owns("jar") && w.Coins == 8 && w.FirstPiece == "jar", "paid and carried"); Check(!SaysOffers(f, "talk.ask.home"), "twice"); CloseBoard(f);
        foreach (PieceDef p in w.Home.Pieces) { if (p.Id == "jar") continue; Equal(p.Id, w.OfferOf(p.From)?.Id, "who has it"); w.Coins = p.Coins; w.TakeHome(p); Equal(0, w.Coins, "the price"); }
        Equal(16, w.PiecesOwned, "all of them"); Check(w.Home.Pieces.Select(p => p.From).Distinct().All(t => w.OfferOf(t) == null), "no more to give"); Equal("jar", w.FirstPiece, "the first stays the first");
        // Whoever comes to live there late still gets a garden: the next one at the trade was told of it.
        GameFlow g = Inside("w1"); World x = g.World; Check(x.MoreToAskFor, "nobody has anything"); ShutDoor(g, 10, false); CloseBoard(g); Go(g, Place.Slope); Go(g, Place.Forest); Go(g, Place.Landing); string after = Trade(x, "herbalist"); Check(x.IsHeir(after), "the old one is still there"); x.Coins = 10; Tell(g, after, "talk.ask.home"); Check(x.Owns("bed1") && x.Coins == 8, "no garden for whoever comes late"); Equal(g.T("talk.heir.home"), g.TalkLine, "in whose words"); CloseBoard(g);
        // Nobody gives to a stranger without a cave.
        Check(Foot("w1").World.OfferOf("porter") == null, "for what cave");
    }

    static void HomePlaced()
    {
        foreach (string seed in new[] { "w1", "w2", "w3", "w4", "w5", "w6", "w7", "w8" })
        {
            GameFlow f = Homed(seed); World w = f.World; WildMap m = w.Map(Place.Cave); var ways = new WayFinder(m, w.Floor, tuning.PlayerRadius);
            foreach (Vec2 p in new[] { w.CornerAt, w.CrackAt }) { var way = ways.Find(w.PlayerPos, p); Check(way.Count > 0 && Vec2.Distance(way[way.Count - 1], p) < 0.5f, seed + ": cannot get there"); }
            // Things thrown about at random never shut anything off, and everything can be touched.
            var r = new Random(seed.GetHashCode() % 7 + 5); int put = 0;
            for (int round = 0; round < 40; round++) foreach (PieceDef p in w.Home.Pieces) if (w.RehearsePiece(p.Id, new Vec2((float)r.NextDouble() * w.Floor.X, (float)r.NextDouble() * w.Floor.Y))) put++;
            Check(put > 20 && w.HomePieces.Count == 16, seed + ": hardly any room, " + w.HomePieces.Count);
            for (int i = 0; i < 16; i++) for (int k = i + 1; k < 16; k++) Check(Vec2.Distance(w.HomePieces[i].At, w.HomePieces[k].At) >= w.Home.Apart - 0.011f, "on top of each other");
            foreach (HomePiece p in w.HomePieces.ToList()) { ToHome(f, "home." + p.Def.Id); Shut(f); }
            ToHome(f, World.HomeCorner); Shut(f); Stand(f, Seat(w)); Check(w.AtSeat, "the cushion"); Stand(f, m.Gates[Place.Slope]); Equal("gate.Slope", w.WildThing, "the way out");
        }
        // By hand, as a player would.
        GameFlow g = Homed(); World x = g.World; foreach (string id in new[] { "bamboo", "lotus", "hearth", "jar", "lantern" }) x.Hear("home.own." + id);
        ToHome(g, World.HomeCorner); Check(SaysOffers(g, "ui.home.more"), "more of them"); Says(g, "ui.home.more"); Whole(g.TalkLine); Shut(g); ToHome(g, World.HomeCorner); g.TalkOptions[0].Pick(); PieceDef held = x.HomeHeld; Check(held != null && g.Screen == GameScreen.Play, "in hand");
        Vec2 gate = x.Map(Place.Cave).Gates[Place.Slope]; Stand(g, gate + new Vec2(0, 0.6f)); g.Autopilot = y => new PlayerInput { AimPoint = gate }; Frames(g, 2); Check(!x.GhostFits, "in the doorway"); Whole(g.InteractPrompt); g.Press(GameAction.Interact); Check(x.HomeHeld == held, "let go of it"); Whole(g.Message);
        g.Press(GameAction.SlotLeft); Frames(g, 2); Equal(PlayerAction.None, x.Action, "both hands are full");
        Vec2 to = Vec2.Zero; for (float a = 2; a < 16 && to.X == 0; a += 0.3f) for (float b = 1.5f; b < 7; b += 0.3f) if (x.HasRoom(held, new Vec2(a, b)) && x.HasRoom(held, new Vec2(a, b - 1)) ) { to = new Vec2(a, b); break; }
        Stand(g, to + new Vec2(0, -1)); g.Autopilot = y => new PlayerInput { AimPoint = to }; Frames(g, 2); Check(x.GhostFits, "there is room"); Whole(g.InteractPrompt); g.Press(GameAction.Interact); Check(x.HomeHeld == null && Vec2.Distance(x.PieceAt(held.Id).At, to) < 0.02f, "put down"); Whole(g.Message); Check(x.Columns.Count == x.Map(Place.Cave).Solid.Count + 1, "nothing to bump into"); Check(x.IsSafePoint, "no saving any more");
        ToHome(g, "home." + held.Id); Says(g, "ui.home.move"); g.Press(GameAction.Back); Check(x.HomeHeld == null && x.PieceAt(held.Id) != null, "changed one's mind"); ToHome(g, "home." + held.Id); Says(g, "ui.home.store"); Check(x.PieceAt(held.Id) == null && x.Owns(held.Id) && x.Columns.Count == x.Map(Place.Cave).Solid.Count, "in the corner again");
    }

    static void HomeBreathes()
    {
        // The rule itself, for every pair: fed by the one before, hindered by the one two before.
        GameFlow f = Homed(); World w = f.World; Vec2 seat = Seat(w); string[] of = { "bamboo", "hearth", "jar", "chimes", "lotus" };
        for (int a = 0; a < 5; a++) for (int b = 0; b < 5; b++)
        {
            if (a == b) continue; World x = Homed().World; HomePiece one = Put(x, of[a], seat, 0, 2.2f); Put(x, of[b], one.At, 0, 1.4f); HomeLink l = x.HomeLinks().Single();
            Equal((a + 1) % 5 == b || (b + 1) % 5 == a, l.Feeds, a + " and " + b); Equal(l.Feeds ? (a + 1) % 5 == b ? of[a] : of[b] : (a + 2) % 5 == b ? of[a] : of[b], l.From.Def.Id, "who does it to whom");
            Check(l.Feeds ? !x.BreathNow.Choked : x.BreathNow.Choked && x.BreathNow.Level == 0, "what comes of it");
        }
        // A ring of five, sought by hand among random ones, in every world tried.
        foreach (string seed in new[] { "w1", "w2", "w3", "w4", "w5", "w6" })
        {
            f = Homed(seed); w = f.World; seat = Seat(w); int best = 0;
            for (float cx = -2.6f; cx <= 2.6f && best < 5; cx += 0.2f) for (float cy = -2.6f; cy <= 2.6f && best < 5; cy += 0.2f) for (int turn = 0; turn < 10 && best < 5; turn++)
            {
                w.Heard.RemoveWhere(s => s.StartsWith("home.at.")); w.ForgetHomeLayout(); bool all = true;
                for (int i = 0; i < 5 && all; i++) { double a = i * Math.PI * 2 / 5 + turn * Math.PI / 25; all = w.RehearsePiece(of[i], seat + new Vec2(cx, cy) + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * 1.35f); }
                if (all) best = Math.Max(best, w.BreathNow.Level);
            }
            Equal(5, best, seed + ": the whole ring cannot be laid");
        }
        // Out of the door with it, for three days, and what it does.
        HomeBreath now = w.BreathNow; int with = w.Fx(w.Home.Breaths[(int)now.Element].Effect); Go(f, Place.Slope); Equal(f.T("ui.home.carry"), f.Message.Substring(0, f.T("ui.home.carry").Length), "told"); Whole(f.Message);
        Check(w.BreathCarried is ValueTuple<Element, int, int> c && c.Item1 == now.Element && c.Item2 == 5 && c.Item3 == 3, "nothing came along"); Equal(with + w.Home.Breaths[(int)now.Element].Levels[4], w.Fx(w.Home.Breaths[(int)now.Element].Effect), "what it does");
        w.PassDays(2); Check(w.BreathCarried != null, "gone too soon"); w.PassDays(1); Check(w.BreathCarried == null, "for ever"); Equal(with, w.Fx(w.Home.Breaths[(int)now.Element].Effect), "gone again");
        // A clash next to the door stops it.
        f = Homed(); w = f.World; HomePiece door = Put(w, "hearth", Seat(w), 0, 2); Put(w, "bamboo", door.At, 0, 1.6f, y => y.BreathNow.Level == 1); Equal(Element.Fire, w.BreathNow.Element, "the door"); Put(w, "lotus", door.At, 0, 1.6f, y => y.BreathNow.Door.Def.Id == "hearth"); Check(w.BreathNow.Choked, "water and fire"); ToHome(f, "home.hearth"); Whole(f.TalkLine); Shut(f); ToHome(f, World.HomeCorner); Whole(f.TalkLine);
    }

    static void HomeGrows()
    {
        GameFlow f = Homed(); World w = f.World; string herb = w.Alchemy.Herbs[0].Id; w.Gain(herb, "found", null); HomePiece bed = Put(w, "bed1", Seat(w), 2, 5); Equal(Element.Earth, bed.Element.Value, "bare ground");
        ToHome(f, "home.bed1"); Says(f, "ui.home.bed.plant"); Whole(f.Message); Check(w.CountHerb(herb) == 0 && w.PlantIn("bed1") == herb && w.PieceAt("bed1").Element == Element.Wood, "in the ground"); Equal(6, w.BedLeft("bed1"), "days"); ToHome(f, "home.bed1"); Whole(f.TalkLine); Shut(f);
        Put(w, "cistern", bed.At, 0, 2.2f); Equal(4, w.BedLeft("bed1"), "near water"); Put(w, "chimes", bed.At, 0, 2.2f); Equal(6, w.BedLeft("bed1"), "water and iron"); w.StorePiece("cistern"); Equal(9, w.BedLeft("bed1"), "near iron"); w.StorePiece("chimes");
        w.PassDays(5); Equal(1, w.BedLeft("bed1"), "not yet"); w.PassDays(1); Check(w.AnyBedRipe, "ripe"); ToHome(f, "home.bed1"); Equal(2, w.CountHerb(herb), "how much"); Whole(f.Message); Check(w.Bag.Where(i => i.Def.Id == herb).All(i => i.How == "grown") && w.PlantIn("bed1") == null, "cut");
        Put(w, "cistern", bed.At, 0, 2.2f); w.Plant("bed1", herb); w.PassDays(4); Equal(3, w.CutBed("bed1"), "more near water"); w.Plant("bed1", herb); w.StorePiece("bed1"); Check(w.PlantIn("bed1") == null, "grows in a corner");
        // Small things.
        Put(w, "hearth", Seat(w), 2); Check(!w.CanCook, "with what"); ToHome(f, "home.hearth"); Whole(f.TalkLine); Put(w, "jar", Seat(w), 2); int rice = w.Bag.Count(i => i.Def.Id == "heal.rice"); w.PlayerHp = 10; ToHome(f, "home.hearth"); Says(f, "ui.home.cook"); Check(w.PlayerHp == w.MaxHp && w.Bag.Count(i => i.Def.Id == "heal.rice") == rice + 1 && !w.CanCook, "one meal a day"); w.PassDays(1); Check(w.CanCook, "tomorrow");
        Put(w, "lantern", Seat(w), 2); Check(w.LanternLit, "lit"); ToHome(f, "home.lantern"); Says(f, "ui.home.douse"); Check(!w.LanternLit, "out"); ToHome(f, "home.lantern"); Says(f, "ui.home.light"); Check(w.LanternLit, "lit again");
        Put(w, "books", Seat(w), 2); for (int i = 0; i < 5; i++) { ToHome(f, "home.books"); Says(f, "ui.home.read"); Shut(f); w.PassDays(1); }
        Put(w, "incense", Seat(w), 2); Check(!w.AnybodyGone, "who"); ToHome(f, "home.incense"); Says(f, "ui.home.burn"); Whole(f.Message); ToHome(f, "home.incense"); Check(!SaysOffers(f, "ui.home.burn"), "once a day");
        Put(w, "swordrack", Seat(w), 2); w.Gain("weapon.oar", "found", null); ToHome(f, "home.swordrack"); Says(f, "ui.home.rack.up"); Equal("weapon.oar", w.OnRack?.Id, "on the rack"); Item oar = w.Bag.Find(i => i.Def.Id == "weapon.oar"), worn = w.Worn(GearSlot.Weapon); w.PutOn(oar); Check(w.OnRack == null, "in the hand and on the rack at once"); w.PutOn(worn); Equal("weapon.oar", w.OnRack?.Id, "back on it"); ToHome(f, "home.swordrack"); Whole(f.TalkLine); Says(f, "ui.home.rack.down"); Check(w.OnRack == null, "off it"); w.HangUp(w.Goods.Find("weapon.oar")); w.Bag.RemoveAll(i => i.Def.Id == "weapon.oar"); Check(w.OnRack == null, "sold, and still there");
        foreach (string id in new[] { "table", "nest", "chimes", "rockery", "bamboo", "lotus" }) { if (w.PieceAt(id) == null) w.StorePiece("books"); Put(w, id, Seat(w), 1); ToHome(f, "home." + id); Shut(f); }
    }

    static void HomeVisited()
    {
        GameFlow f = Homed(); World w = f.World; Put(w, "jar", Seat(w), 2); for (int i = 0; i < 30; i++) { Check(w.GuestToday == null, "nowhere to sit"); w.PassDays(1); }
        Put(w, "table", Seat(w), 2); w.StorePiece("jar"); foreach (PieceDef p in w.Home.Pieces) w.Hear("home.own." + p.Id); int came = 0; var who = new HashSet<string>(); var lines = new HashSet<string>(); w.Coins = 0;
        for (int day = 0; day < 200; day++)
        {
            w.PassDays(1); if (w.GuestToday is string trade) { came++; who.Add(trade); Equal(trade, w.GuestToday, "somebody else already"); Check(!w.IsHeir(w.GuestId) && !w.Shuns(w.GuestId), "who came"); if (came > 40) continue; ToHome(f, World.HomeGuest); lines.Add(f.TalkLine); if (came % 2 == 0) { int had = w.Bag.Count + w.Coins; Says(f, "ui.home.tea"); Check(w.Bag.Count + w.Coins > had && !w.CanPourTea, "with empty hands"); Check(!SaysOffers(f, "ui.home.tea"), "a second pot"); } Says(f, "ui.home.see_off"); Check(w.GuestToday == null, "still there"); }
        }
        Check(came > 60 && came < 120, "how often: " + came); Check(who.Count >= 12, "always the same: " + string.Join(",", who)); Equal(3, lines.Count, "one table stands, and nothing else");
        // They look at their own thing.
        foreach (string how in new[] { "well", "poor", "again" })
        {
            f = Homed("w3"); w = f.World; HomePiece t = Put(w, "table", Seat(w), 3); HomePiece jar = Put(w, "jar", t.At, 0, 3); w.Hear("home.own.jar"); w.Heard.Remove("home.own.table"); if (how == "poor") Put(w, "lotus", jar.At, 0, 1.5f); w.Heard.Remove("home.own.lotus"); while (w.GuestToday == null) w.PassDays(1); Equal("porter", w.GuestToday, "whose jar"); if (how == "again") { ToHome(f, World.HomeGuest); Says(f, "ui.home.see_off"); do w.PassDays(1); while (w.GuestToday == null); }
            ToHome(f, World.HomeGuest); Equal(f.T("talk.porter.home_" + how), f.TalkLine, how);
        }
        Check(w.VisitsOf("porter") == 2, "counted"); OutAndBack(f, 1); while (w.GuestToday == null) OutAndBack(f, 1); OutAndBack(f, 0); Whole(f.Message);
    }

    /// <summary>Goes towards whoever is there while they are busy, and keeps still while they listen.</summary>
    static PlayerInput Creep(World w) { HomeWatch h = w.HomeWatch; if (h == null) return default; bool go = h.Step == WatchStep.Walk || h.Step == WatchStep.Work || h.Step == WatchStep.Slow; Vec2 to = h.Stops[h.Stops.Count - 1] - w.PlayerPos; return new PlayerInput { Move = go && to.Length > 0.8f ? to.NormalizedOr(new Vec2(1, 0)) : Vec2.Zero, AimPoint = w.PlayerPos + new Vec2(1, 0) }; }
    static void Furnish(World w) { foreach (string id in new[] { "table", "bamboo", "hearth", "jar", "chimes", "bed1" }) Put(w, id, Seat(w), 1.5f); }

    static void HomeKept()
    {
        int met = 0, lazy = 0;
        foreach (string seed in new[] { "w1", "w2", "w3", "w4", "w5", "w6" })
        {
            GameFlow f = Homed(seed); World w = f.World; Furnish(w); OutAndBack(f, 0); Equal(0, w.HomeTraces, "nobody was away"); var before = w.HomePieces.Select(p => p.At.ToString()).ToList(); OutAndBack(f, 2); Equal(1, w.HomeTraces, "the first sign"); Whole(f.Message); Check(w.HomeNews == "moved" && w.HomePieces.Select(p => p.At.ToString()).Except(before).Count() == 1, "nothing moved"); Check(!w.CanWatchHome, "too early");
            Vec2 kept = w.CrackAt; OutAndBack(f, 1); Equal("cups", w.HomeNews, "the second"); Whole(f.Message); OutAndBack(f, 1); Equal("steps", w.HomeNews, "the third"); Whole(f.Message); Equal(kept.ToString(), w.CrackAt.ToString(), "a crack that moves"); ToHome(f, World.HomeTrace); Shut(f); OutAndBack(f, 1); Equal(3, w.HomeTraces, "for ever");
            while (w.GuestToday != null) w.PassDays(1); ToHome(f, World.HomeCorner); Says(f, "ui.home.watch"); HomeWatch h = w.HomeWatch; Check(h != null && !w.IsSafePoint && h.Stops.Count == 4, "hidden"); Whole(f.InteractPrompt);
            // Whoever fidgets is heard.
            f.Autopilot = x => new PlayerInput { Move = new Vec2((float)Math.Sin(x.TimeMs / 300.0), 0), AimPoint = x.PlayerPos + new Vec2(1, 0) }; for (int i = 0; i < 6000 && w.HomeWatch != null; i++) Frames(f, 1); Check(w.HomeWatch == null && !w.PuppetMet, "deaf"); Equal(f.T("ui.home.watch.heard"), f.Message, "told so"); Check(!w.CanWatchHome, "again on the same day");
            do w.PassDays(1); while (w.GuestToday != null); w.WatchHome(); f.Autopilot = Idle; for (int i = 0; i < 6000 && w.HomeWatch != null; i++) { if (w.PuppetInReach) lazy++; Frames(f, 1); } Check(w.HomeWatch == null && !w.PuppetMet, "it waits for ever");
            do w.PassDays(1); while (w.GuestToday != null); w.WatchHome(); f.Press(GameAction.Back); Check(w.HomeWatch == null, "had enough"); do w.PassDays(1); while (w.GuestToday != null);
            w.WatchHome(); f.Autopilot = Creep; long from = w.TimeMs; for (int i = 0; i < 6000 && w.HomeWatch != null && !w.PuppetInReach; i++) Frames(f, 1); if (w.HomeWatch == null) continue; met++; Check(w.TimeMs - from < 60000, "a whole minute"); f.Press(GameAction.Interact); Check(w.PuppetMet && f.Screen == GameScreen.Talk, "met"); Whole(f.TalkLine); Equal(2, f.TalkOptions.Count, "two answers");
        }
        Check(met >= 5, "creeping up works in " + met + " of 6"); Check(lazy < 300, "it comes to whoever sits: " + lazy);
    }

    static void HomePuppetLives()
    {
        GameFlow New(string seed = "w1") { GameFlow f = Homed(seed); Furnish(f.World); f.World.RehearseTraces(3); f.World.RehearsePuppet("master"); f.World.PassDays(1); return f; }
        void Turn(GameFlow f, string key) { ToHome(f, World.HomePuppet); Says(f, key); Whole(f.TalkLine); Shut(f); }
        GameFlow a = New(); World w = a.World; Check(w.PuppetHere && w.PuppetFooled && w.IsWatered("bed1"), "keeps the beds"); for (int i = 0; i < 4; i++) { Check(w.PuppetHere, "gone"); ToHome(a, World.HomePuppet); Shut(a); Turn(a, "ui.home.puppet.do_wind"); w.PassDays(1); }
        // It cannot stand to see two things quarrel.
        w.StorePiece("chimes"); w.StorePiece("bamboo"); HomePiece hearth = w.PieceAt("hearth"); Put(w, "lotus", hearth.At, 0, 1.5f); int bad = w.HomeLinks().Count(l => !l.Feeds); Check(bad > 0, "at peace already"); OutAndBack(a, 1); Check(w.HomeLinks().Count(l => !l.Feeds) < bad, "left as it was"); Equal("tidied", w.HomeNews, "told"); Whole(a.Message);
        // The truth, in three caves.
        var said = new HashSet<string>(); foreach (string seed in new[] { "w1", "w2", "w3", "w4", "w5", "w6", "w7", "w8" }) { GameFlow f = New(seed); ToHome(f, World.HomePuppet); Says(f, "ui.home.puppet.do_truth"); said.Add(f.TalkLine); Check(!f.World.PuppetHere && !f.World.IsWatered("bed1") && f.World.PuppetKnows, "stays as if nothing was"); } Equal(3, said.Count, "the three who lived there");
        foreach (string how in new[] { "stay", "road" })
        {
            GameFlow f = New(); World x = f.World; ToHome(f, World.HomePuppet); Says(f, "ui.home.puppet.do_truth"); Shut(f); x.PassDays(2); Check(!x.PuppetHere, "too soon"); x.PassDays(1); Check(x.CanAskPuppet && HomeLine(f).StartsWith(f.T("ui.home.todo.ask")), "back"); int bag = x.Bag.Count; ToHome(f, World.HomePuppet); Says(f, "ui.home.puppet.do_" + how); Whole(f.TalkLine); Shut(f); Check(x.PuppetEnd == how && x.Bag.Count == bag + 1 && x.Bag.Last().How == "given_home", "what it leaves");
            if (how == "stay") { Check(x.PuppetHere && x.IsWatered("bed1"), "it stays"); for (int i = 0; i < 4; i++) { x.PassDays(1); ToHome(f, World.HomePuppet); Shut(f); } Turn(f, "ui.home.puppet.do_wind"); }
            else { Check(!x.PuppetHere, "it goes"); for (int trip = 1; trip <= 6; trip++) { x.PassDays(12 - (trip == 1 ? 0 : 2)); Check(x.PuppetBrings, "trip " + trip); OutAndBack(f, 0); bag = x.Bag.Count; ToHome(f, World.HomePuppet); Shut(f); Check(x.Bag.Count == bag + 1 && !x.PuppetBrings, "what it brings"); x.PassDays(1); ToHome(f, World.HomePuppet); Shut(f); Turn(f, "ui.home.puppet.do_wind"); x.PassDays(1); Check(!x.PuppetHere, "gone again"); } }
            // Years go by and nobody turns the key.
            x.PassDays(3 * World.YearDays); Check(x.PuppetStopped && x.PuppetHere, "it runs by itself"); Check(HomeLine(f).StartsWith(f.T("ui.home.todo.stopped")), "the book"); ToHome(f, World.HomePuppet); Says(f, "ui.home.puppet.do_wind"); Whole(f.TalkLine); Check(!x.PuppetStopped, "awake");
        }
        w.PassDays(2 * World.YearDays); Turn(a, "ui.home.puppet.do_wind"); Check(w.PuppetFooled && w.PuppetHere, "still thinks so");
        // Any first thing gives it a name.
        foreach (PieceDef p in w.Home.Pieces) { GameFlow f = Homed(); f.World.Hear("home.first." + p.Id); f.World.RehearsePuppet("stay"); f.World.PassDays(1); ToHome(f, World.HomePuppet); }
    }

    /// <summary>Whatever keys are pressed, no text key shows, nobody is locked in, and it can be saved and read again.</summary>
    static void HomeKeys() => WithStore(store =>
    {
        foreach (string seed in new[] { "w1", "w2", "w3", "w4", "w5", "w6" })
        {
            GameFlow f = Homed(seed, store.MainPath); World w = f.World; Furnish(w); foreach (PieceDef p in w.Home.Pieces) w.Hear("home.own." + p.Id); foreach (HerbDef h in w.Alchemy.Herbs) w.Gain(h.Id, "found", null); w.RehearseTraces(seed == "w1" ? 0 : 2); if (seed == "w3" || seed == "w4") w.RehearsePuppet(seed == "w3" ? "master" : "road");
            var r = new Random(seed[1]); GameAction[] keys = { GameAction.Interact, GameAction.Interact, GameAction.Interact, GameAction.Interact, GameAction.Back, GameAction.Down, GameAction.Up, GameAction.Down, GameAction.SlotLeft, GameAction.SlotSwift, GameAction.Map, GameAction.Inventory };
            Vec2 go = Vec2.Zero, aim = Vec2.Zero; f.Autopilot = x => new PlayerInput { Move = go, AimPoint = x.PlayerPos + aim };
            for (int i = 0; i < 2500; i++)
            {
                if (i % 9 == 0) { double a = r.NextDouble() * Math.PI * 2; go = r.Next(3) == 0 ? Vec2.Zero : new Vec2((float)Math.Cos(a), (float)Math.Sin(a)); aim = new Vec2((float)r.NextDouble() * 4 - 2, (float)r.NextDouble() * 4 - 2); }
                if (i % 60 == 0) { var things = w.HomePieces.Select(p => p.At).Concat(new[] { w.CornerAt, w.CrackAt, Seat(w) }).ToList(); if (w.HomeWatch == null && w.HomeHeld == null && f.Screen == GameScreen.Play && w.AtHome) w.RehearseStand(things[r.Next(things.Count)] + new Vec2(0.5f, -0.5f)); if (r.Next(3) == 0 && w.IsSafePoint) w.PassDays(r.Next(4)); }
                f.Press(keys[r.Next(keys.Length)]); Frames(f, 3);
                foreach (string line in new[] { f.InteractPrompt, f.Message, f.Screen == GameScreen.Talk ? f.TalkLine : null, f.Screen == GameScreen.Talk ? string.Join(" ", f.TalkOptions.Select(o => o.Text)) : null }) if (line != null) Check(!line.Contains("[") && !line.Contains("{"), "unfinished: " + line);
                if (!w.PlayerAlive) break;
            }
            for (int i = 0; i < 12 && (f.Screen != GameScreen.Play || w.HomeHeld != null || w.HomeWatch != null); i++) f.Press(GameAction.Back); f.Autopilot = Idle; Frames(f, 120); Shut(f);
            f.Press(GameAction.Save); if (f.Message != f.T("ui.save.done")) Frames(f, 300); Equal(f.T("ui.save.done"), f.Message, seed + ": cannot be saved"); string pieces = string.Join(" ", w.HomePieces.Select(p => p.Def.Id + p.At)); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, seed + ": loading"); Equal(pieces, string.Join(" ", f.World.HomePieces.Select(p => p.Def.Id + p.At)), "moved");
        }
    });

    static void HomeSaved() => WithStore(store =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v39.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); Check(f.World.HomePieces.Count == 0 && !f.World.PuppetMet && f.World.BreathCarried == null, "a house nobody built");
        // Every breath, at its fullest, with full health and qi: nothing may be over the brim when it comes back.
        foreach (Element e in Enum.GetValues(typeof(Element)))
        {
            f = Homed("w1", store.MainPath); World w = f.World; Furnish(w); w.RehearseTraces(2); w.RehearsePuppet("road"); w.Gain(w.Alchemy.Herbs[1].Id, "grown", null); w.Plant("bed1", w.Alchemy.Herbs[1].Id); Go(f, Place.Slope); w.Heard.RemoveWhere(s => s.StartsWith("home.breath.")); w.Heard.Add("home.breath." + e + ".5." + w.Day); w.ForgetHomeLayout(); w.PlayerHp = w.MaxHp; w.QiMilli = w.MaxQi * 1000; int hp = w.PlayerHp; string pieces = string.Join(" ", w.HomePieces.Select(p => p.Def.Id + p.At));
            f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving"); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading with " + e); World v = f.World;
            Equal(pieces, string.Join(" ", v.HomePieces.Select(p => p.Def.Id + p.At)), "moved"); Check(v.PlayerHp == hp && v.BreathCarried?.level == 5 && v.PlantIn("bed1") == v.Alchemy.Herbs[1].Id && v.PuppetEnd == "road" && v.HomeTraces == 2, "forgotten"); Equal(text, SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), "changed"); Go(f, Place.Cave); ToHome(f, "home.bed1");
        }
    });

    static void HomeData()
    {
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"hushMs\": 450", "\"hushMs\": 455", "half a tick"); Bad("\"graceMoreMs\": 260", "\"graceMoreMs\": 1300", "deaf"); Bad("\"from\": \"tinker\", \"coins\"", "\"from\": \"baker\", \"coins\"", "nobody"); Bad("\"id\": \"lotus\", \"element\"", "\"id\": \"cistern\", \"element\"", "twice"); Bad("\"id\": \"table\", \"element\"", "\"id\": \"desk\", \"element\"", "no table"); Bad("\"levels\": [5, 10, 15, 20, 30]", "\"levels\": [5, 10, 10, 20, 30]", "no better"); Bad("\"effect\": \"SlowHeal\", \"levels\"", "\"effect\": \"Luck\", \"levels\"", "no such effect");
        FolkCatalog folk = FolkCatalog.Parse(json.Replace("\"charm.windkey\"", "\"charm.dragon\""), tuning, Words()); Throws<DataException>(() => ItemCatalog.Parse(Data().Items, tuning, folk), "a thing nobody made");
        World w = Homed().World; string words = File.ReadAllText(Path.Combine(dataDir, "text.vi.json")), code = File.ReadAllText(Path.Combine(dataDir, "..", "Core", "HomeTalk.cs"));
        foreach (Match m in Regex.Matches(code, "\"((?:ui|talk)\\.[a-z_0-9.]+[a-z0-9])\"")) if (!code.Contains(m.Value + " +")) Check(words.Contains("\"" + m.Groups[1].Value + "\":"), "no words: " + m.Groups[1].Value);
        void Has(string start, string ends) { foreach (string k in ends.Split(' ')) Check(words.Contains("\"" + start + k + "\":"), "no words: " + start + k); }
        foreach (PieceDef p in w.Home.Pieces) { Has("ui.home.piece.", p.Id); Has("ui.home.text.", p.IsBed ? "bed" : p.Id); Has("ui.home.puppet.name.", p.IsBed ? "bed" : p.Id); Has("talk." + p.From + ".home", "_well _poor _again"); Has("talk." + p.From, ".home"); }
        Has("ui.home.puppet.truth_", "0 1 2"); Has("ui.home.puppet.road_", "0 1 2 3 4"); foreach (string k in new[] { "master_", "stay_", "road_home_" }) Has("ui.home.puppet." + k, "0 1 2 3"); Has("ui.home.puppet.wound_", "master stay road"); Has("ui.home.book_", "0 1 2 3 4"); Has("talk.home.tea_", "0 1 2 3"); Has("ui.page.", "home home.body"); Has("item.how.", "grown given_home"); Has("ui.home.watch.", "heard late");
        string drawn = File.ReadAllText(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")); foreach (string k in w.Home.Pieces.Select(p => "home_" + (p.IsBed ? "bed" : p.Id)).Concat("home_corner home_crack home_cups home_lantern_off home_bed_sprout home_bed_ripe item_charm_windkey item_ring_cogring".Split(' '))) Check(drawn.Contains("\"" + k + "\""), "not drawn: " + k);
    }
}
