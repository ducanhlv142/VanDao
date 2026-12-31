using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>What has to be done with one's own hands before a meeting goes on.</summary>
    public enum RoadPlay { None, Duel, Chase, Guard, Escort, Cups }
    public enum RoadPhase { Waiting, Play, /* the play is over and wants to be told */ Told, /* they go their way */ Over }
    /// <summary>What ties the player to somebody. Grace: they are thankful. Grudge: they are not. Debt: the player owes. Bond: neither, yet.</summary>
    public enum ThreadKind { None, Grace, Grudge, Debt, Bond }

    /// <summary>What comes of one answer, or of one play.</summary>
    public sealed class RoadEnd
    {
        /// <summary>The key of the words for it.</summary>
        public string Text;
        public int Coins, Years, Practice, Days;
        public string Item, Takes;
        public ThreadKind Kind;
        /// <summary>The act it leads to, or null when the matter is closed.</summary>
        public string Next;
        /// <summary>Days until that act is ripe.</summary>
        public int Gap;
        public readonly List<RoadOption> Options = new List<RoadOption>();
    }

    public sealed class RoadOption
    {
        public string Id, Text, Foe, NeedsItem;
        public RoadPlay Play;
        public int NeedsCoins, NeedsYears, Level, Who;
        public RoadEnd Good, Fair, Poor;
    }

    public sealed class RoadPersonDef { public string Look, Pose; public Vec2 Off; }

    public sealed class RoadAct
    {
        public string Id, Text;
        /// <summary>However long it took, the same person comes. Everybody else is old by then, or gone.</summary>
        public bool Ageless;
        public readonly List<Place> Lands = new List<Place>();
        public readonly List<RoadPersonDef> People = new List<RoadPersonDef>();
        public readonly List<RoadOption> Options = new List<RoadOption>();
    }

    public sealed class RoadStory
    {
        public string Id, First, Late;
        /// <summary>Comes again and again, ties nobody and is in no book.</summary>
        public bool Repeats;
        /// <summary>How many meetings the player needs behind them, and which story has to be closed.</summary>
        public int After;
        public string AfterStory;
        public readonly List<RoadAct> Acts = new List<RoadAct>();
        public RoadAct Act(string id) => Acts.Find(a => a.Id == id);
    }

    /// <summary>Whoever can be met on the road, and what it leads to.</summary>
    public sealed class KarmaDef
    {
        public int FirstMs, WaitMs, WaitMoreMs, LateYears, RipeMeetings, FoeHpPercent, FoeDamagePercent, BoltsMost;
        public int ChaseMs, GuardMotes, GuardEveryMs, GuardLastMs, GuardGood, GuardFair, CupShowMs, CupSwapMs, CupQuicker, CupSwaps, CupSwapsMore;
        public float Near, Far, Leave, ChaseSpeed, ChaseFar, MoteSpeed, MoteFrom, EscortSpeed, EscortFar;
        public string LastItem;
        public readonly List<FoeDef> Foes = new List<FoeDef>();
        public readonly List<RoadStory> Stories = new List<RoadStory>();
        public RoadStory Story(string id) => Stories.Find(s => s.Id == id);
        public FoeDef Foe(string id) => Foes.Find(f => f.Id == id);

        public static KarmaDef Parse(JsonObject o)
        {
            var d = new KarmaDef();
            int Ticks(JsonObject p, string key) { int ms = p.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            JsonObject t = o.Object("numbers");
            d.FirstMs = Ticks(t, "firstMs"); d.WaitMs = Ticks(t, "waitMs"); d.WaitMoreMs = Ticks(t, "waitMoreMs"); d.LateYears = t.Int("lateYears", 1, 1000); d.RipeMeetings = t.Int("ripeMeetings", 1, 100); d.FoeHpPercent = t.Int("foeHpPercent", 0, 500); d.FoeDamagePercent = t.Int("foeDamagePercent", 0, 500); d.BoltsMost = t.Int("boltsMost", 0, 10);
            d.Near = t.Float("near", 3, 12); d.Far = t.Float("far", d.Near + 1, 20); d.Leave = t.Float("leave", d.Far + 4, 60); d.LastItem = t.String("lastItem");
            d.ChaseMs = Ticks(t, "chaseMs"); d.ChaseSpeed = t.Float("chaseSpeed", 0.3f, 0.99f); d.ChaseFar = t.Float("chaseFar", 6, 40);
            d.GuardMotes = t.Int("guardMotes", 3, 60); d.GuardEveryMs = Ticks(t, "guardEveryMs"); d.GuardLastMs = Ticks(t, "guardLastMs"); d.GuardGood = t.Int("guardGood", 0, 20); d.GuardFair = t.Int("guardFair", d.GuardGood, 40); d.MoteSpeed = t.Float("moteSpeed", 0.3f, 6); d.MoteFrom = t.Float("moteFrom", 3, 14);
            d.EscortSpeed = t.Float("escortSpeed", 0.2f, 1); d.EscortFar = t.Float("escortFar", 6, 60);
            d.CupShowMs = Ticks(t, "cupShowMs"); d.CupSwapMs = Ticks(t, "cupSwapMs"); d.CupQuicker = Ticks(t, "cupQuicker"); d.CupSwaps = t.Int("cupSwaps", 1, 30); d.CupSwapsMore = t.Int("cupSwapsMore", 0, 20);
            t.Done();
            foreach (object raw in o.List("foes")) { var p = new JsonObject(raw, o.Where + ".foes[" + d.Foes.Count + "]"); FoeDef f = FoeDef.Read(p); p.Done(); if (!f.Id.StartsWith(World.RoadFoe, StringComparison.Ordinal) || d.Foe(f.Id) != null) throw new DataException(p.Where + ".id: twice, or not somebody from the road: " + f.Id); d.Foes.Add(f); }
            foreach (object raw in o.List("stories"))
            {
                var p = new JsonObject(raw, o.Where + ".stories[" + d.Stories.Count + "]");
                var s = new RoadStory { Id = p.String("id") };
                if (d.Story(s.Id) != null) throw new DataException(p.Where + ".id: twice: " + s.Id);
                if (p.Has("late")) s.Late = p.String("late");
                if (p.Has("repeats")) s.Repeats = p.Bool("repeats");
                if (p.Has("after")) s.After = p.Int("after", 0, 100);
                if (p.Has("afterStory")) { s.AfterStory = p.String("afterStory"); if (d.Story(s.AfterStory) == null) throw new DataException(p.Where + ".afterStory: no story " + s.AfterStory + " before this one"); }
                foreach (object act in p.List("acts")) { RoadAct a = d.ReadAct(s, new JsonObject(act, p.Where + ".acts[" + s.Acts.Count + "]")); if (s.Act(a.Id) != null) throw new DataException(p.Where + ".acts: twice: " + a.Id); s.Acts.Add(a); }
                p.Done();
                if (s.Acts.Count == 0) throw new DataException(p.Where + ".acts: nothing happens");
                s.First = s.Acts[0].Id;
                if (s.Late != null && s.Act(s.Late) == null) throw new DataException(p.Where + ".late: no act " + s.Late);
                foreach (RoadAct a in s.Acts)
                {
                    if (s.Repeats) continue;
                    if (a.Id != s.First && a.Id != s.Late && s.Late == null && !a.Ageless) throw new DataException(p.Where + ".acts: " + a.Id + " would find nobody after a hundred years");
                    foreach (RoadEnd e in EndsOf(a.Options)) if (e.Next != null && s.Act(e.Next) == null) throw new DataException(p.Where + ".acts: " + e.Text + " leads to no act " + e.Next);
                }
                d.Stories.Add(s);
            }
            o.Done();
            return d;
        }

        RoadAct ReadAct(RoadStory s, JsonObject p)
        {
            var a = new RoadAct { Id = p.String("id") };
            a.Text = "road." + s.Id + "." + a.Id;
            if (p.Has("ageless")) a.Ageless = p.Bool("ageless");
            foreach (object l in p.List("lands")) a.Lands.Add(l is string n && Enum.TryParse(n, out Place at) && at.ToString() == n && Array.IndexOf(World.RoadLands, at) >= 0 ? at : throw new DataException(p.Where + ".lands: nobody walks in " + l));
            if (a.Lands.Count == 0) throw new DataException(p.Where + ".lands: nowhere");
            foreach (object raw in p.List("people"))
            {
                var q = new JsonObject(raw, p.Where + ".people[" + a.People.Count + "]");
                a.People.Add(new RoadPersonDef { Look = q.String("look"), Pose = q.Has("pose") ? q.String("pose") : "stand", Off = new Vec2(q.Float("x", -3, 3), q.Float("y", -3, 3)) });
                if (Array.IndexOf(World.RoadPoses, a.People[a.People.Count - 1].Pose) < 0) throw new DataException(q.Where + ".pose: nobody can do that");
                q.Done();
            }
            if (a.People.Count == 0) throw new DataException(p.Where + ".people: nobody");
            ReadOptions(p, a.Text, a.Options, a.People.Count);
            if (a.Options.Count == 0) throw new DataException(p.Where + ".options: nothing to say");
            p.Done();
            return a;
        }

        void ReadOptions(JsonObject p, string path, List<RoadOption> into, int people)
        {
            foreach (object raw in p.List("options"))
            {
                var q = new JsonObject(raw, p.Where + ".options[" + into.Count + "]");
                var x = new RoadOption { Id = q.String("id") };
                x.Text = path + ".do_" + x.Id;
                if (into.Exists(y => y.Id == x.Id)) throw new DataException(q.Where + ".id: twice: " + x.Id);
                if (q.Has("needsCoins")) x.NeedsCoins = q.Int("needsCoins", 1, 10000);
                if (q.Has("needsYears")) x.NeedsYears = q.Int("needsYears", 1, 1000);
                if (q.Has("needsItem")) x.NeedsItem = q.String("needsItem");
                if (q.Has("who")) x.Who = q.Int("who", 0, people - 1);
                string at = path + "." + x.Id;
                if (q.Has("play"))
                {
                    string play = q.String("play");
                    if (!Enum.TryParse(play, out x.Play) || x.Play.ToString() != play || x.Play == RoadPlay.None) throw new DataException(q.Where + ".play: no such thing as " + play);
                    if (x.Play == RoadPlay.Duel) { x.Foe = q.String("foe"); foreach (string f in x.Foe.Split(',')) if (Foe(f) == null) throw new DataException(q.Where + ".foe: nobody is " + f); }
                    if (x.Play == RoadPlay.Cups) x.Level = q.Int("level", 1, 6);
                    x.Good = ReadEnd(q.Object("good"), at + ".good", people);
                    x.Poor = ReadEnd(q.Object("poor"), at + ".poor", people);
                    if (q.Has("fair")) x.Fair = ReadEnd(q.Object("fair"), at + ".fair", people);
                }
                else x.Good = ReadEnd(q.Object("end"), at, people);
                q.Done();
                into.Add(x);
            }
            if (into.Count > 5) throw new DataException(p.Where + ".options: too many for the board");
        }

        RoadEnd ReadEnd(JsonObject p, string path, int people)
        {
            var e = new RoadEnd { Text = path };
            if (p.Has("coins")) e.Coins = p.Int("coins", -10000, 10000);
            if (p.Has("years")) e.Years = p.Int("years", -100, 100);
            if (p.Has("practice")) e.Practice = p.Int("practice", 0, 1000);
            if (p.Has("days")) e.Days = p.Int("days", 0, 100);
            if (p.Has("item")) e.Item = p.String("item");
            if (p.Has("takes")) e.Takes = p.String("takes");
            if (p.Has("kind")) { string k = p.String("kind"); if (!Enum.TryParse(k, out e.Kind) || e.Kind.ToString() != k) throw new DataException(p.Where + ".kind: no thread is a " + k); }
            if (p.Has("next")) { e.Next = p.String("next"); e.Gap = p.Int("gap", 0, 1000); if (e.Kind == ThreadKind.None) throw new DataException(p.Where + ".kind: something has to tie them"); }
            if (p.Has("options")) ReadOptions(p, path, e.Options, people);
            if (e.Options.Count > 0 && (e.Next != null || e.Kind != ThreadKind.None)) throw new DataException(p.Where + ".options: it is not over yet");
            p.Done();
            return e;
        }

        /// <summary>Everything that can come of these answers, however deep.</summary>
        public static IEnumerable<RoadEnd> EndsOf(List<RoadOption> options)
        {
            foreach (RoadOption x in options)
                foreach (RoadEnd e in new[] { x.Good, x.Fair, x.Poor })
                {
                    if (e == null) continue;
                    yield return e;
                    foreach (RoadEnd deeper in EndsOf(e.Options)) yield return deeper;
                }
        }

        /// <summary>What can be worn and comes from nowhere but the road. Things are read after people, so this is asked when both are there.</summary>
        public ISet<string> Gifts(ItemCatalog goods)
        {
            var gifts = new SortedSet<string>(StringComparer.Ordinal);
            void Known(string id, string where) { if (id != null && goods.Find(id) == null) throw new DataException("folk.wilds.karma: " + where + ": no thing " + id); }
            void Given(string id, string where) { Known(id, where); if (id != null && goods.Find(id).Slot != null) gifts.Add(id); }
            void All(List<RoadOption> options) { foreach (RoadOption x in options) Known(x.NeedsItem, x.Text); foreach (RoadEnd e in EndsOf(options)) { Given(e.Item, e.Text); Known(e.Takes, e.Text); foreach (RoadOption x in e.Options) Known(x.NeedsItem, x.Text); } }
            Given(LastItem, "lastItem");
            foreach (RoadStory s in Stories) foreach (RoadAct a in s.Acts) All(a.Options);
            return gifts;
        }
    }

    /// <summary>Something that has begun between the player and somebody and is not over.</summary>
    public sealed class KarmaThread { public string Story, Act; public ThreadKind Kind; public int Day, Gap, Meetings; }

    public sealed class RoadPerson
    {
        public RoadPersonDef Def;
        public Vec2 Position, Facing = new Vec2(0, -1);
        /// <summary>Hidden: somebody who fights is drawn as whoever fights.</summary>
        public bool Moving, Down, Hidden;
    }

    public sealed class RoadMote { public Vec2 Position; public bool Cut, Home; public long GoneMs; internal float Speed; internal double Sway; }

    /// <summary>One meeting, from the moment somebody stands in the way. Never saved: whoever comes back to a save meets them again.</summary>
    public sealed class RoadMeeting
    {
        public RoadStory Story;
        public RoadAct Act;
        public Place Land;
        public Vec2 At;
        public RoadPhase Phase;
        public readonly List<RoadPerson> People = new List<RoadPerson>();
        public long PhaseMs;
        public bool Seen;
        /// <summary>What is being played, and what came of it once it is over.</summary>
        public RoadOption Doing;
        public RoadEnd End;
        public readonly List<RoadMote> Motes = new List<RoadMote>();
        public int Harm, MotesLeft;
        public Vec2 Goal;
        public string GoalId;
        /// <summary>Which bowl lies in each of the three places, from the left, and which bowl has the pebble. -1: none has.</summary>
        public readonly int[] Bowls = { 0, 1, 2 };
        public int Pebble, SwapsLeft, SwapA, SwapB;
        public long SwapMs;
        public int SwapSpan;
        public int Lifted = -1;
        internal Vec2 runTo;
        internal long nextMs, stumbleMs;
        internal bool called;
        internal readonly Queue<string> foes = new Queue<string>();
    }

    /// <summary>People met on the way, and what was done to them coming round again. The only part of the wide lands that looks for the player.</summary>
    public sealed partial class World
    {
        public const string RoadFoe = "road.";
        public static readonly Place[] RoadLands = { Place.Plain, Place.Coast, Place.Town, Place.Mount };
        public static readonly string[] RoadPoses = { "stand", "sit", "lie", "hide", "busy", "deal" };
        public KarmaDef Karma => Wilds?.Karma;
        /// <summary>Set by the host. Automatic runs that count on an empty road leave it off.</summary>
        public bool Wayfarers;
        public RoadMeeting Road { get; private set; }
        public readonly List<KarmaThread> Ties = new List<KarmaThread>();
        /// <summary>The stories that are over, and how things stood at the end.</summary>
        public readonly SortedDictionary<string, ThreadKind> Closed = new SortedDictionary<string, ThreadKind>(StringComparer.Ordinal);
        /// <summary>How long the player has walked since the last one, how long it takes until the next, and how many there were.</summary>
        public int RoadMs { get; internal set; }
        public int RoadCount { get; internal set; }
        /// <summary>How many of those who are thankful have already helped from afar.</summary>
        public int GracesSpent { get; internal set; }
        bool stormGraced;

        void ResetKarma() { Road = null; Ties.Clear(); Closed.Clear(); RoadMs = RoadCount = GracesSpent = 0; }

        public int StoriesToClose => Karma.Stories.FindAll(s => !s.Repeats).Count;
        public bool LedgerFull => Karma != null && Closed.Count == StoriesToClose;
        public int Grudges => Ties.FindAll(t => t.Kind == ThreadKind.Grudge).Count + ClosedAs(ThreadKind.Grudge);
        public int ClosedAs(ThreadKind k) { int n = 0; foreach (ThreadKind c in Closed.Values) if (c == k) n++; return n; }
        public int GracesLeft => ClosedAs(ThreadKind.Grace) - GracesSpent;
        /// <summary>Heaven keeps the same book.</summary>
        public int KarmaBolts => Karma == null || rifting ? 0 : Math.Min(Karma.BoltsMost, Grudges);
        bool GraceTakesBolt()
        {
            if (stormGraced || GracesLeft <= 0) return false;
            stormGraced = true;
            GracesSpent++;
            Emit(EventKind.GraceShielded, PlayerPos);
            return true;
        }

        public bool RoadPlaying => Road != null && Road.Phase == RoadPhase.Play;
        public bool RoadDuelling => RoadPlaying && Road.Doing.Play == RoadPlay.Duel;
        /// <summary>Both hands are full with somebody else's business. Leading somebody along is not that.</summary>
        bool RoadHolds => Road != null && (Road.Phase == RoadPhase.Told || RoadPlaying && Road.Doing.Play != RoadPlay.Escort);
        public bool RoadLeading => RoadPlaying && Road.Doing.Play == RoadPlay.Escort;
        int RoadWait => RoadCount == 0 ? Karma.FirstMs : Karma.WaitMs + new StableRandom(Seed, "road", "wait." + RoadCount).Next(Karma.WaitMoreMs / TickMs + 1) * TickMs;

        bool RoadQuiet => Array.IndexOf(RoadLands, Place) >= 0 && PlayerAlive && !Hunted && !Chased && !RaidOn && !Escorting && !(InTown && Hour == TownHour.Night) && (IsSafePoint || Saddled && KinStorm == null && !NightOn && Lesson == null && !Leading && Batch == null);

        void TickKarma()
        {
            if (Karma == null || Goods == null) return;
            if (Road != null) { RunRoad(); return; }
            if (!Wayfarers || !RoadQuiet) return;
            if (PlayerMoving) RoadMs += TickMs;
            if (RoadMs < RoadWait) return;
            RoadMs -= 1500; // when there is no room here, a little further on
            var r = new StableRandom(Seed, "road", RoadCount + "." + TimeMs);
            if (NextMeeting() is (RoadStory s, RoadAct a) && RoadSpot(r) is Vec2 at) Meet(s, a, at);
        }

        // ---- who comes ----

        public bool IsRipe(KarmaThread t) => Day - t.Day >= t.Gap || RoadCount - t.Meetings >= Karma.RipeMeetings;
        /// <summary>The act this thread has come to. After a lifetime it is another one.</summary>
        public RoadAct ActOf(KarmaThread t)
        {
            RoadStory s = Karma.Story(t.Story);
            RoadAct a = s.Act(t.Act);
            return !a.Ageless && s.Late != null && Day - t.Day >= Karma.LateYears * YearDays ? s.Act(s.Late) : a;
        }

        (RoadStory, RoadAct)? NextMeeting()
        {
            var due = new List<(RoadStory, RoadAct)>();
            var fresh = new List<(RoadStory, RoadAct)>();
            var again = new List<(RoadStory, RoadAct)>();
            foreach (KarmaThread t in Ties) if (IsRipe(t) && ActOf(t) is RoadAct a && a.Lands.Contains(Place)) due.Add((Karma.Story(t.Story), a));
            foreach (RoadStory s in Karma.Stories)
            {
                if (RoadCount < s.After || s.AfterStory != null && !Closed.ContainsKey(s.AfterStory) || Closed.ContainsKey(s.Id) || Ties.Exists(t => t.Story == s.Id)) continue;
                if (s.Repeats) { foreach (RoadAct a in s.Acts) if (a.Lands.Contains(Place)) again.Add((s, a)); }
                else if (s.Acts[0].Lands.Contains(Place)) fresh.Add((s, s.Acts[0]));
            }
            // Old matters and new ones take turns, and now and then it is only somebody walking.
            int turn = RoadCount % 4;
            List<(RoadStory, RoadAct)>[] order = turn == 3 ? new[] { again, due, fresh } : turn == 1 ? new[] { due, fresh, again } : new[] { fresh, due, again };
            foreach (var of in order) if (of.Count > 0) return of[new StableRandom(Seed, "road", "who." + RoadCount).Next(of.Count)];
            return null;
        }

        /// <summary>Somewhere open ahead of the player, in plain sight, and not on top of anything else.</summary>
        Vec2? RoadSpot(StableRandom r)
        {
            WildMap g = LandMap.Ground;
            double ahead = Math.Atan2(PlayerFacing.Y, PlayerFacing.X);
            for (int i = 0; i < 40; i++)
            {
                double turn = ahead + (r.Next(2001) - 1000) / 1000.0 * (i < 20 ? 0.9 : Math.PI);
                Vec2 at = PlayerPos + new Vec2((float)Math.Cos(turn), (float)Math.Sin(turn)) * (Karma.Near + r.Cm(Karma.Far - Karma.Near));
                if (IsRoadClear(g, at)) return at;
            }
            return null;
        }

        bool IsRoadClear(WildMap g, Vec2 at)
        {
            if (at.X < 3 || at.Y < 2.5f || at.X > Floor.X - 3 || at.Y > Floor.Y - 3) return false;
            if (g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 1.5f || Geometry.DistancePointSegment(c.Position, PlayerPos, at) < c.Radius + Tuning.PlayerRadius + 0.1f)) return false;
            if (LandMap.Tide != null && LandMap.Tide.HeightAt(at) < 1) return false;
            foreach (Vec2 p in g.Gates.Values) if (Vec2.Distance(p, at) < 4) return false;
            foreach (LandmarkDef l in Land.Def.Landmarks) if (Vec2.Distance(g.Points[l.Id], at) < l.Clear + 1.5f) return false;
            foreach (var l in LandMap.Lairs) if (Vec2.Distance(l.at, at) < 8) return false;
            foreach (Villager v in WildFolk) if (IsHere(v) && Vec2.Distance(v.Position, at) < 4) return false;
            foreach (SpotState s in Spots) if (s.Def.Place == Place && s.Def.Nook >= 0 && Vec2.Distance(g.Nooks[s.Def.Nook], at) < 2) return false;
            if (OverVein) foreach (Vec2 p in VeinOf(Place).Eyes) if (Vec2.Distance(p, at) < 3) return false;
            if (OverVein && Alchemy != null) { HerbMap herbs = HerbsOf(Place); if (Vec2.Distance(herbs.Furnace, at) < 3 || herbs.Beds.Exists(b => Vec2.Distance(b.at, at) < 2)) return false; }
            if (KeeperHere != null && Vec2.Distance(WardSpot(Place), at) < 11 || GreatHere != null && Vec2.Distance(GreatHere.At, at) < 11) return false;
            if (AtPlain && (Vec2.Distance(UpdraftAt, at) < 4 || Vec2.Distance(StairAt, at) < 4 || Vec2.Distance(FordAt, at) < 4 || CartHere && Vec2.Distance(CartPos, at) < 6)) return false;
            if (AtPlain && Arena != null && Vec2.Distance(ArenaAt, at) < 5 || Stele != null && (AtPlain && StubStands || AtMount) && Vec2.Distance(SteleSpots(Place).stone, at) < 4) return false;
            if (Angler?.In(Place) != null) { var (stand, side) = PoolIn(Place); if (Geometry.DistancePointSegment(at, stand, stand + new Vec2(side * (PoolOff + PoolLong), 0)) < 4.5f) return false; }
            if (HasPoster && Vec2.Distance(PosterIn(Place).board, at) < 4) return false;
            if (HasTent && Vec2.Distance(TentAt, at) < 6) return false;
            return true;
        }

        void Meet(RoadStory s, RoadAct a, Vec2 at)
        {
            Road = new RoadMeeting { Story = s, Act = a, Land = Place, At = at, PhaseMs = TimeMs };
            foreach (RoadPersonDef p in a.People) Road.People.Add(new RoadPerson { Def = p, Position = Resolve(at + p.Off, Tuning.PlayerRadius), Facing = p.Pose == "stand" ? (PlayerPos - at).NormalizedOr(new Vec2(0, -1)) : new Vec2(0, -1) });
            RoadMs = 0;
            Emit(EventKind.RoadMet, at, 0, s.Id);
        }

        // ---- in reach ----

        /// <summary>The nearest one of them who could be spoken to, or -1.</summary>
        public int RoadNear
        {
            get
            {
                if (Road == null || Road.Phase != RoadPhase.Waiting || !Free || Hunted || Chased) return -1;
                return NearestOf(1.5f);
            }
        }
        int NearestOf(float reach)
        {
            int near = -1;
            float best = reach;
            for (int i = 0; i < Road.People.Count; i++) { float d = Vec2.Distance(Road.People[i].Position, PlayerPos); if (d <= best && !Road.People[i].Hidden) { best = d; near = i; } }
            return near;
        }

        public bool CanAnswer(RoadOption x) => Coins >= x.NeedsCoins && (x.NeedsYears == 0 || Years > x.NeedsYears) && (x.NeedsItem == null || Bag.Exists(i => i.Def.Id == x.NeedsItem));

        /// <summary>Returns what came of it at once, or null when it has to be played out first.</summary>
        public RoadEnd Answer(RoadOption x)
        {
            if (Road == null || !CanAnswer(x) || Road.Phase != RoadPhase.Waiting || !(Road.End == null ? Road.Act.Options : Road.End.Options).Contains(x)) return null;
            if (x.Play != RoadPlay.None) { BeginPlay(x); return null; }
            Conclude(x.Good);
            return x.Good;
        }

        /// <summary>What the player has seen of the play is told now.</summary>
        public RoadEnd HearRoad()
        {
            if (Road == null || Road.Phase != RoadPhase.Told) return null;
            RoadEnd e = Road.End;
            Conclude(e);
            return e;
        }
        public bool RoadWantsTelling => Road != null && Road.Phase == RoadPhase.Told && TimeMs - Road.PhaseMs >= 700 && PlayerAlive && Action == PlayerAction.None && Sword == SwordLeg.None;

        void Conclude(RoadEnd e)
        {
            Road.End = e;
            if (e.Takes != null && Bag.Find(i => i.Def.Id == e.Takes) is Item gone) Lose(gone);
            Coins = Math.Max(0, Coins + e.Coins);
            Years = Math.Max(1, Years + e.Years);
            if (e.Practice > 0 && CanGrow) Take("deed", e.Practice);
            if (e.Item != null) Gain(e.Item, "given", null);
            RoadMeeting mine = Road;
            if (e.Days > 0) PassDays(e.Days);
            Road = mine; // whatever those days brought
            if (e.Options.Count > 0) { SetRoad(RoadPhase.Waiting); return; }
            RoadStory s = Road.Story;
            Ties.RemoveAll(t => t.Story == s.Id);
            if (s.Id == MarketStory) TailEnds(e); else if (s.Id == FameStory) FameRoadEnds(e); else RoadCount++;
            if (!s.Repeats)
            {
                if (e.Next != null) Ties.Add(new KarmaThread { Story = s.Id, Act = e.Next, Kind = e.Kind, Day = Day, Gap = e.Gap, Meetings = RoadCount });
                else Closed[s.Id] = e.Kind;
                Emit(e.Next != null ? EventKind.ThreadTied : EventKind.ThreadLoosed, PlayerPos, 0, e.Kind.ToString().ToLowerInvariant());
            }
            SetRoad(RoadPhase.Over);
        }

        /// <summary>The last page has something between the leaves, once.</summary>
        public bool TakeLastPage() { if (!LedgerFull || !Heard.Add("ledger_full")) return false; Gain(Karma.LastItem, "found", null); return true; }

        void SetRoad(RoadPhase p) { Road.Phase = p; Road.PhaseMs = TimeMs; }

        // ---- what is played ----

        void BeginPlay(RoadOption x)
        {
            RoadMeeting m = Road;
            m.Doing = x;
            m.End = null;
            m.Harm = 0;
            m.Motes.Clear();
            m.called = false;
            SetRoad(RoadPhase.Play);
            RoadPerson who = m.People[x.Who];
            switch (x.Play)
            {
                case RoadPlay.Duel:
                    m.foes.Clear();
                    foreach (string f in x.Foe.Split(',')) m.foes.Enqueue(f);
                    NextRoadFoe();
                    break;
                case RoadPlay.Chase:
                    m.runTo = who.Position;
                    m.stumbleMs = TimeMs + 3200;
                    break;
                case RoadPlay.Guard:
                    m.MotesLeft = Karma.GuardMotes + (int)Realm * 2;
                    m.nextMs = TimeMs + 1400;
                    break;
                case RoadPlay.Escort:
                    (m.GoalId, m.Goal) = EscortTo(who.Position);
                    break;
                case RoadPlay.Cups:
                    var r = new StableRandom(Seed, "bowls", RoadCount + "." + TimeMs);
                    for (int i = 0; i < 3; i++) m.Bowls[i] = i;
                    m.Pebble = r.Next(3);
                    m.Lifted = -1;
                    m.SwapsLeft = Karma.CupSwaps + Karma.CupSwapsMore * (x.Level - 1);
                    m.SwapSpan = Math.Max(200, Karma.CupSwapMs - Karma.CupQuicker * (x.Level - 1));
                    m.SwapMs = TimeMs + Karma.CupShowMs;
                    m.SwapA = m.SwapB = 0;
                    break;
            }
            Emit(EventKind.RoadPlayed, who.Position, 0, x.Play.ToString().ToLowerInvariant());
        }

        void FinishPlay(string how)
        {
            RoadMeeting m = Road;
            RoadOption x = m.Doing;
            m.End = how == "good" ? x.Good : how == "fair" && x.Fair != null ? x.Fair : x.Poor;
            m.foes.Clear();
            foreach (RoadPerson p in m.People) { p.Hidden = p.Moving = false; }
            foreach (RoadMote o in m.Motes) if (o.GoneMs == 0) { o.GoneMs = TimeMs; o.Cut = true; }
            SetRoad(RoadPhase.Told);
            Emit(EventKind.RoadSettled, PlayerPos, 0, how);
        }

        /// <summary>Another land, a storm, somebody carrying the player off: they do not come along.</summary>
        void LeaveRoad()
        {
            if (Road == null) return;
            if (Road.Phase == RoadPhase.Play) FinishPlay("poor");
            else if (Road.Phase != RoadPhase.Told) { Road = null; RoadMs = 0; }
        }

        void RunRoad()
        {
            RoadMeeting m = Road;
            bool here = Place == m.Land;
            float far = here ? Vec2.Distance(m.At, PlayerPos) : 99;
            if (here) foreach (RoadPerson p in m.People) { p.Moving = false; if (p.Def.Pose == "stand" && m.Phase == RoadPhase.Waiting && Vec2.Distance(p.Position, PlayerPos) < 6) p.Facing = (PlayerPos - p.Position).NormalizedOr(p.Facing); }
            switch (m.Phase)
            {
                case RoadPhase.Waiting:
                    if (far > Karma.Leave && m.End == null) { Emit(EventKind.RoadPassed, m.At, 0, m.Story.Id); Road = null; RoadMs = 0; }
                    else if (!m.Seen && far < 6.5f) { m.Seen = true; Emit(EventKind.RoadNoticed, m.At, 0, m.Act.Text); }
                    break;
                case RoadPhase.Play: RunPlay(m, m.People[m.Doing.Who]); break;
                case RoadPhase.Over:
                    long since = TimeMs - m.PhaseMs;
                    if (here) foreach (RoadPerson p in m.People) far = Math.Min(far, Vec2.Distance(p.Position, PlayerPos));
                    if (!here || since > 60000 || since > 2500 && far > 11) { Road = null; RoadMs = 0; break; } // nobody vanishes before one's eyes
                    if (since < 2500) break;
                    for (int i = 0; i < m.People.Count; i++) if ((m.People[i].Def.Pose == "stand" || m.People[i].Def.Pose == "hide") && !m.People[i].Down) Stroll(m.People[i], m.People[i].Position + (m.People[i].Position - PlayerPos).NormalizedOr(new Vec2(1, 0)) * 4, Tuning.PlayerSpeed * 0.45f);
                    break;
            }
        }

        void Stroll(RoadPerson p, Vec2 goal, float speed)
        {
            Vec2 before = p.Position, facing = p.Facing;
            p.Position = StepTowards(p.Position, goal, speed * Dt, Tuning.PlayerRadius, ref facing);
            p.Facing = facing;
            p.Moving = Vec2.Distance(before, p.Position) > 1e-4f;
        }

        void RunPlay(RoadMeeting m, RoadPerson who)
        {
            switch (m.Doing.Play)
            {
                case RoadPlay.Duel:
                    if (m.foes.Count > 0 && !ShadeHere && TimeMs >= m.nextMs) NextRoadFoe();
                    else if (Hunted && Vec2.Distance(PlayerPos, m.At) > Karma.Leave) { DropFighter(); FinishPlay("poor"); }
                    break;
                case RoadPlay.Chase: RunChase(m, who); break;
                case RoadPlay.Guard: RunGuard(m, who); break;
                case RoadPlay.Escort: RunEscort(m, who); break;
                case RoadPlay.Cups: RunCups(m); break;
            }
        }

        void NextRoadFoe()
        {
            RoadMeeting m = Road;
            FoeDef f = Karma.Foe(m.foes.Dequeue());
            int at = Math.Min(m.People.Count - 1, m.Doing.Who + m.Doing.Foe.Split(',').Length - 1 - m.foes.Count);
            LeaveLair();
            int grown = (int)Realm;
            beast = new FoeDef { Id = f.Id, Move = f.Move, Hp = f.Hp * (100 + Karma.FoeHpPercent * grown) / 100, Damage = f.Damage * (100 + Karma.FoeDamagePercent * grown) / 100, TelegraphMs = f.TelegraphMs, RecoverMs = f.RecoverMs, Speed = f.Speed, Range = f.Range, Arc = f.Arc, Sight = f.Sight, Rush = f.Rush };
            ShadeHp = beast.Hp;
            RoadFighter = m.People[at].Def.Look;
            m.People[at].Hidden = true;
            ShadePos = Resolve(m.People[at].Position, Tuning.DuelistRadius);
            fighting = at;
            FightAs(f.Id, 0);
            WakeBeast();
        }
        /// <summary>Whose clothes the one who fights wears.</summary>
        public string RoadFighter { get; private set; }
        int fighting;

        void RoadFoeDown()
        {
            RoadPerson p = Road.People[fighting];
            p.Hidden = false;
            p.Down = true;
            LayDown(p.Def.Look);
            p.Position = Resolve(ShadePos, Tuning.PlayerRadius);
            lair = -1;
            if (Road.foes.Count > 0) { Road.nextMs = TimeMs + 900; return; }
            FinishPlay("good");
        }

        /// <summary>Nobody on the road wants anybody dead. They stop, and say what they have to say.</summary>
        void RoadDuelLost()
        {
            DropFighter();
            PlayerHp = Math.Max(1, MaxHp / 3);
            FinishPlay("poor");
        }

        void RunChase(RoadMeeting m, RoadPerson who)
        {
            float gap = Vec2.Distance(who.Position, PlayerPos);
            if (gap <= 0.85f && TimeMs - m.PhaseMs > 400) { FinishPlay("good"); return; }
            if (gap > Karma.ChaseFar || TimeMs - m.PhaseMs > Karma.ChaseMs) { FinishPlay("poor"); return; }
            if (TimeMs >= m.stumbleMs) { if (TimeMs == m.stumbleMs) Emit(EventKind.RoadStumbled, who.Position); if (TimeMs > m.stumbleMs + 420) m.stumbleMs = TimeMs + 2600 + new StableRandom(Seed, "stumble", TimeMs.ToString(System.Globalization.CultureInfo.InvariantCulture)).Next(160) * TickMs; return; }
            if (TimeMs >= m.nextMs || Vec2.Distance(who.Position, m.runTo) < 0.5f)
            {
                m.nextMs = TimeMs + 900;
                float best = float.MinValue;
                for (int k = 0; k < 16; k++)
                {
                    var way = new Vec2((float)Math.Cos(k * Math.PI / 8), (float)Math.Sin(k * Math.PI / 8));
                    Vec2 to = who.Position + way * 5;
                    if (to.X < 1.5f || to.Y < 1.5f || to.X > Floor.X - 1.5f || to.Y > Floor.Y - 1.5f || IsSunk(to) || Columns.Exists(c => Geometry.DistancePointSegment(c.Position, who.Position, to) < c.Radius + Tuning.PlayerRadius)) continue;
                    float worth = Vec2.Distance(to, PlayerPos) + 1.5f * Vec2.Dot(way, who.Facing);
                    if (worth > best) { best = worth; m.runTo = to; }
                }
            }
            Stroll(who, m.runTo, Tuning.PlayerSpeed * Land.Def.Stride * Karma.ChaseSpeed);
        }

        void RunGuard(RoadMeeting m, RoadPerson who)
        {
            if (Vec2.Distance(PlayerPos, who.Position) > 14) { FinishPlay("poor"); return; }
            if (m.MotesLeft > 0 && TimeMs >= m.nextMs)
            {
                int all = Karma.GuardMotes + (int)Realm * 2, gone = all - m.MotesLeft--;
                var r = new StableRandom(Seed, "motes", RoadCount + "." + gone);
                double turn = r.Next(3600) * Math.PI / 1800;
                m.Motes.Add(new RoadMote { Position = who.Position + new Vec2((float)Math.Cos(turn), (float)Math.Sin(turn)) * Karma.MoteFrom, Speed = Karma.MoteSpeed * (0.85f + r.Next(50) / 100f + 0.3f * gone / all), Sway = r.Next(628) / 100.0 });
                m.nextMs = TimeMs + (Karma.GuardEveryMs + (Karma.GuardLastMs - Karma.GuardEveryMs) * gone / all) / TickMs * TickMs;
                Emit(EventKind.MoteCame, m.Motes[m.Motes.Count - 1].Position, m.MotesLeft);
            }
            foreach (RoadMote o in m.Motes)
            {
                if (o.GoneMs != 0) continue;
                Vec2 to = who.Position - o.Position;
                if (to.Length < 0.45f) { o.Home = true; o.GoneMs = TimeMs; m.Harm++; Emit(EventKind.MoteStruck, who.Position, m.Harm); continue; }
                Vec2 way = to.NormalizedOr(new Vec2(1, 0));
                float sway = (float)Math.Sin(TimeMs / 420.0 + o.Sway) * 0.7f;
                o.Position += (way + new Vec2(-way.Y, way.X) * sway) * (o.Speed * Dt);
            }
            m.Motes.RemoveAll(o => o.GoneMs != 0 && TimeMs - o.GoneMs > 500);
            if (m.MotesLeft == 0 && m.Motes.TrueForAll(o => o.GoneMs != 0)) FinishPlay(m.Harm <= Karma.GuardGood ? "good" : m.Harm <= Karma.GuardFair ? "fair" : "poor");
        }

        void StrikeRoad(Func<Vec2, bool> reaches)
        {
            if (!RoadPlaying) return;
            if (Road.Doing.Play == RoadPlay.Chase && reaches(Road.People[Road.Doing.Who].Position)) { Emit(EventKind.RoadCut, Road.People[Road.Doing.Who].Position); FinishPlay("fair"); return; }
            if (Road.Doing.Play != RoadPlay.Guard) return;
            foreach (RoadMote o in Road.Motes) if (o.GoneMs == 0 && reaches(o.Position)) { o.Cut = true; o.GoneMs = TimeMs; Emit(EventKind.MoteCut, o.Position); }
        }

        (string, Vec2) EscortTo(Vec2 from)
        {
            string id = null;
            Vec2 to = from;
            float best = float.MaxValue;
            foreach (LandmarkDef l in Land.Def.Landmarks)
            {
                Vec2 at = LandMap.Ground.Points[l.Id];
                float d = Math.Abs(Vec2.Distance(at, from) - 24); // neither round the corner nor at the end of the world
                if (d < best && !(LandMap.Tide != null && LandMap.Tide.HeightAt(at) < 1)) { best = d; id = l.Id; to = at; }
            }
            Heard.Add("told." + id);
            return (id, to);
        }

        void RunEscort(RoadMeeting m, RoadPerson who)
        {
            float gap = Vec2.Distance(who.Position, PlayerPos);
            m.At = who.Position;
            if (Place != m.Land || gap > Karma.EscortFar) { FinishPlay("poor"); return; }
            if (Vec2.Distance(who.Position, m.Goal) < 3.2f && gap < 6 && !Hunted) { FinishPlay("good"); return; }
            if (gap > 8) { if (!m.called) { m.called = true; Emit(EventKind.RoadCalled, who.Position); } }
            else m.called = false;
            if (gap < 1.4f || gap > 11 || Hunted) return;
            Stroll(who, PlayerPos, Tuning.PlayerSpeed * Land.Def.Stride * Karma.EscortSpeed);
        }

        // ---- three bowls ----

        /// <summary>Where the bowl in this place, 0 to 2, is right now, while two of them change places.</summary>
        public Vec2 BowlAt(int place)
        {
            RoadMeeting m = Road;
            Vec2 middle = m.People[m.Doing.Who].Position + new Vec2(0, -0.95f);
            Vec2 Of(int i) => middle + new Vec2((i - 1) * 0.8f, 0);
            if (m.SwapA == m.SwapB || place != m.SwapA && place != m.SwapB) return Of(place);
            float k = Math.Max(0, Math.Min(1, (TimeMs - m.SwapMs) / (float)m.SwapSpan));
            // The rules have already changed them over, so each one is on its way here from the other place.
            Vec2 from = Of(place == m.SwapA ? m.SwapB : m.SwapA), to = Of(place);
            return from + (to - from) * k + new Vec2(0, (place == m.SwapA ? 1 : -1) * 0.34f * (float)Math.Sin(k * Math.PI));
        }
        public bool BowlsStill => RoadPlaying && Road.Doing.Play == RoadPlay.Cups && Road.SwapsLeft == 0 && Road.SwapA == Road.SwapB && Road.Lifted < 0;
        /// <summary>The pebble is seen before the first move.</summary>
        public bool PebbleShown => RoadPlaying && Road.Doing.Play == RoadPlay.Cups && TimeMs < Road.SwapMs && Road.SwapA == Road.SwapB && Road.SwapsLeft > 0;
        public bool InSleeve => RoadPlaying && Road.Doing.Play == RoadPlay.Cups && Road.Pebble < 0;

        void RunCups(RoadMeeting m)
        {
            if (Vec2.Distance(PlayerPos, m.At) > 9) { FinishPlay("poor"); return; }
            if (m.Lifted >= 0) { if (TimeMs - m.SwapMs > 900) FinishPlay(m.Lifted == 3 ? m.Pebble < 0 ? "good" : "poor" : m.Bowls[m.Lifted] == m.Pebble ? "good" : "poor"); return; }
            if (m.SwapA != m.SwapB) { if (TimeMs - m.SwapMs < m.SwapSpan) return; m.SwapA = m.SwapB = 0; }
            if (m.SwapsLeft == 0 || TimeMs < m.SwapMs) return;
            var r = new StableRandom(Seed, "swap", RoadCount + "." + m.SwapsLeft + "." + m.PhaseMs);
            int a = r.Next(3), b = (a + 1 + r.Next(2)) % 3;
            (m.Bowls[a], m.Bowls[b]) = (m.Bowls[b], m.Bowls[a]);
            m.SwapA = a; m.SwapB = b;
            m.SwapMs = TimeMs;
            m.SwapsLeft--;
            // The third time the pebble leaves the mat halfway through.
            if (m.Doing.Level == 3 && m.SwapsLeft == Karma.CupSwaps / 2) m.Pebble = -1;
            Emit(EventKind.BowlsSwapped, BowlAt(a));
        }

        /// <summary>0 to 2: a bowl. 3: the hand of whoever moved them. -1: none.</summary>
        public int BowlInReach
        {
            get
            {
                if (!BowlsStill || !PlayerAlive || Action != PlayerAction.None) return -1;
                int near = -1;
                float best = 1;
                for (int i = 0; i < 3; i++) { float d = Vec2.Distance(PlayerPos, BowlAt(i)); if (d < best) { best = d; near = i; } }
                return Vec2.Distance(PlayerPos, Road.People[Road.Doing.Who].Position) < Math.Min(best, 0.9f) ? 3 : near;
            }
        }
        public void LiftBowl()
        {
            int i = BowlInReach;
            if (i < 0) return;
            Road.Lifted = i;
            Road.SwapMs = TimeMs;
            Emit(EventKind.BowlLifted, i == 3 ? Road.People[Road.Doing.Who].Position : BowlAt(i), i);
        }

        // ---- for automatic runs and tests ----

        /// <summary>Puts one meeting right before the player, whatever the road looks like.</summary>
        public void RehearseRoad(string story, string act, Vec2? at = null) { LeaveRoad(); Road = null; RoadStory s = Karma.Story(story); Meet(s, s.Act(act), at ?? Resolve(PlayerPos + new Vec2(2.2f, 0.4f), Tuning.PlayerRadius)); }
        public void RehearseRoadEnd(string how) { if (!RoadPlaying) return; if (RoadDuelling) DropFighter(); FinishPlay(how); }
    }
}
