using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The far bank, where it never gets light: ash and silt, a market without a voice, a house with smoke, and the gear found there.</summary>
static partial class ArtGen
{
    static readonly Ramp Ash = Ramp.Of(0x7E7A92), Silt = Ramp.Of(0x54586E), DeadWood = Ramp.Of(0x6A6078), Slate = Ramp.Of(0x5E6884), BoneWhite = Ramp.Of(0xD0CAC8), WetClay = Ramp.Of(0x7A6A66), PaperGlow = new Ramp(0xFF8A5A3E, 0xFFD89048, 0xFFF4C878, 0xFFFFE8AE, 0xFFFFFAE4), ColdGlow = new Ramp(0xFF3E5A7A, 0xFF6A98B4, 0xFFA4D0DC, 0xFFD4F0F0, 0xFFFFFFFF), RedBoat = Ramp.Of(0xA83E3C);

    static void NetherArt() { NetherFloors(); NetherProps(); NetherThings(); NetherItems(); }

    static uint AshInk(int x, int y)
    {
        float t = Wrapped(x, y, 4, 3, 91) * 0.55f + Wrapped(x, y, 12, 10, 97) * 0.27f + Wrapped(x, y, 60, 60, 101) * 0.18f;
        // Water ran here once, and its lines are still in the ground.
        float run = Wrapped(x + (int)(Wrapped(x, y, 3, 3, 103) * 60), y, 3, 26, 107);
        return Pick(Steps(0x3C3E54, 0x4A4C62, 0x5A5A70, 0x6A687E, 0x7C788C), (t - 0.2f) * 1.6f - (run > 0.62f ? 0.16f : 0), x, y);
    }

    static void NetherFloors()
    {
        for (int k = 0; k < NetherGround.Kinds; k++)
        {
            var c = new PixelCanvas(FieldW, FieldH); var r = new Random(5200 + k);
            for (int y = 0; y < FieldH; y++) for (int x = 0; x < FieldW; x++) c.Put(x, y, AshInk(x, y));
            Ramp dry = Ramp.Of(0x8A8AA0), blue = Ramp.Of(0x5E7E94);
            for (int i = 0; i < 26; i++) // cracked where it dried
            {
                float x = r.Next(24, FieldW - 24), y = r.Next(20, FieldH - 20); for (int n = 0; n < 4; n++) { float u = x + r.Next(-14, 15), v = y + r.Next(-7, 8); c.Stroke(1, 1, x, y, u, v).Fill((px, py, old) => Ink.Mix(old, 0xFF26263C, 0.55f)); x = Math.Max(16, Math.Min(FieldW - 16, u)); y = Math.Max(12, Math.Min(FieldH - 12, v)); }
            }
            for (int i = 0; i < 20; i++) Pebble(c, r.Next(14, FieldW - 14), r.Next(14, FieldH - 12), 1 + r.Next(3), i % 3 == 0 ? BoneWhite : Ash);
            for (int i = 0; i < 110; i++) { int x = r.Next(10, FieldW - 10), y = r.Next(16, FieldH - 6); if (Wrapped(x, y, 6, 5, 109) > 0.5f) Tuft(c, x, y, i % 3 == 0 ? blue : dry, 3 + r.Next(4), r); }
            for (int i = 0; i < 16; i++) { int x = r.Next(14, FieldW - 14), y = r.Next(18, FieldH - 12); if (Wrapped(x, y, 5, 4, 113) > 0.52f) Flower(c, x, y, i % 4 == 0 ? 0xFFD8505A : 0xFFE4E4F4); }
            for (int i = 0; i < 9; i++) { int x = r.Next(14, FieldW - 20), y = r.Next(14, FieldH - 10); uint slip = i % 3 == 0 ? 0xFFC8A860 : 0xFFD8D4C8; for (int a = 0; a < 5; a++) for (int b = 0; b < 3; b++) c.Put(x + a + b, y + b, a == 0 || b == 2 ? Ink.Mix(slip, 0xFF3C3E54, 0.4f) : slip); } // paper money, wet through
            Save("nether_floor_" + k, c, 0, FieldH, "ground");
        }
        for (int k = 0; k < NetherGround.Puddles; k++)
        {
            int w = 118 + k * 34, h = 58 + k * 12; var c = new PixelCanvas(w, h); var r = new Random(5230 + k);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float dx = (x - w / 2f) / (w / 2f), dy = (y - h / 2f) / (h / 2f), d = (float)Math.Sqrt(dx * dx + dy * dy) + (Noise(x / 17f, y / 9f, 5231 + k) - 0.5f) * 0.5f;
                if (d > 0.94f) continue;
                if (d > 0.84f) { if ((x + y) % 2 == 0 || d < 0.89f) c.Put(x, y, 0xFF3A3A50); continue; }
                c.Put(x, y, d > 0.77f && dy < 0 ? 0xFF20243C : Pick(Steps(0x1E2A48, 0x263A5A, 0x32506E, 0x4A7084), 0.15f + dy * 0.3f + Noise(x / 20f, y / 4f, 5241) * 0.55f, x, y));
            }
            for (int i = 0; i < 9 + k * 4; i++) { int x = r.Next(w / 5, w * 4 / 5), y = r.Next(h / 4, h * 3 / 4); c.Put(x, y, i % 3 == 0 ? 0xFFF4F0D8 : 0xFF9CC4D8); if (i % 5 == 0) { c.Put(x - 1, y, 0xFF6A90AC); c.Put(x + 1, y, 0xFF6A90AC); } } // stars, and there are none above
            Save("nether_puddle_" + k, c, w / 2, h / 2, "ground");
        }
        {
            const int rx = 150, ry = 84; var c = new PixelCanvas(rx * 2 + 4, ry * 2 + 4); var r = new Random(5260);
            for (int y = 0; y < c.H; y++) for (int x = 0; x < c.W; x++)
            {
                float dx = (x - c.W / 2f) / rx, dy = (y - c.H / 2f) / ry, d = (float)Math.Sqrt(dx * dx + dy * dy) + (Noise(x / 22f, y / 13f, 5261) - 0.5f) * 0.36f; if (d > 0.93f || d > 0.82f && (x + y) % 2 == 0) continue;
                c.Put(x, y, Pick(Steps(0x5E5A68, 0x706A74, 0x827A80, 0x948A8A), 0.15f + (1 - d) * 0.4f + Noise(x / 9f, y / 5f, 5263) * 0.5f, x, y));
            }
            for (int i = 0; i < 40; i++) { int x = r.Next(50, c.W - 50), y = r.Next(34, c.H - 34); for (int a = 0; a < 3; a++) { c.Put(x + a, y, 0xFF55505E); c.Put(x + a + 5, y - 2, 0xFF55505E); } } // many feet, and none of them deep
            Save("nether_yard", c, c.W / 2, c.H / 2, "ground");
        }
        for (int k = 0; k < 3; k++) // white stones, set by hand
        {
            var c = new PixelCanvas(64, 44); var r = new Random(5270 + k); c.Reset();
            foreach (var (x, y, w) in new[] { (18f, 14f, 10f), (43f, 13f, 9f), (31f, 29f, 11f), (10f, 32f, 6f), (54f, 31f, 6f) }) { float a = x + r.Next(-3, 4), b = y + r.Next(-2, 3), s = w + r.Next(-2, 2); c.Oval(a, b + 1.6f, s + 1, s * 0.52f + 1).Fill(0xFF34344A); c.Oval(a, b, s, s * 0.52f).Shade(r.Next(3) == 0 ? Ash : Ramp.Of(0xB0AAB0), 0.5f, false, 0.3f, 0.7f); }
            for (int i = 0; i < 5; i++) Tuft(c, r.Next(5, 59), r.Next(14, 42), Ramp.Of(0x6E7288), 3 + r.Next(3), r);
            Save("nether_path_" + k, c, 32, 22, "ground");
        }
    }

    static void NetherProps()
    {
        void Awning(PixelCanvas c, float half, float y, Ramp a, Ramp b) { for (int i = 0; i < 6; i++) { float x0 = -half + half * 2 * i / 6, x1 = -half + half * 2 * (i + 1) / 6; c.Poly(x0 * 0.86f, y - 26, x1 * 0.86f, y - 26, x1, y, (x0 + x1) / 2, y + 7, x0, y).Shade(i % 2 == 0 ? a : b, 0.2f, true); } }
        void Stall(string name, Ramp a, Ramp b, Action<PixelCanvas> goods) => Prop(name, -96, -176, 96, 26, c =>
        {
            foreach (float x in new[] { -70f, 70f }) c.Stroke(7, 6, x, 14, x * 0.96f, -136).Shade(DeadWood, 0.1f, true);
            c.Box(-74, -34, 148, 10).Shade(OldWood, 0.2f, true); c.Box(-70, -24, 140, 38).Shade(DeadWood, 0.1f, true); for (int i = 0; i < 6; i++) c.Stroke(1.4f, 1.4f, -58 + i * 23, -22, -58 + i * 23, 12).Within().Fill(DeadWood.Line);
            goods(c); Awning(c, 88, -126, a, b);
            c.Stroke(1.4f, 1.4f, 0, -122, 0, -112).Fill(0xFF3A3040); c.Blob(-9, -112, 9, -112, 13, -100, 8, -88, -8, -88, -13, -100).Shade(PaperGlow, 0.3f, true, 0.1f, 0.9f); c.Oval(0, -99, 5, 7).Fill(PaperGlow.Shine);
        }, 0, "lit", true, c => Halo(c, 0, -100, 30, 0xFFC070));
        Stall("nether_stall", Ramp.Of(0x7A5A74), Ramp.Of(0xC8BCB4), c =>
        {
            for (int i = 0; i < 4; i++) { float x = -52 + i * 25; c.Blob(x - 7, -36, x - 9, -48, x, -57, x + 9, -48, x + 7, -36).Shade(i % 2 == 0 ? PaperGlow.Darker(0.25f) : Ramp.Of(0xB0504A), 0.4f, true); } c.Box(48, -50, 16, 14).Shade(Ramp.Of(0xD8CCB0), 0.2f, true);
            for (int i = 0; i < 3; i++) { float x = -44 + i * 40; if (i == 1) continue; c.Stroke(1, 1, x, -122, x, -106).Fill(0xFF3A3040); c.Poly(x - 6, -106, x + 6, -106, x + 8, -90, x - 8, -90).Shade(Ramp.Of(0x9A94A8), 0.3f, true); }
        });
        Stall("nether_stall2", Ramp.Of(0x4E6A7E), Ramp.Of(0xB8C0C4), c =>
        {
            c.Blob(-60, -34, -58, -46, -30, -46, -26, -34).Shade(Ramp.Of(0x8E6A5E), 0.4f, true); c.Oval(-43, -46, 13, 4).Fill(0xFF2A2438); for (int i = 0; i < 5; i++) c.Oval(-8 + i * 9, -39 - i % 2 * 5, 6, 5).Shade(i % 2 == 0 ? BoneWhite : Ramp.Of(0xA87A6A), 0.6f, true);
            for (int i = 0; i < 4; i++) c.Box(42 + i * 6, -58 + i % 2 * 4, 5, 24 - i % 2 * 4).Shade(new[] { Ramp.Of(0x7E6A8E), BoneWhite, Ramp.Of(0x5E7E8E), Ramp.Of(0xB89A6A) }[i], 0.2f, true); c.Poly(-66, -122, -38, -122, -40, -84, -62, -86).Shade(Ramp.Of(0xC4C8D4), 0.2f, true);
        });
        Prop("nether_stove", -62, -150, 62, 24, c =>
        {
            c.Blob(-42, 14, -46, -14, -34, -44, 34, -44, 46, -14, 42, 14, 0, 20).Shade(WetClay, 0.4f, true); c.Blob(-19, 10, -20, -14, 0, -24, 20, -14, 19, 10).Fill(0xFF2A1A28); c.Blob(-13, 9, -10, -6, -3, -2, 2, -16, 7, -3, 12, -8, 13, 9).Fill(0xFFF08A34); c.Blob(-7, 9, -4, 0, 1, -6, 5, 1, 7, 9).Fill(0xFFFFE08A);
            c.Blob(-36, -44, -30, -76, 30, -76, 36, -44, 0, -36).Shade(Iron.Darker(0.2f), 0.5f, true); c.Oval(0, -76, 31, 9).Shade(Iron, 0.4f, true); c.Oval(0, -76, 25, 6).Fill(0xFFD8B088); c.Oval(-6, -77, 9, 2).Fill(0xFFF0D8B0); c.Stroke(4, 3, 12, -78, 28, -108).Shade(Wood, 0.4f, true);
            foreach (var (x, y, r) in new[] { (-12f, -96f, 11f), (4f, -114f, 13f), (-8f, -134f, 9f) }) c.Oval(x, y, r, r * 0.8f).Fill((px, py, old) => old >> 24 != 0 ? old : (px + py) % 2 == 0 ? 0xB0C8C8D8u : 0u); foreach (var (x, y) in new[] { (-52f, 14f), (50f, 16f) }) { c.Oval(x, y - 5, 8, 6).Shade(BoneWhite, 0.4f, true); c.Oval(x, y - 9, 7, 2.6f).Fill(0xFF9A7A60); }
        }, 0, "lit", true, c => Halo(c, 0, 0, 34, 0xFF9A48));
        Prop("nether_paperlamp", -24, -64, 24, 12, c => { c.Poly(-13, 4, -15, -36, 15, -36, 13, 4, 0, 7).Shade(ColdGlow, 0.3f, true, 0.1f, 0.85f); c.Oval(0, -13, 6, 10).Fill(ColdGlow.Shine); foreach (float x in new[] { -14f, 0f, 14f }) c.Stroke(2, 2, x, -37, x * 0.9f, 5).Within().Fill(DeadWood.Base); c.Poly(-17, -36, 0, -48, 17, -36, 0, -32).Shade(DeadWood, 0.3f, true); c.Stroke(1.6f, 1.6f, -6, -20, 5, -24).Within().Fill(0xFF5A7A94); }, 16, "lit", true, c => Halo(c, 0, -14, 24, 0x9AD8F0));
        Prop("nether_well", -76, -146, 76, 32, c =>
        {
            c.Oval(0, 6, 60, 22).Shade(Slate, 0.3f, true); c.Poly(-56, 4, -54, -28, 54, -28, 56, 4, 0, 22).Shade(Slate, 0.3f, true); for (int row = 0; row < 2; row++) for (int i = 0; i < 6; i++) c.Box(-50 + i * 18 + row * 8, -22 + row * 15 + (i < 2 || i > 3 ? 0 : 3), 15, 12).Within().Shade(i % 2 == 0 ? Slate : Ash, 0.4f, true);
            c.Oval(0, -28, 54, 18).Shade(Ash, 0.4f, true); c.Oval(0, -27, 42, 12.5f).Fill(0xFF10142A); c.Oval(0, -23, 32, 7).Fill(0xFF23405E); foreach (var (x, y) in new[] { (-14f, -24f), (3f, -20f), (15f, -25f), (-4f, -26f), (22f, -21f) }) c.Dot(x, y, 0xFFF4F0D8); // five lights at the bottom
            foreach (int m in new[] { -1, 1 }) c.Stroke(8, 7, m * 52, -8, m * 48, -124).Shade(DeadWood, 0.1f, true); c.Stroke(8, 8, -60, -122, 60, -124).Shade(DeadWood, 0.2f, true); c.Stroke(2, 2, 10, -120, 10, -62).Fill(Rope.Dark); c.Poly(2, -62, 19, -62, 17, -44, 4, -44).Shade(OldWood, 0.3f, true); Mossy(c, -36, 6, 22, 9, 3); Mossy(c, 34, -26, 18, 7, 5);
        }, 0);
        Prop("nether_stone", -50, -92, 50, 20, c => { c.Blob(-36, 12, -38, -24, -22, -66, 4, -80, 26, -58, 38, -16, 34, 12, 0, 17).Shade(Slate, 0.5f, true, 0.3f, 0.58f); c.Poly(-22, -66, 4, -80, 14, -62, -8, -50).Within().Fill(Slate.Lite); c.Stroke(2.4f, 1.6f, 12, -56, 4, -26, 14, 10).Within().Fill(Slate.Line); for (int i = 0; i < 3; i++) c.Stroke(1.4f, 1.4f, -18, -34 + i * 11, 2, -37 + i * 11).Within().Fill(0xFFB8C0D4); Mossy(c, -10, 8, 24, 8, 4); }, 34);
        Prop("nether_tree", -98, -254, 98, 22, c => // no leaves, and slips of paper tied where they were
        {
            c.Stroke(24, 9, 2, 8, -8, -50, 8, -104, -2, -160).Shade(DeadWood, 0.2f, true, 0.28f, 0.6f); foreach (float x in new[] { -28f, 24f }) c.Stroke(10, 3, x * 0.3f, 3, x, 13).Shade(DeadWood, 0.1f, true);
            foreach (var b in new[] { new[] { 4f, -96, 38, -128, 52, -172, 78, -190 }, new[] { 0f, -128, -34, -152, -46, -196, -80, -206 }, new[] { -2f, -156, 10, -196, 2, -236 }, new[] { 38f, -128, 66, -132, 84, -118 }, new[] { -34f, -152, -62, -148, -84, -128 }, new[] { 4f, -190, 28, -214, 34, -244 } }) c.Stroke(8, 2.4f, b).Shade(DeadWood, 0.2f, true);
            Grain(c, DeadWood, 15, -9, 10, -140, 0, 9); int n = 0; foreach (var (x, y) in new[] { (52f, -170f), (76f, -126f), (-46f, -192f), (-70f, -140f), (3f, -224f), (30f, -218f), (22f, -114f), (-22f, -144f) }) { uint slip = n++ % 3 == 0 ? 0xFFD85A5A : 0xFFE4E0D4; c.Stroke(1, 1, x, y, x, y + 6).Fill(0xFF6A6078); c.Poly(x - 3, y + 6, x + 4, y + 5, x + 6, y + 23, x - 1, y + 25).Fill(slip); c.Stroke(1, 1, x + 1, y + 10, x + 3, y + 20).Within().Fill(0xFF5A5068); }
        }, 34);
        Prop("nether_reed", -46, -122, 46, 14, c => { var q = new Random(31); for (int i = 0; i < 9; i++) { float x = -30 + i * 7.4f, h = 58 + q.Next(46), lean = q.Next(-14, 15); c.Stroke(4.4f, 2, x, 4 - i % 3 * 3, x + lean * 0.3f, -h / 2, x + lean, -h).Shade(i % 3 == 0 ? Ramp.Of(0xB4BCCC) : Ramp.Of(0x8E98B0), 0.2f); if (i % 2 == 0) c.Stroke(7, 3, x + lean, -h, x + lean * 1.4f, -h - 13).Shade(BoneWhite, 0.4f, true); } }, 26);
        Prop("nether_grave", -58, -70, 58, 20, c => { c.Blob(-46, 12, -44, -8, -20, -30, 14, -32, 40, -12, 46, 12, 0, 18).Shade(Silt, 0.5f, true, 0.3f, 0.6f); for (int i = 0; i < 9; i++) { float x = -36 + i * 9; c.Stroke(2, 1, x, -10 - (4 - Math.Abs(i - 4)) * 4, x + i % 3 * 3 - 3, -24 - (4 - Math.Abs(i - 4)) * 4).Fill(Ramp.Of(0x7E8AA0).Base); } c.Poly(-12, 10, -11, -32, 0, -40, 12, -32, 12, 10).Shade(Ash, 0.3f, true); c.Box(-6, -24, 12, 22).Within().Fill(Ash.Dark); foreach (float x in new[] { 22f, 28f }) c.Stroke(1.4f, 1.4f, x, 10, x + 1, -12).Fill(0xFFB0504A); }, 0); // nothing is cut into it
        Prop("nether_rice", -112, -92, 112, 38, c => // it bears nothing, and somebody weeds it
        {
            c.Blob(-98, 18, -100, -14, -60, -34, 40, -36, 98, -16, 98, 16, 40, 30, -50, 30).Shade(Silt, 0.3f, true); c.Blob(-84, 12, -84, -10, -50, -24, 36, -26, 82, -10, 82, 10, 34, 20, -44, 20).Fill(0xFF26364E); for (int i = 0; i < 9; i++) c.Stroke(1.4f, 1.4f, -70 + i * 16, 12 - i % 3 * 9, -56 + i * 16, 12 - i % 3 * 9).Within().Fill(0xFF5A88A0);
            var q = new Random(44); for (int row = 0; row < 3; row++) for (int i = 0; i < 11; i++) { float x = -72 + i * 14 + row * 3, y = -10 + row * 11, h = 26 + q.Next(16); foreach (int m in new[] { -1, 0, 1 }) c.Stroke(2, 1, x, y, x + m * 4, y - h * 0.6f, x + m * 9 + 2, y - h).Fill(m == 0 ? 0xFFA8B4BC : 0xFF7E909E); c.Stroke(2.4f, 1.4f, x + 2, y - h, x + 9, y - h + 8).Fill(0xFFD0D4D0); }
        }, 0);
        Prop("nether_dike", -128, -104, 128, 42, c => // earth, stakes and sacks, and every night a little of it goes
        {
            c.Blob(-116, 26, -110, -26, -70, -62, 60, -66, 106, -28, 116, 24, 40, 36, -40, 36).Shade(WetClay, 0.4f, true, 0.3f, 0.6f); c.Blob(-70, -58, -20, -68, 60, -64, 84, -46, 10, -50).Within().Fill(WetClay.Lite);
            for (int i = 0; i < 8; i++) { float x = -96 + i * 27; c.Stroke(8, 7, x, 24, x + 2, -34 - i % 3 * 9).Shade(DeadWood, 0.1f, true); c.Poly(x - 4, -33 - i % 3 * 9, x + 2, -43 - i % 3 * 9, x + 7, -33 - i % 3 * 9).Shade(OldWood, 0.4f, true); } c.Stroke(5, 5, -102, -4, 0, -10, 104, -4).Shade(Culm.Darker(0.35f), 0.2f, true); c.Stroke(5, 5, -100, 12, 0, 7, 102, 12).Shade(Culm.Darker(0.35f), 0.2f, true);
            foreach (var (x, y) in new[] { (-60f, 26f), (-32f, 29f), (-46f, 15f), (48f, 27f), (76f, 25f) }) { c.Blob(x - 16, y + 7, x - 16, y - 5, x, y - 9, x + 16, y - 5, x + 16, y + 7).Shade(Ramp.Of(0xA89A80), 0.5f, true); c.Stroke(1.4f, 1.4f, x - 8, y - 5, x - 6, y + 5).Within().Fill(0xFF5A4E44); } c.Stroke(6, 5, 20, -58, 34, -100).Shade(Wood, 0.3f, true); c.Poly(12, -44, 26, -42, 27, -62, 15, -64).Shade(Iron, 0.4f, true);
        }, 0);
        Prop("nether_baskets", -52, -72, 52, 20, c => { foreach (var (x, y) in new[] { (-20f, 6f), (20f, 10f) }) { c.Poly(x - 20, y - 26, x + 20, y - 26, x + 14, y + 4, x - 14, y + 4).Shade(Straw.Darker(0.2f), 0.3f, true); for (int i = 0; i < 4; i++) c.Stroke(1.2f, 1.2f, x - 18, y - 20 + i * 6, x + 18, y - 20 + i * 6).Within().Fill(Straw.Line); c.Oval(x, y - 26, 20, 6.4f).Shade(WetClay, 0.6f, true); } c.Stroke(5, 5, -46, -50, 48, -42).Shade(Wood, 0.3f, true); foreach (var (x, y) in new[] { (-20f, -48f), (20f, -44f) }) { c.Stroke(1.4f, 1.4f, x, y, x - 17, y + 27).Fill(Rope.Base); c.Stroke(1.4f, 1.4f, x, y, x + 17, y + 29).Fill(Rope.Base); } }, 36);
        Prop("nether_house", -164, -262, 164, 60, c => // the only smoke on this side
        {
            Walls(c, -112, 112, -84, 16, Ramp.Of(0xB89E8A), 52); foreach (float x in new[] { -108f, -36f, 36f, 108f }) c.Stroke(10, 10, x, -88, x, 20).Shade(OldWood, 0, true); c.Box(-24, -70, 48, 88).Shade(OldWood, 0.2f, true); c.Stroke(2, 2, 0, -68, 0, 16).Within().Fill(OldWood.Line); foreach (float x in new[] { -14f, 10f }) c.Box(x, -58, 5, 26).Fill(0xFFF0C070);
            c.Box(42, -62, 46, 34).Shade(OldWood, 0.1f, true); c.Box(46, -58, 38, 26).Fill(0xFFFFD890); foreach (float x in new[] { 58f, 71f }) c.Box(x, -58, 2, 26).Fill(OldWood.Dark); c.Blob(49, -32, 50, -44, 55, -47, 60, -43, 60, -32).Fill(0xFF6A4A4A); c.Blob(63, -32, 64, -40, 68, -42, 72, -39, 72, -32).Fill(0xFF6A4A4A); // two heads behind the paper
            c.Poly(-146, -78, -104, -164, 104, -168, 146, -78, 0, -66).Shade(Ramp.Of(0xA89468), 0.3f, true, 0.3f, 0.62f); var q = new Random(77); for (int i = 0; i < 70; i++) { float x = -130 + q.Next(260), y = -150 + q.Next(66); c.Stroke(2, 1, x, y, x + (x < 0 ? -3 : 3), y + 14).Within().Fill(i % 3 == 0 ? Ramp.Of(0xA89468).Lite : Ramp.Of(0xA89468).Dark); } c.Stroke(8, 8, -106, -166, 106, -170).Shade(Straw.Darker(0.2f), 0.4f, true);
            c.Box(-84, -200, 22, 44).Shade(WetClay, 0.2f, true); foreach (var (x, y, r) in new[] { (-72f, -212f, 10f), (-62f, -228f, 13f), (-70f, -246f, 11f) }) c.Oval(x, y, r, r * 0.8f).Fill((px, py, old) => old >> 24 != 0 ? old : (px + py) % 2 == 0 ? 0xC0D8D8E4u : 0x50D8D8E4u);
            for (int i = 0; i < 5; i++) foreach (int m in new[] { 0, 1 }) c.Oval(-92 + i * 13 + m * 5, 27 + i % 2, 2.2f, 3.6f).Shade(Straw, 0.5f, true); c.Stroke(1.4f, 1.4f, -106, -70, -42, -72).Fill(Rope.Base); int k = 0; foreach (float x in new[] { -98f, -84f, -70f, -56f }) c.Poly(x, -70, x + 10, -71, x + 9, -55, x + 1, -54).Shade(new[] { Ramp.Of(0x7E8E5A), Ramp.Of(0x9A5A7E), Ramp.Of(0xD8A84A), Ramp.Of(0x6A9AB0) }[k++], 0.2f, true); Mossy(c, 90, -96, 26, 10, 5);
        }, 0, "lit", true, c => Halo(c, 65, -46, 34, 0xFFC878));
        Prop("nether_woodpile", -56, -76, 56, 20, c => { for (int row = 0; row < 3; row++) for (int i = 0; i < 4 - row; i++) { float x = -36 + i * 24 + row * 12, y = 2 - row * 20; c.Oval(x, y, 12, 11).Shade(i % 2 == 0 ? OldWood : Wood, 0.4f, true); c.Oval(x, y, 8, 7).Fill(0xFFC8A880); c.Oval(x, y, 4, 3.4f).Fill(OldWood.Base); } c.Stroke(4, 4, 40, 12, 26, -48).Shade(Wood, 0.2f, true); c.Poly(16, -50, 34, -58, 38, -44, 28, -40).Shade(Iron, 0.5f, true); }, 44);
        Prop("nether_tower", -128, -372, 128, 56, c => // drawers from the floor to the roof
        {
            c.Box(-100, 8, 200, 22).Shade(Slate, 0.2f, true); Walls(c, -84, 84, -112, 14, Ash, 61); for (int row = 0; row < 4; row++) for (int i = 0; i < 9; i++) { if (row > 0 && i > 2 && i < 6) continue; c.Box(-80 + i * 18, -106 + row * 28, 15, 24).Shade((i + row) % 4 == 0 ? OldWood : DeadWood, 0.2f, true); c.Box(-76 + i * 18, -99 + row * 28, 7, 6).Fill(0xFFD8D0C4); c.Dot(-72.5f + i * 18, -87 + row * 28, 0xFFC8A860); }
            c.Box(-22, -74, 44, 90).Fill(0xFF241E34); c.Box(-22, -74, 44, 5).Fill(OldWood.Base); c.Oval(0, -10, 9, 12).Fill(PaperGlow.Base); c.Oval(0, -10, 5, 7).Fill(PaperGlow.Shine); Tiled(c, -118, 118, -108, -158, 26, Ramp.Of(0x4A4E70));
            Walls(c, -56, 56, -236, -150, Ash, 63); for (int row = 0; row < 3; row++) for (int i = 0; i < 6; i++) { if (row == 1 && (i == 2 || i == 3)) continue; c.Box(-52 + i * 18, -230 + row * 26, 15, 22).Shade((i + row) % 3 == 0 ? OldWood : DeadWood, 0.2f, true); c.Box(-48 + i * 18, -224 + row * 26, 7, 6).Fill(0xFFD8D0C4); } c.Oval(0, -192, 13, 15).Shade(PaperGlow, 0.3f, true, 0.1f, 0.9f); c.Oval(0, -192, 6, 8).Fill(PaperGlow.Shine);
            Tiled(c, -88, 88, -232, -286, 24, Ramp.Of(0x4A4E70)); c.Stroke(7, 4, 0, -286, 0, -338).Shade(Brass.Darker(0.2f), 0.5f, true); foreach (float y in new[] { -300f, -314f, -327f }) c.Oval(0, y, 11 - (-300 - y) * 0.16f, 4).Shade(Brass.Darker(0.2f), 0.5f, true); c.Oval(0, -345, 6, 7).Shade(Brass, 0.6f, true);
            foreach (int m in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { float x = m * (74 + i * 15), y = -118 + i * 10; c.Stroke(1, 1, x, y, x, y + 15).Fill(0xFF6A6078); c.Poly(x - 3, y + 15, x + 3, y + 15, x + 4, y + 36, x - 2, y + 38).Fill(i % 2 == 0 ? 0xFFE4E0D4 : 0xFFD8B87A); } foreach (float y in new[] { 26f, 34f }) c.Box(-34 - (y - 26), y, 68 + (y - 26) * 2, 8).Shade(Ash, 0.3f, true);
        }, 0, "lit", true, c => { Halo(c, 0, -192, 34, 0xFFC878); Halo(c, 0, -10, 22, 0xFFC878); });
        Prop("nether_bridge", -122, -128, 122, 52, c => // it goes out over nothing and stops
        {
            c.Poly(-96, 18, -60, -84, 60, -84, 96, 18, 0, 30).Shade(Slate, 0.3f, true, 0.3f, 0.6f); for (int i = 1; i < 6; i++) { float t = i / 6f; c.Stroke(2, 2, -96 + 36 * t, 18 - 102 * t, 0, 26 - 104 * t, 96 - 36 * t, 18 - 102 * t).Within().Fill(Slate.Line); } foreach (float x in new[] { -40f, 4f, 42f }) c.Stroke(1.6f, 1.6f, x, 16, x * 0.72f, -80).Within().Fill(Slate.Dark);
            c.Poly(-62, -82, -40, -98, -22, -86, 2, -100, 26, -88, 46, -96, 62, -82).Shade(Slate.Darker(0.25f), 0.2f, true); foreach (int m in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float x = m * (98 - i * 12), y = 16 - i * 34; if (m == 1 && i == 2) continue; c.Stroke(10, 9, x, y, x, y - 36).Shade(Ash, 0.2f, true); c.Oval(x, y - 40, 8, 6).Shade(Ash, 0.6f, true); if (i < 3 && !(m == 1 && i == 1)) c.Stroke(4, 4, x, y - 22, x - m * 12, y - 56).Shade(Ash, 0.2f, true); }
            for (int i = 0; i < 5; i++) c.Oval(-24 + i * 12, -8 - i % 2 * 9, 3, 4.4f).Within().Fill(Slate.Dark); Mossy(c, -50, 8, 30, 10, 3); Mossy(c, 56, -30, 18, 14, 5); // small feet, going one way
        }, 0);
    }

    static void NetherThings()
    {
        void Post(string name, int flame) => Prop(name, -34, -150, 34, 16, c =>
        {
            c.Blob(-20, 9, -16, -6, 16, -6, 20, 9, 0, 13).Shade(Slate, 0.4f, true); c.Stroke(8, 7, 0, 0, -2, -84).Shade(DeadWood, 0.1f, true); c.Stroke(4, 3, -2, -78, -14, -92).Shade(DeadWood, 0.2f, true); c.Stroke(4, 3, -2, -78, 12, -92).Shade(DeadWood, 0.2f, true); c.Poly(-20, -92, 20, -92, 15, -84, -15, -84).Shade(OldWood, 0.3f, true);
            Ramp paper = flame < 0 ? Ramp.Of(0x8A86A0) : PaperGlow; c.Poly(-15, -92, -18, -124, 18, -124, 15, -92).Shade(paper, 0.3f, true, 0.1f, flame < 0 ? 0.6f : 0.9f); if (flame >= 0) { float f = (flame - 1) * 2; c.Blob(-5, -95, 5, -95, 5 + f * 0.4f, -106, f, -118, -4 + f * 0.4f, -106).Fill(0xFFFFFAE4); } foreach (float x in new[] { -16f, 0f, 16f }) c.Stroke(1.8f, 1.8f, x, -124, x * 0.9f, -92).Within().Fill(OldWood.Base);
            c.Poly(-24, -122, -8, -138, 8, -138, 24, -122, 0, -118).Shade(Slate, 0.3f, true); c.Stroke(1.2f, 1.2f, 9, -80, 9, -70).Fill(0xFF6A6078); c.Poly(6, -70, 12, -70, 13, -54, 6, -53).Fill(flame < 0 ? 0xFFA8A4B4 : 0xFFE4DCC8);
        }, 17, "lit", true, flame < 0 ? null : (Action<PixelCanvas>)(c => Halo(c, 0, -107, 30 + flame, 0xFFC070)));
        Post("nether_post", -1); for (int i = 0; i < 3; i++) Post("nether_post_lit_" + i, i);
        Prop("nether_boat", -138, -132, 138, 42, c =>
        {
            c.Blob(-124, -26, -94, 14, -30, 28, 40, 28, 98, 12, 126, -30, 88, -14, 0, -6, -88, -12).Shade(RedBoat, 0.4f, true, 0.3f, 0.6f); c.Blob(-108, -20, -80, -4, 0, 6, 80, -6, 110, -24, 80, -18, 0, -10, -80, -16).Fill(0xFF3A2430); foreach (float x in new[] { -52f, 0f, 50f }) c.Stroke(6, 6, x, -13, x + 2, 3).Shade(OldWood, 0.2f, true); c.Stroke(3, 3, -112, -16, -70, 12, 0, 21, 70, 13, 114, -18).Within().Fill(RedBoat.Lite);
            c.Stroke(6, 4, 108, -26, 114, -78, 100, -100).Shade(OldWood, 0.2f, true); c.Stroke(1.4f, 1.4f, 100, -100, 98, -90).Fill(0xFF3A3040); c.Blob(88, -90, 108, -90, 113, -76, 107, -62, 89, -62, 83, -76).Shade(Ramp.Of(0xE0483E), 0.4f, true, 0.1f, 0.85f); c.Oval(98, -76, 6, 8).Fill(0xFFFFD070); foreach (float x in new[] { -100f, -96f }) c.Stroke(1.6f, 1.6f, x, 2, x + 5, 8).Fill(0xFFE8D8B8); // letters somebody has rubbed out
        }, 0, "lit", true, c => Halo(c, 98, -76, 26, 0xFF7058));
        Prop("nether_ford", -168, -132, 168, 62, c => // on the plain: a dry channel, and a boat that rocks on it all the same
        {
            c.Blob(-156, 24, -134, -14, -60, -30, 60, -34, 140, -18, 158, 18, 90, 48, -80, 50).Shade(WetClay.Darker(0.2f), 0.2f, true); c.Blob(-132, 20, -112, -4, -50, -16, 60, -20, 118, -8, 130, 16, 76, 34, -70, 36).Fill(0xFF2E3448); var q = new Random(5); for (int i = 0; i < 26; i++) { float x = -104 + q.Next(208), y = -8 + q.Next(36); c.Stroke(1.4f, 1.4f, x, y, x + q.Next(-12, 13), y + q.Next(-5, 6)).Within().Fill(0xFF1C2036); }
            c.Blob(-96, -20, -70, 14, -20, 26, 36, 26, 82, 10, 104, -26, 72, -10, 0, -2, -66, -8).Shade(RedBoat, 0.4f, true, 0.3f, 0.6f); c.Blob(-82, -14, -60, 0, 0, 9, 62, -2, 90, -20, 60, -13, 0, -6, -60, -11).Fill(0xFF3A2430); foreach (float x in new[] { -34f, 14f }) c.Stroke(6, 6, x, -9, x + 2, 6).Shade(OldWood, 0.2f, true); c.Stroke(3, 3, -86, -10, -50, 12, 6, 20, 60, 11, 92, -16).Within().Fill(RedBoat.Lite);
            c.Stroke(5, 4, 88, -22, 94, -74, 80, -96).Shade(OldWood, 0.2f, true); c.Stroke(1.4f, 1.4f, 80, -96, 78, -86).Fill(0xFF3A3040); c.Blob(68, -86, 88, -86, 93, -72, 87, -58, 69, -58, 63, -72).Shade(Ramp.Of(0xE0483E), 0.4f, true, 0.1f, 0.85f); c.Oval(78, -72, 6, 8).Fill(0xFFFFD070); for (int i = 0; i < 8; i++) { float x = i < 4 ? -146 + i * 11 : 112 + (i - 4) * 10; c.Stroke(3, 1.4f, x, 30 - i % 2 * 8, x + 3, -16 - i % 3 * 9).Shade(Ramp.Of(0x8A9A5E), 0.2f, true); }
        }, 0, "lit", true, c => Halo(c, 78, -72, 26, 0xFF7058));
        foreach (bool open in new[] { true, false }) Prop(open ? "nether_handlamp" : "nether_handlamp_shut", -16, -34, 16, 6, c => // carried in the hand, the ring at the top
        {
            c.Stroke(1.6f, 1.6f, -6, -22, 0, -31, 6, -22).Fill(0xFF6A4A3A); c.Poly(-9, -21, 9, -21, 11, 2, -11, 2).Shade(PaperGlow, 0.3f, false, 0.1f, 0.9f); c.Oval(0, -9, 4, 6).Fill(0xFFFFFAE4); foreach (float x in new[] { -9f, 9f }) c.Stroke(1.6f, 1.6f, x, -21, x * 1.2f, 2).Within().Fill(OldWood.Base); c.Poly(-11, -20, 0, -27, 11, -20).Shade(OldWood, 0.3f, true); c.Box(-12, 1, 24, 4).Shade(OldWood, 0.3f, true);
            if (!open) c.Blob(-12, 3, -11, -18, 0, -27, 11, -18, 12, 3, 4, 0, -5, 3).Shade(Ramp.Of(0x4A4660), 0.4f, true); // the sleeve over it
        }, 0, "lit", true, open ? (Action<PixelCanvas>)(c => Halo(c, 0, -9, 16, 0xFFC070)) : null);
        Prop("nether_spark", -12, -12, 12, 12, c => { c.Oval(0, 0, 9, 9).Fill((x, y, old) => (x + y) % 2 == 0 ? 0x80FFD890u : 0u); c.Oval(0, 0, 4, 4).Fill(0xFFFFF4C8); }, 0, "lit", false);
        Prop("foe_paperhorse", -112, -162, 104, 20, c => // cane under paper, burnt for somebody who never came
        {
            Ramp sheet = Ramp.Of(0xE0D8CC), red = Ramp.Of(0xC8504A), cane = Ramp.Of(0xB08A54);
            foreach (var (x, u) in new[] { (-34f, -46f), (46f, 54f) }) { c.Stroke(12, 7, x, -58, x + (u - x) * 0.6f, -26, u, 4).Shade(sheet.Darker(0.25f), 0.2f, true); c.Stroke(8, 8, u - 3, 5, u + 4, 6).Shade(DeadWood, 0.3f, true); }
            c.Stroke(12, 3, 62, -84, 88, -72, 82, -30, 96, -14).Shade(red, 0.3f, true); c.Blob(-52, -64, -50, -100, -10, -106, 44, -104, 66, -84, 60, -52, 10, -44, -34, -48).Shade(sheet, 0.4f, true, 0.3f, 0.6f);
            c.Poly(-18, -108, 26, -108, 34, -66, 4, -58, -26, -66).Shade(red, 0.3f, true); foreach (float x in new[] { -14f, 0f, 14f }) c.Dot(x, -84 + Math.Abs(x) * 0.3f, 0xFFF0C860); c.Stroke(3, 3, -24, -68, 4, -61, 34, -68).Within().Fill(0xFFF0C860);
            foreach (var (x, u) in new[] { (-44f, -64f), (32f, 34f) }) { c.Stroke(13, 8, x, -56, x + (u - x) * 0.6f, -24, u, 8).Shade(sheet, 0.3f, true); c.Stroke(9, 9, u - 4, 9, u + 4, 10).Shade(DeadWood, 0.3f, true); }
            c.Poly(-56, -72, -34, -104, -56, -142, -80, -134, -72, -98).Shade(sheet, 0.3f, true); c.Blob(-62, -142, -76, -146, -100, -124, -106, -110, -94, -104, -72, -112, -56, -126).Shade(sheet, 0.4f, true); foreach (float x in new[] { -64f, -74f }) c.Poly(x - 4, -140, x, -158, x + 5, -140).Shade(red, 0.3f, true);
            for (int i = 0; i < 7; i++) c.Stroke(5, 2, -50 + i * 3.4f, -142 + i * 7, -38 + i * 4, -140 + i * 8).Shade(red, 0.2f, true); c.Oval(-80, -128, 3.6f, 4).Fill(0xFF1E1A28); c.Dot(-81, -129, 0xFFF08A34); c.Poly(18, -62, 36, -58, 30, -48, 20, -50).Fill(0xFF2A2036); foreach (float x in new[] { 22f, 28f }) c.Stroke(2, 2, x, -61, x + 1, -50).Fill(cane.Base); // torn, one sees the cane
            foreach (var (x, y) in new[] { (58f, -52f), (49f, -47f), (-46f, -52f) }) { c.Oval(x, y, 5, 4).Fill(0xFF3A2A34); c.Dot(x + 1, y, 0xFFF08A34); }
        }, 54);
    }

    static void NetherItems()
    {
        Item("weapon_halfoar", c => { c.Set(0, 0, -45); c.Stroke(10, 10, -34, 0, 4, 0).Shade(Wood, 0.6f); c.Poly(-34, -5, -46, -3, -38, 0, -48, 4, -34, 5).Shade(PaleWood, 0.4f); c.Blob(0, -7, 14, -15, 46, -14, 55, 0, 46, 14, 14, 15, 0, 7).Shade(RedBoat, 0.6f); c.Stroke(3, 3, 6, 0, 50, 0).Within().Fill(RedBoat.Line); foreach (float x in new[] { -16f, -9f, -2f }) c.Stroke(4, 4, x, -6, x + 2, 6).Within().Fill(Rope.Base); });
        Item("feet_noprint", c => { foreach (int m in new[] { -1, 1 }) { c.Set(m * 20, 0, m * 6); c.Blob(-14, 36, -15, -6, -11, -40, 11, -40, 15, -6, 13, 36, 0, 42).Shade(Ramp.Of(0xC8CCDC), 0.5f); c.Oval(0, -26, 9, 12).Within().Fill(0x5E6480); c.Stroke(3, 3, -13, 8, 0, 13, 13, 8).Within().Fill(0x8A90AA); } });
        Item("head_untied", c => { c.Stroke(14, 14, -42, -6, -14, -22, 18, -20, 38, -2).Shade(Cloth, 0.4f); c.Stroke(11, 6, 34, -4, 22, 14, 34, 28, 20, 46).Shade(Cloth, 0.4f); c.Stroke(11, 6, -38, -4, -22, 12, -34, 30, -16, 42).Shade(Cloth, 0.3f); c.Stroke(2, 2, -30, -13, 0, -21, 28, -11).Within().Fill(0xB0A890); });
        Item("charm_papercoin", c => { c.Oval(0, 0, 39, 39).Shade(Ramp.Of(0xECDDB4), 0.3f); c.Oval(0, 0, 31, 31).Within().Fill(0xD8C490); c.Oval(0, 0, 28, 28).Within().Fill(0xF0E4C0); c.Box(-9, -9, 18, 18).Fill(0x3A3040); foreach (var (x, y) in new[] { (0f, -19f), (0f, 19f), (-19f, 0f), (19f, 0f) }) { c.Stroke(4, 4, x - 5, y - 3, x + 5, y - 2).Within().Fill(0xB84A3A); c.Stroke(4, 4, x, y - 5, x - 1, y + 6).Within().Fill(0xB84A3A); } c.Poly(24, 24, 42, 12, 44, 44, 14, 44).Erase(); c.Stroke(3, 3, 17, 32, 33, 20).Within().Fill(0x4A3438); });
        Item("belt_linen", c => { c.Blob(-34, 18, -40, -12, -14, -32, 18, -32, 38, -10, 32, 18, 0, 28).Shade(Cloth, 0.4f); foreach (float y in new[] { -18f, -5f, 8f }) c.Stroke(2.6f, 2.6f, -36, y + 6, 0, y + 13, 35, y + 5).Within().Fill(0xA8A088); c.Oval(0, -19, 19, 9).Fill(0x8A8272); c.Oval(0, -19, 12, 5).Fill(Cloth.Lite); c.Poly(26, 10, 44, 24, 38, 46, 24, 40, 18, 22).Shade(Cloth, 0.3f); });
        Item("hands_rower", c => { c.Blob(-26, 44, -24, 4, -30, -14, -18, -18, -14, -4, -13, -38, -5, -42, -1, -10, 4, -44, 12, -42, 12, -8, 19, -34, 26, -30, 22, 8, 24, 44).Shade(Ramp.Of(0x8A9AAC), 0.5f); foreach (float y in new[] { 20f, 30f }) c.Stroke(6, 6, -24, y, 0, y + 4, 23, y).Within().Fill(y < 25 ? 0xC8463E : 0x5A6A80); c.Oval(0, 4, 11, 8).Within().Fill(0x6A5A5A); });
        Item("ring_fare", c => { Hoop(c, Ramp.Of(0xA8B090), 10, 0, 10, 28, 27); c.Oval(0, -22, 17, 16).Shade(Brass.Darker(0.15f), 0.7f); c.Box(-5, -27, 10, 10).Fill(0x3A3040); c.Oval(10, -30, 3, 3).Fill(0xFF7EB09A); });
        Item("charm_handlamp", c => { c.Stroke(4, 4, -14, -40, 0, -50, 14, -40).Shade(Wood, 0.4f); c.Poly(-26, -34, 0, -46, 26, -34, 0, -28).Shade(OldWood, 0.4f); c.Poly(-21, -32, 21, -32, 27, 32, -27, 32).Shade(PaperGlow, 0.3f, false, 0.1f, 0.9f); c.Blob(-7, 22, 7, 22, 8, 4, 0, -16, -8, 4).Fill(0xFFFFFAE4); foreach (float x in new[] { -21f, 0f, 21f }) c.Stroke(3.6f, 3.6f, x, -32, x * 1.24f, 32).Within().Fill(OldWood.Base); c.Box(-31, 31, 62, 10).Shade(OldWood, 0.4f); });
        Item("ring_namecord", c => { Hoop(c, Ramp.Of(0xE4DCF4), 8, 0, 4, 32, 31); for (int i = 0; i < 7; i++) { double a = Math.PI * (0.1 + i * 0.3); float x = (float)Math.Cos(a) * 32, y = 4 + (float)Math.Sin(a) * 31; c.Oval(x, y, 6, 6).Shade(i % 3 == 0 ? Brass : Ramp.Of(0xA898C8), 0.6f); } c.Poly(-9, 30, 9, 30, 11, 52, -7, 52).Shade(Cloth, 0.2f); c.Stroke(2, 2, 0, 35, 2, 47).Within().Fill(0x4E4A6E); });
        Item("robe_namecloth", c => { c.Poly(-22, -46, 22, -46, 51, -20, 44, 14, 28, 2, 36, 48, -36, 48, -28, 2, -44, 14, -51, -20).Shade(Ramp.Of(0x5E5A86), 0.4f); for (int i = 0; i < 44; i++) { float x = -44 + i * 19 % 88, y = -36 + i * 13 % 80; c.Stroke(2.2f, 2.2f, x, y, x + 1, y + 5 + i % 3 * 2).Within().Fill(i % 6 == 0 ? 0xF0D088 : 0xD8D4EC); } c.Poly(-12, -46, 12, -46, 0, -10).Shade(Cloth, 0.2f); c.Stroke(6, 6, -29, 8, 0, 13, 29, 8).Within().Fill(0x3E3A5E); });
        Item("feet_fiveprints", c => { foreach (int m in new[] { -1, 1 }) { c.Set(m * 20, 0, m * 6); c.Blob(-14, 36, -15, -6, -11, -40, 11, -40, 15, -6, 13, 36, 0, 42).Shade(Ramp.Of(0xC8605A), 0.5f); c.Oval(0, -28, 9, 10).Within().Fill(0x6A2E38); int k = 0; foreach (var (x, y) in new[] { (-6f, -8f), (5f, -3f), (-4f, 7f), (6f, 14f), (-3f, 24f) }) c.Oval(x, y, 3, 4).Within().Fill(new[] { 0x9AAE6A, 0xE0A8C0, 0xF0E4C8, 0xF0C860, 0x9AC8DC }[k++]); } });
        Item("belt_fiveknots", c => { c.Stroke(11, 11, -54, -22, 0, -8, 54, -22).Shade(Ramp.Of(0xB83E42), 0.5f); int[] own = { 0x7E8E5A, 0x9A5A7E, 0xD8C8A8, 0xD8A84A, 0x6A9AB0 }; for (int i = 0; i < 5; i++) { float x = -38 + i * 19, y = -14 + (2 - Math.Abs(i - 2)) * 3; c.Stroke(4, 4, x, y, x + 1, y + 22 + i % 2 * 9).Fill(0xF0D8A8); c.Oval(x + 1, y + 24 + i % 2 * 9, 8, 7.4f).Shade(Ramp.Of(own[i]), 0.7f); c.Stroke(3, 2, x + 1, y + 30 + i % 2 * 9, x - 3, y + 41 + i % 2 * 9).Fill(Ramp.Of(own[i]).Dark); } });
        Item("head_chalkpin", c => { c.Set(0, 0, -38); c.Stroke(7, 7, -48, 0, 16, 0).Shade(Wood, 0.6f); c.Box(10, -6, 36, 12).Shade(Ramp.Of(0xF0EEE8), 0.4f); c.Oval(46, 0, 3, 6).Fill(0xFFFFFFFF); c.Stroke(9, 9, 6, -5, 8, 5).Shade(Brass, 0.4f); c.Stroke(3, 3, 16, 9, 20, 26, 14, 34).Fill(0xC8463E); foreach (var (x, y) in new[] { (54f, 14f), (48f, 22f), (60f, 6f) }) c.Dot(x, y, 0xFFF8F6F0); });
    }

    // ---- to look at ----

    /// <summary>at: a landmark, "crowd", "kids", "ford" on the plain, or all.</summary>
    static void NetherScene(string seed, string at, string file)
    {
        Everything();
        GameFlow flow = Loaded(seed); World world = flow.World; bool plain = at == "ford"; world.Place = plain ? Place.Plain : Place.Nether; NetherDef def = world.Nether; PlainMap m = world.LandMap;
        bool all = at == "all"; int W = all ? 84 * Ppu : 800, H = all ? 60 * Ppu : 450; Vec2 mid = all ? new Vec2(def.Width / 2, def.Height / 2) : plain ? world.FordAt + new Vec2(0, 1) : at == "crowd" || at == "kids" ? world.PostAt[at == "kids" ? 2 : 0] + new Vec2(1, 0) : m.Ground.Points[at] + new Vec2(0, 1);
        PixelCanvas s = Paper(W, H); int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y, bool flip = false) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(flip ? p.C.W - p.X : p.X), Y(y) - (int)Math.Round(p.Y), flip); }
        foreach (PlainTile t in plain ? PlainGround.Of(m, world.Plain) : NetherGround.Of(m, def)) Put(t.Picture, t.At.X, t.At.Y);
        var things = new List<(float y, Action draw)>(); var lamps = new List<(Vec2 at, float r, bool cold)>();
        void Someone(Look look, Facing f, Vec2 p, float thin = 1) => things.Add((p.Y, () =>
        {
            PixelCanvas c = Person(look, new Pose { Facing = f, Time = 2.3f, HasBlade = look.Weapon != null, BladeAngle = Puppet.RestAngle(f) }); if (thin == 1) Lay(s, made["shadow"].C, X(p.X) - 17, Y(p.Y) - 7);
            else { var under = new PixelCanvas(c.W, c.H); int ox = X(p.X) - (int)c.OriginX, oy = Y(p.Y) - (int)c.OriginY; for (int y = 0; y < c.H; y++) for (int x = 0; x < c.W; x++) { uint o = c.At(x, y); under.Put(x, y, o >> 24 == 0 ? 0 : Ink.Mix(s.At(ox + x, oy + y), o, thin)); } Lay(s, under, ox, oy); return; }
            Lay(s, c, X(p.X) - (int)c.OriginX, Y(p.Y) - (int)c.OriginY);
        }));
        for (int i = 0; i < m.Props.Count; i++) { int k = i; Vec2 p = m.Ground.Solid[k].Position; bool flip = k % 2 == 1 && (plain ? PlainGround.Turns(m.Props[k]) : NetherGround.Turns(m.Props[k])); things.Add((p.Y, () => Put(m.Props[k], p.X, p.Y, flip))); var (lamp, radius, cold) = NetherGround.LampOf(m.Props[k]); if (radius > 0) lamps.Add((p + lamp, radius, cold)); }
        if (plain) things.Add((world.FordAt.Y + 0.7f, () => Put("nether_ford", world.FordAt.X, world.FordAt.Y + 0.7f)));
        else
        {
            things.Add((def.Entry.Y + 0.2f, () => Put("nether_boat", def.Entry.X, def.Entry.Y - 0.1f))); lamps.Add((def.Entry + new Vec2(1.1f, 0.9f), 2.6f, false));
            for (int i = 0; i < m.Ground.Nooks.Count; i++) { int k = i; things.Add((m.Ground.Nooks[k].Y, () => Put(k % 2 == 0 ? "loot_jar" : "loot_crate", m.Ground.Nooks[k].X, m.Ground.Nooks[k].Y))); }
            foreach (var l in m.Lairs) things.Add((l.at.Y, () => Put("foe_" + l.foe, l.at.X, l.at.Y)));
            for (int i = 0; i < def.Posts; i++) { int k = i; bool lit = i % 3 != 1; things.Add((world.PostAt[k].Y, () => Put(lit ? "nether_post_lit_" + k % 3 : "nether_post", world.PostAt[k].X, world.PostAt[k].Y))); if (lit) lamps.Add((world.PostAt[k] + new Vec2(0, 1.2f), def.PostLight, false)); }
            foreach (VillagerDef v in def.People) { Workplace w = Wardrobe.Of(v.Trade); Someone(w.Look, w.Facing, m.Ground.Points[def.Homes[v.Id]] + v.Work - new Vec2(9, 4.3f)); }
            if (at == "crowd") { for (int i = 0; i < 6; i++) Someone(Wardrobe.Nameless((NamelessKind)(i % 3), i), (Facing)(i % 4), mid + new Vec2(-4 + i * 1.7f, i % 2 == 0 ? 1.4f : -0.4f), 0.62f); }
            if (at == "kids") for (int i = 0; i < 5; i++) Someone(Wardrobe.LampKid(i), (Facing)(i % 3), mid + new Vec2(-2.8f + i * 0.85f, -2.3f + i % 2 * 0.25f));
        }
        if (!all) { Vec2 me = mid + new Vec2(1.2f, -2.4f); Someone(Wardrobe.Self(false, true), Facing.Front, me); if (!plain) things.Add((me.Y - 0.01f, () => Put("nether_handlamp", me.X + 0.42f, me.Y + 0.55f))); lamps.Add((me + new Vec2(0, 0.6f), 3.4f, false)); }
        things.Sort((a, b) => b.y.CompareTo(a.y)); foreach (var t in things) t.draw();
        if (!plain) for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            float warm = 0, cool = 0, wx = mid.X + (x - W / 2) / 42f, wy = mid.Y + (H / 2 - y) / 42f; foreach (var l in lamps) { float dx = wx - l.at.X, dy = wy - l.at.Y, d = 1 - (float)Math.Sqrt(dx * dx + dy * dy) / l.r; if (d > 0) { if (l.cold) cool += d * d; else warm += d * (0.4f + d * 0.8f); } }
            warm = Math.Min(1.05f, warm); cool = Math.Min(0.8f, cool); uint o = s.At(x, y); float R(int shift, float night, float lamp, float cold) => Math.Min(255, (o >> shift & 255) * (night + lamp * warm + cold * cool)); s.Put(x, y, 0xFF000000u | (uint)R(16, 0.33f, 0.80f, 0.2f) << 16 | (uint)R(8, 0.36f, 0.62f, 0.55f) << 8 | (uint)R(0, 0.58f, 0.30f, 0.6f));
        }
        if (all) { var q = new PixelCanvas(W / 3, H / 3); for (int y = 0; y < q.H; y++) for (int x = 0; x < q.W; x++) { int a = 0, b = 0, e = 0; for (int k = 0; k < 9; k++) { uint o = s.At(x * 3 + k % 3, y * 3 + k / 3); a += (int)(o >> 16 & 255); b += (int)(o >> 8 & 255); e += (int)(o & 255); } q.Put(x, y, 0xFF000000u | (uint)(a / 9) << 16 | (uint)(b / 9) << 8 | (uint)(e / 9)); } Png(file, q.Px, q.W, q.H, 1); }
        else Png(file, s.Px, W, H, 2);
    }
}
