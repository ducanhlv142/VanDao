using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    public enum TownHour { Day, Dusk, Night }
    public enum WatchState { Walk, Look, Chase, Search }

    /// <summary>The town behind the dike. By day anybody may walk there. After the drum nobody may, and there are people who see to it.</summary>
    public sealed class TownDef : LandDef
    {
        public const string Inn = "inn", WatchHouse = "watch", Archive = "archive", Copyhouse = "copyhouse", Lamps = "lamps", Stage = "stage", Cellar = "cellar", Gap = "gap";
        public override Place Place => Place.Town;
        public override string Hub => Inn;
        public override Place EntryFrom => Place.Plain;
        /// <summary>How long each part of one day takes, in the order of TownHour.</summary>
        public readonly int[] HourMs = new int[3];
        public int CycleMs => HourMs[0] + HourMs[1] + HourMs[2];
        public int Watchmen, StopMs, LookMs, NoticeMs, LoseMs, SearchMs;
        public float WalkSpeed, ChaseSpeed, RunStride, See, SeeArc, Near, Hear, HearLoud, Call, Catch, Porch;
        public int BedCoins, BadBedCoins, SweepCoins, FineCoins, FineMost, RoundsCoins, CuffYears, StockDays;

        public static TownDef Parse(JsonObject o, CombatTuning tuning, Func<JsonObject, VillagerDef> person)
        {
            var d = new TownDef();
            d.ReadLand(o, tuning, person, new[] { Inn, WatchHouse, Archive, Copyhouse, Lamps, Stage, Cellar, Gap }, new[] { "innkeeper", "captain", "scribe", "lanternsmith", "fence" });
            int Ticks(JsonObject p, string key) { int ms = p.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            JsonObject t = o.Object("hours");
            d.HourMs[0] = Ticks(t, "dayMs"); d.HourMs[1] = Ticks(t, "duskMs"); d.HourMs[2] = Ticks(t, "nightMs");
            t.Done();
            t = o.Object("watch");
            d.Watchmen = t.Int("men", 1, 8); d.StopMs = Ticks(t, "stopMs"); d.LookMs = Ticks(t, "lookMs"); d.NoticeMs = Ticks(t, "noticeMs"); d.LoseMs = Ticks(t, "loseMs"); d.SearchMs = Ticks(t, "searchMs");
            d.WalkSpeed = t.Float("walkSpeed", 0.5f, 6); d.ChaseSpeed = t.Float("chaseSpeed", 0.5f, 10); d.RunStride = t.Float("runStride", 0.5f, 2);
            d.See = t.Float("see", 1, 20); d.SeeArc = t.Float("seeArcDegrees", 10, 360); d.Near = t.Float("near", 0.3f, 6); d.Hear = t.Float("hear", 0, 20); d.HearLoud = t.Float("hearLoud", 0, 20); d.Call = t.Float("call", 0, 60); d.Catch = t.Float("catch", 0.4f, 2); d.Porch = t.Float("porch", 0, 5);
            t.Done();
            if (d.ChaseSpeed >= tuning.PlayerSpeed * d.RunStride) throw new DataException(t.Where + ".chaseSpeed: nobody could ever get away");
            JsonObject n = o.Object("numbers");
            d.ReadPace(n);
            d.BedCoins = N(n, "bedCoins"); d.BadBedCoins = N(n, "badBedCoins"); d.SweepCoins = N(n, "sweepCoins"); d.FineCoins = N(n, "fineCoins"); d.FineMost = N(n, "fineMost", 1); d.RoundsCoins = N(n, "roundsCoins"); d.CuffYears = N(n, "cuffYears"); d.StockDays = N(n, "stockDays", 1);
            n.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>The way on foot from one place in a wide land to another, around whatever stands there.</summary>
    public sealed class WayFinder
    {
        const float Cell = 0.5f;
        readonly List<Column> solid;
        readonly float radius;
        readonly int w, h;
        readonly bool[] open;
        readonly int[] from;
        readonly Queue<int> next = new Queue<int>();
        static readonly (int x, int y)[] Steps = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

        /// <summary>`also` is whatever else nobody walks through, such as the water one fishes in.</summary>
        public WayFinder(WildMap ground, Vec2 floor, float radius, List<Column> also = null)
        {
            solid = ground.Solid;
            if (also != null && also.Count > 0) { solid = new List<Column>(ground.Solid); solid.AddRange(also); }
            this.radius = radius;
            w = (int)(floor.X / Cell); h = (int)(floor.Y / Cell);
            open = new bool[w * h];
            from = new int[w * h];
            for (int i = 0; i < open.Length; i++)
            {
                Vec2 p = At(i);
                open[i] = p.X >= radius && p.X <= floor.X - radius && p.Y >= radius && p.Y <= floor.Y - radius;
            }
            // Every solid thing shuts the cells round itself. Asking every cell about every thing takes a hundred times as long.
            foreach (Column c in solid)
            {
                float reach = c.Radius + radius + 0.02f;
                int x0 = Math.Max(0, (int)((c.Position.X - reach) / Cell) - 1), x1 = Math.Min(w - 1, (int)((c.Position.X + reach) / Cell) + 1), y0 = Math.Max(0, (int)((c.Position.Y - reach) / Cell) - 1), y1 = Math.Min(h - 1, (int)((c.Position.Y + reach) / Cell) + 1);
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (Vec2.Distance(c.Position, At(y * w + x)) < reach) open[y * w + x] = false;
            }
        }

        Vec2 At(int i) => new Vec2((i % w + 0.5f) * Cell, (i / w + 0.5f) * Cell);

        /// <summary>Whether somebody of this size walks straight from a to b.</summary>
        public bool Clear(Vec2 a, Vec2 b)
        {
            float left = Math.Min(a.X, b.X), right = Math.Max(a.X, b.X), low = Math.Min(a.Y, b.Y), high = Math.Max(a.Y, b.Y);
            foreach (Column c in solid)
            {
                float reach = c.Radius + radius;
                Vec2 p = c.Position;
                if (p.X < left - reach - 0.01f || p.X > right + reach + 0.01f || p.Y < low - reach - 0.01f || p.Y > high + reach + 0.01f) continue;
                if (Geometry.DistancePointSegment(p, a, b) < reach) return false;
            }
            return true;
        }

        /// <summary>The open cell somebody at p can step to first.</summary>
        int Nearest(Vec2 p)
        {
            int cx = Math.Max(0, Math.Min(w - 1, (int)(p.X / Cell))), cy = Math.Max(0, Math.Min(h - 1, (int)(p.Y / Cell))), best = -1;
            for (int ring = 0; ring < 8 && best < 0; ring++)
            {
                float near = float.MaxValue;
                for (int y = Math.Max(0, cy - ring); y <= Math.Min(h - 1, cy + ring); y++)
                    for (int x = Math.Max(0, cx - ring); x <= Math.Min(w - 1, cx + ring); x++)
                    {
                        int i = y * w + x;
                        float d = Vec2.Distance(At(i), p);
                        if (open[i] && d < near) { near = d; best = i; }
                    }
            }
            return best;
        }

        /// <summary>The corners of the way, the goal last. Empty when there is none.</summary>
        public List<Vec2> Find(Vec2 a, Vec2 b)
        {
            var way = new List<Vec2>();
            if (Clear(a, b)) { way.Add(b); return way; }
            int start = Nearest(a), goal = Nearest(b);
            if (start < 0 || goal < 0) return way;
            for (int i = 0; i < from.Length; i++) from[i] = -1;
            next.Clear();
            from[start] = start;
            next.Enqueue(start);
            while (next.Count > 0 && from[goal] < 0)
            {
                int i = next.Dequeue(), x = i % w, y = i / w;
                foreach (var s in Steps)
                {
                    int nx = x + s.x, ny = y + s.y, n = ny * w + nx;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || !open[n] || from[n] >= 0 || s.x != 0 && s.y != 0 && !(open[y * w + nx] && open[ny * w + x])) continue;
                    from[n] = i;
                    next.Enqueue(n);
                }
            }
            if (from[goal] < 0) return way;
            var cells = new List<Vec2>();
            for (int i = goal; i != start; i = from[i]) cells.Add(At(i));
            cells.Add(At(start));
            cells.Reverse();
            // Only the corners are needed. Whatever can be walked straight is walked straight.
            Vec2 here = a;
            for (int i = 0; i < cells.Count;)
            {
                int far = i;
                for (int k = i + 1; k < cells.Count && k < i + 40; k++) if (Clear(here, cells[k])) far = k;
                here = cells[far];
                way.Add(here);
                i = far + 1;
            }
            if (Clear(here, b)) way.Add(b);
            return way;
        }
    }

    /// <summary>One of the men who walk the streets after the drum. He is only there while the player is.</summary>
    public sealed class Watchman
    {
        public Vec2 Position, Facing = new Vec2(0, -1), LastSeen;
        public WatchState State;
        /// <summary>0 to 1: how sure he is that somebody is there.</summary>
        public float Notice => Math.Min(1, NoticedMs / (float)FullMs);
        public bool Moving { get; internal set; }
        /// <summary>The landmarks he walks around, in order.</summary>
        public readonly List<string> Round = new List<string>();
        internal int NoticedMs, FullMs, Leg, WaitMs, LostMs, PathMs;
        internal List<Vec2> Path = new List<Vec2>();
        internal bool Greeted;
    }

    /// <summary>The hours of the town, the watch, and a sheet of paper that has waited thirty-one years for somebody to read it aloud.</summary>
    public sealed partial class World
    {
        public const string RedLamp = "charm.redlamp", NightPass = "charm.nightpass", InkRing = "ring.ink", Clapper = "belt.clapper", Puppet = "charm.puppet";

        public TownDef Town => Wilds?.Town;
        public bool InTown => Place == Place.Town;
        /// <summary>Where the day is in its round. It only runs while the player is there.</summary>
        public int TownMs { get; internal set; }
        /// <summary>How often the watch has brought the player in.</summary>
        public int Caught { get; internal set; }

        public TownHour Hour => TownMs < Town.HourMs[0] ? TownHour.Day : TownMs < Town.HourMs[0] + Town.HourMs[1] ? TownHour.Dusk : TownHour.Night;
        public int HourLeftMs => (Hour == TownHour.Day ? Town.HourMs[0] : Hour == TownHour.Dusk ? Town.HourMs[0] + Town.HourMs[1] : Town.CycleMs) - TownMs;
        /// <summary>0 by day, 1 in the middle of the night, for whoever paints the light.</summary>
        public float Darkness
        {
            get
            {
                if (!InTown) return 0;
                float dusk = (TownMs - Town.HourMs[0]) / (float)Town.HourMs[1], dawn = (Town.CycleMs - TownMs) / 6000f, d = Math.Max(0, Math.Min(1, Math.Min(dusk, dawn)));
                return d * d * (3 - 2 * d);
            }
        }

        public bool CurfewLifted => Heard.Contains("town_end.told") || Heard.Contains("town_end.walked");
        public bool CurfewOn => InTown && Hour == TownHour.Night && !CurfewLifted;
        /// <summary>The watch lets red lamps pass, and whoever wears the coat of the house that lights them, and whoever has it in writing.</summary>
        public string Excuse => Goods == null ? null : Bag.Exists(i => i.Def.Id == NightPass) ? "pass" : IsWearing(RedLamp) ? "lamp" : IsWearing(ItemCatalog.DisciplesRobe) ? "robe" : null;
        bool IsWearing(string id) => Bag.Exists(i => i.Def.Id == id && IsWorn(i));

        public readonly List<Watchman> Watch = new List<Watchman>();
        /// <summary>Somebody from the watch is running after the player.</summary>
        public bool Chased => InTown && Watch.Exists(m => m.State == WatchState.Chase);
        /// <summary>0 to 1: how close the watch is to being sure.</summary>
        public float Noticed { get { float n = 0; foreach (Watchman m in Watch) n = Math.Max(n, m.Notice); return n; } }
        /// <summary>Under the eaves of the inn one is a guest, and on the cellar stairs one is not there at all.</summary>
        public bool Sheltered => InTown && (OnPorch(TownDef.Inn) || OnPorch(TownDef.Cellar));
        bool OnPorch(string id) => Vec2.Distance(PlayerPos, LandMap.Ground.Points[id]) <= Town.Porch;

        WayFinder streets;
        PlainMap streetsOf;
        /// <summary>The way on foot through the land the player is in, round its water as well.</summary>
        public WayFinder Streets { get { if (!ReferenceEquals(streetsOf, LandMap)) { streetsOf = LandMap; streets = new WayFinder(LandMap.Ground, Floor, Tuning.PlayerRadius, PoolShut(Place)); } return streets; } }

        /// <summary>Where each watchman goes round. The same every night, so whoever has seen it once can count on it.</summary>
        public List<List<string>> Rounds()
        {
            var r = new StableRandom(Seed, "town", "rounds");
            var spots = new List<string> { TownDef.Inn, TownDef.WatchHouse, TownDef.Archive, TownDef.Copyhouse, TownDef.Lamps, TownDef.Stage };
            Dictionary<string, Vec2> at = MapOf(StateOf(Place.Town)).Ground.Points;
            var all = new List<List<string>>();
            for (int i = 0; i < Town.Watchmen; i++)
            {
                // The first always passes the archive. That is what he was hired for.
                string first = i == 0 ? TownDef.Archive : spots[(r.Next(spots.Count) + i) % spots.Count];
                var round = new List<string>(spots);
                round.Remove(first);
                round.Sort((a, b) => Vec2.Distance(at[a], at[first]).CompareTo(Vec2.Distance(at[b], at[first])));
                int skip = r.Next(2);
                all.Add(new List<string> { first, round[skip], round[skip + 1 + r.Next(2)] });
            }
            return all;
        }

        void CallOutWatch()
        {
            Dictionary<string, Vec2> at = LandMap.Ground.Points;
            foreach (List<string> round in Rounds())
            {
                var m = new Watchman { FullMs = Town.NoticeMs };
                m.Round.AddRange(round);
                // Nobody steps out of the dark right next to the player.
                for (int i = 1; i < round.Count; i++) if (Vec2.Distance(at[round[i]], PlayerPos) > Vec2.Distance(at[round[m.Leg]], PlayerPos)) m.Leg = i;
                m.Position = Resolve(at[round[m.Leg]] + new Vec2(0, -0.6f), Tuning.PlayerRadius);
                m.WaitMs = Town.StopMs;
                Watch.Add(m);
            }
        }

        void TickTown()
        {
            if (!InTown) { if (Watch.Count > 0) Watch.Clear(); return; }
            TownHour before = Hour;
            TownMs += TickMs;
            if (TownMs >= Town.CycleMs) { if (PlayerAlive) PassDays(1); TownMs = 0; }
            if (Hour != before) Emit(EventKind.HourTurned, PlayerPos, 0, Hour.ToString().ToLowerInvariant() + (Hour == TownHour.Night && CurfewLifted ? "_free" : ""));
            if (!CurfewOn || !PlayerAlive || RivalId != null || ArrayOn || FightsGreat && Hunted) { Watch.Clear(); return; }
            if (Watch.Count == 0) CallOutWatch();
            foreach (Watchman m in Watch) { TickWatchman(m); if (Watch.Count == 0) return; }
        }

        float Hidden(Effect e) => (100 - Math.Min(80, Fx(e))) / 100f;

        bool Glimpses(Watchman m)
        {
            float d = Vec2.Distance(m.Position, PlayerPos);
            if (m.State == WatchState.Chase) return d <= Town.See * 1.3f && LineClear(m.Position, PlayerPos);
            if (Sheltered) return false;
            return (d <= Town.Near * Hidden(Effect.Unseen) || Geometry.InArc(m.Position, m.Facing, SightOf(m), Town.SeeArc, PlayerPos)) && LineClear(m.Position, PlayerPos);
        }

        /// <summary>How far his lantern reaches the player.</summary>
        public float SightOf(Watchman m) => m.State == WatchState.Chase ? Town.See * 1.3f : Town.See * Hidden(Effect.Unseen) * (IsFriendOf(Place.Town) ? Greats.SeenPercent / 100f : 1) * (Beside(CompanionsDef.Cat) ? Beasts.SeenPercent / 100f : 1);

        bool Hears(Watchman m)
        {
            if (Sheltered || Action == PlayerAction.None && !PlayerMoving) return false;
            return Vec2.Distance(m.Position, PlayerPos) <= (Action == PlayerAction.None ? Town.Hear : Town.HearLoud) * Hidden(Effect.SoftStep);
        }

        void TickWatchman(Watchman m)
        {
            m.Moving = false;
            bool sees = Glimpses(m);
            Vec2 to = PlayerPos - m.Position;
            if (Excuse is string why)
            {
                if (sees && !m.Greeted && to.Length < Town.See * 0.6f) { m.Greeted = true; Emit(EventKind.WatchGreets, m.Position, 0, why); }
                if (m.State != WatchState.Walk) Resume(m);
                m.NoticedMs = 0;
                Patrol(m);
                return;
            }
            if (m.State == WatchState.Chase)
            {
                if (sees) { m.LastSeen = PlayerPos; m.LostMs = 0; }
                else if ((m.LostMs += TickMs) >= Town.LoseMs)
                {
                    m.State = WatchState.Search;
                    m.WaitMs = Town.SearchMs;
                    m.Path.Clear();
                    m.NoticedMs = 0;
                    if (!Chased) Emit(EventKind.WatchLost, m.Position);
                    return;
                }
                if (to.Length <= Town.Catch && sees && !PlayerInvulnerable) { BringIn(); return; }
                Head(m, m.LostMs < 600 ? PlayerPos : m.LastSeen, Town.ChaseSpeed, 200);
                return;
            }
            if (sees)
            {
                float close = 1 - Math.Min(1, to.Length / Town.See);
                m.NoticedMs += (int)(TickMs * (1 + 2 * close) * (m.State == WatchState.Search ? 2 : 1));
                m.LastSeen = PlayerPos;
                if (m.NoticedMs >= m.FullMs) { Give(m); return; }
            }
            else if (Hears(m)) { m.NoticedMs = Math.Min(m.FullMs * 3 / 4, m.NoticedMs + (Action == PlayerAction.None ? TickMs / 2 : TickMs * 2)); m.LastSeen = PlayerPos; if (m.State == WatchState.Walk && m.NoticedMs >= m.FullMs / 4) Stir(m); }
            else if (m.State == WatchState.Walk) m.NoticedMs = Math.Max(0, m.NoticedMs - TickMs / 2);
            if (m.State == WatchState.Walk && m.NoticedMs >= m.FullMs / 3) Stir(m);
            switch (m.State)
            {
                case WatchState.Walk: Patrol(m); break;
                case WatchState.Look:
                    m.Facing = Turn(m.Facing, m.LastSeen - m.Position);
                    if (sees) m.WaitMs = Town.LookMs; else m.WaitMs -= TickMs;
                    if (m.WaitMs > 0) break;
                    // He goes and looks once before he believes it was a cat.
                    m.State = WatchState.Search;
                    m.WaitMs = Town.SearchMs;
                    break;
                case WatchState.Search:
                    if (!Head(m, m.LastSeen, Town.WalkSpeed * 1.4f, 400)) break;
                    float round = (Town.SearchMs - m.WaitMs) / (float)Town.SearchMs * 6.28f;
                    m.Facing = Turn(m.Facing, new Vec2((float)Math.Cos(round), (float)Math.Sin(round)));
                    if ((m.WaitMs -= TickMs) <= 0) { m.NoticedMs = 0; Resume(m); }
                    break;
            }
        }

        void Stir(Watchman m)
        {
            m.State = WatchState.Look;
            m.WaitMs = Town.LookMs;
            Emit(EventKind.WatchHears, m.Position);
        }

        /// <summary>He shouts and runs, and whoever of the others is near enough comes to look.</summary>
        void Give(Watchman m)
        {
            bool first = !Chased;
            m.State = WatchState.Chase;
            m.LostMs = 0;
            m.Path.Clear();
            if (first) Emit(EventKind.WatchSees, m.Position);
            foreach (Watchman x in Watch)
                if (x.State != WatchState.Chase && Vec2.Distance(x.Position, m.Position) <= Town.Call) { x.State = WatchState.Search; x.WaitMs = Town.SearchMs; x.LastSeen = PlayerPos; x.Path.Clear(); }
        }

        void Resume(Watchman m) { m.State = WatchState.Walk; m.WaitMs = 0; m.Path.Clear(); }

        void Patrol(Watchman m)
        {
            if (m.WaitMs > 0)
            {
                m.WaitMs -= TickMs;
                // Left, right, and on.
                float swing = (float)Math.Sin(m.WaitMs / (double)Town.StopMs * 6.28) * 1.1f;
                m.Facing = Turn(m.Facing, new Vec2(swing, -1));
                if (m.WaitMs > 0) return;
                m.Leg = (m.Leg + 1) % m.Round.Count;
                m.Path.Clear();
            }
            if (Head(m, LandMap.Ground.Points[m.Round[m.Leg]], Town.WalkSpeed, 0)) m.WaitMs = Town.StopMs;
        }

        /// <summary>One step on the way there. True once he has arrived. again: how often he thinks about the way anew, 0 for never.</summary>
        bool Head(Watchman m, Vec2 goal, float speed, int again)
        {
            if (Vec2.Distance(m.Position, goal) < 0.35f) return true;
            if (m.Path.Count == 0 || again > 0 && (m.PathMs -= TickMs) <= 0)
            {
                m.Path = Streets.Find(m.Position, goal);
                m.PathMs = again;
                if (m.Path.Count == 0) return true;
            }
            float left = speed * Dt;
            while (m.Path.Count > 0 && left > 0)
            {
                Vec2 d = m.Path[0] - m.Position;
                if (d.Length <= left) { left -= d.Length; m.Position = m.Path[0]; m.Path.RemoveAt(0); continue; }
                Vec2 dir = d.NormalizedOr(m.Facing);
                m.Position += dir * left;
                m.Facing = Turn(m.Facing, dir);
                left = 0;
            }
            m.Moving = true;
            return m.Path.Count == 0;
        }

        /// <summary>People turn, they do not snap.</summary>
        static Vec2 Turn(Vec2 from, Vec2 to)
        {
            if (to.LengthSq < 1e-6f) return from;
            double now = Math.Atan2(from.Y, from.X), off = Math.IEEERemainder(Math.Atan2(to.Y, to.X) - now, Math.PI * 2);
            now += Math.Max(-TurnStep, Math.Min(TurnStep, off));
            return new Vec2((float)Math.Cos(now), (float)Math.Sin(now));
        }
        const double TurnStep = 0.045;

        /// <summary>The first time they only walk a stranger to the inn. After that it is written down.</summary>
        void BringIn()
        {
            Caught++;
            Watch.Clear();
            Begin(PlayerAction.None);
            PlayerMoving = false;
            string how = "warned";
            int fine = 0, days = 1;
            if (Caught > 1)
            {
                fine = Town.FineCoins * Math.Min(Town.FineMost, Caught - 1);
                how = Coins >= fine ? "fined" : "worked";
                if (Coins >= fine) Coins -= fine; else { days = 2; fine = 0; }
            }
            PassDays(days);
            TownMs = 0;
            string where = Caught == 1 ? TownDef.Inn : TownDef.WatchHouse;
            Heard.Add("seen." + where); // whoever is brought somewhere has not found it
            PlayerPos = Resolve(LandMap.Ground.Points[where], Tuning.PlayerRadius);
            Emit(EventKind.WatchCaught, PlayerPos, fine, how);
        }

        // ---- who is where, and when ----

        /// <summary>Most doors are shut at night. One only opens then.</summary>
        bool IsUp(VillagerDef v) => Veins.Rival(v.Id) != null || (v.Trade == "fence" ? Hour == TownHour.Night || Heard.Contains("town_end.told") : v.Trade == "innkeeper" || v.Trade == "captain" || Hour != TownHour.Night);

        void DaysOfTown(int from, int to)
        {
            if (Town == null) return;
            if (InTown) { TownMs = 0; Watch.Clear(); }
            if (Goods == null) return;
            SpotState counter = SpotOf(Town.Who("innkeeper"));
            if (counter == null || to / Town.StockDays == from / Town.StockDays) return;
            foreach (string food in new[] { "heal.rice", "heal.meat" }) if (!counter.Items.Contains(food)) counter.Items.Add(food);
        }

        // ---- what can be done there ----

        public int TownBedPrice => Heard.Contains("town_end.told") ? Town.BadBedCoins : Town.BedCoins;
        public bool CanSleepInTown => Free && Reaches(TownDef.Inn) && Coins >= TownBedPrice;
        /// <summary>Returns the next place people talk about, or null when there is nothing left to hear.</summary>
        public string SleepInTown()
        {
            if (!CanSleepInTown) return null;
            Coins -= TownBedPrice;
            PassDays(1);
            PlayerHp = MaxHp;
            foreach (LandmarkDef l in Town.Landmarks) if (l.Id != TownDef.Cellar && !HasSeen(l.Id) && Heard.Add("told." + l.Id)) return l.Id;
            return null;
        }

        /// <summary>Sits until it is that time of day. Costs no day.</summary>
        public void WaitHour(TownHour until)
        {
            if (!Free || !InTown || until <= Hour) return;
            TownMs = Town.HourMs[0] + (until == TownHour.Night ? Town.HourMs[1] : 0);
            TickWildFolk();
        }

        public void SweepYard() { if (Free && Reaches(TownDef.WatchHouse) && Hour == TownHour.Day) { Coins += Town.SweepCoins; PassDays(1); } }

        /// <summary>Where the watch goes is on the map.</summary>
        public bool KnowsRounds => Heard.Contains("rounds_told");
        public bool CanReadRoster => Free && Reaches(TownDef.WatchHouse) && Hour == TownHour.Night && !KnowsRounds && !CurfewLifted;
        public void ReadRoster() { if (CanReadRoster) Heard.Add("rounds_told"); }
        public bool CanBuyRounds => Free && !KnowsRounds && Coins >= Town.RoundsCoins;
        public void BuyRounds() { if (CanBuyRounds) { Coins -= Town.RoundsCoins; Heard.Add("rounds_told"); } }

        /// <summary>By day the clerk sits in front of the shelf. At night the window has a bad latch.</summary>
        public bool CanSlipIn => Free && Reaches(TownDef.Archive) && Hour == TownHour.Night && !Heard.Contains("has_order");
        public void TakeOrder() { if (CanSlipIn) Heard.Add("has_order"); }
        public bool TownSettled => CurfewLifted || Heard.Contains("town_end.kept");
        public bool HoldsOrder => Heard.Contains("has_order") && !TownSettled;
        /// <summary>The thumb on the sheet and the thumb in the duty book have the same scar.</summary>
        public bool KnowsWhose => HoldsOrder && Heard.Contains("clue.thumb");
        /// <summary>Somebody who was on that boat is alive, and the player knows it.</summary>
        public bool CanTellHim => HoldsOrder && Heard.Contains("captain_owned") && (OwnedUp || KnowsTheGirl);

        /// <summary>told: on every wall by morning. kept: back in his hand. walked: he goes out to say it himself.</summary>
        public void SettleTown(string how)
        {
            string captain = Town.Who("captain");
            if (!Free || !InTown || !HoldsOrder || how == "walked" && !CanTellHim || how != "told" && IsHeir(captain)) return;
            Heard.Add("town_end." + how);
            if (how != "kept") Heard.Add("gone." + captain);
            if (Goods == null) return;
            Gain(how == "told" ? InkRing : how == "kept" ? NightPass : Clapper, "given", how == "told" ? Town.Who("scribe") : captain);
        }

        /// <summary>Three plays, one after another. Returns which one, or -1 when nobody is playing.</summary>
        public int WatchPlay()
        {
            if (!Free || !Reaches(TownDef.Stage) || Hour == TownHour.Day) return -1;
            int play = (Day + Fate("play", 3)) % 3;
            Heard.Add("play." + play);
            if (Hour == TownHour.Dusk) WaitHour(TownHour.Night);
            return play;
        }
        public bool PuppetWaits => Heard.Contains("play.0") && Heard.Contains("play.1") && Heard.Contains("play.2") && !Heard.Contains("puppet_given");
        public void TakePuppet() { if (Free && Reaches(TownDef.Stage) && PuppetWaits) { Heard.Add("puppet_given"); if (Goods != null) Gain(Puppet, "found", null); } }

        public bool CanOpenCuff => Free && !Heard.Contains("cuff_open") && Goods != null && Bag.Exists(i => i.Def.Id == ItemCatalog.DisciplesRobe);
        public void OpenCuff() { if (CanOpenCuff) { Heard.Add("cuff_open"); Years += Town.CuffYears; } }
    }

    /// <summary>The town in words.</summary>
    public sealed partial class GameFlow
    {
        /// <summary>What time it is there and how long it stays so, or null anywhere else.</summary>
        public string TownLine
        {
            get
            {
                World w = World;
                if (!w.InTown || w.Town == null) return null;
                string line = Fill(T("ui.town.hour." + w.Hour.ToString().ToLowerInvariant() + (w.Hour == TownHour.Night && w.CurfewLifted ? "_free" : "")), (w.HourLeftMs + 999) / 1000);
                string more = w.Chased ? "chased" : !w.CurfewOn ? null : w.Excuse != null ? "excused" : w.Sheltered ? "sheltered" : w.Noticed > 0.3f ? "noticed" : null;
                return more == null ? line : line + "\n" + T("ui.town.hour." + more);
            }
        }

        void SayFromTown(GameEvent e)
        {
            if (e.Kind == EventKind.HourTurned) Say("ui.town.turned." + e.Tag, 5);
            else if (e.Kind == EventKind.WatchSees) Say("ui.town.seen", 3);
            else if (e.Kind == EventKind.WatchLost) Say("ui.town.lost", 4);
            else if (e.Kind == EventKind.WatchGreets) Say("ui.town.greets." + e.Tag, 5);
            else if (e.Kind == EventKind.WatchCaught) Say("ui.town.caught." + e.Tag, 9, e.Tag == "fined" ? " " + Fill(T("ui.town.fine"), e.Amount) : "");
        }

        void TouchTown(string thing)
        {
            World w = World;
            TownDef d = w.Town;
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            string title = "ui.mark." + thing, body = "ui.town." + thing;
            void Wait(TownHour until) { if (w.Hour < until) Do(T("ui.town.wait." + until.ToString().ToLowerInvariant()), () => { w.WaitHour(until); Say("ui.town.waited", 4); }); }
            bool night = w.Hour == TownHour.Night;
            string text = T(body + (night ? ".night" : ".text"));
            switch (thing)
            {
                case TownDef.Inn:
                    if (w.Heard.Contains("town_end.told")) text += "\n\n" + T("ui.town.inn.cold");
                    if (w.CanSleepInTown) Do(Fill(T("ui.town.inn.sleep"), w.TownBedPrice), () =>
                    {
                        string next = w.SleepInTown(), s = T("ui.town.inn.slept") + "\n\n";
                        s += next == null ? T("ui.town.rumour.none") : Fill(T("ui.town.rumour." + next), T("ui.dir." + w.DirectionTo(w.LandMap.Ground.Points[next])));
                        Board(title, s, new List<TalkOption>());
                    });
                    Wait(TownHour.Dusk);
                    Wait(TownHour.Night);
                    break;
                case TownDef.WatchHouse:
                    if (w.CurfewLifted) text = T(body + ".after");
                    Do(T("ui.town.watch.book"), () => { w.Hear("clue.thumb"); Narrate(title, "ui.town.watch.page"); });
                    if (w.Hour == TownHour.Day) Do(Fill(T("ui.town.watch.sweep"), d.SweepCoins), () => { w.SweepYard(); Say("ui.town.watch.swept", 4); });
                    if (w.CanReadRoster) Do(T("ui.town.watch.roster"), () => { w.ReadRoster(); Narrate(title, "ui.town.watch.rounds"); });
                    break;
                case TownDef.Archive:
                    if (w.CanFindEntry) Do(T("ui.past.do_book"), () => { w.LearnPast("past.book"); Narrate(title, "ui.past.book"); });
                    if (w.TownSettled) { text = T(body + ".after"); break; }
                    if (w.Heard.Contains("has_order")) { text = T(body + ".empty"); break; }
                    if (!night) Do(T("ui.town.archive.ask"), () => { w.Hear("book_away"); Narrate(title, "ui.town.archive.away"); });
                    if (w.CanSlipIn) Do(T("ui.town.archive.window"), () => { w.TakeOrder(); Narrate(title, "ui.town.archive.order"); });
                    break;
                case TownDef.Copyhouse:
                    if (w.Heard.Contains("town_end.told")) text = T(body + ".after");
                    else Do(T("ui.town.copyhouse.read"), () => Narrate(title, "ui.town.copyhouse.notice_" + w.Day % 3));
                    break;
                case TownDef.Stage:
                    if (w.Hour != TownHour.Day) Do(T("ui.town.stage.sit"), () => { int play = w.WatchPlay(); if (play >= 0) Narrate(title, "ui.town.stage.play_" + play); });
                    if (w.PuppetWaits) Do(T("ui.town.stage.puppet"), () => { w.TakePuppet(); Narrate(title, "ui.town.stage.given"); });
                    Wait(TownHour.Dusk);
                    break;
                case TownDef.Cellar:
                    if (w.Heard.Contains("town_end.told")) text = T(body + ".after");
                    CellarOptions(list);
                    Wait(TownHour.Night);
                    break;
                case TownDef.Gap:
                    w.Hear("clue.gap");
                    text = T(body + (w.Heard.Contains("town_end.walked") ? ".after" : ".text")) + (w.Heard.Contains("has_order") ? "\n\n" + T("ui.town.gap.known") : "");
                    break;
            }
            Do(T("ui.wild.leave"), () => { });
            Board(title, text, list);
        }

        string TownTodo
        {
            get
            {
                World w = World;
                if (w.Town == null || w.TownSettled) return null;
                if (w.HoldsOrder) return T(w.Heard.Contains("captain_owned") ? "ui.town.todo_choose" : w.KnowsWhose ? "ui.town.todo_him" : "ui.town.todo_whose");
                return w.Heard.Contains("book_away") ? T("ui.town.todo_night") : null;
            }
        }

        string TownPersonLine(string id)
        {
            World w = World;
            if (w.Town == null || !w.Town.People.Exists(v => v.Id == id)) return null;
            string trade = w.PersonOf(id).Def.Trade, key = "talk." + trade + ".";
            if (w.Heard.Contains("town_end.told")) return T(key + "told");
            if (w.Heard.Contains("town_end.walked")) return T(key + "walked");
            if (trade == "captain") return T(key + (w.Heard.Contains("town_end.kept") ? "kept" : w.Heard.Contains("captain_owned") ? "known" : w.Caught > 1 ? "again" : "waiting"));
            return T(key + "waiting");
        }

        void TownOptions(string id, List<TalkOption> list)
        {
            World w = World;
            TownDef d = w.Town;
            if (d == null || w.OnRiver || topic != null) return;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }
            bool heir = w.IsHeir(id), told = w.Heard.Contains("town_end.told"), walked = w.Heard.Contains("town_end.walked");

            // Three people elsewhere have waited for the same thing without knowing it.
            if (id == VanDao.Core.World.FerrymanId) { if (w.AtLanding && !heir && w.CurfewLifted) Once(true, "town_told_her", "talk.ask.order_her", walked ? "talk.luc_nghi.order_walked" : "talk.luc_nghi.order_told"); return; }
            if (id == w.Coast.Who("lampman")) { if (!heir) Once(w.Heard.Contains("captain_owned") && w.Heard.Contains("lamp_owned"), "purse_open", "talk.ask.purse", "talk.lampman.purse"); return; }
            if (id == w.Plain.Who("dikekeeper")) { if (!heir && w.CurfewLifted) Once(true, "town_told_him", "talk.ask.order_dike", walked ? "talk.dikekeeper.order_walked" : "talk.dikekeeper.order_told"); return; }

            if (!d.People.Exists(v => v.Id == id)) return;
            string trade = w.PersonOf(id).Def.Trade;
            // Whoever copies there now can still paste a sheet on a wall.
            if (trade == "scribe" && w.HoldsOrder) Do(T("talk.ask.post"), () => { w.SettleTown("told"); return T(heir ? "talk.heir.post" : "talk.scribe.post"); });
            if (trade == "fence" && !w.KnowsRounds && !w.CurfewLifted) Do(Fill(T("talk.ask.rounds"), d.RoundsCoins), () => { bool can = w.CanBuyRounds; w.BuyRounds(); return T(can ? "talk.fence.rounds" : "talk.poor"); });
            if (trade == "lanternsmith" && w.CanOpenCuff) Do(T("talk.ask.cuff"), () => { w.OpenCuff(); return T(heir ? "talk.heir.cuff" : "talk.lanternsmith.cuff"); });
            if (heir) return;
            switch (trade)
            {
                case "innkeeper":
                    Once(!w.CurfewLifted, "curfew_told", "talk.ask.curfew", "talk.innkeeper.curfew");
                    Once(true, "town_told", "talk.ask.town", "talk.innkeeper.town");
                    break;
                case "captain":
                    Once(!w.TownSettled, "red_told", "talk.ask.red_lamps", "talk.captain.red_lamps");
                    Once(w.Heard.Contains("clue.gap") && !w.TownSettled, "gap_told", "talk.ask.gap", "talk.captain.gap");
                    Once(w.KnowsWhose, "captain_owned", "talk.ask.thumb", "talk.captain.owned");
                    if (w.HoldsOrder && w.Heard.Contains("captain_owned"))
                    {
                        Do(T("talk.ask.give_order"), () => { w.SettleTown("kept"); return T("talk.captain.take"); });
                        if (w.CanTellHim) Do(T("talk.ask.one_lived"), () => { w.SettleTown("walked"); return T("talk.captain.walks"); });
                    }
                    break;
                case "scribe":
                    Once(!w.TownSettled, "scribe_told", "talk.ask.flood_book", "talk.scribe.flood_book");
                    Once(w.HoldsOrder && !w.Heard.Contains("clue.thumb"), "scribe_thumb", "talk.ask.whose_thumb", "talk.scribe.thumb");
                    break;
                case "lanternsmith":
                    Once(true, "smith_red", "talk.ask.red_lamp", "talk.lanternsmith.red");
                    break;
                case "fence":
                    Once(!w.TownSettled, "fence_told", "talk.ask.flood_book", "talk.fence.window");
                    break;
            }
        }
    }
}
