using System;
using VanDao;

/// <summary>Everything that stands, lies or flies in the scene. Drawing units are figure pixels, 84 to a unit, with the foot at 0, 0.</summary>
static partial class ArtGen
{
    static readonly Ramp Wood = Ramp.Of(0x9A6E48), OldWood = Ramp.Of(0x75584A), Rock = Ramp.Of(0x8E90A0), Straw = Ramp.Of(0xD6B26A), Rope = Ramp.Of(0xCBB07A), Brass = Ramp.Of(0xD9A648), Iron = Ramp.Of(0x7C86A0), Cloth = Ramp.Of(0xE0D6C0), Scarlet = Ramp.Of(0xB93A3E), Leaf = Ramp.Of(0x5E9A50), Glass = Ramp.Of(0xAEBCF6);

    static void Prop(string name, float left, float top, float right, float bottom, Action<PixelCanvas> draw, float shadow = 0, string kind = "lit", bool outline = true, Action<PixelCanvas> glow = null, float size = 1)
    {
        float S = 0.5f * size;
        int l = (int)Math.Ceiling(-left * S) + 2, t = (int)Math.Ceiling(-top * S) + 2, w = l + (int)Math.Ceiling(right * S) + 2, h = t + (int)Math.Ceiling(bottom * S) + 2;
        var c = new PixelCanvas(w, h, S, l, t);
        draw(c);
        c.Reset();
        if (outline) c.Outline();
        glow?.Invoke(c);
        c.Reset();
        if (shadow > 0) c.Oval(0, 2, shadow, shadow * 0.26f + 2).Fill((x, y, old) => old >> 24 != 0 ? old : 0x7814122A);
        Save(name, c, l, t, kind);
    }

    static void Halo(PixelCanvas c, float x, float y, float r, int rgb)
    {
        for (int i = 3; i >= 1; i--) { uint a = (uint)(34 + (3 - i) * 26); c.Oval(x, y, r * i / 3, r * i / 3).Fill((px, py, old) => old >> 24 == 255 ? Ink.Mix(old, Ink.Rgb(rgb), 0.10f) : a << 24 | (uint)rgb); }
    }
    static void Mossy(PixelCanvas c, float x, float y, float w, float h, int seed) => c.Oval(x, y, w, h).Within().Fill((px, py, old) => old != 0 && Noise(px / 2.4f, py / 2f, seed) > 0.45f ? Mosses[Math.Min(2, (int)(Noise(px / 1.3f, py / 1.3f, seed + 40) * 3))] : old);
    static void Grain(PixelCanvas c, Ramp r, int n, float x0, float x1, float y0, float y1, int seed) { var q = new Random(seed); for (int i = 0; i < n; i++) { float x = x0 + (float)q.NextDouble() * (x1 - x0), y = y0 + (float)q.NextDouble() * (y1 - y0); c.Stroke(1, 1, x, y, x + q.Next(-2, 3), y + 6 + q.Next(16)).Within().Fill(q.Next(4) == 0 ? r.Lite : r.Dark); } }
    static void Binding(PixelCanvas c, float x0, float x1, float y, int turns) { for (int i = 0; i < turns; i++) c.Stroke(5, 5, x0, y + i * 6, (x0 + x1) / 2, y + 4 + i * 6, x1, y + i * 6).Shade(Rope, 0.1f, false, 0.2f, 0.7f); for (float x = x0 + 4; x < x1; x += 8) c.Stroke(1, 1, x, y, x + 3, y + turns * 6).Within().Fill(Rope.Dark); }

    static void Props()
    {
        // ---- the landing ----
        Prop("column", -46, -230, 46, 22, c =>
        {
            c.Blob(-36, 10, -34, -14, 0, -20, 34, -14, 36, 10, 0, 18).Shade(Rock.Darker(0.2f), 0.4f, true);
            c.Poly(-29, -214, 29, -214, 31, -4, 16, 4, -16, 4, -31, -4).Shade(OldWood, 0.05f, true, 0.25f, 0.6f);
            Grain(c, OldWood, 26, -24, 24, -200, -20, 3);
            c.Oval(0, -214, 29, 11).Shade(Ramp.Of(0xB08C68), 0.4f, true); c.Oval(0, -214, 18, 6.6f).Fill(OldWood.Base); c.Oval(0, -214, 15, 5).Fill(0xB08C68); c.Oval(0, -214, 7, 2.6f).Fill(OldWood.Dark);
            Binding(c, -31, 31, -142, 4); c.Stroke(4, 3, 20, -124, 25, -100, 19, -82).Shade(Rope, 0);
            c.Poly(-10, -100, 8, -102, 9, -66, -9, -64).Shade(Cloth, 0.1f); c.Stroke(2, 2, 0, -95, -3, -86, 4, -80, -2, -71).Fill(0xB93A3E); // a charm somebody pasted on
            Mossy(c, 0, -8, 34, 24, 4);
        }, 44);
        Prop("snag", -50, -118, 50, 20, c =>
        {
            c.Poly(-26, 6, -21, -42, -24, -78, -13, -102, -4, -82, 6, -112, 15, -76, 24, -62, 21, -26, 31, 6, 4, 13).Shade(OldWood, 0.1f, true);
            c.Stroke(8, 4, 17, -56, 34, -72, 42, -94).Shade(OldWood, 0.2f); c.Stroke(5, 3, -18, -60, -34, -74, -36, -84).Shade(OldWood, 0.2f);
            Grain(c, OldWood, 14, -18, 18, -84, -10, 8); c.Oval(-2, -46, 6, 9).Fill(OldWood.Line);
            Binding(c, -23, 22, -32, 2); Mossy(c, 0, -4, 30, 20, 9);
        }, 42);
        Prop("lamp_post", -18, -114, 36, 10, c =>
        {
            c.Oval(0, 1, 12, 6).Shade(Rock, 0.6f, true); c.Stroke(7, 6, 0, -2, 0, -104).Shade(Wood, 0, true); c.Stroke(5, 5, -8, -106, 30, -106).Shade(Wood, 0.2f, true); c.Stroke(3.4f, 3.4f, 1, -84, 17, -103).Shade(OldWood, 0); c.Stroke(1, 1, 24, -104, 24, -101).Fill(0x2A2434); Binding(c, -4.4f, 4.4f, -60, 2);
        }, 15);
        foreach (bool lit in new[] { true, false })
            Prop(lit ? "lantern_lit" : "lantern_dark", -20, -2, 20, 54, c =>
            {
                Ramp paper = lit ? new Ramp(0xFFB8552E, 0xFFF08A3C, 0xFFFFC05A, 0xFFFFE08A, 0xFFFFF6CE) : Ramp.Of(0x7A7284);
                c.Stroke(2, 2, 0, -2, 0, 5).Fill(0x3A2C38); c.Blob(-11, 6, 11, 6, 19, 24, 11, 42, -11, 42, -19, 24).Shade(paper, 0.3f, false, lit ? 0.1f : 0.25f, lit ? 0.84f : 0.6f);
                if (lit) c.Oval(0, 26, 7, 10).Fill(paper.Shine);
                foreach (int m in new[] { -1, 1 }) c.Stroke(1, 1, m * 5, 8, m * 10, 24, m * 5, 40).Within().Fill(paper.Dark);
                c.Box(-9, 4, 18, 5).Shade(Scarlet, 0, false); c.Box(-9, 40, 18, 5).Shade(Scarlet, 0, false); c.Stroke(2.4f, 2, 0, 44, 0, 52).Fill(0xE2B252);
            }, 0, lit ? "unlit" : "lit");
        Prop("strip", -11, -4, 11, 52, c => { c.Poly(-4, -2, 4, -2, 7, 14, 2, 30, 6, 50, -2, 47, -5, 30, -1, 14).Shade(Ramp.Of(0xEEF0F2), 0.1f); c.Stroke(2, 2, 0, 8, 3, 16, 0, 26).Fill(0xB93A3E); });
        Prop("net_rack", -54, -100, 54, 10, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Stroke(6, 6, m * 45, 4, m * 45, -94).Shade(Wood, 0, true);
            c.Stroke(5, 5, -52, -88, 52, -88).Shade(Wood, 0, true);
            c.Poly(-42, -84, 42, -84, 40, -56, 36, -14, 16, -6, -14, -8, -34, -16, -41, -50).Fill((x, y, old) => old != 0 ? old : (x + y) % 5 == 0 || (x - y + 500) % 5 == 0 ? 0xFFE0CEA0 : 0u);
            c.Poly(-10, -44, 6, -42, 8, -24, -8, -22).Fill((x, y, old) => old == 0xFFE0CEA0 ? 0u : old);
            for (int i = -4; i <= 4; i++) c.Oval(i * 9, -8 - Math.Abs(i) * 1.8f, 3.4f, 3).Shade(Ramp.Of(i % 2 == 0 ? 0xC86A44 : 0x5A8A9A), 0.8f);
            c.Oval(22, -70, 6, 3).Shade(Ramp.Of(0x9AB4C4), 0.6f);
        }, 48);
        Prop("rice_sacks", -50, -58, 50, 12, c =>
        {
            foreach (var (x, y, k) in new[] { (-24f, 4f, 0xD8C090), (24f, 5f, 0xC8AC7C), (0f, -20f, 0xE4D0A4) })
            {
                Ramp r = Ramp.Of(k); c.Blob(x - 25, y, x - 24, y - 26, x, y - 29, x + 24, y - 26, x + 25, y, x, y + 5).Shade(r, 0.6f, true);
                foreach (int m in new[] { -1, 1 }) c.Stroke(2, 2, x + m * 17, y - 24, x + m * 18, y).Within().Fill(0x8A5A3E);
                c.Oval(x, y - 12, 6, 6).Fill(0xB04A3E); c.Oval(x, y - 12, 3, 3).Fill(r.Lite);
            }
        }, 46);
        Prop("banner", -36, -176, 42, 10, c =>
        {
            c.Stroke(6, 5, 0, 5, 0, -168).Shade(Wood, 0, true); c.Oval(0, -170, 5, 5).Shade(Brass, 0.8f); c.Stroke(4, 4, -20, -154, 32, -156).Shade(Wood, 0);
            c.Poly(-16, -152, 29, -154, 30, -112, 28, -60, 20, -70, 11, -56, 3, -68, -6, -54, -15, -66).Shade(Ramp.Of(0xD8CCB4), 0.1f, true); c.Poly(-16, -152, 29, -154, 29, -146, -16, -144).Shade(Scarlet, 0);
            c.Oval(7, -118, 10, 11).Shade(Scarlet, 0.8f); c.Oval(7, -116, 4, 6).Fill(0xFFE09A); c.Stroke(3, 3, -8, -86, 0, -93, 7, -86, 15, -93, 23, -86).Fill(0x4A6E90); c.Stroke(2, 2, -6, -78, 2, -83, 8, -78, 15, -83, 21, -78).Fill(0x4A6E90);
        }, 16);
        Prop("tea_table", -48, -46, 48, 14, c =>
        {
            foreach (int m in new[] { -1, 1 }) c.Box(m * 34 - 4, -16, 8, 22).Shade(OldWood, 0, true);
            c.Poly(-42, -24, 42, -24, 45, -13, -45, -13).Shade(Ramp.Of(0x8E4A3C), 0.6f, true);
            c.Blob(-24, -22, -26, -34, -15, -42, -4, -34, -5, -22).Shade(Ramp.Of(0x5E8A80), 0.6f, true, 0.3f, 0.6f, true); c.Stroke(3, 2.4f, -5, -28, 2, -34).Shade(Ramp.Of(0x5E8A80), 0); c.Oval(-15, -42, 2.4f, 2.4f).Fill(0xE2B252);
            foreach (float x in new[] { 12f, 27f }) { c.Poly(x - 5, -31, x + 5, -31, x + 3, -22, x - 3, -22).Shade(Ramp.Of(0xE6E2D8), 0.1f); c.Oval(x, -30, 3.4f, 1.2f).Fill(0x9A6A3C); }
        }, 44);
        Prop("boat", -236, -62, 238, 52, c =>
        {
            Ramp hull = Ramp.Of(0x7A4C3C), deck = Ramp.Of(0xB08258);
            c.Poly(-226, -26, -124, 34, -60, 43, 60, 43, 128, 34, 230, -28, 118, -34, 0, -38, -114, -34).Shade(hull, 0.5f, true, 0.3f, 0.62f);
            c.Stroke(3, 3, -200, -4, -118, 24, 0, 32, 120, 24, 204, -8).Within().Fill(hull.Dark);
            c.Poly(-182, -18, -106, 14, 0, 21, 108, 14, 188, -20, 100, -26, 0, -29, -98, -26).Shade(deck, 0.2f, true, 0.2f, 0.7f);
            for (int i = -9; i <= 9; i++) c.Stroke(1, 1, i * 18, -30, i * 18, 22).Within().Fill((x, y, old) => old == deck.Base || old == deck.Lite ? deck.Dark : old);
            for (int i = -1; i <= 1; i++) c.Poly(i * 84 - 7, -30, i * 84 + 7, -30, i * 84 + 7, 21, i * 84 - 7, 21).Within().Shade(OldWood, 0, true);
            c.Stroke(5, 5, -224, -27, -114, -35, 0, -39, 118, -35, 228, -29).Shade(Ramp.Of(0xC8986A), 0);
            c.Oval(133, -7, 16, 8).Shade(Rope, 0.6f, true); c.Oval(133, -8, 7, 3).Fill(Rope.Line);
            c.Blob(-60, 8, -62, -14, -44, -22, -26, -14, -28, 8).Shade(Straw, 0.5f, true); c.Stroke(3, 3, -61, -6, -27, -6).Within().Fill(0xB93A3E); // the ferry's bundle
            c.Stroke(5, 3, 40, -16, 196, -46).Shade(Wood, 0.2f); c.Poly(192, -50, 224, -60, 230, -52, 196, -40).Shade(Wood, 0.3f, true);
        });
        for (int v = 0; v < 6; v++)
        {
            int seed = v; // the tall ones hide somebody who stands behind them
            float grown = v < 3 ? 1 : 1.5f;
            Prop((v < 3 ? "reeds_" : "reeds_tall_") + v % 3, -80, -112 * grown, 80, 8, c =>
            {
                var r = new Random(seed * 7 + 3);
                for (int i = 0; i < (seed < 3 ? 34 : 52); i++)
                {
                    float x = r.Next(-62, 62), tall = (40 + r.Next(54)) * grown, bend = r.Next(-8, 18), lay = i / 34f;
                    Ramp k = Ramp.Of(new[] { 0x5E8066, 0x7C9A6C, 0xA2AE74 }[r.Next(3)]).Darker(0.32f * Math.Max(0, 1 - lay));
                    c.Stroke(3, 1.6f, x, 4, x + bend * 0.25f, -tall * 0.5f, x + bend, -tall).Fill(i % 3 == 0 ? k.Lite : k.Base);
                    if (r.Next(2) == 0) c.Stroke(2, 1, x + bend * 0.2f, -tall * 0.35f, x + bend * 0.2f + r.Next(-18, 19), -tall * 0.62f).Fill(k.Dark);
                    if (i % 3 == 0) c.Stroke(5, 4, x + bend, -tall - 1, x + bend + 1, -tall - 14).Shade(Ramp.Of(i % 2 == 0 ? 0xE6DCC0 : 0xA8714E), 0.1f);
                }
            }, 0);
        }

        // ---- where things lie hidden ----
        Prop("loot_basket", -36, -44, 36, 12, c => { c.Blob(-26, -26, -30, -36, -10, -40, 14, -40, 30, -34, 26, -26).Shade(Ramp.Of(0x5A7080), 0.6f, true); c.Poly(-28, -28, 28, -28, 21, 4, -21, 4).Shade(Straw, 0.2f, true); c.Poly(-28, -28, 28, -28, 21, 4, -21, 4).Within().Fill((x, y, old) => old != Straw.Line && (x / 2 + y / 2) % 2 == 0 ? Ink.Mix(old, Straw.Line, 0.22f) : old); c.Box(-29, -30, 58, 5).Shade(Straw, 0, true); }, 32);
        Prop("loot_bundle", -36, -48, 36, 12, c => { c.Blob(-24, 5, -30, -14, -14, -28, 14, -28, 30, -14, 24, 5).Shade(Ramp.Of(0x9A7A68), 0.6f, true); c.Poly(-6, -26, -16, -42, 0, -34, 14, -44, 7, -26).Shade(Ramp.Of(0xB08E78), 0.4f, true); c.Stroke(4, 4, -9, -27, 9, -27).Shade(Scarlet, 0); c.Stroke(1.6f, 1.6f, -10, -16, -12, -2).Within().Fill(0x5A4048); }, 32);
        Prop("loot_chest", -38, -48, 38, 12, c => { c.Blob(-30, -24, -30, -42, 0, -46, 30, -42, 30, -24).Shade(Ramp.Of(0xA06A3E), 0.7f, true); c.Box(-29, -26, 58, 30).Shade(Wood, 0.2f, true); foreach (int m in new[] { -1, 1 }) c.Box(m * 20 - 3, -42, 6, 46).Within().Shade(Brass, 0, true); c.Box(-29, -27, 58, 4).Within().Shade(Brass, 0); c.Box(-6, -30, 12, 12).Shade(Brass, 0.4f, true); c.Box(-1, -26, 2.4f, 5).Fill(0x2A2030); }, 34);
        Prop("loot_shrine", -36, -78, 36, 12, c => { c.Box(-22, -8, 44, 12).Shade(Rock, 0.2f, true); c.Box(-16, -44, 32, 38).Shade(Rock, 0.1f, true); c.Box(-9, -36, 18, 24).Fill(0x241C30); c.Oval(0, -16, 4, 6).Shade(new Ramp(0xFFB0402A, 0xFFE86A34, 0xFFFFA84A, 0xFFFFE08A, 0xFFFFFFE0), 0.6f); c.Poly(-28, -42, 28, -42, 15, -62, 0, -72, -15, -62).Shade(Ramp.Of(0x9A4640), 0.3f, true); c.Stroke(3, 3, -29, -42, 29, -42).Shade(Ramp.Of(0x9A4640), 0); c.Oval(0, -72, 3.4f, 3.4f).Shade(Brass, 0.8f); Mossy(c, -12, 0, 14, 7, 3); }, 28);
        Prop("loot_wreck", -44, -50, 44, 12, c => { c.Poly(-40, 5, -30, -22, 6, -34, 40, -44, 32, 5).Shade(OldWood, 0.3f, true); foreach (int m in new[] { 0, 1, 2 }) c.Stroke(2, 2, -32 + m * 4, -12 + m * 7, 36 - m, -30 + m * 11).Within().Fill(OldWood.Line); c.Stroke(3, 3, 12, -34, 16, 3).Within().Fill(Rope.Lite); c.Oval(-8, -6, 7, 6).Fill(0x201A2C); Mossy(c, -18, -8, 20, 12, 5); }, 38);

        Wilds(); Foes(); Pier(); Effects();
    }

    static void Wilds()
    {
        Prop("wild_tree", -86, -340, 86, 26, c =>
        {
            Ramp bark = Ramp.Of(0x7E5C46);
            c.Poly(-18, -230, 18, -230, 22, -50, 42, 8, 16, 2, 0, 13, -18, 2, -42, 9, -23, -50).Shade(bark, 0.05f, true, 0.26f, 0.6f);
            Grain(c, bark, 26, -16, 16, -220, -14, 6); c.Oval(4, -96, 7, 10).Fill(bark.Line); c.Oval(5, -95, 4, 7).Fill(0x2A1C28);
            c.Stroke(10, 5, 14, -186, 44, -214).Shade(bark, 0.2f); c.Stroke(9, 5, -14, -170, -40, -196).Shade(bark, 0.2f);
            Ramp dark = Ramp.Of(0x34644A), mid = Ramp.Of(0x4A8250), top = Ramp.Of(0x6CA056);
            foreach (var (x, y, w, h, k) in new[] { (-38f, -210f, 40f, 30f, 0), (40f, -216f, 40f, 30f, 0), (0f, -200f, 40f, 28f, 0), (-44f, -248f, 36f, 30f, 1), (42f, -254f, 38f, 32f, 1), (0f, -240f, 44f, 34f, 1), (-20f, -286f, 42f, 32f, 2), (22f, -292f, 38f, 30f, 2), (-2f, -312f, 30f, 20f, 2) })
            {
                Ramp r = k == 0 ? dark : k == 1 ? mid : top; c.Oval(x, y, w, h).Shade(r, 0.9f, false, 0.3f, 0.62f);
                var q = new Random((int)(x * 7 + y)); for (int i = 0; i < 16; i++) { double a = q.NextDouble() * 6.28; float d = 0.55f + 0.5f * (float)q.NextDouble(), lx = x + (float)Math.Cos(a) * w * d, ly = y + (float)Math.Sin(a) * h * d; c.Oval(lx, ly, 4.4f, 3).Fill(i % 5 == 0 ? r.Shine : i % 2 == 0 ? r.Lite : r.Dark); }
            }
            for (int i = 0; i < 9; i++) c.Oval(-52 + i * 13, -226 - i * 47 % 70, 3, 3).Fill(0xE0843E);
            Mossy(c, -14, -8, 24, 22, 6);
        }, 48);
        Prop("wild_rock", -62, -124, 62, 22, c =>
        {
            c.Poly(-50, 8, -45, -46, -16, -96, 20, -110, 46, -52, 53, 6, 18, 16, -22, 15).Shade(Ramp.Of(0x9298AA), 0.35f, true, 0.3f, 0.55f);
            c.Poly(-45, -46, -16, -96, 6, -60, -14, -20).Fill(0xC6CCD6); c.Stroke(2, 2, 20, -108, 10, -52, 24, 10).Fill(0x4C4E68); c.Stroke(2, 2, 10, -52, -14, -20, -22, 12).Fill(0x5E6080);
            Mossy(c, -26, -6, 26, 18, 2); Mossy(c, 24, -92, 18, 14, 7); c.Stroke(3, 2, 30, -78, 42, -96, 40, -112).Shade(Wood, 0); c.Oval(40, -112, 12, 7).Shade(Leaf, 0.8f);
        }, 54);
        Prop("wild_tree_1", -80, -346, 80, 24, c => // a pine that the wind has bent
        {
            Ramp bark = Ramp.Of(0x8E5A4A), low = Ramp.Of(0x2E5C52), high = Ramp.Of(0x43806A);
            c.Poly(-15, -120, 11, -120, 17, -40, 34, 8, 0, 13, -34, 7, -18, -40).Shade(bark, 0.05f, true, 0.26f, 0.6f); c.Stroke(26, 16, -2, -110, 10, -190, -2, -290).Shade(bark, 0.05f, true);
            Grain(c, bark, 22, -12, 12, -240, -10, 11); c.Stroke(9, 5, 4, -160, 48, -182).Shade(bark, 0.2f); c.Stroke(9, 5, 4, -206, -44, -226).Shade(bark, 0.2f);
            foreach (var (x, y, w, k) in new[] { (44f, -180f, 34f, 0), (-42f, -226f, 36f, 0), (30f, -246f, 40f, 0), (-26f, -276f, 40f, 1), (24f, -292f, 34f, 1), (-2f, -318f, 32f, 1) })
            {
                Ramp r = k == 0 ? low : high; c.Blob(x - w, y + 10, x - w * 0.8f, y - 12, x, y - 28, x + w * 0.8f, y - 12, x + w, y + 10, x, y + 14).Shade(r, 0.8f, false, 0.3f, 0.6f);
                for (float q = -w + 6; q < w; q += 7) c.Stroke(2, 1, x + q * 0.8f, y + 6 - Math.Abs(q) * 0.1f, x + q, y + 15).Fill(r.Dark); for (float q = -w * 0.6f; q < w * 0.6f; q += 9) c.Stroke(2, 1, x + q * 0.7f, y - 5, x + q, y - 16 + Math.Abs(q) * 0.3f).Fill(r.Lite);
            }
            Mossy(c, 8, -6, 20, 16, 12);
        }, 44);
        Prop("wild_tree_2", -86, -322, 86, 26, c => // a maple turning red
        {
            Ramp bark = Ramp.Of(0x5E4A5A);
            c.Poly(-13, -200, 13, -200, 15, -50, 34, 9, 6, 4, -8, 13, -36, 8, -16, -50).Shade(bark, 0.05f, true, 0.26f, 0.6f); c.Stroke(12, 6, 4, -120, 36, -170, 50, -210).Shade(bark, 0.2f); c.Stroke(12, 6, -4, -140, -34, -180, -46, -214).Shade(bark, 0.2f); Grain(c, bark, 18, -11, 11, -180, -10, 17);
            foreach (var (x, y, w, h, k) in new[] { (-48f, -204f, 32f, 22f, 0x9C3440), (50f, -200f, 32f, 22f, 0x9C3440), (4f, -206f, 34f, 22f, 0x9C3440), (-30f, -240f, 38f, 26f, 0xC8503C), (34f, -240f, 38f, 26f, 0xC8503C), (0f, -272f, 40f, 28f, 0xE07E40), (-6f, -294f, 24f, 16f, 0xECA24C) })
            {
                Ramp r = Ramp.Of(k); c.Oval(x, y, w, h).Shade(r, 0.9f, false, 0.3f, 0.62f); var q = new Random((int)(x * 5 + y));
                for (int i = 0; i < 18; i++) { double a = q.NextDouble() * 6.28; float d = 0.5f + 0.6f * (float)q.NextDouble(), lx = x + (float)Math.Cos(a) * w * d, ly = y + (float)Math.Sin(a) * h * d; c.Poly(lx - 5, ly, lx, ly - 5, lx + 5, ly, lx, ly + 4).Fill(i % 5 == 0 ? r.Shine : i % 2 == 0 ? r.Lite : r.Dark); }
            }
            foreach (var (x, y) in new[] { (-60f, 6f), (-46f, 14f), (52f, 9f), (66f, 2f), (24f, 17f) }) c.Oval(x, y, 4, 2.6f).Fill(0xE07E40);
        }, 44);
        Prop("wild_rock_1", -92, -166, 92, 26, c => // the big one, split down the middle
        {
            Ramp s = Ramp.Of(0x868CA4);
            c.Poly(-80, 10, -78, -46, -52, -108, -20, -138, -4, -120, -2, 18, -44, 22).Shade(s, 0.35f, true, 0.3f, 0.55f); c.Poly(2, 18, 6, -132, 30, -154, 60, -116, 80, -48, 82, 8, 40, 22).Shade(s.Darker(0.1f), 0.35f, true, 0.3f, 0.55f);
            c.Poly(-78, -46, -52, -108, -28, -72, -46, -22).Fill(0xBEC4D4); c.Poly(8, -128, 30, -152, 42, -100, 22, -70).Fill(0xAEB4C8); c.Stroke(2, 2, -28, -72, -8, -62).Fill(s.Line); c.Stroke(2, 2, 42, -100, 58, -40, 50, 16).Fill(s.Line); c.Stroke(2, 2, -46, -22, -52, 18).Fill(s.Dark);
            Mossy(c, -50, -4, 34, 22, 2); Mossy(c, 40, -138, 26, 18, 7); Mossy(c, 62, 0, 22, 16, 5); for (int i = 0; i < 5; i++) c.Stroke(3, 1.6f, 0, 14, -10 + i * 5, -14 - i % 2 * 8).Fill(i % 2 == 0 ? 0x7CB85A : 0x5E9A50);
        }, 80);
        Prop("wild_stone_1", -50, -140, 50, 18, c => // three that grew together
        {
            foreach (var (x, h, w) in new[] { (22f, 104f, 20f), (-20f, 84f, 20f), (4f, 128f, 22f) }) { Ramp s = Ramp.Of(0x7E80A6); c.Poly(x - w, 8, x - w * 0.5f, -h * 0.5f, x, -h, x + w * 0.5f, -h * 0.45f, x + w, 8, x, 13).Shade(s, 0.2f, true, 0.34f, 0.58f); for (int i = 1; i < 5; i++) c.Stroke(2, 2, x - w, -h * i / 6, x, 3 - h * i / 6, x + w, -h * i / 6).Within().Fill((px, py, old) => old == s.Line ? old : s.Dark); }
        }, 38);
        Prop("wild_shard_1", -48, -160, 48, 18, c =>
        {
            c.Poly(-32, 8, -40, -40, -28, -92, -14, -44, -12, 8).Shade(Glass, 0.05f, true, 0.42f, 0.62f); c.Poly(-14, 10, -8, -96, 4, -150, 16, -90, 16, 10).Shade(Ramp.Of(0x8E78D8), 0.05f, true, 0.4f, 0.6f); c.Poly(14, 9, 20, -50, 34, -78, 40, -34, 38, 8).Shade(Ramp.Of(0x7A80D8), 0.05f, true, 0.4f, 0.6f);
            c.Stroke(2, 2, 4, -140, 0, -70, 2, 4).Fill(0xE0D4FF); c.Stroke(2, 2, -28, -84, -30, -40).Fill(0xFFFFFF);
        }, 40);
        Prop("wild_stone", -44, -172, 44, 18, c =>
        {
            Ramp s = Ramp.Of(0x8C7EA2); c.Poly(-34, 6, -23, -56, -12, -110, 0, -160, 11, -104, 23, -50, 35, 6, 0, 13).Shade(s, 0.2f, true, 0.32f, 0.58f);
            for (int i = 0; i < 6; i++) c.Stroke(2, 2, -20 + i * 3, -30 - i * 18, 0, -26 - i * 18, 18 - i * 2.6f, -32 - i * 18).Within().Fill(s.Dark);
            c.Poly(16, 8, 22, -28, 30, -6, 34, 8).Shade(Ramp.Of(0x76C8B8), 0.1f, true); c.Poly(24, 8, 34, -14, 38, 8).Shade(Ramp.Of(0x76C8B8), 0.1f, true);
        }, 38);
        Prop("wild_shard", -48, -190, 48, 18, c =>
        {
            c.Poly(-24, 7, -34, -76, -14, -134, 2, -76, 9, 8).Shade(Ramp.Of(0x7A80D8), 0.05f, true, 0.4f, 0.6f); c.Poly(-6, 9, 1, -118, 20, -178, 33, -92, 28, 7).Shade(Glass, 0.05f, true, 0.42f, 0.62f);
            c.Stroke(2, 2, 20, -170, 14, -70, 10, 4).Fill(0xFFFFFF); c.Stroke(2, 2, -14, -126, -18, -64, -14, 2).Fill(0xC4D0FF); c.Poly(24, 8, 36, -34, 42, 8).Shade(Glass, 0.1f, true);
        }, 40, "lit", true, c => { foreach (var (x, y) in new[] { (-30f, -120f), (38f, -130f), (-2f, -160f), (30f, -40f) }) c.Oval(x, y, 2, 2).Fill(0xE8EEFF); });
        Prop("wild_post", -34, -108, 40, 10, c => { c.Stroke(8, 7, 0, 3, 0, -98).Shade(Wood, 0, true); foreach (int m in new[] { 0, 1 }) { c.Poly(-24 + m * 4, -94 + m * 32, 20 - m * 2, -96 + m * 32, 34 - m * 6, -83 + m * 32, 20 - m * 2, -70 + m * 32, -24 + m * 4, -72 + m * 32).Shade(Ramp.Of(m == 0 ? 0xB98A5A : 0x9A6E48), 0.2f, true); for (int i = 0; i < 3; i++) c.Stroke(2, 2, -14 + i * 11, -88 + m * 32, -12 + i * 11, -78 + m * 32).Fill(0x3A2834); } Mossy(c, 0, -2, 8, 8, 1); }, 18);
        void Arch(PixelCanvas c) { c.Poly(-56, 8, -57, -50, -46, -92, -20, -116, 20, -116, 46, -92, 57, -50, 56, 8).Shade(Ramp.Of(0x6E6A84), 0.3f, true, 0.25f, 0.6f); for (int i = 0; i < 9; i++) { double a = Math.PI * (1.02 + i * 0.12); c.Stroke(2, 2, (float)Math.Cos(a) * 40, -48 + (float)Math.Sin(a) * 50, (float)Math.Cos(a) * 58, -48 + (float)Math.Sin(a) * 72).Within().Fill(0x35304C); } Mossy(c, -46, -8, 14, 22, 3); Mossy(c, 44, -84, 16, 18, 8); }
        Prop("wild_door", -60, -122, 60, 12, c =>
        {
            Arch(c); c.Oval(0, -46, 42, 48).Shade(Ramp.Of(0xA6A4B4), 0.5f, true); foreach (float k in new[] { 0.86f }) for (int i = 0; i < 16; i++) { double a = i * Math.PI / 8; c.Oval((float)Math.Cos(a) * 42 * k, -46 + (float)Math.Sin(a) * 48 * k, 2, 2).Fill(0x5E5A78); }
            c.Blob(-13, -24, -15, -46, 0, -52, 14, -46, 13, -24, 0, -18).Fill(0x4E4A68); foreach (var (x, y) in new[] { (-15f, -66f), (-6f, -74f), (4f, -75f), (13f, -67f) }) c.Stroke(6, 5, x * 0.7f, -44, x, y).Fill(0x4E4A68); c.Stroke(6, 5, 10, -36, 23, -46).Fill(0x4E4A68);
        });
        Prop("wild_door_open", -60, -122, 60, 12, c => { Arch(c); c.Oval(0, -44, 41, 48).Fill(0x151022); c.Oval(-4, -22, 26, 24).Fill(0x3A2430); c.Oval(-4, -16, 14, 13).Fill(0x8A5030); c.Oval(-4, -12, 6, 7).Fill(0xF0B060); c.Blob(24, 8, 24, -80, 50, -98, 62, -40, 50, 10).Shade(Ramp.Of(0xA6A4B4), 0.3f, true); });
        Prop("wild_rift", -48, -142, 48, 12, c => { c.Poly(-7, 6, -22, -36, -10, -62, -20, -98, 2, -136, 13, -94, 5, -66, 23, -32, 9, 6).Fill(0x171240); c.Poly(-3, 2, -14, -36, -4, -62, -11, -96, 2, -124, 7, -94, 0, -64, 14, -32, 4, 2).Fill(0x4A3EA8); c.Poly(-1, -4, -7, -36, 0, -62, -4, -94, 2, -112, 3, -92, 2, -62, 6, -34).Fill(0xE4ECFF); foreach (var (x, y) in new[] { (-14f, -84f), (12f, -50f), (-10f, -20f), (6f, -108f) }) c.Oval(x, y, 2, 2).Fill(0xFFFFFF); }, 0, "lit", false, c => Halo(c, 0, -64, 46, 0x8C9CFF));
        Prop("wild_rift_shut", -32, -142, 32, 12, c => c.Stroke(4, 3, -1, 2, -9, -36, 2, -64, -6, -98, 3, -128).Fill(0xB8C6FF));
        Prop("wild_root", -30, -52, 30, 10, c => { c.Stroke(5, 4, 0, 4, 1, -18).Shade(Scarlet, 0); for (int i = 0; i < 7; i++) { double a = Math.PI * (1.06 + i * 0.148); float x = (float)Math.Cos(a) * 23, y = -18 + (float)Math.Sin(a) * 25; c.Stroke(8, 3, 0, -16, x * 0.6f, y + 2, x, y).Shade(Ramp.Of(0x5CA868), 0.3f); c.Stroke(1, 1, 0, -16, x * 0.8f, y + 1).Fill(0xE86A58); } c.Oval(0, -18, 5, 4).Shade(Ramp.Of(0xF0785A), 0.8f); foreach (int m in new[] { -1, 1 }) c.Stroke(3, 2, 0, 3, m * 14, 8).Shade(Scarlet, 0); }, 20, "lit", true, c => Halo(c, 0, -20, 26, 0xFF9A78));
        Prop("wild_root_gone", -30, -14, 30, 14, c => { c.Oval(0, 0, 24, 10).Shade(Ramp.Of(0x7A5E48), 0.6f, true); c.Oval(0, -1, 15, 5).Fill(0x33242C); foreach (float x in new[] { -20f, 16f, 23f }) c.Oval(x, 6, 4, 3).Shade(Ramp.Of(0x8E7054), 0.8f); });
        Prop("wild_event_0", -38, -66, 38, 10, c =>
        {
            Ramp fur = Ramp.Of(0xBE8450); foreach (float x in new[] { -15f, -8f, 9f, 15f }) c.Stroke(4, 3, x, -14, x * 1.06f, 4).Shade(x < -10 || x > 10 ? fur : fur.Darker(0.3f), 0);
            c.Blob(-22, -26, -8, -33, 12, -32, 22, -24, 18, -10, -12, -9, -23, -14).Shade(fur, 0.6f, true); c.Poly(11, -28, 17, -46, 27, -42, 22, -18).Shade(fur, 0.1f); c.Blob(13, -44, 18, -52, 28, -50, 35, -42, 25, -39).Shade(fur, 0.5f); c.Poly(14, -48, 10, -58, 19, -52).Shade(fur, 0); c.Stroke(2, 2, 20, -51, 22, -60, 28, -62).Fill(0x7A5038); c.Oval(25, -46, 1.6f, 1.6f).Fill(0x1E1626);
            foreach (var (x, y) in new[] { (-14f, -26f), (-5f, -28f), (4f, -26f), (-9f, -20f), (10f, -22f) }) c.Oval(x, y, 2, 2).Fill(0xF6E8CC); c.Oval(-22, -25, 4, 3).Fill(0xF6E8CC); c.Stroke(3, 3, 8, 2, 20, 6, 28, 0).Fill(0xCBB07A);
        }, 28);
        Prop("wild_event_1", -38, -40, 38, 14, c => { c.Blob(-31, 6, -31, -14, -12, -28, 14, -28, 31, -12, 31, 6).Shade(Ramp.Of(0x8A7252), 0.7f, true); for (int i = 0; i < 9; i++) c.Stroke(3, 1.6f, -26 + i * 6.5f, 5, -28 + i * 6.5f, -8 - i % 3 * 4).Fill(i % 2 == 0 ? 0x7CA858 : 0x5A8448); foreach (float x in new[] { -8f, 8f }) { c.Oval(x, -28, 6, 6).Fill(0xF8F4E4); c.Oval(x + 1, -28, 2.4f, 3).Fill(0x1E1626); } }, 32);
        Prop("wild_event_2", -32, -60, 32, 10, c => { c.Stroke(4, 4, -19, -36, -30, -22, -20, -2).Shade(Wood, 0); c.Poly(-20, -40, 20, -40, 16, 5, -16, 5).Shade(Straw, 0.1f, true); for (int i = 0; i < 3; i++) c.Stroke(2, 2, -19, -30 + i * 12, 19, -30 + i * 12).Within().Fill(Straw.Dark); c.Poly(0, -56, 15, -50, 11, -36, -4, -40).Shade(Cloth, 0.2f, true); c.Stroke(1, 1, 4, -50, 2, -43).Fill(0xB93A3E); }, 24);
        Prop("wild_seat", -44, -26, 44, 18, c => { c.Oval(0, 0, 37, 15).Shade(Straw.Darker(0.2f), 0.6f, true); c.Oval(0, -3, 35, 13).Shade(Straw, 0.6f, true); c.Oval(0, -3, 24, 8.6f).Fill(Straw.Dark); c.Oval(0, -3, 21, 7).Fill(Straw.Base); c.Oval(0, -3, 11, 3.6f).Fill(Straw.Dark); c.Oval(0, -3, 8, 2.4f).Fill(Straw.Lite); }, 0, "lit", true, c => Halo(c, 0, -5, 30, 0x9AE6CC));
        Prop("wild_wall", -54, -128, 54, 12, c => { Ramp s = Ramp.Of(0x867E98); c.Poly(-46, 7, -48, -94, -22, -120, 26, -118, 48, -90, 46, 7).Shade(s, 0.2f, true); c.Poly(-40, -84, 40, -86, 40, -4, -40, -4).Fill(0x5E5674); for (int i = 0; i < 6; i++) { c.Stroke(2, 2, -30 + i * 11, -78 + i % 3 * 5, -35 + i * 11, -58, -29 + i * 11, -40 - i % 2 * 7).Fill(0xDCE6E0); } for (int i = 0; i < 9; i++) c.Stroke(2, 2, -30 + i * 7, -26, -30 + i * 7, -10).Fill(i % 5 == 4 ? 0xB93A3E : 0xB4B0C4); Mossy(c, 36, -100, 18, 18, 4); }, 48);
        Prop("wild_heart", -44, -96, 44, 14, c => { c.Oval(0, 5, 22, 7).Fill(0x4A3EA8); c.Poly(0, -82, 17, -46, 0, -8, -17, -46).Shade(Glass, 0.1f, true, 0.4f, 0.6f); c.Poly(0, -82, 5, -46, 0, -8, -4, -46).Fill(0xE8EEFF); c.Stroke(2, 2, -8, -52, -4, -64).Fill(0xFFFFFF); }, 0, "lit", true, c => Halo(c, 0, -46, 42, 0x96AAFF));
        Prop("kiln", -66, -104, 66, 14, c =>
        {
            Ramp clay = Ramp.Of(0x8E6450); c.Blob(-56, 7, -60, -44, -28, -82, 28, -82, 60, -44, 56, 7).Shade(clay, 0.6f, true, 0.28f, 0.6f);
            for (int row = 0; row < 5; row++) { c.Stroke(1, 1, -58, -8 - row * 14, 58, -8 - row * 14).Within().Fill(clay.Dark); for (int i = -4; i <= 4; i++) c.Stroke(1, 1, i * 14 + row % 2 * 7, -8 - row * 14, i * 14 + row % 2 * 7, -20 - row * 14).Within().Fill(clay.Dark); }
            c.Oval(0, -76, 12, 5).Fill(0x2A2030); c.Blob(-18, 8, -19, -18, 0, -40, 19, -18, 18, 8).Fill(0x2A1A24); c.Blob(-13, 8, -13, -10, 0, -26, 13, -10, 13, 8).Fill(0xC8482C); c.Blob(-8, 8, -8, -6, 0, -18, 8, -6, 8, 8).Fill(0xFFA040); c.Blob(-4, 8, -4, 0, 0, -9, 4, 0, 4, 8).Fill(0xFFE9A0);
            c.Stroke(8, 8, 36, 5, 56, 5).Shade(OldWood, 0.3f, true); c.Stroke(8, 8, 40, -3, 54, -3).Shade(Wood, 0.3f, true);
        }, 58, "lit", true, c => { foreach (var (x, y, s) in new[] { (2f, -86f, 5f), (7f, -94f, 6f) }) c.Oval(x, y, s, s * 0.8f).Fill((px, py, old) => old >> 24 == 255 ? old : 0x80A8A2B4); });
    }

    static void Foes()
    {
        Prop("foe_boar", -62, -88, 68, 14, c =>
        {
            Ramp hide = Ramp.Of(0x7A5644), dark = hide.Darker(0.35f);
            foreach (float x in new[] { -22f, 26f }) c.Stroke(10, 7, x, -20, x + 2, 5).Shade(dark, 0, true);
            c.Blob(-50, -22, -50, -58, -10, -76, 22, -70, 44, -52, 46, -18, 10, -6, -30, -8).Shade(hide, 0.7f, true, 0.3f, 0.58f);
            foreach (float x in new[] { -34f, 14f }) { c.Stroke(12, 8, x, -20, x, 5).Shade(hide, 0, true); c.Box(x - 5, 2, 10, 4).Fill(0x2A2030); }
            c.Blob(24, -56, 44, -56, 62, -36, 64, -22, 44, -16, 26, -24).Shade(hide, 0.5f, true); c.Oval(60, -28, 6, 7).Shade(Ramp.Of(0xB07868), 0.6f, true); c.Dot(59, -29, 0xFF2A2030); c.Dot(63, -28, 0xFF2A2030);
            for (int i = 0; i < 12; i++) { float x = -46 + i * 7, y = -60 - (float)Math.Sin((i + 1) / 13.0 * Math.PI) * 16; c.Poly(x - 4, y + 10, x + 5, y + 10, x - 4 + i % 2 * 2, y - 9).Shade(i % 3 == 0 ? Ramp.Of(0x5E8A4C) : Ramp.Of(0x4A3440), 0.2f); }
            for (int i = 0; i < 5; i++) c.Stroke(3, 2, -34 + i * 13, -48, -38 + i * 13, -26).Within().Fill(hide.Dark);
            c.Poly(30, -54, 26, -72, 40, -58).Shade(hide, 0.2f, true); c.Stroke(5, 2.4f, 46, -20, 57, -30, 55, -42).Shade(Ramp.Of(0xF0E8D0), 0.1f); c.Oval(43, -42, 3, 3).Fill(0xFF9A3C); c.Oval(44, -42, 1.4f, 1.4f).Fill(0x2A1020); c.Stroke(3, 2, -50, -44, -60, -50, -56, -58).Fill(hide.Dark);
        }, 48);
        Prop("foe_wisp", -46, -112, 46, 10, c =>
        {
            Ramp fire = new Ramp(0xFF1E6E88, 0xFF35A8AC, 0xFF66DCC8, 0xFFA6F6DC, 0xFFFFFFFF);
            c.Poly(0, -8, -20, -12, -31, -34, -24, -58, -14, -70, -13, -56, -4, -72, 0, -92, 10, -104, 12, -84, 26, -64, 23, -56, 31, -38, 22, -14).Shade(fire, 0.5f, false, 0.2f, 0.72f);
            c.Blob(-14, -16, -18, -36, -5, -54, 4, -66, 10, -50, 18, -34, 12, -16).Fill(fire.Lite); c.Blob(-8, -18, -9, -34, 2, -46, 10, -34, 7, -18).Fill(fire.Shine);
            foreach (float x in new[] { -7f, 9f }) { c.Oval(x, -36, 3.6f, 6).Fill(0x123048); c.Dot(x - 1, -39, 0xFFFFFFFF); } c.Oval(1, -24, 3, 2.4f).Fill(0x123048);
            foreach (var (x, y) in new[] { (-32f, -76f), (28f, -88f), (-22f, -94f) }) c.Oval(x, y, 3, 4).Fill(fire.Base);
        }, 0, "lit", false, c => Halo(c, 0, -46, 44, 0x5CDCD8));
        Prop("foe_stone", -64, -172, 64, 14, c =>
        {
            Ramp s = Ramp.Of(0x8A8EA4), d = s.Darker(0.25f);
            foreach (int m in new[] { -1, 1 }) { c.Poly(m * 6, -48, m * 30, -48, m * 35, -20, m * 35, 7, m * 8, 7).Shade(m < 0 ? s : d, 0.2f, true); c.Stroke(2, 2, m * 8, -22, m * 34, -24).Within().Fill(s.Line); }
            c.Poly(-38, -120, 38, -120, 34, -70, 28, -42, -28, -42, -34, -70).Shade(s, 0.3f, true, 0.26f, 0.6f);
            foreach (int m in new[] { -1, 1 }) { c.Blob(m * 30, -128, m * 62, -118, m * 62, -88, m * 34, -88).Shade(m < 0 ? s : d, 0.6f, true); c.Poly(m * 40, -92, m * 60, -92, m * 62, -44, m * 38, -44).Shade(m < 0 ? s : d, 0.2f, true); c.Blob(m * 36, -46, m * 64, -46, m * 63, -26, m * 38, -26).Shade(m < 0 ? s : d, 0.5f, true); }
            c.Poly(-21, -160, 21, -160, 24, -122, -24, -122).Shade(s, 0.3f, true); c.Box(-19, -146, 38, 10).Fill(0x2A2844); foreach (float x in new[] { -9f, 9f }) c.Box(x - 4, -144, 8, 5).Fill(0x9CE0FF);
            c.Stroke(4, 3, -10, -114, 5, -92, -6, -72, 10, -48).Fill(0x5E8CF0); c.Stroke(2, 1.6f, -10, -114, 5, -92, -6, -72, 10, -48).Fill(0xD6EAFF);
            Mossy(c, -28, -118, 20, 12, 3); Mossy(c, 48, -116, 16, 12, 6); Mossy(c, 22, 0, 18, 10, 9); c.Stroke(2, 2, 14, -160, 18, -170).Fill(0x5E9A50); c.Oval(20, -170, 4, 3).Fill(0x7CB85A);
        }, 56);
        Keeper("foe_warden", false, false, false); Keeper("foe_warden_open", true, false, false); Keeper("warden_kneel", false, false, true); Keeper("warden_stone", false, true, false);
    }

    /// <summary>The one at the old pier: a head taller than anybody, looking right, water running out of both sleeves.</summary>
    static void Keeper(string name, bool open, bool stone, bool kneel) => Prop(name, -74, -234, 78, 18, c =>
    {
        Ramp robe = stone ? Ramp.Of(0x8E90A0) : Ramp.Of(0x34486E), under = robe.Darker(0.4f), sash = stone ? robe : Scarlet, skin = stone ? Ramp.Of(0xA4A6B2) : Ramp.Of(0x9CB4BE), cap = stone ? robe.Darker(0.2f) : Ramp.Of(0x2C2A44), trim = stone ? robe : Brass, link = stone ? robe : Iron;
        float drop = kneel ? 62 : 0;
        if (kneel) c.Blob(-46, 8, -48, -36, -20, -70, 26, -70, 56, -34, 58, 8).Shade(robe, 0.4f, true);
        else
        {
            c.Poly(-32, -110, 28, -110, 42, -20, 40, 6, -44, 6, -44, -20).Shade(under, 0.1f, true);
            c.Poly(-34, -116, 4, -110, 0, 8, -14, 2, -24, 9, -38, 4, -40, -30).Shade(robe, 0.1f, true, 0.26f, 0.6f); c.Poly(8, -110, 34, -116, 42, -30, 40, 5, 28, 9, 16, 2).Shade(robe, 0.1f, true, 0.2f, 0.5f);
            c.Stroke(2, 2, -22, -92, -26, -8).Within().Fill(robe.Dark); c.Stroke(2, 2, 24, -92, 28, -8).Within().Fill(robe.Dark); c.Stroke(4, 4, -39, -2, -14, -2).Within().Fill(trim.Dark); c.Stroke(4, 4, 18, -2, 40, -3).Within().Fill(trim.Dark);
        }
        float Y(float y) => y + drop;
        c.Poly(-32, Y(-162), 28, Y(-162), 32, Y(-130), 32, Y(-100), -36, Y(-98), -36, Y(-130)).Shade(robe, 0.2f, true, 0.24f, 0.62f);
        c.Poly(-12, Y(-164), 14, Y(-164), 4, Y(-134)).Shade(skin, 0.2f); c.Stroke(5, 5, -14, Y(-164), 4, Y(-134), 14, Y(-102)).Shade(trim, 0); c.Stroke(5, 5, 16, Y(-164), 4, Y(-134)).Shade(trim, 0);
        c.Poly(-36, Y(-106), 32, Y(-108), 34, Y(-90), -38, Y(-88)).Shade(sash, 0.1f, true); c.Poly(12, Y(-92), 25, Y(-92), 30, Y(-42), 22, Y(-48), 14, Y(-40)).Shade(sash, 0.1f, true); c.Oval(18, Y(-98), 6, 7).Shade(trim, 0.7f, true);
        foreach (int m in new[] { -1, 1 })
        {
            c.Poly(m * 20, Y(-164), m * 40, Y(-158), m * 58, Y(-122), m * 66, Y(-86), m * 34, Y(-80), m * 30, Y(-120)).Shade(m < 0 ? robe : robe.Darker(0.15f), 0.2f, true); c.Poly(m * 66, Y(-90), m * 67, Y(-80), m * 33, Y(-74), m * 33, Y(-84)).Shade(trim, 0);
            c.Blob(m * 18, Y(-170), m * 44, Y(-166), m * 50, Y(-148), m * 24, Y(-146)).Shade(trim.Darker(0.15f), 0.6f, true);
            c.Oval(m * 50, Y(-72), 8, 8).Shade(skin, 0.7f, true);
            for (int i = 0; i < (kneel ? 2 : 6); i++) c.Oval(m * (50 + i % 2 * 2), Y(-62) + i * 10, i % 2 == 0 ? 3 : 4.6f, 5.4f).Shade(link, 0.6f);
            if (!stone) foreach (float x in new[] { 40f, 60f }) for (int i = 0; i < (kneel ? 3 : 7); i++) c.Stroke(2, 2, m * x, Y(-72) + i * 11, m * x, Y(-66) + i * 11).Fill(i % 2 == 0 ? 0x9CCCE4 : 0x5E94C0);
        }
        if (open) { c.Blob(-14, Y(-116), -20, Y(-138), 0, Y(-160), 20, Y(-138), 14, Y(-116)).Fill(0x5A1420); c.Blob(-10, Y(-118), -14, Y(-136), 0, Y(-152), 14, Y(-136), 10, Y(-118)).Fill(0xF0582C); c.Blob(-5, Y(-120), -8, Y(-132), 0, Y(-144), 8, Y(-132), 5, Y(-120)).Fill(0xFFD070); c.Oval(0, Y(-126), 3, 5).Fill(0xFFFFE8); }
        // head, a guard's cap, hair stuck to the cheek
        c.Poly(-16, Y(-200), 17, Y(-200), 19, Y(-180), 12, Y(-164), 0, Y(-161), -13, Y(-168)).Shade(skin, 0.3f, true); c.Poly(-20, Y(-202), -10, Y(-200), -13, Y(-168), -16, Y(-150), -24, Y(-154), -24, Y(-186)).Shade(cap, 0.1f, true); c.Stroke(4, 2, 16, Y(-198), 18, Y(-176), 15, Y(-158)).Shade(cap, 0);
        c.Poly(-25, Y(-200), -21, Y(-222), 8, Y(-228), 24, Y(-216), 26, Y(-200), 34, Y(-196), -28, Y(-194)).Shade(cap, 0.4f, true); c.Stroke(4, 4, -26, Y(-199), 27, Y(-200)).Shade(trim, 0); c.Oval(4, Y(-212), 4, 5).Shade(sash, 0.7f);
        if (kneel) { c.Stroke(2, 2, 0, Y(-184), 5, Y(-183)).Fill(0x2A2840); c.Stroke(2, 2, 10, Y(-183), 15, Y(-184)).Fill(0x2A2840); }
        else foreach (float x in new[] { 1f, 11f }) { c.Oval(x, Y(-185), 3.6f, 3).Fill(0x1A1430); if (!stone) c.Oval(x + 1, Y(-185), 1.8f, 1.8f).Fill(open ? 0xFFE070 : 0xFF6A48); }
        c.Stroke(2, 2, 2, Y(-171), 11, Y(-172)).Fill(skin.Line);
        if (stone) { Mossy(c, -20, -150, 22, 16, 4); Mossy(c, 20, -30, 20, 24, 8); Mossy(c, -4, -214, 18, 10, 2); }
    }, 52, "lit", true, open ? c => Halo(c, 0, -136, 44, 0xFF7038) : null);

    static void Pier()
    {
        Prop("wild_mooring", -58, -214, 58, 18, c => { c.Poly(-32, 7, -29, -186, 29, -186, 33, 7, 0, 15).Shade(OldWood, 0.05f, true, 0.26f, 0.6f); Grain(c, OldWood, 24, -24, 24, -176, -8, 5); c.Oval(0, -187, 29, 11).Shade(Ramp.Of(0xA8876A), 0.4f, true); c.Oval(0, -187, 16, 6).Fill(OldWood.Base); c.Oval(0, -187, 10, 3.6f).Fill(0xA8876A); Binding(c, -34, 34, -76, 5); c.Oval(37, -96, 9, 11).Shade(Iron, 0.7f, true); c.Oval(37, -96, 4, 6).Fill(0x2A2840); Mossy(c, 0, -6, 36, 34, 7); for (int i = 0; i < 5; i++) c.Oval(-24 + i * 12, -4 - i % 2 * 8, 3.4f, 3).Shade(Ramp.Of(0xD8D4C8), 0.8f); }, 50);
        foreach (bool lit in new[] { true, false })
            Prop(lit ? "pier_lamp" : "pier_lamp_out", -36, -182, 74, 12, c =>
            {
                c.Oval(0, 2, 15, 7).Shade(Rock, 0.6f, true); c.Stroke(9, 7, 0, 0, 0, -150, 6, -166, 25, -168).Shade(OldWood, 0, true); Binding(c, -5, 5, -80, 2); c.Stroke(2, 2, 25, -168, 25, -150).Fill(0x2A2434);
                Ramp p = lit ? new Ramp(0xFF6E1428, 0xFFC02C34, 0xFFF05A3C, 0xFFFF9A58, 0xFFFFE8A0) : Ramp.Of(0x6A5A68);
                c.Blob(10, -150, 40, -150, 52, -126, 40, -100, 10, -100, -2, -126).Shade(p, 0.3f, true, 0.2f, 0.7f); if (lit) { c.Oval(25, -122, 10, 14).Fill(p.Lite); c.Oval(25, -120, 5, 9).Fill(p.Shine); } else { c.Stroke(2, 2, 14, -144, 26, -122, 18, -106).Fill(0x241C30); c.Poly(30, -136, 42, -128, 33, -118).Fill(0x241C30); }
                c.Box(14, -154, 22, 6).Shade(Iron, 0); c.Box(14, -102, 22, 6).Shade(Iron, 0); c.Stroke(3, 2, 25, -96, 25, -82).Fill(p.Dark);
            }, 22, "lit", true, lit ? c => Halo(c, 25, -124, 44, 0xFF6440) : null);
        Prop("wild_stele", -42, -132, 42, 12, c => { Ramp s = Ramp.Of(0x868CA0); c.Box(-36, -10, 72, 16).Shade(s.Darker(0.15f), 0.2f, true); c.Poly(-29, -8, -30, -104, -18, -122, 18, -122, 30, -104, 29, -8).Shade(s, 0.1f, true); for (int i = 0; i < 4; i++) for (int k = 0; k < 7; k++) c.Stroke(2, 2, -19 + i * 12, -104 + k * 12, -14 + i * 12, -102 + k * 12 + k % 2 * 3).Fill(k == 3 && i == 1 ? 0xB93A3E : 0x464A66); Mossy(c, -20, -8, 20, 14, 5); Mossy(c, 22, -112, 14, 12, 2); }, 38);
        foreach (bool lit in new[] { false, true })
            Prop(lit ? "pier_seal_lit" : "pier_seal", -56, -84, 56, 16, c =>
            {
                Ramp s = lit ? Ramp.Of(0x8CC4C4) : Ramp.Of(0x747A92); int hand = lit ? 0xF0FFF8 : 0x3E4260; c.Blob(-36, 8, -40, -34, -14, -60, 18, -60, 40, -32, 36, 8).Shade(s, 0.6f, true);
                c.Oval(0, -20, 9, 9).Fill(hand); for (int i = 0; i < 4; i++) c.Stroke(5, 4, -6 + i * 4, -24, -10 + i * 6.4f, -40 + (i == 0 || i == 3 ? 5 : 0)).Fill(hand); c.Stroke(5, 4, 7, -18, 17, -26).Fill(hand); if (!lit) Mossy(c, -20, -4, 22, 14, 3);
            }, 38, "lit", true, lit ? c => Halo(c, 0, -26, 50, 0x78ECDC) : null);
    }

    // ---- effects: few, flat, hard-edged ----

    static void Soft(string name, int w, int h, uint rgb, float most, int bands, string kind = "unlit")
    {
        var c = new PixelCanvas(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f), q = Math.Max(0, 1 - (float)Math.Sqrt(dx * dx + dy * dy));
                float step = (float)Math.Floor(q * bands + 0.5f) / bands; // flat rings: it is shown at many sizes
                if (step > 0) c.Put(x, y, (uint)(Math.Min(1, step) * Math.Min(1, step) * most * 255) << 24 | rgb);
            }
        Save(name, c, w / 2f, h / 2f, kind);
    }

    static void Effects()
    {
        Soft("glow", 168, 168, 0xFFFFFF, 1, 9);
        var shadow = new PixelCanvas(34, 14); shadow.Oval(17, 7, 16, 6.4f).Fill(0x5C0A0A20u); shadow.Oval(17, 7, 12, 4.6f).Fill((x, y, old) => 0x8C0A0A20u); Save("shadow", shadow, 17, 7, "unlit");
        var dot = new PixelCanvas(10, 10); dot.Oval(5, 5, 4.6f, 4.6f).Fill(0xFFFFFFFF); Save("dot", dot, 5, 5, "unlit");
        for (int v = 0; v < 4; v++)
        {
            var b = new PixelCanvas(40, 24, 1, 20, 12); var r = new Random(v * 13 + 5); Ramp red = Ramp.Of(0xA8222E);
            b.Oval(0, 0, 11 + r.Next(3), 5); for (int i = 0; i < 5; i++) b.Oval(r.Next(-11, 12), r.Next(-4, 5), 3 + r.Next(4), 2 + r.Next(2)); b.Shade(red, 0.5f, false, 0.2f, 0.6f);
            for (int i = 0; i < 9; i++) b.Oval(r.Next(-18, 19), r.Next(-9, 10), 1 + r.Next(2) * 0.6f, 0.9f).Fill(i % 2 == 0 ? red.Base : red.Dark);
            Save("blood_" + v, b, 20, 12);
        }
        var fish = new PixelCanvas(19, 11, 1, 10, 5.5f); fish.Oval(1, 0, 6.6f, 3.2f).Shade(Ramp.Of(0x24406E), 0.7f); fish.Poly(-4, 0, -9.6f, -4, -8, 0, -9.6f, 4).Fill(0x1A2C54); fish.Put(14, 4, 0xFFE8F4FF); fish.Put(10, 3, 0xFF6E9AD0); fish.Put(9, 3, 0xFF6E9AD0); Save("ink_fish", fish, 10.5f, 5.5f, "unlit");
        var feather = new PixelCanvas(19, 8, 1, 9.5f, 4); feather.Blob(-9, 0, -4, -3.6f, 6, -3.4f, 9, 0, 5, 3, -4, 3).Shade(Ramp.Of(0xDCE8F2), 0.8f, false, 0.4f, 0.75f); feather.Stroke(1, 1, -9, 0, 7, 0).Fill(0x9AB0CC); Save("feather", feather, 9.5f, 4, "unlit");
        var ring = new PixelCanvas(39, 27, 1, 19.5f, 13.5f); ring.Oval(0, 0, 18, 12).Fill(0xFF35588E); ring.Oval(0, 0, 16.4f, 10.4f).Fill(0xFF8AB4E0); ring.Oval(0, 0, 15, 9).Erase(); Save("ring", ring, 19.5f, 13.5f, "unlit");
        var ripple = new PixelCanvas(43, 6); for (int x = 2; x < 41; x++) { int y = 3 + (x > 8 && x < 20 || x > 30 && x < 36 ? -1 : 0); if (x % 17 != 0) ripple.Put(x, y, x < 6 || x > 36 ? 0x90A8D4E0 : 0xE0CDEBEC); if (x > 9 && x < 30) ripple.Put(x, y + 1, 0x60203A5E); } Save("ripple", ripple, 21.5f, 3);
        var sword = new PixelCanvas(38, 13, 0.5f, 12, 6.5f); FigurePainter.Sword(sword); sword.Outline(0xFF9CF0E0, 0); Save("flying_sword", sword, 19, 6.5f, "unlit");
        Prop("sword", -40, -12, 72, 12, c => FigurePainter.Sword(c)); Prop("dao", -40, -14, 72, 14, c => FigurePainter.Dao(c));
        var mist = new PixelCanvas(512, 128); // meets itself at the sides
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 512; x++)
            {
                float u = x / 512f, a = Hills(x / 74f, y / 17f, 21), b = Hills((x - 512) / 74f, y / 17f, 21), q = (a + (b - a) * u) * (float)Math.Sin(Math.PI * (y + 0.5f) / 128);
                float s = (float)Math.Floor((q - 0.24f) * 11 + (Bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16) / 11;
                if (s > 0) mist.Put(x, y, (uint)Math.Min(150, s * 420) << 24 | 0xC2D2E2);
            }
        Save("mist", mist, 256, 64);
    }
}
