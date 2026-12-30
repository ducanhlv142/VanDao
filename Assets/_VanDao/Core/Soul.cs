using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>In the body. Out for a walk. Homing: flowing back along the cord. Cast: thrown out by a blow that should have killed. Storm: called out by the third storm.</summary>
    public enum SoulPhase { In, Out, Homing, Cast, Storm }
    /// <summary>Lead: walk somebody home. Echo: follow a sound from place to place. Hide: a child that plays a game.</summary>
    public enum LostKind { Lead, Echo, Hide }
    /// <summary>What is standing in the player's body while they are out.</summary>
    public enum BorrowerState { None, Walking, Stalking, Winding, Leaping, Open, Kneeling }
    public enum BorrowerBlow { Cut, Leap, Whirl }

    public sealed class LostDef { public string Id, Home; public Place Land; public LostKind Kind; }

    /// <summary>The fourth realm: a soul that walks without its body, those it meets, and what an empty body draws near.</summary>
    public sealed class SoulDef
    {
        public static readonly string[] KnotTrades = { "noodle", "diver", "lanternsmith" };
        public VillagerDef Borrower;
        public readonly List<LostDef> Lost = new List<LostDef>();
        public int Lands, Most, PerHelped, PerGrade, Least, DrainPerSecond, FarDrain, RestPerSecond, SpentPercent, DashMs, DashCooldownMs, BladeMs, BladeCost, HelpGift, HelpCoins;
        public float Speed, DashSpeed, HomeSpeed, Cord, FarFrom, BladeRange, BladeArc, Reach;
        public int WraithFirstMs, WraithEveryMs, WraithMost, WraithHp, WraithEnterMs, IncenseMs, IncenseCoins, IncenseMost, TakenCoins;
        public float WraithSpeed, WraithFrom, GuardReach;
        public float LeadSpeed, LeadReach, HomeReach, NoteReach, ChildSees, ChildReach;
        public int Courage, CrowEveryMs, CrowAimMs, CrowLockMs, NoteMs, ChildFreeMs, ChildLookMs, MindMs;
        public int CastMs, CastPercent, Shards;
        public float ShardAt;
        public int Threads, BorrowerAfterMs, BorrowerWindMs, BorrowerWhirlMs, BorrowerLockMs, BorrowerOpenMs, BorrowerHurt, BorrowerYears;
        public float BorrowerWalk, BorrowerSpeed, BorrowerCut, BorrowerLeap, BorrowerWhirl;

        public static SoulDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person, Func<Place, string, bool> isMark)
        {
            var d = new SoulDef { Borrower = person(o.Object("borrower")) };
            foreach (object raw in o.List("lost"))
            {
                var p = new JsonObject(raw, o.Where + ".lost[" + d.Lost.Count + "]");
                string id = p.String("id"), land = p.String("land"), kind = p.String("kind");
                var x = new LostDef { Id = id, Home = p.StringOrNull("home") };
                if (d.Lost.Exists(l => l.Id == id)) throw new DataException(p.Where + ".id: duplicate " + id);
                if (!Enum.TryParse(land, out x.Land) || x.Land != Place.Plain && x.Land != Place.Coast && x.Land != Place.Town) throw new DataException(p.Where + ".land: nobody gets lost in " + land);
                if (!Enum.TryParse(kind, out x.Kind) || x.Kind.ToString() != kind) throw new DataException(p.Where + ".kind: unknown value " + kind);
                if (x.Kind == LostKind.Lead ? x.Home == null || !isMark(x.Land, x.Home) : x.Home != null) throw new DataException(p.Where + ".home: only somebody who is led has one, and it is a landmark of that land");
                p.Done();
                d.Lost.Add(x);
            }
            foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Town }) if (d.Lost.FindAll(l => l.Land == land).Count == 0) throw new DataException(o.Where + ".lost: nobody in " + land);
            JsonObject n = o.Object("numbers");
            int N(string key, int min = 0) => n.Int(key, min, 1000000);
            int Ticks(string key) { int ms = n.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(n.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            float F(string key, float max = 100) => n.Float(key, 0.01f, max);
            d.Lands = n.Int("lands", 0, 3); d.Most = N("most", 1); d.PerHelped = N("perHelped"); d.PerGrade = N("perGrade"); d.Least = N("least", 1); d.DrainPerSecond = N("drainPerSecond", 1); d.FarDrain = N("farDrain"); d.RestPerSecond = N("restPerSecond", 1); d.SpentPercent = n.Int("spentPercent", 0, 90);
            d.DashMs = Ticks("dashMs"); d.DashCooldownMs = Ticks("dashCooldownMs"); d.BladeMs = Ticks("bladeMs"); d.BladeCost = N("bladeCost"); d.HelpGift = N("helpGift"); d.HelpCoins = N("helpCoins");
            d.Speed = F("speed", 20); d.DashSpeed = F("dashSpeed", 60); d.HomeSpeed = F("homeSpeed"); d.Cord = F("cord"); d.FarFrom = F("farFrom"); d.BladeRange = F("bladeRange", 10); d.BladeArc = F("bladeArc", 360); d.Reach = F("reach", 5);
            d.WraithFirstMs = Ticks("wraithFirstMs"); d.WraithEveryMs = Ticks("wraithEveryMs"); d.WraithMost = N("wraithMost"); d.WraithHp = N("wraithHp", 1); d.WraithEnterMs = Ticks("wraithEnterMs"); d.WraithSpeed = F("wraithSpeed", 10); d.WraithFrom = F("wraithFrom", 40);
            d.IncenseMs = Ticks("incenseMs"); d.IncenseCoins = N("incenseCoins"); d.IncenseMost = N("incenseMost", 1); d.TakenCoins = N("takenCoins"); d.GuardReach = F("guardReach", 20);
            d.LeadSpeed = F("leadSpeed", 10); d.LeadReach = F("leadReach", 20); d.HomeReach = F("homeReach", 10); d.Courage = N("courage", 1); d.CrowEveryMs = Ticks("crowEveryMs"); d.CrowAimMs = Ticks("crowAimMs"); d.CrowLockMs = Ticks("crowLockMs");
            d.NoteMs = Ticks("noteMs"); d.NoteReach = F("noteReach", 5); d.ChildFreeMs = Ticks("childFreeMs"); d.ChildLookMs = Ticks("childLookMs"); d.ChildSees = F("childSees", 30); d.ChildReach = F("childReach", 5); d.MindMs = Ticks("mindMs");
            d.CastMs = Ticks("castMs"); d.CastPercent = n.Int("castPercent", 1, 100); d.Shards = n.Int("shards", 1, 6); d.ShardAt = F("shardAt", 10);
            d.Threads = N("threads", 1); d.BorrowerAfterMs = Ticks("borrowerAfterMs"); d.BorrowerWindMs = Ticks("borrowerWindMs"); d.BorrowerWhirlMs = Ticks("borrowerWhirlMs"); d.BorrowerLockMs = Ticks("borrowerLockMs"); d.BorrowerOpenMs = Ticks("borrowerOpenMs"); d.BorrowerHurt = N("borrowerHurt"); d.BorrowerYears = N("borrowerYears", 1);
            d.BorrowerWalk = F("borrowerWalk", 10); d.BorrowerSpeed = F("borrowerSpeed", 10); d.BorrowerCut = F("borrowerCut", 10); d.BorrowerLeap = F("borrowerLeap", 20); d.BorrowerWhirl = F("borrowerWhirl", 10);
            if (d.Least > d.Most) throw new DataException(n.Where + ".least: nobody could ever leave");
            if (d.CrowLockMs > d.CrowAimMs || d.BorrowerLockMs > d.BorrowerWindMs) throw new DataException(n.Where + ": a lock is longer than its warning");
            if (d.FarFrom >= d.Cord) throw new DataException(n.Where + ".farFrom: longer than the cord");
            n.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>Something that has no body and would like one.</summary>
    public sealed class Wraith { public Vec2 Position; public int Hp, EnterMs; public bool Leaving; public long StunnedUntilMs, LeftMs; }

    /// <summary>What picks at a soul that is on its way home.</summary>
    public sealed class Crow { public Vec2 Position, From, Dir; public int Dives, Number; public long PhaseMs; public bool Aiming, Diving, Hit; }

    /// <summary>How far one lost soul has got while the player is out. None of it is kept: whoever goes home leaves them where they were.</summary>
    public sealed class LostSoul
    {
        public LostDef Def;
        public Vec2 Position, Start, Facing = new Vec2(0, -1);
        public List<Vec2> Spots;
        public int Step, Courage;
        public bool Following, Walking;
        public long HeldUntilMs, StepMs;
    }

    public sealed partial class World
    {
        public const string DoubleThread = "charm.doublethread", CalledRing = "ring.calledname", SoulNeedle = "weapon.soulneedle", NineCloth = "head.ninesouls";
        static readonly string[] BorrowEnds = { "lent", "called", "sewn" };

        public SoulDef Souls => Wilds?.Soul;
        public SoulPhase Soul { get; private set; }
        public bool SoulOut => Soul != SoulPhase.In;
        public Vec2 SoulPos { get; private set; }
        public Vec2 SoulFacing { get; private set; } = new Vec2(1, 0);
        public bool SoulMoving { get; private set; }
        /// <summary>How much of it holds together, in thousandths. It mends inside the body.</summary>
        public int SoulMilli { get; internal set; }
        public int SoulMost => Souls == null ? 0 : Souls.Most + Souls.PerHelped * SoulsHelped + Souls.PerGrade * Math.Max(0, (int)Grades[(int)Realm.Core] - 1) + SeedSoul;
        public int SoulsHelped { get { int n = 0; foreach (LostDef l in Souls.Lost) if (IsHelped(l)) n++; return n; } }
        public bool IsHelped(LostDef l) => Heard.Contains("soul.home." + l.Id);
        public bool HasMet(LostDef l) => Heard.Contains("soul.met." + l.Id);
        /// <summary>Everybody who was lost here is home, so nothing comes looking for an empty body.</summary>
        public bool IsQuiet(Place land) => !Souls.Lost.Exists(l => l.Land == land && !IsHelped(l));
        public int Incense { get; internal set; }
        /// <summary>The day the soul last came back from the edge. Once a day.</summary>
        public int CastDay { get; internal set; } = -1;
        public bool SoulDashing => SoulOut && TimeMs < soulDashUntilMs;

        long soulDashUntilMs, soulDashReadyMs, soulBladeReadyMs, soulLeftMs, incenseUntilMs, nextWraithMs, nextCrowMs, castUntilMs;
        Vec2 bodyAt, soulDashDir;
        Place bodyIn;
        int crowNumber, mindMs;
        string mindOf, leftHow;
        bool lateHome;

        /// <summary>Lands in which the player has sat through at least one eye.</summary>
        public int LandsOpened { get { int n = 0; if (Veins != null) foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Town }) for (int i = 0; i < Veins.Eyes; i++) if (HasOpened(land, i)) { n++; break; } return n; } }
        /// <summary>A soul that has never listened to the ground of other places does not know its way out.</summary>
        /// <summary>From the fourth realm to the fifth. Nothing opens it yet.</summary>
        public bool KnowsWayUp => Terrain != null && Heard.Contains("ground_breathed") && TrustingLands >= Terrain.TrustedLands && LandsOwed.Count == 0;
        public bool KnowsWayOut => Realm == Realm.Soul ? KnowsWayUp : Realm != Realm.Core || Souls == null || LandsOpened >= Souls.Lands;

        // ---- leaving and coming back ----

        public bool HasSoulArt => Souls != null && Way != null && Realm >= Realm.Soul;
        public string WhyNotLeave => !HasSoulArt ? "realm" : !InLand || AtSky || AtMount || AtNether ? "where" : !IsSafePoint ? "busy" : SoulMilli < Souls.Least * 1000 ? "weak" : null;

        public void LeaveBody()
        {
            if (SoulOut || WhyNotLeave != null) return;
            Gazing = false;
            StepOut(SoulPhase.Out);
            soulLeftMs = TimeMs;
            nextWraithMs = TimeMs + Souls.WraithFirstMs;
            Lost.Clear();
            foreach (LostDef l in Souls.Lost) if (l.Land == Place && !IsHelped(l)) Lost.Add(NewLost(l));
            if (Incense > 0 && !BodyGuarded) { Incense--; incenseUntilMs = TimeMs + Souls.IncenseMs; }
            leftHow = Incensed ? "incense" : BodyGuarded ? "guarded" : ""; // said in the next tick: a key is pressed between two of them, where nobody would hear it
        }

        void StepOut(SoulPhase how)
        {
            Soul = how;
            bodyAt = PlayerPos;
            bodyIn = Place;
            SoulPos = OverGround(PlayerPos + PlayerFacing * 0.6f);
            SoulFacing = PlayerFacing;
            soulDashUntilMs = soulDashReadyMs = soulBladeReadyMs = 0;
            PlayerMoving = false;
            buffered = Command.None;
            Wraiths.Clear(); Crows.Clear(); Shards.Clear(); Lost.Clear();
            mindOf = null;
        }

        /// <summary>Back along the cord, on foot as it were. It takes as long as it is far.</summary>
        public void CallSoulHome()
        {
            if (Soul != SoulPhase.Out) return;
            if (Borrower != BorrowerState.None) { Refuse("soul_shut"); return; }
            Soul = SoulPhase.Homing;
        }

        void EnterBody(string how)
        {
            Soul = SoulPhase.In;
            Borrower = BorrowerState.None;
            Wraiths.Clear(); Crows.Clear(); Shards.Clear(); Lost.Clear();
            incenseUntilMs = 0;
            SoulMoving = false;
            Emit(EventKind.SoulCameHome, PlayerPos, SoulMilli / 1000, how);
        }

        Vec2 OverGround(Vec2 p)
        {
            Vec2 f = Floor;
            p = new Vec2(Math.Max(0.4f, Math.Min(f.X - 0.4f, p.X)), Math.Max(0.4f, Math.Min(f.Y - 0.2f, p.Y)));
            Vec2 cord = p - PlayerPos;
            return Souls != null && cord.Length > Souls.Cord ? PlayerPos + cord.NormalizedOr(Vec2.Zero) * Souls.Cord : p;
        }

        /// <summary>Before anything else in a tick. While the soul is out the hands belong to it, and the body only stands there.</summary>
        void TickSoul(ref PlayerInput input)
        {
            if (Souls == null || !HasSoulArt && Soul == SoulPhase.In) return;
            if (!PlayerAlive) { if (SoulOut) EnterBody("dead"); return; }
            if (!SoulOut) { SoulMilli = Math.Min(SoulMost * 1000, SoulMilli + Souls.RestPerSecond * TickMs); return; }
            if (Place != bodyIn || Borrower == BorrowerState.None && Vec2.Distance(PlayerPos, bodyAt) > 0.3f) { EnterBody("moved"); return; } // the sea or the watch has it
            if (leftHow != null) { Emit(EventKind.SoulLeft, PlayerPos, 0, leftHow); leftHow = null; }
            PlayerInput mine = input;
            input = new PlayerInput { AimPoint = PlayerPos + PlayerFacing };
            if (Soul == SoulPhase.Homing)
            {
                Vec2 back = PlayerPos - SoulPos;
                float step = Souls.HomeSpeed * Dt;
                SoulMoving = true;
                SoulFacing = back.NormalizedOr(SoulFacing);
                if (back.Length <= step + 0.3f) { EnterBody("home"); return; }
                SoulPos += SoulFacing * step;
                TickWraiths();
                return;
            }
            MoveSoul(mine);
            if (Soul == SoulPhase.Cast) { TickCast(); return; }
            if (Soul != SoulPhase.Out) return;
            if (mine.Press == Command.Slash) StrikeAsSoul();
            TickBorrower();
            if (Soul != SoulPhase.Out) return;
            if (Borrower == BorrowerState.None)
            {
                SoulMilli -= (Souls.DrainPerSecond + (Vec2.Distance(SoulPos, PlayerPos) > Souls.FarFrom ? Souls.FarDrain : 0)) * TickMs;
                if (SoulMilli <= 0) { SoulSpent(); return; }
                TickWraiths();
                if (Soul != SoulPhase.Out) return;
                TickLost();
                TickCrows();
                if (Soul != SoulPhase.Out) return;
                if (SoulMilli <= 0) { SoulSpent(); return; }
            }
            TickMinds();
        }

        void MoveSoul(PlayerInput mine)
        {
            Vec2 move = mine.Move.LengthSq > 1 ? mine.Move.NormalizedOr(Vec2.Zero) : mine.Move;
            Vec2 aim = (mine.AimPoint - SoulPos).NormalizedOr(SoulFacing);
            if (mine.Press == Command.Dash && TimeMs >= soulDashReadyMs)
            {
                soulDashDir = move.NormalizedOr(aim);
                soulDashUntilMs = TimeMs + Souls.DashMs;
                soulDashReadyMs = TimeMs + Souls.DashCooldownMs;
                Emit(EventKind.SoulDashed, SoulPos);
            }
            SoulFacing = aim;
            Vec2 before = SoulPos;
            SoulPos = OverGround(SoulPos + (SoulDashing ? soulDashDir * (Souls.DashSpeed * Dt) : move * (Souls.Speed * Dt)));
            SoulMoving = Vec2.Distance(before, SoulPos) > 0.005f;
        }

        void SoulSpent()
        {
            SoulMilli = 0;
            PlayerHp = Math.Max(1, PlayerHp * (100 - Souls.SpentPercent) / 100);
            EnterBody("spent");
        }

        /// <summary>A thought with an edge. It passes through everything that has a body.</summary>
        void StrikeAsSoul()
        {
            if (TimeMs < soulBladeReadyMs) return;
            soulBladeReadyMs = TimeMs + Souls.BladeMs;
            if (Borrower == BorrowerState.None) SoulMilli -= Souls.BladeCost * 1000;
            Emit(EventKind.SoulStruck, SoulPos);
            bool Hits(Vec2 at, float wide) => Geometry.InArc(SoulPos, SoulFacing, Souls.BladeRange + wide, Souls.BladeArc, at);
            foreach (Wraith g in Wraiths)
            {
                if (g.Leaving || !Hits(g.Position, 0.4f)) continue;
                g.EnterMs = 0;
                g.StunnedUntilMs = TimeMs + 500;
                g.Position += SoulFacing * 0.8f;
                if (--g.Hp <= 0) { g.Leaving = true; g.LeftMs = TimeMs; }
                Emit(EventKind.WraithCut, g.Position, g.Hp);
            }
            for (int i = Crows.Count - 1; i >= 0; i--)
                if (Hits(Crows[i].Position, 0.4f)) { Emit(EventKind.CrowCut, Crows[i].Position); Crows.RemoveAt(i); nextCrowMs = Math.Max(nextCrowMs, TimeMs + Souls.CrowEveryMs); }
            if (Borrower == BorrowerState.None || Borrower == BorrowerState.Kneeling || !Hits(PlayerPos, 0.4f)) return;
            if (Borrower != BorrowerState.Open || threadCut) { Emit(EventKind.ThreadHeld, PlayerPos); return; }
            threadCut = true;
            Threads--;
            Emit(EventKind.ThreadSevered, PlayerPos, Threads);
            if (Threads <= 0) { SetBorrower(BorrowerState.Kneeling); Heard.Add("borrower_met"); Emit(EventKind.BorrowerKneels, PlayerPos); }
        }

        void SoulHit(int amount)
        {
            SoulMilli = Math.Max(0, SoulMilli - amount * 1000);
            Emit(EventKind.SoulHurt, SoulPos, amount);
        }

        // ---- an empty body ----

        public readonly List<Wraith> Wraiths = new List<Wraith>();
        public bool Incensed => TimeMs < incenseUntilMs;
        public int IncenseLeftMs => (int)Math.Max(0, incenseUntilMs - TimeMs);
        /// <summary>Somebody living is close by, or somebody who is not has promised to look after it.</summary>
        public bool BodyGuarded => BorrowEnd == "lent" || BorrowEnd == "called" || Beside(CompanionsDef.Dog) || IsQuiet(Place) || WildFolk.Exists(v => IsHere(v) && Vec2.Distance(v.Position, PlayerPos) <= Souls.GuardReach);
        /// <summary>0 to 1: how far the nearest of them has got into it.</summary>
        public float Taking { get { int most = 0; foreach (Wraith g in Wraiths) most = Math.Max(most, g.EnterMs); return Souls == null ? 0 : most / (float)Souls.WraithEnterMs; } }

        void TickWraiths()
        {
            bool safe = Incensed || BodyGuarded;
            if (!safe && TimeMs >= nextWraithMs && Wraiths.FindAll(g => !g.Leaving).Count < Souls.WraithMost)
            {
                nextWraithMs = TimeMs + Souls.WraithEveryMs;
                double a = new StableRandom(Seed, "soul.wraith", TimeMs.ToString()).Next(360) * Math.PI / 180;
                Vec2 f = Floor, at = PlayerPos + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * Souls.WraithFrom;
                var g = new Wraith { Hp = Souls.WraithHp, Position = new Vec2(Math.Max(0.5f, Math.Min(f.X - 0.5f, at.X)), Math.Max(0.5f, Math.Min(f.Y - 0.5f, at.Y))) };
                Wraiths.Add(g);
                Emit(EventKind.WraithCame, g.Position);
            }
            for (int i = Wraiths.Count - 1; i >= 0; i--)
            {
                Wraith g = Wraiths[i];
                Vec2 to = PlayerPos - g.Position;
                if (safe && !g.Leaving) { g.Leaving = true; g.LeftMs = TimeMs; }
                if (g.Leaving) { g.Position -= to.NormalizedOr(new Vec2(1, 0)) * (Souls.WraithSpeed * 1.5f * Dt); if (TimeMs - g.LeftMs > 1200) Wraiths.RemoveAt(i); continue; }
                if (TimeMs < g.StunnedUntilMs) continue;
                if (to.Length > 0.7f) { g.EnterMs = 0; g.Position += to.NormalizedOr(Vec2.Zero) * Math.Min(to.Length, Souls.WraithSpeed * Dt); continue; }
                if (g.EnterMs == 0) Emit(EventKind.WraithEnters, g.Position);
                g.EnterMs += TickMs;
                if (g.EnterMs < Souls.WraithEnterMs) continue;
                BodyTaken(Fate("soul.taken." + Day, 5).ToString());
                return;
            }
        }

        /// <summary>It wanted a day, and has had one. Nobody asked where the legs would end up.</summary>
        void BodyTaken(string how)
        {
            PassDays(1);
            Coins -= Math.Min(Coins, Souls.TakenCoins);
            var marks = new List<Vec2>();
            foreach (LandmarkDef l in Land.Def.Landmarks) if (LandMap.Ground.Points.TryGetValue(l.Id, out Vec2 at) && !IsSunk(at + new Vec2(0, -1)) && Vec2.Distance(at, PlayerPos) > 4) marks.Add(at + new Vec2(0, -1));
            PlayerPos = Resolve(how == "borrowed" ? CampAt + new Vec2(0, -1) : marks.Count == 0 ? PlayerPos : marks[Fate("soul.where." + Day, marks.Count)], Tuning.PlayerRadius);
            Heard.Add("body_taken");
            Emit(EventKind.BodyTaken, PlayerPos, 0, how);
            EnterBody("taken");
        }

        public bool CanBuyIncense => Free && HasSoulArt && Incense < Souls.IncenseMost && Coins >= Souls.IncenseCoins;
        public void BuyIncense() { if (CanBuyIncense) { Coins -= Souls.IncenseCoins; Incense++; } }

        // ---- those who did not find the way ----

        public readonly List<LostSoul> Lost = new List<LostSoul>();
        public readonly List<Crow> Crows = new List<Crow>();
        readonly Dictionary<string, List<Vec2>> lostSpots = new Dictionary<string, List<Vec2>>();
        string lostSpotsFor;

        /// <summary>Drawn apart from everything else, so nothing in an older world moves. A soul has no use for paths, so neither has this.</summary>
        public List<Vec2> SpotsOf(LostDef l)
        {
            if (lostSpotsFor != Seed) { lostSpots.Clear(); lostSpotsFor = Seed; }
            if (lostSpots.TryGetValue(l.Id, out List<Vec2> known)) return known;
            PlainMap map = MapOf(StateOf(l.Land));
            LandDef land = StateOf(l.Land).Def;
            var floor = new Vec2(land.Width, land.Height);
            var r = new StableRandom(Seed, "soul", l.Id);
            var spots = new List<Vec2>();
            int count = l.Kind == LostKind.Lead ? 1 : l.Kind == LostKind.Echo ? 6 : 4;
            for (int i = 0; spots.Count < count; i++)
            {
                float slack = (float)Math.Pow(0.99, Math.Max(0, i - 200));
                var at = new Vec2(3 + r.Cm(floor.X - 6), 3 + r.Cm(floor.Y - 6));
                bool free = !map.Ground.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.5f);
                if (l.Kind == LostKind.Lead) { float d = Vec2.Distance(at, map.Ground.Points[l.Home]); free &= d >= 18 * slack && d <= 27 / slack; }
                else if (spots.Count > 0)
                {
                    float d = Vec2.Distance(at, spots[spots.Count - 1]);
                    free &= d >= 6 * slack && d <= 11 / slack && Vec2.Distance(at, spots[0]) <= 16 / slack && !spots.Exists(s => Vec2.Distance(s, at) < 5 * slack);
                }
                foreach (LostDef other in Souls.Lost) if (other.Land == l.Land && lostSpots.TryGetValue(other.Id, out List<Vec2> taken)) free &= Vec2.Distance(taken[0], at) >= (spots.Count == 0 ? 14 : 2) * slack;
                if (!free) continue;
                spots.Add(at);
                i = 0;
            }
            return lostSpots[l.Id] = spots;
        }

        LostSoul NewLost(LostDef l) { foreach (LostDef x in Souls.Lost) if (x.Land == l.Land) SpotsOf(x); List<Vec2> s = SpotsOf(l); int at = l.Kind == LostKind.Hide ? Math.Max(0, s.FindIndex(p => Vec2.Distance(p, PlayerPos) > 6)) : 0; return new LostSoul { Def = l, Spots = s, Step = at, Position = s[at], Start = s[at], Courage = Souls.Courage }; } // a child saw who was coming

        /// <summary>The child covers its eyes, then looks. True while it looks.</summary>
        public bool ChildLooks => TimeMs % (Souls.ChildFreeMs + Souls.ChildLookMs) >= Souls.ChildFreeMs;
        /// <summary>How long until it does, 0 while it does.</summary>
        public int ChildLooksIn => (int)Math.Max(0, Souls.ChildFreeMs - TimeMs % (Souls.ChildFreeMs + Souls.ChildLookMs));
        public LostSoul Led => Lost.Find(l => l.Following);

        void TickLost()
        {
            for (int i = Lost.Count - 1; i >= 0; i--)
            {
                LostSoul l = Lost[i];
                float d = Vec2.Distance(SoulPos, l.Position);
                switch (l.Def.Kind)
                {
                    case LostKind.Lead: TickLed(l, d); break;
                    case LostKind.Echo:
                        if (l.Step > 0 && TimeMs - l.StepMs > Souls.NoteMs) { l.Step = 0; l.Position = l.Spots[0]; Emit(EventKind.EchoLost, l.Position, 0, l.Def.Id); break; }
                        if (d > Souls.NoteReach) break;
                        Meet(l);
                        Emit(EventKind.EchoHeard, l.Position, l.Step, l.Def.Id);
                        if (++l.Step >= l.Spots.Count) { Help(l); break; }
                        l.Position = l.Spots[l.Step];
                        l.StepMs = TimeMs;
                        break;
                    default:
                        if (d > Souls.ChildSees) break;
                        Meet(l);
                        l.Facing = (SoulPos - l.Position).NormalizedOr(l.Facing);
                        if (d <= Souls.ChildReach) { Help(l); break; }
                        bool settled = TimeMs % (Souls.ChildFreeMs + Souls.ChildLookMs) >= Souls.ChildFreeMs + 250; // nobody stops on the spot
                        if (!settled || !SoulMoving || TimeMs < l.HeldUntilMs) break;
                        for (int k = 0, from = l.Step; k < l.Spots.Count; k++) if (k != from && (l.Step == from || Vec2.Distance(l.Spots[k], SoulPos) > Vec2.Distance(l.Spots[l.Step], SoulPos))) l.Step = k; // wherever is farthest
                        l.HeldUntilMs = TimeMs + 400;
                        Emit(EventKind.ChildFled, l.Position, 0, l.Def.Id);
                        l.Position = l.Spots[l.Step];
                        break;
                }
            }
        }

        void Meet(LostSoul l) { if (Heard.Add("soul.met." + l.Def.Id)) Emit(EventKind.LostMet, l.Position, 0, l.Def.Id); }

        void TickLed(LostSoul l, float d)
        {
            if (!l.Following)
            {
                if (d > Souls.Reach || Led != null) return;
                bool first = !HasMet(l.Def);
                Meet(l);
                l.Following = true;
                l.Courage = Souls.Courage;
                nextCrowMs = TimeMs + Souls.CrowEveryMs;
                if (!first) Emit(EventKind.LostFollows, l.Position, 0, l.Def.Id);
            }
            if (Vec2.Distance(l.Position, LandMap.Ground.Points[l.Def.Home]) <= Souls.HomeReach) { Help(l); return; }
            l.Walking = false;
            if (TimeMs < l.HeldUntilMs || d < 1.1f || d > Souls.LeadReach) return;
            l.Facing = (SoulPos - l.Position).NormalizedOr(l.Facing);
            l.Walking = true;
            l.Position += l.Facing * (Souls.LeadSpeed * Dt);
        }

        void Help(LostSoul l)
        {
            Lost.Remove(l);
            Crows.Clear();
            Heard.Add("soul.home." + l.Def.Id);
            Years++;
            Coins += Souls.HelpCoins;
            SoulMilli = Math.Min(SoulMost * 1000, SoulMilli + Souls.HelpGift * 1000);
            Learn("deed", Gates?.HelpGain ?? 0);
            Emit(EventKind.LostHome, l.Position, SoulsHelped, l.Def.Id);
            if (SoulsHelped == Souls.Lost.Count && Goods != null) Gain(NineCloth, "given", null);
        }

        void TickCrows()
        {
            LostSoul led = Led;
            if (led == null) { Crows.Clear(); return; }
            if (TimeMs >= nextCrowMs && Crows.Count < 2)
            {
                nextCrowMs = TimeMs + Souls.CrowEveryMs;
                double a = (++crowNumber * 137 % 360) * Math.PI / 180;
                Crows.Add(new Crow { Number = crowNumber, Position = led.Position + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * 9, PhaseMs = TimeMs });
                Emit(EventKind.CrowCame, Crows[Crows.Count - 1].Position);
            }
            for (int i = Crows.Count - 1; i >= 0; i--)
            {
                Crow c = Crows[i];
                Vec2 to = led.Position - c.Position;
                if (c.Aiming)
                {
                    if (c.PhaseMs + Souls.CrowAimMs - TimeMs > Souls.CrowLockMs) c.Dir = (led.Walking ? to + led.Facing * (Souls.LeadSpeed * (Souls.CrowLockMs / 1000f + to.Length / 15)) : to).NormalizedOr(c.Dir); // where they will be, so stopping helps too
                    if (TimeMs < c.PhaseMs + Souls.CrowAimMs) continue;
                    c.Aiming = false; c.Diving = true; c.Hit = false; c.From = c.Position; c.PhaseMs = TimeMs;
                    Emit(EventKind.CrowDives, c.Position);
                }
                else if (c.Diving)
                {
                    c.Position += c.Dir * (15 * Dt);
                    if (!c.Hit && Vec2.Distance(c.Position, led.Position) <= 0.6f)
                    {
                        c.Hit = true;
                        led.HeldUntilMs = TimeMs + 900;
                        led.Position += (led.Start - led.Position).NormalizedOr(Vec2.Zero) * Math.Min(2.5f, Vec2.Distance(led.Start, led.Position));
                        led.Courage--;
                        Emit(EventKind.LostPecked, led.Position, led.Courage, led.Def.Id);
                        if (led.Courage <= 0) { led.Following = false; led.Position = led.Start; Crows.Clear(); SoulHit(10); Emit(EventKind.LostFled, led.Start, 0, led.Def.Id); return; }
                    }
                    if (Vec2.Distance(c.From, c.Position) < 10) continue;
                    c.Diving = false;
                    if (++c.Dives >= 2) Crows.RemoveAt(i);
                }
                else if (to.Length > 5) c.Position += to.NormalizedOr(Vec2.Zero) * (7 * Dt);
                else { c.Aiming = true; c.PhaseMs = TimeMs; c.Dir = to.NormalizedOr(new Vec2(0, -1)); Emit(EventKind.CrowAims, c.Position); }
            }
        }

        // ---- what the living do not say ----

        void TickMinds()
        {
            string near = null;
            foreach (Villager v in WildFolk) if (IsHere(v) && !IsHeir(v.Def.Id) && Vec2.Distance(v.Position, SoulPos) <= Souls.Reach && MindOf(v.Def.Trade) != null) near = v.Def.Trade;
            if (near == null || near != mindOf) { mindOf = near; mindMs = 0; if (near == null && AtPlain) SeeCrate(); return; }
            mindMs += TickMs;
            if (mindMs < Souls.MindMs) return;
            string what = MindOf(near);
            Heard.Add(what);
            mindOf = null;
            Emit(EventKind.MindHeard, SoulPos, 0, what);
        }

        /// <summary>The next thing a soul would notice about somebody, or null: first what they think, later what is tied round them.</summary>
        string MindOf(string trade)
        {
            if (Array.IndexOf(MindTrades, trade) < 0) return null;
            if (SoulsHelped > 0 && Array.IndexOf(SoulDef.KnotTrades, trade) >= 0 && !Heard.Contains("knot." + trade)) return "knot." + trade;
            return Heard.Contains("mind." + trade) ? null : "mind." + trade;
        }
        public static readonly string[] MindTrades = { "noodle", "thatcher", "drummer", "peddler", "carter", "dikekeeper", "saltmaker", "lampman", "diver", "shrinekeeper", "innkeeper", "captain", "scribe", "lanternsmith", "fence", "tinker" };
        public int KnotsSeen { get { int n = 0; foreach (string t in SoulDef.KnotTrades) if (Heard.Contains("knot." + t)) n++; return n; } }

        void SeeCrate()
        {
            if (!CampFound || SoulsHelped == 0 || Heard.Contains("crate_child") || Vec2.Distance(SoulPos, CampAt) > Souls.Reach) return;
            Heard.Add("crate_child");
            Emit(EventKind.MindHeard, CampAt, 0, "crate_child");
        }

        // ---- thrown out by a blow ----

        public readonly List<Vec2> Shards = new List<Vec2>();
        public int CastLeftMs => Soul == SoulPhase.Cast ? (int)Math.Max(0, castUntilMs - TimeMs) : 0;

        /// <summary>Once a day the blow that should have ended it finds nobody home. Whoever gathers what fell off and gets back in time lives.</summary>
        bool CastsSoul()
        {
            if (!HasSoulArt || SoulOut || Storming || Sparring || OnRiver || CastDay == Day) return false;
            CastDay = Day;
            PlayerHp = 1;
            Begin(PlayerAction.None);
            ClearArts();
            Sword = SwordLeg.None;
            StepOut(SoulPhase.Cast);
            castUntilMs = TimeMs + Souls.CastMs;
            int turn = Fate("soul.cast." + Day, 360);
            for (int i = 0; i < Souls.Shards; i++) { double a = (turn + i * 360.0 / Souls.Shards) * Math.PI / 180; Shards.Add(OverGround(PlayerPos + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * Souls.ShardAt)); }
            Emit(EventKind.SoulCast, PlayerPos);
            return true;
        }

        void TickCast()
        {
            for (int i = Shards.Count - 1; i >= 0; i--) if (Vec2.Distance(Shards[i], SoulPos) <= 0.8f) { Emit(EventKind.ShardTaken, Shards[i], Shards.Count - 1); Shards.RemoveAt(i); }
            if (Shards.Count == 0 && Vec2.Distance(SoulPos, PlayerPos) <= 0.8f)
            {
                PlayerHp = Math.Max(1, MaxHp * Souls.CastPercent / 100);
                EnterBody("saved");
                return;
            }
            if (TimeMs < castUntilMs) return;
            PlayerHp = 0;
            EnterBody("late");
            FallDown();
        }

        // ---- the third storm ----

        /// <summary>What the bolts look for.</summary>
        Vec2 StormAim => Soul == SoulPhase.Storm ? SoulPos : PlayerPos;
        bool StormEvaded => Soul == SoulPhase.Storm ? SoulDashing : PlayerInvulnerable;
        public bool StormWantsHome => Soul == SoulPhase.Storm && BoltsLeft == 0 && Bolts.Count == 0;
        public int StormHomeLeftMs => StormWantsHome && trialEndMs >= 0 ? (int)Math.Max(0, trialEndMs - TimeMs) : 0;

        void CallSoulOut() { StepOut(SoulPhase.Storm); lateHome = false; Emit(EventKind.SoulCast, PlayerPos, 0, "storm"); }

        /// <summary>True once it is in the body again. Whoever dawdles is pulled in, and it shows.</summary>
        bool SoulBackFromStorm()
        {
            if (Soul != SoulPhase.Storm) return true;
            if (trialEndMs < 0) trialEndMs = TimeMs + Souls.CastMs;
            if (Vec2.Distance(SoulPos, PlayerPos) > 0.9f) { if (TimeMs < trialEndMs) return false; lateHome = true; }
            EnterBody("storm");
            return true;
        }

        // ---- who wears it meanwhile ----

        public BorrowerState Borrower { get; private set; }
        public BorrowerBlow BorrowerBlow { get; private set; }
        public int Threads { get; private set; }
        public Vec2 BorrowerDir { get; private set; }
        public long BorrowerMs => TimeMs - borrowerSinceMs;
        public int BorrowerWind => BorrowerBlow == BorrowerBlow.Whirl ? Souls.BorrowerWhirlMs : Souls.BorrowerWindMs;
        public string BorrowEnd => Array.Find(BorrowEnds, e => Heard.Contains("borrow_end." + e));
        public bool BorrowerComes => Souls != null && AtPlain && BorrowEnd == null && KnotsSeen == SoulDef.KnotTrades.Length && Heard.Contains("crate_child");
        long borrowerSinceMs;
        int borrowerTurn;
        bool threadCut;

        void SetBorrower(BorrowerState s) { Borrower = s; borrowerSinceMs = TimeMs; }

        void TickBorrower()
        {
            if (Borrower == BorrowerState.None)
            {
                if (!BorrowerComes || TimeMs - soulLeftMs < Souls.BorrowerAfterMs || Vec2.Distance(SoulPos, PlayerPos) < 4 || Led != null || Hunted) return;
                Wraiths.Clear();
                Threads = Souls.Threads;
                borrowerTurn = 0;
                SoulMilli = Math.Max(SoulMilli, SoulMost * 1000 * 7 / 10); // it is not here to win by waiting
                SetBorrower(BorrowerState.Walking);
                Emit(EventKind.BorrowerStands, PlayerPos);
                return;
            }
            LeaveLair(); // nothing out here takes it for prey
            Vec2 to = SoulPos - PlayerPos;
            void Walk(Vec2 goal, float speed)
            {
                Vec2 facing = PlayerFacing;
                Vec2 next = StepTowards(PlayerPos, goal, speed * Dt, Tuning.PlayerRadius, ref facing);
                PlayerMoving = Vec2.Distance(next, PlayerPos) > 0.001f;
                PlayerPos = next;
                PlayerFacing = facing;
            }
            PlayerMoving = false;
            switch (Borrower)
            {
                case BorrowerState.Walking:
                    if (Vec2.Distance(PlayerPos, CampAt) > 2.2f) Walk(CampAt, Souls.BorrowerWalk);
                    if (to.Length <= 3.6f && BorrowerMs > 1200) { SetBorrower(BorrowerState.Stalking); Emit(EventKind.BorrowerTurns, PlayerPos); }
                    break;
                case BorrowerState.Stalking:
                    BorrowerBlow = (BorrowerBlow)(new[] { 0, 1, 2, 1, 0, 2 }[borrowerTurn % 6]);
                    float reach = BorrowerBlow == BorrowerBlow.Leap ? Souls.BorrowerLeap * 0.8f : (BorrowerBlow == BorrowerBlow.Cut ? Souls.BorrowerCut : Souls.BorrowerWhirl) * 0.7f;
                    if (to.Length > reach && BorrowerMs < 2600) { Walk(SoulPos, Souls.BorrowerSpeed); break; }
                    BorrowerDir = to.NormalizedOr(PlayerFacing);
                    SetBorrower(BorrowerState.Winding);
                    Emit(EventKind.BorrowerWinds, PlayerPos, (int)BorrowerBlow);
                    break;
                case BorrowerState.Winding:
                    if (BorrowerWind - BorrowerMs > Souls.BorrowerLockMs) BorrowerDir = to.NormalizedOr(BorrowerDir);
                    PlayerFacing = BorrowerDir;
                    if (BorrowerMs < BorrowerWind) break;
                    Emit(EventKind.BorrowerStrikes, PlayerPos, (int)BorrowerBlow);
                    borrowerTurn++;
                    if (BorrowerBlow == BorrowerBlow.Leap) { threadCut = false; SetBorrower(BorrowerState.Leaping); break; }
                    if (BorrowerBlow == BorrowerBlow.Whirl ? to.Length <= Souls.BorrowerWhirl : Geometry.InArc(PlayerPos, BorrowerDir, Souls.BorrowerCut, 120, SoulPos)) BorrowerHits();
                    if (Borrower == BorrowerState.Winding) OpenSeams();
                    break;
                case BorrowerState.Leaping:
                    Vec2 at = Resolve(PlayerPos + BorrowerDir * (Souls.BorrowerLeap / 0.35f * Dt), Tuning.PlayerRadius);
                    PlayerPos = at;
                    PlayerMoving = true;
                    if (!threadCut && Vec2.Distance(at, SoulPos) <= 0.9f) { threadCut = true; BorrowerHits(); if (Borrower == BorrowerState.None) return; }
                    if (BorrowerMs >= 350) OpenSeams();
                    break;
                case BorrowerState.Open:
                    if (BorrowerMs >= Souls.BorrowerOpenMs || threadCut && BorrowerMs >= 500) SetBorrower(BorrowerState.Stalking);
                    break;
            }
        }

        void OpenSeams() { threadCut = false; SetBorrower(BorrowerState.Open); Emit(EventKind.SeamsOpen, PlayerPos); }

        void BorrowerHits()
        {
            if (SoulDashing) { Emit(EventKind.PlayerEvaded, SoulPos); return; }
            SoulHit(Souls.BorrowerHurt);
            if (SoulMilli > 0) return;
            Borrower = BorrowerState.None;
            Heard.Add("borrower_met");
            BodyTaken("borrowed");
        }

        public bool CanEndBorrower(string how) => Borrower == BorrowerState.Kneeling && (how != "called" || Years > Souls.BorrowerYears);
        /// <summary>lent: one day, freely. called: by a name, which costs. sewn: out, for good.</summary>
        public void EndBorrower(string how)
        {
            if (!CanEndBorrower(how) || Array.IndexOf(BorrowEnds, how) < 0) return;
            Heard.Add("borrow_end." + how);
            if (how == "called") Years -= Souls.BorrowerYears;
            if (how == "lent") { PassDays(1); PlayerPos = Resolve(CampAt + new Vec2(0, -1), Tuning.PlayerRadius); }
            if (how != "sewn") PlayerHp = MaxHp;
            if (Goods != null) Gain(how == "lent" ? DoubleThread : how == "called" ? CalledRing : SoulNeedle, "given", null);
            EnterBody("whole");
            TickWildFolk();
        }

        bool IsBorrower(string id) => Souls != null && id == Souls.Borrower.Id;

        // ---- for the automatic run and the tests ----

        public void RehearseSoul()
        {
            if (Souls == null) return;
            while (Realm < Realm.Soul) { if (Grades[(int)Realm] == Grade.None) Grades[(int)Realm] = Grade.Sound; Realm++; }
            Progress = 0;
            PlayerHp = MaxHp;
            QiMilli = MaxQi * 1000;
            SoulMilli = SoulMost * 1000;
        }
        /// <summary>Everything that has to be known before it stands up.</summary>
        public void RehearseBorrower()
        {
            Heard.Add("camp_found"); Heard.Add("crate_child");
            foreach (string t in SoulDef.KnotTrades) Heard.Add("knot." + t);
            if (SoulsHelped == 0) Heard.Add("soul.home." + Souls.Lost[0].Id);
        }
        public void RehearseSoulAt(Vec2 at) { if (SoulOut) SoulPos = OverGround(at); }
    }

    /// <summary>Walking without a body, in words.</summary>
    public sealed partial class GameFlow
    {
        void PressSoulKey()
        {
            World w = World;
            if (w.Soul == SoulPhase.Out) { if (w.Borrower == BorrowerState.Kneeling) OpenBorrower(); else if (w.Borrower != BorrowerState.None) Say("ui.soul.shut", 3); else w.CallSoulHome(); return; }
            if (w.SoulOut) return;
            string why = w.WhyNotLeave;
            if (why != null) Say("ui.soul.no_" + why, 3); else w.LeaveBody();
        }

        /// <summary>A soul has no hands: no bag, no doors, no talk.</summary>
        void PressAsSoul(GameAction a)
        {
            if (a >= GameAction.Choice1 && a <= GameAction.Choice10) { UseSlot(a - GameAction.Choice1); return; }
            switch (a)
            {
                case GameAction.SlotLeft: press = Command.Slash; break; // whatever the hands were holding, a soul has only this
                case GameAction.SlotSwift: press = Command.Dash; break;
                case GameAction.SlotRight: press = Command.Slash; break;
                case GameAction.Soul: PressSoulKey(); break;
                case GameAction.Interact: if (World.Borrower == BorrowerState.Kneeling) OpenBorrower(); break;
                case GameAction.Map: Open(GameScreen.Map); break;
                case GameAction.Back: Open(GameScreen.Pause); break;
                case GameAction.Help: Open(GameScreen.Help); break;
            }
        }

        LostDef LostOf(string id) => World.Souls.Lost.Find(l => l.Id == id);

        void SayFromSoul(GameEvent e)
        {
            World w = World;
            void Tell(string text, float s) { Message = Speak(text, null); MessageLeft = s; }
            string Way(LostDef l) => l.Home == null ? "" : " " + Fill(T("ui.soul.home_way"), T("ui.mark." + l.Home), T("ui.dir." + w.DirectionTo(w.LandMap.Ground.Points[l.Home])));
            switch (e.Kind)
            {
                case EventKind.SoulLeft: Say(w.Heard.Add("soul_first") ? "ui.soul.first" : e.Tag == "" ? "ui.soul.left" : "ui.soul.left_" + e.Tag, 6); break;
                case EventKind.SoulCameHome: if (e.Tag != "home" && e.Tag != "taken" && e.Tag != "whole" && e.Tag != "dead" && e.Tag != "late" && e.Tag != "storm") Say("ui.soul.back_" + e.Tag, 5); break;
                case EventKind.SoulCast: Say(e.Tag == "storm" ? "ui.soul.cast_storm" : "ui.soul.cast", 5); break;
                case EventKind.WraithCame: Say("ui.soul.wraith", 3, " " + T("ui.dir." + w.DirectionTo(e.Position))); break;
                case EventKind.WraithEnters: Say("ui.soul.wraith_in", 3); break;
                case EventKind.BodyTaken: Board("ui.soul.taken", T("ui.soul.taken_" + e.Tag), new List<TalkOption>()); break;
                case EventKind.LostMet: Tell(T("ui.soul.met." + e.Tag) + "\n" + T("ui.soul.how_" + LostOf(e.Tag).Kind.ToString().ToLowerInvariant()) + Way(LostOf(e.Tag)), 10); break;
                case EventKind.LostFollows: Tell(T("ui.soul.again") + Way(LostOf(e.Tag)), 5); break;
                case EventKind.LostPecked: Say("ui.soul.pecked", 2.5f); break;
                case EventKind.LostFled: Say("ui.soul.fled", 4); break;
                case EventKind.EchoLost: Say("ui.soul.echo_lost", 3); break;
                case EventKind.ChildFled: Say("ui.soul.child_fled", 2.5f); break;
                case EventKind.LostHome:
                    string text = T("ui.soul.done." + e.Tag) + "\n\n" + Fill(T("ui.soul.done"), w.Souls.HelpCoins, e.Amount, w.Souls.Lost.Count);
                    if (w.IsQuiet(w.Place)) text += "\n" + T("ui.soul.quiet");
                    if (e.Amount == w.Souls.Lost.Count) text += "\n\n" + T("ui.soul.all_nine");
                    Board("ui.soul.done.title", Speak(text, null), new List<TalkOption>());
                    break;
                case EventKind.MindHeard:
                    if (e.Tag == "crate_child") Board("ui.haul.camp", Speak(T("ui.soul.crate_child"), null), new List<TalkOption>());
                    else Tell(T("ui.soul." + e.Tag), 9);
                    break;
                case EventKind.BorrowerStands: Say("ui.soul.borrower_up", 7); break;
                case EventKind.BorrowerTurns: Say(w.Heard.Contains("borrower_met") ? "ui.soul.borrower_again" : "ui.soul.borrower_turns", 6); break;
                case EventKind.ThreadHeld: Say("ui.soul.thread_held", 2); break;
                case EventKind.BorrowerKneels: OpenBorrower(); break;
            }
        }

        void OpenBorrower()
        {
            World w = World;
            var list = new List<TalkOption>();
            foreach (string how in new[] { "lent", "called", "sewn" })
                if (w.CanEndBorrower(how)) list.Add(new TalkOption { Text = Fill(T("ui.soul.do_" + how), w.Souls.BorrowerYears), Pick = () => { w.EndBorrower(how); Open(GameScreen.Play); Board("ui.soul.borrower", Speak(T("ui.soul.end_" + how) + "\n\n" + Fill(T("ui.soul.end_gift"), NameOf(w.Goods.Find(how == "lent" ? VanDao.Core.World.DoubleThread : how == "called" ? VanDao.Core.World.CalledRing : VanDao.Core.World.SoulNeedle))), null), new List<TalkOption>()); } });
            Board("ui.soul.borrower", Speak(T(w.PastEnded ? "ui.soul.borrower_speaks_past" : "ui.soul.borrower_speaks"), null), list);
        }

        /// <summary>What keeps a soul busy, in one line, or null.</summary>
        string SoulHint
        {
            get
            {
                World w = World;
                if (w.Soul == SoulPhase.Cast) return Fill(T(w.Shards.Count > 0 ? "ui.soul.hint_cast" : "ui.soul.hint_cast_home"), w.Shards.Count, (w.CastLeftMs + 999) / 1000);
                if (w.StormWantsHome) return Fill(T("ui.soul.hint_storm_home"), (w.StormHomeLeftMs + 999) / 1000);
                if (w.Soul != SoulPhase.Out && w.Soul != SoulPhase.Homing) return null;
                if (w.Borrower == BorrowerState.Kneeling) return T("ui.soul.hint_kneels");
                if (w.Borrower == BorrowerState.Walking) return Fill(T("ui.soul.hint_walks"), T("ui.dir." + w.DirectionTo(w.PlayerPos)));
                if (w.Borrower != BorrowerState.None) return Fill(T("ui.soul.hint_fight"), w.Threads, w.SoulMilli / 1000);
                string s = Fill(T("ui.soul.hint"), w.SoulMilli / 1000, w.SoulMost);
                if (w.Taking > 0) return s + "\n" + T("ui.soul.hint_taking");
                if (w.Wraiths.Exists(g => !g.Leaving)) return s + "\n" + T("ui.soul.hint_wraith");
                if (w.Led is LostSoul led) return s + "\n" + Fill(T("ui.soul.hint_led"), T("ui.mark." + led.Def.Home), T("ui.dir." + w.DirectionTo(w.LandMap.Ground.Points[led.Def.Home])), led.Courage);
                if (w.Lost.Find(l => l.Def.Kind == LostKind.Echo && l.Step > 0) is LostSoul echo) return s + "\n" + Fill(T("ui.soul.hint_echo"), T("ui.dir." + w.DirectionTo(echo.Position)), echo.Step, echo.Spots.Count);
                LostSoul near = null;
                foreach (LostSoul l in w.Lost) if (near == null || Vec2.Distance(l.Position, w.SoulPos) < Vec2.Distance(near.Position, w.SoulPos)) near = l;
                return near == null ? s : s + "\n" + Fill(T("ui.soul.hint_listen"), T("ui.dir." + w.DirectionTo(near.Position)));
            }
        }

        string SoulTodo
        {
            get
            {
                World w = World;
                if (w.Souls == null || !w.HasSoulArt || !w.OverVein || w.SoulOut) return null;
                if (w.BorrowEnd == null && w.KnotsSeen > 0 && w.SoulsHelped > 0)
                    return T(w.BorrowerComes ? "ui.soul.todo_borrower" : w.KnotsSeen < SoulDef.KnotTrades.Length ? "ui.soul.todo_knots" : w.Heard.Contains("crate_child") ? "ui.soul.todo_plain" : w.CampFound ? "ui.soul.todo_crate" : "ui.soul.todo_camp");
                return w.IsQuiet(w.Place) ? null : Fill(T("ui.soul.todo"), w.Souls.Lost.FindAll(l => l.Land == w.Place && !w.IsHelped(l)).Count);
            }
        }

        void SoulOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Souls == null || !w.HasSoulArt || topic != null || w.OnRiver || w.IsHeir(id)) return;
            string trade = w.PersonOf(id)?.Def.Trade;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            if ((trade == "shrinekeeper" || trade == "peddler" || trade == "scribe") && w.CanBuyIncense) Do(Fill(T("talk.ask.incense"), w.Souls.IncenseCoins, w.Incense), () => { w.BuyIncense(); return T("talk." + trade + ".incense"); });
            if (Array.IndexOf(SoulDef.KnotTrades, trade) >= 0 && w.Heard.Contains("knot." + trade) && !w.Heard.Contains("knot_asked." + trade)) Do(T("talk.ask.knot"), () => { w.Hear("knot_asked." + trade); return T("talk." + trade + ".seam"); });
            if (trade == "abbot" && w.KnotsSeen > 0 && !w.Heard.Contains("knot_asked.abbot")) Do(T("talk.ask.knot_abbot"), () => { w.Hear("knot_asked.abbot"); return T("talk.abbot.seam"); });
            if (trade == "borrower") foreach (string what in new[] { "day", "child", "name" }) if (!w.Heard.Contains("borrower_told." + what)) { Do(T("talk.ask.borrower_" + what), () => { w.Hear("borrower_told." + what); return T("talk.borrower." + what); }); }
        }

        string SoulLine(string id) => World.Souls == null || id != World.Souls.Borrower.Id ? null : T("talk.borrower." + (World.Heard.Contains("borrower_told.name") ? "after" : "waiting"));

        /// <summary>For the map: who still waits, once met, and where they want to go.</summary>
        public IEnumerable<(string name, Vec2 at)> SoulMarks()
        {
            World w = World;
            if (w.Souls == null || !w.HasSoulArt || !w.OverVein) yield break;
            foreach (LostDef l in w.Souls.Lost)
                if (l.Land == w.Place && w.HasMet(l) && !w.IsHelped(l)) yield return (T("ui.soul.name." + l.Id), w.SpotsOf(l)[0]);
            if (w.SoulOut) yield return (T("ui.soul.body"), w.PlayerPos);
        }
    }
}
