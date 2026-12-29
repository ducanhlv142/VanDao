using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static FolkCatalog WithArts() { FolkCatalog folk = WithGoods(); folk.Arts = ArtCatalog.Parse(abilityJson, folk); return folk; }

    /// <summary>A fight at the landing with some arts known and full qi.</summary>
    static World Taught(Vec2 me, Vec2 him, params Command[] arts)
    {
        var w = new World(Tuned(t => { t.PlayerSpawn = me; t.DuelistSpawn = him; }), wind);
        w.Settle(WithArts());
        foreach (Command c in arts) Check(w.LearnArt(c), "could not learn " + c);
        return w;
    }

    /// <summary>One press, aimed somewhere, then hands off. The foe can be kept where he stands.</summary>
    static List<GameEvent> Use(World w, Command c, Vec2 aim, int ms, Vec2? pin = null)
    {
        long start = w.TimeMs;
        return Run(w, ms, y => { if (pin is Vec2 p) y.DuelistPos = p; return new PlayerInput { AimPoint = aim, Press = y.TimeMs == start ? c : Command.None }; });
    }

    static readonly Vec2 Here = new Vec2(5, 2), Close = new Vec2(6.4f, 2), Off = new Vec2(16, 8);
    static ArtDef Art(World w, Command c) => w.Arts[c];

    static void ArtsWhole()
    {
        GameFlow f = Flow();
        ArtCatalog cat = f.World.Arts;
        string art = Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json");
        var drawn = new HashSet<string>(File.ReadAllLines(art).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        var missing = new List<string>();
        foreach (ArtDef a in cat.Arts)
        {
            BarSkill s = SkillBook.Find(a.Id);
            Equal(a.Command, s.Command, a.Id);
            Whole(f.NameOf(s)); Whole(f.NoteOf(s));
            Check(f.NoteOf(s).Length <= 140, "too long for the board: " + f.NoteOf(s));
            if (!drawn.Contains(s.Icon)) missing.Add(s.Icon);
        }
        Check(missing.Count == 0, "not drawn: " + string.Join(", ", missing));
        foreach (LessonDef l in cat.Lessons)
        {
            f.World.Meets(l.Need, l.FromId);
            string trade = l.FromId == World.FerrymanId ? "ferryman" : l.FromId == World.DuelistId ? "duelist" : f.World.PersonOf(l.FromId).Def.Trade;
            Whole(f.T("talk.lessons." + trade)); Whole(f.T("talk.lesson." + l.Art.Id));
        }
        void Bad(string from, string to, string what) { Check(abilityJson.Contains(from), "no " + from); Throws<DataException>(() => ArtCatalog.Parse(abilityJson.Replace(from, to), WithGoods()), what); }
        Bad("\"recoveryMs\": 340", "\"recoveryMs\": 345", "half a tick");
        Bad("\"id\": \"body.quake_step\"", "\"id\": \"body.fly\"", "an unknown art");
        Bad("\"id\": \"body.quake_step\"", "\"id\": \"body.mend_blood\"", "one art twice");
        Bad("\"artId\": \"body.quake_step\"", "\"artId\": \"body.sink_mountain\"", "an art nobody teaches");
        Bad("\"fromId\": \"npc.ben_tro.herbalist\"", "\"fromId\": \"npc.nobody\"", "an unknown teacher");
        Bad("\"arcDegrees\": 60", "\"luck\": 60", "an unknown field");
    }

    static void ArtsNeedLearning()
    {
        World w = Taught(Here, Close);
        for (Command c = ArtCatalog.First; c <= Command.MendBlood; c++)
        {
            List<GameEvent> log = Use(w, c, Off, 20);
            Check(!log.Any(e => e.Kind == EventKind.ArtStarted), c + " works without being learned");
        }
        string Fight(bool arts)
        {
            var x = new World(tuning, wind);
            x.Settle(arts ? WithArts() : WithGoods());
            var log = new List<GameEvent>();
            for (int i = 0; i < 3000; i++) { x.Tick(Hunt(x)); log.AddRange(x.Events); }
            return Log(log);
        }
        Equal(Fight(false), Fight(true), "arts nobody uses change the fight");
    }

    static void ArtsSword()
    {
        // Tang Phong: what was gathered decides the cut.
        int Drawn(int ms, params string[] gear)
        {
            World x = Taught(Here, Close, Command.HiddenEdge);
            foreach (string g in gear) x.PutOn(x.Gain(g, "found", null));
            Use(x, Command.HiddenEdge, Close, ms, Close);
            Equal(PlayerAction.Sheathed, x.Action, "not waiting after " + ms);
            return Use(x, Command.HiddenEdge, Close, 20, Close).First(e => e.Kind == EventKind.DuelistHit).Amount;
        }
        Check(Drawn(20) < 16 && Drawn(400) > Drawn(200) && Drawn(400) <= 14 + 13, "gathering " + Drawn(20) + " " + Drawn(200) + " " + Drawn(400));
        Equal(Drawn(300) + 8, Drawn(300, "weapon.keeper"), "a heavier blade");
        World w = Taught(Here, Close, Command.HiddenEdge);
        bool began = false;
        List<GameEvent> log = RunUntil(w, y => y.Events.Any(e => e.Kind == EventKind.DuelistHit), y =>
        {
            Command c = !began && y.Duelist == DuelistState.Telegraph || y.DuelistLocked ? Command.HiddenEdge : Command.None;
            began |= c != Command.None;
            return Aim(y, c);
        });
        Equal(40, log.Last(e => e.Kind == EventKind.DuelistHit).Amount, "drawn on the beat");
        Check(w.Duelist == DuelistState.Recover && w.PlayerHp == 100, "his blow was not broken");
        Run(w, 1150);
        Equal(DuelistState.Recover, w.Duelist, "he came back too soon");
        Run(w, 100);
        Check(w.Duelist != DuelistState.Recover, "he never came back");
        w = Taught(Here, Off, Command.HiddenEdge);
        Use(w, Command.HiddenEdge, Close, 300);
        log = Run(w, 20, y => new PlayerInput { AimPoint = Close, Move = new Vec2(1, 0) });
        Check(log.Any(e => e.Kind == EventKind.ArtLost) && w.Action == PlayerAction.None && w.QiMilli == 60000, "walking keeps the stance, or it cost something");

        // Hoan Anh: with a planted sword, and with the flying one.
        w = Taught(Here, Off, Command.ShadowSwap);
        var there = new Vec2(8, 2);
        Use(w, Command.ShadowSwap, there, 400);
        Check(w.Marker != null && Vec2.Distance(w.Marker.Position, there) < 0.15f && w.PlayerPos.X < 5.1f, "planted");
        Use(w, Command.ShadowSwap, there, 400);
        Check(w.Marker == null && Vec2.Distance(w.PlayerPos, there) < 0.15f, "did not change places: " + w.PlayerPos);
        Check(Use(w, Command.ShadowSwap, there, 20).Any(e => e.Kind == EventKind.CommandRefused && e.Tag == "cooldown"), "again at once");
        w = Taught(Here, Off, Command.ShadowSwap);
        Use(w, Command.Skill, there, 600);
        Check(w.Sword != SwordLeg.None, "no sword in the air");
        Run(w, 10, y => new PlayerInput { AimPoint = there, Press = Command.ShadowSwap });
        RunUntil(w, y => y.Events.Any(e => e.Kind == EventKind.ArtReleased), y => new PlayerInput { AimPoint = there, Press = y.Action == PlayerAction.None ? Command.ShadowSwap : Command.None });
        Check(w.PlayerPos.X > 6 && w.Sword == SwordLeg.Back && Vec2.Distance(w.SwordPos, Here) < 1, "the flying sword stayed: me " + w.PlayerPos + ", it " + w.SwordPos);

        // Tam Tinh Toa: three stakes hold somebody until he has pushed long enough.
        w = Taught(Here, new Vec2(8, 1.7f), Command.ThreeStars, Command.ShadowSwap);
        var pin = new Vec2(8, 1.7f);
        Vec2[] corners = { new Vec2(7, 0.9f), new Vec2(9.2f, 0.9f), new Vec2(8, 3.2f) };
        for (int i = 0; i < 3; i++) { log = Use(w, Command.ThreeStars, corners[i], 340, pin); Equal(i == 2, w.StarsClosed, "closed after " + (i + 1)); }
        Check(log.Any(e => e.Kind == EventKind.DuelistHit && e.Amount == 12), "closing did nothing");
        bool Inside() => Geometry.InTriangle(w.DuelistPos, w.Stars[0].Position, w.Stars[1].Position, w.Stars[2].Position);
        long closed = w.TimeMs;
        while (w.StarsClosed) { Check(Inside(), "he walked through a wall of swords"); w.Tick(new PlayerInput { AimPoint = Close, Move = new Vec2(-1, 0) }); }
        Check(w.TimeMs - closed >= 1000 && w.TimeMs - closed < 5000 && w.Stars.Count == 2, "broke after " + (w.TimeMs - closed));
        Check(!w.Events.Any(e => e.Kind == EventKind.CommandRefused), "refused");
        Vec2 star = w.Stars[0].Position, me = w.PlayerPos;
        if (Vec2.Distance(star, me) < 5) { Use(w, Command.ShadowSwap, star, 130); Check(Vec2.Distance(w.PlayerPos, star) < 0.3f && w.Stars[0].Position.Equals(me) || w.Stars.Count == 0, "a stake does not change places"); }
    }

    static void ArtsTalisman()
    {
        var end = new Vec2(10, 2);
        // Water slows, wets, and carries lightning to both.
        float Walked(bool wet)
        {
            World x = Taught(Here, new Vec2(9.5f, 2), Command.Water);
            Use(x, wet ? Command.Water : Command.None, end, 500, new Vec2(9.5f, 2));
            float from = x.DuelistPos.X;
            Run(x, 500, y => new PlayerInput { AimPoint = end });
            return from - x.DuelistPos.X;
        }
        Check(Math.Abs(Walked(true) / Walked(false) - 0.7f) < 0.03f, "water slows to " + Walked(true) / Walked(false));
        List<GameEvent> Struck(Vec2 me, Vec2 at, bool water, out World x)
        {
            x = Taught(Here, new Vec2(9, 2), Command.Water, Command.Lightning);
            if (water) Use(x, Command.Water, end, 500, new Vec2(9, 2));
            x.PlayerPos = me;
            return Use(x, Command.Lightning, at, 900, new Vec2(9, 2));
        }
        int Hit(List<GameEvent> l) => l.Where(e => e.Kind == EventKind.DuelistHit).Sum(e => e.Amount);
        World w;
        Equal(22, Hit(Struck(Here, new Vec2(9, 2), false, out w)), "dry");
        Check(w.PlayerHp == 100, "it struck the one who called it");
        Equal(34, Hit(Struck(new Vec2(5, 4), new Vec2(9, 2), true, out w)), "wet");
        Check(w.PlayerHp == 100, "outside the water");
        Equal(34, Hit(Struck(new Vec2(6, 2), new Vec2(6.5f, 2.6f), true, out w)), "through the water");
        Equal(89, w.PlayerHp, "the water does not choose");
        Equal(0, Hit(Struck(new Vec2(6, 2), new Vec2(6.5f, 2.6f), false, out w)), "no water, no way there");

        // Ice: a wall that somebody will break.
        w = Taught(Here, new Vec2(6.9f, 2), Command.IceMirror);
        var foe = new Vec2(6.9f, 2);
        Use(w, Command.IceMirror, new Vec2(6, 2), 300, foe);
        Check(w.Ice != null && w.Columns.Count == w.Opening.Dock.Solid.Count + 5 && !w.LineClear(w.PlayerPos, foe), "no wall");
        List<GameEvent> log = RunUntil(w, y => y.Ice == null, y => new PlayerInput { AimPoint = foe });
        Check(log.Any(e => e.Kind == EventKind.IceBroken && e.Tag == "foe") && w.PlayerHp == 90, "he broke it and I have " + w.PlayerHp);
        Equal(w.Opening.Dock.Solid.Count, w.Columns.Count, "the wall is still solid");
        w = Taught(Here, foe, Command.IceMirror);
        Use(w, Command.IceMirror, new Vec2(6, 2), 480, foe);
        log = Use(w, Command.Slash, foe, 200, foe);
        Check(w.Ice == null && log.Any(e => e.Kind == EventKind.DuelistHit && e.Tag == "art.ice" && e.Amount == 10), "my own hand sends the pieces the other way");
        w = Taught(Here, new Vec2(8, 2), Command.IceMirror, Command.Water);
        Use(w, Command.Water, end, 500, new Vec2(8, 2));
        Use(w, Command.IceMirror, new Vec2(6.5f, 2), 300, new Vec2(8, 2));
        Check(w.Strips[0].Frozen && w.FoeRooted, "water under ice");
        Vec2 stuck = w.DuelistPos;
        Run(w, 600, y => new PlayerInput { AimPoint = end });
        Check(Vec2.Distance(stuck, w.DuelistPos) < 0.01f, "he walks in ice");
        Run(w, 6000, y => { y.DuelistPos = Off; return new PlayerInput { AimPoint = end }; });
        Check(w.Ice == null && w.Strips.Count == 0 && w.Columns.Count == w.Opening.Dock.Solid.Count, "it never melts");

        // Reading things backwards.
        w = Taught(Here, new Vec2(9.4f, 2), Command.Water, Command.Reverse, Command.IceMirror);
        Check(Use(w, Command.Reverse, end, 20, new Vec2(9.4f, 2)).Any(e => e.Tag == "nothing_to_read") && w.QiMilli == 60000, "read nothing");
        Use(w, Command.Water, end, 500, new Vec2(9.4f, 2));
        Use(w, Command.Reverse, new Vec2(9, 2), 700, new Vec2(9.4f, 2));
        Check(w.Strips[0].Reversed, "still running out");
        float before = w.DuelistPos.X;
        Run(w, 300, y => new PlayerInput { AimPoint = end });
        Check(before - w.DuelistPos.X > 1, "it pulls only " + (before - w.DuelistPos.X));
        w = Taught(Here, Off, Command.Reverse, Command.IceMirror);
        Use(w, Command.IceMirror, new Vec2(7, 2), 500);
        Use(w, Command.Reverse, new Vec2(7, 2), 700);
        Check(w.Ice == null && w.Strips.Count == 1 && !w.Strips[0].Frozen, "ice read backwards is water");
    }

    static void ArtsBody()
    {
        World w = Taught(Here, Close, Command.SinkMountain, Command.BreakGate, Command.QuakeStep, Command.MendBlood);
        Check(Use(w, Command.BreakGate, Close, 20, Close).Any(e => e.Tag == "no_force"), "struck with nothing");
        List<GameEvent> log = RunUntil(w, y => y.Duelist == DuelistState.Recover, y => Aim(y, y.DuelistLocked && y.Action == PlayerAction.None ? Command.SinkMountain : Command.None));
        Check(w.PlayerHp == 100 - 8 && w.Force == 2 && w.Action == PlayerAction.Braced && log.Any(e => e.Kind == EventKind.BraceHeld), "braced: " + w.PlayerHp + ", force " + w.Force);
        log = RunUntil(w, y => y.Events.Any(e => e.Kind == EventKind.DuelistHit), y => Aim(y, y.Action == PlayerAction.None ? Command.BreakGate : Command.None));
        Check(log.Last(e => e.Kind == EventKind.DuelistHit).Amount == 10 + 18 && w.Force == 0, "the push");
        Run(w, 1100);
        Equal(DuelistState.Recover, w.Duelist, "he did not stagger");

        // From behind it is no stance at all, and force comes from cuts and goes away.
        w = Taught(Here, Close, Command.SinkMountain);
        RunUntil(w, y => y.Wounds.Count == 1, y => new PlayerInput { AimPoint = new Vec2(1, 2), Press = y.DuelistLocked && y.Action == PlayerAction.None ? Command.SinkMountain : Command.None });
        Check(w.PlayerHp == 75 && w.Force == 0, "braced backwards");
        w = Taught(Here, Close, Command.MendBlood);
        Use(w, Command.Slash, Close, 200, Close);
        Equal(1, w.Force, "a cut");
        w.DuelistPos = Off; w.PlayerHp = 50;
        Use(w, Command.MendBlood, Off, 800, Off);
        Check(w.PlayerHp == 57 && w.Force == 0, "mended to " + w.PlayerHp);
        w = Taught(Here, Close, Command.QuakeStep);
        Use(w, Command.Slash, Close, 200, Close);
        Run(w, 4100, y => { y.DuelistPos = Off; return new PlayerInput { AimPoint = Off }; });
        Equal(0, w.Force, "force never fades");

        // Bo Chan breaks even a blow that is already on its way.
        w = Taught(Here, Close, Command.QuakeStep);
        RunUntil(w, y => y.DuelistLocked);
        Use(w, Command.QuakeStep, Close, 300);
        Check(w.PlayerHp == 100 && w.Duelist == DuelistState.Recover && w.DuelistHp == 72, "the ground did not shake him");

        // A miss leaves one open for longer than a hit.
        w = Taught(Here, Off, Command.BreakGate, Command.SinkMountain);
        w.RehearseForce(3);
        Use(w, Command.BreakGate, Close, 900);
        Check(w.Action == PlayerAction.ArtRecovery && w.Force == 0, "a miss costs nothing");
        Use(w, Command.None, Close, 200);
        Equal(PlayerAction.None, w.Action, "stuck");
    }

    static void ArtsAtPeace()
    {
        World w = Taught(Here, Close, Command.QuakeStep, Command.Water, Command.ThreeStars, Command.BreakGate);
        w.Duelist = DuelistState.Peace;
        Use(w, Command.QuakeStep, Close, 400, Close);
        Use(w, Command.Water, Close, 500, Close);
        Check(w.DuelistHp == 80 && w.Duelist == DuelistState.Peace && !w.DuelistWarned && !w.FoeWet, "what lies on the ground hurt a man at peace");
        w.RehearseForce(1);
        List<GameEvent> log = Use(w, Command.BreakGate, Close, 400, Close);
        Check(log.Any(e => e.Kind == EventKind.DuelistCaughtBlow) && w.DuelistHp == 80 && w.Duelist == DuelistState.Peace, "the first blow is turned aside");
        // Hit while casting: only time is lost, unless something steadies the hand.
        w = Taught(Here, Off, Command.Lightning);
        Use(w, Command.Lightning, Close, 100);
        w.DamagePlayer(5, "test");
        Check(w.Action == PlayerAction.None && w.QiMilli == 60000, "knocked out of a talisman");
        w.PutOn(w.Gain("hands.porter", "found", null));
        Use(w, Command.Lightning, Close, 100);
        w.DamagePlayer(5, "test");
        Equal(PlayerAction.ArtWindup, w.Action, "steady hands");
    }

    static void ArtsInTheStorm()
    {
        FolkCatalog folk = WithArts();
        World Storm(params Command[] arts)
        {
            World x = AtVein();
            x.Settled(folk);
            foreach (Command c in arts) x.LearnArt(c);
            x.BreakThrough();
            RunUntil(x, y => y.Bolts.Count > 0, y => new PlayerInput { AimPoint = Off });
            return x;
        }
        World w = Storm(Command.Reverse);
        Use(w, Command.Reverse, Off, 700);
        Check(w.Bolts.Count == 0 && w.Sparks.Count == 1 && w.PlayerHp == w.MaxHp, "a bolt read backwards");
        w = Storm(Command.Water);
        Vec2 me = w.PlayerPos;
        Use(w, Command.Water, me + new Vec2(3, 0), 500);
        RunUntil(w, y => y.Bolts.Count > 0 && y.Bolts[0].Locked, y => new PlayerInput { AimPoint = Off });
        Vec2 mark = w.Bolts[0].Position;
        RunUntil(w, y => y.Events.Any(e => e.Kind == EventKind.BoltStruck), y => { y.PlayerPos = me + new Vec2(2.6f, 0); return new PlayerInput { AimPoint = Off }; });
        Check(Vec2.Distance(mark, w.PlayerPos) > w.Way.BoltRadius && w.TrialHits == 1, "water does not carry the sky");
        w = Storm(Command.IceMirror);
        Use(w, Command.IceMirror, w.PlayerPos + new Vec2(1, 0), 300);
        RunUntil(w, y => y.Bolts.Count > 0 && y.Bolts[0].Locked, y => new PlayerInput { AimPoint = Off });
        Check(w.BurntWood.All(i => i < w.Paths.Columns.Count + w.Search.Snags.Count) && !w.Bolts[0].OnWood, "ice draws lightning");
        w.TravelTo(Place.Landing);

        // Sparring against the shape of the man one killed teaches how he stood.
        w = AtVein(Realm.Foundation);
        w.Settled(folk);
        w.Duelist = DuelistState.Dead;
        w.DuelistHp = 0;
        w.Spar();
        List<GameEvent> log = Run(w, 10);
        for (int i = 0; i < 60 && w.Sparring; i++) log.AddRange(Run(w, 1000, Stormwise));
        Check(log.Any(e => e.Tag == "spar_won") == w.KnowsArt(Command.HiddenEdge), "won and learned differ");
        Check(w.KnowsArt(Command.HiddenEdge), "never won");
        Check(w.Marker == null && w.Strips.Count == 0 && w.Force == 0, "something was left behind");
    }

    static void ArtsLearned()
    {
        GameFlow f = AtTemple();
        World w = f.World;
        w.Coins = 60;
        int day = w.Day;
        Equal(f.T("talk.lesson.talisman.ice_mirror"), Choose(f, Abbot, "talk.ask.matters", "talk.ask.lessons", "talk.ask.lesson"), "the abbot");
        Check(w.KnowsArt(Command.IceMirror) && w.Coins == 44 && w.Day == day + 2 && f.Message.StartsWith(f.T("ui.art.learned")), "paid and learned");
        Equal(1, f.Bar.SlotOf("talisman.ice_mirror"), "no slot for it");
        Choose(f, Wanderer, "talk.ask.lessons", "talk.ask.lesson");
        Check(w.KnowsArt(Command.ThreeStars) && !Offered(f, Wanderer, "talk.ask.lessons"), "he teaches it twice");
        w.Coins = 0;
        Equal(f.T("talk.lesson.poor"), Choose(f, Abbot, "talk.ask.matters", "talk.ask.lessons", "talk.ask.lesson"), "for nothing");

        // The same art lies in a box. A book is read once and is gone.
        SpotState box = w.Spots.Find(s => s.Def.Id == "temple.sutra");
        Stand(f, box.Def.Position + new Vec2(0, 0.3f));
        w.Take(box, "book.reverse");
        Item book = w.Bag.Find(i => i.Def.Teaches != null);
        Check(book != null && book.How == "stolen" && w.OwedTo(Abbot) == 20, "taken");
        f.Press(GameAction.Inventory); f.PointAt(book);
        Check(f.EffectsOf(book.Def)[0].Contains(f.T("ability.talisman.reverse")), "what the book says");
        f.UsePicked();
        Check(w.KnowsArt(Command.Reverse) && !w.Bag.Contains(book) && w.OwedTo(Abbot) == 20, "read");
        f.Press(GameAction.Inventory);
        Item second = w.Gain("book.reverse", "found", null);
        f.Press(GameAction.Inventory); f.PointAt(second); f.UsePicked();
        Check(w.Bag.Contains(second) && f.Message == f.T("ui.bag.known_art"), "read twice");
        f.Press(GameAction.Inventory);

        // The porter teaches those who have carried with him, and nobody teaches a thief.
        w.TravelTo(Place.Landing);
        Check(!Offered(f, Porter, "talk.ask.lessons"), "a stranger");
        w.Haul();
        Choose(f, Porter, "talk.ask.lessons", "talk.ask.lesson");
        Check(w.KnowsArt(Command.SinkMountain) && !w.KnowsArt(Command.BreakGate), "the first thing");
        for (int i = 0; i < 3; i++) w.Haul();
        Check(w.LessonsFrom(Porter).Single().Art.Command == Command.BreakGate, "the second thing");
        Check(w.LessonsFrom(World.DuelistId).Count == 1 && w.LessonsFrom(World.FerrymanId).Count == 0, "too early");
        w.Hear("lamp_night");
        Equal(1, w.LessonsFrom(World.FerrymanId).Count, "after she has told");

        // More arts than keys: the last ones wait on the board.
        f.Press(GameAction.Back); f.Press(GameAction.Back);
        foreach (string id in ArtCatalog.Ids) w.LearnArt(SkillBook.Find(id).Command);
        w.Realm = Realm.Core;
        w.RehearseCompanion(CompanionsDef.Weasel, 0); // an order is a skill, too
        Frames(f, 2);
        Check(Enumerable.Range(0, SkillBar.Count).All(i => f.Bar[i] != null) && f.Bar.Met.Count == SkillBook.All.Length, "the bar is not full");
        foreach (BarSkill s in SkillBook.All) { Whole(f.NoteOf(s)); f.FaceOf(s); }
    }

    static void ArtsSaved() => WithStore(store =>
    {
        // Written by the version before the arts, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v10.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath);
        f.Press(GameAction.Load);
        Equal(f.T("ui.load.done"), f.Message, "the old save");
        World w = f.World;
        Equal("belt.rope feet.straw hands.porter heal.powder robe.road weapon.plain", BagOf(w), "things");
        Equal("qi.draw qi.circuit - - - sword.slash - - - - - sword.returning_wind body.dash", Slots(f.Bar), "the bar");
        Check(w.Place == Place.Temple && w.Hauls == 3 && w.Coins == 47 && w.Realm == Realm.Foundation, "the rest");
        Check(SkillBook.All.Count(s => s.Id != SkillBook.Slash && w.KnowsArt(s.Command)) == 0, "arts out of nowhere");
        Check(w.Spots.Find(s => s.Def.Id == "reeds.sleeve").Items.Count == 1 && w.Spots.Find(s => s.Def.Id == "temple.sutra").Items.Count == 1, "the new places are empty");
        w.LearnArt(Command.Water); w.LearnArt(Command.BreakGate);
        Frames(f, 2);
        Use(w, Command.Water, w.PlayerPos + new Vec2(2, 0), 600);
        f.Press(GameAction.Save);
        Equal(f.T("ui.save.done"), f.Message, "saving");
        string text = File.ReadAllText(store.MainPath);
        GameFlow g = Started(store.MainPath);
        g.Press(GameAction.Load);
        World b = g.World;
        Check(b.KnowsArt(Command.Water) && b.KnowsArt(Command.BreakGate) && !b.KnowsArt(Command.Reverse) && b.ArtReadyAt(Command.Water) == w.ArtReadyAt(Command.Water), "what was learned");
        Equal(Slots(f.Bar), Slots(g.Bar), "where it sat");
        g.Press(GameAction.Save);
        Equal(text, File.ReadAllText(store.MainPath), "saved again");
        Throws<DataException>(() => SaveCodec.Read(text.Replace("\"id\": \"body.break_gate\"", "\"id\": \"body.nothing\""), tuning, wind, WithArts(), Words()), "an unknown art");
        Throws<DataException>(() => SaveCodec.Read(text.Replace("\"id\": \"body.break_gate\"", "\"id\": \"talisman.water\""), tuning, wind, WithArts(), Words()), "one art twice");
    });

    /// <summary>Everything pressed at random, at the landing and against the shade: nothing breaks and the same presses give the same fight.</summary>
    static void ArtsAtRandom()
    {
        FolkCatalog folk = WithArts();
        string Play(int seed, bool spar)
        {
            World w;
            if (spar) { w = AtVein(seed % 2 == 0 ? Realm.Foundation : Realm.Core); w.Settled(folk); }
            else { w = Taught(new Vec2(4 + seed % 5, 2), new Vec2(12, 3)); if (seed % 3 == 0) Grow(w, Realm.Core); }
            foreach (string id in ArtCatalog.Ids) w.LearnArt(SkillBook.Find(id).Command);
            if (spar) w.Spar();
            var r = new Random(seed);
            var log = new List<GameEvent>();
            Vec2 move = Vec2.Zero, aim = Vec2.Zero;
            for (int i = 0; i < 3000 && w.PlayerAlive && (!spar || w.Sparring); i++)
            {
                if (i % 15 == 0) { move = new Vec2((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1); aim = (spar ? w.ShadePos : w.DuelistPos) + new Vec2((float)r.NextDouble() * 3 - 1.5f, (float)r.NextDouble() * 3 - 1.5f); }
                w.Tick(new PlayerInput { AimPoint = aim, Move = r.Next(3) == 0 ? Vec2.Zero : move, Press = i % 12 == 0 ? (Command)r.Next((int)Command.MendBlood + 1) : Command.None });
                log.AddRange(w.Events);
                Check(w.QiMilli >= 0 && w.QiMilli <= w.MaxQi * 1000 && w.PlayerHp >= 0 && w.PlayerHp <= w.MaxHp && w.Force >= 0 && w.Force <= World.MaxForce, "numbers out of range, seed " + seed);
                Check(w.PlayerPos.IsFinite && w.DuelistPos.IsFinite && w.ShadePos.IsFinite && w.PlayerPos.X >= 0.29f && w.PlayerPos.X <= w.Floor.X - 0.29f && w.PlayerPos.Y >= 0.29f && w.PlayerPos.Y <= tuning.WaterEdgeY, "out of the field, seed " + seed + " " + w.PlayerPos);
                Check(w.Stars.Count <= 3 && w.Strips.Count <= World.MaxStrips && w.StarsClosed == (w.StarsClosed && w.Stars.Count == 3), "too much on the ground");
            }
            if (spar && !w.Sparring) Check(w.PlayerHp == w.MaxHp, "a sparring left a mark");
            return Log(log);
        }
        int releases = 0;
        for (int seed = 1; seed <= 120; seed++)
            foreach (bool spar in new[] { false, true })
            {
                string one = Play(seed, spar);
                Check(seed > 20 || one == Play(seed, spar), "not the same twice, seed " + seed);
                releases += one.Split(new[] { "ArtReleased" }, StringSplitOptions.None).Length - 1;
            }
        Check(releases > 1500, "only " + releases + " arts were used");
    }
}
