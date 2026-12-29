using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>What stands, flies and drifts among the islands, and the gear found there. The islands themselves the game paints while it runs, see IslePainter.</summary>
static partial class ArtGen
{
    static readonly Ramp Bough = Ramp.Of(0x6E5A66), Needles = Ramp.Of(0x3F7F78), SkyTile = Ramp.Of(0x4E7296), PaleWood = Ramp.Of(0xB89A80), SkyStone = Ramp.Of(0xA4AABE), Letter = Ramp.Of(0xF2E8CE), Plume = Ramp.Of(0xF4F4F8), Raven = Ramp.Of(0x34304A);

    static void SkyArt()
    {
        SkySea(); SkyProps(); SkyFlyers(); SkyItems();
    }

    /// <summary>The sea of cloud from above: folds of white, blue where it is deep. It meets itself on every side.</summary>
    static void SkySea()
    {
        uint[] deep = Steps(0x7F9CC8, 0x93AFD6, 0xA9C2E0, 0xBFD2E8, 0xD3E0EE, 0xE6ECF4);
        const int Wide = 2 * Sheet8; float Roll(float x, float y, int n, int k, int seed) => Round(x / 2, y / 2, n, k, seed);
        var c = new PixelCanvas(Wide, Wide); var q = new Random(77); var lit = new float[Wide * Wide]; var top = new float[Wide * Wide];
        for (int i = 0; i < 1700; i++)
        {
            // Heaps lie closer where the sea is high, and each hides the foot of the one behind.
            int cx = q.Next(Wide), cy = i * Wide / 1700; float dense = Roll(cx, cy, 5, 7, 611), rad = 9 + dense * 30 * (0.5f + (float)q.NextDouble() * 0.6f);
            if (dense < 0.40f) continue;
            for (int dy = -(int)rad; dy <= rad * 0.7f; dy++) for (int dx = -(int)(rad * 1.7f); dx <= rad * 1.7f; dx++)
            {
                float u = dx / (rad * 1.7f), v = dy / (dy > 0 ? rad * 0.7f : rad), d = 1 - u * u - v * v; if (d <= 0) continue;
                int x = (cx + dx + Wide * 2) % Wide, y = (cy + dy + Wide * 2) % Wide, n = y * Wide + x;
                float light = 0.42f + dense * 0.3f - v * 0.34f - u * 0.08f; if (d < 0.35f && v > 0) light = Math.Max(light - 0.05f, top[n] == 0 ? 0 : lit[n] * (1 - d / 0.35f) + light * d / 0.35f); // the foot melts away
                lit[n] = light; top[n] = 1;
            }
        }
        for (int y = 0; y < Wide; y++) for (int x = 0; x < Wide; x++) { int n = y * Wide + x; float a = Roll(x, y, 5, 9, 611), fold = Roll(x, y, 12, 26, 617), low = 0.02f + a * 0.45f + (fold - 0.5f) * 0.3f; c.Put(x, y, Pick(deep, top[n] == 0 ? low : Math.Max(low, lit[n] + (fold - 0.5f) * 0.22f), x, y)); }
        Save("ground_sky", c, 0, Wide, "ground");

        // Banks that pass between the sea and the islands.
        void Bank(string name, int w, int h, int puffs, int seed, uint[] ink, uint alpha, string kind)
        {
            var b = new PixelCanvas(w, h); var r = new Random(seed); var high = new float[w * h];
            for (int i = 0; i < puffs; i++)
            {
                float t = (float)r.NextDouble() * 2 - 1, px = w / 2f + t * w * 0.34f, rad = h * (0.42f - 0.2f * Math.Abs(t)) * (0.6f + 0.4f * (float)r.NextDouble()), py = h * 0.62f - (float)r.NextDouble() * h * 0.26f * (1 - Math.Abs(t));
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float dx = (x - px) / (rad * 1.5f), dy = (y - py) / (y > py ? rad * 0.55f : rad); float d = 1 - dx * dx - dy * dy; if (d > 0) high[y * w + x] = Math.Max(high[y * w + x], 0.12f + 0.88f * d * 0.6f + (py - y) / h * 0.75f + 0.12f); }
            }
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float v = high[y * w + x]; if (v > 0) b.Put(x, y, Pick(ink, v + (Noise(x / 6f, y / 4f, seed) - 0.5f) * 0.25f, x, y) & 0xFFFFFF | alpha << 24); }
            Save(name, b, w / 2, h / 2, kind);
        }
        uint[] white = Steps(0xA9BEDC, 0xC0D0E6, 0xD8E2F0, 0xECF1F8, 0xFCFDFF);
        Bank("sky_cloud", 260, 92, 17, 5, white, 0xE4, "ground"); Bank("sky_cloud_1", 176, 64, 12, 9, white, 0xD8, "ground"); Bank("sky_cloud_2", 110, 40, 8, 14, white, 0xC8, "ground");
        Bank("sky_storm", 230, 104, 15, 28, Steps(0x2E2E50, 0x3E3E66, 0x54567E, 0x70749A, 0xA6ACC6), 0xF0, "lit");
    }

    static void SkyProps()
    {
        void Pad(PixelCanvas c, float x, float y, float w, float h, int seed) // a flat plate of needles, light on top
        {
            c.Blob(x - w, y + 2, x - w * 0.8f, y - h * 0.7f, x - w * 0.2f, y - h, x + w * 0.4f, y - h * 0.95f, x + w, y - h * 0.2f, x + w * 0.7f, y + h * 0.35f, x, y + h * 0.5f, x - w * 0.7f, y + h * 0.4f).Shade(Needles, 0.7f, true, 0.34f, 0.6f);
            var q = new Random(seed); for (int i = 0; i < w * 1.5f; i++) { float a = -w + (float)q.NextDouble() * w * 2, b = -h + (float)q.NextDouble() * h * 1.3f; c.Stroke(2, 1, x + a, y + b, x + a + q.Next(-3, 4), y + b - 5).Within().Fill(b < -h * 0.25f ? Needles.Lite : i % 4 == 0 ? Needles.Line : Needles.Dark); }
        }
        Prop("sky_pine", -104, -218, 104, 26, c =>
        {
            c.Stroke(24, 9, -4, 12, -14, -40, 14, -86, 2, -136, 26, -176).Shade(Bough, 0.2f, true, 0.26f, 0.6f); c.Stroke(11, 5, 6, -96, 46, -112, 72, -108).Shade(Bough, 0.2f, true); c.Stroke(10, 5, -8, -62, -48, -80, -74, -78).Shade(Bough, 0.2f, true);
            foreach (float x in new[] { -22f, 16f, 30f }) c.Stroke(8, 3, x * 0.3f, 6, x, 16).Shade(Bough, 0.1f, true); Grain(c, Bough, 14, -14, 20, -130, 0, 3); c.Oval(-4, -34, 5, 7).Within().Fill(Bough.Line);
            Pad(c, -60, -88, 40, 22, 1); Pad(c, 62, -120, 38, 21, 2); Pad(c, -20, -142, 42, 23, 3); Pad(c, 30, -186, 40, 24, 4); Mossy(c, 0, 4, 20, 12, 6);
        }, 40);
        Prop("sky_rock", -62, -92, 62, 30, c => { c.Blob(-50, 16, -48, -26, -26, -70, 4, -80, 34, -52, 52, -10, 48, 18, 0, 26).Shade(SkyStone, 0.5f, true, 0.3f, 0.58f); c.Poly(-26, -70, 4, -80, 12, -50, -14, -40).Within().Fill(SkyStone.Lite); c.Stroke(2, 2, 12, -50, 20, -18, 10, 14).Within().Fill(SkyStone.Line); c.Stroke(2, 2, -14, -40, -30, -8).Within().Fill(SkyStone.Dark); Mossy(c, -20, 12, 42, 16, 5); Mossy(c, -10, -72, 24, 9, 8); }, 50);
        Prop("sky_stone", -44, -44, 44, 20, c => { c.Blob(-34, 8, -30, -16, -10, -28, 10, -20, 14, 6, -8, 14).Shade(SkyStone, 0.5f, true, 0.3f, 0.58f); c.Blob(6, 12, 8, -8, 22, -14, 36, -2, 34, 12).Shade(SkyStone.Darker(0.1f), 0.5f, true, 0.3f, 0.6f); Mossy(c, -14, 8, 26, 10, 7); }, 34);
        Prop("sky_bush", -54, -68, 54, 18, c =>
        {
            Ramp leaf = Ramp.Of(0x5E8E86), bloom = Ramp.Of(0xB8C4F4); foreach (var (x, y, r) in new[] { (-24f, -14f, 24f), (24f, -14f, 25f), (0f, -32f, 29f) }) c.Oval(x, y, r, r * 0.82f).Shade(leaf, 0.7f, true, 0.3f, 0.6f);
            var q = new Random(31); for (int i = 0; i < 46; i++) { double a = q.NextDouble() * 6.28; float t = (float)Math.Sqrt(q.NextDouble()); float x = (float)Math.Cos(a) * t * 44, y = -22 + (float)Math.Sin(a) * t * 32; c.Oval(x, y, 3, 2).Within().Fill(i % 3 == 0 ? leaf.Dark : leaf.Lite); if (i % 3 == 0) { c.Oval(x, y - 2, 4, 3.6f).Within().Shade(bloom, 0.6f); c.Dot(x, y - 2, 0xFFFFF2B8); } }
        }, 38);
        Prop("sky_stake", -120, -236, 120, 46, c =>
        {
            Ramp post = Ramp.Of(0x8A5E50);
            c.Blob(-76, 30, -70, 2, 0, -10, 70, 2, 76, 30, 0, 40).Shade(SkyStone.Darker(0.15f), 0.4f, true); c.Poly(-34, 12, -30, -204, 30, -204, 34, 12, 0, 22).Shade(post, 0.15f, true, 0.26f, 0.6f); Grain(c, post, 26, -28, 28, -196, 4, 12); c.Oval(0, -204, 30, 12).Shade(Ramp.Of(0xC09478), 0.5f, true); c.Oval(0, -204, 17, 6).Fill(post.Dark); c.Oval(0, -204, 11, 3.6f).Fill(0xC09478);
            foreach (float y in new[] { -176f, -62f }) { c.Box(-36, y, 72, 13).Shade(Iron, 0.2f, true); for (int i = 0; i < 5; i++) c.Oval(-28 + i * 14, y + 6, 3, 3).Within().Fill(Iron.Shine); }
            // Three ropes, as thick as an arm, go down over the edge.
            for (int k = 0; k < 4; k++) c.Stroke(13, 13, -37, -146 + k * 14, 0, -138 + k * 14, 37, -146 + k * 14).Shade(Rope, 0.3f, true, 0.24f, 0.6f);
            foreach (int m in new[] { -1, 1 }) { c.Stroke(12, 12, m * 32, -118 + (m + 1) * 7, m * 70, -52, m * 114, 26).Shade(Rope, 0.3f, true, 0.24f, 0.6f); for (int i = 0; i < 9; i++) { float t = i / 9f, x = m * (36 + 76 * t), y = -112 + 134 * t; c.Stroke(2, 2, x - 5, y - 4, x + 4, y + 5).Within().Fill(Rope.Dark); } }
            c.Stroke(3, 3, 0, -104, 0, -86).Fill(0xB93A3E); c.Poly(-9, -88, 9, -88, 13, -68, -13, -68).Shade(Brass, 0.4f, true); Mossy(c, 0, 24, 60, 14, 5);
        });
        Prop("sky_house", -132, -214, 132, 54, c =>
        {
            Walls(c, -84, 84, -92, 22, Ramp.Of(0xD6C8B4), 47); c.Box(-90, 14, 180, 14).Shade(SkyStone, 0.2f, true); c.Box(-24, -70, 44, 88).Shade(OldWood, 0.1f, true); c.Stroke(2, 2, -2, -68, -2, 16).Within().Fill(OldWood.Line); c.Box(38, -58, 28, 26).Fill(0x33304A); c.Box(41, -55, 22, 20).Fill(0xF0C070); c.Stroke(2, 2, 52, -56, 52, -34).Fill(OldWood.Dark);
            Tiled(c, -122, 122, -88, -160, 44, SkyTile); c.Stroke(5, 5, 62, -140, 62, -204).Shade(Wood, 0, true); foreach (int k in new[] { 0, 1, 2, 3 }) { c.Set(62, -200, 24 + k * 90); c.Blob(0, -3, 24, -12, 28, 0, 0, 4).Shade(Ramp.Of(k % 2 == 0 ? 0xD8604A : 0xF0E0B8), 0.2f, true); c.Reset(); } // a wheel for the wind
            for (int i = 0; i < 3; i++) Hoop(c, Rope, 5, -66, -46 + i * 4, 13, 16); c.Stroke(9, 8, -58, 32, -46, 40, 0, 44, 40, 40).Shade(Rope, 0.2f, true); 
        });
        Prop("sky_ropes", -64, -66, 64, 26, c => { foreach (var (x, y, r) in new[] { (-22f, 2f, 34f), (28f, 6f, 28f), (2f, -22f, 32f) }) for (int k = 0; k < 4; k++) { c.Oval(x, y - k * 7, r, r * 0.42f).Shade(k % 2 == 0 ? Rope : Rope.Darker(0.12f), 0.6f, true, 0.3f, 0.56f); if (k == 3) c.Oval(x, y - k * 7, r * 0.44f, r * 0.16f).Fill(0x4A3A40); } c.Stroke(8, 5, 40, 10, 54, 16, 46, 22).Shade(Rope, 0.2f, true); c.Stroke(5, 5, -50, -4, -58, -34, -44, -38).Shade(Iron, 0.4f, true); }, 52);
        Prop("sky_letterhouse", -172, -322, 172, 64, c =>
        {
            c.Box(-128, 22, 256, 26).Shade(SkyStone, 0.1f, true); c.Box(-60, 38, 120, 18).Shade(SkyStone, 0.2f, true); Walls(c, -114, 114, -96, 26, Ramp.Of(0xCDBFAE), 43);
            c.Box(-92, -88, 184, 112).Fill(0x2A2440); // open to the front, and shelves all the way back
            var q = new Random(77); for (int row = 0; row < 5; row++) for (int k = 0; k < 11; k++) { float x = -88 + k * 16.4f, y = -84 + row * 21; if (k > 3 && k < 7 && row > 2) continue; c.Box(x, y, 14.6f, 19).Shade(OldWood.Darker(0.25f), 0); int n = q.Next(4); for (int i = 0; i < n; i++) c.Box(x + 2 + i * 3.4f, y + 5 + q.Next(4), 2.6f, 12).Within().Fill(i % 3 == 2 ? 0xFFE0C8A8u : Letter.Base); if (q.Next(5) == 0) c.Box(x + 4, y + 8, 5, 4).Within().Fill(0xB93A3E); }
            foreach (int m in new[] { -1, 1 }) { c.Stroke(12, 12, m * 98, -100, m * 98, 32).Shade(Ramp.Of(0x8A4A48), 0, true); c.Stroke(11, 11, m * 30, -96, m * 30, 34).Shade(Ramp.Of(0x8A4A48), 0, true); }
            Tiled(c, -160, 160, -92, -158, 40, SkyTile); Walls(c, -66, 66, -206, -150, Ramp.Of(0xCDBFAE), 45); foreach (float x in new[] { -46f, -11f, 24f }) { c.Box(x, -194, 22, 30).Fill(0x2A2440); c.Box(x + 3, -191, 16, 24).Fill(0xF4D494); c.Stroke(2, 2, x + 11, -192, x + 11, -166).Fill(OldWood.Dark); } Tiled(c, -108, 108, -200, -262, 40, SkyTile);
            c.Stroke(4, 4, 0, -262, 0, -300).Shade(Brass, 0.3f, true); c.Oval(0, -304, 7, 7).Shade(Brass, 0.7f, true);
            // Kites hang from the eaves with nothing left to carry.
            int[] ink = { 0xD8604A, 0x5A8CC0, 0xE8B848, 0x7AA870 }; float[] at = { -138, -112, 116, 142 };
            for (int i = 0; i < 4; i++) { float x = at[i], y = -56 + i % 2 * 14; c.Stroke(1.4f, 1.4f, x, -86, x, y - 14).Fill(Rope.Dark); c.Poly(x, y - 18, x + 14, y, x, y + 20, x - 14, y).Shade(Ramp.Of(ink[i]), 0.1f, true); c.Stroke(1.4f, 1.4f, x, y - 16, x, y + 18).Fill(Letter.Lite); c.Stroke(2, 1.4f, x, y + 20, x - 5, y + 32, x + 4, y + 44).Fill(Letter.Base); }
        });
        Prop("sky_nest", -98, -108, 98, 44, c =>
        {
            c.Blob(-64, 30, -56, -14, 0, -30, 56, -14, 64, 30, 0, 38).Shade(SkyStone, 0.3f, true); c.Oval(0, -38, 82, 32).Shade(Ramp.Of(0xA88860), 0.5f, true); var q = new Random(5); for (int i = 0; i < 80; i++) { double a = q.NextDouble() * 6.28; float x = (float)Math.Cos(a) * 74, y = -38 + (float)Math.Sin(a) * 26; c.Stroke(3, 1.6f, x, y, x + q.Next(-26, 27), y + q.Next(-9, 10)).Fill(i % 3 == 0 ? Straw.Lite : i % 3 == 1 ? Straw.Dark : OldWood.Base); }
            c.Oval(0, -46, 52, 17).Fill(0x4E4048); foreach (var (x, y) in new[] { (-20f, -50f), (12f, -48f) }) c.Oval(x, y, 13, 16).Shade(Plume, 0.6f, true); c.Blob(-4, -46, 8, -66, 16, -72, 10, -54, 4, -42).Shade(Plume, 0.2f); for (int i = 0; i < 4; i++) c.Stroke(4, 1, -40 + i * 26, -22 + i % 2 * 6, -52 + i * 28, -4).Fill(Plume.Lite);
        });
        Prop("sky_roost", -98, -236, 98, 44, c => // two rails, and somebody asleep on the higher one
        {
            c.Oval(0, 22, 74, 16).Shade(SkyStone.Darker(0.1f), 0.4f, true); foreach (int m in new[] { -1, 1 }) c.Stroke(11, 9, m * 62, 24, m * 56, -132).Shade(PaleWood, 0.1f, true); foreach (float y in new[] { -124f, -58f }) c.Stroke(9, 9, -76, y, 76, y - 3).Shade(PaleWood, 0.3f, true); Binding(c, -64, -50, -128, 2); Binding(c, 50, 64, -128, 2);
            c.Stroke(4, 4, 16, -126, 18, -156).Shade(Raven, 0.2f, true); c.Blob(-34, -158, -10, -184, 22, -188, 44, -170, 34, -152, 4, -146).Shade(Plume, 0.5f, true, 0.34f, 0.7f); c.Blob(-34, -156, -58, -140, -30, -146, -6, -148).Shade(Raven, 0.3f, true); for (int i = 0; i < 3; i++) c.Stroke(2, 1, -18 + i * 14, -176, -26 + i * 14, -156).Within().Fill(Plume.Dark);
            c.Stroke(10, 7, 34, -176, 50, -200, 40, -214, 22, -204).Shade(Plume, 0.4f, true); c.Stroke(5, 5, 40, -190, 48, -202).Within().Fill(Raven.Base); c.Oval(24, -206, 8, 7).Shade(Plume, 0.5f, true); c.Oval(25, -211, 5, 3).Fill(0xD83A3A); c.Stroke(4, 1.6f, 18, -204, 2, -196).Shade(Ramp.Of(0xB8A878), 0.2f, true); c.Stroke(1.4f, 1.4f, 21, -207, 26, -206).Fill(Raven.Line); // its beak in its own back
            for (int i = 0; i < 3; i++) c.Stroke(5, 1, -46 + i * 40, 8, -56 + i * 42, 20).Fill(Plume.Lite); c.Poly(48, -46, 84, -46, 78, -20, 54, -20).Shade(Wood, 0.2f, true); 
        });
        Prop("sky_bell", -134, -272, 134, 52, c =>
        {
            Ramp frame = Ramp.Of(0x9A4A46); c.Box(-100, 18, 200, 22).Shade(SkyStone, 0.1f, true); foreach (int m in new[] { -1, 1 }) { c.Stroke(16, 14, m * 84, 26, m * 74, -184).Shade(frame, 0.1f, true); c.Stroke(8, 8, m * 78, -70, m * 104, 22).Shade(frame, 0.1f, true); } c.Stroke(15, 15, -96, -166, 96, -166).Shade(frame, 0.3f, true);
            Tiled(c, -124, 124, -186, -238, 44, SkyTile); c.Stroke(7, 7, 0, -160, 0, -140).Shade(Iron, 0.3f, true);
            c.Blob(-18, -142, 18, -142, 34, -118, 40, -60, 52, -22, 0, -12, -52, -22, -40, -60, -34, -118).Shade(Bronze, 0.6f, true, 0.3f, 0.58f, true); foreach (float y in new[] { -112f, -70f, -34f }) c.Stroke(3, 3, -50, y, 0, y + 5, 50, y).Within().Fill(Bronze.Dark); for (int i = 0; i < 8; i++) c.Oval(-28 + i % 4 * 18.6f, -98 + i / 4 * 13, 3.4f, 3.4f).Within().Fill(Bronze.Shine); c.Blob(-12, -58, 12, -58, 14, -42, -14, -42).Within().Fill(Bronze.Dark); c.Oval(0, -17, 40, 6).Fill(0x2E2838);
            Mossy(c, 18, -40, 26, 20, 5); c.Stroke(3, 3, 96, -166, 96, -86).Shade(Rope, 0, true); c.Stroke(12, 12, 60, -84, 122, -82).Shade(Wood, 0.4f, true); // the beam that rings it
        });
        Prop("sky_gatepost", -58, -296, 74, 34, c => // it carries its half of a beam that nobody finished
        {
            c.Blob(-44, 22, -40, -10, 0, -16, 40, -10, 44, 22, 0, 28).Shade(SkyStone.Darker(0.12f), 0.4f, true); c.Poly(-24, 6, -20, -232, 20, -232, 24, 6, 0, 12).Shade(SkyStone, 0.2f, true, 0.28f, 0.6f);
            for (int i = 0; i < 6; i++) c.Stroke(4, 3, -20, -30 - i * 34, 0, -46 - i * 34, 20, -38 - i * 34).Within().Fill(i % 2 == 0 ? SkyStone.Dark : SkyStone.Lite); for (int i = 0; i < 5; i++) c.Oval(-8 + i % 2 * 14, -52 - i * 38, 7, 6).Within().Shade(SkyStone, 0.8f); // clouds cut into it
            c.Poly(-46, -232, 66, -236, 58, -222, 64, -210, -46, -208).Shade(SkyStone, 0.3f, true); c.Poly(-38, -262, 40, -264, 50, -252, 42, -240, -38, -238).Shade(SkyStone.Darker(0.08f), 0.3f, true); Tiled(c, -56, 50, -262, -286, 18, SkyTile); Mossy(c, -10, 4, 30, 16, 3); Mossy(c, 10, -230, 34, 9, 7); c.Stroke(2, 2, 36, -210, 40, -190).Fill(Leaf.Dark);
        }, 0);
        Prop("sky_rule", -52, -146, 52, 30, c => { c.Blob(-42, 18, -38, -6, 38, -6, 42, 18, 0, 24).Shade(SkyStone.Darker(0.15f), 0.4f, true); c.Blob(-30, 4, -32, -112, -14, -130, 14, -130, 32, -112, 30, 4).Shade(SkyStone, 0.3f, true, 0.28f, 0.62f); for (int k = 0; k < 3; k++) for (int i = 0; i < 6; i++) { float x = 18 - k * 18, y = -104 + i * 16; c.Stroke(2.4f, 2.4f, x - 5, y, x + 5, y).Fill(SkyStone.Line); c.Stroke(2.4f, 2.4f, x + (i + k) % 3 * 3 - 3, y - 4, x, y + 6).Fill(SkyStone.Line); } c.Stroke(2, 2, -30, -40, -12, -24, -16, 2).Within().Fill(SkyStone.Dark); Mossy(c, 0, 8, 34, 14, 4); }, 40);
        Prop("sky_root", -170, -226, 170, 62, c =>
        {
            Ramp heart = Ramp.Of(0x6E7296), slice = Ramp.Of(0xC6D2E8);
            c.Blob(-150, 34, -156, -26, -128, -96, -100, -132, 96, -170, 134, -108, 156, -20, 148, 36, 60, 52, -70, 52).Shade(heart, 0.4f, true, 0.28f, 0.6f);
            c.Poly(-124, -104, -98, -138, 94, -178, 128, -122, 20, -92).Shade(slice, 0.1f, true, 0.5f, 0.9f); for (int i = 0; i < 6; i++) c.Stroke(2, 2, -96 + i * 14, -128 - i * 6, 8 + i * 18, -100 - i * 8).Within().Fill(i % 2 == 0 ? slice.Dark : slice.Shine); // one stroke went through here
            for (int i = 0; i < 9; i++) { float x = -130 + i * 32; c.Stroke(3, 2, x, -70 - i % 3 * 12, x + 8, -30, x - 4, 20).Within().Fill(heart.Line); c.Stroke(2, 2, x + 5, -66, x + 12, -32).Within().Fill(heart.Lite); }
            foreach (var (x, y, u, v) in new[] { (-130f, 10f, -168f, 44f), (-60f, 36f, -84f, 58f), (40f, 40f, 58f, 58f), (130f, 14f, 166f, 46f) }) c.Stroke(20, 8, x, y - 24, (x + u) / 2, y, u, v).Shade(heart.Darker(0.1f), 0.3f, true);
            for (int i = 0; i < 13; i++) { float t = i / 12f, x = -146 + 292 * t, y = -20 + (float)Math.Sin(t * 3.14) * 34; if (i % 2 == 0) c.Oval(x, y, 15, 8).Shade(Iron, 0.5f, true); else c.Oval(x, y, 8, 9).Shade(Iron.Darker(0.15f), 0.5f, true); } // a chain with nothing at either end
            Mossy(c, -70, 30, 60, 22, 6); Mossy(c, 90, 24, 50, 26, 9);
        });
        Prop("sky_shelf", -64, -116, 64, 20, c =>
        {
            foreach (float x in new[] { -50f, 50f }) c.Stroke(7, 7, x, -104, x, 10).Shade(OldWood, 0, true); foreach (float y in new[] { -88f, -50f, -12f }) c.Box(-56, y, 112, 7).Shade(PaleWood, 0.3f, true); c.Poly(-62, -104, 62, -104, 54, -114, -54, -114).Shade(SkyTile, 0.2f, true);
            foreach (int k in new[] { 0, 1, 2, 3 }) { c.Set(-30, -66, k * 90 + 20); c.Blob(0, -2, 13, -7, 15, 0, 0, 3).Shade(Ramp.Of(k % 2 == 0 ? 0xD8604A : 0xF0E0B8), 0.2f, true); c.Reset(); } c.Blob(2, -52, 6, -66, 22, -68, 42, -58, 42, -52).Shade(Ramp.Of(0xE8EEF6), 0.6f, true); Hoop(c, Rope, 6, -28, -24, 15, 10); c.Blob(14, -14, 10, -32, 20, -42, 30, -32, 28, -14).Shade(Ramp.Of(0x7AB4B0), 0.6f, true); c.Stroke(4, 4, 20, -42, 20, -46).Fill(OldWood.Dark);
        }, 48);
        Prop("loot_kite", -58, -64, 58, 18, c => { c.Set(0, 0, -16); c.Poly(-46, -14, 4, -54, 44, -18, -4, 10).Shade(Ramp.Of(0xE8DCC0), 0.1f, true); c.Poly(4, -54, 44, -18, 2, -20).Within().Fill(0x5A8CC0); c.Poly(-46, -14, 2, -20, -4, 10).Within().Fill(0xD8604A); c.Stroke(2, 2, 4, -52, -4, 8).Within().Fill(OldWood.Dark); c.Stroke(2, 2, -44, -14, 42, -18).Within().Fill(OldWood.Dark); c.Reset(); c.Blob(-24, 8, -22, -14, -4, -20, 18, -14, 22, 8).Shade(Ramp.Of(0xB08A6A), 0.5f, true); c.Stroke(3, 3, -14, -14, 0, -6, 14, -14).Fill(0xB93A3E); c.Stroke(2, 2, 22, 4, 38, 8, 50, 2).Fill(Letter.Base); }, 44);
    }

    static void SkyFlyers()
    {
        Prop("foe_windling", -86, -186, 86, 20, c =>
        {
            Ramp wind = Ramp.Of(0xA8DCD4), core = Ramp.Of(0x4E9AA0);
            for (int i = 0; i < 9; i++) { float t = i / 8f, y = 2 - t * 146, w = 14 + t * 54 + (i % 2 == 0 ? 6 : 0), off = (float)Math.Sin(i * 1.3f) * 9; c.Blob(off - w, y, off - w * 0.6f, y - 14, off + w * 0.6f, y - 14, off + w, y, off + w * 0.5f, y + 11, off - w * 0.5f, y + 11).Shade(i % 2 == 0 ? wind : core, 0.5f, false, 0.36f, 0.66f); c.Stroke(3, 1.4f, off - w * 0.8f, y + 3, off, y + 8, off + w * 0.7f, y + 1).Within().Fill(wind.Shine); }
            foreach (float x in new[] { 8f, 36f }) { c.Blob(x - 8, -112, x, -120, x + 9, -110, x, -106).Fill(0x1E2C44); c.Oval(x + 1, -112, 3, 3).Fill(0xFFF4B8); }
            c.Stroke(4, 2, -56, -150, -78, -164, -70, -178, -52, -172).Fill(wind.Lite); c.Stroke(4, 2, 56, -146, 80, -156, 76, -172).Fill(wind.Lite); 
            foreach (var (x, y, k) in new[] { (-58f, -70f, 0), (62f, -86f, 1), (-40f, -28f, 2), (40f, -36f, 0) }) { c.Set(x, y, x * 2); c.Blob(-8, 0, 0, -5, 9, 0, 0, 5).Shade(Ramp.Of(k == 0 ? 0xE89A4A : k == 1 ? 0xD8604A : 0x8AB858), 0.3f, true); c.Reset(); }
        }, 40);
        Prop("foe_husk", -108, -214, 108, 18, c => // clothes that stand by themselves
        {
            Ramp robe = Ramp.Of(0x7484AC), lining = Ramp.Of(0x2A2844), hem = Ramp.Of(0xC8D0E4);
            c.Poly(-26, -148, 30, -148, 40, -80, 58, -8, 34, 4, 20, -6, 4, 8, -14, -4, -34, 6, -52, -8, -34, -84).Shade(robe, 0.3f, true, 0.3f, 0.6f); c.Poly(-2, -146, 14, -146, 26, 0, 4, 8, -8, -2).Within().Fill(lining.Base); for (int i = 0; i < 6; i++) c.Stroke(2, 2, -24 + i * 11, -120, -40 + i * 17, -4).Within().Fill(i % 2 == 0 ? robe.Dark : robe.Lite); c.Stroke(5, 5, -52, -6, -14, 0, 20, -4, 58, -8).Within().Fill(hem.Base);
            foreach (int m in new[] { -1, 1 }) { c.Blob(m * 22, -146, m * 60, -140, m * 98, -112, m * 102, -62, m * 76, -56, m * 62, -88, m * 30, -108).Shade(m < 0 ? robe.Darker(0.18f) : robe, 0.3f, true, 0.3f, 0.6f); c.Blob(m * 74, -58, m * 102, -66, m * 98, -80, m * 78, -72).Fill(lining.Base); c.Stroke(4, 4, m * 74, -56, m * 102, -62).Fill(hem.Base); }
            c.Box(-32, -98, 68, 12).Shade(Ramp.Of(0xB05A5A), 0.2f, true); c.Stroke(5, 3, 14, -90, 20, -62, 14, -44).Shade(Ramp.Of(0xB05A5A), 0.2f); c.Blob(-24, -146, -16, -168, 2, -174, 22, -168, 32, -146, 4, -136).Fill(lining.Base); c.Stroke(7, 7, -24, -146, -18, -168, 2, -175).Shade(hem, 0.3f, true); c.Stroke(7, 7, 32, -146, 24, -168, 2, -175).Shade(hem, 0.3f, true); // the collar still keeps the shape of a neck
            foreach (var (x, y) in new[] { (-2f, -156f), (11f, -156f) }) { c.Oval(x, y, 3, 2.4f).Fill(0xBFE8FF); }
            c.Set(4, -196, -8); c.Poly(-20, 4, -14, -10, 14, -10, 20, 4).Shade(Raven, 0.3f, true); c.Stroke(3, 3, -24, 2, 24, 0).Shade(Brass, 0.4f); c.Reset(); // and a cap, a hand above it
        }, 44);
        void Kite(string name, int sway) => Prop(name, -56, -66, 56, 92, c =>
        {
            c.Poly(0, -58, 42, -14, 0, 30, -42, -14).Shade(Ramp.Of(0xF2E6C8), 0.1f, true); c.Poly(0, -58, 42, -14, 0, -14).Within().Shade(Ramp.Of(0xD8503E), 0.1f); c.Poly(-42, -14, 0, -14, 0, 30).Within().Shade(Ramp.Of(0xE8A83E), 0.1f); c.Oval(0, -14, 11, 11).Within().Fill(0xFFF6E0); c.Oval(0, -14, 5, 5).Within().Fill(0x3A3452); c.Stroke(2, 2, 0, -56, 0, 28).Within().Fill(OldWood.Dark); c.Stroke(2, 2, -40, -14, 40, -14).Within().Fill(OldWood.Dark);
            c.Stroke(3, 2, 0, 30, -8 * sway, 44, 8 * sway, 58, -4 * sway, 72).Fill(0xF6EEDC); foreach (var (x, y) in new[] { (-7f, 43f), (7f, 57f) }) c.Poly(x * sway - 9, y - 4, x * sway + 9, y + 4, x * sway + 9, y - 4, x * sway - 9, y + 4).Shade(Ramp.Of(0xD8503E), 0.1f, true);
            c.Set(-4 * sway, 78, 12 * sway); c.Box(-13, -8, 26, 17).Shade(Letter, 0.1f, true); c.Poly(-13, -8, 0, 3, 13, -8).Fill(Letter.Dark); c.Oval(0, 2, 3, 3).Fill(0xB93A3E); c.Reset();
        });
        Kite("sky_kite", 1); Kite("sky_kite_1", -1);
        void Crane(string name, bool up) => Prop(name, -122, -112, 128, 74, c =>
        {
            void Wing(float x, float s, Ramp r) { if (up) { c.Blob(x - 26, -6, x - 58 * s, -62, x - 70 * s, -104, x - 22, -86, x + 22, -30, x + 26, -4).Shade(r, 0.5f, true, 0.34f, 0.72f); for (int i = 0; i < 5; i++) c.Stroke(8, 3, x - 30 * s - i * 6, -58 - i * 3, x - 66 * s + i * 10, -98 - i % 2 * 6).Within().Fill(Raven.Base); } else { c.Blob(x - 26, -4, x - 56 * s, 34, x - 52 * s, 68, x - 10, 52, x + 26, 10).Shade(r, 0.5f, true, 0.34f, 0.72f); for (int i = 0; i < 5; i++) c.Stroke(8, 3, x - 26 * s - i * 5, 36, x - 52 * s + i * 11, 64 - i * 3).Within().Fill(Raven.Base); } }
            Wing(16, 0.8f, Plume.Darker(0.16f)); foreach (float y in new[] { 0f, 6f }) c.Stroke(4, 3, -40, y, -88, y + 8, -118, y + 7).Shade(Raven, 0.2f, true); c.Blob(-48, 0, -18, -14, 24, -14, 52, -6, 30, 10, -14, 12).Shade(Plume, 0.6f, true, 0.34f, 0.7f); c.Blob(-44, -4, -72, 0, -66, 10, -36, 8).Shade(Raven, 0.3f, true);
            c.Stroke(11, 6, 44, -8, 70, -16, 94, -14).Shade(Plume, 0.4f, true); c.Stroke(5, 4, 62, -11, 88, -10).Within().Fill(Raven.Base); c.Oval(98, -15, 8, 7).Shade(Plume, 0.5f, true); c.Oval(98, -20, 5.4f, 3).Fill(0xD83A3A); c.Stroke(4.4f, 1.6f, 104, -14, 126, -10).Shade(Ramp.Of(0xC8B070), 0.2f, true); c.Dot(100, -16, 0xFF1A1628); Wing(-2, 1, Plume);
        });
        Crane("sky_crane", true); Crane("sky_crane_1", false);
        Prop("sky_mote", -26, -26, 26, 26, c => { c.Blob(0, -13, 7, 0, 5, 9, 0, 12, -5, 9, -7, 0).Fill(0x9CF4E4); c.Oval(-1, 3, 3.4f, 4.4f).Fill(0xF4FFFC); }, 0, "unlit", false, c => Halo(c, 0, 1, 22, 0x7FEBDC));
        // A ring lies in the air: its far half is thinner. The next one to pass is bright, the rest are pale.
        void Ring(string name, uint a, uint b, float thick) { var c = new PixelCanvas(180, 120); for (int i = 0; i < 700; i++) { double t = i / 700.0 * 6.2832; float near = (float)(Math.Sin(t) * 0.5 + 0.5), w = 2 + thick * near; float x = 90 + (float)Math.Cos(t) * 80, y = 60 + (float)Math.Sin(t) * 50; for (float k = -w; k <= w; k += 0.8f) { float n = Noise(x / 5, (y + k) / 3, 8); if (Math.Abs(k) > w * (0.5f + n * 0.6f)) continue; c.Put((int)Math.Round(x), (int)Math.Round(y + k), Math.Abs(k) < w * 0.35f ? a : b); } } Save(name, c, 90, 60, "unlit"); }
        Ring("sky_ring", 0xFFFFF6CCu, 0xC8F6C85Cu, 4); Ring("sky_ring_far", 0x90FFFFFFu, 0x60BFD8F4u, 2.4f);
        // Wind that goes straight up out of a field.
        for (int f = 0; f < 3; f++)
        {
            var c = new PixelCanvas(110, 250); var r = new Random(90);
            for (int y = 0; y < 238; y++) for (int x = 0; x < 110; x++) { float w = 18 + y * -0.09f + 24, d = Math.Abs(x - 55) / (w + 8 * (float)Math.Sin(y / 23.0 + f * 2.1)); if (d > 1) continue; float band = (float)Math.Sin((y + f * 13.3f) / 40.0 * 6.2832 + (x - 55) * 0.02 + d * d * 1.7); if (band < 0.45f - (1 - d) * 0.2f) continue; float fade = Math.Min(1, y / 70f) * (0.35f + 0.65f * (1 - d)); if ((Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16 > fade * 1.1f) continue; c.Put(x, y, band > 0.86f ? 0xE8FFFFFFu : 0x90C4F0ECu); }
            for (int i = 0; i < 12; i++) { int px = 28 + r.Next(54), y0 = r.Next(238), y = ((y0 - f * 9) % 230 + 230) % 230 + 6; uint k = new[] { 0xFF8CBA58u, 0xFFE0B848u, 0xFFF4EEE0u }[i % 3]; c.Put(px, y, k); c.Put(px + 1, y, k); c.Put(px + 1, y - 1, k); }
            Save("sky_updraft" + (f == 0 ? "" : "_" + f), c, 55, 236, "unlit");
        }
    }

    static void SkyItems()
    {
        Ramp silver = Ramp.Of(0xB4C4DC), gauze = Ramp.Of(0xD8E4F0), sky = Ramp.Of(0x7AA0CC), lead = Ramp.Of(0x6A7490), jade = Ramp.Of(0x5CCEBA), silk = Ramp.Of(0xC86A70);
        Item("weapon_featheredge", c => { c.Set(0, 0, -45); c.Blob(-14, -4, 20, -11, 46, -7, 60, 2, 40, 6, -14, 4).Shade(Ramp.Of(0xDCE8F4), 0.7f, false, 0.4f, 0.66f, true); for (int i = 0; i < 6; i++) c.Stroke(1.6f, 1, -4 + i * 9, 0, 4 + i * 9, -9).Within().Fill(silver.Dark); c.Stroke(2, 2, -12, 0, 54, 1).Within().Fill(0xFFFFFF); c.Stroke(10, 9, -48, 0, -16, 0).Shade(Ramp.Of(0x4E7296), 0.4f); c.Blob(-20, 0, -14, -14, -9, -4, -9, 4, -14, 14).Shade(Brass, 0.6f); c.Stroke(4, 1, -48, 2, -56, 12, -48, 20).Fill(0xD8604A); });
        Item("weapon_anchorhook", c => { c.Set(0, 0, -45); c.Stroke(10, 10, -54, 0, 18, 0).Shade(Wood.Darker(0.1f), 0.4f); c.Stroke(14, 12, 12, 0, 40, 0).Shade(lead, 0.5f); c.Stroke(12, 4, 38, 0, 50, -14, 40, -34, 18, -34).Shade(lead, 0.5f, false, 0.36f, 0.62f, true); c.Poly(24, -24, 8, -36, 24, -44).Shade(lead, 0.4f); c.Poly(38, 6, 50, 4, 46, 18, 38, 14).Shade(lead.Darker(0.2f), 0.2f); Hoop(c, Iron, 5, -52, 0, 9, 9); for (int i = 0; i < 3; i++) c.Stroke(4, 4, -30 + i * 12, -6, -26 + i * 12, 6).Within().Fill(Rope.Lite); });
        Item("head_gauze", c => { c.Blob(-34, -14, -24, -40, 4, -46, 30, -34, 36, -10, 0, -2).Shade(Ramp.Of(0xE6D8B4), 0.5f); c.Stroke(7, 7, -40, -10, 0, 0, 42, -8).Shade(Ramp.Of(0xC8B488), 0.4f); c.Blob(-38, -8, 0, 2, 40, -6, 34, 30, 24, 44, 0, 38, -22, 46, -34, 28).Shade(gauze, 0.3f); for (int i = 0; i < 7; i++) c.Stroke(2, 1.4f, -30 + i * 10, -2, -30 + i * 10 + (i % 2 * 4 - 2), 40).Within().Fill(i % 2 == 0 ? gauze.Shine : gauze.Dark); c.Reset(); for (int i = 0; i < 40; i++) { int x = 4 + i * 7 % 28, y = 18 + i * 5 % 15; if (c.At(x, y) >> 24 == 255) c.Put(x, y, 0xFFB4C8E0); } });
        Item("robe_plume", c => { c.Poly(Coat).Shade(Plume, 0.2f); for (int row = 0; row < 6; row++) for (int k = 0; k < 9; k++) { float x = -46 + k * 12 + row % 2 * 6, y = -28 + row * 13; bool raven = row == 3 && k == 6; c.Blob(x - 5, y, x, y - 3, x + 5, y, x, y + 14).Within().Shade(raven ? Raven : row % 2 == 0 ? Plume : gauze, 0.5f); } c.Stroke(6, 6, -14, -36, 0, -20, 14, -36).Shade(Raven, 0.2f); c.Stroke(7, 7, -26, 6, 26, 6).Within().Shade(silk, 0); });
        Item("hands_towline", c => { c.Poly(Mitt).Shade(Ramp.Of(0xB08A64), 0.4f); c.Stroke(8, 8, -24, 26, 2, 12, 34, 0).Within().Fill(0x5A3438); c.Stroke(4, 4, -22, 26, 2, 13, 34, 1).Within().Fill(0x34242E); c.Stroke(9, 9, -19, 34, 19, 34).Shade(Rope, 0.2f); for (int i = 0; i < 5; i++) c.Stroke(2, 2, -16 + i * 8, 30, -13 + i * 8, 38).Within().Fill(Rope.Dark); });
        Item("belt_kitecord", c => { int[] k = { 0xD8604A, 0xE8B848, 0x5A8CC0, 0x7AA870, 0xF0E4CC }; for (int i = 0; i < 20; i++) { double a = i / 20.0 * 6.2832; float x = (float)Math.Cos(a) * 42, y = -6 + (float)Math.Sin(a) * 22; c.Oval(x, y, 8, 6.6f).Shade(Ramp.Of(k[i % 5]), 0.6f); } c.Stroke(4, 2, 8, 18, 14, 34, 6, 46).Fill(0xF0E4CC); c.Poly(6, 20, 22, 32, 10, 46, -4, 34).Shade(Ramp.Of(0xE8B848), 0.2f); c.Poly(6, 20, 22, 32, 8, 33).Fill(0xD8604A); });
        Item("ring_mutebell", c => { Hoop(c, silver, 10, 0, 14, 30, 28); c.Blob(-15, -16, -12, -38, 0, -46, 12, -38, 15, -16, 20, -10, -20, -10).Shade(Brass, 0.7f, false, 0.34f, 0.64f, true); c.Oval(0, -10, 17, 4).Fill(0x33283A); });
        Item("charm_raindrop", c => { c.Blob(0, -48, 12, -16, 30, 10, 26, 34, 0, 44, -26, 34, -30, 10, -12, -16).Shade(Ramp.Of(0x7CC4E8), 0.7f, false, 0.36f, 0.66f, true); c.Blob(-16, 8, -8, -6, -6, 10, -14, 24).Within().Fill(0xF4FCFF); c.Oval(11, 26, 7, 5).Within().Fill(0xBCE8FA); c.Stroke(1.6f, 1.6f, -34, 44, 34, 44).Fill(0x4E7296); });
        void Boots(Ramp shoe, Action<PixelCanvas, int> more, PixelCanvas c) { for (int k = 0; k < 2; k++) { c.Set(k == 0 ? 13 : -10, k == 0 ? -20 : 19, 0, 0.76f, 0.82f); c.Poly(Shoe).Shade(k == 0 ? shoe.Darker(0.12f) : shoe, 0.5f); more(c, k); } c.Reset(); }
        Item("feet_cloudsole", c => Boots(sky, (d, k) => { foreach (float x in new[] { -32f, -14f, 5f, 24f, 38f }) d.Oval(x, 24, 11, 8).Shade(Plume, 0.7f); d.Stroke(5, 5, -42, -9, -14, -13).Within().Fill(sky.Shine); }, c));
        Item("feet_crane", c => Boots(Plume, (d, k) => { d.Poly(-42, 14, 42, 14, 44, 24, -42, 24).Shade(Raven, 0.2f); d.Oval(34, 4, 9, 6).Fill(0xD83A3A); foreach (int m in new[] { 0, 1, 2 }) d.Stroke(6, 2, -36 + m * 7, -4, -48 + m * 3, -26 - m * 5).Shade(m == 0 ? Raven : Plume, 0.3f); }, c));
        Item("charm_vane", c => { c.Stroke(6, 5, 0, 0, 8, 48).Shade(Ramp.Of(0xA8B45E), 0.3f); int[] k = { 0xD8604A, 0xF0E0B8, 0x5A8CC0, 0xE8B848 }; for (int i = 0; i < 4; i++) { c.Set(0, -8, 18 + i * 90); c.Blob(0, -5, 20, -18, 40, -12, 36, 2, 0, 5).Shade(Ramp.Of(k[i]), 0.4f); c.Stroke(2, 2, 2, 0, 34, -6).Within().Fill(OldWood.Dark); } c.Reset(); c.Oval(0, -8, 6, 6).Shade(Brass, 0.7f); });
        Item("belt_anchor", c => { Hoop(c, Ramp.Of(0x5A4A5E), 10, 0, -18, 42, 18); Hoop(c, Iron, 5, 0, -2, 8, 8); c.Stroke(9, 9, 0, 4, 0, 40).Shade(lead, 0.5f, false, 0.36f, 0.62f, true); c.Stroke(6, 6, -14, 14, 14, 14).Shade(lead, 0.4f); c.Stroke(8, 5, -26, 22, -20, 38, 0, 45, 20, 38, 26, 22).Shade(lead, 0.5f, false, 0.36f, 0.62f, true); foreach (int m in new[] { -1, 1 }) c.Poly(m * 18, 26, m * 28, 14, m * 34, 28).Shade(lead, 0.4f); });
        Item("charm_letterash", c => { c.Blob(-30, 38, -34, 8, -12, -12, 12, -12, 34, 8, 30, 38, 0, 46).Shade(silk, 0.5f, false, 0.3f, 0.62f); c.Blob(-14, -14, -22, -34, 0, -28, 22, -34, 14, -14).Shade(silk, 0.3f); c.Stroke(6, 6, -14, -13, 14, -13).Shade(Brass, 0.3f); c.Oval(0, 16, 13, 11).Within().Fill(0x5A3044); foreach (var (x, y, s) in new[] { (-10f, -40f, 3f), (6f, -44f, 2.4f), (18f, -38f, 3f), (-2f, -36f, 2f) }) c.Oval(x, y, s, s).Fill(x > 0 ? 0xFFB45A : 0xB8B0C0); c.Oval(0, 16, 5, 4).Fill(0xFFC86A); });
        Item("robe_skein", c => { c.Poly(Coat).Shade(Ramp.Of(0xE8DCC8), 0.2f); int[] k = { 0xD8604A, 0x5A8CC0, 0xE8B848, 0x7AA870, 0xB07AB8 }; for (int i = 0; i < 15; i++) c.Stroke(2.6f, 2.6f, -50, -34 + i * 7, -10, -28 + i * 7, 14, -38 + i * 7, 50, -30 + i * 7).Within().Fill(k[i % 5]); c.Stroke(6, 6, -14, -36, 0, -18, 14, -36).Shade(Raven, 0.2f); c.Stroke(8, 8, -26, 4, 26, 4).Within().Shade(Ramp.Of(0x8A4A48), 0); c.Stroke(3, 2, 8, 6, 14, 24, 8, 38).Fill(0xD83A3A); });
        Item("charm_lastpage", c => { c.Set(0, 0, 7); c.Poly(-28, -42, 26, -44, 30, 34, 18, 44, -26, 42, -32, 10).Shade(Letter, 0.2f); c.Poly(30, 34, 18, 44, 17, 32).Fill(Letter.Dark); c.Stroke(3, 2.4f, -8, -30, -8, 22).Fill(0x3A3452); c.Stroke(3, 3, -15, -20, -1, -20).Fill(0x3A3452); c.Stroke(4, 3, 14, -2, 8, 14, 16, 24).Fill(0x5A4A62); c.Oval(6, -8, 6, 6).Fill(0x5A4A62); c.Stroke(2, 2, -22, 26, 20, 26).Fill(0x8A7A80); c.Box(14, -38, 8, 8).Fill(0xB93A3E); });
    }

    // ---- to look at ----

    /// <summary>One place among the islands, or all of them at a third of the size.</summary>
    static void SkyScene(string seed, string at, string file)
    {
        Everything();
        GameFlow flow = Loaded(seed); World world = flow.World; SkyDef def = world.Sky; world.Place = Place.Sky; PlainMap m = world.LandMap;
        bool all = at == "all"; int W = all ? (int)def.Width * Ppu : 800, H = all ? (int)def.Height * Ppu : 450;
        Vec2 mid = all ? new Vec2(def.Width / 2, def.Height / 2) : at.StartsWith("lair") ? m.Lairs[at[4] - '0'].at + new Vec2(0, 0.6f) : at == "entry" ? def.Entry : m.Ground.Points[at] + new Vec2(0, 0.6f);
        PixelCanvas s = Paper(W, H);
        int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y, bool flip = false) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(flip ? p.C.W - p.X : p.X), Y(y) - (int)Math.Round(p.Y), flip); }
        for (float y = -16; y < def.Height + 16; y += 16) for (float x = -16; x < def.Width + 16; x += 16) Put("ground_sky", x, y);
        var r = new Random(4); for (int i = 0; i < 90; i++) Put(i % 3 == 0 ? "sky_cloud" : i % 3 == 1 ? "sky_cloud_1" : "sky_cloud_2", (float)r.NextDouble() * (def.Width + 8) - 4, (float)r.NextDouble() * (def.Height + 8) - 4);
        foreach (Vec2[] road in m.Roads) for (int k = 1; k < road.Length; k++) for (int i = 0; i < 30; i++) { Vec2 way = (road[k] - road[k - 1]).NormalizedOr(new Vec2(1, 0)), a = road[k - 1] + (road[k] - road[k - 1]) * (float)r.NextDouble() + new Vec2(-way.Y, way.X) * ((float)r.NextDouble() * 3 - 1.5f); for (int q = 0; q < 46; q++) { Vec2 p = a + way * (q / 42f); s.Put(X(p.X), Y(p.Y), Ink.Mix(s.At(Math.Max(0, Math.Min(W - 1, X(p.X))), Math.Max(0, Math.Min(H - 1, Y(p.Y)))), 0xFFFFFFFF, q / 50f)); } }
        List<Isle> isles = m.Sky.Isles; var order = new List<int>(); for (int i = 0; i < isles.Count; i++) order.Add(i); order.Sort((a, b) => isles[b].At.Y.CompareTo(isles[a].At.Y));
        var clock = System.Diagnostics.Stopwatch.StartNew(); long dots = 0;
        foreach (int i in order) { PixelCanvas c = IslePainter.Paint(isles[i], i, out Vec2 corner); dots += c.Px.Length; Lay(s, c, X(corner.X), Y(corner.Y) - c.H); }
        Console.WriteLine(isles.Count + " islands, " + dots / 1000 + "k pixels, " + clock.ElapsedMilliseconds + " ms");
        var things = new List<(float y, Action draw)>();
        void Someone(Look look, Facing f, Vec2 p) => things.Add((p.Y, () => { PixelCanvas c = Person(look, new Pose { Facing = f, Time = 2.3f }); Lay(s, made["shadow"].C, X(p.X) - 17, Y(p.Y) - 7); Lay(s, c, X(p.X) - (int)c.OriginX, Y(p.Y) - (int)c.OriginY); }));
        for (int i = 0; i < m.Props.Count; i++) { int k = i; Vec2 p = m.Ground.Solid[k].Position; things.Add((p.Y, () => Put(m.Props[k], p.X, p.Y, m.Props[k] == "sky_gatepost" ? p.X > m.Ground.Points[SkyDef.Gate].X : k % 2 == 1 && IslePainter.Turns(m.Props[k])))); }
        foreach (var l in m.Lairs) things.Add((l.at.Y, () => Put("foe_" + l.foe, l.at.X, l.at.Y)));
        for (int i = 0; i < m.Ground.Nooks.Count; i++) { int k = i; things.Add((m.Ground.Nooks[k].Y, () => Put("loot_kite", m.Ground.Nooks[k].X, m.Ground.Nooks[k].Y))); }
        foreach (VillagerDef v in def.People) { Workplace w = Wardrobe.Of(v.Trade); Vec2 p = m.Ground.Points[def.Homes[v.Id]] + v.Work - new Vec2(9, 4.3f); Someone(w.Look, w.Facing, p); if (w.Prop != null) things.Add((p.Y + w.PropAt.Y, () => Put(w.Prop, p.X + w.PropAt.X, p.Y + w.PropAt.Y))); }
        things.Sort((a, b) => b.y.CompareTo(a.y));
        foreach (var t in things) t.draw();
        foreach (Vec2 p in world.Motes) Put("sky_mote", p.X, p.Y);
        if (!all)
        {
            Vec2 me = mid + new Vec2(-6.2f, -3.2f); Put("flying_sword", me.X, me.Y + 1.2f); PixelCanvas c = Person(Wardrobe.Self(true, true), new Pose { Facing = Facing.Right, Time = 2.3f }); Lay(s, c, X(me.X) - (int)c.OriginX, Y(me.Y + 1.2f) - (int)c.OriginY);
            Put("sky_kite", mid.X + 6.6f, mid.Y + 3.4f); Put("sky_crane", mid.X - 6.8f, mid.Y + 3.2f); if (at == SkyDef.Cranes) { Put("sky_ring", mid.X + 6.4f, mid.Y - 2.6f); Put("sky_storm", mid.X + 4, mid.Y + 4.2f); }
            Png(file, s.Px, W, H, 2); return;
        }
        var small = new PixelCanvas(W / 3, H / 3); for (int y = 0; y < small.H; y++) for (int x = 0; x < small.W; x++) { int a = 0, b = 0, e = 0; for (int k = 0; k < 9; k++) { uint o = s.At(x * 3 + k % 3, y * 3 + k / 3); a += (int)(o >> 16 & 255); b += (int)(o >> 8 & 255); e += (int)(o & 255); } small.Put(x, y, 0xFF000000u | (uint)(a / 9 << 16 | b / 9 << 8 | e / 9)); } Png(file, small.Px, small.W, small.H);
    }

    /// <summary>Everything of the islands side by side.</summary>
    static void SkySheet(string file)
    {
        Everything();
        PixelCanvas s = Paper(1500, 900, 0xFF8FA8CC); int x = 6, y = 6, row = 0;
        foreach (var kv in made)
        {
            bool item = kv.Key.StartsWith("item_") && Array.IndexOf(new[] { "weapon_featheredge", "weapon_anchorhook", "head_gauze", "robe_plume", "hands_towline", "belt_kitecord", "ring_mutebell", "charm_raindrop", "feet_cloudsole", "charm_vane", "feet_crane", "belt_anchor", "charm_letterash", "robe_skein", "charm_lastpage" }, kv.Key.Substring(5)) >= 0;
            if (!item && !kv.Key.StartsWith("sky_") && kv.Key != "loot_kite" && kv.Key != "foe_windling" && kv.Key != "foe_husk") continue;
            PixelCanvas c = kv.Value.C; if (x + c.W > s.W - 6) { x = 6; y += row + 6; row = 0; }
            Lay(s, c, x, y); x += c.W + 6; row = Math.Max(row, c.H);
        }
        Png(file, s.Px, s.W, s.H, 2);
    }
}
