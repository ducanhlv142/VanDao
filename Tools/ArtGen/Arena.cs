using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The stage on the plain: the boards, the drum, the roll of names, the people behind the rope, and what is won there.</summary>
static partial class ArtGen
{
    static readonly Ramp StageWood = Ramp.Of(0xB08458), StageRed = Ramp.Of(0xC2443C), StageHide = Ramp.Of(0xE8D4AC);

    static void ArenaArt() { ArenaFloor(); ArenaProps(); ArenaItems(); }

    static void ArenaFloor()
    {
        var c = new PixelCanvas(GW, GH); var r = new Random(8100);
        uint[] grass = Steps(0x5E7E50, 0x6C8E58, 0x7C9E62, 0x8CAE6E), dust = Steps(0x9A7E5E, 0xAE906A, 0xBEA07A, 0xCCB08A), board = Steps(0x8A6040, 0x9C704A, 0xAE8056, 0xBE9064);
        int cx = Gx(9), cy = Gy(4.4f);
        for (int y = 0; y < GH; y++) for (int x = 0; x < GW; x++)
        {
            float wx = x / (float)Ppu - 6, wy = 14 - y / (float)Ppu;
            // Grass, worn down to earth where everybody walks: round the boards, to the door, along the benches.
            float d = (float)Math.Sqrt((wx - 9) * (wx - 9) + (wy - 4.4f) * (wy - 4.4f)), worn = 1 - Math.Max(0, d - 4.6f) / 2.6f;
            worn = Math.Max(worn, 1 - Math.Abs(wy - 1.2f - (wx - 1) * 0.12f) / 1.3f); worn = Math.Max(worn, 1 - Math.Abs(wx - 16) / 1.6f - Math.Max(0, wy - 8) * 0.6f); worn = Math.Max(worn, 1 - Math.Abs(wx - 2.2f) / 1.5f - Math.Max(0, wy - 8) * 0.6f);
            float n = Noise(x / 26f, y / 17f, 8111), fine = Noise(x / 5f, y / 4f, 8112);
            bool earth = worn + (n - 0.5f) * 0.9f + (fine - 0.5f) * 0.35f > 0.42f;
            uint ink = earth ? Pick(dust, 0.42f + (n - 0.5f) * 0.6f + (fine - 0.5f) * 0.4f, x, y) : Pick(grass, 0.48f + (n - 0.5f) * 0.8f + (fine - 0.5f) * 0.35f, x, y);
            if (wy > 8.6f) // behind the rope it falls away to the paddies, and the dike closes them off
            {
                float up = wy - 8.6f; uint field = Pick(Steps(0x5A7A58, 0x688A60, 0x78986A), 0.4f + (Noise(x / 40f, y / 6f, 8113) - 0.5f) * 1.1f, x, y);
                ink = up < 0.5f ? ink : up < 2.6f ? ((int)(wy * 6) % 5 == 0 ? 0xFF7FA0A8 : field) : up < 3.5f ? Pick(Steps(0x4C6650, 0x587458), 0.5f + (fine - 0.5f), x, y) : Pick(new[] { 0xFF9CB4C0, 0xFFB4C8CC, 0xFFCCD8D2 }, (up - 3.5f) / 2.2f, x, y);
            }
            c.Put(x, y, ink);
        }
        for (int i = 0; i < 150; i++) { float wx = (float)r.NextDouble() * 24 - 3, wy = (float)r.NextDouble() * 9.4f - 0.8f, d = (float)Math.Sqrt((wx - 9) * (wx - 9) + (wy - 4.4f) * (wy - 4.4f)); if (d < 5.8f || wx > 14.4f && wx < 17.6f || wx < 3.4f && wx > 0.8f) continue; int x = Gx(wx), y = Gy(wy); uint[] g = { 0xFF4E6E44, 0xFF9CBC78 }; for (int k = -2; k <= 2; k++) for (int h = 0; h < 5 - Math.Abs(k); h++) c.Put(x + k + h * Math.Sign(k) / 3, y - h, g[(k + h) & 1]); }
        // The boards: round, a hand high, laid straight across, with a rim of split bamboo and the marks of every heel that ever turned there.
        float R = 4.32f * Ppu; int high = 9;
        for (int y = cy - (int)R - 2; y < cy + (int)R + high + 3; y++) for (int x = cx - (int)R - 2; x < cx + (int)R + 3; x++)
        {
            float dx = x - cx, dy = y - cy, d = (float)Math.Sqrt(dx * dx + dy * dy), low = (float)Math.Sqrt(dx * dx + (dy - high) * (dy - high));
            if (d > R) { if (low <= R && dy > 0) c.Put(x, y, y % 3 == 0 ? 0xFF4A3226 : (x + 400) % 13 == 0 ? 0xFF3A261E : Pick(Steps(0x5E4030, 0x74503A), 0.8f - (float)(low - d) / high * 0.2f - (d - R) / high, x, y)); else if (low <= R + 5 && dy > 0) c.Put(x, y, Ink.Mix(c.At(x, y), 0xFF2A2030, 0.4f)); continue; }
            int row = (int)Math.Floor(dy / 13f), seam = ((int)dy % 13 + 13) % 13, cut = ((x + row * 71) % 118 + 118) % 118; uint h = (uint)((row + 40) * 7919 + (x + row * 71 + 11800) / 118 * 104729); h = (h ^ h >> 7) * 2654435761;
            float t = 0.34f + (h >> 24) / 255f * 0.34f + (Noise(x / 24f, y / 2f, 8121) - 0.5f) * 0.5f - (d > R * 0.55f ? 0 : 0.08f);
            uint ink = seam == 0 || cut == 0 ? 0xFF6A4632 : seam == 1 ? Ink.Mix(Pick(board, t, x, y), 0xFFE8C898, 0.3f) : Pick(board, t, x, y);
            if (cut == 5 && (seam == 4 || seam == 9)) ink = 0xFF5A3C2E;
            if (d > R - 6) ink = d > R - 2 ? 0xFF6A4632 : ((int)((Math.Atan2(dy, dx) + 4) * 46)) % 9 == 0 ? 0xFF7E8E54 : Pick(Steps(0xA8B070, 0xC4C888), 0.5f + (R - 4 - d) / 5, x, y);
            c.Put(x, y, ink);
        }
        for (int i = 0; i < 40; i++) { double a = r.NextDouble() * Math.PI * 2, d = r.NextDouble() * R * 0.8; float x = cx + (float)(Math.Cos(a) * d), y = cy + (float)(Math.Sin(a) * d), w = 6 + r.Next(16); c.Stroke(2.2f, 1.2f, x - w, y + r.Next(-4, 5), x, y - 1, x + w, y + r.Next(-4, 5)).Fill((px, py, old) => old == 0 ? old : Ink.Mix(old, 0xFF6E4A38, 0.35f)); }
        foreach (int m in new[] { -1, 1 }) c.Stroke(3, 3, cx + m * 2.4f * Ppu, cy - 16, cx + m * 2.4f * Ppu, cy + 16).Fill((px, py, old) => Ink.Mix(old, 0xFFFFF8E8, 0.55f)); // where one stands and bows
        // Benches along the right: planks over stones, one of them with a cushion.
        for (int i = 0; i < 3; i++) { float x = Gx(17.75f), y = Gy(1.4f + i * 1.7f); c.Oval(x, y + 26, 13, 22).Fill((px, py, old) => Ink.Mix(old, 0xFF2A2030, 0.25f)); c.Box(x - 9, y - 20, 18, 42).Shade(StageWood.Darker(0.15f), 0.5f, true); if (i == 1) c.Box(x - 7, y - 4, 14, 15).Shade(StageRed, 0.4f, true); }
        Floor("ground_arena", c);
    }

    static void ArenaProps()
    {
        Ramp frame = Ramp.Of(0x8A4A38);
        void Skin(PixelCanvas c, float x, float y, float w, float h) { c.Oval(x, y, w, h).Shade(StageHide, 0.4f, true); c.Stroke(2, 2, Arc(x, y, w * 0.6f, h * 0.6f, 0, 360)).Within().Fill(StageHide.Dark); c.Oval(x + 3, y + 3, w * 0.3f, h * 0.3f).Within().Fill(Ink.Mix(StageHide.Base, 0xFF8A6A4A, 0.4f)); }
        Prop("arena_drum", -84, -152, 84, 26, c =>
        {
            foreach (int m in new[] { -1, 1 }) { c.Stroke(10, 11, m * 64, -138, m * 68, 12).Shade(frame, 0.5f, true); c.Stroke(8, 8, m * 78, 14, m * 56, 14).Shade(frame, 0.4f, true); c.Poly(m * 64 - 8, -138, m * 64 + 8, -138, m * 64, -150).Shade(Brass, 0.5f, true); }
            c.Box(-70, -126, 140, 9).Shade(frame, 0.5f, true); foreach (int m in new[] { -1, 1 }) c.Stroke(3, 3, m * 36, -118, m * 42, -98).Fill(Rope.Base);
            c.Oval(0, -52, 59, 57).Shade(StageRed, 0.9f, true); Skin(c, 0, -52, 49, 47); for (int i = 0; i < 18; i++) { double a = i * Math.PI / 9; c.Oval((float)Math.Cos(a) * 53.5f, -52 + (float)Math.Sin(a) * 51.5f, 2.6f, 2.6f).Fill(0xFFF0D080); }
            c.Stroke(5, 5, 44, 18, 78, 6).Shade(Wood, 0.4f, true); c.Oval(44, 18, 6, 6).Shade(StageRed, 0.4f, true);
        }, 70);
        // Eight strips of wood on nails, and one line at the top that somebody has scraped.
        Prop("arena_roll", -58, -166, 58, 22, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Box(m * 44 - 5, -150, 10, 160).Shade(StageWood.Darker(0.25f), 0.4f, true); c.Poly(-58, -146, 58, -146, 44, -162, -44, -162).Shade(Ramp.Of(0x6E6A5E), 0.5f, true); c.Box(-46, -140, 92, 112).Shade(StageWood, 0.3f, true);
            c.Box(-38, -134, 76, 11).Within().Fill(0xFFD8BE94); foreach (float x in new[] { -30f, -12, 4, 18 }) c.Stroke(1.6f, 1.2f, x, -130, x + 9, -127).Within().Fill(0xFF9A7A58);
            for (int i = 0; i < 8; i++) { float x = -36 + i % 4 * 19.5f, y = -116 + i / 4 * 42; c.Box(x, y, 14, 36).Within().Shade(StageHide, 0.3f); for (int k = 0; k < 4; k++) { c.Stroke(1.8f, 1.6f, x + 3, y + 6 + k * 8, x + 11, y + 5 + k * 8).Within().Fill(0xFF3E3438); c.Stroke(1.6f, 1.6f, x + 7, y + 3 + k * 8, x + 6 + k % 2 * 2, y + 10 + k * 8).Within().Fill(0xFF3E3438); } if (i == 2 || i == 5) c.Stroke(2.6f, 2.6f, x + 1, y + 33, x + 13, y + 3).Within().Fill(0xFFC8382E); }
        }, 50);
        Prop("arena_bench", -70, -46, 70, 24, c => { foreach (int m in new[] { -1, 1 }) c.Box(m * 52 - 6, -16, 12, 28).Shade(StageWood.Darker(0.3f), 0.3f, true); c.Poly(-62, -24, 62, -24, 66, -10, -66, -10).Shade(StageWood, 0.5f, true); c.Box(-66, -10, 132, 6).Shade(StageWood.Darker(0.2f), 0.2f, true); c.Blob(18, -24, 20, -36, 30, -40, 42, -36, 44, -24).Shade(Ramp.Of(0xB8C4CC), 0.6f, true); c.Oval(31, -37, 10, 3.4f).Fill(0xFFE8C078); c.Poly(-48, -26, -14, -28, -10, -14, -46, -14).Shade(Ramp.Of(0xF0ECE0), 0.4f, true); }, 60);
        Prop("arena_post", -22, -122, 22, 18, c => { c.Blob(-13, 6, -13, -104, -9, -112, 9, -112, 13, -104, 13, 6, 0, 10).Shade(StageWood.Darker(0.1f), 0.8f, true); foreach (float y in new[] { -84f, -76, -68 }) c.Stroke(5, 5, -13, y, 0, y + 3, 13, y).Within().Shade(StageRed, 0.3f); c.Oval(0, -108, 10, 4).Fill(0xFFD8B688); c.Stroke(2, 1.4f, -6, -50, -4, -30).Within().Fill(0xFF6E4A34); c.Stroke(2, 1.4f, 6, -44, 3, -14).Within().Fill(0xFF6E4A34); }, 20);
        foreach (int k in new[] { 0, 1 }) Prop("arena_flag" + (k == 0 ? "" : "_1"), -14, -226, 74, 14, c =>
        {
            float s = k == 0 ? 1 : -1; c.Stroke(6, 5, 0, 6, 0, -214).Shade(Ramp.Of(0xA8A860), 0.5f, true); c.Poly(-5, -212, 5, -212, 0, -224).Shade(Brass, 0.5f, true);
            c.Blob(2, -206, 24, -204 - 5 * s, 46, -198 + 5 * s, 66, -190 - 4 * s, 52, -176 + 3 * s, 64, -158 + 4 * s, 40, -154 - 4 * s, 20, -156 + 4 * s, 2, -152).Shade(StageRed, 0.7f, true); c.Stroke(3, 3, 4, -202, 24, -200 - 5 * s, 44, -194 + 5 * s, 58, -188 - 3 * s).Within().Fill(0xFFF0C870);
            c.Stroke(4, 4, 18, -188, 18, -170).Within().Fill(0xFFF4E4C0); c.Stroke(4, 4, 10, -180, 28, -181).Within().Fill(0xFFF4E4C0); c.Stroke(4, 3, 18, -174, 28, -164).Within().Fill(0xFFF4E4C0); c.Stroke(4, 3, 18, -174, 9, -163).Within().Fill(0xFFF4E4C0);
        }, 9);
        // The red cloth, and four things on it.
        Prop("arena_cloth", -52, -56, 52, 22, c => { c.Poly(-40, -34, 40, -34, 46, -14, -46, -14).Shade(StageRed, 0.4f, true); c.Poly(-46, -14, 46, -14, 42, 10, 24, 6, 0, 11, -24, 6, -42, 10).Shade(StageRed.Darker(0.15f), 0.5f, true); c.Stroke(2, 2, -44, -12, 44, -12).Fill(Brass.Lite); c.Stroke(7, 7, -34, -28, -20, -24, -8, -29).Shade(Ramp.Of(0xE8B050), 0.6f, true); c.Oval(6, -28, 8, 6).Shade(StageHide, 0.6f, true); c.Blob(18, -24, 17, -34, 24, -38, 28, -28, 27, -22).Shade(Ramp.Of(0x6A7A92), 0.6f, true); c.Stroke(4, 4, 32, -34, 38, -22).Shade(Ramp.Of(0xF4F0E4), 0.4f, true); }, 46);
        // Whoever came to look: hats, topknots, a child on somebody's neck.
        for (int v = 0; v < 3; v++)
        {
            int kind = v; Prop("arena_crowd" + (v == 0 ? "" : "_" + v), -122, -96, 122, 30, c =>
            {
                var q = new Random(8300 + kind); int[] coats = { 0x6A8AA0, 0xB8745A, 0x8A7AA0, 0x8E9A66, 0xC8A45E, 0x5E8A7E, 0xA85A66, 0x7E7468 }; int[] hair = { 0x2E2A38, 0x5A4034, 0x9A928E, 0x3E3440 };
                for (int row = 0; row < 2; row++) for (int i = 0; i < 7 - row; i++)
                {
                    float x = -98 + i * 32 + row * 16 + q.Next(-4, 5), y = 4 + row * 14 + q.Next(-3, 4) - 22; Ramp coat = Ramp.Of(coats[q.Next(8)]), own = Ramp.Of(hair[q.Next(4)]), skin = Ramp.Of(q.Next(3) == 0 ? 0xC08E68 : 0xE8BE98);
                    c.Blob(x - 15, y + 34, x - 14, y + 6, x - 7, y - 3, x + 7, y - 3, x + 14, y + 6, x + 15, y + 34).Shade(coat, 0.6f, true); c.Poly(x - 4, y - 3, x + 4, y - 3, x, y + 8).Fill(0xFFF0E6D0);
                    c.Oval(x, y - 13, 9, 10).Shade(skin, 0.4f, true); int what = q.Next(5);
                    if (what == 0) c.Poly(x - 19, y - 15, x, y - 31, x + 19, y - 15, x, y - 11).Shade(Ramp.Of(0xD8BE80), 0.6f, true); else { c.Blob(x - 10, y - 11, x - 10, y - 21, x, y - 26, x + 10, y - 21, x + 10, y - 11, x + 6, y - 17, x - 6, y - 17).Shade(own, 0.5f, true); if (what == 1) c.Oval(x, y - 28, 5, 5).Shade(own, 0.5f, true); if (what == 2) c.Stroke(4, 4, x - 9, y - 18, x + 9, y - 18).Fill(0xFFE8DCC4); }
                    foreach (int m in new[] { -1, 1 }) c.Oval(x + m * 3.6f, y - 12, 1.3f, 1.8f).Fill(0xFF2A2430); if (q.Next(3) == 0) c.Oval(x, y - 7, 2.2f, 1.8f).Fill(0xFF8A3E3A); if (q.Next(4) == 0) foreach (int m in new[] { -1, 1 }) { c.Stroke(6, 5, x + m * 12, y + 8, x + m * 17, y - 18).Shade(coat, 0.4f, true); c.Oval(x + m * 17, y - 20, 4, 4).Shade(skin, 0.4f, true); }
                }
                c.Stroke(4, 4, -118, 12, -60, 18, 0, 13, 60, 18, 118, 12).Shade(Rope, 0.5f, true);
            }, 0);
        }
        // From the plain: steps, the edge of the boards, the drum up there.
        Prop("arena_stage", -132, -150, 132, 34, c =>
        {
            foreach (int m in new[] { -1, 1 }) for (int i = 0; i < 2; i++) c.Box(m * (48 + i * 62) - 6, -34, 12, 52).Shade(StageWood.Darker(0.35f), 0.4f, true); c.Box(-116, -26, 232, 32).Fill(0xFF2E2430);
            c.Poly(-104, -58, 104, -58, 124, -30, -124, -30).Shade(StageWood, 0.4f, true); for (int i = 0; i < 3; i++) c.Stroke(1.6f, 1.6f, -110 - i * 5, -50 + i * 7, 110 + i * 5, -50 + i * 7).Within().Fill(StageWood.Dark); c.Box(-124, -30, 248, 11).Shade(StageWood.Darker(0.2f), 0.4f, true); c.Stroke(3, 3, -122, -25, -60, -20, 0, -25, 60, -20, 122, -25).Fill(0xFFC2443C);
            for (int i = 0; i < 3; i++) c.Box(-26 - i * 4, -22 + i * 14, 52 + i * 8, 14).Shade(StageWood.Darker(i * 0.06f), 0.4f, true);
            foreach (int m in new[] { -1, 1 }) c.Stroke(5, 5, -64 + m * 32, -56, -64 + m * 30, -132).Shade(frame, 0.5f, true); c.Stroke(6, 6, -102, -134, -26, -134).Shade(frame, 0.5f, true); c.Oval(-64, -92, 29, 29).Shade(StageRed, 0.8f, true); Skin(c, -64, -92, 23, 23);
        }, 124);
    }

    static void ArenaItems()
    {
        Item("belt_champion", c => { c.Stroke(20, 20, -44, -18, 0, -4, 44, -18).Shade(StageRed, 0.6f); c.Stroke(2.4f, 2.4f, -44, -24, 0, -10, 44, -24).Within().Fill(0xFFF0C870); c.Stroke(2.4f, 2.4f, -44, -12, 0, 2, 44, -12).Within().Fill(0xFFF0C870); c.Oval(0, -4, 17, 16).Shade(Brass, 0.9f); c.Stroke(3, 3, -7, -9, 7, -9, 0, 6, -7, -9).Fill(0xFF7A3A2E); c.Poly(-10, 10, 2, 10, -4, 44, -20, 46).Shade(StageRed.Darker(0.12f), 0.5f); c.Poly(2, 10, 12, 10, 22, 40, 8, 46).Shade(StageRed, 0.5f); });
        Item("hands_wrapped", c => { Ramp cloth = Ramp.Of(0xEEE4CE); foreach (int m in new[] { -1, 1 }) { c.Set(m * 22, 2, m * 12); c.Blob(-13, 42, -15, 8, -17, -16, -12, -36, 10, -38, 17, -18, 15, 8, 13, 42).Shade(cloth, 0.6f); c.Blob(m * -16, -6, m * -26, -14, m * -24, -26, m * -14, -20).Shade(Ramp.Of(0xE0B088), 0.5f); for (int i = 0; i < 6; i++) c.Stroke(2, 2, -16, 34 - i * 12, 0, 30 - i * 12, 16, 25 - i * 12).Within().Fill(cloth.Dark); c.Stroke(4, 2, 12, 36, 22, 44, 18, 52).Shade(cloth, 0.4f); } c.Reset(); });
        Item("feet_chalked", c => { foreach (int m in new[] { 0, 1 }) { float x = -20 + m * 18, y = -12 + m * 26; c.Blob(x - 26, y + 10, x - 24, y - 14, x - 8, y - 18, x + 4, y - 6, x + 28, y - 2, x + 34, y + 10, x + 10, y + 16).Shade(Ramp.Of(0x5E7E8E), 0.6f); c.Stroke(5, 5, x - 27, y + 13, x + 10, y + 18, x + 34, y + 12).Fill(0xFFF4F0E4); c.Stroke(2.6f, 2.6f, x - 6, y - 12, x + 6, y - 2).Fill(0xFFE8DCC0); } for (int i = 0; i < 9; i++) c.Oval(-46 + i * 11, 40 + i % 3 * 4, 4, 2.4f).Fill(0xFFF0ECE0); });
        Item("head_sweatband", c => { Ramp cloth = Ramp.Of(0x4E8A9A); c.Stroke(17, 17, Arc(0, 6, 40, 22, 190, 350)).Shade(cloth.Darker(0.3f), 0.4f); c.Stroke(18, 18, Arc(0, -2, 42, 24, 0, 180)).Shade(cloth, 0.7f); c.Stroke(2.4f, 2.4f, Arc(0, -5, 42, 24, 14, 166)).Fill(0xFFF0E4C8); c.Stroke(9, 5, 38, 2, 52, 18, 44, 40).Shade(cloth, 0.5f); c.Stroke(8, 5, 36, 6, 40, 24, 26, 42).Shade(cloth.Darker(0.1f), 0.5f); c.Blob(-34, -34, -40, -24, -34, -18, -28, -24).Fill(0xFFB8E4F4); });
        Item("charm_drumstick", c => { c.Set(0, 0, -42); c.Oval(-34, 0, 15, 14).Shade(StageRed, 0.8f); c.Stroke(11, 10, -22, 0, 26, 0).Shade(StageWood, 0.8f); c.Poly(26, -6, 36, -8, 30, -2, 40, 0, 30, 3, 34, 8, 26, 6).Shade(Ramp.Of(0xE8CFA0), 0.4f); for (int i = 0; i < 3; i++) c.Stroke(3, 3, 0 + i * 6, -6, 1 + i * 6, 6).Within().Fill(0xFF7A3A2E); c.Reset(); c.Stroke(3, 2, 10, -10, 22, 6, 18, 26).Fill(0xFFE8C878); });
        Item("ring_secondplace", c => { Hoop(c, Ramp.Of(0xB8C0CC), 11, 0, 8, 32, 30); foreach (float y in new[] { -30f, -20 }) c.Stroke(4, 4, -9 - (y + 30) * 0.4f, y, 9 + (y + 30) * 0.4f, y).Fill(0xFF3E4658); c.Stroke(3, 2, -26, -6, -20, -14).Fill(0xFFFFFFFF); });
        Item("charm_bamboowhistle", c => { Ramp cane = Ramp.Of(0xB8BC68); c.Set(0, 0, -34); c.Box(-42, -11, 78, 22).Shade(cane, 0.9f); foreach (float x in new[] { -18f, 14 }) c.Box(x, -13, 5, 26).Shade(cane.Darker(0.2f), 0.6f); c.Oval(-6, -5, 6, 4).Fill(0xFF3E3A22); c.Poly(36, -11, 48, -4, 48, 5, 36, 11).Shade(cane.Darker(0.1f), 0.5f); c.Oval(-42, 0, 4, 10).Fill(0xFF5E5A32); c.Reset(); c.Stroke(3, 3, -30, 26, -42, 40, -26, 48, -14, 38).Fill(0xFFC8503C); });
    }

    /// <summary>people, things, the ring in the middle of a bout, or what is seen from the plain.</summary>
    static void ArenaScene(string what, string file)
    {
        Everything();
        string[] all = { "boy", "second", "drum", "butcher", "monk", "twins", "poet", "soldier", "mask", "cook" };
        if (what == "people") { PixelCanvas p = Paper(all.Length * 84 + 10, 230, 0xFF8AA870); for (int i = 0; i < all.Length; i++) { Lay(p, Person(Wardrobe.Wayfarer("road.a_" + all[i]), new Pose { Facing = Facing.Front, Time = 1.3f + i }), 6 + i * 84, 6); Lay(p, Person(Wardrobe.Wayfarer("road.a_" + all[i]), new Pose { Facing = Facing.Right, Time = 1.3f + i }), 6 + i * 84, 118); } Png(file, p.Px, p.W, p.H, 3); return; }
        if (what == "things") { PixelCanvas t = Paper(620, 420, 0xFF8AA870); int x = 8, y = 8, row = 0; string[] mine = { "item_belt_champion", "item_hands_wrapped", "item_feet_chalked", "item_head_sweatband", "item_charm_drumstick", "item_ring_secondplace", "item_charm_bamboowhistle" }; foreach (var kv in made) { if (!kv.Key.StartsWith("arena_") && Array.IndexOf(mine, kv.Key) < 0) continue; if (x + kv.Value.C.W > 612) { x = 8; y += row + 8; row = 0; } Lay(t, kv.Value.C, x, y); x += kv.Value.C.W + 10; row = Math.Max(row, kv.Value.C.H); } Png(file, t.Px, t.W, t.H, 3); return; }
        const int W = 800, H = 420; PixelCanvas s = Paper(W, H, 0xFF8AA870); Art g = made["ground_arena"]; int ox = 0, oy = (int)(9.6f * Ppu);
        int Sx(float x) => ox + 20 + (int)(x * Ppu); int Sy(float y) => oy - (int)(y * Ppu);
        Lay(s, g.C, Sx(0) - (int)g.X, Sy(0) - (int)g.Y);
        var draw = new List<(float y, Action act)>(); void Put(string n, float x, float y) => draw.Add((y, () => { Art p = made[n]; Lay(s, p.C, Sx(x) - (int)p.X, Sy(y) - (int)p.Y); }));
        void Body(Look l, float x, float y, Pose p) => draw.Add((y, () => { PixelCanvas b = Person(l, p); Lay(s, b, Sx(x) - b.W / 2, Sy(y) - b.H + 12); }));
        Put("arena_drum", 2.6f, 7.2f); Put("arena_cloth", 1.1f, 6.7f); Put("arena_roll", 1.5f, 4.3f); Put("arena_bench", 16.65f, 6.6f); Put("arena_crowd", 6.1f, 8.75f); Put("arena_crowd_1", 9.3f, 8.85f); Put("arena_crowd_2", 12.3f, 8.75f); Put("arena_flag", 4.1f, 8.1f); Put("arena_flag_1", 13.9f, 8.1f); Put("arena_flag", 3.9f, 0.7f); Put("arena_flag_1", 14, 0.5f);
        Body(Wardrobe.Wayfarer("road.a_drum"), 2.75f, 7.62f, new Pose { Facing = Facing.Front, Time = 1, Tending = true });
        for (int i = 0; i < 5; i++) { Vec2 at = World.ArenaPlaces[i]; Body(Wardrobe.Wayfarer("road.a_" + new[] { "butcher", "monk", "poet", "soldier", "mask" }[i]), at.X, at.Y, new Pose { Facing = Facing.Left, Time = i }); }
        Body(Wardrobe.Self("sex.female", "face.gentle", "skin_tone.fair", "hair.half_up", "build.even", "outer.wide_sleeve"), 7.4f, 4.2f, new Pose { Facing = Facing.Right, Time = 1, HasBlade = true }); Body(Wardrobe.Wayfarer("road.a_twins"), 10.4f, 4.5f, new Pose { Facing = Facing.Left, Time = 2, HasBlade = true });
        for (int i = 0; i < 900; i++) { double a = i * Math.PI / 450; for (int k = 0; k < 3; k++) { int x = Sx(9) + (int)(Math.Cos(a) * (3.95 * Ppu + k)), y = Sy(4.4f) - (int)(Math.Sin(a) * (3.95 * Ppu + k)); s.Put(x, y, 0xFFFAF2DC); } }
        draw.Sort((a, b) => b.y.CompareTo(a.y)); foreach (var d in draw) d.act(); Png(file, s.Px, s.W, s.H, 2);
    }
}
