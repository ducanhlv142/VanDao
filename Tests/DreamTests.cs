using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao;
using VanDao.Core;

static partial class CoreTests
{
    static readonly string[] Sleepers = { "fisher", "porter", "noodle", "dikekeeper", "lampman", "lanternsmith" };
    static readonly string[] SleeperKeys = Sleepers.Concat(new[] { "own" }).ToArray();

    /// <summary>Hands that see a raised blow a quarter of a second late, step out of it or dash, and otherwise go for the nearest.</summary>
    static Func<World, PlayerInput> Dreamer(int late = 250) => w =>
    {
        DreamRun d = w.Dream;
        if (d == null) return new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0) };
        Vec2 me = w.PlayerPos;
        if (d.Phase != DreamPhase.Play)
        {
            Vec2 to = d.Phase == DreamPhase.Doors ? d.Doors[0].At : World.DreamMiddle;
            return new PlayerInput { AimPoint = to, Move = (to - me).NormalizedOr(Vec2.Zero) };
        }
        Vec2? run = null; bool now = false;
        void From(Vec2 at, bool fast) { run = (run ?? Vec2.Zero) + (me - at).NormalizedOr(new Vec2(1, 0)); now |= fast; }
        foreach (Shape s in d.Shapes.Where(x => x.Alive))
        {
            long at = d.Clock - s.StateMs; ShapeDef def = w.Dreams.Shapes[(int)s.Kind]; Vec2 to = me - s.Position;
            if (s.State == ShapeState.Windup && at >= late && s.Kind != ShapeKind.Caller && s.Kind != ShapeKind.Core)
            {
                bool lane = s.Kind == ShapeKind.Rusher || s.Kind == ShapeKind.Giant && s.Step == 2;
                if (lane) { if (Geometry.DistancePointSegment(me, s.Position, s.Position + s.Facing * 7) < 1) { var side = new Vec2(-s.Facing.Y, s.Facing.X); if (Vec2.Dot(side, to) < 0) side = side * -1; run = (run ?? Vec2.Zero) + side; now |= at > def.WindupMs - 120; } }
                else if (s.Kind != ShapeKind.Giant || s.Step == 0) { if (to.Length < def.Range + 0.7f) From(s.Position, at > def.WindupMs - 150); }
            }
            if (s.State == ShapeState.Act && s.Kind == ShapeKind.Rusher && to.Length < 1.5f) now = true;
        }
        foreach (DreamFall f in d.Falls) if (Vec2.Distance(f.At, me) < f.Wide + 0.3f && d.Clock - f.FromMs > late) From(f.At, f.LandsMs - d.Clock < 180);
        foreach (DreamWork k in d.Works) if (k.Kind == DreamWorkKind.Burst && Vec2.Distance(k.At, me) < World.BurstWide + 0.3f) From(k.At, true);
        foreach (DreamWave v in d.Waves) if (Vec2.Distance(v.From, me) - v.Radius is float gap && gap > 0 && gap < 0.45f && !World.InGap(v, me)) { now = true; run = (v.From - me).NormalizedOr(new Vec2(1, 0)); }
        DreamOrb near = d.Orbs.Where(o => !o.Mine && Vec2.Distance(o.At, me) < 1.7f).OrderBy(o => Vec2.Distance(o.At, me)).FirstOrDefault();
        if (d.EchoAt is Vec2 echo && Vec2.Distance(echo, me) < 1 && run == null) From(echo, false);
        Shape core = d.Shapes.Find(s => s.Alive && s.Kind == ShapeKind.Core);
        if (core != null) foreach (Shape p in d.Shapes.Where(x => x.Alive && x.Kind == ShapeKind.Peg)) if (Geometry.DistancePointSegment(me, core.Position, p.Position) < 0.6f) now = true;
        Shape prey = d.Shapes.Where(s => s.Alive && s.State != ShapeState.Rise && (s.Kind != ShapeKind.Crowd || s.Real) && (s.Kind != ShapeKind.Core || s.Open)).OrderBy(s => Vec2.Distance(s.Position, me) - (s.Kind == ShapeKind.Weeper ? 2 : 0)).FirstOrDefault();
        Vec2 aim = near?.At ?? prey?.Position ?? me + new Vec2(1, 0);
        Vec2 goal = d.Kind == DreamRoom.Shards && d.Shard >= 0 ? d.ShardAt : prey?.Position ?? World.DreamMiddle;
        Vec2 way = goal - me;
        Vec2 move = run ?? (d.Kind == DreamRoom.Shards ? way : prey != null && way.Length < 1.25f ? Vec2.Zero : way);
        bool can = near != null || prey != null && Vec2.Distance(prey.Position, me) < 1.7f;
        return new PlayerInput { AimPoint = aim, Move = move.NormalizedOr(Vec2.Zero), Press = now && w.TimeMs >= w.DashReadyMs && w.Action != PlayerAction.Dash ? Command.Dash : can && w.Action == PlayerAction.None && run == null ? Command.Slash : Command.None };
    };

    /// <summary>One whole night by those hands. Rooms got through, and whether the knot came loose.</summary>
    static (int rooms, bool whole, double seconds) Night(World w, string whose, int depth, int number, int late, Action<World> each = null)
    {
        w.RehearseDream(whose, depth, number);
        Func<World, PlayerInput> hands = Dreamer(late);
        DreamRun d = w.Dream; long from = w.TimeMs; int rooms = 0;
        for (int i = 0; i < 60000 && w.Dreaming; i++)
        {
            w.Tick(hands(w)); each?.Invoke(w);
            foreach (GameEvent e in w.Events) if (e.Kind == EventKind.DreamRoomCleared || e.Kind == EventKind.DreamRoomLost) rooms++;
            if (!w.Dreaming) break;
            switch (w.DreamThing)
            {
                case "light": w.TakeBoon(d.Offer.Count == 0 ? null : d.Offer[0]); break;
                case "rest": w.RestInDream("heal"); break;
                case "door.0": w.GoThrough(0); break;
                case "end": return (rooms, true, (w.TimeMs - from) / 1000.0);
            }
        }
        return (rooms, false, (w.TimeMs - from) / 1000.0);
    }

    /// <summary>dotnet T data dreams: how far those hands get, by law, depth and how late they see.</summary>
    static void DreamSample()
    {
        foreach (int late in new[] { 300 }) foreach (string whose in new[] { "fisher", "porter", "noodle", "dikekeeper", "lampman", "lanternsmith", "nobody" }) foreach (int depth in whose == "nobody" ? new[] { 1, 2, 3, 4, 6, 8 } : new[] { 1, 3 })
        {
            int whole = 0, rooms = 0; double time = 0; const int Nights = 12;
            var got = new (int rooms, bool whole, double seconds)[Nights];
            System.Threading.Tasks.Parallel.For(0, Nights, n => got[n] = Night(DreamField("d" + n).World, whose, depth, n + 1, late));
            foreach (var g in got) { whole += g.whole ? 1 : 0; rooms += g.rooms; time += g.seconds; }
            Console.WriteLine($"late {late} {whose,-13} depth {depth}: whole {whole}/{Nights}, rooms {rooms / (double)Nights:F1}, {time / Nights:F0} s");
        }
    }
    static readonly object fieldGate = new object();
    static GameFlow DreamField(string seed) { lock (fieldGate) { GameFlow f = Field(seed); return f; } }

    static string Pillow(World w) => w.Dreams.Seller.Id;
    static void Quiet4(GameFlow f) { World w = f.World; Tame(w); Calm(w); f.Autopilot = Idle; Frames(f, 1); }
    /// <summary>Lies down by hand, on the first pillow of that kind.</summary>
    static void LieOn(GameFlow f, string whose)
    {
        World w = f.World; Quiet4(f); Tell2Seller(f); Choose(f, "talk.ask.pillows"); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
        int n = whose == "nobody" || whose == "own" ? f.TalkOptions.ToList().FindIndex(o => o.Text == f.T("ui.dream.pillow." + whose)) : w.PillowsToday.IndexOf(whose) + (w.HerPillowOut ? 1 : 0); Check(n >= 0, "no pillow of " + whose);
        f.Press(GameAction.Choice1 + n); if (f.Screen == GameScreen.Talk) f.Press(GameAction.Choice1);
        Check(w.Dreaming && w.Place == Place.Dream && f.Screen == GameScreen.Play, "awake: " + f.Screen + " " + w.Place); Frames(f, 1); Whole(f.Message);
    }
    static void Tell2Seller(GameFlow f) { World w = f.World; Stand(f, w.PillowsAt + new Vec2(-0.5f, -0.6f)); Equal(Pillow(w), w.TalkPartner, "who would answer"); f.Press(GameAction.Interact); Whole(f.TalkLine); Check(f.TalkOptions.Count <= 6, "too many"); }
    static GameFlow Asleep(string whose = "nobody", int depth = 1, string seed = "w1") { GameFlow f = Field(seed); f.Autopilot = Idle; Tame(f.World); f.World.RehearseDream(whose, depth); return f; }
    static void DreamTicks(World w, int n, PlayerInput input = default) { for (int i = 0; i < n && w.Dreaming; i++) { w.Tick(input); input.Press = Command.None; } }
    static PlayerInput Aim(Vec2 at, Command press = Command.None) => new PlayerInput { AimPoint = at, Press = press };
    /// <summary>A room with nothing in it, that does not end.</summary>
    static World Empty(string whose = "nobody", int depth = 1) { World w = Asleep(whose, depth).World; w.RehearseRoom(DreamRoom.Falling); Bare(w); return w; }
    static void Bare(World w) { DreamRun d = w.Dream; d.UntilMs = long.MaxValue / 2; d.nextFallMs = long.MaxValue / 2; d.Left = 0; d.Falls.Clear(); d.Shapes.Clear(); d.Orbs.Clear(); d.Laws.Clear(); w.Map(Place.Dream).Solid.Clear(); w.PlayerPos = new Vec2(9, 3); w.PlayerHp = w.MaxHp; }
    static int CutOnce(World w, Shape s) { w.PlayerPos = s.Position + new Vec2(0, -1); int before = s.Hp; DreamTicks(w, 40, Aim(s.Position, Command.Slash)); return before - s.Hp; }
    static Shape Post(World w, Vec2 at, ShapeKind kind = ShapeKind.Heavy) { Shape s = w.RehearseShape(kind, at); s.StunMs = long.MaxValue / 2; s.Hp = s.HpMost = 1000; return s; }

    static void DreamWay()
    {
        GameFlow f = Field(); World w = f.World; Quiet4(f);
        Whole(Ask(f, "noodle", "talk.ask.told_pillows")); Check(f.Marks().Any(m => m.id == "pillows" && !m.seen), "not on the map");
        Stand(f, w.PillowsAt + new Vec2(-3, 0)); Frames(f, 2); Check(w.HasSeen("pillows") && f.Marks().Any(m => m.id == "pillows" && m.seen), "not found"); Whole(f.Message);
        Whole(Tell(f, Pillow(w), "talk.ask.pillow_how")); Equal(3, w.PillowsToday.Count, "pillows"); int marks = w.Wounds.Count, runs = w.DreamRuns, day = w.Day, qi = w.QiMilli = 5000; w.PlayerHp = 40; w.Coins = 9;
        LieOn(f, "nobody"); Equal(w.MaxHp, w.PlayerHp, "a body of its own"); Equal(runs + 1, w.DreamRuns, "runs"); Whole(f.DreamLine); Whole(f.DreamGoal); Equal(f.DreamGoal, f.ErrandLine, "what to do"); Check(f.InteractPrompt == null, "nothing to touch");
        f.Press(GameAction.Save); Equal(f.T("ui.save.dream"), f.Message, "saving in there"); Check(!w.IsSafePoint && w.TalkPartner == null && w.WildThing == null, "too much like being awake");
        f.Press(GameAction.Map); Equal(GameScreen.Talk, f.Screen, "the board"); Whole(f.TalkLine); f.Press(GameAction.Choice1); Equal(GameScreen.Play, f.Screen, "back"); f.Press(GameAction.Inventory); f.Press(GameAction.Back); f.Press(GameAction.Ride); f.Press(GameAction.Gaze); f.Press(GameAction.Beast); f.Press(GameAction.Steed); f.Press(GameAction.Soul); for (int i = 0; i < 3 && f.Screen != GameScreen.Play; i++) f.Press(GameAction.Back); Equal(GameScreen.Play, f.Screen, "stuck somewhere"); Check(w.Dreaming && !w.Riding && !w.SoulOut, "out by some other way");
        // One room, one light, one thing taken, and the way back.
        w.RehearseClear(); Frames(f, 1); Whole(f.Message); Equal(DreamPhase.Gift, w.Dream.Phase, "the light"); Whole(f.DreamGoal); Stand(f, World.DreamMiddle); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); Equal(3, f.TalkOptions.Count, "three of them"); foreach (TalkOption o in f.TalkOptions) Whole(o.Text);
        string first = w.Dream.Offer[0]; f.Press(GameAction.Choice1); Check(w.Dream.Has(first) && w.Dream.Phase == DreamPhase.Doors && w.Dream.Doors.Count == 2, "taken"); Whole(f.DreamGoal); f.Press(GameAction.Map); Check(f.TalkLine.Contains(f.BoonName(first)), "not on the board"); f.Press(GameAction.Back);
        foreach (DreamDoor door in w.Dream.Doors) { Stand(f, door.At); Whole(f.InteractPrompt); } int sand = w.Dream.Sand; Check(sand > 0, "no sand");
        Stand(f, World.DreamDoorway); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Choose(f, "ui.dream.wake.no"); Check(w.Dreaming, "woke by itself"); f.Press(GameAction.Interact); Choose(f, "ui.dream.wake.yes"); Frames(f, 1);
        Check(!w.Dreaming && w.AtPlain && w.DreamSand == sand && w.Day == day + 1 && w.PlayerHp >= 40 && w.PlayerHp < w.MaxHp, "awake: " + w.Place + " " + w.DreamSand + " " + w.PlayerHp + " " + (w.Day - day)); Whole(f.Message); Check(f.DreamLine == null && Vec2.Distance(w.PlayerPos, w.PillowsAt) < 2, "where"); Equal(marks, w.Wounds.Count, "marks on the body");
        Quiet4(f); Tell2Seller(f); Check(f.TalkOptions.Any(o => o.Text.Contains(sand.ToString())), "the sand"); CloseBoard(f);
    }

    static void DreamRooms()
    {
        GameFlow f = Asleep(); World w = f.World; DreamRun d = w.Dream;
        w.RehearseRoom(DreamRoom.Waves); int came = 0; for (int i = 0; i < 9000 && d.Phase == DreamPhase.Play; i++) { w.PlayerHp = w.MaxHp; w.Tick(default); foreach (GameEvent e in w.Events) if (e.Kind == EventKind.ShapeRose) came++; foreach (Shape s in d.Shapes.Where(x => x.Alive && w.Dream.Clock - x.StateMs > 300)) s.Hp = 1; if (i % 60 == 0) { w.PlayerPos = d.Shapes.Find(s => s.Alive)?.Position + new Vec2(0, -0.9f) ?? w.PlayerPos; w.Tick(Aim(w.PlayerPos + new Vec2(0, 1), Command.Slash)); } } Check(d.Phase == DreamPhase.Gift && came >= 4 && !d.Failed, "they never ended: " + came);
        // The lamp: nobody stands by it, and it goes out. The room can still be lived through, and gives nothing.
        w.RehearseRoom(DreamRoom.Lamp); w.PlayerPos = new Vec2(1, 1); int sand = d.Sand; for (int i = 0; i < 4000 && d.Phase == DreamPhase.Play; i++) { w.PlayerHp = w.MaxHp; w.PlayerPos = new Vec2(1, 1); w.Tick(default); if (i == 2500) Whole(f.DreamGoal); } Check(d.Failed && d.Phase == DreamPhase.Doors && d.Sand == sand + 1, "the lamp: " + d.LampHp + " " + d.Phase);
        w.RehearseRoom(DreamRoom.Lamp); for (int i = 0; i < 4000 && d.Phase == DreamPhase.Play; i++) { w.PlayerHp = w.MaxHp; d.Shapes.Clear(); w.Tick(default); } Check(!d.Failed && d.Phase == DreamPhase.Gift, "kept burning");
        // Seven shards. Whoever runs for them gets them, whoever stands does not.
        foreach (bool runs in new[] { true, false }) { w.RehearseRoom(DreamRoom.Shards); for (int i = 0; i < 5000 && d.Phase == DreamPhase.Play; i++) { w.PlayerHp = w.MaxHp; d.Shapes.Clear(); Check(w.Map(Place.Dream).Solid.All(c => Vec2.Distance(c.Position, d.ShardAt) > c.Radius + 0.5f), "in a column"); w.Tick(runs ? new PlayerInput { Move = (d.ShardAt - w.PlayerPos).NormalizedOr(Vec2.Zero), AimPoint = d.ShardAt } : default); } Check(d.Failed != runs, "shards: " + d.Caught); if (runs) Check(d.Caught >= 6, "too far apart: " + d.Caught); }
        w.RehearseRoom(DreamRoom.Falling); int hits = 0, fell = 0; for (int i = 0; i < 4000 && d.Phase == DreamPhase.Play; i++) { w.PlayerHp = w.MaxHp; w.Tick(default); hits += w.Events.Count(e => e.Kind == EventKind.PlayerHit); fell += w.Events.Count(e => e.Kind == EventKind.StarFell); } Check(hits > 2 && fell > 25 && d.Phase == DreamPhase.Gift, "stars " + fell + ", hits standing still " + hits);
        w.RehearseRoom(DreamRoom.Quiet); w.PlayerHp = 10; Stand(f, World.DreamMiddle); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); f.Press(GameAction.Choice1); Equal(10 + w.MaxHp * w.Dreams.QuietHeal / 100, w.PlayerHp, "rested"); Equal(DreamPhase.Doors, d.Phase, "on");
        w.RehearseRoom(DreamRoom.Quiet); w.PlayerPos = World.DreamMiddle; w.PlayerHp = w.MaxHp; int held = d.Boons.Count; Check(w.Dreams.Boon(w.RestInDream("boon")) != null && d.Boons.Count == held + 1 && w.PlayerHp < w.MaxHp, "out of the wall");
        w.RehearseRoom(DreamRoom.Quiet); w.PlayerPos = World.DreamMiddle; d.Sand = 10; string coin = w.RestInDream("sand"); Equal(coin == "won" ? 20 : 5, d.Sand, "thrown up");
        // Behind the fifth there is one door.
        d.Room = DreamDef.Rooms - 1; w.RehearseRoom(DreamRoom.Shards); w.RehearseClear(); w.PlayerPos = World.DreamMiddle; w.TakeBoon(d.Offer[0]); Equal(1, d.Doors.Count, "doors"); w.PlayerPos = d.Doors[0].At; f.Press(GameAction.Interact); Equal(DreamRoom.Knot, d.Kind, "the bottom");
    }

    static void DreamFloors()
    {
        World w = Asleep().World; DreamRun d = w.Dream; var kinds = new HashSet<string>();
        for (int n = 0; n < 120; n++)
        {
            d.Number = n; d.Room = n % 5; w.RehearseRoom(n % 2 == 0 ? DreamRoom.Waves : DreamRoom.Falling); WildMap m = w.Map(Place.Dream); d.Room = n % 5;
            Check(m.AllReached(new List<Vec2> { World.DreamMiddle, new Vec2(5.2f, 7.6f), new Vec2(12.8f, 7.6f), new Vec2(9, 7.6f) }, w.Floor, tuning.PlayerRadius), "shut off in room " + n);
            w.RehearseClear(); w.PlayerPos = World.DreamMiddle; Check(d.Offer.Count == 3 && d.Offer.Distinct().Count() == 3 && d.Offer.All(id => w.Dreams.Boon(id).Needs == null || d.Has(w.Dreams.Boon(id).Needs)), "what the light holds"); w.TakeBoon(null); if (d.Doors.Count == 2) { Check(d.Doors[0].Room != d.Doors[1].Room && d.Doors[0].Family != d.Doors[1].Family, "no choice at all"); kinds.Add(d.Doors[0].Room.ToString()); }
        }
        Check(kinds.Count == 5, "always the same doors: " + string.Join(" ", kinds));
        System.Threading.Tasks.Parallel.For(0, 24, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, n => { World x = Started(seed: "map" + n).World; x.Place = Place.Plain; Vec2 s = x.PillowsAt; WildMap g = x.PlainLand.Ground; Check(g.AllReached(new List<Vec2> { s }, new Vec2(x.Plain.Width, x.Plain.Height), tuning.PlayerRadius) && g.Solid.All(c => Vec2.Distance(c.Position, s) > c.Radius + 0.6f) && Vec2.Distance(s, x.FordAt) > 2.5f && Vec2.Distance(s, x.StairAt) > 2.5f && g.Gates.Values.All(p => Vec2.Distance(p, s) > 2) && Vec2.Distance(s, g.Points[PlainDef.Market]) < 40, "the mat in map" + n); });
        // The same night comes out the same, and the next one does not.
        string Doors(int number) { World x = Field().World; Tame(x); x.RehearseDream("nobody", 2, number); string all = ""; for (int i = 0; i < 4; i++) { x.RehearseClear(); x.PlayerPos = World.DreamMiddle; all += string.Join(",", x.Dream.Offer); x.TakeBoon(x.Dream.Offer[0]); all += string.Join(",", x.Dream.Doors.Select(o => o.Room + "." + o.Family)); x.PlayerPos = x.Dream.Doors[0].At; x.GoThrough(0); if (x.Dream.Kind == DreamRoom.Quiet) break; } return all; }
        Equal(Doors(7), Doors(7), "the same night"); Check(Enumerable.Range(1, 6).Select(Doors).Distinct().Count() == 6, "every night alike");
    }

    static void DreamShapes()
    {
        foreach (ShapeKind kind in new[] { ShapeKind.Cutter, ShapeKind.Caller, ShapeKind.Rusher, ShapeKind.Heavy, ShapeKind.Giant })
        {
            // Whoever only stands there is hit. Whoever dashes when it lands is not, that once.
            World w = Empty(); int marks = w.Wounds.Count; w.RehearseShape(kind, new Vec2(9, 5.2f)); int hit = -1; for (int i = 0; i < 1500 && hit < 0; i++) { w.Tick(Aim(new Vec2(9, 5))); if (w.PlayerHp < w.MaxHp) hit = i; } Check(hit > w.Dreams.Shapes[(int)kind].WindupMs / 10, kind + " never hit, or without a sign: " + hit); Check(w.PlayerHp > w.MaxHp / 2 && w.Wounds.Count == marks, kind + " is too much at once: " + w.PlayerHp);
        }
        {
            World w = Empty(); Shape s = w.RehearseShape(ShapeKind.Heavy, new Vec2(9, 4.2f)); bool dodged = false; for (int i = 0; i < 400 && !dodged; i++) { bool now = s.State == ShapeState.Windup && w.Dream.Clock - s.StateMs == w.Dreams.Shapes[(int)ShapeKind.Heavy].WindupMs - 60; w.Tick(new PlayerInput { AimPoint = s.Position, Move = now ? new Vec2(0.1f, 0) : Vec2.Zero, Press = now ? Command.Dash : Command.None }); dodged |= w.Events.Any(e => e.Kind == EventKind.PlayerEvaded); } Check(dodged && w.PlayerHp == w.MaxHp, "no way out of it");
            // Two blows at once hurt once.
            w = Empty(); w.RehearseShape(ShapeKind.Heavy, new Vec2(8, 3)); w.RehearseShape(ShapeKind.Heavy, new Vec2(10, 3)); int hits = 0; for (int i = 0; i < 160; i++) { w.Tick(Aim(new Vec2(9, 5))); hits += w.Events.Count(e => e.Kind == EventKind.PlayerHit); } Equal(1, hits, "at once");
            // A blade sends the light away.
            w = Empty(); w.Dream.Orbs.Add(new DreamOrb { At = new Vec2(9, 4.6f), Dir = new Vec2(0, -1) }); DreamTicks(w, 40, Aim(new Vec2(9, 5), Command.Slash)); Check(w.Dream.Orbs.Count == 0 && w.PlayerHp == w.MaxHp, "not cut");
            // While one cries, another is hard to hurt.
            w = Empty(); Shape big = Post(w, new Vec2(9, 4)); int plain = CutOnce(w, big); Shape cries = w.RehearseShape(ShapeKind.Weeper, new Vec2(9, 7)); DreamTicks(w, 3); Equal(big, cries.Guards, "for whom"); int hard = CutOnce(w, big); Check(hard * 2 < plain && hard > 0, "guarded: " + plain + " and " + hard); cries.Hp = 1; CutOnce(w, cries); Check(!cries.Alive, "still cries"); Equal(plain, CutOnce(w, big), "after it");
            // The flying sword and the arts reach them as well.
            w = Empty(); big = Post(w, new Vec2(9, 5)); DreamTicks(w, 200, Aim(big.Position, Command.Skill)); Check(big.Hp < 1000, "the sword went through");
        }
        // Every kind falls, and what falls says so.
        foreach (ShapeKind kind in new[] { ShapeKind.Cutter, ShapeKind.Caller, ShapeKind.Rusher, ShapeKind.Heavy, ShapeKind.Weeper }) { World w = Empty(); Shape s = w.RehearseShape(kind, new Vec2(9, 4)); s.StunMs = long.MaxValue / 2; int cuts = 0; while (s.Alive && cuts < 12) { CutOnce(w, s); cuts++; } Check(!s.Alive && cuts <= 7, kind + " took " + cuts); }
        // Deeper they bear more and hit harder.
        World one = Empty(), five = Empty("nobody", 5); Check(five.RehearseShape(ShapeKind.Cutter, new Vec2(9, 5)).HpMost > one.RehearseShape(ShapeKind.Cutter, new Vec2(9, 5)).HpMost * 3 / 2, "no deeper");
    }

    static void DreamLaws()
    {
        World With(DreamLaw law) { World x = Empty(); x.Dream.Laws.Add(law); return x; }
        World w = With(DreamLaw.Current); DreamTicks(w, 100); Equal(9f, w.PlayerPos.X, "the calm"); DreamTicks(w, 200); float east = w.PlayerPos.X; Check(east > 10, "no pull"); DreamTicks(w, 900); Check(w.PlayerPos.X < east, "never turns");
        w = With(DreamLaw.Echo); for (int i = 0; i < 130; i++) w.Tick(new PlayerInput { AimPoint = new Vec2(18, 3), Move = new Vec2(1, 0) }); Equal(w.MaxHp, w.PlayerHp, "too early"); DreamTicks(w, 80); Check(w.Dream.EchoAt == null, "too early to see"); DreamTicks(w, 40); Check(w.Dream.EchoAt is Vec2 e && Vec2.Distance(e, new Vec2(9, 3)) < 1, "where it walks"); DreamTicks(w, 200); Check(w.PlayerHp < w.MaxHp, "it walked through");
        w = With(DreamLaw.Echo); Shape s = Post(w, new Vec2(9, 4)); CutOnce(w, s); int before = s.Hp; w.PlayerPos = new Vec2(2, 2); DreamTicks(w, 260); Check(s.Hp < before, "its cut does nothing");
        w = With(DreamLaw.Hunger); DreamTicks(w, 800); Equal(w.MaxHp - 10, w.PlayerHp, "eight seconds"); w.PlayerHp = 2; DreamTicks(w, 400); Equal(1, w.PlayerHp, "never the last"); s = Post(w, new Vec2(9, 4)); s.Hp = 1; CutOnce(w, s); Check(w.PlayerHp >= w.Dreams.HungerFeeds, "nothing to eat");
        w = With(DreamLaw.Still); long at = w.Dream.Clock; DreamTicks(w, 100); Equal(150L, w.Dream.Clock - at, "standing still"); at = w.Dream.Clock; for (int i = 0; i < 50; i++) w.Tick(new PlayerInput { AimPoint = new Vec2(18, 3), Move = new Vec2(1, 0) }); Check(w.Dream.Clock - at >= 490, "walking");
        w = With(DreamLaw.Beam); s = Post(w, World.DreamMiddle + new Vec2(3, 0)); w.Dream.clockMicro = 0; w.Dream.Clock = 0; int lit = CutOnce(w, s); w.Dream.clockMicro = 4500000; int dark = CutOnce(w, s); Check(lit > dark * 2, "lit " + lit + ", dark " + dark);
        w = With(DreamLaw.Mirror); w.PlayerPos = new Vec2(5, 3); s = Post(w, World.MirrorOf(new Vec2(5, 4))); DreamTicks(w, 40, Aim(new Vec2(5, 4), Command.Slash)); Check(s.Hp < 1000, "the other side"); w.PlayerPos = new Vec2(9, 1.2f); w.Dream.Falls.Add(new DreamFall { At = World.MirrorOf(w.PlayerPos), Wide = 1, LandsMs = w.Dream.Clock + 50 }); DreamTicks(w, 10); Check(w.PlayerHp < w.MaxHp, "only one way");
        // Everybody dreams by one law, and far down there are two.
        foreach (DreamerDef d in w.Dreams.Dreamers) { World x = Asleep(d.Trade).World; Equal(d.Law, x.Dream.Laws.Single(), d.Trade); } Equal(2, Asleep("nobody", w.Dreams.DeepForSecond).World.Dream.Laws.Distinct().Count(), "far down"); World own = Asleep("own", 3).World; var seen = new HashSet<DreamLaw>(); for (int i = 0; i < 5; i++) { own.RehearseRoom(DreamRoom.Waves); seen.Add(own.Dream.Laws[0]); } Equal(5, seen.Count, "her nights");
    }

    static void DreamBoonsWork()
    {
        World With(params string[] ids) { World x = Empty(); foreach (string id in ids) x.RehearseBoon(id); return x; }
        int Cut(World x, Action<World, Shape> first = null) { Shape q = Post(x, new Vec2(9, 4)); first?.Invoke(x, q); return CutOnce(x, q); }
        int bare = Cut(With()); Equal(tuning.SlashDamage, bare, "a bare cut");
        World w = With(DreamBoons.Burn); Shape s = Post(w, new Vec2(9, 4)); CutOnce(w, s); int now = s.Hp; Equal(3, s.Burns, "alight"); DreamTicks(w, 160); Check(s.Hp < now && s.Burns == 0, "does not burn"); int burnt = now - s.Hp;
        w = With(DreamBoons.Burn, DreamBoons.Bellows); s = Post(w, new Vec2(9, 4)); CutOnce(w, s); now = s.Hp; DreamTicks(w, 80); Check(now - s.Hp > burnt / 2 && s.Burns == 0, "bellows");
        Check(Cut(With(DreamBoons.Heat), (x, q) => { q.Burns = 1; q.nextBurnMs = long.MaxValue; }) > bare, "heat");
        w = With(DreamBoons.Burn, DreamBoons.Spread, DreamBoons.Hearth); s = Post(w, new Vec2(9, 4)); Shape other = Post(w, new Vec2(10.6f, 5)); s.Burns = 1; s.nextBurnMs = long.MaxValue; s.Hp = 1; w.PlayerHp = 50; CutOnce(w, s); Check(!s.Alive && other.Burns > 0 && w.PlayerHp == 55, "hand to hand: " + w.PlayerHp);
        w = With(DreamBoons.Double); s = Post(w, new Vec2(9, 3.8f)); w.Tick(new PlayerInput { Move = new Vec2(1, 0), AimPoint = new Vec2(18, 3), Press = Command.Dash }); Equal(1, w.Dream.Works.Count, "left standing"); DreamTicks(w, 60); Check(s.Hp == 1000 - tuning.SlashDamage * 75 / 100, "the double: " + s.Hp); int once = s.Hp;
        w = With(DreamBoons.Double, DreamBoons.Twice, DreamBoons.Kindled); s = Post(w, new Vec2(9, 3.8f)); w.Tick(new PlayerInput { Move = new Vec2(1, 0), AimPoint = new Vec2(18, 3), Press = Command.Dash }); DreamTicks(w, 100); Check(s.Hp < once && s.StruckMs > 0, "twice"); Check(w.Dream.Works.Count == 0, "for ever");
        w = With(DreamBoons.Answer, DreamBoons.Interest); w.PlayerHp = 60; w.Dream.Falls.Add(new DreamFall { At = w.PlayerPos, Wide = 4, LandsMs = w.Dream.Clock + 80 }); w.Tick(new PlayerInput { Move = new Vec2(1, 0), AimPoint = new Vec2(18, 3), Press = Command.Dash }); DreamTicks(w, 30); Equal(65, w.PlayerHp, "interest"); Equal(bare * 2, Cut(w), "the answer"); Equal(bare, Cut(w), "only one");
        w = With(DreamBoons.Veil); w.Tick(new PlayerInput { Move = new Vec2(1, 0), AimPoint = new Vec2(18, 3), Press = Command.Dash }); DreamTicks(w, 25); Check(w.PlayerInvulnerable, "seen again too soon"); DreamTicks(w, 40); Check(!w.PlayerInvulnerable, "never seen again");
        w = With(DreamBoons.Pull); s = Post(w, new Vec2(9, 4)); w.PlayerPos = new Vec2(9, 2.6f); DreamTicks(w, 40, Aim(s.Position, Command.Slash)); Check(s.Position.Y < 3.6f && s.SlowMs > w.Dream.Clock, "not pulled"); w.RehearseBoon(DreamBoons.Heavy); Check(CutOnce(w, s) > bare, "wet");
        w = With(DreamBoons.Ring, DreamBoons.Storm); Shape far = Post(w, new Vec2(9, 1.4f)), side = Post(w, new Vec2(12.5f, 3)); s = Post(w, new Vec2(9, 4)); for (int i = 0; i < 4; i++) { Equal(1000, far.Hp, "too soon"); CutOnce(w, s); } Check(far.Hp < 1000 && side.Hp < 1000, "the ring and its four");
        w = With(DreamBoons.Rest); w.PlayerHp = 30; w.RehearseClear(); Equal(30 + w.MaxHp / 10, w.PlayerHp, "after a room");
        w = With(DreamBoons.Crescent); far = Post(w, new Vec2(9, 7)); for (int i = 0; i < 3; i++) { Equal(1000, far.Hp, "every one"); w.PlayerPos = new Vec2(9, 3); DreamTicks(w, 40, Aim(far.Position, Command.Slash)); } Check(far.Hp < 1000, "no wind");
        w = With(DreamBoons.Quick); Equal(tuning.DashCooldownMs * 65 / 100, w.DashCooldownMs, "quick feet"); w = With(DreamBoons.Stride); for (int i = 0; i < 100; i++) w.Tick(new PlayerInput { AimPoint = new Vec2(18, 3), Move = new Vec2(1, 0) }); Check(Math.Abs(w.PlayerPos.X - 9 - tuning.PlayerSpeed * 1.15f) < 0.05f, "stride " + w.PlayerPos.X);
        w = With(DreamBoons.Turn); s = Post(w, new Vec2(9, 7)); w.Dream.Orbs.Add(new DreamOrb { At = new Vec2(9, 4.6f), Dir = new Vec2(0, -1) }); DreamTicks(w, 120, Aim(s.Position, Command.Slash)); Equal(1000 - tuning.SlashDamage * 2, s.Hp, "sent back");
        int most = Empty().MaxHp; w = With(DreamBoons.Edge); Equal(most - 25, w.MaxHp, "the price"); Equal(bare * 145 / 100, Cut(w), "the edge"); w = With(DreamBoons.Brink); w.PlayerHp = 20; Equal(bare * 145 / 100, Cut(w), "the brink");
        w = With(DreamBoons.Year); int years = w.Years, day = w.Day; w.DamagePlayer(9999, "dream.star"); Check(w.Dreaming && w.PlayerHp == w.MaxHp * 40 / 100 && w.Years == years - 1, "stood up"); w.DamagePlayer(9999, "dream.star"); DreamTicks(w, 2); Check(!w.Dreaming, "twice");
        w = With(); w.RehearseClear(); int sand = w.Dream.Sand; w = With(DreamBoons.Greed); w.RehearseClear(); Check(w.Dream.Sand > sand, "greed");
        w = With(DreamBoons.Ripple); s = Post(w, new Vec2(9, 4)); w.Dream.Falls.Add(new DreamFall { At = w.PlayerPos, Wide = 1, LandsMs = w.Dream.Clock + 10 }); DreamTicks(w, 5); Check(s.Hp < 1000 && w.PlayerHp < w.MaxHp, "the ripple");
        // What needs both comes to whoever holds both.
        w = Empty(); w.RehearseBoon(DreamBoons.Burn); w.RehearseBoon(DreamBoons.Double); bool pair = false; for (int i = 0; i < 40; i++) { w.Dream.Number = i; w.RehearseRoom(DreamRoom.Waves); w.Dream.Room = 2; w.RehearseClear(); pair |= w.Dream.Offer.Contains(DreamBoons.Kindled); Check(!w.Dream.Offer.Contains(DreamBoons.Storm), "without either"); } Check(pair, "never");
    }

    static void DreamKnots()
    {
        // The big one: three kinds of blow, and it calls for help once.
        World w = Asleep("lampman").World; w.RehearseRoom(DreamRoom.Knot); w.Dream.Laws.Clear(); DreamRun d = w.Dream; Shape g = d.Shapes.Single(); Equal(ShapeKind.Giant, g.Kind, "the big one"); var steps = new HashSet<string>(); for (int i = 0; i < 4000; i++) { w.PlayerHp = w.MaxHp; w.PlayerPos = i >= 2500 ? g.Position + new Vec2(0, -1.2f) : new Vec2(i / 400 % 2 == 0 ? 2 : 16, 2); w.Tick(default); foreach (GameEvent e in w.Events) if (e.Kind == EventKind.ShapeWinds) steps.Add(e.Tag); } Check(steps.Contains("giant.0") && steps.Contains("giant.1") && steps.Contains("giant.2"), "always the same: " + string.Join(" ", steps));
        g.Hp = g.HpMost / 2; DreamTicks(w, 3); Equal(3, d.Shapes.Count(s => s.Alive), "called"); g.Hp = 1; w.PlayerHp = w.MaxHp; g.StunMs = long.MaxValue / 2; CutOnce(w, g); DreamTicks(w, 2); Equal(DreamPhase.End, d.Phase, "loose");
        // A ring passes over whoever stands in its gap.
        w = Empty(); w.Dream.Waves.Add(new DreamWave { From = new Vec2(9, 7), Gap = -90 }); DreamTicks(w, 200); Equal(w.MaxHp, w.PlayerHp, "in the gap"); w.Dream.Waves.Add(new DreamWave { From = new Vec2(9, 7), Gap = 90 }); DreamTicks(w, 200); Check(w.PlayerHp < w.MaxHp, "through a wall of light");
        // Six, and one of them is there.
        w = Asleep("noodle").World; w.RehearseRoom(DreamRoom.Knot); w.Dream.Laws.Clear(); d = w.Dream; DreamTicks(w, 90); Equal(6, d.Shapes.Count(s => s.Alive), "six"); Equal(1, d.Shapes.Count(s => s.Real), "one"); w.Map(Place.Dream).Solid.Clear(); Shape f = d.Shapes.Find(s => !s.Real); CutOnce(w, f); Check(!f.Alive && d.Caught == 0, "not that one"); w.PlayerPos = f.Position; w.PlayerHp = w.MaxHp; DreamTicks(w, 80); Check(w.PlayerHp < w.MaxHp, "it did not burst");
        for (int k = 0; k < w.KnotNeeds; k++) { for (int i = 0; i < 300 && !d.Shapes.Any(s => s.Alive && s.Real && s.State != ShapeState.Rise); i++) { w.PlayerHp = w.MaxHp; w.Tick(default); } Shape real = d.Shapes.Find(s => s.Alive && s.Real); w.PlayerHp = w.MaxHp; for (int i = 0; i < 20 && real.Alive; i++) CutOnce(w, real); Equal(k + 1, d.Caught, "the right one"); } DreamTicks(w, 3); Equal(DreamPhase.End, d.Phase, "loose");
        // Tied, it cannot be hurt. Cut loose, it can, for a while.
        w = Asleep("lanternsmith").World; w.RehearseRoom(DreamRoom.Knot); w.Dream.Laws.Clear(); w.Map(Place.Dream).Solid.Clear(); d = w.Dream; DreamTicks(w, 90); Shape core = d.Shapes.Find(s => s.Kind == ShapeKind.Core); Equal(4, d.Shapes.Count(s => s.Kind == ShapeKind.Peg), "pegs"); Equal(0, CutOnce(w, core), "tied");
        int thread = 0; for (int i = 0; i < 900 && thread == 0; i++) { w.PlayerHp = w.MaxHp; d.Orbs.Clear(); w.PlayerPos = World.DreamMiddle + new Vec2(3, 0); w.Tick(default); thread += w.Events.Count(e => e.Kind == EventKind.PlayerHit); } Check(thread == 1, "threads that do not cut");
        void Untie() { for (int i = 0; i < 40 && d.Shapes.Any(s => s.Alive && s.Kind == ShapeKind.Peg); i++) { w.PlayerHp = w.MaxHp; d.Orbs.Clear(); CutOnce(w, d.Shapes.Find(s => s.Alive && s.Kind == ShapeKind.Peg)); } } Untie(); Check(core.Open, "still tied"); w.PlayerHp = w.MaxHp; Check(CutOnce(w, core) > 0, "loose and whole"); w.PlayerPos = new Vec2(2, 2); DreamTicks(w, 700); Check(!core.Open && d.Shapes.Count(s => s.Alive && s.Kind == ShapeKind.Peg) == 3, "tied again"); DreamTicks(w, 80); Untie(); core.Hp = 1; CutOnce(w, core); DreamTicks(w, 2); Equal(DreamPhase.End, d.Phase, "loose");
    }

    static void DreamFalling()
    {
        GameFlow f = Field(); World w = f.World; Quiet4(f); w.Coins = 9; w.PlayerHp = 33; int day = w.Day, years = w.Years; LieOn(f, "nobody"); w.Dream.Sand = 9; w.DamagePlayer(9999, "dream.star"); Frames(f, 2);
        Check(!w.Dreaming && w.AtPlain && w.PlayerAlive && w.DreamSand == 5 && w.Day == day + 1 && w.Years == years && w.Coins == 9 && w.PlayerHp >= 33, "waking from a fall: " + w.DreamSand); Whole(f.Message); Check(w.IsSafePoint, "not quite awake");
        w.DreamSand = w.Dreams.GuideSand; Quiet4(f); Tell2Seller(f); Choose(f, "talk.ask.dream_sand"); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); Choose(f, "ui.sand.guide"); Check(w.HasUpgrade("guide") && w.DreamSand == 0, "the thread"); Choose(f, "ui.sand.reroll"); Equal(f.T("ui.sand.poor"), f.Message, "for nothing"); CloseBoard(f);
        LieOn(f, "nobody"); w.Dream.Sand = 9; w.DamagePlayer(9999, "dream.star"); Frames(f, 2); Equal(9, w.DreamSand, "all of it");
        w.DreamSand = 200; int progress = w.Progress; Quiet4(f); Tell2Seller(f); Choose(f, "talk.ask.dream_sand"); Choose(f, "ui.sand.reroll"); Choose(f, "ui.sand.fourth"); for (int i = 0; i < w.Dreams.Wares.Count; i++) f.Press(GameAction.Choice1); Check(w.Dreams.Wares.All(x => w.Bag.Exists(b => b.Def.Id == x.item)), "wares"); Choose(f, "ui.sand.burn"); Equal(progress + w.Dreams.Practice * 1000, w.Progress, "swallowed"); CloseBoard(f); Check(w.DreamSand >= 0 && w.HasUpgrade("fourth"), "all bought");
        LieOn(f, "nobody"); w.RehearseClear(); Stand(f, World.DreamMiddle); f.Press(GameAction.Interact); Equal(5, f.TalkOptions.Count, "four and the needle"); string was = string.Join(",", w.Dream.Offer); Choose(f, "ui.dream.reroll"); Check(string.Join(",", w.Dream.Offer) != was && f.TalkOptions.Count == 4, "turned over");
    }

    static void DreamersEnd()
    {
        foreach (bool take in new[] { false, true })
        {
            GameFlow f = Field(); World w = f.World; Equal(DreamEnd.None, w.HerEnd, "her"); int n = 0;
            foreach (string who in Sleepers)
            {
                while (!w.PillowsToday.Contains(who)) w.PassDays(1);
                LieOn(f, who); DreamRun d = w.Dream; Equal(1 + n / 2, d.Depth, "how deep"); if (!take && n > 0) { Equal(DreamPhase.Start, d.Phase, "what the others left"); Stand(f, World.DreamMiddle); f.Press(GameAction.Interact); Whole(f.TalkLine); f.Press(GameAction.Choice1); Equal(1, d.Boons.Count, "carried in"); }
                for (int r = 1; r <= DreamDef.Rooms; r++) { d.Room = r; Check(f.HasText("ui.dream." + who + "." + r), "a hole in it"); } w.RehearseRoom(DreamRoom.Knot); w.RehearseClear(); Stand(f, World.DreamMiddle); Check(w.KnotAsks, "nothing to choose"); Whole(f.InteractPrompt); f.Press(GameAction.Interact); Whole(f.TalkLine); int sand = w.DreamSand + d.Sand;
                Choose(f, "ui.dream." + who + (take ? ".do_take" : ".do_free")); Whole(f.TalkLine); CloseBoard(f); Check(!w.Dreaming && w.DreamerState(who) == (take ? "took" : "free"), "settled"); Equal(take, w.Bag.Exists(b => b.Def.Id == w.Dreams.Of(who).Item), "the thing"); Equal(sand + (take ? 0 : w.Dreams.KnotSand), w.DreamSand, "sand"); n++; Equal(n, w.DreamersSettled, "how many"); Check(!w.PillowsToday.Contains(who), "again");
                string id = w.Villagers.Find(v => v.Def.Trade == who)?.Def.Id; if (id == null && w.AtPlain) { VillagerDef there = w.Plain.People.Find(v => v.Trade == who); if (there == null) continue; Quiet4(f); Tell(f, there.Id, null); Check(w.Heard.Contains("dream_said." + who), who + " says nothing"); if (take) Whole(Ask(f, who, "talk.ask.dream_took")); }
            }
            // Then there is only hers.
            Check(w.HerPillowOut && w.KnowsTheDoor, "hers"); string way = take ? "taken" : "told"; Quiet4(f); Whole(Tell(f, Pillow(w), "talk.ask.pillow_she")); Whole(Tell(f, Pillow(w), "talk.ask.pillow_door")); int years = w.Years; LieOn(f, "own"); w.RehearseRoom(DreamRoom.Knot); w.RehearseClear(); Stand(f, World.DreamMiddle); f.Press(GameAction.Interact); Whole(f.TalkLine); Equal(3, f.TalkOptions.Count, "three ways"); Choose(f, "ui.dream.own.do_" + way); Whole(f.TalkLine); CloseBoard(f);
            Equal(take ? DreamEnd.Taken : DreamEnd.Told, w.HerEnd, "how it ended"); Equal(years - (take ? w.Dreams.SeatYears : 0), w.Years, "years"); Equal(!take, w.Bag.Exists(b => b.Def.Id == w.Dreams.OwnItem), "three knocks"); Check(!take || w.HasUpgrade("guide") && w.HasUpgrade("fourth"), "her tools"); Quiet4(f); Whole(Tell(f, Pillow(w), "talk.ask.pillow_after")); LieOn(f, "nobody"); Check(w.Dreaming, "no more nights");
        }
        // Whoever never found out can only let her sleep, or sit down there.
        { GameFlow f = Asleep("own", 3); World w = f.World; w.RehearseRoom(DreamRoom.Knot); w.RehearseClear(); Stand(f, World.DreamMiddle); f.Press(GameAction.Interact); Equal(2, f.TalkOptions.Count, "two ways"); Choose(f, "ui.dream.own.do_slept"); CloseBoard(f); Equal(DreamEnd.Slept, w.HerEnd, "asleep"); }
        // Nobody's night ends without a question, and opens the next one down.
        { GameFlow f = Asleep(); World w = f.World; w.RehearseRoom(DreamRoom.Knot); w.RehearseClear(); Equal(1, w.DreamDeep, "how deep"); Stand(f, World.DreamMiddle); f.Press(GameAction.Interact); Equal(1, f.TalkOptions.Count, "a question"); f.Press(GameAction.Choice1); Check(!w.Dreaming && w.DeepestNow == 2, "the next"); Quiet4(f); Tell2Seller(f); Choose(f, "talk.ask.pillows"); Choose(f, "ui.dream.pillow.nobody"); Equal(3, f.TalkOptions.Count, "two depths"); f.Press(GameAction.Choice1); Equal(2, w.Dream.Depth, "deeper"); }
        // Somebody who died has no pillow, and does not stand in the way of hers.
        { World w = Field().World; w.Heard.Add("gone." + w.Plain.Who("noodle")); Equal("gone", w.DreamerState("noodle"), "whoever left"); Check(!w.PillowsToday.Contains("noodle"), "a pillow of nobody there"); foreach (string who in Sleepers) if (who != "noodle") w.Heard.Add("dream.free." + who); Check(w.HerPillowOut, "waits for ever"); }
    }

    static void DreamHands()
    {
        // Simulated hands, a third of a second late: the first depth can be done, and doing nothing cannot.
        var got = new (int rooms, bool whole, double seconds)[8]; System.Threading.Tasks.Parallel.For(0, got.Length, n => got[n] = Night(DreamField("hand" + n).World, n < 6 ? Sleepers[n] : "nobody", 1, n + 1, 300)); Check(got.Count(g => g.whole) >= 6, "too hard: " + string.Join(", ", got.Select(g => g.whole + " " + g.rooms))); Check(got.All(g => g.seconds < 240), "too long: " + got.Max(g => g.seconds));
        foreach (string who in new[] { "nobody", "porter" }) { World w = Asleep(who).World; DreamTicks(w, 30000); Check(!w.Dreaming && w.PlayerAlive, "asleep for ever"); }
    }

    static void DreamSaved() => WithStore(store =>
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v33.json"), store.MainPath, true); // written by the version before
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World; Check(w.AtPlain && w.Coins == 37 && w.CompanionOf(CompanionsDef.Rabbit) != null && w.DreamSand == 0 && w.DreamRuns == 0, "who was there");
        Quiet4(f); Whole(Tell(f, Pillow(w), null)); LieOn(f, "nobody"); w.RehearseRoom(DreamRoom.Knot); w.RehearseClear(); Stand(f, World.DreamMiddle); w.LeaveKnot(); w.Heard.Add("dream.took.porter"); Quiet4(f); w.GreatHere.At = Vec2.Zero; int sand = w.DreamSand; Check(sand > 0 && w.DreamDeep == 1, "a whole night"); f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving"); string text = File.ReadAllText(store.MainPath);
        f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading"); w = f.World; Check(w.DreamSand == sand && w.DreamDeep == 1 && w.DreamRuns == 1 && w.DreamerState("porter") == "took" && w.KnowsTheDoor, "forgotten"); Equal(text, SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), "changed");
        void Bad(string from, string to, string what) { Check(text.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(text.Replace(from, to), tuning, wind, WithArts(), Words()), what); } Bad("\"deep\": 1", "\"deep\": 5", "deeper than nights"); Bad("\"sand\": " + sand, "\"sand\": -1", "less than nothing");
    });

    static void DreamData()
    {
        GameFlow f = Field(); World w = f.World; DreamDef d = w.Dreams;
        foreach (BoonDef b in d.Boons) { Whole(f.T("ui.boon." + b.Id)); Whole(f.T("ui.boon." + b.Id + ".text").Replace("{0}", "1").Replace("{1}", "1")); }
        foreach (DreamLaw l in Enum.GetValues(typeof(DreamLaw))) if (l != DreamLaw.None) { Whole(f.T("ui.dream.law." + l.ToString().ToLowerInvariant())); Whole(f.T("ui.dream.law." + l.ToString().ToLowerInvariant() + ".text")); }
        foreach (string who in SleeperKeys) for (int i = 1; i <= 5; i++) Whole(f.T("ui.dream." + who + "." + i)); for (int i = 0; i < 14; i++) Whole(f.T("ui.dream.nobody." + i));
        foreach (string who in Sleepers) { foreach (string k in new[] { "enter", "end", "do_free", "do_take", "free", "take" }) Whole(f.T("ui.dream." + who + "." + k)); foreach (string k in new[] { "dream_free", "dream_took", "dream_took_more" }) Whole(f.T("talk." + who + "." + k)); Whole(f.T("item." + d.Of(who).Item)); Whole(f.T("item." + d.Of(who).Item + ".story")); }
        foreach (string k in new[] { "told", "slept", "taken" }) { Whole(f.T("ui.dream.own." + k)); Whole(f.T("talk.pillowseller." + k)); Whole(f.T("talk.pillowseller.after_" + k)); } foreach (string k in new[] { "own", "settled", "again", "no_name", "whose" }) Whole(f.T("talk.pillowseller." + k)); foreach (string k in new[] { "lost.lamp", "lost.shards", "cleared", "cleared_knot", "lamp_out", "found_real", "found_false", "untied", "woke.early", "woke.fallen", "woke.whole", "open.waves", "open.lamp", "open.shards", "open.falling", "open.knot_giant", "open.knot_crowd", "open.knot_threads", "rested.won", "rested.lost" }) Whole(f.T("ui.dream." + k)); Whole(f.T("place.Dream"));
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"lamp.burn\"", "\"id\": \"lamp.freeze\"", "a boon nobody knows"); Bad("\"law\": \"Echo\"", "\"law\": \"Hunger\"", "one law twice"); Bad("\"graceMs\": 500", "\"graceMs\": 505", "half a tick"); Bad("\"calmMs\": 1200", "\"calmMs\": 6000", "never flows"); Bad("\"trade\": \"porter\", \"law\"", "\"trade\": \"dragon\", \"law\"", "a dreamer nobody is");
    }
}
