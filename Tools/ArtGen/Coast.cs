using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The flats at the mouth of the river: ground and water that fit together on every side, what stands in them, and the gear found there.</summary>
static partial class ArtGen
{
    const int Sheet8 = 8 * Ppu;

    /// <summary>Hills that meet themselves on the other side of the picture. n and k say how many of them fit across and down.</summary>
    static float Round(float x, float y, int n, int k, int seed)
    {
        float One(float px, float py, int a, int b, int s)
        {
            float H(int i, int j) { i = (i % a + a) % a; j = (j % b + b) % b; uint h = (uint)(i * 374761393 + j * 668265263 + s * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 65535) / 65535f; }
            float fx = px / Sheet8 * a, fy = py / Sheet8 * b; int ix = (int)Math.Floor(fx), iy = (int)Math.Floor(fy); float u = fx - ix, v = fy - iy; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            return (H(ix, iy) * (1 - u) + H(ix + 1, iy) * u) * (1 - v) + (H(ix, iy + 1) * (1 - u) + H(ix + 1, iy + 1) * u) * v;
        }
        return One(x, y, n, k, seed) * 0.58f + One(x, y, n * 2, k * 2, seed + 7) * 0.28f + One(x, y, n * 5, k * 5, seed + 13) * 0.14f;
    }

    static void CoastTiles()
    {
        uint[] sand = Steps(0xC4AC7C, 0xD6BF8E, 0xE4D0A0, 0xF0E0B6), mud = Steps(0x6E6A70, 0x7E7878, 0x908880, 0xA2988A);
        void Whole(string name, Func<int, int, uint> dot, Action<PixelCanvas, Random> more)
        {
            var c = new PixelCanvas(Sheet8, Sheet8);
            for (int y = 0; y < Sheet8; y++) for (int x = 0; x < Sheet8; x++) c.Put(x, y, dot(x, y));
            more?.Invoke(c, new Random(name.Length * 77));
            Save(name, c, 0, Sheet8, "ground");
        }
        // Wind draws long ridges in dry sand, water draws short ones in wet.
        float Ridge(int x, int y, float bend, int rows, int seed) { float v = y / (float)Sheet8 * rows + Round(x, y, 3, 3, seed) * bend; return v - (float)Math.Floor(v); }
        Whole("coast_sand", (x, y) => { float r = Ridge(x, y, 2.6f, 14, 3); return Pick(sand, 0.3f + Round(x, y, 5, 8, 5) * 0.5f + (r < 0.16f ? 0.2f : r > 0.86f ? -0.18f : 0), x, y); },
            (c, r) => { for (int i = 0; i < 26; i++) { int x = r.Next(8, Sheet8 - 8), y = r.Next(8, Sheet8 - 8); if (i % 5 == 0) Pebble(c, x, y, 1 + r.Next(2), Ramp.Of(0xB8A898)); else { c.Put(x, y, sand[0]); c.Put(x + 1, y, sand[3]); } } });
        Whole("coast_mud", (x, y) => { float r = Ridge(x, y, 5.5f, 24, 21), wet = Round(x, y, 4, 6, 24); uint k = Pick(mud, 0.05f + Round(x, y, 6, 9, 27) * 0.95f + (r < 0.2f ? 0.22f : r > 0.8f ? -0.2f : 0), x, y); return wet > 0.6f ? Ink.Mix(k, 0xFF8FB4C0, r < 0.5f ? 0.42f : 0.26f) : k; }, null);
        uint[] near = Steps(0x4E8E96, 0x5CA0A2, 0x70B4AE, 0x8CC8BA), far = Steps(0x24486E, 0x2C567E, 0x36668E, 0x44789A);
        void Glints(PixelCanvas c, Random r, int many, uint ink, uint alpha) { for (int i = 0; i < many; i++) { int x = r.Next(Sheet8), y = r.Next(3, Sheet8 - 3), l = 4 + r.Next(16); for (int k = 0; k < l; k++) { int px = (x + k) % Sheet8, py = y - (k > l / 4 && k < l * 3 / 4 ? 1 : 0); c.Put(px, py, alpha << 24 | ink & 0xFFFFFF); } } }
        Whole("coast_shallow", (x, y) => Pick(near, 0.1f + Round(x, y, 4, 16, 31) * 0.85f, x, y) & 0xFFFFFF | 0x9C000000u, (c, r) => Glints(c, r, 90, 0xFFDDF4EC, 0xC0));
        Whole("coast_deep", (x, y) => Pick(far, 0.1f + Round(x, y, 3, 14, 41) * 0.85f, x, y) & 0xFFFFFF | 0xC4000000u, (c, r) => Glints(c, r, 70, 0xFF9CC8DC, 0xD0));
        Whole("coast_foam", (x, y) => Round(x, y, 24, 40, 51) > 0.42f ? 0xF0F4FBF8u : 0x70DCEEEAu, null);

        for (int k = 0; k < 3; k++)
        {
            var c = new PixelCanvas(64, 40); var r = new Random(810 + k); // a trail of trodden shell, broken where the sea has washed it
            for (int i = 0; i < 46; i++) { double a = r.NextDouble() * 6.28; float t = (float)Math.Sqrt(r.NextDouble()); int x = 32 + (int)(Math.Cos(a) * t * 26), y = 20 + (int)(Math.Sin(a) * t * 14); uint ink = new[] { 0xFFF2EADAu, 0xFFDCCDB4u, 0xFFC8B498u, 0xFFE8D2C4u }[r.Next(4)]; c.Put(x, y, ink); if (i % 3 == 0) { c.Put(x + 1, y, ink); c.Put(x, y + 1, 0xFF8A7C70); } }
            Save("coast_path_" + k, c, 32, 20, "ground");
        }
        void Mark(string name, int w, int h, Action<PixelCanvas, Random> draw) { var c = new PixelCanvas(w, h); draw(c, new Random(name.Length * 13)); Save(name, c, w / 2, h / 2, "ground"); }
        Mark("coast_kelp", 46, 26, (c, r) => { Ramp k = Ramp.Of(0x5E6E3E); for (int i = 0; i < 6; i++) { float x = 8 + r.Next(26), y = 7 + r.Next(12); c.Stroke(3, 1.4f, x, y, x + r.Next(-5, 6), y + r.Next(-4, 5), x + r.Next(4, 13), y + r.Next(-5, 6)).Shade(i % 2 == 0 ? k : k.Darker(0.2f), 0.4f); } c.Oval(20, 13, 2, 2).Fill(k.Shine); });
        Mark("coast_shells", 34, 22, (c, r) => { for (int i = 0; i < 6; i++) { int x = 4 + r.Next(25), y = 4 + r.Next(13); uint ink = new[] { 0xFFF6EEE0u, 0xFFEBC6B4u, 0xFFD6BCA0u }[r.Next(3)]; c.Put(x, y, ink); c.Put(x + 1, y, ink); c.Put(x + 1, y - 1, 0xFFFFFFFF); c.Put(x + 2, y, 0xFFB89A88); c.Put(x, y + 1, 0xFF5C5660); c.Put(x + 1, y + 1, 0xFF5C5660); } });
        Mark("coast_holes", 30, 18, (c, r) => { for (int i = 0; i < 5; i++) { int x = 4 + r.Next(22), y = 4 + r.Next(10); c.Put(x, y, 0xFF3E3A46); c.Put(x + 1, y, 0xFF3E3A46); c.Put(x - 1, y + 1, 0xFFB0A698); c.Put(x + 2, y + 1, 0xFFB0A698); c.Put(x, y + 2, 0xFFB0A698); c.Put(x + 3, y, 0xFF8E867E); } });
        Mark("coast_rill", 74, 24, (c, r) => { for (int k = 0; k < 3; k++) for (int x = 0; x < 60; x++) { int y = 6 + k * 5 + (int)(Math.Sin(x / 9.0 + k) * 2.4), px = x + 6 + k * 3; c.Put(px, y, 0xB0A8C8CC); c.Put(px, y + 1, 0x60403C48); } });
        Mark("coast_tuft", 32, 26, (c, r) => { for (int i = 0; i < 4; i++) Tuft(c, 5 + r.Next(22), 12 + r.Next(12), Ramp.Of(i % 2 == 0 ? 0xA8A860 : 0x8A9A58), 6 + r.Next(5), r); });
        Mark("coast_pans", 9 * Ppu, 3 * Ppu, (c, r) => // the salt fields, a mirror each
        {
            Ramp bank = Ramp.Of(0xB49A74);
            for (int row = 0; row < 2; row++) for (int k = 0; k < 4; k++)
            {
                float x = 8 + k * 92 + row * 8, y = 6 + row * 60; c.Poly(x, y, x + 86, y, x + 82, y + 54, x - 4, y + 54).Shade(bank, 0.1f); int m = (k + row * 3) % 4;
                c.Poly(x + 6, y + 5, x + 80, y + 5, x + 76, y + 48, x + 3, y + 48).Fill((px, py, old) => m == 3 ? Pick(Steps(0xD8DCE0, 0xE8ECEE, 0xFAFCFC), Noise(px / 5f, py / 4f, 9), px, py) : Pick(Steps(0x8EB4CC, 0xA6C8D8, 0xC2DCE4, 0xF0DCC8), (py - y) / 60 + Noise(px / 16f, py / 5f, k) * 0.5f, px, py));
                if (m != 3) for (int i = 0; i < 9; i++) { int px = (int)x + 8 + r.Next(62), py = (int)y + 8 + r.Next(36); for (int n = 0; n < 6 + r.Next(9); n++) c.Put(px + n, py, 0xFFF4FAFA); } else c.Oval(x + 40, y + 24, 13, 8).Shade(Ramp.Of(0xF4F6F8), 0.5f);
            }
        });
        Mark("coast_ring", 44, 20, (c, r) => { for (int i = 0; i < 90; i++) { double a = i / 90.0 * 6.2832; int x = 22 + (int)Math.Round(Math.Cos(a) * 18), y = 10 + (int)Math.Round(Math.Sin(a) * 7); c.Put(x, y, 0xD0E8F6F2); if (Math.Sin(a) > 0.2) c.Put(x, y + 1, 0x60305A6A); } });
        Mark("coast_waist", 52, 40, (c, r) => { c.Oval(26, 24, 19, 14).Fill((x, y, old) => y < 14 ? old : 0xE0467E98); for (int x = 9; x < 43; x++) { int y = 13 + (int)Math.Round(Math.Sin(x / 3.0)); c.Put(x, y, 0xFFE8F6F2); c.Put(x, y + 1, 0xE08CC8CC); } });
        Mark("coast_glow", 60, 44, (c, r) => { for (int y = 0; y < 44; y++) for (int x = 0; x < 60; x++) { float d = (float)Math.Sqrt(Math.Pow((x - 30) / 28.0, 2) + Math.Pow((y - 22) / 20.0, 2)); if (d < 1 && (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16 < (1 - d) * 1.4f) c.Put(x, y, d < 0.18f ? 0xFFFFF4C8 : d < 0.45f ? 0xD0FFD47A : 0x70F0B45A); } });
    }

    static void CoastProps()
    {
        Ramp palm = Ramp.Of(0xB49A64), white = Ramp.Of(0xE8E4DC), salt = Ramp.Of(0xF2F4F6), roof = Ramp.Of(0xA8503E), bone = Ramp.Of(0xEFE6D2), needles = Ramp.Of(0x4E7A5E), slime = Ramp.Of(0x5E7A56), hull = Ramp.Of(0x7A5E52);
        void Stilts(PixelCanvas c, float l, float r, float top, float foot) { for (float x = l; x <= r + 1; x += (r - l) / 3) c.Stroke(8, 8, x, top, x, foot).Shade(OldWood, 0, true); }
        Prop("coast_hut", -160, -250, 160, 62, c =>
        {
            Stilts(c, -96, 96, 10, 52); c.Box(-108, 2, 216, 14).Shade(Wood, 0.2f, true); Walls(c, -98, 98, -84, 8, palm, 31);
            c.Box(-34, -66, 68, 72).Fill(0x2C2230); c.Box(-28, -58, 56, 40).Fill(0x5A4038); foreach (var (x, y) in new[] { (-16f, -18f), (10f, -20f), (-3f, -30f) }) c.Oval(x, y, 13, 9).Within().Shade(salt, 0.6f); // baskets of it
            foreach (int m in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { c.Stroke(2, 2, m * (52 + i * 16), -84, m * (52 + i * 16), -58).Fill(Rope.Dark); c.Poly(m * (52 + i * 16) - 8, -60, m * (52 + i * 16) + 8, -60, m * (52 + i * 16) + 5, -44, m * (52 + i * 16) - 5, -44).Shade(Straw, 0.2f, true); }
            Thatched(c, -142, 142, -80, -190, 40, 33, palm.Darker(0.1f)); c.Stroke(6, 6, -18, 14, -22, 58).Shade(Wood, 0, true); c.Stroke(6, 6, 18, 14, 22, 58).Shade(Wood, 0, true); for (int i = 0; i < 3; i++) c.Stroke(4, 4, -20, 24 + i * 12, 20, 24 + i * 12).Shade(Wood, 0);
            c.Stroke(5, 5, 122, 50, 122, -150).Shade(OldWood, 0, true); for (int i = 0; i < 7; i++) c.Stroke(2, 2, 117, 20 - i * 18, 127, 20 - i * 18).Fill(0x2A2030); c.Poly(122, -150, 156, -140, 122, -126).Shade(Scarlet, 0.1f, true); // days until the low water
        });
        Prop("coast_salt", -96, -96, 96, 44, c =>
        {
            foreach (var (x, y, w, h) in new[] { (-38f, 18f, 46f, 62f), (40f, 24f, 42f, 50f), (4f, 34f, 34f, 34f) }) { c.Blob(x - w, y, x - w * 0.5f, y - h * 0.62f, x, y - h, x + w * 0.5f, y - h * 0.62f, x + w, y, x, y + 8).Shade(salt, 0.6f, true, 0.4f, 0.7f); var q = new Random((int)x + 60); for (int i = 0; i < 14; i++) c.Dot(x - w * 0.6f + q.Next((int)(w * 1.2f)), y - q.Next((int)(h * 0.7f)), 0xFFFFFFFF); }
            c.Stroke(5, 5, 60, 34, 84, -76).Shade(Wood, 0, true); c.Stroke(7, 7, 68, -78, 98, -72).Shade(OldWood, 0.2f, true); c.Poly(-90, 14, -64, 14, -68, 36, -86, 36).Shade(Straw, 0.2f, true); c.Oval(-77, 14, 12, 5).Shade(salt, 0.5f);
        }, 80);
        Prop("coast_house", -110, -206, 110, 56, c =>
        {
            Stilts(c, -68, 68, 0, 48); c.Box(-78, -8, 156, 12).Shade(Wood, 0.2f, true); Walls(c, -70, 70, -82, -4, palm.Darker(0.12f), 37); c.Box(-18, -64, 36, 58).Shade(OldWood, 0.1f, true); c.Box(34, -56, 22, 22).Fill(0xE8B45E); c.Stroke(3, 3, 45, -56, 45, -34).Fill(OldWood.Dark);
            Thatched(c, -104, 104, -78, -160, 34, 39, palm); for (int i = 0; i < 5; i++) { c.Stroke(1.4f, 1.4f, -66 + i * 9, -78, -66 + i * 9, -66).Fill(Rope.Dark); c.Blob(-70 + i * 9, -66, -62 + i * 9, -66, -64 + i * 9, -44, -68 + i * 9, -44).Shade(Ramp.Of(0x9AA8B4), 0.5f, true); } // fish on a string
        });
        void Tower(string name, bool lit) => Prop(name, -124, -420, 124, 62, c =>
        {
            c.Blob(-108, 50, -104, 14, -60, -2, 60, -2, 104, 14, 108, 50, 0, 60).Shade(Rock, 0.4f, true); for (int i = 0; i < 6; i++) c.Stroke(2, 2, -80 + i * 32, 6 + i % 2 * 8, -70 + i * 30, 48).Within().Fill(Rock.Line);
            c.Poly(-62, 16, -42, -296, 42, -296, 62, 16).Shade(white, 0.2f, true, 0.28f, 0.6f); for (int i = 0; i < 2; i++) { float y = -78 - i * 118, w0 = 56 - i * 8; c.Poly(-w0, y, -w0 + 4, y - 44, w0 - 4, y - 44, w0, y).Within().Shade(roof, 0.2f, false, 0.28f, 0.6f); }
            var q = new Random(8); for (int i = 0; i < 16; i++) { float x = -50 + q.Next(100), y = -280 + q.Next(270); c.Stroke(2, 1, x, y, x + q.Next(-4, 5), y + 14).Within().Fill(white.Dark); }
            c.Blob(-19, 20, -19, -30, 0, -46, 19, -30, 19, 20).Fill(0x2A2434); c.Box(-9, -160, 18, 26).Fill(lit ? 0xF6C868 : 0x2A2E44); c.Box(-8, -252, 16, 22).Fill(lit ? 0xF6C868 : 0x2A2E44); Mossy(c, -40, 6, 34, 22, 6);
            c.Box(-60, -304, 120, 12).Shade(OldWood, 0.2f, true); for (int i = 0; i < 6; i++) c.Stroke(3, 3, -54 + i * 21.6f, -304, -54 + i * 21.6f, -326).Fill(Iron.Dark); c.Stroke(3, 3, -58, -326, 58, -326).Fill(Iron.Base);
            c.Box(-34, -362, 68, 58).Fill(lit ? 0xFFE9A8 : 0x37425E); c.Oval(0, -330, 15, 20).Within().Fill(lit ? 0xFFFFFF : 0x5A6A88); for (int i = 0; i < 4; i++) c.Stroke(3, 3, -34 + i * 22.7f, -362, -34 + i * 22.7f, -304).Fill(Iron.Dark);
            c.Poly(-46, -360, 0, -404, 46, -360).Shade(roof, 0.4f, true); c.Oval(0, -406, 5, 5).Shade(Brass, 0.7f, true);
        }, 0, "lit", true, lit ? c => Halo(c, 0, -332, 88, 0xFFE28A) : (Action<PixelCanvas>)null);
        Tower("coast_beacon", false); Tower("coast_beacon_lit", true);
        Prop("coast_shrine", -164, -236, 164, 66, c =>
        {
            c.Box(-120, 26, 240, 24).Shade(Rock, 0.1f, true); c.Box(-52, 40, 104, 18).Shade(Rock, 0.2f, true); Walls(c, -104, 104, -86, 28, Ramp.Of(0xD8C0A0), 41);
            foreach (int m in new[] { -1, 1 }) c.Stroke(12, 12, m * 64, -88, m * 64, 34).Shade(Scarlet, 0, true);
            c.Box(-50, -72, 100, 100).Fill(0x241C30); c.Stroke(9, 4, -40, -26, -10, -46, 22, -40, 42, -24).Shade(bone, 0.4f); for (int i = 0; i < 6; i++) c.Stroke(4, 2, -26 + i * 11, -40 + Math.Abs(i - 2), -28 + i * 11, -14).Shade(bone, 0.3f); // bones, laid the way it swam
            c.Box(-42, 4, 84, 9).Shade(Wood, 0.2f, true); for (int i = 0; i < 8; i++) c.Poly(-40 + i * 10, 3, -33 + i * 10, 3, -33 + i * 10, -3 - i % 2, -40 + i * 10, -2).Shade(Straw, 0.3f); // one row of something small
            c.Blob(-160, -90, -128, -112, -90, -150, -40, -176, 0, -182, 40, -176, 90, -150, 128, -112, 160, -90, 120, -84, 0, -78, -120, -84).Shade(roof, 0.4f, true, 0.3f, 0.6f); for (int i = -7; i <= 7; i++) c.Stroke(3, 3, i * 8, -178 + Math.Abs(i) * 2, i * 19, -84).Within().Fill(roof.Dark);
            c.Stroke(8, 3, 0, -182, 6, -206, 26, -222, 14, -204).Shade(Ramp.Of(0x4E8AA8), 0.4f, true); c.Stroke(8, 3, 0, -182, -6, -206, -26, -222, -14, -204).Shade(Ramp.Of(0x4E8AA8), 0.4f, true); // a tail on the ridge
            c.Blob(-20, 60, -22, 42, 22, 42, 20, 60).Shade(Brass, 0.5f, true); foreach (float x in new[] { -8f, 0f, 8f }) { c.Stroke(1.6f, 1.6f, x, 44, x, 26).Fill(0xB93A3E); c.Dot(x, 25, 0xFFFFB652); }
        });
        Prop("coast_ribs", -56, -166, 56, 26, c => { foreach (int m in new[] { -1, 1 }) for (int i = 0; i < 2; i++) c.Stroke(13 - i * 3, 5, m * (40 - i * 16), 14 - i * 6, m * (46 - i * 14), -70 - i * 10, m * (10 - i * 4), -146 + i * 14).Shade(i == 0 ? bone : bone.Darker(0.2f), 0.3f, true); c.Oval(0, 16, 30, 7).Fill(0xC8B48A); c.Stroke(2, 2, -20, -96, 20, -96).Fill(Scarlet.Base); foreach (float x in new[] { -12f, 0f, 12f }) c.Poly(x - 4, -96, x + 4, -96, x, -80).Shade(Scarlet, 0.1f); }, 44);
        Prop("coast_wreck", -214, -270, 206, 78, c =>
        {
            c.Set(0, 0, -9);
            c.Stroke(16, 11, 34, -60, 20, -222).Shade(OldWood, 0, true); c.Stroke(7, 5, -24, -168, 66, -182).Shade(Wood, 0.1f, true); c.Poly(-18, -160, 22, -168, 14, -92, -2, -112, -12, -86).Shade(Cloth.Darker(0.25f), 0.2f, true); c.Stroke(2, 2, 20, -216, 128, -66).Fill(Rope.Dark);
            c.Blob(-184, -76, -120, -44, 0, -34, 120, -50, 186, -104, 168, -20, 112, 40, 0, 56, -112, 36, -160, -10).Shade(hull, 0.3f, true, 0.28f, 0.58f);
            for (int i = 0; i < 5; i++) c.Stroke(2, 2, -170 + i * 6, -52 + i * 20, 0, -18 + i * 17, 168 - i * 9, -72 + i * 22).Within().Fill(hull.Line);
            c.Stroke(8, 8, -180, -76, -118, -46, 0, -36, 120, -52, 184, -102).Shade(Wood, 0.2f, true); for (int i = 0; i < 6; i++) c.Stroke(5, 5, -140 + i * 26, -52 + i * 3, -140 + i * 26, -76 + i * 3).Shade(OldWood, 0, true);
            c.Blob(48, -14, 86, -26, 112, 2, 84, 34, 52, 26).Fill(0x1E1826); for (int i = 0; i < 3; i++) c.Stroke(6, 5, 60 + i * 17, -18, 58 + i * 18, 28).Within().Shade(hull.Darker(0.3f), 0);
            c.Reset(); Mossy(c, -70, 30, 90, 24, 9); Mossy(c, 110, 24, 50, 26, 12); for (int i = 0; i < 26; i++) c.Oval(-130 + i * 10.4f, 38 + i * 7 % 13 - i * 0.4f, 3, 2.4f).Within().Fill(0xD8D4CC);
        });
        Prop("coast_net", -124, -162, 124, 36, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Stroke(11, 9, m * 92, 22, m * 88, -146).Shade(OldWood, 0, true); c.Stroke(5, 5, -92, -132, 0, -120, 92, -134).Shade(Rope, 0.1f, true);
            for (int i = 0; i <= 12; i++) { float x = -84 + i * 14; c.Stroke(1.6f, 1.6f, x, -126 + (float)Math.Sin(i * 0.26) * 6, x * 0.72f, 8).Fill(i % 2 == 0 ? Rope.Base : Rope.Dark); } for (int k = 0; k < 7; k++) { float t = k / 7f, w = 84 * (1 - 0.28f * t); c.Stroke(1.6f, 1.6f, -w, -122 + k * 19, 0, -112 + k * 19, w, -124 + k * 19).Fill(Rope.Dark); }
            for (int i = 0; i < 6; i++) c.Oval(-76 + i * 30, -128 + i % 3 * 3, 6, 5).Shade(Ramp.Of(0xD88848), 0.6f, true); c.Blob(-14, -18, 4, -30, 24, -20, 32, -26, 32, -8, 24, -13, 4, -6).Shade(Ramp.Of(0xA8BCC8), 0.6f, true); foreach (int m in new[] { -1, 1 }) c.Oval(m * 92, 4, 7, 10).Within().Fill(slime.Base);
        }, 0);
        Prop("coast_post", -22, -124, 22, 16, c => { c.Stroke(14, 12, 0, 6, 3, -112).Shade(OldWood, 0.05f, true); Binding(c, -7, 9, -92, 2); c.Oval(1, -8, 9, 17).Within().Fill((x, y, o) => o == 0 ? 0 : (x + y) % 3 == 0 ? 0xFFD8D4CC : slime.Base); }, 20);
        Prop("coast_rock", -56, -72, 56, 26, c => { c.Blob(-46, 14, -44, -20, -18, -54, 14, -58, 42, -28, 48, 12, 0, 22).Shade(Rock.Darker(0.1f), 0.5f, true, 0.3f, 0.58f); c.Stroke(2, 2, -10, -52, 0, -26, -8, 6).Within().Fill(Rock.Line); Mossy(c, -14, 8, 40, 13, 4); for (int i = 0; i < 9; i++) c.Oval(-32 + i * 8, 6 + i % 3 * 4, 2.6f, 2).Within().Fill(0xE0DCD4); }, 48);
        Prop("coast_reef", -64, -56, 64, 28, c => { foreach (var (x, y, w) in new[] { (-30f, 2f, 28f), (28f, 4f, 30f), (0f, -14f, 32f) }) c.Oval(x, y, w, w * 0.6f).Shade(Ramp.Of(0x7E7682), 0.7f, true, 0.3f, 0.58f); var q = new Random(17); for (int i = 0; i < 34; i++) { float x = -48 + q.Next(96), y = -28 + q.Next(42); c.Oval(x, y, 4, 2.6f).Within().Fill(i % 3 == 0 ? 0xE6DED2 : i % 3 == 1 ? 0xB8A8A8 : 0x5A5264); } foreach (var (x, y) in new[] { (-18f, -30f), (20f, -22f) }) foreach (int m in new[] { -1, 0, 1 }) c.Stroke(4, 3, x, y + 4, x + m * 9, y - 14).Shade(Ramp.Of(0xD8685A), 0.4f, true); }, 54);
        Prop("coast_pine", -92, -330, 92, 28, c =>
        {
            Ramp bark = Ramp.Of(0x7A6256); c.Stroke(20, 7, 0, 10, 8, -90, -6, -200, 6, -296).Shade(bark, 0.1f, true, 0.26f, 0.6f); Grain(c, bark, 12, -8, 10, -160, -10, 9); foreach (var (x, y, u, v) in new[] { (4f, -120f, 54f, -158f), (0f, -150f, -56f, -186f), (-2f, -190f, 48f, -224f), (0f, -220f, -42f, -252f) }) c.Stroke(8, 4, x, y, u, v).Shade(bark, 0.1f, true);
            foreach (var (x, y, w) in new[] { (56f, -164f, 34f), (-58f, -194f, 36f), (50f, -232f, 32f), (-42f, -262f, 32f), (6f, -300f, 34f), (0f, -238f, 26f) }) { var q = new Random((int)(x * 5 + y)); for (int i = 0; i < 54; i++) { float a = -w + q.Next((int)(w * 2)), t = 1 - Math.Abs(a) / w, y0 = y - 8 * t + q.Next(8); c.Stroke(2.4f, 1.2f, x + a, y0, x + a * 1.15f + 6, y0 + 10 + q.Next(18)).Fill(i % 5 == 0 ? needles.Shine : i % 3 == 0 ? needles.Lite : i % 2 == 0 ? needles.Base : needles.Dark); } } // it always leans away from the sea
        }, 40);
        Prop("coast_grass", -48, -74, 48, 16, c => { Ramp g = Ramp.Of(0xB8B068); for (int i = 0; i < 30; i++) { float x = -26 + i * 1.8f, t = 36 + i * 13 % 27; c.Stroke(3, 1.2f, x * 0.45f, 8 - Math.Abs(x) * 0.12f, x * 1.1f, -t * 0.6f, x * 1.5f + 9, -t).Fill(i % 4 == 0 ? g.Shine : i % 3 == 0 ? g.Dark : i % 2 == 0 ? g.Lite : g.Base); } foreach (float x in new[] { -12f, 8f, 22f }) { c.Stroke(2, 2, x, 0, x + 8, -58).Fill(g.Dark); c.Oval(x + 9, -62, 4, 8).Shade(Ramp.Of(0xD8C89A), 0.4f); } }, 32);
        Prop("coast_mangrove", -120, -226, 120, 40, c =>
        {
            Ramp bark = Ramp.Of(0x7E5A50); c.Stroke(17, 12, 0, -40, 4, -140).Shade(bark, 0.1f, true); foreach (var (x, y) in new[] { (-88f, 26f), (-56f, 30f), (-26f, 32f), (24f, 33f), (54f, 28f), (92f, 24f) }) c.Stroke(8, 6, x * 0.12f, -66 - Math.Abs(x) * 0.1f, x * 0.72f, -50, x, y).Shade(Math.Abs(x) > 60 ? bark : bark.Darker(0.18f), 0.1f, true);
            foreach (float x in new[] { -88f, -56f, -26f, 24f, 54f, 92f }) c.Oval(x, 18, 4, 9).Within().Fill(0xC8C4BC);
            foreach (var (x, y, w, h, k) in new[] { (-60f, -146f, 48f, 30f, 0), (62f, -146f, 48f, 30f, 0), (0f, -142f, 48f, 28f, 0), (-30f, -178f, 52f, 34f, 1), (38f, -182f, 48f, 32f, 1), (2f, -200f, 40f, 22f, 2) }) { Ramp r = Ramp.Of(k == 0 ? 0x2E6256 : k == 1 ? 0x468264 : 0x6AA46E); c.Oval(x, y, w, h).Shade(r, 0.9f, false, 0.3f, 0.62f); var q = new Random((int)(x * 3 + y)); for (int i = 0; i < 20; i++) { double a = q.NextDouble() * 6.28; float d = 0.4f + 0.66f * (float)q.NextDouble(); c.Oval(x + (float)Math.Cos(a) * w * d, y + (float)Math.Sin(a) * h * d, 5, 3).Fill(i % 5 == 0 ? r.Shine : i % 2 == 0 ? r.Lite : r.Dark); } }
            foreach (float x in new[] { -70f, -24f, 30f, 74f }) c.Stroke(4, 3, x, -124, x + 1, -96).Shade(Ramp.Of(0x8AA84E), 0.3f, true); // seeds that drop like darts
        });
        Prop("coast_steps", -98, -84, 98, 84, c => // looking down into it
        {
            c.Poly(-90, -72, 90, -72, 96, 74, -96, 74).Shade(Rock.Darker(0.15f), 0.2f, true); c.Poly(-70, -58, 70, -58, 74, 64, -74, 64).Fill(0x14203A);
            for (int i = 0; i < 6; i++) { float y = 62 - i * 20, w = 72 - i * 6; uint k = Ink.Mix(Rock.Lite, 0xFF14203A, i * 0.16f); c.Poly(-w, y, w, y, w - 3, y - 13, -w + 3, y - 13).Fill(k); c.Stroke(2, 2, -w, y, w, y).Fill(Ink.Mix(Rock.Shine, 0xFF14203A, i * 0.17f)); }
            Mossy(c, -78, 30, 24, 44, 5); Mossy(c, 80, -10, 22, 50, 8); for (int i = 0; i < 12; i++) c.Oval(-88 + i % 2 * 176 + i % 3 * 3, -60 + i * 11, 3, 2.4f).Within().Fill(0xE0DCD4); c.Oval(0, -48, 9, 6).Fill(0xF6C868); c.Oval(0, -48, 4, 3).Fill(0xFFF6D8);
        }, 0, "lit", false);
        Prop("coast_calf", -96, -54, 96, 26, c =>
        {
            Ramp skin = Ramp.Of(0x5A7494), belly = Ramp.Of(0xCAD6DC); c.Oval(-4, 10, 84, 13).Fill(0x5E90A0); c.Blob(-74, -4, -66, -30, -20, -44, 34, -34, 62, -12, 70, 2, 20, 14, -48, 14).Shade(skin, 0.7f, true, 0.3f, 0.58f); c.Blob(-72, 2, -40, -2, 10, 4, 34, 10, -30, 16, -62, 14).Within().Shade(belly, 0.3f); for (int i = 0; i < 5; i++) c.Stroke(1.6f, 1.6f, -66 + i * 3, 1 + i * 2.6f, 4, 4 + i * 2).Within().Fill(belly.Dark);
            c.Poly(60, -8, 92, -30, 84, -8, 94, 8, 66, 4).Shade(skin, 0.3f, true); c.Blob(-22, 4, -8, 0, 2, 20, -14, 20).Shade(skin.Darker(0.15f), 0.4f, true); c.Oval(-50, -9, 3.4f, 3.4f).Fill(0x141826); c.Dot(-51, -10, 0xFFFFFFFF); c.Stroke(2, 2, -30, -40, -24, -41).Fill(0x24344C); foreach (var (x, y) in new[] { (-10f, -34f), (12f, -30f), (-34f, -30f) }) c.Stroke(2, 1, x, y, x + 8, y + 3).Within().Fill(0xB0C0CC);
        });
        Prop("coast_stall", -54, -86, 54, 16, c =>
        {
            foreach (float x in new[] { -42f, 42f }) c.Stroke(6, 6, x, -72, x, 8).Shade(OldWood, 0, true); foreach (float y in new[] { -64f, -30f }) c.Box(-48, y, 96, 7).Shade(Wood, 0.2f, true);
            c.Blob(-34, -64, -36, -76, -24, -84, -12, -76, -14, -64).Shade(Ramp.Of(0xE8B48A), 0.6f, true); foreach (float x in new[] { 4f, 22f }) c.Oval(x + 4, -70, 9, 7).Shade(salt, 0.5f, true); foreach (int m in new[] { 0, 1 }) { c.Stroke(5, 4, -24 + m * 13, -32, -26 + m * 13, 6).Shade(Wood, 0, true); c.Box(-31 + m * 13, -12, 10, 5).Shade(Straw, 0); } c.Poly(10, -31, 34, -31, 30, -12, 14, -12).Shade(Straw, 0.2f, true);
        }, 44);
        Prop("coast_oilcan", -26, -50, 26, 10, c => { c.Blob(-18, 4, -20, -20, -8, -32, 8, -32, 20, -20, 18, 4).Shade(Brass.Darker(0.2f), 0.6f, true, 0.3f, 0.6f, true); c.Stroke(5, 3, 14, -20, 24, -36).Shade(Brass, 0.3f, true); Hoop(c, Brass, 3, -2, -36, 9, 8); c.Oval(-6, -10, 4, 7).Within().Fill(Brass.Line); }, 20);
        Prop("loot_shell", -46, -48, 46, 14, c => { Ramp pearl = Ramp.Of(0xE8D4C8); c.Blob(-40, -6, -26, -34, 0, -42, 26, -34, 40, -6, 0, 2).Shade(pearl, 0.6f, true); for (int i = -3; i <= 3; i++) c.Stroke(2, 2, i * 3, -2, i * 11, -34 + Math.Abs(i) * 4).Within().Fill(pearl.Dark); c.Blob(-40, -4, 0, -10, 40, -4, 24, 10, 0, 13, -24, 10).Shade(pearl.Darker(0.15f), 0.4f, true); c.Oval(0, -5, 24, 4).Fill(0x5A3A48); c.Oval(-6, -6, 5, 4).Fill(0xFFFFFF); }, 38);
        Prop("loot_crate", -44, -58, 44, 14, c => { c.Set(0, 0, -7); c.Box(-34, -44, 68, 48).Shade(Wood, 0.2f, true); for (int i = 0; i < 3; i++) c.Stroke(2, 2, -34, -30 + i * 14, 34, -30 + i * 14).Within().Fill(Wood.Line); c.Stroke(8, 8, -32, -42, 32, 2).Within().Shade(OldWood, 0.1f); c.Box(-36, -46, 72, 8).Shade(OldWood, 0.2f, true); c.Reset(); Mossy(c, -14, -2, 26, 10, 7); c.Oval(4, 8, 40, 6).Fill(0xA2988A); }, 0);
        Prop("foe_crab", -108, -112, 108, 24, c =>
        {
            Ramp shell = Ramp.Of(0xB05A44), pale = Ramp.Of(0xE0B08A);
            foreach (int m in new[] { -1, 1 }) for (int i = 0; i < 3; i++) c.Stroke(9, 5, m * 34, -26 + i * 6, m * (66 + i * 4), -40 + i * 14, m * (72 + i * 8), 8 + i * 5).Shade(shell.Darker(0.15f), 0.1f, true);
            c.Blob(-52, -20, -40, -44, 0, -52, 40, -44, 52, -20, 30, 2, -30, 2).Shade(shell, 0.6f, true, 0.3f, 0.58f); c.Blob(-30, -6, 0, -12, 30, -6, 18, 4, -18, 4).Within().Shade(pale, 0.3f);
            c.Poly(-26, -40, -28, -92, 0, -108, 28, -92, 26, -40).Shade(Rock, 0.2f, true); for (int i = 0; i < 4; i++) c.Stroke(2, 2, -12 + i % 2 * 4, -84 + i * 10, 12 - i % 3 * 4, -84 + i * 10).Fill(Rock.Line); Mossy(c, -14, -50, 18, 12, 4); // somebody's stone
            foreach (int m in new[] { -1, 1 }) { c.Stroke(4, 4, m * 14, -26, m * 16, -40).Shade(shell, 0, true); c.Oval(m * 16, -42, 5, 5).Fill(0x201828); c.Dot(m * 16 - 1, -43, 0xFFFFE8A0); c.Stroke(13, 10, m * 40, -20, m * 70, -30, m * 82, -54).Shade(shell, 0.3f, true); float k = m > 0 ? 1.2f : 0.9f; c.Blob(m * 70, -52, m * (70 - 8 * k), -52 - 26 * k, m * (80 + 2 * k), -52 - 34 * k, m * 86, -52 - 12 * k, m * (92 + 8 * k), -52 - 30 * k, m * (92 + 10 * k), -56, m * 86, -44).Shade(shell, 0.5f, true, 0.3f, 0.58f); }
        }, 74);
        Prop("foe_drowned", -78, -196, 78, 18, c =>
        {
            Ramp skin = Ramp.Of(0x8AA8A4), rag = Ramp.Of(0x3E5468), weed = Ramp.Of(0x4E6A48);
            c.Oval(0, 6, 46, 9).Fill(0x4A7E8C); c.Poly(-24, -118, 24, -118, 34, -50, 40, 4, 20, -4, 6, 8, -10, -4, -26, 8, -40, 0, -32, -52).Shade(rag, 0.3f, true, 0.28f, 0.6f); for (int i = 0; i < 5; i++) c.Stroke(2, 2, -18 + i * 9, -100, -24 + i * 12, -4).Within().Fill(rag.Dark);
            foreach (int m in new[] { -1, 1 }) { c.Stroke(12, 8, m * 22, -110, m * 48, -76, m * 56, -22).Shade(rag, 0.2f, true); c.Stroke(8, 5, m * 54, -34, m * 60, 0).Shade(skin, 0.3f, true); foreach (float x in new[] { -6f, 0f, 6f }) c.Stroke(3, 2, m * 60 + x * 0.5f, -2, m * 62 + x, 12).Shade(skin, 0); }
            c.Oval(0, -134, 19, 22).Shade(skin, 0.6f, true); foreach (float x in new[] { -7f, 7f }) { c.Oval(x, -134, 5, 6).Fill(0x16202E); c.Dot(x, -134, 0xFFBFF6E8); } c.Oval(0, -120, 4, 3).Fill(0x16202E);
            for (int i = 0; i < 9; i++) { float x = -18 + i * 4.5f; c.Stroke(5, 2, x, -146, x * 1.3f + (i % 2 == 0 ? 5 : -5), -168, x * 1.5f, -186 + i % 3 * 6).Shade(i % 3 == 0 ? weed : Ramp.Of(0x22303E), 0.2f); } // hair that hangs upwards
            c.Stroke(4, 3, -20, -100, 4, -76, 24, -60).Within().Fill(weed.Lite); c.Oval(12, -66, 6, 6).Within().Fill(0xE0A088); for (int i = 0; i < 4; i++) c.Stroke(2, 1, -34 + i * 22, 2, -36 + i * 23, 14).Fill(0xA8D8DC);
        }, 40);
    }

    static void CoastItems()
    {
        Ramp silver = Ramp.Of(0xB4C4DC), sail = Ramp.Of(0xE6DCC4), teal = Ramp.Of(0x3E8A8E), coral = Ramp.Of(0xD8604E), shell = Ramp.Of(0xE8C0A4), sedge = Ramp.Of(0xB8B468), salt = Ramp.Of(0xF2F4F6);
        void Sandal(PixelCanvas c, float x, float y, float turn, float k) { c.Set(x, y, turn, k, k); c.Blob(-40, 0, -32, -15, -8, -13, 14, -17, 38, -10, 44, 2, 34, 14, 10, 14, -14, 11, -34, 13).Shade(sedge, 0.3f); for (int i = 0; i < 9; i++) c.Stroke(2, 2, -36 + i * 9, -16, -34 + i * 9, 16).Within().Fill(sedge.Dark); c.Stroke(5, 5, -4, -14, 18, 0, -4, 13).Shade(Rope, 0.1f); c.Stroke(4, 4, 18, 0, 26, 0).Shade(Rope, 0); }
        Item("weapon_harpoon", c => { c.Set(0, 0, -45); c.Stroke(7, 7, -56, 0, 26, 0).Shade(Wood, 0.4f); c.Poly(24, -5, 58, 0, 24, 5).Shade(silver, 0.7f, false, 0.4f, 0.62f, true); c.Poly(40, -3, 26, -14, 32, -3).Shade(silver, 0.3f); c.Poly(40, 3, 26, 14, 32, 3).Shade(silver.Darker(0.2f), 0.3f); c.Stroke(8, 8, 14, 0, 26, 0).Shade(Rope, 0); c.Stroke(3, 2, -52, 2, -46, 16, -32, 14, -30, 26).Fill(Rope.Base); });
        Item("weapon_saltknife", c => { c.Set(0, 0, -45); c.Stroke(12, 11, -46, 0, -8, 0).Shade(Wood.Darker(0.15f), 0.4f); c.Box(-10, -11, 7, 22).Shade(Brass, 0.3f); c.Poly(-4, -9, 26, -11, 46, -3, 30, 10, -4, 8).Shade(silver, 0.7f, false, 0.4f, 0.62f, true); foreach (var (x, y) in new[] { (12f, 8f), (22f, 9f), (32f, 6f), (4f, 7f) }) c.Oval(x, y, 3, 3).Fill(0xFFFFFF); });
        Item("head_diver", c => { c.Blob(-42, 14, -38, -18, 0, -38, 38, -18, 42, 14, 20, 4, -20, 4).Shade(teal, 0.5f); foreach (float y in new[] { -22f, -8f }) c.Stroke(4, 4, -38, y + 10, 0, y - 6, 38, y + 10).Within().Fill(teal.Lite); c.Stroke(8, 4, 34, 8, 46, 24, 38, 42).Shade(teal, 0.1f); c.Stroke(7, 4, 32, 10, 30, 30, 22, 44).Shade(teal.Darker(0.15f), 0.1f); c.Oval(0, -6, 8, 8).Shade(Ramp.Of(0xF4F0F4), 0.8f, false, 0.4f, 0.7f, true); });
        Item("robe_sail", c => { c.Poly(Coat).Shade(sail, 0.2f); for (int i = 0; i < 4; i++) c.Stroke(2, 2, -40, -20 + i * 17, 40, -20 + i * 17).Within().Fill(sail.Dark); c.Poly(-8, 0, 26, -10, 20, 14, 2, 20).Within().Shade(Ramp.Of(0x5A86A8), 0.1f); for (int i = 0; i < 5; i++) c.Stroke(2, 2, -10 + i * 8, 3 + i, -6 + i * 8, 7 + i).Within().Fill(sail.Line); c.Stroke(4, 4, -10, -34, 0, -14, 10, -34).Shade(Rope, 0); });
        Item("hands_diver", c => { c.Poly(Mitt).Shade(Ramp.Of(0x4E6A7E), 0.4f); var q = new Random(3); for (int i = 0; i < 40; i++) c.Oval(-22 + q.Next(56), -36 + q.Next(72), 2, 1.6f).Within().Fill(q.Next(2) == 0 ? 0x7E9AAC : 0x34485A); foreach (var (x, y) in new[] { (-16f, -30f), (-1f, -38f), (15f, -32f) }) c.Oval(x, y, 6, 5).Within().Shade(Rope, 0.3f); c.Stroke(8, 8, -19, 32, 19, 32).Shade(Ramp.Of(0xE8875A), 0); });
        Item("belt_floats", c => { Hoop(c, Rope, 6, 0, 0, 42, 24); for (int i = 0; i < 7; i++) { double a = 0.35 + i * 0.9; float x = (float)Math.Cos(a) * 42, y = (float)Math.Sin(a) * 24; c.Oval(x, y, 11, 9).Shade(i % 2 == 0 ? Ramp.Of(0xD88848) : Wood, 0.7f); c.Oval(x, y, 3, 2).Fill(0x5A3830); } });
        Item("ring_coral", c => { Hoop(c, coral, 11, 0, 12, 30, 28); foreach (var (x, y, u, v) in new[] { (0f, -16f, 0f, -46f), (0f, -26f, -16f, -40f), (2f, -28f, 18f, -44f), (-10f, -14f, -26f, -24f), (12f, -14f, 26f, -22f) }) c.Stroke(8, 5, x, y, u, v).Shade(coral, 0.5f); foreach (var (x, y) in new[] { (-8f, -30f), (8f, -34f), (0f, -20f) }) c.Dot(x, y, 0xFFFFE0D0); });
        Item("charm_saltbag", c => { c.Blob(-32, 36, -36, 4, -14, -16, 14, -16, 36, 4, 32, 36, 0, 44).Shade(Ramp.Of(0xD8C8A8), 0.5f, false, 0.3f, 0.62f); c.Blob(-16, -18, -24, -38, 0, -30, 24, -38, 16, -18).Shade(Ramp.Of(0xD8C8A8), 0.3f); c.Stroke(6, 6, -16, -17, 16, -17).Shade(Ramp.Of(0x3A3040), 0.2f); c.Stroke(4, 3, -10, 6, 10, 6).Fill(0xB93A3E); c.Stroke(4, 3, 0, -4, 0, 24).Fill(0xB93A3E); foreach (var (x, y) in new[] { (-28f, 42f), (26f, 44f), (36f, 40f) }) c.Oval(x, y, 4, 3).Shade(salt, 0.5f); });
        Item("charm_conch", c => // a spire on the left, the open lip on the right
        {
            c.Blob(-6, -26, 26, -34, 46, -14, 44, 14, 26, 34, 4, 40, -10, 20).Shade(shell, 0.5f, false, 0.3f, 0.62f, true); c.Blob(12, -20, 32, -22, 38, 0, 30, 20, 12, 32, 16, 6).Fill(0xC86A6E); c.Blob(20, -12, 30, -12, 31, 4, 22, 18, 20, 4).Fill(0x7A3444);
            foreach (var (x, y, r) in new[] { (-2f, 2f, 24f), (-18f, 8f, 18f), (-30f, 13f, 12f), (-39f, 17f, 7f), (-46f, 20f, 4f) }) { c.Oval(x, y, r * 0.62f, r).Shade(shell, 0.6f, false, 0.32f, 0.6f); c.Stroke(2, 2, x + r * 0.45f, y - r * 0.8f, x + r * 0.62f, y, x + r * 0.4f, y + r * 0.85f).Fill(shell.Dark); }
            foreach (var (x, y) in new[] { (-4f, -24f), (-18f, -12f), (24f, -36f) }) c.Poly(x - 5, y + 5, x + 2, y - 9, x + 7, y + 5).Shade(shell, 0.3f);
        });
        Item("feet_stilts", c => { foreach (int m in new[] { -1, 1 }) { c.Set(m * 17, 0, m * 6); c.Stroke(8, 7, 0, -48, 0, 46).Shade(m < 0 ? Wood : Wood.Darker(0.15f), 0.3f); c.Poly(-4, 2, m * 20, 2, m * 20, 11, -4, 14).Shade(OldWood, 0.2f); c.Stroke(5, 5, -5, -12, 5, -8).Shade(Rope, 0); c.Stroke(5, 5, -5, -4, 5, 0).Shade(Rope, 0); } });
        Item("charm_compass", c => { c.Oval(0, 2, 42, 40).Shade(Brass, 0.5f); c.Oval(0, 2, 33, 31).Fill(0xF0E4C8); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; c.Stroke(2, 2, (float)Math.Cos(a) * 27, 2 + (float)Math.Sin(a) * 25, (float)Math.Cos(a) * 31, 2 + (float)Math.Sin(a) * 29).Fill(0x6A5444); } c.Poly(-5, 0, 5, 0, 7, 26, 0, 32, -7, 26).Shade(Scarlet, 0.3f); c.Poly(-4, 0, 4, 0, 0, -20).Shade(silver, 0.3f); c.Oval(0, 1, 5, 5).Shade(Brass, 0.8f); c.Box(-6, -48, 12, 10).Shade(Brass, 0.2f); });
        Item("feet_sedge", c => { Sandal(c, 9, -17, -12, 0.86f); Sandal(c, -9, 20, -12, 0.92f); });
        Item("charm_sealamp", c => { c.Stroke(4, 4, -16, -32, 0, -48, 16, -32).Fill(Iron.Base); c.Poly(-22, -32, 22, -32, 28, -22, -28, -22).Shade(Iron, 0.3f); c.Poly(-24, -22, 24, -22, 20, 30, -20, 30).Fill(0x2E5A78); c.Blob(-9, 20, -11, 2, 0, -16, 11, 2, 9, 20).Fill(0xF6C868); c.Blob(-4, 18, -5, 8, 0, 0, 5, 8, 4, 18).Fill(0xFFFFFF); foreach (float x in new[] { -22f, 0f, 22f }) c.Stroke(3, 3, x, -22, x * 0.9f, 30).Fill(Iron.Dark); c.Poly(-26, 30, 26, 30, 22, 42, -22, 42).Shade(Iron, 0.2f); foreach (var (x, y) in new[] { (30f, -34f), (36f, -44f), (-32f, -38f) }) c.Oval(x, y, 4, 4).Shade(Ramp.Of(0xBCE4EC), 0.7f); });
    }

    static void CoastArt() { CoastTiles(); CoastProps(); CoastItems(); }

    // ---- to look at ----

    /// <summary>level: low, half, high or spring. at: a landmark or all.</summary>
    static void CoastScene(string seed, string at, string tide, string file)
    {
        Everything();
        GameFlow flow = Loaded(seed); World world = flow.World; CoastDef def = world.Coast; PlainMap m = PlainMap.Draw(seed, def, flow.Tuning);
        float level = tide == "high" ? def.HighWater : tide == "half" ? 0.62f : tide == "spring" ? def.SpringLow : def.LowWater;
        bool all = at == "all"; int W = all ? 92 * Ppu : 800, H = all ? 60 * Ppu : 450;
        Vec2 mid = all ? new Vec2(def.Width / 2, def.Height / 2) : m.Ground.Points[at] + new Vec2(0, 1);
        PixelCanvas s = Paper(W, H);
        int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y, bool flip = false) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(flip ? p.C.W - p.X : p.X), Y(y) - (int)Math.Round(p.Y), flip); }
        // The game lets masks do this: each sheet only where the ground is low enough.
        void Sheet(string n, Func<float, bool> seen) { PixelCanvas p = made[n].C; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float wx = mid.X + (x - W / 2) / 42f, wy = mid.Y + (H / 2 - y) / 42f; if (!seen(heights[y * W + x])) continue; int tx = (int)Math.Floor(wx * 42), ty = (int)Math.Floor(wy * 42); uint k = p.At((tx % p.W + p.W) % p.W, p.H - 1 - (ty % p.H + p.H) % p.H); s.Put(x, y, k >> 24 == 255 ? k : Ink.Mix(s.At(x, y), k | 0xFF000000u, (k >> 24) / 255f)); } }
        heights = new float[W * H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) heights[y * W + x] = CoastGround.Shown(m, def, mid.X + (x - W / 2) / 42f, mid.Y + (H / 2 - y) / 42f);
        List<PlainTile> tiles = CoastGround.Of(m, def);
        Sheet("coast_mud", h => true); Sheet("coast_sand", h => h > CoastGround.SandFrom);
        foreach (PlainTile t in tiles) if (t.Layer > CoastGround.Sand) Put(t.Picture, t.At.X, t.At.Y);
        for (int i = 0; i < m.Props.Count; i++) if (CoastGround.IsFlat(m.Props[i])) Put(m.Props[i], m.Ground.Solid[i].Position.X, m.Ground.Solid[i].Position.Y);
        Sheet("coast_foam", h => h <= level + CoastGround.FoamOver); Sheet("coast_shallow", h => h <= level); Sheet("coast_deep", h => h <= level - def.Deep);
        var things = new List<(float y, Action draw)>();
        for (int i = 0; i < m.Props.Count; i++) { int k = i; Vec2 p = m.Ground.Solid[k].Position; if (!CoastGround.IsFlat(m.Props[k])) things.Add((p.Y, () => Put(m.Props[k], p.X, p.Y, k % 2 == 1 && CoastGround.Turns(m.Props[k])))); }
        foreach (var l in m.Lairs) if (def.Wet.Contains(l.foe) || level - m.Tide.HeightAt(l.at) < def.Deep) things.Add((l.at.Y, () => Put("foe_" + l.foe, l.at.X, l.at.Y)));
        for (int i = 0; i < m.Ground.Nooks.Count; i++) { Vec2 n = m.Ground.Nooks[i]; int k = i; if (level - m.Tide.HeightAt(n) < def.Deep) things.Add((n.Y, () => Put(k % 2 == 0 ? "loot_shell" : "loot_crate", n.X, n.Y))); }
        foreach (Vec2 g in m.Ground.Gates.Values) things.Add((g.Y, () => Put("wild_post", g.X, g.Y)));
        Vec2 calf = m.Ground.Points["mangrove"] + CalfAt; things.Add((calf.Y, () => Put("coast_calf", calf.X, calf.Y)));
        if (tide != "spring") { Vec2 st = m.Ground.Points["steps"] + new Vec2(0, 1.9f); things.Add((-99, () => Put("coast_glow", st.X, st.Y))); }
        foreach (VillagerDef v in def.People)
        {
            string home = def.Homes.TryGetValue(v.Id, out string h) ? h : tide == "high" ? "saltworks" : "stakes"; Vec2 p = m.Ground.Points[home] + v.Work - new Vec2(9, 4.3f); Workplace w = Wardrobe.Of(v.Trade);
            things.Add((p.Y, () => { PixelCanvas c = Person(w.Look, new Pose { Facing = w.Facing, Time = 2.3f }); Lay(s, made["shadow"].C, X(p.X) - 17, Y(p.Y) - 7); Lay(s, c, X(p.X) - (int)c.OriginX, Y(p.Y) - (int)c.OriginY); }));
            if (w.Prop != null) things.Add((p.Y + w.PropAt.Y, () => Put(w.Prop, p.X + w.PropAt.X, p.Y + w.PropAt.Y)));
            if (v.Trade == "saltmaker") things.Add((p.Y + 0.25f, () => Put("coast_stall", p.X + 1.15f, p.Y + 0.25f)));
        }
        Vec2 me = mid + new Vec2(0.6f, -1.8f); float deep = level - m.Tide.HeightAt(me);
        if (!all) things.Add((me.Y, () => { PixelCanvas c = Person(Wardrobe.Self(false, true), new Pose { Facing = Facing.Front, Time = 2.3f, HasBlade = true, BladeAngle = Puppet.RestAngle(Facing.Front) }); if (deep <= 0) Lay(s, made["shadow"].C, X(me.X) - 17, Y(me.Y) - 7); Lay(s, c, X(me.X) - (int)c.OriginX, Y(me.Y) - (int)c.OriginY + (deep > def.Deep ? 12 : 0)); if (deep > def.Deep) Put("coast_waist", me.X, me.Y); else if (deep > 0.03f) Put("coast_ring", me.X, me.Y); }));
        things.Sort((a, b) => b.y.CompareTo(a.y));
        foreach (var t in things) t.draw();
        if (all) { var q = new PixelCanvas(W / 3, H / 3); for (int y = 0; y < q.H; y++) for (int x = 0; x < q.W; x++) { int a = 0, b = 0, e = 0; for (int k = 0; k < 9; k++) { uint o = s.At(x * 3 + k % 3, y * 3 + k / 3); a += (int)(o >> 16 & 255); b += (int)(o >> 8 & 255); e += (int)(o & 255); } q.Put(x, y, 0xFF000000u | (uint)(a / 9 << 16 | b / 9 << 8 | e / 9)); } Png(file, q.Px, q.W, q.H); }
        else Png(file, s.Px, W, H, 2);
    }
    static float[] heights;
    /// <summary>Where the calf lies, from the landmark. The same in CoastView.</summary>
    static readonly Vec2 CalfAt = new Vec2(0, 1.5f);
}
