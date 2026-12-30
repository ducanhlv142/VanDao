using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    public enum NamelessKind { /* drifts, and comes when it sees a light */ Drifter, /* slow, and takes long to remember */ Mourner, /* quick, and remembers quickly */ Runner }
    public enum NamelessState { Drift, Come, Cling, Stunned, Gone }

    /// <summary>How one kind of them moves, and how long a light has to rest on its face.</summary>
    public sealed class NamelessDef { public float Speed; public int NameMs; }

    /// <summary>The far bank: always dark, and what keeps somebody living there is the lamp in their own hand.</summary>
    public sealed class NetherDef : LandDef
    {
        public const string Market = "nmarket", Well = "nwell", Field = "nfield", Dike = "nwall", House = "nhouse", Tower = "ntower", Hill = "nhill", Bridge = "nbridge";
        public const string Rower = "rower", LanternMother = "lanternmother", DikeSon = "dikeson", NetMaker = "netmaker", Clerk = "nameclerk", LateGrown = "lategrown", LateChild = "latechild";
        public override Place Place => Place.Nether;
        public override string Hub => Market;
        public override Place EntryFrom => Place.Plain;
        /// <summary>Two who may one day live on the fields outside the dike.</summary>
        public readonly List<VillagerDef> Late = new List<VillagerDef>();
        public readonly NamelessDef[] Kinds = new NamelessDef[3];
        public int Fare, WarmMs, LampWarmMs, ReplyWarmMs, NameWarmMs, RefillPercent, CoverPercent, ColdMs, BackDays, FaintDays, FaintCoins;
        public int Posts, SpawnMs, Most, ClingPercent, ClingSlowPercent, StunMs, NameAngle, BrothCoins, BrothHp;
        public float SeeOpen, SeeCovered, SpawnFrom, NameReach, PostLight, HubLight;
        public int[] Rewards;
        public int EscortSpawnMs, EscortPacePercent, KidHoldMs, SpreadYears, StayPosts, LateYears;
        public float KidSpeed;

        public static NetherDef Parse(JsonObject o, CombatTuning tuning, Func<JsonObject, VillagerDef> person)
        {
            var d = new NetherDef();
            d.ReadLand(o, tuning, person, new[] { Market, Well, Field, Dike, House, Tower, Hill, Bridge }, new[] { Rower, LanternMother, DikeSon, NetMaker, Clerk });
            int Ticks(JsonObject p, string key) { int ms = p.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            int n = 0;
            foreach (object raw in o.List("late")) d.Late.Add(person(new JsonObject(raw, o.Where + ".late[" + n++ + "]")));
            foreach (string trade in new[] { LateGrown, LateChild }) if (!d.Late.Exists(v => v.Trade == trade)) throw new DataException(o.Where + ".late: nobody is the " + trade);
            JsonObject t = o.Object("lamp");
            d.WarmMs = Ticks(t, "warmMs"); d.LampWarmMs = Ticks(t, "postMs"); d.ReplyWarmMs = Ticks(t, "replyMs"); d.NameWarmMs = Ticks(t, "nameMs"); d.ColdMs = Ticks(t, "coldMs");
            d.RefillPercent = t.Int("refillPercent", 100, 10000); d.CoverPercent = t.Int("coverPercent", 100, 1000);
            d.SeeOpen = t.Float("seeOpen", 1, 20); d.SeeCovered = t.Float("seeCovered", 0.5f, 20); d.PostLight = t.Float("postLight", 1, 10); d.HubLight = t.Float("hubLight", 1, 12); d.Posts = t.Int("posts", 1, World.PostSpots);
            if (d.SeeCovered >= d.SeeOpen) throw new DataException(t.Where + ".seeCovered: covering the lamp would do nothing");
            if (d.ColdMs >= d.WarmMs) throw new DataException(t.Where + ".coldMs: cold from the first step");
            t.Done();
            t = o.Object("nameless");
            for (int i = 0; i < d.Kinds.Length; i++) { JsonObject k = t.Object(((NamelessKind)i).ToString().ToLowerInvariant()); d.Kinds[i] = new NamelessDef { Speed = k.Float("speed", 0.2f, 10), NameMs = Ticks(k, "nameMs") }; k.Done(); }
            d.SpawnMs = Ticks(t, "everyMs"); d.Most = t.Int("most", 0, 20); d.SpawnFrom = t.Float("from", 4, 30); d.ClingPercent = t.Int("clingPercent", 0, 1000); d.ClingSlowPercent = t.Int("clingSlowPercent", 0, 90); d.StunMs = Ticks(t, "stunMs"); d.NameReach = t.Float("nameReach", 1, 10); d.NameAngle = t.Int("nameAngle", 5, 180);
            if (d.SpawnFrom <= d.SeeCovered) throw new DataException(t.Where + ".from: they would come out of nowhere");
            var rewards = new List<int>();
            foreach (object raw in t.List("rewards")) rewards.Add(raw is double at && at >= 1 && at <= 1000 && at == Math.Floor(at) && (rewards.Count == 0 || at > rewards[rewards.Count - 1]) ? (int)at : throw new DataException(t.Where + ".rewards: must go up"));
            if (rewards.Count != 3) throw new DataException(t.Where + ".rewards: three of them");
            d.Rewards = rewards.ToArray();
            t.Done();
            t = o.Object("escort");
            d.EscortSpawnMs = Ticks(t, "everyMs"); d.EscortPacePercent = t.Int("pacePercent", 20, 100); d.KidHoldMs = Ticks(t, "holdMs"); d.KidSpeed = t.Float("speed", 0.5f, 12); d.SpreadYears = t.Int("spreadYears", 1, 60); d.StayPosts = t.Int("stayPosts", 0, d.Posts); d.LateYears = t.Int("lateYears", 1, 1000);
            t.Done();
            JsonObject m = o.Object("numbers");
            d.ReadPace(m);
            d.Fare = N(m, "fare"); d.BackDays = N(m, "backDays"); d.FaintDays = N(m, "faintDays"); d.FaintCoins = N(m, "faintCoins"); d.BrothCoins = N(m, "brothCoins"); d.BrothHp = N(m, "brothHp");
            m.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>Somebody who has forgotten what they were called. They want the warmth, not the player.</summary>
    public sealed class Nameless
    {
        public NamelessKind Kind;
        public NamelessState State;
        /// <summary>Only for the picture.</summary>
        public int Look;
        public Vec2 Position, Facing = new Vec2(0, -1);
        public long StateMs, GoneMs;
        /// <summary>How long the light has rested on this face.</summary>
        public int LitMs;
        /// <summary>The child it holds on to, or -1.</summary>
        public int Kid = -1;
        /// <summary>It left because it remembered, not because it was cut.</summary>
        public bool Named;
        internal Vec2 goal;
    }

    /// <summary>One of five who follow the lamp.</summary>
    public sealed class LampKid
    {
        public int Which;
        public Vec2 Position, Facing = new Vec2(0, -1);
        public bool Moving, Held, Away;
        public long HeldMs;
        internal readonly List<Vec2> Trail = new List<Vec2>();
    }

    /// <summary>The way over, the lamp in the hand, those without a name, what the dead and the living have to say to each other, and one long story.</summary>
    public sealed partial class World
    {
        public const int PostSpots = 8, KidCount = 5;
        public const string HandLamp = "charm.handlamp", NameCord = "ring.namecord", NameRobe = "robe.namecloth", FivePrints = "feet.fiveprints", FiveKnots = "belt.fiveknots", ChalkPin = "head.chalkpin";
        /// <summary>She stays with her boat, not at any landmark.</summary>
        static readonly Vec2 RowerStands = new Vec2(2.6f, 0.9f);
        /// <summary>Everybody the far bank brought into the world, on whichever side they stand now.</summary>
        public bool IsNetherFolk(string id) => Nether != null && (Nether.People.Exists(v => v.Id == id) || IsLate(id));
        public static readonly string[] NetherClues = { NetherDef.Well, NetherDef.Field, NetherDef.Bridge };
        /// <summary>Who among the dead has something to say, and to whom.</summary>
        public static readonly (string dead, string living)[] Messages = { (NetherDef.LanternMother, "lanternsmith"), (NetherDef.DikeSon, MountDef.Cook), (NetherDef.NetMaker, "fisher") };

        public NetherDef Nether => Wilds?.Nether;
        public bool AtNether => Place == Place.Nether;

        // ---- the ford ----

        (PlainMap land, Vec2 at) ford;
        /// <summary>A dry channel not far from the roof of the lost boat. Found apart and after everything else, so nothing in an older world moves.</summary>
        public Vec2 FordAt
        {
            get
            {
                PlainMap m = PlainLand;
                if (ReferenceEquals(ford.land, m)) return ford.at;
                WildMap g = m.Ground;
                var floor = new Vec2(Plain.Width, Plain.Height);
                var r = new StableRandom(Seed, "plain", "ford");
                HerbMap herbs = Alchemy == null ? null : HerbsOf(Place.Plain);
                var busy = new List<(Vec2 at, float far)> { (UpdraftAt, 5), (StairAt, 5) };
                foreach (Vec2 p in g.Gates.Values) busy.Add((p, 5));
                foreach (LandmarkDef l in Plain.Landmarks) busy.Add((g.Points[l.Id], l.Clear + 1.5f));
                foreach (Vec2 p in g.Nooks) busy.Add((p, 3));
                foreach (var l in m.Lairs) busy.Add((l.at, 7));
                if (Veins != null) foreach (Vec2 p in VeinOf(Place.Plain).Eyes) busy.Add((p, 4));
                if (herbs != null) { busy.Add((herbs.Furnace, 4)); foreach (var b in herbs.Beds) busy.Add((b.at, 3)); }
                if (Carting != null) busy.Add((CampAt, 6));
                if (Feud != null) { busy.Add((FeudCamp("swordelder"), 5)); busy.Add((FeudCamp("pillelder"), 5)); busy.Add((FeudCamp("flagmaker"), 5)); }
                if (Insight != null) { foreach (InsightPlace p in Insight.Places) if (p.Land == Place.Plain) busy.Add((SpotOf(p), 4)); busy.Add((InsightSpot(Place.Plain, InsightDef.Stall), 5)); }
                if (Beasts != null) foreach (string id in new[] { CompanionsDef.Hut, "weasel", "bowl" }) busy.Add((BeastSpot(Place.Plain, id), 4));
                Vec2 roof = g.Points["roof"];
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.99, Math.Max(0, i - 200)); // whatever is asked for, it ends
                    double turn = r.Next(3600) * Math.PI / 1800;
                if (Leading && i < 12) { Vec2 on = Nether.Entry - PlayerPos; turn = Math.Atan2(on.Y, on.X) + (r.Next(1800) - 900) * Math.PI / 1800; } // mostly from where the lamp is going
                    Vec2 at = roof + new Vec2((float)Math.Cos(turn), (float)Math.Sin(turn)) * (6 + r.Cm(6 + Math.Min(40, i / 40)));
                    if (at.X < 2.5f || at.Y < 2.5f || at.X > floor.X - 2.5f || at.Y > floor.Y - 2.5f) continue;
                    if (busy.Exists(b => Vec2.Distance(b.at, at) < b.far * slack) || g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 1.3f * slack)) continue;
                    if (!g.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                    ford = (m, at);
                    return at;
                }
            }
        }

        /// <summary>Whoever wears the lamp made for the boat does not pay.</summary>
        public int FareOver => Worn(GearSlot.Charm)?.Def.Id == RedLamp ? 0 : Nether.Fare;
        public bool CanCross => Free && AtPlain && Reaches("ford") && Coins >= FareOver;
        public void CrossOver() { if (CanCross) { Coins -= FareOver; ComeTo(Place.Nether); } }

        // ---- the posts ----

        (PlainMap land, Vec2[] at) posts;
        /// <summary>Old lamp posts beside the tracks. Found apart, like everything that came later.</summary>
        public Vec2[] PostAt
        {
            get
            {
                PlainMap m = MapOf(StateOf(Place.Nether));
                if (ReferenceEquals(posts.land, m)) return posts.at;
                WildMap g = m.Ground;
                var floor = new Vec2(Nether.Width, Nether.Height);
                var r = new StableRandom(Seed, "nether", "posts");
                var at = new List<Vec2>();
                for (int i = 0; at.Count < Nether.Posts; i++)
                {
                    float slack = (float)Math.Pow(0.995, Math.Max(0, i - 200));
                    var p = new Vec2(3 + r.Cm(floor.X - 6), 3 + r.Cm(floor.Y - 6));
                    float road = m.FromRoad(p);
                    if (road < 0.9f || road > 1.8f + (1 - slack) * 8) continue;
                    if (Vec2.Distance(p, Nether.Entry) < 9 * slack || Vec2.Distance(p, g.Points[NetherDef.Market]) < 11 * slack || at.Exists(x => Vec2.Distance(x, p) < 14 * slack)) continue;
                    if (Nether.Landmarks.Exists(l => Vec2.Distance(g.Points[l.Id], p) < l.Clear + 0.6f) || m.Lairs.Exists(l => Vec2.Distance(l.at, p) < 5 * slack) || g.Nooks.Exists(x => Vec2.Distance(x, p) < 2.5f) || g.Solid.Exists(c => Vec2.Distance(c.Position, p) < c.Radius + 0.8f)) continue;
                    if (!g.AllReached(new List<Vec2> { p }, floor, Tuning.PlayerRadius)) continue;
                    at.Add(p);
                }
                posts = (m, at.ToArray());
                return posts.at;
            }
        }
        public bool IsPostLit(int i) => Heard.Contains("npost." + i);
        public int PostsLit { get { int n = 0; if (Nether != null) for (int i = 0; i < Nether.Posts; i++) if (IsPostLit(i)) n++; return n; } }
        void ReachForPosts(Action<string, Vec2> reach) { for (int i = 0; i < Nether.Posts; i++) if (!IsPostLit(i)) reach("npost." + i, PostAt[i]); }
        /// <summary>True when this was the last of them.</summary>
        public bool LightPost(int i)
        {
            if (!Free || !Reaches("npost." + i) || !Heard.Add("npost." + i)) return false;
            WarmthMilli = WarmthMost;
            Emit(EventKind.PostLit, PostAt[i], PostsLit);
            if (PostsLit < Nether.Posts) return false;
            if (Heard.Add("nposts_all") && Goods != null) Gain(HandLamp, "found", null);
            return true;
        }

        // ---- the lamp in the hand ----

        /// <summary>In milliseconds of standing in the dark with an open lamp.</summary>
        public int WarmthMilli { get; internal set; }
        public int WarmthMost => Nether == null ? 0 : Nether.WarmMs + PostsLit * Nether.LampWarmMs + RepliesHeard * Nether.ReplyWarmMs;
        public bool LampCovered { get; private set; }
        bool coldSaid;
        /// <summary>Covered, it hides whoever carries it, and it warms them less.</summary>
        public void CoverLamp() { if (!AtNether || !PlayerAlive) return; LampCovered = !LampCovered; Emit(LampCovered ? EventKind.LampShaded : EventKind.LampBared, PlayerPos); }

        /// <summary>Where a light burns that is not the player's own.</summary>
        public bool InLight(Vec2 at)
        {
            if (Nether == null || !AtNether) return false;
            Dictionary<string, Vec2> p = LandMap.Ground.Points;
            if (Vec2.Distance(at, p[NetherDef.Market]) < Nether.HubLight || Vec2.Distance(at, Nether.Entry) < Nether.PostLight + 0.6f || Vec2.Distance(at, p[NetherDef.House]) < Nether.PostLight) return true;
            for (int i = 0; i < Nether.Posts; i++) if (IsPostLit(i) && Vec2.Distance(at, PostAt[i]) < Nether.PostLight) return true;
            return false;
        }
        public float SeenFrom => LampCovered ? Nether.SeeCovered : Nether.SeeOpen * Hidden(Effect.Unseen);
        public int ClingingNow { get { int n = 0; foreach (Nameless x in Crowd) if (x.State == NamelessState.Cling && x.Kid < 0) n++; return n; } }

        void TickWarmth()
        {
            if (InLight(PlayerPos)) { WarmthMilli = Math.Min(WarmthMost, WarmthMilli + TickMs * Nether.RefillPercent / 100); coldSaid = coldSaid && WarmthMilli < Nether.ColdMs; return; }
            int percent = (LampCovered ? Nether.CoverPercent : 100) + ClingingNow * Nether.ClingPercent;
            WarmthMilli = Math.Max(0, WarmthMilli - TickMs * percent / 100);
            if (WarmthMilli < Nether.ColdMs && !coldSaid) { coldSaid = true; Emit(EventKind.ColdNear, PlayerPos); }
            if (WarmthMilli > 0) return;
            Emit(EventKind.NetherFaint, PlayerPos);
            BackToPlain(Nether.FaintDays, true);
        }

        /// <summary>Somebody with a red boat finds whoever has gone cold. It is not the first time.</summary>
        void BackToPlain(int days, bool faint)
        {
            EndTrial();
            Begin(PlayerAction.None);
            Sword = SwordLeg.None;
            ComeTo(Place.Plain);
            PassDays(days);
            if (faint) Coins -= Math.Min(Coins, Nether.FaintCoins);
        }

        // ---- those without a name ----

        public readonly List<Nameless> Crowd = new List<Nameless>();
        long nextCrowdMs;
        int crowdMade;
        /// <summary>How many have remembered. The prizes at the tower go by this.</summary>
        public int NamesCalled { get; internal set; }

        void QuietNether() { Crowd.Clear(); Kids.Clear(); EscortFor = null; LampCovered = false; coldSaid = false; if (Nether != null) { WarmthMilli = WarmthMost; nextCrowdMs = TimeMs + Nether.SpawnMs / 2; } }
        void ResetNether() { NamesCalled = 0; NetherDay = -1; Crowd.Clear(); Kids.Clear(); EscortFor = null; }

        void TickCrowd()
        {
            Crowd.RemoveAll(x => x.State == NamelessState.Gone && TimeMs - x.GoneMs > 1200);
            if (TimeMs >= nextCrowdMs)
            {
                nextCrowdMs = TimeMs + (Leading ? Nether.EscortSpawnMs : Nether.SpawnMs);
                if (Crowd.FindAll(x => x.State != NamelessState.Gone).Count < Nether.Most + (Leading ? 2 : 0) && !InTrial) SendNameless();
            }
            foreach (Nameless x in Crowd) if (x.State != NamelessState.Gone) TickNameless(x);
        }

        void SendNameless()
        {
            StableRandom r = Chance("nameless." + crowdMade++);
            for (int i = 0; i < 24; i++)
            {
                double turn = r.Next(3600) * Math.PI / 1800;
                if (Leading && i < 12) { Vec2 on = Nether.Entry - PlayerPos; turn = Math.Atan2(on.Y, on.X) + (r.Next(1800) - 900) * Math.PI / 1800; } // mostly from where the lamp is going
                Vec2 at = PlayerPos + new Vec2((float)Math.Cos(turn), (float)Math.Sin(turn)) * (Nether.SpawnFrom + r.Cm(3));
                if (at.X < 1 || at.Y < 1 || at.X > Floor.X - 1 || at.Y > Floor.Y - 1 || InLight(at) || LandMap.Ground.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.5f)) continue;
                int k = r.Next(10);
                Crowd.Add(new Nameless { Kind = k < 5 ? NamelessKind.Drifter : k < 8 ? NamelessKind.Mourner : NamelessKind.Runner, Position = at, goal = at, Look = r.Next(1000), StateMs = TimeMs });
                return;
            }
        }
        /// <summary>For automatic runs and tests: one of them, here.</summary>
        public Nameless RehearseNameless(NamelessKind kind, Vec2 at) { var x = new Nameless { Kind = kind, Position = at, goal = at, StateMs = TimeMs }; Crowd.Add(x); return x; }

        void Turn(Nameless x, NamelessState s) { x.State = s; x.StateMs = TimeMs; if (s != NamelessState.Cling) LetGo(x); }
        void LetGo(Nameless x) { if (x.Kid >= 0 && x.Kid < Kids.Count && Kids[x.Kid].Held) { Kids[x.Kid].Held = false; Emit(EventKind.KidFreed, Kids[x.Kid].Position, x.Kid); } x.Kid = -1; }

        /// <summary>The light rests on whoever the player looks at, as long as the player stands still and does nothing else.</summary>
        public bool ShinesOn(Vec2 at) => AtNether && !LampCovered && PlayerAlive && Action == PlayerAction.None && !PlayerMoving && Vec2.Distance(at, PlayerPos) <= Nether.NameReach && Geometry.InArc(PlayerPos, PlayerFacing, Nether.NameReach, Nether.NameAngle, at) && LineClear(PlayerPos, at);

        void TickNameless(Nameless x)
        {
            NamelessDef d = Nether.Kinds[(int)x.Kind];
            bool lit = ShinesOn(x.Position) && x.State != NamelessState.Cling && !InTrial;
            x.LitMs = Math.Max(0, x.LitMs + (lit ? TickMs : -TickMs / 2));
            if (x.LitMs >= d.NameMs) { Remember(x); return; }
            if (lit) x.Facing = (PlayerPos - x.Position).NormalizedOr(x.Facing);
            float far = Vec2.Distance(x.Position, PlayerPos);
            if (InLight(x.Position) && x.State != NamelessState.Stunned)
            {
                // A light that belongs to a place is not theirs to come into.
                if (x.State != NamelessState.Drift) Turn(x, NamelessState.Drift);
                Vec2 near = x.Position; float best = float.MaxValue;
                var lights = new List<Vec2> { Nether.Entry, LandMap.Ground.Points[NetherDef.Market], LandMap.Ground.Points[NetherDef.House] };
                for (int i = 0; i < Nether.Posts; i++) if (IsPostLit(i)) lights.Add(PostAt[i]);
                foreach (Vec2 l in lights) if (Vec2.Distance(l, x.Position) < best) { best = Vec2.Distance(l, x.Position); near = l; }
                Vec2 away = (x.Position - near).NormalizedOr(new Vec2(1, 0));
                x.Position = Resolve(x.Position + away * (d.Speed * 1.4f * Dt), Tuning.PlayerRadius);
                return;
            }
            switch (x.State)
            {
                case NamelessState.Drift:
                    if (Prey(x, out _, out _)) { Turn(x, NamelessState.Come); if (Heard.Add("nameless_met")) Emit(EventKind.NamelessNear, x.Position); break; }
                    if (TimeMs - x.StateMs > 60000 || far > Nether.SpawnFrom + 9) { x.State = NamelessState.Gone; x.GoneMs = TimeMs; break; }
                    if (Vec2.Distance(x.Position, x.goal) < 0.3f || (TimeMs - x.StateMs) % 6000 == 0)
                    {
                        int turn = Fate("drift." + x.Look + "." + TimeMs / 1000, 360);
                        x.goal = x.Position + new Vec2((float)Math.Cos(turn * Math.PI / 180), (float)Math.Sin(turn * Math.PI / 180)) * 3 + (PlayerPos - x.Position).NormalizedOr(Vec2.Zero);
                    }
                    Step(x, x.goal, d.Speed * 0.4f);
                    break;
                case NamelessState.Come:
                    if (!Prey(x, out Vec2 at, out int kid)) { if (TimeMs - x.StateMs > 900) Turn(x, NamelessState.Drift); break; }
                    if (Vec2.Distance(at, x.Position) <= 0.65f && !lit)
                    {
                        Turn(x, NamelessState.Cling);
                        x.Kid = kid;
                        if (kid >= 0) { Kids[kid].Held = true; Kids[kid].HeldMs = TimeMs; Emit(EventKind.KidHeld, at, kid); }
                        else Emit(EventKind.NamelessClings, x.Position, ClingingNow);
                        break;
                    }
                    Step(x, at, d.Speed * (lit ? 0.3f : 1));
                    break;
                case NamelessState.Cling:
                    if (x.Kid >= 0)
                    {
                        LampKid held = Kids[x.Kid];
                        x.Position = held.Position + new Vec2(0.25f, 0.2f);
                        if (ShinesOn(x.Position)) { x.LitMs += TickMs * 3 / 2; if (x.LitMs >= d.NameMs) Remember(x); break; } // around a child the light is enough to make it look up
                        if (TimeMs - held.HeldMs >= Nether.KidHoldMs) KidRuns(x.Kid);
                        break;
                    }
                    if (Action == PlayerAction.Dash || InLight(PlayerPos))
                    {
                        Vec2 off = (x.Position - PlayerPos).NormalizedOr(new Vec2(1, 0));
                        x.Position = Resolve(PlayerPos + off * 1.5f, Tuning.PlayerRadius);
                        Turn(x, NamelessState.Stunned);
                        Emit(EventKind.NamelessShaken, x.Position);
                        break;
                    }
                    double round = x.Look + 1.3;
                    x.Position = PlayerPos + new Vec2((float)Math.Cos(round), (float)Math.Sin(round) * 0.7f) * 0.45f;
                    x.Facing = (PlayerPos - x.Position).NormalizedOr(x.Facing);
                    break;
                case NamelessState.Stunned:
                    if (TimeMs - x.StateMs >= Nether.StunMs) Turn(x, NamelessState.Come);
                    break;
            }
        }

        /// <summary>What this one sees: the lamp, or a child near it.</summary>
        bool Prey(Nameless x, out Vec2 at, out int kid)
        {
            at = PlayerPos; kid = -1;
            float best = !InLight(PlayerPos) && !SoulOut ? Vec2.Distance(x.Position, PlayerPos) : float.MaxValue;
            if (best > (x.State == NamelessState.Come ? SeenFrom + 2 : SeenFrom)) best = float.MaxValue;
            for (int i = 0; i < Kids.Count; i++)
            {
                if (Kids[i].Away || Kids[i].Held || InLight(Kids[i].Position)) continue;
                float d = Vec2.Distance(x.Position, Kids[i].Position);
                if (d > SeenFrom || d >= best + 0.5f) continue;
                best = d; at = Kids[i].Position; kid = i;
            }
            return best < float.MaxValue;
        }

        void Step(Nameless x, Vec2 to, float speed)
        {
            Vec2 facing = x.Facing;
            x.Position = StepTowards(x.Position, to, speed * Dt, Tuning.PlayerRadius, ref facing);
            x.Facing = facing;
        }

        void Remember(Nameless x)
        {
            Turn(x, NamelessState.Gone);
            x.Named = true;
            x.GoneMs = TimeMs;
            NamesCalled++;
            WarmthMilli = Math.Min(WarmthMost, WarmthMilli + Nether.NameWarmMs);
            Emit(EventKind.NameRemembered, x.Position, NamesCalled, x.Kind.ToString().ToLowerInvariant());
        }

        /// <summary>A blade goes through them like through mist. They come together again somewhere else, and nobody has remembered anything.</summary>
        void StrikeNameless(Func<Vec2, bool> reaches)
        {
            if (!AtNether) return;
            foreach (Nameless x in Crowd)
            {
                if (x.State == NamelessState.Gone || !reaches(x.Position)) continue;
                Turn(x, NamelessState.Gone);
                x.GoneMs = TimeMs;
                Emit(EventKind.NamelessCut, x.Position);
                if (Heard.Add("nameless_cut")) Emit(EventKind.Murmured, x.Position, 0, "bark.nameless.cut");
            }
        }

        float NetherDrag => AtNether ? Math.Max(0.35f, 1 - ClingingNow * Nether.ClingSlowPercent / 100f) * (Leading ? Nether.EscortPacePercent / 100f : 1) : 1; // nobody walks faster than the smallest of them

        public int NamesFor(int reward) => Nether.Rewards[reward];
        /// <summary>The next thing the clerk has for whoever called this many, or -1.</summary>
        public int NameReward { get { for (int i = 0; i < 3; i++) if (NamesCalled >= Nether.Rewards[i] && !Heard.Contains("nname." + i)) return i; return -1; } }
        /// <summary>A ring, then some years nobody claimed, then a robe.</summary>
        public int TakeNameReward()
        {
            int i = Free && AtNether ? NameReward : -1;
            if (i < 0) return -1;
            Heard.Add("nname." + i);
            if (i == 1) Years += 3;
            else if (Goods != null) Gain(i == 0 ? NameCord : NameRobe, "given", Nether.Who(NetherDef.Clerk));
            return i;
        }

        public bool CanSipBroth => Free && AtNether && Reaches(NetherDef.Market) && Coins >= Nether.BrothCoins && PlayerHp < MaxHp;
        public void SipBroth() { if (CanSipBroth) { Coins -= Nether.BrothCoins; PlayerHp = Math.Min(MaxHp, PlayerHp + Nether.BrothHp); } }

        // ---- words carried over ----

        /// <summary>none, asked, told, or done.</summary>
        public string MessageState(string dead) => Heard.Contains("nmsg." + dead + ".done") ? "done" : Heard.Contains("nmsg." + dead + ".told") ? "told" : Heard.Contains("nmsg." + dead + ".asked") ? "asked" : "none";
        public int RepliesHeard { get { int n = 0; foreach (var m in Messages) if (MessageState(m.dead) == "done") n++; return n; } }
        /// <summary>Who waits for these words, or null when that person is not there any more.</summary>
        public string LivingFor(string dead)
        {
            foreach (var m in Messages) if (m.dead == dead) { string id = Villagers.Find(v => v.Def.Trade == m.living)?.Def.Id ?? WildFolk.Find(v => v.Def.Trade == m.living)?.Def.Id; return id == null || IsHeir(id) || HasGone(id) ? null : id; }
            return null;
        }
        /// <summary>The ones who held the dike went home with the bell, if it rang.</summary>
        public bool DikeEmpty => MountEnd == "rung";
        void Carry(string dead, string step) => Heard.Add("nmsg." + dead + "." + step);
        internal void TakeMessage(string dead) { if (Free && MessageState(dead) == "none" && LivingFor(dead) != null) Carry(dead, "asked"); }
        internal void TellMessage(string dead) { if (Free && MessageState(dead) == "asked") Carry(dead, "told"); }
        internal void BringReply(string dead) { if (Free && AtNether && MessageState(dead) == "told") { Carry(dead, "done"); WarmthMilli = WarmthMost; } }

        // ---- the man from the landing ----

        /// <summary>Only somebody who killed him finds him here, and only until it has been talked about.</summary>
        public bool HeWaitsHere => AtNether && DuelistKilled && !Heard.Contains("nduel_done");
        /// <summary>He teaches what he can no longer use. After that his shape stops coming when the player spars.</summary>
        public bool SettleWithHim(bool sorry)
        {
            if (!Free || !HeWaitsHere || !Reaches(NetherDef.Hill)) return false;
            Heard.Add("nduel_done");
            Heard.Add(sorry ? "nduel_sorry" : "nduel_proud");
            return LearnArt(Command.HiddenEdge);
        }

        // ---- the woman with the red boat, and the house with smoke ----

        public int NetherCluesFound { get { int n = 0; foreach (string c in NetherClues) if (Heard.Contains("clue." + c)) n++; return n; } }
        public bool RowerOwned => Heard.Contains("rower_owned");
        public bool KidsMet => Heard.Contains("kids_told");
        public string NetherEnd => Heard.Contains("nether_end.home") ? "home" : Heard.Contains("nether_end.spread") ? "spread" : Heard.Contains("nether_end.stay") ? "stay" : null;
        /// <summary>The day it ended, or -1.</summary>
        public int NetherDay { get; internal set; } = -1;
        public static string PrizeOfNether(string how) => how == "home" ? FivePrints : how == "spread" ? FiveKnots : ChalkPin;
        public bool CanEndNether(string how) => Free && AtNether && KidsMet && NetherEnd == null && Reaches(NetherDef.House) && (how == "stay" ? PostsLit >= Nether.StayPosts : how == "home" || how == "spread" && Years > Nether.SpreadYears + 3);
        public void StayThere() { if (CanEndNether("stay")) CloseNether("stay"); }

        void CloseNether(string how)
        {
            Heard.Add("nether_end." + how);
            NetherDay = Day;
            if (how == "spread") Years = Math.Max(1, Years - Nether.SpreadYears);
            if (Goods != null) Gain(PrizeOfNether(how), "given", Nether.Who(NetherDef.Rower));
        }

        /// <summary>Who of the five came to live on the fields, while they live.</summary>
        bool IsLate(string id) => Nether != null && Nether.Late.Exists(v => v.Id == id);
        bool LateHere(string id) => AtPlain && Nether.Late.Find(v => v.Id == id) is VillagerDef v && (v.Trade == NetherDef.LateGrown ? NetherEnd == "home" : NetherEnd == "spread") && Day - NetherDay < Nether.LateYears * 360;
        (PlainMap land, Vec2 at) lateSpot;
        /// <summary>Near the banyan, where whoever comes from outside sits down first.</summary>
        Vec2 LateSpot
        {
            get
            {
                if (ReferenceEquals(lateSpot.land, PlainLand)) return lateSpot.at;
                WildMap g = PlainLand.Ground;
                Vec2 best = g.Points["banyan"] + new Vec2(1.9f, -1.6f);
                for (int ring = 0; ring < 30; ring++)
                    for (int k = 0; k < 16; k++)
                    {
                        var p = g.Points["banyan"] + new Vec2((float)Math.Cos(k * Math.PI / 8 - 0.7), (float)Math.Sin(k * Math.PI / 8 - 0.7)) * (2.4f + ring * 0.2f);
                        if (g.Solid.Exists(c => Vec2.Distance(c.Position, p) < c.Radius + 0.6f) || g.Nooks.Exists(n => Vec2.Distance(n, p) < 1.6f)) continue;
                        lateSpot = (PlainLand, p);
                        return p;
                    }
                lateSpot = (PlainLand, best);
                return best;
            }
        }

        // ---- five behind one lamp ----

        public readonly List<LampKid> Kids = new List<LampKid>();
        public string EscortFor { get; private set; }
        public bool Leading => EscortFor != null;
        public int KidsWithMe { get { int n = 0; foreach (LampKid k in Kids) if (!k.Away) n++; return n; } }
        public bool CanLead(string how) => how != "stay" && CanEndNether(how) && !Leading;
        public void LeadThem(string how)
        {
            if (!CanLead(how)) return;
            EscortFor = how;
            Kids.Clear();
            for (int i = 0; i < KidCount; i++) Kids.Add(new LampKid { Which = i, Position = Resolve(PlayerPos + new Vec2(-0.8f + i * 0.4f, 0.7f), 0.2f) });
            nextCrowdMs = TimeMs + Nether.EscortSpawnMs;
            LampCovered = false;
            Emit(EventKind.EscortBegan, PlayerPos, KidCount);
        }
        /// <summary>Back to the house, all of them. They know the way better than anybody.</summary>
        public void SendThemHome() { if (!Leading) return; EscortFor = null; foreach (Nameless x in Crowd) if (x.Kid >= 0) { x.Kid = -1; x.State = NamelessState.Drift; } Kids.Clear(); Emit(EventKind.EscortEnded, PlayerPos, 0, "back"); }

        void KidRuns(int i)
        {
            LampKid k = Kids[i];
            foreach (Nameless x in Crowd) if (x.Kid == i) { x.Kid = -1; Turn(x, NamelessState.Stunned); }
            k.Held = false;
            k.Away = true;
            k.Trail.Clear();
            Emit(EventKind.KidRan, k.Position, i);
            k.Position = LandMap.Ground.Points[NetherDef.House] + new Vec2(-0.8f + i * 0.4f, 0.6f);
        }

        void TickEscort()
        {
            if (!Leading) return;
            Vec2 house = LandMap.Ground.Points[NetherDef.House];
            int back = 0;
            Vec2 lead = PlayerPos;
            foreach (LampKid k in Kids)
            {
                if (k.Away) { if (Vec2.Distance(PlayerPos, house) < 2.6f) { k.Away = false; k.Trail.Clear(); back++; } else continue; }
                k.Moving = false;
                if (!k.Held)
                {
                    // Each walks where the one in front has walked, so nobody gets stuck on a corner.
                    if (k.Trail.Count == 0 || Vec2.Distance(k.Trail[k.Trail.Count - 1], lead) > 0.3f) k.Trail.Add(lead);
                    while (k.Trail.Count > 200) k.Trail.RemoveAt(0);
                    if (Vec2.Distance(k.Position, lead) > 0.75f)
                    {
                        float step = Nether.KidSpeed * (Vec2.Distance(k.Position, lead) > 3 ? 1.5f : 1) * Dt;
                        while (step > 0 && k.Trail.Count > 0)
                        {
                            Vec2 to = k.Trail[0] - k.Position;
                            k.Facing = to.NormalizedOr(k.Facing);
                            if (to.Length <= step) { k.Position = k.Trail[0]; k.Trail.RemoveAt(0); step -= to.Length; } else { k.Position += k.Facing * step; step = 0; }
                            k.Moving = true;
                        }
                    }
                    lead = k.Position;
                }
            }
            if (back > 0) Emit(EventKind.KidBack, PlayerPos, back);
            if (Vec2.Distance(PlayerPos, Nether.Entry) > 3.2f) return;
            if (Kids.Exists(k => k.Away)) { if (waitSaidMs < TimeMs) { waitSaidMs = TimeMs + 8000; Emit(EventKind.KidsMissing, PlayerPos, KidCount - KidsWithMe); } return; }
            if (Kids.Exists(k => k.Held || Vec2.Distance(k.Position, PlayerPos) > 4.5f)) return;
            string how = EscortFor;
            EscortFor = null;
            Crowd.Clear();
            CloseNether(how);
            Emit(EventKind.EscortEnded, PlayerPos, 0, how);
            Kids.Clear();
        }
        long waitSaidMs;

        void TickNether()
        {
            if (Nether == null || !AtNether) { if (Leading || Crowd.Count > 0) { Crowd.Clear(); Kids.Clear(); EscortFor = null; } return; }
            if (!PlayerAlive) return;
            TickEscort();
            TickCrowd();
            TickWarmth();
        }

        // ---- for automatic runs and previews only ----

        public void RehearseNether() { if (!AtPlain) ComeTo(Place.Plain); ComeTo(Place.Nether); QiMilli = MaxQi * 1000; }
        public void RehearseWarmth() => WarmthMilli = WarmthMost;
        public void RehearsePosts(int n) { for (int i = 0; i < n; i++) Heard.Add("npost." + i); WarmthMilli = WarmthMost; }
        public void RehearseNames(int n) => NamesCalled = n;
        public void RehearseKids() { foreach (string c in NetherClues) Heard.Add("clue." + c); Heard.Add("rower_owned"); Heard.Add("kids_told"); }
    }
}
