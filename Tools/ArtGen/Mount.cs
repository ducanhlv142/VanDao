using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The mountain with the empty house on it: three floors of ground, the old steps, the halls, and the gear found there.</summary>
static partial class ArtGen
{
    static readonly Ramp Crag = Ramp.Of(0x8A8698), CragWarm = Ramp.Of(0x9A9088), OldRed = Ramp.Of(0xA0524A), HouseTile = Ramp.Of(0x56707E), Lime = Ramp.Of(0xD8CCB8), PineDark = Ramp.Of(0x3E6E5C), PineLite = Ramp.Of(0x5A8E62), Culm = Ramp.Of(0x8AA85A);

    static void MountArt() { MountFloors(); MountProps(); MountThings(); MountItems(); }

    /// <summary>Noise that meets itself on all four sides of a tile.</summary>
    static float Wrapped(int x, int y, int nx, int ny, int seed)
    {
        float u = x * nx / (float)FieldW, v = y * ny / (float)FieldH; int a = (int)Math.Floor(u), b = (int)Math.Floor(v); u -= a; v -= b; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
        float At(int p, int q) { p = (p % nx + nx) % nx; q = (q % ny + ny) % ny; uint h = (uint)(p * 374761393 + q * 668265263 + seed * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xFFFF) / 65535f; }
        return (At(a, b) * (1 - u) + At(a + 1, b) * u) * (1 - v) + (At(a, b + 1) * (1 - u) + At(a + 1, b + 1) * u) * v;
    }

    static uint FloorInk(int floor, int x, int y)
    {
        uint[][] ink = { Steps(0x4C6A50, 0x5A7A56, 0x688A5C, 0x7A9A64, 0x8CA86C), Steps(0x74805E, 0x868E68, 0x989C72, 0xAAAA7E, 0xBCB68C), Steps(0x7E8894, 0x909AA2, 0xA2AAAE, 0xB4BABA, 0xC8CCC8) };
        float t = Wrapped(x, y, 5, 4, 41 + floor) * 0.5f + Wrapped(x, y, 13, 11, 47 + floor) * 0.3f + Wrapped(x, y, 60, 60, 53 + floor) * 0.2f;
        return Pick(ink[floor], (t - 0.22f) * 1.75f, x, y);
    }

    static void MountFloors()
    {
        for (int k = 0; k < MountGround.Floors * MountGround.Kinds; k++)
        {
            int floor = k / MountGround.Kinds; var c = new PixelCanvas(FieldW, FieldH); var r = new Random(3300 + k);
            for (int y = 0; y < FieldH; y++) for (int x = 0; x < FieldW; x++) c.Put(x, y, FloorInk(floor, x, y));
            Ramp grass = Ramp.Of(floor == 0 ? 0x6EA058 : floor == 1 ? 0x9AA85C : 0x8AA08A), dry = Ramp.Of(floor == 0 ? 0xA8B068 : 0xC8B878);
            // Stones come up through the ground, the more the higher one is.
            for (int i = 0; i < 10 + floor * 16; i++) Pebble(c, r.Next(14, FieldW - 14), r.Next(16, FieldH - 12), 1 + r.Next(3 + floor), floor == 2 ? SkyStone : Crag);
            for (int i = 0; i < 5 + floor * 5; i++)
            {
                int x = r.Next(40, FieldW - 40), y = r.Next(34, FieldH - 26), w = 14 + r.Next(16), h = 6 + r.Next(6); uint face = floor == 2 ? 0xFFBCC0C4 : 0xFF9C9A92;
                c.Oval(x, y, w, h).Fill((px, py, old) => Ink.Mix(old, (px + py * 3) % 13 == 0 ? 0xFF6A6878 : face, 0.45f)); c.Stroke(1, 1, x - w * 0.8f, y + h * 0.7f, x, y + h, x + w * 0.8f, y + h * 0.7f).Fill((px, py, old) => Ink.Mix(old, 0xFF4A4858, 0.5f));
            }
            for (int i = 0; i < (floor == 0 ? 300 : floor == 1 ? 230 : 110); i++) { int x = r.Next(10, FieldW - 10), y = r.Next(16, FieldH - 6); if (Wrapped(x, y, 7, 6, 61 + floor) > 0.42f) Tuft(c, x, y, i % 4 == 0 ? dry : grass, 3 + r.Next(floor == 0 ? 5 : 3), r); }
            for (int i = 0; i < (floor == 0 ? 34 : 22); i++) Flower(c, r.Next(14, FieldW - 14), r.Next(18, FieldH - 12), floor == 0 ? new[] { 0xFFE8E4F4, 0xFFB8C8F0, 0xFFF0D878 }[r.Next(3)] : floor == 1 ? new[] { 0xFFE8875A, 0xFFF0D878, 0xFFF4F0E4 }[r.Next(3)] : 0xFFF0F0FA);
            if (floor == 0) for (int i = 0; i < 90; i++) { int x = r.Next(10, FieldW - 14), y = r.Next(12, FieldH - 8); uint leaf = i % 3 == 0 ? 0xFFB88A4A : i % 3 == 1 ? 0xFF3E5A48 : 0xFF9AB468; c.Put(x, y, leaf); c.Put(x + 1, y, leaf); if (i % 2 == 0) c.Put(x + 2, y + 1, leaf); } // needles and leaves nobody swept
            Save("mount_floor_" + k, c, 0, FieldH, "ground");
        }
        // The lip of a floor: its own ground reaches a little over the one below, and throws a shadow on it.
        for (int floor = 1; floor < 3; floor++)
        {
            const int High = 70, Lip = 40; var c = new PixelCanvas(FieldW, High);
            for (int x = 0; x < FieldW; x++)
            {
                int low = Lip - 14 + (int)(Wrapped(x, 0, 9, 1, 71 + floor) * 20 + Wrapped(x, 0, 40, 1, 73 + floor) * 7);
                for (int y = 0; y < High; y++)
                {
                    if (y <= low) c.Put(x, y, FloorInk(floor, x, FieldH - Lip + y)); else if (y < low + 9) c.Put(x, y, Pick(Steps(0x4E4A5C, 0x6E6A7C, 0x8E8A98), 0.9f - (y - low) / 10f + (Wrapped(x, y, 50, 40, 79) - 0.5f) * 0.6f, x, y)); else if (y < low + 20) c.Put(x, y, (uint)(0x70 - (y - low - 9) * 9) << 24 | 0x1E1C34);
                }
                c.Put(x, low, 0xFFD8D4C4);
            }
            Save("mount_ledge_" + floor, c, 0, Lip, "ground");
        }
        // Steps worn hollow in the middle, each with its lit edge.
        for (int k = 0; k < 3; k++)
        {
            var c = new PixelCanvas(92, 36); var r = new Random(3400 + k); c.Reset();
            for (int row = 0; row < 2; row++)
            {
                float y = 4 + row * 15 + r.Next(2), l = 6 + r.Next(6), e = 86 - r.Next(6); Ramp stone = r.Next(3) == 0 ? CragWarm : Ramp.Of(0xA8A29E);
                c.Poly(l, y, e, y + r.Next(3) - 1, e + 2, y + 11, l - 2, y + 12).Shade(stone, 0.25f, true, 0.3f, 0.75f); c.Stroke(1, 1, l + 2, y + 1, 46, y + 2.4f, e - 2, y + 1).Within().Fill(stone.Shine); c.Stroke(2, 2, l, y + 11, e, y + 11).Within().Fill(stone.Line);
                c.Oval(46, y + 6, 17, 3.4f).Within().Fill(stone.Lite); if (r.Next(2) == 0) c.Stroke(1, 1, l + 14, y + 2, l + 18, y + 6, l + 15, y + 10).Within().Fill(stone.Line); for (int i = 0; i < 3; i++) Tuft(c, (int)(i % 2 == 0 ? l : e) + r.Next(-2, 3), (int)y + 13, Ramp.Of(0x7AA05A), 3 + r.Next(3), r);
            }
            Save("mount_step_" + k, c, 46, 18, "ground");
        }
        for (int k = 0; k < 3; k++) // flat stones for where it does not climb
        {
            var c = new PixelCanvas(76, 48); var r = new Random(3410 + k); c.Reset(); foreach (var (x, y, w, h) in new[] { (22f, 13f, 17f, 8f), (55f, 12f, 16f, 8f), (13f, 32f, 11f, 8f), (39f, 32f, 14f, 8f), (64f, 32f, 10f, 7f) }) { float a = x + r.Next(-2, 3), b = y + r.Next(-2, 3); Ramp stone = r.Next(3) == 0 ? CragWarm : Ramp.Of(0xA8A29E); c.Blob(a - w, b, a - w * 0.7f, b - h, a + w * 0.7f, b - h, a + w, b, a + w * 0.7f, b + h, a - w * 0.7f, b + h).Shade(stone, 0.25f, true, 0.3f, 0.75f); c.Stroke(1, 1, a - w * 0.6f, b - h + 2, a + w * 0.6f, b - h + 2).Within().Fill(stone.Shine); }
            for (int i = 0; i < 7; i++) Tuft(c, r.Next(6, 70), r.Next(16, 46), Ramp.Of(0x7AA05A), 3 + r.Next(3), r); Save("mount_path_" + k, c, 38, 24, "ground");
        }
        // The yards are paved, but grass has had thirty years.
        {
            const int rx = 176, ry = 100; var c = new PixelCanvas(rx * 2 + 4, ry * 2 + 4); uint[] steps = Steps(0x8A8890, 0x9C9A9E, 0xAEACAC, 0xC0BEBA); var r = new Random(3420);
            for (int y = 0; y < c.H; y++) for (int x = 0; x < c.W; x++)
            {
                int row = y / 18, col = (x + row % 2 * 15) / 30; float sx = (col * 30 - row % 2 * 15 + 15 - c.W / 2f) / rx, sy = (row * 18 + 9 - c.H / 2f) / ry, d = (float)Math.Sqrt(sx * sx + sy * sy) + (Noise(col * 3.1f, row * 2.7f, 3421) - 0.5f) * 0.34f; if (d > 0.92f || Noise(col * 7.7f, row * 5.3f, 3422) > 0.86f) continue;
                bool seam = y % 18 == 0 || (x + row % 2 * 15) % 30 == 0; float moss = Noise(x / 15f, y / 11f, 3423); c.Put(x, y, seam ? moss > 0.5f ? 0xFF5E7A4E : 0xFF6A6674 : y % 18 == 1 ? steps[3] : moss > 0.72f ? Mosses[1 + (x + y) % 2] : Pick(steps, 0.1f + Noise(col * 5.3f, row * 7.1f, 3424) * 0.6f + Hills(x / 14f, y / 8f, 3425) * 0.3f, x, y));
            }
            for (int i = 0; i < 46; i++) { int x = r.Next(20, c.W - 20) / 30 * 30, y = r.Next(24, c.H - 14); if (c.At(x, y) >> 24 != 0) Tuft(c, x, y, Ramp.Of(0x7AA05A), 3 + r.Next(4), r); }
            Save("mount_court", c, c.W / 2, c.H / 2, "ground");
        }
        // Three narrow beds of rice, each with a stone lip.
        {
            var c = new PixelCanvas(330, 176); var r = new Random(3440); uint[] water = Steps(0x4E7A82, 0x6496A0, 0x86B4B4, 0xB0D2CC); Ramp young = Ramp.Of(0x8EBE58);
            for (int bed = 0; bed < 3; bed++)
            {
                int y0 = 8 + bed * 54, inset = 18 - bed * 7;
                for (int y = 0; y < 50; y++) for (int x = inset; x < c.W - inset; x++)
                {
                    float bend = (float)Math.Sin(x / 52f + bed) * 5; int yy = y0 + y + (int)bend; if (yy < 0 || yy >= c.H) continue; float end = Math.Min(x - inset, c.W - inset - x); if (end < 12 && y < 12 - end) continue;
                    c.Put(x, yy, y > 40 ? y == 41 ? 0xFFD0CABC : Pick(Steps(0x6A6472, 0x86808A, 0xA29C9C), Noise(x / 6f, y / 3f, 5) + (46 - y) * 0.06f, x, yy) : y < 3 || end < 4 ? 0xFF6E5E4A : Pick(water, 0.2f + Noise(x / 24f, y / 7f, 8 + bed) * 0.7f, x, yy));
                }
                for (int y = 10; y < 38; y += 9) for (int x = inset + 12 + y % 2 * 4; x < c.W - inset - 10; x += 10) if (r.Next(9) != 0) Tuft(c, x + r.Next(-1, 2), y0 + y + 4 + (int)(Math.Sin(x / 52f + bed) * 5), young, 5 + r.Next(4), r);
            }
            Save("mount_rows", c, c.W / 2, c.H / 2, "ground");
        }
    }

    static void MountProps()
    {
        void Needle(PixelCanvas c, float x, float y, float w, float h, int seed) // a flat plate of needles, light on top
        {
            c.Blob(x - w, y + 3, x - w * 0.8f, y - h * 0.6f, x - w * 0.2f, y - h, x + w * 0.4f, y - h * 0.9f, x + w, y - h * 0.1f, x + w * 0.7f, y + h * 0.4f, x, y + h * 0.5f, x - w * 0.7f, y + h * 0.45f).Shade(PineDark, 0.7f, true, 0.34f, 0.6f);
            var q = new Random(seed); for (int i = 0; i < w * 1.7f; i++) { float a = -w + (float)q.NextDouble() * w * 2, b = -h + (float)q.NextDouble() * h * 1.4f; c.Stroke(2, 1, x + a, y + b, x + a + q.Next(-3, 4), y + b - 6).Within().Fill(b < -h * 0.2f ? PineLite.Lite : b < h * 0.1f ? PineLite.Base : PineDark.Line); }
        }
        void Steps3(PixelCanvas c, float x, float y, float w) { for (int i = 0; i < 3; i++) { c.Box(x - w / 2 - i * 5, y + i * 8, w + i * 10, 9).Shade(Crag, 0.2f, true); c.Stroke(1.6f, 1.6f, x - w / 2 - i * 5 + 2, y + 1 + i * 8, x + w / 2 + i * 5 - 2, y + 1 + i * 8).Fill(Crag.Shine); } }
        Prop("mount_cliff", -104, -196, 104, 40, c =>
        {
            c.Blob(-92, 26, -96, -40, -78, -118, -40, -150, 8, -164, 52, -146, 86, -104, 96, -30, 90, 28, 30, 36, -40, 34).Shade(Crag, 0.45f, true, 0.3f, 0.58f);
            c.Poly(-66, -120, -40, -150, 8, -164, 52, -146, 74, -118, 22, -126, -18, -114).Within().Fill(Crag.Lite); foreach (var (x, y, u, v) in new[] { (-58f, -104f, -70f, 20f), (-20f, -112f, -10f, 26f), (26f, -122f, 40f, 10f), (64f, -104f, 60f, 26f) }) { c.Stroke(4, 2, x, y, (x + u) / 2 + 7, (y + v) / 2, u, v).Within().Fill(Crag.Line); c.Stroke(2, 1, x + 5, y + 4, (x + u) / 2 + 12, (y + v) / 2, u + 5, v).Within().Fill(Crag.Shine); }
            foreach (float y in new[] { -66f, -20f }) c.Stroke(3, 2, -84, y, -40, y + 9, 10, y - 4, 82, y + 7).Within().Fill(Crag.Dark); for (int i = 0; i < 9; i++) { float x = -70 + i * 18; c.Stroke(3, 1, x, -146 + Math.Abs(i - 4) * 7, x + i % 3 * 4 - 4, -118 + i % 4 * 9).Fill(i % 2 == 0 ? Mosses[1] : Mosses[2]); } Mossy(c, -4, -144, 62, 16, 4); Mossy(c, -50, 20, 34, 12, 9);
            c.Stroke(5, 3, 52, -150, 60, -176, 54, -190).Shade(OldWood, 0.2f, true); foreach (var (x, y) in new[] { (44f, -178f), (62f, -184f) }) c.Oval(x, y, 20, 10).Shade(PineDark, 0.7f, true);
        }, 0);
        Prop("mount_pine", -96, -268, 96, 24, c =>
        {
            c.Stroke(22, 8, 0, 10, 8, -60, -6, -130, 10, -190, 6, -230).Shade(OldWood, 0.2f, true, 0.26f, 0.6f); foreach (float x in new[] { -24f, 18f }) c.Stroke(9, 3, x * 0.3f, 4, x, 15).Shade(OldWood, 0.1f, true); c.Stroke(9, 4, 4, -90, -40, -112).Shade(OldWood, 0.2f, true); c.Stroke(8, 4, 0, -140, 44, -156).Shade(OldWood, 0.2f, true); Grain(c, OldWood, 13, -12, 14, -170, 0, 5);
            Needle(c, -46, -116, 42, 22, 1); Needle(c, 46, -152, 42, 22, 2); Needle(c, -26, -182, 46, 23, 3); Needle(c, 26, -214, 42, 22, 4); Needle(c, -2, -244, 32, 18, 5);
        }, 38);
        Prop("mount_rock", -56, -80, 56, 24, c => { c.Blob(-44, 14, -46, -20, -24, -58, 8, -68, 34, -44, 48, -6, 40, 16, 0, 22).Shade(CragWarm, 0.5f, true, 0.3f, 0.58f); c.Poly(-24, -58, 8, -68, 18, -44, -10, -36).Within().Fill(CragWarm.Lite); c.Stroke(3, 2, 18, -42, 10, -14, 18, 16).Within().Fill(CragWarm.Line); Mossy(c, -14, -54, 22, 9, 3); Mossy(c, 24, 8, 20, 9, 6); }, 40);
        Prop("mount_bamboo", -72, -236, 72, 20, c =>
        {
            var q = new Random(17); for (int i = 0; i < 9; i++)
            {
                float x = -40 + i * 10 + q.Next(-3, 4), top = -150 - q.Next(70), lean = (i - 4) * 4; Ramp k = i % 3 == 0 ? Culm.Darker(0.18f) : Culm; c.Stroke(7, 4, x, 8 - i % 3 * 5, x + lean * 0.4f, top / 2, x + lean, top).Shade(k, 0.2f, true, 0.3f, 0.62f);
                for (float y = -12; y > top + 10; y -= 24) c.Stroke(1.6f, 1.6f, x + lean * y / top - 4, y, x + lean * y / top + 4, y).Within().Fill(k.Line);
                for (int n = 0; n < 7; n++) { float y = top + n * 13, s = n % 2 == 0 ? 1 : -1, fx = x + lean * y / top; c.Poly(fx, y, fx + s * 14, y - 3 + n % 3 * 3, fx + s * 27, y + 8, fx + s * 12, y + 4).Shade(n % 3 == 0 ? PineLite : Leaf, 0.4f); }
            }
            Mossy(c, 0, 6, 46, 9, 8);
        }, 40);
        Prop("mount_fern", -50, -58, 50, 16, c => { for (int i = 0; i < 11; i++) { double a = Math.PI * (0.06 + 0.088 * i); float x = (float)Math.Cos(a), y = (float)-Math.Sin(a); c.Stroke(4, 1.6f, 0, 4, x * 24, y * 34 + 2, x * 42, y * 38 + 12).Shade(i % 2 == 0 ? Leaf : PineLite, 0.4f, true); for (int n = 1; n < 6; n++) { float t = n / 6f; c.Stroke(2, 1, x * 42 * t, y * 40 * t + 6 * t * t, x * 42 * t + 5, y * 40 * t + 6 * t * t + 6).Fill(Leaf.Lite); } } }, 30);
        Prop("mount_lantern", -36, -146, 36, 22, c =>
        {
            c.Poly(-28, 14, -24, 0, 24, 0, 28, 14, 0, 18).Shade(Crag, 0.3f, true); c.Poly(-11, 2, -9, -66, 9, -66, 11, 2).Shade(Crag, 0.2f, true, 0.3f, 0.6f); c.Poly(-22, -66, 22, -66, 16, -80, -16, -80).Shade(Crag, 0.3f, true); c.Box(-16, -108, 32, 30).Shade(Crag, 0.2f, true); c.Box(-9, -103, 18, 21).Fill(0xFFE8A8);
            c.Box(-1, -103, 2, 21).Fill(Crag.Dark); c.Poly(-34, -106, -14, -128, 14, -128, 34, -106, 0, -101).Shade(HouseTile, 0.3f, true); c.Oval(0, -133, 6, 7).Shade(Crag, 0.6f, true); Mossy(c, -8, -118, 14, 7, 2); Mossy(c, 12, 10, 16, 6, 4);
        }, 26, "lit", true, c => Halo(c, 0, -92, 26, 0xFFC070));
        Prop("mount_pillar", -62, -330, 62, 26, c =>
        {
            c.Blob(-46, 18, -42, -10, 0, -16, 42, -10, 46, 18, 0, 24).Shade(Crag.Darker(0.12f), 0.4f, true); c.Poly(-26, 4, -23, -262, 23, -262, 26, 4, 0, 9).Shade(Crag, 0.2f, true, 0.28f, 0.6f);
            c.Box(-15, -226, 30, 172).Within().Fill(Crag.Dark); for (int i = 0; i < 4; i++) { float y = -216 + i * 42; c.Stroke(3, 3, -8, y, 8, y + 1).Within().Fill(0xB8503E); c.Stroke(3, 3, 0, y - 5, 0, y + 24).Within().Fill(0xB8503E); c.Stroke(3, 3, -9, y + 14, 9, y + 12).Within().Fill(0xB8503E); c.Stroke(2, 2, -8, y + 26, -2, y + 18).Within().Fill(0xB8503E); }
            c.Box(-38, -278, 76, 17).Shade(Crag, 0.3f, true); Tiled(c, -52, 52, -276, -312, 20, HouseTile); c.Oval(0, -316, 7, 8).Shade(Crag, 0.7f, true); c.Stroke(3, 2, -20, -190, -10, -140, -18, -90).Within().Fill(Crag.Line); Mossy(c, -16, -30, 16, 30, 6); Mossy(c, 14, -262, 20, 12, 2);
            c.Stroke(4, 2, 24, -250, 34, -214, 27, -178, 33, -150).Shade(Leaf, 0.3f); foreach (var (x, y) in new[] { (32f, -226f), (28f, -196f), (33f, -168f) }) c.Oval(x + 3, y, 7, 5).Shade(Leaf, 0.6f, true);
        }, 0);
        Prop("mount_spring", -128, -176, 128, 68, c =>
        {
            c.Blob(-104, 20, -112, -46, -76, -118, -20, -150, 40, -146, 92, -104, 110, -36, 104, 22, 40, 50, -50, 50).Shade(Crag, 0.45f, true, 0.3f, 0.6f); foreach (float x in new[] { -64f, 58f }) c.Stroke(4, 2, x, -112, x * 1.2f, -50, x, 10).Within().Fill(Crag.Line);
            c.Poly(-20, -128, 18, -130, 26, -20, -28, -20).Fill(0x9CD4DC); for (int i = 0; i < 6; i++) c.Stroke(3, 2, -14 + i * 6, -124 + i % 2 * 8, -18 + i * 8, -26).Fill(i % 2 == 0 ? 0xE8F8F8u | 0xFF000000 : 0xFF6CB0C0);
            c.Oval(0, 14, 88, 40).Shade(Crag.Darker(0.15f), 0.3f, true); c.Oval(0, 10, 76, 31).Shade(Ramp.Of(0x4E9AA8), 0.2f, false, 0.2f, 0.8f); c.Oval(-2, -12, 36, 9).Fill(0xFFF0FCFC); foreach (var (x, y, w) in new[] { (-34f, 12f, 20f), (30f, 18f, 24f), (-4f, 28f, 26f) }) c.Stroke(2, 2, x - w, y, x, y + 3, x + w, y).Fill(0xFFA8DCE0);
            c.Stroke(9, 8, 44, -70, 96, -52).Shade(Culm, 0.3f, true); c.Stroke(4, 3, 96, -48, 100, 18).Fill(0xFFD0F0F0); foreach (var (x, y) in new[] { (-92f, 34f), (86f, 38f) }) c.Oval(x, y, 20, 13).Shade(CragWarm, 0.5f, true); Mossy(c, -40, -130, 40, 15, 3); Mossy(c, 70, -98, 26, 15, 5); Mossy(c, -60, 42, 40, 9, 8);
        }, 0);
        Prop("mount_terrace", -122, -104, 122, 46, c =>
        {
            c.Poly(-108, 32, -112, -6, 112, -10, 108, 30, 0, 38).Shade(CragWarm, 0.3f, true); for (int row = 0; row < 2; row++) for (int i = 0; i < 7; i++) c.Blob(-104 + i * 30 + row * 12, 2 + row * 16, -98 + i * 30 + row * 12, -6 + row * 16, -80 + i * 30 + row * 12, -5 + row * 16, -77 + i * 30 + row * 12, 8 + row * 16).Within().Shade(i % 2 == 0 ? CragWarm : Crag, 0.4f, true);
            c.Poly(-108, -4, -100, -38, 100, -42, 108, -8, 0, -2).Shade(Loam, 0.2f, true); var q = new Random(9); for (int row = 0; row < 3; row++) for (int i = 0; i < 15; i++) { float x = -92 + i * 13 + row * 4, y = -32 + row * 11, h = 24 + q.Next(14); c.Stroke(3, 1.4f, x, y, x + 2, y - h * 0.6f, x + 8, y - h).Fill(i % 3 == 0 ? Culm.Lite : Culm.Base); c.Stroke(3, 2, x + 8, y - h, x + 13, y - h + 9).Fill(Straw.Lite); }
            c.Stroke(5, 4, 84, -4, 88, -78).Shade(Wood, 0, true); c.Stroke(4, 4, 70, -62, 104, -66).Shade(Wood, 0, true); c.Poly(74, -60, 100, -62, 96, -32, 78, -32).Shade(Cloth, 0.2f, true); c.Oval(87, -84, 11, 10).Shade(Straw, 0.6f, true); c.Poly(72, -86, 88, -102, 104, -88).Shade(Straw, 0.3f, true); Mossy(c, -60, 28, 36, 8, 4);
        }, 0);
        Prop("mount_rack", -84, -136, 84, 24, c =>
        {
            foreach (int m in new[] { -1, 1 }) { c.Stroke(9, 8, m * 60, 12, m * 56, -108).Shade(OldWood, 0.1f, true); c.Stroke(7, 6, m * 74, 16, m * 44, 14).Shade(OldWood, 0.1f, true); } foreach (float y in new[] { -96f, -34f }) c.Box(-66, y, 132, 9).Shade(Wood, 0.2f, true);
            for (int i = 0; i < 6; i++) { if (i == 3) continue; float x = -46 + i * 18; c.Stroke(6, 4, x, 2, x + 5, -118).Shade(i % 2 == 0 ? Wood : PaleWood, 0.3f, true); c.Stroke(8, 8, x - 4, -20, x + 6, -21).Fill(Rope.Base); } c.Stroke(3, 3, 8, -90, 10, -76).Fill(0xB93A3E); // one place is empty
        }, 58);
        Prop("mount_dummy", -62, -168, 62, 22, c =>
        {
            c.Stroke(17, 15, 0, 10, 0, -120).Shade(OldWood, 0.2f, true); Grain(c, OldWood, 12, -7, 7, -118, 6, 8); c.Blob(-20, -120, -22, -142, 0, -158, 22, -142, 20, -120, 0, -112).Shade(Straw, 0.5f, true); c.Stroke(10, 8, -48, -86, 48, -94).Shade(Wood, 0.3f, true); c.Stroke(8, 7, 0, -44, 36, -30).Shade(Wood, 0.3f, true);
            c.Blob(-23, -50, -26, -102, 26, -104, 24, -48, 0, -42).Shade(Straw, 0.4f, true); foreach (float y in new[] { -96f, -76f, -56f }) c.Stroke(4, 4, -25, y, 25, y - 3).Within().Fill(Rope.Dark); for (int i = 0; i < 7; i++) c.Stroke(2.4f, 1.4f, -14 + i * 4, -92 + i * 6 % 30, -4 + i * 4, -84 + i * 6 % 30).Within().Fill(0x5A3E38); c.Oval(0, -76, 6, 6).Within().Fill(0xB8503E); Mossy(c, 0, 8, 12, 6, 3);
        }, 30);
        void House(PixelCanvas c, float half, float top, float ridge, float slope, Ramp wall, Ramp post, int posts)
        {
            c.Box(-half - 12, 10, half * 2 + 24, 18).Shade(Crag, 0.2f, true); Walls(c, -half, half, top, 14, wall, (int)half); for (int i = 0; i < posts; i++) { float x = -half + 6 + (half * 2 - 12) * i / (posts - 1); c.Stroke(11, 11, x, top - 4, x, 20).Shade(post, 0, true); }
            Tiled(c, -half - 34, half + 34, top + 4, ridge, slope, HouseTile);
        }
        Prop("mount_dorm", -172, -216, 172, 62, c => // one long house, a row of doors, and shoes before every one
        {
            House(c, 132, -88, -156, 46, Lime, OldRed, 5); for (int i = 0; i < 4; i++) { float x = -106 + i * 64; c.Box(x - 17, -66, 38, 80).Shade(OldWood, 0.1f, true); c.Box(x - 11, -58, 26, 34).Fill(i == 2 ? 0xF0C878 : 0x4A4456); for (int k = 0; k < 3; k++) c.Box(x - 5 + k * 8, -58, 2, 34).Fill(OldWood.Dark); }
            for (int i = 0; i < 9; i++) foreach (int m in new[] { 0, 1 }) c.Oval(-112 + i * 27 + m * 9, 33 + i % 2 * 2, 4, 6).Shade(Straw, 0.5f, true); c.Stroke(2, 2, 60, -78, 124, -76).Fill(Rope.Base); foreach (float x in new[] { 74f, 100f }) c.Poly(x, -77, x + 18, -76, x + 16, -50, x + 2, -48).Shade(x < 90 ? Cloth : Ramp.Of(0x7E9AB4), 0.2f, true); Mossy(c, -90, -146, 40, 12, 7); Mossy(c, 60, -120, 30, 10, 5);
        });
        Prop("mount_kitchen", -126, -232, 126, 54, c =>
        {
            House(c, 88, -78, -136, 38, Ramp.Of(0xC8B49A), OldWood, 3); c.Box(-70, -58, 66, 74).Fill(0x33283A); c.Blob(-60, 14, -58, -22, -20, -22, -14, 14).Shade(StreetBrick, 0.3f, true); c.Oval(-37, 2, 9, 9).Fill(0xF08A34); c.Oval(-37, 4, 5, 5).Fill(0xFFE08A); c.Oval(-38, -25, 21, 8).Shade(Iron, 0.5f, true); c.Oval(-38, -27, 15, 4).Fill(0xF0E6D0);
            c.Box(44, -58, 28, 28).Shade(OldWood, 0.1f, true); c.Box(48, -54, 20, 20).Fill(0xF0C878); c.Box(48, -176, 22, 52).Shade(StreetBrick, 0.2f, true); foreach (var (x, y, r) in new[] { (60f, -188f, 11f), (70f, -204f, 14f), (62f, -220f, 10f) }) c.Oval(x, y, r, r * 0.8f).Fill((px, py, old) => old >> 24 != 0 ? old : 0xB0D8D8E4);
            foreach (var (x, r) in new[] { (88f, 17f), (112f, 13f) }) { c.Blob(x - r, 26, x - r, 4, x - r * 0.5f, -8, x + r * 0.5f, -8, x + r, 4, x + r, 26, x, 32).Shade(FiredDark, 0.6f, true); c.Oval(x, -8, r * 0.6f, 4).Fill(FiredDark.Line); } for (int i = 0; i < 4; i++) c.Oval(-98 + i * 9, 24 - i % 2 * 8, 8, 6).Shade(OldWood, 0.4f, true);
        }, 0, "lit", true, c => Halo(c, -37, 2, 30, 0xFF9A48));
        Prop("mount_library", -166, -290, 166, 62, c =>
        {
            House(c, 116, -90, -148, 42, Lime, OldRed, 4); c.Box(-28, -72, 56, 86).Shade(OldWood, 0.1f, true); c.Stroke(2, 2, 0, -70, 0, 12).Within().Fill(OldWood.Line); foreach (float x in new[] { -92f, 50f }) Window(c, x, -66, 42, 42, x < 0);
            Walls(c, -70, 70, -196, -142, Lime, 31); foreach (float x in new[] { -54f, -18f, 18f }) { c.Box(x, -186, 34, 34).Fill(0x33283A); for (int k = 0; k < 6; k++) c.Box(x + 2 + k * 5, -178 + k % 3 * 3, 4, 24 - k % 3 * 3).Fill(new[] { 0xC8B088, 0x7E8EA8, 0xB0705A }[k % 3]); } Tiled(c, -104, 104, -192, -244, 34, HouseTile); c.Oval(0, -252, 8, 9).Shade(Brass, 0.6f, true); Steps3(c, 0, 28, 64);
            c.Box(-22, -100, 44, 18).Shade(Ramp.Of(0x3E4A6E), 0.1f, true); foreach (float x in new[] { -10f, 2f }) { c.Stroke(2, 2, x, -96, x + 8, -96).Fill(Brass.Lite); c.Stroke(2, 2, x + 4, -97, x + 4, -87).Fill(Brass.Lite); } Mossy(c, -80, -140, 30, 11, 3); Mossy(c, 40, -236, 30, 9, 6);
        });
        Prop("mount_hall", -216, -366, 216, 82, c =>
        {
            c.Box(-172, 16, 344, 26).Shade(Crag, 0.2f, true); House(c, 152, -112, -190, 54, Lime, OldRed, 6); for (int i = 0; i < 3; i++) { float x = -58 + i * 58; c.Box(x - 24, -96, 48, 112).Shade(Ramp.Of(0x7E4A44), 0.1f, true); c.Box(x - 18, -88, 36, 52).Fill(i == 1 ? 0xF8D890 : 0xE8B870); for (int k = 0; k < 4; k++) { c.Box(x - 12 + k * 8, -88, 2, 52).Fill(0x5A3A3A); if (k < 3) c.Box(x - 18, -76 + k * 14, 36, 2).Fill(0x5A3A3A); } c.Box(x - 18, -28, 36, 34).Fill(0x6A3E3A); }
            foreach (float x in new[] { -136f, 104f }) Window(c, x, -84, 34, 46); Walls(c, -92, 92, -252, -184, Lime, 33); foreach (float x in new[] { -76f, 52f }) Window(c, x, -238, 26, 34); c.Box(-46, -246, 92, 46).Shade(Ramp.Of(0x34406A), 0.1f, true); c.Box(-46, -246, 92, 4).Fill(Brass.Base); c.Box(-46, -204, 92, 4).Fill(Brass.Base);
            Tiled(c, -140, 140, -248, -318, 48, HouseTile); foreach (int m in new[] { -1, 1 }) { c.Stroke(8, 3, m * 88, -320, m * 100, -338, m * 90, -348).Shade(Brass, 0.4f, true); Lantern(c, m * 86, -64, 13, 0xD8503E); } c.Oval(0, -326, 10, 11).Shade(Brass, 0.6f, true); Steps3(c, 0, 40, 118); Mossy(c, -120, -180, 44, 14, 3); Mossy(c, 96, -300, 34, 12, 5); Mossy(c, -150, 34, 28, 10, 8);
        });
        Prop("mount_belltower", -132, -332, 132, 60, c => // open on every side, so that everybody hears
        {
            c.Box(-92, 12, 184, 24).Shade(Crag, 0.2f, true); foreach (int m in new[] { -1, 1 }) { c.Stroke(13, 11, m * 48, 0, m * 42, -196).Shade(OldRed.Darker(0.25f), 0.1f, true); c.Stroke(17, 14, m * 76, 22, m * 66, -200).Shade(OldRed, 0.1f, true); } c.Box(-78, -206, 156, 13).Shade(OldRed, 0.2f, true);
            c.Stroke(7, 7, 0, -196, 0, -170).Shade(Iron, 0.4f, true); c.Blob(-15, -172, 15, -172, 30, -150, 36, -96, 48, -58, 0, -48, -48, -58, -36, -96, -30, -150).Shade(Bronze, 0.6f, true, 0.3f, 0.58f, true); foreach (float y in new[] { -142f, -104f, -70f }) c.Stroke(3, 3, -48, y, 0, y + 5, 48, y).Within().Fill(Bronze.Line); for (int i = 0; i < 8; i++) c.Oval(-24 + i % 4 * 16, -130 + i / 4 * 12, 3, 3).Within().Fill(Bronze.Shine); Mossy(c, -20, -60, 18, 8, 5);
            Tiled(c, -112, 112, -204, -270, 40, HouseTile); c.Oval(0, -280, 9, 11).Shade(Brass, 0.6f, true); c.Stroke(3, 3, 58, -190, 62, -90, 56, -20).Shade(Rope, 0.2f, true); c.Stroke(5, 5, 56, -22, 57, -8).Shade(Scarlet, 0.2f, true); Steps3(c, 0, 34, 70); Mossy(c, -60, -250, 26, 10, 2);
        });
        Prop("mount_shrine", -138, -218, 138, 58, c =>
        {
            House(c, 96, -86, -150, 40, Ramp.Of(0xCFC6BE), Ramp.Of(0x5E4E5A), 4); c.Box(-62, -68, 124, 82).Fill(0x2A2438); for (int row = 0; row < 3; row++) for (int i = 0; i < 9; i++) { c.Box(-54 + i * 12.4f, -58 + row * 22, 8, 16).Shade(OldRed.Darker(0.1f), 0.2f); c.Box(-52 + i * 12.4f, -55 + row * 22, 4, 10).Fill(0xE8D8A8); }
            c.Box(-40, 6, 80, 12).Shade(OldWood, 0.2f, true); c.Blob(-12, 6, -14, -8, 14, -8, 12, 6).Shade(Bronze, 0.5f, true); foreach (float x in new[] { -5f, 0f, 5f }) { c.Stroke(1.6f, 1.6f, x, -8, x, -24).Fill(0xB8503E); c.Dot(x, -25, 0xFFFFC870); } c.Stroke(2, 5, 0, -28, 6, -46, -2, -64).Fill((x, y, old) => Ink.Mix(old, 0xFFD8D8E8, 0.3f)); foreach (int m in new[] { -1, 1 }) c.Stroke(6, 5, m * 30, 6, m * 30, -10).Shade(Cloth, 0.2f, true);
            c.Box(-34, -104, 68, 18).Shade(Ramp.Of(0x34304A), 0.1f, true); for (int i = 0; i < 3; i++) c.Stroke(2, 2, -20 + i * 18, -99, -12 + i * 18, -91).Fill(0xE8E0D0); Steps3(c, 0, 28, 62);
        });
        // Out on the plain: the foot of the steps, and the first ten of them going up into the haze.
        Prop("mount_stair", -116, -258, 116, 36, c =>
        {
            c.Blob(-104, 24, -108, -60, -88, -150, -60, -206, 58, -210, 90, -150, 108, -58, 102, 24, 0, 32).Shade(Crag, 0.4f, true, 0.3f, 0.6f); for (int i = 0; i < 11; i++) { float y = 14 - i * 20, w = 58 - i * 3.2f; c.Poly(-w, y + 8, -w + 3, y - 11, w - 3, y - 11, w, y + 8).Shade(i % 3 == 1 ? CragWarm : Ramp.Of(0xB0AAA8), 0.2f, true); c.Stroke(2, 2, -w + 4, y - 10, 0, y - 8, w - 4, y - 10).Within().Fill(Crag.Shine); c.Stroke(3, 3, -w, y + 7, w, y + 7).Within().Fill(Crag.Line); }
            foreach (int m in new[] { -1, 1 }) { c.Blob(m * 58, 24, m * 60, -30, m * 72, -46, m * 88, -30, m * 90, 24).Shade(Crag, 0.4f, true); c.Oval(m * 74, -50, 14, 13).Shade(CragWarm, 0.6f, true); } Mossy(c, -80, -120, 24, 40, 4); Mossy(c, 82, -90, 20, 34, 6); Mossy(c, -20, 14, 30, 6, 8); c.Stroke(5, 3, 70, -196, 82, -226, 74, -246).Shade(OldWood, 0.2f, true); foreach (var (x, y) in new[] { (60f, -232f), (86f, -240f) }) c.Oval(x, y, 24, 12).Shade(PineDark, 0.7f, true);
        });
    }

    static void MountThings()
    {
        void Ward(string name, int rgb, Action<PixelCanvas> sign) => Prop(name, -40, -104, 40, 20, c =>
        {
            Ramp k = rgb == 0 ? Crag : CragWarm; c.Blob(-32, 12, -28, -6, 28, -6, 32, 12, 0, 16).Shade(Crag.Darker(0.15f), 0.4f, true); c.Poly(-20, 2, -23, -66, -8, -92, 14, -88, 23, -62, 20, 2, 0, 6).Shade(k, 0.3f, true, 0.3f, 0.6f); c.Oval(0, -44, 14, 17).Within().Fill(k.Dark); sign(c); Mossy(c, -8, -2, 18, 7, 3);
        }, 28, "lit", true, rgb == 0 ? null : (Action<PixelCanvas>)(c => Halo(c, 0, -44, 26, rgb)));
        Ward("mount_wardstone", 0, c => { c.Stroke(2, 2, -7, -52, 7, -36).Within().Fill(Crag.Line); c.Stroke(2, 2, 6, -54, -6, -34).Within().Fill(Crag.Line); });
        Ward("mount_wardstone_root", 0x7AD88A, c => { c.Stroke(4, 2, 0, -58, 0, -40, -8, -30).Fill(0xFF8AF09A); c.Stroke(3, 2, 0, -44, 8, -30).Fill(0xFF8AF09A); c.Stroke(3, 2, 0, -52, -8, -46).Fill(0xFF8AF09A); });
        Ward("mount_wardstone_thunder", 0xB0A8FF, c => c.Stroke(4, 2, 5, -59, -5, -45, 4, -43, -4, -29).Fill(0xFFF0ECFF));
        Ward("mount_wardstone_mirror", 0x8AE0F0, c => { c.Oval(0, -44, 10, 12).Fill(0xFFC8F4FA); c.Stroke(2, 2, -5, -46, 2, -54).Fill(0xFFFFFFFF); });
        Prop("foe_gibbon", -92, -150, 92, 18, c => // all arms, and it does not hurry until it does
        {
            Ramp fur = Ramp.Of(0x54546E), face = Ramp.Of(0xD8C0A8); c.Stroke(20, 11, 26, -84, 66, -112, 74, -50, 60, 2).Shade(fur.Darker(0.18f), 0.3f, true); c.Stroke(16, 10, 18, -30, 34, -10, 26, 8).Shade(fur.Darker(0.18f), 0.3f, true); c.Blob(-34, -18, -40, -74, -12, -104, 26, -98, 36, -58, 26, -14, -4, -6).Shade(fur, 0.6f, true, 0.3f, 0.6f); c.Stroke(17, 11, -14, -26, -30, -12, -24, 9).Shade(fur, 0.4f, true);
            c.Stroke(21, 11, -22, -84, -70, -92, -84, -36, -72, 4).Shade(fur, 0.4f, true); foreach (var (x, y) in new[] { (-72f, 4f), (60f, 4f) }) for (int i = 0; i < 3; i++) c.Stroke(4, 2, x - 5 + i * 5, y - 2, x - 9 + i * 6, y + 10).Fill(face.Dark); c.Blob(-44, -108, -36, -136, -8, -146, 18, -132, 22, -108, 4, -92, -28, -92).Shade(fur, 0.6f, true); c.Blob(-34, -108, -30, -124, -12, -126, 2, -120, 4, -106, -12, -96).Shade(face, 0.4f, true);
            foreach (float x in new[] { -24f, -7f }) { c.Oval(x, -114, 4, 4).Fill(0xFFF0C84A); c.Oval(x - 1, -114, 1.6f, 3).Fill(0xFF1E1A28); } c.Stroke(2, 2, -23, -102, -14, -100, -4, -103).Fill(face.Line); for (int i = 0; i < 24; i++) { float x = -32 + i * 37 % 62, y = -92 + i * 23 % 72; c.Stroke(2, 1, x, y, x - 3, y + 8).Within().Fill(i % 3 == 0 ? fur.Lite : fur.Dark); } c.Stroke(5, 5, -30, -80, 0, -72, 30, -82).Shade(Rope, 0.3f, true); c.Oval(-4, -66, 7, 8).Shade(Bronze, 0.6f, true);
        }, 44);
    }

    static void MountItems()
    {
        Item("weapon_trainingsword", c => { c.Set(0, 0, -45); c.Poly(-40, -6, 40, -7, 54, 0, 40, 7, -40, 6).Shade(Ramp.Of(0xD8AE70), 0.3f); for (int i = 0; i < 11; i++) c.Stroke(2, 1.4f, -14 + i * 5.4f, -6, -14 + i * 5.4f, 0).Within().Fill(0x6E4830); c.Stroke(14, 14, -50, 0, -26, 0).Shade(Ramp.Of(0x8E5A48), 0.6f); for (int i = 0; i < 4; i++) c.Stroke(2, 2, -48 + i * 7, -6, -43 + i * 7, 6).Within().Fill(0x5A3430); });
        Item("weapon_carrypole", c => { c.Set(0, 0, -38); c.Stroke(11, 11, -50, 4, -20, -3, 20, -3, 50, 4).Shade(Iron, 0.6f); c.Stroke(13, 13, -10, -3, 10, -3).Shade(Scarlet, 0.5f); foreach (int m in new[] { -1, 1 }) { c.Stroke(12, 12, m * 41, 1, m * 45, 2).Shade(Rope, 0.4f); c.Stroke(5, 4, m * 43, 7, m * 43, 19, m * 34, 26, m * 27, 18).Shade(Iron.Darker(0.1f), 0.4f); } });
        Item("weapon_pestle", c => { c.Set(0, 0, -45); c.Stroke(9, 9, -56, 0, 14, 0).Shade(Wood, 0.6f); c.Blob(4, -17, 38, -21, 47, -11, 47, 12, 38, 22, 4, 17).Shade(Crag, 0.6f); c.Stroke(4, 4, 39, -18, 43, 0, 39, 19).Fill(Crag.Shine); foreach (float x in new[] { 10f, 19f }) c.Stroke(5, 5, x, -17, x, 17).Shade(Rope, 0.3f); c.Stroke(12, 12, -40, 0, -24, 0).Shade(Cloth, 0.4f); });
        Item("head_novicecap", c => { c.Blob(-42, 20, -34, -28, 30, -38, 44, 14, 0, 28).Shade(Ramp.Of(0x7E8EA8), 0.5f); c.Stroke(12, 12, -42, 20, 0, 27, 44, 14).Shade(Cloth, 0.3f); foreach (float x in new[] { -8f, 2f, 12f }) c.Stroke(3, 3, x, -6, x + 5, 6).Fill(0xC8302E); c.Dot(-20, -10, 0xFF3E4A60); c.Dot(-14, -8, 0xFF3E4A60); });
        Item("head_nightwatch", c => { c.Blob(-40, 8, -34, -30, 4, -42, 38, -24, 40, 6, 0, 18).Shade(Ramp.Of(0x34384E), 0.6f); c.Poly(30, -2, 54, 14, 44, 34, 24, 10).Shade(Ramp.Of(0x34384E), 0.3f); c.Poly(26, 2, 32, 40, 14, 42, 18, 8).Shade(Ramp.Of(0x2C3044), 0.3f); c.Stroke(4, 4, -38, 0, 0, 8, 38, -2).Within().Fill(0xC8924E); c.Stroke(2, 2, -14, -22, -4, -10).Fill(0xE8D8A8); c.Stroke(2, 2, -4, -22, -14, -10).Fill(0xE8D8A8); });
        Item("robe_hundredpatch", c => { int[] rag = { 0x5E8AA0, 0xE0B868, 0x7A9A62, 0xC8606A, 0xE6DCC4, 0x7E6A9A }; c.Poly(-22, -46, 22, -46, 50, -18, 42, 6, 28, -6, 34, 46, -34, 46, -28, -6, -42, 6, -50, -18).Shade(Ramp.Of(0x7E8A7A), 0.4f); for (int i = 0; i < 26; i++) { float x = -48 + i * 23 % 94, y = -42 + i * 17 % 84; c.Box(x, y, 12, 11).Within().Fill(rag[i % 6]); c.Stroke(1, 1, x, y, x + 12, y).Within().Fill(0x3A3440); } c.Poly(-9, -46, 9, -46, 0, -22).Fill(0xE0D6BC); c.Stroke(6, 6, -29, 2, 29, 2).Within().Fill(0x8A5A44); });
        Item("robe_sonmon", c => { uint[] five = { 0xB8803E, 0x6E7EB0, 0xA84E44, 0xE8E0CC, 0x5E8E6A }; c.Poly(-22, -46, 22, -46, 51, -20, 44, 14, 28, 2, 36, 48, -36, 48, -28, 2, -44, 14, -51, -20).Shade(Ramp.Of(0x4A6E8E), 0.4f); for (int i = 0; i < 5; i++) { float x = -33 + i * 13.4f; c.Poly(x + 3, 6, x + 13, 6, x + 13.6f, 48, x, 48).Within().Shade(Ramp.Of((int)five[i]), 0.2f); } c.Poly(-10, -46, 10, -46, 0, -18).Fill(0xF4EEDC); c.Stroke(8, 8, -28, 2, 28, 2).Shade(Ramp.Of(0xC2543E), 0.3f); c.Stroke(3, 2, 4, 4, 8, 20).Fill(Brass.Lite); });
        Item("hands_bellrope", c => { c.Blob(-26, 44, -24, 4, -30, -14, -18, -18, -14, -4, -13, -38, -5, -42, -1, -10, 4, -44, 12, -42, 12, -8, 19, -34, 26, -30, 22, 8, 24, 44).Shade(Ramp.Of(0x8A5A48), 0.5f); c.Stroke(9, 7, -18, 14, 2, 4, 21, -4).Within().Fill(0x3E2A2E); c.Stroke(3, 2, -16, 12, 2, 2, 20, -6).Within().Fill(0xE8B878); c.Stroke(5, 5, -25, 36, 24, 36).Shade(Rope, 0.2f); });
        Item("ring_lamphook", c => { Hoop(c, Iron, 9, 0, 14, 27, 26); c.Stroke(6, 5, 0, -12, 2, -30, 16, -42, 28, -32, 22, -22).Shade(Iron, 0.5f); c.Oval(-16, -30, 9, 10).Shade(Ramp.Of(0xF0A048), 0.8f); c.Oval(-16, -30, 4, 5).Fill(0xFFF0B8); });
        Item("charm_inkstone", c => { c.Poly(-32, -40, 22, -40, 32, -28, 32, 44, -32, 44).Shade(Ramp.Of(0x4A4660), 0.4f); c.Oval(-2, 10, 21, 24).Within().Fill(0x26243A); c.Oval(-4, 4, 14, 14).Within().Fill(0x1A182A); c.Oval(0, -26, 14, 6).Within().Fill(0x26243A); c.Poly(18, -42, 34, -42, 34, -24).Erase(); c.Stroke(2, 2, -12, 0, 4, 0).Fill(0x8A86A8); c.Stroke(2, 2, -4, -6, -4, 14).Fill(0x8A86A8); c.Stroke(2, 2, -10, 14, 4, 12).Fill(0x8A86A8); });
        Item("belt_ricebag", c => { c.Stroke(9, 9, -54, -20, 0, -6, 54, -20).Shade(Ramp.Of(0x8A6E4A), 0.4f); foreach (var (x, y) in new[] { (-32f, 12f), (2f, 20f), (35f, 11f) }) { c.Blob(x - 6, y - 18, x + 6, y - 18, x + 16, y + 6, x + 8, y + 20, x - 8, y + 20, x - 16, y + 6).Shade(Cloth, 0.6f); c.Stroke(4, 4, x - 8, y - 14, x + 8, y - 14).Fill(0xB8503E); } foreach (var (x, y) in new[] { (14f, 42f), (20f, 46f), (8f, 46f) }) c.Oval(x, y, 3, 2).Fill(0xFFF8E8); });
        Item("feet_thirtysix", c => { foreach (int m in new[] { -1, 1 }) { c.Set(m * 20, 0, m * 6); c.Blob(-14, 38, -16, -8, -10, -38, 10, -38, 15, -8, 13, 38, 0, 44).Shade(Ramp.Of(0xE8C868), 0.5f); for (int i = 0; i < 9; i++) c.Stroke(2, 1.6f, -14, 34 - i * 9, 0, 37 - i * 9, 14, 33 - i * 9).Within().Fill(i % 2 == 0 ? Straw.Dark : Straw.Shine); c.Stroke(5, 4, -12, 8, 0, -20, 12, 8).Shade(OldWood, 0.3f); c.Reset(); } });
        Item("belt_oldmaster", c => { c.Stroke(13, 13, -50, -28, -20, -8, 20, -8, 50, -28).Shade(Ramp.Of(0x3A2C30), 0.6f); c.Oval(0, -6, 13, 12).Shade(Bronze, 0.6f); c.Oval(0, -6, 6, 5).Fill(0x3A2C30); foreach (var (x, u, n) in new[] { (-6f, -18f, 9), (8f, 14f, 7) }) { c.Stroke(4, 4, x, 6, u, 48).Shade(Rope, 0.2f); for (int i = 0; i < n; i++) { float t = (i + 0.5f) / n; c.Oval(x + (u - x) * t, 6 + 42 * t, 4, 2.6f).Fill(i % 2 == 0 ? Rope.Lite : Rope.Base); } } });
    }

    // ---- to look at ----

    /// <summary>at: a landmark, "stair" for its foot, or all. dark: 0 or 1.</summary>
    static void MountScene(string seed, string at, bool dark, string file)
    {
        Everything();
        GameFlow flow = Loaded(seed); World world = flow.World; world.Place = Place.Mount; MountDef def = world.Mount; PlainMap m = world.LandMap; if (at == "night") { world.RehearsePupils(3); world.RehearseStone(3, WardStone.Root); world.RehearseStone(4, WardStone.Thunder); world.RehearseStone(5, WardStone.Mirror); }
        bool all = at == "all"; int W = all ? 72 * Ppu : 800, H = all ? 60 * Ppu : 450; Vec2 mid = all ? new Vec2(def.Width / 2, def.Height / 2) : at == "night" ? world.StoneAt[4] : m.Ground.Points[at] + new Vec2(0, 1);
        PixelCanvas s = Paper(W, H); int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y, bool flip = false) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(flip ? p.C.W - p.X : p.X), Y(y) - (int)Math.Round(p.Y), flip); }
        foreach (PlainTile t in MountGround.Of(m, def)) Put(t.Picture, t.At.X, t.At.Y);
        var things = new List<(float y, Action draw)>(); var lamps = new List<(Vec2 at, float r)>();
        void Someone(Look look, Facing f, Vec2 p) => things.Add((p.Y, () => { PixelCanvas c = Person(look, new Pose { Facing = f, Time = 2.3f, HasBlade = look.Weapon != null, BladeAngle = Puppet.RestAngle(f) }); Lay(s, made["shadow"].C, X(p.X) - 17, Y(p.Y) - 7); Lay(s, c, X(p.X) - (int)c.OriginX, Y(p.Y) - (int)c.OriginY); }));
        for (int i = 0; i < m.Props.Count; i++) { int k = i; Vec2 p = m.Ground.Solid[k].Position; bool flip = k % 2 == 1 && MountGround.Turns(m.Props[k]); things.Add((p.Y, () => Put(m.Props[k], p.X, p.Y, flip))); var (lamp, radius) = MountGround.LampOf(m.Props[k]); if (radius > 0) lamps.Add((p + lamp, radius)); }
        for (int i = 0; i < m.Ground.Nooks.Count; i++) { int k = i; things.Add((m.Ground.Nooks[k].Y, () => Put(k % 2 == 0 ? "loot_jar" : "loot_crate", m.Ground.Nooks[k].X, m.Ground.Nooks[k].Y))); }
        for (int i = 0; i < m.Lairs.Count; i++) { int k = i; things.Add((m.Lairs[k].at.Y, () => Put("foe_" + m.Lairs[k].foe, m.Lairs[k].at.X, m.Lairs[k].at.Y))); }
        for (int i = 0; i < World.StoneSpots; i++) { int k = i; string n = "mount_wardstone" + (world.Stones[k] == WardStone.None ? "" : "_" + world.Stones[k].ToString().ToLowerInvariant()); things.Add((world.StoneAt[k].Y, () => Put(n, world.StoneAt[k].X, world.StoneAt[k].Y))); if (world.Stones[k] != WardStone.None) lamps.Add((world.StoneAt[k] + new Vec2(0, 0.5f), 2)); }
        foreach (VillagerDef v in def.People) { Workplace w = Wardrobe.Of(v.Trade); Someone(w.Look, w.Facing, m.Ground.Points[def.Homes[v.Id]] + v.Work - new Vec2(9, 4.3f)); }
        for (int i = 0; i < def.Pupils.Count; i++) Someone(at == MountDef.Yard && i == 0 ? Wardrobe.InTheYard(def.Pupils[i].Person.Trade) : Wardrobe.Of(def.Pupils[i].Person.Trade).Look, at == "night" ? Facing.Front : (Facing)(i % 3), at == "night" ? world.NightPosts[i] : m.Ground.Points[MountDef.Yard] + World.PupilSpots[i]);
        if (at == "night") for (int i = 0; i < 5; i++) { Vec2 p = world.StepAt(0, world.StepFar(0) * (0.62f + i * 0.05f), out _); Someone(Wardrobe.Climber((ClimberKind)(i % 3), i), Facing.Back, p + new Vec2(i % 2 * 0.6f - 0.3f, 0)); if (i % 3 == 2) lamps.Add((p + new Vec2(0.3f, 1.7f), 2.6f)); }
        if (!all) Someone(Wardrobe.Self(false, true), Facing.Front, mid + new Vec2(1.0f, -2.4f)); lamps.Add((mid + new Vec2(1.0f, -1.8f), 2.2f)); things.Sort((a, b) => b.y.CompareTo(a.y)); foreach (var t in things) t.draw();
        if (dark) for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            float warm = 0, wx = mid.X + (x - W / 2) / 42f, wy = mid.Y + (H / 2 - y) / 42f; foreach (var l in lamps) { float dx = wx - l.at.X, dy = wy - l.at.Y, d = 1 - (float)Math.Sqrt(dx * dx + dy * dy) / l.r; if (d > 0) warm += d * d * 1.1f; }
            warm = Math.Min(1, warm); uint o = s.At(x, y); float R(int shift, float night, float lamp) => Math.Min(255, (o >> shift & 255) * (night + lamp * warm)); s.Put(x, y, 0xFF000000u | (uint)R(16, 0.36f, 0.70f) << 16 | (uint)R(8, 0.42f, 0.50f) << 8 | (uint)R(0, 0.68f, 0.14f));
        }
        if (all) { var q = new PixelCanvas(W / 3, H / 3); for (int y = 0; y < q.H; y++) for (int x = 0; x < q.W; x++) { int a = 0, b = 0, e = 0; for (int k = 0; k < 9; k++) { uint o = s.At(x * 3 + k % 3, y * 3 + k / 3); a += (int)(o >> 16 & 255); b += (int)(o >> 8 & 255); e += (int)(o & 255); } q.Put(x, y, 0xFF000000u | (uint)(a / 9 << 16 | b / 9 << 8 | e / 9)); } Png(file, q.Px, q.W, q.H); }
        else Png(file, s.Px, W, H, 2);
    }
}
