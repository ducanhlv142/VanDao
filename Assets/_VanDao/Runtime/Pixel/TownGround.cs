using System;
using System.Collections.Generic;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Which paved blocks lie where in the town, and the streets between. No UnityEngine, so the art tool and the map show the same town as the game.</summary>
    public static class TownGround
    {
        public const int Kinds = 4, Block = 0, Street = 4;

        public static List<PlainTile> Of(PlainMap m, TownDef d)
        {
            var all = new List<PlainTile>();
            Vec2 key = m.Ground.Points[TownDef.Inn];
            int salt = (int)(key.X * 100) * 31 + (int)(key.Y * 100);
            int Hash(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263 + salt * 1274126177); h = (h ^ h >> 13) * 1274126177; return (int)((h ^ h >> 16) & 0xFFFF); }
            var row = new List<int>();
            for (int y = 0; y * PlainGround.FieldHigh < d.Height; y++)
            {
                var now = new List<int>();
                float shift = y * 5 % 12 - 12;
                for (int x = 0; shift + x * PlainGround.FieldWide < d.Width; x++)
                {
                    int kind = Hash(x, y) % Kinds;
                    while (x > 0 && now[x - 1] == kind || x < row.Count && row[x] == kind) kind = (kind + 1) % Kinds;
                    now.Add(kind);
                    all.Add(new PlainTile("town_block_" + kind, shift + x * PlainGround.FieldWide, y * PlainGround.FieldHigh, Block));
                }
                row = now;
            }
            for (float y = 0; y < d.Height; y += PlainGround.FieldHigh) { all.Add(new PlainTile("town_quay_left", 0, y, 1)); all.Add(new PlainTile("town_quay_right", d.Width, y, 1)); }
            for (float x = 0; x < d.Width; x += PlainGround.FieldWide) { all.Add(new PlainTile("town_quay_top", x, d.Height, 2)); all.Add(new PlainTile("town_quay_low", x, 0, 2)); }
            foreach (float x in new[] { -7f, d.Width }) { all.Add(new PlainTile("plain_water", x, d.Height, 2)); all.Add(new PlainTile("plain_water", x, -5, 2)); }
            foreach (string at in new[] { TownDef.Inn, TownDef.WatchHouse, TownDef.Archive, TownDef.Copyhouse, TownDef.Lamps, TownDef.Stage }) { Vec2 p = m.Ground.Points[at]; all.Add(new PlainTile("town_court", Whole(p.X), Whole(p.Y + 0.3f), 3)); }
            int n = 0;
            foreach (Vec2[] road in m.Roads)
                for (int i = 1; i < road.Length; i++)
                {
                    int steps = Math.Max(1, (int)Math.Ceiling(Vec2.Distance(road[i - 1], road[i]) / 0.75f));
                    for (int k = 0; k < steps; k++, n++)
                    {
                        Vec2 p = road[i - 1] + (road[i] - road[i - 1]) * (k / (float)steps);
                        all.Add(new PlainTile("town_road_" + Hash(n, 7) % 3, Whole(p.X), Whole(p.Y), Street));
                    }
                }
            return all;
        }

        /// <summary>Ground lies on whole pixels, or a seam opens between two of them.</summary>
        static float Whole(float v) => (float)Math.Round(v * 42) / 42;

        /// <summary>What may be mirrored. Houses with a sign may not.</summary>
        public static bool Turns(string prop) => prop == "town_house" || prop == "town_tree" || prop == "town_jars" || prop == "town_cart" || prop == "town_wall" || prop == "town_dike_old";

        /// <summary>Where a lamp hangs on this thing once it is dark, from its foot, and how far it shines. Radius 0 for what has none.</summary>
        public static (Vec2 at, float radius) LampOf(string prop) =>
            prop == "town_inn" ? (new Vec2(0, 1.2f), 4.6f) : prop == "town_lampshop" ? (new Vec2(0, 1.1f), 4.2f) : prop == "town_watch" ? (new Vec2(0, 1.0f), 3.8f) : prop == "town_stage" ? (new Vec2(0, 2.4f), 3.4f)
            : prop == "town_copyhouse" ? (new Vec2(-0.7f, 0.9f), 2.6f) : prop == "town_lantern" ? (new Vec2(0.33f, 2.4f), 3.2f) : prop == "town_house" ? (new Vec2(1.3f, 0.8f), 1.5f) : (Vec2.Zero, 0f);
    }
}
