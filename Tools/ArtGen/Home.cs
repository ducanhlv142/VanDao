using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>What people part with, standing in one's own cave, and whoever sets it straight at night.</summary>
static partial class ArtGen
{
    static readonly Ramp Clay = Ramp.Of(0xB0785A), GreenGlaze = Ramp.Of(0x5E8E80), HomeWood = Ramp.Of(0xA67448), Soil = Ramp.Of(0x7A5644), CaneGreen = Ramp.Of(0x86AE5C), Limewood = Ramp.Of(0xD2A878), Petal = Ramp.Of(0xF0A8B8);

    static void HomeArt() { HomeThings(); HomeKeeper(); HomeItems(); }

    static void HomeThings()
    {
        Prop("home_bamboo", -52, -178, 58, 20, c =>
        {
            foreach (var (x, lean, top) in new[] { (-12f, -16f, -150f), (2f, 14f, -170f), (14f, 34f, -126f) })
            {
                c.Stroke(7, 4, x, -22, x + lean * 0.4f, -80, x + lean, top).Shade(CaneGreen, 0.5f, true);
                for (float t = 0.2f; t < 1; t += 0.2f) c.Stroke(2, 2, x + lean * t * t - 5, -22 + (top + 22) * t, x + lean * t * t + 5, -22 + (top + 22) * t).Within().Fill(CaneGreen.Lite);
                for (int i = 0; i < 6; i++) { float t = 0.45f + i * 0.1f, px = x + lean * t * t, py = -22 + (top + 22) * t; int m = i % 2 * 2 - 1; c.Blob(px, py, px + m * 12, py - 5, px + m * 27, py + 7, px + m * 12, py + 4).Shade(i % 3 == 0 ? Leaf.Darker(0.12f) : Leaf, 0.5f, true); }
            }
            c.Poly(-32, -30, 32, -30, 24, 10, -24, 10).Shade(GreenGlaze, 0.7f, true); c.Oval(0, -30, 33, 8).Shade(GreenGlaze.Darker(0.1f), 0.4f, true); c.Oval(0, -30, 26, 5).Fill(Soil.Dark); c.Stroke(2, 2, -26, -12, 0, -8, 26, -12).Within().Fill(GreenGlaze.Lite);
        }, 32);
        Prop("home_books", -52, -148, 52, 18, c =>
        {
            c.Box(-44, -136, 88, 144).Shade(HomeWood.Darker(0.3f), 0.2f, true); c.Box(-38, -128, 76, 128).Fill(0xFF3E2A30);
            int[] inks = { 0x4E6E8E, 0xB05A4A, 0xD8C49A, 0x6E8E5E, 0x8A5A7A, 0xC89A4E }; var r = new Random(41);
            for (int row = 0; row < 3; row++) { float y = -90 + row * 42; for (float x = -36; x < 30;) { float w = 6 + r.Next(6), h = 24 + r.Next(9); if (r.Next(7) == 0) { x += 8; continue; } c.Box(x, y - h, w, h).Shade(Ramp.Of(inks[r.Next(6)]), 0.4f, true); c.Stroke(1.4f, 1.4f, x + 1, y - h + 7, x + w - 1, y - h + 7).Within().Fill(0xFFF0E4C8); x += w + 0.6f; } c.Box(-44, y, 88, 6).Shade(HomeWood, 0.4f, true); }
            c.Box(-50, -142, 100, 9).Shade(HomeWood, 0.6f, true); foreach (int m in new[] { -1, 1 }) c.Box(m * 43 - 4, -134, 8, 146).Shade(HomeWood, 0.4f, true);
        }, 46);
        Prop("home_hearth", -52, -92, 52, 20, c =>
        {
            c.Blob(-44, 8, -46, -26, -36, -46, 0, -52, 36, -46, 46, -26, 44, 8, 0, 14).Shade(Clay, 0.7f, true); c.Blob(-19, 8, -20, -12, 0, -26, 20, -12, 19, 8).Fill(0xFF33201F); c.Blob(-12, 7, -13, -4, -5, -14, 1, -7, 6, -16, 13, -3, 12, 7).Fill(0xFFF08A34); c.Blob(-6, 7, -6, 0, 0, -7, 6, 0, 6, 7).Fill(0xFFFFD87A);
            c.Oval(0, -48, 31, 9).Shade(Clay.Darker(0.25f), 0.3f, true); c.Blob(-27, -66, -29, -52, -17, -42, 17, -42, 29, -52, 27, -66).Shade(Iron.Darker(0.25f), 0.8f, true); c.Oval(0, -67, 28, 7.6f).Shade(HomeWood, 0.7f, true); c.Oval(0, -74, 5, 4).Shade(HomeWood.Darker(0.2f), 0.6f, true);
            for (int i = 0; i < 6; i++) c.Stroke(1.4f, 1.4f, -38 + i * 14, -34 + i % 2 * 6, -34 + i * 14, -30 + i % 2 * 6).Within().Fill(Clay.Dark);
        }, 44, "lit", true, c => Halo(c, 0, -4, 26, 0xFFB04A));
        foreach (bool lit in new[] { true, false }) Prop(lit ? "home_lantern" : "home_lantern_off", -34, -172, 58, 16, c =>
        {
            Ramp paper = lit ? new Ramp(0xFFB84A34, 0xFFE8703C, 0xFFFFA850, 0xFFFFD88A, 0xFFFFF6CE) : Ramp.Of(0xA0605A);
            c.Oval(0, 4, 21, 8).Shade(Rock, 0.5f, true); c.Stroke(6, 5, 0, 2, 0, -158).Shade(HomeWood.Darker(0.15f), 0.4f, true); c.Stroke(5, 5, -2, -158, 24, -160).Shade(HomeWood.Darker(0.15f), 0.4f, true); c.Stroke(2, 2, 20, -158, 20, -146).Fill(0xFF3A2C38);
            c.Blob(9, -144, 31, -144, 38, -122, 31, -98, 9, -98, 2, -122).Shade(paper, 0.4f, true); foreach (float x in new[] { 11f, 20, 29 }) c.Stroke(1.2f, 1.2f, x, -144, 20 + (x - 20) * 1.7f, -121, x, -98).Within().Fill(paper.Dark); c.Box(9, -148, 22, 5).Shade(HomeWood.Darker(0.3f), 0.4f, true); c.Box(9, -98, 22, 5).Shade(HomeWood.Darker(0.3f), 0.4f, true); c.Stroke(3, 1.4f, 20, -93, 20, -78).Fill(0xFFD8503C);
        }, 20, "lit", true, lit ? (Action<PixelCanvas>)(c => Halo(c, 20, -121, 34, 0xFFC060)) : null);
        Prop("home_incense", -34, -104, 36, 18, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Stroke(8, 5, m * 16, -14, m * 21, 9).Shade(Bronze.Darker(0.15f), 0.4f, true); c.Stroke(8, 5, 0, -10, 0, 12).Shade(Bronze, 0.4f, true); c.Box(-25, 7, 10, 5).Shade(Clay, 0.3f, true);
            c.Blob(-27, -44, -31, -24, -18, -8, 18, -8, 31, -24, 27, -44).Shade(Bronze, 0.9f, true); foreach (int m in new[] { -1, 1 }) c.Stroke(4, 4, Arc(m * 30, -42, 7, 9, 0, 360)).Shade(Bronze.Darker(0.1f), 0.5f, true); c.Oval(0, -44, 28, 8).Shade(Bronze.Darker(-0.1f), 0.4f, true); c.Oval(0, -44, 22, 5).Fill(0xFF8E8490);
            foreach (var (x, top) in new[] { (-6f, -84f), (1f, -94f), (8f, -80f) }) { c.Stroke(2, 2, x * 0.6f, -44, x, top).Fill(0xFFB8463A); c.Oval(x, top - 1, 2.2f, 2.2f).Fill(0xFFFFC060); }
        }, 28);
        Prop("home_jar", -38, -84, 38, 18, c =>
        {
            c.Blob(-20, -62, -34, -38, -30, -4, -18, 9, 18, 9, 30, -4, 34, -38, 20, -62).Shade(Clay.Darker(0.18f), 0.9f, true); c.Stroke(4, 4, -32, -40, 0, -33, 32, -40).Within().Fill(Clay.Dark); c.Box(-13, -32, 26, 25).Within().Shade(Ramp.Of(0xC8443A), 0.3f, true); c.Stroke(2, 2, -6, -26, 6, -26).Fill(0xFFF0D8A0); c.Stroke(2, 2, 0, -30, 0, -12).Fill(0xFFF0D8A0); c.Stroke(2, 2, -7, -18, 7, -18).Fill(0xFFF0D8A0);
            c.Oval(0, -62, 23, 7).Shade(HomeWood, 0.6f, true); c.Oval(0, -67, 21, 6).Shade(HomeWood.Darker(-0.1f), 0.5f, true); c.Oval(0, -72, 5, 4).Shade(HomeWood.Darker(0.15f), 0.5f, true);
        }, 32);
        Prop("home_rockery", -56, -112, 56, 22, c =>
        {
            c.Oval(0, 2, 50, 15).Shade(GreenGlaze.Darker(0.15f), 0.5f, true); c.Oval(0, -3, 45, 12).Fill(0xFF5E9AB4); c.Oval(-16, 0, 14, 3).Within().Fill(0xFF9CD0DC);
            c.Blob(-32, -2, -28, -40, -18, -60, -12, -92, 0, -100, 10, -78, 16, -56, 28, -44, 34, -4, 0, 4).Shade(Rock, 0.7f, true); c.Stroke(3, 5, -2, -86, 4, -60, -2, -36, 6, -4).Within().Fill(0xFFB8E0EA); c.Stroke(1.6f, 1.6f, -20, -44, -12, -24).Within().Fill(Rock.Dark); c.Stroke(1.6f, 1.6f, 18, -44, 22, -20).Within().Fill(Rock.Dark);
            Mossy(c, -14, -44, 18, 18, 62); Mossy(c, 22, -22, 15, 14, 63); Mossy(c, 2, -92, 10, 8, 64);
            c.Stroke(3, 2, 12, -70, 20, -84).Shade(Bark, 0.3f); c.Blob(12, -88, 20, -98, 30, -90, 26, -80, 16, -80).Shade(PineDark, 0.6f, true); c.Box(-25, -44, 8, 6).Shade(StageRed, 0.3f, true); c.Poly(-29, -43, -13, -43, -21, -51).Shade(HouseTile, 0.4f, true);
        }, 48);
        Prop("home_chimes", -44, -168, 44, 14, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Stroke(5, 5, m * 28, 8, m * 24, -140).Shade(HomeWood, 0.4f, true); c.Stroke(6, 6, -38, -140, 0, -152, 38, -140).Shade(HomeWood, 0.6f, true);
            for (int i = 0; i < 7; i++) { float x = -21 + i * 7, y = -108 + (i * 37 % 5) * 9; c.Stroke(1.2f, 1.2f, x, -142, x, y).Fill(0xFFD8C8A8); if (i % 3 == 0) c.Oval(x, y + 5, 6, 7).Shade(Brass, 0.9f, true); else if (i % 3 == 1) c.Box(x - 4, y, 8, 17).Shade(Iron.Darker(-0.2f), 0.9f, true); else c.Poly(x - 6, y + 2, x + 5, y, x + 6, y + 12, x - 3, y + 15).Shade(Bronze, 0.8f, true); }
        }, 30);
        Prop("home_swordrack", -56, -84, 56, 18, c =>
        {
            foreach (int m in new[] { -1, 1 }) { c.Stroke(8, 7, m * 34, 6, m * 32, -72).Shade(HomeWood.Darker(0.25f), 0.5f, true); c.Box(m * 34 - 13, 3, 26, 8).Shade(HomeWood.Darker(0.25f), 0.5f, true); for (int i = 0; i < 3; i++) c.Stroke(4, 3, m * 32, -58 + i * 20, m * 32 + 5, -50 + i * 20, m * 32 + 9, -58 + i * 20).Shade(HomeWood, 0.5f, true); }
            c.Box(-36, -12, 72, 7).Shade(HomeWood.Darker(0.1f), 0.5f, true); c.Box(-34, -76, 68, 7).Shade(HomeWood.Darker(0.1f), 0.5f, true);
        }, 46);
        // Laid over the rack at the same place. It stands for whatever blade hangs there.
        Prop("home_rack_blade", -60, -58, 60, 2, c => { c.Stroke(6, 3, -50, -34, 0, -39, 40, -34).Shade(Iron.Darker(-0.35f), 0.9f, true); c.Stroke(8, 8, -50, -34, -34, -36).Shade(Scarlet, 0.5f, true); c.Stroke(4, 4, -34, -43, -33, -28).Shade(Brass, 0.6f, true); });
        Prop("home_cistern", -52, -66, 52, 22, c =>
        {
            c.Blob(-44, -40, -46, -18, -32, 10, 32, 10, 46, -18, 44, -40).Shade(Rock.Darker(-0.05f), 0.8f, true); c.Oval(0, -40, 45, 15).Shade(Rock.Darker(-0.15f), 0.4f, true); c.Oval(0, -39, 38, 11).Fill(0xFF3E7EA0); c.Oval(-10, -42, 18, 4).Within().Fill(0xFF6EB0C8);
            foreach (var (x, y, m) in new[] { (-14f, -35f, 1), (13f, -41f, -1) }) { c.Oval(x, y, 7, 3).Fill(0xFFF08A44); c.Poly(x - m * 6, y, x - m * 12, y - 3, x - m * 12, y + 3).Fill(0xFFF8B878); } c.Oval(24, -36, 7, 3).Shade(Leaf, 0.4f); c.Stroke(2, 2, 34, -30, 28, -16, 33, -4).Within().Fill(Rock.Dark); Mossy(c, -28, 0, 16, 10, 71);
        }, 46);
        Prop("home_lotus", -52, -104, 52, 20, c =>
        {
            c.Poly(-38, -26, 38, -26, 28, 9, -28, 9).Shade(Ramp.Of(0x5E7EA8), 0.8f, true); c.Oval(0, -26, 39, 11).Shade(Ramp.Of(0x7E9CC0), 0.4f, true); c.Oval(0, -25, 33, 8).Fill(0xFF3E7088); c.Stroke(2, 2, -30, -8, 0, -3, 30, -8).Within().Fill(0xFFD8E4F0);
            foreach (var (x, y, w) in new[] { (-24f, -48f, 22f), (22f, -42f, 20f), (0f, -34f, 20f) }) { c.Stroke(3, 3, x * 0.4f, -26, x, y).Shade(Leaf, 0.3f, true); c.Oval(x, y, w, w * 0.42f).Shade(Leaf.Darker(-0.05f), 0.7f, true); c.Stroke(1.2f, 1.2f, x - w * 0.7f, y, x, y - 1, x + w * 0.7f, y).Within().Fill(Leaf.Dark); }
            c.Stroke(3, 3, 3, -30, 8, -74).Shade(Leaf, 0.3f, true); foreach (float a in new[] { -16f, 16, -8, 8, 0 }) c.Blob(8, -70, 8 + a * 0.9f - 5, -84, 8 + a, -97 + Math.Abs(a) * 0.5f, 8 + a * 0.9f + 5, -84).Shade(Petal, 0.8f, true); c.Oval(8, -72, 6, 3).Fill(0xFFF8D878);
        }, 40);
        Prop("home_table", -60, -58, 60, 20, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Stroke(8, 7, m * 42, -26, m * 44, 9).Shade(HomeWood.Darker(0.25f), 0.4f, true); c.Poly(-46, -40, 46, -40, 54, -20, -54, -20).Shade(HomeWood, 0.5f, true); c.Box(-54, -20, 108, 7).Shade(HomeWood.Darker(0.2f), 0.4f, true); Grain(c, HomeWood, 7, -40, 40, -38, -30, 81);
            c.Blob(-12, -36, -14, -46, 0, -53, 14, -46, 12, -36, 0, -32).Shade(GreenGlaze, 0.9f, true); c.Stroke(4, 3, 12, -42, 19, -46, 22, -50).Shade(GreenGlaze, 0.4f, true); c.Oval(0, -53, 3, 3).Shade(GreenGlaze.Darker(0.2f), 0.4f, true); foreach (var (x, y) in new[] { (-32f, -34f), (30f, -34f), (-26f, -25f), (26f, -25f) }) { c.Oval(x, y, 6, 4).Shade(Cloth, 0.6f, true); c.Oval(x, y - 1.4f, 4, 1.8f).Fill(0xFFA8763E); }
        }, 52);
        Prop("home_nest", -62, -30, 62, 28, c =>
        {
            c.Oval(0, 2, 54, 22).Shade(Straw.Darker(0.15f), 0.5f, true); c.Oval(0, -2, 40, 14).Shade(Straw.Darker(0.3f), 0.2f, true); c.Blob(-30, -4, -10, -10, 16, -9, 32, -2, 10, 7, -18, 7).Shade(Ramp.Of(0x7E8EA8), 0.3f, true);
            var r = new Random(91); for (int i = 0; i < 90; i++) { double a = r.NextDouble() * Math.PI * 2; float x = (float)Math.Cos(a) * (44 + r.Next(9)), y = 1 + (float)Math.Sin(a) * (17 + r.Next(5)); c.Stroke(2, 1, x, y, x + r.Next(-12, 13), y + r.Next(-5, 6)).Fill(r.Next(3) == 0 ? Straw.Lite : r.Next(2) == 0 ? Straw.Base : Straw.Dark); }
        }, 0, "lit", true);
        void Bed(string name, Action<PixelCanvas> grows) => Prop(name, -56, -62, 56, 30, c =>
        {
            c.Oval(0, 2, 48, 19).Shade(Soil, 0.4f, true); for (int i = 0; i < 4; i++) c.Stroke(3, 2, -36 + i * 4, -7 + i * 6, 0, -9 + i * 6, 36 - i * 4, -7 + i * 6).Within().Fill(Soil.Dark);
            for (int i = 0; i < 18; i++) { double a = i * Math.PI / 9; c.Oval((float)Math.Cos(a) * 47, 2 + (float)Math.Sin(a) * 18, 7 + i % 3, 5).Shade(i % 4 == 0 ? Rock.Darker(0.15f) : Rock, 0.7f, true); } grows?.Invoke(c);
        });
        Bed("home_bed", null);
        Bed("home_bed_sprout", c => { foreach (var (x, y) in new[] { (-24f, -2f), (-6f, -7f), (14f, -3f), (28f, 2f), (2f, 7f), (-16f, 8f) }) { c.Stroke(2, 2, x, y, x, y - 9).Fill(Leaf.Base); foreach (int m in new[] { -1, 1 }) c.Blob(x, y - 8, x + m * 5, y - 14, x + m * 9, y - 12, x + m * 4, y - 7).Shade(Leaf.Darker(-0.12f), 0.5f, true); } });
        Bed("home_bed_ripe", c => { foreach (var (x, y) in new[] { (-6f, -7f), (14f, -4f), (-26f, -1f), (30f, 3f), (-14f, 8f), (6f, 9f) }) { for (int k = 0; k < 5; k++) { float a = (k - 2) * 11; c.Blob(x, y, x + a * 0.5f - 3, y - 18, x + a, y - 31 + Math.Abs(a) * 0.6f, x + a * 0.5f + 3, y - 14).Shade(k % 2 == 0 ? Leaf : Leaf.Darker(0.12f), 0.6f, true); } c.Oval(x, y - 32, 4.4f, 4.4f).Shade(Ramp.Of(0xE8C050), 0.8f, true); } });
        Prop("home_corner", -56, -62, 56, 22, c =>
        {
            c.Poly(-46, -34, 44, -36, 50, 8, -50, 10).Shade(Straw.Darker(0.25f), 0.2f, true); for (int i = 0; i < 8; i++) c.Stroke(1.6f, 1.6f, -46 + i * 13, -33, -49 + i * 14, 8).Within().Fill(Straw.Dark);
            c.Box(-38, -46, 34, 38).Shade(CrateWood, 0.4f, true); c.Stroke(3, 3, -38, -28, -4, -28).Within().Fill(CrateWood.Dark); c.Blob(4, -6, 2, -28, 14, -42, 30, -38, 36, -20, 32, -4).Shade(SailDark, 0.6f, true); c.Stroke(3, 3, 12, -36, 28, -34).Fill(Rope.Base); c.Stroke(4, 4, -6, -4, -20, -56).Shade(HomeWood, 0.4f, true);
        }, 0);
        Prop("home_crack", -22, -46, 22, 12, c => { c.Blob(-9, 6, -11, -14, -3, -40, 4, -34, 9, -12, 8, 6).Fill(0xFF1E1828); c.Stroke(2, 2, -11, -12, -4, -38).Fill(Rock.Lite); c.Stroke(2, 2, 10, -10, 5, -32).Fill(Rock.Dark); for (int i = 0; i < 4; i++) c.Stroke(1.6f, 1.6f, -16 + i * 9, 8, -13 + i * 9, 3).Fill(0xFFB8B0C0); }, 0, "lit", false);
        Prop("home_cups", -26, -14, 26, 12, c => { foreach (int m in new[] { -1, 1 }) { c.Blob(m * 11 - 7, -8, m * 11 - 5, 4, m * 11 + 5, 4, m * 11 + 7, -8).Shade(Cloth, 0.6f, true); c.Oval(m * 11, -8, 7, 3).Fill(m == 1 ? 0xFFA8763E : 0xFF8E8078); } for (int i = 0; i < 6; i++) c.Stroke(2, 1, -22 + i * 8, 8 + i % 2 * 2, -18 + i * 8, 6 + i % 2 * 3).Fill(Limewood.Base); }, 0);
    }

    static void HomeKeeper()
    {
        Ramp coat = Ramp.Of(0x6E7E9A), old = Limewood;
        void Head(PixelCanvas c, float x, float y, int look) { c.Oval(x, y, 13, 14).Shade(old, 0.9f, true); c.Stroke(1.2f, 1.2f, x - 8, y - 9, x - 3, y - 11, x + 5, y - 10).Within().Fill(old.Dark); if (look == 0) foreach (int m in new[] { -1, 1 }) c.Oval(x + m * 5, y + 2, 1.9f, 2.4f).Fill(0xFF2A2030); else if (look == 1) c.Oval(x + 7, y + 2, 1.9f, 2.4f).Fill(0xFF2A2030); c.Poly(x - 6, y - 12, x, y - 21, x + 6, y - 12).Shade(old.Darker(0.25f), 0.4f, true); }
        Prop("home_puppet", -28, -88, 28, 10, c =>
        {
            foreach (int m in new[] { -1, 1 }) { c.Stroke(6, 5, m * 7, -20, m * 8, 4).Shade(old.Darker(0.15f), 0.4f, true); c.Oval(m * 9, 5, 6, 3.4f).Shade(old.Darker(0.3f), 0.4f, true); c.Stroke(5, 4, m * 14, -46, m * 19, -32, m * 16, -20).Shade(old, 0.4f, true); c.Oval(m * 16, -19, 3.4f, 3.4f).Shade(old.Darker(-0.1f), 0.4f, true); }
            c.Poly(-13, -50, 13, -50, 18, -14, -18, -14).Shade(coat, 0.5f, true); c.Stroke(2, 2, 0, -48, 1, -16).Within().Fill(coat.Dark); c.Box(-16, -30, 32, 5).Within().Shade(Straw, 0.4f, true); Head(c, 0, -60, 0);
        }, 17);
        for (int step = 0; step < 2; step++) { int s = step; Prop("home_puppet_walk_" + step, -28, -88, 28, 10, c =>
        {
            float swing = s == 0 ? 10 : 2; c.Stroke(6, 5, 0, -20, -swing, 4).Shade(old.Darker(0.3f), 0.4f, true); c.Stroke(6, 5, 0, -20, swing, 4).Shade(old.Darker(0.15f), 0.4f, true); foreach (float x in new[] { -swing, swing }) c.Oval(x + 2, 5, 6.4f, 3.2f).Shade(old.Darker(0.3f), 0.4f, true);
            c.Stroke(4, 4, -12, -38, -20, -38).Shade(Brass, 0.6f, true); c.Stroke(3, 3, Arc(-22, s == 0 ? -43 : -38, s == 0 ? 3 : 5, s == 0 ? 5 : 3, 0, 360)).Shade(Brass, 0.6f, true); c.Stroke(3, 3, Arc(-22, s == 0 ? -33 : -38, s == 0 ? 3 : 5, s == 0 ? 5 : 3, 0, 360)).Shade(Brass, 0.6f, true);
            c.Poly(-11, -50, 10, -50, 14, -14, -14, -14).Shade(coat, 0.5f, true); c.Box(-13, -30, 27, 5).Within().Shade(Straw, 0.4f, true); c.Stroke(5, 4, 2, -46, 6, -34, 14 - swing * 0.3f, -26).Shade(old, 0.4f, true); Head(c, 1, -60, 1);
        }, 17); }
        // Listening: head on one side, one hand up. Stopped: a blanket half spread.
        Prop("home_puppet_hark", -28, -88, 30, 10, c =>
        {
            foreach (int m in new[] { -1, 1 }) { c.Stroke(6, 5, m * 7, -20, m * 8, 4).Shade(old.Darker(0.15f), 0.4f, true); c.Oval(m * 9, 5, 6, 3.4f).Shade(old.Darker(0.3f), 0.4f, true); } c.Stroke(5, 4, -14, -46, -19, -32, -16, -20).Shade(old, 0.4f, true);
            c.Poly(-13, -50, 13, -50, 18, -14, -18, -14).Shade(coat, 0.5f, true); c.Box(-16, -30, 32, 5).Within().Shade(Straw, 0.4f, true); c.Stroke(5, 4, 13, -46, 22, -50, 17, -62).Shade(old, 0.4f, true); c.Set(3, -60, 14); Head(c, 0, 0, 0); c.Reset(); c.Oval(17, -63, 3.4f, 3.4f).Shade(old.Darker(-0.1f), 0.4f, true);
        }, 17);
        Prop("home_puppet_still", -36, -84, 40, 12, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Stroke(6, 5, m * 7, -20, m * 8, 4).Shade(old.Darker(0.25f), 0.4f, true); c.Poly(-13, -48, 13, -48, 18, -14, -18, -14).Shade(coat.Darker(0.15f), 0.4f, true); c.Set(2, -55, 10); Head(c, 0, 0, 2); c.Reset(); foreach (int m in new[] { -1, 1 }) c.Oval(2 + m * 5, -52, 2.4f, 1).Fill(0xFF2A2030);
            c.Blob(-30, -36, -8, -40, 14, -38, 32, -34, 36, 2, 20, 8, -4, 4, -26, 8, -34, -6).Shade(Ramp.Of(0xB4604E), 0.5f, true); for (int i = 0; i < 4; i++) c.Stroke(2, 2, -24 + i * 16, -35, -28 + i * 18, 4).Within().Fill(0xFFE0B07A); foreach (int m in new[] { -1, 1 }) c.Oval(m * 17, -37, 3.6f, 3.6f).Shade(old, 0.4f, true);
        }, 24);
    }

    static void HomeItems()
    {
        Item("charm_windkey", c => { c.Set(0, 0, 40); c.Stroke(9, 9, 0, 40, 0, -8).Shade(Brass, 0.9f); c.Box(-9, 26, 18, 6).Shade(Brass.Darker(0.15f), 0.6f); foreach (int m in new[] { -1, 1 }) c.Stroke(8, 8, Arc(m * 17, -22, 14, 13, 0, 360, 0, 20)).Shade(Brass, 0.9f); c.Oval(0, -14, 7, 7).Shade(Brass.Darker(-0.15f), 0.7f); c.Reset(); c.Stroke(3, 3, 24, -36, 38, -44, 44, -28).Fill(0xFFC8503C); });
        Item("ring_cogring", c => { for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5; float x = (float)Math.Cos(a), y = (float)Math.Sin(a); c.Stroke(11, 9, x * 30, 4 + y * 30, x * 42, 4 + y * 42).Shade(Limewood.Darker(0.1f), 0.6f); } Hoop(c, Limewood, 14, 0, 4, 30, 30); c.Stroke(2, 2, Arc(0, 4, 24, 24, 0, 360, 0, 24)).Fill(Limewood.Dark); });
    }

    /// <summary>things: everything on one sheet. keeper: whoever is about at night. room: a cave lived in, a file.</summary>
    static void HomeScene(string what, string file)
    {
        Everything();
        if (what != "room")
        {
            PixelCanvas t = Paper(700, 360, 0xFF8A8496); int x = 8, y = 8, row = 0; foreach (var kv in made) { if (!(kv.Key.StartsWith("home_") || kv.Key == "item_charm_windkey" || kv.Key == "item_ring_cogring") || kv.Key.Contains("puppet") != (what == "keeper")) continue; if (x + kv.Value.C.W > 552) { x = 8; y += row + 8; row = 0; } Lay(t, kv.Value.C, x, y); x += kv.Value.C.W + 10; row = Math.Max(row, kv.Value.C.H); } Png(file, t.Px, t.W, t.H, 3); return;
        }
        const int W = 800, H = 440; PixelCanvas s = Paper(W, H, 0xFF2A2436); Art g = made["ground_cave"]; int Sx(float px) => 22 + (int)(px * Ppu); int Sy(float py) => 410 - (int)(py * Ppu);
        Lay(s, g.C, Sx(0) - (int)g.X, Sy(0) - (int)g.Y);
        var draw = new List<(float y, Action act)>(); void Put(string n, float px, float py, float behind = 0) => draw.Add((py + behind, () => { Art p = made[n]; Lay(s, p.C, Sx(px) - (int)p.X, Sy(py) - (int)p.Y); }));
        void Body(Look l, float px, float py, Pose p) => draw.Add((py, () => { PixelCanvas b = Person(l, p); Lay(s, b, Sx(px) - b.W / 2, Sy(py) - b.H + 12); }));
        void Link(float x0, float y0, float x1, float y1, uint ink) { for (int i = 0; i < 90; i++) { if (i % 9 > 5) continue; int px = Sx(x0 + (x1 - x0) * i / 90), py = Sy(y0 + (y1 - y0) * i / 90); s.Put(px, py, ink); s.Put(px + 1, py, ink); s.Put(px, py + 1, ink); } }
        Link(6.2f, 5.6f, 8, 6.4f, 0xFF9CE0A8); Link(8, 6.4f, 9.9f, 5.7f, 0xFF9CE0A8); Link(9.9f, 5.7f, 9.3f, 4, 0xFF9CE0A8); Link(9.3f, 4, 7, 3.9f, 0xFF9CE0A8); Link(7, 3.9f, 6.2f, 5.6f, 0xFF9CE0A8);
        Put("home_bamboo", 6.2f, 5.6f); Put("home_hearth", 8, 6.4f); Put("home_rockery", 9.9f, 5.7f); Put("home_swordrack", 9.3f, 4); Put("home_rack_blade", 9.3f, 4, -0.01f); Put("home_cistern", 7, 3.9f);
        Put("home_books", 3.2f, 6.9f); Put("home_lantern", 5, 7.1f); Put("home_jar", 11.6f, 6.6f); Put("home_incense", 13, 7); Put("home_chimes", 14.6f, 6.2f); Put("home_lotus", 4.4f, 3.4f); Put("home_table", 13.2f, 3.9f); Put("home_nest", 3.2f, 1.8f, 1); Put("home_bed_ripe", 5.8f, 1.7f, 1); Put("home_bed_sprout", 7.9f, 1.5f, 1); Put("home_bed", 10, 1.6f, 1); Put("home_corner", 15.8f, 5, 1);
        Body(Wardrobe.Self("sex.female", "face.gentle", "skin_tone.fair", "hair.half_up", "build.even", "outer.wide_sleeve"), 12, 3.2f, new Pose { Facing = Facing.Right, Time = 1 }); 
        draw.Sort((a, b) => b.y.CompareTo(a.y)); foreach (var d in draw) d.act(); Png(file, s.Px, s.W, s.H, 2);
    }
}
