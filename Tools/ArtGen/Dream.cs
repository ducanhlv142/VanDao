using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>Inside other people's sleep: a floor that is somebody's quilt, things out of a bedroom grown too large, and what is brought back from there.</summary>
static partial class ArtGen
{
    static readonly Ramp Night = Ramp.Of(0x4A4688), Quilted = Ramp.Of(0x8A7CB8), Moonlit = Ramp.Of(0xC8D4F8), Pillow = Ramp.Of(0xE8E0EC), PillowRose = Ramp.Of(0xD89AA4), PillowJade = Ramp.Of(0x8AC0B0), PillowGold = Ramp.Of(0xE0BC74), NightWood = Ramp.Of(0x7A5E7E), Thread1 = Ramp.Of(0xF0A878);

    static void DreamArt() { DreamFloor(); DreamProps(); DreamThings(); DreamItems(); }

    /// <summary>A quilt that goes on until it frays, and behind it the night. Kept dull, for everything that warns has to be read on it.</summary>
    static void DreamFloor()
    {
        var c = new PixelCanvas(GW, GH); var r = new Random(6100);
        const int pw = 84, ph = 66;
        int[] cloth = { 0x4C4C86, 0x5A5698, 0x474E8A, 0x6A5490, 0x465E8E, 0x5A4684, 0x4A668E };
        for (int y = 0; y < GH; y++) for (int x = 0; x < GW; x++)
        {
            float sky = y / (float)Shore;
            c.Put(x, y, Pick(Steps(0x100E2A, 0x181640, 0x242058, 0x3A2E74), sky * 0.8f + (Noise(x / 70f, y / 30f, 6101) - 0.5f) * 0.5f, x, y));
        }
        for (int i = 0; i < 700; i++) { int x = r.Next(GW), y = r.Next(GH); uint s = new[] { 0xFFFFFFFF, 0xFFB8C8FF, 0xFFFFD8B0 }[r.Next(3)]; c.Put(x, y, Ink.Mix(c.At(x, y), s, 0.3f + 0.6f * (float)r.NextDouble())); }
        // A moon that is a pillow button, far off.
        c.Oval(Gx(15.2f), 74, 34, 34).Shade(Moonlit, 0.6f); foreach (int m in new[] { -1, 1 }) c.Oval(Gx(15.2f) + m * 8, 74, 3.4f, 3.4f).Fill(0xFF6A6AA8); c.Stroke(1.4f, 1.4f, Gx(15.2f) - 8, 74, Gx(15.2f) + 8, 74).Fill(0xFF6A6AA8);
        for (int y = Shore - 8; y < GH; y++) for (int x = 0; x < GW; x++)
        {
            int row = (y - Shore + ph * 40) / ph, sx = x, col = sx / pw, px = sx % pw, py = (y - Shore + ph * 40) % ph;
            float wx = x / (float)Ppu - 6, wy = 14 - y / (float)Ppu, out1 = Math.Max(Math.Max(-wx, wx - 18), -wy) - 0.5f;
            float fray = out1 / 3.4f + (Noise(x / 26f, y / 20f, 6111) - 0.5f) * 0.9f;
            if (out1 > 0 && fray > 0.5f) continue;
            uint h = (uint)(row * 7919 + col * 104729); h = (h ^ h >> 7) * 2654435761; int k = (int)(h >> 16) % cloth.Length, cut = (int)(h >> 9) % 5;
            // Some patches are sewn of two halves, some of four quarters.
            float seam = 99; float u = px / (float)pw, v = py / (float)ph;
            if (cut == 1) { seam = Math.Abs(u - v) * 60; if (u > v) k = (k + 3) % cloth.Length; } else if (cut == 2) { seam = Math.Abs(u + v - 1) * 60; if (u + v > 1) k = (k + 2) % cloth.Length; }
            else if (cut == 3) { seam = Math.Min(Math.Abs(px - pw / 2), Math.Abs(py - ph / 2)); if (px < pw / 2 == py < ph / 2) k = (k + 4) % cloth.Length; }
            float puff = Math.Min(1, Math.Min(Math.Min(px, pw - px), Math.Min(Math.Min(py, ph - py), seam)) / 12f); // every patch is stuffed
            float t = 0.25f + 0.35f * puff + (Noise(x / 11f, y / 7f, 6121 + k) - 0.5f) * 0.35f;
            Ramp q = Ramp.Of(cloth[k], 0.7f);
            uint ink = Pick(new[] { q.Dark, q.Base, Ink.Mix(q.Base, q.Lite, 0.4f) }, t, x, y);
            if (px < 1 || py < 1) ink = q.Line; else if (seam < 0.8f) ink = q.Dark;
            else if ((py == 5 && px % 7 < 4 || px == 5 && py % 7 < 4) && px > 4 && py > 4) ink = Ink.Mix(q.Lite, 0xFFD8D0F4, 0.25f);
            if (out1 > 0 && fray > 0.42f && (x + y) % 2 == 0) ink = Ink.Mix(ink, 0xFF181640, 0.7f);
            c.Put(x, y, ink);
        }
        for (int row = 0; row < 10; row++) for (int col = 0; col < GW / pw; col++) // now and then somebody embroidered something
        {
            uint h = (uint)((row + 40) * 7919 + col * 104729); h = (h ^ h >> 7) * 2654435761; int cut = (int)(h >> 9) % 5; if (cut != 0 && cut != 4 || r.Next(2) != 0) continue; float x = col * pw + pw / 2, y = Shore + row * ph + ph / 2; if (x < Gx(-0.4f) || x > Gx(18.4f) || y > Gy(0)) continue;
            uint ink = 0xFF7E7CBC; int what = r.Next(4);
            if (what == 0) for (int i = 0; i < 3; i++) c.Stroke(1.2f, 1.2f, Arc(x, y + 6, 9 + i * 6, 6 + i * 4, 180, 360)).Fill(ink);
            else if (what == 1) { c.Stroke(1.2f, 1.2f, Arc(x, y, 14, 14, 0, 360)).Fill(ink); c.Stroke(1.2f, 1.2f, x - 5, y - 5, x + 5, y - 5, x + 5, y + 5, x - 5, y + 5, x - 5, y - 5).Fill(ink); }
            else if (what == 2) { c.Stroke(1.2f, 1.2f, Arc(x, y, 18, 8, 20, 340)).Fill(ink); c.Stroke(1.2f, 1.2f, x + 16, y - 3, x + 26, y - 8, x + 26, y + 8, x + 16, y + 3).Fill(ink); c.Put((int)x - 9, (int)y - 2, ink); }
            else for (int i = 0; i < 5; i++) { double a = i * Math.PI * 0.4 - 1.57; c.Stroke(1.2f, 1.2f, Arc(x + (float)Math.Cos(a) * 9, y + (float)Math.Sin(a) * 8, 5, 5, 0, 360)).Fill(ink); }
        }
        for (int x = Gx(-1.2f); x < Gx(19.2f); x++) for (int y = 0; y < 10; y++) c.Put(x, Shore - 8 + y, y < 2 ? 0xFFB8ACE0 : y < 7 ? (x / 9 + y / 3) % 2 == 0 ? 0xFF8A7CB8 : 0xFF7468A6 : 0xFF2A2456); // the hem at the head of the bed
        for (int side = 0; side < 2; side++) for (int fold = 0; fold < 5; fold++) // bed curtains
        {
            float x = side == 0 ? Gx(-3.4f + fold * 0.52f) : Gx(21.4f - fold * 0.52f), low = Shore - 6 - fold * 12; int m = side == 0 ? 1 : -1;
            c.Poly(x - 14, 0, x + 14, 0, x + 12 + m * 3, low * 0.6f, x + 15, low, x - 13, low + 6, x - 12 - m * 3, low * 0.55f).Shade(Ramp.Of(fold % 2 == 0 ? 0x5A3E72 : 0x6A4A82), 0.5f);
        }
        Floor("ground_dream", c);
    }

    static void DreamProps()
    {
        // Pillows on pillows, as high as somebody can reach and then two more.
        Prop("dream_post_0", -62, -168, 62, 24, c =>
        {
            Ramp[] all = { Quilted, PillowRose, Pillow, PillowJade, PillowGold, Pillow }; float y = 6;
            for (int i = 0; i < 6; i++) { float w = 50 - i * 2.4f, x = (i % 2 == 0 ? 1 : -1) * (i * 1.8f); c.Blob(x - w, y, x - w - 5, y - 13, x - w * 0.7f, y - 27, x + w * 0.7f, y - 27, x + w + 5, y - 13, x + w, y, x, y + 5).Shade(all[i], 0.6f, true); c.Stroke(1.6f, 1.6f, x - w * 0.5f, y - 5, x, y - 2, x + w * 0.5f, y - 5).Fill(all[i].Dark); foreach (int m in new[] { -1, 1 }) c.Oval(x + m * (w + 4), y - 13, 3.4f, 3.4f).Shade(Brass, 0.4f); y -= 25; }
        }, 46);
        // A bedpost without a bed, and a night lamp on it.
        Prop("dream_post_1", -44, -196, 44, 20, c =>
        {
            c.Oval(0, 4, 32, 13).Shade(NightWood, 0.5f, true); c.Box(-13, -104, 26, 106).Shade(NightWood, 0.3f, true); foreach (float y in new[] { -16f, -52, -90 }) c.Oval(0, y, 19, 8).Shade(NightWood, 0.6f, true); c.Oval(0, -112, 22, 12).Shade(NightWood, 0.6f, true);
            c.Poly(-14, -122, 14, -122, 20, -152, 12, -172, -12, -172, -20, -152).Shade(PaperGlow, 0.3f, true, 0.1f, 0.9f); c.Oval(0, -146, 7, 11).Fill(PaperGlow.Shine); foreach (int m in new[] { -1, 1 }) c.Stroke(1.6f, 1.6f, m * 7, -122, m * 10, -150, m * 6, -172).Fill(PaperGlow.Dark); c.Box(-15, -126, 30, 5).Shade(NightWood, 0.2f); c.Box(-13, -177, 26, 6).Shade(NightWood, 0.2f);
        }, 34, "lit", true, c => Halo(c, 0, -146, 40, 0xFFC070));
        // A needle stuck through the floor, and its thread.
        Prop("dream_post_2", -52, -190, 52, 20, c =>
        {
            c.Oval(0, 3, 30, 11).Shade(Night, 0.4f, true); c.Poly(-8, 2, -9, -120, -5, -178, 5, -178, 9, -120, 8, 2).Shade(Iron, 0.8f, true); c.Oval(0, -156, 4, 14).Fill(0xFF1C1A40); c.Stroke(2, 2, 3, -160, 3, -20).Fill(Iron.Shine);
            c.Stroke(3.4f, 3.4f, 0, -156, 22, -140, 30, -104, 14, -78, -20, -70, -34, -44, -16, -22, 20, -18, 40, 2, 48, 8).Fill(Thread1.Base); c.Stroke(1.2f, 1.2f, 0, -157, 22, -141, 30, -105, 14, -79).Fill(Thread1.Shine);
        }, 30);
        // A door with no wall, shut.
        Prop("dream_post_3", -58, -172, 58, 20, c =>
        {
            c.Box(-50, -158, 100, 166).Shade(OldWood, 0.2f, true); c.Box(-39, -146, 78, 152).Shade(NightWood, 0.3f, true); foreach (int m in new[] { -1, 1 }) for (int i = 0; i < 2; i++) c.Box(m < 0 ? -34 : 4, -138 + i * 70, 30, 58).Within().Shade(NightWood.Darker(0.25f), 0.2f, true);
            foreach (int m in new[] { -1, 1 }) { c.Oval(m * 6, -66, 4, 4).Shade(Brass, 0.5f); c.Stroke(1.6f, 1.6f, Arc(m * 6, -59, 5, 6, 0, 360)).Fill(Brass.Lite); } c.Box(-54, -166, 108, 12).Shade(OldWood, 0.4f, true);
        }, 44);
        // The seller's pile, by day, on the ground outside.
        Prop("dream_pillows", -66, -92, 66, 26, c =>
        {
            c.Poly(-62, 12, -50, -10, 54, -10, 62, 12).Shade(Straw, 0.3f, true); for (int i = 0; i < 9; i++) c.Stroke(1, 1, -52 + i * 13, -9, -56 + i * 14, 11).Within().Fill(Straw.Dark);
            void One(float x, float y, float w, Ramp q) { c.Blob(x - w, y, x - w - 4, y - 11, x - w * 0.7f, y - 22, x + w * 0.7f, y - 22, x + w + 4, y - 11, x + w, y, x, y + 4).Shade(q, 0.6f, true); c.Stroke(1.6f, 1.6f, x - w * 0.5f, y - 5, x, y - 2, x + w * 0.5f, y - 5).Fill(q.Dark); }
            One(-28, 4, 22, Quilted); One(26, 5, 24, PillowRose); One(-2, -13, 24, Pillow); One(-24, -30, 19, PillowJade); One(20, -32, 20, PillowGold); One(0, -50, 20, Pillow);
        }, 50);
        for (int k = 0; k < 2; k++) { int m = k; Prop(k == 0 ? "dream_bed" : "dream_bed_used", -96, -92, 96, 44, c => // the room where nothing comes
        {
            c.Box(-86, -72, 172, 54).Shade(NightWood, 0.3f, true); c.Box(-92, -82, 184, 13).Shade(NightWood, 0.6f, true); c.Poly(-86, -26, 86, -26, 92, 30, -92, 30).Shade(m == 0 ? Quilted : Night, 0.3f, true); for (int i = 0; i < 5; i++) for (int j = 0; j < 2; j++) c.Oval(-66 + i * 33, -8 + j * 24, 14, 9).Within().Shade(new[] { PillowRose, PillowJade, PillowGold }[(i + j) % 3].Darker(m * 0.4f), 0.4f);
            c.Blob(-34, -22, -38, -36, -26, -48, 26, -48, 38, -36, 34, -22, 0, -16).Shade(Pillow, 0.6f, true); if (m == 1) c.Oval(0, -36, 15, 7).Fill(Pillow.Dark);
        }, 80); }
    }

    static void DreamThings()
    {
        // The lamp in the middle of a room: whole, half, nearly gone, gone.
        for (int k = 0; k < 4; k++) { int left = 3 - k; Prop("dream_lamp_" + left, -46, -140, 46, 24, c =>
        {
            c.Oval(0, 5, 38, 14).Shade(Night, 0.5f, true); c.Oval(0, -3, 28, 10).Shade(Quilted, 0.5f, true); c.Poly(-8, -6, 8, -6, 6, -46, -6, -46).Shade(Brass, 0.4f, true); c.Blob(-28, -46, -24, -58, 24, -58, 28, -46, 14, -38, -14, -38).Shade(Brass, 0.7f, true);
            if (left == 0) { c.Stroke(2, 2, 0, -58, 3, -72, -4, -88, 4, -106).Fill(0x807A78A0); return; }
            float s = 0.45f + left * 0.19f; c.Blob(-17 * s, -60, -20 * s, -76 * s - 14, -5 * s, -104 * s, 2 * s, -132 * s, 9 * s, -100 * s, 20 * s, -76 * s - 14, 17 * s, -60).Shade(left == 1 ? ColdGlow : PaperGlow, 0.2f, false, 0.2f, 0.9f); c.Oval(0, -68, 8 * s, 14 * s).Fill(0xFFFFFFF0);
        }, 34, "lit", true, c => { if (left > 0) Halo(c, 0, -78, 20 + left * 10, left == 1 ? 0x90C8FF : 0xFFC070); }); }
        for (int k = 0; k < 3; k++) { int f = k; Prop("dream_light_" + k, -40, -100, 40, 20, c => // what a room gives: three things in one light
        {
            for (int i = 0; i < 3; i++) { double a = i * 2.094 + f * 0.7; float x = (float)Math.Cos(a) * 21, y = -52 + (float)Math.Sin(a) * 15; c.Poly(x, y - 11, x + 7, y, x, y + 11, x - 7, y).Shade(new[] { PaperGlow, ColdGlow, PillowRose }[i], 0.3f); }
            c.Oval(0, -52, 9 + f, 9 + f).Fill(0xFFFFFFFF);
        }, 16, "unlit", true, c => Halo(c, 0, -52, 36, 0xE8E0FF)); }
        for (int k = 0; k < 3; k++) { int f = k; Prop("dream_shard_" + k, -30, -84, 30, 16, c =>
        {
            float w = new[] { 13f, 8, 3 }[f]; c.Poly(0, -72, w, -46, 0, -20, -w, -46).Shade(ColdGlow, 0.2f, true, 0.2f, 0.9f); c.Poly(0, -72, w * 0.3f, -46, 0, -20, -w * 0.2f, -46).Fill(0xFFFFFFFF);
        }, 12, "unlit", true, c => Halo(c, 0, -46, 28, 0xA0E8FF)); }
        // A way on. The sign over it says what for, the colour of its light says whose.
        Prop("dream_door", -62, -178, 62, 16, c =>
        {
            c.Box(-52, -140, 104, 146).Shade(NightWood, 0.2f, true); c.Box(-41, -130, 82, 136).Fill(0xFF14122E); { var r = new Random(6200); for (int i = 0; i < 30; i++) c.Dot(r.Next(-37, 38), r.Next(-126, 2), i % 3 == 0 ? 0xFFFFFFFF : 0xFF9A9AE0); }
            foreach (int m in new[] { -1, 1 }) c.Poly(m * 41, -130, m * 57, -120, m * 57, 12, m * 41, 5).Shade(OldWood, 0.2f, true); c.Poly(-62, -140, 62, -140, 52, -154, -52, -154).Shade(NightWood, 0.5f, true);
        }, 0);
        void Sign(string name, Action<PixelCanvas> draw) => Prop("dream_sign_" + name, -26, -26, 26, 26, c => { c.Oval(0, 0, 23, 23).Shade(Night, 0.4f, true); c.Stroke(2, 2, Arc(0, 0, 20, 20, 0, 360)).Fill(0xFFD8CCF4); draw(c); }, 0, "unlit");
        Sign("waves", c => { foreach (int m in new[] { -1, 1 }) { c.Set(0, 0, m * 45); c.Poly(-2.6f, -15, 0, -18, 2.6f, -15, 2.6f, 7, -2.6f, 7).Fill(0xFFF0F4FF); c.Stroke(3, 3, -6, 7, 6, 7).Fill(0xFFF0A868); c.Stroke(3, 3, 0, 8, 0, 14).Fill(0xFFB87A58); } });
        Sign("lamp", c => { c.Blob(-9, 6, -10, -4, -2, -12, 1, -17, 5, -9, 10, -3, 9, 6).Fill(0xFFFFC060); c.Oval(0, 1, 4, 6).Fill(0xFFFFF8D8); c.Stroke(4, 4, -11, 11, 11, 11).Fill(0xFFD8A048); });
        Sign("shards", c => { foreach (var (x, y, s) in new[] { (-7f, 3f, 1f), (7f, 5f, 0.8f), (1f, -8f, 0.9f) }) { c.Poly(x, y - 9 * s, x + 5 * s, y, x, y + 9 * s, x - 5 * s, y).Fill(0xFF9AE8F8); c.Dot(x, y - 2, 0xFFFFFFFF); } });
        Sign("falling", c => { foreach (var (x, y) in new[] { (-6f, 7f), (6f, 0f) }) { c.Stroke(1.6f, 4, x + 8, y - 15, x, y).Fill(0xFFB0A0F0); c.Oval(x, y, 4.6f, 4.6f).Fill(0xFFFFF0C0); } });
        Sign("quiet", c => { c.Oval(0, 0, 14, 14).Fill(0xFFF4EAC0); c.Oval(6, -4, 12, 12).Fill(0xFF4A4688); });
        Sign("knot", c => { foreach (int m in new[] { -1, 1 }) c.Stroke(4, 4, Arc(m * 6, 0, 8, 6, 0, 360)).Fill(0xFFF07888); c.Oval(0, 0, 5, 5).Fill(0xFFFFD0D0); c.Stroke(3, 2, -3, 4, -8, 15).Fill(0xFFF07888); c.Stroke(3, 2, 3, 4, 8, 15).Fill(0xFFF07888); });
        // Something thrown, and the same thing going back.
        Prop("dream_orb", -18, -18, 18, 18, c => { c.Oval(0, 0, 15, 15).Fill(0xFF8A2E5E); c.Oval(0, 0, 12, 12).Fill(0xFFF06A8A); c.Oval(-2, -2, 7, 7).Fill(0xFFFFE0D8); }, 0, "unlit");
        Prop("dream_orb_mine", -18, -18, 18, 18, c => { c.Oval(0, 0, 15, 15).Fill(0xFF1E5E7A); c.Oval(0, 0, 12, 12).Fill(0xFF5ACCE8); c.Oval(-2, -2, 7, 7).Fill(0xFFF0FFFF); }, 0, "unlit");
        Prop("dream_star", -26, -120, 26, 26, c => { c.Stroke(2, 22, 0, -114, 0, -4).Fill(0x906A60C8); c.Stroke(1, 10, 0, -90, 0, -4).Fill(0xC0D0C8FF); var p = new float[20]; for (int i = 0; i < 10; i++) { double a = i * Math.PI / 5 - Math.PI / 2; float d = i % 2 == 0 ? 21 : 10; p[i * 2] = (float)Math.Cos(a) * d; p[i * 2 + 1] = (float)Math.Sin(a) * d; } c.Poly(p).Shade(PaperGlow, 0.3f); }, 0, "unlit");
        // The big one is a bedful of everything somebody was ever afraid of, under one blanket.
        for (int k = 0; k < 3; k++) { int m = k; Prop("dream_giant_" + k, -124, -238, 124, 30, c =>
        {
            float up = m == 1 ? -14 : m == 2 ? 16 : 0, lean = m == 2 ? 26 : 0; Ramp dark = Ramp.Of(0x3A3468);
            c.Blob(-82, 14, -88, -60, -70 + lean, -150 + up, -30 + lean, -196 + up, 30 + lean, -196 + up, 70 + lean, -150 + up, 88, -60, 82, 14, 40, 22, 0, 14, -40, 22).Shade(Night, 0.6f, true);
            for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++) { float t = j / 4f, x = (i - 2) * (36 - t * 12) + lean * t, y = -18 - j * 40 + up * t; c.Poly(x - 13, y - 14, x + 13, y - 14, x + 14, y + 14, x - 14, y + 14).Within().Shade(new[] { Quilted.Darker(0.35f), dark, PillowRose.Darker(0.5f), PillowJade.Darker(0.55f) }[(i * 3 + j) % 4], 0.3f); }
            c.Blob(-42 + lean, -132 + up, -48 + lean, -166 + up, -20 + lean, -188 + up, 20 + lean, -188 + up, 48 + lean, -166 + up, 42 + lean, -132 + up, 0 + lean, -118 + up).Fill(0xFF14102C); // under the hood
            foreach (var (x, y, s) in new[] { (-20f, -160f, 6f), (18f, -162f, 7f), (-4f, -146f, 3.4f), (30f, -142f, 2.6f), (-32f, -140f, 2.4f) }) { c.Oval(x + lean, y + up, s, s * (m == 1 ? 1.2f : 0.7f)).Fill(0xFFFFE0A0); c.Oval(x + lean, y + up, s * 0.4f, s * 0.4f).Fill(0xFFD85A5A); }
            foreach (int n in new[] { -1, 1 }) // arms that are bolsters
            {
                float hx = m == 1 ? n * 92 : m == 2 ? 84 + n * 18 : n * 100, hy = m == 1 ? -206 : m == 2 ? -72 : -30; float sx = n * 66 + lean * 0.7f, sy = -128 + up;
                c.Stroke(34, 26, sx, sy, (sx + hx) / 2 + n * 12, (sy + hy) / 2 - 6, hx, hy).Shade(Night, 0.6f, true); c.Oval(hx, hy, 19, 17).Shade(Pillow, 0.6f, true); for (int i = -1; i <= 1; i++) c.Stroke(5, 2, hx + i * 9, hy + 8, hx + i * 11, hy + 20).Shade(Pillow, 0.3f);
            }
            for (int i = 0; i < 7; i++) c.Stroke(1.6f, 1.6f, -74 + i * 25, 6 + i % 2 * 6, -74 + i * 25, 20 + i % 2 * 5).Fill(Quilted.Lite);
        }, 86); }
        // What a dream is tied up with, and what it is tied to.
        for (int k = 0; k < 2; k++) { bool open = k == 1; Prop(open ? "dream_core_open" : "dream_core", -72, -140, 72, 24, c =>
        {
            c.Oval(0, 2, 46, 16).Shade(Night, 0.4f, true); Ramp yarn = open ? Ramp.Of(0xF09AA0) : Ramp.Of(0x8A4A78); c.Oval(0, -66, 48, 46).Shade(yarn, 0.7f, true);
            for (int i = 0; i < 6; i++) { float w = 46 - i * 5; c.Stroke(3, 3, Arc(0, -66 + (i - 2.5f) * 5, w, 12 + i * 4, i * 30, i * 30 + 190)).Within().Fill(i % 2 == 0 ? yarn.Lite : yarn.Dark); c.Stroke(2.4f, 2.4f, Arc((i - 2.5f) * 6, -66, 9 + i * 5, 44, 60 + i * 20, 230 + i * 20)).Within().Fill(i % 2 == 0 ? yarn.Dark : yarn.Lite); }
            if (open) { c.Blob(-13, -46, -18, -70, 0, -94, 18, -70, 13, -46, 0, -38).Fill(0xFFFFF0E0); c.Oval(0, -66, 7, 12).Fill(0xFFFFFFFF); c.Stroke(3, 2, 30, -34, 50, -14, 44, 4, 62, 12).Fill(yarn.Lite); c.Stroke(3, 2, -32, -36, -50, -20, -58, 6).Fill(yarn.Base); }
            else foreach (int m in new[] { -1, 1 }) c.Oval(m * 13, -70, 4, 2.4f).Fill(0xFFFFD0C0);
        }, 44, "lit", true, c => { if (open) Halo(c, 0, -66, 56, 0xFFC0B0); }); }
        Prop("dream_peg", -28, -78, 28, 16, c => { c.Oval(0, 3, 18, 7).Shade(Night, 0.4f, true); c.Poly(-9, 2, 9, 2, 7, -52, -7, -52).Shade(NightWood, 0.4f, true); c.Oval(0, -54, 13, 7).Shade(NightWood, 0.7f, true); foreach (float y in new[] { -36f, -30, -24 }) c.Stroke(4, 4, -9, y + 2, 9, y - 2).Fill(y == -30 ? 0xFFFFC0C8 : 0xFFE07A90); }, 14);
    }

    static void DreamItems()
    {
        Item("belt_endlessnet", c => { c.Stroke(12, 12, -50, -20, -18, -2, 22, -4, 50, -24).Shade(Ramp.Of(0x2E4A66), 0.4f); for (int i = 0; i < 6; i++) { float x = -36 + i * 14; c.Stroke(2.4f, 2.4f, x, -8, x + 8, 10, x - 2, 28, x + 6, 44).Fill(0xFF8AC4D8); c.Stroke(2.4f, 2.4f, x + 10, -8, x - 2, 10, x + 8, 28, x, 44).Fill(0xFF5A94AE); } c.Blob(2, 26, 14, 18, 24, 26, 34, 18, 32, 34, 22, 30, 12, 34).Fill(0xFFF4FCFF); });
        Item("hands_dreamstrap", c => { foreach (int m in new[] { -1, 1 }) { c.Set(m * 20, 0, m * 12); c.Stroke(15, 15, -8, 44, -12, -10, 0, -40, 12, -10, 8, 44).Shade(Ramp.Of(0x6E3A2E), 0.5f); c.Box(-16, 14, 32, 10).Shade(Ramp.Of(0xE0A868), 0.4f); c.Oval(0, 19, 5, 5).Shade(Brass, 0.6f); } });
        Item("ring_lastbowl", c => { Hoop(c, Ramp.Of(0xF8F0E0), 11, 0, 12, 30, 27); foreach (int m in new[] { -1, 0, 1 }) c.Stroke(5, 2, m * 15, -18, m * 15 - 7, -30, m * 15 + 6, -40, m * 13, -52).Fill(m == 0 ? 0xFFFFFFFF : 0xFFD8DCEC); });
        Item("head_onetoomany", c => { c.Poly(-52, 18, -8, -22, 14, -20, 54, 22, 0, 32).Shade(Ramp.Of(0x8E7E9A), 0.5f); c.Poly(-46, 0, -6, -44, 8, -44, 48, 4, 0, 14).Shade(Straw, 0.6f); for (int i = 0; i < 5; i++) c.Stroke(2, 2, -3 + i * 2, -40, -32 + i * 17, 4).Within().Fill(Straw.Dark); });
        Item("charm_darkhour", c => { c.Oval(0, 0, 40, 40).Shade(Ramp.Of(0x241E44), 0.9f); c.Oval(0, 0, 31, 31).Fill(0xFF0E0A20); c.Stroke(3, 3, Arc(0, 0, 34, 34, 200, 290)).Fill(0xFF8E86D0); c.Dot(9, 8, 0xFFB8B0F0); c.Dot(-11, 15, 0xFF6A62A8); });
        Item("robe_lanternskin", c => { c.Poly(-22, -46, 22, -46, 51, -20, 44, 14, 28, 2, 36, 48, -36, 48, -28, 2, -44, 14, -51, -20).Shade(Ramp.Of(0xD8483A), 0.4f); foreach (int m in new[] { -1, 1 }) for (int i = 1; i < 4; i++) c.Stroke(2, 2, m * i * 5, -42, m * i * 10, 6, m * i * 9, 46).Within().Fill(0xFF8E2A30); c.Blob(-10, 22, -8, -2, 0, -20, 8, -2, 10, 22, 0, 30).Fill(0xFFFFC860); c.Oval(0, 10, 5, 11).Fill(0xFFFFF4C8); });
        Item("weapon_pillowneedle", c => { c.Set(0, 0, -45); c.Stroke(8, 3, -44, 2, 0, -3, 52, 3).Shade(Ramp.Of(0xE6DCC8), 0.7f); c.Oval(-46, 2, 11, 8).Shade(Ramp.Of(0xE6DCC8), 0.6f); c.Oval(-46, 2, 6, 3).Fill(0xFF2A2440); c.Set(0, 0); c.Stroke(3, 3, -33, 34, -14, 44, 8, 30, 22, 40, 36, 28).Fill(0xFF7EA8E0); c.Oval(38, 28, 10, 8).Shade(Pillow, 0.5f); });
        Item("feet_nightsocks", c => { foreach (int m in new[] { -1, 1 }) { c.Set(m * 20, 0, m * 6); c.Blob(-13, 40, -15, 10, -12, -44, 11, -44, 14, 10, 13, 40, 0, 46).Shade(Ramp.Of(0x8E8C9E), 0.5f); foreach (float y in new[] { -34f, -26, -18 }) c.Stroke(3, 3, -13, y, 13, y).Within().Fill(0xFFB8B6C8); c.Oval(0, 32, 9, 9).Within().Shade(Ramp.Of(0xB8B6C8), 0.3f); } });
        Item("charm_threeknocks", c => { c.Poly(-30, -44, 26, -40, 32, 30, 14, 26, 6, 42, -12, 32, -34, 38).Shade(Ramp.Of(0x9A6A48), 0.4f); foreach (float x in new[] { -16f, 4, 20 }) c.Stroke(2, 2, x, -40, x + 2, 30).Within().Fill(0xFF6A4434); c.Poly(-20, -8, 8, -12, 10, 8, -18, 12).Shade(Ramp.Of(0xC8A078), 0.3f); foreach (int i in new[] { 0, 1, 2 }) c.Stroke(2.6f, 2.6f, Arc(-4, 0, 9 + i * 9, 9 + i * 9, -50, 50)).Fill(0xFFF8E8C0); });
    }

    // ---- to look at ----

    /// <summary>what: waves, lamp, doors, giant, crowd, threads, things or people.</summary>
    static void DreamScene(string what, string file)
    {
        DreamArt(); Props(); Grounds();
        if (what == "people") { var all = new List<Look> { Wardrobe.Of(DreamDef.Trade).Look }; for (int k = 0; k < 5; k++) all.Add(Wardrobe.Dreamt((ShapeKind)k, 1, DreamDef.Nobody)); PixelCanvas p = Paper(all.Count * 90, 4 * 110, 0xFF50508A); for (int i = 0; i < all.Count; i++) for (int f = 0; f < 4; f++) { PixelCanvas b = Person(all[i], new Pose { Facing = (Facing)f, Time = 1.2f, HasBlade = all[i].Weapon != null, BladeAngle = Puppet.RestAngle((Facing)f) }); Lay(p, b, 45 + i * 90 - (int)b.OriginX, 100 + f * 110 - (int)b.OriginY); } Png(file, p.Px, p.W, p.H, 2); return; }
        if (what == "things") { PixelCanvas t = Paper(1000, 640, 0xFF50508A); int x = 0, y = 0, row = 0; foreach (var kv in made) { if (!kv.Key.StartsWith("dream_") && !Array.Exists(new[] { "endlessnet", "dreamstrap", "lastbowl", "onetoomany", "darkhour", "lanternskin", "pillowneedle", "nightsocks", "threeknocks" }, e => kv.Key.EndsWith(e))) continue; if (x + kv.Value.C.W > 1000) { x = 0; y += row + 4; row = 0; } Lay(t, kv.Value.C, x, y); x += kv.Value.C.W + 4; row = Math.Max(row, kv.Value.C.H); } Png(file, t.Px, t.W, t.H, 1); return; }
        const int W = 860, H = 470; Vec2 mid = new Vec2(9, 4.4f); PixelCanvas s = Paper(W, H); int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(p.X), Y(y) - (int)Math.Round(p.Y)); } Put("ground_dream", 0, 0);
        var things = new List<(float y, Action draw)>(); void Thing(string n, float x, float y) => things.Add((y, () => Put(n, x, y)));
        void Someone(Look look, Facing f, float x, float y, bool shadow = true, float blade = 99) => things.Add((y, () => { PixelCanvas c = Person(look, new Pose { Facing = f, Time = 1.3f, Moving = true, Stride = x, HasBlade = look.Weapon != null, BladeAngle = blade == 99 ? Puppet.RestAngle(f) : blade }); if (shadow) Lay(s, made["shadow"].C, X(x) - 17, Y(y) - 7); Lay(s, c, X(x) - (int)c.OriginX, Y(y) - (int)c.OriginY); }));
        void Ring(float x, float y, float r, uint c) => s.Stroke(2, 2, Arc(X(x), Y(y), r * 42, r * 42, 0, 360, 0, 40)).Fill(c);
        Look Of(ShapeKind k, int n = 0) => Wardrobe.Dreamt(k, n, "noodle");
        Thing("dream_post_0", 3, 6.4f); Thing("dream_post_1", 14.7f, 5.4f); Thing("dream_post_2", 4.6f, 1.8f); Thing("dream_post_3", 13.6f, 2);
        Vec2 me = new Vec2(9, 2.6f);
        if (what == "waves" || what == "lamp") { Someone(Of(ShapeKind.Cutter), Facing.Front, 8.2f, 4); Someone(Of(ShapeKind.Cutter, 1), Facing.Left, 10.4f, 3.2f); Someone(Of(ShapeKind.Caller), Facing.Front, 11.8f, 6.6f); Someone(Of(ShapeKind.Rusher), Facing.Right, 5.6f, 3.6f); Someone(Of(ShapeKind.Heavy), Facing.Front, 7, 6.1f); Someone(Of(ShapeKind.Weeper), Facing.Left, 15.8f, 3.4f); Put("dream_orb", 10.8f, 5.2f); Ring(6, 1.8f, 1.1f, 0xFFFFB060); things.Add((1, () => Put("dream_star", 6, 2.8f))); }
        if (what == "lamp") Thing("dream_lamp_2", 9, 4.6f);
        if (what == "doors") { foreach (var (x, n) in new[] { (5.2f, "lamp"), (12.8f, "falling") }) { Thing("dream_door", x, 7.6f); things.Add((7.5f, () => Put("dream_sign_" + n, x, 9.4f - 0.3f))); } Thing("dream_light_1", 9, 4.6f); }
        if (what == "giant") { Thing("dream_giant_1", 9, 5); Ring(9, 5, 2.6f, 0xFFFFB060); }
        if (what == "crowd") for (int i = 0; i < 6; i++) { double a = i * 1.047; Someone(Of(ShapeKind.Crowd), (Facing)(i % 4), 9 + (float)Math.Cos(a) * 3.6f, 4.8f + (float)Math.Sin(a) * 1.9f, i == 2); }
        if (what == "threads") { Thing("dream_core", 9, 4.6f); for (int i = 0; i < 4; i++) { double a = i * 1.571 + 0.5; float x = 9 + (float)Math.Cos(a) * 4, y = 4.6f + (float)Math.Sin(a) * 2.6f; s.Stroke(3, 3, X(9), Y(5.3f), X(x), Y(y + 0.5f)).Fill(0xFFF08AA0); Thing("dream_peg", x, y); } }
        Someone(Wardrobe.Self(false, true), Facing.Back, me.X, me.Y);
        things.Sort((a, b) => b.y.CompareTo(a.y)); foreach (var t in things) t.draw(); Png(file, s.Px, W, H, 2);
    }
}
