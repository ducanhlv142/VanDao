using System;
using System.Collections.Generic;
using VanDao;

/// <summary>
/// The pictures of the interface. Drawn from -50 to 50 on a small grid, then written with every pixel enlarged a few times,
/// so that the interface can be shown at any size without some pixels coming out wider than others.
/// </summary>
static partial class ArtGen
{
    static void Ui(string name, int grid, int times, Action<PixelCanvas> draw, bool outline = false)
    {
        var c = new PixelCanvas(grid, grid, grid / 100f, grid / 2f, grid / 2f);
        draw(c);
        c.Reset();
        if (outline) c.Outline();
        var big = new PixelCanvas(grid * times, grid * times);
        for (int y = 0; y < big.H; y++) for (int x = 0; x < big.W; x++) big.Px[y * big.W + x] = c.Px[y / times * grid + x / times];
        Save(name, big, big.W / 2f, big.H / 2f, "ui", 100);
    }

    /// <summary>Points along part of an ellipse, in degrees from the right, clockwise.</summary>
    static float[] Arc(float x, float y, float rx, float ry, float from, float to, float tilt = 0, int n = 14)
    {
        var p = new float[(n + 1) * 2];
        double t = tilt * Math.PI / 180;
        for (int i = 0; i <= n; i++)
        {
            double a = (from + (to - from) * i / n) * Math.PI / 180, u = Math.Cos(a) * rx, v = Math.Sin(a) * ry;
            p[i * 2] = x + (float)(u * Math.Cos(t) - v * Math.Sin(t)); p[i * 2 + 1] = y + (float)(u * Math.Sin(t) + v * Math.Cos(t));
        }
        return p;
    }

    static void Icon(string name, int glow, Action<PixelCanvas> behind, Action<PixelCanvas> front) => Ui("icon_" + name, 32, 6, c =>
    {
        uint night = 0xFF14172A, g = Ink.Rgb(glow);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                if ((x == 0 || x == 31) && (y == 0 || y == 31)) continue;
                float dx = (x - 15.5f) / 19, dy = (y - 15) / 19f, q = 1 - (float)Math.Sqrt(dx * dx + dy * dy);
                int step = (int)Math.Floor(Math.Max(0, q) * 4 + (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16 * 0.7f);
                c.Put(x, y, Ink.Mix(night, g, 0.14f + 0.13f * step));
            }
        behind?.Invoke(c);
        c.Reset();
        var f = new PixelCanvas(32, 32, c.Scale, c.OriginX, c.OriginY);
        front(f);
        f.Reset();
        f.Outline(0xFF0E0C1C, 0);
        for (int i = 0; i < f.Px.Length; i++) if (f.Px[i] >> 24 != 0) c.Px[i] = f.Px[i];
    });

    static void Blade(PixelCanvas c, float x, float y, float degrees, float s = 1)
    {
        c.Set(x, y, degrees, s, s);
        c.Poly(-14, -5, 28, -5, 40, 0, -14, 0).Fill(0xF2F8FF); c.Poly(-14, 0, 40, 0, 28, 5, -14, 5).Fill(0x9AB4D0);
        c.Stroke(7, 7, -20, 0, -34, 0).Fill(0x8A3A3C); c.Stroke(7, 7, -16, -11, -16, 11).Fill(0xE2B252); c.Oval(-38, 0, 4, 4).Fill(0xE2B252); c.Reset();
    }

    /// <summary>Somebody in a robe: legs crossed, or standing.</summary>
    static void Sitter(PixelCanvas c, Ramp r, bool stand = false)
    {
        if (stand) c.Poly(-15, 8, 15, 8, 20, 44, -20, 44).Shade(r, 0.2f);
        else c.Blob(-42, 34, -34, 18, 0, 14, 34, 18, 42, 34, 0, 44).Shade(r.Darker(0.15f), 0.6f);
        c.Poly(-16, -10, 16, -10, 14, 20, -14, 20).Shade(r, 0.2f);
        foreach (int m in new[] { -1, 1 }) c.Stroke(9, 9, m * 15, -5, m * 23, 10, m * (stand ? 21 : 9), 24).Shade(m < 0 ? r : r.Darker(0.2f), 0.2f);
        c.Stroke(4, 4, -7, -10, 0, 4, 7, -10).Fill(r.Shine); c.Stroke(5, 5, -13, 12, 13, 12).Within().Shade(Scarlet, 0);
        var hair = Ramp.Of(0x3A2C40); c.Oval(0, -40, 6, 5).Shade(hair, 0.7f); c.Oval(0, -24, 11, 12).Shade(SkinR, 0.4f); c.Blob(-13, -22, -13, -40, 13, -40, 13, -22, 8, -30, -8, -30).Shade(hair, 0.4f);
        c.Dot(-4, -21, 0xFF2A1C30); c.Dot(5, -21, 0xFF2A1C30);
    }

    static void Slip(PixelCanvas c, float x, float y, float turn, float s, int ink, params float[] mark)
    {
        c.Set(x, y, turn, s, s); c.Poly(-17, -34, 17, -34, 17, 34, -17, 34).Shade(Ramp.Of(0xF0D68C), 0.1f, false, 0.2f, 0.75f); c.Stroke(3, 3, -11, -27, 11, -27).Fill(ink); c.Stroke(4, 4, mark).Fill(ink); c.Reset();
    }

    static readonly Ramp SkinR = Ramp.Of(0xE8B088), JadeR = Ramp.Of(0x5CCEBA), Frost = Ramp.Of(0xAEDCF4);

    static void Bolt(PixelCanvas c, int outer, float w, params float[] p) { c.Stroke(w, w * 0.6f, p).Fill(outer); c.Stroke(w * 0.4f, 1, p).Fill(0xFFFFFF); }

    static void Icons()
    {
        Icon("slash", 0x5E8CB8, c => { c.Stroke(8, 26, Arc(-16, 16, 46, 46, -100, 22)).Fill(0x5EA8D0); c.Stroke(4, 13, Arc(-16, 16, 49, 49, -96, 18)).Fill(0xE8F8FF); }, c => Blade(c, -12, 14, 38, 0.95f));
        Icon("returning_wind", 0x3E9E90, c => { c.Stroke(5, 14, Arc(0, 2, 38, 28, 40, 330, -24)).Fill(0x5CCEBA); c.Stroke(3, 5, Arc(0, 2, 40, 30, 50, 326, -24)).Fill(0xDCFFF2); c.Poly(20, -38, 44, -22, 20, -10).Fill(0xDCFFF2); }, c => Blade(c, 0, 6, 24, 0.8f));
        Icon("dash", 0x6878C8, c => { foreach (float y in new[] { -30f, -8f, 14f, 34f }) c.Stroke(3, 3, -44, y, -14 + y / 4, y).Fill(0x9CB0F0); }, c => { var r = Ramp.Of(0xE4ECFA); c.Oval(22, -26, 9, 9).Shade(r, 0.6f); c.Stroke(17, 14, 14, -14, 0, 8).Shade(r, 0); c.Stroke(9, 7, 0, 8, 17, 16, 12, 36).Shade(r, 0); c.Stroke(9, 7, -2, 8, -14, 22, -32, 22).Shade(r, 0); c.Stroke(7, 6, 12, -14, 26, -4, 36, -12).Shade(r, 0); c.Stroke(8, 4, 14, -20, -4, -22, -18, -14, -32, -20).Shade(Scarlet, 0); });
        Icon("draw", 0x2E8E96, c => { foreach (int m in new[] { -1, 1 }) { c.Stroke(8, 4, m * 40, 42, m * 46, 6, m * 28, -20, m * 12, -40).Fill(0x5CCEBA); c.Stroke(3, 3, m * 30, 16, m * 30, -4, m * 18, -16).Fill(0xDCFFF2); } }, c => { Sitter(c, Ramp.Of(0x3E8088)); c.Oval(0, 26, 8, 8).Fill(0x9CF0DC); c.Oval(0, 26, 4, 4).Fill(0xFFFFFF); });
        Icon("circuit_edge", 0xC8622E, c => { c.Stroke(10, 10, Arc(-6, 2, 34, 34, 10, 350)).Fill(0xEC8442); c.Stroke(4, 4, Arc(-6, 2, 34, 34, 10, 350)).Fill(0xFFE08A); c.Stroke(12, 12, Arc(2, 2, 42, 42, -46, 46)).Fill(0xFFF2CC); }, c => Blade(c, -8, 2, 0, 0.82f));
        Icon("circuit_shell", 0x3E6EC0, c => { c.Oval(0, 4, 44, 44).Fill(0x5C96DC); c.Oval(0, 4, 37, 37).Fill(0x24407E); c.Stroke(4, 4, Arc(0, 4, 41, 41, 190, 280)).Fill(0xFFFFFF); }, c => { c.Set(0, 6, 0, 0.78f, 0.78f); Sitter(c, Ramp.Of(0x86B4E8)); });
        Icon("core", 0xC08030, c => { for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; float u = (float)Math.Cos(a), v = (float)Math.Sin(a), far = i % 2 == 0 ? 47 : 36; c.Stroke(6, 3, u * 18, v * 18, u * far, v * far).Fill(0xFFD074); } }, c => { c.Oval(0, 0, 22, 22).Shade(Ramp.Of(0xF0A838), 0.9f, false, 0.3f, 0.68f); c.Oval(-7, -8, 6, 5).Fill(0xFFFFE8); });
        Icon("hidden_edge", 0x5A7AA2, c => { c.Stroke(4, 4, Arc(8, -4, 34, 34, 200, 300)).Fill(0xCFE4F4); }, c => { Blade(c, 10, -10, 45, 0.9f); c.Set(-14, 14, 45); c.Poly(-32, -10, 14, -10, 18, 0, 14, 10, -32, 10).Shade(Ramp.Of(0x4A3A66), 0.6f); c.Box(6, -10, 6, 20).Fill(0xE2B252); c.Box(-28, -10, 6, 20).Fill(0xE2B252); });
        Icon("shadow_swap", 0x3E8AA0, c => { c.Oval(-20, -12, 10, 11).Oval(-20, -26, 5, 5).Poly(-34, 0, -6, 0, -2, 44, -38, 44).Fill(0x0E1E30); c.Stroke(5, 5, Arc(0, 6, 40, 38, 200, 330)).Fill(0x9CF0E0); c.Poly(28, -28, 48, -20, 34, -4).Fill(0x9CF0E0); }, c => { c.Set(18, 8, 0, 0.8f, 0.8f); Sitter(c, Ramp.Of(0xD4E4EC), true); });
        Icon("three_stars", 0xA87C36, null, c => { foreach (var (x, y, s) in new[] { (-22f, 18f, 17f), (22f, 14f, 17f), (0f, -20f, 24f) }) { var p = new List<float>(); for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4 - Math.PI / 2; float q = i % 2 == 0 ? s : s * 0.36f; p.Add(x + (float)Math.Cos(a) * q); p.Add(y + (float)Math.Sin(a) * q); } c.Poly(p.ToArray()).Fill(0xFFDC7A); c.Oval(x, y, s * 0.3f, s * 0.3f).Fill(0xFFFFFF); } });
        Icon("water", 0x2E66B0, c => { c.Stroke(10, 10, -48, 28, -30, 18, -12, 28, 8, 18, 28, 28, 48, 18).Fill(0x5CA4E4); c.Stroke(4, 4, -48, 22, -30, 12, -12, 22, 8, 12, 28, 22, 48, 12).Fill(0xE4F6FF); }, c => { c.Blob(-20, 18, -18, -8, 2, -44, 20, -8, 21, 18, 0, 32).Shade(Ramp.Of(0x5CAEEC), 0.6f); c.Oval(-7, 8, 4, 8).Fill(0xFFFFFF); });
        Icon("lightning", 0x6450B4, c => { c.Stroke(3, 2, -44, -30, -30, -18, -36, -4).Fill(0xBCA8FF); c.Stroke(3, 2, 42, -10, 30, 8, 38, 22).Fill(0xBCA8FF); }, c => c.Poly(8, -46, -24, 6, -4, 6, -14, 46, 26, -10, 5, -10, 24, -46).Shade(new Ramp(0, 0xFFF0B23C, 0xFFFFE070, 0xFFFFFFC8, 0xFFFFFFFF), 0.1f));
        Icon("ice_mirror", 0x5A9CC4, c => { for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3; c.Stroke(4, 4, 0, 0, (float)Math.Cos(a) * 48, (float)Math.Sin(a) * 48).Fill(0xDDF4FF); } }, c => { c.Poly(0, -40, 28, -20, 28, 20, 0, 40, -28, 20, -28, -20).Shade(Frost, 0.4f); c.Poly(0, -28, 18, -13, 18, 13, 0, 28, -18, 13, -18, -13).Fill(0x5C9CD0); c.Stroke(5, 5, -10, 10, 10, -12).Fill(0xFFFFFF); });
        Icon("reverse", 0x7450A8, c => { c.Stroke(5, 5, Arc(0, 0, 41, 41, -60, 150)).Fill(0xC8A0F4); c.Stroke(5, 5, Arc(0, 0, 41, 41, 170, 280)).Fill(0xC8A0F4); }, c => Slip(c, 0, 0, 172, 0.92f, 0x7A2A8A, 9, -14, -9, -2, 9, 8, -9, 22));
        Icon("sink_mountain", 0x9C5636, c => { c.Poly(-46, 44, -20, 4, 0, 24, 22, 0, 46, 44).Fill(0x5A3230); c.Stroke(4, 4, -30, 44, -20, 28, -8, 44).Fill(0x2A1622); }, c => { c.Poly(-20, -46, 20, -46, 18, -20, -18, -20).Shade(Scarlet, 0.1f); c.Blob(-26, -24, 26, -24, 28, 14, 16, 28, -16, 28, -28, 14).Shade(SkinR, 0.5f); foreach (float x in new[] { -13f, 0f, 13f }) c.Stroke(3, 3, x, 6, x, 26).Within().Fill(SkinR.Line); c.Stroke(4, 4, -22, 4, 6, 6).Within().Fill(SkinR.Dark); });
        Icon("break_gate", 0xB04A28, c => { for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4 + 0.3; c.Stroke(4, 2, 18 + (float)Math.Cos(a) * 16, (float)Math.Sin(a) * 16, 18 + (float)Math.Cos(a) * 44, (float)Math.Sin(a) * 44).Fill(0xFFD074); } }, c => { c.Poly(-48, -12, -20, -14, -20, 14, -48, 12).Shade(Ramp.Of(0x3E5E8C), 0.3f); c.Blob(-22, -20, 18, -24, 26, -4, 22, 20, -22, 18).Shade(SkinR, 0.4f); foreach (float y in new[] { -11f, 0f, 10f }) c.Stroke(3, 3, 6, y, 22, y).Within().Fill(SkinR.Line); c.Stroke(4, 4, -10, -8, 4, 2, -4, 14).Within().Fill(SkinR.Dark); });
        Icon("quake_step", 0x8E6238, c => { c.Stroke(5, 5, -48, 26, 48, 26).Fill(0xD8A060); c.Stroke(4, 4, 0, 28, -10, 38, 2, 48).Fill(0x2A1A22); c.Stroke(4, 4, 6, 28, 24, 36, 32, 48).Fill(0x2A1A22); c.Stroke(4, 4, -12, 28, -30, 36, -36, 48).Fill(0x2A1A22); foreach (var (x, y) in new[] { (-38f, 8f), (38f, 6f), (-28f, -8f), (32f, -14f) }) c.Oval(x, y, 5, 4).Fill(0xD8A060); }, c => { c.Poly(-14, -48, 12, -48, 10, -2, -14, -2).Shade(Ramp.Of(0xD8CCB0), 0.1f); foreach (float y in new[] { -36f, -22f, -9f }) c.Stroke(3, 3, -14, y, 12, y + 5).Within().Fill(0x8E7C66); c.Blob(-18, -4, 10, -6, 34, 10, 34, 24, -18, 24).Shade(Ramp.Of(0x4A3A52), 0.5f); });
        Icon("mend_blood", 0x9C2E38, c => { c.Stroke(5, 5, Arc(0, 2, 40, 40, 100, 330)).Fill(0xF08C7C); c.Poly(24, -32, 46, -30, 38, -8).Fill(0xF08C7C); }, c => { c.Blob(-24, 14, -20, -8, 0, -42, 20, -8, 24, 14, 0, 34).Shade(Ramp.Of(0xD83A44), 0.6f); c.Stroke(7, 7, -11, 8, 11, 8).Fill(0xFFF0DC); c.Stroke(7, 7, 0, -3, 0, 19).Fill(0xFFF0DC); });

        Ui("slot_plate", 36, 5, c => { Corner(c, 0, 0xFF2A1C24); Corner(c, 1, 0xFFC08A48); for (int i = 2; i < 34; i++) { c.Put(i, 1, 0xFFEAC078); c.Put(1, i, 0xFFEAC078); c.Put(i, 34, 0xFF7A5038); c.Put(34, i, 0xFF7A5038); } Corner(c, 2, 0xFF17122A); Corner(c, 3, 0xFF232238); foreach (int x in new[] { 1, 33 }) foreach (int y in new[] { 1, 33 }) { c.Put(x, y, 0xFFFFE6A8); c.Put(x + 1, y, 0xFFC08A48); c.Put(x, y + 1, 0xFFC08A48); c.Put(x + 1, y + 1, 0xFF7A5038); } });
        Ui("slot_shade", 32, 3, c => Corner(c, 0, 0xFFFFFFFF));
        Ui("slot_glow", 36, 5, c => { Corner(c, 0, 0xFFFFFFFF); Corner(c, 2, 0x90FFFFFF); Corner(c, 3, 0x38FFFFFF); Corner(c, 4, 0); });
        Globes(); Items(); Empties();
    }

    /// <summary>A square with its four corner pixels off, set in by a number of pixels.</summary>
    static void Corner(PixelCanvas c, int inset, uint ink)
    {
        int a = inset, b = c.W - 1 - inset;
        for (int y = a; y <= b; y++) for (int x = a; x <= b; x++) if (!((x == a || x == b) && (y == a || y == b))) c.Put(x, y, ink);
    }

    static void Globes()
    {
        Ui("globe_back", 96, 4, c =>
        {
            c.Oval(0, 0, 50, 50).Fill(0x1E1626); c.Oval(0, 0, 48.6f, 48.6f).Shade(Ramp.Of(0xB07C42), 1, false, 0.32f, 0.62f); c.Oval(0, 0, 45.4f, 45.4f).Fill(0x5A3A30); c.Oval(0, 0, 44, 44).Fill(0x100E1E);
            for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4 + Math.PI / 8; float x = (float)Math.Cos(a) * 46.6f, y = (float)Math.Sin(a) * 46.6f; c.Oval(x, y, 3.4f, 3.4f).Fill(0x3A2430); c.Oval(x, y, 2.4f, 2.4f).Fill(0xF0CC84); }
        });
        foreach (var (name, rgb, seed) in new[] { ("globe_hp", 0xC0262E, 5), ("globe_qi", 0x1E8E9C, 17) })
        {
            Ramp r = Ramp.Of(rgb); uint[] steps = { r.Line, r.Dark, Ink.Mix(r.Dark, r.Base, 0.5f), r.Base, r.Lite, r.Shine };
            Ui(name, 82, 5, c => c.Oval(0, 0, 50, 50).Fill((x, y, old) => { float h = 1 - y / 82f, q = h * 3.1f + (Hills(x / 15f + y / 20f, y / 6f, seed) - 0.5f) * 3.4f; return steps[Math.Max(0, Math.Min(5, (int)Math.Floor(q + 0.6f + (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16 * 0.8f)))]; }));
        }
        Ui("globe_glass", 82, 5, c =>
        {
            for (int i = 0; i < 4; i++) { float q = 50 - i * 3; uint a = (uint)(150 - i * 40) << 24; c.Oval(0, 0, 50, 50).Fill((x, y, old) => { float u = (x - 40.5f) / 0.82f, v = (y - 40.5f) / 0.82f; return u * u + v * v > (q - 3) * (q - 3) && u * u + v * v <= q * q ? a | 0x0A0818u : old; }); }
            c.Stroke(5, 3, Arc(0, 0, 38, 38, 200, 258)).Fill((x, y, old) => 0xD0FFFFFFu); c.Oval(-10, -37, 2, 2).Fill((x, y, old) => 0xD0FFFFFFu); c.Stroke(2, 2, Arc(0, 0, 40, 40, 30, 66)).Fill((x, y, old) => 0x60FFFFFFu);
        });
        Ui("globe_line", 48, 4, c => { c.Oval(0, 0, 49, 49).Fill(0x90FFFFFF); c.Oval(0, 8, 40, 38).Fill((x, y, old) => 0xD8FFFFFFu); });
    }

    static readonly float[] Coat = { -13, -36, -34, -26, -47, 8, -30, 14, -24, 0, -28, 41, 28, 41, 24, 0, 30, 14, 47, 8, 34, -26, 13, -36, 0, -26 };
    static readonly float[] Mitt = { -17, 40, -22, 2, -22, -30, -11, -32, -8, -10, -7, -40, 5, -40, 7, -11, 10, -34, 21, -32, 19, 0, 28, -14, 38, -6, 22, 20, 18, 40 };
    static readonly float[] Shoe = { -42, 20, -42, -10, -30, -20, -14, -14, 6, -2, 32, 2, 44, 12, 42, 22 };

    static void Item(string name, Action<PixelCanvas> draw) => Ui("item_" + name, 36, 4, draw, true);
    static void Hoop(PixelCanvas c, Ramp r, float w, float x, float y, float rx, float ry) { c.Stroke(w, w, Arc(x, y, rx, ry, 0, 360, 0, 24)).Shade(r, 0.8f); c.Stroke(w * 0.4f, w * 0.4f, Arc(x, y, rx, ry, 190, 280)).Fill(r.Shine); }

    /// <summary>A weapon lying from the lower left to the upper right; inside, x runs along it.</summary>
    static void Arm(string name, Ramp steel, Ramp guard, Ramp grip, float[] blade, Action<PixelCanvas> more = null) => Item("weapon_" + name, c =>
    {
        c.Set(0, 0, 45); c.Poly(blade).Shade(steel, 1.4f, false, 0.42f, 0.6f, true); c.Stroke(8, 7, -20, 0, -46, 0).Shade(grip, 0.6f);
        for (int i = 0; i < 3; i++) c.Stroke(2, 2, -26 - i * 7, -4, -28 - i * 7, 4).Within().Fill(grip.Dark);
        c.Stroke(8, 8, -17, -12, -17, 12).Shade(guard, 0.6f); more?.Invoke(c);
    });

    static void Items()
    {
        Ramp silver = Ramp.Of(0xB4C4DC), leather = Ramp.Of(0x8A5A44), bone = Ramp.Of(0xE8DCC4), paper = Ramp.Of(0xE8D8AC);
        Arm("plain", silver, Brass, Ramp.Of(0x8A3A3C), new float[] { -14, -6, 38, -6, 50, 0, 38, 6, -14, 6 });
        Arm("keeper", Ramp.Of(0x9CA8BC), Brass, Ramp.Of(0x4A4258), new float[] { -14, -7, 22, -11, 50, -24, 42, 0, 22, 9, -14, 8 }, c => { c.Oval(-50, 0, 5, 5).Shade(Brass, 0.7f); });
        Arm("oar", Wood, Rope, Wood, new float[] { -14, -5, 8, -7, 20, -14, 48, -13, 50, 13, 20, 14, 8, 7, -14, 5 }, c => c.Stroke(4, 4, 20, 11, 46, 11).Fill(0xE4F0FF));
        Arm("tide", Ramp.Of(0x6EB8C8), JadeR, Ramp.Of(0x2E5670), new float[] { -14, -7, 0, -10, 12, -3, 26, -8, 50, -2, 36, 5, 20, 3, 6, 9, -14, 6 }, c => c.Oval(-49, 0, 5, 5).Fill(0xF4F8FF));
        Arm("leech", Ramp.Of(0x5E4A62), Ramp.Of(0x8E2E3A), Ramp.Of(0x3E2C3A), new float[] { -14, -9, 24, -10, 50, 1, 24, 10, -14, 9 }, c => { foreach (float x in new[] { -4f, 10f, 24f }) c.Oval(x, 0, 4, 4).Fill(0xF0484C); });
        Arm("willow", Ramp.Of(0xA8D69A), Leaf, Leaf, new float[] { -14, -2, 6, -9, 32, -7, 52, 0, 32, 6, 6, 8, -14, 2 }, c => c.Stroke(2, 2, -10, 0, 44, 0).Fill(0x5A8A50));
        Item("weapon_sickle", c => { c.Stroke(9, 8, -36, 42, 2, -2).Shade(Wood, 0.2f); c.Stroke(2, 2, -28, 26, -20, 34).Within().Fill(Rope.Lite); c.Blob(-4, 2, -14, -30, 14, -48, 46, -26, 42, 0, 34, -20, 14, -30, 4, -18, 8, -2).Shade(silver, 0.5f, false, 0.35f, 0.65f, true); });

        Item("head_hat", c => { c.Blob(-52, 22, -8, -36, 8, -36, 52, 22, 0, 34).Shade(Straw, 0.3f); foreach (float x in new[] { -32f, -14f, 6f, 24f }) c.Stroke(2, 2, 0, -30, x, 26).Within().Fill(Straw.Dark); c.Oval(20, 10, 7, 6).Fill(0x2A2034); });
        Item("head_band", c => { var r = Ramp.Of(0x5668B4); c.Stroke(9, 5, 28, 0, 40, 18, 32, 38).Shade(r, 0); c.Stroke(9, 5, 28, 0, 46, 8, 48, 30).Shade(r, 0); c.Poly(-44, -10, -20, -20, 16, -18, 34, -8, 34, 10, 14, 0, -20, -2, -42, 12).Shade(r, 0.1f); c.Oval(-6, -10, 7, 7).Shade(Brass, 0.8f); });
        Item("head_pin", c => { c.Set(0, 0, 45); c.Poly(-50, 0, 20, -5, 20, 5).Shade(Ramp.Of(0xC08048), 0.8f); for (int i = 0; i < 5; i++) { double a = i * Math.PI * 0.4; c.Oval(30 + (float)Math.Cos(a) * 11, (float)Math.Sin(a) * 11, 8, 8).Shade(Ramp.Of(0xF0889C), 0.7f); } c.Oval(30, 0, 5, 5).Fill(0xFFE08A); });
        Item("head_leaf", c => { Hoop(c, Wood, 7, 0, 8, 38, 20); for (int i = 0; i < 11; i++) { double a = i * Math.PI / 5.5; float x = (float)Math.Cos(a) * 38, y = 8 + (float)Math.Sin(a) * 20; c.Blob(x - 9, y + 3, x - 5, y - 8, x + 8, y - 13, x + 6, y + 3).Shade(Ramp.Of(i % 3 == 0 ? 0x9CBE58 : 0x5E9A50), 0.5f); } });

        void Robe(string name, int cloth, int trim, Action<PixelCanvas, Ramp> more) => Item("robe_" + name, c =>
        {
            Ramp r = Ramp.Of(cloth), t = Ramp.Of(trim); c.Poly(Coat).Shade(r, 0.3f, false, 0.28f, 0.64f); foreach (int m in new[] { -1, 1 }) c.Stroke(3, 3, m * 25, -14, m * 24, 4).Fill(r.Line);
            c.Stroke(5, 5, -12, -36, 2, -4, 5, 10).Shade(t, 0); c.Stroke(5, 5, 12, -36, 2, -12).Shade(t, 0); more(c, r); c.Stroke(8, 8, -24, 10, 24, 10).Within().Shade(t, 0); c.Box(-4, 7, 8, 18).Shade(t, 0);
        });
        Robe("road", 0x74809C, 0xD8CCB0, (c, r) => { c.Box(9, 22, 13, 11).Fill(0xA88A66); c.Stroke(2, 2, 9, 20, 24, 20).Fill(r.Line); });
        Robe("disciple", 0xE0CC9C, 0xC0603A, (c, r) => { c.Oval(-15, 27, 7, 8).Fill(0xC0603A); c.Oval(-15, 28, 3, 4).Fill(0xFFE08A); });
        Robe("eel", 0x466A7C, 0x243C50, (c, r) => { for (int i = 0; i < 9; i++) c.Stroke(3, 3, -22 + i * 6, 22 + i % 2 * 7, -19 + i * 6, 25 + i % 2 * 7, -16 + i * 6, 22 + i % 2 * 7).Within().Fill(0x8EC4C8); });
        Robe("moss", 0x6E8648, 0x4A5A34, (c, r) => { for (int i = 0; i < 13; i++) c.Stroke(4, 2, -28 + i * 4.6f, 18 + i % 3 * 5, -29 + i * 4.6f, 46).Fill(i % 3 == 0 ? 0xAEC466 : 0x8A7848); });
        Robe("bark", 0x8A6448, 0x5E8A4C, (c, r) => { for (int i = 0; i < 8; i++) c.Stroke(3, 3, -26 + i * 7, -12 + i % 3 * 8, -25 + i * 7, 8 + i % 2 * 26).Within().Fill(i % 2 == 0 ? r.Dark : r.Lite); });

        Item("hands_wrap", c => { c.Stroke(12, 9, 12, 20, 32, 28, 46, 18).Shade(bone, 0); c.Oval(-6, 0, 32, 30).Shade(bone, 0.8f); foreach (float q in new[] { 22f, 11f }) c.Stroke(3, 3, Arc(-6, 0, q, q * 0.92f, 30, 330)).Fill(bone.Dark); c.Oval(14, -14, 5, 4).Fill(0xB93A3E); });
        void Glove(string name, int rgb, float flip, Action<PixelCanvas, Ramp> more) => Item("hands_" + name, c => { Ramp r = Ramp.Of(rgb); c.Set(0, 0, 0, flip); c.Poly(Mitt).Shade(r, 0.3f); c.Stroke(3, 3, -12, 2, 10, 2).Fill(r.Dark); more(c, r); });
        Glove("glove", 0xA04048, 1, (c, r) => c.Stroke(8, 8, -19, 30, 19, 30).Shade(Brass, 0));
        Glove("right", 0x6E4A6A, -1, (c, r) => { c.Stroke(3, 3, -12, 30, -4, 14, 4, 26, 12, 10).Fill(0xF07A60); foreach (float x in new[] { -16f, -1f, 15f }) c.Oval(x, -32, 4, 6).Fill(0xE8DCC4); });
        Item("hands_porter", c => { foreach (int m in new[] { -1, 1 }) { c.Poly(m * 46, -24, m * 8, -30, m * 6, 26, m * 40, 34).Shade(leather, 0.2f); for (int i = 0; i < 3; i++) c.Stroke(4, 4, m * 42, -12 + i * 15, m * 8, -16 + i * 15).Within().Fill(i % 2 == 0 ? Straw.Lite : Straw.Base); } });

        Item("belt_rope", c => { Hoop(c, Straw, 11, 0, -10, 38, 20); c.Stroke(8, 6, 8, 8, 2, 26, 8, 44).Shade(Straw, 0); c.Stroke(8, 6, 10, 8, 26, 26, 30, 40).Shade(Straw, 0); c.Oval(8, 9, 9, 8).Shade(Straw, 0.6f); for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6; c.Dot((float)Math.Cos(a) * 38, -10 + (float)Math.Sin(a) * 20, Straw.Line); } });
        Item("belt_keys", c => { foreach (float a in new[] { 32f, -32f, 0f }) { Ramp r = a == 0 ? Brass : silver; c.Set(0, -24, a); c.Stroke(6, 6, 0, 14, 0, 64).Shade(r, 0); c.Stroke(5, 5, 0, 62, 11, 62).Shade(r, 0); c.Stroke(5, 5, 0, 50, 9, 50).Shade(r, 0); } c.Reset(); Hoop(c, Brass, 8, 0, -24, 17, 17); });
        Item("belt_vine", c => { Hoop(c, Ramp.Of(0x6E9444), 9, 0, -4, 38, 22); for (int i = 0; i < 7; i++) { double a = i * Math.PI / 3.5 + 0.3; float x = (float)Math.Cos(a) * 38, y = -4 + (float)Math.Sin(a) * 22; c.Blob(x, y + 4, x - 10, y - 5, x + 1, y - 14, x + 9, y - 4).Shade(Ramp.Of(0x8CC05A), 0.5f); } c.Oval(4, 20, 6, 6).Shade(Scarlet, 0.8f); c.Oval(-10, 22, 5, 5).Shade(Scarlet, 0.8f); });
        Item("belt_chain", c => { for (int i = 0; i < 14; i++) { double a = i * Math.PI / 7; float x = (float)Math.Cos(a) * 37, y = -6 + (float)Math.Sin(a) * 22; c.Oval(x, y, i % 2 == 0 ? 10 : 6, 7).Shade(Iron, 0.8f); if (i % 2 == 0) c.Oval(x, y, 3.4f, 2).Fill(Iron.Line); } c.Box(-9, 10, 20, 26).Shade(Ramp.Of(0x8E5A48), 0.5f); c.Oval(1, 20, 3, 4).Fill(0x1E1626); });

        void Feet(string name, Ramp r, Action<PixelCanvas> more) => Item("feet_" + name, c => { c.Set(13, -20, 0, 0.74f, 0.8f); c.Poly(Shoe).Shade(r.Darker(0.2f), 0.5f); c.Set(-10, 21, 0, 0.78f, 0.84f); c.Poly(Shoe).Shade(r, 0.5f); c.Oval(-28, -11, 10, 4).Fill(r.Line); more(c); });
        Feet("straw", Straw, c => { for (int i = 0; i < 6; i++) c.Stroke(2, 2, -28 + i * 12, -10, -32 + i * 12, 22).Within().Fill(Straw.Dark); c.Stroke(5, 5, -12, -14, 6, 8).Within().Fill(0xB93A3E); });
        Feet("clogs", Wood, c => { c.Box(-34, 20, 14, 14).Shade(OldWood, 0); c.Box(14, 20, 14, 14).Shade(OldWood, 0); c.Stroke(7, 7, -16, -14, 2, 4, 18, -2).Shade(Scarlet, 0); });
        Feet("felt", Ramp.Of(0x706A8C), c => { c.Stroke(5, 5, -42, 20, 42, 20).Fill(0xE4E0E8); c.Stroke(6, 6, -42, -8, -28, -18, -12, -12).Fill(0xE4E0E8); });
        Feet("goat", Ramp.Of(0xA88C70), c => { c.Poly(18, 0, 44, 8, 44, 22, 18, 22).Within().Fill(0x3E3240); for (int i = 0; i < 5; i++) c.Stroke(4, 3, -40 + i * 8, -14, -42 + i * 8, -2).Fill(0xE8DCC4); });

        Item("ring_copper", c => { Hoop(c, Ramp.Of(0xC8743E), 9, -11, 7, 25, 25); Hoop(c, Ramp.Of(0xE89A5C), 9, 13, -7, 25, 25); });
        Item("ring_brother", c => { Hoop(c, silver, 13, 0, 2, 31, 31); foreach (float x in new[] { -12f, 0f, 12f }) c.Stroke(3, 3, x, 29, x * 1.1f, 36).Fill(0x3E4A66); });
        Item("ring_stone", c => { Hoop(c, Rock, 13, 0, 10, 29, 28); c.Poly(-14, -20, -8, -40, 10, -40, 16, -20, 0, -10).Shade(Ramp.Of(0x6AA87C), 0.5f, false, 0.4f, 0.65f, true); });
        Item("charm_burnt", c => { c.Stroke(4, 4, -6, -34, 0, -48, 8, -34).Shade(Scarlet, 0); c.Poly(-18, -34, 16, -36, 23, -4, 16, 38, -14, 42, -23, 6).Shade(Ramp.Of(0x5A4652), 0.3f); Bolt(c, 0x7AA8FF, 9, 5, -30, -9, -6, 8, 4, -4, 36); });
        Item("charm_scale", c => { c.Blob(0, -52, 34, -26, 34, 20, 0, 48, -34, 20, -34, -26).Shade(Ramp.Of(0x3E98A0), 0.7f, false, 0.3f, 0.64f); foreach (float q in new[] { 40f, 26f, 13f }) c.Stroke(3, 3, Arc(0, 36, q * 0.72f, q * 1.4f, 205, 335)).Within().Fill(0x9CE4DC); c.Oval(-11, -12, 5, 7).Fill(0xF0FFFC); });
        Item("charm_coin", c => { c.Oval(0, 0, 40, 40).Shade(Brass, 0.9f); c.Stroke(3, 3, Arc(0, 0, 30, 30, 0, 360, 0, 24)).Fill(Brass.Dark); c.Box(-11, -11, 22, 22).Fill(0x2A2034); foreach (var (x, y) in new[] { (0f, -21f), (21f, 0f), (0f, 21f), (-21f, 0f) }) c.Stroke(4, 4, x - 3, y - 3, x + 3, y + 3).Fill(Brass.Line); c.Oval(24, 22, 6, 5).Fill(0x5E9A7C); });
        Item("charm_cup", c => { c.Blob(-38, -16, 38, -16, 34, 18, 14, 38, -14, 38, -34, 18).Shade(Ramp.Of(0xC4DCD8), 0.3f); c.Oval(0, -15, 36, 11).Shade(Ramp.Of(0xE8F4F0), 0.2f); c.Oval(0, -14, 28, 7).Fill(0x9A6A3C); c.Poly(14, -6, 22, 10, 28, -8).Fill(0x9A6A3C); c.Stroke(4, 4, -24, 6, -12, 14, -2, 6, 10, 16).Fill(0x4A78A8); });
        Item("charm_bell", c => { c.Stroke(5, 5, 0, -30, -9, -46, 9, -46, 0, -30).Shade(Scarlet, 0); c.Blob(-12, -32, 12, -32, 26, 8, 36, 26, -36, 26, -26, 8).Shade(Brass, 0.4f, false, 0.3f, 0.64f, true); c.Stroke(6, 6, -30, 23, 30, 23).Shade(Brass.Darker(0.2f), 0); c.Oval(0, 33, 7, 7).Shade(Iron, 0.7f); c.Stroke(3, 3, -12, 2, 12, 2).Fill(Brass.Dark); });
        Item("charm_rift", c => { c.Poly(0, -44, 24, -10, 18, 28, 0, 44, -20, 26, -24, -12).Shade(Ramp.Of(0x3E3A86), 0.6f); c.Poly(3, -32, 8, -4, 2, 34, -7, 4).Fill(0xA8B4FF); c.Poly(2, -20, 4, -2, 1, 20, -3, 2).Fill(0xFFFFFF); foreach (var (x, y) in new[] { (-34f, -30f), (34f, -24f), (32f, 34f) }) c.Oval(x, y, 3, 3).Fill(0xC4CCFF); });

        Item("heal_powder", c => { c.Poly(-34, -18, 34, -18, 38, 36, -38, 36).Shade(paper, 0.2f); c.Poly(-34, -18, 0, -40, 34, -18, 0, 6).Shade(paper.Darker(0.14f), 0.2f); c.Oval(0, 6, 9, 9).Shade(Scarlet, 0.7f); c.Stroke(4, 4, -20, 26, 18, 26).Fill(0x8A6E58); });
        Item("heal_rice", c => { c.Blob(-44, 34, -30, -2, 0, -48, 30, -2, 44, 34).Shade(Ramp.Of(0xF0ECE0), 0.5f); foreach (var (x, y) in new[] { (-6f, -18f), (8f, -8f), (-14f, 0f), (4f, 4f) }) c.Dot(x, y, 0xFFC4BCB8); c.Poly(-40, 10, 40, 10, 40, 34, -40, 34).Within().Shade(Leaf, 0.4f); c.Stroke(2, 2, -36, 22, 36, 22).Within().Fill(Leaf.Dark); });
        Item("heal_meat", c => { c.Stroke(4, 4, 0, -24, -6, -46, 8, -44).Shade(Rope, 0); c.Blob(-30, -10, -10, -32, 20, -28, 38, 4, 22, 34, -14, 38, -36, 16).Shade(Ramp.Of(0xA84A3E), 0.7f); c.Stroke(6, 4, -20, 4, 2, -8, 20, 4).Fill(0xE8A08C); c.Stroke(5, 4, -14, 22, 6, 12, 22, 20).Fill(0xE8A08C); });
        Item("book_swap", c => { for (int k = 0; k < 3; k++) { c.Set(-6 + k * 6, 0, 14 - k * 11); c.Box(-24, -36, 48, 72).Shade(k == 2 ? paper : paper.Darker(0.18f * (2 - k)), 0.1f, true); } foreach (var (x, y) in new[] { (-10f, -10f), (10f, 10f) }) { c.Oval(x, y - 9, 6, 6).Fill(x < 0 ? 0x3E3A58 : 0xB93A3E); c.Poly(x - 8, y + 12, x, y - 5, x + 8, y + 12).Fill(x < 0 ? 0x3E3A58 : 0xB93A3E); } });
        Item("book_lightning", c => { c.Poly(-42, -24, -10, -34, 38, -26, 44, 20, 12, 34, -38, 28).Shade(Ramp.Of(0x8A5C42), 0.4f); Bolt(c, 0xE8B44C, 9, -22, -28, -4, -8, -14, 4, 12, 10, 6, 32); c.Stroke(4, 2, -4, -8, 18, -14, 34, -4).Fill(0x33202A); c.Stroke(4, 2, 12, 10, 32, 14).Fill(0x33202A); });
        Item("book_reverse", c => { c.Set(0, 0, 8); c.Box(-32, -36, 68, 74).Shade(Ramp.Of(0x6E4C94), 0.1f, true); c.Box(-32, -36, 60, 68).Shade(paper, 0.1f, true); foreach (float x in new[] { -18f, -2f, 14f }) c.Stroke(4, 3, x + 5, -24, x - 5, -10, x + 5, 2, x - 4, 16).Fill(0xB93A3E); });
    }

    static void Empties()
    {
        void Empty(string slot, Action<PixelCanvas> shape) => Ui("slot_" + slot, 24, 4, c => { shape(c); c.Fill(0xFFFFFFFF); });
        Empty("weapon", c => { c.Set(0, 0, 45); c.Poly(-14, -7, 36, -7, 48, 0, 36, 7, -14, 7).Stroke(8, 8, -18, -14, -18, 14).Stroke(8, 8, -20, 0, -46, 0); });
        Empty("head", c => c.Blob(-50, 24, -8, -36, 8, -36, 50, 24, 0, 34)); Empty("robe", c => c.Poly(Coat)); Empty("hands", c => c.Poly(Mitt)); Empty("feet", c => c.Poly(Shoe));
        Empty("belt", c => c.Box(-46, -10, 92, 20).Box(-13, -17, 26, 34)); Empty("ring", c => c.Stroke(12, 12, Arc(0, 0, 28, 28, 0, 360, 0, 24))); Empty("charm", c => c.Blob(0, -52, 34, -26, 34, 20, 0, 48, -34, 20, -34, -26));
    }
}
