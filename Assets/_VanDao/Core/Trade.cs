using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Something the player put down. It stays where it is until they come back for it.</summary>
    public sealed class DroppedThing { public Place Place; public Vec2 Position; public Item Item; }

    // Selling things, and putting them down.
    public sealed partial class World
    {
        public readonly List<DroppedThing> Dropped = new List<DroppedThing>();
        public const int MostDropped = 200;

        /// <summary>What a thing is worth to somebody who trades. Finds have no price of their own, so what they do is counted.</summary>
        public int Worth(ItemDef d)
        {
            if (d.Price > 0) return d.Price;
            if (Goods.Start.Contains(d.Id)) return 2;
            if (d.Teaches != null) return 16;
            if (d.Slot == null) return 1;
            int good = 0;
            foreach (int e in d.Effects) if (e != 0) good++;
            return 10 + 4 * good;
        }

        /// <summary>Somebody with a basket of their own, who has it with them and has nothing against the player.</summary>
        public bool CanTrade(string id) => Goods != null && Free && !OnRiver && id != FerrymanId && id != DuelistId && !Shuns(id) && SpotOf(id) is SpotState s && IsWithOwner(s);

        /// <summary>Whoever would trade within reach of a voice, or null.</summary>
        public string TraderNear => TalkPartner is string id && CanTrade(id) ? id : null;

        /// <summary>What this person pays for a thing. When they would not have it, why holds the reason: trade, last, lent, herb, pill, cargo or known.</summary>
        public int OfferFor(string id, Item i, out string why)
        {
            why = null;
            if (id == null || !CanTrade(id) || !Bag.Contains(i)) { why = "trade"; return 0; }
            if (i.Def.Cargo) { if (WouldTakeCrate(id, out int coins)?.Def == i.Def) return coins; why = "cargo"; return 0; }
            if (i.Def.Pill) { if (WouldBuy(id, out int coins) is Item wanted && wanted.Def == i.Def && wanted.Turns == i.Turns) return coins; why = "pill"; return 0; }
            if (i.Def.Herb) { why = "herb"; return 0; }
            why = WhyKept(i);
            if (why != null) return 0;
            if (i.How == "stolen" && i.FromId != null && (i.FromId == id || TheftKnown(id, i.FromId) is string s && s != "missing")) { why = "known"; return 0; }
            return Math.Max(1, Math.Min(Worth(i.Def), PriceOf(id, i.Def)) / 2);
        }

        /// <summary>Things no hand lets go of: the only weapon, and what was only lent.</summary>
        string WhyKept(Item i) => i.How == "lent" ? "lent" : i.Def.Slot == GearSlot.Weapon && Bag.FindAll(x => x.Def.Slot == GearSlot.Weapon).Count < 2 ? "last" : null;

        /// <summary>What was sold lies in their basket from then on, and can be bought again.</summary>
        public bool Sell(string id, Item i)
        {
            int coins = OfferFor(id, i, out string why);
            if (why != null) return false;
            if (i.Def.Cargo) return SellCrate(id);
            if (i.Def.Pill) return SellPill(id);
            Lose(i);
            SpotOf(id).Items.Add(i.Def.Id);
            Coins += coins;
            return true;
        }

        /// <summary>Why a thing cannot be put down here, or null.</summary>
        public string WhyNotDrop(Item i)
        {
            if (!CanChangeGear || !Bag.Contains(i)) return "busy";
            if (OnRiver || OverVoid || InRift || IsSunk(PlayerPos)) return "here";
            if (Dropped.Count >= MostDropped) return "many";
            return WhyKept(i);
        }

        public bool Drop(Item i)
        {
            if (WhyNotDrop(i) != null) return false;
            Lose(i);
            Dropped.Add(new DroppedThing { Place = Place, Position = PlayerPos, Item = i });
            return true;
        }

        /// <summary>Everything put down within reach of a hand, the nearest first.</summary>
        public List<DroppedThing> DroppedInReach
        {
            get
            {
                var near = new List<DroppedThing>();
                if (Dropped.Count == 0 || Goods == null || OnRiver || !CanChangeGear) return near;
                foreach (DroppedThing d in Dropped) if (d.Place == Place && Vec2.Distance(d.Position, PlayerPos) <= Goods.Reach && !IsSunk(d.Position)) near.Add(d);
                near.Sort((a, b) => Vec2.Distance(a.Position, PlayerPos).CompareTo(Vec2.Distance(b.Position, PlayerPos)));
                return near;
            }
        }

        public bool PickUp(DroppedThing d)
        {
            if (!DroppedInReach.Contains(d)) return false;
            Dropped.Remove(d);
            Bag.Add(d.Item);
            return true;
        }

        static int Shelf(ItemDef d) => d.Slot is GearSlot s ? (int)s : d.Teaches != null ? 20 : d.Pill ? 21 : d.Heal > 0 ? 22 : d.Herb ? 23 : 24;

        /// <summary>Gear by the place it is worn, then books, pills, food, herbs and crates.</summary>
        public void SortBag()
        {
            var by = new List<Item>(Bag);
            by.Sort((a, b) => { int c = Shelf(a.Def).CompareTo(Shelf(b.Def)); if (c == 0) c = string.CompareOrdinal(a.Def.Id, b.Def.Id); return c != 0 ? c : Bag.IndexOf(a).CompareTo(Bag.IndexOf(b)); });
            Bag.Clear();
            Bag.AddRange(by);
        }
    }

    /// <summary>What can be done with one thing in the bag.</summary>
    public sealed class ItemMenu
    {
        public Item Item;
        public readonly List<MenuEntry> Entries = new List<MenuEntry>();
        public int Row;
    }

    /// <summary>One line at a trader's: something of theirs, or something of the player's.</summary>
    public sealed class TradeLine
    {
        public ItemDef Def;
        /// <summary>Null for their own goods.</summary>
        public Item Item;
        public int Price, Count;
        public string Why;
    }

    // The menu of a thing in the bag, the trader's board, and picking up what lies on the ground.
    public sealed partial class GameFlow
    {
        // ---- the menu of one thing ----

        public ItemMenu ItemMenu { get; private set; }

        public void OpenItemMenu(Item i)
        {
            if (Screen != GameScreen.Bag || Asking != null || i == null || !World.Bag.Contains(i)) return;
            PickedItem = i;
            var m = new ItemMenu { Item = i };
            World w = World;
            void Add(string text, Action pick, string why = null) => m.Entries.Add(new MenuEntry { Text = text, Pick = pick, Why = why });
            string Why(string key, string why) => why == null ? null : T(key + why);
            string use = i.Def.Slot != null ? w.IsWorn(i) ? "take_off" : w.Worn(i.Def.Slot.Value) != null ? "swap" : "wear" : i.Def.Teaches != null ? "read" : i.Def.Pill ? "swallow" : i.Def.Herb || i.Def.Cargo ? null : "use";
            if (use != null) Add(T("ui.item." + use), UsePicked, use == "take_off" && i.Def.Slot == GearSlot.Weapon ? T("ui.bag.weapon") : use == "use" && !w.CanUse(i) ? T("ui.bag.no_heal") : null);
            int count = CountOf(i);
            string trader = w.TraderNear;
            int offer = w.OfferFor(trader, i, out string no);
            Add(no == null ? Fill(T("ui.item.sell_to"), LabelOf(trader), offer) : T("ui.item.sell"), () => SellPicked(trader), Why("ui.sell.no_", no));
            string stay = w.WhyNotDrop(i);
            Add(T("ui.item.drop"), () => DropPicked(1), Why("ui.drop.no_", stay));
            if (count > 1) Add(Fill(T("ui.item.drop_all"), count), () => DropPicked(count), Why("ui.drop.no_", stay));
            ItemMenu = m;
        }

        public void CloseItemMenu() => ItemMenu = null;
        public void PointItemMenu(int row) { if (ItemMenu != null && Asking == null && row >= 0 && row < ItemMenu.Entries.Count) ItemMenu.Row = row; }
        public void PickItemMenu(int row)
        {
            if (ItemMenu == null || Asking != null || row < 0 || row >= ItemMenu.Entries.Count) return;
            MenuEntry e = ItemMenu.Entries[row];
            ItemMenu.Row = row;
            if (!e.Open) { Say2(e.Why); return; }
            ItemMenu = null;
            e.Pick();
        }

        void PressItemMenu(GameAction a)
        {
            int n = ItemMenu.Entries.Count;
            if (a == GameAction.Up || a == GameAction.Down) ItemMenu.Row = (ItemMenu.Row + (a == GameAction.Up ? n - 1 : 1)) % n;
            else if (a == GameAction.Interact || a == GameAction.SlotSwift) PickItemMenu(ItemMenu.Row);
            else if (a >= GameAction.Choice1 && a < GameAction.Choice1 + n) PickItemMenu(a - GameAction.Choice1);
            else CloseItemMenu();
        }

        /// <summary>After a thing is gone, the board shows the next of its kind, or whatever took its place.</summary>
        void PickNext(Item gone, int at)
        {
            List<Item> all = Everything();
            PickedItem = all.Find(x => x.Def == gone.Def && x.Turns == gone.Turns) ?? (all.Count == 0 ? null : all[Math.Max(0, Math.Min(all.Count - 1, at))]);
        }

        void SellPicked(string trader)
        {
            Item i = PickedItem;
            int at = Everything().IndexOf(i);
            int coins = World.OfferFor(trader, i, out _);
            if (World.Sell(trader, i)) Say2(Fill(T("ui.sold"), NameOf(i.Def), coins, World.Coins));
            PickNext(i, at);
        }

        void DropPicked(int count)
        {
            Item first = PickedItem;
            int at = Everything().IndexOf(first), n = 0;
            foreach (Item i in World.Bag.FindAll(x => x == first || first.Def.Slot == null && x.Def == first.Def && x.Turns == first.Turns)) if (n < count && World.Drop(i)) n++;
            if (n > 0) Say2(Fill(T("ui.dropped"), NameOf(first.Def) + (n > 1 ? " x" + n : "")));
            PickNext(first, at);
        }

        public void SortBag() { if (Screen == GameScreen.Bag) { World.SortBag(); Say("ui.bag.sorted", 1.5f); } }

        // ---- what lies on the ground ----

        bool DropBefore
        {
            get
            {
                List<DroppedThing> near = World.DroppedInReach;
                return near.Count > 0 && (!(World.TalkPartner is string who) || Vec2.Distance(World.PlayerPos, near[0].Position) < Vec2.Distance(World.PlayerPos, World.WhereIs(who)));
            }
        }

        string DropPrompt { get { List<DroppedThing> near = World.DroppedInReach; return T("ui.prompt.pick_up") + NameOf(near[0].Item.Def) + (near.Count > 1 ? Fill(T("ui.prompt.and_more"), near.Count - 1) : ""); } }

        void PickUpDropped()
        {
            var names = new List<string>();
            foreach (DroppedThing d in World.DroppedInReach) if (World.PickUp(d)) names.Add(NameOf(d.Item.Def));
            if (names.Count > 0) Say2(T("ui.loot.got") + string.Join(", ", names) + ".");
        }

        // ---- trading ----

        public string TradeWith { get; private set; }
        public bool Selling { get; private set; }
        public int TradeRow { get; private set; }
        public string TradeNote { get; private set; } = "";
        List<TradeLine> tradeLines = new List<TradeLine>();
        public IReadOnlyList<TradeLine> TradeLines => tradeLines;

        void OpenTrade(string id)
        {
            TradeWith = id;
            Over(GameScreen.Trade);
            TurnTrade(World.WaresOf(id).Count == 0);
        }

        public void TurnTrade(bool selling)
        {
            if (Screen != GameScreen.Trade) return;
            Selling = selling;
            TradeRow = 0;
            TradeNote = "";
            ReadTrade();
        }

        void ReadTrade()
        {
            var list = new List<TradeLine>();
            World w = World;
            if (!Selling)
                foreach (ItemDef d in w.WaresOf(TradeWith)) { int price = w.AskingPrice(TradeWith, d); list.Add(new TradeLine { Def = d, Price = price, Count = w.SpotOf(TradeWith).Items.FindAll(x => x == d.Id).Count, Why = w.Coins < price ? T("ui.trade.poor") : null }); }
            else
            {
                List<Item> all = Unworn;
                foreach (GearSlot s in Enum.GetValues(typeof(GearSlot))) if (w.Worn(s) is Item on) all.Add(on); // what is worn comes last, so that nobody sells their shirt by habit
                foreach (Item i in all) { int price = w.OfferFor(TradeWith, i, out string why); list.Add(new TradeLine { Def = i.Def, Item = i, Price = price, Count = CountOf(i), Why = why == null ? null : T("ui.sell.no_" + why) }); }
                List<TradeLine> no = list.FindAll(x => x.Why != null);
                list.RemoveAll(x => x.Why != null);
                list.AddRange(no);
            }
            tradeLines = list;
            TradeRow = Math.Max(0, Math.Min(TradeRow, list.Count - 1));
        }

        public void PointTrade(int row) { if (Screen == GameScreen.Trade && Asking == null && row >= 0 && row < tradeLines.Count) TradeRow = row; }

        /// <summary>Buys or sells the thing on a row, one at a time.</summary>
        public void Deal(int row)
        {
            if (Screen != GameScreen.Trade || Asking != null || row < 0 || row >= tradeLines.Count) return;
            TradeRow = row;
            TradeLine l = tradeLines[row];
            if (l.Why != null) { TradeNote = l.Why; return; }
            void Do()
            {
                bool done = l.Item == null ? World.Buy(TradeWith, l.Def) : World.Sell(TradeWith, l.Item);
                if (done) TradeNote = Fill(T(l.Item == null ? "ui.bought" : "ui.sold"), NameOf(l.Def), l.Price, World.Coins);
                ReadTrade();
            }
            if (l.Item != null && World.IsWorn(l.Item)) Question(Fill(T("ui.ask.sell_worn"), NameOf(l.Def)), T("ui.item.sell"), Do, true); else Do();
        }

        void PressTrade(GameAction a)
        {
            int n = Math.Max(1, tradeLines.Count);
            if (a == GameAction.Back)
            {
                CloseOver();
                if (Screen == GameScreen.Talk) { TalkOptions = OptionsFor(TalkingTo); } // the purse and the basket are not what they were
            }
            else if (a == GameAction.Up || a == GameAction.Down) TradeRow = (TradeRow + (a == GameAction.Up ? n - 1 : 1)) % n;
            else if (a == GameAction.Prev || a == GameAction.Next || a == GameAction.SwapOutfit) TurnTrade(!Selling);
            else if (a == GameAction.Interact) Deal(TradeRow);
        }

        /// <summary>What the board says about a thing at a trader's.</summary>
        public string TradeDetail(TradeLine l)
        {
            string s = l.Item != null ? DetailOf(l.Item) : (l.Def.Slot is GearSlot slot ? T("slot." + slot) : T(l.Def.Herb ? "slot.herb" : l.Def.Pill ? "slot.pill" : l.Def.Cargo ? "slot.cargo" : "slot.none")) + "\n\n" + string.Join("\n", EffectsOf(l.Def)) + "\n\n" + T("item." + l.Def.Id + ".story");
            if (l.Item == null && l.Def.Slot is GearSlot place && World.Worn(place) is Item now) s += "\n\n" + T("ui.bag.compare") + NameOf(now.Def) + "\n" + string.Join("\n", EffectsOf(now.Def));
            return s;
        }
    }
}
