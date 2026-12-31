using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    /// <summary>The bag, what lies in chests and on bodies, and everything people say about things.</summary>
    public sealed partial class GameFlow
    {
        // ---- the bag ----

        public const int BagColumns = 9;
        /// <summary>The thing the board describes. Follows the mouse or the arrow keys.</summary>
        public Item PickedItem { get; private set; }

        /// <summary>What is carried but not worn, in the order it was found. Things that get used up lie in one heap for each kind.</summary>
        public List<Item> Unworn => World.Bag.FindAll(i => !World.IsWorn(i) && (i.Def.Slot != null || World.Bag.Find(x => x.Def == i.Def && x.Turns == i.Turns) == i));
        public int CountOf(Item i) => i.Def.Slot != null ? 1 : World.Bag.FindAll(x => x.Def == i.Def && x.Turns == i.Turns).Count;

        List<Item> Everything()
        {
            var list = new List<Item>();
            foreach (GearSlot s in Enum.GetValues(typeof(GearSlot))) if (World.Worn(s) is Item i) list.Add(i);
            list.AddRange(Unworn);
            return list;
        }

        void OpenBag()
        {
            if (!World.PlayerAlive) return;
            if (!World.IsSafePoint) { Say("ui.bag.fighting"); return; }
            Open(GameScreen.Bag);
            if (PickedItem == null || !World.Bag.Contains(PickedItem)) PickedItem = World.Worn(GearSlot.Weapon);
        }

        public void PointAt(Item i) { if (Screen == GameScreen.Bag && World.Bag.Contains(i)) PickedItem = i; }

        void MovePick(int by)
        {
            List<Item> all = Everything();
            if (all.Count == 0) return;
            int at = all.IndexOf(PickedItem);
            PickedItem = at < 0 ? all[0] : Math.Abs(by) == 1 ? all[(at + by + all.Count) % all.Count] : all[Math.Max(0, Math.Min(all.Count - 1, at + by))];
        }

        /// <summary>Puts on, takes off or uses up the picked thing.</summary>
        public void UsePicked()
        {
            Item i = PickedItem;
            if (Screen != GameScreen.Bag || i == null || !World.Bag.Contains(i)) return;
            if (i.Def.Slot is GearSlot slot)
            {
                if (!World.IsWorn(i)) World.Wear(i);
                else if (slot == GearSlot.Weapon) Say("ui.bag.weapon");
                else World.TakeOff(slot);
                return;
            }
            if (i.Def.Teaches != null) { ReadPicked(i); return; }
            if (i.Def.Herb) { Say("ui.bag.herb", 4); return; }
            if (i.Def.Cargo) { Say("ui.bag.cargo", 4); return; }
            if (i.Def.Pill) SwallowPicked(i);
            else if (!World.CanUse(i)) { Say("ui.bag.no_heal"); return; }
            else { World.Use(i); Say("ui.bag.used", 2, NameOf(i.Def)); }
            PickedItem = Unworn.Find(x => x.Def == i.Def && x.Turns == i.Turns) ?? World.Worn(GearSlot.Weapon);
        }

        /// <summary>From one of the player's own boards straight to another.</summary>
        public void TurnBoard(GameScreen to)
        {
            if (Asking != null || Screen == to || Screen != GameScreen.Bag && Screen != GameScreen.Wardrobe && Screen != GameScreen.Skills && Screen != GameScreen.Map && Screen != GameScreen.Book) return;
            if (to == GameScreen.Bag) OpenBag();
            else if (to == GameScreen.Wardrobe) { OpenBag(); if (Screen == GameScreen.Bag) Open(to); }
            else if (to == GameScreen.Skills) OpenSkills();
            else if (to == GameScreen.Map) Open(to);
            else if (to == GameScreen.Book) OpenBook();
        }

        void PressBag(GameAction a)
        {
            if (ItemMenu != null) { PressItemMenu(a); return; }
            switch (a)
            {
                case GameAction.Inventory: case GameAction.Back: Open(GameScreen.Play); break;
                case GameAction.SwapOutfit: Open(GameScreen.Wardrobe); break;
                case GameAction.Interact: UsePicked(); break;
                case GameAction.Prev: MovePick(-1); break;
                case GameAction.Next: MovePick(1); break;
                case GameAction.Up: MovePick(-BagColumns); break;
                case GameAction.Down: MovePick(BagColumns); break;
                case GameAction.SlotSwift: if (Guided) OpenItemMenu(PickedItem); break;
                case GameAction.Retry: SortBag(); break;
                case GameAction.Skills: if (Guided) TurnBoard(GameScreen.Skills); break;
                case GameAction.Map: if (Guided) TurnBoard(GameScreen.Map); break;
                case GameAction.Book: if (Guided) TurnBoard(GameScreen.Book); break;
            }
        }

        // ---- words ----

        public string NameOf(ItemDef d) => T("item." + d.Id);

        /// <summary>One line for each thing it does.</summary>
        public List<string> EffectsOf(ItemDef d) => d.Pill ? PillLines(d, 1) : d.Herb ? new List<string> { T("fx.herb") } : d.Cargo ? new List<string> { World.Carting == null ? T("fx.none") : Fill(T("fx.cargo"), World.Carting.LoadPercent) } : StatsOf(d);

        List<string> StatsOf(ItemDef d)
        {
            var list = new List<string>();
            if (d.Teaches != null) list.Add(Fill(T("fx.teaches"), T("ability." + d.Teaches)));
            if (d.Heal > 0) list.Add(Fill(T("fx.heal"), d.Heal));
            foreach (Effect e in Enum.GetValues(typeof(Effect)))
            {
                int v = d.Effects[(int)e];
                if (v == 0) continue;
                string name = e.ToString();
                double shown = name.EndsWith("Cm", StringComparison.Ordinal) ? v / 100.0 : name.EndsWith("Ms", StringComparison.Ordinal) ? v / 1000.0 : v;
                string number = Math.Abs(shown).ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
                list.Add(Fill(T("fx." + name), (v > 0 ? "+" : "-") + number, number));
            }
            if (list.Count == 0) list.Add(T("fx.none"));
            return list;
        }

        /// <summary>Everything the board says about the picked thing, below its name.</summary>
        public string DetailOf(Item i)
        {
            string s = i.Def.Slot is GearSlot slot ? T("slot." + slot) : T(i.Def.Herb ? "slot.herb" : i.Def.Pill ? "slot.pill" : i.Def.Cargo ? "slot.cargo" : "slot.none") + (i.Turns > 0 ? "   " + TurnsWord(i.Turns) : "");
            if (World.IsWorn(i)) s += "   " + T("ui.bag.worn");
            s += "\n\n" + string.Join("\n", EffectsOf(i)) + "\n\n" + T("item." + i.Def.Id + ".story") + "\n\n" + Fill(T("item.how." + i.How), i.FromId == null ? "" : PersonLabel(i.FromId));
            if (i.Turns > 0) s += "\n" + ToxinLine;
            if (!i.Def.Herb) s += "\n" + Fill(T("ui.bag.price"), World.Worth(i.Def));
            if (i.Def.Slot is GearSlot place && !World.IsWorn(i) && World.Worn(place) is Item now) s += "\n\n" + T("ui.bag.compare") + NameOf(now.Def) + "\n" + string.Join("\n", EffectsOf(now.Def));
            return s;
        }

        /// <summary>The numbers of the body as the fight will use them.</summary>
        public string BodyLine
        {
            get
            {
                World w = World;
                return Fill(T("ui.bag.sum"), w.PlayerHp + "/" + w.MaxHp, w.QiMilli / 1000 + "/" + w.MaxQi, w.SlashDamage, w.SlashRange.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ','), Seconds(w.DashCooldownMs), w.Coins);
            }
        }

        // ---- opening things ----

        /// <summary>The thing to open, unless a person stands nearer.</summary>
        SpotState SpotBefore
        {
            get
            {
                SpotState s = World.SpotInReach;
                if (s == null || !(World.TalkPartner is string who) || World.CanTakeStrip) return null;
                return Vec2.Distance(World.PlayerPos, World.SpotAt(s)) < Vec2.Distance(World.PlayerPos, World.WhereIs(who)) ? s : null;
            }
        }

        string SpotPrompt(SpotState s) => T(s.Def.OwnerId == null ? "ui.prompt.loot" : "ui.prompt.steal") + T("spot." + s.Def.Id);
        string Labels(List<string> ids) => string.Join(", ", ids.ConvertAll(LabelOf));

        void OpenSpot(SpotState s, string told = null)
        {
            World w = World;
            var list = new List<TalkOption>();
            void Taken(string what, List<string> saw)
            {
                string line = T("ui.loot.got") + what + "." + (s.Def.OwnerId == null ? "" : " " + (saw.Count > 0 ? Fill(T("ui.loot.seen"), Labels(saw)) : T("ui.loot.unseen")));
                if (!s.Empty) { OpenSpot(s, line); return; }
                Open(GameScreen.Play);
                Message = line;
                MessageLeft = 4;
            }
            if (s.Def.OwnerId == null && s.Items.Count + (s.Coins > 0 ? 1 : 0) > 1)
                list.Add(new TalkOption { Text = T("ui.loot.all"), Meant = true, Pick = () =>
                {
                    var names = new List<string>();
                    if (s.Coins > 0) { names.Add(Fill(T("ui.loot.coins"), s.Coins)); w.TakeCoins(s); }
                    foreach (string id in new List<string>(s.Items)) { names.Add(NameOf(w.Goods.Find(id))); w.Take(s, id); }
                    Taken(string.Join(", ", names), new List<string>());
                } });
            if (s.Coins > 0) { string coins = Fill(T("ui.loot.coins"), s.Coins); list.Add(new TalkOption { Text = coins, Meant = s.Def.OwnerId == null, Pick = () => Taken(coins, w.TakeCoins(s)) }); }
            foreach (string id in s.Items)
            {
                if (list.Count == MaxOptions) break;
                ItemDef d = w.Goods.Find(id);
                list.Add(new TalkOption { Text = NameOf(d) + "   (" + string.Join(", ", EffectsOf(d)) + ")", Meant = s.Def.OwnerId == null, Pick = () => Taken(NameOf(d), w.Take(s, d.Id)) });
            }
            string text = told == null ? "" : told + "\n";
            if (s.Def.OwnerId == null) text += T("ui.loot.text");
            else
            {
                List<string> eyes = w.Watchers();
                text += Fill(T("ui.loot.owned"), LabelOf(s.Def.OwnerId)) + " " + (eyes.Count > 0 ? Fill(T("ui.loot.watched"), Labels(eyes)) : T("ui.loot.unwatched"));
            }
            Board("spot." + s.Def.Id, text, list);
        }

        void SayFromGear(GameEvent e)
        {
            if (e.Kind == EventKind.LastStood) Say("ui.gear.last_stood", 4);
            else if (e.Kind == EventKind.WardSpent) Say("ui.gear.ward_spent", 4);
        }

        // ---- talking about things ----

        bool InItemTopic => topic == "wares" || topic == "lessons";

        string TradeOf(string id) => id == VanDao.Core.World.FerrymanId ? "ferryman" : id == Him ? "duelist" : World.PersonOf(id).Def.Trade;

        /// <summary>
        /// What somebody has to say about a thing before anything else, or null. Theft first, then what they recognise on the player.
        /// Everything but an open accusation is said once.
        /// </summary>
        string ItemLine(string id)
        {
            World w = World;
            if (w.Goods == null || w.OnRiver) return null;
            string trade = TradeOf(id);
            if (w.SeesOwnThing(id)) return T("talk.theft.own");
            string known = w.TheftKnown(id, id);
            if (known != null && known != "missing") return (known == "told_theft" ? T("talk.theft.told") + " " : "") + T("talk.theft." + trade);
            foreach (SpotState s in w.Spots)
                if (s.Def.OwnerId is string owner && owner != id && w.TheftKnown(id, owner) == "saw_theft" && w.Heard.Add("witness." + id + "." + owner)) return Fill(T("talk.theft.witness"), LabelOf(owner));
            if (known == "missing" && w.Heard.Add("missing." + id)) return T("talk.missing." + trade);
            foreach (GearSlot slot in Enum.GetValues(typeof(GearSlot)))
            {
                if (!(w.Worn(slot) is Item i) || !i.Def.KnownBy.Contains(trade) || !w.Heard.Add("known." + trade + "." + i.Def.Id)) continue;
                if (id == Her) w.SheSeesSabre();
                return T("talk.know." + trade + "." + i.Def.Id);
            }
            return null;
        }

        void ItemOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Goods == null || w.OnRiver) return;
            void Do(string text, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act(), next) }); }
            if (topic == "wares")
            {
                foreach (ItemDef d in w.WaresOf(id))
                {
                    if (list.Count == MaxOptions - 1) break;
                    Do(Fill(T("talk.ask.buy"), NameOf(d), w.AskingPrice(id, d), string.Join(", ", EffectsOf(d))), () => T(w.Buy(id, d) ? "talk.bought" : "talk.poor"), "wares");
                }
                Do(T("talk.ask.back"), () => T(list.Count == 1 ? "talk.wares.none" : "talk.wares"));
                return;
            }
            if (topic != null) return;
            if (w.CanGiveBack(id)) Do(T("talk.ask.give_back"), () => T(w.GiveBack(id) ? "talk.theft.returned" : "talk.theft.partly"));
            if (w.CanPayBack(id)) Do(Fill(T("talk.ask.pay_back"), w.OwedTo(id)), () => { w.PayBack(id); return T("talk.theft.paid"); });
            if (w.GiftFrom(id) is GiftDef g) Do(T("talk.ask.gift"), () => { w.AcceptGift(g); return T("talk.gift." + g.ItemId); });
            if (Guided) { if (w.CanTrade(id) && list.Count < MaxOptions) list.Add(new TalkOption { Text = T("talk.ask.wares"), Pick = () => OpenTrade(id) }); }
            else if (w.WaresOf(id).Count > 0) Do(T("talk.ask.wares"), () => T("talk.wares"), "wares");
        }
    }
}
