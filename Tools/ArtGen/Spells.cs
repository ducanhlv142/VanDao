using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>What the ten spells leave in the world, the ten places where they are understood, and the stall on the plain.</summary>
static partial class ArtGen
{
    static void SpellArt() { SpellThings(); InsightPlaces(); TeaThings(); TeaItems(); }

    static readonly Ramp Green = Ramp.Of(0x62A85A), Bark = Ramp.Of(0x7A5642), Flame = Ramp.Of(0xF07A34), Stone = Ramp.Of(0x9A8E9E), Loam = Ramp.Of(0xA07650), BellGold = Ramp.Of(0xC08A3C), Tidewater = Ramp.Of(0x4E9AD0);

    static void SpellThings()
    {
        Prop("spell_seed", -22, -26, 22, 12, c =>
        {
            c.Blob(-9, 2, -7, -8, 0, -12, 7, -8, 9, 2, 0, 6).Shade(Bark, 0.7f, true); c.Stroke(3, 2, 0, -11, 2, -18, 9, -21).Shade(Green, 0.4f); c.Oval(10, -21, 4, 2.6f).Fill(Green.Lite);
            c.Stroke(2, 1.6f, -8, 3, -18, 6).Fill(Green.Base); c.Stroke(2, 1.6f, 8, 3, 19, 5).Fill(Green.Base);
        }, 0, "lit", true, c => Halo(c, 0, -6, 20, 0x7ADC6A));
        for (int k = 0; k < 2; k++)
        {
            float w = k == 0 ? 0 : 4;
            Prop("spell_vines" + (k == 0 ? "" : "_1"), -52, -84, 52, 22, c =>
            {
                foreach (var (x, h, bend) in new[] { (-38f, 48f, 18f), (-18f, 72f, 12f), (4f, 60f, -14f), (24f, 76f, -12f), (40f, 44f, -20f) })
                {
                    c.Stroke(8, 3, x, 10, x + bend * 0.2f - w, -h * 0.4f, x + bend + w, -h * 0.75f, x + bend * 0.4f, -h).Shade(Green.Darker(0.12f), 0.6f, true);
                    for (int i = 1; i < 4; i++) { float y = 6 - h * i * 0.24f, m = i % 2 == 0 ? 1 : -1; c.Poly(x + bend * i * 0.2f, y, x + bend * i * 0.2f + m * 11, y - 8, x + bend * i * 0.2f + m * 3, y - 9).Fill(i == 2 ? Green.Lite : Green.Base); }
                }
                c.Stroke(6, 5, -40, 4, -14, 13, 14, 12, 42, 3).Shade(Bark, 0.5f, true);
            }, 0, "lit");
            Prop("spell_sapling" + (k == 0 ? "" : "_1"), -34, -92, 34, 14, c =>
            {
                c.Stroke(8, 4, 0, 8, -2, -20, 3, -44).Shade(Bark, 0.6f, true); c.Stroke(4, 2, 0, -22, -14, -36).Shade(Bark, 0.4f, true); c.Stroke(4, 2, 1, -30, 15, -44).Shade(Bark, 0.4f, true);
                foreach (var (x, y, r) in new[] { (-16f, -42f, 13f), (17f, -50f, 14f), (2f, -64f, 18f), (-8f, -54f, 12f) }) c.Oval(x + w * 0.4f, y - w * 0.3f, r, r * 0.8f).Shade(Green, 0.7f, true, 0.3f, 0.6f);
                foreach (var (x, y) in new[] { (-20f, -46f), (10f, -70f), (22f, -52f), (-2f, -58f) }) c.Oval(x + w * 0.4f, y, 3, 2.4f).Within().Fill(0xE8FFB0);
            }, 13, "lit", true, c => Halo(c, 0, -52, 34, 0x9AF08A));
            Prop("spell_lotus" + (k == 0 ? "" : "_1"), -58, -56, 58, 26, c =>
            {
                float f = k == 0 ? 0 : 7;
                foreach (int m in new[] { -1, 1 }) { c.Blob(m * 6, 14, m * 30, 14, m * (52 - f * 0.4f), -6, m * 34, -8, m * 12, 0).Shade(Flame.Darker(0.18f), 0.5f, true); c.Blob(m * 2, 12, m * 20, 6, m * 34, -26 - f, m * 17, -18, m * 4, -4).Shade(Flame, 0.6f, true); }
                c.Blob(-13, 14, -17, -8, 0, -46 - f, 17, -8, 13, 14).Shade(Ramp.Of(0xFFB040), 0.7f, true); c.Blob(-7, 12, -8, -6, 1, -28 - f, 8, -6, 7, 12).Fill(0xFFF0A8);
            }, 0, "unlit", true, c => Halo(c, 0, -8, 52, 0xFF8A3A));
            Prop("spell_crow" + (k == 0 ? "" : "_1"), -26, -24, 26, 16, c =>
            {
                float up = k == 0 ? -18 : 8;
                c.Poly(-3, -4, -14, up * 0.6f - 3, -24, up, -18, up * 0.4f + 4, -8, 4).Shade(Flame, 0.5f); c.Poly(3, -4, 14, up * 0.6f - 3, 24, up, 18, up * 0.4f + 4, 8, 4).Shade(Flame.Darker(0.1f), 0.5f);
                c.Blob(-11, 1, -6, -6, 5, -7, 11, -3, 6, 4, -16, 7).Shade(Ramp.Of(0x5A2430), 0.6f); c.Poly(12, -6, 19, -4, 12, -2).Fill(0xFFE08A); c.Oval(9, -5, 1.4f, 1.4f).Fill(0xFFF6C0);
            }, 0, "unlit", false, c => Halo(c, 0, -2, 20, 0xFF7A2A));
            Prop("spell_wave" + (k == 0 ? "" : "_1"), -50, -66, 50, 18, c =>
            {
                float f = k == 0 ? 0 : 5;
                c.Blob(-46, 12, -40, -18 - f, -20, -46, 4, -58 + f, 30, -46, 44, -20 + f, 47, 12, 0, 16).Shade(Tidewater, 0.7f, true, 0.3f, 0.62f);
                c.Stroke(8, 5, -38, -20 - f, -20, -46, 4, -57 + f, 29, -45, 43, -20 + f).Fill(0xE4F8FF); foreach (float x in new[] { -26f, -4f, 18f }) c.Stroke(3, 2, x, 8, x - 4 + f, -14, x + 4, -32).Within().Fill(0xA8DCF4);
                foreach (var (x, y) in new[] { (-44f, -30f), (-24f, -60f), (24f, -60f), (46f, -34f) }) c.Oval(x, y + f, 3, 3).Fill(0xF4FFFF);
            }, 0, "lit", true);
        }
        Prop("spell_pillar", -36, -128, 36, 16, c =>
        {
            c.Poly(-26, 8, -24, -96, -12, -116, 10, -120, 22, -100, 27, 8, 0, 14).Shade(Stone, 0.6f, true, 0.3f, 0.66f);
            foreach (var (x, y, u, v) in new[] { (-18f, -70f, 4f, -62f), (2f, -90f, 18f, -84f), (-20f, -28f, -2f, -34f), (4f, -20f, 21f, -28f) }) c.Stroke(2, 2, x, y, u, v).Within().Fill(Stone.Line);
            c.Stroke(4, 4, -14, -102, -14, -42).Within().Fill(Stone.Lite); foreach (var (x, y) in new[] { (-28f, 8f), (26f, 10f), (-8f, 13f) }) c.Oval(x, y, 9, 5).Shade(Loam, 0.5f, true);
        }, 28);
        Prop("spell_pillar_down", -8, -30, 262, 26, c =>
        {
            c.Poly(0, -20, 100, -24, 210, -22, 244, -10, 250, 8, 236, 18, 90, 20, 2, 16).Shade(Stone, 0.6f, true, 0.3f, 0.6f); foreach (float x in new[] { 62f, 128f, 190f }) c.Stroke(3, 3, x, -22, x + 6, -2, x - 4, 18).Within().Fill(Stone.Line); c.Stroke(4, 4, 12, -12, 226, -13).Within().Fill(Stone.Lite);
        });
        Prop("spell_needle", -26, -6, 30, 8, c => { c.Poly(-24, -1, 14, -3, 28, 1, 14, 4, -24, 3).Fill(0xF4F8FF); c.Stroke(1.6f, 1.6f, -22, 2.4f, 12, 3).Within().Fill(0x9CB4D4); }, 0, "unlit", false);
        Prop("spell_bell", -58, -148, 58, 12, c =>
        {
            c.Stroke(6, 6, -52, 4, -50, -30, -46, -64, -40, -92, -32, -112, -14, -128, 14, -128, 32, -112, 40, -92, 46, -64, 50, -30, 52, 4).Fill(0xFFFFE08A); c.Stroke(3, 3, -44, 2, -40, -58, -28, -102, -10, -118).Fill(0xFFFFF4C8);
            foreach (float y in new[] { -96f, -58f, -18f }) c.Stroke(2.6f, 2.6f, Arc(0, y, y < -90 ? 38 : y < -50 ? 47 : 50, 9, 10, 170)).Fill(0xFFF0B850); c.Oval(0, -136, 7, 7).Fill(0xFFFFE08A); c.Oval(0, -136, 3, 3).Fill(0xFFFFFFFF);
        }, 0, "unlit", false, c => Halo(c, 0, -60, 50, 0xF0C050));
        Prop("spell_moon", -44, -26, 44, 22, c => { c.Oval(0, 0, 40, 18).Fill(0xFF4E86C0); c.Stroke(3, 3, Arc(0, 0, 40, 18, 0, 360, 0, 28)).Fill(0xFFCFF0FF); c.Oval(0, 0, 17, 9).Fill(0xFFF4FCFF); c.Oval(5, -2, 11, 6).Fill(0xFF6EA4D4); c.Stroke(2, 2, Arc(0, 0, 29, 13, 200, 300)).Fill(0xFFA8D8F4); }, 0, "unlit", false, c => Halo(c, 0, 0, 38, 0x7FC8F0));
        Prop("insight_spark", -18, -18, 18, 18, c => { c.Oval(0, 0, 8, 8).Fill(0xFFFFF0B0); c.Oval(0, 0, 4.4f, 4.4f).Fill(0xFFFFFFFF); foreach (var (x, y) in new[] { (0f, -14f), (0f, 14f), (-14f, 0f), (14f, 0f) }) c.Stroke(2, 1.6f, x * 0.6f, y * 0.6f, x, y).Fill(0xE0FFF0B0); }, 0, "unlit", false, c => Halo(c, 0, 0, 17, 0xFFE890));
    }

    static void InsightPlaces()
    {
        void Print(PixelCanvas c, float x, float y, float s, bool deep) { c.Oval(x, y, 34 * s, 15 * s).Fill(deep ? 0x8A2A2036u : 0x642A2036u); c.Oval(x - 13 * s, y + 5 * s, 15 * s, 7 * s).Fill(deep ? 0x6E2A2036u : 0x502A2036u); c.Oval(x + 13 * s, y + 5 * s, 15 * s, 7 * s).Fill(deep ? 0x6E2A2036u : 0x502A2036u); foreach (int m in new[] { -1, 1 }) for (int i = 0; i < 3; i++) c.Stroke(2, 1.6f, x + m * (32 + i * 4) * s, y + (4 - i * 7) * s, x + m * (39 + i * 4) * s, y - (4 + i * 8) * s).Fill(0xC884A05A); }
        Prop("insight_prints", -54, -26, 54, 26, c => Print(c, 0, 0, 1, true), 0, "lit", false);
        Prop("insight_prints_both", -54, -26, 54, 96, c => { Print(c, 0, 0, 1, true); Print(c, 4, 70, 0.66f, false); }, 0, "lit", false);
        Prop("insight_stump", -72, -78, 78, 26, c =>
        {
            foreach (var p in new[] { new[] { -20f, 4, -46, 10, -68, 20 }, new[] { 22f, 6, 44, 14, 72, 14 }, new[] { 2f, 12, 8, 22 } }) c.Stroke(12, 4, p).Shade(Bark.Darker(0.1f), 0.5f, true);
            c.Poly(-34, 10, -30, -40, 30, -44, 36, 10, 0, 18).Shade(Bark, 0.6f, true, 0.3f, 0.66f); c.Oval(0, -43, 31, 13).Shade(Ramp.Of(0xD8B080), 0.3f, true); foreach (float r in new[] { 22f, 13f, 5f }) c.Stroke(1.8f, 1.8f, Arc(0, -43, r, r * 0.42f, 0, 360, 0, 20)).Within().Fill(0xA87A50);
            foreach (float x in new[] { -18f, 2f, 20f }) c.Stroke(2, 2, x, 10, x - 2, -26).Within().Fill(Bark.Line);
            c.Stroke(5, 2, 28, -4, 44, -28, 38, -50, 52, -66).Shade(Green, 0.4f, true); foreach (var (x, y) in new[] { (46f, -34f), (36f, -50f), (54f, -68f) }) c.Poly(x, y, x + 12, y - 8, x + 4, y + 4).Fill(Green.Lite);
        }, 40);
        Prop("insight_boulder", -78, -112, 78, 22, c =>
        {
            c.Blob(-70, 6, -64, -48, -34, -92, 10, -104, 48, -80, 68, -34, 70, 8, 0, 18).Shade(Stone, 0.7f, true, 0.3f, 0.66f); c.Blob(-52, -52, -30, -82, 6, -92, 20, -78, -20, -62).Within().Fill(Stone.Lite);
            c.Stroke(3, 2, 18, -96, 10, -60, 24, -36, 16, -4).Within().Fill(Stone.Line); foreach (var (x, y, r) in new[] { (-48f, -12f, 15f), (46f, -10f, 12f), (-28f, 4f, 10f) }) c.Oval(x, y, r, r * 0.6f).Within().Shade(Ramp.Of(0x7A9A58), 0.5f);
        }, 70);
        Prop("insight_stubble", -84, -32, 84, 34, c =>
        {
            c.Blob(-76, 2, -50, -20, 4, -26, 58, -18, 78, 4, 40, 26, -36, 28).Fill(0xD84A3E46); c.Blob(-50, 4, -20, -12, 34, -10, 48, 6, 10, 18, -30, 18).Fill(0xE0302834);
            var r = new Random(7); for (int i = 0; i < 26; i++) { float x = r.Next(-70, 70), y = r.Next(-18, 22); c.Stroke(2.4f, 1.8f, x, y, x + r.Next(-3, 4), y - 11).Fill(i % 3 == 0 ? 0xFFD8B070 : 0xFF8A6848); }
            foreach (var (x, y) in new[] { (-30f, 2f), (8f, -4f), (26f, 10f), (-8f, 14f), (46f, 0f) }) { c.Oval(x, y, 4, 3).Fill(0xFFF07A34); c.Oval(x, y, 2, 1.6f).Fill(0xFFFFE08A); }
        }, 0, "lit", false, c => Halo(c, 4, 4, 40, 0xF06A2A));
        Prop("insight_seedling", -66, -46, 66, 28, c =>
        {
            c.Blob(-58, 2, -30, -18, 20, -20, 58, -2, 30, 20, -28, 20).Fill(0xC8B89068); c.Oval(0, 2, 24, 11).Fill(0xF06A4A38);
            foreach (var p in new[] { new[] { -20f, 2, -38, -6, -56, -2 }, new[] { 18f, -4, 34, -14, 50, -10 }, new[] { 14f, 8, 28, 16, 44, 14 }, new[] { -12f, 8, -26, 18, -38, 16 } }) c.Stroke(4, 1.6f, p).Fill(0xFF5A4034);
            c.Stroke(4, 3, 0, 4, 1, -12, 0, -22).Shade(Green, 0.4f, true); c.Blob(0, -20, -9, -34, -22, -34, -18, -22).Shade(Green, 0.7f, true); c.Blob(0, -20, 9, -36, 23, -37, 18, -24).Shade(Green, 0.7f, true);
        }, 0, "lit", false, c => Halo(c, 0, -22, 26, 0x9AF08A));
        Prop("insight_surf", -92, -92, 92, 26, c =>
        {
            Ramp wet = Ramp.Of(0x6E7A92); c.Poly(-86, 10, -80, -34, -52, -44, -44, -82, -10, -86, 10, -60, 48, -56, 80, -26, 86, 12, 0, 20).Shade(wet, 0.6f, true, 0.3f, 0.66f); c.Blob(-34, -30, -30, -66, -8, -70, 6, -40, 0, -18, -24, -16).Within().Fill(wet.Dark); // where a back has leaned
            c.Stroke(3, 3, -74, -30, -54, -38).Within().Fill(wet.Lite); c.Stroke(3, 3, 16, -52, 46, -50, 72, -26).Within().Fill(wet.Lite); foreach (var (x, y) in new[] { (-70f, 10f), (-30f, 15f), (20f, 16f), (64f, 12f) }) c.Stroke(5, 3, x - 16, y, x, y - 4, x + 16, y + 1).Fill(0xE4F8FF);
        }, 84);
        Prop("insight_pool", -76, -36, 76, 38, c =>
        {
            foreach (var (x, y, r) in new[] { (-62f, -8f, 13f), (-34f, -24f, 11f), (4f, -28f, 12f), (44f, -20f, 13f), (66f, 2f, 12f), (-58f, 14f, 12f), (52f, 20f, 11f), (-20f, 27f, 10f), (18f, 28f, 11f) }) c.Oval(x, y, r, r * 0.62f).Shade(Ramp.Of(0x7A8298), 0.6f, true);
            c.Oval(0, 1, 56, 24).Shade(Ramp.Of(0x3A6A9A), 0.3f); c.Oval(6, 2, 17, 9).Fill(0xF4FAFF); c.Oval(12, 0, 11, 6).Fill(0x5A8CBC); foreach (var (x, y) in new[] { (-30f, -6f), (-22f, 12f), (34f, 8f) }) c.Stroke(2, 2, x - 10, y, x + 10, y).Within().Fill(0x9CD0EC);
        }, 0, "lit", false, c => Halo(c, 6, 2, 36, 0x9CD0F4));
        Prop("insight_cliff", -100, -158, 104, 22, c =>
        {
            c.Poly(-92, 10, -84, -58, -46, -108, 8, -148, 62, -150, 40, -112, 62, -74, 44, -38, 74, 8, 0, 18).Shade(Loam, 0.7f, true, 0.3f, 0.66f); foreach (var p in new[] { new[] { 36f, -140, 14, -100, 30, -66, 8, -20 }, new[] { -40f, -96, -22, -60, -44, -24 }, new[] { -70f, -44, -52, -20 } }) c.Stroke(4, 2, p).Within().Fill(Loam.Line);
            foreach (float y in new[] { -112f, -78f, -44f }) c.Stroke(4, 4, -60 - y * 0.1f, y + 40, -10, y + 18, 30, y + 14).Within().Fill(Loam.Lite); c.Blob(-52, -110, 4, -152, 66, -156, 62, -142, 6, -138, -40, -98).Shade(Ramp.Of(0x86A058), 0.6f, true); foreach (var (x, y) in new[] { (72f, 12f), (90f, 8f), (-88f, 14f) }) c.Oval(x, y, 9, 6).Shade(Loam, 0.6f, true);
        }, 84);
        Prop("insight_bell", -72, -168, 72, 18, c =>
        {
            Ramp wood = Ramp.Of(0x6A4A48); foreach (int m in new[] { -1, 1 }) { c.Box(m * 56 - 6, -132, 12, 142).Shade(wood, 0.6f, true); c.Oval(m * 56, 12, 12, 5).Shade(Stone, 0.5f, true); }
            c.Box(-64, -128, 128, 10).Shade(wood, 0.6f, true); c.Poly(-72, -132, -50, -156, 50, -156, 72, -132).Shade(Ramp.Of(0x4A5470), 0.6f, true); foreach (float x in new[] { -44f, -22f, 0f, 22f, 44f }) c.Stroke(3, 3, x * 0.9f, -154, x * 1.2f, -133).Within().Fill(0x303A56);
            c.Stroke(4, 4, 0, -118, 0, -106).Fill(0xB89A70); c.Blob(-34, -22, -32, -66, -22, -96, 0, -106, 22, -96, 32, -66, 34, -22, 38, -14, -38, -14).Shade(BellGold, 0.9f, true, 0.3f, 0.66f); foreach (float y in new[] { -78f, -42f }) c.Stroke(3, 3, -32, y, 0, y + 4, 32, y).Within().Fill(BellGold.Line); foreach (float x in new[] { -16f, 0f, 16f }) c.Oval(x, -60, 4, 4).Within().Fill(BellGold.Lite); c.Stroke(4, 4, -22, -84, -26, -50).Within().Fill(BellGold.Shine);
        }, 60);
        Prop("insight_rooftops", -112, -112, 112, 18, c =>
        {
            Ramp wall = Ramp.Of(0xD8C8B4), tile = Ramp.Of(0x4A5470), bird = Ramp.Of(0x2E2A44); c.Poly(-100, 10, -100, -58, 100, -58, 100, 10).Shade(wall, 0.4f, true, 0.3f, 0.7f); c.Poly(-70, 10, -78, -10, -58, -20, -50, 10).Within().Fill(0xA08A78); foreach (var (x, y) in new[] { (-20f, -30f), (30f, -14f), (66f, -36f) }) c.Box(x, y, 22, 9).Within().Fill(0xC09A82);
            c.Poly(-108, -54, -98, -72, 98, -72, 108, -54).Shade(tile, 0.6f, true); for (int i = -9; i <= 9; i++) c.Stroke(2.4f, 2.4f, i * 10.6f, -70, i * 11.4f, -56).Within().Fill(tile.Line); foreach (var (x, s) in new[] { (-84f, 1f), (-60f, 0.9f), (-26f, 1.05f), (2f, 0.95f), (34f, 1f), (76f, 1.1f) }) { c.Blob(x - 9 * s, -72, x - 9 * s, -86 * s - 4, x + 1, -92 * s, x + 9 * s, -82, x + 13 * s, -70).Shade(bird, 0.6f, true); c.Oval(x - 5 * s, -93 * s, 6 * s, 5.4f * s).Shade(bird, 0.6f, true); c.Poly(x - 10 * s, -94 * s, x - 19 * s, -91 * s, x - 10 * s, -89 * s).Fill(0xD8A050); c.Oval(x - 6 * s, -94 * s, 1.4f, 1.4f).Fill(0xFFC060); c.Stroke(3, 2, x, -70, x + 1, -60).Fill(0xF0F0E8); }
        }, 100);
        Prop("insight_forge", -92, -112, 88, 22, c =>
        {
            Ramp brick = Ramp.Of(0x8A5A50); c.Poly(-84, 10, -78, -66, -62, -92, -24, -92, -8, -66, -4, 10).Shade(brick, 0.6f, true, 0.3f, 0.66f); c.Blob(-62, 6, -60, -30, -44, -42, -28, -30, -26, 6).Within().Fill(0x241C2C); c.Oval(-44, 2, 14, 5).Within().Fill(0x6A6470); foreach (float y in new[] { -78f, -58f, -16f }) c.Stroke(2, 2, -80, y, -10, y).Within().Fill(brick.Line); c.Box(-56, -110, 26, 22).Shade(brick.Darker(0.1f), 0.5f, true);
            c.Poly(18, 12, 26, -8, 24, -20, 60, -20, 58, -8, 66, 12).Shade(Bark, 0.5f, true); c.Poly(8, -34, 26, -40, 74, -40, 74, -28, 54, -26, 52, -18, 30, -18, 28, -26).Shade(Ramp.Of(0x5A6078), 0.8f, true); foreach (var (x, y) in new[] { (30f, -46f), (38f, -44f), (46f, -48f), (54f, -45f), (62f, -47f) }) c.Stroke(2.4f, 1.6f, x - 9, y + 4, x + 9, y - 2).Fill(0xF0F6FF);
        }, 78);
    }

    static void TeaThings()
    {
        Prop("tea_stall", -118, -156, 118, 22, c =>
        {
            Ramp pole = Ramp.Of(0xB08A5A), awning = Ramp.Of(0xE8D8B8), table = Ramp.Of(0xA8704A);
            foreach (float x in new[] { -96f, 96f }) c.Box(x - 4, -118, 8, 128).Shade(pole, 0.5f, true); c.Blob(-112, -112, -92, -140, 0, -150, 92, -140, 112, -112, 60, -106, 0, -104, -60, -106).Shade(awning, 0.6f, true, 0.3f, 0.7f); foreach (var (x, y) in new[] { (-60f, -128f), (34f, -134f) }) c.Box(x, y, 22, 17).Within().Fill(0xB8C49A); foreach (float x in new[] { -80f, -40f, 0f, 40f, 80f }) c.Stroke(2, 2, x, -108, x * 0.86f, -142).Within().Fill(awning.Dark);
            c.Box(-78, -46, 116, 10).Shade(table, 0.6f, true); foreach (float x in new[] { -70f, 30f }) c.Box(x - 4, -38, 8, 48).Shade(table.Darker(0.15f), 0.4f, true); foreach (var (x, k) in new[] { (-60f, 0xE4ECF0), (-40f, 0xD8E4DC), (12f, 0xE4ECF0) }) { c.Blob(x - 8, -56, x - 6, -47, x + 6, -47, x + 8, -56).Shade(Ramp.Of(k), 0.6f, true); }
            c.Blob(-26, -48, -28, -64, -14, -72, 0, -64, -2, -48).Shade(Ramp.Of(0x8A5A48), 0.7f, true); c.Stroke(4, 3, -1, -58, 10, -66).Shade(Ramp.Of(0x8A5A48), 0.4f, true);
            c.Blob(58, 8, 56, -20, 66, -30, 86, -30, 92, -20, 90, 8).Shade(Ramp.Of(0x9A7A6A), 0.6f, true); c.Blob(64, 4, 66, -12, 82, -12, 84, 4).Within().Fill(0x2A2030); // nothing burns in it
            c.Blob(58, -34, 60, -52, 74, -58, 88, -52, 90, -34).Shade(Ramp.Of(0x4E5468), 0.8f, true); c.Stroke(4, 3, 88, -44, 100, -54).Shade(Ramp.Of(0x4E5468), 0.4f, true); c.Stroke(3, 2, 72, -62, 78, -74, 71, -86, 78, -100).Fill(0xA8F0F4F8);
        }, 100);
        Prop("tea_stone", -40, -96, 40, 18, c => { c.Blob(-32, 8, -36, -14, -22, -38, -16, -64, 0, -84, 15, -66, 21, -38, 35, -14, 32, 8, 0, 14).Shade(Stone, 0.7f, true, 0.3f, 0.66f); c.Stroke(3, 2, -14, -36, 0, -28, 14, -37).Within().Fill(Stone.Line); c.Oval(-18, -4, 9, 4).Within().Shade(Ramp.Of(0x7A9A58), 0.5f); }, 32);
    }

    static void TeaItems()
    {
        Item("charm_teacup", c => { c.Blob(-34, -14, -28, 20, -12, 32, 12, 32, 28, 20, 34, -14).Shade(Ramp.Of(0xDCE8E4), 0.8f); c.Oval(0, -14, 34, 11).Shade(Ramp.Of(0xB8C8C4), 0.3f); c.Oval(0, -12, 27, 7).Fill(0xB08848); c.Poly(24, -20, 32, -19, 29, -9).Fill(0x3A3448); c.Stroke(4, 4, -22, 6, -8, 14, 8, 8, 22, 12).Within().Fill(0x5A8CA0); c.Stroke(4, 3, -8, -26, -2, -34, -9, -42).Fill(0xF4F8FF); c.Stroke(4, 3, 8, -26, 14, -36, 7, -46).Fill(0xF4F8FF); });
        Item("ring_sittinggrass", c => { Hoop(c, Ramp.Of(0xA8B45A), 9, 0, 6, 31, 28); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; float x = (float)Math.Cos(a) * 31, y = 6 + (float)Math.Sin(a) * 28; c.Stroke(3, 3, x - 5, y + 3, x + 5, y - 3).Within().Fill(0x6E7E3A); } foreach (var (x, y) in new[] { (-10f, -42f), (2f, -48f), (13f, -40f) }) c.Stroke(4, 2, 0, -20, x, y).Shade(Green, 0.4f); });
        Item("belt_teacloth", c => { Hoop(c, Ramp.Of(0xE8E0CC), 15, 0, -6, 41, 23); c.Poly(-14, 6, 12, 6, 16, 44, -8, 46).Shade(Ramp.Of(0xE8E0CC), 0.5f); foreach (float y in new[] { 16f, 24f, 36f }) c.Stroke(3, 3, -12, y, 14, y - 1).Within().Fill(0x6A92A8); c.Oval(-1, 6, 13, 9).Shade(Ramp.Of(0xD8CCB0), 0.7f); });
    }

    static void SpellIcons()
    {
        Icon("snare", 0x3E8A4A, c => c.Stroke(4, 4, Arc(0, 18, 40, 16, 0, 360, 0, 24)).Fill(0x9AE08A), c => { foreach (var (x, h, b) in new[] { (-24f, 50f, 16f), (0f, 64f, -10f), (24f, 48f, -18f) }) c.Stroke(11, 4, x, 32, x - b * 0.3f, 6, x + b, -h * 0.4f, x + b * 0.2f, -h * 0.68f).Shade(Green, 0.6f); foreach (var (x, y) in new[] { (-14f, 2f), (8f, -8f), (18f, 6f) }) c.Poly(x, y, x + 13, y - 10, x + 5, y + 5).Fill(0xD8FFB8); });
        Icon("sapling", 0x5AA84A, c => c.Oval(0, -8, 42, 38).Fill(0x3E7A44), c => { c.Stroke(10, 6, 0, 42, -2, 14, 3, -8).Shade(Bark, 0.6f); foreach (var (x, y, r) in new[] { (-20f, -4f, 15f), (20f, -10f, 16f), (0f, -26f, 20f) }) c.Oval(x, y, r, r * 0.8f).Shade(Green, 0.7f); foreach (var (x, y) in new[] { (-22f, -8f), (4f, -32f), (22f, -14f) }) c.Oval(x, y, 4, 3).Fill(0xF0FFC0); });
        Icon("lotus", 0xC84E2A, c => c.Oval(0, 26, 44, 12).Fill(0xF0A040), c => { foreach (int m in new[] { -1, 1 }) { c.Blob(m * 4, 26, m * 28, 24, m * 46, 0, m * 30, -4, m * 10, 6).Shade(Flame.Darker(0.15f), 0.5f); c.Blob(m * 2, 24, m * 18, 14, m * 30, -22, m * 14, -14, m * 3, 0).Shade(Flame, 0.6f); } c.Blob(-13, 26, -16, 0, 0, -40, 16, 0, 13, 26).Shade(Ramp.Of(0xFFB040), 0.7f); c.Blob(-6, 24, -7, 4, 0, -20, 7, 4, 6, 24).Fill(0xFFF4B8); });
        Icon("crows", 0xB04030, c => c.Oval(0, 2, 26, 26).Fill(0xF0903A), c => { foreach (var (x, y, s) in new[] { (-20f, -20f, 0.8f), (22f, -8f, 0.9f), (-4f, 24f, 1f) }) { c.Poly(x - 3 * s, y, x - 14 * s, y - 14 * s, x - 27 * s, y - 12 * s, x - 14 * s, y + 5 * s).Fill(0x2A1830); c.Poly(x + 3 * s, y, x + 12 * s, y - 16 * s, x + 26 * s, y - 14 * s, x + 14 * s, y + 5 * s).Fill(0x2A1830); c.Blob(x - 14 * s, y + 6 * s, x, y - 7 * s, x + 14 * s, y, x + 4 * s, y + 7 * s).Shade(Ramp.Of(0x5A2430), 0.6f); c.Oval(x + 8 * s, y - 1, 2, 2).Fill(0xFFF0A0); } });
        Icon("pillar", 0x8A7A5A, c => { foreach (float y in new[] { 34f, 26f }) c.Stroke(4, 4, -46, y, 46, y).Fill(0xC8A878); }, c => { c.Poly(-18, 34, -16, -30, -6, -44, 12, -44, 18, -28, 20, 34).Shade(Stone, 0.8f); c.Stroke(3, 3, -10, -4, 8, 4).Within().Fill(Stone.Line); c.Stroke(3, 3, 2, -26, 14, -20).Within().Fill(Stone.Line); foreach (var (x, y) in new[] { (-26f, 34f), (28f, 34f), (2f, 38f) }) c.Oval(x, y, 10, 7).Shade(Loam, 0.6f); });
        Icon("weight", 0x7A5638, c => { foreach (float x in new[] { -34f, 0f, 34f }) { c.Stroke(6, 6, x, -46, x, -14).Fill(0xE0B070); c.Poly(x - 11, -18, x + 11, -18, x, -4).Fill(0xE0B070); } }, c => { c.Blob(-44, 40, -38, 14, -8, 2, 26, 6, 44, 22, 46, 40).Shade(Loam, 0.6f); c.Stroke(3, 3, -26, 20, -12, 32, -18, 42).Within().Fill(Loam.Line); c.Stroke(3, 3, 14, 12, 10, 28, 26, 40).Within().Fill(Loam.Line); });
        Icon("needles", 0x6A86A8, null, c => { for (int i = 0; i < 7; i++) { double a = -2.3 + i * 0.26; float u = (float)Math.Cos(a), v = (float)Math.Sin(a); float x = -4 + u * 16, y = 34 + v * 16; c.Stroke(6, 2, x, y, -4 + u * 76, 34 + v * 76).Fill(i % 2 == 0 ? 0xF8FCFF : 0xB8D0E8); } c.Oval(-4, 36, 12, 10).Shade(SkinR, 0.5f); });
        Icon("bell", 0xB08030, c => { c.Stroke(4, 4, Arc(0, 4, 46, 44, 200, 250)).Fill(0xFFE08A); c.Stroke(4, 4, Arc(0, 4, 46, 44, 290, 340)).Fill(0xFFE08A); }, c => { c.Oval(0, -38, 6, 6).Shade(BellGold, 0.6f); c.Blob(-28, 26, -24, -8, -16, -26, 0, -34, 16, -26, 24, -8, 28, 26, 34, 34, -34, 34).Shade(BellGold, 1); c.Stroke(4, 4, -24, 0, 0, 4, 24, 0).Within().Fill(BellGold.Line); c.Oval(0, 38, 7, 6).Shade(BellGold, 0.6f); });
        Icon("tide", 0x2E6EB8, null, c => { c.Blob(-48, 40, -44, 4, -22, -26, 10, -38, 36, -24, 30, -6, 16, -14, 2, -6, 8, 12, 46, 24, 48, 40).Shade(Tidewater, 0.8f); c.Stroke(7, 5, -42, 2, -21, -25, 10, -36, 35, -23, 30, -8).Fill(0xF0FCFF); foreach (var (x, y) in new[] { (38f, 2f), (24f, 6f), (44f, -36f) }) c.Oval(x, y, 4, 4).Fill(0xF0FCFF); });
        Icon("moon", 0x3E5AA0, c => c.Stroke(4, 4, Arc(0, 26, 42, 12, 0, 360, 0, 24)).Fill(0x9CD0F4), c => { c.Oval(0, -8, 28, 28).Shade(Ramp.Of(0xE8F2FF), 0.6f); c.Oval(12, -14, 20, 21).Fill(0x2A3A70); foreach (var (x, y, w) in new[] { (0f, 26f, 26f), (-6f, 34f, 18f), (8f, 40f, 12f) }) c.Stroke(4, 4, x - w, y, x + w, y).Fill(0xDCF0FF); });
    }

    static void SpellSheet(string file, bool icons)
    {
        if (icons) { TeaItems(); SpellIcons(); } else { SpellThings(); InsightPlaces(); TeaThings(); }
        PixelCanvas s = Paper(760, icons ? 640 : 470, 0xFF6E7E62); int x = 4, y = 4, tall = 0;
        foreach (var kv in made) { PixelCanvas c = kv.Value.C; if (x + c.W + 4 > s.W) { x = 4; y += tall + 4; tall = 0; } if (y + c.H > s.H) break; Lay(s, c, x, y); x += c.W + 4; tall = Math.Max(tall, c.H); }
        Png(file, s.Px, s.W, s.H, 2);
    }

    /// <summary>One fight out on the plain with most of the spells down at once. Shows no place and nobody to talk to.</summary>
    static void SpellScene(string seed, string file)
    {
        Everything();
        World w = Loaded(seed).World; w.Place = Place.Plain; PlainMap m = w.PlainLand;
        const int W = 640, H = 360;
        Vec2 mid = new Vec2(0, 0); float best = -1;
        for (float x = 14; x < w.Plain.Width - 14; x += 0.7f) for (float y = 9; y < w.Plain.Height - 9; y += 0.7f)
        {
            var at = new Vec2(x, y); if (w.Plain.Landmarks.Exists(l => Vec2.Distance(m.Ground.Points[l.Id], at) < 14) || Vec2.Distance(w.CampAt, at) < 13 || Vec2.Distance(w.InsightSpot(Place.Plain, InsightDef.Seat), at) < 16 || w.Insight.Places.Exists(p => p.Land == Place.Plain && Vec2.Distance(w.SpotOf(p), at) < 11)) continue;
            float near = 99; foreach (var c in m.Ground.Solid) near = Math.Min(near, Vec2.Distance(c.Position, at) - c.Radius);
            if (near > best) { best = near; mid = at; }
        }
        PixelCanvas s = Paper(W, H); int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y, bool flip = false) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(flip ? p.C.W - p.X : p.X), Y(y) - (int)Math.Round(p.Y), flip); }
        void Ring(Vec2 at, float r, uint ink) { for (int i = 0; i < 900; i++) { double a = i * Math.PI / 450; int x = X(at.X + (float)Math.Cos(a) * r), y = Y(at.Y + (float)Math.Sin(a) * r); if (x > 0 && y > 0 && x < W - 1 && y < H - 1) { s.Put(x, y, Ink.Mix(s.Px[y * W + x], ink, 0.7f)); s.Put(x, y + 1, Ink.Mix(s.Px[(y + 1) * W + x], ink, 0.4f)); } } }
        foreach (PlainTile t in PlainGround.Of(m, w.Plain)) Put(t.Picture, t.At.X, t.At.Y);
        Vec2 me = mid + new Vec2(-1.7f, -0.9f), foe = mid + new Vec2(2.3f, 0.3f), lotus = mid + new Vec2(4.6f, -1.6f), tree = mid + new Vec2(-3.4f, 0.2f), stone = mid + new Vec2(0.7f, 1.5f), moon = mid + new Vec2(-0.3f, -2.8f), wave = mid + new Vec2(-1.6f, 1.8f);
        Ring(lotus, 1.2f, 0xFFFF8A4A); Ring(tree, 2.2f, 0xFF8ADC76); Ring(foe, 1.9f, 0xFFDCB070); Ring(foe, 1.1f, 0xFFDCB070); Put("spell_moon", moon.X, moon.Y); Ring(moon, 0.95f, 0xFF7CC0F8);
        int[] five = { 0x86DC76, 0xFF8548, 0xDCB070, 0xE8F0FF, 0x6CB8FF };
        for (int i = 0; i < 5; i++) { double a = Math.PI / 2 - i * Math.PI * 0.4; int x = X(me.X + (float)Math.Cos(a) * 0.72f), y = Y(me.Y + (float)Math.Sin(a) * 0.34f), r = i == 3 ? 4 : 2; for (int u = -r; u <= r; u++) for (int v = -r; v <= r; v++) if (u * u + v * v <= r * r) s.Put(x + u, y + v, 0xFF000000u | (uint)five[i]); }
        var things = new List<(float y, Action draw)>();
        for (int i = 0; i < m.Props.Count; i++) { int k = i; Vec2 p = m.Ground.Solid[k].Position; if (m.Props[k] == "plain_pond") Put("plain_pond", p.X, p.Y); else things.Add((p.Y, () => Put(m.Props[k], p.X, p.Y, k % 2 == 1))); }
        things.Add((me.Y, () => { PixelCanvas c = Person(Wardrobe.Self(true, true), new Pose { Facing = Facing.Right, Time = 1, Reaching = true, HasBlade = true, BladeAngle = 0.35f, Twist = 0.8f }); Lay(s, made["shadow"].C, X(me.X) - 17, Y(me.Y) - 7); Lay(s, c, X(me.X) - (int)c.OriginX, Y(me.Y) - (int)c.OriginY); }));
        for (int i = 0; i < 3; i++) { double a = i * 2.1 + 0.6; things.Add((me.Y + (float)Math.Sin(a) * 0.9f, () => Put(a > 3 ? "spell_crow" : "spell_crow_1", me.X + (float)Math.Cos(a) * 0.9f, me.Y + (float)Math.Sin(a) * 0.4f + 1, Math.Sin(a) > 0))); }
        things.Add((foe.Y, () => Put("foe_boar", foe.X, foe.Y, true))); things.Add((foe.Y - 0.1f, () => Put("spell_vines", foe.X, foe.Y - 0.05f))); things.Add((lotus.Y, () => Put("spell_lotus", lotus.X, lotus.Y))); things.Add((tree.Y, () => Put("spell_sapling", tree.X, tree.Y))); things.Add((stone.Y, () => Put("spell_pillar", stone.X, stone.Y)));
        for (int i = 0; i < 2; i++) { float y = wave.Y + 0.55f - i * 1.1f; string n = i == 0 ? "spell_wave" : "spell_wave_1"; things.Add((y, () => Put(n, wave.X, y, true))); }
        for (int i = 0; i < 5; i++) { float y = me.Y + 0.75f + (i - 2) * 0.24f, x = me.X + 1.7f - Math.Abs(i - 2) * 0.12f; things.Add((me.Y - 0.01f, () => Put("spell_needle", x, y))); }
        things.Sort((a, b) => b.y.CompareTo(a.y)); foreach (var t in things) t.draw();
        Png(file, s.Px, W, H, 2);
    }
}
