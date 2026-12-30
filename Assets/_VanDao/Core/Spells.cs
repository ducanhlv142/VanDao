using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>What the five elements do to each other, and how a spell ripens. Numbers from the abilities file.</summary>
    public sealed class ElementRules
    {
        public int FeedMs, FedCostPercent, FedPowerPercent, WheelMs, OvercomePercent, FeedsPercent, Ripe;
        /// <summary>What each kind of foe is made of. Whoever is not listed is a person, and a person is all five, or what they are doing at the moment.</summary>
        public readonly Dictionary<string, Element> Natures = new Dictionary<string, Element>();

        public static ElementRules Parse(JsonObject o, FolkCatalog folk)
        {
            int Ticks(string key) { int ms = o.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(o.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            var d = new ElementRules { FeedMs = Ticks("feedMs"), WheelMs = Ticks("wheelMs"), FedCostPercent = o.Int("fedCostPercent", 0, 100), FedPowerPercent = o.Int("fedPowerPercent", 100, 500), OvercomePercent = o.Int("overcomePercent", 100, 500), FeedsPercent = o.Int("feedsPercent", 0, 100), Ripe = o.Int("ripe", 1, 1000) };
            JsonObject n = o.Object("natures");
            foreach (string id in n.Keys)
            {
                string word = n.String(id);
                if (!Enum.TryParse(word, out Element e) || e.ToString() != word) throw new DataException(n.Where + "." + id + ": unknown value " + word);
                if (folk.Wilds != null && folk.Wilds.Foe(id) == null && !folk.Wilds.Greats.All.Exists(g => g.Foe.Id == id)) throw new DataException(n.Where + ": no foe " + id);
                d.Natures[id] = e;
            }
            n.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>One thing a spell has put into the world. Which fields matter differs from spell to spell.</summary>
    public sealed class SpellWork
    {
        public Command Kind;
        /// <summary>From: where it began, or where a fallen pillar lies to.</summary>
        public Vec2 Position, Dir, From;
        public long BornMs, GoneMs, NextMs;
        public float Power = 1, Radius;
        /// <summary>Birds still circling, blows a bell still takes, reflections left.</summary>
        public int Left;
        /// <summary>A seed that has caught somebody, a sapling that was watered, a wave that has reached somebody.</summary>
        public bool Sprung;
        /// <summary>A bird on its way, a pillar on its side, a wave coming back.</summary>
        public bool Loose;
    }

    /// <summary>
    /// The spells of the five elements. Each leaves something behind that lives on its own: it grows, burns, stands, rings or runs.
    /// One element feeds the next, and one overcomes another. Nothing here runs until a spell is cast, so other fights stay the same to the tick.
    /// </summary>
    public sealed partial class World
    {
        public const Command FirstSpell = Command.Snare;
        const int SeedMs = 400, SpellBeatMs = 500, ToppledMs = 500, NoticeMoonMs = 500;
        const float WaveSpeed = 8, WaveLength = 0.5f, BirdSpeed = 9, FollowSpeed = 1.1f, PillarRadius = 0.5f, PillarLength = 3, PillarHalf = 0.8f, WeighedFoe = 0.45f, WeighedPlayer = 0.75f, BossPush = 0.25f, MoonRadius = 1.8f;

        public readonly List<SpellWork> Works = new List<SpellWork>();
        readonly int[] practice = new int[ArtCatalog.Ids.Length], branch = new int[ArtCatalog.Ids.Length];
        readonly bool[] practised = new bool[ArtCatalog.Ids.Length];
        int lastElement = -1, chain;
        long lastSpellMs, wheelUntilMs, foeNeedledUntilMs;

        public static bool IsSpell(Command c) => c >= FirstSpell;
        /// <summary>They come in pairs, in the order in which one feeds the next.</summary>
        public static Element ElementOf(Command c) => (Element)((c - FirstSpell) / 2);
        public ElementRules Elements => Arts?.Elements;

        // ---- one feeds the next ----

        /// <summary>All five in a row, and everything answers for a while.</summary>
        public bool WheelOn => TimeMs < wheelUntilMs;
        public int WheelLeftMs => (int)Math.Max(0, wheelUntilMs - TimeMs);
        /// <summary>How many in a row, each fed by the one before.</summary>
        public int Chain => lastElement >= 0 && TimeMs - lastSpellMs <= Elements.FeedMs ? chain : 0;
        /// <summary>The element that would be fed right now, or null.</summary>
        public Element? FedNext => Arts != null && lastElement >= 0 && TimeMs - lastSpellMs <= Elements.FeedMs ? (Element)((lastElement + 1) % 5) : (Element?)null;
        public bool IsFed(Command c) => IsSpell(c) && (WheelOn || FedNext == ElementOf(c));

        SpellWork Standing => Works.Find(s => s.Kind == Command.Pillar && !s.Loose);
        /// <summary>What it costs right now, in thousandths. Pushing over a pillar that stands costs nothing.</summary>
        int QiCost(ArtDef a) => !IsSpell(a.Command) ? a.Qi * 1000 : a.Command == Command.Pillar && Standing != null ? 0 : IsFed(a.Command) ? a.Qi * 10 * Elements.FedCostPercent : a.Qi * 1000;
        bool Rests(ArtDef a) => TimeMs < ArtReadyAt(a.Command) && !(a.Command == Command.Pillar && Standing != null);

        internal long LeftOf(ArtDef a) => Rests(a) ? ArtReadyAt(a.Command) - TimeMs : 0;
        internal bool LacksQi(ArtDef a) => QiMilli < QiCost(a);

        /// <summary>True when this one was fed by the last.</summary>
        bool Turn(Command c)
        {
            bool fed = IsFed(c);
            int e = (int)ElementOf(c);
            if (!WheelOn)
            {
                chain = fed ? chain + 1 : 1;
                if (chain >= 5)
                {
                    chain = 0;
                    wheelUntilMs = TimeMs + Elements.WheelMs;
                    for (Command s = FirstSpell; IsSpell(s) && (int)(s - ArtCatalog.First) < artReadyMs.Length; s++) artReadyMs[s - ArtCatalog.First] = TimeMs;
                    Emit(EventKind.WheelTurned, PlayerPos);
                }
                else if (fed) Emit(EventKind.SpellFed, PlayerPos, chain, ((Element)e).ToString().ToLowerInvariant());
            }
            lastElement = e;
            lastSpellMs = TimeMs;
            return fed;
        }

        // ---- one overcomes another ----

        /// <summary>What stands against the player is made of, or null for a person.</summary>
        public Element? FoeNature => FoeArt != null ? FoeArt.Element : Arts != null && ShadeHere && Foe.Id != null && Elements.Natures.TryGetValue(Foe.Id, out Element e) ? e : (Element?)null;
        /// <summary>1 when the spell overcomes it, -1 when it is fed by it, 0 otherwise.</summary>
        public int Against(Command c) => !IsSpell(c) || !(FoeNature is Element n) ? 0 : ((int)ElementOf(c) + 2) % 5 == (int)n ? 1 : ((int)ElementOf(c) + 1) % 5 == (int)n ? -1 : 0;

        bool SpellStrike(Command c, float amount)
        {
            if (!EnemyAt(out Vec2 at) || GreatUnder) return false;
            int how = Against(c);
            amount *= how > 0 ? Elements.OvercomePercent / 100f : how < 0 ? Elements.FeedsPercent / 100f : 1;
            if (how != 0) Emit(EventKind.ElementMet, at, how, ElementOf(c).ToString().ToLowerInvariant());
            Practised(c);
            return StrikeFoe(Math.Max(1, (int)(amount + 0.5f)), ArtOf(c));
        }
        static string ArtOf(Command c) { string id = ArtCatalog.Ids[c - ArtCatalog.First]; return "art." + id.Substring(id.IndexOf('.') + 1); }

        bool FoeWithin(Vec2 at, float radius, out Vec2 foe) => EnemyAt(out foe) && !GreatUnder && Vec2.Distance(foe, at) <= radius + FoeGirth;
        bool BigFoe => FightsWarden || FightsGreat;

        // ---- a spell ripens ----

        public int PracticeOf(Command c) => practice[c - ArtCatalog.First];
        /// <summary>0 before it has grown its own way.</summary>
        public int BranchOf(Command c) => branch[c - ArtCatalog.First];
        public bool IsRipe(Command c) => IsSpell(c) && KnowsArt(c) && PracticeOf(c) >= Elements.Ripe;
        internal void RestoreSpell(Command c, int n, int way) { practice[c - ArtCatalog.First] = n; branch[c - ArtCatalog.First] = way; }

        /// <summary>Once for each cast that did something, and only when it was meant.</summary>
        void Practised(Command c)
        {
            int i = c - ArtCatalog.First;
            bool meant = Hunted && !Sparring || RaidOn || ArrayOn || NightOn || AtLanding && DuelistAlive && !ShadeHere && Duelist != DuelistState.Peace;
            if (practised[i] || !meant || practice[i] >= Elements.Ripe) return;
            practised[i] = true;
            if (++practice[i] == Elements.Ripe) Emit(EventKind.SpellRipe, PlayerPos, 0, ArtCatalog.Ids[i]);
        }

        // ---- leaving the hand ----

        Vec2 AimWay => (aimAt - PlayerPos).NormalizedOr(PlayerFacing);

        SpellWork Put(ArtDef a, Vec2 at, bool fed, int lastMs)
        {
            var s = new SpellWork { Kind = a.Command, Position = at, From = PlayerPos, Dir = AimWay, BornMs = TimeMs, GoneMs = TimeMs + lastMs, NextMs = TimeMs + SpellBeatMs, Power = fed ? Elements.FedPowerPercent / 100f : 1, Radius = a.Radius };
            Works.Add(s);
            return s;
        }

        Vec2 CastSpell(ArtDef a)
        {
            Command c = a.Command;
            if (c == Command.Pillar && Standing is SpellWork up) return Topple(a, up);
            Pay(a);
            Cool(a);
            bool fed = Turn(c);
            int way = BranchOf(c);
            practised[c - ArtCatalog.First] = false;
            Vec2 at = a.Range > 0 ? CastPoint(a.Range) : PlayerPos;
            SpellWork s;
            switch (c)
            {
                case Command.Snare:
                    Works.RemoveAll(x => x.Kind == c && !x.Sprung);
                    Put(a, at, fed, a.LastMs);
                    if (way == 2) Put(a, PlayerPos + (at - PlayerPos) * 0.45f, fed, a.LastMs);
                    break;
                case Command.Sapling:
                    Works.RemoveAll(x => x.Kind == c);
                    s = Put(a, at, fed, way == 2 ? a.LastMs / 2 : a.LastMs);
                    s.NextMs = TimeMs + 1000;
                    if (way == 2) Mend((int)(3.5f * a.Gain * s.Power), s);
                    break;
                case Command.Lotus:
                    Works.RemoveAll(x => x.Kind == c);
                    s = Put(a, at, fed, a.LastMs);
                    if (way == 1) s.Radius *= 1.35f;
                    break;
                case Command.Crows:
                    Works.RemoveAll(x => x.Kind == c && !x.Loose);
                    Put(a, PlayerPos, fed, a.LastMs).Left = way == 1 ? a.Gain + 2 : a.Gain;
                    break;
                case Command.Pillar:
                    if (Vec2.Distance(at, PlayerPos) < NearestIce) at = PlayerPos + AimWay * NearestIce;
                    s = Put(a, at, fed, a.LastMs);
                    columnsUnderIce = null; // the solid things are counted again
                    Emit(EventKind.PillarRose, at);
                    StrikeRunners(p => Vec2.Distance(p, at) <= a.Radius + 0.9f);
                    if (FoeWithin(at, a.Radius + 0.9f, out _) && SpellStrike(c, a.Damage * s.Power)) HoldFoe(way == 2 ? 2 * a.HoldMs : a.HoldMs);
                    break;
                case Command.Weight:
                    Works.RemoveAll(x => x.Kind == c);
                    s = Put(a, at, fed, a.LastMs);
                    if (way == 1) s.Radius *= 1.4f;
                    break;
                case Command.Needles: ThrowNeedles(a, fed, way); break;
                case Command.Bell:
                    Works.RemoveAll(x => x.Kind == c);
                    s = Put(a, PlayerPos, fed, a.LastMs);
                    s.Left = way == 1 ? 2 : 1;
                    if (way == 2) s.Radius *= 1.4f;
                    break;
                case Command.Tide:
                    at = PlayerPos;
                    s = Put(a, at, fed, (int)(a.Range / WaveSpeed * 1000) / TickMs * TickMs);
                    if (way == 1) { s.Power *= 1.4f; s.Radius *= 1.4f; }
                    s.Left = way == 2 ? 1 : 0;
                    break;
                default:
                    Works.RemoveAll(x => x.Kind == c);
                    s = Put(a, at, fed, a.LastMs);
                    s.Left = way == 1 ? 2 : 1;
                    if (EnemyAt(out Vec2 foe) && (BigFoe || !ShadeHere) && Vec2.Distance(foe, at) <= 5) HoldFoe(NoticeMoonMs); // it looks twice, and is not fooled
                    break;
            }
            return at;
        }

        /// <summary>How much is thrown depends on how near they are: a fan is thin at its end.</summary>
        void ThrowNeedles(ArtDef a, bool fed, int way)
        {
            float range = way == 2 ? a.Range * 1.6f : a.Range, arc = way == 2 ? a.Arc / 2 : a.Arc;
            int all = way == 1 ? a.Gain + 4 : a.Gain;
            bool Reach(Vec2 p) => Geometry.InArc(PlayerPos, PlayerFacing, range, arc, p) && LineClear(PlayerPos, p);
            StrikeRunners(Reach);
            StrikeImages(Reach);
            if (!EnemyAt(out Vec2 foe) || GreatUnder || !Geometry.InArc(PlayerPos, PlayerFacing, range + FoeGirth, arc, foe) || !LineClear(PlayerPos, foe)) return;
            float far = Math.Max(0, Math.Min(1, (Vec2.Distance(foe, PlayerPos) - FoeGirth - 1.2f) / (range - 1.2f)));
            int landed = Math.Max(1, (int)(all * (1 - 0.55f * far) + 0.5f));
            if (SpellStrike(a.Command, landed * a.Damage * (fed ? Elements.FedPowerPercent / 100f : 1))) foeNeedledUntilMs = TimeMs + a.HoldMs;
        }
        /// <summary>Lightning likes what sticks out of somebody.</summary>
        public bool FoeNeedled => TimeMs < foeNeedledUntilMs;

        Vec2 Topple(ArtDef a, SpellWork s)
        {
            s.Loose = true;
            s.Dir = (aimAt - s.Position).NormalizedOr(PlayerFacing);
            s.From = s.Position + s.Dir * PillarLength;
            s.BornMs = TimeMs;
            s.GoneMs = TimeMs + ToppledMs;
            columnsUnderIce = null;
            Emit(EventKind.PillarFell, s.From);
            bool Under(Vec2 p) => Geometry.DistancePointSegment(p, s.Position, s.From) <= PillarHalf;
            StrikeRunners(Under);
            if (EnemyAt(out Vec2 foe) && !GreatUnder && Geometry.DistancePointSegment(foe, s.Position, s.From) <= PillarHalf + FoeGirth && SpellStrike(a.Command, a.Gain * s.Power * (BranchOf(a.Command) == 1 ? 1.6f : 1))) HoldFoe(a.HoldMs);
            return s.Position;
        }

        void Mend(int amount, SpellWork s)
        {
            amount = Math.Min(MaxHp - PlayerHp, amount);
            if (amount > 0) { PlayerHp += amount; Practised(s.Kind); }
            Emit(EventKind.SaplingBreathed, s.Position, amount);
        }

        // ---- every tick ----

        void TickSpells()
        {
            for (int i = 0; i < Works.Count; i++)
            {
                SpellWork s = Works[i];
                if (s.GoneMs > TimeMs) TickWork(s, Arts[s.Kind]);
                if (Works.Count == 0) return; // it ended a trial, and that wipes the ground
            }
            if (Works.RemoveAll(s => s.GoneMs <= TimeMs) > 0) columnsUnderIce = null;
        }

        void TickWork(SpellWork s, ArtDef a)
        {
            int way = BranchOf(s.Kind);
            switch (s.Kind)
            {
                case Command.Snare:
                    if (s.Sprung)
                    {
                        if (Works.Exists(x => x.Kind == Command.Lotus && Vec2.Distance(x.Position, s.Position) <= x.Radius + s.Radius)) Burn(s, a);
                        break;
                    }
                    if (TimeMs - s.BornMs < SeedMs || !FoeWithin(s.Position, s.Radius, out Vec2 caught) || GreatHidden) break;
                    float hold = a.HoldMs * s.Power * (way == 1 ? 1.6f : 1) * (FoeWet || Strips.Exists(x => !x.Frozen && InStrip(x, s.Position)) ? 1.5f : 1);
                    if (FightsWarden) hold = Math.Min(hold, Pier.HoldMost);
                    if (FightsGreat) hold = Math.Min(hold, Greats.HoldMostMs);
                    int ms = (int)hold / TickMs * TickMs;
                    s.Sprung = true;
                    s.GoneMs = TimeMs + ms;
                    HoldFoe(Math.Min(ms, SpellBeatMs));
                    foeRootedUntilMs = Math.Max(foeRootedUntilMs, TimeMs + ms);
                    Emit(EventKind.SnareSprung, s.Position, ms);
                    SpellStrike(s.Kind, a.Damage * s.Power);
                    break;
                case Command.Sapling:
                    if (!s.Sprung && (DepthAt(s.Position) > 0.02f || Strips.Exists(x => !x.Frozen && InStrip(x, s.Position)))) s.Sprung = true;
                    if (TimeMs < s.NextMs) break;
                    s.NextMs += 1000;
                    if (!PlayerAlive || Vec2.Distance(s.Position, PlayerPos) > s.Radius) break;
                    if (way == 1) QiMilli = Math.Min(MaxQi * 1000, QiMilli + 2000);
                    Mend((int)(a.Gain * s.Power * (s.Sprung ? 2 : 1)), s);
                    break;
                case Command.Lotus:
                    if (DepthAt(s.Position) > 0.02f || Strips.Exists(x => !x.Frozen && Geometry.DistancePointSegment(s.Position, x.From, x.To) <= StripHalf + s.Radius * 0.5f)) { Quench(s, a); break; }
                    if (way == 2 && FoeWithin(s.Position, 4, out Vec2 prey)) s.Position += (prey - s.Position).NormalizedOr(Vec2.Zero) * Math.Min(Vec2.Distance(prey, s.Position), FollowSpeed * Dt);
                    if (TimeMs < s.NextMs) break;
                    s.NextMs += SpellBeatMs;
                    if (FoeWithin(s.Position, s.Radius, out _)) SpellStrike(s.Kind, a.Damage * s.Power);
                    if (Works.Contains(s) && PlayerAlive && !PlayerInvulnerable && Vec2.Distance(s.Position, PlayerPos) <= s.Radius * 0.85f) DamagePlayer(Math.Max(1, a.Damage / 2), "art.lotus"); // fire does not ask whose it is
                    break;
                case Command.Crows when s.Loose:
                    if (!EnemyAt(out Vec2 at)) { s.GoneMs = TimeMs; break; }
                    s.Dir = (at - s.Position).NormalizedOr(s.Dir);
                    s.Position += s.Dir * (BirdSpeed * Dt);
                    if (Vec2.Distance(s.Position, at) > 0.4f + FoeGirth) break;
                    s.GoneMs = TimeMs;
                    Emit(EventKind.BirdStruck, at);
                    if (Works.Find(x => x.Kind == Command.Snare && x.Sprung) is SpellWork vine) Burn(vine, Arts[Command.Snare]);
                    SpellStrike(s.Kind, a.Damage * s.Power);
                    break;
                case Command.Crows: case Command.Bell: s.Position = PlayerPos; break;
                case Command.Tide: TickWave(s, a); break;
            }
        }

        void Burn(SpellWork s, ArtDef a)
        {
            s.GoneMs = TimeMs;
            foeRootedUntilMs = Math.Min(foeRootedUntilMs, TimeMs + SpellBeatMs);
            Emit(EventKind.SnareBurned, s.Position);
            SpellStrike(Command.Lotus, a.Gain * s.Power);
        }

        void Quench(SpellWork s, ArtDef a)
        {
            s.GoneMs = TimeMs;
            Emit(EventKind.LotusQuenched, s.Position);
            if (FoeWithin(s.Position, s.Radius * 1.3f, out _) && SpellStrike(Command.Tide, a.Gain * s.Power)) HoldFoe(a.HoldMs);
        }

        void TickWave(SpellWork s, ArtDef a)
        {
            Vec2 step = s.Dir * (WaveSpeed * Dt), across = new Vec2(-s.Dir.Y, s.Dir.X);
            s.Position += step;
            bool Under(Vec2 p, float girth) { Vec2 d = p - s.Position; return Math.Abs(Vec2.Dot(d, across)) <= s.Radius + girth && Math.Abs(Vec2.Dot(d, s.Dir)) <= WaveLength + girth; }
            StrikeRunners(p => Under(p, 0));
            foreach (SpellWork x in Works)
                if (x.Kind == Command.Lotus && x.GoneMs > TimeMs && Under(x.Position, x.Radius * 0.6f)) { Quench(x, Arts[Command.Lotus]); break; }
                else if (x.Kind == Command.Sapling && Under(x.Position, 0.4f)) x.Sprung = true;
            if (Works.Contains(s) && EnemyAt(out Vec2 foe) && !GreatUnder && Under(foe, FoeGirth))
            {
                if (!s.Sprung) { s.Sprung = true; foeWetUntilMs = Math.Max(foeWetUntilMs, TimeMs + Arts[Command.Water].HoldMs); SpellStrike(s.Kind, a.Damage * s.Power); }
                if (EnemyAt(out foe))
                {
                    foe = Resolve(foe + step * (BigFoe ? BossPush : 0.85f), Tuning.DuelistRadius);
                    if (ShadeHere) ShadePos = foe; else DuelistPos = foe;
                }
            }
            if (s.GoneMs - TimeMs > TickMs || s.Left == 0) return;
            s.Left = 0;
            s.Loose = true;
            s.Sprung = false;
            s.Dir = s.Dir * -1;
            s.GoneMs += TimeMs - s.BornMs;
        }

        // ---- what others notice of it ----

        /// <summary>A bird goes after every cut.</summary>
        void LooseBirds()
        {
            SpellWork flock = Works.Find(s => s.Kind == Command.Crows && !s.Loose);
            if (flock == null || !EnemyAt(out Vec2 foe) || GreatUnder || Vec2.Distance(foe, PlayerPos) > Arts[Command.Crows].Range || !LineClear(PlayerPos, foe)) return;
            int n = BranchOf(Command.Crows) == 2 ? flock.Left : 1;
            for (int i = 0; i < n; i++)
            {
                double turn = (flock.Left * 2.1 + TimeMs / 400.0) % (2 * Math.PI);
                Works.Add(new SpellWork { Kind = Command.Crows, Loose = true, Position = PlayerPos + new Vec2((float)Math.Cos(turn), (float)Math.Sin(turn)) * 0.9f, Dir = AimWay, BornMs = TimeMs, GoneMs = TimeMs + 3000, Power = flock.Power });
                flock.Left--;
            }
            Emit(EventKind.BirdFlew, PlayerPos, flock.Left);
            if (flock.Left == 0) flock.GoneMs = TimeMs;
        }

        /// <summary>True when the bell took it. What falls from the sky or was one's own doing goes through.</summary>
        bool BellTakes(string cause)
        {
            SpellWork s = Works.Count == 0 ? null : Works.Find(x => x.Kind == Command.Bell && x.GoneMs > TimeMs);
            if (s == null || cause == "storm" || cause == "cloud" || cause == "warden.flood" || cause.StartsWith("art.", StringComparison.Ordinal)) return false;
            ArtDef a = Arts[Command.Bell];
            Emit(EventKind.BellRang, PlayerPos);
            if (--s.Left <= 0) s.GoneMs = TimeMs;
            Practised(s.Kind);
            StrikeRunners(p => Vec2.Distance(p, PlayerPos) <= s.Radius);
            if (FoeWithin(PlayerPos, s.Radius, out _) && SpellStrike(s.Kind, a.Gain * s.Power * (BranchOf(s.Kind) == 2 ? 2 : 1))) HoldFoe(a.HoldMs);
            return true;
        }

        SpellWork Pull(Vec2 at) => Works.Count == 0 ? null : Works.Find(s => s.Kind == Command.Weight && Vec2.Distance(s.Position, at) <= s.Radius);
        /// <summary>Whoever is pressed down breaks more easily.</summary>
        int Burdened(int amount, Vec2 at) => Pull(at) is SpellWork s ? amount + (int)(amount * (BranchOf(s.Kind) == 2 ? 2 : 1) * Arts[s.Kind].Gain * s.Power / 100) : amount;
        float SpellStride => Pull(PlayerPos) != null ? WeighedPlayer : 1;

        SpellWork Moon => Works.Count == 0 ? null : Works.Find(s => s.Kind == Command.Moon && s.GoneMs > TimeMs);
        /// <summary>What a common foe goes for: the reflection, while it can see it, else the player.</summary>
        Vec2 Lure(Vec2 eye) => Taunting ? AllyPos : Moon is SpellWork s && LineClear(eye, s.Position) ? s.Position : PlayerPos;

        void StrikeMoon(Func<Vec2, bool> reaches)
        {
            if (!(Moon is SpellWork s) || !reaches(s.Position)) return;
            ArtDef a = Arts[Command.Moon];
            if (--s.Left <= 0) s.GoneMs = TimeMs;
            Emit(EventKind.MoonBroke, s.Position, s.Left);
            Practised(s.Kind);
            if (!FoeWithin(s.Position, MoonRadius + 0.6f, out _)) return;
            foeWetUntilMs = Math.Max(foeWetUntilMs, TimeMs + Arts[Command.Water].HoldMs);
            if (SpellStrike(s.Kind, a.Gain * s.Power * (BranchOf(s.Kind) == 2 ? 2.2f : 1))) HoldFoe(a.HoldMs);
        }

        void ClearSpells()
        {
            if (Works.Count > 0) { Works.Clear(); columnsUnderIce = null; }
            lastElement = -1;
            chain = 0;
            wheelUntilMs = foeNeedledUntilMs = 0;
        }

        internal void MendShade() => ShadeHp = Foe.Hp;
        internal void RehearseSpellReady(Command c) => artReadyMs[c - ArtCatalog.First] = 0;
        /// <summary>For the tests and the start-up check.</summary>
        public void RehearseSpell(Command c, int way) { LearnArt(c); RestoreSpell(c, Elements.Ripe, way); artReadyMs[c - ArtCatalog.First] = 0; }
    }
}
