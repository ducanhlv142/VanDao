using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The boards under the cellar, the bidding, and the stone on the bench.</summary>
    public sealed partial class GameFlow
    {
        const int ThingsOnBoard = 4;
        string GuestKey(string id) => "ui.market.guest." + id;
        public string GuestName(string id) => id == VanDao.Core.World.PlayerId ? T("ui.market.you") : id == null ? T("ui.market.nobody") : T(GuestKey(id));
        public string LotName(MarketLot l) => NameOf(l.Def) + (l.Count > 1 ? " ×" + l.Count : "");

        // ---- upstairs ----

        void CellarOptions(List<TalkOption> list)
        {
            World w = World;
            if (!w.CanGoDown) return;
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            if (w.MarketHush > 0)
            {
                if (w.CanPayHush) Do(Fill(T("ui.market.hush.pay"), w.MarketHush), () => { w.PayHush(); AskMask(); });
                else Do(T("ui.market.lift"), () => Board("ui.market.stairs", Fill(T("ui.market.hush.poor"), w.MarketHush), new List<TalkOption>()));
                return;
            }
            Do(T("ui.market.lift"), AskMask);
        }

        void AskMask()
        {
            World w = World;
            var list = new List<TalkOption>();
            foreach (MarketMask m in new[] { MarketMask.Fox, MarketMask.Ogre, MarketMask.Blank })
            {
                MarketMask mask = m;
                string key = "ui.market.mask." + Lower(m);
                list.Add(new TalkOption { Text = T(key), Pick = () => { Open(GameScreen.Play); w.GoDown(mask); } });
            }
            list.Add(new TalkOption { Text = T("ui.market.mask.none"), Meant = true, Pick = () => Open(GameScreen.Play) });
            Board("ui.market.stairs", T(w.Heard.Contains("seen.market") ? "ui.market.stairs.again" : "ui.market.stairs.first"), list);
        }

        // ---- down there ----

        /// <summary>For the corner where the hour stands elsewhere.</summary>
        public string MarketLine
        {
            get
            {
                if (!World.AtMarket || World.Night == null) return null;
                MarketNight n = World.Night;
                return Fill(T("ui.market.line"), T("ui.market.mask.name." + Lower(n.Mask)), World.Coins);
            }
        }

        string MarketGoal
        {
            get
            {
                MarketNight n = World.Night;
                switch (n.Phase)
                {
                    case SalePhase.Quiet: return T("ui.market.goal.quiet");
                    case SalePhase.Over: return T("ui.market.goal.over");
                    case SalePhase.Open: return n.Leader == VanDao.Core.World.PlayerId ? T("ui.market.goal.leading") : T("ui.market.goal.bid");
                    default: return T("ui.market.goal.watch");
                }
            }
        }

        string MarketPrompt
        {
            get
            {
                World w = World;
                if (w.SaleOn) return w.Night.Phase == SalePhase.Open && w.Night.Leader != VanDao.Core.World.PlayerId ? Fill(T(w.CanBid(false) ? "ui.prompt.market.bid" : "ui.prompt.market.poor"), w.CostOf(w.NextPrice())) : null;
                string thing = w.MarketThing;
                return thing == null ? null : thing.StartsWith("guest.", StringComparison.Ordinal) ? T("ui.prompt.market.guest") + GuestName(thing.Substring(6)) : T("ui.prompt.market." + thing);
            }
        }

        /// <summary>True when the key meant a bid and nothing else.</summary>
        bool PressMarket(GameAction a)
        {
            World w = World;
            if (!w.AtMarket || w.Night == null) return false;
            if (a == GameAction.Interact) { if (w.SaleOn) TryBid(false); else TouchMarket(); return true; }
            if (a == GameAction.SlotSwift && w.SaleOn) { TryBid(true); return true; }
            if (a == GameAction.Map) { Board("ui.market.rules", T("ui.market.rules.text"), new List<TalkOption>()); return true; }
            // The bag, the menu and the help work as everywhere. No hand goes to a blade down here.
            return a != GameAction.Back && a != GameAction.Help && a != GameAction.Inventory && a != GameAction.Log && a != GameAction.SlotSwift;
        }

        void TryBid(bool leap)
        {
            World w = World;
            if (w.Night.Phase != SalePhase.Open || w.Night.Leader == VanDao.Core.World.PlayerId) return;
            if (w.CanBid(leap)) w.Bid(leap); else Say(leap && w.CanBid(false) ? "ui.market.poor_leap" : "ui.market.poor", 2.5f);
        }

        void TouchMarket()
        {
            World w = World;
            MarketNight n = w.Night;
            string thing = w.MarketThing;
            if (thing == null) return;
            var list = new List<TalkOption>();
            void Do(string text, Action act, bool meant = false) => list.Add(new TalkOption { Text = text, Meant = meant, Pick = () => { Open(GameScreen.Play); act(); } });
            void Leave() => Do(T("ui.wild.leave"), () => { }, true);
            if (thing.StartsWith("guest.", StringComparison.Ordinal))
            {
                string id = thing.Substring(6);
                string text = T(GuestKey(id) + ".text");
                foreach (MarketLot l in w.Followable) if (l.Winner == id) { MarketLot lot = l; Do(Fill(T("ui.market.follow"), NameOf(l.Def)), () => { w.Follow(lot); Say("ui.market.following", 5); }); }
                Leave();
                Board(GuestKey(id), text, list);
                return;
            }
            switch (thing)
            {
                case "door":
                    if (n.Phase == SalePhase.Quiet) { Do(T("ui.market.up"), w.GoUp); Do(T("ui.market.stay"), () => { }, true); Board("ui.market.stairs", T("ui.market.up.early"), list); }
                    else { Do(T("ui.market.up"), () => { w.GoUp(); if (w.Tail != null && !w.Tail.Mine) Say("ui.market.watched", 6); }); Do(T("ui.market.stay"), () => { }, true); Board("ui.market.stairs", T("ui.market.up.dawn"), list); }
                    return;
                case "bell": OpenBell(list, Do); Leave(); return;
                case "goods": OpenCounter(0); return;
                case "stone": OpenBench(); return;
                case "box": OpenBox(list, Do); Leave(); return;
            }
        }

        void OpenBell(List<TalkOption> list, Action<string, Action, bool> Do)
        {
            World w = World;
            MarketNight n = w.Night;
            string end = w.BoxEnd;
            if (n.Phase == SalePhase.Over) { Do(T("ui.market.bell.who"), HearBell, false); Board("ui.market.bell", T("ui.market.bell.over" + (end == null ? "" : "." + end)), list); return; }
            string text = T(w.MarketNights == 0 ? "ui.market.bell.first" : "ui.market.bell.text") + "\n\n" + T("ui.market.bell.tonight");
            foreach (MarketLot l in n.Lots) text += "\n" + Fill(T("ui.market.bell.lot"), LotName(l), l.Base) + (l.Mine != null ? " " + T("ui.market.bell.yours") : "");
            Do(T("ui.market.bell.begin"), w.BeginSale, false);
            foreach (MarketLot l in n.Lots) { MarketLot lot = l; if (l.Def.Slot != null || l.Def.Teaches != null) list.Add(new TalkOption { Text = Fill(T("ui.market.bell.look"), NameOf(l.Def)), Pick = () => Board("ui.market.bell", LotText(lot), new List<TalkOption> { new TalkOption { Text = T("ui.market.back"), Pick = TouchMarket } }) }); }
            Do(T("ui.market.bell.who"), HearBell, false);
            Board("ui.market.bell", text, list);
        }

        public string LotText(MarketLot l) => LotName(l) + "\n" + string.Join("\n", EffectsOf(l.Def)) + "\n\n" + T("item." + l.Def.Id + ".story");

        /// <summary>What it does, for the board while it is called out.</summary>
        public string LotShort(MarketLot l) => string.Join("\n", EffectsOf(l.Def));

        void HearBell()
        {
            World w = World;
            string end = w.BoxEnd;
            if (end == null && w.Heard.Contains("box.seen")) w.Hear("box.bell");
            Narrate("ui.market.bell", end != null ? "ui.market.bell.who." + end : w.Heard.Contains("box.seen") ? "ui.market.bell.who.box" : "ui.market.bell.who.text");
        }

        // ---- the counter where nobody asks ----

        void OpenCounter(int from)
        {
            World w = World;
            var list = new List<TalkOption>();
            List<Item> things = Unworn.FindAll(i => w.WhyNotOffer(i) == null);
            if (from >= things.Count) from = 0;
            for (int k = from; k < Math.Min(from + ThingsOnBoard, things.Count); k++) { Item i = things[k]; list.Add(new TalkOption { Text = Fill(T("ui.market.goods.thing"), NameOf(i.Def), w.CounterPays(i)), Pick = () => OpenThing(i, from) }); }
            if (things.Count > ThingsOnBoard) list.Add(new TalkOption { Text = T("ui.market.goods.more"), Pick = () => OpenCounter(from + ThingsOnBoard) });
            if (w.CanReadBook) list.Add(new TalkOption { Text = T("ui.market.goods.book"), Pick = () => { w.Hear("box.book"); Narrate("ui.market.goods", "ui.market.goods.book.text"); } });
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Meant = true, Pick = () => Open(GameScreen.Play) });
            Board("ui.market.goods", T(things.Count == 0 ? "ui.market.goods.empty" : "ui.market.goods.text"), list);
        }

        void OpenThing(Item i, int from)
        {
            World w = World;
            var list = new List<TalkOption> { new TalkOption { Text = Fill(T("ui.market.goods.sell"), w.CounterPays(i)), Pick = () => { int coins = w.CounterPays(i); Open(GameScreen.Play); if (w.SellQuietly(i)) Say2(Fill(T("ui.sold"), NameOf(i.Def), coins, w.Coins)); } } };
            if (w.CanPutUp) list.Add(new TalkOption { Text = Fill(T("ui.market.goods.put_up"), w.Market.FeePercent), Pick = () => { Open(GameScreen.Play); if (w.PutUp(i)) Say("ui.market.put_up", 5); } });
            list.Add(new TalkOption { Text = T("ui.market.back"), Meant = true, Pick = () => OpenCounter(from) });
            Board("ui.market.goods", Fill(T("ui.market.goods.about"), NameOf(i.Def)) + "\n\n" + string.Join("\n", EffectsOf(i.Def)), list);
        }

        // ---- the bench ----

        void OpenBench()
        {
            World w = World;
            if (w.Night.Stone != null && !w.Night.Stone.Sawn) { Open(GameScreen.Stone); return; }
            var list = new List<TalkOption>();
            foreach (StoneDef s in w.Market.Stones)
            {
                if (!w.CanBuyStone(s)) continue;
                StoneDef stone = s;
                list.Add(new TalkOption { Text = Fill(T("ui.market.stone.buy_" + w.Market.Stones.IndexOf(s)), s.Cost, s.Strokes), Pick = () => { w.BuyStone(stone); StoneCell = w.Night.Stone.Wide / 2 + w.Night.Stone.Wide * (w.Night.Stone.High / 2); StoneNote = T("ui.market.stone.start"); Open(GameScreen.Stone); } });
            }
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Meant = true, Pick = () => Open(GameScreen.Play) });
            Board("ui.market.stone", T(w.StonesLeft <= 0 ? "ui.market.stone.none" : w.Heard.Contains("seen.stone") ? "ui.market.stone.again" : "ui.market.stone.text"), list);
            w.Hear("seen.stone");
        }

        /// <summary>The cell the keys are on.</summary>
        public int StoneCell { get; private set; }
        public string StoneNote { get; private set; } = "";
        public void PointStone(int cell) { if (Screen == GameScreen.Stone && World.Night?.Stone is StoneCut s && cell >= 0 && cell < s.Cells) StoneCell = cell; }
        public void ChipStone(int cell)
        {
            if (Screen != GameScreen.Stone || Asking != null || !(World.Night?.Stone is StoneCut s) || s.Sawn) return;
            PointStone(cell);
            if (s.IsOpen(cell)) return;
            if (s.IsMarked(cell)) { StoneNote = T("ui.market.stone.inked"); return; }
            if (s.Strokes <= 0) { StoneNote = T("ui.market.stone.blunt"); return; }
            World.ChipStone(cell);
            StoneNote = s.ShowsJade(cell) ? T("ui.market.stone.hurt") : Fill(T(s.Around(cell) == 0 ? "ui.market.stone.dust_none" : "ui.market.stone.dust"), s.Around(cell));
        }
        public void MarkStone(int cell) { if (Screen == GameScreen.Stone && Asking == null) { PointStone(cell); World.MarkStone(cell); } }
        public void SawStone()
        {
            if (Screen != GameScreen.Stone || Asking != null || !(World.Night?.Stone is StoneCut s)) return;
            if (s.Sawn) { Open(GameScreen.Play); return; }
            void Cut()
            {
                World.SawStone();
                StoneNote = Fill(T(s.Clean ? "ui.market.stone.clean" : s.Right == 0 ? "ui.market.stone.lost" : "ui.market.stone.done"), s.Coins, s.Right, s.Size, s.Broken) + (s.Right == 0 ? "" : " " + T(s.Grade >= 120 ? "ui.market.stone.grade_high" : s.Grade >= 90 ? "ui.market.stone.grade_mid" : "ui.market.stone.grade_low"));
            }
            if (s.Marks == 0) Question(T("ui.market.stone.ask"), T("ui.market.stone.ask.yes"), Cut, true); else Cut();
        }

        void PressStone(GameAction a)
        {
            if (!(World.Night?.Stone is StoneCut s)) { Open(GameScreen.Play); return; }
            int x = StoneCell % s.Wide, y = StoneCell / s.Wide;
            switch (a)
            {
                case GameAction.Up: StoneCell = x + s.Wide * Math.Max(0, y - 1); break;
                case GameAction.Down: StoneCell = x + s.Wide * Math.Min(s.High - 1, y + 1); break;
                case GameAction.Prev: StoneCell = y * s.Wide + Math.Max(0, x - 1); break;
                case GameAction.Next: StoneCell = y * s.Wide + Math.Min(s.Wide - 1, x + 1); break;
                case GameAction.Interact: if (s.Sawn) Open(GameScreen.Play); else ChipStone(StoneCell); break;
                case GameAction.Choice1: MarkStone(StoneCell); break;
                case GameAction.Choice2: SawStone(); break;
                case GameAction.Back: Open(GameScreen.Play); break; // it stays on the bench until dawn
            }
        }

        // ---- the box ----

        void OpenBox(List<TalkOption> list, Action<string, Action, bool> Do)
        {
            World w = World;
            string end = w.BoxEnd;
            if (end != null) { Board("ui.market.box", T("ui.market.box." + end), list); return; }
            if (!w.KnowsBuyer) { w.Hear("box.seen"); Board("ui.market.box", T("ui.market.box.text") + (w.Heard.Contains("box.book") ? "\n\n" + T("ui.market.box.known") : ""), list); return; }
            string late = w.FenceIsOther ? "late_" : "";
            void End(string how) { w.EndBox(how); string item = NameOf(w.Goods.Find(how == "paid" ? w.Market.PaidItem : how == "told" ? w.Market.ToldItem : w.Market.SilentItem)); Board("ui.market.box", T("ui.market.box.end." + late + how) + "\n\n" + Fill(T("ui.road.got"), item), new List<TalkOption>()); }
            if (w.CanPayBox) Do(late == "" ? Fill(T("ui.market.box.do_paid"), w.Market.Debt) : T("ui.market.box.do_late_paid"), () => End("paid"), false);
            Do(T("ui.market.box.do_told"), () => End("told"), false);
            Do(T("ui.market.box.do_silent"), () => End("silent"), false);
            Board("ui.market.box", T(late == "" ? "ui.market.box.choose" : "ui.market.box.choose_late") + (w.CanPayBox || late != "" ? "" : "\n\n" + Fill(T("ui.market.box.poor"), w.Market.Debt)), list);
        }

        void MarketOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Market == null || id != w.FenceId) return;
            string late = w.FenceIsOther ? "late_" : "";
            void Ask(string key, Func<string> reply) => list.Add(new TalkOption { Text = Speak(T(key), null), Pick = () => SetLine(reply()) });
            if (!w.Heard.Contains("seen.market")) Ask("talk.ask.market", () => T("talk.fence.market"));
            if (w.CanAskOfTally) Ask("talk.ask.tally", () => { w.Hear("box.fence"); return T("talk.fence." + late + "tally"); });
            if (w.BoxEnd is string end) Ask("talk.ask.bellman", () => T("talk.fence." + late + "bell_" + end));
        }

        /// <summary>Somebody waits, or is waited for.</summary>
        string TailTodo => World.Tail is MarketTail t && t.Mine && !World.RoadPlaying && World.Goods != null ? Fill(T("ui.market.todo.follow"), GuestName(t.Guest)) : null;

        void SayFromMarket(GameEvent e)
        {
            World w = World;
            void Bark(string key, float seconds, params object[] with) { Message = Fill(T(key), with); MessageLeft = seconds; }
            switch (e.Kind)
            {
                case EventKind.MarketEntered: Say("ui.market.entered", 6); break;
                case EventKind.MarketLeft: Say(e.Tag == "dawn" ? "ui.market.dawn" : "ui.market.still_night", 5); break;
                case EventKind.MarketLot: Bark(e.Amount == 0 ? "ui.market.say.first" : w.Night.Lot.Mine != null ? "ui.market.say.yours" : "ui.market.say.next", 4, LotName(w.Night.Lot), w.Night.Lot.Base); break;
                case EventKind.MarketCall: Bark(e.Amount == 1 ? "ui.market.say.once" : "ui.market.say.twice", 2, w.Night.Price, GuestName(w.Night.Leader)); break;
                case EventKind.MarketSold: Bark(e.Tag == "none" ? "ui.market.say.unsold" : e.Tag == VanDao.Core.World.PlayerId ? "ui.market.say.you" : "ui.market.say.sold", 3, LotName(w.Night.Lot), e.Amount, GuestName(e.Tag == "none" ? null : e.Tag)); break;
                case EventKind.MarketEnded: Say("ui.market.say.end", 6); break;
            }
        }
    }
}
