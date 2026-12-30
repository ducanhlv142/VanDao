using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

/// <summary>Young beasts: winning them over, walking with them, and the man with the empty yard.</summary>
static partial class CoreTests
{
    static readonly (string id, Place land)[] Young = { (CompanionsDef.Weasel, Place.Plain), (CompanionsDef.Otter, Place.Coast), (CompanionsDef.Cat, Place.Town) };
    static readonly string[] AllBeasts = { CompanionsDef.Weasel, CompanionsDef.Otter, CompanionsDef.Cat, CompanionsDef.Dog };

    /// <summary>Its land, its hour, nobody else about.</summary>
    static void Hush3(GameFlow f) { World w = f.World; Tame(w); if (w.AtPlain) Calm(w); if (w.AtCoast) StillSea(w); if (w.InTown) { w.TownMs = MsOf(w, TownHour.Night); w.Watch.Clear(); } w.PlayerHp = w.MaxHp; }
    static GameFlow NearYoung(string id, string seed, float away = 7)
    {
        Place land = Young.First(y => y.id == id).land; GameFlow f = Over(land, seed); World w = f.World; Hush3(f); Frames(f, 1); Vec2 home = w.BeastSpot(land, id), at = home;
        var ways = new WayFinder(w.LandMap.Ground, w.Floor, tuning.PlayerRadius);
        for (int k = 0; k < 48; k++) { double a = k * Math.PI / 24; Vec2 p = home + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * away; if (p.X > 1 && p.Y > 1 && p.X < w.Floor.X - 1 && p.Y < w.Floor.Y - 1 && ways.Clear(p, home) && (land != Place.Coast || w.DepthAt(p) <= 0.02f)) { at = p; break; } }
        Stand(f, at); return f;
    }
    /// <summary>Hands that only know what was there a moment ago.</summary>
    static Func<World, PlayerInput> Gentle(int lateMs)
    {
        var moods = new Queue<WildMood>(); var marks = new Queue<Vec2?>(); var crumbs = new Queue<Vec2>();
        return w =>
        {
            w.Watch.Clear(); Wildling b = w.Wild; if (b == null) return new PlayerInput { AimPoint = w.PlayerPos };
            int late = lateMs / 10; moods.Enqueue(b.Mood); WildMood mood = moods.Count > late ? moods.Dequeue() : WildMood.Watch; marks.Enqueue(b.Thrown ? b.Mark : (Vec2?)null); Vec2? mark = marks.Count > late ? marks.Dequeue() : null; Vec2 to = Vec2.Zero;
            if (b.Def.Bond == BondKind.Creep) to = mood == WildMood.Calm ? b.Position - w.PlayerPos : Vec2.Zero;
            else if (b.Def.Bond == BondKind.Catch) to = !b.Engaged ? b.Position - w.PlayerPos : mark is Vec2 m && Vec2.Distance(m, w.PlayerPos) > 0.2f ? m - w.PlayerPos : Vec2.Zero;
            else { if (!b.Engaged) to = b.Position - w.PlayerPos; else { crumbs.Enqueue(b.Position); while (crumbs.Count > 1 && Vec2.Distance(crumbs.Peek(), w.PlayerPos) < 0.3f) crumbs.Dequeue(); if (Vec2.Distance(b.Position, w.PlayerPos) > 3.2f) to = crumbs.Peek() - w.PlayerPos; } }
            return new PlayerInput { AimPoint = b.Position, Move = to.Length < 0.05f ? Vec2.Zero : to.NormalizedOr(Vec2.Zero) };
        };
    }
    static Func<World, PlayerInput> Rude = w => new PlayerInput { AimPoint = w.PlayerPos, Move = w.Wild == null ? Vec2.Zero : (w.Wild.Position - w.PlayerPos).NormalizedOr(Vec2.Zero) };
    static double Woo(GameFlow f, string id, Func<World, PlayerInput> hands) { World w = f.World; long from = w.TimeMs; f.Autopilot = hands; for (int i = 0; i < 9000 && w.CompanionOf(id) == null && !w.IsShy(id); i++) { f.Update(0.01); if (i % 100 == 50 && w.Wild != null && w.Wild.Engaged) Whole(f.TrialLine); } f.Autopilot = Idle; return (w.TimeMs - from) / 1000.0; }

    static void BeastSpots()
    {
        var shapes = new HashSet<string>();
        for (int n = 0; n < 30; n++)
        {
            World w = Started(seed: "map" + n).World;
            foreach (Place land in Wide)
            {
                w.Place = land; WildMap g = w.LandMap.Ground; var names = land == Place.Plain ? new[] { CompanionsDef.Hut, CompanionsDef.Weasel, CompanionsDef.Bowl } : land == Place.Coast ? new[] { CompanionsDef.Otter, CompanionsDef.Leash } : new[] { CompanionsDef.Cat }; var spots = names.Select(x => w.BeastSpot(land, x)).ToList();
                Check(g.AllReached(spots, w.Floor, tuning.PlayerRadius), "cut off on " + land + " in map" + n); shapes.Add(land + string.Join(";", spots));
                foreach (Vec2 at in spots) { Check(!g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.5f), "inside something"); Check(g.Gates.Values.All(p => Vec2.Distance(p, at) >= 4) && w.VeinOf(land).Eyes.All(p => Vec2.Distance(p, at) > 2.2f) && w.HerbsOf(land).Beds.All(b => Vec2.Distance(b.at, at) > 2.2f) && w.Insight.Places.Where(p => p.Land == land).All(p => Vec2.Distance(w.SpotOf(p), at) > 2.2f), "on top of something on " + land + " in map" + n); }
                if (land == Place.Plain) foreach (string t in FeudDef.Trades) Check(Vec2.Distance(w.FeudCamp(t), spots[0]) > 2.2f, "in somebody's camp in map" + n);
            }
        }
        Equal(90, shapes.Count, "every world the same");
        World one = Started(seed: "w1").World, two = Started(seed: "w1").World; one.BeastSpot(Place.Plain, "hut"); Check(one.FeudCamp("flagmaker").Equals(two.FeudCamp("flagmaker")) && one.SpotOf(one.Insight.Places[0]).Equals(two.SpotOf(two.Insight.Places[0])), "an older world moved");
    }

    static void BeastBonds()
    {
        string told = "";
        foreach (var y in Young)
        {
            int good = 0, slow = 0, rude = 0; double time = 0;
            for (int n = 0; n < 6; n++)
            {
                GameFlow f = NearYoung(y.id, "w" + n); World w = f.World; Check(w.Wild != null && w.HasMet(y.id), y.id + " is not there in w" + n); Whole(f.Message); Whole(f.BeastTodoLine); Check(f.BeastMarks().Any(m => m.found), "not on the map"); double s = Woo(f, y.id, Gentle(250)); if (w.CompanionOf(y.id) != null) { good++; time += s; Equal(GameScreen.Talk, f.Screen, "nothing was said"); Whole(f.TalkLine); CloseBoard(f); Check(w.Walking.Def.Id == y.id && w.AllyHere && f.Bar.SlotOf(SkillBook.Beast) >= 0, "not at the side"); Frames(f, 2); Check(w.Wild?.Def.Id != y.id && !f.BeastMarks().Any(m => m.at.Equals(w.BeastSpot(w.Place, y.id))), "a second one"); }
                f = NearYoung(y.id, "w" + n); Woo(f, y.id, Gentle(420)); if (f.World.CompanionOf(y.id) != null) slow++;
                f = NearYoung(y.id, "w" + n); w = f.World; Woo(f, y.id, y.id == CompanionsDef.Otter ? (Func<World, PlayerInput>)(x => x.Wild != null && !x.Wild.Engaged ? Rude(x) : new PlayerInput { AimPoint = x.PlayerPos }) : Rude); if (w.CompanionOf(y.id) != null) rude++;
                else { Check(w.IsShy(y.id) && w.Wild?.Def.Id != y.id, "not frightened"); Whole(f.Message); Frames(f, 5); Check(w.Wild?.Def.Id != y.id, "back at once"); w.PassDays(1); Hush3(f); Stand(f, w.BeastSpot(y.land, y.id) + new Vec2(0, -3)); Check(w.Wild != null, "never came back"); }
            }
            told += y.id + " " + good + "/6 (" + (time / Math.Max(1, good)).ToString("0") + "s), chậm " + slow + "/6, ẩu " + rude + "/6  "; Check(good >= 5 && rude <= 1, y.id + ": " + good + " " + slow + " " + rude);
        }
        Console.WriteLine("      (" + told + ")");
        // The cat only goes round at night, and nothing shows itself while the player flies or fights.
        GameFlow t = NearYoung(CompanionsDef.Cat, "w1"); t.World.TownMs = MsOf(t.World, TownHour.Day); Frames(t, 1); Check(t.World.Wild?.Def.Id != CompanionsDef.Cat, "by day");
    }

    static World WithBeast(string foe, string id, int growth, out GameFlow f) { World w = Meeting(foe, out f); w.RehearseCompanion(id, growth); w.PlayerHp = w.MaxHp; w.QiMilli = w.MaxQi * 1000; return w; }
    static void BeastOrders()
    {
        foreach (string id in AllBeasts)
            for (int stage = 0; stage < 3; stage++)
            {
                World w = WithBeast("boar", id, stage == 0 ? 0 : stage == 1 ? 4 : 10, out GameFlow f); Equal(stage, w.StageOf(w.Walking), "stage"); CompanionDef d = w.Walking.Def; int qi = w.QiMilli, hp = w.ShadeHp; var log = new List<GameEvent>(); w.Tick(new PlayerInput { AimPoint = w.ShadePos, Press = Command.Beast }); log.AddRange(w.Events); Check(log.Any(e => e.Kind == EventKind.BeastOrdered), id + " did not go: " + string.Join(",", log.Select(e => e.Kind))); Check(w.QiMilli <= qi - d.Qi * 1000, "for nothing");
                bool lured = false, under = false; for (int i = 0; i < 700 && w.ShadeHere; i++) { w.PlayerHp = w.MaxHp; w.Tick(new PlayerInput { AimPoint = w.ShadePos }); log.AddRange(w.Events); lured |= w.Ally == AllyAct.Taunt; under |= w.AllyUnder; if (w.Ally == AllyAct.Follow && i > 60) break; }
                Check(w.ShadeHp < hp && log.Any(e => e.Kind == EventKind.BeastStruck), id + " did nothing"); Check(w.Ally == AllyAct.Follow, "never came back"); Check(lured == (id == CompanionsDef.Cat) && under == (id == CompanionsDef.Weasel), "the wrong trick"); w.Tick(new PlayerInput { AimPoint = w.ShadePos, Press = Command.Beast }); Check(w.Events.Any(e => e.Kind == EventKind.CommandRefused), "no rest at all"); if (id == CompanionsDef.Otter) Check(w.Strips.Count > 0, "no water");
            }
        // A raised arm comes down again.
        World b = WithBeast("boar", CompanionsDef.Dog, 4, out _); RunUntil(b, x => x.Shade == ShadePhase.Telegraph, x => { x.PlayerHp = x.MaxHp; return new PlayerInput { AimPoint = x.ShadePos }; }); b.Tick(new PlayerInput { AimPoint = b.ShadePos, Press = Command.Beast }); var after = Run(b, 700); Check(!after.Any(e => e.Kind == EventKind.PlayerHit), "barked and hit all the same"); Check(after.Any(e => e.Kind == EventKind.BeastStruck && e.Amount == 12), "no louder");
        GameFlow q = Over(Place.Plain); Hush3(q); World p = q.World; p.Tick(new PlayerInput { AimPoint = p.PlayerPos, Press = Command.Beast }); Check(p.Events.Any(e => e.Kind == EventKind.CommandRefused && e.Tag == "no_beast"), "whom"); foreach (string r in new[] { "no_beast", "beast_busy", "beast_tired" }) Whole(q.T("ui.refused." + r));
        // It keeps up, whatever stands in the way.
        foreach (Place land in Wide) { GameFlow f = Over(land); World w = f.World; Hush3(f); w.RehearseCompanion(CompanionsDef.Weasel, 0); var r = new Random(4); Vec2 go = new Vec2(1, 0); float far = 0; for (int i = 0; i < 4000; i++) { if (i % 60 == 0) go = new Vec2((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1); if (i % 200 == 0) Hush3(f); w.Tick(new PlayerInput { AimPoint = w.PlayerPos + go, Move = go }); far = Math.Max(far, Vec2.Distance(w.AllyPos, w.PlayerPos)); } Check(far < 9 && w.AllyPos.IsFinite, "left behind on " + land + ": " + far); }
    }

    static void BeastNose()
    {
        GameFlow f = Over(Place.Plain, "w1"); World w = f.World; Hush3(f); SpotState s = w.Spots.Find(x => x.Def.Place == Place.Plain && x.Def.Nook >= 0 && !x.Empty); Vec2 at = w.SpotAt(s); w.Hear("beast.clue.bowl");
        w.RehearseCompanion(CompanionsDef.Dog, 4); Stand(f, at + new Vec2(-4, 0)); w.RehearseAlly(AllyAct.Follow); w.Tick(new PlayerInput { AimPoint = at, Press = Command.Beast }); GameEvent e = w.Events.Find(x => x.Kind == EventKind.BeastPoints); Check(e.Kind == EventKind.BeastPoints && e.Amount == 1 && w.Ally == AllyAct.Point, "found nothing"); 
        w.RehearseCompanion(CompanionsDef.Weasel, 0); Stand(f, at + new Vec2(-4, 0)); Frames(f, 3); Check(w.Ally == AllyAct.Follow, "idle"); Whole(f.Message ?? "-"); Check(f.Message != null && f.Message.StartsWith("Chồn cỏ"), "a weasel that smells nothing: " + f.Message); var smelt = Run(w, 6000).Where(x => x.Kind == EventKind.BeastSmells).ToList(); Check(!smelt.Any(x => Vec2.Distance(x.Position, at) < 0.1f), "says it twice");
        // By night the cat draws one of the watch away.
        GameFlow g = Streets(); World t = g.World; t.RehearseCompanion(CompanionsDef.Cat, 0); t.TownMs = MsOf(t, TownHour.Night); Frames(g, 5); Tame(t); if (t.Watch.Count > 0) { Watchman m = t.Watch[0]; float see = t.SightOf(m); Stand(g, m.Position + new Vec2(-3, 0)); t.RehearseAlly(AllyAct.Follow); t.Tick(new PlayerInput { AimPoint = m.Position, Press = Command.Beast }); Check(t.Watch.Any(x => x.State == WatchState.Search) && t.Events.Any(x => x.Kind == EventKind.BeastPoints && x.Amount == 2), "nobody went after it"); t.CallAlong(null); Check(t.SightOf(m) > see || m.State == WatchState.Chase, "sees as far with it as without"); } else Check(false, "no watch at night");
    }

    static void BeastCare()
    {
        GameFlow f = Over(Place.Plain, "w1"); World w = f.World; Hush3(f); Frames(f, 1); f.Press(GameAction.Beast); Equal(f.T("ui.beast.none"), f.Message, "without any"); 
        foreach (var y in Young)
        {
            Companion c = w.RehearseCompanion(y.id, 0); int meals = 0; for (int day = 0; day < 20 && w.StageOf(c) < 2; day++) { Item i = w.Gain(day % 3 == 2 ? "heal.rice" : c.Def.Food, "found", null); w.PassDays(1); Hush3(f); Frames(f, 1); f.Press(GameAction.Beast); if (Offers(f, "ui.beast.others") == false && w.Companions.Count > 1 && !Offers(f, "ui.beast.stroke")) throw new CheckFailed("not that one"); int stage = w.StageOf(c); Whole(f.TalkLine); Check(f.TalkOptions.Count <= 6, "too many"); Choose(f, "ui.beast.feed"); meals++; Whole(f.TalkLine); Check(!Offers(f, "ui.beast.feed"), "twice a day"); Check(!w.Bag.Contains(i), "it ate nothing"); if (w.StageOf(c) > stage) Check(f.TalkLine.Contains(f.T("ui.beast.grew." + y.id + "_" + w.StageOf(c)).Substring(0, 12)), "grew and nobody said so"); Choose(f, "ui.beast.stroke"); Whole(f.TalkLine); CloseBoard(f); }
            Check(w.StageOf(c) == 2 && meals >= 5 && meals <= 9, y.id + " took " + meals + " meals");
        }
        // Names, and who comes along.
        f.Press(GameAction.Beast); Choose(f, "ui.beast.others"); Whole(f.TalkLine); Equal(5, f.TalkOptions.Count, "three, the book and out"); f.Press(GameAction.Choice1); Choose(f, "ui.beast.name"); Equal(GameScreen.Naming, f.Screen, "no board for it"); Whole(f.NamingTitle); Equal(3, f.Suggestions.Count, "names"); f.Press(GameAction.Choice2); string name = f.TypedName; f.Press(GameAction.Interact); Equal(GameScreen.Talk, f.Screen, "stuck in the naming: " + f.NamingProblem); Equal(name, w.Companions[0].Name, "its name"); Check(f.TalkLine.Contains(name), "not called by it"); Choose(f, "ui.beast.call"); Check(w.Walking == w.Companions[0] && f.Message.Contains(name), "did not come: " + f.Message); f.Press(GameAction.Beast); Choose(f, "ui.beast.home"); Check(w.Walking == null && !w.AllyHere, "will not go"); Whole(f.Message);
        f.Press(GameAction.Beast); Check(f.Screen == GameScreen.Talk, "cannot call it back"); CloseBoard(f); Whole(f.NoteOf(SkillBook.Find(SkillBook.Beast))); w.CallAlong(w.Companions[1]); Whole(f.NoteOf(SkillBook.Find(SkillBook.Beast)));
    }

    static void BeastStory()
    {
        foreach (string end in new[] { "stay", "rest", "come" })
        {
            GameFlow f = Over(Place.Plain, "w1"); World w = f.World; string him = w.Beasts.Keeper.Id;
            string At(string option) { if (!w.AtPlain) Visit(f, Place.Plain); Hush3(f); Frames(f, 1); if (f.Screen == GameScreen.Talk) CloseBoard(f); return Tell(f, him, option); }
            bool Would(string key) { Hush3(f); Frames(f, 1); if (f.Screen == GameScreen.Talk) CloseBoard(f); return Asks(f, him, key); }
            At(null); foreach (var y in Young) { At("talk.ask.beast_where"); Check(w.HasHeardOfBeast(y.id), "no word of " + y.id); } Equal(1, f.BeastMarks().Count(m => !m.found), "marked"); Check(!Would("talk.ask.keeper_bowl") && !Would("talk.ask.keeper_owned"), "too early"); At("talk.ask.keeper_master"); At("talk.ask.keeper_dog");
            void Dig(string id, string clue, Place land) { Visit(f, land); Hush3(f); w.RehearseCompanion(CompanionsDef.Dog, 0); w.Companions.RemoveAll(c => c.Def.Id == CompanionsDef.Dog); Stand(f, w.BeastSpot(land, clue)); Check(w.WildThing != "oldthing." + clue, "dug up alone"); w.RehearseCompanion(id, 4); Stand(f, w.BeastSpot(land, clue)); Frames(f, 2); Whole(f.Message); Equal("oldthing." + clue, w.WildThing, "in reach"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); CloseBoard(f); Check(w.Heard.Contains("beast.clue." + clue), "nothing came of it"); Frames(f, 1); Check(w.WildThing != "oldthing." + clue, "twice"); }
            Dig(CompanionsDef.Weasel, CompanionsDef.Bowl, Place.Plain); At("talk.ask.keeper_bowl"); Dig(CompanionsDef.Otter, CompanionsDef.Leash, Place.Coast); At("talk.ask.keeper_leash"); Check(!Would("talk.ask.keeper_owned"), "two are enough");
            w.RehearseCompanion(CompanionsDef.Cat, 0); Stand(f, w.PersonOf(him).Position + new Vec2(-0.8f, -0.6f)); Frames(f, 2); Equal(GameScreen.Talk, f.Screen, "no shadow"); Whole(f.TalkLine); CloseBoard(f); Equal(3, w.BeastCluesFound, "clues"); At(null); At("talk.ask.keeper_owned"); Check(!Would("talk.ask.keeper_owned"), "owns it twice"); foreach (string k in new[] { "stay", "rest", "come" }) Check(Would("talk.ask.keeper_" + k), "no way to " + k);
            int had = w.Companions.Count; string line = At("talk.ask.keeper_" + end), gift = World.PrizeOfKeeper(end); Check(line.Contains(f.NameOf(w.Goods.Find(gift))) && w.Bag.Exists(i => i.Def.Id == gift), "no gift"); Equal(end, w.KeeperEnd, "the end"); Visit(f, Place.Plain); Hush3(f); Frames(f, 1); Equal(end == "stay", w.IsHere(w.PersonOf(him)), "where he is"); Equal(had + (end == "come" ? 1 : 0), w.Companions.Count, "who came"); w.PassDays(4);
            if (end == "stay") { At(null); int bag = w.Bag.Count; At("talk.ask.keeper_feed"); Check(w.Bag.Count == bag + 1 && !Would("talk.ask.keeper_feed"), "a meal"); }
            if (end == "come") { Check(w.Walking?.Def.Id == CompanionsDef.Dog && w.Walking.Name != null, "who walks along"); Hush3(f); Frames(f, 1); f.Press(GameAction.Beast); Whole(f.TalkLine); CloseBoard(f); }
        }
        // What the others noticed.
        GameFlow g = Quiet(); World v = g.World; v.Hear("keeper_dog"); string healer = Trade(v, "healer"); if (healer != null) { Check(Asks(g, healer, "talk.ask.keeper_healer"), "the healer says nothing"); }
    }

    static void BeastWords()
    {
        GameFlow f = Over(Place.Plain); World w = f.World;
        foreach (string id in AllBeasts) { foreach (string k in new[] { "kind.", "names.", "does.", "full.", "look.{0}_0", "look.{0}_1", "look.{0}_2", "stroke.{0}_0", "stroke.{0}_1", "stroke.{0}_2_0", "stroke.{0}_2_1", "stroke.{0}_2_2", "grew.{0}_1", "grew.{0}_2" }) Whole(f.T("ui.beast." + (k.Contains("{") ? k.Replace("{0}", id) : k + id))); foreach (string n in f.T("ui.beast.names." + id).Split('|')) Check(FactionCatalog.Problem(n, new string[0]) == null, "not a name: " + n); w.RehearseCompanion(id, 0); Whole(f.NoteOf(SkillBook.Find(SkillBook.Beast))); }
        foreach (string k in new[] { "fled_gone", "fled_bored", "fled_crowded", "fled_lost", "hint.dig", "hint.still", "hint.hop", "hint.near", "hint.far", "hint.trail", "todo_shy", "todo_keeper", "todo_end", "not_now" }) Whole(f.T("ui.beast." + k)); foreach (string k in new[] { "talk.ask.keeper_peddler", "talk.peddler.keeper", "talk.healer.keeper", "talk.beastkeeper.waiting_1", "talk.beastkeeper.waiting_2", "talk.beastkeeper.waiting_3" }) Whole(f.T(k)); for (int i = 0; i < 3; i++) Whole(f.T("ui.beast.points_" + i).Replace("{0}", "a").Replace("{1}", "b"));
        var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3])); var missing = BeastSprites().Where(n => !drawn.Contains(n)).ToList(); Check(missing.Count == 0, "not drawn: " + string.Join(", ", missing));
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"otter\"", "\"id\": \"weasel\"", "two of one"); Bad("\"id\": \"otter\"", "\"id\": \"whale\"", "a stranger"); Bad("\"bond\": \"Trail\"", "\"bond\": \"Creep\"", "another way"); Bad("\"graceMs\": 150", "\"graceMs\": 1200", "never notices"); Bad("\"flightLessMs\": 100", "\"flightLessMs\": 300", "too quick"); Bad("\"grow2\": 10", "\"grow2\": 3", "old before it is grown"); Bad("\"perkMs\": 450", "\"perkMs\": 455", "half a tick"); Bad("\"trailNear\": 1.6", "\"trailNear\": 1.6, \"trailMid\": 2", "an unknown number");
    }
    static IEnumerable<string> BeastSprites()
    {
        yield return "icon_beast"; yield return "beast_pebble"; yield return "beast_yard"; yield return "beast_bowl"; yield return "beast_leash"; yield return "beast_mound";
        foreach (string id in AllBeasts) for (int s = 0; s < 3; s++) foreach (string pose in new[] { "sit", "walk_0", "walk_1", "act" }) yield return "beast_" + id + "_" + s + "_" + pose;
    }

    static void BeastSaved() => WithStore(store =>
    {
        // Written by the version before the beasts, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v26.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.AtPlain && w.PracticeOf(Command.Snare) == 5 && w.Companions.Count == 0 && w.Walking == null && w.LandMap.Ground.Solid.Count == 176, "the old world");
        void Again(string where) { CloseBoard(f); Hush3(f); Frames(f, 1); w.GreatHere.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        Again("before"); Companion c = w.RehearseCompanion(CompanionsDef.Weasel, 4); c.Name = "Rơm Vàng"; w.RehearseCompanion(CompanionsDef.Otter, 1); Frames(f, 1); w.Feed(w.CompanionOf(CompanionsDef.Weasel)); w.PassDays(2); Again("with two"); Check(w.Companions.Count == 2 && w.Walking.Def.Id == CompanionsDef.Otter && w.Companions[0].Name == "Rơm Vàng" && w.Companions[0].Growth == 6, "who was there"); Frames(f, 2); Check(w.AllyHere && Vec2.Distance(w.AllyPos, w.PlayerPos) < 2, "left behind");
        foreach (string x in new[] { "bowl", "leash", "shadow" }) w.Hear("beast.clue." + x); w.Hear("keeper_owned"); w.EndKeeper("come", "Vũ Đình An"); Again("with him"); Check(w.Walking.Def.Id == CompanionsDef.Dog && w.KeeperEnd == "come", "he stayed behind");
        string json = File.ReadAllText(store.MainPath); void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"id\": \"otter\"", "\"id\": \"weasel\"", "two of one"); Bad("\"id\": \"otter\"", "\"id\": \"whale\"", "a stranger"); Bad("\"walking\": \"dog\"", "\"walking\": \"lampcat\"", "nobody"); Bad("\"growth\": 6", "\"growth\": 60", "older than old"); Bad("\"keeper_end.come\"", "\"keeper_end.stay\"", "a dog from nowhere");
        w.Tick(new PlayerInput { AimPoint = w.PlayerPos }); 
    });

    /// <summary>What is on the ox cart today must not move the place where something sleeps, and the fast way finder finds the slow one's ways.</summary>
    static void DensStayPut()
    {
        int apart = 0;
        for (int n = 0; n < 10; n++)
        {
            string Dens(int run) { World w = Started(seed: "map" + n).World; w.HaulRun = run; GreatMap m = w.GreatMapOf(Place.Plain); foreach (Vec2 den in m.Dens) for (int g = 0; g < 3; g++) { w.HaulRun = g; if (w.CartRoute.Min(p => Vec2.Distance(p, den)) < 5) apart++; } return string.Join(" ", m.Dens) + "|" + string.Join(" ", m.Traces.SelectMany(t => t)); }
            string first = Dens(-1); Equal(first, Dens(1), "the dens moved with the salt in map" + n); Equal(first, Dens(2), "the dens moved with the rice in map" + n);
        }
        Check(apart <= 9, apart + " times an ox walks past a den");
    }
}
