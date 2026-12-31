using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using VanDao.Core;

/// <summary>The stage on the plain.</summary>
static partial class CoreTests
{
    static GameFlow AtSteps(string seed = "w1", string save = "no-such-folder/slot.json", Realm realm = Realm.Qi)
    {
        GameFlow f = Field(seed, save); World w = f.World; Grow(w, realm); f.Autopilot = Idle; w.RehearseCoins(200); HushAll(f); w.RehearseStand(w.ArenaAt + new Vec2(0, -0.8f)); Frames(f, 2); HushAll(f); return f;
    }
    static GameFlow OnStage(ArenaRule rule = ArenaRule.Plain, string seed = "w1", Realm realm = Realm.Qi, bool second = false)
    {
        GameFlow f = AtSteps(seed, realm: realm); if (second) f.World.Hear("arena.visits.1"); f.World.RehearseArena(rule); Frames(f, 1); return f;
    }
    static void ToStage(GameFlow f, string thing)
    {
        World w = f.World; Shut(f); Vec2 at = thing == "door" ? World.ArenaDoor : thing.StartsWith("one.") ? World.ArenaPlaces[w.Contest.List.FindIndex(e => e.Id == thing.Substring(4)) - 1] : w.Map(Place.Arena).Points[thing];
        w.RehearseStand(at); Frames(f, 1); Equal(thing, w.ArenaThing, "in reach"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
    }
    static void OthersFight(World w) { while (w.CanWatchBout) w.RestThrough(); }
    /// <summary>One bout of the player's own, to its end. Null when it never ended.</summary>
    static bool? OwnBout(World w, Func<World, PlayerInput> hands, Action<World> watch = null)
    {
        OthersFight(w); Check(w.CanStepUp, "not my turn"); ArenaMatch m = w.Contest.Now; w.StepUp();
        for (int i = 0; i < 20000 && m.Winner == null; i++) { watch?.Invoke(w); w.Tick(hands(w)); }
        return m.Winner == null ? (bool?)null : m.Winner.IsPlayer;
    }

    static void ArenaWay()
    {
        var spots = new HashSet<string>();
        foreach (string seed in new[] { "w1", "w2", "w3", "w4", "w5", "w6" })
        {
            World x = Field(seed).World; Vec2 at = x.ArenaAt; spots.Add(at.ToString()); WildMap g = x.LandMap.Ground;
            Check(!g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 1), "inside something"); Check(g.Points.Values.Concat(g.Gates.Values).All(p => Vec2.Distance(p, at) > 4), "on top of a landmark");
            foreach (Vec2 p in new[] { x.SteleSpots(Place.Plain).man, x.SteleSpots(Place.Plain).stone }) Check(Vec2.Distance(p, at) > 3, "on the stonecutter");
            for (int i = 0; i < World.CampsInLand; i++) Check(Vec2.Distance(x.CampSpotIn(Place.Plain, i), at) > 3, "in a camp");
        }
        Check(spots.Count == 6, "always the same place");
        GameFlow f = AtSteps(); World w = f.World; Check(w.HasSeen("arena"), "nobody notices it"); Equal(World.ArenaSpot, w.WildThing, "in reach"); Check(f.Marks().Any(m => m.id == "arena" && m.seen), "not on the map"); Whole(f.T("ui.mark.arena.first"));
        while (w.ArenaOpen) w.PassDays(1); Check(w.DaysToArena > 0 && !w.CanEnterArena, "shut"); HushAll(f); w.RehearseStand(w.ArenaAt + new Vec2(0, -0.8f)); Frames(f, 1); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); int coins = w.Coins; f.TalkOptions[0].Pick(); Check(w.ArenaOpen && w.Coins == coins - w.Arena.WaitCoins, "the wait");
        HushAll(f); w.RehearseStand(w.ArenaAt + new Vec2(0, -0.8f)); Frames(f, 1); w.PlayerHp = 5; f.Press(GameAction.Interact); Whole(f.TalkLine); Say(f, "ui.arena.enter"); Frames(f, 1);
        Check(w.AtArena && w.PlayerHp == w.MaxHp && w.Contest.List.Count == 8 && w.Contest.Rule == ArenaRule.Plain && !w.IsSafePoint, "up there"); Whole(f.Message); Whole(f.ArenaLine); Whole(f.ErrandLine);
        f.Press(GameAction.Save); Equal(f.T("ui.save.arena"), f.Message, "no saving"); f.Press(GameAction.Map); Whole(f.TalkLine); f.Press(GameAction.Back); f.Press(GameAction.SlotLeft); Frames(f, 2); Equal(PlayerAction.None, w.Action, "no blade before the drum");
        foreach (string p in new[] { "drum", "roll", "bench", "door" }) { ToStage(f, p); f.Press(GameAction.Back); Vec2 at = p == "door" ? World.ArenaDoor : w.Map(Place.Arena).Points[p]; if (p == "door") continue; var way = new WayFinder(w.Map(Place.Arena), w.Floor, tuning.PlayerRadius).Find(World.ArenaDoor, at); Check(way.Count > 0 && Vec2.Distance(way[way.Count - 1], at) < 0.4f, "no way to " + p); }
        foreach (ArenaEntrant e in w.Contest.List.Skip(1).ToList()) { ToStage(f, "one." + e.Id); Whole(f.ArenaName(e.Id)); f.Press(GameAction.Back); }
        ToStage(f, "door"); int day = w.Day; Say(f, "ui.arena.leave"); Frames(f, 1); Check(w.AtPlain && w.Day == day + 1 && w.ArenaVisits == 1 && w.ArenaDone && !w.ArenaOpen && w.ArenaLast == 0 && w.Contest == null && w.ArenaRoll.Count == 1 && Vec2.Distance(w.PlayerPos, w.ArenaAt) < 2, "home again"); Whole(f.Message);
        w.PassDays(w.DaysToArena); Check(w.ArenaOpen, "the next one"); var rules = new HashSet<ArenaRule>(); for (int i = 1; i < 30; i++) rules.Add(w.RuleOf(i)); Equal(5, rules.Count, "always the same rule");
        // The book knows it.
        Shut(f); f.Press(GameAction.Log); f.TurnPage(BookPage.Open); Check(f.BookLines.Any(l => l.Id == "arena"), "not in the book: " + string.Join(",", f.BookLines.Select(l => l.Id))); f.TurnPage(BookPage.Learned); Check(f.BookLines.Any(l => l.Id == "page.arena"), "no lesson");
    }

    /// <summary>The compiler on the PC builds these tests for .NET Framework, which has no GetValueOrDefault.</summary>
    static int Got(Dictionary<string, int> from, string key) => from.TryGetValue(key, out int n) ? n : 0;
    static void ArenaBouts()
    {
        var how = new Dictionary<string, int>(); var wins = new Dictionary<string, int>(); var fights = new Dictionary<string, int>(); double secs = 0, longest = 0; int n = 0; var cast = new HashSet<string>(); int even = 0;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int k = 0; k < 20; k++)
        {
            GameFlow f = OnStage((ArenaRule)(k % 5), "b" + k, (Realm)(k % 4), k % 2 == 1); World w = f.World; ArenaDay c = w.Contest; Equal(8, c.List.Select(e => e.Id).Distinct().Count(), "eight people"); Equal(1, c.List.Count(e => e.Aches), "one hides something"); foreach (ArenaEntrant e in c.List) cast.Add(e.Id);
            Check(c.List.FindIndex(e => e.Is(ArenaDef.Second)) >= 4, "too early"); Equal(k % 2 == 1 ? 1 : -1, c.List.FindIndex(e => e.Is(ArenaDef.Boy)), "the boy");
            while (c.Phase != ArenaPhase.Over)
            {
                if (w.CanStepUp) { w.GiveIn(); continue; }
                ArenaMatch m = c.Now; if (Math.Abs(m.PayA - m.PayB) < 150) even++; w.WatchBout(); StageBout b = c.Show; int blows = 0; for (int i = 0; i < 20000 && c.Show != null; i++) { w.Tick(default); blows += w.Events.Count(e => e.Kind == EventKind.ArenaHit); }
                Check(c.Show == null && m.Winner != null, "it never ends"); Check(m.A.Read && m.B.Read, "watched"); double s = b.TimeMs / 1000.0; secs += s; longest = Math.Max(longest, s); n++; how[b.How] = Got(how, b.How) + 1; wins[m.Winner.Id] = Got(wins, m.Winner.Id) + 1; fights[m.A.Id] = Got(fights, m.A.Id) + 1; fights[m.B.Id] = Got(fights, m.B.Id) + 1;
            }
            Check(c.Rounds[2][0].Loser.Is(ArenaDef.Second), "second again: " + c.Rounds[2][0].A.Id + " " + c.Rounds[2][0].B.Id + " " + c.Champion.Id + " " + k); Check(c.Champion != null && w.ArenaRoll[0].who == c.Champion.Id, "somebody is last");
        }
        clock.Stop();
        Console.WriteLine("      (" + n + " trận, trung bình " + (secs / n).ToString("0") + " s, dài nhất " + longest.ToString("0") + " s; xong vì " + string.Join(", ", how.Select(x => x.Key + " " + x.Value)) + "; cân sức " + even + ")");
        Console.WriteLine("      (thắng: " + string.Join(", ", fights.OrderByDescending(x => Got(wins, x.Key) * 100 / x.Value).Select(x => x.Key.Replace("hand.", "") + " " + Got(wins, x.Key) + "/" + x.Value)) + ")");
        Check(secs / n > 8 && secs / n < 45, "dull: " + secs / n); Check(Got(how, "time") * 10 < n, "nobody wins"); Check(cast.Count(x => x.StartsWith("hand.")) == 9, "somebody never comes");
        // Watched or slept through, it ends the same way.
        foreach (string seed in new[] { "b1", "b2" }) { World a = OnStage(ArenaRule.Plain, seed).World, b = OnStage(ArenaRule.Plain, seed).World; ArenaMatch ma = a.Contest.Now, mb = b.Contest.Now; a.RestThrough(); b.WatchBout(); while (b.Contest.Show != null) b.Tick(default); Equal(ma.Winner.Id, mb.Winner.Id, "another end"); Equal(ma.Winner.Fit, mb.Winner.Fit, "another wound"); }
        var t = System.Diagnostics.Stopwatch.StartNew(); GameFlow g = AtSteps("speed"); t.Restart(); g.World.RehearseArena(); double ms = t.Elapsed.TotalMilliseconds; Console.WriteLine("      (vào đài tính " + ms.ToString("0") + " ms)"); Check(ms < 400, "a long wait at the door: " + ms);
    }

    static void ArenaHands()
    {
        foreach (Realm r in new[] { Realm.Qi, Realm.Foundation, Realm.Core, Realm.Soul })
        {
            int[] good = new int[4], slow = new int[4]; double secs = 0; int bouts = 0, still = 0; double left = 0; var ends = new Dictionary<string, int>();
            int Meeting(Func<World, PlayerInput> hands, string seed, ArenaRule rule, bool watch)
            {
                World w = OnStage(rule, seed, r).World; ArenaDay c = w.Contest;
                while (c.Phase != ArenaPhase.Over && !c.Me.Out)
                {
                    if (watch) while (w.CanWatchBout) { w.WatchBout(); w.LookAway(); }
                    long from = w.TimeMs; bool? won = OwnBout(w, x => x.FoeOpen ? hands(x) : hands(x)); Check(won != null, "it never ends"); secs += (w.TimeMs - from) / 1000.0; bouts++; string e = (won == true ? "+" : "-") + c.Rounds.SelectMany(x => x).Last(m => m.Mine && m.Winner != null).How; ends[e] = Got(ends, e) + 1; left += w.PlayerHp / (double)w.MaxHp;
                }
                return c.Me.Wins;
            }
            for (int i = 0; i < 7; i++) { good[Meeting(Sparrer(200, i, 6), "h" + i, (ArenaRule)(i % 5), true)]++; slow[Meeting(Sparrer(330, i, 25), "h" + i, (ArenaRule)(i % 5), false)]++; if (i < 2) still += Meeting(Idle, "h" + i, (ArenaRule)i, false); }
            Console.WriteLine("      (" + r + ": số trận thắng 0/1/2/3, tay khá " + string.Join("/", good) + ", tay chậm " + string.Join("/", slow) + "; đứng yên thắng " + still + "; mỗi trận " + (secs / bouts).ToString("0") + " s, còn " + (100 * left / bouts).ToString("0") + "% máu; xong vì " + string.Join(", ", ends.Select(x => x.Key + " " + x.Value)) + ")");
            Check(still == 0, "standing still wins"); Check(good[3] >= 4 && slow[3] < 7 || r == Realm.Core && good[3] >= 4, "nobody ever wins at " + r); Check(good[1] * 1 + good[2] * 2 + good[3] * 3 >= slow[1] + slow[2] * 2 + slow[3] * 3, "skill is worth nothing");
        }
    }
    /// <summary>Round after round without a blow, up to the last two.</summary>
    static GameFlow LastTwo(string seed = "w1", bool visited = true)
    {
        GameFlow f = OnStage(ArenaRule.Plain, seed, Realm.Qi, visited); World w = f.World;
        while (w.Contest.Round < 2) { if (w.CanStepUp) { w.StepUp(); w.RehearseBoutEnd(); } else w.RestThrough(); }
        Check(w.CanStepUp && w.Contest.Now.Foe.Is(ArenaDef.Second), "who else"); return f;
    }

    static void ArenaRules()
    {
        // Out of the ring twice is lost, and it takes a moment.
        GameFlow f = OnStage(); World w = f.World; OthersFight(w); w.StepUp(); ArenaDay c = w.Contest; ArenaMatch m = c.Now; Check(Vec2.Distance(w.PlayerPos, World.RingAt) < 3 && w.InTrial && w.ArenaFoe == m.Foe, "on the line"); Whole(f.TrialLine); Whole(f.ErrandLine ?? "x"); w.LeaveArena(); Check(w.AtArena, "nobody walks out of a bout");
        w.PlayerPos = World.RingAt + new Vec2(-w.Arena.Radius - 0.6f, 0); w.Tick(default); Check(w.OutShare > 0 && c.MyOuts == 0, "at once"); Whole(f.TrialLine); w.PlayerPos = World.RingAt; for (int i = 0; i < 40; i++) w.Tick(default); Equal(0f, w.OutShare, "back in time");
        for (int k = 1; k <= 2; k++) { for (int i = 0; i < 200 && c.MyOuts < k && m.Winner == null; i++) { w.PlayerPos = World.RingAt + new Vec2(-w.Arena.Radius - 0.6f, 0); w.PlayerHp = w.MaxHp; w.Tick(default); } Equal(k, c.MyOuts, "out"); }
        Check(m.Winner == m.Foe && m.How == "out" && c.Me.Out && !w.InTrial && !w.CanStepUp, "lost"); Whole(f.Message ?? "x"); Check(w.PlayerHp >= w.MaxHp / 4, "carried off"); while (c.Phase != ArenaPhase.Over) w.RestThrough(); w.LeaveArena(); Check(w.AtPlain && w.PlayerAlive, "alive");
        // Five touches, and a long blade counts no more than a short one.
        w = OnStage(ArenaRule.Touch).World; OthersFight(w); w.StepUp(); m = w.Contest.Now; for (int i = 0; i < 4000 && m.Winner == null; i++) { if (i % 80 == 0) w.DamageShade(1); w.PlayerHp = w.MaxHp; w.Tick(default); } Check(m.Winner != null && m.How == "touch" && w.TimeMs > 0, "five are enough: " + m.How);
        // Wind: told beforehand, moves both, and never without the rule.
        w = OnStage(ArenaRule.Wind).World; OthersFight(w); w.StepUp(); bool told = false, blew = false, early = false; Vec2 at = Vec2.Zero; float moved = 0; for (int i = 0; i < 900 && w.InTrial; i++) { w.PlayerHp = w.MaxHp; if (w.GustNow >= 0 && w.GustNow < 2) told = true; if (w.GustNow == 2) { if (!told) early = true; if (!blew) at = w.PlayerPos; blew = true; } w.Tick(default); if (blew) moved = Math.Max(moved, Vec2.Distance(at, w.PlayerPos)); if (blew && w.GustNow < 0) break; } Check(told && blew && !early && moved > 0.8f, "no wind: " + told + blew + early + moved); w = OnStage().World; OthersFight(w); w.StepUp(); for (int i = 0; i < 900; i++) { w.PlayerHp = w.MaxHp; w.Tick(default); Check(w.GustNow < 0, "wind without a rule"); }
        // Posts stand, a narrow ring is narrow, and every ring draws in.
        Equal(4, OnStage(ArenaRule.Posts).World.ArenaPosts.Count, "posts"); Equal(0, OnStage().World.ArenaPosts.Count, "no posts"); ArenaDef d = w.Arena; Check(d.RadiusAt(ArenaRule.Narrow, 0) < d.RadiusAt(ArenaRule.Plain, 0) && d.RadiusAt(ArenaRule.Plain, d.HoldMs + d.ShrinkMs) == d.LeastRadius, "the ring");
        // Whoever was watched is slower in one's eyes.
        int Slowest(bool watch) { World x = OnStage(seed: "read").World; ArenaDay y = x.Contest; if (watch) y.List.ForEach(e => e.Read = true); OthersFight(x); x.StepUp(); int all = 0; for (int i = 0; i < 1500 && x.InTrial; i++) { x.PlayerHp = x.MaxHp; if (x.Shade == ShadePhase.Telegraph && x.FoeArt == null) all = Math.Max(all, x.Foe.TelegraphMs); x.Tick(default); } return all; } Check(Slowest(true) > Slowest(false), "watching teaches nothing");
        // Wounds go along, a rest mends more than looking on.
        World a = OnStage(seed: "rest").World, b = OnStage(seed: "rest").World; a.PlayerHp = b.PlayerHp = 20; a.RestThrough(); b.WatchBout(); b.LookAway(); Check(a.PlayerHp > b.PlayerHp && b.PlayerHp > 20, "rest is worth nothing");
        // Won bouts teach, but not without end.
        w = OnStage().World; int before = w.Progress; OthersFight(w); w.StepUp(); w.RehearseBoutEnd(); Check(w.Progress > before, "nothing learned");
        // Nothing on this stage is as good as a fall outside: the days go on, one a meeting.
        w = OnStage(seed: "none").World; int day = w.Day; w.LeaveArena(); Equal(day + 1, w.Day, "a day"); Check(w.ArenaRoll.Count == 1 && w.Coins == 200, "no purse for walking out");
    }

    static void ArenaBets()
    {
        int blind = 0, blindIn = 0, knows = 0, knowsIn = 0; ArenaDef d = null;
        for (int k = 0; k < 70; k++)
        {
            World w = OnStage((ArenaRule)(k % 5), "bet" + k, (Realm)(k % 4)).World; d = w.Arena; w.RehearseCoins(1000);
            while (w.CanWatchBout && w.Contest.Round == 0)
            {
                ArenaMatch m = w.Contest.Now; ArenaEntrant sore = m.A.Aches ? m.A : m.B.Aches ? m.B : null, on = sore == null ? k % 2 == 0 ? m.A : m.B : sore == m.A ? m.B : m.A; Check(m.PayA >= 105 && m.PayB >= 105, "nobody pays that"); int at = w.Coins; w.Stake(on, 20); Equal(at - 20, w.Coins, "paid"); w.Stake(on, 20); Equal(at - 20, w.Coins, "one bet a bout"); w.RestThrough(); int back = w.Coins - at; Equal(m.Winner == on, back > 0, "who was right");
                if (sore == null) { blind += back; blindIn += 20; } else { knows += back; knowsIn += 20; }
            }
        }
        Console.WriteLine("      (đặt mò: " + (100 * blind / blindIn) + "% mỗi đồng, biết ai đang giấu chỗ đau: " + (100 * knows / knowsIn) + "%)"); Check(blind * 100 < blindIn * 15, "money out of nothing"); Check(knows * 100 / knowsIn > blind * 100 / blindIn, "listening is worth nothing");
        GameFlow f = OnStage(); World x = f.World; ToStage(f, "drum"); Say(f, "ui.arena.bet"); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); Whole(f.TalkLine); f.TalkOptions[0].Pick(); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); f.TalkOptions[0].Pick(); Whole(f.TalkLine); Check(x.Contest.Now.Stake == d.Stakes[0], "through the boards"); f.Press(GameAction.Back); x.RehearseCoins(0); Check(!x.CanStake(5), "with an empty purse");
        ToStage(f, "drum"); Say(f, "ui.arena.watch"); Frames(f, 30); Equal(ArenaPhase.Watch, x.Contest.Phase, "watching"); Whole(f.InteractPrompt); Whole(f.ErrandLine); Check(Vec2.Distance(x.PlayerPos, World.RingAt) > x.Arena.Radius, "in the way"); f.Press(GameAction.Interact); Frames(f, 1); Check(x.Contest.Show == null, "skipped"); Whole(f.Message);
    }

    static void ArenaPrizes()
    {
        GameFlow f = LastTwo(); World w = f.World; int coins = w.Coins; w.StepUp(); w.RehearseBoutEnd(); Frames(f, 1); Check(w.Contest.Phase == ArenaPhase.Over && w.Contest.Champion.IsPlayer && w.ArenaTitles == 1 && w.ArenaLast == 3 && w.Coins == coins + w.Arena.Purses[2], "last one standing"); Whole(f.Message); Whole(f.ErrandLine);
        ToStage(f, "drum"); Say(f, "ui.arena.prize"); Equal(w.Arena.Prizes.Count + 1, f.TalkOptions.Count, "what lies there"); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); f.TalkOptions[0].Pick(); Whole(f.TalkLine); Say(f, "ui.arena.prize.take"); Check(w.Bag.Exists(i => i.Def.Id == w.Arena.Prizes[0] && i.How == "won") && !w.CanTakePrize && w.PrizesLeft.Count == 3, "one of them"); Shut(f); ToStage(f, "roll"); f.Press(GameAction.Back); ToStage(f, "door"); Say(f, "ui.arena.leave"); Frames(f, 1); Check(w.AtPlain && w.ArenaRoll[0].who == World.PlayerId, "on the roll"); Whole(f.Message);
        for (int i = 1; i < 8; i++) { w.Day += w.Arena.EveryDays; w.RehearseArena(); while (w.Contest.Phase != ArenaPhase.Over) if (w.CanStepUp) { w.StepUp(); w.RehearseBoutEnd(); } else w.RestThrough(); if (w.PrizesLeft.Count > 0) Check(w.TakePrize(w.PrizesLeft[0]) != null, "another"); else Check(!w.CanTakePrize, "nothing left"); w.LeaveArena(); }
        Equal(5, w.ArenaRoll.Count, "the roll is not endless"); Equal(8, w.ArenaTitles, "titles"); Equal(0, w.PrizesLeft.Count, "all of it"); Check(w.Heard.Count(x => x.StartsWith("arena.")) < 40, "too much to remember: " + w.Heard.Count(x => x.StartsWith("arena.")));
        foreach (string trade in new[] { "noodle", "healer", "porter", "dikekeeper" }) foreach (string how in new[] { "none", "some", "won" }) Whole(f.T("talk." + trade + ".arena_" + how));
        HushAll(f); if (w.Plain.People.Any(v => v.Trade == "noodle")) { Whole(Ask(f, "noodle", "talk.ask.arena_won")); }
    }

    static void ArenaBoy()
    {
        string boy = "one.hand." + ArenaDef.Boy; var ends = new Dictionary<string, bool> { ["gave"] = true, ["broke"] = false, ["fair"] = true, ["lost"] = true };
        foreach (string way in ends.Keys)
        {
            GameFlow f = OnStage(second: true); World w = f.World; Check(w.Contest.List[1].Is(ArenaDef.Boy), "he does not come"); OthersFight(w); Check(w.BoyPleads, "he does not ask"); ToStage(f, boy); Say(f, way == "gave" || way == "broke" ? "ui.arena.one.boy.do_yes" : "ui.arena.one.boy.do_no"); Whole(f.TalkLine); Shut(f); Equal(way == "gave" || way == "broke", w.Contest.Promised, "his word");
            w.StepUp(); if (way == "gave" || way == "lost") { w.PlayerHp = 1; for (int i = 0; i < 20000 && w.InTrial; i++) w.Tick(default); } else w.RehearseBoutEnd(); Equal(way, w.BoyWay, "what became of it"); ToStage(f, boy); f.Press(GameAction.Back); while (w.Contest.Phase != ArenaPhase.Over) if (w.CanStepUp) w.GiveIn(); else w.RestThrough(); w.LeaveArena();
            w.Day += w.Arena.EveryDays; w.RehearseArena(); Frames(f, 1); int bag = w.Bag.Count; ToStage(f, boy); Say(f, way == "gave" ? "ui.arena.one.boy.do_admit" : "ui.arena.one.boy.do_back"); Whole(f.TalkLine); Equal(ends[way], w.Bag.Count > bag, "what he gives for " + way); w.LeaveArena(); w.Day += w.Arena.EveryDays; w.RehearseArena(); Check(!w.Contest.List.Exists(e => e.Is(ArenaDef.Boy)) && w.Contest.List.Count == 8, "he is grown");
        }
        { GameFlow f = OnStage(second: true); World w = f.World; f.World.Hear("arena.boy.gave"); int bag = w.Bag.Count; ToStage(f, boy); Say(f, "ui.arena.one.boy.do_deny"); Whole(f.TalkLine); Equal(bag, w.Bag.Count, "a lie earns nothing"); }
        Check(!OnStage().World.Contest.List.Exists(e => e.Is(ArenaDef.Boy)), "too early");
    }

    static void ArenaDrum()
    {
        // He lowers his arms at half. Struck then, it is over.
        GameFlow f = LastTwo(); World w = f.World; w.StepUp(); w.RehearseArenaBlow(w.Foe.Hp / 2); w.Tick(default); for (int i = 0; i < 300 && !w.FoeOpen; i++) { w.PlayerHp = w.MaxHp; w.Tick(default); } Check(w.FoeOpen, "he does not"); Whole(f.TrialLine); int hp = w.PlayerHp; for (int i = 0; i < 100; i++) w.Tick(default); Check(w.FoeOpen && w.PlayerHp == hp, "he strikes all the same"); w.DamageShade(50); w.Tick(default); Frames(f, 1); Check(w.Contest.Champion.IsPlayer && w.Heard.Contains("arena.struck") && !w.Heard.Contains("arena.waited"), "over"); w.LeaveArena();
        // Let pass, he stands up, and then he talks.
        w.Day += w.Arena.EveryDays; w.RehearseArena(ArenaRule.Plain); while (w.Contest.Round < 2) if (w.CanStepUp) { w.StepUp(); w.RehearseBoutEnd(); } else w.RestThrough(); w.StepUp(); w.RehearseArenaBlow(w.Foe.Hp / 2); for (int i = 0; i < 600 && !w.Heard.Contains("arena.waited"); i++) { w.PlayerHp = w.MaxHp; w.Tick(default); } Check(w.Heard.Contains("arena.waited") && !w.FoeOpen && w.InTrial && w.ShadeHp * 2 > w.Foe.Hp, "he gets up"); for (int i = 0; i < 3000 && w.InTrial; i++) { w.PlayerHp = w.MaxHp; w.Tick(default); Check(!w.FoeOpen, "twice"); } if (w.InTrial) w.RehearseBoutEnd(); Frames(f, 1);
        Check(w.CanHearHim && w.CanHearHer && !w.CanEndDrum, "both would talk"); ToStage(f, "one.hand.second"); Say(f, "ui.arena.one.second.do_his"); Whole(f.TalkLine); Check(w.Heard.Contains("arena.his"), "his half"); Check(!w.CanEndDrum, "only one"); f.Press(GameAction.Back); ToStage(f, "drum"); Say(f, "ui.arena.drum.do_hers"); Whole(f.TalkLine); f.Press(GameAction.Back); Check(w.CanEndDrum, "both halves");
        foreach (string how in new[] { "told", "kept", "named" })
        {
            GameFlow g = LastTwo("end" + how); World x = g.World; x.Hear("arena.his"); x.Hear("arena.hers"); x.StepUp(); x.RehearseBoutEnd(); int bag = x.Bag.Count; ToStage(g, "drum"); Say(g, "ui.arena.end.ask"); Whole(g.TalkLine); foreach (TalkOption o in g.TalkOptions) Whole(o.Text); Say(g, "ui.arena.end.do_" + how); Whole(g.TalkLine); Equal(how, x.DrumEnd, "the end"); Equal(bag + 1, x.Bag.Count, "what is left of it"); Shut(g); ToStage(g, "drum"); Say(g, "ui.arena.drum.do_after"); Whole(g.TalkLine); Shut(g); ToStage(g, "roll"); Shut(g); x.LeaveArena();
            x.Day += x.Arena.EveryDays; x.RehearseArena(); Equal(how != "named", x.Contest.List.Exists(e => e.Is(ArenaDef.Second)), "is he there"); Equal(8, x.Contest.List.Count, "eight"); if (how != "named") { ToStage(g, "one.hand.second"); Shut(g); } if (how == "told") { while (x.Contest.Round < 2) if (x.CanStepUp) { x.StepUp(); x.RehearseBoutEnd(); } else x.RestThrough(); if (x.Contest.Now.Foe.Is(ArenaDef.Second)) { x.StepUp(); x.RehearseArenaBlow(x.Foe.Hp / 2); for (int i = 0; i < 400 && x.InTrial; i++) { x.PlayerHp = x.MaxHp; x.Tick(default); Check(!x.FoeOpen, "still"); } } }
        }
        // The other way round: seen from the benches, read on the board.
        f = OnStage(); w = f.World; while (w.Contest.Phase != ArenaPhase.Over) if (w.CanStepUp) w.GiveIn(); else { w.WatchBout(); while (w.Contest.Show != null) { w.Tick(default); } } Check(w.Heard.Contains("arena.beat") && w.Heard.Contains("arena.open"), "nobody noticed"); Check(!w.CanHearHer, "without the board"); ToStage(f, "roll"); Shut(f); Check(w.CanHearHer && !w.CanHearHim, "hers first"); ToStage(f, "drum"); Say(f, "ui.arena.drum.do_hers"); Shut(f); Check(w.CanHearHim, "then his"); ToStage(f, "one.hand.second"); Say(f, "ui.arena.one.second.do_his"); Whole(f.TalkLine);
        // Years later there is somebody else.
        foreach (bool boy in new[] { false, true }) { f = AtSteps("late"); w = f.World; if (boy) { w.Hear("arena.boy.fair"); w.Hear("arena.boy.done"); } w.Hear("arena.visits.1"); w.Day += 30 * World.YearDays; Equal("late", w.DrumEnd, "too late"); w.RehearseArena(); Check(!w.Contest.List.Exists(e => e.Is(ArenaDef.Second) || e.Is(ArenaDef.Boy)) && w.Contest.List.Count == 8, "who is left"); ToStage(f, "drum"); Say(f, "ui.arena.drum.do_after"); Whole(f.TalkLine); Shut(f); ToStage(f, "roll"); }
    }

    static void ArenaSaved() => WithStore(store =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v39.json"), store.MainPath, true); // written by a version before
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.ArenaVisits == 0 && w.DrumEnd == null && w.ArenaRoll.Count == 0, "a stage nobody was on");
        f = AtSteps("w1", store.MainPath); w = f.World; w.RehearseArena(); while (w.Contest.Phase != ArenaPhase.Over) if (w.CanStepUp) { w.StepUp(); w.RehearseBoutEnd(); } else w.RestThrough(); w.TakePrize(w.Arena.Prizes[1]); w.Hear("arena.his"); w.LeaveArena(); HushAll(f); Settle(f); w.GreatHere.At = Vec2.Zero; Vec2 at = w.ArenaAt; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving"); string text = File.ReadAllText(store.MainPath);
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); World v = f.World; Check(v.ArenaTitles == 1 && v.ArenaVisits == 1 && v.ArenaRoll[0].who == World.PlayerId && v.PrizesLeft.Count == 3 && v.ArenaDone && v.Heard.Contains("arena.his") && v.Bag.Exists(i => i.How == "won"), "forgotten"); Equal(at.ToString(), v.ArenaAt.ToString(), "it has moved"); Equal(text, SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), "changed");
    });

    static void ArenaData()
    {
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"outMs\": 700", "\"outMs\": 705", "half a tick"); Bad("\"purses\": [3, 8, 20]", "\"purses\": [3, 8]", "a round short"); Bad("\"id\": \"hand.monk\"", "\"id\": \"hand.nun\"", "somebody else"); Bad("\"id\": \"boy\", \"element\"", "\"id\": \"girl\", \"element\"", "nobody to ask"); Bad("\"id\": \"monk\", \"element\": \"Earth\"", "\"id\": \"monk\", \"element\": \"Dust\"", "no such element"); Bad("\"gustEveryMs\": 7000", "\"gustEveryMs\": 1500", "it never stops");
        FolkCatalog folk = FolkCatalog.Parse(json.Replace("\"charm.bamboowhistle\"", "\"charm.dragon\""), tuning, Words()); Throws<DataException>(() => ItemCatalog.Parse(Data().Items, tuning, folk), "a thing nobody made");
        World w = OnStage().World; string drawn = File.ReadAllText(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")); foreach (string k in "ground_arena arena_drum arena_roll arena_bench arena_post arena_flag arena_cloth arena_stage".Split(' ').Concat(w.Arena.Items.Select(i => "item_" + i.Replace('.', '_')))) Check(drawn.Contains("\"" + k + "\""), "not drawn: " + k);
        string code = File.ReadAllText(Path.Combine(dataDir, "..", "Core", "ArenaTalk.cs")), words = File.ReadAllText(Path.Combine(dataDir, "text.vi.json")); foreach (Match m in Regex.Matches(code, "\"((?:ui|talk)\\.[a-z_0-9.]+[a-z0-9])\"")) if (!code.Contains(m.Value + " +")) Check(words.Contains("\"" + m.Groups[1].Value + "\":"), "no words: " + m.Groups[1].Value);
        void Has(string start, string ends) { foreach (string k in ends.Split(' ')) Check(words.Contains("\"" + start + k + "\":"), "no words: " + start + k); }
        foreach (ArenaHand h in w.Arena.Hands) { Has("ui.arena.who.", h.Id); Has("ui.arena.one." + h.Id, ".look .text .next .out"); if (h.Id != ArenaDef.Boy && h.Id != ArenaDef.Second) Has("ui.arena.one." + h.Id, ".ache"); }
        Has("ui.arena.guest", ".text .next .out .ache"); Has("ui.arena.rule.", "plain narrow posts touch wind"); Has("ui.arena.hint.", "plain narrow posts touch wind"); Has("ui.arena.round_", "0 1 2"); Has("ui.arena.say.", "round_1 round_2 won lost struck given down out_twice touch time beat out_player out_foe paid_won paid_lost"); Has("ui.arena.roll.second_", "told kept named late"); Has("ui.arena.gate.end_", "told kept named late"); Has("ui.arena.drum.after_", "told kept named boy heir"); Has("ui.arena.end.", "told kept named do_told do_kept do_named"); Has("ui.arena.one.second.", "told kept known his his_told open open_struck"); foreach (string x in new[] { "gave", "broke", "fair", "lost" }) Has("ui.arena.one.boy.", "after_" + x + " again_" + x); Has("ui.arena.one.boy.back_", "broke fair lost");
    }
}
