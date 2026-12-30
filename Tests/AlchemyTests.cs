using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static Place HomeOf(HerbNeed need) => need == HerbNeed.Tide ? Place.Coast : need == HerbNeed.Night ? Place.Town : Place.Plain;

    static void HerbMaps()
    {
        float shortest = 1000;
        for (int n = 0; n < 60; n++)
        {
            World w = Started(seed: "map" + n).World;
            foreach (Place land in Wide)
            {
                w.Place = land;
                HerbMap m = w.HerbsOf(land); PlainMap g = w.LandMap; string where = " on " + land + " in map" + n;
                Check(ReferenceEquals(m, w.HerbsOf(land)), "drawn twice");
                var all = m.Beds.Select(b => b.at).Append(m.Furnace).ToList();
                Check(g.Ground.AllReached(all.Concat(g.Ground.Gates.Values).ToList(), w.Floor, tuning.PlayerRadius), "cut off" + where);
                foreach (Vec2 e in all)
                {
                    Check(g.Ground.Solid.All(c => Vec2.Distance(c.Position, e) > c.Radius + 0.55f), "under something" + where);
                    foreach (Vec2 p in g.Ground.Points.Values.Concat(g.Ground.Gates.Values).Concat(g.Ground.Nooks).Concat(w.VeinOf(land).Eyes)) Check(Vec2.Distance(p, e) > World.WildReach, "two things in one place" + where);
                    foreach (Vec2 o in all) if (!o.Equals(e)) shortest = Math.Min(shortest, Vec2.Distance(o, e));
                }
                if (land == Place.Coast) { Check(g.Tide.HeightAt(m.Furnace) >= 1, "a wet furnace" + where); foreach (var b in m.Beds.Where(b => b.herb.Need == HerbNeed.Tide)) Check(g.Tide.HeightAt(b.at) < w.Coast.HighWater && g.Tide.HeightAt(b.at) > w.Coast.LowWater, "a herb the tide never opens" + where); }
                foreach (HerbDef h in w.Alchemy.Herbs) Equal(h.Grows.TryGetValue(land, out int many) ? many : 0, m.Beds.Count(b => b.herb == h), h.Id + where);
            }
        }
        Check(shortest > 2.3f, "herbs on top of each other: " + shortest);
        Console.WriteLine("      (60 thế giới, hai chỗ gần nhau nhất " + shortest.ToString("0.0") + ")");
    }

    static int BedOf(World w, HerbNeed need) => w.HerbsOf(w.Place).Beds.FindIndex(b => b.herb.Need == need);

    static void HerbPicking()
    {
        foreach (HerbNeed need in Enum.GetValues(typeof(HerbNeed)))
        {
            GameFlow f = Over(HomeOf(need)); World w = f.World; int bed = BedOf(w, need); var b = w.HerbsOf(w.Place).Beds[bed]; string id = b.herb.Id;
            void Shut() { if (need == HerbNeed.Lair) w.LairDays.Clear(); else if (need == HerbNeed.Tide) w.WaitTide(TidePhase.Low); else if (need == HerbNeed.Night) { w.TownMs = MsOf(w, TownHour.Day); w.Watch.Clear(); } }
            void Ready() { if (need == HerbNeed.Lair) Calm(w); else if (need == HerbNeed.Tide) { for (int i = 0; i < 100000 && !(w.DepthAt(b.at) > 0.02f && !w.IsSunk(b.at)); i++) { w.PlayerPos = w.HerbsOf(w.Place).Furnace; w.Tick(new PlayerInput()); } } else if (need == HerbNeed.Night) { w.TownMs = MsOf(w, TownHour.Night); w.Watch.Clear(); } else if (need == HerbNeed.Gaze) { w.RehearseQi(); if (!w.Gazing) f.Press(GameAction.Gaze); } }
            if (need != HerbNeed.Nothing)
            {
                Shut(); Check(w.StateOfBed(bed) != BedState.Open, id + " is always open"); Whole(f.T("ui.herb." + w.StateOfBed(bed).ToString().ToLowerInvariant()));
                if (need != HerbNeed.Lair) { Stand(f, b.at); if (need == HerbNeed.Gaze) Check(w.WildThing != "herb." + bed, "seen without looking"); else { Whole(f.InteractPrompt); f.Press(GameAction.Interact); Check(w.CountHerb(id) == 0 && f.Screen == GameScreen.Play, "picked a shut " + id); } }
            }
            Ready(); Stand(f, b.at); Equal(BedState.Open, w.StateOfBed(bed), id); Equal("herb." + bed, w.WildThing, "in reach"); Whole(f.InteractPrompt); Check(f.InteractPrompt.Contains(f.T("item." + id)), "the prompt does not name it");
            f.Press(GameAction.Interact); Equal(1, w.CountHerb(id), id); Whole(f.Message); Check(w.KnowsBed(w.Place, bed) && f.HerbMarks().Any(m => !m.furnace && m.at.Equals(b.at)), "not on the map");
            Equal(BedState.Picked, w.StateOfBed(bed), "twice"); Check(w.WildThing != "herb." + bed, "an empty bed in reach");
            w.PassDays(b.herb.Days); Check(w.StateOfBed(bed) != BedState.Picked, "never grows back");
        }
    }

    /// <summary>Somebody at the fire who sees it a little late, as people do. Holds the key while the heat is below where the band is going.</summary>
    static Func<World, PlayerInput> Tender(int lateMs, float ahead = 0.14f)
    {
        var seen = new Queue<(float heat, float speed, float center)>();
        return w =>
        {
            if (w.Batch == null) { seen.Clear(); return new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0) }; }
            seen.Enqueue((w.Batch.Heat, w.Batch.Speed, w.Batch.Center));
            var now = seen.Count > lateMs / World.TickMs ? seen.Dequeue() : seen.Peek();
            return new PlayerInput { AimPoint = w.PlayerPos, Draw = now.heat + now.speed * (ahead + lateMs / 1000f * 0.6f) < now.center };
        };
    }
    static void AtFire(GameFlow f, Place land) { Visit(f, land); f.World.RehearseQi(); Stand(f, f.World.HerbsOf(land).Furnace); Equal("furnace", f.World.WildThing, "at the furnace"); }
    static void Pour(GameFlow f, PillDef p) { World w = f.World; Give(f, p.First); Give(f, p.Second); Check(w.BeginBrew(p.First, p.Second), "will not light: " + p.Id); }
    static void Burn(GameFlow f, Func<World, PlayerInput> hands, int most = 6000) { World w = f.World; f.Autopilot = hands; for (int i = 0; i < most && w.Batch != null; i++) f.Update(0.01); f.Autopilot = Idle; Check(w.Batch == null, "it burns for ever"); }

    static void BrewFire()
    {
        // How often a slow hand ends with three turns, over many days, and with how much qi.
        foreach (Place land in Wide)
        {
            string told = "";
            foreach (PillDef p in Started().World.Alchemy.Pills)
            {
                GameFlow f = Over(land); World w = f.World; foreach (Place l in Wide) w.Hear("marks." + l.ToString().ToLowerInvariant());
                int[] good = new int[3]; int full = 0, some = 0, least = 100;
                for (int day = 0; day < 12; day++)
                    for (int k = 0; k < 3; k++)
                    {
                        AtFire(f, land); w.Toxin = 0; w.Bag.RemoveAll(i => i.Def.Pill); Pour(f, p); int turns = 0; f.Autopilot = Tender(new[] { 150, 250, 330 }[k]);
                        Func<World, PlayerInput> hands = f.Autopilot; f.Autopilot = x => { if (x.Batch != null) { turns = x.Batch.Turns; least = Math.Min(least, x.QiMilli / 1000); } return hands(x); };
                        for (int i = 0; i < 8000 && w.Batch != null; i++) f.Update(0.01);
                        f.Autopilot = Idle; Check(w.Batch == null, "for ever"); if (w.Bag.Exists(i => i.Def.Pill && i.Turns == 3)) { good[k]++; full++; turns = 3; } if (turns > 0) some++;
                    }
                Check(some >= 34 && good[0] >= 8, p.Id + " on " + land + " is too hard: " + some + ", " + good[0]); Check(good[2] < 12, p.Id + " asks for nothing"); Check(least > 5, "out of qi");
                told += " " + p.Id.Substring(5) + " " + string.Join("/", good) + " (" + some + ") khí " + least;
            }
            Console.WriteLine("      " + land + ":" + told);
        }
    }

    static void BrewEnds()
    {
        GameFlow Lit(Place land, out PillDef p) { GameFlow g = Over(land); AtFire(g, land); p = g.World.Alchemy.Pill("pill.mend"); Pour(g, p); return g; }
        GameFlow f = Lit(Place.Plain, out PillDef mend); World w = f.World; int day = w.Day;
        Check(!w.IsSafePoint && w.CountHerb(mend.First) == 0 && w.CountHerb(mend.Second) == 0, "lit for nothing"); Whole(f.BrewLine); Check(f.InteractPrompt == null, "a lid before there is a pill");
        // Nothing else can be done meanwhile, and a hand off the lid too early does nothing.
        Vec2 at = w.PlayerPos; f.Press(GameAction.Interact); f.Press(GameAction.Inventory); Equal(GameScreen.Play, f.Screen, "the bag over a fire"); f.Autopilot = x => new PlayerInput { AimPoint = tuning.Lamp, Move = new Vec2(1, 0), Press = Command.Slash }; Frames(f, 20); Check(w.Batch != null && w.PlayerPos.Equals(at) && w.Action == PlayerAction.None, "walked away with the fire");
        // Never fed: foul. Always fed: it blows, and nobody dies of it.
        Burn(f, Idle); Equal(f.T("ui.brew.end_foul"), f.Message, "cold"); Check(!w.Bag.Exists(i => i.Def.Pill) && w.Day == day + 1, "a pill out of a cold furnace");
        f = Lit(Place.Town, out mend); w = f.World; w.PlayerHp = 5; Burn(f, x => new PlayerInput { AimPoint = tuning.Lamp, Draw = true }); Equal(f.T("ui.brew.end_burst"), f.Message, "burst"); Check(w.PlayerAlive && w.PlayerHp >= 1, "killed by a furnace");
        // Stepping back, before and after the first turn.
        f = Lit(Place.Plain, out mend); w = f.World; Frames(f, 10); Burn(f, x => new PlayerInput { AimPoint = tuning.Lamp, Press = Command.Dash }); Equal(f.T("ui.brew.end_left"), f.Message, "left"); Check(!w.Bag.Exists(i => i.Def.Pill), "paid for nothing");
        foreach (string how in new[] { "lid", "dash", "blow" })
        {
            f = Lit(Place.Plain, out mend); w = f.World; f.Autopilot = Tender(100); for (int i = 0; i < 6000 && w.Batch.Turns == 0; i++) f.Update(0.01);
            Equal(f.T("ui.prompt.lid"), f.InteractPrompt, "the lid"); Whole(f.BrewLine);
            if (how == "lid") { f.Press(GameAction.Interact); f.Update(0.01); } else if (how == "dash") { f.Autopilot = x => new PlayerInput { AimPoint = tuning.Lamp, Press = Command.Dash }; f.Update(0.01); } else w.DamagePlayer(1, "stone");
            f.Autopilot = Idle; Check(w.Batch == null, how); Item got = w.Bag.Find(i => i.Def.Pill); Check(got != null && got.Turns == 1 && got.How == "brewed" && w.KnowsRecipe("pill.mend"), "nothing after " + how); if (how != "blow") Check(f.Message.StartsWith(f.T("ui.brew.got")) && f.Message.Contains(f.T("ui.brew.learned")), f.Message);
        }
        // The wind says so first; without one there is none.
        foreach (Place land in Wide)
        {
            f = Lit(land, out mend); w = f.World; int warned = 0, blew = 0; bool before = false; for (int i = 0; i < 4000 && w.Batch != null; i++) { w.Batch.FoulMs = 0; w.Batch.InBandMs = 0; w.RehearseQi(); f.Update(0.01); if (w.Batch == null) break; if (w.Batch.Gust != 0 && !before) { warned++; Whole(f.BrewLine); } if (w.Batch.Gust == 0 && before) blew++; before = w.Batch.Gust != 0; }
            Equal(land == Place.Plain, warned > 3 && blew > 3, "wind on " + land);
        }
    }

    static void BrewPairs()
    {
        GameFlow f = Over(Place.Plain); World w = f.World; int slag = 0, made = 0; List<HerbDef> herbs = w.Alchemy.Herbs;
        AtFire(f, Place.Plain); f.Press(GameAction.Interact); Check(f.TalkLine.Contains(f.T("ui.furnace.no_herbs")) && !f.TalkOptions.Any(o => o.Text == f.T("ui.furnace.brew")), "brews air"); CloseBoard(f);
        for (int a = 0; a < herbs.Count; a++)
            for (int b = a + 1; b < herbs.Count; b++)
            {
                w.Bag.RemoveAll(i => i.Def.Herb); Give(f, herbs[a].Id); Give(f, herbs[a].Id); Give(f, herbs[b].Id); AtFire(f, Place.Plain); w.Heard.Clear(); w.Hear("furnace.plain");
                f.Press(GameAction.Interact); Whole(f.TalkLine); Choose(f, "ui.furnace.brew"); Equal(3, f.TalkOptions.Count, "herbs to choose from"); f.Press(GameAction.Choice1); Check(f.TalkOptions.Count == 2 && f.TalkOptions[0].Text.Contains(f.T("item." + herbs[b].Id)) && f.TalkOptions[0].Text.Contains(f.T("ui.brew.pair_new")), "the second one"); f.Press(GameAction.Choice1);
                PillDef p = w.Alchemy.Pills.Find(x => x.Of(herbs[a].Id, herbs[b].Id)); Equal(1, w.CountHerb(herbs[a].Id), "took more than one"); Equal(0, w.CountHerb(herbs[b].Id), "took nothing");
                if (p == null) { slag++; Equal(f.T("ui.brew.slag"), f.Message, "slag"); Check(w.Batch == null && w.Heard.Contains("slag." + World.PairId(herbs[b].Id, herbs[a].Id)), "forgets"); }
                else if (p.Id == AlchemyDef.FormPill) { Equal(f.T("ui.brew.waits"), f.Message, "the last one"); Check(w.Batch == null, "made before anybody knew how"); made++; }
                else { made++; Equal(p, w.Batch?.Pill, "what is over the fire"); Burn(f, Idle); }
            }
        Equal(1, slag, "slag"); Equal(9, made, "recipes");
        // What was tried shows the next time, and in the book.
        w.Hear("recipe.pill.mend"); w.Hear("slag.herb.dike+herb.lantern"); foreach (HerbDef h in herbs) Give(f, h.Id); AtFire(f, Place.Plain); f.Press(GameAction.Interact); Choose(f, "ui.furnace.book"); Check(f.TalkLine.Contains(f.T("item.pill.mend")) && f.TalkLine.Contains(f.T("item.herb.brine")) && !f.TalkLine.Contains(f.T("item.pill.tide")), "the book"); CloseBoard(f);
        f.Press(GameAction.Interact); Choose(f, "ui.furnace.brew"); f.Press(GameAction.Choice1); string all = string.Join("/", f.TalkOptions.Select(o => o.Text)); Check(all.Contains(f.T("item.pill.mend")) && all.Contains(f.T("ui.brew.pair_slag")) && f.TalkOptions.Count <= 6, all); CloseBoard(f);
    }

    static Item GivePill(GameFlow f, string id, int turns) { Item i = Give(f, id); i.Turns = turns; return i; }

    static void PillPowers()
    {
        GameFlow f = Over(Place.Plain); World w = f.World;
        void Take(string id, int turns) { w.Toxin = 0; Item i = GivePill(f, id, turns); f.Press(GameAction.Inventory); f.PointAt(i); Whole(f.DetailOf(i)); Whole(f.ToxinLine); f.UsePicked(); Check(!w.Bag.Contains(i), id + ": " + f.Message); Whole(f.Message); f.Press(GameAction.Back); }
        int cut = w.SlashDamage, hp = w.MaxHp;
        Take("pill.fury", 1); Check(w.SlashDamage == cut + 6 && w.MaxHp == hp - 20 && w.PlayerHp <= w.MaxHp, "one turn"); Whole(f.PillLine);
        Take("pill.fury", 3); Check(w.SlashDamage == cut + 12 && w.MaxHp == hp - 6, "three turns are twice as strong and hurt less");
        Take("pill.hush", 2); Check(w.SlashDamage == cut && w.MaxHp == hp && w.Fx(Effect.Unseen) == 37, "two pills at once");
        long until = w.PillUntilMs; Frames(f, 60); Check(w.ActivePill != null, "gone at once"); f.Autopilot = Idle; for (int i = 0; i < 20000 && w.ActivePill != null; i++) { w.LairDays[0] = w.Day; f.Update(0.02); } Check(w.TimeMs >= until && w.TimeMs < until + 100 && w.Fx(Effect.Unseen) == 0 && f.PillLine == null, "how long it lasts"); Check(f.Message.StartsWith(f.T("ui.pill.faded")), f.Message);
        Take("pill.tide", 1); w.PassDays(1); Check(w.ActivePill == null && w.Fx(Effect.Afloat) == 0, "sleeps it off");
        w.PlayerHp = 20; Take("pill.mend", 2); Equal(20 + 67, w.PlayerHp, "healing");
        w.Realm = Realm.Qi; w.Progress = 0; Take("pill.origin", 3); Equal(8000, w.Progress, "practice"); w.Progress = World.FullProgress; Item full = GivePill(f, "pill.origin", 1); w.Toxin = 0; Equal("full", w.WhyNotSwallow(full), "over the brim");
        w.HasPill = false; Take("pill.barrier", 1); Check(w.HasPill, "no ward"); Equal("ward", w.WhyNotSwallow(GivePill(f, "pill.barrier", 1)), "two wards"); w.HasPill = false; w.Realm = World.Summit; Equal("ward_late", w.WhyNotSwallow(w.Bag.Last()), "nothing left to ward off"); w.Realm = Realm.Qi;
        Take("pill.form", 1); Check(w.Fx(Effect.Poise) > 0 && w.Fx(Effect.LastStand) > 0, "form");
        // Too much of a good thing.
        w.Toxin = 0; Item raw = GivePill(f, "pill.fury", 1), more = GivePill(f, "pill.fury", 1), fine = GivePill(f, "pill.fury", 3); w.Swallow(raw); Equal("toxin", w.WhyNotSwallow(more), "two raw ones"); Equal<string>(null, w.WhyNotSwallow(fine), "a clean one"); f.Press(GameAction.Inventory); Equal(1, f.CountOf(fine), "one heap for each kind"); f.PointAt(more); f.UsePicked(); Equal(f.T("ui.pill.no_toxin"), f.Message, "why not"); f.Press(GameAction.Back);
        PutBelt(); Equal<string>(null, w.WhyNotSwallow(more), "with the belt"); void PutBelt() => Give(f, World.MedicineBelt);
        int left = w.Toxin; w.PassDays(2 * left); Equal(0, w.Toxin, "never clears");
        foreach (string id in new[] { "herb.dike", "herb.hidden" }) { Item h = Give(f, id); f.Press(GameAction.Inventory); f.PointAt(h); Whole(f.DetailOf(h)); f.UsePicked(); Check(w.Bag.Contains(h) && f.Message == f.T("ui.bag.herb"), "ate a herb"); f.Press(GameAction.Back); }
        // The other two things worth wearing.
        long plain = w.PillLast(w.Alchemy.Pill("pill.tide")); Give(f, World.SpoonRing); Equal(plain * 3 / 2, w.PillLast(w.Alchemy.Pill("pill.tide")), "the ring");
        AtFire(f, Place.Plain); Pour(f, w.Alchemy.Pill("pill.mend")); int limit = w.Batch.FoulLimit; Burn(f, Idle); Give(f, World.CauldronCharm); AtFire(f, Place.Plain); Pour(f, w.Alchemy.Pill("pill.mend")); Check(w.Batch.FoulLimit > limit * 13 / 10, "the charm"); Burn(f, Idle);
    }

    static void PillSales()
    {
        foreach (string trade in new[] { "diver", "fence", "swordsman" })
        {
            GameFlow f = Over(trade == "diver" ? Place.Coast : trade == "fence" ? Place.Town : Place.Plain); World w = f.World; BuyerDef b = w.Alchemy.Buyers.Find(x => x.Trade == trade);
            string Meet(string option) => trade == "diver" ? AskSea(f, trade, option) : trade == "fence" ? AskTown(f, trade, option) : AskRival(f, trade, option);
            Meet(null); GivePill(f, b.PillId, 1); GivePill(f, b.PillId, 3); GivePill(f, "pill.form", 3); int coins = w.Coins; Whole(Meet("talk.ask.sell_pill")); Equal(coins + b.Coins * 3, w.Coins, "the best one, " + trade); Equal(1, w.Bag.Count(i => i.Def.Id == b.PillId), "sold");
            string id = f.World.WildFolk.Find(v => v.Def.Trade == trade).Def.Id; Check(w.WouldBuy(id, out _) == null, "buys for ever"); w.PassDays(w.Alchemy.OrderDays); if (trade != "fence") Meet(null); else At(f, TownHour.Night); Check(w.WouldBuy(id, out int again) != null && again == b.Coins, "never buys again");
        }
    }

    static string AskHealer(GameFlow f, params string[] options) { string id = Trade(f.World, "healer"); Tell2Healer(f, id); foreach (string o in options) Choose(f, o); string line = f.TalkLine; CloseBoard(f); return line; }
    static void Tell2Healer(GameFlow f, string id) { Vec2 at = f.World.PersonOf(id).Position; Stand(f, at + new Vec2(-0.5f, -0.6f)); Equal(id, f.World.TalkPartner, "who would answer"); f.Press(GameAction.Interact); Whole(f.TalkLine); }
    static void Home(GameFlow f) { World w = f.World; if (w.Place != Place.Plain && w.Place != Place.Landing) Go(f, Place.Plain); if (w.Place == Place.Plain) { Calm(w); Go(f, Place.Landing); } }
    static void Out2(GameFlow f, Place land) { World w = f.World; if (w.Place == Place.Landing) { Calm(w); Go(f, Place.Plain); Quiet(f); } Visit(f, land); }
    static void Read(GameFlow f, Place land) { Out2(f, land); AtFire(f, land); f.Press(GameAction.Interact); Choose(f, "ui.furnace.marks"); Whole(f.TalkLine); CloseBoard(f); }

    static void KilnStory()
    {
        foreach (string end in new[] { "woken", "asleep", "tasted" })
            foreach (Place last in Wide)
            {
                GameFlow f = Over(Place.Plain); World w = f.World; bool Todo(string key) => (f.ErrandLine ?? "").Contains(f.T(key).Split('{')[0]);
                foreach (Place land in Wide.Where(p => p != last)) { Read(f, land); Check(!w.AllMarksRead && Todo("ui.furnace.todo_find"), "todo: " + f.ErrandLine); }
                w.SettleKiln("asleep"); Check(!w.KilnSettled, "settled out of turn");
                Home(f); Whole(AskHealer(f, "talk.ask.brew", "talk.ask.brew_marks")); Whole(AskHealer(f, "talk.ask.brew", "talk.ask.brew_tend")); Check(w.KnowsRecipe("pill.mend"), "learned nothing"); Whole(AskHealer(f, "talk.ask.brew", "talk.ask.brew_barrier"));
                GivePill(f, "pill.mend", 2); int coins = w.Coins; Whole(AskHealer(f, "talk.ask.brew", "talk.ask.sell_pill")); Equal(coins + 10, w.Coins, "her price");
                Read(f, last); Check(w.AllMarksRead && w.KnowsRecipe(AlchemyDef.FormPill) && Todo("ui.furnace.todo_ask"), "all three: " + f.ErrandLine);
                AtFire(f, last); f.Press(GameAction.Interact); Check(!f.TalkOptions.Any(o => o.Text == f.T("ui.furnace.sleep") || o.Text == f.T("ui.furnace.wake")), "a choice before anybody knows"); CloseBoard(f);
                Home(f); Check(AskHealer(f, "talk.ask.brew", "talk.ask.brew_whose").Contains(f.T("talk.healer.brew_whose")), "whose"); Check(Todo("ui.furnace.todo_brew"), "todo after her");
                Out2(f, last); AtFire(f, last); Give(f, "herb.ember"); Give(f, "herb.lantern"); f.Press(GameAction.Interact); Check(f.TalkOptions.Any(o => o.Text == f.T("ui.furnace.sleep")) && !f.TalkOptions.Any(o => o.Text == f.T("ui.furnace.wake")) && f.TalkOptions.Count <= 6, "sleep only"); CloseBoard(f); Check(w.BeginBrew("herb.ember", "herb.lantern"), "will not light"); Burn(f, Tender(80)); Check(w.Bag.Exists(i => i.Def.Id == AlchemyDef.FormPill) && Todo("ui.furnace.todo_choose"), "no pill: " + f.Message);
                if (end == "tasted") { Home(f); Whole(AskHealer(f, "talk.ask.brew", "talk.ask.brew_taste")); GivePill(f, "pill.mend", 2); w.PassDays(w.Alchemy.OrderDays); coins = w.Coins; Whole(AskHealer(f, "talk.ask.brew", "talk.ask.sell_pill")); Equal(coins + 20, w.Coins, "she knows what it is worth"); }
                else { AtFire(f, last); f.Press(GameAction.Interact); Check(f.TalkOptions.Count <= 6, "too many"); Choose(f, end == "woken" ? "ui.furnace.wake" : "ui.furnace.sleep"); CloseBoard(f); Home(f); Whole(AskHealer(f, "talk.ask.brew", "talk.ask.brew_end")); }
                Check(w.Heard.Contains("kiln_end." + end) && AlchemyQuiet(f), "not settled: " + f.ErrandLine); Equal(end == "asleep", w.Bag.Exists(i => i.Def.Id == AlchemyDef.FormPill), "the pill"); foreach (string id in new[] { World.MedicineBelt, World.CauldronCharm, World.SpoonRing }) Equal(id == (end == "woken" ? World.MedicineBelt : end == "asleep" ? World.CauldronCharm : World.SpoonRing), w.Bag.Exists(i => i.Def.Id == id), id);
                Out2(f, Place.Town); AtFire(f, Place.Town); Equal(end == "woken" ? 100 : 145, w.FireHere.RisePercent, "the fire"); f.Press(GameAction.Interact); Whole(f.TalkLine); Check(!f.TalkOptions.Any(o => o.Text == f.T("ui.furnace.sleep") || o.Text == f.T("ui.furnace.wake")), "twice"); CloseBoard(f); Pour(f, w.Alchemy.Pill("pill.mend")); Equal(end == "asleep" ? 4760 : 3400, w.Batch.FoulLimit, "how patient"); Burn(f, Idle);
            }
        bool AlchemyQuiet(GameFlow f) => !new[] { "find", "ask", "brew", "choose" }.Any(k => (f.ErrandLine ?? "").Contains(f.T("ui.furnace.todo_" + k).Split('{')[0]));
    }

    static void BrewYears()
    {
        foreach (int years in new[] { 1, 10, 100 })
            foreach (string end in new[] { null, "woken", "asleep", "tasted" })
            {
                if (end != null && years == 10) continue;
                GameFlow f = Inside("t0", Kind); World w = f.World; w.Hear("furnace.plain"); foreach (Place l in Wide) w.Hear("marks." + l.ToString().ToLowerInvariant()); if (end != null) w.Hear("kiln_end." + end); Give(f, AlchemyDef.FormPill); w.Toxin = 5;
                ShutDoor(f, years, false); CloseBoard(f); Equal(0, w.Toxin, "toxin after years"); w.Slain[Place.Slope] = w.Day; w.Slain[Place.Forest] = w.Day; Go(f, Place.Slope); Go(f, Place.Forest); Go(f, Place.Landing); string id = Trade(w, "healer"); if (years == 100) Check(w.IsHeir(id), "a hundred years older");
                if (w.HasGone(id)) continue;
                for (int i = 0; i < 6; i++) { GivePill(f, "pill.mend", 1); w.OrderDays.Clear(); Tell2Healer(f, id); if (f.TalkOptions.Any(o => o.Text == f.T("talk.ask.brew"))) { Choose(f, "talk.ask.brew"); Check(f.TalkOptions.Count <= 6, "more than six"); if (i < f.TalkOptions.Count) { f.Press(GameAction.Choice1 + i); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); } } else Check(false, "she does not talk about it: " + string.Join("/", f.TalkOptions.Select(o => o.Text))); CloseBoard(f); }
                if (w.IsHeir(id)) Check(!w.KilnTasted || end == "tasted", "gave it to somebody who never lost anything");
            }
    }

    static void BrewWords()
    {
        GameFlow f = Started(); World w = f.World;
        foreach (Place land in Wide) foreach (string k in new[] { "", ".text", ".fire", ".marks" }) Whole(f.T("ui.furnace." + land.ToString().ToLowerInvariant() + k));
        Whole(f.T("ui.furnace.town.marks_mine"));
        foreach (BedState s in Enum.GetValues(typeof(BedState))) if (s != BedState.Open) Whole(f.T("ui.herb." + s.ToString().ToLowerInvariant()));
        foreach (string k in new[] { "burst", "foul", "left", "chased", "done" }) Whole(f.T("ui.brew.end_" + k)); foreach (string k in new[] { "start", "steady", "hot", "cold", "lid", "gust_up", "gust_down", "turned_1", "turned_2", "turns", "foul" }) Whole(f.T("ui.brew." + k));
        foreach (string k in new[] { "busy", "ward", "ward_late", "full", "toxin" }) Whole(f.T("ui.pill.no_" + k)); foreach (BuyerDef b in w.Alchemy.Buyers) Whole(f.T("talk." + b.Trade + ".pill_bought")); foreach (string k in new[] { "brew", "brew_marks", "brew_whose", "brew_back", "pill_bought" }) Whole(f.T("talk.heir." + k)); Whole(f.T("talk.talismanist.brew_origin")); Whole(f.T("ui.furnace.fire_even")); Whole(f.T("ui.furnace.fire_kept"));
        var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        var want = Wide.Select(l => "furnace_" + l.ToString().ToLowerInvariant()).Concat(w.Alchemy.Herbs.Select(h => h.Id.Replace('.', '_'))).Concat(w.Alchemy.Herbs.Where(h => h.Need != HerbNeed.Nothing && h.Need != HerbNeed.Gaze).Select(h => h.Id.Replace('.', '_') + "_shut")).Append("furnace_glow").Where(n => !drawn.Contains(n)).ToList(); Check(want.Count == 0, "not drawn: " + string.Join(", ", want));
        string json = Data().Folk, goods = Data().Items;
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"second\": \"herb.brine\"", "\"second\": \"herb.dike\"", "the same herb twice"); Bad("\"first\": \"herb.ember\", \"second\": \"herb.lantern\"", "\"first\": \"herb.dike\", \"second\": \"herb.ember\"", "two pills out of one pair"); Bad("\"grows\": {\"Coast\": 4}", "\"grows\": {\"Town\": 4}", "seaweed in a street"); Bad("\"swing\": 210", "\"swing\": 340", "a band outside the furnace"); Bad("\"half\": [165, 130, 108]", "\"half\": [165, 130]", "two turns"); Bad("\"trade\": \"fence\", \"pillId\"", "\"trade\": \"king\", \"pillId\"", "nobody buys"); Bad("\"turnMs\": 4000", "\"turnMs\": 4005", "half a tick"); Bad("\"id\": \"pill.form\"", "\"id\": \"pill.farm\"", "the last pill is missing");
        Throws<DataException>(() => ItemCatalog.Parse(goods.Replace("\"id\": \"herb.dike\"", "\"id\": \"herb.duke\""), tuning, Folk()), "a herb nobody has heard of"); Throws<DataException>(() => ItemCatalog.Parse(goods.Replace("\"id\": \"pill.tide\", \"slot\": null, \"kind\": \"pill\"", "\"id\": \"pill.tide\", \"slot\": null, \"kind\": \"cake\""), tuning, Folk()), "a kind of thing that is not");
    }

    static void BrewSaved() => WithStore(store =>
    {
        // Written by the version before the furnaces, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v19.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World;
        Check(w.AtCoast && w.Day == 7 && w.ExploreCount == 114 && w.Coins == 23 && w.LandMap.Ground.Solid.Count == 134 && w.PlainLand.Ground.Solid.Count == 176 && Vec2.Distance(w.PlayerPos, new Vec2(51.27f, 8.59f)) < 0.01f && f.Session.Appearance.HidesHead && w.Heard.Contains("nail.coast"), "the old save lost something");
        Check(w.Bag.Exists(i => i.Def.Id == "belt.floats") && w.Bag.Exists(i => i.Def.Id == "robe.sail") && w.Bag.TrueForAll(i => i.Turns == 0) && w.Toxin == 0 && w.BedDays.Count == 0 && w.ActivePill == null, "the bag");
        void Again(string where) { CloseBoard(f); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where + ": " + f.Message); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        Quiet(f); int dry = w.HerbsOf(Place.Coast).Beds.FindIndex(b => b.herb.Need == HerbNeed.Tide); w.BedDays[World.EyeId(Place.Coast, dry)] = w.Day; w.OrderDays["diver"] = w.Day; w.Hear("recipe.pill.tide"); GivePill(f, "pill.tide", 3); GivePill(f, "pill.tide", 1); Give(f, "herb.brine"); Item form = GivePill(f, "pill.form", 2); w.Swallow(form); w.PlayerHp = w.MaxHp; int hp = w.PlayerHp, tox = w.Toxin; long left = w.PillUntilMs - w.TimeMs; Again("with a pill at work");
        Check(w.PlayerHp == hp && w.Toxin == tox && tox > 0 && w.ActivePill?.Id == "pill.form" && w.ActiveTurns == 2 && Math.Abs(w.PillUntilMs - w.TimeMs - left) < 100 && w.StateOfBed(dry) == BedState.Picked && w.Bag.Count(i => i.Turns == 3) == 1 && w.WouldBuy(Sea(w, "diver"), out _) == null, "the pills after loading");
        string json = File.ReadAllText(store.MainPath); void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"turns\": 3", "\"turns\": 4", "four turns"); Bad("\"turns\": 3", "\"turns\": 0", "a pill of no turns"); Bad("\"pillId\": \"pill.form\"", "\"pillId\": \"pill.origin\"", "a pill that does not last"); Bad("\"diver\": " + w.Day, "\"king\": " + w.Day, "nobody"); Bad("\"coast." + dry + "\": " + w.Day, "\"coast.99\": " + w.Day, "a bed that is not");
    });
}
