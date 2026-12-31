using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The realms that can be played. The rest of the long list is not in the game.</summary>
    public enum Realm { Qi, Foundation, Core, Soul, Spirit }
    /// <summary>How the first circuit of qi runs once there is a foundation to run it on.</summary>
    public enum Circuit { Edge, Shell }
    public enum Grade { None, Flawed, Sound, Perfect }
    public enum ShadePhase { None, Chase, Telegraph, Recover, Rush, Idle }

    /// <summary>Something that stands against the player, other than the man at the landing. Move says how it fights: cut, charge, burst or slam.</summary>
    public sealed class FoeDef
    {
        public string Id = "shade", Move = "cut";
        public int Hp, Damage, TelegraphMs, RecoverMs;
        public float Speed, Range, Arc, Sight, Rush;

        public static FoeDef Read(JsonObject f)
        {
            int Ticks(string key) { int ms = f.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(f.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            var x = new FoeDef
            {
                Id = f.String("id"), Move = f.String("move"), Hp = f.Int("hp", 1, 100000), Damage = f.Int("damage", 0, 100000), Speed = f.Float("speed", 0.1f, 15), Range = f.Float("range", 0.1f, 20), Arc = f.Float("arcDegrees", 1, 360),
                Sight = f.Float("sight", 0.5f, 20), Rush = f.Float("rush", 0, 20), TelegraphMs = Ticks("telegraphMs"), RecoverMs = Ticks("recoverMs")
            };
            if (Array.IndexOf(new[] { "cut", "charge", "burst", "slam" }, x.Move) < 0) throw new DataException(f.Where + ".move: unknown value " + x.Move);
            if (x.Move == "charge" && x.Rush < 1) throw new DataException(f.Where + ".rush: too slow to be a charge");
            return x;
        }
    }

    public sealed class RealmDef { public int HpBonus, QiBonus, YearsGiven, PracticePercent, GiftPercent; }

    /// <summary>What a storm throws at someone who breaks through.</summary>
    public sealed class TrialDef
    {
        public int Bolts, FirstGapMs, LastGapMs, Damage, ShadeAtBolt, PerfectHits, PerfectSparks, SoundSparks, SoulAtBolt;
        /// <summary>From this bolt on each one has a twin that shuts one side of the way out. 0: never.</summary>
        public int TwinsFrom;
    }

    public sealed class CultivationDef
    {
        public readonly RealmDef[] Realms = new RealmDef[5];
        public readonly TrialDef[] Trials = new TrialDef[4];
        public readonly Dictionary<Place, List<Vec2>> Currents = new Dictionary<Place, List<Vec2>>();
        public float CurrentRadius, SparkReach, BoltRadius, DrawnByWood, WaveRange, WaveSpeed, WaveRadius, ShellSpeed, ShellReach, BurstRadius;
        public int DrawPerSecond, DrawInCurrent, FlowInCurrent, WaveQi, WaveDamage, ShellPercent, MaxCharge, ChargeGuard, ChargeFadeMs, BurstDamage;
        public int MarkMs, LockMs, SparkMs, SparkTakeMs, SparkQi, ForcePercent, RescueHp, PillPercent, PillCoins, MendDays, GradeQi;
        public GatesDef Gates;
        public readonly FoeDef Shade = new FoeDef();

        public static CultivationDef Parse(JsonObject o, CombatTuning tuning)
        {
            var d = new CultivationDef();
            int Ticks(JsonObject p, string key) { int ms = p.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            List<JsonObject> All(string key, int count)
            {
                var list = new List<JsonObject>();
                foreach (object raw in o.List(key)) list.Add(new JsonObject(raw, o.Where + "." + key + "[" + list.Count + "]"));
                return list.Count == count ? list : throw new DataException(o.Where + "." + key + ": expected " + count);
            }
            int n = 0;
            foreach (JsonObject p in All("realms", 5))
            {
                d.Realms[n++] = new RealmDef { HpBonus = p.Int("hp", 0, 100000), QiBonus = p.Int("qi", 0, 100000), YearsGiven = p.Int("years", 0, 100000), PracticePercent = p.Int("practicePercent", 0, 1000), GiftPercent = p.Int("giftPercent", 0, 100) };
                p.Done();
            }
            n = 0;
            foreach (JsonObject p in All("trials", 4))
            {
                d.Trials[n++] = new TrialDef
                {
                    Bolts = p.Int("bolts", 1, 100), FirstGapMs = Ticks(p, "firstGapMs"), LastGapMs = Ticks(p, "lastGapMs"), Damage = p.Int("damage", 0, 100000), ShadeAtBolt = p.Int("shadeAtBolt", 0, 100),
                    PerfectHits = p.Int("perfectHits", 0, 100), PerfectSparks = p.Int("perfectSparks", 0, 100), SoundSparks = p.Int("soundSparks", 0, 100), SoulAtBolt = p.Int("soulAtBolt", 0, 100), TwinsFrom = p.Int("twinsFrom", 0, 100)
                };
                p.Done();
            }
            JsonObject c = o.Object("currents");
            foreach (var (key, place) in new[] { ("landing", Place.Landing), ("reeds", Place.Reeds), ("temple", Place.Temple) })
            {
                var spots = d.Currents[place] = new List<Vec2>();
                foreach (object raw in c.List(key)) { var p = new JsonObject(raw, c.Where + "." + key + "[" + spots.Count + "]"); spots.Add(new Vec2(p.Float("x", 0.3f, tuning.Width - 0.3f), p.Float("y", 0.3f, tuning.WaterEdgeY - 0.3f))); p.Done(); }
            }
            c.Done();

            JsonObject q = o.Object("breath");
            d.CurrentRadius = q.Float("currentRadius", 0.2f, 10); d.DrawPerSecond = q.Int("drawPerSecond", 0, 10000); d.DrawInCurrent = q.Int("drawInCurrent", 0, 10000); d.FlowInCurrent = q.Int("flowInCurrent", 0, 10000);
            q.Done();
            q = o.Object("circuit");
            d.WaveQi = q.Int("waveQi", 0, 1000); d.WaveDamage = q.Int("waveDamage", 0, 100000); d.WaveRange = q.Float("waveRange", 0.1f, 50); d.WaveSpeed = q.Float("waveSpeed", 1, 25); d.WaveRadius = q.Float("waveRadius", 0.05f, 5);
            d.ShellPercent = q.Int("shellPercent", 0, 100); d.ShellSpeed = q.Float("shellSpeed", 0.1f, 1); d.ShellReach = q.Float("shellReach", 0, 10);
            q.Done();
            q = o.Object("core");
            d.MaxCharge = q.Int("maxCharge", 1, 100); d.ChargeGuard = q.Int("guardCost", 1, d.MaxCharge); d.ChargeFadeMs = Ticks(q, "fadeMs"); d.BurstDamage = q.Int("burstDamage", 0, 100000); d.BurstRadius = q.Float("burstRadius", 0.1f, 20);
            q.Done();
            q = o.Object("storm");
            d.MarkMs = Ticks(q, "markMs"); d.LockMs = Ticks(q, "lockMs"); d.BoltRadius = q.Float("radius", 0.1f, 10); d.DrawnByWood = q.Float("woodReach", 0, 10);
            d.SparkMs = Ticks(q, "sparkMs"); d.SparkTakeMs = Ticks(q, "sparkTakeMs"); d.SparkReach = q.Float("sparkReach", 0.1f, 10); d.SparkQi = q.Int("sparkQi", 0, 1000);
            d.ForcePercent = q.Int("forcePercent", 1, 100); d.RescueHp = q.Int("rescueHp", 1, tuning.PlayerMaxHp); d.PillPercent = q.Int("pillPercent", 0, 100); d.PillCoins = q.Int("pillCoins", 0, 100000);
            d.MendDays = q.Int("mendDays", 1, 1000); d.GradeQi = q.Int("gradeQi", 0, 1000);
            if (d.LockMs > d.MarkMs) throw new DataException(q.Where + ".lockMs: longer than the warning");
            q.Done();
            q = o.Object("shade");
            d.Shade.Hp = q.Int("hp", 1, 100000); d.Shade.Damage = q.Int("damage", 0, 100000); d.Shade.Speed = q.Float("speed", 0.1f, 15); d.Shade.Range = q.Float("range", 0.1f, 20); d.Shade.Arc = q.Float("arcDegrees", 1, 360);
            d.Shade.TelegraphMs = Ticks(q, "telegraphMs"); d.Shade.RecoverMs = Ticks(q, "recoverMs");
            q.Done();
            d.Gates = GatesDef.Parse(o.Object("gates"));
            o.Done();
            return d;
        }
    }

    public sealed class Bolt { public Vec2 Position; public long StrikeMs; public bool Locked, OnWood; public BoltSize Size; }
    /// <summary>Great and Last fall only on whoever leaves the fourth realm, and only the ground can take them.</summary>
    public enum BoltSize { Plain, Great, Last }
    /// <summary>What a bolt leaves in the ground for a moment. Someone who holds still and draws can take it in.</summary>
    public sealed class Spark { public Vec2 Position; public long GoneMs; public int TakenMs; }
    public sealed class QiWave { public Vec2 Position, Direction; public float Travelled; }

    /// <summary>
    /// Five realms, five ways to handle qi: drawn in by standing still, run round the body, kept as a core that fills with the rhythm of a fight, and last a soul that walks by itself, see Soul.cs.
    /// Between them stands a storm that is dodged and used, never rolled for.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Null in a bare fight.</summary>
        public CultivationDef Way { get; private set; }
        public Realm Realm { get; internal set; }
        /// <summary>The last realm there is. Ask CanGrow, never the name of a realm.</summary>
        public const Realm Summit = Realm.Spirit;
        /// <summary>There is another realm above this one.</summary>
        public bool CanGrow => Realm < Summit;
        public readonly Grade[] Grades = new Grade[4];
        public Circuit Circuit { get; internal set; }
        public bool HasPill { get; internal set; }
        public int FailedTrials { get; internal set; }

        public bool HasCircuit => Way != null && Realm >= Realm.Foundation;
        public bool HasCore => Way != null && Realm >= Realm.Core;
        bool Shelled => HasCircuit && Circuit == Circuit.Shell;

        int GradeQi { get { int sum = 0; if (Way != null) foreach (Grade g in Grades) sum += g > Grade.Flawed ? (g - Grade.Flawed) * Way.GradeQi : 0; return sum; } }
        public int MaxHp => WithBurn(WithScar(Tuning.PlayerMaxHp + Fx(Effect.MaxHp) + (Way == null ? 0 : Way.Realms[(int)Realm].HpBonus + SeedHp) + DreamHp));
        public int MaxQi => Tuning.MaxQi + Fx(Effect.MaxQi) + (Way == null ? 0 : Way.Realms[(int)Realm].QiBonus + GradeQi + SeedQi) + RetreatQi;

        // ---- first realm: qi comes from outside ----

        public bool Drawing { get; private set; }
        /// <summary>Where the ground gives more than the air does.</summary>
        public List<Vec2> CurrentsHere => Way == null ? NoSpots : Place == Place.Cave ? Map(Place.Cave).Seats : AtPier ? Warden == WardenState.Freed ? pierSpring ??= new List<Vec2> { Pier.Stand } : NoSpots : InLand ? EyesBreathing() : Way.Currents.TryGetValue(Place, out List<Vec2> spots) ? spots : NoSpots;
        /// <summary>The eyes that give something now, as far as the player has seen them. A list of its own each time: whoever goes through one may ask again halfway.</summary>
        List<Vec2> EyesBreathing()
        {
            List<Vec2> breathing = null;
            if (Veins != null && OverVein) for (int i = 0; i < Veins.Eyes; i++) if (HasFound(Place, i) && StateOfEye(Place, i) == EyeState.Open) (breathing ??= new List<Vec2>()).Add(VeinOf(Place).Eyes[i]);
            return breathing ?? NoSpots;
        }
        List<Vec2> pierSpring;
        static readonly List<Vec2> NoSpots = new List<Vec2>();
        public bool InCurrent => CurrentsHere.Exists(s => Vec2.Distance(s, PlayerPos) <= Way.CurrentRadius);

        void TickBreath(bool wanted)
        {
            Drawing = wanted && !Riding && Batch == null && Rod == null && Way != null && Action == PlayerAction.None && (TimeMs >= HurtUntilMs || Heard.Contains(LampBreath));
            if (Way == null) return;
            int rate = Drawing ? (InCurrent ? Way.DrawInCurrent : Way.DrawPerSecond) + Fx(Effect.DrawQi) : HasCircuit && InCurrent ? Way.FlowInCurrent : 0;
            if (Drawing && Heard.Contains(LampBreath)) rate = rate * Pier.BreathPercent / 100;
            QiMilli = Math.Min(MaxQi * 1000, QiMilli + LessQi(rate * TickMs));
        }

        // ---- second realm: a circuit that never stops ----

        public readonly List<QiWave> Waves = new List<QiWave>();

        void TurnCircuit()
        {
            buffered = Command.None;
            if (!HasCircuit) return;
            Circuit = Circuit == Circuit.Edge ? Circuit.Shell : Circuit.Edge;
            Emit(EventKind.CircuitTurned, PlayerPos, 0, Circuit == Circuit.Edge ? "edge" : "shell");
        }

        void ThrowWave()
        {
            if (!HasCircuit || Circuit != Circuit.Edge || QiMilli < Way.WaveQi * 1000) return;
            QiMilli -= Way.WaveQi * 1000;
            Waves.Add(new QiWave { Position = PlayerPos, Direction = PlayerFacing });
            Emit(EventKind.WaveThrown, PlayerPos);
        }

        void TickWaves()
        {
            for (int i = Waves.Count - 1; i >= 0; i--)
            {
                QiWave v = Waves[i];
                float step = Way.WaveSpeed * Dt;
                v.Position += v.Direction * step;
                v.Travelled += step;
                TouchGuideLamp(v.Position, Way.WaveRadius);
                StrikeRunners(at => Vec2.Distance(v.Position, at) <= Way.WaveRadius + Tuning.DuelistRadius);
                bool spent = v.Travelled >= Way.WaveRange;
                foreach (Column c in Columns) if (Vec2.Distance(v.Position, c.Position) < c.Radius) spent = true;
                if (ShadeHere && !GreatUnder && Vec2.Distance(v.Position, ShadePos) <= Way.WaveRadius + Tuning.DuelistRadius + FoeGirth) { Waves.RemoveAt(i); DamageShade(Way.WaveDamage); if (Waves.Count == 0) return; continue; } // the last blow of a sparring clears every wave
                else if (AtLanding && DuelistAlive && Vec2.Distance(v.Position, DuelistPos) <= Way.WaveRadius + Tuning.DuelistRadius)
                {
                    if (!CatchesBlow(false, true)) DamageDuelist(Way.WaveDamage, "sword_qi");
                    spent = true;
                }
                if (!spent) continue;
                Waves.RemoveAt(i);
                TouchIce(v.Position, 0, true);
                if (i > Waves.Count) return; // the ice it broke ended a sparring
            }
        }

        // ---- third realm: a core that fills with the fight ----

        public int Charge { get; private set; }
        long chargeFadesMs;

        void GainCharge(int n)
        {
            if (!HasCore) return;
            Charge = Math.Min(Way.MaxCharge, Charge + n);
            chargeFadesMs = TimeMs + ChargeKeepsMs;
        }

        void TickCharge()
        {
            if (Charge == 0 || TimeMs < chargeFadesMs) return;
            Charge--;
            chargeFadesMs = TimeMs + ChargeKeepsMs;
        }

        void ReleaseCore()
        {
            buffered = Command.None;
            if (!HasCore) return;
            if (Charge == 0) { Refuse("no_charge"); return; }
            int spent = Charge;
            Charge = 0;
            Emit(EventKind.CoreReleased, PlayerPos, spent);
            if (spent >= Way.ChargeGuard) Bolts.RemoveAll(b => Vec2.Distance(b.Position, PlayerPos) <= Way.BurstRadius); // a full breath tears the cloud open
            StrikeDream(at => Vec2.Distance(at, PlayerPos) <= Way.BurstRadius, BurstPerCharge * spent, 400);
            if (ShadeHere && Vec2.Distance(ShadePos, PlayerPos) <= Way.BurstRadius)
            {
                DamageShade(BurstPerCharge * spent, false);
                if (ShadeHere) SetShade(ShadePhase.Recover);
            }
            // It goes through people who mean no harm.
            if (AtLanding && DuelistAlive && DuelistBetrayed && Vec2.Distance(DuelistPos, PlayerPos) <= Way.BurstRadius) DamageDuelist(BurstPerCharge * spent, "core");
        }

        /// <summary>What reaches the body after core, circuit, pill and friends. -1 when nothing does.</summary>
        int Softened(int amount)
        {
            if (Way == null) return amount;
            if (HasCore && Charge >= Way.ChargeGuard) { Charge -= Way.ChargeGuard; Emit(EventKind.CoreGuarded, PlayerPos); return -1; }
            if (Storming && Watched && !lenderSpent) { lenderSpent = true; Emit(EventKind.LenderShielded, PlayerPos); return -1; }
            if (Storming && !rifting && GraceTakesBolt()) return -1;
            if (Storming && pillWorking) amount -= amount * Way.PillPercent / 100;
            if (Shelled)
            {
                int kept = Math.Min(amount * Way.ShellPercent / 100, QiMilli / 1000);
                QiMilli -= kept * 1000;
                amount -= kept;
            }
            return amount;
        }

        // ---- the storm ----

        public bool Storming { get; private set; }
        /// <summary>Only the player and their own shadow, no storm. Nothing is won or lost.</summary>
        public bool Sparring { get; private set; }
        public bool InTrial => Storming || Sparring || Hunted || ArrayOn;
        public readonly List<Bolt> Bolts = new List<Bolt>();
        public readonly List<Spark> Sparks = new List<Spark>();
        public readonly HashSet<int> BurntWood = new HashSet<int>();
        public int BoltsLeft { get; private set; }
        public int SparksTaken { get; private set; }
        public int TrialHits { get; private set; }
        bool pillWorking, lenderSpent, guardSpent, shadeBeaten, heartShade;
        int boltsAll, hpBefore, qiBefore;
        long nextBoltMs, trialEndMs;

        TrialDef Trial => rifting ? Wilds.Storm : Way.Trials[(int)Realm];
        /// <summary>Who stands guard: a student first, then the house one belongs to, then a friend who owes somebody a night's watch.</summary>
        public string GuardId => Paths == null ? null : StudentId ?? (Disciple ? Paths.NoviceId : Heard.Contains("shard_writer") && !IsHeir(Paths.WandererId) ? Paths.WandererId : Heard.Contains("seeker_in") ? Wilds.SeekerId : null) ?? FellowGuard;

        public bool QuietAtVeinNow => QuietAtVein;
        bool QuietAtVein => AtVein && Free && Way != null && Sister != SisterState.Fleeing && Sister != SisterState.Coming && Sister != SisterState.Following;
        public bool CanBreakThrough => QuietAtVein && ReadyToAscend;
        /// <summary>Before the qi is full. Every tenth that is missing comes back as one more bolt.</summary>
        public bool CanForce => QuietAtVein && !ReadyToAscend && CanGrow && Progress >= FullProgress / 100 * Way.ForcePercent && HasNeeds(CanDoWithout);
        public int BoltsToCome => Math.Max(Gates == null ? 1 : Math.Min(Trial.Bolts, Gates.LeastBolts), Trial.Bolts + (FullProgress - Progress + FullProgress / 10 - 1) / (FullProgress / 10) + KarmaBolts + GateBolts);
        public bool CanSpar => QuietAtVein && HasCircuit || AtSeat;
        public bool CanMend => QuietAtVein && Array.IndexOf(Grades, Grade.Flawed) >= 0;
        public bool CanBuyPill => Free && Way != null && !HasPill && CanGrow && Progress >= FullProgress / 2 && Coins >= Way.PillCoins;
        public void BuyPill() { if (CanBuyPill) { Coins -= Way.PillCoins; HasPill = true; } }

        /// <summary>Built round one of the seeds the player holds, or round nothing when they hurry.</summary>
        public void BreakThrough(string seed = null)
        {
            if (!CanBreakThrough && !CanForce) return;
            boltsAll = BoltsLeft = BoltsToCome;
            heartShade = Realm == Realm.Qi && HeartWrong > 0;
            Seeds[(int)Realm] = null;
            List<string> held = SeedsHeld;
            if (held.Count > 0) SpendSeed(held.Contains(seed) ? seed : held[0]);
            pillWorking = HasPill;
            HasPill = false;
            StartTrial();
            Storming = true;
            nextBoltMs = TimeMs + Trial.FirstGapMs;
            trialEndMs = -1;
            Emit(EventKind.StormCame, PlayerPos, boltsAll);
        }

        public void Spar()
        {
            if (!CanSpar) return;
            StartTrial();
            hpBefore = PlayerHp;
            qiBefore = QiMilli;
            Sparring = true;
            CallShade();
        }

        void StartTrial()
        {
            Bolts.Clear(); Sparks.Clear(); BurntWood.Clear();
            ClearArts();
            SparksTaken = TrialHits = Charge = 0;
            lenderSpent = guardSpent = shadeBeaten = wardSpent = stormGraced = false;
            aidsSpent = 0;
            Shade = ShadePhase.None;
            ForgetAdept();
            beast = null;
            Hunted = false;
            buffered = Command.None;
        }

        const float TwinGap = 1.7f;
        Vec2 stormStood;
        void TickTrial()
        {
            if (!InTrial && Shade != ShadePhase.Idle) return;
            TickShade();
            if (adept != null) TickFoeArts();
            if (!Storming) return;
            if (BoltsLeft > 0 && TimeMs >= nextBoltMs)
            {
                int gone = boltsAll - BoltsLeft--;
                BoltSize size = SizeOf(gone + 1);
                int late = size == BoltSize.Plain ? 0 : Terrain.GreatWarnMs;
                Bolts.Add(new Bolt { Position = StormAim, StrikeMs = TimeMs + Way.MarkMs + late, Size = size });
                Emit(EventKind.BoltMarked, StormAim, (int)size);
                if (Trial.TwinsFrom > 0 && !rifting && gone + 1 >= Trial.TwinsFrom && size == BoltSize.Plain) // a great one leaves no room for a second
                {
                    // It falls where they are heading, or beside them by turns, and stays put: there is always the other side.
                    Vec2 side = (StormAim - stormStood).LengthSq > 0.0004f ? (StormAim - stormStood).NormalizedOr(new Vec2(1, 0)) : new Vec2(gone % 2 == 0 ? 1 : -1, 0);
                    Vec2 at = StormAim + side * TwinGap;
                    Bolts.Add(new Bolt { Position = at, StrikeMs = TimeMs + Way.MarkMs, Locked = true });
                    Emit(EventKind.BoltMarked, at);
                }
                nextBoltMs = TimeMs + late + (Trial.FirstGapMs + (Trial.LastGapMs - Trial.FirstGapMs) * gone / boltsAll) / TickMs * TickMs;
                if (Trial.ShadeAtBolt > 0 && gone + 1 == Trial.ShadeAtBolt || heartShade && !rifting && gone == 2) CallShade(); // whoever lied to themselves meets themselves early
                if (Trial.SoulAtBolt > 0 && gone + 1 == Trial.SoulAtBolt) CallSoulOut();
            }
            for (int i = 0; i < Bolts.Count && Storming; i++)
            {
                Bolt b = Bolts[i];
                if (!b.Locked)
                {
                    b.Position = StormAim;
                    if (b.StrikeMs - TimeMs <= Way.LockMs + (b.Size == BoltSize.Plain ? 0 : Terrain.GreatWarnMs / 2)) LockBolt(b);
                }
                if (TimeMs < b.StrikeMs) continue;
                Bolts.RemoveAt(i--);
                Strike(b);
            }
            if (!Storming) return;
            for (int i = Sparks.Count - 1; i >= 0; i--)
            {
                Spark s = Sparks[i];
                if ((Drawing || Soul == SoulPhase.Storm) && Vec2.Distance(s.Position, StormAim) <= Way.SparkReach) s.TakenMs += TickMs;
                if (s.TakenMs >= Way.SparkTakeMs)
                {
                    SparksTaken++;
                    QiMilli = Math.Min(MaxQi * 1000, QiMilli + Way.SparkQi * 1000);
                    Emit(EventKind.SparkTaken, s.Position, SparksTaken);
                }
                else if (TimeMs < s.GoneMs) continue;
                Sparks.RemoveAt(i);
            }
            stormStood = StormAim;
            if (BoltsLeft > 0 || Bolts.Count > 0) return;
            if (Trial.SoulAtBolt > 0) { if (SoulBackFromStorm()) Ascend(); return; }
            if (trialEndMs < 0) trialEndMs = TimeMs + (ShadeHere ? 20000 : Way.SparkMs);
            if (TimeMs >= trialEndMs || !ShadeHere && Sparks.Count == 0) Ascend();
        }

        /// <summary>Dead wood that still stands is taller than a person, once.</summary>
        void LockBolt(Bolt b)
        {
            b.Locked = true;
            for (int i = 0; i < Solid.Count; i++)
                if (b.Size == BoltSize.Plain && !BurntWood.Contains(i) && Vec2.Distance(Solid[i].Position, StormAim) <= Way.DrawnByWood) { BurntWood.Add(i); b.Position = Solid[i].Position; b.OnWood = true; break; }
            Emit(EventKind.BoltLocked, b.Position);
        }

        void Strike(Bolt b)
        {
            Emit(EventKind.BoltStruck, b.Position, (int)b.Size);
            Sparks.Add(new Spark { Position = b.Position, GoneMs = TimeMs + Way.SparkMs });
            bool carried = WaterCarries(b.Position);
            bool body = Soul == SoulPhase.Storm && Vec2.Distance(b.Position, PlayerPos) <= Way.BoltRadius; // nobody is home to step aside
            if (Vec2.Distance(b.Position, StormAim) > RadiusOf(b) && !carried && !body) return;
            if (StormEvaded && !body && b.Size != BoltSize.Last) { Evaded(); return; }
            if (b.Size != BoltSize.Last && WardTakesBolt()) return;
            DamagePlayer(WeightOf(b), "storm");
        }

        /// <summary>Nobody dies here. They are carried out, or they fall back.</summary>
        void TrialDown()
        {
            if (Sparring) { EndSpar("lost"); return; }
            if (OnRiver) { RiverDown(); return; }
            if (ArrayOn) { ArrayDown(); return; }
            if (RoadDuelling) { if (!StoodUpFor()) RoadDuelLost(); return; }
            if (CreditorOn) { if (!StoodUpFor()) CreditorTakes(); return; }
            if (Hunted) { if (!StoodUpFor()) WildDown(); return; }
            if (GuardId != null && !guardSpent)
            {
                guardSpent = true;
                PlayerHp = Way.RescueHp;
                Emit(EventKind.GuardStepped, PlayerPos, 0, GuardId);
                return;
            }
            if (rifting) { WildDown(); return; }
            EndTrial();
            FailedTrials++;
            FellHere++;
            Seeds[(int)Realm] = null;
            GateDef g = Gate;
            PassDays(g.FailDays);
            Progress = (int)((long)Progress * (100 - g.FailPercent) / 100);
            foreach (string way in new List<string>(Growth.Keys)) Growth[way] = (int)((long)Growth[way] * (100 - g.FailPercent) / 100);
            Years = Math.Max(1, Years - g.FailYears);
            ScarUntil = Math.Max(ScarUntil, Day + g.ScarDays);
            PlayerHp = Math.Max(1, MaxHp / 4);
            Emit(EventKind.TrialEnded, PlayerPos, 0, "failed");
        }

        void EndTrial()
        {
            if (Soul == SoulPhase.Storm || Soul == SoulPhase.Cast) EnterBody("storm");
            Storming = Sparring = Hunted = rifting = false;
            beast = rivalFoe = null;
            RivalId = null;
            Shade = ShadePhase.None;
            ForgetAdept();
            FoeForgets();
            Bolts.Clear(); Sparks.Clear();
            BoltsLeft = 0;
            if (Action != PlayerAction.None) Begin(PlayerAction.None);
            Sword = SwordLeg.None;
            Waves.Clear();
            ClearArts();
            Charge = 0;
            buffered = Command.None;
        }

        void Ascend()
        {
            heartShade = false;
            if (rifting) { EndTrial(); RiftWon(); return; }
            TrialDef t = Trial;
            Grade g = t.ShadeAtBolt > 0
                ? !shadeBeaten ? Grade.Flawed : TrialHits <= t.PerfectHits && SparksTaken >= t.PerfectSparks ? Grade.Perfect : Grade.Sound
                : SparksTaken >= t.PerfectSparks && TrialHits <= t.PerfectHits ? Grade.Perfect : SparksTaken >= t.SoundSparks ? Grade.Sound : Grade.Flawed;
            if (t.SoulAtBolt > 0 && lateHome) g = Grade.Flawed;
            if (guardSpent && g == Grade.Perfect) g = Grade.Sound; // somebody else's hand is in it
            Grades[(int)Realm] = g;
            EndTrial();
            Realm++;
            Progress = FellHere = 0;
            Growth.Clear();
            Years += Way.Realms[(int)Realm].YearsGiven;
            PlayerHp = MaxHp;
            QiMilli = MaxQi * 1000;
            if (HasSoulArt) SoulMilli = SoulMost * 1000;
            Heard.Add("shard");
            Emit(EventKind.TrialEnded, PlayerPos, (int)Realm, g.ToString().ToLowerInvariant());
        }

        /// <summary>What was built badly can be taken apart and laid again.</summary>
        public void Mend()
        {
            if (!CanMend) return;
            Grades[Array.IndexOf(Grades, Grade.Flawed)] = Grade.Sound;
            PassDays(Way.MendDays);
        }

        // ---- the shade ----

        public ShadePhase Shade { get; private set; }
        public bool ShadeHere => Shade != ShadePhase.None;
        public Vec2 ShadePos { get; internal set; }
        public Vec2 ShadeFacing { get; private set; } = new Vec2(-1, 0);
        public int ShadeHp { get; private set; }
        public long ShadePhaseMs { get; private set; }
        public long ShadeElapsedMs => TimeMs - ShadePhaseMs;
        /// <summary>Whose shape it wears: the man the player killed, the one whose name they did not write, or their own.</summary>
        public string ShadeOf => ArenaFoe != null ? "stage" : RivalId != null ? "rival." + PersonOf(RivalId).Def.Trade : DuelistKilled && !Heard.Contains("nduel_done") ? "duelist" : Heard.Contains("named_self") ? "lender" : "self";

        /// <summary>What stands in the shade's place right now, and all its numbers.</summary>
        public FoeDef Foe => beast ?? rivalFoe ?? Way.Shade;

        internal void SetShade(ShadePhase p)
        {
            Shade = p;
            ShadePhaseMs = TimeMs;
            if (p == ShadePhase.None) { ForgetAdept(); FoeForgets(); }
            else if (p == ShadePhase.Chase && adept != null) NextFoeArt();
            else if (p == ShadePhase.Telegraph) adeptRaised = true;
            if (beast != null) Hunted = p != ShadePhase.None && p != ShadePhase.Idle;
        }

        void CallShade()
        {
            ShadeHp = Foe.Hp;
            Vec2 away = PlayerPos.X > Floor.X / 2 ? new Vec2(-4, 0.6f) : new Vec2(4, 0.6f);
            ShadePos = Resolve(PlayerPos + away, Tuning.DuelistRadius);
            SetShade(ShadePhase.Chase);
            Emit(EventKind.ShadeCame, ShadePos, 0, ShadeOf);
        }

        internal void DamageShade(int amount, bool charges = true)
        {
            if (Foe.Move == "slam" && Shade != ShadePhase.Recover) amount = Math.Max(1, amount / 2); // stone gives way only after it has swung
            bool warden = FightsWarden, ambush = warden && Shade == ShadePhase.Idle && !WardenWarned;
            if (warden) amount = WardenFeels(amount);
            bool great = FightsGreat, asleep = great && Shade == ShadePhase.Idle;
            if (great && (amount = GreatFeels(amount)) == 0) return;
            amount = Benighted(Burdened(amount, ShadePos), ShadePos);
            if (FoeShield > 0 && (amount = PastShield(amount)) == 0) { if (charges) GainCharge(1); return; }
            ShadeHp = Math.Max(0, ShadeHp - amount);
            Emit(EventKind.ShadeHit, ShadePos, amount);
            if (charges) GainCharge(1);
            if (ShadeHp > 0)
            {
                if (Shade == ShadePhase.Idle) WakeBeast();
                else if (Foe.Move == "burst") Blink();
                if (warden) WardenHurt(amount, ambush);
                if (great) GreatHurt(amount, asleep);
                AdeptHurt();
                return;
            }
            shadeBeaten = true;
            FoeDef fallen = beast;
            SetShade(ShadePhase.None);
            Emit(EventKind.ShadeGone, ShadePos, 0, fallen != null ? fallen.Id : ArenaFoe != null ? "stage" : "");
            if (fallen != null) { if (OnRiver) ClimberDown(); else BeastDown(fallen); return; }
            bool his = ShadeOf == "duelist";
            if (Sparring) EndSpar("won");
            // Whoever killed the man can still learn from the way his shape stood.
            if (his && LearnArt(Command.HiddenEdge)) Emit(EventKind.ArtLearned, PlayerPos, 0, ArtCatalog.Ids[0]);
        }

        void EndSpar(string how)
        {
            if (ArenaFoe != null) { StageOver(how); return; }
            string rival = RivalId;
            bool first = rival != null && how == "won" && !HasWon(rival);
            EndTrial();
            PlayerHp = hpBefore;
            QiMilli = qiBefore;
            if (first) BoutWon(rival);
            if (rival != null && how == "won" && Heard.Add("fought." + (int)Realm + "." + rival)) Learn("fight", Gates.BoutGain);
            Emit(EventKind.TrialEnded, PlayerPos, 0, rival == null ? "spar_" + how : "spar_bout_" + how + (first ? "_first" : ""));
        }

        /// <summary>Where a burst will fall. It is chosen when the arm goes up and does not move any more.</summary>
        public Vec2 ShadeAim { get; private set; }
        float rushed;
        bool rushHit;

        void TickShade()
        {
            if (!ShadeHere) return;
            FoeDef foe = Foe;
            if (FightsWarden) { TickWarden(); return; }
            if (FightsGreat) { TickGreat(); return; }
            Vec2 prey = Shade == ShadePhase.Idle ? PlayerPos : Lure(ShadePos), to = prey - ShadePos;
            switch (Shade)
            {
                case ShadePhase.Idle:
                    if (InLand && IsFriendOf(Place)) break; // whoever has the big one's word is not somebody the small ones touch
                    if (Riding && foe.Move != "burst") break; // what has no way up does not try
                    if (to.Length <= foe.Sight && LineClear(ShadePos, PlayerPos)) WakeBeast();
                    break;
                case ShadePhase.Chase:
                    bool ready = foe.Move == "charge" ? to.Length <= foe.Range * 0.85f && ShadeElapsedMs >= 400
                        : FarShape(foe.Move) ? to.Length <= foe.Range * 0.85f && ShadeElapsedMs >= 300
                        : foe.Move == "burst" ? to.Length <= 6 && (to.Length >= 3 || ShadeElapsedMs >= 1200)
                        : to.Length <= foe.Range * 0.8f;
                    if (ready && LineClear(ShadePos, prey))
                    {
                        ShadeFacing = to.NormalizedOr(ShadeFacing);
                        ShadeAim = foe.Move == "nova" ? ShadePos : prey;
                        SetShade(ShadePhase.Telegraph);
                        Emit(EventKind.ShadeRaised, ShadePos);
                        break;
                    }
                    Vec2 facing = ShadeFacing;
                    Vec2 goal = foe.Move == "burst" && to.Length < 3 && LineClear(ShadePos, prey) ? ShadePos - to : prey; // it would rather not be touched, but behind a tree it has to come out
                    ShadePos = FoeStep(ShadePos, goal, foe.Speed * FoeLimp * Dt, Tuning.DuelistRadius, ref facing);
                    ShadeFacing = facing;
                    break;
                case ShadePhase.Telegraph:
                    if (ShadeElapsedMs < foe.TelegraphMs) break;
                    if (adept != null) DoubleStrikes(foe);
                    if (FarShape(foe.Move)) { ReleaseFoeArt(foe); if (Shade == ShadePhase.Telegraph) SetShade(ShadePhase.Recover); break; }
                    if (foe.Move == "charge") { rushed = 0; rushHit = false; SetShade(ShadePhase.Rush); Emit(EventKind.ShadeStruck, ShadePos); break; }
                    bool burst = foe.Move == "burst" || foe.Move == "nova";
                    Emit(EventKind.ShadeStruck, burst ? ShadeAim : ShadePos);
                    SetShade(ShadePhase.Recover);
                    StrikeMoon(p => burst ? Vec2.Distance(ShadeAim, p) <= foe.Range : Geometry.InArc(ShadePos, ShadeFacing, foe.Range, foe.Arc, p));
                    if (Shade == ShadePhase.None) break; // what it broke broke it
                    if (burst ? Vec2.Distance(ShadeAim, PlayerPos) <= foe.Range : Geometry.InArc(ShadePos, ShadeFacing, foe.Range, foe.Arc, PlayerPos) && LineClear(ShadePos, PlayerPos)) ShadeHits(foe);
                    if (!burst) CutIce(ShadePos, ShadeFacing, foe.Range, foe.Arc, false);
                    break;
                case ShadePhase.Rush:
                    float step = foe.Rush * Dt;
                    Vec2 next = Resolve(ShadePos + ShadeFacing * step, Tuning.DuelistRadius);
                    bool crashed = Vec2.Distance(next, ShadePos) < step * 0.5f || Pull(next) != null;
                    ShadePos = next;
                    rushed += step;
                    StrikeMoon(p => Vec2.Distance(ShadePos, p) <= RushReach);
                    if (Shade != ShadePhase.Rush) break;
                    if (!rushHit && Vec2.Distance(ShadePos, PlayerPos) <= RushReach) { rushHit = true; ShadeHits(foe); if (Shade != ShadePhase.Rush) break; }
                    if (crashed) { SetShade(ShadePhase.Recover); foeHeldUntilMs = TimeMs + foe.RecoverMs * 2; Emit(EventKind.FoeHeld, ShadePos, foe.RecoverMs * 2, "crash"); }
                    else if (rushed >= foe.Range) SetShade(ShadePhase.Recover);
                    break;
                case ShadePhase.Recover:
                    if (ShadeElapsedMs >= foe.RecoverMs * (100 + AwePercent) / 100 && !FoeHeld) SetShade(ShadePhase.Chase);
                    break;
            }
        }

        /// <summary>Half the width of the lane something charges along, the player's own body included.</summary>
        public float RushReach => Tuning.DuelistRadius + Tuning.PlayerRadius + 0.2f;

        void ShadeHits(FoeDef foe) { if (PlayerInvulnerable) Evaded(); else DamagePlayer(foe.Damage, "shade"); }

        // ---- standing on a sword ----

        /// <summary>From the water's edge, along the same ways the boat goes. Nobody else fits on a sword.</summary>
        public bool AtEdge => Way != null && !OnRiver && !InWilds && PlayerPos.Y >= Tuning.WaterEdgeY - 1.1f;
        public bool CanFlyTo(Place to) => HasCircuit && AtEdge && Sister != SisterState.Following && CanTravelTo(to);
        public bool CanFly => CanFlyTo(Place.Landing) || CanFlyTo(Place.Reeds) || CanFlyTo(Place.Temple);

        public void FlyTo(Place to)
        {
            if (!CanFlyTo(to)) return;
            TravelTo(to, false);
            Flew = true;
            if (!AtLanding) return;
            Remember(FerrymanMemories, FerrymanId, "saw_flight", "saw", PlayerId, PlayerId);
            foreach (Villager v in Villagers) Remember(v.Memories, v.Def.Id, "saw_flight", "saw", PlayerId, PlayerId);
        }

#if VANDAO_DEV
        /// <summary>For the start-up check only: on the vein, ready, with a pill and somebody to stand guard. Not in the released game.</summary>
        public bool RehearseTruth(string ask) => IsTrueOfPlayer(ask);
        public void Rehearse(bool atEdge)
        {
            Disciple = HasPill = !atEdge;
            Pages = FullPages;
            if (!atEdge && CanGrow)
            {
                Progress = FullProgress;
                foreach (string who in Gate.Holders) if (LinesHeard(Realm).Count < Gate.Lines) HearLine(Realm, who);
                if (SeedPill(Realm) is string pill && SeedsHeld.Count == 0) Gain(pill, "found", null);
                if (Souls != null) foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Town }) Heard.Add("open." + EyeId(land, 1));
            }
            PlayerPos = atEdge ? new Vec2(PlayerPos.X, Tuning.WaterEdgeY - 0.5f) : Paths.Vein;
        }
#endif

        /// <summary>For the view: the latest arrival was from above.</summary>
        public bool Flew { get; private set; }
    }

    /// <summary>The board at the vein, the way across on a sword, and what the storm says.</summary>
    public sealed partial class GameFlow
    {
        public string RealmName(Realm r) => T("realm." + r.ToString().ToLowerInvariant());

        void Board(string titleKey, string text, List<TalkOption> options)
        {
            narration = T(titleKey);
            TalkingTo = null;
            topic = null;
            TalkLine = text;
            TalkOptions = options;
            Open(GameScreen.Talk);
        }

        bool VeinHasChoices => World.CanBreakThrough || World.CanForce || World.CanSpar || World.CanMend || World.CanLetSettle || World.QuietAtVeinNow && World.CanGrow && World.Progress >= VanDao.Core.World.FullProgress / 2;

        void OpenVein()
        {
            World w = World;
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            bool storm = w.CanBreakThrough || w.CanForce;
            string text = storm ? Fill(T(w.CanBreakThrough ? "ui.vein.ready" : "ui.vein.early"), w.BoltsToCome, RealmName(w.Realm + 1)) + (w.KarmaBolts > 0 ? " " + Fill(T("ui.road.storm"), w.Grudges, w.KarmaBolts) : "") : T("ui.vein.calm");
            if (storm)
            {
                text += "\n" + T(w.Realm == Realm.Qi ? "ui.vein.first" : w.Realm == Realm.Foundation ? "ui.vein.second" : w.Realm == Realm.Core ? "ui.vein.third" : "ui.vein.fourth");
                if (w.Realm == Realm.Soul) text += " " + Fill(T("ui.vein.aids"), w.TrustingLands);
                text += "\n" + T(w.HasPill ? "ui.vein.pill" : "ui.vein.no_pill") + " " + (w.GuardId == null ? T("ui.vein.no_guard") : Fill(T("ui.vein.guard"), LabelOf(w.GuardId))) + (w.Watched ? " " + T("ui.vein.lender") : "");
                text += "\n" + BoltsText;
                text += "\n\n" + Fill(T("ui.vein.price"), w.Gate.FailPercent, w.Gate.FailYears, w.Gate.FailDays) + (w.Gate.ScarDays == 0 ? "" : " " + Fill(T("ui.vein.price_scar"), w.Way.Gates.ScarPercent, w.Gate.ScarDays));
                string words = Fill(T(w.CanBreakThrough ? "ui.vein.break" : "ui.vein.force"), RealmName(w.Realm + 1));
                List<string> seeds = w.SeedsHeld;
                if (seeds.Count == 0) list.Add(new TalkOption { Text = words, Pick = () => SitBeforeStorm(null) });
                foreach (string s in seeds) { string seed = s; list.Add(new TalkOption { Text = words + ", " + T("ui.seed." + (int)w.Realm + "." + seed), Pick = () => SitBeforeStorm(seed) }); }
            }
            else if (w.CanGrow && w.Progress >= VanDao.Core.World.FullProgress / 2) text += "\n\n" + NeedsText(true);
            if (w.CanLetSettle && list.Count < MaxOptions - 1) Do(T("ui.vein.settle"), () => { int gone = w.LetSettle(); Say("ui.vein.settled", 6, " " + Fill(T("ui.path.progress"), w.Progress / 1000)); });
            if (w.CanSitAtVein && list.Count < MaxOptions - 1) Do(T("ui.vein.sit"), SitAtVein);
            if (w.CanMend && list.Count < MaxOptions - 1) Do(Fill(T("ui.vein.mend"), w.Way.MendDays), () => { w.Mend(); Say("ui.vein.mended", 5); });
            if (w.CanSpar && list.Count < MaxOptions - 1) Do(T("ui.vein.spar"), w.Spar);
            Do(T("ui.vein.leave"), () => { });
            Board("ui.vein", text, list);
        }

        void OpenFlight()
        {
            var list = new List<TalkOption>();
            foreach (Place to in new[] { Place.Landing, Place.Reeds, Place.Temple })
            {
                Place there = to;
                if (World.CanFlyTo(to)) list.Add(new TalkOption { Text = T("ui.fly." + to.ToString().ToLowerInvariant()), Pick = () => { Open(GameScreen.Play); World.FlyTo(there); } });
            }
            list.Add(new TalkOption { Text = T("ui.fly.stay"), Pick = () => Open(GameScreen.Play) });
            Board("ui.fly", T("ui.fly.text"), list);
        }

        void SayFromStorm(GameEvent e)
        {
            SayFromPier(e);
            SayFromVeins(e);
            SayFromFellows(e);
            SayFromAlchemy(e);
            SayFromHaul(e);
            SayFromGreat(e);
            SayFromFauna(e);
            SayFromFeud(e);
            SayFromSoul(e);
            SayFromInsight(e);
            SayFromBeasts(e);
            SayFromPlain(e);
            SayFromTerrain(e);
            SayFromStele(e);
            SayFromAngling(e);
            SayFromFame(e);
            SayFromHurts(e);
            switch (e.Kind)
            {
                case EventKind.StormCame: Say(World.InRift ? "ui.rift.storm" : World.Realm == Realm.Qi ? "ui.storm.came_first" : World.Realm == Realm.Foundation ? "ui.storm.came_second" : World.Realm == Realm.Core ? "ui.storm.came_third" : "ui.storm.came_fourth", 7); break;
                case EventKind.ShadeCame: Message = Speak(T("ui.shade." + e.Tag), null); MessageLeft = 6; break;
                case EventKind.ShadeGone: Say(e.Tag == "" ? "ui.shade.gone" : "ui.foe." + e.Tag + ".gone", 4); break;
                case EventKind.GuardStepped: Message = LabelOf(e.Tag) + " " + T("ui.storm.guard"); MessageLeft = 5; break;
                case EventKind.LenderShielded: Say("ui.storm.lender", 5); break;
                case EventKind.CircuitTurned: Say("ui.circuit." + e.Tag, 1.6f); break;
                case EventKind.TrialEnded: ToldAfterTrial(e.Tag); break;
            }
        }

        void ToldAfterTrial(string how)
        {
            World w = World;
            if (how == "rift_won") { OpenGift(); return; }
            if (how == "great_down" || how == "keeper_down") return; // see SayFromGreat
            if (how == "warden_down") { TouchPier("warden"); return; }
            if (how == "warden_sealed") { Narrate("ui.foe.warden", "ui.warden.just_sealed"); return; }
            if (how == "wild_pier") { Say("ui.wild.pier", 9, w.LastBlow == null ? "" : " " + T("ui.warden.blow." + w.LastBlow)); return; }
            if (how.StartsWith("wild_")) { Say("ui." + how.Replace('_', '.'), 8); return; }
            if (how == "failed" || how.StartsWith("spar_")) { Say("ui.storm." + how, 7); return; }
            string realm = w.Realm.ToString().ToLowerInvariant();
            Board("realm." + realm, T("ui.ascend." + realm) + "\n\n" + T("ui.grade." + realm + "." + how) + (w.Realm == Realm.Foundation ? "\n\n" + T("ui.ascend.shard") : ""), new List<TalkOption>());
        }

        /// <summary>Realm, circuit and core in one line for the fight, or null.</summary>
        public string TrialLine
        {
            get
            {
                World w = World;
                if (SoulHint is string soul) return soul;
                if (TranceHint is string sit) return sit;
                if (TerrainHint is string ground) return ground;
                if (w.Reading != null) return SteleHint;
                if (BeastHint is string pet) return pet;
                if (KinStormHint is string bolts) return bolts;
                if (w.ArrayOn) return FeudHint;
                if (w.ArenaFoe != null) return ArenaHint;
                if (w.Rod != null) return AnglingHint;
                if (!w.Storming) return w.RivalId != null ? T("ui.trial.bout") : w.Sparring ? T("ui.trial.spar") : w.FightsWarden && w.Hunted ? WardenHint : w.FightsGreat && w.Hunted ? GreatHint : w.Hunted ? T("ui.foe." + w.Foe.Id + ".hint") : null;
                if (w.InRift) return Fill(T("ui.trial.rift"), w.BoltsLeft + w.Bolts.Count);
                return Fill(T(w.Realm == Realm.Qi ? "ui.trial.first" : w.Realm == Realm.Foundation ? "ui.trial.second" : w.SoulOut ? "ui.trial.third_out" : "ui.trial.third"), w.BoltsLeft + w.Bolts.Count, w.SparksTaken);
            }
        }

        void WayOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Way == null || w.OnRiver || w.Paths == null || topic != null && topic != "talk") return;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            void Once(string after, string done, string key, string reply) { if (w.Heard.Contains(after) && !w.Heard.Contains(done)) Do(T(key), () => { w.Hear(done); return T(reply); }); }
            if (id == VanDao.Core.World.FerrymanId) { if (w.AtLanding && !w.IsHeir(id)) Once("shard", "storm_seen", "talk.ask.storm", "talk.luc_nghi.storm"); return; }
            if (id == Him || id == Her) return;
            if (w.PersonOf(id).Def.Trade == "healer" && w.CanBuyPill) Do(Fill(T("talk.ask.pill"), w.Way.PillCoins), () => { w.BuyPill(); return T(w.IsHeir(id) ? "talk.heir.pill" : "talk.healer.pill"); });
            if (w.IsHeir(id)) return;
            if (id == w.Paths.WandererId) Once("shard", "shard_writer", "talk.ask.shard", "talk.wanderer.shard");
            if (id == w.Paths.AbbotId && topic == "talk" && w.Heard.Contains("shard_writer") && !w.Heard.Contains("shard_abbot"))
                Do(T("talk.ask.shard_abbot"), () => { w.Hear("shard_abbot"); if (w.CanGrow) w.HasPill = true; return T(w.CanGrow ? "talk.abbot.shard" : "talk.abbot.shard_late"); });
        }
    }
}
