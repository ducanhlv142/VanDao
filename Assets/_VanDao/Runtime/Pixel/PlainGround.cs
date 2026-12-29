using System;
using System.Collections.Generic;
using VanDao.Core;

namespace VanDao
{
    /// <summary>One flat picture on the ground of the plain. Later ones lie over earlier ones, Layer 0 lowest.</summary>
    public struct PlainTile
    {
        public string Picture; public Vec2 At; public int Layer;
        public PlainTile(string picture, float x, float y, int layer) { Picture = picture; At = new Vec2(x, y); Layer = layer; }
    }

    /// <summary>Which fields lie where, and the roads between them. No UnityEngine, so the art tool shows the same land as the game.</summary>
    public static class PlainGround
    {
        public const float FieldWide = 12, FieldHigh = 9;
        const int Kinds = 7;

        public static List<PlainTile> Of(PlainMap m, PlainDef d)
        {
            var all = new List<PlainTile>();
            // The land itself says what is sown, so the same world always has the same fields.
            Vec2 key = m.Ground.Points[PlainDef.Market];
            int salt = (int)(key.X * 100) * 31 + (int)(key.Y * 100);
            int Hash(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263 + salt * 1274126177); h = (h ^ h >> 13) * 1274126177; return (int)((h ^ h >> 16) & 0xFFFF); }
            var row = new List<int>();
            for (int y = 0; y * FieldHigh < d.Height; y++)
            {
                var now = new List<int>();
                float shift = y * 5 % 12 - 12; // no two rows of bunds line up
                for (int x = 0; shift + x * FieldWide < d.Width; x++)
                {
                    int kind = Hash(x, y) % Kinds;
                    while (x > 0 && now[x - 1] == kind || x < row.Count && row[x] == kind) kind = (kind + 1) % Kinds;
                    now.Add(kind);
                    all.Add(new PlainTile("plain_field_" + kind, shift + x * FieldWide, y * FieldHigh, 0));
                }
                row = now;
            }
            for (float y = 0; y < d.Height; y += FieldHigh) { all.Add(new PlainTile("plain_shore_left", 0, y, 1)); all.Add(new PlainTile("plain_shore_right", d.Width, y, 1)); }
            for (float x = 0; x < d.Width; x += FieldWide) { all.Add(new PlainTile("plain_shore_top", x, d.Height, 2)); all.Add(new PlainTile("plain_shore_low", x, 0, 2)); }
            foreach (float x in new[] { -7f, d.Width }) { all.Add(new PlainTile("plain_water", x, d.Height, 2)); all.Add(new PlainTile("plain_water", x, -5, 2)); }
            foreach (string at in new[] { PlainDef.Market, PlainDef.Sluice, "kiln" }) { Vec2 p = m.Ground.Points[at]; all.Add(new PlainTile("plain_yard", p.X, p.Y + 0.4f, 3)); }
            int n = 0;
            var roads = new List<Vec2[]>(m.Roads);
            roads.AddRange(m.Spurs(new Vec2(d.Width, d.Height)));
            foreach (Vec2[] road in roads)
                for (int i = 1; i < road.Length; i++)
                {
                    int steps = Math.Max(1, (int)Math.Ceiling(Vec2.Distance(road[i - 1], road[i]) / 0.75f));
                    for (int k = 0; k < steps; k++, n++)
                    {
                        Vec2 p = road[i - 1] + (road[i] - road[i - 1]) * (k / (float)steps);
                        all.Add(new PlainTile("plain_road_" + Hash(n, 7) % 3, Whole(p.X), Whole(p.Y), 4));
                    }
                }
            return all;
        }

        /// <summary>Ground lies on whole pixels, or a seam opens between two of them.</summary>
        static float Whole(float v) => (float)Math.Round(v * 42) / 42;

        /// <summary>Trees may be mirrored. A house with a sign may not.</summary>
        public static bool Turns(string prop) => prop == "plain_tree" || prop == "plain_bamboo" || prop == "plain_stack" || prop == "plain_palm" || prop == "plain_bush" || prop == "plain_house";
    }
}
