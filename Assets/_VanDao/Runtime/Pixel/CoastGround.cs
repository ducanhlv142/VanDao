using System;
using System.Collections.Generic;
using VanDao.Core;

namespace VanDao
{
    /// <summary>
    /// What the flats look like. Mud lies everywhere, dry sand over it, and three sheets of water over both; each sheet is seen only where the ground is low enough.
    /// The game does that with masks cut from one picture of the heights, the art tool dot by dot. No UnityEngine, so both show the same shore.
    /// </summary>
    public static class CoastGround
    {
        /// <summary>One picture of ground or water is this wide and high, and fits itself on every side.</summary>
        public const float TileSize = 8;
        /// <summary>How far the picture goes on past the land, and dots of height to a unit.</summary>
        public const int Margin = 8, HeightDots = 8;
        /// <summary>In the order they lie on each other, all above GroundOrder.</summary>
        public const int Mud = 0, Sand = 1, Marks = 2, Path = 3, Flat = 5, Foam = 6, Shallow = 7, Deep = 8;
        /// <summary>Ground above this is dry sand. The line of foam reaches this much higher than the water.</summary>
        public const float SandFrom = 0.995f, FoamOver = 0.006f;
        const float Lowest = -0.2f, Highest = 1.45f;

        /// <summary>Height as the picture has it: a little rough at the edges, and falling off into the sea where the land ends.</summary>
        public static float Shown(PlainMap m, CoastDef d, float x, float y)
        {
            float h = m.Tide.HeightAt(new Vec2(x, y)) + (Rough(x * 2.1f, y * 2.1f) - 0.5f) * 0.03f + (Rough(x * 5.3f, y * 5.3f) - 0.5f) * 0.012f;
            float off = Math.Max(Math.Max(-x, x - d.Width), -y) - 2.2f + 3.4f * Rough(x * 0.33f + 9, y * 0.33f) * Math.Min(1, Rough(x * 0.9f, y * 0.9f) + 0.5f);
            off = Math.Min(off, Math.Max(Math.Max(-x, x - d.Width), -y) + 0.6f); // the sea may nibble at the edge of the land, not at what people walk on
            return off > 0 ? h - off * 0.45f : h;
        }

        static float Rough(float x, float y)
        {
            float H(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 1023) / 1023f; }
            int i = (int)Math.Floor(x), k = (int)Math.Floor(y);
            float u = x - i, v = y - k; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            return (H(i, k) * (1 - u) + H(i + 1, k) * u) * (1 - v) + (H(i, k + 1) * (1 - u) + H(i + 1, k + 1) * u) * v;
        }

        /// <summary>A mask shows what lies under it where the picture is more solid than a limit. The lower the ground, the more solid the picture.</summary>
        public static byte MaskOf(float height) => (byte)Math.Round(255 * (1 - Math.Max(0, Math.Min(1, (height - Lowest) / (Highest - Lowest)))));
        /// <summary>The limit for everything below a height.</summary>
        public static float CutOf(float level) => Math.Max(0.002f, Math.Min(0.998f, 1 - (level - Lowest) / (Highest - Lowest)));

        /// <summary>Everything on the ground that never moves. Sand is meant to be seen only above SandFrom.</summary>
        public static List<PlainTile> Of(PlainMap m, CoastDef d)
        {
            var all = new List<PlainTile>();
            Vec2 key = m.Ground.Points[CoastDef.Saltworks];
            int salt = (int)(key.X * 100) * 31 + (int)(key.Y * 100);
            int Hash(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263 + salt * 1274126177); h = (h ^ h >> 13) * 1274126177; return (int)((h ^ h >> 16) & 0xFFFF); }
            for (float y = -Margin; y < d.Height + Margin; y += TileSize)
                for (float x = -Margin; x < d.Width + Margin; x += TileSize) { all.Add(new PlainTile("coast_mud", x, y, Mud)); all.Add(new PlainTile("coast_sand", x, y, Sand)); }
            // What the last tide left lying, thickest along the line it reached.
            for (int i = 0; i < 420; i++)
            {
                var p = new Vec2(Hash(i, 1) % (int)(d.Width * 40) / 40f, Hash(i, 2) % (int)(d.Height * 40) / 40f);
                float h = m.Tide.HeightAt(p);
                string what = h > 1.12f ? i % 2 == 0 ? "coast_tuft" : null : h > 0.86f ? i % 3 == 0 ? "coast_kelp" : "coast_shells" : h > d.LowWater ? i % 4 == 0 ? "coast_kelp" : i % 4 == 1 ? "coast_holes" : i % 4 == 2 ? "coast_shells" : "coast_rill" : null;
                if (what != null) all.Add(new PlainTile(what, Whole(p.X), Whole(p.Y), Marks));
            }
            all.Add(new PlainTile("coast_pans", Whole(key.X), Whole(key.Y - 2.6f), Marks));
            int n = 0;
            foreach (Vec2[] road in m.Roads)
                for (int i = 1; i < road.Length; i++)
                {
                    int steps = Math.Max(1, (int)Math.Ceiling(Vec2.Distance(road[i - 1], road[i]) / 0.7f));
                    for (int k = 0; k < steps; k++, n++) { Vec2 p = road[i - 1] + (road[i] - road[i - 1]) * (k / (float)steps); all.Add(new PlainTile("coast_path_" + Hash(n, 7) % 3, Whole(p.X), Whole(p.Y), Path)); }
                }
            return all;
        }

        static float Whole(float v) => (float)Math.Round(v * 42) / 42;

        public static bool Turns(string prop) => prop == "coast_pine" || prop == "coast_grass" || prop == "coast_rock" || prop == "coast_reef" || prop == "coast_mangrove" || prop == "coast_house";
        /// <summary>It goes down into the ground instead of standing on it, so the water covers it.</summary>
        public static bool IsFlat(string prop) => prop == "coast_steps" || prop == "plain_pond";
    }
}
