using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    /// <summary>One thing that is carried from one land to another, who loads it, who waits for it, and whose shelf gets dear without it.</summary>
    public sealed class GoodDef
    {
        public string Id, Seller, Buyer;
        public Place From, To;
        public int Buy, Sell;
        /// <summary>What the one who waits sells dearer or cheaper.</summary>
        public readonly List<string> Moves = new List<string>();
    }

    /// <summary>The cart between the three wide lands, and what its goods are worth.</summary>
    public sealed class HaulDef
    {
        public readonly List<GoodDef> Goods = new List<GoodDef>();
        public int EveryDays, UseDays, Crates, StockMost, StockMiddle, ScarcePercent, PlentyPercent, WaitMs, StandMs, CarryMost, LoadPercent, Pay, FenceCoins, ReportCoins, ShareCrates;
        public float Speed, NearAt, FarAt, FindAt, RunnerSpeed, RunnerGone, TrailAt;
        public GoodDef Good(string id) => Goods.Find(g => g.Id == id);

        public static HaulDef Parse(JsonObject o, List<VillagerDef> wild, Func<string, bool> livesElsewhere)
        {
            var d = new HaulDef();
            foreach (object raw in o.List("goods"))
            {
                var p = new JsonObject(raw, o.Where + ".goods[" + d.Goods.Count + "]");
                Place End(string key) { string s = p.String(key); return s == "Landing" ? Place.Landing : s == "Coast" ? Place.Coast : s == "Town" ? Place.Town : throw new DataException(p.Where + "." + key + ": no road for carts to " + s); }
                string Trade(string key) { string s = p.String(key); return wild.Exists(v => v.Trade == s) || livesElsewhere(s) ? s : throw new DataException(p.Where + "." + key + ": nobody is the " + s); }
                var g = new GoodDef { Id = p.String("id"), From = End("from"), To = End("to"), Seller = Trade("seller"), Buyer = Trade("buyer"), Buy = p.Int("buy", 1, 1000), Sell = p.Int("sell", 1, 1000) };
                if (d.Good(g.Id) != null) throw new DataException(p.Where + ".id: duplicate " + g.Id);
                if (g.From == g.To) throw new DataException(p.Where + ".to: it is there already");
                foreach (object m in p.List("moves")) g.Moves.Add(m as string ?? throw new DataException(p.Where + ".moves: must hold text"));
                p.Done();
                d.Goods.Add(g);
            }
            if (d.Goods.Count == 0) throw new DataException(o.Where + ".goods: nothing to carry");
            JsonObject n = o.Object("numbers");
            int N(string key, int min, int max) => n.Int(key, min, max);
            int Ticks(string key) { int ms = n.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(n.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.EveryDays = N("everyDays", 1, 100); d.UseDays = N("useDays", 1, 100); d.Crates = N("crates", 2, 9); d.StockMost = N("stockMost", 1, 100); d.StockMiddle = N("stockMiddle", 1, d.StockMost);
            d.ScarcePercent = N("scarcePercent", 0, 100); d.PlentyPercent = N("plentyPercent", 0, 90 / Math.Max(1, d.StockMost - d.StockMiddle)); d.WaitMs = Ticks("waitMs"); d.StandMs = Ticks("standMs");
            d.CarryMost = N("carryMost", 1, 5); d.LoadPercent = N("loadPercent", 0, 90 / d.CarryMost); d.Pay = N("pay", 0, 1000); d.FenceCoins = N("fenceCoins", 1, 1000); d.ReportCoins = N("reportCoins", 0, 1000); d.ShareCrates = N("shareCrates", 1, 9);
            d.Speed = n.Float("speed", 0.2f, 6); d.NearAt = n.Float("nearAt", 3, 60); d.FarAt = n.Float("farAt", d.NearAt, 100); d.FindAt = n.Float("findAt", 1, 20);
            d.RunnerSpeed = n.Float("runnerSpeed", 0.5f, 10); d.RunnerGone = n.Float("runnerGone", 3, 40); d.TrailAt = n.Float("trailAt", 1, 20);
            n.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>Done: nothing on the road. Waiting: at the gate it starts from. Raided: somebody is at it right now. Standing: getting its breath back.</summary>
    public enum CartPhase { Done, Waiting, Rolling, Raided, Standing }

    /// <summary>Somebody who comes for a crate and not for a fight.</summary>
    public sealed class Runner
    {
        public Vec2 Position, Facing, From;
        /// <summary>Which of the looks they have. They are always the same few people.</summary>
        public int Who;
        public bool Leaving, Carries, Gone;
        internal int AgeMs;
    }

    /// <summary>A cart that really crosses the plain. What gets there and what does not is what people pay for afterwards.</summary>
    public sealed partial class World
    {
        public const string ChalkCharm = "charm.chalk", CarryStrap = "belt.strap", Bandit = "bandit";
        const float CartGap = 0.85f, RouteFrom = 3, RouteTo = 2, Touch = 0.75f, LoadAt = 1.0f;

        public HaulDef Carting => Goods == null ? null : Wilds?.Haul;
        public CartPhase Cart { get; internal set; }
        /// <summary>Which run this is, counted from the first day. -1 before anybody looked.</summary>
        public int HaulRun { get; internal set; } = -1;
        public int Aboard { get; internal set; }
        /// <summary>How far it has come, and how long it has been waiting.</summary>
        public float CartAlong { get; internal set; }
        internal int HaulMs;
        /// <summary>The bad stretch of this road is behind it.</summary>
        public bool AmbushPast { get; internal set; }
        public bool Escorting { get; internal set; }
        /// <summary>Crates lying about in the grass.</summary>
        public readonly List<Vec2> Loose = new List<Vec2>();
        public readonly List<Runner> Runners = new List<Runner>();
        internal readonly SortedDictionary<string, int> Stock = new SortedDictionary<string, int>(StringComparer.Ordinal);
        public int CampCrates { get; internal set; }

        public bool RaidOn => Cart == CartPhase.Raided;
        public GoodDef Cargo => Carting.Goods[Math.Max(0, HaulRun) % Carting.Goods.Count];
        public string CarterId => Plain.Who("carter");

        // ---- what things cost ----

        public int StockOf(GoodDef g) => Stock.TryGetValue(g.Id, out int n) ? n : Carting.StockMiddle;
        void AddStock(GoodDef g, int by) => Stock[g.Id] = Math.Max(0, Math.Min(Carting.StockMost, StockOf(g) + by));
        /// <summary>What everything that hangs on this good costs now, in percent.</summary>
        public int PercentOf(GoodDef g) { int over = StockOf(g) - Carting.StockMiddle; return 100 - over * (over < 0 ? Carting.ScarcePercent : Carting.PlentyPercent); }
        static int Share(int price, int percent) => Math.Max(1, (price * percent + 50) / 100);
        /// <summary>What this person asks for a thing today.</summary>
        public int PriceOf(string from, ItemDef d)
        {
            if (Carting == null || d.Price == 0) return Worth(d);
            string trade = PersonOf(from)?.Def.Trade;
            GoodDef g = Carting.Goods.Find(x => x.Buyer == trade && x.Moves.Contains(d.Id));
            return g == null ? d.Price : Share(d.Price, PercentOf(g));
        }
        public int SellPrice(GoodDef g) => Share(g.Sell, PercentOf(g));

        public int CratesHeld => Bag.FindAll(i => i.Def.Cargo).Count;
        public bool HandsFull => CratesHeld >= Carting.CarryMost;
        /// <summary>How much of a step is left under the load.</summary>
        float Laden => Carting == null || CratesHeld == 0 ? 1 : 1 - CratesHeld * Carting.LoadPercent / 100f * (100 - Math.Min(100, Fx(Effect.LoadEase))) / 100f;

        /// <summary>The good this person lets go by the crate, if they stand where it starts from.</summary>
        public GoodDef Loads(string id) => Carting?.Goods.Find(g => g.Seller == PersonOf(id)?.Def.Trade && g.From == Place);
        public bool CanBuyCrate(string id) => Free && Loads(id) is GoodDef g && !HandsFull && Coins >= g.Buy;
        public void BuyCrate(string id) { if (!CanBuyCrate(id)) return; GoodDef g = Loads(id); Coins -= g.Buy; Gain(g.Id, "bought", id); }

        /// <summary>The crate this person would take off the player's back, or null.</summary>
        public Item WouldTakeCrate(string id, out int coins)
        {
            coins = 0;
            if (Carting == null || !Free) return null;
            string trade = PersonOf(id)?.Def.Trade;
            if (trade == "fence") { coins = Carting.FenceCoins; return Bag.Find(i => i.Def.Cargo); }
            Item crate = Bag.Find(i => i.Def.Cargo && Carting.Good(i.Def.Id).Buyer == trade);
            if (crate == null || StockOf(Carting.Good(crate.Def.Id)) >= Carting.StockMost) return null;
            coins = SellPrice(Carting.Good(crate.Def.Id));
            return crate;
        }
        public bool SellCrate(string id)
        {
            Item crate = WouldTakeCrate(id, out int coins);
            if (crate == null) return false;
            Lose(crate);
            Coins += coins;
            if (PersonOf(id).Def.Trade != "fence") AddStock(Carting.Good(crate.Def.Id), 1);
            return true;
        }

        // ---- the road ----

        readonly Dictionary<int, (List<Vec2> way, float far)> routes = new Dictionary<int, (List<Vec2>, float)>();
        PlainMap routeOn;
        /// <summary>From one gate to the other along the roads, and round whatever stands too close to them. The same for every run with the same goods.</summary>
        public List<Vec2> CartRoute => RouteOf(Math.Max(0, HaulRun) % Carting.Goods.Count).way;
        public float RouteLength => RouteOf(Math.Max(0, HaulRun) % Carting.Goods.Count).far;
        /// <summary>Every way an ox will ever take here, whatever is on the cart now.</summary>
        IEnumerable<List<Vec2>> CartRoutes { get { for (int i = 0; i < Carting.Goods.Count; i++) yield return RouteOf(i).way; } }

        (List<Vec2> way, float far) RouteOf(int good)
        {
            if (!ReferenceEquals(routeOn, PlainLand)) { routes.Clear(); routeOn = PlainLand; }
            if (routes.TryGetValue(good, out var known)) return known;
            WildMap g = PlainLand.Ground;
            var floor = new Vec2(Plain.Width, Plain.Height);
            List<Vec2> road = PlainLand.ByRoad(g.Gates[Carting.Goods[good].From], g.Gates[Carting.Goods[good].To], floor);
            List<Vec2> way = null;
            foreach (float radius in new[] { 0.6f, 0.45f, Tuning.PlayerRadius })
            {
                WayFinder ways = PlainLand.Ways(radius, floor);
                way = new List<Vec2> { road[0] };
                bool whole = true;
                for (int i = 1; i < road.Count; i++)
                {
                    Vec2 to = road[i];
                    if (i < road.Count - 1 && g.Solid.Exists(c => Vec2.Distance(c.Position, to) < c.Radius + radius + 0.1f)) continue; // the next bend will do
                    List<Vec2> part = ways.Find(way[way.Count - 1], to);
                    whole &= part.Count > 0;
                    way.AddRange(part);
                }
                if (whole) break;
            }
            float far = 0;
            for (int i = 1; i < way.Count; i++) far += Vec2.Distance(way[i - 1], way[i]);
            return routes[good] = (way, far);
        }

        Vec2 OnRoute(float far, out Vec2 heading)
        {
            List<Vec2> way = CartRoute;
            heading = new Vec2(1, 0);
            for (int i = 1; i < way.Count; i++)
            {
                float piece = Vec2.Distance(way[i - 1], way[i]);
                if (piece < 0.001f) continue;
                heading = (way[i] - way[i - 1]).NormalizedOr(heading);
                if (far <= piece || i == way.Count - 1) return way[i - 1] + heading * Math.Max(0, Math.Min(far, piece));
                far -= piece;
            }
            return way[way.Count - 1];
        }
        public Vec2 CartPos => OnRoute(CartAlong, out _);
        public Vec2 CartHeading { get { OnRoute(CartAlong, out Vec2 to); return to; } }
        /// <summary>For whoever draws it: the ox goes in front, and round a corner first.</summary>
        public Vec2 OxAt(out Vec2 heading) => OnRoute(CartAlong + 1.2f, out heading);
        /// <summary>He walks at the head of the ox.</summary>
        Vec2 CarterAt => OnRoute(CartAlong + 2.05f, out _);
        public bool CartHere => AtPlain && Carting != null && Cart != CartPhase.Done;
        bool IsCarter(string id) => Plain != null && Carting != null && id == CarterId;

        /// <summary>Where on this run somebody lies in wait: out in the open, never at a door.</summary>
        float AmbushAt
        {
            get
            {
                for (int i = 0; ; i++)
                {
                    float at = RouteLength * (22 + Fate("haul.ambush." + HaulRun + "." + i, 56)) / 100f;
                    Vec2 spot = OnRoute(at, out _);
                    if (i > 40 || Plain.Landmarks.TrueForAll(l => Vec2.Distance(PlainLand.Ground.Points[l.Id], spot) > l.Clear + 1.5f)) return at;
                }
            }
        }

        void BeginRun(int run)
        {
            HaulRun = run;
            Cart = CartPhase.Waiting;
            Aboard = Carting.Crates - (HaulShared ? 1 : 0); // that one was handed over in daylight
            CartAlong = RouteFrom;
            HaulMs = 0;
            AmbushPast = Escorting = false;
            Loose.Clear();
            Runners.Clear();
        }

        /// <summary>What a road nobody watches costs.</summary>
        int LostUnseen => HaulTold || HaulShared ? 0 : HaulQuiet ? 1 : Fate("haul.lost." + HaulRun, 3);

        /// <summary>The rest of a run the player does not see.</summary>
        void SettleRun()
        {
            if (Cart == CartPhase.Done || HaulRun < 0) return;
            if (!AmbushPast) Aboard = Math.Max(0, Aboard - LostUnseen);
            AmbushPast = true;
            Deliver();
        }
        void Deliver()
        {
            AddStock(Cargo, Aboard);
            Cart = CartPhase.Done;
            Escorting = false;
            Loose.Clear();
            Runners.Clear();
        }

        void DaysOfHaul(int from, int to)
        {
            if (Carting == null) return;
            // After half a year the shelves have forgotten how it began.
            for (int day = Math.Max(from + 1, to - 180); day <= to; day++)
            {
                if (day % Carting.UseDays == 0) foreach (GoodDef g in Carting.Goods) AddStock(g, -1);
                if (day % Carting.EveryDays != 0) continue;
                SettleRun();
                BeginRun(day / Carting.EveryDays);
            }
        }

        /// <summary>The player walks out of the plain. A cart on its way gets there without them.</summary>
        void LeaveHaul()
        {
            if (Carting == null || !AtPlain) return;
            if (RaidOn) RaidLost();
            if (Cart == CartPhase.Rolling || Cart == CartPhase.Standing) SettleRun();
        }

        void TickHaul()
        {
            if (Carting == null || !AtPlain) return;
            if (HaulRun != Day / Carting.EveryDays) { SettleRun(); BeginRun(Day / Carting.EveryDays); TickWildFolk(); } // the carter is there from the first moment
            if (!Hunted) FindCamp();
            if (Cart == CartPhase.Done) return;
            float gap = Vec2.Distance(PlayerPos, CartPos);
            if (gap <= Carting.FindAt && Heard.Add("haul_seen")) Emit(EventKind.CartMet, CartPos, 0, Cargo.Id);
            switch (Cart)
            {
                case CartPhase.Waiting:
                    HaulMs += TickMs;
                    if (HaulMs >= Carting.WaitMs) Depart();
                    break;
                case CartPhase.Standing:
                    HaulMs += TickMs;
                    if (HaulMs >= Carting.StandMs || Loose.Count == 0 && HaulMs >= 2000) { Cart = CartPhase.Rolling; Emit(EventKind.CartLeft, CartPos, Aboard); }
                    break;
                case CartPhase.Rolling:
                    if (InTrial && gap <= Carting.NearAt) break; // nobody drives past somebody else's beast
                    CartAlong += Carting.Speed * Dt;
                    if (!AmbushPast && CartAlong >= AmbushAt) Ambush(gap);
                    else if (CartAlong >= RouteLength - RouteTo) Arrive(gap);
                    break;
                case CartPhase.Raided: TickRaid(gap); break;
            }
            if (Cart != CartPhase.Done && !Riding && Action != PlayerAction.Dash && Vec2.Distance(PlayerPos, CartPos) < CartGap)
                PlayerPos = Resolve(CartPos + (PlayerPos - CartPos).NormalizedOr(new Vec2(0, -1)) * CartGap, Tuning.PlayerRadius);
        }

        void Depart() { Cart = CartPhase.Rolling; HaulMs = 0; Emit(EventKind.CartLeft, CartPos, Aboard); }

        void Arrive(float gap)
        {
            bool paid = Escorting && gap <= Carting.FarAt;
            Vec2 at = CartPos;
            int whole = Aboard;
            if (paid) { Coins += Aboard * Carting.Pay; Heard.Add("haul_escorted"); }
            bool late = Escorting && !paid;
            Deliver();
            Emit(EventKind.CartArrived, at, whole, paid ? "paid" : late ? "late" : gap <= Carting.NearAt ? "seen" : "far");
        }

        // ---- the bad stretch ----

        void Ambush(float gap)
        {
            AmbushPast = true;
            if (HaulTold || HaulShared) return;
            if (HaulQuiet) { Aboard = Math.Max(0, Aboard - 1); Emit(EventKind.CartRobbed, CartPos, 1, gap <= Carting.NearAt ? "quiet" : "far"); return; }
            if (gap > Carting.NearAt || Batch != null || Rod != null || !PlayerAlive || Way == null)
            {
                int lost = LostUnseen;
                Aboard = Math.Max(0, Aboard - lost);
                if (lost > 0) Emit(EventKind.CartRobbed, CartPos, lost, Escorting ? "left" : "far");
                return;
            }
            if (Riding) { Alight(); Emit(EventKind.RideEnded, PlayerPos, 0, "hit"); }
            Gazing = false;
            LeaveLair();
            Vec2 ahead = CartHeading, side = new Vec2(-ahead.Y, ahead.X) * (Fate("haul.side." + HaulRun, 2) * 2 - 1);
            Cart = CartPhase.Raided;
            HaulMs = 0;
            Runners.Clear();
            for (int i = 0; i < 2; i++)
            {
                Vec2 at = Resolve(CartPos - side * (5 + i) + ahead * (1.4f - 2.8f * i), Tuning.DuelistRadius);
                Runners.Add(new Runner { Position = at, From = at, Facing = side, Who = (HaulRun + i) % 3 });
            }
            beast = Wilds.Foe(Bandit);
            ShadeHp = beast.Hp;
            ShadePos = Resolve(CartPos + side * 4.6f, Tuning.DuelistRadius);
            Emit(EventKind.RaidBegan, CartPos, Aboard);
            WakeBeast();
        }

        void TickRaid(float gap)
        {
            HaulMs += TickMs;
            foreach (Runner r in Runners)
            {
                if (r.Gone) continue;
                r.AgeMs += TickMs;
                Vec2 goal = r.Leaving ? CampAt : CartPos;
                r.Position = StepTowards(r.Position, goal, Carting.RunnerSpeed * Dt, Tuning.DuelistRadius, ref r.Facing);
                if (!r.Leaving && Vec2.Distance(r.Position, CartPos) <= LoadAt)
                {
                    r.Leaving = true;
                    r.From = r.Position;
                    if (Aboard > 0) { Aboard--; r.Carries = true; Emit(EventKind.CrateTaken, r.Position, Aboard); }
                }
                if (r.Carries && Vec2.Distance(r.Position, PlayerPos) <= Touch) DropCrate(r);
                if (!r.Leaving || Vec2.Distance(r.From, r.Position) < Carting.RunnerGone && r.AgeMs < 15000) continue;
                r.Gone = true;
                if (!r.Carries) continue;
                // Whoever ran along without reaching out has seen which way they go.
                bool trail = Vec2.Distance(r.Position, PlayerPos) <= Carting.TrailAt && !CampFound && Heard.Add("camp_trail");
                Emit(EventKind.CrateLost, r.Position, 1, trail ? "trail" : "");
            }
            bool all = Runners.TrueForAll(r => r.Gone);
            if (Hunted && (all && Shade == ShadePhase.Chase || gap > Carting.FarAt)) { Emit(EventKind.ShadeLost, ShadePos, 0, Bandit); DropFighter(); }
            if (!Hunted && all) EndRaid();
        }

        void DropFighter() { SetShade(ShadePhase.None); beast = null; Hunted = false; lair = -1; }

        /// <summary>The one with the staff is down. Whoever has nothing in their arms yet leaves it at that.</summary>
        void FighterDown() { lair = -1; foreach (Runner r in Runners) if (!r.Leaving) { r.Leaving = true; r.From = r.Position; } }

        void EndRaid()
        {
            Runners.Clear();
            Cart = CartPhase.Standing;
            HaulMs = 0;
            Emit(EventKind.RaidEnded, CartPos, Aboard, Aboard + Loose.Count >= Carting.Crates ? "whole" : "less");
        }

        /// <summary>The player is carried off, or runs. Nobody is left to stop anybody.</summary>
        void RaidLost()
        {
            foreach (Runner r in Runners) if (!r.Leaving && Aboard > 0) Aboard--;
            DropFighter();
            Runners.Clear();
            Escorting = false;
            Cart = CartPhase.Standing;
            HaulMs = 0;
        }

        void DropCrate(Runner r)
        {
            r.Carries = false;
            Loose.Add(Resolve(r.Position, Tuning.PlayerRadius));
            Emit(EventKind.CrateFell, r.Position, Loose.Count);
        }

        /// <summary>A blade that reaches a runner costs them the crate and nothing else.</summary>
        void StrikeRunners(Func<Vec2, bool> reaches)
        {
            StrikeFauna(reaches);
            StrikeFlags(reaches);
            StrikeClimbers(reaches);
            StrikeNameless(reaches);
            StrikeDream(reaches);
            StrikeRoad(reaches);
            if (!RaidOn) return;
            foreach (Runner r in Runners)
            {
                if (r.Gone || !reaches(r.Position)) continue;
                if (r.Carries) DropCrate(r);
                else if (!r.Leaving) { r.Leaving = true; r.From = r.Position; }
            }
        }

        // ---- hands on crates ----

        public int CrateHere => WildThing is string t && t.StartsWith("crate.", StringComparison.Ordinal) ? int.Parse(t.Substring(6), CultureInfo.InvariantCulture) : -1;
        public bool AtCart => WildThing == "cart";
        public bool AtCamp => WildThing == "camp";
        public bool PickCrate()
        {
            int i = CrateHere;
            if (i < 0 || HandsFull) return false;
            Loose.RemoveAt(i);
            Gain(Cargo.Id, "found", null);
            return true;
        }
        /// <summary>One that came off this cart and still can go back on it.</summary>
        Item Returnable => Aboard >= Carting.Crates ? null : Bag.Find(i => i.Def.Id == Cargo.Id && i.How == "found");
        public bool CanPutBack => AtCart && Returnable != null;
        public void PutBack() { if (!CanPutBack) return; Lose(Returnable); Aboard++; }
        /// <summary>Whoever drives a cart keeps no shelf, and still can be owed for what was on it.</summary>
        internal bool CanBeRobbedOnTheRoad(string id) => Carting != null && Plain != null && id == CarterId;
        public bool CanTakeOff => AtCart && Aboard > 0 && !HandsFull;
        /// <summary>Takes one off the cart. Returns who saw it.</summary>
        public List<string> TakeOffCart()
        {
            if (!CanTakeOff) return new List<string>();
            List<string> saw = Watchers();
            Aboard--;
            Gain(Cargo.Id, "stolen", CarterId);
            Robbed(CarterId, Goods.Find(Cargo.Id).Price, saw);
            if (saw.Contains(CarterId)) Escorting = false;
            return saw;
        }
        public bool CanEscort => Free && CartHere && !Escorting && !AmbushPast && !Shuns(CarterId);
        public void Escort() { if (!CanEscort) return; Escorting = true; if (Cart == CartPhase.Waiting) Depart(); }

        // ---- the place the crates go to ----

        Vec2? camp;
        PlainMap campOn;
        /// <summary>Drawn after everything else and apart, so nothing in an older world moves.</summary>
        public Vec2 CampAt
        {
            get
            {
                if (camp is Vec2 known && ReferenceEquals(campOn, PlainLand)) return known;
                PlainMap m = PlainLand;
                WildMap g = m.Ground;
                HerbMap herbs = HerbsOf(Place.Plain);
                var floor = new Vec2(Plain.Width, Plain.Height);
                var r = new StableRandom(Seed, "plain", "camp");
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.995, Math.Max(0, i - 200));
                    var at = new Vec2(4 + r.Cm(floor.X - 8), 4 + r.Cm(floor.Y - 8));
                    if (m.FromRoad(at) < 4.5f * slack || g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.8f + 0.9f * slack)) continue;
                    if (Plain.Landmarks.Exists(l => Vec2.Distance(g.Points[l.Id], at) < l.Clear + 4 * slack)) continue;
                    bool free = true;
                    foreach (Vec2 p in g.Gates.Values) free &= Vec2.Distance(p, at) >= 3 + 6 * slack;
                    if (!free || m.Lairs.Exists(l => Vec2.Distance(l.at, at) < 8 * slack) || g.Nooks.Exists(p => Vec2.Distance(p, at) < 3) || VeinOf(Place.Plain).Eyes.Exists(p => Vec2.Distance(p, at) < 3)) continue;
                    if (herbs.Beds.Exists(b => Vec2.Distance(b.at, at) < 3) || Vec2.Distance(herbs.Furnace, at) < 4 || !g.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                    camp = at;
                    campOn = m;
                    return at;
                }
            }
        }
        public bool CampFound => Heard.Contains("camp_found");
        void FindCamp()
        {
            if (CampFound || Vec2.Distance(PlayerPos, CampAt) > Carting.FindAt) return;
            Heard.Add("camp_found");
            Emit(EventKind.CampFound, CampAt);
        }

        public bool HaulTold => Heard.Contains("haul_end.told");
        public bool HaulQuiet => Heard.Contains("haul_end.quiet");
        public bool HaulShared => Heard.Contains("haul_end.shared");
        public bool HaulSettled => HaulTold || HaulQuiet || HaulShared;
        public bool CanGiveToCamp => AtCamp && !HaulTold && CratesHeld > 0;
        public void GiveToCamp() { if (!CanGiveToCamp) return; Lose(Bag.Find(i => i.Def.Cargo)); CampCrates++; }
        public bool CanSettleHaul(string how, string id) => Free && Carting != null && !HaulSettled && (how == "told" ? CampFound && PersonOf(id)?.Def.Trade == "captain" : IsCarter(id) && Heard.Contains("carter_owned") && (how == "quiet" || CampCrates >= Carting.ShareCrates));
        /// <summary>told: the watch hears of it. quiet: nobody does. shared: it is done in daylight from now on.</summary>
        public void SettleHaul(string how, string id)
        {
            if (!CanSettleHaul(how, id)) return;
            Heard.Add("haul_end." + how);
            if (how == "told") Coins += Carting.ReportCoins;
            else Gain(how == "quiet" ? ChalkCharm : CarryStrap, "given", id);
        }

        void ReachForHaul(Action<string, Vec2> tryThing)
        {
            if (Carting == null || !AtPlain || RaidOn) return;
            tryThing("camp", CampAt);
            if (Cart == CartPhase.Done) return;
            tryThing("cart", CartPos);
            for (int i = 0; i < Loose.Count; i++) tryThing("crate." + i.ToString(CultureInfo.InvariantCulture), Loose[i]);
        }

#if VANDAO_DEV
        /// <summary>For the start-up check only: a cart still at its gate, the player beside whoever drives it, and no beast on the way.</summary>
        public void RehearseRun()
        {
            BeginRun(Day / Carting.EveryDays);
            for (int k = 0; k < LandMap.Lairs.Count; k++) LairDays[k] = Day;
            TickWildFolk();
            RehearseStand(WhereIs(CarterId) + new Vec2(0, -0.8f));
        }
#endif
    }

    /// <summary>The cart and the market in words.</summary>
    public sealed partial class GameFlow
    {
        void SayFromHaul(GameEvent e)
        {
            World w = World;
            switch (e.Kind)
            {
                case EventKind.CartMet: Say("ui.haul.met", 8); break;
                case EventKind.CartArrived when e.Tag == "paid": Say("ui.haul.paid", 7, " " + Fill(T("ui.haul.count"), e.Amount, w.Carting.Crates, e.Amount * w.Carting.Pay)); break;
                case EventKind.CartArrived when e.Tag != "far": Say("ui.haul.arrived_" + e.Tag, 5); break;
                case EventKind.CartRobbed when e.Tag != "far": Say("ui.haul.robbed_" + e.Tag, 6); break;
                case EventKind.RaidBegan: Say("ui.haul.raid", 6); break;
                case EventKind.CrateFell: Say("ui.haul.fell", 3); break;
                case EventKind.CrateLost: Say(e.Tag == "trail" ? "ui.haul.trail" : "ui.haul.lost", e.Tag == "trail" ? 8 : 3); break;
                case EventKind.RaidEnded: Say("ui.haul.over_" + e.Tag, 6, w.Loose.Count == 0 ? "" : " " + Fill(T("ui.haul.loose"), w.Loose.Count)); break;
                case EventKind.CampFound: Say("ui.haul.camp_found", 7); break;
            }
        }

        static bool IsHaulThing(string thing) => thing == "cart" || thing == "camp" || thing.StartsWith("crate.", StringComparison.Ordinal);
        string HaulPrompt(string thing) => thing.StartsWith("crate.", StringComparison.Ordinal) ? T("ui.prompt.crate") + T("item." + World.Cargo.Id) : T("ui.prompt." + thing);

        void TouchHaul(string thing)
        {
            World w = World;
            if (thing == "cart") { OpenCart(null); return; }
            if (thing == "camp") { OpenCamp(); return; }
            if (!w.PickCrate()) { Say("ui.haul.full", 4); return; }
            Say(w.HaulSettled || !w.Heard.Add("clue.chalk") ? "ui.haul.picked" : "ui.haul.chalk", 7);
        }

        /// <summary>A crate at one's feet is meant before the carter two steps away.</summary>
        bool CrateBefore => World.TalkPartner is string who && World.WildThing is string thing && IsHaulThing(thing) && thing != "camp"
            && Vec2.Distance(World.PlayerPos, thing == "cart" ? World.CartPos : World.Loose[World.CrateHere]) < Vec2.Distance(World.PlayerPos, World.WhereIs(who));

        void OpenCart(string told)
        {
            World w = World;
            var list = new List<TalkOption>();
            if (w.CanPutBack) list.Add(new TalkOption { Text = T("ui.haul.do_back"), Pick = () => { w.PutBack(); OpenCart(T("ui.haul.back")); } });
            if (w.CanTakeOff) list.Add(new TalkOption { Text = T("ui.haul.do_take"), Pick = () =>
            {
                List<string> saw = w.TakeOffCart();
                OpenCart(saw.Count > 0 ? Fill(T("ui.loot.seen"), Labels(saw)) : T("ui.loot.unseen"));
            } });
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
            List<string> eyes = w.Watchers();
            string text = (told == null ? "" : told + "\n\n") + Fill(T("ui.haul.cart.text"), NameOf(w.Goods.Find(w.Cargo.Id)), T("ui.haul.at." + PlaceKey(w.Cargo.To)), w.Aboard, w.Carting.Crates);
            if (w.CanTakeOff) text += "\n\n" + (eyes.Count > 0 ? Fill(T("ui.loot.watched"), Labels(eyes)) : T("ui.loot.unwatched"));
            Board("ui.haul.cart", text, list);
        }

        void OpenCamp()
        {
            World w = World;
            var list = new List<TalkOption>();
            void Do(string key, Action act) => list.Add(new TalkOption { Text = T(key), Pick = act });
            if (w.CanGiveToCamp) Do("ui.haul.camp.do_give", () => { w.GiveToCamp(); Narrate("ui.haul.camp", w.CampCrates == w.Carting.ShareCrates && !w.HaulSettled ? "ui.haul.camp.enough" : "ui.haul.camp.given"); });
            if (!w.HaulTold) Do("ui.haul.camp.do_ask", () => Narrate("ui.haul.camp", w.HaulSettled ? "ui.haul.camp.asked_after" : "ui.haul.camp.asked"));
            Do("ui.haul.camp.do_odd", () => { w.Hear("camp_odd"); Narrate("ui.haul.camp", w.HaulTold ? "ui.haul.camp.odd_left" : "ui.haul.camp.odd"); });
            if (w.Heard.Contains("past_lead") && !w.Heard.Contains("past_crate")) Do("ui.past.do_crate", () => { w.Hear("past_crate"); Narrate("ui.haul.camp", "ui.past.crate"); });
            if (w.BorrowEnd != null) Do("ui.soul.do_crate", () => Narrate("ui.haul.camp", "ui.soul.crate_" + w.BorrowEnd));
            Do("ui.wild.leave", () => Open(GameScreen.Play));
            Board("ui.haul.camp", T("ui.haul.camp." + (w.HaulTold ? "told" : w.HaulShared ? "shared" : w.HaulQuiet ? "quiet" : "text")), list);
        }

        /// <summary>How the shelves stand in the three places, one line each.</summary>
        string MarketNews
        {
            get
            {
                World w = World;
                var lines = new List<string>();
                foreach (GoodDef g in w.Carting.Goods)
                {
                    int by = w.StockOf(g) - w.Carting.StockMiddle;
                    lines.Add(Fill(T("ui.haul.news"), T("ui.haul.at." + PlaceKey(g.To)), NameOf(w.Goods.Find(g.Id)), T("ui.haul.stock_" + (by <= -2 ? "low" : by >= 2 ? "high" : "fair")), w.SellPrice(g)));
                }
                return string.Join("\n", lines);
            }
        }

        string CarterLine(string id)
        {
            World w = World;
            if (w.Carting == null || id != w.CarterId || w.IsHeir(id)) return null;
            return T("talk.carter." + (w.HaulTold ? "told" : w.HaulShared ? "shared" : w.HaulQuiet ? "quiet" : w.Escorting ? "escorted" : "waiting"));
        }

        /// <summary>A crate on the back comes before anything else there is to talk about.</summary>
        void CrateOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Carting == null || w.OnRiver || topic != null || id == VanDao.Core.World.FerrymanId || id == Him || id == Her || list.Count >= MaxOptions) return;
            if (!(w.WouldTakeCrate(id, out int coins) is Item crate)) return;
            string trade = TradeOf(id);
            list.Add(new TalkOption { Text = Fill(T("talk.ask.crate_sell"), NameOf(crate.Def), coins), Pick = () => { w.SellCrate(id); SetLine(T(w.IsHeir(id) ? "talk.heir.crate_sold" : "talk." + trade + ".crate_sold")); } });
        }

        void HaulOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Carting == null || w.OnRiver || topic != null || id == VanDao.Core.World.FerrymanId || id == Him || id == Her) return;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            bool heir = w.IsHeir(id);
            string trade = TradeOf(id);
            if (w.Loads(id) is GoodDef load && !w.HandsFull) Do(Fill(T("talk.ask.crate_buy"), NameOf(w.Goods.Find(load.Id)), load.Buy), () => { bool can = w.CanBuyCrate(id); w.BuyCrate(id); return can ? T(heir ? "talk.heir.crate_bought" : "talk." + trade + ".crate_bought") : T("talk.poor"); });
            if (trade == "captain" && !heir && w.CanSettleHaul("told", id)) Do(T("talk.ask.haul_tell"), () => { w.SettleHaul("told", id); return T("talk.captain.haul_told"); });
            if (id != w.CarterId) return;
            string by = heir ? "talk.heir.haul_" : "talk.carter.";
            if (w.CanEscort) Do(Fill(T("talk.ask.escort"), w.Carting.Pay), () => { w.Escort(); return T(by + "escort"); });
            Do(T("talk.ask.haul_news"), () => T(by + "news") + "\n\n" + MarketNews);
            if (!w.HaulSettled)
            {
                if (w.CampFound ? !w.Heard.Contains("carter_owned") : w.Heard.Contains("clue.chalk") && !w.Heard.Contains("chalk_asked"))
                    Do(T(w.CampFound ? "talk.ask.haul_camp" : "talk.ask.haul_chalk"), () => { w.Hear(w.CampFound ? "carter_owned" : "chalk_asked"); return T(by + (w.CampFound ? "owned" : "chalk")); });
                if (w.CanSettleHaul("shared", id)) Do(T("talk.ask.haul_share"), () => { w.SettleHaul("shared", id); return T(by + "share"); });
                if (w.CanSettleHaul("quiet", id)) Do(T("talk.ask.haul_quiet"), () => { w.SettleHaul("quiet", id); return T(by + "keep"); });
            }
            else if (w.Heard.Contains("camp_odd") && !w.Heard.Contains("odd_asked")) Do(T("talk.ask.haul_odd"), () => { w.Hear("odd_asked"); return T(by + "odd"); });
        }

        /// <summary>For the map: the cart once it was met, and where smoke was seen.</summary>
        public IEnumerable<(string name, Vec2 at)> HaulMarks()
        {
            World w = World;
            if (w.Carting == null || w.Land.Def.Place != Place.Plain) yield break;
            if (w.CartHere && w.Heard.Contains("haul_seen")) yield return (T("ui.haul.cart"), w.CartPos);
            if (w.CampFound) yield return (T("ui.haul.camp"), w.CampAt);
            else if (w.Heard.Contains("camp_trail")) yield return (T("ui.haul.smoke"), w.CampAt);
        }

        /// <summary>What is on the back or under way right now.</summary>
        string HaulTodo
        {
            get
            {
                World w = World;
                if (w.Carting == null) return null;
                if (w.Escorting) return Fill(T("ui.haul.todo_escort"), T("ui.haul.at." + PlaceKey(w.Cargo.To)), w.Aboard, w.Carting.Crates);
                if (!(w.Bag.Find(i => i.Def.Cargo) is Item crate)) return null;
                return Fill(T("ui.haul.todo_crate"), NameOf(crate.Def), T("ui.haul.at." + PlaceKey(w.Carting.Good(crate.Def.Id).To)));
            }
        }
        string HaulStoryTodo
        {
            get
            {
                World w = World;
                if (w.Carting == null || w.HaulSettled) return null;
                if (w.Heard.Contains("carter_owned")) return T("ui.haul.todo_choose");
                return w.CampFound ? T("ui.haul.todo_camp") : w.Heard.Contains("camp_trail") ? T("ui.haul.todo_smoke") : null;
            }
        }
    }
}
