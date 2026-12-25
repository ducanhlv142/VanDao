using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

/// <summary>Line-and-flat-colour drawing for people: shapes written as SVG path data, one crisp shadow each, brush lines that swell and thin.</summary>
static partial class ArtGen
{
    /// <summary>Absolute M, L, C, Q and Z only. Mirrored shapes flip across x = 0.</summary>
    static GraphicsPath Shape(string d, bool mirror = false)
    {
        var path = new GraphicsPath(FillMode.Winding);
        string[] t = d.Replace(",", " ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        PointF at = P(0, 0);
        char op = ' ';
        int i = 0;
        PointF Next() { float x = float.Parse(t[i++], CultureInfo.InvariantCulture), y = float.Parse(t[i++], CultureInfo.InvariantCulture); return P(mirror ? -x : x, y); }
        while (i < t.Length)
        {
            if (char.IsLetter(t[i][0])) op = t[i++][0];
            if (op == 'Z') { path.CloseFigure(); continue; }
            if (op == 'M') { path.StartFigure(); at = Next(); op = 'L'; continue; }
            if (op == 'L') { PointF b = Next(); path.AddLine(at, b); at = b; }
            else if (op == 'C') { PointF a = Next(), b = Next(), c = Next(); path.AddBezier(at, a, b, c); at = c; }
            else if (op == 'Q') { PointF q = Next(), c = Next(); path.AddBezier(at, P(at.X + (q.X - at.X) * 2 / 3, at.Y + (q.Y - at.Y) * 2 / 3), P(c.X + (q.X - c.X) * 2 / 3, c.Y + (q.Y - c.Y) * 2 / 3), c); at = c; }
            else throw new FormatException("Path letter " + op + " in " + d);
        }
        return path;
    }

    static Color Shadow(Color c) => Mix(c, C(28, 22, 58), 0.30f);

    /// <summary>A flat colour with one hard-edged shadow and an inked border. Shadow and light are clipped to the shape.</summary>
    static void Cel(Graphics g, string d, Color c, string shade = null, string light = null, float ink = 0.75f, bool mirror = false, Color? foot = null)
    {
        using (GraphicsPath p = Shape(d, mirror))
        {
            using (var b = new SolidBrush(c)) g.FillPath(b, p);
            if (foot is Color dye) // cloth dipped in a second colour from the bottom up
            {
                RectangleF box = p.GetBounds();
                box.Inflate(1, 1);
                using (var b = new LinearGradientBrush(box, Color.FromArgb(0, dye), dye, 90f) { WrapMode = WrapMode.TileFlipXY }) { b.SetBlendTriangularShape(1, 1); g.FillPath(b, p); }
            }
            GraphicsState st = g.Save();
            g.SetClip(p, CombineMode.Intersect);
            if (shade != null) using (GraphicsPath s = Shape(shade, mirror)) using (var b = new SolidBrush(foot == null ? Shadow(c) : Color.FromArgb(82, 24, 18, 52))) g.FillPath(b, s);
            if (light != null) using (GraphicsPath s = Shape(light, mirror)) using (var b = new SolidBrush(foot == null ? Light(c, 0.34f) : Color.FromArgb(76, 255, 244, 220))) g.FillPath(b, s);
            g.Restore(st);
            if (ink > 0) using (var pen = new Pen(pieces != null ? Mix(Ink, Dark(c, 0.6f), 0.35f) : Ink, pieces != null ? ink * 0.42f : ink) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
        }
    }

    static List<PointF> Curve(PointF[] p, int per = 12)
    {
        var o = new List<PointF>();
        for (int i = 0; i + 1 < p.Length; i++)
        {
            PointF a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)];
            for (int k = 0; k < per; k++)
            {
                float t = k / (float)per, t2 = t * t, t3 = t2 * t;
                float At(float w, float x, float y, float z) => 0.5f * (2 * x + (y - w) * t + (2 * w - 5 * x + 4 * y - z) * t2 + (3 * x - w - 3 * y + z) * t3);
                o.Add(P(At(a.X, b.X, c.X, d.X), At(a.Y, b.Y, c.Y, d.Y)));
            }
        }
        o.Add(p[p.Length - 1]);
        return o;
    }

    /// <summary>A strip along a curve. left and right give the half widths for each point along it, from 0 to 1.</summary>
    static void Ribbon(Graphics g, Color c, List<PointF> s, Func<float, float> left, Func<float, float> right, float from = 0, float to = 1)
    {
        var l = new List<PointF>();
        var r = new List<PointF>();
        int n = s.Count - 1;
        for (int i = (int)(from * n); i <= (int)(to * n); i++)
        {
            PointF a = s[Math.Max(0, i - 1)], b = s[Math.Min(n, i + 1)];
            float dx = b.X - a.X, dy = b.Y - a.Y, len = Math.Max(1e-4f, (float)Math.Sqrt(dx * dx + dy * dy)), t = i / (float)n;
            l.Add(P(s[i].X + dy / len * left(t), s[i].Y - dx / len * left(t)));
            r.Add(P(s[i].X - dy / len * right(t), s[i].Y + dx / len * right(t)));
        }
        r.Reverse();
        l.AddRange(r);
        using (var b = new SolidBrush(c)) g.FillPolygon(b, l.ToArray(), FillMode.Winding);
    }

    /// <summary>One brush stroke: thin where it starts and ends.</summary>
    static void Stroke(Graphics g, Color c, float w, params PointF[] pts)
    {
        float W(float t) => w / 2 * (0.22f + 0.78f * (float)Math.Pow(Math.Sin(Math.PI * Math.Min(0.995f, Math.Max(0.005f, t))), 0.7));
        Ribbon(g, c, Curve(pts), W, W);
    }

    /// <summary>One lock of hair from root to tip, darker along one side, with a short shine near the root.</summary>
    static void Lock(Graphics g, Color c, float w, params PointF[] pts)
    {
        List<PointF> s = Curve(pts);
        float W(float t) => w / 2 * (t < 0.35f ? 0.55f + 0.45f * t / 0.35f : (float)Math.Pow(Math.Max(0, 1 - (t - 0.35f) / 0.65f), 0.95));
        float rim = pieces != null ? 0.18f : 0.42f; // people stand next to a painting, so their lines are finer than the scenery's
        Ribbon(g, Ink, s, t => W(t) + rim, t => W(t) + rim);
        Ribbon(g, c, s, W, W);
        Ribbon(g, Shadow(Dark(c, 0.12f)), s, t => -0.1f * W(t), W);
        if (w > 2) Ribbon(g, Mix(c, C(150, 160, 200), 0.42f), s, t => W(t) * 0.66f, t => -W(t) * 0.34f, 0.16f, 0.42f);
    }
}
