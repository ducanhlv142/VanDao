using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The later kinds: what each does while it is being won over, somebody on the back of one, and lightning meant for a beast. Reads the world, changes nothing.</summary>
    public sealed partial class StageView
    {
        const int KinBolts = 4;
        static readonly Color BreathJade = new Color(0.52f, 0.92f, 0.70f), TrustRose = new Color(1, 0.62f, 0.60f);
        /// <summary>From its feet to the highest thing on its back, for a turtle that lies the wrong way up, by age.</summary>
        static readonly float[] TurtleTall = { 0.48f, 1.02f, 1.26f, 1.45f };

        readonly LineRenderer[] kinEdge = new LineRenderer[KinBolts], kinDone = new LineRenderer[KinBolts];
        LineRenderer kinArrow, kinPath, kinRing;
        SpriteRenderer kinPool;
        float burstAt01 = 9, burstLong = 1;
        bool onFish;
        readonly Vector3[] chevron = new Vector3[5];

        void MakeKin(Transform fx)
        {
            for (int i = 0; i < KinBolts; i++) { kinDone[i] = Lines.Make("Beast bolt closing", fx, bank.flat, DangerEdgeOrder, true); kinEdge[i] = Lines.Make("Beast bolt edge", fx, bank.flat, DangerEdgeOrder + 1, true); }
            kinArrow = Lines.Make("Beast arrow", fx, bank.flat, ArcOrder + 1, false);
            kinPath = Lines.Make("Beast path", fx, bank.flat, DangerFillOrder, false);
            kinRing = Lines.Make("Beast breath", fx, bank.flat, ShadowOrder + 2, true);
            kinPool = bank.Make("beast_pool", fx, StainOrder + 2, false);
        }

        void HideKin()
        {
            foreach (LineRenderer l in kinEdge) l.enabled = false;
            foreach (LineRenderer l in kinDone) l.enabled = false;
            kinArrow.enabled = kinPath.enabled = kinRing.enabled = kinPool.enabled = false;
            burstAt01 = 9;
        }

        void KinEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.TameStep: Wave(at, 1.1f, PerkGold); bits.Burst(Bit.Gold, 10, at + Vector2.up * 0.6f, 1.6f, 0.5f, 0.09f); break;
                case EventKind.TameSlip: Wave(at, 0.9f, WatchRed); bits.Burst(Bit.Mist, 10, at + Vector2.up * 0.2f, 1.6f, 0.4f, 0.16f); break;
                case EventKind.TameAnswer: Wave(at, 0.5f, e.Tag == "yes" ? BreathJade : WatchRed); break;
                case EventKind.BeastTrusts: Wave(at, 1.8f, TrustRose); bits.Burst(Bit.Gold, 18, at + Vector2.up * 0.6f, 1.4f, 1, 0.1f); break;
                case EventKind.BeastShields: Wave(at, 2.6f, Color.white); bits.Burst(Bit.Spark, 24, at + Vector2.up * 0.5f, 3.4f, 0.5f, 0.12f); Hit(0.12f, 0.2f); break;
                case EventKind.BeastMends: Wave(at, 1.6f, BreathJade); bits.Burst(Bit.Qi, 24, at + Vector2.up * 0.3f, 1.3f, 1, 0.12f); break;
                case EventKind.KinStormCame: Wave(at, 4, Violet); break;
                case EventKind.KinBoltTaken: bits.Burst(Bit.Spark, 20, playerAt + Vector2.up * Body, 2.6f, 0.4f, 0.12f); if (e.Tag == "beast") Wave(playerAt, 1.4f, PerkGold); Hit(0.05f, 0.12f); break;
                case EventKind.KinBoltHurt: bits.Burst(Bit.Shade, 16, at + Vector2.up * 0.4f, 1.8f, 0.5f, 0.2f); Hit(0.05f, 0.1f); break;
                case EventKind.KinStormEnded:
                    if (e.Amount == 0) { bits.Burst(Bit.Mist, 24, at + Vector2.up * 0.3f, 2, 0.8f, 0.24f); break; }
                    Wave(at, 5, GoldQi); bits.Burst(Bit.Gold, 60, at + Vector2.up * 0.6f, 4, 1.4f, 0.14f); boltFlash = 1; break;
                case EventKind.SteedMounted: Wave(at, 1.2f, PerkGold); bits.Burst(Bit.Mist, 10, at + Vector2.up * 0.1f, 1.4f, 0.4f, 0.16f); break;
                case EventKind.SteedLeft: bits.Burst(Bit.Mist, e.Tag == "hit" ? 20 : 8, at + Vector2.up * 0.1f, e.Tag == "hit" ? 2.4f : 1.2f, 0.4f, 0.17f); break;
                case EventKind.SteedBurst: burstAt01 = 0; burstLong = Mathf.Max(0.05f, e.Amount / 1000f); bits.Burst(Bit.Mist, 14, at + Vector2.up * (0.1f + Aloft), 2.2f, 0.4f, 0.18f); break;
            }
        }

        // ---- somebody on its back ----

        /// <summary>Whoever the player sits on, tame or not, as a kind and an age; or nothing.</summary>
        bool Sits(World w, out string kind, out int age)
        {
            kind = w.Astride != null ? w.Astride.Def.Id : w.OnWild ? w.Wild.Def.Id : null;
            age = w.Astride != null ? w.StageOf(w.Astride) : w.WildAge;
            return kind != null;
        }

        /// <summary>A deer goes over things, and the one on it goes along.</summary>
        float LeapHigh(World w) => w.Bursting && w.Astride.Def.Steed.Burst == BurstKind.Leap ? Mathf.Sin(Mathf.Clamp01(burstAt01 / burstLong) * Mathf.PI) * 1.1f : 0;
        float BuckHigh(World w) => w.OnWild && w.Wild.Mood == WildMood.Hop ? Mathf.Abs(Mathf.Sin(time * 11)) * 0.28f : 0;

        /// <summary>From the player's place on the ground to where their feet are drawn.</summary>
        Vector2 SeatedAt(World w)
        {
            if (!Sits(w, out string kind, out int age)) return Vector2.zero;
            float jog = w.PlayerMoving && !w.Riding ? Mathf.Abs(Mathf.Sin(stridePlayer * 1.3f)) * 0.05f : 0;
            return new Vector2(Mounts.SeatOf(kind) * (SteedLeft ? -1 : 1), Mounts.LiftOf(kind, age) + LeapHigh(w) + BuckHigh(w) + jog);
        }

        bool SteedLeft => (flow.World.OnWild ? wildPelt : allyPelt).Left;

        /// <summary>How somebody sits, over whatever pose they had.</summary>
        void PoseSeat(World w, ref Pose p)
        {
            if (!Sits(w, out string kind, out _)) return;
            p.Moving = p.HasBlade = false;
            p.Facing = SteedLeft ? Facing.Left : Facing.Right;
            if (w.OnWild) { p.Reaching = true; p.Lean = w.Wild.Mood == WildMood.Hop ? Mathf.Sin(time * 11) * 9 : 0; }
            else if (w.PlayerMoving && !Mounts.Stands(kind)) p.Lean = (SteedLeft ? -1 : 1) * (w.Bursting ? 10 : 4);
        }

        void DrawSteed(World w, Pelt p, string kind, int age, Core.Vec2 facing, float dt)
        {
            bool moving = w.PlayerMoving || w.Riding || w.OnWild && w.Wild.Moving, shell = w.Bursting && w.Astride.Def.Steed.Burst == BurstKind.Shell, leap = LeapHigh(w) > 0.01f, slow = kind == CompanionsDef.Turtle;
            if (Mathf.Abs(facing.X) > 0.25f || !p.Shown) p.Left = facing.X < 0;
            p.At = playerAt; p.Shown = true;
            p.Step += moving ? dt * (w.Bursting ? 13 : slow ? 5 : w.Riding ? 4 : 8) : 0;
            string pose = shell ? "act" : leap ? "run_0" : w.OnWild ? w.Wild.Mood == WildMood.Hop ? (int)(time * 7) % 2 == 0 ? "act" : "run_1" : "sit" : moving ? "run_" + (int)p.Step % 2 : "sit";
            float lift = Aloft + LeapHigh(w) + BuckHigh(w) - (slow ? 0 : SunkBy(w));
            Put(p.View, "beast_" + kind + "_" + age + "_" + pose, playerAt + Vector2.up * lift, (w.Riding ? OrderAt(0) + 1 : OrderAt(playerAt.y)) - 1, p.Left);
            p.View.flipY = false;
            p.View.color = Color.white;
            p.Shade.enabled = false; // the one on its back has a shadow already
            if (moving && !w.Riding && w.PlayerMoving && dt > 0 && bits.Range(0, 1) < (w.Bursting ? 0.7f : 0.12f)) bits.Spawn(w.AtCoast && w.Depth > 0.03f ? Bit.Splash : Bit.Mist, playerAt + new Vector2(bits.Range(-0.6f, 0.6f), 0.05f), new Vector2(0, 0.6f), 0.4f, 0.12f);
            if (w.Riding && dt > 0 && bits.Range(0, 1) < 0.35f) bits.Spawn(Bit.Mist, playerAt + new Vector2(bits.Range(-0.9f, 0.9f), Aloft), new Vector2(p.Left ? 0.6f : -0.6f, 0.1f), 0.7f, 0.2f);
        }

        // ---- being won over ----

        /// <summary>Points one of the four ways.</summary>
        void Arrow(Vector2 at, int way, Color c)
        {
            Vector2 on = World.FourWays[way].ToUnity(), side = new Vector2(-on.y, on.x), tip = at + on * 1.25f;
            chevron[0] = at + on * 0.55f; chevron[1] = tip; chevron[2] = tip - on * 0.32f + side * 0.28f; chevron[3] = tip; chevron[4] = tip - on * 0.32f - side * 0.28f;
            kinArrow.enabled = true; kinArrow.positionCount = 5; kinArrow.SetPositions(chevron); kinArrow.startWidth = kinArrow.endWidth = 0.1f; kinArrow.startColor = kinArrow.endColor = c;
        }

        void ShowLaterWild(World w, Wildling b, float dt)
        {
            Vector2 at = b.Position.ToUnity();
            float since = (w.TimeMs - b.MoodFromMs) / 1000f;
            string id = b.Def.Id;
            int age = w.WildAge;
            KinDef kin = w.Beasts.Kin;
            if (w.OnWild)
            {
                DrawSteed(w, wildPelt, id, age, b.Facing, dt);
                // The arrow is where to lean, not where it throws.
                if (b.Mood == WildMood.Hop && b.Way >= 0) Arrow(playerAt + Vector2.up * 0.9f, (b.Way + 2) % 4, PerkGold);
                Lines.Ellipse(kinRing, playerAt, 0.9f, 0.4f, 0.06f, Inked(PerkGold, 0.8f), Mathf.Clamp(b.Score / (float)kin.BuckHits, 0.02f, 0.999f));
                return;
            }
            string pose = null;
            float lift = 0;
            switch (b.Def.Bond)
            {
                case BondKind.Breathe: if (b.Engaged && b.Mood == WildMood.Play) pose = "act"; break;
                case BondKind.Chase: if (b.Mood == WildMood.Hop) { pose = "act"; lift = Mathf.Sin(Mathf.Clamp01(since / 0.42f) * Mathf.PI) * 0.9f; } break;
                case BondKind.Echo: if (b.Engaged && b.Mood == WildMood.Hop) pose = "act"; break;
                case BondKind.Dodge: if (b.Engaged && (b.Mood == WildMood.Perk || b.Mood == WildMood.Hop)) pose = "act"; break;
                case BondKind.Swim: lift = Mathf.Max(0.9f, Aloft); break;
            }
            bool upside = b.Def.Bond == BondKind.Push;
            if (upside) { pose = "walk_" + (int)(time * (b.Engaged ? 6 : 2)) % 2; lift = TurtleTall[age]; }
            Draw(wildPelt, id, age, pose, at + b.Lean.ToUnity(), b.Facing, b.Moving, lift, dt);
            wildPelt.View.flipY = upside;
            if (b.Def.Bond == BondKind.Swim && w.Riding) { wildPelt.View.sortingOrder = OrderAt(0) + (at.y < playerAt.y ? 4 : -2); wildPelt.Shade.enabled = !w.OverVoid; }
            if (upside && b.Thrown && (b.Engaged || Vector2.Distance(at, playerAt) < w.Beasts.WaryAt)) { Put(kinPool, "beast_pool", b.Mark.ToUnity(), StainOrder + 2); if (b.Engaged) Lines.Ellipse(kinRing, b.Mark.ToUnity(), 0.95f + 0.06f * Mathf.Sin(time * 5), 0.5f + 0.03f * Mathf.Sin(time * 5), 0.05f, PerkGold); }
            if (!b.Engaged) return;
            switch (b.Def.Bond)
            {
                case BondKind.Breathe:
                {
                    // It fills while the toad draws in and empties while it lets go. Green when both do the same.
                    bool drawsIn = b.Mood == WildMood.Play;
                    float k = Mathf.Clamp01(since * 1000 / (drawsIn ? kin.InMs : kin.OutMs)), r = Mathf.Lerp(0.6f, 1.7f, drawsIn ? k : 1 - k);
                    Lines.Ellipse(kinRing, at, r, r * 0.5f, 0.09f, w.Drawing == drawsIn ? BreathJade : PerkGold);
                    Lines.Ellipse(peltRing, at, 1.7f, 0.85f, 0.03f, Inked(PerkGold, 0.4f));
                    break;
                }
                case BondKind.Chase:
                    if (b.Mood == WildMood.Halt) Lines.Ellipse(peltRing, at, 0.7f, 0.34f, 0.08f, PerkGold); // out of breath: now
                    break;
                case BondKind.Echo:
                    if (b.Mood == WildMood.Hop && b.Way >= 0 && b.Way < b.Calls.Count) Arrow(at + Vector2.up * 0.8f, b.Calls[b.Way], PerkGold);
                    else if (b.Mood == WildMood.Watch) Lines.Ellipse(kinRing, playerAt, 0.8f, 0.38f, 0.07f, BreathJade, Mathf.Clamp(1 - since * 1000 / kin.EchoWaitMs, 0.02f, 0.999f)); // your turn
                    break;
                case BondKind.Dodge:
                    if (b.Mood != WildMood.Perk) break;
                    {
                        bool locked = since * 1000 > kin.LockMs;
                        kinPath.enabled = true; kinPath.positionCount = 2; kinPath.SetPosition(0, b.HopFrom.ToUnity()); kinPath.SetPosition(1, b.HopTo.ToUnity());
                        kinPath.startWidth = kinPath.endWidth = kin.RollWide * 2; kinPath.startColor = kinPath.endColor = locked ? new Color(1, 0.97f, 0.88f, 0.38f) : new Color(1, 0.70f, 0.30f, 0.22f);
                    }
                    break;
                case BondKind.Swim:
                {
                    float far = Vector2.Distance(at, playerAt);
                    bool near = far < kin.SwimNear, late = far > kin.SwimFar;
                    Vector2 up = Vector2.up * Aloft;
                    Lines.Ellipse(peltRing, at + up, kin.SwimFar, kin.SwimFar, 0.03f, Inked(late ? WatchRed : PerkGold, 0.45f));
                    float share = Mathf.Clamp01(b.Score / (float)kin.SwimMs);
                    if (share > 0.03f) Lines.Ellipse(trailRing, playerAt + up, 0.7f, 0.33f, 0.08f, Inked(near || late ? WatchRed : PerkGold, 0.9f), Mathf.Min(share, 0.99f));
                    break;
                }
            }
        }

        /// <summary>Gold is where it falls on the beast unless somebody stands there. Red is meant for the player.</summary>
        void ShowKinStorm(World w, float dt)
        {
            KinTrial t = w.KinStorm;
            for (int i = 0; i < KinBolts; i++)
            {
                bool on = t != null && i < t.Bolts.Count;
                kinEdge[i].enabled = kinDone[i].enabled = on;
                if (!on) continue;
                KinBolt b = t.Bolts[i];
                float r = w.Beasts.Kin.BoltReach, left = Mathf.Clamp01((b.StrikeMs - w.TimeMs) / (float)w.Beasts.Kin.BoltWarnMs);
                Color c = b.AtPlayer ? WatchRed : PerkGold;
                bool under = !b.AtPlayer && Vector2.Distance(playerAt, b.At.ToUnity()) <= r;
                Lines.Ellipse(kinEdge[i], b.At.ToUnity(), r, r, under ? 0.1f : 0.06f, under ? Color.white : c);
                Lines.Ellipse(kinDone[i], b.At.ToUnity(), r * (1 - left) + 0.02f, r * (1 - left) + 0.02f, 0.05f, Inked(c, 0.8f));
            }
            if (t == null) return;
            Lines.Ellipse(kinRing, t.At.ToUnity(), 0.8f, 0.4f, 0.05f, Inked(t.Hits + 1 >= w.Beasts.Kin.BoltHits ? WatchRed : Violet, 0.8f));
            if (dt > 0 && bits.Range(0, 1) < 0.3f) bits.Spawn(Bit.Qi, t.At.ToUnity() + new Vector2(bits.Range(-0.6f, 0.6f), 0.1f), new Vector2(0, 1), 0.7f, 0.1f);
        }
    }
}
