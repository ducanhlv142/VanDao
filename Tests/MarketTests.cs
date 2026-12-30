using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

/// <summary>The market under the cellar.</summary>
static partial class CoreTests
{
    static GameFlow OnStairs(string seed = "w1", string save = "no-such-folder/slot.json") { GameFlow f = Streets(seed, save); f.World.Coins = 200; AtCellar(f); return f; }
    static void AtCellar(GameFlow f) { Quiet(f); At(f, TownHour.Night); f.World.RehearseStand(f.World.LandMap.Ground.Points[TownDef.Cellar]); Frames(f, 1); }
    static GameFlow DownThere(MarketMask mask = MarketMask.Fox, string seed = "w1") { GameFlow f = OnStairs(seed); f.World.RehearseMarket(mask); Frames(f, 1); return f; }
    static void To(GameFlow f, string point) { f.World.RehearseStand(point == "door" ? World.MarketDoor : f.World.Map(Place.Market).Points[point]); Frames(f, 1); Equal(point, f.World.MarketThing, "in reach"); Equal(GameScreen.Play, f.Screen, "a board in the way of " + point); Whole(f.InteractPrompt); f.Press(GameAction.Interact); }
    static void RunSaleOut(GameFlow f, Func<World, int> hand = null) { World w = f.World; for (int i = 0; i < 40000 && w.SaleOn; i++) { int does = hand == null ? 0 : hand(w); if (does > 0) w.Bid(does > 1); w.Tick(default); } Equal(SalePhase.Over, w.Night.Phase, "it ends"); }

    static void MarketWay()
    {
        GameFlow f = OnStairs(); World w = f.World; Check(w.CanGoDown, "at the trapdoor"); f.Press(GameAction.Interact);
        if (w.WildThing != TownDef.Cellar) throw new Exception("no cellar: " + w.WildThing);
        Say(f, "ui.market.lift"); Equal(4, f.TalkOptions.Count, "three masks and one's own face"); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); f.TalkOptions[0].Pick(); Frames(f, 1);
        Check(w.AtMarket && w.Night.Mask == MarketMask.Fox && w.Night.Guests.Count == 5 && w.Night.Lots.Count == 3 && !w.IsSafePoint, "down there"); Whole(f.Message); Whole(f.MarketLine); Whole(f.ErrandLine);
        f.Press(GameAction.Save); Equal(f.T("ui.save.market"), f.Message, "no saving"); f.Press(GameAction.Map); Whole(f.TalkLine); f.Press(GameAction.Back);
        f.Press(GameAction.SlotLeft); Frames(f, 2); Equal(PlayerAction.None, w.Action, "no blade down here");
        // It can be walked to everything, and nobody walks through a stall.
        foreach (string p in new[] { "bell", "goods", "stone", "box" }) { To(f, p); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); f.Press(GameAction.Back); Vec2 at = w.Map(Place.Market).Points[p]; var way = new WayFinder(w.Map(Place.Market), w.Floor, tuning.PlayerRadius).Find(World.MarketDoor, at); Check(way.Count > 0 && Vec2.Distance(way[way.Count - 1], at) < 0.4f, "no way to " + p); }
        foreach (MarketGuest g in w.Night.Guests) { w.RehearseStand(g.Seat + new Vec2(0, -0.7f)); Frames(f, 1); Equal("guest." + g.Def.Id, w.MarketThing, "somebody sits here"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); f.Press(GameAction.Back); }
        // Up before the bell: still night, and the same night down there again.
        string lots = string.Join(",", w.Night.Lots.Select(l => l.Def.Id + l.Base)), guests = string.Join(",", w.Night.Guests.Select(g => g.Def.Id + g.Purse)); int day = w.Day; To(f, "door"); Say(f, "ui.market.up"); Frames(f, 1);
        Check(w.InTown && w.Hour == TownHour.Night && w.Day == day && w.Night == null && w.MarketNights == 0 && Vec2.Distance(w.PlayerPos, w.LandMap.Ground.Points[TownDef.Cellar]) < w.Town.Porch, "up again"); w.GoDown(MarketMask.Ogre); Equal(lots, string.Join(",", w.Night.Lots.Select(l => l.Def.Id + l.Base)), "the same things"); Equal(guests, string.Join(",", w.Night.Guests.Select(g => g.Def.Id + g.Purse)), "the same guests");
        To(f, "bell"); Say(f, "ui.market.bell.begin"); Check(w.SaleOn, "it begins"); w.GoUp(); Check(w.AtMarket, "nobody leaves in the middle"); RunSaleOut(f); Shut(f); To(f, "door"); Say(f, "ui.market.up"); Frames(f, 1);
        Check(w.InTown && w.Hour == TownHour.Day && w.Day == day + 1 && w.MarketNights == 1, "it is morning"); w.GoDown(MarketMask.Fox); Check(!w.AtMarket, "by day there is no market");
        // Other nights, other things.
        var nights = new HashSet<string>(); for (int i = 0; i < 12; i++) { AtCellar(f); w.RehearseMarket(MarketMask.Blank); nights.Add(string.Join(",", w.Night.Lots.Select(l => l.Def.Id))); w.GoUp(); w.PassDays(1); } Check(nights.Count >= 8, "always the same: " + nights.Count);
    }

    static void MarketSale()
    {
        GameFlow f = DownThere(); World w = f.World; w.BeginSale(); MarketNight n = w.Night; Whole(f.ErrandLine); Check(!w.CanBid(false), "not while it is shown"); while (n.Phase == SalePhase.Show) w.Tick(default); Equal(SalePhase.Open, n.Phase, "open");
        int coins = w.Coins, price = w.NextPrice(); Equal(n.Lot.Base, price, "the first price"); w.Bid(false); Check(n.Leader == World.PlayerId && n.Price == price && !w.CanBid(false) && w.Coins == coins, "nothing is paid yet");
        foreach (MarketGuest g in n.Guests) g.Limit = 0; w.Tick(default); int calls = 0; for (int i = 0; i < 2000 && n.Phase == SalePhase.Open; i++) { w.Tick(default); calls += w.Events.Count(e => e.Kind == EventKind.MarketCall); } Check(calls == 2 && n.Lot.Winner == World.PlayerId && w.Coins == coins - price && w.Bag.Count(x => x.Def == n.Lot.Def) >= n.Lot.Count, "three calls and it is mine"); Check(w.Bag.Exists(x => x.How == "auction"), "how it came"); Whole(f.T("item.how.auction"));
        // Leaping cools some and heats others. The bid after the second call shakes the cool ones.
        while (n.Phase != SalePhase.Open) w.Tick(default); foreach (MarketGuest g in n.Guests) { g.Purse = 1000; g.Limit = 500; } int before = n.Lot.Base; w.Bid(true); Check(n.Price > before + 1, "a leap"); foreach (MarketGuest g in n.Guests) Equal(500 * (100 + (g.Def.Hot ? w.Market.LeapHot : -w.Market.LeapCool)) / 100, g.Limit, g.Def.Id);
        n.Leader = n.Guests[0].Def.Id; n.Calls = 2; foreach (MarketGuest g in n.Guests) g.Limit = 500; w.Bid(false); foreach (MarketGuest g in n.Guests) Equal(g.Def.Hot ? 500 : 500 * (100 - w.Market.LateCool) / 100, g.Limit, "late");
        // Nobody can bid what they have not got.
        n.Leader = null; w.Coins = 0; Check(!w.CanBid(false), "with an empty purse"); w.Bid(false); Check(n.Leader == null, "a bid out of nothing");
        // What a face tells. A fox is not fooled.
        n.Mask = MarketMask.Fox; foreach (MarketGuest g in n.Guests) { g.Limit = 0; Equal(0, w.SignOf(g), "out"); g.Limit = 1000; Equal(2, w.SignOf(g), "wants it"); } n.Mask = MarketMask.Ogre; foreach (MarketGuest g in n.Guests) Equal(g.Def.Bluffs ? 0 : 2, w.SignOf(g), g.Def.Id);
        // A blank face pays more, an ogre is feared.
        n.Mask = MarketMask.Blank; Equal(22, w.CostOf(20), "a tenth more"); n.Mask = MarketMask.Fox; Equal(20, w.CostOf(20), "no more than said");
        int Limits(MarketMask m) { GameFlow x = DownThere(m); x.World.BeginSale(); return x.World.Night.Guests.Sum(g => g.Limit); } Check(Limits(MarketMask.Ogre) < Limits(MarketMask.Fox), "nobody is afraid");
    }

    /// <summary>What hands of different patience pay, over many nights.</summary>
    static void MarketFair()
    {
        int won = 0, paid = 0, worth = 0, lots = 0, alone = 0, longest = 0;
        for (int k = 0; k < 40; k++)
        {
            GameFlow f = DownThere(MarketMask.Fox, "fair" + k % 8); World w = f.World; w.Day += k * 3; w.GoUp(); w.RehearseMarket(MarketMask.Fox); w.Coins = 300; w.BeginSale(); long from = w.TimeMs;
            RunSaleOut(f, x => x.Night.Phase == SalePhase.Open && x.Night.Leader != null && x.NextPrice() <= x.Night.Lot.Worth && x.TimeMs - x.Night.LastBidMs > 900 ? 1 : 0); longest = Math.Max(longest, (int)(w.TimeMs - from));
            foreach (MarketLot l in w.Night.Lots) { lots++; if (l.Winner == World.PlayerId) { won++; paid += l.Price; worth += l.Worth; } else if (l.Winner == "none") alone++; }
        }
        Check(won > lots / 5 && won < lots * 4 / 5, "won " + won + " of " + lots); Check(paid > worth * 6 / 10 && paid <= worth, "paid " + paid + " for " + worth); Check(alone < lots / 5, "nobody wanted " + alone); Check(longest < 150000, "it drags on: " + longest);
        Console.WriteLine($"      {won}/{lots} lots, {paid} for {worth}, {alone} unwanted, longest {longest / 1000} s");
    }

    static void MarketThings()
    {
        // What was lost comes back, what was bought does not.
        GameFlow f = DownThere(); World w = f.World; w.Coins = 0; w.BeginSale(); RunSaleOut(f); MarketLot lost = w.Night.Lots.First(l => l.Def.Slot != null && l.Winner != "none"); Check(w.MarketGone[lost.Def.Id].Guest == lost.Winner && w.MarketGone[lost.Def.Id].Day == w.Day + w.Market.AwayDays, "somebody has it"); w.GoUp();
        bool back = false; for (int i = 0; i < 40; i++) { AtCellar(f); w.RehearseMarket(MarketMask.Blank); if (w.Night.Lots.Exists(l => l.Def == lost.Def)) { Check(w.Day >= w.MarketGone[lost.Def.Id].Day, "too soon"); back = true; } w.GoUp(); w.PassDays(1); } Check(back, "it never comes back");
        var got = new HashSet<string>(); for (int i = 0; i < 40; i++) { AtCellar(f); w.RehearseMarket(MarketMask.Blank); foreach (MarketLot l in w.Night.Lots) if (l.Def.Slot != null) Check(!got.Contains(l.Def.Id), l.Def.Id + " twice"); w.Coins = 9000; w.BeginSale(); RunSaleOut(f, x => x.Night.Phase == SalePhase.Open && x.Night.Leader != World.PlayerId ? 1 : 0); foreach (MarketLot l in w.Night.Lots) if (l.Winner == World.PlayerId && l.Def.Slot != null) got.Add(l.Def.Id); w.GoUp(); Check(w.Tail == null, "nobody remembers a blank face"); }
        Equal(w.Market.Rare.Count, got.Count, "all of them, in the end");
        // Selling without questions, and through the bell.
        f = DownThere(); w = f.World; Item stolen = w.Gain("ring.buffalo", "stolen", w.FenceId); int coins = w.Coins; To(f, "goods"); Check(f.TalkOptions.Count > 1, "something to sell"); f.TalkOptions.FirstOrDefault(o => o.Text.StartsWith(f.NameOf(stolen.Def))).Pick(); Whole(f.TalkLine); int pays = w.CounterPays(stolen); f.TalkOptions[0].Pick(); Check(w.Coins == coins + pays && !w.Bag.Contains(stolen) && w.MarketGone.ContainsKey("ring.buffalo"), "sold"); Whole(f.Message);
        Item worn = w.Gain("head.hat", "found", null); w.PutOn(worn); Check(w.WhyNotOffer(worn) != null && !w.SellQuietly(worn) && w.WhyNotOffer(w.Bag.Find(i => i.Def.Slot == GearSlot.Weapon)) != null, "off the head");
        Item mine = w.Gain("belt.keys", "found", null); Check(w.PutUp(mine) && !w.CanPutUp && !w.Bag.Contains(mine), "put up"); To(f, "bell"); Whole(f.TalkLine); f.Press(GameAction.Back); coins = w.Coins = 500; w.BeginSale(); RunSaleOut(f); MarketLot l0 = w.Night.Lots.Last(); Check(l0.Mine == mine, "it is called last"); if (l0.Winner == "none") Check(w.Bag.Contains(mine), "back again"); else Equal(coins + l0.Price - (l0.Price * 10 + 99) / 100, w.Coins, "less the fee");
        f = DownThere(); w = f.World; mine = w.Gain("belt.keys", "found", null); w.PutUp(mine); w.Coins = 500; w.BeginSale(); foreach (MarketGuest g in w.Night.Guests) g.Purse = 0; RunSaleOut(f, x => x.Night.Phase == SalePhase.Open && x.Night.Lot.Mine != null && x.Night.Leader == null ? 1 : 0); Check(w.Bag.Contains(mine) && w.Coins == 500 - (w.Night.Lots.Last().Price * 10 + 99) / 100, "one's own thing costs the fee");
    }

    static void MarketStones()
    {
        GameFlow f = DownThere(); World w = f.World; MarketDef d = w.Market; int coins = w.Coins; To(f, "stone"); Equal(d.Stones.Count + 1, f.TalkOptions.Count, "three to choose from"); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); f.TalkOptions[1].Pick(); Equal(GameScreen.Stone, f.Screen, "on the bench"); StoneCut s = w.Night.Stone; Check(w.Coins == coins - d.Stones[1].Cost, "paid"); Whole(f.StoneNote);
        int open = Enumerable.Range(0, s.Cells).Single(s.IsOpen); Check(!s.IsJade(open) && s.Around(open) > 0, "a window with something to see"); Equal(s.Size, Enumerable.Range(0, s.Cells).Count(s.IsJade), "one lump");
        int stone = Enumerable.Range(0, s.Cells).First(i => !s.IsJade(i) && !s.IsOpen(i)), jade = Enumerable.Range(0, s.Cells).First(s.IsJade); f.ChipStone(stone); Check(s.IsOpen(stone) && s.Strokes == s.Def.Strokes - 1 && s.Broken == 0, "dust"); Whole(f.StoneNote); f.MarkStone(jade); f.ChipStone(jade); Check(!s.IsOpen(jade), "the ink keeps the chisel off"); Whole(f.StoneNote); f.MarkStone(jade); f.ChipStone(jade); Check(s.Broken == 1 && s.ShowsJade(jade), "a crack"); Whole(f.StoneNote);
        f.PointStone(0); foreach (GameAction a in new[] { GameAction.Next, GameAction.Down, GameAction.Prev, GameAction.Up }) f.Press(a); Equal(0, f.StoneCell, "round and back"); f.Press(GameAction.Up); Equal(0, f.StoneCell, "not off the edge"); f.Press(GameAction.Back); Equal(GameScreen.Play, f.Screen, "left lying"); f.Press(GameAction.Interact); Equal(GameScreen.Stone, f.Screen, "it is still there");
        foreach (int i in Enumerable.Range(0, s.Cells)) if (s.IsJade(i)) f.MarkStone(i); coins = w.Coins; f.SawStone(); Check(s.Sawn && !s.Clean && w.Coins == coins + s.Coins && s.Coins > 0, "sawn"); Whole(f.StoneNote); f.SawStone(); Equal(GameScreen.Play, f.Screen, "done");
        int cut = 1; while (w.CanBuyStone(d.Stones[0])) { w.BuyStone(d.Stones[0]); s = w.Night.Stone; foreach (int i in Enumerable.Range(0, s.Cells)) if (s.IsJade(i)) w.MarkStone(i); w.SawStone(); Check(s.Clean && s.Coins >= 2 * s.Def.Cost * d.GradeLeast / 100, "a perfect cut: " + s.Coins); cut++; } Equal(d.StonesPerNight, cut, "tired eyes"); To(f, "stone"); Whole(f.TalkLine); f.Press(GameAction.Back); w.GoUp(); w.RehearseMarket(MarketMask.Fox); Equal(0, w.StonesLeft, "still tired");
        // Guessing loses, thinking gains.
        int[] back = new int[3]; int spent = 0, clean = 0; const int Stones = 300;
        for (int k = 0; k < Stones; k++)
        {
            StoneDef def = d.Stones[k % 3]; spent += def.Cost; StoneCut a = new StoneCut(d, def, new StableRandom("stones", "k", "" + k)), b = new StoneCut(d, def, new StableRandom("stones", "k", "" + k)), c = new StoneCut(d, def, new StableRandom("stones", "k", "" + k));
            ThinkStone(a, d); a.Saw(d.StonePercent); back[0] += a.Coins; if (a.Clean) clean++;
            var r = new StableRandom("stones", "guess", "" + k); for (int i = 0; i < 6; i++) b.Mark(r.Next(b.Cells)); b.Saw(d.StonePercent); back[1] += b.Coins; c.Saw(d.StonePercent); back[2] += c.Coins;
        }
        Console.WriteLine($"      stones: {spent} spent, thinking {back[0]}, guessing {back[1]}, {clean} of {Stones} clean"); Check(back[0] > spent * 11 / 10 && back[0] < spent * 2, "thinking brings " + back[0] + " of " + spent); Check(back[1] < spent / 2 && back[2] == 0, "guessing brings " + back[1]);
    }
    /// <summary>A hand that weighs every closed cell by its open neighbours and chips where it learns most without hurting much.</summary>
    static void ThinkStone(StoneCut s, MarketDef d)
    {
        double[] Odds()
        {
            // A few rounds of sharing out what every number still wants among the closed cells round it.
            var p = new double[s.Cells]; double mean = (s.Def.Least + s.Def.Most) / 2.0 / s.Cells; for (int i = 0; i < p.Length; i++) p[i] = s.IsOpen(i) ? s.ShowsJade(i) ? 1 : 0 : mean;
            for (int round = 0; round < 60; round++) for (int i = 0; i < p.Length; i++)
            {
                if (!s.IsOpen(i)) continue; int x = i % s.Wide, y = i / s.Wide; double sum = 0; var near = new List<int>(); for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int u = x + dx, v = y + dy; if (dx == 0 && dy == 0 || u < 0 || v < 0 || u >= s.Wide || v >= s.High) continue; int j = v * s.Wide + u; if (s.IsOpen(j)) sum -= s.ShowsJade(j) ? 1 : 0; else { near.Add(j); sum -= p[j]; } }
                sum += s.Around(i); if (near.Count == 0) continue;
                foreach (int j in near) p[j] = Math.Max(0, Math.Min(1, sum > 0 ? p[j] + sum * (1 - p[j]) / Math.Max(0.01, near.Sum(q => 1 - p[q])) * 0.8 : p[j] + sum * p[j] / Math.Max(0.01, near.Sum(q => p[q])) * 0.8));
            }
            return p;
        }
        while (s.Strokes > 0)
        {
            double[] p = Odds(); int best = -1; double most = 0;
            for (int i = 0; i < p.Length; i++) { if (s.IsOpen(i) || p[i] > 0.3) continue; double near = 0; for (int j = 0; j < p.Length; j++) if (!s.IsOpen(j) && j != i && Math.Abs(j % s.Wide - i % s.Wide) <= 1 && Math.Abs(j / s.Wide - i / s.Wide) <= 1) near += p[j] * (1 - p[j]); double good = near - p[i] * 2; if (good > most) { most = good; best = i; } }
            if (best < 0) break; s.Chip(best);
        }
        double[] at = Odds(); for (int i = 0; i < at.Length; i++) if (!s.IsOpen(i) && at[i] > 0.5) s.Mark(i);
    }

    static void LeaveThem(World w) { for (int i = 0; i < 400 && w.Road != null; i++) { w.RehearseStand(w.Road.At + new Vec2(w.Road.At.X > w.Floor.X / 2 ? -60 : 60, 0)); w.Tick(default); } Check(w.Road == null, "they stay"); }
    static void MarketRoad()
    {
        // Somebody hot was beaten.
        GameFlow f = OnRoad("market1"); World w = f.World; w.Coins = 100; Item thing = w.Gain("ring.cateye", "auction", null); w.MarketGot.Add("ring.cateye"); MarketTail T(bool mine) => new MarketTail { Guest = "tiger", Item = "ring.cateye", Price = 20, Day = w.Day, Mine = mine };
        void Meet(bool mine) { HushAll(f); w.PlayerHp = w.MaxHp; w.RehearseStand(OpenRoadSpot(w)); w.RehearseTail(T(mine), w.PlayerPos + new Vec2(3, 0)); w.RehearseStand(w.Road.People[0].Position + new Vec2(0, -1.1f)); Frames(f, 1); Greet(f); Whole(f.T(w.Road.Act.Text + ".bark")); }
        void Beat() { for (int i = 0; i < 900 && w.ShadeHp > 0 && w.Hunted; i++) { w.PlayerHp = w.MaxHp; w.RehearseStand(w.ShadePos + new Vec2(-1, 0)); f.AimPoint = w.ShadePos; f.Press(GameAction.SlotLeft); Frames(f, 2); } HearOut(f); f.Press(GameAction.Back); }
        int count = w.RoadCount; Meet(false); Pick(f, "pay"); Check(w.Coins == 90 && w.Bag.Contains(thing) && w.Tail == null && w.RoadCount == count, "paid off"); Whole(f.TalkLine); f.Press(GameAction.Back); w.RehearseStand(new Vec2(5, 5)); LeaveThem(w);
        Meet(false); Pick(f, "fight"); Check(w.RoadDuelling && w.Foe.Id == World.MaskFoe, "blades"); Beat(); Check(w.Bag.Contains(thing) && w.Tail == null, "kept"); LeaveThem(w);
        Meet(false); Pick(f, "fight"); for (int i = 0; i < 6000 && w.RoadPlaying; i++) { w.PlayerHp = 1; w.RehearseStand(w.ShadePos + new Vec2(-0.9f, 0)); Frames(f, 1); } HearOut(f); f.Press(GameAction.Back); Check(!w.Bag.Contains(thing) && w.MarketGone["ring.cateye"].Guest == "tiger" && !w.MarketGot.Contains("ring.cateye"), "taken, and it will be sold again"); LeaveThem(w);
        // After somebody who won.
        Meet(true); Pick(f, "leave"); Check(w.Tail == null && !w.Bag.Exists(i => i.Def.Id == "ring.cateye"), "let go"); f.Press(GameAction.Back); LeaveThem(w);
        Meet(true); Pick(f, "buy"); Check(w.Coins == 90 - 26 && w.Bag.Exists(i => i.Def.Id == "ring.cateye") && w.MarketHush == 0 && !w.MarketGone.ContainsKey("ring.cateye"), "bought"); f.Press(GameAction.Back); LeaveThem(w); w.Bag.RemoveAll(i => i.Def.Id == "ring.cateye");
        Meet(true); Pick(f, "fight"); Beat(); Check(w.Bag.Exists(i => i.Def.Id == "ring.cateye") && w.MarketHush == 20, "taken by force, and the house knows"); LeaveThem(w);
        // It comes by itself, once, within a few days, and is forgotten after that.
        w.Tail = T(false); w.Wayfarers = true; w.RehearseStand(OpenRoadSpot(w)); Vec2 a = w.PlayerPos; for (int i = 0; i < 4000 && w.Road == null; i++) { HushAll(f); w.Tick(new PlayerInput { Move = new Vec2(i / 100 % 2 * 2 - 1, 0) }); } Check(w.Road != null && w.Road.Story.Id == World.MarketStory, "nobody comes"); LeaveThem(w); w.Tail.Day = w.Day - 100; w.Tick(default); Check(w.Tail == null, "forgotten");
        // The door stays shut until it is paid for.
        f = OnStairs(); w = f.World; w.MarketHush = 20; w.Coins = 5; f.Press(GameAction.Interact); Say(f, "ui.market.lift"); Whole(f.TalkLine); w.GoDown(MarketMask.Fox); Check(w.InTown, "shut"); f.Press(GameAction.Back); w.Coins = 30; f.Press(GameAction.Interact); f.TalkOptions[0].Pick(); Check(w.Coins == 10 && w.MarketHush == 0 && f.TalkOptions.Count == 4, "paid at the door");
        // Who waits: only the hot, unless one was an ogre.
        foreach (MarketMask m in new[] { MarketMask.Fox, MarketMask.Ogre, MarketMask.Blank }) { int sore = 0, wins = 0; for (int k = 0; k < 12; k++) { GameFlow g = DownThere(m, "sore" + k); World v = g.World; v.Coins = 900; v.BeginSale(); RunSaleOut(g, x => x.Night.Phase == SalePhase.Open && x.Night.Leader != null && x.Night.Leader != World.PlayerId ? 1 : 0); if (v.Night.Lots.Exists(l => l.Winner == World.PlayerId && l.Def.Slot != null)) wins++; if (v.Tail != null) { sore++; Check(m == MarketMask.Ogre || v.Market.Guest(v.Tail.Guest).Hot, "a cool one waits"); } } Check(wins > 8 && (m == MarketMask.Blank ? sore == 0 : m == MarketMask.Ogre ? sore == wins : sore > 2 && sore < wins), m + ": " + sore + " of " + wins); }
        f = DownThere(); w = f.World; w.Coins = 0; w.BeginSale(); RunSaleOut(f); MarketLot gone = w.Followable[0]; w.RehearseStand(w.Night.Guest(gone.Winner).Seat + new Vec2(0, -0.7f)); Frames(f, 1); f.Press(GameAction.Interact); f.TalkOptions[0].Pick(); Check(w.Tail.Mine && w.Tail.Guest == gone.Winner && w.Followable.Count == 0, "after them"); Whole(f.Message);
    }

    static void MarketBox()
    {
        foreach (bool late in new[] { false, true }) foreach (string end in new[] { "paid", "told", "silent" })
        {
            GameFlow f = DownThere(); World w = f.World; string fence = w.FenceId; if (late) { w.Holdings[fence] = new Holding { PersonId = fence + ".heir1" }; f.Session.Names.Generate(new NameRequest { PersonId = fence + ".heir1", RegionId = "region.ben_tro", GroupId = "market", Gender = Gender.Male }); Check(w.FenceIsOther, "somebody else's mat"); }
            To(f, "box"); Equal(1, f.TalkOptions.Count, "nothing to do about it yet"); Shut(f); To(f, "bell"); Say(f, "ui.market.bell.who"); Whole(f.TalkLine); Shut(f); Check(!w.CanAskOfTally, "half of it"); w.MarketNights = w.Market.BookNights; To(f, "goods"); Say(f, "ui.market.goods.book"); Shut(f); To(f, "box"); Whole(f.TalkLine); Shut(f); w.GoUp(); AtCellar(f);
            Whole(Tell(f, fence, "talk.ask.tally")); Check(w.KnowsBuyer, "she says so"); Shut(f); AtCellar(f); w.RehearseMarket(MarketMask.Fox); w.Coins = 3; if (!late) { To(f, "box"); Equal(3, f.TalkOptions.Count, "too poor for one of them"); Whole(f.TalkLine); Shut(f); w.Coins = 40; }
            To(f, "box"); Equal(4, f.TalkOptions.Count, "three ways"); Say(f, end == "paid" && late ? "ui.market.box.do_late_paid" : "ui.market.box.do_" + end); Equal(end, w.BoxEnd, "ended"); Check(w.Coins == (late ? 3 : end == "paid" ? 4 : 40) && w.Bag.Exists(i => i.Def.Id == (end == "paid" ? w.Market.PaidItem : end == "told" ? w.Market.ToldItem : w.Market.SilentItem)), "what it cost"); Shut(f);
            To(f, "box"); Whole(f.TalkLine); Shut(f); To(f, "bell"); Say(f, "ui.market.bell.who"); Shut(f); w.BeginSale(); RunSaleOut(f); To(f, "bell"); Whole(f.TalkLine); Shut(f); w.GoUp(); AtCellar(f); Whole(Tell(f, fence, "talk.ask.bellman"));
        }
    }
    static void Shut(GameFlow f) { if (f.Screen != GameScreen.Play) f.Press(GameAction.Back); }
    static void Say(GameFlow f, string key) { string start = f.T(key).Split('{')[0]; TalkOption o = f.TalkOptions.FirstOrDefault(x => x.Text.StartsWith(start)) ?? throw new Exception("no " + key + " in " + string.Join(" | ", f.TalkOptions.Select(x => x.Text))); o.Pick(); }

    static void MarketSaved() => WithStore(store =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v39.json"), store.MainPath, true); // written by the version before
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.InTown && w.Coins == 41 && w.MarketNights == 0 && w.Tail == null && w.MarketGone.Count == 0, "as it was");
        w.MarketNights = 3; w.MarketHush = 17; w.MarketGot.Add("ring.cateye"); w.MarketGone["robe.sevenowners"] = new MarketAway { Guest = "owl", Day = w.Day + 4 }; w.MarketGone["ring.buffalo"] = new MarketAway { Day = w.Day }; w.Tail = new MarketTail { Guest = "tiger", Item = "ring.cateye", Price = 21, Day = w.Day + 1 }; w.Gain("ring.cateye", "auction", null); Quiet(f); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving"); string text = File.ReadAllText(store.MainPath);
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); w = f.World; Check(w.MarketNights == 3 && w.MarketHush == 17 && w.MarketGot.Contains("ring.cateye") && w.MarketGone["robe.sevenowners"].Guest == "owl" && w.MarketGone["ring.buffalo"].Guest == null && w.Tail.Guest == "tiger" && w.Tail.Price == 21 && !w.Tail.Mine, "forgotten"); Equal(text, SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), "changed");
        void Bad(string from, string to, string what) { Check(text.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(text.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"guest\": \"owl\"", "\"guest\": \"dragon\"", "a mask nobody made"); Bad("\"hush\": 17", "\"hush\": -1", "paid too much"); Bad("\"robe.sevenowners\": {", "\"heal.rice\": {", "rice is not sold twice");
        // A new life has never been there.
        f = Started(store.MainPath, "third"); Check(f.World.MarketNights == 0 && f.World.Tail == null, "a new life");
    });

    static void MarketData()
    {
        GameFlow f = DownThere(); MarketDef d = f.World.Market; Equal(8, d.Guests.Count, "masks"); foreach (GuestDef g in d.Guests) { Whole(f.GuestName(g.Id)); Whole(f.T("ui.market.guest." + g.Id + ".text")); Whole(VanDao.Wardrobe.Wayfarer("road.g_" + g.Id).Body); Check(g.Likes.Count > 0 || g.LikesUsed, g.Id + " wants nothing"); }
        Check(d.Guests.Exists(g => g.Hot && !g.Bluffs) && d.Guests.Exists(g => !g.Hot && g.Bluffs) && d.Guests.Exists(g => !g.Hot && !g.Bluffs), "all alike"); foreach (string k in new[] { "fox", "ogre", "blank" }) { Whole(f.T("ui.market.mask." + k)); Whole(f.T("ui.market.mask.name." + k)); }
        foreach (string k in new[] { "ui.foe.road.mask", "ui.foe.road.mask.hint", "ui.foe.road.mask.gone", "ui.shade.beast.road.mask", "ui.market.stone.saw", "ui.market.stone.close", "place.Market", "ui.market.watched", "ui.market.poor_leap", "ui.market.hud.from", "ui.market.hud.unsold", "ui.market.sign.0", "ui.market.sign.1", "ui.market.sign.2", "ui.market.sign.lead" }) Whole(f.T(k));
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"callMs\": 1700", "\"callMs\": 1705", "half a tick"); Bad("\"callMs\": 1700", "\"callMs\": 500", "the hammer before the thought"); Bad("\"id\": \"owl\"", "\"id\": \"fox\"", "two foxes"); Bad("\"likes\": [\"used\", \"Belt\"]", "\"likes\": [\"Moon\"]", "what nobody sells"); Bad("\"id\": \"road.mask\"", "\"id\": \"road.cloth\"", "nobody behind the mask");
        FolkCatalog folk = FolkCatalog.Parse(json.Replace("{\"item\": \"ring.cateye\"}", "{\"item\": \"ring.moon\"}"), tuning, Words()); Throws<DataException>(() => ItemCatalog.Parse(Data().Items, tuning, folk), "a thing nobody made"); folk = FolkCatalog.Parse(json.Replace("{\"item\": \"ring.cateye\"}", "{\"item\": \"ring.lastbowl\"}"), tuning, Words()); Throws<DataException>(() => ItemCatalog.Parse(Data().Items, tuning, folk), "in two places");
    }
}
