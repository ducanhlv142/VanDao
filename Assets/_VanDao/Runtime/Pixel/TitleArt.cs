using System;
using VanDao.Core;

namespace VanDao
{
    /// <summary>
    /// The picture behind the title: a night river between mountains, a covered boat with a lantern, and whoever the player last was standing in its bow.
    /// Painted in layers, so that the near ones can drift against the far ones. Same seedless numbers, same pixels.
    /// </summary>
    public static class TitleArt
    {
        /// <summary>One dot here is as large as one in the game at the usual zoom: 450 of them are the height of a window. Wider windows see more of the sides.</summary>
        public const int W = 1160, H = 450, Shore = 292, BoatW = 400, BoatH = 236, BoatX = 540, BoatY = 164;
        const int MoonX = 742, MoonY = 104, MoonR = 45;

        // ---- small change ----

        static float Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xFFFFFF) / (float)0x1000000; } }
        static float Noise(float x, float y, int s)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(ix, iy, s) + (Hash(ix + 1, iy, s) - Hash(ix, iy, s)) * fx, b = Hash(ix, iy + 1, s) + (Hash(ix + 1, iy + 1, s) - Hash(ix, iy + 1, s)) * fx;
            return a + (b - a) * fy;
        }
        static float Many(float x, float y, int s) => (Noise(x, y, s) * 4 + Noise(x * 2, y * 2, s + 1) * 2 + Noise(x * 4, y * 4, s + 2)) / 7;
        static readonly float[] Weave = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        static float Grain(int x, int y) => (Weave[(y & 3) * 4 + (x & 3)] + 0.5f) / 16;
        static float Clamp(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>A few inks in a row, and dots of the next one mixed in where they meet.</summary>
        static uint Step(uint[] inks, float t, int x, int y)
        {
            float at = Clamp(t) * (inks.Length - 1);
            int i = Math.Min(inks.Length - 2, (int)at);
            return inks[at - i > Grain(x, y) ? i + 1 : i];
        }

        static readonly uint[] Night = { 0xFF0B0E22, 0xFF10152F, 0xFF161E3F, 0xFF1D2A50, 0xFF273A62, 0xFF365073, 0xFF4C6A82, 0xFF6C868E, 0xFF97A396, 0xFFC4B690 };
        static readonly uint[] River = { 0xFF8E9A92, 0xFF587384, 0xFF385371, 0xFF27395F, 0xFF1B284C, 0xFF131C3B, 0xFF0D132C, 0xFF090D20 };

        // ---- far away ----

        public static uint[] Sky()
        {
            var px = new uint[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x - MoonX, dy = y - MoonY, far = (float)Math.Sqrt(dx * dx + dy * dy);
                    float t = y / (float)Shore * 0.92f + 0.30f * (float)Math.Exp(-far / 95) + 0.06f * (Many(x / 150f, y / 34f, 5) - 0.5f);
                    uint c = Step(Night, t * t * 0.55f + t * 0.45f, x, y);
                    float star = Hash(x, y, 77);
                    if (y < 210 && far > MoonR + 26 && star > 0.99935f - 0.0006f * (1 - y / 210f)) c = star > 0.99985f ? 0xFFFFF4D6 : Hash(x, y, 78) > 0.5f ? 0xFFB9C8D8 : 0xFF7F93B4;
                    if (far < MoonR)
                    {
                        float spot = Many(x / 17f + 9, y / 15f, 31), light = 1 - Clamp((dx * 0.6f + dy * 0.8f) / MoonR * 0.5f + 0.35f) * 0.45f - (spot > 0.56f ? 0.2f : 0);
                        c = Step(MoonInk, light, x, y);
                    }
                    px[y * W + x] = c;
                }
            // Long thin clouds, lit from the side of the moon.
            for (int y = 40; y < 260; y++)
                for (int x = 0; x < W; x++)
                {
                    float body = Many(x / 210f + 3, y / 13f, 60) - 0.60f - 0.10f * Math.Abs(y - 150) / 110f;
                    if (body < Grain(x, y) * 0.05f) continue;
                    float dx = x - MoonX, near = (float)Math.Exp(-(dx * dx + (y - MoonY) * (y - MoonY)) / 42000);
                    bool edge = Many(x / 210f + 3, (y - 3) / 13f, 60) - 0.60f - 0.10f * Math.Abs(y - 153) / 110f < 0.012f;
                    px[y * W + x] = Ink.Mix(px[y * W + x], edge ? 0xFFF3E2B4 : 0xFF6F86A0, edge ? 0.25f + 0.6f * near : 0.30f + 0.18f * near);
                }
            return px;
        }
        static readonly uint[] MoonInk = { 0xFFB59E74, 0xFFD3BF8E, 0xFFEBDCAA, 0xFFFAF0C8, 0xFFFFFBE6 };

        /// <summary>Three ridges and the rocks that hang in the air over them. Clear where there is sky.</summary>
        public static uint[] Mountains(bool near)
        {
            var c = new PixelCanvas(W, H);
            if (!near)
            {
                Island(c, 330, 120, 74, 21, 3); Island(c, 452, 172, 34, 11, 8); Island(c, 985, 146, 56, 16, 12);
                Ridge(c, 214, 92, 118, 41, 0xFF2C4467, 0xFF486584, 0xFF6F8C98, 0.55f);
                Ridge(c, 246, 70, 74, 17, 0xFF22365A, 0xFF385274, 0xFF587689, 0.62f);
                return c.Px;
            }
            Ridge(c, 270, 88, 96, 90, 0xFF15203F, 0xFF21304F, 0xFF385069, 0.7f);
            Temple(c, 868, 222);
            return c.Px;
        }

        static float Rise(float x, float wide, int s) { float v = 0, k = 1; for (int o = 0; o < 4; o++) { float n = Noise(x / wide * (1 << o), o * 7, s + o); v += (1 - Math.Abs(2 * n - 1)) * k; k *= 0.5f; } return v / 1.875f; }

        static void Ridge(PixelCanvas c, float foot, float tall, float wide, int s, uint dark, uint body, uint lit, float haze)
        {
            for (int x = 0; x < W; x++)
            {
                float away = Math.Abs(x - MoonX) / 420f; // the valley opens under the moon
                float up = tall * (0.35f + 0.75f * Math.Min(1.25f, away)), top = foot - Rise(x, wide, s) * up;
                float slope = Rise(x + 3, wide, s) - Rise(x - 3, wide, s);
                bool faces = slope > 0 == x < MoonX;
                for (int y = (int)top; y <= Shore; y++)
                {
                    float down = (y - top) / Math.Max(1, Shore - top), rib = Many(x / 9f + y / 21f, y / 26f, s + 9);
                    uint ink = down < 0.03f && faces ? lit : faces && rib > 0.47f + down * 0.35f ? lit : rib > 0.40f ? body : dark;
                    if (down > 1 - haze) { float m = (down - 1 + haze) / haze; if (m * 0.92f > Grain(x, y)) ink = Ink.Mix(ink, 0xFF6C868E, 0.30f + 0.35f * m); }
                    c.Px[y * W + x] = ink;
                }
            }
        }

        static void Island(PixelCanvas c, int cx, int cy, int half, int deep, int s)
        {
            for (int x = cx - half; x <= cx + half; x++)
            {
                float t = 1 - Math.Abs(x - cx) / (float)half, top = cy - 3 - deep * 0.9f * (float)Math.Pow(t, 0.8) * (0.4f + 0.9f * Noise(x / 11f, 1, s)), low = cy + deep * 2.6f * (float)Math.Pow(t, 1.5) * (0.35f + Noise(x / 7f, 2, s));
                for (int y = (int)top; y <= low; y++)
                    if (y >= 0) c.Px[y * W + x] = y < top + 2 ? 0xFF8AA39A : y < cy ? 0xFF4A6A7C : Noise(x / 4f, y / 9f, s + 4) > 0.55f ? 0xFF46607C : 0xFF344C6E;
            }
            for (int i = 0; i < 3; i++) { int x = cx - half / 2 + i * half / 3; for (int y = cy + deep; y < cy + deep * 3 + i * 6; y++) if (c.At(x, y) == 0 && Grain(x, y) > (y - cy) / (deep * 4f)) c.Put(x, y, 0xFF8FA9B4); } // water that falls and never lands
        }

        static void Temple(PixelCanvas c, float x, float y)
        {
            for (int i = 0; i < 3; i++)
            {
                float w = 40 - i * 9, top = y - i * 15;
                c.Box(x - w / 2 + 5, top - 9, w - 10, 11).Fill(0xFF141B36);
                c.Poly(x - w / 2 - 5, top - 7, x - w / 2 + 3, top - 11, x - w / 5, top - 16, x + w / 5, top - 16, x + w / 2 - 3, top - 11, x + w / 2 + 5, top - 7).Fill(0xFF26365A);
                for (int k = -1; k <= 1; k++) if (i < 2 || k == 0) c.Box(x + k * w / 4 - 1, top - 5, 3, 5).Fill(k == 0 ? 0xFFFFD98A : 0xFFE8A85A);
            }
            c.Box(x - 0.5f, y - 54, 1, 9).Fill(0xFF26365A);
        }

        /// <summary>Mist that lies on the water. Its two ends meet, so it can drift for ever.</summary>
        public static uint[] Mist()
        {
            var px = new uint[W * H];
            for (int y = Shore - 74; y < Shore + 34; y++)
                for (int x = 0; x < W; x++)
                {
                    float a = x / (float)W * 6.2831853f, body = Many(3 + (float)Math.Cos(a) * 2.6f, 3 + (float)Math.Sin(a) * 2.6f + y / 19f, 71), low = 1 - Math.Abs(y - Shore + 12) / 60f;
                    float v = Math.Max(0, low) * body * 1.5f - 0.32f;
                    if (v > Grain(x, y) * 0.4f) px[y * W + x] = Ink.Alpha(0xFF9FB3AE, v > 0.36f ? 0.44f : 0.24f);
                }
            return px;
        }

        // ---- the river, painted again and again ----

        static readonly float[] waveA = new float[W], waveB = new float[W];
        /// <summary>One row of the noise, only its corners worked out: the whole river is painted many times a second.</summary>
        static void Across(float[] row, float scale, float shift, float y, int s)
        {
            int iy = (int)Math.Floor(y), was = int.MinValue;
            float fy = y - iy, a = 0, b = 0;
            fy = fy * fy * (3 - 2 * fy);
            for (int x = 0; x < W; x++)
            {
                float at = x / scale + shift;
                int ix = (int)Math.Floor(at);
                if (ix != was) { was = ix; a = Hash(ix, iy, s) + (Hash(ix, iy + 1, s) - Hash(ix, iy, s)) * fy; b = Hash(ix + 1, iy, s) + (Hash(ix + 1, iy + 1, s) - Hash(ix + 1, iy, s)) * fy; }
                float f = at - ix;
                row[x] = a + (b - a) * f * f * (3 - 2 * f);
            }
        }

        /// <summary>The water below the far shore, into a whole picture. The moon and the lantern lie broken on it.</summary>
        static void Water(uint[] px, float time, int moonAt, int lampAt)
        {
            for (int row = 0; row < H - Shore; row++)
            {
                float t = row / (float)(H - Shore), long1 = 30 + 46 * t, thin = 1.5f + 2.3f * t, deep = 0.05f + 0.95f * (float)Math.Pow(t, 0.62);
                float sway = (float)Math.Sin(row * 0.55f / (0.3f + t) - time * 1.5f) * (2 + 15 * t), half = 14 + 46 * t, small = 9 + 22 * t;
                Across(waveA, long1, time * 0.10f, row / thin - time * 0.35f, 91);
                Across(waveB, long1 * 0.4f, -time * 0.16f, row / (thin * 0.6f), 92);
                int line = (row + Shore) * W;
                for (int x = 0; x < W; x++)
                {
                    float wave = waveA[x] * 0.6f + waveB[x] * 0.4f;
                    uint c = Step(River, deep + (wave - 0.5f) * 0.24f, x, row);
                    if (wave > 0.72f) c = Ink.Mix(c, 0xFF9DB2AE, 0.34f - 0.20f * t);
                    float moon = Math.Abs(x - moonAt + sway) / half;
                    if (moon < 1 && wave + (1 - moon) * 0.42f > 0.70f + 0.07f * t) c = moon < 0.55f && wave > 0.45f ? 0xFFF7EDC4 : 0xFFC9B98C;
                    float lamp = Math.Abs(x - lampAt - sway * 0.6f) / small;
                    if (row > 66 && lamp < 1 && wave + (1 - lamp) * 0.45f > 0.76f + 0.04f * t) c = lamp < 0.5f ? 0xFFFFC46A : 0xFFB56A3A;
                    px[line + x] = c;
                }
            }
        }

        // ---- the boat ----

        /// <summary>The boat from its side, bow to the right. The person is painted into it by Aboard.</summary>
        public static PixelCanvas Boat()
        {
            var c = new PixelCanvas(BoatW, BoatH);
            Ramp hull = Ramp.Of(0x4A3340), rim = Ramp.Of(0x7A5344), mat = Ramp.Of(0x6B5A48), pole = Ramp.Of(0x8A6B4A), dark = Ramp.Of(0x2C2234);
            // The far side, then the roof of mats, then the near side over both.
            c.Poly(26, 170, 366, 168, 392, 148, 376, 178, 40, 180).Shade(dark, 0.4f);
            c.Blob(66, 178, 64, 128, 84, 108, 130, 100, 176, 104, 200, 122, 206, 178).Shade(mat, 0.7f, true, 0.2f, 0.66f);
            for (int i = 0; i < 9; i++) c.Stroke(1, 1, 76 + i * 15, 176, 74 + i * 15.4f, 132, 84 + i * 14.2f, 112 - (float)Math.Sin(i / 8.0 * Math.PI) * 9).Within().Fill(0xFF43372F);
            for (int i = 0; i < 4; i++) c.Stroke(1, 1, 64, 122 + i * 13, 206, 122 + i * 13).Within().Fill(0xFF54473A);
            c.Blob(186, 180, 182, 130, 194, 118, 206, 130, 208, 180).Fill(0xFF1A1428); // the dark inside
            c.Blob(191, 178, 189, 150, 197, 142, 203, 152, 204, 178).Fill(0xFF7A4A33); // and a little fire in there
            c.Blob(194, 178, 194, 160, 199, 155, 202, 164, 202, 178).Fill(0xFFD98A4A);
            c.Blob(6, 146, 20, 160, 60, 172, 200, 176, 320, 172, 366, 160, 394, 138, 390, 156, 366, 186, 320, 204, 90, 206, 40, 194, 14, 168).Shade(hull, 0.9f, true, 0.2f, 0.55f);
            c.Stroke(4, 4, 8, 150, 26, 163, 70, 173, 200, 177, 320, 173, 364, 161, 392, 140).Shade(rim, 0.3f);
            for (int i = 0; i < 3; i++) c.Stroke(1, 1, 34 + i * 8, 181 + i * 7, 200, 186 + i * 7, 350 - i * 14, 180 + i * 7).Within().Fill(0xFF33233A);
            // An oar laid in its lock at the stern, and the pole with the lantern in the bow.
            c.Stroke(3, 3, 74, 130, 44, 168, 2, 224).Shade(pole, 0.2f);
            c.Stroke(3, 3, 352, 166, 350, 78).Shade(pole, 0.2f);
            c.Stroke(2, 2, 350, 79, 336, 74, 333, 82).Shade(pole, 0.2f);
            c.Box(332.5f, 82, 1, 6).Fill(0xFF2C2234);
            Lantern(c, 333, 100);
            return c;
        }

        static void Lantern(PixelCanvas c, float x, float y)
        {
            c.Blob(x - 9, y + 10, x - 11, y, x - 9, y - 10, x + 9, y - 10, x + 11, y, x + 9, y + 10).Shade(new Ramp(0xFF7A2E24, 0xFFC8642E, 0xFFF2A24A, 0xFFFFD27A, 0xFFFFF2C4), 0.4f, true, 0.42f, 0.75f, true);
            c.Box(x - 1, y - 9, 1, 18).Within().Fill(0xFFD07A38);
            c.Box(x - 6, y - 12, 12, 3).Fill(0xFF4A2A2A); c.Box(x - 5, y + 9, 10, 3).Fill(0xFF4A2A2A);
            c.Box(x - 0.5f, y + 12, 1, 6).Fill(0xFFB8443A);
        }

        public const float FeetX = 276, FeetY = 176;
        static FigurePainter painter;
        static Puppet puppet;

        /// <summary>Boat and person together. Rows from the top. The night takes the colour out of the side the lantern does not reach.</summary>
        public static void Aboard(PixelCanvas boat, uint[] px, in Look look, float time)
        {
            if (painter == null) { painter = new FigurePainter(1); puppet = new Puppet(); }
            var p = new Pose { Facing = Facing.Right, Time = time, HasBlade = false };
            puppet.Solve(p, look, 0);
            painter.Paint(puppet, look, p, time % 5.3f < 0.12f);
            PixelCanvas who = painter.Canvas;
            Array.Clear(px, 0, px.Length);
            int ox = (int)(FeetX - who.OriginX), oy = (int)(FeetY - who.OriginY);
            for (int y = 0; y < BoatH; y++)
                for (int x = 0; x < BoatW; x++)
                {
                    uint b = boat.Px[y * BoatW + x], f = who.At(x - ox, y - oy);
                    bool hull = y > RimAt(x); // whoever stands in a boat is hidden up to the ankles
                    uint c = f >> 24 != 0 && !hull ? f : b;
                    if (c >> 24 == 0) continue;
                    float dx = x - 333, dy = y - 100, glow = (float)Math.Exp(-(dx * dx + dy * dy) / 7600) * (0.94f + 0.06f * (float)Math.Sin(time * 5.1f + Math.Sin(time * 2.3f)));
                    bool lamp = Math.Abs(dx) < 13 && Math.Abs(dy) < 20;
                    if (!lamp) c = Ink.Times(c, new Tone(0.42f + 0.80f * glow, 0.48f + 0.52f * glow, 0.72f + 0.10f * glow));
                    px[y * BoatW + x] = c;
                }
            // Light in the air round the lantern.
            for (int y = 40; y < 162; y++)
                for (int x = 272; x < BoatW; x++)
                {
                    if (px[y * BoatW + x] >> 24 != 0) continue;
                    float dx = x - 333, dy = y - 100, g = 1 - (float)Math.Sqrt(dx * dx + dy * dy) / 60;
                    if (g > Grain(x, y) * 0.8f) px[y * BoatW + x] = Ink.Alpha(0xFFFFB45A, g > 0.6f ? 0.30f : 0.16f);
                }
        }

        static float RimAt(int x) => x < 200 ? 175 : x < 320 ? 175 - (x - 200) / 120f * 4 : 171 - (x - 320) / 74f * 33;

        /// <summary>Reeds at the edge of the picture, close enough to be black.</summary>
        public static uint[] Reeds()
        {
            var c = new PixelCanvas(W, H);
            for (int i = 0; i < 260; i++)
            {
                float side = Hash(i, 0, 5), x = i % 2 == 0 ? side * side * 330 - 20 : W + 20 - side * side * 330, tall = (150 - 105 * side) * (0.6f + 0.6f * Hash(i, 1, 5)), lean = (Hash(i, 2, 5) - 0.42f) * 40, y = H + 6;
                uint ink = Hash(i, 3, 5) > 0.72f ? 0xFF172240 : Hash(i, 3, 5) > 0.4f ? 0xFF10182F : 0xFF0A0F20;
                c.Stroke(3.6f, 1.4f, x, y, x + lean * 0.3f, y - tall * 0.6f, x + lean, y - tall).Fill(ink);
                if (Hash(i, 4, 5) > 0.55f) c.Stroke(4, 1.5f, x + lean, y - tall, x + lean * 1.3f, y - tall - 15).Fill(Ink.Mix(ink, 0xFF6F86A0, 0.25f));
                else c.Stroke(3, 1, x + lean * 0.3f, y - tall * 0.6f, x + lean * 0.3f + (lean > 0 ? 22 : -22), y - tall * 0.72f, x + lean * 0.3f + (lean > 0 ? 34 : -34), y - tall * 0.6f).Fill(ink);
            }
            return c.Px;
        }

        // ---- all of it ----

        /// <summary>The layers, painted once, and the picture they make together at a moment.</summary>
        public sealed class Scene
        {
            readonly uint[] sky = Sky(), far = Mountains(false), near = Mountains(true), mist = Mist(), reeds = Reeds(), aboard = new uint[BoatW * BoatH];
            readonly PixelCanvas boat = Boat();
            public readonly uint[] Px = new uint[W * H];

            /// <summary>lean goes from -1 to 1 with the pointer: what is near moves more, always by whole dots.</summary>
            public void Paint(in Look look, float time, float lean)
            {
                Array.Copy(sky, Px, sky.Length);
                Lay(far, W, H, (int)Math.Round(-lean * 2), 0, 60, Shore + 1, false);
                Lay(near, W, H, (int)Math.Round(-lean * 5), 0, 130, Shore + 1, false);
                int over = (int)Math.Round(-lean * 9), bob = (int)Math.Round(Math.Sin(time * 0.9f) * 1.6f);
                Water(Px, time, MoonX, BoatX + 334 + over);
                Lay(mist, W, H, (int)(time * 3.2f) % W, 0, Shore - 74, Shore + 34, true);
                Aboard(boat, aboard, look, time);
                Lay(aboard, BoatW, BoatH, BoatX + over, BoatY + bob, 0, BoatH, false);
                Lay(reeds, W, H, (int)Math.Round(-lean * 18 + Math.Sin(time * 0.6f) * 1.2f), 0, 270, H, false);
            }

            void Lay(uint[] px, int w, int h, int x0, int y0, int from, int to, bool round)
            {
                for (int y = from; y < to; y++)
                {
                    int Y = y + y0;
                    if (Y < 0 || Y >= H) continue;
                    for (int x = 0; x < w; x++)
                    {
                        uint c = px[y * w + x];
                        if (c >> 24 == 0) continue;
                        int X = x + x0;
                        if (X >= W) { if (!round) break; X -= W; }
                        if (X < 0) continue;
                        Px[Y * W + X] = c >> 24 == 255 ? c : Ink.Mix(Px[Y * W + X], c | 0xFF000000u, (c >> 24) / 255f);
                    }
                    // A ridge that moved aside must not leave a gap at the edge.
                    if (round || w != W) continue;
                    for (int X = 0; X < x0; X++) if (px[y * w] >> 24 == 255) Px[Y * W + X] = px[y * w];
                    for (int X = W + x0; X < W; X++) if (px[y * w + w - 1] >> 24 == 255) Px[Y * W + X] = px[y * w + w - 1];
                }
            }
        }
    }
}
