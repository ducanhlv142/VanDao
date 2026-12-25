using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

/// <summary>
/// Paints every placeholder sprite from code: shape, then an ink edge, side light and a paper-like wash.
/// Output is deterministic. sprites.json carries pivots and pixels per unit for the Unity importer.
/// Character parts are authored in "figure pixels", 84 per world unit, y down, around their joint.
/// </summary>
static class ArtGen
{
    const float FigurePpu = 84;
    static string root;
    static readonly StringBuilder manifest = new StringBuilder();

    static readonly Color Ink = Color.FromArgb(26, 22, 32), HairC = Color.FromArgb(38, 34, 44), Steel = Color.FromArgb(196, 212, 222), Gold = Color.FromArgb(190, 146, 80), Leather = Color.FromArgb(74, 54, 52);

    sealed class Palette
    {
        public string Name; public bool Wide; public Color Cloth, Inner, Trim, Trousers, Skin; public float Brow;
    }

    static int Main(string[] args)
    {
        root = args[0];
        Directory.CreateDirectory(root);
        var looks = new[]
        {
            new Palette { Name = "player_short", Cloth = C(74, 106, 140), Inner = C(210, 200, 178), Trim = C(212, 192, 150), Trousers = C(70, 72, 92), Skin = C(226, 190, 162) },
            new Palette { Name = "player_wide", Wide = true, Cloth = C(204, 212, 212), Inner = C(96, 146, 144), Trim = C(76, 130, 128), Trousers = C(120, 128, 138), Skin = C(226, 190, 162) },
            new Palette { Name = "duelist", Cloth = C(124, 62, 52), Inner = C(66, 54, 56), Trim = C(54, 44, 46), Trousers = C(58, 50, 56), Skin = C(196, 152, 122), Brow = 1.4f },
            new Palette { Name = "ferryman", Cloth = C(106, 122, 100), Inner = C(196, 180, 144), Trim = C(194, 166, 110), Trousers = C(84, 76, 70), Skin = C(206, 164, 132) }
        };
        foreach (Palette p in looks) Character(p);
        Hair();
        Gear();
        World();
        Fx();
        File.WriteAllText(Path.Combine(root, "sprites.json"), "{\n  \"sprites\": [\n" + manifest.ToString().TrimEnd(',', '\n') + "\n  ]\n}\n", new UTF8Encoding(false));
        return 0;
    }

    static Color C(int r, int g, int b) => Color.FromArgb(r, g, b);
    static Color Mix(Color a, Color b, float t) => Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    static Color Dark(Color c, float t) => Mix(c, C(18, 18, 34), t);
    static Color Light(Color c, float t) => Mix(c, C(255, 246, 226), t);
    static PointF P(float x, float y) => new PointF(x, y);

    // ---- brushes ----

    static void Fill(Graphics g, Color top, Color bottom, float y0, float y1, params PointF[] pts)
    {
        using (var path = new GraphicsPath())
        {
            path.AddClosedCurve(pts, 0.28f);
            using (var b = new LinearGradientBrush(new RectangleF(-400, y0 - 0.5f, 800, y1 - y0 + 1), top, bottom, 90f) { WrapMode = WrapMode.TileFlipXY }) g.FillPath(b, path);
        }
    }

    static void Poly(Graphics g, Color c, params PointF[] pts) { using (var b = new SolidBrush(c)) g.FillPolygon(b, pts); }
    static void Oval(Graphics g, Color c, float x, float y, float rx, float ry) { using (var b = new SolidBrush(c)) g.FillEllipse(b, x - rx, y - ry, 2 * rx, 2 * ry); }

    static void Line(Graphics g, Color c, float w, params PointF[] pts)
    {
        using (var pen = new Pen(c, w) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            if (pts.Length > 2) g.DrawCurve(pen, pts, 0.4f); else g.DrawLines(pen, pts);
    }

    /// <summary>One sprite whose joint sits at (0,0). Bounds are in figure pixels.</summary>
    static void Part(string name, float left, float top, float right, float bottom, Action<Graphics> draw, float ink = 1.15f, float ppu = 336, float shade = 1, string shader = "lit")
    {
        float s = ppu / FigurePpu, pad = 3;
        int w = (int)Math.Ceiling((right - left + 2 * pad) * s), h = (int)Math.Ceiling((bottom - top + 2 * pad) * s);
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(s, s);
                g.TranslateTransform(pad - left, pad - top);
                draw(g);
            }
            Finish(bmp, ink * s, shade, name.GetHashCodeStable());
            Save(bmp, name, (pad - left) * s / w, 1 - (pad - top) * s / h, ppu, shader);
        }
    }

    static int GetHashCodeStable(this string s) { int h = 17; foreach (char c in s) h = unchecked(h * 31 + c); return h & 0xffff; }

    static void Save(Bitmap bmp, string name, float px, float py, float ppu, string shader)
    {
        bmp.Save(Path.Combine(root, name + ".png"), ImageFormat.Png);
        manifest.Append(string.Format(CultureInfo.InvariantCulture, "    {{\"name\": \"{0}\", \"pivotX\": {1:0.#####}, \"pivotY\": {2:0.#####}, \"ppu\": {3}, \"kind\": \"{4}\"}},\n", name, px, py, ppu, shader));
    }

    static float Noise(int x, int y, int seed) { unchecked { int n = x * 374761393 + y * 668265263 + seed * 1274126177; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; } }

    static float Smooth(float x, float y, int seed)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        float a = Noise(ix, iy, seed), b = Noise(ix + 1, iy, seed), c = Noise(ix, iy + 1, seed), d = Noise(ix + 1, iy + 1, seed);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }

    static float Wash(float x, float y, int seed) => Smooth(x / 34, y / 34, seed) * 0.6f + Smooth(x / 9, y / 13, seed + 5) * 0.3f + Smooth(x / 2.5f, y / 2.5f, seed + 9) * 0.1f;

    /// <summary>Ink edge outside the shape, light from the upper left, shade at the lower right, uneven wash.</summary>
    static void Finish(Bitmap bmp, float inkPx, float shade, int seed)
    {
        int w = bmp.Width, h = bmp.Height;
        BitmapData d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var src = new byte[w * h * 4];
        Marshal.Copy(d.Scan0, src, 0, src.Length);
        var dst = new byte[src.Length];
        float Alpha(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0 : src[(y * w + x) * 4 + 3] / 255f;
        int reach = (int)Math.Ceiling(inkPx) + 1, off = Math.Max(2, (int)(inkPx * 1.6f));
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = (y * w + x) * 4;
                float a = src[i + 3] / 255f, wash = Wash(x, y, seed), edge = 0;
                if (inkPx > 0 && a < 1)
                {
                    float r = inkPx * (0.65f + 0.7f * Smooth(x / 40f, y / 40f, seed + 3)); // the line swells and thins like a brush
                    for (int oy = -reach; oy <= reach; oy++)
                        for (int ox = -reach; ox <= reach; ox++)
                        {
                            float q = Alpha(x + ox, y + oy);
                            if (q <= edge) continue;
                            edge = Math.Max(edge, q * Math.Max(0, Math.Min(1, r + 0.5f - (float)Math.Sqrt(ox * ox + oy * oy))));
                        }
                }
                float lit = shade * (0.17f * (1 - Alpha(x - off, y - off)) - 0.30f * (1 - Alpha(x + off, y + off * 2)) + (wash - 0.5f) * 0.24f);
                float outA = a + edge * (1 - a);
                if (outA <= 0) continue;
                for (int c = 0; c < 3; c++)
                {
                    float v = src[i + c] / 255f;
                    v = lit > 0 ? v + (1 - v) * lit : v * (1 + lit);
                    float ink = (c == 0 ? Ink.B : c == 1 ? Ink.G : Ink.R) / 255f;
                    dst[i + c] = (byte)Math.Max(0, Math.Min(255, 255 * (v * a + ink * edge * (1 - a)) / outA));
                }
                dst[i + 3] = (byte)(255 * outA);
            }
        // Spread edge colours into fully transparent pixels so filtering never picks up black fringes.
        for (int pass = 0; pass < 2; pass++)
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    int i = (y * w + x) * 4;
                    if (dst[i + 3] != 0 || dst[i] != 0) continue;
                    foreach (int n in new[] { i - 4, i + 4, i - w * 4, i + w * 4 })
                        if (dst[n + 3] > 0 || dst[n] != 0) { dst[i] = dst[n]; dst[i + 1] = dst[n + 1]; dst[i + 2] = dst[n + 2]; break; }
                }
        Marshal.Copy(dst, 0, d.Scan0, dst.Length);
        bmp.UnlockBits(d);
    }

    // ---- people ----

    static void Character(Palette k)
    {
        string n = k.Name + "_";
        Color cloth = k.Cloth, low = Dark(cloth, 0.22f);

        // Torso: joint at the hip, shoulders about 35 above it.
        foreach (string view in new[] { "front", "back", "side" })
        {
            bool side = view == "side";
            float sh = side ? 8.5f : 14.5f, wa = side ? 7.5f : 9.5f;
            Part(n + "torso_" + view, -16, -42, 16, 5, g =>
            {
                Fill(g, Light(cloth, 0.08f), low, -40, 4, P(-5, -39), P(5, -39), P(sh - 1, -35), P(sh, -28), P(wa, -8), P(wa, 3), P(-wa, 3), P(-wa, -8), P(-sh, -28), P(1 - sh, -35));
                if (view == "front")
                {
                    Poly(g, k.Inner, P(-5, -39), P(5, -39), P(0.5f, -24));
                    Line(g, k.Trim, 3.2f, P(6, -39), P(2, -27), P(-7, -9));
                    Line(g, k.Trim, 3.2f, P(-6, -39), P(-3, -31), P(0.5f, -25));
                    Line(g, Dark(cloth, 0.35f), 1, P(8, -24), P(6, -14), P(3, -5));
                    Line(g, Dark(cloth, 0.28f), 0.9f, P(-10, -26), P(-7, -17));
                }
                else if (view == "back")
                {
                    Line(g, k.Trim, 3, P(-5, -38.5f), P(0, -36.5f), P(5, -38.5f));
                    Line(g, Dark(cloth, 0.3f), 1, P(0, -34), P(0.6f, -18), P(0, -5));
                    Line(g, Dark(cloth, 0.25f), 0.9f, P(-8, -26), P(-5, -12));
                    Line(g, Dark(cloth, 0.25f), 0.9f, P(8, -26), P(5, -12));
                }
                else
                {
                    Line(g, k.Trim, 3, P(3, -39), P(6.5f, -28), P(5.5f, -8));
                    Line(g, Dark(cloth, 0.3f), 1, P(-3, -28), P(-2, -14), P(-4, -5));
                }
                // Belt, with a rope twist on short coats and a broad sash on robes.
                float bw = side ? 7.6f : 9.6f;
                Line(g, Dark(k.Trim, 0.12f), k.Wide ? 6.5f : 4, P(-bw, -1), P(0, 0.4f), P(bw, -1));
                if (!k.Wide) for (float x = -bw; x < bw; x += 3) Line(g, Dark(k.Trim, 0.5f), 0.8f, P(x, 0.8f), P(x + 1.6f, -2.2f));
                else Line(g, Light(k.Trim, 0.35f), 0.9f, P(-bw, -2.4f), P(bw, -2.4f));
            });

            // Skirt: joint at the hip, hangs down.
            float len = k.Wide ? 38 : 14, half = (k.Wide ? 15.5f : 12) * (side ? 0.8f : 1);
            Part(n + "skirt_" + view, -18, -4, 18, len + 3, g =>
            {
                Fill(g, cloth, Dark(cloth, 0.3f), 0, len, P(-wa, -2), P(wa, -2), P(half * 0.86f, len * 0.6f), P(half, len), P(half * 0.35f, len + 1.6f), P(-half * 0.3f, len - 0.6f), P(-half, len + 0.6f), P(-half * 0.86f, len * 0.6f));
                for (int i = -2; i <= 2; i++) Line(g, Dark(cloth, 0.34f), 0.9f, P(i * wa * 0.36f, 3), P(i * half * 0.38f + 0.6f, len * 0.6f), P(i * half * 0.44f, len - 1.5f));
                Line(g, k.Trim, k.Wide ? 2 : 1.6f, P(-half + 0.8f, len - 0.4f), P(-half * 0.3f, len - 1.4f), P(half * 0.35f, len + 0.5f), P(half - 0.8f, len - 1));
                if (view != "back") { Line(g, Dark(k.Trim, 0.1f), 2.4f, P(3, 0), P(4.5f, len * 0.3f), P(4, len * (k.Wide ? 0.6f : 0.9f))); Line(g, Dark(k.Trim, 0.2f), 2, P(4, 0), P(7, len * 0.26f), P(7.4f, len * (k.Wide ? 0.5f : 0.75f))); }
            });
        }

        // Limbs hang straight down from their joint; the rig turns and fits them.
        Part(n + "upperarm", -7, -5, 7, 21, g =>
        {
            float w = k.Wide ? 6 : 5;
            Fill(g, Light(cloth, 0.05f), Dark(cloth, 0.2f), -5, 20, P(-w + 1, -3), P(0, -5), P(w - 1, -3), P(w, 8), P(w - 0.4f, 19), P(-w + 0.4f, 19), P(-w, 8));
            Line(g, Dark(cloth, 0.32f), 0.9f, P(-2, 9), P(2, 13), P(3, 17));
        });
        Part(n + "forearm", -9, -5, 9, 21, g =>
        {
            if (!k.Wide) Fill(g, k.Skin, Dark(k.Skin, 0.18f), 6, 20, P(-3, 6), P(3, 6), P(2.6f, 19), P(-2.6f, 19));
            float w = k.Wide ? 6.4f : 4.6f, end = k.Wide ? 18 : 12;
            Fill(g, cloth, Dark(cloth, 0.24f), -4, end, P(-w + 1, -3), P(w - 1, -3), P(w + (k.Wide ? 1.6f : -0.6f), end), P(-w - (k.Wide ? 1.6f : -0.6f), end));
            Line(g, k.Trim, k.Wide ? 2 : 3.4f, P(-w - (k.Wide ? 1 : -1), end - 1), P(w + (k.Wide ? 1 : -1), end - 1));
            if (!k.Wide) Line(g, Dark(k.Trim, 0.4f), 0.8f, P(-w + 1, end - 3), P(w - 1, end + 0.6f));
        });
        if (k.Wide)
            // The open cuff always falls with gravity, whatever the arm does.
            Part(n + "drape", -12, -6, 12, 27, g =>
            {
                Fill(g, Dark(cloth, 0.08f), Dark(cloth, 0.34f), -5, 25, P(-6, -4), P(6, -4), P(9, 9), P(10.5f, 24), P(2, 26), P(-9.5f, 23), P(-8.5f, 9));
                Line(g, Dark(cloth, 0.42f), 1, P(-2, 0), P(-3, 11), P(-4, 21));
                Line(g, Dark(cloth, 0.42f), 1, P(3, 0), P(4, 12), P(5, 23));
                Line(g, k.Trim, 2.2f, P(-9, 22.4f), P(2, 25), P(10, 23.2f));
            });
        Part(n + "hand", -5, -5, 5, 6, g => { Fill(g, Light(k.Skin, 0.05f), Dark(k.Skin, 0.14f), -4, 5, P(-3.2f, -3), P(3, -3.4f), P(3.8f, 1), P(2, 4.4f), P(-2.4f, 4), P(-3.8f, 0.6f)); Line(g, Dark(k.Skin, 0.4f), 0.7f, P(-1.6f, 1.4f), P(1.8f, 1.2f)); });
        Part(n + "thigh", -7, -5, 7, 27, g => { Fill(g, k.Trousers, Dark(k.Trousers, 0.24f), -4, 25, P(-5, -3), P(5, -3), P(5.4f, 9), P(4.4f, 25), P(-4.4f, 25), P(-5.4f, 9)); Line(g, Dark(k.Trousers, 0.4f), 0.9f, P(-2, 13), P(2, 18), P(1, 23)); });
        Part(n + "shin", -6, -5, 6, 25, g =>
        {
            Fill(g, Dark(k.Trousers, 0.08f), Dark(k.Trousers, 0.3f), -4, 23, P(-4.4f, -3), P(4.4f, -3), P(4, 9), P(3, 23), P(-3, 23), P(-4, 9));
            for (int i = 0; i < 4; i++) Line(g, Light(Leather, 0.32f), 1.1f, P(-3.6f, 9 + i * 3.6f), P(3.6f, 7.6f + i * 3.6f)); // wrapped shins
        });
        Part(n + "boot_front", -6, -5, 6, 6, g => Fill(g, Leather, Dark(Leather, 0.4f), -4, 5, P(-3.4f, -4), P(3.4f, -4), P(4.6f, 2), P(3.6f, 4.6f), P(-3.6f, 4.6f), P(-4.6f, 2)));
        Part(n + "boot_side", -6, -5, 11, 6, g => { Fill(g, Leather, Dark(Leather, 0.4f), -4, 5, P(-3.6f, -4), P(3, -4), P(4.4f, 0), P(9.4f, 2.6f), P(8.4f, 4.6f), P(-3.8f, 4.6f), P(-4.4f, 1)); Line(g, Light(Leather, 0.4f), 0.9f, P(-3.6f, 3.4f), P(8, 3.8f)); });

        // Heads: joint at the middle of the face.
        Color skin = k.Skin, line = Dark(skin, 0.75f);
        void Neck(Graphics g, float x) => Fill(g, Dark(skin, 0.22f), Dark(skin, 0.3f), 6, 20, P(x - 3.6f, 6), P(x + 3.6f, 6), P(x + 4, 19), P(x - 4, 19));
        Part(n + "head_front", -13, -15, 13, 21, g =>
        {
            Neck(g, 0);
            Oval(g, Dark(skin, 0.12f), -10, 1.6f, 2, 3.2f);
            Oval(g, Dark(skin, 0.12f), 10, 1.6f, 2, 3.2f);
            Fill(g, Light(skin, 0.06f), Dark(skin, 0.08f), -12, 13, P(0, -13), P(8, -9), P(10, 0), P(7.6f, 7.4f), P(2.4f, 12), P(-2.4f, 12), P(-7.6f, 7.4f), P(-10, 0), P(-8, -9));
            foreach (int s in new[] { -1, 1 })
            {
                Line(g, C(246, 240, 232), 1.8f, P(s * 2.8f, 1.4f), P(s * 6.2f, 1));
                Line(g, line, 1.25f, P(s * 2.2f, 0.9f), P(s * 4.4f, 0.1f), P(s * 6.8f, 0.5f));
                Oval(g, C(34, 26, 30), s * 4.4f, 1.4f, 1.05f, 1.2f);
                Line(g, line, 1.1f + k.Brow * 0.5f, P(s * 1.9f, -2.2f + k.Brow), P(s * 4.6f, -3.8f), P(s * 7.2f, -3.2f));
            }
            Line(g, Dark(skin, 0.35f), 0.8f, P(0.5f, 2), P(1, 4.8f), P(-0.5f, 5));
            Line(g, C(150, 82, 78), 1.1f, P(-2.3f, 8), P(0, 8.5f), P(2.3f, 7.9f));
            if (k.Brow > 0) { Line(g, C(158, 92, 84), 1, P(4, 3.4f), P(6.8f, 7)); foreach (int s in new[] { -1, 1 }) Line(g, Dark(skin, 0.5f), 0.7f, P(s * 3, 10.4f), P(s * 1.4f, 11.6f)); }
        });
        Part(n + "head_side", -13, -15, 13, 21, g =>
        {
            Neck(g, -1.5f);
            Fill(g, Light(skin, 0.06f), Dark(skin, 0.08f), -12, 13, P(0, -13), P(6.4f, -10), P(8.4f, -4), P(8, 0), P(10.6f, 3.8f), P(8.4f, 5), P(8.8f, 8), P(6, 11.6f), P(1, 11), P(-6, 6), P(-9.6f, -1), P(-7, -9));
            Line(g, C(246, 240, 232), 1.6f, P(5, 1.2f), P(7, 1));
            Line(g, line, 1.25f, P(3.8f, 0.6f), P(5.6f, 0), P(7.4f, 0.6f));
            Oval(g, C(34, 26, 30), 6.4f, 1.3f, 0.85f, 1.15f);
            Line(g, line, 1.1f + k.Brow * 0.5f, P(3, -3), P(5.4f, -3.8f), P(8, -2.6f + k.Brow * 0.6f));
            Line(g, C(150, 82, 78), 1.1f, P(6, 7.8f), P(8.2f, 7.6f));
            Oval(g, Dark(skin, 0.16f), -2.4f, 2.2f, 1.9f, 3.1f);
        });
        Part(n + "head_back", -13, -15, 13, 21, g => { Neck(g, 0); Fill(g, skin, Dark(skin, 0.1f), -12, 13, P(0, -13), P(8, -9), P(10, 0), P(7, 8), P(0, 11), P(-7, 8), P(-10, 0), P(-8, -9)); });
    }

    static void Strands(Graphics g, params PointF[][] lines) { foreach (PointF[] l in lines) Line(g, Light(HairC, 0.2f), 0.7f, l); }

    static void Hair()
    {
        Color top = Light(HairC, 0.1f), low = Dark(HairC, 0.3f);
        foreach (bool loose in new[] { true, false })
        {
            string n = loose ? "hair_loose_" : "hair_topknot_";
            Part(n + "front", -15, -18, 15, 19, g =>
            {
                Fill(g, top, HairC, -16, 0, P(0, -16), P(8.6f, -12.6f), P(11.6f, -4), P(10.6f, 1), P(8.4f, -5.4f), P(3, -8.4f), P(0.8f, -5.6f), P(-3, -8), P(-8.4f, -5), P(-10.6f, 1), P(-11.6f, -4), P(-8.6f, -12.6f));
                if (loose) foreach (int s in new[] { -1, 1 }) Fill(g, HairC, low, -4, 18, P(s * 8.4f, -7), P(s * 11.8f, -4), P(s * 12.4f, 7), P(s * 10.6f, 18), P(s * 9, 9));
                Strands(g, new[] { P(-1, -15), P(-5, -11), P(-8, -6) }, new[] { P(2, -15), P(6, -11), P(9, -5) }, new[] { P(0, -14), P(1, -9) });
            });
            Part(n + "side", -16, -18, 14, 19, g =>
            {
                Fill(g, top, HairC, -16, 8, P(1, -16), P(8, -12), P(9.6f, -5), P(6, -7.4f), P(2.4f, -4.4f), P(0.6f, 0), P(-0.6f, 5), P(-6, 9), P(-11, 3), P(-12, -5), P(-8, -13));
                if (loose) Fill(g, HairC, low, -4, 18, P(1, -7), P(3.4f, -3), P(3, 8), P(0.6f, 17), P(-0.8f, 6));
                Strands(g, new[] { P(0, -15), P(-6, -10), P(-9, -2) }, new[] { P(4, -14), P(0, -9), P(-3, 0) });
            });
            Part(n + "cap", -14, -18, 14, 14, g => { Fill(g, top, low, -16, 12, P(0, -16), P(9, -12), P(11.8f, -2), P(8.6f, 9), P(0, 11.6f), P(-8.6f, 9), P(-11.8f, -2), P(-9, -12)); Strands(g, new[] { P(-1, -15), P(-5, -4), P(-4, 8) }, new[] { P(1, -15), P(5, -4), P(4, 8) }, new[] { P(0, -15), P(0, 8) }); });
        }
        // Long loose hair, joint at the back of the head, hangs down.
        Part("hair_loose_long", -15, -6, 15, 52, g =>
        {
            Fill(g, HairC, low, -4, 50, P(-9, -4), P(9, -4), P(12.4f, 12), P(11, 34), P(7, 48), P(2, 43), P(-3, 50), P(-8, 43), P(-11.6f, 32), P(-12.4f, 12));
            Strands(g, new[] { P(-5, 0), P(-7, 18), P(-6, 38) }, new[] { P(0, 0), P(1, 20), P(-1, 42) }, new[] { P(6, 0), P(8, 18), P(6, 38) });
        });
        Part("hair_topknot_tail", -6, -4, 6, 32, g => { Fill(g, HairC, low, -3, 30, P(-2.6f, -3), P(2.6f, -3), P(4, 10), P(2.6f, 22), P(0, 31), P(-2.6f, 21), P(-3.8f, 9)); Strands(g, new[] { P(0, 0), P(1, 12), P(0, 25) }); });
        Part("hair_topknot_knot", -15, -10, 15, 9, g =>
        {
            Fill(g, top, HairC, -8, 6, P(-5, 5), P(-6.4f, -1), P(-3, -7.4f), P(3, -7.4f), P(6.4f, -1), P(5, 5));
            Line(g, C(96, 132, 122), 2.6f, P(-4.6f, 4), P(4.6f, 4));
            Line(g, Gold, 1.7f, P(-12, 3), P(12.4f, -1.6f));
            Oval(g, C(118, 176, 158), 12.6f, -1.8f, 2, 2);
        });
    }

    static void Gear()
    {
        // Weapons: joint in the fist, blade to the right.
        Part("sword", -14, -9, 52, 9, g =>
        {
            Line(g, C(60, 44, 46), 3.6f, P(-9, 0), P(4, 0));
            for (int i = 0; i < 4; i++) Line(g, C(120, 96, 84), 0.8f, P(-8 + i * 3, -1.8f), P(-6.6f + i * 3, 1.8f));
            Line(g, C(150, 48, 48), 1.4f, P(-10, 0), P(-12.6f, 3), P(-11.6f, 7));
            Poly(g, Steel, P(6, -2.1f), P(43, -1.8f), P(50, 0), P(43, 1.8f), P(6, 2.1f));
            Poly(g, Dark(Steel, 0.28f), P(6, 0), P(50, 0), P(43, 1.8f), P(6, 2.1f));
            Fill(g, Gold, Dark(Gold, 0.3f), -5, 5, P(3.6f, -5), P(6.6f, -3), P(6.6f, 3), P(3.6f, 5), P(4.8f, 0));
        }, 0.8f, 336, 0.4f);
        Part("dao", -14, -11, 60, 11, g =>
        {
            Line(g, C(70, 46, 40), 4.4f, P(-11, 1), P(4, 0));
            Fill(g, Light(Steel, 0.05f), Dark(Steel, 0.35f), -8, 6, P(6, -2.6f), P(26, -4), P(44, -7.4f), P(57, -8), P(50, 1.6f), P(36, 4.4f), P(6, 3));
            Line(g, Light(Steel, 0.6f), 0.9f, P(8, 2.4f), P(34, 3.6f), P(49, 1));
            Fill(g, Gold, Dark(Gold, 0.4f), -6, 6, P(3, -6), P(7, -5), P(7, 5), P(3, 6));
            Line(g, C(140, 40, 36), 2, P(-12, 1), P(-13, 5), P(-11, 9));
        }, 0.9f, 336, 0.5f);
        Part("scabbard", -5, -4, 5, 46, g => { Fill(g, C(66, 48, 54), C(40, 30, 38), -3, 44, P(-2.4f, -3), P(2.4f, -3), P(2, 30), P(1.2f, 44), P(-1.2f, 44), P(-2, 30)); Line(g, Gold, 1.6f, P(-2.4f, 0), P(2.4f, 0)); Line(g, Gold, 1.6f, P(-2.2f, 13), P(2.2f, 13)); }, 0.8f);
        Part("hat", -30, -28, 30, 6, g =>
        {
            Fill(g, C(188, 158, 106), C(126, 100, 64), -26, 4, P(0, -26), P(12, -14), P(28, -1), P(14, 3.4f), P(0, 4.6f), P(-14, 3.4f), P(-28, -1), P(-12, -14));
            for (int i = -4; i <= 4; i++) Line(g, C(110, 86, 54), 0.8f, P(i * 0.5f, -24), P(i * 6, 1.8f - Math.Abs(i) * 0.4f));
            for (int i = 1; i < 4; i++) Line(g, C(120, 94, 60), 0.7f, P(-i * 7, -25 + i * 6.4f), P(0, -23.4f + i * 7), P(i * 7, -25 + i * 6.4f));
        });
        Part("pole", -9, -136, 12, 3, g => { Line(g, C(112, 88, 62), 3.6f, P(0, 0), P(-1, -66), P(-3, -128)); Line(g, C(150, 122, 88), 1, P(-1, -4), P(-2, -66), P(-3.6f, -124)); Line(g, C(196, 140, 74), 3, P(-3, -128), P(2, -133), P(7, -130), P(8, -122)); });
        Part("wound", -7, -7, 7, 7, g => { Line(g, C(112, 14, 20), 3.6f, P(-5, -5), P(0, 0.6f), P(5, 5)); Line(g, C(196, 36, 38), 1.8f, P(-4, -4.4f), P(0, 0), P(4, 4.2f)); }, 0, 336, 0.2f);
    }

    // ---- Ben Tro ----

    static void World()
    {
        Ground();
        Part("column", -46, -216, 46, 26, g =>
        {
            Oval(g, C(48, 50, 66), 0, 2, 42, 20);
            Oval(g, C(66, 68, 84), 0, -2, 38, 16);
            using (var b = new LinearGradientBrush(new RectangleF(-34, -200, 68, 200), C(142, 104, 86), C(56, 42, 50), 0f)) { g.FillRectangle(b, -32, -194, 64, 192); g.FillEllipse(b, -32, -12, 64, 22); }
            for (int i = 0; i < 11; i++) { float x = -28 + i * 5.6f; Line(g, Color.FromArgb(110, 44, 32, 38), 1.2f, P(x, -190), P(x + (i % 3 - 1) * 2, -100), P(x + (i % 2), -4)); }
            Oval(g, C(160, 126, 104), 0, -194, 32, 13);
            foreach (float r in new[] { 24f, 15, 7 }) using (var pen = new Pen(C(118, 88, 74), 1.3f)) g.DrawEllipse(pen, -r, -194 - r * 0.4f, 2 * r, r * 0.8f);
            for (int i = 0; i < 3; i++) { Line(g, C(196, 170, 122), 6, P(-32, -128 + i * 7), P(0, -122 + i * 7), P(32, -126 + i * 7)); for (float x = -30; x < 30; x += 7) Line(g, C(128, 104, 70), 1, P(x, -122 + i * 7), P(x + 4, -128 + i * 7)); }
            Line(g, C(196, 170, 122), 4, P(20, -112), P(24, -92), P(18, -74));
            Fill(g, Color.FromArgb(150, 70, 96, 78), Color.FromArgb(200, 52, 78, 66), -30, 4, P(-32, -22), P(-18, -30), P(-6, -16), P(8, -24), P(32, -12), P(32, 2), P(0, 9), P(-32, 2));
        }, 1.6f, 200);
        void Post(Graphics g) { Line(g, C(84, 64, 60), 8, P(0, 0), P(0, -100)); Line(g, C(120, 94, 82), 1.6f, P(-2, -4), P(-2, -96)); Oval(g, C(58, 58, 74), 0, 1, 13, 6); Line(g, C(70, 54, 52), 5, P(-6, -101), P(26, -101)); Line(g, C(70, 54, 52), 3, P(0, -84), P(16, -100)); }
        Part("lamp_post", -16, -108, 32, 9, Post, 1.3f, 252);
        foreach (bool lit in new[] { true, false })
            Part(lit ? "lantern_lit" : "lantern_dark", -20, -3, 20, 50, g =>
            {
                Line(g, C(60, 46, 46), 1.6f, P(0, -2), P(0, 4));
                Color a = lit ? C(255, 238, 176) : C(112, 104, 108), b = lit ? C(248, 170, 82) : C(74, 68, 80);
                Fill(g, a, b, 4, 42, P(-9, 5), P(9, 5), P(16, 16), P(16, 29), P(9, 41), P(-9, 41), P(-16, 29), P(-16, 16));
                for (int i = -2; i <= 2; i++) Line(g, Color.FromArgb(120, 120, 70, 44), 1, P(i * 3.4f, 5), P(i * 7.4f, 23), P(i * 3.4f, 41));
                Line(g, C(64, 48, 46), 4, P(-9, 5), P(9, 5));
                Line(g, C(64, 48, 46), 4, P(-9, 41), P(9, 41));
                Line(g, C(170, 60, 50), 1.6f, P(0, 42), P(1, 49));
            }, 1.1f, 252, lit ? 0.3f : 1, lit ? "unlit" : "lit");
        Part("strip", -8, -3, 8, 48, g => { Fill(g, C(250, 250, 244), C(206, 210, 214), -2, 46, P(-3, -2), P(3, -2), P(5, 14), P(1.6f, 30), P(4, 46), P(-2, 44), P(-4, 28), P(-1, 14)); Line(g, C(150, 60, 60), 1.4f, P(-0.6f, 8), P(1.4f, 13), P(-0.4f, 18)); }, 0.9f, 252);
        Part("boat", -224, -44, 232, 48, g =>
        {
            Fill(g, C(96, 72, 62), C(52, 38, 42), -34, 42, P(-216, -20), P(-120, 34), P(0, 42), P(124, 34), P(224, -24), P(116, -30), P(0, -34), P(-112, -30));
            Fill(g, C(122, 94, 76), C(84, 64, 56), -24, 24, P(-176, -15), P(-104, 16), P(0, 22), P(106, 16), P(184, -17), P(100, -22), P(0, -25), P(-98, -22));
            for (int i = -3; i <= 3; i++) Line(g, C(70, 52, 48), i % 2 == 0 ? 9 : 2, P(i * 42, -23), P(i * 42, 19));
            Line(g, C(150, 118, 92), 2.4f, P(-212, -20), P(-112, -29), P(0, -33), P(116, -29), P(220, -23));
            Fill(g, C(128, 110, 76), C(90, 76, 56), -20, 10, P(118, -10), P(134, -20), P(152, -14), P(150, 2), P(128, 6));
        }, 1.8f, 168);
        for (int v = 0; v < 3; v++)
        {
            int seed = v;
            Part("reeds_" + v, -70, -96, 70, 6, g =>
            {
                var r = new Random(seed * 7 + 3);
                for (int i = 0; i < 46; i++)
                {
                    float x = r.Next(-62, 62), tall = 38 + r.Next(48), bend = r.Next(-6, 16);
                    Color c = Mix(C(84, 104, 106), C(176, 190, 184), (float)r.NextDouble());
                    Line(g, c, 1.6f, P(x, 3), P(x + bend * 0.3f, -tall * 0.5f), P(x + bend, -tall));
                    if (i % 3 == 0) Line(g, C(206, 210, 200), 3.4f, P(x + bend, -tall), P(x + bend + 3, -tall - 8));
                }
            }, 0.5f, 168);
        }
    }

    static void Ground()
    {
        // Covers x -6..24, y -4..14 around the 18 x 10 yard. Quay edge at 8.6.
        const float ppu = 128, minX = -6, maxY = 14, width = 30, height = 18, edge = 8.6f;
        int w = (int)(width * ppu), h = (int)(height * ppu);
        var r = new Random(11);
        float X(float x) => (x - minX) * ppu;
        float Y(float y) => (maxY - y) * ppu;
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(C(50, 53, 64));
                // Worn slabs of uneven width. Low contrast, so people stay the clearest thing on screen.
                for (float y = -4; y < edge; y += 0.86f)
                    for (float x = minX - (float)r.NextDouble(); x < 24;)
                    {
                        float len = 1.0f + (float)r.NextDouble() * 0.9f;
                        bool inside = x + len > 0 && x < 18 && y + 0.86f > 0;
                        int v = r.Next(13) + (inside ? 14 : -4);
                        float j() => r.Next(9) - 4;
                        var q = new[] { P(X(x) + 5 + j(), Y(y + 0.86f) + 5 + j()), P(X(x + len) - 5 + j(), Y(y + 0.86f) + 5 + j()), P(X(x + len) - 5 + j(), Y(y) - 5 + j()), P(X(x) + 5 + j(), Y(y) - 5 + j()) };
                        using (var path = new GraphicsPath())
                        {
                            path.AddClosedCurve(q, 0.08f);
                            using (var b = new LinearGradientBrush(new RectangleF(X(x) - 9, Y(y + 0.86f) - 9, len * ppu + 18, 0.86f * ppu + 18), C(98 + v, 102 + v, 111 + v), C(78 + v, 81 + v, 92 + v), 65f)) g.FillPath(b, path);
                        }
                        Line(g, Color.FromArgb(70, 190, 204, 220), 2, q[0], q[1]);
                        if (r.Next(4) == 0) { float cx = X(x + len * 0.3f), cy = Y(y + 0.6f); Line(g, Color.FromArgb(120, 52, 54, 72), 2, P(cx, cy), P(cx + r.Next(10, 40), cy + r.Next(10, 30)), P(cx + r.Next(30, 70), cy + r.Next(24, 60))); }
                        if (r.Next(7) == 0) for (int i = 0; i < 26; i++) Oval(g, Color.FromArgb(70, 86, 116, 92), X(x) + r.Next(-16, 30), Y(y) + r.Next(-18, 14), r.Next(3, 10), r.Next(2, 7));
                        if (inside && r.Next(6) == 0) { float px = X(x) + r.Next(80), py = Y(y + 0.4f), s = 46 + r.Next(60); Oval(g, Color.FromArgb(90, 60, 78, 98), px, py, s, s * 0.34f); Oval(g, Color.FromArgb(60, 176, 206, 220), px - s * 0.15f, py - s * 0.05f, s * 0.6f, s * 0.12f); }
                        x += len;
                    }
                // Low kerb of cut stone around the walkable yard.
                void Block(float x, float y, float bw, float bh)
                {
                    int v = r.Next(18);
                    using (var gap = new SolidBrush(C(40, 42, 54))) g.FillRectangle(gap, x - 4, y - 4, bw + 8, bh + 12);
                    using (var stone = new LinearGradientBrush(new RectangleF(x - 1, y - 1, bw + 2, bh + 2), C(136 + v, 138 + v, 142 + v), C(98 + v, 100 + v, 108 + v), 70f)) g.FillRectangle(stone, x, y, bw, bh);
                    Line(g, Color.FromArgb(120, 206, 212, 218), 2.5f, P(x + 4, y + 3), P(x + bw - 5, y + 3));
                    if (r.Next(3) == 0) Line(g, Color.FromArgb(110, 58, 58, 72), 2, P(x + bw * 0.4f, y + 4), P(x + bw * 0.46f, y + bh * 0.5f), P(x + bw * 0.4f, y + bh - 3));
                }
                const float kerb = 34;
                foreach (float side in new[] { X(0) - kerb - 4, X(18) + 4 })
                    for (float y = Y(edge) + 34; y < Y(0);) { float len = Math.Min(Y(0) - y, 96 + r.Next(60)); Block(side, y, kerb, len - 5); y += len; }
                for (float x = X(0) - kerb - 4; x < X(18) + kerb;) { float len = Math.Min(X(18) + kerb + 4 - x, 130 + r.Next(90)); Block(x, Y(0) + 4, len - 5, kerb); x += len; }
                // River, darker and bluer with distance, with long horizontal strokes.
                var river = new RectangleF(0, 0, w, Y(edge));
                using (var b = new LinearGradientBrush(river, C(44, 66, 92), C(58, 112, 126), 90f)) g.FillRectangle(b, river);
                for (int i = 0; i < 420; i++) { float yy = r.Next((int)Y(edge) - 20), xx = r.Next(w), l = 40 + r.Next(200); Line(g, r.Next(3) == 0 ? Color.FromArgb(34, 190, 224, 226) : Color.FromArgb(46, 24, 44, 66), 2 + r.Next(4), P(xx, yy), P(xx + l * 0.5f, yy + 2), P(xx + l, yy)); }
                // Quay planks and their shadow on the water.
                using (var b = new LinearGradientBrush(new RectangleF(0, Y(edge) - 46, w, 40), Color.FromArgb(0, 14, 20, 32), Color.FromArgb(170, 14, 20, 32), 90f)) g.FillRectangle(b, 0, Y(edge) - 45, w, 38);
                for (float x = 0; x < w;) { float len = 60 + r.Next(50); int v = r.Next(22); using (var b = new SolidBrush(C(124 + v, 98 + v, 84 + v))) g.FillRectangle(b, x + 2, Y(edge) - 10, len - 4, 44); Line(g, Color.FromArgb(120, 72, 54, 52), 2, P(x + 8, Y(edge) + 4 + r.Next(14)), P(x + len - 10, Y(edge) + 6 + r.Next(14))); Oval(g, C(66, 54, 54), x + 10, Y(edge) + 26, 3, 3); x += len; }
                using (var b = new SolidBrush(Color.FromArgb(120, 20, 22, 36))) g.FillRectangle(b, 0, Y(edge) + 34, w, 7);
            }
            Finish(bmp, 0, 0.55f, 77);
            using (var flat = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(flat)) g.DrawImage(bmp, new Rectangle(0, 0, w, h), 0, 0, w, h, GraphicsUnit.Pixel);
                Save(flat, "ground", -minX / width, (4 - 0f) / height, ppu, "ground");
            }
        }
    }

    // ---- effects ----

    static void Soft(string name, int w, int h, Color centre, float ppu, string kind = "unlit")
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            BitmapData d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var px = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f), q = Math.Max(0, 1 - (float)Math.Sqrt(dx * dx + dy * dy));
                    int i = (y * w + x) * 4;
                    px[i] = centre.B; px[i + 1] = centre.G; px[i + 2] = centre.R; px[i + 3] = (byte)(centre.A * q * q * (3 - 2 * q));
                }
            Marshal.Copy(px, 0, d.Scan0, px.Length);
            bmp.UnlockBits(d);
            Save(bmp, name, 0.5f, 0.5f, ppu, kind);
        }
    }

    static void Fx()
    {
        Soft("shadow", 128, 56, Color.FromArgb(210, 8, 8, 20), 168);
        Soft("glow", 256, 256, C(255, 255, 255), 64);
        Soft("dot", 32, 32, C(255, 255, 255), 128);
        for (int v = 0; v < 4; v++)
        {
            int seed = v;
            Part("blood_" + v, -36, -20, 36, 20, g =>
            {
                var r = new Random(seed * 31 + 5);
                Color c = C(150, 22, 28);
                var pts = new PointF[11];
                for (int i = 0; i < 11; i++) { double a = i * Math.PI * 2 / 11; float q = 13 + r.Next(9); pts[i] = P((float)Math.Cos(a) * q * 1.2f, (float)Math.Sin(a) * q * 0.55f); }
                using (var b = new SolidBrush(c)) g.FillClosedCurve(b, pts, FillMode.Winding, 0.6f);
                for (int i = 0; i < 12; i++) { double a = r.NextDouble() * 6.28; float q = 20 + r.Next(14), s = 0.8f + (float)r.NextDouble() * 2.2f; Oval(g, c, (float)Math.Cos(a) * q, (float)Math.Sin(a) * q * 0.5f, s * 1.3f, s * 0.8f); }
                Oval(g, Color.FromArgb(90, 230, 120, 110), -4, -3, 5, 1.2f);
            }, 0, 168, 0.5f);
        }
        Part("flying_sword", -34, -9, 34, 9, g =>
        {
            Line(g, C(60, 44, 46), 4, P(-28, 0), P(-17, 0));
            Poly(g, C(236, 246, 252), P(-15, -2.8f), P(19, -2.6f), P(30, 0), P(19, 2.6f), P(-15, 2.8f));
            Poly(g, C(166, 194, 210), P(-15, 0), P(30, 0), P(19, 2.6f), P(-15, 2.8f));
            Line(g, Gold, 3, P(-16, -6), P(-16, 6));
        }, 0.8f, 336, 0.3f, "unlit");
        Part("ink_fish", -18, -8, 14, 8, g => { using (var b = new SolidBrush(C(22, 36, 62))) { g.FillClosedCurve(b, new[] { P(12, 0), P(5, -4.6f), P(-5, -2.4f), P(-8, 0), P(-5, 2.4f), P(5, 4.6f) }, FillMode.Winding, 0.5f); g.FillPolygon(b, new[] { P(-6, 0), P(-16, -6), P(-13, 0), P(-15.4f, 6) }); } Oval(g, C(170, 210, 220), 7.4f, -1.2f, 0.9f, 0.9f); }, 0, 336, 0.4f, "unlit");
        Part("feather", -16, -5, 16, 5, g => { Fill(g, C(252, 254, 255), C(206, 220, 230), -4, 4, P(-13, 0), P(-4, -3.8f), P(8, -2.6f), P(14, 0), P(7, 2.8f), P(-4, 3.4f)); Line(g, C(150, 170, 186), 0.7f, P(-15, 0.4f), P(12, 0)); }, 0, 336, 0.3f, "unlit");
        Part("ring", -36, -24, 36, 24, g => { using (var pen = new Pen(C(28, 48, 80), 5)) g.DrawEllipse(pen, -30, -18, 60, 36); using (var pen = new Pen(Color.FromArgb(150, 60, 92, 126), 2)) g.DrawEllipse(pen, -23, -13, 46, 26); }, 0, 168, 0.8f, "unlit");
        Part("ripple", -40, -3, 40, 3, g => { Line(g, Color.FromArgb(150, 196, 226, 230), 1.6f, P(-36, 0), P(-12, -1), P(12, 0.6f), P(36, 0)); }, 0, 168, 0);
        using (var bmp = new Bitmap(1024, 256, PixelFormat.Format32bppArgb))
        {
            // Mist band: noise that wraps at the sides, thin at the top and bottom.
            BitmapData d = bmp.LockBits(new Rectangle(0, 0, 1024, 256), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var px = new byte[1024 * 256 * 4];
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 1024; x++)
                {
                    float N(float q) => Smooth(q / 110, y / 46f, 3) * 0.65f + Smooth(q / 42, y / 20f, 4) * 0.35f;
                    float v = N(x) * Math.Min(1, (1024 - x) / 200f) + N(x - 1024) * Math.Max(0, 1 - (1024 - x) / 200f);
                    float fade = (float)Math.Sin(Math.PI * (y + 0.5) / 256);
                    int i = (y * 1024 + x) * 4;
                    px[i] = 224; px[i + 1] = 214; px[i + 2] = 200;
                    px[i + 3] = (byte)(150 * Math.Max(0, v - 0.34f) / 0.66f * fade);
                }
            Marshal.Copy(px, 0, d.Scan0, px.Length);
            bmp.UnlockBits(d);
            Save(bmp, "mist", 0.5f, 0.5f, 84, "lit");
        }
    }
}
