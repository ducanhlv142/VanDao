using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    /// <summary>Abroad: it goes its rounds. Down: beaten, and somebody has to say what comes next. Slain and Friend are for good.</summary>
    public enum GreatPhase { Abroad, Down, Slain, Friend }
    /// <summary>Fan: from where it stands. Lane: a line that stone stops. Ring: falls on the spot that was marked. Leap: a ring it lands in itself. Rise: a leap from below the water.</summary>
    public enum GreatShape { Fan, Lane, Ring, Leap, Rise }
    /// <summary>What only one of them does: goes into the grass, goes under the water, or stands in three places.</summary>
    public enum GreatTrick { Hide, Dive, Images, None, Swallow, Regrow }

    /// <summary>One blow. Near and Far say from how far away it is thought of, Again how often it follows itself once the beast is angry.</summary>
    public sealed class GreatBlow
    {
        public string Id;
        public GreatShape Shape;
        public int TelegraphMs, Damage, CooldownMs, Break, Again;
        /// <summary>Range is the length of a fan or a lane and the radius of a ring. Inner is half the width of a lane.</summary>
        public float Range, Inner, Arc, Near, Far, Push;
        /// <summary>Only once it is angry.</summary>
        public bool Angry;
    }

    /// <summary>One of the three that others keep out of the way of.</summary>
    public sealed class GreatDef
    {
        public string Id, TellerTrade, PrizeId;
        /// <summary>It does not wander: it lies in front of something and stays there.</summary>
        public bool Keeps;
        /// <summary>It never does a thing only once, angry or not.</summary>
        public bool Restless;
        public Place Land;
        public GreatTrick Trick;
        public FoeDef Foe;
        /// <summary>How far its body reaches out to meet a blade.</summary>
        public float Girth, TrickSpeed;
        public int AngryBelow, AngryRecoverMs, TrickCooldownMs, TrickMs, TrickHurt;
        public readonly List<GreatBlow> Blows = new List<GreatBlow>();
        public GreatBlow Blow(string id) => Blows.Find(b => b.Id == id);
    }

    public sealed class GreatsDef
    {
        public readonly List<GreatDef> All = new List<GreatDef>(), Keepers = new List<GreatDef>();
        public int MoveDays, Traces, HealPercent, WarnMs, CrashMs, HoldMostMs, SlainCoins, SpareCoins, Density, DensityDays, BackPercent, StrandMs, ImageQi, SeenPercent;
        public float NearAt, CloseAt, LeashGap, LeashHome, StrandSpeed, LampReach;

        public GreatDef Of(Place land) => All.Find(g => g.Land == land);
        public GreatDef Find(string id) => All.Find(g => g.Id == id) ?? Keepers.Find(g => g.Id == id);

        public static GreatsDef Parse(JsonObject o, IEnumerable<LandDef> lands)
        {
            var d = new GreatsDef();
            int Ticks(JsonObject p, string key, int min = 0) { int ms = p.Int(key, min, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            T Word<T>(JsonObject p, string key) where T : struct { string s = p.String(key); return Enum.TryParse(s, out T v) && v.ToString() == s ? v : throw new DataException(p.Where + "." + key + ": unknown value " + s); }
            foreach (bool keeps in new[] { false, true })
            foreach (object raw in o.List(keeps ? "keepers" : "beasts"))
            {
                List<GreatDef> into = keeps ? d.Keepers : d.All;
                var p = new JsonObject(raw, o.Where + (keeps ? ".keepers[" : ".beasts[") + into.Count + "]");
                var g = new GreatDef { Id = p.String("id"), Land = Word<Place>(p, "land"), Trick = Word<GreatTrick>(p, "trick"), TellerTrade = keeps ? null : p.String("teller"), Keeps = keeps, Restless = keeps && p.Has("restless") && p.Bool("restless"), PrizeId = p.String("prizeId"), Girth = p.Float("girth", 0, 2) };
                LandDef land = null;
                foreach (LandDef l in lands) if (l.Place == g.Land) land = l;
                if (land == null && !(keeps && (g.Land == Place.Mount || g.Land == Place.Nether))) throw new DataException(p.Where + ".land: is not one of the wide lands");
                if (into.Exists(x => x.Land == g.Land) || d.Find(g.Id) != null) throw new DataException(p.Where + ": one for each land");
                if (keeps != g.Trick >= GreatTrick.None) throw new DataException(p.Where + ".trick: that is not how one like that does it");
                if (!keeps && !land.People.Exists(v => v.Trade == g.TellerTrade)) throw new DataException(p.Where + ".teller: nobody is the " + g.TellerTrade);
                if (g.Trick == GreatTrick.Dive && g.Land != Place.Coast) throw new DataException(p.Where + ".trick: there is no water to go under");
                g.Foe = new FoeDef { Id = g.Id, Move = "great", Hp = p.Int("hp", 1, 100000), Speed = p.Float("speed", 0.1f, 15), Sight = p.Float("sight", 1, 20), RecoverMs = Ticks(p, "recoverMs", 10) };
                g.AngryBelow = p.Int("angryBelow", 0, 100); g.AngryRecoverMs = Ticks(p, "angryRecoverMs", 10);
                g.TrickCooldownMs = Ticks(p, "trickCooldownMs", 10); g.TrickMs = Ticks(p, "trickMs", 10); g.TrickHurt = p.Int("trickHurt", 1, 100000); g.TrickSpeed = p.Float("trickSpeed", 0.1f, 20);
                foreach (object b in p.List("blows"))
                {
                    var q = new JsonObject(b, p.Where + ".blows[" + g.Blows.Count + "]");
                    var x = new GreatBlow { Id = q.String("id"), Shape = Word<GreatShape>(q, "shape"), TelegraphMs = Ticks(q, "telegraphMs", 100), Damage = q.Int("damage", 0, 100000), CooldownMs = Ticks(q, "cooldownMs"), Range = q.Float("range", 0.3f, 15), Near = q.Float("near", 0, 15), Far = q.Float("far", 0.5f, 20) };
                    if (q.Has("inner")) x.Inner = q.Float("inner", 0.1f, 5);
                    if (q.Has("arcDegrees")) x.Arc = q.Float("arcDegrees", 1, 360);
                    if (q.Has("push")) x.Push = q.Float("push", 0, 5);
                    if (q.Has("break")) x.Break = q.Int("break", 1, 100000);
                    if (q.Has("again")) x.Again = q.Int("again", 1, 5);
                    if (q.Has("angry")) x.Angry = q.Bool("angry");
                    if (g.Blow(x.Id) != null) throw new DataException(q.Where + ".id: duplicate " + x.Id);
                    if (x.Far <= x.Near) throw new DataException(q.Where + ".far: must lie beyond near");
                    if (x.Shape == GreatShape.Fan != x.Arc > 0 || x.Shape == GreatShape.Lane != x.Inner > 0) throw new DataException(q.Where + ": a fan has an arc, a lane has an inner, nothing else has either");
                    if (x.Shape == GreatShape.Rise && g.Trick != GreatTrick.Dive) throw new DataException(q.Where + ".shape: only something that dives can rise");
                    q.Done();
                    g.Blows.Add(x);
                }
                if (g.Trick == GreatTrick.Hide && !g.Blows.Exists(b => b.Shape == GreatShape.Leap) || g.Trick == GreatTrick.Dive && !g.Blows.Exists(b => b.Shape == GreatShape.Rise)) throw new DataException(p.Where + ".blows: nothing it could come out with");
                if (!g.Blows.Exists(b => !b.Angry && b.Near == 0)) throw new DataException(p.Where + ".blows: whoever stands close is safe");
                p.Done();
                into.Add(g);
            }
            JsonObject n = o.Object("numbers");
            int N(string key, int min = 0) => n.Int(key, min, 100000);
            d.MoveDays = N("moveDays", 1); d.Traces = n.Int("traces", 1, 5); d.HealPercent = N("healPercent"); d.WarnMs = Ticks(n, "warnMs"); d.CrashMs = Ticks(n, "crashMs"); d.HoldMostMs = Ticks(n, "holdMostMs");
            d.SlainCoins = N("slainCoins"); d.SpareCoins = N("spareCoins"); d.Density = N("density"); d.DensityDays = N("densityDays"); d.BackPercent = n.Int("backPercent", 1, 100); d.StrandMs = Ticks(n, "strandMs"); d.ImageQi = N("imageQi"); d.SeenPercent = n.Int("seenPercent", 1, 100);
            d.NearAt = n.Float("nearAt", 3, 40); d.CloseAt = n.Float("closeAt", 0.5f, 10); d.LeashGap = n.Float("leashGap", 5, 60); d.LeashHome = n.Float("leashHome", 5, 100); d.StrandSpeed = n.Float("strandSpeed", 0.1f, 1); d.LampReach = n.Float("lampReach", 0.5f, 10);
            n.Done();
            o.Done();
            if (d.NearAt >= d.LeashGap) throw new DataException(o.Where + ".numbers.leashGap: it would give up before it was met");
            return d;
        }
    }

    /// <summary>Where one of them sleeps and what it leaves on the way there, in one world. Drawn apart from everything else, so nothing in an older world moves.</summary>
    public sealed class GreatMap
    {
        public const int DenCount = 3;
        public readonly List<Vec2> Dens = new List<Vec2>();
        /// <summary>By den, from where people live to where it sleeps.</summary>
        public readonly List<List<Vec2>> Traces = new List<List<Vec2>>();

        /// <summary>How often a whole land was walked through to draw this.</summary>
        public int Walks { get; private set; }

        public static GreatMap Draw(string seed, PlainMap land, LandDef def, GreatsDef all, GreatDef g, List<Vec2> taken, List<List<Vec2>> cartRoutes, float lowWater, CombatTuning tuning)
        {
            var m = new GreatMap();
            WildMap ground = land.Ground;
            var floor = new Vec2(def.Width, def.Height);
            var r = new StableRandom(seed, def.Key, "great");
            Vec2 hub = ground.Points[def.Hub];
            bool Walked(Vec2 at) { m.Walks++; return ground.AllReached(new List<Vec2> { at }, floor, tuning.PlayerRadius); }
            for (int k = 0; k < DenCount; k++)
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.995, Math.Max(0, i - 300)); // whatever is asked for, it ends
                    var at = new Vec2(5 + r.Cm(floor.X - 10), 5 + r.Cm(floor.Y - 10));
                    if (g.Trick == GreatTrick.Dive)
                    {
                        // Something still stands in its pool when the sea is out.
                        float h = land.Tide.HeightAt(at);
                        if (h < lowWater - 0.2f || h > lowWater - 0.05f) continue;
                    }
                    if (Vec2.Distance(at, hub) < Math.Max(11, 16 * slack) || m.Dens.Exists(d => Vec2.Distance(d, at) < 16 * slack)) continue;
                    bool free = true;
                    foreach (LandmarkDef l in def.Landmarks) free &= Vec2.Distance(ground.Points[l.Id], at) >= Math.Max(2.6f, l.Clear + 3 * slack);
                    foreach (Vec2 p in ground.Gates.Values) free &= Vec2.Distance(p, at) >= Math.Max(2.6f, 9 * slack);
                    // Neither would do the other any good: an ox on its way, and something with an appetite.
                    foreach (List<Vec2> cart in cartRoutes) for (int p = 1; free && p < cart.Count; p++) free &= Geometry.DistancePointSegment(at, cart[p - 1], cart[p]) >= 9 * slack;
                    if (!free || land.Lairs.Exists(l => Vec2.Distance(l.at, at) < Math.Max(5.2f, 10 * slack)) || taken.Exists(p => Vec2.Distance(p, at) < Math.Max(2.6f, 4 * slack))) continue;
                    if (ground.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.6f + 1.4f * slack) || !Walked(at)) continue;
                    m.Dens.Add(at);
                    break;
                }
            foreach (Vec2 den in m.Dens)
            {
                var way = new List<Vec2>();
                for (int n = 0; n < all.Traces; n++)
                {
                    Vec2 along = hub + (den - hub) * (0.34f + 0.5f * n / Math.Max(1, all.Traces - 1));
                    for (int i = 0; ; i++)
                    {
                        float wide = 6 + Math.Min(30, i * 0.02f);
                        var at = new Vec2((float)(along.X - wide / 2) + r.Cm(wide), (float)(along.Y - wide / 2) + r.Cm(wide));
                        if (at.X < 1.5f || at.Y < 1.5f || at.X > floor.X - 1.5f || at.Y > floor.Y - 1.5f) continue;
                        if (land.Tide != null && land.Tide.HeightAt(at) < lowWater + 0.05f) continue; // the sea would have washed it out
                        if (taken.Exists(p => Vec2.Distance(p, at) < 2) || way.Exists(p => Vec2.Distance(p, at) < 3) || land.Lairs.Exists(l => Vec2.Distance(l.at, at) < 6)) continue;
                        bool free = true;
                        foreach (Vec2 p in ground.Points.Values) free &= Vec2.Distance(p, at) >= 2.6f;
                        foreach (Vec2 p in ground.Gates.Values) free &= Vec2.Distance(p, at) >= 2.6f;
                        if (!free || ground.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.8f) || !Walked(at)) continue;
                        way.Add(at);
                        break;
                    }
                }
                m.Traces.Add(way);
            }
            return m;
        }
    }

    /// <summary>What has become of one of them.</summary>
    public sealed class GreatState
    {
        public readonly GreatDef Def;
        public GreatPhase Phase { get; internal set; }
        /// <summary>What it has left. A wound stays until days have passed.</summary>
        public int Hp { get; internal set; }
        /// <summary>Where it lies while it is down.</summary>
        public Vec2 At { get; internal set; }
        /// <summary>The day it went down, or the day it ended. -1 before.</summary>
        public int Day { get; internal set; } = -1;
        /// <summary>Which of its rounds the player is following, and how many of the marks they have read. The next one is known, too.</summary>
        internal int Run = -1, Read;
        public GreatState(GreatDef def) { Def = def; Hp = def.Foe.Hp; }
    }

    /// <summary>
    /// Three beasts that own their land. They stand in the shade's place like everything else that fights, so every art of the player works on them.
    /// Nobody has to fight them, anybody can run, and what they have lost they do not get back at once.
    /// </summary>
    public sealed partial class World
    {
        public GreatsDef Greats => Goods == null ? null : Wilds?.Greats;
        readonly Dictionary<string, GreatState> greatStates = new Dictionary<string, GreatState>();
        readonly Dictionary<Place, (PlainMap land, GreatMap map, int run, int den)> greatMaps = new Dictionary<Place, (PlainMap, GreatMap, int, int)>();

        public GreatState GreatOf(string id)
        {
            if (greatStates.TryGetValue(id, out GreatState s)) return s;
            return greatStates[id] = new GreatState(Greats.Find(id));
        }
        /// <summary>The one that owns this land, or null where nobody does.</summary>
        public GreatState GreatIn(Place land) => Greats?.Of(land) is GreatDef d ? GreatOf(d.Id) : null;
        public GreatState GreatHere => InLand ? GreatIn(Place) : null;
        public bool IsFriendOf(Place land) => GreatIn(land)?.Phase == GreatPhase.Friend;
        bool IsSlainIn(Place land) => GreatIn(land)?.Phase == GreatPhase.Slain;

        /// <summary>The one that is being fought, wherever it belongs.</summary>
        public GreatState Fought => FightsGreat ? GreatOf(beast.Id) : null;
        Vec2 DenOf(GreatState g) => g.Def.Keeps ? WardSpot(g.Def.Land) : GreatDen(g.Def.Land);

        public GreatMap GreatMapOf(Place land)
        {
            PlainMap ground = MapOf(StateOf(land));
            if (greatMaps.TryGetValue(land, out var known) && ReferenceEquals(known.land, ground)) return known.map;
            var taken = new List<Vec2>(ground.Ground.Nooks);
            taken.AddRange(VeinOf(land).Eyes);
            HerbMap herbs = HerbsOf(land);
            foreach (var b in herbs.Beds) taken.Add(b.at);
            taken.Add(herbs.Furnace);
            var roads = new List<List<Vec2>>(); // all of them: which goods are on the cart today must not move a den
            if (land == Place.Plain && Carting != null) { taken.Add(CampAt); roads.AddRange(CartRoutes); }
            GreatMap m = GreatMap.Draw(Seed, ground, StateOf(land).Def, Greats, Greats.Of(land), taken, roads, Coast.LowWater, Tuning);
            greatMaps[land] = (ground, m, -1, 0);
            return m;
        }

        // ---- following it ----

        int GreatRun => Day / Greats.MoveDays;
        /// <summary>It moves on every few days, and which of its three places comes next is this world's own.</summary>
        int DenNow(Place land)
        {
            GreatMapOf(land);
            var known = greatMaps[land];
            if (known.run != GreatRun) greatMaps[land] = known = (known.land, known.map, GreatRun, Fate("great." + Greats.Of(land).Id + "." + GreatRun, GreatMap.DenCount));
            return known.den;
        }
        public Vec2 GreatDen(Place land) => GreatMapOf(land).Dens[DenNow(land)];
        List<Vec2> TracesNow(Place land) => GreatMapOf(land).Traces[DenNow(land)];
        bool Follows(GreatState g) => g.Phase == GreatPhase.Abroad && g.Run == GreatRun;
        /// <summary>How many of its marks have been read this time round. -1 when nobody has said where to begin.</summary>
        public int TracesRead(Place land) => GreatIn(land) is GreatState g && Follows(g) ? g.Read : -1;
        public int GreatMovesIn => Greats.MoveDays - Day % Greats.MoveDays;
        /// <summary>The marks that lie about in this land now, in order. None when it has none to leave.</summary>
        public List<Vec2> GreatTraces(Place land) => GreatIn(land)?.Phase == GreatPhase.Abroad ? TracesNow(land) : new List<Vec2>();
        /// <summary>Where the player should look next, once they follow it: a mark, or the place where it sleeps.</summary>
        public Vec2? GreatNext(Place land)
        {
            int read = TracesRead(land);
            return read < 0 ? (Vec2?)null : read < Greats.Traces ? TracesNow(land)[read] : GreatDen(land);
        }
        public bool KnowsDen(Place land) => TracesRead(land) >= Greats.Traces;

        void Follow(GreatState g, int read)
        {
            if (g.Run != GreatRun) { g.Run = GreatRun; g.Read = 0; }
            g.Read = Math.Max(g.Read, read);
            Heard.Add("great_known." + g.Def.Id);
        }

        /// <summary>One mark at one's feet. It says where the next one lies, whichever of them it is.</summary>
        public void ReadTrace(int i)
        {
            if (!Reaches("trace." + i.ToString(CultureInfo.InvariantCulture))) return;
            Follow(GreatHere, i + 1);
        }

        public bool KnowsGreat(string id) => Heard.Contains("great_known." + id);
        public bool TellsOfGreat(string who, out GreatState g)
        {
            g = LandOf(who) is LandDef land ? GreatIn(land.Place) : null;
            return g != null && PersonOf(who).Def.Trade == g.Def.TellerTrade;
        }
        public bool CanAskGreat(string who) => Free && TellsOfGreat(who, out GreatState g) && g.Phase == GreatPhase.Abroad && !Follows(g);
        public void AskGreat(string who) { if (CanAskGreat(who) && TellsOfGreat(who, out GreatState g)) Follow(g, 0); }
        public bool CanReportGreat(string who) => Free && TellsOfGreat(who, out GreatState g) && g.Phase >= GreatPhase.Slain && !Heard.Contains("great_told." + g.Def.Id);
        public void ReportGreat(string who)
        {
            if (!CanReportGreat(who) || !TellsOfGreat(who, out GreatState g)) return;
            Heard.Add("great_told." + g.Def.Id);
            Coins += g.Phase == GreatPhase.Slain ? Greats.SlainCoins : Greats.SpareCoins;
        }

        void DaysOfGreats(int from, int to)
        {
            if (Greats == null) return;
            foreach (GreatState g in greatStates.Values)
            {
                // Something always comes to lie there again.
                if (g.Def.Keeps && g.Phase == GreatPhase.Slain && to - g.Day >= Beasts.Fauna.KeeperDays) { g.Phase = GreatPhase.Abroad; g.Hp = g.Def.Foe.Hp; g.Day = -1; }
                if (g.Def.Keeps && g.Phase == GreatPhase.Abroad) g.Hp = g.Def.Foe.Hp;
                if (g.Phase >= GreatPhase.Slain) continue;
                if (g.Def.Keeps) continue;
                // Whoever leaves it lying has decided nothing. It gets up by itself.
                if (g.Phase == GreatPhase.Down && to > g.Day) { g.Phase = GreatPhase.Abroad; g.Hp = Math.Max(1, g.Def.Foe.Hp * Greats.BackPercent / 100); }
                if (g.Phase == GreatPhase.Abroad) g.Hp = (int)Math.Min(g.Def.Foe.Hp, g.Hp + (long)(to - from) * Greats.HealPercent * g.Def.Foe.Hp / 100);
            }
        }

        void ReachForGreat(Action<string, Vec2> tryThing)
        {
            if (Greats == null || RaidOn || !(GreatHere is GreatState g)) return;
            if (g.Phase == GreatPhase.Down) tryThing("great", g.At);
            if (g.Phase != GreatPhase.Abroad) return;
            List<Vec2> traces = TracesNow(Place);
            for (int i = 0; i < traces.Count; i++) tryThing("trace." + i.ToString(CultureInfo.InvariantCulture), traces[i]);
        }

        // ---- meeting it ----

        public bool FightsGreat => beast != null && beast.Move == "great";
        /// <summary>The blow that is coming, or the last one.</summary>
        public GreatBlow GreatBlow { get; private set; }
        /// <summary>In the grass or under the water: nowhere to be seen, but something moves.</summary>
        public bool GreatHidden { get; private set; }
        public bool GreatUnder => GreatHidden && FightsGreat && Fought.Def.Trick == GreatTrick.Dive;
        /// <summary>Out of the water for too long.</summary>
        public bool GreatStranded { get; private set; }
        public bool GreatAngry => FightsGreat && ShadeHp * 100 <= Fought.Def.AngryBelow * beast.Hp;
        /// <summary>Where the other two stand. They do everything it does and it means nothing.</summary>
        public readonly List<Vec2> Images = new List<Vec2>();
        readonly List<float> imageTurns = new List<float>();
        float FoeGirth => FightsGreat ? Fought.Def.Girth : 0;

        readonly Dictionary<string, long> blowReadyMs = new Dictionary<string, long>(), blowUsedMs = new Dictionary<string, long>();
        long trickReadyMs, imagesUntilMs;
        int noticedMs, hiddenMs, rustleMs, dryMs, painSinceTrick, painInBlow, againLeft, nearRun = -1, keeperNearDay = -1, pullMs;
        bool followUp;
        Vec2 greatGoal;

        /// <summary>The town's one comes out when the lamps are lit, and what lives in the water is not seen while the sea lies on its bed.</summary>
        public bool GreatIsHome => GreatHere is GreatState g && g.Phase == GreatPhase.Abroad && (!InTown || Hour != TownHour.Day) && !IsSunk(GreatDen(Place));

        /// <summary>Part of TickLairs. True when it takes the place of whatever else could be awake here.</summary>
        bool TickDen(float nearestLair)
        {
            if (Greats == null) return false;
            GreatState g = GreatIsHome ? GreatHere : null, kept = Beasts != null && KeeperHere is GreatState k && k.Phase == GreatPhase.Abroad ? k : null;
            if (kept != null && (g == null || Vec2.Distance(WardSpot(Place), PlayerPos) < Vec2.Distance(GreatDen(Place), PlayerPos))) g = kept;
            float d = g != null ? Vec2.Distance(DenOf(g), PlayerPos) : float.MaxValue;
            if (d > Greats.NearAt || d >= nearestLair) { if (FightsGreat) LeaveLair(); return false; }
            if (Fought == g && (Hunted || Vec2.Distance(ShadePos, DenOf(g)) < 0.01f)) return true;
            LeaveLair();
            beast = g.Def.Foe;
            ShadeHp = g.Hp;
            ShadePos = DenOf(g);
            ShadeFacing = new Vec2(-1, 0);
            Forget();
            SetShade(ShadePhase.Idle);
            if (g.Def.Keeps ? keeperNearDay != Day : nearRun != GreatRun) { if (g.Def.Keeps) keeperNearDay = Day; else nearRun = GreatRun; Emit(EventKind.GreatNear, ShadePos, 0, g.Def.Id); }
            return true;
        }

        void Forget()
        {
            GreatBlow = null;
            GreatHidden = GreatStranded = followUp = false;
            Images.Clear(); imageTurns.Clear();
            blowReadyMs.Clear(); blowUsedMs.Clear();
            pullMs = noticedMs = hiddenMs = rustleMs = dryMs = painSinceTrick = painInBlow = againLeft = 0;
            trickReadyMs = TimeMs + 4000;
        }

        bool GreatGivesUp()
        {
            if (Shade != ShadePhase.Chase && Shade != ShadePhase.Idle) return false;
            return Vec2.Distance(PlayerPos, ShadePos) > Greats.LeashGap || Vec2.Distance(ShadePos, DenOf(Fought)) > Greats.LeashHome || InTown && Hour == TownHour.Day;
        }

        void TickGreat()
        {
            GreatState g = Fought;
            GreatDef d = g.Def;
            Vec2 to = PlayerPos - ShadePos;
            float gap = to.Length;
            bool clear = LineClear(ShadePos, PlayerPos);
            TickStrand(d);
            TickImages(d);
            switch (Shade)
            {
                case ShadePhase.Idle:
                    if (Riding || !PlayerAlive || !clear || gap > beast.Sight) { noticedMs = Math.Max(0, noticedMs - TickMs); break; }
                    if (noticedMs == 0) Emit(EventKind.GreatWarns, ShadePos, 0, d.Id);
                    noticedMs += gap <= Greats.CloseAt ? TickMs * 6 : TickMs; // whoever is quick is there before it has made up its mind
                    ShadeFacing = to.NormalizedOr(ShadeFacing);
                    if (noticedMs >= Greats.WarnMs) WakeBeast();
                    break;
                case ShadePhase.Chase:
                    if (!PlayerAlive) break;
                    if (GreatHidden) { TickHidden(d); break; }
                    if (pullMs > 0) { if (d.Trick == GreatTrick.Swallow) TickSwallow(d, to, gap, clear); else TickRegrow(d); break; }
                    if (ShadeElapsedMs < 150 || TryTrick(d, gap, clear) || TryBlow(d, gap, clear)) break;
                    GoFor(d, gap, clear);
                    break;
                case ShadePhase.Telegraph:
                    if (ShadeElapsedMs >= GreatBlow.TelegraphMs) GreatStrikes(d);
                    break;
                case ShadePhase.Recover:
                    if (followUp && ShadeElapsedMs >= 200 && !FoeHeld) { followUp = false; Raise(GreatBlow); break; }
                    if (ShadeElapsedMs >= (GreatAngry ? d.AngryRecoverMs : beast.RecoverMs) && !FoeHeld) SetShade(ShadePhase.Chase);
                    break;
            }
            if (FightsGreat) g.Hp = Math.Max(1, ShadeHp);
        }

        // ---- what each of them does and the others do not ----

        void TickStrand(GreatDef d)
        {
            if (d.Trick != GreatTrick.Dive) return;
            if (DepthAt(ShadePos) > 0) { dryMs = 0; GreatStranded = false; return; }
            dryMs = Math.Min(Greats.StrandMs, dryMs + TickMs);
            if (GreatStranded || dryMs < Greats.StrandMs || Shade == ShadePhase.Idle) return;
            GreatStranded = true;
            Emit(EventKind.GreatTricks, ShadePos, 0, "strand");
        }

        /// <summary>Lamps on the street the town lights at night. An image is made of the same light and cannot stand next to one.</summary>
        bool ByLamp(Vec2 at)
        {
            if (!InTown) return false;
            PlainMap m = LandMap;
            for (int i = 0; i < m.Ground.Solid.Count && i < m.Props.Count; i++) if (m.Props[i] == "town_lantern" && Vec2.Distance(m.Ground.Solid[i].Position, at) <= Greats.LampReach) return true;
            return false;
        }

        static Vec2 Turned(Vec2 v, float by) { float c = (float)Math.Cos(by), s = (float)Math.Sin(by); return new Vec2(v.X * c - v.Y * s, v.X * s + v.Y * c); }
        Vec2 ImageAt(float turn) => Resolve(PlayerPos + Turned(ShadePos - PlayerPos, turn), Tuning.DuelistRadius);

        void TickImages(GreatDef d)
        {
            if (Images.Count == 0) return;
            if (TimeMs >= imagesUntilMs) { Images.Clear(); imageTurns.Clear(); return; }
            for (int i = Images.Count - 1; i >= 0; i--)
            {
                // While its arm is up an image stands as still as the one it is of.
                if (Shade == ShadePhase.Chase) { Vec2 goal = ImageAt(imageTurns[i]), way = goal - Images[i]; Images[i] += way.NormalizedOr(Vec2.Zero) * Math.Min(way.Length, d.Foe.Speed * 1.6f * Dt); }
                if (!ByLamp(Images[i])) continue;
                Emit(EventKind.GreatTricks, Images[i], 0, "faded");
                Images.RemoveAt(i); imageTurns.RemoveAt(i);
            }
        }

        /// <summary>Where the blow of an image seems to fall.</summary>
        public Vec2 ImageAim(int i) { Vec2 to = PlayerPos - Images[i]; return PlayerPos + new Vec2(-to.Y, to.X).NormalizedOr(new Vec2(1, 0)) * (i % 2 == 0 ? 1.9f : -1.9f); }

        /// <summary>A blade through the air. It costs whoever swung it.</summary>
        void StrikeImages(Func<Vec2, bool> reaches)
        {
            for (int i = Images.Count - 1; i >= 0; i--)
            {
                if (!reaches(Images[i])) continue;
                Emit(EventKind.GreatTricks, Images[i], 0, "image");
                Images.RemoveAt(i); imageTurns.RemoveAt(i);
                QiMilli = Math.Max(0, QiMilli - Greats.ImageQi * 1000);
            }
        }

        bool TryTrick(GreatDef d, float gap, bool clear)
        {
            if (TimeMs < trickReadyMs || FoeRooted) return false;
            if (d.Trick < GreatTrick.None && painSinceTrick < d.TrickHurt && !(d.Trick == GreatTrick.Hide && gap > 6 && clear)) return false;
            switch (d.Trick)
            {
                case GreatTrick.None: return false;
                case GreatTrick.Swallow:
                case GreatTrick.Regrow:
                    if (d.Trick == GreatTrick.Regrow && ShadeHp > beast.Hp * 3 / 4) return false;
                    pullMs = TickMs;
                    painInBlow = 0;
                    break;
                case GreatTrick.Images:
                    if (ByLamp(ShadePos)) return false;
                    Images.Clear(); imageTurns.Clear();
                    foreach (float turn in new[] { 2.1f, -2.1f }) { imageTurns.Add(turn); Images.Add(ShadePos); }
                    imagesUntilMs = TimeMs + d.TrickMs;
                    break;
                case GreatTrick.Dive when DepthAt(ShadePos) <= 0.02f || DepthAt(PlayerPos) <= 0.02f: return false; // no deeper than the water
                default:
                    GreatHidden = true;
                    hiddenMs = rustleMs = 0;
                    break;
            }
            painSinceTrick = 0;
            trickReadyMs = TimeMs + d.TrickCooldownMs;
            Emit(EventKind.GreatTricks, ShadePos, 0, d.Trick.ToString().ToLowerInvariant());
            return true;
        }

        /// <summary>For whoever draws it: how long it has been drawing everything in, or growing what was cut, 0 to 1. 0 when it does neither.</summary>
        public float GreatPulls01 => FightsGreat && pullMs > 0 ? Math.Min(1, pullMs / (float)Fought.Def.TrickMs) : 0;

        /// <summary>It breathes in. Stone holds, running helps, and whoever is still there at the end is a mouthful.</summary>
        void TickSwallow(GreatDef d, Vec2 to, float gap, bool clear)
        {
            pullMs += TickMs;
            if (pullMs % 400 == 0) Emit(EventKind.KeeperPulls, ShadePos, 0, d.Id);
            if (pullMs < d.TrickMs / 2) ShadeFacing = to.NormalizedOr(ShadeFacing);
            if (clear && gap > 0.9f && gap < 8 && !PlayerInvulnerable) PlayerPos = Resolve(PlayerPos - to.NormalizedOr(Vec2.Zero) * (d.TrickSpeed * Dt), Tuning.PlayerRadius);
            if (painInBlow >= d.TrickHurt) { pullMs = 0; Emit(EventKind.GreatTricks, ShadePos, 0, "choked"); StaggerGreat(Greats.CrashMs); return; }
            if (pullMs < d.TrickMs) return;
            pullMs = 0;
            if (clear && gap < 2.2f && !PlayerInvulnerable) { LastBlow = "swallow"; DamagePlayer(d.Blows[0].Damage * 3 / 2, "great.swallow"); if (Hunted && FightsGreat) SetShade(ShadePhase.Recover); return; }
            if (gap < 2.6f && PlayerInvulnerable) Evaded();
            Emit(EventKind.GreatTricks, ShadePos, 0, "empty"); // a mouth full of nothing
            StaggerGreat(Greats.CrashMs);
        }

        /// <summary>Two for each that was cut, unless somebody does not let it.</summary>
        void TickRegrow(GreatDef d)
        {
            pullMs += TickMs;
            if (painInBlow >= d.TrickHurt) { pullMs = 0; Emit(EventKind.GreatTricks, ShadePos, 0, "seared"); StaggerGreat(Greats.CrashMs); return; }
            if (pullMs % 400 == 0) { ShadeHp = Math.Min(beast.Hp, ShadeHp + beast.Hp / 100); Emit(EventKind.KeeperGrows, ShadePos, 0, d.Id); }
            if (pullMs >= d.TrickMs) { pullMs = 0; SetShade(ShadePhase.Chase); }
        }

        /// <summary>Round behind the player through the grass, or straight under their feet.</summary>
        void TickHidden(GreatDef d)
        {
            bool dive = d.Trick == GreatTrick.Dive;
            if (hiddenMs % 300 == 0) greatGoal = dive ? PlayerPos : Resolve(PlayerPos - PlayerFacing * 4.2f, Tuning.DuelistRadius);
            hiddenMs += TickMs;
            if ((rustleMs += TickMs) >= 240) { rustleMs = 0; Emit(EventKind.Rustle, ShadePos, 0, dive ? "water" : "grass"); }
            Vec2 facing = ShadeFacing, next = FoeStep(ShadePos, greatGoal, d.TrickSpeed * Dt, Tuning.DuelistRadius, ref facing);
            bool stuck = dive && DepthAt(next) <= 0.02f;
            if (!stuck) { ShadePos = next; ShadeFacing = facing; }
            if (hiddenMs < 700 || !stuck && hiddenMs < d.TrickMs && Vec2.Distance(ShadePos, greatGoal) > 0.5f) return;
            if (dive && DepthAt(PlayerPos) <= 0.02f) { GreatHidden = false; return; } // nobody is in the water any more
            GreatHidden = dive; // what comes from below is not there until it is there
            Raise(d.Blows.Find(b => b.Shape == (dive ? GreatShape.Rise : GreatShape.Leap)));
        }

        void BreakCover(string how)
        {
            GreatHidden = false;
            Emit(EventKind.GreatTricks, ShadePos, 0, how);
            StaggerGreat(Greats.HoldMostMs);
        }

        void StaggerGreat(int ms) { followUp = false; againLeft = 0; SetShade(ShadePhase.Recover); foeHeldUntilMs = Math.Max(foeHeldUntilMs, TimeMs + ms); Emit(EventKind.FoeHeld, ShadePos, ms); }

        // ---- blows ----

        bool TryBlow(GreatDef d, float gap, bool clear)
        {
            GreatBlow best = null;
            long oldest = long.MaxValue;
            foreach (GreatBlow b in d.Blows)
            {
                if (b.Shape == GreatShape.Rise || b.Angry && !GreatAngry || gap < b.Near || gap > b.Far) continue;
                if (!clear && b.Shape != GreatShape.Leap) continue; // it jumps at whatever it knows is there, stone or no stone
                if (blowReadyMs.TryGetValue(b.Id, out long at) && TimeMs < at) continue;
                long used = blowUsedMs.TryGetValue(b.Id, out long then) ? then : -1;
                if (used < oldest) { oldest = used; best = b; }
            }
            if (best == null) return false;
            againLeft = GreatAngry || d.Restless ? best.Again : 0;
            Raise(best);
            return true;
        }

        void Raise(GreatBlow b)
        {
            GreatBlow = b;
            painInBlow = 0;
            blowUsedMs[b.Id] = TimeMs;
            ShadeFacing = (PlayerPos - ShadePos).NormalizedOr(ShadeFacing);
            ShadeAim = PlayerPos;
            SetShade(ShadePhase.Telegraph);
            Emit(EventKind.ShadeRaised, ShadePos, b.TelegraphMs, b.Id);
        }

        void GreatStrikes(GreatDef d)
        {
            GreatBlow b = GreatBlow;
            blowReadyMs[b.Id] = TimeMs + b.CooldownMs;
            GreatHidden = false;
            Vec2 from = ShadePos;
            bool hit = false, crashed = false;
            switch (b.Shape)
            {
                case GreatShape.Fan:
                    hit = Geometry.InArc(from, ShadeFacing, b.Range, b.Arc, PlayerPos) && LineClear(from, PlayerPos);
                    break;
                case GreatShape.Lane:
                    hit = Geometry.DistancePointSegment(PlayerPos, from, from + ShadeFacing * b.Range) <= b.Inner + Tuning.PlayerRadius && LineClear(from, PlayerPos);
                    break;
                case GreatShape.Leap:
                    // Straight there, and into whatever stands between.
                    float far = Vec2.Distance(from, ShadeAim);
                    Vec2 way = (ShadeAim - from).NormalizedOr(ShadeFacing);
                    foreach (Column c in Columns)
                    {
                        if (Geometry.DistancePointSegment(c.Position, from, from + way * far) >= c.Radius + 0.1f) continue;
                        far = Math.Max(0, Math.Min(far, Vec2.Dot(c.Position - from, way) - c.Radius - Tuning.DuelistRadius));
                        crashed = true;
                    }
                    ShadePos = Resolve(from + way * far, Tuning.DuelistRadius);
                    hit = !crashed && Vec2.Distance(ShadePos, PlayerPos) <= b.Range;
                    break;
                default:
                    if (b.Shape == GreatShape.Rise) ShadePos = Resolve(ShadeAim, Tuning.DuelistRadius);
                    hit = Vec2.Distance(ShadeAim, PlayerPos) <= b.Range;
                    break;
            }
            Emit(EventKind.ShadeStruck, b.Shape == GreatShape.Fan || b.Shape == GreatShape.Lane ? from : ShadeAim, 0, b.Id);
            SetShade(ShadePhase.Recover);
            if (b.Shape == GreatShape.Fan) CutIce(from, ShadeFacing, b.Range, b.Arc, false);
            if (crashed) { Emit(EventKind.GreatTricks, ShadePos, 0, "crash"); StaggerGreat(Greats.CrashMs); return; }
            if (hit) GreatHits(d, b);
            if (!Hunted || !FightsGreat || againLeft <= 0) return;
            againLeft--;
            followUp = true;
        }

        void GreatHits(GreatDef d, GreatBlow b)
        {
            if (PlayerInvulnerable) { Evaded(); return; }
            LastBlow = b.Id;
            DamagePlayer(b.Damage, "great." + b.Id);
            if (b.Push <= 0 || !Hunted || !FightsGreat || !PlayerAlive) return;
            Vec2 way = (PlayerPos - ShadePos).NormalizedOr(ShadeFacing);
            for (int i = 0; i < 10; i++) PlayerPos = Resolve(PlayerPos + way * (b.Push / 10), Tuning.PlayerRadius); // step by step, so nobody is thrown through a tree
        }

        void GoFor(GreatDef d, float gap, bool clear)
        {
            Vec2 goal = PlayerPos, facing = ShadeFacing;
            float speed = beast.Speed * (GreatStranded ? Greats.StrandSpeed : 1);
            if (d.Trick == GreatTrick.Dive && Pool(gap) is Vec2 pool) goal = pool;
            else if (gap < 1 && clear) { ShadeFacing = (PlayerPos - ShadePos).NormalizedOr(ShadeFacing); return; }
            if (Vec2.Distance(goal, ShadePos) < 0.15f) { ShadeFacing = (PlayerPos - ShadePos).NormalizedOr(ShadeFacing); return; }
            ShadePos = FoeStep(ShadePos, goal, speed * FoeLimp * Dt, Tuning.DuelistRadius, ref facing);
            ShadeFacing = facing;
        }

        /// <summary>The water nearest to the player that it can still spit from. Null when it has to come out.</summary>
        Vec2? Pool(float gap)
        {
            Vec2? best = null;
            float score = float.MaxValue;
            void Try(Vec2 at)
            {
                float d = Vec2.Distance(at, PlayerPos);
                if (d > 6.5f || DepthAt(at) <= 0.02f || at.X < 1 || at.Y < 1 || at.X > Floor.X - 1 || at.Y > Floor.Y - 1) return;
                float s = d + 0.4f * Vec2.Distance(at, ShadePos);
                if (s < score) { score = s; best = at; }
            }
            Try(PlayerPos);
            if (best != null) return gap < 1 ? ShadePos : best;
            for (int ring = 1; ring <= 6; ring++) for (int k = 0; k < 12; k++) { double a = k * Math.PI / 6; Try(PlayerPos + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * ring); }
            return best;
        }

        // ---- being hurt ----

        int GreatFeels(int amount)
        {
            if (GreatUnder) return 0;
            if (Shade == ShadePhase.Idle) return amount * 2; // it was asleep
            return GreatHidden || GreatStranded ? amount * 3 / 2 : amount;
        }

        void GreatHurt(int amount, bool asleep)
        {
            Fought.Hp = Math.Max(1, ShadeHp);
            if (Images.Count > 0)
            {
                Images.Clear(); imageTurns.Clear();
                BreakCover("found");
                return;
            }
            if (GreatHidden) { BreakCover("caught"); return; }
            if (asleep) { StaggerGreat(Greats.HoldMostMs); return; }
            painSinceTrick += amount;
            if (pullMs > 0) { painInBlow += amount; return; }
            if (Shade != ShadePhase.Telegraph || GreatBlow.Break == 0 || (painInBlow += amount) < GreatBlow.Break) return;
            blowReadyMs[GreatBlow.Id] = TimeMs + GreatBlow.CooldownMs;
            Emit(EventKind.GreatTricks, ShadePos, 0, "broken");
            StaggerGreat(Greats.HoldMostMs * 2);
        }

        // ---- how it ends ----

        void GreatFalls(FoeDef fallen)
        {
            GreatState g = GreatOf(fallen.Id);
            Vec2 at = ShadePos;
            EndTrial();
            lair = -1;
            Forget();
            g.Phase = GreatPhase.Down;
            g.Hp = 1;
            g.At = at;
            g.Day = Day;
            Emit(EventKind.TrialEnded, at, 0, g.Def.Keeps ? "keeper_down" : "great_down");
        }

        public bool CanSettleGreat => InLand && PlayerAlive && !InTrial && GreatHere is GreatState g && g.Phase == GreatPhase.Down;

        /// <summary>Slain: what it was goes into whoever did it, and the small beasts are nobody's any more. Spared: it does not forget either.</summary>
        public void SettleGreat(bool slay)
        {
            if (!CanSettleGreat) return;
            GreatState g = GreatHere;
            g.Phase = slay ? GreatPhase.Slain : GreatPhase.Friend;
            g.Day = Day;
            Heard.Add("great_known." + g.Def.Id);
            if (!slay) { g.Hp = g.Def.Foe.Hp; return; }
            Gain(g.Def.PrizeId, "body", null);
            if (CanGrow && Progress < FullProgress) Practise(Greats.Density, Greats.DensityDays, 100, "fight");
            QiMilli = MaxQi * 1000;
        }

        internal IEnumerable<GreatState> KnownGreats() { foreach (GreatDef d in Greats.All) yield return GreatOf(d.Id); foreach (GreatDef d in Greats.Keepers) yield return GreatOf(d.Id); }

        /// <summary>For the tests and the automatic run: stand where it is about to be met, at an hour when it is there.</summary>
        public void RehearseGreat(float away)
        {
            for (int i = 0; i < LandMap.Lairs.Count; i++) LairDays[i] = Day;
            if (AtCoast) TideMs = 0;
            if (InTown) TownMs = Town.HourMs[0] + Town.HourMs[1];
            Vec2 den = GreatDen(Place);
            for (int k = 0; k < 16; k++)
            {
                Vec2 at = den + Turned(new Vec2(away, 0), k * 0.3927f);
                if (at.X < 1 || at.Y < 1 || at.X > Floor.X - 1 || at.Y > Floor.Y - 1 || !LineClear(at, den) || IsSunk(at)) continue;
                PlayerPos = Resolve(at, Tuning.PlayerRadius);
                return;
            }
            PlayerPos = Resolve(den + new Vec2(-away, 0), Tuning.PlayerRadius);
        }
        public void RehearseWound(int hp) { if (FightsGreat) { ShadeHp = Math.Min(ShadeHp, hp); Fought.Hp = ShadeHp; } }
        public void RehearseBlow(string id) { if (FightsGreat && Fought.Def.Blow(id) is GreatBlow b) { GreatHidden = b.Shape == GreatShape.Rise; Raise(b); } }
        public void RehearseTrick() { if (!FightsGreat) return; painSinceTrick = 100000; trickReadyMs = TimeMs; SetShade(ShadePhase.Chase); }
        public void RehearseTrace(int i) => PlayerPos = Resolve(TracesNow(Place)[i], Tuning.PlayerRadius);
    }

    /// <summary>What is said about them, and by whom.</summary>
    public sealed partial class GameFlow
    {
        static bool IsGreatThing(string thing) => thing == "great" || thing.StartsWith("trace.", StringComparison.Ordinal);
        string GreatPrompt(string thing) => T(thing == "great" ? "ui.prompt.great" : "ui.prompt.trace");
        string GreatName(string id) => T((World.KnowsGreat(id) ? "ui.foe." : "ui.great.unknown.") + id);

        void TouchGreat(string thing)
        {
            World w = World;
            GreatState g = w.GreatHere;
            if (thing == "great") { OpenGreat(null); return; }
            int i = thing[6] - '0';
            w.ReadTrace(i);
            Say("ui.great." + g.Def.Id + ".trace_" + Math.Min(i, 2), 9, " " + Fill(T(w.KnowsDen(w.Place) ? "ui.great.den" : "ui.great.next"), T("ui.dir." + w.DirectionTo(w.GreatNext(w.Place).Value))));
        }

        void OpenGreat(string told)
        {
            World w = World;
            string id = w.GreatHere.Def.Id, key = "ui.great." + id;
            var list = new List<TalkOption>
            {
                new TalkOption { Text = T(key + ".do_end"), Pick = () => { w.SettleGreat(true); Narrate("ui.foe." + id, key + ".ended"); } },
                new TalkOption { Text = T(key + ".do_spare"), Pick = () => { w.SettleGreat(false); Narrate("ui.foe." + id, key + ".spared"); } },
                new TalkOption { Text = T("ui.great.do_later"), Pick = () => Open(GameScreen.Play) }
            };
            Board("ui.foe." + id, T(key + ".down") + "\n\n" + T(key + ".choice"), list);
        }

        void SayFromGreat(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.GreatNear: Say("ui.great." + e.Tag + ".near", 6); break;
                case EventKind.GreatWarns: Say("ui.great." + e.Tag + ".warns", 3); break;
                case EventKind.GreatTricks: Say("ui.great.trick." + e.Tag, 3); break;
                case EventKind.TrialEnded when e.Tag == "keeper_down": Say("ui.keeper.down", 9); break;
                case EventKind.TrialEnded when e.Tag == "great_down": OpenGreat(null); break;
            }
        }

        void GreatOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Greats == null || w.OnRiver || topic != null || id == VanDao.Core.World.FerrymanId || id == Him || id == Her || list.Count >= MaxOptions) return;
            if (!w.TellsOfGreat(id, out GreatState g)) return;
            string by = w.IsHeir(id) ? "talk.heir.great_" + g.Def.Id : "talk." + g.Def.TellerTrade + ".great";
            void Do(string text, Func<string> act) => list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) });
            if (w.CanAskGreat(id))
                Do(Fill(T(w.KnowsGreat(g.Def.Id) ? "talk.ask.great_again" : "talk.ask.great"), GreatName(g.Def.Id)), () =>
                {
                    bool again = w.KnowsGreat(g.Def.Id);
                    w.AskGreat(id);
                    return T(again ? "talk.great.again" : by) + " " + Fill(T("talk.great.where"), T("ui.dir." + w.DirectionTo(w.GreatNext(g.Def.Land).Value)));
                });
            else if (w.CanReportGreat(id))
                Do(Fill(T("talk.ask.great_over"), GreatName(g.Def.Id)), () => { w.ReportGreat(id); return T("talk.great." + g.Def.Id + (g.Phase == GreatPhase.Slain ? "_slain" : "_friend")); });
        }

        /// <summary>For the map: the next mark, the den once it is known, and whatever lies waiting.</summary>
        public IEnumerable<(string name, Vec2 at, bool den)> GreatMarks()
        {
            World w = World;
            Place land = w.Land.Def.Place;
            if (!(w.GreatIn(land) is GreatState g)) yield break;
            if (g.Phase == GreatPhase.Down) yield return (T("ui.foe." + g.Def.Id), g.At, true);
            else if (w.GreatNext(land) is Vec2 next) yield return (T(w.KnowsDen(land) ? "ui.great.mark_den" : "ui.great.mark_trace"), next, w.KnowsDen(land));
        }

        /// <summary>Only while the trail is warm and the player is in that land.</summary>
        string GreatTodo
        {
            get
            {
                World w = World;
                if (!(w.GreatHere is GreatState g)) return null;
                if (g.Phase == GreatPhase.Down) return Fill(T("ui.great.todo_down"), T("ui.foe." + g.Def.Id));
                if (!(w.GreatNext(w.Place) is Vec2 next)) return null;
                string line = Fill(T(w.KnowsDen(w.Place) ? "ui.great.todo_den" : "ui.great.todo_trace"), GreatName(g.Def.Id), T("ui.dir." + w.DirectionTo(next)));
                if (!w.KnowsDen(w.Place) || w.GreatIsHome) return line;
                return line + " " + T(w.InTown ? "ui.great.todo_night" : "ui.great.todo_tide");
            }
        }

        /// <summary>What helps against it right now.</summary>
        string GreatHint
        {
            get
            {
                World w = World;
                string key = "ui.foe." + w.Foe.Id + ".hint";
                return T(w.GreatHidden ? key + "_hidden" : w.GreatStranded ? key + "_strand" : w.Images.Count > 0 ? key + "_images" : w.GreatPulls01 > 0 ? key + "_pull" : key);
            }
        }
    }
}
