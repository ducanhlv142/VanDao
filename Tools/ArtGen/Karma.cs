using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>What people on the road have with them, and what can be brought home from there.</summary>
static partial class ArtGen
{
    static void KarmaArt() { KarmaProps(); KarmaItems(); }

    static void KarmaProps()
    {
        Ramp clay = Ramp.Of(0xB86E4E), cloth = Ramp.Of(0x8E7AA0), wicker = Ramp.Of(0xB08A54), board = Ramp.Of(0x9A7450), stone = Ramp.Of(0xB8B0A8), red = Ramp.Of(0xC83A40), iris = Ramp.Of(0x8C7EC4);
        Prop("road_mat", -84, -26, 84, 26, c =>
        {
            c.Poly(-80, -20, 78, -22, 82, 19, -82, 21).Shade(Ramp.Of(0xC8A868), 0.2f, true); for (int i = 0; i < 9; i++) c.Stroke(1.4f, 1.4f, -78, -16 + i * 4.4f, 79, -17 + i * 4.4f).Within().Fill(i % 2 == 0 ? 0xFFA88848 : 0xFFDCC088);
            foreach (int m in new[] { -1, 1 }) c.Stroke(5, 5, m * 76, -20, m * 79, 19).Fill(0xFF8A3A3A);
        }, 0);
        Prop("road_bowl", -17, -19, 17, 9, c => { c.Blob(-15, 3, -11, -9, 0, -15, 11, -9, 15, 3, 0, 7).Shade(clay, 0.7f, true); c.Stroke(2, 2, Arc(0, 1, 14, 5, 10, 170)).Fill(clay.Dark); c.Box(-4, -18, 8, 5).Shade(clay, 0.3f, true); c.Stroke(1.6f, 1.6f, -10, -4, 10, -4).Within().Fill(0xFFF0D8B0); }, 0);
        Prop("road_pebble", -8, -7, 8, 7, c => { c.Oval(0, 0, 6, 5).Shade(Ramp.Of(0xF4F0E8), 0.6f, true); c.Dot(-2, -2, 0xFFFFFFFF); }, 0);
        Prop("road_sign", -34, -66, 34, 8, c =>
        {
            c.Poly(-5, 4, 5, 4, 4, -40, -4, -40).Shade(board, 0.2f, true); c.Set(0, 0, -5); c.Poly(-30, -60, 30, -62, 31, -22, -29, -20).Shade(board, 0.3f, true);
            for (int i = 0; i < 4; i++) c.Stroke(2, 2, 20 - i * 13, -54, 20 - i * 13 + i % 2, -30 - i * 4 % 9).Fill(0xFF3A3040); c.Dot(-26, -56, 0xFF5A4434);
        }, 26);
        Prop("road_parcel", -26, -34, 26, 8, c =>
        {
            c.Blob(-22, 4, -24, -14, -10, -24, 10, -24, 24, -14, 22, 4, 0, 6).Shade(cloth, 0.6f, true); c.Stroke(2.4f, 2.4f, -22, -10, 0, -6, 22, -10).Within().Fill(cloth.Dark); c.Blob(-8, -21, -12, -32, -2, -26, 6, -33, 8, -21).Shade(cloth, 0.4f, true);
            c.Box(-9, -14, 14, 9).Fill(0xFFF0E4C8); c.Stroke(1.4f, 1.4f, -6, -10, 2, -10).Fill(0xFF4A4050);
        }, 24);
        void Baskets(string name, int fruit) => Prop(name, -66, -34, 66, 16, c =>
        {
            var r = new Random(77);
            foreach (int m in new[] { -1, 1 })
            {
                c.Blob(m * 40 - 24, -14, m * 40 - 18, 10, m * 40, 13, m * 40 + 18, 10, m * 40 + 24, -14).Shade(wicker, 0.6f, true); for (int i = 0; i < 4; i++) c.Stroke(1.4f, 1.4f, m * 40 - 21 + i, -8 + i * 5, m * 40 + 21 - i, -8 + i * 5).Within().Fill(wicker.Dark);
                c.Oval(m * 40, -14, 24, 8).Shade(wicker.Darker(0.3f), 0.2f, true);
                for (int i = 0; i < (m < 0 ? (fruit + 1) / 2 : fruit / 2); i++) { float x = m * 40 - 11 + i % 3 * 11, y = -18 - i / 3 * 8; c.Oval(x, y, 7, 6.6f).Shade(red, 0.8f, true); c.Poly(x - 5, y + 1, x + 5, y + 1, x + 4, y + 6, x - 4, y + 6).Fill(0xFFF0E4C8); c.Stroke(1.6f, 1.6f, x, y - 6, x + 2, y - 10).Fill(0xFF4E7A44); }
            }
            c.Stroke(4, 4, -60, 13, 0, 9, 62, 14).Shade(board, 0.4f, true);
        }, 58);
        Baskets("road_baskets", 7); Baskets("road_baskets_empty", 0); Baskets("road_baskets_last", 1);
        Prop("road_tea", -40, -62, 40, 12, c =>
        {
            c.Box(-32, -24, 64, 6).Shade(board, 0.2f, true); foreach (int m in new[] { -1, 1 }) c.Poly(m * 28 - 3, -18, m * 28 + 3, -18, m * 28 + 3, 8, m * 28 - 3, 8).Shade(board, 0.1f, true);
            c.Blob(-20, -25, -23, -38, -10, -46, 4, -38, 2, -25).Shade(clay, 0.7f, true); c.Stroke(4, 3, 1, -34, 12, -42).Shade(clay, 0.3f, true); c.Stroke(3, 3, Arc(-10, -46, 10, 9, 190, 350)).Fill(clay.Dark);
            foreach (int i in new[] { 0, 1 }) c.Blob(14 + i * 11, -30, 15 + i * 11, -24, 21 + i * 11, -24, 22 + i * 11, -30).Shade(Ramp.Of(0xE8E4D8), 0.3f, true); foreach (int i in new[] { 0, 1 }) c.Stroke(1.6f, 1, -14 + i * 7, -50, -17 + i * 8, -55, -12 + i * 7, -60).Fill(0x90FFFFFF);
        }, 34);
        Prop("road_mound", -48, -70, 48, 12, c =>
        {
            c.Blob(-44, 6, -34, -14, -8, -24, 18, -22, 38, -10, 44, 6, 0, 10).Shade(Ramp.Of(0x9A7456), 0.6f, true); var r = new Random(41); for (int i = 0; i < 26; i++) c.Dot(r.Next(-32, 32), r.Next(-14, 6), i % 3 == 0 ? 0xFF6E5040u : 0xFFBE9874);
            c.Poly(-4, -18, 4, -18, 3, -64, 0, -68, -3, -64).Shade(board, 0.5f, true); c.Stroke(4, 4, -10, -30, 10, -30).Shade(board, 0.2f, true); for (int i = 0; i < 3; i++) c.Stroke(1.2f, 1.2f, -1.6f, -58 + i * 8, 1.6f, -55 + i * 8).Fill(0xFF4A3830);
            c.Stroke(1.4f, 1, 22, -16, 25, -28).Fill(0xFF6A5A4A); c.Dot(25, -29, 0xFFFFA860);
        }, 42);
        Prop("road_shrine", -38, -86, 38, 12, c =>
        {
            c.Box(-28, -10, 56, 16).Shade(stone, 0.3f, true); c.Box(-22, -52, 44, 42).Shade(board, 0.2f, true); c.Box(-15, -46, 30, 36).Fill(0xFF2E2438); c.Poly(-36, -50, 0, -80, 36, -50, 28, -47, -28, -47).Shade(red, 0.4f, true);
            c.Blob(-9, -11, -10, -26, -4, -32, 4, -32, 10, -26, 9, -11).Shade(Ramp.Of(0x4F6FA6), 0.4f, true); c.Oval(0, -37, 5, 5.6f).Fill(0xFFF0C8A4); c.Oval(0, -41, 5.4f, 3.4f).Fill(0xFF34304A); c.Stroke(2.6f, 2.6f, 5, -30, 10, -22, 2, -20).Fill(0xFFF4EEE0); c.Stroke(1.6f, 1.6f, -11, -34, -11, -12).Fill(0xFFD0D8E4);
            foreach (int m in new[] { -1, 0, 1 }) { c.Stroke(1.2f, 1.2f, m * 4, -4, m * 5, -15).Fill(0xFF8A3A3A); c.Dot(m * 5, -16, 0xFFFFB060); } foreach (int m in new[] { -1, 1 }) c.Oval(m * 18, -5, 4, 5).Fill(0xFFF8F0E0);
        }, 34);
        Prop("road_umbrella", -56, -46, 56, 40, c =>
        {
            c.Stroke(3, 3, 0, -36, 0, 36).Shade(board, 0.3f, true); c.Blob(-52, 2, -38, -20, 0, -38, 38, -20, 52, 2, 30, -4, 0, 0, -30, -4).Shade(iris, 0.6f, true);
            foreach (float x in new[] { -30f, -15f, 0f, 15f, 30f }) c.Stroke(1.4f, 1.4f, x * 0.1f, -36, x, -2).Within().Fill(iris.Dark); c.Stroke(2.4f, 2.4f, -46, -4, -26, -13, 0, -17, 26, -13, 46, -4).Within().Fill(0xFFDCD6F4); c.Dot(0, -40, 0xFFE8D8A0);
        }, 0);
        Prop("road_mote", -17, -20, 17, 17, c => { c.Blob(-12, 4, -9, -9, -2, -17, 4, -8, 12, -6, 12, 6, 0, 13).Fill(0xFF3A1C4E); c.Oval(0, 1, 8, 8).Fill(0xFF8A2A5E); c.Oval(-0.5f, 1, 4.4f, 4.4f).Fill(0xFFFF7A8A); c.Dot(-2, -1, 0xFFFFE8E0); }, 0, "unlit", true, c => Halo(c, 0, 0, 22, 0xE05A90));
    }

    static void KarmaItems()
    {
        Ramp iris = Ramp.Of(0x8C7EC4), paper = Ramp.Of(0xEADCB8), red = Ramp.Of(0xB83A3E);
        Item("charm_pebble", c => { c.Blob(-44, 34, -38, -4, -8, -20, 26, -8, 44, 34, 0, 44).Shade(Ramp.Of(0xC8503C), 0.6f); c.Stroke(4, 4, -38, 30, 0, 38, 38, 30).Within().Fill(0xF0C050); c.Oval(-2, -20, 21, 17).Shade(Ramp.Of(0xF4F0E8), 1.1f, false, 0.36f, 0.66f, true); });
        Item("charm_incense", c => { c.Set(0, 0, 24); c.Stroke(5, 5, 0, -46, 0, -4).Shade(Ramp.Of(0x8A3E34), 0.4f); c.Stroke(5, 5, 3, -6, 5, 44).Shade(Ramp.Of(0x8A3E34), 0.4f); for (int i = 0; i < 4; i++) c.Stroke(3, 3, -7, -9 + i * 5, 10, -5 + i * 5).Fill(0xF4E8C8); c.Oval(0, -46, 5, 5).Fill(0xFFB060); c.Reset(); foreach (int i in new[] { 0, 1, 2 }) c.Oval(26 + i * 5 % 7, -40 + i * 11, 3.4f - i * 0.7f, 3.4f - i * 0.7f).Fill(0xD8E0E4); c.Blob(-34, 44, -28, 26, 2, 24, 14, 44).Shade(red, 0.4f); });
        Item("charm_umbrella", c => { c.Set(0, 0, 38); c.Stroke(5, 5, 0, -52, 0, 50).Shade(Wood, 0.4f); c.Blob(-7, -38, 7, -38, 15, 24, 8, 32, -8, 32, -15, 24).Shade(iris, 0.8f); foreach (float x in new[] { -5f, 0f, 5f }) c.Stroke(1.6f, 1.6f, x * 0.4f, -36, x * 1.5f, 28).Within().Fill(iris.Dark); c.Stroke(4, 4, -13, 6, 13, 6).Fill(0xF0E0B8); });
        Item("charm_ledger", c => { c.Set(0, 0, -8); c.Poly(-30, -46, 28, -46, 32, 36, 20, 45, -28, 42).Shade(paper, 0.4f); c.Poly(32, 36, 20, 45, 19, 34).Fill(paper.Dark); int[] ink = { 0x3A3452, 0xA83A40, 0x3E6E5A, 0x6A4A7A, 0x8A5A30, 0x2E5A8A, 0x5A5A5A, 0xA8703A, 0x3A3452 }; for (int i = 0; i < 9; i++) c.Stroke(2.6f, 2, -21 + i % 2 * 2, -36 + i * 8.4f, 8 + i * 5 % 14, -37 + i * 8.4f + i % 3).Fill(ink[i]); });
    }

    /// <summary>People: everyone who can be met. Things: what they carry. Guard, cups: how it is played, on the grass of the plain.</summary>
    static void KarmaScene(string what, string file)
    {
        Everything();
        string[] looks = { "disciple", "senior", "trickster", "hermit", "granny", "bandit", "brute", "elder", "fruitman", "kid", "widow", "girl", "master", "plain", "talisman", "spear", "umbrella", "courier", "porter", "monk", "runner" };
        if (what == "people")
        {
            const int cols = 7; PixelCanvas p = Paper(cols * 92, 6 * 104, 0xFF6E8A62);
            for (int i = 0; i < looks.Length; i++) for (int k = 0; k < 2; k++) { Look l = Wardrobe.Wayfarer("road." + looks[i]); PixelCanvas b = Person(l, new Pose { Facing = k == 0 ? Facing.Front : Facing.Right, Time = 2.3f, HasBlade = l.Weapon != null, BladeAngle = Puppet.RestAngle(k == 0 ? Facing.Front : Facing.Right) }); Lay(p, b, i % cols * 92 + 46 - (int)b.OriginX, i / cols * 208 + 94 + k * 104 - (int)b.OriginY); }
            Png(file, p.Px, p.W, p.H, 2); return;
        }
        if (what == "things") { PixelCanvas t = Paper(620, 300, 0xFF6E8A62); int x = 8, y = 8, row = 0; foreach (var kv in made) { if (!kv.Key.StartsWith("road_") && Array.IndexOf(new[] { "item_charm_pebble", "item_charm_incense", "item_charm_umbrella", "item_charm_ledger" }, kv.Key) < 0) continue; if (x + kv.Value.C.W > 610) { x = 8; y += row + 8; row = 0; } Lay(t, kv.Value.C, x, y); x += kv.Value.C.W + 10; row = Math.Max(row, kv.Value.C.H); } Png(file, t.Px, t.W, t.H, 3); return; }
        const int W = 640, H = 300; PixelCanvas s = Paper(W, H, 0xFF7E9A66); var r = new Random(5);
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float n = Noise(x / 34f, y / 22f, 77) + (Noise(x / 7f, y / 5f, 78) - 0.5f) * 0.4f; s.Put(x, y, n > 0.62f ? 0xFF8AA870 : n < 0.36f ? 0xFF6E8A5C : 0xFF7E9A66); float road = Math.Abs(y - 196 - (float)Math.Sin(x / 90f) * 14); if (road < 46 + (n - 0.5f) * 14) s.Put(x, y, n > 0.6f ? 0xFFC8AC80 : n < 0.38f ? 0xFFAE9068 : 0xFFBC9E74); }
        void Put(string n, float x, float y) { Art p = made[n]; Lay(s, p.C, (int)(x - p.X), (int)(y - p.Y)); }
        void Who(Look k, float x, float y, Pose p) { p.Time = 2.3f; if (k.Weapon != null && !p.Seated) { p.HasBlade = true; if (p.BladeAngle == 0) p.BladeAngle = Puppet.RestAngle(p.Facing); } PixelCanvas c = Person(k, p); Put("shadow", x, y); Lay(s, c, (int)(x - c.OriginX), (int)(y - c.OriginY)); }
        Look me = Wardrobe.Self("sex.female", "face.gentle", "skin_tone.fair", "hair.half_up", "build.even", "outer.wide_sleeve"), him = Wardrobe.Wayfarer("road.hermit"), dealer = Wardrobe.Wayfarer("road.trickster");
        Put("wild_tree_1", 90, 118); Put("wild_tree", 560, 110);
        Who(him, 180, 198, new Pose { Facing = Facing.Front, Seated = true }); Put("road_sign", 222, 202); Put("road_parcel", 148, 194);
        foreach (var (x, y) in new[] { (96f, 150f), (270f, 226f), (118f, 246f), (244f, 128f) }) Put("road_mote", x, y);
        Who(me, 262, 180, new Pose { Facing = Facing.Right, HasBlade = true, Reaching = true, BladeAngle = -0.5f });
        Who(dealer, 440, 180, new Pose { Facing = Facing.Front, Seated = true, Tending = true }); Put("road_mat", 440, 220); for (int i = 0; i < 3; i++) Put("road_bowl", 406 + i * 34, 220 - (i == 1 ? 14 : 0)); Put("road_pebble", 440, 224);
        Who(Wardrobe.Wayfarer("road.kid"), 520, 236, new Pose { Facing = Facing.Left });
        Png(file, s.Px, W, H, 2);
    }
}
