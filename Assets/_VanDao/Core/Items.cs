using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    public enum GearSlot { Weapon, Head, Robe, Hands, Belt, Feet, Ring, Charm }

    /// <summary>Everything a worn thing can change about a fight. Lengths are in hundredths, times in ms. See World.Fx for who reads them.</summary>
    public enum Effect
    {
        SlashDamage, SlashArc, SlashRangeCm, SlashWindupMs, SlashRecoveryMs, SlashQi, RiposteDamage, AfterDashDamage,
        DashCm, DashCooldownMs, EvadeQi, EvadeFreesDash,
        SkillQi, SkillRangeCm, SkillBackDamage, SkillBlood,
        MaxHp, MaxQi, DrawQi, WaterQi, QiGuard, Poise, LastStand, SlowHeal,
        Unseen, SoftStep, BoltWard, TendPercent, Afloat,
        ToxinRoom, PillTime, BrewCalm,
        LoadEase
    }

    /// <summary>A real thing with an owner and a past. The rules know nothing of its look: Gear in the runtime draws it by its id, and AppearanceRecipe says what is hidden.</summary>
    public sealed class ItemDef
    {
        public string Id;
        /// <summary>Null for something that is used up instead of worn.</summary>
        public GearSlot? Slot;
        public int Price, Heal;
        /// <summary>The art a book holds, or null. Reading uses the book up.</summary>
        public string Teaches;
        /// <summary>Grows somewhere and goes into a furnace.</summary>
        public bool Herb;
        /// <summary>Comes out of a furnace. See AlchemyDef for the rest of it.</summary>
        public bool Pill;
        /// <summary>A crate. It is worth something to one person and weighs on whoever carries it.</summary>
        public bool Cargo;
        public readonly int[] Effects = new int[World.EffectCount];
        /// <summary>Trades of the people who know this thing when they see it worn.</summary>
        public readonly List<string> KnownBy = new List<string>();
        public string Icon => "item_" + Id.Replace('.', '_');
    }

    /// <summary>A chest, a basket, a body: something that holds things. With an owner, taking from it is theft, and what is in it is also what they sell.</summary>
    public sealed class SpotDef
    {
        public string Id, OwnerId, Need, Prop;
        public Place Place;
        /// <summary>Which hollow of the map it lies in. -1: it lies where Position says, in every world.</summary>
        public int Nook = -1;
        public Vec2 Position;
        public int Coins;
        public readonly List<string> Items = new List<string>();
    }

    /// <summary>What lies together somewhere in the wilds. There are more of these than places, so no world has all of them.</summary>
    public sealed class Bundle { public int Coins; public readonly List<string> Items = new List<string>(); }

    public sealed class GiftDef { public string ItemId, FromId, Need; }

    public sealed class ItemCatalog
    {
        public const string DisciplesRobe = "robe.disciple", RiftCharm = "charm.rift", Body = "landing.body";
        public readonly List<ItemDef> Items = new List<ItemDef>();
        public readonly List<SpotDef> Spots = new List<SpotDef>();
        public readonly List<Bundle> Bundles = new List<Bundle>(), PlainBundles = new List<Bundle>(), CoastBundles = new List<Bundle>(), TownBundles = new List<Bundle>(), SkyBundles = new List<Bundle>(), MountBundles = new List<Bundle>(), NetherBundles = new List<Bundle>();
        public readonly List<GiftDef> Gifts = new List<GiftDef>();
        public readonly List<string> Start = new List<string>();
        public float Reach, TheftSight, TheftNear;
        public string StockItem, StockSpot;
        public int StockDays, StockMost;

        public ItemDef Find(string id) => Items.Find(i => i.Id == id);
        public SpotDef Spot(string id) => Spots.Find(s => s.Id == id);

        public static ItemCatalog Parse(string json, CombatTuning tuning, FolkCatalog folk)
        {
            var cat = new ItemCatalog();
            var root = new JsonObject(Json.Parse(json), "items");
            root.Int("version", 1, 1);
            var placed = new HashSet<string>();
            string Known(object raw, string where) => raw is string s && cat.Find(s) != null ? s : throw new DataException(where + ": no such item " + raw);
            string Once(object raw, string where) { string id = Known(raw, where); ItemDef d = cat.Find(id); return d.Slot == null && d.Teaches == null || placed.Add(id) ? id : throw new DataException(where + ": " + id + " is in two places"); }
            string Person(string id, string where) => id == null || folk.Villagers.Exists(v => v.Id == id) || folk.Paths.People.Exists(v => v.Id == id) || folk.Wilds.People.Exists(v => v.Id == id) || id == World.FerrymanId || id == World.DuelistId ? id : throw new DataException(where + ": nobody is " + id);

            int n = 0;
            foreach (object raw in root.List("items"))
            {
                var o = new JsonObject(raw, "items.items[" + n++ + "]");
                var d = new ItemDef { Id = o.String("id"), Price = o.Int("price", 0, 100000) };
                if (cat.Find(d.Id) != null) throw new DataException(o.Where + ".id: duplicate " + d.Id);
                string slot = o.StringOrNull("slot");
                if (slot != null) d.Slot = Enum.TryParse(slot, out GearSlot g) && g.ToString() == slot ? g : throw new DataException(o.Where + ".slot: no slot " + slot);
                else if (o.Has("teaches")) d.Teaches = o.String("teaches");
                else if (o.Has("kind"))
                {
                    string kind = o.String("kind");
                    d.Herb = kind == "herb"; d.Pill = kind == "pill"; d.Cargo = kind == "cargo";
                    if (!d.Herb && !d.Pill && !d.Cargo) throw new DataException(o.Where + ".kind: no kind " + kind);
                    if (d.Pill) d.Heal = o.Int("heal", 0, 100000);
                }
                else d.Heal = o.Int("heal", 1, 100000);
                JsonObject e = o.Object("effects");
                foreach (string key in e.Keys)
                {
                    if (!Enum.TryParse(key, out Effect kind) || kind.ToString() != key) throw new DataException(e.Where + ": no effect " + key);
                    d.Effects[(int)kind] = e.Int(key, -1000, 1000);
                    if (key.EndsWith("Ms") && d.Effects[(int)kind] % World.TickMs != 0) throw new DataException(e.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms");
                }
                e.Done();
                foreach (object who in o.List("knownBy")) d.KnownBy.Add(who as string ?? throw new DataException(o.Where + ".knownBy: must hold text"));
                o.Done();
                cat.Items.Add(d);
            }
            foreach (object raw in root.List("start")) cat.Start.Add(Once(raw, "items.start"));
            if (!cat.Start.Exists(id => cat.Find(id).Slot == GearSlot.Weapon)) throw new DataException("items.start: nothing to hold");
            n = 0;
            foreach (object raw in root.List("spots"))
            {
                var o = new JsonObject(raw, "items.spots[" + n++ + "]");
                var s = new SpotDef
                {
                    Id = o.String("id"), OwnerId = Person(o.StringOrNull("ownerId"), o.Where + ".ownerId"), Need = o.StringOrNull("need"), Prop = o.StringOrNull("prop"), Coins = o.Int("coins", 0, 1000),
                    Position = new Vec2(o.Float("x", 0.3f, tuning.Width - 0.3f), o.Float("y", 0.3f, tuning.WaterEdgeY - 0.3f))
                };
                string place = o.String("place");
                s.Place = Enum.TryParse(place, out Place p) && p.ToString() == place && p < Place.Crossing ? p : throw new DataException(o.Where + ".place: no place " + place);
                if (cat.Spot(s.Id) != null) throw new DataException(o.Where + ".id: duplicate " + s.Id);
                foreach (Column c in s.Place == Place.Landing ? tuning.Columns : s.Place == Place.Reeds ? folk.Search.Snags : folk.Paths.Columns)
                    if (Vec2.Distance(c.Position, s.Position) < c.Radius + 0.4f) throw new DataException(o.Where + ": stands inside a column");
                foreach (object item in o.List("items"))
                {
                    s.Items.Add(Once(item, o.Where + ".items"));
                    if (s.OwnerId != null && cat.Find((string)item).Price == 0) throw new DataException(o.Where + ".items: " + item + " has an owner but no price, so it could never be paid back");
                }
                o.Done();
                cat.Spots.Add(s);
            }
            JsonObject wild = root.Object("wild");
            n = 0;
            foreach (object raw in wild.List("spots"))
            {
                var o = new JsonObject(raw, wild.Where + ".spots[" + n++ + "]");
                string place = o.String("place");
                var s = new SpotDef { Id = o.String("id"), Prop = o.String("prop"), Place = Enum.TryParse(place, out Place p) && p > Place.Crossing && p < Place.Plain ? p : throw new DataException(o.Where + ".place: not in the wilds: " + place) };
                s.Nook = cat.Spots.FindAll(x => x.Place == s.Place).Count;
                if (cat.Spot(s.Id) != null) throw new DataException(o.Where + ".id: duplicate " + s.Id);
                if (s.Nook >= folk.Wilds.Places[s.Place].Nooks) throw new DataException(o.Where + ": more things than hollows");
                o.Done();
                cat.Spots.Add(s);
            }
            n = 0;
            foreach (object raw in wild.List("bundles"))
            {
                var o = new JsonObject(raw, wild.Where + ".bundles[" + n++ + "]");
                var b = new Bundle { Coins = o.Int("coins", 0, 1000) };
                foreach (object item in o.List("items")) b.Items.Add(Once(item, o.Where + ".items"));
                o.Done();
                cat.Bundles.Add(b);
            }
            if (cat.Bundles.Count < cat.Spots.FindAll(x => x.Nook >= 0).Count) throw new DataException(wild.Where + ".bundles: not enough to go round");
            wild.Done();
            if (cat.Spot(Body) == null) throw new DataException("items.spots: " + Body + " is missing");
            n = 0;
            foreach (object raw in root.List("gifts"))
            {
                var o = new JsonObject(raw, "items.gifts[" + n++ + "]");
                cat.Gifts.Add(new GiftDef { ItemId = Once(o.String("itemId"), o.Where + ".itemId"), FromId = Person(o.String("fromId"), o.Where + ".fromId"), Need = o.String("need") });
                o.Done();
            }
            ReadLand(folk.Wilds.Plain, cat.PlainBundles);
            ReadLand(folk.Wilds.Coast, cat.CoastBundles);
            ReadLand(folk.Wilds.Town, cat.TownBundles);
            ReadLand(folk.Wilds.Sky, cat.SkyBundles);
            ReadLand(folk.Wilds.Mount, cat.MountBundles);
            ReadLand(folk.Wilds.Nether, cat.NetherBundles);
            // What lies in the hollows of a wide land, and what its people have for sale.
            void ReadLand(LandDef land, List<Bundle> bundles)
            {
                JsonObject open = root.Object(land.Key);
                int k = 0;
                foreach (string key in new[] { "spots", "wares" })
                {
                    k = 0;
                    foreach (object raw in open.List(key))
                    {
                        var o = new JsonObject(raw, open.Where + "." + key + "[" + k + "]");
                        var s = new SpotDef { Id = o.String("id"), Prop = o.String("prop"), Place = land.Place, Nook = key == "spots" ? k : -1 };
                        k++;
                        if (cat.Spot(s.Id) != null) throw new DataException(o.Where + ".id: duplicate " + s.Id);
                        if (key == "wares")
                        {
                            s.OwnerId = o.String("ownerId");
                            if (!land.People.Exists(v => v.Id == s.OwnerId)) throw new DataException(o.Where + ".ownerId: " + s.OwnerId + " does not live here");
                            s.Coins = o.Int("coins", 0, 1000);
                            foreach (object item in o.List("items")) { s.Items.Add(Once(item, o.Where + ".items")); if (cat.Find((string)item).Price == 0) throw new DataException(o.Where + ".items: " + item + " has no price"); }
                        }
                        o.Done();
                        cat.Spots.Add(s);
                    }
                    if (key == "spots" && k != land.Nooks) throw new DataException(open.Where + ".spots: there are " + land.Nooks + " hollows");
                }
                k = 0;
                foreach (object raw in open.List("bundles"))
                {
                    var o = new JsonObject(raw, open.Where + ".bundles[" + k++ + "]");
                    var b = new Bundle { Coins = o.Int("coins", 0, 1000) };
                    foreach (object item in o.List("items")) b.Items.Add(Once(item, o.Where + ".items"));
                    o.Done();
                    bundles.Add(b);
                }
                if (bundles.Count < land.Nooks) throw new DataException(open.Where + ".bundles: not enough to go round");
                open.Done();
            }
            foreach (string id in new[] { World.SluiceKey, World.BoatKnot, World.PaperKite, World.Compass, World.SedgeShoes, World.SeaLamp, World.NightPass, World.InkRing, World.Clapper, World.Puppet, World.NailRing, World.HammerBelt, World.VeinSeed, World.MedicineBelt, World.CauldronCharm, World.SpoonRing, World.ChalkCharm, World.CarryStrap, World.NightBand, World.HouseRobe, World.ReturnShoes, World.MasterBelt, World.StonePestle, World.HandLamp, World.NameCord, World.NameRobe, World.FivePrints, World.FiveKnots, World.ChalkPin, World.CraneShoes, World.AnchorBelt, World.AshCharm, World.SkeinRobe, World.LastPage, World.OathBlade, World.CinderBelt, World.FiveFlag, World.StakeRing, World.DoubleThread, World.CalledRing, World.SoulNeedle, World.NineCloth, World.TeaCup, World.GrassRing, World.TeaCloth, World.DogBowl, World.ShortLeash, World.OldCollar }) Once(id, "items: what is given out there"); // see Plain.cs, Coast.cs, Town.cs, Veins.cs and Alchemy.cs
            foreach (DreamerDef x in folk.Wilds.Dream.Dreamers) Once(x.Item, "folk.wilds.dream.dreamers");
            foreach (var x in folk.Wilds.Dream.Wares) Once(x.item, "folk.wilds.dream.sand.wares");
            Once(folk.Wilds.Dream.OwnItem, "folk.wilds.dream.sand.ownItem");
            foreach (GreatDef g in folk.Wilds.Greats.All) Once(g.PrizeId, "folk.wilds.greats");
            foreach (GreatDef g in folk.Wilds.Greats.Keepers) Once(g.PrizeId, "folk.wilds.greats.keepers");
            foreach (string id in folk.Wilds.Karma.Gifts(cat)) Once(id, "folk.wilds.karma");
            foreach (string id in new[] { folk.Wilds.Terrain.LiftItem, folk.Wilds.Terrain.EnterItem, folk.Wilds.Terrain.WaitItem }) Once(id, "folk.wilds.terrain.hill");
            foreach (string id in folk.Wilds.Stele.Items) Once(id, "folk.wilds.stele.ends");
            foreach (string id in folk.Wilds.Arena.Items) Once(id, "folk.wilds.arena");
            foreach (string id in folk.Wilds.Angling.Items) Once(id, "folk.wilds.angling");
            foreach (string id in folk.Wilds.Fame.Items) Once(id, "folk.wilds.fame.ends");
            foreach (string id in folk.Wilds.Hurts.Items) Once(id, "folk.wilds.hurts.ends");
            foreach (WaterDef water in folk.Wilds.Angling.Waters) foreach (FishDef f in water.Fish) if (!(cat.Find(f.Item) is ItemDef fish) || fish.Heal <= 0 || fish.Price == 0) throw new DataException("folk.wilds.angling.waters: no such fish among the items, or nobody would eat or buy it: " + f.Item);
            foreach (string id in new[] { folk.Wilds.Home.RoadItem, folk.Wilds.Home.StayItem }) Once(id, "folk.wilds.home.numbers");
            MarketDef market = folk.Wilds.Market;
            foreach (LotDef l in market.Rare) if (cat.Find(Once(l.Item, "folk.wilds.market.rare")).Slot == null) throw new DataException("folk.wilds.market.rare: " + l.Item + " is used up, so it is not rare");
            foreach (LotDef l in market.Common) if (cat.Find(Known(l.Item, "folk.wilds.market.common")).Slot != null || cat.Find(l.Item).Teaches != null || cat.Find(l.Item).Pill || cat.Find(l.Item).Cargo) throw new DataException("folk.wilds.market.common: " + l.Item + " is not for the small lots");
            foreach (string id in new[] { market.PaidItem, market.ToldItem, market.SilentItem }) Once(id, "folk.wilds.market.numbers");
            AlchemyDef brew = folk.Wilds.Alchemy;
            foreach (HerbDef h in brew.Herbs) if (cat.Find(h.Id)?.Herb != true) throw new DataException("folk.wilds.alchemy.herbs: no such herb among the items: " + h.Id);
            foreach (PillDef p in brew.Pills) if (cat.Find(p.Id)?.Pill != true) throw new DataException("folk.wilds.alchemy.pills: no such pill among the items: " + p.Id);
            foreach (ItemDef d in cat.Items) if (d.Herb && brew.Herb(d.Id) == null || d.Pill && brew.Pill(d.Id) == null) throw new DataException("items: " + d.Id + " grows nowhere and is made by nobody");
            HaulDef haul = folk.Wilds.Haul;
            foreach (GoodDef g in haul.Goods)
            {
                if (cat.Find(g.Id)?.Cargo != true || cat.Find(g.Id).Price == 0) throw new DataException("folk.wilds.haul.goods: no such crate among the items, or it has no price: " + g.Id);
                foreach (string m in g.Moves) Known(m, "folk.wilds.haul.goods: " + g.Id);
            }
            foreach (ItemDef d in cat.Items) if (d.Cargo && haul.Good(d.Id) == null) throw new DataException("items: nobody carries " + d.Id);
            foreach (RivalDef r in folk.Wilds.Veins.Rivals) Once(r.PrizeId, "folk.wilds.veins: what " + r.Person.Id + " gives away");
            Once(DisciplesRobe, "items: the robe of the house"); // handed out by the house, see World.Join
            Once(RiftCharm, "items: the gift of the rift"); // see World.TakeRiftGift
            Once(World.WardenChain, "items: what the keeper of the pier leaves"); // see World.EndHim
            JsonObject t = root.Object("theft");
            cat.Reach = t.Float("reach", 0.3f, 3); cat.TheftSight = t.Float("sight", 0, 50); cat.TheftNear = t.Float("near", 0, 10);
            t.Done();
            t = root.Object("stock");
            cat.StockItem = Known(t.String("itemId"), t.Where + ".itemId"); cat.StockSpot = t.String("spotId"); cat.StockDays = t.Int("days", 1, 1000); cat.StockMost = t.Int("most", 0, 100);
            t.Done();
            if (cat.Spot(cat.StockSpot) == null) throw new DataException("items.stock.spotId: no spot " + cat.StockSpot);
            foreach (ItemDef d in cat.Items) if ((d.Slot != null || d.Teaches != null) && !placed.Contains(d.Id)) throw new DataException("items: " + d.Id + " cannot be found anywhere");
            root.Done();
            return cat;
        }
    }

    /// <summary>One thing the player carries, and how it came to them.</summary>
    public sealed class Item
    {
        public string Id, How, FromId;
        public ItemDef Def;
        public int Day;
        /// <summary>How many turns a pill went through, 1 to 3. 0 for everything else.</summary>
        public int Turns;
    }

    /// <summary>What is left in a chest or a basket.</summary>
    public sealed class SpotState { public SpotDef Def; public int Coins; public readonly List<string> Items = new List<string>(); public bool Empty => Items.Count == 0 && Coins == 0; }

    /// <summary>Things that are owned, worn, taken and missed. What they do in a fight is read where the fight happens, through Fx.</summary>
    public sealed partial class World
    {
        public static readonly int EffectCount = Enum.GetValues(typeof(Effect)).Length, SlotCount = Enum.GetValues(typeof(GearSlot)).Length;

        /// <summary>Null in a bare fight.</summary>
        public ItemCatalog Goods { get; private set; }
        /// <summary>Everything carried, worn or not.</summary>
        public readonly List<Item> Bag = new List<Item>();
        readonly Item[] worn = new Item[SlotCount];
        readonly int[] effects = new int[EffectCount];
        public readonly List<SpotState> Spots = new List<SpotState>();
        internal readonly SortedDictionary<string, int> Owed = new SortedDictionary<string, int>(StringComparer.Ordinal);
        internal readonly SortedSet<string> Given = new SortedSet<string>(StringComparer.Ordinal);
        public static readonly string[] WaysToGet = { "own", "found", "body", "stolen", "bought", "given", "lent", "brewed", "auction", "won", "given_stage", "grown", "given_home", "fished" };
        public int Hauls { get; internal set; }
        internal int StoodDay = -1, ItemsMade;

        public Item Worn(GearSlot slot) => worn[(int)slot];
        public bool IsWorn(Item i) => i.Def.Slot is GearSlot s && worn[(int)s] == i;
        /// <summary>Whether what is in this place is seen on the body. What everybody starts with leaves the chosen clothes in sight.</summary>
        public bool ShowsGear(GearSlot slot, AppearanceRecipe a) => HasOwnLook(slot) && !(slot == GearSlot.Robe && a.CoversRobe) && !(slot == GearSlot.Head && a.HidesHead);
        public bool HasOwnLook(GearSlot slot) => Worn(slot) is Item i && !Goods.Start.Contains(i.Def.Id);
        /// <summary>The sum of one effect over everything worn. 0 without any gear.</summary>
        public int Fx(Effect e) => effects[(int)e];
        /// <summary>More than what everybody starts with.</summary>
        public bool CarriesFinds => Goods != null && Bag.Count > Goods.Start.Count;

        void SettleItems(ItemCatalog goods)
        {
            if (goods == null) return;
            Goods = goods;
            foreach (SpotDef d in goods.Spots) { var s = new SpotState { Def = d, Coins = d.Coins }; s.Items.AddRange(d.Items); Spots.Add(s); }
            foreach (string id in goods.Start) PutOn(Gain(id, "own", null));
        }

        /// <summary>Before what a save says takes its place.</summary>
        internal void ForgetItems()
        {
            Bag.Clear();
            Dropped.Clear();
            Array.Clear(worn, 0, worn.Length);
            Refresh();
        }

        internal Item Gain(string defId, string how, string from)
        {
            var i = new Item { Id = "item." + ++ItemsMade, Def = Goods.Find(defId), How = how, Turns = Goods.Find(defId).Pill ? 1 : 0, FromId = how == "stolen" ? from : HolderOf(from), Day = Day }; // robbing is a matter with a trade, giving is one with a person
            Bag.Add(i);
            return i;
        }

        void Lose(Item i)
        {
            Bag.Remove(i);
            if (IsWorn(i)) worn[(int)i.Def.Slot.Value] = null;
            if (worn[(int)GearSlot.Weapon] == null) worn[(int)GearSlot.Weapon] = Bag.Find(x => x.Def.Slot == GearSlot.Weapon);
            Refresh();
        }

#if VANDAO_DEV
        (List<Item> bag, Item[] worn) packed;
        List<string[]> lying;
        /// <summary>For the automatic runs: one of everything in the bag but crates, which no sword carries, then the bag as it was.</summary>
        public void RehearseBag(bool all)
        {
            if (all)
            {
                packed = (new List<Item>(Bag), (Item[])worn.Clone());
                lying = Spots.ConvertAll(s => s.Items.ToArray());
                foreach (ItemDef d in Goods.Items) if (!d.Cargo && !Bag.Exists(i => i.Def == d)) Gain(d.Id, "found", null);
                return;
            }
            Bag.Clear();
            Bag.AddRange(packed.bag);
            packed.worn.CopyTo(worn, 0);
            for (int i = 0; i < Spots.Count; i++) { Spots[i].Items.Clear(); Spots[i].Items.AddRange(lying[i]); } // and what was sold meanwhile was never there
            Refresh();
        }
#endif

        internal void PutOn(Item i) { worn[(int)i.Def.Slot.Value] = i; Refresh(); }

        void Refresh()
        {
            Array.Clear(effects, 0, effects.Length);
            foreach (Item i in worn) if (i != null) for (int e = 0; e < effects.Length; e++) effects[e] += i.Def.Effects[e];
            AddPill();
            AddBreath();
            PlayerHp = Math.Min(PlayerHp, MaxHp);
            QiMilli = Math.Min(QiMilli, MaxQi * 1000);
        }

        // ---- wearing and using ----

        public bool CanChangeGear => Goods != null && PlayerAlive && IsSafePoint;

        /// <summary>Whatever was in that place goes back into the bag.</summary>
        public void Wear(Item i) { if (CanChangeGear && Bag.Contains(i) && i.Def.Slot != null) PutOn(i); }

        /// <summary>A weapon is only ever changed for another one.</summary>
        public void TakeOff(GearSlot slot) { if (CanChangeGear && slot != GearSlot.Weapon) { worn[(int)slot] = null; Refresh(); } }

        public bool CanUse(Item i) => CanChangeGear && Bag.Contains(i) && !i.Def.Pill && i.Def.Heal > 0 && PlayerHp < MaxHp;
        public void Use(Item i)
        {
            if (!CanUse(i)) return;
            PlayerHp = Math.Min(MaxHp, PlayerHp + i.Def.Heal);
            Lose(i);
        }

        // ---- what gear does in a fight ----

        public int SlashWindupMs => Math.Max(0, Tuning.SlashWindupMs + Fx(Effect.SlashWindupMs));
        public int SlashRecoveryMs => Math.Max(0, Tuning.SlashRecoveryMs + Fx(Effect.SlashRecoveryMs));
        public int SlashDamage => Math.Max(0, Tuning.SlashDamage + Fx(Effect.SlashDamage));
        public float SlashArc => Math.Min(360, Tuning.SlashArc + Fx(Effect.SlashArc));
        public float SlashRange => Math.Max(0.5f, Tuning.SlashRange + Fx(Effect.SlashRangeCm) / 100f);
        public float DashDistance => Math.Max(0, Tuning.DashDistance + Fx(Effect.DashCm) / 100f) * (100 - DashLoss) / 100f;
        public int DashCooldownMs => DreamDash(Math.Max(Tuning.DashMs, Tuning.DashCooldownMs + Fx(Effect.DashCooldownMs)));
        public int SkillQi => Math.Max(0, Skill.QiCost + Fx(Effect.SkillQi));
        public float SkillRange => Math.Max(0.5f, Skill.Range + Fx(Effect.SkillRangeCm) / 100f);
        public int SkillBackDamage => Math.Max(0, Skill.DamagePerLeg + Fx(Effect.SkillBackDamage));
        /// <summary>Short of qi, a body can pay instead, if it wears what lets it.</summary>
        public bool PaysInBlood => QiMilli < SkillQi * 1000 && Fx(Effect.SkillBlood) > 0 && PlayerHp > Fx(Effect.SkillBlood);
        public bool CanPaySkill => QiMilli >= SkillQi * 1000 || PaysInBlood;
        public int PlayerTendMs => Quicker(Tuning.PlayerTendMs);
        int Quicker(int ms) => Math.Max(TickMs, ms * (100 - Math.Min(90, Fx(Effect.TendPercent))) / 100 / TickMs * TickMs);
        float DuelistSight => Tuning.DuelistSight * (100 - Math.Min(80, Fx(Effect.Unseen))) / 100;
        float AlarmRange => Search.AlarmRange * (100 - Math.Min(80, Fx(Effect.SoftStep))) / 100;

        const int RiposteMs = 2000, AfterDashMs = 600, HealEveryMs = 500;
        long riposteUntilMs = -1, dashEndedMs = -AfterDashMs - 1;
        bool wardSpent;

        void Evaded()
        {
            Emit(EventKind.PlayerEvaded, PlayerPos);
            if (Dreaming) DreamEvaded();
            OpensUp();
            GainCharge(2);
            QiMilli = Math.Min(MaxQi * 1000, QiMilli + Fx(Effect.EvadeQi) * 1000);
            if (Fx(Effect.EvadeFreesDash) > 0) DashReadyMs = TimeMs;
            if (Fx(Effect.RiposteDamage) > 0) riposteUntilMs = TimeMs + RiposteMs;
        }

        /// <summary>What this one cut is worth. An answer to a dodge is given once.</summary>
        int CutPower()
        {
            int power = SlashDamage;
            if (TimeMs <= riposteUntilMs) { power += Fx(Effect.RiposteDamage); riposteUntilMs = -1; }
            if (TimeMs - dashEndedMs <= AfterDashMs) power += Fx(Effect.AfterDashDamage);
            return power;
        }

        void CutLanded()
        {
            QiMilli = Math.Min(MaxQi * 1000, QiMilli + Fx(Effect.SlashQi) * 1000);
            GainForce(1);
        }

        int Guarded(int amount)
        {
            int kept = Math.Min(Math.Min(amount, Fx(Effect.QiGuard)), QiMilli / 1000);
            if (kept <= 0) return amount;
            QiMilli -= kept * 1000;
            return amount - kept;
        }

        /// <summary>Once a day, the blow that would have ended it does not.</summary>
        bool StandsAgain()
        {
            if (InTrial || Fx(Effect.LastStand) <= 0 || StoodDay == Day) return false;
            StoodDay = Day;
            PlayerHp = 1;
            Emit(EventKind.LastStood, PlayerPos);
            return true;
        }

        bool WardTakesBolt()
        {
            if (wardSpent || Fx(Effect.BoltWard) <= 0) return false;
            wardSpent = true;
            Emit(EventKind.WardSpent, PlayerPos);
            return true;
        }

        void TickGear()
        {
            if (Goods == null || !PlayerAlive) return;
            if (Fx(Effect.WaterQi) > 0 && (AtCoast ? Depth > 0 : !OnRiver && !InWilds && PlayerPos.Y >= Tuning.WaterEdgeY - 2)) QiMilli = Math.Min(MaxQi * 1000, QiMilli + Fx(Effect.WaterQi) * TickMs);
            if (Fx(Effect.SlowHeal) > 0 && TimeMs % HealEveryMs == 0 && IsSafePoint && PlayerHp < MaxHp * Fx(Effect.SlowHeal) / 100) PlayerHp++;
        }

        // ---- finding and taking ----

        /// <summary>Conditions the data can name. An unknown word is a mistake in the data, and a test walks all of them.</summary>
        internal bool Meets(string need, string who)
        {
            if (need == null) return true;
            int dot = need.IndexOf('.');
            string kind = dot < 0 ? need : need.Substring(0, dot), what = dot < 0 ? "" : need.Substring(dot + 1);
            switch (kind)
            {
                case "heard": return Heard.Contains(what);
                case "remembers": return Remembers(MemoriesOf(who), what);
                case "hauls": return Hauls >= int.Parse(what, System.Globalization.CultureInfo.InvariantCulture);
                case "watches": return Watches >= int.Parse(what, System.Globalization.CultureInfo.InvariantCulture);
                case "realm": return (int)Realm >= int.Parse(what, System.Globalization.CultureInfo.InvariantCulture);
                case "duelist_dead": return DuelistKilled && !DuelistBuried;
                default: throw new DataException("items: no such need " + need);
            }
        }

        public List<NpcMemory> MemoriesOf(string id) => id == FerrymanId ? FerrymanMemories : id == DuelistId ? DuelistMemories : PersonOf(id).Memories;

        public Vec2 SpotAt(SpotState s) => s.Def.Nook >= 0 ? Map(s.Def.Place).Nooks[s.Def.Nook] : s.Def.Id == ItemCatalog.Body ? DuelistPos : s.Def.Place >= Place.Plain ? WaresAt(s.Def) : s.Def.Position;
        /// <summary>Whether it can be seen at all: goods go where their owner goes.</summary>
        public bool IsHere(SpotState s) => s.Def.Place == Place && (!InLand || s.Def.OwnerId == null || IsHere(PersonOf(s.Def.OwnerId)));
        public bool IsOpen(SpotState s) => IsHere(s) && Meets(s.Def.Need, s.Def.OwnerId);

        /// <summary>The nearest thing with something left in it that a hand can reach, or null.</summary>
        public SpotState SpotInReach
        {
            get
            {
                if (Goods == null || OnRiver || !CanChangeGear) return null;
                SpotState near = null;
                float best = Goods.Reach;
                foreach (SpotState s in Spots)
                {
                    if (s.Empty || !IsOpen(s) || IsSunk(SpotAt(s))) continue;
                    float d = Vec2.Distance(PlayerPos, SpotAt(s));
                    if (d <= best) { best = d; near = s; }
                }
                return near;
            }
        }

        public Vec2 WhereIs(string id) => id == FerrymanId ? FerrymanAt : id == DuelistId ? DuelistPos : PersonOf(id).Position;
        bool InReach(SpotState s) => Goods != null && CanChangeGear && IsOpen(s) && Vec2.Distance(PlayerPos, SpotAt(s)) <= Goods.Reach;

        /// <summary>The sister sees her brother's own sabre in the hand of whoever tells her about him.</summary>
        internal void SheSeesSabre()
        {
            Remember(SisterBody.Memories, SisterId, "knows_sabre", "saw", PlayerId);
            if (Remembers(SisterBody.Memories, "lied_death")) Remember(SisterBody.Memories, SisterId, "found_out", "saw", PlayerId);
        }

        public SpotState SpotOf(string owner) => Spots.Find(s => s.Def.OwnerId == owner);

        IEnumerable<(string id, Vec2 at, Vec2 facing)> Onlookers()
        {
            if (InLand) foreach (Villager v in WildFolk) if (IsHere(v)) yield return (v.Def.Id, v.Position, v.Facing);
            if (InWilds) yield break;
            if (!OnRiver && Place != Place.Temple) yield return (FerrymanId, Tuning.FerrymanSpot, new Vec2(0, -1));
            if (AtLanding) foreach (Villager v in Villagers) yield return (v.Def.Id, v.Position, v.Facing);
            foreach (Villager v in TempleFolk) if (IsHere(v)) yield return (v.Def.Id, v.Position, v.Facing);
            if (AtLanding && Sister == SisterState.Home) yield return (SisterId, SisterBody.Position, SisterBody.Facing);
        }

        /// <summary>
        /// Who would see a hand go into something here. People look where they face, someone very close notices anyway, a column hides,
        /// and with the lamp at the landing out nobody sees far.
        /// </summary>
        public List<string> Watchers()
        {
            var list = new List<string>();
            if (Goods == null) return list;
            float far = (100 - Math.Min(80, Fx(Effect.Unseen) + Fx(Effect.SoftStep))) / 100f * (AtLanding && !LampLit ? 0.5f : 1);
            foreach (var (id, at, facing) in Onlookers())
            {
                Vec2 to = PlayerPos - at;
                bool noticed = to.Length <= Goods.TheftNear || Vec2.Dot(to.NormalizedOr(facing), facing) > 0.3f && to.Length <= Goods.TheftSight * far;
                if (noticed && LineClear(at, PlayerPos)) list.Add(id);
            }
            return list;
        }

        /// <summary>Takes one thing. Returns who saw it, when it belonged to somebody.</summary>
        public List<string> Take(SpotState s, string defId)
        {
            if (!InReach(s) || !s.Items.Contains(defId)) return new List<string>();
            List<string> saw = s.Def.OwnerId == null ? new List<string>() : Watchers();
            s.Items.Remove(defId);
            Gain(defId, s.Def.OwnerId == null ? s.Def.Id == ItemCatalog.Body ? "body" : "found" : "stolen", s.Def.OwnerId);
            if (s.Def.OwnerId != null) Robbed(s.Def.OwnerId, Worth(Goods.Find(defId)), saw);
            return saw;
        }

        public List<string> TakeCoins(SpotState s)
        {
            if (!InReach(s) || s.Coins == 0) return new List<string>();
            List<string> saw = s.Def.OwnerId == null ? new List<string>() : Watchers();
            Coins += s.Coins;
            if (s.Def.OwnerId != null) Robbed(s.Def.OwnerId, s.Coins, saw);
            s.Coins = 0;
            return saw;
        }

        // ---- theft: who knows, who only misses something, and how it is made good ----

        void Robbed(string owner, int worth, List<string> saw)
        {
            Owed.TryGetValue(owner, out int before);
            Owed[owner] = before + Math.Max(1, worth);
            RememberThief(owner);
            foreach (string id in saw) if (!Accuses(id, owner)) Note(id, "saw_theft", "saw", PlayerId, owner);
        }

        void Note(string who, string kind, string source, string subject, string about)
        {
            List<NpcMemory> m = MemoriesOf(who);
            m.Add(new NpcMemory { Id = "memory." + who + "." + (m.Count + 1), Kind = kind, Source = source, SubjectId = subject, ObjectId = about, TimeMs = TimeMs, Position = PlayerPos });
        }

        /// <summary>The latest thing this person holds true about what was taken from the owner: saw_theft, told_theft, knew_stolen, missing, or null once it was made good.</summary>
        public string TheftKnown(string who, string owner)
        {
            string state = null;
            foreach (NpcMemory m in MemoriesOf(who))
            {
                if (m.ObjectId != owner) continue;
                if (m.Kind == "made_good") state = null;
                else if (m.Kind == "saw_theft" || m.Kind == "told_theft" || m.Kind == "knew_stolen" || m.Kind == "missing" && state == null) state = m.Kind;
            }
            return state;
        }

        bool Accuses(string who, string owner) => TheftKnown(who, owner) is string s && s != "missing";
        /// <summary>They know who robbed them: no trade, no gifts, no favours until it is made good.</summary>
        public bool Shuns(string id) => Goods != null && Accuses(id, id);
        public int OwedTo(string owner) => Owed.TryGetValue(owner, out int n) ? n : 0;

        /// <summary>At the end of a day people find things gone, and those who saw something say so.</summary>
        void TalkAboutThefts()
        {
            foreach (string owner in new List<string>(Owed.Keys))
            {
                if (Accuses(owner, owner)) continue;
                bool mine = TempleFolk.Exists(v => v.Def.Id == owner);
                string teller = null;
                void Ask(string id, bool temple) { if (teller == null && id != owner && temple == mine && TheftKnown(id, owner) == "saw_theft") teller = id; }
                LandDef land = LandOf(owner);
                if (land != null) { foreach (VillagerDef v in land.People) if (!HasGone(v.Id)) Ask(v.Id, false); }
                else Ask(FerrymanId, false);
                if (land == null) foreach (Villager v in Villagers) Ask(v.Def.Id, false);
                if (land == null) foreach (Villager v in TempleFolk) Ask(v.Def.Id, v.Def.Id != StudentId);
                if (teller != null) Note(owner, "told_theft", "told." + teller, PlayerId, owner);
                else if (TheftKnown(owner, owner) == null) Note(owner, "missing", "saw", null, owner);
            }
        }

        /// <summary>Someone standing in front of their own property on another person's body knows it.</summary>
        internal bool SeesOwnThing(string id)
        {
            if (Goods == null || Accuses(id, id)) return false;
            foreach (Item i in worn)
                if (i != null && i.How == "stolen" && i.FromId == id) { Note(id, "knew_stolen", "saw", PlayerId, id); return true; }
            return false;
        }

        public bool CanGiveBack(string owner) => Free && OwedTo(owner) > 0 && Bag.Exists(i => i.How == "stolen" && i.FromId == owner);
        public bool CanPayBack(string owner) => Free && OwedTo(owner) > 0 && Coins >= OwedTo(owner);

        /// <summary>Puts back whatever is still carried. True when nothing is owed any more.</summary>
        public bool GiveBack(string owner)
        {
            if (!CanGiveBack(owner)) return false;
            foreach (Item i in Bag.FindAll(x => x.How == "stolen" && x.FromId == owner))
            {
                Lose(i);
                if (SpotOf(owner) is SpotState shelf) shelf.Items.Add(i.Def.Id);
                else if (CartHere && i.Def.Cargo && i.Def.Id == Cargo.Id) Aboard = Math.Min(Carting.Crates, Aboard + 1);
                Owed[owner] -= Math.Max(1, Worth(i.Def));
            }
            if (OwedTo(owner) > 0) return false;
            MadeGood(owner);
            return true;
        }

        public void PayBack(string owner)
        {
            if (!CanPayBack(owner)) return;
            Coins -= OwedTo(owner);
            foreach (Item i in Bag) if (i.How == "stolen" && i.FromId == owner) i.How = "bought";
            MadeGood(owner);
        }

        /// <summary>The debt is over. The memories stay, with one more on top.</summary>
        void MadeGood(string owner)
        {
            Owed.Remove(owner);
            Note(owner, "made_good", "saw", PlayerId, owner);
            void Hear(string id) { if (id != owner && TheftKnown(id, owner) != null) Note(id, "made_good", "told." + owner, PlayerId, owner); }
            Hear(FerrymanId);
            foreach (Villager v in Villagers) Hear(v.Def.Id);
            foreach (Villager v in TempleFolk) Hear(v.Def.Id);
            foreach (Villager v in WildFolk) Hear(v.Def.Id);
            Hear(SisterId);
        }

        // ---- buying and being given ----

        /// <summary>What somebody has for sale is what lies in their own basket, and that may be something the player sold them.</summary>
        public List<ItemDef> WaresOf(string id)
        {
            var list = new List<ItemDef>();
            SpotState s = Goods == null || Shuns(id) ? null : SpotOf(id);
            if (s != null && IsWithOwner(s))
                foreach (string item in s.Items) { ItemDef d = Goods.Find(item); if (!list.Contains(d)) list.Add(d); }
            return list;
        }

        /// <summary>A student who moved to the landing sells nothing from a chest across the river.</summary>
        bool IsWithOwner(SpotState s) => s.Def.Place == Place && s.Def.OwnerId != Paths?.AbbotId;

        public bool Buy(string from, ItemDef d)
        {
            int price = AskingPrice(from, d);
            if (!Free || Coins < price || !WaresOf(from).Contains(d)) return false;
            Coins -= price;
            SpotOf(from).Items.Remove(d.Id);
            Gain(d.Id, "bought", from);
            return true;
        }

        public GiftDef GiftFrom(string id) => Goods == null || !Free || Shuns(id) || IsHeir(id) ? null : Goods.Gifts.Find(g => g.FromId == id && !Given.Contains(g.ItemId) && Meets(g.Need, id));
        public void AcceptGift(GiftDef g) { if (GiftFrom(g.FromId) == g) { Given.Add(g.ItemId); Gain(g.ItemId, "given", g.FromId); } }

        void LendRobe() { if (Goods != null && !Bag.Exists(i => i.Def.Id == ItemCatalog.DisciplesRobe)) Gain(ItemCatalog.DisciplesRobe, "lent", Paths.AbbotId); }
        void ReturnRobe() { if (Bag.Find(i => i.Def.Id == ItemCatalog.DisciplesRobe) is Item robe) Lose(robe); }
        /// <summary>For somebody who joined the house in a save from before there were things.</summary>
        internal void CatchUp() { if (Disciple) LendRobe(); }

        void DaysOfGoods(int from, int to)
        {
            if (Goods == null) return;
            TalkAboutThefts();
            SpotState shelf = Spots.Find(s => s.Def.Id == Goods.StockSpot);
            for (int i = to / Goods.StockDays - from / Goods.StockDays; i > 0 && shelf.Items.FindAll(x => x == Goods.StockItem).Count < Goods.StockMost; i--) shelf.Items.Add(Goods.StockItem);
        }
    }
}
