using System;
using VanDao.Core;

// No UnityEngine here, see Puppet.cs.
namespace VanDao
{
    /// <summary>Paints one floating island: the ground on top exactly as far as the rules let somebody stand, and the broken rock that hangs under its near side.</summary>
    public static class IslePainter
    {
        public const int Ppu = 42;
        const int Table = 256, Angles = 1024;
        static float[] hills;

        static readonly uint[] Grass = { 0xFF4E8468, 0xFF5E9872, 0xFF72AC7C, 0xFF8CC08A, 0xFFAAD49C }, Pale = { 0xFF7E9C7C, 0xFF94AE86, 0xFFACC296, 0xFFC4D4A8, 0xFFDCE4C0 }, Dry = { 0xFF8A8468, 0xFF9E9874, 0xFFB2AC84, 0xFFC6C098, 0xFFD8D4B2 },
            Flag = { 0xFF7C88A0, 0xFF929EB2, 0xFFA6B2C2, 0xFFBCC8D2, 0xFFD6DEE2 }, Earth = { 0xFF8E745E, 0xFFA2866A, 0xFFB69878, 0xFFC8AC8A, 0xFFD8C0A0 }, Bare = { 0xFF6C708C, 0xFF7E839C, 0xFF9296AC, 0xFFA8ACBE, 0xFFC2C6D2 },
            Cliff = { 0xFF4A4668, 0xFF5C587C, 0xFF706C8E, 0xFF8682A2, 0xFFA09CB6 }, Water = { 0xFF5E94B4, 0xFF76ACC4, 0xFF94C4D2, 0xFFBCDEE2, 0xFFEEF8F6 };
        const uint Line = 0xFF2E2C4A, Haze = 0xFFC4D2E8;

        /// <summary>Rolling numbers from 0 to 1 that meet themselves at every side.</summary>
        static float Hill(float x, float y)
        {
            if (hills == null)
            {
                var t = new float[Table * Table];
                float weight = 0;
                for (int cells = 8, o = 0; cells <= 128; cells *= 2, o++)
                {
                    float w = o == 0 ? 0.5f : o == 1 ? 0.28f : 0.5f / (1 << o); weight += w;
                    float At(int a, int b) { a &= cells - 1; b &= cells - 1; uint h = (uint)(a * 374761393 + b * 668265263 + o * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 65535) / 65535f; }
                    for (int py = 0; py < Table; py++)
                        for (int px = 0; px < Table; px++)
                        {
                            float fx = px * cells / (float)Table, fy = py * cells / (float)Table; int ix = (int)fx, iy = (int)fy; float u = fx - ix, v = fy - iy; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
                            t[py * Table + px] += w * ((At(ix, iy) * (1 - u) + At(ix + 1, iy) * u) * (1 - v) + (At(ix, iy + 1) * (1 - u) + At(ix + 1, iy + 1) * u) * v);
                        }
                }
                for (int i = 0; i < t.Length; i++) t[i] = Math.Max(0, Math.Min(1, (t[i] / weight - 0.5f) * 1.7f + 0.5f));
                hills = t;
            }
            return hills[((int)y & Table - 1) * Table + ((int)x & Table - 1)];
        }

        /// <summary>One of the steps; where two of them meet the pixels alternate.</summary>
        static uint Step(uint[] steps, float t, int x, int y)
        {
            float at = Math.Max(0, Math.Min(0.9999f, t)) * steps.Length - 0.5f + ((x + y & 1) == 0 ? 0.18f : -0.18f);
            return steps[Math.Max(0, Math.Min(steps.Length - 1, (int)Math.Round(at)))];
        }

        /// <summary>What may be mirrored.</summary>
        public static bool Turns(string prop) => prop == "sky_pine" || prop == "sky_rock" || prop == "sky_stone" || prop == "sky_bush";

        /// <summary>corner is where the lower left corner of the picture lies in the land.</summary>
        public static PixelCanvas Paint(Isle isle, int number, out Vec2 corner)
        {
            var reach = new float[Angles + 1];
            float least = 1e9f, most = 0;
            for (int i = 0; i <= Angles; i++) { double a = i * 2 * Math.PI / Angles - Math.PI; reach[i] = isle.Reach(new Vec2((float)Math.Cos(a), (float)Math.Sin(a))) * Ppu; least = Math.Min(least, reach[i]); most = Math.Max(most, reach[i]); }
            int half = (int)Math.Ceiling(most) + 3, deep = (int)(isle.Radius * Ppu * 0.62f), W = half * 2, H = half * 2 + deep;
            // Whole pixels, or the picture would sit between two of them.
            int left = (int)Math.Round(isle.At.X * Ppu) - half, low = (int)Math.Round(isle.At.Y * Ppu) - half - deep;
            corner = new Vec2(left / (float)Ppu, low / (float)Ppu);
            var c = new PixelCanvas(W, H);
            int seed = number * 97 + 13;
            string on = isle.Landmark;
            uint[] turf = on == SkyDef.Root ? Bare : on == SkyDef.Cranes ? Pale : on != null ? Grass : number % 3 == 0 ? Dry : number % 3 == 1 ? Grass : Pale;
            var last = new int[W]; // the lowest row of ground in each column

            for (int y = 0; y < half * 2; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x + 0.5f - half, dy = half - y - 0.5f, far = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (far > most) continue;
                    float edge = far - (far < least - 12 ? least : reach[(int)((Math.Atan2(dy, dx) + Math.PI) / (2 * Math.PI) * Angles)]);
                    if (edge > 0) continue;
                    last[x] = y;
                    float roll = Hill(x * 0.7f + seed, y * 0.9f + seed * 3), fine = Hill(x * 3.1f + seed, y * 4.3f);
                    float light = roll * 0.75f + (fine - 0.5f) * 0.3f + 0.12f + dy / half * 0.08f; // the far side catches the sky
                    uint ink = Step(turf, light, x, y);
                    if (turf != Bare)
                    {
                        // Single blades, a light one over a dark one.
                        uint spot = (uint)(x * 73856093 ^ y * 19349663 ^ seed * 83492791); spot = (spot ^ spot >> 13) * 1274126177; spot ^= spot >> 16;
                        if (spot % 61 == 0) ink = turf[4]; else if (spot % 61 == 1) ink = turf[0]; else if (spot % 1171 == 7) ink = number % 2 == 0 ? 0xFFF4F0FA : 0xFFF6D66A;
                    }
                    uint made = Floor(on, dx, dy, x, y, light, seed);
                    if (made != 0) ink = made;
                    // The turf thins out towards the edge and shows what it lies on.
                    if (edge > -14 && Hill(x * 2.3f, y * 2.3f + seed) * 18 < edge + 15) ink = Step(turf == Bare ? Bare : Earth, 0.3f + fine * 0.5f, x, y);
                    if (edge > -2.2f) ink = dy > 0 ? Line : turf[4];
                    c.Px[y * W + x] = ink;
                }

            // What hangs below: layers of rock, lighter where they step out, gone in the haze at the end.
            bool falls = on == SkyDef.Pool;
            for (int x = 0; x < W; x++)
            {
                if (last[x] == 0) continue;
                float side = (x + 0.5f - half) / (half - 3f), round = (float)Math.Sqrt(Math.Max(0, 1 - side * side));
                float jag = Hill(x * 1.7f + seed * 5, 40) * 0.55f + Hill(x * 0.45f + seed, 90) * 0.6f;
                int down = (int)(deep * round * (0.38f + 0.62f * jag));
                for (int k = 1; k <= down && last[x] + k < H; k++)
                {
                    int y = last[x] + k;
                    float t = k / (float)Math.Max(1, down), sway = Hill(x * 0.9f + seed, k * 0.7f) * 9;
                    int layer = (int)((k + sway + Math.Abs(side) * -14 + 60) / 13);
                    float inside = (k + sway + Math.Abs(side) * -14 + 60) / 13 - layer;
                    float light = 0.62f - 0.34f * side * 0.7f - t * 0.2f + (inside < 0.16f ? 0.26f : inside > 0.78f ? -0.24f : 0) + (Hill(x * 4, y * 1.1f + layer * 31) - 0.5f) * 0.5f;
                    uint ink = Step(Cliff, light, x, y);
                    if (k < 5) ink = k < 3 ? turf[k == 1 ? 1 : 0] : Line; // turf hangs over the lip
                    else if (Hill(x * 3.7f + seed, 20) > 0.66f && k < 9 + Hill(x * 5.3f, 60) * 34) ink = (x & 1) == 0 ? turf[1] : turf[0]; // and here and there far down
                    bool water = falls && Math.Abs(x - half - 18) < 13 - t * 3;
                    if (water) ink = Step(Water, 0.45f + (Hill(x * 6, 7) - 0.5f) * 0.9f + (Hill(x * 3, y * 0.6f) - 0.5f) * 0.5f, x, y);
                    if (t > 0.45f) ink = Ink.Mix(ink, Haze, (t - 0.45f) * 1.25f);
                    if (t > 0.7f && (t - 0.7f) / 0.3f > ((x * 5 + y * 3) % 7 + 0.5f) / 7) continue;
                    if (k == down && t < 0.7f) ink = Line;
                    c.Px[y * W + x] = ink;
                }
            }
            return c;
        }

        /// <summary>What people have done to the ground in the middle of a place, or 0 for grass.</summary>
        static uint Floor(string on, float dx, float dy, int x, int y, float light, int seed)
        {
            float far = (float)Math.Sqrt(dx * dx + dy * dy), rough = (Hill(x * 1.6f + seed, y * 1.6f) - 0.5f) * 44;
            switch (on)
            {
                case SkyDef.Mooring: return far + rough < 118 || Math.Abs(dx - rough * 0.3f) < 22 && dy < 0 && dy > -170 ? Step(Earth, light, x, y) : 0;
                case SkyDef.Letters: case SkyDef.Bell: case SkyDef.Gate:
                {
                    // Flags in rows, each row pushed along by half a flag. Some are gone.
                    bool here = on == SkyDef.Gate ? Math.Abs(dx) < 62 + rough * 0.15f && dy > -150 && dy < 150 : on == SkyDef.Bell ? far < 138 && (far > 96 || far < 74) : Math.Abs(dx) < 128 && dy > -78 && dy < 120;
                    if (!here) return 0;
                    int row = (int)Math.Floor((dy + 500) / 15), px = (int)dx + 500 + (row & 1) * 11, col = px / 22;
                    uint h = (uint)(row * 374761393 + col * 668265263 + seed); h = (h ^ h >> 13) * 1274126177; h ^= h >> 16;
                    if (h % 9 == 0) return 0;
                    float inRow = (dy + 500) - row * 15;
                    return inRow < 1.5f || px % 22 < 2 ? Flag[0] : inRow > 13.4f ? Flag[4] : Step(Flag, 0.3f + h % 5 * 0.09f + light * 0.25f, x, y);
                }
                case SkyDef.Pool:
                {
                    float d = (float)Math.Sqrt(dx * dx + dy * dy * 2.1f) + rough * 0.25f;
                    if (d < 92) { float ring = Math.Abs(d - 46) < 1.2f || Math.Abs(d - 70) < 0.9f ? 0.3f : 0; return Step(Water, 0.3f + light * 0.45f + ring + dy / 300, x, y); }
                    if (d < 97) return Water[4];
                    if (d < 112) return Step(Flag, light + 0.1f, x, y);
                    return dx > 6 && dx < 30 && dy < 0 ? Step(Water, 0.4f + Hill(x * 5, y * 0.9f) * 0.5f, x, y) : 0; // and over the edge
                }
                case SkyDef.Root:
                {
                    float crack = Math.Abs(Hill(x * 0.8f + 70, y * 0.8f + seed) - 0.5f);
                    return crack < 0.012f ? 0xFF4A4668u : 0;
                }
                case SkyDef.Cranes: return Hill(x * 1.1f + 9, y * 1.1f + seed) > 0.78f ? Step(Grass, light, x, y) : 0;
                default: return 0;
            }
        }
    }
}
