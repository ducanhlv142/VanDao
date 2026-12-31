using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VanDao.Core
{
    /// <summary>Something solid that stands in the plain, and the picture of it.</summary>
    public sealed class PlainBody
    {
        public Vec2 Offset; public float Radius; public string Prop;
        /// <summary>Only on dry land, only where the tide comes, or null for anywhere.</summary>
        public bool? Dry;
    }

    /// <summary>A place with a name. It is somewhere else in every world, and what stands around it stays the same.</summary>
    public sealed class LandmarkDef
    {
        public string Id;
        /// <summary>Nothing grows this close, and no beast lairs near it.</summary>
        public float Clear;
        /// <summary>How high it lies where there is a tide, or null for whatever the ground does there. The band says how far from the lower edge it may be, 0 to 1.</summary>
        public float? Rise;
        public float From, To = 1;
        public readonly List<PlainBody> Bodies = new List<PlainBody>();
    }

    /// <summary>A wide land: many screens across, walked freely, drawn anew for each world, with places in it that people know by name.</summary>
    public abstract class LandDef
    {
        public abstract Place Place { get; }
        /// <summary>The landmark people live at, where somebody coming in finds them soon and where whoever fell wakes up.</summary>
        public abstract string Hub { get; }
        /// <summary>Where the first way in comes from.</summary>
        public abstract Place EntryFrom { get; }
        public string Key => Place.ToString().ToLowerInvariant();
        public float Width, Height, Stride, Sight, FindAt, LeashGap, LeashHome;
        public Vec2 Entry;
        public int Scatter, Nooks, LairDays, DownDays, DownCoins;
        public readonly List<LandmarkDef> Landmarks = new List<LandmarkDef>();
        public readonly List<PlainBody> Wood = new List<PlainBody>();
        public readonly List<string> Lairs = new List<string>();
        public readonly List<VillagerDef> People = new List<VillagerDef>();
        /// <summary>Which landmark each of them lives at. Whoever is not in here wanders.</summary>
        public readonly Dictionary<string, string> Homes = new Dictionary<string, string>();
        public LandmarkDef Landmark(string id) => Landmarks.Find(l => l.Id == id);
        public string Who(string trade) => People.Find(v => v.Trade == trade).Id;

        protected static Vec2 At(JsonObject p, float w, float h) { var v = new Vec2(p.Float("x", 0.3f, w - 0.3f), p.Float("y", 0.3f, h - 0.3f)); p.Done(); return v; }

        /// <summary>Unity's runtime sums with more digits than the tests do, so a distance that fits exactly needs a hair of room.</summary>
        const float Hair = 0.001f;

        /// <summary>What every wide land has, whatever else is true of it.</summary>
        protected void ReadLand(JsonObject o, CombatTuning tuning, Func<JsonObject, VillagerDef> person, string[] places, string[] trades)
        {
            Width = o.Float("width", 24, 200); Height = o.Float("height", 16, 200); Scatter = o.Int("scatter", 0, 200); Nooks = o.Int("nooks", 0, 30);
            Entry = At(o.Object("entry"), Width, Height);
            foreach (object raw in o.List("landmarks"))
            {
                var p = new JsonObject(raw, o.Where + ".landmarks[" + Landmarks.Count + "]");
                var l = new LandmarkDef { Id = p.String("id"), Clear = p.Float("clear", 1, 12) };
                if (Landmark(l.Id) != null) throw new DataException(p.Where + ".id: duplicate " + l.Id);
                if (p.Has("rise")) l.Rise = p.Float("rise", 0, 2);
                if (p.Has("from")) l.From = p.Float("from", 0, 1);
                if (p.Has("to")) l.To = p.Float("to", 0, 1);
                if (l.To <= l.From) throw new DataException(p.Where + ".to: leaves no room");
                foreach (object b in p.List("bodies"))
                {
                    var q = new JsonObject(b, p.Where + ".bodies[" + l.Bodies.Count + "]");
                    var body = new PlainBody { Offset = new Vec2(q.Float("x", -10, 10), q.Float("y", -10, 10)), Radius = q.Float("radius", 0.2f, 4), Prop = q.String("prop") };
                    if (body.Offset.Length < body.Radius + tuning.PlayerRadius + 0.2f - Hair || body.Offset.Length > l.Clear + Hair) throw new DataException(q.Where + ": nobody could stand where the place is");
                    q.Done();
                    l.Bodies.Add(body);
                }
                p.Done();
                Landmarks.Add(l);
            }
            foreach (string id in places) if (Landmark(id) == null) throw new DataException(o.Where + ".landmarks: no " + id);
            foreach (object raw in o.List("wood"))
            {
                var p = new JsonObject(raw, o.Where + ".wood[" + Wood.Count + "]");
                var w = new PlainBody { Prop = p.String("prop"), Radius = p.Float("radius", 0.2f, 3) };
                if (p.Has("dry")) w.Dry = p.Bool("dry");
                Wood.Add(w);
                p.Done();
            }
            if (Wood.Count == 0) throw new DataException(o.Where + ".wood: nothing grows here");
            foreach (object raw in o.List("lairs")) Lairs.Add(raw as string ?? throw new DataException(o.Where + ".lairs: must hold text"));
            foreach (object raw in o.List("people"))
            {
                var p = new JsonObject(raw, o.Where + ".people[" + People.Count + "]");
                string home = p.StringOrNull("home");
                if (home != null && Landmark(home) == null) throw new DataException(p.Where + ".home: no place " + home);
                VillagerDef v = person(p.Object("person"));
                p.Done();
                People.Add(v);
                if (home != null) Homes[v.Id] = home;
            }
            foreach (string trade in trades) if (!People.Exists(v => v.Trade == trade)) throw new DataException(o.Where + ".people: nobody is the " + trade);
        }

        protected static int N(JsonObject n, string key, int min = 0) => n.Int(key, min, 100000);
        protected void ReadPace(JsonObject n)
        {
            Stride = n.Float("stride", 1, 3); Sight = n.Float("sight", 1, 40); FindAt = n.Float("findAt", 1, 20); LeashGap = n.Float("leashGap", 2, 60); LeashHome = n.Float("leashHome", 5, 100);
            LairDays = N(n, "lairDays", 1); DownDays = N(n, "downDays", 1); DownCoins = N(n, "downCoins");
        }
    }

    /// <summary>The fields outside the dike.</summary>
    public sealed class PlainDef : LandDef
    {
        public const string Market = "market", Sluice = "sluice";
        public override Place Place => Place.Plain;
        public override string Hub => Market;
        public override Place EntryFrom => Place.Landing;
        public Vec2 LandingGate;
        public int InnCoins, BadInnCoins, DrumCoins, KilnCoins, ReportCoins, KilnDays, PeddlerDays, NewsCoins, LotusDensity, LotusDays, StockDays;

        public static PlainDef Parse(JsonObject o, CombatTuning tuning, Func<JsonObject, VillagerDef> person)
        {
            var d = new PlainDef();
            d.LandingGate = At(o.Object("landingGate"), tuning.Width, tuning.WaterEdgeY);
            d.ReadLand(o, tuning, person, new[] { Market, Sluice, "roof", "graves", "well", "banyan", "kiln", "tower", "lotus" }, new[] { "dikekeeper", "noodle", "thatcher", "drummer", "peddler", "carter" });
            JsonObject n = o.Object("numbers");
            d.ReadPace(n);
            d.InnCoins = N(n, "innCoins"); d.BadInnCoins = N(n, "badInnCoins"); d.DrumCoins = N(n, "drumCoins"); d.KilnCoins = N(n, "kilnCoins"); d.ReportCoins = N(n, "reportCoins");
            d.KilnDays = N(n, "kilnDays", 1); d.PeddlerDays = N(n, "peddlerDays", 1); d.NewsCoins = N(n, "newsCoins"); d.LotusDensity = N(n, "lotusDensity", 1); d.LotusDays = N(n, "lotusDays", 1); d.StockDays = N(n, "stockDays", 1);
            n.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>One wide land in one world. The same seed always draws the same land.</summary>
    public sealed class PlainMap
    {
        /// <summary>Gates, landmarks, hollows and everything solid, in the same shape as any other wild place.</summary>
        public readonly WildMap Ground = new WildMap();
        /// <summary>The picture of each solid thing, in the same order.</summary>
        public readonly List<string> Props = new List<string>();
        public readonly List<(Vec2 at, string foe)> Lairs = new List<(Vec2, string)>();
        public readonly List<Vec2[]> Roads = new List<Vec2[]>();
        /// <summary>How high the ground lies, where there is a tide. Null where there is none.</summary>
        public TideGround Tide { get; private set; }
        /// <summary>Where there is ground at all, in the land that hangs in the air. Null where there is ground everywhere.</summary>
        public SkyGround Sky { get; private set; }

        const float Apart = 14, Edge = 3.4f;

        public static PlainMap Draw(string seed, LandDef def, CombatTuning tuning)
        {
            var floor = new Vec2(def.Width, def.Height);
            for (int attempt = 0; ; attempt++)
            {
                var r = new StableRandom(seed, def.Key, attempt.ToString(CultureInfo.InvariantCulture));
                float slack = (float)Math.Pow(0.97, attempt); // whatever is asked for, it ends
                var m = new PlainMap();
                WildMap g = m.Ground;
                g.Attempts = attempt;
                Vec2 Any(float edge) => new Vec2(edge + r.Cm(floor.X - edge * 2), edge + r.Cm(floor.Y - edge * 2));

                g.Gates[def.EntryFrom] = def.Entry;
                if (def.Place == Place.Plain) g.Gates[Place.Slope] = new Vec2(floor.X - 0.8f, Edge + 2 + r.Cm((float)(floor.Y - Edge * 2) - 4));
                bool whole = true;
                foreach (LandmarkDef l in def.Landmarks)
                {
                    bool put = false;
                    for (int i = 0; i < 300 && !put; i++)
                    {
                        Vec2 at = Any(Math.Max(Edge, l.Clear));
                        // The people live where somebody coming in finds them, not at the other end of the world.
                        if (at.Y < def.Height * l.From || at.Y > def.Height * l.To) continue;
                        if (l.Id == def.Hub && (Vec2.Distance(at, def.Entry) < 12 || Vec2.Distance(at, def.Entry) > 24)) continue;
                        put = true;
                        foreach (Vec2 p in g.Points.Values) put &= Vec2.Distance(p, at) >= Apart * slack;
                        foreach (Vec2 p in g.Gates.Values) put &= Vec2.Distance(p, at) >= (l.Clear + 2.5f) * slack;
                        if (put) g.Points[l.Id] = at;
                    }
                    whole &= put;
                }
                if (!whole) continue;
                foreach (LandmarkDef l in def.Landmarks)
                    foreach (PlainBody b in l.Bodies) { g.Solid.Add(new Column { Position = g.Points[l.Id] + b.Offset, Radius = b.Radius }); m.Props.Add(b.Prop); }
                m.LayRoads(r);
                if (def is MountDef rock) m.LayWalls(r, rock);
                var shore = def as CoastDef;

                bool Free(Vec2 at, float room)
                {
                    foreach (LandmarkDef l in def.Landmarks) if (Vec2.Distance(at, g.Points[l.Id]) < l.Clear + room) return false;
                    foreach (Vec2 p in g.Gates.Values) if (Vec2.Distance(at, p) < 2 + room) return false;
                    return true;
                }
                // Beasts keep away from people and from each other, and what is hidden is hidden off the roads.
                var lairs = new List<string>(def.Lairs);
                if (lairs.Count > 0) lairs.Add(def.Lairs[r.Next(def.Lairs.Count)]);
                foreach (string foe in lairs)
                {
                    bool put = false;
                    for (int i = 0; i < 300 && !put; i++)
                    {
                        Vec2 at = Any(Edge);
                        if (!Free(at, 4.5f * slack) || m.Lairs.Exists(x => Vec2.Distance(x.at, at) < 18 * slack) || m.FromRoad(at) < 3.2f * slack || def.Place == Place.Mount && m.NearSolid(at, 2.2f) || shore != null && at.Y > shore.Height * shore.LairTop) continue;
                        m.Lairs.Add((at, foe));
                        put = true;
                    }
                    whole &= put;
                }
                for (int n = 0; n < def.Nooks; n++)
                {
                    bool put = false;
                    for (int i = 0; i < 300 && !put; i++)
                    {
                        Vec2 at = Any(1.6f);
                        if (!Free(at, 1.2f) || g.Nooks.Exists(x => Vec2.Distance(x, at) < 8 * slack) || m.Lairs.Exists(x => Vec2.Distance(x.at, at) < 2) || m.FromRoad(at) < 2.4f * slack || def.Place == Place.Mount && m.NearSolid(at, 0.8f)) continue;
                        g.Nooks.Add(at);
                        put = true;
                    }
                    whole &= put;
                }
                if (!whole) continue;
                if (shore != null) m.Tide = new TideGround(r, shore, m);
                if (def is SkyDef air) m.Sky = new SkyGround(r, air, m);
                for (int i = 0, tries = 0; i < def.Scatter && tries < def.Scatter * 12; tries++)
                {
                    PlainBody w = def.Wood[r.Next(def.Wood.Count)];
                    Vec2 at = Any(1);
                    if (w.Dry is bool dry && m.Tide != null && m.Tide.HeightAt(at) >= 1 != dry) continue;
                    if (m.Sky != null && m.Sky.Edge(at) > -w.Radius - 0.35f) continue;
                    if (m.Sky == null && m.FromRoad(at) < w.Radius + 0.9f || !Free(at, m.Sky != null ? -0.6f : w.Radius) || m.Lairs.Exists(x => Vec2.Distance(x.at, at) < w.Radius + 2.2f) || g.Nooks.Exists(x => Vec2.Distance(x, at) < w.Radius + 0.75f) || g.Solid.Exists(x => Vec2.Distance(x.Position, at) < w.Radius + x.Radius + 0.9f)) continue;
                    g.Solid.Add(new Column { Position = at, Radius = w.Radius });
                    m.Props.Add(w.Prop);
                    i++;
                }
                var all = new List<Vec2>(g.Gates.Values);
                all.AddRange(g.Points.Values);
                all.AddRange(g.Nooks);
                foreach (var l in m.Lairs) all.Add(l.at);
                if (g.AllReached(all, floor, tuning.PlayerRadius)) return m;
            }
        }

        bool NearSolid(Vec2 at, float room) => Ground.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + room);

        /// <summary>The mountain goes up in steps: each wall of rock runs from edge to edge, and only opens where a road goes through it.</summary>
        void LayWalls(StableRandom r, MountDef def)
        {
            foreach (float at in def.Walls)
            {
                double turn = r.Next(628) / 100.0;
                for (float x = def.WallApart * 0.3f; x < def.Width; x = (float)(x + def.WallApart))
                {
                    var p = new Vec2(x, (float)(Math.Round(((double)def.Height * at + def.WallWave * Math.Sin(x * 0.17 + turn) + def.WallWave * 0.5 * Math.Sin(x * 0.41 + turn * 2)) * 100) / 100)); // to the hundredth, so both runtimes lay the same stones
                    if (FromRoad(p) < def.WallGap || def.Landmarks.Exists(l => Vec2.Distance(Ground.Points[l.Id], p) < l.Clear)) continue;
                    Ground.Solid.Add(new Column { Position = p, Radius = def.WallRadius });
                    Props.Add("mount_cliff");
                }
            }
        }

        /// <summary>The shortest set of roads that joins every gate and landmark, and then a few short cuts, so there is usually another way back.</summary>
        void LayRoads(StableRandom r)
        {
            var ends = new List<Vec2>(Ground.Gates.Values);
            ends.AddRange(Ground.Points.Values);
            var joined = new HashSet<(int, int)>();
            void Join(int a, int b)
            {
                joined.Add((Math.Min(a, b), Math.Max(a, b)));
                Vec2 from = ends[a], to = ends[b], side = (to - from).NormalizedOr(new Vec2(1, 0));
                side = new Vec2(-side.Y, side.X);
                float bend = (float)((r.Next(301) - 150) / 100f);
                Roads.Add(new[] { from, from + (to - from) * 0.35f + side * bend, from + (to - from) * 0.7f + side * (bend * 0.6f), to });
            }
            var tree = new List<int> { 0 };
            while (tree.Count < ends.Count)
            {
                int a = -1, b = -1;
                foreach (int i in tree)
                    for (int j = 0; j < ends.Count; j++)
                        if (!tree.Contains(j) && (a < 0 || Vec2.Distance(ends[i], ends[j]) < Vec2.Distance(ends[a], ends[b]))) { a = i; b = j; }
                Join(a, b);
                tree.Add(b);
            }
            for (int more = 0; more < 3; more++)
            {
                int a = -1, b = -1;
                for (int i = 0; i < ends.Count; i++)
                    for (int j = i + 1; j < ends.Count; j++)
                        if (!joined.Contains((i, j)) && (a < 0 || Vec2.Distance(ends[i], ends[j]) < Vec2.Distance(ends[a], ends[b]))) { a = i; b = j; }
                if (a >= 0) Join(a, b);
            }
        }

        List<Vec2[]> spurs;
        int spursFor;
        /// <summary>A gate that was opened after the roads were laid gets a track to the nearest of them, round whatever grows there. It moves nothing.</summary>
        public List<Vec2[]> Spurs(Vec2 floor)
        {
            if (spurs != null && spursFor == Ground.Gates.Count) return spurs;
            spurs = new List<Vec2[]>();
            spursFor = Ground.Gates.Count;
            WayFinder ways = null;
            foreach (Vec2 gate in Ground.Gates.Values)
            {
                Vec2 best = gate; float near = float.MaxValue;
                foreach (Vec2[] road in Roads)
                    for (int i = 1; i < road.Length; i++)
                    {
                        Vec2 a = road[i - 1], along = road[i] - a;
                        float k = Math.Max(0, Math.Min(1, ((gate.X - a.X) * along.X + (gate.Y - a.Y) * along.Y) / Math.Max(0.0001f, along.X * along.X + along.Y * along.Y))), d = Vec2.Distance(gate, a + along * k);
                        if (d < near) { near = d; best = a + along * k; }
                    }
                if (near < 0.01f || near == float.MaxValue) continue;
                ways ??= Ways(0.6f, floor);
                var track = new List<Vec2> { gate };
                track.AddRange(ways.Find(gate, best));
                if (track.Count == 1) track.Add(best);
                spurs.Add(track.ToArray());
            }
            return spurs;
        }

        readonly Dictionary<(float, int), WayFinder> waysOf = new Dictionary<(float, int), WayFinder>();
        /// <summary>The way on foot for somebody this wide. Kept, because looking at the whole land takes long.</summary>
        public WayFinder Ways(float radius, Vec2 floor)
        {
            var key = (radius, Ground.Solid.Count);
            return waysOf.TryGetValue(key, out WayFinder ways) ? ways : waysOf[key] = new WayFinder(Ground, floor, radius);
        }

        /// <summary>The shortest way from one gate or landmark to another without leaving the roads, bend by bend.</summary>
        public List<Vec2> ByRoad(Vec2 from, Vec2 to, Vec2 floor)
        {
            bool Same(Vec2 a, Vec2 b) => Vec2.Distance(a, b) < 0.01f;
            var pieces = new List<(Vec2 a, Vec2 b)>();
            foreach (Vec2[] road in Roads) for (int i = 1; i < road.Length; i++) pieces.Add((road[i - 1], road[i]));
            foreach (Vec2[] spur in Spurs(floor))
            {
                Vec2 end = spur[spur.Length - 1];
                int on = 0;
                for (int i = 1; i < pieces.Count; i++) if (Geometry.DistancePointSegment(end, pieces[i].a, pieces[i].b) < Geometry.DistancePointSegment(end, pieces[on].a, pieces[on].b)) on = i;
                (Vec2 a, Vec2 b) = pieces[on];
                pieces[on] = (a, end);
                pieces.Add((end, b));
                for (int i = 1; i < spur.Length; i++) pieces.Add((spur[i - 1], spur[i]));
            }
            var reached = new List<(Vec2 at, float far, int before)> { (from, 0, -1) };
            while (true)
            {
                Vec2 next = from; int start = -1; float far = float.MaxValue;
                for (int i = 0; i < reached.Count; i++)
                    foreach ((Vec2 a, Vec2 b) in pieces)
                    {
                        float sum = reached[i].far + Vec2.Distance(a, b);
                        if (sum >= far) continue;
                        Vec2 other;
                        if (Same(a, reached[i].at)) other = b; else if (Same(b, reached[i].at)) other = a; else continue;
                        if (reached.Exists(x => Same(x.at, other))) continue;
                        far = sum; next = other; start = i;
                    }
                if (start < 0) return new List<Vec2> { from, to };
                reached.Add((next, far, start));
                if (!Same(next, to)) continue;
                var way = new List<Vec2> { to };
                for (int i = start; i > 0; i = reached[i].before) way.Insert(0, reached[i].at);
                way.Insert(0, from);
                return way;
            }
        }

        public float FromRoad(Vec2 at)
        {
            float best = float.MaxValue;
            foreach (Vec2[] road in Roads) for (int i = 1; i < road.Length; i++) best = Math.Min(best, Geometry.DistancePointSegment(at, road[i - 1], road[i]));
            return best;
        }
    }

    /// <summary>What has become of one wide land in one world: how much of it is known, and which lairs are empty.</summary>
    public sealed class LandState
    {
        public readonly LandDef Def;
        internal PlainMap Map;
        bool[] explored;
        public int Known { get; private set; }
        internal readonly SortedDictionary<int, int> LairDays = new SortedDictionary<int, int>();
        public int Columns => (int)Math.Ceiling(Def.Width / World.ExploreCell);
        public int Rows => (int)Math.Ceiling(Def.Height / World.ExploreCell);
        public LandState(LandDef def) { Def = def; }
        public bool Explored(int column, int row) => explored != null && column >= 0 && row >= 0 && column < Columns && row < Rows && explored[row * Columns + column];

        internal string WriteExplored()
        {
            if (explored == null) return "";
            var s = new StringBuilder();
            for (int i = 0; i < explored.Length; i += 4)
            {
                int n = 0;
                for (int k = 0; k < 4; k++) if (i + k < explored.Length && explored[i + k]) n |= 1 << k;
                s.Append("0123456789abcdef"[n]);
            }
            return s.ToString();
        }

        internal void ReadExplored(string s, string where)
        {
            explored = null;
            Known = 0;
            if (s == "") return;
            int cells = Columns * Rows;
            if (s.Length != (cells + 3) / 4) throw new DataException(where + ": is the map of another land");
            explored = new bool[cells];
            for (int i = 0; i < s.Length; i++)
            {
                int n = "0123456789abcdef".IndexOf(s[i]);
                if (n < 0) throw new DataException(where + ": unknown sign " + s[i]);
                for (int k = 0; k < 4; k++)
                    if ((n >> k & 1) != 0) { if (i * 4 + k >= cells) throw new DataException(where + ": reaches past the edge"); explored[i * 4 + k] = true; Known++; }
            }
        }

        internal void Explore(Vec2 at, float far)
        {
            explored ??= new bool[Columns * Rows];
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                {
                    int i = y * Columns + x;
                    if (explored[i] || Vec2.Distance(new Vec2((x + 0.5f) * World.ExploreCell, (y + 0.5f) * World.ExploreCell), at) > far) continue;
                    explored[i] = true;
                    Known++;
                }
        }
    }

    /// <summary>What the player has walked through, what lives out there, who lives there, and one long question about a night thirty-one years ago.</summary>
    public sealed partial class World
    {
        public const string SluiceKey = "charm.sluice", BoatKnot = "ring.knot", PaperKite = "charm.kite";
        public const float ExploreCell = 2;
        /// <summary>The three who could be the one nobody counted.</summary>
        public static readonly string[] Suspects = { "noodle", "thatcher", "drummer" };
        /// <summary>What each clue place can tell, and whose habit that is. Every one of the three has two of the three habits.</summary>
        public static readonly string[] CluePlaces = { "roof", "well", "graves" };

        public PlainDef Plain => Wilds?.Plain;
        public bool AtPlain => Place == Place.Plain;
        /// <summary>In one of the wide lands.</summary>
        public bool InLand => Place >= Place.Plain;
        LandState plainState, coastState, townState, skyState, mountState, netherState, shownLand;
        /// <summary>The wide land the player is in, or was in last. This is what the map shows.</summary>
        public LandState Land => InLand ? StateOf(Place) : shownLand ?? StateOf(Place.Plain);
        internal LandState StateOf(Place p) => p == Place.Coast ? coastState ??= new LandState(Coast) : p == Place.Town ? townState ??= new LandState(Town) : p == Place.Sky ? skyState ??= new LandState(Sky) : p == Place.Mount ? mountState ??= new LandState(Mount) : p == Place.Nether ? netherState ??= new LandState(Nether) : plainState ??= new LandState(Plain);
        internal LandDef LandOf(string person) => Plain == null ? null : IsFellow(person) ? StateOf(FellowLand(person) ?? Place.Plain).Def : PupilOf(person) is Pupil pupil ? pupil.State == PupilState.Stuck ? StateOf(pupil.ErrandTo).Def : Mount : Mount.People.Exists(v => v.Id == person) ? Mount : Nether.People.Exists(v => v.Id == person) ? Nether : IsLate(person) ? Plain : Plain.People.Exists(v => v.Id == person) || IsFeudFolk(person) || IsBorrower(person) || IsTeaFolk(person) || IsKeeper(person) || IsPillowSeller(person) || IsSoilBearer(person) || IsTeller(person) || IsDresser(person) ? Plain : IsStonecutter(person) ? StateOf(StonecutterLand ?? Place.Plain).Def : IsAngler(person) || IsNamesake(person) || Coast.People.Exists(v => v.Id == person) ? Coast : Town.People.Exists(v => v.Id == person) ? Town : Sky.People.Exists(v => v.Id == person) ? Sky : Veins.Rival(person) is RivalDef r ? StateOf(r.Land).Def : null;

        public PlainMap MapOf(LandState land)
        {
            if (land.Map != null) return land.Map;
            land.Map = PlainMap.Draw(Seed, land.Def, Tuning);
            if (land.Def.Place != Place.Plain) return land.Map;
            // The way down to the sea was opened later. Drawn apart, so nothing else in an older world moves.
            var taken = new List<Vec2>();
            foreach (var l in land.Map.Lairs) taken.Add(l.at);
            land.Map.Ground.OpenGate(Seed, Place.Plain, Place.Coast, taken, Tuning, new Vec2(Plain.Width * 0.2f, 0.7f), new Vec2(Plain.Width * 0.7f, 1.7f), new Vec2(Plain.Width, Plain.Height));
            // The road up to the town later still.
            land.Map.Ground.OpenGate(Seed, Place.Plain, Place.Town, taken, Tuning, new Vec2(Plain.Width * 0.3f, Plain.Height - 2.4f), new Vec2(Plain.Width * 0.6f, 1.7f), new Vec2(Plain.Width, Plain.Height));
            return land.Map;
        }
        public PlainMap PlainLand => MapOf(StateOf(Place.Plain));
        public PlainMap LandMap => MapOf(Land);
        /// <summary>How far the ground goes here.</summary>
        public Vec2 Floor => InLand ? new Vec2(Land.Def.Width, Land.Def.Height) : new Vec2(AtLanding && Opening != null ? Opening.Dock.Width : Tuning.Width, Tuning.WaterEdgeY);

        public int ExploreColumns => Land.Columns;
        public int ExploreRows => Land.Rows;
        /// <summary>Goes up whenever more of the land is known, so a map only has to be painted again then.</summary>
        public int ExploreCount => Land.Known;
        int exploredFrom = -1;
        /// <summary>The day each lair here was last emptied.</summary>
        internal SortedDictionary<int, int> LairDays => Land.LairDays;
        public int KilnDay { get; internal set; } = -1;
        int lair = -1;

        public bool Explored(Vec2 at) => Land.Explored((int)(at.X / ExploreCell), (int)(at.Y / ExploreCell));
        public bool HasSeen(string landmark) => Heard.Contains("seen." + landmark);
        /// <summary>Somebody said where it is, and the player has not been there.</summary>
        public bool HasHeardOf(string landmark) => !HasSeen(landmark) && Heard.Contains("told." + landmark);
        /// <summary>Somebody has marked the lairs on the map that is shown.</summary>
        public bool KnowsLairs => Heard.Contains(Land.Def.Place == Place.Plain ? "lairs_told" : "lairs_told." + Land.Def.Key);
        public bool KnowsPlain => plainState != null && plainState.Known > 0;
        public bool KnowsLand => Land.Known > 0;

        /// <summary>For automatic runs and previews: as if the player had walked past here.</summary>
        public void RehearseExplore(Vec2 at) => Land.Explore(at, Land.Def.Sight);

        // ---- who is where ----

        /// <summary>The one of the three who was on the boat.</summary>
        public string Stranger => Plain.Who(Suspects[Fate("stranger", 3)]);
        public bool HasGone(string id) => Heard.Contains("gone." + id) && !IsHeir(id);

        /// <summary>The one with the carrying pole is at another landmark every few days, never at the market or with the old man.</summary>
        public string PeddlerAt
        {
            get
            {
                var free = Plain.Landmarks.FindAll(l => l.Id != PlainDef.Market && l.Id != PlainDef.Sluice);
                return free[Fate("peddler." + Day / Plain.PeddlerDays, free.Count)].Id;
            }
        }

        Vec2 LandSpotOf(VillagerDef v) => IsFellow(v.Id) ? FellowSpot(v.Id) : PupilOf(v.Id) is Pupil pupil ? pupil.Position : IsLate(v.Id) ? LateSpot : v.Trade == NetherDef.Rower ? Nether.Entry + RowerStands : IsCarter(v.Id) ? CarterAt : IsFeudFolk(v.Id) ? FeudCamp(v.Trade) + CampSpot : IsTeaFolk(v.Id) ? TeaSpotOf(v.Id) : IsKeeper(v.Id) ? KeeperSpot : IsPillowSeller(v.Id) ? PillowsAt : IsSoilBearer(v.Id) ? LieSpot(Place.Plain, TeacherSpot) : IsStonecutter(v.Id) ? StonecutterSpot : IsAngler(v.Id) ? AnglerSpot : IsTeller(v.Id) || IsNamesake(v.Id) ? FamePersonSpot(v.Id) : IsDresser(v.Id) ? DresserSpot : IsBorrower(v.Id) ? CampAt + new Vec2(0.55f, -0.45f) : Veins.Rival(v.Id) is RivalDef r ? VeinOf(r.Land).Eyes[SeatOf(r)] + BesideEye : LandMap.Ground.Points[AtPlain ? Plain.Homes.TryGetValue(v.Id, out string home) ? home : PeddlerAt : AtCoast ? CoastHomeOf(v) : AtSky ? SkyHeld && v.Trade == "sweeper" ? SkyDef.Root : Sky.Homes[v.Id] : AtMount ? Mount.Homes[v.Id] : AtNether ? Nether.Homes[v.Id] : Town.Homes[v.Id]] + v.Work - new Vec2(Tuning.Width / 2, Tuning.WaterEdgeY / 2);
        /// <summary>Goods stand next to whoever sells them.</summary>
        Vec2 WaresAt(SpotDef s) => PersonOf(s.OwnerId).Position + new Vec2(1.15f, 0.25f);

        // ---- the ground under the player ----

        int CellHere => (int)(PlayerPos.Y / ExploreCell) * Land.Columns + (int)(PlayerPos.X / ExploreCell);
        void TickLand()
        {
            if (!InLand) return;
            LandState land = Land;
            shownLand = land;
            int cell = CellHere;
            if (cell != exploredFrom)
            {
                exploredFrom = cell;
                land.Explore(PlayerPos, land.Def.Sight);
            }
            if (!Hunted)
                foreach (var p in LandMap.Ground.Points)
                    if (Vec2.Distance(p.Value, PlayerPos) <= land.Def.FindAt && Heard.Add("seen." + p.Key)) Emit(EventKind.PlaceFound, p.Value, 0, p.Key);
            TickLairs();
        }

        /// <summary>A step on an open road is longer, as long as nothing is behind.</summary>
        float Stride => !InLand ? DreamStride : Riding ? Land.Def.Stride * Veins.RideSpeed : Saddled ? Land.Def.Stride * SteedStride * Wading * (Rooted ? Feud.SlowFactor : 1) : (InTrial || RaidOn || Lesson != null || Tread != null || Reading != null || RoadPlaying && Road.Doing.Play == RoadPlay.Guard ? 1 : Chased ? Town.RunStride : Land.Def.Stride) * Wading * Laden * (Rooted ? Feud.SlowFactor : 1) * NetherDrag;

        public bool IsLairEmpty(int i) => LairDays.TryGetValue(i, out int day) && Day - day < LairRest || KeptQuiet(i);
        /// <summary>For automatic runs: nobody is at home in any lair here today, and whatever is already hunting goes.</summary>
        public void RehearseLairs()
        {
            if (!InLand) return;
            for (int k = 0; k < LandMap.Lairs.Count; k++) LairDays[k] = Day;
            if (Hunted) LeaveLair();
        }
        /// <summary>The lair whose beast is awake or closest to waking, or -1.</summary>
        public int NearLair => lair;

        void TickLairs()
        {
            if (Way == null || RivalId != null || RoadHolds || CreditorOn || Tread != null || Reading != null || RaidOn || ArrayOn || NightOn || Lesson != null || Leading) return;
            List<(Vec2 at, string foe)> lairs = LandMap.Lairs;
            LandDef def = Land.Def;
            if (Hunted)
            {
                if (FightsGreat) { if (!GreatGivesUp()) return; }
                else if (Shade != ShadePhase.Chase || !IsLairAsleep(lair) && Vec2.Distance(PlayerPos, ShadePos) <= def.LeashGap && Vec2.Distance(ShadePos, lairs[lair].at) <= def.LeashHome) return;
                Emit(EventKind.ShadeLost, ShadePos, 0, beast.Id);
                LeaveLair();
            }
            int near = -1;
            float best = float.MaxValue;
            for (int i = 0; i < lairs.Count; i++)
            {
                float d = Vec2.Distance(lairs[i].at, PlayerPos);
                if (d < best && !IsLairEmpty(i) && !IsLairAsleep(i)) { best = d; near = i; }
            }
            if (TickDen(best) || near == lair) return;
            LeaveLair();
            if (near < 0) return;
            lair = near;
            beast = Wilds.Foe(lairs[near].foe);
            ShadeHp = beast.Hp;
            ShadePos = lairs[near].at;
            ShadeFacing = new Vec2(-1, 0);
            SetShade(ShadePhase.Idle);
        }

        void LeaveLair()
        {
            if (Shade != ShadePhase.None) SetShade(ShadePhase.None);
            beast = null;
            Hunted = false;
            lair = -1;
        }

        void LairDown(FoeDef fallen)
        {
            BeastFeeds();
            LairDays[lair] = Day;
            lair = -1;
            Heard.Add("slew." + fallen.Id);
            if (fallen.Id == "wisp" || fallen.Id == "windling") QiMilli = MaxQi * 1000;
            if (Goods == null) return;
            if (fallen.Id == "buffalo") { Gain("heal.meat", "found", null); Gain("heal.meat", "found", null); }
            else if (fallen.Id == "scarecrow") Coins += 4;
            else if (fallen.Id == "crab") Gain("heal.meat", "found", null);
            else if (fallen.Id == "drowned" || fallen.Id == "husk") Coins += 5;
        }

        /// <summary>Somebody finds whoever lies out there and brings them to where people are.</summary>
        void LandDown()
        {
            LandDef def = Land.Def;
            if (RaidOn) RaidLost();
            LeaveRoad();
            LeaveTerrain();
            LeaveReading();
            NightLost();
            EndTrial();
            QuietSteed();
            Riding = false;
            lair = -1;
            PassDays(def.DownDays);
            Coins -= Math.Min(Coins, def.DownCoins);
            PlayerPos = Resolve(LandMap.Ground.Points[def.Hub], Tuning.PlayerRadius);
            PlayerHp = Math.Max(1, MaxHp / 3);
            Emit(EventKind.TrialEnded, PlayerPos, 0, "wild_" + def.Hub);
        }

        void DaysOfPlain(int from, int to)
        {
            if (Plain == null || Goods == null) return;
            string cook = Plain.Who("noodle");
            SpotState stall = SpotOf(cook);
            if (to / Plain.StockDays == from / Plain.StockDays || stall == null || HasGone(cook)) return;
            while (stall.Items.FindAll(x => x == "heal.rice").Count < 2) stall.Items.Add("heal.rice");
            if (!stall.Items.Contains("heal.meat")) stall.Items.Add("heal.meat");
        }

        // ---- what can be done out there ----

        /// <summary>Whoever was wronged out loud in front of everybody makes the whole market dearer.</summary>
        public int InnPrice => Heard.Contains("wish_kept") ? 0 : Heard.Contains("plain_end.wrong") || Heard.Contains("wish_taken") ? Plain.BadInnCoins : Plain.InnCoins;
        public bool CanSleepAtInn => Free && Reaches(PlainDef.Market) && Coins >= InnPrice;

        /// <summary>A night under a roof. Returns the next place people talk about, or null when there is nothing left to hear.</summary>
        public string SleepAtInn()
        {
            if (!CanSleepAtInn) return null;
            Coins -= InnPrice;
            PassDays(1);
            PlayerHp = MaxHp;
            foreach (LandmarkDef l in Plain.Landmarks) if (!HasSeen(l.Id) && Heard.Add("told." + l.Id)) return l.Id;
            return null;
        }

        /// <summary>Which way something lies from here: one of the eight words for it.</summary>
        public string DirectionTo(Vec2 to)
        {
            return DirectionFrom(SoulOut ? SoulPos : PlayerPos, to);
        }
        public string DirectionFrom(Vec2 from, Vec2 to)
        {
            Vec2 d = to - from;
            return Around[((int)Math.Round(Math.Atan2(d.Y, d.X) / (Math.PI / 4)) + 8) % 8];
        }
        static readonly string[] Around = { "east", "north_east", "north", "north_west", "west", "south_west", "south", "south_east" };

        public void ClimbTower()
        {
            if (!Reaches("tower")) return;
            Land.Explore(PlayerPos, Plain.Sight * 2.4f);
            foreach (var p in PlainLand.Ground.Points) if (!HasSeen(p.Key) && Explored(p.Value)) Heard.Add("told." + p.Key);
        }

        public bool CanSitByLotus => Free && Reaches("lotus") && CanPractise;
        public void SitByLotus() { if (CanSitByLotus) { Practise(Plain.LotusDensity, Plain.LotusDays); PassDays(Plain.LotusDays); } }

        public void AnswerWish(bool kept)
        {
            if (!Reaches("banyan") || Heard.Contains("wish_kept") || Heard.Contains("wish_taken")) return;
            Heard.Add(kept ? "wish_kept" : "wish_taken");
            if (!kept) Coins += 3;
        }

        /// <summary>empty, hiding, fed, sold, or left: the family in the old kiln.</summary>
        public string KilnState => Heard.Contains("kiln_taken") ? "empty" : Heard.Contains("kiln_sold") ? "sold" : Heard.Contains("kiln_fed") && Day >= KilnDay + Plain.KilnDays ? "left" : KilnDay >= 0 && Day >= KilnDay + Plain.KilnDays ? "empty" : Heard.Contains("kiln_fed") ? "fed" : "hiding";
        public Item Ration => Goods == null ? null : Bag.Find(i => i.Def.Id == "heal.rice") ?? Bag.Find(i => i.Def.Id == "heal.meat");
        public void MeetFamily() { if (Reaches("kiln") && KilnDay < 0) KilnDay = Day; }
        public void HelpFamily(bool withFood)
        {
            if (!Reaches("kiln") || KilnState != "hiding" || (withFood ? Ration == null : Coins < Plain.KilnCoins)) return;
            if (withFood) Lose(Ration); else Coins -= Plain.KilnCoins;
            Heard.Add("kiln_fed");
        }
        public void TakeKite() { if (Reaches("kiln") && KilnState == "left") { Heard.Add("kiln_taken"); if (Goods != null) Gain(PaperKite, "found", null); } }
        public bool CanReport => KilnDay >= 0 && (KilnState == "hiding" || KilnState == "fed");
        public void ReportFamily() { if (Free && CanReport) { Heard.Add("kiln_sold"); Coins += Plain.ReportCoins; } }

        public void DrumNight() { if (Free) { Coins += Plain.DrumCoins; Heard.Add("drum_done"); PassDays(1); } }
        public bool CanBuyNews => Free && !KnowsLairs && Coins >= Plain.NewsCoins;
        public void BuyNews() { if (CanBuyNews) { Coins -= Plain.NewsCoins; Heard.Add("lairs_told"); } }

        // ---- the one nobody counted ----

        /// <summary>The old man asked, nothing is settled, and everybody who was there that night is still alive.</summary>
        public bool CountOpen => Plain != null && Heard.Contains("count_asked") && !CountClosed && !CountLost;
        public bool CountClosed => Heard.Contains("plain_end.right") || Heard.Contains("plain_end.wrong") || Heard.Contains("plain_end.none");
        public bool CountLost => Plain != null && !CountClosed && (IsHeir(Plain.Who("dikekeeper")) || Array.Exists(Suspects, t => IsHeir(Plain.Who(t))));
        public int Clues3 => (Heard.Contains("clue.roof") ? 1 : 0) + (Heard.Contains("clue.well") ? 1 : 0) + (Heard.Contains("clue.graves") ? 1 : 0);
        /// <summary>Whether this place speaks for the habit it can speak of. The only one it does not speak for is the habit the stranger lacks.</summary>
        public bool ClueSpeaks(string place) => Array.IndexOf(CluePlaces, place) != Fate("stranger", 3);
        public bool OwnedUp => Heard.Contains("owned_up");
        /// <summary>Word goes round: after one wrong guess to somebody's face, nobody answers that question any more.</summary>
        public bool CanConfront(string id) => CountOpen && Free && Clues3 >= 2 && !OwnedUp && !Heard.Contains("wronged") && Array.Exists(Suspects, t => Plain.Who(t) == id);
        public bool Confront(string id)
        {
            if (!CanConfront(id)) return false;
            Heard.Add(id == Stranger ? "owned_up" : "wronged");
            if (id != Stranger) Heard.Add("wronged." + id);
            return id == Stranger;
        }

        /// <summary>What goes into the register: a person, or nobody.</summary>
        public string CloseCount(string id)
        {
            if (!CountOpen || !Free) return null;
            string end = id == null ? "none" : id == Stranger ? "right" : "wrong";
            Heard.Add("plain_end." + end);
            if (id != null) Heard.Add("written." + id);
            if (id != null && Goods != null) Gain(SluiceKey, "given", Plain.Who("dikekeeper"));
            if (end == "right" && Heard.Contains("promised")) Heard.Add("gone." + id);
            return end;
        }
        /// <summary>Somebody thanks whoever could keep quiet. If they never spoke of it, they leave it where only one person would look.</summary>
        public bool KnotWaits => Heard.Contains("plain_end.none") && !Heard.Contains("knot_given");
        public void TakeKnot() { if (KnotWaits) { Heard.Add("knot_given"); if (Goods != null) Gain(BoatKnot, OwnedUp ? "given" : "found", OwnedUp ? Stranger : null); } }
    }

    /// <summary>The plain in words, and the map of it.</summary>
    public sealed partial class GameFlow
    {
        void SayFromPlain(GameEvent e)
        {
            SayFromCoast(e);
            SayFromTown(e);
            SayFromSky(e);
            SayFromMount(e);
            SayFromNether(e);
            SayFromDream(e);
            SayFromRoad(e);
            SayFromMarket(e);
            SayFromArena(e);
            SayFromHome(e);
            if (e.Kind == EventKind.PlaceFound) { Message = T("ui.plain.found") + " " + T("ui.mark." + e.Tag) + ". " + T("ui.mark." + e.Tag + ".first"); MessageLeft = 6; }
            else if (e.Kind == EventKind.ShadeLost) Say(e.Tag == VanDao.Core.World.Bandit ? "ui.haul.fighter_left" : "ui.plain.lost_it", 4);
        }

        void TouchPlain(string thing)
        {
            World w = World;
            PlainDef d = w.Plain;
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            string title = "ui.mark." + thing, body = "ui.plain." + thing;
            void Leave() => Do(T("ui.wild.leave"), () => { });
            switch (thing)
            {
                case PlainDef.Market:
                    if (w.CanSleepAtInn) Do(w.InnPrice == 0 ? T("ui.plain.market.sleep_free") : Fill(T("ui.plain.market.sleep"), w.InnPrice), () =>
                    {
                        string next = w.SleepAtInn();
                        string s = T("ui.plain.market.slept");
                        if (next != null) s += "\n\n" + Fill(T("ui.plain.rumour." + next), T("ui.dir." + w.DirectionTo(w.PlainLand.Ground.Points[next])));
                        else s += " " + T("ui.plain.rumour.none");
                        Board(title, s, new List<TalkOption>());
                    });
                    Leave();
                    Board(title, T(body + ".text") + (w.InnPrice == d.BadInnCoins ? "\n\n" + T("ui.plain.market.cold") : "") + (w.Coins < w.InnPrice ? "\n\n" + T("ui.plain.market.poor") : ""), list);
                    return;
                case PlainDef.Sluice:
                    Board(title, T(body + (w.CountClosed ? ".after" : ".text")), list);
                    return;
                case "tower":
                    Do(T("ui.plain.tower.climb"), () => { w.ClimbTower(); Narrate(title, "ui.plain.tower.top"); });
                    Leave();
                    Board(title, T(body + ".text"), list);
                    return;
                case "lotus":
                    if (w.CanSitByLotus) Do(Fill(T("ui.plain.lotus.sit"), d.LotusDays), () => { w.SitByLotus(); Say("ui.plain.lotus.sat", 5, " " + Fill(T("ui.path.progress"), w.Progress / 1000)); });
                    Leave();
                    Board(title, T(body + ".text"), list);
                    return;
                case "banyan":
                    bool done = w.Heard.Contains("wish_kept") || w.Heard.Contains("wish_taken");
                    if (!done)
                    {
                        Do(T("ui.plain.banyan.do_yes"), () => { w.AnswerWish(true); Narrate(title, "ui.plain.banyan.yes"); });
                        Do(T("ui.plain.banyan.do_no"), () => { w.AnswerWish(false); Narrate(title, "ui.plain.banyan.no"); });
                    }
                    Leave();
                    Board(title, T(body + (done ? ".after" : ".text")), list);
                    return;
                case "kiln":
                    string state = w.KilnState;
                    if (state == "hiding")
                    {
                        w.MeetFamily();
                        if (w.Ration is Item food) Do(Fill(T("ui.plain.kiln.do_food"), NameOf(food.Def)), () => { w.HelpFamily(true); Narrate(title, "ui.plain.kiln.helped"); });
                        if (w.Coins >= d.KilnCoins) Do(Fill(T("ui.plain.kiln.do_coins"), d.KilnCoins), () => { w.HelpFamily(false); Narrate(title, "ui.plain.kiln.helped"); });
                    }
                    if (state == "left") Do(T("ui.plain.kiln.do_kite"), () => { w.TakeKite(); Narrate(title, "ui.plain.kiln.kite"); });
                    Leave();
                    Board(title, T(body + "." + state), list);
                    return;
                case "graves":
                    if (w.KnotWaits && !w.OwnedUp) Do(T("ui.plain.graves.do_knot"), () => { w.TakeKnot(); Narrate(title, "ui.plain.graves.knot"); });
                    break;
            }
            // The three places that remember that night. Before anybody has asked, they are only old things.
            string text = T(body + ".text");
            if (w.CountOpen) { w.Hear("clue." + thing); text += "\n\n" + T(body + (w.ClueSpeaks(thing) ? ".speaks" : ".silent")); }
            Leave();
            Board(title, text, list);
        }

        string PlainTodo => HaulTodo is string haul ? haul : MountTodo is string house ? house : NetherTodo is string shore ? shore : GreatTodo is string hunt ? hunt : CoastTodo is string sea ? sea : TownTodo is string town ? town : SkyTodo is string air ? air : FeudTodo is string feud ? feud : SoulTodo is string soul ? soul : InsightTodo is string sit ? sit : BeastTodo is string pet ? pet : VeinTodo is string vein ? vein : AlchemyTodo is string brew ? brew : !World.CountOpen ? HaulStoryTodo : World.Clues3 == 0 ? T("ui.plain.todo") : World.Clues3 < 3 ? Fill(T("ui.plain.todo_clues"), World.Clues3) : T("ui.plain.todo_all");

        string PlainLine(string id)
        {
            World w = World;
            if (w.Plain == null || !w.Plain.People.Exists(v => v.Id == id)) return null;
            string trade = w.PersonOf(id).Def.Trade, key = "talk." + trade + ".";
            if (trade == "dikekeeper") return T(key + (w.Heard.Contains("plain_end.right") ? w.Heard.Contains("promised") ? "right_gone" : "right" : w.Heard.Contains("plain_end.wrong") ? "wrong" : w.Heard.Contains("plain_end.none") ? "none" : w.CountOpen ? "open" : "waiting"));
            if (w.Heard.Contains("written." + id)) return T(key + (id == w.Stranger ? "written_true" : "written_false"));
            if (w.Heard.Contains("wronged." + id)) return T(key + "wronged");
            if (w.OwnedUp && id == w.Stranger) return T(key + "known");
            return T(key + "waiting");
        }

        /// <summary>What to put into the register is a question of its own, with its own answers.</summary>
        void VerdictOptions(List<TalkOption> list)
        {
            World w = World;
            void End(string text, string id) => list.Add(new TalkOption { Text = text, Pick = () => { string end = w.CloseCount(id); SetLine(T("talk.dikekeeper.end_" + (end == "right" && w.Heard.Contains("promised") ? "right_broken" : end))); } });
            foreach (string t in VanDao.Core.World.Suspects) { string id = w.Plain.Who(t); End(Fill(T("talk.ask.write"), LabelOf(id)), id); }
            End(T("talk.ask.write_none"), null);
            list.Add(new TalkOption { Text = T("talk.ask.write_wait"), Pick = () => SetLine(T("talk.dikekeeper.wait")) });
        }

        void PlainOptions(string id, List<TalkOption> list)
        {
            World w = World;
            PlainDef d = w.Plain;
            if (d == null || w.OnRiver || topic != null) return;
            void Do(string text, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act(), next) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }

            if (id == VanDao.Core.World.FerrymanId)
            {
                if (w.AtLanding && !w.IsHeir(id)) Once(w.OwnedUp, "told_passenger", "talk.ask.passenger", "talk.luc_nghi.passenger");
                return;
            }
            if (!d.People.Exists(v => v.Id == id)) return;
            string trade = w.PersonOf(id).Def.Trade;
            if (trade == "drummer") Do(Fill(T("talk.ask.drum"), d.DrumCoins), () => { w.DrumNight(); return T(w.IsHeir(id) ? "talk.heir.drummer" : "talk.drummer.drum"); });
            if (trade == "peddler" && !w.KnowsLairs) Do(Fill(T("talk.ask.news"), d.NewsCoins), () => { bool can = w.CanBuyNews; w.BuyNews(); return T(can ? "talk.peddler.news" : "talk.poor"); });
            if (w.IsHeir(id)) return;
            if (trade == "dikekeeper")
            {
                Once(!w.CountLost && !w.CountClosed, "count_asked", "talk.ask.count", "talk.dikekeeper.count");
                Once(w.CountOpen, "count_night", "talk.ask.count_night", "talk.dikekeeper.count_night");
                if (w.CountOpen && w.Clues3 > 0) Do(T("talk.ask.verdict"), () => T("talk.dikekeeper.verdict"), "verdict");
                Once(true, "plain_told", "talk.ask.plain", "talk.dikekeeper.plain");
                return;
            }
            if (Array.IndexOf(VanDao.Core.World.Suspects, trade) >= 0)
            {
                Once(w.CountOpen, "eyed." + trade, "talk.ask.eye", "talk." + trade + ".eye");
                Once(w.CountOpen, "night." + trade, "talk.ask.flood_night", "talk." + trade + ".night");
                if (w.CanConfront(id)) Do(T("talk.ask.confront"), () => T("talk." + trade + (w.Confront(id) ? ".owns" : ".hurt")));
                if (w.OwnedUp && id == w.Stranger)
                {
                    Once(!w.CountClosed, "promised", "talk.ask.promise", "talk." + trade + ".promise");
                    if (w.KnotWaits) Do(T("talk.ask.kept_quiet"), () => { w.TakeKnot(); return T("talk." + trade + ".knot"); });
                }
            }
            if (trade == "drummer" && w.CanReport) Do(Fill(T("talk.ask.report"), d.ReportCoins), () => { w.ReportFamily(); return T("talk.drummer.report"); });
            if (trade == "noodle") Once(w.Heard.Contains("wish_kept") || w.Heard.Contains("wish_taken"), "wish_told", "talk.ask.wish", w.Heard.Contains("wish_kept") ? "talk.noodle.wish_kept" : "talk.noodle.wish_taken");
            if (trade == "peddler") Once(true, "peddler_road", "talk.ask.road", "talk.peddler.road");
        }

        // ---- the map ----

        /// <summary>For the map: every landmark the player knows of, seen or only heard about.</summary>
        public IEnumerable<(string id, string name, Vec2 at, bool seen)> Marks()
        {
            World w = World;
            if (w.Plain == null || !w.KnowsLand) yield break;
            if (w.RoadLeading) yield return ("road", T("ui.mark.road"), w.Road.Goal, true);
            foreach (LandmarkDef l in w.Land.Def.Landmarks)
                if (w.HasSeen(l.Id) || w.HasHeardOf(l.Id)) yield return (l.Id, T("ui.mark." + l.Id), w.LandMap.Ground.Points[l.Id], w.HasSeen(l.Id));
            if (w.Land.Def.Place == Place.Plain && w.Sky != null && (w.HasSeen("updraft") || w.HasHeardOf("updraft"))) yield return ("updraft", T("ui.mark.updraft"), w.UpdraftAt, w.HasSeen("updraft"));
            if (w.Land.Def.Place == Place.Plain && w.Mount != null && (w.HasSeen("stair") || w.HasHeardOf("stair"))) yield return ("stair", T("ui.mark.stair"), w.StairAt, w.HasSeen("stair"));
            if (w.Land.Def.Place == Place.Plain && w.Nether != null && (w.HasSeen("ford") || w.HasHeardOf("ford"))) yield return ("ford", T("ui.mark.ford"), w.FordAt, w.HasSeen("ford"));
            if (w.Land.Def.Place == Place.Plain && w.Dreams != null && (w.HasSeen("pillows") || w.HasHeardOf("pillows"))) yield return ("pillows", T("ui.mark.pillows"), w.PillowsAt, w.HasSeen("pillows"));
            foreach (var m in TerrainMarks()) yield return m;
            foreach (var m in SteleMarks()) yield return m;
            foreach (var m in ArenaMarks()) yield return m;
            foreach (var m in PoolMarks()) yield return m;
            foreach (var m in PosterMarks()) yield return m;
            foreach (var m in TentMarks()) yield return m;
            foreach (Fellow f in w.Fellows) if (f.Last == "dead" && f.Fell == w.Land.Def.Place && w.Heard.Contains("cairn." + f.Def.Person.Trade)) yield return ("cairn." + f.Def.Person.Trade, T("ui.mark.cairn"), w.CampSpotIn(f.Fell, f.FellAt), true);
        }

        /// <summary>Where the ground listens, and the few things that have to do with a hill.</summary>
        IEnumerable<(string id, string name, Vec2 at, bool seen)> TerrainMarks()
        {
            World w = World;
            Place land = w.Land.Def.Place;
            if (w.Terrain == null) yield break;
            for (int i = 0; i < VanDao.Core.World.LiesInLand; i++) if (w.HasFoundLie(land, i)) yield return ("lie." + i, T("ui.mark.lie"), w.LieSpot(land, "lie." + i), true);
            if (land == Place.Plain && !w.HasGone(w.Terrain.Teacher.Id) && (w.HasSeen("soilbearer") || w.HasHeardOf("soilbearer"))) yield return ("soilbearer", T("ui.mark.soilbearer"), w.LieSpot(land, VanDao.Core.World.TeacherSpot), w.HasSeen("soilbearer"));
            string spot = land == Place.Plain ? VanDao.Core.World.MoundSpot : land == Place.Town ? VanDao.Core.World.StoneSpot : land == Place.Mount ? VanDao.Core.World.HollowSpot : null;
            if (spot != null && w.HasSeen(spot)) yield return (spot, T("ui.mark." + spot), w.LieSpot(land, spot), true);
        }

        public string MapNote
        {
            get
            {
                World w = World;
                if (w.Plain == null || !w.KnowsLand) return T("ui.map.none");
                int seen = 0, cells = w.ExploreColumns * w.ExploreRows;
                foreach (var m in Marks()) if (m.seen && w.Land.Def.Landmarks.Exists(l => l.Id == m.id)) seen++;
                return T("ui.map.land." + w.Land.Def.Key) + Fill(T("ui.map.note"), w.ExploreCount * 100 / cells, seen, w.Land.Def.Landmarks.Count) + (w.InLand ? "" : "\n" + T("ui.map.away"));
            }
        }
    }
}
