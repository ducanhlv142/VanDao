using System;
using VanDao;

/// <summary>What marks an eye of the vein, the nails in three of them, and what they are worth.</summary>
static partial class ArtGen
{
    static void VeinArt() { VeinProps(); VeinItems(); }

    static void VeinProps()
    {
        // A ring of whatever grows there, wide enough to sit in, with nothing in the middle.
        void Ring(string name, int seed, Action<PixelCanvas, Random, int, int, double> each, int many)
        {
            var c = new PixelCanvas(104, 64); var r = new Random(seed);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 104; x++)
            {
                float d = (float)Math.Sqrt(Math.Pow((x - 52) / 40.0, 2) + Math.Pow((y - 34) / 22.0, 2));
                if (d < 1 && (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16 < (1 - d) * 0.9f) c.Put(x, y, 0x5A9FF0D8);
            }
            for (int i = 0; i < many; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI * 2 / many + r.NextDouble() * 0.12, far = 0.9 + r.NextDouble() * 0.2;
                each(c, r, 52 + (int)(Math.Cos(a) * 40 * far), 35 + (int)(Math.Sin(a) * 21 * far), a);
            }
            Save(name, c, 52, 34, "ground");
        }
        Ramp blade = Ramp.Of(0x7FB45E), moss = Ramp.Of(0x6E9A62), shell = Ramp.Of(0xE8CDB4);
        Ring("vein_ring_plain", 31, (c, r, x, y, a) =>
        {
            Tuft(c, x, y + 2, r.Next(3) == 0 ? Ramp.Of(0x9CC46A) : blade, 6 + r.Next(5), r);
            if (r.Next(3) != 0) return;
            uint petal = new[] { 0xFFF4F0FFu, 0xFFB8E8FFu, 0xFFFFE0A0u }[r.Next(3)]; int h = 7 + r.Next(3);
            c.Put(x, y - h, 0xFFFFD25A); c.Put(x - 1, y - h, petal); c.Put(x + 1, y - h, petal); c.Put(x, y - h - 1, petal); c.Put(x, y - h + 1, petal);
        }, 34);
        Ring("vein_ring_coast", 32, (c, r, x, y, a) =>
        {
            float s = 2.2f + (float)r.NextDouble() * 1.8f; Ramp k = r.Next(3) == 0 ? Ramp.Of(0xB4C8D4) : r.Next(2) == 0 ? shell : Ramp.Of(0xD89A84);
            c.Oval(x, y, s + 1, s).Shade(k, 0.8f, true); c.Put(x - (int)Math.Round(Math.Cos(a) * 2), y - (int)Math.Round(Math.Sin(a)), 0xFF5A3E48); // every mouth turned inwards
        }, 27);
        Ring("vein_ring_town", 33, (c, r, x, y, a) =>
        {
            for (int i = 0; i < 9; i++) { int px = x + r.Next(-4, 5), py = y + r.Next(-2, 3); c.Put(px, py, moss.Base); c.Put(px + 1, py, i % 3 == 0 ? moss.Lite : moss.Base); c.Put(px, py + 1, moss.Dark); }
            if (r.Next(4) == 0) { c.Put(x, y - 2, 0xFFE8F4C8); c.Put(x, y - 1, moss.Lite); }
        }, 30);

        Ramp iron = Ramp.Of(0x6E6478), rust = Ramp.Of(0x9A5A48);
        void Nail(string name, float high)
        {
            Prop(name, -44, -high - 34, 44, 26, c =>
            {
                c.Blob(-34, 8, -22, -6, 0, -10, 24, -6, 34, 8, 0, 18).Shade(Ramp.Of(0x6A5648), 0.3f, true); // the ground it split
                float lean = high * 0.14f;
                c.Poly(-9, 6, -11 + lean, -high, 11 + lean, -high, 9, 6).Shade(iron, 0.5f, true, 0.3f, 0.6f);
                for (float y = -8; y > -high + 6; y -= 11) { float x = -y / high * lean; c.Stroke(2, 2, x - 5, y, x + 1, y - 5).Within().Fill(0xE8D9B4); c.Stroke(2, 1.5f, x + 1, y - 1, x + 5, y - 6).Within().Fill(0xC8B490); } // every stroke falls to the left
                c.Blob(-22 + lean, -high + 2, -24 + lean, -high - 10, -8 + lean, -high - 18, 12 + lean, -high - 17, 25 + lean, -high - 7, 20 + lean, -high + 3).Shade(rust, 0.4f, true, 0.35f, 0.65f);
                c.Stroke(3, 3, -12 + lean, -high - 10, 2 + lean, -high - 13).Within().Fill(iron.Shine);
                c.Stroke(2, 2, -20, 8, -30, 14).Fill(0x2A2030); c.Stroke(2, 2, 14, 8, 26, 16).Fill(0x2A2030); c.Stroke(2, 2, 2, 10, -4, 18).Fill(0x2A2030);
            });
        }
        Nail("vein_nail", 74); Nail("vein_nail_deep", 12);
        Soft("vein_glow", 112, 68, 0x8FF4DC, 1, 7);
    }

    static void VeinItems()
    {
        Ramp hide = Ramp.Of(0x7A5240), iron = Ramp.Of(0x7A7088), red = Ramp.Of(0xC04438), tin = Ramp.Of(0xB8BCCC), jade = Ramp.Of(0x7FE0C0);
        Item("weapon_ladle", c =>
        {
            c.Set(0, 0, 45); c.Stroke(6, 6, -50, 0, 12, 0).Shade(iron, 0.5f); c.Stroke(9, 8, -52, 0, -28, 0).Shade(hide, 0.4f); for (int i = 0; i < 3; i++) c.Stroke(2, 2, -46 + i * 7, -5, -44 + i * 7, 5).Within().Fill(hide.Dark);
            c.Blob(8, -4, 16, -20, 34, -24, 50, -13, 52, 4, 42, 19, 22, 20, 10, 8).Shade(tin, 1.1f, false, 0.36f, 0.66f, true); c.Oval(31, -2, 13, 13).Within().Shade(tin.Darker(0.35f), 0.4f); c.Stroke(2.5f, 1, 18, -16, 34, -20).Within().Fill(tin.Shine); c.Reset();
        });
        Item("feet_field", c => { c.Set(13, -20, 0, 0.74f, 0.8f); c.Poly(Shoe).Shade(Ramp.Of(0xE0D2AC), 0.5f); c.Stroke(5, 5, -8, -18, 12, 2).Within().Fill(0xC04A5A); c.Set(-10, 21, 0, 0.78f, 0.84f); c.Poly(Shoe).Shade(Ramp.Of(0xF0E4C4), 0.5f); c.Stroke(5, 5, -8, -18, 12, 2).Within().Fill(0xD85A68); c.Reset(); for (int i = 0; i < 3; i++) Tuft(c, 50 + i * 5, 68 - i % 2 * 2, Ramp.Of(0x7FB45E), 6 + i, new Random(i + 2)); });
        Item("hands_cinnabar", c => { c.Poly(Mitt).Shade(Ramp.Of(0xE4DCD0), 0.3f); foreach (var (x, y) in new[] { (-17f, -38f), (-6f, -43f), (6f, -43f), (17f, -36f), (27f, -8f) }) c.Oval(x, y, 7, 10).Within().Shade(red, 0.3f); c.Stroke(4, 3, -8, -8, 10, -10).Within().Fill(red.Base); c.Stroke(4, 3, 1, -14, -2, 16).Within().Fill(red.Base); c.Stroke(4, 2, -10, 6, 10, 2).Within().Fill(red.Base); c.Stroke(9, 9, -19, 32, 19, 32).Shade(red.Darker(0.2f), 0); });
        Item("ring_nail", c => { Hoop(c, iron, 12, 0, 8, 32, 30); c.Poly(-4, -30, 10, -34, 34, -46, 14, -22).Shade(iron, 1, false, 0.36f, 0.64f, true); c.Oval(-22, -14, 8, 6).Shade(Ramp.Of(0x9A5A48), 0.4f); c.Stroke(2, 2, -10, 34, -2, 28).Fill(0xE8D9B4); c.Stroke(2, 2, 2, 36, 10, 30).Fill(0xE8D9B4); });
        Item("belt_hammer", c => { Hoop(c, hide, 13, 0, -12, 42, 20); c.Oval(10, 6, 10, 9).Shade(Brass, 0.7f); c.Stroke(5, 5, -26, 2, -26, 40).Shade(Wood, 0.2f); c.Box(-42, 22, 32, 18).Shade(iron, 0.7f, false, 0.34f, 0.66f, true); c.Stroke(4, 4, -34, 4, -18, 4).Shade(hide.Darker(0.2f), 0.2f); });
        Item("charm_vein", c => { c.Oval(0, 6, 30, 32).Shade(jade, 1.2f, false, 0.36f, 0.66f, true); c.Stroke(3, 1.5f, -16, 26, -10, 6, 4, 2, 10, -18).Within().Fill(0xF4FFF8); c.Stroke(2.5f, 1.5f, 4, 2, 18, 12).Within().Fill(0xF4FFF8); c.Stroke(4, 2, 0, -26, 4, -40, 14, -46).Shade(Ramp.Of(0x7FB45E), 0.5f); c.Poly(6, -40, 24, -50, 30, -38, 16, -32).Shade(Ramp.Of(0x9CD46A), 0.5f); });
    }

    /// <summary>Both at once, to be looked at by whoever draws them.</summary>
    static void VeinSheet(string file)
    {
        VeinArt();
        PixelCanvas s = Paper(8 * 156, 2 * 156, 0xFF6A7A5A); int i = 0;
        foreach (var kv in made) { Lay(s, kv.Value.C, 6 + i % 8 * 156, 6 + i / 8 * 156); i++; }
        Png(file, s.Px, s.W, s.H);
    }
}
