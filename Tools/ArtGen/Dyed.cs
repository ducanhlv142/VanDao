using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

/// <summary>
/// Makes the whole cast out of the one painted wanderer: cloth, cord, sash, hair and skin are dyed, the body is reshaped row by row,
/// hair is cut to length and the face is altered. Colours, build and the extra layers come from the same garb and face descriptions as before.
/// </summary>
static partial class ArtGen
{
    static readonly Dictionary<string, Garb> garbs = new Dictionary<string, Garb>();
    static readonly Dictionary<string, FaceLook> faces = new Dictionary<string, FaceLook>();

    static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
    static float Ease(float a, float b, float v) { float t = Clamp01((v - a) / (b - a)); return t * t * (3 - 2 * t); }

    /// <summary>A copy with room around it, optionally stretched downwards from the joint.</summary>
    static Piece Roomy(Piece p, float side, float up, float down, float tall = 1)
    {
        float s = p.Ppu / FigurePpu;
        int l = (int)(side * s), t = (int)(up * s);
        var b = new Bitmap(p.Picture.Width + 2 * l, (int)(p.Picture.Height * tall) + t + (int)(down * s), PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(p.Picture, new RectangleF(l, t, p.Picture.Width, p.Picture.Height * tall), new RectangleF(0, 0, p.Picture.Width, p.Picture.Height), GraphicsUnit.Pixel);
        }
        return new Piece { Picture = b, PivotX = p.PivotX + l, PivotY = p.PivotY * tall + t, Ppu = p.Ppu };
    }

    /// <summary>Changes every visible dot; x and y are figure pixels from the joint.</summary>
    static Piece Each(Piece p, Func<float, float, Color, Color> change)
    {
        float s = p.Ppu / FigurePpu;
        for (int y = 0; y < p.Picture.Height; y++)
            for (int x = 0; x < p.Picture.Width; x++)
            {
                Color c = p.Picture.GetPixel(x, y);
                if (c.A > 0) p.Picture.SetPixel(x, y, change((x + 0.5f - p.PivotX) / s, (y + 0.5f - p.PivotY) / s, c));
            }
        return p;
    }

    static Piece Reshape(Piece p, Func<float, float, float> width)
    {
        float s = p.Ppu / FigurePpu;
        Warp(p.Picture, p.PivotX, (x, y) => width(x / s, (y - p.PivotY) / s));
        return p;
    }

    /// <summary>Extra layers drawn by code, with the same ink edge as everything else.</summary>
    static Piece Over(Piece p, Action<Graphics> draw, bool onlyOnTop = false)
    {
        if (draw == null) return p;
        float s = p.Ppu / FigurePpu;
        using (var b = new Bitmap(p.Picture.Width, p.Picture.Height, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(p.PivotX, p.PivotY);
                g.ScaleTransform(s, s);
                draw(g);
            }
            Finish(b, 0.16f * s, 0.5f, 91);
            Aged(b, s);
            if (onlyOnTop)
                for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) { Color c = b.GetPixel(x, y); if (c.A > 0) b.SetPixel(x, y, Color.FromArgb(c.A * p.Picture.GetPixel(x, y).A / 255, c)); }
            using (Graphics g = Graphics.FromImage(p.Picture)) g.DrawImage(b, new Rectangle(0, 0, b.Width, b.Height), new Rectangle(0, 0, b.Width, b.Height), GraphicsUnit.Pixel);
        }
        return p;
    }

    /// <summary>Takes the poster look off flat shapes: quieter colour, threads and stains.</summary>
    static void Aged(Bitmap b, float s)
    {
        for (int y = 0; y < b.Height; y++)
            for (int x = 0; x < b.Width; x++)
            {
                Color c = b.GetPixel(x, y);
                if (c.A == 0) continue;
                float fx = x / s, fy = y / s, l = (c.R + c.G + c.B) / 3f;
                float k = 0.8f * (0.8f + 0.26f * Smooth(fx * 3.4f, fy * 1.1f, 31) + 0.2f * Smooth(fx * 0.35f, fy * 0.35f, 37) + 0.1f * (Noise(x, y, 41) - 0.5f));
                int One(int v) => (int)Math.Max(0, Math.Min(255, (v + (l - v) * 0.22f) * k));
                b.SetPixel(x, y, Color.FromArgb(c.A, One(c.R), One(c.G), One(c.B)));
            }
    }

    /// <summary>The colour at the brightness the painting had there, keeping a little of the painted hue so wear and stitches survive.</summary>
    static Color Dye(Color c, Color to, float middle, float keep = 0.22f)
    {
        float l = (c.R + c.G + c.B) / 3f, m = (to.R + to.G + to.B) / 3f, k = (float)Math.Pow(l / middle, 0.85) * 0.8f;
        // quieter than the plain swatch, and bright cloth rolls off instead of burning out
        int One(int target, int own) { float v = (target + (m - target) * 0.24f + (own - l) * keep) * k; return (int)Math.Max(0, Math.Min(250, v < 170 ? v : 170 + 80 * (1 - (float)Math.Exp((170 - v) / 80)))); }
        return Color.FromArgb(c.A, One(to.R, c.R), One(to.G, c.G), One(to.B, c.B));
    }

    static bool RedInk(Color c) => c.R > 62 && c.G < c.R * 0.66f && c.B < c.R * 0.72f;
    static bool SkinInk(Color c) => c.R > 105 && c.R > c.G + 14 && c.G >= c.B - 2 && c.G > c.R * 0.62f;

    static Color Cloth(Color c, Garb d, float middle, bool sash, bool wraps)
    {
        float l = (c.R + c.G + c.B) / 3f;
        Color cloth = sash ? Dye(c, d.Sash, 58, 0.1f) : wraps ? Dye(c, d.Leather, 62, 0.1f) : Dye(c, d.Coat, middle);
        if (l > 132) cloth = Mix(cloth, Dye(c, d.Shirt, 205), Ease(132, 176, l)); // soft, so a worn spot never turns into speckles
        float red = c.R < 60 ? 0 : Ease(1.35f, 1.6f, c.R / Math.Max(1f, Math.Max(c.G, c.B)));
        return red > 0 ? Mix(cloth, Dye(c, d.Cord, 100, 0.1f), red) : cloth;
    }

    static void Person(string body, float pitch = 1)
    {
        Garb d = garbs[body];
        // bust, waist and hip ride on the same rows whatever the picture
        float Girth(float y) => y < -22 ? 1 + (d.Bust - 1) * Ease(-34, -22, y) : y < -5 ? d.Bust + (d.Waist - d.Bust) * Ease(-22, -5, y) : d.Waist + (d.Hip - d.Waist) * Ease(-5, 8, y);
        float Front(float x, float y) => d.Broad * Girth(y);
        float Below(float x, float y) => d.Broad * (d.Waist + (d.Hip - d.Waist) * Ease(-2, 9, y));
        float Side(float x, float y)
        {
            float w = 1 + (d.Waist - 1) * Ease(-22, -5, y);
            if (x > 0) return w * (1 + 1.5f * Math.Max(0, d.Bust - 1) * Ease(-32, -23, y) * (1 - Ease(-21, -11, y)));
            return w * (1 + (d.Hip - d.Waist) * Ease(-5, 8, y));
        }
        foreach (string view in new[] { "front", "back", "side" })
        {
            float middle = view == "back" ? 76 : 96;
            Piece t = Reshape(Roomy(pieces["p_torso_" + view], 5, 2, 12), view == "side" ? Side : new Func<float, float, float>(Front));
            float belt = view == "front" ? -6.6f : -8.5f;
            Each(t, (x, y, c) => Cloth(c, d, middle, y > belt && y < 2.4f && (view != "side" || y < 1.4f), false));
            if (view == "front") Under(t, Each(Roomy(pieces["p_head_front"], 1, 1, 1), (x, y, c) => y < 14 || Math.Abs(x) > 3.6f ? Color.Transparent : Color.FromArgb(c.A, Dark(Tan(c, d.Skin), 0.06f))), -55.1f);
            pieces[body + "_torso_" + view] = Over(t, view == "front" ? d.Chest : view == "back" ? d.Back : d.Flank);
            float tall = Math.Max(0.66f, Math.Min(1.1f, d.Length / 1.08f));
            float lit = 96;
            Piece k = Reshape(Roomy(pieces["p_skirt_" + view], 6, 2, 3, tall), view == "side" ? Side : new Func<float, float, float>(Below));
            Each(k, (x, y, c) => Fade(Cloth(c, d, lit, false, false), d.Hem, Ease(16, 46, y) * 0.55f));
            pieces[body + "_skirt_" + view] = Over(k, view == "front" ? d.Front : view == "back" ? d.Behind : null, true);
        }
        float reach = Math.Max(0.66f, Math.Min(1.1f, d.Length / 1.08f));
        pieces[body + "_skirt_far"] = Each(Reshape(Roomy(pieces["p_skirt_far"], 6, 2, 3, reach), Side), (x, y, c) => Fade(Dye(Dark(c, 0.2f), d.Coat, 96), d.Hem, Ease(16, 46, y) * 0.55f));
        foreach (string view in new[] { "", "_front" })
        {
            Piece arm = Reshape(Roomy(pieces["p_arm" + view], 5, 2, 2), (x, y) => (float)Math.Sqrt(d.Broad) * (faces[body].Woman ? 0.82f : 0.94f) * (d.Wide ? 1 + 0.32f * Ease(4, 20, y) * (1 - Ease(25, 29, y)) : 1));
            Each(arm, (x, y, c) => Cloth(c, d, 96, false, y > 25.5f && c.B - c.R < 16));
            pieces[body + "_arm" + view] = Over(arm, body == "duelist" ? d.Shoulder : null); // straw on the arm would swing with it
            pieces[body + "_leg" + view] = Each(Roomy(pieces["p_leg" + view], 1, 1, 1), (x, y, c) => Dye(c, y < 33 ? d.Trousers : d.Leather, y < 33 ? 84 : 70, 0.1f));
        }
        pieces[body + "_hand"] = Each(Roomy(pieces["p_hand"], 1, 1, 1), (x, y, c) => Tan(c, d.Skin));
        foreach (string view in new[] { "front", "back", "side" }) pieces[body + "_boot_" + view] = Each(Roomy(pieces["p_boot_" + view], 1, 1, 1), (x, y, c) => Dye(c, Dark(d.Leather, 0.15f), 62, 0.1f));
        pieces.Remove(body + "_drape");
        foreach (string view in new[] { "_head_front", "_head_side", "_head_back", "_head_front_shut", "_head_side_shut" }) pieces.Remove(body + view);
    }

    static Color Fade(Color c, Color hem, float t) { float l = (c.R + c.G + c.B) / 3f; return Mix(c, Color.FromArgb(c.A, Dye(Color.FromArgb(c.A, (int)l, (int)l, (int)l), hem, 86, 0)), t); }

    static Color Tan(Color c, Color skin)
    {
        const float r = 214, g = 174, b = 150; // the skin he was painted with
        return Color.FromArgb(c.A, (int)Math.Min(255, c.R * skin.R / r * 0.97f), (int)Math.Min(255, c.G * skin.G / g * 0.95f), (int)Math.Min(255, c.B * skin.B / b * 0.95f));
    }

    /// <summary>A head with its hair. Reach is how much of the long hair is left; band ties it.</summary>
    static void Hairdo(string name, string face, Color hair, float reach, bool bun, Color band, Action<Graphics, string> wear = null)
    {
        FaceLook f = faces[face];
        Color Ink(Color c) => c.B > c.R + 14 && c.B > 60 ? Dye(c, band, 82, 0.1f) : Dye(c, hair, 52, 0.15f);
        float Ragged(float x) => 2.6f * (float)Math.Sin(x * 1.9f) + 1.8f * (float)Math.Sin(x * 4.3f + 1);

        // front: the bare head is altered first, then the fringe goes on top
        foreach (string eyes in new[] { "", "_shut" })
        {
            Piece h = Each(Roomy(pieces["p_head_front" + eyes], 8, 10, 24), (x, y, c) =>
            {
                float ax = Math.Abs(x), jaw = 16.6f - x * x * 0.2f;
                if (y > jaw) c = Color.FromArgb((int)(c.A * Clamp01((Math.Min(3.7f, 0.6f + 0.42f * (22 - y)) - ax) / 0.5f)), c); // below the jaw only what shows inside the collar
                Color made = Tan(c, f.Skin);
                if (f.Woman)
                {
                    float lip = Clamp01(1.25f - (x * x / 4.6f + (y - 12.7f) * (y - 12.7f) / 0.8f));
                    if (lip > 0) made = Mix(made, Color.FromArgb(c.A, (int)(c.R * 0.94f), (int)(c.G * 0.6f), (int)(c.B * 0.64f)), lip * 0.8f);
                    float blush = 0.16f * Clamp01(1 - ((ax - 3.6f) * (ax - 3.6f) / 2.4f + (y - 9.6f) * (y - 9.6f) / 1.8f));
                    made = Mix(made, Color.FromArgb(c.A, 214, 120, 108), blush);
                }
                if (f.Stubble && y > 9.8f && !(ax < 2.4f && y < 13.4f)) made = Mix(made, Color.FromArgb(c.A, hair), 0.26f * Ease(9.8f, 12, y) * (1 - Ease(jaw - 0.3f, jaw + 0.3f, y)) * (0.6f + 0.8f * Noise((int)(x * 9), (int)(y * 5), 7)));
                return made;
            });
            foreach (int half in new[] { -1, 1 })
            {
                Stretch(h, half * 3.05f, 5.4f, 2.6f, 0.75f, 1, f.Woman ? 0.62f : 0.8f + 0.2f * f.BrowW);
                if (eyes == "") Stretch(h, half * 3.05f, 6.95f, 2.4f, 1.3f, f.Woman ? 1.08f : 1, (f.Woman ? 1.4f : 1.05f) * (0.55f + 0.45f * f.Open));
            }
            if (f.Woman) { Stretch(h, 0, 11, 2.2f, 2.2f, 0.86f, 1); Reshape(h, (x, y) => 1 - 0.12f * Ease(8.5f, 13, y) * (1 - Ease(15.5f, 19, y))); }
            else if (f.Jaw > 0.5f) Reshape(h, (x, y) => 1 + 0.07f * f.Jaw * Ease(7, 12, y) * (1 - Ease(15, 18, y)));
            Detail(h, f, hair, true);
            Piece fringe = Each(Roomy(pieces["hair_p_front"], 1, 1, 1), (x, y, c) => reach < 0.9f ? Color.FromArgb((int)(c.A * Clamp01((11 + 22 * reach + Ragged(x) * 0.6f - y) / 1.2f)), Ink(c)) : Ink(c));
            Lay(h, Crumbs(fringe), 0, 0);
            pieces[name + "_head_front" + eyes] = Over(h, g => wear?.Invoke(g, "front"));
        }

        Piece e = Each(Roomy(pieces["p_head_side"], 2, 2, 2), (x, y, c) =>
        {
            Color made = SkinInk(c) || c.R > 60 && c.R > c.B + 12 ? Tan(c, f.Skin) : c;
            if (f.Stubble && y > 9 && x > 1) made = Mix(made, Color.FromArgb(c.A, hair), 0.24f * Ease(9, 12, y) * (0.6f + 0.8f * Noise((int)(x * 9), (int)(y * 5), 7)));
            if (f.Woman && x > 7.2f && y > 10.4f && y < 12.8f) made = Mix(made, Color.FromArgb(c.A, (int)(c.R * 0.96f), (int)(c.G * 0.66f), (int)(c.B * 0.7f)), 0.7f);
            return made;
        });
        Detail(e, f, hair, false);
        pieces[name + "_head_side_shut"] = Shut(e, f);
        pieces[name + "_head_side"] = e;
        pieces["hair_" + name + "_side"] = Over(Each(Roomy(pieces["hair_p_side"], 10, 10, 2), (x, y, c) => Ink(c)), g => wear?.Invoke(g, "side"));

        // the cap is the top of the same picture as the long hair, moving with the head
        pieces["hair_" + name + "_cap"] = Over(Each(Roomy(pieces["hair_p_cap"], 10, 10, 2), (x, y, c) => y < -3.6f && !bun ? Color.Transparent : Color.FromArgb((int)(c.A * Clamp01((13 + Ragged(x) * 0.5f - y) / 4)), Ink(c))), g => wear?.Invoke(g, "back"));
        Piece Cropped(Piece p) => Each(Roomy(p, 1, 1, 1), (x, y, c) => reach < 1 ? Color.FromArgb((int)(c.A * Clamp01((12 + 48 * reach + Ragged(x) - y) / 1.1f)), Ink(c)) : Ink(c));
        Piece full = Crumbs(Cropped(pieces["hair_p_long"]));
        if (!bun) Each(full, (x, y, c) => y < 3 ? Color.Transparent : c);
        pieces["hair_" + name + "_long"] = full;
        Piece side = Crumbs(Cropped(pieces["hair_p_long_side"]));
        if (!bun) Each(side, (x, y, c) => y < 0 ? Color.Transparent : c);
        pieces["hair_" + name + "_long_side"] = side;
        foreach (string old in new[] { "_front", "_tail", "_knot" }) pieces.Remove("hair_" + name + old);
    }

    static void Detail(Piece p, FaceLook f, Color hair, bool front)
    {
        float s = p.Ppu / FigurePpu;
        using (Graphics g = Graphics.FromImage(p.Picture))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(p.PivotX, p.PivotY);
            g.ScaleTransform(s, s);
            if (f.Scar)
            {
                PointF a = front ? P(3.6f, 8.6f) : P(3.8f, 7.4f), b = front ? P(2.7f, 11.6f) : P(5.2f, 10.6f);
                Line(g, Color.FromArgb(200, 150, 84, 74), 0.5f, a, b);
                Line(g, Color.FromArgb(150, 244, 206, 182), 0.2f, P(a.X + 0.25f, a.Y), P(b.X + 0.25f, b.Y));
            }
            if (f.Beard)
            {
                var r = new Random(5);
                for (int i = 0; i < 210; i++)
                {
                    float t = (float)r.NextDouble(), u = (float)r.NextDouble();
                    float x = front ? (t - 0.5f) * 7.4f : 2.6f + t * 5.6f, y = front ? 16 - x * x * 0.24f - u * 1.7f : 14.2f - u * 1.6f - (t < 0.5f ? (0.5f - t) * 5 : 0);
                    Line(g, Color.FromArgb(120, Mix(hair, C(90, 78, 76), u * 0.35f)), 0.13f, P(x, y), P(x + (front ? x * 0.05f : 0.2f), y + 1.1f));
                }
                if (front) foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 14; i++) Line(g, Color.FromArgb(120, hair), 0.14f, P(e * (0.2f + i * 0.13f), 11.3f + i * 0.02f), P(e * (0.5f + i * 0.15f), 11.9f + i * 0.05f));
            }
            if (f.Freckles) foreach (var q in front ? new[] { P(-3.4f, 9), P(-2.6f, 9.4f), P(-4, 9.6f), P(3.4f, 9), P(2.6f, 9.4f), P(4, 9.6f) } : new[] { P(5, 8.4f), P(5.8f, 8.8f), P(5.2f, 9.2f) }) Oval(g, Color.FromArgb(130, 160, 100, 78), q.X, q.Y, 0.17f, 0.17f);
        }
    }

    /// <summary>The same profile with the lid down.</summary>
    static Piece Shut(Piece open, FaceLook f)
    {
        Piece p = Roomy(open, 0, 0, 0);
        float s = p.Ppu / FigurePpu;
        using (Graphics g = Graphics.FromImage(p.Picture))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(p.PivotX, p.PivotY);
            g.ScaleTransform(s, s);
            Oval(g, Tan(C(208, 164, 138), f.Skin), 7.3f, 6.1f, 1.25f, 0.85f);
            Stroke(g, C(46, 32, 34), 0.34f, P(6.05f, 6.2f), P(7.3f, 6.85f), P(8.55f, 6.2f));
        }
        return p;
    }

    /// <summary>Drops the loose tips a haircut leaves in the air.</summary>
    static Piece Crumbs(Piece p)
    {
        int w = p.Picture.Width, h = p.Picture.Height;
        Color[] keep = new Canvas2(p.Picture, 0, 0, w, h).Whole().Dots;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) p.Picture.SetPixel(x, y, keep[y * w + x]);
        return p;
    }

    /// <summary>Puts one piece over another, joint on joint plus an offset.</summary>
    static void Lay(Piece onto, Piece what, float x, float y)
    {
        float s = onto.Ppu / FigurePpu;
        using (Graphics g = Graphics.FromImage(onto.Picture)) g.DrawImage(what.Picture, new RectangleF(onto.PivotX - what.PivotX + x * s, onto.PivotY - what.PivotY + y * s, what.Picture.Width, what.Picture.Height), new RectangleF(0, 0, what.Picture.Width, what.Picture.Height), GraphicsUnit.Pixel);
    }

    static void Under(Piece top, Piece what, float y)
    {
        var over = new Piece { Picture = (Bitmap)top.Picture.Clone(), PivotX = top.PivotX, PivotY = top.PivotY, Ppu = top.Ppu };
        using (Graphics g = Graphics.FromImage(top.Picture)) g.Clear(Color.Transparent);
        Lay(top, what, 0, y);
        Lay(top, over, 0, 0);
    }

    /// <summary>Makes one feature of a face larger or smaller, fading out towards the edge of an oval.</summary>
    static void Stretch(Piece p, float cx, float cy, float rx, float ry, float wide, float high)
    {
        float s = p.Ppu / FigurePpu;
        using (var old = (Bitmap)p.Picture.Clone())
            for (int y = 1; y < old.Height - 2; y++)
                for (int x = 1; x < old.Width - 2; x++)
                {
                    float u = (x - p.PivotX) / s - cx, v = (y - p.PivotY) / s - cy, q = (u * u) / (rx * rx) + (v * v) / (ry * ry);
                    if (q >= 1) continue;
                    float k = (1 - q) * (1 - q) * (1 + 2 * q);
                    float fx = p.PivotX + (cx + u / (1 + (wide - 1) * k)) * s, fy = p.PivotY + (cy + v / (1 + (high - 1) * k)) * s;
                    int ix = Math.Max(0, Math.Min(old.Width - 2, (int)fx)), iy = Math.Max(0, Math.Min(old.Height - 2, (int)fy));
                    p.Picture.SetPixel(x, y, Mix(Mix(old.GetPixel(ix, iy), old.GetPixel(ix + 1, iy), Clamp01(fx - ix)), Mix(old.GetPixel(ix, iy + 1), old.GetPixel(ix + 1, iy + 1), Clamp01(fx - ix)), Clamp01(fy - iy)));
                }
    }

    /// <summary>Everybody, from the paintings in Source. Runs after the garbs and faces have been described.</summary>
    static void Paint(string folder)
    {
        Wanderer(folder);
        Color grey = C(92, 90, 100), dark = C(50, 42, 46), brown = C(86, 60, 48), black = C(42, 38, 44), rust = C(56, 40, 42);
        foreach (string body in new[] { "player_short", "player_wide", "duelist", "ferryman", "fisher", "herbalist", "porter" }) Person(body);
        Hairdo("loose", "player_short", C(48, 46, 54), 1, true, C(84, 92, 136));
        Hairdo("topknot", "player_short", C(48, 46, 54), 0.12f, true, RedCord);
        Hairdo("duelist", "duelist", rust, 0.5f, true, C(214, 212, 204));
        Hairdo("ferryman", "ferryman", grey, 0.8f, false, grey);
        Hairdo("herbalist", "herbalist", brown, 0.7f, true, C(122, 164, 96));
        Hairdo("porter", "porter", black, 0.05f, true, C(178, 74, 58));
        Color scarf = C(178, 98, 72);
        Hairdo("fisher", "fisher", dark, 0.3f, false, dark, (g, view) =>
        {
            g.TranslateTransform(0, view == "side" ? 7.6f : 8.2f);
            g.ScaleTransform(view == "side" ? 0.8f : 0.74f, 0.74f);
            if (view == "front") Cel(g, "M 0 -17.6 C 8 -17.6 12 -12.4 11.6 1.5 C 9.6 -4 6 -8.4 0 -8.8 C -6 -8.4 -9.6 -4 -11.6 1.5 C -12 -12.4 -8 -17.6 0 -17.6 Z", scarf, "M 13 -16 C 10 -12 8.4 -8 8 -4 L 13 3 Z M -11 -6 C -6 -11 0 -12.4 6 -12 C 0 -11.4 -6 -9.6 -10.6 -3.6 Z M -8 -12 C -3 -15 2 -15.6 7 -14.4 C 2 -14.8 -3 -13.8 -8 -11 Z");
            else if (view == "side") { Lock(g, scarf, 3.4f, P(-11, 1), P(-14.5f, 5), P(-14, 11), P(-17, 16)); Lock(g, scarf, 3, P(-11, 1), P(-12, 7), P(-10.6f, 12), P(-12, 17)); Cel(g, "M 1 -17.4 C 7 -17.4 10.6 -13 10 -7.4 C 5 -10 0 -8 -4 -1 C -6 3 -9 5.6 -11 4 C -13 0 -13.6 -6 -11.6 -11.4 C -9 -15.8 -4 -17.6 1 -17.4 Z", scarf, "M -14 -6 C -8 -4 -4 -6 0 -10 L -4 0 L -10 8 L -14 6 Z", null); }
            else Cel(g, "M 0 -17.6 C 8 -17.8 12 -12 11.6 -4 C 10 2 5 5 0 5.6 C -5 5 -10 2 -11.6 -4 C -12 -12 -8 -17.8 0 -17.6 Z", scarf, "M 13 -14 C 9 -8 9 0 2 6 L 13 6 Z");
            foreach (var q in new[] { P(-6, -11.4f), P(-1.6f, -13.4f), P(3.4f, -13), P(7.4f, -9.6f) }) Oval(g, C(214, 170, 130), q.X, q.Y, 0.5f, 0.5f);
        });
        Healer(folder);
        pieces["sword"] = pieces["p_sword"];
        pieces["scabbard"] = pieces["p_scabbard"];
        pieces["hat"].Ppu *= 1.2f;
        pieces["hat"].PivotY -= 10.5f * pieces["hat"].Ppu / FigurePpu; // the painted crown sits lower than the drawn one did
        foreach (string name in new List<string>(pieces.Keys)) if (name.StartsWith("p_") || name.StartsWith("hair_p_")) pieces.Remove(name);
    }
}
