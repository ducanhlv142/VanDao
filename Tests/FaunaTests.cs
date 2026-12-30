using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao;
using VanDao.Core;

/// <summary>Beasts out of the old stories, the four that keep something, small animals that come for food, and whatever else lives out there.</summary>
static partial class CoreTests
{
    static readonly (string id, Place land)[] Fabled = { (CompanionsDef.Fox, Place.Plain), (CompanionsDef.Unicorn, Place.Plain), (CompanionsDef.Sleipnir, Place.Plain), (CompanionsDef.Phoenix, Place.Coast), (CompanionsDef.Pegasus, Place.Coast), (CompanionsDef.Tiger, Place.Mount), (CompanionsDef.Wolf, Place.Mount), (CompanionsDef.Griffin, Place.Mount), (CompanionsDef.Dragon, Place.Sky), (CompanionsDef.Kunpeng, Place.Sky), (CompanionsDef.EmberFox, Place.Plain), (CompanionsDef.NightFox, Place.Town), (CompanionsDef.FrostFox, Place.Mount), (CompanionsDef.BlossomFox, Place.Coast), (CompanionsDef.JadeFox, Place.Mount), (CompanionsDef.GoldFox, Place.Coast), (CompanionsDef.GoldDragon, Place.Sky), (CompanionsDef.WhiteDragon, Place.Coast), (CompanionsDef.RedDragon, Place.Plain), (CompanionsDef.BlackDragon, Place.Mount), (CompanionsDef.YingLong, Place.Sky), (CompanionsDef.Wyrm, Place.Mount), (CompanionsDef.FrostWyrm, Place.Coast), (CompanionsDef.BlackWarrior, Place.Coast), (CompanionsDef.Elephant, Place.Plain), (CompanionsDef.RedMane, Place.Mount), (CompanionsDef.Nghe, Place.Town), (CompanionsDef.LacBird, Place.Coast), (CompanionsDef.RainbowDeer, Place.Mount), (CompanionsDef.Quetzal, Place.Sky) };
    static readonly (string id, Place land)[] Pets = { (CompanionsDef.Rabbit, Place.Plain), (CompanionsDef.Duckling, Place.Coast), (CompanionsDef.Tabby, Place.Town), (CompanionsDef.Panda, Place.Mount), (CompanionsDef.Capybara, Place.Coast), (CompanionsDef.Owlet, Place.Town), (CompanionsDef.Hedgehog, Place.Plain) };
    static readonly Place[] Kept = { Place.Plain, Place.Coast, Place.Mount, Place.Nether };

    static GameFlow NearFabled(string id, bool grown, string seed)
    {
        Place land = Fabled.First(x => x.id == id).land; GameFlow f = InLandOf(land, seed); World w = f.World; HushAll(f); w.RehearseRare(id, grown); Vec2 home = w.BeastSpot(land, id), at = home + new Vec2(-5, 0);
        if (land == Place.Sky) { f.Press(GameAction.Ride); Check(w.Riding, "cannot fly: " + f.Message); w.PlayerPos = home + new Vec2(0, 1); f.Autopilot = Idle; Frames(f, 1); return f; }
        for (int k = 0; k < 24; k++) { double a = k * Math.PI / 12; Vec2 p = home + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * 5; if (p.X > 1 && p.Y > 1 && p.X < w.Floor.X - 1 && p.Y < w.Floor.Y - 1 && w.LineClear(p, home) && !w.IsSunk(p) && !w.LandMap.Ground.Solid.Exists(c => Vec2.Distance(c.Position, p) < c.Radius + 0.4f)) { at = p; break; } }
        Stand(f, at); return f;
    }
    static GameFlow Kept1(Place land, float away = 6, string seed = "w1", string save = "no-such-folder/slot.json")
    {
        GameFlow f = land == Place.Nether ? OverThere(seed, save) : InLandOf(land, seed, save); World w = f.World; f.Autopilot = Idle; if (land == Place.Nether) Still(f); else { HushAll(f); Frames(f, 1); } MeetKeeper(f, away); return f;
    }
    static void MeetKeeper(GameFlow f, float away) { World w = f.World; w.KeeperHere.Phase = GreatPhase.Abroad; w.PlayerHp = w.MaxHp; w.RehearseQi(); w.RehearseKeeper(away); Frames(f, 1); Check(w.FightsGreat && w.Fought.Def.Keeps && w.Shade == ShadePhase.Idle, "nobody keeps anything in " + w.Place + ": " + w.Foe?.Id + " " + w.Shade + " at " + Vec2.Distance(w.PlayerPos, w.WardSpot(w.Place))); }

    static void FaunaSpots()
    {
        var shapes = new HashSet<string>(); long worst = 0; var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int n = 0; n < 12; n++)
        {
            World w = Started(seed: "map" + n).World;
            foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Town, Place.Sky, Place.Mount, Place.Nether })
            {
                w.Place = land; WildMap g = w.LandMap.Ground; string where = " on " + land + " in map" + n; var spots = new List<Vec2>();
                foreach (var y in Fabled.Where(x => x.land == land)) { w.RehearseRare(y.id, true); Vec2 at = w.BeastSpot(land, y.id); if (land == Place.Sky) { Check(w.LandMap.Sky.Edge(at) > 0, "over dry land" + where); shapes.Add(land + "" + at); } else spots.Add(at); }
                if (w.KeeperHere != null) { long t = clock.ElapsedMilliseconds; spots.Add(w.WardSpot(land)); worst = Math.Max(worst, clock.ElapsedMilliseconds - t); }
                if (spots.Count == 0) continue;
                shapes.Add(land + string.Join(";", spots)); Check(g.AllReached(spots, w.Floor, tuning.PlayerRadius), "cut off" + where);
                foreach (Vec2 at in spots) Check(!g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.5f) && g.Gates.Values.All(p => Vec2.Distance(p, at) > 4) && w.LandMap.Lairs.All(l => Vec2.Distance(l.at, at) > 4), "on top of something" + where);
            }
        }
        Check(shapes.Count >= 12 * 5, "every world the same: " + shapes.Count); Console.WriteLine("      (tìm chỗ boss lâu nhất " + worst + " ms)");
        World one = Started(seed: "w1").World, two = Started(seed: "w1").World; one.Place = two.Place = Place.Plain; one.WardSpot(Place.Plain); Check(one.BeastSpot(Place.Plain, "weasel").Equals(two.BeastSpot(Place.Plain, "weasel")) && one.FeudCamp("flagmaker").Equals(two.FeudCamp("flagmaker")), "an older world moved");
    }

    static void RareLuck()
    {
        int days = 0, cubs = 0, grown = 0; var who = new HashSet<string>();
        for (int n = 0; n < 6; n++) { World w = Started(seed: "luck" + n).World; w.Place = n % 2 == 0 ? Place.Plain : Place.Mount; for (int d = 0; d < 400; d++) { days++; if (w.RareToday is CompanionDef k) { who.Add(k.Id); if (w.RareIsGrown) grown++; else cubs++; } w.PassDays(1); } }
        double c = 100.0 * cubs / days, g = 100.0 * grown / days; Console.WriteLine("      (con non " + c.ToString("0.0") + "% số ngày, con lớn " + g.ToString("0.0") + "%, gặp " + who.Count + " loài)"); Check(c > 2 && c < 7 && g > 7 && g < 16 && who.Count >= 9, "luck is off: " + c + " " + g + " " + who.Count);
        World s = Started(seed: "luck").World; s.Place = Place.Plain; int plain = s.CubChance(Place.Plain); s.KeeperHere.Phase = GreatPhase.Slain; s.KeeperHere.Day = s.Day; Equal(plain + s.Fauna.LuckPercent, s.CubChance(Place.Plain), "nothing rubs off"); s.PassDays(s.Fauna.LuckDays + 1); Equal(plain, s.CubChance(Place.Plain), "luck for ever"); Check(s.KeeperHere.Phase == GreatPhase.Slain, "back at once"); s.PassDays(s.Fauna.KeeperDays); Equal(GreatPhase.Abroad, s.KeeperHere.Phase, "nothing ever lies there again");
        // A grown one does not look at whoever has not formed a core. A cub does not know yet that it should not.
        GameFlow f = NearFabled(CompanionsDef.Fox, true, "w1"); World v = f.World; Check(v.RareTooProud && v.RareSeen, "takes anybody"); f.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos, Move = x.Wild == null ? Vec2.Zero : (x.Wild.Position - x.PlayerPos).NormalizedOr(Vec2.Zero) }; bool said = false; for (int i = 0; i < 500; i++) { f.Update(0.01); said |= f.Message == f.T("ui.rare.proud"); } Check(said && !v.Wild.Engaged && v.CompanionOf(CompanionsDef.Fox) == null, "nothing said"); Check(f.FaunaMarks().Any(m => m.rare), "not on the map");
        v.Realm = Realm.Core; Check(!v.RareTooProud, "still too proud");
        // It says something is about before anybody can see it.
        f = InLandOf(Place.Plain); v = f.World; HushAll(f); v.RehearseRare(CompanionsDef.Unicorn, false); Vec2 home = v.BeastSpot(Place.Plain, CompanionsDef.Unicorn); Stand(f, Clear(v, home + (v.Floor * 0.5f - home).NormalizedOr(new Vec2(1, 0)) * 16)); Whole(f.Message); Check(f.Message.Contains(f.T("ui.dir." + v.DirectionTo(home))), "no word of it: " + f.Message);
    }

    static void RareBonds(int from, int to)
    {
        string told = "";
        foreach (var y in Fabled.Skip(from).Take(to - from))
        {
            int good = 0, slow = 0; double time = 0;
            for (int n = 0; n < 4; n++)
            {
                bool grown = n % 2 == 1; GameFlow f = NearFabled(y.id, grown, "w" + n); World w = f.World; if (grown) w.Realm = Realm.Core; Check(w.Wild?.Def.Id == y.id, y.id + " is not there in w" + n + ": " + w.Wild?.Def.Id); for (int i = 0; i < 300 && !w.HasMet(y.id); i++) f.Update(0.01); Check(w.HasMet(y.id), "never seen"); Whole(f.Message);
                double s = WooLater(f, y.id, Willing(200));
                if (w.CompanionOf(y.id) is Companion c) { good++; time += s; Equal(GameScreen.Talk, f.Screen, "nothing was said"); Whole(f.TalkLine); CloseBoard(f); Equal(grown ? 1 : 0, w.StageOf(c), "how old"); Check(w.RareToday == null, "a second one"); }
                f = NearFabled(y.id, false, "w" + n); WooLater(f, y.id, Willing(380)); if (f.World.CompanionOf(y.id) != null) slow++;
            }
            GameFlow g = NearFabled(y.id, false, "w1"); World v = g.World; WooLater(g, y.id, x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Move = x.Wild == null || x.Wild.Engaged ? Vec2.Zero : (x.Wild.Position - x.PlayerPos).NormalizedOr(Vec2.Zero) }); Check(v.CompanionOf(y.id) == null, y.id + " takes whoever does nothing");
            if (v.IsShy(y.id)) { Check(v.LastFledRare, "not one of them"); Equal(g.T("ui.rare.fled"), g.Message, "how it left"); }
            told += y.id + " " + good + "/4 (" + (time / Math.Max(1, good)).ToString("0") + "s), chậm " + slow + "/4  "; Check(good >= 3, y.id + ": " + good + " " + slow);
        }
        Console.WriteLine("      (" + told + ")");
    }

    static void RareSide()
    {
        foreach (var y in Fabled) foreach (int stage in new[] { 1, 2, 3 })
        {
            World w = WithBeast("boar", y.id, 0, out GameFlow f); int full = w.Beasts.Need(w.Beasts.Of(y.id), 1); w.RehearseKin(y.id, stage == 1 ? w.Beasts.Need(w.Beasts.Of(y.id), 0) : full, 0, stage == 3); Equal(stage, w.StageOf(w.Walking), "stage"); w.PlayerHp = w.MaxHp / 2; int hp = w.ShadeHp; var log = new List<GameEvent>();
            w.Tick(new PlayerInput { AimPoint = w.ShadePos, Press = Command.Beast }); log.AddRange(w.Events); Check(log.Any(e => e.Kind == EventKind.BeastOrdered), y.id + " did not go"); for (int i = 0; i < 900 && w.ShadeHere && w.Ally != AllyAct.Follow; i++) { w.PlayerHp = Math.Max(w.PlayerHp, w.MaxHp / 2); w.Tick(new PlayerInput { AimPoint = w.ShadePos }); log.AddRange(w.Events); }
            Check(w.ShadeHp < hp && (w.Ally == AllyAct.Follow || !w.ShadeHere || w.ShadeHp <= 0), y.id + " did nothing at " + stage + ": " + w.Ally);
        }
        // Raised from a cub it takes three times as long, and then it carries. A horse carries anybody.
        foreach (var y in Fabled)
        {
            GameFlow f = InLandOf(Place.Plain); World w = f.World; HushAll(f); Frames(f, 1); CompanionDef d = w.Beasts.Of(y.id); Check(w.Beasts.Need(d, 0) == 3 * w.Beasts.Need(w.Beasts.Of(CompanionsDef.Horse), 0), "in a hurry"); w.RehearseKin(y.id, w.Beasts.Need(d, 0) - 1, 100); f.Press(GameAction.Steed); Check(w.Astride == null && f.Message == f.T("ui.refused.steed_young"), "a cub carries"); w.RehearseKin(y.id, w.Beasts.Need(d, 0), 100); Equal(Realm.Qi, w.Realm, "who raised it"); Stand(f, OpenSpot(w)); f.Press(GameAction.Steed); Check(w.Astride?.Def.Id == y.id, y.id + " will not carry whoever raised it: " + f.Message); Equal(d.Steed.Burst == BurstKind.Soar, w.Riding, "in the air"); Whole(f.Message);
            Vec2 from = w.PlayerPos; f.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Move = new Vec2(1, 0) }; for (int i = 0; i < 60; i++) f.Update(0.01); Check(Vec2.Distance(from, w.PlayerPos) > 2.2f, y.id + " is slow: " + Vec2.Distance(from, w.PlayerPos)); w.Tick(new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0), Move = new Vec2(1, 0), Press = Command.Dash }); Check(w.Bursting, y.id + " has no burst");
        }
    }

    static void PetsCome()
    {
        foreach (var y in Pets)
        {
            GameFlow f = InLandOf(y.land); World w = f.World; HushAll(f); if (y.land == Place.Town) w.TownMs = MsOf(w, TownHour.Day); Frames(f, 1); FaunaDef d = w.Fauna.Kinds.Find(k => k.Kind == y.id); Critter c = w.Critters.First(x => x.Def == d);
            // Running at it does not help.
            Vec2 side = Clear(w, c.Position + new Vec2(2.4f, 0)); w.PlayerPos = side; w.Watch.Clear(); w.Critters.RemoveAll(x => x.Pack != c.Pack && x.Def == d); f.Autopilot = x => new PlayerInput { AimPoint = c.Position, Move = (c.Position - x.PlayerPos).NormalizedOr(Vec2.Zero) }; for (int i = 0; i < 80 && c.Mood != FaunaMood.Flee; i++) f.Update(0.01); Equal(FaunaMood.Flee, c.Mood, y.id + " waits for whoever runs at it"); f.Autopilot = Idle; for (int i = 0; i < 400; i++) { w.Watch.Clear(); f.Update(0.01); }
            // Sitting still does.
            w.PlayerPos = Clear(w, c.Position + new Vec2(1.6f, 0)); bool said = false; string prompt = null; for (int i = 0; i < 2500 && prompt == null; i++) { w.Watch.Clear(); w.PlayerHp = w.MaxHp; f.Update(0.01); said |= w.Critters.Any(x => x.Mood == FaunaMood.Curious); if (w.WildThing == "critter." + y.id) prompt = f.InteractPrompt; } Check(said && prompt != null, y.id + " never came: " + c.Mood + " " + Vec2.Distance(c.Position, w.PlayerPos) + " safe" + w.IsSafePoint + " walk" + w.CanWalk + " " + w.Place + " " + f.Screen + " hurt" + w.PlayerHp + w.Action + w.OnWild + w.Riding + w.InTrial + (w.Wild != null) + " " + w.WildThing); Whole(f.Message); Whole(prompt);
            w.Bag.RemoveAll(i => i.Def.Heal > 0 || i.Def.Id == w.Beasts.Of(y.id).Food); f.Update(0.01); if (w.MorselFor(y.id) == null) { Whole(f.InteractPrompt); f.Press(GameAction.Interact); Equal(f.T("ui.pet.nothing"), f.Message, "an empty hand"); }
            Carry(f, w.Beasts.Of(y.id).Food); f.Update(0.01); Whole(f.InteractPrompt); int bag = w.Bag.Count; f.Press(GameAction.Interact); Check(w.CompanionOf(y.id) != null && w.Bag.Count == bag - 1, y.id + " ate and left"); f.Update(0.01); Equal(GameScreen.Talk, f.Screen, "nothing was said"); Whole(f.TalkLine); CloseBoard(f); Frames(f, 3); Check(!w.Critters.Exists(x => x.Mood == FaunaMood.Curious && x.Def == d), "another one");
            f.Press(GameAction.Steed); Check(w.Astride == null, "riding a " + y.id); foreach (int g in new[] { 0, 10 }) { w.RehearseKin(y.id, g, 100); f.Press(GameAction.Beast); Whole(f.TalkLine); CloseBoard(f); }
            World b = WithBeast("boar", y.id, 0, out GameFlow h); h.Autopilot = x => new PlayerInput { AimPoint = x.ShadePos }; int hp = b.ShadeHp; b.Tick(new PlayerInput { AimPoint = b.ShadePos, Press = Command.Beast }); Check(b.ShadeHp == hp && b.Ally == AllyAct.Follow && b.Events.Any(e => e.Kind == EventKind.CommandRefused && e.Tag == "beast_small"), y.id + " goes to war");
        }
    }

    static void WildLife()
    {
        string told = "";
        foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Town, Place.Mount, Place.Sky })
        {
            GameFlow f = InLandOf(land); World w = f.World; Frames(f, 1); var kinds = w.Critters.Select(c => c.Def.Id).Distinct().ToList(); told += land + " " + w.Critters.Count + " con/" + kinds.Count + " loài  "; if (land == Place.Sky) foreach (Critter c in w.Critters) c.Home = c.Position = w.PlayerPos + new Vec2(3, 2); Check(w.Critters.Count >= (land == Place.Sky ? 3 : 8) && kinds.Count >= 2, "empty: " + land); Check(kinds.Count == w.Fauna.Kinds.Count(k => k.Lands.Contains(land)), "somebody is missing on " + land + ": " + string.Join(",", kinds));
            // They live: some of them go somewhere, none goes into a stone.
            HushAll(f); var was = w.Critters.ToDictionary(c => c, c => c.Position); Critter near = w.Critters[w.Critters.Count / 2]; if (land != Place.Sky) w.PlayerPos = Clear(w, near.Position + new Vec2(4, 0)); f.Autopilot = Idle; for (int i = 0; i < 1500; i++) { w.Watch.Clear(); w.PlayerHp = w.MaxHp; if (land != Place.Sky) f.Update(0.01); else w.Tick(Idle(w)); } Check(w.Critters.Any(c => was.TryGetValue(c, out Vec2 p) && Vec2.Distance(p, c.Position) > 0.5f), "stuffed animals on " + land);
            foreach (Critter c in w.Critters) Check(c.Position.IsFinite && (c.Def.Air || !w.Columns.Any(o => Vec2.Distance(o.Position, c.Position) < o.Radius - 0.05f)), c.Def.Id + " in a stone");
            int day = w.Day; if (land != Place.Town) { w.PassDays(1); Frames(f, 1); Check(w.Critters.Count > 0, "gone in the morning"); }
        }
        Console.WriteLine("      (" + told + ")");
        // A pack goes for whoever is weak, one at a time, and it can be seen coming.
        Func<World, PlayerInput> dodge = w => { Critter c = w.Critters.Find(x => x.Mood == FaunaMood.Crouch || x.Mood == FaunaMood.Pounce); return c == null || TimeOf(w, c) < 250 && c.Mood == FaunaMood.Crouch ? Idle(w) : new PlayerInput { AimPoint = c.Position, Move = new Vec2(-c.Facing.Y, c.Facing.X) }; };
        foreach (string id in new[] { "greywolf", "stormleopard" })
        {
            Place land = id == "greywolf" ? Place.Plain : Place.Mount; GameFlow At(out World w, out List<Critter> pack) { GameFlow f = InLandOf(land); w = f.World; if (land == Place.Plain) { Calm(w); Tame(w); } if (w.KeeperHere != null) w.KeeperHere.Phase = GreatPhase.Slain; w.LairDays.Clear(); Frames(f, 1); World v = w; Critter c = w.Critters.First(x => x.Def.Id == id); pack = w.Critters.FindAll(x => x.Pack == c.Pack); w.Critters.RemoveAll(x => x.Pack != c.Pack); foreach (Critter o in pack) { o.CalmUntilMs = 0; } w.PlayerPos = OpenSpot(w); Vec2 at = w.PlayerPos; int k = 0; foreach (Critter o in pack) { o.Home = at; o.Position = at + new Vec2(3.4f, k++ * 0.6f - 0.6f); } w.PlayerHp = w.MaxHp; return f; }
            GameFlow still = At(out World s, out var them); int hp = s.PlayerHp; bool howl = false; string heard = ""; int most = 0; for (int i = 0; i < 900 && s.PlayerHp == hp; i++) { still.Update(0.01); howl |= still.Message == still.T("ui.fauna.wakes." + id); if (still.Message != null && !heard.Contains(still.Message)) heard += still.Message + "; "; most = Math.Max(most, them.Count(c => c.Mood == FaunaMood.Crouch || c.Mood == FaunaMood.Pounce)); } Check(howl && s.PlayerHp == hp - them[0].Def.Damage && most == 1, id + " does nothing to whoever stands there: " + s.PlayerHp + "/" + hp + " " + howl + heard + " " + most + " " + string.Join(",", them.Select(c => c.Mood)));
            GameFlow quick = At(out World q, out them); hp = q.PlayerHp; quick.Autopilot = dodge; int leaps = 0; var before = FaunaMood.Graze; for (int i = 0; i < 2500; i++) { quick.Update(0.01); FaunaMood now = them.Exists(c => c.Mood == FaunaMood.Pounce) ? FaunaMood.Pounce : FaunaMood.Stalk; if (now == FaunaMood.Pounce && before != now) leaps++; before = now; } Check(leaps >= 3 && q.PlayerHp >= hp - them[0].Def.Damage, id + " cannot be dodged: " + (hp - q.PlayerHp) + " in " + leaps);
            GameFlow blade = At(out World b, out them); int size = them.Count; blade.Autopilot = x => { x.PlayerHp = x.MaxHp; Critter c = x.Critters.Where(o => o.Mood != FaunaMood.Down).OrderBy(o => Vec2.Distance(o.Position, x.PlayerPos)).FirstOrDefault(); return c == null ? Idle(x) : new PlayerInput { AimPoint = c.Position, Move = Vec2.Distance(c.Position, x.PlayerPos) > 1.2f ? (c.Position - x.PlayerPos).NormalizedOr(Vec2.Zero) : Vec2.Zero, Press = Vec2.Distance(c.Position, x.PlayerPos) < 1.7f ? Command.Slash : Command.None }; }; int down = 0; for (int i = 0; i < 3000; i++) { blade.Update(0.01); down = Math.Max(down, size - b.Critters.Count(c => c.Mood != FaunaMood.Down)); } Check(down >= Math.Max(1, size - 1), id + " cannot be driven off: " + down + " of " + size);
            GameFlow feared = At(out World p, out them); p.Realm = (Realm)Math.Min(3, them[0].Def.Fears); hp = p.PlayerHp; for (int i = 0; i < 600; i++) feared.Update(0.01); Check(p.PlayerHp == hp, id + " bites whoever it should fear"); 
            // Being bitten to death out there is being found, as ever.
            GameFlow dead = At(out World z, out them); z.PlayerHp = 1; int d = z.Day; for (int i = 0; i < 900 && z.PlayerHp <= 1; i++) dead.Update(0.01); Check(z.PlayerAlive && z.PlayerHp > 1 && z.Day >= d, "nobody came"); Whole(dead.Message);
        }
        // Herbs, insight and those who sit are left alone, and an emptied land is quiet.
        GameFlow t = InLandOf(Place.Plain); HushAll(t); World u = t.World; Frames(t, 1); foreach (Critter c in u.Critters.Where(c => c.Def.Fierce)) { c.Home = c.Position = u.PlayerPos + new Vec2(3, 0); } int whole = u.PlayerHp; for (int i = 0; i < 1200; i++) t.Update(0.01); Equal(whole, u.PlayerHp, "bitten where nothing lives any more");
    }
    static long TimeOf(World w, Critter c) => w.TimeMs - c.FromMs;

    static void KeeperMeets()
    {
        foreach (Place land in Kept)
        {
            GameFlow f = Kept1(land, 12); World w = f.World; GreatDef d = w.KeeperHere.Def; string id = d.Id; Check(f.Message == f.T("ui.great." + id + ".near"), "nothing goes quiet: " + f.Message + " | " + Vec2.Distance(w.PlayerPos, w.ShadePos) + " " + string.Join(",", w.Events.Select(e => e.Kind))); Check(w.IsSafePoint, "already in it");
            w.RehearseKeeper(5.5f); Step(f, Idle, x => x.Hunted, 900); Equal(f.T("ui.shade.beast." + id), f.Message, "it says nothing"); Whole(f.TrialLine); Check(w.KnowsGreat(id) && f.FaunaMarks().Any(m => !m.rare), "met and not known");
            // Down it goes, and what it kept is there for whoever takes it.
            f = Kept1(land, 5); w = f.World; w.WakeBeast(); w.RehearseWound(1); w.RehearseQi(); w.PlayerPos = OpenBeside(w, 1.3f); f.Autopilot = x => { x.PlayerHp = x.MaxHp; x.RehearseQi(); return new PlayerInput { AimPoint = x.ShadePos, Move = Vec2.Distance(x.ShadePos, x.PlayerPos) > 1.3f ? (x.ShadePos - x.PlayerPos).NormalizedOr(new Vec2(1, 0)) : Vec2.Zero, Press = Command.Slash }; }; for (int i = 0; i < 1500 && w.Hunted; i++) f.Update(0.01); f.Autopilot = Idle; Equal(GreatPhase.Down, w.KeeperHere.Phase, id + " stands"); Whole(f.Message); if (f.Screen == GameScreen.Talk) CloseBoard(f);
            void Take(bool first) { Frames(f, 120); w.PlayerPos = w.FortuneAt + new Vec2(0.3f, -0.4f); if (land == Place.Nether) w.Crowd.Clear(); Frames(f, 1); Check(w.WildThing == "fortune", "nothing lies there on " + land + ": " + w.KeeperHere.Phase + " walk" + w.CanWalk + " safe" + w.IsSafePoint + w.Action + w.OnWild + w.Riding + w.InTrial + (w.Wild != null) + f.Screen + w.Batch + w.NightOn + w.RaidOn + " " + Vec2.Distance(w.PlayerPos, w.FortuneAt) + w.WildThing); Whole(f.InteractPrompt); int coins = w.Coins; w.PlayerHp = 5; f.Press(GameAction.Interact); f.Update(0.01); Check(w.Coins == coins + w.Fauna.KeeperCoins && w.PlayerHp == w.MaxHp && w.KeeperHere.Phase == GreatPhase.Slain, "what it holds"); Whole(f.TalkLine); Check(f.Screen == GameScreen.Talk && w.Bag.Count(i => i.Def.Id == d.PrizeId) == 1, "the prize, " + (first ? "once" : "twice")); CloseBoard(f); Frames(f, 2); Check(w.WildThing != "fortune", "it is still there"); }
            Take(true); w.KeeperHere.Phase = GreatPhase.Down; Take(false);
        }
    }

    static void KeeperBlows()
    {
        foreach (Place land in Kept)
        {
            GreatDef d = Kept1(land).World.KeeperHere.Def;
            foreach (GreatBlow b in d.Blows)
            {
                float from = b.Near > 0 ? b.Near + 1 : 1.5f; GameFlow f = Kept1(land); World w = f.World; Begin(f, b.Id, from); int hp = w.PlayerHp; Step(f, Idle, x => x.PlayerHp < hp || x.Shade == ShadePhase.Recover, 600); Equal(hp - b.Damage, w.PlayerHp, d.Id + "." + b.Id + " on somebody who stands still"); Check(b.TelegraphMs >= 450, "nobody has time for " + b.Id);
                f = Kept1(land); w = f.World; Begin(f, b.Id, from); hp = w.PlayerHp; Func<World, PlayerInput> careful = Hunter(1, 300, 0, false); long until = w.TimeMs + b.TelegraphMs + 60; Step(f, x => { PlayerInput i = careful(x); if (b.Break > 0) { i.Press = Command.None; i.Move = (x.PlayerPos - x.ShadePos).NormalizedOr(new Vec2(1, 0)); } return i; }, x => x.TimeMs > until, 600); Equal(hp, w.PlayerHp, d.Id + "." + b.Id + " cannot be got away from");
            }
        }
    }

    static void KeeperTricks()
    {
        // The mouth: whoever stands is a mouthful, whoever goes makes it bite on nothing, whoever strikes chokes it.
        GameFlow words = Road(); foreach (string k in new[] { "swallow", "regrow", "choked", "empty", "seared" }) Whole(words.T("ui.great.trick." + k));
        GameFlow f = Kept1(Place.Plain); World w = f.World; w.WakeBeast(); w.PlayerPos = OpenBeside(w, 4); w.RehearseTrick(); Step(f, Idle, x => x.GreatPulls01 > 0, 100); float gap = Vec2.Distance(w.PlayerPos, w.ShadePos); int hp = w.PlayerHp; Whole(f.TrialLine); Equal(f.T("ui.great.trick.swallow"), f.Message, "said"); Step(f, Idle, x => x.GreatPulls01 == 0, 400); Check(w.PlayerHp < hp && Vec2.Distance(w.PlayerPos, w.ShadePos) < gap - 1, "it breathes in and nothing happens: " + gap + " " + Vec2.Distance(w.PlayerPos, w.ShadePos) + " " + w.PlayerHp);
        f = Kept1(Place.Plain); w = f.World; w.WakeBeast(); w.PlayerPos = OpenBeside(w, 4); w.RehearseTrick(); Step(f, Idle, x => x.GreatPulls01 > 0, 100); hp = w.PlayerHp; Step(f, x => new PlayerInput { AimPoint = x.ShadePos, Move = (x.PlayerPos - x.ShadePos).NormalizedOr(new Vec2(1, 0)) }, x => x.GreatPulls01 == 0, 400); Check(w.PlayerHp == hp && w.FoeHeld && f.Message == f.T("ui.great.trick.empty"), "running does not help");
        f = Kept1(Place.Plain); w = f.World; w.WakeBeast(); w.PlayerPos = OpenBeside(w, 2); w.RehearseTrick(); Step(f, Idle, x => x.GreatPulls01 > 0, 100); w.DamageShade(w.Fought.Def.TrickHurt); f.Update(0.01); Check(w.FoeHeld && w.GreatPulls01 == 0 && f.Message == f.T("ui.great.trick.choked"), "it cannot choke");
        // The many heads: left alone it heals, struck it does not.
        f = Kept1(Place.Coast); w = f.World; w.WakeBeast(); w.RehearseWound(w.Foe.Hp / 2); w.PlayerPos = OpenBeside(w, 5); w.RehearseTrick(); Step(f, Idle, x => x.GreatPulls01 > 0, 100); Whole(f.TrialLine); int left = w.ShadeHp; Step(f, x => { x.PlayerHp = x.MaxHp; return Idle(x); }, x => x.GreatPulls01 == 0, 600); Check(w.ShadeHp > left + w.Foe.Hp / 20, "nothing grew: " + left + " " + w.ShadeHp);
        f = Kept1(Place.Coast); w = f.World; w.WakeBeast(); w.RehearseWound(w.Foe.Hp / 2); w.PlayerPos = OpenBeside(w, 3); w.RehearseTrick(); Step(f, Idle, x => x.GreatPulls01 > 0, 100); w.DamageShade(w.Fought.Def.TrickHurt); f.Update(0.01); Check(w.FoeHeld && f.Message == f.T("ui.great.trick.seared"), "it cannot be stopped");
    }

    static void KeeperFights()
    {
        foreach (Place land in Kept)
        {
            string line = "      " + Started().World.Greats.Keepers.Find(k => k.Land == land).Id + ":";
            for (int kind = 0; kind < 3; kind++)
            {
                const int N = 6; int won = 0, hurt = 0; long ms = 0; var felled = new Dictionary<string, int>();
                for (int n = 0; n < N; n++)
                {
                    GameFlow f = Kept1(land, 5, "hunt" + n); World w = f.World; w.WakeBeast(); long start = w.TimeMs; int before = w.PlayerHp, low = before; var hands = Hunter(n, kind == 0 ? 330 : 220, kind == 0 ? 40 : 12, false);
                    f.Autopilot = x => { if (kind < 2 || x.GreatPulls01 <= 0 || x.Fought.Def.Trick != GreatTrick.Swallow) return hands(x); Vec2 off = x.PlayerPos - x.ShadePos; return new PlayerInput { AimPoint = x.ShadePos, Move = off.NormalizedOr(new Vec2(1, 0)) }; };
                    for (int i = 0; i < 18000 && w.Hunted; i++) { f.Update(0.01); if (w.Hunted) low = w.PlayerHp; if (land == Place.Nether) w.RehearseWarmth(); } f.Autopilot = Idle; Check(!w.Hunted, "for ever: " + land + n);
                    ms += w.TimeMs - start; hurt += before - low; if (w.KeeperHere?.Phase == GreatPhase.Down) won++; else { string by = w.LastBlow ?? "?"; felled[by] = felled.TryGetValue(by, out int k) ? k + 1 : 1; }
                }
                Console.WriteLine(line + " " + new[] { "vụng", "đều tay", "biết nết" }[kind] + " thắng " + won + "/" + N + ", " + ms / N / 1000 + " giây, mất " + hurt / N + " máu (" + string.Join(" ", felled.Select(x => x.Key + " " + x.Value)) + ")"); line = "       "; if (kind == 2) Check(won >= N / 2, "too hard: " + land + " " + won);
            }
        }
    }

    static void FaunaWords()
    {
        GameFlow f = Over(Place.Plain); World w = f.World; var ids = Fabled.Concat(Pets).Select(x => x.id).ToArray();
        foreach (string id in ids) { foreach (string k in new[] { "kind.{0}", "names.{0}", "does.{0}", "full.{0}", "joined.{0}", "look.{0}_0", "look.{0}_1", "look.{0}_2", "stroke.{0}_0", "stroke.{0}_1", "stroke.{0}_2", "grew.{0}_1", "grew.{0}_2" }) Whole(f.T("ui.beast." + k.Replace("{0}", id))); Whole(f.T("ui.kin.look." + id)); Whole(f.T("ui.kin.risen." + id)); foreach (string n in f.T("ui.beast.names." + id).Split('|')) Check(FactionCatalog.Problem(n, new string[0]) == null, "not a name: " + n); w.RehearseKin(id, 10, 100, true); Whole(f.NoteOf(SkillBook.Find(SkillBook.Beast))); }
        foreach (var y in Fabled) { Whole(f.T("ui.steed.up." + y.id)); Whole(f.T("ui.steed.does." + y.id)); Whole(f.T("ui.beast.found." + y.id)); Whole(f.T("ui.kin.rumour." + y.id)); }
        foreach (GreatDef d in w.Greats.Keepers) { foreach (string k in new[] { "ui.foe.", "ui.great.unknown.", "ui.shade.beast.", "ui.fortune.", "item." }) Whole(f.T(k + (k == "item." ? d.PrizeId : d.Id))); foreach (string k in new[] { "ui.foe.{0}.hint", "ui.foe.{0}.hint_pull", "ui.foe.{0}.gone", "ui.great.{0}.near", "ui.great.{0}.warns", "ui.fortune.{0}.first", "ui.fortune.{0}.again" }) Whole(f.T(k.Replace("{0}", d.Id))); }
        Hush3(f); Frames(f, 1); f.Press(GameAction.Beast); Choose(f, "ui.beast.others"); while (!f.TalkOptions.Any(o => o.Text == f.T("ui.beast.book"))) Choose(f, "ui.beast.more"); Choose(f, "ui.beast.book"); Whole(f.TalkLine); Check(f.TalkLine.Contains(f.T("ui.kin.land.rare")) && f.TalkLine.Contains(f.T("ui.kin.land.pets")) && !f.TalkLine.Contains(f.T("ui.beast.kind.dog")), "the book"); CloseBoard(f);
        GameFlow g = Over(Place.Plain); Hush3(g); g.World.RehearseKin(CompanionsDef.Rabbit, 0, 0); Hush3(g); Frames(g, 1); g.Press(GameAction.Beast); Whole(g.TalkLine); CloseBoard(g);
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"cubPercent\": 4", "\"cubPercent\": 90", "every day somebody"); Bad("\"crouchMs\": 650", "\"crouchMs\": 100", "too quick"); Bad("\"kind\": \"rabbit\"", "\"kind\": \"weasel\"", "not a pet"); Bad("\"trick\": \"Swallow\"", "\"trick\": \"Dive\"", "not how"); Bad("\"lands\": [\"Sky\"], \"packs\": 2, \"size\": 4, \"walk\": 1.3, \"run\": 3, \"shy\": 0, \"air\": true", "\"lands\": [\"Sky\"], \"packs\": 2, \"size\": 4, \"walk\": 1.3, \"run\": 3, \"shy\": 0", "falls"); Bad("\"rare\": true, \"food\": \"herb.lantern\", \"qi\": 14, \"cooldownMs\": 12000, \"damage\": 14, \"holdMs\": 700, \"steed\"", "\"rare\": true, \"food\": \"herb.lantern\", \"qi\": 14, \"cooldownMs\": 12000, \"damage\": 14, \"holdMs\": 700, \"stool\"", "no back");
        // Whoever the game draws by itself is drawn, in every age, and stands on the ground.
        var painted = Divine.Legends().Concat(Divine.Wardens9()).Concat(Divine.Little()).Concat(Divine.Plainly()).ToDictionary(x => x.Key, x => x.Value); foreach (string id in ids.Concat(w.Greats.Keepers.Select(k => k.Id)).Concat(w.Fauna.Kinds.Select(k => k.Id).Where(k => w.Beasts.Of(k) == null))) Check(painted.ContainsKey(id), "nobody can draw " + id);
        foreach (string id in new[] { "nightfox", "wyrm", "rabbit" }) foreach (string gait in Divine.Gaits) { var (c, x, y) = Divine.Legend(painted[id], 0, gait, 0.25f); Check(c.W > 20 && c.H > 15 && y <= c.H + 12 && x > 0 && x < c.W, id + " " + gait + " is off its feet: " + c.W + "x" + c.H + " " + x + "," + y); }
    }

    static void FaunaSaved() => WithStore(store =>
    {
        // Written by the version before, by somebody whose horse has come into its own.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v32.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.CompanionOf(CompanionsDef.Horse) is Companion h && h.Formed && h.Trust == 77 && w.CompanionOf(CompanionsDef.Carp).Trust == 30 && w.Greats.Keepers.All(k => w.GreatOf(k.Id).Phase == GreatPhase.Abroad), "who was there");
        w.RehearseKin(CompanionsDef.Dragon, 30, 60, true); w.RehearseKin(CompanionsDef.Rabbit, 2, 5); w.GreatOf("taotie").Phase = GreatPhase.Slain; w.GreatOf("taotie").Day = w.Day; CloseBoard(f); Hush3(f); w.GreatOf("taotie").Phase = GreatPhase.Slain; w.GreatHere.At = Vec2.Zero; Frames(f, 1); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving"); string text = File.ReadAllText(store.MainPath);
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); w = f.World; Equal(text, SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), "changed"); Check(w.CompanionOf(CompanionsDef.Dragon) is Companion d && d.Formed && d.Growth == 30 && w.CompanionOf(CompanionsDef.Rabbit) != null && w.GreatOf("taotie").Phase == GreatPhase.Slain, "forgotten");
    });
    static void NoKeepers(Dictionary<string, object> map) { (map["wilds"] as Dictionary<string, object>)?.Remove("dream"); (map["wilds"] as Dictionary<string, object>)?.Remove("karma"); (map["wilds"] as Dictionary<string, object>)?.Remove("terrain"); (map["wilds"] as Dictionary<string, object>)?.Remove("fellows"); if ((map["wilds"] as Dictionary<string, object>)?["greats"] is Dictionary<string, object> g) foreach (string k in new[] { "taotie", "hydra", "fenrir", "cerberus" }) g.Remove(k); }

    static GameFlow AtSphinx(string seed = "w1", string save = "no-such-folder/slot.json") { GameFlow f = InLandOf(Place.Sky, seed, save); f.Autopilot = Idle; f.World.RehearseSphinx(); Frames(f, 2); Equal("sphinx", f.World.WildThing, "out of reach"); return f; }
    static void AskRight(GameFlow f, int times) { for (int i = 0; i < times; i++) { Equal(4, f.TalkOptions.Count, "answers"); f.TalkOptions[f.World.RiddleSeat].Pick(); } }

    static void SphinxAsks()
    {
        // She has a place of her own on dry cloud in every world, and the riddles are whole.
        var spots = new HashSet<string>(); for (int n = 0; n < 24; n++) { World w = Started(seed: "map" + n).World; w.Place = Place.Sky; Vec2 at = w.SphinxAt; spots.Add(at.ToString()); Check(w.LandMap.Sky.Edge(at) < -0.8f && !w.LandMap.Ground.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.3f) && w.LandMap.Lairs.All(l => Vec2.Distance(l.at, at) > 3.5f), "badly placed in map" + n); }
        Check(spots.Count > 20, "always the same island");
        GameFlow f = AtSphinx(); World v = f.World; Equal(f.T("ui.sphinx.wakes"), f.Message, "it says nothing"); Check(v.Heard.Contains(World.SphinxMet) && f.FaunaMarks().Any(m => m.at.Equals(v.SphinxAt)), "not on the map");
        for (int i = 0; i < v.Fauna.Riddles; i++) { string[] p = f.T("ui.riddle." + i).Split('|'); Check(p.Length == 5 && p.Distinct().Count() == 5 && p.All(x => x.Trim() == x && x.Length > 1), "riddle " + i); Whole(p[0]); } Check(f.T("ui.riddle." + v.Fauna.Riddles) == "ui.riddle." + v.Fauna.Riddles || f.T("ui.riddle." + v.Fauna.Riddles).StartsWith("["), "more riddles than it knows of");
        // Wrong: closed until tomorrow. Tomorrow it asks other things.
        f.Press(GameAction.Interact); Equal(GameScreen.Talk, f.Screen, "silent"); f.TalkOptions[0].Pick(); int first = v.RiddleNow; f.TalkOptions[(v.RiddleSeat + 1) % 4].Pick(); Equal(f.T("ui.sphinx.wrong"), f.TalkLine, "lets it pass"); CloseBoard(f); Frames(f, 2); f.Press(GameAction.Interact); Equal(f.T("ui.sphinx.shut"), f.TalkLine, "asks twice a day"); CloseBoard(f);
        v.PassDays(1); Check(!v.SphinxSleeps && v.RiddleStep == 0, "still shut");
        // Three right, one wish, and then nothing for a while.
        var asked = new HashSet<int>(); f = AtSphinx("w2"); v = f.World; f.Press(GameAction.Interact); f.TalkOptions[0].Pick(); for (int i = 0; i < 3; i++) { asked.Add(v.RiddleNow); Whole(f.TalkLine); AskRight(f, 1); } Equal(3, asked.Count, "the same one again"); Equal(3, f.TalkOptions.Count, "wishes"); int had = v.Coins; f.TalkOptions[2].Pick(); Equal(had + v.Fauna.SphinxCoins, v.Coins, "coins"); Whole(f.TalkLine); CloseBoard(f); Frames(f, 2); f.Press(GameAction.Interact); Whole(f.TalkLine); Equal(0, f.TalkOptions.Count, "pays twice"); CloseBoard(f);
        v.PassDays(v.SphinxRests); Equal(0, v.SphinxRests, "never again");
    }

    static void SphinxForesees()
    {
        for (int n = 0; n < 6; n++)
        {
            string dir = Path.Combine(Path.GetTempPath(), "vandao-sphinx-" + Guid.NewGuid()); string save = Path.Combine(dir, "slot.json"); GameFlow f = AtSphinx("s" + n, save); World w = f.World; f.Press(GameAction.Interact); f.TalkOptions[0].Pick(); AskRight(f, 3); f.TalkOptions[0].Pick(); Whole(f.TalkLine); Check(w.Foretold.HasValue, "it saw nothing"); var (land, day, id) = w.Foretold.Value; Check(day > w.Day && day < w.Day + 40, "too far off: " + (day - w.Day)); Check(f.TalkLine.Contains(f.T("ui.beast.kind." + id)), "does not say who"); CloseBoard(f);
            // It is so, whatever else has changed by then.
            CompanionDef other = w.Beasts.Kinds.First(k => k.Rare && k.Land == land && k.Id != id); w.RehearseKin(other.Id, 1, 0); w.PassDays(day - w.Day); w.Place = land; Check(w.RareToday?.Id == id && !w.RareIsGrown, id + " did not come to " + land + " but " + w.RareToday?.Id); w.PassDays(1); Check(!w.Foretold.HasValue, "still coming");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }
}
