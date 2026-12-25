using System.Collections.Generic;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using VanDao;

/// <summary>Cuts a painted sheet of loose parts into pieces for the puppet. Sizes are figure pixels per picture pixel, joints are picture pixels.</summary>
static partial class ArtGen
{
    static void Cut(Bitmap sheet, string name, int x0, int y0, int x1, int y1, float jointX, float jointY, float sx, float sy, bool lay = false)
    {
        const float dense = 8; // picture pixels per figure pixel, close to what the painting holds
        x0 -= 3; y0 -= 3; x1 += 4; y1 += 4;
        int w = (int)Math.Ceiling((x1 - x0) * sx * dense), h = (int)Math.Ceiling((y1 - y0) * sy * dense);
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(sheet, new Rectangle(0, 0, w, h), new Rectangle(x0, y0, x1 - x0, y1 - y0), GraphicsUnit.Pixel);
        }
        float px = (jointX - x0) * sx * dense, py = (jointY - y0) * sy * dense;
        if (lay) { bmp.RotateFlip(RotateFlipType.Rotate270FlipNone); float t = px; px = py; py = w - t; } // hanging down becomes pointing right
        pieces[name] = new Piece { Picture = bmp, PivotX = px, PivotY = py, Ppu = FigurePpu * dense };
    }

    /// <summary>Places a separate painting by its size; crumbs around it are dropped.</summary>
    static void Set(string folder, string part, string name, float wide, float high, float jointX, float jointY, float dark = 1, float grey = 0)
    {
        using (var b = new Bitmap(System.IO.Path.Combine(folder, part + ".png")))
        {
            Canvas2 c = new Canvas2(b, 0, 0, b.Width, b.Height).Whole();
            int l = c.W, t = c.H, r = 0, d = 0;
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    Color q = c.Dots[y * c.W + x];
                    if (q.A > 40) { l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); d = Math.Max(d, y); }
                    if (q.A == 0 || dark == 1 || q.B > q.R + 22) continue; // the blue ribbon keeps its colour
                    float m = (q.R + q.G + q.B) / 3f;
                    int Tone(int v) => (int)Math.Max(0, Math.Min(255, (v + (m - v) * grey) * dark));
                    c.Dots[y * c.W + x] = Color.FromArgb(q.A, Tone(q.R), Tone(q.G), Tone(q.B));
                }
            c.Cut(name, l + jointX * (r - l), t + jointY * (d - t), wide / (r - l), high / (d - t));
        }
    }

    static void Fit(string folder, string part, string name, int x0, int y0, int x1, int y1, float jointX, float jointY, float sx, float sy, bool lay = false, float dark = 1, float grey = 0)
    {
        using (var b = new Bitmap(System.IO.Path.Combine(folder, part + ".png")))
        {
            int l = b.Width, t = b.Height, r = 0, d = 0;
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                    if (b.GetPixel(x, y).A > 40) { l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); d = Math.Max(d, y); }
            if (dark < 1 || grey > 0)
                for (int y = t; y <= d; y++)
                    for (int x = l; x <= r; x++)
                    {
                        Color c = b.GetPixel(x, y);
                        if (c.B > c.R + 22 && part.Contains("Hair")) continue; // the blue ribbon keeps its colour
                        float m = (c.R + c.G + c.B) / 3f;
                        int Tone(int v) => (int)Math.Max(0, Math.Min(255, (v + (m - v) * grey) * dark));
                        b.SetPixel(x, y, Color.FromArgb(c.A, Tone(c.R), Tone(c.G), Tone(c.B)));
                    }
            float kx = (r - l) / (float)(x1 - x0), ky = (d - t) / (float)(y1 - y0);
            Console.WriteLine(part + " " + b.Width + "x" + b.Height + " corner alpha " + b.GetPixel(0, 0).A + ", wider " + kx.ToString("0.00") + ", taller " + ky.ToString("0.00"));
            if (part == "01-Head") // the neck is painted long so it can go under the collar; the head is layered above the collar, so cut it there
                for (int y = t; y <= d; y++)
                    for (int x = l; x <= r; x++)
                    {
                        float over = (y - t) / ky + y0 - (272 + ((x - l) / kx + x0 - 95) * 0.42f);
                        if (over <= 0) continue;
                        Color c = b.GetPixel(x, y);
                        b.SetPixel(x, y, Color.FromArgb((int)(c.A * Math.Max(0, 1 - over)), c));
                    }
            Cut(b, name, l, t, r, d, l + (jointX - x0) * kx, t + (jointY - y0) * ky, sx / kx, sy / ky, lay);
        }
    }

    /// <summary>A copy of part of a painting that can be masked and repaired before it is cut out.</summary>
    sealed class Canvas2
    {
        public readonly int X0, Y0, W, H;
        public readonly Color[] Dots;
        public Canvas2(Bitmap b, int x0, int y0, int x1, int y1)
        {
            X0 = x0; Y0 = y0; W = x1 - x0; H = y1 - y0;
            Dots = new Color[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) Dots[y * W + x] = b.GetPixel(x0 + x, y0 + y);
        }
        public Color this[int x, int y]
        {
            get => x < X0 || y < Y0 || x >= X0 + W || y >= Y0 + H ? Color.Transparent : Dots[(y - Y0) * W + x - X0];
            set => Dots[(y - Y0) * W + x - X0] = value;
        }

        /// <summary>1 inside the outline, 0 outside, soft on the edge.</summary>
        public float[] Inside(string outline)
        {
            var m = new float[W * H];
            using (var b = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(b))
            using (GraphicsPath p = Shape(outline))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(-X0, -Y0);
                g.FillPath(Brushes.White, p);
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) m[y * W + x] = b.GetPixel(x, y).A / 255f;
            }
            return m;
        }

        public Canvas2 Keep(Func<int, int, float> amount)
        {
            for (int y = Y0; y < Y0 + H; y++) for (int x = X0; x < X0 + W; x++) { Color c = this[x, y]; this[x, y] = Color.FromArgb((int)(c.A * Math.Max(0, Math.Min(1, amount(x, y)))), c); }
            return this;
        }
        public Canvas2 Keep(string outline) { float[] m = Inside(outline); return Keep((x, y) => m[(y - Y0) * W + x - X0]); }

        /// <summary>Takes the other half of the body, mirrored at middle, wherever the outline covers something that has to go.</summary>
        public Canvas2 Mirror(string outline, float middle)
        {
            float[] m = Inside(outline);
            var old = (Color[])Dots.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float k = m[y * W + x];
                    if (k <= 0) continue;
                    int from = (int)(2 * middle) - (x + X0) - X0;
                    Color a = old[y * W + x], b = from < 0 || from >= W ? Color.Transparent : old[y * W + from];
                    if (k > 0.99f || b.A == 0) Dots[y * W + x] = b; else Dots[y * W + x] = Mix(a, b, k);
                }
            return this;
        }

        /// <summary>Paints cloth over marked spots, reflected from both ends of the gap in the same row.</summary>
        public Canvas2 Heal(Func<int, int, Color, bool> gone)
        {
            for (int y = Y0; y < Y0 + H; y++)
            {
                var bad = new bool[W];
                for (int x = 0; x < W; x++) if (gone(x + X0, y, this[x + X0, y])) for (int k = -2; k <= 2; k++) if (x + k >= 0 && x + k < W) bad[x + k] = true;
                for (int x = 0; x < W; x++)
                {
                    if (!bad[x]) continue;
                    int a = x, b = x;
                    while (b < W && bad[b]) b++;
                    Color Side(int edge, int step, int away)
                    {
                        int room = 0;
                        while (room < 14 && edge + step * room >= 0 && edge + step * room < W && !bad[edge + step * room] && Dots[(y - Y0) * W + edge + step * room].A > 200) room++;
                        if (room == 0) return Color.Transparent;
                        int z = away % (2 * room);
                        return Dots[(y - Y0) * W + edge + step * (z < room ? z : 2 * room - 1 - z)];
                    }
                    for (int i = a; i < b; i++)
                    {
                        Color l = Side(a - 1, -1, i - a), r = Side(b, 1, b - 1 - i);
                        float t = (i - a + 0.5f) / (b - a);
                        Dots[(y - Y0) * W + i] = l.A == 0 ? r : r.A == 0 ? l : Mix(l, r, t * t * (3 - 2 * t));
                    }
                    x = b;
                }
            }
            return this;
        }

        /// <summary>Repaints what the outline covers, row by row, from the cloth on either side of it.</summary>
        public Canvas2 Cover(string outline)
        {
            float[] m = Inside(outline);
            var old = (Color[])Dots.Clone();
            Color? Near(int x, int row, int step)
            {
                float r = 0, g = 0, b = 0, n = 0;
                for (int j = Math.Max(0, row - 3); j <= Math.Min(H - 1, row + 3); j++)
                    for (int i = 2; i < 11; i++) { int q = x + step * i; if (q < 0 || q >= W || m[j * W + q] > 0) continue; Color c = old[j * W + q]; if (c.A < 200) continue; r += c.R; g += c.G; b += c.B; n++; }
                return n < 8 ? (Color?)null : C((int)(r / n), (int)(g / n), (int)(b / n));
            }
            for (int y = 0; y < H; y++)
            {
                int a = 0, z = W - 1;
                while (a < W && m[y * W + a] <= 0) a++;
                while (z >= 0 && m[y * W + z] <= 0) z--;
                if (a >= z) continue;
                Color? left = Near(a, y, -1), right = Near(z, y, 1);
                if (left == null && right == null) continue;
                for (int x = a; x <= z; x++)
                {
                    float t = Ease(0, 1, (x - a) / (float)(z - a));
                    Color c = Mix(left ?? right.Value, right ?? left.Value, t);
                    float light = 1 + 0.3f * (Smooth(x / 1.6f, y / 2.4f, 12) - 0.5f) + 0.26f * (Smooth(x / 11f, y / 26f, 13) - 0.5f);
                    c = C((int)Math.Min(255, c.R * light), (int)Math.Min(255, c.G * light), (int)Math.Min(255, c.B * light));
                    float k = m[y * W + x];
                    Dots[y * W + x] = old[y * W + x].A < 200 ? c : Mix(old[y * W + x], c, k);
                }
            }
            return this;
        }

        /// <summary>New cloth between two columns, lit like the cloth on either side, with a middle seam and folds gathering at the belt.</summary>
        public Canvas2 Weave(int left, int right, int top, int bottom)
        {
            Color Near(int x0, int x1, int row)
            {
                float r = 0, g = 0, b = 0, n = 0;
                for (int y = Math.Max(top, row - 9); y <= Math.Min(bottom, row + 9); y++) for (int x = x0; x < x1; x++) { Color c = this[x, y]; if (c.A < 200 || HairInk(c)) continue; r += c.R; g += c.G; b += c.B; n++; }
                return n < 12 ? C(64, 71, 92) : C((int)(r / n), (int)(g / n), (int)(b / n));
            }
            for (int y = top; y <= bottom; y++)
            {
                Color a = Near(left - 22, left, y), z = Near(right, right + 16, y);
                for (int x = left - 12; x < right + 8; x++)
                {
                    Color own = this[x, y];
                    if (own.A < 200 && y > 176) continue;
                    float t = Clamp01((x - left) / (float)(right - left)), u = (x - 1240) / 60f, low = Ease(230, 340, y);
                    float fold = 0.13f * low * (float)Math.Sin(u * 15 + 0.5f * Math.Sin(y * 0.03f)) + 0.05f * (float)Math.Sin(u * 5 + y * 0.012f);
                    float light = 1 + fold + 0.24f * (Smooth(x / 1.6f, y / 3.4f, 12) - 0.5f) + 0.2f * (Smooth(x / 13f, y / 17f, 13) - 0.5f) - 0.12f * u * u;
                    if (Math.Abs(x - 1240 - 0.8f * Math.Sin(y * 0.05f)) < 0.9f) light *= 0.62f;
                    Color c = Mix(a, z, t);
                    c = C((int)Math.Min(255, c.R * light), (int)Math.Min(255, c.G * light), (int)Math.Min(255, c.B * light));
                    float k = HairInk(own) ? 1 : Math.Min(Ease(left - 12, left + 4, x), 1 - Ease(right - 6, right + 8, x));
                    this[x, y] = own.A < 200 ? c : Mix(own, c, k);
                }
            }
            return this;
        }

        /// <summary>Drops every loose crumb, keeping the one big piece.</summary>
        public Canvas2 Whole()
        {
            var mark = new int[W * H];
            var todo = new Stack<int>();
            int id = 0, best = 0, most = 0;
            for (int i = 0; i < mark.Length; i++)
            {
                if (mark[i] != 0 || Dots[i].A < 40) continue;
                int count = 0;
                mark[i] = ++id; todo.Push(i);
                while (todo.Count > 0)
                {
                    int at = todo.Pop(), x = at % W, y = at / W;
                    count++;
                    void Try(int nx, int ny) { if (nx < 0 || ny < 0 || nx >= W || ny >= H) return; int n = ny * W + nx; if (mark[n] == 0 && Dots[n].A >= 40) { mark[n] = id; todo.Push(n); } }
                    Try(x - 1, y); Try(x + 1, y); Try(x, y - 1); Try(x, y + 1);
                }
                if (count > most) { most = count; best = id; }
            }
            for (int i = 0; i < mark.Length; i++) if (mark[i] != best) Dots[i] = Color.Transparent;
            return this;
        }

        public void Cut(string name, float jointX, float jointY, float sx, float sy)
        {
            using (var b = new Bitmap(W + 8, H + 8, PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) b.SetPixel(x + 4, y + 4, Dots[y * W + x]);
                ArtGen.Cut(b, name, 3, 3, W + 4, H + 4, jointX - X0 + 4, jointY - Y0 + 4, sx, sy);
            }
        }
    }

    static bool HairInk(Color c) => c.A > 60 && Math.Max(c.R, Math.Max(c.G, c.B)) < 118 && c.B - c.R < 13 && c.R - c.B < 22;

    /// <summary>Front and back of the wanderer come from the approved three-view picture, his side from the loose parts painted after it.</summary>
    static void Wanderer(string folder)
    {
        Fit(folder, "01-Head", "p_head_side", 73, 126, 219, 323, 142, 160, 0.137f, 0.137f);
        Fit(folder, "02-Hair-Front", "hair_p_side", 314, 122, 470, 303, 397, 166, 0.147f, 0.147f, dark: 0.56f, grey: 0.6f);
        Fit(folder, "03-Hair-Back", "hair_p_long_side", 547, 14, 685, 486, 622, 86, 0.125f, 0.125f, dark: 0.56f, grey: 0.6f);
        Fit(folder, "04-Torso", "p_torso_side", 845, 81, 991, 473, 916, 345, 0.145f, 0.158f);
        Fit(folder, "07-Arm", "p_arm", 1113, 60, 1228, 449, 1172, 74, 0.1f, 0.107f);
        Fit(folder, "08-Hand", "p_hand", 1369, 206, 1435, 303, 1402, 240, 0.1f, 0.1f);
        Fit(folder, "05-Robe-Front", "p_skirt_side", 37, 524, 226, 986, 160, 535, 0.15f, 0.105f);
        Fit(folder, "06-Robe-Back", "p_skirt_far", 295, 521, 515, 982, 419, 535, 0.15f, 0.105f);
        Fit(folder, "09-Leg", "p_leg", 598, 505, 735, 992, 664, 540, 0.112f, 0.118f);
        Fit(folder, "10-Shoe", "p_boot_side", 836, 743, 1010, 824, 876, 778, 0.1f, 0.1f, dark: 0.62f, grey: 0.7f);
        Fit(folder, "11-Sword", "p_sword", 1148, 513, 1201, 990, 1175, 578, 0.138f, 0.138f, true);
        Fit(folder, "12-Scabbard", "p_scabbard", 1373, 560, 1409, 970, 1391, 590, 0.12f, 0.12f);
        using (var b = new Bitmap(System.IO.Path.Combine(folder, "lang-khach.png")))
        {
            // ---- back ----
            new Canvas2(b, 1150, 150, 1330, 402)
                .Heal((x, y, c) => y >= 344 && x > 1196 && x < 1284)
                .Weave(1184, 1296, 160, 343)
                .Keep("M 1212 158 L 1260 158 L 1290 166 L 1318 176 L 1326 184 L 1318 230 L 1314 290 L 1312 330 L 1304 344 L 1306 401 L 1170 401 L 1173 344 L 1164 330 L 1162 290 L 1156 230 L 1150 184 L 1158 176 L 1186 166 Z")
                .Cut("p_torso_back", 1238, 387, 0.137f, 0.165f);
            new Canvas2(b, 1100, 944, 1192, 1014).Cut("p_boot_back", 1148, 969, 0.118f, 0.118f);
        }
        // Sizes in figure pixels, joints as a share of the picture.
        Set(folder, "Front-01-Head-Open", "p_head_front", 15.5f, 25.6f, 0.5f, 0.117f);
        Set(folder, "Front-02-Head-Closed", "p_head_front_shut", 15.5f, 25.6f, 0.5f, 0.117f);
        Set(folder, "Front-03-Hair-Front", "hair_p_front", 22.5f, 39.2f, 0.5f, 0.094f, 0.74f, 0.6f);
        Set(folder, "Front-04-Hair-Back", "hair_p_cap", 26.1f, 70.5f, 0.459f, 0.11f, 0.74f, 0.6f);
        Set(folder, "Front-04-Hair-Back", "hair_p_long", 26.1f, 70.5f, 0.459f, 0.08f, 0.74f, 0.6f);
        Set(folder, "Front-05-Torso", "p_torso_front", 26.4f, 73.2f, 0.495f, 0.561f);
        Set(folder, "Front-06-Arm", "p_arm_front", 11.5f, 41.6f, 0.495f, 0.036f);
        Set(folder, "Front-08-Robe-Front", "p_skirt_front", 38.4f, 46, 0.51f, -0.018f);
        Set(folder, "Front-09-Robe-Back", "p_skirt_back", 36.9f, 45.3f, 0.516f, -0.019f);
        Set(folder, "Front-10-Leg", "p_leg_front", 15.3f, 57.5f, 0.52f, 0.072f);
        Set(folder, "Front-11-Shoe", "p_boot_front", 8, 9, 0.5f, 0.49f);
    }

    /// <summary>Blue cloth or its pale worn hem, as opposed to the dark trousers behind it.</summary>
    static bool Cloth(Bitmap b, int x, int y)
    {
        int red = 0, blue = 0, n = 0;
        for (int j = -3; j <= 3; j++)
            for (int i = -3; i <= 3; i++)
            {
                Color c = b.GetPixel(Math.Min(b.Width - 1, x + i), Math.Min(b.Height - 1, y + j));
                if (c.A < 60) continue;
                red += c.R; blue += c.B; n++;
            }
        return n > 0 && (blue - red > 4 * n || red > 84 * n);
    }
}
