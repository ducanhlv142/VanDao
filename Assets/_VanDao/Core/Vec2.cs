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
        public float LengthSq => (float)((float)(X * X) + (float)(Y * Y)); // Unity's runtime keeps more digits unless told to drop them, and maps must come out the same everywhere
        public float Length => (float)Math.Sqrt(LengthSq);
        public bool IsFinite => !(float.IsNaN(X) || float.IsNaN(Y) || float.IsInfinity(X) || float.IsInfinity(Y));

        public Vec2 NormalizedOr(Vec2 fallback)
        {
            float l = Length;
            return l > 1e-5f ? new Vec2(X / l, Y / l) : fallback;
        }

        public static float Dot(Vec2 a, Vec2 b) => (float)((float)(a.X * b.X) + (float)(a.Y * b.Y));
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

        static float Side(Vec2 a, Vec2 b, Vec2 p) => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);

        /// <summary>True when the two segments cut through each other.</summary>
        public static bool Cross(Vec2 a, Vec2 b, Vec2 c, Vec2 d) => Side(a, b, c) > 0 != Side(a, b, d) > 0 && Side(c, d, a) > 0 != Side(c, d, b) > 0;

        public static bool InTriangle(Vec2 p, Vec2 a, Vec2 b, Vec2 c)
        {
            bool one = Side(a, b, p) > 0;
            return one == Side(b, c, p) > 0 && one == Side(c, a, p) > 0;
        }

        public static float DistanceSegments(Vec2 a, Vec2 b, Vec2 c, Vec2 d) => Cross(a, b, c, d) ? 0
            : Math.Min(Math.Min(DistancePointSegment(a, c, d), DistancePointSegment(b, c, d)), Math.Min(DistancePointSegment(c, a, b), DistancePointSegment(d, a, b)));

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
