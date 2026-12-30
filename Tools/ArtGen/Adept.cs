using System;
using VanDao;

/// <summary>What those who cultivate throw and call up, one hand for each element, and the signs of their realm.</summary>
static partial class ArtGen
{
    static readonly string[] ElementNames = { "wood", "fire", "earth", "metal", "water" };

    static void AdeptArt()
    {
        // What flies points to the right and is turned by the game.
        Prop("adept_shot_wood", -34, -20, 34, 20, c => { c.Poly(-26, 0, -8, -13, 14, -10, 30, 0, 12, 10, -8, 12).Shade(Green, 0.7f); c.Stroke(2.4f, 1.6f, -30, 0, 24, 0).Within().Fill(0xE8FFB0); foreach (float x in new[] { -8f, 4f }) { c.Stroke(1.6f, 1.6f, x, 0, x + 8, -7).Within().Fill(Green.Lite); c.Stroke(1.6f, 1.6f, x, 0, x + 8, 7).Within().Fill(Green.Dark); } }, 0, "unlit", true, c => Halo(c, 0, 0, 24, 0x7ADC6A));
        Prop("adept_shot_fire", -46, -24, 32, 24, c => { c.Blob(28, 0, 16, -15, -4, -13, -40, -3, -18, 2, -34, 10, -4, 14, 16, 15).Shade(Flame, 0.6f); c.Blob(22, 0, 12, -9, -4, -7, -20, 0, -4, 8, 12, 9).Within().Fill(0xFFC85A); c.Oval(10, 0, 8, 6).Within().Fill(0xFFFBE0); }, 0, "unlit", false, c => Halo(c, 6, 0, 26, 0xFF7A2A));
        Prop("adept_shot_earth", -28, -26, 30, 26, c => { c.Poly(-22, -6, -8, -20, 14, -18, 25, -2, 16, 17, -10, 19, -23, 8).Shade(Stone, 0.8f, true); c.Stroke(2, 2, -10, -12, 0, 0, -6, 14).Within().Fill(Stone.Line); c.Stroke(2, 2, 0, 0, 16, 4).Within().Fill(Stone.Line); }, 0, "lit");
        Prop("adept_shot_metal", -42, -14, 46, 14, c => { c.Poly(-6, -4, 30, -5, 44, 0, 30, 5, -6, 4).Fill(0xF4F8FF); c.Stroke(1.8f, 1.8f, -4, 1.4f, 38, 1).Within().Fill(0x90A8CC); c.Stroke(4, 4, -9, -10, -9, 10).Shade(Ramp.Of(0xD8B060), 0.4f); c.Stroke(5, 4, -12, 0, -30, 0).Shade(Ramp.Of(0x7A4A5A), 0.4f); c.Oval(-33, 0, 4, 4).Fill(0xE8C878); }, 0, "unlit", true, c => Halo(c, 16, 0, 26, 0xC8DCFF));
        Prop("adept_shot_water", -30, -42, 32, 42, c => { c.Blob(-8, -36, 14, -24, 26, 0, 14, 24, -8, 36, 6, 14, 8, 0, 6, -14).Shade(Tidewater, 0.6f); c.Stroke(4, 3, -4, -32, 14, -20, 22, 0, 14, 20, -4, 32).Within().Fill(0xE4F8FF); foreach (var (x, y) in new[] { (-16f, -18f), (-20f, 4f), (-14f, 22f) }) c.Oval(x, y, 3, 3).Fill(0xD0F0FF); }, 0, "unlit", false, c => Halo(c, 6, 0, 30, 0x5AA8F0));

        // What comes down or up on marked ground, for a blink.
        Prop("adept_fall_wood", -52, -104, 52, 20, c => { foreach (var (x, h, b) in new[] { (-32f, 52f, 14f), (-10f, 92f, 8f), (14f, 78f, -10f), (34f, 48f, -16f) }) c.Poly(x - 9, 10, x + b * 0.5f - 4, -h * 0.6f, x + b, -h, x + b * 0.4f + 6, -h * 0.55f, x + 9, 10).Shade(Bark, 0.7f, true); foreach (var (x, y) in new[] { (-20f, -40f), (4f, -70f), (18f, -44f) }) c.Poly(x, y, x + 13, y - 8, x + 5, y + 3).Fill(Green.Lite); c.Stroke(7, 5, -44, 10, 0, 16, 44, 9).Shade(Loam, 0.5f, true); });
        Prop("adept_fall_fire", -46, -128, 46, 20, c => { c.Blob(-34, 12, -30, -30, -14, -58, -18, -90, 2, -122, 10, -84, 26, -56, 32, -22, 35, 12).Shade(Flame, 0.7f); c.Blob(-20, 12, -18, -20, -4, -56, 4, -86, 14, -46, 20, -12, 20, 12).Fill(0xFFC04A); c.Blob(-9, 12, -8, -14, 2, -46, 9, -12, 10, 12).Fill(0xFFF8D0); }, 0, "unlit", false, c => Halo(c, 0, -30, 44, 0xFF7A2A));
        Prop("adept_fall_earth", -54, -96, 54, 20, c => { foreach (var (x, h, w) in new[] { (-32f, 44f, 13f), (32f, 50f, 13f), (0f, 88f, 18f) }) c.Poly(x - w, 12, x - w * 0.6f, -h * 0.6f, x + 2, -h, x + w * 0.7f, -h * 0.55f, x + w, 12).Shade(Stone, 0.8f, true); foreach (var (x, y) in new[] { (-46f, 8f), (46f, 10f), (-16f, 15f), (18f, 15f) }) c.Oval(x, y, 8, 5).Shade(Loam, 0.5f, true); });
        Prop("adept_fall_metal", -20, -150, 20, 14, c => { c.Poly(-6, -104, 6, -104, 6, -12, 0, 6, -6, -12).Fill(0xF4F8FF); c.Stroke(2, 2, 2, -100, 1, -6).Within().Fill(0x90A8CC); c.Stroke(5, 5, -14, -106, 14, -106).Shade(Ramp.Of(0xD8B060), 0.4f); c.Stroke(6, 5, 0, -110, 0, -134).Shade(Ramp.Of(0x7A4A5A), 0.4f); c.Oval(0, -139, 5, 5).Fill(0xE8C878); }, 0, "unlit", true, c => Halo(c, 0, -30, 18, 0xC8DCFF));
        Prop("adept_fall_water", -48, -108, 48, 20, c => { Ramp ice = new Ramp(0xFF3A6E9A, 0xFF5AA0D0, 0xFF8CCCF0, 0xFFC4ECFF, 0xFFFFFFFF); foreach (var (x, h, b, w) in new[] { (-28f, 56f, -12f, 10f), (28f, 50f, 14f, 10f), (-6f, 100f, -4f, 13f), (12f, 74f, 6f, 10f) }) c.Poly(x - w, 12, x + b - w * 0.4f, -h * 0.7f, x + b, -h, x + b + w * 0.5f, -h * 0.65f, x + w, 12).Shade(ice, 0.9f, true); }, 0, "unlit", true, c => Halo(c, 0, -30, 40, 0x6AB8F0));

        // The signs of a realm: a ring worn into the air, the core as a bead, and the child that sits above the head.
        Prop("adept_bead", -12, -12, 12, 12, c => { c.Oval(0, 0, 6, 6).Fill(0xFFC85A); c.Oval(-1, -1, 3, 3).Fill(0xFFFBE0); }, 0, "unlit", false, c => Halo(c, 0, 0, 12, 0xFFC040));
        for (int k = 0; k < 2; k++)
        {
            float up = k * 2;
            Prop("adept_child" + (k == 0 ? "" : "_1"), -24, -40, 24, 16, c =>
            {
                c.Blob(-15, 10, -17, 2, -8, -6 - up, 8, -6 - up, 17, 2, 15, 10).Fill(0xC8F4FF); c.Oval(0, -15 - up, 9, 9).Fill(0xE8FCFF); c.Oval(0, -26 - up, 4, 4).Fill(0xC8F4FF);
                c.Stroke(2, 2, -5, -14 - up, -2, -14 - up).Fill(0x4A88A8); c.Stroke(2, 2, 2, -14 - up, 5, -14 - up).Fill(0x4A88A8); c.Oval(0, 4, 6, 3).Fill(0xFFFFFF);
            }, 0, "unlit", false, c => Halo(c, 0, -8, 23, 0x8AE0FF));
        }
        // Stones somebody piled up where it did not go well, on a ring of burnt ground, with paper under the topmost.
        Prop("fellow_cairn", -40, -46, 40, 18, c => { c.Oval(0, 6, 36, 10).Fill(0x4A4248); c.Oval(0, 6, 28, 7).Fill(0x5E5458); foreach (var (x, y, rx, ry) in new[] { (-14f, 2f, 14f, 9f), (13f, 3f, 13f, 8f), (0f, -9f, 13f, 8f), (1f, -21f, 9f, 6f), (0f, -31f, 6f, 4f) }) c.Oval(x, y, rx, ry).Shade(Stone, 0.8f, true); c.Poly(5, -27, 17, -24, 16, -18, 5, -21).Shade(Ramp.Of(0xF0E4C4), 0.4f); }, 14);

        // What each of them puts down when they stay somewhere for a few days.
        Ramp Paper1 = Ramp.Of(0xE8DCC0), Blue = Ramp.Of(0x7AA0C4), Clay = Ramp.Of(0x9A5A44), Brown = Ramp.Of(0xC08A44), Pale = Ramp.Of(0xE4E8E8);
        Prop("fellow_umbrella", -34, -44, 34, 12, c => { c.Stroke(3, 3, 2, -8, 16, 6).Shade(Bark, 0.4f); c.Blob(-30, -4, -24, -26, -2, -38, 20, -28, 28, -6, 14, -10, 0, -3, -14, -8).Shade(Blue, 0.7f); foreach (float x in new[] { -16f, 0f, 14f }) c.Stroke(1.6f, 1.6f, -2, -37, x, -8).Within().Fill(Blue.Dark); c.Oval(-10, -24, 4, 3).Within().Fill(0xF4F4F0); c.Oval(12, -20, 3, 2.5f).Within().Fill(0xF4F4F0); }, 13);
        Prop("fellow_gourd", -16, -36, 16, 10, c => { c.Oval(0, -4, 11, 10).Shade(Brown, 0.8f); c.Oval(0, -20, 7, 7).Shade(Brown, 0.8f); c.Stroke(4, 4, 0, -27, 1, -32).Shade(Bark, 0.4f); c.Stroke(3, 3, -7, -13, 7, -13).Within().Fill(0xB93A3E); }, 8);
        Prop("fellow_stove", -26, -46, 26, 12, c => { c.Stroke(5, 5, -12, 0, -16, 8).Shade(Clay, 0.4f); c.Stroke(5, 5, 12, 0, 16, 8).Shade(Clay, 0.4f); c.Blob(-19, -4, -17, -22, 0, -27, 17, -22, 19, -4, 0, 5).Shade(Clay, 0.8f); c.Oval(0, -27, 14, 5).Shade(Stone, 0.6f); c.Oval(0, -33, 4, 3).Shade(Stone, 0.5f); c.Oval(0, -8, 8, 6).Within().Fill(0x3A2028); c.Blob(-5, -4, -3, -11, 0, -8, 3, -13, 5, -4).Within().Fill(0xFFA040); }, 14, "lit", true, c => Halo(c, 0, -8, 20, 0xFF8A3A));
        Prop("fellow_board", -26, -18, 26, 12, c => { c.Poly(-22, -8, 20, -8, 24, 6, -24, 6).Shade(Brown, 0.4f, true); foreach (float y in new[] { -4f, 1f }) c.Stroke(1.4f, 1.4f, -20, y, 20, y).Within().Fill(Brown.Dark); foreach (float x in new[] { -12f, 0f, 12f }) c.Stroke(1.4f, 1.4f, x, -8, x * 1.1f, 6).Within().Fill(Brown.Dark); foreach (var (x, y) in new[] { (-12f, -4f), (0f, 1f), (6f, -5f) }) c.Oval(x, y, 3, 2.2f).Fill(0x2A2834); foreach (var (x, y) in new[] { (-5f, -5f), (13f, 1f) }) c.Oval(x, y, 3, 2.2f).Fill(0xF4F4F0); }, 13);
        Prop("fellow_salt", -24, -30, 24, 12, c => { c.Blob(-14, -8, -6, -20, 0, -25, 7, -19, 14, -8).Shade(Pale, 0.8f); c.Blob(-18, -9, 18, -9, 14, 6, 0, 9, -14, 6).Shade(Brown, 0.7f); foreach (float y in new[] { -4f, 2f }) c.Stroke(1.6f, 1.6f, -17, y, 17, y).Within().Fill(Brown.Dark); }, 12);
        Prop("fellow_map", -30, -16, 30, 12, c => { c.Poly(-24, -9, 22, -11, 25, 6, -22, 8).Shade(Paper1, 0.4f); c.Stroke(2, 2, -16, 2, -6, -4, 4, 0, 16, -6).Within().Fill(0xA0524A); foreach (var (x, y) in new[] { (-12f, -5f), (2f, 4f), (12f, 1f) }) c.Oval(x, y, 3, 2).Within().Fill(0x5A7A5A); c.Oval(-23, 0, 3, 8).Shade(Paper1, 0.6f); c.Oval(24, -2, 3, 8).Shade(Paper1, 0.6f); }, 12);
        Prop("fellow_chart", -24, -52, 24, 12, c => { c.Stroke(3, 3, 0, -20, -14, 8).Shade(Bark, 0.4f); c.Stroke(3, 3, 0, -20, 14, 8).Shade(Bark, 0.4f); c.Stroke(3, 3, 0, -20, 0, 6).Shade(Bark, 0.4f); c.Oval(0, -30, 18, 18).Shade(Ramp.Of(0xD8B060), 0.6f); c.Oval(0, -30, 13, 13).Within().Fill(0x2A2E62); foreach (var (x, y) in new[] { (-6f, -35f), (4f, -38f), (6f, -28f), (-3f, -25f), (0f, -31f) }) c.Dot(x, y, 0xFFFFF0B0); c.Stroke(1.6f, 1.6f, -13, -22, 13, -38).Within().Fill(0xF0D070); }, 12);
    }

    /// <summary>All of it at once, to be looked at by whoever draws it.</summary>
    static void AdeptSheet(string file)
    {
        AdeptArt();
        PixelCanvas s = Paper(6 * 70, 4 * 80, 0xFF6A7A5A); int i = 0;
        foreach (var kv in made) { Lay(s, kv.Value.C, 6 + i % 6 * 70, 6 + i / 6 * 80); i++; }
        Png(file, s.Px, s.W, s.H, 3);
    }

    /// <summary>The others on the way, front and side, with the signs of their realm, over what they throw.</summary>
    static void FellowSheet(string file)
    {
        Everything();
        string[] all = { "youngsword", "umbrellagirl", "mapseller", "bellgirl", "stovebearer", "gourdmonk", "fluteplayer", "saltwalker", "chessold", "blindsword", "starcounter", "cloudwalker", "riceplanter", "letterrunner", "operasinger", "carver", "polewidow", "failedscholar" };
        int[] realm = { 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 3, 0, 1, 0, 0, 1, 0 }, element = { 3, 4, 2, 1, 1, 2, 0, 4, 0, 3, 1, 4, 0, 4, 1, 2, 3, 0 };
        const int wide = 100, high = 128; PixelCanvas p = Paper(6 * wide, 3 * high + 90, 0xFF6E8A62);
        void Put(string n, int x, int y) { Art a = made[n]; Lay(p, a.C, (int)(x - a.X), (int)(y - a.Y)); }
        for (int i = 0; i < all.Length; i++)
        {
            Look l = Wardrobe.Of(all[i]).Look; int x = i % 6 * wide, y = i / 6 * high;
            for (int k = 0; k < 2; k++) { PixelCanvas b = Person(l, new Pose { Facing = k == 0 ? Facing.Front : Facing.Right, Time = 2.3f, HasBlade = l.Weapon != null, BladeAngle = Puppet.RestAngle(k == 0 ? Facing.Front : Facing.Right) }); Lay(p, b, x + 26 + k * 46 - (int)b.OriginX, y + high - 14 - (int)b.OriginY); }
            if (realm[i] >= 2) Put("adept_bead", x + 46, y + 74);
            if (realm[i] >= 3) Put("adept_child", x + 26, y + 26);
        }
        for (int i = 0; i < 5; i++) { Put("adept_shot_" + ElementNames[i], 40 + i * 62, 3 * high + 50); Put("adept_fall_" + ElementNames[i], 350 + i * 52, 3 * high + 78); }
        Png(file, p.Px, p.W, p.H, 2);
    }
}
