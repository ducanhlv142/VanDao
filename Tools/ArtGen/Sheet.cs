using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using VanDao;
using VanDao.Core;

/// <summary>The cast and its movements for a person to look at, posed by the same Puppet the game uses.</summary>
static partial class ArtGen
{
    sealed class Piece { public Bitmap Picture; public float PivotX, PivotY, Ppu; public byte[] Raw; }
    static Dictionary<string, Piece> pieces = new Dictionary<string, Piece>();

    static void Stiff(Graphics g, Piece p, Placed at, bool flip, Tone? tone = null)
    {
        GraphicsState st = g.Save();
        g.TranslateTransform(at.X, at.Y);
        g.RotateTransform(-at.Degrees);
        g.ScaleTransform(flip ? -at.ScaleX : at.ScaleX, at.ScaleY);
        float k = FigurePpu / p.Ppu;
        float w = p.Picture.Width * k, h = p.Picture.Height * k;
        using (var how = new ImageAttributes())
        {
            Tone t = tone ?? new Tone(1, 1, 1);
            how.SetColorMatrix(new ColorMatrix { Matrix00 = t.R, Matrix11 = t.G, Matrix22 = t.B });
            g.DrawImage(p.Picture, new[] { P(-p.PivotX * k, -p.PivotY * k), P(w - p.PivotX * k, -p.PivotY * k), P(-p.PivotX * k, h - p.PivotY * k) }, new RectangleF(0, 0, p.Picture.Width, p.Picture.Height), GraphicsUnit.Pixel, how);
        }
        g.Restore(st);
    }

    /// <summary>Software version of the bent strip: every pixel is looked up in the straight picture, so there are no seams.</summary>
    static void Bent(Graphics g, Piece p, Puppet puppet, Slot slot, bool flip)
    {
        const int Rings = 18, Fine = 8, W = 150 * Fine, H = 190 * Fine;
        int sw = p.Picture.Width, sh = p.Picture.Height;
        if (p.Raw == null)
        {
            BitmapData s = p.Picture.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            p.Raw = new byte[sw * sh * 4];
            Marshal.Copy(s.Scan0, p.Raw, 0, p.Raw.Length);
            p.Picture.UnlockBits(s);
        }
        float k = FigurePpu / p.Ppu, ox = 75, oy = 150;
        var o = new byte[W * H * 4];
        PointF Point(float u, float v)
        {
            Vec2 q = puppet.Bend(slot, (u - p.PivotX) * k * (flip ? -1 : 1), (v - p.PivotY) * k);
            return P((q.X + ox) * Fine, (q.Y + oy) * Fine);
        }
        void Triangle(PointF a, PointF b, PointF c, PointF ta, PointF tb, PointF tc)
        {
            float area = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
            if (Math.Abs(area) < 1e-4f) return;
            int x0 = Math.Max(0, (int)Math.Min(a.X, Math.Min(b.X, c.X))), x1 = Math.Min(W - 1, (int)Math.Max(a.X, Math.Max(b.X, c.X)) + 1);
            int y0 = Math.Max(0, (int)Math.Min(a.Y, Math.Min(b.Y, c.Y))), y1 = Math.Min(H - 1, (int)Math.Max(a.Y, Math.Max(b.Y, c.Y)) + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float wb = ((px - a.X) * (c.Y - a.Y) - (c.X - a.X) * (py - a.Y)) / area, wc = ((b.X - a.X) * (py - a.Y) - (px - a.X) * (b.Y - a.Y)) / area, wa = 1 - wb - wc;
                    if (wa < -1e-3f || wb < -1e-3f || wc < -1e-3f) continue;
                    float u = wa * ta.X + wb * tb.X + wc * tc.X - 0.5f, v = wa * ta.Y + wb * tb.Y + wc * tc.Y - 0.5f;
                    int iu = (int)Math.Floor(u), iv = (int)Math.Floor(v), at = (y * W + x) * 4;
                    float fu = u - iu, fv = v - iv;
                    if (iu < 0 || iv < 0 || iu + 1 >= sw || iv + 1 >= sh) continue;
                    int i = (iv * sw + iu) * 4;
                    for (int ch = 0; ch < 4; ch++)
                        o[at + ch] = (byte)((p.Raw[i + ch] * (1 - fu) + p.Raw[i + 4 + ch] * fu) * (1 - fv) + (p.Raw[i + sw * 4 + ch] * (1 - fu) + p.Raw[i + sw * 4 + 4 + ch] * fu) * fv + 0.5f);
                }
        }
        for (int r = 0; r + 1 < Rings; r++)
        {
            float v0 = sh * r / (Rings - 1f), v1 = sh * (r + 1) / (Rings - 1f);
            PointF a = Point(0, v0), b = Point(sw, v0), c = Point(0, v1), d = Point(sw, v1);
            Triangle(a, b, c, P(0, v0), P(sw, v0), P(0, v1));
            Triangle(c, b, d, P(0, v1), P(sw, v0), P(sw, v1));
        }
        using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppPArgb))
        {
            BitmapData t = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            Marshal.Copy(o, 0, t.Scan0, o.Length);
            bmp.UnlockBits(t);
            g.DrawImage(bmp, new RectangleF(-ox, -oy, 150, 190), new RectangleF(0, 0, W, H), GraphicsUnit.Pixel);
        }
    }

    static void Person(Graphics g, Puppet puppet, in Look look, in Pose p, bool shut = false)
    {
        foreach (Slot s in Puppet.Order(p.Facing))
        {
            if (s == Slot.Weapon && !p.HasBlade || s >= Slot.Wound0 && s <= Slot.Wound2) continue;
            if (shut && s == Slot.Eyes) continue;
            string name = Puppet.SpriteOf(s, look, p.Facing);
            if (shut && s == Slot.Head) name += "_shut";
            if (name == null || !pieces.TryGetValue(name, out Piece piece)) { if (name != null && !Puppet.Optional(s)) throw new KeyNotFoundException(name); continue; }
            if (Puppet.Bends(s)) Bent(g, piece, puppet, s, Puppet.Flipped(s, look, p.Facing)); else Stiff(g, piece, puppet.At[(int)s], Puppet.Flipped(s, look, p.Facing), s == Slot.Head || s == Slot.HandL || s == Slot.HandR ? look.Skin : null);
        }
    }

    static Look[] Cast()
    {
        var a = Wardrobe.Self(false, false);
        var b = Wardrobe.Self(true, true);
        return new[] { a, b, Wardrobe.Duelist, Wardrobe.Ferryman, Wardrobe.Of("fisher").Look, Wardrobe.Of("herbalist").Look, Wardrobe.Of("porter").Look, Wardrobe.Of("healer").Look, Wardrobe.Sister, Wardrobe.Of("abbot").Look, Wardrobe.Of("novice").Look, Wardrobe.Of("wanderer").Look };
    }

    static void Canvas(string file, int w, int h, Action<Graphics> draw)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(C(214, 210, 202));
            draw(g);
            bmp.Save(file, ImageFormat.Png);
        }
    }

    static void Stand(Graphics g, float x, float y, float scale)
    {
        g.ResetTransform();
        g.TranslateTransform(x, y);
        g.ScaleTransform(scale, scale);
        Oval(g, Color.FromArgb(60, 30, 26, 40), 0, 1, 17, 4.4f);
    }

    /// <summary>What the player can choose: every face, coat, hair, skin and build at least once.</summary>
    static void SelfSheet(string file)
    {
        string[] faces = { "face.calm", "face.sharp", "face.gentle", "face.bold" }, skins = { "skin_tone.fair", "skin_tone.ivory", "skin_tone.honey", "skin_tone.brown" }, builds = { "build.slim", "build.even", "build.sturdy", "build.tall" };
        string[] coats = { "outer.ferry_short", "outer.wide_sleeve", "outer.hemp", "outer.night" }, hairs = { "hair.loose_long", "hair.topknot", "hair.half_up", "hair.bun", "hair.braid", "hair.twin_buns", "hair.short" };
        Canvas(file, 2000, 1500, g =>
        {
            for (int i = 0; i < 8; i++)
            {
                Look k = Wardrobe.Self(i < 4 ? "sex.male" : "sex.female", faces[i % 4], skins[(i + i / 4) % 4], hairs[(i * 3 + 1) % 7], builds[i % 4], coats[(i + i / 4) % 4]), h = Wardrobe.Self(i < 4 ? "sex.male" : "sex.female", faces[0], skins[1], hairs[i % 7], builds[1], coats[i / 2]);
                void At(Look who, float x, float y, float scale, Facing f, bool shut = false)
                {
                    var p = new Pose { Facing = f, Time = 1 + i, HasBlade = scale < 5, BladeAngle = Puppet.RestAngle(f) };
                    var puppet = new Puppet();
                    puppet.Solve(p, who, 0);
                    Stand(g, x, y, scale);
                    Person(g, puppet, who, p, shut);
                }
                var frame = new Rectangle(i * 250 + 5, 5, 240, 290);
                g.ResetTransform();
                g.SetClip(frame);
                At(k, i * 250 + 125, 160 + 7 * (46 + 56 * k.Tall), 7, Facing.Front);
                g.ResetClip();
                At(k, i * 250 + 125, 780, 3.6f, Facing.Front);
                At(h, i * 250 + 65, 1130, 2.4f, Facing.Right);
                At(h, i * 250 + 185, 1130, 2.4f, Facing.Back);
                At(h, i * 250 + 65, 1470, 2.4f, Facing.Front, i == 7);
                At(k, i * 250 + 185, 1470, 2.4f, Facing.Left);
            }
        });
    }

    /// <summary>Everybody from the front, from the side and from behind, with a close-up of each face; next to it a second sheet with the movements.</summary>
    static void Sheet(string file)
    {
        const int step = 300;
        Look[] cast = Cast();
        Canvas(file, step * cast.Length, 1500, g =>
        {
            for (int i = 0; i < cast.Length; i++)
            {
                void At(float x, float y, float scale, Facing f, bool blade)
                {
                    var p = new Pose { Facing = f, Time = 1 + i, HasBlade = blade && cast[i].Weapon != null, BladeAngle = Puppet.RestAngle(f) };
                    var puppet = new Puppet();
                    puppet.Solve(p, cast[i], 0);
                    Stand(g, x, y, scale);
                    Person(g, puppet, cast[i], p);
                }
                At(i * step + 150, 740, 5, Facing.Front, true);
                At(i * step + 80, 1130, 2.5f, Facing.Right, true);
                At(i * step + 222, 1130, 2.5f, Facing.Back, true);
                var frame = new Rectangle(i * step + 10, 1185, step - 20, 300);
                g.ResetTransform();
                using (var b = new SolidBrush(C(58, 66, 86))) g.FillRectangle(b, frame);
                g.SetClip(frame);
                At(i * step + 150, 1335 + 6.4f * (46 + 56 * cast[i].Tall), 6.4f, Facing.Front, false);
                g.ResetClip();
            }
        });

        // Each row is one movement, played at the speed of the game.
        var rows = new (Look Look, Facing Facing, bool Slash)[]
        {
            (cast[0], Facing.Right, false), (cast[1], Facing.Left, false), (cast[0], Facing.Front, false), (cast[2], Facing.Back, false), (cast[0], Facing.Right, true), (cast[2], Facing.Left, true), (cast[2], Facing.Front, true)
        };
        Canvas(System.IO.Path.ChangeExtension(file, null) + "-cu-dong.png", 2160, 330 * rows.Length, g =>
        {
            for (int r = 0; r < rows.Length; r++)
            {
                (Look look, Facing f, bool slash) = rows[r];
                var puppet = new Puppet();
                float dir = f == Facing.Left ? -1 : f == Facing.Right ? 1 : 0, speed = 4;
                int shown = 0;
                for (int tick = 0; tick < 400 && shown < 8; tick++)
                {
                    float t = tick / 120f;
                    var p = new Pose { Facing = f, Time = t, HasBlade = true, BladeAngle = Puppet.RestAngle(f) };
                    bool show;
                    if (slash)
                    {
                        float s = t - 0.5f, aim = f == Facing.Front ? -(float)Math.PI / 2 : f == Facing.Left ? (float)Math.PI : 0;
                        if (s >= 0 && s < 0.6f) Swing.Pose(ref p, aim, s < 0.12f ? s / 0.12f : -1, s >= 0.12f ? (s - 0.12f) / 0.12f : -1);
                        show = tick == 54 || tick == 62 || tick == 70 || tick == 75 || tick == 79 || tick == 84 || tick == 94 || tick == 140;
                    }
                    else
                    {
                        p.Moving = true;
                        p.Stride = t * speed * 4.2f;
                        show = tick >= 120 && (tick - 120) % 6 == 0;
                    }
                    puppet.Solve(p, look, slash ? 0 : dir * speed * t);
                    if (!show) continue;
                    Stand(g, 135 + 270 * shown++, 330 * r + 300, 2.1f);
                    Person(g, puppet, look, p, r == 2 && shown > 4);
                }
            }
        });
    }
}
