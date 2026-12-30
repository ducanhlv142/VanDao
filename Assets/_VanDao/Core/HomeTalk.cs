using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>What is said about one's own cave, and to whoever is found in it.</summary>
    public sealed partial class GameFlow
    {
        static bool IsHomeThing(string thing) => thing == VanDao.Core.World.HomeCorner || thing == VanDao.Core.World.HomePuppet || thing == VanDao.Core.World.HomeTrace || thing == VanDao.Core.World.HomeGuest || thing.StartsWith("home.", StringComparison.Ordinal);

        public string PieceName(string id) => T("ui.home.piece." + id);

        // ---- asking people for things ----

        void HomeOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (topic != null || !w.HasHome || list.Count >= MaxOptions || !(w.PersonOf(id)?.Def.Trade is string trade) || !(w.OfferOf(trade) is PieceDef p) || !w.Free) return;
            list.Add(new TalkOption
            {
                Text = Fill(T("talk.ask.home"), PieceName(p.Id), p.Coins),
                Pick = () =>
                {
                    if (!w.CanTakeHome(p)) { SetLine(T("talk.home.short")); return; }
                    w.TakeHome(p);
                    SetLine(T(w.IsHeir(id) ? "talk.heir.home" : "talk." + trade + ".home")); // or a cave opened after ten years inside would never have a garden
                }
            });
        }

        // ---- the door ----

        void SayHome(Place from)
        {
            World w = World;
            if (w.Home == null) return;
            if (from == Place.Cave)
            {
                if (w.BreathCarried is ValueTuple<Element, int, int> b && b.Item3 == w.Home.BreathDays) Say("ui.home.carry", 6, " " + BreathWords(b.Item1, b.Item2));
                return;
            }
            if (!w.AtHome) return;
            if (w.HomeNews == "tidied") Message = Fill(T("ui.home.news.tidied"), PieceName(w.HomeNewsAbout));
            else if (w.HomeNews == "moved") Message = Fill(T("ui.home.news.moved"), Capital(PieceName(w.HomeNewsAbout)));
            else if (w.HomeNews != null) Message = T("ui.home.news." + w.HomeNews);
            else if (w.PuppetBrings) Message = T("ui.home.news.back");
            else if (w.GuestToday != null) Message = Fill(T("ui.home.news.guest"), LabelOf(w.GuestId));
            else if (w.AnyBedRipe) Message = T("ui.home.news.ripe");
            else if (w.HomePieces.Count == 0 && w.PiecesStored.Count == 0) Message = T("ui.home.news.bare");
            else return;
            MessageLeft = 7;
        }

        string BreathWords(Element e, int level) => Fill(T("ui.home.breath." + e.ToString().ToLowerInvariant()), level, BreathValue(e, level));
        string BreathValue(Element e, int level) { BreathDef b = World.Home.Breaths[(int)e]; int n = b.Levels[level - 1]; return b.Effect == Effect.SlashRangeCm ? (n / 100f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') : n.ToString(); }

        /// <summary>What the air at the seat is like now.</summary>
        string BreathNowText
        {
            get
            {
                HomeBreath b = World.BreathNow;
                if (b.Door == null) return T("ui.home.air.none");
                string door = PieceName(b.Door.Def.Id);
                if (b.Choked) return Fill(T("ui.home.air.choked"), Capital(door));
                if (b.Level == 0) return Fill(T("ui.home.air.alone"), Capital(door), ElementWord(b.Element), ElementWord((Element)(((int)b.Element + 4) % 5)));
                return Fill(T(b.Level == VanDao.Core.World.FullBreath ? "ui.home.air.full" : "ui.home.air.some"), Capital(door)) + " " + BreathWords(b.Element, b.Level);
            }
        }

        // ---- keys, while something is in the hands or somebody is about ----

        string HomePrompt(string thing)
        {
            World w = World;
            if (w.HomeHeld is PieceDef held)
            {
                if (!w.GhostFits) return Fill(T("ui.prompt.home.blocked"), PieceName(held.Id));
                string links = "";
                int told = 0;
                List<HomeLink> near = w.HomeLinks().FindAll(l => l.From.Def == held || l.To.Def == held);
                foreach (HomeLink l in near.FindAll(x => !x.Feeds)) { near.Remove(l); near.Insert(told++, l); } // what is in the way comes first
                told = 0;
                foreach (HomeLink l in near)
                {
                    if (told++ == 3) { links += "…"; break; } // the lines on the floor show the rest
                    links += (links == "" ? "" : ", ") + Fill(T(l.Feeds ? "ui.home.link.feeds" : "ui.home.link.hurts"), PieceName(l.From.Def.Id), PieceName(l.To.Def.Id));
                }
                return Fill(T("ui.prompt.home.put"), PieceName(held.Id)) + (links == "" ? "" : "   " + Capital(links));
            }
            if (w.HomeWatch != null) return w.PuppetInReach ? T("ui.prompt.home.key") : T("ui.prompt.home.watch");
            if (thing == VanDao.Core.World.HomeCorner) return T("ui.prompt.home.corner");
            if (thing == VanDao.Core.World.HomeTrace) return T("ui.prompt.home.trace");
            if (thing == VanDao.Core.World.HomePuppet) return T(w.PuppetStopped ? "ui.prompt.home.wind" : "ui.prompt.home.puppet");
            if (thing == VanDao.Core.World.HomeGuest) return T("ui.prompt.talk") + LabelOf(w.GuestId);
            string id = thing.Substring(5);
            return w.BedLeft(id) == 0 ? T("ui.prompt.home.cut") : T("ui.prompt.home.look") + PieceName(id);
        }

        /// <summary>True when the key was for the thing in hand, or for keeping still, and nothing else.</summary>
        bool PressHome(GameAction a)
        {
            World w = World;
            if (w.HomeHeld != null)
            {
                if (a == GameAction.Back) { w.DropHeld(); Say("ui.home.kept", 3); return true; }
                if (a != GameAction.Interact) return a != GameAction.Help;
                string id = w.HomeHeld.Id, how = w.PlaceHeld();
                if (how == "placed") { Message = Capital(PieceName(id)) + ". " + BreathNowText; MessageLeft = 5; }
                else Say("ui.home.cannot." + how, 4);
                return true;
            }
            if (w.HomeWatch != null)
            {
                if (a == GameAction.Back) { w.StopWatching(); Say("ui.home.watch.stop", 4); return true; }
                if (a == GameAction.Interact && w.PuppetInReach) { w.MeetPuppet(); OpenPuppetMeeting(); }
                return a != GameAction.Help;
            }
            return false;
        }

        // ---- boards ----

        void HomeBoard(string title, string text, List<TalkOption> list) { Board("ui.home", text, list); narration = title; }

        void TouchHome(string thing)
        {
            World w = World;
            if (thing == VanDao.Core.World.HomeCorner) { OpenCorner(0); return; }
            if (thing == VanDao.Core.World.HomeTrace) { w.Hear("home.saw_crack"); Narrate("ui.home.trace", "ui.home.trace.text"); return; }
            if (thing == VanDao.Core.World.HomePuppet) { OpenPuppet(); return; }
            if (thing == VanDao.Core.World.HomeGuest) { OpenGuest(); return; }
            string id = thing.Substring(5);
            if (w.BedLeft(id) == 0) { string herb = w.PlantIn(id); int n = w.CutBed(id); Message = Fill(T("ui.home.cut"), n, T("item." + herb)); MessageLeft = 5; return; }
            OpenPiece(id);
        }

        List<TalkOption> HomeList(out Action<string, Action> act, out Action<string, Action> turn)
        {
            var list = new List<TalkOption>();
            act = (text, what) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); what(); } });
            turn = (text, what) => list.Add(new TalkOption { Text = text, Pick = what }); // opens another board itself
            return list;
        }

        void OpenCorner(int page)
        {
            World w = World;
            List<TalkOption> list = HomeList(out var act, out var turn);
            List<PieceDef> kept = w.PiecesStored;
            const int rows = 3;
            if (page * rows >= kept.Count) page = 0;
            for (int i = page * rows; i < kept.Count && i < (page + 1) * rows; i++) { PieceDef p = kept[i]; act(Fill(T("ui.home.take"), PieceName(p.Id)) + KindOf(p.Element), () => { w.LiftPiece(p.Id); Say("ui.home.holding", 5); }); }
            if (kept.Count > rows) turn(T("ui.home.more"), () => OpenCorner(page + 1));
            if (w.CanWatchHome) act(T("ui.home.watch"), () => { w.WatchHome(); Say("ui.home.watch.on", 7); });
            act(T("ui.home.leave"), () => { });
            string text = T(w.PiecesOwned == 0 ? "ui.home.corner.none" : kept.Count == 0 ? "ui.home.corner.empty" : "ui.home.corner.text");
            if (w.HomePieces.Count > 0) text += "\n\n" + BreathNowText;
            if (w.HomeTraces >= 2 && !w.PuppetMet) text += "\n\n" + T("ui.home.corner.odd");
            HomeBoard(T("ui.home.corner"), text, list);
        }
        string KindOf(Element? e) => e is Element x ? " (" + ElementWord(x) + ")" : "";

        void OpenPiece(string id)
        {
            World w = World;
            HomePiece p = w.PieceAt(id);
            if (p == null) return;
            List<TalkOption> list = HomeList(out var act, out var turn);
            string kind = p.Def.IsBed ? "bed" : id, text = T("ui.home.text." + kind);
            switch (id)
            {
                case HomeDef.Hearth:
                    if (w.CanCook) act(T("ui.home.cook"), () => { w.Cook(); Say("ui.home.cooked", 5); });
                    else text += "\n\n" + T(w.PieceAt(HomeDef.Jar) == null ? "ui.home.cook.no_jar" : "ui.home.cook.done");
                    break;
                case HomeDef.Lantern: act(T(w.LanternLit ? "ui.home.douse" : "ui.home.light"), w.TurnLantern); break;
                case HomeDef.Books: turn(T("ui.home.read"), () => Narrate("ui.home.piece.books", "ui.home.book_" + w.Day % 5)); break;
                case HomeDef.Incense:
                    if (!w.DoneToday("incense")) act(T("ui.home.burn"), () => { w.BurnIncense(); Say(w.AnybodyGone ? "ui.home.burnt.gone" : "ui.home.burnt", 6); });
                    break;
                case HomeDef.Chimes: text += "\n\n" + T(w.HomeTraces >= 1 && !w.PuppetMet ? "ui.home.chimes.odd" : "ui.home.chimes.calm"); break;
                case HomeDef.Table: if (w.GuestToday == null) text += "\n\n" + T("ui.home.table.nobody"); break;
                case HomeDef.Nest: text += "\n\n" + T(w.AtNest.Count == 0 ? "ui.home.nest.empty" : "ui.home.nest.full"); break;
                case HomeDef.Rack:
                    if (w.OnRack is ItemDef hung) { text += "\n\n" + Fill(T("ui.home.rack.holds"), NameOf(hung)); act(T("ui.home.rack.down"), () => w.HangUp(null)); }
                    else foreach (Item i in w.Bag)
                    {
                        if (i.Def.Slot != GearSlot.Weapon || w.Worn(GearSlot.Weapon) == i || list.Count >= 2) continue;
                        ItemDef d = i.Def;
                        act(Fill(T("ui.home.rack.up"), NameOf(d)), () => w.HangUp(d));
                    }
                    break;
            }
            if (p.Def.IsBed)
            {
                if (w.PlantIn(id) is string grows) text += "\n\n" + Fill(T("ui.home.bed.grows"), T("item." + grows), w.BedLeft(id));
                else
                {
                    var seen = new List<string>();
                    foreach (Item i in w.Bag) if (i.Def.Herb && !seen.Contains(i.Def.Id) && seen.Count < 3) { string herb = i.Def.Id; seen.Add(herb); act(Fill(T("ui.home.bed.plant"), NameOf(i.Def)), () => { w.Plant(id, herb); Message = Fill(T("ui.home.bed.planted"), w.BedLeft(id)); MessageLeft = 5; }); }
                    text += "\n\n" + T(seen.Count == 0 ? "ui.home.bed.no_seed" : "ui.home.bed.empty");
                }
                text += " " + T(w.IsWatered(id) ? w.IsStunted(id) ? "ui.home.bed.both" : "ui.home.bed.wet" : w.IsStunted(id) ? "ui.home.bed.dry" : "ui.home.bed.plain");
            }
            string lines = "";
            foreach (HomeLink l in w.HomeLinks()) if (l.From == p || l.To == p) lines += "\n" + Capital(Fill(T(l.Feeds ? "ui.home.link.feeds" : "ui.home.link.hurts"), PieceName(l.From.Def.Id) + KindOf(l.From.Element), PieceName(l.To.Def.Id) + KindOf(l.To.Element))) + ".";
            if (lines != "") text += "\n" + lines;
            act(T("ui.home.move"), () => { w.LiftPiece(id); Say("ui.home.holding", 5); });
            act(T(p.Def.IsBed && w.PlantIn(id) != null ? "ui.home.store_bed" : "ui.home.store"), () => { w.StorePiece(id); Say("ui.home.stored", 3); });
            act(T("ui.home.leave"), () => { });
            HomeBoard(Capital(PieceName(id)) + KindOf(p.Element), text, list);
        }

        // ---- a guest ----

        void OpenGuest(string said = null)
        {
            World w = World;
            string trade = w.GuestToday, who = w.GuestId;
            if (trade == null) return;
            if (said == null)
            {
                bool first = !w.DoneToday("met");
                w.SeeGuest();
                string how = w.FindsIt(trade);
                said = how == "stored" ? T("talk.home.stored") : T("talk." + trade + (first && how == "well" && w.VisitsOf(trade) > 1 ? ".home_again" : ".home_" + how));
            }
            List<TalkOption> list = HomeList(out var act, out var turn);
            if (w.CanPourTea) turn(T("ui.home.tea"), () =>
            {
                string left = w.PourTea();
                Rumour news = NewsFrom(who);
                string line = T("talk.home.tea_" + w.Day % 4) + "\n\n" + (left == null ? T("ui.home.tea.coins") : Fill(T("ui.home.tea.herb"), T("item." + left)));
                if (news != null) { line += "\n\n" + TakeNews(who, news); }
                OpenGuest(line);
            });
            act(T("ui.home.see_off"), () => { w.SeeOffGuest(); Say("ui.home.seen_off", 4); });
            act(T("ui.home.leave"), () => { });
            HomeBoard(LabelOf(who), said, list);
        }

        // ---- whoever keeps the house ----

        void PuppetBoard(string text, List<TalkOption> list) => HomeBoard(World.PuppetEnd == "stay" ? T("ui.home.puppet.name." + PuppetNameKey) : T("ui.home.puppet"), text, list);
        string PuppetNameKey => World.FirstPiece is string id ? World.Home.Of(id).IsBed ? "bed" : id : "table";
        void PuppetSays(string key) { List<TalkOption> list = HomeList(out var act, out _); act(T("ui.home.leave"), () => { }); PuppetBoard(Fill(T(key), T("ui.home.puppet.name." + PuppetNameKey), PieceName(World.FirstPiece ?? "table")), list); }

        void OpenPuppetMeeting()
        {
            World w = World;
            List<TalkOption> list = HomeList(out _, out var turn);
            turn(T("ui.home.puppet.do_master"), () => PuppetSays("ui.home.puppet.master"));
            turn(T("ui.home.puppet.do_truth"), TellTruth);
            PuppetBoard(T("ui.home.puppet.meet"), list);
        }
        void TellTruth()
        {
            World.TellPuppet();
            List<TalkOption> list = HomeList(out var act, out _);
            act(T("ui.home.leave"), () => { });
            PuppetBoard(T("ui.home.puppet.truth") + "\n\n" + T("ui.home.puppet.truth_" + World.Tenant), list);
        }

        void OpenPuppet()
        {
            World w = World;
            List<TalkOption> list = HomeList(out var act, out var turn);
            if (w.PuppetStopped)
            {
                int years = Math.Max(1, w.YearsUnwound);
                turn(T("ui.home.puppet.do_wind"), () => { w.WindPuppet(); PuppetSays(w.PuppetFooled ? "ui.home.puppet.rewound_master" : "ui.home.puppet.rewound"); });
                act(T("ui.home.leave"), () => { });
                PuppetBoard(Fill(T("ui.home.puppet.stopped"), years), list);
                return;
            }
            if (w.PuppetBrings)
            {
                int trip = w.TakeFromRoad();
                PuppetSays("ui.home.puppet.road_" + (trip - 1) % 5);
                return;
            }
            if (w.CanAskPuppet)
            {
                foreach (string how in new[] { "stay", "road" }) turn(T("ui.home.puppet.do_" + how), () => { w.AskPuppet(how); PuppetSays("ui.home.puppet." + how); });
                act(T("ui.home.leave"), () => { });
                PuppetBoard(T("ui.home.puppet.ask"), list);
                return;
            }
            string state = w.PuppetEnd ?? "master";
            if (w.PuppetFooled && w.PuppetEnd == null) turn(T("ui.home.puppet.do_truth"), TellTruth);
            if (!w.DoneToday("wound")) turn(T("ui.home.puppet.do_wind"), () => { w.WindDaily(); PuppetSays("ui.home.puppet.wound_" + state); });
            act(T("ui.home.leave"), () => { });
            PuppetBoard(T("ui.home.puppet." + (state == "road" ? "road_home" : state) + "_" + w.Day % 4), list);
        }

        // ---- the book ----

        string HomeTodo
        {
            get
            {
                World w = World;
                if (!w.HasHome) return null;
                string text =
                    w.PuppetStopped ? T("ui.home.todo.stopped")
                    : w.CanAskPuppet ? T("ui.home.todo.ask")
                    : w.HomeTraces >= 2 && !w.PuppetMet ? T("ui.home.todo.odd")
                    : w.AnyBedRipe ? T("ui.home.todo.ripe")
                    : w.PiecesOwned == 0 ? T("ui.home.todo.bare")
                    : w.PiecesStored.Count > 0 ? T("ui.home.todo.stored")
                    : w.MoreToAskFor ? Fill(T("ui.home.todo.more"), w.PiecesOwned, w.Home.Pieces.Count)
                    : T("ui.home.todo.done");
                if (w.BreathCarried is ValueTuple<Element, int, int> b) text += "\n" + Fill(T("ui.home.todo.carry"), b.Item3) + " " + BreathWords(b.Item1, b.Item2);
                return text;
            }
        }

        void SayFromHome(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.HomeHeard: Say("ui.home.watch." + e.Tag, 6); break;
                case EventKind.HomeKept when e.Tag == "hush": Say("ui.home.watch.hush", 1.6f); break;
                case EventKind.HomeKept when e.Tag == "slow": Say("ui.home.watch.slow", 3); break;
            }
        }
    }
}
