using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    /// <summary>On the plain, with the cart of this good at its gate and nothing else about.</summary>
    static GameFlow Road(string good = "cargo.salt", string seed = "w1", string save = "no-such-folder/slot.json") { GameFlow f = Over(Place.Plain, seed, save); NextRun(f, good); return f; }
    static void NextRun(GameFlow f, string good) { World w = f.World; do w.PassDays(1); while (w.Cargo.Id != good || w.Cart != CartPhase.Waiting); Calm(w); w.PlayerHp = w.MaxHp; }
    static void Drive(GameFlow f, Func<World, PlayerInput> hands, Func<World, bool> until, int most = 12000) { World w = f.World; f.Autopilot = hands; for (int i = 0; i < most && !until(w); i++) { Calm(w); f.Update(0.01); } f.Autopilot = Idle; Check(until(w), "it never came to that: " + w.Cart + " " + w.CartAlong + "/" + w.RouteLength); }
    static PlayerInput Towards(World w, Vec2 at, float stop = 0) => new PlayerInput { AimPoint = at, Move = Vec2.Distance(w.PlayerPos, at) <= stop ? Vec2.Zero : (at - w.PlayerPos).NormalizedOr(new Vec2(1, 0)) };
    static PlayerInput Beside(World w) => Towards(w, w.CartPos - w.CartHeading * 0.2f + new Vec2(-w.CartHeading.Y, w.CartHeading.X) * 1.4f, 0.3f);
    static string AskCarter(GameFlow f, string option) { World w = f.World; for (int i = 0; i < 2; i++) { Vec2 at = w.PersonOf(w.CarterId).Position, side = new Vec2(-w.CartHeading.Y, w.CartHeading.X); Stand(f, at + side * 0.7f); } Equal(w.CarterId, w.TalkPartner, "who would answer"); f.Press(GameAction.Interact); Whole(f.TalkLine); Check(f.TalkOptions.Count <= 6, "too many"); if (option != null) Choose(f, option); string line = f.TalkLine; CloseBoard(f); return line; }
    static void AtCartOf(GameFlow f, bool behind = true) { World w = f.World; Stand(f, w.CartPos - w.CartHeading * (behind ? 0.95f : -0.9f)); Equal("cart", w.WildThing, "at the cart"); }
    static bool Offers(GameFlow f, string key) => f.TalkOptions.Any(o => o.Text.StartsWith(f.T(key).Split('{')[0]));

    static void HaulMaps()
    {
        float longest = 0, shortest = 1000, tight = 9; int steps = 0, off = 0;
        for (int n = 0; n < 60; n++)
        {
            World w = Started(seed: "map" + n).World; w.Place = Place.Plain; PlainMap m = w.PlainLand; string where = " in map" + n;
            for (int g = 0; g < w.Carting.Goods.Count; g++)
            {
                w.HaulRun = g; List<Vec2> way = w.CartRoute;
                Check(way[0].Equals(m.Ground.Gates[w.Cargo.From]) && way[way.Count - 1].Equals(m.Ground.Gates[w.Cargo.To]), "it goes somewhere else" + where);
                for (int i = 1; i < way.Count; i++) foreach (Column c in m.Ground.Solid) tight = Math.Min(tight, Geometry.DistancePointSegment(c.Position, way[i - 1], way[i]) - c.Radius);
                for (float far = 0; far < w.RouteLength; far += 0.5f) { w.CartAlong = far; steps++; if (Math.Min(m.FromRoad(w.CartPos), m.Spurs(w.Floor).Min(r => Enumerable.Range(1, r.Length - 1).Min(i => Geometry.DistancePointSegment(w.CartPos, r[i - 1], r[i])))) > 1.2f) off++; }
                longest = Math.Max(longest, w.RouteLength); shortest = Math.Min(shortest, w.RouteLength);
            }
            Vec2 at = w.CampAt; Equal(at, w.CampAt, "moves about");
            Check(m.Ground.AllReached(new List<Vec2> { at }, w.Floor, tuning.PlayerRadius) && m.FromRoad(at) > 3 && m.Ground.Solid.All(c => Vec2.Distance(c.Position, at) > c.Radius + 0.9f), "a bad place" + where);
            foreach (Vec2 p in m.Ground.Points.Values.Concat(m.Ground.Gates.Values).Concat(m.Ground.Nooks).Concat(w.VeinOf(Place.Plain).Eyes).Concat(w.HerbsOf(Place.Plain).Beds.Select(b => b.at)).Append(w.HerbsOf(Place.Plain).Furnace)) Check(Vec2.Distance(p, at) > World.WildReach * 2, "two things in one place" + where);
        }
        Check(tight > 0.29f, "through a tree: " + tight); Check(off * 10 < steps, "over the fields: " + off + " of " + steps);
        Console.WriteLine("      (60 thế giới, đường dài " + shortest.ToString("0") + " tới " + longest.ToString("0") + ", khe hẹp nhất " + tight.ToString("0.00") + ", rời đường " + off * 100 / steps + "%)");
    }

    static void HaulRuns()
    {
        var seen = new HashSet<string>();
        foreach (string good in new[] { "cargo.salt", "cargo.medicine", "cargo.rice" })
        {
            GameFlow f = Road(good); World w = f.World; int run = w.HaulRun, stock = w.StockOf(w.Cargo); Equal(4, w.Aboard, "loaded"); seen.Add(good);
            Vec2 far = new[] { Place.Slope, Place.Landing, Place.Coast, Place.Town }.Select(p => w.LandMap.Ground.Gates[p]).OrderByDescending(p => w.CartRoute.Min(c => Vec2.Distance(c, p))).First();
            Stand(f, far); int ms = 0; Drive(f, x => { ms += 10; return Idle(x); }, x => x.Cart == CartPhase.Done);
            Check(ms > 40000 && ms < 100000, "one run takes " + ms); Equal(Math.Min(10, stock + w.Aboard), w.StockOf(w.Cargo), "the shelf"); Check(!w.IsHere(w.PersonOf(w.CarterId)), "he is still there");
            w.PassDays(1); while (w.Day % 3 != 0) { Equal(run, w.HaulRun, "another one already"); w.PassDays(1); }
            Check(w.HaulRun == run + 1 && w.Cart == CartPhase.Waiting && w.Aboard == 4 && w.Cargo.Id != good, "no next one"); Console.WriteLine("      " + good + ": " + ms / 1000 + " giây kể cả lúc đợi ở cổng");
        }
        Equal(3, seen.Count, "kinds");
        // Seen for the first time, and whoever walks out of the plain leaves it to its luck.
        GameFlow g = Road(); World v = g.World; v.Heard.Remove("haul_seen"); Stand(g, v.CartPos + new Vec2(0, 2)); Equal(g.T("ui.haul.met"), g.Message, "met"); Check(g.HaulMarks().Any(), "not on the map"); Whole(AskCarter(g, "talk.ask.haul_news"));
        Whole(AskCarter(g, "talk.ask.escort")); Check(v.Cart == CartPhase.Rolling && v.Escorting && g.ErrandLine.Contains(g.T("ui.haul.at.town")), "not under way: " + g.ErrandLine); Go(g, Place.Landing); Check(v.Cart == CartPhase.Done && !v.Escorting && v.AmbushPast, "it stood still for days");
        // Walking into it, and it stops for somebody else's beast.
        g = Road(); v = g.World; while (v.Cart == CartPhase.Waiting) { v.HaulMs = v.Carting.WaitMs; Frames(g, 1); } Drive(g, x => Towards(x, x.CartPos), x => x.CartAlong > 6); Check(Vec2.Distance(v.PlayerPos, v.CartPos) > 0.7f, "inside the cart");
    }

    static void HaulRaids()
    {
        int[] kept = new int[4]; int[] hurt = new int[4]; int trails = 0, downs = 0; const int N = 24;
        for (int n = 0; n < N; n++)
            for (int how = 0; how < 4; how++) // stand by, chase, fight, follow
            {
                GameFlow f = Road(new[] { "cargo.salt", "cargo.medicine", "cargo.rice" }[n % 3], "raid" + n); World w = f.World; AskCarter(f, "talk.ask.escort"); int coins = w.Coins, day = w.Day;
                f.Autopilot = Beside; Drive(f, Beside, x => x.RaidOn || x.Cart == CartPhase.Done); Check(w.RaidOn && w.Hunted && !w.IsSafePoint && w.Runners.Count == 2, "nobody came in raid" + n); Whole(f.Message); int before = w.PlayerHp;
                Drive(f, x =>
                {
                    Runner r = x.Runners.Where(q => !q.Gone && (how == 1 ? q.Carries || !q.Leaving : q.Carries)).OrderBy(q => Vec2.Distance(q.Position, x.PlayerPos)).FirstOrDefault();
                    if (how == 1 && r != null) return Towards(x, r.Position + r.Facing * 0.6f);
                    if (how == 3 && r != null) return Towards(x, r.Position, 2.4f);
                    if (how == 2 && x.ShadeHere) { float d = Vec2.Distance(x.PlayerPos, x.ShadePos); bool away = x.Shade == ShadePhase.Telegraph && x.ShadeElapsedMs > 260; return new PlayerInput { AimPoint = x.ShadePos, Move = away ? (x.PlayerPos - x.ShadePos).NormalizedOr(new Vec2(1, 0)) : d > 1.3f ? (x.ShadePos - x.PlayerPos).NormalizedOr(new Vec2(1, 0)) : Vec2.Zero, Press = away ? Command.Dash : d < 1.55f ? Command.Slash : Command.None }; }
                    return how == 3 ? Idle(x) : Towards(x, x.CartPos + new Vec2(0, 7), 0.3f);
                }, x => !x.RaidOn);
                Check(!w.InTrial || w.Hunted, "still in it"); hurt[how] += before - w.PlayerHp; kept[how] += w.Aboard + w.Loose.Count; if (w.Heard.Contains("camp_trail")) { Check(how != 1, "a trail for whoever stopped them"); if (how == 3) trails++; Check(f.HaulMarks().Any(m => m.at.Equals(w.CampAt)), "no mark"); }
                if (w.Day != day) { downs++; continue; }
                Whole(f.Message ?? "x");
                while (w.Loose.Count > 0 && !w.HandsFull && w.Cart == CartPhase.Standing) { Stand(f, w.Loose[0]); if (w.CrateHere < 0) break; Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.Message); }
                if (w.CratesHeld > 0 && w.Cart != CartPhase.Done) { Check(w.Heard.Contains("clue.chalk"), "saw no chalk"); AtCartOf(f); f.Press(GameAction.Interact); while (Offers(f, "ui.haul.do_back")) Choose(f, "ui.haul.do_back"); CloseBoard(f); Equal(0, w.CratesHeld, "kept one"); }
                Drive(f, Beside, x => x.Cart == CartPhase.Done); Check(w.Coins >= coins, "paid to work"); if (w.Heard.Contains("haul_escorted")) Check((w.Coins - coins) % 3 == 0 && f.Message.Contains(f.T("ui.haul.paid")), "the pay: " + f.Message);
            }
        Console.WriteLine("      (" + N + " chuyến mỗi kiểu, thùng còn lại trung bình: đứng nhìn " + (kept[0] / (float)N).ToString("0.0") + ", đuổi thùng " + (kept[1] / (float)N).ToString("0.0") + ", giữ người " + (kept[2] / (float)N).ToString("0.0") + ", đi theo " + (kept[3] / (float)N).ToString("0.0") + "; mất máu " + string.Join("/", hurt.Select(h => h / N)) + "; gục " + downs + "; thấy lối " + trails + ")");
        Check(kept[0] <= N * 2.4f, "they take nothing: " + kept[0]); Check(kept[1] > kept[0] + N, "chasing helps nobody: " + kept[1]); Check(kept[1] >= N * 3, "nobody catches them: " + kept[1]); Check(trails > N / 2, "nobody can follow: " + trails); Check(downs < N, "too hard: " + downs);
    }

    static void HaulPrices()
    {
        GameFlow f = Over(Place.Coast); World w = f.World; w.Coins = 500; string salt = Sea(w, "saltmaker"); ItemDef meat = w.Goods.Find("heal.meat"), powder = w.Goods.Find("heal.powder"); GoodDef rice = w.Carting.Good("cargo.rice"), s = w.Carting.Good("cargo.salt");
        w.Stock.Clear(); Equal(meat.Price, w.PriceOf(salt, meat), "the usual price"); int last = 1000; for (int i = 0; i <= 10; i++) { w.Stock[rice.Id] = i; Check(w.PercentOf(rice) < last && w.PercentOf(rice) >= 50 && w.PercentOf(rice) <= 200, "percent " + i); last = w.PercentOf(rice); }
        w.Stock[rice.Id] = 0; Check(w.PriceOf(salt, meat) > meat.Price && w.SellPrice(rice) > rice.Sell, "no dearer"); int coins = w.Coins; SpotOfFill(w, salt, "heal.meat"); Check(w.Buy(salt, meat), "will not sell"); Equal(coins - 5, w.Coins, "what was paid"); w.Stock[rice.Id] = 10; Equal(2, w.PriceOf(salt, meat), "in plenty");
        // By hand: buy where it is made, carry it up, sell where it is missed. Two at a time and no more.
        foreach (string good in new[] { "cargo.salt", "cargo.medicine", "cargo.rice" })
        {
            GoodDef g = w.Carting.Good(good); w.Stock.Clear(); f = Over(g.From == Place.Landing ? Place.Plain : g.From); w = f.World; w.Coins = 100; if (g.From == Place.Landing) Home(f); else if (g.From == Place.Town) At(f, TownHour.Day);
            string from = g.From == Place.Landing ? Trade(w, g.Seller) : w.WildFolk.Find(v => v.Def.Trade == g.Seller).Def.Id, to = g.To == Place.Landing ? Trade(w, g.Buyer) : w.WildFolk.Find(v => v.Def.Trade == g.Buyer).Def.Id;
            for (int i = 0; i < 2; i++) Whole(Tell(f, from, "talk.ask.crate_buy")); Check(w.CratesHeld == 2 && w.Coins == 100 - 2 * g.Buy, "bought " + good); Stand(f, w.PersonOf(from).Position + new Vec2(-0.5f, -0.6f)); f.Press(GameAction.Interact); Check(!Offers(f, "talk.ask.crate_buy"), "three on one back"); CloseBoard(f); Check(f.ErrandLine.Contains(f.T("ui.haul.at." + g.To.ToString().ToLowerInvariant())), "where to: " + f.ErrandLine);
            if (g.To == Place.Landing) Home(f); else { Out2(f, g.To); if (g.To == Place.Town) At(f, TownHour.Day); }
            int had = w.StockOf(g); coins = w.Coins; int price = w.SellPrice(g); Whole(Tell(f, to, "talk.ask.crate_sell")); Equal(coins + price, w.Coins, "the price of " + good); Equal(had + 1, w.StockOf(g), "the shelf"); Check(w.SellPrice(g) <= price && price > g.Buy, "it never drops, or is worth nothing"); w.Stock[g.Id] = 10; Check(w.WouldTakeCrate(to, out _) == null, "buys for ever");
        }
        f = Over(Place.Town); w = f.World; Give(f, "cargo.rice"); At(f, TownHour.Night); coins = w.Coins; Whole(Tell(f, Citizen(w, "fence"), "talk.ask.crate_sell")); Equal(coins + 5, w.Coins, "under the floor");
        // Left alone for a long time, nothing runs out for good and nothing is given away.
        int low = 0, high = 0, all = 0; for (int n = 0; n < 40; n++) { w = Started(seed: "shelf" + n).World; for (int i = 0; i < 30; i++) { w.PassDays(3); foreach (GoodDef g in w.Carting.Goods) { all++; if (w.StockOf(g) <= 1) low++; if (w.StockOf(g) >= 9) high++; } } }
        Console.WriteLine("      (90 ngày bỏ mặc: kệ gần cạn " + low * 100 / all + "%, gần đầy " + high * 100 / all + "%)"); Check(low * 100 / all < 45 && high * 100 / all < 45, "the market is always " + (low > high ? "empty" : "full"));
    }
    static void SpotOfFill(World w, string owner, string item) => w.SpotOf(owner).Items.Add(item);

    static void HaulHands()
    {
        GameFlow f = Road(); World w = f.World; string carter = w.CarterId;
        AtCartOf(f, false); Check(w.Watchers().Contains(carter), "he sees nothing in front of him"); AtCartOf(f); Check(!w.Watchers().Contains(carter), "he has eyes in the back");
        f.Press(GameAction.Interact); Whole(f.TalkLine); Choose(f, "ui.haul.do_take"); CloseBoard(f); Check(w.Aboard == 3 && w.CratesHeld == 1 && w.OwedTo(carter) == 9 && !w.Shuns(carter), "a quiet theft");
        // It weighs, and no sword will carry it.
        w.Realm = Realm.Foundation; w.RehearseQi(); if (w.HasCircuit) Equal("ride_laden", w.ToggleRide(), "flies with a crate"); float Walk() { Vec2 a = w.PlayerPos; f.Autopilot = x => new PlayerInput { AimPoint = x.PlayerPos + new Vec2(0, 1), Move = new Vec2(0, -1) }; for (int i = 0; i < 50; i++) f.Update(0.01); f.Autopilot = Idle; return Vec2.Distance(a, w.PlayerPos); }
        Vec2 open = OpenGround(w); Stand(f, open); float slow = Walk(); Item box = w.Bag.Find(i => i.Def.Cargo); Give(f, World.CarryStrap); Stand(f, open); float eased = Walk(); Check(slow < eased * 0.9f, "it weighs nothing: " + slow + " " + eased);
        f.Press(GameAction.Inventory); f.PointAt(box); Whole(f.DetailOf(box)); f.UsePicked(); Equal(f.T("ui.bag.cargo"), f.Message, "ate it"); f.Press(GameAction.Back);
        // In front of him it is theft to his face; giving it back mends it.
        AtCartOf(f, false); f.Press(GameAction.Interact); Choose(f, "ui.haul.do_take"); CloseBoard(f); Check(w.Shuns(carter) && w.CratesHeld == 2 && w.OwedTo(carter) == 18, "he looked away"); Check(!w.CanTakeOff, "three on one back");
        Check(!Asked("talk.ask.escort"), "takes a thief along"); int aboard = w.Aboard; Whole(AskCarter(f, "talk.ask.give_back")); Check(w.CratesHeld == 0 && w.Aboard == aboard + 2 && !w.Shuns(carter) && w.OwedTo(carter) == 0, "not made good"); Check(Asked("talk.ask.escort"), "still angry");
        // Paid for later, when the cart is long gone.
        AtCartOf(f); f.Press(GameAction.Interact); Choose(f, "ui.haul.do_take"); CloseBoard(f); w.PassDays(3); w.Coins = 50; Calm(w); Check(w.TheftKnown(carter, carter) == "missing", "nobody counts"); Whole(AskCarter(f, null)); Whole(AskCarter(f, "talk.ask.pay_back")); Equal(41, w.Coins, "the price"); Equal(0, w.OwedTo(carter), "still owes");
        bool Asked(string key) { Vec2 side = new Vec2(-w.CartHeading.Y, w.CartHeading.X); Stand(f, w.PersonOf(carter).Position + side * 0.7f); f.Press(GameAction.Interact); bool is_ = Offers(f, key); CloseBoard(f); return is_; }
    }
    static Vec2 OpenGround(World w) { var r = new Random(4); for (; ; ) { var at = new Vec2((float)r.NextDouble() * 80 + 8, (float)r.NextDouble() * 40 + 8); if (w.LandMap.Ground.Solid.All(c => Geometry.DistancePointSegment(c.Position, at, at - new Vec2(0, 4)) > c.Radius + 0.6f) && (w.Cart == CartPhase.Done || Vec2.Distance(at, w.CartPos) > 12)) return at; } }

    static void HaulStory()
    {
        foreach (string end in new[] { "told", "quiet", "shared" })
        {
            GameFlow f = Road(); World w = f.World; string carter = w.CarterId; void Camp() { Visit(f, Place.Plain); Calm(w); Stand(f, w.CampAt + new Vec2(0, -0.5f)); Equal("camp", w.WildThing, "at the camp"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); }
            void Cart_() { if (w.Place != Place.Plain) Visit(f, Place.Plain); NextRun(f, w.Cargo.Id == "cargo.salt" ? "cargo.rice" : "cargo.salt"); }
            foreach (string how in new[] { "told", "quiet", "shared" }) w.SettleHaul(how, carter); Check(!w.HaulSettled, "settled out of turn");
            w.Hear("clue.chalk"); Whole(AskCarter(f, "talk.ask.haul_chalk")); w.Hear("camp_trail"); Equal(f.T("ui.haul.todo_smoke"), f.ErrandLine, "todo"); Stand(f, w.CampAt + new Vec2(0, -0.5f)); Check(w.CampFound && f.Message == f.T("ui.haul.camp_found"), "walked past it"); Equal(f.T("ui.haul.todo_camp"), f.ErrandLine, "todo");
            f.Press(GameAction.Interact); Choose(f, "ui.haul.camp.do_ask"); CloseBoard(f); Camp(); Choose(f, "ui.haul.camp.do_odd"); CloseBoard(f);
            for (int i = 0; i < 3; i++) { Give(f, "cargo.rice"); Camp(); Check(f.TalkOptions.Count <= 6, "too many"); Choose(f, "ui.haul.camp.do_give"); Equal(f.T(i == 2 ? "ui.haul.camp.enough" : "ui.haul.camp.given"), f.TalkLine, "crate " + i); CloseBoard(f); if (i == 0 && end == "quiet") break; }
            int coins = w.Coins;
            if (end == "told") { Out2(f, Place.Town); Whole(AskTown(f, "captain", "talk.ask.haul_tell")); Equal(coins + 20, w.Coins, "the reward"); }
            else { Cart_(); Whole(AskCarter(f, "talk.ask.haul_camp")); Equal(f.T("ui.haul.todo_choose"), f.ErrandLine, "todo"); Vec2 side = new Vec2(-w.CartHeading.Y, w.CartHeading.X); Stand(f, w.PersonOf(carter).Position + side * 0.7f); f.Press(GameAction.Interact); Equal(end == "shared", Offers(f, "talk.ask.haul_share"), "what he can be asked"); CloseBoard(f); Whole(AskCarter(f, end == "quiet" ? "talk.ask.haul_quiet" : "talk.ask.haul_share")); Check(w.Bag.Exists(i => i.Def.Id == (end == "quiet" ? World.ChalkCharm : World.CarryStrap)), "nothing to remember it by"); }
            Check(w.Heard.Contains("haul_end." + end) && w.HaulSettled, "not settled"); foreach (string how in new[] { "told", "quiet", "shared" }) w.SettleHaul(how, carter); Equal(1, w.Heard.Count(h => h.StartsWith("haul_end.")), "two endings");
            Cart_(); Equal(f.T("talk.carter." + end), AskLine(), "what he says now"); Whole(AskCarter(f, "talk.ask.haul_odd")); Equal(end == "shared" ? 3 : 4, w.Aboard, "loaded"); string AskLine() { AskCarter(f, null); return AskCarter(f, null); }
            AskCarter(f, "talk.ask.escort"); int hp = w.PlayerHp; coins = w.Coins; bool fought = false; Drive(f, x => { fought |= x.InTrial; return Beside(x); }, x => x.Cart == CartPhase.Done); Check(!fought, "they still come with sticks after " + end); Equal(coins + 3 * (end == "told" ? 4 : 3), w.Coins, "the pay after " + end);
            Camp(); Equal(f.T("ui.haul.camp." + end), f.TalkLine, "the camp"); Equal(end != "told", Offers(f, "ui.haul.camp.do_ask"), "somebody to ask"); Choose(f, "ui.haul.camp.do_odd"); CloseBoard(f); if (end != "told") { Camp(); Choose(f, "ui.haul.camp.do_ask"); CloseBoard(f); }
        }
    }

    static void HaulYears()
    {
        foreach (int years in new[] { 1, 10, 100 })
            foreach (string end in new[] { null, "told", "quiet", "shared" })
            {
                GameFlow f = Inside("t0", Kind); World w = f.World; foreach (string h in new[] { "clue.chalk", "camp_found", "camp_odd" }) w.Hear(h); w.CampCrates = 3; if (end != null) w.Hear("haul_end." + end);
                ShutDoor(f, years, false); CloseBoard(f); foreach (GoodDef g in w.Carting.Goods) Check(w.StockOf(g) >= 0 && w.StockOf(g) <= 10, "a shelf after years"); Check(w.HaulRun == w.Day / 3 && w.Cart == CartPhase.Waiting && w.Aboard == (end == "shared" ? 3 : 4), "no cart after " + years);
                w.Slain[Place.Slope] = w.Day; w.Slain[Place.Forest] = w.Day; Go(f, Place.Slope); Go(f, Place.Plain); Calm(w); while (w.Cart != CartPhase.Waiting) w.PassDays(1); Calm(w); w.Coins = 100;
                Check(years != 100 || w.IsHeir(w.CarterId), "he is a hundred and fifty"); for (int i = 0; i < 7; i++) { if (w.Cart != CartPhase.Waiting) { do w.PassDays(1); while (w.Cart != CartPhase.Waiting); } Calm(w); Vec2 side = new Vec2(-w.CartHeading.Y, w.CartHeading.X); Frames(f, 1); Stand(f, w.PersonOf(w.CarterId).Position + side * 0.7f); f.Press(GameAction.Interact); Whole(f.TalkLine); Check(f.TalkOptions.Count > 0 && f.TalkOptions.Count <= 6, "options"); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); f.Press(GameAction.Choice1 + i % f.TalkOptions.Count); if (f.Screen == GameScreen.Talk) Whole(f.TalkLine); CloseBoard(f); }
                if (w.IsHeir(w.CarterId) && end == null && !w.HaulSettled) { NextRun(f, "cargo.salt"); if (!w.Heard.Contains("carter_owned")) Whole(AskCarter(f, "talk.ask.haul_camp")); Whole(AskCarter(f, "talk.ask.haul_share")); Check(w.HaulShared, "nothing to be done after years"); }
            }
    }

    static void HaulWords()
    {
        GameFlow f = Started(); World w = f.World;
        foreach (string k in new[] { "met", "raid", "fell", "lost", "trail", "fighter_left", "over_whole", "over_less", "robbed_left", "robbed_quiet", "paid", "arrived_late", "arrived_seen", "picked", "chalk", "full", "smoke", "camp" }) Whole(f.T("ui.haul." + k));
        foreach (GoodDef g in w.Carting.Goods) { Whole(f.T("talk." + g.Seller + ".crate_bought")); Whole(f.T("talk." + g.Buyer + ".crate_sold")); } foreach (string k in new[] { "chalk", "owned", "share", "keep", "odd", "news", "escort" }) { Whole(f.T("talk.carter." + k)); Whole(f.T("talk.heir.haul_" + k)); }
        foreach (string k in new[] { "talk.fence.crate_sold", "talk.heir.crate_sold", "talk.heir.crate_bought", "talk.captain.haul_told", "talk.theft.carter", "talk.missing.carter", "talk.heir.carter", "ui.foe.bandit", "ui.foe.bandit.hint", "ui.foe.bandit.gone", "ui.shade.beast.bandit", "ui.refused.ride_laden" }) Whole(f.T(k));
        var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        var want = new[] { "haul_ox", "haul_ox_1", "haul_ox_up", "haul_ox_down", "haul_cart", "haul_cart_1", "haul_cart_end", "haul_crate", "haul_camp", "haul_camp_left", "haul_odd" }.Concat(w.Carting.Goods.Select(g => w.Goods.Find(g.Id).Icon)).Where(n => !drawn.Contains(n)).ToList(); Check(want.Count == 0, "not drawn: " + string.Join(", ", want));
        for (int i = 0; i < 3; i++) Check(VanDao.Cast.Knows(VanDao.Wardrobe.Runner(i)), "nobody can paint runner " + i); Check(VanDao.Cast.Knows(VanDao.Wardrobe.Bandit) && VanDao.Cast.Knows(VanDao.Wardrobe.Of("carter").Look), "nobody can paint them");
        string json = Data().Folk, goods = Data().Items;
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"from\": \"Coast\", \"to\": \"Town\"", "\"from\": \"Coast\", \"to\": \"Coast\"", "a road to where it starts"); Bad("\"from\": \"Coast\", \"to\": \"Town\"", "\"from\": \"Cave\", \"to\": \"Town\"", "a cart in a cave"); Bad("\"buyer\": \"healer\"", "\"buyer\": \"king\"", "nobody waits for it"); Bad("\"waitMs\": 25000", "\"waitMs\": 25001", "half a tick"); Bad("\"id\": \"cargo.rice\"", "\"id\": \"cargo.salt\"", "twice the same"); Bad("\"loadPercent\": 14", "\"loadPercent\": 60", "nobody could walk"); Bad("\"id\": \"bandit\"", "\"id\": \"bandits\"", "nobody to hold it up"); Bad("\"trade\": \"carter\"", "\"trade\": \"carder\"", "nobody drives");
        Throws<DataException>(() => ItemCatalog.Parse(goods.Replace("\"id\": \"cargo.salt\"", "\"id\": \"cargo.silk\""), tuning, Folk()), "a crate nobody carries"); Throws<DataException>(() => ItemCatalog.Parse(goods, tuning, FolkCatalog.Parse(json.Replace("\"moves\": [\"heal.powder\"]", "\"moves\": [\"heal.gold\"]"), tuning, Words())), "moves the price of nothing");
    }

    /// <summary>Whoever took a crate off a cart could never save again: he keeps no shelf, and the reader would not hear of him.</summary>
    static void HaulTheftSaved() => WithStore(store =>
    {
        GameFlow f = Road("cargo.salt", "w1", store.MainPath); World w = f.World; string carter = w.CarterId;
        AtCartOf(f); f.Press(GameAction.Interact); Choose(f, "ui.haul.do_take"); CloseBoard(f); int owed = w.OwedTo(carter); Check(owed > 0, "nothing taken"); w.RehearseStand(w.LandMap.Ground.Gates[Place.Landing]); Settle(f); w.GreatHere.At = Vec2.Zero;
        f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving with a crate on the back"); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading");
        Check(f.World.OwedTo(carter) == owed && f.World.CratesHeld == 1, "what is owed");
        string text = File.ReadAllText(store.MainPath); Check(text.Contains(carter), "he is in it"); Throws<DataException>(() => SaveCodec.Read(text.Replace("\"ownerId\": \"" + carter, "\"ownerId\": \"npc.nobody"), tuning, wind, WithArts(), Words()), "owed to nobody");
    });

    static void HaulSaved() => WithStore(store =>
    {
        // Written by the version before the cart, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v20.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World;
        Check(w.AtPlain && w.Day == 8 && w.Coins == 31 && w.Toxin == 1 && w.ExploreCount == 229 && w.LandMap.Ground.Solid.Count == 176 && Vec2.Distance(w.PlayerPos, new Vec2(3.97f, 8.68f)) < 0.01f, "the old save lost something: " + w.Place + " " + w.Day + " " + w.Coins + " " + w.Toxin + " " + w.ExploreCount + " " + w.PlayerPos);
        Check(w.CratesHeld == 0 && w.Stock.Count == 0 && w.CampCrates == 0 && w.StockOf(w.Carting.Goods[0]) == 5, "crates out of nowhere"); Frames(f, 2); Check(w.Cart != CartPhase.Done && w.HaulRun == 2 && w.PersonOf(w.CarterId) != null, "no cart in an old world");
        void Again(string where) { CloseBoard(f); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where + ": " + f.Message); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        NextRun(f, "cargo.salt"); AskCarter(f, "talk.ask.escort"); Drive(f, Beside, x => x.CartAlong > 8); float along = w.CartAlong; Again("on the road"); Check(w.Escorting && w.Cart == CartPhase.Rolling && Math.Abs(w.CartAlong - along) < 0.5f && w.Aboard == 4, "the road after loading");
        Drive(f, Beside, x => x.RaidOn); f.Press(GameAction.Save); Check(f.Message != f.T("ui.save.done"), "saved in the middle of it"); Drive(f, x => { Runner r = x.Runners.Where(q => !q.Gone && (q.Carries || !q.Leaving)).OrderBy(q => Vec2.Distance(q.Position, x.PlayerPos)).FirstOrDefault(); return r == null ? Idle(x) : Towards(x, r.Position + r.Facing * 0.6f); }, x => !x.RaidOn);
        Frames(f, 2); Check(w.Loose.Count > 0 && w.Cart == CartPhase.Standing, "nothing dropped"); int loose = w.Loose.Count; Give(f, "cargo.medicine"); w.Stock["cargo.rice"] = 2; w.CampCrates = 2; Again("with crates in the grass"); Check(w.Loose.Count == loose && w.Cart == CartPhase.Standing && w.CratesHeld == 1 && w.StockOf(w.Carting.Good("cargo.rice")) == 2 && w.CampCrates == 2, "after loading");
        string json = File.ReadAllText(store.MainPath); void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"cart\": \"Standing\"", "\"cart\": \"Raided\"", "in the middle of a raid"); Bad("\"cargo.rice\": 2", "\"cargo.rice\": 200", "a full shelf"); Bad("\"cargo.rice\": 2", "\"cargo.silk\": 2", "a shelf of nothing"); Bad("\"aboard\": " + w.Aboard, "\"aboard\": 4", "more crates than there were"); Bad("\"run\": " + w.HaulRun, "\"run\": 900", "a run that has not come");
    });
}
