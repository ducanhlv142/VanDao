using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

/// <summary>The way up the mountain: four floors, what stands on them, what lives there, and two people who do.</summary>
static partial class ArtGen
{
    /// <summary>A floor in the same frame as the yard, ending in something nobody can walk through at 8.6.</summary>
    static void Floor(string name, int seed, Color near, Color far, Action<Graphics, Random, int, int, float> litter, Action<Graphics, Random, int, float> beyond)
    {
        const float ppu = 96, minX = -6, maxY = 14, width = 30, height = 18, edge = 8.6f;
        int w = (int)(width * ppu), h = (int)(height * ppu);
        float shore = (maxY - edge) * ppu;
        var r = new Random(seed);
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new LinearGradientBrush(new RectangleF(0, 0, w, h), far, near, 90f)) g.FillRectangle(b, 0, 0, w, h);
                for (int i = 0; i < 700; i++) { float s = 20 + r.Next(90); Oval(g, A(38, i % 2 == 0 ? Light(near, 0.18f) : Dark(near, 0.35f)), r.Next(w), shore + r.Next(h - (int)shore), s * 1.6f, s * 0.42f); }
                litter(g, r, w, h, shore);
                beyond(g, r, w, shore);
            }
            Finish(bmp, 0, 0.5f, seed + 60);
            using (var flat = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(flat)) g.DrawImage(bmp, new Rectangle(0, 0, w, h), 0, 0, w, h, GraphicsUnit.Pixel);
                Save(flat, name, -minX / width, 4 / height, ppu, "ground");
            }
        }
    }

    /// <summary>A ragged wall of rock along the far side, lighter where it catches the sky.</summary>
    static void Cliff(Graphics g, Random r, int w, float shore, Color c)
    {
        using (var b = new LinearGradientBrush(new RectangleF(0, -1, w, shore + 2), Dark(c, 0.55f), c, 90f)) g.FillRectangle(b, 0, 0, w, shore);
        for (float x = -60; x < w; x += 70 + r.Next(70))
        {
            float s = 90 + r.Next(110), top = shore - 150 - r.Next(260);
            Fill(g, Light(c, 0.10f + r.Next(12) / 100f), Dark(c, 0.35f), top, shore + 20, P(x, shore + 8 + r.Next(16)), P(x + s * 0.1f, top + 60), P(x + s * 0.45f, top), P(x + s * 0.8f, top + 90), P(x + s, shore + 6 + r.Next(16)));
            Line(g, A(130, Dark(c, 0.7f)), 3, P(x + s * 0.45f, top + 10), P(x + s * 0.55f, top + 120), P(x + s * 0.4f, shore - 20));
        }
        for (float x = -20; x < w; x += 30) Oval(g, Dark(c, 0.3f + r.Next(20) / 100f), x, shore + 8, 20 + r.Next(24), 8 + r.Next(9));
    }

    static void Prop(string name, float left, float top, float right, float bottom, Action<Graphics> draw) => Part(name, left, top, right, bottom, draw, 1.15f, 200);
    static void Ground(Graphics g, float w) => Oval(g, A(130, Ink), 0, 2, w, w * 0.24f);

    static void WildArt()
    {
        Floor("ground_forest", 31, C(78, 82, 62), C(56, 66, 56), (g, r, w, h, shore) =>
        {
            for (int i = 0; i < 2600; i++) { float x = r.Next(w), y = shore + r.Next(h - (int)shore); Color leaf = i % 7 == 0 ? C(168, 104, 58) : i % 3 == 0 ? C(128, 112, 66) : C(92, 108, 68); Oval(g, A(130, leaf), x, y, 5 + r.Next(6), 2 + r.Next(3)); }
            for (int i = 0; i < 70; i++) { float x = r.Next(w), y = shore + r.Next(h - (int)shore); Line(g, A(120, C(62, 48, 44)), 5, P(x, y), P(x + 40 + r.Next(60), y + r.Next(-12, 12)), P(x + 100 + r.Next(60), y + r.Next(-20, 20))); }
        }, (g, r, w, shore) =>
        {
            using (var b = new LinearGradientBrush(new RectangleF(0, -1, w, shore + 2), C(30, 42, 46), C(46, 58, 50), 90f)) g.FillRectangle(b, 0, 0, w, shore);
            for (int row = 0; row < 3; row++)
                for (float x = -30; x < w; x += 60 + r.Next(60)) { float wide = 14 + row * 8 + r.Next(10); Color bark = Mix(C(42, 52, 54), C(84, 68, 58), row / 2f); Fill(g, Dark(bark, 0.4f), bark, 0, shore, P(x, -10), P(x + wide, -10), P(x + wide + 8, shore - 60 + row * 30), P(x - 8, shore - 60 + row * 30)); }
            for (float x = -30; x < w; x += 34) Oval(g, C(48 + r.Next(16), 66 + r.Next(16), 48), x, shore - 6 + r.Next(14), 34 + r.Next(24), 22 + r.Next(16));
        });
        Floor("ground_slope", 37, C(116, 112, 106), C(96, 98, 104), (g, r, w, h, shore) =>
        {
            for (int i = 0; i < 1100; i++) { float x = r.Next(w), y = shore + r.Next(h - (int)shore), s = 4 + r.Next(14); Oval(g, A(170, C(70, 70, 78)), x, y + s * 0.3f, s * 1.3f, s * 0.6f); Oval(g, C(128 + r.Next(26), 126 + r.Next(22), 122), x, y, s * 1.2f, s * 0.55f); }
            for (int i = 0; i < 500; i++) { float x = r.Next(w), y = shore + r.Next(h - (int)shore); Line(g, A(140, C(140, 138, 96)), 2, P(x, y), P(x + 6, y - 14 - r.Next(12))); }
        }, (g, r, w, shore) => Cliff(g, r, w, shore, C(104, 106, 116)));
        Floor("ground_cave", 41, C(86, 80, 86), C(66, 62, 74), (g, r, w, h, shore) =>
        {
            for (int i = 0; i < 260; i++) { float x = r.Next(w), y = shore + r.Next(h - (int)shore); Line(g, A(110, C(42, 38, 50)), 2.4f, P(x, y), P(x + r.Next(-60, 60), y + r.Next(30)), P(x + r.Next(-90, 90), y + 20 + r.Next(40))); }
            foreach (float k in new[] { 1f, 0.78f, 0.56f }) using (var pen = new Pen(A(70, C(150, 190, 176)), 5)) g.DrawEllipse(pen, (6 + 9) * 96 - 430 * k, (14 - 4.2f) * 96 - 250 * k, 860 * k, 500 * k);
        }, (g, r, w, shore) => Cliff(g, r, w, shore, C(74, 68, 82)));
        Floor("ground_rift", 43, C(58, 56, 88), C(36, 38, 70), (g, r, w, h, shore) =>
        {
            for (int i = 0; i < 90; i++) { float x = r.Next(w), y = shore + r.Next(h - (int)shore), a = r.Next(-70, 70); Line(g, A(150, C(150, 170, 236)), 3, P(x, y), P(x + a, y + 26), P(x + a * 0.4f, y + 60)); Line(g, A(220, C(214, 226, 255)), 1.2f, P(x, y), P(x + a, y + 26), P(x + a * 0.4f, y + 60)); }
        }, (g, r, w, shore) =>
        {
            using (var b = new LinearGradientBrush(new RectangleF(0, -1, w, shore + 2), C(12, 12, 32), C(38, 36, 82), 90f)) g.FillRectangle(b, 0, 0, w, shore);
            for (int i = 0; i < 420; i++) { float s = 1 + r.Next(30) / 10f; Oval(g, A(120 + r.Next(130), C(220, 230, 255)), r.Next(w), r.Next((int)shore - 20), s, s); }
            for (float x = -30; x < w; x += 60) Fill(g, C(80, 78, 124), C(40, 38, 72), shore - 40, shore + 30, P(x, shore + 24), P(x + 10, shore - r.Next(30)), P(x + 60, shore - 10 - r.Next(34)), P(x + 78, shore + 20));
        });

        // What stands in the way. Each is drawn for a radius of about half a step.
        Part("wild_tree", -70, -300, 70, 26, g =>
        {
            Oval(g, A(150, C(34, 36, 40)), 0, 4, 52, 18);
            Fill(g, C(96, 78, 64), C(52, 42, 44), -220, 10, P(-20, -210), P(20, -210), P(26, -40), P(46, 8), P(16, 2), P(0, 12), P(-18, 2), P(-46, 8), P(-27, -40));
            for (int i = -2; i <= 2; i++) Line(g, A(130, Ink), 2, P(i * 8, -200), P(i * 9 + 3, -100), P(i * 10, -6));
            for (int i = 0; i < 9; i++) { double a = i * 0.7; float x = (float)Math.Cos(a) * 38, y = -236 + (float)Math.Sin(a) * 34; Oval(g, i % 2 == 0 ? C(66, 90, 62) : C(84, 104, 66), x, y, 32, 26); }
            for (int i = 0; i < 16; i++) { double a = i * 2.4; Oval(g, i % 5 == 0 ? C(176, 120, 64) : C(112, 134, 82), (float)Math.Cos(a) * (12 + i * 2.6f), -244 + (float)Math.Sin(a) * (10 + i * 2), 9, 6); }
            Oval(g, A(180, C(92, 116, 70)), -20, -4, 14, 6);
        }, 1.6f, 200);
        Part("wild_rock", -60, -110, 60, 26, g =>
        {
            Oval(g, A(150, C(40, 40, 50)), 0, 5, 54, 18);
            Fill(g, C(150, 150, 154), C(84, 84, 96), -100, 14, P(-48, 6), P(-42, -46), P(-14, -92), P(20, -84), P(44, -40), P(50, 4), P(18, 14), P(-22, 14));
            Fill(g, C(176, 174, 172), C(138, 138, 144), -92, -20, P(-42, -46), P(-14, -92), P(6, -52), P(-12, -16));
            Line(g, A(150, Ink), 2, P(20, -84), P(12, -40), P(24, 8));
        }, 1.6f, 200);
        Part("wild_stone", -40, -150, 40, 22, g =>
        {
            Oval(g, A(150, C(30, 28, 40)), 0, 4, 34, 13);
            Fill(g, C(130, 120, 132), C(70, 62, 80), -140, 10, P(-30, 6), P(-20, -50), P(-10, -96), P(0, -140), P(9, -90), P(20, -46), P(31, 5), P(0, 12));
            Line(g, A(140, C(190, 182, 186)), 3, P(-3, -122), P(-12, -60), P(-20, -4));
        }, 1.5f, 200);
        Part("wild_shard", -44, -170, 44, 22, g =>
        {
            Oval(g, A(140, C(20, 20, 50)), 0, 4, 36, 13);
            Fill(g, C(176, 190, 246), C(70, 72, 140), -160, 10, P(-20, 6), P(-30, -70), P(-12, -124), P(2, -70), P(8, 8));
            Fill(g, C(214, 224, 255), C(92, 96, 172), -160, 10, P(-4, 8), P(2, -110), P(18, -160), P(30, -84), P(26, 6));
            Line(g, A(200, Color.White), 2, P(18, -150), P(14, -60), P(10, 4));
        }, 1.5f, 200);

        // Ways out.
        Prop("wild_post", -30, -92, 34, 10, g => { Ground(g, 18); Stroke(g, Ink, 11, P(0, 0), P(0, -84)); Stroke(g, WoodC, 7, P(0, 0), P(0, -84)); Form(g, Light(WoodC, 0.1f), "M -20 -78 L 18 -80 L 30 -68 L 18 -56 L -20 -56 Z", 1.6f); foreach (float x in new[] { -10f, 0, 10 }) Stroke(g, Ink, 1.6f, P(x, -73), P(x + 2, -61)); });
        Prop("wild_door", -56, -112, 56, 14, g =>
        {
            Form(g, C(70, 66, 80), "M -52 6 C -56 -60 -34 -106 0 -106 C 34 -106 56 -60 52 6 Z", 2);
            Oval(g, Ink, 0, -44, 42, 46); Oval(g, C(140, 138, 144), 0, -44, 39, 43);
            Form(g, C(92, 88, 100), "M -9 -18 L -12 -44 L -17 -58 L -11 -60 L -7 -48 L -8 -72 L -2 -73 L -1 -50 L 2 -74 L 8 -72 L 6 -48 L 11 -64 L 16 -61 L 12 -42 L 20 -46 L 22 -38 L 12 -24 L 10 -18 Z", 1);
        });
        Prop("wild_door_open", -56, -112, 56, 14, g =>
        {
            Form(g, C(70, 66, 80), "M -52 6 C -56 -60 -34 -106 0 -106 C 34 -106 56 -60 52 6 Z", 2);
            Oval(g, C(18, 16, 28), 0, -42, 39, 44); Halo(g, A(120, Sun), 0, -24, 26);
            Form(g, C(140, 138, 144), "M 24 4 C 20 -40 26 -80 44 -84 C 54 -60 54 -20 48 6 Z", 1.6f);
        });
        Prop("wild_rift", -44, -130, 44, 14, g =>
        {
            Halo(g, A(170, C(140, 160, 255)), 0, -56, 40);
            Form(g, C(24, 22, 60), "M -6 6 L -18 -34 L -8 -60 L -16 -92 L 2 -124 L 10 -88 L 4 -62 L 18 -30 L 8 6 Z", 1.6f);
            Stroke(g, C(214, 226, 255), 2.4f, P(-3, 0), P(-9, -34), P(-1, -60), P(-6, -92), P(2, -116));
            foreach (var q in new[] { P(4, -30), P(-2, -80), P(6, -50) }) Oval(g, Color.White, q.X, q.Y, 1.6f, 1.6f);
        });
        Prop("wild_rift_shut", -30, -130, 30, 14, g => { Stroke(g, Ink, 6, P(-1, 2), P(-8, -34), P(1, -60), P(-5, -92), P(3, -120)); Stroke(g, C(170, 186, 240), 2, P(-1, 2), P(-8, -34), P(1, -60), P(-5, -92), P(3, -120)); });

        // Things a hand can touch.
        Prop("wild_root", -26, -44, 26, 10, g =>
        {
            Ground(g, 18);
            Stroke(g, C(150, 60, 54), 3, P(0, 2), P(1, -16), P(0, -30));
            for (int i = 0; i < 7; i++) { double a = Math.PI * (1.08 + i * 0.14); float x = (float)Math.Cos(a) * 20, y = -18 + (float)Math.Sin(a) * 18; Stroke(g, Ink, 8, P(0, -16), P(x, y)); Stroke(g, C(90, 150, 92), 5, P(0, -16), P(x, y)); Stroke(g, C(214, 84, 70), 1.2f, P(0, -16), P(x, y)); }
            Halo(g, A(110, C(255, 140, 110)), 0, -18, 20);
        });
        Prop("wild_root_gone", -26, -14, 26, 12, g => { Oval(g, C(90, 74, 60), 0, 0, 22, 9); Oval(g, C(46, 38, 38), 0, -1, 14, 5); foreach (float x in new[] { -18f, 14f, 20f }) Oval(g, C(120, 98, 76), x, 4, 4, 2.6f); });
        Prop("wild_event_0", -34, -50, 34, 10, g =>
        {
            Ground(g, 28);
            foreach (float x in new[] { -14f, -8f, 10f, 15f }) { Stroke(g, Ink, 6, P(x, -14), P(x * 1.1f, 2)); Stroke(g, C(166, 116, 78), 3, P(x, -14), P(x * 1.1f, 2)); }
            Form(g, C(178, 126, 84), "M -18 -24 C -10 -30 10 -30 17 -24 C 22 -16 14 -9 0 -9 C -14 -9 -22 -14 -18 -24 Z", 1.4f);
            Form(g, C(186, 134, 92), "M 12 -24 L 16 -42 L 13 -48 L 20 -43 L 28 -40 L 27 -35 L 21 -34 L 20 -20 Z", 1.4f);
            Oval(g, Ink, 22, -39, 1.2f, 1.4f); foreach (float x in new[] { -10f, -3f, 5f }) Oval(g, C(238, 222, 196), x, -22, 1.6f, 1.4f);
            Stroke(g, StrawC, 2.4f, P(-15, 0), P(-24, 2), P(-32, -8));
        });
        Prop("wild_event_1", -34, -34, 34, 12, g =>
        {
            Ground(g, 30);
            Form(g, C(116, 100, 78), "M -28 4 C -26 -16 -8 -24 4 -23 C 18 -22 27 -10 28 4 Z", 1.6f);
            for (int i = 0; i < 9; i++) Stroke(g, C(104, 130, 72), 1.8f, P(-24 + i * 6, 3), P(-25 + i * 6, -6 - i % 3 * 2));
            foreach (float x in new[] { -6f, 6f }) { Oval(g, Ink, x, -23, 6, 5); Oval(g, C(244, 240, 226), x, -23, 4.8f, 3.8f); }
        });
        Prop("wild_event_2", -28, -50, 28, 10, g =>
        {
            Ground(g, 24);
            Form(g, StrawC, "M -18 -36 L 18 -36 L 14 3 L -14 3 Z", 1.6f);
            for (int i = 0; i < 4; i++) Stroke(g, Dark(StrawC, 0.35f), 1.4f, P(-17 + i, -28 + i * 9), P(17 - i, -28 + i * 9));
            Stroke(g, C(120, 76, 56), 3, P(-16, -34), P(-26, -20), P(-20, 0)); Form(g, C(236, 228, 206), "M 0 -46 L 13 -42 L 10 -33 L -3 -36 Z", 1.2f);
        });
        Prop("wild_seat", -40, -26, 40, 16, g => { Oval(g, Ink, 0, 0, 36, 14); Oval(g, StrawC, 0, -2, 34, 12); foreach (float k in new[] { 0.8f, 0.58f, 0.36f }) Sweep(g, Dark(StrawC, 0.35f), 1.6f, 0, -2, 34 * k, 12 * k, 0, 360); Halo(g, A(110, C(150, 230, 200)), 0, -6, 26); });
        Prop("wild_wall", -50, -120, 50, 12, g =>
        {
            Form(g, C(112, 106, 118), "M -44 6 L -46 -90 L -20 -114 L 24 -112 L 46 -86 L 44 6 Z", 2);
            for (int i = 0; i < 7; i++) Stroke(g, C(206, 214, 214), 1.8f, P(-30 + i * 9, -94 + i % 3 * 6), P(-38 + i * 9, -70), P(-34 + i * 9, -48 - i % 2 * 8));
            for (int i = 0; i < 5; i++) Stroke(g, C(176, 180, 186), 1.4f, P(14 + i * 6, -34), P(14 + i * 6, -10));
        });
        Prop("wild_heart", -40, -84, 40, 14, g => { Halo(g, A(200, C(150, 170, 255)), 0, -40, 38); Form(g, C(196, 208, 255), "M 0 -74 L 15 -42 L 0 -8 L -15 -42 Z", 1.8f); Stroke(g, Color.White, 2.4f, P(-2, -62), P(-7, -42), P(-2, -22)); Oval(g, A(130, C(110, 120, 200)), 0, 4, 22, 7); });
        Prop("kiln", -62, -88, 62, 14, g =>
        {
            Ground(g, 54);
            Form(g, C(104, 84, 72), "M -52 4 C -54 -44 -28 -72 0 -72 C 28 -72 54 -44 52 4 Z", 2);
            for (int i = 0; i < 6; i++) Oval(g, C(82, 68, 62), -34 + i * 14, -20 - i % 3 * 14, 6, 3);
            Form(g, C(34, 26, 30), "M -14 4 C -16 -18 -8 -28 0 -28 C 8 -28 16 -18 14 4 Z", 1.4f); Halo(g, A(210, C(255, 130, 50)), 0, -4, 15); Oval(g, C(30, 28, 34), 0, -72, 11, 4);
        });

        // What lives here. All look to the right.
        Part("foe_boar", -56, -72, 60, 14, g =>
        {
            Oval(g, A(140, Ink), 0, 4, 46, 9);
            foreach (float x in new[] { -30f, -20f, 16f, 26f }) { Stroke(g, Ink, 11, P(x, -18), P(x + 1, 3)); Stroke(g, C(74, 58, 52), 7, P(x, -18), P(x + 1, 3)); }
            Form(g, C(104, 82, 64), "M -44 -26 C -44 -52 -14 -66 10 -60 C 26 -58 34 -48 44 -38 L 54 -24 L 48 -16 C 36 -12 20 -8 0 -10 C -24 -8 -42 -8 -44 -26 Z", 2);
            for (int i = 0; i < 9; i++) Stroke(g, i % 2 == 0 ? C(66, 52, 46) : C(140, 114, 82), 3, P(-34 + i * 7, -52 - (i > 2 && i < 7 ? 6 : 0)), P(-40 + i * 7, -38), P(-36 + i * 7, -20));
            for (int i = 0; i < 6; i++) Oval(g, C(98, 128, 74), -28 + i * 9, -56 - i % 2 * 5, 5, 3);
            Stroke(g, Ink, 7, P(40, -20), P(50, -28), P(51, -38)); Stroke(g, C(240, 232, 208), 4, P(40, -20), P(50, -28), P(51, -38));
            Oval(g, Ink, 34, -38, 3.4f, 3.4f); Oval(g, C(255, 150, 70), 34, -38, 2, 2);
        }, 1.4f, 200);
        Part("foe_wisp", -40, -96, 40, 10, g =>
        {
            Halo(g, A(210, C(90, 220, 220)), 0, -46, 38);
            Form(g, C(110, 226, 214), "M 0 -14 C -24 -18 -28 -44 -14 -60 C -12 -50 -6 -52 -6 -62 C -6 -76 4 -84 8 -92 C 8 -76 26 -62 24 -40 C 22 -22 12 -14 0 -14 Z", 1.4f);
            Form(g, C(232, 255, 246), "M 1 -18 C -11 -22 -12 -38 -3 -48 C 0 -40 6 -46 8 -56 C 18 -40 14 -20 1 -18 Z", 0.4f);
            foreach (float x in new[] { -4f, 8f }) Oval(g, Ink, x, -34, 2.6f, 4.4f);
        }, 1, 200);
        Part("foe_stone", -56, -150, 56, 14, g =>
        {
            Oval(g, A(150, Ink), 0, 4, 46, 11);
            foreach (int m in new[] { -1, 1 }) Form(g, C(118, 118, 128), m < 0 ? "M -28 -44 L -6 -44 L -8 4 L -32 4 Z" : "M 6 -44 L 28 -44 L 32 4 L 8 4 Z", 2);
            Form(g, C(136, 136, 144), "M -34 -108 L 34 -108 L 28 -38 L -28 -38 Z", 2);
            foreach (int m in new[] { -1, 1 }) Form(g, C(126, 126, 136), m < 0 ? "M -36 -110 L -52 -96 L -50 -48 L -36 -46 Z" : "M 36 -110 L 52 -96 L 50 -48 L 36 -46 Z", 2);
            Form(g, C(150, 150, 156), "M -18 -142 L 18 -142 L 20 -112 L -20 -112 Z", 2);
            foreach (float x in new[] { -8f, 8f }) Oval(g, C(170, 200, 255), x, -128, 3.4f, 2.4f);
            Stroke(g, A(200, C(150, 180, 255)), 2, P(-8, -104), P(4, -84), P(-4, -64), P(8, -42)); foreach (float y in new[] { -108f, -60f }) Oval(g, C(98, 122, 84), -24, y, 9, 4);
        }, 1.4f, 200);

    }

    static void WildPeople()
    {
        // The charcoal burner: soot to the elbows, a leather apron, a cloth over the hair.
        Color soot = C(150, 118, 98), grey = C(108, 104, 108);
        Head(new FaceLook { Name = "collier", Beard = true, Skin = soot, Iris = C(92, 72, 52), Brow = grey, Open = 0.8f, Tilt = 0.05f, BrowW = 1.8f, BrowIn = 0.3f, Smile = 0.5f, Jaw = 1 });
        Dress(new Garb
        {
            Name = "collier", Skin = soot, Bust = 1.05f, Waist = 1.16f, Hip = 1.06f, Coat = C(82, 74, 74), Hem = C(52, 46, 50), Under = C(74, 62, 56), Shirt = C(158, 146, 130), Trim = C(120, 70, 50), Cord = C(184, 156, 108), Sash = C(94, 62, 48), Leather = C(74, 58, 50), Trousers = C(66, 62, 66),
            Length = 0.7f, Broad = 1.12f, Rolled = true,
            Front = g => Cel(g, "M -8 -1 L 8 -1 C 9 6 9 12 9.4 17 C 4 19 -4 19 -9.4 17 C -9 12 -9 6 -8 -1 Z", C(118, 82, 58), "M 3 -2 C 4 6 4 13 3 20 L 11 20 L 9 -2 Z", null, 0.7f)
        });
        TiedHair("collier", grey, 1, C(150, 62, 48));
        Knot("collier", g => Bun(g, C(150, 62, 48), 6.4f, 5));

        // The one with a single glove: a travelling scholar's cut, worn thin, one red hand.
        Color night = C(58, 62, 200);
        Head(new FaceLook { Name = "seeker", Skin = C(230, 200, 176), Iris = C(66, 78, 96), Brow = C(50, 46, 58), Open = 0.86f, Tilt = 0.15f, BrowW = 1.1f, BrowIn = 0.4f, Smile = -0.3f, Jaw = 0.1f });
        Dress(new Garb
        {
            Name = "seeker", Skin = C(230, 200, 176), Bust = 1, Waist = 0.9f, Hip = 0.98f, Coat = night, Hem = C(40, 42, 60), Under = C(98, 94, 110), Shirt = C(216, 210, 202), Trim = C(150, 62, 56), Cord = C(170, 60, 54), Sash = C(126, 58, 52), Leather = C(66, 54, 56), Trousers = C(64, 62, 76),
            Length = 1.1f, Broad = 0.98f,
            Front = g => { Tear(g, P(-7, 34), P(-8.4f, 26), P(-10.6f, 34)); Stroke(g, C(170, 60, 54), 0.9f, P(5, 8), P(7, 13), P(6, 19)); }
        });
        LooseHair("seeker", C(50, 46, 58), C(170, 60, 54), true);
    }

    static void WildItems()
    {
        Item("weapon_sickle", g => { Cord(g, WoodC, 8, P(-34, 40), P(-6, 8)); Form(g, IronC, "M -12 6 C -4 -34 26 -44 44 -26 C 24 -28 10 -14 2 14 Z"); Stroke(g, Pale, 2.6f, P(4, 8), P(14, -14), P(38, -25)); });
        Item("head_leaf", g => { Hoop(g, C(96, 78, 52), 5, 0, 6, 36, 20); for (int i = 0; i < 11; i++) { double a = Math.PI * (0.95 + i * 0.11); float x = (float)Math.Cos(a) * 36, y = 6 + (float)Math.Sin(a) * 20; Stroke(g, Ink, 13, P(x, y), P(x * 1.16f, y - 14)); Stroke(g, i % 3 == 0 ? C(190, 122, 62) : C(104, 146, 84), 9, P(x, y), P(x * 1.16f, y - 14)); } });
        Item("robe_bark", g => { Form(g, C(118, 88, 62), Coat); for (int i = 0; i < 8; i++) Stroke(g, Dark(C(118, 88, 62), 0.5f), 2.4f, P(-21 + i * 6, -14 + i % 2 * 6), P(-23 + i * 6, 10), P(-20 + i * 6, 34)); Cord(g, C(116, 140, 74), 4, P(-25, 8), P(0, 11), P(25, 8)); });
        Item("hands_right", g => { g.ScaleTransform(-1, 1); Form(g, C(112, 64, 60), Mitt); Color[] thread = { C(230, 220, 190), C(110, 160, 190), C(190, 150, 70), C(120, 160, 100) }; for (int i = 0; i < 4; i++) Stroke(g, thread[i], 3, P(18 + i * 2, 6 + i * 4), P(27 - i, 8 + i * 4)); });
        Item("belt_vine", g => { Hoop(g, C(92, 128, 70), 8, 0, -4, 38, 22); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; float x = (float)Math.Cos(a) * 38, y = -4 + (float)Math.Sin(a) * 22; Oval(g, Ink, x, y - 6, 8, 6); Oval(g, C(134, 176, 92), x, y - 6, 5.6f, 3.8f); } Cord(g, C(92, 128, 70), 5, P(8, 18), P(16, 32), P(8, 42)); });
        Item("feet_goat", g => { Form(g, C(146, 124, 104), Shoe); Form(g, C(58, 48, 50), "M -36 18 L -4 18 L -6 28 L -33 28 Z", 2.4f); Form(g, C(58, 48, 50), "M 4 18 L 37 18 L 34 28 L 6 28 Z", 2.4f); for (int i = 0; i < 7; i++) Stroke(g, C(236, 226, 206), 3, P(-34 + i * 5, -14 + i), P(-36 + i * 5, -24 + i)); });
        Item("ring_stone", g => { Hoop(g, C(132, 134, 142), 14, 0, 2, 27, 27); Oval(g, C(96, 122, 84), -16, -18, 8, 5); Stroke(g, Ink, 2, P(20, 14), P(27, 20), P(24, 28)); });
        Item("charm_bell", g => { Cord(g, C(170, 60, 54), 4, P(0, -30), P(-8, -44), P(8, -44)); Form(g, BronzeC, "M -10 -28 C -4 -34 4 -34 10 -28 C 22 -14 22 6 32 22 L -32 22 C -22 6 -22 -14 -10 -28 Z"); Oval(g, Ink, 0, 23, 31, 8); Oval(g, C(40, 32, 38), 0, 23, 27, 5.4f); Sweep(g, Dark(BronzeC, 0.4f), 2.6f, 0, 8, 24, 5, 0, 180); });
        Item("charm_rift", g => { Halo(g, A(170, C(140, 160, 255)), 0, 0, 44); Form(g, C(44, 44, 100), "M -6 -40 L 22 -22 L 30 10 L 6 38 L -24 24 L -30 -10 Z"); foreach (var q in new[] { P(-8, -14), P(10, -4), P(-4, 14), P(14, 16), P(-18, 4) }) Halo(g, Color.White, q.X, q.Y, 5); Stroke(g, C(196, 208, 255), 2.6f, P(-6, -36), P(-26, -9), P(-21, 20)); });
        Item("heal_meat", g => { Cord(g, StrawC, 3.4f, P(0, -24), P(-4, -42), P(8, -42)); Form(g, C(150, 74, 58), "M -20 -24 C 4 -32 26 -22 28 2 C 30 24 12 36 -8 34 C -28 30 -32 -8 -20 -24 Z"); foreach (float y in new[] { -8f, 6f, 20f }) Stroke(g, C(224, 176, 150), 4, P(-20, y), P(0, y + 4), P(20, y - 2)); });
    }
}
