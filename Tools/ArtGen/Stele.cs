using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The stones of the man who cuts names, the grey one's ledger, and what is left of it all.</summary>
static partial class ArtGen
{
    static readonly Ramp SteleStone = Ramp.Of(0x9AA0AE), SteleCloth = Ramp.Of(0xD6C8A8);
    const uint Groove = 0xFF4A4C5C, GrooveLite = 0xFFC8CCD8;

    static void SteleArt()
    {
        void Slab(PixelCanvas c)
        {
            c.Poly(-62, 6, -58, -12, 58, -12, 62, 6, 40, 12, -40, 12).Shade(SteleStone.Darker(0.2f), 0.4f, true); // the foot
            c.Blob(-46, -8, -48, -120, -40, -152, -18, -166, 18, -166, 40, -152, 48, -120, 46, -8).Shade(SteleStone, 0.5f, true, 0.28f, 0.6f);
            c.Stroke(2, 2, -38, -14, -40, -118, -33, -146, -15, -157, 15, -157, 33, -146, 40, -118, 38, -14).Within().Fill(SteleStone.Dark);
            c.Stroke(2, 1.4f, -30, -40, -24, -52, -28, -60).Within().Fill(SteleStone.Dark); Mossy(c, 30, -6, 18, 8, 7);
        }
        // A column of cut characters, the way it reads from far away: strokes, no letters anybody could check.
        void Column(PixelCanvas c, float x, float from, int n, float size, int seed)
        {
            var r = new Random(seed);
            for (int i = 0; i < n; i++)
            {
                float y = from + i * size * 1.45f, h = size / 2;
                void Cut(params float[] p) { for (int k = 0; k < p.Length; k += 2) { p[k] = x + p[k] * h; p[k + 1] = y + p[k + 1] * h; } var lit = (float[])p.Clone(); for (int k = 0; k < lit.Length; k++) lit[k] += 1.6f; c.Stroke(2.4f, 2, lit).Fill(GrooveLite); c.Stroke(2.8f, 2.4f, p).Fill(Groove); }
                Cut(-0.9f, -0.6f, 0.9f, -0.7f); Cut(0, -1, r.Next(2) == 0 ? -0.1f : 0.1f, 0.9f); if (r.Next(3) > 0) Cut(-0.8f, 0.1f, 0.8f, 0.05f); if (r.Next(2) == 0) { Cut(-0.1f, 0.1f, -0.9f, 0.95f); Cut(0.1f, 0.1f, 0.9f, 0.95f); } else Cut(-0.7f, 0.95f, 0.7f, 0.9f);
            }
        }
        Prop("stele_blank", -70, -176, 70, 18, Slab, 62);
        Prop("stele_cut", -70, -176, 70, 18, c => { Column(c, 0, -132, 4, 24, 4); Column(c, 25, -112, 4, 10, 9); Column(c, -25, -78, 3, 10, 12); }, 0, "lit", false);
        Prop("stele_seal", -70, -176, 70, 18, c => { c.Box(12, -44, 20, 20).Fill(0xFFC83A3E); c.Stroke(2, 2, 16, -40, 28, -40, 28, -28, 16, -28, 16, -40).Fill(0xFFF4DCC8); c.Stroke(2, 2, 16, -34, 28, -34).Fill(0xFFF4DCC8); }, 0, "lit", false);
        Prop("stele_thread", -70, -192, 70, 18, c => { c.Stroke(3, 3, -40, -148, -14, -158, 16, -157, 41, -146).Fill(0xFF6E8AD8); c.Stroke(3, 2, 18, -158, 25, -142, 22, -126).Fill(0xFF6E8AD8); c.Stroke(3, 2, 18, -158, 10, -146, 12, -134).Fill(0xFF6E8AD8); c.Oval(18, -158, 4, 4).Fill(0xFF90A8F0); }, 0, "lit", false);
        Prop("stele_cloth", -78, -182, 78, 18, c =>
        {
            Slab(c); c.Blob(-58, -20, -56, -110, -46, -156, -20, -174, 18, -174, 46, -158, 56, -112, 62, -34, 44, -22, 28, -34, 10, -20, -8, -32, -28, -18, -44, -30).Shade(SteleCloth, 0.6f, true, 0.3f, 0.6f);
            foreach (var p in new[] { new[] { -34f, -150, -42, -90, -38, -36 }, new[] { -8f, -160, -12, -100, -6, -40 }, new[] { 22f, -156, 28, -100, 30, -44 }, new[] { 42f, -140, 48, -90, 48, -40 } }) c.Stroke(3, 2, p).Within().Fill(SteleCloth.Dark);
            c.Stroke(4, 4, -54, -88, 0, -78, 56, -92).Shade(Rope, 0.4f, true); c.Stroke(4, 3, 6, -80, 14, -60, 8, -50).Shade(Rope, 0.4f, true); c.Stroke(4, 3, 2, -80, -8, -64).Shade(Rope, 0.4f, true);
        }, 62);
        Prop("stele_stub", -56, -104, 56, 18, c =>
        {
            Ramp warm = Ramp.Of(0xA8A098); c.Poly(-46, 6, -44, -76, -24, -92, 6, -88, 14, -70, 34, -76, 44, -50, 46, 6, 20, 12, -24, 12).Shade(warm, 0.5f, true, 0.28f, 0.6f); c.Stroke(2, 2, 14, -70, 6, -48, 14, -34).Within().Fill(warm.Dark);
            foreach (var (x, y) in new[] { (-20f, -60f), (-12f, -44f), (-22f, -30f) }) { c.Blob(x - 11, y, x - 3, y - 8, x + 10, y - 5, x + 8, y + 6, x - 6, y + 7).Within().Fill(warm.Lite); c.Stroke(1.6f, 1.6f, x - 6, y + 4, x + 6, y - 4).Within().Fill(warm.Dark); }
            for (int i = 0; i < 9; i++) c.Oval(-34 + i * 8.5f, 11 + i % 3, 3, 2).Fill(0xFFC8C0B4); Mossy(c, -34, 0, 20, 10, 3);
        }, 46);
        Prop("stele_work", -62, -76, 62, 24, c =>
        {
            c.Box(-50, -12, 14, 22).Shade(Wood, 0.3f, true); c.Box(34, -12, 14, 22).Shade(Wood, 0.3f, true); c.Poly(-56, -14, 54, -14, 58, -4, -58, -4).Shade(Wood, 0.4f, true);
            c.Poly(-42, -16, -36, -62, 34, -66, 42, -16).Shade(SteleStone, 0.5f, true, 0.3f, 0.6f); Column(c, -12, -50, 2, 15, 2); c.Stroke(2, 2, 8, -52, 24, -53).Within().Fill(SteleStone.Dark); c.Stroke(2, 2, 8, -40, 26, -41).Within().Fill(SteleStone.Dark);
            c.Stroke(6, 6, 26, -20, 50, -30).Shade(Cloth, 0.3f, true); c.Stroke(5, 3, 26, -20, 12, -15).Shade(Iron, 0.6f, true); c.Stroke(4, 4, -58, 8, -40, 14).Shade(Wood, 0.3f, true); c.Box(-46, 6, 16, 13).Shade(Iron, 0.5f, true); // chisel and hammer
            for (int i = 0; i < 12; i++) c.Oval(-30 + i * 6.5f, 15 + i % 4 * 2, 2.4f, 1.8f).Fill(i % 2 == 0 ? 0xFFD0D4DC : 0xFFA8ACBA);
        }, 50);
        Prop("stele_book", -44, -26, 44, 18, c =>
        {
            Ramp page = Ramp.Of(0xF0E8D4), cover = Ramp.Of(0x4A4E5E); c.Poly(-40, 10, -36, -14, 36, -14, 40, 10).Shade(cover, 0.3f, true); c.Poly(-35, 6, -32, -15, -2, -18, 0, 4).Shade(page, 0.3f, true); c.Poly(35, 6, 32, -15, 2, -18, 0, 4).Shade(page, 0.3f, true);
            for (int i = 0; i < 4; i++) { c.Stroke(1.6f, 1.6f, -28, -10 + i * 4, -7, -12 + i * 4).Fill(0xFF6A6470); if (i != 2) c.Stroke(1.6f, 1.6f, 7, -12 + i * 4, 28, -10 + i * 4).Fill(0xFF6A6470); } c.Stroke(1.8f, 1.8f, -30, -4, -6, -7).Fill(0xFFB03A44);
        }, 0);
        Item("charm_leftchisel", c => { c.Set(0, 0, 38); c.Poly(-8, -8, 8, -8, 13, -50, -13, -50).Shade(Iron, 0.8f); c.Stroke(2, 2, -10, -44, 10, -44).Within().Fill(0xFFE8ECF4); c.Box(-10, -10, 20, 52).Shade(Ramp.Of(0xE0D4B8), 0.6f); for (int i = 0; i < 6; i++) c.Stroke(2.6f, 2.6f, -10, -2 + i * 8, 10, -7 + i * 8).Within().Fill(0xFFA8946E); c.Blob(-12, 40, 12, 40, 14, 50, -14, 50).Shade(Wood, 0.5f); c.Reset(); });
        Item("ring_halfstone", c => { Hoop(c, Iron, 9, 0, 12, 34, 30); c.Blob(-24, -14, -20, -38, 0, -46, 20, -38, 24, -14, 0, -6).Shade(SteleStone, 0.9f); c.Stroke(3, 3, -23, -26, -6, -30, 6, -24, 23, -28).Within().Fill(0xFF5A5C6C); c.Stroke(2, 2, -10, -38, 8, -39).Within().Fill(0xFFE0E4EC); c.Stroke(2, 2, -10, -16, 10, -16).Within().Fill(0xFFE0E4EC); });
        Item("charm_blankstone", c => { c.Poly(-36, 30, -40, -20, -14, -44, 22, -38, 40, -6, 30, 34, -4, 44).Shade(Ramp.Of(0xC0BCC8), 0.8f); foreach (var (x, y) in new[] { (-14f, -16f), (6f, -2f), (-8f, 14f) }) { c.Stroke(3, 2, x - 10, y, x + 11, y - 4).Within().Fill(0xFFDCD8E4); c.Stroke(3, 2, x, y - 9, x + 2, y + 9).Within().Fill(0xFFDCD8E4); } c.Stroke(4, 4, Arc(-4, -48, 9, 8, 160, 380)).Shade(Rope, 0.4f); });
        Item("charm_redseal", c => { c.Box(-24, -8, 48, 50).Shade(Ramp.Of(0xC8383E), 0.8f); c.Stroke(5, 5, -13, 4, 13, 4, 13, 30, -13, 30, -13, 4).Within().Fill(0xFFF8E4CC); c.Stroke(5, 5, -13, 17, 13, 17).Within().Fill(0xFFF8E4CC); c.Blob(-14, -8, -16, -30, 0, -44, 16, -30, 14, -8).Shade(Ramp.Of(0x5A5E70), 0.8f); c.Stroke(3, 3, 0, -44, 10, -54, 18, -48).Fill(0xFFB03A44); });
    }

    /// <summary>people, things, or the night at the stone.</summary>
    static void SteleScene(string what, string file)
    {
        Everything();
        Look me = Wardrobe.Self("sex.female", "face.gentle", "skin_tone.fair", "hair.half_up", "build.even", "outer.wide_sleeve"), cutter = Wardrobe.Of(SteleDef.Trade).Look, clerk = Wardrobe.Wayfarer("road.collector");
        if (what == "things")
        {
            PixelCanvas t = Paper(560, 300, 0xFF6E8A62); int x = 8, y = 8, row = 0; string[] mine = { "item_charm_leftchisel", "item_ring_halfstone", "item_charm_blankstone", "item_charm_redseal" };
            foreach (var kv in made) { if (!kv.Key.StartsWith("stele_") && Array.IndexOf(mine, kv.Key) < 0) continue; if (x + kv.Value.C.W > 550) { x = 8; y += row + 8; row = 0; } Lay(t, kv.Value.C, x, y); x += kv.Value.C.W + 10; row = Math.Max(row, kv.Value.C.H); }
            foreach (Look l in new[] { cutter, clerk }) foreach (Facing way in new[] { Facing.Front, Facing.Right }) { PixelCanvas b = Person(l, new Pose { Facing = way, Time = 2.3f }); if (x + 80 > 550) { x = 8; y += row + 20; } Lay(t, b, x, y); x += 84; row = 100; }
            Png(file, t.Px, t.W, t.H, 3); return;
        }
        bool field = what == "field"; const int W = 480, H = 300; PixelCanvas s = Paper(W, H, 0xFF50566A); uint[] f = field ? new uint[] { 0xFF7E9A66, 0xFF8AA870, 0xFF6E8A5C } : new uint[] { 0xFF565E74, 0xFF606A80, 0xFF4C5268 };
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float n = Noise(x / 34f, y / 22f, 41) + (Noise(x / 7f, y / 5f, 42) - 0.5f) * 0.4f; s.Put(x, y, n > 0.62f ? f[1] : n < 0.36f ? f[2] : f[0]); }
        void Put(string n, float x, float y) { Art p = made[n]; Lay(s, p.C, (int)(x - p.X), (int)(y - p.Y)); }
        void Who(Look k, float x, float y, Pose p) { p.Time = 2.3f; PixelCanvas c = Person(k, p); Put("shadow", x, y); Lay(s, c, (int)(x - c.OriginX), (int)(y - c.OriginY)); }
        void Loop(float x, float y, float r, uint ink) { for (int i = 0; i < 1600; i++) { double a = i * Math.PI / 800; int px = (int)(x + Math.Cos(a) * r), py = (int)(y + Math.Sin(a) * r); if (px > 0 && py > 0 && px < W - 1 && py < H - 1) { s.Put(px, py, ink); s.Put(px + 1, py, ink); } } }
        if (field) { Put("wild_tree_1", 70, 120); Put("wild_tree", 420, 112); Who(cutter, 220, 170, new Pose { Facing = Facing.Left, Tending = true }); Put("stele_work", 180, 178); Who(me, 292, 186, new Pose { Facing = Facing.Left }); Put("stele_blank", 118, 214); }
        else { Loop(236, 170, 124, 0xFF9AA0B8); Put("stele_blank", 236, 168); Put("stele_cut", 236, 168); Who(clerk, 318, 156, new Pose { Facing = Facing.Left, Seated = true, Tending = true }); Put("stele_book", 318, 172); Who(cutter, 128, 118, new Pose { Facing = Facing.Right }); Who(me, 236, 214, new Pose { Facing = Facing.Back, Reaching = true }); Loop(236, 206, 22, 0xFFFFF0B8); }
        Png(file, s.Px, W, H, 2);
    }
}
