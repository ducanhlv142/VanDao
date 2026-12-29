using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

/// <summary>The spells of the five elements, the places where they are understood, and the stall next to somebody who never turns round.</summary>
static partial class CoreTests
{
    static readonly Command[] Spells = Enumerable.Range(0, 10).Select(i => World.FirstSpell + i).ToArray();
    static readonly string[] SpellSprites = { "spell_seed", "spell_vines", "spell_vines_1", "spell_sapling", "spell_sapling_1", "spell_lotus", "spell_lotus_1", "spell_crow", "spell_crow_1", "spell_pillar", "spell_pillar_down", "spell_needle", "spell_bell", "spell_wave", "spell_wave_1", "spell_moon", "insight_spark", "insight_prints", "insight_prints_both", "tea_stall", "tea_stone" };

    static World Caster(params Command[] arts) => Caster(new Vec2(9, 2), arts);
    static World Caster(Vec2 him, params Command[] arts) => Taught(Here, him, arts);
    static int Hurt(IEnumerable<GameEvent> log, string cause = null) => log.Where(e => (e.Kind == EventKind.DuelistHit || e.Kind == EventKind.ShadeHit) && (cause == null || e.Tag == cause)).Sum(e => e.Amount);
    static List<GameEvent> CastAt(World w, Command c, Vec2 aim, int ms = 700, Vec2? pin = null) { w.QiMilli = Math.Max(w.QiMilli, 30000); w.PlayerHp = 100; return Use(w, c, aim, ms, pin); }

    static void SpellsEach()
    {
        Vec2 him = new Vec2(9, 2), near = new Vec2(7.4f, 2);
        // The seed waits a moment, then holds whoever steps in, and burns when fire comes near.
        World w = Caster(him, Command.Snare, Command.Lotus);
        List<GameEvent> log = CastAt(w, Command.Snare, him, 500, him); Check(!w.Works[0].Sprung && Hurt(log) == 0, "caught before it was awake");
        Equal(50000, w.QiMilli, "paid"); log = Run(w, 300, x => { x.DuelistPos = him; return new PlayerInput { AimPoint = him }; });
        Check(log.Any(e => e.Kind == EventKind.SnareSprung) && w.FoeRooted && w.Duelist == DuelistState.Recover, "nobody was caught"); Equal(6, Hurt(log, "art.snare"), "the thorn");
        Vec2 stood = w.DuelistPos; Run(w, 700); Check(Vec2.Distance(stood, w.DuelistPos) < 0.05f, "walked off with it");
        w = Caster(him, Command.Snare, Command.Lotus); CastAt(w, Command.Snare, him, 900, him); Check(w.Works.Exists(s => s.Sprung), "not caught"); log = CastAt(w, Command.Lotus, him, 500, him); Check(log.Any(e => e.Kind == EventKind.SnareBurned) && Hurt(log, "art.lotus") >= 24, "vines that do not burn: " + Hurt(log));
        // A sapling mends whoever stands by it, twice as much when watered.
        int Mended(bool water, int way) { World x = Caster(Off, Command.Sapling, Command.Water); if (way > 0) x.RehearseSpell(Command.Sapling, way); if (water) Use(x, Command.Water, x.PlayerPos + new Vec2(3, 0), 600); x.QiMilli = 60000; Use(x, Command.Sapling, x.PlayerPos + new Vec2(1, 0), 450); x.PlayerHp = 20; Run(x, 9000, y => { y.DuelistPos = Off; return new PlayerInput { AimPoint = Off }; }); return x.PlayerHp - 20; }
        Check(Mended(false, 0) >= 28 && Mended(false, 0) <= 32, "mended " + Mended(false, 0)); Check(Mended(true, 0) > Mended(false, 0) * 1.7f, "water did nothing: " + Mended(true, 0));
        // Fire burns whoever stands in it, and water turns it to steam.
        w = Caster(him, Command.Lotus, Command.Tide); log = CastAt(w, Command.Lotus, him, 5000, him); int burnt = Hurt(log, "art.lotus"); Check(burnt >= 35 && burnt <= 45, "burnt " + burnt);
        w = Caster(Off, Command.Lotus); int hp = w.PlayerHp; CastAt(w, Command.Lotus, Here + new Vec2(0.5f, 0), 3000, Off); Check(w.PlayerHp < 100 && w.PlayerHp >= 85, "own fire: " + w.PlayerHp);
        w = Caster(him, Command.Lotus, Command.Tide); CastAt(w, Command.Lotus, him, 600, him); log = CastAt(w, Command.Tide, him, 900, him); Check(log.Any(e => e.Kind == EventKind.LotusQuenched) && Hurt(log, "art.tide") >= 28 && w.FoeWet, "no steam: " + Hurt(log, "art.tide"));
        // One bird for each cut.
        w = Caster(near, Command.Crows); CastAt(w, Command.Crows, near, 450, near); Equal(3, w.Works[0].Left, "birds"); log = Run(w, 6000, x => { x.DuelistPos = near; x.PlayerHp = 100; return new PlayerInput { AimPoint = near, Press = x.Action == PlayerAction.None ? Command.Slash : Command.None }; }); Equal(3, log.Count(e => e.Kind == EventKind.BirdStruck), "birds that struck"); Equal(27, Hurt(log, "art.crows"), "burnt by birds"); Check(w.Works.Count == 0, "birds left over");
        int bare = Caster(Off).Columns.Count;
        // A pillar stands in the way, and falls where it is pushed, for nothing.
        w = Caster(Off, Command.Pillar); CastAt(w, Command.Pillar, near, 700, Off); Check(!w.LineClear(Here, him) && w.Columns.Count == bare + 1, "no pillar"); int qi = w.QiMilli; w.DuelistPos = him; log = Use(w, Command.Pillar, him, 340, him); Equal(30, Hurt(log, "art.pillar"), "under it"); Check(w.QiMilli >= qi && w.LineClear(Here, him) && w.Columns.Count == bare, "it cost, or it still stands"); Run(w, 300, x => { x.DuelistPos = Off; return Idle(x); }); log = Use(w, Command.Pillar, him, 100, Off); Check(log.Any(e => e.Kind == EventKind.CommandRefused), "no rest for stone");
        w = Caster(near, Command.Pillar); log = CastAt(w, Command.Pillar, near, 400, near); Equal(12, Hurt(log, "art.pillar"), "from below"); Check(w.FoeHeld, "not shaken");
        // Heavy ground: slower, and everything hurts more.
        float Walked(bool heavy) { World x = Caster(him, Command.Weight); if (heavy) CastAt(x, Command.Weight, him, 500, him); else Run(x, 500, y => { y.DuelistPos = him; return new PlayerInput { AimPoint = him }; }); x.DuelistPos = him; Run(x, 400); return Vec2.Distance(x.DuelistPos, him); }
        Check(Walked(true) < Walked(false) * 0.6f, "as light as ever: " + Walked(true) + " " + Walked(false)); w = Caster(near, Command.Weight, Command.Needles); CastAt(w, Command.Weight, near, 500, near); int all = Hurt(CastAt(w, Command.Needles, near, 300, near)); w = Caster(near, Command.Needles); int light = Hurt(CastAt(w, Command.Needles, near, 300, near)); Check(all > light * 1.2f && light >= 15, "pressed " + all + " free " + light);
        // The nearer, the more needles; and lightning likes them.
        int Pricked(float d) { Vec2 at = Here + new Vec2(d, 0); World x = Caster(at, Command.Needles); return Hurt(CastAt(x, Command.Needles, at, 300, at)); }
        Check(Pricked(1.1f) == 35 && Pricked(4) >= 10 && Pricked(4) < Pricked(2.4f) && Pricked(5.5f) == 0, "needles " + Pricked(1.1f) + " " + Pricked(2.4f) + " " + Pricked(4) + " " + Pricked(5.5f));
        w = Caster(near, Command.Needles, Command.Lightning); CastAt(w, Command.Needles, near, 600, near); log = CastAt(w, Command.Lightning, near, 900, near); Equal(34, Hurt(log, "art.lightning"), "lightning on needles");
        // The bell takes one blow and gives it back; not the second, not lightning.
        w = Caster(Close, Command.Bell); w.LearnArt(Command.Bell); log = RunUntil(w, x => x.Events.Any(e => e.Kind == EventKind.BellRang), x => Aim(x, x.DuelistLocked ? Command.Bell : Command.None)); Check(w.PlayerHp == 100 && Hurt(log, "art.bell") == 16 && w.Duelist == DuelistState.Recover, "it did not hold"); log = RunUntil(w, x => x.PlayerHp < 100, x => Aim(x)); Check(w.PlayerHp < 100, "it holds for good");
        w = Caster(Off, Command.Bell); CastAt(w, Command.Bell, Off, 300, Off); w.DamagePlayer(10, "storm"); Check(w.PlayerHp == 90 && w.Works.Count == 1, "a bell against heaven");
        // The wave carries and wets.
        w = Caster(near, Command.Tide); w.DuelistPos = near; log = CastAt(w, Command.Tide, him, 1000); Check(Hurt(log, "art.tide") == 10 && w.FoeWet && log.Count(e => e.Kind == EventKind.DuelistHit) == 1 && w.DuelistPos.X > near.X + 1, "carried to " + w.DuelistPos.X);
        // A man of flesh only looks twice at a reflection.
        w = Caster(him, Command.Moon); CastAt(w, Command.Moon, near, 250, him); Check(w.FoeHeld && w.Works.Count == 1, "did not look"); Run(w, 4000); Check(w.Works.Count == 0, "it never goes");
        // All of it is gone in another place, and a bare fight knows nothing of it.
        w = Caster(him, Spells); CastAt(w, Command.Pillar, near, 700, Off); w.DamagePlayer(1000, "duelist.slash"); Check(w.Works.Count == 0 && w.Columns.Count == bare, "it outlives the fight");
    }

    static void SpellsFeed()
    {
        Vec2 him = new Vec2(16, 2); World w = Caster(him, Spells); w.QiMilli = 60000;
        Command[] ring = { Command.Snare, Command.Lotus, Command.Pillar, Command.Needles, Command.Tide };
        List<GameEvent> log = Use(w, ring[0], him, 700, Off); Check(!log.Any(e => e.Kind == EventKind.SpellFed) && w.QiMilli >= 50000 && w.FedNext == Element.Fire && w.IsFed(Command.Crows) && !w.IsFed(Command.Bell), "the first of them");
        int before = w.QiMilli; log = Use(w, ring[1], him, 700, Off); Check(log.Any(e => e.Kind == EventKind.SpellFed && e.Amount == 2 && e.Tag == "fire") && before - w.QiMilli <= 7000 && w.Works.Find(s => s.Kind == Command.Lotus).Power > 1.4f, "fed: cost " + (before - w.QiMilli));
        w.QiMilli = 60000; for (int i = 2; i < 5; i++) { log = Use(w, ring[i], him, 700, Off); Equal(i == 4, log.Any(e => e.Kind == EventKind.WheelTurned), "the wheel at " + i); }
        Check(w.WheelOn && w.WheelLeftMs > 5000 && w.ArtReadyAt(Command.Snare) <= w.TimeMs && w.IsFed(Command.Bell), "it does not turn"); before = w.QiMilli; log = Use(w, Command.Bell, him, 400, Off); Check(before - w.QiMilli <= 7000, "full price inside the wheel"); Run(w, 6000, x => { x.DuelistPos = Off; return Idle(x); }); Check(!w.WheelOn, "it turns for ever");
        w = Caster(him, Spells); Use(w, Command.Snare, him, 700, Off); Run(w, 6100, x => { x.DuelistPos = Off; return Idle(x); }); Check(w.FedNext == null && !w.IsFed(Command.Lotus), "it remembers for ever"); Use(w, Command.Snare, him, 700, Off); Use(w, Command.Tide, him, 700, Off); Equal(1, w.Chain, "backwards");
        // One overcomes another, and one feeds what it meant to hurt.
        int Against(string foe, Command c, bool plain) { World x = Meeting(foe, out _); x.LearnArt(c); x.QiMilli = 60000; x.SetShade(ShadePhase.Recover); Vec2 at = x.ShadePos; Vec2 stand = OpenBeside(x, 1.1f); x.PlayerPos = stand; long t0 = x.TimeMs; var l = Run(x, 280, y => { y.ShadePos = at; y.SetShade(ShadePhase.Recover); y.PlayerPos = stand; y.PlayerHp = 100; return new PlayerInput { AimPoint = at, Press = y.TimeMs == t0 ? c : Command.None }; }); Equal(plain ? 0 : 1, l.Count(e => e.Kind == EventKind.ElementMet), "what was said about " + foe); return Hurt(l); }
        int metal = Against("boar", Command.Needles, true); Equal(35, metal, "neither"); w = Meeting("wisp", out _); w.LearnArt(Command.Needles); Equal(Element.Fire, w.FoeNature, "a wisp"); Equal(1, w.Against(Command.Tide), "water on fire"); Equal(-1, w.Against(Command.Snare), "wood on fire"); Equal(0, w.Against(Command.Needles), "metal on fire"); Equal(null, Caster().FoeNature, "a person");
        // What a charge does on heavy ground, and what a common beast does with a reflection.
        w = Meeting("boar", out _); w.LearnArt(Command.Moon); w.LearnArt(Command.Weight); Vec2 me = OpenBeside(w, 5), him2 = w.ShadePos; w.PlayerPos = me; w.QiMilli = 60000; Vec2 side = new Vec2(-(him2 - me).Y, (him2 - me).X).NormalizedOr(Vec2.Zero);
        log = Use(w, Command.Weight, him2, 400); w.SetShade(ShadePhase.Chase); log = RunUntil(w, x => x.FoeHeld || x.TimeMs > 60000, x => { x.PlayerHp = x.MaxHp; x.PlayerPos = me; return new PlayerInput { AimPoint = x.ShadePos }; }, 9000); Check(log.Any(e => e.Kind == EventKind.FoeHeld && e.Tag == "crash"), "it charged out of the mud");
    }

    static void SpellsLure()
    {
        int fooled = 0, tries = 0;
        foreach (string foe in new[] { "boar", "wisp", "mirror", "stone" })
        {
            World w = Meeting(foe, out _); w.LearnArt(Command.Moon); w.QiMilli = 60000; w.PlayerHp = w.MaxHp; Vec2 me = OpenBeside(w, 4); w.PlayerPos = me; Vec2 half = me + (w.ShadePos - me) * 0.45f; w.SetShade(ShadePhase.Chase); tries++;
            List<GameEvent> log = Use(w, Command.Moon, half, 230); log.AddRange(RunUntil(w, x => x.Works.Count == 0, x => new PlayerInput { AimPoint = half, Move = (me - half).NormalizedOr(Vec2.Zero) }, 4000));
            if (log.Any(e => e.Kind == EventKind.MoonBroke)) { fooled++; Check(Hurt(log) > 0 || foe == "wisp", foe + " broke it for nothing"); }
        }
        Check(fooled >= 3, "fooled only " + fooled + " of " + tries);
    }

    static void SpellsRipen()
    {
        World w = Meeting("boar", out GameFlow f); w.LearnArt(Command.Needles); Vec2 at = w.ShadePos; Vec2 me = OpenBeside(w, 1.2f); int cast = 0;
        var log = new List<GameEvent>();
        while (cast < 14) { w.QiMilli = 60000; w.PlayerPos = me; w.MendShade(); w.RehearseSpellReady(Command.Needles); long t0 = w.TimeMs; log.AddRange(Run(w, 520, y => { y.ShadePos = at; y.SetShade(ShadePhase.Recover); y.PlayerPos = me; y.PlayerHp = 100; return new PlayerInput { AimPoint = at, Press = y.TimeMs == t0 ? Command.Needles : Command.None }; })); cast++; if (cast == 5) Equal(5, w.PracticeOf(Command.Needles), "once for each"); }
        Equal(1, log.Count(e => e.Kind == EventKind.SpellRipe), "said once"); Check(w.IsRipe(Command.Needles) && w.PracticeOf(Command.Needles) == w.Elements.Ripe, "ripe"); Whole(f.RipeLine(SkillBook.Find("metal.needles"))); Equal(null, f.RipeLine(SkillBook.Find("talisman.water")), "a talisman does not ripen");
        // Each way does what it says.
        Vec2 him = new Vec2(9, 2), near = new Vec2(7.4f, 2);
        World Grown(Vec2 where, Command c, int way, params Command[] more) { World x = Caster(where, more); if (way > 0) x.RehearseSpell(c, way); else x.LearnArt(c); x.QiMilli = 60000; return x; }
        World a = Grown(him, Command.Snare, 2); Use(a, Command.Snare, him, 400, Off); Equal(2, a.Works.Count, "seeds"); a = Grown(him, Command.Snare, 1); Use(a, Command.Snare, him, 720, him); Check(a.Works[0].GoneMs - a.TimeMs > 2000, "old roots let go"); 
        a = Grown(Off, Command.Sapling, 2); a.PlayerHp = 50; Use(a, Command.Sapling, Here, 450, Off); Check(a.PlayerHp >= 64, "no first gulp: " + a.PlayerHp); a = Grown(Off, Command.Lotus, 1); Use(a, Command.Lotus, him, 400, Off); Check(a.Works[0].Radius > 1.5f, "no wider"); a = Grown(him, Command.Lotus, 2); Use(a, Command.Lotus, near, 400, him); Run(a, 1500, x => { x.DuelistPos = him; return Aim(x); }); Check(a.Works[0].Position.X > near.X + 0.8f, "does not drift");
        a = Grown(near, Command.Crows, 1); Use(a, Command.Crows, near, 300, near); Equal(5, a.Works[0].Left, "five"); a = Grown(near, Command.Crows, 2); Use(a, Command.Crows, near, 450, near); Use(a, Command.Slash, near, 300, near); Equal(0, a.Works.Count(s => !s.Loose), "one stayed behind");
        int Fell(int way) { World x = Grown(Off, Command.Pillar, way); Use(x, Command.Pillar, near, 700, Off); return Hurt(Use(x, Command.Pillar, him, 340, him)); } Check(Fell(1) == 48 && Fell(2) == 30, "falls " + Fell(1)); a = Grown(Off, Command.Weight, 1); Use(a, Command.Weight, him, 300, Off); Check(a.Works[0].Radius > 2.6f, "no wider");
        int Needled(int way, float d) { Vec2 p = Here + new Vec2(d, 0); World x = Grown(p, Command.Needles, way); return Hurt(Use(x, Command.Needles, p, 300, p)); } Check(Needled(1, 1.1f) == 55 && Needled(2, 6) > 0 && Needled(0, 6) == 0, "needles");
        a = Grown(Off, Command.Bell, 1); Use(a, Command.Bell, Off, 200, Off); a.DamagePlayer(9, "duelist.slash"); a.DamagePlayer(9, "duelist.slash"); a.DamagePlayer(9, "duelist.slash"); Equal(91, a.PlayerHp, "two blows"); a = Grown(near, Command.Tide, 2); a.DuelistPos = him; var back = Use(a, Command.Tide, him, 1700); Check(back.Count(e => e.Kind == EventKind.DuelistHit) == 2, "the wave stayed out"); a = Grown(him, Command.Moon, 1); Use(a, Command.Moon, near, 250, him); Equal(2, a.Works[0].Left, "moons");
    }

    static void InsightSpots()
    {
        var shapes = new HashSet<string>(); double worst = 0;
        for (int n = 0; n < 30; n++)
        {
            World w = Started(seed: "map" + n).World; InsightDef d = w.Insight;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            foreach (Place land in Wide)
            {
                w.Place = land; WildMap g = w.LandMap.Ground; var spots = d.Places.Where(p => p.Land == land).Select(w.SpotOf).ToList(); if (land == Place.Plain) { spots.Add(w.InsightSpot(land, InsightDef.Seat)); spots.Add(w.InsightSpot(land, InsightDef.Stall)); }
                Check(g.AllReached(spots, w.Floor, tuning.PlayerRadius), "cut off on " + land + " in map" + n); shapes.Add(land + string.Join(";", spots));
                foreach (Vec2 at in spots) { Check(!g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.9f), "inside something"); Check(g.Gates.Values.All(p => Vec2.Distance(p, at) >= 4) && w.VeinOf(land).Eyes.All(p => Vec2.Distance(p, at) > 2.2f) && w.HerbsOf(land).Beds.All(b => Vec2.Distance(b.at, at) > 2.2f), "on top of something on " + land + " in map" + n); Equal(1, spots.Count(p => Vec2.Distance(p, at) < 3), "two in one place"); }
                foreach (InsightPlace p in d.Places.Where(p => p.Land == Place.Coast && land == Place.Coast)) { w.WaitTide(p.When == InsightHour.LowTide ? TidePhase.Low : TidePhase.High); Check(!w.IsSunk(w.SpotOf(p)), p.Id + " is under water at its own hour in map" + n); }
            }
            worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds);
            Vec2 seat = w.InsightSpot(Place.Plain, InsightDef.Seat), stall = w.InsightSpot(Place.Plain, InsightDef.Stall); Check(stall.Y < seat.Y && Vec2.Distance(seat, stall) < 11, "she cannot see him in map" + n);
        }
        Equal(90, shapes.Count, "every world the same");
        // Known maps have not moved.
        World one = Started(seed: "w1").World, two = Started(seed: "w1").World; one.InsightSpot(Place.Plain, "stump"); Check(one.FeudCamp("flagmaker").Equals(two.FeudCamp("flagmaker")) && one.CampAt.Equals(two.CampAt), "an older world moved"); two.FeudCamp("flagmaker"); Equal(two.SpotOf(two.Insight.Places[0]), one.SpotOf(one.Insight.Places[0]), "the order of asking matters");
    }

    static InsightPlace SitAt(GameFlow f, string id)
    {
        World w = f.World; InsightPlace p = w.Insight.Places.Find(x => x.Id == id); Visit(f, p.Land); Hush2(f, p); Tame(w); Stand(f, w.SpotOf(p) + new Vec2(0, -0.3f)); Hush2(f, p); Frames(f, 1); Check(w.HasFound(p), "not found: " + id); Equal("insight." + id, w.WildThing, "in reach"); return p;
    }
    /// <summary>Its own hour, and nobody else about.</summary>
    static void Hush2(GameFlow f, InsightPlace p)
    {
        World w = f.World; Quiet(f); if (p.When == InsightHour.ThirdDay) while (w.Day % 3 != 0) w.PassDays(1); if (w.AtPlain) Calm(w); if (w.AtCoast) w.WaitTide(p.When == InsightHour.LowTide ? TidePhase.Low : TidePhase.High);
        if (w.InTown) { w.TownMs = MsOf(w, p.When == InsightHour.Night ? TownHour.Night : p.When == InsightHour.Dusk ? TownHour.Dusk : TownHour.Day); w.Watch.Clear(); }
    }

    /// <summary>A hand that sees late and moves only so fast.</summary>
    static Func<World, PlayerInput> Eye(int lateMs, float speed, float shake = 0)
    {
        var seen = new Queue<Vec2>(); Vec2 hand = Vec2.Zero; bool placed = false;
        return w =>
        {
            w.Watch.Clear(); // the night watch has a test of its own
            if (w.Trance == null) return new PlayerInput { AimPoint = hand };
            seen.Enqueue(w.Trance.Spark); if (!placed) { hand = w.PlayerPos; placed = true; }
            Vec2 goal = seen.Count > lateMs / 10 ? seen.Dequeue() : hand; goal += new Vec2((float)Math.Sin(w.TimeMs / 170.0), (float)Math.Cos(w.TimeMs / 230.0)) * shake;
            hand += (goal - hand).NormalizedOr(Vec2.Zero) * Math.Min(Vec2.Distance(goal, hand), speed * 0.01f); return new PlayerInput { AimPoint = hand };
        };
    }

    static void InsightTrance()
    {
        GameFlow f = Over(Place.Plain); World w = f.World; string told = "";
        foreach (InsightPlace p in w.Insight.Places)
        {
            SitAt(f, p.Id); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); Choose(f, "ui.insight.sit"); Check(w.Trance != null && !w.IsSafePoint && Vec2.Distance(w.PlayerPos, w.SpotOf(p)) < 0.01f, "not sitting at " + p.Id); Equal(f.T("ui.insight.rise"), f.InteractPrompt, "how to get up"); int day = w.Day;
            f.Autopilot = Eye(160, 6, 0.12f); long from = w.TimeMs; for (int i = 0; i < 4000 && w.Trance != null; i++) { f.Update(0.01); if (i == 300) Whole(f.TrialLine); }
            Check(w.KnowsArt(p.Command), "a decent eye lost it at " + p.Id); told += p.Id + " " + ((w.TimeMs - from) / 1000.0).ToString("0") + "s "; Equal(GameScreen.Talk, f.Screen, "nothing was said"); Whole(f.TalkLine); CloseBoard(f); Check(w.Day == day + w.Insight.Days && w.PlayerHp == w.MaxHp, "what it cost");
            f.Autopilot = Idle; f.Press(GameAction.Interact); if (f.Screen == GameScreen.Talk) { Whole(f.TalkLine); CloseBoard(f); }
        }
        Console.WriteLine("      (mắt chậm 0,16 giây theo được cả mười: " + told + ")"); Check(w.HasAllFive && w.InsightsWon == 10 && w.InsightsFound == 10, "all of them");
        // Whoever does not look, walks off or is slow gets nothing, and can sit down again.
        int slow = 0;
        foreach (InsightPlace p in w.Insight.Places)
        {
            GameFlow g = Over(Place.Plain); World x = g.World; SitAt(g, p.Id); x.SitDown(p); if (p.Id == "stump") { g.Autopilot = y => new PlayerInput { AimPoint = y.PlayerPos + new Vec2(4, 0) }; for (int i = 0; i < 4000 && x.Trance != null; i++) g.Update(0.01); Check(!x.KnowsArt(p.Command), "for nothing"); Equal(g.T("ui.insight.lost_faded"), g.Message, "why"); SitAt(g, p.Id); x.SitDown(p); Check(x.Trance != null, "only once"); g.Autopilot = y => new PlayerInput { Move = new Vec2(1, 0) }; Frames(g, 3); Check(x.Trance == null, "walking while sitting"); SitAt(g, p.Id); x.SitDown(p); g.Press(GameAction.Interact); Check(x.Trance == null, "cannot get up"); SitAt(g, p.Id); x.SitDown(p); }
            g.Autopilot = Eye(300, 3.6f, 0.2f); for (int i = 0; i < 4000 && x.Trance != null; i++) g.Update(0.01); if (x.KnowsArt(p.Command)) slow++;
        }
        Console.WriteLine("      (mắt chậm 0,3 giây, tay run: được " + slow + "/10 ở lần ngồi đầu)");
        // At the wrong hour the place says when.
        w = Over(Place.Town).World; f = Over(Place.Town); w = f.World; SitAt(f, "bell"); w.TownMs = MsOf(w, TownHour.Day); Frames(f, 1); InsightPlace bell = w.Insight.Places.Find(p => p.Id == "bell"); Equal("hour", w.WhyNotSit(bell), "by day"); f.Press(GameAction.Interact); Check(f.TalkLine.Contains(f.T("ui.insight.when.night")) && !Offers(f, "ui.insight.sit"), "no word of when"); CloseBoard(f); Whole(f.InsightTodoLine); Check(f.InsightMarks().Any(m => m.found), "not on the map");
    }

    static void InsightGrows()
    {
        GameFlow f = Over(Place.Plain); World w = f.World; w.RehearseSpell(Command.Snare, 0); InsightPlace p = SitAt(f, "stump"); Equal("known", w.WhyNotSit(p), "learned twice"); Check(f.InsightMarks().Any(), "a ripe one is not on the map"); Whole(f.InsightTodoLine);
        f.Press(GameAction.Interact); Equal(3, f.TalkOptions.Count, "two ways and out"); f.Press(GameAction.Choice2); Check(w.Trance != null && w.Trance.Branch == 2, "not that way"); f.Autopilot = Eye(160, 6, 0.1f); for (int i = 0; i < 4000 && w.Trance != null; i++) f.Update(0.01); Equal(2, w.BranchOf(Command.Snare), "grown"); Whole(f.TalkLine); CloseBoard(f); Whole(f.RipeLine(SkillBook.Find("wood.snare"))); Check(!f.InsightMarks().Any(m => m.name == f.T("ui.insight.name.stump")), "still on the map");
        SitAt(f, "stump"); f.Press(GameAction.Interact); Equal(2, f.TalkOptions.Count, "the other way"); Whole(f.TalkLine); CloseBoard(f); Equal("known", w.WhyNotSit(p, 2), "the same way again"); Equal(null, w.WhyNotSit(p, 1), "the other way is shut");
    }

    static void TeaStory()
    {
        foreach (string end in new[] { "turned", "farewell", "quiet" })
        {
            GameFlow f = Over(Place.Plain, "w1"); World w = f.World; string she = w.Insight.TeaSeller.Id, he = w.Insight.Sitter.Id; w.Coins = 40; Tame(w); Calm(w); Frames(f, 1);
            string At(string who, string option) { Visit(f, Place.Plain); Calm(w); Tame(w); w.PlayerHp = w.MaxHp; Frames(f, 1); return Tell(f, who, option); }
            At(she, null); Check(!Asks(f, she, "talk.ask.tea_prints") && !Asks(f, he, "talk.ask.sit_behind"), "too early"); At(she, "talk.ask.tea_sitter"); At(he, "talk.ask.sitter"); w.QiMilli = 0; int coins = w.Coins;
            for (int i = 0; i < 10; i++) { InsightPlace p = w.Insight.Places[i]; At(she, "talk.ask.tea"); Check(w.HasHeardOf(p) && w.QiMilli > 59000, "tea without a word about " + p.Id); if (i == 4) Check(f.InsightMarks().Count(m => !m.found) == 4, "not marked"); }
            At(she, "talk.ask.tea"); Equal(coins - 22, w.Coins, "eleven cups"); Check(w.Villagers.Count > 0 && f.InsightMarks().All(m => !m.found), "found from hearsay");
            foreach (InsightPlace p in w.Insight.Places) { w.Hear("insight.found." + p.Id); if (p.Id == "stubble") At(she, null); if (p.Id == "pool") At(she, null); } At(she, "talk.ask.tea_prints");
            foreach (Command c in new[] { Command.Snare, Command.Crows, Command.Weight, Command.Bell }) w.LearnArt(c); Check(!w.HasAllFive && !Asks(f, he, "talk.ask.sit_behind"), "four are enough"); w.LearnArt(Command.Moon); Check(w.HasAllFive, "five"); Whole(f.InsightTodoLine); At(he, "talk.ask.sit_behind"); Check(!Asks(f, he, "talk.ask.sit_behind"), "twice"); At(she, "talk.ask.tea_owned"); Equal(null, w.TeaEnd, "over already");
            string line = At(she, "talk.ask.tea_" + end); Check(line.Contains(f.NameOf(w.Goods.Find(World.PrizeOfTea(end)))), "no word of the gift"); Equal(end, w.TeaEnd, "the end"); Check(w.Bag.Exists(i => i.Def.Id == World.PrizeOfTea(end)), "no gift"); Check(!Asks(f, she, "talk.ask.tea_" + end), "ends twice"); At(she, null); Villager him = w.PersonOf(he);
            Visit(f, Place.Plain); Equal(end != "farewell", w.IsHere(him), "where he is"); if (end == "turned") { Check(Vec2.Distance(him.Position, w.InsightSpot(Place.Plain, InsightDef.Stall)) < 2.2f, "not at the stall"); At(he, "talk.ask.sitter_forty"); }
            foreach (string t in new[] { "abbot", "wanderer" }) { Whole(f.T("talk.ask.sitter_" + t)); Whole(f.T("talk." + t + ".sitter")); }
        }
    }

    static void SpellWords()
    {
        GameFlow f = Over(Place.Plain); World w = f.World; InsightDef d = w.Insight; Equal(10, d.Places.Count, "places");
        foreach (InsightPlace p in d.Places) { foreach (string k in new[] { "name.", "text.", "won.", "rumour." }) Whole(f.T("ui.insight." + k + p.Id)); Whole(f.T("ui.insight.when." + p.When.ToString().ToLowerInvariant())); for (int i = 1; i <= 2; i++) Whole(f.T("ui.branch." + p.ArtId + "." + i)); Check(SkillBook.Find(p.ArtId) != null, p.ArtId); }
        foreach (Element e in Enum.GetValues(typeof(Element))) { Whole(f.T("ui.element." + e.ToString().ToLowerInvariant())); Equal(2, Spells.Count(c => World.ElementOf(c) == e), "spells of " + e); }
        foreach (string k in new[] { "ui.spell.wheel", "ui.spell.over", "ui.spell.feeds", "ui.insight.began", "ui.insight.lost_rose", "ui.insight.lost_broken", "ui.insight.lost_faded", "ui.insight.cycle", "ui.insight.prints_1", "ui.insight.prints_2", "ui.insight.prints_3", "ui.insight.prints_4", "talk.teaseller.tea_0", "talk.teaseller.tea_1", "talk.teaseller.tea_2", "talk.teaseller.tea_3", "talk.teaseller.tea_4", "talk.teaseller.tea_none", "talk.teaseller.waiting_3", "talk.sitter.no_name", "talk.teaseller.no_name" }) Whole(f.T(k));
        foreach (Foe2 x in w.Wilds.Foes.Select(x => new Foe2 { Id = x.Id }).Concat(w.Greats.All.Select(g => new Foe2 { Id = g.Foe.Id }))) Check(x.Id == World.Bandit || w.Elements.Natures.ContainsKey(x.Id), "what is " + x.Id + " made of");
        var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3])); var missing = SpellSprites.Concat(d.Places.Select(p => "insight_" + p.Id)).Where(n => !drawn.Contains(n)).ToList(); Check(missing.Count == 0, "not drawn: " + string.Join(", ", missing));
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"stump\", \"land\": \"Plain\", \"when\": \"Any\"", "\"id\": \"stump\", \"land\": \"Plain\", \"when\": \"Night\"", "a night that never comes"); Bad("\"id\": \"pool\"", "\"id\": \"surf\"", "two of one"); Bad("\"artId\": \"water.moon\"", "\"artId\": \"water.sun\"", "an unknown spell"); Bad("\"limitMs\": 26000, \"slip", "\"limitMs\": 8000, \"slip", "too quick for anybody"); Bad("\"warmMs\": 1000", "\"warmMs\": 1005", "half a tick");
        void Worse(string from, string to, string what) { Check(abilityJson.Contains(from), "no " + from); Throws<DataException>(() => ArtCatalog.Parse(abilityJson.Replace(from, to), WithGoods()), what); } Worse("\"boar\": \"Earth\"", "\"boar\": \"Mud\"", "a sixth element"); Worse("\"boar\": \"Earth\"", "\"unicorn\": \"Earth\"", "an unknown foe"); Worse("\"ripe\": 12", "\"ripe\": 0", "ripe from the start");
    }
    struct Foe2 { public string Id; }

    /// <summary>The careful player again, who now also has a chain of spells to throw between the blows.</summary>
    static Func<World, PlayerInput> Mage(Command[] ring) { int at = 0; return w => { PlayerInput i = Hunter(w); Vec2 to = w.ShadePos - w.PlayerPos; if (i.Press == Command.Dash || w.Shade == ShadePhase.Telegraph && w.ShadeElapsedMs > 250 || w.Shade == ShadePhase.Rush || w.Action != PlayerAction.None || !w.ShadeHere) return i; for (int k = 0; k < ring.Length; k++) { Command c = ring[(at + k) % ring.Length]; if (w.ArtReadyAt(c) > w.TimeMs || w.QiMilli < 14000 || to.Length > 4) continue; at = (at + k + 1) % ring.Length; i.Press = c; break; } return i; }; }
    static void SpellFights()
    {
        string told = ""; Command[] ring = { Command.Snare, Command.Lotus, Command.Pillar, Command.Needles, Command.Tide };
        foreach (string foe in new[] { "boar", "wisp", "stone", "mirror" })
        {
            (double s, int lost) Fight(bool spells) { World w = Meeting(foe, out _); foreach (Command c in ring) w.LearnArt(c); w.PlayerHp = w.MaxHp; w.QiMilli = w.MaxQi * 1000; long from = w.TimeMs; var log = RunUntil(w, x => !x.InTrial, spells ? Mage(ring) : Hunter, 120000); Check(w.Place != Place.Landing, "lost to " + foe + " with spells " + spells); return ((w.TimeMs - from) / 1000.0, log.Where(e => e.Kind == EventKind.PlayerHit).Sum(e => e.Amount)); }
            var bare = Fight(false); var with = Fight(true); told += foe + " " + bare.s.ToString("0") + "→" + with.s.ToString("0") + "s mất " + with.lost + "  "; Check(with.s <= bare.s * 1.15 + 6 && with.s > 1.5, foe + ": " + bare.s + " against " + with.s);
        }
        Console.WriteLine("      (không phép rồi có phép: " + told + ")");
    }

    static void SpellSaved() => WithStore(store =>
    {
        // Written by the version before the spells, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v25.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World;
        Check(w.AtPlain && w.Day == 6 && w.Realm == Realm.Soul && w.SoulsHelped == 1 && w.InsightsFound == 0 && w.InsightsWon == 0 && w.LandMap.Ground.Solid.Count == 176 && Vec2.Distance(w.PlayerPos, new Vec2(32.5f, 17.67f)) < 0.01f, "the old world");
        void Again(string where) { CloseBoard(f); Hold(f); w.GreatHere.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where + ": " + f.Message); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        Again("before"); InsightPlace p = SitAt(f, "stump"); w.GreatHere.At = Vec2.Zero; w.SitDown(p); f.Press(GameAction.Save); Check(f.Message != f.T("ui.save.done"), "saved in the middle of it"); f.Autopilot = Eye(160, 6); for (int i = 0; i < 4000 && w.Trance != null; i++) f.Update(0.01); Check(w.KnowsArt(Command.Snare), "not in an older world"); f.Autopilot = Idle; CloseBoard(f); Frames(f, 2); Again("after"); Check(w.KnowsArt(Command.Snare) && w.PracticeOf(Command.Snare) == 0 && w.HasFound(p), "what was kept");
        w.RehearseSpell(Command.Snare, 2); w.RestoreSpell(Command.Snare, 12, 2); w.LearnArt(Command.Bell); w.RestoreSpell(Command.Bell, 7, 0); w.Hear("tea_owned"); Again("grown"); Check(w.BranchOf(Command.Snare) == 2 && w.PracticeOf(Command.Bell) == 7 && w.CanEndTea, "what grew");
        string json = File.ReadAllText(store.MainPath); void Bad(string pattern, string to, string what) { Check(System.Text.RegularExpressions.Regex.IsMatch(json, pattern), "no " + pattern); Throws<DataException>(() => SaveCodec.Read(System.Text.RegularExpressions.Regex.Replace(json, pattern, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"practice\": 7", "\"practice\": 99", "riper than ripe"); Bad("\"practice\": 12", "\"practice\": 3", "grown before it was ripe"); Bad("\"branch\": 2", "\"branch\": 3", "a third way");
    });
}
