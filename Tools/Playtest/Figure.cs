using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace VanDao.Playtest
{
    enum Facing { Down, Up, Left, Right }

    sealed class Look
    {
        public string Outer, Hair;
        public bool Hat, Pole;
        public Color Cloth, Trim, Trousers, HairColor = Color.FromArgb(24, 22, 28), Skin = Color.FromArgb(214, 178, 150);
        public float BladeWidth = 3.2f, BladeLength = 46;
        public float Stance = 7;
    }

    sealed class Pose
    {
        public Facing Facing;
        public float Stride;      // radians, advances with distance walked so feet do not slide
        public bool Moving;
        public bool HasBlade;
        public float BladeAngle;  // screen radians
        public bool Reaching;     // arm stretched along the blade
        public float Lean;        // pixels
        public float Fallen;      // 0..1
        public float Flash;       // 0..1
        public int Wounds;
        public float Time;
    }

    /// <summary>
    /// Placeholder rig "rig.human.base": one set of joints per facing, clothes drawn over the joints.
    /// Origin is between the feet, 118 px tall at scale 1. The right hand always holds the sword.
    /// </summary>
    static class Figure
    {
        static readonly Dictionary<int, SolidBrush> brushes = new Dictionary<int, SolidBrush>();
        static SolidBrush B(Color c)
        {
            if (!brushes.TryGetValue(c.ToArgb(), out SolidBrush b)) brushes[c.ToArgb()] = b = new SolidBrush(c);
            return b;
        }

        public static Color Mix(Color a, Color b, float t) => Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

        static PointF P(float x, float y) => new PointF(x, y);

        static void Limb(Graphics g, Color c, float width, params PointF[] pts)
        {
            using (var pen = new Pen(c, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) g.DrawLines(pen, pts);
        }

        public static void Shadow(Graphics g, float x, float y, float scale) => g.FillEllipse(B(Color.FromArgb(95, 5, 8, 16)), x - 24 * scale, y - 8 * scale, 48 * scale, 17 * scale);

        public static void Draw(Graphics g, float x, float y, float scale, Look look, Pose p)
        {
            GraphicsState saved = g.Save();
            g.TranslateTransform(x, y);
            g.ScaleTransform(scale, scale);
            if (p.Fallen > 0) { g.TranslateTransform(-46 * p.Fallen, -6 * p.Fallen); g.RotateTransform(86 * p.Fallen); }
            Body(g, look, p);
            g.Restore(saved);
        }

        static void Body(Graphics g, Look k, Pose p)
        {
            Color white = Color.FromArgb(255, 245, 235);
            Color Tint(Color c) => p.Flash > 0 ? Mix(c, white, p.Flash * 0.75f) : c;
            Color cloth = Tint(k.Cloth), dark = Mix(cloth, Color.FromArgb(10, 12, 22), 0.38f), trim = Tint(k.Trim), skin = Tint(k.Skin), hair = Tint(k.HairColor), trousers = Tint(k.Trousers);

            bool side = p.Facing == Facing.Left || p.Facing == Facing.Right;
            float dir = p.Facing == Facing.Left ? -1 : 1;
            float breathe = p.Moving ? (float)Math.Abs(Math.Sin(p.Stride)) * -2.5f : (float)Math.Sin(p.Time * 2.2) * 0.9f;
            float lean = p.Lean + (side && p.Moving ? 4 * dir : 0);
            PointF hip = P(0, -46 + breathe * 0.5f), chest = P(lean, -74 + breathe), head = P(lean * 1.35f + (side ? 3 * dir : 0), -97 + breathe);

            // Screen side of the right hand: left when facing the camera, right when facing away, near the camera when facing right.
            float rightX = p.Facing == Facing.Down ? -13 : p.Facing == Facing.Up ? 13 : 0;
            PointF shoulderR = P(chest.X + (side ? -1 * dir : rightX), chest.Y - 4), shoulderL = P(chest.X + (side ? 2 * dir : -rightX), chest.Y - 4);
            float swing = p.Moving ? (float)Math.Sin(p.Stride) * 9 : 0;

            PointF handR, handL = side ? P(chest.X + 6 * dir - swing, -47 + breathe) : P(shoulderL.X * 1.35f, -46 + breathe + swing * 0.4f);
            if (p.HasBlade && p.Reaching) handR = P(shoulderR.X + (float)Math.Cos(p.BladeAngle) * 25, shoulderR.Y + 6 + (float)Math.Sin(p.BladeAngle) * 22);
            else handR = side ? P(chest.X + 9 * dir + swing, -48 + breathe) : P(shoulderR.X * 1.4f, -46 + breathe - swing * 0.4f);

            bool wide = k.Outer == "outer.wide_sleeve";

            void Arm(PointF s, PointF h, bool blade)
            {
                PointF elbow = P((s.X + h.X) / 2 + (side ? -3 * dir : Math.Sign(s.X - chest.X) * 4), (s.Y + h.Y) / 2 + 2);
                if (blade && p.HasBlade) Blade(g, k, h, p.BladeAngle);
                Limb(g, skin, 6, elbow, h);
                if (wide)
                {
                    // Wide sleeves replace the forearm silhouette and hang from the wrist.
                    float drag = p.Moving ? -(side ? dir : 0) * 7 : 0;
                    using (var path = new GraphicsPath())
                    {
                        path.AddPolygon(new[] { P(s.X - 5, s.Y - 3), P(s.X + 5, s.Y - 3), P(h.X + 6, h.Y - 5), P(h.X + 8 + drag, h.Y + 19), P(h.X - 8 + drag, h.Y + 21), P(elbow.X - 7, elbow.Y + 3) });
                        g.FillPath(B(dark), path);
                    }
                    Limb(g, trim, 2, P(h.X + 7 + drag, h.Y + 19), P(h.X - 7 + drag, h.Y + 21));
                }
                else
                {
                    Limb(g, dark, 9, s, elbow);
                    Limb(g, dark, 7.5f, elbow, P(elbow.X + (h.X - elbow.X) * 0.45f, elbow.Y + (h.Y - elbow.Y) * 0.45f));
                    Limb(g, trim, 7.5f, P(elbow.X + (h.X - elbow.X) * 0.5f, elbow.Y + (h.Y - elbow.Y) * 0.5f), P(elbow.X + (h.X - elbow.X) * 0.6f, elbow.Y + (h.Y - elbow.Y) * 0.6f));
                }
                g.FillEllipse(B(skin), h.X - 3.6f, h.Y - 3.6f, 7.2f, 7.2f);
            }

            void BackHair()
            {
                float sway = (float)Math.Sin(p.Time * 1.7 + p.Stride) * 2 - (side && p.Moving ? dir * 9 : 0);
                if (k.Hair == "hair.loose_long")
                    g.FillClosedCurve(B(hair), new[] { P(head.X - 11, head.Y - 6), P(head.X + 11, head.Y - 6), P(head.X + 12 + sway * 0.4f, head.Y + 20), P(head.X + 8 + sway, head.Y + 45), P(head.X - 8 + sway, head.Y + 47), P(head.X - 12 + sway * 0.4f, head.Y + 20) }, FillMode.Winding, 0.35f);
                else
                    Limb(g, hair, 4, P(head.X, head.Y - 12), P(head.X - (side ? 10 * dir : 5) + sway, head.Y + 2), P(head.X - (side ? 13 * dir : 7) + sway * 1.5f, head.Y + 15));
            }

            // --- far layers ---
            if (p.Facing == Facing.Up) { Arm(shoulderR, handR, true); Arm(shoulderL, handL, false); }
            else if (p.Facing == Facing.Right) Arm(shoulderL, handL, false);
            else if (p.Facing == Facing.Left) Arm(shoulderR, handR, true);
            if (p.Facing != Facing.Up) BackHair();
            if (k.Pole) Limb(g, Color.FromArgb(104, 82, 58), 3.5f, P(22, 0), P(19, -128));
            if (k.Pole) Limb(g, Color.FromArgb(196, 146, 78), 3, P(19, -128), P(26, -133), P(29, -125));

            // --- legs ---
            float step = p.Moving ? (float)Math.Sin(p.Stride) : 0;
            for (int i = -1; i <= 1; i += 2)
            {
                float fx = side ? step * i * 14 : i * k.Stance, lift = p.Moving ? Math.Max(0, (float)Math.Cos(p.Stride) * i) * 7 : 0;
                PointF foot = P(fx, -3 - lift);
                Limb(g, Mix(trousers, Color.Black, i < 0 ? 0.22f : 0), 9, P(hip.X + (side ? 0 : i * 5), hip.Y), P((hip.X + fx) / 2 + (side ? 3 * dir : 0), -24 - lift * 0.5f), foot);
                Limb(g, Color.FromArgb(38, 34, 38), 7, foot, P(foot.X + (side ? 4 * dir : 0), foot.Y + 1));
            }

            // --- torso and outer garment ---
            if (wide)
            {
                float flare = 15 + (p.Moving ? 3 : 0), drag = side && p.Moving ? -dir * 8 : 0;
                g.FillPolygon(B(cloth), new[] { P(chest.X - (side ? 8 : 13), chest.Y - 7), P(chest.X + (side ? 8 : 13), chest.Y - 7), P(hip.X + 8, hip.Y), P(flare + drag, -9), P(3 + drag, -5), P(-3 + drag, -8), P(-flare + drag, -8), P(hip.X - 8, hip.Y) });
                Limb(g, dark, 1.6f, P(1, -40), P(2 + drag, -8));
                Limb(g, trim, 6, P(hip.X - 7, hip.Y - 3), P(hip.X + 7, hip.Y - 3));
                Limb(g, trim, 2.5f, P(hip.X + 4, hip.Y), P(hip.X + 6 + drag * 0.5f, hip.Y + 21));
            }
            else
            {
                g.FillPolygon(B(cloth), new[] { P(chest.X - (side ? 9 : 14), chest.Y - 7), P(chest.X + (side ? 9 : 14), chest.Y - 7), P(hip.X + 9, hip.Y), P(hip.X + 12, hip.Y + 13), P(hip.X - 12, hip.Y + 11), P(hip.X - 9, hip.Y) });
                Limb(g, trim, 3.5f, P(hip.X - 8, hip.Y - 2), P(hip.X + 8, hip.Y - 1));
                Limb(g, trim, 2, P(hip.X - 5, hip.Y), P(hip.X - 7, hip.Y + 12));
            }
            if (p.Facing != Facing.Up)
            {
                float cx = chest.X + (side ? 4 * dir : 0);
                Limb(g, trim, 2.6f, P(cx + 6, chest.Y - 8), P(cx - 5, chest.Y + 13));
                Limb(g, trim, 2.6f, P(cx - 6, chest.Y - 8), P(cx, chest.Y + 2));
            }
            for (int i = 0; i < Math.Min(3, p.Wounds); i++)
                Limb(g, Color.FromArgb(178, 26, 30), 3, P(chest.X - 7 + i * 6, chest.Y + 1 + i * 7), P(chest.X - 1 + i * 6, chest.Y + 9 + i * 7));
            // Empty scabbard on the left hip.
            if (k.BladeWidth < 5 && !k.Pole) Limb(g, Color.FromArgb(52, 40, 44), 4, P(hip.X + (side ? -4 * dir : -rightX * 0.6f), hip.Y), P(hip.X + (side ? -19 * dir : -rightX * 1.6f), hip.Y + 24));

            // --- head ---
            Limb(g, skin, 7, P(chest.X, chest.Y - 8), P(head.X, head.Y + 6));
            g.FillEllipse(B(skin), head.X - 10, head.Y - 11, 20, 23);
            if (p.Facing == Facing.Up) { g.FillEllipse(B(hair), head.X - 11, head.Y - 13, 22, 24); BackHair(); }
            else
            {
                float ex = side ? head.X + 5 * dir : head.X;
                Color ink = Color.FromArgb(30, 24, 26);
                if (!side) { Limb(g, ink, 1.8f, P(ex - 6, head.Y + 1), P(ex - 2.5f, head.Y + 1.6f)); Limb(g, ink, 1.8f, P(ex + 2.5f, head.Y + 1.6f), P(ex + 6, head.Y + 1)); Limb(g, Mix(skin, ink, 0.5f), 1.1f, P(ex - 2, head.Y + 7), P(ex + 2, head.Y + 7)); }
                else { Limb(g, ink, 1.8f, P(ex, head.Y + 1), P(ex + 3 * dir, head.Y + 1)); Limb(g, Mix(skin, ink, 0.5f), 1.1f, P(ex + dir, head.Y + 7), P(ex + 3.5f * dir, head.Y + 7)); }
                g.FillPie(B(hair), head.X - 11.5f, head.Y - 14, 23, 23, 180, 180);
                if (side) g.FillEllipse(B(hair), head.X - (dir > 0 ? 12 : -1), head.Y - 11, 11, 18);
                else if (k.Hair == "hair.loose_long") { Limb(g, hair, 3.5f, P(head.X - 9.5f, head.Y - 4), P(head.X - 11, head.Y + 14)); Limb(g, hair, 3.5f, P(head.X + 9.5f, head.Y - 4), P(head.X + 11, head.Y + 14)); }
            }
            if (k.Hair == "hair.topknot" && !k.Hat)
            {
                g.FillEllipse(B(hair), head.X - 6, head.Y - 23, 12, 12);
                Limb(g, trim, 2, P(head.X - 9, head.Y - 16), P(head.X + 9, head.Y - 19));
            }
            if (k.Hat)
            {
                g.FillPolygon(B(Tint(Color.FromArgb(150, 124, 82))), new[] { P(head.X - 25, head.Y - 4), P(head.X, head.Y - 24), P(head.X + 25, head.Y - 4), P(head.X, head.Y + 1) });
                Limb(g, Color.FromArgb(96, 76, 48), 1.4f, P(head.X, head.Y - 23), P(head.X - 10, head.Y - 3));
                Limb(g, Color.FromArgb(96, 76, 48), 1.4f, P(head.X, head.Y - 23), P(head.X + 10, head.Y - 3));
            }

            // --- near layers ---
            if (p.Facing == Facing.Down) { Arm(shoulderL, handL, false); Arm(shoulderR, handR, true); }
            else if (p.Facing == Facing.Right) Arm(shoulderR, handR, true);
            else if (p.Facing == Facing.Left) Arm(shoulderL, handL, false);
        }

        static void Blade(Graphics g, Look k, PointF hand, float angle)
        {
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            PointF At(float along, float across) => P(hand.X + c * along - s * across, hand.Y + s * along + c * across);
            float w = k.BladeWidth;
            Limb(g, Color.FromArgb(62, 44, 40), 4, At(-9, 0), At(3, 0));
            Limb(g, Color.FromArgb(188, 142, 74), 3, At(4, -5), At(4, 5));
            g.FillPolygon(B(Color.FromArgb(206, 220, 228)), new[] { At(5, -w * 0.6f), At(k.BladeLength - 7, -w), At(k.BladeLength, w * 0.4f), At(5, w * 0.6f) });
            Limb(g, Color.FromArgb(120, 140, 156), 1, At(6, 0), At(k.BladeLength - 6, 0));
        }

        /// <summary>The flying sword. Its shape and size are the same for every skin.</summary>
        public static void FlyingSword(Graphics g, float x, float y, float angle)
        {
            GraphicsState saved = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(angle * 180 / (float)Math.PI);
            g.FillPolygon(B(Color.FromArgb(232, 242, 248)), new[] { P(-16, -3), P(18, -3.5f), P(28, 0), P(18, 3.5f), P(-16, 3) });
            Limb(g, Color.FromArgb(188, 142, 74), 3, P(-17, -7), P(-17, 7));
            Limb(g, Color.FromArgb(62, 44, 40), 4, P(-27, 0), P(-18, 0));
            g.Restore(saved);
        }
    }
}
