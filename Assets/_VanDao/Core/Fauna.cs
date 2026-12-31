using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    /// <summary>Graze to Curious belong to those that eat grass, Stalk to Rest to those that eat them. Down is for good, until tomorrow.</summary>
    public enum FaunaMood { Graze, Walk, Flee, Curious, Stalk, Crouch, Pounce, Rest, Down }

    /// <summary>One sort of animal that lives in a land without anything being the matter with it.</summary>
    public sealed class FaunaDef
    {
        /// <summary>Kind is the companion that one of them could become when it is fed out of a hand, or null.</summary>
        public string Id, Kind;
        public readonly List<Place> Lands = new List<Place>();
        public int Packs, Size, Hp, Damage, Fears;
        public float Walk, Run, Shy;
        /// <summary>Air: over everything. Shore: never far from the water.</summary>
        public bool Air, Shore;
        public bool Fierce => Damage > 0;
    }

    /// <summary>The numbers of luck, and everything that lives out there on an ordinary day.</summary>
    public sealed class FaunaBook
    {
        public int CubPercent, GrownPercent, LuckPercent, LuckDays, EggPercent, SlowGrow, FeedsNeeded, StillMs, CrouchMs, PounceMs, RestMs, CalmMs, KeeperDays, KeeperCoins, KeeperDensity, KeeperDensityDays, Riddles, RiddlesAsked, SphinxDays, SphinxCoins;
        public Realm GrownRealm;
        public float OmenAt, PounceFar, PounceWide, StalkAt, Sight, Leash, LiveAt;
        public readonly List<FaunaDef> Kinds = new List<FaunaDef>();

        public static FaunaBook Parse(JsonObject o, CompanionsDef beasts)
        {
            var d = new FaunaBook();
            int N(string key, int least = 1, int most = 10000) => o.Int(key, least, most);
            int Ms(string key) { int ms = N(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(o.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            float F(string key, float most) => o.Float(key, 0.1f, most);
            d.CubPercent = N("cubPercent", 0, 100); d.GrownPercent = N("grownPercent", 0, 100); d.LuckPercent = N("luckPercent", 0, 100); d.LuckDays = N("luckDays"); d.EggPercent = N("eggPercent", 0, 100); d.SlowGrow = N("slowGrow", 1, 10); d.FeedsNeeded = N("feedsNeeded", 1, 10);
            if (d.CubPercent + d.LuckPercent + d.GrownPercent > 100) throw new DataException(o.Where + ".luckPercent: more than every day");
            d.GrownRealm = (Realm)N("grownRealm", 0, 3);
            d.StillMs = Ms("stillMs"); d.CrouchMs = Ms("crouchMs"); d.PounceMs = Ms("pounceMs"); d.RestMs = Ms("restMs"); d.CalmMs = Ms("calmMs"); if (d.CrouchMs < 300) throw new DataException(o.Where + ".crouchMs: nobody could be that quick");
            d.KeeperDays = N("keeperDays"); d.KeeperCoins = N("keeperCoins", 0); d.KeeperDensity = N("keeperDensity"); d.KeeperDensityDays = N("keeperDensityDays");
            d.Riddles = N("riddles", 4, 200); d.RiddlesAsked = N("riddlesAsked", 1, 4); d.SphinxDays = N("sphinxDays"); d.SphinxCoins = N("sphinxCoins", 0);
            d.OmenAt = F("omenAt", 60); d.PounceFar = F("pounceFar", 10); d.PounceWide = F("pounceWide", 2); d.StalkAt = F("stalkAt", 8); d.Sight = F("sight", 14); d.Leash = F("leash", 40); d.LiveAt = F("liveAt", 60);
            if (d.StalkAt >= d.Sight || d.Sight >= d.Leash) throw new DataException(o.Where + ".leash: it would give up before it began");
            foreach (object raw in o.List("kinds"))
            {
                var p = new JsonObject(raw, o.Where + ".kinds[" + d.Kinds.Count + "]");
                var k = new FaunaDef { Id = p.String("id"), Packs = p.Int("packs", 1, 6), Size = p.Int("size", 1, 8), Walk = p.Float("walk", 0.1f, 6), Run = p.Float("run", 0.1f, 14), Shy = p.Float("shy", 0, 12) };
                if (d.Kinds.Exists(x => x.Id == k.Id)) throw new DataException(p.Where + ".id: twice: " + k.Id);
                foreach (object l in p.List("lands")) k.Lands.Add(l is string s && Enum.TryParse(s, out Place at) && at.ToString() == s && at >= Place.Plain && at != Place.Nether ? at : throw new DataException(p.Where + ".lands: nothing grazes in " + l));
                if (p.Has("kind")) { k.Kind = p.String("kind"); if (beasts.Of(k.Kind)?.Bond != BondKind.Pet) throw new DataException(p.Where + ".kind: that one does not come for food"); }
                if (p.Has("damage")) { k.Damage = p.Int("damage", 1, 1000); k.Hp = p.Int("hp", 1, 10000); k.Fears = p.Int("fears", 0, 4); }
                if (p.Has("air")) k.Air = p.Bool("air");
                if (p.Has("shore")) k.Shore = p.Bool("shore");
                if (k.Shore && k.Lands.Exists(l => l != Place.Coast)) throw new DataException(p.Where + ".shore: there is none");
                if (!k.Air && k.Lands.Contains(Place.Sky)) throw new DataException(p.Where + ".air: it would fall");
                p.Done();
                d.Kinds.Add(k);
            }
            foreach (CompanionDef c in beasts.Kinds) if (c.Bond == BondKind.Pet && !d.Kinds.Exists(k => k.Kind == c.Id)) throw new DataException(o.Where + ".kinds: nobody could ever meet " + c.Id);
            o.Done();
            return d;
        }
    }

    public sealed class Critter
    {
        public FaunaDef Def;
        public Vec2 Position, Home, Facing = new Vec2(1, 0), Goal, From;
        public FaunaMood Mood;
        public long FromMs;
        public int Pack, SpanMs, Hp, Step, Fed;
        public bool Moving;
        internal long HurtUntilMs, CalmUntilMs;
        internal bool Bitten;
        internal Critter Prey;
    }

    /// <summary>What has no story: herds, small things that can be fed, and packs that would rather not go hungry. Drawn anew each day, never saved.</summary>
    public sealed partial class World
    {
        public readonly List<Critter> Critters = new List<Critter>();
        public FaunaBook Fauna => Beasts?.Fauna;
        (Place land, int day, PlainMap map) faunaOf = (Place.Landing, -1, null);
        int stillMs;
        bool mauled;

        /// <summary>The ground is quiet once everything that sleeps in this land has been driven out of it.</summary>
        bool PacksAbroad { get { for (int i = 0; i < LandMap.Lairs.Count; i++) if (!IsLairEmpty(i)) return true; return false; } }

        void TickFauna()
        {
            TickSphinx();
            if (Beasts == null || !InLand || AtNether) { if (Critters.Count > 0) Critters.Clear(); faunaOf = (Place.Landing, -1, null); return; }
            if (faunaOf.land != Place || faunaOf.day != Day || !ReferenceEquals(faunaOf.map, LandMap)) { faunaOf = (Place, Day, LandMap); Populate(); }
            stillMs = PlayerMoving || Action != PlayerAction.None || Riding || Astride != null || !PlayerAlive ? 0 : stillMs + TickMs;
            Critter hunter = Critters.Find(c => c.Mood == FaunaMood.Crouch || c.Mood == FaunaMood.Pounce);
            for (int i = Critters.Count - 1; i >= 0; i--)
            {
                Critter c = Critters[i];
                c.Moving = false;
                float far = Vec2.Distance(c.Position, PlayerPos);
                if (c.Mood == FaunaMood.Down) { if (TimeMs - c.FromMs > 1600) Critters.RemoveAt(i); continue; }
                if (far > Fauna.LiveAt) continue;
                if (c.Def.Fierce) TickFierce(c, far, ref hunter); else TickMeek(c, far);
            }
        }

        void Populate()
        {
            Critters.Clear();
            WildMap g = LandMap.Ground;
            Vec2 floor = Floor, hub = g.Points[Land.Def.Hub];
            var r = new StableRandom(Seed, "fauna", Land.Def.Key + "." + Day);
            int pack = 0;
            foreach (FaunaDef d in Fauna.Kinds)
            {
                if (!d.Lands.Contains(Place)) continue;
                if (d.Fierce && Place == Place.Plain && IsFriendOf(Place)) continue; // whoever has the big one's word
                for (int n = 0; n < d.Packs; n++, pack++)
                {
                    Vec2 home = hub;
                    for (int i = 0; i < 60; i++)
                    {
                        var at = new Vec2(3 + r.Cm(floor.X - 6), 3 + r.Cm(floor.Y - 6));
                        if (!d.Air && (g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 1) || LandMap.Tide != null && (d.Shore ? LandMap.Tide.HeightAt(at) > 1.1f : LandMap.Tide.HeightAt(at) < 1))) continue;
                        if (d.Fierce && (Vec2.Distance(at, hub) < 14 || LandMap.FromRoad(at) < 3)) continue;
                        bool near = false;
                        foreach (Vec2 p in g.Gates.Values) near |= Vec2.Distance(p, at) < (d.Fierce ? 14 : 4);
                        if (near) continue;
                        home = at;
                        break;
                    }
                    if (d.Fierce && home.Equals(hub)) continue;
                    int size = 1 + r.Next(d.Size);
                    if (d.Size > 2) size = Math.Max(2, size);
                    for (int i = 0; i < size; i++)
                    {
                        Vec2 at = home + new Vec2(r.Cm(3) - 1.5f, r.Cm(2.4f) - 1.2f);
                        if (!d.Air) at = Resolve(at, 0.25f);
                        Critters.Add(new Critter { Def = d, Position = at, Home = home, Goal = at, Pack = pack, Hp = d.Hp, FromMs = TimeMs, SpanMs = 400 + r.Next(300) * TickMs, Facing = new Vec2(r.Next(2) == 0 ? 1 : -1, 0) });
                    }
                }
            }
        }

        void SetMood(Critter c, FaunaMood m, int span = 0) { c.Mood = m; c.FromMs = TimeMs; c.SpanMs = span; }
        StableRandom Whim(Critter c) => new StableRandom(Seed, "whim", Day.ToString(CultureInfo.InvariantCulture) + "." + Critters.IndexOf(c) + "." + c.Step++);

        bool Go(Critter c, Vec2 goal, float speed)
        {
            Vec2 to = goal - c.Position;
            if (to.Length < 0.12f) return true;
            c.Facing = to.NormalizedOr(c.Facing);
            Vec2 next = c.Position + c.Facing * Math.Min(to.Length, speed * Dt);
            if (!c.Def.Air) next = Resolve(next, 0.25f);
            c.Moving = true;
            bool stuck = Vec2.Distance(next, c.Position) < speed * Dt * 0.25f;
            c.Position = next;
            return stuck;
        }

        void TickMeek(Critter c, float far)
        {
            FaunaDef d = c.Def;
            long since = TimeMs - c.FromMs;
            bool loud = PlayerMoving && !Riding && Astride == null || Action != PlayerAction.None && Action != PlayerAction.TendLamp;
            if (c.Mood != FaunaMood.Flee && far < d.Shy * (Action == PlayerAction.Dash ? 1.5f : 1) && loud && PlayerAlive && c.Fed == 0) { Spook(c, PlayerPos); return; }
            switch (c.Mood)
            {
                case FaunaMood.Flee:
                    if (Go(c, c.Goal, d.Run)) { if (since > 700 || c.Moving == false) SetMood(c, FaunaMood.Graze, 1500); else c.Goal = c.Position + Turned(c.Goal - c.Position, 1.3f).NormalizedOr(c.Facing) * 3; }
                    else if (since > 2600) SetMood(c, FaunaMood.Graze, 1500);
                    return;
                case FaunaMood.Curious:
                    if (stillMs == 0 && far > 2.2f || far > Fauna.Sight) { SetMood(c, FaunaMood.Graze, 800); return; }
                    if (far > 0.95f) Go(c, PlayerPos + (c.Position - PlayerPos).NormalizedOr(c.Facing) * 0.85f, d.Walk * 1.2f); else c.Facing = (PlayerPos - c.Position).NormalizedOr(c.Facing);
                    return;
                case FaunaMood.Walk:
                    if (Go(c, c.Goal, d.Walk) || since > 6000) SetMood(c, FaunaMood.Graze, 900 + Whim(c).Next(320) * TickMs);
                    break;
                default:
                    if (since < c.SpanMs) break;
                    StableRandom r = Whim(c);
                    float wide = d.Air ? 9 : 4;
                    Vec2 to = c.Home + new Vec2(r.Cm(2 * wide) - wide, r.Cm(1.4f * wide) - 0.7f * wide);
                    if (!d.Air && (IsSunk(to) || Columns.Exists(x => Vec2.Distance(x.Position, to) < x.Radius + 0.3f))) { SetMood(c, FaunaMood.Graze, 400); break; }
                    c.Goal = new Vec2(Math.Max(1, Math.Min(Floor.X - 1, to.X)), Math.Max(1, Math.Min(Floor.Y - 1, to.Y)));
                    SetMood(c, FaunaMood.Walk);
                    break;
            }
            // Whoever sits still long enough stops being a person and becomes part of the place.
            if (Tameable(c) && stillMs >= Fauna.StillMs && far < 6.5f && !Critters.Exists(o => o != c && o.Mood == FaunaMood.Curious) && LineClear(c.Position, PlayerPos)) { SetMood(c, FaunaMood.Curious); Emit(EventKind.CritterCurious, c.Position, 0, c.Def.Kind); }
        }

        void Spook(Critter c, Vec2 from)
        {
            foreach (Critter o in Critters)
            {
                if (o.Pack != c.Pack || o.Def.Fierce || o.Mood == FaunaMood.Flee || o != c && Vec2.Distance(o.Position, c.Position) > 5) continue;
                Vec2 away = (o.Position - from).NormalizedOr(o.Facing);
                o.Goal = o.Position + away * 7;
                o.Goal = new Vec2(Math.Max(1, Math.Min(Floor.X - 1, o.Goal.X)), Math.Max(1, Math.Min(Floor.Y - 1, o.Goal.Y)));
                SetMood(o, FaunaMood.Flee);
            }
            Emit(EventKind.CritterFled, c.Position, 0, c.Def.Id);
        }

        // ---- fed out of a hand ----

        bool Tameable(Critter c) => c.Def.Kind != null && CompanionOf(c.Def.Kind) == null && IsSafePoint && !Hunted;
        Critter AtHand => Critters.Find(c => c.Mood == FaunaMood.Curious && Tameable(c) && Vec2.Distance(c.Position, PlayerPos) < 1.5f);
        void ReachForCritters(Action<string, Vec2> reach) { if (Beasts != null && AtHand is Critter c) reach("critter." + c.Def.Kind, c.Position); }
        public Item MorselFor(string kind) => Goods == null ? null : Bag.Find(i => i.Def.Id == Beasts.Of(kind).Food) ?? Ration;
        /// <summary>null: nothing to give. "fed": it eats and thinks about it. "joined": it has decided.</summary>
        public string FeedCritter()
        {
            Critter c = AtHand;
            Item i = c == null ? null : MorselFor(c.Def.Kind);
            if (i == null) return null;
            bool best = i.Def.Id == Beasts.Of(c.Def.Kind).Food;
            Lose(i);
            c.Fed += best ? Fauna.FeedsNeeded : 1;
            if (c.Fed < Fauna.FeedsNeeded) { Emit(EventKind.TameStep, c.Position, 1, c.Def.Kind); return "fed"; }
            Critters.Remove(c);
            Join(Beasts.Of(c.Def.Kind), 0, c.Position, c.Facing);
            return "joined";
        }

        // ---- teeth ----

        bool PreyIsPlayer => Tread == null && Reading == null && !CreditorOn && Road == null && PlayerAlive && !Riding && !SoulOut && !InTrial && !Chased && !RaidOn && !NightOn && !Leading && Lesson == null && KinStorm == null && Trance == null && Batch == null && !OnWild && !(Wild != null && Wild.Engaged) && PacksAbroad;

        void TickFierce(Critter c, float far, ref Critter hunter)
        {
            FaunaDef d = c.Def;
            FaunaBook f = Fauna;
            long since = TimeMs - c.FromMs;
            bool dares = PreyIsPlayer && (int)Realm < d.Fears && TimeMs >= c.CalmUntilMs && Vec2.Distance(PlayerPos, c.Home) < f.Leash;
            switch (c.Mood)
            {
                case FaunaMood.Crouch:
                    if (!PreyIsPlayer) { SetMood(c, FaunaMood.Graze, 1000); return; }
                    if (since < f.CrouchMs) { if (since < f.CrouchMs / 2) c.Facing = (PlayerPos - c.Position).NormalizedOr(c.Facing); return; }
                    c.From = c.Position; c.Bitten = false;
                    SetMood(c, FaunaMood.Pounce);
                    return;
                case FaunaMood.Pounce:
                    c.Moving = true;
                    c.Position = Resolve(c.Position + c.Facing * (f.PounceFar * TickMs / f.PounceMs), 0.3f);
                    if (!c.Bitten && Vec2.Distance(c.Position, PlayerPos) < f.PounceWide && PreyIsPlayer)
                    {
                        c.Bitten = true;
                        if (PlayerInvulnerable) Evaded();
                        else { mauled = true; DamagePlayer(d.Damage, "fauna." + d.Id); mauled = false; if (!InLand || !PlayerAlive) return; }
                    }
                    if (since >= f.PounceMs) SetMood(c, FaunaMood.Rest);
                    return;
                case FaunaMood.Rest:
                    if (since >= f.RestMs) SetMood(c, FaunaMood.Stalk);
                    return;
                case FaunaMood.Flee:
                    if (Go(c, c.Goal, d.Run) || since > 3000) SetMood(c, FaunaMood.Graze, 1500);
                    return;
                case FaunaMood.Stalk:
                    if (!dares || far > f.Sight * 1.5f) { c.CalmUntilMs = TimeMs + f.CalmMs; c.Goal = c.Home; SetMood(c, FaunaMood.Walk); return; }
                    // They go round, and one at a time.
                    Vec2 off = c.Position - PlayerPos;
                    double turn = Math.Atan2(off.Y, off.X) + (c.Pack % 2 == 0 ? 0.5 : -0.5);
                    Go(c, PlayerPos + new Vec2((float)Math.Cos(turn), (float)Math.Sin(turn)) * f.StalkAt, far > f.StalkAt * 1.6f ? d.Run : d.Walk * 2);
                    if (hunter == null && since > 900 && far < f.PounceFar * 0.95f && LineClear(c.Position, PlayerPos)) { hunter = c; c.Facing = off.NormalizedOr(c.Facing) * -1; SetMood(c, FaunaMood.Crouch); Emit(EventKind.CritterCrouches, c.Position, f.CrouchMs, d.Id); }
                    return;
            }
            if (PreyIsPlayer && (int)Realm >= d.Fears && far < f.Sight * 0.8f) { Vec2 away = (c.Position - PlayerPos).NormalizedOr(c.Facing); c.Goal = c.Position + away * 7; SetMood(c, FaunaMood.Flee); return; } // it smells what the player has become
            if (dares && far < f.Sight && LineClear(c.Position, PlayerPos))
            {
                foreach (Critter o in Critters) if (o.Pack == c.Pack && o.Mood < FaunaMood.Stalk) SetMood(o, FaunaMood.Stalk);
                Emit(EventKind.CritterHowls, c.Position, 0, d.Id);
                return;
            }
            if (c.Mood == FaunaMood.Walk)
            {
                if (c.Prey != null)
                {
                    c.Goal = c.Prey.Position;
                    if (since > 4500 || Vec2.Distance(c.Goal, c.Home) > f.Leash) c.Prey = null; // they are quicker, most days
                    else if (Vec2.Distance(c.Goal, c.Position) < 3.4f && c.Prey.Mood != FaunaMood.Flee) Spook(c.Prey, c.Position);
                }
                if (Go(c, c.Goal, c.Prey != null ? d.Run * 0.8f : d.Walk) || since > 7000) { c.Prey = null; SetMood(c, FaunaMood.Graze, 2000 + Whim(c).Next(500) * TickMs); }
                return;
            }
            if (since < c.SpanMs) return;
            StableRandom r = Whim(c);
            c.Prey = r.Next(3) == 0 ? Critters.Find(o => !o.Def.Fierce && !o.Def.Air && Vec2.Distance(o.Position, c.Position) < 11) : null;
            c.Goal = c.Prey?.Position ?? c.Home + new Vec2(r.Cm(12) - 6, r.Cm(8) - 4);
            SetMood(c, FaunaMood.Walk);
        }

        /// <summary>A blade through whatever stands there. Those that eat grass only run.</summary>
        void StrikeFauna(Func<Vec2, bool> reaches)
        {
            for (int i = Critters.Count - 1; i >= 0; i--)
            {
                Critter c = Critters[i];
                if (c.Mood == FaunaMood.Down || TimeMs < c.HurtUntilMs || c.Def.Air || !reaches(c.Position)) continue;
                c.HurtUntilMs = TimeMs + 260;
                if (!c.Def.Fierce) { c.Fed = 0; Spook(c, PlayerPos); continue; }
                int cut = CutPower();
                c.Hp -= cut;
                Emit(EventKind.CritterHit, c.Position, cut, c.Def.Id);
                if (c.Hp > 0) { c.CalmUntilMs = 0; if (c.Mood != FaunaMood.Pounce) SetMood(c, FaunaMood.Rest); foreach (Critter o in Critters) if (o.Pack == c.Pack && o.Mood < FaunaMood.Stalk) SetMood(o, FaunaMood.Stalk); continue; }
                SetMood(c, FaunaMood.Down);
                Emit(EventKind.CritterDown, c.Position, 0, c.Def.Id);
                BeastFeeds();
                if (Goods != null && Whim(c).Next(2) == 0) Gain("heal.meat", "found", null);
                if (Critters.FindAll(o => o.Pack == c.Pack && o.Mood != FaunaMood.Down).Count == 1) { Critter last = Critters.Find(o => o.Pack == c.Pack && o.Mood != FaunaMood.Down); last.CalmUntilMs = TimeMs + 60000; last.Goal = last.Position + (last.Position - PlayerPos).NormalizedOr(last.Facing) * 8; SetMood(last, FaunaMood.Flee); } // nobody is a pack alone
            }
        }

        // ---- the ones people tell of ----

        (Place land, int day, string id, bool grown, Vec2 at) rare = (Place.Landing, -1, null, false, Vec2.Zero);
        int rareToldDay = -1, omenDay = -1, lowDay = -1;

        /// <summary>How likely it is today that one of them is a cub, in percent. Whoever took what a keeper kept has some of its luck.</summary>
        public int CubChance(Place land) => Fauna.CubPercent + (KeeperIn(land) is GreatState k && k.Phase == GreatPhase.Slain && Day - k.Day <= Fauna.LuckDays ? Fauna.LuckPercent : 0);
        /// <summary>Who of them is in this land today, or null, which is what it is nearly every day.</summary>
        public CompanionDef RareToday
        {
            get
            {
                if (Beasts == null || !InLand) return null;
                if (rare.land != Place || rare.day != Day)
                {
                    rare = (Place, Day, null, false, Vec2.Zero);
                    if (RareOn(Place, Day, out bool big) is CompanionDef who) rare = (Place, Day, who.Id, big, RareSpot(who, Place + "." + Day));
                }
                return rare.id == null || CompanionOf(rare.id) != null || IsShy(rare.id) ? null : Beasts.Of(rare.id);
            }
        }
        /// <summary>Who will be there on that day, as things stand. What the sphinx has said is so.</summary>
        CompanionDef RareOn(Place land, int day, out bool big)
        {
            big = false;
            if (ToldOf(land, day) is CompanionDef told && CompanionOf(told.Id) == null) return told;
            string key = land + "." + day;
            int luck = Fate("rare." + key, 100), cub = CubChance(land);
            if (luck >= cub + Fauna.GrownPercent) return null;
            List<CompanionDef> of = Beasts.Kinds.FindAll(k => k.Rare && k.Land == land && CompanionOf(k.Id) == null);
            if (of.Count == 0) return null;
            big = luck >= cub;
            return OneOf(of, "rarekind." + key);
        }
        /// <summary>First which line, then which of it: seven colours of fox do not make a fox seven times as likely.</summary>
        CompanionDef OneOf(List<CompanionDef> of, string key)
        {
            var lines = new List<CompanionDef>();
            foreach (CompanionDef k in of) if (!lines.Contains(k.Line)) lines.Add(k.Line);
            CompanionDef line = lines[Fate(key, lines.Count)];
            List<CompanionDef> shapes = of.FindAll(k => k.Line == line);
            return shapes[Fate(key + ".shape", shapes.Count)];
        }
        public bool RareIsGrown => rare.grown;
        /// <summary>Seen today, near enough to say what it is.</summary>
        public bool RareSeen => RareToday != null && rareToldDay == Day;
        public bool RareTooProud => RareToday != null && rare.grown && Realm < Fauna.GrownRealm;

        Vec2 RareSpot(CompanionDef k, string key) => OpenSpot(Place, "rare", key, k.Bond == BondKind.Swim, 3);

        /// <summary>An open place that is not near anything else, drawn apart from everything, so nothing in an older world moves.</summary>
        Vec2 OpenSpot(Place land, string matter, string key, bool swims, float room)
        {
            PlainMap m = MapOf(StateOf(land));
            WildMap g = m.Ground;
            LandDef def = StateOf(land).Def;
            var floor = new Vec2(def.Width, def.Height);
            var r = new StableRandom(Seed, matter, key);
            for (int i = 0; ; i++)
            {
                float slack = (float)Math.Pow(0.99, Math.Max(0, i - 150)); // whatever is asked for, it ends
                var at = new Vec2(5 + r.Cm(floor.X - 10), 5 + r.Cm(floor.Y - 10));
                bool free = !m.Lairs.Exists(l => Vec2.Distance(l.at, at) < 9 * slack) && !def.Landmarks.Exists(l => Vec2.Distance(g.Points[l.Id], at) < l.Clear + (room + 2) * slack);
                foreach (Vec2 p in g.Gates.Values) free &= Vec2.Distance(p, at) >= 4 + (matter == "keeper" ? 14 : 6) * slack; // nobody arrives into its breath
                foreach (CompanionDef o in Beasts.Kinds) if (o.Land == land && !o.Roams && o.Bond != BondKind.Story) free &= Vec2.Distance(BeastSpot(land, o.Id), at) >= 8 * slack;
                if (matter != "keeper" && KeeperIn(land) != null) free &= Vec2.Distance(WardSpot(land), at) >= 14 * slack;
                if (land < Place.Sky && matter == "keeper") { foreach (Vec2 p in VeinOf(land).Eyes) free &= Vec2.Distance(p, at) >= 7 * slack; foreach (InsightPlace p in Insight.Places) if (p.Land == land) free &= Vec2.Distance(SpotOf(p), at) >= 6 * slack; if (GreatIn(land) != null) foreach (Vec2 p in GreatMapOf(land).Dens) free &= Vec2.Distance(p, at) >= 13 * slack; }
                if (land == Place.Plain && matter == "keeper") { free &= Vec2.Distance(CampAt, at) >= 8 * slack && Vec2.Distance(UpdraftAt, at) >= 7 * slack && Vec2.Distance(StairAt, at) >= 7 * slack && Vec2.Distance(FordAt, at) >= 7 * slack; foreach (string t in FeudDef.Trades) free &= Vec2.Distance(FeudCamp(t), at) >= 7 * slack; }
                if (free && land == Place.Plain && matter == "keeper" && Carting != null) foreach (List<Vec2> way in CartRoutes) for (int k = 1; k < way.Count && free; k++) free = Geometry.DistancePointSegment(at, way[k - 1], way[k]) >= 14 * slack; // the ox has never met it
                if (!free) continue;
                if (swims) { if (at.X < Beasts.Kin.SwimWide + 1 || at.Y < Beasts.Kin.SwimHigh + 1 || at.X > floor.X - Beasts.Kin.SwimWide - 1 || at.Y > floor.Y - Beasts.Kin.SwimHigh - 1 || m.Sky.Edge(at) < 2 * slack) continue; return at; }
                if (m.Tide != null && m.Tide.HeightAt(at) < 1 - (1 - slack) * 0.1f) continue;
                if (g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.5f + room * slack) || m.FromRoad(at) < 2.5f * slack || !g.AllReached(new List<Vec2> { at }, floor, Tuning.PlayerRadius)) continue;
                return at;
            }
        }

        /// <summary>Part of TickWildling. True when it will have nothing to do with the player.</summary>
        bool RareLooksDown(Wildling b, float far)
        {
            if (omenDay != Day && far < Fauna.OmenAt && !Hunted) { omenDay = Day; Emit(EventKind.RareOmen, b.Position, rare.grown ? 1 : 0, b.Def.Id); }
            if (far <= Beasts.FindAt && rareToldDay != Day && !FightsGreat) { rareToldDay = Day; Heard.Add("beast.met." + b.Def.Id); Emit(EventKind.BeastFound, b.Position, rare.grown ? 1 : 0, b.Def.Id); }
            if (!RareTooProud) return false;
            if (far < Beasts.FindAt) b.Facing = (PlayerPos - b.Position).NormalizedOr(b.Facing);
            if (far < 2.6f && lowDay != Day) { lowDay = Day; Emit(EventKind.RareProud, b.Position, 0, b.Def.Id); }
            return true;
        }

        // ---- the ones that keep something ----

        public GreatState KeeperIn(Place land) => Greats?.Keepers.Find(k => k.Land == land) is GreatDef d ? GreatOf(d.Id) : null;
        public GreatState KeeperHere => InLand ? KeeperIn(Place) : null;
        readonly Dictionary<Place, (PlainMap map, Vec2 at)> keeperSpots = new Dictionary<Place, (PlainMap, Vec2)>();
        public Vec2 WardSpot(Place land)
        {
            PlainMap m = MapOf(StateOf(land));
            if (keeperSpots.TryGetValue(land, out var known) && ReferenceEquals(known.map, m)) return known.at;
            Vec2 at = OpenSpot(land, "keeper", StateOf(land).Def.Key, false, 3.4f);
            keeperSpots[land] = (m, at);
            return at;
        }
        /// <summary>What it lies in front of. A step behind it, so nobody takes it without being seen.</summary>
        public Vec2 FortuneAt => WardSpot(Place) + new Vec2(0, 1.3f);
        void ReachForFortune(Action<string, Vec2> reach) { if (KeeperHere is GreatState k && k.Phase == GreatPhase.Down) reach("fortune", FortuneAt); }
        /// <summary>Returns the id of what was new in it, "egg." and the kind of whoever hatched, or null when it held only what such things always hold.</summary>
        public string TakeFortune()
        {
            GreatState k = KeeperHere;
            if (!Reaches("fortune") || k == null || k.Phase != GreatPhase.Down) return null;
            k.Phase = GreatPhase.Slain;
            k.Day = Day;
            Coins += Fauna.KeeperCoins;
            if (CanGrow && Progress < FullProgress) Practise(Fauna.KeeperDensity, Fauna.KeeperDensityDays, 100, "fight");
            QiMilli = MaxQi * 1000;
            PlayerHp = MaxHp;
            if (Heard.Add("keeper_won." + k.Def.Id)) { Gain(k.Def.PrizeId, "found", null); return k.Def.PrizeId; }
            List<CompanionDef> of = Beasts.Kinds.FindAll(x => x.Rare && CompanionOf(x.Id) == null && x.Land == (Place == Place.Nether ? Place.Plain : Place));
            if (of.Count == 0 || Fate("egg." + Place + "." + Day, 100) >= Fauna.EggPercent) return null;
            CompanionDef who = OneOf(of, "eggkind." + Place + "." + Day);
            Join(who, 0, FortuneAt, new Vec2(1, 0));
            return "egg." + who.Id;
        }

        /// <summary>For tests, previews and the automatic run.</summary>
        public void RehearseRare(string id, bool grown) { CompanionDef k = Beasts.Of(id); rare = (Place, Day, id, grown, RareSpot(k, "rehearsed")); rareToldDay = omenDay = lowDay = -1; ShyDays.Remove(id); }
        public void RehearseKeeper(float away) { for (int i = 0; i < LandMap.Lairs.Count; i++) LairDays[i] = Day; Vec2 den = WardSpot(Place); for (int k = 0; k < 16; k++) { Vec2 at = den + Turned(new Vec2(away, 0), k * 0.3927f); if (at.X < 1 || at.Y < 1 || at.X > Floor.X - 1 || at.Y > Floor.Y - 1 || !LineClear(at, den) || IsSunk(at)) continue; PlayerPos = Resolve(at, Tuning.PlayerRadius); return; } PlayerPos = Resolve(den + new Vec2(-away, 0), Tuning.PlayerRadius); }
    }

    /// <summary>Luck, keepers and small animals in words.</summary>
    public sealed partial class GameFlow
    {
        static bool IsFaunaThing(string thing) => thing == "fortune" || thing == "sphinx" || thing.StartsWith("critter.", StringComparison.Ordinal);
        string FaunaPrompt(string thing) => thing == "sphinx" ? T("ui.prompt.sphinx") : thing == "fortune" ? T("ui.prompt.fortune") : Fill(T(World.MorselFor(thing.Substring(8)) != null ? "ui.prompt.feed" : "ui.prompt.feed_none"), T("ui.beast.kind." + thing.Substring(8)), World.MorselFor(thing.Substring(8)) is Item m ? NameOf(m.Def) : "");

        void TouchFauna(string thing)
        {
            World w = World;
            if (thing == "sphinx") { AskSphinx(); return; }
            if (thing != "fortune")
            {
                string how = w.FeedCritter();
                if (how == "joined") WelcomeBeast(thing.Substring(8)); else Say(how == null ? "ui.pet.nothing" : "ui.pet.fed", 4);
                return;
            }
            string id = w.KeeperHere.Def.Id, got = w.TakeFortune();
            if (got != null && got.StartsWith("egg.", StringComparison.Ordinal)) { WelcomeBeast(got.Substring(4)); return; }
            Board("ui.fortune." + id, T("ui.fortune." + id + (got == null ? ".again" : ".first")) + "\n\n" + (got == null ? "" : Fill(T("ui.beast.gift"), NameOf(w.Goods.Find(got))) + "\n") + Fill(T("ui.fortune.luck"), w.Fauna.KeeperCoins, w.Fauna.LuckDays), new List<TalkOption>());
        }

        void SayFromFauna(GameEvent e)
        {
            World w = World;
            switch (e.Kind)
            {
                case EventKind.CritterCurious: Message = Fill(T("ui.pet.curious"), Capital(T("ui.beast.kind." + e.Tag))); MessageLeft = 5; break;
                case EventKind.CritterHowls: Say("ui.fauna.wakes." + e.Tag, 4); break;
                case EventKind.RareOmen: Message = Fill(T(e.Amount == 0 ? "ui.rare.omen_cub" : "ui.rare.omen"), T("ui.dir." + w.DirectionTo(e.Position))); MessageLeft = 9; break;
                case EventKind.SphinxWakes: Say("ui.sphinx.wakes", 8); break;
                case EventKind.RareProud: Say("ui.rare.proud", 9); break;
            }
        }

        /// <summary>For the map: what keeps something here, once it has been met, and whoever was seen today.</summary>
        public IEnumerable<(string name, Vec2 at, bool rare)> FaunaMarks()
        {
            World w = World;
            if (w.Beasts == null || !w.InLand) yield break;
            if (w.KeeperHere is GreatState k && k.Phase != GreatPhase.Slain && w.KnowsGreat(k.Def.Id)) yield return (T("ui.foe." + k.Def.Id), w.WardSpot(w.Place), false);
            if (w.SphinxHere && w.Heard.Contains(VanDao.Core.World.SphinxMet)) yield return (T("ui.sphinx.title"), w.SphinxAt, true);
            if (w.RareSeen) yield return (Capital(T("ui.beast.kind." + w.RareToday.Id)), w.BeastSpot(w.Place, w.RareToday.Id), true);
        }
    }
}
