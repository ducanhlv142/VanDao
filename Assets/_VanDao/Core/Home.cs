using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    /// <summary>Something that can stand in one's own cave, and who parts with it.</summary>
    public sealed class PieceDef
    {
        public string Id, From;
        /// <summary>Null for what neither feeds nor hinders anything.</summary>
        public Element? Element;
        /// <summary>How much of it one cannot walk through. 0 for what lies flat.</summary>
        public float Radius;
        public int Coins;
        public bool IsBed => Id.StartsWith("bed", StringComparison.Ordinal);
    }

    /// <summary>What one kind of breath does for whoever carries it out of the door, by how many things stand behind it.</summary>
    public sealed class BreathDef { public Effect Effect; public readonly int[] Levels = new int[World.FullBreath]; }

    public sealed class HomeDef
    {
        public const string Table = "table", Nest = "nest", Hearth = "hearth", Jar = "jar", Lantern = "lantern", Rack = "swordrack", Chimes = "chimes", Books = "books", Incense = "incense", Cistern = "cistern";
        public readonly List<PieceDef> Pieces = new List<PieceDef>();
        public readonly BreathDef[] Breaths = new BreathDef[5];
        public float LinkReach, Apart;
        public int BreathDays, GrowDays, WetDays, DryDays, GuestPercent, TendedPercent, TracesFrom, SpringDays, RoadEvery, RoadStays, ThinkDays;
        public int WorkMs, LastWorkMs, HushMs, ListenMs, GraceMs, GraceMoreMs;
        public float PuppetSpeed;
        public string RoadItem, StayItem;

        public PieceDef Of(string id) => Pieces.Find(p => p.Id == id);

        public static HomeDef Parse(JsonObject o, AlchemyDef herbs, Func<string, bool> trade)
        {
            var d = new HomeDef();
            foreach (object raw in o.List("pieces"))
            {
                var p = new JsonObject(raw, o.Where + ".pieces[" + d.Pieces.Count + "]");
                string e = p.StringOrNull("element");
                var x = new PieceDef { Id = p.String("id"), From = p.String("from"), Coins = p.Int("coins", 0, 1000), Radius = p.Float("radius", 0, 0.6f) };
                if (e != null) x.Element = Enum.TryParse(e, out Element v) && v.ToString() == e ? v : throw new DataException(p.Where + ".element: unknown value " + e);
                if (x.Id.Contains(".") || d.Of(x.Id) != null) throw new DataException(p.Where + ".id: twice or not a plain word: " + x.Id);
                if (!trade(x.From)) throw new DataException(p.Where + ".from: nobody is the " + x.From);
                p.Done();
                d.Pieces.Add(x);
            }
            foreach (string id in new[] { Table, Nest, Hearth, Jar, Lantern, Rack, Chimes, Books, Incense, Cistern, "bed1" }) if (d.Of(id) == null) throw new DataException(o.Where + ".pieces: no " + id);
            JsonObject b = o.Object("breaths");
            for (int i = 0; i < 5; i++)
            {
                JsonObject p = b.Object(((Element)i).ToString());
                string s = p.String("effect");
                var x = d.Breaths[i] = new BreathDef { Effect = Enum.TryParse(s, out Effect f) && f.ToString() == s ? f : throw new DataException(p.Where + ".effect: unknown value " + s) };
                List<object> row = p.List("levels");
                if (row.Count != x.Levels.Length) throw new DataException(p.Where + ".levels: expected " + x.Levels.Length);
                for (int k = 0; k < row.Count; k++) x.Levels[k] = row[k] is double n && n == Math.Floor(n) && n > (k == 0 ? 0 : x.Levels[k - 1]) && n <= 100 ? (int)n : throw new DataException(p.Where + ".levels: must hold growing whole numbers");
                p.Done();
            }
            b.Done();
            JsonObject t = o.Object("numbers");
            int N(string key, int min, int max) => t.Int(key, min, max);
            int Ticks(string key) { int ms = t.Int(key, World.TickMs, 60000); return ms % World.TickMs == 0 ? ms : throw new DataException(t.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.LinkReach = t.Float("linkReach", 1, 5); d.Apart = t.Float("apart", 0.6f, d.LinkReach); d.PuppetSpeed = t.Float("puppetSpeed", 0.3f, 4);
            d.BreathDays = N("breathDays", 1, 30); d.GrowDays = N("growDays", 1, 100); d.WetDays = N("wetDays", 1, d.GrowDays); d.DryDays = N("dryDays", d.GrowDays, 200);
            d.GuestPercent = N("guestPercent", 1, 100); d.TendedPercent = N("tendedPercent", d.GuestPercent, 100); d.TracesFrom = N("tracesFrom", 1, 10); d.SpringDays = N("springDays", 10, 3600);
            d.RoadEvery = N("roadEvery", 4, 360); d.RoadStays = N("roadStays", 1, d.RoadEvery - 1); d.ThinkDays = N("thinkDays", 1, 30);
            d.WorkMs = Ticks("workMs"); d.LastWorkMs = Ticks("lastWorkMs"); d.HushMs = Ticks("hushMs"); d.ListenMs = Ticks("listenMs"); d.GraceMs = Ticks("graceMs"); d.GraceMoreMs = Ticks("graceMoreMs");
            if (d.GraceMoreMs < d.GraceMs || d.GraceMoreMs >= d.ListenMs) throw new DataException(t.Where + ".graceMoreMs: it would never hear anybody");
            d.RoadItem = t.String("roadItem"); d.StayItem = t.String("stayItem");
            t.Done();
            o.Done();
            if (herbs == null) throw new DataException(o.Where + ": nothing could grow in the beds");
            return d;
        }
    }

    /// <summary>Something standing in the cave.</summary>
    public sealed class HomePiece
    {
        public PieceDef Def;
        public Vec2 At;
        /// <summary>What it counts as. Earth lies in an empty bed, and wood grows in one that is planted.</summary>
        public Element? Element;
    }

    /// <summary>Two things near enough to matter to each other. When it feeds, From gives and To is fed. When it does not, From is in To's way.</summary>
    public sealed class HomeLink { public HomePiece From, To; public bool Feeds; }

    /// <summary>What reaches the seat: one kind of breath, and how many hands it went through.</summary>
    public struct HomeBreath { public Element Element; public int Level; public HomePiece Door; public bool Choked; }

    public enum WatchStep { Walk, Work, Hush, Listen, Slow }

    /// <summary>Somebody hides in the corner, and something comes out and sets the house right. Never saved.</summary>
    public sealed class HomeWatch
    {
        public readonly List<Vec2> Stops = new List<Vec2>();
        public readonly List<string> Things = new List<string>();
        public int Stop;
        public WatchStep Step;
        public long StepMs;
        public Vec2 Position, Facing = new Vec2(0, -1);
        public bool Last => Stop == Stops.Count - 1;
        internal int movedMs;
    }

    /// <summary>One's own cave: what people part with, where it stands, what it makes of the air, what grows there, who comes, and who keeps it.</summary>
    public sealed partial class World
    {
        /// <summary>A whole circle of five. Anything less is counted by the links behind the last thing.</summary>
        public const int FullBreath = 5;
        public const string HomeCorner = "hcorner", HomePuppet = "hpuppet", HomeTrace = "htrace", HomeGuest = "hguest";
        const string OwnMark = "home.own.", AtMark = "home.at.", BedMark = "home.bed.", BreathMark = "home.breath.";
        static readonly string[] PuppetEnds = { "stay", "road" };

        /// <summary>People of the landing, whom the mountain's own list does not name.</summary>
        internal static readonly List<string> LandingGivers = new List<string> { "porter", "fisher", "healer", "herbalist" };
        public HomeDef Home => Wilds?.Home;
        public bool AtHome => Place == Place.Cave;
        /// <summary>A cave with an open door that the player has stood in.</summary>
        public bool HasHome => Home != null && CaveOpen && Heard.Contains("been.Cave");

        void ResetHome() { HomeHeld = null; HomeWatch = null; homeKnown = -1; homeCorner = null; }

        // ---- what is remembered: marks among what was heard, so that no save has to change ----

        readonly List<HomePiece> homePieces = new List<HomePiece>();
        List<Column> homeSolid;
        int homeKnown = -1, homeVersion;
        void HomeChanged() => homeVersion++;
        int HomeStamp => Heard.Count * 4096 + homeVersion % 4096;

        /// <summary>For the automatic run, after it has put back what was heard.</summary>
        public void ForgetHomeLayout() { ResetHome(); Refresh(); }

        void ReadHome()
        {
            if (homeKnown == HomeStamp) return;
            homeKnown = HomeStamp;
            homePieces.Clear();
            homeSolid = null;
            foreach (string s in Heard)
            {
                if (!s.StartsWith(AtMark, StringComparison.Ordinal)) continue;
                string[] part = s.Substring(AtMark.Length).Split('.');
                if (part.Length != 3 || !(Home?.Of(part[0]) is PieceDef d) || homePieces.Exists(p => p.Def == d) || !int.TryParse(part[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int x) || !int.TryParse(part[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int y)) continue;
                homePieces.Add(new HomePiece { Def = d, At = new Vec2(x / 100f, y / 100f), Element = d.IsBed && PlantIn(d.Id) != null ? Element.Wood : d.Element });
            }
        }

        public List<HomePiece> HomePieces { get { ReadHome(); return homePieces; } }
        public HomePiece PieceAt(string id) => HomePieces.Find(p => p.Def.Id == id);
        public bool Owns(string id) => Heard.Contains(OwnMark + id);
        public int PiecesOwned { get { int n = 0; if (Home != null) foreach (PieceDef p in Home.Pieces) if (Owns(p.Id)) n++; return n; } }
        public List<PieceDef> PiecesStored => Home == null ? new List<PieceDef>() : Home.Pieces.FindAll(p => Owns(p.Id) && PieceAt(p.Id) == null);
        /// <summary>The first thing that was ever carried in, or null.</summary>
        public string FirstPiece { get { foreach (string s in Heard) if (s.StartsWith("home.first.", StringComparison.Ordinal)) return s.Substring(11); return null; } }

        List<Column> HomeSolid
        {
            get
            {
                ReadHome();
                if (homeSolid != null) return homeSolid;
                homeSolid = new List<Column>(Map(Place.Cave).Solid);
                foreach (HomePiece p in homePieces) if (p.Def.Radius > 0) homeSolid.Add(new Column { Position = p.At, Radius = p.Def.Radius });
                return homeSolid;
            }
        }

        void Unplace(string id) { Heard.RemoveWhere(s => s.StartsWith(AtMark + id + ".", StringComparison.Ordinal)); HomeChanged(); }
        void Put(string id, Vec2 at)
        {
            Unplace(id);
            Heard.Add(AtMark + id + "." + Cm(at.X) + "." + Cm(at.Y));
            HomeChanged();
        }
        static string Cm(float v) => ((int)Math.Round(v * 100)).ToString(CultureInfo.InvariantCulture);
        static Vec2 Whole(Vec2 v) => new Vec2((int)Math.Round(v.X * 100) / 100f, (int)Math.Round(v.Y * 100) / 100f);

        // ---- getting things ----

        /// <summary>What this trade would part with next, or null.</summary>
        public PieceDef OfferOf(string trade) => !HasHome ? null : Home.Pieces.Find(p => p.From == trade && !Owns(p.Id));
        /// <summary>Is there still somebody somewhere with a thing to part with?</summary>
        public bool MoreToAskFor => Home.Pieces.Exists(p => !Owns(p.Id) && PersonAt(p.From) is string id && !HasGone(id));
        public bool CanTakeHome(PieceDef p) => p != null && Free && OfferOf(p.From) == p && Coins >= p.Coins;
        public void TakeHome(PieceDef p)
        {
            if (!CanTakeHome(p)) return;
            Coins -= p.Coins;
            Heard.Add(OwnMark + p.Id);
            if (FirstPiece == null) Heard.Add("home.first." + p.Id);
        }

        // ---- where things may stand ----

        Vec2? homeCorner;
        /// <summary>Where whatever has no place yet is kept. Drawn from dice of its own, so nothing in an older world moves.</summary>
        public Vec2 CornerAt
        {
            get
            {
                if (homeCorner is Vec2 known) return known;
                WildMap m = Map(Place.Cave);
                var r = new StableRandom(Seed, "home", "corner");
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.99, Math.Max(0, i - 200)); // whatever is asked for, it ends
                    var at = new Vec2(0.9f + r.Cm(Tuning.Width - 1.8f), 1 + r.Cm(Tuning.WaterEdgeY - 1.9f));
                    if (i < 400 && at.X > 3.2f && at.X < Tuning.Width - 3.2f) continue; // to one side, if there is any room there
                    if (!FreeOfCave(at, 1.7f * slack, 0.5f) || !m.AllReached(new List<Vec2> { at }, Floor0, Tuning.PlayerRadius)) continue;
                    homeCorner = at;
                    return at;
                }
            }
        }
        Vec2 Floor0 => new Vec2(Tuning.Width, Tuning.WaterEdgeY);

        /// <summary>Clear of what the cave itself holds.</summary>
        bool FreeOfCave(Vec2 at, float apart, float radius)
        {
            WildMap m = Map(Place.Cave);
            if (at.X < 0.5f + radius || at.X > Floor0.X - 0.5f - radius || at.Y < 0.4f + radius || at.Y > Floor0.Y - 0.3f - radius) return false;
            foreach (Vec2 g in m.Gates.Values) if (Vec2.Distance(g, at) < Math.Max(1.2f, apart)) return false;
            foreach (Vec2 p in m.Points.Values) if (Vec2.Distance(p, at) < apart) return false;
            foreach (Vec2 p in m.Nooks) if (Vec2.Distance(p, at) < apart) return false;
            return Vec2.Distance(Wilds.SeekerInside, at) >= apart && Vec2.Distance(CrackAt, at) >= apart && m.Solid.TrueForAll(c => Vec2.Distance(c.Position, at) >= c.Radius + radius + 0.05f);
        }

        /// <summary>Is there room for it here? Says nothing yet about whether it would shut anything off.</summary>
        public bool HasRoom(PieceDef d, Vec2 at) =>
            FreeOfCave(at, Home.Apart, d.Radius) && Vec2.Distance(CornerAt, at) >= Home.Apart && HomePieces.TrueForAll(p => p.Def == d || Vec2.Distance(p.At, at) >= Home.Apart);

        /// <summary>With it standing there, can everything still be walked to?</summary>
        bool LeavesWays(PieceDef d, Vec2 at)
        {
            WildMap m = Map(Place.Cave);
            var with = new WildMap();
            foreach (var g in m.Gates) with.Gates[g.Key] = g.Value;
            with.Solid.AddRange(m.Solid);
            var there = new List<(Vec2 at, float r)> { (at, d.Radius) };
            foreach (HomePiece p in HomePieces) if (p.Def != d) there.Add((p.At, p.Def.Radius));
            foreach (var p in there) if (p.r > 0) with.Solid.Add(new Column { Position = p.at, Radius = p.r });
            var all = new List<Vec2>(m.Points.Values) { CornerAt, Wilds.SeekerInside, CrackAt };
            all.AddRange(m.Nooks);
            if (!with.AllReached(all, Floor0, Tuning.PlayerRadius)) return false;
            // A thing one can walk round only has to be reached from one side.
            return there.TrueForAll(p => { for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; Vec2 beside = p.at + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (p.r + 0.6f); if (beside.X > 0.4f && beside.Y > 0.4f && beside.X < Floor0.X - 0.4f && beside.Y < Floor0.Y - 0.4f && with.AllReached(new List<Vec2> { beside }, Floor0, Tuning.PlayerRadius)) return true; } return false; });
        }

        // ---- carrying one ----

        /// <summary>What is in the player's hands, looking for a place, or null.</summary>
        public PieceDef HomeHeld { get; private set; }
        /// <summary>Where it would go down.</summary>
        public Vec2 HomeGhost { get; private set; }
        public bool GhostFits => HomeHeld != null && HasRoom(HomeHeld, HomeGhost) && (HomeHeld.Radius <= 0 || Vec2.Distance(HomeGhost, PlayerPos) >= HomeHeld.Radius + Tuning.PlayerRadius);
        const float ArmsLength = 1.7f;

        public void LiftPiece(string id)
        {
            if (!AtHome || !CanWalk || !Owns(id) || HomeWatch != null) return;
            HomeHeld = Home.Of(id);
            HomeGhost = PieceAt(id)?.At ?? Whole(PlayerPos + PlayerFacing);
        }
        public void DropHeld() => HomeHeld = null;
        public void StorePiece(string id) { if (AtHome && PieceAt(id) != null) { Unplace(id); PullUp(id); } }
        /// <summary>"placed", "room" when something is in the way, "shut" when it would close something off.</summary>
        public string PlaceHeld()
        {
            if (HomeHeld == null) return null;
            if (!GhostFits) return "room";
            if (!LeavesWays(HomeHeld, HomeGhost)) return "shut";
            Put(HomeHeld.Id, HomeGhost);
            Emit(EventKind.HomePlaced, HomeGhost, 0, HomeHeld.Id);
            HomeHeld = null;
            return "placed";
        }
        /// <summary>For tests and automatic runs.</summary>
        public bool RehearsePiece(string id, Vec2 at)
        {
            Heard.Add(OwnMark + id);
            if (FirstPiece == null) Heard.Add("home.first." + id);
            at = Whole(at);
            if (!HasRoom(Home.Of(id), at) || !LeavesWays(Home.Of(id), at)) return false;
            Put(id, at);
            return true;
        }

        void HoldBackHome(ref PlayerInput input)
        {
            if (HomeHeld == null && HomeWatch == null) return;
            if (HomeHeld != null)
            {
                Vec2 to = input.AimPoint - PlayerPos;
                HomeGhost = Whole(PlayerPos + (to.Length > ArmsLength ? to.NormalizedOr(PlayerFacing) * ArmsLength : to));
            }
            input.Press = Command.None;
            input.Draw = false;
        }

        // ---- what the things do to each other ----

        static bool Gives(Element a, Element b) => ((int)a + 1) % 5 == (int)b;

        /// <summary>Everything near enough to matter, counting what is held as if it already stood.</summary>
        public List<HomeLink> HomeLinks()
        {
            var all = new List<HomePiece>(HomePieces);
            if (HomeHeld != null)
            {
                Element? e = PieceAt(HomeHeld.Id)?.Element ?? HomeHeld.Element;
                all.RemoveAll(p => p.Def == HomeHeld);
                if (GhostFits) all.Add(new HomePiece { Def = HomeHeld, At = HomeGhost, Element = e });
            }
            return LinksOf(all);
        }
        List<HomeLink> LinksOf(List<HomePiece> all)
        {
            var list = new List<HomeLink>();
            for (int i = 0; i < all.Count; i++)
                for (int k = i + 1; k < all.Count; k++)
                {
                    if (!(all[i].Element is Element a) || !(all[k].Element is Element b) || a == b || Vec2.Distance(all[i].At, all[k].At) > Home.LinkReach) continue;
                    // Of any two that differ, one either feeds the other or stands in its way.
                    bool feeds = Gives(a, b) || Gives(b, a), first = feeds ? Gives(a, b) : ((int)a + 2) % 5 == (int)b;
                    list.Add(new HomeLink { From = first ? all[i] : all[k], To = first ? all[k] : all[i], Feeds = feeds });
                }
            return list;
        }

        /// <summary>
        /// The thing nearest to the seat is the door. Behind it stands whatever feeds it, and whatever feeds that. Something that stands in another's way passes nothing on.
        /// </summary>
        public HomeBreath BreathOf(List<HomeLink> links)
        {
            Vec2 seat = Map(Place.Cave).Points["seat"];
            var here = new List<HomePiece>(HomePieces);
            if (HomeHeld != null) { here.RemoveAll(p => p.Def == HomeHeld); if (GhostFits) here.Add(new HomePiece { Def = HomeHeld, At = HomeGhost, Element = PieceAt(HomeHeld.Id)?.Element ?? HomeHeld.Element }); }
            HomePiece door = null;
            foreach (HomePiece p in here) if (p.Element != null && Vec2.Distance(p.At, seat) <= Home.LinkReach && (door == null || Vec2.Distance(p.At, seat) < Vec2.Distance(door.At, seat))) door = p;
            var b = new HomeBreath { Door = door };
            if (door == null) return b;
            b.Element = door.Element.Value;
            bool Choked(PieceDef d) => links.Exists(l => !l.Feeds && (l.From.Def == d || l.To.Def == d));
            if (Choked(door.Def)) { b.Choked = true; return b; }
            int Behind(PieceDef d, int left)
            {
                int most = 0;
                if (left > 0) foreach (HomeLink l in links) if (l.Feeds && l.To.Def == d && !Choked(l.From.Def)) most = Math.Max(most, 1 + Behind(l.From.Def, left - 1));
                return most;
            }
            // Each kind is fed by one other kind only, so five links need all five of them.
            b.Level = Math.Min(FullBreath, Behind(door.Def, FullBreath));
            return b;
        }
        public HomeBreath BreathNow => BreathOf(HomeLinks());

        // ---- what is carried out of the door ----

        /// <summary>The breath of the house the player still carries: which, how much of it, and for how many days yet.</summary>
        public (Element element, int level, int days)? BreathCarried
        {
            get
            {
                if (Home == null) return null;
                foreach (string s in Heard)
                {
                    if (!s.StartsWith(BreathMark, StringComparison.Ordinal)) continue;
                    string[] part = s.Substring(BreathMark.Length).Split('.');
                    if (part.Length != 3 || !Enum.TryParse(part[0], out Element e) || !int.TryParse(part[1], out int level) || !int.TryParse(part[2], out int day) || level < 1 || level > FullBreath) return null;
                    return Day < day + Home.BreathDays ? (e, level, day + Home.BreathDays - Day) : ((Element, int, int)?)null;
                }
                return null;
            }
        }
        void AddBreath() { if (BreathCarried is ValueTuple<Element, int, int> b) effects[(int)Home.Breaths[(int)b.Item1].Effect] += Home.Breaths[(int)b.Item1].Levels[b.Item2 - 1]; }

        void DaysOfHome() { if (Home != null && BreathCarried == null && Heard.RemoveWhere(s => s.StartsWith(BreathMark, StringComparison.Ordinal)) > 0) Refresh(); }

        void LeaveHome()
        {
            HomeHeld = null;
            HomeWatch = null;
            if (!AtHome || Home == null) return;
            SetTally("home.left.", Day);
            HomeBreath b = BreathNow;
            if (b.Level < 1) return;
            Heard.RemoveWhere(s => s.StartsWith(BreathMark, StringComparison.Ordinal));
            Heard.Add(BreathMark + b.Element + "." + b.Level + "." + Day);
            Refresh();
        }

        // ---- the beds ----

        /// <summary>What grows in this bed, or null.</summary>
        public string PlantIn(string bed) { string s = BedLine(bed); return s?.Substring(0, s.LastIndexOf('.')); }
        string BedLine(string bed) { foreach (string s in Heard) if (s.StartsWith(BedMark + bed + ".", StringComparison.Ordinal)) return s.Substring(BedMark.Length + bed.Length + 1); return null; }
        /// <summary>Water within reach of the roots, whatever else stands there, or somebody who carries it.</summary>
        public bool IsWatered(string bed) => PuppetTends || NearBed(bed, Element.Water);
        public bool IsStunted(string bed) => NearBed(bed, Element.Metal);
        bool NearBed(string bed, Element e) => PieceAt(bed) is HomePiece b && HomePieces.Exists(p => p.Element == e && Vec2.Distance(p.At, b.At) <= Home.LinkReach);
        int NeedOf(string bed) => IsStunted(bed) ? IsWatered(bed) ? Home.GrowDays : Home.DryDays : IsWatered(bed) ? Home.WetDays : Home.GrowDays;
        /// <summary>Days until it can be cut, 0 when it can, -1 when nothing grows there.</summary>
        public int BedLeft(string bed) { string s = BedLine(bed); return s == null ? -1 : Math.Max(0, NeedOf(bed) - (Day - int.Parse(s.Substring(s.LastIndexOf('.') + 1), CultureInfo.InvariantCulture))); }
        public bool AnyBedRipe => HomePieces.Exists(p => p.Def.IsBed && BedLeft(p.Def.Id) == 0);
        public int YieldOf(string bed) => IsWatered(bed) ? 3 : 2;

        public void Plant(string bed, string herb)
        {
            if (!AtHome || PieceAt(bed) == null || !Home.Of(bed).IsBed || PlantIn(bed) != null || Alchemy.Herb(herb) == null || !(Bag.Find(i => i.Def.Id == herb) is Item seed)) return;
            Lose(seed);
            Heard.Add(BedMark + bed + "." + herb + "." + Day);
            HomeChanged();
        }
        /// <summary>Returns how many were cut.</summary>
        public int CutBed(string bed)
        {
            if (!AtHome || BedLeft(bed) != 0) return 0;
            string herb = PlantIn(bed);
            int n = YieldOf(bed);
            for (int i = 0; i < n; i++) Gain(herb, "grown", null);
            Emit(EventKind.HomeCut, PieceAt(bed).At, n, herb);
            ClearBed(bed);
            return n;
        }
        void ClearBed(string bed) { Heard.RemoveWhere(s => s.StartsWith(BedMark + bed + ".", StringComparison.Ordinal)); HomeChanged(); }
        /// <summary>Whoever carries a bed into the corner gives up what grew in it.</summary>
        void PullUp(string id) { if (Home.Of(id).IsBed) ClearBed(id); }

        // ---- small things, once a day ----

        public bool DoneToday(string what) => Tally("home." + what + ".") == Day + 1;
        void DoToday(string what) => SetTally("home." + what + ".", Day + 1);
        public bool CanCook => PieceAt(HomeDef.Hearth) != null && PieceAt(HomeDef.Jar) != null && !DoneToday("cooked");
        public void Cook() { if (!AtHome || !CanCook) return; DoToday("cooked"); Gain("heal.rice", "own", null); PlayerHp = MaxHp; }
        public void BurnIncense() { if (AtHome) DoToday("incense"); }
        /// <summary>Somebody the player knew is no longer there: another sits in their place, or nobody does.</summary>
        public bool AnybodyGone => Villagers.Exists(v => IsHeir(v.Def.Id) || HasGone(v.Def.Id)) || WildFolk.Exists(v => IsHeir(v.Def.Id) || HasGone(v.Def.Id));
        public bool LanternLit => PieceAt(HomeDef.Lantern) != null && !Heard.Contains("home.dark");
        public void TurnLantern() { if (!Heard.Remove("home.dark")) Heard.Add("home.dark"); }
        /// <summary>The weapon that lies on the rack for show, as long as it is still the player's.</summary>
        public ItemDef OnRack { get { foreach (string s in Heard) if (s.StartsWith("home.rack.", StringComparison.Ordinal)) return Bag.Find(i => i.Def.Id == s.Substring(10) && !IsWorn(i))?.Def; return null; } }
        public void HangUp(ItemDef d) { Heard.RemoveWhere(s => s.StartsWith("home.rack.", StringComparison.Ordinal)); if (d != null) Heard.Add("home.rack." + d.Id); }
        public List<Companion> AtNest => PieceAt(HomeDef.Nest) == null ? new List<Companion>() : Companions.FindAll(c => c != Walking);

        // ---- who comes ----

        /// <summary>The trade of whoever has come up today to see what became of their things, or null. The same day always brings the same person.</summary>
        public string GuestToday
        {
            get
            {
                if (Home == null || PieceAt(HomeDef.Table) == null || Tally("home.seenoff.") == Day + 1 || HomeWatch != null) return null;
                var r = new StableRandom(Seed, "home", "guest." + Day);
                if (r.Next(100) >= (PuppetEnd == "stay" ? Home.TendedPercent : Home.GuestPercent)) return null;
                var may = new List<string>();
                foreach (PieceDef p in Home.Pieces) if (Owns(p.Id) && !may.Contains(p.From) && PersonAt(p.From) is string id && !IsHeir(id) && !HasGone(id) && !Shuns(id)) may.Add(p.From);
                return may.Count == 0 ? null : may[r.Next(may.Count)];
            }
        }
        public string GuestId => GuestToday is string trade ? PersonAt(trade) : null;
        public Vec2 GuestAt => Beside(PieceAt(HomeDef.Table).At, 0.85f);
        public int VisitsOf(string trade) => Tally("home.visits." + trade + ".");
        public void SeeGuest() { if (GuestToday is string t && !DoneToday("met")) { DoToday("met"); SetTally("home.visits." + t + ".", VisitsOf(t) + 1); } }
        public void SeeOffGuest() => SetTally("home.seenoff.", Day + 1);
        /// <summary>How the guest finds what they gave: "well", "poor" when something stands in its way, "stored" when it stands nowhere.</summary>
        public string FindsIt(string trade)
        {
            PieceDef d = Home.Pieces.Find(p => p.From == trade && Owns(p.Id) && PieceAt(p.Id) != null); // one of theirs in use is enough
            if (d == null) return "stored";
            return HomeLinks().Exists(l => !l.Feeds && (l.From.Def == d || l.To.Def == d)) ? "poor" : "well";
        }
        public bool CanPourTea => GuestToday != null && !DoneToday("tea");
        /// <summary>Tea for the guest, who does not come with empty hands. Returns the id of what they leave, or null for coins.</summary>
        public string PourTea()
        {
            if (!CanPourTea) return null;
            DoToday("tea");
            int what = new StableRandom(Seed, "home", "gift." + Day).Next(Alchemy.Herbs.Count + 1);
            if (what == Alchemy.Herbs.Count) { Coins += 2; return null; }
            Gain(Alchemy.Herbs[what].Id, "given", GuestId);
            return Alchemy.Herbs[what].Id;
        }

        /// <summary>A free spot next to something, on the first side that has one. Not on top of a chest, or whoever stands there could not be spoken to.</summary>
        Vec2 Beside(Vec2 at, float far)
        {
            for (int strict = 1; strict >= 0; strict--)
                foreach (int deg in new[] { 0, 180, -90, 45, 135, -45, -135, 90 })
                {
                    Vec2 p = at + new Vec2((float)Math.Cos(deg * Math.PI / 180), (float)Math.Sin(deg * Math.PI / 180)) * far;
                    if (p.X < 0.5f || p.Y < 0.5f || p.X > Floor0.X - 0.5f || p.Y > Floor0.Y - 0.5f || HomeSolid.Exists(c => Vec2.Distance(c.Position, p) < c.Radius + 0.32f) || HomePieces.Exists(x => Vec2.Distance(x.At, p) <= 0.5f)) continue;
                    if (strict == 0 || Map(Place.Cave).Nooks.TrueForAll(n => Vec2.Distance(n, p) >= 1.1f)) return p;
                }
            return at + new Vec2(0, -far);
        }

        // ---- whoever keeps the house ----

        public int HomeTraces => Tally("home.traces.");
        public bool PuppetMet => Heard.Contains("home.puppet.met");
        /// <summary>The player has let it believe that its master came back.</summary>
        public bool PuppetFooled => Heard.Contains("home.puppet.master") && !PuppetKnows;
        public bool PuppetKnows => TruthDay >= 0;
        int TruthDay => Tally("home.puppet.truth.") - 1;
        /// <summary>stay, road, or null while it has not been asked.</summary>
        public string PuppetEnd { get { foreach (string e in PuppetEnds) if (Tally("home.puppet." + e + ".") > 0) return e; return null; } }
        int RoadDay => Tally("home.puppet.road.") - 1;
        bool PuppetTends => PuppetMet && !PuppetStopped && (PuppetEnd == "stay" || PuppetFooled);
        /// <summary>Nobody has turned its key for too long.</summary>
        public bool PuppetStopped => PuppetMet && Day - (Tally("home.wound.") - 1) > Home.SpringDays;
        public int YearsUnwound => (Day - (Tally("home.wound.") - 1)) / YearDays;
        public bool CanAskPuppet => PuppetKnows && PuppetEnd == null && Day - TruthDay >= Home.ThinkDays;
        public int RoadTrips => PuppetEnd == "road" ? (Day - RoadDay) / Home.RoadEvery : 0;
        public bool PuppetHere => Home != null && PuppetMet && HomeWatch == null && (PuppetStopped || (PuppetEnd == "road" ? RoadTrips > 0 && (Day - RoadDay) % Home.RoadEvery < Home.RoadStays : PuppetEnd == "stay" || PuppetFooled || CanAskPuppet));
        /// <summary>It has come home from somewhere and has something to show.</summary>
        public bool PuppetBrings => PuppetHere && !PuppetStopped && PuppetEnd == "road" && Tally("home.road.") < RoadTrips;
        /// <summary>A crack does not move because somebody put a jar next to it, so only the cave itself counts here.</summary>
        public Vec2 CrackAt
        {
            get
            {
                WildMap m = Map(Place.Cave);
                foreach (int side in new[] { 1, -1 })
                {
                    Vec2 p = m.Points["wall"] + new Vec2(0.9f * side, 0);
                    if (p.X > 0.6f && p.X < Floor0.X - 0.6f && m.Solid.TrueForAll(c => Vec2.Distance(c.Position, p) >= c.Radius + 0.32f)) return p;
                }
                return m.Points["wall"];
            }
        }
        public Vec2 PuppetAt
        {
            get
            {
                if (PuppetStopped) return Beside(Map(Place.Cave).Points["seat"], 0.9f);
                List<HomePiece> all = HomePieces;
                return all.Count == 0 || CanAskPuppet ? CrackAt : Beside(all[new StableRandom(Seed, "home", "puppet." + Day).Next(all.Count)].At, 0.8f);
            }
        }

        /// <summary>What has changed since the door was last shut: "moved", "cups", "steps", "tidied", or null. The thing concerned, if there is one, comes with it.</summary>
        public string HomeNews { get; private set; }
        public string HomeNewsAbout { get; private set; }

        void ComeHome()
        {
            HomeNews = HomeNewsAbout = null;
            if (Home == null) return;
            int left = Tally("home.left.");
            bool away = Heard.Contains("home.left." + left) && Day > left;
            if (!away) return;
            if (PuppetFooled && !PuppetStopped) { if (Tidy(true) is string set) { HomeNews = "tidied"; HomeNewsAbout = set; } return; }
            if (PuppetMet || HomeTraces >= 3 || HomePieces.Count < Home.TracesFrom) return;
            int n = HomeTraces + 1;
            SetTally("home.traces.", n);
            if (n == 1) HomeNewsAbout = Tidy(false);
            HomeNews = n == 1 && HomeNewsAbout != null ? "moved" : n == 3 ? "steps" : "cups";
            Emit(EventKind.HomeStirred, PlayerPos, n);
        }

        /// <summary>One thing is set where it is less in the way of the others. Returns which, or null.</summary>
        string Tidy(bool onlyIfNeeded)
        {
            var r = new StableRandom(Seed, "home", "tidy." + Day);
            List<HomeLink> now = HomeLinks();
            HomePiece it = now.Find(l => !l.Feeds)?.To;
            if (it == null)
            {
                List<HomePiece> loose = HomePieces.FindAll(p => !p.Def.IsBed);
                if (onlyIfNeeded || loose.Count == 0) return null;
                it = loose[r.Next(loose.Count)];
            }
            int Worth(List<HomeLink> links) { int n = 0; foreach (HomeLink l in links) n += l.Feeds ? 1 : -3; return n; }
            int had = Worth(now), best = int.MinValue;
            Vec2 where = it.At;
            for (int i = 0; i < 80; i++)
            {
                double a = r.Next(360) * Math.PI / 180;
                Vec2 at = Whole(it.At + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * (0.7f + r.Next(230) / 100f));
                if (!HasRoom(it.Def, at) || Vec2.Distance(at, PlayerPos) < 1) continue;
                var then = new List<HomePiece>(HomePieces.FindAll(p => p != it)) { new HomePiece { Def = it.Def, At = at, Element = it.Element } };
                int worth = Worth(LinksOf(then));
                if (worth <= best || onlyIfNeeded && worth <= had || !LeavesWays(it.Def, at)) continue;
                best = worth;
                where = at;
            }
            if (best == int.MinValue || !onlyIfNeeded && best < had) return null;
            Put(it.Def.Id, where);
            return it.Def.Id;
        }

        // ---- hiding, and looking on ----

        public HomeWatch HomeWatch { get; private set; }
        public bool CanWatchHome => AtHome && Free && CanWalk && HomeHeld == null && !PuppetMet && HomeTraces >= 2 && GuestToday == null && !DoneToday("watched") && HomePieces.Count > 0;
        public bool PuppetInReach => HomeWatch != null && HomeWatch.Step == WatchStep.Slow && Vec2.Distance(PlayerPos, HomeWatch.Position) <= WildReach;
        /// <summary>It gets used to a sound it has heard before.</summary>
        int WatchGrace => Tally("home.heard.") >= 2 ? Home.GraceMoreMs : Home.GraceMs;

        public void WatchHome()
        {
            if (!CanWatchHome) return;
            DoToday("watched");
            PlayerPos = Resolve(CornerAt + (Floor0 * 0.5f - CornerAt).NormalizedOr(new Vec2(1, 0)) * 0.4f, Tuning.PlayerRadius);
            var w = new HomeWatch { Position = CrackAt };
            var r = new StableRandom(Seed, "home", "watch." + Day);
            var pieces = HomePieces.FindAll(p => p.Def.Id != HomeDef.Table);
            for (int i = 0; i < 3 && pieces.Count > 0; i++) { HomePiece p = pieces[r.Next(pieces.Count)]; pieces.Remove(p); w.Stops.Add(Beside(p.At, 0.75f)); w.Things.Add(p.Def.Id); }
            HomePiece table = PieceAt(HomeDef.Table);
            w.Stops.Add(Beside(table?.At ?? Map(Place.Cave).Points["seat"], 0.75f));
            w.Things.Add(table != null ? HomeDef.Table : "seat");
            w.StepMs = TimeMs;
            HomeWatch = w;
            Emit(EventKind.HomeWatched, w.Position);
        }
        public void StopWatching() => HomeWatch = null;

        void TickHome()
        {
            if (!AtHome || HomeWatch == null) return;
            HomeWatch w = HomeWatch;
            long since = TimeMs - w.StepMs;
            void To(WatchStep s) { w.Step = s; w.StepMs = TimeMs; w.movedMs = 0; if (s != WatchStep.Walk) Emit(EventKind.HomeKept, w.Position, w.Stop, s.ToString().ToLowerInvariant()); }
            switch (w.Step)
            {
                case WatchStep.Walk:
                    Vec2 goal = w.Stops[w.Stop], facing = w.Facing;
                    float step = Home.PuppetSpeed * TickMs / 1000f;
                    if (Vec2.Distance(w.Position, goal) <= step * 2 || since > 9000) { w.Position = goal; w.Facing = w.Things[w.Stop] == "seat" ? new Vec2(0, 1) : ((PieceAt(w.Things[w.Stop])?.At ?? goal) - goal).NormalizedOr(w.Facing); To(w.Last ? WatchStep.Slow : WatchStep.Work); }
                    else { w.Position = StepTowards(w.Position, goal, step, 0.25f, ref facing); w.Facing = facing; }
                    break;
                case WatchStep.Work when since >= Home.WorkMs: To(WatchStep.Hush); break;
                case WatchStep.Slow when since >= Home.LastWorkMs: // nobody was near enough, and it goes back in
                    Emit(EventKind.HomeHeard, w.Position, 0, "late");
                    HomeWatch = null;
                    break;
                case WatchStep.Hush when since >= Home.HushMs: To(WatchStep.Listen); break;
                case WatchStep.Listen:
                    if (PlayerMoving) w.movedMs += TickMs;
                    if (w.movedMs > WatchGrace)
                    {
                        SetTally("home.heard.", Tally("home.heard.") + 1);
                        Emit(EventKind.HomeHeard, w.Position, 0, "heard");
                        HomeWatch = null;
                    }
                    else if (since >= Home.ListenMs) { w.Stop++; To(WatchStep.Walk); }
                    break;
            }
        }

        /// <summary>Its key is turned for the first time in a long while.</summary>
        public void MeetPuppet()
        {
            if (!PuppetInReach) return;
            HomeWatch = null;
            Heard.Add("home.puppet.met");
            Heard.Add("home.puppet.master"); // whoever turns the key is the one who always did, until told otherwise
            WindPuppet();
        }
        public void WindPuppet()
        {
            if (!PuppetMet) return;
            SetTally("home.wound.", Day + 1);
            Emit(EventKind.HomeWound, PlayerPos);
        }
        public void WindDaily() { if (PuppetHere && !DoneToday("wound")) WindPuppet(); }
        public void TellPuppet() { if (PuppetFooled) SetTally("home.puppet.truth.", Day + 1); }
        /// <summary>It stays because it wants to, or goes to see what there is.</summary>
        public void AskPuppet(string how)
        {
            if (!CanAskPuppet || Array.IndexOf(PuppetEnds, how) < 0) return;
            SetTally("home.puppet." + how + ".", Day + 1);
            WindPuppet();
            Gain(how == "stay" ? Home.StayItem : Home.RoadItem, "given_home", null);
        }
        /// <summary>Returns the number of the trip it comes back from.</summary>
        public int TakeFromRoad()
        {
            if (!PuppetBrings) return 0;
            SetTally("home.road.", RoadTrips);
            WindPuppet();
            Gain(Alchemy.Herbs[RoadTrips % Alchemy.Herbs.Count].Id, "given_home", null);
            return RoadTrips;
        }
        public void RehearsePuppet(string how) { Heard.Add("home.puppet.met"); Heard.Add("home.puppet.master"); SetTally("home.wound.", Day + 1); if (how == "master") return; SetTally("home.puppet.truth.", Day + 1); if (how != "truth") SetTally("home.puppet." + how + ".", Day + 1); }
        public void RehearseTraces(int n) => SetTally("home.traces.", n);

        void ReachForHome(Action<string, Vec2> reach)
        {
            if (!AtHome || Home == null) return;
            reach(HomeCorner, CornerAt);
            foreach (HomePiece p in HomePieces) reach("home." + p.Def.Id, p.At);
            if (GuestToday != null) reach(HomeGuest, GuestAt);
            if (PuppetHere) reach(HomePuppet, PuppetAt);
            if (!PuppetMet && HomeTraces >= 3) reach(HomeTrace, CrackAt);
        }
    }
}
