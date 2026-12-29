using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static readonly Place[] Wild = { Place.Forest, Place.Slope, Place.Cave, Place.Rift };
    const string Collier = "npc.van_tan.collier", Seeker = "npc.van_tan.seeker";

    static GameFlow Foot(string seed = "w1", string save = "no-such-folder/slot.json")
    {
        GameFlow f = Started(save, seed);
        MakePeace(f);
        Frames(f, 600);
        return f;
    }

    /// <summary>Through the gate by hand, with nothing living in the way.</summary>
    static void Go(GameFlow f, Place to, bool calm = true)
    {
        World w = f.World;
        Place from = w.Place;
        if (calm && to != Place.Landing && to != Place.Plain) w.Slain[to] = w.Day;
        Vec2 gate = from == Place.Landing ? to == Place.Pier ? w.Pier.LandingGate : to == Place.Plain ? w.Plain.LandingGate : w.Wilds.LandingGate : w.Map(from).Gates[to];
        Stand(f, gate);
        Equal("gate." + to, w.WildThing, "at the gate of " + from);
        Check(f.InteractPrompt != null && !f.InteractPrompt.Contains("["), "no prompt");
        f.Press(GameAction.Interact);
        Equal(to, w.Place, "from " + from + " on foot, " + f.TalkLine);
        Frames(f, 1);
    }

    static void Touch(GameFlow f, string thing, string option = null)
    {
        Stand(f, f.World.Map(f.World.Place).Points[thing]);
        Equal(thing, f.World.WildThing, "in reach");
        Whole(f.InteractPrompt);
        f.Press(GameAction.Interact);
        Whole(f.TalkLine);
        if (option != null) Choose(f, option);
    }

    static void Choose(GameFlow f, string option)
    {
        int n = f.TalkOptions.ToList().FindIndex(o => o.Text == f.T(option) || f.T(option).Contains("{") && o.Text.StartsWith(f.T(option).Split('{')[0]));
        Check(n >= 0 && n < 6, option + " was not offered, only: " + string.Join(" / ", f.TalkOptions.Select(o => o.Text)));
        f.Press(GameAction.Choice1 + n);
        if (f.Screen == GameScreen.Talk) Whole(f.TalkLine);
    }

    static void CloseBoard(GameFlow f) { for (int i = 0; i < 3 && f.Screen == GameScreen.Talk; i++) f.Press(GameAction.Back); Equal(GameScreen.Play, f.Screen, "closing"); }

    /// <summary>Says something to somebody without walking there.</summary>
    static string Tell(GameFlow f, string who, string option)
    {
        Vec2 at = who == World.FerrymanId ? tuning.FerrymanSpot + new Vec2(0, -0.9f) : f.World.PersonOf(who).Position + new Vec2(-0.5f, -0.6f);
        Stand(f, at);
        Equal(who, f.World.TalkPartner, "who would answer");
        f.Press(GameAction.Interact);
        Whole(f.TalkLine);
        if (option != null) Choose(f, option);
        string line = f.TalkLine;
        CloseBoard(f);
        return line;
    }

    static string Trade(World w, string trade) => w.Villagers.Find(v => v.Def.Trade == trade).Def.Id;
    static string SeedWhere(Func<World, bool> want)
    {
        for (int i = 0; i < 500; i++) { World w = Started(seed: "s" + i).World; if (want(w)) return "s" + i; }
        throw new CheckFailed("no such world in 500");
    }

    static void WildMaps()
    {
        var shapes = new HashSet<string>();
        int worst = 0;
        for (int i = 0; i < 400; i++)
        {
            World w = Started(seed: "map" + i).World;
            foreach (Place p in Wild)
            {
                WildMap m = w.Map(p);
                worst = Math.Max(worst, m.Attempts);
                shapes.Add(p + string.Join(";", m.Solid.Select(c => c.Position)));
                var all = m.Gates.Values.Concat(m.Nooks).Concat(m.Points.Values).ToList();
                foreach (Vec2 a in all)
                {
                    Check(a.X > 0.3f && a.X < tuning.Width - 0.3f && a.Y > 0.3f && a.Y < tuning.WaterEdgeY - 0.3f, "outside " + p);
                    Check(m.Solid.All(c => Vec2.Distance(c.Position, a) > c.Radius + tuning.PlayerRadius), "inside a tree in " + p);
                    Check(all.Count(b => Vec2.Distance(a, b) < World.WildReach) == 1, "two things in one place in " + p + " of map" + i);
                }
                Equal(w.Wilds.Places[p].Columns, m.Solid.Count, "trees in " + p);
            }
        }
        Check(shapes.Count == 1600, "only " + shapes.Count + " different maps");
        Console.WriteLine("      (400 thế giới, phải vẽ lại nhiều nhất " + worst + " lần)");
        World x = Started(seed: "map7").World, y = Started(seed: "map7").World;
        y.Map(Place.Rift); // asked in another order
        foreach (Place p in Wild) Equal(string.Join(";", x.Map(p).Solid.Select(c => c.Position + " " + c.Radius)), string.Join(";", y.Map(p).Solid.Select(c => c.Position + " " + c.Radius)), "same seed, " + p);
    }

    static void WildFinds()
    {
        var seen = new HashSet<string>();
        var worlds = new HashSet<string>();
        for (int i = 0; i < 100; i++)
        {
            World w = Started(seed: "f" + i).World;
            var here = w.Spots.Where(s => s.Def.Nook >= 0 && s.Def.Place != Place.Plain).ToList();
            Equal(7, here.Count, "hollows");
            Check(here.All(s => s.Items.Count > 0 || s.Coins > 0), "an empty hollow");
            var unique = w.Spots.SelectMany(s => s.Items).Where(id => w.Goods.Find(id).Slot != null).ToList();
            Equal(unique.Count, unique.Distinct().Count(), "one thing in two places");
            foreach (SpotState s in here) seen.UnionWith(s.Items);
            worlds.Add(string.Join(";", here.Select(s => string.Join(",", s.Items))));
        }
        Check(worlds.Count > 95, "only " + worlds.Count + " kinds of world");
        foreach (Bundle b in Started().World.Goods.Bundles) foreach (string id in b.Items) Check(seen.Contains(id), id + " never turns up");
        // And it can be picked up by hand.
        GameFlow f = Foot("s3");
        Go(f, Place.Forest);
        SpotState spot = f.World.Spots.Find(s => s.Def.Id == "forest.log");
        Stand(f, f.World.Map(Place.Forest).Nooks[1]);
        Equal(spot, f.World.SpotInReach, "the hollow log");
        int had = f.World.Bag.Count + f.World.Coins;
        f.Press(GameAction.Interact);
        Whole(f.TalkLine);
        for (int i = 0; i < 6 && f.Screen == GameScreen.Talk && !spot.Empty; i++) f.Press(GameAction.Choice1);
        CloseBoard(f);
        Check(f.World.Bag.Count + f.World.Coins > had, "nothing came out");
    }

    static void WildWalk()
    {
        GameFlow f = Started();
        Stand(f, f.World.Wilds.LandingGate);
        Equal(null, f.World.WildThing, "walked past the man who was waiting");
        f = Foot();
        World w = f.World;
        Go(f, Place.Forest); Go(f, Place.Slope);
        Equal(false, w.CanTravelTo(Place.Landing), "a boat on a mountain");
        Check(!w.CanFly && w.TalkPartner != World.FerrymanId, "the river is not here");
        if (w.RiftOpen) { Go(f, Place.Rift); Go(f, Place.Slope); }
        Go(f, Place.Forest); Go(f, Place.Landing);
        Equal(Trade(w, "herbalist"), w.PersonOf(Trade(w, "herbalist")).Def.Id, "home");

        // Something lives there, and it can be run from.
        w.Slain.Clear();
        Go(f, Place.Forest, false);
        Check(w.Shade == ShadePhase.Idle && !w.InTrial && w.IsSafePoint, "it did not wait");
        Vec2 lair = w.Map(Place.Forest).Points["lair"];
        Stand(f, lair + new Vec2(lair.X > 9 ? -1.4f : 1.4f, 0));
        Frames(f, 3);
        Check(w.Hunted && w.InTrial && !w.IsSafePoint, "it slept through a visitor");
        Whole(f.TrialLine);
        f.World.PlayerPos = w.Map(Place.Forest).Gates[Place.Landing];
        Equal("gate.Landing", w.WildThing, "the way out while hunted");
        Whole(f.InteractPrompt);
        f.Press(GameAction.Interact);
        Check(w.AtLanding && !w.InTrial && w.IsSafePoint, "followed home");
        Frames(f, 300);
        Check(!w.ShadeHere, "still there");
    }

    /// <summary>What a careful player does: out of the way first, then the blade.</summary>
    static PlayerInput Hunter(World w)
    {
        if (w.Storming) return Stormwise(w);
        Vec2 to = w.ShadePos - w.PlayerPos;
        var input = new PlayerInput { AimPoint = w.ShadePos };
        Vec2 middle = (new Vec2(9, 4.2f) - w.PlayerPos).NormalizedOr(new Vec2(1, 0));
        if (w.Shade == ShadePhase.Telegraph || w.Shade == ShadePhase.Rush)
        {
            string move = w.Foe.Move;
            Vec2 side = new Vec2(-w.ShadeFacing.Y, w.ShadeFacing.X);
            if (Vec2.Dot(side, middle) < 0) side = side * -1;
            if (move == "charge") input.Move = side;
            else if (move == "burst") { if (Vec2.Distance(w.ShadeAim, w.PlayerPos) < w.Foe.Range + 0.3f) input.Move = (w.PlayerPos - w.ShadeAim).Length > 0.2f ? w.PlayerPos - w.ShadeAim : middle; else input.Move = to; }
            else if (to.Length < w.Foe.Range + 0.4f) { input.Move = to * -1; if (w.ShadeElapsedMs > w.Foe.TelegraphMs - 80) input.Press = Command.Dash; }
            return input;
        }
        if (to.Length < tuning.SlashRange - 0.1f) { if (w.Action == PlayerAction.None && (w.Foe.Move != "slam" || w.Shade == ShadePhase.Recover)) input.Press = Command.Slash; else if (w.Foe.Move == "slam") input.Move = to * -1; }
        else if (w.Shade == ShadePhase.Recover || w.Foe.Move == "burst" || to.Length > 4) input.Move = to;
        return input;
    }

    static World Meeting(string foe, out GameFlow flow)
    {
        bool rift = foe == "stone" || foe == "mirror";
        string seed = SeedWhere(w => rift ? w.RiftKind == (foe == "mirror" ? 0 : 1) : w.BeastOf(Place.Forest).Id == foe);
        GameFlow f = flow = Foot(seed);
        World x = f.World;
        x.PlayerHp = x.MaxHp;
        if (rift) { x.Place = Place.Rift; Stand(f, x.Map(Place.Rift).Points["heart"]); x.BeginRift(); }
        else { Go(f, Place.Forest, false); x.Slain.Clear(); Vec2 l = x.Map(Place.Forest).Points["lair"]; Stand(f, l + new Vec2(l.X > 9 ? -3.2f : 3.2f, 0)); if (!x.Hunted) x.DamageShade(1); }
        Check(x.Hunted && x.Foe.Id == foe, "no " + foe);
        return x;
    }

    static void WildFoes()
    {
        string told = "";
        foreach (string foe in new[] { "boar", "wisp", "stone", "mirror" })
        {
            World w = Meeting(foe, out GameFlow f);
            int hp = w.PlayerHp;
            List<GameEvent> log = RunUntil(w, x => !x.InTrial, Hunter, 120000);
            Check(w.Place != Place.Landing && !w.InTrial, "a careful player lost to " + foe);
            Check(foe != "boar" && foe != "wisp" || w.Slain.ContainsKey(Place.Forest), foe + " is not remembered");
            told += (told == "" ? "" : ", ") + foe + " " + log.Count(e => e.Kind == EventKind.PlayerHit) + " đòn";
            Whole(f.T("ui.foe." + foe)); Whole(f.T("ui.foe." + foe + ".hint")); Whole(f.T("ui.foe." + foe + ".gone")); Whole(f.T("ui.shade.beast." + foe));

            w = Meeting(foe, out f);
            int day = w.Day, years = w.Years;
            f.Autopilot = Idle;
            for (int i = 0; i < 20000 && w.InTrial; i++) Frames(f, 1);
            Check(w.PlayerAlive && !w.InTrial && w.IsSafePoint, "never got out of the way of " + foe);
            Check(w.Day > day && w.PlayerHp > 0, foe + " cost nothing");
            Equal(foe == "boar" || foe == "wisp" ? Place.Landing : Place.Slope, w.Place, "carried to");
            Check(foe == "boar" || foe == "wisp" ? w.Years == years : w.Years < years, "years after " + foe);
            Whole(f.Message);
        }
        Console.WriteLine("      (người biết né: " + told + ")");
        World s = Meeting("boar", out _);
        s.Slain.Clear();
        RunUntil(s, x => !x.InTrial, Hunter, 120000);
        Check(s.Bag.Any(i => i.Def.Id == "heal.meat"), "no meat");
        s.PassDays(s.Wilds.BeastDays);
        s.MeetBeast();
        Equal(ShadePhase.Idle, s.Shade, "nothing ever comes back");
    }

    static void WildRoot()
    {
        // Asked, found, brought, and told.
        GameFlow f = Foot("s3");
        World w = f.World;
        string healer = Trade(w, "healer"), herbs = Trade(w, "herbalist");
        Tell(f, healer, "talk.ask.patient");
        Check(w.RootDay > w.Day && w.PatientDay > w.RootDay, "no days to count");
        Go(f, Place.Forest);
        Touch(f, "root", "ui.root.pick");
        Equal(RootState.Carried, w.Root, "in the sleeve");
        Whole(f.ErrandLine);
        Go(f, Place.Landing);
        Tell(f, healer, "talk.ask.give_root");
        Check(w.Patient == PatientState.Well && !w.PatientHasNews, "too fast");
        w.PassDays(w.Wilds.WakeDays);
        Tell(f, healer, "talk.ask.patient_now");
        Tell(f, World.FerrymanId, "talk.ask.brother_well");
        Equal(f.T("talk.luc_nghi.brother_well.after"), Tell(f, World.FerrymanId, null), "what she says afterwards");

        // Left alone, it goes to somebody, and there are three ways to get it back.
        foreach (RootState taker in new[] { RootState.Herbalist, RootState.Seeker })
            foreach (string way in new[] { "talk.ask.root_buy", "talk.ask.root_work" })
            {
                string seed = null;
                for (int i = 0; seed == null; i++) { World t = Started(seed: "s" + i).World; t.HearOfRoot(); t.PassDays(20); if (t.Root == taker) seed = "s" + i; }
                f = Foot(seed); w = f.World;
                w.HearOfRoot();
                w.PassDays(w.RootDay - w.Day);
                Equal(taker, w.Root, "taken by");
                w.Coins = 30;
                Go(f, Place.Forest);
                Stand(f, w.Map(Place.Forest).Points["root"]);
                Check(w.WildThing == "root", "no trace of whoever took it");
                Touch(f, "root"); CloseBoard(f);
                if (taker == RootState.Herbalist) Go(f, Place.Landing); else Go(f, Place.Slope);
                Tell(f, taker == RootState.Herbalist ? herbs : Seeker, way);
                Equal(RootState.Carried, w.Root, way);
            }
        w.PassDays(60);
        Equal(PatientState.Dead, w.Patient, "waited for ever");

        // Too late: she can be told, or not.
        f = Foot("s3"); w = f.World;
        Tell(f, healer, "talk.ask.patient");
        w.PassDays(w.PatientDay - w.Day);
        Tell(f, healer, "talk.ask.patient_now");
        Tell(f, World.FerrymanId, "talk.ask.brother_hidden");
        Tell(f, World.FerrymanId, "talk.ask.brother_dead");
        Equal(f.T("talk.luc_nghi.brother_dead.after"), Tell(f, World.FerrymanId, null), "afterwards");

        // The other medicine.
        f = Foot("s3"); w = f.World;
        Tell(f, healer, "talk.ask.patient");
        Go(f, Place.Forest);
        for (int i = 0; i < 2 && !w.Heard.Contains("kiln_done"); i++) Tell(f, Collier, "talk.ask.kiln");
        Tell(f, Collier, "talk.ask.substitute");
        w.Heard.Add("cave_open");
        for (int i = 0; i < w.Wilds.SubPowder; i++) Give(f, "heal.powder");
        Go(f, Place.Slope); Go(f, Place.Cave);
        Touch(f, "seat", "ui.seat.brew");
        Check(w.CanGiveSubstitute, "not brewed");
        Go(f, Place.Slope); Go(f, Place.Forest); Go(f, Place.Landing);
        Tell(f, healer, "talk.ask.give_sub");
        w.PassDays(w.Wilds.WakeDays);
        Tell(f, healer, "talk.ask.patient_now");
        Tell(f, World.FerrymanId, "talk.ask.brother_weak");
    }

    static void WildCave()
    {
        foreach (string way in new[] { "glove", "smoke", "push", "seeker" })
        {
            GameFlow f = Foot("s3");
            World w = f.World;
            if (way == "glove" || way == "seeker") Give(f, "hands.glove");
            if (way == "push") Grow(w, Realm.Foundation);
            Go(f, Place.Forest);
            if (way == "smoke") for (int i = 0; i < 2 && !w.Heard.Contains("kiln_done"); i++) Tell(f, Collier, "talk.ask.kiln");
            Go(f, Place.Slope);
            Stand(f, w.Map(Place.Slope).Gates[Place.Cave]);
            if (way == "seeker") { Tell(f, Seeker, "talk.ask.give_glove"); Check(!w.HasGlove, "kept the glove"); }
            else { f.Press(GameAction.Interact); Whole(f.TalkLine); Choose(f, "ui.cave." + way); CloseBoard(f); }
            Check(w.CaveOpen, "still shut by " + way);
            Tell(f, Seeker, "talk.ask.share_cave");
            Equal(Seeker, w.GuardId, "who watches");
            Go(f, Place.Cave);
            Check(w.IsHere(w.PersonOf(Seeker)), "he stayed outside");
            Touch(f, "wall"); CloseBoard(f);
            Tell(f, Seeker, "talk.ask.tenant");
            int day = w.Day, before = w.Progress;
            Touch(f, "seat", "ui.seat.sit");
            Check(w.Day == day + w.Wilds.SeatDays && w.Progress > before, "sat for nothing");
            if (!w.CanSpar) continue;
            Touch(f, "seat", "ui.vein.spar");
            Check(w.Sparring, "no shade");
        }
        // Nobody helps, nobody opens.
        GameFlow g = Foot("s3");
        Go(g, Place.Forest); Go(g, Place.Slope);
        Stand(g, g.World.Map(Place.Slope).Gates[Place.Cave]);
        g.Press(GameAction.Interact);
        Equal(1, g.TalkOptions.Count, "a way in out of nowhere");
        Check(g.TalkLine.Contains(g.T("ui.cave.stuck")), "no hint");
        // Kept to oneself.
        World x = g.World;
        CloseBoard(g);
        x.Heard.Add("cave_open");
        Tell(g, Seeker, "talk.ask.keep_cave");
        Check(!x.IsHere(x.PersonOf(Seeker)) && x.GuardId != Seeker, "he did not go");
        Go(g, Place.Cave);
        x.HearOfRoot();
        Go(g, Place.Slope); Go(g, Place.Forest);
        if (x.Root == RootState.Growing) Touch(g, "root", "ui.root.pick");
        x.Root = RootState.Carried;
        Go(g, Place.Slope); Go(g, Place.Cave);
        Touch(g, "seat", "ui.seat.eat");
        Check(x.Root == RootState.Own && x.HasPill, "eaten for nothing");
    }

    static void WildRift()
    {
        for (int kind = 0; kind < 3; kind++)
            foreach (string gift in new[] { "charm", "years", "qi" })
            {
                int k = kind;
                GameFlow f = Foot(SeedWhere(x => x.RiftKind == k));
                World w = f.World;
                Go(f, Place.Forest); Go(f, Place.Slope);
                int shut = 0;
                while (!w.RiftOpen)
                {
                    Stand(f, w.Map(Place.Slope).Gates[Place.Rift]);
                    f.Press(GameAction.Interact);
                    Whole(f.TalkLine);
                    Equal(Place.Slope, w.Place, "through solid rock");
                    CloseBoard(f);
                    int left = w.RiftOpensIn;
                    w.PassDays(1);
                    Equal(left - 1, w.RiftOpensIn, "days left");
                    Check(++shut < 6, "never opens");
                }
                Go(f, Place.Rift);
                w.Progress = 0;
                Touch(f, "heart", "ui.rift.begin");
                Check(w.InTrial && !w.IsSafePoint && !w.CanWalkTo(Place.Slope), "nothing began");
                Whole(f.TrialLine);
                w.PlayerHp = w.MaxHp;
                f.Autopilot = Hunter;
                for (int i = 0; i < 20000 && w.InTrial; i++) Frames(f, 1);
                Equal(Place.Rift, w.Place, "a careful player lost kind " + k);
                Check(w.RiftGiftWaits && f.Screen == GameScreen.Talk, "nothing to choose after kind " + k);
                Whole(f.TalkLine);
                CloseBoard(f);
                f.Autopilot = Idle;
                Frames(f, 90);
                Touch(f, "heart");
                int years = w.Years;
                Choose(f, "ui.rift.gift." + gift);
                Check(gift == "charm" ? w.Bag.Any(i => i.Def.Id == ItemCatalog.RiftCharm) : gift == "years" ? w.Years == years + w.Wilds.RiftYears : w.Progress > 0, "no " + gift);
                w.TakeRiftGift("years");
                Check(!w.RiftGiftWaits && w.WildThing == null, "twice");
                Go(f, Place.Slope);
            }
    }

    static void WildConsequence()
    {
        // One world, two people. What is different forty days later?
        List<string> Live(bool kind)
        {
            GameFlow f = Foot("s3");
            World w = f.World;
            string healer = Trade(w, "healer");
            Tell(f, healer, "talk.ask.patient");
            Go(f, Place.Forest);
            Touch(f, "root", "ui.root.pick");
            Touch(f, "event", "ui.event_" + w.ForestEvent + (kind ? ".do_yes" : ".do_no")); CloseBoard(f);
            w.Heard.Add("cave_open");
            Go(f, Place.Slope);
            Tell(f, Seeker, kind ? "talk.ask.share_cave" : "talk.ask.keep_cave");
            Go(f, Place.Cave);
            if (!kind) Touch(f, "seat", "ui.seat.eat");
            Go(f, Place.Slope); Go(f, Place.Forest); Go(f, Place.Landing);
            if (kind) Tell(f, healer, "talk.ask.give_root");
            w.PassDays(40);
            Tell(f, healer, "talk.ask.patient_now");
            Tell(f, World.FerrymanId, kind ? "talk.ask.brother_well" : "talk.ask.brother_dead");
            return new List<string> { "patient " + w.Patient, "guard " + w.GuardId, "root " + w.Root, "pill " + w.HasPill, "ferry " + Tell(f, World.FerrymanId, null), "event " + w.Heard.Contains("event_yes") };
        }
        List<string> a = Live(true), b = Live(false);
        Check(a.Zip(b, (x, y) => x != y).Count(x => x) >= 5, "too much stayed the same: " + string.Join(", ", a));
    }

    static void WildWords()
    {
        GameFlow f = Foot("s3");
        foreach (string trade in new[] { "collier", "seeker" }) foreach (string k in new[] { "name", "no_name", "waiting" }) Whole(f.T("talk." + trade + "." + k).Replace("{self}", ""));
        foreach (Place p in Wild.Append(Place.Landing)) { Whole(f.T("ui.prompt.wild.to_" + p.ToString().ToLowerInvariant())); Whole(f.T("ui.wild.enter." + p.ToString().ToLowerInvariant())); }
        for (int i = 0; i < 3; i++)
        {
            foreach (string s in new[] { "", ".text", ".do_yes", ".do_no", ".yes", ".no" }) Whole(f.T("ui.event_" + i + s));
            foreach (string s in new[] { "ui.wall.tenant_", "talk.seeker.tenant_", "ui.rift.kind_", "ui.rift.saw_", "ui.prompt.wild.event_" }) Whole(f.T(s + i));
        }
        foreach (string s in new[] { "carried", "deer", "rift.held", "rift.alone" }) Whole(f.T("ui.wild." + s));
        foreach (string s in new[] { "glove", "smoke", "push" }) Whole(f.T("ui.cave." + s + ".done"));
        foreach (string s in new[] { "charm", "years", "qi" }) Whole(f.T("ui.rift.took." + s));
        foreach (string s in new[] { "herbalist", "seeker" }) { Whole(f.T("ui.root.gone." + s)); Whole(f.T("talk." + s + ".root_sold")); Whole(f.T("talk." + s + ".root_worked")); }

        // The small things in the wood, both ways, in all three kinds of world.
        for (int k = 0; k < 3; k++)
            foreach (bool yes in new[] { true, false })
            {
                int kind = k;
                GameFlow g = Foot(SeedWhere(w => w.ForestEvent == kind));
                Go(g, Place.Forest);
                Touch(g, "event", "ui.event_" + k + (yes ? ".do_yes" : ".do_no"));
                CloseBoard(g);
                Equal(null, g.World.WildThing, "twice");
                if (k == 1) Tell(g, Collier, yes ? "talk.ask.grave" : "talk.ask.kiln");
                if (k == 2 && yes) { Go(g, Place.Landing); Tell(g, Trade(g.World, "porter"), "talk.ask.pack"); }
            }
    }

    static void WildNewLife()
    {
        GameFlow f = Started();
        int n = 0;
        f.NextSeed = () => "life" + n++;
        var seeds = new HashSet<string> { f.World.Seed };
        for (int i = 0; i < 3; i++)
        {
            f.NewLife();
            if (f.Screen == GameScreen.Maker) f.Press(GameAction.Interact);
            seeds.Add(f.World.Seed);
            Equal(f.World.Seed, f.Session.Names.WorldSeed, "names of another world");
            f.Press(GameAction.Back);
            f.Press(GameAction.Retry);
            if (f.Screen == GameScreen.Maker) f.Press(GameAction.Interact);
            seeds.Add(f.World.Seed);
        }
        Check(seeds.Count >= 4, "the same world again: " + string.Join(", ", seeds));
        World a = Started(seed: "life1").World, b = Started(seed: "life2").World;
        Check(string.Join(";", a.Map(Place.Forest).Solid.Select(c => c.Position)) != string.Join(";", b.Map(Place.Forest).Solid.Select(c => c.Position)), "same trees");
    }

    static void WildSaved() => WithStore(store =>
    {
        // Written by the version before the wilds, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v11.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another");
        f.Press(GameAction.Load);
        Equal(f.T("ui.load.done"), f.Message, "the old save");
        World w = f.World;
        Check(w.Place == Place.Reeds && w.Coins == 31 && w.Pages == 2 && w.Progress == 41000 && w.Realm == Realm.Foundation && w.KnowsVein && w.KnowsArt(Command.Water), "the old save lost something");
        Equal("w1", w.Seed, "whose world");
        Check(w.Root == RootState.Growing && w.RootDay < 0 && w.Spots.Where(s => s.Def.Nook >= 0).All(s => s.Items.Count > 0 || s.Coins > 0), "the mountain is empty");
        w.TravelTo(Place.Landing);
        Frames(f, 2);

        void Again(string where)
        {
            f.Press(GameAction.Save);
            Equal(f.T("ui.save.done"), f.Message, "saving in " + where);
            string text = File.ReadAllText(store.MainPath);
            f = Started(store.MainPath, "another");
            f.Press(GameAction.Load);
            Equal(f.T("ui.load.done"), f.Message, "loading in " + where);
            Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed in " + where);
            w = f.World;
        }
        Again("the landing");
        Go(f, Place.Forest, false);
        Equal(ShadePhase.Idle, w.Shade, "nobody home");
        Again("the forest");
        Check(w.Place == Place.Forest && w.Shade == ShadePhase.Idle, "the beast left with the save");
        w.Slain[Place.Forest] = w.Day; Go(f, Place.Landing); Go(f, Place.Forest);
        Touch(f, "root", "ui.root.pick");
        Again("the forest, carrying");
        Equal(RootState.Carried, w.Root, "the root");
        Equal(ShadePhase.None, w.Shade, "it came back");
        Go(f, Place.Slope);
        w.OpenCave();
        Again("the slope");
        Go(f, Place.Cave);
        Again("the cave");
        Go(f, Place.Slope);
        while (!w.RiftOpen) w.PassDays(1);
        Go(f, Place.Rift);
        Again("the rift");

        string json = File.ReadAllText(store.MainPath);
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"root\": \"Carried\"", "\"root\": \"Lost\"", "an unknown state");
        Bad("\"place\": \"Rift\"", "\"place\": \"Moon\"", "an unknown place");
        Bad("\"rootDay\": ", "\"rootDay\": -", "a root nobody has heard of");
    });
}
