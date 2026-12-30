using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>Where the ground listens, what six lands do when they are let go, and who comes for what is owed.</summary>
static partial class ArtGen
{
    static void TerrainArt() { TerrainProps(); TerrainCreditors(); TerrainItems(); }

    static void TerrainProps()
    {
        Ramp soil = Ramp.Of(0x9A7456), grass = Ramp.Of(0x6E9A56), stone = Ramp.Of(0xA8A2B0), wicker = Ramp.Of(0xB08A54), wood = Ramp.Of(0x8A6448), thatch = Ramp.Of(0xC8A462);
        // Two bare feet inside a ring, so nobody has to be told what goes there.
        void Step(string name, uint ring, uint sole, int glow) => Prop(name, -50, -40, 50, 40, c =>
        {
            c.Stroke(3.4f, 3.4f, Arc(0, 0, 44, 33, 0, 360, 0, 30)).Fill(ring); for (int i = 0; i < 4; i++) c.Stroke(5, 5, Arc(0, 0, 44, 33, 38 + i * 90, 52 + i * 90)).Fill(sole);
            foreach (int m in new[] { -1, 1 }) { c.Oval(m * 11, 3, 6.6f, 13).Fill(sole); c.Oval(m * 11 - m * 1.4f, -9, 7.6f, 7).Fill(sole); for (int i = 0; i < 4; i++) c.Oval(m * (6 + i * 3.6f), -19 + i * 1.6f, 1.9f, 2.1f).Fill(sole); }
        }, 0, "unlit", false, glow == 0 ? null : (Action<PixelCanvas>)(c => Halo(c, 0, 0, 40, glow)));
        Step("land_step", 0x90A8B8A0, 0x80C8D0B0, 0); Step("land_step_next", 0xFFFFE8A0, 0xFFFFF8DC, 0xF0B850); Step("land_step_done", 0xC070C8A8, 0xA058A890, 0);
        Prop("land_lie", -92, -62, 92, 62, c =>
        {
            var r = new Random(19);
            for (int i = 0; i < 74; i++) { double a = r.NextDouble() * Math.PI * 2, far = 0.62 + r.NextDouble() * 0.34; float x = (float)(Math.Cos(a) * far * 86), y = (float)(Math.Sin(a) * far * 56); c.Stroke(2.2f, 1, x, y, x - (float)Math.Sin(a) * 11, y + (float)Math.Cos(a) * 7).Fill(i % 3 == 0 ? 0xFFA8C878u : i % 3 == 1 ? 0xFF7EA05A : 0xFF5E8048); }
            c.Oval(0, 0, 40, 26).Fill((px, py, old) => Noise(px / 5f, py / 4f, 6) > 0.42f ? 0xC08A6A50u : 0xA0A88A66u); c.Stroke(2, 2, Arc(0, 0, 40, 26, 0, 360, 0, 26)).Fill(0xC0E8D8A8);
            foreach (int m in new[] { -1, 1 }) { c.Oval(m * 9, 3, 5, 9).Fill(0xD05E4636); c.Oval(m * 9, -7, 5.4f, 5).Fill(0xD05E4636); }
        }, 0);
        Prop("land_bell", -30, -56, 30, 14, c =>
        {
            c.Blob(-24, 4, -18, -14, -14, -34, 0, -42, 14, -34, 18, -14, 24, 4, 0, 9).Shade(Brass, 1, true, 0.3f, 0.6f, true); c.Stroke(3, 3, -19, -6, 0, -2, 19, -6).Within().Fill(Brass.Dark); c.Stroke(4, 4, Arc(0, -44, 7, 7, 180, 360)).Shade(Brass, 0.4f, true); c.Oval(0, 8, 5, 4).Shade(Iron, 0.5f, true);
        }, 0, "unlit", true, c => Halo(c, 0, -18, 34, 0xF0C060));
        Prop("land_rock", -40, -66, 40, 12, c =>
        {
            c.Poly(-34, -4, -36, -30, -20, -54, 6, -60, 30, -44, 36, -16, 26, 6, -16, 8).Shade(stone, 0.5f, true, 0.3f, 0.6f); c.Stroke(2, 2, -20, -54, -8, -30, -22, -6).Within().Fill(stone.Dark); c.Stroke(2, 2, -8, -30, 16, -24, 26, 0).Within().Fill(stone.Dark); Mossy(c, -8, -50, 20, 8, 5);
        }, 0);
        Prop("land_grass", -40, -76, 40, 12, c =>
        {
            var r = new Random(8); for (int i = 0; i < 26; i++) { float x = -36 + i * 2.8f, h = 26 + r.Next(38); Ramp g = i % 3 == 0 ? grass.Darker(0.25f) : grass; c.Stroke(5, 1.4f, x, 6 + i % 3 * 2, x + 6, -h * 0.55f, x + 19 + r.Next(8), -h).Shade(g, 0.4f); }
            for (int i = 0; i < 7; i++) c.Dot(-20 + i * 9, -44 - r.Next(26), 0xFFE8F0B8);
        }, 0);
        Prop("land_wave", -50, -80, 50, 16, c =>
        {
            Ramp w = Ramp.Of(0x3E8AA8); c.Blob(-46, 10, -40, -26, -16, -62, 18, -72, 40, -58, 22, -56, 12, -40, 22, -12, 46, 10).Shade(w, 0.6f, true); c.Stroke(5, 3, -36, -24, -14, -56, 16, -66, 38, -56).Within().Fill(0xFFE8F8F8); c.Stroke(3, 2, -22, 4, -10, -28, 6, -44).Within().Fill(w.Lite);
            foreach (var (x, y) in new[] { (30f, -66f), (42f, -50f), (24f, -46f), (4f, -76f), (-20f, -68f) }) c.Oval(x, y, 3, 3).Fill(0xFFF4FFFF);
        }, 0);
        Prop("land_hill", -150, -190, 150, 34, c =>
        {
            Ramp rock = Ramp.Of(0x7E7890); c.Poly(-140, 14, -122, -46, -92, -88, -62, -130, -26, -168, 8, -180, 40, -150, 74, -118, 102, -66, 136, -18, 142, 16, 90, 28, -84, 28).Shade(rock, 0.6f, true, 0.26f, 0.58f);
            foreach (var p in new[] { new[] { -26f, -168, -40, -110, -76, -60, -84, 10 }, new[] { 8f, -180, 14, -120, -6, -64, 10, 18 }, new[] { 40f, -150, 56, -92, 48, -30, 70, 16 } }) c.Stroke(4, 3, p).Within().Fill(rock.Dark);
            for (int i = 0; i < 9; i++) Mossy(c, -80 + i * 22, -110 - (i < 5 ? i : 8 - i) * 13, 24, 14, 11 + i); foreach (var (x, y) in new[] { (-50f, -128f), (18f, -168f), (62f, -122f) }) { c.Stroke(4, 3, x, y, x + 1, y - 14).Fill(0xFF5A4434); c.Blob(x - 13, y - 9, x - 7, y - 24, x + 5, y - 27, x + 14, y - 13).Shade(Ramp.Of(0x4E7E4E), 0.6f, true); }
        }, 0);
        Prop("land_bolt", -40, -330, 40, 16, c =>
        {
            c.Stroke(17, 12, -14, -326, 12, -250, -16, -190, 14, -120, -8, -60, 0, 4).Fill(0x906EA8F0); c.Stroke(9, 7, -14, -326, 12, -250, -16, -190, 14, -120, -8, -60, 0, 4).Fill(0xFFB8E0FF); c.Stroke(4, 3, -14, -326, 12, -250, -16, -190, 14, -120, -8, -60, 0, 4).Fill(0xFFFFFFFF);
            c.Stroke(4, 2, 12, -250, 34, -216).Fill(0xFFB8E0FF); c.Stroke(4, 2, 14, -120, 36, -92, 30, -70).Fill(0xFFB8E0FF); c.Oval(0, 4, 30, 9).Fill(0xC0D8F0FF);
        }, 0, "unlit", false, c => Halo(c, 0, 0, 34, 0x90C0FF));
        Prop("land_night", -168, -168, 168, 168, c => { for (int i = 0; i < 7; i++) { uint a = (uint)(26 + i * 20); c.Oval(0, 0, 164 - i * 14, 164 - i * 14).Fill((px, py, old) => a + (uint)(Noise(px / 9f, py / 9f, 31) * 26) << 24 | 0x100A22u); } var r = new Random(3); for (int i = 0; i < 22; i++) { double t = r.NextDouble() * 6.28, f = r.NextDouble() * 130; c.Dot((float)(Math.Cos(t) * f), (float)(Math.Sin(t) * f), i % 3 == 0 ? 0xFFB8C8F8 : 0xFF6E78B0); } }, 0, "unlit", false);
        // The hill that was never there. The grass goes round it and leaves a way that ends at nothing.
        Prop("land_mound", -190, -150, 190, 44, c =>
        {
            Ramp hill = Ramp.Of(0x6E9450); c.Blob(-180, 24, -150, -34, -96, -92, -30, -128, 34, -130, 98, -96, 150, -38, 182, 24, 60, 38, -70, 38).Shade(hill, 0.8f, true, 0.3f, 0.6f, true); var r = new Random(12);
            for (int k = 0; k < 5; k++) c.Stroke(2, 2, Arc(0, 26, 168 - k * 34, 140 - k * 28, 196, 344, 0, 26)).Within().Fill(k % 2 == 0 ? hill.Lite : hill.Dark);
            for (int i = 0; i < 60; i++) { float x = r.Next(-150, 150), y = 22 - (float)(r.NextDouble() * Math.Sqrt(Math.Max(0, 1 - x * x / 28000f)) * 138); c.Stroke(2, 1, x, y, x + 4, y - 9).Within().Fill(i % 2 == 0 ? 0xFFA4C878 : 0xFF547A40); }
            c.Poly(-15, 40, 15, 40, 9, -6, -8, -6).Within().Fill(0xFFB49A70); c.Poly(-10, -4, 10, -4, 6, -14, -6, -14).Within().Fill(0xFF4E6E3C); foreach (var (x, y) in new[] { (-70f, -70f), (58f, -84f), (104f, -30f) }) { c.Dot(x, y, 0xFFF4F0C8); c.Dot(x + 3, y + 3, 0xFFF4D890); }
        }, 0);
        Prop("land_hamlet", -230, -190, 230, 50, c =>
        {
            var r = new Random(5);
            void House(float x, float y, float s, bool lit) { c.Box(x - 34 * s, y - 40 * s, 68 * s, 40 * s).Shade(Ramp.Of(0xB89A74), 0.2f, true); c.Box(x - 9 * s, y - 28 * s, 18 * s, 28 * s).Fill(lit ? 0xFFFFC870 : 0xFF4A3644); if (lit) c.Box(x + 16 * s, y - 28 * s, 11 * s, 10 * s).Fill(0xFFFFD890); c.Poly(x - 46 * s, y - 34 * s, x - 26 * s, y - 72 * s, x + 26 * s, y - 72 * s, x + 46 * s, y - 34 * s, x + 30 * s, y - 38 * s, x - 30 * s, y - 38 * s).Shade(thatch, 0.4f, true); for (int i = 0; i < 6; i++) c.Stroke(1.4f, 1.4f, x + (-24 + i * 9) * s, y - 68 * s, x + (-34 + i * 13) * s, y - 40 * s).Within().Fill(thatch.Dark); }
            House(-150, -56, 0.9f, false); House(-40, -84, 0.85f, true); House(82, -78, 0.9f, false); House(168, -34, 1, true); House(-96, 6, 1.1f, true);
            c.Stroke(7, 5, -4, -70, 2, -120, 14, -170).Shade(Ramp.Of(0xB8B0A0), 0.4f, true); for (int i = 0; i < 7; i++) { double a = Math.PI * (1.05 + i * 0.15); c.Stroke(6, 2, 14, -170, 14 + (float)Math.Cos(a) * 26, -170 + (float)Math.Sin(a) * 18, 14 + (float)Math.Cos(a) * 44, -160 + (float)Math.Sin(a) * 6).Shade(grass, 0.4f); }
            foreach (int m in new[] { -1, 1 }) c.Stroke(8, 7, 34 + m * 34, 34, 34 + m * 34, -44).Shade(wood, 0.4f, true); c.Blob(-10, -40, 10, -62, 34, -68, 58, -62, 78, -40, 34, -48).Shade(Ramp.Of(0x4E8A4A), 0.6f, true); for (int i = 0; i < 16; i++) c.Oval(-2 + r.Next(74), -58 + r.Next(18), 5, 4).Fill(i % 2 == 0 ? 0xFF74B45E : 0xFF3E7440);
            for (int i = 0; i < 9; i++) c.Stroke(3, 3, -214 + i * 26, 38, -214 + i * 26, 12).Shade(wood, 0.2f, true); c.Stroke(3, 3, -218, 20, -4, 22).Fill(wood.Dark); foreach (float x in new[] { -48f, 170f }) for (int i = 0; i < 4; i++) c.Oval(x + i * 5, -150 - i * 11 + (x > 0 ? 44 : 0), 7 + i * 2, 5 + i).Fill(0x70F0EEF4);
        }, 0);
        Prop("land_stone", -66, -150, 66, 18, c =>
        {
            c.Box(-52, -4, 104, 14).Shade(stone.Darker(0.2f), 0.3f, true); c.Poly(-46, -2, -48, -118, -30, -140, 28, -142, 46, -122, 48, -2).Shade(stone, 0.4f, true); c.Stroke(2, 2, -34, -112, -10, -98, 6, -104, 32, -92).Within().Fill(0xFF6A6478); c.Stroke(2, 2, -30, -40, -6, -52, 10, -36, 34, -44).Within().Fill(0xFF6A6478); c.Stroke(2, 2, 6, -104, 2, -74, 10, -36).Within().Fill(0xFF6A6478);
            foreach (var (x, y) in new[] { (-26f, -96f), (24f, -108f), (-20f, -28f), (28f, -62f) }) c.Box(x - 3, y - 3, 7, 6).Fill(0xFF524C62); c.Oval(-6, -76, 5, 4).Fill(0xFFB8403C); c.Stroke(1.6f, 1.6f, 4, -80, 20, -78).Fill(0xFF35303E); c.Stroke(1.6f, 1.6f, 4, -74, 16, -72).Fill(0xFF35303E); Mossy(c, -36, -8, 18, 12, 21);
        }, 60);
        Prop("land_hollow", -190, -96, 190, 72, c =>
        {
            Ramp bare = Ramp.Of(0x8A7A78); c.Blob(-182, 0, -130, -66, 0, -88, 132, -66, 182, 0, 128, 52, 0, 66, -130, 52).Shade(bare, 0.4f, true); c.Blob(-150, -2, -104, -46, 0, -60, 106, -46, 150, -2, 104, 36, 0, 46, -104, 36).Fill((px, py, old) => Noise(px / 8f, py / 6f, 44) > 0.5f ? 0xFF5E5058 : 0xFF544650); c.Stroke(4, 3, Arc(0, -6, 150, 50, 186, 354, 0, 28)).Fill(0xFF423642);
            c.Blob(-52, 22, -40, -4, -10, -20, 22, -16, 48, 4, 56, 24, 0, 32).Shade(soil, 0.7f, true); c.Blob(-52, 22, -40, 0, -24, -8, -16, 22).Within().Shade(grass, 0.3f); foreach (var (x, y) in new[] { (72f, 10f), (90f, 20f), (108f, 30f), (128f, 38f), (146f, 50f) }) { c.Oval(x, y, 4, 2.4f).Fill(0xFF3E343C); c.Oval(x + 8, y + 5, 4, 2.4f).Fill(0xFF3E343C); }
        }, 0);
        Prop("land_basket", -40, -92, 44, 14, c =>
        {
            c.Blob(-30, -58, -26, 4, 0, 10, 26, 4, 30, -58).Shade(wicker, 0.7f, true); for (int i = 0; i < 6; i++) c.Stroke(2, 2, -29 + i * 0.6f, -48 + i * 9, 29 - i * 0.6f, -48 + i * 9).Within().Fill(i % 2 == 0 ? wicker.Dark : wicker.Lite); for (int i = 0; i < 5; i++) c.Stroke(1.6f, 1.6f, -20 + i * 10, -56, -16 + i * 8, 6).Within().Fill(wicker.Dark);
            c.Blob(-31, -56, -20, -78, 2, -86, 22, -76, 31, -56, 0, -50).Shade(soil, 0.7f, true); c.Stroke(2, 1, -4, -84, -8, -92).Fill(0xFF7EA05A); c.Stroke(2, 1, 0, -84, 4, -91).Fill(0xFF7EA05A); c.Stroke(4, 4, 24, -52, 40, -30, 28, -2).Shade(Rope, 0.4f, true);
        }, 30);
    }

    static void TerrainCreditors()
    {
        Ramp mud = Ramp.Of(0x8E6244), water = Ramp.Of(0x3E86A0), night = Ramp.Of(0x3A3658), rock = Ramp.Of(0x86809A), cloud = Ramp.Of(0xC8D0E8), pale = Ramp.Of(0xB8B4C8);
        // A termite hill that has got up. The sleeves are where they come out.
        Prop("foe_land_plain", -84, -178, 84, 16, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Blob(m * 8, -30, m * 40, -28, m * 44, 6, m * 10, 8).Shade(mud.Darker(0.2f), 0.5f, true);
            c.Blob(-46, -20, -52, -72, -34, -116, -22, -150, 0, -170, 18, -148, 36, -112, 52, -70, 46, -18, 0, -12).Shade(mud, 0.8f, true, 0.3f, 0.6f);
            foreach (int m in new[] { -1, 1 }) { c.Blob(m * 38, -104, m * 66, -92, m * 76, -50, m * 60, -44, m * 42, -72).Shade(mud, 0.6f, true); c.Oval(m * 68, -46, 12, 8).Fill(0xFF3A2430); for (int i = 0; i < 6; i++) c.Oval(m * (64 + i * 3 % 9), -38 + i * 7, 2.4f, 2).Fill(i % 2 == 0 ? 0xFFF0E0C0 : 0xFFD8B888); }
            var r = new Random(6); for (int i = 0; i < 24; i++) { float x = r.Next(-38, 38), y = r.Next(-140, -24); c.Oval(x, y, 3, 2.4f).Within().Fill(i % 3 == 0 ? 0xFF4A2E30u : mud.Lite); }
            foreach (int m in new[] { -1, 1 }) c.Oval(m * 10, -122, 6, 5).Fill(0xFF2E1A28); foreach (int m in new[] { -1, 1 }) c.Oval(m * 10, -122, 2.6f, 2.6f).Fill(0xFFFFC860); c.Blob(-9, -98, -6, -106, 0, -108, 6, -106, 9, -98, 0, -94).Fill(0xFF2E1A28); foreach (int m in new[] { -1, 1 }) c.Stroke(4, 3, m * 17, -134, m * 4, -127).Fill(mud.Dark); for (int i = 0; i < 5; i++) c.Stroke(2, 1, -12 + i * 6, -160 + Math.Abs(i - 2) * 6, -16 + i * 8, -176 + Math.Abs(i - 2) * 7).Fill(0xFF88A85A);
        }, 54);
        Prop("foe_land_coast", -80, -176, 86, 18, c =>
        {
            c.Blob(-62, 10, -40, -14, 0, -22, 46, -12, 64, 10, 0, 16).Shade(water.Darker(0.2f), 0.4f, true); c.Blob(-34, -6, -40, -62, -30, -108, 0, -126, 30, -108, 40, -60, 34, -6, 0, 2).Shade(water, 0.9f, true, 0.3f, 0.6f, true);
            c.Blob(-20, -120, -24, -148, 0, -168, 24, -148, 20, -120, 0, -112).Shade(water, 0.8f, true); c.Stroke(5, 3, -22, -148, 0, -166, 22, -148).Within().Fill(0xFFE8F8F8); foreach (int m in new[] { -1, 1 }) { c.Poly(m * 3, -138, m * 16, -146, m * 15, -138, m * 5, -134).Fill(0xFF0E2A40); c.Dot(m * 9, -139, 0xFFD8FFF4); }
            foreach (int m in new[] { -1, 1 }) { c.Blob(m * 30, -106, m * 58, -88, m * 70, -52, m * 58, -44, m * 34, -76).Shade(water, 0.7f, true); for (int i = 0; i < 3; i++) c.Oval(m * (60 + i * 4), -38 + i * 12, 3 - i * 0.5f, 5 - i).Fill(water.Lite); }
            foreach (float y in new[] { -86f, -60f, -34f }) c.Stroke(3, 2, -30, y, -8, y + 6, 10, y - 2, 31, y + 4).Within().Fill(water.Lite); c.Stroke(4, 2, -40, 4, 0, 0, 44, 5).Within().Fill(0xFFD8F0F0); c.Oval(6, -70, 6, 4).Within().Fill(0xFFF0A860); c.Poly(0, -70, -6, -75, -6, -65).Within().Fill(0xFFF0A860); // somebody still swims in there
        }, 56);
        Prop("foe_land_town", -70, -184, 74, 14, c =>
        {
            c.Blob(-34, 6, -40, -60, -26, -118, 0, -128, 26, -118, 40, -60, 34, 6, 12, 2, 0, 8, -14, 1).Shade(night, 0.5f, true); c.Stroke(5, 4, -22, -112, 6, -70, -4, 0).Within().Fill(night.Dark); c.Stroke(8, 8, -34, -66, 34, -64).Within().Shade(Ramp.Of(0x9A3E3A), 0.3f);
            c.Blob(-22, -120, -20, -146, 20, -146, 22, -120, 0, -112).Fill(0xFF14101E); c.Poly(-58, -138, 0, -180, 58, -138, 34, -132, -34, -132).Shade(Ramp.Of(0xB89A5A), 0.6f, true); for (int i = 0; i < 7; i++) c.Stroke(1.6f, 1.6f, 0, -178, -48 + i * 16, -136).Within().Fill(0xFF846A3A); foreach (float x in new[] { -8f, 8f }) c.Dot(x, -128, 0xFFE8D060);
            c.Blob(28, -104, 52, -88, 62, -60, 50, -54, 32, -74).Shade(night, 0.4f, true); c.Box(48, -76, 20, 28).Shade(Ramp.Of(0x9A6A40), 0.4f, true); c.Box(52, -66, 12, 5).Fill(0xFF3A2230); c.Blob(-28, -104, -50, -86, -56, -58, -44, -54, -32, -74).Shade(night, 0.4f, true); c.Poly(-66, -62, -36, -66, -34, -40, -64, -36).Shade(Ramp.Of(0xE8DCC0), 0.2f, true); for (int i = 0; i < 3; i++) c.Stroke(1.6f, 1.6f, -60, -56 + i * 6, -40, -58 + i * 6).Fill(0xFF4A4050);
        }, 44);
        Prop("foe_land_mount", -96, -168, 96, 18, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Poly(m * 8, -40, m * 44, -44, m * 50, 4, m * 40, 12, m * 10, 10).Shade(m < 0 ? rock : rock.Darker(0.2f), 0.3f, true);
            c.Poly(-58, -128, -30, -150, 24, -154, 58, -132, 62, -84, 40, -38, -36, -36, -62, -80).Shade(rock, 0.5f, true, 0.28f, 0.6f); c.Poly(-24, -150, 18, -153, 10, -140, -16, -138).Fill(0xFFD8D0DC); c.Stroke(2, 2, -20, -146, 14, -148).Within().Fill(0xFFA89EB4); // cut clean where a head was
            foreach (int m in new[] { -1, 1 }) { c.Blob(m * 50, -136, m * 88, -122, m * 90, -84, m * 58, -86).Shade(m < 0 ? rock : rock.Darker(0.2f), 0.5f, true); c.Poly(m * 62, -88, m * 86, -86, m * 92, -34, m * 80, -14, m * 60, -20).Shade(m < 0 ? rock : rock.Darker(0.2f), 0.4f, true); }
            c.Oval(0, -98, 15, 10).Fill(0xFF241E34); c.Oval(0, -98, 9, 8).Fill(0xFFF0B050); c.Oval(1, -98, 3.4f, 6).Fill(0xFF2A1828); c.Stroke(3, 3, -24, -66, -4, -58, 20, -64).Within().Fill(rock.Dark); Mossy(c, -40, -134, 24, 14, 14); Mossy(c, 70, -120, 18, 12, 15); Mossy(c, 26, -46, 22, 10, 16); c.Stroke(3, 2, 44, -150, 50, -166).Fill(0xFF5A4434); c.Oval(52, -166, 8, 5).Fill(0xFF6E9A56);
        }, 66);
        Prop("foe_land_sky", -104, -172, 104, 12, c => // torn off the flock, and standing up on what was torn
        {
            Ramp low = cloud.Darker(0.22f); c.Blob(-30, -40, -40, -16, -22, -8, -34, 4, 4, -2, 0, 6, 26, -8, 20, -22, 34, -42).Shade(low, 0.4f, true);
            c.Blob(-52, -92, -92, -96, -100, -66, -84, -48, -92, -34, -70, -38, -62, -54, -40, -62).Shade(low, 0.5f, true); foreach (var (x, y) in new[] { (-92f, -30f), (-82f, -26f), (-73f, -30f) }) c.Stroke(5, 2, x + 3, y - 10, x, y + 8).Shade(low, 0.3f, true); // it has an arm where a cloud has none
            foreach (var (x, y, w, h) in new[] { (-26f, -64f, 36f, 30f), (24f, -60f, 38f, 30f), (-34f, -98f, 32f, 28f), (30f, -96f, 34f, 30f), (0f, -122f, 34f, 30f), (22f, -140f, 20f, 18f) }) c.Oval(x, y, w, h).Shade(cloud, 0.6f, true);
            c.Blob(-52, -60, -56, -92, -28, -116, 0, -140, 32, -128, 56, -92, 50, -56, 0, -40).Shade(cloud, 0.7f, false, 0.3f, 0.6f); foreach (var (x, y, r) in new[] { (-30f, -76f, 15f), (26f, -72f, 17f), (-2f, -58f, 13f) }) c.Stroke(3, 2, Arc(x, y, r, r * 0.8f, 20, 200)).Within().Fill(cloud.Dark);
            c.Poly(-20, -112, -2, -104, -4, -99, -18, -103).Fill(0xFF1E2248); c.Poly(30, -114, 12, -104, 14, -99, 28, -104).Fill(0xFF1E2248); c.Dot(-9, -104, 0xFFFFF0A0); c.Dot(19, -104, 0xFFFFF0A0); c.Stroke(4, 3, 40, -52, 56, -36, 46, -30, 62, -8).Fill(0xFFFFF0A0); c.Stroke(3, 2, -14, -30, -6, -18, -14, -14, -4, 4).Fill(0xFFFFF0A0);
        }, 40, "lit", true, c => Halo(c, 0, -84, 70, 0x9CB8F0));
        Prop("foe_land_nether", -78, -186, 82, 14, c =>
        {
            c.Blob(-36, 8, -34, -56, -24, -116, 0, -126, 24, -116, 34, -56, 38, 8, 14, 0, 0, 7, -12, 1).Shade(pale, 0.5f, true); c.Stroke(4, 3, -8, -116, -14, -60, -8, 0).Within().Fill(pale.Dark); c.Stroke(7, 7, -30, -70, 30, -70).Within().Fill(0xFF55507A);
            c.Oval(0, -136, 18, 20).Shade(Ramp.Of(0xE8E4EE), 0.5f, true); c.Blob(-20, -138, -18, -160, 0, -168, 18, -160, 20, -138, 0, -150).Shade(Ramp.Of(0x34304A), 0.4f, true); foreach (float x in new[] { -7f, 8f }) c.Stroke(2, 2, x - 3, -134, x + 4, -134).Fill(0xFF3A3458);
            c.Blob(20, -110, 44, -112, 58, -128, 52, -136, 34, -124, 16, -118).Shade(pale, 0.4f, true); c.Stroke(4, 4, 14, -148, 76, -142).Shade(Brass, 0.4f, true); c.Stroke(2, 2, 54, -132, 54, -146).Fill(0xFF5A4434);
            foreach (var (x, y) in new[] { (18f, -104f), (74f, -98f) }) { c.Stroke(1.2f, 1.2f, x, y - 42, x - 10, y).Fill(0xFFB8A070); c.Stroke(1.2f, 1.2f, x, y - 42, x + 10, y).Fill(0xFFB8A070); c.Blob(x - 13, y - 2, x - 6, y + 6, x + 6, y + 6, x + 13, y - 2).Shade(Brass, 0.6f, true); } c.Oval(74, -103, 6, 5).Fill(0xFF9CE0E8); c.Dot(73, -105, 0xFFFFFFFF);
        }, 42, "lit", true, c => Halo(c, 74, -103, 18, 0x80D0E0));
    }

    static void TerrainItems()
    {
        Item("charm_secondbowl", c => { Ramp clay = Ramp.Of(0xC88A5E); c.Blob(-44, -8, -30, 30, -12, 40, 12, 40, 30, 30, 44, -8).Shade(clay, 0.8f); c.Oval(0, -10, 44, 14).Shade(clay.Darker(0.3f), 0.2f); c.Blob(-34, -12, -20, -26, 4, -30, 26, -22, 34, -12, 0, -4).Shade(Ramp.Of(0xF6F0E4), 0.6f); c.Stroke(4, 3, -34, 10, 0, 18, 34, 10).Within().Fill(0x3E5E86); c.Stroke(3, 2, -12, -38, -16, -46, -10, -54).Fill(0xE8E8F0); c.Stroke(3, 2, 10, -40, 14, -47, 8, -56).Fill(0xE8E8F0); });
        Item("belt_basketrope", c => { Hoop(c, Rope, 11, 0, 4, 42, 27); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; c.Stroke(3, 2, (float)Math.Cos(a) * 37, 4 + (float)Math.Sin(a) * 23, (float)Math.Cos(a + 0.16) * 47, 4 + (float)Math.Sin(a + 0.16) * 31).Fill(Rope.Dark); } c.Blob(-13, 20, -5, 12, 9, 14, 14, 28, 4, 40, -11, 36).Shade(Rope, 0.6f); c.Stroke(5, 3, 4, 36, 12, 50).Shade(Rope, 0.3f); c.Stroke(5, 3, -4, 36, -10, 52).Shade(Rope, 0.3f); c.Oval(30, -18, 7, 6).Shade(Ramp.Of(0x9A7456), 0.4f); });
        Item("feet_onesided", c => { Ramp straw = Ramp.Of(0xC8A462); foreach (int m in new[] { -1, 1 }) { c.Set(m * 20, 0, m * 6); c.Blob(-13, 40, -15, 10, -12, -44, 11, -44, 14, 10, 13, 40, 0, 46).Shade(straw, 0.5f); for (int i = 0; i < 8; i++) c.Stroke(1.8f, 1.8f, -12, -36 + i * 10, 12, -34 + i * 10).Within().Fill(straw.Dark); c.Blob(5, 44, 6, 6, 15, 0, 15, 40).Within().Fill(0xFF7A5C3C); c.Stroke(4, 4, -11, -6, 0, -24, 11, -6).Shade(Ramp.Of(0x9A3E3A), 0.4f); c.Reset(); } });
    }

    /// <summary>things: everything that was drawn. steps: how the six patterns look. fight: six lands let go.</summary>
    static void TerrainScene(string what, string file)
    {
        Everything();
        if (what == "things") { PixelCanvas t = Paper(900, 560, 0xFF6E8A62); int x = 8, y = 8, row = 0; foreach (var kv in made) { if (!kv.Key.StartsWith("land_") && !kv.Key.StartsWith("foe_land") && Array.IndexOf(new[] { "item_charm_secondbowl", "item_belt_basketrope", "item_feet_onesided" }, kv.Key) < 0) continue; if (x + kv.Value.C.W > 890) { x = 8; y += row + 8; row = 0; } Lay(t, kv.Value.C, x, y); x += kv.Value.C.W + 10; row = Math.Max(row, kv.Value.C.H); } Png(file, t.Px, t.W, t.H, 2); return; }
        const int W = 330, H = 230, Gap = 6; PixelCanvas s = Paper(W * 3 + Gap * 4, H * 2 + Gap * 3, 0xFF1E1A2C);
        uint[][] floors = { new uint[] { 0xFF7E9A66, 0xFF8AA870, 0xFF6E8A5C }, new uint[] { 0xFFC8B48C, 0xFFD4C29C, 0xFFB8A27C }, new uint[] { 0xFF8A8290, 0xFF948C9A, 0xFF7E7686 }, new uint[] { 0xFF7E8478, 0xFF8A9082, 0xFF70766C }, new uint[] { 0xFF9AB0A0, 0xFFA8BEAC, 0xFF8AA092 }, new uint[] { 0xFF3E3A56, 0xFF46425E, 0xFF36324C } };
        string[] foes = { "plain", "coast", "town", "mount", "sky", "nether" };
        Look me = Wardrobe.Self("sex.female", "face.gentle", "skin_tone.fair", "hair.half_up", "build.even", "outer.wide_sleeve");
        for (int k = 0; k < 6; k++)
        {
            var pane = new PixelCanvas(W, H); uint[] f = floors[k]; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float n = Noise(x / 34f, y / 22f, 70 + k) + (Noise(x / 7f, y / 5f, 90 + k) - 0.5f) * 0.4f; pane.Put(x, y, n > 0.62f ? f[1] : n < 0.36f ? f[2] : f[0]); }
            void Put(string n, float x, float y) { Art p = made[n]; Lay(pane, p.C, (int)(x - p.X), (int)(y - p.Y)); }
            void Loop(float x, float y, float r, uint ink) { for (int i = 0; i < 900; i++) { double a = i * Math.PI / 450; int px = (int)(x + Math.Cos(a) * r), py = (int)(y + Math.Sin(a) * r); if (px > 0 && py > 0 && px < W - 1 && py < H - 1) { pane.Put(px, py, ink); pane.Put(px + 1, py, ink); } } }
            float mx = 92, my = 140, fx = 226, fy = 136;
            if (what == "steps")
            {
                mx = 165; my = 128; var steps = new[] { (120f, 88f), (188f, 66f), (232f, 118f), (206f, 176f), (118f, 176f) }; for (int i = 0; i < 5; i++) if (k != 5 || i == 2) Put(i < 2 ? "land_step_done" : i == 2 ? "land_step_next" : "land_step", steps[i].Item1, steps[i].Item2);
                Put("land_lie", 165, 130); if (k == 1) { Loop(165, 130, 74, 0xFFD8F4F4); Loop(165, 130, 71, 0xFF8AC8D0); } if (k == 2) Put("land_bell", 165, 48); if (k == 3) { Loop(100, 140, 36, 0xFFF0A050); Put("land_rock", 100, 96); } if (k == 0) for (int i = 0; i < 5; i++) Put("land_grass", 40 + i * 62, 40 + i % 2 * 170);
            }
            else
            {
                if (k == 5) Put("land_night", 120, 130); if (k == 1) { Loop(fx, fy, 88, 0xFFD8F4F4); for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3; Put("land_wave", fx + (float)Math.Cos(a) * 62, fy + (float)Math.Sin(a) * 50); } } if (k == 2) foreach (float r in new[] { 60f, 104f, 150f }) Loop(mx, my, r, 0xFFF0D070);
            }
            void Me() { PixelCanvas c = Person(me, new Pose { Facing = Facing.Right, Time = 2.3f, HasBlade = true, BladeAngle = Puppet.RestAngle(Facing.Right) }); float up = what != "steps" && k == 4 ? 26 : 0; Put("shadow", mx, my); Lay(pane, c, (int)(mx - c.OriginX), (int)(my - up - c.OriginY)); }
            Me();
            if (what != "steps")
            {
                Put("shadow", fx, fy); Put("foe_land_" + foes[k], fx, fy); if (k == 0) for (int i = 0; i < 5; i++) Put("land_grass", 176, 84 + i * 26); if (k == 3) Put("land_hill", 212, 98); if (k == 4) Put("land_bolt", 226, 134);
            }
            Lay(s, pane, Gap + k % 3 * (W + Gap), Gap + k / 3 * (H + Gap));
        }
        Png(file, s.Px, s.W, s.H, 2);
    }
}
