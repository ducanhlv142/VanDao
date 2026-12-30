using VanDao.Core;

namespace VanDao
{
    /// <summary>Where somebody sits on each kind that carries, measured on the drawings, in steps of the world.</summary>
    public static class Mounts
    {
        public static bool Carries(string id) => id == CompanionsDef.Horse || id == CompanionsDef.Turtle || id == CompanionsDef.Deer || id == CompanionsDef.Carp;

        /// <summary>How far the feet of the rider are from the ground when the seat is on the beast's back.</summary>
        public static float LiftOf(string id, int stage)
        {
            float k = stage == 0 ? 0.8f : stage == 1 ? 1 : stage == 2 ? 1.1f : 1.18f;
            return k * (id == CompanionsDef.Horse ? 0.62f : id == CompanionsDef.Deer ? 0.6f : id == CompanionsDef.Turtle ? 0.72f : 0.86f);
        }
        /// <summary>A broad back is for standing on, the way people stand on a sword; the others are for sitting astride.</summary>
        public static bool Stands(string id) => id == CompanionsDef.Turtle || id == CompanionsDef.Carp;
        /// <summary>And how far the seat is ahead of the middle of it.</summary>
        public static float SeatOf(string id) => id == CompanionsDef.Turtle ? 0.12f : id == CompanionsDef.Carp ? 0.05f : -0.04f;
    }
}
