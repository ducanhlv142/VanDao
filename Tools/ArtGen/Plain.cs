using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The wide land outside the dike: fields that fit together in any order, what stands in them, and the gear found there.</summary>
static partial class ArtGen
{
    /// <summary>One field is 12 by 9 units. Every edge is the same earth bund, so any field can lie next to any other.</summary>
    const int FieldW = 12 * Ppu, FieldH = 9 * Ppu;

    static readonly uint[] Bund = Steps(0x5E4E3E, 0x75624A, 0x8C7856, 0x9E8A60);

    static void Field(int kind)
    {
        var c = new PixelCanvas(FieldW, FieldH);
        var r = new Random(700 + kind);
        // Noise that meets itself on the other side is not needed: the bund hides every seam.
        uint[] soil = kind == 0 ? Steps(0x3E6E72, 0x4C8078, 0x5A9276) : kind == 1 ? Steps(0x8A7048, 0x9C8250, 0xAE945A) : kind == 2 ? Steps(0x5E7A76, 0x6E8C82, 0x82A092) : kind == 3 ? Steps(0x5C7A48, 0x6C8C50, 0x7E9C58) : kind == 4 ? Steps(0x6A5242, 0x7A604A, 0x8A6E52) : kind == 5 ? Steps(0x6E8A44, 0x84A04A, 0x9CB454) : Steps(0xB08E3E, 0xC4A248, 0xD8B858);
        Earth(c, soil, 700 + kind, 44, 20);
        Ramp young = Ramp.Of(0x7CC05A), straw = Ramp.Of(0xC8AC64), grass = Ramp.Of(0x6E9A50), gold = Ramp.Of(0xE0BC54), leaf = Ramp.Of(0x5E9A50);
        switch (kind)
        {
            case 0: // rice just planted, the sky between the rows
                for (int y = 22; y < FieldH - 14; y += 15) for (int x = 18 + y / 15 % 2 * 6; x < FieldW - 14; x += 12) { int px = x + r.Next(-1, 2); c.Put(px - 1, y + 1, 0xFF2E5660); c.Put(px, y + 1, 0xFF2E5660); c.Put(px + 1, y + 1, 0xFF2E5660); Tuft(c, px, y, young, 4 + r.Next(3), r); }
                for (int i = 0; i < 60; i++) { int x = r.Next(16, FieldW - 20), y = r.Next(18, FieldH - 12); for (int k = 0; k < 4 + r.Next(6); k++) if ((c.At(x + k, y) & 0xFF00) < 0x9800) c.Put(x + k, y, 0xFF9CD0C8); }
                break;
            case 1: // cut and dry
                for (int y = 20; y < FieldH - 12; y += 13) for (int x = 16 + y / 13 % 2 * 5; x < FieldW - 12; x += 10) if (r.Next(6) != 0) { c.Put(x, y, straw.Dark); c.Put(x, y - 1, straw.Base); c.Put(x, y - 2, straw.Lite); c.Put(x + 1, y, straw.Dark); c.Put(x + 1, y - 1, straw.Lite); }
                for (int i = 0; i < 90; i++) { int x = r.Next(14, FieldW - 20), y = r.Next(16, FieldH - 12); for (int k = 0; k < 5; k++) c.Put(x + k, y + k / 3, straw.Lite); }
                break;
            case 2: // under water
                for (int i = 0; i < 230; i++) { int x = r.Next(14, FieldW - 24), y = r.Next(16, FieldH - 12), l = 4 + r.Next(14); uint k = Ink.Mix(c.At(x, y), 0xFFBCE6E2, 0.3f + 0.3f * (float)r.NextDouble()); for (int n = 0; n < l; n++) c.Put(x + n, y, k); }
                for (int i = 0; i < 26; i++) { int x = r.Next(20, FieldW - 20), y = r.Next(24, FieldH - 16); c.Oval(x, y, 4, 2).Shade(leaf, 0.5f); if (i % 4 == 0) c.Oval(x + 6, y + 2, 3, 1.6f).Shade(leaf, 0.5f); }
                for (int i = 0; i < 34; i++) Tuft(c, r.Next(14, FieldW - 14), r.Next(22, FieldH - 12), grass, 5 + r.Next(5), r);
                break;
            case 3: // left to the grass
                for (int i = 0; i < 420; i++) Tuft(c, r.Next(12, FieldW - 12), r.Next(18, FieldH - 8), i % 5 == 0 ? straw : grass, 3 + r.Next(4), r);
                for (int i = 0; i < 46; i++) Flower(c, r.Next(14, FieldW - 14), r.Next(18, FieldH - 12), new[] { 0xFFF4F0E4, 0xFFF0C85A, 0xFFD890C0 }[r.Next(3)]);
                break;
            case 4: // vegetable beds
                for (int y = 28; y < FieldH - 14; y += 32)
                {
                    for (int x = 16; x < FieldW - 14; x++) { for (int k = 0; k < 14; k++) c.Put(x, y + k, Ink.Mix(c.At(x, y + k), k < 2 ? 0xFFB8946A : 0xFF9A7854, k < 2 ? 0.6f : 0.4f)); for (int k = 14; k < 19; k++) c.Put(x, y + k, Ink.Mix(c.At(x, y + k), 0xFF3A2A30, 0.45f)); }
                    Ramp k2 = Ramp.Of(new[] { 0x6EAE58, 0x8CB84E, 0x5A9A68 }[y / 32 % 3]);
                    for (int x = 24; x < FieldW - 20; x += 15) if (r.Next(8) != 0) { c.Oval(x, y + 5, 6, 4.4f).Shade(k2, 0.7f); c.Put(x, y + 3, k2.Shine); c.Put(x - 2, y + 6, k2.Line); if (r.Next(5) == 0) Flower(c, x + 2, y - 1, 0xFFF6E07A); }
                }
                break;
            default: // standing rice, green or ripe
                Ramp ear = kind == 5 ? Ramp.Of(0xA8C85A) : gold;
                for (int y = 20; y < FieldH - 8; y += 7) for (int x = 13 + y % 3 * 2; x < FieldW - 11; x += 6) { int px = x + r.Next(-1, 2), t = 6 + r.Next(4); for (int k = 0; k < t; k++) c.Put(px + k / 4, y - k, k < 2 ? ear.Line : k < t - 3 ? ear.Dark : k < t - 1 ? ear.Base : ear.Lite); if (r.Next(3) == 0) { c.Put(px + 2, y - t + 1, ear.Shine); c.Put(px + 3, y - t + 2, ear.Base); } }
                break;
        }
        // The bund: half of it belongs to this field, half to the next one.
        for (int y = 0; y < FieldH; y++)
            for (int x = 0; x < FieldW; x++)
            {
                float wob = Noise(x / 11f, y / 11f, 720 + kind) * 3.2f;
                int ex = Math.Min(x, FieldW - 1 - x), up = y, down = FieldH - 1 - y;
                float side = 7.5f + wob, top = 7 + wob, low = 5 + wob * 0.6f;
                bool on = ex < side || up < top || down < low;
                if (on) c.Put(x, y, Pick(Bund, 0.2f + Hills(x / 20f, y / 12f, 9) * 0.9f, x, y));
                else if (up < top + 3) c.Put(x, y, Ink.Mix(c.At(x, y), 0xFF2A2030, 0.5f)); // its foot throws a shadow into the field
                else if (ex < side + 1.5f || down < low + 1) c.Put(x, y, Ink.Mix(c.At(x, y), 0xFF2A2030, 0.32f));
            }
        for (int i = 0; i < 150; i++)
        {
            bool along = r.Next(12 + 9) < 12; int x, y;
            if (along) { x = r.Next(4, FieldW - 4); y = r.Next(2) == 0 ? r.Next(5, 9) : FieldH - 1 - r.Next(3); } else { y = r.Next(10, FieldH - 1); x = r.Next(2) == 0 ? r.Next(3, 8) : FieldW - 1 - r.Next(3, 8); }
            Tuft(c, x, y, i % 4 == 0 ? straw : grass, 2 + r.Next(4), r);
        }
        Save("plain_field_" + kind, c, 0, FieldH, "ground");
    }

    /// <summary>Open water round the land, with the shore on one side of it.</summary>
    static void Shoreline(string name, int w, int h, int side) // 0 land below, 1 land above, 2 land on the right, 3 land on the left, 4 none
    {
        var c = new PixelCanvas(w, h);
        var r = new Random(760 + side);
        Water(c, DayWater, h, r, 0xFFBCE6E2, true);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float far = side == 4 ? 999 : side == 0 ? h - 1 - y : side == 1 ? y : side == 2 ? w - 1 - x : x, along = side < 2 ? x / 13f : y / 13f;
                float edge = Math.Min(along * 13, (side < 2 ? w : h) - 1 - along * 13), k = 12 + (Noise(along, side, 5) - 0.5f) * 8 * Math.Min(1, edge / 14); // the ends match
                if (far < k - 3) c.Put(x, y, Pick(Bund, 0.25f + Hills(x / 20f, y / 12f, 11) * 0.8f, x, y));
                else if (far < k) c.Put(x, y, 0xFF4A4A4C);
                else if (far < k + 1.5f) c.Put(x, y, 0xFFCFE4DE);
                else if (far < k + 7 && Noise(x / 5f, y / 3f, 8) > 0.5f) c.Put(x, y, DayWater[4]);
            }
        for (int i = 0; side < 4 && i < (w + h) / 16; i++) { int a = r.Next(6, (side < 2 ? w : h) - 6), b = 3 + r.Next(9); int x = side < 2 ? a : side == 2 ? w - 1 - b : b, y = side == 0 ? h - 1 - b : side == 1 ? b + 2 : a; Tuft(c, x, y, Ramp.Of(i % 3 == 0 ? 0xB0A868 : 0x6E9A50), 4 + r.Next(5), r); }
        Save(name, c, side == 2 ? w : 0, side == 1 ? 0 : h, "ground");
    }

    /// <summary>Trodden earth with a ragged edge. Laid one over the other they make a road or a yard.</summary>
    static void Trodden(string name, int rx, int ry, int seed)
    {
        var c = new PixelCanvas(rx * 2 + 4, ry * 2 + 4);
        uint[] steps = Steps(0x907650, 0xA48A5E, 0xB49C6C, 0xC2AC7C);
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                float u = (x - c.W / 2f) / rx, v = (y - c.H / 2f) / ry, d = (float)Math.Sqrt(u * u + v * v) + (Noise(x / 7f, y / 6f, seed) - 0.5f) * 0.36f;
                if (d > 1 || d > 0.84f && (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16 < (d - 0.84f) / 0.16f) continue;
                c.Put(x, y, Pick(steps, 0.1f + Hills(x / 18f, y / 9f, seed) * 0.95f - (d > 0.7f ? 0.2f : 0), x, y));
            }
        var r = new Random(seed);
        for (int i = 0; i < rx * ry / 260; i++) { int x = c.W / 2 + r.Next(-rx * 6 / 10, rx * 6 / 10 + 1), y = c.H / 2 + r.Next(-ry * 6 / 10, ry * 6 / 10 + 1); if (i % 3 == 0) Pebble(c, x, y, 1 + r.Next(2), Ramp.Of(0xA8A094)); else { c.Put(x, y, steps[0]); c.Put(x + 1, y, steps[0]); } }
        Save(name, c, c.W / 2, c.H / 2, "ground");
    }

    static void Thatched(PixelCanvas c, float left, float right, float eave, float ridge, float slope, int seed, Ramp straw)
    {
        c.Poly(left, eave, left + slope, ridge, right - slope, ridge, right, eave, right - 8, eave + 10, left + 8, eave + 10).Shade(straw, 0.35f, true, 0.3f, 0.62f);
        var q = new Random(seed);
        for (int i = 0; i < (right - left) * 0.7f; i++) { float t = (float)q.NextDouble(), x = left + slope * t + (right - left - 2 * slope * t) * (float)q.NextDouble(), y = eave + (ridge - eave) * t; c.Stroke(2, 1, x, y, x + (x - (left + right) / 2) * 0.05f, y + 12 + q.Next(8)).Within().Fill(q.Next(3) == 0 ? straw.Lite : straw.Dark); }
        for (float x = left + 6; x < right - 4; x += 7) c.Stroke(3, 1.4f, x, eave + 4, x + q.Next(-2, 3), eave + 15 + q.Next(6)).Fill(q.Next(3) == 0 ? straw.Lite : straw.Dark);
        c.Stroke(9, 9, left + slope - 5, ridge, right - slope + 5, ridge).Shade(straw.Darker(0.18f), 0.4f, true);
        for (float x = left + slope + 4; x < right - slope; x += 16) c.Stroke(3, 3, x - 3, ridge + 7, x + 3, ridge - 7).Fill(Rope.Lite);
    }

    static void Walls(PixelCanvas c, float left, float right, float top, float foot, Ramp mud, int seed)
    {
        c.Box(left, top, right - left, foot - top).Shade(mud, 0.12f, true, 0.2f, 0.74f);
        var q = new Random(seed);
        for (int i = 0; i < 10; i++) { float x = left + 6 + q.Next((int)(right - left - 16)), y = top + 12 + q.Next(Math.Max(1, (int)(foot - top - 22))); c.Stroke(1.6f, 1, x, y, x + 5, y + 5, x + 3, y + 11).Within().Fill(mud.Dark); }
        for (float x = left; x <= right; x += (right - left) / 3) c.Stroke(6, 6, x, top, x, foot + 2).Shade(OldWood, 0, true);
    }

    static void PlainProps()
    {
        Ramp thatch = Ramp.Of(0xC09A58), mud = Ramp.Of(0xBC9A74), brick = Ramp.Of(0xA8594A), cream = Ramp.Of(0xE4D6B4), darkLeaf = Ramp.Of(0x34644A), midLeaf = Ramp.Of(0x4E8650), topLeaf = Ramp.Of(0x74A858);
        Prop("plain_inn", -176, -300, 176, 74, c =>
        {
            c.Box(-128, 34, 256, 18).Shade(Rock, 0.1f, true);
            Walls(c, -118, 118, -112, 38, cream, 3);
            c.Box(-54, -84, 108, 122).Fill(0x2A1E2C); c.Box(-46, -76, 92, 60).Fill(0x5E3A34); c.Oval(0, -30, 34, 26).Within().Fill(0xC8804A); c.Oval(0, -28, 18, 15).Within().Fill(0xF4C46A); // a fire inside
            c.Box(-60, -8, 120, 12).Shade(Wood, 0.2f, true); c.Box(-54, 4, 108, 34).Shade(OldWood, 0.1f, true); for (int i = 0; i < 5; i++) c.Stroke(2, 2, -44 + i * 22, 6, -44 + i * 22, 36).Within().Fill(OldWood.Line);
            foreach (int m in new[] { 0, 1, 2 }) { c.Oval(-38 + m * 18, -12, 7, 5).Shade(cream, 0.6f, true); }
            foreach (int m in new[] { -1, 1 }) { c.Box(m * 86 - 17, -72, 34, 38).Shade(OldWood, 0, true); c.Box(m * 86 - 13, -68, 26, 30).Fill(0xE8B45E); for (int i = 0; i < 3; i++) c.Box(m * 86 - 8 + i * 8, -68, 2, 30).Fill(OldWood.Dark); }
            Thatched(c, -168, 168, -112, -226, 42, 5, thatch);
            foreach (int m in new[] { 0, 1, 2 }) c.Poly(-50 + m * 34, -106, -20 + m * 34, -106, -20 + m * 34, -74, -35 + m * 34, -66, -50 + m * 34, -74).Shade(m == 1 ? cream : Scarlet, 0.1f, true); // the cloth over the door
            c.Stroke(7, 7, 140, 52, 140, -150).Shade(Wood, 0, true); c.Poly(144, -146, 172, -146, 172, -58, 158, -50, 144, -58).Shade(Scarlet, 0.1f, true); c.Oval(158, -104, 9, 9).Fill(cream.Lite); c.Stroke(3, 3, 158, -84, 158, -68).Fill(cream.Lite);
            c.Blob(-160, 58, -166, 28, -148, 16, -130, 28, -134, 58).Shade(Ramp.Of(0x7A5A4C), 0.6f, true); c.Oval(-148, 24, 13, 5).Fill(0x2A3A50);
        }, 0, "lit", true, c => { foreach (var (x, y, s) in new[] { (64f, -250f, 9f), (74f, -268f, 11f), (68f, -286f, 9f) }) c.Oval(x, y, s, s * 0.7f).Fill((px, py, old) => old >> 24 == 255 ? old : 0x70C8C4D0); });
        Prop("plain_house", -128, -236, 128, 62, c =>
        {
            Walls(c, -84, 84, -92, 44, mud, 8);
            c.Box(-20, -64, 40, 108).Shade(OldWood, 0.1f, true); c.Stroke(2, 2, 0, -62, 0, 42).Fill(OldWood.Line); c.Oval(8, -8, 3, 3).Fill(Brass.Base);
            c.Box(40, -56, 28, 28).Fill(0x2A1E2C); for (int i = 0; i < 3; i++) c.Box(45 + i * 8, -56, 3, 28).Fill(OldWood.Base);
            Thatched(c, -122, 122, -88, -184, 34, 9, thatch.Darker(0.08f));
            for (int i = 0; i < 6; i++) c.Oval(-72 + i * 6, -40 + i % 2 * 9, 4, 7).Shade(Ramp.Of(0xE0B050), 0.6f, true); // maize hung to dry
            c.Oval(98, 40, 22, 12).Shade(Straw, 0.3f, true); c.Oval(98, 37, 15, 7).Fill(0xD8743C);
        });
        Prop("plain_sluice", -168, -196, 168, 78, c =>
        {
            foreach (int m in new[] { -1, 1 }) { c.Poly(m * 52, -100, m * 96, -92, m * 150, -8, m * 156, 48, m * 52, 56).Shade(m < 0 ? Rock : Rock.Darker(0.18f), 0.2f, true); for (int i = 0; i < 5; i++) c.Stroke(2, 2, m * 54, -70 + i * 24, m * (108 + i * 11), -66 + i * 24).Within().Fill(Rock.Line); Mossy(c, m * 104, 34, 54, 22, 4 + m); }
            c.Box(-52, -90, 104, 148).Fill(0x1E2A40); c.Box(-46, -64, 92, 100).Shade(OldWood, 0.05f, true); for (int i = 0; i < 4; i++) c.Stroke(2, 2, -46, -44 + i * 22, 46, -44 + i * 22).Within().Fill(OldWood.Line);
            c.Box(-46, -30, 92, 9).Within().Shade(Iron, 0, true); c.Box(-46, 12, 92, 9).Within().Shade(Iron, 0, true);
            c.Poly(-52, 36, 52, 36, 70, 72, -70, 72).Fill(0x3A6A8E); for (int i = 0; i < 6; i++) c.Stroke(3, 2, -40 + i * 15, 38, -46 + i * 18, 66).Fill(0xBCE0E4);
            foreach (int m in new[] { -1, 1 }) c.Stroke(12, 11, m * 56, 50, m * 56, -160).Shade(Wood, 0, true);
            c.Stroke(12, 12, -74, -158, 74, -158).Shade(Wood, 0.2f, true); c.Stroke(8, 8, -58, -122, 58, -122).Shade(OldWood, 0.2f, true); foreach (float x in new[] { -26f, 26f }) c.Stroke(4, 4, x, -120, x, -62).Fill(Iron.Dark);
            c.Oval(0, -122, 25, 25).Shade(Wood, 0.6f, true); c.Oval(0, -122, 16, 16).Fill(0x3A2A34); for (int i = 0; i < 4; i++) { float a = i * 0.785f, u = (float)Math.Cos(a) * 23, v = (float)Math.Sin(a) * 23; c.Stroke(4, 4, -u, -122 - v, u, -122 + v).Shade(Wood, 0); }
            c.Poly(82, -92, 118, -92, 118, -50, 82, -50).Shade(cream, 0.1f, true); for (int i = 0; i < 4; i++) c.Stroke(2, 2, 88, -84 + i * 9, 112 - i * 4, -84 + i * 9).Fill(0x5A4048); // the board of rules
        });
        Prop("plain_roof", -134, -96, 134, 60, c =>
        {
            c.Oval(0, 32, 124, 26).Fill(0x35607E); c.Oval(-6, 30, 104, 18).Fill(0x4C88A0);
            Ramp old = Ramp.Of(0x9A805C); c.Set(0, 8, -7); Thatched(c, -108, 108, 14, -72, 32, 14, old); c.Reset();
            c.Poly(18, -34, 48, -44, 58, -16, 30, -8).Fill(0x241A2A); c.Stroke(5, 5, 20, -28, 52, -18).Within().Shade(OldWood, 0); // a hole somebody broke from inside
            c.Stroke(5, 5, -84, 38, -70, -78).Shade(Wood, 0, true); Mossy(c, -40, -16, 50, 26, 5); Mossy(c, 70, 6, 34, 16, 8);
            foreach (float x in new[] { -110f, -60f, 40f, 96f }) c.Stroke(3, 2, x - 10, 42, x + 10, 42).Fill(0xCFE8E8);
            foreach (float x in new[] { -118f, 108f, 120f }) c.Stroke(4, 2, x, 46, x - 3, 6, x + 4, -12).Fill(0x7A9A56);
        });
        Prop("plain_mound", -50, -78, 50, 34, c =>
        {
            Ramp turf = Ramp.Of(0x6C8A4E); c.Blob(-42, 26, -38, -10, 0, -34, 38, -10, 42, 26, 0, 32).Shade(turf, 0.7f, true, 0.3f, 0.6f);
            var q = new Random(6); for (int i = 0; i < 16; i++) { float x = -32 + q.Next(64), y = -14 + q.Next(34); c.Stroke(2, 1, x, y, x + q.Next(-2, 3), y - 9).Fill(i % 3 == 0 ? turf.Shine : turf.Lite); }
            c.Poly(-13, 24, -14, -28, 0, -36, 14, -28, 13, 24).Shade(Rock, 0.2f, true); c.Stroke(2, 2, 0, -20, 0, 8).Fill(Rock.Line); // no name on it
            foreach (float x in new[] { -4f, 0f, 4f }) { c.Stroke(1.4f, 1.4f, x, 30, x, 14).Fill(0xB93A3E); c.Dot(x, 13, 0xFFFFB652); }
        }, 0);
        Prop("plain_well", -74, -146, 74, 42, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Stroke(9, 8, m * 44, 10, m * 40, -112).Shade(OldWood, 0, true);
            c.Blob(-50, -20, 50, -20, 54, 22, 0, 36, -54, 22).Shade(brick, 0.3f, true); for (int row = 0; row < 3; row++) { c.Stroke(2, 2, -52, -2 + row * 12, 52, -2 + row * 12).Within().Fill(brick.Line); for (int i = -3; i <= 3; i++) c.Stroke(2, 2, i * 16 + row % 2 * 8, -2 + row * 12, i * 16 + row % 2 * 8, 10 + row * 12).Within().Fill(brick.Line); }
            c.Oval(0, -20, 50, 17).Shade(Rock, 0.4f, true); c.Oval(0, -20, 38, 11).Fill(0x141A30); c.Oval(-6, -16, 16, 4).Fill(0x3A6484);
            c.Stroke(9, 9, -48, -108, 48, -108).Shade(Wood, 0.2f, true); c.Stroke(2.4f, 2.4f, 6, -104, 6, -46).Fill(Rope.Base); c.Poly(-6, -48, 18, -48, 15, -28, -3, -28).Shade(Wood, 0.2f, true); Binding(c, -4, 14, -114, 2);
            Mossy(c, -30, 14, 24, 14, 3);
        }, 50);
        Prop("plain_banyan", -218, -372, 218, 62, c =>
        {
            Ramp bark = Ramp.Of(0x7A6458);
            c.Poly(-52, -170, 52, -170, 48, -60, 74, 20, 108, 40, 50, 36, 26, 52, 0, 36, -34, 54, -52, 34, -106, 42, -72, 18, -48, -60).Shade(bark, 0.1f, true, 0.26f, 0.6f); Grain(c, bark, 60, -46, 46, -160, 10, 19);
            foreach (float x in new[] { -28f, -6f, 18f, 34f }) c.Stroke(3, 5, x, -170, x - 4, -70, x * 1.5f, 34).Within().Fill(bark.Line);
            c.Stroke(26, 12, -30, -150, -96, -206, -150, -220).Shade(bark, 0.2f, true); c.Stroke(26, 12, 30, -150, 98, -200, 156, -210).Shade(bark, 0.2f, true);
            c.Blob(-20, 28, -22, -20, 0, -42, 22, -20, 20, 28).Fill(0x241A28); c.Box(-9, 4, 18, 14).Shade(Rock, 0.2f, true); c.Stroke(2, 2, 0, 4, 0, -10).Fill(0xB93A3E); c.Dot(0, -11, 0xFFFFC46A); // an altar in the hollow
            foreach (var (x, y, w, h, k) in new[] { (-130f, -212f, 74f, 40f, 0), (132f, -206f, 74f, 40f, 0), (0f, -200f, 80f, 36f, 0), (-92f, -258f, 80f, 48f, 1), (90f, -256f, 80f, 48f, 1), (0f, -262f, 84f, 50f, 1), (-52f, -308f, 76f, 44f, 2), (50f, -312f, 74f, 42f, 2), (0f, -338f, 56f, 28f, 2) })
            {
                Ramp r = k == 0 ? darkLeaf : k == 1 ? midLeaf : topLeaf; c.Oval(x, y, w, h).Shade(r, 0.9f, false, 0.3f, 0.62f);
                var q = new Random((int)(x * 3 + y)); for (int i = 0; i < 40; i++) { double a = q.NextDouble() * 6.28; float d = 0.35f + 0.72f * (float)q.NextDouble(); c.Oval(x + (float)Math.Cos(a) * w * d, y + (float)Math.Sin(a) * h * d, 5, 3.2f).Fill(i % 5 == 0 ? r.Shine : i % 2 == 0 ? r.Lite : r.Dark); }
            }
            for (int i = 0; i < 13; i++) { float x = -168 + i * 28; if (Math.Abs(x) < 50) continue; c.Stroke(3, 2, x, -196 + i % 3 * 8, x + 3, -130 + i % 4 * 22).Fill(i % 2 == 0 ? bark.Dark : bark.Base); } // roots that hang from the air
            foreach (var (x, y) in new[] { (-88f, -170f), (-60f, -158f), (74f, -164f), (108f, -172f) }) { c.Stroke(2, 2, x, y - 16, x, y).Fill(Rope.Dark); c.Poly(x - 6, y, x + 6, y, x + 4, y + 22, x, y + 17, x - 4, y + 22).Shade(Scarlet, 0.1f); } // wishes tied on
        });
        Prop("plain_kiln", -178, -214, 178, 72, c =>
        {
            Ramp clay = Ramp.Of(0xA0664E); c.Blob(-120, 50, -126, -70, -66, -142, 66, -142, 126, -70, 120, 50).Shade(clay, 0.6f, true, 0.28f, 0.6f);
            for (int row = 0; row < 11; row++) { c.Stroke(2, 2, -126, 34 - row * 16, 126, 34 - row * 16).Within().Fill(clay.Dark); for (int i = -5; i <= 5; i++) c.Stroke(2, 2, i * 24 + row % 2 * 12, 34 - row * 16, i * 24 + row % 2 * 12, 18 - row * 16).Within().Fill(clay.Dark); }
            c.Box(-26, -196, 52, 62).Shade(clay.Darker(0.15f), 0.2f, true); c.Box(-32, -202, 64, 12).Shade(clay, 0, true); c.Oval(0, -198, 20, 4).Fill(0x1E1626);
            c.Blob(-42, 52, -44, -20, 0, -66, 44, -20, 42, 52).Shade(Rock.Darker(0.2f), 0.3f, true); c.Blob(-31, 52, -32, -14, 0, -50, 32, -14, 31, 52).Fill(0x1E1420); c.Oval(0, 40, 24, 8).Within().Fill(0x5A3038);
            foreach (var (x, y) in new[] { (-152f, 52f), (-128f, 58f), (-140f, 34f) }) { c.Blob(x - 13, y - 22, x + 13, y - 22, x + 18, y - 6, x + 9, y + 8, x - 9, y + 8, x - 18, y - 6).Shade(Ramp.Of(0x7A8A88), 0.5f, true, 0.3f, 0.6f, true); c.Oval(x, y - 22, 10, 4).Fill(0x241C30); }
            for (int row = 0; row < 3; row++) for (int i = 0; i < 3 - row; i++) c.Box(126 + i * 16 + row * 8, 44 - row * 12, 15, 11).Shade(brick, 0, true);
            Mossy(c, -80, 36, 40, 18, 7);
        });
        Prop("plain_tower", -112, -352, 112, 50, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Stroke(10, 9, m * 46, -214, m * 52, -4).Shade(OldWood, 0, true);
            for (int i = 0; i < 3; i++) { float y = -200 + i * 66; c.Stroke(6, 6, -48, y, 48, y + 60).Shade(OldWood, 0); c.Stroke(6, 6, 48, y, -48, y + 60).Shade(OldWood, 0); }
            foreach (int m in new[] { -1, 1 }) c.Stroke(13, 11, m * 62, -220, m * 74, 38).Shade(Wood, 0, true);
            c.Stroke(4, 4, -12, -206, -16, 40).Shade(Wood, 0, true); c.Stroke(4, 4, 14, -206, 14, 40).Shade(Wood, 0, true); for (int i = 0; i < 12; i++) c.Stroke(4, 4, -15, -194 + i * 19, 14, -194 + i * 19).Shade(Wood, 0);
            c.Box(-84, -224, 168, 15).Shade(Wood, 0.2f, true); for (int i = 0; i < 7; i++) c.Stroke(5, 5, -78 + i * 26, -222, -78 + i * 26, -252).Shade(OldWood, 0, true); c.Stroke(6, 6, -84, -254, 84, -254).Shade(Wood, 0.2f, true);
            foreach (int m in new[] { -1, 1 }) c.Stroke(8, 8, m * 62, -252, m * 58, -300).Shade(Wood, 0, true);
            c.Oval(0, -276, 17, 17).Shade(Brass, 0.7f, true); c.Oval(0, -276, 6, 6).Fill(Brass.Line); c.Stroke(2, 2, 0, -302, 0, -290).Fill(Rope.Dark); // a gong nobody has struck for a while
            Thatched(c, -98, 98, -296, -344, 48, 21, thatch.Darker(0.15f));
            Binding(c, -74, -58, -120, 3); Binding(c, 58, 74, -120, 3);
        }, 88);
        Prop("plain_pond", -168, -146, 168, 146, c =>
        {
            var edge = new List<float>(); var inner = new List<float>(); for (int i = 0; i < 24; i++) { double a = i * Math.PI / 12; float d = 1 + (i * 37 % 11 - 5) * 0.012f; edge.Add((float)Math.Cos(a) * 162 * d); edge.Add((float)Math.Sin(a) * 138 * d); inner.Add((float)Math.Cos(a) * 148 * d); inner.Add((float)Math.Sin(a) * 124 * d); }
            c.Blob(edge.ToArray()).Fill(0x6A5C44); c.Blob(inner.ToArray()).Fill((x, y, old) => Pick(DayWater, 0.2f + Hills(x / 26f, y / 9f, 4) * 0.7f, x, y));
            Ramp pad = Ramp.Of(0x5EA060), pink = Ramp.Of(0xE88AB0), white = Ramp.Of(0xF4E4EC);
            var q = new Random(12);
            for (int i = 0; i < 34; i++) { double a = q.NextDouble() * 6.28; float d = (float)Math.Sqrt(q.NextDouble()) * 0.86f, x = (float)Math.Cos(a) * 138 * d, y = (float)Math.Sin(a) * 114 * d, s = 12 + q.Next(13); c.Oval(x + 2, y + 4, s, s * 0.6f).Fill(0x22405C); c.Oval(x, y, s, s * 0.6f).Shade(i % 4 == 0 ? pad.Darker(0.15f) : pad, 0.5f); c.Poly(x, y, x + s, y - s * 0.3f, x + s, y + s * 0.1f).Fill(0x31547C); c.Dot(x, y, pad.Shine); }
            foreach (var (x, y, k) in new[] { (-84f, -40f, 0), (-30f, 34f, 1), (52f, -58f, 0), (88f, 20f, 0), (14f, 78f, 1), (-74f, 58f, 0), (0f, -86f, 0) })
            {
                Ramp p = k == 0 ? pink : white; c.Stroke(3, 3, x, y, x, y - 20).Fill(pad.Dark);
                foreach (float a in new[] { -14f, 14f, -8f, 8f, 0f }) c.Blob(x, y - 16, x + a - 6, y - 28, x + a, y - 42 + Math.Abs(a) * 0.6f, x + a + 6, y - 28).Shade(p, 0.5f); c.Oval(x, y - 22, 4, 3).Fill(0xF6D05A);
            }
        }, 0, "lit", false);

        Prop("plain_tree", -92, -268, 92, 30, c => // a fig that shades the bund
        {
            Ramp bark = Ramp.Of(0x86664E); c.Poly(-15, -140, 13, -140, 15, -40, 36, 8, 12, 4, -2, 15, -14, 4, -38, 10, -17, -40).Shade(bark, 0.05f, true, 0.26f, 0.6f); c.Stroke(12, 6, -4, -110, -44, -150).Shade(bark, 0.2f); c.Stroke(12, 6, 6, -118, 46, -156).Shade(bark, 0.2f); Grain(c, bark, 16, -12, 12, -130, -10, 5);
            foreach (var (x, y, w, h, k) in new[] { (-46f, -152f, 40f, 27f, 0), (48f, -156f, 38f, 27f, 0), (0f, -150f, 42f, 24f, 0), (-28f, -192f, 46f, 32f, 1), (34f, -196f, 42f, 30f, 1), (2f, -230f, 44f, 28f, 2) }) { Ramp r = k == 0 ? darkLeaf : k == 1 ? midLeaf : topLeaf; c.Oval(x, y, w, h).Shade(r, 0.9f, false, 0.3f, 0.62f); var q = new Random((int)(x * 7 + y)); for (int i = 0; i < 18; i++) { double a = q.NextDouble() * 6.28; float d = 0.5f + 0.55f * (float)q.NextDouble(); c.Oval(x + (float)Math.Cos(a) * w * d, y + (float)Math.Sin(a) * h * d, 4.4f, 3).Fill(i % 5 == 0 ? r.Shine : i % 2 == 0 ? r.Lite : r.Dark); } }
        }, 42);
        Prop("plain_bamboo", -96, -306, 96, 26, c =>
        {
            Ramp cane = Ramp.Of(0x94B25A), old = Ramp.Of(0xB8A45C); var q = new Random(15);
            foreach (var (x, lean, tall) in new[] { (-36f, -34f, 214f), (34f, 38f, 220f), (-20f, -14f, 256f), (18f, 20f, 262f), (-6f, 4f, 282f), (-46f, -50f, 170f), (46f, 54f, 176f), (6f, -8f, 240f) })
            {
                Ramp k = tall < 200 ? old : cane; c.Stroke(8, 4, x, 8, x + lean * 0.35f, -tall * 0.5f, x + lean, -tall).Shade(k, 0, false, 0.3f, 0.6f);
                for (int i = 1; i < 7; i++) { float t = i / 7f, px = x + lean * t * (0.4f + 0.6f * t), py = 8 - (tall + 8) * t; c.Stroke(2, 2, px - 5, py, px + 5, py).Fill(k.Line); if (i > 2) for (int n = 0; n < 5; n++) { int m = n % 2 * 2 - 1; float lx = px + m * (6 + q.Next(18)), ly = py - 8 + q.Next(20); Ramp l = n % 3 == 0 ? topLeaf : midLeaf; c.Poly(px, py, lx, ly - 3, lx + m * 13, ly + 7, lx - m * 2, ly + 4).Fill(n % 4 == 0 ? l.Shine : n % 2 == 0 ? l.Lite : l.Dark); } }
            }
            for (int i = 0; i < 12; i++) c.Stroke(4, 1.6f, -48 + i * 9, 12, -52 + i * 10, -6 - i % 3 * 6).Fill(i % 2 == 0 ? midLeaf.Base : midLeaf.Dark);
        }, 54);
        Prop("plain_stack", -86, -186, 86, 40, c => // straw round a pole
        {
            c.Stroke(6, 5, 0, -120, 0, -178).Shade(Wood, 0, true); c.Blob(-68, 30, -74, -30, -52, -100, 0, -156, 52, -100, 74, -30, 68, 30, 0, 38).Shade(Straw, 0.5f, true, 0.3f, 0.6f);
            var q = new Random(4); for (int i = 0; i < 120; i++) { float x = -66 + q.Next(132), y = -140 + q.Next(160); c.Stroke(2, 1, x * 0.94f, y, x, y + 14).Within().Fill(q.Next(3) == 0 ? Straw.Shine : Straw.Dark); }
            c.Poly(-24, -138, 0, -160, 24, -138, 14, -128, -14, -128).Shade(Straw.Darker(0.2f), 0.3f, true); c.Blob(28, 34, 30, 0, 56, -10, 66, 32).Within().Fill(Straw.Line); for (int i = 0; i < 16; i++) c.Stroke(2, 1, -70 + i * 9, 32, -76 + i * 10, 38).Fill(Straw.Lite);
        }, 0);
        Prop("plain_palm", -78, -340, 78, 24, c => // an areca, thin and very tall
        {
            Ramp trunk = Ramp.Of(0xA89A84); c.Stroke(15, 9, 0, 8, 5, -120, 0, -256).Shade(trunk, 0.05f, true); for (int i = 0; i < 17; i++) c.Stroke(2, 2, -8, -4 - i * 14, 11, -6 - i * 14).Within().Fill(trunk.Dark); c.Stroke(12, 9, 0, -252, 0, -282).Shade(topLeaf, 0.1f, true);
            foreach (var (x, y) in new[] { (-66f, -262f), (-58f, -302f), (-26f, -330f), (26f, -332f), (58f, -304f), (66f, -264f), (0f, -334f) }) { float mx = x * 0.55f, my = Math.Min(y, -300) - 12; c.Stroke(4, 2, 0, -282, mx, my, x, y).Fill(midLeaf.Dark); for (int i = 1; i < 9; i++) { float t = i / 9f, px = 2 * (1 - t) * t * mx * 1.2f + t * t * x, py = (1 - t) * (1 - t) * -282 + 2 * (1 - t) * t * my + t * t * y; c.Poly(px - 2, py, px + 3, py, px + x * 0.12f, py + 17).Fill(i % 2 == 0 ? midLeaf.Lite : midLeaf.Base); } }
            for (int i = 0; i < 6; i++) c.Oval(-9 + i * 4, -252 + i % 2 * 7, 4, 5).Shade(Ramp.Of(0xE08A3C), 0.6f);
        }, 22);
        Prop("plain_bush", -50, -70, 50, 20, c =>
        {
            foreach (var (x, y, w, k) in new[] { (-20f, -14f, 24f, 0), (21f, -13f, 24f, 0), (0f, -34f, 28f, 1), (-12f, -44f, 17f, 2) }) { Ramp r = k == 0 ? darkLeaf : k == 1 ? midLeaf : topLeaf; c.Oval(x, y, w, w * 0.8f).Shade(r, 0.9f, false, 0.3f, 0.62f); var q = new Random((int)(x + 50)); for (int i = 0; i < 12; i++) { double a = q.NextDouble() * 6.28; c.Oval(x + (float)Math.Cos(a) * w * 0.8f, y + (float)Math.Sin(a) * w * 0.6f, 4, 2.8f).Fill(i % 3 == 0 ? r.Shine : r.Dark); } }
            foreach (var (x, y) in new[] { (-26f, -18f), (14f, -36f), (28f, -8f), (-4f, -12f), (-10f, -50f) }) c.Oval(x, y, 4, 4).Fill(0xF0C0D0);
        }, 34);
        Prop("plain_stall", -48, -84, 48, 16, c => // bowls on a low table
        {
            foreach (float x in new[] { -34f, 34f }) c.Stroke(6, 6, x, -24, x, 8).Shade(OldWood, 0, true); c.Box(-42, -34, 84, 11).Shade(Wood, 0.2f, true);
            c.Blob(-34, -36, -38, -56, -22, -64, -6, -56, -10, -36).Shade(Iron, 0.6f, true); c.Oval(-22, -58, 13, 4).Fill(0xE8D8B0); foreach (var (x, y) in new[] { (12f, -38f), (28f, -38f), (20f, -47f) }) { c.Poly(x - 9, y - 5, x + 9, y - 5, x + 5, y + 3, x - 5, y + 3).Shade(cream, 0.3f, true); c.Oval(x, y - 5, 8, 2.6f).Fill(0xD89A4C); }
        }, 40, "lit", true, c => { foreach (var (x, y, s) in new[] { (-24f, -70f, 4f), (-19f, -77f, 5f) }) c.Oval(x, y, s, s * 0.7f).Fill((px, py, old) => old >> 24 == 255 ? old : 0x80E4E4EC); });
        Prop("plain_pole", -66, -66, 66, 14, c => // two baskets and the pole between them
        {
            foreach (int m in new[] { -1, 1 }) { foreach (float x in new[] { -16f, 16f }) c.Stroke(2, 2, m * 40, -56, m * 40 + x, -20).Fill(Rope.Dark); c.Poly(m * 40 - 20, -24, m * 40 + 20, -24, m * 40 + 14, 6, m * 40 - 14, 6).Shade(Straw, 0.2f, true); c.Oval(m * 40, -24, 19, 6).Fill(m < 0 ? 0x4A7480 : 0x8A3A48); }
            c.Oval(-46, -29, 6, 6).Shade(Brass, 0.7f); c.Poly(-40, -26, -36, -42, -28, -40, -28, -25).Shade(cream, 0.1f, true); c.Oval(34, -29, 7, 5).Shade(Leaf, 0.7f); c.Oval(46, -29, 6, 6).Shade(Scarlet, 0.7f);
            c.Stroke(6, 6, -58, -52, 0, -60, 58, -52).Shade(Wood, 0.2f, true);
        }, 58);
        Prop("plain_bundles", -54, -58, 54, 14, c => { foreach (var (x, y) in new[] { (-20f, -6f), (22f, -5f), (0f, -26f) }) { c.Oval(x, y, 24, 13).Shade(Straw, 0.5f, true); for (int i = 0; i < 8; i++) c.Stroke(2, 1, x - 20 + i * 5, y - 5 + i % 3 * 4, x - 14 + i * 5, y - 3 + i % 3 * 4).Within().Fill(i % 2 == 0 ? Straw.Shine : Straw.Dark); c.Stroke(4, 4, x + 6, y - 12, x + 9, y + 12).Within().Fill(Rope.Line); } }, 42);
        Prop("plain_drum", -44, -86, 44, 14, c => { foreach (int m in new[] { -1, 1 }) c.Stroke(6, 6, m * 14, -36, m * 26, 8).Shade(OldWood, 0, true); c.Blob(-30, -66, 30, -66, 36, -46, 28, -24, -28, -24, -36, -46).Shade(Scarlet, 0.5f, true); c.Oval(0, -66, 30, 12).Shade(cream, 0.3f, true); c.Oval(0, -66, 13, 5).Fill(0xD0A878); for (int i = 0; i < 6; i++) c.Oval(-26 + i * 10.4f, -53 + (i == 0 || i == 5 ? -4 : 1), 3, 3).Fill(0xF0CC84); c.Stroke(5, 5, -8, -72, 20, -82).Shade(Wood, 0.2f, true); }, 32);
        Prop("loot_jar", -34, -64, 34, 12, c => { c.Blob(-14, -44, 14, -44, 27, -24, 20, 4, -20, 4, -27, -24).Shade(Ramp.Of(0x9A5E48), 0.5f, true, 0.3f, 0.6f, true); c.Oval(0, -45, 15, 6).Shade(Ramp.Of(0xB8785A), 0.4f, true); c.Blob(-17, -46, -10, -58, 10, -58, 17, -46).Shade(Cloth, 0.3f, true); c.Stroke(3, 3, -14, -45, 14, -45).Fill(0xB93A3E); c.Stroke(2, 2, 8, -34, 13, -20, 7, -8).Within().Fill(0x5A3438); }, 26);
        Prop("loot_nest", -40, -36, 40, 14, c => { c.Oval(0, -8, 34, 16).Shade(Straw.Darker(0.2f), 0.5f, true); c.Oval(0, -12, 24, 9).Fill(0x4A3638); foreach (float x in new[] { -10f, 8f, 0f }) c.Oval(x, -14 + (x == 0 ? 3 : 0), 7, 8).Shade(Ramp.Of(0xD8E4DC), 0.6f); var q = new Random(3); for (int i = 0; i < 20; i++) { double a = q.NextDouble() * 6.28; float x = (float)Math.Cos(a) * 30, y = -8 + (float)Math.Sin(a) * 13; c.Stroke(2, 1, x, y, x + q.Next(-12, 13), y + q.Next(-6, 7)).Fill(i % 2 == 0 ? Straw.Lite : Straw.Dark); } }, 34);

        Prop("foe_buffalo", -92, -122, 98, 16, c =>
        {
            Ramp hide = Ramp.Of(0x5E5A68), dark = hide.Darker(0.35f), horn = Ramp.Of(0x3E3848);
            foreach (float x in new[] { -42f, 36f }) c.Stroke(15, 11, x, -30, x + 3, 5).Shade(dark, 0, true);
            c.Blob(-76, -28, -80, -74, -40, -98, 20, -96, 54, -78, 58, -30, 10, -10, -46, -12).Shade(hide, 0.7f, true, 0.3f, 0.58f);
            foreach (float x in new[] { -58f, 22f }) { c.Stroke(18, 12, x, -28, x, 5).Shade(hide, 0, true); c.Box(x - 8, 1, 16, 6).Fill(0x241C2C); }
            c.Blob(34, -76, 62, -82, 88, -54, 92, -32, 76, -22, 46, -34).Shade(hide, 0.5f, true); c.Oval(86, -33, 8, 9).Shade(Ramp.Of(0x8E808C), 0.6f, true); c.Dot(84, -34, 0xFF241C2C); c.Dot(90, -33, 0xFF241C2C); Hoop(c, Brass, 3, 88, -24, 5, 5);
            c.Stroke(11, 3, 56, -78, 34, -98, 6, -106, -10, -98).Shade(horn, 0.5f, true, 0.3f, 0.6f); c.Stroke(11, 3, 62, -80, 78, -104, 70, -117).Shade(horn, 0.5f, true, 0.3f, 0.6f);
            c.Poly(44, -72, 28, -70, 34, -58, 48, -62).Shade(hide.Darker(0.2f), 0.2f, true); c.Oval(66, -58, 4, 4).Fill(0xE8503C); c.Oval(67, -58, 1.6f, 1.6f).Fill(0x2A1020);
            c.Blob(-60, -20, -50, -34, 0, -30, 30, -18, 0, -11, -40, -12).Within().Fill(0x8A7050); c.Stroke(4, 3, -76, -70, -90, -52, -86, -28).Shade(dark, 0); c.Oval(-86, -24, 4, 7).Fill(0x241C2C);
            foreach (var (x, y) in new[] { (-50f, -76f), (-20f, -84f), (6f, -70f) }) c.Stroke(3, 2, x, y, x - 4, y + 16).Within().Fill(hide.Dark);
        }, 70);
        Prop("foe_scarecrow", -82, -190, 82, 16, c =>
        {
            Ramp rag = Ramp.Of(0x6A5A78), straw = Straw;
            c.Stroke(9, 8, 0, 6, 0, -150).Shade(OldWood, 0, true); c.Stroke(8, 8, -70, -112, 70, -118).Shade(OldWood, 0.2f, true);
            c.Poly(-24, -122, 24, -122, 32, -62, 38, -20, 22, -30, 12, -14, -2, -30, -16, -12, -24, -30, -38, -18, -30, -62).Shade(rag, 0.3f, true, 0.28f, 0.6f); c.Stroke(17, 13, -20, -114, -58, -110).Shade(rag, 0.2f, true); c.Stroke(17, 13, 20, -116, 58, -116).Shade(rag.Darker(0.15f), 0.2f, true);
            foreach (int m in new[] { -1, 1 }) for (int i = 0; i < 6; i++) c.Stroke(3, 1.4f, m * 60, -113, m * (74 + i % 2 * 5), -126 + i * 6).Fill(i % 2 == 0 ? straw.Lite : straw.Dark);
            for (int i = 0; i < 9; i++) c.Stroke(3, 1.4f, -26 + i * 6.4f, -26, -30 + i * 7.4f, -6 + i % 3 * 5).Fill(i % 2 == 0 ? straw.Lite : straw.Dark); c.Stroke(5, 5, -28, -74, 28, -74).Within().Shade(Rope, 0); c.Box(8, -64, 14, 13).Within().Fill(0x9A4A44); c.Oval(-14, -52, 5, 5).Within().Fill(rag.Line);
            c.Oval(0, -138, 22, 21).Shade(Cloth, 0.6f, true); foreach (float x in new[] { -8f, 8f }) { c.Oval(x, -138, 5, 5).Fill(0x2A1A28); c.Dot(x, -138, 0xFFFF8A3C); } c.Stroke(2, 2, -10, -126, -4, -123, 2, -127, 10, -124).Fill(0x5A3038);
            c.Blob(-54, -144, -10, -186, 10, -186, 54, -144, 0, -136).Shade(straw.Darker(0.1f), 0.3f, true); foreach (float x in new[] { -30f, -10f, 12f, 32f }) c.Stroke(2, 2, 0, -182, x, -146).Within().Fill(straw.Dark);
        }, 30);
    }

    static void PlainItems()
    {
        Ramp silver = Ramp.Of(0xB4C4DC), mud = Ramp.Of(0x7A5E48), bone = Ramp.Of(0xE8DCC4);
        Item("weapon_flail", c => { c.Stroke(8, 7, -42, 40, 14, -26).Shade(Wood, 0.3f); for (int i = 0; i < 3; i++) c.Oval(18 + i * 4, -31 + i * 3, 4, 4).Shade(Iron, 0.8f); c.Stroke(12, 10, 28, -22, 40, 26).Shade(OldWood, 0.4f); c.Stroke(3, 3, 26, -10, 40, -14).Within().Fill(Rope.Lite); c.Stroke(3, 3, 32, 12, 44, 8).Within().Fill(Rope.Lite); });
        Item("weapon_spade", c => { c.Set(0, 0, 45); c.Stroke(8, 8, -50, 0, 8, 0).Shade(Wood, 0.4f); c.Stroke(8, 8, -50, -10, -50, 10).Shade(Wood, 0.2f); c.Poly(6, -13, 34, -15, 50, 0, 34, 15, 6, 13).Shade(silver, 0.8f, false, 0.4f, 0.62f, true); c.Stroke(3, 3, 8, 0, 32, 0).Within().Fill(silver.Dark); c.Oval(40, 6, 8, 6).Within().Fill(0x7A5E48); });
        Item("head_mourning", c => { c.Stroke(9, 6, 24, 0, 40, 18, 34, 42).Shade(bone, 0); c.Stroke(9, 6, 24, 0, 48, 10, 50, 34).Shade(bone, 0); c.Poly(-44, -12, -20, -24, 16, -22, 34, -10, 34, 12, 14, 2, -20, 0, -42, 14).Shade(bone, 0.1f); c.Stroke(2, 2, -40, 0, -20, -12, 14, -10, 32, 0).Within().Fill(bone.Dark); c.Stroke(2, 2, -22, -22, -18, -2).Within().Fill(bone.Dark); });
        Item("robe_raincoat", c => { c.Poly(-13, -40, 13, -40, 40, 0, 46, 40, -46, 40, -40, 0).Shade(Straw.Darker(0.15f), 0.3f); for (int row = 0; row < 4; row++) for (int i = -6; i <= 6; i++) c.Stroke(4, 2, i * (3 + row * 1.6f), -34 + row * 19, i * (4 + row * 1.8f), -16 + row * 20).Fill((i + row) % 3 == 0 ? Straw.Lite : (i + row) % 2 == 0 ? Straw.Dark : Straw.Base); c.Stroke(6, 6, -12, -38, 0, -28, 12, -38).Shade(Rope, 0); c.Oval(0, -26, 4, 4).Fill(0xB93A3E); });
        Item("hands_thimble", c => { c.Blob(-24, 34, -20, -18, 0, -36, 20, -18, 24, 34).Shade(Brass, 0.5f, false, 0.3f, 0.64f, true); c.Stroke(8, 8, -26, 32, 26, 32).Shade(Brass.Darker(0.15f), 0.2f); for (int y = 0; y < 4; y++) for (int x = -2; x <= 2; x++) c.Dot(x * 8 + y % 2 * 4, -14 + y * 10, Brass.Line); c.Stroke(3, 2, 34, -40, 30, 10).Fill(silver.Lite); c.Stroke(2, 2, 34, -38, 44, -20, 36, 0, 46, 20).Fill(0xB93A3E); });
        Item("hands_net", c => { c.Poly(Mitt).Shade(Ramp.Of(0x6E8A84), 0.3f); for (int i = -4; i < 5; i++) { c.Stroke(2, 2, i * 12 - 20, -42, i * 12 + 20, 42).Within().Fill(Rope.Lite); c.Stroke(2, 2, i * 12 + 20, -42, i * 12 - 20, 42).Within().Fill(Rope.Dark); } c.Stroke(8, 8, -19, 32, 19, 32).Shade(Rope, 0); foreach (float x in new[] { -12f, 0f, 12f }) c.Oval(x, 40, 4, 4).Shade(Iron, 0.7f); });
        Item("belt_drum", c => { Hoop(c, Ramp.Of(0x8A5A44), 7, 0, -14, 40, 16); c.Poly(-28, -4, 28, -4, 24, 36, -24, 36).Shade(Scarlet, 0.3f); c.Oval(0, -4, 28, 11).Shade(Cloth, 0.3f); c.Oval(0, -4, 12, 5).Fill(0xD0A878); for (int i = 0; i < 5; i++) c.Oval(-22 + i * 11, 5 + (i == 0 || i == 4 ? -3 : 2), 3, 3).Fill(0xF0CC84); c.Stroke(4, 4, -26, 34, 26, 34).Fill(Brass.Base); });
        Item("feet_mud", c => { c.Set(13, -20, 0, 0.74f, 0.8f); c.Poly(Shoe).Shade(mud.Darker(0.2f), 0.5f); c.Set(-10, 21, 0, 0.78f, 0.84f); c.Poly(Shoe).Shade(mud, 0.5f); c.Oval(-28, -11, 10, 4).Fill(mud.Line); foreach (var (x, y) in new[] { (-20f, 8f), (4f, 12f), (24f, 14f), (-34f, 14f) }) c.Oval(x, y, 7, 5).Fill(0xA88860); c.Stroke(3, 2, 30, 20, 34, 30).Fill(0xA88860); c.Stroke(2, 1, -10, -10, -6, -22).Fill(0x7CB85A); });
        Item("ring_straw", c => { Hoop(c, Straw, 11, 0, 4, 30, 30); for (int i = 0; i < 14; i++) { double a = i * Math.PI / 7; float u = (float)Math.Cos(a), v = (float)Math.Sin(a); c.Stroke(2, 2, u * 25, 4 + v * 25, u * 35 + 4, 4 + v * 35 + 2).Fill(Straw.Dark); } c.Stroke(4, 2, 6, -26, 20, -42).Fill(Straw.Lite); c.Stroke(4, 2, 0, -26, 2, -46).Fill(Straw.Lite); });
        Item("ring_buffalo", c => { Hoop(c, Brass, 11, 0, 8, 32, 30); c.Box(-7, -30, 14, 16).Shade(Brass.Darker(0.2f), 0.2f); c.Oval(-7, -22, 5, 5).Shade(Brass, 0.7f); c.Oval(7, -22, 5, 5).Shade(Brass, 0.7f); c.Stroke(5, 4, 20, 30, 34, 44).Shade(Rope, 0.2f); });
        Item("charm_heron", c => { c.Blob(-30, 40, -26, 0, 0, -36, 26, -46, 22, -10, 0, 24).Shade(Ramp.Of(0xE8F0F4), 0.6f); c.Stroke(3, 2, -34, 46, -12, 10, 20, -40).Fill(0x8A9AB0); for (int i = 0; i < 5; i++) c.Stroke(2, 2, -20 + i * 8, 20 - i * 12, -4 + i * 6, 18 - i * 11).Within().Fill(0xA8B8C8); c.Poly(20, -36, 30, -50, 34, -34).Fill(0x3E4A66); });
        Item("charm_toad", c => { Ramp jade = Ramp.Of(0x6EA868); c.Blob(-42, 28, -36, 0, -18, -16, 18, -16, 36, 0, 42, 28, 0, 38).Shade(jade, 0.7f, false, 0.3f, 0.62f, true); foreach (int m in new[] { -1, 1 }) { c.Oval(m * 18, -20, 11, 11).Shade(jade, 0.7f); c.Oval(m * 18, -21, 5, 6).Fill(0xF6D05A); c.Oval(m * 18, -20, 2, 4).Fill(0x1E1626); c.Oval(m * 34, 32, 12, 6).Shade(jade.Darker(0.15f), 0.5f); } c.Stroke(3, 3, -20, 6, 0, 12, 20, 6).Fill(jade.Line); c.Oval(0, 24, 8, 8).Shade(Brass, 0.8f); c.Box(-2, 22, 4, 4).Fill(Brass.Line); });
        Item("charm_sluice", c => { Hoop(c, Iron, 8, -18, -26, 16, 16); c.Set(-8, -14, 45); c.Stroke(9, 9, 0, 0, 62, 0).Shade(Iron, 0.3f); c.Box(38, 0, 7, 17).Shade(Iron, 0.2f); c.Box(52, 0, 8, 22).Shade(Iron, 0.2f); c.Reset(); c.Poly(-34, -8, -10, -8, -12, 26, -22, 32, -32, 26).Shade(Wood, 0.3f); c.Stroke(3, 3, -28, 4, -16, 4).Fill(0xB93A3E); c.Stroke(3, 3, -27, 14, -17, 14).Fill(0xB93A3E); });
        Item("ring_knot", c => { Hoop(c, Rope, 10, 0, 12, 28, 26); foreach (int m in new[] { -1, 1 }) c.Stroke(8, 7, m * 4, -10, m * 26, -34, m * 6, -40, m * -10, -16).Shade(m < 0 ? Rope : Rope.Darker(0.12f), 0.3f); c.Oval(0, -14, 10, 8).Shade(Rope, 0.7f); c.Stroke(2, 2, -7, -18, 7, -10).Fill(Rope.Line); });
        Item("charm_kite", c => { c.Poly(0, -48, 30, -14, 0, 22, -30, -14).Shade(Ramp.Of(0xF0E0B8), 0.2f); c.Poly(0, -48, 30, -14, 0, -14).Fill(0xD8564C); c.Poly(-30, -14, 0, -14, 0, 22).Fill(0x4E84A8); c.Stroke(2, 2, 0, -48, 0, 22).Fill(0x6A4A3C); c.Stroke(2, 2, -30, -14, 30, -14).Fill(0x6A4A3C); c.Stroke(2, 2, 0, 22, 10, 32, -4, 38, 8, 48).Fill(0x8A6E58); foreach (var (x, y) in new[] { (9f, 31f), (-3f, 39f) }) c.Poly(x - 7, y - 4, x + 7, y + 4, x + 7, y - 4, x - 7, y + 4).Fill(0xB93A3E); });
    }

    static void PlainArt()
    {
        for (int i = 0; i < 7; i++) Field(i);
        Shoreline("plain_shore_top", FieldW, 5 * Ppu, 0); Shoreline("plain_shore_low", FieldW, 5 * Ppu, 1); Shoreline("plain_shore_left", 7 * Ppu, FieldH, 2); Shoreline("plain_shore_right", 7 * Ppu, FieldH, 3); Shoreline("plain_water", 7 * Ppu, 5 * Ppu, 4);
        for (int i = 0; i < 3; i++) Trodden("plain_road_" + i, 38, 25, 780 + i);
        Trodden("plain_yard", 210, 122, 790);
        PlainProps(); PlainItems();
    }

    // ---- to look at ----

    static GameFlow Loaded(string seed)
    {
        var data = new GameData();
        string d = "Assets/_VanDao/Data/"; string Read(string n) => System.IO.File.ReadAllText(d + n);
        data.Combat = Read("combat.p0.json"); data.Abilities = Read("abilities.p0.json"); data.Cosmetics = Read("cosmetics.p0.json"); data.Text = Read("text.vi.json"); data.Names = Read("names.p1.json"); data.Folk = Read("folk.p1.json"); data.Items = Read("items.p1.json");
        return new GameFlow(data, System.IO.Path.Combine(System.IO.Path.GetTempPath(), "vandao-preview", "none.json"), seed);
    }

    /// <summary>The map after somebody has walked every road.</summary>
    static void MapSheet(string seed, string file, string land)
    {
        GameFlow flow = Loaded(seed); World w = flow.World;
        if (land == "mount") { w.Place = Place.Mount; w.Heard.Add("lairs_told.mount"); for (float y = 1; y < w.Mount.Height; y += 3) for (float x = 1; x < w.Mount.Width; x += 3) w.RehearseExplore(new Vec2(x, y)); PixelCanvas rock = PlainPaper.Paint(w, flow.Marks()); Png(file, rock.Px, rock.W, rock.H, 4); return; }
        if (land == "nether") { w.Place = Place.Nether; w.Heard.Add("lairs_told.nether"); for (float y = 1; y < w.Nether.Height; y += 3) for (float x = 1; x < w.Nether.Width; x += 3) w.RehearseExplore(new Vec2(x, y)); PixelCanvas ash = PlainPaper.Paint(w, flow.Marks()); Png(file, ash.Px, ash.W, ash.H, 4); return; }
        if (land == "sky") { w.Place = Place.Sky; w.Heard.Add("lairs_told.sky"); foreach (Vec2[] road in w.LandMap.Roads) foreach (Vec2 p in road) w.RehearseExplore(p); PixelCanvas high = PlainPaper.Paint(w, flow.Marks()); Png(file, high.Px, high.W, high.H, 4); return; }
        if (land == "town") { w.Place = Place.Town; w.Heard.Add("rounds_told"); foreach (Vec2[] road in w.LandMap.Roads) foreach (Vec2 p in road) w.RehearseExplore(p); PixelCanvas town = PlainPaper.Paint(w, flow.Marks()); Png(file, town.Px, town.W, town.H, 4); return; }
        if (land == "coast") { w.Place = Place.Coast; w.Heard.Add("lairs_told.coast"); w.Heard.Add("told.steps"); foreach (Vec2[] road in w.LandMap.Roads) if (road != w.LandMap.Roads[1]) foreach (Vec2 p in road) w.RehearseExplore(p); PixelCanvas sea = PlainPaper.Paint(w, flow.Marks()); Png(file, sea.Px, sea.W, sea.H, 4); return; }
        if (land == "feud") { w.RehearseFeud(); for (int i = 0; i < w.Veins.Eyes; i++) w.RehearseEye(i); }
        w.Heard.Add("lairs_told"); w.Heard.Add("told.tower"); w.Heard.Add("told.lotus");
        foreach (Vec2[] road in new[] { w.PlainLand.Roads[0], w.PlainLand.Roads[1], w.PlainLand.Roads[2], w.PlainLand.Roads[3], w.PlainLand.Roads[4] }) foreach (Vec2 p in road) w.RehearseExplore(p);
        PixelCanvas c = PlainPaper.Paint(w, flow.Marks());
        Png(file, c.Px, c.W, c.H, 4);
    }

    static void PlainScene(string seed, string at, string file)
    {
        Everything();
        GameFlow flow = Loaded(seed);
        PlainDef def = flow.World.Plain; PlainMap m = PlainMap.Draw(seed, def, flow.Tuning);
        bool all = at == "all", gaze = at.StartsWith("eye"); VeinMap vein = VeinMap.Draw(seed, m, def, flow.World.Veins, flow.Tuning); // "eye1" is an eye of the vein, seen by somebody who looks for it
        int W = all ? 108 * Ppu : 800, H = all ? 62 * Ppu : 450;
        Vec2 mid = all ? new Vec2(def.Width / 2, def.Height / 2) : gaze ? vein.Eyes[at[3] - '0'] + new Vec2(0, 1.6f) : m.Ground.Points[at] + new Vec2(0, 1);
        PixelCanvas s = Paper(W, H);
        int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y, bool flip = false) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(flip ? p.C.W - p.X : p.X), Y(y) - (int)Math.Round(p.Y), flip); }
        foreach (PlainTile t in PlainGround.Of(m, def)) Put(t.Picture, t.At.X, t.At.Y);
        if (gaze)
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) s.Put(x, y, Ink.Mix(s.At(x, y), 0xFF22384E, 0.45f));
            foreach (var t in vein.Threads) for (int k = 0; k + 1 < t.way.Length; k++) for (float q = 0; q < 1; q += 0.01f) { Vec2 p = t.way[k] + (t.way[k + 1] - t.way[k]) * q; for (int b = -9; b <= 9; b++) { int px = X(p.X), py = Y(p.Y) + b; if (Math.Abs(b) < 2 || (px + py & 1) == 0 && Math.Abs(b) < 7) s.Put(px, py, Ink.Mix(s.At(px, py), 0xFF7FF2D6, Math.Abs(b) < 2 ? 0.35f : 0.05f)); } }
            foreach (Vec2 e in vein.Eyes) { Put("vein_glow", e.X, e.Y); Put("vein_ring_plain", e.X, e.Y); }
        }
        var things = new List<(float y, Action draw)>();
        void Stand(Look k, Vec2 p, Facing f, float up) { PixelCanvas c = Person(k, new Pose { Facing = f, Time = 2.3f, HasBlade = up == 0 && k.Weapon != null, BladeAngle = Puppet.RestAngle(f) }); Lay(s, made["shadow"].C, X(p.X) - 17, Y(p.Y) - 7); if (up > 0) Put("flying_sword", p.X, p.Y + up); Lay(s, c, X(p.X) - (int)c.OriginX, Y(p.Y + up) - (int)c.OriginY); }
        if (gaze) { Vec2 e = mid - new Vec2(0, 1.6f); things.Add((e.Y + 0.45f, () => Stand(Wardrobe.Of("swordsman").Look, e + new Vec2(1, 0.45f), Facing.Left, 0))); things.Add((-90, () => Stand(Wardrobe.Self("sex.female", "face.gentle", "skin_tone.fair", "hair.half_up", "build.slim", "outer.wide_sleeve"), e + new Vec2(-5.6f, 0.4f), Facing.Right, 3.4f))); }
        for (int i = 0; i < m.Props.Count; i++) { int k = i; Vec2 p = m.Ground.Solid[k].Position; if (m.Props[k] == "plain_pond") Put("plain_pond", p.X, p.Y); else things.Add((p.Y, () => Put(m.Props[k], p.X, p.Y, k % 2 == 1 && PlainGround.Turns(m.Props[k])))); }
        foreach (var l in m.Lairs) things.Add((l.at.Y, () => Put("foe_" + l.foe, l.at.X, l.at.Y)));
        for (int i = 0; i < m.Ground.Nooks.Count; i++) { int k = i; things.Add((m.Ground.Nooks[k].Y, () => Put(k % 2 == 0 ? "loot_jar" : "loot_nest", m.Ground.Nooks[k].X, m.Ground.Nooks[k].Y))); }
        foreach (Vec2 g in m.Ground.Gates.Values) things.Add((g.Y, () => Put("wild_post", g.X, g.Y)));
        foreach (VillagerDef v in def.People)
        {
            if (v.Trade == "carter") continue; // he is wherever his cart is
            string home = def.Homes.TryGetValue(v.Id, out string h) ? h : "well"; Vec2 p = m.Ground.Points[home] + v.Work - new Vec2(9, 4.3f); Workplace w = Wardrobe.Of(v.Trade);
            things.Add((p.Y, () => { PixelCanvas c = Person(w.Look, new Pose { Facing = w.Facing, Time = 2.3f }); Lay(s, made["shadow"].C, X(p.X) - 17, Y(p.Y) - 7); Lay(s, c, X(p.X) - (int)c.OriginX, Y(p.Y) - (int)c.OriginY); }));
            if (w.Prop != null) things.Add((p.Y + w.PropAt.Y, () => Put(w.Prop, p.X + w.PropAt.X, p.Y + w.PropAt.Y)));
            if (v.Trade == "noodle") things.Add((p.Y + 0.25f, () => Put("plain_stall", p.X + 1.15f, p.Y + 0.25f)));
            if (v.Trade == "peddler") things.Add((p.Y + 0.25f, () => Put("plain_pole", p.X + 1.15f, p.Y + 0.25f)));
        }
        things.Add((mid.Y - 1.6f, () => { PixelCanvas c = Person(Wardrobe.Self(false, true), new Pose { Facing = Facing.Front, Time = 2.3f, HasBlade = true, BladeAngle = Puppet.RestAngle(Facing.Front) }); Lay(s, made["shadow"].C, X(mid.X) - 17, Y(mid.Y - 1.6f) - 7); Lay(s, c, X(mid.X) - (int)c.OriginX, Y(mid.Y - 1.6f) - (int)c.OriginY); }));
        things.Sort((a, b) => b.y.CompareTo(a.y));
        foreach (var t in things) t.draw();
        if (all) { var q = new PixelCanvas(W / 3, H / 3); for (int y = 0; y < q.H; y++) for (int x = 0; x < q.W; x++) { int a = 0, b = 0, e = 0; for (int k = 0; k < 9; k++) { uint o = s.At(x * 3 + k % 3, y * 3 + k / 3); a += (int)(o >> 16 & 255); b += (int)(o >> 8 & 255); e += (int)(o & 255); } q.Put(x, y, 0xFF000000u | (uint)(a / 9 << 16 | b / 9 << 8 | e / 9)); } Png(file, q.Px, q.W, q.H); }
        else Png(file, s.Px, W, H, 2);
    }

    static void ItemSheet(string file)
    {
        PlainItems(); CoastItems(); TownItems(); VeinItems();
        PixelCanvas s = Paper(8 * 156, 6 * 156, 0xFF2A2A40); int i = 0;
        foreach (var kv in made) { Lay(s, kv.Value.C, 6 + i % 8 * 156, 6 + i / 8 * 156); i++; }
        Png(file, s.Px, s.W, s.H);
    }
}
