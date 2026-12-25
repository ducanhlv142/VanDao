using System;
using System.Drawing;
using System.Drawing.Drawing2D;

/// <summary>The old pier: wet stone steps going down to a black river, what stands on them, and the one who keeps them.</summary>
static partial class ArtGen
{
    static void PierArt()
    {
        Color wet = C(74, 82, 98), dry = C(112, 110, 112);
        Floor("ground_pier", 47, dry, wet, (g, r, w, h, shore) =>
        {
            float Row(float y) => (14 - y) * 96;
            // Slabs, each a little off from its neighbour.
            for (int row = 0; row < 16; row++)
                for (float x = -60 - row % 2 * 90; x < w; )
                {
                    float wide = 150 + r.Next(90), y = Row(8.5f - row * 0.8f);
                    Color c = Mix(wet, dry, Math.Min(1, row / 10f));
                    Fill(g, Light(c, 0.03f + r.Next(9) / 100f), Dark(c, 0.06f + r.Next(12) / 100f), y, y + 72, P(x + 3, y + 3), P(x + wide - 3, y + 2 + r.Next(4)), P(x + wide - 4, y + 73), P(x + 4, y + 72 + r.Next(4)));
                    if (r.Next(4) == 0) Line(g, A(120, Dark(c, 0.6f)), 2, P(x + wide * 0.3f, y + 6), P(x + wide * 0.42f, y + 34), P(x + wide * 0.36f, y + 68));
                    x += wide;
                }
            // Three steps. The middle one is where he speaks.
            foreach (float y in new[] { 2.8f, 4.6f, 6.4f })
            {
                Fill(g, A(190, C(26, 28, 40)), A(40, C(26, 28, 40)), Row(y), Row(y) + 34, P(0, Row(y)), P(w, Row(y)), P(w, Row(y) + 34), P(0, Row(y) + 34));
                Line(g, A(210, y == 4.6f ? C(196, 214, 222) : C(158, 162, 170)), y == 4.6f ? 6 : 4, P(0, Row(y) - 2), P(w * 0.4f, Row(y)), P(w, Row(y) - 3));
            }
            for (int i = 0; i < 90; i++) { float x = r.Next(w), y = Row(8.4f) + r.Next((int)(4 * 96)); Oval(g, A(60, C(150, 184, 206)), x, y, 26 + r.Next(60), 5 + r.Next(8)); }
            for (int i = 0; i < 160; i++) Oval(g, A(110, C(78, 104, 76)), r.Next(w), Row(8.4f) + r.Next(h - (int)shore), 5 + r.Next(16), 3 + r.Next(6));
        }, (g, r, w, shore) =>
        {
            using (var b = new LinearGradientBrush(new RectangleF(0, -1, w, shore + 2), C(16, 20, 38), C(30, 48, 66), 90f)) g.FillRectangle(b, 0, 0, w, shore);
            for (int i = 0; i < 260; i++) { float y = shore * (float)Math.Sqrt(r.NextDouble()), x = r.Next(w), s = 20 + y * 0.16f; Line(g, A(70, C(128, 160, 184)), 2.4f, P(x, y), P(x + s, y - 3), P(x + 2 * s, y + 1)); }
            for (int i = 0; i < 5; i++) { float x = w * (0.18f + 0.16f * i); Halo(g, A(90, C(255, 190, 110)), x, 60 + i % 2 * 24, 16); Line(g, A(60, C(255, 190, 110)), 3, P(x, 80), P(x + 3, 170)); }
        });

        Part("wild_mooring", -52, -190, 52, 26, g =>
        {
            Oval(g, A(150, C(20, 22, 32)), 0, 5, 48, 17);
            Fill(g, C(126, 100, 80), C(56, 46, 48), -170, 12, P(-30, 6), P(-27, -160), P(-12, -170), P(14, -169), P(28, -158), P(31, 6), P(0, 14));
            Oval(g, C(150, 124, 98), 0, -163, 25, 8);
            for (int i = -2; i <= 2; i++) Line(g, A(120, Ink), 2, P(i * 10, -152), P(i * 11 + 2, -70), P(i * 11, 4));
            for (int i = 0; i < 4; i++) { Oval(g, Ink, 0, -62 + i * 9, 35, 9); Oval(g, C(150, 132, 104), 0, -63 + i * 9, 33, 7); }
            Fill(g, A(170, C(60, 88, 70)), A(30, C(60, 88, 70)), -30, 10, P(-30, -26), P(30, -34), P(31, 6), P(0, 14), P(-30, 6));
        }, 1.6f, 200);

        void Lamp(bool lit)
        {
            Ground(g0, 20);
            Stroke(g0, Ink, 13, P(0, 0), P(0, -150), P(24, -158)); Stroke(g0, WoodC, 8, P(0, 0), P(0, -150), P(24, -158));
            Stroke(g0, Ink, 2, P(24, -158), P(24, -142));
            if (lit) Halo(g0, A(230, C(255, 96, 60)), 24, -118, 44);
            Form(g0, lit ? C(236, 92, 62) : C(92, 74, 74), "M 12 -142 C 2 -134 2 -104 12 -96 L 36 -96 C 46 -104 46 -134 36 -142 Z", 2);
            if (lit) Oval(g0, C(255, 226, 150), 24, -116, 8, 13); else { Stroke(g0, Ink, 2.4f, P(14, -138), P(26, -118), P(18, -100)); Stroke(g0, Ink, 2, P(26, -118), P(40, -124)); }
            foreach (float x in new[] { 14f, 34f }) Stroke(g0, A(160, Ink), 1.4f, P(x, -140), P(x + (x < 24 ? -5 : 5), -118), P(x, -98));
        }
        Prop("pier_lamp", -30, -172, 72, 12, g => { g0 = g; Lamp(true); });
        Prop("pier_lamp_out", -30, -172, 72, 12, g => { g0 = g; Lamp(false); });
        Prop("wild_stele", -36, -116, 36, 12, g =>
        {
            Ground(g, 30);
            Form(g, C(118, 118, 126), "M -28 4 L -29 -86 C -26 -108 26 -108 29 -86 L 28 4 Z", 2);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 6; k++) Stroke(g, C(70, 70, 82), 2, P(-19 + i * 12, -84 + k * 11), P(-14 + i * 12, -82 + k * 11));
            Oval(g, C(150, 150, 156), 17, -18, 7, 5);
        });
        void Seal(Graphics g, bool lit)
        {
            Ground(g, 30);
            if (lit) Halo(g, A(230, C(120, 236, 220)), 0, -24, 46);
            Form(g, lit ? C(150, 190, 190) : C(108, 110, 122), "M -30 4 C -34 -22 -20 -44 2 -44 C 24 -44 33 -20 29 4 Z", 2);
            Color hand = lit ? C(226, 255, 246) : C(66, 68, 82);
            Oval(g, hand, 0, -17, 8, 8); for (int i = 0; i < 4; i++) Stroke(g, hand, 4, P(-6 + i * 4, -22), P(-8 + i * 5, -34 + (i == 0 || i == 3 ? 4 : 0))); Stroke(g, hand, 4, P(7, -15), P(14, -21));
        }
        Prop("pier_seal", -52, -76, 52, 16, g => Seal(g, false));
        Prop("pier_seal_lit", -52, -76, 52, 16, g => Seal(g, true));

        // The keeper. He looks to the right, a head taller than anybody, water running out of his sleeves.
        void Keeper(Graphics g, Color robe, Color skin, bool open, bool stone)
        {
            Color dark = Dark(robe, 0.45f), sash = stone ? Light(robe, 0.1f) : C(156, 44, 42);
            Oval(g, A(150, Ink), 0, 4, 46, 11);
            if (!stone) Oval(g, A(110, C(120, 160, 190)), 4, 6, 58, 10);
            Form(g, dark, "M -30 -96 C -40 -50 -44 -16 -40 4 L 34 4 C 38 -20 34 -54 26 -96 Z", 2);
            Form(g, robe, "M -28 -134 C -36 -90 -36 -40 -30 -2 L 2 2 L 6 -60 L 12 2 L 30 -2 C 34 -46 32 -96 24 -134 Z", 2);
            foreach (float x in new[] { -22f, -10f, 20f }) Stroke(g, A(150, Ink), 1.8f, P(x, -80), P(x - 3, -40), P(x + 1, -6));
            Form(g, sash, "M -31 -86 L 29 -88 L 30 -74 L -32 -72 Z", 1.6f); Form(g, sash, "M 12 -76 L 22 -76 L 26 -30 L 14 -34 Z", 1.4f);
            // sleeves
            Form(g, robe, "M -26 -132 C -48 -124 -52 -92 -46 -70 L -26 -72 C -24 -92 -22 -112 -20 -128 Z", 2);
            Form(g, robe, "M 20 -132 C 44 -126 54 -104 58 -82 L 38 -76 C 30 -92 22 -108 16 -124 Z", 2);
            Oval(g, Ink, 50, -74, 8, 8); Oval(g, skin, 50, -74, 6, 6); Oval(g, Ink, -37, -66, 7.4f, 7.4f); Oval(g, skin, -37, -66, 5.6f, 5.6f);
            if (!stone) foreach (var q in new[] { P(44, -66), P(56, -66), P(-42, -58), P(-32, -58) }) Stroke(g, A(190, C(150, 196, 220)), 2.4f, q, P(q.X + 1, q.Y + 22), P(q.X - 1, q.Y + 46));
            if (open) { Halo(g, A(250, C(255, 110, 50)), 0, -112, 46); Form(g, C(255, 206, 120), "M -4 -132 C -16 -118 -12 -98 0 -92 C 12 -100 14 -118 4 -132 Z", 1.4f); }
            // head, a guard's cap, hair stuck to the cheek
            Form(g, skin, "M -14 -166 C -16 -146 -8 -134 2 -134 C 14 -136 18 -150 16 -168 Z", 2);
            Form(g, stone ? Dark(robe, 0.2f) : C(38, 38, 52), "M -20 -160 C -24 -186 18 -192 20 -168 L 18 -162 C 6 -168 -8 -168 -14 -150 L -18 -132 L -24 -134 Z", 2);
            Form(g, stone ? Dark(robe, 0.3f) : C(60, 56, 72), "M -16 -176 L 16 -180 L 12 -194 L -10 -192 Z", 1.6f);
            Color eye = stone ? C(200, 226, 230) : C(255, 120, 80);
            Oval(g, Ink, 9, -154, 4, 3); Oval(g, eye, 9.6f, -154, 2.4f, 2); if (stone) Halo(g, A(120, eye), 9, -154, 8);
            Stroke(g, Ink, 1.8f, P(4, -160), P(13, -159)); Stroke(g, Ink, 1.6f, P(6, -142), P(12, -143));
        }
        Color guard = C(70, 84, 112), pale = C(178, 190, 194);
        Part("foe_warden", -66, -204, 72, 20, g => Keeper(g, guard, pale, false, false), 1.4f, 200);
        Part("foe_warden_open", -66, -204, 72, 20, g => Keeper(g, guard, pale, true, false), 1.4f, 200);
        Part("warden_stone", -66, -204, 72, 20, g => { Keeper(g, C(128, 130, 138), C(150, 152, 158), false, true); foreach (var q in new[] { P(-20, -40), P(14, -20), P(-34, -104) }) Oval(g, A(200, C(92, 120, 84)), q.X, q.Y, 10, 5); }, 1.4f, 200);
        Part("warden_kneel", -66, -204, 72, 20, g => { g.TranslateTransform(0, 0); g.ScaleTransform(1.04f, 0.68f); Keeper(g, Dark(guard, 0.1f), pale, false, false); }, 1.4f, 200);
    }
    static Graphics g0;

    static void PierItems() => Item("belt_chain", g =>
    {
        for (int i = 0; i < 14; i++)
        {
            double a = i * Math.PI / 7; float x = (float)Math.Cos(a) * 37, y = -8 + (float)Math.Sin(a) * 20;
            Oval(g, Ink, x, y, 9.5f, 7.5f); Oval(g, i % 2 == 0 ? IronC : Light(IronC, 0.15f), x, y, 7.4f, 5.4f); Oval(g, Ink, x, y, 3.6f, 2);
        }
        Cord(g, IronC, 5, P(10, 12), P(14, 26), P(8, 40)); Oval(g, Ink, 8, 41, 6, 6); Oval(g, C(120, 160, 186), 8, 41, 4, 4);
    });
}
