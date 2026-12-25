using System;
using VanDao.Core;

// No UnityEngine in this file: Tools/ArtGen compiles it too, so a drawn sheet shows exactly the poses the game shows.
namespace VanDao
{
    public enum Facing { Front, Back, Left, Right }

    /// <summary>What someone does with their hands while nothing happens. It is most of what a silhouette says about them.</summary>
    public enum Habit { Plain, Scabbard, Looming, Pole, Folded, Strap, Akimbo }

    /// <summary>What a skin colour does to the palest skin, channel by channel.</summary>
    public struct Tone { public float R, G, B; public Tone(float r, float g, float b) { R = r; G = g; B = b; } }

    /// <summary>Which sprites a person wears and how they are built. Holds nothing that affects a fight.</summary>
    public struct Look
    {
        public string Body;      // sprite prefix, e.g. player_wide; a body with a drape sprite has open sleeves
        public string Face;      // sprite prefix of a face of its own, or null when the head belongs to the body
        public string Cut;       // added to the body for torso and skirt, "_f" for a woman's cut, or null
        public Tone? Skin;       // darkens head and hands drawn in the palest skin; the eyes lie on top and keep their white
        public string Hair;      // sprite prefix; long hair, a tail and a knot are worn when they exist
        public string Pack;      // carried on the back, or null
        public bool Hat, Pole, Scabbard;
        public string Weapon;    // sword, dao or null
        public float Stance;     // half distance between the feet, figure pixels
        public float Broad;      // shoulder width, 1 for most people
        public float Tall;       // body length without the head, 1 for most people
        public float Girth, Limbs; // how much wider than drawn the trunk and the limbs are, 0 for as drawn
        public float Hips, Back;  // height of the belt and length of the back in figure pixels, 0 for the usual 56 and 33
        public Habit Habit;
        public bool Painted;     // cut from a painting: limbs have a front and a back edge, and the long hair a side view
    }

    /// <summary>What the body is doing this frame. Angles are world radians. Twist runs from -1, wound up, to 1, blow delivered.</summary>
    public struct Pose
    {
        public Facing Facing;
        public float Stride, Time, BladeAngle, Lean, Fallen, Twist;
        public bool Moving, HasBlade, Reaching, Tending, Flash;
        public int Wounds;
    }

    public enum Slot
    {
        Pack, HairLong, Tail, Pole, Scabbard, SkirtFar, LegL, BootL, LegR, BootR, Skirt, Torso, Wound0, Wound1, Wound2,
        ArmL, DrapeL, HandL, ArmR, DrapeR, Weapon, HandR, Head, Eyes, Hair, Knot, Hat, Count
    }

    /// <summary>Where a stiff part goes. Degrees turn anticlockwise on screen.</summary>
    public struct Placed { public float X, Y, Degrees, ScaleX, ScaleY; }

    /// <summary>
    /// One body: joints, bending limbs and swinging cloth. Figure pixels, 84 per unit, y down, origin between the feet.
    /// An arm or a leg is one picture bent along a curve, so there is no seam at the elbow or the knee.
    /// The right hand always holds the weapon; only the layer order and the joint positions change with facing.
    /// </summary>
    public sealed class Puppet
    {
        public const float Upper = 19, Fore = 20, Thigh = 26, Shin = 26; // lengths the limb pictures are drawn at
        const float Round = 11; // how far from the elbow the curve starts

        // Far to near.
        static readonly Slot[] FrontOrder = { Slot.Pack, Slot.HairLong, Slot.Tail, Slot.SkirtFar, Slot.LegL, Slot.BootL, Slot.LegR, Slot.BootR, Slot.Skirt, Slot.Torso, Slot.Wound0, Slot.Wound1, Slot.Wound2, Slot.Scabbard, Slot.Pole, Slot.ArmL, Slot.DrapeL, Slot.HandL, Slot.ArmR, Slot.DrapeR, Slot.Weapon, Slot.HandR, Slot.Head, Slot.Eyes, Slot.Hair, Slot.Knot, Slot.Hat };
        static readonly Slot[] BackOrder = { Slot.Weapon, Slot.HandR, Slot.DrapeR, Slot.ArmR, Slot.HandL, Slot.DrapeL, Slot.ArmL, Slot.SkirtFar, Slot.LegL, Slot.BootL, Slot.LegR, Slot.BootR, Slot.Skirt, Slot.Torso, Slot.Wound0, Slot.Wound1, Slot.Wound2, Slot.Scabbard, Slot.Pole, Slot.Head, Slot.Eyes, Slot.HairLong, Slot.Tail, Slot.Hair, Slot.Pack, Slot.Knot, Slot.Hat };
        static readonly Slot[] RightOrder = { Slot.ArmL, Slot.DrapeL, Slot.HandL, Slot.Scabbard, Slot.Pack, Slot.Pole, Slot.SkirtFar, Slot.LegL, Slot.BootL, Slot.LegR, Slot.BootR, Slot.Skirt, Slot.Torso, Slot.Wound0, Slot.Wound1, Slot.Wound2, Slot.HairLong, Slot.Tail, Slot.Head, Slot.Eyes, Slot.Hair, Slot.Knot, Slot.Hat, Slot.ArmR, Slot.DrapeR, Slot.Weapon, Slot.HandR };
        static readonly Slot[] LeftOrder = { Slot.ArmR, Slot.DrapeR, Slot.Weapon, Slot.HandR, Slot.Pack, Slot.Pole, Slot.SkirtFar, Slot.LegR, Slot.BootR, Slot.LegL, Slot.BootL, Slot.Skirt, Slot.Torso, Slot.Wound0, Slot.Wound1, Slot.Wound2, Slot.Scabbard, Slot.HairLong, Slot.Tail, Slot.Head, Slot.Eyes, Slot.Hair, Slot.Knot, Slot.Hat, Slot.ArmL, Slot.DrapeL, Slot.HandL };

        public static Slot[] Order(Facing f) => f == Facing.Front ? FrontOrder : f == Facing.Back ? BackOrder : f == Facing.Right ? RightOrder : LeftOrder;

        /// <summary>Pictures that bend. The rest are stiff.</summary>
        public static bool Bends(Slot s) => s == Slot.ArmL || s == Slot.ArmR || s == Slot.LegL || s == Slot.LegR || s == Slot.Skirt || s == Slot.SkirtFar || s == Slot.HairLong || s == Slot.Tail || s == Slot.DrapeL || s == Slot.DrapeR;

        /// <summary>Parts only some people have; no picture means nothing is worn there.</summary>
        public static bool Optional(Slot s) => s == Slot.Eyes || s == Slot.HairLong || s == Slot.SkirtFar || s == Slot.Tail || s == Slot.Knot || s == Slot.DrapeL || s == Slot.DrapeR;

        public static string SpriteOf(Slot s, in Look k, Facing f)
        {
            bool side = f == Facing.Left || f == Facing.Right;
            string view = side ? "side" : f == Facing.Back ? "back" : "front";
            switch (s)
            {
                case Slot.Torso: return k.Body + k.Cut + "_torso_" + view;
                case Slot.Skirt: return k.Body + k.Cut + "_skirt_" + view;
                case Slot.SkirtFar: return k.Painted && side ? k.Body + "_skirt_far" : null;
                case Slot.Head: return !k.Painted ? (k.Face ?? k.Body) + "_head_" + view : f == Facing.Back ? null : k.Hair + "_head_" + view; // a painted face comes with its hair
                case Slot.Eyes: return k.Face == null || f == Facing.Back ? null : k.Face + "_eyes_" + view;
                case Slot.ArmL: case Slot.ArmR: return k.Body + (k.Painted && !side ? "_arm_front" : "_arm");
                case Slot.LegL: case Slot.LegR: return k.Body + (k.Painted && !side ? "_leg_front" : "_leg");
                case Slot.HandL: case Slot.HandR: return k.Body + "_hand";
                case Slot.DrapeL: case Slot.DrapeR: return k.Body + "_drape";
                case Slot.BootL: case Slot.BootR: return k.Body + (side ? "_boot_side" : k.Painted && f == Facing.Back ? "_boot_back" : "_boot_front");
                case Slot.Hair: return k.Painted && f == Facing.Front ? null : "hair_" + k.Hair + "_" + (f == Facing.Back ? "cap" : view);
                case Slot.HairLong: return "hair_" + k.Hair + (k.Painted && side ? "_long_side" : "_long");
                case Slot.Tail: return "hair_" + k.Hair + "_tail";
                case Slot.Knot: return k.Hat ? null : "hair_" + k.Hair + "_knot"; // a hat replaces the knot, taking it off brings it back
                case Slot.Pack: return k.Pack;
                case Slot.Hat: return k.Hat ? "hat" : null;
                case Slot.Pole: return k.Pole ? "pole" : null;
                case Slot.Weapon: return k.Weapon;
                case Slot.Scabbard: return k.Scabbard ? "scabbard" : null;
                default: return "wound";
            }
        }

        public static bool Flipped(Slot s, in Look k, Facing f)
        {
            if (k.Painted && f == Facing.Left && (Bends(s) || s == Slot.HandL || s == Slot.HandR)) return true;
            if (k.Painted && (s == Slot.BootL || s == Slot.ArmL || s == Slot.HandL) && f == Facing.Front) return true; // painted once, turned a little outwards
            if (k.Painted && (s == Slot.BootR || s == Slot.ArmR || s == Slot.HandR) && f == Facing.Back) return true;
            switch (s)
            {
                case Slot.Torso: case Slot.Skirt: case Slot.Head: case Slot.Eyes: case Slot.Hair: case Slot.BootL: case Slot.BootR: case Slot.Knot: return f == Facing.Left;
                case Slot.Tail: return f == Facing.Left || f == Facing.Front; // it streams behind, and to one side when seen from the front
                default: return false;
            }
        }

        // ---- the solved pose ----

        /// <summary>A bent picture: either two bones a-e-b with a rounded corner, or cloth hanging from a, turning from one angle to another.</summary>
        struct Curve { public Vec2 A, E, B; public float L1, L2, From, To, Length, Stretch, Widen; public bool Cloth; }

        public readonly Placed[] At = new Placed[(int)Slot.Count];
        readonly Curve[] curves = new Curve[(int)Slot.Count];

        struct Spring
        {
            public float X, V;
            public void Step(float target, float dt, float frequency, float damping)
            {
                for (; dt > 0; dt -= 1 / 120f)
                {
                    float h = Math.Min(dt, 1 / 120f);
                    V += ((target - X) * frequency * frequency - 2 * damping * frequency * V) * h;
                    X += V * h;
                }
            }
        }

        Spring hair, cloth, sleeve;
        Vec2 heldL, heldR;
        float limbs = 1, moving, twist, speed, lastTime, lastGround;
        Facing shown;
        bool fresh = true;

        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);
        static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
        static Vec2 Lerp(Vec2 a, Vec2 b, float t) => a + (b - a) * t;
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        const float Deg = 180f / (float)Math.PI;

        /// <summary>The next Solve starts from rest instead of swinging over from the last pose.</summary>
        public void Snap() => fresh = true;

        /// <summary>Where a point of a bending picture ends up. x and y are measured on the picture from its joint, y down.</summary>
        public Vec2 Bend(Slot slot, float x, float y)
        {
            ref Curve c = ref curves[(int)slot];
            x *= c.Widen;
            Vec2 at, along;
            if (c.Cloth)
            {
                y *= c.Stretch;
                float k = (c.To - c.From) / c.Length, a = c.From + k * Math.Max(0, y);
                at = y <= 0 || Math.Abs(k) < 1e-5f ? new Vec2(Sin(c.From) * y, Cos(c.From) * y) : new Vec2((Cos(c.From) - Cos(a)) / k, (Sin(a) - Sin(c.From)) / k);
                at += c.A;
                along = new Vec2(Sin(a), Cos(a));
            }
            else
            {
                Vec2 u = (c.E - c.A) * (1 / c.L1), v = (c.B - c.E) * (1 / c.L2);
                float t = Clamp((y - c.L1 + Round) / (2 * Round), 0, 1);
                if (t <= 0) { at = c.A + u * y; along = u; }
                else if (t >= 1) { at = c.E + v * (y - c.L1); along = v; }
                else
                {
                    Vec2 p0 = c.E - u * Round, p2 = c.E + v * Round;
                    at = Lerp(Lerp(p0, c.E, t), Lerp(c.E, p2, t), t);
                    along = Lerp(u, v, t);
                }
                along = along.NormalizedOr(new Vec2(0, 1));
            }
            return new Vec2(at.X + along.Y * x, at.Y - along.X * x);
        }

        void Put(Slot s, float x, float y, float degrees = 0, float sx = 1, float sy = 1) => At[(int)s] = new Placed { X = x, Y = y, Degrees = degrees, ScaleX = sx, ScaleY = sy };
        void Hang(Slot s, Vec2 from, float a0, float a1, float length, float stretch = 1, float widen = 1) => curves[(int)s] = new Curve { Cloth = true, A = from, From = a0, To = a1, Length = length, Stretch = stretch, Widen = widen };

        /// <summary>Two bones of fixed length from a towards b, the middle joint on the given side. Never folds tighter than cloth can. Returns where the end really is.</summary>
        Vec2 Limb(Slot s, Vec2 a, Vec2 b, float l1, float l2, float tall, Vec2 side)
        {
            float r1 = l1 * tall, r2 = l2 * tall;
            Vec2 d = b - a, u = d.NormalizedOr(new Vec2(0, 1));
            float len = Clamp(d.Length, (l1 + l2) * 0.62f * tall, r1 + r2 - 0.4f);
            float along = (r1 * r1 - r2 * r2 + len * len) / (2 * len), off = (float)Math.Sqrt(Math.Max(0, r1 * r1 - along * along));
            var n = new Vec2(-u.Y, u.X);
            if (Vec2.Dot(n, side) < 0) n = n * -1;
            b = a + u * len;
            curves[(int)s] = new Curve { A = a, E = a + u * along + n * off, B = b, L1 = l1, L2 = l2, Widen = limbs };
            return b;
        }

        /// <summary>Works out every joint. groundX is where the person stands, in units; hair and cloth trail behind its changes.</summary>
        public void Solve(in Pose p, in Look k, float groundX)
        {
            float tall = k.Tall > 0 ? k.Tall : 1, broad = k.Broad > 0 ? k.Broad : 1, girth = k.Girth > 0 ? k.Girth : 1;
            limbs = k.Limbs > 0 ? k.Limbs : 1;
            bool side = p.Facing == Facing.Left || p.Facing == Facing.Right, front = p.Facing == Facing.Front;
            float dir = p.Facing == Facing.Left ? -1 : 1, dt = Clamp(p.Time - lastTime, 0, 0.1f);
            if (fresh) { dt = 0; moving = p.Moving ? 1 : 0; twist = p.Twist; speed = 0; hair = cloth = sleeve = default; }
            else if (dt > 0)
            {
                speed += (Clamp((groundX - lastGround) / dt, -7, 7) - speed) * (1 - (float)Math.Exp(-20 * dt));
                moving += ((p.Moving ? 1 : 0) - moving) * (1 - (float)Math.Exp(-14 * dt));
                twist += (p.Twist - twist) * (1 - (float)Math.Exp(-30 * dt));
            }
            lastTime = p.Time;
            lastGround = groundX;

            float m = moving, idle = (1 - m) * (1 - p.Fallen), sin = Sin(p.Stride), cos = Cos(p.Stride), breath = Sin(p.Time * 2.1f), drift = Sin(p.Time * 0.63f);
            bool looming = k.Habit == Habit.Looming;

            // Weight rests on one leg; the shoulders tip the other way.
            float settle = side ? 0 : (front ? 1 : -1) * idle * (1.5f + 0.4f * drift);
            float lean = p.Lean + (side ? dir * (6 * m + 5 * twist + (looming ? 2 : 0)) : Cos(p.BladeAngle) * 4 * twist - settle * 0.9f + m * sin * 0.8f);
            var hip = new Vec2(settle + (side ? dir * 3 * twist : 0), -(k.Hips > 0 ? k.Hips : 56) * tall + 1.4f + idle * 0.3f * breath + m * (3.4f * sin * sin - 0.6f) + 2 * Math.Abs(twist));
            var chest = new Vec2(hip.X + lean, hip.Y - (k.Back > 0 ? k.Back : 33) * tall + 0.4f - 0.7f * breath * (1 - m) + (looming ? 1.2f : 0) + (front ? 1.5f : 0) * Math.Max(0, twist));
            var head = new Vec2(chest.X + lean * 0.3f + (side ? dir * (2 + (looming ? 2 : 0)) : settle * 0.35f), chest.Y - (k.Painted ? 22 : 20) + (looming ? 1.4f : 0) + m * 0.8f * cos * cos);
            float nod = side ? -dir * (1.5f * m + 3 * twist) + idle * drift : settle * 1.5f + idle * 1.2f * drift;
            float tip = (settle * 1.7f + (side ? 0 : m * sin * 3)) / Deg; // shoulder line

            // ---- arms ----
            float rx = (front ? -10.4f : p.Facing == Facing.Back ? 10.4f : 0) * broad;
            Vec2 Shoulder(float x) => side ? new Vec2(chest.X + x, chest.Y - 3 * tall) : new Vec2(chest.X + x * Cos(tip), chest.Y - 3 * tall + x * Sin(tip) + (looming ? 0.8f : 0));
            Vec2 shoulderR = Shoulder(side ? dir * (-1 - 2 * sin * m) : rx), shoulderL = Shoulder(side ? dir * (2 + 2 * sin * m) : -rx);
            Vec2 Loose(Vec2 shoulder, float ahead, float outward, bool armed)
            {
                float a = ahead * m * (armed ? 0.55f : 1);
                return side ? new Vec2(shoulder.X + dir * (4 + 15 * a + 2 * m), shoulder.Y + tall * (37 - 5 * m - 5 * Math.Abs(a)))
                    : new Vec2(shoulder.X + outward * (3 + (looming ? 2.5f : 0) - 3 * m * Math.Max(0, a)), shoulder.Y + tall * (38.4f - 1.2f * m - 5 * Math.Max(0, a)) + 0.4f * breath);
            }
            float outR = Math.Sign(rx), outL = -outR;
            Vec2 handR = Loose(shoulderR, -sin, outR, p.HasBlade), handL = Loose(shoulderL, sin, outL, false);
            Vec2 elbowR = side ? new Vec2(-dir, 0.2f) : new Vec2(outR, 0.1f), elbowL = side ? new Vec2(-dir, 0.2f) : new Vec2(outL, 0.1f);

            float bx = Cos(p.BladeAngle), by = -Sin(p.BladeAngle);
            if (p.HasBlade && p.Reaching)
            {
                handR = new Vec2(shoulderR.X + bx * 30, shoulderR.Y + 7 + by * 26);
                handL = new Vec2(shoulderL.X - bx * 10 + (side ? 0 : outL * 6), shoulderL.Y + 27 * tall);
            }
            else if (p.Tending)
            {
                float flicker = Sin(p.Time * 9) * 1.5f, reach = side ? dir : 0;
                handL = new Vec2(chest.X + reach * 20 - (side ? 0 : 5), chest.Y + 9 + flicker);
                handR = new Vec2(chest.X + reach * 22 + (side ? 0 : 7), chest.Y + 5 - flicker);
            }
            else if (idle > 0)
            {
                void Rest(ref Vec2 hand, float x, float y) => hand = Lerp(hand, new Vec2(x, y), idle);
                float h = hip.Y, c = chest.Y;
                switch (k.Habit)
                {
                    case Habit.Scabbard: if (front) Rest(ref handL, hip.X + 11.5f, h - 5); break;
                    case Habit.Pole: if (front) Rest(ref handL, 24, c + 17); break;
                    case Habit.Folded: Rest(ref handL, hip.X + (side ? dir * 9 : 2.5f * outL), h - 7 + 0.5f * breath); Rest(ref handR, hip.X + (side ? dir * 10 : 2.2f * outR), h - 5 + 0.5f * breath); break;
                    case Habit.Strap: Rest(ref handL, chest.X + (side ? dir * 9 : -rx * 0.42f), c + 20); break;
                    case Habit.Akimbo: if (!side) Rest(ref handL, hip.X + outL * 10.5f * broad, h - 5); else Rest(ref handL, hip.X + dir * 4, h - 5); break;
                }
            }

            // Hands follow through instead of jumping from one pose to the next.
            handR -= chest;
            handL -= chest;
            float follow = fresh || shown != p.Facing ? 1 : 1 - (float)Math.Exp(-(p.Reaching ? 70 : 20) * dt);
            heldR = Lerp(heldR, handR, follow);
            heldL = Lerp(heldL, handL, follow);
            handR = Arm(Slot.ArmR, Slot.HandR, shoulderR, heldR + chest, tall, elbowR);
            handL = Arm(Slot.ArmL, Slot.HandL, shoulderL, heldL + chest, tall, elbowL);
            Put(Slot.Weapon, handR.X, handR.Y, p.BladeAngle * Deg, 1, bx < 0 ? -1 : 1); // keeps the cutting edge down

            // ---- legs ----
            foreach (int s in new[] { -1, 1 })
            {
                float ahead = sin * s, lift = Math.Max(0, cos * s) * m, at = front ? -s : s; // s = 1 is the right leg
                var top = new Vec2(hip.X + (side ? s * 0.8f : at * 4.4f * broad), hip.Y + 1);
                Vec2 foot;
                float pitch = 0;
                if (side)
                {
                    float plant = s * 3.2f * idle + (s > 0 ? 9 : -7) * Math.Max(0, twist) * (1 - m);
                    foot = new Vec2(hip.X * 0.4f + dir * (ahead * 22 * m + plant), -4 - 9 * lift);
                    pitch = dir * (Math.Max(0, ahead) * 14 * m - lift * 26 - Math.Max(0, -ahead) * 22 * m);
                    foot += new Vec2(0, -Math.Max(0, -ahead) * 4 * m); // the back heel leaves the ground first
                }
                else foot = new Vec2(at * (k.Stance + 2 * Math.Max(0, twist)) * (1 - 0.35f * m) + settle * 0.25f, -4 - 9 * lift + (front ? 1 : -1) * ahead * 3 * m - (at * settle < 0 ? 0.6f : 0));
                Slot leg = s > 0 ? Slot.LegR : Slot.LegL;
                if (side) foot = Limb(leg, top, foot, Thigh, Shin, k.Hips > 0 ? tall * k.Hips / 56 : tall, new Vec2(dir, 0));
                else // seen end on, a raised leg looks shorter instead of bending sideways
                {
                    Vec2 knee = Lerp(top, foot, 0.5f) + new Vec2(at * (0.9f + 1.6f * lift), front ? lift * 2 : -lift);
                    curves[(int)leg] = new Curve { A = top, E = knee, B = foot, L1 = Thigh, L2 = Shin, Widen = limbs };
                }
                Put(s > 0 ? Slot.BootR : Slot.BootL, foot.X, foot.Y, pitch);
            }

            // ---- body ----
            Put(Slot.Torso, hip.X, hip.Y, -Deg * (float)Math.Atan2(chest.X - hip.X, hip.Y - chest.Y), girth, tall);
            for (int i = 0; i < 3; i++) Put(Slot.Wound0 + i, chest.X - (side ? 1 : 6) + i * (side ? 1 : 6), chest.Y + 2 + i * 7, i * 24);
            Put(Slot.Scabbard, hip.X + (side ? -3 * dir : -rx * 0.62f), hip.Y - 1, side ? -dir * 38 : rx > 0 ? -28 : 28);
            Vec2 OnHead(float x, float y) { float a = nod / Deg; return new Vec2(head.X + x * Cos(a) + y * Sin(a), head.Y - x * Sin(a) + y * Cos(a)); }
            Vec2 q = head;
            Put(Slot.Head, q.X, q.Y, nod);
            Put(Slot.Eyes, q.X, q.Y, nod);
            Put(Slot.Hair, q.X, q.Y, nod);
            q = OnHead(side ? -2 * dir : 0, -16); Put(Slot.Knot, q.X, q.Y, nod);
            q = OnHead(0, -11); Put(Slot.Hat, q.X, q.Y, nod);
            Put(Slot.Pack, chest.X - (side ? 13 * dir : 0), chest.Y + 5, -lean * 0.4f, side ? 0.7f : 1);
            Put(Slot.Pole, 24, 0);

            // ---- hair and cloth ----
            float drag = Clamp(-speed * 0.13f, -0.85f, 0.85f), step = side ? 0 : m * sin;
            hair.Step(drag + step * 0.16f + 0.035f * Sin(p.Time * 1.7f), dt, 11, 0.42f);
            cloth.Step(drag * 0.62f + step * 0.10f - (side ? dir * 0.12f * twist : 0) + 0.02f * Sin(p.Time * 1.3f), dt, 14, 0.5f);
            sleeve.Step(drag * 0.9f + step * 0.12f + 0.03f * Sin(p.Time * 1.9f), dt, 13, 0.4f);
            float hang = side ? -dir * 0.05f : 0;
            q = OnHead(side ? -7 * dir : 0, -2); Hang(Slot.HairLong, q, hang + hair.X * 0.35f, hang + hair.X * 1.3f, 58, 1, side && !k.Painted ? 0.6f : 1);
            q = OnHead(side ? -6 * dir : 0, -14); Hang(Slot.Tail, q, hair.X * 0.3f, hair.X * 1.25f, 50);
            Hang(Slot.Skirt, hip, cloth.X * 0.3f, cloth.X + (side ? 0.05f * m * Sin(2 * p.Stride) : 0), 40, tall * (1 - 0.03f * m * sin * sin), girth);
            curves[(int)Slot.SkirtFar] = curves[(int)Slot.Skirt];
            foreach (Slot arm in new[] { Slot.ArmL, Slot.ArmR })
            {
                ref Curve c = ref curves[(int)arm];
                Hang(arm == Slot.ArmL ? Slot.DrapeL : Slot.DrapeR, Lerp(c.E, c.B, 0.72f), sleeve.X * 0.6f, sleeve.X * 1.3f, 26);
            }
            fresh = false;
            shown = p.Facing;
        }

        Vec2 Arm(Slot arm, Slot hand, Vec2 shoulder, Vec2 to, float tall, Vec2 elbow)
        {
            to = Limb(arm, shoulder, to, Upper, Fore, tall, elbow);
            Vec2 d = to - curves[(int)arm].E;
            Put(hand, to.X, to.Y, Deg * (float)Math.Atan2(d.X, d.Y));
            return to;
        }

        /// <summary>Resting blade angle for a facing, tip low and to the weapon side.</summary>
        public static float RestAngle(Facing f) => f == Facing.Left ? -2.45f : f == Facing.Front ? -2.1f : f == Facing.Back ? -0.95f : -0.7f;
    }

    /// <summary>How a blow looks. Its timing and reach come from the rules; this only draws them.</summary>
    public static class Swing
    {
        static float Ease(float k) => k * k * (3 - 2 * k);
        static float Unit(float k) => Math.Max(0, Math.Min(1, k));

        /// <summary>Blade raised to one side during the windup, swept across the arc after release, low at rest. Negative means not now.</summary>
        public static void Pose(ref Pose p, float aim, float windup, float sweep)
        {
            float hand = Math.Cos(aim) < -0.01 ? -1 : 1; // always from above, whichever way the person faces
            if (windup >= 0)
            {
                float k = Ease(Unit(windup));
                p.Reaching = true;
                p.Twist = -k;
                float rest = Puppet.RestAngle(p.Facing), way = (aim + 1.9f * hand - rest) % (2 * (float)Math.PI);
                if (way * hand < -1.2f) way += 2 * (float)Math.PI * hand; // up in front of the body, not round behind it
                else if (way * hand > 2 * (float)Math.PI - 1.2f) way -= 2 * (float)Math.PI * hand;
                p.BladeAngle = rest + way * k;
            }
            else if (sweep >= 0) // fast at first, a little past the end of the arc, then settling back
            {
                float left = 1 - Unit(sweep), late = Ease(Unit((sweep - 1) / 1.2f));
                p.Reaching = true;
                p.Twist = 1 - 0.6f * late;
                p.BladeAngle = aim + hand * (1.9f - 3.15f * (1 - left * left) + 0.25f * late);
            }
            else p.BladeAngle = Puppet.RestAngle(p.Facing);
        }
    }
}
