using System;
using System.Collections.Generic;
using VanDao;

/// <summary>The nine floors. Each covers x -6..24 and y -4..14 round the 18 x 10 yard; nobody walks past 8.6, where the far side begins.</summary>
static partial class ArtGen
{
    const int GW = 30 * Ppu, GH = 18 * Ppu;
    static readonly int Shore = Gy(8.6f);
    static int Gx(float x) => (int)((x + 6) * Ppu);
    static int Gy(float y) => (int)((14 - y) * Ppu);

    /// <summary>Smooth random hills between 0 and 1, the same for the same seed.</summary>
    static float Noise(float x, float y, int seed)
    {
        float H(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263 + seed * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 65535) / 65535f; }
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        float u = x - ix, v = y - iy; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
        float a0 = H(ix, iy) + (H(ix + 1, iy) - H(ix, iy)) * u, b0 = H(ix, iy + 1) + (H(ix + 1, iy + 1) - H(ix, iy + 1)) * u;
        return a0 + (b0 - a0) * v;
    }
    static float Hills(float x, float y, int seed) => Noise(x, y, seed) * 0.6f + Noise(x * 2.3f, y * 2.3f, seed + 7) * 0.28f + Noise(x * 5, y * 5, seed + 13) * 0.12f;

    static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    static uint Pick(uint[] steps, float t, int x, int y) // t runs over the steps; between two of them the pixels alternate
    {
        float f = Math.Max(0, Math.Min(steps.Length - 1.001f, t * (steps.Length - 1)));
        int i = (int)f;
        float part = (f - i - 0.32f) / 0.36f; // mostly flat, a narrow band of dither
        return steps[part > (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16 ? i + 1 : i];
    }
    static uint[] Steps(params int[] rgb) { var s = new uint[rgb.Length]; for (int i = 0; i < s.Length; i++) s[i] = Ink.Rgb(rgb[i]); return s; }

    static void Earth(PixelCanvas c, uint[] steps, int seed, float wide = 60, float high = 26, int from = 0)
    {
        for (int y = from; y < c.H; y++) for (int x = 0; x < c.W; x++) c.Put(x, y, Pick(steps, (Hills(x / wide, y / high, seed) - 0.25f) * 1.9f, x, y));
    }

    static void Water(PixelCanvas c, uint[] steps, int to, Random r, uint glint, bool even = false)
    {
        for (int y = 0; y < to; y++) for (int x = 0; x < c.W; x++) c.Put(x, y, Pick(steps, (even ? 0.45f : y / (float)to * 0.85f) + (Hills(x / 46f, y / 7f, 3) - 0.5f) * 0.42f, x, y));
        for (int i = 0; i < to * c.W / 620; i++)
        {
            int y = r.Next(2, to - 3), x = r.Next(c.W), l = 3 + r.Next(6 + y * 12 / to);
            uint lite = Ink.Mix(c.At(x, y), glint, 0.3f + 0.3f * (float)r.NextDouble());
            for (int k = 0; k < l; k++) if (x + k < c.W) { c.Put(x + k, y - (k > l / 4 && k < l * 3 / 4 ? 1 : 0), lite); if (k > 1 && k < l - 1) c.Put(x + k, y + 1, Ink.Mix(c.At(x + k, y + 1), 0xFF0E1A34, 0.28f)); }
        }
    }

    /// <summary>Worn slabs in rows. Returns nothing; colours come from a ramp, the odd stone from its neighbours.</summary>
    static void Slabs(PixelCanvas c, Ramp r0, Random r, int top, int bottom, int left, int right, int row, int shortest, int longest, float moss)
    {
        for (int y = top, n = 0; y < bottom; y += row, n++)
            for (int x = left - r.Next(shortest); x < right;)
            {
                int l = shortest + r.Next(longest - shortest);
                float hue = (float)r.NextDouble();
                uint face = Ink.Mix(r0.Base, hue < 0.5f ? r0.Dark : r0.Lite, 0.32f * Math.Abs(hue - 0.5f) * 2);
                for (int py = y; py < Math.Min(bottom, y + row); py++)
                    for (int px = Math.Max(left, x); px < Math.Min(right, x + l); px++)
                    {
                        int ex = px - x, ey = py - y;
                        bool corner = (ex == 0 || ex == l - 2) && (ey == 0 || ey == row - 2);
                        uint k = ex == l - 1 || ey == row - 1 || corner ? r0.Line : ey == 0 || ex == 0 ? Ink.Mix(face, r0.Shine, 0.32f) : ex == l - 2 || ey == row - 2 ? Ink.Mix(face, r0.Dark, 0.7f) : face;
                        if (k == face && Noise(px / 3f, py / 2f, 91) > 0.83f) k = Ink.Mix(face, r0.Dark, 0.4f);
                        c.Put(px, py, k);
                    }
                if (r.Next(5) == 0) { int cx = x + l / 3, cy = y + 1; for (int k = 0; k < row - 3; k++) { if (cx > left && cx < right) c.Put(cx, Math.Min(bottom - 1, cy + k), Ink.Mix(face, r0.Line, 0.65f)); cx += r.Next(3) - 1 + (k % 3 == 0 ? 1 : 0); } }
                if (r.NextDouble() < moss) Moss(c, r, x + r.Next(l), y + row - 2, 6 + r.Next(9), left, right, bottom);
                x += l;
            }
    }

    static readonly uint[] Mosses = Steps(0x3E5E44, 0x567A4A, 0x769A56);
    static void Moss(PixelCanvas c, Random r, int x, int y, int n, int left, int right, int bottom)
    {
        for (int i = 0; i < n * 2; i++) { int px = x + r.Next(-n / 2, n / 2 + 1), py = y + r.Next(-2, 3); if (px >= left && px < right && py < bottom) c.Put(px, py, Mosses[r.Next(3)]); }
    }

    static void Puddle(PixelCanvas c, int x, int y, int rx, int ry, uint deep, uint sky)
    {
        c.Oval(x, y, rx, ry).Fill((px, py, old) => Ink.Mix(old, deep, 0.72f));
        c.Oval(x - rx * 0.1f, y + ry * 0.2f, rx * 0.72f, ry * 0.6f).Fill((px, py, old) => Ink.Mix(old, sky, 0.34f));
        for (int k = -rx / 3; k < rx / 4; k++) c.Put(x + k, y - ry / 3, Ink.Mix(sky, 0xFFFFFFFF, 0.35f));
    }

    static void Tuft(PixelCanvas c, int x, int y, Ramp g, int tall, Random r)
    {
        for (int i = -2; i <= 2; i++) { int t = tall - Math.Abs(i) + r.Next(2); for (int k = 0; k < t; k++) c.Put(x + i + (k > t / 2 ? Math.Sign(i) : 0), y - k, k == t - 1 ? g.Lite : k < 1 ? g.Dark : g.Base); }
    }

    static void Flower(PixelCanvas c, int x, int y, uint petal)
    {
        c.Put(x, y + 2, Ink.Rgb(0x4E7A44)); c.Put(x, y + 1, Ink.Rgb(0x4E7A44));
        c.Put(x - 1, y, petal); c.Put(x + 1, y, petal); c.Put(x, y - 1, petal); c.Put(x, y + 1, petal); c.Put(x, y, 0xFFF6E29A);
    }

    static void Pebble(PixelCanvas c, int x, int y, int s, Ramp r)
    {
        c.Oval(x + 0.5f, y + 1.5f, s + 1, s * 0.6f + 1).Fill((px, py, old) => Ink.Mix(old, 0xFF14122A, 0.45f));
        c.Oval(x, y, s, Math.Max(1, s * 0.62f)).Shade(r, 0.8f);
    }

    /// <summary>Goods left lying outside the yard, each a few pixels of the same shapes the props use.</summary>
    static void Goods(PixelCanvas c, Random r, int kind, int x, int y)
    {
        Ramp wood = Ramp.Of(0x9A7048), iron = Ramp.Of(0x5A6078), rope = Ramp.Of(0xCBB07A), cloth = Ramp.Of(new[] { 0x9A4A44, 0x4A7480, 0x6E7A4A }[r.Next(3)]);
        var p = new PixelCanvas(64, 56, 1, 32, 46);
        switch (kind)
        {
            case 0: // crate
                p.Box(-12, -20, 24, 21).Shade(wood, 0.1f, true, 0.1f, 0.8f); p.Box(-12, -25, 24, 6).Shade(Ramp.Of(0xB98A5A), 0, true, 0.1f, 0.9f);
                p.Stroke(2, 2, -10, -17, 10, -2).Fill(wood.Dark); p.Stroke(2, 2, 10, -17, -10, -2).Fill(wood.Lite); break;
            case 1: // barrel
                p.Blob(-9, -24, 9, -24, 13, -10, 9, 2, -9, 2, -13, -10).Shade(wood, 0.1f, true); p.Oval(0, -21, 8, 3).Fill(wood.Line); p.Oval(0, -21, 6.5f, 2).Fill(0x3A5870);
                p.Box(-11, -15, 22, 2).Within().Shade(iron, 0); p.Box(-11, -5, 22, 2).Within().Shade(iron, 0); break;
            case 2: // coil of rope
                p.Oval(0, -3, 12, 6).Shade(rope, 0.6f, true); p.Oval(0, -6, 11, 5).Shade(rope, 0.6f, true); p.Oval(0, -7, 5, 2).Fill(rope.Line); break;
            case 3: // jars
                foreach (int m in new[] { 0, 1, 2 }) { p.Blob(-14 + m * 11, -14 + m % 2 * 3, -6 + m * 11, -14 + m % 2 * 3, -4 + m * 11, -4, -7 + m * 11, 2, -13 + m * 11, 2, -16 + m * 11, -4).Shade(Ramp.Of(m == 1 ? 0x6A8088 : 0x9A6248), 0.4f, true, 0.3f, 0.6f, true); p.Box(-12.5f + m * 11, -13 + m % 2 * 3, 5, 3).Shade(cloth, 0); } break;
            case 4: // sacks
                p.Blob(-16, 2, -17, -12, -6, -15, 2, -9, 2, 2).Shade(rope, 0.6f, true); p.Blob(-2, 2, -2, -11, 9, -14, 16, -8, 15, 2).Shade(Ramp.Of(0xB89A6C), 0.6f, true); p.Blob(-9, -11, -8, -22, 5, -23, 10, -13).Shade(rope, 0.6f, true); break;
            case 5: // fish drying
                foreach (int m in new[] { -20, 20 }) p.Stroke(3, 3, m, 2, m, -36).Shade(wood, 0);
                p.Stroke(2, 2, -23, -35, 23, -35).Shade(wood, 0);
                for (int i = 0; i < 6; i++) { p.Oval(-15 + i * 6, -25, 2.2f, 6).Shade(Ramp.Of(0x8FA6B4), 0.4f); p.Poly(-17 + i * 6, -17, -13 + i * 6, -17, -15 + i * 6, -21).Fill(0x5E7688); }
                break;
            case 6: // cart
                p.Box(-20, -20, 38, 10).Shade(wood, 0.2f, true, 0.1f, 0.85f); p.Stroke(3, 2, 18, -14, 30, -6).Shade(wood, 0);
                p.Oval(-6, -6, 9, 9).Shade(wood, 0.6f, true); p.Oval(-6, -6, 5.5f, 5.5f).Fill(wood.Line); for (int i = 0; i < 4; i++) { float a = i * 0.785f; p.Stroke(1.6f, 1.6f, -6 - 6 * (float)Math.Cos(a), -6 - 6 * (float)Math.Sin(a), -6 + 6 * (float)Math.Cos(a), -6 + 6 * (float)Math.Sin(a)).Fill(wood.Base); }
                p.Blob(-18, -20, -12, -30, 0, -26, 8, -31, 16, -20).Shade(cloth, 0.5f, true); break;
            default: // stone lantern
                p.Box(-8, -3, 16, 5).Shade(iron, 0, true); p.Box(-3, -16, 6, 14).Shade(iron, 0, true); p.Box(-7, -26, 14, 10).Shade(iron, 0, true); p.Box(-3, -24, 6, 6).Fill(0xF6C46A); p.Poly(-13, -25, 13, -25, 5, -33, -5, -33).Shade(iron, 0.2f, true); p.Oval(0, -34, 2.5f, 2.5f).Shade(iron, 0.8f); break;
        }
        p.Outline();
        c.Oval(x, y + 2, kind == 5 ? 24 : 16, 4).Fill((px, py, old) => Ink.Mix(old, 0xFF14122A, 0.42f));
        Lay(c, p, x - 32, y - 46, r.Next(2) == 0);
    }

    static void Floor(string name, PixelCanvas c) => Save(name, c, 6 * Ppu, 14 * Ppu, "ground");

    static readonly uint[] DayWater = Steps(0x2A4468, 0x31547C, 0x3A6A8E, 0x46829C, 0x5A9EAA), NightWater = Steps(0x1E2E52, 0x25406A, 0x2D5279, 0x386687);

    static void Yard(bool temple)
    {
        var c = new PixelCanvas(GW, GH);
        var r = new Random(temple ? 31 : 11);
        int x0 = Gx(0), x1 = Gx(18), y1 = Gy(0);
        Ramp outside = Ramp.Of(temple ? 0x7A6862 : 0x656C80), inside = Ramp.Of(temple ? 0xA28C82 : 0x8D96A4), kerb = Ramp.Of(temple ? 0xBBA48E : 0xA9B0B6);
        Water(c, DayWater, Shore, r, 0xFFBCE6E2);
        Slabs(c, outside, r, Shore, GH, 0, GW, 22, 24, 52, 0.30f);
        Slabs(c, inside, r, Shore, y1, x0, x1, 26, 34, 66, 0.10f);
        // a worn path and a pattern somebody laid long ago
        if (temple) Ring(c, Gx(9), Gy(4.2f), 128, 66, 0xFF6E4A4A, 0xFFD8BE96);
        else for (int x = x0; x < x1; x++) for (int y = Shore + 14; y < y1; y++) { float d = Math.Abs(y - Gy(4.2f) - 16 * (float)Math.Sin(x / 90f)); if (d < 30 && Noise(x / 5f, y / 3f, 5) > 0.45f + d / 60) c.Put(x, y, Ink.Mix(c.At(x, y), inside.Shine, 0.14f)); }
        for (int i = 0; i < 13; i++) Puddle(c, r.Next(x0 + 30, x1 - 30), r.Next(Shore + 30, y1 - 20), 12 + r.Next(16), 4 + r.Next(4), 0xFF46607E, 0xFFA8CCDA);
        // kerb
        void Stone(int x, int y, int w, int h) { for (int py = y; py < y + h + 2; py++) for (int px = x; px < x + w; px++) c.Put(px, py, py >= y + h ? 0xFF2A2A40 : px == x || px == x + w - 1 || py == y + h - 1 ? kerb.Line : py < y + 3 ? kerb.Shine : py < y + h - 3 ? kerb.Base : kerb.Dark); }
        foreach (int kx in new[] { x0 - 13, x1 }) for (int y = Shore + 8; y < y1;) { int l = Math.Min(y1 - y, 26 + r.Next(18)); Stone(kx, y, 13, l); y += l; }
        for (int x = x0 - 13; x < x1 + 13;) { int l = Math.Min(x1 + 13 - x, 36 + r.Next(28)); Stone(x, y1, l, 13); x += l; }
        // quay
        for (int y = 0; y < 14; y++) for (int x = 0; x < GW; x++) c.Put(x, Shore - 14 + y, Ink.Mix(c.At(x, Shore - 14 + y), 0xFF101A34, y / 22f));
        Ramp plank = Ramp.Of(temple ? 0x8A5A44 : 0x96704E);
        for (int x = 0; x < GW;)
        {
            int l = 18 + r.Next(16); Ramp k = r.Next(3) == 0 ? plank.Darker(0.14f) : plank;
            for (int px = x; px < Math.Min(GW, x + l); px++) for (int y = -5; y < 13; y++) c.Put(px, Shore + y, px == x + l - 1 || y == 12 ? k.Line : y == -5 ? k.Shine : y > 8 ? k.Dark : (y * 3 + px / 7) % 7 == 0 ? Ink.Mix(k.Base, k.Dark, 0.5f) : px == x ? k.Lite : k.Base);
            c.Put(x + 3, Shore + 2, plank.Line); c.Put(x + l - 4, Shore + 2, plank.Line);
            if (r.Next(4) == 0) for (int k2 = 0; k2 < 12; k2++) for (int w = 0; w < 4; w++) if (x + w < GW) c.Put(x + w, Shore - 5 - k2, w == 3 || k2 > 9 ? plank.Line : w == 0 ? plank.Lite : plank.Dark); // mooring stump
            x += l;
        }
        if (temple)
        {
            // shelf after shelf of small lamps, a few of them out
            Ramp shelf = Ramp.Of(0x5E3A3A);
            for (float wy = -3.6f; wy < 7.9f; wy += 0.62f)
            {
                bool below = wy < -0.9f;
                int y = Gy(wy);
                for (int x = 0; x < GW; x++) { if (!below && x > Gx(-0.85f) && x < Gx(18.85f)) continue; c.Put(x, y + 1, shelf.Lite); c.Put(x, y + 2, shelf.Base); c.Put(x, y + 3, shelf.Dark); c.Put(x, y + 4, shelf.Line); }
                for (int x = 5; x < GW; x += 13)
                {
                    if (!below && x > Gx(-1) && x < Gx(18.95f) || r.Next(9) == 0) continue;
                    bool lit = r.Next(7) != 0;
                    if (lit) c.Oval(x + 2, y - 4, 7, 6).Fill((px, py, old) => Ink.Mix(old, 0xFFFFB45A, 0.2f));
                    for (int k = 0; k < 5; k++) { c.Put(x + k, y - 1, 0xFFB5764A); if (k > 0 && k < 4) c.Put(x + k, y, 0xFF7A4638); }
                    if (lit) { c.Put(x + 2, y - 2, 0xFFFFE9A8); c.Put(x + 2, y - 3, 0xFFFFE9A8); c.Put(x + 2, y - 4, 0xFFFFB652); c.Put(x + 1, y - 2, 0xFFFFB652); c.Put(x + 3, y - 2, 0xFFFFB652); }
                }
            }
            foreach (float x in new[] { -4.4f, -1.9f, 19.9f, 22.4f }) Goods(c, r, 7, Gx(x), Gy(-1.2f) + 12);
        }
        else
        {
            // what a working landing leaves about, always outside the kerb
            int[] kinds = { 0, 1, 2, 3, 4, 5, 6, 1, 0, 3, 5, 2, 4, 0 };
            float[] at = { -4.8f, 6.9f, -2.2f, 7.1f, -5.0f, 4.6f, -1.7f, 3.0f, -4.4f, 1.6f, -2.6f, -0.6f, 19.6f, 6.6f, 21.8f, 7.0f, 23.0f, 4.4f, 20.2f, 3.4f, 22.2f, 1.4f, 19.7f, 0.2f, 3.6f, -2.6f, 14.8f, -2.4f };
            for (int i = 0; i < kinds.Length; i++) Goods(c, r, kinds[i], Gx(at[i * 2]), Gy(at[i * 2 + 1]));
            for (int i = 0; i < 40; i++) { int x = r.Next(4, GW - 4), y = r.Next(Shore + 24, GH - 4); if (x > x0 - 16 && x < x1 + 16 && y < y1 + 16) continue; Tuft(c, x, y, Ramp.Of(0x5E8A58), 4 + r.Next(3), r); if (i % 4 == 0) Flower(c, x + 4, y - 3, 0xFFE8B0C0); }
        }
        Floor(temple ? "ground_temple" : "ground", c);
    }

    static void Ring(PixelCanvas c, int x, int y, int rx, int ry, uint dark, uint lite)
    {
        foreach (float k in new[] { 1f, 0.8f, 0.42f })
            for (int i = 0; i < 1400; i++)
            {
                double a = i * Math.PI / 700;
                int px = x + (int)(Math.Cos(a) * rx * k), py = y + (int)(Math.Sin(a) * ry * k);
                if (Noise(px / 4f, py / 4f, 77) < 0.22f) continue; // worn away
                c.Put(px, py + 1, Ink.Mix(c.At(px, py + 1), dark, 0.6f)); c.Put(px, py, Ink.Mix(c.At(px, py), lite, 0.6f));
            }
        for (int i = 0; i < 24; i++)
        {
            double a = i * Math.PI / 12;
            for (int k = 0; k < 9; k++) { int px = x + (int)(Math.Cos(a) * rx * (0.84 + k * 0.014)), py = y + (int)(Math.Sin(a) * ry * (0.84 + k * 0.014)); c.Put(px, py, Ink.Mix(c.At(px, py), i % 3 == 0 ? lite : dark, 0.5f)); }
        }
    }

    static void Reeds()
    {
        var c = new PixelCanvas(GW, GH);
        var r = new Random(23);
        Earth(c, Steps(0x4C5150, 0x5A6259, 0x6A7462, 0x7D8769), 23, 70, 24);
        Water(c, DayWater, Shore, r, 0xFFBCE6E2);
        for (int x = 0; x < GW; x++) // a soft bank with a line of foam
        {
            int y = Shore + (int)(6 * (Noise(x / 24f, 0, 8) - 0.5f) * 2);
            for (int k = Shore - 8; k < y; k++) c.Put(x, k, DayWater[4]);
            c.Put(x, y, 0xFFCFE4DE); c.Put(x, y + 1, 0xFF3E4A4C); if (Noise(x / 7f, 3, 8) > 0.5f) c.Put(x, y - 3, 0xFFA6CFD0);
            for (int k = 2; k < 9; k++) c.Put(x, y + k, Ink.Mix(c.At(x, y + k), 0xFF38424A, 0.5f - k * 0.05f));
        }
        for (int i = 0; i < 46; i++)
        {
            int x = r.Next(GW), y = r.Next(Shore + 24, GH), w = 14 + r.Next(34);
            Puddle(c, x, y, w, 4 + w / 6, 0xFF3C5A70, 0xFF9CC4CE);
            if (i % 3 == 0) for (int k = 0; k < 3; k++) { int lx = x - w / 2 + r.Next(w), ly = y + r.Next(-2, 3); c.Oval(lx, ly, 4, 2).Shade(Ramp.Of(0x6A9A58), 0.5f); c.Put(lx + 1, ly - 1, 0xFF2E4A40); if (k == 0 && i % 6 == 0) { c.Oval(lx, ly - 3, 2, 2).Fill(0xE8A6C0); c.Put(lx, ly - 4, 0xFFFFE6F0); } }
        }
        Ramp straw = Ramp.Of(0xA8A86E), green = Ramp.Of(0x6E8E58);
        for (int i = 0; i < 620; i++) Tuft(c, r.Next(3, GW - 3), r.Next(Shore + 16, GH), i % 3 == 0 ? straw : green, 3 + r.Next(5), r);
        for (int i = 0; i < 90; i++) Pebble(c, r.Next(GW), r.Next(Shore + 16, GH), 1 + r.Next(3), Ramp.Of(0x8A8E90));
        for (int i = 0; i < 26; i++) { int x = r.Next(GW), y = r.Next(Shore + 20, GH - 10); for (int k = 0; k < 4; k++) { c.Put(x + k * 7, y + k % 2 * 4, 0xFF3E4644); c.Put(x + k * 7 + 1, y + k % 2 * 4, 0xFF3E4644); c.Put(x + k * 7, y + 1 + k % 2 * 4, 0xFF4A524E); } } // a wader's tracks
        Floor("ground_reeds", c);
    }

    static void River()
    {
        var c = new PixelCanvas(GW, GH);
        var r = new Random(47);
        Water(c, NightWater, GH, r, 0xFF9CC8DC, true);
        PixelCanvas Hull(float grow) => c.Blob(Gx(2.2f - grow), Gy(5.1f), Gx(3.6f), Gy(6.4f + grow), Gx(9), Gy(6.62f + grow), Gx(14.2f), Gy(6.4f + grow), Gx(15.9f + grow), Gy(5.2f), Gx(14.4f), Gy(3.7f - grow), Gx(9), Gy(3.42f - grow), Gx(3.6f), Gy(3.7f - grow));
        Hull(0.5f).Fill((x, y, old) => Ink.Mix(old, 0xFF0A1028, (x + y & 1) == 0 ? 0.55f : 0.3f));
        Hull(0.26f).Fill((x, y, old) => Ink.Mix(old, 0xFF0A1028, 0.6f));
        Ramp rim = Ramp.Of(0x6E4638), deck = Ramp.Of(0xA57A54);
        Hull(0.14f).Fill(rim.Line); Hull(0.08f).Fill(rim.Lite); Hull(0.0f).Fill(rim.Dark);
        int row = 15;
        Hull(-0.1f).Fill((x, y, old) =>
        {
            int n = y / row, off = n * 67 % 90, len = 70 + n * 31 % 40, px = (x + off) % len, ey = y % row;
            float hue = Noise(n * 3.1f, (x + off) / len * 5.3f, 6);
            uint face = Ink.Mix(deck.Base, hue < 0.5f ? deck.Dark : deck.Lite, Math.Abs(hue - 0.5f) * 0.9f);
            if (ey == row - 1 || px == 0) return deck.Line;
            if (ey == 0) return Ink.Mix(face, deck.Shine, 0.4f);
            if ((px == 3 || px == len - 3) && (ey == 3 || ey == row - 5)) return deck.Line;
            bool dry = Math.Abs(x - Gx(6.4f)) < 32 + Noise(x / 6f, y / 6f, 2) * 6 && Math.Abs(y - Gy(4.8f)) < 19 + Noise(y / 6f, x / 6f, 2) * 5; // wet everywhere but one place
            if (Noise(x / 17f, y / 3f, 12) > 0.68f) face = Ink.Mix(face, deck.Dark, 0.55f);
            return dry ? Ink.Mix(face, deck.Shine, 0.18f) : Noise(x / 20f, y / 8f, 19) > 0.62f ? Ink.Mix(face, 0xFF4A6E94, 0.36f) : Ink.Mix(face, 0xFF2A3A5C, 0.14f);
        });
        foreach (float x in new[] { 4.4f, 7.4f, 10.4f, 13.4f }) foreach (float y in new[] { 3.45f, 6.2f }) { c.Box(Gx(x), Gy(y) - 12, 5, 14).Shade(rim, 0, true); }
        c.Stroke(5, 4, Gx(12.2f), Gy(5.9f), Gx(14.3f), Gy(6.0f)).Shade(Ramp.Of(0xB08A5C), 0.4f); // the spare oar
        c.Oval(Gx(4.9f), Gy(5.9f), 13, 6).Shade(Ramp.Of(0xCBB07A), 0.6f, true); c.Oval(Gx(4.9f), Gy(5.95f), 6, 2.4f).Fill(0x5A4430);
        foreach (float x in new[] { 9.55f, 9.85f }) c.Box(Gx(x), Gy(3.95f), 3, 11).Fill(0xE6E2D0); // two painted marks on the side nearest to us
        int bx = Gx(7.8f), by = Gy(6.0f);
        c.Oval(bx, by + 5, 15, 5).Fill(0x2A2030); c.Blob(bx - 13, by + 5, bx - 14, by - 6, bx - 4, by - 9, bx + 4, by - 9, bx + 14, by - 6, bx + 13, by + 5).Shade(Ramp.Of(0xB08C74), 0.6f, true); c.Stroke(2, 2, bx - 4, by - 9, bx - 1, by - 15, bx + 5, by - 12).Fill(0x7A3038);
        Floor("ground_river", c);
    }

    static void Crags(PixelCanvas c, Random r, Ramp rock, uint far, bool crystals)
    {
        for (int y = 0; y < Shore + 4; y++) for (int x = 0; x < GW; x++) c.Put(x, y, Ink.Mix(far, rock.Line, 0.15f + 0.5f * y / Shore + (Bayer[(y & 3) * 4 + (x & 3)] / 16f - 0.5f) * 0.12f));
        for (int row = 0; row < 3; row++)
        {
            Ramp k = rock.Darker(0.5f - row * 0.25f);
            for (int x = -30; x < GW; x += 26 + r.Next(30))
            {
                int w = 40 + r.Next(50), top = Shore - 150 + row * 36 - r.Next(60), b = Shore - 16 + row * 9 + r.Next(8);
                c.Poly(x, b, x + w * 0.06f, top + w * 0.7f, x + w * 0.3f, top + 14, x + w * 0.44f, top, x + w * 0.62f, top + 10, x + w * 0.9f, top + w * 0.8f, x + w, b).Shade(k, 0.35f, true, 0.3f, 0.52f);
                for (int i = 0; i < 5; i++) { int cx = x + w / 4 + r.Next(w / 2), cy = top + 30 + r.Next(Math.Max(1, b - top - 40)); for (int n = 0; n < 9; n++) { c.Put(cx, cy + n, k.Line); cx += r.Next(3) - 1; } }
                if (crystals && r.Next(4) == 0) for (int i = 0; i < 3; i++) c.Poly(x + w / 2 + i * 6 - 3, b - 4, x + w / 2 + i * 7 - 5, b - 22 - i * 5, x + w / 2 + i * 6 + 3, b - 4).Shade(Ramp.Of(0x76C8B8), 0.1f, true);
                if (!crystals && row == 2 && r.Next(3) == 0) { Pine(c, x + w / 2, top + 6, 18 + r.Next(12)); }
            }
        }
    }

    static void Pine(PixelCanvas c, int x, int y, int tall)
    {
        c.Box(x - 1, y - 4, 3, 7).Fill(0x4A3634);
        for (int i = 0; i < 4; i++) c.Poly(x, y - tall + i * tall / 6, x - 5 - i * 2.4f, y - tall / 2 + i * tall / 7f, x + 5 + i * 2.4f, y - tall / 2 + i * tall / 7f).Shade(Ramp.Of(0x46705E), 0.3f, true, 0.35f, 0.6f);
    }

    static void Forest()
    {
        var c = new PixelCanvas(GW, GH);
        var r = new Random(31);
        Earth(c, Steps(0x3C5140, 0x486148, 0x587650, 0x6C8A58), 31, 56, 24);
        for (int y = Shore; y < GH; y++) for (int x = 0; x < GW; x++) { float d = Math.Abs(y - Gy(4.2f) - 34 * (float)Math.Sin(x / 130f)); if (d < 26 + Noise(x / 9f, y / 9f, 4) * 12) c.Put(x, y, Pick(Steps(0x6A5644, 0x7C664C, 0x907A58), Hills(x / 30f, y / 12f, 9), x, y)); } // the trodden way
        for (int y = 0; y < Shore + 2; y++) for (int x = 0; x < GW; x++) c.Put(x, y, Pick(Steps(0x16283A, 0x1E3A44, 0x2A5050), y / (float)Shore, x, y));
        for (int row = 0; row < 3; row++)
        {
            Ramp bark = Ramp.Of(new[] { 0x2C4A50, 0x40524A, 0x6E5240 }[row]), leaf = Ramp.Of(new[] { 0x22464A, 0x2E5C4A, 0x44764A }[row]);
            for (int x = -10; x < GW; x += 24 + r.Next(26 + row * 8))
            {
                int w = 7 + row * 4 + r.Next(5), b = Shore - 26 + row * 15;
                c.Poly(x, -2, x + w, -2, x + w, b - 12, x + w + 6, b, x - 6, b, x, b - 12).Shade(bark, 0.05f, row == 2, 0.28f, 0.58f);
                if (row == 2) for (int k = 0; k < 7; k++) { int yy = r.Next(10, b - 20); c.Box(x + 2 + r.Next(w - 4), yy, 1, 5 + r.Next(8)).Fill(bark.Line); }
                if (row > 0 && r.Next(3) == 0) { Moss(c, r, x + w / 2, b - 6, 12, 0, GW, Shore); c.Oval(x + w + 1, b - 22, 4, 2).Shade(Ramp.Of(0xD08A4A), 0.5f); }
            }
            for (int x = -10; x < GW; x += 16) { float s = 13 + r.Next(12); c.Oval(x, -2 + r.Next(14) - row * 4, s * 1.4f, s).Shade(leaf, 0.7f, false, 0.3f, 0.6f); }
        }
        Ramp bush = Ramp.Of(0x4A7E48);
        for (int x = -6; x < GW; x += 13) { float s = 9 + r.Next(9), y = Shore - 2 + r.Next(6); c.Oval(x, y, s * 1.2f, s).Shade(r.Next(3) == 0 ? bush.Darker(0.2f) : bush, 0.8f, false, 0.28f, 0.6f); for (int k = 0; k < 4; k++) c.Put(x + r.Next(-6, 7), (int)y - r.Next(6), bush.Shine); if (r.Next(4) == 0) for (int k = 0; k < 3; k++) c.Put(x - 4 + k * 4, (int)y - 2 + k % 2 * 3, 0xFFE0584A); }
        Ramp grass = Ramp.Of(0x6E9A50);
        for (int i = 0; i < 820; i++) { int x = r.Next(3, GW - 3), y = r.Next(Shore + 16, GH); if (Math.Abs(y - Gy(4.2f) - 34 * Math.Sin(x / 130.0)) < 24 && i % 5 != 0) continue; Tuft(c, x, y, grass, 3 + r.Next(4), r); }
        for (int i = 0; i < 700; i++) { int x = r.Next(GW), y = r.Next(Shore + 12, GH); uint leaf = Ink.Rgb(new[] { 0xC8743C, 0xE0A04A, 0x9A4A3A, 0x8AA850 }[r.Next(4)]); c.Put(x, y, leaf); c.Put(x + 1, y, leaf); if (i % 2 == 0) c.Put(x + 1, y - 1, Ink.Mix(leaf, 0xFFFFFFFF, 0.2f)); }
        for (int i = 0; i < 70; i++) Flower(c, r.Next(5, GW - 5), r.Next(Shore + 20, GH - 6), new[] { 0xFFF2F0E0, 0xFFC8A0E0, 0xFFF0B45A }[r.Next(3)]);
        for (int i = 0; i < 34; i++) { int x = r.Next(6, GW - 6), y = r.Next(Shore + 20, GH - 4); c.Box(x, y - 3, 2, 4).Fill(0xE8DCC4); c.Oval(x + 1, y - 4, 3.6f, 2.4f).Shade(Ramp.Of(i % 2 == 0 ? 0xC84A40 : 0xB08058), 0.8f); c.Put(x, y - 5, 0xFFF8F0E0); }
        for (int i = 0; i < 24; i++) { int x = r.Next(GW), y = r.Next(Shore + 24, GH), l = 26 + r.Next(40); c.Stroke(3.6f, 1.4f, x, y, x + l * 0.4f, y - 3 + r.Next(7), x + l, y - 4 + r.Next(9)).Shade(Ramp.Of(0x6E5642), 0.5f); } // roots
        for (int i = 0; i < 60; i++) Pebble(c, r.Next(GW), r.Next(Shore + 16, GH), 1 + r.Next(4), Ramp.Of(0x8A9088));
        Floor("ground_forest", c);
    }

    static void Slope()
    {
        var c = new PixelCanvas(GW, GH);
        var r = new Random(37);
        Earth(c, Steps(0x6E6C72, 0x807C7C, 0x928C84, 0xA69E90), 37, 64, 20);
        Crags(c, r, Ramp.Of(0x8E94A6), 0xFFA8BCD0, false);
        for (int i = 0; i < 9; i++) { int x = r.Next(GW), y = 20 + r.Next(90); c.Oval(x, y, 60 + r.Next(60), 5 + r.Next(5)).Fill((px, py, old) => (px + py & 1) == 0 ? Ink.Mix(old, 0xFFE4ECF4, 0.5f) : old); }
        for (int i = 0; i < 760; i++) Pebble(c, r.Next(GW), r.Next(Shore + 12, GH), 1 + (int)(r.NextDouble() * r.NextDouble() * 9), Ramp.Of(new[] { 0x9A9AA0, 0xA89E90, 0x86889A }[r.Next(3)]));
        for (int i = 0; i < 300; i++) Tuft(c, r.Next(3, GW - 3), r.Next(Shore + 14, GH), Ramp.Of(i % 3 == 0 ? 0xB0A860 : 0x86985E), 3 + r.Next(4), r);
        for (int i = 0; i < 30; i++) Flower(c, r.Next(5, GW - 5), r.Next(Shore + 20, GH - 6), 0xFFF4F0FF);
        for (int k = 0; k < 5; k++) { int y = Shore + 60 + k * 90; for (int x = 0; x < GW; x++) { int yy = y + (int)(Noise(x / 60f, k, 3) * 40); if (Noise(x / 34f, k * 3, 6) < 0.42f) continue; c.Put(x, yy, 0xFFC2B8A6); c.Put(x, yy + 1, 0xFF6A6470); c.Put(x, yy + 2, 0xFF5A5664); c.Put(x, yy + 3, Ink.Mix(c.At(x, yy + 3), 0xFF5A5664, 0.5f)); } } // ledges
        Floor("ground_slope", c);
    }

    static void Cave()
    {
        var c = new PixelCanvas(GW, GH);
        var r = new Random(41);
        Earth(c, Steps(0x4C4660, 0x5C5470, 0x6E657E, 0x82788C), 41, 58, 22);
        Crags(c, r, Ramp.Of(0x7A6E92), 0xFF2A2440, true);
        for (int i = 0; i < 170; i++) { int x = r.Next(GW), y = r.Next(Shore + 14, GH); for (int k = 0; k < 14 + r.Next(18); k++) { c.Put(x, y, 0xFF3A3450); c.Put(x, y + 1, Ink.Mix(c.At(x, y + 1), 0xFF9A8EA8, 0.4f)); x += 1; y += r.Next(3) - 1; } }
        Ring(c, Gx(9), Gy(4.2f), 188, 109, 0xFF3A3450, 0xFF9ADCC4);
        for (int i = 0; i < 260; i++) Pebble(c, r.Next(GW), r.Next(Shore + 12, GH), 1 + r.Next(4), Ramp.Of(0x8E82A0));
        for (int i = 0; i < 44; i++) { int x = r.Next(6, GW - 6), y = r.Next(Shore + 16, GH - 4); if (Math.Abs(x - Gx(9)) < 190 && Math.Abs(y - Gy(4.2f)) < 110) continue; c.Oval(x, y - 3, 8, 7).Fill((px, py, old) => Ink.Mix(old, 0xFF6EE0C8, 0.16f)); c.Box(x, y - 3, 1, 4).Fill(0xC8F0E0); c.Oval(x + 0.5f, y - 4, 3, 2).Shade(Ramp.Of(0x5CCDB8), 0.8f); if (i % 2 == 0) c.Oval(x + 5, y - 1, 2, 1.4f).Shade(Ramp.Of(0x5CCDB8), 0.8f); }
        for (int i = 0; i < 12; i++) Puddle(c, r.Next(GW), r.Next(Shore + 30, GH), 12 + r.Next(16), 4 + r.Next(3), 0xFF2C3458, 0xFF7AA8B8);
        Floor("ground_cave", c);
    }

    static void Rift()
    {
        var c = new PixelCanvas(GW, GH);
        var r = new Random(43);
        Earth(c, Steps(0x2C2A58, 0x3A3870, 0x4A4788, 0x5E5AA0), 43, 52, 22);
        for (int y = 0; y < Shore + 2; y++) for (int x = 0; x < GW; x++) { float cloud = Hills(x / 90f, y / 40f, 15); c.Put(x, y, Pick(Steps(0x0C0C28, 0x14143C, 0x241E5C, 0x3E2E80, 0x6A48A0), y / (float)Shore * 0.35f + Math.Max(0, cloud - 0.42f) * 1.7f, x, y)); }
        for (int i = 0; i < 480; i++) { int x = r.Next(GW), y = r.Next(Shore - 20); uint s = new[] { 0xFFFFFFFF, 0xFFB8C8FF, 0xFFFFD8B0 }[r.Next(3)]; c.Put(x, y, Ink.Mix(c.At(x, y), s, 0.4f + 0.6f * (float)r.NextDouble())); if (i % 24 == 0) for (int k = 1; k < 4; k++) foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) c.Put(x + dx * k, y + dy * k, Ink.Mix(c.At(x + dx * k, y + dy * k), s, 0.7f - k * 0.18f)); }
        for (int i = 0; i < 9; i++) // islands that came loose
        {
            int x = 40 + i * 140 + r.Next(-20, 20), y = 50 + r.Next(90), w = 16 + r.Next(26);
            c.Poly(x - w, y, x + w, y, x + w * 0.5f, y + w * 0.5f, x, y + w * 1.1f, x - w * 0.6f, y + w * 0.5f).Shade(Ramp.Of(0x5A569A), 0.4f, true);
            c.Box(x - w, y - 2, w * 2, 3).Shade(Ramp.Of(0x8E8AD0), 0); if (i % 2 == 0) c.Poly(x - 4, y - 2, x - 1, y - 16, x + 3, y - 2).Shade(Ramp.Of(0xB8C4FF), 0.1f, true);
        }
        for (int x = -10; x < GW; x += 20 + r.Next(12)) c.Poly(x, Shore + 10, x + 4, Shore - 6 - r.Next(12), x + 24, Shore - 4 - r.Next(14), x + 32, Shore + 10).Shade(Ramp.Of(0x625EA8), 0.4f, true);
        for (int i = 0; i < 64; i++) // cracks with light in them
        {
            int x = r.Next(GW), y = r.Next(Shore + 16, GH), d = r.Next(2) * 2 - 1;
            for (int k = 0; k < 16 + r.Next(26); k++) { c.Put(x - 1, y, 0xFF24204C); c.Put(x + 1, y, 0xFF24204C); c.Put(x, y, k % 7 < 5 ? 0xFFC6D4FF : 0xFF7E90E8); y += 1; if (r.Next(3) > 0) x += d; if (r.Next(9) == 0) d = -d; }
        }
        for (int i = 0; i < 200; i++) Pebble(c, r.Next(GW), r.Next(Shore + 14, GH), 1 + r.Next(3), Ramp.Of(0x7A76C0));
        for (int i = 0; i < 40; i++) { int x = r.Next(6, GW - 6), y = r.Next(Shore + 20, GH - 4); c.Poly(x - 3, y, x - 1, y - 8 - r.Next(6), x + 2, y).Shade(Ramp.Of(0xA6B4FF), 0.1f); c.Poly(x + 1, y, x + 4, y - 6, x + 5, y).Shade(Ramp.Of(0x8A94E8), 0.1f); }
        Floor("ground_rift", c);
    }

    static void OldPier()
    {
        var c = new PixelCanvas(GW, GH);
        var r = new Random(47);
        Water(c, Steps(0x101830, 0x16243F, 0x1E3450, 0x28465E), Shore, r, 0xFF7CA0B8);
        for (int i = 0; i < 5; i++) { int x = (int)(GW * (0.18f + 0.16f * i)), y = 30 + i % 2 * 10; for (int k = 0; k < 60; k += 3) for (int w = -2; w <= 2; w++) if (r.Next(3) > 0) c.Put(x + w + r.Next(-1, 2), y + 6 + k, Ink.Mix(c.At(x, y + 6 + k), 0xFFFFB45A, 0.5f - k / 140f)); c.Oval(x, y, 4, 4).Fill((px, py, old) => Ink.Mix(old, 0xFFFFA050, 0.5f)); c.Oval(x, y, 1.6f, 2).Fill(0xFFE6A0); }
        for (int band = 0; band < 4; band++)
        {
            int top = band == 0 ? Shore : Gy(6.4f - (band - 1) * 1.8f), bottom = band == 3 ? GH : Gy(6.4f - band * 1.8f);
            Ramp stone = Ramp.Of(new[] { 0x5C6A80, 0x6C7788, 0x828890, 0x98968F }[band]);
            Slabs(c, stone, r, top, bottom, 0, GW, 25, 44, 88, 0.55f - band * 0.12f);
            if (band == 0) continue;
            bool middle = band == 2; // the step where he speaks
            for (int x = 0; x < GW; x++)
            {
                for (int y = -9; y < 0; y++) c.Put(x, top + y, y == -9 ? middle ? 0xFFE4F2F4 : stone.Shine : y < -6 ? middle ? 0xFFB6CCD6 : stone.Lite : Ink.Mix(0xFF22243C, stone.Dark, 0.35f));
                for (int y = 0; y < 7; y++) if (y < 3 || (x + y & 1) == 0) c.Put(x, top + y, Ink.Mix(c.At(x, top + y), 0xFF14162C, 0.5f));
            }
        }
        for (int i = 0; i < 40; i++) Puddle(c, r.Next(GW), r.Next(Shore + 6, Gy(4.8f)), 12 + r.Next(28), 3 + r.Next(4), 0xFF34506E, 0xFF8CB4C8);
        for (int i = 0; i < 12; i++) { int x = r.Next(GW), y = r.Next(Gy(3), GH - 6); for (int k = 0; k < 11; k++) { c.Oval(x + k * 5, y + (float)Math.Sin(k * 0.7) * 4, 2.6f, 1.8f).Shade(Ramp.Of(0x5A5058), 0.6f); c.Put(x + k * 5, y + (int)(Math.Sin(k * 0.7) * 4), 0xFF2A2434); } } // broken chain
        Goods(c, r, 1, Gx(-3.6f), Gy(1.2f)); Goods(c, r, 0, Gx(20.6f), Gy(0.6f)); Goods(c, r, 2, Gx(22.4f), Gy(2)); Goods(c, r, 7, Gx(-1.6f), Gy(-2.2f)); Goods(c, r, 7, Gx(19.6f), Gy(-2.2f));
        Floor("ground_pier", c);
    }

    static void Grounds() { Yard(false); Yard(true); Reeds(); River(); Forest(); Slope(); Cave(); Rift(); OldPier(); }
}
