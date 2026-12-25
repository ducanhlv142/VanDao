using VanDao;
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
static partial class ArtGen
{
    const float FigurePpu = 84;
    static string root, args_sheet;
    static bool Fine => pieces != null && Wardrobe.FromPaintings; // people stand next to a painting, so their lines are finer than the scenery's
    static readonly SortedDictionary<string, string> manifest = new SortedDictionary<string, string>(StringComparer.Ordinal); // a part painted twice keeps the later picture

    static readonly Color Ink = Color.FromArgb(26, 22, 32), Steel = Color.FromArgb(196, 212, 222), Gold = Color.FromArgb(190, 146, 80), Leather = Color.FromArgb(74, 54, 52);

    static int Main(string[] args)
    {
        if (args.Length > 1 && args[0] == "hud") { HudSheet(args[1]); return 0; }
        if (args.Length > 2 && args[0] == "sheet") // a picture of one character for people to judge; leaves the game's sprites alone
        {
            args_sheet = args[1];
            Gear();
            People();
            WildPeople();
            if (Wardrobe.FromPaintings) Paint(args[2]);
            if (args.Length > 3) SelfSheet(args_sheet); else Sheet(args_sheet);
            return 0;
        }
        if (args.Length > 1 && args[0] == "bar") // only the globes and icons, into the game's sprites: seconds instead of the whole repaint
        {
            root = args[1];
            pieces = null;
            string list = Path.Combine(root, "sprites.json");
            foreach (string line in File.ReadAllLines(list)) if (line.Contains("\"name\"")) manifest[line.Split('"')[3]] = line.TrimEnd(',');
            HudArt();
            ItemArt();
            WildItems();
            WildArt();
            PierItems();
            PierArt();
            Manifest();
            return 0;
        }
        root = args[0]; // then the folder with the paintings
        Directory.CreateDirectory(root);
        Gear();
        People();
        WildPeople();
        if (Wardrobe.FromPaintings) Paint(args[1]);
        foreach (var one in pieces) Write(one.Key, one.Value);
        pieces = null;
        World();
        WildArt();
        PierArt();
        Fx();
        HudArt();
        ItemArt();
        WildItems();
        PierItems();
        Manifest();
        return 0;
    }

    static void Manifest() => File.WriteAllText(Path.Combine(root, "sprites.json"), "{\n  \"sprites\": [\n" + string.Join(",\n", manifest.Values) + "\n  ]\n}\n", new UTF8Encoding(false));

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
    static void Part(string name, float left, float top, float right, float bottom, Action<Graphics> draw, float ink = 1.15f, float ppu = 336, float shade = 1, string shader = "lit", Func<float, float, float> warp = null)
    {
        float s = ppu / FigurePpu, pad = warp == null ? 3 : 8;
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
            if (warp != null) Warp(bmp, (pad - left) * s, (x, y) => warp(x, y / s + top - pad));
            Finish(bmp, ink * s * (Fine ? 0.45f : 1), shade, name.GetHashCodeStable());
            if (Fine) Aged(bmp, s);
            Save(bmp, name, (pad - left) * s / w, 1 - (pad - top) * s / h, ppu, shader);
        }
    }

    static int GetHashCodeStable(this string s) { int h = 17; foreach (char c in s) h = unchecked(h * 31 + c); return h & 0xffff; }

    /// <summary>Widens or narrows a picture row by row around the joint, separately to the left and to the right.</summary>
    static void Warp(Bitmap bmp, float middle, Func<float, float, float> scale)
    {
        int w = bmp.Width, h = bmp.Height;
        BitmapData d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        byte[] src = new byte[w * h * 4], dst = new byte[w * h * 4];
        Marshal.Copy(d.Scan0, src, 0, src.Length);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float at = middle + (x + 0.5f - middle) / scale(x + 0.5f - middle, y) - 0.5f;
                int a = (int)Math.Floor(at), o = (y * w + x) * 4;
                float t = at - a, alpha = 0, b = 0, g = 0, r = 0;
                for (int k = 0; k < 2; k++)
                {
                    if (a + k < 0 || a + k >= w) continue;
                    int i = (y * w + a + k) * 4;
                    float q = src[i + 3] * (k == 0 ? 1 - t : t);
                    alpha += q; b += src[i] * q; g += src[i + 1] * q; r += src[i + 2] * q;
                }
                if (alpha <= 0) continue;
                dst[o] = (byte)(b / alpha + 0.5f); dst[o + 1] = (byte)(g / alpha + 0.5f); dst[o + 2] = (byte)(r / alpha + 0.5f); dst[o + 3] = (byte)(alpha + 0.5f);
            }
        Marshal.Copy(dst, 0, d.Scan0, dst.Length);
        bmp.UnlockBits(d);
    }

    static void Save(Bitmap bmp, string name, float px, float py, float ppu, string shader)
    {
        if (pieces != null) { pieces[name] = new Piece { Picture = (Bitmap)bmp.Clone(), PivotX = px * bmp.Width, PivotY = (1 - py) * bmp.Height, Ppu = ppu }; return; } // people and gear are finished in Paint
        bmp.Save(Path.Combine(root, name + ".png"), ImageFormat.Png);
        manifest[name] = string.Format(CultureInfo.InvariantCulture, "    {{\"name\": \"{0}\", \"pivotX\": {1:0.#####}, \"pivotY\": {2:0.#####}, \"ppu\": {3}, \"kind\": \"{4}\"}}", name, px, py, ppu, shader);
    }

    static void Write(string name, Piece p)
    {
        p.Picture.Save(Path.Combine(root, name + ".png"), ImageFormat.Png);
        manifest[name] = string.Format(CultureInfo.InvariantCulture, "    {{\"name\": \"{0}\", \"pivotX\": {1:0.#####}, \"pivotY\": {2:0.#####}, \"ppu\": {3}, \"kind\": \"lit\"}}", name, p.PivotX / p.Picture.Width, 1 - p.PivotY / p.Picture.Height, p.Ppu);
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
        Part("scabbard", -5, -4, 5, 46, g => { Fill(g, C(66, 48, 54), C(40, 30, 38), -3, 44, P(-1.9f, -3), P(1.9f, -3), P(1.6f, 30), P(0.9f, 44), P(-0.9f, 44), P(-1.6f, 30)); Line(g, Gold, 1.4f, P(-1.8f, 0), P(1.8f, 0)); Line(g, Gold, 1.4f, P(-1.7f, 13), P(1.7f, 13)); }, 0.7f);
        Part("pole", -9, -152, 12, 3, g => { g.ScaleTransform(1, 1.12f); Line(g, C(112, 88, 62), 3.6f, P(0, 0), P(-1, -66), P(-3, -128)); Line(g, C(150, 122, 88), 1, P(-1, -4), P(-2, -66), P(-3.6f, -124)); Line(g, C(196, 140, 74), 3, P(-3, -128), P(2, -133), P(7, -130), P(8, -122)); });
        Part("wound", -7, -7, 7, 7, g => { Line(g, C(112, 14, 20), 3.6f, P(-5, -5), P(0, 0.6f), P(5, 5)); Line(g, C(196, 36, 38), 1.8f, P(-4, -4.4f), P(0, 0), P(4, 4.2f)); }, 0, 336, 0.2f);
    }

    // ---- Ben Tro ----

    static void World()
    {
        Ground();
        Mud();
        River();
        Part("snag", -46, -112, 48, 26, g =>
        {
            Oval(g, C(40, 46, 52), 0, 3, 42, 17);
            Fill(g, C(104, 92, 84), C(46, 44, 50), -100, 10, P(-24, 4), P(-20, -40), P(-22, -74), P(-12, -96), P(-4, -78), P(6, -104), P(14, -70), P(22, -60), P(20, -26), P(30, 6), P(4, 12));
            Line(g, C(74, 66, 64), 7, P(18, -56), P(34, -70), P(42, -90));
            for (int i = -2; i <= 2; i++) Line(g, Color.FromArgb(130, 34, 30, 36), 1.4f, P(i * 8, 4), P(i * 7 + 2, -36), P(i * 6, -68 + i * i * 3));
            for (int i = 0; i < 2; i++) Line(g, C(176, 156, 118), 5, P(-22, -30 + i * 6), P(0, -25 + i * 6), P(21, -29 + i * 6));
            Fill(g, Color.FromArgb(150, 78, 104, 78), Color.FromArgb(210, 50, 78, 62), -20, 10, P(-26, -10), P(-10, -20), P(6, -8), P(26, -14), P(30, 6), P(0, 12), P(-26, 6));
        }, 1.5f, 200);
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
        // The two trades that need more than what they wear.
        Part("net_rack", -52, -96, 52, 8, g =>
        {
            const string sheet = "M -42 -84 C -20 -76 20 -76 42 -84 C 40 -58 42 -36 36 -14 C 18 -4 -14 -6 -34 -16 C -42 -38 -40 -60 -42 -84 Z";
            foreach (int e in new[] { -1, 1 }) { Stroke(g, Ink, 7, P(e * 43, -94), P(e * 43.6f, -46), P(e * 43, 6)); Stroke(g, C(116, 90, 72), 5, P(e * 43, -92), P(e * 43.6f, -46), P(e * 43, 4)); }
            Stroke(g, Ink, 6, P(-50, -85), P(0, -83), P(50, -86)); Stroke(g, C(134, 104, 80), 4, P(-49, -85), P(0, -83), P(49, -86));
            using (GraphicsPath p = Shape(sheet)) using (var b = new SolidBrush(Color.FromArgb(70, 150, 140, 116))) g.FillPath(b, p);
            Mesh(g, C(60, 52, 54), sheet, 7);
            GraphicsState st = g.Save(); g.TranslateTransform(0.7f, -0.7f); Mesh(g, C(224, 208, 168), sheet, 7); g.Restore(st);
            Tear(g, P(-6, -40), P(-13, -30), P(-8, -20), P(3, -19), P(8, -30), P(3, -41), P(-6, -40));
            for (int i = -4; i <= 4; i++) { Oval(g, Ink, i * 8.6f, -8 - Math.Abs(i) * 1.6f, 2.6f, 2.2f); Oval(g, C(186, 120, 84), i * 8.6f, -8 - Math.Abs(i) * 1.6f, 1.9f, 1.5f); }
        }, 0.4f, 252, 0.3f);
        Part("rice_sacks", -46, -52, 46, 10, g =>
        {
            void Sack(float x, float y, float turn, Color c)
            {
                GraphicsState st = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(turn);
                Cel(g, "M -20 -11 C -21 -15 -16 -15 -13 -13 C -5 -16 6 -16 13 -13 C 16 -15 21 -15 20 -11 C 23 -4 23 4 20 9 C 21 13 16 13 13 11 C 5 14 -5 14 -13 11 C -16 13 -21 13 -20 9 C -23 4 -23 -4 -20 -11 Z", c, "M -24 4 C -8 8 10 8 24 0 L 24 16 L -24 16 Z", "M -14 -11 C -5 -13.4 4 -13.4 10 -11.6 L 9 -9 C 3 -10.6 -5 -10.4 -13 -8 Z", 1.1f);
                foreach (int e in new[] { -1, 1 }) Stroke(g, C(110, 72, 52), 1.5f, P(e * 15.4f, -13), P(e * 16.8f, 0), P(e * 15.4f, 11));
                Stroke(g, C(150, 62, 50), 1.6f, P(-5, -4), P(0, -6), P(5, -4), P(0, 4), P(-5, -4));
                g.Restore(st);
            }
            Sack(-21, -6, -2, C(206, 184, 142)); Sack(21, -5, 3, C(196, 172, 130)); Sack(0, -28, 5, C(216, 196, 154));
        }, 0.4f, 252, 0.3f);
        Part("banner", -30, -168, 40, 9, g =>
        {
            Fill(g, C(122, 92, 72), C(70, 50, 46), -160, 4, P(-3, 4), P(3, 4), P(2.4f, -160), P(-2.4f, -160));
            Line(g, C(134, 102, 78), 4, P(-20, -150), P(30, -152));
            Fill(g, C(206, 198, 178), C(164, 152, 138), -150, -52, P(-14, -149), P(26, -151), P(27, -112), P(25, -62), P(16, -52), P(6, -58), P(-3, -50), P(-13, -56), P(-12, -104));
            // a wave under a lamp: nobody has agreed on a seal yet, so it is only paint
            Line(g, C(70, 92, 108), 3, P(-6, -84), P(0, -90), P(7, -84), P(14, -90), P(20, -84));
            Oval(g, C(176, 74, 54), 7, -112, 8, 9);
            Oval(g, C(246, 206, 128), 7, -110, 3, 4.4f);
        }, 1.3f, 168);
        Part("tea_table", -44, -40, 44, 12, g =>
        {
            foreach (int e in new[] { -1, 1 }) Fill(g, C(88, 60, 54), C(50, 34, 38), -14, 8, P(e * 32, -14), P(e * 26, -14), P(e * 27, 8), P(e * 32, 8));
            Fill(g, C(136, 92, 70), C(86, 58, 52), -22, -10, P(-38, -20), P(38, -20), P(40, -12), P(-40, -12));
            Fill(g, C(96, 116, 108), C(58, 72, 72), -36, -18, P(-18, -20), P(-21, -28), P(-14, -34), P(-5, -34), P(1, -28), P(8, -31), P(3, -23), P(-1, -19));
            foreach (float x in new[] { 15f, 27f }) { Fill(g, C(222, 214, 196), C(168, 160, 150), -26, -19, P(x - 4, -26), P(x + 4, -26), P(x + 2.6f, -19), P(x - 2.6f, -19)); Oval(g, C(112, 78, 48), x, -25.4f, 3, 1.1f); }
        }, 1.2f, 168);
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

    static void Ground() { Paved(false); Paved(true); }

    /// <summary>The landing, or the temple yard: warmer stone and, past the kerb, shelf after shelf of small lamps.</summary>
    static void Paved(bool temple)
    {
        Color T(Color c) => temple ? Mix(c, C(134, 100, 84), 0.36f) : c;
        // Covers x -6..24, y -4..14 around the 18 x 10 yard. Quay edge at 8.6.
        float ppu = temple ? 96 : 128;
        const float minX = -6, maxY = 14, width = 30, height = 18, edge = 8.6f;
        int w = (int)(width * ppu), h = (int)(height * ppu);
        var r = new Random(temple ? 31 : 11);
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
                            using (var b = new LinearGradientBrush(new RectangleF(X(x) - 9, Y(y + 0.86f) - 9, len * ppu + 18, 0.86f * ppu + 18), T(C(98 + v, 102 + v, 111 + v)), T(C(78 + v, 81 + v, 92 + v)), 65f)) g.FillPath(b, path);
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
                    using (var stone = new LinearGradientBrush(new RectangleF(x - 1, y - 1, bw + 2, bh + 2), T(C(136 + v, 138 + v, 142 + v)), T(C(98 + v, 100 + v, 108 + v)), 70f)) g.FillRectangle(stone, x, y, bw, bh);
                    Line(g, Color.FromArgb(120, 206, 212, 218), 2.5f, P(x + 4, y + 3), P(x + bw - 5, y + 3));
                    if (r.Next(3) == 0) Line(g, Color.FromArgb(110, 58, 58, 72), 2, P(x + bw * 0.4f, y + 4), P(x + bw * 0.46f, y + bh * 0.5f), P(x + bw * 0.4f, y + bh - 3));
                }
                const float kerb = 34;
                foreach (float side in new[] { X(0) - kerb - 4, X(18) + 4 })
                    for (float y = Y(edge) + 34; y < Y(0);) { float len = Math.Min(Y(0) - y, 96 + r.Next(60)); Block(side, y, kerb, len - 5); y += len; }
                for (float x = X(0) - kerb - 4; x < X(18) + kerb;) { float len = Math.Min(X(18) + kerb + 4 - x, 130 + r.Next(90)); Block(x, Y(0) + 4, len - 5, kerb); x += len; }
                if (temple)
                    for (float y = -3.6f; y < edge - 0.7f; y += 0.62f)
                    {
                        bool below = y < -0.9f;
                        for (float x = minX + 0.2f; x < 24; x += 0.34f)
                        {
                            if (!below && x > -0.8f && x < 18.8f) continue;
                            if (r.Next(9) == 0) continue; // sold out
                            float px = X(x) + r.Next(-3, 4), py = Y(y);
                            bool lit = r.Next(7) != 0;
                            if (lit) { Oval(g, Color.FromArgb(34, 255, 176, 92), px, py - 8, 20, 17); Oval(g, Color.FromArgb(60, 255, 190, 104), px, py - 8, 10, 9); }
                            Oval(g, C(54, 40, 42), px, py + 1, 8, 4.4f);
                            Oval(g, C(118, 82, 62), px, py, 7, 3.4f);
                            if (lit) Oval(g, C(255, 224, 160), px, py - 6, 2.4f, 5);
                        }
                        using (var b = new SolidBrush(Color.FromArgb(150, 46, 32, 34)))
                            if (below) g.FillRectangle(b, 0, Y(y) + 5, w, 6);
                            else { g.FillRectangle(b, 0, Y(y) + 5, X(-0.75f), 6); g.FillRectangle(b, X(18.75f), Y(y) + 5, w - X(18.75f), 6); }
                    }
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
                Save(flat, temple ? "ground_temple" : "ground", -minX / width, (4 - 0f) / height, ppu, "ground");
            }
        }
    }

    static void Mud()
    {
        // The reed flat, same frame as the yard: wet mud, standing water and stubble, soft edge into the river at 8.6.
        const float ppu = 96, minX = -6, maxY = 14, width = 30, height = 18, edge = 8.6f;
        int w = (int)(width * ppu), h = (int)(height * ppu);
        var r = new Random(23);
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float shore = (maxY - edge) * ppu;
                using (var b = new LinearGradientBrush(new RectangleF(0, 0, w, h), C(82, 88, 90), C(66, 68, 72), 90f)) g.FillRectangle(b, 0, 0, w, h);
                for (int i = 0; i < 900; i++) { float s = 20 + r.Next(90); int v = r.Next(26); Oval(g, Color.FromArgb(46, 62 + v * 2, 66 + v * 2, 62 + v), r.Next(w), shore + r.Next(h - (int)shore), s * 1.6f, s * 0.42f); }
                for (int i = 0; i < 60; i++) { float s = 30 + r.Next(90), x = r.Next(w), y = shore + 40 + r.Next(h - (int)shore); Oval(g, Color.FromArgb(150, 50, 66, 78), x, y, s * 1.5f, s * 0.36f); Oval(g, Color.FromArgb(70, 150, 182, 194), x - s * 0.2f, y - s * 0.05f, s, s * 0.12f); }
                for (int i = 0; i < 1500; i++) { float x = r.Next(w), y = shore + 20 + r.Next(h - (int)shore); Line(g, Color.FromArgb(120, 120 + r.Next(40), 126 + r.Next(30), 104), 2, P(x, y), P(x + r.Next(-4, 6), y - 8 - r.Next(12))); }
                using (var b = new LinearGradientBrush(new RectangleF(0, -1, w, shore + 2), C(38, 56, 78), C(58, 92, 104), 90f)) g.FillRectangle(b, 0, 0, w, shore);
                for (int i = 0; i < 300; i++) { float yy = r.Next((int)shore - 10), xx = r.Next(w), l = 30 + r.Next(150); Line(g, r.Next(3) == 0 ? Color.FromArgb(30, 190, 224, 226) : Color.FromArgb(46, 24, 44, 66), 2 + r.Next(3), P(xx, yy), P(xx + l * 0.5f, yy + 2), P(xx + l, yy)); }
                for (float x = -20; x < w; x += 26) { float s = 26 + r.Next(26); Oval(g, C(70 + r.Next(10), 76 + r.Next(8), 80), x, shore + 12, s, 10 + r.Next(9)); }
            }
            Finish(bmp, 0, 0.5f, 91);
            using (var flat = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(flat)) g.DrawImage(bmp, new Rectangle(0, 0, w, h), 0, 0, w, h, GraphicsUnit.Pixel);
                Save(flat, "ground_reeds", -minX / width, 4 / height, ppu, "ground");
            }
        }
    }

    /// <summary>The middle of the river at night with the ferry in it, seen from the same height as the yards. The deck matches folk.opening.</summary>
    static void River()
    {
        const float ppu = 96, minX = -6, maxY = 14, width = 30, height = 18;
        int w = (int)(width * ppu), h = (int)(height * ppu);
        var r = new Random(47);
        PointF At(float x, float y) => P((x - minX) * ppu, (maxY - y) * ppu);
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new LinearGradientBrush(new RectangleF(0, -1, w, h + 2), C(36, 54, 78), C(54, 92, 108), 90f)) g.FillRectangle(b, 0, 0, w, h);
                for (int i = 0; i < 900; i++) { float yy = r.Next(h), xx = r.Next(w), l = 40 + r.Next(200); Line(g, r.Next(3) == 0 ? Color.FromArgb(32, 190, 224, 226) : Color.FromArgb(46, 20, 38, 60), 2 + r.Next(4), P(xx, yy), P(xx + l * 0.5f, yy + 2), P(xx + l, yy)); }
                PointF[] Hull(float grow) => new[] { At(2.6f - grow, 5.1f), At(4.2f, 6.25f + grow), At(9, 6.45f + grow), At(13.6f, 6.25f + grow), At(15.3f + grow, 5.2f), At(13.8f, 3.85f - grow), At(9, 3.6f - grow), At(4.2f, 3.85f - grow) };
                using (var b = new SolidBrush(Color.FromArgb(90, 12, 20, 34))) g.FillClosedCurve(b, Hull(0.38f), FillMode.Winding, 0.25f);
                using (var b = new SolidBrush(C(58, 42, 44))) g.FillClosedCurve(b, Hull(0.12f), FillMode.Winding, 0.25f);
                using (var path = new GraphicsPath())
                {
                    path.AddClosedCurve(Hull(-0.06f), 0.25f);
                    using (var b = new SolidBrush(C(112, 86, 70))) g.FillPath(b, path);
                    GraphicsState st = g.Save();
                    g.SetClip(path);
                    for (float y = 3.4f; y < 6.6f; y += 0.36f)
                        for (float x = 2 - (float)r.NextDouble(); x < 16;)
                        {
                            float len = 1.6f + (float)r.NextDouble() * 1.6f;
                            int v = r.Next(20);
                            PointF a = At(x, y + 0.36f);
                            using (var b = new SolidBrush(C(104 + v, 80 + v, 66 + v))) g.FillRectangle(b, a.X + 1.5f, a.Y + 1.5f, len * ppu - 3, 0.36f * ppu - 3);
                            Line(g, Color.FromArgb(70, 62, 44, 44), 1.6f, P(a.X + 8, a.Y + 14 + r.Next(10)), P(a.X + len * ppu - 12, a.Y + 14 + r.Next(10)));
                            x += len;
                        }
                    // wet everywhere but one place
                    PointF dry = At(6.4f, 4.8f);
                    for (int i = 0; i < 70; i++) { PointF a = At(3.4f + (float)r.NextDouble() * 11, 3.9f + (float)r.NextDouble() * 2.3f); if (Math.Abs(a.X - dry.X) < 74 && Math.Abs(a.Y - dry.Y) < 48) continue; Oval(g, Color.FromArgb(60, 50, 66, 88), a.X, a.Y, 18 + r.Next(34), 6 + r.Next(9)); }
                    g.Restore(st);
                }
                foreach (float x in new[] { 4.4f, 7.4f, 10.4f, 13.4f }) { Line(g, C(70, 50, 46), 9, At(x, 3.62f), At(x, 3.95f)); Line(g, C(70, 50, 46), 9, At(x, 6.1f), At(x, 6.42f)); }
                // two painted marks on the side nearest to us
                foreach (float x in new[] { 9.55f, 9.85f }) Line(g, C(222, 220, 208), 5, At(x, 3.66f), At(x, 3.9f));
                PointF bag = At(7.8f, 6.0f);
                Oval(g, C(58, 44, 50), bag.X, bag.Y + 10, 34, 12); Oval(g, C(126, 104, 92), bag.X, bag.Y, 30, 19); Oval(g, C(150, 126, 108), bag.X - 6, bag.Y - 5, 17, 9); Line(g, C(74, 54, 54), 4, P(bag.X - 9, bag.Y - 18), P(bag.X, bag.Y - 10), P(bag.X + 11, bag.Y - 20));
            }
            Finish(bmp, 0, 0.5f, 53);
            using (var flat = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(flat)) g.DrawImage(bmp, new Rectangle(0, 0, w, h), 0, 0, w, h, GraphicsUnit.Pixel);
                Save(flat, "ground_river", -minX / width, 4 / height, ppu, "ground");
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
