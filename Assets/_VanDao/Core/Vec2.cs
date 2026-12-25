using System;

namespace VanDao.Core
{
    /// <summary>Engine-independent 2D vector. X goes right, Y goes up (away from the camera).</summary>
    public readonly struct Vec2 : IEquatable<Vec2>
    {
        public readonly float X;
        public readonly float Y;

        public Vec2(float x, float y) { X = x; Y = y; }

        public static readonly Vec2 Zero = new Vec2(0f, 0f);
        public float LengthSq => X * X + Y * Y;
        public float Length => (float)Math.Sqrt(LengthSq);
        public bool IsFinite => !(float.IsNaN(X) || float.IsNaN(Y) || float.IsInfinity(X) || float.IsInfinity(Y));

        public Vec2 NormalizedOr(Vec2 fallback)
        {
            float l = Length;
            return l > 1e-5f ? new Vec2(X / l, Y / l) : fallback;
        }

        public static float Dot(Vec2 a, Vec2 b) => a.X * b.X + a.Y * b.Y;
        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;
        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.X * s, a.Y * s);
        public bool Equals(Vec2 o) => X == o.X && Y == o.Y;
        public override bool Equals(object obj) => obj is Vec2 v && Equals(v);
        public override int GetHashCode() => X.GetHashCode() * 397 ^ Y.GetHashCode();
        public override string ToString() => FormattableString.Invariant($"({X:0.000},{Y:0.000})");
    }

    public static class Geometry
    {
        /// <summary>True when target lies within range and within the full arc angle around facing.</summary>
        public static bool InArc(Vec2 origin, Vec2 facing, float range, float arcDegrees, Vec2 target)
        {
            Vec2 d = target - origin;
            float dist = d.Length;
            if (dist > range) return false;
            if (dist < 1e-4f) return true;
            double half = arcDegrees * 0.5 * Math.PI / 180.0;
            return Vec2.Dot(d * (1f / dist), facing) >= Math.Cos(half) - 1e-5;
        }

        public static float DistancePointSegment(Vec2 p, Vec2 a, Vec2 b)
        {
            Vec2 ab = b - a;
            float len = ab.LengthSq;
            if (len < 1e-9f) return Vec2.Distance(p, a);
            float t = Math.Max(0f, Math.Min(1f, Vec2.Dot(p - a, ab) / len));
            return Vec2.Distance(p, a + ab * t);
        }
    }
}
