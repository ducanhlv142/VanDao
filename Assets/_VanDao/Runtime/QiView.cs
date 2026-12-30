using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Everything made of qi: currents in the ground, the circuit, the core, the storm and the shade. Reads the world, changes nothing.</summary>
    public sealed partial class StageView
    {
        const int MostBolts = 6, MostSparks = 10, MostWaves = 6, Forks = 5;
        static readonly Color JadeQi = new Color(0.50f, 0.95f, 0.84f), ShellQi = new Color(0.55f, 0.74f, 1), GoldQi = new Color(1, 0.82f, 0.40f), Violet = new Color(0.74f, 0.66f, 1), StormSky = new Color(0.24f, 0.22f, 0.40f);

        sealed class Fork { public LineRenderer Line; public float Age = 9; public readonly Vector3[] Points = new Vector3[11]; }

        FigureRig shade;
        LineRenderer aura, auraHigh, burst, currentRing;
        readonly LineRenderer[] waves = new LineRenderer[MostWaves], boltEdge = new LineRenderer[MostBolts], boltDone = new LineRenderer[MostBolts], sparkRing = new LineRenderer[MostSparks];
        readonly SpriteRenderer[] sparkGlow = new SpriteRenderer[MostSparks], beads = new SpriteRenderer[8];
        readonly Fork[] forks = new Fork[Forks];
        readonly Vector3[] arc = new Vector3[13];
        SpriteRenderer mount;
        int nextFork;
        float qiFlow, currentFlow, boltFlash, burstAge = 9, burstSize, storm, flight, strideShade;
        Vector2 lastShade, burstAt;
        Color burstColor;

        void MakeQi(Transform people, Transform fx)
        {
            shade = FigureRig.Create(bank, "Shade", people);
            shade.gameObject.SetActive(false);
            mount = bank.Make("flying_sword", people, 0, false);
            mount.enabled = false;
            LineRenderer Line(string n, int order, bool loop = true) => Lines.Make(n, fx, bank.flat, order, loop);
            currentRing = Line("Current", ShadowOrder - 2);
            aura = Line("Aura", ShadowOrder + 2);
            auraHigh = Line("Aura high", ArcOrder - 1);
            burst = Line("Burst", ArcOrder + 2);
            for (int i = 0; i < MostWaves; i++) waves[i] = Line("Wave", SwordOrder, false);
            for (int i = 0; i < MostBolts; i++) { boltDone[i] = Line("Bolt closing", DangerEdgeOrder); boltEdge[i] = Line("Bolt edge", DangerEdgeOrder + 1); }
            for (int i = 0; i < MostSparks; i++) { sparkRing[i] = Line("Spark ring", DangerEdgeOrder - 1, false); sparkGlow[i] = bank.Make("glow", fx, ShadowOrder - 1, false); sparkGlow[i].enabled = false; }
            for (int i = 0; i < beads.Length; i++) { beads[i] = bank.Make("dot", fx, ArcOrder, false); beads[i].enabled = false; }
            for (int i = 0; i < Forks; i++) forks[i] = new Fork { Line = Line("Lightning", WeatherOrder + 1, false) };
        }

        void ResetQi()
        {
            foreach (Fork f in forks) f.Age = 9;
            burstAge = 9;
            boltFlash = 0;
            storm = flow.World.Storming ? 1 : 0;
            flight = flow.World.Flew ? 1 : 0;
        }

        void ReadQi(GameEvent e, Vector2 at)
        {
            World w = flow.World;
            switch (e.Kind)
            {
                case EventKind.CircuitTurned: Wave(at, 0.9f, e.Tag == "edge" ? JadeQi : ShellQi); break;
                case EventKind.CoreReleased: Wave(at, w.Way.BurstRadius, GoldQi); bits.Burst(Bit.Gold, 26, at + Vector2.up * Body, 4.5f, 0.5f, 0.12f); Hit(0.06f, 0.14f); break;
                case EventKind.CoreGuarded: Wave(at, 1.1f, GoldQi); bits.Burst(Bit.Gold, 12, at + Vector2.up * Body, 2, 0.4f, 0.1f); break;
                case EventKind.LenderShielded: Wave(at, 1.6f, Color.white); break;
                case EventKind.GuardStepped: Wave(at, 1.6f, JadeQi); shake = Mathf.Max(shake, 0.1f); break;
                case EventKind.BoltStruck: Lightning(at); if (e.Amount > 0) { Wave(at, e.Amount == 2 ? 8 : 3, Violet); bits.Burst(Bit.Spark, e.Amount == 2 ? 50 : 24, at + Vector2.up * 0.1f, 5, 0.6f, 0.16f); shake = Mathf.Max(shake, e.Amount == 2 ? 0.3f : 0.18f); } break;
                case EventKind.SparkTaken: bits.Burst(Bit.Qi, 14, SelfAt(w) + Vector2.up * Body, 1.2f, 0.6f, 0.12f); Wave(SelfAt(w), 0.7f, Violet); break;
                case EventKind.ShadeCame: case EventKind.ShadeGone: if (w.RivalId == null && !w.RaidOn && !w.RoadDuelling && !w.AtArena) bits.Burst(Bit.Shade, 26, at + Vector2.up * Body, 1.6f, 0.9f, 0.4f); break;
                case EventKind.ShadeHit: bits.Burst(w.RivalId == null && !w.RaidOn && !w.RoadDuelling && !w.AtArena ? Bit.Shade : Bit.Spark, 10, at + Vector2.up * Body, 2, 0.45f, 0.26f); Hit(0.045f, 0.06f); break;
                case EventKind.ShadeStruck: strikeAge = 0; strikeAngle = AngleOf(w.ShadeFacing); if (w.FightsGreat) GreatEvent(e, w); else PierEvent(e, w); break;
                case EventKind.GreatNear: case EventKind.GreatWarns: case EventKind.GreatTricks: case EventKind.Rustle: GreatEvent(e, w); break;
                case EventKind.ThreadCut: case EventKind.ChainWrapped: case EventKind.ChainBroke: case EventKind.GuideLampHit: case EventKind.SealLit: PierEvent(e, w); break;
                case EventKind.Surged: case EventKind.MoteTaken: case EventKind.SkyFell: case EventKind.CloudWarns: case EventKind.CloudStruck: case EventKind.KiteFled: case EventKind.KiteCaught: case EventKind.RingPassed: case EventKind.RaceEnded: SkyEvent(e, w); break;
                case EventKind.RideBegan: Wave(at, 1.4f, JadeQi); bits.Burst(Bit.Mist, 12, at + Vector2.up * 0.15f, 1.4f, 0.5f, 0.18f); break;
                case EventKind.EyeFound: Wave(at, 2.6f, JadeQi); bits.Burst(Bit.Qi, 30, at + Vector2.up * 0.2f, 2, 1.2f, 0.11f); break;
                case EventKind.FurnaceFound: case EventKind.BrewBegan: case EventKind.PillTurned: case EventKind.BrewEnded: case EventKind.PillTaken: case EventKind.PillFaded: HerbEvent(e, w); break;
                case EventKind.RaidBegan: case EventKind.CrateTaken: case EventKind.CrateFell: case EventKind.CrateLost: case EventKind.CartRobbed: case EventKind.CartArrived: case EventKind.CampFound: HaulEvent(e, w); break;
                case EventKind.ArrayWakes: case EventKind.ArrayEnded: case EventKind.FlagLit: case EventKind.FlagStruck: case EventKind.FlagCut: case EventKind.FlagRaised: case EventKind.FlagRebound: case EventKind.HandStruck: FeudEvent(e, w); break;
                case EventKind.SoulLeft: case EventKind.SoulCameHome: case EventKind.SoulDashed: case EventKind.SoulStruck: case EventKind.SoulHurt: case EventKind.SoulCast: case EventKind.ShardTaken: case EventKind.WraithCame: case EventKind.WraithCut: case EventKind.WraithEnters:
                case EventKind.LostPecked: case EventKind.LostFled: case EventKind.LostHome: case EventKind.CrowCut: case EventKind.EchoHeard: case EventKind.ChildFled: case EventKind.MindHeard:
                case EventKind.BorrowerStands: case EventKind.BorrowerStrikes: case EventKind.ThreadSevered: case EventKind.BorrowerKneels: SoulEvent(e, w); break;
                case EventKind.SpellFed: case EventKind.WheelTurned: case EventKind.ElementMet: case EventKind.SpellRipe: case EventKind.SnareSprung: case EventKind.SnareBurned: case EventKind.SaplingBreathed: case EventKind.LotusQuenched: case EventKind.BirdStruck:
                case EventKind.PillarRose: case EventKind.PillarFell: case EventKind.BellRang: case EventKind.MoonBroke: case EventKind.InsightFound: case EventKind.InsightWon: case EventKind.TranceLost: SpellEvent(e, w); break;
                case EventKind.BeastFound: case EventKind.BeastStartled: case EventKind.PebbleCaught: case EventKind.PebbleMissed: case EventKind.BeastFled: case EventKind.BeastJoined: case EventKind.BeastSmells: case EventKind.BeastOrdered: case EventKind.BeastStruck: BeastEvent(e, w); break;
                case EventKind.TameStep: case EventKind.TameSlip: case EventKind.TameAnswer: case EventKind.BeastTrusts: case EventKind.BeastShields: case EventKind.BeastMends: case EventKind.KinStormCame: case EventKind.KinBoltTaken: case EventKind.KinBoltHurt: case EventKind.KinStormEnded:
                case EventKind.SteedMounted: case EventKind.SteedLeft: case EventKind.SteedBurst: KinEvent(e, w); break;
                case EventKind.CritterCurious: case EventKind.CritterFled: case EventKind.CritterHowls: case EventKind.CritterCrouches: case EventKind.CritterHit: case EventKind.CritterDown: case EventKind.RareOmen: case EventKind.RareProud: case EventKind.KeeperPulls: case EventKind.KeeperGrows:
                case EventKind.SphinxWakes: case EventKind.SphinxNods: case EventKind.SphinxShuts: case EventKind.SphinxGives: FaunaEvent(e); break;
                case EventKind.LessonBegan: case EventKind.LessonEnded: case EventKind.ThrustRaised: case EventKind.ThrustFeigned: case EventKind.ThrustLocked: case EventKind.ThrustLanded:
                case EventKind.NightBegan: case EventKind.NightEnded: case EventKind.ClimberCame: case EventKind.ClimberHit: case EventKind.ClimberSlams: case EventKind.ClimberThrough:
                case EventKind.StoneWoke: case EventKind.PupilStruck: case EventKind.MountBell: MountEvent(e, w); break;
                case EventKind.LampShaded: case EventKind.LampBared: case EventKind.PostLit: case EventKind.ColdNear: case EventKind.NetherFaint: case EventKind.NamelessClings: case EventKind.NamelessShaken: case EventKind.NamelessCut:
                case EventKind.NameRemembered: case EventKind.KidHeld: case EventKind.KidFreed: case EventKind.KidRan: case EventKind.EscortEnded: NetherEvent(e); break;
                case EventKind.DreamGift: case EventKind.DreamRoomCleared: case EventKind.DreamRoomLost: case EventKind.DreamWoke: case EventKind.ShapeRose: case EventKind.ShapeStrikes: case EventKind.ShapeHit: case EventKind.ShapeFell: case EventKind.OrbCut: case EventKind.StarFell:
                case EventKind.ShardCaught: case EventKind.ShardFaded: case EventKind.LampHurt: case EventKind.DoubleCut: case EventKind.RingCut: case EventKind.CrescentCut: case EventKind.EchoStruck: case EventKind.KnotTied: case EventKind.KnotLoosed: DreamEvent(e); break;
                case EventKind.RoadStumbled: case EventKind.RoadCut: case EventKind.MoteCame: case EventKind.MoteCut: case EventKind.MoteStruck: case EventKind.BowlLifted: case EventKind.ThreadTied: case EventKind.ThreadLoosed: case EventKind.GraceShielded: RoadEvent(e, w); break;
                case EventKind.LieFound: case EventKind.TreadBegan: case EventKind.TreadStep: case EventKind.TreadFault: case EventKind.TreadBroken: case EventKind.TreadRockFell: case EventKind.LandLent: case EventKind.LandRepaid: case EventKind.LandLoosed: case EventKind.LandStruck:
                case EventKind.LandsMixed: case EventKind.LandCaught: case EventKind.GroundStirs: case EventKind.GroundBreathed: case EventKind.CreditorSettled: LandEvent(e, w); break;
                case EventKind.SteleBegan: case EventKind.SteleChipped: case EventKind.SteleAnswered: case EventKind.SteleFreed: case EventKind.SteleLost: SteleEvent(e, w); break;
                case EventKind.ArenaBlow: case EventKind.ArenaHit: case EventKind.ArenaOut: case EventKind.ArenaTouch: case EventKind.ArenaGust: case EventKind.ArenaDecided: case EventKind.ArenaDrum: case EventKind.ArenaOver: ArenaEvent(e, w); break;
                case EventKind.LineSplashed: case EventKind.FishNibbled: case EventKind.FishBit: case EventKind.FishFled: case EventKind.FishHooked: case EventKind.FishRan: case EventKind.RodLowered: AnglingEvent(e); break;
                case EventKind.HomePlaced: case EventKind.HomeCut: case EventKind.HomeStirred: case EventKind.HomeHeard: case EventKind.HomeWound: HomeEvent(e); break;
                case EventKind.FoeArt: case EventKind.FoeShotEnded: case EventKind.FoeMarkStruck: case EventKind.FoeShieldHit: case EventKind.FoeShieldBroke: case EventKind.FoeDoubled: AdeptEvent(e, w); break;
                case EventKind.TrialEnded:
                    if (e.Tag == "failed" || e.Tag == "great_down" || e.Tag.StartsWith("spar_")) break;
                    Wave(at, 5, w.Realm >= Realm.Soul ? SoulQi : w.Realm == Realm.Core ? GoldQi : JadeQi);
                    bits.Burst(w.Realm >= Realm.Core ? Bit.Gold : Bit.Qi, 60, at + Vector2.up * Body, 4, 1.4f, 0.14f);
                    boltFlash = 1;
                    break;
            }
        }

        void Wave(Vector2 at, float size, Color c) { burstAt = at; burstSize = size; burstColor = c; burstAge = 0; }

        void Lightning(Vector2 at)
        {
            boltFlash = 1;
            shake = Mathf.Max(shake, 0.12f);
            bits.Burst(Bit.Spark, 16, at + Vector2.up * 0.1f, 3, 0.45f, 0.1f);
            for (int n = 0; n < 2; n++) // the stroke and one branch
            {
                Fork f = forks[nextFork];
                nextFork = (nextFork + 1) % Forks;
                f.Age = n * 0.04f;
                float drift = bits.Range(-1.6f, 1.6f);
                for (int i = 0; i < f.Points.Length; i++)
                {
                    float k = i / (f.Points.Length - 1f);
                    float off = i == 0 ? 0 : bits.Range(-0.3f, 0.3f) + drift * k * (n + 1);
                    f.Points[i] = at + new Vector2(off, k * 9);
                }
            }
        }

        /// <summary>How high the player still is above the ground after coming over on the sword.</summary>
        float Aloft => flight * flight * 3.2f;

        void ShowQi(World w, float dt)
        {
            float step = Time.unscaledDeltaTime;
            storm = Mathf.MoveTowards(storm, w.Storming || w.KinStorm != null ? 1 : 0, dt * 1.2f);
            boltFlash = Mathf.Max(0, boltFlash - step * 5);
            flight = Mathf.MoveTowards(flight, w.Riding ? RideHigh : 0, dt / (w.Riding ? 0.5f : 1.1f));
            Color day = Color.Lerp(BaseSky(), StormSky, storm * (Heavy ? 1 : 0.4f));
            if (w.InLand) day = Color.Lerp(day, VeinSky, gaze * (Heavy ? 0.6f : 0.35f));
            day = Color.Lerp(day, SoulSky, outside * (Heavy ? 0.55f : 0.3f));
            sky.color = Color.Lerp(day, new Color(0.95f, 0.95f, 1.1f), boltFlash * (Heavy ? 0.7f : 0.25f)); // never full white, for the eyes

            if (w.Riding) onFish = w.Astride != null;
            mount.enabled = flight > 0 && !onFish;
            if (mount.enabled)
            {
                mount.transform.localPosition = playerAt + new Vector2(0, Aloft - 0.02f);
                mount.sortingOrder = w.Riding ? OrderAt(0) : OrderAt(playerAt.y) - 1;
                if (Mathf.Abs(w.PlayerFacing.X) > 0.1f) mount.flipX = w.PlayerFacing.X < 0;
                if (dt > 0) bits.Spawn(Bit.Qi, playerAt + new Vector2(bits.Range(-0.5f, 0.5f), Aloft), new Vector2(bits.Range(-0.4f, 0.4f), 0.8f), 0.5f, 0.1f);
            }

            ShowCurrents(w, dt);
            ShowBody(w, dt);
            ShowWaves(w);
            ShowStorm(w, dt);
            ShowShade(w, dt);

            burstAge += dt;
            float b = burstAge / 0.45f;
            if (b < 1) Lines.Ellipse(burst, burstAt + Vector2.up * 0.1f, burstSize * Mathf.Sqrt(b), burstSize * Mathf.Sqrt(b), 0.16f * (1 - b) + 0.02f, new Color(burstColor.r, burstColor.g, burstColor.b, 1 - b));
            else burst.enabled = false;
        }

        void ShowCurrents(World w, float dt)
        {
            currentRing.enabled = false;
            if (w.Way == null || w.OnRiver) return;
            List<Core.Vec2> spots = w.CurrentsHere;
            float r = w.Way.CurrentRadius;
            for (currentFlow += dt; currentFlow > 0.07f; currentFlow -= 0.07f)
                foreach (Core.Vec2 s in spots)
                {
                    float a = bits.Range(0, Mathf.PI * 2), d = r * Mathf.Sqrt(bits.Range(0, 1));
                    bits.Spawn(Bit.Qi, s.ToUnity() + Turn(a) * d, new Vector2(bits.Range(-0.08f, 0.08f), bits.Range(0.5f, 1.1f)), bits.Range(0.8f, 1.5f), bits.Range(0.05f, 0.11f));
                }
            foreach (Core.Vec2 s in spots)
                if (Core.Vec2.Distance(s, w.PlayerPos) < r + 1.5f)
                    Lines.Ellipse(currentRing, s.ToUnity(), r, r, 0.03f, new Color(JadeQi.r, JadeQi.g, JadeQi.b, w.InCurrent ? 0.55f : 0.25f));
        }

        void ShowBody(World w, float dt)
        {
            if (w.Drawing)
                for (qiFlow += dt; qiFlow > 0.025f; qiFlow -= 0.025f)
                {
                    Vector2 off = Turn(bits.Range(0, Mathf.PI * 2)) * bits.Range(0.9f, 1.7f), to = playerAt + Vector2.up * 0.7f;
                    bits.Spawn(Bit.Qi, to + off, -off / 0.55f, 0.55f, w.InCurrent ? 0.14f : 0.09f);
                }

            bool edge = w.Circuit == Circuit.Edge;
            aura.enabled = auraHigh.enabled = false;
            if (w.HasCircuit && w.PlayerAlive && flight <= 0)
            {
                float beat = 0.5f + 0.5f * Mathf.Sin(time * 2.4f);
                Color c = edge ? JadeQi : ShellQi;
                c.a = 0.35f + 0.25f * beat;
                Lines.Ellipse(aura, playerAt, 0.5f + 0.04f * beat, 0.21f + 0.02f * beat, edge ? 0.03f : 0.05f, c);
                if (!edge && w.QiMilli >= 1000) { c.a = 0.28f + 0.18f * beat; Lines.Ellipse(auraHigh, playerAt + Vector2.up * 0.82f, 0.62f, 1.02f, 0.045f, c); }
            }

            // Two beads run the circuit; after the core there is one for every breath held back.
            int count = !w.PlayerAlive || !w.HasCircuit ? 0 : w.HasCore ? 2 + w.Charge : 2;
            for (int i = 0; i < beads.Length; i++)
            {
                bool on = i < count;
                beads[i].enabled = on;
                if (!on) continue;
                bool gold = i >= 2;
                float a = gold ? time * 2.2f + (i - 2) * Mathf.PI * 2 / Mathf.Max(1, w.Charge) : time * 4 + i * Mathf.PI, wide = gold ? 0.72f : 0.46f;
                beads[i].transform.localPosition = playerAt + new Vector2(Mathf.Cos(a) * wide, Aloft + (gold ? 0.95f : 0.65f) + Mathf.Sin(a) * wide * 0.38f);
                beads[i].transform.localScale = Vector3.one * (gold ? 0.17f : 0.09f);
                beads[i].color = gold ? GoldQi : edge ? JadeQi : ShellQi;
                beads[i].sortingOrder = OrderAt(playerAt.y) + (Mathf.Sin(a) > 0 ? -1 : 2);
            }
        }

        void ShowWaves(World w)
        {
            for (int i = 0; i < MostWaves; i++)
            {
                bool on = i < w.Waves.Count;
                waves[i].enabled = on;
                if (!on) continue;
                QiWave v = w.Waves[i];
                float aim = AngleOf(v.Direction), fade = 1 - v.Travelled / w.Way.WaveRange;
                Vector2 centre = v.Position.ToUnity() + Vector2.up * 0.5f - Turn(aim) * 0.5f;
                for (int k = 0; k < arc.Length; k++) arc[k] = centre + Turn(aim + Mathf.Lerp(-0.95f, 0.95f, k / (arc.Length - 1f))) * 0.75f;
                waves[i].positionCount = arc.Length;
                waves[i].SetPositions(arc);
                waves[i].widthCurve = Bow;
                waves[i].widthMultiplier = 0.17f;
                waves[i].startColor = waves[i].endColor = new Color(0.80f, 1, 0.95f, 0.35f + 0.6f * fade);
            }
        }

        static readonly AnimationCurve Bow = new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.5f, 1), new Keyframe(1, 0));

        void ShowStorm(World w, float dt)
        {
            for (int i = 0; i < MostBolts; i++)
            {
                bool on = i < w.Bolts.Count;
                boltEdge[i].enabled = boltDone[i].enabled = on;
                if (!on) continue;
                Bolt b = w.Bolts[i];
                float r = w.Way.BoltRadius, left = Mathf.Clamp01((b.StrikeMs - w.TimeMs) / (float)(w.Way.MarkMs + (b.Size == BoltSize.Plain ? 0 : w.Terrain.GreatWarnMs)));
                if (b.Size == BoltSize.Great) r = w.RadiusOf(b);
                if (b.Size == BoltSize.Last) // nowhere to go from this one: the whole sky closes in on whoever stands there
                {
                    Lines.Ellipse(boltEdge[i], playerAt, 0.7f + 6.5f * left, 0.7f + 6.5f * left, 0.16f, b.Locked ? new Color(1, 0.97f, 0.88f) : Violet);
                    Lines.Ellipse(boltDone[i], playerAt, 0.7f + 4 * left, 0.7f + 4 * left, 0.08f, new Color(Violet.r, Violet.g, Violet.b, 0.8f));
                    if (dt > 0 && bits.Range(0, 1) < 0.5f) { float a = bits.Range(0, Mathf.PI * 2); bits.Spawn(Bit.Spark, playerAt + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (0.7f + 6.5f * left), new Vector2(-Mathf.Cos(a), -Mathf.Sin(a)) * 2, 0.5f, 0.14f); }
                    continue;
                }
                // Same promise as every other blow: orange still moves, white is where it falls.
                Lines.Ellipse(boltEdge[i], b.Position.ToUnity(), r, r, b.Locked ? 0.075f : 0.045f, b.Locked ? new Color(1, 0.97f, 0.88f) : new Color(1, 0.70f, 0.30f));
                Lines.Ellipse(boltDone[i], b.Position.ToUnity(), r * (1 - left) + 0.02f, r * (1 - left) + 0.02f, 0.05f, new Color(1, 0.56f, 0.22f, 0.8f));
            }
            for (int i = 0; i < MostSparks; i++)
            {
                bool on = i < w.Sparks.Count;
                sparkGlow[i].enabled = on;
                if (!on) { sparkRing[i].enabled = false; continue; }
                Spark s = w.Sparks[i];
                float left = Mathf.Clamp01((s.GoneMs - w.TimeMs) / (float)w.Way.SparkMs), taken = s.TakenMs / (float)w.Way.SparkTakeMs;
                Vector2 at = s.Position.ToUnity();
                sparkGlow[i].transform.localPosition = at;
                sparkGlow[i].transform.localScale = Vector3.one * (0.7f + 0.1f * Mathf.Sin(time * 17 + i));
                sparkGlow[i].color = new Color(Violet.r, Violet.g, Violet.b, 0.25f + 0.55f * left);
                if (dt > 0 && bits.Range(0, 1) < 0.3f) bits.Spawn(Bit.Qi, at + new Vector2(bits.Range(-0.4f, 0.4f), 0), new Vector2(0, 1.2f), 0.5f, 0.08f);
                if (taken > 0) Lines.Ellipse(sparkRing[i], at, 0.5f, 0.5f, 0.06f, Violet, Mathf.Clamp(taken, 0.03f, 0.999f));
                else sparkRing[i].enabled = false;
            }
            foreach (Fork f in forks)
            {
                f.Age += dt;
                float k = 1 - f.Age / 0.26f;
                f.Line.enabled = k > 0;
                if (k <= 0) continue;
                f.Line.positionCount = f.Points.Length;
                f.Line.SetPositions(f.Points);
                f.Line.startWidth = 0.16f * k;
                f.Line.endWidth = 0.05f * k;
                f.Line.startColor = new Color(1, 1, 1, k);
                f.Line.endColor = new Color(Violet.r, Violet.g, Violet.b, k);
            }
        }

        void ShowShade(World w, float dt)
        {
            bool thief = w.Foe != null && w.Foe.Id == World.Bandit, met = w.Foe != null && w.Foe.Id.StartsWith(World.RoadFoe, System.StringComparison.Ordinal), stage = w.ArenaFoe != null, rival = w.RivalId != null || thief || met || stage, here = w.ShadeHere && (rival || w.Foe.Id == "shade" || w.Foe.Id == "mirror"), came = here && !shade.gameObject.activeSelf;
            if (shade.gameObject.activeSelf != here) shade.gameObject.SetActive(here);
            if (!here) return;
            Look wears = stage ? EntrantLook(w, w.ArenaFoe.Id) : met ? DressOf(w, w.RoadFighter) : thief ? Wardrobe.Bandit : rival ? Wardrobe.Person(w, w.RivalId) : default;
            shade.Dress(rival ? wears : w.ShadeOf == "duelist" ? Wardrobe.Duelist : w.ShadeOf == "lender" ? Wardrobe.Lender : Wardrobe.Player(flow.Catalog, flow.Session.Appearance, w));
            Vector2 at = w.ShadePos.ToUnity();
            if (came) lastShade = at;
            float gone = Vector2.Distance(at, lastShade);
            strideShade += gone * 4.2f;
            lastShade = at;
            float aim = AngleOf(w.ShadeFacing);
            var p = new Pose { Facing = FigureRig.FacingOf(w.ShadeFacing.ToUnity()), Stride = strideShade, Moving = w.Shade == ShadePhase.Chase && gone > 1e-4f, Time = time, HasBlade = !rival || wears.Weapon != null, Reaching = rival && w.Foe.Move != "cut" && w.Shade == ShadePhase.Telegraph };
            Swing.Pose(ref p, aim, w.Shade == ShadePhase.Telegraph ? Mathf.Min(1, w.ShadeElapsedMs / 300f) : -1, w.Shade == ShadePhase.Recover && strikeAge < 0.5f ? strikeAge / 0.14f : -1);
            shade.Show(at, OrderAt(at.y), p);
            shade.Tint(rival ? Color.white : w.Foe.Id == "mirror" ? new Color(0.72f, 0.80f, 1, 0.8f) : new Color(0.20f, 0.17f, 0.30f, 0.86f));
            if (dt > 0 && !rival) bits.Spawn(Bit.Shade, at + new Vector2(bits.Range(-0.3f, 0.3f), bits.Range(0, 1.3f)), new Vector2(0, bits.Range(0.3f, 0.8f)), 0.7f, 0.3f);
        }
    }
}
