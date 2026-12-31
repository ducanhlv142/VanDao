using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using VanDao.Core;

static partial class CoreTests
{
    const string TellerId = "npc.ngoai_de.storyteller", TwinId = "npc.vong_trieu.namesake";
    static GameFlow Fresh(Place land = Place.Plain, string seed = "road1", string save = "no-such-folder/slot.json") { GameFlow f = OnLand(land, Realm.Foundation, seed, save); NamePlayer(f, "Lâm Khê"); f.World.Heard.RemoveWhere(s => s.StartsWith("fame.")); f.World.Heard.Add("fame.did.foundation.0"); f.World.Heard.Add("fame.as.duelist_peace.hush"); return f; }
    static void LetCalm(GameFlow f) { World w = f.World; Shut(f); f.Autopilot = Idle; for (int i = 0; i < 42; i++) { Settle(f); if (f.Screen == GameScreen.Talk) CloseBoard(f); Frames(f, 12); } }
    static void AtBoard(GameFlow f) { World w = f.World; Shut(f); Settle(f); w.RehearseStand(w.PosterIn(w.Place).board + new Vec2(0, -0.7f)); f.Autopilot = Idle; Frames(f, 1); Settle(f); Shut(f); Equal(World.PosterSpot, w.WildThing, "the board"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Equal(GameScreen.Talk, f.Screen, "the board opens"); Whole(f.TalkLine); Check(f.TalkOptions.Count <= 6, "too much"); }
    static void Speak(GameFlow f, string id) { World w = f.World; Shut(f); Settle(f); f.Autopilot = Idle; Frames(f, 1); Settle(f); w.RehearseStand(w.PersonOf(id).Position + new Vec2(-0.5f, -0.6f)); f.Autopilot = Idle; Frames(f, 1); Settle(f); Shut(f); Equal(id, w.TalkPartner, "who would answer"); f.Press(GameAction.Interact); Whole(f.TalkLine); }
    static void OnRoad(GameFlow f, string act) { World w = f.World; Shut(f); Settle(f); w.RehearseStand(w.PlayerPos); w.RehearseFame(act); Check(w.Road != null && w.Road.Act.Id == act, "nobody came: " + act); w.RehearseStand(w.Road.People[0].Position + new Vec2(-0.8f, -0.2f)); f.Autopilot = Idle; Frames(f, 1); Check(w.Road != null, "gone"); Greet(f); Whole(string.Join(" ", f.TalkOptions.Select(o => o.Text))); }
    static string Owner(World w) => w.WildFolk.Find(v => v.Def.Trade == "noodle").Def.Id;
    static void Dress(World w, params string[] ids) { foreach (string id in ids) { Item i = w.Bag.Find(x => x.Def.Id == id); if (i == null) { foreach (SpotState s in w.Spots) s.Items.Remove(id); w.Gain(id, "found", null); i = w.Bag.Find(x => x.Def.Id == id); } w.Wear(i); Check(w.IsWorn(i), "not put on: " + id); } }

    static void FameSpots()
    {
        foreach (string seed in new[] { "road1", "w1", "w2", "w3", "w4" })
            foreach (Place land in World.PosterLands)
            {
                World w = OnLand(land, Realm.Foundation, seed).World; var (man, board) = w.PosterIn(land); WildMap g = w.LandMap.Ground; string at = seed + " " + land;
                Check(g.AllReached(new List<Vec2> { man, board + new Vec2(0, -0.7f) }, w.Floor, tuning.PlayerRadius), "out of reach: " + at);
                foreach (Vec2 p in new[] { man, board })
                {
                    Check(g.Solid.TrueForAll(c => Vec2.Distance(c.Position, p) > c.Radius + 0.3f), "inside something: " + at); foreach (Vec2 gate in g.Gates.Values) Check(Vec2.Distance(gate, p) > 2.5f, "in the gate: " + at);
                    Check(Vec2.Distance(p, w.PoolMiddle(land)) > 3.4f, "in the water: " + at); Check(w.KeeperIn(land) == null || Vec2.Distance(w.WardSpot(land), p) > 9, "in a den: " + at); Check(w.LandMap.Tide == null || w.LandMap.Tide.HeightAt(p) >= 0.9f, "under water: " + at);
                    foreach (Villager v in w.WildFolk) if (v.Def.Id != TellerId && v.Def.Id != TwinId && w.IsHere(v)) Check(Vec2.Distance(v.Position, p) > 1.6f, "on top of " + v.Def.Id + ": " + at);
                }
                Check(w.LandMap.FromRoad(board) < 9, "far from the road: " + at + " " + w.LandMap.FromRoad(board)); Equal((man, board), OnLand(land, Realm.Foundation, seed).World.PosterIn(land), "the same in every life of one world");
            }
    }

    static void FameSpreads()
    {
        GameFlow f = Fresh(); World w = f.World; w.PassDays(20); Equal("foundation", w.NameIn(Place.Plain).Id, "what they saw"); int day = w.Day;
        w.Heard.Add("calf_saved"); LetCalm(f); Deed calf = World.DeedOf("calf_saved"); Equal(day, w.DeedDay(calf), "written down"); Check(w.NameIn(Place.Coast) == calf && w.NameIn(Place.Plain) != calf, "first where it happened");
        w.PassDays(2); Check(w.NameIn(Place.Plain) == calf && w.NameIn(Place.Town) != calf, "then on the plain"); w.PassDays(2); Check(w.NameIn(Place.Town) == calf && w.NameIn(Place.Nether) != calf, "then beyond"); w.PassDays(2); Check(w.NameIn(Place.Nether) == calf, "last the dead"); Equal(calf, w.StuckName, "it sticks");
        ItemDef rice = w.Goods.Find("heal.meat"); string seller = Owner(w); Equal(90, w.FamePercent(Place.Plain), "cheaper"); Check(w.AskingPrice(seller, rice) <= w.PriceOf(seller, rice), "not dearer");
        w.TellAs(calf, "hush"); Check(w.NameIn(Place.Plain) != calf, "bought"); w.TellAs(calf, "grand"); Equal(4, w.WeightOf(calf), "bigger"); w.TellAs(calf, "true"); Equal(3, w.WeightOf(calf), "as it was"); Equal(1, w.Heard.Count(s => s.StartsWith("fame.as.calf_saved")), "one way at a time");
        // A bad thing told as it was is only a strange one.
        w.Heard.Add("fame.did.wrong_man." + w.Day); Equal("wrong_man", w.NameIn(Place.Plain).Id, "the newer of two alike"); Equal(115, w.FamePercent(Place.Plain), "dearer"); w.TellAs(World.DeedOf("wrong_man"), "true"); Equal(100, w.FamePercent(Place.Plain), "there were reasons");
        // The heavier one stays, the light ones are gone with those who saw them.
        w.Heard.Add("fame.did.curfew." + w.Day); w.PassDays(2); Equal("curfew", w.NameIn(Place.Plain).Id, "heavier"); w.PassDays(26 * World.YearDays); Equal("curfew", w.NameIn(Place.Plain).Id, "an old tale"); w.TellAs(World.DeedOf("curfew"), "hush"); Check(w.NameIn(Place.Plain) == null || w.WeightOf(w.NameIn(Place.Plain)) >= 5, "nobody is left who cared: " + w.NameIn(Place.Plain)?.Id);
        // Told on the way, once, and in the book.
        f = Fresh(); w = f.World; w.PassDays(3); Settle(f); LetCalm(f); Check(w.Heard.Contains("fame.called.Plain.foundation"), "never called"); f.World.Wayfarers = true; f.Press(GameAction.Ledger); Says(f, "ui.fame.open"); Check(f.TalkLine.Contains(f.T("fame.foundation.name")), f.TalkLine); Says(f, "ui.fame.back"); Shut(f);
        foreach (Deed d in World.Deeds) { w.Heard.Remove("fame.as.duelist_peace.hush"); w.Heard.RemoveWhere(s => s.StartsWith("fame.did.")); w.Heard.Add("fame.did." + d.Id + ".0"); w.PassDays(1); Check(w.NameIn(d.Land) != null, "never told: " + d.Id); f.Press(GameAction.Ledger); Says(f, "ui.fame.open"); Shut(f); }
    }

    static void FameWanted()
    {
        GameFlow f = Fresh(); World w = f.World; string who = Owner(w); w.PassDays(3); Settle(f); AtBoard(f); Check(f.TalkLine == f.T("ui.poster.empty.plain"), "nothing yet"); Shut(f);
        Dress(w, "weapon.tide", "head.hat"); w.RehearseWanted(who, 20); Check(w.Wanted.Count == 1 && w.WantedSum == 30 && w.Recognised && w.Likeness(w.Wanted[0]) == 3, "posted"); Check(w.Shuns(who), "she knows"); Equal(115, w.FamePercent(Place.Plain), "recognised"); AtBoard(f); Check(f.TalkLine.Contains(f.T("ui.poster.like_3")), f.TalkLine); w.Coins = 10; Shut(f); AtBoard(f); Check(!SaysOffers(f, "ui.poster.do_pay"), "no money");
        // Other things on, another person.
        OnRoad(f, "hunter"); Check(!SaysOffers(f, "road.fame.hunter.do_deny") && !SaysOffers(f, "road.fame.hunter.do_pay") && SaysOffers(f, "road.fame.hunter.do_go"), "the same from head to foot"); Shut(f);
        string robe = w.Goods.Items.First(i => i.Slot == GearSlot.Robe && i != w.Worn(GearSlot.Robe)?.Def).Id; Dress(w, robe); Equal(2, w.Likeness(w.Wanted[0]), "another robe"); Check(w.Recognised, "still seen"); OnRoad(f, "hunter"); Says(f, "road.fame.hunter.do_deny"); Check(w.Wanted.Count == 1 && w.Tally("fame.hunter.") == w.Day + 5, "talked out of it"); Shut(f);
        Dress(w, "head.band"); Check(!w.Recognised && w.Wanted.Count == 1 && w.FamePercent(Place.Plain) == 100, "nobody knows them"); AtBoard(f); Check(f.TalkLine.Contains(f.T("ui.poster.like_1")), f.TalkLine);
        w.Coins = 40; Shut(f); AtBoard(f); Says(f, "ui.poster.do_pay"); Check(w.Coins == 10 && w.Wanted.Count == 0 && w.OwedTo(who) == 0 && !w.Shuns(who), "paid"); Shut(f);
        // Two days of silence first, and only when somebody knows.
        f = Fresh(); w = f.World; w.PassDays(1); w.RehearseTheft(who, 9, true); w.PassDays(1); Equal(0, w.Wanted.Count, "too soon"); w.PassDays(3); Check(w.Wanted.Count == 1 && w.Wanted[0].Fine == 4, "days go by: " + w.Wanted.Count); w.RehearseCoins(50); Settle(f); Speak(f, who); Shut(f); w.PayBack(who); w.PassDays(1); Check(w.Wanted.Count == 0 && !w.Heard.Any(s => s.StartsWith("fame.case.") || s.StartsWith("fame.since.")), "over");
        f = Fresh(); w = f.World; w.RehearseTheft(who, 9, false); w.PassDays(9); Equal(0, w.Wanted.Count, "nobody knows who it was");
        // Whoever goes along works for it.
        foreach (string how in new[] { "go", "pay" }) { f = Fresh(); w = f.World; w.PassDays(2); w.RehearseWanted(who, 20); w.Coins = 30; int day = w.Day; OnRoad(f, "hunter"); Says(f, "road.fame.hunter.do_" + how); Check(w.Wanted.Count == 0 && !w.Shuns(who) && (how == "pay" ? w.Coins == 0 : w.Day == day + 4), how + ": " + w.Coins + ", " + (w.Day - day)); }
    }

    static void FameRoad()
    {
        foreach (string how in new[] { "true", "grand", "hush", "listen" }) { GameFlow f = Fresh(); World w = f.World; w.PassDays(3); OnRoad(f, "tale"); Check(f.TalkLine.Contains(f.T("fame.foundation.far")), f.TalkLine); int count = w.RoadCount; Says(f, "road.fame.tale.do_" + how); Equal(how == "listen" ? null : how, w.ToldAs(World.DeedOf("foundation")), "how it is told"); Equal(count, w.RoadCount, "not one for the book of debts"); Shut(f); }
        foreach (string how in new[] { "refuse", "teach" }) { GameFlow f = Fresh(); f.World.Heard.Add("fame.did.arena.0"); f.World.PassDays(3); OnRoad(f, "challenge"); Says(f, "road.fame.challenge.do_" + how); Shut(f); }
        foreach (string how in new[] { "take", "coins", "leave" }) { GameFlow f = Fresh(); f.World.Heard.Add("fame.did.curfew.0"); f.World.PassDays(3); f.World.Coins = 9; int rice = f.World.Bag.Count(i => i.Def.Id == "heal.rice"); OnRoad(f, "gift"); Says(f, "road.fame.gift.do_" + how); Check(f.World.Coins == (how == "coins" ? 4 : 9) && f.World.Bag.Count(i => i.Def.Id == "heal.rice") == rice + (how == "take" ? 1 : 0), how); Shut(f); }
        foreach (string act in new[] { "challenge", "hunter" })
            foreach (bool wins in new[] { true, false })
            {
                GameFlow f = Fresh(); World w = f.World; w.Heard.Add("fame.did.arena.0"); w.PassDays(3); if (act == "hunter") w.RehearseWanted(Owner(w), 20); OnRoad(f, act); Says(f, "road.fame." + act + ".do_fight"); Check(w.RoadDuelling, "nobody fights");
                for (int i = 0; i < 40000 && w.RoadDuelling; i++) { if (wins) { w.PlayerHp = w.MaxHp; if (w.Shade == ShadePhase.Recover || i % 50 == 0) w.RehearseWound(1); f.Autopilot = x => Aim(x, Command.Slash, (x.ShadePos - x.PlayerPos).NormalizedOr(new Vec2(1, 0))); if (Vec2.Distance(w.ShadePos, w.PlayerPos) > 1.1f) w.PlayerPos = w.ShadePos + new Vec2(-0.9f, 0); } else { w.PlayerHp = 1; f.Autopilot = Idle; } f.Update(0.01); }
                f.Autopilot = Idle; HearOut(f); Check(f.TalkLine.Contains(f.T("road.fame." + act + ".fight." + (wins ? "good" : "poor"))), f.TalkLine);
                if (act == "challenge") Check(wins ? w.Tally("fame.duels.") == 1 : w.NameIn(Place.Plain).Id == "foundation", "what came of it: " + wins + " " + w.Tally("fame.duels.") + " " + w.NameIn(Place.Plain)?.Id); else Check(w.Wanted.Count == (wins ? 1 : 0), "the notice"); Shut(f);
            }
        // By itself, to somebody who walks.
        GameFlow g = Fresh(); World v = g.World; v.PassDays(3); Settle(g); g.RoadsAlive = true; int met = 0; double turn = 0; g.Autopilot = x => { turn += 0.004; return new PlayerInput { Move = new Vec2((float)Math.Cos(turn), (float)Math.Sin(turn)), AimPoint = x.PlayerPos + new Vec2(1, 0) }; };
        for (int i = 0; i < 40000 && met == 0; i++) { if (i % 20 == 0) Settle(g); if (g.Screen == GameScreen.Talk) CloseBoard(g); g.Update(0.01); if (v.Road?.Story.Id == World.FameStory) met++; else if (v.Road != null) { v.RehearseStand(new Vec2(v.Road.At.X > v.Floor.X / 2 ? 12 : v.Floor.X - 12, v.PlayerPos.Y)); } }
        Check(met == 1, "nobody ever came");
    }

    static void FameTwin()
    {
        GameFlow Ready(Place land = Place.Coast) { GameFlow g = Fresh(land); g.World.Heard.Add("fame.note.Plain"); g.World.Heard.Add("fame.note.Town"); g.World.PassDays(1); return g; }
        GameFlow f = Fresh(); World w = f.World; w.PassDays(3); Settle(f); LetCalm(f); Check(!w.NoteWaits(Place.Plain), "too soon"); w.PassDays(4); Check(w.NoteWaits(Place.Plain), "no thanks"); AtBoard(f); Says(f, "ui.poster.do_note"); Check(f.TalkLine.Contains("Lâm Khê") && w.NotesRead == 1 && !w.NamesakeHere, f.TalkLine); Says(f, "ui.poster.do_old"); Check(w.Heard.Contains("fame.sheet"), "read"); Shut(f);
        Speak(f, TellerId); Says(f, "talk.ask.fame_mine"); Says(f, "talk.ask.fame_as_grand"); Equal("grand", w.ToldAs(World.DeedOf("foundation")), "as asked, " + w.NameIn(Place.Plain)?.Id + " / " + f.TalkLine); Says(f, "talk.ask.fame_how"); Says(f, "talk.ask.fame_oldtale"); Says(f, "talk.ask.fame_notes"); Shut(f);
        // The words of the sheet are his words.
        foreach (string part in new[] { "Mắt đỏ như than, tóc dài quét đất, đi không có tiếng chân, cười một tiếng thì lửa bốc ba trượng" }) Check(f.T("ui.poster.old").Contains(part) && f.T("talk.fame.oldtale").Contains(part), "not the same words");
        f = Fresh(Place.Coast); w = f.World; Settle(f); Check(!w.IsHere(w.PersonOf(TwinId)), "too early");
        foreach (string end in FameDef.Ends)
        {
            f = Ready(); w = f.World; Speak(f, TwinId); Check(f.TalkLine.Contains("Lâm Khê") && !f.Session.Names.Knows(World.PlayerId, TwinId), "she gave it away: " + f.TalkLine); Says(f, "talk.ask.fame_name"); Says(f, "talk.ask.fame_why"); Says(f, "talk.ask.fame_night"); Says(f, "talk.ask.fame_decide"); Check(!SaysOffers(f, "talk.ask.fame_end_own"), "nobody knows yet"); Says(f, "talk.ask.fame_not_yet"); Shut(f);
            w.Heard.Add("fame.sheet"); w.Hear("fame.said.oldtale"); w.Hear("fame.said.scribe"); w.Hear("fame.said.lightning"); Check(w.KnowsTheWords, "enough"); Speak(f, TwinId); Says(f, "talk.ask.fame_decide"); Says(f, "talk.ask.fame_end_" + end); Check(w.NamesakeEnd == end && w.Bag.Exists(i => i.Def.Id == w.Fame.EndItems[end]) && !w.CanEndNamesake("lend"), end); Shut(f);
            Check(w.NamesakeHere == (end != "taken"), "who stays"); w.PassDays(1); if (end != "taken") { Speak(f, TwinId); Says(f, "talk.ask.fame_later_" + end + "_her"); Equal(end == "own", f.Session.Names.Knows(World.PlayerId, TwinId), "her own name"); Shut(f); AtBoard(f); Says(f, "ui.poster.do_old"); } else { Settle(f); Check(!w.IsHere(w.PersonOf(TwinId)), "she went"); }
            Shut(f); if (end == "lend") { LetCalm(f); w.PassDays(2); Equal("lent", w.NameIn(Place.Plain).Id, "two of them"); }
        }
        f = Ready(Place.Plain); w = f.World; foreach (string s in new[] { "fame.sheet", "fame.said.why", "fame.said.oldtale" }) w.Hear(s); Speak(f, w.WildFolk.Find(v => v.Def.Trade == "dikekeeper").Def.Id); Says(f, "talk.ask.fame_lightning"); Shut(f); Speak(f, TellerId); Says(f, "talk.ask.fame_same"); foreach (string end in new[] { "own", "lend" }) { w.Heard.RemoveWhere(s => s.StartsWith("fame.end.")); w.Heard.Add("fame.end." + end); Speak(f, TellerId); Says(f, end == "own" ? "talk.ask.fame_later_own" : "talk.ask.fame_later_teller"); Shut(f); }
        f = Ready(Place.Town); w = f.World; w.Hear("fame.sheet"); Speak(f, w.WildFolk.Find(v => v.Def.Trade == "scribe").Def.Id); Says(f, "talk.ask.fame_scribe"); Check(w.FameSaid("scribe"), "the empty line");
    }

    static void FameKeys() => WithStore(store =>
    {
        foreach (Place land in World.PosterLands)
        {
            GameFlow f = Fresh(land, "w3", store.MainPath); World w = f.World; w.Coins = 90; w.PassDays(8); w.Heard.Add("fame.note.Plain"); w.Heard.Add("fame.note.Town"); if (land != Place.Town) w.RehearseWanted(w.WildFolk.Find(v => w.LandOf(v.Def.Id)?.Place == land && !w.IsTeller(v.Def.Id) && w.SpotOf(v.Def.Id) != null).Def.Id, 7);
            var r = new Random((int)land); GameAction[] keys = { GameAction.Interact, GameAction.Interact, GameAction.Choice1, GameAction.Choice2, GameAction.Choice3, GameAction.Choice4, GameAction.Choice5, GameAction.Back, GameAction.Ledger, GameAction.Book, GameAction.Next, GameAction.Down, GameAction.Save, GameAction.Load };
            Vec2 go = Vec2.Zero; f.Autopilot = x => new PlayerInput { Move = go, AimPoint = x.PlayerPos + new Vec2(1, 0) }; int boards = 0; f.RoadsAlive = true;
            for (int i = 0; i < 2200; i++)
            {
                w = f.World; if (i % 9 == 0) go = new Vec2(r.Next(3) - 1, r.Next(3) - 1);
                if (i % 40 == 0 && f.Screen == GameScreen.Play && w.Place == land && w.Road == null) { Settle(f); int pick = r.Next(4); Vec2 to = pick == 0 && land == Place.Plain ? w.PersonOf(TellerId).Position : pick == 1 && land == Place.Coast && w.NamesakeHere ? w.PersonOf(TwinId).Position : w.PosterIn(land).board; w.RehearseStand(to + new Vec2(0, -0.7f)); if (r.Next(5) == 0 && w.IsSafePoint) w.PassDays(1); if (pick == 3) w.RehearseFame(new[] { "tale", "gift", "challenge" }[r.Next(3)]); }
                f.Press(keys[r.Next(keys.Length)]); Frames(f, 2); if (f.Screen == GameScreen.Talk) boards++; if (!f.World.PlayerAlive || f.World.Place != land) break;
                foreach (string line in new[] { f.InteractPrompt, f.Message, f.Screen == GameScreen.Talk ? f.TalkLine : null, f.Screen == GameScreen.Talk ? string.Join(" ", f.TalkOptions.Select(o => o.Text)) : null }) if (line != null) Check(!line.Contains("[") && !line.Contains("{"), "unfinished: " + line);
            }
            Check(boards > 100, land + ": hardly a word, " + boards);
        }
    });

    static void FameSaved() => WithStore(store =>
    {
        GameFlow f = Fresh(Place.Plain, "w1", store.MainPath); World w = f.World; w.PassDays(4); Dress(w, "head.hat"); w.RehearseWanted(Owner(w), 20); w.Heard.Add("fame.note.Plain"); w.TellAs(World.DeedOf("foundation"), "grand"); Settle(f); w.RehearseStand(w.PosterIn(Place.Plain).board + new Vec2(0, -1)); LetCalm(f); w.GreatHere.At = Vec2.Zero; string at = w.PosterIn(Place.Plain).ToString(); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving");
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); World v = f.World; Check(v.Wanted.Count == 1 && v.Wanted[0].Wore[2] == "head.hat" && v.Recognised && v.NotesRead == 1 && v.NameIn(Place.Plain).Id == "foundation" && v.ToldAs(v.NameIn(Place.Plain)) == "grand", "forgotten"); Equal(at, v.PosterIn(Place.Plain).ToString(), "moved");
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v39.json"), store.MainPath, true); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); v = f.World; Check(v.PersonOf(TellerId) != null && v.PersonOf(TwinId) != null && v.Wanted.Count == 0 && v.NamesakeEnd == null, "somebody else's name"); LetCalm(f); f.Press(GameAction.Save); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "and again");
    });

    static void FameData()
    {
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"trade\": \"storyteller\"", "\"trade\": \"liar\"", "somebody else"); Bad("\"trade\": \"namesake\"", "\"trade\": \"liar\"", "somebody else"); Bad("\"roadMs\": 90000", "\"roadMs\": 90005", "half a tick"); Bad("\"hushCoins\": 15", "\"hush\": 15", "no such number");
        FolkCatalog folk = FolkCatalog.Parse(json.Replace("\"charm.blanksheet\"", "\"charm.dragon\""), tuning, Words()); Throws<DataException>(() => ItemCatalog.Parse(Data().Items, tuning, folk), "a thing nobody made");
        string words = File.ReadAllText(Path.Combine(dataDir, "text.vi.json")), drawn = File.ReadAllText(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")), code = File.ReadAllText(Path.Combine(dataDir, "..", "Core", "FameTalk.cs"));
        void Has(string start, string ends) { foreach (string k in ends.Split(' ')) Check(words.Contains("\"" + start + k + "\":"), "no words: " + start + k); }
        foreach (Match m in Regex.Matches(code, "\"((?:ui|talk)\\.[a-z_0-9.]+[a-z0-9])\"")) if (!code.Contains(m.Value + " +")) Check(words.Contains("\"" + m.Groups[1].Value + "\":"), "no words: " + m.Groups[1].Value);
        foreach (Match m in Regex.Matches(code, "Once\\([^;]*?\"([a-z_]+)\"\\);")) if (m.Groups[1].Value[0] != '_') { Has("talk.ask.fame_", m.Groups[1].Value); Has("talk.fame.", m.Groups[1].Value); }
        foreach (Deed d in World.Deeds) Has("fame." + d.Id, ".name .near .far .murmur"); Equal(World.Deeds.Length, World.Deeds.Select(d => d.Id).Distinct().Count(), "twice"); Equal(World.Deeds.Length, World.Deeds.Select(d => Data().Text.Split(new[] { "\"fame." + d.Id + ".name\": " }, StringSplitOptions.None)[1].Split('\n')[0]).Distinct().Count(), "two with one name");
        foreach (string tone in "warm fierce odd shady".Split(' ')) { Has("talk.fame.greet_", tone); Has("ui.fame.tone.", tone); Has("bark.fame.", tone + "_1 " + tone + "_2"); }
        foreach (string e in FameDef.Ends) { Has("talk.ask.fame_end_", e); Has("talk.fame.end_", e); Has("talk.namesake.after_", e); } foreach (string how in "true grand hush".Split(' ')) { Has("talk.ask.fame_as_", how); Has("talk.fame.as_", how); }
        foreach (string p in "plain coast town".Split(' ')) { Has("ui.poster.empty.", p); Has("ui.poster.note.", p); Has("ui.mark.poster.", p + " " + p + ".first"); } Has("ui.poster.like_", "0 1 2 3"); Has("ui.mark.", "poster storyteller storyteller.first"); Has("ui.lead.", "wanted namesake"); Has("ui.news.", "teller teller.body"); Has("talk.rumour.", "teller"); Has("ui.page.", "fame fame.body wanted wanted.body"); Has("role.", "storyteller namesake");
        foreach (string k in Foot().World.Fame.Items) { Has("item.", k + " " + k + ".story"); Check(drawn.Contains("\"item_" + k.Replace('.', '_') + "\""), "not drawn: " + k); } foreach (string k in "poster_board poster_old poster_sheet_0 poster_sheet_1 poster_note fame_ducks fame_resin".Split(' ')) Check(drawn.Contains("\"" + k + "\""), "not drawn: " + k);
    }
}
