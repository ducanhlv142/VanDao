using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The crossing at night, in layers that slide past each other, and the long dock a new life walks out onto.</summary>
static partial class ArtGen
{
    /// <summary>How wide the layers of the river are before they repeat, in units. The game knows the same numbers.</summary>
    const int RiverTile = 24, BankTile = 48;
    const int DockWide = 40 * Ppu; // x -6..34

    /// <summary>Hills that fit themselves at both ends.</summary>
    static float Ringed(float x, float y, int wide, float sx, float sy, int seed)
    {
        float a = Hills(x / sx, y / sy, seed), over = x - wide * 0.75f;
        if (over <= 0) return a;
        float k = over / (wide * 0.25f);
        return a + (Hills((x - wide) / sx, y / sy, seed) - a) * k * k * (3 - 2 * k);
    }

    static void RiverWater()
    {
        int w = RiverTile * Ppu;
        var c = new PixelCanvas(w, GH);
        var r = new Random(47);
        uint[] deep = Steps(0x141F3C, 0x1A2B50, 0x213A62, 0x2B4C74, 0x38648A);
        for (int y = 0; y < GH; y++) for (int x = 0; x < w; x++) c.Put(x, y, Pick(deep, 0.62f - y / (float)GH * 0.22f + (Ringed(x, y, w, 64, 9, 3) - 0.5f) * 0.9f, x, y));
        for (int i = 0; i < 620; i++) // light broken on the ripples, longer the nearer it lies
        {
            int y = r.Next(6, GH - 4), x = r.Next(w), l = 3 + r.Next(4 + y * 12 / GH);
            uint lite = Ink.Mix(c.At(x, y), 0xFF9CC8DC, 0.18f + 0.36f * (float)r.NextDouble());
            for (int k = 0; k < l; k++) { int px = (x + k) % w; c.Put(px, y - (k > l / 4 && k < l * 3 / 4 ? 1 : 0), lite); if (k > 1 && k < l - 1) c.Put(px, y + 2, Ink.Mix(c.At(px, y + 2), 0xFF0A1230, 0.4f)); }
        }
        for (int i = 0; i < 26; i++) // rings where the rain has just fallen
        {
            int x = 14 + r.Next(w - 28), y = r.Next(20, GH - 20), s = 4 + r.Next(6);
            for (int k = 0; k < 40; k++) { double a = k * Math.PI / 20; int px = x + (int)Math.Round(Math.Cos(a) * s), py = y + (int)Math.Round(Math.Sin(a) * s * 0.4); if (k % 5 != 0) c.Put(px, py, Ink.Mix(c.At(px, py), 0xFFB8DCE8, 0.4f)); }
        }
        Save("river_water", c, 0, 14 * Ppu, "ground");
    }

    static void FarBank()
    {
        const int High = 6 * Ppu;
        int w = BankTile * Ppu;
        var c = new PixelCanvas(w, High);
        var r = new Random(53);
        uint[] earth = Steps(0x1C2A3C, 0x233646, 0x2C4450, 0x375458);
        int Edge(int x) => High - 26 - (int)(Ringed(x, 0, w, 90, 9, 21) * 34);
        for (int x = 0; x < w; x++)
        {
            int e = Edge(x);
            for (int y = 0; y < e; y++) c.Put(x, y, Pick(earth, (Ringed(x, y, w, 52, 20, 23) - 0.3f) * 1.7f, x, y));
            for (int y = 0; y < 9; y++) c.Put(x, e + y, y < 2 ? 0xFF4A5E60 : y < 7 ? Ink.Mix(0xFF2A2C3C, 0xFF14182C, y / 7f) : 0x8C0A1028);
            if (Noise(x / 6f, 4, 8) > 0.55f) c.Put(x, e + 10, 0x909CC8DC);
        }
        void Tree(int x, int y, float s)
        {
            Ramp bark = Ramp.Of(0x33343F), leaf = Ramp.Of(r.Next(3) == 0 ? 0x2C4E4E : 0x274548);
            c.Stroke(7 * s, 4 * s, x, y, x + 2 * s, y - 26 * s, x - 3 * s, y - 44 * s).Shade(bark, 0.2f, true);
            for (int i = 0; i < 6; i++) c.Oval(x + (float)(r.NextDouble() - 0.5) * 46 * s, y - 44 * s - r.Next(22) * s, (13 + r.Next(9)) * s, (9 + r.Next(5)) * s).Shade(leaf, 0.7f, false, 0.2f, 0.62f);
        }
        void Willow(int x, int y)
        {
            Ramp leaf = Ramp.Of(0x34585A);
            c.Stroke(9, 5, x, y, x + 5, y - 30, x + 14, y - 58).Shade(Ramp.Of(0x3A3640), 0.2f, true);
            for (int i = 0; i < 17; i++) { float a = -30 + i * 5.4f, top = y - 74 + a * a * 0.018f; c.Stroke(4, 1.6f, x + 12 + a * 0.4f, y - 70, x + 14 + a, top + 14, x + 15 + a * 1.2f, top + 34 + r.Next(26)).Shade(i % 3 == 0 ? leaf.Darker(0.25f) : leaf, 0.3f); }
        }
        void House(int x, int y, bool lit)
        {
            Ramp wall = Ramp.Of(0x4A4650), roof = Ramp.Of(0x37414C);
            c.Box(x - 32, y - 30, 64, 31).Shade(wall, 0.1f, true); c.Poly(x - 42, y - 28, x + 42, y - 28, x + 24, y - 54, x - 24, y - 54).Shade(roof, 0.3f, true);
            for (int i = 0; i < 7; i++) c.Stroke(1, 1, x - 24 + i * 8, y - 52, x - 38 + i * 12.6f, y - 29).Within().Fill(roof.Line);
            c.Box(x + 8, y - 22, 13, 23).Fill(0x24222E); c.Box(x - 22, y - 21, 17, 12).Fill(lit ? 0xF2A84E : 0x24222E);
            if (!lit) return;
            c.Box(x - 14, y - 21, 1.4f, 12).Fill(0x6E4630); c.Box(x - 22, y - 15, 17, 1.4f).Fill(0x6E4630);
            c.Oval(x - 14, y - 14, 26, 18).Fill((px, py, old) => Ink.Mix(old, 0xFFFFA84A, 0.16f));
            for (int k = 0; k < 22; k++) { int py = Edge(x - 14) + 12 + k * 1, px = x - 14 + (int)(Noise(k, 3, 9) * 9) - 4; if (k % 3 != 2) for (int q = 0; q < 5; q++) c.Put(px + q, py, 0xB0E89A4A); } // it lies on the water too
        }
        void Mound(int x, int y) { c.Blob(x - 14, y, x - 10, y - 10, x, y - 14, x + 10, y - 10, x + 14, y).Shade(Ramp.Of(0x3E5254), 0.6f, true); c.Box(x - 4, y - 8, 8, 11).Shade(Ramp.Of(0x6A7280), 0.2f, true); }
        void Pole(int x, int y, bool lit) { c.Stroke(4, 3, x, y + 14, x, y - 26).Shade(Ramp.Of(0x4A3E44), 0, true); if (lit) { c.Oval(x, y - 24, 12, 12).Fill((px, py, old) => old == 0 ? 0u : Ink.Mix(old, 0xFFFFA84A, 0.3f)); c.Oval(x, y - 24, 4, 5).Fill(0xFFC873); } }
        // from back to front, never the same twice within a crossing
        for (int i = 0; i < 40; i++) Tree(30 + i * (w - 60) / 40 + r.Next(-12, 13), 150 + r.Next(26), 0.75f + (float)r.NextDouble() * 0.4f);
        for (int i = 0; i < 9; i++) Tree(60 + r.Next(w - 120), 182 + r.Next(14), 1.05f);
        foreach (var (x, y, lit) in new[] { (330, 192, true), (424, 202, false), (505, 190, true), (1310, 198, true), (1400, 190, false), (1826, 200, false) }) House(x, y, lit);
        foreach (int x in new[] { 760, 798, 830, 872, 905, 951, 790, 860 }) Mound(x, 182 + (x * 7 % 19));
        Willow(640, 204); Willow(1090, 202); Willow(1600, 206); Willow(1952, 202); Pole(556, 206, true); Pole(1350, 208, true); Pole(1010, 204, false);
        Ramp reed = Ramp.Of(0x44645A);
        for (int i = 0; i < 260; i++) { int x = 6 + r.Next(w - 12); Tuft(c, x, Edge(x) + 6, i % 4 == 0 ? Ramp.Of(0x6A6E54) : reed, 5 + r.Next(9), r); }
        Save("river_far", c, 0, High, "ground");
    }

    static void NearReeds()
    {
        const int High = 3 * Ppu;
        int w = BankTile * Ppu;
        var c = new PixelCanvas(w, High);
        var r = new Random(59);
        Ramp stalk = Ramp.Of(0x22343E), head = Ramp.Of(0x4E4650);
        foreach (int at in new[] { 90, 150, 520, 890, 930, 1010, 1420, 1790, 1850 })
            for (int i = 0; i < 15; i++)
            {
                float x = at + r.Next(-52, 53), tall = 50 + r.Next(66), lean = r.Next(-13, 14);
                c.Stroke(3, 1.4f, x, High + 4, x + lean * 0.4f, High - tall * 0.6f, x + lean, High - tall).Shade(stalk, 0.2f);
                if (i % 2 == 0) c.Oval(x + lean, High - tall, 2.4f, 7).Shade(head, 0.5f); else c.Stroke(2.4f, 1, x + lean * 0.3f, High - tall * 0.5f, x + lean + 14 * Math.Sign(lean + 0.5f), High - tall * 0.66f).Shade(stalk, 0.2f);
            }
        Save("river_near", c, 0, High, "lit");
    }

    /// <summary>A real ferry: wide enough to walk round in, with a rail, cargo and one place that is dry. Its lower left corner is 0, 0 of the world.</summary>
    static void Ferry()
    {
        int High = 8 * Ppu;
        int X(float x) => (int)((x + 1) * Ppu); int Y(float y) => High - (int)(y * Ppu);
        var c = new PixelCanvas(19 * Ppu, High);
        var r = new Random(61);
        PixelCanvas Hull(float g) => c.Blob(X(0.25f - g), Y(4.75f), X(1.2f - g), Y(5.6f + g * 0.6f), X(2.5f - g * 0.6f), Y(6.45f + g), X(4), Y(6.75f + g), X(9), Y(6.85f + g), X(14), Y(6.75f + g), X(16.4f + g * 0.6f), Y(6.4f + g), X(16.8f + g), Y(5.8f), X(16.8f + g), Y(3.2f), X(16.4f + g * 0.6f), Y(2.6f - g), X(14), Y(2.3f - g), X(9), Y(2.2f - g), X(4), Y(2.3f - g), X(2.5f - g * 0.6f), Y(2.65f - g), X(1.2f - g), Y(3.7f - g * 0.6f));
        Hull(0.42f).Fill((x, y, old) => (x + y & 1) == 0 ? 0x780A1028u : 0u);
        c.Blob(X(0.3f), Y(4.7f), X(1.5f), Y(3.0f), X(2.7f), Y(1.95f), X(4.2f), Y(1.5f), X(9), Y(1.3f), X(14), Y(1.4f), X(16.3f), Y(1.7f), X(16.8f), Y(3.2f), X(16.8f), Y(4.4f), X(9), Y(5)).Shade(Ramp.Of(0x5A3A36), 0.1f, true, 0.1f, 0.8f); // the side we see
        for (int k = 0; k < 3; k++) c.Stroke(2, 2, X(1.6f), Y(3.1f) + k * 9, X(2.7f), Y(2.25f) + k * 10, X(4.2f), Y(1.95f) + k * 11, X(9), Y(1.86f) + k * 11, X(14), Y(1.98f) + k * 11, X(16.7f), Y(2.2f) + k * 11).Within().Fill(0x38242E);
        Ramp rim = Ramp.Of(0x7E5240), deck = Ramp.Of(0xA57A54);
        Hull(0.06f).Fill(rim.Line); Hull(0.02f).Fill(rim.Lite); Hull(-0.05f).Fill(rim.Dark);
        const int Row = 16;
        Hull(-0.12f).Fill((x, y, old) =>
        {
            int n = y / Row, off = n * 67 % 97, len = 74 + n * 31 % 44, px = (x + off) % len, ey = y % Row;
            float hue = Noise(n * 3.1f, (x + off) / len * 5.3f, 6);
            uint face = Ink.Mix(deck.Base, hue < 0.5f ? deck.Dark : deck.Lite, Math.Abs(hue - 0.5f) * 0.95f);
            if (ey == Row - 1 || px == 0) return deck.Line;
            if (ey == 0) return Ink.Mix(face, deck.Shine, 0.35f);
            if ((px == 3 || px == len - 3) && (ey == 4 || ey == Row - 6)) return deck.Line;
            if (Noise(x / 17f, y / 3f, 12) > 0.68f) face = Ink.Mix(face, deck.Dark, 0.5f);
            bool dry = Math.Abs(x - X(4.3f)) < 30 + Noise(x / 6f, y / 6f, 2) * 6 && Math.Abs(y - Y(5.05f)) < 19 + Noise(y / 6f, x / 6f, 2) * 5; // wet everywhere but one place
            return dry ? Ink.Mix(face, deck.Shine, 0.3f) : Noise(x / 20f, y / 8f, 19) > 0.6f ? Ink.Mix(face, 0xFF4A6E94, 0.42f) : Ink.Mix(face, 0xFF2A3A5C, 0.2f);
        });
        foreach (float x in new[] { 3.4f, 5.6f, 7.8f, 10.2f, 12.4f, 14.6f }) c.Box(X(x), Y(6.62f) - 16, 6, 18).Shade(rim, 0, true); // rail posts on the far side
        c.Stroke(4, 4, X(2.4f), Y(6.42f) - 12, X(4), Y(6.62f) - 15, X(9), Y(6.7f) - 15, X(14), Y(6.62f) - 15, X(15.8f), Y(6.42f) - 12).Shade(rim, 0.2f, true);
        c.Stroke(5, 4, X(12.6f), Y(6.1f), X(15.2f), Y(5.9f)).Shade(Ramp.Of(0xB08A5C), 0.4f); // the spare oar
        c.Oval(X(3.0f), Y(5.8f), 15, 7).Shade(Rope, 0.6f, true); c.Oval(X(3.0f), Y(5.86f), 7, 3).Fill(0x5A4430);
        for (int i = 0; i < 5; i++) { int fx = X(13.2f) + r.Next(-10, 34), fy = Y(3.4f) + r.Next(-6, 8); c.Oval(fx, fy, 6, 2).Shade(Ramp.Of(0x9AB4C4), 0.6f); c.Dot(fx + 3, fy, 0xFF1A2030); } // somebody's catch
        int bx = X(7.0f), by = Y(6.0f);
        c.Oval(bx, by + 5, 15, 5).Fill(0x2A2030); c.Blob(bx - 13, by + 5, bx - 14, by - 6, bx - 4, by - 9, bx + 4, by - 9, bx + 14, by - 6, bx + 13, by + 5).Shade(Ramp.Of(0xB08C74), 0.6f, true); c.Stroke(2, 2, bx - 4, by - 9, bx - 1, by - 15, bx + 5, by - 12).Fill(0x7A3038);
        c.Blob(X(-0.1f), Y(5.5f), X(0.15f), Y(5.6f), X(0.7f), Y(4.8f), X(0.75f), Y(4.1f), X(0.25f), Y(4.2f)).Shade(rim, 0.5f, true); c.Oval(X(0.05f), Y(5.4f), 5, 5).Shade(Scarlet, 0.6f, true); // the stem, with an eye painted to see the river
        Save("ferry", c, Ppu, High, "ground");

        // The side nearest to us stands up in front of whoever walks behind it.
        Prop("ferry_rail", -566, -44, 566, 8, p =>
        {
            for (int i = -5; i <= 5; i++) p.Box(i * 106 - 5, -40, 10, 44).Shade(rim, 0, true);
            p.Stroke(8, 8, -562, -34, 562, -34).Shade(Ramp.Of(0x94624A), 0.3f, true); p.Stroke(5, 5, -562, -14, 562, -14).Shade(rim, 0.2f, true);
            foreach (int m in new[] { 64, 84 }) p.Box(m, -40, 6, 44).Fill(0xE6E2D0); // two painted marks
            p.Poly(-420, -30, -330, -30, -340, 2, -372, -4, -408, 4).Fill((x, y, old) => old != 0 && old != rim.Line ? old : (x + y) % 5 == 0 || (x - y + 500) % 5 == 0 ? 0xFFBCA880 : old);
        });
        Prop("ferry_mast", -120, -330, 120, 14, p =>
        {
            p.Oval(0, 2, 22, 9).Shade(rim, 0.5f, true); p.Stroke(15, 9, 0, 2, 0, -322).Shade(Wood, 0.05f, true); Grain(p, Wood, 14, -5, 5, -300, -20, 5);
            p.Stroke(7, 7, -108, -232, 108, -244).Shade(Wood, 0.2f, true);
            for (int i = 0; i < 8; i++) p.Oval(-88 + i * 25, -226 - i * 1.4f, 17, 13).Shade(Ramp.Of(i % 2 == 0 ? 0x8A5648 : 0x7C4C44), 0.6f, true); // the sail, rolled up
            for (int i = 0; i < 5; i++) p.Stroke(3, 3, -78 + i * 38, -246 - i * 2, -78 + i * 38, -210 - i * 2).Shade(Rope, 0);
            Binding(p, -7, 7, -90, 3); p.Stroke(2, 2, 2, -300, 60, -150, 112, -8).Shade(Rope, 0); p.Stroke(2, 2, -2, -300, -60, -150, -112, -8).Shade(Rope, 0);
            p.Blob(-24, -140, -8, -150, -4, -122, -12, -112, -26, -116).Shade(Brass, 0.7f, true); // the bell nobody rings
        }, 26);
        Prop("ferry_crates", -74, -96, 66, 14, p =>
        {
            p.Box(-66, -44, 60, 50).Shade(Wood, 0.1f, true, 0.1f, 0.8f); p.Box(-2, -40, 58, 48).Shade(OldWood, 0.1f, true, 0.1f, 0.8f); p.Box(-42, -88, 54, 46).Shade(Ramp.Of(0xA87E54), 0.1f, true, 0.1f, 0.8f);
            foreach (var (x, y) in new[] { (-66f, -44f), (-42f, -88f) }) { p.Stroke(4, 4, x + 4, y + 5, x + 50, y + 42).Within().Fill(Wood.Dark); p.Box(x, y, 60, 5).Within().Fill(Wood.Lite); }
            p.Poly(-46, -90, 16, -90, 22, -62, 4, -70, -14, -60, -30, -70, -50, -62).Shade(Ramp.Of(0x4E6E7A), 0.3f, true); p.Oval(26, -44, 13, 7).Shade(Rope, 0.6f, true); p.Oval(26, -46, 6, 3).Fill(Rope.Line);
        }, 62);
        Prop("ferry_barrel", -36, -74, 36, 12, p =>
        {
            Ramp iron = Ramp.Of(0x5A6078);
            p.Blob(-22, -62, 22, -62, 31, -28, 24, 6, -24, 6, -31, -28).Shade(Wood, 0.1f, true); p.Oval(0, -60, 21, 8).Shade(OldWood, 0.4f, true); p.Oval(0, -60, 15, 5).Fill(0x3A5870);
            p.Box(-34, -44, 68, 5).Within().Shade(iron, 0); p.Box(-34, -12, 68, 5).Within().Shade(iron, 0);
        }, 30);
        // Ben Tro at night, coming in over the bow. Its right edge is where the boat will stop.
        Prop("river_pier", -720, -190, 0, 420, p =>
        {
            for (int i = 0; i < 6; i++) foreach (int y in new[] { 26, 250 }) p.Box(-690 + i * 132, y, 18, 130).Shade(OldWood.Darker(0.3f), 0, true);
            p.Box(-720, -30, 712, 230).Shade(OldWood, 0, true, 0.05f, 0.95f);
            for (int i = 0; i < 24; i++) p.Box(-720 + i * 30, -30, 27, 230).Within().Shade(Ramp.Of(i * 7 % 3 == 0 ? 0x7A5E50 : i % 2 == 0 ? 0x8C6A54 : 0x846450), 0.1f);
            p.Box(-720, 192, 712, 10).Within().Fill(OldWood.Line);
            foreach (int x in new[] { -28, -300 }) { p.Box(x, -60, 16, 60).Shade(Wood, 0, true); p.Stroke(5, 5, x - 4, -36, x + 20, -30).Shade(Rope, 0); }
        });
    }

    static void Climber() => Prop("foe_climber", -84, -190, 84, 18, c =>
    {
        Ramp skin = Ramp.Of(0x8E9EB4), coat = Ramp.Of(0x57506C), sash = Ramp.Of(0x7C4650), weed = Ramp.Of(0x46664E), straw = Ramp.Of(0xA08E66);
        c.Oval(0, 7, 50, 9).Fill(0x3E6A86); // it brings its own puddle
        c.Poly(-24, -112, 22, -114, 30, -60, 38, 2, 24, -6, 12, 9, -4, -4, -20, 9, -36, 0, -30, -56).Shade(coat, 0.3f, true, 0.28f, 0.6f);
        for (int i = 0; i < 4; i++) c.Stroke(2, 2, -16 + i * 11, -92, -24 + i * 15, -4).Within().Fill(coat.Dark);
        c.Stroke(9, 9, -28, -66, 0, -60, 30, -68).Within().Shade(sash, 0.1f);
        c.Stroke(12, 9, -20, -104, -46, -96, -68, -112).Shade(coat, 0.2f, true); c.Stroke(7, 5, -66, -110, -78, -122).Shade(skin, 0.3f, true); // reaches
        c.Stroke(12, 9, 20, -104, 38, -76, 34, -44).Shade(coat, 0.2f, true); c.Stroke(7, 5, 34, -46, 38, -28).Shade(skin, 0.3f, true);
        foreach (int f in new[] { -5, 0, 5 }) { c.Stroke(3, 1.6f, -77, -120, -82 + f * 0.4f, -130 + f).Shade(skin, 0); c.Stroke(3, 1.6f, 38, -30, 38 + f, -18).Shade(skin, 0); }
        c.Oval(0, -128, 18, 20).Shade(skin, 0.6f, true); foreach (float x in new[] { -8f, 5f }) { c.Oval(x, -127, 4, 5).Fill(0x131A2C); c.Dot(x, -127, 0xFFCFF2FF); } c.Oval(-2, -115, 5, 4).Fill(0x131A2C); // the mouth is open: it talks
        for (int i = 0; i < 8; i++) { float x = -20 + i * 5.6f; if (i > 1 && i < 6) continue; c.Stroke(5, 2, x * 0.8f, -138, x * 1.1f, -112, x * 1.2f + (i % 2 == 0 ? 3 : -3), -84 + i % 3 * 6).Shade(i % 3 == 0 ? weed : Ramp.Of(0x262C40), 0.2f); }
        c.Poly(-40, -138, -8, -168, 6, -168, 38, -142, 20, -140, 12, -146, 0, -138, -16, -142).Shade(straw, 0.4f, true); c.Stroke(2, 2, -26, -142, -4, -164).Within().Fill(straw.Dark); // a ferry passenger's hat, broken
        c.Stroke(3, 3, -12, -58, -9, -40, -12, -30).Fill(0x7A3038); for (int i = 0; i < 3; i++) c.Oval(-11, -44 + i * 8, 4, 3).Shade(Brass, 0.6f); // the fare, still on its string
        for (int i = 0; i < 5; i++) c.Stroke(2, 1, -32 + i * 16, 2, -34 + i * 17, 15).Fill(0xA8D8EC);
    }, 42);

    // ---- the dock ----

    static void Dock()
    {
        var c = new PixelCanvas(DockWide, GH);
        var r = new Random(67);
        int far = DockWide;
        Earth(c, Steps(0x5C5A5C, 0x6E6862, 0x82786A, 0x968A74), 67, 74, 24);
        Water(c, DayWater, Shore, r, 0xFFBCE6E2);
        // grass comes in from below, mud from the river
        for (int y = Shore; y < GH; y++) for (int x = 0; x < far; x++)
        {
            float edge = Gy(0.15f) + (Hills(x / 60f, y / 40f, 31) - 0.5f) * 90, side = Math.Min(x - Gx(-0.3f), Gx(28.3f) - x) + (Hills(x / 40f, y / 50f, 35) - 0.5f) * 70;
            float green = Math.Max((y - edge) / 26f, -side / 26f);
            if (green > (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16) c.Put(x, y, Pick(Steps(0x4E6A50, 0x5E7E58, 0x729262), (Hills(x / 34f, y / 14f, 41) - 0.2f) * 1.5f, x, y));
        }
        // the old paving: a street along the river, broken at its edges
        Ramp stone = Ramp.Of(0x98A0AA);
        var street = new PixelCanvas(far, GH);
        for (int y = Gy(6.35f); y < Gy(2.5f); y++) for (int x = 0; x < far; x++) street.Put(x, y, 0xFF000000);
        var paved = new PixelCanvas(far, GH);
        Slabs(paved, stone, r, Gy(6.35f), Gy(2.3f), 0, far, 26, 34, 66, 0.12f);
        for (int y = Gy(6.35f); y < Gy(2.3f); y++) for (int x = 0; x < far; x++)
        {
            float gap = Math.Min(y - Gy(6.35f), Gy(2.3f) - y) / 34f + (Noise(x / 38f, y / 30f, 71) - 0.35f) * 1.5f;
            if (gap > 0.16f) c.Put(x, y, paved.At(x, y)); else if (gap > 0.08f) c.Put(x, y, Ink.Mix(c.At(x, y), 0xFF2A2A40, 0.4f));
        }
        // ways out: down to the fields, up into the wood, along to the old pier
        void Path(params float[] xy)
        {
            for (int y = Gy(6.4f); y < GH; y++) for (int x = 0; x < far; x++)
            {
                float d = 9;
                for (int i = 0; i + 3 < xy.Length; i += 2)
                {
                    float ax = Gx(xy[i]), ay = Gy(xy[i + 1]) * 1.7f, bx = Gx(xy[i + 2]) - ax, by = Gy(xy[i + 3]) * 1.7f - ay, t = Math.Max(0, Math.Min(1, ((x - ax) * bx + (y * 1.7f - ay) * by) / (bx * bx + by * by))), dx = x - ax - bx * t, dy = y * 1.7f - ay - by * t;
                    d = Math.Min(d, (float)Math.Sqrt(dx * dx + dy * dy) / 38);
                }
                float edge = 1 + (Hills(x / 22f, y / 11f, 73) - 0.5f) * 0.9f - d;
                if (edge > (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16 * 0.3f) c.Put(x, y, Pick(Steps(0x7C6A56, 0x90795E, 0xA48C6A), Hills(x / 24f, y / 9f, 9) * 1.2f, x, y));
            }
        }
        Path(5.6f, 2.4f, 5.4f, 0.6f, 6.4f, -4); Path(26.4f, 4.4f, 28.4f, 4.5f, 34, 5.4f); Path(1.6f, 3.1f, -0.4f, 3.0f, -6, 2.2f);
        for (int i = 0; i < 26; i++) Puddle(c, r.Next(Gx(0.4f), Gx(27.6f)), r.Next(Shore + 96, Gy(0.4f)), 12 + r.Next(20), 4 + r.Next(5), 0xFF46607E, 0xFFA8CCDA);
        // cart tracks along the street
        foreach (float ty in new[] { 3.6f, 3.0f }) for (int x = Gx(1); x < Gx(27.4f); x++) { int y = Gy(ty) + (int)(Math.Sin(x / 70f) * 5); if (Noise(x / 12f, ty, 77) < 0.34f) continue; for (int k = 0; k < 4; k++) c.Put(x, y + k, Ink.Mix(c.At(x, y + k), 0xFF3A3440, k == 3 ? 0.2f : 0.4f)); }
        // the boardwalk
        for (int y = 0; y < 16; y++) for (int x = 0; x < far; x++) c.Put(x, Shore - 16 + y, Ink.Mix(c.At(x, Shore - 16 + y), 0xFF101A34, y / 24f));
        Ramp plank = Ramp.Of(0x96704E);
        int walk = Gy(6.75f);
        for (int x = 0; x < far;)
        {
            int l = 17 + r.Next(12), end = walk - 6 + r.Next(13); Ramp k = r.Next(4) == 0 ? plank.Darker(0.16f) : r.Next(5) == 0 ? Ramp.Of(0xA88460) : plank;
            bool missing = r.Next(31) == 0;
            for (int px = x; px < Math.Min(far, x + l); px++) for (int y = Shore - 5; y < end; y++)
            {
                uint v = missing && y > Shore + 30 && y < end - 18 ? 0xFF1E2A40 : px == x + l - 1 || y >= end - 2 ? k.Line : y == Shore - 5 ? k.Shine : px == x ? k.Lite : Noise(px / 2f, y / 15f, 81) > 0.72f ? k.Dark : (y - Shore) % 40 < 2 ? Ink.Mix(k.Base, k.Dark, 0.6f) : k.Base;
                c.Put(px, y, Noise(px / 26f, y / 10f, 83) > 0.66f ? Ink.Mix(v, 0xFF3E5876, 0.3f) : v);
            }
            for (int px = x; px < Math.Min(far, x + l); px++) for (int y = 0; y < 5; y++) c.Put(px, end + y, Ink.Mix(c.At(px, end + y), 0xFF14122A, 0.5f - y * 0.09f));
            foreach (int ny in new[] { Shore + 4, Shore + 44 }) { c.Put(x + 3, ny, k.Line); c.Put(x + l - 5, ny, k.Line); }
            if (r.Next(6) == 0) for (int q = 0; q < 14; q++) for (int s = 0; s < 6; s++) c.Put(x + s, Shore - 4 - q, s == 5 || q > 11 ? plank.Line : s == 0 ? plank.Lite : plank.Dark); // mooring stump
            x += l;
        }
        // the floor of the store
        for (int y = Gy(8.5f); y < Gy(5.5f); y++) for (int x = Gx(22.7f); x < Gx(28.2f); x++)
        {
            int row = (y - Gy(8.5f)) / 15, ey = (y - Gy(8.5f)) % 15, px = (x + row * 53) % 88;
            uint v = ey == 14 || px == 0 ? OldWood.Line : ey == 0 ? OldWood.Lite : Noise(x / 14f, y / 3f, 85) > 0.62f ? OldWood.Dark : OldWood.Base;
            c.Put(x, y, y > Gy(5.5f) - 5 ? OldWood.Line : Ink.Mix(v, 0xFF241E34, 0.18f + 0.3f * Math.Max(0, (Gy(7.4f) - y) / 60f)));
        }
        for (int y = 0; y < 15; y++) for (int x = Gx(22.7f); x < Gx(28.2f); x++) c.Put(x, Gy(5.5f) + y, y < 8 ? ((x - Gx(22.7f)) % 74 < 9 ? OldWood.Dark : 0xFF241E2E) : Ink.Mix(c.At(x, Gy(5.5f) + y), 0xFF14122A, 0.5f - (y - 8) * 0.06f)); // it stands on short legs
        for (int i = 0; i < 90; i++) { int x = r.Next(Gx(23), Gx(28)), y = r.Next(Gy(7.6f), Gy(5.6f)); for (int k = 0; k < 6; k++) c.Put(x + k, y - k % 2, Straw.Lite); } // where somebody has slept
        // what a working landing leaves about, along the edges and out of the way
        int[] kinds = { 0, 1, 2, 3, 4, 5, 6, 1, 0, 3, 5, 2, 4, 0, 6, 1, 4 };
        float[] at = { -4.8f, 5.9f, -2.2f, 6.1f, -5.0f, 4.6f, -2.0f, 1.0f, -4.4f, 0.8f, -2.6f, -1.6f, 29.6f, 2.4f, 31.8f, 6.0f, 30.4f, 6.2f, 30.2f, 0.4f, 32.2f, 2.4f, 29.7f, -1.6f, 3.0f, -2.6f, 14.8f, -2.4f, 10.6f, -1.8f, 19.6f, -2.0f, 23.4f, -2.6f };
        for (int i = 0; i < kinds.Length; i++) Goods(c, r, kinds[i], Gx(at[i * 2]), Gy(at[i * 2 + 1]));
        for (int i = 0; i < 230; i++)
        {
            int x = r.Next(6, far - 6), y = r.Next(walk + 14, GH - 4); bool open = x > Gx(0.4f) && x < Gx(27.6f) && y < Gy(0.5f);
            if (open && i % 7 != 0) continue;
            Tuft(c, x, y, Ramp.Of(i % 5 == 0 ? 0x9A9A62 : 0x5E8A58), 4 + r.Next(4), r); if (i % 6 == 0) Flower(c, x + 4, y - 3, i % 4 == 0 ? 0xFFF0E8D0 : 0xFFE8B0C0);
        }
        for (int i = 0; i < 80; i++) Pebble(c, r.Next(far), r.Next(walk + 14, GH), 1 + r.Next(3), Ramp.Of(0x8A8E90));
        for (int i = 0; i < 14; i++) { int x = r.Next(Gx(1), Gx(27)), y = r.Next(Shore + 10, walk - 8); c.Oval(x, y, 4, 1.6f).Shade(Ramp.Of(0x9AB4C4), 0.6f); } // small fish that fell out of a net
        Floor("ground", c);

        // The line he has scratched across the dock, from the boards down to the grass.
        var line = new PixelCanvas(26, (int)(8.1f * Ppu));
        for (int y = 0; y < line.H; y++)
        {
            int x = 12 + (int)Math.Round((Noise(1, y / 26f, 91) - 0.5f) * 7);
            if (Noise(3, y / 9f, 92) < 0.12f) continue;
            line.Put(x - 2, y, 0x78E8DCC4); line.Put(x - 1, y, 0xD03A3040); line.Put(x, y, 0xFF2A2234); line.Put(x + 1, y, 0xA0E8D8B8);
            if (Noise(5, y / 4f, 93) > 0.7f) { line.Put(x + 3 + y % 3, y, 0xB4C8B898); line.Put(x - 4 - y % 2, y, 0x90C8B898); }
        }
        Save("dock_line", line, 13, line.H, "ground");

        Prop("dock_store", -250, -330, 250, 30, p =>
        {
            Ramp wall = Ramp.Of(0x6A5650), roof = Ramp.Of(0x5C6A70), beam = Ramp.Of(0x7E5C48);
            p.Box(-236, -190, 472, 196).Shade(wall, 0, true, 0.05f, 0.9f);
            for (int i = 0; i < 24; i++) { p.Box(-236 + i * 20, -190, 2, 196).Within().Fill(wall.Line); if (i % 4 == 1) p.Box(-232 + i * 20, -190, 15, 196).Within().Shade(wall.Darker(0.15f), 0.05f); }
            p.Box(-60, -132, 96, 138).Shade(beam, 0, true); p.Box(-52, -124, 80, 130).Fill(0x1E1A2A); p.Box(-52, -124, 38, 130).Shade(OldWood, 0.1f, true); // a door left half open
            p.Oval(8, -40, 34, 60).Within().Fill((x, y, old) => old == 0xFF1E1A2Au ? Ink.Mix(old, 0xFFE89A4A, 0.34f) : old);
            foreach (int x in new[] { 66, 150 }) { p.Box(x, -104, 72, 5).Shade(beam, 0, true); p.Box(x, -58, 72, 5).Shade(beam, 0, true); for (int i = 0; i < 4; i++) { p.Blob(x + 6 + i * 17, -104, x + 5 + i * 17, -118, x + 11 + i * 17, -124, x + 17 + i * 17, -118, x + 16 + i * 17, -104).Shade(Ramp.Of(new[] { 0x9A6248, 0x6A8088, 0xB89A6C, 0x7E8A5A }[(i + x) % 4]), 0.5f, true); p.Box(x + 5 + i * 17, -76, 13, 18).Shade(Ramp.Of(new[] { 0x8A6A50, 0x9A4A44, 0x4A7480, 0xB08C68 }[(i * 3 + x) % 4]), 0.2f, true); } }
            foreach (int x in new[] { -210, -150 }) { p.Oval(x, -84, 20, 26).Shade(Rope, 0.5f, true); p.Oval(x, -84, 9, 14).Fill(wall.Line); }
            p.Poly(-250, -176, 250, -176, 214, -318, -214, -318).Shade(roof, 0.25f, true, 0.2f, 0.7f);
            for (int row = 0; row < 7; row++) for (int i = -13; i <= 13; i++) p.Oval(i * 19 + row % 2 * 9, -304 + row * 20, 10, 8).Within().Fill((x, y, old) => (x + y) % 9 == 0 ? roof.Lite : (y & 7) == 0 ? roof.Line : old);
            p.Stroke(11, 11, -216, -318, 216, -318).Shade(beam, 0.2f, true); p.Box(-250, -182, 500, 9).Shade(beam, 0.1f, true); Mossy(p, -120, -250, 70, 30, 12); Mossy(p, 150, -210, 60, 24, 14);
            p.Box(-34, -168, 48, 22).Shade(Ramp.Of(0xA87E54), 0, true); p.Stroke(3, 3, -26, -160, -12, -152).Fill(0x3A2430); p.Stroke(3, 3, -4, -162, 6, -152).Fill(0x3A2430);
        });
        Prop("dock_post", -30, -212, 30, 16, p => { p.Blob(-24, 8, -22, -8, 0, -13, 22, -8, 24, 8, 0, 14).Shade(Rock.Darker(0.2f), 0.4f, true); p.Stroke(17, 15, 0, 0, 0, -206).Shade(OldWood, 0.05f, true); Grain(p, OldWood, 12, -7, 7, -190, -20, 5); Binding(p, -10, 10, -120, 3); }, 26);
        Prop("dock_crates", -70, -130, 74, 16, p =>
        {
            void Crate(float x, float y, float s, Ramp k) { p.Box(x, y - s, s, s).Shade(k, 0.1f, true, 0.1f, 0.8f); p.Box(x, y - s - 12, s, 13).Shade(Ramp.Of(0xB98A5A), 0, true); p.Stroke(4, 4, x + 4, y - s + 5, x + s - 5, y - 5).Within().Fill(k.Dark); p.Stroke(4, 4, x + s - 5, y - s + 5, x + 4, y - 5).Within().Fill(k.Lite); }
            Crate(-62, 8, 58, Wood); Crate(2, 10, 60, OldWood); Crate(-36, -56, 52, Wood);
            p.Poly(12, -62, 66, -62, 70, -34, 52, -42, 34, -32, 14, -42).Shade(Ramp.Of(0x6A4A5C), 0.3f, true);
        }, 64);
        Prop("dock_hoist", -46, -250, 96, 18, p =>
        {
            p.Blob(-34, 10, -30, -12, 0, -18, 30, -12, 34, 10, 0, 18).Shade(Rock.Darker(0.15f), 0.4f, true); p.Stroke(20, 16, 0, 0, 0, -238).Shade(Wood, 0.05f, true); Grain(p, Wood, 16, -8, 8, -220, -20, 6);
            p.Stroke(10, 8, -30, -196, 88, -240).Shade(OldWood, 0.2f, true); p.Stroke(5, 5, 3, -150, 46, -222).Shade(OldWood, 0.1f, true); Binding(p, -11, 11, -206, 3);
            p.Stroke(2, 2, 82, -236, 82, -150).Fill(Rope.Base); p.Stroke(5, 4, 82, -152, 90, -142, 84, -130, 76, -136).Shade(Ramp.Of(0x5A6078), 0.4f, true); Mossy(p, 0, -6, 30, 18, 8);
        }, 40);
        // As it was found, as it was left, and the three ways it can look later.
        foreach (string state in new[] { "", "_bare", "_answered", "_kept", "_given" }) Prop("dock_grave" + state, -40, -62, 44, 16, p =>
        {
            bool tied = state == "" || state == "_kept";
            if (state == "_answered") { p.Oval(0, 4, 39, 11).Fill(0x3E6A86); p.Oval(-6, 3, 26, 7).Within().Fill(0x5E93AC); }
            Ramp soil = Ramp.Of(0x6E5E50);
            p.Blob(-34, 8, -26, -8, -4, -15, 18, -12, 34, 6, 0, 14).Shade(soil, 0.6f, true); Mossy(p, -8, -4, 20, 9, 22);
            p.Poly(-14, -8, -16, -46, -8, -54, 6, -56, 13, -48, 12, -7).Shade(Ramp.Of(0x9A7A5C), 0.2f, true); Grain(p, OldWood, 5, -10, 9, -46, -16, 7);
            foreach (int y in new[] { -40, -32, -24 }) p.Stroke(2, 2, -7, y, 5, y + 1).Fill(0x3A2A30);
            if (tied) { p.Stroke(3, 3, -16, -48, 13, -46).Shade(Scarlet, 0.2f); p.Stroke(2, 2, 10, -46, 17, -34, 14, -26).Fill(0xC2464A); p.Stroke(2, 2, 10, -46, 22, -38).Fill(0xE07A6A); } // two strands, twisted into one
            Flower(p, 24, 0, 0xFFF0E8D0);
            if (state == "_answered") foreach (var (x, y) in new[] { (-28, 6), (6, 11), (32, 4) }) p.Stroke(2, 1, x - 5, y, x + 5, y).Fill(0xA8D8EC);
            if (state == "_kept")
            {
                p.Blob(18, 9, 20, 1, 30, 1, 33, 9, 26, 12).Shade(Ramp.Of(0x9A6248), 0.4f, true); p.Oval(26, -4, 5, 8).Fill(0xFFB04A); p.Oval(26, -2, 2, 5).Fill(0xFFF3C0); // a small lamp of its own
                foreach (var (x, y) in new[] { (-30, 8), (-24, 11), (-17, 12), (-10, 11), (-22, 5) }) p.Oval(x, y, 3, 2).Shade(Rock, 0.5f); // pebbles laid out like a boat
            }
            if (state == "_given")
            {
                foreach (var (x0, y0, x1, y1) in new[] { (-7, -44, 6, -45), (0, -48, -1, -36), (-6, -36, 6, -36), (-6, -30, -1, -18), (5, -30, 0, -24), (-7, -22, 7, -21) }) p.Stroke(2, 2, x0, y0, x1, y1).Within().Fill(0xF4E2B8); // fresh cuts, still pale
                Mossy(p, 0, 8, 30, 6, 30); Flower(p, -26, 4, 0xFFF0E8D0); Flower(p, -14, 9, 0xFFE8C46A); Flower(p, 12, 10, 0xFFF0E8D0);
            }
        }, 34);
        Sitters();
    }

    /// <summary>Who may be found sitting there: mostly rain, with somebody's shape in it. One for each way a life can begin.</summary>
    static void Sitters()
    {
        Ramp pale = Ramp.Of(0xA9BCCB), hair = Ramp.Of(0x4C5C78), white = Ramp.Of(0xC9D6DE);
        void Sit(string name, Ramp robe, Action<PixelCanvas> behind, Action<PixelCanvas> before) => Prop(name, -52, -128, 52, 16, p =>
        {
            behind(p);
            p.Blob(-42, 8, -40, -10, -22, -22, 0, -24, 22, -22, 40, -10, 42, 8, 18, 14, -18, 14).Shade(robe, 0.35f, true); // knees out to both sides
            p.Poly(-19, -72, 19, -72, 25, -16, -25, -16).Shade(robe, 0.25f, true); p.Stroke(3, 3, -11, -72, 2, -50, 3, -22).Within().Fill(robe.Dark); p.Stroke(3, 3, 11, -72, 1, -52).Within().Fill(robe.Lite);
            p.Stroke(11, 9, -19, -66, -29, -40, -11, -22).Shade(robe, 0.2f, true); p.Stroke(11, 9, 19, -66, 29, -40, 11, -22).Shade(robe, 0.2f, true);
            p.Oval(-8, -20, 6, 4).Shade(pale, 0.4f); p.Oval(8, -20, 6, 4).Shade(pale, 0.4f);
            p.Box(-5, -80, 10, 10).Shade(pale, 0); p.Oval(0, -91, 13, 15).Shade(pale, 0.5f, true);
            foreach (int x in new[] { -5, 5 }) p.Stroke(2, 2, x - 2, -90, x + 2, -90).Fill(0x33405C); p.Stroke(2, 1, -3, -82, 3, -82).Fill(0x7C8CA2); // eyes lowered
            before(p);
        }, 0, "lit", false);
        Sit("past_father", Ramp.Of(0x6B7F8C), p => { }, p =>
        {
            for (int i = 0; i < 9; i++) p.Stroke(3, 2, -20 + i * 5, -70, -30 + i * 7.5f, -34 - i % 2 * 5).Fill(i % 2 == 0 ? 0x8E9A8E : 0x74827E); // a rain cape of leaves
            p.Oval(0, -101, 14, 8).Shade(hair, 0.3f, true); p.Poly(-30, -98, 0, -122, 30, -98, 0, -103).Shade(Ramp.Of(0xA3A48E), 0.4f, true);
        });
        Sit("past_master", Ramp.Of(0x8797A8), p => { }, p =>
        {
            p.Oval(0, -103, 14, 8).Shade(white, 0.4f, true); p.Oval(0, -114, 6, 6).Shade(white, 0.4f, true); p.Stroke(2, 2, -9, -113, 9, -115).Fill(0x5A6A84);
            p.Blob(-8, -83, 8, -83, 6, -66, 0, -54, -6, -66).Shade(white, 0.4f, true);
            p.Stroke(5, 5, -40, -14, 42, -17).Shade(Ramp.Of(0x55647E), 0.3f, true); p.Stroke(3, 3, 20, -21, 22, -11).Fill(0xC4B07E); // a sword over the knees
        });
        Sit("past_mother", Ramp.Of(0x5F8A96), p =>
        {
            p.Oval(0, 8, 48, 8).Fill(0x3E6A86); p.Blob(-15, -100, 15, -100, 22, -60, 17, -30, 6, -40, -8, -58, -15, -72).Shade(hair, 0.3f, true); // cut short on one side
        }, p =>
        {
            p.Oval(0, -102, 15, 9).Shade(hair, 0.4f, true); p.Stroke(6, 4, -12, -100, -15, -84).Shade(hair, 0.2f); p.Stroke(6, 4, 12, -100, 17, -76, 20, -56).Shade(hair, 0.2f);
            foreach (var (x, y) in new[] { (-14, -24), (-18, -28), (14, -24), (18, -28), (-22, -33), (22, -33) }) p.Oval(x, y, 2.4f, 2).Fill(0xC6F0E8); // scales at the wrists
            foreach (int x in new[] { -34, 4, 30 }) p.Stroke(2, 1, x - 6, 10, x + 6, 10).Fill(0xA8D8EC);
        });
    }

    /// <summary>Every way the mound can look, large, for people to judge.</summary>
    static void GraveSheet(string file)
    {
        Everything();
        PixelCanvas s = Paper(8 * 60, 76, 0xFF7C7466); int n = 0;
        foreach (string name in new[] { "dock_grave", "dock_grave_bare", "dock_grave_answered", "dock_grave_kept", "dock_grave_given", "past_father", "past_master", "past_mother" }) { Art a = made[name]; Lay(s, a.C, 30 + n++ * 60 - (int)Math.Round(a.X), 64 - (int)Math.Round(a.Y)); }
        Png(file, s.Px, s.W, s.H, 3);
    }

    static void OpeningArt() { RiverWater(); FarBank(); NearReeds(); Ferry(); Climber(); Dock(); }

    /// <summary>The boat or the dock put together as the game shows them. at is the middle of the view.</summary>
    static void OpeningScene(string what, string file)
    {
        Everything();
        bool boat = what == "boat"; int W = boat ? 800 : 1500, H = 456;
        float cx = boat ? 8.6f : 14, cy = 4.6f;
        PixelCanvas s = Paper(W, H);
        int X(float x) => (int)Math.Round((x - cx) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - cy) * 42);
        void Put(string name, float x, float y) { Art p = made[name]; Lay(s, p.C, X(x) - (int)Math.Round(p.X), Y(y) - (int)Math.Round(p.Y)); }
        var things = new List<(float y, Action draw)>();
        void Thing(string name, float x, float y) => things.Add((y, () => Put(name, x, y)));
        void Who(Look k, float x, float y, Facing f, float angle = 99) => things.Add((y, () => { PixelCanvas c = Person(k, new Pose { Facing = f, Time = 2.3f, HasBlade = k.Weapon != null, BladeAngle = angle == 99 ? Puppet.RestAngle(f) : angle }); Lay(s, made["shadow"].C, X(x) - 17, Y(y) - 7); Lay(s, c, X(x) - (int)c.OriginX, Y(y) - (int)c.OriginY); }));
        Look self = Wardrobe.Self("sex.female", "face.gentle", "skin_tone.fair", "hair.half_up", "build.even", "outer.wide_sleeve");
        if (boat)
        {
            for (int i = -1; i < 2; i++) Put("river_water", i * RiverTile, 0);
            Put("river_far", -8, 7.5f); Put("ferry", 0, 0);
            Thing("ferry_mast", 9, 4.8f); Thing("ferry_crates", 5.9f, 2.95f); Thing("ferry_barrel", 12.4f, 2.95f); Thing("ferry_rail", 9, 2.6f); Thing("lamp_post", 11, 6.15f); things.Add((6.14f, () => Put("lantern_lit", 11.285f, 7.35f)));
            Who(Wardrobe.Ferryman, 14.6f, 4.7f, Facing.Left); Who(self, 7.6f, 4.4f, Facing.Left, 2.9f); Thing("foe_climber", 5.2f, 4.6f); Thing("river_near", -8, -2.2f);
        }
        else
        {
            Put("ground", 0, 0); Put("dock_line", 16.2f, 0.3f);
            foreach (var (n, x, y) in new[] { ("column", 7f, 5.2f), ("column", 11.5f, 3.6f), ("dock_crates", 18.6f, 6.4f), ("dock_crates", 19.2f, 2.6f), ("dock_hoist", 22.4f, 4.6f), ("dock_post", 23.6f, 7.6f), ("dock_post", 26.9f, 7.6f), ("dock_store", 25.3f, 8.5f), ("dock_grave", 25.9f, 1.3f), ("boat", 2.7f, 9.55f), ("boat", 20.4f, 9.7f), ("net_rack", 5.4f, 8.06f), ("rice_sacks", 1.0f, 5f), ("lamp_post", 0.7f, 8.3f), ("lamp_post", 16.6f, 8.2f), ("lamp_post", 9.4f, 8.1f) }) Thing(n, x, y);
            Who(Wardrobe.Ferryman, 2.4f, 7.9f, Facing.Front); Who(self, 20.4f, 4.4f, Facing.Left, 2.9f); Who(Wardrobe.Duelist, 13.5f, 4.6f, Facing.Right); Who(Wardrobe.Of("herbalist").Look, 16.4f, 7.3f, Facing.Front); Who(Wardrobe.Of("healer").Look, 10.5f, 1.1f, Facing.Front); Who(Wardrobe.Of("fisher").Look, 4.4f, 8f, Facing.Front); Who(Wardrobe.Of("porter").Look, 1.4f, 4.7f, Facing.Front);
        }
        things.Sort((a, b) => b.y.CompareTo(a.y));
        foreach (var t in things) t.draw();
        Png(file, s.Px, W, H, 1);
    }
}
