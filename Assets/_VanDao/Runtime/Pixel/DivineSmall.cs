using System;
using System.Collections.Generic;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Small ones that belong to nobody's legend: a hare, a red panda, a cat, a duckling. And the plain wild ones that live out there. Same light and same hand as the great ones.</summary>
    public static partial class Divine
    {
        static readonly uint[] Bun = Tones(0x7A5A4E, 0xB08C74, 0xDCBE9E, 0xF4E2C8, 0xFFF6E8, 0xFFFFFF), Cotton = Tones(0x9A8890, 0xD0C0C0, 0xF0E6E2, 0xFFFFFF, 0xFFFFFF), Rust = Tones(0x4A1A1C, 0x842C22, 0xBC4A26, 0xE4703A, 0xF89C5C, 0xFFD0A0), Soot = Tones(0x181018, 0x2C1C24, 0x443038, 0x62464A, 0x8A686A),
            Ginger = Tones(0x7A3A1C, 0xB4602A, 0xE48E3E, 0xF8B45C, 0xFFD894, 0xFFF2D0), Fluff = Tones(0xB07A18, 0xE0A824, 0xF8CC3C, 0xFFE468, 0xFFF4A4, 0xFFFFE4), Bill = Tones(0xA8481A, 0xE07424, 0xF89C3C, 0xFFC878),
            Amber9 = Tones(0x5A3A14, 0x94621C, 0xCC9430, 0xF0C050, 0xFFE48C, 0xFFF8D4),
            Stone9 = Tones(0x3E3A40, 0x625A5A, 0x8A7E76, 0xB4A698, 0xDACEBE, 0xF8F0E4), CraneW = Tones(0x7E8AA6, 0xB4C0D4, 0xDCE4EE, 0xF6FAFC, 0xFFFFFF), CraneB = Tones(0x12141E, 0x222634, 0x383E50, 0x5A6278);

        static uint Pick(uint[] tones, float l) => tones[Math.Max(0, Math.Min(tones.Length - 1, (int)(l * tones.Length)))];
        sealed class PetPose { public float K, Hop, T, Hx, Hy, Bx, By, Beat; public bool Run, Walk, Act, Awake; }
        static PetPose Sit9(int age, string gait, float t, float bounce)
        {
            var p = new PetPose { K = age == 0 ? 0.8f : age == 1 ? 1 : 1.08f, T = t, Run = gait == "run", Walk = gait == "walk", Act = gait == "act", Awake = age == 3 }; p.Beat = Wave(t, 0);
            p.Hop = p.Run ? Math.Max(0, Wave(t, 0)) * bounce : p.Walk ? Math.Max(0, Wave(t, 0)) * bounce * 0.4f : 0; return p;
        }
        /// <summary>Two dark buttons with a light in each. Shut now and then.</summary>
        static void Button(PixelCanvas c, float x, float y, int iris, bool shut)
        {
            if (shut) { c.Dot(x - 2, y, 0xFF2A1A28); c.Dot(x - 1, y + 1, 0xFF2A1A28); c.Dot(x, y + 1, 0xFF2A1A28); c.Dot(x + 1, y, 0xFF2A1A28); return; }
            c.Oval(x, y, 1.9f, 2.6f).Fill(0x1E1220); c.Dot(x, y + 1, Ink.Rgb(iris)); c.Dot(x - 1, y - 1, 0xFFFFFFFF); 
        }
        static void Blush(PixelCanvas c, float x, float y) { c.Stroke(1.6f, 1.6f, x - 1, y, x + 1, y).Within().Fill(0xF49A9A); }
        static void Paws(PixelCanvas c, PetPose p, uint[] far, uint[] near, float[] at, float y, float w)
        {
            for (int i = 0; i < at.Length; i++) { bool back = i % 2 == 0; float s = p.Run ? Wave(p.T, i * 0.25f) * 6 * p.K : p.Walk ? Wave(p.T, i * 0.5f) * 3 * p.K : 0, u = p.Walk ? Math.Max(0, Wave(p.T, i * 0.5f + 0.25f)) * 2 : 0; c.Swell(Through(at[i] * p.K, y * p.K - p.Hop, at[i] * p.K + s * 0.4f, y * p.K * 0.5f - p.Hop * 0.9f, at[i] * p.K + s + 1, -1.6f - p.Hop * 0.7f - u), w * 1.2f * p.K, w * p.K, w * p.K); Round(c, back ? Dim(far, 0.22f) : near, 3, 0.05f); }
        }
        static void Sparkle(PixelCanvas c, PetPose p, float y, int rgb) { if (!p.Awake) return; Glow(c, 0, y, 26, rgb, 0.3f); for (int i = 0; i < 4; i++) { float a = (p.T + i * 0.25f) * 6.283f, x = (float)Math.Cos(a) * 21, v = y + (float)Math.Sin(a) * 9; c.Dot(x, v, 0xFFFFFFFF); c.Dot(x + 1, v, Ink.Rgb(rgb)); c.Dot(x - 1, v, Ink.Rgb(rgb)); c.Dot(x, v + 1, Ink.Rgb(rgb)); c.Dot(x, v - 1, Ink.Rgb(rgb)); } }

        static void Hare(PixelCanvas c, int age, string gait, float t)
        {
            PetPose p = Sit9(age, gait, t, 11); float k = p.K, h = p.Hop, breath = p.Run || p.Walk ? 0 : Wave(t, 0) * 0.5f, stretch = p.Run ? 1 + 0.14f * p.Beat : 1; Sparkle(c, p, -16 * k, 0xC8E4FF);
            c.Oval(-13 * k * stretch, -9 * k - h, 4.4f * k, 4.2f * k); Round(c, Cotton, 4, 0.2f);
            Paws(c, p, Bun, Bun, new[] { 6f, 4f }, -7, 3.6f);
            c.Oval(-3 * k, -9.4f * k - h - breath * 0.4f, 10.5f * k * stretch, (8.8f + breath * 0.5f) * k / stretch).Oval(-6 * k * stretch, -7 * k - h, 7 * k, 6.6f * k); Round(c, Bun, 8, 0.14f, 1, 0.3f, 0.03f);
            c.Swell(Through(-10 * k * stretch, -4 * k - h, -4 * k * stretch - (p.Run ? 5 : 0), -1.8f * k - h * 0.8f), 5 * k, 4 * k); Round(c, Bun, 3, 0.05f, 1, 0, 0.08f); c.Oval(3 * k, -6 * k - h, 4 * k, 4.6f * k); Round(c, Cotton, 4, 0.1f);
            float hx = 8 * k * stretch, hy = (p.Act ? -23 : -19) * k - h * 1.05f - breath, tip = p.Run ? -11 : 0, flick = Wave(t, 0.2f) * 1.2f;
            c.Swell(Through(hx - 4 * k, hy - 5 * k, hx - 6 * k + tip * 0.5f, hy - 13 * k, hx - 7 * k + tip, hy - 20 * k + flick - tip * 0.6f), 4 * k, 6 * k, 3 * k); Round(c, Dim(Bun, 0.18f), 3, 0.05f);
            // The near one hangs over, halfway.
            List<Vec2> ear = p.Run ? Through(hx, hy - 5 * k, hx - 7 * k, hy - 11 * k, hx - 14 * k, hy - 11 * k) : Through(hx, hy - 5 * k, hx + 1 * k, hy - 13 * k, hx + 5 * k, hy - 16 * k, hx + 9 * k, hy - 11 * k + flick); c.Swell(ear, 4 * k, 6 * k, 5.4f * k, 3 * k); Round(c, Bun, 3, 0.05f, 1, 0, 0.05f); c.Swell(ear.GetRange(ear.Count / 6, ear.Count / 2), 1.4f, 2.4f * k, 1).Within().Fill(0xF4AFA8);
            c.Oval(hx, hy, 8.4f * k, 7.4f * k).Oval(hx + 4 * k, hy + 2.4f * k, 5.4f * k, 4.4f * k); Round(c, Bun, 7, 0.08f, 1, 0.2f, 0.06f); c.Oval(hx + 5.4f * k, hy + 3.6f * k, 3.4f * k, 2.4f * k).Within().Fill(0xFFFFFF); c.Oval(hx + 8.6f * k, hy + 1.4f * k, 1.4f, 1.1f).Fill(0xE0707C); Button(c, hx + 3 * k, hy - 0.6f * k, 0xC04A5A, false); Blush(c, hx + 1 * k, hy + 3.6f * k);
            if (p.Act) { c.Oval(hx + 9 * k, hy + 6 * k, 2.4f, 2.4f); Round(c, Bun, 2, 0); }
        }

        static void RedPanda(PixelCanvas c, int age, string gait, float t)
        {
            PetPose p = Sit9(age, gait, t, 5); float k = p.K, h = p.Hop, br = p.Run || p.Walk ? 0 : Wave(t, 0) * 0.5f; Sparkle(c, p, -17 * k, 0xFFB070); int ox = (int)c.OriginX, oy = (int)c.OriginY;
            void Tail(float x, float y) { float s = Wave(t, 0.1f) * 2.4f; var q = p.Act ? Through(x, y, x - 13 * k, y + 1 * k, x - 19 * k, y - 9 * k, x - 14 * k + s, y - 20 * k) : Through(x, y, x - 10 * k, y + 1 * k, x - 21 * k, y - 4 * k + s, x - 28 * k, y - 11 * k + s); c.Swell(q, 6 * k, 11 * k, 12 * k, 6 * k); Round(c, Rust, 6, 0.2f, 1, 0, 0, (u, v, l, tone) => { float d = (float)Math.Sqrt((u - ox - x) * (u - ox - x) + (v - oy - y) * (v - oy - y)); return d > 25 * k ? Pick(Soot, l) : (int)(d / (4.4f * k)) % 2 == 1 ? Ink.Mix(tone, 0xFFFFE0B8, 0.6f) : tone; }); }
            if (p.Act)
            {
                // Both hands up. Terrible to behold.
                Tail(-7 * k, -5 * k); foreach (int m in new[] { 0, 1 }) { float s = Wave(t, m * 0.5f) * 1.6f; c.Swell(Through((-3 + m * 10) * k, -20 * k, (-9 + m * 22) * k, -29 * k, (-9 + m * 22) * k, -38 * k + s), 7 * k, 5.4f * k, 6 * k); Round(c, Soot, 3, 0.1f, 1, 0, 0.06f); }
                foreach (int m in new[] { 0, 1 }) { c.Oval((-5 + m * 12) * k, -3 * k, 5 * k, 3.4f * k); Round(c, Soot, 3, 0.1f); } c.Oval(1 * k, -13 * k, 10 * k, 12 * k); Round(c, Rust, 9, 0.16f); c.Oval(2.5f * k, -12 * k, 6 * k, 9 * k); Round(c, Soot, 6, 0.1f); Face(3 * k, -31 * k); return;
            }
            Tail(-12 * k, -11 * k - h); Paws(c, p, Soot, Soot, new[] { 9f, 6f, -7f, -10f }, -8, 5); c.Oval(-2 * k, -12 * k - h - br * 0.4f, 14 * k, (9 + br * 0.4f) * k); Round(c, Rust, 8, 0.2f, 1, 0.1f, 0.02f, (u, v, l, tone) => v - oy > (-7) * k - h ? Pick(Soot, l) : tone); Face(12 * k, -20 * k - h * 1.1f - br);
            void Face(float x, float y)
            {
                foreach (int m in new[] { 0, 1 }) { float u = x + (-7 + m * 11) * k; c.Oval(u, y - 7 * k, 4.4f * k, 4.6f * k); Round(c, m == 0 ? Dim(Cotton, 0.15f) : Cotton, 3, 0); c.Oval(u + 0.4f * k, y - 6.4f * k, 2.4f * k, 2.8f * k).Fill(0x7A2C28); }
                c.Oval(x, y, 11 * k, 9 * k); Round(c, Rust, 8, 0.1f, 1, 0.1f, 0.04f); c.Oval(x + 5.4f * k, y + 3 * k, 5 * k, 3.8f * k).Within(); Round(c, Cotton, 3, 0); c.Swell(Through(x - 7 * k, y + 1 * k, x - 6 * k, y + 6 * k), 4 * k, 3 * k).Within().Fill(0xFFF0DC); c.Oval(x + 1.4f * k, y - 5.4f * k, 2.4f * k, 1.6f * k).Within().Fill(0xFFF0DC); c.Oval(x + 8 * k, y - 4.6f * k, 1.8f * k, 1.6f * k).Within().Fill(0xFFF0DC);
                c.Swell(Through(x + 1 * k, y + 1.4f * k, x - 1.6f * k, y + 7 * k), 2.4f * k, 2).Within().Fill(0x9A3420); c.Oval(x + 8.4f * k, y + 1.2f * k, 1.8f, 1.3f).Fill(0x1E1220); Button(c, x + 2.4f * k, y - 0.4f * k, 0x7A4A2A, false); Button(c, x + 9 * k, y - 1.2f * k, 0x7A4A2A, false); if (p.Act) c.Oval(x + 7 * k, y + 5 * k, 2, 1.6f).Fill(0xA02C3C);
            }
        }

        static void Tabby(PixelCanvas c, int age, string gait, float t)
        {
            PetPose p = Sit9(age, gait, t, 6); float k = p.K, h = p.Hop, br = Wave(t, 0) * 0.5f; Sparkle(c, p, -17 * k, 0xFFD070); int ox = (int)c.OriginX, oy = (int)c.OriginY; bool sit = gait == "stand" || p.Act;
            Func<int, int, float, uint, uint> stripes(float cx, float w) => (u, v, l, tone) => { float d = (u - ox - cx + (float)Math.Sin((v - oy) * 0.4f)) / (w * k), s = Math.Abs(d - (float)Math.Round(d)); return v - oy > -4 * k - h ? Pick(Cotton, l) : s < 0.17f && l > 0.3f && v - oy < -9 * k - h ? Ink.Mix(tone, 0xFF9A4A1E, 0.75f) : tone; };
            float s0 = Wave(t, 0.1f) * 3; var tail = sit ? Through(-8 * k, -3 * k, -17 * k, -3 * k, -20 * k, -9 * k, -16 * k + s0, -15 * k) : Through(-13 * k, -12 * k - h, -20 * k, -16 * k - h, -21 * k + s0, -25 * k - h, -17 * k + s0, -31 * k - h); c.Swell(tail, 4.4f * k, 5 * k, 4.6f * k, 3.4f * k); Round(c, Ginger, 3, 0.1f, 1, 0, 0, (u, v, l, tone) => ((v - oy) / 4 + (u - ox) / 5) % 2 == 0 ? Ink.Mix(tone, 0xFF9A4A1E, 0.55f) : tone);
            float hx, hy;
            if (sit)
            {
                c.Oval(-4 * k, -7.6f * k, 9 * k, 7.6f * k); c.Swell(Through(-3 * k, -8 * k, 1 * k, -15 * k, 4 * k, -20 * k), 16 * k, 13 * k, 9 * k); Round(c, Ginger, 9, 0.1f, 1, 0.2f, 0.02f, stripes(-4 * k, 5)); c.Oval(5.4f * k, -12 * k, 3.6f * k, 6 * k).Within(); Round(c, Cotton, 4, 0.1f);
                c.Swell(Through(3 * k, -9 * k, 4 * k, -1.6f), 5 * k, 4 * k); Round(c, Cotton, 3, 0); if (p.Act) { c.Swell(Through(6 * k, -12 * k, 14 * k, -17 * k + br * 4, 17 * k, -21 * k + br * 5), 5 * k, 4 * k, 4.4f * k); Round(c, Cotton, 3, 0); } else { c.Swell(Through(7 * k, -9 * k, 8 * k, -1.6f), 5 * k, 4 * k); Round(c, Cotton, 3, 0); } hx = 7 * k; hy = -25 * k - br;
            }
            else { Paws(c, p, Ginger, Ginger, new[] { 10f, 7f, -7f, -10f }, -9, 4); c.Swell(Through(-9 * k, -12 * k - h, 0, -12 * k - h + (p.Run ? p.Beat : 0), 9 * k, -13 * k - h), 13 * k, 12 * k, 13 * k); Round(c, Ginger, 7, 0.1f, 1, 0.1f, 0.03f, stripes(0, 5)); hx = 14 * k; hy = -20 * k - h; }
            foreach (int m in new[] { 0, 1 }) { float u = hx + (-6 + m * 9) * k; c.Poly(u - 3.6f * k, hy - 4 * k, u - 1 * k, hy - 13 * k, u + 4 * k, hy - 5 * k); Round(c, m == 0 ? Dim(Ginger, 0.15f) : Ginger, 3, 0); c.Poly(u - 1.4f * k, hy - 6 * k, u - 0.4f * k, hy - 10 * k, u + 2 * k, hy - 6 * k).Within().Fill(0xF09A90); }
            c.Oval(hx, hy, 9.6f * k, 8 * k); Round(c, Ginger, 7, 0.06f, 1, 0.1f, 0.05f); foreach (float o in new[] { -2f, 1f, 4f }) c.Stroke(1.4f, 1, hx + o * k, hy - 7.4f * k, hx + (o * 0.8f + 0.6f) * k, hy - 4 * k).Within().Fill(0x9A4A1E); foreach (float o in new[] { 0f, 3f }) c.Stroke(1.2f, 1, hx - 9 * k, hy + o * k, hx - 5 * k, hy + (o + 0.6f) * k).Within().Fill(0x9A4A1E);
            c.Oval(hx + 5.4f * k, hy + 3.4f * k, 4 * k, 2.8f * k).Within().Fill(0xFFF8EC); c.Dot(hx + 6 * k, hy + 1.6f * k, 0xFFE0707C); c.Dot(hx + 7 * k, hy + 1.6f * k, 0xFFE0707C); bool nap = gait == "stand" && t >= 0.74f; Button(c, hx + 2 * k, hy, 0x5AB06A, nap); Button(c, hx + 8 * k, hy - 0.4f, 0x5AB06A, nap); c.Stroke(1, 1, hx + 9 * k, hy + 3 * k, hx + 14 * k, hy + 2 * k).Fill(0xFFFFFF); c.Stroke(1, 1, hx + 9 * k, hy + 4.4f * k, hx + 14 * k, hy + 5.4f * k).Fill(0xFFFFFF); Blush(c, hx - 0.6f * k, hy + 3.4f * k);
        }

        static void Duckling(PixelCanvas c, int age, string gait, float t)
        {
            PetPose p = Sit9(age, gait, t, 3); float k = p.K * 0.95f, roll = p.Run || p.Walk ? p.Beat * 1.6f : 0, h = p.Hop + 4 * k, br = Wave(t, 0) * 0.5f; Sparkle(c, p, -14 * k, 0xFFE070);
            foreach (int m in new[] { 0, 1 }) { float s = p.Run || p.Walk ? Wave(t, m * 0.5f) * 4 * k : 0, u = p.Run || p.Walk ? Math.Max(0, Wave(t, m * 0.5f + 0.25f)) * 2.4f : 0, x = (m == 0 ? 2 : -2) * k; c.Stroke(2, 2, x, -6 * k, x + s, -1.6f - u).Fill(m == 0 ? 0xC06020 : 0xE8842C); c.Poly(x + s - 2 * k, -u, x + s + 4.4f * k, -u, x + s, -3 * k - u).Fill(m == 0 ? 0xC06020 : 0xF8A040); }
            c.Oval(-1 * k, -5.6f * k - h + br * 0.3f, 10.4f * k, 7.6f * k).Swell(Through(-8 * k, -8 * k - h, -14 * k, -11 * k - h - br), 7 * k, 2); Round(c, Fluff, 8, 0.22f, 1, 0.4f, 0.03f);
            float w = p.Act || p.Run ? Wave(t, 0) * 4 - 4 : 0; c.Swell(Through(1 * k, -7 * k - h, -5 * k, -6 * k - h + w * 0.6f, -10 * k, -6 * k - h + w * 1.6f), 7 * k, 6 * k, 2); Round(c, Dim(Fluff, 0.12f, 0xB06A10), 3, 0.2f, 1, 0.2f, 0.04f);
            float hx = 5 * k + roll, hy = -17 * k - h - br - (p.Act ? 2 : 0); c.Oval(hx, hy, 7.4f * k, 7 * k); Round(c, Fluff, 7, 0.14f, 1, 0.4f, 0.06f); c.Swell(Through(hx - 1, hy - 6 * k, hx - 3 * k, hy - 10 * k + br), 2, 1).Fill(0xFFE468);
            if (p.Act) { c.Swell(Through(hx + 5 * k, hy, hx + 13 * k, hy - 2 * k), 4 * k, 2).Swell(Through(hx + 5 * k, hy + 2 * k, hx + 12 * k, hy + 4.6f * k), 3 * k, 2); Round(c, Bill, 2, 0); } else { c.Swell(Through(hx + 5 * k, hy + 1 * k, hx + 9 * k, hy + 1.4f * k, hx + 13 * k, hy + 1 * k), 4.6f * k, 3.4f * k, 3 * k); Round(c, Bill, 2, 0); }
            Button(c, hx + 2.6f * k, hy - 1.4f * k, 0x6A4A2A, gait == "stand" && t >= 0.74f); Blush(c, hx + 0.6f * k, hy + 2.6f * k);
        }

        // ---- the plain wild ones ----

        static void GreyWolf(PixelCanvas c, int age, string gait, float t) => Wolf(c, 1, gait, t, GreyCoat, GreyFur, 0xF0C040, 3);
        /// <summary>A cat of the high cliffs with rosettes and a spark in the tail.</summary>
        static void Leopard(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = Amber9, Long = 31, LegF = 34, LegH = 36, ChestR = 14, WaistR = 10, HipR = 12, NeckX = 17, NeckY = -9, NeckR = 9, LimbF = 9.5f, LimbH = 14, FootR = 6, Hair = 0.1f, Big = 0.78f };
            b.Marks = (f, x, y, l, tone) =>
            {
                if (y > -7) return tone; int v = (int)Math.Floor(y / 7f), u0 = (int)Math.Floor((x + (v & 1) * 4) / 8f); // each spot keeps near its own place, not in it
                for (int v1 = v - 1; v1 <= v + 1; v1++) for (int u = u0 - 1; u <= u0 + 1; u++) { if (Grain(u * 7, v1 * 3) < 0.12f) continue; float cx = u * 8 - (v1 & 1) * 4 + 4 + (Grain(u, v1) - 0.5f) * 5, cy = v1 * 7 + 3.5f + (Grain(u + 50, v1) - 0.5f) * 4, dx = (x - cx) * 0.9f, dy = y - cy, d = (float)Math.Sqrt(dx * dx + dy * dy), r = 1.7f + Grain(u, v1 + 9) * 1.3f; if (d < r) return d > r - 1.2f && Grain(x, y) > 0.2f ? 0xFF3A2418 : Ink.Mix(tone, 0xFFB06A20, 0.65f); }
                return tone;
            };
            b.Behind = f => { float k = f.K, x = f.Hip.X - 9 * k, y = f.Hip.Y - 3 * k, s = f.W(0) * 6 * k; var p = Through(x + 6 * k, y, x - 13 * k, y + 8 * k - f.Wind * 12, x - 27 * k, y + 12 * k + s - f.Wind * 18, x - 38 * k, y + 1 * k + s - f.Wind * 12); c.Swell(p, 8 * k, 6.4f * k, 6 * k, 5 * k); Round(c, Amber9, 4, 0.1f, 1, 0, 0, (u, v, l, tone) => (u + v) / 5 % 2 == 0 ? Ink.Mix(tone, 0xFF3A2418, 0.7f) : tone); Vec2 e = p[p.Count - 1]; Glow(c, e.X, e.Y, 11, 0x80C8FF, 0.55f); float z = Grain((int)(t * 4), 7) * 5; c.Stroke(1.4f, 1, e.X, e.Y, e.X - 4, e.Y - 5 + z, e.X - 1, e.Y - 8, e.X - 6, e.Y - 14 + z).Fill(0xD8F0FF); };
            b.Head = f =>
            {
                float k = f.HeadK, x = f.Head.X, y = f.Head.Y; foreach (int m in new[] { 0, 1 }) { float u = x - 7 * k + m * 8 * k; c.Oval(u, y - 7.6f * k, 3.8f * k, 4 * k); Round(c, m == 0 ? Dim(Amber9, 0.25f) : Amber9, 3, 0); c.Oval(u + 0.5f * k, y - 7 * k, 1.8f * k, 2 * k).Fill(0x5A2C20); }
                c.Oval(x - 1 * k, y, 10 * k, 9 * k).Oval(x + 8 * k, y + 4 * k, 6 * k, 4.8f * k); Round(c, Amber9, 7, 0.06f, 1, 0.2f, 0.06f); for (int i = 0; i < 7; i++) c.Dot(x + (-8 + i * 2) * k, y + (-5 + i * 37 % 5) * k, 0xFF3A2418); c.Stroke(1.4f, 1, x + 5 * k, y + 1 * k, x + 7 * k, y + 6 * k).Within().Fill(0x3A2418); c.Oval(x + 10 * k, y + 5.6f * k, 3.6f * k, 2.4f * k).Within().Fill(0xFFF6E0);
                c.Poly(x + 10 * k, y + 1 * k, x + 14.4f * k, y + 1.6f * k, x + 12.6f * k, y + 3.6f * k).Fill(0x7A3A3A); if (f.Act) { c.Poly(x + 5 * k, y + 7 * k, x + 13 * k, y + 6 * k, x + 11 * k, y + 12 * k, x + 6 * k, y + 11 * k).Fill(0x5A1A28); foreach (float o in new[] { 7f, 11f }) c.Poly(x + (o - 1) * k, y + 6.4f * k, x + (o + 1) * k, y + 6.4f * k, x + o * k, y + 10 * k).Fill(0xFFFFFF); } Gaze(c, x + 4.6f * k, y - 1 * k, 0x80E8FF, false, true);
            };
            Quad(c, b, 1, gait, t);
        }
        static void Ibex(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = Stone9, Long = 25, LegF = 40, LegH = 41, ChestR = 14.5f, WaistR = 11.5f, HipR = 12, NeckX = 13, NeckY = -21, NeckR = 7.6f, LimbF = 7.6f, LimbH = 11.5f, FootR = 4.6f, Hoofs = true, FootInk = 0x3A3038, Hair = 0.16f, Big = 0.74f };
            b.Marks = (f, x, y, l, tone) => y > -14 * f.K ? Ink.Mix(tone, 0xFF3E3438, 0.55f) : !f.Limb && y > f.Hip.Y + 8 * f.K && y < f.Hip.Y + 15 * f.K && x > f.Hip.X && x < f.Chest.X ? Pick(Cotton, l) : tone; b.Behind = f => { float k = f.K; c.Swell(Through(f.Hip.X - 8 * k, f.Hip.Y - 6 * k, f.Hip.X - 15 * k, f.Hip.Y - (6 + f.Wind * 6) * k), 6 * k, 2); Round(c, Cotton, 3, 0.1f); };
            b.Head = f =>
            {
                float k = f.HeadK, x = f.Head.X, y = f.Head.Y; int ox = (int)c.OriginX, oy = (int)c.OriginY; foreach (int m in new[] { 0, 1 }) { float u = x - 3 * k + m * 3.4f * k; c.Swell(Through(u, y - 5 * k, u - 3 * k, y - 19 * k, u - 15 * k, y - 28 * k, u - 28 * k, y - 22 * k, u - 31 * k, y - 13 * k), 6 * k, 6.4f * k, 5 * k, 4 * k, 1.4f); Round(c, m == 0 ? Dim(Horn, 0.35f) : Horn, 3, 0, 1, 0, 0, (px, py, l, tone) => ((px - ox) + (oy - py) + 400) % 5 == 0 ? Ink.Mix(tone, 0xFF3A2A20, 0.5f) : tone); }
                c.Poly(x - 6 * k, y - 2 * k, x - 16 * k, y - 1 * k, x - 7 * k, y + 4 * k); Round(c, Stone9, 3, 0); c.Oval(x - 1 * k, y, 7 * k, 7 * k).Swell(Through(x, y, x + 8 * k, y + 4 * k, x + 14 * k, y + 8 * k), 12 * k, 9 * k, 7 * k); Round(c, Stone9, 6, 0.05f, 1, 0.5f, 0.05f); c.Oval(x + 14 * k, y + 8 * k, 3 * k, 2.6f * k).Within().Fill(0xF0E6DA); c.Dot(x + 16 * k, y + 7 * k, 0xFF2A2028); c.Swell(Through(x + 9 * k, y + 11 * k, x + 8 * k - f.Wind * 5, y + 19 * k), 4 * k, 1).Fill(0x5A4E4A); Gaze(c, x + 3 * k, y - 1 * k, 0xF0B848, false);
            };
            Quad(c, b, 1, gait, t);
        }
        /// <summary>In the air it is always in the air: standing is hanging on the wind.</summary>
        static void Crane9(PixelCanvas c, int age, string gait, float t)
        {
            float k = 0.62f, y0 = -52 + Wave(t, 0.3f) * 2, beat = gait == "stand" ? 0.2f + Wave(t, 0) * 0.14f : 0.3f + Wave(t, 0) * 0.75f;
            foreach (int m in new[] { 0, 1 }) c.Stroke(2, 1.4f, -14 * k, y0 + (2 + m * 2) * k, -48 * k, y0 + (6 + m * 3) * k + Wave(t, m * 0.2f)).Fill(m == 0 ? 0x2A2C38 : 0x484C5C); FeatherWing(c, 4 * k, y0 - 4 * k, k, beat, true, CraneB, Dim(CraneW, 0.1f), 74);
            c.Swell(Through(-26 * k, y0 + 1 * k, -8 * k, y0, 12 * k, y0 - 2 * k), 5 * k, 19 * k, 14 * k); Round(c, CraneW, 7, 0.1f); for (int i = 0; i < 3; i++) { c.Swell(Through(-20 * k, y0 + (-2 + i * 2) * k, -38 * k, y0 + (-1 + i * 4) * k), 6 * k, 1.4f); Round(c, CraneB, 2, 0); }
            c.Swell(Through(10 * k, y0 - 3 * k, 24 * k, y0 - 5 * k, 38 * k, y0 - 12 * k, 50 * k, y0 - 13 * k), 11 * k, 7 * k, 6 * k, 6 * k); int ox = (int)c.OriginX; Round(c, CraneW, 4, 0, 1, 0, 0, (u, v, l, tone) => u - ox > 20 * k && u - ox < 44 * k ? Pick(CraneB, l) : tone); c.Oval(51 * k, y0 - 14 * k, 5.4f * k, 5 * k); Round(c, CraneW, 4, 0); c.Oval(51 * k, y0 - 17 * k, 3.8f * k, 2.2f * k).Fill(0xE02C34); c.Swell(Through(55 * k, y0 - 13 * k, 70 * k, y0 - 10 * k), 3, 1).Fill(0xC8B070); c.Dot(53 * k, y0 - 14 * k, 0xFF1E1426);
            FeatherWing(c, 1 * k, y0 - 3 * k, k, beat, false, CraneB, CraneW, 82);
        }

        public static Dictionary<string, Action<PixelCanvas, int, string, float>> Little() => new Dictionary<string, Action<PixelCanvas, int, string, float>> { ["rabbit"] = Hare, ["redpanda"] = RedPanda, ["tabby"] = Tabby, ["duckling"] = Duckling, ["capybara"] = Capybara, ["owlet"] = Owlet, ["hedgehog"] = Hedgehog };
        public static Dictionary<string, Action<PixelCanvas, int, string, float>> Plainly() => new Dictionary<string, Action<PixelCanvas, int, string, float>> { ["greywolf"] = GreyWolf, ["stormleopard"] = Leopard, ["ibex"] = Ibex, ["crane"] = Crane9, ["panda"] = Panda, ["buffalo"] = Buffalo };
    }
}
