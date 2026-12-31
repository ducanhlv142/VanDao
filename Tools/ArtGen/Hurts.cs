using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The tent by the road: canvas, mats, a washing line full of linen, a post, and three things that come out of it.</summary>
static partial class ArtGen
{
    static readonly Ramp Canvas_ = Ramp.Of(0xD8CDAE), Bandage = Ramp.Of(0xF4EFE0), Straw_ = Ramp.Of(0xC8AC68);

    static void HurtArt()
    {
        Prop("hurt_tent", -92, -128, 92, 14, c =>
        {
            c.Poly(0, -100, -46, 0, 46, 0).Shade(Ramp.Of(0x4A4038), 0.2f); // the dark inside
            c.Box(-3, -112, 6, 116).Shade(OldWood, 0.4f, true); // the pole in the middle
            c.Poly(0, -122, -86, -34, -82, 5, -44, 8, -6, -84).Shade(Canvas_, 0.5f, true);
            for (int i = 0; i < 4; i++) c.Stroke(1.8f, 1.8f, -4 - i * 3, -112 + i * 8, -78 + i * 11, -4 + i * 3).Within().Fill(Canvas_.Dark);
            c.Poly(-58, -50, -40, -54, -36, -36, -55, -32).Shade(Ramp.Of(0xB89A78), 0.2f); c.Stroke(1.6f, 1.6f, -57, -50, -40, -53, -37, -37, -55, -33, -57, -50).Fill(0xFF7A6248); // mended once
            c.Poly(0, -122, 86, -34, 82, 5, 44, 8, 6, -84).Shade(Canvas_.Darker(0.1f), 0.5f, true);
            for (int i = 0; i < 4; i++) c.Stroke(1.8f, 1.8f, 4 + i * 3, -112 + i * 8, 78 - i * 11, -4 + i * 3).Within().Fill(Canvas_.Darker(0.1f).Dark);
            c.Poly(-5, -122, 5, -122, 9, -112, -9, -112).Shade(Straw_, 0.4f, true);
            c.Box(-24, -14, 20, 16).Shade(Wood, 0.4f, true); c.Box(-24, -9, 20, 2).Within().Fill(Wood.Dark); for (int i = 0; i < 3; i++) c.Oval(-20 + i * 6, -17, 2.8f, 4).Shade(Ramp.Of(i == 1 ? 0x7E9AA0 : 0xB07A50), 0.6f, true); // jars on a box
            foreach (float x in new[] { 10f, 19f }) c.Oval(x, -4, 5, 5).Shade(Bandage, 0.5f, true); c.Oval(14.5f, -12, 5, 5).Shade(Bandage, 0.5f, true);
        }, 78);
        Prop("hurt_mat", -48, -22, 48, 24, c =>
        {
            c.Poly(-42, -14, 41, -17, 44, 15, -40, 18).Shade(Straw_, 0.2f, true);
            for (int i = 0; i < 7; i++) c.Stroke(1.6f, 1.6f, -41, -10 + i * 4, 43, -13 + i * 4).Within().Fill(Straw_.Dark);
            c.Stroke(3, 3, -28, -15, -26, 18).Within().Fill(0xFFA65044); c.Stroke(3, 3, 29, -17, 31, 16).Within().Fill(0xFFA65044);
        }, 0, "lit", false);
        Prop("hurt_pole", -16, -76, 22, 12, c =>
        {
            c.Box(-7, -66, 14, 72).Shade(OldWood, 0.5f, true); c.Oval(0, -66, 7, 3).Shade(OldWood.Darker(-0.1f), 0.3f);
            for (int col = 0; col < 2; col++) for (int i = 0; i < 9; i++) { float x = -4.5f + col * 6, y = -57 + i * 6; c.Stroke(1.6f, 1.6f, x, y, x + 3.4f, y).Fill(0xFF1E1820); if (col * 9 + i < 15) c.Stroke(1.2f, 1.2f, x, y + 1.6f, x + 3.4f, y - 1.6f).Fill(0xFFE0C89A); }
            c.Stroke(2, 2, 6, -60, 19, 4).Fill(0xFFC8B48A); c.Oval(19, 5, 2.6f, 2).Shade(OldWood, 0.3f);
        }, 12);
        Prop("hurt_line", -62, -84, 62, 12, c =>
        {
            foreach (float x in new[] { -54f, 54f }) { c.Box(x - 3, -74, 6, 80).Shade(Wood, 0.4f, true); c.Stroke(4, 4, x - 7, -70, x + 7, -74).Shade(Wood, 0.3f, true); }
            c.Stroke(1.8f, 1.8f, -54, -70, -20, -65, 20, -65, 54, -70).Fill(0xFF6A5440);
            float[] len = { 40, 48, 36, 50, 42, 52, 38, 46, 34 };
            for (int i = 0; i < 9; i++) { float x = -46 + i * 11, y = -67 + 2 * (float)Math.Sin(Math.PI * (i + 0.5) / 9), sway = 2.4f * (float)Math.Sin(i * 1.7); c.Poly(x - 3.6f, y, x + 3.6f, y, x + 3.6f + sway, y + len[i], x - 3.6f + sway, y + len[i] - 2).Shade(i % 4 == 3 ? Bandage.Darker(0.1f) : Bandage, 0.3f, true); }
        }, 50);
        Prop("hurt_basin", -24, -24, 24, 12, c =>
        {
            c.Blob(-19, -8, 19, -8, 15, 6, 8, 9, -8, 9, -15, 6).Shade(Wood, 0.6f, true); c.Stroke(2.4f, 2.4f, -17, 1, 0, 4, 17, 1).Within().Fill(OldWood.Dark);
            c.Oval(0, -8, 18, 5.6f).Shade(Ramp.Of(0x86AEB8), 0.4f, true); c.Poly(6, -14, 17, -12, 21, 2, 13, 4, 9, -6).Shade(Bandage, 0.4f, true);
        }, 22);
        Item("charm_lastroll", c => { c.Poly(8, 6, 44, 12, 46, 30, 6, 34).Shade(Bandage.Darker(0.08f), 0.4f); c.Oval(-6, 2, 34, 34).Shade(Bandage, 0.7f, true); foreach (float r in new[] { 25f, 17f, 9f }) c.Stroke(2.4f, 2.4f, Arc(-6, 2, r, r, 0, 330)).Fill(Bandage.Dark); });
        Item("ring_splint", c => { c.Stroke(12, 12, Arc(0, 6, 31, 31, 0, 355)).Shade(Ramp.Of(0xC8B86A), 0.7f); foreach (int a in new[] { 60, 180, 300 }) { double t = a * Math.PI / 180; c.Oval(31 * (float)Math.Cos(t), 6 + 31 * (float)Math.Sin(t), 7, 7).Shade(Ramp.Of(0xA8964A), 0.5f); } c.Stroke(5, 5, -12, -30, 14, -22).Shade(Bandage, 0.3f); c.Stroke(5, 5, -14, -22, 12, -14).Shade(Bandage, 0.3f); });
        Item("belt_fortyknots", c => { c.Blob(-46, -8, 0, -16, 46, -8, 46, 12, 0, 6, -46, 12).Shade(Ramp.Of(0x5E5148), 0.6f); for (int i = 0; i < 9; i++) { float x = -40 + i * 10, y = -1 - 5 * (float)Math.Sin(Math.PI * i / 8); c.Oval(x, y, 4.2f, 5).Shade(Bandage, 0.6f); } });
    }

    /// <summary>All the things, or the tent as anybody sees it who walks by.</summary>
    static void HurtScene(string what, string file)
    {
        Everything();
        Look healer = Wardrobe.Of(HurtDef.Dresser).Look, me = Wardrobe.Self("sex.male", "face.gentle", "skin_tone.fair", "hair.topknot", "build.even", "outer.ferry_short");
        if (what == "things")
        {
            PixelCanvas t = Paper(560, 330, 0xFF6E8A62); int x = 8, y = 8, row = 0;
            foreach (var kv in made) { if (!kv.Key.StartsWith("hurt_") && Array.IndexOf(new[] { "item_charm_lastroll", "item_ring_splint", "item_belt_fortyknots" }, kv.Key) < 0) continue; if (x + kv.Value.C.W > 550) { x = 8; y += row + 8; row = 0; } Lay(t, kv.Value.C, x, y); x += kv.Value.C.W + 10; row = Math.Max(row, kv.Value.C.H); }
            Look hurt = me; hurt.Bands = Bands.ArmL | Bands.Leg; Look other = me; other.Bands = Bands.Waist | Bands.ArmR; Look geared = me; geared.Belt = "belt.fortyknots"; geared.Charm = "charm.lastroll"; geared.Ring = "ring.splint";
            foreach (Look l in new[] { healer, hurt, other, geared }) foreach (Facing way in new[] { Facing.Front, Facing.Right }) { PixelCanvas b = Person(l, new Pose { Facing = way, Time = 2.3f }); if (x + 80 > 550) { x = 8; y += row + 10; row = 0; } Lay(t, b, x, y); x += b.W + 4; row = Math.Max(row, b.H); }
            Png(file, t.Px, t.W, t.H, 3); return;
        }
        const int W = 480, H = 270; PixelCanvas s = Paper(W, H, 0xFF7E9A66);
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float n = Noise(x / 34f, y / 22f, 41) + (Noise(x / 7f, y / 5f, 42) - 0.5f) * 0.4f, road = Math.Abs(y - 246 - 6 * (float)Math.Sin(x / 80f)) + (Noise(x / 9f, y / 6f, 7) - 0.5f) * 14; s.Put(x, y, road < 17 ? (n > 0.55f ? 0xFFC4A878 : 0xFFB89A6A) : n > 0.62f ? 0xFF8CA870 : n > 0.4f ? 0xFF7E9A66 : 0xFF708C5C); }
        void Put(string n, float x, float y) { Art p = made[n]; Lay(s, p.C, (int)(x - p.X), (int)(y - p.Y)); }
        void Who(Look k, float x, float y, Pose p) { p.Time = 2.3f; PixelCanvas c = Person(k, p); Put("shadow", x, y); Lay(s, c, (int)(x - c.OriginX), (int)(y - c.OriginY)); }
        Put("wild_tree_1", 40, 118); Put("wild_tree", 448, 112);
        const float cx = 236, cy = 128, u = 42;
        Put("hurt_tent", cx, cy - 0.75f * u); Put("hurt_pole", cx - 3.1f * u, cy - 0.5f * u); Put("hurt_line", cx + 3.2f * u, cy - 0.7f * u);
        Who(healer, cx + u, cy + 0.15f * u, new Pose { Facing = Facing.Front }); Put("hurt_basin", cx + 1.75f * u, cy + 0.05f * u);
        string[] lie = { "road.porter", "road.granny", "road.monk" }; Bands[] tied = { Bands.Leg, Bands.ArmL, Bands.None };
        for (int i = 0; i < 3; i++) { float x = cx + (-2.1f + 2.1f * i) * u, y = cy + (i == 1 ? 1.9f : 1.5f) * u; Put("hurt_mat", x, y); Look k = Wardrobe.Wayfarer(lie[i]); k.Pole = k.Hat = k.Scabbard = false; k.Pack = null; k.Weapon = null; k.Bands = tied[i]; Who(k, x, y, new Pose { Facing = Facing.Front, Seated = true }); }
        me.Bands = Bands.ArmL | Bands.Leg; Who(me, 402, 236, new Pose { Facing = Facing.Left });
        Png(file, s.Px, W, H, 2);
    }
}
