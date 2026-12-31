using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using VanDao.Core;

static partial class CoreTests
{
    const string DresserId = "npc.ngoai_de.dresser";
    static GameFlow Body(string seed = "road1", Realm realm = Realm.Foundation, string save = "no-such-folder/slot.json", Place land = Place.Plain) { GameFlow f = OnLand(land, realm, seed, save); NamePlayer(f, "Lâm Khê"); f.World.Heard.RemoveWhere(s => s.StartsWith("hurts.")); Shut(f); Settle(f); f.Autopilot = Idle; Frames(f, 1); Settle(f); Shut(f); f.World.Wayfarers = f.World.HurtsOn = true; return f; }
    static PlayerInput Hold(World w) => new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0), Draw = true };
    static void AtTent(GameFlow f, string thing) { World w = f.World; Shut(f); Settle(f); Vec2 off = thing == World.PoleSpot ? World.PoleFromTent : thing == World.LineSpot ? World.LineFromTent : World.MatFromTent(thing[thing.Length - 1] - '0'); w.RehearseStand(w.TentAt + off + new Vec2(0, -0.6f)); f.Autopilot = Idle; Frames(f, 1); Settle(f); Shut(f); Equal(thing, w.WildThing, "in reach"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Equal(GameScreen.Talk, f.Screen, thing); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); }
    static void Tended(World w, int ms) { for (int i = 0; i < ms / World.TickMs; i++) w.Tick(Hold(w)); }

    static void HurtSpots()
    {
        foreach (string seed in new[] { "road1", "w1", "w2", "w3", "w4", "w5", "w6", "w7" })
        {
            World w = OnLand(Place.Plain, Realm.Foundation, seed).World; WildMap g = w.LandMap.Ground; Vec2 t = w.TentAt; var spots = new List<Vec2> { t + World.DresserFromTent, t + World.PoleFromTent, t + World.LineFromTent }; for (int i = 0; i < World.Mats; i++) spots.Add(t + World.MatFromTent(i));
            Check(g.AllReached(spots.ConvertAll(p => p + new Vec2(0, -0.6f)), w.Floor, tuning.PlayerRadius), "out of reach: " + seed);
            foreach (Vec2 p in spots)
            {
                Check(g.Solid.TrueForAll(c => Vec2.Distance(c.Position, p) > c.Radius + 0.3f), "inside something: " + seed); foreach (Vec2 gate in g.Gates.Values) Check(Vec2.Distance(gate, p) > 2, "in the gate: " + seed);
                foreach (Villager v in w.WildFolk) if (v.Def.Id != DresserId && w.IsHere(v)) Check(Vec2.Distance(v.Position, p) > 1.5f, "on top of " + v.Def.Id + ": " + seed);
                Check(Vec2.Distance(p, w.PosterIn(Place.Plain).board) > 2 && Vec2.Distance(p, w.ArenaAt) > 3 && Vec2.Distance(p, w.PoolMiddle(Place.Plain)) > 3.4f, "on top of something: " + seed);
            }
            Check(w.LandMap.FromRoad(t) < 14, "far from the road: " + seed + " " + w.LandMap.FromRoad(t)); Equal(t, OnLand(Place.Plain, Realm.Foundation, seed).World.TentAt, "the same in every life");
        }
    }

    static void HurtBlows()
    {
        GameFlow f = Body(); World w = f.World; int whole = w.MaxHp;
        void Hit(string cause, int percent) { w.RehearseHealth(); w.DamagePlayer(Math.Max(1, whole * percent / 100 + 1), cause); }
        Hit("fauna.wolf", 21); Equal(0, w.Hurts.Count, "one bite"); Hit("fauna.wolf", 21); Check(w.Hurts.Count == 1 && w.Bleeding && !w.Hurts[0].Severe, "two of them"); Hit("fauna.wolf", 21); Hit("fauna.wolf", 21); Check(w.Hurts.Count == 1 && w.Hurts[0].Severe, "and again");
        Hit("climber.slam", 45); Check(w.HurtOf(HurtKind.Bone).Severe, "one that is enough by itself"); Hit("cloud", 42); Check(!w.HurtOf(HurtKind.Channel).Severe && w.QiLoss == 40, "the channel");
        Hit("great.flame", 42); Check(w.HurtOf(HurtKind.Burn) != null && w.MaxHp < whole && w.PlayerHp <= w.MaxHp, "less of the body"); Equal(4, w.Hurts.Count, "one of each"); Whole(f.HurtLine);
        // Far apart they do not add up, and nothing at all happens to somebody who is only rehearsed, at the landing, or does not want it.
        w = Body().World; w.DamagePlayer(whole / 5, "fauna.wolf"); for (int i = 0; i < 2100; i++) w.Tick(Idle(w)); w.RehearseHealth(); w.DamagePlayer(whole / 5, "fauna.wolf"); Equal(0, w.Hurts.Count, "long ago");
        foreach (string why in new[] { "rehearsed", "off", "storm" }) { w = Body().World; if (why == "rehearsed") w.Wayfarers = false; if (why == "off") w.HurtsOn = false; w.DamagePlayer(whole * 6 / 10, why == "storm" ? "storm" : "fauna.wolf"); Equal(0, w.Hurts.Count, why); }
        f = Body(); w = f.World; w.RehearseHurt(HurtKind.Burn, true); f.Settings.Hurts = false; Frames(f, 2); Check(w.Hurts.Count == 0 && w.MaxHp == whole && !w.Heard.Any(s => s.StartsWith("hurts.now.")), "switched off");
        // What each of them does.
        World a = Body().World, b = Body().World; b.RehearseHurt(HurtKind.Bone, false); Check(Math.Abs(a.DashDistance * 0.7f - b.DashDistance) < 0.001f, "a short leg"); b.RehearseHurt(HurtKind.Channel, false);
        foreach (World x in new[] { a, b }) { x.QiMilli = 0; for (int i = 0; i < 200; i++) x.Tick(Idle(x)); } Check(b.QiMilli * 10 <= a.QiMilli * 6 + 10 && b.QiMilli > 0, "less comes back: " + a.QiMilli + " " + b.QiMilli);
        w = Body().World; w.RehearseHealth(); w.RehearseHurt(HurtKind.Cut, true); int hp = w.PlayerHp; for (int i = 0; i < 1000; i++) w.Tick(Idle(w)); int still = hp - w.PlayerHp; Check(still > 0, "it bleeds"); for (int i = 0; i < 60000; i++) w.Tick(Idle(w)); Check(w.PlayerAlive && w.PlayerHp >= w.MaxHp / 4 - 1, "but nobody dies of it: " + w.PlayerHp);
    }

    static void HurtDressing()
    {
        GameFlow f = Body(); World w = f.World; w.RehearseHurt(HurtKind.Cut, false); w.RehearseHurt(HurtKind.Bone, true); Tended(w, 1000); Check(w.Dressing != null && w.DressedMs > 0 && f.HurtLine.Contains("%"), "winding"); w.Tick(Idle(w)); Equal(0, w.DressedMs, "let go of");
        Tended(w, 2700); Check(w.HurtOf(HurtKind.Bone).Dressed && w.Bleeding, "the worse one first"); Tended(w, 1700); Check(!w.NeedsDressing, "then the other"); Equal(25, w.DashLoss, "half as bad"); Whole(f.HurtLine);
        w.RehearseHealth(); w.DamagePlayer(w.MaxHp / 5, "fauna.wolf"); Check(w.Bleeding && w.Hurts.Count == 2, "open again"); Tended(w, 2600);
        w.PassDays(4); Check(w.HurtOf(HurtKind.Cut) == null && w.HurtOf(HurtKind.Bone) != null && w.Scars.Count == 0, "a small one leaves nothing"); w.PassDays(20); Check(w.Hurts.Count == 0 && w.Scars.Count == 1 && w.Scars[0].Kind == HurtKind.Bone, "a bad one does");
        w.RehearseHurt(HurtKind.Cut, false); w.PassDays(1); Check(w.HurtOf(HurtKind.Cut).Festered && !w.Bleeding, "left open for a night"); w.PassDays(9); Check(w.ScarsOf(HurtKind.Cut) == 1, "and it shows");
        // A body that knows the blow. Three of a kind count, more do not.
        World n = Body().World; int Takes(World x) { x.RehearseHealth(); int hp = x.PlayerHp; x.DamagePlayer(50, "fauna.wolf"); return hp - x.PlayerHp; } for (int i = 0; i < 5; i++) { n.RehearseHurt(HurtKind.Cut, true); n.PassDays(15); } Equal(3, n.ScarsOf(HurtKind.Cut), "three"); Check(n.Scars.Count == 5 && Takes(n) < Takes(Body().World), "it hurts less");
        f = Body(); w = f.World; for (int i = 0; i < 8; i++) { w.RehearseHurt(HurtDef.Kinds[i % 4], true, i % 2 == 0 ? "boar" : "fauna.x"); w.PassDays(20); } w.RehearseHurt(HurtKind.Burn, false); f.Press(GameAction.Realm); Says(f, "ui.hurt.page"); Whole(f.TalkLine); Shut(f);
        // The sea cools, a pill mends the channel, and the one at the landing wants coins.
        w = Body("road1", Realm.Foundation, "no-such-folder/slot.json", Place.Coast).World; w.RehearseHurt(HurtKind.Burn, false); Vec2? wet = null; for (float x = 2; x < w.Floor.X && wet == null; x++) for (float y = 2; y < w.Floor.Y; y++) if (w.DepthAt(new Vec2(x, y)) > 0.05f && w.LandMap.Ground.Solid.TrueForAll(c => Vec2.Distance(c.Position, new Vec2(x, y)) > c.Radius + 0.5f)) { wet = new Vec2(x, y); break; } w.RehearseStand(wet.Value); w.Tick(Idle(w)); Check(!w.NeedsDressing, "cooled");
        w = Body().World; w.RehearseHurt(HurtKind.Cut, true); w.Coins = 5; Check(!w.MendAll(6), "poor"); w.Coins = 6; Check(w.MendAll(6) && w.Coins == 0 && w.Hurts[0].Left == 5 && !w.CanBeMended, "mended once");
    }

    static void HurtSoft()
    {
        foreach (string side in new[] { "leg", "arm" })
        {
            GameFlow f = Body(); World w = f.World; f.RoadsAlive = true; w.Heard.Add("fame.did.arena.0"); w.RehearseFame("challenge"); w.RehearseStand(w.Road.People[0].Position + new Vec2(-0.8f, -0.2f)); f.Autopilot = Idle; Frames(f, 1); f.Press(GameAction.Interact); Says(f, "road.fame.challenge.do_fight"); Check(w.RoadDuelling, "nobody fights");
            // Step aside at the last moment, then cut at once.
            string told = "";
            for (int i = 0; i < 60000 && w.RoadDuelling && !(side == "leg" ? w.FoeLeg : w.FoeArm); i++)
            {
                w.PlayerHp = w.MaxHp; w.RehearseFoe(); if (w.FoeSoft && side == "leg") w.PlayerPos = w.ShadePos - w.ShadeFacing * 0.9f; else if (w.FoeSoft) w.PlayerPos = w.ShadePos + w.ShadeFacing * 0.9f;
                Vec2 to = (w.ShadePos - w.PlayerPos).NormalizedOr(new Vec2(1, 0)); f.Autopilot = x => x.FoeSoft ? new PlayerInput { Press = Command.Slash, AimPoint = x.ShadePos } : x.Shade == ShadePhase.Telegraph && x.ShadeElapsedMs > x.Foe.TelegraphMs - 60 ? new PlayerInput { Press = Command.Dash, Move = to, AimPoint = x.ShadePos } : new PlayerInput { AimPoint = x.ShadePos, Move = to.Length > 0 && Vec2.Distance(x.PlayerPos, x.ShadePos) > 1.4f ? to : Vec2.Zero }; Frames(f, 1);
                foreach (GameEvent e in w.Events) if (told.Length < 900) told += e.Kind + ":" + e.Tag + " ";
            }
            Check(side == "leg" ? w.FoeLeg : w.FoeArm, "never reached the " + side + ": " + told + " hp " + w.ShadeHp + " " + w.RoadDuelling); Whole(f.FoeHurtLine);
        }
        foreach (Realm r in new[] { Realm.Qi, Realm.Foundation, Realm.Core, Realm.Soul }) { GameFlow g = Body("road1", r); World x = g.World; g.RoadsAlive = true; x.Heard.Add("fame.did.arena.0"); x.RehearseFame("challenge"); x.RehearseStand(x.Road.People[0].Position + new Vec2(-0.8f, -0.2f)); g.Autopilot = Idle; Frames(g, 1); g.Press(GameAction.Interact); Says(g, "road.fame.challenge.do_fight"); int n = 0, whole = x.MaxHp; for (int i = 0; i < 9000 && x.RoadDuelling && x.Hurts.Count == 0; i++) { int hp = x.PlayerHp; Frames(g, 1); if (x.PlayerHp < hp) n++; } Check(n >= 2 && n <= 5 && x.Hurts.Count == 1 && x.PlayerHp * 100 > whole * 30, "too soon or never: " + r + " " + n + " " + x.PlayerHp); }
        World q = Body().World; Check(!q.FoeLeg && !q.FoeArm && !q.FoeSoft, "nobody there");
    }

    static void HurtTent()
    {
        GameFlow f = Body(); World w = f.World; var seen = new HashSet<string>(); int day = w.Day;
        for (int round = 0; round < 40 && seen.Count < w.HurtRules.Cases.Count; round++)
        {
            for (int m = 0; m < World.Mats; m++)
            {
                PatientCase c = w.CaseOn(m); Check(c != null, "an empty mat"); for (int k = 0; k < m; k++) Check(w.CaseOn(k) != c, "the same one twice"); if (!seen.Add(c.Id)) continue; int right = w.HurtsRight, coins = w.Coins; bool well = seen.Count % 3 != 0;
                AtTent(f, World.MatSpot + m); Says(f, "ui.tent.do_" + (well ? c.Cure : HurtDef.Cures.First(x => x != c.Cure))); Whole(f.TalkLine); Check(w.HurtsRight == right + (well ? 1 : 0) && w.Coins == coins + (well ? w.HurtRules.CaseCoins : 0), "what came of it"); Shut(f); AtTent(f, World.MatSpot + m); Check(!SaysOffers(f, "ui.tent.do_press"), "twice"); Shut(f); Check(!w.Treat(m, c.Cure), "only once");
            }
            w.PassDays(2); Settle(f);
        }
        Equal(w.HurtRules.Cases.Count, seen.Count, "who came"); w.RehearseHurt(HurtKind.Cut, false); Check(w.HasHands, "used to it"); Tended(w, 1000); Check(w.Hurts[0].Dressed, "quicker hands");
        // Somebody the player knocked down.
        foreach (string how in new[] { "sorry", "pay", "ask" }) { f = Body(); w = f.World; w.Coins = 9; w.RehearseGuest("road.spear"); Check(w.CaseOn(2) == null && w.Guest == "road.spear", "no room"); AtTent(f, World.MatSpot + "2"); Says(f, "ui.tent.do_" + how); Whole(f.TalkLine); Equal(how == "pay" ? 6 : 9, w.Coins, how); Shut(f); AtTent(f, World.MatSpot + "2"); Check(!SaysOffers(f, "ui.tent.do_ask"), "said"); w.PassDays(6); Check(w.Guest == null && w.CaseOn(2) != null, "up again"); }
    }

    static void HurtEnds()
    {
        GameFlow Hers(params string[] said) { GameFlow g = Body(); g.World.PassDays(1); foreach (string s in said) g.World.Hear("hurts.said." + s); return g; }
        GameFlow f = Body(); World w = f.World; AtTent(f, World.PoleSpot); Says(f, "ui.tent.do_count"); Whole(f.TalkLine); Check(w.HurtSaid("pole") && !w.KnowsHisWay, "one thing"); Shut(f); AtTent(f, World.LineSpot); Says(f, "ui.tent.do_line"); Check(w.KnowsHisWay, "two things"); Shut(f);
        foreach (HurtKind k in HurtDef.Kinds)
        {
            f = Body(); w = f.World; w.RehearseHurt(k, true); int day = w.Day; Speak(f, DresserId); Says(f, "talk.ask.hurt_treat"); Whole(f.TalkLine); Check(w.Hurts.Count == 0 && w.Scars.Count == 0 && w.Day == day + 1 && w.HeBears == k && w.TimesGiven == 1, "gone, " + k); Shut(f); Speak(f, DresserId); Says(f, "talk.ask.hurt_bears"); Shut(f);
            w.RehearseHurt(k, false); Speak(f, DresserId); Says(f, "talk.ask.hurt_treat"); Check(w.Hurts.Count == 1, "full"); Shut(f); w.PassDays(5); Check(w.HeBears == null && w.TentOpensIn == 0, "days later");
        }
        // Too often.
        f = Hers(); w = f.World; for (int i = 0; i < 6; i++) { Check(w.DresserHere && w.DresserEnd == null, "still there " + i); w.RehearseHurt(HurtKind.Cut, true); Speak(f, DresserId); Says(f, "talk.ask.hurt_treat"); Whole(f.TalkLine); Shut(f); if (i < 5) w.PassDays(3); }
        Check(w.DresserEnd == "spent" && !w.DresserHere && w.NotchesCrossed == 40 && w.Bag.Exists(i => i.Def.Id == "charm.lastroll"), "used up"); Settle(f); Check(!w.IsHere(w.PersonOf(DresserId)), "nobody there"); AtTent(f, World.PoleSpot); Shut(f); w.RehearseHurt(HurtKind.Bone, true); AtTent(f, World.LineSpot); Says(f, "ui.tent.do_self"); Check(!w.NeedsDressing, "alone"); AtTent(f, World.MatSpot + "0"); Shut(f);
        // The two other ways.
        foreach (string end in new[] { "carry", "learn" })
        {
            f = Hers("pole", "line"); w = f.World; Speak(f, DresserId); Says(f, "talk.ask.hurt_notches"); Says(f, "talk.ask.hurt_cloth"); Says(f, "talk.ask.hurt_truth"); Says(f, "talk.ask.hurt_decide"); Check(SaysOffers(f, "talk.ask.hurt_end_carry") && !SaysOffers(f, "talk.ask.hurt_end_learn"), "nobody taught him"); Says(f, "talk.ask.hurt_other"); Shut(f);
            w.RehearseCraft(4); int years = w.Years; Speak(f, DresserId); Says(f, "talk.ask.hurt_decide"); Says(f, "talk.ask.hurt_end_" + end); Whole(f.TalkLine); Check(w.DresserEnd == end && w.DresserHere && w.Bag.Exists(i => i.Def.Id == w.HurtRules.EndItems[end]), end); Shut(f);
            Check(end == "learn" ? w.Hurts.Count == 0 && w.Years == years : w.Hurts.Count == 3 && w.Hurts.All(h => h.Severe && h.Dressed) && w.Years == years - 2, "the price"); if (end == "learn") w.RehearseHurt(HurtKind.Cut, true);
            Speak(f, DresserId); Says(f, "talk.ask.hurt_later_" + end); Says(f, "talk.ask.hurt_treat_plain"); Check(w.Hurts.Count > 0 && !w.NeedsDressing && w.HeBears == null, "like anybody"); Shut(f); w.PassDays(20); Check(w.Scars.Count > 0, "and it scars"); AtTent(f, World.PoleSpot); Whole(f.TalkLine); Shut(f); AtTent(f, World.LineSpot); Shut(f);
        }
        f = Body(); w = f.World; w.PassDays(31 * World.YearDays); Check(!w.DresserHere && w.DresserEnd == null, "his road ends too"); AtTent(f, World.PoleSpot); Shut(f); AtTent(f, World.LineSpot); Shut(f);
    }

    static void HurtSaved() => WithStore(store =>
    {
        GameFlow f = Body("w1", Realm.Foundation, store.MainPath); World w = f.World; w.PassDays(1); w.RehearseHurt(HurtKind.Cut, true); w.PassDays(12); w.PassDays(12); w.RehearseHurt(HurtKind.Burn, true, "road.spear"); w.RehearseHurt(HurtKind.Bone, false); Tended(w, 2700); w.RehearseHealth(); w.RehearseGuest("road.monk"); w.RehearseCraft(2);
        Settle(f); w.RehearseStand(w.TentAt + new Vec2(0, -0.8f)); if (w.GreatHere != null) w.GreatHere.At = w.TentAt + new Vec2(30, 0); f.Autopilot = Idle; Frames(f, 1); Shut(f); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving");
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); World v = f.World; Check(v.MaxHp == w.MaxHp && v.PlayerHp == w.PlayerHp, "the same body"); Equal(2, v.Hurts.Count, "both");
        foreach (Hurt h in w.Hurts) { Hurt x = v.HurtOf(h.Kind); Check(x != null && x.Severe == h.Severe && x.Dressed == h.Dressed && x.Left == h.Left && x.By == h.By && x.Part == h.Part && x.Day == h.Day, "not the same: " + h.Kind); } Check(v.Scars.Count == 1 && v.Guest == "road.monk" && v.HurtsRight == 2, "the rest");
        foreach (string old in Directory.GetFiles(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures"), "save-v*.json")) if (int.Parse(Regex.Match(old, "v(\\d+)").Groups[1].Value) >= 30) { File.Copy(old, store.MainPath, true); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, old); Check(f.World.Hurts.Count == 0 && f.World.Scars.Count == 0 && f.World.PersonOf(DresserId) != null, "whole: " + old); }
        // Words nobody can read are no wound.
        World t = Body().World; foreach (string s in new[] { "hurts.now.|Cut|x|1|a|3|s", "hurts.now.|Nose|1|1|a|3|", "hurts.now.|7|1|1|a|3|", "hurts.now.", "hurts.scar.|Cut" }) t.Heard.Add(s); t.RehearseBody(); Check(t.Hurts.Count == 0 && t.Scars.Count == 0, "made up");
    });

    static void HurtKeys() => WithStore(store =>
    {
        GameFlow f = Body("w3", Realm.Foundation, store.MainPath); World w = f.World; w.Coins = 60; var r = new Random(5); GameAction[] keys = { GameAction.Interact, GameAction.Interact, GameAction.Choice1, GameAction.Choice2, GameAction.Choice3, GameAction.Choice4, GameAction.Choice5, GameAction.Back, GameAction.Realm, GameAction.Book, GameAction.Next, GameAction.Down, GameAction.Save, GameAction.Load };
        Vec2 go = Vec2.Zero; bool hold = false; f.Autopilot = x => new PlayerInput { Move = go, AimPoint = x.PlayerPos + new Vec2(1, 0), Draw = hold }; f.RoadsAlive = true; int boards = 0;
        for (int i = 0; i < 4000; i++)
        {
            w = f.World; if (i % 9 == 0) { go = new Vec2(r.Next(3) - 1, r.Next(3) - 1); hold = r.Next(3) == 0; if (hold) go = Vec2.Zero; }
            if (i % 40 == 0 && f.Screen == GameScreen.Play && w.AtPlain && w.Road == null && !w.InTrial) { Settle(f); int at = r.Next(6); w.RehearseStand(w.TentAt + (at < 3 ? World.MatFromTent(at) : at == 3 ? World.PoleFromTent : at == 4 ? World.LineFromTent : World.DresserFromTent) + new Vec2(-0.3f, -0.6f)); if (r.Next(3) == 0) w.RehearseHurt(HurtDef.Kinds[r.Next(4)], r.Next(2) == 0); if (r.Next(8) == 0) w.RehearseGuest("road.bandit"); }
            f.Press(keys[r.Next(keys.Length)]); Frames(f, 2); if (f.Screen == GameScreen.Talk) boards++; if (!f.World.PlayerAlive || !f.World.AtPlain) break; Check(f.World.PlayerHp <= f.World.MaxHp, "more than the body holds");
            foreach (string line in new[] { f.InteractPrompt, f.Message, f.HurtLine, f.FoeHurtLine, f.Screen == GameScreen.Talk ? f.TalkLine : null, f.Screen == GameScreen.Talk ? string.Join(" ", f.TalkOptions.Select(o => o.Text)) : null }) if (line != null) Check(!line.Contains("[") && !line.Contains("{"), "unfinished: " + line);
        }
        Check(boards > 200, "hardly a word, " + boards);
    });

    static void HurtData()
    {
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"trade\": \"dresser\"", "\"trade\": \"liar\"", "somebody else"); Bad("\"dressMs\": 1600", "\"dressMs\": 1605", "half a tick"); Bad("\"cure\": \"rub\"", "\"cure\": \"pray\"", "nobody knows how"); Bad("\"handsAt\": 3", "\"hands\": 3", "no such number");
        string words = File.ReadAllText(Path.Combine(dataDir, "text.vi.json")), drawn = File.ReadAllText(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")), code = File.ReadAllText(Path.Combine(dataDir, "..", "Core", "HurtTalk.cs"));
        void Has(string start, string ends) { foreach (string k in ends.Split(' ')) Check(words.Contains("\"" + start + k + "\":"), "no words: " + start + k); }
        foreach (Match m in Regex.Matches(code, "\"((?:ui|talk)\\.[a-z_0-9.]+[a-z0-9])\"")) if (!code.Contains(m.Value + " +")) Check(words.Contains("\"" + m.Groups[1].Value + "\":"), "no words: " + m.Groups[1].Value);
        foreach (string k in "cut bone channel burn".Split(' ')) { Has("ui.hurt." + k, ".mild .severe"); Has("ui.hurt.part." + k, ".0 .1 .2"); Has("ui.hurt.got." + k, ".mild .severe"); foreach (string s in "ui.hurt.open. ui.hurt.done. ui.scar. ui.scar.worth. talk.hurt.see_ talk.dresser.bears_ talk.dresser.treated_".Split(' ')) Has(s, k); }
        foreach (string s in "who learnhow bears notches cloth truth tao later_carry later_learn".Split(' ')) { Has("talk.ask.hurt_", s); Has("talk.dresser.", s); }
        HurtDef d = Foot().World.HurtRules; foreach (PatientCase c in d.Cases) Has("ui.case." + c.Id, " .right .why .after .after_wrong".TrimStart()); foreach (string c in HurtDef.Cures) { Has("ui.tent.do_", c); Check(d.Cases.Any(x => x.Cure == c), "nobody needs " + c); }
        foreach (string k in d.Items) { Has("item.", k + " " + k + ".story"); Check(drawn.Contains("\"item_" + k.Replace('.', '_') + "\""), "not drawn: " + k); } foreach (string k in "hurt_tent hurt_mat hurt_pole hurt_line hurt_basin".Split(' ')) Check(drawn.Contains("\"" + k + "\""), "not drawn: " + k);
        Has("ui.page.", "hurts hurts.body tent tent.body"); Has("ui.lead.", "hurt dresser"); Has("ui.news.", "dresser dresser.body"); Has("talk.rumour.", "dresser"); Has("ui.set.", "hurts hurts.note"); Has("role.", "dresser");
    }
}
