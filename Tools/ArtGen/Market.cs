using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The market under the cellar: a brick vault, what stands in it, and what is only sold there.</summary>
static partial class ArtGen
{
    static readonly Ramp DenBrick = Ramp.Of(0x6A5668), DenPlank = Ramp.Of(0x8A5E48), DenRed = Ramp.Of(0xA8343C), DenJade = Ramp.Of(0x6EC89A), DenStone = Ramp.Of(0x8A8494);

    static void MarketArt() { MarketFloor(); MarketProps(); MarketItems(); }

    static void MarketFloor()
    {
        var c = new PixelCanvas(GW, GH); var r = new Random(7100);
        uint[] slab = Steps(0x342C40, 0x40364A, 0x4C4054, 0x5A4C5E);
        int wall = Gy(11.4f);
        for (int y = 0; y < GH; y++) for (int x = 0; x < GW; x++) c.Put(x, y, 0xFF120E1C);
        // The back wall: three arches of old brick, the middle one hung with a red cloth.
        for (int y = wall; y < Shore; y++) for (int x = Gx(-1.4f); x < Gx(19.4f); x++)
        {
            int row = (y - wall) / 9, off = row % 2 * 11, bx = (x + off) % 22, by = (y - wall) % 9;
            uint h = (uint)(row * 7919 + (x + off) / 22 * 104729); h = (h ^ h >> 7) * 2654435761; float up = (Shore - y) / (float)(Shore - wall);
            uint ink = Pick(Steps(0x3E3244, 0x4E3E50, 0x5E4A5C, 0x705868), 0.75f - up * 0.6f + (h >> 24) / 255f * 0.25f, x, y);
            c.Put(x, y, bx == 0 || by == 0 ? 0xFF2A2030 : by == 1 ? Ink.Mix(ink, 0xFFB08A90, 0.2f) : ink);
        }
        foreach (float mid in new[] { 3.1f, 15.1f, 9f })
        {
            int wide = mid == 9f ? 118 : 86, top = Shore - 104, X = Gx(mid);
            for (int y = top - 40; y < Shore; y++) for (int x = X - wide; x <= X + wide; x++)
            {
                float u = (x - X) / (float)wide, edge = y < top ? (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow((top - y) / 40f, 2))) : 1; if (Math.Abs(u) > edge) continue;
                bool rim = Math.Abs(u) > edge - 9f / wide || y < top - 32;
                if (rim) c.Put(x, y, ((x + y) / 7) % 2 == 0 ? 0xFF8A6E74 : 0xFF75596A);
                else if (mid == 9f) { float fold = (float)Math.Sin(x * 0.21f + Math.Sin(y / 30f)) * 0.5f + 0.5f; c.Put(x, y, Pick(new[] { 0xFF4E1A2C, 0xFF74222E, 0xFF962E36, 0xFFB44244 }, fold * 0.9f + 0.05f, x, y)); }
                else c.Put(x, y, Pick(Steps(0x120E1C, 0x1C1626, 0x2A2032), (y - top + 40) / 150f, x, y));
            }
        }
        for (int i = 0; i < 9; i++) c.Oval(Gx(9) - 96 + i * 24, Shore - 134 + (float)Math.Abs(i - 4) * 3.4f, 15, 9).Shade(DenRed, 0.5f);
        // Shelves in the side arches: jars, rolls, things under cloth.
        foreach (float mid in new[] { 3.1f, 15.1f }) for (int s = 0; s < 3; s++)
        {
            float y = Shore - 24 - s * 32; c.Box(Gx(mid) - 74, y, 148, 5).Shade(DenPlank.Darker(0.3f), 0.2f);
            for (int i = 0; i < 7; i++) { float x = Gx(mid) - 62 + i * 20 + r.Next(-3, 4); int k = r.Next(4); Ramp q = Ramp.Of(new[] { 0x5E6E86, 0x8A5A48, 0x7A8A62, 0x8E7A9A }[r.Next(4)]).Darker(0.25f); if (k == 0) c.Blob(x - 6, y, x - 7, y - 9, x - 3, y - 16, x + 3, y - 16, x + 7, y - 9, x + 6, y).Shade(q, 0.4f); else if (k == 1) { c.Box(x - 7, y - 9, 14, 9).Shade(q, 0.3f); c.Box(x - 1, y - 9, 2, 9).Fill(q.Lite); } else if (k == 2) for (int j = 0; j < 3; j++) c.Oval(x - 5 + j * 5, y - 4 - j % 2 * 5, 3.4f, 3.4f).Shade(q, 0.3f); else c.Poly(x - 8, y, x - 4, y - 14, x + 5, y - 12, x + 9, y).Shade(q, 0.4f); }
        }
        // Slabs, worn in the middle, and a gutter that still remembers the river.
        for (int y = Shore; y < GH; y++) for (int x = 0; x < GW; x++)
        {
            float wx = x / (float)Ppu - 6, wy = 14 - y / (float)Ppu, out1 = Math.Max(Math.Max(-wx, wx - 18), -wy) - 0.9f + (Noise(x / 14f, y / 12f, 7111) - 0.5f) * 0.5f;
            if (out1 > 0.5f) continue;
            int row = (y - Shore) / 26, off = row * 37 % 48, sx = (x + off) % 48, sy = (y - Shore) % 26; uint h = (uint)(row * 7919 + (x + off) / 48 * 104729); h = (h ^ h >> 7) * 2654435761;
            float t = 0.3f + (h >> 24) / 255f * 0.35f + (Noise(x / 9f, y / 6f, 7121) - 0.5f) * 0.4f, lit = 0;
            foreach (var (lx, ly) in new[] { (9f, 5.6f), (3.1f, 5.2f), (15.1f, 5f), (2.2f, 1.2f) }) lit = Math.Max(lit, 1 - (float)Math.Sqrt((wx - lx) * (wx - lx) * 0.5f + (wy - ly) * (wy - ly)) / 4.2f);
            uint ink = sx == 0 || sy == 0 ? 0xFF241C2E : sy == 1 || sx == 1 ? Ink.Mix(Pick(slab, t, x, y), 0xFF8A7484, 0.3f) : Pick(slab, t, x, y);
            if (lit > 0) ink = Ink.Mix(ink, 0xFFC88A58, lit * 0.3f);
            if (out1 > 0) ink = Ink.Mix(ink, 0xFF120E1C, Math.Min(1, out1 * 2.2f));
            c.Put(x, y, ink);
        }
        for (int y = Gy(7.0f); y < Gy(0.1f); y++) for (int x = Gx(7.9f); x < Gx(10.1f); x++) // the runner up the middle
        {
            int e = Math.Min(x - Gx(7.9f), Gx(10.1f) - 1 - x); float t = 0.4f + (Noise(x / 5f, y / 4f, 7131) - 0.5f) * 0.6f; uint ink = Pick(new[] { 0xFF5A1E2E, 0xFF742834, 0xFF8A343A }, t, x, y);
            if (e < 2) ink = 0xFF3A1624; else if (e > 5 && e < 8) ink = 0xFFB88848; else if ((Math.Abs((x - Gx(9)) * 0.7f) + Math.Abs((y % 44) - 22)) is float d && d > 13 && d < 15.5f) ink = 0xFF9A5C40;
            c.Put(x, y, ink);
        }
        // The stage: planks on trestles, a step high.
        { int x0 = Gx(6.6f), x1 = Gx(11.4f), y0 = Shore, y1 = Gy(6.35f); for (int y = y0; y < y1 + 15; y++) for (int x = x0; x < x1; x++) { bool front = y >= y1; int p = (y - y0) / 11; uint ink = front ? Pick(Steps(0x3A2430, 0x54343A), 0.7f - (y - y1) / 20f, x, y) : Pick(Steps(0x6A443C, 0x7E5444, 0x92664E), 0.4f + (Noise(x / 30f, y / 2f + p * 9, 7141) - 0.5f) * 0.9f, x, y); if (!front && (y - y0) % 11 == 0 || front && (x - x0) % 34 == 0) ink = 0xFF3A2430; if (y == y1 || y == y1 + 1) ink = 0xFFC08A60; c.Put(x, y, ink); } for (int y = y1 + 15; y < y1 + 20; y++) for (int x = x0; x < x1; x++) if ((x + y) % 2 == 0 || y < y1 + 18) c.Put(x, y, 0xFF1E1626); }
        for (int i = 0; i < 26; i++) { float x = Gx(-0.6f) + (float)r.NextDouble() * Ppu * 19.2f, y = Shore + (float)r.NextDouble() * Ppu * 7.5f; if (x > Gx(6.4f) && x < Gx(11.6f)) continue; c.Oval(x, y, 7 + r.Next(9), 2.4f + r.Next(3)).Fill((px, py, old) => old == 0 ? old : Ink.Mix(old, 0xFF5E7A9A, 0.22f)); } // damp
        Floor("ground_market", c);
    }

    static void Lantern(PixelCanvas c, float x, float y, float s, Ramp paper)
    {
        c.Blob(x - 9 * s, y - 13 * s, x - 15 * s, y, x - 9 * s, y + 13 * s, x + 9 * s, y + 13 * s, x + 15 * s, y, x + 9 * s, y - 13 * s).Shade(paper, 0.3f, true, 0.1f, 0.9f);
        foreach (int m in new[] { -1, 0, 1 }) c.Stroke(1.2f, 1.2f, x + m * 5 * s, y - 12 * s, x + m * 8.6f * s, y, x + m * 5 * s, y + 12 * s).Within().Fill(paper.Dark);
        c.Oval(x, y + 2 * s, 5 * s, 7 * s).Fill(0xFFFFF0B8); c.Box(x - 8 * s, y - 16 * s, 16 * s, 4 * s).Shade(Brass, 0.3f); c.Box(x - 8 * s, y + 12 * s, 16 * s, 4 * s).Shade(Brass, 0.3f); c.Stroke(2, 1.4f, x, y + 16 * s, x + 1, y + 27 * s).Fill(DenRed.Lite);
    }
    static void MiniMask(PixelCanvas c, float x, float y, int rgb, int kind)
    {
        c.Blob(x - 8, y - 7, x, y - 9, x + 8, y - 7, x + 7, y + 5, x, y + 10, x - 7, y + 5).Shade(Ramp.Of(rgb), 0.4f, true);
        foreach (int m in new[] { -1, 1 }) { c.Oval(x + m * 3.4f, y - 1, 1.7f, 1.4f).Fill(0xFF241C2C); if (kind == 0) c.Poly(x + m * 7.6f, y - 5, x + m * 6.6f, y - 15, x + m * 2.4f, y - 8).Shade(Ramp.Of(rgb), 0.3f, true); if (kind == 1) c.Poly(x + m * 5.6f, y - 6, x + m * 6, y - 16, x + m * 2.8f, y - 8).Fill(0xFFF0DCA0); }
        if (kind == 0) c.Stroke(1.6f, 1.6f, x, y + 3, x, y + 6).Fill(0xFFC8382E); if (kind == 1) c.Stroke(1.8f, 1.8f, x - 4, y + 5, x + 4, y + 5).Fill(0xFFF8F0E0);
    }

    static void MarketProps()
    {
        // Where nobody asks whose it was. A curtain down to the elbows of whoever stands behind.
        Prop("den_counter", -104, -214, 104, 24, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Box(m * 92 - 6, -196, 12, 204).Shade(DenPlank, 0.3f, true); c.Box(-102, -208, 204, 16).Shade(DenPlank, 0.5f, true);
            c.Box(-86, -192, 172, 130).Fill(0xFF1A1424); for (int i = 0; i < 8; i++) { float x = -76 + i * 21.6f; c.Poly(x - 11, -192, x + 11, -192, x + 10, -92 + i % 2 * 6, x - 10, -88 - i % 2 * 5).Shade(Ramp.Of(i % 2 == 0 ? 0x4A3E6E : 0x55487A), 0.5f); } c.Stroke(2, 2, Arc(0, -142, 24, 24, 0, 360)).Fill(0xFFB8A0D0); c.Stroke(2, 2, -10, -152, 10, -152, 10, -132, -10, -132, -10, -152).Fill(0xFFB8A0D0);
            c.Poly(-98, -66, 98, -66, 104, -44, -104, -44).Shade(DenPlank, 0.6f, true); c.Box(-100, -44, 200, 50).Shade(DenPlank.Darker(0.25f), 0.3f, true); for (int i = 0; i < 5; i++) c.Box(-96 + i * 40, -38, 32, 38).Within().Shade(DenPlank.Darker(0.4f), 0.2f, true);
            c.Stroke(2.4f, 2.4f, -62, -60, -62, -98).Fill(Brass.Base); c.Stroke(2.4f, 2.4f, -84, -92, -40, -98).Fill(Brass.Lite); foreach (var (x, y) in new[] { (-84f, -92f), (-40f, -98f) }) { c.Stroke(1, 1, x, y, x - 6, y + 20).Fill(Brass.Dark); c.Stroke(1, 1, x, y, x + 6, y + 20).Fill(Brass.Dark); c.Oval(x, y + 21, 9, 3.4f).Shade(Brass, 0.5f); }
            c.Oval(16, -57, 13, 5).Shade(Ramp.Of(0xE0D0B0), 0.4f); c.Oval(38, -59, 6, 6).Shade(DenJade, 0.6f); c.Poly(54, -56, 84, -60, 86, -55, 56, -51).Shade(Iron, 0.6f); for (int i = 0; i < 4; i++) c.Oval(-12 + i * 4, -54 - i * 2.4f, 5, 2.2f).Shade(Brass, 0.5f);
        }, 96);
        // Where stones are opened. The saw is a wire, the water keeps the dust down.
        Prop("den_bench", -104, -128, 104, 24, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Box(m * 84 - 7, -40, 14, 46).Shade(DenPlank.Darker(0.3f), 0.3f, true); c.Poly(-96, -62, 96, -62, 102, -36, -102, -36).Shade(DenPlank, 0.6f, true); c.Box(-100, -36, 200, 12).Shade(DenPlank.Darker(0.2f), 0.3f, true);
            c.Stroke(5, 5, -30, -56, -26, -116, 30, -118, 34, -56).Shade(OldWood, 0.6f); c.Stroke(1.4f, 1.4f, -29, -74, 33, -74).Fill(0xFFE8F0F8);
            c.Blob(-20, -48, -24, -62, -10, -78, 12, -76, 24, -62, 20, -48, 0, -44).Shade(DenStone, 0.7f, true); c.Poly(-3, -74, 6, -75, 8, -48, 0, -46).Within().Shade(DenJade, 0.3f);
            c.Blob(-78, -46, -82, -56, -70, -68, -54, -62, -50, -50, -62, -44).Shade(DenStone.Darker(0.2f), 0.7f, true); c.Blob(52, -46, 50, -58, 64, -66, 80, -58, 82, -48, 68, -42).Shade(Ramp.Of(0x9A8A78), 0.7f, true); c.Oval(66, -56, 5, 4).Shade(DenJade, 0.4f);
            c.Blob(-60, 10, -64, -12, -40, -18, -16, -12, -20, 10).Shade(OldWood, 0.5f, true); c.Oval(-40, -13, 21, 5).Fill(0xFF7AA8C0); c.Oval(-44, -14, 8, 1.6f).Fill(0xFFD0ECF4);
            foreach (var (x, y, s) in new[] { (30f, 4f, 12f), (52f, 8f, 9f), (74f, 2f, 13f) }) c.Blob(x - s, y, x - s * 0.8f, y - s, x + s * 0.4f, y - s * 1.2f, x + s, y - s * 0.3f, x + s * 0.8f, y).Shade(DenStone, 0.6f, true);
        }, 94);
        Prop("den_table", -44, -74, 44, 18, c =>
        {
            c.Poly(-32, -48, 32, -48, 38, -32, -38, -32).Shade(DenRed, 0.6f, true); c.Poly(-38, -32, 38, -32, 34, 6, 20, 2, 0, 8, -20, 2, -34, 6).Shade(DenRed.Darker(0.15f), 0.5f, true); c.Stroke(2, 2, -36, -28, 36, -28).Fill(Brass.Lite); for (int i = 0; i < 7; i++) c.Stroke(1.6f, 1.2f, -30 + i * 10, -27, -30 + i * 10, -19).Fill(Brass.Base);
        }, 38);
        // What is up for sale, under its cloth, and then not.
        Prop("den_lot", -30, -46, 30, 12, c => { c.Oval(0, 0, 25, 7).Shade(Brass, 0.6f, true); c.Blob(-19, -3, -15, -22, -3, -33, 7, -31, 16, -18, 19, -3, 0, 3).Shade(Ramp.Of(0xF0D888), 0.4f, true, 0.1f, 0.9f); foreach (int m in new[] { -1, 1 }) c.Stroke(1.4f, 1.4f, m * 3, -30, m * 11, -2).Within().Fill(0xFFB88848); }, 0, "unlit", true, c => Halo(c, 0, -16, 28, 0xFFD070));
        Prop("den_bell", -62, -196, 62, 20, c =>
        {
            foreach (int m in new[] { -1, 1 }) { c.Stroke(8, 9, m * 40, -172, m * 52, 8).Shade(DenPlank, 0.4f); } c.Box(-58, -186, 116, 14).Shade(DenRed, 0.5f, true); foreach (int m in new[] { -1, 1 }) c.Poly(m * 58, -188, m * 61, -194, m * 52, -174).Shade(Brass, 0.4f);
            c.Stroke(4, 4, 0, -172, 0, -158).Fill(Rope.Base); c.Blob(-12, -158, 12, -158, 20, -140, 24, -104, 30, -92, -30, -92, -24, -104, -20, -140).Shade(Ramp.Of(0x8A9A6A), 0.8f, true); foreach (float y in new[] { -140f, -112 }) c.Stroke(2, 2, -22, y, 0, y + 3, 22, y).Within().Fill(0xFF5E6E48); for (int i = 0; i < 4; i++) c.Oval(-12 + i * 8, -126, 2.2f, 2.2f).Fill(0xFFC8D098); c.Oval(0, -90, 28, 5).Fill(0xFF3E4A34);
        }, 50);
        // It has no number on it. The others have.
        Prop("den_box", -48, -70, 48, 18, c =>
        {
            c.Box(-38, -38, 76, 42).Shade(Ramp.Of(0x5A4A56), 0.4f, true); c.Blob(-41, -36, -38, -54, -20, -60, 20, -60, 38, -54, 41, -36).Shade(Ramp.Of(0x6A5664), 0.5f, true); foreach (int m in new[] { -1, 0, 1 }) c.Box(m * 28 - 4, -59, 8, 62).Within().Shade(Iron, 0.4f); c.Box(-9, -42, 18, 16).Shade(Brass, 0.6f, true); c.Oval(0, -35, 2.4f, 2.4f).Fill(0xFF241C2C); c.Stroke(1.6f, 1.6f, 0, -34, 0, -30).Fill(0xFF241C2C);
            c.Poly(16, -30, 30, -31, 31, -16, 17, -15).Within().Fill(0xFF7E6A78);
        }, 40);
        Prop("den_ladder", -46, -236, 46, 20, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Stroke(8, 7, m * 28, 6, m * 22, -230).Shade(OldWood, 0.5f); for (int i = 0; i < 9; i++) c.Stroke(6, 6, -27 + i * 0.5f, -10 - i * 25, 27 - i * 0.5f, -10 - i * 25).Shade(Wood, 0.5f); c.Stroke(3, 3, 28, -180, 38, -120, 36, -60, 40, -20).Fill(Rope.Base);
        }, 34);
        // Whoever comes down takes one. Whoever goes up hangs it back.
        Prop("den_rack", -66, -150, 66, 20, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Box(m * 52 - 4, -140, 8, 146).Shade(DenPlank, 0.4f, true); foreach (float y in new[] { -136f, -90, -46 }) c.Box(-56, y, 112, 7).Shade(DenPlank, 0.4f, true);
            int[] own = { 0xF4EEE4, 0xC83C34, 0xF4F0E8, 0xA88458, 0xF0843C, 0xD8E0F4, 0x6E6470, 0xF0AC48 }; for (int i = 0; i < 8; i++) { int row = i / 3, col = i % 3; float x = -32 + col * 32, y = -112 + row * 45; if (i > 5) x += 16; c.Stroke(1, 1, x, y - 18, x, y - 8).Fill(0xFFC8B090); MiniMask(c, x, y, own[i], i == 0 || i == 3 || i == 7 ? 0 : i == 1 ? 1 : 2); }
        }, 54);
        foreach (var (name, paper) in new[] { ("red", Ramp.Of(0xE8503C)), ("violet", Ramp.Of(0xB07AD0)) }) Prop("den_lantern_" + name, -34, -192, 34, 18, c => { c.Oval(0, 4, 19, 7).Shade(DenStone, 0.5f, true); c.Stroke(6, 5, 0, 2, 0, -178, 10, -184).Shade(DenPlank, 0.5f); c.Stroke(1.4f, 1.4f, 10, -184, 10, -168).Fill(Rope.Dark); Lantern(c, 10, -148, 1.1f, paper); }, 20, "lit", true, c => Halo(c, 10, -146, 30, name == "red" ? 0xFF9060 : 0xC890FF));
        Prop("den_seat", -40, -22, 40, 16, c => { c.Oval(0, 2, 34, 12).Shade(DenRed.Darker(0.2f), 0.4f, true); c.Oval(0, -4, 32, 11).Shade(DenRed, 0.5f, true); c.Stroke(1.6f, 1.6f, Arc(0, -4, 23, 7, 0, 360)).Fill(Brass.Base); }, 36);
        Prop("den_candle", -16, -46, 16, 10, c => { c.Oval(0, 1, 12, 4.4f).Shade(Brass, 0.5f, true); c.Box(-4, -20, 8, 20).Shade(Ramp.Of(0xE8D8C0), 0.4f, true); c.Oval(0, -27, 3.4f, 7).Fill(0xFFFFC050); c.Oval(0, -25, 1.8f, 4).Fill(0xFFFFFFE0); }, 11, "lit", true, c => Halo(c, 0, -26, 17, 0xFFC070));
        // What can be read off somebody who has no face: gone cold, leaning in, a hand on the purse, and a hand up.
        void Sign(string name, int rgb, Action<PixelCanvas> draw) => Prop("den_sign_" + name, -24, -24, 24, 30, c => { c.Poly(-5, 15, 5, 15, 0, 25).Shade(Ramp.Of(rgb), 0.2f); c.Oval(0, 0, 21, 18).Shade(Ramp.Of(rgb), 0.3f, true); draw(c); }, 0, "unlit");
        Sign("out", 0x7A7488, c => { c.Stroke(3.6f, 3.6f, -8, -6, 8, 7).Fill(0xFFD0CCDC); c.Stroke(3.6f, 3.6f, 8, -6, -8, 7).Fill(0xFFD0CCDC); });
        Sign("lean", 0xE8DCC4, c => { c.Oval(0, 0, 9, 9).Shade(Brass, 0.5f, true); c.Box(-2.6f, -2.6f, 5.2f, 5.2f).Fill(0xFF5E3E28); });
        Sign("purse", 0xF8D880, c => { foreach (var (x, y) in new[] { (-7f, 4f), (7f, 4f), (0f, -6f) }) { c.Oval(x, y, 7.4f, 7.4f).Shade(Brass, 0.5f, true); c.Box(x - 2, y - 2, 4, 4).Fill(0xFF5E3E28); } });
        Sign("bid", 0xD8483C, c => { c.Poly(-4, 10, -6, -1, -5, -11, -2, -11, -1.4f, -2, 0, -13, 3, -12.4f, 2.4f, -2, 6, -10, 8, -8.6f, 6.6f, 2, 6, 10).Fill(0xFFFFF0DC); });
        // Pieces of the stone, close up, for the bench.
        void Cell(string name, Action<PixelCanvas> draw) => Ui("stone_" + name, 26, 2, c => { c.Set(0, 0, 0, 2.04f, 2.04f); draw(c); }, false);
        for (int k = 0; k < 3; k++) { int n = k; Cell("skin_" + k, c => { c.Box(-24, -24, 48, 48).Shade(Ramp.Of(new[] { 0x8E8694, 0x857D8E, 0x988E96 }[n]), 0.7f, true); var q = new Random(7300 + n); for (int i = 0; i < 9; i++) c.Oval(q.Next(-19, 20), q.Next(-19, 20), 2 + q.Next(3), 1.6f + q.Next(2)).Fill(i % 2 == 0 ? 0xFF6E6678 : 0xFFB0A8B2); c.Stroke(2, 2, q.Next(-18, 0), -18, q.Next(-8, 8), 0, q.Next(0, 18), 18).Fill(0xFF6A6274); }); }
        Cell("dust", c => { c.Box(-24, -24, 48, 48).Shade(Ramp.Of(0x4A4252), 0.3f, true); var q = new Random(7310); for (int i = 0; i < 12; i++) c.Oval(q.Next(-19, 20), q.Next(-19, 20), 2, 1.4f).Fill(0xFF5E5466); });
        Cell("green", c => { c.Box(-24, -24, 48, 48).Shade(Ramp.Of(0x2E5E4E), 0.3f, true); var q = new Random(7311); for (int i = 0; i < 14; i++) c.Oval(q.Next(-19, 20), q.Next(-19, 20), 2, 1.4f).Fill(0xFF4A8A6E); });
        Cell("jade", c => { c.Box(-24, -24, 48, 48).Shade(DenJade, 0.9f, true); c.Stroke(4, 2, -14, 10, -4, -4, 12, -14).Fill(0xFFD8FFE8); c.Oval(8, 8, 5, 4).Fill(0xFF9AE8BC); });
        Cell("cracked", c => { c.Box(-24, -24, 48, 48).Shade(DenJade.Darker(0.35f), 0.5f, true); c.Stroke(3.4f, 2, -20, -14, -6, -4, -10, 6, 4, 10, 18, 20).Fill(0xFF1E2E2A); c.Stroke(3, 1.6f, -6, -4, 10, -18).Fill(0xFF1E2E2A); });
        Cell("ink", c => { c.Stroke(5, 4, Arc(0, 0, 15, 15, 20, 350)).Fill(0xFFE8382E); c.Oval(0, 0, 4, 4).Fill(0xFFE8382E); });
        Cell("wrong", c => { c.Stroke(5, 5, -13, -13, 13, 13).Fill(0xFFE8382E); c.Stroke(5, 5, 13, -13, -13, 13).Fill(0xFFE8382E); });
    }

    static void MarketItems()
    {
        Item("weapon_scalebeam", c => { c.Set(0, 0, -38); c.Poly(-46, -6, 44, -9, 56, 0, 44, 8, -46, 5).Shade(Ramp.Of(0xC8A050), 1.1f); c.Stroke(2.4f, 2, -40, 6, 46, 8).Fill(0xFFFFF0C0); for (int i = 0; i < 9; i++) c.Stroke(2, 2, -30 + i * 9, -6, -30 + i * 9, i % 3 == 0 ? 3 : -1).Fill(0xFF6E4A20); c.Stroke(8, 7, -46, 0, -58, 0).Shade(Ramp.Of(0x6A3E30), 0.6f); c.Reset(); c.Stroke(2, 2, 8, 0, 10, 22).Fill(0xFF6A4A40); c.Poly(3, 22, 18, 22, 22, 42, -1, 42).Shade(Iron, 0.8f); });
        Item("head_papershawl", c => { c.Blob(-40, 8, -34, -28, 0, -48, 34, -28, 40, 8, 48, 40, 22, 26, 0, 12, -22, 26, -48, 40).Shade(Ramp.Of(0xEADBB4), 0.6f); foreach (var (x, y) in new[] { (-24f, -18f), (-8f, -30f), (10f, -28f), (24f, -14f), (-32f, 4f), (30f, 4f) }) for (int i = 0; i < 3; i++) c.Stroke(2, 2, x, y + i * 5, x + 4 + i * 2, y + 3 + i * 5).Within().Fill(0xFF5E4A5A); c.Stroke(1.6f, 1.6f, -14, -42, -18, -6, -26, 22).Within().Fill(0xFFB8A880); c.Stroke(1.6f, 1.6f, 16, -40, 18, -6, 26, 22).Within().Fill(0xFFB8A880); c.Box(-6, -10, 13, 13).Fill(0xFFC8443A); c.Box(-2, -6, 5, 5).Fill(0xFFF0C0A0); });
        Item("robe_sevenowners", c => { c.Poly(-22, -46, 22, -46, 50, -18, 42, 10, 27, 0, 33, 48, -33, 48, -27, 0, -42, 10, -50, -18).Shade(Ramp.Of(0x5E7E6E), 0.5f); c.Poly(-9, -46, 9, -46, 0, -20).Shade(Ramp.Of(0xE0C080), 0.4f); uint[] own = { 0xFFB8504A, 0xFFE0B050, 0xFF4A6E9A, 0xFFE8DCC4, 0xFF7E5A8E, 0xFF6E9A5A, 0xFFD88A9A }; float[] at = { -34, -14, 30, -16, -14, 4, 12, -2, -18, 26, 4, 22, 20, 36 }; for (int i = 0; i < 7; i++) { float x = at[i * 2], y = at[i * 2 + 1]; c.Poly(x - 8, y - 7, x + 8, y - 8, x + 9, y + 7, x - 7, y + 8).Within().Fill(own[i]); c.Stroke(1.4f, 1.4f, x - 8, y - 7, x + 8, y - 8, x + 9, y + 7, x - 7, y + 8, x - 8, y - 7).Within().Fill(0xFF3A3040); } c.Box(-28, 9, 56, 7).Within().Shade(Ramp.Of(0x9A4650), 0.4f); });
        Item("hands_goldbeater", c => { foreach (int m in new[] { -1, 1 }) { c.Set(m * 21, 2, m * 10); c.Blob(-14, 40, -16, 6, -17, -20, -9, -38, 9, -40, 17, -20, 16, 6, 14, 40).Shade(Ramp.Of(0xF0D070), 0.7f); for (int i = 0; i < 3; i++) c.Stroke(2, 2, -6 + i * 6, -36, -6 + i * 6, -14).Fill(0xFFB88838); c.Stroke(3.6f, 3, -15, 26, 15, 26).Fill(0xFF8A3A34); c.Stroke(2.6f, 1.6f, -10, 14, -4, -4).Fill(0xFFFFFCE0); } c.Reset(); foreach (var (x, y) in new[] { (-2f, -44f), (4f, 44f), (0f, 4f) }) c.Poly(x - 5, y, x, y - 6, x + 6, y - 1, x + 1, y + 5).Fill(0xFFFFE890); });
        Item("ring_cateye", c => { Hoop(c, Ramp.Of(0xB8A890), 10, 0, 16, 28, 26); c.Oval(0, -20, 23, 20).Shade(Ramp.Of(0xA8C848), 0.9f); c.Poly(0, -38, 5, -20, 0, -2, -5, -20).Fill(0xFF1E2418); c.Oval(-9, -28, 4.4f, 3.4f).Fill(0xFFF8FFD8); c.Stroke(3, 3, Arc(0, -20, 23, 20, 0, 360)).Fill(0xFF6E5A48); });
        Item("belt_fourpockets", c => { c.Stroke(14, 14, -54, -20, 0, -8, 54, -20).Shade(Ramp.Of(0x4E6E7A), 0.6f); c.Box(-7, -18, 14, 17).Shade(Brass, 0.7f); for (int i = 0; i < 4; i++) { float x = new[] { -40f, -20, 20, 40 }[i], y = Math.Abs(x) > 30 ? -4 : 2; c.Blob(x - 10, y, x + 10, y, x + 11, y + 26, x, y + 32, x - 11, y + 26).Shade(Ramp.Of(0x5E8290), 0.5f, true); c.Poly(x - 11, y - 1, x + 11, y - 1, x, y + 13).Shade(Ramp.Of(0x3E5A66), 0.4f); c.Oval(x, y + 11, 3, 3).Fill(0xFFE8C478); } });
        Item("charm_candleend", c => { c.Oval(0, 40, 36, 9).Shade(Brass, 0.6f); c.Blob(-19, 38, -18, 2, -20, -6, 0, -10, 19, -4, 18, 38, 24, 42, -26, 42).Shade(Ramp.Of(0xD8483C), 0.7f); c.Stroke(6, 5, -12, 0, -13, 18).Fill(0xFFF08A78); c.Stroke(3, 3, 0, -8, 1, -18).Fill(0xFF2A2028); c.Blob(-9, -20, -6, -34, 1, -54, 8, -34, 10, -20, 0, -13).Fill(0xFFFFB040); c.Oval(0.6f, -24, 4.4f, 9).Fill(0xFFFFFCE0); });
        Item("charm_wholetally", c => { c.Set(0, 0, 12); c.Poly(-18, -46, 18, -46, 16, 46, -16, 46).Shade(Ramp.Of(0xC8B068), 0.7f); c.Stroke(2.6f, 2.6f, 0, -46, 5, -30, -5, -14, 5, 2, -5, 18, 4, 32, 0, 46).Fill(0xFF5E4428); foreach (var (x, y) in new[] { (-11f, -34f), (11f, -24f), (-11f, -4f), (12f, 6f), (-11f, 26f) }) { c.Stroke(2, 2, x - 3, y, x + 3, y).Fill(0xFF6E5430); c.Stroke(2, 2, x, y - 4, x, y + 6).Fill(0xFF6E5430); } c.Stroke(6, 6, -19, -8, 19, -8).Shade(DenRed, 0.5f); c.Stroke(6, 6, -18, 12, 18, 12).Shade(DenRed, 0.5f); c.Stroke(3, 2, 17, 12, 30, 26, 27, 42).Fill(0xFFC8383A); });
        Item("ring_bellcord", c => { c.Stroke(12, 12, Arc(0, 8, 30, 28, 0, 360, 0, 24)).Shade(Ramp.Of(0xB05038), 0.6f); for (int i = 0; i < 14; i++) { double a = i * Math.PI / 7; float x = (float)Math.Cos(a) * 30, y = 8 + (float)Math.Sin(a) * 28; c.Stroke(2, 2, x - 5, y - 4, x + 5, y + 4).Within().Fill(0xFF7A2E28); } c.Oval(0, -20, 12, 10).Shade(Ramp.Of(0xC86A4C), 0.6f); c.Stroke(5, 2, -4, -26, -14, -48).Fill(0xFFB05038); c.Stroke(5, 2, 4, -26, 12, -50).Fill(0xFFB05038); });
        Item("charm_ownmask", c => { c.Blob(-34, -26, 0, -42, 34, -26, 32, 14, 0, 46, -32, 14).Shade(Ramp.Of(0xE8DCC0), 0.6f); foreach (int m in new[] { -1, 1 }) { c.Stroke(4, 3, Arc(m * 14, -4, 8, 6, 200, 340)).Fill(0xFF3A2A38); c.Oval(m * 21, 10, 5, 3.4f).Fill(0xFFE8A898); c.Stroke(3, 2, m * 33, -12, m * 46, -6, m * 50, 10).Fill(0xFFC8443A); } c.Stroke(4, 4, Arc(0, 14, 12, 10, 20, 160)).Fill(0xFFC8443A); c.Oval(0, -26, 4, 4).Fill(0xFFC8443A); });
    }

    static void MarketScene(string what, string file)
    {
        if (what == "people")
        {
            var all = new List<Look>(); foreach (string id in new[] { "fox", "buffalo", "owl", "carp", "monkey", "tiger", "moon", "crow", "bell", "cutter" }) all.Add(Wardrobe.Wayfarer("road.g_" + id)); foreach (string m in new[] { "fox", "ogre", "blank" }) { Look l = Wardrobe.Self(false, true); l.Mask = m; all.Add(l); }
            PixelCanvas p = Paper(all.Count * 74, 4 * 104, 0xFF50465A); for (int i = 0; i < all.Count; i++) for (int f = 0; f < 4; f++) { PixelCanvas b = Person(all[i], new Pose { Facing = (Facing)f, Time = 1.2f, Seated = f == 0 && i < 8 }); Lay(p, b, 37 + i * 74 - (int)b.OriginX, f * 104 + 98 - (int)b.OriginY); } Png(file, p.Px, p.W, p.H, 2); return;
        }
        MarketArt(); Props();
        if (what == "gear") { string[] ids = { "weapon.scalebeam", "head.papershawl", "robe.sevenowners", "hands.goldbeater", "belt.fourpockets", "charm.candleend", "charm.wholetally", "charm.ownmask" }; PixelCanvas g = Paper(ids.Length * 90, 3 * 110, 0xFF6E8A62); for (int i = 0; i < ids.Length; i++) for (int f = 0; f < 3; f++) { Look l = Wardrobe.Self(i % 2 == 0, true); string id = ids[i]; if (id.StartsWith("weapon")) l.Weapon = id; else if (id.StartsWith("head")) l.Head = id; else if (id.StartsWith("robe")) l.Robe = id; else if (id.StartsWith("hands")) l.Hands = id; else if (id.StartsWith("belt")) l.Belt = id; else l.Charm = id; PixelCanvas b = Person(l, new Pose { Facing = (Facing)f, Time = 1.2f, HasBlade = l.Weapon != null, BladeAngle = Puppet.RestAngle((Facing)f) }); Lay(g, b, 45 + i * 90 - (int)b.OriginX, f * 110 + 102 - (int)b.OriginY); } Png(file, g.Px, g.W, g.H, 2); return; }
        if (what == "things") { PixelCanvas t = Paper(760, 520, 0xFF50465A); int x = 4, y = 4, row = 0; foreach (var kv in made) { if (!kv.Key.StartsWith("den_") && !kv.Key.StartsWith("stone_") && !Array.Exists(new[] { "scalebeam", "papershawl", "sevenowners", "goldbeater", "cateye", "fourpockets", "candleend", "wholetally", "bellcord", "ownmask" }, e => kv.Key.EndsWith(e))) continue; if (x + kv.Value.C.W > 756) { x = 4; y += row + 4; row = 0; } Lay(t, kv.Value.C, x, y); x += kv.Value.C.W + 6; row = Math.Max(row, kv.Value.C.H); } Png(file, t.Px, t.W, t.H, 2); return; }
        const int W = 860, H = 480; Vec2 mid = new Vec2(9, 4.9f); PixelCanvas s = Paper(W, H); int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(p.X), Y(y) - (int)Math.Round(p.Y)); } Put("ground_market", 0, 0);
        var things = new List<(float y, Action draw)>(); void Thing(string n, float x, float y) => things.Add((y, () => Put(n, x, y)));
        void Someone(Look look, Facing f, float x, float y, bool sits = false) => things.Add((y, () => { PixelCanvas c = Person(look, new Pose { Facing = f, Time = 1.3f, Seated = sits }); Lay(s, made["shadow"].C, X(x) - 17, Y(y) - 7); Lay(s, c, X(x) - (int)c.OriginX, Y(y) - (int)c.OriginY); }));
        Thing("den_counter", World.GoodsAt.X, World.GoodsAt.Y); Thing("den_bench", World.CutterAt.X, World.CutterAt.Y); Thing("den_table", World.LotAt.X, World.LotAt.Y); things.Add((World.LotAt.Y - 0.01f, () => Put("den_lot", World.LotAt.X, World.LotAt.Y + 0.5f))); Thing("den_bell", 9, 7.75f); Thing("den_box", World.BoxAt.X, World.BoxAt.Y); Thing("den_ladder", 1.3f, 1.1f); Thing("den_rack", 0.3f, 3.1f);
        foreach (var (x, y, n) in new[] { (6.2f, 6.9f, "red"), (13.4f, 7.3f, "red"), (0.6f, 7.2f, "violet"), (17.5f, 7.1f, "violet"), (17.3f, 1.8f, "red") }) Thing("den_lantern_" + n, x, y);
        string[] sit = { "tiger", "moon", "owl", "monkey", "carp" }; for (int i = 0; i < 5; i++) { Vec2 at = World.MarketSeats[i]; things.Add((at.Y + 0.05f, () => Put("den_seat", at.X, at.Y))); Someone(Wardrobe.Wayfarer("road.g_" + sit[i]), what == "sale" ? i < 2 ? Facing.Right : i > 2 ? Facing.Left : Facing.Back : Facing.Front, at.X, at.Y, true); Thing("den_candle", at.X + (i < 2 ? -0.75f : 0.75f), at.Y - 0.1f); if (what == "sale") { string sign = new[] { "bid", "lean", "purse", "out", "lean" }[i]; things.Add((-1, () => Put("den_sign_" + sign, at.X, at.Y + 1.75f))); } }
        Someone(Wardrobe.Wayfarer("road.g_bell"), Facing.Front, World.BellAt.X, World.BellAt.Y); Someone(Wardrobe.Wayfarer("road.g_cutter"), Facing.Front, World.CutterAt.X, World.CutterAt.Y + 0.35f);
        Look me = Wardrobe.Self(false, true); me.Mask = "fox"; Someone(me, what == "sale" ? Facing.Back : Facing.Right, what == "sale" ? 9.9f : 3.2f, 1.7f);
        things.Sort((a, b) => b.y.CompareTo(a.y)); foreach (var t in things) t.draw(); Png(file, s.Px, W, H, 2);
    }
}
