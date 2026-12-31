using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using VanDao.Core;

static partial class CoreTests
{
    /// <summary>Somebody who has been taught, standing in one of the six lands.</summary>
    static GameFlow OnLand(Place land, Realm realm = Realm.Foundation, string seed = "road1", string save = "no-such-folder/slot.json")
    {
        GameFlow f = Field(seed, save); World w = f.World; Grow(w, realm); w.RehearseBorrowing();
        if (land == Place.Sky) w.RehearseRise(); else if (land == Place.Mount) w.RehearseMount(); else if (land == Place.Nether) w.RehearseNether(); else if (land != Place.Plain) { w.RehearseStand(w.LandMap.Ground.Gates[land]); w.WalkTo(land); }
        Equal(land, w.Place, "there"); f.Autopilot = null; Settle(f); return f;
    }
    static void Settle(GameFlow f) { World w = f.World; if (w.AtNether) { w.RehearseWarmth(); w.RehearseQi(); w.RehearseHealth(); } else HushAll(f); if (w.Realm > Realm.Qi) w.QiMilli = w.MaxQi * 1000; }
    static Treading Tread(GameFlow f, int lie = 0, string how = "borrow")
    {
        World w = f.World; Settle(f); w.RehearseLie(lie); Settle(f);
        if (how == "borrow") w.Borrow(); else if (how == "return") w.RepayLand(); else w.BreatheAlong();
        Check(w.Tread != null, "no steps: " + how + " in " + w.Place + ", " + w.WhyNotBorrow + ", safe " + w.IsSafePoint); return w.Tread;
    }
    /// <summary>A player who sees where the next step is a moment late.</summary>
    static bool WalkSteps(GameFlow f, int lateMs, out int faults)
    {
        World w = f.World; Treading t = w.Tread; var seen = new Queue<Vec2>(); Vec2 goal = w.PlayerPos; faults = 0;
        for (int i = 0; i < 9000 && w.Tread == t; i++)
        {
            Settle(f); if (t.Showing(w.TimeMs)) { w.Tick(default); continue; }
            seen.Enqueue(w.StepAt(t, t.Next)); if (seen.Count > lateMs / 10) goal = seen.Dequeue(); Vec2 to = goal - w.PlayerPos;
            bool ring = t.RingMs >= 0 && Math.Abs(Vec2.Distance(w.PlayerPos, t.Middle) - (w.TimeMs - t.RingMs) / 1000f * w.Terrain.RingSpeed) < 0.3f;
            var input = new PlayerInput { AimPoint = goal, Move = to.Length > 0.12f ? to.NormalizedOr(Vec2.Zero) : Vec2.Zero };
            if (t.Land == Place.Sky && to.Length > 2.1f || ring && to.Length > 0.5f) input.Press = Command.Dash;
            w.Tick(input); faults = t.Faults;
        }
        return t.Next == t.Steps.Count;
    }

    static void LandSpots()
    {
        foreach (string seed in new[] { "road1", "w1", "w2", "w3" })
            foreach (Place land in World.LendingLands)
            {
                GameFlow f = OnLand(land, Realm.Foundation, seed); World w = f.World; WildMap g = w.LandMap.Ground; var spots = new List<Vec2> { w.LieSpot(land, "lie.0"), w.LieSpot(land, "lie.1") };
                if (land == Place.Plain) { spots.Add(w.LieSpot(land, World.TeacherSpot)); spots.Add(w.LieSpot(land, World.MoundSpot)); } if (land == Place.Town) spots.Add(w.LieSpot(land, World.StoneSpot)); if (land == Place.Mount) spots.Add(w.LieSpot(land, World.HollowSpot));
                Check(Vec2.Distance(spots[0], spots[1]) > 8, "both in one place"); Check(g.AllReached(spots, w.Floor, tuning.PlayerRadius), "out of reach: " + seed + " " + land);
                foreach (Vec2 at in spots) { Check(g.Solid.TrueForAll(c => Vec2.Distance(c.Position, at) > c.Radius + 0.3f), "inside something"); foreach (Vec2 gate in g.Gates.Values) Check(Vec2.Distance(gate, at) > 2.5f, "in the gate: " + seed + " " + land); foreach (LandmarkDef l in w.Land.Def.Landmarks) Check(Vec2.Distance(g.Points[l.Id], at) > 1.8f, "on " + l.Id); }
                for (int i = 0; i < 2; i++) { Treading t = Tread(f, i); Equal(w.Terrain.Steps, t.Steps.Count, "steps"); Vec2 from = t.Middle; foreach (Vec2 s in t.Steps) { float d = Vec2.Distance(from, s); Check(d > 0.7f && d <= 3.05f, "a step of " + d); Check(g.AllReached(new List<Vec2> { s }, w.Floor, tuning.PlayerRadius), "a step nobody can stand on"); from = s; } w.RehearseTreadDone(); w.LandsHeld.Clear(); }
            }
    }

    static void LandHands()
    {
        foreach (Place land in World.LendingLands)
        {
            string told = ""; int slowWon = 0;
            foreach (int late in new[] { 250, 400 })
            {
                int won = 0, faults = 0; for (int i = 0; i < 8; i++) { GameFlow f = OnLand(land, Realm.Foundation, "road" + (1 + i / 2)); Tread(f, i % 2); if (WalkSteps(f, late, out int n)) { won++; Check(f.World.LandsHeld.Contains(land), "nothing lent"); } faults += n; }
                told += (told == "" ? "" : "; ") + "chậm " + late / 1000.0 + " s: " + won + "/8, trượt " + faults; if (late == 250) Check(won >= 7, land + " is too hard: " + won); else slowWon = won;
            }
            Check(slowWon >= 4, land + " is only for quick hands: " + slowWon);
            GameFlow idle = OnLand(land); Tread(idle); for (int i = 0; i < 3000 && idle.World.Tread != null; i++) { Settle(idle); idle.World.Tick(default); } Check(idle.World.Tread == null && idle.World.LandsHeld.Count == 0, "standing still is enough in " + land);
            Console.WriteLine("      (" + land + ": " + told + ")");
        }
    }

    static void LandDebts()
    {
        GameFlow f = OnLand(Place.Plain); World w = f.World; TerrainDef d = w.Terrain; Equal(1, w.LandRoom, "room"); f.Autopilot = Idle;
        f.Press(GameAction.Land); Frames(f, 2); Equal(f.T("ui.refused.land_none"), f.Message, "empty hands");
        w.RehearseLie(0); Frames(f, 1); Check(f.InteractPrompt == f.T("ui.prompt.land.lie"), "asked: " + f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); f.TalkOptions[0].Pick(); Check(w.Tread != null && !w.IsSafePoint, "begun"); Whole(f.TrialLine); w.RehearseTreadDone(); Frames(f, 1);
        Check(w.LandsHeld.SequenceEqual(new[] { Place.Plain }) && w.WhyNotBorrow == "held" && !w.CanBorrow, "held"); Whole(f.LandLine); w.RehearseHealth();
        w.LooseLands(); w.Tick(new PlayerInput { AimPoint = w.PlayerPos + new Vec2(3, 0) }); Check(w.LandsHeld.Count == 0 && w.LandWorks.Count == 1 && w.LandsOwed[Place.Plain] == w.Day && w.WhyNotBorrow == "owed", "let go and owed"); Whole(f.LandLine);
        Run(w, 3000, Idle); Equal(0, w.LandWorks.Count, "over");
        w.RehearseLie(1); Settle(f); w.QiMilli = 0; Check(!w.CanRepayLand, "with nothing to give"); int qi; Tread(f, 1, "return"); qi = w.QiMilli; w.RehearseTreadDone(); Check(qi - w.QiMilli == d.ReturnQi * 1000 && w.LandsOwed.Count == 0 && w.TrustOf(Place.Plain) == 1, "given back"); w.Tick(default);
        // The same land believes somebody once a day.
        w.RehearseHeld(Place.Plain); w.LooseLands(); Run(w, 3000, Idle); Tread(f, 0, "return"); w.RehearseTreadDone(); Equal(1, w.TrustOf(Place.Plain), "twice in a day"); w.PassDays(1); w.LandsOwed[Place.Plain] = w.Day; Tread(f, 0, "return"); w.RehearseTreadDone(); Check(w.TrustOf(Place.Plain) == 2 && w.Trusts(Place.Plain) && w.TrustingLands == 1, "a day later"); Frames(f, 1);
        // What is walked away from is not lent.
        Tread(f, 0); w.RehearseStand(w.Tread.Middle + new Vec2(d.Leave + 2, 0)); w.Tick(default); Check(w.Tread == null && w.LandsHeld.Count == 0, "walked away");
        for (int r = 0; r < 5; r++) { w.Realm = (Realm)r; Check(w.LandRoom >= r && w.LandRoom <= r + 1, "each realm carries more"); } w.Realm = Realm.Foundation; w.RehearseHeld(Place.Coast); Equal("full", w.WhyNotBorrow, "no more room"); w.LandsHeld.Clear();
        // Nobody who has not been taught sees anything there.
        w.Heard.Remove("land_taught"); w.RehearseLie(0); Check(w.WildThing == null && !w.CanBorrow, "untaught"); f.Press(GameAction.Land); Equal(f.T("ui.land.unknown"), f.Message, "it says nothing");
        w.Realm = Realm.Qi; Check(!w.CanLearnBorrowing, "too light");
    }

    /// <summary>One beast on the plain, awake and at the given distance.</summary>
    static World AgainstLand(out GameFlow f, float away, Realm realm = Realm.Core)
    {
        f = OnLand(Place.Plain, realm); World w = f.World; w.RehearseStand(OpenRoadSpot(w)); w.LandsOwed[Place.Plain] = w.Day; w.RehearseCreditor(); for (int i = 0; i < 50 && !w.CreditorOn; i++) w.Tick(new PlayerInput { Move = new Vec2(1, 0), AimPoint = w.PlayerPos + new Vec2(1, 0) });
        Check(w.CreditorOn && w.Hunted, "nobody came"); w.ShadePos = w.PlayerPos + new Vec2(away, 0); w.LandsOwed.Clear(); return w;
    }

    static void LandForces()
    {
        foreach (Place land in World.LendingLands)
        {
            World w = AgainstLand(out GameFlow f, 3); w.RehearseHeld(land); int hp = w.ShadeHp, held = 0, pushed = 0, struck = 0, safe = 0; Vec2 from = w.ShadePos; bool wet = false;
            w.LooseLands(); for (int i = 0; i < 260 && w.ShadeHere; i++) { w.PlayerHp = w.MaxHp; Vec2 before = w.ShadePos; w.Tick(new PlayerInput { AimPoint = w.ShadePos }); if (w.ShadePos.X > before.X + 0.05f) pushed++; if (w.PlayerInvulnerable) safe++; wet |= w.FoeWet; foreach (GameEvent e in w.Events) { if (e.Kind == EventKind.FoeHeld) held++; if (e.Kind == EventKind.LandStruck) struck++; } }
            int hurt = hp - w.ShadeHp; Check(hurt > 0 && held > 0, land + " does nothing: " + hurt + ", " + held); Check(w.LandsOwed.ContainsKey(land), "for free"); if (land == Place.Plain) Check(pushed > 5, "the grass does not push"); if (land == Place.Coast) Check(wet, "dry"); if (land == Place.Town) Check(struck == 3 && held == 3, "three strokes: " + struck); if (land == Place.Sky) Check(safe >= 140, "not lifted: " + safe);
            if (land == Place.Nether) { w.SetShade(ShadePhase.Recover); int all = w.ShadeHp; w.DamageShade(20, false); int dark = all - w.ShadeHp; while (w.LandWorks.Count > 0) { w.PlayerHp = w.MaxHp; w.Tick(default); } w.SetShade(ShadePhase.Recover); all = w.ShadeHp; w.DamageShade(20, false); Check(dark > all - w.ShadeHp, "the dark hides nothing"); }
        }
        // A mountain can be stepped away from, a wave does not turn round.
        World v = AgainstLand(out _, 6.5f); v.RehearseHeld(Place.Mount); v.LooseLands(); int was = v.ShadeHp; for (int i = 0; i < 100; i++) { v.PlayerHp = v.MaxHp; v.Tick(new PlayerInput { AimPoint = v.PlayerPos + new Vec2(-5, 0) }); } Equal(was, v.ShadeHp, "the wrong way");
        // Trust makes it stronger, and so does another realm.
        int Hurt(int trust, Realm realm) { World w = AgainstLand(out _, 3, realm); w.RehearseTrust(Place.Mount, trust); w.RehearseHeld(Place.Mount); w.LooseLands(); int hp = w.ShadeHp; for (int i = 0; i < 90; i++) { w.PlayerHp = w.MaxHp; w.Tick(new PlayerInput { AimPoint = w.ShadePos }); } return hp - w.ShadeHp; }
        int weak = Hurt(0, Realm.Foundation), sure = Hurt(5, Realm.Foundation), high = Hurt(0, Realm.Soul); Check(sure > weak && high > weak, "no stronger: " + weak + ", " + sure + ", " + high);
        // In somebody else's dream there is no ground.
        GameFlow g = OnLand(Place.Plain); g.World.RehearseHeld(Place.Plain); g.World.RehearseDream("porter", 1); g.World.LooseLands(); g.World.Tick(default); Equal(1, g.World.LandsHeld.Count, "in a dream");
    }

    static void LandCreditors()
    {
        foreach (Place land in World.LendingLands)
        {
            GameFlow f = OnLand(land); World w = f.World; Settle(f); w.RehearseLie(0); w.LandsOwed[land] = w.Day; for (int i = 0; i < 60; i++) { Settle(f); w.Tick(new PlayerInput { Move = new Vec2(i / 10 % 2 * 2 - 1, 0) }); } Check(!w.CreditorOn, "before the day");
            w.RehearseTrust(land, 2); w.RehearseCreditor(); f.Autopilot = x => new PlayerInput { Move = new Vec2(x.TimeMs / 300 % 2 * 2 - 1, 0) }; for (int i = 0; i < 200 && !w.CreditorOn; i++) { Settle(f); Frames(f, 1); }
            Check(w.CreditorOn && w.Hunted && w.Foe.Id == World.CreditorFoe + land.ToString().ToLowerInvariant(), "nobody came in " + land); Whole(f.TrialLine); Whole(f.T("ui.foe." + w.Foe.Id)); Whole(f.T("ui.foe." + w.Foe.Id + ".gone")); Equal(f.T("ui.shade.beast." + w.Foe.Id).Substring(0, 12), f.Message.Substring(0, 12), "says what it wants");
            w.DamageShade(100000); Frames(f, 1); Check(!w.Hunted && !w.CreditorOn && w.LandsOwed.Count == 0 && w.TrustOf(land) == 1, "beaten off"); for (int i = 0; i < 60; i++) { Settle(f); Frames(f, 1); } Check(!w.CreditorOn, "again");
        }
        World v = AgainstLand(out GameFlow g, 3); int years = v.Years; v.LandsOwed[Place.Plain] = v.Day - 9; v.DamagePlayer(5000, "test"); Check(v.PlayerAlive && v.AtPlain && !v.Hunted && v.LandsOwed.Count == 0 && v.Years == years - v.Terrain.CreditorYears, "it takes what is owed");
        v = AgainstLand(out g, 3); v.LandsOwed[Place.Plain] = v.Day - 9; v.RehearseStand(v.PlayerPos + new Vec2(v.PlayerPos.X > v.Floor.X / 2 ? -30 : 30, 0)); for (int i = 0; i < 40; i++) v.Tick(new PlayerInput { Move = new Vec2(1, 0) }); Check(!v.CreditorOn && !v.Hunted && v.LandsOwed.Count == 1, "outrun, not settled"); v.PassDays(1); Check(v.DueHere, "tomorrow again");
    }

    static World NearSpirit(string seed = "road1")
    {
        World w = OnLand(Place.Plain, Realm.Soul, seed).World; foreach (Place p in new[] { Place.Plain, Place.Coast, Place.Mount, Place.Nether }) w.RehearseTrust(p, w.Terrain.TrustedAt); return w;
    }

    static void LandGate()
    {
        GameFlow f = OnLand(Place.Plain, Realm.Soul); World w = f.World; w.Progress = World.FullProgress; w.Pages = World.FullPages; Check(!w.KnowsWayUp && !w.ReadyToAscend && w.BreathingLand == null, "nothing done yet"); w.PassDays(1); Whole(f.StandingLine);
        foreach (Place p in new[] { Place.Plain, Place.Coast, Place.Mount }) w.RehearseTrust(p, 5); Check(!w.ReadyForBreath, "three lands"); w.RehearseTrust(Place.Sky, 1); Check(!w.ReadyForBreath, "one that hardly knows them"); w.RehearseTrust(Place.Sky, 2); Check(w.ReadyForBreath, "four"); w.LandsOwed[Place.Town] = w.Day; Check(!w.ReadyForBreath && w.BreathingLand == null, "with a debt"); w.LandsOwed.Clear();
        int open = 0; var lands = new HashSet<Place>(); for (int i = 0; i < 180; i++) { if (w.BreathingLand is Place p) { open++; lands.Add(p); Check(w.Trusts(p), "a stranger"); } w.PassDays(1); } Check(open == 40, "two days in nine: " + open); Check(lands.Count >= 3, "always the same land");
        while (!(w.BreathingLand == Place.Plain)) w.PassDays(1); Settle(f); w.RehearseLie(1 - w.BreathLie); Check(!w.CanBreatheAlong, "at the other place"); f.Autopilot = Idle; Frames(f, 2); Equal(f.T("ui.land.stirs"), f.Message, "it can be felt");
        Treading t = Tread(f, w.BreathLie, "breath"); Equal(w.Terrain.BreathSteps, t.Steps.Count, "nine"); w.RehearseStand(t.Middle + new Vec2(t.Middle.X > w.Floor.X / 2 ? -9 : 9, 0)); w.Tick(default); Check(w.Tread == null && w.BreathingLand == null, "it holds its breath"); int waited = 0; while (!(w.BreathingLand == Place.Plain)) { w.PassDays(1); waited++; } Check(waited > 5, "too soon again: " + waited);
        Tread(f, w.BreathLie, "breath"); bool won = WalkSteps(f, 250, out int faults); if (!won) { do w.PassDays(1); while (w.BreathingLand != Place.Plain); Tread(f, w.BreathLie, "breath"); won = WalkSteps(f, 250, out faults); } Check(won && w.Heard.Contains("ground_breathed") && w.KnowsWayUp && w.ReadyToAscend, "nine steps");
        w.LandsOwed[Place.Coast] = w.Day; Check(!w.ReadyToAscend, "a debt shuts it again"); w.LandsOwed.Clear(); w.RehearseTrust(Place.Sky, 1); Check(!w.ReadyToAscend, "and so does lost trust");
        // The list at the vein says no more than the player has been told.
        List<string> Asks() => w.GateNeeds.FindAll(n => n.Must && !n.Met).ConvertAll(n => n.Id); foreach (GateNeed n in w.GateNeeds) { Whole(string.Format(f.T("ui.need." + n.Id), n.Args)); if (!n.Met) Whole(f.T("ui.need." + n.Id + ".how")); }
        w.Heard.Remove("way_told"); Equal("spirit", string.Join(",", Asks()), "told too much"); w.Hear("way_told"); w.LandsOwed[Place.Coast] = w.Day; w.Heard.Remove("ground_breathed"); Equal("trust,nodebt,breath", string.Join(",", Asks()), "what is missing"); foreach (GateNeed n in w.GateNeeds) { Whole(string.Format(f.T("ui.need." + n.Id), n.Args)); if (!n.Met) Whole(f.T("ui.need." + n.Id + ".how")); }
    }

    /// <summary>Dodges like before, runs from the great ones as long as there is time, and keeps one land for the last.</summary>
    static PlayerInput SpiritStormwise(World w, bool wasteful = false)
    {
        Bolt big = w.Bolts.Find(b => b.Size != BoltSize.Plain && b.Locked);
        if (big != null && w.StormAids > 0 && (big.Size == BoltSize.Last || wasteful || w.StormAids > 1 && Vec2.Distance(big.Position, w.PlayerPos) < w.RadiusOf(big) - 0.5f && big.StrikeMs - w.TimeMs < 250)) w.LooseLands();
        if (big != null && big.Size == BoltSize.Great && Vec2.Distance(big.Position, w.PlayerPos) < w.RadiusOf(big) + 0.2f)
        {
            Vec2 middle = new Vec2(10, 3) - big.Position, way = (middle.Length > 2.6f ? middle : w.PlayerPos - big.Position).NormalizedOr(new Vec2(1, 0)); return new PlayerInput { Move = way, AimPoint = w.PlayerPos + way };
        }
        return Stormwise(w);
    }

    static void LandStorm()
    {
        World Ready(int trusting) { World x = AtVein(Realm.Soul); x.Heard.Add("ground_breathed"); for (int i = 0; i < trusting; i++) x.RehearseTrust(World.LendingLands[i], 2); return x; }
        Check(!Ready(3).CanBreakThrough, "with three lands"); World w = Ready(4); Check(w.CanBreakThrough, "ready"); w.BreakThrough(); int great = 0, last = 0, all = 0;
        for (int i = 0; i < 12000 && w.Storming; i++) { w.PlayerHp = w.MaxHp; w.Tick(default); foreach (GameEvent e in w.Events) if (e.Kind == EventKind.BoltMarked) { all++; if (e.Amount == 1) great++; if (e.Amount == 2) last++; } }
        int single = w.Way.Trials[3].Bolts; Check(all > single && great == (single - 1) / 3 && last == 1, "the shape of it: " + all + ", " + great + ", " + last); Equal(Realm.Spirit, w.Realm, "over"); Check(!w.CanGrow && !w.ReadyToAscend && w.MaxHp > 0, "the last there is");
        string told = ""; int won = 0; for (int i = 0; i < 6; i++) { w = Ready(4 + i % 3); w.PlayerPos += new Vec2(i * 0.35f - 1, i * 0.1f); string g = Weather(w, x => SpiritStormwise(x)); if (w.Realm == Realm.Spirit) won++; told += (told == "" ? "" : ", ") + g + " (trúng " + w.TrialHits + ", hút " + w.SparksTaken + ")"; }
        Console.WriteLine("      (lôi kiếp Hóa Thần, người biết né và chừa một vùng: " + told + ")"); Check(won >= 5, "too hard for somebody who knows how: " + won);
        w = Ready(4); Weather(w, Idle); Equal(Realm.Soul, w.Realm, "standing still"); Check(w.PlayerAlive && w.FailedTrials == 1, "nobody dies");
        // Somebody who spends every land on the first ones stands alone under the last.
        w = Ready(4); w.BreakThrough(); int hurt = 0; for (int i = 0; i < 12000 && w.Storming; i++) { w.PlayerHp = w.MaxHp; w.Tick(SpiritStormwise(w, true)); foreach (GameEvent e in w.Events) if (e.Kind == EventKind.BoltStruck && e.Amount == 2) foreach (GameEvent h in w.Events) if (h.Kind == EventKind.PlayerHit) hurt = h.Amount; } Check(hurt >= 100, "the last bolt is only a bolt: " + hurt);
        // The others know nothing of it.
        w = AtVein(Realm.Qi); foreach (Place p in World.LendingLands) w.RehearseTrust(p, 5); w.RehearseBorrowing(); w.BreakThrough(); for (int i = 0; i < 4000 && w.Storming; i++) { w.PlayerHp = w.MaxHp; w.LooseLands(); w.Tick(default); foreach (GameEvent e in w.Events) { if (e.Kind == EventKind.BoltMarked) Equal(0, e.Amount, "a great one"); Check(e.Kind != EventKind.LandCaught, "caught"); } }
        GameFlow f = OnLand(Place.Plain, Realm.Soul); foreach (string k in new[] { "ui.vein.fourth", "ui.storm.came_fourth", "ui.ascend.spirit", "ui.grade.spirit.flawed", "ui.grade.spirit.sound", "ui.grade.spirit.perfect", "realm.spirit" }) Whole(f.T(k));
    }

    static void LandSpirit()
    {
        World w = AgainstLand(out GameFlow f, 3, Realm.Spirit); w.Heard.Remove("land_taught"); w.QiMilli = w.MaxQi * 1000; int hp = w.ShadeHp, qi = w.QiMilli; Whole(f.LandLine); w.LooseLands(); w.Tick(new PlayerInput { AimPoint = w.ShadePos }); Check(w.LandWorks.Count == 1 && w.LandWorks[0].Land == Place.Plain && w.LandsOwed.Count == 0 && qi - w.QiMilli > 30000, "the ground answers"); Whole(f.LandLine);
        f.Autopilot = Idle; w.LooseLands(); w.Tick(default); Check(w.Events.Exists(e => e.Kind == EventKind.CommandRefused && e.Tag == "land_wait"), "it draws breath"); for (int i = 0; i < 60; i++) { w.PlayerHp = w.MaxHp; w.Tick(default); } Check(w.ShadeHp < hp, "and strikes");
        // Everything carried goes at once, and leans on each other.
        w.RehearseLandReady(); while (w.LandWorks.Count > 0) { w.PlayerHp = w.MaxHp; w.Tick(default); } foreach (Place p in new[] { Place.Mount, Place.Coast, Place.Town }) w.RehearseHeld(p); Whole(f.LandLine); w.LooseLands(); w.Tick(new PlayerInput { AimPoint = w.PlayerPos + new Vec2(2, 0) }); Check(w.LandWorks.Count == 3 && w.LandsHeld.Count == 0 && w.LandsOwed.Count == 3 && w.Events.Exists(e => e.Kind == EventKind.LandsMixed && e.Amount == 3), "all of them"); Check(w.LandWorks[0].Percent > 200, "no stronger together: " + w.LandWorks[0].Percent);
        w = OnLand(Place.Plain, Realm.Soul).World; foreach (Place p in new[] { Place.Mount, Place.Coast }) w.RehearseHeld(p); w.LooseLands(); w.Tick(default); Check(w.LandWorks.Count == 1 && w.LandWorks[0].Land == Place.Mount && w.LandsHeld.Count == 1, "one realm below, one after the other");
        Equal(Place.Coast, w.GroundOf(Place.Reeds), "the reeds"); Equal(Place.Mount, w.GroundOf(Place.Cave), "the cave"); Equal(Place.Town, w.GroundOf(Place.Temple), "the temple"); Equal(Place.Sky, w.GroundOf(Place.Sky), "the sky");
        w = AtVein(Realm.Spirit); w.LooseLands(); w.Tick(default); Check(w.LandWorks.Count == 1 && w.LandWorks[0].Land == Place.Coast, "off the wide lands too");
    }

    static void Tell(GameFlow f, string key) { string text = f.T(key); foreach (TalkOption o in f.TalkOptions) if (o.Text == text) { o.Pick(); Whole(f.TalkLine); return; } throw new Exception("not offered: " + key); }

    static void LandTale()
    {
        GameFlow Told(bool own)
        {
            GameFlow f = OnLand(Place.Plain, Realm.Soul); World w = f.World; f.Autopilot = Idle; w.Heard.Remove("land_taught"); w.RehearseStand(w.LieSpot(Place.Plain, World.TeacherSpot) + new Vec2(0, -0.9f)); Frames(f, 1); Equal(w.Terrain.Teacher.Id, w.TalkPartner, "she sits there"); f.Press(GameAction.Interact); Tell(f, "talk.ask.learn_land"); Check(w.KnowsBorrowing, "taught");
            Tell(f, "talk.ask.land_state"); Tell(f, "talk.ask.land_debt"); Tell(f, "talk.ask.land_way"); Tell(f, "talk.ask.basket"); foreach (string c in new[] { "mound", "stone", "hollow" }) Check(!f.TalkOptions.Any(o => o.Text == f.T("talk.ask.hill_" + c)), "before it was seen");
            f.Press(GameAction.Back); w.RehearseStand(w.LieSpot(Place.Plain, World.MoundSpot) + new Vec2(0, -0.6f)); Settle(f); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); f.Press(GameAction.Back); w.Hear("hill.stone"); w.Hear("hill.hollow"); Equal(3, w.HillClues, "three"); if (!own) return f;
            w.RehearseStand(w.LieSpot(Place.Plain, World.TeacherSpot) + new Vec2(0, -0.9f)); f.Press(GameAction.Interact); foreach (string c in new[] { "mound", "stone", "hollow", "whole" }) Tell(f, "talk.ask.hill_" + c); Check(w.HillOwned, "said"); return f;
        }
        void AtMound(GameFlow f) { if (f.Screen == GameScreen.Talk) f.Press(GameAction.Back); World w = f.World; w.RehearseStand(w.LieSpot(Place.Plain, World.MoundSpot) + new Vec2(0, -0.6f)); Settle(f); f.Press(GameAction.Interact); Whole(f.TalkLine); }
        GameFlow g = Told(false); g.World.RehearseHeld(Place.Mount); Check(!g.World.CanLiftHill && !g.World.EndHill("lifted"), "nobody has said what it is");
        g = Told(true); World v = g.World; AtMound(g); Equal(1, g.TalkOptions.Count, "with empty hands"); g.Press(GameAction.Back); v.RehearseHeld(Place.Mount); AtMound(g); Tell(g, "ui.hill.do_lifted"); Check(v.HillEnd == "lifted" && !v.LandsHeld.Contains(Place.Mount) && !v.LandsOwed.ContainsKey(Place.Mount) && v.Bag.Exists(i => i.Def.Id == v.Terrain.LiftItem), "lifted"); AtMound(g); v.PlayerHp = 1; Tell(g, "ui.hill.do_sup"); Check(v.PlayerHp == v.MaxHp && !v.CanSup, "one bowl"); v.PassDays(v.Terrain.SupperDays); g.Press(GameAction.Back); Check(v.CanSup, "another day");
        g = Told(true); v = g.World; v.RehearseTrust(Place.Plain, 1); int years = v.Years; AtMound(g); Tell(g, "ui.hill.do_entered"); Check(v.HillEnd == "entered" && v.Years == years - v.Terrain.EnterYears && v.HasGone(v.Terrain.Teacher.Id) && v.Bag.Exists(i => i.Def.Id == v.Terrain.EnterItem), "entered"); g.Press(GameAction.Back); v.RehearseStand(v.LieSpot(Place.Plain, World.TeacherSpot)); Frames(g, 1); Check(v.TalkPartner != v.Terrain.Teacher.Id && v.KnowsBorrowing, "she is not there"); AtMound(g);
        g = Told(true); v = g.World; v.RehearseTrust(Place.Coast, 1); Tell(g, "talk.ask.hill_wait"); Check(v.HillEnd == "waited" && v.TrustOf(Place.Coast) == 2 && v.TrustOf(Place.Sky) == 0 && v.Bag.Exists(i => i.Def.Id == v.Terrain.WaitItem) && !v.EndHill("lifted"), "waited"); AtMound(g);
    }

    static void LandSaved() => WithStore(store =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v35.json"), store.MainPath, true); // written by the version before
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.AtPlain && w.RoadCount == 2 && w.LandsHeld.Count == 0 && w.LandTrust.Count == 0 && !w.KnowsBorrowing && w.PersonOf(w.Terrain.Teacher.Id) != null, "who was there");
        Grow(w, Realm.Core); w.RehearseBorrowing(); w.RehearseHeld(Place.Sky); w.RehearseHeld(Place.Town); w.LandsOwed[Place.Plain] = w.Day; w.RehearseTrust(Place.Nether, 3); Settle(f); w.RehearseLie(0); w.PlayerHp = w.MaxHp; w.GreatHere.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving"); string text = File.ReadAllText(store.MainPath);
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); w = f.World; Check(w.LandsHeld.SequenceEqual(new[] { Place.Sky, Place.Town }) && w.LandsOwed.ContainsKey(Place.Plain) && w.TrustOf(Place.Nether) == 3 && w.KnowsBorrowing, "forgotten"); Equal(text, SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), "changed");
        var older = Json.Parse(text) as Dictionary<string, object>; older["schema"] = 37.0; (older["wilds"] as Dictionary<string, object>).Remove("terrain"); (older["wilds"] as Dictionary<string, object>).Remove("fellows"); (older["wilds"] as Dictionary<string, object>).Remove("market"); World before = SaveCodec.Read(Json.Write(older), tuning, wind, WithArts(), Words()).World; Check(before.LandsHeld.Count == 0 && before.LandsOwed.Count == 0 && before.ScarUntil == w.ScarUntil, "one with gates and no ground");
        void Bad(string from, string to, string what) { Check(text.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(text.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"Nether\": 3", "\"Nether\": 9", "more trust than there is"); Bad("\"Nether\": 3", "\"Reeds\": 3", "the reeds lend nothing"); Bad("\"breathSpent\": -1", "\"breathSpent\": 99999", "a day that has not come");
    });

    static void LandData()
    {
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"land\": \"Coast\", \"damage\"", "\"land\": \"Moon\", \"damage\"", "no such land"); Bad("\"id\": \"land.coast\"", "\"id\": \"land.sea\"", "somebody else"); Bad("\"room\": [0, 1, 2, 3, 4]", "\"room\": [0, 1, 2, 3]", "a realm is missing"); Bad("\"bellMs\": 1500", "\"bellMs\": 1505", "half a tick"); Bad("\"trustedAt\": 2", "\"trustedAt\": 9", "more trust than there is");
        FolkCatalog folk = FolkCatalog.Parse(json.Replace("\"liftItem\": \"charm.secondbowl\"", "\"liftItem\": \"charm.dragon\""), tuning, Words()); Throws<DataException>(() => ItemCatalog.Parse(Data().Items, tuning, folk), "a thing nobody made");
        string drawn = File.ReadAllText(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")); foreach (string k in "step step_next step_done lie bell rock grass wave hill bolt night mound hamlet stone hollow basket".Split(' ')) Check(drawn.Contains("\"land_" + k + "\""), "not drawn: land_" + k); foreach (Place p in World.LendingLands) Check(drawn.Contains("\"foe_land_" + p.ToString().ToLowerInvariant() + "\""), "not drawn: " + p);
        // Every word the new pages ask for by its whole name is there, and so is every word built from a land or an ending.
        GameFlow f = OnLand(Place.Plain); string code = File.ReadAllText(Path.Combine(dataDir, "..", "Core", "TerrainTalk.cs")), words = File.ReadAllText(Path.Combine(dataDir, "text.vi.json")); foreach (Match m in Regex.Matches(code, "\"((?:ui|talk)\\.[a-z_.]+[a-z])\"")) Check(words.Contains("\"" + m.Groups[1].Value + "\":"), "no words: " + m.Groups[1].Value);
        foreach (Place p in World.LendingLands) foreach (string k in new[] { "force", "text", "steps", "lent", "loosed", "hint" }) Check(words.Contains("\"ui.land." + k + "." + p.ToString().ToLowerInvariant() + "\":"), "no words: " + k + " " + p); foreach (string k in "bell rock ring wrong slow".Split(' ')) Whole(f.T("ui.land.fault." + k)); foreach (string k in "faults left breath".Split(' ')) Whole(f.T("ui.land.broken." + k)); foreach (string k in "owed due held full none".Split(' ')) Check(words.Contains("\"ui.land.why." + k + "\":"), k);
        foreach (string k in new[] { "soilbearer", "bmound", "bstone", "bhollow" }) { Whole(f.T("ui.mark." + k)); Whole(f.T("ui.mark." + k + ".first")); } foreach (string k in new[] { "lifted", "entered", "waited" }) { Whole(f.T("ui.hill.end." + k)); if (k != "entered") { Whole(f.T("talk.soilbearer.after_" + k)); Whole(f.T("talk.soilbearer.later_" + k)); } } Whole(f.T("control.Land")); foreach (string k in "none wait qi no_bolt no_aid".Split(' ')) Whole(f.T("ui.refused.land_" + k));
    }
}
