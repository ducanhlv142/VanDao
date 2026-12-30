using System;
using System.Collections.Generic;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Those nobody asked for by name: the wedding gifts of the mountain king, the bird on the bronze drums, the guardian of village gates, and more small ones.</summary>
    public static partial class Divine
    {
        static readonly uint[] Slate9 = Tones(0x0E2028, 0x1A3A44, 0x2A5A60, 0x4A8480, 0x7EB4A4, 0xCCECD4), Shell9 = Tones(0x1A1428, 0x322644, 0x4E3E66, 0x74608C, 0xA48EB8, 0xE0D0E8), Viper = Tones(0x3A0E1A, 0x6E1A26, 0xA83030, 0xDC5A3C, 0xF89C64, 0xFFE0A8),
            Ivory = Tones(0x8A7450, 0xC0A878, 0xE8D8AC, 0xFFF6DC, 0xFFFFFF), Tusker = Tones(0x3E3650, 0x5E5674, 0x867E9A, 0xB0A8BE, 0xD8D2E0, 0xF8F4FC), Cinnabar = Tones(0x5A0E1E, 0x8E1A28, 0xC42E30, 0xEC5A42, 0xFF9C6C, 0xFFDCA8),
            Raven = Tones(0x14101C, 0x261E30, 0x3E324A, 0x5C4C68, 0x86748E, 0xC4B4C4), Glaze = Tones(0x1E4A4A, 0x347470, 0x58A294, 0x8CCAB4, 0xC4ECD4, 0xF4FFF0), Curl = Tones(0x7A3A14, 0xB4641C, 0xE49A30, 0xFCCB5C, 0xFFF0A8), Verdi = Tones(0x1C3830, 0x2E5C4C, 0x4C8A6A, 0x86B47E, 0xD0D48C, 0xFFF4B8), Gilt = Tones(0x6A3C10, 0xA06A1C, 0xD49C30, 0xF8CC58, 0xFFF0A4, 0xFFFFE0),
            Milk = Tones(0x8A7898, 0xBCAAC4, 0xE2D6E6, 0xF8F0F6, 0xFFFFFF, 0xFFFFFF), Capy = Tones(0x3E2418, 0x643E26, 0x8E5E38, 0xB8844E, 0xDCAE74, 0xF8DCA8), Owl9 = Tones(0x4A3428, 0x7A5A44, 0xAA8664, 0xD4B48C, 0xF4DEB8, 0xFFF8E4), Quill = Tones(0x2A1E20, 0x4E3A36, 0x7A5E50, 0xAC8E72, 0xDCC4A0, 0xFFF4D8);

        // ---- the dark warrior of the north: a tortoise and a snake that agreed ----

        static void Xuanwu(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = Slate9, Long = 25, LegF = 17, LegH = 17, ChestR = 14, WaistR = 15, HipR = 14, NeckX = 23, NeckY = -13, NeckR = 7.4f, LimbF = 14, LimbH = 15, FootR = 8, Hair = 0.03f, FootInk = 0xD8E8D0 };
            b.Marks = (f, x, y, l, tone) => f.Cub ? tone : Scales(x + 900, y + 900, tone, 0xFF0A1820, 0.4f);
            List<Vec2> snake = null;
            b.Behind = f =>
            {
                float k = f.K, s = f.W(0) * 3 * k, rise = f.Act ? 14 * k : 0; if (!f.Cub) Glow(c, 0, f.Hip.Y, 60 * k, 0x60B0D0, 0.24f);
                c.Swell(Through(f.Hip.X - 6 * k, f.Hip.Y + 5 * k, f.Hip.X - 20 * k, f.Hip.Y + 9 * k, f.Hip.X - 27 * k, f.Hip.Y + 6 * k + s), 9 * k, 5 * k, 1.4f); Round(c, Slate9, 4, 0);
                snake = Through(f.Hip.X - 4 * k, f.Hip.Y + 2 * k, f.Hip.X - 22 * k, f.Hip.Y - 12 * k, f.Hip.X - 20 * k, f.Hip.Y - 36 * k, f.Hip.X - 2 * k, f.Hip.Y - 47 * k - rise * 0.5f + s, f.Hip.X + 14 * k + s, f.Hip.Y - 53 * k - rise, f.Hip.X + 27 * k + s, f.Hip.Y - 47 * k - rise + s);
                c.Swell(snake.GetRange(0, snake.Count / 2), 9 * k, 9.6f * k, 9 * k); Round(c, Dim(Viper, 0.12f), 4, 0, 1, 0, 0, (u, v, l, tone) => (u + v * 2) / 5 % 3 == 0 ? Ink.Mix(tone, 0xFF2A0A18, 0.5f) : tone);
            };
            b.Over = f =>
            {
                float k = f.K, cx = (f.Hip.X + f.Chest.X) / 2 - 1 * k, cy = f.Hip.Y + 3 * k, w = 37 * k, h = 30 * k;
                c.Blob(cx - w, cy + 5 * k, cx - w * 0.86f, cy - h * 0.55f, cx - w * 0.36f, cy - h, cx + w * 0.3f, cy - h, cx + w * 0.82f, cy - h * 0.55f, cx + w, cy + 5 * k, cx + w * 0.4f, cy + 9 * k, cx - w * 0.4f, cy + 9 * k); float ox = c.OriginX, oy = c.OriginY;
                Round(c, Shell9, 14 * (f.Cub ? 0.7f : 1), 0.03f, 1, 0, 0.02f, (u, v, l, tone) =>
                {
                    float x = (u - ox - cx) / k, y = (v - oy - cy) / k; if (y > 1.5f - x * x * 0.004f) return Pick(Gilt, l * 0.9f); // the rim
                    float gx = x / 14f, gy = (y + 12) / 13f, row = (float)Math.Round(gy), off = ((int)row & 1) * 0.5f, dx = gx + off - (float)Math.Round(gx + off), dy = gy - row, d = Math.Max(Math.Abs(dx) * 1.05f + Math.Abs(dy) * 0.5f, Math.Abs(dy)); return d > 0.45f ? Ink.Mix(tone, 0xFF120A20, 0.72f) : d < 0.17f ? Ink.Mix(tone, age == 3 ? 0xFFFFE890 : 0xFF70D8E8, 0.62f) : d > 0.30f && d < 0.36f ? Ink.Mix(tone, 0xFF120A20, 0.25f) : tone;
                });
                c.Swell(snake.GetRange(snake.Count / 2 - 2, snake.Count / 2 + 2), 9 * k, 8 * k, 6 * k); Round(c, Viper, 4, 0, 1, 0, 0, (u, v, l, tone) => (u - v + 900) / 5 % 3 == 0 ? Ink.Mix(tone, 0xFF2A0A18, 0.5f) : tone); Vec2 e = snake[snake.Count - 1]; float z = f.HeadK * (f.Cub ? 0.8f : 1);
                c.Oval(e.X, e.Y, 7 * z, 4.8f * z).Swell(Through(e.X, e.Y, e.X + 10 * z, e.Y + 2 * z), 8 * z, 5 * z); Round(c, Viper, 4, 0, 1, 0, 0.06f); Gaze(c, e.X + 2 * z, e.Y - 1 * z, 0xFFE060, false, true); float flick = f.W(0.3f) > 0 ? 1 : 0.4f; c.Stroke(1, 1, e.X + 11 * z, e.Y + 3 * z, e.X + (11 + 7 * flick) * z, e.Y + 4 * z).Fill(0xFF5070);
            };
            b.Head = f =>
            {
                float k = f.HeadK, x = f.Head.X, y = f.Head.Y; c.Oval(x, y, 9 * k, 7.6f * k).Swell(Through(x + 2 * k, y + 1 * k, x + 13 * k, y + 2.6f * k), 11 * k, 7 * k); Round(c, Slate9, 6, 0.03f, 1, 0, 0.05f); c.Swell(Through(x - 8 * k, y - 4 * k, x - 17 * k, y - 8 * k - f.Wind * 2), 5 * k, 1).Swell(Through(x - 5 * k, y - 6 * k, x - 12 * k, y - 13 * k), 4.4f * k, 1); Round(c, Gilt, 2, 0);
                c.Stroke(1, 1, x + 5 * k, y + 5 * k, x + 15 * k, y + 5 * k).Within().Fill(0x0A1820); c.Swell(Through(x + 1 * k, y + 6 * k, x - 1 * k, y + 14 * k, x + 3 * k + f.W(0.2f), y + 21 * k), 6 * k, 4 * k, 1).Fill(0xD8E8E0); Gaze(c, x + 4 * k, y - 1 * k, 0x70F0FF, f.Cub, true);
            };
            Quad(c, b, age, gait, t);
        }

        // ---- the elephant with nine tusks ----

        static void NineTusks(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = Tusker, Long = 26, LegF = 33, LegH = 33, ChestR = 21, WaistR = 21, HipR = 20, NeckX = 17, NeckY = -13, NeckR = 13, LimbF = 15, LimbH = 17, FootR = 8.6f, Hair = 0.05f, FootInk = 0xF4E8D0 };
            b.Marks = (f, x, y, l, tone) => Grain(x / 3, y / 2) > 0.9f ? Ink.Mix(tone, 0xFF3E3650, 0.25f) : tone;
            b.Behind = f => { float k = f.K, x = f.Hip.X - 17 * k, y = f.Hip.Y - 6 * k, s = f.W(0) * 4 * k; if (!f.Cub) Glow(c, 0, f.Hip.Y, 60 * k, 0xFFE8B0, 0.2f); var p = Through(x + 5 * k, y, x - 5 * k, y + 8 * k, x - 7 * k + s, y + 24 * k); c.Swell(p, 5 * k, 3 * k, 2); Round(c, Tusker, 3, 0); c.Oval(p[p.Count - 1].X, p[p.Count - 1].Y + 2 * k, 3 * k, 5 * k); Round(c, Cinnabar, 3, 0.2f); };
            b.Over = f =>
            {
                if (f.Cub) return; float k = f.K, cx = (f.Hip.X + f.Chest.X) / 2 - 3 * k, top = f.Hip.Y - 22 * k; float ox = c.OriginX, oy = c.OriginY; // a cloth for a wedding, with the sun of the drums on it
                c.Blob(cx - 15 * k, top, cx + 15 * k, top, cx + 18 * k, top + 16 * k, cx + 17 * k, top + 33 * k, cx, top + 37 * k, cx - 17 * k, top + 33 * k, cx - 18 * k, top + 16 * k); Round(c, Cinnabar, 9, 0.04f, 1, 0, 0.04f, (u, v, l, tone) => { float x = (u - ox - cx) / k, y = (v - oy - top - 18 * k) / k, d = (float)Math.Sqrt(x * x + y * y), a = (float)Math.Atan2(y, x); return y > 12 && y < 15 || d > 9.5f && d < 11 || d < 3 || d < 7.6f && Math.Abs(Math.Sin(a * 4)) < 0.34f + (7.6f - d) * 0.05f ? Pick(Gilt, l) : tone; });
                for (int i = 0; i < 6; i++) { float x = cx + (-15 + i * 6) * k; c.Oval(x, top + (36 + (i == 2 || i == 3 ? 3 : 1)) * k + f.W(i * 0.15f), 1.7f * k, 2.6f * k); } Round(c, Gilt, 2, 0);
            };
            b.Head = f =>
            {
                float k = f.HeadK * (f.Cub ? 0.86f : 1), x = f.Head.X, y = f.Head.Y, flap = (f.Run ? f.W(0) * 5 : f.W(0) * 1.6f) * k;
                void Tusk(int i, bool far) { float r = (15 + i * 4.4f) * k, u = x + (8 - i * 1.6f) * k + (far ? 5 * k : 0), v = y + (9 + i * 1.8f) * k; c.Swell(Through(u, v, u + r * 0.55f, v + (6 - i) * k, u + r, v - (1 + i * 3.4f) * k), 4.6f * k, 3.8f * k, 1); Round(c, far ? Dim(Ivory, 0.3f) : Ivory, 2.6f, 0, 1, 0, 0.06f); }
                if (!f.Cub) for (int i = 3; i >= 0; i--) Tusk(i, true);
                c.Oval(x + 6 * k, y - 4 * k, 8 * k, 11 * k); Round(c, Dim(Tusker, 0.25f), 5, 0.03f); c.Oval(x, y, 14 * k, 15 * k).Oval(x + 2 * k, y - 9 * k, 10 * k, 8 * k); Round(c, Tusker, 10, 0.04f, 1, 0, 0.04f);
                float s = f.W(0.1f) * 3 * k; var trunk = f.Act ? Through(x + 9 * k, y + 4 * k, x + 21 * k, y + 4 * k, x + 28 * k, y - 9 * k, x + 25 * k + s, y - 25 * k, x + 33 * k + s, y - 30 * k) : Through(x + 9 * k, y + 4 * k, x + 17 * k, y + 14 * k, x + 17 * k + s * 0.4f, y + 29 * k, x + 13 * k + s, y + (f.Cub ? 36 : 43) * k, x + 20 * k + s, y + (f.Cub ? 38 : 46) * k); c.Swell(trunk, 15 * k, 12 * k, 9 * k, 7 * k, 5.4f * k); Round(c, Tusker, 6, 0, 1, 0, 0.02f, (u, v, l, tone) => (f.Act ? u + v : v) % 4 == 0 ? Ink.Mix(tone, 0xFF3E3650, 0.3f) : tone);
                if (f.Cub) Tusk(0, false); else for (int i = 4; i >= 0; i--) Tusk(i, false);
                c.Blob(x - 5 * k, y - 11 * k, x - 15 * k, y - 14 * k, x - 24 * k - flap, y - 5 * k, x - 23 * k - flap, y + 10 * k, x - 13 * k, y + 18 * k, x - 5 * k, y + 8 * k); Round(c, Tusker, 6, 0.04f, 1, 0.4f, 0.07f); c.Blob(x - 9 * k, y - 7 * k, x - 19 * k - flap, y - 3 * k, x - 18 * k - flap, y + 8 * k, x - 11 * k, y + 11 * k).Within().Fill(0xD89CA4);
                if (!f.Cub) { c.Poly(x + 2 * k, y - 16 * k, x + 10 * k, y - 12 * k, x + 9 * k, y - 3 * k, x + 4 * k, y - 6 * k).Within(); Round(c, Cinnabar, 3, 0, 1, 0, 0.05f); c.Oval(x + 6.6f * k, y - 9 * k, 1.8f * k, 1.8f * k).Fill(0xFFE070); } Gaze(c, x + 5 * k, y + 0.6f * k, 0xFFC040, f.Cub);
            };
            Quad(c, b, age, gait, t);
        }

        // ---- the horse with nine red manes ----

        static void NineManes(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = Raven, Long = 30, LegF = 46, LegH = 47, ChestR = 15.5f, WaistR = 11.5f, HipR = 14, NeckX = 21, NeckY = -30, NeckR = 9, LimbF = 9.5f, LimbH = 15.5f, FootR = 5.6f, Hoofs = true, FootInk = 0xE8B048, Hair = 0.05f };
            b.Marks = (f, x, y, l, tone) => y > -17 * f.K ? Pick(Cinnabar, l) : tone;
            // Each mane is a banner of its own.
            void Banner(Frame f, float x, float y, float len, int i, float w) { float k = f.K, s = f.W(i * 0.17f) * 4 * k, up = f.Wind * 12; c.Swell(Through(x + 2 * k, y, x - len * 0.3f * k, y - (3 + up * 0.3f) * k + s * 0.4f, x - len * 0.66f * k, y + (len * 0.22f - up) * k + s, x - len * k - f.Wind * 9, y + (len * 0.34f - up) * k + s * 1.6f), w * 0.7f * k, w * k, w * 0.8f * k, 1); Round(c, Cinnabar, 5, 0.26f, 1, 0.2f, i % 2 == 0 ? 0.06f : -0.03f); }
            b.Behind = f => { float k = f.K, x = f.Hip.X - 10 * k, y = f.Hip.Y - 6 * k; if (!f.Cub) Glow(c, 0, f.Hip.Y, 60 * k, 0xFF7050, 0.22f); for (int i = 0; i < 4; i++) Banner(f, x + 4 * k, y + i * 2 * k, 30 + i * 5, i, 9); };
            b.Over = f => { int n = f.Cub ? 5 : 9; for (int i = 0; i < n; i++) { float q = i / (n - 1f); Banner(f, f.Chest.X - 7 * f.K + (f.Head.X - 5 * f.HeadK - f.Chest.X + 7 * f.K) * q, f.Chest.Y - 13 * f.K + (f.Head.Y - 7 * f.HeadK - f.Chest.Y + 13 * f.K) * q, f.Cub ? 20 : 36 - q * 6, i, f.Cub ? 7 : 9.5f); } if (f.Cub) return; float k = f.K, m = (f.Hip.X + f.Chest.X) / 2; c.Blob(m - 11 * k, f.Hip.Y - 13 * k, m + 9 * k, f.Hip.Y - 13 * k, m + 11 * k, f.Hip.Y + 5 * k, m - 1 * k, f.Hip.Y + 9 * k, m - 12 * k, f.Hip.Y + 5 * k).Within(); Round(c, Gilt, 5, 0.05f, 1, 0, 0, (u, v, l, tone) => (u + v) % 6 == 0 || (u - v + 600) % 6 == 0 ? Ink.Mix(tone, 0xFF8E1A28, 0.7f) : tone); };
            b.Head = f =>
            {
                float k = f.HeadK, x = f.Head.X, y = f.Head.Y; foreach (int m in new[] { 0, 1 }) { c.Poly(x + (-6 + m * 4) * k, y - 4 * k, x + (-5 + m * 4) * k - f.Wind * 3, y - 15 * k, x + m * 4 * k, y - 4 * k); Round(c, m == 0 ? Dim(Raven, 0.25f) : Raven, 2, 0); }
                c.Oval(x - 1 * k, y, 8 * k, 8.4f * k).Swell(Through(x, y, x + 9 * k, y + 5.6f * k, x + (f.Cub ? 13 : 18) * k, y + 11 * k), 15 * k, 11 * k, 9 * k); Round(c, Raven, 7, 0.04f, 1, 0.6f, 0.05f); float sx = x + (f.Cub ? 14 : 19) * k; c.Dot(sx + 1, y + 10 * k, 0xFFFF9060); c.Stroke(1, 1, sx - 1, y + 14 * k, sx - 5 * k, y + 13 * k).Within().Fill(0x0A0810);
                Banner(f, x + 1 * k, y - 7 * k, 15, 3, 6); if (!f.Cub) { c.Stroke(2, 2, x + 7 * k, y - 4 * k, x + 5 * k, y + 11 * k).Within().Fill(0xE8B040); c.Oval(x + 3 * k, y - 6 * k, 2.4f * k, 2.4f * k).Fill(0xFFE070); } Gaze(c, x + 3 * k, y - 0.4f * k, 0xFFB040, f.Cub);
            };
            Quad(c, b, age, gait, t);
        }

        // ---- the guardian of village gates ----

        static void Nghe(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = Glaze, Long = 23, LegF = 30, LegH = 31, ChestR = 17, WaistR = 12.5f, HipR = 15, NeckX = 14, NeckY = -19, NeckR = 13, LimbF = 12, LimbH = 17, FootR = 7.4f, Hair = 0.02f, FootInk = 0x1E4A4A };
            void Spiral(float x, float y, float r, uint[] tones) { c.Oval(x, y, r, r); Round(c, tones, r * 0.8f, 0, 1, 0, 0.05f); for (int i = 0; i < 15; i++) { float a = i * 0.62f, q = r * (0.86f - i * 0.058f); c.Dot(x + (float)Math.Cos(a) * q, y + (float)Math.Sin(a) * q, tones[0]); } }
            b.Behind = f => { float k = f.K, x = f.Hip.X - 11 * k, y = f.Hip.Y - 6 * k, s = f.W(0) * 3 * k; if (!f.Cub) Glow(c, 0, f.Hip.Y, 58 * k, 0x90F0D0, 0.22f); for (int i = 0; i < 5; i++) Tongue(c, x + 4 * k, y + 2 * k, (-6 - i * 4) * k - f.Wind * 6, (-26 + i * 6) * k + s, 10 * k, f.W(i * 0.2f) * 3 * k, 0xB4641C, 0xF0A838, 0xFFF0A8); Spiral(x - 2 * k, y - 2 * k, 7 * k, Curl); };
            b.Over = f =>
            {
                float k = f.K; if (!f.Cub) { foreach (var (u, v, r) in new[] { (-3f, 4f, 7f), (24f, 6f, 6f) }) Spiral((u < 0 ? f.Hip.X : f.Chest.X - 24 * k) + u * k, f.Hip.Y + v * k, r * k, Curl); for (int i = 0; i < 6; i++) { float q = i / 5f; c.Oval(f.Hip.X + (f.Chest.X - f.Hip.X) * q, f.Hip.Y + (f.Chest.Y - f.Hip.Y) * q - 14 * k, 3.4f * k, 3.4f * k); } Round(c, Curl, 3, 0); }
                float x0 = f.Head.X - 5 * k, y0 = f.Head.Y + 5 * k; int n = f.Cub ? 7 : 11; for (int row = f.Cub ? 0 : 1; row >= 0; row--) for (int i = 0; i < n; i++) { float a = 1.25f + i / (n - 1f) * 3.3f, r = (15 + row * 8) * (f.Cub ? f.HeadK * 0.8f : k); Spiral(x0 + (float)Math.Cos(a) * r - f.Wind * 3 * row, y0 - (float)Math.Sin(a) * r * (a > 3.1f ? 1.25f : 1), (f.Cub ? 3.4f : 5.8f) * (row == 1 ? 1.1f : 1) * (f.Cub ? 1 : k), Curl); }
            };
            b.Head = f =>
            {
                float k = f.HeadK * (f.Cub ? 0.85f : 1), x = f.Head.X, y = f.Head.Y, gape = f.Act ? 5 * k : 1.6f * k; c.Swell(Through(x - 4 * k, y - 7 * k, x - 9 * k, y - 15 * k, x - 14 * k, y - 15 * k), 7 * k, 5 * k, 1); Round(c, Glaze, 3, 0); c.Swell(Through(x + 1 * k, y + 8 * k, x + 13 * k, y + 9 * k + gape), 8 * k, 6 * k); Round(c, Dim(Glaze, 0.15f), 3, 0); c.Blob(x + 3 * k, y + 5 * k, x + 18 * k, y + 5 * k, x + 15 * k, y + 8 * k + gape, x + 5 * k, y + 9 * k + gape).Fill(0x8A1E34);
                c.Oval(x, y, 13 * k, 11 * k).Oval(x + 11 * k, y + 2 * k, 9 * k, 6.4f * k); Round(c, Glaze, 8, 0.02f, 1, 0, 0.05f); c.Oval(x + 18 * k, y - 1 * k, 4 * k, 3.4f * k); Round(c, Curl, 3, 0); foreach (float o in new[] { 6f, 10f, 14f, 18f }) c.Poly(x + (o - 1.6f) * k, y + 6 * k, x + (o + 1.6f) * k, y + 6 * k, x + o * k, y + (o == 14 ? 12 : 9.4f) * k).Fill(0xFFFFF0);
                c.Swell(Through(x + 1 * k, y - 5 * k, x + 6 * k, y - 9 * k, x + 12 * k, y - 6 * k), 5 * k, 5 * k, 1); Round(c, Curl, 3, 0, 1, 0, 0.1f); c.Oval(x + 6 * k, y - 2 * k, 3.6f * k, 3.4f * k).Fill(0xFFFFFF); c.Oval(x + 7 * k, y - 1.8f * k, 1.9f * k, 2.1f * k).Fill(0x1A1420); c.Dot(x + 6.4f * k, y - 3 * k, 0xFFFFFFFF);
            };
            Quad(c, b, age, gait, t);
        }

        // ---- the bird on the bronze drums ----

        static void LacBird(PixelCanvas c, int age, string gait, float t)
        {
            bool cub = age == 0, act = gait == "act", run = gait == "run"; float k = cub ? 0.5f : age == 1 ? 1 : age == 2 ? 1.06f : 1.12f, hk = cub ? 0.72f : k, beat = Wave(t, 0), y0 = (cub ? -22 : -50) - beat * 3 * k, lift = act ? 0.95f + beat * 0.12f : run ? 0.35f + beat * 0.8f : 0.45f + beat * 0.5f; if (!cub) Glow(c, 0, y0, 66 * k, 0xE8D870, age == 3 ? 0.36f : 0.22f);
            uint[] etched(uint[] a, float q) { var r = (uint[])a.Clone(); for (int i = 0; i < r.Length; i++) r[i] = Ink.Mix(r[i], Gilt[Math.Min(5, i + 1)], q); return r; }
            for (int i = 0; i < 5; i++) { float s = Wave(t, i * 0.12f) * 3 * k; c.Swell(Through(-16 * k, y0 + 3 * k, -36 * k, y0 + (2 + i * 1.6f) * k + s * 0.5f, -(cub ? 40 : 64 - Math.Abs(i - 2) * 6) * k, y0 + (-6 + i * 6) * k + s), 6 * k, 7 * k, 4 * k); Round(c, i % 2 == 0 ? Verdi : etched(Verdi, 0.6f), 3, 0.08f, 1, 0, 0, (u, v, l, tone) => u % 6 == 0 ? Ink.Mix(tone, 0xFF1C3830, 0.5f) : tone); }
            foreach (int m in new[] { 0, 1 }) { c.Swell(Through(-9 * k, y0 + 8 * k, -22 * k, y0 + (13 + m * 3) * k, -36 * k, y0 + (12 + m * 5) * k + beat), 5 * k, 3 * k, 2); Round(c, m == 0 ? Dim(Gilt, 0.3f) : Gilt, 2, 0); }
            FeatherWing(c, 6 * k, y0 - 5 * k, k, lift, true, Gilt, Verdi, cub ? 58 : 74);
            float hx = (act ? 36 : 40) * k, hy = y0 - (act ? 20 : 13) * k; c.Swell(Through(-20 * k, y0 + 3 * k, -4 * k, y0 + 3 * k, 12 * k, y0, 27 * k, y0 - 7 * k, hx, hy), 7 * k, 22 * k, 20 * k, 11 * k, 9 * hk); float ox = c.OriginX, oy = c.OriginY; Round(c, Verdi, 8, 0.05f, 1, 0.1f, 0.03f, (u, v, l, tone) => { float x = (u - ox) / k, y = (v - oy - y0) / k; float d = (float)Math.Sqrt((x + 1) * (x + 1) + (y - 3) * (y - 3)); return d < 3 || d > 5.4f && d < 7 || x > 14 && x < 30 && ((int)(x * 0.5f) % 3 == 0) ? Pick(Gilt, l) : tone; });
            for (int i = 0; i < 3; i++) { c.Swell(Through(hx - 1 * hk, hy - 4 * hk, hx - (10 + i * 2) * hk, hy - (13 - i * 4) * hk, hx - (24 + i * 2) * hk, hy - (15 - i * 7) * hk + Wave(t, i * 0.2f) * 2), 4 * hk, 5 * hk, 1.4f); Round(c, i == 1 ? Gilt : Verdi, 2.4f, 0.05f, 1, 0, 0.06f); }
            c.Oval(hx, hy, 7 * hk, 6 * hk); Round(c, Verdi, 5, 0, 1, 0, 0.1f); float g = act ? 4 * hk : 0; c.Swell(Through(hx + 4 * hk, hy + 2 * hk, hx + 18 * hk, hy + 3 * hk + g, hx + (cub ? 20 : 34) * hk, hy + 6 * hk + g * 1.4f), 4 * hk, 3 * hk, 1); Round(c, Dim(Gilt, 0.2f), 2, 0); c.Swell(Through(hx + 4 * hk, hy, hx + 18 * hk, hy + 0.6f * hk, hx + (cub ? 21 : 36) * hk, hy + 4.4f * hk), 6 * hk, 4 * hk, 1); Round(c, Gilt, 2.4f, 0, 1, 0, 0.06f); c.Oval(hx + 2 * hk, hy - 0.6f * hk, 3 * hk, 3 * hk).Fill(0xFFF4B8); c.Oval(hx + 2.4f * hk, hy - 0.6f * hk, 1.6f * hk, 1.8f * hk).Fill(0x5A1020);
            FeatherWing(c, 1 * k, y0 - 3 * k, k, lift, false, Gilt, Verdi, cub ? 60 : 82);
            if (cub) Cloudlet(c, 0, 0, 0.9f); else for (int i = 0; i < 4; i++) Cloudlet(c, -44 + i * 28 + Wave(t, i * 0.2f) * 4, i % 2 * 4 - 3, 0.9f, 0xF4F0D8);
        }

        // ---- the deer of nine colours ----

        static readonly int[] NineHues = { 0xE84A5A, 0xF88A3C, 0xFCC83C, 0x9CD850, 0x40C08A, 0x40C0E0, 0x4A80E8, 0x8A60E0, 0xE070C8 };
        static void NineDeer(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = Milk, Long = 25, LegF = 46, LegH = 47, ChestR = 13, WaistR = 9.6f, HipR = 12, NeckX = 14, NeckY = -31, NeckR = 6.6f, LimbF = 7.6f, LimbH = 13, FootR = 4.6f, Hoofs = true, FootInk = 0xD8A040, Hair = 0.06f };
            b.Marks = (f, x, y, l, tone) => { if (f.Limb) return y > -10 * f.K ? Pick(Gilt, l) : tone; float q = (x - f.Hip.X + 12 * f.K + (y - f.Hip.Y) * 0.5f + 3 * (float)Math.Sin(y * 0.3f / f.K)) / (6.4f * f.K); int i = (int)Math.Floor(q); if (i < 0 || i > 8 || y > f.Hip.Y + 6 * f.K || l < 0.34f) return tone; float d = Math.Abs(q - i - 0.5f); return d < 0.33f ? Ink.Mix(tone, Ink.Rgb(NineHues[i]), 0.72f) : tone; };
            b.Behind = f => { float k = f.K; if (!f.Cub) Glow(c, 0, f.Hip.Y, 60 * k, 0xFFE0F8, 0.24f); c.Swell(Through(f.Hip.X - 8 * k, f.Hip.Y - 5 * k, f.Hip.X - 15 * k, f.Hip.Y - 4 * k, f.Hip.X - 19 * k, f.Hip.Y - (9 + f.Wind * 6) * k), 8 * k, 8 * k, 2); Round(c, Milk, 4, 0.2f); };
            b.Over = f => { if (f.Cub) return; for (int i = 0; i < 9; i++) { float q = i / 8f, k = f.K, x = f.Chest.X + (f.Head.X - f.Chest.X) * q - (9 - q * 3) * k, y = f.Chest.Y + (f.Head.Y - f.Chest.Y) * q - (8 - q * 2) * k, s = f.W(i * 0.13f) * 3 * k; c.Swell(Through(x, y, x - (8 + f.Wind * 5) * k, y + 1 * k + s * 0.5f, x - (17 + f.Wind * 10) * k, y + (9 - f.Wind * 9) * k + s), 4 * k, 5 * k, 1); Round(c, Tones(Shade(NineHues[i], 0.45f), Shade(NineHues[i], 0.75f), NineHues[i], Shade(NineHues[i], 1.25f), Shade(NineHues[i], 1.6f)), 3, 0.1f); } };
            b.Head = f =>
            {
                float k = f.HeadK, x = f.Head.X, y = f.Head.Y; if (f.Cub) foreach (int m in new[] { 0, 1 }) c.Oval(x - 3 * k + m * 4, y - 8 * k, 1.8f, 2.4f).Fill(m == 0 ? 0xC09A58 : 0xF0D898); else { Antlers(c, x - 2 * k, y - 5 * k, k * 1.25f, f.Wind); for (int i = 0; i < 9; i++) { float a = -2.6f + i * 0.27f, r = (22 + i % 3 * 6) * k, u = x - 3 * k + (float)Math.Cos(a) * r, v = y - 6 * k + (float)Math.Sin(a) * r + f.W(i * 0.11f); c.Oval(u, v, 1.9f, 1.9f).Fill(NineHues[i]); c.Dot(u, v - 1, 0xFFFFFFFF); } }
                c.Poly(x - 5 * k, y - 3 * k, x - 16 * k - f.Wind * 3, y - 7 * k, x - 7 * k, y + 3 * k); Round(c, Milk, 3, 0); c.Oval(x - 1 * k, y, 7 * k, 7 * k).Swell(Through(x, y, x + 8 * k, y + 4 * k, x + (f.Cub ? 11 : 15) * k, y + 7.6f * k), 12 * k, 8.6f * k, 6 * k); Round(c, Milk, 6, 0.03f, 1, 0.5f, 0.05f); c.Oval(x + (f.Cub ? 12 : 16.4f) * k, y + 7 * k, 1.8f * k, 1.6f * k).Fill(0x5A3A58); Gaze(c, x + 3 * k, y - 0.6f * k, 0xC060E0, f.Cub);
            };
            Quad(c, b, age, gait, t);
        }
        static int Shade(int rgb, float k) { int P(int s) => Math.Min(255, (int)(((rgb >> s) & 255) * Math.Min(k, 1) + (k > 1 ? (k - 1) * 150 : 0))); return P(16) << 16 | P(8) << 8 | P(0); }

        static readonly DragonLook Quetzal = new DragonLook { Hide = Tones(0x0A3A3A, 0x0E6A5A, 0x1A9A72, 0x40C884, 0x9CF0A4, 0xF0FFD8), Belly = Tones(0xA0281E, 0xD84A2C, 0xF87C40, 0xFFB468, 0xFFE8B0), Mane = Tones(0x0E4A7A, 0x1A7AB8, 0x2CB4D8, 0x6CE4E0, 0xE0FFF0), Halo = 0x60F0C0, Edge = 0x06302C, Eye = 0xFFD040, Cloud = 0xE8FFF4, Fire = new[] { 0xD84A2C, 0xFFB040, 0xFFF4B0 }, Wings = true, Plumed = true };

        // ---- more small ones ----

        /// <summary>It is not worried.</summary>
        static void Capybara(PixelCanvas c, int age, string gait, float t)
        {
            PetPose p = Sit9(age, gait, t, 3); float k = p.K * 1.08f, h = p.Hop, br = p.Run || p.Walk ? 0 : Wave(t, 0) * 0.6f; Sparkle(c, p, -17 * k, 0xFFD890);
            Paws(c, p, Capy, Capy, new[] { 9f, 6f, -8f, -11f }, -7, 5); c.Oval(-3 * k, -13 * k - h - br * 0.4f, 16 * k, (10 + br * 0.4f) * k).Oval(-8 * k, -12 * k - h, 11 * k, 10 * k); Round(c, Capy, 10, 0.26f, 1, 0.1f, 0.02f);
            float hx = 13 * k, hy = -20 * k - h - br; foreach (int m in new[] { 0, 1 }) { c.Oval(hx - (6 - m * 4) * k, hy - 7 * k, 2.6f * k, 2.4f * k); Round(c, m == 0 ? Dim(Capy, 0.2f) : Capy, 2, 0); } c.Blob(hx - 9 * k, hy - 5 * k, hx + 2 * k, hy - 7 * k, hx + 11 * k, hy - 5 * k, hx + 13 * k, hy + 4 * k, hx + 5 * k, hy + 8 * k, hx - 8 * k, hy + 7 * k); Round(c, Capy, 8, 0.12f, 1, 0.1f, 0.05f);
            c.Oval(hx + 10.6f * k, hy - 1 * k, 2.6f * k, 3.4f * k).Within().Fill(0x643E26); c.Dot(hx + 11 * k, hy - 2 * k, 0xFF2A1810); c.Stroke(1, 1, hx + 7 * k, hy + 4 * k, hx + 11 * k, hy + 3.6f * k).Fill(0x3E2418); bool shut = !p.Run && !p.Act; if (shut) c.Stroke(1.4f, 1.4f, hx + 1 * k, hy - 2 * k, hx + 5 * k, hy - 2 * k).Fill(0x2A1420); else Button(c, hx + 3 * k, hy - 2 * k, 0x7A4A2A, false); Blush(c, hx + 1 * k, hy + 2.6f * k);
            // An orange. Nobody knows who put it there.
            float oy = hy - 10 * k - (p.Run ? Math.Abs(p.Beat) * 2 : 0); c.Oval(hx + 1 * k, oy, 4.2f * k, 3.8f * k); Round(c, Tones(0xB4481A, 0xE47824, 0xF8A03C, 0xFFC870, 0xFFF0C0), 3, 0); c.Dot(hx + 1 * k, oy - 4 * k, 0xFF4A8A3A); c.Dot(hx + 2 * k, oy - 5 * k, 0xFF6AB44A); if (p.Act) for (int i = 0; i < 3; i++) { float a = (t + i / 3f) % 1; c.Dot(hx - 4 + i * 5 + Wave(a, 0), hy - 16 * k - a * 9, 0xFFE8F4FF); }
        }

        static void Owlet(PixelCanvas c, int age, string gait, float t)
        {
            PetPose p = Sit9(age, gait, t, 9); float k = p.K, h = p.Hop + (p.Run ? 7 : 0), br = Wave(t, 0) * 0.5f, tilt = gait == "stand" && t > 0.4f && t < 0.9f ? 3 : 0; Sparkle(c, p, -15 * k, 0xC0D8FF);
            foreach (int m in new[] { 0, 1 }) if (!p.Run) { float s = p.Walk ? Wave(t, m * 0.5f) * 3 : 0; foreach (float o in new[] { -2f, 0f, 2f }) c.Stroke(1.6f, 1, (-3 + m * 6) * k + s, -3 * k, (-3 + m * 6 + o) * k + s + 1, 0).Fill(0xF0B040); }
            c.Oval(0, -12 * k - h - br * 0.4f, 10 * k, 11 * k); Round(c, Owl9, 9, 0.2f, 0.3f, 1, 0.02f); c.Oval(2 * k, -10 * k - h, 6.6f * k, 8 * k).Within(); int ox = (int)c.OriginX, oy = (int)c.OriginY; Round(c, Cotton, 6, 0.1f, 1, 0, 0, (u, v, l, tone) => (u - ox + ((v - oy) / 3 & 1) * 2 + 60) % 5 == 0 && (v - oy + 60) % 3 == 0 ? 0xFFAA8664 : tone);
            float w = p.Run || p.Act ? 10 + p.Beat * 9 : 0; foreach (int m in new[] { 1, 0 }) { float s = m == 0 ? -1 : 1; if (m == 1 && w == 0) continue; c.Swell(Through(s * 8 * k, -16 * k - h, s * (10 + w * 0.6f) * k, (-11 - w * 0.4f) * k - h, s * (8 + w) * k, (-4 - w * 0.9f) * k - h), 6 * k, 7 * k, 2); Round(c, Dim(Owl9, 0.2f), 3, 0.2f, 0, 1); }
            float hx = 1 * k + tilt * 0.4f, hy = -26 * k - h - br; foreach (int m in new[] { 0, 1 }) { c.Poly(hx + (-10 + m * 12) * k, hy - 2 * k, hx + (-9.6f + m * 19) * k, hy - 13 * k + (m == 0 ? tilt : -tilt) * 0.6f, hx + (-1 + m * 11) * k, hy - 4 * k); Round(c, Owl9, 3, 0.1f); }
            c.Oval(hx, hy, 11 * k, 9 * k); Round(c, Owl9, 8, 0.14f, 1, 0.2f, 0.05f); foreach (int m in new[] { 0, 1 }) { float x = hx + (-3.6f + m * 8.4f) * k, y = hy + (m == 0 ? tilt : -tilt) * 0.4f; c.Oval(x, y, 4.8f * k, 5 * k).Within(); Round(c, Cotton, 4, 0); bool shut = gait == "stand" && t < 0.2f; if (shut) c.Stroke(1.4f, 1.4f, x - 2 * k, y, x + 2 * k, y).Fill(0x3A2420); else { c.Oval(x, y, 3.3f * k, 3.5f * k).Fill(0xFFC030); c.Oval(x + 0.4f, y, 2 * k, 2.3f * k).Fill(0x1A1018); c.Dot(x - 0.6f, y - 1, 0xFFFFFFFF); } }
            c.Poly(hx - 0.4f * k, hy + 2 * k, hx + 2.8f * k, hy + 2 * k, hx + 1.2f * k, hy + 6 * k).Fill(0xE89030);
        }

        static void Hedgehog(PixelCanvas c, int age, string gait, float t)
        {
            PetPose p = Sit9(age, gait, t, 2); float k = p.K, h = p.Hop, br = Wave(t, 0) * 0.5f; Sparkle(c, p, -10 * k, 0xFFE0A0);
            void Spikes(float cx, float cy, float r, float from, float to, float turn) { for (int row = 0; row < 3; row++) for (int i = 0; i < 15 - row * 2; i++) { float a = from + (to - from) * (i + (row & 1) * 0.5f) / (14f - row * 2) + turn, q = r * (1 - row * 0.24f); c.Swell(Through(cx + (float)Math.Cos(a) * q * 0.7f, cy - (float)Math.Sin(a) * q * 0.7f, cx + (float)Math.Cos(a) * (q + 4 * k), cy - (float)Math.Sin(a) * (q + 4 * k)), 4 * k, 1); } Round(c, Quill, 3, 0.4f, 0.4f, 1, 0.05f); }
            if (p.Act) { float s = t * 6.283f; Spikes(0, -11 * k, 11 * k, 0, 6.283f, s); c.Oval(0, -11 * k, 8 * k, 8 * k); Round(c, Quill, 7, 0.5f, 1, 1); c.Oval(3 * k, -9 * k, 3.4f * k, 3 * k).Fill(0xF4DEB8); c.Dot(4 * k, -9 * k, 0xFF1E1220); return; } // a ball, and a nose in it
            Paws(c, p, Owl9, Owl9, new[] { 7f, 4f, -5f, -8f }, -4, 3.4f); c.Oval(-2 * k, -9 * k - h, 12 * k, (8 + br * 0.4f) * k); Round(c, Dim(Quill, 0.2f), 7, 0.2f); Spikes(-3 * k, -8 * k - h, 12 * k, 0.5f, 3.35f, br * 0.04f);
            float hx = 9 * k, hy = -8 * k - h; c.Oval(hx - 2 * k, hy, 7 * k, 6.4f * k).Swell(Through(hx, hy, hx + 8 * k, hy + 1.6f * k), 9 * k, 4 * k); Round(c, Owl9, 5, 0.08f, 1, 0.1f, 0.08f); c.Oval(hx + 9 * k, hy + 1 * k, 1.9f, 1.7f).Fill(0x1E1220); c.Oval(hx - 4 * k, hy - 5 * k, 2.6f * k, 2.6f * k).Fill(0xD4A088); Button(c, hx + 2 * k, hy - 1.2f * k, 0x6A3A2A, gait == "stand" && t >= 0.74f); Blush(c, hx - 0.4f * k, hy + 2.6f * k);
            c.Oval(-6 * k, -21 * k - h, 3 * k, 2.8f * k); Round(c, Cinnabar, 2.4f, 0); c.Dot(-6 * k, -24 * k - h, 0xFF4A8A3A); // it was going to eat that
        }

        // ---- more plain ones ----

        static void Panda(PixelCanvas c, int age, string gait, float t)
        {
            bool sit = gait == "stand" || gait == "act"; float k = 1, br = Wave(t, 0) * 0.8f;
            void Head(float x, float y) { foreach (int m in new[] { 0, 1 }) { c.Oval(x + (-9 + m * 15) * k, y - 10 * k, 5 * k, 5 * k); Round(c, Soot, 4, 0.05f); } c.Oval(x, y, 14 * k, 12 * k).Oval(x + 7 * k, y + 4 * k, 7 * k, 6 * k); Round(c, Cotton, 10, 0.1f, 1, 0.1f, 0.03f); foreach (int m in new[] { 0, 1 }) { c.Oval(x + (0.4f + m * 9.6f) * k, y - 0.6f * k, 3.4f * k, 4 * k).Fill(0x2C1C24); c.Dot(x + (1.4f + m * 9) * k, y - 1.4f * k, 0xFFFFFFFF); } c.Oval(x + 8 * k, y + 3.6f * k, 2.4f, 1.7f).Fill(0x1E1220); Blush(c, x - 1 * k, y + 5 * k); }
            if (sit)
            {
                float bite = Wave(t, 0) * 2; c.Swell(Through(-6 * k, -5 * k, 8 * k, -4 * k), 14 * k, 11 * k); Round(c, Soot, 5, 0.1f); c.Oval(-4 * k, -18 * k - br * 0.3f, 17 * k, 18 * k); Round(c, Cotton, 13, 0.14f, 1, 0.2f); c.Swell(Through(-9 * k, -31 * k, 0, -29 * k, 9 * k, -29 * k), 13 * k, 12 * k, 9 * k).Within(); Round(c, Soot, 6, 0.1f); Head(2 * k, -42 * k - br * 0.4f);
                c.Stroke(3, 2, 7 * k, -14 * k, 17 * k, -38 * k + bite).Fill(0x7AB04A); foreach (float o in new[] { 0f, 5f, 10f }) c.Swell(Through(15 * k, -34 * k + o + bite, 23 * k, -38 * k + o + bite), 3, 1).Fill(0x9CD060); c.Swell(Through(-6 * k, -26 * k, 6 * k, -19 * k, 12 * k, -25 * k + bite), 9 * k, 8 * k, 7 * k); Round(c, Soot, 4, 0.1f, 1, 0, 0.05f); c.Oval(13 * k, -4.4f * k, 6 * k, 5 * k); Round(c, Soot, 4, 0); c.Oval(14 * k, -4 * k, 2.4f * k, 2 * k).Fill(0x8A6470); return;
            }
            var p = Sit9(1, gait, t, gait == "run" ? 5 : 2); Paws(c, p, Soot, Soot, new[] { 14f, 9f, -11f, -16f }, -13, 9); c.Oval(-2 * k, -20 * k - p.Hop, 21 * k, 14 * k); Round(c, Cotton, 12, 0.14f, 1, 0.2f); c.Swell(Through(11 * k, -31 * k - p.Hop, 12 * k, -12 * k - p.Hop), 11 * k, 12 * k).Within(); Round(c, Soot, 7, 0.1f); Head(19 * k, -28 * k - p.Hop);
        }

        /// <summary>A buffalo, and the egret that has decided it is a hill.</summary>
        static void Buffalo(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = Raven, Long = 27, LegF = 29, LegH = 30, ChestR = 18, WaistR = 17, HipR = 16.5f, NeckX = 21, NeckY = -4, NeckR = 11, LimbF = 11, LimbH = 14, FootR = 6, Hoofs = true, FootInk = 0x141018, Hair = 0.1f, Big = 0.86f };
            b.Marks = (f, x, y, l, tone) => !f.Limb && x > f.Chest.X + 3 * f.K && x < f.Chest.X + 8 * f.K && y > f.Chest.Y ? Ink.Mix(tone, 0xFFC4B4C4, 0.5f) : tone; b.Behind = f => { float k = f.K, x = f.Hip.X - 14 * k, y = f.Hip.Y - 5 * k, s = f.W(0) * 4 * k; c.Swell(Through(x + 4 * k, y, x - 4 * k, y + 10 * k, x - 5 * k + s, y + 25 * k), 4 * k, 2.4f * k, 4 * k); Round(c, Raven, 3, 0.1f); };
            b.Over = f => { float k = f.K, x = f.Hip.X + 14 * k, y = f.Hip.Y - 17 * k; if (f.Run) { x -= 22 * k; y -= 26 * k; FeatherWing(c, x, y - 7, 0.30f, 0.35f + f.W(0) * 0.8f, false, CraneW, CraneW, 80); } else foreach (float o in new[] { -1f, 2f }) c.Stroke(1, 1, x + o, y - 5, x + o, y + 1).Fill(0x2A2430); c.Swell(Through(x - 9, y - 6, x, y - 9, x + 5, y - 11), 2, 9, 6); Round(c, CraneW, 4, 0.06f); float d = f.Run ? 0 : Math.Max(0, f.W(0.1f)) * 2; c.Swell(Through(x + 4, y - 12, x + 8, y - 17, x + 5, y - 21, x + 8, y - 25 + d), 4, 2.6f, 2.6f, 4); Round(c, CraneW, 2, 0); c.Stroke(1.8f, 1, x + 10, y - 25 + d, x + 17, y - 23 + d).Fill(0xF0B040); c.Dot(x + 9, y - 26 + d, 0xFF1E1220); };
            b.Head = f =>
            {
                float k = f.HeadK, x = f.Head.X, y = f.Head.Y + (f.Gait == "stand" ? 5 * f.K : 0); foreach (int m in new[] { 0, 1 }) { float u = x - 5 * k + m * 5 * k; c.Swell(Through(u, y - 7 * k, u - 10 * k, y - 14 * k, u - 24 * k, y - 16 * k, u - 34 * k, y - 8 * k), 6 * k, 6 * k, 4.4f * k, 1.2f); Round(c, m == 0 ? Dim(Stone9, 0.3f) : Stone9, 3, 0, 1, 0, 0, (px, py, l, tone) => (px + py) % 5 == 0 ? Ink.Mix(tone, 0xFF3E3A40, 0.4f) : tone); }
                c.Poly(x - 6 * k, y - 2 * k, x - 17 * k, y + 1 * k, x - 7 * k, y + 5 * k); Round(c, Raven, 3, 0); c.Oval(x, y, 9 * k, 9.4f * k).Swell(Through(x, y, x + 10 * k, y + 6 * k, x + 17 * k, y + 11 * k), 16 * k, 13 * k, 11 * k); Round(c, Raven, 8, 0.06f, 1, 0.5f, 0.05f); c.Oval(x + 19 * k, y + 11 * k, 4 * k, 4.4f * k); Round(c, Dim(Raven, 0.3f), 3, 0); c.Dot(x + 20 * k, y + 10 * k, 0xFFB0A0B0); Gaze(c, x + 4 * k, y, 0xE0A050, false);
            };
            Quad(c, b, 1, gait, t);
        }

        // ---- the one that asks ----

        static readonly uint[] Sand9 = Tones(0x5A3420, 0x8E5A32, 0xC48A4C, 0xE8B870, 0xFCE0A0, 0xFFF8D8), Skin9 = Tones(0x7A3E30, 0xB06A48, 0xDC9A6C, 0xF4C294, 0xFFE4C0, 0xFFF4E0), Cloth9 = Tones(0x0E1E5A, 0x1A3A8E, 0x2C64C4, 0x4C98E4, 0x9CD4F8, 0xE8F8FF), Falcon = Tones(0x3E2028, 0x6E3A34, 0xA8603C, 0xDC9850, 0xF8CC80, 0xFFF0C0);
        static void Sphinx(PixelCanvas c, int age, string gait, float t)
        {
            bool act = gait == "act"; float br = Wave(t, 0) * 1.2f, lift = act ? 0.75f + Wave(t, 0) * 0.08f : 0.02f; Glow(c, 0, -40, 78, 0xFFE0A0, act ? 0.4f : 0.2f);
            var tail = Through(-34, -10, -52, -12, -62, -24, -54, -38 + br * 2, -62 + br * 2, -50); c.Swell(tail, 8, 6, 5); Round(c, Sand9, 3, 0.04f); c.Swell(Through(-56 + br, -44, -62 + br * 2, -52, -58 + br * 2, -62), 7, 10, 1); Round(c, Falcon, 4, 0.2f);
            FeatherWing(c, 4, -40 - br * 0.5f, 0.9f, lift, true, Falcon, Gilt, 76);
            c.Swell(Through(10, -8, 34, -6, 48, -6), 12, 10, 12); Round(c, Dim(Sand9, 0.25f), 5, 0.02f); c.Swell(Through(-24, -20, 0, -24 - br * 0.4f, 18, -32 - br * 0.6f), 34, 30, 30); Round(c, Sand9, 14, 0.03f, 1, 0, 0.02f);
            c.Oval(-22, -17, 18, 17); Round(c, Sand9, 12, 0.03f, 1, 0, 0.05f); c.Swell(Through(-20, -5, -2, -5), 11, 10); Round(c, Sand9, 5, 0.02f); c.Swell(Through(14, -26, 18, -8, 40, -6, 54, -6), 15, 13, 11, 13); Round(c, Sand9, 6, 0.02f, 1, 0, 0.05f); foreach (float x in new[] { 53f, 56f, 59f }) c.Stroke(1, 1, x - 2, -8, x, -3).Within().Fill(0x8E5A32);
            foreach (int o in new[] { 0, 1 }) { c.Swell(Through(38 + o * 5, -11, 38 + o * 5, -1), 2, 2).Within(); Round(c, Gilt, 2, 0, 1, 0, 0.1f); }
            // The striped cloth, the broad collar, and a face that has heard every wrong answer there is.
            float y = -62 - br; c.Blob(10, y - 8, 14, y - 18, 26, y - 21, 37, y - 15, 38, y - 4, 34, y + 14, 38, y + 28, 24, y + 32, 6, y + 30, 6, y + 10); Round(c, Cloth9, 9, 0, 1, 0, 0.02f, (u, v, l, tone) => (v + (u >> 2) + 900) % 6 < 2 ? Pick(Gilt, l) : tone);
            c.Blob(8, y + 23, 24, y + 17, 40, y + 22, 38, y + 38, 24, y + 45, 10, y + 39); Round(c, Gilt, 6, 0, 1, 0, 0, (u, v, l, tone) => (v + 900) % 6 < 2 ? Pick(u % 8 < 4 ? Cloth9 : Cinnabar, l) : tone);
            c.Swell(Through(26, y + 10, 26, y + 21), 11, 14); Round(c, Dim(Skin9, 0.14f), 4, 0); c.Blob(17, y - 9, 35, y - 9, 37, y + 2, 34, y + 11, 28, y + 15, 21, y + 11, 17, y + 2); Round(c, Skin9, 9, 0, 1, 0, 0.05f);
            c.Blob(15, y - 7, 16, y - 14, 27, y - 17, 38, y - 13, 38, y - 7, 27, y - 10); Round(c, Gilt, 4, 0); c.Swell(Through(31, y - 11, 34, y - 17, 32, y - 21), 4, 5, 2); Round(c, Cloth9, 2, 0, 1, 0, 0.1f); c.Dot(33, y - 19, 0xFFFF5040);
            foreach (float x in new[] { 24f, 33f }) { c.Stroke(1.6f, 1, x - 3.4f, y - 4, x + 2.6f, y - 4.4f).Fill(0x2A1830); if (gait == "stand" && t >= 0.74f) { c.Stroke(1.4f, 1.4f, x - 2.6f, y, x + 2.4f, y).Fill(0x2A1830); continue; } c.Oval(x, y, 2.8f, 2).Fill(0xFFFFFF); c.Oval(x + 0.6f, y, 1.5f, 1.8f).Fill(act ? 0xFFC030 : 0x2C64C4); c.Stroke(1.2f, 1, x - 5, y + 1, x - 2.4f, y - 1.6f, x + 2.6f, y - 1.4f).Fill(0x2A1830); }
            c.Stroke(1, 1, 30, y + 1, 31, y + 5, 29, y + 5.4f).Fill(0xB06A48); c.Stroke(1.6f, 1.2f, 26, y + 9, 29, y + 9.6f, 32, y + 8.4f).Fill(0xB03A48); // it is nearly a smile
            FeatherWing(c, -4, -36 - br * 0.5f, 1, lift, false, Falcon, Gilt, 84);
        }

        // ---- what passes high above, as the ground sees it ----

        const int Dark9 = 0x101428;
        static void ShadeOfWhale(PixelCanvas c, int age, string gait, float t)
        {
            float b = Wave(t, 0), y = -95; foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 7; i++) c.Swell(Through(18 - i * 7, y + s * 14, 12 - i * 13, y + s * (44 - i * 2 + b * 3), -8 - i * 14 - b * 4, y + s * (84 - i * 8 + b * 6)), 18, 13, 2);
            c.Swell(Through(104, y, 60, y, 0, y, -60, y + b * 4, -108, y - b * 5), 26, 62, 66, 30, 9); foreach (int s in new[] { -1, 1 }) c.Swell(Through(-104, y - b * 5, -122, y + s * 14 - b * 7, -140, y + s * 26 - b * 8), 9, 14, 2); c.Fill(Dark9);
        }
        static void ShadeOfDragon(PixelCanvas c, int age, string gait, float t)
        {
            float y = -95; float P(float x) => y + 24 * (float)Math.Sin(x * 0.035f - t * 6.2832f) * Math.Min(1, (128 - x) / 90); var p = new List<Vec2>(); for (int i = 0; i <= 30; i++) { float x = -140 + i * 8.2f; p.Add(new Vec2(x, P(x))); } c.Swell(p, 3, 13, 19, 23, 21, 17);
            foreach (float x in new[] { -46f, 48f }) foreach (int s in new[] { -1, 1 }) { c.Swell(Through(x, P(x), x + 8, P(x) + s * 20, x + 20, P(x) + s * 27), 9, 7, 3); foreach (int f in new[] { -1, 0, 1 }) c.Swell(Through(x + 19, P(x) + s * 27, x + 28, P(x) + s * 27 + f * 5), 4, 1); }
            float h = P(106); c.Oval(108, h, 14, 11).Swell(Through(108, h, 127, h), 16, 10); foreach (int s in new[] { -1, 1 }) { c.Swell(Through(104, h + s * 6, 88, h + s * 18, 74, h + s * 20), 5, 4, 1).Swell(Through(100, h + s * 6, 86, h + s * 8, 78, h + s * 13), 12, 9, 1).Swell(Through(124, h + s * 4, 116, h + s * 20, 100, h + s * 30), 2, 2, 1); } c.Swell(Through(-132, P(-132), -140, P(-140) - 9), 8, 1).Swell(Through(-132, P(-132), -142, P(-140) + 9), 8, 1).Fill(Dark9);
        }
        static void ShadeOfPhoenix(PixelCanvas c, int age, string gait, float t)
        {
            float y = -95, b = Wave(t, 0); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 9; i++) c.Swell(Through(44 - i * 3, y + s * 6, 46 - i * 9, y + s * (40 - i + b * 4), 26 - i * 12 - b * 5, y + s * (92 - i * 8 + b * 6)), 9, 9, 2);
            for (int i = 0; i < 5; i++) { float w = Wave(t, i * 0.17f) * 5, o = (i - 2) * 7; c.Swell(Through(10, y + o * 0.3f, -50, y + o + w * 0.5f, -132 + Math.Abs(i - 2) * 14, y + o * 2.4f + w), 7, 6, 3); c.Oval(-128 + Math.Abs(i - 2) * 14, y + o * 2.4f + w, 7, 5); }
            c.Swell(Through(88, y, 70, y, 40, y, 6, y), 11, 8, 23, 14); c.Swell(Through(90, y, 102, y), 9, 1); foreach (int s in new[] { -1, 0, 1 }) c.Swell(Through(86, y, 74, y + s * 9), 4, 1); c.Fill(Dark9);
        }

        /// <summary>Those that belong to no list: one that sits on an island, and shadows. The shadows point to the right.</summary>
        public static Dictionary<string, Action<PixelCanvas, int, string, float>> Apart() => new Dictionary<string, Action<PixelCanvas, int, string, float>> { ["sphinx"] = Sphinx, ["shade_whale"] = ShadeOfWhale, ["shade_dragon"] = ShadeOfDragon, ["shade_phoenix"] = ShadeOfPhoenix };
    }
}
