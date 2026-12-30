using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>Seven kinds that joined later, each with a body of its own, in four ages. Four of them carry somebody.</summary>
static partial class ArtGen
{
    static readonly Ramp Dun = Ramp.Of(0xC9A878), ReedPlume = Ramp.Of(0xF0EADC), Hoof = Ramp.Of(0x54463C), WartGreen = Ramp.Of(0x7E8A4A), Gold = Ramp.Of(0xE8C860), ShellStone = Ramp.Of(0x8C9490), TurtleSkin = Ramp.Of(0x8A9A62), MossGreen = Ramp.Of(0x6E9A4E), Stele = Ramp.Of(0xAEB4B6), Plum = Ramp.Of(0xB4502E), Jade = Ramp.Of(0x2E7A72), Comb = Ramp.Of(0xD8343A), Hazel = Ramp.Of(0xA87A54), Antler = Ramp.Of(0xD8C4A0), OldBronze = Ramp.Of(0xB08244), Skin2 = Ramp.Of(0xD2A890), Koi = Ramp.Of(0xF2EEF0), KoiRed = Ramp.Of(0xE06A50), Silk = Ramp.Of(0xD6E6F6);

    static float SizeOf(string id, int age) => Mounts.Carries(id) ? age == 0 ? id == CompanionsDef.Horse ? 0.8f : 0.56f : age == 1 ? 1 : age == 2 ? 1.1f : 1.18f : age == 0 ? 0.72f : age == 1 ? 1 : age == 2 ? 1.18f : 1.32f;

    static void LaterBeasts()
    {
        var kinds = new Dictionary<string, Action<PixelCanvas, int, string>> { [CompanionsDef.Horse] = Horse, [CompanionsDef.Toad] = Toad, [CompanionsDef.Turtle] = Turtle, [CompanionsDef.Rooster] = Rooster, [CompanionsDef.Deer] = Deer, [CompanionsDef.Pangolin] = Pangolin, [CompanionsDef.Carp] = Carp };
        foreach (var kv in kinds) for (int age = 0; age < 4; age++)
            foreach (string pose in new[] { "sit", "walk_0", "walk_1", "act", "run_0", "run_1" })
            {
                if (pose.StartsWith("run") && (age == 0 && kv.Key != CompanionsDef.Horse || !Mounts.Carries(kv.Key))) continue;
                int a = age; string p = pose; bool big = Mounts.Carries(kv.Key);
                Prop("beast_" + kv.Key + "_" + age + "_" + pose, big ? -128 : -72, big ? -226 : -112, big ? 128 : 72, 16, c => kv.Value(c, a, p), 0, "lit", true, null, SizeOf(kv.Key, age));
            }
        // Shallow salt water with a stone lip: where a turtle wants to be.
        Prop("beast_pool", -58, -30, 58, 30, c =>
        {
            c.Oval(0, 0, 54, 24).Shade(Ramp.Of(0xB8A67E), 0.6f); c.Oval(0, 1, 45, 18).Fill(0x4E8EA0); c.Oval(-3, -1, 36, 12).Within().Fill(0x6CB0BC); c.Stroke(2, 2, -26, -3, -10, -6, 6, -4).Within().Fill(0xD6F2F0); c.Stroke(2, 2, 6, 6, 18, 4, 28, 6).Within().Fill(0xD6F2F0);
            foreach (var (x, y, r) in new[] { (-50f, 3f, 7f), (-38f, 14f, 8f), (-14f, 21f, 7f), (16f, 21f, 8f), (42f, 13f, 7f), (51f, -2f, 6f) }) c.Oval(x, y, r, r * 0.7f).Shade(Rock, 0.7f, true);
        });
    }

    /// <summary>What a beast that has crossed over carries on its brow.</summary>
    static void Pearl(PixelCanvas c, float x, float y, float r) { c.Oval(x, y, r + 1.4f, r + 1.4f).Fill(0xF8B848); c.Oval(x, y, r, r).Fill(0xFFF4C4); }
    static void Eye(PixelCanvas c, float x, float y, float r = 3.4f) { c.Oval(x, y, r, r * 1.15f).Fill(0x241A26); c.Oval(x + 1, y - 1.4f, 1.3f, 1.3f).Fill(0xFFFFFF); }

    static float[] Feet(string pose, bool slow = false) => // far front, near front, far back, near back, and the height of each
        pose == "walk_0" ? new float[] { 12, 0, -10, 0, -12, 0, 12, 0 } : pose == "walk_1" ? new float[] { -8, 4, 10, 0, 10, 4, -8, 0 }
        : pose == "run_0" ? new float[] { 40, 24, 30, 30, -36, 16, -28, 10 } : pose == "run_1" ? new float[] { -20, 12, -10, 6, 26, 8, 18, 2 } : new float[] { 2, 0, -2, 0, 4, 0, -2, 0 };

    static void Horse(PixelCanvas c, int age, string pose)
    {
        bool run = pose.StartsWith("run"), rear = pose == "act", foal = age == 0; float up = run ? pose == "run_0" ? 8 : 3 : 0, wind = run ? 26 : pose.StartsWith("walk") ? 8 : 0; float[] f = Feet(pose);
        if (rear) { c.Set(6, -2, 24); f = new float[] { 10, 34, 22, 26, -2, 0, 6, 0 }; }
        Ramp coat = Dun, dark = Dun.Darker(0.22f), mane = age == 3 ? Ramp.Of(0xCDE8E4) : ReedPlume;
        void Leg(float x, float y, float dx, float lift, bool far, bool back)
        {
            float fx = x + dx, fy = -lift, kx = (x + fx) / 2 + (back ? -5 : 4), ky = (y + fy) / 2 + 2; Ramp r = far ? dark : coat;
            c.Stroke(back ? 21 : 17, 7, x, y, kx, ky, fx, fy - 4).Shade(r, 0.3f, true); c.Oval(x - (back ? 1 : 0), y - 3, back ? 14 : 11, back ? 17 : 15).Within().Shade(r, 0.6f, false, 0.34f, 0.8f); c.Stroke(8, 9, fx, fy - 12, fx + 1, fy - 5).Shade(mane, 0.2f); c.Poly(fx - 5, fy - 5, fx + 5, fy - 5, fx + 8, fy + 1, fx - 5, fy + 1).Shade(Hoof, 0.2f);
        }
        // A tail like a head of reeds.
        float ty = -84 - up;
        c.Blob(-42, ty, -60, ty + 2 - wind * 0.4f, -74 - wind * 0.8f, ty + 24 - wind, -78 - wind, ty + 58 - wind * 1.7f, -62 - wind * 0.4f, ty + 44 - wind, -52, ty + 18).Shade(mane, 0.6f, true); for (int i = 0; i < 3; i++) c.Stroke(2, 2, -50, ty + 6 + i * 3, -66 - wind * 0.6f, ty + 18 + i * 9 - wind).Within().Fill(mane.Dark);
        Leg(32, -62 - up, f[0], f[1], true, false); Leg(-30, -62 - up, f[4], f[5], true, true);
        c.Blob(-56, -64 - up, -52, -100 - up, -20, -90 - up, 14, -89 - up, 48, -102 - up, 54, -64 - up, 30, -40 - up, -2, -42 - up, -30, -48 - up).Shade(coat, 0.8f, true, 0.3f, 0.66f);
        c.Stroke(9, 8, -26, -52 - up, 2, -46 - up, 28, -49 - up).Within().Fill(Ramp.Of(0xE6D2AE).Base); c.Stroke(3, 3, -44, -90 - up, -10, -87 - up, 18, -87 - up).Within().Fill(coat.Dark);
        Leg(-34, -62 - up, f[6], f[7], false, true); Leg(34, -62 - up, f[2], f[3], false, false);
        // Neck, mane, head.
        float hx = run ? 88 : 75, hy = run ? -116 : -128; hy -= up; if (pose == "walk_1") hy += 3; if (foal) { hx -= 4; hy += 6; }
        c.Poly(24, -88 - up, hx - 22, hy - 4, hx - 2, hy + 6, 50, -70 - up, 36, -64 - up).Shade(coat, 0.3f, true, 0.3f, 0.66f);
        c.Blob(18, -92 - up, 22 - wind * 0.5f, hy + 22, hx - 34 - wind, hy - 6, hx - 22 - wind * 0.4f, hy - 20, hx - 4, hy - 16, hx - 14, hy + 6, 34, -84 - up).Shade(mane, 0.5f, true); for (int i = 0; i < 4; i++) c.Stroke(2, 2, hx - 12 - i * 9, hy - 4 + i * 11, hx - 26 - i * 7 - wind * 0.5f, hy + 2 + i * 10).Within().Fill(mane.Dark);
        float k = foal ? 1.2f : 1;
        c.Poly(hx - 12, hy - 10, hx - 9, hy - 28 * k, hx, hy - 12).Shade(coat, 0.4f, true);
        c.Blob(hx - 16, hy + 2, hx - 12, hy - 15 * k, hx + 6, hy - 14 * k, hx + 30 * k, hy + 6, hx + 32 * k, hy + 17, hx + 20 * k, hy + 20, hx + 2, hy + 14).Shade(coat, 0.5f, true, 0.3f, 0.68f);
        c.Oval(hx + 27 * k, hy + 13, 8, 7).Within().Shade(Ramp.Of(0x8C7060), 0.3f); c.Oval(hx + 30 * k, hy + 10, 1.4f, 1.4f).Fill(0x3A2A2A); c.Blob(hx - 8, hy - 18 * k, hx + 4, hy - 17 * k, hx + 12, hy - 4, hx + 2, hy - 6).Shade(mane, 0.4f);
        Eye(c, hx + 5, hy - 3, foal ? 4 : 3.4f);
        if (age >= 2) foreach (var (x, y) in new[] { (-34f, -78f), (-24f, -84f), (-30f, -70f), (-14f, -78f) }) c.Oval(x, y - up, 2.6f, 2.6f).Within().Fill(0xEAD8B4); // dapples
        if (age == 3) { Pearl(c, hx + 1, hy - 13, 3.2f); foreach (var (x, y) in new[] { (-10f, -112f), (-34f, -104f), (6f, -132f) }) c.Stroke(2, 2, x - wind, y - up, x + 12 - wind, y - 5 - up, x + 24 - wind, y - up).Fill(0xCDE8E4); }
        c.Reset();
    }

    static void Toad(PixelCanvas c, int age, string pose)
    {
        bool puff = pose == "act", hop = pose == "walk_0"; float up = hop ? 10 : 0, w = puff ? 1.12f : 1;
        if (hop) c.Stroke(10, 6, -14, -14 - up, -32, -6, -38, 0).Shade(WartGreen.Darker(0.2f), 0.4f, true);
        c.Blob(-30 * w, -6 - up, -30 * w, -26 - up, -8, -42 * w - up, 18, -40 * w - up, 32, -24 - up, 28, -4 - up, 0, -1 - up).Shade(WartGreen, 0.8f, true, 0.3f, 0.66f);
        c.Blob(2, -4 - up, 6, -20 - up, 30, -20 - up, 27, -3 - up).Within().Fill(Gold.Base); if (puff) { c.Oval(27, -16, 17, 15).Shade(Ramp.Of(0xF2DC9A), 0.9f, true); c.Oval(22, -21, 5, 4).Within().Fill(0xFFF6D6); }
        foreach (var (x, y) in new[] { (-20f, -24f), (-12f, -34f), (-4f, -26f), (-23f, -13f), (-10f, -15f), (4f, -35f) }) c.Oval(x, y - up, 3, 2.6f).Within().Fill(age >= 2 ? 0x9CD8E8 : 0xA8B46A);
        c.Oval(16, -41 * w - up, 8, 8).Shade(WartGreen, 0.8f, true); c.Oval(17, -41 * w - up, 5, 5).Fill(0xF6CC3C); c.Stroke(2.4f, 2.4f, 14, -41 * w - up, 21, -41 * w - up).Fill(0x241A26); if (!puff) c.Stroke(2, 2, 14, -23 - up, 23, -25 - up, 30, -28 - up).Within().Fill(WartGreen.Line);
        c.Blob(-34, -2 - up, -28, -20 - up, -8, -18 - up, -8, -1 - up).Shade(WartGreen, 0.6f, true); c.Oval(-13, 0 - up, 12, 3.4f).Shade(WartGreen.Darker(0.1f), 0.3f, true); c.Stroke(8, 6, 14, -12 - up, 18, -1 - up * 0.6f).Shade(WartGreen, 0.4f, true); c.Oval(21, -up * 0.6f, 7, 3).Fill(WartGreen.Lite);
        if (age == 3) { Pearl(c, 6, -44 * w - up, 3); foreach (var (x, y, r) in new[] { (-12f, -72f, 11f), (2f, -78f, 14f), (17f, -72f, 11f) }) c.Oval(x, y - up, r, r * 0.7f).Shade(Ramp.Of(0xC8D4E4), 0.8f); foreach (float x in new[] { -9f, 3f, 15f }) c.Stroke(2, 2, x, -62 - up, x - 2, -56 - up).Fill(0x9CD8F8); }
    }

    static void Turtle(PixelCanvas c, int age, string pose)
    {
        bool hid = pose == "act", run = pose.StartsWith("run"); float s = pose == "walk_1" || pose == "run_1" ? -1 : 1, up = hid ? -8 : run ? 6 : pose == "sit" ? -3 : 2;
        Ramp skin = TurtleSkin, dark = skin.Darker(0.2f);
        void Leg(float x, float dx, bool far) { c.Stroke(20, 17, x, -20 - up, x + dx, -5).Shade(far ? dark : skin, 0.4f, true); c.Oval(x + dx + 3, -1, 11, 5).Shade(far ? dark : skin, 0.4f, true); }
        float stride = pose == "sit" ? 0 : run ? 13 : 7;
        if (!hid)
        {
            Leg(36, -s * stride, true); Leg(-32, s * stride, true); c.Stroke(9, 3, -46, -14 - up, -62, -8 - up).Shade(skin, 0.3f, true);
            float hx = run ? 84 : 72, hy = (pose == "sit" ? -34 : run ? -32 : -40) - up; c.Stroke(20, 17, 42, -20 - up, hx - 6, hy + 4).Shade(skin, 0.4f, true); if (age == 0) { hx -= 2; hy -= 3; }
            float k = age == 0 ? 1.35f : 1; c.Blob(hx - 15 * k, hy + 6, hx - 12 * k, hy - 13 * k, hx + 8, hy - 13 * k, hx + 19 * k, hy, hx + 14 * k, hy + 10 * k, hx - 4, hy + 10 * k).Shade(skin, 0.7f, true, 0.3f, 0.7f); c.Stroke(2, 2, hx + 5, hy + 5, hx + 16 * k, hy + 3).Within().Fill(skin.Line); c.Stroke(3, 2, hx - 4, hy - 9 * k, hx + 8, hy - 8 * k).Within().Fill(MossGreen.Base); Eye(c, hx + 5, hy - 2);
            if (age == 3) Pearl(c, hx + 1, hy - 12, 3);
        }
        // The tablet stands behind whoever sits there, and has a little more to say every year.
        float tall = age == 0 ? 20 : age == 1 ? 34 : age == 2 ? 44 : 52, by = -50 - up;
        c.Poly(-37, by + 8, -36, by - tall + 5, -30, by - tall, -14, by - tall, -8, by - tall + 5, -7, by + 8).Shade(Stele, 0.2f, true, 0.3f, 0.7f); int ink = age == 3 ? 0xFFE9A0 : age == 2 ? 0x4C5860 : 0x8A9498;
        if (age > 0) for (int col = 0; col < 2; col++) for (int i = 0; i < (int)(tall / 9); i++) c.Stroke(2, 2, -29 + col * 10, by - tall + 9 + i * 8, -24 + col * 10 + (i + col) % 2 * 2, by - tall + 9 + i * 8 + (i * 3 + col) % 3).Within().Fill(ink);
        c.Oval(-33, by - tall + 6, 6, 4).Within().Fill(MossGreen.Base);
        c.Blob(-60, -16 - up, -52, -42 - up, -22, -62 - up, 18, -62 - up, 48, -44 - up, 58, -16 - up, 30, -9 - up, -30, -9 - up).Shade(ShellStone, 0.8f, true, 0.3f, 0.66f);
        foreach (var p in new[] { new float[] { -20, -58, -30, -36, -14, -20 }, new float[] { 18, -58, 28, -36, 14, -20 }, new float[] { -30, -36, 28, -36 }, new float[] { -50, -32, -30, -36 }, new float[] { 28, -36, 48, -32 } }) { for (int i = 1; i < p.Length; i += 2) p[i] -= up; c.Stroke(2.4f, 2.4f, p).Within().Fill(ShellStone.Line); }
        c.Stroke(8, 8, -56, -14 - up, 0, -11 - up, 55, -14 - up).Within().Shade(ShellStone.Darker(0.18f), 0.2f);
        foreach (var (x, y, a, b) in new[] { (-44f, -42f, 10f, 5f), (-4f, -57f, 13f, 4f), (36f, -45f, 9f, 5f) }) c.Oval(x, y - up, a, b).Within().Shade(MossGreen, 0.5f);
        if (hid) { c.Oval(56, -8, 7, 5).Fill(0x2C2A30); c.Oval(-44, -5, 9, 4).Fill(0x2C2A30); c.Oval(34, -4, 9, 4).Fill(0x2C2A30); }
        else { Leg(-38, -s * stride, false); Leg(30, s * stride, false); }
        if (age >= 2) { c.Stroke(2, 2, 40, -48 - up, 42, -58 - up).Fill(MossGreen.Dark); c.Oval(42, -60 - up, 4, 3.4f).Shade(Ramp.Of(0xF4D8E4), 0.4f); }
    }

    static void Rooster(PixelCanvas c, int age, string pose)
    {
        bool crow = pose == "act", chick = age == 0; float s = pose == "walk_1" ? -1 : 1, bob = pose == "walk_1" ? 2 : 0; Ramp leg = Ramp.Of(0xE0B040);
        // Tail: long, green, more of it each year.
        int feathers = age == 0 ? 2 : age == 1 ? 4 : 5; float reach = age == 0 ? 0.6f : 1;
        for (int i = feathers - 1; i >= 0; i--) { float a = i * 7; c.Stroke(8, 3, -14, -34 - bob, -28 - a * 0.3f * reach, (-58 - a * 0.7f) * (0.4f + 0.6f * reach) - bob, (-46 - a * 0.5f) * reach, (-52 - a) * (0.4f + 0.6f * reach) + 6 - bob, (-54 - a * 0.3f) * reach, -30 - a * 0.8f - bob).Shade(i % 2 == 0 ? Jade : Jade.Darker(0.25f), 0.4f, true); }
        if (age == 3) foreach (float o in new[] { 0f, 9f }) { c.Stroke(6, 3, -16, -38, -36 - o, -72 - o * 0.6f, -58 - o * 0.6f, -70 - o, -66, -52 - o).Fill(0xF08030); c.Stroke(2.4f, 2, -18, -40, -36 - o, -71 - o * 0.6f, -56 - o * 0.6f, -69 - o).Fill(0xFFE48A); }
        foreach (int m in new[] { 0, 1 }) { float x = m == 0 ? 4 : -3, dx = pose == "sit" ? 0 : (m == 0 ? -s : s) * 7; c.Stroke(4, 3.4f, x, -20, x + dx, -1).Shade(m == 0 ? leg.Darker(0.2f) : leg, 0.2f, true); foreach (float t in new[] { -4f, 3f, 7f }) c.Stroke(2, 2, x + dx, -1, x + dx + t, 2).Fill(leg.Base); }
        c.Blob(-24, -36 - bob, -14, -20 - bob, 6, -14 - bob, 20, -26 - bob, 18, -44 - bob, 2, -40 - bob, -12, -42 - bob).Shade(Plum, 0.7f, true, 0.3f, 0.66f);
        float hx = crow ? 20 : 17, hy = (crow ? -72 : -60) - bob; if (chick) { hx = 14; hy += 8; }
        c.Poly(2, -40 - bob, hx - 8, hy + 2, hx + 6, hy + 4, 22, -34 - bob, 12, -24 - bob).Shade(Gold, 0.4f, true); foreach (float o in new[] { 0f, 6f, 12f }) c.Stroke(2, 2, hx - 3 + o * 0.5f, hy + 10, 5 + o, -32 - bob).Within().Fill(Gold.Dark);
        if (crow) { c.Blob(-20, -36, -34, -62, -18, -72, -4, -56, 4, -34).Shade(Plum.Darker(0.1f), 0.5f, true); foreach (float o in new[] { 0f, 7f, 14f }) c.Stroke(2, 2, -6 - o * 0.4f, -38 - o * 0.3f, -14 - o, -60 + o * 0.5f).Within().Fill(Jade.Base); }
        else { c.Blob(-18, -38 - bob, 4, -40 - bob, 8, -28 - bob, -6, -21 - bob, -20, -27 - bob).Shade(Plum.Darker(0.1f), 0.5f, true); c.Stroke(3.4f, 3, -14, -27 - bob, -2, -25 - bob, 5, -30 - bob).Within().Fill(Jade.Base); }
        float k = chick ? 1.15f : 1; c.Oval(hx, hy, 9 * k, 8.4f * k).Shade(Gold, 0.7f, true);
        if (crow) { c.Poly(hx + 5, hy - 5, hx + 20, hy - 13, hx + 9, hy + 1).Shade(leg, 0.2f, true); c.Poly(hx + 6, hy + 1, hx + 18, hy - 3, hx + 6, hy + 6).Shade(leg.Darker(0.2f), 0.2f, true); } else c.Poly(hx + 6, hy - 3, hx + 19, hy + 2, hx + 6, hy + 5).Shade(leg, 0.2f, true);
        Ramp comb = age >= 2 ? Ramp.Of(0xF04A30) : Comb; float cs = age == 0 ? 0.5f : age == 1 ? 1 : 1.25f; c.Blob(hx - 9, hy - 5, hx - 12 * cs, hy - 8 - 9 * cs, hx - 4 * cs, hy - 7 - 6 * cs, hx - 1, hy - 8 - 12 * cs, hx + 3 * cs, hy - 7 - 5 * cs, hx + 9 * cs, hy - 7 - 8 * cs, hx + 7, hy - 5).Shade(comb, 0.5f, true); if (age >= 2) c.Oval(hx - 2, hy - 10, 3, 2).Within().Fill(0xFFC060);
        c.Blob(hx + 4, hy + 4, hx + 10, hy + 5, hx + 9, hy + 5 + 10 * cs, hx + 4, hy + 5 + 9 * cs).Shade(comb, 0.4f, true); Eye(c, hx + 3, hy - 1, 2.6f); if (age == 3) Pearl(c, hx - 5, hy + 1, 2.4f);
    }

    static void Deer(PixelCanvas c, int age, string pose)
    {
        bool leap = pose == "act", run = pose.StartsWith("run"), fawn = age == 0; string gait = leap ? "run_0" : pose; float up = run || leap ? gait == "run_0" ? 12 : 4 : 0; float[] f = Feet(gait);
        if (leap) c.Set(0, -4, 12); Ramp dark = Hazel.Darker(0.22f), pale = Ramp.Of(0xE8D4B4);
        void Leg(float x, float y, float dx, float lift, bool far, bool back) { float fx = x + dx * 1.05f, fy = -lift, kx = (x + fx) / 2 + (back ? -7 : 4), ky = (y + fy) / 2; Ramp r = far ? dark : Hazel; c.Stroke(back ? 18 : 13, 5, x, y, kx, ky, fx, fy - 4).Shade(r, 0.3f, true); c.Oval(x, y - 3, back ? 13 : 9, back ? 16 : 13).Within().Shade(r, 0.6f, false, 0.34f, 0.8f); c.Poly(fx - 4, fy - 6, fx + 4, fy - 6, fx + 6, fy + 1, fx - 4, fy + 1).Shade(Hoof, 0.2f); }
        Leg(26, -62 - up, f[0], f[1], true, false); Leg(-26, -62 - up, f[4], f[5], true, true); c.Blob(-42, -82 - up, -56, -92 - up, -52, -76 - up, -42, -70 - up).Shade(pale, 0.4f, true);
        c.Blob(-50, -64 - up, -46, -94 - up, -14, -88 - up, 14, -87 - up, 40, -96 - up, 46, -66 - up, 26, -45 - up, -4, -47 - up, -28, -52 - up).Shade(Hazel, 0.8f, true, 0.3f, 0.66f); c.Stroke(8, 7, -24, -55 - up, 0, -50 - up, 24, -53 - up).Within().Fill(pale.Base);
        // MossGreen where others have spots.
        c.Blob(-42, -84 - up, -30, -92 - up, 0, -88 - up, 30, -92 - up, 26, -82 - up, 10, -76 - up, -4, -81 - up, -20, -74 - up, -34, -78 - up).Within().Shade(MossGreen, 0.4f); foreach (var (x, y) in new[] { (-30f, -70f), (-14f, -68f), (4f, -70f), (18f, -74f) }) c.Oval(x, y - up, 3, 2.4f).Within().Fill(MossGreen.Lite);
        Leg(-30, -62 - up, f[6], f[7], false, true); Leg(28, -62 - up, f[2], f[3], false, false);
        float hx = run || leap ? 68 : 56, hy = (run || leap ? -120 : -129) - up; if (pose == "walk_1") hy += 3; if (fawn) { hy += 6; }
        if (!fawn) for (int far = 0; far < 2; far++)
        {
            float bx = hx - 6 + (far == 0 ? 7 : 0), g = age == 1 ? 0.7f : age == 2 ? 1 : 1.12f; Ramp a = far == 0 ? Antler.Darker(0.2f) : Antler; float ox = far == 0 ? 6 : -3;
            float[] main = { bx, hy - 10, bx - 12 * g + ox, hy - 10 - 18 * g, bx - 10 * g + ox * 2, hy - 10 - 40 * g }; c.Stroke(6, 3, main).Shade(a, 0.3f, true); c.Stroke(4, 3, bx - 10 * g + ox, hy - 10 - 16 * g, bx + 8 * g + ox, hy - 10 - 28 * g).Shade(a, 0.3f, true); if (age >= 2) c.Stroke(4, 3, bx - 12 * g + ox * 1.6f, hy - 10 - 28 * g, bx - 27 * g + ox, hy - 10 - 38 * g).Shade(a, 0.3f, true);
            var tips = new List<(float, float)> { (main[4], main[5]), (bx + 8 * g + ox, hy - 10 - 28 * g) }; if (age >= 2) tips.Add((bx - 27 * g + ox, hy - 10 - 38 * g));
            foreach (var (x, y) in tips) { if (age == 3) c.Oval(x, y, 12, 8).Shade(MossGreen, 0.7f, true); else c.Oval(x, y, 4, 3.4f).Shade(MossGreen, 0.5f); if (age >= 2) { c.Oval(x + 3, y - 2, 2.4f, 2.4f).Fill(0xFFF4F0); c.Oval(x - 4, y + 1, 2, 2).Fill(0xFFE0E8); } }
        }
        c.Poly(20, -88 - up, hx - 14, hy + 2, hx + 2, hy + 8, 42, -72 - up, 30, -66 - up).Shade(Hazel, 0.3f, true, 0.3f, 0.66f); c.Poly(hx - 4, hy + 8, hx + 2, hy + 8, 43, -74 - up, 36, -72 - up).Within().Fill(pale.Base);
        c.Blob(hx - 10, hy - 4, hx - 32, hy - 12, hx - 26, hy, hx - 12, hy + 4).Shade(Hazel, 0.4f, true); float k = fawn ? 1.2f : 1;
        c.Blob(hx - 14, hy + 4, hx - 10, hy - 13 * k, hx + 6, hy - 12 * k, hx + 25 * k, hy + 6, hx + 24 * k, hy + 14, hx + 8, hy + 14, hx - 4, hy + 12).Shade(Hazel, 0.5f, true, 0.3f, 0.7f); c.Oval(hx + 18 * k, hy + 12, 8, 4).Within().Fill(pale.Base); c.Oval(hx + 23 * k, hy + 6, 3, 2.8f).Fill(0x2A1E28); Eye(c, hx + 4, hy - 2, fawn ? 4 : 3.2f); if (age == 3) Pearl(c, hx - 1, hy - 11, 3);
        c.Reset();
    }

    static void Pangolin(PixelCanvas c, int age, string pose)
    {
        Ramp scale = age == 3 ? Ramp.Of(0xF0CC74) : age == 2 ? Ramp.Of(0xD09A48) : OldBronze; float s = pose == "walk_1" ? -1 : 1;
        void Plates(float x0, float x1, Func<float, float> top, Func<float, float> low) { int row = 0; for (float t = 0; t < 1; t += 0.24f, row++) for (float x = x0 + row % 2 * 4; x < x1; x += 9) { float y = top(x) + (low(x) - top(x)) * t + 3; c.Stroke(2, 2, x, y - 3, x - 5, y + 1, x - 1, y + 5).Within().Fill(row % 2 == 0 ? scale.Line : scale.Dark); if (age >= 2) c.Dot(x + 2, y, scale.Shine); } }
        if (pose == "act")
        {
            c.Oval(0, -24, 27, 25).Shade(scale, 0.9f, true, 0.3f, 0.66f); for (int ring = 0; ring < 3; ring++) for (int i = 0; i < 12 - ring * 3; i++) { double a = i * Math.PI * 2 / (12 - ring * 3) + ring * 0.4; float r = 23 - ring * 8, x = (float)Math.Cos(a) * r, y = -24 + (float)Math.Sin(a) * r * 0.92f; c.Stroke(2, 2, x, y, x - (float)Math.Sin(a) * 6, y + (float)Math.Cos(a) * 6).Within().Fill(ring % 2 == 0 ? scale.Line : scale.Dark); } c.Oval(-8, -36, 5, 3.4f).Within().Fill(scale.Shine); foreach (float y in new[] { -6f, -18f, -30f }) c.Stroke(2, 2, -46 + y * 0.2f, y, -33, y).Fill(0xE8DCC0); return;
        }
        bool sit = pose == "sit"; float up = sit ? 0 : 2;
        void Leg(float x, float dx, bool far) { c.Stroke(10, 8, x, -14 - up, x + dx, -2).Shade(far ? Skin2.Darker(0.3f) : Skin2, 0.3f, true); foreach (float t in new[] { 2f, 6f }) c.Stroke(2.4f, 2, x + dx + t, -1, x + dx + t + 3, 2).Fill(0x4A3A30); }
        float d = sit ? 0 : 6; Leg(17, -s * d, true); Leg(-14, s * d, true);
        c.Blob(-20, -30 - up, -46, -20 - up, -66, -2, -44, 1, -22, -6).Shade(scale, 0.5f, true, 0.3f, 0.66f); Plates(-58, -18, x => -26 - up + (-20 - x) * 0.55f, x => -4);
        c.Blob(-30, -10 - up, -26, -34 - up, 0, -44 - up, 24, -34 - up, 30, -12 - up, 0, -7 - up).Shade(scale, 0.8f, true, 0.3f, 0.66f); Plates(-26, 28, x => -42 - up + Math.Abs(x) * 0.4f, x => -9 - up);
        c.Stroke(5, 5, -22, -8 - up, 22, -8 - up).Within().Fill(Skin2.Base); Leg(-18, -s * d, false); Leg(20, s * d, false);
        float hx = 34, hy = (sit ? -30 : -22) - up, k = age == 0 ? 1.2f : 1; c.Blob(hx - 13, hy + 7, hx - 11, hy - 11 * k, hx + 4, hy - 10 * k, hx + 26 * k, hy + 3, hx + 25 * k, hy + 8, hx + 4, hy + 10).Shade(Skin2, 0.6f, true, 0.3f, 0.7f); c.Blob(hx - 13, hy + 1, hx - 11, hy - 12 * k, hx + 5, hy - 11 * k, hx + 12, hy - 3, hx - 2, hy - 2).Within().Shade(scale, 0.5f, true); c.Oval(hx + 24 * k, hy + 5, 2.6f, 2.4f).Fill(0x3A2A2A); Eye(c, hx + 7, hy + 1, 2.8f); if (age == 3) Pearl(c, hx - 3, hy - 9, 2.8f);
    }

    static void Carp(PixelCanvas c, int age, string pose)
    {
        bool run = pose.StartsWith("run"); float s = pose == "walk_1" || pose == "run_1" ? -1 : pose == "sit" ? 0 : 1, y0 = -48; if (pose == "act") c.Set(0, -8, 14); Ramp body = Koi;
        void Fan(float x, float y, float far, float drop, float wide, Ramp r) { c.Blob(x + 7, y - 5, x - far * 0.5f, y + drop * 0.35f - 3, x - far, y + drop - wide * 0.5f, x - far * 0.92f, y + drop + wide * 0.5f, x - far * 0.4f, y + drop * 0.9f + wide * 0.2f, x + 6, y + 6).Shade(r, 0.5f, true); foreach (float o in new[] { -0.2f, 0.25f }) c.Stroke(2, 2, x - 4, y + 2, x - far * 0.85f, y + drop + wide * o).Within().Fill(r.Lite); }
        // It swims on a little cloud of its own.
        foreach (var (x, y, r) in new[] { (-34f, 0f, 12f), (-12f, 4f, 15f), (14f, 3f, 14f), (36f, -1f, 10f) }) if (!run) c.Oval(x + s * 3, y, r, r * 0.45f).Shade(Ramp.Of(0xDCE8F6), 0.5f); else c.Oval(x * 1.3f - 26, y + 2, r * 1.4f, r * 0.28f).Shade(Ramp.Of(0xDCE8F6), 0.3f);
        // Tail, back fin.
        c.Blob(-52, y0, -76, y0 - 24 + s * 8, -112, y0 - 34 + s * 14, -98, y0 - 10 + s * 12, -84, y0 + s * 9).Shade(Silk, 0.5f, true); c.Blob(-52, y0, -74, y0 + 14 + s * 8, -106, y0 + 26 + s * 14, -96, y0 + 8 + s * 12, -82, y0 + s * 8).Shade(Silk.Darker(0.1f), 0.5f, true); foreach (float o in new[] { -18f, -8f, 8f, 16f }) c.Stroke(2, 2, -64, y0 + o * 0.3f, -96, y0 + o * 1.2f + s * 12).Within().Fill(Silk.Dark);
        c.Blob(26, y0 - 18, 12, y0 - 42, -18, y0 - 40, -56, y0 - 40 + s * 4, -40, y0 - 22, -36, y0 - 10).Shade(age == 0 ? Silk : KoiRed, 0.5f, true); for (int i = 0; i < 5; i++) c.Stroke(2, 2, 12 - i * 11, y0 - 14, -4 - i * 12, y0 - 40).Within().Fill(age == 0 ? Silk.Dark : KoiRed.Dark);
        c.Blob(-64, y0 + s * 4, -42, y0 - 18 + s * 2, 0, y0 - 27, 42, y0 - 24, 72, y0 - 4, 66, y0 + 12, 34, y0 + 22, -6, y0 + 20, -44, y0 + 9 + s * 2).Shade(body, 0.8f, true, 0.3f, 0.7f);
        if (age > 0) foreach (var (x, y, a, b) in new[] { (28f, -16f, 20f, 9f), (-14f, -14f, 17f, 9f), (-46f, -4f, 9f, 7f) }) c.Oval(x, y0 + y, a, b).Within().Shade(KoiRed, 0.4f);
        for (int row = 0; row < 3; row++) for (int i = 0; i < 8; i++) c.Stroke(2, 2, -44 + i * 10 + row % 2 * 5, y0 - 12 + row * 9, -48 + i * 10 + row % 2 * 5, y0 - 8 + row * 9, -44 + i * 10 + row % 2 * 5, y0 - 4 + row * 9).Within().Fill((x, y, old) => Ink.Mix(old, 0xFF8A90A8, 0.35f));
        c.Stroke(2.4f, 2.4f, 42, y0 - 20, 36, y0 - 2, 44, y0 + 16).Within().Fill(body.Line);
        Fan(-22, y0 + 14, run ? 34 : 24, 15 - s * 3, 13, Silk.Darker(0.1f)); Fan(30, y0 + 11, run ? 54 : 42, 26 + s * 5, 22, Silk);
        // Face: whiskers, then nubs, then horns and a mane.
        c.Oval(70, y0 + 5, 4, 3).Fill(0xD89088); Eye(c, 55, y0 - 6, age == 0 ? 5 : 4); float wl = age == 0 ? 0.5f : age == 1 ? 1 : age == 2 ? 1.3f : 1.7f; foreach (float o in new[] { 0f, 6f }) c.Stroke(2.4f, 2, Bend(new float[] { 68, y0 + 4 + o, 78 + 6 * wl, y0 + 8 + o + 6 * wl, 70 + 4 * wl - (run ? 24 : 0), y0 + 12 + o + 16 * wl })).Fill(age == 3 ? 0xF0C050 : 0xE0B878);
        if (age == 2) foreach (float x in new[] { 40f, 48f }) c.Oval(x, y0 - 24, 4, 5).Shade(Antler, 0.5f, true);
        if (age == 3) { c.Blob(44, y0 - 22, 26, y0 - 40, 6 - (run ? 12 : 0), y0 - 36 + s * 3, 20, y0 - 22, 10, y0 - 12 + s * 3, 34, y0 - 8).Shade(Ramp.Of(0xF0C868), 0.5f, true); foreach (int m in new[] { 0, 1 }) { float x = 40 + m * 9; Ramp r = m == 0 ? Antler.Darker(0.2f) : Antler; c.Stroke(6, 3, x, y0 - 20, x - 8, y0 - 36, x - 20, y0 - 48).Shade(r, 0.3f, true); c.Stroke(4, 3, x - 7, y0 - 34, x + 3, y0 - 44).Shade(r, 0.3f, true); } Pearl(c, 56, y0 - 17, 3.4f); }
        c.Reset();
    }

    static void KinSheet(string file)
    {
        LaterBeasts(); PixelCanvas s = Paper(760, 960, 0xFF6E7E62); int x = 4, y = 4, tall = 0; string last = null;
        foreach (var kv in made)
        {
            if (!kv.Key.StartsWith("beast_")) continue; string kind = kv.Key.Split('_')[1]; bool age = kv.Key.Contains("_0_sit") || kv.Key.Contains("_2_sit") || kv.Key.Contains("_3_sit") || kv.Key.Contains("_3_act") || kv.Key.Contains("_1_"); if (!age && kind != "pool") continue;
            PixelCanvas c = kv.Value.C; int l = c.W, r = 0, t = c.H, b = 0; for (int j = 0; j < c.H; j++) for (int i = 0; i < c.W; i++) if (c.At(i, j) >> 24 != 0) { l = Math.Min(l, i); r = Math.Max(r, i); t = Math.Min(t, j); b = Math.Max(b, j); }
            if (last != null && last != kind || x + r - l + 6 > s.W) { x = 4; y += tall + 4; tall = 0; } last = kind;
            for (int j = t; j <= b; j++) for (int i = l; i <= r; i++) if (c.At(i, j) >> 24 != 0) s.Put(x + i - l, y + j - t, c.At(i, j)); x += r - l + 6; tall = Math.Max(tall, b - t + 1);
        }
        Png(file, s.Px, s.W, s.H, 2);
    }
}
