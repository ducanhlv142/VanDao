using System;
using System.Collections.Generic;
using System.Linq;
using VanDao.Core;

/// <summary>How long the way up is with everything there is on it, and that nobody gets there by doing one thing over and over.</summary>
static partial class CoreTests
{
    static readonly Realm[] Climbing = { Realm.Qi, Realm.Foundation, Realm.Core, Realm.Soul };

    /// <summary>How often one thing has to be done, by itself, until a realm is full. The most counted is 400.</summary>
    static int Alone(World w, Realm r, Action<World> act, out int days, out int coins)
    {
        w.Realm = r; w.Pages = World.FullPages; w.Progress = 0; w.Growth.Clear(); w.Coins = 1000000; w.Years = 5000; w.Toxin = 0;
        int n = 0, day = w.Day;
        while (w.Progress < World.FullProgress && n < 400) { act(w); n++; }
        days = w.Day - day; coins = 1000000 - w.Coins; return n;
    }

    static World Cushion() => Inside("w1", x => x.Hear("seeker_in")).World;
    static void SwallowOne(World w)
    {
        w.Gain("pill.origin", "found", null); Item i = w.Bag[w.Bag.Count - 1]; i.Turns = 3;
        while (w.WhyNotSwallow(i) == "toxin") w.PassDays(1);
        w.Swallow(i);
    }

    static void PaceOneWay()
    {
        World w = Cushion();
        var ways = new (string what, Action<World> act)[] { ("sitting", x => x.SitInCave()), ("pills", SwallowOne), ("sand", x => x.Grow("insight", x.GiftOf(x.Dreams.Practice))), ("stones", x => x.Grow("deed", x.GiftOf(x.Market.Practice))) };
        foreach (var (what, act) in ways)
        {
            int last = 0; string said = "";
            foreach (Realm r in Climbing) { int n = Alone(w, r, act, out _, out _); said += " " + n; Check(n > last || n == 400, what + " gets quicker at " + r + ":" + said); if (r > Realm.Qi) Check(n >= 60, "only " + what + " is enough at " + r + ":" + said); last = n; }
            Console.WriteLine("      (chỉ " + what + ", số lần tới khi đầy:" + said + ")");
        }
        Check(Alone(w, Realm.Qi, x => x.SitInCave(), out _, out _) < 15, "the first gate opens to whoever only sits");

        // A shut door takes nobody further than sitting does, however long it stays shut.
        foreach (Realm r in new[] { Realm.Foundation, Realm.Core, Realm.Soul }) foreach (int years in World.Spans)
        {
            World x = Cushion(); x.Realm = r; x.Progress = 0; x.Growth.Clear(); x.Years = 5000; x.Seclude(years, false); int first = x.Progress;
            Check(first <= x.EndOf("sit") && first > x.EndOf("sit") * 9 / 10, years + " years at " + r + ": " + first); x.Seclude(years, false); Check(x.Progress <= x.EndOf("sit"), "and again: " + x.Progress);
        }

        // The board on the cushion says so beforehand, and the page counts a part of a hundredth.
        GameFlow f = Inside("w1", x => x.Hear("seeker_in")); World at = f.World; at.Realm = Realm.Core; at.Progress = 0; at.Growth.Clear(); Stand(f, at.Map(Place.Cave).Points["seat"]);
        f.Press(GameAction.Interact); Choose(f, "ui.seat.seclude"); Whole(f.TalkLine); Check(f.TalkLine.Contains(f.T("ui.seclude.most").Replace("{0}", "50")), "how far: " + f.TalkLine); CloseBoard(f);
        at.Grow("sit", World.FullProgress); f.Press(GameAction.Interact); Choose(f, "ui.seat.seclude"); Check(f.TalkLine.Contains(f.T("ui.seclude.worn")), "dry: " + f.TalkLine); CloseBoard(f);
        at.Realm = Realm.Soul; at.Gain("pill.origin", "found", null); at.Bag[at.Bag.Count - 1].Turns = 3; Check(f.EffectsOf(at.Bag[at.Bag.Count - 1]).Exists(x => x.Contains("3,6%")), "a pill at that height");

        // The same thing is worth less the higher one stands, and the page says which way has run dry.
        foreach (Realm r in Climbing.Skip(1)) { w.Realm = r; int here = w.GiftOf(10); w.Realm = r - 1; Check(here > 0 && here < w.GiftOf(10), "worth as much at " + r); }
    }

    /// <summary>A life that does a bit of everything: more to do in every realm than in the one before, and never too much.</summary>
    static void PaceAllWays()
    {
        World w = Cushion(); GatesDef g = w.Way.Gates; string said = ""; int last = 0;
        foreach (Realm r in Climbing)
        {
            w.Realm = r; w.Progress = 0; w.Growth.Clear(); int percent = w.Way.Realms[(int)r].PracticePercent, n = 0;
            var round = new (string way, int milli)[] { ("sit", w.Veins.Density * w.Veins.SitDays * 10 * percent), ("fight", g.BoutGain * 10 * percent), ("insight", g.InsightGain * 10 * percent), ("deed", w.GiftOf(6)), ("pill", w.GiftOf(6)), ("craft", (g.CraftGain + 2 * g.CraftTurnGain) * 10 * percent), ("talk", g.TalkGain * 10 * percent), ("teach", g.LessonGain * 10 * percent), ("deed", g.HelpGain * 10 * percent) };
            for (; w.Progress < World.FullProgress && n < 400; n++) w.Grow(round[n % round.Length].way, round[n % round.Length].milli);
            Check(n > last && n <= 50, "deeds at " + r + ": " + n + " after " + last); Equal(3, w.RootLevel, "stands deep"); last = n; said += " " + n;
        }
        Console.WriteLine("      (đi đủ đường, số việc mỗi cảnh:" + said + ")");
    }

    /// <summary>How many of the others stand in each realm after so many years, on average, with every land open.</summary>
    static double[] FellowsAfter(int years, int worlds, out double gone)
    {
        var by = new double[5]; gone = 0;
        for (int s = 0; s < worlds; s++)
        {
            World w = Field("pace" + s).World; Grow(w, Realm.Foundation); w.Years = 5000;
            foreach (Place land in new[] { Place.Coast, Place.Town, Place.Sky, Place.Mount, Place.Nether }) w.StateOf(land).Explore(new Vec2(20, 20), 6);
            for (int d = 0; d < 40 + years * 360; d += 40) w.PassDays(40);
            foreach (Fellow f in w.Fellows) if (f.Gone) gone += 1.0 / worlds; else by[w.StageOfPerson(f.Def.Person.Id) / 100] += 1.0 / worlds;
        }
        return by;
    }

    static void PaceOthers()
    {
        foreach (int years in new[] { 1, 10, 30 })
        {
            double[] by = FellowsAfter(years, 6, out double gone); string said = string.Join(" ", by.Select(x => x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)));
            Console.WriteLine("      (sau " + years + " năm, số đồng đạo theo cảnh giới: " + said + ", đã khuất " + gone.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ")");
            Check(by[0] >= 1, "nobody begins any more after " + years + " years: " + said); Check(by[0] + by[1] > by[2] + by[3] + by[4] && by[1] > by[2] && by[2] >= by[3] - 0.5, "more above than below after " + years + " years: " + said);
        }
        // Somebody an older book let climb higher keeps what they reached.
        World w = Field("w1").World; w.PassDays(20); Fellow f = w.Fellows[0]; f.Base = 420; f.From = w.Day; Equal(420, w.StageOfPerson(f.Def.Person.Id), "fell back");
    }

    static void PaceSample()
    {
        void Row(string what, World w, Action<World> act)
        {
            string s = what.PadRight(22);
            foreach (Realm r in Climbing) { int n = Alone(w, r, act, out int d, out int c); s += (n == 400 ? "never(" + w.Progress / 1000 + "%)" : n + "x " + d + "d " + c + "c").PadRight(22); }
            Console.WriteLine(s);
        }
        World Cave() => Inside("w1", x => { x.Hear("seeker_in"); }).World;
        World cave = Cave();
        Row("sit in the cave", cave, w => w.SitInCave());
        World shut = Cave();
        Row("a year shut in", shut, w => { w.LongestRetreat = 0; w.Seclude(1, false); });
        if (shut.Way != null) Row("ten years shut in", Cave(), w => { if (w.Realm == Realm.Qi) w.Seclude(1, false); else w.Seclude(10, false); });
        Row("pills of three turns", cave, w => { w.Gain("pill.origin", "found", null); w.Bag[w.Bag.Count - 1].Turns = 3; Item i = w.Bag[w.Bag.Count - 1]; while (w.WhyNotSwallow(i) == "toxin") w.PassDays(1); w.Swallow(i); });
        Row("sand, 12 a time", cave, w => w.Grow("insight", w.GiftOf(w.Dreams.Practice)));
        Row("clean stones", cave, w => w.Grow("deed", w.GiftOf(w.Market.Practice)));
        Row("road, 7 on average", cave, w => w.Grow("deed", w.GiftOf(7)));

        foreach (Realm r in Climbing)
        {
            cave.Realm = r; int p = cave.Way.Realms[(int)r].PracticePercent; GatesDef g = cave.Way.Gates;
            Console.WriteLine(r + " one time, hundredths: " + string.Join("  ", new (string, int)[] { ("cave", 21), ("eye", 18), ("room", 12), ("great", 30), ("keeper", 16), ("bout", g.BoutGain), ("insight", g.InsightGain), ("ripe", g.RipeGain), ("help", g.HelpGain), ("lesson", g.LessonGain), ("sect", g.SectGain), ("talk", g.TalkGain), ("brew3", g.CraftGain + 3 * g.CraftTurnGain) }.Select(x => x.Item1 + " " + (x.Item2 * p / 100.0).ToString("0.0"))));
        }

        foreach (int years in new[] { 0, 1, 3, 10, 30, 60, 100, 300 }) Console.WriteLine("after " + years + " years: " + string.Join(" ", FellowsAfter(years, 6, out double gone).Select(n => n.ToString("0.0"))) + "  gone " + gone.ToString("0.0"));
    }
}
