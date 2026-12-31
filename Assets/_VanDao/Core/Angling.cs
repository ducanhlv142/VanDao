using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>One kind of fish: how long it gets, how hard it pulls, and what it comes for.</summary>
    public sealed class FishDef
    {
        public string Id, Bait, When;
        /// <summary>In cm.</summary>
        public int Least, Most;
        /// <summary>In percent of what a hand of ordinary strength holds without leaning.</summary>
        public int Pull;
        /// <summary>One of the six that everybody has heard of. It is never kept.</summary>
        public bool Old;
        public WaterDef Water;
        public string Item => "fish." + Id;
    }

    /// <summary>One water in one land, and what is peculiar about it.</summary>
    public sealed class WaterDef
    {
        public static readonly string[] Tricks = { "calm", "turns", "dark", "stream", "wind", "yield" };
        public Place Land;
        public string Trick;
        public readonly List<FishDef> Fish = new List<FishDef>();
        public FishDef Old;
        public string Key => Land.ToString().ToLowerInvariant();
    }

    public sealed class AnglingDef
    {
        public const string Trade = "angler", Rice = "rice", Worm = "worm", Drop = "drop", Bare = "bare";
        public static readonly string[] Baits = { Rice, Worm, Drop, Bare }, Whens = { "any", "low", "high", "day", "dusk", "night" }, Ends = { "told", "again", "instead" };
        public VillagerDef Person;
        public readonly List<WaterDef> Waters = new List<WaterDef>();
        public int PerDay, DropQi, OldPercent, AwayDays, WindMs, FlyMs, BiteMs, OldBiteMs, NibbleMs, WarnMs, DarkWarnMs, RestMs, RunMs, SlackMs, ScarePercent;
        public float NearReach, FarReach, LineMost, NoticeReach, ScareReach;
        public readonly int[] PrizeAt = new int[3];
        public readonly string[] Prizes = new string[3];
        public readonly Dictionary<string, string> EndItems = new Dictionary<string, string>();

        public WaterDef In(Place land) => Waters.Find(w => w.Land == land);
        public FishDef Find(string id) { foreach (WaterDef w in Waters) { if (w.Old.Id == id) return w.Old; FishDef f = w.Fish.Find(x => x.Id == id); if (f != null) return f; } return null; }
        public IEnumerable<string> Items { get { foreach (string s in Prizes) yield return s; foreach (string e in Ends) yield return EndItems[e]; } }

        public static AnglingDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person)
        {
            var d = new AnglingDef { Person = person(o.Object("person")) };
            if (d.Person.Trade != Trade) throw new DataException(o.Where + ".person: is not the " + Trade);
            foreach (object raw in o.List("waters"))
            {
                var p = new JsonObject(raw, o.Where + ".waters[" + d.Waters.Count + "]");
                string land = p.String("land");
                var w = new WaterDef { Land = Enum.TryParse(land, out Place at) && at.ToString() == land && at >= Place.Plain ? at : throw new DataException(p.Where + ".land: not a wide land: " + land), Trick = p.String("trick") };
                if (d.In(w.Land) != null) throw new DataException(p.Where + ".land: twice");
                if (Array.IndexOf(WaterDef.Tricks, w.Trick) < 0) throw new DataException(p.Where + ".trick: unknown value " + w.Trick);
                FishDef Read(JsonObject q, bool old)
                {
                    string where = q.Where;
                    var f = new FishDef { Id = q.String("id"), Least = q.Int("least", 1, 1000), Pull = q.Int("pull", 10, 300), Bait = q.String("bait"), When = q.String("when"), Old = old, Water = w };
                    f.Most = q.Int("most", f.Least + 1, 1000);
                    if (f.Id.Contains(".") || d.Taken(f.Id, w)) throw new DataException(where + ".id: twice or not a plain word: " + f.Id);
                    if (Array.IndexOf(Baits, f.Bait) < 0) throw new DataException(where + ".bait: unknown value " + f.Bait);
                    if (Array.IndexOf(Whens, f.When) < 0) throw new DataException(where + ".when: unknown value " + f.When);
                    if ((f.When == "low" || f.When == "high") && w.Land != Place.Coast || (f.When == "day" || f.When == "dusk" || f.When == "night") && w.Land != Place.Town) throw new DataException(where + ".when: there is no such hour in this land");
                    q.Done();
                    return f;
                }
                foreach (object x in p.List("fish")) w.Fish.Add(Read(new JsonObject(x, p.Where + ".fish[" + w.Fish.Count + "]"), false));
                if (w.Fish.Count != 3) throw new DataException(p.Where + ".fish: three to every water");
                if (!w.Fish.Exists(f => f.When == "any")) throw new DataException(p.Where + ".fish: at some hours nothing would bite");
                w.Old = Read(p.Object("old"), true);
                p.Done();
                d.Waters.Add(w);
            }
            if (d.Waters.Count != 6) throw new DataException(o.Where + ".waters: one to every wide land");
            JsonObject t = o.Object("numbers");
            int Ticks(string key) { int ms = t.Int(key, World.TickMs, 60000); return ms % World.TickMs == 0 ? ms : throw new DataException(t.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.PerDay = t.Int("perDay", 1, 100); d.DropQi = t.Int("dropQi", 0, 100); d.OldPercent = t.Int("oldPercent", 1, 100); d.AwayDays = t.Int("awayDays", 1, 100); d.ScarePercent = t.Int("scarePercent", 100, 500);
            d.WindMs = Ticks("windMs"); d.FlyMs = Ticks("flyMs"); d.BiteMs = Ticks("biteMs"); d.OldBiteMs = Ticks("oldBiteMs"); d.NibbleMs = Ticks("nibbleMs"); d.WarnMs = Ticks("warnMs"); d.DarkWarnMs = Ticks("darkWarnMs"); d.RestMs = Ticks("restMs"); d.RunMs = Ticks("runMs"); d.SlackMs = Ticks("slackMs");
            d.NearReach = t.Float("nearReach", 0.8f, 3); d.FarReach = t.Float("farReach", 3, 5.6f); d.LineMost = t.Float("lineMost", d.FarReach + 0.5f, 12); d.NoticeReach = t.Float("noticeReach", 0.5f, 3); d.ScareReach = t.Float("scareReach", 0.05f, d.NoticeReach * 0.5f);
            t.Done();
            List<object> prizes = o.List("prizes");
            if (prizes.Count != 3) throw new DataException(o.Where + ".prizes: expected 3");
            for (int i = 0; i < 3; i++)
            {
                var p = new JsonObject(prizes[i], o.Where + ".prizes[" + i + "]");
                d.PrizeAt[i] = p.Int("kinds", i == 0 ? 1 : d.PrizeAt[i - 1] + 1, 18);
                d.Prizes[i] = p.String("item");
                p.Done();
            }
            t = o.Object("ends");
            foreach (string e in Ends) d.EndItems[e] = t.String(e);
            t.Done();
            o.Done();
            return d;
        }
        bool Taken(string id, WaterDef now) => Waters.Exists(w => w.Old.Id == id || w.Fish.Exists(f => f.Id == id)) || now.Fish.Exists(f => f.Id == id);
    }

    public enum AnglingStep { Ready, Wind, Fly, Wait, Nibble, Bite, Fight }

    /// <summary>What swims there, seen from above. Along is away from the rod, Across is to the side.</summary>
    public sealed class FishShadow
    {
        public FishDef Def;
        public int Cm;
        public float Along, Across, Phase;
        public bool Scared;
        /// <summary>0 to 1 of what its kind can grow to.</summary>
        public float Share;
    }

    /// <summary>A rod in both hands. Never saved.</summary>
    public sealed class Angling
    {
        public WaterDef Water;
        public string Bait;
        public Vec2 Stand;
        /// <summary>1: the water lies to the right.</summary>
        public int Side;
        public readonly List<FishShadow> Shadows = new List<FishShadow>();
        public AnglingStep Step;
        public long StepMs;
        /// <summary>0 to 1 while the arm is back.</summary>
        public float Power;
        /// <summary>How far out the float lies, or how much line is still out.</summary>
        public float Reach, Across;
        public FishShadow On;
        public int NibblesLeft;
        public float Tension, Strain, Vigour = 1, Lean;
        /// <summary>Which way it runs, or is about to: 1 up, -1 down, 0 not at all.</summary>
        public int Run;
        public bool Warned, Reeling;
        /// <summary>What the water or the wind does to the rod, -1 to 1.</summary>
        public float Drift;
        public int Runs;
        internal int stepFor, noticeAfter, slackMs, side0;
        internal bool strike, held, turned;
        internal FishShadow coming;
        internal StableRandom dice;
        public float Share(World w) => stepFor <= 0 ? 0 : Math.Min(1, (w.TimeMs - StepMs) / (float)stepFor);
    }

    /// <summary>What was landed last and has not been decided on yet.</summary>
    public sealed class Catch { public FishDef Def; public int Cm, Before; public string Bait; public Place Land; }

    /// <summary>
    /// Six waters in six lands, each with a rod that somebody left stuck in the bank. What was caught and what became of the old man are marks in Heard, so older saves open as they are.
    /// </summary>
    public sealed partial class World
    {
        public const string PoolSpot = "pool";
        public const float PoolLong = 2.75f, PoolWide = 1.45f, PoolOff = 3.25f;
        public AnglingDef Angler => Wilds?.Angling;
        public Angling Rod { get; private set; }
        public Catch Landed { get; private set; }
        public bool IsAngler(string id) => Angler != null && id == Angler.Person.Id;

        // ---- where the waters are ----

        readonly Dictionary<Place, (PlainMap map, Vec2 stand, int side)> pools = new Dictionary<Place, (PlainMap, Vec2, int)>();
        void ResetAngling() { pools.Clear(); Rod = null; Landed = null; }

        /// <summary>Where the rod is stuck, and to which side of it the water lies. Drawn after everything else and from dice of its own, so nothing in an older world moves.</summary>
        public (Vec2 stand, int side) PoolIn(Place land)
        {
            PlainMap m = MapOf(StateOf(land));
            if (pools.TryGetValue(land, out var known) && ReferenceEquals(known.map, m)) return (known.stand, known.side);
            LandDef def = StateOf(land).Def;
            var floor = new Vec2(def.Width, def.Height);
            var r = new StableRandom(Seed, "angling", def.Key);
            List<(Vec2 at, float far)> busy = LateGround(land);
            for (int i = 0; i < CampsInLand; i++) busy.Add((CampSpotIn(land, i), 4));
            if (Stele != null && Array.IndexOf(SteleLands, land) >= 0) { var (man, stone) = SteleSpots(land); busy.Add((man, 4)); busy.Add((stone, 4)); }
            if (Arena != null && land == Place.Plain) busy.Add((ArenaAt, 5));
            List<List<Vec2>> carts = CartsIn(land);
            for (int n = 0; ; n++)
            {
                float slack = (float)Math.Pow(0.9992, Math.Max(0, n - 6000)); // whatever is asked for, it ends, but nobody should end up standing in the water
                var stand = new Vec2(2 + r.Cm(floor.X - 4), 3 + r.Cm(floor.Y - 6));
                int side = r.Next(2) * 2 - 1;
                Vec2 end = stand + new Vec2(side * (land == Place.Sky ? 1 : PoolOff + PoolLong), 0);
                if (end.X < 1 || end.X > floor.X - 1 || busy.Exists(b => Geometry.DistancePointSegment(b.at, stand, end) < Math.Max(Math.Max(2.6f, b.far * 0.8f) * slack, n < 12000 ? b.far >= 9 ? 7 : 2.3f : 0))) continue;
                if (!IsRoomAt(m, floor, stand, 0.6f)) continue;
                if (land == Place.Sky)
                {
                    // The bank is the edge of an island, and the water is what lies under it.
                    if (m.Sky.Edge(stand) < -1.3f / slack) continue;
                    bool open = true;
                    for (float x = 1.7f; x <= 5.6f && open; x += 0.6f) foreach (float y in new[] { -0.8f, 0, 0.8f }) open &= m.Sky.Edge(stand + new Vec2(side * x, y)) > 0.1f;
                    if (!open) continue;
                }
                else
                {
                    bool Clear(Vec2 p, float room) => IsRoomAt(m, floor, p, room) && (m.Tide == null || m.Tide.HeightAt(p) >= 1);
                    bool open = m.FromRoad(stand) >= 2 * slack && Clear(stand, 0.6f);
                    for (float x = PoolOff - PoolLong + 0.7f; x <= PoolOff + PoolLong && open; x += 1) open &= Clear(stand + new Vec2(side * x, 0), PoolWide + 0.25f + 0.5f * slack) && (land == Place.Nether || m.FromRoad(stand + new Vec2(side * x, 0)) >= (PoolWide + 1.2f) * slack);
                    if (land == Place.Coast) open &= Clear(stand + BesidePool(side), 0.5f);
                    if (!open || carts.Exists(way => { for (int k = 1; k < way.Count; k++) for (float x = 0; x <= 6; x += 1.5f) if (Geometry.DistancePointSegment(stand + new Vec2(side * x, 0), way[k - 1], way[k]) < 3.2f * slack) return true; return false; })) continue;
                }
                var walk = new List<Vec2> { stand };
                if (land == Place.Coast) walk.Add(stand + BesidePool(side));
                if (land != Place.Sky && !m.Ground.AllReached(walk, floor, Tuning.PlayerRadius)) continue;
                pools[land] = (m, stand, side);
                return (stand, side);
            }
        }
        /// <summary>Far enough from the rod that both can be spoken to.</summary>
        static Vec2 BesidePool(int side) => new Vec2(side * 1.3f, -2.3f);
        Vec2 AnglerSpot { get { var (stand, side) = PoolIn(Place.Coast); return stand + BesidePool(side); } }
        /// <summary>The middle of the water. There is none over the clouds.</summary>
        public Vec2 PoolMiddle(Place land) { var (stand, side) = PoolIn(land); return stand + new Vec2(side * PoolOff, 0); }

        /// <summary>The water as something to walk round. It is not part of the ground's own things, because those are drawn as rocks and trees.</summary>
        public List<Column> PoolShut(Place land)
        {
            var shut = new List<Column>();
            if (Angler == null || Angler.In(land) == null || land == Place.Sky) return shut;
            Vec2 middle = PoolMiddle(land);
            foreach (float x in new[] { -1.4f, -0.7f, 0, 0.7f, 1.4f }) shut.Add(new Column { Position = middle + new Vec2(x, 0), Radius = Math.Abs(x) > 1 ? PoolLong - 1.4f : PoolWide + 0.05f });
            return shut;
        }

        /// <summary>Nobody walks across it. Whoever ends up in it stands on the nearest bank.</summary>
        void KeepOutOfPool()
        {
            if (Angler == null || !InLand || AtSky || Riding || SoulOut || !PlayerAlive) return;
            Vec2 middle = PoolMiddle(Place), off = PlayerPos - middle;
            float a = PoolLong + Tuning.PlayerRadius * 0.7f, b = PoolWide + Tuning.PlayerRadius * 0.7f, k = (float)Math.Sqrt(off.X * off.X / (a * a) + off.Y * off.Y / (b * b));
            if (k >= 1) return;
            PlayerPos = k < 0.05f ? middle + new Vec2(0, -b) : middle + off * (1 / k);
        }

        void ReachForPool(Action<string, Vec2> reach) { if (Angler != null && Angler.In(Place) != null) reach(PoolSpot, PoolIn(Place).stand); }
        void SeePool()
        {
            if (Angler == null || !InLand || Hunted || Chased || Heard.Contains("seen.pool." + Place)) return;
            Vec2 at = PoolIn(Place).stand;
            float gap = Vec2.Distance(at, PlayerPos);
            if (gap > 5 || gap > WildReach && Greats != null && (Stirs(GreatHere) || Stirs(KeeperHere))) return; // a beast close by has the first word
            Heard.Add("seen.pool." + Place);
            if (Place == Place.Coast) Heard.Add("seen.angler");
            Emit(EventKind.PlaceFound, at, 0, "pool." + Place.ToString().ToLowerInvariant());
        }
        bool Stirs(GreatState g) => g != null && g.Phase != GreatPhase.Down && g.Phase != GreatPhase.Slain && g.Phase != GreatPhase.Friend && Vec2.Distance(DenOf(g), PlayerPos) < 14;
        public bool KnowsPool(Place land) => Heard.Contains("seen.pool." + land);

        // ---- what is remembered ----

        /// <summary>The longest of its kind so far in cm, or 0.</summary>
        public int BestOf(FishDef f) => Tally("fish.best." + f.Id + ".");
        public int CountOf(FishDef f) => Tally("fish.count." + f.Id + ".");
        /// <summary>How many of the eighteen kinds have been landed. The old ones do not count.</summary>
        public int KindsCaught { get { int n = 0; if (Angler != null) foreach (WaterDef w in Angler.Waters) n += KindsIn(w); return n; } }
        public int KindsIn(WaterDef w) { int n = 0; foreach (FishDef f in w.Fish) if (BestOf(f) > 0) n++; return n; }
        public bool HasTag(Place land) => Heard.Contains("fish.tag." + land);
        public int Tags { get { int n = 0; if (Angler != null) foreach (WaterDef w in Angler.Waters) if (HasTag(w.Land)) n++; return n; } }
        /// <summary>told, again or instead. Null while it is open.</summary>
        public string AnglerEnd => MarkedWord("fish.end.");
        int AnglerEndDay => MarkedDay("fish.ended.");
        /// <summary>He has gone after the last of the six, and nobody sits at the water.</summary>
        public bool AnglerAway => AnglerEnd == "again" && Day - AnglerEndDay < Angler.AwayDays;
        /// <summary>He is back, and has never seen the player.</summary>
        public bool AnglerNew => AnglerEnd == "again" && !AnglerAway;

        /// <summary>What may still be kept from this water today.</summary>
        public int CatchesLeft(Place land) { int n = Tally("fish.kept." + land + "."); return n / 100 == Day + 1 ? Math.Max(0, Angler.PerDay - n % 100) : Angler.PerDay; }
        void CountKept(Place land) { int n = Tally("fish.kept." + land + "."); SetTally("fish.kept." + land + ".", (n / 100 == Day + 1 ? n : (Day + 1) * 100) + 1); }

        public bool IsHourOf(FishDef f)
        {
            switch (f.When)
            {
                case "low": return AtCoast && Tide == TidePhase.Low;
                case "high": return AtCoast && Tide == TidePhase.High;
                case "day": return InTown && Hour == TownHour.Day;
                case "dusk": return InTown && Hour == TownHour.Dusk;
                case "night": return InTown && Hour == TownHour.Night;
                default: return true;
            }
        }
        /// <summary>The old one only shows itself to somebody who knows this water.</summary>
        public bool OldMayCome(WaterDef w) => KindsIn(w) == w.Fish.Count;

        // ---- the rod ----

        public bool CanAngle => Free && CanWalk && Rod == null && Angler?.In(Place) != null && Vec2.Distance(PlayerPos, PoolIn(Place).stand) <= WildReach && CatchesLeft(Place) > 0;
        public bool CanBait(string bait) => bait != AnglingDef.Drop || QiMilli >= Angler.DropQi * 1000;

        public bool BeginAngling(string bait)
        {
            if (!CanAngle || Array.IndexOf(AnglingDef.Baits, bait) < 0 || !CanBait(bait)) return false;
            if (bait == AnglingDef.Drop) QiMilli -= Angler.DropQi * 1000;
            int cast = Tally("fish.casts.") + 1;
            SetTally("fish.casts.", cast);
            var (stand, side) = PoolIn(Place);
            var rod = new Angling { Water = Angler.In(Place), Bait = bait, Stand = stand, Side = side, StepMs = TimeMs, held = true, dice = new StableRandom(Seed, "angling", Place + "." + cast) };
            Landed = null;
            PlayerPos = stand;
            PlayerFacing = new Vec2(side, 0);
            bool old = OldMayCome(rod.Water) && rod.Water.Old.Bait == bait && IsHourOf(rod.Water.Old) && rod.dice.Next(100) < Angler.OldPercent;
            for (int i = 0; i < 3; i++)
            {
                FishDef f = i == 0 && old ? rod.Water.Old : Comes(rod);
                float share = (float)Math.Pow(rod.dice.Next(1001) / 1000f, 1.5);
                rod.Shadows.Add(new FishShadow { Def = f, Share = share, Along = 1.5f + (i + rod.dice.Next(101) / 100f) * 1.25f, Across = (rod.dice.Next(161) - 80) / 100f, Phase = rod.dice.Next(628) / 100f });
            }
            rod.side0 = rod.dice.Next(2) * 2 - 1;
            Rod = rod;
            Heard.Add("fish.tried");
            Emit(EventKind.RodRaised, stand, 0, bait);
            return true;
        }
        /// <summary>What likes this bait comes five times as often as what does not.</summary>
        FishDef Comes(Angling rod)
        {
            int all = 0;
            foreach (FishDef f in rod.Water.Fish) if (IsHourOf(f)) all += f.Bait == rod.Bait ? 5 : 1;
            int at = rod.dice.Next(all);
            foreach (FishDef f in rod.Water.Fish) if (IsHourOf(f) && (at -= f.Bait == rod.Bait ? 5 : 1) < 0) return f;
            return rod.Water.Fish[0];
        }

        /// <summary>Where a shadow swims right now, away from the rod and to the side.</summary>
        public Vec2 ShadowAt(FishShadow s)
        {
            Angling rod = Rod;
            float t = TimeMs / 1000f;
            var free = new Vec2(s.Along + 0.45f * (float)Math.Sin(t * 0.7f + s.Phase), Math.Max(-0.95f, Math.Min(0.95f, s.Across + 0.3f * (float)Math.Cos(t * 0.9f + s.Phase))));
            if (rod == null || rod.On != s && rod.coming != s) return free;
            var to = new Vec2(rod.Reach + 0.2f, rod.Across);
            if (rod.On == s) return to;
            float k = Math.Min(1, (TimeMs - rod.StepMs) / (float)Math.Max(1, rod.noticeAfter));
            return free + (to - free) * (k * k);
        }
        public Vec2 OnWater(Vec2 local) => Rod.Stand + new Vec2(Rod.Side * local.X, local.Y);
        public Vec2 FloatAt => OnWater(new Vec2(Rod.Reach, Rod.Across));

        void RodStep(AnglingStep s, int forMs = 0) { Rod.Step = s; Rod.StepMs = TimeMs; Rod.stepFor = forMs; Rod.strike = false; }
        /// <summary>The wrist goes up. Too early and it is gone, too late and so is the bait.</summary>
        public void Strike() { if (Rod != null) Rod.strike = true; }
        public void PutDownRod() { if (Rod != null) EndAngling("left"); }

        void EndAngling(string how)
        {
            Angling rod = Rod;
            Rod = null;
            buffered = Command.None;
            Emit(EventKind.RodLowered, rod.Stand, rod.On?.Cm ?? 0, how);
        }

        void TickAngling(PlayerInput input)
        {
            Angling r = Rod;
            AnglingDef d = Angler;
            if (!PlayerAlive || !InLand || Hunted || Chased || RaidOn) { EndAngling("chased"); return; }
            if (input.Press == Command.Dash) { EndAngling("left"); return; }
            bool pressed = input.Draw && !r.held;
            r.held = input.Draw;
            long since = TimeMs - r.StepMs;
            switch (r.Step)
            {
                case AnglingStep.Ready:
                    if (pressed) RodStep(AnglingStep.Wind);
                    break;
                case AnglingStep.Wind:
                    float beat = since % (2 * d.WindMs) / (float)d.WindMs;
                    r.Power = beat <= 1 ? beat : 2 - beat;
                    if (input.Draw) break;
                    r.Reach = d.NearReach + (d.FarReach - d.NearReach) * r.Power;
                    r.Across = 0;
                    RodStep(AnglingStep.Fly, d.FlyMs);
                    Emit(EventKind.LineCast, FloatAt);
                    break;
                case AnglingStep.Fly when since >= d.FlyMs: Splash(); break;
                case AnglingStep.Wait:
                    if (r.strike || pressed) { RodStep(AnglingStep.Ready); r.coming = null; Emit(EventKind.LineDrawn, FloatAt); break; } // nobody was there, so nothing is lost
                    if (since < r.noticeAfter) break;
                    r.On = r.coming;
                    r.coming = null;
                    r.NibblesLeft = (r.On.Def.Old ? 2 : 1) + r.dice.Next(3);
                    RodStep(AnglingStep.Nibble, NextNibble());
                    break;
                case AnglingStep.Nibble:
                    if (r.strike || pressed) { Flees("early"); break; }
                    if (since < r.stepFor) break;
                    if (r.NibblesLeft-- > 0) { Emit(EventKind.FishNibbled, FloatAt); RodStep(AnglingStep.Nibble, NextNibble()); }
                    else { RodStep(AnglingStep.Bite, r.On.Def.Old ? d.OldBiteMs : d.BiteMs); Emit(EventKind.FishBit, FloatAt); }
                    break;
                case AnglingStep.Bite:
                    if (r.strike || pressed) { Hook(); break; }
                    if (since >= r.stepFor) Flees("late");
                    break;
                case AnglingStep.Fight: TickFight(input); break;
            }
        }
        int NextNibble() => Angler.NibbleMs + Rod.dice.Next(8) * 100;

        /// <summary>On top of one it is frightened, next to one it is curious, and far from all of them one has to wait.</summary>
        void Splash()
        {
            Angling r = Rod;
            float scare = Angler.ScareReach * (r.Water.Trick == "stream" ? Angler.ScarePercent / 100f : 1); // clear water
            var at = new Vec2(r.Reach, 0);
            FishShadow near = null, any = null;
            float best = Angler.NoticeReach;
            int free = 0;
            foreach (FishShadow s in r.Shadows)
            {
                if (s.Scared) continue;
                float gap = Vec2.Distance(ShadowAt(s), at);
                if (gap < scare) { s.Scared = true; Emit(EventKind.FishFled, OnWater(ShadowAt(s)), 0, "splash"); continue; }
                if (gap <= best) { best = gap; near = s; }
                if (r.dice.Next(++free) == 0) any = s;
            }
            if (any == null) { Emit(EventKind.LineSplashed, FloatAt); EndAngling("empty"); return; }
            r.coming = near ?? any;
            r.noticeAfter = near != null ? 500 + (int)(best * 900) / TickMs * TickMs : 3500 + r.dice.Next(20) * 100;
            Emit(EventKind.LineSplashed, FloatAt, near != null ? 1 : 0);
            RodStep(AnglingStep.Wait, r.noticeAfter);
        }

        void Flees(string how)
        {
            Angling r = Rod;
            Emit(EventKind.FishFled, FloatAt, 0, how);
            r.On.Scared = true;
            r.On = null;
            if (r.Shadows.TrueForAll(s => s.Scared)) EndAngling("empty"); else RodStep(AnglingStep.Ready);
        }

        void Hook()
        {
            Angling r = Rod;
            FishShadow s = r.On;
            // The big ones stand further out.
            s.Share = Math.Min(1, s.Share * 0.8f + 0.2f * r.Reach / Angler.FarReach);
            s.Cm = s.Def.Least + (int)Math.Round((s.Def.Most - s.Def.Least) * s.Share);
            r.Tension = 0.4f;
            RodStep(AnglingStep.Fight);
            Rest();
            Emit(EventKind.FishHooked, FloatAt);
        }
        public float PullOf(FishShadow s) => s.Def.Pull / 100f * (0.85f + 0.3f * s.Share);
        void Rest() { Angling r = Rod; r.Run = 0; r.Warned = r.turned = false; r.StepMs = TimeMs; r.stepFor = Angler.RestMs + r.dice.Next(8) * 100; }
        public int WarnTime => Rod.Water.Trick == "dark" ? Angler.DarkWarnMs : Angler.WarnMs;

        /// <summary>1 when the rod leans the way that holds it, -1 when it helps the fish.</summary>
        public float Hold => Rod == null || Rod.Run == 0 ? 0 : Math.Max(-1, Math.Min(1, Rod.Lean + Rod.Drift)) * Rod.Run * (Rod.Water.Trick == "yield" ? 1 : -1);

        void TickFight(PlayerInput input)
        {
            Angling r = Rod;
            float pull = PullOf(r.On) * (r.Vigour <= 0 ? 0.4f : 1);
            float want = input.Move.Y != 0 ? Math.Sign(input.Move.Y) : Math.Abs(input.AimPoint.Y - r.Stand.Y) > 0.8f ? Math.Sign(input.AimPoint.Y - r.Stand.Y) : 0;
            r.Lean += Math.Max(-6 * Dt, Math.Min(6 * Dt, want - r.Lean));
            r.Drift = r.Water.Trick == "stream" ? 0.45f * r.side0 : r.Water.Trick == "wind" ? 0.65f * (float)Math.Sin(TimeMs / 700.0) : 0;
            r.Reeling = input.Draw;
            // It rests, it turns its head, it runs. Until it has nothing left.
            long since = TimeMs - r.StepMs;
            if (r.Vigour > 0)
            {
                if (r.Run == 0 && since >= r.stepFor)
                {
                    r.Run = r.dice.Next(2) * 2 - 1;
                    r.Warned = true;
                    r.StepMs = TimeMs;
                    r.stepFor = WarnTime;
                    Emit(EventKind.FishTurned, FloatAt, r.Run);
                }
                else if (r.Warned && since >= r.stepFor)
                {
                    r.Warned = false;
                    r.Runs++;
                    r.StepMs = TimeMs;
                    r.stepFor = Angler.RunMs + r.dice.Next(8) * 100;
                    Emit(EventKind.FishRan, FloatAt, r.Run);
                }
                else if (r.Run != 0 && !r.Warned && since >= r.stepFor)
                {
                    if (r.Water.Trick == "turns" && !r.turned) { r.turned = true; r.Run = -r.Run; r.Warned = true; r.StepMs = TimeMs; r.stepFor = WarnTime; Emit(EventKind.FishTurned, FloatAt, r.Run); }
                    else Rest();
                }
            }
            else { r.Run = 0; r.Warned = false; }
            bool runs = r.Run != 0 && !r.Warned;
            float hold = runs ? Hold : 0, goal;
            if (runs)
            {
                goal = 0.45f * pull + (r.Reeling ? 0.85f : 0) - (hold > 0 ? 0.35f : 0.45f) * hold;
                r.Reach += (r.Reeling ? 0 : Math.Max(0.9f, pull) * (1 - 0.8f * Math.Max(0, hold))) * Dt;
                if (hold > 0.4f) r.Vigour -= 0.28f / Math.Max(0.5f, pull) * Dt;
            }
            else
            {
                goal = 0.12f + (r.Reeling ? 0.2f + 0.25f * pull : 0);
                if (r.Reeling) { r.Reach -= (r.Vigour <= 0 ? 1.7f : 0.9f) * Dt; r.Vigour -= 0.04f * Dt; }
            }
            r.Across += ((runs ? r.Run * 0.95f : 0) - r.Across) * Math.Min(1, 2.2f * Dt);
            r.Tension = Math.Max(0, r.Tension + (goal - r.Tension) * Math.Min(1, 6 * Dt));
            r.Strain = Math.Max(0, r.Strain + (r.Tension > 0.85f ? 0.35f + (r.Tension - 0.85f) * 2.2f : -0.3f) * Dt);
            r.slackMs = !runs && !r.Reeling ? r.slackMs + TickMs : 0;
            if (r.Strain >= 1) { EndAngling("snapped"); return; }
            if (r.Reach >= Angler.LineMost) { EndAngling("away"); return; }
            if (r.slackMs >= Angler.SlackMs) { EndAngling("slipped"); return; }
            if (r.Reach > 0.8f) return;
            BringAshore();
        }

        void BringAshore()
        {
            FishShadow s = Rod.On;
            Landed = new Catch { Def = s.Def, Cm = s.Cm, Before = BestOf(s.Def), Bait = Rod.Bait, Land = Rod.Water.Land };
            if (s.Cm > Landed.Before) SetTally("fish.best." + s.Def.Id + ".", s.Cm);
            SetTally("fish.count." + s.Def.Id + ".", CountOf(s.Def) + 1);
            EndAngling(s.Def.Old ? "old" : "landed");
        }

        /// <summary>Into the bag, and one less for today. What goes back into the water costs the water nothing.</summary>
        public void KeepCatch()
        {
            if (Landed == null || Landed.Def.Old || CatchesLeft(Landed.Land) == 0) return;
            Gain(Landed.Def.Item, "fished", null);
            CountKept(Landed.Land);
            Landed = null;
        }
        public void FreeCatch() { if (Landed == null) return; SetTally("fish.freed.", Tally("fish.freed.") + 1); Landed = null; }
        public int FishFreed => Tally("fish.freed.");
        /// <summary>The copper tag comes off its lip, and it goes back.</summary>
        public void TakeTag() { if (Landed == null || !Landed.Def.Old) return; Heard.Add("fish.tag." + Landed.Land); FreeCatch(); }

        // ---- the old man ----

        /// <summary>1 to 3: what he owes for the kinds in the book, or 0.</summary>
        public int PrizeDue { get { for (int i = 0; i < 3; i++) if (!Heard.Contains("fish.prize." + (i + 1))) return Angler != null && KindsCaught >= Angler.PrizeAt[i] ? i + 1 : 0; return 0; } }
        public string TakePrize() { int n = PrizeDue; if (n == 0) return null; Heard.Add("fish.prize." + n); Gain(Angler.Prizes[n - 1], "given", Angler.Person.Id); return Angler.Prizes[n - 1]; }
        public bool CanEndAngler => AnglerEnd == null && Tags == 6 && !AnglerAway;
        public bool EndAngler(string how)
        {
            if (!CanEndAngler || Array.IndexOf(AnglingDef.Ends, how) < 0) return false;
            Heard.Add("fish.end." + how);
            Heard.Add("fish.ended." + Day);
            Gain(Angler.EndItems[how], "given", Angler.Person.Id);
            // Somebody pays with what they know of the water.
            if (how == "instead") Heard.RemoveWhere(s => s.StartsWith("fish.best.", StringComparison.Ordinal) || s.StartsWith("fish.count.", StringComparison.Ordinal));
            return true;
        }

        /// <summary>For tests and automatic runs.</summary>
        public void RehearseCatch(FishDef f, int cm) { SetTally("fish.best." + f.Id + ".", Math.Max(cm, BestOf(f))); SetTally("fish.count." + f.Id + ".", CountOf(f) + 1); if (f.Old) Heard.Add("fish.tag." + f.Water.Land); }
        public void RehearseLanding(FishDef f, int cm)
        {
            var (stand, side) = PoolIn(Place);
            Rod = new Angling { Water = f.Water, Bait = f.Bait, Stand = stand, Side = side, StepMs = TimeMs, Step = AnglingStep.Fight, Reach = 0.7f, Vigour = 0, On = new FishShadow { Def = f, Cm = cm } };
        }
        public void RehearseShadow(FishDef f) { if (Rod != null) foreach (FishShadow s in Rod.Shadows) s.Def = f; }
    }
}
