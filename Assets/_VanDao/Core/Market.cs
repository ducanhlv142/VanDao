using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>What is worn over the face down there. Fox: sees through whoever pretends. Ogre: is feared, and not forgiven. Blank: nobody remembers it, and it costs a little more.</summary>
    public enum MarketMask { Fox, Ogre, Blank }
    /// <summary>Quiet: nothing has been called out yet. Over: the last lot is gone and it is getting light upstairs.</summary>
    public enum SalePhase { Quiet, Show, Open, Sold, Over }

    /// <summary>Somebody behind a mask. The mask is handed down, so it is there in a hundred years as well.</summary>
    public sealed class GuestDef
    {
        public string Id;
        public int Least, Most;
        /// <summary>Hot: a loud bid makes them bid louder, and being beaten follows the winner home. Bluffs: what they show is not what they want.</summary>
        public bool Hot, Bluffs;
        public readonly List<GearSlot> Likes = new List<GearSlot>();
        public bool LikesUsed;
    }

    /// <summary>Something that is only sold here. Worth is null when the thing says itself what it is worth.</summary>
    public sealed class LotDef { public string Item; public int Count = 1; public int? Worth; }
    public sealed class StoneDef { public int Cost, Strokes, Least, Most; }

    public sealed class MarketDef
    {
        public int ShowMs, CallMs, BidMs, BidMoreMs, SlowMs, SoldMs, StepPart, LeapSteps, LeapCool, LeapHot, LateCool, OgrePercent, BlankPercent, BasePercent, LimitLeast, LimitMore, LikePercent;
        public int FeePercent, BuyPercent, AwayDays, RoadDays, RoadMs, FollowPercent, PayPercent, Seats, NewLots, StoneWide, StoneHigh, StonesPerNight, StonePercent, GradeLeast, GradeMore, Practice, Debt, BookNights;
        public string PaidItem, ToldItem, SilentItem;
        public readonly List<GuestDef> Guests = new List<GuestDef>();
        /// <summary>One of a kind each, and what gets used up.</summary>
        public readonly List<LotDef> Rare = new List<LotDef>(), Common = new List<LotDef>();
        public readonly List<StoneDef> Stones = new List<StoneDef>();
        public GuestDef Guest(string id) => Guests.Find(g => g.Id == id);

        public static MarketDef Parse(JsonObject o)
        {
            var d = new MarketDef();
            JsonObject t = o.Object("numbers");
            int Ticks(string key) { int ms = t.Int(key, World.TickMs, 60000); return ms % World.TickMs == 0 ? ms : throw new DataException(t.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.ShowMs = Ticks("showMs"); d.CallMs = Ticks("callMs"); d.BidMs = Ticks("bidMs"); d.BidMoreMs = Ticks("bidMoreMs"); d.SlowMs = Ticks("slowMs"); d.SoldMs = Ticks("soldMs"); d.RoadMs = Ticks("roadMs");
            if (d.BidMs + d.BidMoreMs + d.SlowMs >= 3 * d.CallMs) throw new DataException(t.Where + ".callMs: the hammer would fall before anybody has thought about it");
            d.StepPart = t.Int("stepPart", 2, 50); d.LeapSteps = t.Int("leapSteps", 2, 10); d.LeapCool = t.Int("leapCool", 0, 50); d.LeapHot = t.Int("leapHot", 0, 50); d.LateCool = t.Int("lateCool", 0, 50);
            d.OgrePercent = t.Int("ogrePercent", 0, 50); d.BlankPercent = t.Int("blankPercent", 0, 100); d.BasePercent = t.Int("basePercent", 10, 90); d.LimitLeast = t.Int("limitLeast", 10, 200); d.LimitMore = t.Int("limitMore", 0, 200); d.LikePercent = t.Int("likePercent", 0, 200);
            d.FeePercent = t.Int("feePercent", 0, 50); d.BuyPercent = t.Int("buyPercent", 1, 100); d.AwayDays = t.Int("awayDays", 1, 100); d.RoadDays = t.Int("roadDays", 1, 100); d.FollowPercent = t.Int("followPercent", 100, 300); d.PayPercent = t.Int("payPercent", 1, 200);
            d.Seats = t.Int("seats", 1, World.MarketSeats.Length); d.NewLots = t.Int("newLots", 1, 3);
            d.StoneWide = t.Int("stoneWide", 4, 9); d.StoneHigh = t.Int("stoneHigh", 3, 6); d.StonesPerNight = t.Int("stonesPerNight", 1, 9); d.StonePercent = t.Int("stonePercent", 100, 1000); d.GradeLeast = t.Int("gradeLeast", 10, 200); d.GradeMore = t.Int("gradeMore", 0, 200); d.Practice = t.Int("practice", 0, 100);
            d.Debt = t.Int("debt", 1, 1000); d.BookNights = t.Int("bookNights", 0, 20);
            d.PaidItem = t.String("paidItem"); d.ToldItem = t.String("toldItem"); d.SilentItem = t.String("silentItem");
            t.Done();
            foreach (object raw in o.List("guests"))
            {
                var p = new JsonObject(raw, o.Where + ".guests[" + d.Guests.Count + "]");
                var g = new GuestDef { Id = p.String("id"), Least = p.Int("least", 1, 1000), Hot = p.Bool("hot"), Bluffs = p.Bool("bluffs") };
                g.Most = p.Int("most", g.Least, 1000);
                if (d.Guest(g.Id) != null) throw new DataException(p.Where + ".id: two under one mask: " + g.Id);
                foreach (object like in p.List("likes")) if (like as string == "used") g.LikesUsed = true; else g.Likes.Add(like is string s && Enum.TryParse(s, out GearSlot slot) && slot.ToString() == s ? slot : throw new DataException(p.Where + ".likes: nobody can want " + like));
                p.Done();
                d.Guests.Add(g);
            }
            if (d.Guests.Count < d.Seats) throw new DataException(o.Where + ".guests: not enough to fill the seats");
            void Lots(string key, List<LotDef> into)
            {
                foreach (object raw in o.List(key))
                {
                    var p = new JsonObject(raw, o.Where + "." + key + "[" + into.Count + "]");
                    var l = new LotDef { Item = p.String("item") };
                    if (p.Has("count")) l.Count = p.Int("count", 1, 20);
                    if (p.Has("worth")) l.Worth = p.Int("worth", 1, 1000);
                    if (into.Exists(x => x.Item == l.Item)) throw new DataException(p.Where + ".item: twice: " + l.Item);
                    p.Done();
                    into.Add(l);
                }
                if (into.Count < 3) throw new DataException(o.Where + "." + key + ": too few for a night");
            }
            Lots("rare", d.Rare);
            Lots("common", d.Common);
            foreach (object raw in o.List("stones"))
            {
                var p = new JsonObject(raw, o.Where + ".stones[" + d.Stones.Count + "]");
                var s = new StoneDef { Cost = p.Int("cost", 1, 1000), Strokes = p.Int("strokes", 1, d.StoneWide * d.StoneHigh), Least = p.Int("least", 1, d.StoneWide * d.StoneHigh / 3) };
                s.Most = p.Int("most", s.Least, d.StoneWide * d.StoneHigh / 3);
                p.Done();
                d.Stones.Add(s);
            }
            if (d.Stones.Count == 0 || d.Stones.Count > 4) throw new DataException(o.Where + ".stones: one to four lie on the bench");
            o.Done();
            return d;
        }
    }

    /// <summary>A raw stone with one lump of jade in it. A chipped cell shows how many of the eight around it are jade, by the colour of its dust. Jade that is struck is lost.</summary>
    public sealed class StoneCut
    {
        public readonly StoneDef Def;
        public readonly int Wide, High, Grade;
        readonly bool[] jade, open, marked;
        public int Strokes { get; private set; }
        public int Broken { get; private set; }
        public bool Sawn { get; private set; }
        /// <summary>What the cutter pays, once it is sawn.</summary>
        public int Coins { get; private set; }
        public int Size { get; }

        public StoneCut(MarketDef d, StoneDef def, StableRandom r)
        {
            Def = def; Wide = d.StoneWide; High = d.StoneHigh; Strokes = def.Strokes;
            jade = new bool[Wide * High]; open = new bool[jade.Length]; marked = new bool[jade.Length];
            Size = def.Least + r.Next(def.Most - def.Least + 1);
            Grade = d.GradeLeast + r.Next(d.GradeMore + 1);
            var lump = new List<int> { 1 + r.Next(Wide - 2) + Wide * (r.Next(High - 2) + 1) };
            jade[lump[0]] = true;
            while (lump.Count < Size)
            {
                int from = lump[r.Next(lump.Count)], x = from % Wide, y = from / Wide, way = r.Next(4);
                x += way == 0 ? 1 : way == 1 ? -1 : 0; y += way == 2 ? 1 : way == 3 ? -1 : 0;
                if (x < 0 || y < 0 || x >= Wide || y >= High || jade[y * Wide + x]) continue;
                jade[y * Wide + x] = true;
                lump.Add(y * Wide + x);
            }
            // The one who sells it has opened a little window, where there is something to see.
            var windows = new List<int>();
            for (int i = 0; i < jade.Length; i++) if (!jade[i] && Around(i) > 0) windows.Add(i);
            open[windows[r.Next(windows.Count)]] = true;
        }

        public int Cells => jade.Length;
        public bool IsOpen(int i) => open[i];
        public bool IsMarked(int i) => marked[i];
        /// <summary>Only for whoever may see it: the cell is open, or everything is.</summary>
        public bool ShowsJade(int i) => (open[i] || Sawn) && jade[i];
        /// <summary>For tests and simulated hands.</summary>
        public bool IsJade(int i) => jade[i];
        public int Marks { get { int n = 0; foreach (bool m in marked) if (m) n++; return n; } }
        public int Around(int i)
        {
            int n = 0, x = i % Wide, y = i / Wide;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                if ((dx != 0 || dy != 0) && x + dx >= 0 && x + dx < Wide && y + dy >= 0 && y + dy < High && jade[(y + dy) * Wide + x + dx]) n++;
            return n;
        }

        /// <summary>True when there was jade under the chisel.</summary>
        public bool Chip(int i)
        {
            if (Sawn || Strokes <= 0 || i < 0 || i >= Cells || open[i] || marked[i]) return false;
            Strokes--;
            open[i] = true;
            if (jade[i]) Broken++;
            return jade[i];
        }
        public void Mark(int i) { if (!Sawn && i >= 0 && i < Cells && !open[i]) marked[i] = !marked[i]; }

        /// <summary>Right marks bring what they hold, wrong ones waste half as much.</summary>
        public int Right { get { int n = 0; for (int i = 0; i < Cells; i++) if (marked[i] && jade[i]) n++; return n; } }
        public int Wrong => Marks - Right;
        internal void Saw(int percent)
        {
            Sawn = true;
            Coins = Math.Max(0, (2 * Right - Wrong) * Def.Cost * percent / 100 * Grade / 100 / (2 * Size));
        }
        public bool Clean => Sawn && Broken == 0 && Wrong == 0 && Right == Size;
    }

    public sealed class MarketLot
    {
        public ItemDef Def;
        public int Count = 1, Worth, Base;
        /// <summary>The player's own, put up for sale. Null for everything else.</summary>
        public Item Mine;
        /// <summary>Null while it is not over: "player", a guest, or "none".</summary>
        public string Winner;
        public int Price;
    }

    public sealed class MarketGuest
    {
        public GuestDef Def;
        public int Purse, Limit;
        public Vec2 Seat;
        public long BidMs = -100000;
    }

    /// <summary>One night down there. Never saved: whoever has gone down has gone down.</summary>
    public sealed class MarketNight
    {
        public MarketMask Mask;
        public readonly List<MarketLot> Lots = new List<MarketLot>();
        public readonly List<MarketGuest> Guests = new List<MarketGuest>();
        public SalePhase Phase;
        public long PhaseMs, LastBidMs;
        public int At = -1, Price, Calls, Bids;
        /// <summary>Null as long as nobody has bid.</summary>
        public string Leader;
        public MarketLot Lot => At >= 0 && At < Lots.Count ? Lots[At] : null;
        public MarketGuest Guest(string id) => Guests.Find(g => g.Def.Id == id);
        public StoneCut Stone;
        /// <summary>Who went after the winner, or whom the winner has to look out for, once everybody is upstairs.</summary>
        internal string nextId, against;
        internal long nextMs;
        internal StableRandom dice;
    }

    /// <summary>Something that did not end when the lights went out: a beaten bidder waits for the player, or the player goes after a winner.</summary>
    public sealed class MarketTail { public string Guest, Item; public int Price, Day; public bool Mine; }

    /// <summary>What was sold to somebody else, and the day it is sold again.</summary>
    public sealed class MarketAway { public string Guest; public int Day; }

    /// <summary>The market under the cellar: an auction that runs on while one hesitates, stones to be cut, and a counter where nobody asks.</summary>
    public sealed partial class World
    {
        public const string MarketStory = "market", MaskFoe = "road.mask";
        public static readonly Vec2 MarketDoor = new Vec2(2.2f, 0.9f), BellAt = new Vec2(9, 6.9f), LotAt = new Vec2(9, 5.75f), GoodsAt = new Vec2(3.1f, 5.9f), CutterAt = new Vec2(15.1f, 5.7f), BoxAt = new Vec2(12.1f, 7.0f);
        public static readonly Vec2[] MarketSeats = { new Vec2(5.0f, 3.9f), new Vec2(6.9f, 3.1f), new Vec2(9.0f, 2.8f), new Vec2(11.1f, 3.1f), new Vec2(13.0f, 3.9f) };

        public MarketDef Market => Wilds?.Market;
        public MarketNight Night { get; private set; }
        public bool AtMarket => Place == Place.Market;
        /// <summary>Nights on which the player stayed until the last lot.</summary>
        public int MarketNights { get; internal set; }
        /// <summary>What still has to be paid for blood on the stairs before the door opens again.</summary>
        public int MarketHush { get; internal set; }
        internal int StoneDay = -1, StonesCut;
        /// <summary>What the player has bought or taken for good, so that it is not called out twice.</summary>
        public readonly SortedSet<string> MarketGot = new SortedSet<string>(StringComparer.Ordinal);
        public readonly SortedDictionary<string, MarketAway> MarketGone = new SortedDictionary<string, MarketAway>(StringComparer.Ordinal);
        public MarketTail Tail { get; internal set; }
        int tailMs;

        void ResetMarket() { Night = null; MarketNights = MarketHush = StonesCut = 0; StoneDay = -1; MarketGot.Clear(); MarketGone.Clear(); Tail = null; tailMs = 0; }

        // ---- down and up again ----

        public bool CanGoDown => Market != null && Goods != null && InTown && Free && Hour == TownHour.Night && Vec2.Distance(PlayerPos, LandMap.Ground.Points[TownDef.Cellar]) <= Town.Porch;
        public bool CanPayHush => MarketHush > 0 && Coins >= MarketHush;
        public void PayHush() { if (!CanPayHush) return; Coins -= MarketHush; MarketHush = 0; }

        public void GoDown(MarketMask mask)
        {
            if (!CanGoDown || MarketHush > 0) return;
            Descend(mask);
        }

        void Descend(MarketMask mask)
        {
            var n = new MarketNight { Mask = mask, dice = new StableRandom(Seed, "market", "night." + Day) };
            DealLots(n);
            StableRandom r = n.dice;
            var all = new List<GuestDef>(Market.Guests);
            for (int i = 0; i < Market.Seats; i++)
            {
                GuestDef g = all[r.Next(all.Count)];
                all.Remove(g);
                n.Guests.Add(new MarketGuest { Def = g, Seat = MarketSeats[i], Purse = g.Least + r.Next(g.Most - g.Least + 1) });
            }
            maps[Place.Market] = DrawMarket();
            ComeTo(Place.Market);
            Night = n;
            PlayerPos = MarketDoor;
            PlayerFacing = new Vec2(0, 1);
            Heard.Add("seen.market");
            Emit(EventKind.MarketEntered, PlayerPos, 0, mask.ToString().ToLowerInvariant());
        }

        /// <summary>For automatic runs and tests.</summary>
        public void RehearseCoins(int coins) => Coins = coins;
        public void RehearseMarket(MarketMask mask) { if (InTown && Market != null) Descend(mask); }

        WildMap DrawMarket()
        {
            var m = new WildMap();
            m.Gates[Place.Town] = MarketDoor;
            m.Points["goods"] = GoodsAt + new Vec2(0, -0.9f);
            m.Points["stone"] = CutterAt + new Vec2(0, -0.9f);
            m.Points["bell"] = LotAt + new Vec2(0, -0.85f);
            m.Points["box"] = BoxAt + new Vec2(0, -0.8f);
            void Block(Vec2 at, float radius) => m.Solid.Add(new Column { Position = at, Radius = radius });
            Block(GoodsAt + new Vec2(-0.6f, 0), 0.5f); Block(GoodsAt + new Vec2(0.6f, 0), 0.5f);
            Block(CutterAt + new Vec2(-0.6f, 0), 0.5f); Block(CutterAt + new Vec2(0.6f, 0), 0.5f);
            Block(LotAt, 0.45f); Block(BoxAt, 0.4f);
            foreach (float x in new[] { 7.2f, 8.1f, 9.9f, 10.8f }) Block(new Vec2(x, 6.7f), 0.5f); // the edge of the stage
            return m;
        }

        /// <summary>Upstairs it is still night, or the night has been spent down here.</summary>
        public void GoUp()
        {
            if (!AtMarket || SaleOn) return;
            bool dawn = Night.Phase == SalePhase.Over;
            ComeTo(Place.Town);
            maps.Remove(Place.Market);
            Night = null;
            Vec2 at = LandMap.Ground.Points[TownDef.Cellar];
            PlayerPos = Resolve(at + new Vec2(0, -0.3f), Tuning.PlayerRadius);
            PlayerFacing = new Vec2(0, -1);
            if (dawn) { MarketNights++; PassDays(1); TownMs = 0; }
            Emit(EventKind.MarketLeft, PlayerPos, 0, dawn ? "dawn" : "night");
        }

        // ---- what a hand reaches ----

        public bool SaleOn => Night != null && Night.Phase != SalePhase.Quiet && Night.Phase != SalePhase.Over;
        /// <summary>"door", "goods", "stone", "bell", "box", "guest.fox", or null.</summary>
        public string MarketThing
        {
            get
            {
                if (!AtMarket || SaleOn || Action != PlayerAction.None) return null;
                string near = null;
                float best = 1.15f;
                void Try(string id, Vec2 at, float more = 0) { float d = Vec2.Distance(PlayerPos, at) - more; if (d <= best) { best = d; near = id; } }
                Try("door", MarketDoor);
                foreach (var p in Map(Place).Points) Try(p.Key, p.Value, 0.2f);
                foreach (MarketGuest g in Night.Guests) Try("guest." + g.Def.Id, g.Seat);
                return near;
            }
        }

        // ---- the lots ----

        int LotWorth(LotDef l) => l.Worth ?? Worth(Goods.Find(l.Item)) * l.Count;
        MarketLot LotOf(ItemDef d, int count, int worth) => new MarketLot { Def = d, Count = count, Worth = worth, Base = Math.Max(1, worth * Market.BasePercent / 100) };

        /// <summary>The things that were never here before come first, then what others have bought and brought back.</summary>
        void DealLots(MarketNight n)
        {
            StableRandom r = new StableRandom(Seed, "market", "lots." + Day);
            var rare = new List<string>();
            foreach (LotDef l in Market.Rare) if (!MarketGot.Contains(l.Item) && !MarketGone.ContainsKey(l.Item)) rare.Add(l.Item);
            foreach (var kv in MarketGone) if (kv.Value.Day <= Day && !(Tail != null && Tail.Item == kv.Key)) rare.Add(kv.Key);
            var common = new List<LotDef>(Market.Common);
            for (int i = 0; i < 3; i++)
                if (i < Market.NewLots && rare.Count > 0)
                {
                    string id = rare[r.Next(rare.Count)];
                    rare.Remove(id);
                    n.Lots.Add(LotOf(Goods.Find(id), 1, LotWorth(Market.Rare.Find(l => l.Item == id) ?? new LotDef { Item = id })));
                }
                else
                {
                    LotDef l = common[r.Next(common.Count)];
                    common.Remove(l);
                    n.Lots.Insert(0, LotOf(Goods.Find(l.Item), l.Count, LotWorth(l))); // the small things warm the hands
                }
        }

        /// <summary>Why a thing cannot be left at the counter, or null: last, lent or thing.</summary>
        public string WhyNotOffer(Item i) => i.Def.Slot == null && i.Def.Teaches == null || IsWorn(i) ? "thing" : WhyKept(i);
        public int CounterPays(Item i) => Math.Max(1, Worth(i.Def) * Market.BuyPercent / 100);
        bool AtCounter => AtMarket && Night.Phase == SalePhase.Quiet;
        public bool CanPutUp => AtCounter && !Night.Lots.Exists(l => l.Mine != null);
        public bool SellQuietly(Item i)
        {
            if (!AtMarket || SaleOn || !Bag.Contains(i) || WhyNotOffer(i) != null) return false;
            Coins += CounterPays(i);
            Lose(i);
            MarketGot.Remove(i.Def.Id);
            MarketGone[i.Def.Id] = new MarketAway { Guest = null, Day = Day + Market.AwayDays };
            return true;
        }
        /// <summary>It is called out last, when everybody knows what is left in their purse.</summary>
        public bool PutUp(Item i)
        {
            if (!CanPutUp || !Bag.Contains(i) || WhyNotOffer(i) != null) return false;
            MarketLot l = LotOf(i.Def, 1, Worth(i.Def));
            l.Mine = i;
            Night.Lots.Add(l);
            Lose(i);
            return true;
        }

        // ---- the sale ----

        public int StepNow => Math.Max(1, Night.Price / Market.StepPart);
        public int NextPrice(bool leap = false) => Night.Leader == null ? Night.Lot.Base + (leap ? Market.LeapSteps * Math.Max(1, Night.Lot.Base / Market.StepPart) : 0) : Night.Price + StepNow * (leap ? Market.LeapSteps : 1);
        /// <summary>A face nobody remembers pays a little more. One's own thing costs only the fee.</summary>
        public int CostOf(int price) => Night.Lot.Mine != null ? Fee(price) : Night.Mask == MarketMask.Blank ? price + (price * Market.BlankPercent + 99) / 100 : price;
        int Fee(int price) => (price * Market.FeePercent + 99) / 100;
        public bool CanBid(bool leap) => Night?.Phase == SalePhase.Open && Night.Leader != PlayerId && Coins >= CostOf(NextPrice(leap));

        public void BeginSale()
        {
            if (!AtMarket || Night.Phase != SalePhase.Quiet) return;
            Emit(EventKind.MarketBegan, BellAt);
            NextLot();
        }

        void SetSale(SalePhase p) { Night.Phase = p; Night.PhaseMs = TimeMs; }

        void NextLot()
        {
            MarketNight n = Night;
            n.At++;
            n.Price = n.Calls = n.Bids = 0;
            n.Leader = n.nextId = null;
            if (n.At >= n.Lots.Count) { SetSale(SalePhase.Over); Emit(EventKind.MarketEnded, BellAt); return; }
            foreach (MarketGuest g in n.Guests)
            {
                bool likes = n.Lot.Def.Slot is GearSlot s ? g.Def.Likes.Contains(s) : g.Def.LikesUsed;
                int percent = Market.LimitLeast + n.dice.Next(Market.LimitMore + 1) + (likes ? Market.LikePercent : 0);
                if (n.Mask == MarketMask.Ogre) percent = percent * (100 - Market.OgrePercent) / 100;
                g.Limit = Math.Min(g.Purse, n.Lot.Worth * percent / 100);
            }
            SetSale(SalePhase.Show);
            Emit(EventKind.MarketLot, LotAt, n.At, n.Lot.Def.Id);
        }

        /// <summary>0: leans back, 1: leans in, 2: has a hand on the purse. What is shown, unless the player looks through a fox.</summary>
        public int SignOf(MarketGuest g)
        {
            int next = NextPrice(), real = g.Limit < next && Night.Leader != g.Def.Id ? 0 : g.Limit * 2 >= next * 3 ? 2 : 1;
            return !g.Def.Bluffs || Night.Mask == MarketMask.Fox ? real : 2 - real;
        }

        void PlanBid()
        {
            MarketNight n = Night;
            n.nextId = null;
            int price = NextPrice();
            List<MarketGuest> able = n.Guests.FindAll(g => g.Def.Id != n.Leader && g.Limit >= price);
            if (able.Count == 0) return;
            MarketGuest who = able[n.dice.Next(able.Count)];
            n.nextId = who.Def.Id;
            bool close = price * 5 > who.Limit * 4; // near the end of the purse one thinks twice
            n.nextMs = TimeMs + Market.BidMs + n.dice.Next(Market.BidMoreMs / TickMs + 1) * TickMs + (close ? Market.SlowMs : 0);
        }

        void Offer(string who, int price)
        {
            MarketNight n = Night;
            n.Price = price;
            n.Leader = who;
            n.Calls = 0;
            n.Bids++;
            n.LastBidMs = TimeMs;
            MarketGuest g = n.Guest(who);
            if (g != null) g.BidMs = TimeMs;
            Emit(EventKind.MarketBid, g?.Seat ?? PlayerPos, price, who);
            PlanBid();
        }

        /// <summary>A leap cools the cool and heats the hot. A bid just before the hammer makes the cool ones doubt.</summary>
        public void Bid(bool leap)
        {
            if (!CanBid(leap)) return;
            MarketNight n = Night;
            int price = NextPrice(leap);
            foreach (MarketGuest g in n.Guests)
            {
                int by = (leap ? g.Def.Hot ? Market.LeapHot : -Market.LeapCool : 0) + (n.Calls == 2 && !g.Def.Hot ? -Market.LateCool : 0);
                g.Limit = Math.Min(g.Purse, g.Limit * (100 + by) / 100);
            }
            Offer(PlayerId, price);
        }

        void TickMarket()
        {
            if (Night != null && AtMarket) RunSale();
            TickTail();
        }

        void RunSale()
        {
            MarketNight n = Night;
            long gone = TimeMs - n.PhaseMs;
            if (n.Phase == SalePhase.Show && gone >= Market.ShowMs) { SetSale(SalePhase.Open); n.LastBidMs = TimeMs; PlanBid(); }
            else if (n.Phase == SalePhase.Sold && gone >= Market.SoldMs) NextLot();
            else if (n.Phase == SalePhase.Open)
            {
                if (n.nextId != null && TimeMs >= n.nextMs) { MarketGuest g = n.Guest(n.nextId); int price = NextPrice(); if (g.Limit >= price) { Offer(g.Def.Id, price); return; } PlanBid(); }
                int calls = (int)((TimeMs - n.LastBidMs) / Market.CallMs);
                if (calls <= n.Calls) return;
                n.Calls = calls;
                if (calls >= 3) Hammer(); else Emit(EventKind.MarketCall, BellAt, calls);
            }
        }

        void Hammer()
        {
            MarketNight n = Night;
            MarketLot l = n.Lot;
            l.Winner = n.Leader ?? "none";
            l.Price = n.Price;
            bool gear = l.Def.Slot != null || l.Def.Teaches != null;
            MarketGuest g = n.Guest(n.Leader);
            if (g != null) g.Purse -= n.Price;
            if (l.Mine != null)
            {
                if (g == null) { if (n.Leader != null) Coins -= Fee(n.Price); Bag.Add(l.Mine); }
                else { Coins += n.Price - Fee(n.Price); MarketGot.Remove(l.Def.Id); MarketGone[l.Def.Id] = new MarketAway { Guest = g.Def.Id, Day = Day + Market.AwayDays }; }
            }
            else if (n.Leader == PlayerId)
            {
                Coins -= CostOf(n.Price);
                for (int i = 0; i < l.Count; i++) Gain(l.Def.Id, "auction", null);
                if (gear) { MarketGot.Add(l.Def.Id); MarketGone.Remove(l.Def.Id); Resent(l); }
            }
            else if (g != null && gear) MarketGone[l.Def.Id] = new MarketAway { Guest = g.Def.Id, Day = Day + Market.AwayDays };
            SetSale(SalePhase.Sold);
            Emit(EventKind.MarketSold, LotAt, n.Price, l.Winner);
        }

        /// <summary>Whoever wanted it most does not always take it well. Nobody waits for a face they cannot remember.</summary>
        void Resent(MarketLot l)
        {
            MarketNight n = Night;
            if (n.Mask == MarketMask.Blank || Tail != null) return;
            MarketGuest sore = null;
            foreach (MarketGuest g in n.Guests) if (g.BidMs >= n.PhaseMs && (g.Def.Hot || n.Mask == MarketMask.Ogre) && (sore == null || g.BidMs > sore.BidMs)) sore = g;
            if (sore != null) Tail = new MarketTail { Guest = sore.Def.Id, Item = l.Def.Id, Price = n.Price, Day = Day + 1 };
        }

        // ---- afterwards, on the road ----

        /// <summary>The lots somebody else carried off tonight, as long as nobody is waiting for the player.</summary>
        public List<MarketLot> Followable => Night == null || Night.Phase != SalePhase.Over || Tail != null ? new List<MarketLot>() : Night.Lots.FindAll(l => l.Mine == null && l.Winner != PlayerId && l.Winner != "none" && (l.Def.Slot != null || l.Def.Teaches != null));
        public void Follow(MarketLot l) { if (Followable.Contains(l)) Tail = new MarketTail { Guest = l.Winner, Item = l.Def.Id, Price = l.Price, Day = Day + 1, Mine = true }; }

        void TickTail()
        {
            if (Tail == null || Market == null || Road != null) return;
            if (Day > Tail.Day + Market.RoadDays || !Tail.Mine && !Bag.Exists(i => i.Def.Id == Tail.Item)) { Tail = null; return; }
            if (!Wayfarers || Day < Tail.Day || Karma == null || !RoadQuiet || !PlayerMoving || (tailMs += TickMs) < Market.RoadMs) return;
            tailMs -= 1500; // no room here, a little further on
            if (RoadSpot(new StableRandom(Seed, "market", "road." + TimeMs)) is Vec2 at) MeetTail(at);
        }

        void MeetTail(Vec2 at)
        {
            tailMs = 0;
            RoadStory s = TailStory();
            Meet(s, s.Acts[0], at);
        }
        public void RehearseTail(MarketTail t, Vec2 at) { Tail = t; Road = null; MeetTail(at); }

        RoadStory TailStory()
        {
            var s = new RoadStory { Id = MarketStory, Repeats = true };
            var a = new RoadAct { Id = Tail.Mine ? "winner" : "beaten" };
            a.Text = "road.market." + a.Id;
            a.People.Add(new RoadPersonDef { Look = "road.g_" + Tail.Guest, Pose = "stand" });
            s.Acts.Add(a);
            s.First = a.Id;
            RoadOption Say(string id, RoadEnd good, int coins = 0) { var o = new RoadOption { Id = id, Text = a.Text + ".do_" + id, Good = good, NeedsCoins = coins }; good.Text = a.Text + "." + id; a.Options.Add(o); return o; }
            if (Tail.Mine)
            {
                int price = Math.Max(1, Tail.Price * Market.FollowPercent / 100);
                Say("buy", new RoadEnd { Coins = -price, Item = Tail.Item }, price);
                RoadOption f = Say("fight", new RoadEnd { Item = Tail.Item });
                f.Play = RoadPlay.Duel; f.Foe = MaskFoe; f.Good.Text += ".good"; f.Poor = new RoadEnd { Text = a.Text + ".fight.poor" };
                Say("leave", new RoadEnd());
            }
            else
            {
                int price = Math.Max(1, Tail.Price * Market.PayPercent / 100);
                Say("give", new RoadEnd { Takes = Tail.Item });
                Say("pay", new RoadEnd { Coins = -price }, price);
                RoadOption f = Say("fight", new RoadEnd());
                f.Play = RoadPlay.Duel; f.Foe = MaskFoe; f.Good.Text += ".good"; f.Poor = new RoadEnd { Text = a.Text + ".fight.poor", Takes = Tail.Item };
            }
            return s;
        }

        void TailEnds(RoadEnd e)
        {
            MarketTail t = Tail;
            Tail = null;
            if (t == null) return;
            if (e.Item == t.Item)
            {
                MarketGot.Add(t.Item);
                MarketGone.Remove(t.Item);
                if (e.Coins == 0) MarketHush = Math.Max(MarketHush, t.Price); // the house keeps its own peace, and has it paid
            }
            if (e.Takes == t.Item) { MarketGot.Remove(t.Item); MarketGone[t.Item] = new MarketAway { Guest = t.Guest, Day = Day + Market.AwayDays }; }
        }

        // ---- stones ----

        public int StonesLeft => Market.StonesPerNight - (StoneDay == Day ? StonesCut : 0);
        public bool CanBuyStone(StoneDef s) => AtMarket && !SaleOn && (Night.Stone == null || Night.Stone.Sawn) && StonesLeft > 0 && Coins >= s.Cost;
        public void BuyStone(StoneDef s)
        {
            if (!CanBuyStone(s)) return;
            if (StoneDay != Day) { StoneDay = Day; StonesCut = 0; }
            Coins -= s.Cost;
            Night.Stone = new StoneCut(Market, s, new StableRandom(Seed, "market", "stone." + Day + "." + StonesCut + "." + s.Cost));
            StonesCut++;
        }
        public void ChipStone(int cell) { if (Night?.Stone is StoneCut s && !s.IsOpen(cell) && !s.IsMarked(cell) && s.Strokes > 0 && !s.Sawn) { bool jade = s.Chip(cell); Emit(EventKind.StoneChipped, CutterAt, s.Strokes, jade ? "jade" : "stone"); } }
        public void MarkStone(int cell) { if (Night?.Stone is StoneCut s) s.Mark(cell); }
        public void SawStone()
        {
            if (!(Night?.Stone is StoneCut s) || s.Sawn) return;
            s.Saw(Market.StonePercent);
            Coins += s.Coins;
            if (s.Clean && CanGrow) Grow("deed", Market.Practice * 1000);
            Emit(EventKind.StoneSawn, CutterAt, s.Coins, s.Clean ? "clean" : s.Right > 0 ? "jade" : "dust");
        }

        // ---- the box that is never called out ----

        public string FenceId => WildFolk.Find(v => v.Def.Trade == "fence")?.Def.Id;
        /// <summary>She is not there any more, and somebody else sits on her mat.</summary>
        public bool FenceIsOther => FenceId is string id && (IsHeir(id) || HasGone(id));
        public string BoxEnd => Heard.Contains("box_end.paid") ? "paid" : Heard.Contains("box_end.told") ? "told" : Heard.Contains("box_end.silent") ? "silent" : null;
        public bool CanReadBook => MarketNights >= Market.BookNights;
        public bool CanAskOfTally => Market != null && Heard.Contains("box.seen") && Heard.Contains("box.book") && !Heard.Contains("box.fence") && BoxEnd == null;
        public bool KnowsBuyer => Heard.Contains("box.fence");
        public bool CanPayBox => KnowsBuyer && BoxEnd == null && Coins >= (FenceIsOther ? 0 : Market.Debt);
        public void EndBox(string how)
        {
            if (!KnowsBuyer || BoxEnd != null || !AtMarket) return;
            if (how == "paid") { if (!CanPayBox) return; if (!FenceIsOther) Coins -= Market.Debt; }
            Heard.Add("box_end." + how);
            Gain(how == "paid" ? Market.PaidItem : how == "told" ? Market.ToldItem : Market.SilentItem, "given", null);
        }
    }
}
