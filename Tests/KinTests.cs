using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

/// <summary>Seven later companions: winning each of them, trust, a beast's own lightning, and riding.</summary>
static partial class CoreTests
{
    static readonly (string id, Place land)[] Later = { (CompanionsDef.Horse, Place.Plain), (CompanionsDef.Toad, Place.Plain), (CompanionsDef.Turtle, Place.Coast), (CompanionsDef.Rooster, Place.Town), (CompanionsDef.Deer, Place.Mount), (CompanionsDef.Pangolin, Place.Mount), (CompanionsDef.Carp, Place.Sky) };
    static readonly string[] Steeds = { CompanionsDef.Horse, CompanionsDef.Turtle, CompanionsDef.Deer, CompanionsDef.Carp };

    static GameFlow InLandOf(Place land, string seed = "w1", string save = "no-such-folder/slot.json") => land == Place.Mount ? OnMount(seed, save) : land == Place.Sky ? Aloft(seed, save) : Over(land, seed, save);
    static void HushAll(GameFlow f) { World w = f.World; w.PlayerHp = w.MaxHp; w.QiMilli = w.MaxQi * 1000; if (w.AtMount || w.AtSky) { for (int i = 0; i < w.LandMap.Lairs.Count; i++) w.LairDays[i] = w.Day; if (w.KeeperHere is GreatState k) k.Phase = GreatPhase.Down; } else { Hush3(f); if (w.InTown) w.TownMs = MsOf(w, TownHour.Day); } }
    static GameFlow NearLater(string id, string seed)
    {
        Place land = Later.First(x => x.id == id).land; GameFlow f = InLandOf(land, seed); World w = f.World; HushAll(f); Frames(f, 1); Vec2 home = w.BeastSpot(land, id), at = home;
        if (land == Place.Sky) { f.Press(GameAction.Ride); Check(w.Riding, "cannot fly: " + f.Message); w.PlayerPos = home + new Vec2(0, 1); f.Autopilot = Idle; Frames(f, 1); return f; }
        var ways = new WayFinder(w.LandMap.Ground, w.Floor, tuning.PlayerRadius);
        for (float away = 6; away > 3.5f && at.Equals(home); away -= 0.5f) for (int k = 0; k < 48; k++) { double a = k * Math.PI / 24; Vec2 p = home + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * away; if (p.X > 1 && p.Y > 1 && p.X < w.Floor.X - 1 && p.Y < w.Floor.Y - 1 && ways.Clear(p, home) && w.Beasts.Kinds.Where(o => o.Land == land && o.Id != id && !o.Roams && o.Bond != BondKind.Story).All(o => Vec2.Distance(p, w.BeastSpot(land, o.Id)) > away) && (land != Place.Coast || w.DepthAt(p) <= 0.02f)) { at = p; break; } }
        Stand(f, at); return f;
    }

    /// <summary>Hands that know what was on the screen a moment ago, and do what the hint says.</summary>
    static Func<World, PlayerInput> Willing(int lateMs)
    {
        var seen = new Queue<(WildMood mood, int way, Vec2 at, Vec2 facing, long from)>(); int said = 0; long nextMs = 0; var calls = new List<int>(); int shown = -1;
        return w =>
        {
            if (w.InTown) { w.Watch.Clear(); if (w.Hour != TownHour.Day) w.TownMs = 0; }
            Wildling b = w.Wild; var still = new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0) }; if (b == null) return still;
            seen.Enqueue((b.Mood, b.Way, b.Position, b.Facing, b.MoodFromMs)); while (seen.Count > lateMs / 10 + 1) seen.Dequeue(); var s = seen.Peek(); Vec2 to = b.Position - w.PlayerPos, move = Vec2.Zero; bool draw = false; Command press = Command.None;
            if (!b.Engaged && b.Def.Bond != BondKind.Swim) move = to;
            else switch (b.Def.Bond)
            {
                case BondKind.Buck: if (s.mood == WildMood.Hop && s.way >= 0) move = World.FourWays[(s.way + 2) % 4]; break;
                case BondKind.Breathe: draw = s.mood == WildMood.Play; break;
                case BondKind.Push: { Vec2 way = (b.Mark - b.Position).NormalizedOr(Vec2.Zero), behind = b.Position - way * 0.85f, off = behind - w.PlayerPos; bool set = Vec2.Dot(to.NormalizedOr(Vec2.Zero), way) > 0.96f; if (set) move = to; else if (Vec2.Dot(to, way) < 0.4f && to.Length < 1.3f) { var side = new Vec2(-way.Y, way.X); move = (Vec2.Dot(w.PlayerPos - b.Position, side) >= 0 ? side : side * -1) - way * 0.5f; } else move = off; break; }
                case BondKind.Chase: move = s.at - w.PlayerPos; if (to.Length < 2.2f && b.Mood == WildMood.Halt) press = Command.Dash; break;
                case BondKind.Echo:
                    if (b.Mood == WildMood.Hop) { if (b.Way != shown) { if (b.Way <= 0) calls.Clear(); if (b.Way >= 0) calls.Add(b.Calls[b.Way]); shown = b.Way; } said = 0; nextMs = w.TimeMs + lateMs + 300; }
                    else if (b.Mood == WildMood.Watch && w.TimeMs >= nextMs && said < calls.Count) { move = World.FourWays[calls[said]]; if (w.TimeMs >= nextMs + 120) { said++; nextMs = w.TimeMs + 120; } shown = -1; }
                    break;
                case BondKind.Dodge: if (s.mood == WildMood.Perk || s.mood == WildMood.Hop) { var side = new Vec2(-s.facing.Y, s.facing.X); if (w.TimeMs - s.from > 350 || s.mood == WildMood.Hop) move = side; } break;
                case BondKind.Swim: { if (!b.Engaged || to.Length > 2.2f) move = s.at - w.PlayerPos; break; }
            }
            return new PlayerInput { AimPoint = b.Position, Move = move.Length < 0.05f ? Vec2.Zero : move.NormalizedOr(Vec2.Zero), Draw = draw, Press = press };
        };
    }
    static double WooLater(GameFlow f, string id, Func<World, PlayerInput> hands) { World w = f.World; long from = w.TimeMs; f.Autopilot = hands; for (int i = 0; i < 9000 && w.CompanionOf(id) == null && !w.IsShy(id); i++) { if (w.AtSky) w.QiMilli = w.MaxQi * 1000; w.PlayerHp = w.MaxHp; f.Update(0.01); if (i % 50 == 25 && w.Wild != null && w.Wild.Engaged) { Whole(f.TrialLine); Whole(f.Message); } if (f.InteractPrompt != null) Whole(f.InteractPrompt); } f.Autopilot = Idle; return (w.TimeMs - from) / 1000.0; }

    static void KinSpots()
    {
        var shapes = new HashSet<string>();
        for (int n = 0; n < 20; n++)
        {
            World w = Started(seed: "map" + n).World;
            foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Town, Place.Sky, Place.Mount })
            {
                w.Place = land; WildMap g = w.LandMap.Ground; var spots = Later.Where(x => x.land == land).Select(x => w.BeastSpot(land, x.id)).ToList(); shapes.Add(land + string.Join(";", spots));
                if (land == Place.Sky) { Check(w.LandMap.Sky.Edge(spots[0]) > 0, "a fish on dry land in map" + n); continue; }
                Check(g.AllReached(spots, w.Floor, tuning.PlayerRadius), "cut off on " + land + " in map" + n);
                foreach (Vec2 at in spots) Check(!g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.5f) && g.Gates.Values.All(p => Vec2.Distance(p, at) > 2.5f) && w.LandMap.Lairs.All(l => Vec2.Distance(l.at, at) > 4), "on top of something on " + land + " in map" + n);
            }
        }
        Equal(100, shapes.Count, "every world the same");
        World one = Started(seed: "w1").World, two = Started(seed: "w1").World; one.BeastSpot(Place.Plain, CompanionsDef.Horse); Check(one.BeastSpot(Place.Plain, "weasel").Equals(two.BeastSpot(Place.Plain, "weasel")), "an older world moved");
    }

    static void KinBonds(int from, int to)
    {
        string told = "";
        foreach (var y in Later.Skip(from).Take(to - from))
        {
            int good = 0, slow = 0, idle = 0; double time = 0;
            for (int n = 0; n < 5; n++)
            {
                GameFlow f = NearLater(y.id, "w" + n); World w = f.World; Check(w.Wild != null && w.Wild.Def.Id == y.id, y.id + " is not there in w" + n + ": " + w.Wild?.Def.Id + " me " + w.PlayerPos + " it " + w.BeastSpot(y.land, y.id) + " hunted " + w.Hunted + " night " + w.NightOn + " array " + w.ArrayOn + " in " + w.Place + w.PlayerAlive); for (int i = 0; i < 400 && !w.HasMet(y.id); i++) f.Update(0.01); Check(w.HasMet(y.id), "never seen"); Whole(f.Message); Whole(f.BeastTodoLine); Check(f.BeastMarks().Any(m => m.found), "not on the map");
                double s = WooLater(f, y.id, Willing(200)); if (w.CompanionOf(y.id) != null) { good++; time += s; Equal(GameScreen.Talk, f.Screen, "nothing was said"); Whole(f.TalkLine); CloseBoard(f); Check(w.Walking.Def.Id == y.id && f.Bar.SlotOf(SkillBook.Beast) >= 0, "not at the side"); Frames(f, 2); Check(w.Wild?.Def.Id != y.id, "a second one"); }
                f = NearLater(y.id, "w" + n); WooLater(f, y.id, Willing(380)); if (f.World.CompanionOf(y.id) != null) slow++;
                // Hands that only walk up to it and then do nothing.
                f = NearLater(y.id, "w" + n); w = f.World; WooLater(f, y.id, x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Move = x.Wild == null || x.Wild.Engaged ? Vec2.Zero : (x.Wild.Position - x.PlayerPos).NormalizedOr(Vec2.Zero) }); if (w.CompanionOf(y.id) != null) idle++;
                else if (w.IsShy(y.id)) { Whole(f.Message); w.PassDays(1); Check(!w.IsShy(y.id), "never comes back"); }
            }
            told += y.id + " " + good + "/5 (" + (time / Math.Max(1, good)).ToString("0") + "s), chậm " + slow + "/5, đứng yên " + idle + "/5  "; Check(good >= 4 && idle == 0, y.id + ": " + good + " " + slow + " " + idle);
        }
        Console.WriteLine("      (" + told + ")");
    }

    static void KinOrders()
    {
        foreach (var y in Later) foreach (int stage in new[] { 1, 2, 3 })
        {
            World w = WithBeast("boar", y.id, stage == 1 ? 4 : 10, out GameFlow f); w.RehearseKin(y.id, stage == 1 ? 4 : 10, 0, stage == 3); Equal(stage, w.StageOf(w.Walking), "stage"); if (y.id == CompanionsDef.Deer) w.PlayerHp = w.MaxHp / 2; int hp = w.ShadeHp, mine = w.PlayerHp; var log = new List<GameEvent>();
            w.Tick(new PlayerInput { AimPoint = w.ShadePos, Press = Command.Beast }); log.AddRange(w.Events); Check(log.Any(e => e.Kind == EventKind.BeastOrdered), y.id + " did not go"); for (int i = 0; i < 900 && w.ShadeHere && w.Ally != AllyAct.Follow; i++) { if (y.id != CompanionsDef.Deer) w.PlayerHp = w.MaxHp; w.Tick(new PlayerInput { AimPoint = w.ShadePos }); log.AddRange(w.Events); }
            Check(w.ShadeHp < hp && w.Ally == AllyAct.Follow, y.id + " did nothing at " + stage + ": " + w.Ally); Check(w.AllyPos.IsFinite, "lost"); if (y.id == CompanionsDef.Deer) Check(log.Any(e => e.Kind == EventKind.BeastMends && e.Amount > 0), "mended nothing"); Check(w.Walking.Trust > 0, "fighting together means nothing");
        }
        // The turtle takes the blow.
        World t = WithBeast("boar", CompanionsDef.Turtle, 4, out _); t.Tick(new PlayerInput { AimPoint = t.ShadePos, Press = Command.Beast }); Run(t, 100); Check(t.TurtleGuards, "not in front"); int was = t.PlayerHp; t.DamagePlayer(20, "boar"); Equal(was, t.PlayerHp, "it hurt all the same"); t.DamagePlayer(20, "boar"); Check(t.PlayerHp < was, "for ever");
    }

    static void KinTrust()
    {
        GameFlow f = Over(Place.Plain, "w1"); World w = f.World; Hush3(f); Companion c = w.RehearseKin(CompanionsDef.Horse, 0, 0); Frames(f, 1); Equal(0, w.HeartsOf(c), "at once"); f.Press(GameAction.Beast); Choose(f, "ui.beast.stroke"); Whole(f.TalkLine); int trust = c.Trust; Check(trust > 0, "a hand means nothing"); Choose(f, "ui.beast.stroke"); Equal(trust, c.Trust, "twice a day"); CloseBoard(f);
        f.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos, Move = new Vec2((float)Math.Cos(x.TimeMs / 900.0), (float)Math.Sin(x.TimeMs / 900.0)) }; for (int i = 0; i < 6000; i++) { if (i % 500 == 0) Hush3(f); f.Update(0.01); } f.Autopilot = Idle; Check(c.Trust > trust, "walking together means nothing"); Frames(f, 2);
        var log = new List<string>(); for (int day = 0; day < 60 && w.HeartsOf(c) < 4; day++) { w.PassDays(1); Hush3(f); Frames(f, 1); w.Stroke(c); int h = w.HeartsOf(c); for (int i = 0; i < 3; i++) w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); } Equal(4, w.HeartsOf(c), "never friends"); for (int i = 1; i <= 4; i++) { Whole(f.T("ui.kin.trusts_" + i).Replace("{0}", "a")); Whole(f.T("ui.kin.next_" + i)); }
        // A friend acts by itself, one that trusts stands in front, once a day; and it asks for nothing.
        World b = WithBeast("boar", CompanionsDef.Weasel, 10, out _); b.RehearseKin(CompanionsDef.Weasel, 10, 100); int qi = b.MaxQi * 1000; var seen = Run(b, 6000, x => { x.PlayerHp = x.MaxHp; return new PlayerInput { AimPoint = x.ShadePos }; }); Check(seen.Any(e => e.Kind == EventKind.BeastOrdered && e.Amount == 1), "waits to be told"); 
        b = WithBeast("boar", CompanionsDef.Weasel, 10, out _); b.RehearseKin(CompanionsDef.Weasel, 10, 100); b.QiMilli = 0; b.Tick(new PlayerInput { AimPoint = b.ShadePos, Press = Command.Beast }); Check(b.Events.Any(e => e.Kind == EventKind.BeastOrdered), "still asks for qi");
        b = WithBeast("boar", CompanionsDef.Weasel, 10, out _); b.RehearseKin(CompanionsDef.Weasel, 10, 60); b.DamagePlayer(9999, "boar"); Check(b.PlayerAlive && b.PlayerHp > 0 && b.Walking.SavedDay == b.Day, "nobody stood in front"); 
    }

    static void KinCrossing()
    {
        foreach (string how in new[] { "done", "down", "left" })
        {
            GameFlow f = Over(Place.Plain, "w1"); World w = f.World; Hush3(f); Companion c = w.RehearseKin(CompanionsDef.Carp, 10, 60); Frames(f, 1); f.Press(GameAction.Beast); Whole(f.TalkLine); Check(!Offers(f, "ui.kin.cross"), "too early"); CloseBoard(f); w.PassDays(30); Equal(w.Beasts.Kin.DaoNeed, c.Dao, "sat for nothing"); Hush3(f); Stand(f, OpenSpot(w)); w.RehearseAlly(AllyAct.Follow); f.Press(GameAction.Beast); Check(f.TalkOptions.Count <= 6, "too many"); Whole(f.TalkLine); Choose(f, "ui.kin.cross"); Whole(f.TalkLine); Choose(f, "ui.kin.cross_yes"); Check(w.KinStorm != null && !w.IsSafePoint, "nothing came");
            int taken = 0; f.Autopilot = x =>
            {
                KinTrial t = x.KinStorm; if (t == null) return Idle(x); if (how == "down") return new PlayerInput { AimPoint = x.PlayerPos, Move = Vec2.Distance(x.PlayerPos, t.At) < 5 ? new Vec2(0, -1) : Vec2.Zero }; if (how == "left") return new PlayerInput { AimPoint = x.PlayerPos, Move = new Vec2(1, 0) };
                KinBolt hers = t.Bolts.Find(b => !b.AtPlayer), mine = t.Bolts.Find(b => b.AtPlayer); Vec2 go = Vec2.Zero; if (hers != null) go = hers.At - x.PlayerPos; else if (mine != null && Vec2.Distance(mine.At, x.PlayerPos) < 1.2f) go = (x.PlayerPos - mine.At).NormalizedOr(new Vec2(1, 0)); return new PlayerInput { AimPoint = x.PlayerPos, Move = go.Length < 0.1f ? Vec2.Zero : go.NormalizedOr(Vec2.Zero) };
            };
            string end = null; for (int i = 0; i < 3000 && end == null; i++) { f.Update(0.01); if (w.KinStorm != null) Whole(f.TrialLine); foreach (GameEvent e in w.Events) { if (e.Kind == EventKind.KinBoltTaken) taken++; if (e.Kind == EventKind.KinStormEnded) end = e.Tag; } } f.Autopilot = Idle;
            Equal(how, end, "how it ended"); Equal(how == "done" ? 3 : 2, w.StageOf(c), "what became of it"); if (how == "done") { Check(taken >= 4, "nobody stood in for it"); Whole(f.TalkLine); CloseBoard(f); Check(c.Dao == w.Beasts.Kin.DaoNeed, "dao"); f.Press(GameAction.Beast); Whole(f.TalkLine); Check(!Offers(f, "ui.kin.cross"), "twice"); CloseBoard(f); } else { Check(c.Dao < w.Beasts.Kin.DaoNeed, "for nothing"); Whole(f.Message); }
        }
        // The years pass for them as well.
        World y = Started(seed: "w1").World; Equal(0, y.WildAge, "at first"); y.PassDays(3600); Equal(1, y.WildAge, "after ten years"); y.PassDays(36000); Equal(2, y.WildAge, "after a hundred");
        GameFlow g = NearLater(CompanionsDef.Toad, "w1"); g.World.PassDays(36000); HushAll(g); Frames(g, 2); Whole(g.Message); WooLater(g, CompanionsDef.Toad, Willing(150)); Check(g.World.CompanionOf(CompanionsDef.Toad) is Companion old && g.World.StageOf(old) == 2, "still small");
    }
    static Vec2 OpenSpot(World w) { Vec2 best = w.PlayerPos; float room = 0; for (float x = 12; x < w.Floor.X - 12; x += 1.5f) for (float y = 9; y < w.Floor.Y - 9; y += 1.5f) { var at = new Vec2(x, y); float near = w.LandMap.Ground.Solid.Min(c => Vec2.Distance(c.Position, at) - c.Radius); if (near > room) { room = near; best = at; } } return best; }

    static void KinRides()
    {
        foreach (string id in Steeds)
        {
            Place land = Later.First(x => x.id == id).land; GameFlow f = InLandOf(id == CompanionsDef.Carp ? Place.Plain : land, "w1"); World w = f.World; HushAll(f); Frames(f, 1);
            w.RehearseKin(id, 0, 0); f.Press(GameAction.Steed); Check(w.Astride == null, "a young one"); Equal(f.T("ui.refused.steed_young"), f.Message, "why"); w.RehearseKin(id, 4, 0); f.Press(GameAction.Steed); Equal(f.T("ui.refused.steed_shy"), f.Message, "why"); w.RehearseKin(id, 4, 20); Realm needs = w.Beasts.Of(id).Steed.Realm; if (needs > w.Realm) { f.Press(GameAction.Steed); Check(w.Astride == null, "carries whoever comes"); Equal(f.T("ui.refused.steed_realm_" + (int)needs), f.Message, "why"); w.Realm = needs; } Stand(f, OpenSpot(w));
            Vec2 from = w.PlayerPos; f.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Move = new Vec2(1, 0) }; for (int i = 0; i < 50; i++) f.Update(0.01); float foot = Vec2.Distance(from, w.PlayerPos); Stand(f, from); f.Press(GameAction.Steed); Check(w.Astride?.Def.Id == id && !w.IsSafePoint, id + " will not carry: " + f.Message); Whole(f.Message); Whole(f.InteractPrompt); Equal(id == CompanionsDef.Carp, w.Riding, "in the air");
            from = w.PlayerPos; w.QiMilli = 40000; int qi = w.QiMilli; f.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Move = new Vec2(1, 0) }; for (int i = 0; i < 50; i++) f.Update(0.01); float rode = Vec2.Distance(from, w.PlayerPos); Check(rode > foot * 1.1f, id + " is no faster: " + rode + " against " + foot); Check(w.QiMilli >= qi, "it costs qi"); f.Autopilot = Idle; Frames(f, 2);
            w.Tick(new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0), Move = new Vec2(1, 0), Press = Command.Dash }); Check(w.Bursting, id + " has no burst"); int hp = w.PlayerHp; w.DamagePlayer(5, "x"); Equal(id == CompanionsDef.Horse, w.PlayerHp < hp, "what lands in a burst"); 
            if (id == CompanionsDef.Horse) { Check(w.Astride == null, "sits through a blow"); w.RehearseKin(id, 4, 20); w.PlayerHp = w.MaxHp; Frames(f, 60); f.Press(GameAction.Steed); } else for (int i = 0; i < 200; i++) f.Update(0.01);
            Check(w.Astride != null, "gone"); f.Press(GameAction.Interact); Check(w.Astride == null && !w.Riding && w.IsSafePoint, "stuck up there"); Check(w.LandMap.Ground.Solid.All(c => Vec2.Distance(c.Position, w.PlayerPos) > c.Radius), "down inside a rock"); Frames(f, 2); f.Press(GameAction.Steed); f.Update(0.01); w.Tick(new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0), Press = Command.Slash }); Check(w.Astride == null && w.Action == PlayerAction.SlashWindup, id + " in the way of the sword");
        }
        // The horse goes through a foe, the deer over a rock, the turtle does not drown, and nobody rides in town.
        World r = WithBeast("boar", CompanionsDef.Horse, 4, out GameFlow rf); string whyNot = r.ToggleSteed(); if (whyNot == null) Check(r.Astride != null, "nothing said"); else Whole(rf.T("ui.refused." + whyNot));
        GameFlow d = InLandOf(Place.Mount); World m = d.World; HushAll(d); m.RehearseKin(CompanionsDef.Deer, 4, 20); var wall = m.LandMap.Ground.Solid.OrderBy(c => Vec2.Distance(c.Position, m.Floor * 0.5f)).First(); Stand(d, new Vec2(wall.Position.X, wall.Position.Y - wall.Radius - 0.4f)); d.Press(GameAction.Steed); Check(m.Astride != null, "on: " + d.Message); m.Tick(new PlayerInput { AimPoint = wall.Position, Move = new Vec2(0, 1), Press = Command.Dash }); for (int i = 0; i < 90; i++) m.Tick(new PlayerInput { AimPoint = wall.Position }); Check(m.LandMap.Ground.Solid.All(c => Vec2.Distance(c.Position, m.PlayerPos) >= c.Radius + 0.25f), "came down inside a rock");
        GameFlow s = Over(Place.Coast); World q = s.World; StillSea(q); q.RehearseKin(CompanionsDef.Turtle, 4, 20); q.Realm = Realm.Foundation; Vec2 low = q.LandMap.Ground.Points.Values.OrderBy(p => q.LandMap.Tide.HeightAt(p)).First(); Stand(s, low); s.Press(GameAction.Steed); q.WaitTide(TidePhase.High); for (int i = 0; i < 3000; i++) { StillLairs(q); s.Update(0.01); } Check(q.AtCoast && q.Astride != null && q.Going == 0, "swept away on a turtle");
        GameFlow t = Streets(); World u = t.World; u.RehearseKin(CompanionsDef.Horse, 4, 20); u.TownMs = 0; u.Watch.Clear(); t.Press(GameAction.Steed); Check(u.Astride == null, "in town"); Equal(t.T("ui.refused.steed_town"), t.Message, "why");
        // Through a gate the beast comes along.
        GameFlow h = Over(Place.Plain); World v = h.World; Hush3(h); v.RehearseKin(CompanionsDef.Horse, 4, 20); Stand(h, v.LandMap.Ground.Gates[Place.Coast]); h.Press(GameAction.Steed); Check(v.Astride != null, "at the gate: " + h.Message); h.Press(GameAction.Interact); Check(v.AtCoast && v.Astride != null, "left at the gate: " + v.Place);
    }
    static void StillLairs(World w) { for (int i = 0; i < w.LandMap.Lairs.Count; i++) w.LairDays[i] = w.Day; }

    static void KinWords()
    {
        GameFlow f = Over(Place.Plain); World w = f.World; var ids = Later.Select(x => x.id).ToArray();
        foreach (string id in ids) { foreach (string k in new[] { "kind.", "names.", "does.", "full.", "found.", "plays.", "joined.", "todo.", "look.{0}_0", "look.{0}_1", "look.{0}_2", "stroke.{0}_0", "stroke.{0}_1", "stroke.{0}_2_0", "stroke.{0}_2_1", "stroke.{0}_2_2", "grew.{0}_1", "grew.{0}_2" }) Whole(f.T("ui.beast." + (k.Contains("{") ? k.Replace("{0}", id) : k + id))); Whole(f.T("talk.beastkeeper.where_" + id)); foreach (string n in f.T("ui.beast.names." + id).Split('|')) Check(FactionCatalog.Problem(n, new string[0]) == null, "not a name: " + n); }
        foreach (string id in ids.Concat(AllBeasts)) { Whole(f.T("ui.kin.look." + id)); Whole(f.T("ui.kin.risen." + id)); w.RehearseKin(id, 10, 100, true); Whole(f.NoteOf(SkillBook.Find(SkillBook.Beast))); }
        foreach (string k in new[] { "thrown", "hushed", "tide", "roof", "bowed", "won", "struck", "splashed", "clouds" }) Whole(f.T("ui.beast.fled_" + k)); foreach (string k in new[] { "none", "young", "shy", "sword", "here", "town", "nether", "sky", "laden", "fight" }) Whole(f.T("ui.refused.steed_" + k)); foreach (string id in Steeds) { Whole(f.T("ui.steed.up." + id)); Whole(f.T("ui.steed.does." + id)); } foreach (string k in new[] { "ui.steed.first", "ui.steed.thrown", "ui.ride.hit_carp", "ui.prompt.dismount", "ui.prompt.jump_off" }) Whole(f.T(k));
        // The book and the pages of many.
        Hush3(f); Frames(f, 1); f.Press(GameAction.Beast); Whole(f.TalkLine); Choose(f, "ui.beast.others"); for (int page = 0; page < 5; page++) { Check(f.TalkOptions.Count <= 6, "too many"); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); Choose(f, "ui.beast.more"); } Choose(f, "ui.beast.book"); Whole(f.TalkLine); Check(f.TalkLine.Contains("10") && !f.TalkLine.Contains(f.T("ui.beast.kind.dog")), "the book tells too much"); CloseBoard(f);
        GameFlow g = Over(Place.Plain); Hush3(g); g.World.Hear("beast.met.raintoad"); Frames(g, 1); g.Press(GameAction.Beast); Whole(g.TalkLine); CloseBoard(g);
        var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3])); var missing = KinSprites().Where(n => !drawn.Contains(n)).ToList(); Check(missing.Count == 0, "not drawn: " + string.Join(", ", missing.Take(8)));
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"rooster\"", "\"id\": \"raintoad\"", "two of one"); Bad("\"bond\": \"Swim\"", "\"bond\": \"Chase\"", "another way"); Bad("\"heart2\": 25", "\"heart2\": 5", "friends before they are used to it"); Bad("\"burst\": \"Leap\"", "\"burst\": \"Fly\"", "no such burst"); Bad("\"lockMs\": 600", "\"lockMs\": 990", "never sure"); Bad("\"buckLessMs\": 60", "\"buckLessMs\": 200", "too quick");
    }
    static IEnumerable<string> KinSprites()
    {
        foreach (string id in AllBeasts) foreach (string pose in new[] { "sit", "walk_0", "walk_1", "act" }) yield return "beast_" + id + "_3_" + pose;
        foreach (var y in Later) for (int s = 0; s < 4; s++) foreach (string pose in new[] { "sit", "walk_0", "walk_1", "act" }) yield return "beast_" + y.id + "_" + s + "_" + pose;
        foreach (string id in Steeds) for (int s = 1; s < 4; s++) foreach (string pose in new[] { "run_0", "run_1" }) yield return "beast_" + id + "_" + s + "_" + pose;
        yield return "beast_pool";
    }

    static void KinSaved() => WithStore(store =>
    {
        // Written by the version before, with two companions that nobody had counted the trust of.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v29.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.Companions.Count == 2 && w.Walking.Def.Id == CompanionsDef.Otter && w.CompanionOf(CompanionsDef.Weasel).Trust > 0 && w.CompanionOf(CompanionsDef.Weasel).Name == "Rơm Vàng", "who was there");
        w.RehearseKin(CompanionsDef.Horse, 10, 77, true).StrokeDay = w.Day; w.RehearseKin(CompanionsDef.Toad, 10, 30, false, 13); CloseBoard(f); Hush3(f); Frames(f, 1); w.GreatHere.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving"); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); w = f.World; Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed");
        Check(w.CompanionOf(CompanionsDef.Horse) is Companion c && c.Formed && c.Trust == 77 && c.StrokeDay == w.Day && w.CompanionOf(CompanionsDef.Toad).Dao == 13, "what it thinks of us"); void Bad(string from, string to, string what) { Check(text.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(text.Replace(from, to), tuning, wind, WithArts(), Words()), what); } Bad("\"trust\": 77", "\"trust\": 777", "more than all"); Bad("\"dao\": 13", "\"dao\": 1300", "more than all");
    });
}
