using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

/// <summary>
/// Puts finished parts together the way FigureRig does at rest, so a character can be judged without opening Unity.
/// Joint positions here repeat FigureRig.Show for a standing pose.
/// </summary>
static partial class ArtGen
{
    sealed class Piece { public Bitmap Picture; public float PivotX, PivotY, Ppu; }
    static readonly Dictionary<string, Piece> pieces = new Dictionary<string, Piece>();

    sealed class Outfit { public string Body, Hair, Weapon, Pack; public bool Hat, Scabbard; public float Stance = 8, Broad = 1; }

    static void Place(Graphics g, string name, float x, float y, float degrees = 0, float stretch = 1, bool flip = false, float widen = 1)
    {
        if (!pieces.TryGetValue(name, out Piece p)) return;
        GraphicsState st = g.Save();
        g.TranslateTransform(x, y);
        g.RotateTransform(-degrees);
        g.ScaleTransform(flip ? -widen : widen, stretch);
        float k = FigurePpu / p.Ppu;
        g.DrawImage(p.Picture, new RectangleF(-p.PivotX * k, -p.PivotY * k, p.Picture.Width * k, p.Picture.Height * k), new RectangleF(0, 0, p.Picture.Width, p.Picture.Height), GraphicsUnit.Pixel);
        g.Restore(st);
    }

    static void Hang(Graphics g, string name, PointF a, PointF b, float length)
    {
        float dx = b.X - a.X, dy = b.Y - a.Y;
        Place(g, name, a.X, a.Y, (float)(Math.Atan2(dx, dy) * 180 / Math.PI), Math.Max(0.35f, (float)Math.Sqrt(dx * dx + dy * dy) / length));
    }

    /// <summary>view: 0 front, 1 facing right, 2 back. Feet at (0,0).</summary>
    static void Stand(Graphics g, Outfit o, int view)
    {
        bool side = view == 1;
        string b = o.Body + "_", v = side ? "side" : view == 2 ? "back" : "front";
        PointF hip = P(0, -56), head = P(side ? 2 : 0, -111);
        float rx = (view == 0 ? -10.4f : 10.4f) * o.Broad;
        PointF sr = P(side ? -1 : rx, -92), sl = P(side ? 2 : -rx, -92), hr = side ? P(8, -54) : P(rx * 1.42f, -53), hl = side ? P(5, -53) : P(-rx * 1.36f, -53);
        float blade = side ? -0.7f : view == 2 ? -0.95f : -2.1f;

        void Arm(PointF s, PointF h)
        {
            PointF e = P((s.X + h.X) / 2 + (side ? -3 : Math.Sign(s.X) * 3.5f), (s.Y + h.Y) / 2 + 2);
            Hang(g, b + "upperarm", s, e, 19);
            Place(g, b + "drape", e.X + (h.X - e.X) * 0.72f, e.Y + (h.Y - e.Y) * 0.72f);
            Hang(g, b + "forearm", e, h, 20);
            Place(g, b + "hand", h.X, h.Y, (float)(Math.Atan2(h.X - e.X, h.Y - e.Y) * 180 / Math.PI));
        }
        void Leg(int i)
        {
            PointF foot = P(side ? i * 2.5f : i * o.Stance, -4), top = P(side ? 0 : i * 4.2f, -56), knee = P((top.X + foot.X) / 2 + (side ? 2 : i), (top.Y + foot.Y) / 2 - 1);
            Hang(g, b + "thigh", top, knee, 26);
            Hang(g, b + "shin", knee, foot, 26);
            Place(g, b + (side ? "boot_side" : "boot_front"), foot.X, foot.Y);
        }
        void Weapon() { if (o.Weapon != null) Place(g, o.Weapon, hr.X, hr.Y, blade * 180 / (float)Math.PI); }
        void Long()
        {
            Place(g, "hair_" + o.Hair + "_long", head.X - (side ? 7 : 0), head.Y - 2, side ? -4 : 0, 1, false, side ? 0.6f : 1);
            Place(g, "hair_" + o.Hair + "_tail", head.X - (side ? 6 : 0), head.Y - 14, 0, 1, view == 0);
        }
        void Pack() { if (o.Pack != null) Place(g, o.Pack, side ? -13 : 0, -84, 0, 1, false, side ? 0.7f : 1); }
        void Scabbard() { if (o.Scabbard) Place(g, "scabbard", side ? -3 : -rx * 0.62f, hip.Y - 1, side ? -38 : rx > 0 ? -28 : 28); }
        void Trunk() { Leg(-1); Leg(1); Place(g, b + "skirt_" + v, hip.X, hip.Y); Place(g, b + "torso_" + v, hip.X, hip.Y); }
        void Face() { Place(g, b + "head_" + v, head.X, head.Y); Place(g, "hair_" + o.Hair + "_" + (view == 2 ? "cap" : v), head.X, head.Y); }
        void Top() { Place(g, o.Hat ? "hat" : "hair_" + o.Hair + "_knot", head.X - (side ? 2 : 0), head.Y - (o.Hat ? 11 : 16)); }

        if (view == 0) { Pack(); Long(); Trunk(); Scabbard(); Arm(sl, hl); Weapon(); Arm(sr, hr); Face(); Top(); }
        else if (view == 1) { Arm(sl, hl); Scabbard(); Pack(); Trunk(); Long(); Face(); Top(); Weapon(); Arm(sr, hr); }
        else { Weapon(); Arm(sr, hr); Arm(sl, hl); Trunk(); Scabbard(); Place(g, b + "head_back", head.X, head.Y); Long(); Place(g, "hair_" + o.Hair + "_cap", head.X, head.Y); Pack(); Top(); }
    }

    static readonly Outfit[] Cast =
    {
        new Outfit { Body = "player_short", Hair = "loose", Weapon = "sword", Scabbard = true }, new Outfit { Body = "player_wide", Hair = "topknot", Weapon = "sword", Scabbard = true },
        new Outfit { Body = "duelist", Hair = "duelist", Weapon = "dao", Stance = 11, Broad = 1.12f }, new Outfit { Body = "ferryman", Hair = "ferryman", Hat = true, Stance = 7 },
        new Outfit { Body = "fisher", Hair = "fisher", Stance = 7 }, new Outfit { Body = "herbalist", Hair = "herbalist", Pack = "pack_basket" }, new Outfit { Body = "porter", Hair = "porter", Stance = 10, Broad = 1.16f }
    };

    /// <summary>Everybody from the front, from the side and from behind, with a close-up of each face.</summary>
    static void Sheet(string file)
    {
        const int step = 300;
        using (var bmp = new Bitmap(step * Cast.Length, 1500, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(C(214, 210, 202));
            for (int i = 0; i < Cast.Length; i++)
            {
                void At(float x, float y, float scale, int view)
                {
                    g.ResetTransform();
                    g.TranslateTransform(i * step + x, y);
                    g.ScaleTransform(scale, scale);
                    Oval(g, Color.FromArgb(60, 30, 26, 40), 0, 1, 17, 4.4f);
                    Stand(g, Cast[i], view);
                }
                At(150, 740, 5, 0);
                At(80, 1130, 2.5f, 1);
                At(222, 1130, 2.5f, 2);
                var frame = new Rectangle(i * step + 10, 1185, step - 20, 300);
                g.ResetTransform();
                using (var b = new SolidBrush(C(58, 66, 86))) g.FillRectangle(b, frame);
                g.SetClip(frame);
                At(150, 1335 + 6.4f * 108, 6.4f, 0);
                g.ResetClip();
            }
            bmp.Save(file, ImageFormat.Png);
        }
    }
}
