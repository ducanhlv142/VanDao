using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    public enum KitePhase { Drift, Flee, Tired }

    /// <summary>A mountain in pieces, over a sea of cloud. Between the pieces there is nothing to stand on but a sword.</summary>
    public sealed class SkyDef : LandDef
    {
        public const string Mooring = "mooring", Letters = "letterhouse", Cranes = "cranes", Bell = "skybell", Gate = "skygate", Pool = "cloudpool", Root = "skyroot";
        public override Place Place => Place.Sky;
        public override string Hub => Mooring;
        public override Place EntryFrom => Place.Plain;
        /// <summary>How far the ground goes past the clear ring of a landmark, and how big the smaller islands are.</summary>
        public float Rim, LairIsle, NookIsle, EntryIsle;
        public float StreamWide, StreamPush, SlowPush, FastPush, MoteApart, MoteReach, KiteDrift, KiteFlee, KiteTired, KiteFear, KiteReach, CloudNear, CloudReach, RingReach, CraneSpeed, SurgeSpeed;
        public int RideQi, MoteQi, MoteMs, KiteFleeMs, KiteTiredMs, Clouds, MoreClouds, CloudGapMs, CloudWarnMs, CloudHp, CloudQi, SurgeMs, RaceCoins, PoolDensity, PoolDays, StockDays;

        public static SkyDef Parse(JsonObject o, CombatTuning tuning, Func<JsonObject, VillagerDef> person)
        {
            var d = new SkyDef();
            d.ReadLand(o, tuning, person, new[] { Mooring, Letters, Cranes, Bell, Gate, Pool, Root }, new[] { "anchorer", "cranekeeper", "gatechild", "sweeper" });
            int Ticks(JsonObject p, string key) { int ms = p.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            JsonObject t = o.Object("isles");
            d.Rim = t.Float("rim", 0.5f, 6); d.LairIsle = t.Float("lair", 3, 8); d.NookIsle = t.Float("nook", 1.2f, 5); d.EntryIsle = t.Float("entry", 2, 8);
            t.Done();
            t = o.Object("wind");
            d.StreamWide = t.Float("wide", 0.5f, 4); d.StreamPush = t.Float("push", 0, 10); d.SlowPush = t.Float("slowPush", 0, 10); d.FastPush = t.Float("fastPush", 0, 10);
            d.RideQi = t.Int("rideQi", 1, 1000); d.MoteApart = t.Float("moteApart", 2, 40); d.MoteReach = t.Float("moteReach", 0.3f, 4); d.MoteQi = t.Int("moteQi", 0, 1000); d.MoteMs = Ticks(t, "moteMs");
            d.SurgeMs = Ticks(t, "surgeMs"); d.SurgeSpeed = t.Float("surgeSpeed", 0, 40);
            t.Done();
            t = o.Object("kites");
            d.KiteDrift = t.Float("drift", 0, 20); d.KiteFlee = t.Float("flee", 0, 20); d.KiteTired = t.Float("tired", 0, 20); d.KiteFear = t.Float("fear", 1, 20); d.KiteReach = t.Float("reach", 0.3f, 4); d.KiteFleeMs = Ticks(t, "fleeMs"); d.KiteTiredMs = Ticks(t, "tiredMs");
            t.Done();
            t = o.Object("clouds");
            d.Clouds = t.Int("count", 0, 12); d.MoreClouds = t.Int("more", 0, 12); d.CloudNear = t.Float("near", 1, 20); d.CloudReach = t.Float("reach", 0.3f, 6); d.CloudGapMs = Ticks(t, "gapMs"); d.CloudWarnMs = Ticks(t, "warnMs"); d.CloudHp = t.Int("hp", 0, 100000); d.CloudQi = t.Int("qi", 0, 1000);
            t.Done();
            JsonObject n = o.Object("numbers");
            d.ReadPace(n);
            d.RingReach = n.Float("ringReach", 0.5f, 5); d.CraneSpeed = n.Float("craneSpeed", 1, 30); d.RaceCoins = N(n, "raceCoins"); d.PoolDensity = N(n, "poolDensity", 1); d.PoolDays = N(n, "poolDays", 1); d.StockDays = N(n, "stockDays", 1);
            n.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>One piece of the mountain: nearly round, never quite.</summary>
    public sealed class Isle
    {
        public Vec2 At; public float Radius;
        /// <summary>The landmark on it, or null.</summary>
        public string Landmark;
        internal float TurnA, TurnB;

        /// <summary>How far the ground goes that way.</summary>
        public float Reach(Vec2 way)
        {
            double a = Math.Atan2(way.Y, way.X);
            return Radius * (1 + 0.09f * (float)Math.Sin(2 * a + TurnA) + 0.06f * (float)Math.Sin(3 * a + TurnB) + 0.03f * (float)Math.Sin(7 * a + TurnA));
        }
    }

    /// <summary>Where there is ground up there. The same for the rules, the picture and the map.</summary>
    public sealed class SkyGround
    {
        public readonly List<Isle> Isles = new List<Isle>();

        internal SkyGround(StableRandom r, SkyDef def, PlainMap m)
        {
            void Add(Vec2 at, float radius, string landmark = null) => Isles.Add(new Isle { At = at, Radius = radius, Landmark = landmark, TurnA = r.Next(628) / 100f, TurnB = r.Next(628) / 100f });
            Add(def.Entry, def.EntryIsle);
            foreach (LandmarkDef l in def.Landmarks) Add(m.Ground.Points[l.Id], l.Clear + def.Rim, l.Id);
            foreach (var l in m.Lairs) Add(l.at, def.LairIsle);
            foreach (Vec2 at in m.Ground.Nooks) Add(at, def.NookIsle);
        }

        internal Isle Nearest(Vec2 p, out float edge)
        {
            Isle best = null; edge = float.MaxValue;
            foreach (Isle i in Isles)
            {
                Vec2 d = p - i.At;
                float far = d.Length;
                if (far - i.Radius * 1.2f > edge) continue;
                float e = far - i.Reach(d);
                if (e < edge) { edge = e; best = i; }
            }
            return best;
        }

        /// <summary>The island somebody stands on, or null.</summary>
        public Isle IsleAt(Vec2 p) { Isle i = Nearest(p, out float e); return e <= 0 ? i : null; }
        /// <summary>How far outside the ground somebody is. Below 0 on it.</summary>
        public float Edge(Vec2 p) { Nearest(p, out float e); return e; }

        /// <summary>The same place, or the nearest one that is this far in from the edge.</summary>
        public Vec2 Keep(Vec2 p, float margin)
        {
            Isle i = Nearest(p, out float e);
            if (e <= -margin) return p;
            Vec2 way = (p - i.At).NormalizedOr(new Vec2(1, 0));
            return i.At + way * (i.Reach(way) - margin);
        }
    }

    /// <summary>A letter somebody down there tied to a kite, because nobody told them where to send it.</summary>
    public sealed class SkyKite
    {
        public int Letter;
        public Vec2 At, Way;
        public KitePhase Phase;
        public long UntilMs;
        internal int Goal;
    }

    public sealed class SkyMark { public Vec2 At; public long StrikeMs; public int Cloud; }

    /// <summary>Riding over nothing, the wind that carries, what flies up there, and a mountain that was cut off so that nobody on it would owe anybody anything.</summary>
    public sealed partial class World
    {
        public const string CraneShoes = "feet.crane", AnchorBelt = "belt.anchor", AshCharm = "charm.letterash", SkeinRobe = "robe.skein", LastPage = "charm.lastpage";
        /// <summary>The three who have forgotten somebody.</summary>
        public static readonly string[] Forgetters = { "anchorer", "cranekeeper", "gatechild" };

        public SkyDef Sky => Wilds?.Sky;
        public bool AtSky => Place == Place.Sky;
        /// <summary>The three lands the vein runs under. Whoever cut the mountain off cut it off from that as well.</summary>
        public bool OverVein => InLand && !AtSky && !AtMount && !AtNether;
        /// <summary>Nothing under the player but cloud.</summary>
        public bool OverVoid => AtSky && LandMap.Sky.Edge(PlayerPos) > -Tuning.PlayerRadius;

        // ---- the way up ----

        (PlainMap land, Vec2 at) updraft;
        /// <summary>Where the wind goes straight up out of the fields. Found apart from everything else, so that nothing in an older world moves.</summary>
        public Vec2 UpdraftAt
        {
            get
            {
                PlainMap m = PlainLand;
                if (ReferenceEquals(updraft.land, m)) return updraft.at;
                WildMap g = m.Ground;
                var floor = new Vec2(Plain.Width, Plain.Height);
                var r = new StableRandom(Seed, "plain", "updraft");
                HerbMap herbs = Alchemy == null ? null : HerbsOf(Place.Plain);
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.99, Math.Max(0, i - 100)); // whatever is asked for, it ends
                    var at = new Vec2((float)(floor.X * 0.25f) + r.Cm((float)(floor.X * 0.65f)), (float)(floor.Y * 0.15f) + r.Cm((float)(floor.Y * 0.7f)));
                    bool free = !g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 1.6f * slack);
                    foreach (LandmarkDef l in Plain.Landmarks) free &= Vec2.Distance(g.Points[l.Id], at) >= l.Clear + 2 * slack;
                    foreach (Vec2 p in g.Gates.Values) free &= Vec2.Distance(p, at) >= 5 * slack;
                    if (!free || g.Nooks.Exists(p => Vec2.Distance(p, at) < 3 * slack) || m.Lairs.Exists(l => Vec2.Distance(l.at, at) < 8 * slack) || Veins != null && VeinOf(Place.Plain).Eyes.Exists(p => Vec2.Distance(p, at) < 4 * slack)) continue;
                    if (herbs != null && (Vec2.Distance(herbs.Furnace, at) < 4 * slack || herbs.Beds.Exists(b => Vec2.Distance(b.at, at) < 3 * slack))) continue;
                    if (!g.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                    updraft = (m, at);
                    return at;
                }
            }
        }

        /// <summary>Returns why not, or null.</summary>
        public string WhyNotRise => !HasCircuit ? "realm" : CratesHeld > 0 ? "laden" : QiMilli < Veins.RideLeast * 1000 ? "qi" : null;
        public bool CanRise => Free && AtPlain && Reaches("updraft") && WhyNotRise == null;
        public void Rise() { if (CanRise) ComeTo(Place.Sky); }

        // ---- the wind ----

        /// <summary>down: the mountain is on the ground again. burned: it is cut loose for good. held: one man remembers for all of them.</summary>
        public bool SkyDown => Heard.Contains("sky_end.down");
        public bool SkyBurned => Heard.Contains("sky_end.burned");
        public bool SkyHeld => Heard.Contains("sky_end.held");
        public bool SkySettled => SkyDown || SkyBurned || SkyHeld;
        public float StreamPush => SkyDown ? Sky.SlowPush : SkyBurned ? Sky.FastPush : Sky.StreamPush;

        /// <summary>1 along the stream as it is drawn, -1 against it. The wind turns with the days.</summary>
        public int StreamWay(int i) => streamWays.TryGetValue((Seed, Day, i), out int way) ? way : streamWays[(Seed, Day, i)] = Fate("stream." + i + "." + Day / 2, 2) * 2 - 1;
        readonly Dictionary<(string, int, int), int> streamWays = new Dictionary<(string, int, int), int>();

        /// <summary>Which way the wind carries whoever flies here, or nothing.</summary>
        public Vec2 WindAt(Vec2 at)
        {
            if (!AtSky) return Vec2.Zero;
            float best = Sky.StreamWide; Vec2 way = Vec2.Zero;
            List<Vec2[]> roads = LandMap.Roads;
            for (int i = 0; i < roads.Count; i++)
                for (int k = 1; k < roads[i].Length; k++)
                {
                    float d = Geometry.DistancePointSegment(at, roads[i][k - 1], roads[i][k]);
                    if (d >= best) continue;
                    best = d;
                    way = (roads[i][k] - roads[i][k - 1]).NormalizedOr(new Vec2(1, 0)) * StreamWay(i);
                }
            return way;
        }
        public bool InStream { get; private set; }

        (PlainMap land, List<Vec2> at) motes;
        /// <summary>Drops of qi that hang in the streams.</summary>
        public List<Vec2> Motes
        {
            get
            {
                PlainMap m = MapOf(StateOf(Place.Sky));
                if (ReferenceEquals(motes.land, m)) return motes.at;
                var all = new List<Vec2>();
                foreach (Vec2[] road in m.Roads)
                {
                    float left = Sky.MoteApart * 0.6f;
                    for (int k = 1; k < road.Length; k++)
                    {
                        float far = Vec2.Distance(road[k - 1], road[k]);
                        Vec2 way = (road[k] - road[k - 1]).NormalizedOr(new Vec2(1, 0));
                        for (; left < far; left += Sky.MoteApart) all.Add(road[k - 1] + way * left + new Vec2(-way.Y, way.X) * (all.Count % 2 == 0 ? 0.6f : -0.6f));
                        left -= far;
                    }
                }
                motes = (m, all);
                moteReadyMs.Clear();
                return all;
            }
        }
        readonly Dictionary<int, long> moteReadyMs = new Dictionary<int, long>();
        public bool MoteHere(int i) => !moteReadyMs.TryGetValue(i, out long ms) || TimeMs >= ms;

        long surgeUntilMs = -1;
        Vec2 surgeWay, lastSkyPos, skySpeed;
        public bool Surging => Riding && TimeMs < surgeUntilMs;

        /// <summary>The dash of somebody on a sword: a push through the air, and nothing hits them while it lasts.</summary>
        void Surge(Vec2 move, Vec2 aim)
        {
            if (TimeMs < DashReadyMs) return; // stays buffered: it may become ready inside the window
            buffered = Command.None;
            surgeWay = move.NormalizedOr(aim);
            surgeUntilMs = TimeMs + Sky.SurgeMs;
            DashReadyMs = TimeMs + DashCooldownMs;
            Emit(EventKind.Surged, PlayerPos);
        }

        void TickSky()
        {
            if (!AtSky || !PlayerAlive) return;
            TickKites();
            InStream = false;
            if (!Riding) { SkyMarks.Clear(); if (Racing) EndRace(false); lastSkyPos = PlayerPos; skySpeed = Vec2.Zero; return; }
            Vec2 push = WindAt(PlayerPos);
            InStream = push.LengthSq > 0;
            Vec2 to = PlayerPos + push * (StreamPush * Dt);
            if (Surging) to += surgeWay * (Sky.SurgeSpeed * Dt);
            PlayerPos = Above(to);
            skySpeed = (PlayerPos - lastSkyPos) * (1 / Dt);
            if (skySpeed.Length > 40) skySpeed = Vec2.Zero;
            lastSkyPos = PlayerPos;
            List<Vec2> drops = Motes;
            for (int i = 0; i < drops.Count; i++)
                if (Vec2.Distance(drops[i], PlayerPos) <= Sky.MoteReach && MoteHere(i))
                {
                    moteReadyMs[i] = TimeMs + Sky.MoteMs;
                    QiMilli = Math.Min(MaxQi * 1000, QiMilli + Sky.MoteQi * 1000);
                    Emit(EventKind.MoteTaken, drops[i], Sky.MoteQi);
                }
            TickRace();
            TickClouds();
        }

        /// <summary>What a tick on the sword costs. The stream carries for nothing, and behind a crane the air is already open.</summary>
        int RideCost => Astride != null ? 0 : !AtSky ? Veins.RideQi : InStream ? 0 : Racing ? Math.Max(1, Sky.RideQi / 2) : Sky.RideQi;

        /// <summary>There is a long way down, and a rice field at the end of it.</summary>
        void FallFromSky(string how)
        {
            if (InTrial) EndTrial();
            if (Racing) EndRace(false);
            LeaveLair();
            QuietSteed();
            Riding = false;
            PassDays(1);
            int hp = Math.Max(1, PlayerHp / 2);
            ComeTo(Place.Plain);
            PlayerPos = Resolve(PlainLand.Ground.Points[PlainDef.Market], Tuning.PlayerRadius);
            PlayerHp = hp;
            Heard.Add("seen." + PlainDef.Market); // whoever is dug out there knows where they are
            Emit(EventKind.SkyFell, PlayerPos, 0, how);
        }

        // ---- the clouds that strike ----

        public int CloudCount => Sky == null || SkyDown || SkyHeld ? 0 : SkyBurned ? Sky.Clouds + Sky.MoreClouds : Sky.Clouds;
        public Vec2 CloudAt(int i)
        {
            double t = TimeMs / 1000.0, a = Fate("cloud." + i, 628) / 100.0;
            return new Vec2(Sky.Width * (0.5f + 0.42f * (float)Math.Sin(t * 0.031 * (1 + i % 3 * 0.23) + a)), Sky.Height * (0.5f + 0.40f * (float)Math.Sin(t * 0.043 * (1 + i % 2 * 0.31) + a * 2.3)));
        }
        public readonly List<SkyMark> SkyMarks = new List<SkyMark>();
        readonly Dictionary<int, long> cloudReadyMs = new Dictionary<int, long>();

        void TickClouds()
        {
            for (int i = 0; i < CloudCount; i++)
            {
                if (cloudReadyMs.TryGetValue(i, out long ready) && TimeMs < ready || Vec2.Distance(CloudAt(i), PlayerPos) > Sky.CloudNear) continue;
                cloudReadyMs[i] = TimeMs + Sky.CloudGapMs;
                // It strikes where the player is going, so whoever turns is somewhere else.
                var mark = new SkyMark { At = Above(PlayerPos + skySpeed * (Sky.CloudWarnMs / 1000f * 0.85f)), StrikeMs = TimeMs + Sky.CloudWarnMs, Cloud = i };
                SkyMarks.Add(mark);
                Emit(EventKind.CloudWarns, mark.At, i);
            }
            for (int i = 0; i < SkyMarks.Count; i++)
            {
                SkyMark m = SkyMarks[i];
                if (TimeMs < m.StrikeMs) continue;
                SkyMarks.RemoveAt(i--);
                Emit(EventKind.CloudStruck, m.At);
                if (Vec2.Distance(m.At, PlayerPos) > Sky.CloudReach) continue;
                if (Surging) { Evaded(); continue; }
                if (PlayerHp <= Sky.CloudHp) { FallFromSky("struck"); return; }
                QiMilli = Math.Max(0, QiMilli - Sky.CloudQi * 1000);
                DamagePlayer(Sky.CloudHp, "cloud");
                if (!Riding) return;
            }
        }

        // ---- the letters ----

        public readonly List<SkyKite> Kites = new List<SkyKite>();
        public bool HasCaught(int letter) => Heard.Contains("letter." + letter);
        /// <summary>Who was given this letter, or null.</summary>
        public string GivenTo(int letter) => Array.Find(Forgetters, t => Heard.Contains("letter." + letter + "." + t));
        public int LetterOf(string trade) { for (int i = 0; i < 3; i++) if (Heard.Contains("letter." + i + "." + trade)) return i; return -1; }
        public bool HoldsLetter(int letter) => HasCaught(letter) && GivenTo(letter) == null && !SkyBurned;
        public int LettersCaught { get { int n = 0; for (int i = 0; i < 3; i++) if (HasCaught(i)) n++; return n; } }
        public int LettersHeld { get { int n = 0; for (int i = 0; i < 3; i++) if (HoldsLetter(i)) n++; return n; } }
        /// <summary>What somebody does with their hands without knowing why. The letter that speaks of the same thing is theirs.</summary>
        public int HabitOf(string trade)
        {
            int[][] ways = { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } };
            return ways[Fate("letters", 6)][Array.IndexOf(Forgetters, trade)];
        }
        public bool IsRight(string trade) => LetterOf(trade) == HabitOf(trade);
        public bool AllGiven => Array.TrueForAll(Forgetters, t => LetterOf(t) >= 0);
        public bool AllRight => Array.TrueForAll(Forgetters, IsRight);
        /// <summary>Somebody who is still alive remembers a home that was never theirs.</summary>
        public bool AnyWrong => Array.Exists(Forgetters, t => LetterOf(t) >= 0 && !IsRight(t) && !IsHeir(Sky.Who(t)));
        public bool CanGiveLetter(string id) => Free && !SkySettled && LettersHeld > 0 && !IsHeir(id) && Array.IndexOf(Forgetters, PersonOf(id).Def.Trade) >= 0 && LetterOf(PersonOf(id).Def.Trade) < 0;
        /// <summary>True when it was theirs. Either way somebody has a home again.</summary>
        public bool GiveLetter(int letter, string id)
        {
            if (!CanGiveLetter(id) || !HoldsLetter(letter)) return false;
            string trade = PersonOf(id).Def.Trade;
            Heard.Add("letter." + letter + "." + trade);
            return IsRight(trade);
        }

        void TickKites()
        {
            if (Kites.Count == 0 || kitesFor != Seed)
            {
                Kites.Clear();
                kitesFor = Seed;
                for (int i = 0; i < 3; i++)
                {
                    int goal = Fate("kite." + i, 1000);
                    Kites.Add(new SkyKite { Letter = i, Goal = goal, At = KiteGoal(goal), Way = new Vec2(1, 0) });
                    Kites[i].Goal++;
                }
            }
            if (SkySettled) return;
            foreach (SkyKite k in Kites)
            {
                if (HasCaught(k.Letter)) continue;
                float far = Vec2.Distance(k.At, PlayerPos);
                if (k.Phase == KitePhase.Drift && Riding && far <= Sky.KiteFear) { k.Phase = KitePhase.Flee; k.UntilMs = TimeMs + Sky.KiteFleeMs; Emit(EventKind.KiteFled, k.At, k.Letter); }
                else if (k.Phase == KitePhase.Flee && TimeMs >= k.UntilMs) { k.Phase = KitePhase.Tired; k.UntilMs = TimeMs + Sky.KiteTiredMs; }
                else if (k.Phase == KitePhase.Tired && TimeMs >= k.UntilMs) k.Phase = KitePhase.Drift;
                Vec2 want;
                if (k.Phase == KitePhase.Flee)
                {
                    want = (k.At - PlayerPos).NormalizedOr(k.Way);
                    // Nobody corners a kite by itself: near the end of the sky it turns inward.
                    const float Room = 6;
                    want += new Vec2(Math.Max(0, Room - k.At.X) - Math.Max(0, k.At.X - (Sky.Width - Room)), Math.Max(0, Room - k.At.Y) - Math.Max(0, k.At.Y - (Sky.Height - Room))) * 0.35f;
                }
                else
                {
                    Vec2 goal = KiteGoal(k.Goal);
                    if (Vec2.Distance(goal, k.At) < 1) { k.Goal++; goal = KiteGoal(k.Goal); }
                    want = goal - k.At;
                }
                k.Way = (k.Way * 0.94f + want.NormalizedOr(k.Way) * 0.06f).NormalizedOr(k.Way);
                k.At = Above(k.At + k.Way * ((k.Phase == KitePhase.Flee ? Sky.KiteFlee : k.Phase == KitePhase.Tired ? Sky.KiteTired : Sky.KiteDrift) * Dt));
                if (!Riding || Vec2.Distance(k.At, PlayerPos) > Sky.KiteReach) continue;
                Heard.Add("letter." + k.Letter);
                Emit(EventKind.KiteCaught, k.At, LettersCaught);
            }
        }
        string kitesFor;
        /// <summary>Kites go where the streams bend, one bend after the other.</summary>
        Vec2 KiteGoal(int n)
        {
            List<Vec2[]> roads = LandMap.Roads;
            Vec2[] road = roads[(int)((uint)(n * 7 + n / 5) % (uint)roads.Count)];
            return road[1 + (n & 1)];
        }

        // ---- racing the crane ----

        public bool Racing => raceStartMs >= 0;
        long raceStartMs = -1;
        public int RaceRing { get; private set; }
        public int RaceDay { get; internal set; } = -1;
        public readonly List<Vec2> RaceRings = new List<Vec2>();
        float raceFar;
        Vec2 raceFrom;
        public bool CanRace => Free && Reaches(SkyDef.Cranes) && WhyNotRise == null;
        /// <summary>Round every place that has a name, always to the nearest one left, and home.</summary>
        public void BeginRace()
        {
            if (!CanRace || ToggleRide() != null) return;
            Dictionary<string, Vec2> points = LandMap.Ground.Points;
            var left = new List<Vec2>();
            foreach (var p in points) if (p.Key != SkyDef.Cranes) left.Add(p.Value);
            RaceRings.Clear();
            raceFrom = PlayerPos;
            raceFar = 0;
            Vec2 at = points[SkyDef.Cranes];
            while (left.Count > 0)
            {
                Vec2 from = at;
                left.Sort((a, b) => Vec2.Distance(a, from).CompareTo(Vec2.Distance(b, from)));
                RaceRings.Add(left[0]);
                raceFar += Vec2.Distance(from, left[0]);
                at = left[0];
                left.RemoveAt(0);
            }
            RaceRings.Add(points[SkyDef.Cranes]);
            raceFar += Vec2.Distance(at, points[SkyDef.Cranes]);
            RaceRing = 0;
            raceStartMs = TimeMs;
            QiMilli = MaxQi * 1000;
            moteReadyMs.Clear();
            Emit(EventKind.RaceBegan, PlayerPos, RaceRings.Count);
        }

        /// <summary>How much of the round the crane has behind it, and how much the player has, 0 to 1.</summary>
        public float CraneDone => !Racing ? 0 : Math.Min(1, (TimeMs - raceStartMs) / 1000f * Sky.CraneSpeed / raceFar);
        public float RaceDone
        {
            get
            {
                if (!Racing) return 0;
                float left = Vec2.Distance(PlayerPos, RaceRings[RaceRing]);
                for (int i = RaceRing + 1; i < RaceRings.Count; i++) left += Vec2.Distance(RaceRings[i - 1], RaceRings[i]);
                return Math.Max(0, 1 - left / raceFar);
            }
        }
        public Vec2 CraneAt
        {
            get
            {
                float gone = CraneDone * raceFar;
                Vec2 at = raceFrom;
                foreach (Vec2 ring in RaceRings) { float d = Vec2.Distance(at, ring); if (gone <= d) return at + (ring - at).NormalizedOr(Vec2.Zero) * gone; gone -= d; at = ring; }
                return at;
            }
        }

        void TickRace()
        {
            if (!Racing) return;
            if (Vec2.Distance(PlayerPos, RaceRings[RaceRing]) <= Sky.RingReach)
            {
                RaceRing++;
                if (RaceRing == RaceRings.Count) { EndRace(true); return; }
                Emit(EventKind.RingPassed, PlayerPos, RaceRing);
            }
            if (CraneDone >= 1) EndRace(false);
        }

        void EndRace(bool won)
        {
            raceStartMs = -1;
            bool first = won && Heard.Add("race_won"), paid = won && !first && RaceDay != Day;
            if (first && Goods != null) Gain(CraneShoes, "given", Sky.Who("cranekeeper"));
            if (paid) Coins += Sky.RaceCoins;
            if (won) RaceDay = Day;
            Emit(EventKind.RaceEnded, PlayerPos, paid ? Sky.RaceCoins : 0, first ? "first" : won ? "won" : "lost");
        }

        // ---- what can be done up there ----

        public bool CanRestAtMooring => Free && Reaches(SkyDef.Mooring);
        public void RestAtMooring() { if (CanRestAtMooring) { PassDays(1); PlayerHp = MaxHp; QiMilli = MaxQi * 1000; } }
        public bool CanSitByPool => Free && Reaches(SkyDef.Pool) && CanPractise;
        public void SitByPool() { if (CanSitByPool) { Practise(Sky.PoolDensity, Sky.PoolDays); PassDays(Sky.PoolDays); } }
        public void LookFromBell()
        {
            if (!Reaches(SkyDef.Bell)) return;
            Land.Explore(PlayerPos, Sky.Sight * 2.6f);
            foreach (var p in LandMap.Ground.Points) if (!HasSeen(p.Key) && Explored(p.Value)) Heard.Add("told." + p.Key);
        }

        void DaysOfSky(int from, int to)
        {
            if (Sky == null || Goods == null || to / Sky.StockDays == from / Sky.StockDays) return;
            SpotState shelf = SpotOf(Sky.Who("anchorer"));
            if (shelf == null) return;
            foreach (string food in new[] { "heal.rice", "heal.powder" }) if (!shelf.Items.Contains(food)) shelf.Items.Add(food);
        }

        // ---- the root ----

        /// <summary>Who cut it is known, or there is nobody left to say it.</summary>
        public bool KnowsCut => Heard.Contains("sweeper_owned") || IsHeir(Sky.Who("sweeper")) && Heard.Contains("clue.skyroot");
        public bool CanTakePage => Free && Heard.Contains("sweeper_owned") && !Heard.Contains("page_given");
        public void TakePage() { if (CanTakePage && Heard.Add("page_given") && Goods != null) Gain(LastPage, "given", Sky.Who("sweeper")); }
        public bool CanSettleSky(string how) => Free && Reaches(SkyDef.Root) && !SkySettled && KnowsCut && (how == "burned" || how == "down" && (AllGiven || LettersCaught == 3 && Array.TrueForAll(Forgetters, t => LetterOf(t) >= 0 || IsHeir(Sky.Who(t)))) || how == "held" && AllRight && !IsHeir(Sky.Who("sweeper")));
        public void SettleSky(string how)
        {
            if (!CanSettleSky(how)) return;
            Heard.Add("sky_end." + how);
            if (Goods != null) Gain(how == "down" ? AnchorBelt : how == "burned" ? AshCharm : SkeinRobe, "found", null);
            TickWildFolk();
        }

        /// <summary>For automatic runs and previews only.</summary>
        public void RehearseRise() { Heard.Add("told.updraft"); if (!AtPlain) ComeTo(Place.Plain); ComeTo(Place.Sky); QiMilli = MaxQi * 1000; }
        public void RehearseEmpty() => QiMilli = 0;
        public void RehearseLetters() { for (int i = 0; i < 3; i++) Heard.Add("letter." + i); }
    }

    /// <summary>The islands in words.</summary>
    public sealed partial class GameFlow
    {
        /// <summary>What carries the player and for how long, or null on the ground.</summary>
        public string SkyLine
        {
            get
            {
                World w = World;
                if (!w.AtSky || !w.Riding) return null;
                string line = w.InStream ? T("ui.sky.stream") : Fill(T(w.OverVoid ? "ui.sky.void" : "ui.sky.over_land"), w.QiMilli / 1000 / (w.Racing ? Math.Max(1, w.Sky.RideQi / 2) : w.Sky.RideQi));
                if (w.Racing) line += "\n" + Fill(T(w.RaceDone >= w.CraneDone ? "ui.sky.race_ahead" : "ui.sky.race_behind"), w.RaceRing, w.RaceRings.Count);
                return line;
            }
        }

        void SayFromSky(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.SkyFell: Say("ui.sky.fell_" + e.Tag, 8); break;
                case EventKind.KiteFled: if (World.Heard.Add("kite_seen")) Say("ui.sky.kite_fled", 5); break;
                case EventKind.KiteCaught: Say("ui.sky.kite_caught", 7, " " + Fill(T("ui.sky.kite_count"), e.Amount)); break;
                case EventKind.CloudWarns: if (World.Heard.Add("cloud_seen")) Say("ui.sky.cloud", 5); break;
                case EventKind.RaceBegan: Say("ui.sky.race_go", 4); break;
                case EventKind.RaceEnded: Say("ui.sky.race_" + e.Tag, 7, e.Amount > 0 ? " " + Fill(T("ui.sky.race_paid"), e.Amount) : ""); break;
            }
        }

        void TouchUpdraft()
        {
            World w = World;
            w.Hear("seen.updraft");
            var list = new List<TalkOption>();
            string why = w.WhyNotRise;
            if (why == null) list.Add(new TalkOption { Text = T("ui.sky.rise"), Pick = () => { Open(GameScreen.Play); w.Rise(); if (w.AtSky) Say("ui.wild.enter.sky", 7); } });
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.mark.updraft", T("ui.sky.updraft") + "\n\n" + T(why == null ? "ui.sky.updraft_ready" : "ui.sky.updraft_" + why), list);
        }

        void TouchSky(string thing)
        {
            World w = World;
            SkyDef d = w.Sky;
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            string title = "ui.mark." + thing, body = "ui.sky." + thing, end = w.SkyDown ? "down" : w.SkyBurned ? "burned" : w.SkyHeld ? "held" : null;
            string text = T(body + ".text");
            switch (thing)
            {
                case SkyDef.Mooring:
                    if (end != null) text = T(body + "." + end);
                    Do(T("ui.sky.mooring.rest"), () => { w.RestAtMooring(); Say("ui.sky.mooring.rested", 4); });
                    break;
                case SkyDef.Letters:
                    w.Hear("saw_letters");
                    if (end != null) text = T(body + "." + end);
                    else for (int i = 0; i < 3; i++) if (w.HoldsLetter(i)) { int k = i; Do(Fill(T("ui.sky.letterhouse.read"), k + 1), () => Narrate(title, "ui.sky.letter_" + k)); }
                    break;
                case SkyDef.Cranes:
                    if (w.CanRace) Do(T("ui.sky.cranes.race"), w.BeginRace);
                    else text += "\n\n" + T("ui.sky.updraft_" + (w.WhyNotRise ?? "qi"));
                    break;
                case SkyDef.Bell:
                    Do(T("ui.sky.skybell.look"), () => { w.LookFromBell(); Narrate(title, "ui.sky.skybell.seen"); });
                    break;
                case SkyDef.Gate:
                    w.Hear("saw_rule");
                    if (end != null) text = T(body + "." + end);
                    break;
                case SkyDef.Pool:
                    if (w.CanSitByPool) Do(Fill(T("ui.sky.cloudpool.sit"), d.PoolDays), () => { w.SitByPool(); Say("ui.sky.cloudpool.sat", 5, " " + Fill(T("ui.path.progress"), w.Progress / 1000)); });
                    break;
                case SkyDef.Root:
                    w.Hear("clue.skyroot");
                    if (end != null) { text = T(body + "." + end); break; }
                    if (w.KnowsCut) text += "\n\n" + T("ui.sky.skyroot.known");
                    foreach (string how in new[] { "down", "burned", "held" })
                        if (w.CanSettleSky(how)) Do(T("ui.sky.skyroot.do_" + how), () => { w.SettleSky(how); Narrate(title, "ui.sky.skyroot.end_" + how + (how == "down" && w.AnyWrong ? "_wrong" : "")); });
                    break;
            }
            Do(T("ui.wild.leave"), () => { });
            Board(title, text, list);
        }

        string SkyTodo
        {
            get
            {
                World w = World;
                if (w.Sky == null || w.SkySettled || !w.Heard.Contains("kites_told")) return null;
                if (w.LettersCaught < 3) return Fill(T("ui.sky.todo_catch"), w.LettersCaught);
                if (w.LettersHeld > 0 && Array.Exists(VanDao.Core.World.Forgetters, t => w.LetterOf(t) < 0 && !w.IsHeir(w.Sky.Who(t)))) return Fill(T("ui.sky.todo_give"), w.LettersHeld);
                return T(w.KnowsCut ? "ui.sky.todo_root" : "ui.sky.todo_sweeper");
            }
        }

        string SkyPersonLine(string id)
        {
            World w = World;
            if (w.Sky == null || !w.Sky.People.Exists(v => v.Id == id)) return null;
            string trade = w.PersonOf(id).Def.Trade, key = "talk." + trade + ".";
            bool forgets = trade != "sweeper", wrong = forgets && w.LetterOf(trade) >= 0 && !w.IsRight(trade);
            if (w.SkyDown) return T(wrong ? "talk.sky.down_wrong" : key + "down");
            if (w.SkyBurned) return T(key + "burned");
            if (w.SkyHeld) return T(key + "held");
            if (!forgets) return T(key + (w.Heard.Contains("sweeper_owned") ? "owned" : "waiting"));
            return T(w.LetterOf(trade) < 0 ? key + "waiting" : wrong ? "talk.sky.wrong" : key + "right");
        }

        /// <summary>Which of the letters in the bag goes to whoever is asked.</summary>
        void LetterOptions(string id, List<TalkOption> list)
        {
            World w = World;
            for (int i = 0; i < 3; i++)
            {
                if (!w.HoldsLetter(i) || !w.CanGiveLetter(id)) continue;
                int k = i;
                list.Add(new TalkOption { Text = T("talk.ask.letter_" + k), Pick = () => { bool right = w.GiveLetter(k, id); SetLine(T((right ? "talk.sky.right_" : "talk.sky.wrong_") + k)); } });
            }
            list.Add(new TalkOption { Text = T("talk.ask.letter_wait"), Pick = () => SetLine(T("talk.sky.letter_wait")) });
        }

        void SkyOptions(string id, List<TalkOption> list)
        {
            World w = World;
            SkyDef d = w.Sky;
            if (d == null || w.OnRiver || topic != null) return;
            void Do(string text, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act(), next) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }
            string end = w.SkyDown ? "down" : w.SkyBurned ? "burned" : "held";
            bool heir = w.IsHeir(id);
            // Down there people have only ever seen the underside of it.
            if (id == VanDao.Core.World.FerrymanId) { if (w.AtLanding && !heir) Once(w.SkySettled, "sky_told_her", "talk.ask.sky_end", "talk.luc_nghi.sky_" + end); return; }
            if (id == w.Paths?.AbbotId) { if (!heir) Once(w.SkySettled, "sky_told_abbot", "talk.ask.sky_end", "talk.abbot.sky_" + end); return; }
            if (id == w.Plain.Who("peddler")) { if (!heir) Once(w.Realm >= Realm.Foundation && !w.HasSeen("updraft"), "told.updraft", "talk.ask.updraft", "talk.peddler.updraft"); return; }
            if (!d.People.Exists(v => v.Id == id) || heir) return;
            string trade = w.PersonOf(id).Def.Trade;
            if (trade == "anchorer")
            {
                Once(true, "sky_told", "talk.ask.sky", "talk.anchorer.sky");
                Once(!w.SkySettled, "kites_told", "talk.ask.kites", "talk.anchorer.kites");
            }
            if (Array.IndexOf(VanDao.Core.World.Forgetters, trade) >= 0 && !w.SkySettled)
            {
                if (w.CanGiveLetter(id)) Do(T("talk.ask.letter"), () => T("talk.sky.letter"), "letters");
                if (w.LetterOf(trade) < 0) Do(T("talk.ask.habit"), () => T("talk.sky.habit_" + w.HabitOf(trade)));
            }
            switch (trade)
            {
                case "anchorer": Once(true, "lairs_told.sky", "talk.ask.sky_lairs", "talk.anchorer.lairs"); break;
                case "cranekeeper": Once(true, "cranes_told", "talk.ask.cranes", "talk.cranekeeper.cranes"); break;
                case "gatechild":
                    Once(!w.SkySettled, "rule_told", "talk.ask.rule", "talk.gatechild.rule");
                    Once(!w.SkySettled && w.Heard.Contains("rule_told"), "below_told", "talk.ask.below", "talk.gatechild.below");
                    break;
                case "sweeper":
                    Once(!w.SkySettled, "shelf_told", "talk.ask.shelf", "talk.sweeper.shelf");
                    Once(!w.SkySettled && w.Heard.Contains("clue.skyroot") && w.LettersCaught > w.LettersHeld, "sweeper_owned", "talk.ask.who_cut", "talk.sweeper.owned_now");
                    if (w.CanTakePage) Do(T("talk.ask.last_form"), () => { w.TakePage(); return T("talk.sweeper.page"); });
                    break;
            }
        }
    }
}
