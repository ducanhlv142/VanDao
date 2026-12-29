using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    /// <summary>On the old cushion, after whatever happened before.</summary>
    static GameFlow Inside(string seed, Action<World> history = null, string save = "no-such-folder/slot.json")
    {
        GameFlow f = Foot(seed, save);
        World w = f.World;
        w.Realm = Realm.Core; w.Grades[0] = Grade.Flawed; w.Grades[1] = Grade.Sound;
        w.Years = 300; w.Coins = 100; w.Pages = 3;
        history?.Invoke(w);
        if (w.LeadsSect && w.PersonOf(w.StudentId) == null) throw new CheckFailed("no student");
        Go(f, Place.Forest); Go(f, Place.Slope);
        w.Heard.Add("cave_open");
        Go(f, Place.Cave);
        Stand(f, w.Map(Place.Cave).Points["seat"]);
        Check(w.AtSeat, "not on the cushion");
        return f;
    }

    static void Kind(World w)
    {
        w.Hear("told_abbot"); w.Hear("seeker_in"); w.Hear("root_asked");
        w.HearOfRoot(); w.Root = RootState.Carried; w.Cure(true);
        w.AcceptSearch(); w.Sister = SisterState.Home; w.SisterBody.Position = w.SisterBody.Def.Work; w.HasHerLamp = true; w.GiveHerLamp();
    }

    static void Cruel(World w)
    {
        w.Duelist = DuelistState.Dead; w.DuelistHp = 0;
        w.FerrymanMemories.Clear();
        foreach (Villager v in w.Villagers) { v.Memories.Clear(); v.Memories.Add(new NpcMemory { Id = "memory." + v.Def.Id + ".1", Kind = "saw_kill", SubjectId = World.PlayerId, ObjectId = World.DuelistId, Source = "saw", TimeMs = 1 }); }
    }

    static void WithSect(World w, bool taught)
    {
        w.LearnOfFounding();
        Check(w.TakeStudent(Trade(w, "porter")), "student");
        w.Found("Gió Bến", "dao", "vì thế");
        w.Deposit();
        if (taught) w.Teach();
    }

    static void ShutDoor(GameFlow f, int years, bool wake)
    {
        CloseBoard(f);
        Stand(f, f.World.Map(Place.Cave).Points["seat"]);
        f.Press(GameAction.Interact);
        Choose(f, "ui.seat.seclude");
        int n = f.TalkOptions.ToList().FindIndex(o => o.Text.StartsWith(f.T("ui.seclude.years").Replace("{0}", years.ToString())));
        Check(n >= 0, years + " years were not offered: " + f.TalkLine);
        f.Press(GameAction.Choice1 + n);
        Choose(f, wake ? "ui.seclude.wake" : "ui.seclude.shut");
        Equal(f.T("ui.out"), f.TalkTitle, "the board on the way out");
    }

    static string History(World w) => string.Join("\n", w.Chronicle.Select(h => h.Day + " " + h.Kind + " " + h.PersonId + " " + h.OtherId));

    static void SeclusionOffered()
    {
        GameFlow f = Inside("w1", w => { w.Realm = Realm.Qi; w.Coins = 11; w.Years = 48; });
        World a = f.World;
        a.Coins = 11;
        Equal("food", a.SeclusionProblem(1), "without food");
        Equal("realm", a.SeclusionProblem(10), "ten years on an empty stomach");
        a.Coins = 12; a.Years = 6;
        int day = a.Day;
        ShutDoor(f, 1, false);
        Check(a.Coins == 0 && a.Day == day + 360 && a.Years == 5 && a.Progress >= 80000, "a year: " + a.Coins + " " + (a.Day - day) + " " + a.Years + " " + a.Progress);
        a.Realm = Realm.Foundation; a.Grades[0] = Grade.Sound;
        Equal("years", a.SeclusionProblem(1), "nothing left to spend");
        a.Seclude(1, false);
        Equal(day + 360, a.Day, "sat anyway");
        a.Years = 105;
        Equal(null, a.SeclusionProblem(100), "exactly enough");
        a.Years = 104;
        Equal("years", a.SeclusionProblem(100), "one short");
        a.PlayerPos = new Vec2(1, 1);
        Equal("place", a.SeclusionProblem(1), "in the wrong place");
    }

    static void SeclusionCentury()
    {
        int most = 0;
        for (int s = 0; s < 12; s++)
        {
            Action<World> past = s % 2 == 0 ? (Action<World>)Kind : Cruel;
            GameFlow f = Inside("c" + s, past), g = Inside("c" + s, past);
            World w = f.World;
            int coins = w.Coins, years = w.Years, day = w.Day, qi = w.MaxQi;
            string bag = BagOf(w);
            ShutDoor(f, 100, false); ShutDoor(g, 100, false);
            Equal(History(w), History(g.World), "the same world twice");
            Equal(day + 36000, w.Day, "days"); Equal(years - 100, w.Years, "years"); Equal(coins, w.Coins, "coins"); Equal(bag, BagOf(w), "things");
            Equal(100, w.LongestRetreat, "longest");
            if (s % 2 == 0) { Check(w.MaxQi > qi && w.Grades.Take((int)w.Realm).All(x => x == Grade.Perfect), "nothing gained"); Check(w.Chronicle.Any(h => h.Kind == "raid.kept"), "nobody kept the door"); }
            else Check(w.Grades[0] == Grade.Flawed && w.Chronicle.Any(h => h.Kind == "raid.slept"), "undisturbed without a keeper");
            Check(!w.DuelistAlive && w.Sister == SisterState.Gone && !w.Heard.Contains("seeker_in"), "somebody outlived their years");
            foreach (LifeDef l in w.Seclusion.Lives) if (l.Heirs) Equal(l.Id != w.Paths.NoviceId || s % 2 == 0, w.IsHeir(l.Id), l.Id);
            int before = 0;
            var gone = new HashSet<string>();
            foreach (Happening h in w.Chronicle)
            {
                Check(h.Day >= before, "out of order"); before = h.Day;
                Check(h.PersonId == null || !gone.Contains(h.PersonId), h.PersonId + " acts after death: " + h.Kind);
                if (h.Kind.StartsWith("died.")) gone.Add(h.PersonId);
                if (h.Kind.StartsWith("heir.")) Check(gone.Add(h.OtherId), h.OtherId + " died twice");
            }
            var holders = w.Seclusion.Lives.Where(l => l.Heirs).Select(l => w.HolderOf(l.Id)).ToList();
            Check(holders.Distinct().Count() == holders.Count && holders.All(h => !gone.Contains(h) && f.Session.Names.Has(h)), "holders");
            Equal(f.Session.Names.People.Count(), f.Session.Names.People.Select(p => p.BirthName).Distinct().Count(), "two people of one name");
            foreach (Happening h in w.Chronicle.Where(x => x.Kind == "heir.kin" || x.Kind == "heir.brother"))
                Equal(f.Session.Names.Of(h.OtherId).Surname, f.Session.Names.Of(h.PersonId).Surname, "a family of two surnames");
            Check(w.Chronicle.Count(h => h.Kind.StartsWith("in.")) == 1, "went in once");
            most = Math.Max(most, w.Chronicle.Count);
        }
        Console.WriteLine("      (100 năm: nhiều nhất " + most + " dòng trong sổ)");
        // The body remembers the longest time, not the sum, and ten years twice are not twenty.
        GameFlow t = Inside("w1", Kind);
        int start = t.World.MaxQi;
        ShutDoor(t, 10, false);
        int ten = t.World.MaxQi;
        ShutDoor(t, 10, false);
        Check(ten > start && t.World.LongestRetreat == 10 && t.World.Retreats == 2, "longest of two");
        Check(t.World.MaxQi - ten <= t.World.Way.GradeQi * 2, "it adds up");
    }

    static void SeclusionBranches()
    {
        for (int s = 0; s < 4; s++)
        {
            GameFlow f = Inside("b" + s, Kind), g = Inside("b" + s, Cruel);
            ShutDoor(f, 100, false); ShutDoor(g, 100, false);
            World a = f.World, b = g.World;
            Check(a.Chronicle.Any(h => h.Kind == "heir.brother") && b.Chronicle.Any(h => h.Kind == "heir.temple") && a.Fare < b.Fare, "the boat: " + a.Fare + " and " + b.Fare);
            Check(a.TempleName != b.TempleName && !a.CanSellYear, "the house across the river");
            Check(a.LampLit && !b.LampLit, "the lamp");
            Check(a.SabreWith != null && b.SabreWith != null && !a.KnowsKiller(a.SabreWith) && b.KnowsKiller(b.SabreWith), "the sabre");
        }
        // Ten years are enough to see it.
        GameFlow k = Inside("w1", Kind), c = Inside("w1", w => { Cruel(w); w.HearOfRoot(); });
        ShutDoor(k, 10, false); ShutDoor(c, 10, false);
        Check(k.World.TempleRenamed && !c.World.TempleRenamed && k.World.IsHeir(Trade(k.World, "herbalist")), "ten years changed nothing");
        Check(k.World.Sister == SisterState.Home && c.World.Sister == SisterState.Gone, "the sister");
        // Told where she is, he goes himself. Her years are short unless somebody brought the lamp back.
        GameFlow told = Inside("w1", w => { w.AcceptSearch(); w.Sister = SisterState.Met; w.TellDuelist("told_truth"); });
        ShutDoor(told, 1, false);
        Check(told.World.Sister == SisterState.Home && Has(told.World.DuelistMemories, "saw_return"), "he did not go");
        told.World.HasHerLamp = true;
        ShutDoor(told, 10, false);
        Check(told.World.Chronicle.Any(h => h.Kind == "died.sister_short") && !told.World.HasHerLamp && told.World.Duelist == DuelistState.Peace, "short years");
    }

    static void SeclusionWoken()
    {
        GameFlow f = Inside("w1");
        World w = f.World;
        int day = w.Day;
        ShutDoor(f, 10, true);
        Equal("raid", w.LastRetreat.Woken, "what opened the door");
        Check(w.Day - day >= 720 && w.Day - day < 3600 && w.LongestRetreat < 10 && w.Grades[0] == Grade.Flawed && w.Hunted, "when");
        CloseBoard(f);
        Down(f);
        Check(!w.Hunted && w.Place == Place.Cave, "it was not driven off");
        f.Autopilot = Idle;
        Frames(f, 120);
        // With a keeper nothing gets as far as the door.
        GameFlow g = Inside("w1", x => x.Hear("seeker_in"));
        ShutDoor(g, 10, true);
        Check(g.World.LastRetreat.Woken == null && g.World.Chronicle.Any(h => h.Kind == "raid.kept"), "the keeper slept");
        Equal(Grade.Perfect, g.World.Grades[1], "refined");
    }

    static void SeclusionSect()
    {
        // Untaught: the treasury runs dry on a day that can be worked out, and somebody knocks.
        GameFlow f = Inside("w1", w => { WithSect(w, false); w.Hear("seeker_in"); });
        World a = f.World;
        ShutDoor(f, 1, true);
        Check(a.LastRetreat.Woken == "short" && a.StudentId != null && a.Sect.Treasury == 0 && a.LeadsSect, "nobody knocked");
        GameFlow g = Inside("w1", w => { WithSect(w, false); w.Hear("seeker_in"); });
        ShutDoor(g, 1, false);
        Check(g.World.StudentId == null && Has(g.World.PersonOf(Trade(g.World, "porter")).Memories, "went_unpaid") && g.World.Sect != null, "stayed hungry");
        // Taught: calls once, and after ten years it is no longer the player's to lead.
        GameFlow h = Inside("w1", w => { WithSect(w, true); w.Hear("seeker_in"); });
        World b = h.World;
        ShutDoor(h, 10, true);
        Equal("calls", b.LastRetreat.Woken, "the call");
        CloseBoard(h);
        Go(h, Place.Slope); Go(h, Place.Forest); Go(h, Place.Landing);
        Frames(h, 300);
        b.Coins = 40;
        string porter = Trade(b, "porter");
        Tell(h, porter, null);
        int money = b.Sect.Treasury;
        Tell(h, porter, "talk.ask.help_sect");
        Check(b.Coins == 25 && b.Sect.Treasury == money && !b.CanHelpSect, "helped");
        Stand(h, b.PersonOf(porter).Position + new Vec2(-0.5f, -0.6f));
        h.Press(GameAction.Interact); Choose(h, "talk.ask.ledger"); CloseBoard(h);
        Go(h, Place.Forest); Go(h, Place.Slope); Go(h, Place.Cave);
        ShutDoor(h, 100, true);
        Check(b.LastRetreat.Woken == null && !b.LeadsSect && b.Sect.LeaderId == b.StudentId && b.IsHeir(porter) && b.Sect.Name == "Gió Bến", "the house after its founder");
        Check(b.Sect.Treasury >= 0 && b.Sect.Ledger.Sum(e => e.Amount) == b.Sect.Treasury && b.Sect.Ledger.All(e => h.HasText("ledger." + e.Kind)), "the ledger");
        Check(b.Chronicle.Count(x => x.Kind == "sect.leads") == 1 && b.Chronicle.Any(x => x.Kind == "sect.heir"), "who led");
        // Nobody is asked for help and the door stays shut: they manage, and it costs.
        GameFlow q = Inside("w1", w => { WithSect(w, true); w.Hear("seeker_in"); });
        ShutDoor(q, 10, false);
        Check(q.World.Chronicle.Any(x => x.Kind == "sect.paid_alone") && q.World.Sect.Ledger.Any(e => e.Kind == "years_ransom") && q.World.Sect.Treasury >= 0, "paid alone");
    }

    static void SeclusionSabre()
    {
        string Porter100(GameFlow f)
        {
            CloseBoard(f);
            Go(f, Place.Slope); Go(f, Place.Forest); Go(f, Place.Landing);
            Frames(f, 300);
            return Trade(f.World, "porter");
        }
        int Sabres(World w) => w.Bag.Count(i => i.Def.Id == World.Sabre) + w.Spots.Sum(s => s.Items.Count(i => i == World.Sabre)) + (w.SabreWith == null ? 0 : 1);
        GameFlow a = Inside("w1");
        ShutDoor(a, 100, false);
        Equal(1, Sabres(a.World), "one sabre at peace");
        string porter = Porter100(a);
        Tell(a, porter, "talk.ask.sabre");
        Check(a.World.Bag.Any(i => i.Def.Id == World.Sabre && i.How == "given" && i.FromId == a.World.HolderOf(porter)) && Sabres(a.World) == 1, "it was not given");
        GameFlow b = Inside("w1", Cruel);
        ShutDoor(b, 1, false);
        Check(b.World.DuelistBuried && !b.World.DuelistInSight && Sabres(b.World) == 1 && b.World.SabreWith != null, "left lying there");
        porter = Porter100(b);
        Tell(b, porter, "talk.ask.sabre");
        Check(b.World.SabreWith == porter, "given to the killer");
        b.World.PersonOf(porter).Memories.Clear();
        b.World.Coins = 30;
        Tell(b, porter, "talk.ask.sabre_buy");
        Check(b.World.Coins == 0 && b.World.SabreWith == null && Sabres(b.World) == 1, "not sold");
        // Whoever already carries it keeps it.
        GameFlow c = Inside("w1", w => { Cruel(w); w.Spots.Find(s => s.Def.Id == "landing.body").Items.Clear(); w.Gain(World.Sabre, "body", null); });
        ShutDoor(c, 100, false);
        Check(c.World.SabreWith == null && Sabres(c.World) == 1 && c.World.Chronicle.Any(h => h.Kind == "buried"), "it left the bag");
    }

    /// <summary>Opens every answer of everybody within reach once, and every answer behind it.</summary>
    static void AskEverything(GameFlow f, string who)
    {
        Vec2 at = who == World.FerrymanId ? f.World.FerrymanAt + new Vec2(0, -0.9f) : f.World.WhereIs(who) + new Vec2(f.World.WhereIs(who).X < 1.5f ? 0.6f : -0.5f, -0.6f);
        void Say() { Stand(f, at); if (f.World.TalkPartner != who) return; f.Press(GameAction.Interact); Whole(f.TalkLine); Whole(f.TalkTitle); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); }
        Say();
        int n = f.TalkOptions.Count;
        Check(n <= 6, who + " offers " + n);
        for (int i = 0; i < n; i++)
        {
            if (i >= f.TalkOptions.Count) break;
            string text = f.TalkOptions[i].Text;
            if (text.StartsWith(f.T("talk.ask.landing")) || text.StartsWith(f.T("talk.ask.reeds")) || text.StartsWith(f.T("talk.ask.to_temple").Replace(f.World.Paths.TempleName, f.World.TempleName)) || text == f.T("talk.ask.watch") || text == f.T("talk.ask.trial")) continue;
            f.Press(GameAction.Choice1 + i);
            if (f.Screen == GameScreen.Talk) { Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); }
            if (f.Screen != GameScreen.Play) { for (int k = 0; k < 3 && f.Screen != GameScreen.Play; k++) f.Press(GameAction.Back); }
            if (f.Screen != GameScreen.Play) f.Press(GameAction.Back);
            Say();
        }
        CloseBoard(f);
    }

    static void SeclusionTalk()
    {
        var jobs = new List<(int years, int past)>();
        foreach (int years in World.Spans) for (int past = 0; past < 4; past++) jobs.Add((years, past));
        foreach (var (years, past) in jobs)
        {
            GameFlow f = Inside("t" + past, w =>
            {
                w.BecomeOrigin(new[] { "boat_child", "fallen_disciple", "river_blood", "boat_child" }[past]);
                w.LearnOfTemple(); w.LearnOfVein();
                if (past == 0) Kind(w); else if (past == 1) Cruel(w); else if (past == 2) WithSect(w, true);
                else foreach (Villager v in w.Villagers) { v.Memories.Clear(); v.Memories.Add(new NpcMemory { Id = "memory." + v.Def.Id + ".1", Kind = new[] { "saw_struck_unready", "saw_flight" }[v.Def.Trade == "porter" ? 1 : 0], SubjectId = World.PlayerId, Source = "saw", TimeMs = 1 }); }
                w.Coins = 500;
            });
            World x = f.World;
            ShutDoor(f, years, false);
            foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
            if (f.TalkOptions.Count > 1) { f.Press(GameAction.Choice1); for (int i = 0; i < 12 && f.TalkOptions.Count > 1 && f.TalkOptions[0].Text == f.T("ui.chron.next"); i++) { Whole(f.TalkLine); f.Press(GameAction.Choice1); } }
            CloseBoard(f);
            if (x.Heard.Contains("seeker_in")) AskEverything(f, Seeker);
            Go(f, Place.Slope); Go(f, Place.Forest);
            AskEverything(f, Collier);
            Go(f, Place.Landing);
            Frames(f, 300);
            foreach (string who in x.Villagers.Select(v => v.Def.Id).Concat(new[] { World.FerrymanId })) AskEverything(f, who);
            if (x.Duelist == DuelistState.Peace) { Stand(f, x.DuelistPos + new Vec2(-0.6f, -0.6f)); if (x.TalkPartner == World.DuelistId) { f.Press(GameAction.Interact); Whole(f.TalkLine); CloseBoard(f); } }
            // Across the river the fare is taken once, and without it nobody rows.
            int fare = x.Fare;
            if (fare > 0)
            {
                x.Coins = fare - 1;
                x.TravelTo(Place.Temple);
                Equal(Place.Landing, x.Place, "rowed for nothing");
                Stand(f, tuning.FerrymanSpot + new Vec2(0, -0.9f));
                f.Press(GameAction.Interact);
                f.TalkOptions.First(o => o.Text.Contains(x.TempleName)).Pick();
                Equal(f.T("talk.heir.no_fare"), f.TalkLine, "too poor");
                CloseBoard(f);
            }
            x.Coins = fare + 300;
            x.TravelTo(Place.Temple);
            Check(x.Place == Place.Temple && x.Coins == 300, "the fare");
            foreach (Villager v in x.TempleFolk) if (x.IsHere(v)) AskEverything(f, v.Def.Id);
            x.TravelTo(Place.Landing);
            Check(x.Place == Place.Landing, "the way back");
            Equal(null, f.ErrandLine == null || !f.ErrandLine.Contains("[") ? null : f.ErrandLine, "what to do next");
            Whole(f.StandingLine);
        }
    }

    static void SeclusionWords()
    {
        GameFlow f = Foot();
        foreach (string k in World.HappeningKinds) Check(f.HasText("chron." + k), "chron." + k);
        foreach (string t in new[] { "ferryman", "duelist", "sister", "fisher", "herbalist", "healer", "porter", "abbot", "novice", "wanderer", "collier", "seeker" }) Check(f.HasText("talk.after." + t), t);
        foreach (LifeDef l in f.World.Seclusion.Lives) if (l.Heirs) Check(f.HasText("talk.heir." + (l.Id == World.FerrymanId ? "ferryman" : f.World.PersonOf(l.Id).Def.Trade)), l.Id);
        foreach (string k in TalkLines.Kinds) if (k != "heard_fight") Check(f.HasText("talk.tale." + k) && f.HasText("talk.legend." + k), k);
        foreach (string k in new[] { "place", "realm", "years", "food" }) Check(f.HasText("ui.seclude.no." + k), k);
        foreach (string k in new[] { "raid", "short", "calls" }) Check(f.HasText("ui.out.woken." + k), k);
        foreach (string k in new[] { "founding", "deposit", "income", "upkeep", "upkeep_part", "years_income", "years_upkeep", "years_shared", "years_ransom", "help", "help_paid" }) Check(f.HasText("ledger." + k), k);
        string json = Data().Folk;
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"heirLeast\": 22", "\"heirLeast\": 50", "a span that runs backwards");
        Bad("{\"id\": \"npc.ben_tro.luc_nghi\", \"regionId\"", "{\"id\": \"npc.nobody\", \"regionId\"", "a life of nobody");
        Bad("\"density\": 1,", "\"density\": 1, \"speed\": 2,", "an unknown field");
    }

    static void SeclusionSaved() => WithStore(store =>
    {
        // Written by the version before seclusion, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v13.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another");
        f.Press(GameAction.Load);
        Equal(f.T("ui.load.done"), f.Message, "the old save");
        World w = f.World;
        Check(w.Place == Place.Cave && w.Years == 230 && w.Sect?.Name == "Gió Bến" && w.Sister == SisterState.Met && w.Realm == Realm.Core && w.Heard.Contains("told_abbot"), "the old save lost something");
        Check(w.Retreats == 0 && w.Chronicle.Count == 0 && w.Fare == 0 && w.HolderOf(World.FerrymanId) == World.FerrymanId, "it knows a future");
        void Again(string where)
        {
            CloseBoard(f);
            Frames(f, 60);
            f.Press(GameAction.Save);
            Equal(f.T("ui.save.done"), f.Message, "saving " + where);
            string text = File.ReadAllText(store.MainPath);
            string history = History(w);
            f = Started(store.MainPath, "another");
            f.Press(GameAction.Load);
            Equal(f.T("ui.load.done"), f.Message, "loading " + where);
            Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where);
            w = f.World;
            Equal(history, History(w), "history " + where);
        }
        foreach (int years in new[] { 1, 10, 100 })
        {
            w.PlayerPos = w.Map(Place.Cave).Points["seat"];
            ShutDoor(f, years, false);
            int qi = w.MaxQi;
            Again("after " + years);
            Equal(qi, w.MaxQi, "what the body kept");
        }
        Equal(3, w.Retreats, "times");
        string json = File.ReadAllText(store.MainPath);
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"kind\": \"in.100\"", "\"kind\": \"in.1000\"", "an unknown event");
        Bad("\"duelistBuried\": false", "\"duelistBuried\": true", "buried without a killer");
        Bad("\"personId\": \"" + w.HolderOf(World.FerrymanId) + "\"", "\"personId\": \"npc.nobody\"", "a holder nobody named");
        Bad("\"sabreWith\": \"" + w.SabreWith + "\"", "\"sabreWith\": \"npc.nobody\"", "the sabre with nobody");
    });
}
