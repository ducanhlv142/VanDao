using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The town that keeps the watches: paved blocks between gutters, tiled roofs, and the gear found there.</summary>
static partial class ArtGen
{
    static readonly uint[] Gutter = Steps(0x343848, 0x434858, 0x545A68), Kerb = Steps(0x7A7680, 0x8E8A90, 0xA29E9E, 0xB4B0AA);

    /// <summary>One block is as big as a field and ends in the same gutter on every side, so any block can lie next to any other.</summary>
    static void Block(int kind)
    {
        var c = new PixelCanvas(FieldW, FieldH);
        var r = new Random(1200 + kind);
        uint[] soil = kind == 1 ? Steps(0x86705C, 0x968068, 0xA68E72) : kind == 2 ? Steps(0x5E7450, 0x6C8456, 0x7C945E) : kind == 3 ? Steps(0x7E5A50, 0x8E6858, 0x9C7662) : Steps(0x6E6E7A, 0x7C7C86, 0x8A8A90);
        Earth(c, soil, 1200 + kind, 44, 20);
        Ramp grass = Ramp.Of(0x6E9A50), straw = Ramp.Of(0xB8A468);
        void Shade(int x, int y, uint k, float t) { if (x >= 0 && y >= 0 && x < FieldW && y < FieldH) c.Put(x, y, Ink.Mix(c.At(x, y), k, t)); }
        switch (kind)
        {
            case 0: // flagstones in uneven rows
                for (int y = 0, row = 0; y < FieldH; row++)
                {
                    int high = 20 + row * 7 % 3 * 4;
                    for (int x = -(row * 17 % 30); x < FieldW;)
                    {
                        int wide = 28 + r.Next(5) * 7; float t = (float)r.NextDouble();
                        for (int v = 0; v < high; v++) for (int u = 0; u < wide; u++) if (u == 0 || v == 0) Shade(x + u, y + v, 0xFF3C3C4C, 0.62f); else if (v == 1 || u == 1) Shade(x + u, y + v, 0xFFC4C2C0, 0.3f); else Shade(x + u, y + v, t < 0.5f ? 0xFF5E6070 : 0xFFA8A49E, Math.Abs(t - 0.5f) * 0.44f);
                        if (r.Next(5) == 0) for (int k = 0; k < 9; k++) Shade(x + 6 + k, y + 5 + k * 2 / 3 + k % 2, 0xFF3C3C4C, 0.5f);
                        x += wide;
                    }
                    y += high;
                }
                for (int i = 0; i < 70; i++) { int x = r.Next(12, FieldW - 12), y = r.Next(16, FieldH - 10); if (c.At(x, y) != 0 && Noise(x / 30f, y / 30f, 5) > 0.5f) Tuft(c, x, y, grass, 2 + r.Next(3), r); }
                break;
            case 1: // trodden bare, with cart ruts
                foreach (int at in new[] { 128, 164, 262, 298 }) for (int x = 12; x < FieldW - 12; x++) { int y = at + (int)((Noise(x / 60f, at, 7) - 0.5f) * 26); Shade(x, y, 0xFF4A3A3C, 0.4f); Shade(x, y + 1, 0xFF4A3A3C, 0.5f); Shade(x, y + 2, 0xFF4A3A3C, 0.3f); Shade(x, y + 3, 0xFFD0BC98, 0.4f); }
                for (int i = 0; i < 46; i++) Pebble(c, r.Next(14, FieldW - 14), r.Next(18, FieldH - 12), 1 + r.Next(3), Ramp.Of(0xA09A98));
                for (int i = 0; i < 60; i++) Tuft(c, r.Next(12, FieldW - 12), r.Next(18, FieldH - 8), i % 3 == 0 ? straw : grass, 2 + r.Next(3), r);
                break;
            case 2: // a green behind the houses
                for (int i = 0; i < 330; i++) Tuft(c, r.Next(12, FieldW - 12), r.Next(18, FieldH - 8), i % 6 == 0 ? straw : grass, 3 + r.Next(3), r);
                for (int i = 0; i < 26; i++) Flower(c, r.Next(14, FieldW - 14), r.Next(18, FieldH - 12), new[] { 0xFFF4F0E4, 0xFFF0C85A, 0xFFE09070 }[r.Next(3)]);
                for (int i = 0; i < 7; i++) { int x = 40 + i * 64 + r.Next(-6, 7), y = 190 + (int)(Math.Sin(i * 1.1) * 40); c.Oval(x, y + 3, 17, 10).Fill(0x465A44); c.Oval(x, y, 17, 10).Shade(Rock, 0.4f); } // stepping stones
                break;
            default: // brick laid crosswise
                for (int y = 0; y < FieldH; y++)
                    for (int x = 0; x < FieldW; x++)
                    {
                        int cell = (x / 20 + y / 20) % 2, u = x % 20, v = y % 20; bool seam = cell == 0 ? v % 10 == 0 || u == 0 : u % 10 == 0 || v == 0, lit = cell == 0 ? v % 10 == 1 : u % 10 == 1;
                        float worn = Noise(x / 26f, y / 18f, 9);
                        if (worn > 0.72f) continue;
                        Shade(x, y, seam ? 0xFF43303C : lit ? 0xFFD0A488 : 0xFF9A6A58, seam ? 0.55f : lit ? 0.35f : 0.12f + (x / 20 * 7 + y / 20 * 5) % 5 * 0.05f);
                    }
                for (int i = 0; i < 80; i++) { int x = r.Next(12, FieldW - 12), y = r.Next(18, FieldH - 8); if (Noise(x / 26f, y / 18f, 9) > 0.68f) Tuft(c, x, y, grass, 2 + r.Next(4), r); }
                break;
        }
        for (int y = 0; y < FieldH; y++)
            for (int x = 0; x < FieldW; x++)
            {
                int side = Math.Min(x, FieldW - 1 - x), up = y, down = FieldH - 1 - y;
                bool drain = side < 4 || up < 4 || down < 3, kerb = side < 10 || up < 12 || down < 8;
                if (drain) c.Put(x, y, Pick(Gutter, Hills(x / 16f, y / 9f, 12) + (up == 0 || side == 0 ? 0.1f : 0), x, y));
                else if (kerb) { bool joint = (up < 12 || down < 8 ? x : y) % 28 == 0, top = up == 4 || down == 7 || side == 4; c.Put(x, y, joint || up == 11 || side == 9 && up >= 12 ? 0xFF4C4A58 : top ? Kerb[3] : Pick(Kerb, 0.15f + Hills(x / 14f, y / 8f, 13) * 0.7f, x, y)); }
                else if (up < 15) c.Put(x, y, Ink.Mix(c.At(x, y), 0xFF2A2030, 0.4f));
            }
        Save("town_block_" + kind, c, 0, FieldH, "ground");
    }

    /// <summary>The canal round the town, with its stone quay on one side of the picture. Sides are numbered as in Shoreline.</summary>
    static void Quay(string name, int w, int h, int side)
    {
        var c = new PixelCanvas(w, h);
        Water(c, DayWater, h, new Random(1260 + side), 0xFFBCE6E2, true);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int far = side == 0 ? h - 1 - y : side == 1 ? y : side == 2 ? w - 1 - x : x, along = side < 2 ? x : y;
                if (far < 14) c.Put(x, y, along % 36 == 0 || far == 13 ? 0xFF4C4A58 : far < 2 || far == 12 ? Kerb[3] : Pick(Kerb, 0.2f + Hills(x / 14f, y / 8f, 15) * 0.7f, x, y));
                else if (side == 1 && far < 40) c.Put(x, y, (far - 14) % 13 == 0 || (along + (far - 14) / 13 * 18) % 36 == 0 ? 0xFF363848 : Pick(Gutter, 0.4f + Hills(x / 12f, y / 7f, 16) * 0.7f, x, y)); // from here one sees the face of the wall
                else if (far < (side == 1 ? 46 : 20)) c.Put(x, y, 0xFF263650);
                else if (far < (side == 1 ? 48 : 22) && Noise(x / 5f, y / 3f, 8) > 0.45f) c.Put(x, y, DayWater[4]);
            }
        Save(name, c, side == 2 ? w : 0, side == 1 ? 0 : h, "ground");
    }

    /// <summary>Slabs with a ragged edge. Laid one over the other they make a street or a square.</summary>
    static void Slabs(string name, int rx, int ry, int seed)
    {
        var c = new PixelCanvas(rx * 2 + 4, ry * 2 + 4);
        uint[] steps = Steps(0x9A8E86, 0xAC9E92, 0xBCAE9E, 0xCABEAC);
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                int row = y / 13, col = (x + row * 11) / 22; // the slab decides, not the pixel, so the edge is made of whole stones
                float sx = (col * 22 - row * 11 + 11 - c.W / 2f) / rx, sy = (row * 13 + 6 - c.H / 2f) / ry, d = (float)Math.Sqrt(sx * sx + sy * sy) + (Noise(col * 3.1f, row * 2.7f, seed) - 0.5f) * 0.3f;
                if (d > 0.92f) continue;
                bool seam = y % 13 == 0 || (x + row * 11) % 22 == 0, lit = y % 13 == 1;
                c.Put(x, y, seam ? 0xFF6C6068 : lit ? steps[3] : Pick(steps, 0.1f + Noise(col * 5.3f, row * 7.1f, seed) * 0.5f + Hills(x / 14f, y / 8f, seed) * 0.3f, x, y));
            }
        Save(name, c, c.W / 2, c.H / 2, "ground");
    }

    /// <summary>A roof of fired tiles whose corners turn up.</summary>
    static void Tiled(PixelCanvas c, float left, float right, float eave, float ridge, float slope, Ramp tile)
    {
        float mid = (left + right) / 2, half = (right - left) / 2;
        c.Poly(left - 6, eave - 12, left + slope * 0.35f, eave - 14 + (ridge - eave) * 0.3f, left + slope, ridge, right - slope, ridge, right - slope * 0.35f, eave - 14 + (ridge - eave) * 0.3f, right + 6, eave - 12, right - 14, eave + 4, mid, eave + 9, left + 14, eave + 4).Shade(tile, 0.2f, true, 0.28f, 0.62f);
        for (float t = -1; t <= 1.001f; t += 8 / half) { float top = mid + t * (half - slope), low = mid + t * half; c.Stroke(2, 2, top, ridge, top + (low - top) * 0.45f, ridge + (eave - ridge) * 0.6f, low, eave + 8).Within().Fill(tile.Dark); c.Stroke(1, 1, top + 3, ridge, top + 3 + (low - top) * 0.45f, ridge + (eave - ridge) * 0.6f, low + 3, eave + 8).Within().Fill(tile.Lite); }
        for (float y = ridge + 15; y < eave; y += 13) c.Stroke(1.6f, 1.6f, left, y + 3, mid, y + 6, right, y + 3).Within().Fill(tile.Line);
        for (float x = left + 18; x < right - 12; x += 11) c.Oval(x, eave + 5 - Math.Abs(x - mid) / half * 3, 4, 3.4f).Shade(tile, 0.4f);
        c.Stroke(8, 8, left + slope - 4, ridge - 1, right - slope + 4, ridge - 1).Shade(tile.Darker(0.25f), 0.3f, true);
        foreach (int m in new[] { -1, 1 }) c.Stroke(8, 3, mid + m * (half - slope + 2), ridge, mid + m * (half - slope + 11), ridge - 7, mid + m * (half - slope + 8), ridge - 17).Shade(tile.Darker(0.25f), 0.2f, true);
    }

    static void Window(PixelCanvas c, float x, float y, float w, float h, bool lit = true)
    {
        c.Box(x, y, w, h).Shade(OldWood, 0, true); c.Box(x + 4, y + 4, w - 8, h - 8).Fill(lit ? 0xECC070 : 0x4A4456);
        for (float i = x + 10; i < x + w - 5; i += 8) c.Box(i, y + 4, 2, h - 8).Fill(OldWood.Dark); c.Box(x + 4, y + h / 2 - 1, w - 8, 2).Fill(OldWood.Dark);
    }

    static void Lantern(PixelCanvas c, float x, float y, float s, int rgb)
    {
        Ramp k = Ramp.Of(rgb); c.Stroke(2, 2, x, y - s * 2, x, y - s).Fill(Rope.Dark); c.Oval(x, y, s, s * 1.15f).Shade(k, 0.6f, true, 0.36f, 0.75f, true);
        foreach (float a in new[] { -0.45f, 0.45f }) c.Stroke(1.4f, 1.4f, x + a * s, y - s, x + a * s * 1.4f, y, x + a * s, y + s).Within().Fill(k.Dark);
        c.Box(x - s * 0.5f, y - s * 1.3f, s, s * 0.35f).Fill(Brass.Dark); c.Box(x - s * 0.5f, y + s, s, s * 0.35f).Fill(Brass.Dark); c.Stroke(2, 1, x, y + s * 1.3f, x, y + s * 2.2f).Fill(0xB93A3E);
    }

    static void TownProps()
    {
        Ramp slate = Ramp.Of(0x6A7488), moss = Ramp.Of(0x66786A), red = Ramp.Of(0x9A5448), wall = Ramp.Of(0xDCD2C0), dim = Ramp.Of(0xB4A898), brick = Ramp.Of(0xA8594A), paper = Ramp.Of(0xF0E8D4), darkLeaf = Ramp.Of(0x34644A), midLeaf = Ramp.Of(0x4E8650), topLeaf = Ramp.Of(0x86A858);
        Prop("town_inn", -130, -316, 130, 72, c =>
        {
            c.Box(-104, 32, 208, 20).Shade(Rock, 0.1f, true); Walls(c, -96, 96, -96, 38, wall, 31); Walls(c, -76, 76, -198, -118, wall, 32);
            foreach (int m in new[] { -1, 0, 1 }) Window(c, m * 46 - 17, -180, 34, 36);
            c.Stroke(5, 5, -92, -124, 92, -124).Shade(Wood, 0.2f, true); for (int i = 0; i < 9; i++) c.Stroke(4, 4, -88 + i * 22, -124, -88 + i * 22, -142).Shade(Wood, 0); c.Stroke(5, 5, -92, -144, 92, -144).Shade(Wood, 0.2f, true);
            Tiled(c, -108, 108, -194, -268, 34, red); Tiled(c, -122, 122, -88, -122, 26, red);
            c.Box(-34, -62, 68, 100).Fill(0x2A1E2C); c.Box(-28, -56, 56, 52).Fill(0x8A4C38); c.Oval(0, -28, 20, 18).Within().Fill(0xF0B25A); c.Box(-34, -6, 68, 11).Shade(Wood, 0.2f, true); c.Box(-30, 5, 60, 33).Shade(OldWood, 0.1f, true);
            foreach (int m in new[] { -1, 0, 1 }) c.Poly(m * 21 - 10, -64, m * 21 + 10, -64, m * 21 + 10, -44, m * 21, -38, m * 21 - 10, -44).Shade(m == 0 ? paper : Ramp.Of(0x3E6A88), 0.1f, true);
            foreach (int m in new[] { -1, 1 }) { Window(c, m * 66 - 18, -56, 36, 40); Lantern(c, m * 42, -66, 9, 0xF0A848); }
            c.Oval(-82, 40, 15, 13).Shade(Ramp.Of(0x7A5A4C), 0.6f, true); c.Oval(-82, 30, 10, 4).Fill(0x2A2030);
        }, 0, "lit", true, c => { foreach (var (x, y, s) in new[] { (52f, -286f, 7f), (60f, -300f, 9f) }) c.Oval(x, y, s, s * 0.7f).Fill((px, py, old) => old >> 24 == 255 ? old : 0x70C8C4D0); });
        Prop("town_house", -100, -214, 100, 54, c =>
        {
            c.Box(-78, 30, 156, 12).Shade(Rock, 0.1f, true); Walls(c, -72, 72, -86, 34, dim, 41);
            foreach (int m in new[] { 0, 1 }) { c.Box(-20 + m * 20, -52, 20, 86).Shade(OldWood, 0.1f, true); c.Oval(-3 + m * 6, -8, 2.4f, 2.4f).Fill(Brass.Base); } c.Box(-24, -58, 48, 7).Shade(Wood, 0, true); foreach (int m in new[] { -1, 1 }) c.Box(m * 32 - 4, -46, 8, 50).Shade(Scarlet, 0, true);
            foreach (int m in new[] { -1, 1 }) Window(c, m * 55 - 14, -50, 28, 30, m > 0);
            Tiled(c, -92, 92, -80, -164, 30, slate); Mossy(c, -40, -106, 30, 18, 6);
        });
        Prop("town_shop", -100, -204, 100, 62, c =>
        {
            Walls(c, -74, 74, -80, 36, wall, 43); c.Box(-62, -52, 124, 60).Fill(0x2C2230); for (int i = 0; i < 3; i++) { c.Box(-58, -40 + i * 16, 116, 3).Fill(OldWood.Base); for (int k = 0; k < 9; k++) c.Box(-54 + k * 13, -48 + i * 16 + k * 3 % 4, 8, 8 - k * 3 % 4).Fill(new[] { 0x5E8AA0, 0xC06A48, 0xD8B45A, 0x7A9A64 }[(k + i * 2) % 4]); }
            c.Box(-70, 4, 140, 12).Shade(Wood, 0.2f, true); c.Box(-64, 16, 128, 24).Shade(OldWood, 0.1f, true);
            Tiled(c, -90, 90, -76, -152, 28, moss);
            for (int i = 0; i < 8; i++) c.Poly(-72 + i * 18, -66, -54 + i * 18, -66, -53 + i * 18.4f, -40, -62 + i * 18.4f, -35, -72 + i * 18.4f, -40).Shade(i % 2 == 0 ? paper : Ramp.Of(0xC47A3E), 0.1f, true);
            c.Stroke(5, 5, 82, 44, 82, -96).Shade(Wood, 0, true); c.Poly(72, -92, 94, -92, 94, -40, 83, -32, 72, -40).Shade(Ramp.Of(0x3E6A88), 0.1f, true); c.Oval(83, -68, 7, 7).Fill(paper.Lite); c.Oval(-78, 42, 16, 10).Shade(Straw, 0.3f, true); c.Oval(-78, 39, 11, 5).Fill(0x9AB05A);
        });
        Prop("town_watch", -120, -322, 120, 66, c =>
        {
            c.Box(-98, 24, 196, 26).Shade(Rock, 0.1f, true); Walls(c, -88, 88, -92, 32, Ramp.Of(0xA8A0A4), 47);
            foreach (int m in new[] { -1, 1 }) c.Stroke(9, 8, m * 36, -120, m * 34, -232).Shade(Ramp.Of(0x8A3E3A), 0, true);
            c.Box(-46, -142, 92, 14).Shade(Wood, 0.2f, true); for (int i = 0; i < 5; i++) c.Stroke(4, 4, -40 + i * 20, -142, -40 + i * 20, -160).Shade(Wood, 0); c.Stroke(5, 5, -46, -162, 46, -162).Shade(Wood, 0.2f, true);
            c.Oval(0, -188, 22, 20).Shade(Ramp.Of(0xB0483E), 0.4f, true); c.Oval(0, -188, 16, 15).Shade(paper, 0.2f, true); for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5; c.Dot((float)Math.Cos(a) * 19, -188 + (float)Math.Sin(a) * 17, Brass.Shine); } // the drum that shuts the town
            Tiled(c, -62, 62, -226, -278, 24, slate); Tiled(c, -112, 112, -84, -136, 30, slate);
            c.Box(-26, -58, 52, 90).Fill(0x241C2A); c.Box(-20, -52, 40, 80).Fill(0x5A3C36); c.Oval(0, -26, 13, 13).Within().Fill(0xE8A64E); c.Box(-34, -72, 68, 14).Shade(Ramp.Of(0x2E3A58), 0, true); for (int i = 0; i < 4; i++) c.Box(-26 + i * 14, -68, 8, 6).Fill(Brass.Lite);
            foreach (int m in new[] { -1, 1 }) { Window(c, m * 60 - 16, -50, 32, 30); Lantern(c, m * 36, -52, 9, 0xE8E0CC); c.Blob(m * 48 - 11, 52, m * 48 - 12, 26, m * 48, 14, m * 48 + 12, 26, m * 48 + 11, 52).Shade(Rock, 0.5f, true); }
        });
        Prop("town_rack", -58, -126, 58, 22, c => // hooks and poles, all put back in their places
        {
            foreach (int m in new[] { -1, 1 }) c.Stroke(7, 7, m * 44, 10, m * 44, -72).Shade(OldWood, 0, true); c.Stroke(7, 7, -50, -62, 50, -62).Shade(Wood, 0.2f, true); c.Stroke(6, 6, -50, -12, 50, -12).Shade(Wood, 0.2f, true);
            for (int i = 0; i < 4; i++) { float x = -30 + i * 20; c.Stroke(4, 4, x, 8, x, -88).Shade(Ramp.Of(0x8A3E3A), 0, true); if (i % 2 == 0) { c.Poly(x - 4, -86, x, -118, x + 5, -86).Shade(Iron, 0.5f, true); c.Stroke(4, 2, x, -92, x + 13, -100, x + 12, -84).Shade(Iron, 0.3f); } else { c.Stroke(5, 5, x - 9, -106, x - 8, -92, x, -88, x + 8, -92, x + 9, -106).Shade(Iron, 0.3f, true); } }
        }, 48);
        Prop("town_archive", -150, -300, 150, 76, c =>
        {
            c.Box(-128, 26, 256, 28).Shade(Rock, 0.1f, true); for (int i = 0; i < 3; i++) c.Box(-36 - i * 5, 34 + i * 9, 72 + i * 10, 9).Shade(Rock, 0, true);
            Walls(c, -116, 116, -98, 32, wall, 53); foreach (float x in new[] { -104f, -40f, 40f, 104f }) c.Stroke(12, 11, x, 30, x, -96).Shade(Ramp.Of(0x9A4A3E), 0, true);
            foreach (int m in new[] { 0, 1 }) { c.Box(-28 + m * 28, -62, 28, 94).Shade(Ramp.Of(0x5E3A3A), 0.1f, true); for (int k = 0; k < 4; k++) c.Oval(-14 + m * 28, -48 + k * 22, 2.4f, 2.4f).Fill(Brass.Lite); } c.Box(-9, -20, 18, 13).Shade(Brass, 0.5f, true); c.Box(-2, -16, 4, 6).Fill(Brass.Line); // the lock
            foreach (int m in new[] { -1, 1 }) Window(c, m * 72 - 22, -56, 44, 46, false);
            c.Box(-42, -92, 84, 22).Shade(Ramp.Of(0x2C2838), 0, true); for (int i = 0; i < 3; i++) { float x = -26 + i * 26; c.Stroke(2, 2, x - 6, -86, x + 6, -86).Fill(Brass.Lite); c.Stroke(2, 2, x, -88, x, -75).Fill(Brass.Lite); c.Stroke(2, 2, x - 5, -79, x + 5, -78).Fill(Brass.Lite); }
            Tiled(c, -142, 142, -92, -160, 40, slate); Walls(c, -66, 66, -196, -156, wall, 54); for (int i = 0; i < 4; i++) c.Box(-54 + i * 29, -186, 20, 18).Fill(0x3A3446); Tiled(c, -90, 90, -190, -254, 34, slate);
            Mossy(c, 90, 40, 40, 14, 9);
        });
        Prop("town_tree", -92, -240, 92, 28, c => // a tree in a brick ring
        {
            Ramp bark = Ramp.Of(0x7E6458); c.Poly(-13, -130, 12, -130, 14, -30, 26, 6, -26, 6, -14, -30).Shade(bark, 0.05f, true, 0.26f, 0.6f); c.Stroke(11, 6, -4, -96, -46, -140).Shade(bark, 0.2f); c.Stroke(11, 6, 5, -104, 46, -144).Shade(bark, 0.2f); Grain(c, bark, 16, -11, 11, -120, -10, 25);
            foreach (var (x, y, w, h, k) in new[] { (-44f, -140f, 40f, 26f, 0), (46f, -144f, 38f, 26f, 0), (0f, -136f, 40f, 22f, 0), (-24f, -176f, 44f, 30f, 1), (32f, -180f, 40f, 28f, 1), (4f, -208f, 40f, 24f, 2) }) { Ramp q = k == 0 ? darkLeaf : k == 1 ? midLeaf : topLeaf; c.Oval(x, y, w, h).Shade(q, 0.9f, false, 0.3f, 0.62f); var z = new Random((int)(x * 5 + y)); for (int i = 0; i < 18; i++) { double a = z.NextDouble() * 6.28; float d = 0.5f + 0.55f * (float)z.NextDouble(); c.Oval(x + (float)Math.Cos(a) * w * d, y + (float)Math.Sin(a) * h * d, 5, 3).Fill(i % 6 == 0 ? 0xF0D890 : i % 2 == 0 ? (int)(q.Lite & 0xFFFFFF) : (int)(q.Dark & 0xFFFFFF)); } }
            c.Blob(-36, 4, 0, -8, 36, 4, 34, 20, 0, 26, -34, 20).Shade(brick, 0.2f, true); c.Oval(0, 3, 30, 8).Fill(0x4A3A3A); c.Stroke(5, 5, -14, -4, 0, 2, 14, -4).Shade(bark, 0); for (int i = -3; i <= 3; i++) c.Stroke(1.6f, 1.6f, i * 10, 14, i * 10, 26).Within().Fill(brick.Line);
        }, 38);
        Prop("town_copyhouse", -120, -230, 120, 64, c =>
        {
            Walls(c, -92, 92, -88, 36, wall, 61); c.Box(-80, -58, 104, 62).Fill(0x2C2430); // open to the street: desks in a row under one lamp
            foreach (int i in new[] { 0, 1, 2 }) { c.Box(-76 + i * 34, -22, 28, 6).Shade(Wood, 0, true); c.Box(-72 + i * 34, -28, 15, 6).Fill(paper.Lite); c.Stroke(2, 2, -54 + i * 34, -26, -51 + i * 34, -38).Fill(0x8A5A3E); } c.Oval(-28, -46, 8, 7).Fill(0xF2BE62);
            c.Box(-84, 2, 112, 10).Shade(Wood, 0.2f, true); c.Box(-80, 12, 104, 26).Shade(OldWood, 0.1f, true);
            c.Box(42, -58, 38, 94).Shade(OldWood, 0.1f, true); c.Box(46, -54, 30, 44).Fill(0xE0B870); for (int i = 0; i < 3; i++) c.Box(53 + i * 8, -54, 2, 44).Fill(OldWood.Dark);
            Tiled(c, -112, 112, -82, -170, 34, moss);
            for (int i = 0; i < 6; i++) { float x = -74 + i * 18; c.Stroke(1.4f, 1.4f, x + 6, -80, x + 6, -68).Fill(Rope.Dark); c.Box(x, -70, 13, 27).Shade(paper, 0.1f, true); for (int k = 0; k < 3; k++) c.Stroke(1.2f, 1.2f, x + 3 + k * 3, -66, x + 3 + k * 3, -52 + (i + k) % 3 * 3).Fill(0x5A5060); } // sheets hung up until the ink is dry
        });
        Prop("town_paper", -62, -90, 62, 28, c =>
        {
            c.Box(-54, 2, 108, 10).Shade(Wood, 0.2f, true); foreach (float x in new[] { -46f, 46f }) c.Box(x - 4, 10, 8, 10).Shade(OldWood, 0, true);
            foreach (var (x, y, n) in new[] { (-36f, 0f, 5), (0f, 0f, 7), (34f, 0f, 4) }) for (int i = 0; i < n; i++) { float s = i % 2 * 3 - 1; c.Box(x - 16 + s, y - 8 - i * 9, 32, 9).Shade(i % 3 == 2 ? Ramp.Of(0xD8C49A) : paper, 0, true); c.Stroke(2, 2, x + s, y - 8 - i * 9, x + s, y + 1 - i * 9).Fill(0xB93A3E); }
        }, 0);
        Prop("town_lampshop", -120, -240, 120, 64, c =>
        {
            Walls(c, -90, 90, -90, 36, dim, 67); c.Box(-34, -60, 68, 96).Fill(0x3A2430); c.Oval(0, -30, 26, 26).Within().Fill(0xB8583A); c.Oval(0, -30, 14, 15).Within().Fill(0xF4C068); c.Box(-40, 2, 80, 10).Shade(Wood, 0.2f, true); c.Box(-36, 12, 72, 26).Shade(OldWood, 0.1f, true);
            foreach (int m in new[] { -1, 1 }) Window(c, m * 62 - 18, -52, 36, 38);
            Tiled(c, -112, 112, -84, -172, 34, red); c.Stroke(3, 3, -96, -72, 0, -66, 96, -72).Fill(Rope.Base);
            int n = 0; foreach (float x in new[] { -88f, -64f, -40f, 40f, 64f, 88f }) { Lantern(c, x, -52 + n % 2 * 8, 9 + n % 3, new[] { 0xF0B050, 0xE8E0CC, 0x7CB4B0, 0xE8904A, 0xE8E0CC, 0xF0B050 }[n]); n++; }
        });
        Prop("town_frames", -64, -104, 64, 26, c => // ribs of lamps with no skin on them yet
        {
            foreach (int m in new[] { -1, 1 }) { c.Stroke(5, 5, m * 48, 14, m * 40, -86).Shade(Wood, 0, true); } c.Stroke(5, 5, -48, -84, 48, -84).Shade(Wood, 0.2f, true);
            foreach (var (x, y, s) in new[] { (-24f, -52f, 16f), (20f, -48f, 19f) }) { c.Stroke(2, 2, x, -82, x, y - s).Fill(Rope.Dark); foreach (float a in new[] { -1f, -0.4f, 0.4f, 1f }) c.Stroke(2.4f, 2.4f, x, y - s, x + a * s, y - s * 0.4f, x + a * s, y + s * 0.4f, x, y + s).Fill(Straw.Base); c.Stroke(2.4f, 2.4f, x - s, y, x + s, y).Fill(Straw.Dark); }
            c.Blob(-44, 18, -46, -8, -30, -14, -14, -8, -16, 18).Shade(Straw.Darker(0.1f), 0.5f, true); for (int i = 0; i < 7; i++) c.Stroke(2, 2, -40 + i * 4, -8, -46 + i * 6, -34 - i % 3 * 5).Fill(i % 2 == 0 ? Straw.Lite : Straw.Dark); c.Box(10, -4, 34, 20).Shade(Scarlet, 0.2f, true); c.Stroke(2, 2, 10, 4, 44, 4).Fill(Scarlet.Dark);
        }, 0);
        Prop("town_stage", -142, -276, 142, 72, c =>
        {
            c.Box(-122, -4, 244, 56).Shade(OldWood, 0.1f, true); for (int i = 0; i < 9; i++) c.Stroke(2, 2, -108 + i * 27, 0, -108 + i * 27, 50).Within().Fill(OldWood.Line); c.Box(-128, -12, 256, 14).Shade(Wood, 0.2f, true);
            c.Box(-104, -152, 208, 142).Fill(0x342636); c.Poly(-100, -150, 100, -150, 100, -14, -100, -14).Shade(Ramp.Of(0x34506E), 0.1f, true); // a painted river nobody has rolled up
            for (int i = 0; i < 4; i++) c.Stroke(5, 3, -98, -44 + i * 9, -50, -50 + i * 9, 0, -42 + i * 9, 50, -50 + i * 9, 98, -44 + i * 9).Within().Fill(i % 2 == 0 ? 0x5E88A4 : 0x86AEBC); c.Oval(54, -112, 15, 15).Fill(0xE8D8A4); c.Poly(-90, -52, -60, -98, -34, -70, -12, -92, 20, -52).Within().Fill(0x2A3C58);
            foreach (int m in new[] { -1, 1 }) { c.Poly(m * 104, -152, m * 62, -152, m * 74, -104, m * 92, -60, m * 90, -12, m * 104, -12).Shade(Scarlet, 0.3f, true); for (int i = 0; i < 3; i++) c.Stroke(2, 2, m * (74 + i * 10), -150, m * (88 + i * 6), -60, m * (92 + i * 4), -14).Within().Fill(Scarlet.Dark); c.Stroke(11, 11, m * 112, 40, m * 112, -160).Shade(Ramp.Of(0x8A3E3A), 0, true); Lantern(c, m * 86, -126, 11, 0xE8583C); }
            for (int i = 0; i < 9; i++) c.Poly(-104 + i * 23.2f, -152, -80 + i * 23.2f, -152, -92 + i * 23.2f, -128).Shade(i % 2 == 0 ? Scarlet : Ramp.Of(0xD8A84A), 0.1f, true);
            Tiled(c, -134, 134, -152, -226, 38, slate);
        });
        Prop("town_bench", -46, -40, 46, 16, c => { foreach (float x in new[] { -32f, 32f }) { c.Stroke(6, 6, x, -14, x - 5, 8).Shade(OldWood, 0, true); c.Stroke(6, 6, x, -14, x + 5, 8).Shade(OldWood, 0, true); } c.Box(-42, -24, 84, 12).Shade(Wood, 0.2f, true); Grain(c, Wood, 8, -38, 38, -22, -16, 5); }, 38);
        Prop("town_bridge", -164, -150, 164, 86, c => // a stone bridge over a branch of the canal, with a dry arch beside the stairs
        {
            c.Oval(0, 46, 156, 34).Fill(0x23344E); c.Oval(-6, 44, 140, 25).Fill((x, y, old) => Pick(DayWater, Hills(x / 26f, y / 8f, 4) * 0.7f, x, y));
            c.Poly(-158, 30, -120, -50, -60, -92, 0, -104, 60, -92, 120, -50, 158, 30, 100, 44, -100, 44).Shade(Rock, 0.2f, true, 0.26f, 0.6f);
            for (int row = 0; row < 8; row++) { c.Stroke(2, 2, -150, 26 - row * 16, 150, 26 - row * 16).Within().Fill(Rock.Dark); for (int i = -7; i <= 7; i++) c.Stroke(2, 2, i * 24 + row % 2 * 12, 26 - row * 16, i * 24 + row % 2 * 12, 10 - row * 16).Within().Fill(Rock.Dark); }
            c.Blob(-46, 48, -48, -14, 0, -56, 48, -14, 46, 48).Shade(Rock.Darker(0.25f), 0.1f, true); c.Blob(-35, 50, -36, -8, 0, -42, 36, -8, 35, 50).Fill(0x141626); c.Poly(-30, 50, -20, 26, 20, 26, 30, 50).Fill(0x3A3440); for (int i = 0; i < 3; i++) c.Stroke(3, 3, -21 - i * 4, 30 + i * 8, 21 + i * 4, 30 + i * 8).Fill(0x5E5866); // stairs going down
            foreach (int m in new[] { -1, 0, 1 }) { float x = m * 96, y = m == 0 ? -104 : -68; c.Box(x - 7, y - 26, 14, 30).Shade(Rock, 0.1f, true); c.Oval(x, y - 29, 8, 7).Shade(Rock, 0.6f, true); } c.Stroke(6, 6, -148, 0, -96, -74, 0, -118, 96, -74, 148, 0).Shade(Rock, 0.2f, true);
            Mossy(c, -90, 14, 50, 26, 11); Mossy(c, 100, 10, 40, 22, 12); c.Oval(28, 4, 5, 5).Fill(0xC24A3C); c.Dot(28, 4, 0xFFFFC46A);
        });
        void Dike(PixelCanvas c, Ramp earth, bool fresh)
        {
            c.Poly(-98, 40, -84, -74, -70, -92, 70, -92, 84, -74, 98, 40, 0, 52).Shade(earth, 0.15f, true, 0.24f, 0.62f);
            if (fresh) { for (int row = 0; row < 5; row++) for (int i = -3; i <= 3; i++) { float x = i * 27 + row % 2 * 13, y = 32 - row * 25; if (Math.Abs(x) > 86 - row * 3) continue; c.Oval(x, y, 15, 11).Shade(Ramp.Of(0xC0A678), 0.5f, true); c.Stroke(2, 2, x - 5, y - 8, x + 5, y - 8).Fill(Rope.Dark); } foreach (int m in new[] { -1, 0, 1 }) c.Stroke(8, 7, m * 60, 48, m * 58, -112).Shade(Wood, 0, true); }
            else { var q = new Random(8); for (int i = 0; i < 90; i++) { float x = -90 + q.Next(180), y = -80 + q.Next(118); c.Stroke(2, 1, x, y + 7, x + q.Next(-2, 3), y).Within().Fill(i % 4 == 0 ? topLeaf.Lite : i % 2 == 0 ? midLeaf.Base : darkLeaf.Base); } Mossy(c, 0, -70, 70, 20, 14); for (int i = 0; i < 6; i++) c.Oval(-70 + i * 28, 38 + i % 2 * 5, 12, 8).Shade(Rock, 0.5f, true); }
        }
        Prop("town_dike", -106, -126, 106, 60, c => Dike(c, Ramp.Of(0xA88A62), true));
        Prop("town_dike_old", -106, -112, 106, 58, c => Dike(c, Ramp.Of(0x7E7258), false));
        Prop("town_wall", -96, -120, 96, 36, c => // the end of somebody's courtyard
        {
            c.Box(-84, -66, 168, 92).Shade(dim, 0.12f, true, 0.2f, 0.74f); c.Box(-86, 14, 172, 14).Shade(Rock, 0.1f, true); c.Poly(-62, -20, -40, -28, -20, -12, -28, 14, -66, 14).Within().Fill((x, y, old) => (y % 6 == 0 || (x + y / 6 % 2 * 6) % 12 == 0) ? brick.Line : brick.Base); // plaster gone
            c.Oval(28, -20, 23, 23).Shade(Rock, 0.2f, true); c.Oval(28, -20, 17, 17).Fill(0x2C3A44); for (int i = -1; i <= 1; i++) { c.Stroke(3, 3, 28 + i * 10, -38, 28 + i * 10, -2).Within().Fill(Rock.Base); c.Stroke(3, 3, 10, -20 + i * 10, 46, -20 + i * 10).Within().Fill(Rock.Base); }
            c.Poly(-92, -62, -84, -82, 84, -82, 92, -62).Shade(slate, 0.1f, true); for (int i = 0; i < 22; i++) c.Stroke(2, 2, -84 + i * 8, -80, -88 + i * 8.4f, -62).Within().Fill(slate.Dark); c.Stroke(7, 7, -84, -84, 84, -84).Shade(slate.Darker(0.2f), 0.3f, true); foreach (var (x, y) in new[] { (62f, -92f), (74f, -84f), (52f, -84f) }) c.Oval(x, y, 15, 10).Shade(midLeaf, 0.8f, false, 0.3f, 0.6f);
        });
        Prop("town_jars", -52, -66, 52, 26, c => { foreach (var (x, y, s, k) in new[] { (-18f, -14f, 1.05f, 0x8A5E4C), (22f, -10f, 0.95f, 0x6E7A7E), (0f, 8f, 0.8f, 0xA87A54) }) { c.Set(x, y, 0, s, s); c.Blob(-19, -22, 19, -22, 25, -2, 15, 16, -15, 16, -25, -2).Shade(Ramp.Of(k), 0.6f, true, 0.3f, 0.6f, true); c.Oval(0, -23, 16, 6).Shade(Ramp.Of(k), 0.2f, true); c.Oval(0, -23, 11, 3.6f).Fill(k == 0x6E7A7E ? 0x2E4E68 : 0x241C28); c.Reset(); } }, 0);
        Prop("town_cart", -80, -74, 80, 24, c =>
        {
            c.Stroke(6, 5, 20, -28, 76, -8).Shade(Wood, 0, true); c.Poly(-58, -40, 34, -40, 28, -18, -52, -18).Shade(Wood, 0.2f, true); foreach (var (x, k) in new[] { (-38f, 0xD6B26A), (-14f, 0xC8A05A), (10f, 0xD6B26A) }) { c.Blob(x - 15, -40, x - 13, -60, x, -68, x + 13, -60, x + 15, -40).Shade(Ramp.Of(k), 0.5f, true); c.Stroke(2, 2, x - 4, -62, x + 4, -62).Fill(Rope.Dark); }
            c.Oval(-18, -8, 24, 24).Shade(OldWood, 0.2f, true); c.Oval(-18, -8, 18, 18).Fill(0x30283A); for (int i = 0; i < 4; i++) { double a = i * Math.PI / 4; float u = (float)Math.Cos(a) * 20, v = (float)Math.Sin(a) * 20; c.Stroke(4, 4, -18 - u, -8 - v, -18 + u, -8 + v).Shade(Wood, 0); } c.Oval(-18, -8, 5, 5).Shade(Iron, 0.5f);
        });
        Prop("town_lantern", -28, -166, 28, 16, c => { c.Oval(0, 6, 15, 8).Shade(Rock, 0.4f, true); c.Stroke(8, 7, 0, 6, 0, -136).Shade(OldWood, 0, true); c.Stroke(5, 4, -2, -132, 20, -138).Shade(Wood, 0, true); Lantern(c, 14, -104, 12, 0xF0B050); }, 20);
        Prop("town_counter", -48, -66, 48, 16, c => { foreach (float x in new[] { -34f, 34f }) c.Stroke(6, 6, x, -20, x, 8).Shade(OldWood, 0, true); c.Box(-42, -32, 84, 12).Shade(Wood, 0.2f, true); c.Box(-36, -46, 24, 14).Shade(Ramp.Of(0x8A3E3A), 0.1f, true); c.Box(-32, -42, 16, 3).Fill(Brass.Lite); foreach (var (x, y) in new[] { (4f, -35f), (20f, -35f), (12f, -43f) }) c.Oval(x, y, 8, 5).Shade(paper, 0.6f, true); c.Stroke(3, 2, 34, -34, 34, -46).Fill(Bronze.Base); c.Dot(34, -48, 0xFFFFC46A); }, 40);
        Prop("town_cloth", -52, -34, 52, 26, c => { c.Poly(-46, -14, 40, -20, 48, 14, -40, 20).Shade(Ramp.Of(0x4A3E62), 0.1f, true); c.Stroke(2, 2, -41, -10, 36, -15, 43, 11, -36, 16, -41, -10).Fill(Brass.Dark); c.Box(-28, -14, 16, 12).Shade(Wood, 0.2f, true); c.Oval(4, -2, 9, 6).Shade(Iron, 0.5f, true); foreach (var (x, y) in new[] { (22f, -8f), (28f, -2f), (22f, 4f) }) c.Oval(x, y, 4, 3).Shade(Brass, 0.7f); c.Stroke(4, 2, -20, 10, 4, 12).Shade(Iron, 0); }, 0);
        Prop("town_redlamp", -20, -44, 20, 34, c => Lantern(c, 0, -4, 13, 0xD8402E), 0, "lit", false);
        // Over the head of a watchman: he wonders, or he is sure.
        Prop("town_mark_ask", -14, -24, 14, 24, c => { c.Stroke(8, 8, -9, -10, -5, -19, 5, -19, 9, -10, 1, -1, 0, 5).Shade(Ramp.Of(0xF6D67A), 0, true); c.Oval(0, 15, 5, 5).Shade(Ramp.Of(0xF6D67A), 0, true); }, 0, "lit", false);
        Prop("town_mark_see", -14, -24, 14, 24, c => { c.Poly(-7, -21, 7, -21, 4, 6, -4, 6).Shade(Ramp.Of(0xE8503A), 0, true); c.Oval(0, 15, 5, 5).Shade(Ramp.Of(0xE8503A), 0, true); }, 0, "lit", false);
    }

    static readonly Ramp Bronze = Ramp.Of(0xB08A5A);

    static void TownItems()
    {
        Ramp silver = Ramp.Of(0xB4C4DC), paper = Ramp.Of(0xF0E8D4), black = Ramp.Of(0x3A364E), ink = Ramp.Of(0x2E3050);
        Item("weapon_halberd", c => { c.Set(0, 0, -45); c.Stroke(7, 7, -58, 0, 26, 0).Shade(Ramp.Of(0x8A3E3A), 0.4f); c.Poly(24, -6, 58, 0, 24, 6).Shade(silver, 0.6f, false, 0.4f, 0.62f, true); c.Stroke(8, 3, 22, 0, 26, -24, 8, -30, -4, -20).Shade(silver, 0.4f); c.Box(16, -6, 9, 12).Shade(Brass, 0.4f); c.Stroke(3, 1, 14, 5, 6, 18).Fill(0xE8D8B0); });
        Item("weapon_paperknife", c => { c.Set(0, 0, -45); c.Poly(-8, -7, 44, -5, 54, 2, 44, 6, -8, 7).Shade(silver, 0.5f, false, 0.4f, 0.62f, true); c.Stroke(12, 11, -42, 0, -10, 0).Shade(Ramp.Of(0x6A4A3E), 0.5f); for (int i = 0; i < 4; i++) c.Stroke(2, 2, -38 + i * 8, -6, -34 + i * 8, 6).Within().Fill(Rope.Lite); c.Box(-12, -8, 5, 16).Shade(Brass, 0.3f); c.Reset(); c.Poly(8, 16, 42, 10, 46, 40, 14, 44).Shade(paper, 0.1f); for (int i = 0; i < 3; i++) c.Stroke(2, 2, 17, 22 + i * 7, 38, 19 + i * 7).Fill(0x6A6070); });
        Item("head_scholar", c => { c.Stroke(8, 5, 26, -2, 42, 16, 38, 42).Shade(ink, 0); c.Blob(-42, 12, -40, -16, -12, -34, 18, -32, 38, -12, 38, 10, 0, 18).Shade(ink, 0.5f); c.Poly(-44, 4, 0, 10, 40, 2, 40, 16, 0, 25, -44, 18).Shade(ink.Darker(0.15f), 0.2f); c.Box(-7, 8, 14, 13).Shade(Ramp.Of(0x5CCEBA), 0.6f); c.Stroke(2, 2, -26, -20, 0, -8, 26, -20).Within().Fill(ink.Shine); });
        Item("robe_quilt", c => { c.Poly(-15, -40, 15, -40, 46, -14, 38, 8, 28, 2, 30, 42, -30, 42, -28, 2, -38, 8, -46, -14).Shade(Ramp.Of(0x9A7E8C), 0.2f); int n = 0; for (int y = -34; y < 42; y += 14) for (int x = -42; x < 42; x += 14) { int k = new[] { 0xB85A48, 0x5E8AA0, 0xD8B45A, 0x7A9A64, 0xC8B8A0, 0x7A6288 }[n++ * 5 / 2 % 6]; c.Box(x, y, 13, 13).Within().Shade(Ramp.Of(k), 0.4f); } c.Stroke(4, 4, -12, -38, 0, -20, 12, -38).Shade(Cloth, 0); });
        Item("robe_black", c => { c.Poly(-15, -40, 15, -40, 46, -12, 38, 10, 26, 0, 30, 42, 0, 38, -30, 42, -26, 0, -38, 10, -46, -12).Shade(black, 0.3f); c.Stroke(5, 5, -14, -38, 8, 2, 8, 38).Within().Shade(black.Darker(0.2f), 0); c.Stroke(8, 8, -24, 8, 24, 8).Within().Shade(Ramp.Of(0x5A4A6E), 0); c.Poly(-13, -44, 13, -44, 16, -30, 0, -22, -16, -30).Shade(Ramp.Of(0x5A4A6E), 0.3f); });
        Item("hands_inked", c => { c.Poly(Mitt).Shade(Ramp.Of(0xD8CCB4), 0.3f); foreach (var (x, y, s) in new[] { (-8f, -30f, 9f), (6f, -34f, 8f), (18f, -22f, 7f), (-2f, 4f, 11f), (12f, 12f, 6f) }) c.Oval(x, y, s, s * 0.8f).Within().Fill(ink.Base); c.Stroke(8, 8, -19, 32, 19, 32).Shade(ink, 0); });
        Item("belt_actor", c => { Hoop(c, Ramp.Of(0xC0407A), 13, 0, -8, 42, 20); for (int i = 0; i < 7; i++) c.Oval(-33 + i * 11, 8 - Math.Abs(i - 3) * 3, 4, 4).Shade(Brass, 0.7f); foreach (int m in new[] { -1, 1 }) c.Poly(m * 4, 12, m * 16, 10, m * 24, 44, m * 10, 40).Shade(m < 0 ? Ramp.Of(0x4E9A94) : Ramp.Of(0xE0A848), 0.2f); c.Oval(0, 12, 10, 9).Shade(Ramp.Of(0xE8E0F0), 0.8f); });
        Item("feet_cloth", c => { c.Set(13, -20, 0, 0.74f, 0.8f); c.Poly(Shoe).Shade(Ramp.Of(0x4E5A78), 0.5f); c.Set(-10, 21, 0, 0.78f, 0.84f); c.Poly(Shoe).Shade(Ramp.Of(0x5E6A8A), 0.5f); c.Reset(); for (int i = 0; i < 3; i++) c.Stroke(2, 2, -40, 38 - i * 4, 22, 38 - i * 4).Within().Fill(i % 2 == 0 ? Cloth.Lite : Cloth.Dark); });
        Item("ring_seal", c => { Hoop(c, Brass, 11, 0, 14, 30, 28); c.Box(-18, -42, 36, 30).Shade(Ramp.Of(0x6EA890), 0.4f, false, 0.3f, 0.62f, true); c.Box(-12, -36, 24, 18).Fill(0xB93A3E); c.Stroke(3, 3, -8, -32, 8, -32).Fill(0xF4E4C8); c.Stroke(3, 3, 0, -34, 0, -22).Fill(0xF4E4C8); c.Stroke(3, 3, -8, -23, 8, -23).Fill(0xF4E4C8); });
        Item("charm_dice", c => { c.Poly(-34, -14, 2, -34, 38, -14, 2, 6).Shade(paper, 0.1f); c.Poly(-34, -14, 2, 6, 2, 44, -34, 24).Shade(paper.Darker(0.12f), 0.1f); c.Poly(38, -14, 2, 6, 2, 44, 38, 24).Shade(paper.Darker(0.25f), 0.1f); c.Oval(2, -14, 9, 5).Fill(0xB93A3E); c.Oval(-16, 15, 6, 8).Fill(0xB93A3E); c.Oval(20, 15, 6, 8).Fill(0xB93A3E); });
        Item("charm_redlamp", c => { Lantern(c, 0, -2, 25, 0xD8402E); c.Stroke(4, 3, 0, -48, 24, -40).Shade(Wood, 0); c.Poly(-16, -8, -2, -12, 0, 6, -14, 8).Within().Fill(0xF0B8A0); });
        Item("charm_nightpass", c => { c.Set(0, 0, -8); c.Box(-28, -44, 56, 86).Shade(paper, 0.1f); c.Box(-28, -44, 56, 9).Fill(0x3E6A88); for (int i = 0; i < 4; i++) c.Stroke(3, 3, 18 - i * 11, -28, 18 - i * 11, 6 + i * 5 % 9).Fill(0x4A4458); c.Box(-20, 14, 20, 20).Fill(0xB93A3E); c.Stroke(2, 2, -16, 20, -4, 20).Fill(paper.Lite); c.Stroke(2, 2, -10, 17, -10, 31).Fill(paper.Lite); });
        Item("ring_ink", c => { Hoop(c, ink, 12, 0, 8, 32, 30); c.Oval(0, -24, 14, 11).Shade(ink, 0.8f, false, 0.36f, 0.7f, true); c.Stroke(5, 2, 24, 24, 30, 38, 28, 48).Fill(ink.Base); c.Oval(28, 47, 4, 4).Fill(ink.Base); c.Stroke(2, 2, -20, -4, -26, 10).Fill(ink.Shine); });
        Item("belt_clapper", c => { Hoop(c, Ramp.Of(0x7A5A4A), 7, 0, -20, 38, 14); foreach (int m in new[] { -1, 1 }) { c.Stroke(3, 3, m * 8, -10, m * 14, 4).Fill(Rope.Lite); c.Set(m * 15, 20, m * -10); c.Box(-9, -20, 18, 44).Shade(Ramp.Of(0xB0744A), 0.4f); c.Box(-3, -12, 6, 24).Fill(0x5A3630); c.Reset(); } });
        Item("charm_puppet", c => { Ramp coat = Ramp.Of(0xC8503C); c.Stroke(3, 3, -26, -46, 26, -46).Shade(Wood, 0); foreach (float x in new[] { -22f, 0f, 22f }) c.Stroke(1, 1, x, -45, x * 0.9f, x == 0 ? -34 : -4).Fill(Rope.Lite); c.Poly(-10, -10, 10, -10, 18, 24, -18, 24).Shade(coat, 0.3f); foreach (int m in new[] { -1, 1 }) { c.Stroke(6, 5, m * 8, -7, m * 20, -2).Shade(coat, 0); c.Stroke(6, 6, m * 6, 24, m * (m < 0 ? 16 : 8), 42).Shade(Wood, 0); } c.Oval(0, -22, 12, 12).Shade(Ramp.Of(0xF0D0B0), 0.6f); c.Blob(-13, -22, -11, -36, 11, -36, 13, -22, 0, -28).Shade(ink, 0.3f); c.Dot(-4, -20, 0xFF2A2030); c.Dot(4, -20, 0xFF2A2030); c.Box(-6, 4, 12, 9).Fill(paper.Lite); });
    }

    static void TownArt()
    {
        for (int i = 0; i < TownGround.Kinds; i++) Block(i);
        Quay("town_quay_top", FieldW, 5 * Ppu, 0); Quay("town_quay_low", FieldW, 5 * Ppu, 1); Quay("town_quay_left", 7 * Ppu, FieldH, 2); Quay("town_quay_right", 7 * Ppu, FieldH, 3);
        for (int i = 0; i < 3; i++) Slabs("town_road_" + i, 44, 30, 1280 + i);
        Slabs("town_court", 190, 108, 1290);
        TownProps(); TownItems();
    }

    // ---- to look at ----

    /// <summary>hour: day, dusk or night. at: a landmark or all.</summary>
    static void TownScene(string seed, string at, string hour, string file)
    {
        Everything();
        GameFlow flow = Loaded(seed); World world = flow.World; TownDef def = world.Town; PlainMap m = PlainMap.Draw(seed, def, flow.Tuning);
        bool all = at == "all"; int W = all ? 96 * Ppu : 800, H = all ? 60 * Ppu : 450;
        Vec2 mid = all ? new Vec2(def.Width / 2, def.Height / 2) : m.Ground.Points[at] + new Vec2(0, 1);
        PixelCanvas s = Paper(W, H);
        int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y, bool flip = false) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(flip ? p.C.W - p.X : p.X), Y(y) - (int)Math.Round(p.Y), flip); }
        foreach (PlainTile t in TownGround.Of(m, def)) Put(t.Picture, t.At.X, t.At.Y);
        var things = new List<(float y, Action draw)>(); var lamps = new List<(Vec2 at, float r)>();
        void Someone(Look look, Facing f, Vec2 p) => things.Add((p.Y, () => { PixelCanvas c = Person(look, new Pose { Facing = f, Time = 2.3f }); Lay(s, made["shadow"].C, X(p.X) - 17, Y(p.Y) - 7); Lay(s, c, X(p.X) - (int)c.OriginX, Y(p.Y) - (int)c.OriginY); }));
        for (int i = 0; i < m.Props.Count; i++)
        {
            int k = i; Vec2 p = m.Ground.Solid[k].Position; bool flip = k % 2 == 1 && TownGround.Turns(m.Props[k]); things.Add((p.Y, () => Put(m.Props[k], p.X, p.Y, flip)));
            var (lamp, radius) = TownGround.LampOf(m.Props[k]); if (radius > 0) lamps.Add((p + new Vec2(flip ? -lamp.X : lamp.X, lamp.Y), radius));
        }
        for (int i = 0; i < m.Ground.Nooks.Count; i++) { int k = i; things.Add((m.Ground.Nooks[k].Y, () => Put(k % 2 == 0 ? "loot_jar" : "loot_crate", m.Ground.Nooks[k].X, m.Ground.Nooks[k].Y))); }
        foreach (Vec2 g in m.Ground.Gates.Values) things.Add((g.Y, () => Put("wild_post", g.X, g.Y)));
        foreach (VillagerDef v in def.People) { Workplace w = Wardrobe.Of(v.Trade); Someone(w.Look, w.Facing, m.Ground.Points[def.Homes[v.Id]] + v.Work - new Vec2(9, 4.3f)); }
        if (hour == "night" && !all) { Someone(Wardrobe.Watchman(0), Facing.Right, mid + new Vec2(-3.6f, -3.1f)); lamps.Add((mid + new Vec2(-3.4f, -2.4f), 2.6f)); lamps.Add((mid + new Vec2(-1.2f, -3.0f), 2.2f)); }
        Someone(Wardrobe.Self(false, true), Facing.Front, mid + new Vec2(0.8f, -2.2f)); lamps.Add((mid + new Vec2(0.8f, -1.6f), 2.2f));
        things.Sort((a, b) => b.y.CompareTo(a.y));
        foreach (var t in things) t.draw();
        // The game does this with real lights. Here it only has to look about right.
        float dark = hour == "night" ? 1 : hour == "dusk" ? 0.5f : 0;
        if (dark > 0)
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float warm = 0, wx = mid.X + (x - W / 2) / 42f, wy = mid.Y + (H / 2 - y) / 42f;
                foreach (var l in lamps) { float dx = wx - l.at.X, dy = wy - l.at.Y, d = 1 - (float)Math.Sqrt(dx * dx + dy * dy) / l.r; if (d > 0) warm += d * d * 1.1f; }
                warm = Math.Min(1, warm); uint o = s.At(x, y); float R(int shift, float night, float lamp) => Math.Min(255, (o >> shift & 255) * (1 + (night - 1) * dark + lamp * warm * dark));
                s.Put(x, y, 0xFF000000u | (uint)R(16, 0.30f, 0.75f) << 16 | (uint)R(8, 0.36f, 0.52f) << 8 | (uint)R(0, 0.62f, 0.12f));
            }
        if (all) { var q = new PixelCanvas(W / 3, H / 3); for (int y = 0; y < q.H; y++) for (int x = 0; x < q.W; x++) { int a = 0, b = 0, e = 0; for (int k = 0; k < 9; k++) { uint o = s.At(x * 3 + k % 3, y * 3 + k / 3); a += (int)(o >> 16 & 255); b += (int)(o >> 8 & 255); e += (int)(o & 255); } q.Put(x, y, 0xFF000000u | (uint)(a / 9 << 16 | b / 9 << 8 | e / 9)); } Png(file, q.Px, q.W, q.H); }
        else Png(file, s.Px, W, H, 2);
    }
}
