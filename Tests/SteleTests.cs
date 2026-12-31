using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using VanDao.Core;

static partial class CoreTests
{
    const string Cutter = "npc.da.stonecutter";
    static void NamePlayer(GameFlow f, string name) => f.Session.Names.Reserve(new NameRequest { PersonId = World.PlayerId, RegionId = "region.ben_tro", GroupId = "player" }, "", name);
    /// <summary>Picks whatever begins the way this text begins before its first gap.</summary>
    static void Says(GameFlow f, string key)
    {
        string start = f.T(key).Split('{')[0];
        TalkOption o = f.TalkOptions.FirstOrDefault(x => x.Text.StartsWith(start, StringComparison.Ordinal)) ?? throw new Exception("not offered: " + key + ", only: " + string.Join(" / ", f.TalkOptions.Select(x => x.Text)));
        o.Pick(); if (f.Screen == GameScreen.Talk) { Whole(f.TalkLine); Check(f.TalkOptions.Count <= 6, "too many answers"); }
    }
    static bool SaysOffers(GameFlow f, string key) { string start = f.T(key).Split('{')[0]; return f.TalkOptions.Any(x => x.Text.StartsWith(start, StringComparison.Ordinal)); }
    static void MeetCutter(GameFlow f)
    {
        World w = f.World; if (f.Screen == GameScreen.Talk) CloseBoard(f); Settle(f); Stand(f, w.SteleSpots(w.Place).man + new Vec2(-0.5f, -0.5f)); Settle(f);
        Equal(Cutter, w.TalkPartner, "who would answer in " + w.Place); f.Press(GameAction.Interact); Whole(f.TalkLine);
    }
    static void AtStone(GameFlow f, bool press = true)
    {
        World w = f.World; if (f.Screen == GameScreen.Talk) CloseBoard(f); Settle(f); w.RehearseStand(w.SteleSpots(w.Place).stone + new Vec2(0, -0.7f)); f.Autopilot = Idle; Frames(f, 1); Settle(f);
        Equal(w.AtPlain ? World.StubSpot : World.SteleSpotId, w.WildThing, "what is in reach"); if (press) { f.Press(GameAction.Interact); Whole(f.TalkLine); }
    }
    static GameFlow OnPeak(string name = "true", string hour = "true", string thread = "own", string seed = "road1", string me = "Lâm Khê")
    {
        GameFlow f = OnLand(Place.Mount, Realm.Foundation, seed); NamePlayer(f, me); World w = f.World; w.PassDays(20); w.RehearseStele(3, name, hour, thread); Settle(f); return f;
    }
    static GameFlow AtReading(string name = "true", string hour = "true", string thread = "own", string seed = "road1", string me = "Lâm Khê")
    {
        GameFlow f = OnPeak(name, hour, thread, seed, me); World w = f.World; AtStone(f); Says(f, "ui.stele.do_look"); Check(w.SteleDue == w.Day + 3 && w.CanWaitForReader, "a day"); Says(f, "ui.stele.do_wait"); Settle(f); return f;
    }

    /// <summary>Somebody who reads every name a moment late. stops: always, never, or when it is the right one.</summary>
    static bool ReadThrough(GameFlow f, int lateMs, string stops, out int slips, out int left, double miss = 0, int seed = 1)
    {
        World w = f.World; if (f.Screen == GameScreen.Talk) f.Press(GameAction.Back); w.RehearseStand(w.SteleSpots(Place.Mount).stone + new Vec2(0, -0.7f)); w.BeginReading(); NameReading r = w.Reading; Check(r != null, "nobody reads"); slips = left = 0; var luck = new Random(seed); int judged = -1; bool stop = false;
        for (int i = 0; i < 20000 && w.Reading == r; i++)
        {
            long since = w.TimeMs - r.CallMs;
            if (judged != r.Calls && since >= lateMs) { judged = r.Calls; bool own = f.CalledName == f.SteleWord; stop = stops == "always" || stops == "own" && (luck.NextDouble() < miss ? !own : own); }
            // Until the name is understood the hands go on, and whoever stops waits until it is over.
            bool still = judged == r.Calls && stop && w.PartOf(r) != ReadingPart.Gap;
            if (!still) w.Chisel();
            slips = r.Slips; left = r.CallsLeft; w.Tick(default);
        }
        return w.SteleFreed;
    }

    static void SteleSpotsStand()
    {
        foreach (string seed in new[] { "road1", "w1", "w2", "w3" })
            foreach (Place land in World.SteleLands)
            {
                GameFlow f = OnLand(land, Realm.Foundation, seed); World w = f.World; var (man, stone) = w.SteleSpots(land); WildMap g = w.LandMap.Ground;
                Check(g.AllReached(new List<Vec2> { man, stone }, w.Floor, tuning.PlayerRadius), "out of reach: " + seed + " " + land); Check(Vec2.Distance(man, stone) > 2.7f, "one on the other");
                foreach (Vec2 at in new[] { man, stone })
                {
                    Check(g.Solid.TrueForAll(c => Vec2.Distance(c.Position, at) > c.Radius + 0.3f), "inside something: " + seed + " " + land);
                    foreach (Vec2 gate in g.Gates.Values) Check(Vec2.Distance(gate, at) > 2.5f, "in the gate"); for (int i = 0; i < World.LiesInLand; i++) Check(Vec2.Distance(w.LieSpot(land, "lie." + i), at) > 2.5f, "where the ground listens"); for (int i = 0; i < World.CampsInLand; i++) Check(Vec2.Distance(w.CampSpotIn(land, i), at) > 2, "in a camp");
                }
                Equal((man, stone), OnLand(land, Realm.Foundation, seed).World.SteleSpots(land), "the same in every life of one world");
            }
    }

    static void SteleWay()
    {
        GameFlow f = OnLand(Place.Plain); World w = f.World; NamePlayer(f, "Lâm Khê"); Equal(Place.Plain, w.StonecutterLand.Value, "where he begins"); Check(f.TalkOptions.Count == 0 || f.Screen == GameScreen.Play, "nothing yet");
        MeetCutter(f); Check(w.HasSeen("stonecutter"), "noticed"); Check(!SaysOffers(f, "talk.ask.stele_help_1"), "asked before a word was said"); Says(f, "talk.ask.stele_shadow"); Says(f, "talk.ask.stele_cough"); Says(f, "talk.ask.stele_food"); Says(f, "talk.ask.stele_help_1"); Check(f.TalkOptions.Count is 3 or 4, "answers"); Says(f, "talk.ask.stele_name_true");
        Check(w.SteleTarget == "self" && w.SteleStage == 1 && w.SteleGiven == 1 && f.SteleWord == "Lâm Khê", "what he knows"); MeetCutter(f); Check(!SaysOffers(f, "talk.ask.stele_help_2") && !w.SteleAsks, "one thing at a time"); f.Press(GameAction.Back);
        Check(!w.StubStands, "he has not packed"); w.PassDays(3); Equal(Place.Coast, w.StonecutterLand.Value, "gone on"); Frames(f, 2); Check(w.TalkPartner != Cutter, "still there"); AtStone(f); Check(w.SteleClues == 1 && f.TalkLine.Contains(f.Session.Names.Of(Cutter).BirthName), "the scar"); f.Press(GameAction.Back);
        foreach (string trade in new[] { "noodle" }) { string id = w.WildFolk.Find(v => v.Def.Trade == trade).Def.Id; f.Session.Names.Learn(World.PlayerId, id, NameKind.Birth, f.Session.Names.Of(id).BirthName, id, 0); Settle(f); Stand(f, w.PersonOf(id).Position + new Vec2(-0.5f, -0.6f)); f.Press(GameAction.Interact); Equal(f.T("talk.stele.slip.noodle"), f.TalkLine, "she has lost it"); f.Press(GameAction.Back); f.Press(GameAction.Interact); Check(f.TalkLine != f.T("talk.stele.slip.noodle"), "only once"); CloseBoard(f); }
        Settle(f); w.RehearseStand(w.LandMap.Ground.Gates[Place.Coast]); w.WalkTo(Place.Coast); f.Autopilot = Idle; MeetCutter(f); Says(f, "talk.ask.stele_breath"); Says(f, "talk.ask.stele_early"); Says(f, "talk.ask.stele_food2"); Says(f, "talk.ask.stele_help_2"); Says(f, "talk.ask.stele_hour_false"); Check(w.SteleStage == 2 && w.SteleGiven == 1, "a wrong hour gives nothing");
        w.PassDays(3); Equal(Place.Town, w.StonecutterLand.Value, "in town"); w.Hear("stele.lungs");
        f = OnLand(Place.Town); w = f.World; NamePlayer(f, "Lâm Khê"); w.PassDays(20); w.RehearseStele(2); w.Hear("stele.stub"); w.Hear("stele.lungs"); MeetCutter(f); Says(f, "talk.ask.stele_known"); Says(f, "talk.ask.stele_song"); Says(f, "talk.ask.stele_own"); Says(f, "talk.ask.stele_help_3"); Equal(f.T("talk.stonecutter.ask_thread_known"), f.TalkLine, "he shakes his head"); Says(f, "talk.ask.stele_thread_kept"); w.PassDays(3); Check(w.SteleWaits && w.StonecutterLand == Place.Mount && w.SteleGiven == 2, "up the mountain");
        f = OnPeak(); w = f.World; MeetCutter(f); Equal(0, f.TalkOptions.Count(o => o.Text.StartsWith("Tại sao")), "nothing before it is seen"); AtStone(f); Says(f, "ui.stele.do_look"); Check(f.TalkLine.Contains("Lâm Khê") && w.SteleDue == w.Day + 3 && !w.CanBeginReading, "there is a day"); MeetCutter(f); foreach (string k in "why how chosen tool who".Split(' ')) Says(f, "talk.ask.stele_" + k);
        // Other answers, other stones.
        f = OnPeak("false"); w = f.World; AtStone(f); Says(f, "ui.stele.do_look"); Check(w.SteleTarget == "nobody" && f.TalkLine.Contains(f.T("ui.stele.false_name")), "nobody"); MeetCutter(f); Says(f, "talk.ask.stele_why");
        f = OnPeak("him"); w = f.World; AtStone(f); Says(f, "ui.stele.do_look"); Check(w.SteleTarget == "him" && f.TalkLine.Contains(f.Session.Names.Of(World.DuelistId).BirthName) && !f.Session.Names.Knows(World.PlayerId, World.DuelistId), "somebody else"); MeetCutter(f); Says(f, "talk.ask.stele_why");
        f = OnPeak("kept", "kept", "kept"); w = f.World; Check(w.SteleTarget == "self" && w.SteleGiven == 0, "he learned it elsewhere"); foreach (string trade in new[] { "healer", "fisher", "innkeeper" }) { Equal(trade, w.SteleSlipOf(trade), "slips"); Equal(null, w.SteleSlipOf(trade), "once"); } Equal(null, w.SteleSlipOf("duelist"), "not his");
        f = OnPeak("false"); foreach (string trade in new[] { "healer", "noodle", "duelist" }) Equal(null, f.World.SteleSlipOf(trade), "nobody misses a name that never was");
    }

    static void SteleNames()
    {
        List<string> near = GameFlow.NearNames("Lâm Khê"); Check(near.Contains("Lầm Khê") && near.Contains("Lâm Khế") && !near.Contains("Lâm Khê") && near.Count == 10 && near.Distinct().Count() == near.Count, string.Join(", ", near));
        Check(GameFlow.NearNames("Quý").SequenceEqual(new[] { "Quy", "Quỳ", "Quỷ", "Quỹ", "Quỵ" }), "after q: " + string.Join(",", GameFlow.NearNames("Quý"))); Check(GameFlow.NearNames("Tuất").SequenceEqual(new[] { "Tuật" }), "a short word: " + string.Join(",", GameFlow.NearNames("Tuất"))); Check(GameFlow.NearNames("Xyz").Count > 0 && GameFlow.NearNames("Bcd").Count == 0, "whatever it is called");
        GameFlow f = AtReading(); World w = f.World; w.BeginReading(); NameReading r = w.Reading; int own = 0, close = 0, all = 0; for (int i = 0; i < 100000 && w.Reading == r; i++) { if (w.PartOf(r) == ReadingPart.Warn && w.TimeMs == r.CallMs + 10) { all++; Equal(r.Own, f.CalledName == f.SteleWord, "what is heard is what counts"); if (r.Own) own++; else if (GameFlow.NearNames(f.SteleWord).Contains(f.CalledName)) close++; } w.Tick(default); }
        Check(all >= 11 && own >= 3 && own <= 8 && close > 0, all + " names, " + own + " own, " + close + " close"); Check(w.SteleLosses == 1 && r.Slips == 0, "standing still answers nothing and wins nothing");
    }

    static void SteleHands()
    {
        string told = ""; int n = 40;
        double Won(int late, string stops, double miss, string name, out double left, int before = 0)
        {
            int won = 0; double sum = 0; GameFlow f = AtReading(name, name, name == "true" ? "own" : "kept"); World w = f.World;
            for (int i = 0; i < n; i++)
            {
                w.PassDays(1); w.RehearseStele(3, name, name, name == "true" ? "own" : "kept"); w.Heard.Add("stele.shown." + (w.Day - 3)); for (int k = 0; k < before; k++) w.Hear("stele.lost." + k); Settle(f);
                if (ReadThrough(f, late, stops, out _, out int l, miss, i)) { won++; sum += l; }
                if (f.Screen == GameScreen.Talk) CloseBoard(f);
            }
            left = won == 0 ? 0 : sum / won; return won / (double)n;
        }
        double good = Won(350, "own", 0, "true", out double a), slow = Won(550, "own", 0.1, "true", out double b), careless = Won(450, "own", 0.25, "true", out double c), always = Won(350, "always", 0, "true", out _), never = Won(350, "never", 0, "true", out _), helped = Won(550, "own", 0.1, "true", out double d, 2), shy = Won(550, "own", 0.1, "kept", out double e);
        told = $"good {good:0.00} ({a:0.0} left), slow {slow:0.00} ({b:0.0}), careless {careless:0.00} ({c:0.0}), always still {always:0.00}, never still {never:0.00}, slow after two losses {helped:0.00} ({d:0.0}), slow who kept things back {shy:0.00} ({e:0.0})"; Console.WriteLine("   " + told);
        Check(good >= 0.95, "too hard for steady hands: " + told); Check(slow >= 0.6, "too hard: " + told); Check(helped >= 0.85 && helped >= slow, "losing does not help: " + told); Check(shy >= slow, "keeping things back does not help: " + told); Check(always <= 0.05, "standing still is enough: " + told); Check(never <= 0.15, "not listening is enough: " + told);
    }

    static void SteleRules()
    {
        GameFlow f = AtReading(); World w = f.World; AtStone(f); Says(f, "ui.stele.do_cut"); NameReading r = w.Reading; Check(r != null && f.Screen == GameScreen.Play && !w.IsSafePoint && f.InteractPrompt == f.T("ui.prompt.stele.cut").Replace("[[Interact]]", "") || f.InteractPrompt != null, "it began"); Whole(f.TrialLine); f.Press(GameAction.Interact); w.Tick(default); Check(r.Cutting, "one key"); for (int i = 0; i < 60; i++) w.Tick(default); Equal(1, r.Cuts, "one stroke");
        w.Tick(new PlayerInput { Press = Command.Slash, AimPoint = w.PlayerPos }); Equal(PlayerAction.None, w.Action, "a blade is no chisel");
        while (!(r.Own && w.PartOf(r) == ReadingPart.Open)) { w.Tick(default); Check(w.Reading == r, "his name never came"); } int hp = w.PlayerHp, calls = r.CallsLeft; w.Chisel(); for (int i = 0; i < 20; i++) w.Tick(default); Check(r.Slips == 1 && r.Cuts == 0 && w.PlayerHp < hp && r.CallsLeft == calls - 1, "answered"); w.PlayerHp = 1; while (!(r.Own && w.PartOf(r) == ReadingPart.Open)) w.Tick(default); for (int i = 0; i < 20; i++) w.Tick(new PlayerInput { Move = new Vec2(1, 0), AimPoint = w.PlayerPos }); Check(r.Slips == 2 && w.PlayerHp == 1, "a step is an answer, and nobody dies of it");
        for (int i = 0; i < 900 && w.Reading != null; i++) w.Tick(new PlayerInput { Move = new Vec2(0, -1), AimPoint = w.PlayerPos }); Check(w.Reading == null && w.SteleLosses == 0 && w.CanWalk, "walking away is free");
        int day = w.Day, years = w.Years; Settle(f); w.RehearseStand(w.SteleSpots(Place.Mount).stone + new Vec2(0, -0.7f)); f.Autopilot = Idle; w.BeginReading(); for (int i = 0; i < 4000 && f.Screen == GameScreen.Play; i++) Frames(f, 1); Check(w.SteleLosses == 1 && w.Day == day + 1 && w.Years <= years - 1 && f.Screen == GameScreen.Talk, "lost"); Whole(f.TalkLine); f.Press(GameAction.Back); Settle(f); Check(w.CanBeginReading, "again the next night"); w.BeginReading(); Check(w.Reading.Helped && w.Reading.CallsLeft == w.Stele.Calls - 3 + w.Stele.HelpCalls, "somebody coughs");
        f = AtReading(); w = f.World; int plain = w.SteleStrokes; w.Hear("stele.stub"); w.Hear("stele.lungs"); Equal(plain - 2 * w.Stele.ClueStrokes, w.SteleStrokes, "who looked has less to cut");
    }

    static void SteleEnds()
    {
        GameFlow Freed(string name = "true") { GameFlow f = AtReading(name); f.World.Hear("stele.freed"); AtStone(f); return f; }
        GameFlow g = Freed(); World v = g.World; Check(g.TalkOptions.Count == 3 && SaysOffers(g, "ui.stele.do_swap") && SaysOffers(g, "ui.stele.do_share"), "what can be written: " + g.TalkOptions.Count);
        Says(g, "ui.stele.do_swap"); Check(v.SteleEnd == "swap" && v.StonecutterLand == Place.Nether && v.Bag.Exists(i => i.Def.Id == "charm.leftchisel"), "he went"); AtStone(g); Settle(g); Stand(g, v.SteleSpots(Place.Mount).man); Check(v.TalkPartner != Cutter, "still there"); GameFlow n = OnLand(Place.Nether); n.World.RehearseStele(3); n.World.Heard.Add("stele_end.swap"); n.World.Heard.Add("stele.ended.0"); MeetCutter(n); Says(n, "talk.ask.stele_later"); Says(n, "talk.ask.stele_seller");
        g = Freed(); v = g.World; int years = v.Years; Says(g, "ui.stele.do_share"); Check(v.SteleEnd == "share" && v.Years == years - 12 && v.StonecutterLand == Place.Plain && v.Bag.Exists(i => i.Def.Id == "ring.halfstone"), "half each"); AtStone(g); v.PassDays(v.Stele.LiveDays + 1); Check(v.HasGone(Cutter), "nobody lives for ever");
        g = Freed(); v = g.World; Check(!v.CanEndStele("nameless"), "nobody has seen the tower"); v.Heard.Add("seen.ntower"); g.Press(GameAction.Back); g.Press(GameAction.Interact); Says(g, "ui.stele.do_nameless"); Equal(g.T("role.stonecutter"), g.LabelOf(Cutter), "nobody can say it"); AtStone(g); Check(!g.TalkLine.Contains(g.Session.Names.Of(Cutter).BirthName), "not on the stone either");
        g = Freed(); v = g.World; Check(!v.CanEndStele("crossed"), "too early"); v.RestoreOrigin("boat_child"); v.Heard.Add("past_end.kept"); g.Press(GameAction.Back); g.Press(GameAction.Interact); Says(g, "ui.stele.do_crossed"); Check(v.SteleEnd == "crossed" && v.Bag.Exists(i => i.Def.Id == "charm.redseal"), "struck out before"); AtStone(g);
        g = Freed("false"); g.World.RestoreOrigin("boat_child"); g.World.Heard.Add("past_end.kept"); Check(!g.World.CanEndStele("crossed"), "it was not that name");
        foreach (string end in new[] { "share", "nameless", "crossed" }) { GameFlow p = OnLand(Place.Plain); NamePlayer(p, "Lâm Khê"); p.World.RehearseStele(3); p.World.Heard.Add("stele_end." + end); p.World.Heard.Add("stele.ended.0"); MeetCutter(p); Says(p, "talk.ask.stele_later"); Says(p, "talk.ask.stele_seller"); AtStone(p); }
        // The days do not wait.
        g = AtReading(); v = g.World; v.PassDays(12); Equal(null, v.SteleEnd, "not yet"); v.PassDays(1); Check(v.SteleEnd == "gone" && v.HasGone(Cutter) && v.StonecutterLand == null, "he did it himself"); AtStone(g); g = OnLand(Place.Plain); v = g.World; v.PassDays(10); v.RehearseStele(1); v.PassDays(400); Equal("missed", v.SteleEnd, "nobody came back"); Frames(g, 3); string cook = v.WildFolk.Find(x => x.Def.Trade == "noodle").Def.Id; Settle(g); Stand(g, v.PersonOf(cook).Position + new Vec2(-0.5f, -0.6f)); g.Press(GameAction.Interact); Says(g, "talk.ask.stele_where"); GameFlow never = OnLand(Place.Plain); never.World.PassDays(900); Check(never.World.SteleEnd == null && never.World.StonecutterLand == Place.Plain, "whoever never met him missed nothing");
    }

    static void SteleSaved() => WithStore(store =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v39.json"), store.MainPath, true); // written by a version before
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.PersonOf(Cutter) != null && w.SteleStage == 0 && w.StonecutterLand == Place.Plain && f.Session.Names.Has(Cutter), "he arrived with the rest"); w.PassDays(12); w.RehearseStele(3, "false", "kept", "cut"); w.ShowStele(); w.Hear("stele.lost." + w.Day); Settle(f); w.GreatHere.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving"); string text = File.ReadAllText(store.MainPath);
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); World v = f.World; Check(v.SteleTarget == "nobody" && v.SteleStage == 3 && v.SteleShownDay == w.SteleShownDay && v.SteleLosses == 1 && v.SteleThread == "cut", "forgotten"); Equal(text, SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), "changed");
    });

    static void SteleData()
    {
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"trade\": \"stonecutter\"", "\"trade\": \"mason\"", "somebody else"); Bad("\"cutMs\": 600", "\"cutMs\": 605", "half a tick"); Bad("\"cutMs\": 600", "\"cutMs\": 1300", "a stroke that cannot end in time"); Bad("\"clueStrokes\": 2", "\"clueStrokes\": 2, \"luck\": 1", "a word nobody reads");
        FolkCatalog folk = FolkCatalog.Parse(json.Replace("\"swapItem\": \"charm.leftchisel\"", "\"swapItem\": \"charm.dragon\""), tuning, Words()); Throws<DataException>(() => ItemCatalog.Parse(Data().Items, tuning, folk), "a thing nobody made");
        string drawn = File.ReadAllText(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")); foreach (string k in "stele_blank stele_cloth stele_cut stele_stub stele_work stele_seal stele_thread stele_book item_charm_leftchisel item_ring_halfstone item_charm_blankstone item_charm_redseal".Split(' ')) Check(drawn.Contains("\"" + k + "\""), "not drawn: " + k);
        string code = File.ReadAllText(Path.Combine(dataDir, "..", "Core", "SteleTalk.cs")), words = File.ReadAllText(Path.Combine(dataDir, "text.vi.json")); foreach (Match m in Regex.Matches(code, "\"((?:ui|talk)\\.[a-z_0-9.]+[a-z0-9])\"")) Check(words.Contains("\"" + m.Groups[1].Value + "\":"), "no words: " + m.Groups[1].Value);
        void Has(string start, string ends) { foreach (string k in ends.Split(' ')) Check(words.Contains("\"" + start + k + "\":"), "no words: " + start + k); }
        Has("talk.ask.stele_name_", "true false him kept"); Has("talk.stonecutter.name_", "true false him kept"); Has("talk.ask.stele_hour_", "true false kept"); Has("talk.stonecutter.hour_", "true false kept"); Has("talk.ask.stele_thread_", "own cut kept"); Has("talk.stonecutter.thread_", "own cut kept"); Has("talk.stonecutter.packing_", "1 2 3"); Has("talk.stonecutter.why_", "self him nobody"); Has("ui.stele.text_", "self him nobody"); Has("ui.stele.blank_", "self him nobody"); Has("ui.stele.do_", "swap share nameless crossed"); Has("ui.stele.end_", "swap share nameless crossed crossed_new"); Has("ui.stele.after_", "swap share nameless crossed gone missed"); Has("talk.stonecutter.after_", "swap share nameless crossed gone missed"); Has("talk.stonecutter.later_", "swap share nameless crossed"); Has("talk.stele.slip.", "noodle innkeeper healer fisher duelist back"); Has("talk.noodle.stele_", "gone missed");
    }
}
