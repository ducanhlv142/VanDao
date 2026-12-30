using System.Collections.Generic;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Where somebody sits on each kind that carries, measured on the drawings, in steps of the world.</summary>
    public static class Mounts
    {
        /// <summary>For those the game draws by itself, in pixels of a grown one: how high the feet are, how far ahead of the middle the seat is, and whether one stands on it.</summary>
        static readonly Dictionary<string, (int up, int ahead, bool stands)> seats = new Dictionary<string, (int, int, bool)>
        {
            ["ninetails"] = (30, 6, false), ["unicorn"] = (38, -2, false), ["whitetiger"] = (30, 0, false), ["moonwolf"] = (28, 0, false), ["pegasus"] = (38, 0, false), ["griffin"] = (32, 0, false), ["sleipnir"] = (38, 0, false),
            ["phoenix"] = (46, -2, true), ["kunpeng"] = (56, 20, true), ["azuredragon"] = (50, 6, true), ["wyrm"] = (34, 0, false),
            ["xuanwu"] = (34, 0, false), ["ninetusk"] = (47, -4, false), ["ninemane"] = (42, -2, false), ["nghe"] = (34, -4, false), ["lacbird"] = (48, -2, true), ["ninedeer"] = (40, -2, false), ["quetzal"] = (50, 6, true)
        };
        static (int up, int ahead, bool stands)? On(string id) => seats.TryGetValue(id, out var s) ? s : id.EndsWith("fox", System.StringComparison.Ordinal) ? seats["ninetails"] : id == CompanionsDef.FrostWyrm ? seats["wyrm"] : id.EndsWith("dragon", System.StringComparison.Ordinal) || id == CompanionsDef.YingLong ? seats["azuredragon"] : ((int, int, bool)?)null;
        static float SizeOf(int stage) => stage == 0 ? 0.47f : stage == 1 ? 1 : stage == 2 ? 1.06f : 1.12f;

        public static bool Carries(string id) => id == CompanionsDef.Horse || id == CompanionsDef.Turtle || id == CompanionsDef.Deer || id == CompanionsDef.Carp || On(id) != null;

        /// <summary>How far the feet of the rider are from the ground when the seat is on the beast's back.</summary>
        public static float LiftOf(string id, int stage)
        {
            if (On(id) is (int up, int ahead, bool stands) s) return s.up * SizeOf(stage) / 42;
            float k = stage == 0 ? 0.8f : stage == 1 ? 1 : stage == 2 ? 1.1f : 1.18f;
            return k * (id == CompanionsDef.Horse ? 0.62f : id == CompanionsDef.Deer ? 0.6f : id == CompanionsDef.Turtle ? 0.72f : 0.86f);
        }
        /// <summary>A broad back is for standing on, the way people stand on a sword; the others are for sitting astride.</summary>
        public static bool Stands(string id) => id == CompanionsDef.Turtle || id == CompanionsDef.Carp || On(id)?.stands == true;
        /// <summary>And how far the seat is ahead of the middle of it.</summary>
        public static float SeatOf(string id, int stage = 1) => On(id) is (int up, int ahead, bool stands) s ? s.ahead * SizeOf(stage) / 42 : id == CompanionsDef.Turtle ? 0.12f : id == CompanionsDef.Carp ? 0.05f : -0.04f;
    }
}
