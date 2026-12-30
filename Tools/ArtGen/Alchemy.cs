using System;
using VanDao;

/// <summary>Herbs open and shut, three old furnaces that used to be one, and everything that comes out of them.</summary>
static partial class ArtGen
{
    static void AlchemyArt() { HerbProps(); FurnaceProps(); AlchemyItems(); }

    static readonly Ramp Fired = Ramp.Of(0xB8694A), FiredDark = Ramp.Of(0x8A4C40), Salted = Ramp.Of(0xB49A90), StreetBrick = Ramp.Of(0x8C5A58), Ember = new Ramp(0xFF7A2A22, 0xFFC84A28, 0xFFF08A34, 0xFFFFC85A, 0xFFFFF0B4);

    static void HerbProps()
    {
        // Every herb is drawn the way it stands, and the ones that wait are drawn waiting.
        void Blades(PixelCanvas c, Ramp r, int n, float tall, float wide) { for (int i = 0; i < n; i++) { float k = n == 1 ? 0 : i / (n - 1f) * 2 - 1, h = tall * (1 - k * k * 0.4f) * (i % 2 == 0 ? 1 : 0.8f); c.Stroke(4.4f, 1.6f, k * 7, 3, k * wide * 0.5f, -h * 0.6f, k * wide, -h).Shade(r, 0.3f); } }
        Prop("herb_dike", -36, -62, 36, 16, c =>
        {
            Blades(c, Ramp.Of(0x5FA858), 9, 50, 27);
            c.Stroke(3, 2, -4, 4, -20, 10).Shade(Ramp.Of(0xC8A878), 0); c.Stroke(3, 2, 4, 5, 22, 9).Shade(Ramp.Of(0xC8A878), 0); c.Stroke(3, 2, 0, 5, 3, 13).Shade(Ramp.Of(0xC8A878), 0); // roots that will not let go
            foreach (var (x, y) in new[] { (-14f, -44f), (2f, -54f), (17f, -42f) }) { c.Oval(x, y, 4, 5).Shade(Ramp.Of(0xE8E08A), 0.7f); c.Dot(x, y - 1, 0xFFFFFFF0); }
        }, 20);
        foreach (bool open in new[] { true, false })
            Prop(open ? "herb_ember" : "herb_ember_shut", -38, -60, 38, 14, c =>
            {
                Ramp leaf = open ? Ramp.Of(0xC05A48) : Ramp.Of(0x7A5048);
                for (int i = 0; i < 7; i++) { float a = i / 6f * 2 - 1; c.Blob(0, 2, a * 14 - 6, -16 - (1 - a * a) * 12, a * 29, -20 - (1 - a * a) * 27, a * 14 + 7, -10 - (1 - a * a) * 10).Shade(i % 2 == 0 ? leaf : leaf.Darker(0.25f), 0.4f); c.Stroke(1.6f, 1, 0, 0, a * 13, -14 - (1 - a * a) * 12, a * 25, -19 - (1 - a * a) * 24).Within().Fill(open ? 0xFFC85A : 0x4A3038); }
                if (open) foreach (var (x, y) in new[] { (-10f, -20f), (8f, -26f), (0f, -10f) }) c.Oval(x, y, 3, 3).Shade(Ember, 0.8f);
            }, 20);
        foreach (bool open in new[] { true, false })
            Prop(open ? "herb_brine" : "herb_brine_shut", -36, -52, 36, 14, c =>
            {
                Ramp weed = Ramp.Of(open ? 0x4E9A84 : 0x5E7068), pod = Ramp.Of(open ? 0x8FE0D0 : 0x7A8A80);
                for (int i = 0; i < 6; i++) { float a = i / 5f * 2 - 1, k = open ? 1 : 0.45f; c.Stroke(5, 2.4f, a * 5, 4, a * 18 * k, -18, a * 26 * k + (i % 2 * 8 - 4), open ? -40 + Math.Abs(a) * 14 : -26).Shade(weed, 0.3f); }
                for (int i = 0; i < 5; i++) { float a = i / 4f * 2 - 1; c.Oval(a * (open ? 22 : 11), open ? -26 - i % 2 * 11 : -15 - i % 2 * 6, open ? 5.4f : 4, open ? 6 : 4).Shade(pod, 0.9f, false, 0.3f, 0.7f, open); }
            }, open ? 0 : 18);
        foreach (bool open in new[] { true, false })
            Prop(open ? "herb_lantern" : "herb_lantern_shut", -30, -74, 30, 12, c =>
            {
                Ramp stem = Ramp.Of(0x5A8068), petal = open ? new Ramp(0xFFA85A3C, 0xFFE89A4C, 0xFFFFCC70, 0xFFFFE8A4, 0xFFFFFFE4) : Ramp.Of(0x7A6E8A);
                foreach (var (x, h) in new[] { (-12f, 42f), (11f, 34f), (0f, 60f) })
                {
                    c.Stroke(3, 2, x * 0.3f, 3, x * 0.8f, -h * 0.6f, x, -h).Shade(stem, 0.1f);
                    c.Blob(-7 + x, -h + 3, -6 + x, -h - 7, x, -h - 11, 6 + x, -h - 7, 7 + x, -h + 3, x, -h + 6).Shade(petal, 0.7f, false, 0.3f, 0.7f, open);
                    if (open) c.Oval(x, -h - 1, 2.6f, 4).Fill(0xFFFFF4); else c.Stroke(1.4f, 1, x, -h - 9, x, -h + 4).Within().Fill(0x4A4058);
                }
                c.Blob(-16, 2, -9, -9, -3, 3).Shade(stem, 0.4f); c.Blob(16, 2, 10, -8, 3, 3).Shade(stem, 0.4f);
            }, 16, "lit", true, c => { if (open) foreach (var (x, h) in new[] { (-12f, 42f), (11f, 34f), (0f, 60f) }) Halo(c, x, -h - 2, 13, 0xFFC860); });
        Prop("herb_hidden", -34, -44, 34, 12, c =>
        {
            Ramp cap = new Ramp(0xFF3A6E88, 0xFF5CB8C8, 0xFF8FF0DC, 0xFFC8FFF0, 0xFFFFFFFF);
            foreach (var (x, h, r) in new[] { (-16f, 14f, 9f), (15f, 11f, 8f), (0f, 27f, 14f) }) { c.Stroke(r * 0.5f, r * 0.42f, x, 3, x, -h).Shade(Ramp.Of(0xD8F0F0), 0.2f); c.Blob(x - r, -h + 2, x - r * 0.7f, -h - r * 0.7f, x, -h - r, x + r * 0.7f, -h - r * 0.7f, x + r, -h + 2, x, -h + 4).Shade(cap, 0.8f, false, 0.3f, 0.66f, true); }
        }, 0, "unlit", true, c => Halo(c, 0, -18, 26, 0x8FF0DC));
        Soft("furnace_glow", 96, 72, 0xFFB060, 1, 6);
    }

    static void FurnaceProps()
    {
        void Mouth(PixelCanvas c, float y, float rx, float ry) { c.Oval(0, y, rx, ry).Shade(FiredDark.Darker(0.5f), 0.2f); c.Oval(0, y + 2, rx * 0.74f, ry * 0.66f).Fill(Ember.Dark); c.Oval(0, y + 3, rx * 0.5f, ry * 0.42f).Fill(Ember.Lite); }
        void Tally(PixelCanvas c, float x, float y, int n, int rgb) { for (int i = 0; i < n; i++) c.Stroke(1.6f, 1.4f, x + i * 5, y, x + i * 5 + 1, y + 8).Within().Fill(rgb); }
        // The lips of it: wide, worn smooth, wind across them.
        Prop("furnace_plain", -62, -120, 62, 20, c =>
        {
            for (int i = 0; i < 7; i++) { float a = i * 1.05f; c.Oval((float)Math.Cos(a) * 42, 6 + (float)Math.Sin(a) * 9, 11, 8).Shade(Rock.Darker(0.1f), 0.6f, true); }
            c.Blob(-30, 6, -36, -24, -28, -52, -40, -84, 40, -84, 28, -52, 36, -24, 30, 6, 0, 12).Shade(Fired, 0.5f, true, 0.28f, 0.62f);
            c.Oval(0, -88, 50, 17).Shade(Fired, 0.5f, true); c.Oval(0, -90, 40, 12).Shade(FiredDark.Darker(0.4f), 0.1f); c.Oval(0, -88, 29, 7.4f).Fill(Ember.Dark); c.Oval(0, -87, 19, 4.6f).Fill(Ember.Lite);
            c.Stroke(4, 3, -44, -92, -20, -102, 12, -103).Within().Fill(Fired.Shine); Tally(c, -24, -66, 9, 0x5A2E2E); Tally(c, -20, -50, 7, 0x5A2E2E); c.Stroke(1.8f, 1.6f, -12, -22, -4, -26, 0, -18, 8, -24).Within().Fill(0x3A2A32);
            Mossy(c, -14, 2, 30, 14, 5);
        }, 48);
        // The belly of it: round, crusted with salt, warm in one place.
        Prop("furnace_coast", -64, -112, 64, 20, c =>
        {
            c.Blob(-34, 8, -56, -22, -50, -58, -24, -80, 24, -80, 50, -58, 56, -22, 34, 8, 0, 14).Shade(Fired, 0.8f, true, 0.28f, 0.6f);
            c.Box(-20, -92, 40, 16).Shade(FiredDark, 0.3f, true); c.Oval(0, -92, 25, 9).Shade(Fired, 0.5f, true); c.Oval(0, -96, 7, 6).Shade(Brass, 0.7f);
            c.Oval(0, -30, 20, 18).Shade(FiredDark, 0.4f); Mouth(c, -28, 15, 13);
            c.Oval(-34, -4, 26, 13).Within().Fill((x, y, old) => old != 0 && Noise(x / 2.2f, y / 2f, 3) > 0.42f ? Salted.Lite : old); c.Oval(38, -20, 20, 26).Within().Fill((x, y, old) => old != 0 && Noise(x / 2f, y / 2.2f, 7) > 0.5f ? Salted.Shine : old); c.Oval(-26, -66, 22, 8).Within().Fill((x, y, old) => old != 0 && Noise(x / 2f, y / 2f, 11) > 0.5f ? Salted.Lite : old);
            Tally(c, -36, -56, 5, 0x5A2E2E); Tally(c, 14, -60, 5, 0x5A2E2E);
        }, 52);
        // The feet of it: three legs, one worn down, and the street's own bricks on top.
        Prop("furnace_town", -56, -132, 56, 20, c =>
        {
            foreach (var (x, l) in new[] { (-34f, 12f), (34f, 7f), (0f, 15f) }) c.Poly(x - 9, -26, x + 9, -26, x + 7, l, x - 7, l).Shade(Fired, 0.4f, true);
            c.Blob(-46, -22, -44, -34, 44, -34, 46, -22, 0, -14).Shade(Fired, 0.5f, true);
            for (int row = 0; row < 6; row++) { float w = 38 - row * 3.4f; for (float x = -w + (row % 2) * 8 - 8; x < w; x += 17) { float l = Math.Max(-w, x), r = Math.Min(w, x + 15.4f); if (r - l > 3) c.Box(l, -46 - row * 12, r - l, 10.6f).Shade((row * 3 + (int)((x + 60) / 17)) % 4 == 0 ? StreetBrick.Darker(0.25f) : StreetBrick, 0.2f, true); } }
            c.Box(-12, -126, 24, 20).Shade(StreetBrick.Darker(0.2f), 0.3f, true); c.Oval(0, -126, 13, 4).Fill(0x2A1C28);
            c.Blob(-17, -36, -15, -58, 0, -68, 15, -58, 17, -36).Shade(FiredDark.Darker(0.5f), 0.1f); c.Blob(-11, -36, -9, -50, 0, -57, 9, -50, 11, -36).Fill(Ember.Dark); c.Blob(-6, -36, -4, -45, 0, -49, 4, -45, 6, -36).Fill(Ember.Lite);
        }, 46);
    }

    static void AlchemyItems()
    {
        Item("herb_dike", c => { for (int i = 0; i < 7; i++) { float k = i / 3f - 1; c.Stroke(6, 2, k * 6, 14, k * 18, -14, k * 34, -44 + Math.Abs(k) * 16).Shade(Ramp.Of(0x5FA858), 0.3f); } c.Oval(0, 22, 16, 12).Shade(Ramp.Of(0x8A6448), 0.6f); foreach (int m in new[] { -1, 0, 1 }) c.Stroke(4, 1.6f, m * 6, 28, m * 18, 48).Shade(Ramp.Of(0xD0B080), 0); });
        Item("herb_ember", c => { foreach (float a in new[] { -62f, -28f, 28f, 62f, 0f }) { c.Set(0, 30, a); c.Blob(-9, -14, -12, -40, 0, -72, 12, -40, 9, -14, 0, 0).Shade(Ramp.Of(0xC05A48), 0.5f); c.Stroke(3, 1.4f, 0, -4, 0, -60).Within().Fill(0xFFC85A); } c.Reset(); });
        Item("herb_brine", c => { foreach (var (x, h) in new[] { (-20f, 26f), (20f, 22f), (0f, 34f) }) c.Stroke(7, 3, 0, 44, x * 0.8f, 8, x, -h).Shade(Ramp.Of(0x4E9A84), 0.3f); foreach (var (x, y) in new[] { (-26f, -20f), (26f, -15f), (0f, -33f), (-14f, 6f), (15f, 8f) }) c.Oval(x, y, 11, 12).Shade(Ramp.Of(0x8FE0D0), 1.1f, false, 0.32f, 0.7f, true); });
        Item("herb_lantern", c => { c.Stroke(5, 4, 0, 48, -4, 10, 0, -12).Shade(Ramp.Of(0x5A8068), 0.1f); c.Blob(-4, 24, -30, 12, -34, 26).Shade(Ramp.Of(0x5A8068), 0.4f); c.Blob(-24, -6, -26, -32, 0, -50, 26, -32, 24, -6, 0, 6).Shade(new Ramp(0xFFA85A3C, 0xFFE89A4C, 0xFFFFCC70, 0xFFFFE8A4, 0xFFFFFFE4), 0.9f, false, 0.3f, 0.7f, true); c.Oval(0, -20, 8, 13).Fill(0xFFFFF4); });
        Item("herb_hidden", c => { Ramp cap = new Ramp(0xFF3A6E88, 0xFF5CB8C8, 0xFF8FF0DC, 0xFFC8FFF0, 0xFFFFFFFF); c.Stroke(13, 17, 0, -4, 2, 42).Shade(Ramp.Of(0xD8F0F0), 0.4f); c.Blob(-42, 0, -32, -30, 0, -44, 32, -30, 42, 0, 0, 10).Shade(cap, 0.9f, false, 0.34f, 0.66f, true); foreach (var (x, y) in new[] { (-20f, -14f), (4f, -28f), (22f, -10f) }) c.Oval(x, y, 5, 4).Fill(0xFFFFFF); });
        // Pills: one shape in one hand, told apart by colour, band and what they do to the air.
        void Pill(string name, int rgb, Action<PixelCanvas> more) => Item("pill_" + name, c => { c.Oval(0, 34, 32, 9).Shade(Ramp.Of(0xE8DCC4), 0.5f); c.Oval(0, 32, 24, 6).Fill(0xB8A488); c.Oval(0, 2, 27, 27).Shade(Ramp.Of(rgb), 1.2f, false, 0.34f, 0.68f, true); more(c); });
        Pill("mend", 0x7FC46A, c => { c.Stroke(5, 5, 0, -10, 0, 12).Within().Fill(0xF0FFE0); c.Stroke(5, 5, -11, 1, 11, 1).Within().Fill(0xF0FFE0); });
        Pill("fury", 0xD8442E, c => { c.Blob(-9, 14, -12, -2, -3, -8, 0, -20, 8, -6, 12, 4, 6, 15).Within().Fill(0xFFC85A); c.Blob(-3, 13, -4, 4, 1, -2, 5, 6, 3, 13).Within().Fill(0xFFF6C8); });
        Pill("tide", 0x3E9AC8, c => { c.Stroke(4, 3, -22, -2, -11, -9, 0, -2, 11, -9, 22, -2).Within().Fill(0xE0FAFF); c.Stroke(4, 3, -20, 10, -10, 4, 0, 10, 10, 4, 20, 10).Within().Fill(0xA8E4F4); });
        Pill("hush", 0x5A5480, c => { c.Oval(2, 1, 14, 14).Within().Fill(0xD8D4F0); c.Oval(8, -3, 12, 12).Within().Fill(0x5A5480); });
        Pill("origin", 0xE8B84A, c => { c.Stroke(3.4f, 3, Arc(0, 2, 15, 15, 20, 320)).Within().Fill(0xFFFFE8); c.Stroke(3, 2.4f, Arc(0, 2, 7, 7, 200, 480)).Within().Fill(0xFFFFE8); });
        Pill("barrier", 0xE8E4F0, c => { c.Poly(3, -18, -9, 4, 0, 4, -4, 20, 11, -4, 2, -4).Within().Fill(0x6A5AC8); });
        Pill("form", 0xB8694A, c => { c.Oval(0, -8, 6, 6).Within().Fill(0xFFE0B0); c.Stroke(5, 5, 0, -2, 0, 10).Within().Fill(0xFFE0B0); c.Stroke(4, 3, -11, 2, 11, 2).Within().Fill(0xFFE0B0); c.Stroke(4, 3, -7, 20, 0, 9, 7, 20).Within().Fill(0xFFE0B0); });
        Pill("core", 0xF0A838, c => { c.Oval(0, 2, 17, 17).Within().Fill(0xFFE08A); c.Oval(0, 2, 11, 11).Within().Fill(0xE07828); c.Oval(-2, 0, 5, 5).Within().Fill(0xFFFFF0); foreach (float x in new[] { -24f, 24f }) c.Oval(x, -28, 3, 3).Fill(0xFFE08A); c.Oval(0, -36, 4, 4).Fill(0xFFFFF0); });
        Pill("infant", 0xBFE8E0, c => { c.Oval(3, -4, 7, 7).Within().Fill(0x3E7A86); c.Stroke(6, 5, Arc(0, 6, 10, 9, -20, 200)).Within().Fill(0x3E7A86); c.Oval(1, -5, 2, 2).Within().Fill(0xFFFFFF); c.Stroke(2.4f, 2, Arc(0, 2, 34, 34, 200, 250)).Fill(0xE8FFFF); c.Stroke(2.4f, 2, Arc(0, 2, 34, 34, 290, 340)).Fill(0xE8FFFF); });
        Item("belt_medicine", c => { Hoop(c, Ramp.Of(0x9A6A48), 11, 0, -14, 43, 19); foreach (var (x, rgb) in new[] { (-32f, 0x6E9A62), (-11f, 0xC8963C), (11f, 0xA85A48), (31f, 0x5A8A9A) }) { float y = 14 - Math.Abs(x) * 0.28f; c.Blob(x - 9, y - 10, x + 9, y - 10, x + 11, y + 14, x, y + 19, x - 11, y + 14).Shade(Ramp.Of(rgb), 0.5f); c.Stroke(3, 3, x - 7, y - 5, x + 7, y - 5).Fill(0xF0E0B8); } c.Oval(0, 38, 7, 8).Shade(Ramp.Of(0xE8C08A), 0.6f); });
        Item("charm_cauldron", c => { c.Stroke(3, 3, -16, -26, 0, -46, 16, -26).Fill(0xC04438); foreach (float x in new[] { -18f, 18f }) c.Stroke(9, 7, x, 20, x * 1.16f, x < 0 ? 44 : 38).Shade(Fired, 0.3f); c.Stroke(8, 6, 0, 24, 0, 46).Shade(FiredDark, 0.3f); c.Blob(-34, 6, -28, -14, 28, -14, 34, 6, 20, 28, -20, 28).Shade(Fired, 0.9f, false, 0.32f, 0.66f, true); c.Oval(0, -15, 28, 8).Shade(FiredDark, 0.3f); c.Oval(0, -20, 17, 7).Shade(Fired, 0.5f); c.Oval(0, -27, 5, 5).Shade(Brass, 0.7f); c.Oval(0, 7, 10, 8).Fill(Ember.Lite); });
        Item("ring_spoon", c => { Hoop(c, Ramp.Of(0xB8BCCC), 8, 0, 12, 28, 27); c.Blob(-15, -18, -18, -34, 0, -48, 18, -34, 15, -18, 0, -10).Shade(Ramp.Of(0xC8CCD8), 1, false, 0.34f, 0.66f, true); c.Oval(1, -29, 11, 12).Within().Shade(Ramp.Of(0x7E8498), 0.4f); c.Stroke(3, 1.4f, -10, -36, -2, -43).Within().Fill(0xFFFFFF); });
    }

    /// <summary>All of it at once, to be looked at by whoever draws it.</summary>
    static void AlchemySheet(string file)
    {
        AlchemyArt();
        PixelCanvas s = Paper(8 * 156, 4 * 156, 0xFF6A7A5A); int i = 0;
        foreach (var kv in made) { Lay(s, kv.Value.C, 6 + i % 8 * 156, 6 + i / 8 * 156); i++; }
        Png(file, s.Px, s.W, s.H);
    }
}
