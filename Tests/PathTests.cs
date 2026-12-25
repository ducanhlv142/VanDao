using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    const string Abbot = "npc.tho_dang.abbot", Novice = "npc.tho_dang.novice", Wanderer = "npc.tho_dang.wanderer";

    static World Settled(string seed = "p1")
    {
        World w = New();
        w.Settle(Folk());
        w.Seed = seed;
        w.Duelist = DuelistState.Peace;
        w.LearnOfTemple();
        return w;
    }

    /// <summary>Picks by the start of an answer, for those with prices in them.</summary>
    static string Choose(GameFlow f, string who, params string[] options)
    {
        Vec2 at = who == World.FerrymanId ? tuning.FerrymanSpot : f.World.PersonOf(who).Position;
        Walk(f, at + new Vec2(at.X < 1.5f ? 0.7f : -0.4f, at.Y > 1.2f ? -0.9f : 0.7f));
        f.Autopilot = Idle;
        Equal(who, f.World.TalkPartner, "who would answer");
        f.Press(GameAction.Interact);
        string line = null;
        foreach (string option in options)
        {
            Check(f.TalkOptions.Count <= 6, "more answers than keys");
            string start = f.T(option).Split('{')[0];
            int n = f.TalkOptions.ToList().FindIndex(o => o.Text.StartsWith(start));
            Check(n >= 0, option + " was not offered, only: " + string.Join(" / ", f.TalkOptions.Select(o => o.Text)));
            f.Press(GameAction.Choice1 + n);
            line = f.TalkLine;
            if (f.Screen == GameScreen.Talk) Check(!line.Contains("{") && !line.Contains("["), "unfinished line: " + line);
        }
        if (f.Screen == GameScreen.Talk) f.Press(GameAction.Interact);
        return line;
    }

    static bool Offered(GameFlow f, string who, string option)
    {
        Ask(f, who);
        f.Press(GameAction.Interact);
        Equal(GameScreen.Talk, f.Screen, "screen");
        bool there = f.TalkOptions.Any(o => o.Text.StartsWith(f.T(option).Split('{')[0]));
        f.Press(GameAction.Interact);
        return there;
    }

    static GameFlow AtTemple(string save = "no-such-folder/slot.json", string seed = "w1")
    {
        GameFlow f = Started(save, seed);
        MakePeace(f);
        Pick(f, Herbalist, "talk.ask.temple");
        Pick(f, World.FerrymanId, "talk.ask.to_temple");
        Equal(Place.Temple, f.World.Place, "place");
        return f;
    }

    static void PathsJoinAndLeave()
    {
        GameFlow f = AtTemple();
        World w = f.World;
        Check(!w.CanWatch, "a watch before reading the rules");
        Choose(f, Abbot, "talk.ask.rules");
        Choose(f, Abbot, "talk.ask.trial");
        Check(w.Watching && !w.IsSafePoint && f.Screen == GameScreen.Play, "no watch");
        w.EndWatch(1);
        Check(!w.TrialPassed && !w.CanJoin && w.CanWatch, "failed for good");
        w.StartWatch();
        w.EndWatch(6);
        Choose(f, Abbot, "talk.ask.join");
        Check(w.Disciple && w.Pages == 1 && w.GiftTaken, "not taken in");
        for (int i = 0; i < 4; i++) { w.StartWatch(); w.EndWatch(6); }
        Equal(24, w.Merit, "merit");
        Choose(f, Abbot, "talk.ask.copy_page");
        Check(w.Pages == 2 && w.Merit == 14, "copying");
        w.Coins = 100;
        Choose(f, Abbot, "talk.ask.leave", "talk.ask.stay");
        Check(w.Disciple, "left without saying so");
        Choose(f, Abbot, "talk.ask.leave", "talk.ask.leave_coins");
        Check(!w.Disciple && w.Merit == 0 && w.Pages == 2 && w.Coins == 100 - w.Paths.LeaveCoins, "what leaving costs");
        Equal(f.T("talk.abbot.left"), Ask(f, Abbot), "his words");
        Choose(f, Abbot, "talk.ask.join");
        Equal(2, w.Pages, "a second first page");

        Pick(f, World.FerrymanId, "talk.ask.landing");
        Check(w.AtLanding && !w.CanTravelTo(Place.Reeds), "back at the landing");
    }

    static void PathsWatch()
    {
        // Doing nothing loses the lamps, running between them keeps enough.
        int Watch(string seed, Func<World, PlayerInput> play)
        {
            World w = Settled(seed);
            w.TravelTo(Place.Temple);
            w.ReadRules();
            w.StartWatch();
            var log = RunUntil(w, x => !x.Watching, play, 60000);
            Equal(1, w.Day, "days");
            return log.Single(e => e.Kind == EventKind.WatchEnded).Amount;
        }
        PlayerInput Keeper(World w)
        {
            if (w.LampInNeed >= 0) return new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0), Press = w.Action == PlayerAction.None ? Command.Tend : Command.None };
            int best = -1; float score = 1e9f;
            for (int i = 0; i < w.TempleLamps.Count; i++)
            {
                TempleLamp l = w.TempleLamps[i];
                if (l.Lit && !l.Guttering) continue;
                float d = Vec2.Distance(w.PlayerPos, w.Paths.Lamps[i]) + (l.Lit ? 0 : 4);
                if (d < score) { score = d; best = i; }
            }
            Vec2 to = best < 0 ? new Vec2(9.4f, 3.2f) : w.Paths.Lamps[best];
            Vec2 way = to - w.PlayerPos;
            // Round the pillars rather than into them.
            foreach (Column c in w.Columns)
                if (Vec2.Distance(c.Position, w.PlayerPos) < c.Radius + 0.7f && Vec2.Dot(way, c.Position - w.PlayerPos) > 0) { Vec2 o = c.Position - w.PlayerPos; way = new Vec2(-o.Y, o.X); }
            return new PlayerInput { AimPoint = to, Move = way.Length < 0.3f ? Vec2.Zero : way.NormalizedOr(Vec2.Zero) };
        }
        var idle = new List<int>(); var keep = new List<int>();
        for (int s = 0; s < 20; s++) { idle.Add(Watch("s" + s, Idle)); keep.Add(Watch("s" + s, Keeper)); }
        Console.WriteLine("      (canh đèn: đứng yên giữ " + idle.Average() + ", chạy đều giữ " + keep.Average() + " ngọn, qua " + keep.Count(n => n >= 4) + "/20)");
        Check(idle.All(n => n < 4), "passed by standing still");
        Check(keep.Count(n => n >= 4) >= 17, "too hard for someone who runs well");
        Equal(Watch("same", Keeper), Watch("same", Keeper), "same night, same wind");
    }

    static void PathsAlone()
    {
        World w = Settled();
        w.LearnOfVein();
        Check(w.CanTravelTo(Place.Reeds) && !w.HasStrip, "no way to the vein");
        w.TravelTo(Place.Reeds);
        Check(!w.SisterInSight, "a stranger's errand showed itself");
        w.PlayerPos = w.Paths.Vein;
        int turned = 0;
        for (int i = 0; i < 40 && w.CanSitAtVein; i++)
        {
            int before = w.Progress;
            Check(w.SitAtVein(out bool backlash) && w.Progress > before && w.PlayerHp >= 1, "nothing gained");
            if (backlash) turned++;
        }
        Check(turned > 0 && turned < 25, "backlashes: " + turned);

        // Selling years has a floor, and passing years counts too.
        World seller = Settled();
        while (seller.CanSellYear) seller.SellYear();
        Equal(seller.Paths.LeastYears, seller.Years, "sold the last of it");
        Equal(seller.Paths.StartCoins + (seller.Paths.StartYears - seller.Paths.LeastYears) * seller.Paths.YearCoins, seller.Coins, "price");

        // The same place, the same pages: the same progress, disciple or not.
        World a = Settled(), b = Settled();
        a.Coins = 100;
        b.Disciple = true;
        b.Merit = 100;
        a.UseRoom(); b.UseRoom();
        Equal(a.Progress, b.Progress, "a hidden penalty");
    }

    static void PathsFound()
    {
        GameFlow f = AtTemple();
        World w = f.World;
        w.Coins = 80;
        for (int i = 0; i < 3; i++) Choose(f, Wanderer, "talk.ask.buy_page");
        Choose(f, Wanderer, "talk.ask.founding");
        Choose(f, Novice, "talk.ask.recruit");
        Equal(Novice, w.StudentId, "student");
        Check(!w.IsHere(w.PersonOf(Novice)), "still at the temple");
        Pick(f, World.FerrymanId, "talk.ask.landing");
        Check(w.IsHere(w.PersonOf(Novice)), "did not come along");
        Choose(f, Novice, "talk.ask.found");
        Equal(GameScreen.Naming, f.Screen, "screen");
        Equal(3, f.Suggestions.Count, "suggestions");
        string first = f.Suggestions[0].Name;
        f.Press(GameAction.SwapOutfit);
        Check(f.Suggestions[0].Name != first || f.Suggestions[1].Reason != null, "no other names");
        f.Press(GameAction.Interact);
        Equal("short", f.NamingProblem, "an empty name");
        f.Type("Thọ Đăng Quán");
        f.Press(GameAction.Interact);
        Equal("taken", f.NamingProblem, "somebody else's name");
        f.Type(new string('\b', 30) + "Gió Bếnn\b 1!");
        Equal("Gió Bến ", f.TypedName, "typed");
        f.Press(GameAction.Interact);
        Check(w.LeadsSect && w.Sect.Name == "Gió Bến" && w.Sect.Treasury == w.Paths.FoundCoins && w.Coins == 80 - 36 - 20, "founding");
        Check(f.Screen == GameScreen.Talk && f.TalkLine.Contains("Gió Bến"), f.TalkLine);
        f.Press(GameAction.Interact);
        Check(!w.CanJoin, "two houses at once");
        Choose(f, Novice, "talk.ask.teach");
        Choose(f, Novice, "talk.ask.period");
        Choose(f, Novice, "talk.ask.retreat");
        Check(w.Sect.Periods == 3 && w.Progress == World.FullProgress && w.Sect.Trust == 100, "after a retreat: " + w.Sect.Periods + ", " + w.Sect.Trust);
        Choose(f, Novice, "talk.ask.hand_over");
        Check(!w.LeadsSect && w.Sect.LeaderId == Novice && w.Sect.Name == "Gió Bến", "handing over");
        w.RulesRead = w.TrialPassed = true;
        Check(w.CanJoin, "not free after handing over");

        // Nothing brought in, nothing paid: they leave, and somebody else can be asked.
        World poor = Settled();
        poor.Pages = 3; poor.Coins = 20;
        poor.LearnOfFounding();
        Check(poor.TakeStudent(Porter), "refused for no reason");
        poor.Found("Hội Rách", "river", "");
        PeriodResult r = PeriodResult.Paid;
        for (int i = 0; i < 12 && r != PeriodResult.StudentLeft; i++) r = poor.RunPeriod();
        Check(r == PeriodResult.StudentLeft && poor.StudentId == null && poor.Sect.Treasury >= 0, "stayed hungry for ever");
        Check(!poor.WouldFollow(Porter) && poor.TakeStudent(Novice) && poor.CanTeach, "stuck without a student");
    }

    static void PathsThreads()
    {
        GameFlow f = AtTemple();
        World w = f.World;
        w.Coins = 200;
        Check(!Offered(f, Wanderer, "talk.ask.crossed_line"), "asked about something never read");
        for (int i = 0; i < 2; i++) Choose(f, Wanderer, "talk.ask.buy_page");
        w.Disciple = true; w.Merit = 50;
        Check(w.PageIsKeptBack, "the last page lay open");
        Choose(f, Wanderer, "talk.ask.crossed_line");
        Choose(f, Abbot, "talk.ask.matters", "talk.ask.tell_writer");
        Check(!w.PageIsKeptBack && w.CanCopyPage, "still kept back");
        Equal(f.T("talk.wanderer.tea"), Ask(f, Wanderer), "after the message");
        Choose(f, Novice, "talk.ask.novice_age");
        Choose(f, Abbot, "talk.ask.matters", "talk.ask.nameless_lamp");
        w.Sister = SisterState.Met;
        Choose(f, Abbot, "talk.ask.lamp_merit");
        Choose(f, Novice, "talk.ask.first_redeemer");
        Pick(f, World.FerrymanId, "talk.ask.half_paid");
        Pick(f, World.FerrymanId, "talk.ask.that_night");
        Check(w.HasHerLamp && w.Heard.Count == 9, "threads: " + string.Join(" ", w.Heard));
        w.GiveHerLamp();
        Check(w.HerLampGiven && Has(w.SisterBody.Memories, "given_lamp") && !w.KnowsHerLamp, "the lamp");
    }

    static void PathsSaved()
    {
        WithStore(store =>
        {
            GameFlow f = AtTemple(store.MainPath);
            void Again(string when)
            {
                f.Press(GameAction.Save);
                Equal(f.T("ui.save.done"), f.Message, when);
                var g = new GameFlow(Data(), store.MainPath, "another");
                g.Press(GameAction.Load);
                Equal(SaveCodec.Write(f.Session), SaveCodec.Write(g.Session), when);
                Equal(f.World.Seed, g.World.Seed, when + ", seed");
                f = g;
            }
            Again("at the temple");
            f.World.Coins = 80;
            for (int i = 0; i < 3; i++) Choose(f, Wanderer, "talk.ask.buy_page");
            f.World.LearnOfFounding();
            Choose(f, Novice, "talk.ask.recruit");
            Again("with a student");
            Pick(f, World.FerrymanId, "talk.ask.landing");
            f.World.Found("Gió Bến", "dao", "vì thế");
            f.World.Teach();
            f.World.RunPeriod();
            Again("with a sect");
            Check(f.World.LeadsSect && f.World.IsHere(f.World.PersonOf(Novice)), "the sect after a load");

            string good = SaveCodec.Write(f.Session);
            foreach (string wrong in new[] { "\"trust\": 9", "\"leaderId\": \"npc.x" })
            {
                string bad = wrong[1] == 't' ? good.Replace("\"trust\": ", "\"trust\": 9") : good.Replace("\"leaderId\": \"char.player", "\"leaderId\": \"npc.x");
                Check(bad != good, "nothing changed for " + wrong);
                Throws<DataException>(() => SaveCodec.Read(bad, tuning, wind, Folk(), Words()), wrong);
            }

            var map = (Dictionary<string, object>)Json.Parse(good);
            map["schema"] = 4.0; Bodiless(map);
            map.Remove("paths");
            map.Remove("origin");
            map.Remove("cultivation");
            map.Remove("bar"); map.Remove("wilds"); map.Remove("seclusion");
            File.WriteAllText(store.MainPath, Json.Write(map));
            var old = new GameFlow(Data(), store.MainPath, "w3");
            old.Press(GameAction.Load);
            Check(old.World.Day == 0 && old.World.Coins == old.World.Paths.StartCoins && !old.World.KnowsTemple && old.World.Sect == null, "a save from before the paths");
            Pick(old, Herbalist, "talk.ask.temple");
        });
    }

    static void FactionNames()
    {
        NameCatalog words = Words();
        foreach (string kind in new[] { "clan", "river", "dao", "sword", "medicine", "trade", "cult", "alliance" })
            Check(words.Factions.Kinds.Exists(k => k.Id == kind), "no kind " + kind);
        var firsts = new HashSet<string>();
        for (int seed = 0; seed < 10; seed++)
        {
            var all = new List<FactionName>();
            for (int i = 0; i < 30; i++)
            {
                NameRegion region = words.Regions[i % words.Regions.Count];
                var taken = all.Where(x => x.RegionId == region.Id).Select(x => x.Name).ToList();
                FactionKind kind = words.Factions.Kinds[i / words.Regions.Count % words.Factions.Kinds.Count];
                FactionName f = words.Factions.Generate("s" + seed, "faction." + i, kind.Id, region, taken);
                Check(f != null, "ran out of names for " + kind.Id + " in " + region.Id);
                Equal(f.Name, words.Factions.Generate("s" + seed, "faction." + i, kind.Id, region, taken).Name, "same seed");
                Check(!taken.Contains(f.Name) && f.Name == NameText.Clean(f.Name) && f.Name.Length <= 24 && f.Reason.Length > 0 && !f.Reason.Contains("{"), "bad name " + f.Name);
                var parts = NameText.Syllables(f.Name).ToList();
                Equal(parts.Count, parts.Distinct().Count(), "a doubled word in " + f.Name);
                all.Add(f);
            }
            firsts.Add(string.Join("|", all.Select(x => x.Name)));
        }
        Equal(10, firsts.Count, "worlds with their own names");
        Equal("long", FactionCatalog.Problem(new string('a', 25), new string[0]), "length");
        Equal("letters", FactionCatalog.Problem("Hội 7", new string[0]), "a digit");
        Equal("river", words.Factions.KindOf("Hội Đò Khuya", "dao"), "kind of a typed name");
    }

    /// <summary>Three sensible people, many worlds. Being alone should cost more days, not be a trap.</summary>
    static void PathsBalance()
    {
        int Alone(string seed, bool sells)
        {
            World w = Settled(seed);
            w.LearnOfVein();
            while (!w.ReadyToAscend && w.Day < 400)
            {
                if (w.CanBuyPage) w.BuyPage();
                else if (sells && w.CanSellYear && w.Years > w.Paths.StartYears - 5) w.SellYear();
                else if (w.Pages < 3 || w.PlayerHp < 60 && w.Coins < w.Paths.RoomCoins) w.Haul();
                else if (w.CanUseRoom) w.UseRoom();
                else if (w.PlayerHp >= 60) { w.Place = Place.Reeds; w.PlayerPos = w.Paths.Vein; w.SitAtVein(out _); w.Place = Place.Landing; }
                else w.Haul();
            }
            return w.Day;
        }
        int Pupil(string seed)
        {
            World w = Settled(seed);
            w.Place = Place.Temple;
            w.ReadRules();
            var r = new StableRandom(seed, "keeper");
            void Night() { w.StartWatch(); w.EndWatch(4 + r.Next(3)); }
            Night();
            w.Join();
            while (!w.ReadyToAscend && w.Day < 400)
                if (w.CanCopyPage) w.CopyPage(); else if (w.CanBuyPage) w.BuyPage(); else if (w.Pages == 3 && w.CanUseRoom) w.UseRoom(); else Night();
            return w.Day;
        }
        int Founder(string seed)
        {
            World w = Settled(seed);
            w.LearnOfFounding();
            while (w.Pages < 3) if (w.CanBuyPage) w.BuyPage(); else w.Haul();
            w.TakeStudent(Porter);
            while (!w.CanFound) w.Haul();
            w.Found("Gió Bến", "dao", "");
            w.Teach();
            while (!w.ReadyToAscend && w.Day < 400) if (w.CanRetreat) w.Retreat(out _); else w.RunPeriod();
            return w.Day;
        }
        double Median(Func<string, int> path) { var d = Enumerable.Range(0, 200).Select(i => path("b" + i)).OrderBy(x => x).ToList(); Check(d.Last() < 400, "somebody never got there"); return (d[99] + d[100]) / 2.0; }
        double alone = Median(s => Alone(s, false)), sold = Median(s => Alone(s, true)), pupil = Median(Pupil), founder = Median(Founder);
        Console.WriteLine($"      (ngày tới lúc khí đầy, trung vị 200 thế giới: tán tu {alone}, tán tu bán 5 năm thọ {sold}, đệ tử {pupil}, khai phái {founder})");
        Check(alone >= pupil * 1.25 && alone <= pupil * 1.6, "alone against pupil: " + alone / pupil);
        Check(founder > pupil && founder < pupil * 2.5, "founder against pupil: " + founder / pupil);
    }
}
