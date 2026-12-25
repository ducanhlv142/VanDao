using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

/// <summary>The bar at the bottom of the screen: two glass globes, the slot plate and one picture per skill. Drawn on a square from -50 to 50, y down.</summary>
static partial class ArtGen
{
    static readonly Color Pale = C(238, 246, 250), Jade = C(92, 206, 186), Ember = C(236, 132, 66), Sun = C(250, 208, 116), Night = C(20, 24, 40);

    static Color A(int alpha, Color c) => Color.FromArgb(alpha, c);

    static void Ui(string name, int size, Action<Graphics> draw)
    {
        using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(size / 100f, size / 100f);
                g.TranslateTransform(50, 50);
                draw(g);
            }
            Save(bmp, name, 0.5f, 0.5f, 100, "ui");
        }
    }

    static GraphicsPath Square(float half, float round)
    {
        var p = new GraphicsPath();
        float d = 2 * round;
        p.AddArc(-half, -half, d, d, 180, 90);
        p.AddArc(half - d, -half, d, d, 270, 90);
        p.AddArc(half - d, half - d, d, d, 0, 90);
        p.AddArc(-half, half - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static void Halo(Graphics g, Color middle, float x, float y, float r)
    {
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(x - r, y - r, 2 * r, 2 * r);
            using (var b = new PathGradientBrush(p) { CenterColor = middle, SurroundColors = new[] { A(0, middle) } }) g.FillPath(b, p);
        }
    }

    /// <summary>A stroke along part of an ellipse, in degrees from the right, clockwise.</summary>
    static void Sweep(Graphics g, Color c, float w, float x, float y, float rx, float ry, float from, float to, float tilt = 0)
    {
        var pts = new List<PointF>();
        double t = tilt * Math.PI / 180;
        for (int i = 0; i <= 14; i++)
        {
            double a = (from + (to - from) * i / 14) * Math.PI / 180, px = Math.Cos(a) * rx, py = Math.Sin(a) * ry;
            pts.Add(P(x + (float)(px * Math.Cos(t) - py * Math.Sin(t)), y + (float)(px * Math.Sin(t) + py * Math.Cos(t))));
        }
        Stroke(g, c, w, pts.ToArray());
    }

    static void Blade(Graphics g, float x, float y, float degrees, float scale)
    {
        GraphicsState st = g.Save();
        g.TranslateTransform(x, y);
        g.RotateTransform(degrees);
        g.ScaleTransform(scale, scale);
        Poly(g, Ink, P(-15, -4.6f), P(24, -4), P(37, 0), P(24, 4), P(-15, 4.6f));
        Poly(g, Pale, P(-14, -3), P(23, -2.6f), P(33, 0), P(-14, 0));
        Poly(g, C(150, 182, 200), P(-14, 0), P(33, 0), P(23, 2.6f), P(-14, 3));
        Line(g, Ink, 7, P(-15, -8), P(-15, 8));
        Line(g, Gold, 4.4f, P(-15, -8), P(-15, 8));
        Line(g, Ink, 6.4f, P(-18, 0), P(-29, 0));
        Line(g, C(126, 58, 52), 4, P(-18, 0), P(-29, 0));
        Oval(g, Gold, -31, 0, 3, 3);
        g.Restore(st);
    }

    static void Icon(string name, Color glow, Action<Graphics> draw) => Ui("icon_" + name, 192, g =>
    {
        using (GraphicsPath p = Square(49, 7))
        {
            using (var b = new LinearGradientBrush(new RectangleF(-50, -51, 100, 102), Mix(Night, glow, 0.30f), Mix(Night, glow, 0.06f), 90f)) g.FillPath(b, p);
            g.SetClip(p);
            Halo(g, A(150, glow), 0, -2, 52);
            for (int i = 0; i < 5; i++) Sweep(g, A(26, Pale), 5, -20 + i * 12, 30 - i * 17, 46, 7, 190, 350, -14); // dry brush on the paper behind
            draw(g);
            g.ResetClip();
        }
    });

    /// <summary>A cross-legged figure in one ink shape with a lit edge.</summary>
    static void Sitter(Graphics g, Color rim)
    {
        const string Body = "M -30 32 C -30 22 -16 20 -13 12 C -13 0 -10 -7 0 -7 C 10 -7 13 0 13 12 C 16 20 30 22 30 32 C 18 39 -18 39 -30 32 Z";
        Oval(g, rim, 0, -17, 9.4f, 10.4f);
        Oval(g, rim, 0, -28.5f, 4.6f, 4.4f);
        using (GraphicsPath p = Shape(Body)) using (var pen = new Pen(rim, 3.4f) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
        using (GraphicsPath p = Shape(Body)) using (var b = new SolidBrush(C(30, 32, 50))) g.FillPath(b, p);
        Oval(g, C(30, 32, 50), 0, -17, 7.8f, 8.8f);
        Oval(g, C(30, 32, 50), 0, -28.5f, 3.2f, 3);
        Stroke(g, A(170, rim), 2, P(-9, 4), P(-3, 13), P(0, 24));
        Stroke(g, A(170, rim), 2, P(9, 4), P(3, 13), P(0, 24));
    }

    static void HudArt()
    {
        Icon("slash", C(120, 160, 196), g =>
        {
            Sweep(g, A(90, C(150, 200, 226)), 26, -16, 16, 46, 46, -96, 26);
            Sweep(g, Pale, 13, -16, 16, 47, 47, -92, 20);
            Sweep(g, A(200, C(168, 214, 232)), 4, -16, 16, 34, 34, -84, 8);
            Blade(g, -14, 18, -36, 0.92f);
        });
        Icon("returning_wind", Jade, g =>
        {
            Sweep(g, A(110, Jade), 15, 0, 2, 37, 27, 30, 330, -24);
            Sweep(g, C(176, 240, 224), 6, 0, 2, 37, 27, 36, 322, -24);
            Sweep(g, A(170, Pale), 2.6f, 0, 2, 27, 18, 60, 300, -24);
            Poly(g, C(176, 240, 224), P(24, -31), P(42, -20), P(24, -11)); // the way home
            Blade(g, 0, 4, -24, 0.86f);
        });
        Icon("dash", C(110, 128, 200), g =>
        {
            for (int k = 0; k < 3; k++) // the same runner, fainter further back
            {
                float x = 17 - 21 * (2 - k);
                Color c = k == 2 ? Pale : A(70 + 60 * k, C(150, 172, 230));
                Oval(g, c, x + 9, -24, 6.6f, 7);
                Stroke(g, c, 17, P(x + 10, -20), P(x + 1, -4), P(x - 9, 12));
                Stroke(g, c, 8, P(x - 5, 4), P(x + 11, 13), P(x + 5, 33));
                Stroke(g, c, 8, P(x - 6, 6), P(x - 15, 18), P(x - 31, 24));
                Stroke(g, c, 6, P(x + 5, -13), P(x + 17, -5), P(x + 25, -13));
                Stroke(g, c, 6, P(x + 3, -13), P(x - 13, -10), P(x - 22, -18));
            }
            foreach (float y in new[] { -33f, -2f, 36f }) Stroke(g, A(150, Pale), 2.6f, P(-46, y), P(-26, y - 1), P(-6, y));
            Stroke(g, C(214, 84, 70), 4.6f, P(20, -14), P(4, -19), P(-12, -13), P(-26, -20));
        });
        Icon("draw", C(64, 160, 168), g =>
        {
            foreach (int m in new[] { -1, 1 })
            {
                Stroke(g, A(150, Jade), 8, P(m * 40, 40), P(m * 45, 8), P(m * 30, -18), P(m * 12, -36));
                Stroke(g, C(190, 244, 232), 3.2f, P(m * 38, 36), P(m * 40, 8), P(m * 27, -14), P(m * 10, -32));
                Stroke(g, A(190, Pale), 2.4f, P(m * 25, 16), P(m * 28, 0), P(m * 18, -10));
            }
            Halo(g, A(230, Jade), 0, 16, 26);
            Sitter(g, C(150, 232, 216));
            Halo(g, Pale, 0, 21, 10);
        });
        Icon("circuit_edge", Ember, g =>
        {
            Sweep(g, A(120, Ember), 14, -8, 4, 30, 30, 20, 350);
            Sweep(g, Sun, 6, -8, 4, 30, 30, 26, 344);
            foreach (float r in new[] { 0f, 12f }) Sweep(g, r == 0 ? C(255, 238, 200) : A(170, Sun), r == 0 ? 11 : 6, -14 + r, 4, 48, 40, -46, 46);
            Blade(g, -10, 4, 0, 0.72f);
        });
        Icon("circuit_shell", C(70, 120, 196), g =>
        {
            Halo(g, A(170, C(120, 190, 240)), 0, 2, 44);
            Sitter(g, C(150, 206, 244));
            Sweep(g, A(120, C(110, 170, 236)), 13, 0, 8, 41, 44, 160, 380);
            Sweep(g, C(200, 232, 252), 5, 0, 8, 41, 44, 164, 376);
            Sweep(g, A(210, Pale), 3, 0, 40, 41, 7, 0, 180);
        });
        Icon("core", C(214, 150, 60), g =>
        {
            for (int i = 0; i < 12; i++)
            {
                double a = i * Math.PI / 6 + 0.12;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a), far = i % 2 == 0 ? 46 : 36;
                Stroke(g, A(220, Sun), i % 2 == 0 ? 6 : 4, P(c * 20, s * 20), P(c * (far + 20) / 2, s * (far + 20) / 2), P(c * far, s * far));
            }
            Halo(g, A(240, C(255, 226, 150)), 0, 0, 34);
            Oval(g, C(92, 52, 24), 0, 0, 19.5f, 19.5f);
            Oval(g, C(226, 152, 52), 0, 0, 17.6f, 17.6f);
            Halo(g, C(255, 244, 206), -5, -6, 17);
            Sweep(g, A(200, C(140, 74, 30)), 3, 0, 0, 12, 12, 20, 130);
        });

        ArtIcons();

        Ui("slot_plate", 192, g =>
        {
            using (GraphicsPath p = Square(49, 8)) using (var b = new LinearGradientBrush(new RectangleF(-50, -51, 100, 102), C(214, 176, 112), C(112, 84, 52), 90f)) g.FillPath(b, p);
            using (GraphicsPath p = Square(45, 6)) using (var b = new SolidBrush(C(24, 22, 30))) g.FillPath(b, p);
            using (GraphicsPath p = Square(42, 5)) using (var b = new LinearGradientBrush(new RectangleF(-50, -51, 100, 102), C(16, 17, 26), C(38, 38, 52), 90f)) g.FillPath(b, p);
        });
        Ui("slot_shade", 96, g => { using (GraphicsPath p = Square(49, 7)) using (var b = new SolidBrush(Color.White)) g.FillPath(b, p); }); // white: the game gives it its colour
        Ui("slot_glow", 192, g => { for (int i = 0; i < 7; i++) using (GraphicsPath p = Square(41 + i, 6)) using (var pen = new Pen(Color.FromArgb(255 - i * 34, 255, 255, 255), 2)) g.DrawPath(pen, p); });

        Ui("globe_back", 384, g =>
        {
            Oval(g, C(26, 20, 22), 0, 0, 49.5f, 49.5f);
            using (var pen = new Pen(new LinearGradientBrush(new RectangleF(-51, -51, 102, 102), C(224, 186, 120), C(92, 66, 42), 60f), 4.6f)) g.DrawEllipse(pen, -46, -46, 92, 92);
            for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4 + Math.PI / 8; Oval(g, C(236, 204, 142), (float)Math.Cos(a) * 46, (float)Math.Sin(a) * 46, 2.3f, 2.3f); }
            Oval(g, C(12, 13, 22), 0, 0, 43, 43);
        });
        foreach ((string name, Color c) in new[] { ("globe_hp", C(196, 34, 40)), ("globe_qi", C(34, 158, 160)) })
            Ui(name, 384, g =>
            {
                using (var p = new GraphicsPath())
                {
                    p.AddEllipse(-49.5f, -49.5f, 99, 99);
                    using (var b = new LinearGradientBrush(new RectangleF(-50, -51, 100, 102), Light(c, 0.12f), Dark(c, 0.55f), 90f)) g.FillPath(b, p);
                    g.SetClip(p);
                    for (int i = 0; i < 7; i++) Sweep(g, A(44, Light(c, 0.6f)), 7, -14 + i * 7 % 30, -38 + i * 14, 46, 9, 200 - i * 8, 340 + i * 6, i % 2 == 0 ? 10 : -12); // slow currents
                    g.ResetClip();
                }
            });
        Ui("globe_glass", 384, g =>
        {
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(-49.5f, -49.5f, 99, 99);
                using (var b = new PathGradientBrush(p) { CenterColor = A(0, C(8, 8, 18)), SurroundColors = new[] { A(190, C(8, 8, 18)) }, FocusScales = new PointF(0.62f, 0.62f) }) g.FillPath(b, p);
            }
            Halo(g, A(120, Color.White), -17, -26, 17);
            Sweep(g, A(170, Color.White), 4, 0, 0, 41, 41, 205, 262);
            Sweep(g, A(70, Color.White), 3, 0, 0, 42, 42, 30, 70);
        });
        Ui("globe_line", 192, g => { Oval(g, A(150, Color.White), 0, 0, 49, 49); Oval(g, A(90, Color.White), 0, 8, 40, 38); });
    }

    /// <summary>All of it side by side for a person to look at, at about twice the size in the game.</summary>
    static void HudSheet(string file)
    {
        HudArt();
        ItemArt();
        using (var sheet = new Bitmap(1500, 1010))
        using (Graphics g = Graphics.FromImage(sheet))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(C(70, 78, 92));
            void Put(string n, float x, float y, float size) => g.DrawImage(pieces[n].Picture, x, y, size, size);
            int i = 0;
            foreach (string n in new[] { "slash", "returning_wind", "dash", "draw", "circuit_edge", "circuit_shell", "core" })
            {
                Put("slot_plate", 20 + i * 140, 20, 128); Put("icon_" + n, 29 + i * 140, 29, 110);
                Put("slot_plate", 20 + i * 70, 180, 56); Put("icon_" + n, 24 + i * 70, 184, 48);
                i++;
            }
            Put("slot_plate", 1010, 20, 128); Put("slot_glow", 1010, 20, 128);
            i = 0;
            foreach ((string n, float level) in new[] { ("globe_hp", 0.72f), ("globe_qi", 0.4f) })
            {
                float x = 620 + i++ * 190, y = 210, r = 64, up = -r + 2 * r * level, half = (float)Math.Sqrt(r * r - up * up);
                Put("globe_back", x, y, 150);
                g.SetClip(new RectangleF(x, y + 75 - up, 150, 200));
                Put(n, x + 11, y + 11, 128);
                g.ResetClip();
                g.DrawImage(pieces["globe_line"].Picture, x + 75 - half, y + 75 - up - half * 0.1f, 2 * half, half * 0.2f);
                Put("globe_glass", x + 11, y + 11, 128);
            }
            ItemSheet(g, Put);
            i = 0;
            foreach (string n in new[] { "hidden_edge", "shadow_swap", "three_stars", "water", "lightning", "ice_mirror", "reverse", "sink_mountain", "break_gate", "quake_step", "mend_blood" })
            {
                Put("slot_plate", 20 + i * 130, 816, 120); Put("icon_" + n, 28 + i * 130, 824, 104);
                Put("slot_plate", 20 + i * 130, 944, 56); Put("icon_" + n, 24 + i * 130, 948, 48);
                i++;
            }
            sheet.Save(file, ImageFormat.Png);
        }
    }

    /// <summary>One picture for each learned art. Swords are steel and jade, talismans carry a paper strip or its element, the body is earth and red.</summary>
    static void ArtIcons()
    {
        Color deep = C(60, 120, 190), frost = C(206, 238, 252), violet = C(186, 164, 250), clay = C(176, 92, 58), skin = C(228, 176, 138);
        void Slip(Graphics g, float x, float y, float turn, float size, Action marks)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(x, y); g.RotateTransform(turn); g.ScaleTransform(size, size);
            Poly(g, Ink, P(-15, -31), P(15, -31), P(15, 31), P(-15, 31));
            Poly(g, C(240, 214, 140), P(-12.5f, -28.5f), P(12.5f, -28.5f), P(12.5f, 28.5f), P(-12.5f, 28.5f));
            marks();
            g.Restore(st);
        }
        Icon("hidden_edge", C(96, 130, 170), g =>
        {
            Halo(g, A(210, Sun), 4, -4, 24);
            Blade(g, 8, -8, -45, 0.9f);
            Poly(g, Ink, P(-42, 34), P(-34, 42), P(12, -4), P(4, -12)); // the scabbard keeps most of it
            Poly(g, C(70, 54, 60), P(-38, 34), P(-34, 38), P(9, -4), P(4, -8));
            Stroke(g, Gold, 3.4f, P(-26, 18), P(-18, 26)); Stroke(g, Gold, 3.4f, P(-6, -2), P(2, 6));
            Stroke(g, C(255, 246, 216), 3, P(-12, -30), P(6, -12)); Stroke(g, C(255, 246, 216), 3, P(18, 26), P(12, 6));
        });
        Icon("shadow_swap", C(84, 150, 170), g =>
        {
            foreach (int m in new[] { -1, 1 })
            {
                Color c = m < 0 ? Pale : A(130, C(130, 200, 214));
                Oval(g, c, m * 25, -18, 6.6f, 7); Stroke(g, c, 14, P(m * 25, -8), P(m * 25, 8)); Stroke(g, c, 6, P(m * 25 - 4, 10), P(m * 25 - 7, 28)); Stroke(g, c, 6, P(m * 25 + 4, 10), P(m * 25 + 7, 28));
            }
            Sweep(g, Jade, 5, 0, -14, 22, 24, 200, 340); Poly(g, Jade, P(14, -26), P(28, -28), P(24, -14));
            Sweep(g, Jade, 5, 0, 18, 22, 22, 20, 160); Poly(g, Jade, P(-14, 32), P(-28, 34), P(-24, 20));
        });
        Icon("three_stars", C(190, 150, 70), g =>
        {
            Poly(g, A(70, Sun), P(0, -30), P(34, 28), P(-34, 28));
            Stroke(g, Sun, 3.4f, P(0, -26), P(34, 32), P(-34, 32), P(0, -26));
            Blade(g, 0, -28, 90, 0.62f); Blade(g, -32, 20, 90, 0.62f); Blade(g, 32, 20, 90, 0.62f);
        });
        Icon("water", deep, g =>
        {
            for (int k = 0; k < 3; k++)
            {
                Color c = k == 0 ? C(120, 190, 232) : k == 1 ? C(84, 156, 212) : C(196, 232, 250);
                Stroke(g, c, 11 - 3 * k, P(-46, 26 - k * 11), P(-24, 14 - k * 11), P(-2, 26 - k * 11), P(20, 14 - k * 11), P(46, 24 - k * 11));
            }
            Slip(g, 4, -14, 14, 0.78f, () => { Stroke(g, deep, 4, P(0, -22), P(-6, -8), P(6, 4), P(0, 22)); Stroke(g, deep, 3, P(-8, -18), P(8, -18)); });
        });
        Icon("lightning", C(116, 96, 200), g =>
        {
            Sweep(g, A(200, C(70, 66, 110)), 20, 0, -36, 36, 8, 180, 360); Sweep(g, A(200, C(94, 90, 140)), 12, 6, -28, 30, 6, 160, 380);
            Poly(g, Ink, P(6, -32), P(-20, 8), P(-3, 6), P(-12, 42), P(24, -4), P(6, -2), P(20, -32));
            Poly(g, C(252, 244, 206), P(8, -28), P(-13, 4), P(3, 2), P(-6, 32), P(16, -1), P(1, 1), P(16, -28));
            Sweep(g, violet, 3.4f, -8, 40, 30, 6, 0, 360);
        });
        Icon("ice_mirror", C(120, 180, 214), g =>
        {
            for (int k = 0; k < 5; k++)
            {
                float x = -32 + k * 16, top = k % 2 == 0 ? -20 : -36;
                Poly(g, Ink, P(x - 9.5f, 36), P(x - 8, top + 8), P(x, top - 3), P(x + 8, top + 8), P(x + 9.5f, 36));
                Poly(g, frost, P(x - 7, 34), P(x - 6, top + 9), P(x, top), P(x, 34));
                Poly(g, C(136, 192, 226), P(x, 34), P(x, top), P(x + 6, top + 9), P(x + 7, 34));
            }
            Stroke(g, A(220, Color.White), 3, P(-30, 20), P(-8, -6)); Stroke(g, A(220, Color.White), 2.4f, P(8, 18), P(24, 0));
        });
        Icon("reverse", C(128, 96, 176), g =>
        {
            Slip(g, 0, 2, 180, 0.86f, () => { Stroke(g, C(178, 48, 44), 4, P(-6, -20), P(6, -10), P(-6, 0), P(6, 10), P(0, 22)); Stroke(g, C(178, 48, 44), 3, P(-8, -23), P(8, -23)); });
            Sweep(g, violet, 5.6f, 0, 0, 38, 38, -60, 200); Poly(g, violet, P(-42, -26), P(-46, -4), P(-26, -14));
        });
        Icon("sink_mountain", clay, g =>
        {
            Poly(g, C(70, 52, 54), P(-48, 38), P(-20, -26), P(-4, -6), P(14, -40), P(48, 38));
            Poly(g, C(118, 88, 78), P(-48, 38), P(-20, -26), P(-12, 38)); Poly(g, C(118, 88, 78), P(-4, 38), P(14, -40), P(18, 38));
            Halo(g, A(170, Ember), 0, 24, 30);
            Oval(g, skin, 0, 0, 7, 7.6f); Stroke(g, skin, 15, P(0, 11), P(0, 20));
            Stroke(g, skin, 7, P(-5, 24), P(-18, 28), P(-18, 40)); Stroke(g, skin, 7, P(5, 24), P(18, 28), P(18, 40));
            Stroke(g, skin, 6, P(-6, 10), P(-20, 14), P(-14, 2)); Stroke(g, skin, 6, P(6, 10), P(20, 14), P(14, 2));
        });
        Icon("break_gate", C(196, 84, 50), g =>
        {
            for (int k = 0; k < 7; k++) { double a = (-80 + k * 27) * Math.PI / 180; Stroke(g, k % 2 == 0 ? Sun : Ember, 5, P(16 + (float)Math.Cos(a) * 14, (float)Math.Sin(a) * 14), P(16 + (float)Math.Cos(a) * 34, (float)Math.Sin(a) * 38)); }
            Stroke(g, Ink, 25, P(-48, 12), P(-18, 5)); Stroke(g, C(120, 60, 50), 20, P(-48, 12), P(-20, 5));
            Poly(g, Ink, P(-20, -18), P(12, -19), P(20, -10), P(20, 14), P(10, 22), P(-18, 22));
            Poly(g, skin, P(-17, -15), P(11, -16), P(17, -9), P(17, 13), P(9, 19), P(-15, 19));
            for (int k = 0; k < 3; k++) Stroke(g, C(150, 92, 72), 2.4f, P(2, -7 + k * 8.5f), P(16, -7 + k * 8.5f));
        });
        Icon("quake_step", C(150, 104, 60), g =>
        {
            foreach (float r in new[] { 45f, 32f, 19f }) Sweep(g, A((int)(250 - r * 3), Sun), 4, 0, 27, r, r * 0.38f, 0, 360);
            Stroke(g, C(60, 36, 28), 4, P(0, 28), P(-14, 34), P(-22, 46)); Stroke(g, C(60, 36, 28), 4, P(4, 28), P(18, 34), P(24, 46)); Stroke(g, C(60, 36, 28), 3, P(8, 26), P(30, 22), P(44, 26));
            Poly(g, Ink, P(-15, -46), P(11, -46), P(10, 2), P(30, 12), P(31, 27), P(-16, 27));
            Poly(g, C(92, 74, 88), P(-12, -46), P(8, -46), P(7, -4), P(-12, -4)); Poly(g, skin, P(-12, -4), P(7, -4), P(8, 5), P(27, 14), P(28, 24), P(-13, 24));
            Stroke(g, Gold, 3, P(-12, -5), P(7, -5));
        });
        Icon("mend_blood", C(176, 48, 52), g =>
        {
            Halo(g, A(230, C(236, 96, 84)), 0, 10, 34);
            Sitter(g, C(248, 176, 152));
            Poly(g, C(255, 214, 190), P(0, 0), P(7, 12), P(4, 20), P(-4, 20), P(-7, 12)); Poly(g, C(214, 44, 48), P(0, 5), P(4.6f, 13), P(2.6f, 18), P(-2.6f, 18), P(-4.6f, 13));
            Sweep(g, C(240, 96, 84), 4.6f, 0, 4, 42, 40, 120, 250); Sweep(g, C(240, 96, 84), 4.6f, 0, 4, 42, 40, -70, 60);
        });
    }
}
