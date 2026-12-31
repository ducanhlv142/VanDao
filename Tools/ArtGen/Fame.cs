using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The notice boards, what is pasted on them, two ducks who listen, and what comes of a name.</summary>
static partial class ArtGen
{
    static readonly Ramp Sheet = Ramp.Of(0xEFE4C6), OldSheet = Ramp.Of(0xB89A68);

    static void FameArt()
    {
        void Writing(PixelCanvas c, float x, float y, float w, int rows, uint ink) { for (int i = 0; i < rows; i++) c.Stroke(1.6f, 1.6f, x, y + i * 5, x + w * (i == rows - 1 ? 0.6f : 1), y + i * 5 - 0.6f).Fill(ink); }
        // A face as somebody drew it who was told about it.
        void Face(PixelCanvas c, float x, float y, uint ink, bool hat)
        {
            c.Stroke(1.8f, 1.8f, x - 6, y - 5, x - 6, y + 3, x, y + 8, x + 6, y + 3, x + 6, y - 5).Fill(ink);
            c.Stroke(1.8f, 1.8f, x - 4, y - 1, x - 2, y - 1).Fill(ink); c.Stroke(1.8f, 1.8f, x + 2, y - 1, x + 4, y - 1).Fill(ink); c.Stroke(1.4f, 1.4f, x - 2, y + 4, x + 2, y + 4).Fill(ink);
            if (hat) c.Poly(x - 12, y - 5, x, y - 13, x + 12, y - 5).Fill(ink); else c.Blob(x - 7, y - 4, x - 5, y - 11, x + 4, y - 12, x + 8, y - 4, x, y - 7).Fill(ink);
        }
        Prop("poster_board", -58, -104, 58, 12, c =>
        {
            c.Box(-46, -78, 9, 86).Shade(OldWood, 0.4f, true); c.Box(37, -78, 9, 86).Shade(OldWood, 0.4f, true);
            for (int i = 0; i < 4; i++) c.Box(-44, -76 + i * 13, 88, 13).Shade(i % 2 == 0 ? Wood : Wood.Darker(0.12f), 0.3f, true);
            c.Poly(-54, -76, -44, -92, 44, -92, 54, -76).Shade(OldWood, 0.5f, true); for (int i = 0; i < 7; i++) c.Stroke(1.6f, 1.6f, -40 + i * 13, -91, -44 + i * 14.6f, -77).Within().Fill(OldWood.Dark);
            c.Poly(-32, -70, -16, -71, -15, -54, -33, -53).Shade(OldSheet, 0.2f); Writing(c, -29, -66, 10, 3, 0xFF7A6248); // somebody's buffalo
            c.Poly(18, -40, 34, -41, 35, -27, 19, -26).Shade(OldSheet.Darker(0.15f), 0.2f); Writing(c, 21, -37, 10, 2, 0xFF6A5440);
            c.Box(-12, -20, 24, 15).Shade(OldWood, 0.4f, true); c.Box(-6, -17, 12, 2).Fill(0xFF241C22); Mossy(c, -41, 2, 9, 8, 5); // a box for coins
        }, 44);
        Prop("poster_old", -58, -104, 58, 12, c => { c.Poly(-10, -52, 12, -53, 13, -26, 8, -28, 4, -25, -11, -26).Shade(OldSheet.Darker(0.05f), 0.2f); Face(c, 1, -41, 0xFF7A4A38, false); c.Dot(-2, -42, 0xFFB03A30); c.Dot(4, -42, 0xFFB03A30); }, 0, "lit", false);
        Prop("poster_sheet_0", -58, -104, 58, 12, c => { c.Poly(-36, -50, -14, -52, -13, -24, -35, -23).Shade(Sheet, 0.2f); Face(c, -24, -38, 0xFF2E2838, true); Writing(c, -33, -28, 15, 1, 0xFF5A4E48); c.Box(-20, -30, 5, 5).Fill(0xFFC23A3A); }, 0, "lit", false);
        Prop("poster_sheet_1", -58, -104, 58, 12, c => { c.Poly(13, -72, 35, -70, 34, -43, 12, -44).Shade(Sheet, 0.2f); Face(c, 24, -59, 0xFF2E2838, false); Writing(c, 16, -48, 14, 1, 0xFF5A4E48); c.Box(27, -51, 5, 5).Fill(0xFFC23A3A); }, 0, "lit", false);
        Prop("poster_note", -58, -104, 58, 12, c => { c.Poly(-8, -74, 9, -72, 7, -57, -10, -59).Shade(Ramp.Of(0xF8F4E4), 0.2f); Writing(c, -5, -69, 9, 2, 0xFF4A5A8A); c.Oval(0, -73, 1.8f, 1.8f).Fill(0xFFE8A040); }, 0, "lit", false);
        void Duck(PixelCanvas c, float x, float y, float way, Ramp down)
        {
            c.Blob(x - 13 * way, y - 6, x - 6 * way, y - 13, x + 7 * way, y - 11, x + 10 * way, y - 3, x + 4 * way, y + 4, x - 8 * way, y + 3).Shade(down, 0.6f, true); c.Stroke(5, 4.4f, x + 7 * way, y - 8, x + 8 * way, y - 19).Shade(down, 0.4f, true); c.Oval(x + 9 * way, y - 22, 5, 4.6f).Shade(down, 0.5f, true);
            c.Stroke(3.4f, 2.6f, x + 13 * way, y - 21, x + 18 * way, y - 20).Fill(0xFFE8963A); c.Dot(x + 10 * way, y - 23, 0xFF241C22); c.Stroke(1.8f, 1.8f, x - 7 * way, y - 6, x + 3 * way, y - 5).Within().Fill(down.Dark);
        }
        Prop("fame_ducks", -44, -32, 44, 12, c => { Duck(c, -24, 0, 1, Ramp.Of(0xF0EADC)); Duck(c, 25, 4, -1, Ramp.Of(0xB89468)); }, 30);
        Prop("fame_resin", -26, -36, 30, 12, c => { c.Blob(-15, -16, 15, -16, 13, 4, 7, 8, -7, 8, -13, 4).Shade(Iron.Darker(0.3f), 0.6f, true); c.Oval(0, -16, 14, 4.6f).Shade(Ramp.Of(0xC87A2A), 0.5f, true); c.Stroke(3, 3, 5, -16, 16, -32).Shade(Wood, 0.3f, true); c.Stroke(5, 3, 4, -17, 1, -12).Fill(0xFFE8B45A); c.Box(16, -2, 11, 9).Shade(Sheet, 0.2f, true); }, 22);
        Item("charm_blanksheet", c => { c.Poly(-28, -38, 26, -44, 32, 36, -24, 42).Shade(Ramp.Of(0xF4EEDC), 0.5f); c.Stroke(2, 2, -26, -8, 29, -13).Within().Fill(0xFFD0C4A4); c.Stroke(2, 2, 1, -41, 5, 39).Within().Fill(0xFFD0C4A4); c.Poly(26, -44, 31, 8, 12, -42).Within().Fill(0xFFB89A68); c.Oval(-1, -36, 4, 4).Fill(0xFF8A6A48); });
        Item("ring_halfname", c => { c.Stroke(11, 11, Arc(0, 4, 32, 32, 100, 280, 0, 18)).Shade(Ramp.Of(0xC88A4A), 0.8f); c.Stroke(3, 3, Arc(0, 4, 32, 32, 150, 220)).Fill(0xFFF8D8A0); foreach (var (x, y) in new[] { (-6f, 35f), (6f, -28f) }) c.Oval(x, y, 4, 6).Shade(Ramp.Of(0x8A5A34), 0.4f); c.Stroke(2.4f, 2.4f, -29, 0, -36, 6).Fill(0xFF6A4028); c.Stroke(2.4f, 2.4f, -30, 8, -36, 12).Fill(0xFF6A4028); });
        Item("belt_ownname", c => { c.Blob(-46, -10, 0, -20, 46, -10, 46, 12, 0, 4, -46, 12).Shade(Ramp.Of(0x4A6A7E), 0.7f); for (int i = 0; i < 4; i++) { float x = -28 + i * 18, y = -3 - (i == 1 || i == 2 ? 4 : 0); c.Stroke(2.6f, 2.6f, x - 6, y - 4, x + 6, y - 5).Within().Fill(0xFFF0D8A0); c.Stroke(2.6f, 2.6f, x, y - 8, x - 1, y + 8).Within().Fill(0xFFF0D8A0); if (i % 2 == 0) c.Stroke(2.6f, 2.6f, x - 6, y + 4, x + 6, y + 3).Within().Fill(0xFFF0D8A0); } c.Stroke(4, 3, 36, 8, 40, 26, 34, 40).Shade(Ramp.Of(0xF0D8A0), 0.4f); });
    }

    /// <summary>All the things, or a stretch of road with nothing in it that gives a story away.</summary>
    static void FameScene(string what, string file)
    {
        Everything();
        Look me = Wardrobe.Self("sex.female", "face.gentle", "skin_tone.fair", "hair.half_up", "build.even", "outer.wide_sleeve"), teller = Wardrobe.Of(FameDef.Teller).Look, twin = Wardrobe.Of(FameDef.Namesake).Look, hunter = Wardrobe.Wayfarer(FameDef.Hunter), challenger = Wardrobe.Wayfarer(FameDef.Challenger);
        if (what == "things")
        {
            PixelCanvas t = Paper(560, 330, 0xFF6E8A62); int x = 8, y = 8, row = 0; string[] mine = { "item_charm_blanksheet", "item_ring_halfname", "item_belt_ownname" };
            foreach (var kv in made) { if (!kv.Key.StartsWith("poster_") && !kv.Key.StartsWith("fame_") && Array.IndexOf(mine, kv.Key) < 0) continue; if (x + kv.Value.C.W > 550) { x = 8; y += row + 8; row = 0; } Lay(t, kv.Value.C, x, y); x += kv.Value.C.W + 10; row = Math.Max(row, kv.Value.C.H); }
            foreach (Look l in new[] { teller, twin, hunter, challenger }) foreach (Facing way in new[] { Facing.Front, Facing.Right }) { PixelCanvas b = Person(l, new Pose { Facing = way, Time = 2.3f }); if (x + 80 > 550) { x = 8; y += row + 10; row = 0; } Lay(t, b, x, y); x += 84; row = 110; }
            Png(file, t.Px, t.W, t.H, 3); return;
        }
        const int W = 480, H = 270; PixelCanvas s = Paper(W, H, 0xFF7E9A66);
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float n = Noise(x / 34f, y / 22f, 41) + (Noise(x / 7f, y / 5f, 42) - 0.5f) * 0.4f, road = Math.Abs(y - 214 - 9 * (float)Math.Sin(x / 80f)) + (Noise(x / 9f, y / 6f, 7) - 0.5f) * 16; s.Put(x, y, road < 26 ? n > 0.55f ? 0xFFC8AE80 : 0xFFBCA072 : n > 0.62f ? 0xFF8AA870 : n < 0.36f ? 0xFF6E8A5C : 0xFF7E9A66); }
        void Put(string n, float x, float y) { Art p = made[n]; Lay(s, p.C, (int)(x - p.X), (int)(y - p.Y)); }
        void Who(Look k, float x, float y, Pose p) { p.Time = 2.3f; PixelCanvas c = Person(k, p); Put("shadow", x, y); Lay(s, c, (int)(x - c.OriginX), (int)(y - c.OriginY)); }
        Put("wild_tree_1", 52, 128); Put("wild_tree", 438, 120);
        foreach (string n in new[] { "poster_board", "poster_old", "poster_sheet_0" }) Put(n, 196, 158);
        Who(teller, 312, 150, new Pose { Facing = Facing.Front, Reaching = true }); Put("fame_ducks", 316, 192);
        Who(me, 238, 208, new Pose { Facing = Facing.Back }); Who(hunter, 82, 220, new Pose { Facing = Facing.Right }); Who(Wardrobe.Wayfarer("road.granny"), 414, 214, new Pose { Facing = Facing.Left });
        Png(file, s.Px, W, H, 2);
    }
}
