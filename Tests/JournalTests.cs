using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    /// <summary>Every page, every line of it, and the way there, in whole words.</summary>
    static List<BookEntry> ReadBook(GameFlow f)
    {
        var all = new List<BookEntry>();
        if (f.Screen != GameScreen.Play) f.Press(GameAction.Back);
        f.Press(GameAction.Book); Equal(GameScreen.Book, f.Screen, "the book");
        foreach (BookPage p in Enum.GetValues(typeof(BookPage)))
        {
            f.TurnPage(p); Equal(f.CountOf(p), f.BookLines.Count, "counted");
            if (f.BookLines.Count == 0) Whole(f.T("ui.book.empty." + p.ToString().ToLowerInvariant()));
            foreach (BookEntry e in f.BookLines) { Whole(e.Title); Whole(e.Body); if (e.Where != null) Whole(f.GuideTo(e)); Check(all.All(x => x.Id != e.Id), "twice: " + e.Id); all.Add(e); }
        }
        f.TurnPage(BookPage.Open); f.Press(GameAction.Back); Equal(GameScreen.Play, f.Screen, "closed again");
        return all;
    }
    static void PinLine(GameFlow f, string id)
    {
        f.Press(GameAction.Book);
        foreach (BookPage p in Enum.GetValues(typeof(BookPage))) { f.TurnPage(p); for (int i = 0; i < f.BookLines.Count; i++) if (f.BookLines[i].Id == id) { f.PointLine(i); f.Press(GameAction.Interact); Equal(id, f.World.Pinned, "followed"); f.Press(GameAction.Back); return; } }
        throw new Exception("not in the book: " + id);
    }

    static void BookWays()
    {
        var places = ((Place[])Enum.GetValues(typeof(Place))).Where(p => p != Place.Crossing && p != Place.Dream && p != Place.Market && p != Place.Arena).ToArray();
        foreach (Place a in places) foreach (Place b in places)
        {
            if (a == b) { Check(World.NextStep(a, b) == null, "already there"); continue; }
            Place at = a; int steps = 0;
            while (at != b) { at = World.NextStep(at, b) ?? throw new Exception(a + " to " + b); Check(++steps < 7, a + " to " + b + " goes round in circles"); }
        }
        // Follow the arrow on foot from the back of the cave to the sea, and to the town.
        GameFlow f = Foot(); World w = f.World; w.RehearseWilds();
        w.Hear("rumour.coast"); w.Hear("rumour.town");
        foreach ((string id, Place goal) in new[] { ("rumour.coast", Place.Coast), ("rumour.town", Place.Town) })
        {
            PinLine(f, id); var seen = new List<Place>();
            for (int i = 0; i < 6 && w.Place != goal; i++)
            {
                Place from = w.Place; Whole(f.ErrandLine); Check(f.ErrandLine.Contains("\n"), "says the way: " + f.ErrandLine);
                Vec2 to = f.GuidePoint ?? throw new Exception("no arrow in " + from);
                w.RehearseStand(to); Place next = World.NextStep(from, goal).Value;
                w.WalkTo(next); Equal(next, w.Place, "the arrow stands at the way out of " + from); if (w.InLand) for (int k = 0; k < w.LandMap.Lairs.Count; k++) w.LairDays[k] = w.Day; seen.Add(w.Place); Frames(f, 2);
            }
            Equal(goal, w.Place, "walked " + string.Join(",", seen));
        }
        // The three ways that are no gates in the ground.
        f = Field(); w = f.World;
        foreach ((Place to, Vec2 at) in new[] { (Place.Sky, w.UpdraftAt), (Place.Mount, w.StairAt), (Place.Nether, w.FordAt) }) Check(Vec2.Distance(w.WayOut(to).Value, at) < 0.01f, to + " starts elsewhere");
    }

    static void BookFollows()
    {
        GameFlow f = Field(); World w = f.World; f.Guided = true; f.GoTitle(); f.Press(GameAction.Back);
        f = Field(); w = f.World; f.Guided = true; Frames(f, 60);
        w.Hear("clue.roof"); w.Hear("count_asked"); Frames(f, 30);
        Check(w.CountOpen, "a count to settle");
        List<BookEntry> all = ReadBook(f); Check(all.Any(e => e.Id == "count"), "it is in the book"); Check(all.Any(e => e.Id == "way" || e.Id.StartsWith("page.")), "and lessons");
        string before = f.ErrandLine;
        w.Hear("rumour.stair"); PinLine(f, "rumour.stair"); Frames(f, 40);
        Check(f.ErrandLine != before && f.ErrandLine.StartsWith(f.T("ui.news.stair")), "the corner says it: " + f.ErrandLine); Check(f.GuidePoint != null && Vec2.Distance(f.GuidePoint.Value, w.StairAt) < 0.01f, "the arrow");
        // Kept in a save without a place of its own, and nothing else in the book is.
        string dir = Path.Combine(Path.GetTempPath(), "vandao-book-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            string path = Path.Combine(dir, "slot.json"); GameFlow g = Field("w1", path); g.World.Hear("rumour.stair"); PinLine(g, "rumour.stair"); g.Press(GameAction.Save); Check(File.Exists(path), "saved: " + g.Message);
            GameFlow h = Started(path); h.Press(GameAction.Load); Equal("rumour.stair", h.World.Pinned, "still followed"); Whole(h.ErrandLine);
        }
        finally { Directory.Delete(dir, true); }
        // Once it is seen, it is struck out by itself.
        w.RehearseStand(w.StairAt); w.ClimbStair(); if (w.Place != Place.Mount) throw new Exception("no way up"); Frames(f, 5); w.RehearseStand(w.PlayerPos);
        for (int i = 0; i < 400 && w.Pinned != null; i++) { for (int k = 0; k < w.LandMap.Lairs.Count; k++) w.LairDays[k] = w.Day; f.Update(0.02); }
        Equal(null, w.Pinned, "over");
        // Somebody one looks for is found by standing in front of them.
        f = Field(); w = f.World; f.Guided = true; string noodle = w.Plain.Who("noodle"); f.Session.Names.Learn(World.PlayerId, noodle, NameKind.Birth, f.Session.Names.Of(noodle).BirthName, "told", 0); Frames(f, 40);
        PinLine(f, "who." + noodle); Whole(f.ErrandLine); Check(f.GuidePoint is Vec2 at && Vec2.Distance(at, w.PersonOf(noodle).Position) < 0.01f, "points at them");
        w.RehearseStand(w.PersonOf(noodle).Position + new Vec2(0, -1)); Frames(f, 60); Equal(null, w.Pinned, "found");
        // Twice the same key lets go.
        w.Hear("rumour.stair"); PinLine(f, "rumour.stair"); f.Press(GameAction.Book); f.TurnPage(BookPage.Told); f.FollowLine(); Equal(null, w.Pinned, "let go");
    }

    /// <summary>What a followed line does when it is over by itself, when somebody moves, and when there is a cart to keep up with.</summary>
    static void BookKeepsUp()
    {
        GameFlow f = Field(); World w = f.World; f.Guided = true; Frames(f, 60);
        w.Hear("rumour.stair"); PinLine(f, "rumour.stair"); Frames(f, 40); string title = f.Followed.Title;
        w.Heard.Remove("rumour.stair"); f.Autopilot = Idle; string said = null;
        for (int i = 0; i < 400 && w.Pinned != null; i++) { Hush(f); f.Update(0.02); said = f.Message; }
        Equal(null, w.Pinned, "over"); Check(said != null && said.Contains(title), "the stroke through it is told: " + said); Whole(said);
        // He goes from land to land, and the line goes after him.
        f = OnLand(Place.Plain); w = f.World; f.Guided = true; NamePlayer(f, "Lâm Khê"); MeetCutter(f); Says(f, "talk.ask.stele_shadow"); Says(f, "talk.ask.stele_help_1"); Says(f, "talk.ask.stele_name_true"); CloseBoard(f);
        f.Session.Names.Learn(World.PlayerId, Cutter, NameKind.Birth, f.Session.Names.Of(Cutter).BirthName, "told", 0); Settle(f); w.RehearseStand(w.LandMap.Ground.Gates[Place.Landing]);
        PinLine(f, "who." + Cutter); Frames(f, 40); Equal(Place.Plain, f.Followed.Where.Value, "where he is"); Place before = w.StonecutterLand.Value;
        for (int i = 0; i < 40 && w.StonecutterLand == before; i++) w.PassDays(1);
        Check(w.StonecutterLand != null && w.StonecutterLand != before, "he never moved on"); Hush(f); f.Autopilot = Idle; Frames(f, 60);
        Equal(w.StonecutterLand.Value, f.Followed.Where.Value, "the line goes after him"); Whole(f.ErrandLine);
        // Somebody walking beside a cart sees the cart in the corner, whatever the book follows.
        f = Road(); w = f.World; Whole(AskCarter(f, "talk.ask.escort")); f.Guided = true; w.Hear("rumour.stair"); PinLine(f, "rumour.stair");
        Check(w.Escorting && w.Pinned == "rumour.stair" && f.ErrandLine.Contains(f.T("ui.haul.at.town")), "the cart is out of sight: " + f.ErrandLine);
    }

    static void LateOnesKeepAway()
    {
        for (int i = 0; i < 12; i++)
            foreach (Place land in World.SteleLands)
            {
                string seed = "late" + i; GameFlow f = OnLand(land, Realm.Foundation, seed); World w = f.World; var (man, stone) = w.SteleSpots(land);
                var spots = new List<Vec2> { man, stone }; if (land == Place.Plain) spots.Add(w.ArenaAt);
                foreach (Vec2 at in spots)
                {
                    if (w.KeeperIn(land) != null) Check(Vec2.Distance(w.WardSpot(land), at) > 7, "in a keeper's lap: " + seed + " " + land + " " + Vec2.Distance(w.WardSpot(land), at));
                    if (w.GreatIn(land) != null) Check(Vec2.Distance(w.GreatDen(land), at) > 7, "in a den: " + seed + " " + land + " " + Vec2.Distance(w.GreatDen(land), at));
                    foreach (CompanionDef k in w.Beasts.Kinds) if (k.Land == land && !k.Roams && k.Bond != BondKind.Story) Check(Vec2.Distance(w.BeastSpot(land, k.Id), at) > 2.5f, "on a beast: " + seed + " " + land + " " + k.Id);
                }
            }
    }

    static void BookNews()
    {
        GameFlow f = Foot("news"); World w = f.World;
        var trades = new HashSet<string>(w.Villagers.Concat(w.WildFolk).Concat(w.TempleFolk).Select(v => v.Def.Trade));
        foreach (Rumour r in GameFlow.Rumours) { foreach (string k in new[] { "talk.rumour." + r.Id, "ui.news." + r.Id, "ui.news." + r.Id + ".body" }) Whole(f.T(k)); foreach (string t in r.Tellers) Check(trades.Contains(t), r.Id + ": nobody is a " + t); }
        // One story a day from each, never the same twice, and at the landing they lead out of it.
        var heard = new HashSet<string>(); string porter = w.Villagers.Find(v => v.Def.Trade == "porter").Def.Id;
        string Rumoured() => string.Join(",", w.Heard.Where(s => s.StartsWith("rumour.")));
        Whole(Pick(f, porter, "talk.ask.rumour")); string first = Rumoured(); Check(first != "", "heard something"); Equal(first, "rumour.plain", "the way out comes first");
        Check(f.NewsFrom(porter) == null, "enough for today");
        w.PassDays(1); Pick(f, porter, "talk.ask.rumour"); Check(Rumoured() != first, "and another tomorrow");
        Check(ReadBook(f).Count(e => e.Id.StartsWith("rumour.")) == 2, "both are written down");
        // What was seen is no news.
        foreach (Rumour r in GameFlow.Rumours) w.Hear("rumour." + r.Id);
        int told = ReadBook(f).Count(e => e.Id.StartsWith("rumour.")); Stand(f, w.Plain.LandingGate); w.WalkTo(Place.Plain); Equal(Place.Plain, w.Place, "outside"); Frames(f, 3);
        Check(ReadBook(f).All(e => e.Id != "rumour.plain"), "seen with one's own eyes"); Check(told >= 6, "told " + told);
    }

    static void BookLessons()
    {
        GameFlow f = Field("lesson"); World w = f.World; f.Guided = true;
        foreach (var l in GameFlow.Lessons) { Whole(f.T("ui.page." + l.id)); Whole(f.T("ui.page." + l.id + ".body")); Check(f.T("ui.page." + l.id + ".body").Length < 640, "too long: " + l.id); }
        Frames(f, 60); Check(f.BookHint == null || !f.BookHint.Contains(f.T("ui.book.hint_fresh").Split('{')[1].Substring(2)), "what an older life knows is not news: " + f.BookHint);
        w.Hear("haul_seen"); for (int i = 0; i < 900 && !w.Heard.Contains("page.haul"); i++) { Calm(w); f.Update(0.02); }
        Check(w.Heard.Contains("page.haul"), "written down"); Check(f.BookHint != null, "and it says so"); Whole(f.BookHint);
        f.Press(GameAction.Book); if (f.BookPage != BookPage.Learned) f.TurnPage(BookPage.Learned); Equal("page.haul", f.BookEntry.Id, "opens at the new page"); Check(f.CountOf(BookPage.Learned) >= 5, "pages");
        Check(!f.CanFollow(f.BookEntry), "a lesson leads nowhere"); f.Press(GameAction.Interact); Equal(null, w.Pinned, "nothing to follow");
        foreach (GameAction a in new[] { GameAction.Next, GameAction.Down, GameAction.Down, GameAction.Up, GameAction.Prev, GameAction.Prev, GameAction.Choice1, GameAction.Choice4, GameAction.Up }) { f.Press(a); Equal(GameScreen.Book, f.Screen, "still open"); }
        foreach ((GameAction key, GameScreen to) in new[] { (GameAction.Map, GameScreen.Map), (GameAction.Book, GameScreen.Book), (GameAction.Inventory, GameScreen.Bag), (GameAction.Book, GameScreen.Book), (GameAction.Skills, GameScreen.Skills), (GameAction.Book, GameScreen.Book) }) { f.Press(key); Equal(to, f.Screen, "from board to board"); }
        f.Press(GameAction.Back); Equal(GameScreen.Play, f.Screen, "back");
    }

    /// <summary>Lives in many states, each read from cover to cover.</summary>
    static void BookEverywhere()
    {
        var ids = new HashSet<string>();
        foreach (string file in Directory.GetFiles(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures"), "*.json"))
        {
            string dir = Path.Combine(Path.GetTempPath(), "vandao-book-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
            try { string path = Path.Combine(dir, "slot.json"); File.Copy(file, path); GameFlow g = Started(path); g.Press(GameAction.Load); if (g.World.OnRiver) continue; foreach (BookEntry e in ReadBook(g)) ids.Add(e.Id); }
            finally { Directory.Delete(dir, true); }
        }
        foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Town, Place.Sky, Place.Mount, Place.Nether })
        {
            GameFlow f = InLandOf(land, "book" + land); World w = f.World; if (land == Place.Nether) { w.RehearseNether(); Still(f); } else HushAll(f); Frames(f, 2); Equal(land, w.Place, "there");
            foreach (CompanionDef k in w.Beasts.Kinds) w.Hear("beast.met." + k.Id);
            foreach (InsightPlace p in w.Insight.Places) w.Hear((p.Land == land ? "insight.found." : "insight.told.") + p.Id);
            foreach (string s in new[] { "root_asked", "sub_ready", "clue.roof", "clue.well", "clue.graves", "count_asked", "has_shoe", "book_away", "eye.plain.0", "eye.coast.0", "eye.town.0", "marks.plain", "marks.coast", "marks.town", "kites_told", "camp_found", "camp_trail", "been.Slope", "keeper_owned", "haul_seen", "seen.market", "seen.pillows", "land_taught", "nmsg.lanternmother.asked", "great_known.x" }) w.Hear(s);
            if (w.GreatIn(land) != null) w.RehearseTrace(1);
            foreach (string id in w.WildFolk.Concat(w.Villagers).Concat(w.TempleFolk).Select(v => v.Def.Id)) f.Session.Names.Learn(World.PlayerId, w.HolderOf(id), NameKind.Birth, f.Session.Names.Of(w.HolderOf(id)).BirthName, "told", 0);
            List<BookEntry> all = ReadBook(f); foreach (BookEntry e in all) ids.Add(e.Id);
            foreach (BookEntry e in all.Where(e => !e.Id.StartsWith("page.") && e.Where != null).ToList()) { w.FollowLine(e.Id); Whole(f.ErrandLine); Vec2? at = f.GuidePoint; if (e.Where != land) Check(at != null, e.Id + ": no arrow out of " + land); if (at is Vec2 p && !(e.Id.StartsWith("great.") && w.GreatIn(land)?.Phase == GreatPhase.Down)) Check(p.X >= -1 && p.Y >= -1 && p.X <= w.Floor.X + 1 && p.Y <= w.Floor.Y + 1, e.Id + " points out of " + land); }
            w.FollowLine(null);
        }
        foreach (string id in new[] { "count", "steps", "order", "nails", "furnaces", "letters", "camp", "rift", "root", "keeper", "mount", "word.lanternmother", "insight.", "beast.weasel", "great.Plain", "way", "who.npc.ben_tro.fisher" }) Check(ids.Any(i => i.StartsWith(id)), "never seen in the book: " + id + " among " + string.Join(" ", ids.Where(i => !i.StartsWith("who.") && !i.StartsWith("page."))));
    }
}
