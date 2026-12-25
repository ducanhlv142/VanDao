using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao;
using VanDao.Core;

static partial class CoreTests
{
    /// <summary>The landing on a quiet day: he is at peace, everybody is at work.</summary>
    static GameFlow Quiet(string save = "no-such-folder/slot.json")
    {
        GameFlow f = Started(save);
        MakePeace(f);
        Frames(f, 600);
        return f;
    }

    static void Stand(GameFlow f, Vec2 at) { f.Autopilot = Idle; f.World.PlayerPos = at; Frames(f, 1); }
    static Item Give(GameFlow f, string id) { Item i = f.World.Gain(id, "found", null); if (i.Def.Slot != null) f.World.PutOn(i); return i; }
    static string BagOf(World w) => string.Join(" ", w.Bag.Select(i => i.Def.Id).OrderBy(x => x, StringComparer.Ordinal));

    static void ItemsWhole()
    {
        GameFlow f = Flow();
        ItemCatalog goods = f.World.Goods;
        Check(goods.Items.Count(i => i.Slot != null && i.Effects.Any(e => e != 0)) >= 20, "too few things worth having");
        foreach (GearSlot s in Enum.GetValues(typeof(GearSlot))) { Whole(f.T("slot." + s)); Check(goods.Items.Any(i => i.Slot == s), "nothing for " + s); }
        for (int e = 0; e < World.EffectCount; e++) Check(goods.Items.Any(i => i.Effects[e] != 0), "nothing does " + (Effect)e);
        Equal(goods.Items.Count(i => i.Slot != null && i.Effects.Any(e => e != 0)), goods.Items.Where(i => i.Slot != null && i.Effects.Any(e => e != 0)).Select(i => string.Join(",", i.Effects)).Distinct().Count(), "two things do the same");
        foreach (ItemDef d in goods.Items)
        {
            Whole(f.NameOf(d)); Whole(f.T("item." + d.Id + ".story"));
            foreach (string line in f.EffectsOf(d)) Whole(line);
            foreach (string trade in d.KnownBy) Whole(f.T("talk.know." + trade + "." + d.Id));
        }
        foreach (SpotDef s in goods.Spots)
        {
            Whole(f.T("spot." + s.Id));
            f.World.Meets(s.Need, s.OwnerId);
            if (s.OwnerId == null) continue;
            string trade = f.World.PersonOf(s.OwnerId).Def.Trade;
            Whole(f.T("talk.theft." + trade)); Whole(f.T("talk.missing." + trade));
        }
        foreach (GiftDef g in goods.Gifts) { f.World.Meets(g.Need, g.FromId); Whole(f.T("talk.gift." + g.ItemId)); }
        string art = Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json");
        var drawn = new HashSet<string>(File.ReadAllLines(art).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        List<string> missing = goods.Items.Select(i => i.Icon).Concat(goods.Spots.Select(s => s.Prop).Where(p => p != null)).Distinct().Where(n => !drawn.Contains(n)).ToList();
        Check(missing.Count == 0, "not drawn: " + string.Join(", ", missing));

        string json = Data().Items;
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => ItemCatalog.Parse(json.Replace(from, to), tuning, Folk()), what); }
        Bad("\"DashCooldownMs\": -250", "\"DashCooldownMs\": -255", "half a tick");
        Bad("\"SkillBlood\"", "\"Luck\"", "an unknown effect");
        Bad("[\"charm.scale\"]", "[\"charm.coin\"]", "one thing in two places");
        Bad("\"weapon.willow\", ", "", "a thing nobody can find");
    }

    static void ItemsWorn()
    {
        GameFlow f = Quiet();
        World w = f.World;
        int hp = w.MaxHp, qi = w.MaxQi;
        float dash = w.DashDistance;
        Item eel = Give(f, "robe.eel");
        for (int i = 0; i < 5; i++) { w.Wear(eel); Equal(hp + 20, w.MaxHp, "worn " + i); w.TakeOff(GearSlot.Robe); Equal(hp, w.MaxHp, "off " + i); }
        w.Wear(eel); w.Wear(eel);
        Equal(hp + 20, w.MaxHp, "twice");
        w.PlayerHp = w.MaxHp;
        w.TakeOff(GearSlot.Robe);
        Check(w.PlayerHp == hp && w.DashDistance == dash, "something stayed behind");
        for (int i = 0; i < 10; i++) { w.Wear(eel); w.TakeOff(GearSlot.Robe); }
        Equal(hp, w.PlayerHp, "changing clothes heals");
        Item sabre = Give(f, "weapon.keeper");
        w.TakeOff(GearSlot.Weapon);
        Equal(sabre, w.Worn(GearSlot.Weapon), "empty hands");
        Equal(qi, w.MaxQi, "qi");

        w.Tick(new PlayerInput { AimPoint = new Vec2(0, 0), Press = Command.Slash });
        w.Tick(Idle(w));
        w.Wear(eel);
        Check(!w.IsWorn(eel), "changed in the middle of a cut");

        // With nothing but what everybody starts with, a fight is the bare fight.
        string Fight(bool goods)
        {
            var x = new World(tuning, wind);
            if (goods) x.Settle(Flow().World.Goods == null ? null : WithGoods());
            var log = new List<GameEvent>();
            for (int i = 0; i < 3000; i++) { x.Tick(Hunt(x)); log.AddRange(x.Events); }
            return Log(log);
        }
        Equal(Fight(false), Fight(true), "starting gear changes the fight");
    }

    static FolkCatalog WithGoods() { FolkCatalog folk = Folk(); folk.Goods = ItemCatalog.Parse(Data().Items, tuning, folk); return folk; }

    /// <summary>A fight at arm's length with some gear on.</summary>
    static World Geared(Vec2 me, Vec2 him, params string[] gear)
    {
        var w = new World(Tuned(t => { t.PlayerSpawn = me; t.DuelistSpawn = him; }), wind);
        w.Settle(WithGoods());
        foreach (string id in gear) w.PutOn(w.Gain(id, "found", null));
        return w;
    }

    static void ItemsWork()
    {
        int Cut(Vec2 him, params string[] gear)
        {
            World x = Geared(A, him, gear);
            x.QiMilli = 0;
            List<GameEvent> log = Run(x, 200, y => { y.DuelistPos = him; return Aim(y, y.Action == PlayerAction.None && y.DuelistHp == tuning.DuelistMaxHp ? Command.Slash : Command.None); });
            return log.Where(e => e.Kind == EventKind.DuelistHit).Sum(e => e.Amount);
        }
        Equal(20, Cut(Near), "bare cut");
        Equal(28, Cut(Near, "weapon.keeper"), "sabre");
        Vec2 far = A + new Vec2(1.75f, 0);
        Check(Cut(far) == 0 && Cut(far, "weapon.keeper") == 28, "reach");

        long Release(params string[] gear) => Run(Geared(A, new Vec2(16, 8), gear), 400, y => new PlayerInput { AimPoint = new Vec2(9, 2), Press = y.TimeMs == 0 ? Command.Slash : Command.None }).First(e => e.Kind == EventKind.SlashReleased).TimeMs;
        Equal(Release() - 20, Release("weapon.willow"), "a thin blade");
        Equal(Release() + 40, Release("weapon.keeper"), "a heavy blade");

        World w = Geared(A, new Vec2(16, 8), "feet.clogs", "belt.rope");
        Run(w, 300, y => new PlayerInput { AimPoint = new Vec2(9, 2), Press = y.TimeMs == 0 ? Command.Dash : Command.None });
        Check(Math.Abs(w.PlayerPos.X - A.X - 2.9f) < 0.02f, "dash went " + (w.PlayerPos.X - A.X));
        Equal(10L + 1200 + 200 - 250, w.DashReadyMs, "dash cooldown");

        // Dodging a blow
        World Dodge(params string[] gear)
        {
            World x = Geared(A, Near, gear);
            x.QiMilli = 0;
            x.QiRegenFromMs = 100000;
            RunUntil(x, y => y.Duelist == DuelistState.Telegraph && y.DuelistElapsedMs >= tuning.TelegraphMs - 80);
            RunUntil(x, y => y.Duelist == DuelistState.Recover, y => new PlayerInput { AimPoint = y.DuelistPos, Move = new Vec2(0, 1), Press = y.Action == PlayerAction.None ? Command.Dash : Command.None });
            Equal(0, x.Wounds.Count, "the dodge failed");
            return x;
        }
        Equal(0, Dodge().QiMilli, "a plain dodge gives nothing");
        Equal(6000, Dodge("head.band").QiMilli, "qi for a dodge");
        Check(Dodge().DashReadyMs > 1000 && Dodge("ring.copper") is World free && free.DashReadyMs <= free.TimeMs, "dash again at once");
        w = Dodge("hands.glove");
        var hits = new List<GameEvent>();
        for (int i = 0; i < 250 && hits.Count < 2; i++) hits.AddRange(Run(w, 10, Hunt).Where(e => e.Kind == EventKind.DuelistHit));
        Check(hits.Count == 2 && hits[0].Amount == 34 && hits[1].Amount == 20, "an answer is given once: " + string.Join(" ", hits.Select(h => h.Amount)));

        // Being hit
        World Struck(int qi, params string[] gear) { World x = Geared(A, Near, gear); RunUntil(x, y => y.Wounds.Count == 1, y => { y.QiMilli = qi * 1000; return Aim(y); }); return x; }
        Check(Struck(60).PlayerHp == 75 && Struck(60, "belt.keys").PlayerHp == 81 && Struck(2, "belt.keys").PlayerHp >= 77 && Struck(0, "belt.keys").PlayerHp == 75, "qi in place of blood");
        w = Geared(A, new Vec2(16, 8), "hands.porter");
        Run(w, 100, y => new PlayerInput { AimPoint = new Vec2(9, 2), Press = y.TimeMs == 0 ? Command.Skill : Command.None });
        w.DamagePlayer(5, "test");
        Equal(PlayerAction.CastWindup, w.Action, "knocked out of a cast");
        w = Geared(A, new Vec2(16, 8), "charm.coin");
        w.DamagePlayer(500, "test");
        Check(w.PlayerAlive && w.PlayerHp == 1, "once");
        w.DamagePlayer(500, "test");
        Check(!w.PlayerAlive, "twice on one day");

        // The flying sword
        w = Geared(A, new Vec2(16, 8), "head.pin");
        Run(w, 260, y => new PlayerInput { AimPoint = new Vec2(9, 2), Press = y.TimeMs == 0 ? Command.Skill : Command.None });
        Check(w.QiMilli / 1000 == 60 - 8, "cost " + w.QiMilli);
        w = Geared(A, new Vec2(16, 8), "weapon.leech");
        w.QiMilli = 0; w.QiRegenFromMs = 100000;
        Run(w, 260, y => new PlayerInput { AimPoint = new Vec2(9, 2), Press = y.TimeMs == 0 ? Command.Skill : Command.None });
        Check(w.Sword == SwordLeg.Out && w.PlayerHp == 90 && w.QiMilli == 0, "paid in blood");
        w = Geared(A, new Vec2(16, 8), "weapon.leech");
        w.QiMilli = 0; w.QiRegenFromMs = 100000; w.PlayerHp = 10;
        Run(w, 260, y => new PlayerInput { AimPoint = new Vec2(9, 2), Press = y.TimeMs == 0 ? Command.Skill : Command.None });
        Check(w.Sword == SwordLeg.None && w.PlayerHp == 10, "it takes the last drop");
        w = Geared(A, A + new Vec2(3, 0), "weapon.tide");
        w.DuelistHp = tuning.DuelistMaxHp;
        List<GameEvent> flight = Run(w, 1500, y => new PlayerInput { AimPoint = new Vec2(9, 2), Press = y.TimeMs == 0 ? Command.Skill : Command.None });
        Check(flight.Any(e => e.Tag == "returning_wind.out" && e.Amount == 12) && flight.Any(e => e.Tag == "returning_wind.back" && e.Amount == 20), "out and back");

        // Out of a fight
        w = Geared(A, new Vec2(16, 8), "hands.wrap");
        w.PlayerHp = 10;
        Run(w, 60000, Idle);
        Equal(50, w.PlayerHp, "a bandage stops half way");
        w = Geared(new Vec2(12.5f, 8), new Vec2(2, 1), "charm.scale");
        w.QiMilli = 0; w.QiRegenFromMs = 100000;
        Run(w, 1000, y => new PlayerInput { AimPoint = new Vec2(0, 8) });
        Equal(6000, w.QiMilli, "near the water");
        w = Geared(A, A + new Vec2(tuning.DuelistSight * 0.9f, 0), "head.hat");
        Run(w, 500, Idle);
        Equal(DuelistState.Idle, w.Duelist, "a hat");

        // The storm: one bolt less
        GameFlow f = Started();
        w = f.World;
        w.Duelist = DuelistState.Peace; w.KnowsVein = true; w.Place = Place.Reeds; w.Pages = World.FullPages; w.Progress = World.FullProgress;
        w.PlayerPos = w.Paths.Vein;
        w.PutOn(w.Gain("charm.burnt", "found", null));
        w.BreakThrough();
        var storm = new List<GameEvent>();
        for (int i = 0; i < 3000 && storm.Count(e => e.Kind == EventKind.BoltStruck) < 2; i++) storm.AddRange(Run(w, 10, y => new PlayerInput { AimPoint = new Vec2(0, 0) }));
        Equal(1, storm.Count(e => e.Kind == EventKind.WardSpent), "wood takes one bolt");
    }

    static void ItemsFound()
    {
        GameFlow f = Started();
        World w = f.World;
        SpotState body = w.Spots.Find(s => s.Def.Id == ItemCatalog.Body);
        Check(!w.IsOpen(body), "robbing the living");
        KillHim(f);
        Stand(f, w.DuelistPos + new Vec2(0.7f, 0));
        f.Press(GameAction.Interact);
        Check(w.HasStrip, "the strip comes first");
        if (f.Screen != GameScreen.Play) f.Press(GameAction.Back);
        Whole(f.InteractPrompt);
        f.Press(GameAction.Interact);
        Equal(f.T("spot.landing.body"), f.TalkTitle, "his things");
        int coins = w.Coins;
        f.Press(GameAction.Choice1);
        Check(f.Screen == GameScreen.Play && w.Coins == coins + 3 && w.Bag.Exists(i => i.Def.Id == "weapon.keeper" && i.How == "body") && body.Empty && w.SpotInReach == null, "take all");
        World before = w;
        f.Press(GameAction.Retry);
        Check(ReferenceEquals(before, f.World), "one key threw away what was found");

        f = Quiet();
        w = f.World;
        foreach (SpotState s in w.Spots.Where(s => s.Def.Place == Place.Landing && s.Def.OwnerId == null && s != w.Spots.Find(x => x.Def.Id == ItemCatalog.Body)))
        {
            Stand(f, s.Def.Position + new Vec2(0, -0.5f));
            Equal(s, w.SpotInReach, "reach " + s.Def.Id);
            f.Press(GameAction.Interact);
            Whole(f.TalkLine);
            foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
            f.TalkOptions[0].Pick();
            if (f.Screen == GameScreen.Talk) f.Press(GameAction.Back);
            Check(s.Empty, "left something in " + s.Def.Id);
        }
        // Buying: the same thing leaves the basket, the money goes.
        w.Coins = 14;
        Whole(Pick(f, Fisher, "talk.ask.wares"));
        f.Press(GameAction.Interact);
        f.TalkOptions.First(o => o.Text == f.T("talk.ask.wares")).Pick();
        Check(f.TalkOptions.Count == 4, "wares: " + f.TalkOptions.Count);
        foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
        f.TalkOptions.First(o => o.Text.Contains(f.T("item.weapon.oar"))).Pick();
        Check(w.Coins == 0 && w.Bag.Exists(i => i.Def.Id == "weapon.oar" && i.How == "bought") && !w.SpotOf(Fisher).Items.Contains("weapon.oar"), "bought");
        f.TalkOptions.First(o => o.Text.Contains(f.T("item.robe.eel"))).Pick();
        Check(f.TalkLine == f.T("talk.poor") && !w.Bag.Exists(i => i.Def.Id == "robe.eel"), "for nothing");
        f.Press(GameAction.Back);

        // Given once, for a reason
        Check(w.GiftFrom(Porter) == null, "a gift for nothing");
        for (int i = 0; i < 3; i++) w.Haul();
        Whole(Pick(f, Porter, "talk.ask.gift"));
        Check(w.Bag.Count(i => i.Def.Id == "hands.porter") == 1 && w.GiftFrom(Porter) == null, "given");

        // The house lends its robe and takes it back.
        w.RulesRead = w.TrialPassed = true;
        w.Join();
        Item robe = w.Bag.Find(i => i.Def.Id == ItemCatalog.DisciplesRobe);
        w.Wear(robe);
        Equal(tuning.MaxQi + 15, w.MaxQi, "the robe");
        w.Coins = 100;
        w.Leave(false);
        Check(!w.Bag.Contains(robe) && w.MaxQi == tuning.MaxQi, "kept the robe");
    }

    static void ItemsStolen()
    {
        // Seen by the owner
        GameFlow f = Quiet();
        World w = f.World;
        SpotState net = w.SpotOf(Fisher);
        Stand(f, w.PersonOf(Fisher).Position + new Vec2(0.6f, -0.6f));
        Check(Vec2.Distance(w.PlayerPos, net.Def.Position) <= w.Goods.Reach, "the test stands wrong");
        Check(w.Watchers().Contains(Fisher), "she does not see her own basket");
        w.Take(net, "robe.eel");
        Check(w.Shuns(Fisher) && w.WaresOf(Fisher).Count == 0 && w.OwedTo(Fisher) == 16, "she lets it pass");
        Whole(Ask(f, Fisher));
        Equal(f.T("talk.theft.fisher"), Ask(f, Fisher), "what she says");
        w.Coins = 0;
        Pick(f, Fisher, "talk.ask.give_back");
        Check(!w.Shuns(Fisher) && net.Items.Contains("robe.eel") && !w.Bag.Exists(i => i.Def.Id == "robe.eel") && w.OwedTo(Fisher) == 0 && Has(w.MemoriesOf(Fisher), "saw_theft"), "given back, not forgotten");
        Check(w.WaresOf(Fisher).Count > 0, "no trade after that");

        // Nobody sees: she misses it at the end of the day, and knows nobody's face.
        void Alone() { foreach (Villager v in w.Villagers) v.Facing = new Vec2(0, 1); }
        SpotState box = w.SpotOf(Healer);
        w.PlayerPos = box.Def.Position + new Vec2(-0.9f, 0.1f);
        Alone();
        Equal(0, w.Watchers().Count, "seen by " + string.Join(", ", w.Watchers()));
        w.Take(box, "head.pin");
        Check(w.TheftKnown(Healer, Healer) == null, "knew at once");
        w.Haul();
        Equal("missing", w.TheftKnown(Healer, Healer), "end of the day");
        Check(!w.Shuns(Healer) && w.MemoriesOf(Healer).Last().SubjectId == null, "she blames somebody without having seen");
        Equal(f.T("talk.missing.healer"), Ask(f, Healer), "she asks");
        // Worn in front of her it is another matter.
        w.Wear(w.Bag.Find(i => i.Def.Id == "head.pin"));
        Equal(f.T("talk.theft.own"), Ask(f, Healer), "her own pin");
        w.Coins = 12;
        Pick(f, Healer, "talk.ask.give_back");
        Check(!w.Shuns(Healer) && w.Worn(GearSlot.Head) == null, "settled");

        // Somebody else sees, and tells the owner before the next morning.
        w.PlayerPos = box.Def.Position + new Vec2(-0.9f, 0.1f);
        Alone();
        Villager herbalist = w.PersonOf("npc.ben_tro.herbalist");
        herbalist.Position = w.PlayerPos + new Vec2(3, 0.8f);
        herbalist.Facing = new Vec2(-1, 0);
        Equal(herbalist.Def.Id, string.Join(",", w.Watchers()), "one witness");
        w.Take(box, "heal.powder");
        Check(!w.Shuns(Healer), "she knows already");
        w.Haul();
        Equal("told_theft", w.TheftKnown(Healer, Healer), "told");
        Whole(Ask(f, Healer));
        w.PlayerHp = 40;
        w.Use(w.Bag.Find(i => i.How == "stolen"));
        Check(w.PlayerHp == 75 && !w.CanGiveBack(Healer), "what is used up cannot be given back");
        w.Coins = 5;
        w.PayBack(Healer);
        Check(w.Coins == 0 && !w.Shuns(Healer) && w.TheftKnown(herbalist.Def.Id, Healer) == null, "paid");

        // Robbing the man who gives work still leaves a way to pay.
        w.PlayerPos = w.SpotOf(Porter).Def.Position + new Vec2(0.4f, -0.3f);
        w.PersonOf(Porter).Facing = new Vec2(0, 1);
        w.TakeCoins(w.SpotOf(Porter));
        Check(w.Shuns(Porter), "the porter saw nothing");
        w.Coins = 0;
        Whole(Pick(f, Porter, "talk.ask.haul"));
        Check(w.CanPayBack(Porter), "no way to make it good");
    }

    static void ItemsRecognised()
    {
        GameFlow f = Quiet();
        World w = f.World;
        Give(f, "ring.brother");
        foreach (var p in f.Catalog.Parts.Where(p => p.Slot == "outer")) f.Session.Appearance.OuterId = p.Id;
        Equal(f.T("talk.know.ferryman.ring.brother"), Ask(f, World.FerrymanId), "her ring");
        Check(Ask(f, World.FerrymanId) != f.T("talk.know.ferryman.ring.brother"), "said twice");
        Check(Ask(f, Fisher) != "" && !w.Heard.Any(h => h.StartsWith("known.fisher")), "the fisher knows a ring she never saw");

        // The sister and the sabre: a lie does not survive it.
        f = Started();
        w = f.World;
        KillHim(f);
        w.HasStrip = true;
        w.Sister = SisterState.Met;
        w.TellSister("lied_death");
        w.TravelTo(Place.Reeds);
        w.Sister = SisterState.Home;
        w.Place = Place.Landing;
        w.SisterBody.Position = w.SisterBody.Def.Work;
        w.SisterBody.Memories.RemoveAll(m => m.Kind != "lied_death");
        Give(f, "weapon.keeper");
        Equal(f.T("talk.know.sister.weapon.keeper"), Ask(f, World.SisterId), "she knows the blade");
        Check(Has(w.SisterBody.Memories, "found_out") && w.SisterBody.Memories.Last().Source == "saw", "and nothing follows");
        Equal(f.T("talk.sister.found_out"), Ask(f, World.SisterId), "after that");
    }

    static void ItemsBoard()
    {
        GameFlow f = Quiet();
        World w = f.World;
        w.Gain("head.hat", "found", null); w.Gain("belt.rope", "found", null); w.Gain("heal.rice", "found", null);
        long time = w.TimeMs;
        f.Press(GameAction.Inventory);
        Check(f.Screen == GameScreen.Bag && f.PickedItem == w.Worn(GearSlot.Weapon) && f.Unworn.Count == 3, "the bag");
        var seen = new HashSet<Item>();
        for (int i = 0; i < w.Bag.Count; i++) { seen.Add(f.PickedItem); Whole(f.DetailOf(f.PickedItem)); f.Press(GameAction.Next); }
        Check(seen.Count == w.Bag.Count && f.PickedItem == w.Worn(GearSlot.Weapon), "keys do not reach everything");
        f.PointAt(w.Bag.Find(i => i.Def.Id == "head.hat"));
        f.Press(GameAction.Interact);
        Check(w.Worn(GearSlot.Head) != null && f.Unworn.Count == 2, "put on");
        f.Press(GameAction.Interact);
        Check(w.Worn(GearSlot.Head) == null, "taken off");
        w.PlayerHp = 50;
        f.PointAt(w.Bag.Find(i => i.Def.Id == "heal.rice"));
        f.Press(GameAction.Interact);
        Check(w.PlayerHp == 65 && !w.Bag.Exists(i => i.Def.Id == "heal.rice") && w.Bag.Contains(f.PickedItem), "eaten");
        Whole(f.BodyLine);
        f.Press(GameAction.SwapOutfit);
        Equal(GameScreen.Wardrobe, f.Screen, "clothes");
        string body = f.BodyLine;
        f.Press(GameAction.Choice1); f.Press(GameAction.Choice2);
        Equal(body, f.BodyLine, "clothes change numbers");
        f.Press(GameAction.SwapOutfit);
        Equal(GameScreen.Bag, f.Screen, "back");
        Frames(f, 10);
        Equal(time, w.TimeMs, "time ran behind the bag");
        f.Press(GameAction.Inventory);
        Equal(GameScreen.Play, f.Screen, "closed");

        f = Started();
        f.World.PlayerPos = f.World.DuelistPos + new Vec2(-2, 0);
        Frames(f, 10);
        f.Press(GameAction.Inventory);
        Check(f.Screen == GameScreen.Play && f.Message == f.T("ui.bag.fighting"), "opened in a fight");
    }

    static void ItemsSaved() => WithStore(store =>
    {
        GameFlow f = Quiet(store.MainPath);
        World w = f.World;
        w.Coins = 100;
        w.PlayerPos = w.SpotOf(Fisher).Def.Position + new Vec2(0, -0.6f);
        w.Take(w.SpotOf(Fisher), "robe.eel");
        w.Buy(Healer, w.Goods.Find("heal.powder"));
        w.Wear(w.Bag.Find(i => i.Def.Id == "robe.eel"));
        w.PlayerHp = w.MaxHp;
        w.Haul(); w.Haul(); w.Haul();
        w.AcceptGift(w.GiftFrom(Porter));
        f.Press(GameAction.Save);
        Equal(f.T("ui.save.done"), f.Message, "saving");
        string text = File.ReadAllText(store.MainPath);
        GameFlow g = Started(store.MainPath);
        g.Press(GameAction.Load);
        Equal(g.T("ui.load.done"), g.Message, "loading");
        World b = g.World;
        Check(BagOf(w) == BagOf(b) && b.MaxHp == w.MaxHp && b.PlayerHp == w.PlayerHp && b.Worn(GearSlot.Robe).Def.Id == "robe.eel" && b.Hauls == 3 && b.OwedTo(Fisher) == 16 && b.GiftFrom(Porter) == null && !b.SpotOf(Fisher).Items.Contains("robe.eel"), "what came back");
        g.Press(GameAction.Save);
        Equal(text, File.ReadAllText(store.MainPath), "saved again");

        void Bad(string from, string to, string what) { Check(text.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(text.Replace(from, to), tuning, wind, WithGoods(), Words()), what); }
        Bad("\"hands.porter\"", "\"robe.eel\"", "one robe twice");
        Bad("\"defId\": \"weapon.plain\"", "\"defId\": \"weapon.nothing\"", "an unknown thing");
        Bad("\"how\": \"stolen\"", "\"how\": \"wished\"", "from nowhere");

        // Written by the version before there were things, not made up here.
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v9.json"), store.MainPath, true);
        GameFlow old = Started(store.MainPath);
        old.Press(GameAction.Load);
        Equal(old.T("ui.load.done"), old.Message, "the old save");
        w = old.World;
        Check(old.PlayerName == "Lý An" && w.Realm == Realm.Foundation && w.PlayerHp == w.MaxHp && w.Disciple && !w.DuelistAlive, "the old save lost something it had");
        Equal("feet.straw robe.disciple robe.road weapon.plain", BagOf(w), "what an old save starts with");
        Check(w.Spots.All(s => s.Def.Nook >= 0 || s.Items.Count == s.Def.Items.Count), "chests were opened already");
        old.Press(GameAction.Save);
        old.Press(GameAction.Load);
        Equal("feet.straw robe.disciple robe.road weapon.plain", BagOf(old.World), "twice the gear after a second load");
    });
}
