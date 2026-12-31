using System;
using System.Collections.Generic;
using VanDao.Core;

namespace VanDao
{
    /// <summary>
    /// Paints one person into a canvas of whole pixels, from the joints a Puppet solved. Two sizes share every shape:
    /// Play is what walks about, Close is four times finer for portraits and has room for lines and a full face.
    /// </summary>
    public sealed partial class FigurePainter
    {
        public const float PlayScale = 0.5f, CloseScale = 2; // pixels per figure pixel, 84 of which make a unit
        /// <summary>What the canvas covers, in figure pixels round the feet.</summary>
        public const int Left = 124, Right = 124, Up = 220, Down = 44;

        public readonly PixelCanvas Canvas;
        readonly bool close;
        Puppet puppet;
        Look look;
        Garb g;
        HairLook h;
        Visage v;
        Ramp skin;
        Facing facing;
        bool side, front, back, woman;
        float dir, sway;
        readonly List<Vec2> shape = new List<Vec2>();

        public FigurePainter(float scale)
        {
            close = scale > 1;
            Canvas = new PixelCanvas((int)((Left + Right) * scale), (int)((Up + Down) * scale), scale, Left * scale, Up * scale);
        }

        public void Paint(Puppet solved, in Look k, in Pose p, bool shut)
        {
            PixelCanvas c = Canvas;
            c.Clear();
            if (g == null || !SameClothes(k)) { g = Cast.GarbOf(k); h = Cast.HairOf(k); }
            puppet = solved; look = k; facing = p.Facing;
            v = Cast.FaceOf(k);
            woman = Cast.IsWoman(k);
            skin = k.Skin is Tone t ? g.Skin.Toned(t) : g.Skin;
            side = facing == Facing.Left || facing == Facing.Right; front = facing == Facing.Front; back = facing == Facing.Back;
            dir = facing == Facing.Left ? -1 : 1;
            c.Fall = p.Fallen * -1.5f; c.FallX = -56 * p.Fallen; c.FallY = -6 * p.Fallen;
            Vec2 tip = puppet.Bend(Slot.HairLong, 0, 40), root = puppet.Bend(Slot.HairLong, 0, 0);
            sway = (tip.X - root.X) * 0.35f;
            foreach (Slot s in Puppet.Order(facing))
            {
                c.Reset();
                switch (s)
                {
                    case Slot.Pack: if (k.Pack != null) Basket(); else if ((g.Worn & Worn.Cape) != 0) Cape(); break;
                    case Slot.HairLong: if (h.Long) LongHair(); break;
                    case Slot.Tail: if (h.Tail) Tail(); break;
                    case Slot.Pole: if (k.Pole) { c.Set(puppet.At[(int)s]); Pole(); } break;
                    case Slot.Scabbard: if (k.Scabbard) { c.Set(puppet.At[(int)s]); Scabbard(); } break;
                    case Slot.Skirt: Skirt(); break;
                    case Slot.LegL: case Slot.LegR: Leg(s); break;
                    case Slot.BootL: case Slot.BootR: c.Set(puppet.At[(int)s], side ? dir : 1); Boot(side && s == (dir > 0 ? Slot.BootL : Slot.BootR)); break;
                    case Slot.Torso: c.Set(puppet.At[(int)s], side ? dir : 1); Torso(); break;
                    case Slot.Wound0: case Slot.Wound1: case Slot.Wound2:
                        if (s - Slot.Wound0 < p.Wounds && !back) { c.Set(puppet.At[(int)s]); c.Stroke(2.2f, 1.6f, -4, -3, 4, 3).Fill(0xC4283A); }
                        break;
                    case Slot.ArmL: case Slot.ArmR: Arm(s); break;
                    case Slot.DrapeL: case Slot.DrapeR: if (g.Sleeve == Sleeve.Wide) Drape(s); break;
                    case Slot.HandL: case Slot.HandR: c.Set(puppet.At[(int)s]); Hand(s); break;
                    case Slot.Weapon: if (k.Weapon != null && p.HasBlade) { c.Set(puppet.At[(int)s]); Blade(c, k.Weapon); } break;
                    case Slot.Head: c.Set(puppet.At[(int)s], side ? dir : 1); Head(shut); break;
                    case Slot.Hair: c.Set(puppet.At[(int)s], side ? dir : 1); Hair(); HeadDress(); PaperMask(); break;
                    case Slot.Knot: if (!k.Hat) { c.Set(puppet.At[(int)s], side ? dir : 1); Knot(); PinDress(); } break;
                    case Slot.Hat: if (k.Hat) { c.Set(puppet.At[(int)s]); Hat(); } break;
                }
            }
            c.Reset();
            c.Outline();
        }

        /// <summary>Clothes are put together once and kept until something is changed.</summary>
        bool SameClothes(in Look k) => k.Body == look.Body && k.Hair == look.Hair && k.Robe == look.Robe && k.Head == look.Head && k.Hands == look.Hands && k.Belt == look.Belt && k.Feet == look.Feet && k.Charm == look.Charm && k.Mask == look.Mask;

        // ---- helpers ----

        bool Has(Worn w) => (g.Worn & w) != 0;

        /// <summary>A shape lying on something that bends, given as x, y pairs on the hanging picture.</summary>
        PixelCanvas Bent(Slot s, params float[] xy)
        {
            shape.Clear();
            for (int i = 0; i + 1 < xy.Length; i += 2) shape.Add(puppet.Bend(s, xy[i], xy[i + 1]));
            return Canvas.Poly(shape);
        }

        void Line(Slot s, uint c, float w, params float[] xy)
        {
            for (int i = 0; i + 3 < xy.Length; i += 2)
            {
                Vec2 a = puppet.Bend(s, xy[i], xy[i + 1]), b = puppet.Bend(s, xy[i + 2], xy[i + 3]);
                Canvas.Stroke(w, w, a.X, a.Y, b.X, b.Y);
            }
            Canvas.Within().Fill(c);
        }

        void Line(uint c, float w, params float[] xy) => Canvas.Stroke(w, w, xy).Within().Fill(c);

        /// <summary>A limb between two heights, half as wide as the two numbers say at each end.</summary>
        void Tube(Slot s, float y0, float y1, float w0, float w1, in Ramp r, bool shine = false)
        {
            const int N = 7;
            shape.Clear();
            for (int i = 0; i <= N; i++) { float t = i / (float)N; shape.Add(puppet.Bend(s, -(w0 + (w1 - w0) * t), y0 + (y1 - y0) * t)); }
            for (int i = N; i >= 0; i--) { float t = i / (float)N; shape.Add(puppet.Bend(s, w0 + (w1 - w0) * t, y0 + (y1 - y0) * t)); }
            Canvas.Poly(shape).Shade(r, 0.15f, close, 0.26f, 0.60f, shine && close);
        }

        // ---- limbs ----

        void Arm(Slot s)
        {
            bool far = side && s == (dir > 0 ? Slot.ArmL : Slot.ArmR);
            Ramp coat = far ? g.Coat.Darker(0.25f) : g.Coat, flesh = far ? skin.Darker(0.2f) : skin;
            float k = woman ? 0.9f : 1;
            bool gloved = Has(Worn.Glove) && s == Slot.ArmL;
            switch (g.Sleeve)
            {
                case Sleeve.Bare:
                    Tube(s, 0, 39, 5.4f, 3.9f, flesh, true);
                    Tube(s, 33, 38, 4.2f, 4.2f, g.Wrap);
                    break;
                case Sleeve.Rolled:
                    Tube(s, 14, 39, 3.8f, 3.2f, flesh, true);
                    Tube(s, 0, 19, 5f * k, 5f * k, coat);
                    Tube(s, 16.5f, 21, 5.2f * k, 5.2f * k, g.Trim);
                    Tube(s, 34, 38, 3.7f, 3.7f, g.Wrap);
                    break;
                case Sleeve.Wide:
                    Tube(s, 0, 36, 5.1f * k, 7.6f, coat);
                    break;
                default:
                    Tube(s, 20, 38, 4.2f, 3.5f, gloved ? g.Over : g.Wrap);
                    for (float y = 26; y < 37; y += 5) Line(s, gloved ? g.Over.Line : g.Wrap.Line, 0.8f, -4, y, 4, y - 1.5f);
                    Tube(s, 0, 23, 5f * k, 5.2f * k, coat);
                    Tube(s, 20.5f, 24.5f, 5.5f * k, 5.6f * k, g.Trim);
                    break;
            }
            Bracer(s, far);
            if ((look.Bands & (s == Slot.ArmL ? Bands.ArmL : Bands.ArmR)) != 0) Wound(s, 9, 20, 5.9f * k, 5.9f * k, far);
            if (close && g.Sleeve != Sleeve.Bare) { Line(s, coat.Dark, 0.7f, -3.5f, 13, 1, 15); Line(s, coat.Dark, 0.7f, 3.5f, 16, 0, 18.5f); }
            Vec2 at = puppet.Bend(s, 0, 0);
            Canvas.Oval(at.X, at.Y + 0.6f, 4.8f * k, 4.6f).Shade(g.Sleeve == Sleeve.Bare ? flesh : coat, 0.5f);
            if (Has(Worn.Pelt)) Fur(at.X, at.Y - 2, 7.5f, 9);
            if (Has(Worn.Straw)) Thatch(at.X - 6, at.X + 6, at.Y - 3, 15);
        }

        static readonly Ramp Linen = Ramp.Of(0xF2ECDC);
        /// <summary>A strip of linen, wound three times round a limb.</summary>
        void Wound(Slot s, float y0, float y1, float w0, float w1, bool far)
        {
            Ramp r = far ? Linen.Darker(0.2f) : Linen;
            Tube(s, y0, y1, w0, w1, r);
            for (float y = y0 + 3; y < y1; y += 3.6f) Line(s, r.Dark, 0.9f, -w0, y, w0, y - 1.6f);
        }

        void Drape(Slot s)
        {
            Slot arm = s == Slot.DrapeL ? Slot.ArmL : Slot.ArmR;
            bool far = side && arm == (dir > 0 ? Slot.ArmL : Slot.ArmR);
            Ramp coat = far ? g.Coat.Darker(0.25f) : g.Coat;
            Bent(s, -6.5f, -9, 6.5f, -9, 8.5f, 12, 9, 21, 0, 23, -9, 21, -8.5f, 12).Shade(coat, 0.2f, close);
            Bent(s, 9, 17, 9.2f, 21.5f, 0, 23.5f, -9.2f, 21.5f, -9, 17, 0, 19.5f).Shade(g.Trim, 0.1f, close);
            Line(s, coat.Dark, 0.8f, -2, -2, -3, 17);
            if (close) Line(s, coat.Dark, 0.8f, 3, 2, 3.5f, 17);
        }

        void Hand(Slot s)
        {
            bool far = side && s == (dir > 0 ? Slot.HandL : Slot.HandR);
            bool left = s == Slot.HandL;
            Ramp r = Has(Worn.Glove) && left ? g.Over : far ? skin.Darker(0.2f) : skin;
            if (Gloved(left, out Ramp worn) && g.Gloves.Palm) r = far ? worn.Darker(0.2f) : worn;
            Canvas.Oval(0, 1.6f, 3.4f, 3.7f).Shade(r, 0.7f, close, 0.3f, 0.66f);
            if (close) { Line(r.Dark, 0.6f, -1.2f, 2, -1.2f, 4.6f); Line(r.Dark, 0.6f, 0.9f, 2, 0.9f, 4.6f); }
            HandDress(left);
        }

        void Leg(Slot s)
        {
            bool far = side && s == (dir > 0 ? Slot.LegL : Slot.LegR);
            Ramp r = far ? g.Pants.Darker(0.3f) : g.Pants;
            Tube(s, 0, 40, 6, 4.8f, r);
            Ramp shin = g.Shoes == null ? g.Boots : g.Shoes.Bare ? skin : g.Shoes.Shin ?? g.Shoes.Shoe;
            Tube(s, 34, 52, 4.6f, 4.2f, far ? shin.Darker(0.25f) : shin);
            Tube(s, 33, 36, 5, 5, far ? g.Wrap.Darker(0.25f) : g.Wrap);
            if ((look.Bands & Bands.Leg) != 0 && s == Slot.LegL) Wound(s, 37, 48, 5.4f, 5.2f, far);
        }

        void Boot(bool far)
        {
            if (g.Shoes != null) { Shoe(far); return; }
            if (side) Canvas.Blob(-5, -8, 5, -8, 5, -2, 11, 0, 11, 4.6f, -5.5f, 4.6f).Shade(g.Boots, 0.4f, close);
            else Canvas.Blob(-5, -8, 5, -8, 6, 5, -6, 5).Shade(g.Boots, 0.5f, close);
            if (close) Canvas.Box(side ? -5 : -5.4f, 3, side ? 15 : 10.8f, 1.2f).Within().Fill(g.Boots.Line);
        }

        // ---- the coat ----

        float Hip => side ? 7.2f : (woman ? 10.6f : 10) * (0.5f + 0.5f * Broad);
        float Broad => look.Broad > 0 ? look.Broad : 1;

        void Skirt()
        {
            const Slot S = Slot.Skirt;
            float w = Hip, len = g.Hem, open = side ? w + 5.5f : w + len * 0.16f, shift = side ? dir : 0;
            // lining seen through the slit
            Bent(S, -w * 0.8f, 4, w * 0.8f, 4, open * 0.72f, len - 4, -open * 0.72f, len - 4).Fill(g.Under.Dark);
            if (back || side)
            {
                shape.Clear();
                Hem(S, -w, w, -open, open, len);
                Canvas.Poly(shape).Shade(g.Coat, 0.15f, close);
            }
            else
            {
                shape.Clear(); Hem(S, -w, 2.5f, -open, -1.5f, len); Canvas.Poly(shape).Shade(g.Coat, 0.15f, close);
                shape.Clear(); Hem(S, -1.5f, w, 3, open, len); Canvas.Poly(shape).Shade(g.Coat, 0.15f, close, 0.14f, 0.55f);
                Line(S, g.Coat.Line, 0.8f, 0, 3, 2.6f, len);
            }
            // folds, and the trim along the hem
            uint fold = g.Coat.Dark, light = g.Coat.Lite;
            if (side) { Line(S, fold, 1, shift * 1, 6, shift * 3, len - 3); Line(S, light, 1, -2, 10, -4, len - 5); }
            else { Line(S, fold, 1, -w * 0.45f, 6, -open * 0.52f, len - 3); Line(S, fold, 1, w * 0.55f, 6, open * 0.55f, len - 3); Line(S, light, 1, -w * 0.72f, 10, -open * 0.75f, len - 6); if (back) Line(S, fold, 1, 0, 6, 0, len - 3); }
            if (!g.Torn)
            {
                Line(S, g.Trim.Base, 2.6f, -open + 0.4f, len - 1.6f, -open * 0.3f, len - 0.8f, open * 0.3f, len - 0.8f, open - 0.4f, len - 1.6f);
                Line(S, g.Trim.Dark, 1.2f, open * 0.35f, len - 0.8f, open - 0.4f, len - 1.6f);
            }
            RobeSkirt(w, open, len);
            if (Has(Worn.Waves) && !back) for (int i = -2; i <= 2; i++) if (i != 0) Line(S, g.Trim.Lite, 1, i * open * 0.34f - 2, len - 6, i * open * 0.34f, len - 8.5f, i * open * 0.34f + 2, len - 6);
            if (Has(Worn.Apron) && !back)
            {
                float a = side ? 3.5f : w * 0.78f, l = Math.Min(len - 5, 27), m = side ? shift * (w - 3) : 0;
                Bent(S, m - a, 0, m + a, 0, m + a * 1.15f, l, m - a * 1.15f, l).Shade(g.Over, 0.1f, close, 0.12f, 0.8f);
                Line(S, g.Over.Dark, 1, m - a, l - 3, m + a, l - 3);
                if (!side) { Bent(S, -4, 9, 4, 9, 4, 16, -4, 16).Fill(g.Over.Dark); Line(S, g.Over.Base, 1, -3, 11, 3, 11); }
            }
            if (Has(Worn.Panel) && !back)
            {
                float m = side ? shift * (w - 2.5f) : 0, a = side ? 2.6f : 4;
                Bent(S, m - a, 0, m + a, 0, m + a * 1.2f, len - 5, m, len - 1, m - a * 1.2f, len - 5).Shade(g.Over, 0.1f, close);
                Line(S, g.Trim.Base, 1, m - a * 0.5f, len - 8, m, len - 11, m + a * 0.5f, len - 8);
                Line(S, g.Trim.Base, 1, m, 6, m, len - 14);
            }
            if (Has(Worn.Patches) && !back) { Bent(S, 4, 18, 9.5f, 17, 10.5f, 25, 5, 26).Fill(g.Over.Base); Line(S, g.Over.Lite, 0.8f, 5, 19, 9, 18); }
            if (Has(Worn.Fern) && !back) for (int i = 0; i < 4; i++) { float y = 13 + i * 5.5f, x = (side ? 1 : -7.5f - i * 0.5f) ; Line(S, g.Trim.Base, 1, x, y, x - 2.6f, y - 3); Line(S, g.Trim.Base, 1, x, y, x + 2.6f, y - 3); }
            if (Has(Worn.Soot) && !back) { Canvas.Set(0, 0); Line(S, g.Coat.Line, 1.6f, -8, 14, -6, 18); }
            // sash ends
            if (front && (Has(Worn.Tassel) || g.Torn)) { Line(S, g.Cord.Base, 1.6f, 4, 1, 5, 15); Bent(S, 3.4f, 14, 6.8f, 14, 7, 22, 3.6f, 22).Shade(g.Cord, 0.2f, close); }
            if (front && Has(Worn.Coins)) for (int i = 0; i < 5; i++) { Vec2 q = puppet.Bend(S, -6, 5 + i * 5); Canvas.Oval(q.X, q.Y, 1.9f, 1.9f).Shade(Ramp.Of(0xE0B04A), 0.8f, false); }
            SashHangings(w);
        }

        void Hem(Slot s, float x0, float x1, float h0, float h1, float len)
        {
            shape.Add(puppet.Bend(s, x0, -2));
            shape.Add(puppet.Bend(s, x1, -2));
            for (int i = 1; i <= 4; i++) shape.Add(puppet.Bend(s, x1 + (h1 - x1) * i / 5, len * i / 5));
            int teeth = g.Torn ? 7 : 5;
            for (int i = 0; i <= teeth; i++)
            {
                float t = i / (float)teeth, y = g.Torn ? len - (i % 2 == 0 ? 0 : 5 + i % 3 * 1.6f) : len + 1.2f * (float)Math.Sin(t * Math.PI);
                shape.Add(puppet.Bend(s, h1 + (h0 - h1) * t, y));
            }
            for (int i = 4; i >= 1; i--) shape.Add(puppet.Bend(s, x0 + (h0 - x0) * i / 5, len * i / 5));
        }

        void Torso()
        {
            PixelCanvas c = Canvas;
            float b = Broad, w = Hip;
            if (side)
            {
                float bust = woman ? 8.4f : 7;
                c.Blob(-4, -39, 3, -39, 6, -34, bust, -26, 6, -12, 7, 3, -7, 3, -6, -12, -7.5f, -26, -7, -35).Shade(g.Coat, 0.2f, close);
                c.Poly(1, -39, 4.5f, -38, bust - 0.8f, -26, 5, -10, 2.5f, -10, 4.5f, -25).Shade(g.Trim, 0.1f, close);
                c.Poly(3, -39, 6, -36, 5.4f, -31).Fill(skin.Dark);
            }
            else
            {
                float s = (woman ? 10.4f : 11.6f) * b, chest = (woman ? 9.6f : 10.8f) * b, waist = (woman ? 7 : 8.8f) * (0.4f + 0.6f * b);
                c.Poly(-4, -39.5f, 4, -39.5f, s - 2, -37, s, -33, chest, -24, waist, -10, w, 3, -w, 3, -waist, -10, -chest, -24, -s, -33, -s + 2, -37).Shade(g.Coat, 0.2f, close);
                if (back)
                {
                    c.Poly(-5, -40, 5, -40, 3.5f, -36.5f, -3.5f, -36.5f).Shade(g.Trim, 0, close);
                    Line(g.Coat.Dark, 1, 0, -34, 0, -12);
                    if (close) { Line(g.Coat.Dark, 0.8f, -5, -30, -3.5f, -14); Line(g.Coat.Dark, 0.8f, 5, -30, 3.5f, -14); }
                }
                else
                {
                    if (woman && close) { Line(g.Coat.Dark, 0.9f, -7, -22, -4, -20.5f, -1, -21.5f); Line(g.Coat.Dark, 0.9f, 1.5f, -21.5f, 4.5f, -20.5f, 7.4f, -22); }
                    c.Poly(-5, -40, 5, -40, 1.2f, -26, -1.5f, -26).Fill(g.Under.Base); // the under-robe
                    c.Poly(-3.6f, -40, 3.6f, -40, 0, -31).Shade(skin, 0.3f, false, 0.1f, 0.6f);
                    c.Poly(-6, -39.5f, -3, -40, -0.4f, -29, 5.5f, -10, 1.8f, -10, -2.6f, -26).Shade(g.Trim, 0.1f, close); // left over right
                    c.Poly(6, -39.5f, 3, -40, 0.2f, -30.5f, 1.5f, -26.5f).Shade(g.Trim, 0.1f, close);
                }
            }
            RobeChest(b);
            Over(b);
            if ((look.Bands & Bands.Waist) != 0) { float r = side ? 7 : (woman ? 9 : 10.4f) * b; c.Poly(-r, -20, r, -22, r - 0.6f, -11, -r + 0.6f, -10).Shade(Linen, 0.1f, close); for (int i = 0; i < 3; i++) Line(Linen.Dark, 0.9f, -r, -16.5f + i * 3, r, -18.5f + i * 3); }
            // sash
            float q = side ? 6.8f : w + 0.3f;
            c.Poly(-q + 0.6f, -9.5f, q - 0.6f, -9.5f, q, 1.5f, -q, 1.5f).Shade(g.Sash, 0.1f, close);
            Line(g.Cord.Base, 2, -q + 0.4f, -4, q - 0.4f, -4);
            if (close) for (float x = -q + 1; x < q - 1; x += 2.4f) Line(g.Cord.Dark, 0.7f, x, -3, x + 1, -5);
            SashFront(q);
            if (front && Has(Worn.Token)) c.Oval(4, -4, 2.7f, 2.9f).Shade(Ramp.Of(0xE2B252), 0.7f, close);
            if (Has(Worn.Vials) && !back) { c.Box(side ? 1 : 5, -4, 6, 7.5f).Shade(Ramp.Of(0x7A4F34), 0.2f, close); Line(0xFFF0A64A, 1.4f, side ? 2.5f : 6.5f, -6, side ? 2.5f : 6.5f, -4); c.Stroke(1.6f, 1.6f, side ? 5 : 9.4f, -7, side ? 5 : 9.4f, -4).Fill(0x9FE0C0); }
        }

        /// <summary>What lies over the coat on the chest and shoulders.</summary>
        void Over(float b)
        {
            PixelCanvas c = Canvas;
            float s = side ? 7 : 11.5f * b;
            if (Has(Worn.Strap)) { if (!side) c.Stroke(3, 3, back ? 9 : -8, -36, back ? -8 : 8, -9).Within().Fill(Hide.Base); else c.Stroke(3, 3, -4, -36, 4, -9).Within().Fill(Hide.Base); }
            if (Has(Worn.Net) && !side)
            {
                int m = back ? -1 : 1;
                c.Poly(m * 5, -39, m * 11.5f, -35, m * -5, -9, m * -9, -13).Within().Fill((x, y, old) => (x + y) % (close ? 7 : 3) == 0 || (x - y + 700) % (close ? 7 : 3) == 0 ? g.Over.Lite : Ink.Mix(old, g.Over.Dark, 0.45f));
            }
            if (Has(Worn.Towel))
            {
                if (side) c.Poly(-3, -40, 4, -39, 6, -24, 1.5f, -24, 0, -34).Shade(g.Sleeve == Sleeve.Bare ? g.Over : g.Trim, 0.1f, close);
                else if (back) c.Blob(-9, -40, 9, -40, 7, -34, -7, -34).Shade(g.Sleeve == Sleeve.Bare ? g.Over : g.Trim, 0.4f, close);
                else foreach (int m in new[] { -1, 1 }) c.Poly(m * 3.5f, -40, m * 8.5f, -38, m * 8.5f, -19, m * 4.5f, -19).Shade(g.Sleeve == Sleeve.Bare ? g.Over : g.Trim, 0.1f, close);
            }
            if (Has(Worn.Beads) && front) for (int i = 0; i <= 8; i++) { float a = (float)Math.PI * i / 8; c.Oval((float)Math.Cos(a) * 6.5f, -36 + (float)Math.Sin(a) * 15, 1.5f, 1.5f).Shade(g.Cord, 0.8f, false); }
            if (Has(Worn.Mantle))
            {
                if (side) c.Blob(-8, -39, 3, -40, 8, -33, 8, -26, -9, -26).Shade(g.Over, 0.3f, close);
                else foreach (int m in new[] { -1, 1 }) { c.Poly(m * 4, -40, m * s, -37, m * (s + 2.5f), -28, m * 7, -25).Shade(g.Over, 0.3f, close); Line(g.Trim.Base, 1.4f, m * (s + 2.5f), -28.4f, m * 7, -25.6f, m * 4.2f, -39); }
                if (back) { c.Poly(-6, -40, 6, -40, 9, -25, -9, -25).Shade(g.Over, 0.3f, close); Line(g.Trim.Base, 1.4f, -9, -25.6f, 9, -25.6f); }
            }
            if (Has(Worn.Straw)) Thatch(-s - 1, s + 1, -39, side ? 18 : 20);
            if (Has(Worn.Pelt)) { if (side) Fur(-1, -37, 9.5f, 8); else for (float x = -s + 2; x <= s - 1; x += 5) if (back || Math.Abs(x) > 4) Fur(x, -36, 5.5f, 9); }
            if (Has(Worn.Scarf))
            {
                c.Blob(-7, -41, 7, -41, 8, -35, 2, -32, -5, -33, -8, -36).Shade(g.Over, 0.6f, close);
                if (side || back) c.Stroke(4, 3, -4, -36, -11, -29 + sway * dir * 0.2f, -15, -20).Shade(g.Over, 0.3f, close); else c.Stroke(4, 3.4f, 4, -36, 6.5f, -22).Shade(g.Over, 0.3f, close);
            }
        }

        static readonly Ramp Hide = Ramp.Of(0x5E4030);

        /// <summary>Feathers or fur in overlapping tufts.</summary>
        void Fur(float x, float y, float r, float length)
        {
            for (int row = 0; row < 2; row++)
                for (int i = -2; i <= 2; i++)
                {
                    float a = x + i * r * 0.45f, top = y - 3 + row * -2, l = length * (row == 0 ? 1 : 0.62f) - Math.Abs(i) * 1.2f;
                    Canvas.Poly(a - 2.2f, top, a + 2.2f, top, a + i * 0.7f, top + l).Shade(i % 2 == 0 ? g.Over : g.Over.Darker(0.25f), 0.3f, close, 0.35f, 0.6f);
                }
        }

        void Thatch(float x0, float x1, float y, float length)
        {
            for (int row = 1; row >= 0; row--)
            {
                float l = length * (row == 1 ? 1 : 0.55f);
                shape.Clear();
                shape.Add(new Vec2(x0 + 2, y)); shape.Add(new Vec2(x1 - 2, y));
                int n = 9;
                for (int i = 0; i <= n; i++) shape.Add(new Vec2(x1 + (x0 - x1) * i / n, y + l - (i % 2 == 0 ? 0 : 3)));
                Canvas.Poly(shape).Shade(row == 1 ? g.Over.Darker(0.2f) : g.Over, 0.3f, false);
                for (float x = x0 + 2; x < x1 - 1; x += close ? 2.2f : 4) Line(g.Over.Dark, 0.7f, x, y + 2, x + 0.4f, y + l - 2);
            }
        }

        void Cape()
        {
            Vec2 a = OnBody(Slot.Torso, -9, -37), b = OnBody(Slot.Torso, 9, -37);
            float l = 74, s = sway * 1.6f;
            if (side) Canvas.Blob(a.X + 4 * dir, a.Y, a.X + 9 * dir, a.Y + 6, a.X + 3 * dir + s * 0.4f, a.Y + 40, a.X + s + 4 * dir, a.Y + l, a.X + s - 9 * dir, a.Y + l - 2, a.X - 7 * dir + s * 0.4f, a.Y + 30, a.X - 3 * dir, a.Y).Shade(g.Over, 0.15f, close);
            else
            {
                float w = back ? 14 : 15;
                shape.Clear();
                shape.Add(a); shape.Add(b); shape.Add(new Vec2(b.X + 4, b.Y + 14)); shape.Add(new Vec2(b.X + w - 9 + s, b.Y + l));
                for (int i = 1; i < 6; i++) shape.Add(new Vec2(b.X + w - 9 + s + (a.X - w + 9 - b.X - w + 9) * i / 6, b.Y + l - (g.Torn && i % 2 == 1 ? 7 : i % 2 * 1.5f)));
                shape.Add(new Vec2(a.X - w + 9 + s, a.Y + l)); shape.Add(new Vec2(a.X - 4, a.Y + 14));
                Canvas.Poly(shape).Shade(g.Over, 0.15f, close);
                if (back) { Line(g.Over.Dark, 1, -4, a.Y + 12, -6 + s, a.Y + l - 4); Line(g.Over.Dark, 1, 4, a.Y + 12, 7 + s, a.Y + l - 4); Line(g.Over.Lite, 1, -8, a.Y + 16, -10 + s, a.Y + l - 10); }
            }
        }

        Vec2 OnBody(Slot s, float x, float y)
        {
            Placed p = puppet.At[(int)s];
            float a = p.Degrees * (float)Math.PI / 180, cx = x * p.ScaleX, cy = y * p.ScaleY;
            return new Vec2(p.X + cx * (float)Math.Cos(a) + cy * (float)Math.Sin(a), p.Y - cx * (float)Math.Sin(a) + cy * (float)Math.Cos(a));
        }

        void Basket()
        {
            Canvas.Set(puppet.At[(int)Slot.Pack]);
            Ramp wicker = Ramp.Of(0xC08A4C), leaf = Ramp.Of(0x5FA04A);
            for (int i = 0; i < 7; i++) { float x = -13 + i * 4.3f, y = -24 - i * 37 % 7; Canvas.Poly(x - 4, y + 12, x - 3, y + 2, x, y - 4, x + 3, y + 2, x + 4, y + 12).Shade(i % 2 == 0 ? leaf : leaf.Darker(0.25f), 0.3f, close); }
            Canvas.Oval(-5, -20, 2, 2).Fill(0xE0584A); Canvas.Oval(7, -23, 2, 2).Fill(0xF0CF6A);
            Canvas.Poly(-15, -14, 15, -14, 12, 24, -12, 24).Shade(wicker, 0.1f, close);
            int m = close ? 8 : 4;
            Canvas.Poly(-15, -14, 15, -14, 12, 24, -12, 24).Within().Fill((x, y, old) => (y % m == 0 || (x + y / m * (m / 2)) % m == 0) ? Ink.Mix(old, wicker.Line, 0.3f) : old);
            Canvas.Box(-16, -16, 32, 4).Shade(wicker, 0.1f, close);
        }

        // ---- things held ----

        void Pole()
        {
            Ramp wood = Ramp.Of(0x9A6A3E);
            if (look.Body == "sweeper") // no staff: a broom
            {
                Canvas.Stroke(3.2f, 3.2f, 0, -14, 0, -108).Shade(Ramp.Of(0xB4BC6A), 0, close, 0.3f, 0.6f);
                Canvas.Poly(-2.6f, -18, 2.6f, -18, 9, 4, -9, 4).Shade(Ramp.Of(0xC8A45E), 0.3f, close);
                foreach (float x in new[] { -5f, -1.6f, 2f, 5.4f }) Canvas.Stroke(1, 1, x * 0.4f, -14, x, 4).Within().Fill(Ramp.Of(0xC8A45E).Dark);
                Canvas.Box(-3.4f, -18, 6.8f, 3).Fill(0xFFB93A3E);
                return;
            }
            if (look.Body == "stepmender") // a rammer, wrapped where it meets the stone
            {
                Canvas.Stroke(3.6f, 3.6f, 0, -10, 0, -112).Shade(wood, 0, close, 0.3f, 0.6f);
                Canvas.Blob(-5, -26, 5, -26, 8, -6, 6, 3, -6, 3, -8, -6).Shade(Ramp.Of(0xB4A68C), 0.5f, close);
                foreach (float y in new[] { -20f, -12, -4 }) Canvas.Stroke(1.2f, 1.2f, -7, y, 7, y - 3).Within().Fill(Ramp.Of(0xB4A68C).Dark);
                return;
            }
            if (look.Body == "rower") // an oar, red where it meets the water
            {
                Canvas.Stroke(3.8f, 3.8f, 0, -30, 0, -118).Shade(wood, 0, close, 0.3f, 0.6f);
                Canvas.Blob(-3, -34, 3, -34, 6.4f, -20, 5.6f, 4, 0, 7, -5.6f, 4, -6.4f, -20).Shade(Ramp.Of(0xB0443E), 0.5f, close);
                Canvas.Stroke(1.2f, 1.2f, 0, -30, 0, 3).Within().Fill(Ramp.Of(0xB0443E).Line);
                return;
            }
            if (look.Body == "torchman")
            {
                Canvas.Stroke(3.6f, 3.4f, 0, -20, 0, -86).Shade(wood, 0, close, 0.3f, 0.6f);
                Canvas.Blob(-5, -84, 5, -84, 6, -96, 0, -102, -6, -96).Shade(Ramp.Of(0x4A3A3A), 0.3f, close);
                float f = sway * 0.6f;
                Canvas.Blob(-6, -94, 6, -94, 5 + f, -108, 1 + f * 2, -122, -4 + f, -108).Fill(0xFFF08A34);
                Canvas.Blob(-3, -95, 3, -95, 2 + f, -104, 0.6f + f, -112, -2.4f + f, -104).Fill(0xFFFFE08A);
                return;
            }
            Canvas.Stroke(3.6f, 3.6f, 0, 3, 0, -146).Shade(wood, 0, close, 0.3f, 0.6f);
            Canvas.Stroke(3.6f, 3.2f, 0, -146, 2, -152, 7, -155, 12, -152, 13, -145).Shade(wood, 0.3f, close);
            Canvas.Box(-2.4f, -62, 4.8f, 9).Shade(Ramp.Of(0xCFAE66), 0, close);
        }

        void Scabbard()
        {
            WeaponWear w = Gear.Weapons[look.Weapon ?? "sword"];
            if (!(w.Sheath is Ramp r)) return;
            float l = w.Length;
            Canvas.Stroke(5, 4, 0, -5, 0, l).Shade(r, 0, close, 0.34f, 0.62f);
            Canvas.Stroke(5.4f, 5.4f, 0, 4, 0, 7).Shade(Ramp.Of(0xE2B252), 0, false);
            Canvas.Stroke(5.4f, 5, 0, l - 4, 0, l + 1).Shade(Ramp.Of(0xE2B252), 0, false);
        }

        static readonly Ramp Steel = new Ramp(0xFF46536E, 0xFF7E93AE, 0xFFB9CCDC, 0xFFE4F0F6, 0xFFFFFFFF);

        /// <summary>Lies along x from the grip, tip to the right.</summary>
        public static void Sword(PixelCanvas c)
        {
            c.Poly(4, -2.8f, 48, -2.4f, 57, 0, 48, 2.4f, 4, 2.8f).Fill(Steel.Base);
            c.Poly(4, 0.2f, 52, 0.2f, 48, 2.6f, 4, 2.8f).Fill(Steel.Dark);
            c.Stroke(0.9f, 0.9f, 6, -1.6f, 46, -1.4f).Fill(Steel.Shine);
            c.Stroke(4, 3.6f, -11, 0, 2, 0).Shade(Ramp.Of(0x7A3038), 0.8f);
            c.Stroke(3, 3, 3.4f, -5.5f, 3.4f, 5.5f).Shade(Ramp.Of(0xE2B252), 0.3f);
            c.Oval(-12, 0, 2.6f, 2.6f).Shade(Ramp.Of(0xE2B252), 0.8f);
        }

        public static void Dao(PixelCanvas c)
        {
            c.Poly(4, -3.5f, 30, -4, 50, -9, 62, -13, 60, -3, 50, 5, 30, 7, 4, 4).Fill(Steel.Base);
            c.Poly(4, 1.5f, 30, 3.5f, 50, 1, 61, -6, 59, -2, 50, 5, 30, 7, 4, 4).Fill(Steel.Shine);
            c.Stroke(1.6f, 1.4f, 5, -2.6f, 30, -3, 50, -7.6f, 60, -11.6f).Fill(Steel.Dark);
            c.Stroke(4.4f, 4, -13, 1.5f, 2, 0).Shade(Ramp.Of(0x6A3A2C), 0.8f);
            c.Stroke(3.4f, 3.4f, 3.4f, -6.5f, 3.4f, 6.5f).Shade(Ramp.Of(0xC8923E), 0.3f);
            c.Stroke(2, 2, -14, 1, -18, 5, -17, 9).Fill(0xB93A3E);
        }

        // ---- head ----

        void Head(bool shut)
        {
            PixelCanvas c = Canvas;
            if (front) c.Poly(-4, 5, 4, 5, 4.4f, 13, 0.4f, 21, -4.4f, 13).Shade(skin.Darker(0.12f), 0.2f, false, 0, 0.55f);
            else c.Poly(-4, 5, 4, 5, side ? 3 : 4.4f, 15, side ? -5 : -4.4f, 14).Shade(skin.Darker(0.12f), 0.2f, close, 0, 0.3f);
            if (back) { c.Blob(-11, -12, 0, -17, 11, -12, 11, 4, 6, 11, -6, 11, -11, 4).Shade(skin, 0.4f, close); return; }
            if (side)
            {
                c.Poly(-7, -14, 6, -15, 9.4f, -9, 9.6f, -2, 12, 2.4f, 9.8f, 4, 10, 8, 7.5f, 11.6f, 3, 12, -3, 8, -7, 2).Shade(skin, 0.3f, close, 0.05f, 0.95f);
                c.Poly(-7, -2, -2, 3, 3, 12, -3, 8.5f, -7, 3).Within().Fill(skin.Dark);
            }
            else
            {
                float j = woman ? 0 : 1.1f;
                foreach (int m in new[] { -1, 1 }) c.Blob(m * 9.6f, -3, m * 12.8f, -3, m * 12, 4, m * 9.6f, 5).Shade(m < 0 ? skin : skin.Darker(0.15f), 0.4f, close);
                c.Poly(-10.6f, -10, -10.8f, 0, -9 - j * 0.3f, 6 + j, -5 - j * 0.6f, 10.6f, -1.6f - j, 12.4f, 1.6f + j, 12.4f, 5 + j * 0.6f, 10.6f, 9 + j * 0.3f, 6 + j, 10.8f, 0, 10.6f, -10, 5, -15, -5, -15).Shade(skin, 0.35f, close, 0.02f, 0.9f);
            }
            if (close) CloseFace(shut); else PlayFace(shut);
        }

        float Shadow => h.Bangs == Bangs.Swept ? 3 : h.Bangs == Bangs.Parted ? 5.4f : 8.5f; // how far down the fringe darkens the brow

        /// <summary>A face ten pixels wide: every pixel is placed by hand, so it never blurs when the head nods.</summary>
        void PlayFace(bool shut)
        {
            PixelCanvas c = Canvas;
            uint line = Ink.Outline, iris = Ink.Rgb(v.Eyes), white = 0xFFF8F4F0;
            void P(int x, int y, uint col) => c.Dot((x + 0.5f) * 2, (y + 0.5f) * 2, col); // canvas pixels from the middle of the head
            c.Box(-11, -12, 22, Shadow - 1).Within().Fill((x, y, old) => old == skin.Base || old == skin.Lite ? skin.Dark : old); // shade under the fringe
            if (side)
            {
                P(2, -1, line); P(3, -1, line);
                if (shut) { P(2, 0, line); P(3, 0, line); P(2, -1, skin.Base); P(3, -1, skin.Base); }
                else { P(2, 0, white); P(3, 0, Ink.Mix(iris, line, 0.35f)); P(3, 1, iris); }
                P(4, 4, skin.Line);
                if (v.Blind != 0) for (int x = -2; x <= 4; x++) { P(x, -1, v.Blind); P(x, 0, Ink.Mix(v.Blind, line, x == 4 ? 0.1f : 0.3f)); P(x, 1, Ink.Mix(v.Blind, line, 0.5f)); }
                if (v.Brow > 1.3f) { P(2, -3, v.Brows); P(3, -3, v.Brows); }
                if (v.Stubble) { P(2, 5, skin.Dark); P(3, 5, skin.Dark); P(1, 4, skin.Dark); }
                return;
            }
            foreach (int m in new[] { -1, 1 })
            {
                int inner = m < 0 ? -3 : 2, outer = m < 0 ? -4 : 3;
                if (shut) { P(inner, 1, line); P(outer, 1, line); }
                else
                {
                    P(inner, -1, line); P(outer, -1, line);
                    P(inner, 0, Ink.Mix(iris, line, 0.45f)); P(outer, 0, white);
                    P(inner, 1, Ink.Mix(iris, 0xFFFFFFFF, 0.18f)); P(outer, 1, Ink.Mix(white, skin.Dark, 0.3f));
                    if (v.Lashes) P(outer + m, -1, line);
                }
                if (v.Brow > 1.3f) { P(inner, -3 + (v.Frown > 0.8f ? 1 : 0), v.Brows); P(outer, -3, v.Brows); }
                if (woman) P(outer, 2, Ink.Mix(skin.Base, 0xFFE87A7A, 0.4f));
                if (v.Old) P(outer, 3, skin.Dark);
                if (v.Freckles) P(inner, 3, skin.Dark);
            }
            if (v.Blind != 0) for (int x = -5; x <= 4; x++) { P(x, -1, v.Blind); P(x, 0, Ink.Mix(v.Blind, line, 0.25f)); P(x, 1, Ink.Mix(v.Blind, line, 0.5f)); }
            P(0, 2, skin.Dark);
            uint lip = woman ? 0xFFC4505A : skin.Line;
            P(-1, 4, lip); P(0, 4, lip);
            if (v.Smile > 0.85f) { P(-2, 3, skin.Dark); P(1, 3, skin.Dark); }
            if (v.Stubble) { P(-3, 4, skin.Dark); P(2, 4, skin.Dark); P(-2, 5, skin.Dark); P(-1, 5, skin.Dark); P(0, 5, skin.Dark); P(1, 5, skin.Dark); }
            if (v.Scar) { P(3, -3, 0xFFC0484A); P(3, 2, 0xFFC0484A); P(4, 3, 0xFFC0484A); }
        }

        void CloseFace(bool shut)
        {
            PixelCanvas c = Canvas;
            uint line = Ink.Outline;
            c.Box(-12, -13, 26, Shadow).Within().Fill((x, y, old) => old == skin.Base || old == skin.Lite ? skin.Dark : old);
            float t = v.Tilt;
            void Eye(float x, int m, float w) // m points to the outer corner
            {
                float o = x + m * w, i = x - m * w, yo = 0.6f - t * 0.7f;
                if (shut) { Line(line, 0.9f, i, 1.4f, x, 2.4f, o, 1.4f); if (v.Lashes) Line(line, 0.6f, o, 1.4f, o + m, 2.2f); }
                else
                {
                    c.Blob(i - m * 0.3f, 0.8f, x - m * 0.6f, -2.6f, o - m * 0.4f, -2.4f + (0.4f - t) * 0.5f, o + m * 0.5f, yo, x + m * 0.8f, 3.1f, i, 2.4f).Fill(0xFFFBF8F4);
                    c.Oval(x + (side ? 0.5f : 0), 0.2f, w * 0.60f, 2.5f).Within().Fill(Ink.Rgb(v.Eyes));
                    c.Oval(x + (side ? 0.5f : 0), -0.9f, w * 0.56f, 1.3f).Within().Fill(Ink.Mix(Ink.Rgb(v.Eyes), line, 0.55f));
                    c.Oval(x + (side ? 0.5f : 0), 0.2f, 0.8f, 1.1f).Fill(line);
                    c.Box(x - 1.3f, -1.4f, 1, 1).Fill(0xFFFFFFFF);
                    c.Stroke(1, 1.3f, i - m * 0.4f, -0.4f, x - m * 0.8f, -2.4f, x + m * 0.8f, -2.7f, o, yo - 1.2f, o + m * (v.Lashes ? 1.2f : 0.4f), yo - (v.Lashes ? 0.9f : 0.3f)).Fill(line);
                    Line(skin.Line, 0.5f, x + m * 0.6f, 3, o - m * 0.2f, 2);
                }
                float by = -5.4f;
                c.Stroke(0.9f * v.Brow, 0.5f * v.Brow, x - m * (w + 0.2f), by + v.Frown * 1.2f, x + m * 0.6f, by - 1 - t * 0.4f, x + m * (w + 0.8f), by + 0.4f - t * 0.6f).Fill(v.Brows);
                if (v.Old) { Line(skin.Dark, 0.6f, i, 4.4f, x + m, 5); Line(skin.Dark, 0.6f, o + m * 1.2f, 1, o + m * 2.2f, 0.4f); Line(skin.Dark, 0.6f, o + m * 1.2f, 2, o + m * 2.2f, 2.6f); }
                if (woman) c.Oval(o - m * 0.4f, 5, 1.8f, 0.9f).Within().Fill(Ink.Mix(skin.Base, 0xFFE87A7A, 0.32f));
                if (v.Freckles) for (int n = 0; n < 3; n++) c.Dot(x + (n - 1) * 1.5f, 4.6f + n % 2, skin.Dark);
            }
            float mouth = 8.2f;
            if (v.Blind != 0) c.Box(-12, -3.4f, 26, 6.6f).Within().Fill(v.Blind);
            uint lip = woman ? 0xFFC4505A : Ink.Mix(skin.Line, skin.Dark, 0.3f);
            if (side)
            {
                Eye(6.2f, 1, 2);
                Line(skin.Line, 0.6f, 11.4f, 3.2f, 10, 3.8f);
                Line(lip, 0.8f, 10, 7.4f, 7.6f, 7.2f - v.Smile * 0.8f);
                if (v.Stubble) for (int n = 0; n < 12; n++) c.Dot(3 + n % 6 * 1.2f, 9.6f + n / 6 * 1.2f + n % 2 * 0.5f, skin.Dark);
                Line(skin.Dark, 0.7f, -1, -1.4f, -2.6f, 0, -2, 3);
                return;
            }
            Eye(-5, -1, 2.7f); Eye(5, 1, 2.7f);
            Line(skin.Dark, 0.8f, 0.9f, 2, 1.1f, 4.4f); Line(skin.Line, 0.6f, -0.6f, 5.1f, 0.8f, 5.1f);
            float w0 = woman ? 2 : 2.5f;
            Line(lip, woman ? 1 : 0.8f, -w0, mouth - v.Smile * 0.9f, 0, mouth + 0.2f, w0, mouth - v.Smile * 0.9f);
            if (woman) Line(Ink.Mix(lip, skin.Base, 0.4f), 0.7f, -0.9f, mouth + 1.1f, 0.9f, mouth + 1.1f); else Line(skin.Dark, 0.6f, -1, mouth + 1.8f, 1, mouth + 1.8f);
            if (v.Stubble) for (int n = 0; n < 26; n++) { float a = 0.35f + n / 25f * 2.45f; c.Dot((float)Math.Cos(a) * (6.8f + n % 3), 3.4f + (float)Math.Sin(a) * (5.4f + n % 3), skin.Dark); }
            if (v.Scar) { c.Stroke(0.9f, 0.7f, 7.4f, -7, 6.6f, -3.4f).Fill(0xFFC0484A); c.Stroke(0.9f, 0.6f, 6.4f, 3.4f, 7.4f, 8).Fill(0xFFC0484A); }
        }

        // ---- hair ----

        static readonly float[][] Fringes =
        {
            new[] { 9.4f, -4, 7.6f, -8, 3.6f, -11, 0.6f, -14.4f, -3, -11, -7.4f, -8, -9.4f, -4 },
            new[] { 9.4f, -3, 7, -6, 5.4f, -2.4f, 3.4f, -7.6f, 0.4f, -3.6f, -1.6f, -8.6f, -5.4f, -4, -6.8f, -8, -9.2f, -3.4f },
            new[] { 9.6f, -1, 7.4f, -6.4f, 5.2f, -1.6f, 3, -7, 0.6f, -2.4f, -2, -7, -4.2f, -1.6f, -6.8f, -6.4f, -9.6f, -1 },
            new[] { 9.2f, -7, 5.4f, -11, 0, -12.4f, -5.4f, -11, -9.2f, -7 },
            new[] { 9.4f, -3.4f, 5, -4.4f, 4.4f, -3.4f, 0, -4.4f, -0.6f, -3.4f, -5, -4.4f, -9.4f, -3.4f }
        };

        void Hair()
        {
            PixelCanvas c = Canvas;
            Ramp r = h.Color;
            float s = sway * 0.5f * (side ? dir : 1);
            if (back)
            {
                c.Blob(-13, -8, -11, -18, 0, -21, 11, -18, 13, -8, 13, 6, 7, 13, 0, 11, -7, 13, -13, 6).Shade(r, 0.45f, close, 0.26f, 0.64f);
                foreach (float x in new[] { -6f, 0, 6 }) Line(r.Dark, 0.9f, x * 0.4f, -15, x, 8);
                Gloss(-7, -11, -2, -13.5f);
            }
            else if (side)
            {
                // seen from the side the face looks to the right
                shape.Clear();
                foreach (Vec2 q in Pairs(9.4f, -10, 7, -16, 1, -19.6f, -5, -19.4f, -11, -15.5f, -13.6f, -8, -12.6f, 2, -9, 9, -5, 8, -3.4f, 2)) shape.Add(q);
                switch (h.Bangs)
                {
                    case Bangs.Swept: foreach (Vec2 q in Pairs(-2, -4, 1, -9, 6, -11.6f)) shape.Add(q); break;
                    case Bangs.Parted: foreach (Vec2 q in Pairs(-1, -3, 2, -8, 5, -7, 7.6f, -11)) shape.Add(q); break;
                    default: foreach (Vec2 q in Pairs(-0.6f, -2, 1.6f, -7, 4, -2.6f, 5.6f, -7, 8.6f, -3)) shape.Add(q); break;
                }
                c.Poly(shape).Shade(r, 0.45f, close, 0.24f, 0.7f);
                Line(r.Dark, 0.9f, -1, -17, -8, -10, -9, 4); if (close) Line(r.Dark, 0.8f, 2, -17, -2, -11, -4, -3);
                Gloss(-7, -13, 0, -15.6f);
                if (h.Locks > 0) c.Poly(-3.4f, -5, 0.6f, -5, 0.8f + s * 0.4f, h.Locks * 0.6f, -1.6f + s, h.Locks, -3.6f + s * 0.4f, h.Locks * 0.5f).Shade(r, 0.1f, close);
                if (h.Loose) { c.Poly(-3, -19, 1, -22.4f, 1.6f, -18.6f).Shade(r, 0.2f); c.Poly(-11, 2, -15.6f, 8, -8, 7).Shade(r, 0.2f); }
            }
            else
            {
                if (h.Locks > 0)
                    foreach (int m in new[] { -1, 1 })
                    {
                        float l = h.Locks + (m > 0 ? 0 : 2);
                        c.Poly(m * 12.4f, -8, m * 8.6f, -6, m * 9 + s * 0.3f, l * 0.45f, m * 9.6f + s, l, m * 12.4f + s * 0.7f, l * 0.62f, m * 13.2f, 0).Shade(r, 0.1f, close);
                    }
                shape.Clear();
                foreach (Vec2 q in Pairs(-12, 2, -13.2f, -6, -11.4f, -13.6f, -6, -18.6f, 0, -20, 6, -18.6f, 11.4f, -13.6f, 13.2f, -6, 12, 2)) shape.Add(q);
                foreach (Vec2 q in Pairs(Fringes[(int)h.Bangs])) shape.Add(q);
                c.Poly(shape).Shade(r, 0.5f, close, 0.26f, 0.66f);
                if (h.Bangs == Bangs.Parted) { Line(r.Dark, 0.9f, 0.4f, -19, 0.6f, -14); Line(r.Dark, 0.8f, 2, -17, 8, -9); Line(r.Dark, 0.8f, -2, -17, -8, -9); }
                else if (h.Bangs == Bangs.Swept) for (int i = -2; i <= 2; i++) Line(r.Dark, 0.8f, i * 1.6f, -18.6f, i * 3.6f, -12);
                else { Line(r.Dark, 0.8f, 2, -18, 4, -8); Line(r.Dark, 0.8f, -2, -18, -3.4f, -8); }
                Gloss(-8.4f, -12, -3, -15);
                if (close) Gloss(3, -15.4f, 7, -13.4f);
                if (h.Loose) { c.Poly(-3, -19, 1.6f, -23.4f, 2.4f, -19).Shade(r, 0.2f); c.Poly(-12, -8, -16, -2, -11, -2).Shade(r, 0.2f); c.Poly(12, -6, 15.6f, 1, 11, 0).Shade(r, 0.2f, false, 0, 0.4f); }
                if (h.Streak) { c.Poly(-0.6f, -18.6f, 2.4f, -18, 7.6f, -9, 5, -8.6f).Fill(0xFFE6E4EE); Line(0xFFB4B2C8, 0.8f, 1, -17, 6, -8.8f); }
                if (h.Braid) FrontBraid(s);
                if (h.Pin != 0 && h.Top == Top.None) { c.Poly(9, -8, 15, -14, 12, -5).Fill(h.Pin); c.Oval(10.6f, -5.6f, 1.6f, 1.6f).Fill(0xF4E8A0); }
            }
            if (back && h.Braid) for (int i = 0; i < 6; i++) c.Oval(s * i * 0.3f, 10 + i * 5, 3.6f - i * 0.25f, 3.2f).Shade(r, 0.6f, close);
            if (side && h.Braid) for (int i = 0; i < 5; i++) c.Oval(-6 + i * 0.8f + s * i * 0.2f, 8 + i * 5, 3.2f - i * 0.25f, 3).Shade(r, 0.6f, close);
            if (h.Banded)
            {
                if (side) c.Poly(9.6f, -10.6f, -12.6f, -9.6f, -13, -6, 9.8f, -7).Within().Shade(h.Band, 0, close);
                else c.Poly(-13, -8.6f, 0, -10.8f, 13, -8.6f, 13, -5.4f, 0, -7.4f, -13, -5.4f).Within().Shade(h.Band, 0, close);
                if (!front) c.Stroke(2.6f, 1.6f, side ? -12 : 2, -7, (side ? -17 : 5) + s, -1, (side ? -19 : 4) + s * 1.6f, 7).Shade(h.Band, 0, false);
                else if (h.Tail) c.Stroke(2.8f, 1.6f, 11, -9, 16 + s, -8, 19 + s * 1.5f, -2).Shade(h.Band, 0, false);
            }
            if (h.Headscarf)
            {
                if (side) c.Blob(9, -9, 6, -20, -8, -22, -15, -12, -13, 1, -6, -3).Shade(h.Band, 0.5f, close);
                else if (back) c.Blob(-13, -6, -11, -21, 11, -21, 13, -6, 8, 6, -8, 6).Shade(h.Band, 0.5f, close);
                else c.Poly(-13.2f, -5, -12.4f, -14, -6.6f, -20, 0, -21.4f, 6.6f, -20, 12.4f, -14, 13.2f, -5, 6, -9.4f, 0, -10.6f, -6, -9.4f).Shade(h.Band, 0.5f, close);
                foreach (Vec2 q in Pairs(-7, -12, -1, -14, 5, -12.6f, -3.4f, -18, 3, -18)) c.Oval(q.X, q.Y, 0.9f, 0.9f).Within().Fill(0xFFF8E6C8);
            }
        }

        static IEnumerable<Vec2> Pairs(params float[] xy) { for (int i = 0; i + 1 < xy.Length; i += 2) yield return new Vec2(xy[i], xy[i + 1]); }

        void Gloss(float x0, float y0, float x1, float y1)
        {
            Line(h.Color.Lite, close ? 1.6f : 1, x0, y0, (x0 + x1) / 2, (y0 + y1) / 2 - 0.8f, x1, y1);
            if (close) Line(h.Color.Shine, 0.7f, x0 + 0.6f, y0 - 0.2f, (x0 + x1) / 2, (y0 + y1) / 2 - 1);
        }

        void FrontBraid(float s)
        {
            for (int i = 0; i < 8; i++) Canvas.Oval(10.5f + s * i * 0.12f + (i % 2 == 0 ? -0.5f : 0.5f), 5 + i * 4.4f, 3.1f - i * 0.12f, 2.9f).Shade(h.Color, 0.7f, close);
            Canvas.Oval(10.5f + s, 40.5f, 2.6f, 1.8f).Shade(h.Band, 0.4f, close);
            Canvas.Poly(8.6f + s, 42, 12.4f + s, 42, 11 + s, 49).Shade(h.Color, 0.2f, close);
        }

        void LongHair()
        {
            const Slot S = Slot.HairLong;
            float w = side ? 7 : 11.5f, lean = side ? -dir * 2 : 0;
            Bent(S, -w * 0.8f, -10, w * 0.8f, -10, w + 0.6f, 6, w + 1.4f + lean, 26, w * 0.86f + lean, 46, w * 0.62f + lean, 39, w * 0.36f + lean, 53, 0 + lean, 43, -w * 0.3f + lean, 56, -w * 0.56f + lean, 41, -w * 0.88f + lean, 49, -w - 1.4f + lean, 26, -w - 0.6f, 6).Shade(h.Color, 0.1f, close, 0.2f, 0.66f);
            Line(S, h.Color.Dark, 0.9f, -w * 0.4f, 6, -w * 0.46f + lean, 40); Line(S, h.Color.Dark, 0.9f, w * 0.3f, 6, w * 0.36f + lean, 42);
            Line(S, h.Color.Lite, 0.9f, -w * 0.7f, 10, -w * 0.8f + lean, 30);
            if (back && h.Bangs != Bangs.Blunt) { Vec2 q = puppet.Bend(S, 0, 3); Canvas.Oval(q.X, q.Y, 3.4f, 2).Shade(h.Band, 0.4f, close); Canvas.Stroke(1.8f, 1.2f, q.X, q.Y, q.X - 3 + sway * 0.3f, q.Y + 10).Shade(h.Band, 0); Canvas.Stroke(1.8f, 1.2f, q.X, q.Y, q.X + 3 + sway * 0.3f, q.Y + 9).Shade(h.Band, 0); }
        }

        void Tail()
        {
            const Slot S = Slot.Tail;
            float m = side ? -dir : front ? 1 : -1; // it streams behind, and to one side when seen end on
            Bent(S, -2.5f, -4, 3 * m + 2, -6, 9 * m, -2, 14 * m, 8, 13 * m, 26, 15 * m, 46, 10 * m, 38, 8.4f * m, 52, 5.4f * m, 34, 4 * m, 16, 0, 4).Shade(h.Color, 0.2f, close);
            Line(S, h.Color.Lite, 1, 5 * m, 0, 9.6f * m, 9, 9 * m, 24);
            Line(S, h.Color.Dark, 1, 8 * m, 2, 11.6f * m, 14, 11 * m, 36);
        }

        void Knot()
        {
            PixelCanvas c = Canvas;
            Ramp r = h.Color;
            switch (h.Top)
            {
                case Top.Bun: case Top.PinnedBun:
                    c.Oval(0, -5.6f, 6, 5.2f).Shade(r, 0.8f, close);
                    c.Box(-4.6f, -2.6f, 9.2f, 3.2f).Shade(h.Band, 0, close);
                    Gloss(-3.4f, -7.4f, 0.4f, -9.2f);
                    if (h.Top == Top.PinnedBun) { c.Stroke(1.6f, 1.6f, -10, -3.6f, 11, -7.6f).Fill(h.Pin); c.Oval(11.6f, -7.8f, 2, 2).Shade(Ramp.Of(0x6FD6B4), 0.8f); }
                    break;
                case Top.Crown:
                    c.Oval(0, -6, 5.2f, 5).Shade(r, 0.8f, close);
                    c.Poly(-5.6f, 1, 5.6f, 1, 6, -4.4f, 3, -3, 0, -7.4f, -3, -3, -6, -4.4f).Shade(Ramp.Of(h.Pin), 0.2f, close);
                    c.Stroke(1.4f, 1.4f, -9.6f, -2.4f, 9.6f, -2.4f).Shade(Ramp.Of(h.Pin), 0);
                    c.Oval(0, -2.4f, 1.4f, 1.4f).Fill(h.Band.Base);
                    break;
                case Top.Twin:
                    foreach (int m in side ? new[] { 0 } : new[] { -1, 1 })
                    {
                        c.Oval(m * 10, -0.6f, 5.8f, 5.6f).Shade(r, 0.8f, close);
                        c.Stroke(2.2f, 2.2f, m * 6.4f, 4, m * 10, 4.8f, m * 12.8f, 3.4f).Shade(h.Band, 0);
                        c.Stroke(1.6f, 1.2f, m * 11, 5, m * 13 + sway * 0.4f, 13).Shade(h.Band, 0);
                    }
                    break;
                case Top.Tuft:
                    for (int i = -2; i <= 2; i++) c.Poly(-2.4f + i, 1, 2.4f + i, 1, i * 4.6f + sway * 0.2f, -13 + Math.Abs(i) * 2.6f).Shade(i % 2 == 0 ? r : r.Darker(0.2f), 0.2f, close);
                    c.Box(-4, -2, 8, 3).Shade(h.Band, 0, close);
                    break;
                case Top.NapeBun:
                    if (front) { if (h.Pin != 0) { c.Stroke(1.4f, 1.4f, 9, 14, 15, 11).Fill(h.Pin); c.Poly(14, 12, 18, 7, 20, 12).Fill(h.Pin); } break; }
                    float x = side ? -11 : 0;
                    c.Oval(x, 23, 5.6f, 5).Shade(r, 0.8f, close);
                    Line(r.Dark, 0.9f, x - 3, 21, x + 3, 25);
                    if (h.Pin != 0) { c.Stroke(1.4f, 1.4f, x - 8, 26, x + 7, 20).Fill(h.Pin); c.Poly(x + 6, 21, x + 10, 15, x + 12, 21).Fill(h.Pin); }
                    break;
            }
        }

        void Hat()
        {
            PixelCanvas c = Canvas;
            Ramp straw = Ramp.Of(look.Head == "head.angler" ? 0xB4B06A : 0xDDB765);
            if (look.Head == "head.angler") c.Poly(0, -18, 31, 7, 28, 10, 14, 12.6f, 0, 13.4f, -14, 12.6f, -28, 10, -31, 7).Shade(Ramp.Of(0x7E8A4A), 0.2f, close); // the under layer
            c.Poly(0, -26, 4, -22, 29, 3, 27, 6, 14, 8.6f, 0, 9.4f, -14, 8.6f, -27, 6, -29, 3, -4, -22).Shade(straw, 0.25f, close, 0.24f, 0.62f, true);
            for (int i = -2; i <= 2; i++) Line(straw.Dark, 0.8f, i * 1.2f, -22, i * 11, 8);
            Line(straw.Dark, 0.8f, -11, -13, 0, -10.6f, 11, -13); Line(straw.Dark, 0.8f, -21, -3, 0, 1, 21, -3);
            if (look.Head == "head.hat") { c.Poly(9, -7, 15, -5, 17, 1, 11, 0).Fill(straw.Line); Line(straw.Lite, 0.8f, 10, -7.4f, 16, -4); } // the hole
            if (look.Head == "head.angler") c.Stroke(1.6f, 1.6f, 13, 9, 15, 15, 14, 20 + sway * 0.1f).Fill(0xFFC8383A); // so that it is not taken for the other one
            Line(straw.Line, 1.2f, -28, 4.4f, -14, 7.8f, 0, 8.8f, 14, 7.8f, 28, 4.4f);
        }
    }
}
