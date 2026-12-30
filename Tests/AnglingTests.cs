using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using VanDao.Core;

/// <summary>Six waters, eighteen kinds of fish, six old ones and one old man.</summary>
static partial class CoreTests
{
    static readonly Place[] Fished = { Place.Plain, Place.Coast, Place.Town, Place.Mount, Place.Sky, Place.Nether };
    const string OldAngler = "npc.vong_trieu.angler";
    static void AtPool(GameFlow f, bool press = true)
    {
        World w = f.World; Shut(f); Settle(f); w.RehearseStand(w.PoolIn(w.Place).stand); f.Autopilot = Idle; Frames(f, 1); Settle(f); Shut(f);
        Equal(World.PoolSpot, w.WildThing, "in reach in " + w.Place); Whole(f.InteractPrompt); if (press) { f.Press(GameAction.Interact); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); Check(f.TalkOptions.Count <= 6, "too many answers"); }
    }
    /// <summary>Somebody who acts on what they see that much later. good: leans and reels as told. How it ended, or null while the board of the catch is not up.</summary>
    static string Angle(GameFlow f, string bait, int lateMs, string hands = "good", Action<World> each = null)
    {
        World w = f.World; if (w.Rod == null) { AtPool(f, false); Check(w.BeginAngling(bait), "no rod in " + w.Place); }
        var seen = new Queue<(AnglingStep step, int run, bool warned, float tension, float vigour)>(); int late = lateMs / 10; string end = null; int tries = 0; var luck = new Random(3); float aim = 0; bool cast = false;
        for (int i = 0; i < 60000 && w.Rod != null; i++)
        {
            Angling r = w.Rod; seen.Enqueue((r.Step, r.Run, r.Warned, r.Tension, r.Vigour)); if (seen.Count > late + 1) seen.Dequeue(); var s = seen.Peek(); var input = new PlayerInput { AimPoint = r.Stand };
            if (r.Step == AnglingStep.Ready) { cast = i % 2 == 0 && w.TimeMs - r.StepMs > 300; input.Draw = cast; if (cast) { FishShadow to = r.Shadows.Where(x => !x.Scared).OrderByDescending(x => x.Def.Old).First(); aim = w.ShadowAt(to).X + (hands == "wild" ? (float)luck.NextDouble() * 4 - 2 : 0.7f); tries++; } }
            else if (r.Step == AnglingStep.Wind) input.Draw = w.Angler.NearReach + (w.Angler.FarReach - w.Angler.NearReach) * r.Power < aim && w.TimeMs - r.StepMs < 690;
            else if (r.Step == AnglingStep.Bite && s.step == AnglingStep.Bite) { if (hands != "idle") w.Strike(); }
            else if (r.Step == AnglingStep.Fight && s.step == AnglingStep.Fight)
            {
                bool runs = s.run != 0;
                if (hands == "good" || hands == "wild") { input.Draw = !runs && s.tension < 0.8f; if (runs) input.Move = new Vec2(0, s.run * (r.Water.Trick == "yield" ? 1 : -1)); }
                else if (hands == "greedy") input.Draw = true; else if (hands == "wrong") { input.Draw = !runs; if (runs) input.Move = new Vec2(0, -s.run * (r.Water.Trick == "yield" ? 1 : -1)); }
            }
            each?.Invoke(w); w.Tick(input); foreach (GameEvent e in w.Events) if (e.Kind == EventKind.RodLowered) end = e.Tag;
            if (hands == "idle" && w.TimeMs % 100 == 0 && i > 20000) w.PutDownRod();
        }
        return end ?? "for ever";
    }
    static void RehearseHour(World w, FishDef f)
    {
        if (f.When == "low") w.TideMs = 0; else if (f.When == "high") w.TideMs = w.Coast.PhaseMs[0] + w.Coast.PhaseMs[1]; else if (f.When == "dusk") { w.TownMs = MsOf(w, TownHour.Dusk); w.Watch.Clear(); } else if (f.When == "night") { w.TownMs = MsOf(w, TownHour.Night); w.Watch.Clear(); }
        w.RehearseQi();
    }
    static void KnowAll(World w, params Place[] tags) { foreach (WaterDef x in w.Angler.Waters) { foreach (FishDef f in x.Fish) w.RehearseCatch(f, f.Least + 1); if (tags.Contains(x.Land)) w.RehearseCatch(x.Old, x.Old.Least + 1); } w.Heard.Add("fish.tried"); }

    static void PoolsFit()
    {
        // Nobody camps in the water, and no water lies under the nose of whatever keeps a fortune.
        for (int n = 0; n < 40; n++) foreach (Place land in new[] { Place.Plain, Place.Coast })
        {
            World w = Started(seed: "map" + n).World; w.Place = land; var (stand, side) = w.PoolIn(land); Vec2 end = stand + new Vec2(side * (World.PoolOff + World.PoolLong), 0); float Gap(Vec2 p) => Geometry.DistancePointSegment(p, stand, end);
            for (int i = 0; i < World.CampsInLand; i++) Check(Gap(w.CampSpotIn(land, i)) >= 2.29f, "a camp in the water: map" + n + " " + land);
            Check(Gap(w.SteleSpots(land).man) >= 2.29f && Gap(w.WardSpot(land)) >= 6.9f, "somebody else's ground: map" + n + " " + land);
        }
        var worst = new List<string>();
        foreach (string seed in new[] { "road1", "w1", "w2", "w3", "w4", "w5", "w6", "w7" })
        {
            foreach (Place land in Fished)
            {
                GameFlow f = OnLand(land, Realm.Foundation, seed); World w = f.World; var (stand, side) = w.PoolIn(land); string at = seed + " " + land + " " + stand; WildMap g = w.LandMap.Ground;
                Equal(stand.ToString(), OnLand(land, Realm.Foundation, seed).World.PoolIn(land).stand.ToString(), "moves");
                if (land != Place.Sky) Check(g.AllReached(new List<Vec2> { stand }, w.Floor, tuning.PlayerRadius), "out of reach: " + at);
                foreach (Vec2 gate in g.Gates.Values) Check(Vec2.Distance(gate, stand) > 2.4f, "in the gate: " + at);
                foreach (var c in g.Solid) { Check(Vec2.Distance(c.Position, stand) > c.Radius + 0.3f, "inside something: " + at); if (land != Place.Sky) { Vec2 off = c.Position - w.PoolMiddle(land); double k = Math.Sqrt(off.X * off.X / (World.PoolLong * World.PoolLong) + off.Y * off.Y / (World.PoolWide * World.PoolWide)); Check(k > 1, "a rock in the water: " + at); } }
                foreach (var p in w.WildFolk.Where(v => w.IsHere(v))) Check(Vec2.Distance(p.Position, stand) > 1.2f && (land == Place.Sky || Math.Abs(p.Position.X - w.PoolMiddle(land).X) > World.PoolLong || Math.Abs(p.Position.Y - w.PoolMiddle(land).Y) > World.PoolWide), p.Def.Id + " in the way: " + at);
                AtPool(f); Shut(f); Check(w.KnowsPool(land) && w.IsSafePoint, "not seen: " + at);
                if (land == Place.Sky) continue;
                // Whoever is led somewhere is led round the water, and everything can still be reached.
                Vec2 wet = w.PoolMiddle(land);
                foreach (Vec2 goal in g.Points.Values.Concat(g.Gates.Values)) { List<Vec2> way = w.Streets.Find(stand, goal); Check(way.Count > 0, "shut off by the water: " + at); Vec2 last = stand; foreach (Vec2 p in way) { for (int i = 1; i < 40; i++) { Vec2 off = last + (p - last) * (i / 40f) - wet; Check(off.X * off.X / (World.PoolLong * World.PoolLong) + off.Y * off.Y / (World.PoolWide * World.PoolWide) >= 1, "led into the water: " + at); } last = p; } }
                // Nobody walks through it, from any side.
                for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; Vec2 from = w.PoolMiddle(land) + new Vec2((float)Math.Cos(a) * 3.6f, (float)Math.Sin(a) * 2.2f); w.RehearseStand(from); f.Autopilot = x => new PlayerInput { Move = (x.PoolMiddle(land) - x.PlayerPos).NormalizedOr(new Vec2(1, 0)), AimPoint = x.PlayerPos }; for (int k = 0; k < 60; k++) { Frames(f, 2); if (w.Place != land) break; Vec2 off = w.PlayerPos - w.PoolMiddle(land); Check(Math.Sqrt(off.X * off.X / (World.PoolLong * World.PoolLong) + off.Y * off.Y / (World.PoolWide * World.PoolWide)) > 0.98, "wades in: " + at); } if (w.Place != land) break; }
            }
        }
    }

    static void PoolsFished()
    {
        var table = new List<string>();
        foreach (Place land in Fished)
        {
            string row = land + ":"; GameFlow f = OnLand(land, Realm.Foundation, "w1"); World w = f.World; WaterDef water = w.Angler.In(land);
            foreach (string hands in new[] { "good", "slow", "wild", "wrong", "greedy", "idle" })
            {
                int won = 0, rounds = hands == "idle" ? 2 : 12; long ms = 0; var ends = new Dictionary<string, int>();
                for (int i = 0; i < rounds; i++) { FishDef want = water.Fish[i % 3]; RehearseHour(w, want); Settle(f); RehearseHour(w, want); AtPool(f, false); long from = w.TimeMs; string end = Angle(f, want.Bait, hands == "slow" ? 450 : 260, hands == "slow" ? "good" : hands); ms += w.TimeMs - from; if (end == "landed" || end == "old") won++; ends[end] = (ends.TryGetValue(end, out int n) ? n : 0) + 1; if (w.Landed != null) w.FreeCatch(); }
                row += " " + hands + " " + won + "/" + rounds + " " + ms / rounds / 1000 + "s (" + string.Join(",", ends.Select(e => e.Key + e.Value)) + ")";
                if (hands == "good") Check(won >= 10, land + ": too hard, " + row); if (hands == "slow") Check(won >= 5, land + ": no room for slow hands, " + row); if (hands == "idle") Equal(0, won, land + ": bites by itself"); if (hands == "greedy") Check(won <= 5, land + ": just hold the key, " + row);
            }
            table.Add(row);
        }
        Console.WriteLine("      " + string.Join("\n      ", table));
    }

    static void OldOnesCome()
    {
        var table = new List<string>();
        foreach (Place land in Fished)
        {
            GameFlow f = OnLand(land, Realm.Foundation, "w2"); World w = f.World; WaterDef water = w.Angler.In(land); FishDef old = water.Old;
            RehearseHour(w, old); AtPool(f, false); for (int i = 0; i < 8; i++) { w.BeginAngling(old.Bait); Check(!w.Rod.Shadows.Exists(s => s.Def.Old), "comes to a stranger"); w.PutDownRod(); }
            foreach (FishDef x in water.Fish) w.RehearseCatch(x, x.Least + 3);
            Check(w.OldMayCome(water), "knows the water"); int seen = 0; for (int i = 0; i < 20; i++) { RehearseHour(w, old); w.BeginAngling(old.Bait); if (w.Rod.Shadows.Count(s => s.Def.Old) is int n && n > 0) { Equal(1, n, "two of it"); seen++; } w.PutDownRod(); w.BeginAngling(old.Bait == "rice" ? "worm" : "rice"); Check(!w.Rod.Shadows.Exists(s => s.Def.Old), "for anything"); w.PutDownRod(); }
            table.Add(land + " " + seen + "/20");
            int won = 0, tries = 0; for (; tries < 30 && won < 6; tries++) { Settle(f); RehearseHour(w, old); AtPool(f, false); RehearseHour(w, old); Check(w.BeginAngling(old.Bait), "no rod"); w.Rod.Shadows[0].Def = old; string end = Angle(f, old.Bait, 230); if (end == "old") won++; w.FreeCatch(); } table.Add(land + " " + won + "/" + tries); Check(won >= 3, land + ": the old one cannot be caught, " + won + " of " + tries);
        }
        Console.WriteLine("      (con già, tay khá: " + string.Join(", ", table) + ")");
    }

    static void CatchKept()
    {
        GameFlow f = OnLand(Place.Plain, Realm.Foundation, "w1"); World w = f.World;
        void Land(FishDef x) { for (int i = 0; i < 40; i++) { Settle(f); if (w.Rod == null) { AtPool(f, false); Check(w.BeginAngling(x.Bait), "no rod"); } w.RehearseShadow(x); if (Angle(f, x.Bait, 200) == "landed") { return; } } throw new Exception("never landed"); }
        FishDef perch = w.Angler.Find("perch"); Equal(0, w.KindsCaught, "caught already"); int growth = w.Progress; Land(perch); Check(w.BestOf(perch) >= perch.Least && w.BestOf(perch) <= perch.Most && w.CountOf(perch) == 1 && w.KindsCaught == 1, "not in the book"); Equal(growth, w.Progress, "it is not a way to grow"); w.KeepCatch(); Equal(1, w.Bag.Count(i => i.Def.Id == "fish.perch" && i.How == "fished"), "in the bag"); w.KeepCatch(); Equal(1, w.Bag.Count(i => i.Def.Id == "fish.perch"), "twice"); Equal(3, w.CatchesLeft(Place.Plain), "today");
        for (int i = 0; i < 5; i++) { Land(perch); w.FreeCatch(); } Equal(3, w.CatchesLeft(Place.Plain), "what goes back is free"); Equal(5, w.FishFreed, "freed"); for (int i = 0; i < 3; i++) { Land(perch); w.KeepCatch(); } Check(w.CatchesLeft(Place.Plain) == 0 && !w.CanAngle, "no end to it"); AtPool(f); Equal(2, f.TalkOptions.Count, "the book and the way out"); Shut(f); Equal(4, w.CatchesLeft(Place.Coast), "another water"); w.PassDays(1); Equal(4, w.CatchesLeft(Place.Plain), "tomorrow"); Check(w.CanAngle, "tomorrow");
        // Eaten like anything else.
        w.PlayerHp = 10; Settle(f); w.PlayerHp = 10;
        // By hand, through the boards.
        AtPool(f); Says(f, "ui.fish.do.worm"); Equal(GameScreen.Play, f.Screen, "still talking"); Check(w.Rod != null && !w.IsSafePoint, "no rod"); Whole(f.AnglingHint); f.Press(GameAction.Inventory); Equal(GameScreen.Play, f.Screen, "hands free"); f.Press(GameAction.Back); Check(w.Rod == null && f.Screen == GameScreen.Play, "put down"); Frames(f, 2);
        AtPool(f); Says(f, "ui.fish.do.rice"); w.RehearseShadow(perch); bool held = false; int bites = 0; f.Autopilot = x => { Angling r = x.Rod; if (r == null) return Idle(x); held = r.Step == AnglingStep.Ready ? !held : r.Step == AnglingStep.Wind ? r.Power < 0.4f : r.Step == AnglingStep.Fight && r.Run == 0; return new PlayerInput { AimPoint = r.Stand, Draw = held, Move = new Vec2(0, r.Step == AnglingStep.Fight ? -r.Run : 0) }; };
        for (int i = 0; i < 30000 && f.Screen == GameScreen.Play; i++) { if (w.Rod == null) { AtPool(f, false); } if (w.Rod?.Step == AnglingStep.Bite) { bites++; Whole(f.InteractPrompt); f.Press(GameAction.Interact); } if (w.Rod != null) Whole(f.AnglingHint); Frames(f, 1); if (w.Rod == null) break; }
        Check(bites > 0, "nothing bites"); if (f.Screen != GameScreen.Talk) throw new Exception("no board, but: " + f.Message); Whole(f.TalkLine); int left = w.CatchesLeft(Place.Plain); Says(f, "ui.fish.do_keep_more"); Check(w.CatchesLeft(Place.Plain) == left - 1 && w.Rod != null, "and on"); w.PutDownRod(); Frames(f, 1);
        // Turning away from the board loses nothing: the fish is in the bag, and the tag is off the old one.
        w.PassDays(1); int kept = w.Bag.Count; Land(perch); Frames(f, 1); Equal(GameScreen.Talk, f.Screen, "no board"); Check(!w.IsSafePoint, "saved without the fish"); f.Press(GameAction.Back); Check(w.Landed == null && w.Bag.Count == kept + 1 && w.CatchesLeft(Place.Plain) == 3, "slipped away"); Equal(f.T("ui.fish.kept"), f.Message, "told so");
        foreach (GameAction way in new[] { GameAction.Back, GameAction.Interact })
        {
            GameFlow g = OnLand(Place.Plain, Realm.Foundation, "w1"); g.Guided = true; AtPool(g, false); g.World.RehearseLanding(g.World.Angler.In(Place.Plain).Old, 120); Frames(g, 1); for (int i = 0; i < 40 && g.Screen == GameScreen.Talk; i++) g.Press(way);
            Check(g.Screen == GameScreen.Play && g.World.Landed == null && g.World.HasTag(Place.Plain), "the tag swam off after " + way); Equal(g.T("ui.fish.tag_taken"), g.Message, "told so");
        }
        Land(perch); Frames(f, 1); Shut(f); AtPool(f); Shut(f); w.BeginAngling("bare"); Check(w.Landed == null, "kept in the air"); w.PutDownRod();
        // Whatever comes for the player, the rod goes down.
        AtPool(f, false); w.BeginAngling("rice"); w.Tick(new PlayerInput { AimPoint = w.PlayerPos, Press = Command.Dash }); Check(w.Rod == null, "dash"); AtPool(f, false); w.BeginAngling("rice"); w.DamagePlayer(5, "test"); Check(w.Rod == null, "hit"); int qi = w.QiMilli; w.QiMilli = 7000; Check(!w.CanBait("drop"), "with what"); w.QiMilli = 8000; AtPool(f, false); w.QiMilli = 8000; Check(w.BeginAngling("drop") && w.QiMilli < 1000, "for nothing"); w.PutDownRod();
        // The book and every page of it.
        KnowAll(w, Place.Plain, Place.Sky); AtPool(f); Says(f, "ui.fish.book"); for (int i = 0; i < 7; i++) { Whole(f.TalkLine); Says(f, "ui.fish.next"); } Says(f, "ui.fish.prev"); Says(f, "ui.fish.tags"); Check(f.TalkLine.Contains(f.T("ui.fish.tag.sky")) && !f.TalkLine.Contains(f.T("ui.fish.tag.coast")), "whose tags"); Says(f, "ui.fish.book"); Shut(f);
        w.Heard.RemoveWhere(s => s.StartsWith("fish.best") || s.StartsWith("fish.count") || s.StartsWith("fish.tag")); AtPool(f); Says(f, "ui.fish.book"); for (int i = 0; i < 6; i++) { Check(f.TalkLine.Contains("???"), "told beforehand"); Whole(f.TalkLine); Says(f, "ui.fish.next"); } Shut(f);
    }

    static void MeetAngler(GameFlow f) { World w = f.World; Shut(f); Settle(f); w.RehearseStand(w.PersonOf(OldAngler).Position + new Vec2(-0.5f, -0.6f)); f.Autopilot = Idle; Frames(f, 1); Settle(f); Shut(f); Equal(OldAngler, w.TalkPartner, "who would answer"); f.Press(GameAction.Interact); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); Check(f.TalkOptions.Count <= 6, "too many answers"); }
    static string FishLine(GameFlow f) { Shut(f); f.Press(GameAction.Log); f.TurnPage(BookPage.Open); BookEntry e = f.BookLines.FirstOrDefault(l => l.Id == "fish"); f.Press(GameAction.Back); return e?.Body; }

    static void AnglerTalks()
    {
        foreach (string how in AnglingDef.Ends)
        {
            GameFlow f = OnLand(Place.Coast, Realm.Foundation, "w1"); World w = f.World; MeetAngler(f); Check(f.TalkLine.EndsWith(f.T("talk.angler.waiting")), "his first words"); foreach (string k in new[] { "tale", "ever", "who", "learn" }) { Says(f, "talk.ask.fish_" + k); Shut(f); MeetAngler(f); Check(!SaysOffers(f, "talk.ask.fish_" + k), "asked twice"); } Check(!SaysOffers(f, "talk.ask.fish_show") && !SaysOffers(f, "talk.ask.fish_six"), "too early");
            Says(f, "talk.ask.fish_hint"); Shut(f); Check(FishLine(f) == null, "in the book before the rod was touched"); AtPool(f, false); w.BeginAngling("rice"); w.PutDownRod(); Frames(f, 1); Check(FishLine(f) != null, "not in the book"); Whole(FishLine(f));
            KnowAll(w, Place.Coast); for (int i = 1; i <= 3; i++) { Equal(i, w.PrizeDue, "what he owes"); Equal(f.T("ui.fish.todo_prize"), FishLine(f), "told so"); MeetAngler(f); int bag = w.Bag.Count; Says(f, "talk.ask.fish_prize"); Check(f.TalkLine.StartsWith(f.T("talk.angler.prize_" + i)) && w.Bag.Count == bag + 1 && w.Bag.Last().How == "given", "prize " + i); } Equal(0, w.PrizeDue, "a fourth");
            MeetAngler(f); Says(f, "talk.ask.fish_show"); Shut(f); KnowAll(w, Place.Plain, Place.Town); MeetAngler(f); Says(f, "talk.ask.fish_hand"); Shut(f); KnowAll(w, Fished); Equal(f.T("ui.fish.todo_six"), FishLine(f), "bring them"); MeetAngler(f); Says(f, "talk.ask.fish_six"); Equal(4, f.TalkOptions.Count, "three ways and none"); Says(f, "talk.ask.fish_not_yet"); Shut(f); MeetAngler(f); Says(f, "talk.ask.fish_six"); int had = w.Bag.Count; Says(f, "talk.ask.fish_" + how); Check(f.TalkLine.StartsWith(f.T("talk.angler.end_" + how).Split('\n')[0]), "what comes of it"); Check(w.AnglerEnd == how && w.Bag.Count == had + 1, "what he gives"); Shut(f); Check(FishLine(f) == null, "still something to do: " + FishLine(f));
            Equal(how == "instead" ? 0 : 18, w.KindsCaught, "who forgets"); Equal(6, w.Tags, "the tags stay"); Frames(f, 2);
            if (how == "again") { Check(w.AnglerAway && !w.IsHere(w.PersonOf(OldAngler)), "still there"); w.PassDays(11); Check(w.AnglerAway, "back early"); w.PassDays(1); Frames(f, 2); Check(w.AnglerNew, "never came back"); }
            MeetAngler(f); Check(f.TalkLine.EndsWith(f.T("talk.angler.after_" + how)), "afterwards: " + f.TalkLine); Says(f, "talk.ask.fish_later_" + how); Shut(f); MeetAngler(f); Check(!SaysOffers(f, "talk.ask.fish_later_" + how) && !SaysOffers(f, "talk.ask.fish_six"), "for ever"); Shut(f);
            AtPool(f); Says(f, "ui.fish.book"); Whole(f.TalkLine); if (SaysOffers(f, "ui.fish.tags")) Says(f, "ui.fish.tags"); Shut(f);
            // The old ones come back for whoever wants to see them again.
            if (how != "told") { KnowAll(w, Fished); AtPool(f, false); w.RehearseLanding(w.Angler.In(Place.Coast).Old, 120); Frames(f, 1); Equal(GameScreen.Talk, f.Screen, "no board"); Whole(f.TalkLine); Says(f, "ui.fish.do_free_old"); Shut(f); }
        }
    }

    static void AnglingKeys() => WithStore(store =>
    {
        foreach (Place land in Fished)
        {
            GameFlow f = OnLand(land, Realm.Foundation, "w3", store.MainPath); World w = f.World; if (land == Place.Coast) KnowAll(w, Fished); else if (land == Place.Sky) KnowAll(w);
            var r = new Random((int)land); GameAction[] keys = { GameAction.Interact, GameAction.Choice1, GameAction.Choice1, GameAction.Choice2, GameAction.Choice3, GameAction.Choice4, GameAction.Choice5, GameAction.Back, GameAction.SlotLeft, GameAction.SlotSwift, GameAction.Inventory, GameAction.Log };
            bool draw = false; Vec2 go = Vec2.Zero; f.Autopilot = x => new PlayerInput { Move = go, Draw = draw, AimPoint = x.PlayerPos + new Vec2(1, 0) }; int rods = 0;
            for (int i = 0; i < 2500; i++)
            {
                if (i % 7 == 0) { draw = r.Next(2) == 0; go = new Vec2(r.Next(3) - 1, r.Next(3) - 1); }
                if (i % 60 == 0 && f.Screen == GameScreen.Play && w.Rod == null && w.Place == land) { Settle(f); w.RehearseQi(); w.RehearseStand(land == Place.Coast && r.Next(2) == 0 ? w.PersonOf(OldAngler).Position + new Vec2(0.4f, -0.6f) : w.PoolIn(land).stand); if (r.Next(3) == 0 && w.IsSafePoint) w.PassDays(1); }
                if (w.Rod != null) { rods++; if (r.Next(12) != 0 && w.Rod.Step != AnglingStep.Bite) { Frames(f, 3); Whole(f.AnglingHint ?? "-"); continue; } if (r.Next(200) == 0) w.RehearseLanding(w.Angler.In(land).Fish[r.Next(3)], 20); }
                f.Press(keys[r.Next(keys.Length)]); Frames(f, 3);
                foreach (string line in new[] { f.InteractPrompt, f.Message, f.Screen == GameScreen.Talk ? f.TalkLine : null, f.Screen == GameScreen.Talk ? string.Join(" ", f.TalkOptions.Select(o => o.Text)) : null }) if (line != null) Check(!line.Contains("[") && !line.Contains("{"), "unfinished: " + line);
                if (!w.PlayerAlive || w.Place != land) break;
            }
            Check(rods > 0, land + ": the rod never came up"); for (int i = 0; i < 12 && (f.Screen != GameScreen.Play || w.Rod != null); i++) f.Press(GameAction.Back); f.Autopilot = Idle; Frames(f, 2); Check(w.Rod == null && f.Screen == GameScreen.Play, "locked in");
        }
    });

    static void AnglingSaved() => WithStore(store =>
    {
        GameFlow f = OnLand(Place.Coast, Realm.Foundation, "w1", store.MainPath); World w = f.World; KnowAll(w, Place.Plain, Place.Nether); AtPool(f, false); w.RehearseLanding(w.Angler.Find("goby"), 24); Frames(f, 1); w.KeepCatch(); w.TakePrize(); Shut(f); Settle(f); AtPool(f, false); string at = w.PoolIn(Place.Coast).stand.ToString();
        w.BeginAngling("rice"); f.Press(GameAction.Save); Check(f.Message != f.T("ui.save.done"), "saved with a rod in hand"); w.PutDownRod(); Frames(f, 2); w.GreatHere.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving");
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); World v = f.World; Check(v.KindsCaught == 18 && v.Tags == 2 && v.BestOf(v.Angler.Find("goby")) == 24 && v.CatchesLeft(Place.Coast) == 3 && v.PrizeDue == 2 && v.Bag.Any(i => i.Def.Id == "fish.goby" && i.How == "fished"), "forgotten"); Equal(at, v.PoolIn(Place.Coast).stand.ToString(), "moved");
        // Asked to save while the catch is held up: it waits until the catch is somewhere.
        f = OnLand(Place.Plain, Realm.Foundation, "w1", store.MainPath); AtPool(f, false); f.World.RehearseLanding(f.World.Angler.In(Place.Plain).Old, 120); Frames(f, 1); f.Press(GameAction.Save); Equal(f.T("ui.save.waiting"), f.Message, "saved with a fish in the air"); f.World.GreatHere.At = Vec2.Zero; if (f.World.KeeperHere is GreatState k) k.Day = 0; f.Press(GameAction.Back); Frames(f, 2); Equal(f.T("ui.save.done"), f.Message, "never saved");
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Check(f.World.HasTag(Place.Plain), "the tag is not in the save");
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v39.json"), store.MainPath, true); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); Check(f.World.KindsCaught == 0 && f.World.Tags == 0 && f.World.AnglerEnd == null && f.World.PersonOf(OldAngler) != null, "somebody else's book");
    });

    static void AnglingData()
    {
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"warnMs\": 450, \"darkWarnMs\"", "\"warnMs\": 455, \"darkWarnMs\"", "half a tick"); Bad("\"id\": \"scat\"", "\"id\": \"perch\"", "twice"); Bad("\"id\": \"brine\"", "\"id\": \"moss\"", "an old one twice"); Bad("\"trick\": \"yield\"", "\"trick\": \"pray\"", "no such trick"); Bad("\"bait\": \"drop\", \"when\": \"night\"", "\"bait\": \"gold\", \"when\": \"night\"", "no such bait"); Bad("\"bait\": \"worm\", \"when\": \"dusk\"", "\"bait\": \"worm\", \"when\": \"low\"", "no tide in town"); Bad("\"kinds\": 12", "\"kinds\": 6", "two at once"); Bad("\"land\": \"Nether\", \"trick\": \"yield\"", "\"land\": \"Cave\", \"trick\": \"yield\"", "in a cave");
        FolkCatalog folk = FolkCatalog.Parse(json.Replace("\"charm.goosefloat\"", "\"charm.dragon\""), tuning, Words()); Throws<DataException>(() => ItemCatalog.Parse(Data().Items, tuning, folk), "a thing nobody made"); FolkCatalog good = FolkCatalog.Parse(json, tuning, Words()); Throws<DataException>(() => ItemCatalog.Parse(Data().Items.Replace("\"fish.eel\"", "\"fish.snake\""), tuning, good), "a fish that is no thing");
        World w = Foot().World; string words = File.ReadAllText(Path.Combine(dataDir, "text.vi.json")), code = File.ReadAllText(Path.Combine(dataDir, "..", "Core", "AnglingTalk.cs"));
        foreach (Match m in Regex.Matches(code, "\"((?:ui|talk)\\.[a-z_0-9.]+[a-z0-9])\"")) if (!code.Contains(m.Value + " +")) Check(words.Contains("\"" + m.Groups[1].Value + "\":"), "no words: " + m.Groups[1].Value);
        void Has(string start, string ends) { foreach (string k in ends.Split(' ')) Check(words.Contains("\"" + start + k + "\":"), "no words: " + start + k); }
        string drawn = File.ReadAllText(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")); void Drawn(string k) => Check(drawn.Contains("\"" + k + "\""), "not drawn: " + k);
        foreach (WaterDef x in w.Angler.Waters)
        {
            foreach (string k in new[] { "ui.fish.water.", "ui.fish.tag.", "ui.mark.pool.", "talk.angler.hint_" }) Has(k, x.Key); Has("ui.mark.pool.", x.Key + ".first"); Has("ui.fish.trick.", x.Trick); Has("ui.fish.old.", x.Old.Id + " " + x.Old.Id + ".story"); Drawn("fish_" + x.Old.Id);
            foreach (FishDef y in x.Fish) { Has("item.", y.Item + " " + y.Item + ".story"); Has("ui.fish.guess.", y.Id); if (y.When != "any") Has("ui.fish.when.", y.When); Drawn("item_fish_" + y.Id); Check(w.Goods.Find(y.Item).Heal > 0, "inedible"); }
        }
        foreach (string k in w.Angler.Items) { Has("item.", k + " " + k + ".story"); Drawn("item_" + k.Replace('.', '_')); } foreach (string b in AnglingDef.Baits) { Has("ui.fish.do.", b); Has("ui.fish.bait.", b); Has("ui.fish.likes.", b); }
        Has("ui.fish.end.", "left chased empty snapped away slipped"); Has("ui.fish.fled.", "splash early late"); Has("ui.fish.hint.", "against_up against_down with_up with_down"); foreach (string e in AnglingDef.Ends) { Has("talk.angler.", "end_" + e + " after_" + e + " later_" + e); Has("talk.ask.fish_", e + " later_" + e); } Has("ui.lead.", "fish"); Has("ui.news.", "fish fish.body"); Has("talk.rumour.", "fish"); Has("ui.page.", "fish fish.body"); Has("item.how.", "fished"); Has("role.", "angler");
        foreach (string k in "pool pool_dark pool_clear pool_nether rod_bank angler_seat".Split(' ')) Drawn(k);
    }
}
