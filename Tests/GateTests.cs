using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

/// <summary>What a breakthrough asks for, and where tu vi comes from.</summary>
static partial class CoreTests
{
    /// <summary>A whole world with somebody on the vein in it, before anything was gathered.</summary>
    static GameFlow AtGate(Realm realm)
    {
        GameFlow f = Started(); MakePeace(f); World w = f.World;
        w.LearnOfVein(); w.LearnOfTemple(); w.TravelTo(Place.Reeds); w.PlayerPos = w.Paths.Vein;
        Grow(w, realm); w.Pages = World.FullPages; w.Progress = World.FullProgress; w.Growth.Clear(); w.Growth["sit"] = World.FullProgress;
        if (realm >= Realm.Core) foreach (Place land in Wide) w.Heard.Add("open." + World.EyeId(land, 0));
        f.Autopilot = Idle;
        return f;
    }

    static bool Lacks(World w, string need) => w.GateNeeds.Exists(n => n.Id == need && n.Must && !n.Met);

    static void GateAsks()
    {
        World qi = AtGate(Realm.Qi).World;
        Check(qi.CanBreakThrough && qi.GateNeeds.TrueForAll(n => !n.Must || n.Met), "the first gate asks for no more than it did");
        GameFlow f = AtGate(Realm.Foundation); World w = f.World;
        w.Heard.Remove("nail.plain");
        Check(!w.ReadyToAscend && !w.CanBreakThrough && !w.CanForce && Lacks(w, "lines") && Lacks(w, "seed.1"), "a full belly is not enough");
        f.Press(GameAction.Interact); Whole(f.TalkLine); Check(f.TalkLine.Contains(f.T("ui.need.seed.1")) && f.TalkLine.Contains(f.T("ui.need.lines.how")), "the board says what is missing"); CloseBoard(f);
        w.HearLine(Realm.Foundation, "tinker"); w.HearLine(Realm.Foundation, "tinker"); Check(Lacks(w, "lines"), "the same person twice");
        w.HearLine(Realm.Foundation, "abbot"); Check(!Lacks(w, "lines") && !w.CanBreakThrough, "still nothing to build round");
        Check(w.CanForce && w.RashBolts == w.Way.Gates.RashBolts && w.BoltsToCome == w.Way.Trials[1].Bolts + w.RootBolts + w.RashBolts, "in a hurry, with nothing in the hand");
        w.Gain("pill.core", "found", null); Check(w.CanBreakThrough && w.RashBolts == 0 && w.SeedsHeld.SequenceEqual(new[] { "pill" }), "ready");
        World soul = AtGate(Realm.Core).World; Check(Lacks(soul, "lines") && Lacks(soul, "seed.2") && !Lacks(soul, "lands"), "the third gate");
        soul.Heard.RemoveWhere(h => h.StartsWith("open.")); Check(Lacks(soul, "lands"), "has to have been about");

        // Nobody can shut a gate for good: in every world enough of them know, whoever has left.
        foreach (GateDef g in w.Way.Gates.Gates) Check(g.Knowing >= g.Lines && (g.Lines == 0 || g.Holders.Count > g.Lines), "too few know");
        var who = new HashSet<string>();
        for (int i = 0; i < 40; i++)
        {
            w.Seed = "s" + i;
            foreach (Realm r in new[] { Realm.Foundation, Realm.Core })
            {
                List<string> know = w.Way.Gates.Gates[(int)r].Holders.FindAll(h => w.ReallyKnows(r, h));
                Equal(w.Way.Gates.Gates[(int)r].Knowing, know.Count, "how many know");
                foreach (string h in know) who.Add(r + h);
            }
        }
        Equal(12, who.Count, "everybody knows in some world");
        // Whatever a life has already used up, enough is left to ask, or less is asked for.
        for (int i = 0; i < 40; i++)
            foreach (Realm r in new[] { Realm.Foundation, Realm.Core })
            {
                World x = AtGate(r).World; x.Seed = "s" + i; Equal(x.Gate.Lines, x.LinesNeeded + (x.LinesNeeded < x.Gate.Lines ? x.Gate.Lines - x.LinesNeeded : 0), "never more");
                x.Heard.Add("feud_end.blade"); foreach (Villager v in x.WildFolk) if (x.Gate.Holders.Contains(v.Def.Trade)) x.Heard.Add("gone." + v.Def.Id);
                Check(x.LinesNeeded <= 1, "asks for words nobody is left to say: " + x.LinesNeeded); if (x.LinesNeeded == 0) Check(!Lacks(x, "lines"), "shut for good");
            }
    }

    static void GateLines()
    {
        GameFlow f = AtGate(Realm.Foundation); World w = f.World;
        foreach (Realm r in new[] { Realm.Foundation, Realm.Core })
        {
            w.Realm = r;
            foreach (string trade in w.Gate.Holders)
            {
                Villager v = w.Villagers.Concat(w.TempleFolk).Concat(w.WildFolk).FirstOrDefault(x => x.Def.Trade == trade); Check(v != null, "where is " + trade);
                w.Heard.RemoveWhere(h => h.StartsWith("line.") || h.StartsWith("blank.")); w.Coins = 0; w.Disciple = w.LeadsSect; w.Alchemy.Pills.ForEach(p => w.Heard.Remove("recipe." + p.Id));
                foreach (string h in new[] { "bout." + trade, "three_turns", "feud_helped", "race_won" }) w.Heard.Remove(h);
                w.DreamRuns = 0;
                Equal("no", w.AskTheWay(v.Def.Id), trade + " tells strangers"); Whole(f.T("talk." + trade + ".gate_no").Replace("{0}", "")); Whole(f.T("line." + (int)r + "." + trade));
                w.Coins = World.ShareCoins; w.Disciple = true; w.Watches = 3; foreach (string h in new[] { "bout." + trade, "three_turns", "feud_helped", "race_won" }) w.Heard.Add(h); w.Alchemy.Pills.ForEach(p => w.Heard.Add("recipe." + p.Id)); w.DreamRuns = 9;
                if (trade == "beastkeeper") continue; // wants to see a friend with four feet
                bool knows = w.ReallyKnows(r, trade);
                Equal(knows ? "line" : "blank", w.AskTheWay(v.Def.Id), trade); Equal(knows, w.HasLine(r, trade), "kept"); Check(!w.CanAskTheWay(v.Def.Id), "asked twice"); Equal(trade == "wanderer" && knows ? 0 : World.ShareCoins, w.Coins, "what it cost");
            }
        }
    }

    static void GateWays()
    {
        GameFlow f = AtGate(Realm.Foundation); World w = f.World; GatesDef g = w.Way.Gates;
        void Fresh() { w.Progress = 0; w.Growth.Clear(); }
        foreach (string way in GatesDef.Ways)
        {
            Fresh(); int cap = w.CapOf(way); Check(cap > 0 && cap < World.FullProgress, way + " goes all the way by itself");
            Equal(cap, w.Grow(way, cap), way); Check(w.IsSpent(way), "worn"); Equal(1000 * g.SlowPercent / 100, w.Grow(way, 1000), "then it trickles");
            Check(!w.IsWornOut(way), "too soon"); w.Grow(way, w.EndOf(way) * 4); Check(w.IsWornOut(way), "dry"); Equal(1000 * g.CrawlPercent / 100, w.Grow(way, 1000), "then it crawls"); w.Grow(way, World.FullProgress * 99); Equal(World.FullProgress, w.Progress, "never more than full"); Equal(0, w.Grow(way, 1000), "full"); Equal(way == "pill" ? 0 : 1, w.RootLevel, way + " alone");
        }
        Fresh(); w.Grow("sit", 30000); w.Grow("fight", 30000); Equal(2, w.RootLevel, "two ways"); w.Grow("deed", 4999); Equal(2, w.RootLevel, "hardly tried"); w.Grow("deed", 1); Equal(3, w.RootLevel, "three ways");
        Check(w.RootBolts < 0 && AtGate(Realm.Foundation).World.RootBolts == 0, "deep ground shortens the storm");
        Fresh(); w.Grow("pill", 40000); w.Grow("sit", 10000); w.LetSettle(); Equal(20000, w.Progress, "breathed out"); Check(w.RootLevel > 0 && !w.CanLetSettle, "settled");
        Fresh(); w.Realm = Realm.Qi; w.Grow("sit", World.FullProgress); Check(w.Progress < World.FullProgress, "slower at the end"); w.Grow("sit", World.FullProgress); Equal(World.FullProgress, w.Progress, "sitting alone still opens the first gate, only slower to stand firm");
        // Every other place that makes tu vi says which way it was.
        w.Realm = Realm.Foundation; Fresh(); w.PlayerPos = w.Paths.Vein; w.SitAtVein(out _); Check(w.GrownBy("sit") > 0 && w.GrownBy("sit") == w.Progress, "sitting");
        Fresh(); w.Gain("pill.origin", "found", null); Equal(null, w.WhyNotSwallow(w.Bag.Find(i => i.Def.Id == "pill.origin")), "a pill"); w.Swallow(w.Bag.Find(i => i.Def.Id == "pill.origin")); Check(w.GrownBy("pill") > 0 && w.GrownBy("pill") == w.Progress, "pills");
        w.Gain("pill.core", "found", null); Equal("seed", w.WhyNotSwallow(w.Bag.Find(i => i.Def.Id == "pill.core")), "not for swallowing");
        Whole(f.StandingLine); f.Press(GameAction.Realm); Equal(GameScreen.Talk, f.Screen, "the page"); Whole(f.TalkLine);
        for (int i = 0; i < f.TalkOptions.Count - 1; i++) { f.Press(GameAction.Choice1 + i); Whole(f.TalkLine); }
        f.Press(GameAction.Back); CloseBoard(f);
    }

    static void GateHeart()
    {
        GameFlow f = AtGate(Realm.Foundation); World w = f.World; Prepare(w);
        List<string> asks = w.HeartAsks; Equal(2, asks.Count, "questions"); Check(asks.SequenceEqual(w.HeartAsks) && asks.Exists(w.IsTrueOfPlayer), "the same ones, one of them true");
        int bolts = w.BoltsToCome; Answers(w); Equal(null, w.HeartAsk, "answered"); Equal(bolts - 2 * w.Way.Gates.HeartGood, w.BoltsToCome, "a clear heart");
        World liar = AtGate(Realm.Foundation).World; Prepare(liar); bolts = liar.BoltsToCome; Answers(liar, false); Equal(bolts + 2 * w.Way.Gates.HeartBad, liar.BoltsToCome, "a lie"); Equal(2, liar.HeartWrong, "lies");
        liar.PassDays(1); Check(liar.HeartAsk != null && liar.HeartWrong == 0, "asked again another day");
        World first = AtGate(Realm.Qi).World; Answers(first, false); first.BreakThrough(); Check(!first.ShadeHere, "too early"); RunUntil(first, x => x.ShadeHere || !x.Storming, Stormwise, 60000); Check(first.ShadeHere, "whoever lies to themselves meets themselves");
        foreach (string c in new[] { "killed", "years", "roof", "left", "fell", "grudge", "pills", "beaten", "rich", "stole", "scar", "alone", "sect", "dream" }) { Whole(f.T("ui.heart." + c)); Check(f.HasText("ui.heart." + c), c); }
        // Through the board, to the storm.
        w = (f = AtGate(Realm.Foundation)).World; Prepare(w); f.Press(GameAction.Interact); f.Press(GameAction.Choice1); Check(f.TalkLine.Contains(f.T("ui.heart." + w.HeartAsk)), "is asked"); f.Press(GameAction.Back); CloseBoard(f); Check(!w.Storming, "may still get up");
    }

    static void GateSeeds()
    {
        foreach (var (realm, seed) in new[] { (Realm.Foundation, "pill"), (Realm.Foundation, "breath"), (Realm.Foundation, "iron"), (Realm.Core, "pill"), (Realm.Core, "sand"), (Realm.Core, "breath") })
        {
            GameFlow f = AtGate(realm); World w = f.World;
            foreach (string who in w.Gate.Holders) w.HearLine(realm, who);
            w.Heard.RemoveWhere(h => h.StartsWith("nail.")); w.DreamSand = 0; w.Companions.Clear();
            Check(!w.CanBreakThrough && w.SeedsHeld.Count == 0, "nothing yet");
            if (seed == "pill") w.Gain(World.SeedPill(realm), "found", null);
            else if (seed == "sand") w.DreamSand = w.Way.Gates.SandCost + 3;
            else if (seed == "iron") { w.Heard.Add("nail.plain"); w.Heard.Add("open." + World.EyeId(Place.Plain, 0)); }
            else if (realm == Realm.Foundation) { w.GreatOf(w.Greats.All[0].Id).Phase = GreatPhase.Friend; w.GreatOf(w.Greats.All[0].Id).Day = w.Day; }
            else { CompanionDef dog = w.Beasts.Kinds.Find(x => x.Id == CompanionsDef.Weasel); w.Companions.Add(new Companion { Def = dog, Growth = w.Beasts.Need(dog, 1), Trust = World.TrustFull }); }
            Check(w.CanBreakThrough && w.SeedsHeld.SequenceEqual(new[] { seed }), "holds " + seed + ": " + string.Join(",", w.SeedsHeld) + "; lacks " + string.Join(",", w.GateNeeds.Where(n => n.Must && !n.Met).Select(n => n.Id)));
            World plain = AtGate(realm).World; plain.Realm = w.Realm + 1;
            w.PlayerHp = w.MaxHp; string how = WeatherWith(w, seed); Check(how != "failed", realm + " " + seed + ": hits " + w.TrialHits + ", bolts left " + w.BoltsLeft + ", shade " + w.ShadeHere + ", at " + w.PlayerPos); Equal(realm + 1, w.Realm, "through");
            Equal(seed, w.Seeds[(int)realm], "built round"); Check(!w.Bag.Exists(i => i.Def.Id == World.SeedPill(realm)) && (seed != "sand" || w.DreamSand == 3), "spent"); Check(w.Growth.Count == 0 && w.Progress == 0 && w.FellHere == 0, "a new beginning");
            plain.Grades[(int)realm] = w.Grades[(int)realm];
            if (seed == "pill" && realm == Realm.Foundation || seed == "sand") Check(w.MaxQi > plain.MaxQi, "more qi");
            if (seed == "breath" && realm == Realm.Foundation) Check(w.BurstPerCharge > plain.BurstPerCharge, "tears harder"); if (seed == "breath" && realm == Realm.Core) Check(w.MaxHp > plain.MaxHp, "more blood");
            if (seed == "pill" && realm == Realm.Core) Check(w.SoulMost > plain.SoulMost, "goes further");
            string text = SaveCodec.Write(f.Session); Equal(text, SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), "kept");
        }
    }

    static string WeatherWith(World w, string seed) { w.BreakThrough(seed); Check(w.Storming, "no storm"); return RunUntil(w, x => !x.InTrial, x => x.SoulOut ? SoulStormwise(x) : Stormwise(x), 200000).Last(e => e.Kind == EventKind.TrialEnded).Tag; }

    static void GateFalls()
    {
        foreach (Realm r in new[] { Realm.Qi, Realm.Foundation, Realm.Core })
        {
            World w = AtGate(r).World; Prepare(w); GateDef g = w.Gate; int hp = w.MaxHp, day = w.Day, years = w.Years, bolts = w.BoltsToCome;
            Equal("failed", Weather(w, Idle), "standing still");
            Check(w.Realm == r && w.PlayerAlive && w.Day == day + g.FailDays && w.Progress == World.FullProgress / 100 * (100 - g.FailPercent) && w.GrownBy("sit") == w.Progress, "the price");
            Equal(g.ScarDays > 0, w.Scarred, "scar"); Check(w.Scarred ? w.MaxHp == hp - hp * w.Way.Gates.ScarPercent / 100 : w.MaxHp == hp, "a body that remembers"); Check(w.Seeds[(int)r] == null && w.SeedsHeld.Count == 0, "the seed is gone");
            w.Progress = World.FullProgress; Prepare(w); w.Years = 500; Equal(bolts - 1, w.BoltsToCome, "knows where the ground gives way");
            if (!w.Scarred) continue;
            int left = w.ScarDaysLeft; w.Toxin = 0; w.Gain("pill.mend", "found", null); w.PlayerHp = 1; w.Swallow(w.Bag.Find(i => i.Def.Id == "pill.mend")); Equal(left - 10, w.ScarDaysLeft, "medicine"); w.PassDays(left); Equal(hp, w.MaxHp, "whole again");
        }
    }

    static void GateSaved() => WithStore(store =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v35.json"), store.MainPath, true); // written by the version before
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World;
        Check(w.Realm == Realm.Core && w.Progress == 64000 && w.GrownBy("sit") == 64000 && !w.Scarred && w.FailedTrials == 1 && w.Seeds.All(s => s == null), "nothing earned is lost");
        w.Grow("fight", 9000); w.ScarUntil = w.Day + 9; w.FellHere = 1; w.Seeds[0] = null; w.Seeds[1] = "iron"; w.PlayerHp = Math.Min(w.PlayerHp, w.MaxHp); w.HearLine(Realm.Core, "wanderer");
        f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving"); string text = File.ReadAllText(store.MainPath);
        World back = SaveCodec.Read(text, tuning, wind, WithArts(), Words()).World; Check(back.GrownBy("fight") == w.GrownBy("fight") && back.ScarDaysLeft == 9 && back.FellHere == 1 && back.Seeds[1] == "iron" && back.HasLine(Realm.Core, "wanderer"), "forgotten");
        void Bad(string from, string to, string what) { Check(text.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(text.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"iron\"", "\"sand\"", "not at that gate"); Bad("\"fell\": 1", "\"fell\": 7", "fell more often than ever"); Bad("\"fight\":", "\"luck\":", "no such way");
    });

    static void GateData()
    {
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"lines\": 3, \"knowing\": 5", "\"lines\": 6, \"knowing\": 5", "more than anybody knows"); Bad("\"seeds\": [\"pill\", \"sand\"", "\"seeds\": [\"pill\", \"gold\"", "no such seed"); Bad("\"sit\": [80, 50, 40, 35]", "\"sit\": [100, 50, 40]", "one short"); Bad("\"rashBolts\": 3", "\"rashBolts\": -3", "less than nothing"); Bad("\"slowPercent\": 25", "\"slowPercent\": 25, \"luck\": 1", "nobody reads it");
        GameFlow f = Started(); var need = new List<string>();
        foreach (string id in new[] { "progress", "pages", "lands", "lines", "seed.1", "seed.2", "spirit", "root", "ward", "guard", "whole", "years" }) need.AddRange(new[] { "ui.need." + id, "ui.need." + id + ".how" });
        for (int i = 0; i < 4; i++) { need.Add("ui.root." + i); GateDef g = f.World.Way.Gates.Gates[i]; foreach (string s in g.Seeds) need.AddRange(new[] { "ui.seed." + i + "." + s, "ui.seed." + i + "." + s + ".mark" }); foreach (string h in g.Holders) need.AddRange(new[] { "line." + i + "." + h, "talk." + h + ".gate_no" }); if (g.Lines > 0) need.Add("line." + i + ".letter"); }
        foreach (string way in GatesDef.Ways) need.Add("ui.way." + way); need.AddRange(new[] { "ui.way.none", "ui.way.some", "ui.way.worn", "ui.way.out", "ui.seclude.most", "ui.seclude.worn" });
        foreach (string r in new[] { "qi", "foundation", "core", "soul", "spirit" }) { need.Add("ui.gift." + r); if (r != "qi") need.Add("ui.gift." + r + ".rumour"); }
        foreach (string b in new[] { "floating", "root", "once", "rash", "heart" }) need.Add("ui.bolts." + b);
        foreach (string s in new[] { "early", "middle", "late", "full" }) need.Add("realm.stage." + s);
        Equal("", string.Join(", ", need.Where(k => !f.HasText(k))), "missing text");
    }
}
