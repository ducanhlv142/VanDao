using System;
using System.Collections.Generic;
using VanDao.Core;

namespace VanDao
{
    /// <summary>What lies underfoot on the mountain: three floors one above the other, the old steps, the yard and the fields. No UnityEngine, so the art tool and the map show the same mountain as the game.</summary>
    public static class MountGround
    {
        /// <summary>The floors come first in the order they are laid, then the edges between them, then what people made.</summary>
        public const int Kinds = 2, Floors = 3, Floor = 0, Ledge = 3, Court = 4, Step = 5;

        public static List<PlainTile> Of(PlainMap m, MountDef d)
        {
            var all = new List<PlainTile>();
            Vec2 key = m.Ground.Points[MountDef.Hall];
            int salt = (int)(key.X * 100) * 31 + (int)(key.Y * 100);
            int Hash(int a, int b) { uint h = (uint)(a * 374761393 + b * 668265263 + salt * 1274126177); h = (h ^ h >> 13) * 1274126177; return (int)((h ^ h >> 16) & 0xFFFF); }
            for (int floor = 0; floor < Floors; floor++)
            {
                float from = floor == 0 ? 0 : Whole(d.Height * d.Walls[floor - 1] + 0.8f), to = floor < d.Walls.Count ? d.Height * d.Walls[floor] + 1.8f : d.Height;
                for (int y = 0; from + y * PlainGround.FieldHigh < to; y++)
                    for (int x = 0; x * PlainGround.FieldWide < d.Width; x++)
                        all.Add(new PlainTile("mount_floor_" + (floor * Kinds + (x + y + Hash(floor, 3)) % Kinds), x * PlainGround.FieldWide, from + y * PlainGround.FieldHigh, floor));
                if (floor == 0) continue;
                for (int x = 0; x * PlainGround.FieldWide < d.Width; x++) all.Add(new PlainTile("mount_ledge_" + floor, x * PlainGround.FieldWide, from, Ledge));
            }
            foreach (string at in new[] { MountDef.Yard, MountDef.Hall, MountDef.Bell, MountDef.Rooms, MountDef.Shrine }) { Vec2 p = m.Ground.Points[at]; all.Add(new PlainTile("mount_court", Whole(p.X), Whole(p.Y + 0.2f), Court)); }
            Vec2 field = m.Ground.Points[MountDef.Field];
            all.Add(new PlainTile("mount_rows", Whole(field.X), Whole(field.Y - 0.3f), Court));
            int n = 0;
            foreach (Vec2[] road in m.Roads)
                for (int i = 1; i < road.Length; i++)
                {
                    int steps = Math.Max(1, (int)Math.Ceiling(Vec2.Distance(road[i - 1], road[i]) / 0.7f));
                    bool level = Math.Abs(road[i].Y - road[i - 1].Y) < Math.Abs(road[i].X - road[i - 1].X) * 0.7f; // paved where it runs along the slope, steps where it climbs
                    for (int k = 0; k < steps; k++, n++)
                    {
                        Vec2 p = road[i - 1] + (road[i] - road[i - 1]) * (k / (float)steps);
                        all.Add(new PlainTile((level ? "mount_path_" : "mount_step_") + Hash(n, 7) % 3, Whole(p.X), Whole(p.Y), Step));
                    }
                }
            return all;
        }

        /// <summary>Ground lies on whole pixels, or a seam opens between two of them.</summary>
        static float Whole(float v) => (float)Math.Round(v * 42) / 42;

        /// <summary>What may be mirrored. Houses may not: their steps lead somewhere.</summary>
        public static bool Turns(string prop) => prop == "mount_cliff" || prop == "mount_pine" || prop == "mount_rock" || prop == "mount_bamboo" || prop == "mount_fern" || prop == "mount_pillar";

        /// <summary>Where a light hangs at night, from the foot of the thing, and how far it shines.</summary>
        public static (Vec2 at, float radius) LampOf(string prop) => prop == "mount_lantern" ? (new Vec2(0, 1.35f), 3.2f) : prop == "mount_hall" ? (new Vec2(0, 1.2f), 4.4f) : prop == "mount_kitchen" ? (new Vec2(0, 0.8f), 2.8f) : prop == "mount_dorm" ? (new Vec2(0.5f, 0.9f), 2.6f) : (Vec2.Zero, 0f);
    }
}
