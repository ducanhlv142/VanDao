using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    /// <summary>Somebody on the vein with everything a breakthrough asks for.</summary>
    static World AtVein(Realm realm = Realm.Qi, int progress = World.FullProgress)
    {
        World w = Settled();
        w.LearnOfVein();
        w.TravelTo(Place.Reeds);
        w.PlayerPos = w.Paths.Vein;
        w.Pages = World.FullPages;
        w.Progress = progress;
        Grow(w, realm);
        Prepare(w);
        return w;
    }

    /// <summary>What others had to say about the next gate, something to build round, and ground that holds: neither a longer storm nor a shorter one.</summary>
    static void Prepare(World w)
    {
        if (w.Gate == null) return;
        foreach (string who in w.Gate.Holders) if (w.LinesHeard(w.Realm).Count < w.Gate.Lines) w.HearLine(w.Realm, who);
        if (w.Goods != null && World.SeedPill(w.Realm) is string pill && w.SeedsHeld.Count == 0) w.Gain(pill, "found", null);
        w.Growth["sit"] = w.Progress;
    }

    /// <summary>Answers everything that is asked before a storm, truly or not.</summary>
    static void Answers(World w, bool truly = true)
    {
        while (w.HeartAsk is string ask) w.AnswerHeart(ask, w.IsTrueOfPlayer(ask) == truly);
    }

    static void Grow(World w, Realm realm)
    {
        for (int i = 0; i < (int)realm; i++) w.Grades[i] = Grade.Sound;
        w.Realm = realm;
        w.PlayerHp = w.MaxHp;
        w.QiMilli = w.MaxQi * 1000;
    }

    /// <summary>Walks out of marked ground, stands on what the lightning left, and answers the shade when it has just struck.</summary>
    static PlayerInput Stormwise(World w)
    {
        var input = new PlayerInput { AimPoint = w.ShadeHere ? w.ShadePos : w.PlayerPos + new Vec2(1, 0) };
        Bolt near = w.Bolts.Find(b => b.Locked && Vec2.Distance(b.Position, w.PlayerPos) < w.Way.BoltRadius + 0.25f);
        if (near != null)
        {
            // The side with the most room, away from every mark, and never into a corner.
            float best = float.MinValue;
            for (int i = 0; i < 16; i++)
            {
                double a = i * Math.PI / 8;
                Vec2 way = new Vec2((float)Math.Cos(a), (float)Math.Sin(a)), to = w.PlayerPos + way * 1.5f;
                float room = Math.Min(3, w.Bolts.Where(b => b.Locked).Min(b => Vec2.Distance(b.Position, to))) * 4 - Vec2.Distance(new Vec2(10, 3), to) * 0.3f;
                if (room > best) { best = room; input.Move = way; }
            }
            return input;
        }
        if (w.ShadeHere)
        {
            float gap = Vec2.Distance(w.ShadePos, w.PlayerPos);
            if (w.Shade == ShadePhase.Telegraph && gap < w.Foe.Range + 0.3f) { input.Move = (w.PlayerPos - w.ShadePos).NormalizedOr(new Vec2(1, 0)); if (w.ShadeElapsedMs > w.Foe.TelegraphMs - 80) input.Press = Command.Dash; return input; }
            if (gap < w.Tuning.SlashRange) { input.Press = w.Action == PlayerAction.None ? Command.Slash : Command.None; return input; }
            if (w.Shade == ShadePhase.Recover) { input.Move = (w.ShadePos - w.PlayerPos).NormalizedOr(Vec2.Zero); return input; }
        }
        Spark s = w.Sparks.OrderBy(x => Vec2.Distance(x.Position, w.PlayerPos)).FirstOrDefault();
        if (s == null) return input;
        if (Vec2.Distance(s.Position, w.PlayerPos) > w.Way.SparkReach - 0.2f) input.Move = (s.Position - w.PlayerPos).NormalizedOr(Vec2.Zero);
        else input.Draw = true;
        return input;
    }

    static string Weather(World w, Func<World, PlayerInput> play)
    {
        w.BreakThrough();
        Check(w.Storming && !w.IsSafePoint, "no storm");
        return RunUntil(w, x => !x.InTrial, play, 200000).Last(e => e.Kind == EventKind.TrialEnded).Tag;
    }

    static void RealmsBreath()
    {
        World a = AtVein(), b = AtVein(), c = AtVein();
        a.QiMilli = b.QiMilli = c.QiMilli = 0;
        Vec2 spot = c.Way.Currents[Place.Reeds][0];
        c.PlayerPos = spot;
        a.PlayerPos = b.PlayerPos = new Vec2(9, 4);
        PlayerInput Draws(World w) => new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0), Move = new Vec2(1, 0), Draw = true };
        Vec2 from = b.PlayerPos;
        Run(a, 1000, Idle); Run(b, 1000, Draws); Run(c, 1000, Draws);
        Check(a.QiMilli < b.QiMilli && b.QiMilli < c.QiMilli, "qi: " + a.QiMilli + ", " + b.QiMilli + ", " + c.QiMilli);
        Check(b.PlayerPos.Equals(from), "walked while drawing");
        Run(c, 60000, Draws);
        Equal(c.MaxQi * 1000, c.QiMilli, "ran over");
        foreach (var kv in a.Way.Currents) { World w = Settled(); w.LearnOfVein(); w.TravelTo(kv.Key); foreach (Vec2 s in kv.Value) Check(w.Columns.All(x => Vec2.Distance(x.Position, s) > x.Radius + 0.3f), "a current under a pillar in " + kv.Key); }
    }

    static void RealmsCircuit()
    {
        World low = AtVein(), w = AtVein(Realm.Foundation);
        low.Tick(new PlayerInput { AimPoint = low.PlayerPos + new Vec2(1, 0), Press = Command.Circuit });
        Equal(Circuit.Edge, low.Circuit, "turned without a foundation");
        PlayerInput Cut(World x) => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Press = x.TimeMs < 50 ? Command.Slash : Command.None };
        Check(!Run(low, 600, Cut).Any(e => e.Kind == EventKind.WaveThrown), "a wave in the first realm");
        Check(Run(w, 600, Cut).Any(e => e.Kind == EventKind.WaveThrown), "no wave");
        Run(w, 2000, Idle);
        Equal(0, w.Waves.Count, "waves left");
        Run(w, 50, x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Press = x.Circuit == Circuit.Edge ? Command.Circuit : Command.None });
        Equal(Circuit.Shell, w.Circuit, "circuit");
        int hp = w.PlayerHp, qi = w.QiMilli;
        w.DamagePlayer(20, "test");
        Check(hp - w.PlayerHp == 8 && w.QiMilli == qi - 12000, "shell kept " + (20 - (hp - w.PlayerHp)));
        w.QiMilli = 0; hp = w.PlayerHp;
        w.DamagePlayer(20, "test");
        Equal(20, hp - w.PlayerHp, "an empty shell");
    }

    static void RealmsCore()
    {
        World w = AtVein(Realm.Core);
        w.Spar();
        Check(w.Sparring && !w.IsSafePoint && w.ShadeHere, "no shade");
        int hp = w.PlayerHp;
        RunUntil(w, x => x.Charge >= x.Way.ChargeGuard || !x.InTrial, Stormwise, 60000);
        Check(w.Charge >= w.Way.ChargeGuard, "the fight did not fill it");
        int now = w.PlayerHp, charge = w.Charge;
        w.DamagePlayer(20, "test");
        Check(w.PlayerHp == now && w.Charge == charge - w.Way.ChargeGuard, "not guarded");
        RunUntil(w, x => !x.InTrial, Idle, 200000);
        Check(!w.InTrial && w.PlayerHp == hp && w.PlayerAlive && w.Charge == 0, "sparring left a mark");
        foreach (Command blow in new[] { Command.Slash, Command.Skill, Command.Core })
        {
            World s = AtVein(Realm.Core);
            for (int round = 0; round < 3; round++)
            {
                s.QiMilli = s.MaxQi * 1000;
                s.Spar();
                string how = RunUntil(s, x => !x.InTrial, x =>
                {
                    PlayerInput input = Stormwise(x);
                    x.PlayerHp = x.MaxHp;
                    x.QiMilli = x.MaxQi * 1000; // only the way it ends matters here
                    if (x.ShadeHere && x.Action == PlayerAction.None && x.Sword == SwordLeg.None && (blow != Command.Core || x.Charge > 0) && x.Shade != ShadePhase.Telegraph) input.Press = x.TimeMs % 200 == 0 ? blow : input.Press;
                    return input;
                }, 200000).Last(e => e.Kind == EventKind.TrialEnded).Tag;
                Equal("spar_won", how, "ending with " + blow);
                Check(s.Sword == SwordLeg.None && s.Waves.Count == 0, "something still flying after " + blow);
                Run(s, 1500, Idle);
                Check(s.IsSafePoint, "never came to rest after " + blow);
            }
        }
        Check(Run(w, 50, x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(1, 0), Press = Command.Core }).Any(e => e.Kind == EventKind.CommandRefused), "released nothing");
    }

    static void RealmsStorm()
    {
        foreach (Realm r in new[] { Realm.Qi, Realm.Foundation })
        {
            World good = AtVein(r), still = AtVein(r);
            string won = Weather(good, Stormwise), lost = Weather(still, Idle);
            Console.WriteLine("      (lôi kiếp " + r + ": người biết né: " + won + ", trúng " + good.TrialHits + ", hút " + good.SparksTaken + "; đứng yên: " + lost + ")");
            Check(won != "failed" && good.Realm == r + 1 && good.Progress == 0 && good.PlayerHp == good.MaxHp && good.IsSafePoint, "did not make it");
            Equal(won, good.Grades[(int)r].ToString().ToLowerInvariant(), "grade");
            Check(lost == "failed" && still.Realm == r && still.PlayerAlive && still.Day == still.Way.Gates.Gates[(int)r].FailDays && still.FailedTrials == 1, "standing still");
            Equal(World.FullProgress / 100 * (100 - still.Way.Gates.Gates[(int)r].FailPercent), still.Progress, "what was lost");
            Check(still.Wounds.Count == 0 && still.IsSafePoint, "left hanging");
        }
        Equal(Weather(AtVein(), Stormwise), Weather(AtVein(), Stormwise), "the same storm twice");
        World early = AtVein(Realm.Qi, World.FullProgress / 100 * 60), sooner = AtVein(Realm.Qi, World.FullProgress / 2);
        Check(early.CanForce && !early.CanBreakThrough && early.BoltsToCome == early.Way.Trials[0].Bolts + 4 && !sooner.CanForce, "forcing");
        World unread = AtVein(); unread.Pages = 2;
        Check(!unread.CanBreakThrough && !unread.CanForce, "without the pages");
        World top = AtVein(Realm.Core);
        Check(!top.CanBreakThrough && !top.CanForce && !top.CanSitAtVein, "past the last realm");
    }

    static void RealmsHelp()
    {
        World alone = AtVein(), pill = AtVein(), guarded = AtVein();
        pill.HasPill = true;
        guarded.Disciple = true;
        alone.BreakThrough(); pill.BreakThrough(); guarded.BreakThrough();
        Check(!pill.HasPill, "the pill was not used up");
        alone.DamagePlayer(20, "storm"); pill.DamagePlayer(20, "storm");
        Check(pill.PlayerHp > alone.PlayerHp, "the pill did nothing");
        guarded.DamagePlayer(500, "storm");
        Check(guarded.Storming && guarded.PlayerHp == guarded.Way.RescueHp, "nobody stepped in");
        guarded.DamagePlayer(500, "storm");
        Check(!guarded.Storming && guarded.FailedTrials == 1, "stepped in twice");

        World weak = AtVein(Realm.Foundation);
        weak.Grades[0] = Grade.Flawed;
        Check(weak.CanMend, "cannot be mended");
        weak.Mend();
        Check(weak.Grades[0] == Grade.Sound && !weak.CanMend && weak.Day == weak.Way.MendDays, "mending");
    }

    static void RealmsFlight()
    {
        World low = Settled(), w = Settled();
        Grow(w, Realm.Foundation);
        w.LearnOfVein(); low.LearnOfVein();
        foreach (World x in new[] { low, w }) x.PlayerPos = new Vec2(x.PlayerPos.X, tuning.WaterEdgeY - 0.5f);
        Check(!low.CanFly && w.CanFlyTo(Place.Reeds) && !w.CanFlyTo(Place.Landing), "who can fly where");
        w.FlyTo(Place.Reeds);
        Check(w.Place == Place.Reeds && w.Flew, "did not arrive");
        w.PlayerPos = new Vec2(w.PlayerPos.X, tuning.WaterEdgeY - 0.5f);
        w.FlyTo(Place.Landing);
        Check(w.AtLanding && Has(w.FerrymanMemories, "saw_flight") && w.Villagers.All(v => Has(v.Memories, "saw_flight")), "nobody looked up");
    }

    static void RealmsPlayed()
    {
        WithStore(store =>
        {
            GameFlow f = Started(store.MainPath);
            MakePeace(f);
            World w = f.World;
            w.LearnOfVein(); w.LearnOfTemple();
            w.TravelTo(Place.Reeds);
            w.Pages = World.FullPages; w.Progress = World.FullProgress;
            Whole(f.StandingLine);
            foreach (Realm to in new[] { Realm.Foundation, Realm.Core })
            {
                w.PlayerPos = w.Paths.Vein;
                f.Autopilot = Idle;
                Prepare(w);
                Whole(f.InteractPrompt);
                f.Press(GameAction.Interact);
                Equal(GameScreen.Talk, f.Screen, "the board");
                Whole(f.TalkLine);
                foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
                f.Press(GameAction.Choice1);
                while (f.Screen == GameScreen.Talk) { Whole(f.TalkLine); f.Press(w.HeartAsk == null || f.TalkOptions.Count == 2 || w.IsTrueOfPlayer(w.HeartAsk) ? GameAction.Choice1 : GameAction.Choice2); }
                Check(w.Storming && f.Screen == GameScreen.Play, "no storm");
                Whole(f.TrialLine);
                f.Press(GameAction.Save);
                Check(!File.Exists(store.MainPath) || to == Realm.Core, "saved inside a storm");
                f.Autopilot = Stormwise;
                for (int i = 0; i < 20000 && f.Screen == GameScreen.Play; i++) Frames(f, 1);
                Check(w.Realm == to && f.Screen == GameScreen.Talk, "after the storm: " + w.Realm + ", " + f.Screen);
                Whole(f.TalkLine);
                f.Press(GameAction.Interact);
                Equal(GameScreen.Play, f.Screen, "after reading");
                Whole(f.StandingLine);
                w.Circuit = Circuit.Shell;
                w.HasPill = to == Realm.Foundation;
                f.Autopilot = Idle;
                f.Press(GameAction.Save);
                Equal(f.T("ui.save.done"), f.Message, "saving");
                var g = new GameFlow(Data(), store.MainPath, "another");
                g.Press(GameAction.Load);
                Equal(SaveCodec.Write(f.Session), SaveCodec.Write(g.Session), "loaded");
                Check(g.World.Realm == to && g.World.MaxHp == w.MaxHp && g.World.Circuit == Circuit.Shell, "what came back");
                w.Progress = to == Realm.Core ? 0 : World.FullProgress;
            }
            Check(w.Heard.Contains("shard"), "nothing in the ground");
            w.Circuit = Circuit.Edge;
            w.TravelTo(Place.Landing);
            w.TravelTo(Place.Temple);
            Choose(f, Wanderer, "talk.ask.shard");
            Choose(f, Abbot, "talk.ask.matters", "talk.ask.shard_abbot");
            w.TravelTo(Place.Landing);
            Choose(f, World.FerrymanId, "talk.ask.storm");

            string text = File.ReadAllText(store.MainPath);

            // The version before this one: full of qi with nowhere to take it.
            GameFlow late = Started(Path.Combine(Path.GetDirectoryName(store.MainPath), "late.json"));
            MakePeace(late);
            late.World.LearnOfVein();
            late.World.Pages = World.FullPages; late.World.Progress = World.FullProgress;
            var map = (Dictionary<string, object>)Json.Parse(SaveCodec.Write(late.Session));
            map["schema"] = 6.0; Bodiless(map);
            Check(map.Remove("cultivation") && map.Remove("bar"), "nothing to take out");
            World before = SaveCodec.Read(Json.Write(map), tuning, wind, Folk(), Words()).World;
            Check(before.Realm == Realm.Qi && before.ReadyToAscend && before.Progress == World.FullProgress && before.MaxHp == tuning.PlayerMaxHp, "a save from before the realms");
            before.TravelTo(Place.Reeds);
            before.PlayerPos = before.Paths.Vein;
            Check(before.CanBreakThrough, "still stuck at the top");

            foreach ((string a, string b) in new[] { ("\"Core\"", "\"Nascent\""), ("\"Shell\"", "\"Sideways\"") })
            {
                Check(text.Contains(a), a + " is not in the save");
                try { SaveCodec.Read(text.Replace(a, b), tuning, wind, Folk()); } catch (DataException) { continue; }
                throw new CheckFailed("took " + b);
            }
        });
    }
}
