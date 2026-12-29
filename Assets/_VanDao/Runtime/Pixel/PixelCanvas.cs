using System;
using System.Collections.Generic;
using VanDao.Core;

// No UnityEngine in this folder: Tools/ArtGen compiles it too, so a drawn sheet shows exactly the pixels the game shows.
namespace VanDao
{
    /// <summary>Five steps of one material, dark to light. Shadows lean towards blue and lights towards yellow. Colours are 0xAARRGGBB.</summary>
    public readonly struct Ramp
    {
        public readonly uint Line, Dark, Base, Lite, Shine;
        public Ramp(uint line, uint dark, uint middle, uint lite, uint shine) { Line = line; Dark = dark; Base = middle; Lite = lite; Shine = shine; }

        public static Ramp Of(int rgb, float contrast = 1)
        {
            uint c = 0xFF000000u | (uint)rgb;
            return new Ramp(Ink.Mix(c, 0xFF14102A, 0.66f * contrast), Ink.Mix(c, 0xFF1C1A48, 0.34f * contrast), c, Ink.Mix(c, 0xFFFFF0C8, 0.24f * contrast), Ink.Mix(c, 0xFFFFFFF0, 0.55f * contrast));
        }

        public Ramp Toned(Tone t) => new Ramp(Ink.Times(Line, t), Ink.Times(Dark, t), Ink.Times(Base, t), Ink.Times(Lite, t), Ink.Times(Shine, t));
        public Ramp Darker(float k) => new Ramp(Line, Ink.Mix(Dark, Line, k), Ink.Mix(Base, Line, k), Ink.Mix(Lite, Line, k), Ink.Mix(Shine, Line, k));
    }

    public static class Ink
    {
        public const uint Outline = 0xFF17122A;

        public static uint Mix(uint a, uint b, float t)
        {
            uint C(int shift) { float x = a >> shift & 255, y = b >> shift & 255; return (uint)Math.Round(x + (y - x) * t) << shift; }
            return a & 0xFF000000u | C(16) | C(8) | C(0);
        }

        public static uint Times(uint a, Tone t) =>
            a & 0xFF000000u | (uint)Math.Min(255, (a >> 16 & 255) * t.R) << 16 | (uint)Math.Min(255, (a >> 8 & 255) * t.G) << 8 | (uint)Math.Min(255, (a & 255) * t.B);

        public static uint Rgb(int rgb) => 0xFF000000u | (uint)rgb;
        public static uint Alpha(uint c, float a) => c & 0xFFFFFF | (uint)(a * 255) << 24;
    }

    /// <summary>
    /// Pictures made of whole pixels: a pixel is in a shape or it is not, and gets one step of a ramp.
    /// Shapes are given in drawing units, y down. They gather in a mask first; Shade then paints the mask and forgets it.
    /// </summary>
    public sealed class PixelCanvas
    {
        public readonly int W, H;
        public readonly uint[] Px;
        readonly bool[] mask;
        uint[] copy; // kept, because people are outlined many times a second
        int mx0, my0, mx1, my1;
        readonly List<Vec2> points = new List<Vec2>();
        float[] cross = new float[64];

        /// <summary>Pixels per drawing unit, and which pixel the drawing's origin is.</summary>
        public float Scale, OriginX, OriginY;
        float cos = 1, sin, shiftX, shiftY, wide = 1, high = 1;

        public PixelCanvas(int w, int h, float scale = 1, float originX = 0, float originY = 0)
        {
            W = w; H = h; Scale = scale; OriginX = originX; OriginY = originY;
            Px = new uint[w * h];
            mask = new bool[w * h];
            Forget();
        }

        public void Clear() { Array.Clear(Px, 0, Px.Length); Array.Clear(mask, 0, mask.Length); Forget(); Reset(); }
        void Forget() { mx0 = W; my0 = H; mx1 = my1 = -1; }

        /// <summary>Everything after this is drawn moved, turned (degrees, anticlockwise on screen) and stretched.</summary>
        public void Set(float x, float y, float degrees = 0, float sx = 1, float sy = 1)
        {
            float a = degrees * (float)Math.PI / 180;
            cos = (float)Math.Cos(a); sin = (float)Math.Sin(a); shiftX = x; shiftY = y; wide = sx; high = sy;
        }
        public void Set(in Placed p, float flip = 1) => Set(p.X, p.Y, p.Degrees, p.ScaleX * flip, p.ScaleY);
        public void Reset() => Set(0, 0);

        /// <summary>A last turn of the finished drawing round its origin, for somebody who falls over.</summary>
        public float Fall, FallX, FallY;

        Vec2 To(float x, float y)
        {
            x *= wide; y *= high;
            float px = shiftX + x * cos + y * sin, py = shiftY - x * sin + y * cos;
            if (Fall != 0)
            {
                float c = (float)Math.Cos(Fall), s = (float)Math.Sin(Fall), q = px * c + py * s;
                py = -px * s + py * c + FallY; px = q + FallX;
            }
            return new Vec2(px * Scale + OriginX, py * Scale + OriginY);
        }

        // ---- gathering a shape ----

        void Mark(int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            mask[y * W + x] = true;
            if (x < mx0) mx0 = x; if (x > mx1) mx1 = x; if (y < my0) my0 = y; if (y > my1) my1 = y;
        }

        public PixelCanvas Poly(params float[] xy)
        {
            points.Clear();
            for (int i = 0; i + 1 < xy.Length; i += 2) points.Add(To(xy[i], xy[i + 1]));
            return FillPoints();
        }

        /// <summary>The same with corners rounded: the outline runs through the middle of each side.</summary>
        public PixelCanvas Blob(params float[] xy)
        {
            points.Clear();
            int n = xy.Length / 2;
            for (int i = 0; i < n; i++)
            {
                int p = (i + n - 1) % n, q = (i + 1) % n;
                Vec2 c = To(xy[i * 2], xy[i * 2 + 1]), a = (To(xy[p * 2], xy[p * 2 + 1]) + c) * 0.5f, b = (To(xy[q * 2], xy[q * 2 + 1]) + c) * 0.5f;
                for (int k = 0; k < 6; k++) { float t = k / 6f, u = 1 - t; points.Add(a * (u * u) + c * (2 * u * t) + b * (t * t)); }
            }
            return FillPoints();
        }

        public PixelCanvas Poly(List<Vec2> outline)
        {
            points.Clear();
            foreach (Vec2 v in outline) points.Add(To(v.X, v.Y));
            return FillPoints();
        }

        PixelCanvas FillPoints()
        {
            float top = float.MaxValue, bottom = float.MinValue;
            foreach (Vec2 p in points) { top = Math.Min(top, p.Y); bottom = Math.Max(bottom, p.Y); }
            int n = points.Count;
            for (int y = Math.Max(0, (int)Math.Ceiling(top - 0.5f)); y <= Math.Min(H - 1, (int)Math.Floor(bottom - 0.5f)); y++)
            {
                float cy = y + 0.5f;
                int hits = 0;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    Vec2 a = points[j], b = points[i];
                    if (a.Y <= cy == b.Y <= cy) continue;
                    if (hits == cross.Length) Array.Resize(ref cross, hits * 2);
                    cross[hits++] = a.X + (cy - a.Y) / (b.Y - a.Y) * (b.X - a.X);
                }
                Array.Sort(cross, 0, hits);
                for (int i = 0; i + 1 < hits; i += 2)
                    for (int x = Math.Max(0, (int)Math.Ceiling(cross[i] - 0.5f)); x < cross[i + 1] - 0.5f && x < W; x++) Mark(x, y);
            }
            return this;
        }

        public PixelCanvas Oval(float x, float y, float rx, float ry)
        {
            points.Clear();
            for (int i = 0; i < 28; i++) { float a = i * (float)Math.PI / 14; points.Add(To(x + (float)Math.Cos(a) * rx, y + (float)Math.Sin(a) * ry)); }
            return FillPoints();
        }

        public PixelCanvas Box(float x, float y, float w, float h) => Poly(x, y, x + w, y, x + w, y + h, x, y + h);

        /// <summary>A brush pulled along points, its width changing evenly from one end to the other. Never thinner than one pixel.</summary>
        public PixelCanvas Stroke(float w0, float w1, params float[] xy)
        {
            int n = xy.Length / 2;
            for (int i = 0; i + 1 < n; i++)
            {
                Vec2 a = To(xy[i * 2], xy[i * 2 + 1]), b = To(xy[i * 2 + 2], xy[i * 2 + 3]);
                float ra = (w0 + (w1 - w0) * i / Math.Max(1, n - 1)) * Scale / 2, rb = (w0 + (w1 - w0) * (i + 1) / Math.Max(1, n - 1)) * Scale / 2;
                Pull(a, b, ra, rb);
            }
            return this;
        }

        void Pull(Vec2 a, Vec2 b, float ra, float rb)
        {
            Vec2 d = b - a;
            if (ra < 0.75f && rb < 0.75f) // a thin line has no steps thicker than one pixel
            {
                int steps = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(d.X), Math.Abs(d.Y))));
                for (int i = 0; i <= steps; i++) { Vec2 p = a + d * (i / (float)steps); Mark((int)Math.Floor(p.X), (int)Math.Floor(p.Y)); }
                return;
            }
            float r = Math.Max(ra, rb) + 1, len = Math.Max(1e-4f, Vec2.Dot(d, d));
            for (int y = (int)Math.Max(0, Math.Min(a.Y, b.Y) - r); y <= Math.Min(H - 1, Math.Max(a.Y, b.Y) + r); y++)
                for (int x = (int)Math.Max(0, Math.Min(a.X, b.X) - r); x <= Math.Min(W - 1, Math.Max(a.X, b.X) + r); x++)
                {
                    var p = new Vec2(x + 0.5f, y + 0.5f);
                    float t = Math.Max(0, Math.Min(1, Vec2.Dot(p - a, d) / len)), q = ra + (rb - ra) * t;
                    Vec2 off = p - (a + d * t);
                    if (Vec2.Dot(off, off) <= q * q) Mark(x, y);
                }
        }

        /// <summary>Takes away what lies outside the pixels already painted.</summary>
        public PixelCanvas Within()
        {
            for (int y = my0; y <= my1; y++) for (int x = mx0; x <= mx1; x++) if (Px[y * W + x] >> 24 == 0) mask[y * W + x] = false;
            return this;
        }

        // ---- painting it ----

        /// <summary>
        /// Light comes from the upper left. fall says how much height counts next to width: 0 for a post, 1 for a ball.
        /// lines draws the shape's own edge, which only large pictures have room for.
        /// </summary>
        public void Shade(in Ramp r, float fall = 0.25f, bool lines = false, float lite = 0.24f, float dark = 0.62f, bool shine = false)
        {
            float cy = (my0 + my1) / 2f, hh = Math.Max(1, (my1 - my0 + 1) / 2f);
            for (int y = my0; y <= my1; y++)
            {
                float v = (y - cy) / hh * fall;
                for (int x = mx0; x <= mx1; x++)
                {
                    if (!mask[y * W + x]) continue;
                    int e = x;
                    while (e + 1 <= mx1 && mask[y * W + e + 1]) e++;
                    float mid = (x + e) / 2f, half = (e - x + 1) / 2f;
                    for (int i = x; i <= e; i++)
                    {
                        float t = 0.5f + 0.5f * ((i - mid) / half + v);
                        uint c = t < lite ? shine && t < lite * 0.55f ? r.Shine : r.Lite : t > dark ? r.Dark : r.Base;
                        if (lines && (i == x || i == e || !In(i, y - 1) || !In(i, y + 1))) c = r.Line;
                        Px[y * W + i] = c;
                    }
                    x = e;
                }
            }
            Wipe();
        }

        bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && mask[y * W + x];

        public void Fill(uint c)
        {
            uint a = c >> 24;
            for (int y = my0; y <= my1; y++)
                for (int x = mx0; x <= mx1; x++)
                {
                    int i = y * W + x;
                    if (!mask[i]) continue;
                    Px[i] = a == 255 ? c : Px[i] >> 24 == 0 ? c : Ink.Mix(Px[i], c | 0xFF000000u, a / 255f);
                }
            Wipe();
        }
        public void Fill(int rgb) => Fill(Ink.Rgb(rgb));

        /// <summary>Paints the mask by a rule of its own. The rule gets the pixel and what is there now.</summary>
        public void Fill(Func<int, int, uint, uint> rule)
        {
            for (int y = my0; y <= my1; y++) for (int x = mx0; x <= mx1; x++) if (mask[y * W + x]) Px[y * W + x] = rule(x, y, Px[y * W + x]);
            Wipe();
        }

        public void Erase() => Fill((x, y, c) => 0u);

        void Wipe()
        {
            for (int y = my0; y <= my1; y++) Array.Clear(mask, y * W + mx0, mx1 - mx0 + 1);
            Forget();
        }

        /// <summary>One pixel where a point of the drawing falls.</summary>
        public void Dot(float x, float y, uint c)
        {
            Vec2 p = To(x, y);
            Put((int)Math.Floor(p.X), (int)Math.Floor(p.Y), c);
        }
        public void Put(int x, int y, uint c) { if (x >= 0 && y >= 0 && x < W && y < H) Px[y * W + x] = c; }
        public uint At(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? 0 : Px[y * W + x];

        /// <summary>A dark line round everything painted so far, tinted a little by what it touches.</summary>
        public void Outline(uint ink = Ink.Outline, float tint = 0.16f)
        {
            copy ??= new uint[Px.Length];
            Array.Copy(Px, copy, Px.Length);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (copy[i] >> 24 != 0) continue;
                    uint n = y > 0 && copy[i - W] >> 24 == 255 ? copy[i - W] : x > 0 && copy[i - 1] >> 24 == 255 ? copy[i - 1] : x < W - 1 && copy[i + 1] >> 24 == 255 ? copy[i + 1] : y < H - 1 && copy[i + W] >> 24 == 255 ? copy[i + W] : 0;
                    if (n != 0) Px[i] = Ink.Mix(ink, n, tint);
                }
        }
    }
}
