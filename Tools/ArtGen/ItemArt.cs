using System;
using System.Drawing;
using System.Drawing.Drawing2D;

/// <summary>One picture for each thing in the bag, a faint one for each empty slot, and the chests and bundles things lie in.</summary>
static partial class ArtGen
{
    static readonly Color IronC = C(168, 182, 194), WoodC = C(150, 104, 62), StrawC = C(214, 184, 116), ClothC = C(116, 124, 146), BronzeC = C(196, 142, 70), LeatherC = C(108, 74, 52);

    /// <summary>A shape with a lit left side, a dark right side and an ink edge.</summary>
    static void Form(Graphics g, Color c, string d, float edge = 3.4f)
    {
        using (GraphicsPath p = Shape(d))
        {
            RectangleF r = p.GetBounds();
            r.Inflate(1, 1);
            using (var pen = new Pen(Ink, edge * 2) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
            using (var b = new LinearGradientBrush(r, Light(c, 0.34f), Dark(c, 0.36f), 58f)) g.FillPath(b, p);
        }
    }

    /// <summary>A rope or a strap: an ink line with a coloured one on it and a light one on that.</summary>
    static void Cord(Graphics g, Color c, float w, params PointF[] pts)
    {
        Stroke(g, Ink, w + 5, pts);
        Stroke(g, Dark(c, 0.18f), w, pts);
        Stroke(g, Light(c, 0.25f), w * 0.42f, pts);
    }

    static void Hoop(Graphics g, Color c, float w, float x, float y, float rx, float ry)
    {
        Sweep(g, Ink, w + 5, x, y, rx, ry, 0, 360);
        Sweep(g, Dark(c, 0.2f), w, x, y, rx, ry, 0, 360);
        Sweep(g, Light(c, 0.4f), w * 0.4f, x, y, rx, ry, 170, 300);
    }

    static void Turned(Graphics g, float degrees, Action draw) { GraphicsState st = g.Save(); g.RotateTransform(degrees); draw(); g.Restore(st); }

    static void Item(string name, Action<Graphics> draw) => Ui("item_" + name, 144, draw);

    const string Coat = "M -13 -34 L -34 -24 L -44 6 L -30 12 L -24 -4 L -26 38 L 26 38 L 24 -4 L 30 12 L 44 6 L 34 -24 L 13 -34 L 0 -24 Z";
    const string Mitt = "M -17 34 L -20 -2 L -18 -26 C -17 -33 -9 -33 -8 -26 L -7 -10 L -5 -33 C -4 -40 5 -40 6 -33 L 6 -10 L 9 -28 C 11 -34 19 -32 18 -25 L 17 0 L 24 -8 C 30 -12 35 -5 31 1 L 17 20 L 16 34 Z";
    const string Shoe = "M -38 6 C -40 -10 -30 -18 -18 -14 C -10 -8 2 -4 20 0 C 36 2 42 10 38 18 L -36 18 Z";

    static void ItemArt()
    {
        // blades
        Item("weapon_plain", g => { Blade(g, -8, 8, -45, 1.05f); Turned(g, -45, () => { for (int i = 0; i < 4; i++) Stroke(g, C(120, 112, 100), 4, P(-34 + i * 5, -4), P(-31 + i * 5, 4)); }); });
        Item("weapon_keeper", g => Turned(g, -45, () =>
        {
            Form(g, IronC, "M -14 -5 C 6 -9 28 -10 47 -20 C 45 -4 30 8 -14 7 Z");
            Stroke(g, Pale, 2.4f, P(-8, 4.6f), P(16, 4.4f), P(38, -6));
            Cord(g, C(70, 60, 66), 7, P(-20, 1), P(-44, 4));
            Form(g, BronzeC, "M -20 -11 L -14 -11 L -14 13 L -20 13 Z", 2.4f);
            Hoop(g, BronzeC, 3, -49, 5, 4.6f, 4.6f);
        }));
        Item("weapon_oar", g => Turned(g, -45, () =>
        {
            Form(g, WoodC, "M -8 -5 L 14 -11 L 44 -11 C 50 -6 50 6 44 11 L 14 11 L -8 5 Z");
            Stroke(g, Pale, 3, P(18, 9.4f), P(43, 9.4f));
            Stroke(g, Dark(WoodC, 0.4f), 1.6f, P(0, 0), P(22, -1), P(42, 0));
            Cord(g, WoodC, 7, P(-10, 0), P(-46, 0));
            foreach (float x in new[] { -40f, -34f, -28f }) Stroke(g, StrawC, 3, P(x, -5), P(x + 2, 5));
        }));
        Item("weapon_tide", g => Turned(g, -45, () =>
        {
            Form(g, C(118, 178, 190), "M -12 -6 C 2 -10 10 0 24 -5 C 34 -8 42 -6 50 -1 C 40 4 32 1 22 5 C 8 9 0 3 -12 6 Z");
            Stroke(g, Pale, 2.4f, P(-8, 0), P(8, 0), P(24, 0), P(42, -2));
            Form(g, Jade, "M -18 -12 C -10 -8 -10 8 -18 12 C -22 6 -22 -6 -18 -12 Z", 2.4f);
            Cord(g, C(46, 78, 96), 7, P(-23, 0), P(-44, 0));
            Oval(g, Ink, -48, 0, 5.6f, 5.6f); Oval(g, Pale, -48, 0, 3.4f, 3.4f);
        }));
        Item("weapon_leech", g => Turned(g, -45, () =>
        {
            Form(g, C(74, 58, 66), "M -12 -8 C 6 -11 26 -9 49 1 C 28 7 8 10 -12 8 Z");
            Stroke(g, C(206, 52, 54), 3, P(-8, 0), P(14, 0), P(36, 0.6f));
            foreach (float x in new[] { 0f, 13f, 26f }) Oval(g, C(206, 52, 54), x, 0, 2.8f, 2.8f);
            Form(g, C(120, 40, 46), "M -20 -9 L -12 -11 L -12 11 L -20 9 Z", 2.4f);
            Cord(g, C(58, 42, 46), 8, P(-23, 0), P(-46, 0));
        }));
        Item("weapon_willow", g => Turned(g, -45, () =>
        {
            Form(g, C(176, 206, 170), "M -14 0 C 4 -8 30 -6 51 0 C 30 5 4 6 -14 0 Z", 2.8f);
            Stroke(g, C(84, 122, 84), 1.8f, P(-10, 0), P(20, -0.8f), P(44, 0));
            Cord(g, C(92, 118, 76), 5, P(-17, 0), P(-44, 0));
            Cord(g, C(92, 118, 76), 2.4f, P(-44, 0), P(-49, 8), P(-43, 14));
        }));

        // head
        Item("head_hat", g =>
        {
            Form(g, StrawC, "M -46 18 L -4 -28 C -2 -31 2 -31 4 -28 L 46 18 C 26 28 -26 28 -46 18 Z");
            foreach (float x in new[] { -30f, -15f, 0f, 15f, 30f }) Stroke(g, Dark(StrawC, 0.34f), 1.8f, P(0, -26), P(x * 0.5f, -2), P(x, 21));
            Sweep(g, Dark(StrawC, 0.3f), 1.8f, 0, -2, 22, 6, 10, 170);
            Oval(g, Ink, 17, 8, 7, 5.6f); Oval(g, C(40, 34, 36), 17, 8, 4.6f, 3.4f);
        });
        Item("head_band", g =>
        {
            Cord(g, C(70, 82, 132), 6, P(28, 2), P(38, 16), P(32, 34));
            Cord(g, C(70, 82, 132), 6, P(28, 2), P(44, 10), P(46, 26));
            Form(g, C(82, 96, 152), "M -42 -4 C -30 -20 18 -22 32 -6 L 32 8 C 16 -4 -26 -2 -40 14 Z");
            Oval(g, Sun, -6, -8, 5, 5);
        });
        Item("head_pin", g => Turned(g, -45, () =>
        {
            Form(g, C(190, 122, 84), "M -46 0 L 24 -5 L 24 5 Z", 2.6f);
            for (int i = 0; i < 5; i++) { double a = i * Math.PI * 0.4; Oval(g, Ink, 31 + (float)Math.Cos(a) * 9, (float)Math.Sin(a) * 9, 9, 9); }
            for (int i = 0; i < 5; i++) { double a = i * Math.PI * 0.4; Oval(g, C(238, 158, 166), 31 + (float)Math.Cos(a) * 9, (float)Math.Sin(a) * 9, 6.6f, 6.6f); }
            Oval(g, Sun, 31, 0, 4, 4);
        }));

        // robes
        void Robe(string name, Color c, Color trim, Action<Graphics> more) => Item(name, g =>
        {
            Form(g, c, Coat);
            Stroke(g, trim, 4.4f, P(-11, -32), P(0, -8), P(5, 8));
            Stroke(g, trim, 4.4f, P(11, -32), P(2, -12), P(-2, -4));
            Stroke(g, Ink, 9, P(-24, 9), P(0, 11), P(24, 9));
            Stroke(g, trim, 5, P(-24, 9), P(0, 11), P(24, 9));
            more(g);
        });
        Robe("robe_road", ClothC, C(206, 198, 178), g => { Stroke(g, C(156, 134, 104), 7, P(8, 24), P(17, 27)); Stroke(g, Ink, 1.4f, P(9, 21), P(17, 24)); });
        Robe("robe_disciple", C(204, 188, 150), C(178, 92, 48), g => { Oval(g, C(178, 92, 48), -14, 25, 5.4f, 6); Halo(g, Sun, -14, 23, 9); });
        Robe("robe_eel", C(66, 88, 98), C(34, 44, 54), g => { for (int y = 0; y < 2; y++) for (int x = 0; x < 5; x++) Sweep(g, A(150, C(156, 188, 190)), 1.8f, -18 + x * 9 + y * 4, 19 + y * 9, 5, 5, 20, 160); });
        Robe("robe_moss", C(104, 122, 72), C(70, 84, 50), g => { for (int i = 0; i < 13; i++) Stroke(g, i % 3 == 0 ? C(158, 176, 102) : C(126, 110, 66), 2.6f, P(-24 + i * 4, 14 + i % 3 * 3), P(-25 + i * 4, 28), P(-24 + i * 4, 43)); });

        // hands
        Item("hands_wrap", g =>
        {
            Cord(g, C(224, 216, 198), 11, P(12, 16), P(32, 24), P(44, 18));
            Oval(g, Ink, -6, 0, 32, 30); Oval(g, C(206, 196, 176), -6, 0, 28.6f, 26.6f);
            foreach (float r in new[] { 23f, 16f, 9f }) Sweep(g, C(150, 138, 122), 2.4f, -6, 0, r, r * 0.92f, 20, 340);
            Oval(g, C(170, 60, 56), 14, -14, 4, 3);
        });
        Item("hands_glove", g => { Form(g, C(126, 58, 52), Mitt); Stroke(g, Gold, 4, P(-16, 25), P(0, 27), P(15, 25)); Stroke(g, Dark(C(126, 58, 52), 0.5f), 1.8f, P(-8, 4), P(0, 8), P(10, 4)); });
        Item("hands_porter", g =>
        {
            Form(g, LeatherC, "M -40 -20 L -8 -26 L -4 24 L -36 30 Z");
            Form(g, LeatherC, "M 6 -26 L 40 -20 L 36 30 L 2 24 Z");
            foreach (int m in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Stroke(g, StrawC, 3, P(m * 34, -12 + i * 14), P(m * 22, -14 + i * 14), P(m * 9, -15 + i * 14));
        });

        // belts
        Item("belt_rope", g =>
        {
            Cord(g, StrawC, 8, P(6, 6), P(2, 24), P(10, 42));
            Cord(g, StrawC, 8, P(8, 6), P(20, 22), P(30, 36));
            Hoop(g, StrawC, 9, 0, -10, 37, 19);
            for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; float x = (float)Math.Cos(a) * 37, y = -10 + (float)Math.Sin(a) * 19; Stroke(g, Dark(StrawC, 0.4f), 1.8f, P(x - 3, y - 3), P(x + 3, y + 3)); }
            Oval(g, Ink, 7, 8, 9, 8); Oval(g, StrawC, 7, 8, 6.4f, 5.6f);
        });
        Item("belt_keys", g =>
        {
            foreach (float a in new[] { 34f, 0f, -34f }) Turned(g, a, () =>
            {
                Cord(g, a == 0 ? BronzeC : IronC, 4.4f, P(0, -14), P(0, 38));
                Cord(g, a == 0 ? BronzeC : IronC, 3.6f, P(0, 36), P(10, 36));
                Cord(g, a == 0 ? BronzeC : IronC, 3.6f, P(0, 26), P(8, 26));
            });
            Hoop(g, BronzeC, 5, 0, -26, 16, 16);
        });

        // feet
        void Feet(string name, Color c, Action<Graphics> more) => Item(name, g =>
        {
            g.TranslateTransform(4, -14); Form(g, Dark(c, 0.2f), Shoe);
            g.TranslateTransform(-8, 24); Form(g, c, Shoe); more(g);
            g.TranslateTransform(4, -10);
        });
        Feet("feet_straw", StrawC, g => { for (int i = 0; i < 6; i++) Stroke(g, Dark(StrawC, 0.4f), 2, P(-28 + i * 11, -6 + i * 3), P(-31 + i * 11, 16)); });
        Feet("feet_clogs", WoodC, g => { Form(g, Dark(WoodC, 0.15f), "M -30 20 L -18 20 L -20 32 L -29 32 Z", 2.4f); Form(g, Dark(WoodC, 0.15f), "M 12 20 L 24 20 L 23 32 L 14 32 Z", 2.4f); Stroke(g, C(178, 70, 58), 5, P(-14, -10), P(2, 6), P(16, 0)); });
        Feet("feet_felt", C(92, 88, 104), g => { Stroke(g, C(190, 186, 196), 4, P(-37, 0), P(-30, -11), P(-18, -11)); Stroke(g, C(204, 200, 206), 4, P(-34, 16), P(0, 17), P(36, 16)); });

        // rings and charms
        Item("ring_copper", g => { Hoop(g, C(206, 122, 74), 7, -10, 6, 24, 24); Hoop(g, C(224, 150, 96), 7, 13, -6, 24, 24); });
        Item("ring_brother", g => { Hoop(g, IronC, 11, 0, 0, 29, 29); for (int i = 0; i < 5; i++) Stroke(g, C(62, 74, 92), 2.6f, P(-15 + i * 7.5f, 22 + (i == 2 ? 2 : i % 2)), P(-13 + i * 6.6f, 33 + (i == 2 ? 2 : 0))); });
        Item("charm_burnt", g =>
        {
            Cord(g, C(158, 58, 50), 3, P(-6, -28), P(-2, -44), P(8, -30));
            Form(g, C(72, 58, 56), "M -16 -30 L 14 -32 L 20 -4 L 14 34 L -12 38 L -20 6 Z");
            Stroke(g, C(176, 206, 250), 5, P(4, -28), P(-7, -6)); Stroke(g, C(176, 206, 250), 5, P(-7, -6), P(7, 2)); Stroke(g, C(176, 206, 250), 5, P(7, 2), P(-3, 32));
            Stroke(g, Color.White, 2, P(4, -28), P(-7, -6)); Stroke(g, Color.White, 2, P(-7, -6), P(7, 2)); Stroke(g, Color.White, 2, P(7, 2), P(-3, 32));
        });
        Item("charm_scale", g =>
        {
            Form(g, C(74, 132, 138), "M 0 -38 C 24 -30 36 -4 26 20 C 18 34 -18 34 -26 20 C -36 -4 -24 -30 0 -38 Z");
            foreach (float r in new[] { 40f, 29f, 18f }) Sweep(g, A(190, C(190, 236, 226)), 2.6f, 0, 34, r * 0.72f, r * 1.4f, 200, 340);
            Halo(g, A(170, Pale), -9, -8, 14);
        });
        Item("charm_coin", g =>
        {
            Oval(g, Ink, 0, 0, 37, 37); Oval(g, Dark(BronzeC, 0.3f), 0, 0, 33.6f, 33.6f); Oval(g, BronzeC, -1, -1, 30, 30);
            Sweep(g, Dark(BronzeC, 0.45f), 2.4f, 0, 0, 25, 25, 0, 360);
            Form(g, C(34, 32, 42), "M -9 -9 L 9 -9 L 9 9 L -9 9 Z", 2);
            Sweep(g, A(200, Light(BronzeC, 0.6f)), 3, 0, 0, 30, 30, 190, 265);
            Stroke(g, C(96, 140, 118), 5, P(13, 18), P(20, 14), P(24, 6));
        });
        Item("charm_cup", g =>
        {
            Form(g, C(186, 206, 204), "M -32 -16 L 32 -16 C 32 12 18 28 12 30 L -12 30 C -18 28 -32 12 -32 -16 Z");
            Oval(g, Ink, 0, -16, 34, 10); Oval(g, C(116, 84, 52), 0, -15, 29, 6.6f);
            Poly(g, Ink, P(12, -9), P(20, 2), P(27, -10)); Poly(g, C(116, 84, 52), P(15, -10), P(20, -3), P(24, -11));
            Stroke(g, C(86, 118, 140), 2.6f, P(-20, 4), P(-10, 10), P(-2, 4), P(8, 12));
        });

        // used up
        Item("heal_powder", g =>
        {
            Form(g, C(222, 210, 180), "M -30 -18 L 30 -18 L 34 32 L -34 32 Z");
            Form(g, C(200, 186, 152), "M -30 -18 L 0 -36 L 30 -18 L 0 6 Z");
            Stroke(g, C(176, 60, 54), 4, P(0, 8), P(0, 30)); Stroke(g, C(176, 60, 54), 4, P(-11, 19), P(11, 19));
        });
        Item("heal_rice", g =>
        {
            Form(g, C(242, 238, 224), "M -4 -34 C 2 -38 8 -34 12 -28 L 34 14 C 38 24 30 30 22 30 L -22 30 C -30 30 -38 24 -34 14 Z");
            Form(g, C(92, 146, 88), "M -36 12 L 36 12 C 38 26 30 31 22 31 L -22 31 C -30 31 -38 26 -36 12 Z", 2.4f);
            Stroke(g, C(56, 100, 62), 1.8f, P(-28, 22), P(0, 18), P(28, 22));
        });

        // read once
        Item("book_swap", g =>
        {
            for (int k = 0; k < 3; k++) Turned(g, -16 + k * 12, () => { Form(g, k == 2 ? C(232, 220, 188) : C(204, 190, 156), "M -26 -34 L 26 -34 L 28 30 L 14 34 L -26 34 Z"); });
            Turned(g, 8, () =>
            {
                foreach (float x in new[] { -21f, -17f }) for (int i = 0; i < 7; i++) Oval(g, Ink, x, -28 + i * 9, 1.3f, 1.3f);
                Stroke(g, C(56, 50, 60), 3, P(-6, -18), P(8, -4), P(-4, 10)); Stroke(g, C(56, 50, 60), 3, P(8, -4), P(16, 18));
                for (int i = 0; i < 4; i++) Stroke(g, C(120, 104, 92), 1.8f, P(20, -26 + i * 8), P(23, -21 + i * 8));
            });
        });
        Item("book_lightning", g =>
        {
            Form(g, C(110, 78, 56), "M -36 -22 L -10 -30 L 34 -24 L 38 18 L 12 30 L -34 24 Z");
            Stroke(g, C(36, 26, 26), 6, P(-22, -26), P(-6, -8), P(-14, 2), P(8, 12), P(4, 28)); Stroke(g, C(36, 26, 26), 4, P(-6, -8), P(16, -14), P(30, -4)); Stroke(g, C(36, 26, 26), 3.4f, P(8, 12), P(26, 14));
            Stroke(g, C(232, 196, 120), 1.8f, P(-22, -26), P(-6, -8), P(-14, 2), P(8, 12), P(4, 28));
        });
        Item("book_reverse", g => Turned(g, -8, () =>
        {
            Form(g, C(228, 212, 170), "M -30 -32 L 30 -32 L 30 34 L -30 34 Z");
            Form(g, C(92, 70, 112), "M 30 -36 L 36 -30 L 36 36 L -24 36 L -30 32 L 28 32 Z");
            for (int k = 0; k < 3; k++) { float x = -18 + k * 16; Stroke(g, C(166, 46, 44), 3, P(x + 5, -22), P(x - 5, -10), P(x + 5, 0), P(x - 4, 12)); }
            Stroke(g, C(56, 50, 60), 2.4f, P(-22, 24), P(-6, 24));
        }));

        // empty slots: white, the game makes them faint
        void Empty(string slot, string shape, float turn = 0) => Ui("slot_" + slot, 96, g => Turned(g, turn, () => { using (GraphicsPath p = Shape(shape)) using (var b = new SolidBrush(Color.White)) g.FillPath(b, p); }));
        Empty("weapon", "M -20 -4 L 30 -4 L 42 0 L 30 4 L -20 4 L -20 12 L -26 12 L -26 4 L -42 4 L -42 -4 L -26 -4 L -26 -12 L -20 -12 Z", -45);
        Empty("head", "M -40 16 L -4 -24 L 4 -24 L 40 16 C 22 24 -22 24 -40 16 Z");
        Empty("robe", Coat);
        Empty("hands", Mitt);
        Empty("belt", "M -40 -8 L 40 -8 L 40 8 L 12 8 L 12 14 L -12 14 L -12 8 L -40 8 Z");
        Empty("feet", Shoe);
        Ui("slot_ring", 96, g => { using (var pen = new Pen(Color.White, 10)) g.DrawEllipse(pen, -25, -25, 50, 50); });
        Empty("charm", "M 0 -36 C 24 -28 32 -4 24 18 C 16 32 -16 32 -24 18 C -32 -4 -24 -28 0 -36 Z");

        LootArt();
    }

    /// <summary>What things lie in. The feet of each are at the height of the ground.</summary>
    static void LootArt()
    {
        void Ground(Graphics g, float rx) => Halo(g, A(110, Ink), 0, 0, rx);
        Part("loot_chest", -34, -44, 34, 10, g =>
        {
            Ground(g, 32);
            Form(g, WoodC, "M -26 -20 L 26 -20 L 26 2 L -26 2 Z", 1.6f);
            Form(g, Light(WoodC, 0.08f), "M -28 -20 C -28 -36 28 -36 28 -20 Z", 1.6f);
            foreach (float x in new[] { -18f, 18f }) Stroke(g, C(74, 70, 78), 4, P(x, -30), P(x, -14), P(x, 1));
            Form(g, BronzeC, "M -5 -24 L 5 -24 L 5 -13 L -5 -13 Z", 1.2f);
            Oval(g, Ink, 0, -18, 1.4f, 2);
        });
        Part("loot_basket", -32, -40, 32, 10, g =>
        {
            Ground(g, 30);
            Form(g, StrawC, "M -24 -22 L 24 -22 C 24 -8 20 2 16 3 L -16 3 C -20 2 -24 -8 -24 -22 Z", 1.6f);
            for (int i = 0; i < 6; i++) Stroke(g, Dark(StrawC, 0.4f), 1.4f, P(-20 + i * 8, -20), P(-17 + i * 7, -8), P(-14 + i * 5.6f, 2));
            foreach (float y in new[] { -14f, -6f }) Stroke(g, Dark(StrawC, 0.3f), 1.6f, P(-23, y), P(0, y + 3), P(23, y));
            Form(g, C(120, 134, 146), "M -26 -22 C -16 -34 14 -36 26 -22 C 12 -16 -12 -16 -26 -22 Z", 1.4f);
        });
        Part("loot_bundle", -32, -42, 32, 10, g =>
        {
            Ground(g, 30);
            Form(g, C(132, 112, 92), "M -8 -24 C -28 -20 -30 0 -20 3 L 20 3 C 30 0 28 -20 8 -24 Z", 1.6f);
            Form(g, C(148, 126, 102), "M -6 -24 L -16 -35 L -4 -31 L 4 -37 L 8 -30 L 17 -33 L 6 -23 Z", 1.4f);
            Stroke(g, C(172, 66, 52), 3.4f, P(-8, -24), P(0, -22), P(8, -24));
            Stroke(g, Dark(C(132, 112, 92), 0.4f), 1.4f, P(-6, -20), P(-13, -10), P(-14, 0));
            Stroke(g, Dark(C(132, 112, 92), 0.4f), 1.4f, P(5, -20), P(10, -10), P(9, 0));
        });
        Part("loot_shrine", -30, -70, 30, 10, g =>
        {
            Ground(g, 28);
            Form(g, C(142, 146, 150), "M -20 -6 L 20 -6 L 23 3 L -23 3 Z", 1.6f);
            Form(g, C(156, 158, 160), "M -15 -38 L 15 -38 L 15 -6 L -15 -6 Z", 1.6f);
            Form(g, C(40, 36, 46), "M -8 -32 L 8 -32 L 8 -8 L -8 -8 Z", 1);
            Form(g, C(110, 72, 60), "M -26 -38 C -14 -42 -8 -52 0 -60 C 8 -52 14 -42 26 -38 Z", 1.6f);
            Halo(g, A(220, Sun), 0, -13, 9);
            Oval(g, C(176, 66, 52), 0, -11, 2.4f, 3.4f);
        });
        Part("loot_wreck", -40, -46, 40, 10, g =>
        {
            Ground(g, 36);
            Form(g, Dark(WoodC, 0.25f), "M -34 2 C -30 -14 -16 -24 4 -26 L 30 -38 L 24 -20 L 33 -14 L 22 3 Z", 1.6f);
            for (int i = 0; i < 3; i++) Stroke(g, Dark(WoodC, 0.6f), 1.8f, P(-27 + i * 6, -3 - i * 6), P(0, -9 - i * 6), P(25, -8 - i * 7));
            Stroke(g, C(112, 136, 78), 4, P(-20, -13), P(-8, -20), P(4, -22));
            Stroke(g, StrawC, 2.4f, P(10, -28), P(13, -12), P(8, 2));
        });
    }

    static void ItemSheet(Graphics g, Action<string, float, float, float> put)
    {
        int i = 0;
        foreach (string name in pieces.Keys)
        {
            if (!name.StartsWith("item_")) continue;
            float x = 20 + i % 15 * 98, y = 430 + i / 15 * 100;
            put("slot_plate", x, y, 90); put(name, x + 9, y + 9, 72);
            i++;
        }
        i = 0;
        foreach (string s in new[] { "weapon", "head", "robe", "hands", "belt", "feet", "ring", "charm" }) { put("slot_plate", 20 + i * 70, 740, 60); put("slot_" + s, 34 + i++ * 70, 754, 32); }
        i = 0;
        foreach (string s in new[] { "loot_chest", "loot_basket", "loot_bundle", "loot_shrine", "loot_wreck" }) { Bitmap b = pieces[s].Picture; g.DrawImage(b, 640 + i++ * 160, 640, b.Width * 0.75f, b.Height * 0.75f); }
    }
}
