using System;
using System.Collections.Generic;
using VanDao.Core;

namespace VanDao
{
    /// <summary>What lies underfoot on the far bank: ash and black silt, dry channels, and a white path from one light to the next. No UnityEngine, so the art tool and the map show the same bank as the game.</summary>
    public static class NetherGround
    {
        public const int Kinds = 4, Puddles = 3, Floor = 0, Wet = 1, Yard = 2, Path = 3;
        /// <summary>Pictures that are not in the data: the lamps by the paths and the boat.</summary>
        public static readonly string[] Others = { "nether_post", "nether_post_lit_0", "nether_post_lit_1", "nether_post_lit_2", "nether_boat", "nether_ford", "nether_handlamp", "nether_handlamp_shut", "nether_spark" };

        public static List<PlainTile> Of(PlainMap m, NetherDef d)
        {
            var all = new List<PlainTile>();
            Vec2 key = m.Ground.Points[NetherDef.House];
            int salt = (int)(key.X * 100) * 31 + (int)(key.Y * 100);
            int Hash(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263 + salt * 1274126177); h = (h ^ h >> 13) * 1274126177; return (int)((h ^ h >> 16) & 0xFFFF); }
            for (int y = 0; y * PlainGround.FieldHigh < d.Height; y++)
                for (int x = 0; x * PlainGround.FieldWide < d.Width; x++)
                    all.Add(new PlainTile("nether_floor_" + Hash(x, y) % Kinds, x * PlainGround.FieldWide, y * PlainGround.FieldHigh, Floor));
            // Water that stayed behind. It shows a sky that is not there.
            for (int i = 0; i < 46; i++)
            {
                var p = new Vec2(3 + Hash(i, 11) / 65536f * (d.Width - 6), 3 + Hash(i, 13) / 65536f * (d.Height - 6));
                bool free = true;
                foreach (Vec2 q in m.Ground.Points.Values) free &= Vec2.Distance(p, q) > 5;
                if (free) all.Add(new PlainTile("nether_puddle_" + Hash(i, 17) % Puddles, Whole(p.X), Whole(p.Y), Wet));
            }
            foreach (string at in new[] { NetherDef.Market, NetherDef.House, NetherDef.Tower }) { Vec2 p = m.Ground.Points[at]; all.Add(new PlainTile("nether_yard", Whole(p.X), Whole(p.Y + 0.3f), Yard)); }
            int n = 0;
            foreach (Vec2[] road in m.Roads)
                for (int i = 1; i < road.Length; i++)
                {
                    int steps = Math.Max(1, (int)Math.Ceiling(Vec2.Distance(road[i - 1], road[i]) / 0.95f));
                    for (int k = 0; k < steps; k++, n++) { Vec2 p = road[i - 1] + (road[i] - road[i - 1]) * (k / (float)steps); all.Add(new PlainTile("nether_path_" + Hash(n, 7) % 3, Whole(p.X), Whole(p.Y), Path)); }
                }
            return all;
        }

        /// <summary>Ground lies on whole pixels, or a seam opens between two of them.</summary>
        static float Whole(float v) => (float)Math.Round(v * 42) / 42;

        /// <summary>What may be mirrored.</summary>
        public static bool Turns(string prop) => prop == "nether_tree" || prop == "nether_stone" || prop == "nether_reed" || prop == "nether_grave" || prop == "nether_rice";

        /// <summary>Where a light hangs, from the foot of the thing, how far it shines, and whether it is cold.</summary>
        public static (Vec2 at, float radius, bool cold) LampOf(string prop) => prop == "nether_stove" ? (new Vec2(0, 0.7f), 6.4f, false) : prop == "nether_stall" || prop == "nether_stall2" ? (new Vec2(0, 1.6f), 3.4f, false) : prop == "nether_paperlamp" ? (new Vec2(0, 0.4f), 1.9f, true)
            : prop == "nether_house" ? (new Vec2(0.7f, 0.9f), 4.2f, false) : prop == "nether_tower" ? (new Vec2(0, 2.2f), 4.2f, false) : (Vec2.Zero, 0f, false);
    }
}
