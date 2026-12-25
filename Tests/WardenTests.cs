using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    /// <summary>On the old pier with a body strong enough to try.</summary>
    static GameFlow PierFoot(string seed = "w1", string save = "no-such-folder/slot.json", Realm realm = Realm.Foundation)
    {
        GameFlow f = Foot(seed, save);
        Grow(f.World, realm);
        Go(f, Place.Pier);
        return f;
    }

    /// <summary>Awake, warned first, with the player at a given spot below the line.</summary>
    static World Woken(Vec2 at, GameFlow f = null)
    {
        World w = (f ?? PierFoot()).World;
        w.PlayerPos = new Vec2(9, 3);
        RunUntil(w, x => x.WardenWarned, _ => new PlayerInput { AimPoint = w.ShadePos });
        w.PlayerPos = at;
        w.WakeBeast();
        Check(w.Hunted && w.FightsWarden, "he did not wake");
        return w;
    }

    /// <summary>Puts one move in front of the player and lets it land. Returns the damage it did.</summary>
    static int Faced(World w, WardenMove move, Vec2 him, Vec2 me, Func<World, PlayerInput> input = null)
    {
        w.SetShade(ShadePhase.Recover);
        Run(w, 200, x => new PlayerInput { AimPoint = x.ShadePos }); // whatever was still pressed
        w.ShadePos = him; w.PlayerPos = me; w.PlayerHp = w.MaxHp; w.DashReadyMs = 0;
        w.StartMove(move);
        Vec2 pin = him;
        List<GameEvent> log = RunUntil(w, x => x.Shade != ShadePhase.Telegraph, input ?? (x => new PlayerInput { AimPoint = x.ShadePos }), 5000);
        return log.Where(e => e.Kind == EventKind.PlayerHit).Sum(e => e.Amount);
    }

    static PlayerInput Walk(World w, Vec2 to) => new PlayerInput { AimPoint = w.ShadePos, Move = Vec2.Distance(to, w.PlayerPos) > 0.1f ? to - w.PlayerPos : Vec2.Zero };

    static void WardenMoves()
    {
        World w = Woken(new Vec2(9, 5));
        Vec2 him = new Vec2(9, 6.2f), away = new Vec2(0, -1);
        int Hit(WardenMove m, Vec2 me, Func<World, PlayerInput> input = null) => Faced(w, m, him, me, input);
        int Of(WardenMove m) => w.Pier.Blows[(int)m].Damage;
        Vec2 At(float gap) => him + away * gap;

        // Standing still, every one of them lands.
        foreach (var (m, me) in new[] { (WardenMove.Sweep, At(2)), (WardenMove.Pull, At(2)), (WardenMove.Fist, At(1.2f)), (WardenMove.Claim, new Vec2(6.5f, 7)), (WardenMove.Flood, At(2)), (WardenMove.Burn, At(1.5f)) })
            Equal(Of(m), Hit(m, me), "standing in " + m);
        // And every one can be walked out of, without a dash, by doing what the hint says.
        Equal(0, Hit(WardenMove.Sweep, At(2), x => Walk(x, At(0.6f))), "hugging the sweep");
        Equal(0, Hit(WardenMove.Sweep, At(2), x => Walk(x, new Vec2(3, 2.4f))), "backing out of the sweep");
        Equal(0, Hit(WardenMove.Pull, At(2.4f), x => Walk(x, new Vec2(5, 4))), "stepping aside from the pull");
        Equal(0, Hit(WardenMove.Fist, At(1.2f), x => Walk(x, new Vec2(9, 2))), "backing out of the fist");
        Equal(0, Hit(WardenMove.Claim, new Vec2(6.8f, 5.6f), x => Walk(x, new Vec2(4.2f, 5))), "behind a post");
        Equal(0, Hit(WardenMove.Claim, new Vec2(13, 6.2f), x => new PlayerInput { AimPoint = x.ShadePos, Move = new Vec2(1, 0) }), "too far for the thread");
        foreach (float x0 in new[] { 0.6f, 5, 9, 13, 17.4f })
            Equal(0, Hit(WardenMove.Flood, new Vec2(x0, 8), x => Walk(x, new Vec2(x0 < 8 ? x0 + 1 : x0 - 1, 1.2f))), "uphill from " + x0);
        Equal(0, Hit(WardenMove.Burn, At(1.5f), x => Walk(x, new Vec2(3.2f, 1.5f))), "out of the fire");
        // The dash passes through the ones that are blows.
        foreach (WardenMove m in new[] { WardenMove.Sweep, WardenMove.Pull, WardenMove.Fist, WardenMove.Flood, WardenMove.Claim, WardenMove.Burn })
            Equal(0, Hit(m, At(1.6f), x => { PlayerInput i = Walk(x, x.PlayerPos); i.Move = new Vec2(1, 0) * (x.ShadeElapsedMs >= x.Blow.TelegraphMs - 80 ? 1 : 0); if (x.ShadeElapsedMs >= x.Blow.TelegraphMs - 80) i.Press = Command.Dash; return i; }), "dashing through " + m);

        // Pain makes him let go of the slow ones.
        foreach (WardenMove m in new[] { WardenMove.Claim, WardenMove.Burn })
        {
            Equal(0, Hit(m, At(1.2f), x => new PlayerInput { AimPoint = x.ShadePos, Press = x.Action == PlayerAction.None ? Command.Slash : Command.None }), "cut out of " + m);
            Check(w.FoeHeld, "not shaken by losing " + m);
            w.RehearseWarden(w.Pier.Foe.Hp);
        }
        // The lamp calls the water, and the lamp sends it back.
        w = Woken(new Vec2(9, 5));
        Equal(0, Faced(w, WardenMove.Flood, him, w.Pier.Lamp + new Vec2(-1, -0.4f), x => new PlayerInput { AimPoint = x.Pier.Lamp, Press = x.Action == PlayerAction.None ? Command.Slash : Command.None }), "striking the lamp");
        Check(w.GuideLampHits > 0 && w.FoeHeld, "the lamp did nothing");
        RunUntil(w, x => { x.PlayerHp = x.MaxHp; x.PlayerPos = x.Pier.Lamp + new Vec2(-1, -0.4f); return x.GuideLampBroken; }, x => new PlayerInput { AimPoint = x.Pier.Lamp, Press = x.Action == PlayerAction.None ? Command.Slash : Command.None });
        List<GameEvent> after = Run(w, 40000, x => { x.PlayerHp = x.MaxHp; return new PlayerInput { AimPoint = x.ShadePos }; });
        Check(!after.Any(e => e.Kind == EventKind.ShadeRaised && e.Tag == "flood"), "water without a lamp");
        // A wall on the river's side holds the water.
        w = Woken(new Vec2(9, 5));
        Check(w.LearnArt(Command.IceMirror), "could not learn the wall");
        w.QiMilli = w.MaxQi * 1000;
        int wet = Faced(w, WardenMove.Flood, new Vec2(9, 4.4f), new Vec2(14, 6), x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(0, 1.5f), Press = x.ShadeElapsedMs == 0 ? Command.IceMirror : Command.None });
        Equal(0, wet, "behind ice");
    }

    static void WardenLearns()
    {
        // Backing off twice brings the pull, staying close brings the shove.
        World w = Woken(new Vec2(9, 4));
        List<GameEvent> log = Run(w, 1);
        for (int i = 0; i < 2; i++) { Faced(w, WardenMove.Sweep, new Vec2(10.6f, 6.8f), new Vec2(10.6f, 1)); if (i == 0) { log = Run(w, 600, x => new PlayerInput { AimPoint = x.ShadePos }); Check(!log.Any(e => e.Kind == EventKind.ShadeRaised && e.Tag == "pull"), "the pull came after one try"); } }
        RunUntil(w, x => x.Move == WardenMove.Pull && x.Shade == ShadePhase.Telegraph, null, 900);
        w = Woken(new Vec2(9, 4));
        for (int i = 0; i < 2; i++) Faced(w, WardenMove.Sweep, new Vec2(9, 6.2f), new Vec2(9, 5.4f));
        RunUntil(w, x => x.Move == WardenMove.Fist && x.Shade == ShadePhase.Telegraph, null, 3000);

        // Two posts take the chain. Without it he is faster and never sweeps again.
        w = Woken(new Vec2(9, 4));
        Vec2 post = w.Pier.Posts[0].Position;
        for (int i = 0; i < w.Pier.ChainWraps; i++) { Check(!w.ChainLost, "too soon"); Faced(w, WardenMove.Sweep, post + new Vec2(1.8f, 0.3f), post + new Vec2(-1.6f, -0.3f)); }
        Check(w.ChainLost, "the chain held");
        log = Run(w, 30000, x => { x.PlayerHp = x.MaxHp; return new PlayerInput { AimPoint = x.ShadePos }; });
        Check(log.Any(e => e.Tag == "fist") && !log.Any(e => e.Tag == "sweep"), "still sweeping");

        // He cannot look through a post: no thread starts at somebody he does not see.
        w = Woken(new Vec2(9, 4));
        for (int i = 0; i < 6000; i++)
        {
            w.PlayerHp = w.MaxHp;
            w.Tick(new PlayerInput { AimPoint = w.ShadePos, Move = Bot(i) });
            if (w.Events.Any(e => e.Kind == EventKind.ShadeRaised && e.Tag == "claim")) Check(w.LineClear(w.ShadePos, w.PlayerPos), "a thread through a post");
        }
        Vec2 Bot(int i) => new Vec2((float)Math.Cos(i / 90.0), (float)Math.Sin(i / 140.0));

        // The ring of the last boat matters more to him than the player.
        GameFlow f = PierFoot();
        w = f.World;
        foreach (SpotState s in w.Spots) s.Items.Remove(World.BoatRing);
        Give(f, World.BoatRing);
        w = Woken(new Vec2(9, 4), f);
        Equal(0, Faced(w, WardenMove.Claim, new Vec2(9, 6.2f), new Vec2(12, 4)), "he took life when he wanted the ring");
        Check(w.WardenHasRing && w.Worn(GearSlot.Ring) == null && w.FoeHeld, "he left the ring");
        Down(f);
        Choose(f, "ui.warden.do_end"); CloseBoard(f);
        Check(!w.WardenHasRing && w.Bag.Count(i => i.Def.Id == World.BoatRing) == 1, "the ring is gone");
    }

    /// <summary>Three people who read him differently. None of them uses a dash unless it is their way.</summary>
    static PlayerInput Reader(World w, string style)
    {
        Vec2 to = w.ShadePos - w.PlayerPos, from = (to * -1).NormalizedOr(new Vec2(0, -1));
        float gap = to.Length;
        var i = new PlayerInput { AimPoint = w.ShadePos };
        Vec2 inward = (new Vec2(9, 3) - w.PlayerPos).NormalizedOr(new Vec2(1, 0));
        Vec2 back = from + inward * 0.6f;
        Command blow = style == "sword" && w.SkillReadyMs <= w.TimeMs && w.QiMilli > 20000 && gap > 2 && gap < 5 ? Command.Skill : gap < 1.5f ? Command.Slash : Command.None;
        if (w.Shade == ShadePhase.Telegraph)
        {
            int left = (int)(w.Blow.TelegraphMs - w.ShadeElapsedMs);
            switch (w.Move)
            {
                case WardenMove.Sweep:
                    if (style == "close" || gap < 1.7f) i.Move = gap > 0.8f ? to : Vec2.Zero; else i.Move = back;
                    if (style == "close" && gap < 1.0f && w.Action == PlayerAction.None && left > 300) i.Press = Command.Slash;
                    return i;
                case WardenMove.Pull: Vec2 side = new Vec2(-w.ShadeFacing.Y, w.ShadeFacing.X); i.Move = Vec2.Dot(side, inward) < 0 ? side * -1 : side; return i;
                case WardenMove.Fist: i.Move = back; if (left <= 80) i.Press = Command.Dash; return i;
                case WardenMove.Flood: i.Move = w.PlayerPos.Y >= w.FloodEdge(w.PlayerPos.X) - 0.3f ? new Vec2(w.FloodLeft ? 0.3f : -0.3f, -1) : Vec2.Zero; if (left <= 80 && w.PlayerPos.Y >= w.FloodEdge(w.PlayerPos.X)) i.Press = Command.Dash; return i;
                case WardenMove.Burn when style == "sword": i.Move = back; if (left <= 80) i.Press = Command.Dash; return i;
                default: // claim, and burn for whoever stays in
                    if (left <= 80) { i.Press = Command.Dash; i.Move = back; return i; }
                    if (gap > 1.4f) i.Move = to;
                    if (w.Action == PlayerAction.None) i.Press = blow;
                    return i;
            }
        }
        if (style == "stones" && (w.ShadeHp * 100 <= w.Pier.SealBelow * w.Pier.Foe.Hp))
        {
            int n = Enumerable.Range(0, 3).Where(k => !w.SealLit(k)).OrderBy(k => Vec2.Distance(w.PlayerPos, w.Pier.Seals[k])).First();
            if (w.Action == PlayerAction.TendLamp) return i;
            Vec2 way = w.Pier.Seals[n] - w.PlayerPos;
            if (way.Length > 0.5f) i.Move = way; else i.Press = Command.Tend;
            return i;
        }
        bool open = w.Shade == ShadePhase.Recover && w.ShadeElapsedMs < 700 || w.FoeHeld || w.Shade == ShadePhase.Idle;
        if (open || style == "close") { if (gap > 1.3f) i.Move = to; if (w.Action == PlayerAction.None) i.Press = blow; }
        else { if (gap < 3) i.Move = back; if (style == "sword" && w.Action == PlayerAction.None && blow == Command.Skill) i.Press = blow; }
        return i;
    }

    static void WardenWon()
    {
        string told = "";
        foreach (string style in new[] { "close", "sword", "stones" })
        {
            GameFlow f = PierFoot();
            World w = Woken(new Vec2(9, 4), f);
            long start = w.TimeMs;
            List<GameEvent> log = RunUntil(w, x => !x.InTrial, x => Reader(x, style), 240000);
            Check(w.AtPier, style + " lost, after " + (w.TimeMs - start) / 1000 + " s, with him at " + w.ShadeHp + ": " + string.Join(" ", log.Where(e => e.Kind == EventKind.PlayerHit).Select(e => e.Tag)));
            Equal(style == "stones" ? WardenState.Sealed : WardenState.Kneeling, w.Warden, style);
            Check(w.TimeMs - start > 20000, style + " was over in " + (w.TimeMs - start) + " ms");
            told += (told == "" ? "" : ", ") + style + " " + (w.TimeMs - start) / 1000 + " s, trúng " + log.Count(e => e.Kind == EventKind.PlayerHit) + " đòn, còn " + w.PlayerHp + " máu";
        }
        Console.WriteLine("      (người biết né: " + told + ")");

        // Ten different nights of pressing anything at all: nothing breaks, and nobody dies of it.
        System.Threading.Tasks.Parallel.For(0, 30, n =>
        {
            GameFlow f = PierFoot();
            World w = Woken(new Vec2(9, 4), f);
            var r = new Random(n);
            foreach (ArtDef a in w.Arts.Arts) w.LearnArt(a.Command);
            Vec2 move = Vec2.Zero;
            for (int t = 0; t < 6000 && w.AtPier; t++)
            {
                if (t % 40 == 0) move = new Vec2((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1);
                w.Tick(new PlayerInput { AimPoint = r.Next(3) == 0 ? w.Pier.Lamp : w.ShadePos, Move = move, Press = t % 25 == 0 ? (Command)r.Next(Enum.GetValues(typeof(Command)).Length) : Command.None });
                Check(w.PlayerAlive && (w.AtLanding || w.PlayerPos.X > 0 && w.PlayerPos.X < tuning.Width && w.ShadeHp >= 0 && (w.Warden != WardenState.Standing || w.ShadeHere)), "night " + n + " broke at " + t + ": " + w.PlayerPos + " " + w.PlayerHp + " " + w.ShadeHp + " " + w.Warden + " " + w.Shade);
            }
        });
    }

    static void WardenLost()
    {
        GameFlow f = PierFoot();
        World w = Woken(new Vec2(9, 4), f);
        int day = w.Day, coins = w.Coins, years = w.Years, bag = w.Bag.Count;
        f.Autopilot = Idle;
        for (int i = 0; i < 20000 && w.InTrial; i++) Frames(f, 1);
        Check(w.AtLanding && w.PlayerAlive && w.IsSafePoint, "not home");
        Equal(day + w.Pier.DownDays, w.Day, "days");
        Check(w.Coins == coins && w.Years == years && w.Bag.Count == bag, "it cost more than a night");
        Whole(f.Message);
        Check(f.Message.Contains(f.T("ui.warden.blow." + w.LastBlow)), "nobody says what did it: " + f.Message);
        Go(f, Place.Pier);
        Check(w.Warden == WardenState.Standing && w.ShadeHp == w.Pier.Foe.Hp && !w.ChainLost, "he did not start afresh");
        // Running away works too, and so does never starting.
        Woken(new Vec2(9, 4), f);
        w.PlayerPos = w.Pier.Gate;
        Frames(f, 1);
        f.Press(GameAction.Interact);
        Check(w.AtLanding && !w.InTrial, "followed home");
        Equal(f.T("ui.wild.fled_pier"), f.Message, "getting away");
        Go(f, Place.Pier);
        Run(w, 20000, x => new PlayerInput { AimPoint = x.ShadePos });
        Check(!w.Hunted && w.WardenWarned && w.IsSafePoint, "he came for somebody who only looked");

        // The first blow before he has turned round is worth more, once.
        f = PierFoot();
        w = f.World;
        w.PlayerPos = new Vec2(9, 5.2f - 0.7f);
        w.DamageShade(20);
        Check(w.ShadeHp == w.Pier.Foe.Hp - 40 && w.FoeHeld && w.Hunted, "no ambush");
        w.DamageShade(20);
        Equal(w.Pier.Foe.Hp - 60, w.ShadeHp, "twice");
    }

    static void Down(GameFlow f) { World w = f.World; if (w.Shade == ShadePhase.Idle) w.WakeBeast(); w.RehearseWarden(1); f.Autopilot = x => { x.PlayerHp = x.MaxHp; x.PlayerPos = x.ShadePos + new Vec2(0, x.ShadePos.Y > 1.6f ? -1 : 1); return new PlayerInput { AimPoint = x.ShadePos, Press = x.Action == PlayerAction.None ? Command.Slash : Command.None }; }; for (int i = 0; i < 300 && w.Hunted; i++) Frames(f, 1); f.Autopilot = Idle; Check(!w.Hunted, "would not go down"); }
    static void AtHim(GameFlow f)
    {
        World w = f.World;
        CloseBoard(f);
        f.Autopilot = Idle;
        Frames(f, 40);
        Stand(f, w.WardenAt + new Vec2(0, -2.4f));
        Equal("warden", w.WildThing, "speaking to him");
        Whole(f.InteractPrompt);
        f.Press(GameAction.Interact);
        Whole(f.TalkLine);
    }

    static void Row(World w, Place to) { w.LearnOfTemple(); Check(w.CanTravelTo(to), "she will not go to " + to); w.TravelTo(to); Equal(to, w.Place, "by boat"); }

    static void WardenEnds()
    {
        // Killed: the river changes, and what he wore is the player's.
        GameFlow f = PierFoot();
        World w = f.World;
        AtHim(f); Choose(f, "ui.warden.do_leave");
        Check(!w.Hunted, "he fought somebody who stepped back");
        AtHim(f); Choose(f, "ui.warden.do_draw");
        Check(w.Hunted, "nothing happened");
        Down(f);
        Equal(WardenState.Kneeling, w.Warden, "on his knee");
        Whole(f.TalkLine);
        Choose(f, "ui.warden.do_end"); Whole(f.TalkLine); CloseBoard(f);
        Check(w.Warden == WardenState.Dead && w.Bag.Any(i => i.Def.Id == World.WardenChain), "no end to it");
        AtHim(f); CloseBoard(f);
        Go(f, Place.Landing);
        Tell(f, World.FerrymanId, "talk.ask.pier_done"); Tell(f, Trade(w, "fisher"), "talk.ask.pier_done");
        int day = w.Day;
        Row(w, Place.Temple);
        Equal(day + 1, w.Day, "the long way round");

        // Left on his knee, he is up again the next day.
        f = PierFoot(); w = f.World;
        Down(f); CloseBoard(f); Frames(f, 40);
        Go(f, Place.Landing); w.PassDays(1); Go(f, Place.Pier);
        Check(w.Warden == WardenState.Standing && w.Shade == ShadePhase.Idle, "still kneeling");

        // The stones hold him only when he is tired.
        f = PierFoot(); w = f.World;
        Touch(f, "seal_2"); CloseBoard(f);
        Woken(new Vec2(9, 4), f);
        void Light(int i)
        {
            w.PlayerHp = w.MaxHp; w.QiMilli = w.MaxQi * 1000;
            w.PlayerPos = w.Pier.Seals[i]; w.ShadePos = new Vec2(9, 7);
            f.Autopilot = x => { x.ShadePos = new Vec2(9, 7); x.PlayerPos = x.Pier.Seals[i]; x.PlayerHp = x.MaxHp; return new PlayerInput { AimPoint = x.ShadePos, Press = x.Action == PlayerAction.None ? Command.Tend : Command.None }; };
            for (int n = 0; n < 400 && w.Hunted && !w.SealLit(i); n++) Frames(f, 1);
            f.Autopilot = Idle;
        }
        w.SetShade(ShadePhase.Recover);
        Light(0); Light(1);
        w.PlayerPos = w.Pier.Seals[2]; w.QiMilli = w.MaxQi * 1000;
        RunUntil(w, x => x.FoeHeld, x => { x.ShadePos = new Vec2(9, 7); x.PlayerHp = x.MaxHp; return new PlayerInput { AimPoint = x.ShadePos, Press = x.Action == PlayerAction.None ? Command.Tend : Command.None }; }, 6000);
        Check(w.Warden == WardenState.Standing && !w.SealLit(0), "sealed while strong");
        w.RehearseWarden(w.Pier.Foe.Hp * w.Pier.SealBelow / 100);
        Light(0); Light(1); Light(2);
        Equal(WardenState.Sealed, w.Warden, "the third stone");
        Frames(f, 2); Whole(f.TalkLine); CloseBoard(f);
        AtHim(f); CloseBoard(f);
        Go(f, Place.Landing);
        Tell(f, World.FerrymanId, "talk.ask.pier_done");
        coinsBefore = w.Coins; string abbot = w.Paths.AbbotId;
        Check(w.CanReportSeal, "nobody to tell");
        w.ReportSeal(); w.ReportSeal();
        Equal(coinsBefore + w.Pier.SealCoins, w.Coins, "paid once");

        // Somebody else ends it when the player never comes back, and who it is depends on what the player did elsewhere.
        foreach (bool told in new[] { true, false })
        {
            f = PierFoot(); w = f.World;
            if (told) w.Hear("shard_writer");
            Go(f, Place.Landing);
            w.PassDays(w.Pier.OthersDays);
            Equal(WardenState.Taken, w.Warden, "nobody came");
            string wants = f.T("talk.luc_nghi.pier_taken" + (told ? "_wanderer" : ""));
            Equal(wants, Tell(f, World.FerrymanId, "talk.ask.pier_done"), "who came");
            Go(f, Place.Pier); AtHim(f); CloseBoard(f);
        }
        f = Foot(); w = f.World;
        w.PassDays(60);
        Equal(WardenState.Standing, w.Warden, "ended before anybody saw him");
    }
    static int coinsBefore;

    static void WardenFreed()
    {
        // Asked of the one it concerns, or of somebody who was there; both lead to the same words.
        foreach (string way in new[] { "ferry", "fisher" })
        {
            GameFlow f = PierFoot();
            World w = f.World;
            string fisher = Trade(w, "fisher");
            Check(!w.CanSpeakName, "a name out of nowhere");
            Touch(f, "stele"); CloseBoard(f);
            Go(f, Place.Landing);
            if (way == "ferry") Tell(f, World.FerrymanId, "talk.ask.pier"); else Tell(f, fisher, "talk.ask.pier");
            Go(f, Place.Pier);
            // Half of it is worse than none.
            AtHim(f); Choose(f, "ui.warden.do_name"); CloseBoard(f);
            Check(w.Hunted && w.Warden == WardenState.Standing, "half a story was enough");
            w.PlayerPos = w.Pier.Gate; Frames(f, 1); f.Press(GameAction.Interact);
            if (way == "ferry") Tell(f, fisher, "talk.ask.pier");
            Tell(f, fisher, "talk.ask.pier_girl");
            if (way == "ferry") Tell(f, World.FerrymanId, "talk.ask.pier_come");
            Go(f, Place.Pier);
            AtHim(f); Choose(f, "ui.warden.do_name");
            Equal(f.T(way == "ferry" ? "ui.warden.name_boat" : "ui.warden.name_whole"), f.TalkLine, "who came");
            CloseBoard(f);
            Check(w.Warden == WardenState.Freed && !w.ShadeHere && w.IsSafePoint, "still there");
            Check(w.Spots.All(s => !s.Items.Contains(World.WardenChain)) && !w.Bag.Any(i => i.Def.Id == World.WardenChain), "both rewards");
            AtHim(f); CloseBoard(f);

            // What he leaves: breath that a blow does not break, and more of it.
            Vec2 spring = w.CurrentsHere[0];
            Check(Vec2.Distance(spring, w.Pier.Stand) < 0.1f, "no current here");
            w.PlayerPos = new Vec2(3, 1.5f); w.QiMilli = 0; w.HurtUntilMs = w.TimeMs + 5000;
            Run(w, 1500, x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Draw = true });
            Check(w.Drawing && w.QiMilli > 0, "a blow still breaks it");
            Go(f, Place.Landing);
            Tell(f, World.FerrymanId, "talk.ask.pier_done"); Tell(f, fisher, "talk.ask.pier_done");
            int day = w.Day; Row(w, Place.Temple); Equal(day, w.Day, "the river is open");
        }
        // Without the lamp there is nothing to answer.
        GameFlow g = PierFoot();
        g.World.Hear("pier_name"); g.World.Hear("pier_girl");
        g.World.GuideLampBroken = true;
        AtHim(g);
        Check(!g.TalkOptions.Any(o => o.Text == g.T("ui.warden.do_name")), "a broken lamp answered");
        // He listens on his knee, and in the stone.
        foreach (WardenState s in new[] { WardenState.Kneeling, WardenState.Sealed })
        {
            g = PierFoot(); World w = g.World;
            Down(g); CloseBoard(g); Frames(g, 40);
            w.Warden = s;
            AtHim(g);
            Check(!g.TalkOptions.Any(o => o.Text == g.T("ui.warden.do_name")), "a name nobody gave");
            w.Hear("pier_name"); w.Hear("pier_girl");
            AtHim(g); Choose(g, "ui.warden.do_name");
            Equal(WardenState.Freed, w.Warden, "from " + s);
        }
        // She does not give her father's name to somebody she fears.
        g = Foot(); World v = g.World; v.Hear("pier_seen");
        v.FerrymanMemories.Add(new NpcMemory { Id = "m.x", Kind = "saw_kill" });
        Tell(g, World.FerrymanId, "talk.ask.pier");
        Check(!v.KnowsBoatman, "she told a killer");
    }

    static void WardenWords()
    {
        GameFlow f = Foot();
        var keys = new List<string> { "ui.foe.warden", "ui.foe.warden.hint", "ui.foe.warden.gone", "ui.shade.beast.warden", "ui.warden.just_sealed", "ui.warden.name_half_down", "ui.pier.detour", "talk.abbot.pier", "talk.abbot.pier_merit", "talk.abbot.pier_coins", "talk.ask.pier_abbot", "talk.ask.pier_sealed", "talk.ask.pier_wanderer", "talk.wanderer.pier", "ui.prompt.wild.seal_now", "ui.prompt.wild.to_pier", "ui.wild.enter.pier" };
        foreach (WardenMove m in Enum.GetValues(typeof(WardenMove))) if (m != WardenMove.None) { keys.Add("ui.warden.hint." + m.ToString().ToLowerInvariant()); keys.Add("ui.warden.blow." + m.ToString().ToLowerInvariant()); }
        foreach (WardenState s in Enum.GetValues(typeof(WardenState))) keys.Add("ui.prompt.wild.warden_" + s.ToString().ToLowerInvariant());
        foreach (string s in new[] { "warn", "ring", "seal_early" }) keys.Add("ui.warden.say." + s);
        foreach (string s in new[] { "blocked", "far", "hurt", "breath", "flood" }) keys.Add("ui.warden.cut." + s);
        foreach (string s in new[] { "wrapped", "chain", "lamp", "lamp_broken", "seal", "hint.none", "hint.free" }) keys.Add("ui.warden." + s);
        foreach (string k in keys) Whole(f.T(k));
        World w = f.World;
        string json = Data().Folk;
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"telegraphMs\": 850", "\"telegraphMs\": 855", "half a tick");
        Bad("\"chainWraps\": 2", "\"chainWraps\": 0", "no chain");
        // Everything on the pier can be walked to, and no two things answer at once.
        WildMap m0 = w.Map(Place.Pier);
        var all = m0.Points.Values.Concat(m0.Gates.Values).ToList();
        foreach (Vec2 a in all) { Check(m0.Solid.All(c => Vec2.Distance(c.Position, a) > c.Radius + tuning.PlayerRadius + 0.2f), "blocked"); Check(all.Count(b => Vec2.Distance(a, b) < 2 * World.WildReach) == 1, "two things in one place"); }
        w.Hear("pier_seen"); w.Hear("shard_writer");
        Tell(f, Trade(w, "fisher"), "talk.ask.pier");
    }

    static void WardenSaved() => WithStore(store =>
    {
        // Written by the version before the old pier, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v12.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another");
        f.Press(GameAction.Load);
        Equal(f.T("ui.load.done"), f.Message, "the old save");
        World w = f.World;
        Check(w.Place == Place.Slope && w.Coins == 23 && w.Pages == 3 && w.Progress == 12000 && w.Realm == Realm.Foundation && w.Root == RootState.Carried && w.Heard.Contains("shard_writer"), "the old save lost something");
        Equal(World.BoatRing, w.Worn(GearSlot.Ring)?.Def.Id, "the ring");
        Check(w.Warden == WardenState.Standing && w.PierDay < 0, "he is not there");

        void Again(string where)
        {
            CloseBoard(f);
            Frames(f, 60);
            f.Press(GameAction.Save);
            Equal(f.T("ui.save.done"), f.Message, "saving " + where);
            string text = File.ReadAllText(store.MainPath);
            f = Started(store.MainPath, "another");
            f.Press(GameAction.Load);
            Equal(f.T("ui.load.done"), f.Message, "loading " + where);
            Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where);
            w = f.World;
        }
        Go(f, Place.Forest); Go(f, Place.Landing); Go(f, Place.Pier);
        Again("before him");
        Check(w.AtPier && w.Shade == ShadePhase.Idle && w.PierDay == w.Day, "he left with the save");
        Woken(new Vec2(9, 4), f);
        w.StartMove(WardenMove.Claim); w.PlayerPos = w.ShadePos + new Vec2(0, -2);
        RunUntil(w, x => x.WardenHasRing, x => new PlayerInput { AimPoint = x.ShadePos });
        w.GuideLampBroken = true;
        Down(f);
        Again("with him on his knee");
        Check(w.Warden == WardenState.Kneeling && w.WardenHasRing && w.GuideLampBroken && !w.ShadeHere, "how he was left");
        string json = File.ReadAllText(store.MainPath);
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"warden\": \"Kneeling\"", "\"warden\": \"Asleep\"", "an unknown state");
        Bad("\"warden\": \"Kneeling\"", "\"warden\": \"Dead\"", "a ring on a dead man");
        AtHim(f); Choose(f, "ui.warden.do_end");
        Again("after him");
        Check(w.Warden == WardenState.Dead && w.Bag.Any(i => i.Def.Id == World.BoatRing) && w.Bag.Any(i => i.Def.Id == World.WardenChain), "what was left");
    });
}
