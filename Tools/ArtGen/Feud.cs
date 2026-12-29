using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>Five flags in the cloth of whoever planted them, and the camps they were sewn in.</summary>
static partial class ArtGen
{
    static void FeudArt() { Flags(); FeudCamps(); FeudItems(); }

    // Wood, fire, earth, metal, water.
    static readonly int[] ElementInk = { 0x58B062, 0xE8583C, 0xDCA444, 0xE4E8F4, 0x4A86D8 };
    static readonly string[] FlagHouses = { "blade", "cup", "player" };

    /// <summary>One sign for each of the five, told apart by shape as much as by colour.</summary>
    static void Sign(PixelCanvas c, int e, float x, float y, float k, int ink)
    {
        switch (e)
        {
            case 0: c.Stroke(3 * k, 3 * k, x, y + 9 * k, x, y - 8 * k).Within().Fill(ink); c.Stroke(3 * k, 2 * k, x, y + 1 * k, x - 7 * k, y - 6 * k).Within().Fill(ink); c.Stroke(3 * k, 2 * k, x, y - 1 * k, x + 7 * k, y - 8 * k).Within().Fill(ink); break;
            case 1: c.Blob(x - 7 * k, y + 5 * k, x - 6 * k, y - 3 * k, x - 1 * k, y - 11 * k, x + 2 * k, y - 4 * k, x + 6 * k, y - 5 * k, x + 7 * k, y + 5 * k, x, y + 9 * k).Within().Fill(ink); break;
            case 2: c.Poly(x - 8 * k, y + 7 * k, x - 5 * k, y - 7 * k, x + 5 * k, y - 7 * k, x + 8 * k, y + 7 * k).Within().Fill(ink); break;
            case 3: c.Oval(x, y, 8 * k, 8 * k).Within().Fill(ink); c.Oval(x, y, 4.4f * k, 4.4f * k).Within().Fill(0x4A4458); break;
            default: for (int i = 0; i < 3; i++) c.Stroke(2.6f * k, 2.6f * k, x - 8 * k, y - 6 * k + i * 6 * k, x - 3 * k, y - 9 * k + i * 6 * k, x + 2 * k, y - 6 * k + i * 6 * k, x + 8 * k, y - 9 * k + i * 6 * k).Within().Fill(ink); break;
        }
    }

    static void Flags()
    {
        Ramp[] trim = { Ramp.Of(0x3E3A56), Ramp.Of(0xF0E2C0), Ramp.Of(0xC8B894) }, pole = { Iron, Ramp.Of(0xC9A85C), OldWood };
        for (int h = 0; h < 3; h++)
            for (int e = 0; e < 5; e++)
                foreach (string pose in new[] { "", "_1", "_low", "_torn" })
                {
                    int house = h, element = e; string how = pose; Ramp cloth = Ramp.Of(house == 2 ? 0xE2D6BC : ElementInk[e]); int ink = house == 2 ? ElementInk[e] : e == 3 ? 0x5A6684 : 0xFFF6E0;
                    Prop("flag_" + FlagHouses[h] + "_" + e + how, -20, -100, 40, 8, c =>
                    {
                        c.Oval(0, 1, 9, 4).Shade(Ramp.Of(0x7A6450), 0.4f, true);
                        c.Stroke(5, 4, 0, 1, 0, -88).Shade(pole[house], 0.3f, true, 0.3f, 0.6f);
                        if (house == 0) c.Poly(-4, -87, 0, -98, 4, -87).Shade(Iron, 0.9f, false, 0.34f, 0.6f, true); else if (house == 1) c.Oval(0, -92, 5, 6).Shade(Ramp.Of(0xE8B44E), 0.9f); else c.Oval(0, -90, 4, 3).Shade(OldWood, 0.4f);
                        if (how == "_low")
                        {
                            // Hangs like a wet sleeve, all the wind gone out of it.
                            c.Blob(1, -84, 12, -80, 13, -60, 10, -38, 6, -34, 2, -42).Shade(cloth.Darker(0.12f), 0.5f, true); c.Stroke(2, 2, 6, -78, 8, -40).Within().Fill(cloth.Dark); c.Stroke(4, 3, 2, -84, 12, -80).Shade(trim[house], 0.3f);
                            Sign(c, element, 8, -58, 0.5f, ink);
                            return;
                        }
                        float w = how == "_1" ? 3 : 0;
                        c.Stroke(4, 4, 0, -84, 34, -84 + w).Shade(pole[house], 0.2f);
                        if (house == 0) c.Poly(2, -82, 36, -82 + w, 38, -64 - w, 27, -56 + w, 37, -46, 20, -44 + w, 2, -42).Shade(cloth, 0.35f, true);      // swallow tail
                        else if (house == 1) c.Blob(2, -82, 36, -82 + w, 37, -60 - w, 32, -44 + w, 18, -36 + w, 2, -42).Shade(cloth, 0.4f, true);                // round, like the side of a jar
                        else c.Poly(2, -82, 34, -82 + w, 36, -62 - w, 34, -44 + w, 2, -42).Shade(cloth, 0.35f, true);
                        c.Stroke(3.4f, 3.4f, 2, -80, 35, -80 + w).Within().Shade(trim[house], 0.2f); c.Stroke(2.6f, 2.6f, 3, -44, 20, -45 + w, 34, -46 + w).Within().Shade(trim[house], 0.2f);
                        c.Stroke(2, 2, 13, -80, 11, -44).Within().Fill(cloth.Dark); if (how == "_1") c.Stroke(2, 2, 27, -80, 29, -50).Within().Fill(cloth.Dark);
                        Sign(c, element, 19, -62 + w * 0.5f, 1, ink);
                        if (how != "_torn") return;
                        c.Poly(38, -72, 14, -58, 39, -62).Erase(); c.Poly(30, -40, 20, -56, 24, -40).Erase(); c.Stroke(1.6f, 1.6f, 14, -58, 8, -54).Within().Fill(cloth.Dark);
                    }, 9);
                }
        Prop("flag_stake", -22, -40, 34, 8, c =>
        {
            c.Oval(0, 1, 9, 4).Shade(Ramp.Of(0x7A6450), 0.4f, true); c.Stroke(5, 4, 0, 1, 1, -22).Shade(OldWood, 0.3f, true); c.Stroke(2, 1, 0, -20, -4, -30).Fill(OldWood.Lite); c.Stroke(2, 1, 2, -20, 5, -28).Fill(OldWood.Base);
            c.Stroke(4, 4, 8, 2, 30, -5).Shade(OldWood, 0.3f, true); c.Blob(12, 3, 18, -6, 30, -3, 26, 5).Shade(Ramp.Of(0xB8AC9C), 0.4f, true);
        }, 12);
    }

    static void FeudCamps()
    {
        Prop("feud_camp_blade", -92, -150, 92, 22, c =>
        {
            Ramp hide = Ramp.Of(0x5E6488), dark = Ramp.Of(0x3E3A56), red = Ramp.Of(0xC04A5A);
            // Square, tight, everything at right angles.
            c.Poly(-70, -64, 0, -118, 70, -64, 62, -52, -62, -52).Shade(hide, 0.45f, true, 0.3f, 0.62f); c.Poly(-62, -54, 62, -54, 66, 6, -66, 6).Shade(hide.Darker(0.12f), 0.3f, true);
            c.Poly(-18, -54, 18, -54, 22, 7, -22, 7).Fill(0x2A2236); c.Poly(-18, -54, -6, -54, -16, 7, -24, 7).Shade(hide, 0.2f, true); c.Stroke(4, 4, -68, -60, 0, -112, 68, -60).Shade(dark, 0.3f, true); c.Stroke(3, 3, -64, -50, 64, -50).Within().Shade(red, 0.2f);
            foreach (int m in new[] { -1, 1 }) { c.Stroke(2, 2, m * 66, -58, m * 86, 8).Fill(Rope.Base); c.Stroke(5, 4, m * 86, 2, m * 85, 12).Shade(Wood, 0.2f, true); }
            c.Stroke(5, 4, 0, -110, 0, -146).Shade(Iron, 0.4f, true); c.Poly(2, -145, 32, -140, 22, -132, 32, -124, 2, -122).Shade(red, 0.4f, true); c.Stroke(3, 2, 12, -140, 12, -127).Within().Fill(0xFFF0D8); c.Poly(8, -130, 12, -125, 16, -130).Within().Fill(0xFFF0D8);
            // A rack of blades, all the same way up.
            c.Stroke(5, 5, -58, 14, -58, -20).Shade(Wood, 0.2f, true); c.Stroke(5, 5, -30, 14, -30, -20).Shade(Wood, 0.2f, true); c.Stroke(4, 4, -62, -14, -26, -14).Shade(Wood, 0.4f, true); foreach (float x in new[] { -52f, -44f, -36f }) { c.Stroke(4, 2, x, -2, x, -34).Shade(Ramp.Of(0xCAD4E8), 0.8f); c.Stroke(4, 4, x, -2, x, 10).Shade(dark, 0.3f); c.Stroke(2.4f, 2.4f, x - 4, -1, x + 4, -1).Fill(Brass.Base); }
        }, 80);
        Prop("feud_camp_cup", -92, -140, 92, 22, c =>
        {
            Ramp hide = Ramp.Of(0xD8B688), warm = Ramp.Of(0xE8D6AC), teal = Ramp.Of(0x3E8A80);
            // Round, patched, with something always on the fire.
            c.Blob(-72, 4, -76, -34, -52, -62, 10, -70, 40, -58, 52, -30, 48, 4).Shade(hide, 0.4f, true); c.Blob(-82, -34, -46, -84, -12, -106, 24, -84, 58, -38, 20, -46, -14, -40, -48, -46).Shade(warm, 0.5f, true, 0.3f, 0.62f);
            foreach (float x in new[] { -46f, -12f, 24f }) c.Stroke(2, 2, -12, -100, x, -46).Within().Fill(warm.Dark); c.Stroke(4, 4, -80, -36, -48, -46, -14, -40, 20, -46, 56, -38).Within().Shade(teal, 0.3f);
            c.Blob(-28, 5, -26, -28, -12, -38, 4, -28, 6, 5).Fill(0x4A2E34); c.Blob(-28, 5, -27, -24, -16, -36, -20, 6).Shade(teal, 0.2f, true);
            c.Stroke(4, 4, -12, -100, -12, -126).Shade(Ramp.Of(0xC9A85C), 0.3f, true); c.Blob(-10, -126, 14, -124, 16, -112, 6, -104, -10, -106).Shade(teal, 0.4f, true); c.Oval(3, -115, 5, 5).Within().Fill(0xF8ECC8);
            // The furnace is as tall as a child and stands on three feet.
            foreach (float x in new[] { 52f, 66f, 80f }) c.Stroke(5, 4, x, -6, x + (x - 66) * 0.2f, 14).Shade(Brass.Darker(0.2f), 0.3f, true); c.Blob(44, -8, 42, -28, 54, -42, 78, -42, 90, -28, 88, -8, 66, 2).Shade(Brass, 0.7f, true, 0.3f, 0.64f, true); c.Oval(66, -43, 15, 5).Shade(Brass.Darker(0.15f), 0.4f, true); c.Oval(66, -48, 4, 4).Shade(Brass, 0.8f);
            c.Oval(66, -18, 10, 8).Fill(0x5A2430); c.Blob(59, -13, 61, -20, 66, -25, 71, -19, 73, -13).Fill(0xFFB04A);
            foreach (var (x, r) in new[] { (-60f, 9f), (-44f, 7f) }) { c.Blob(x - r, 12, x - r - 1, 0, x - r * 0.5f, -7, x + r * 0.5f, -7, x + r + 1, 0, x + r, 12).Shade(Ramp.Of(0x9A6048), 0.6f, true); c.Oval(x, -7, r * 0.6f, 2.4f).Shade(teal, 0.3f); }
        }, 78, "lit", true, c => Halo(c, 66, -17, 15, 0xFFA850));
        Prop("feud_cart", -74, -92, 74, 18, c =>
        {
            void Wheel(float x) { Hoop(c, OldWood, 6, x, -6, 18, 18); for (int i = 0; i < 4; i++) { double a = i * Math.PI / 4 + 0.3; float dx = (float)Math.Cos(a) * 15, dy = (float)Math.Sin(a) * 15; c.Stroke(3, 3, x - dx, -6 - dy, x + dx, -6 + dy).Shade(Wood, 0.2f); } c.Oval(x, -6, 5, 5).Shade(Iron, 0.7f); }
            c.Stroke(5, 5, 44, -24, 72, -10).Shade(Wood, 0.2f, true); c.Box(-50, -34, 98, 14).Shade(Wood, 0.35f, true);
            foreach (float x in new[] { -46f, 42f }) c.Stroke(5, 5, x, -30, x, -84).Shade(OldWood, 0.2f, true); c.Stroke(4, 4, -52, -82, 48, -82).Shade(OldWood, 0.4f, true);
            // Cloth of both houses over the same rail.
            int i2 = 0; foreach (var (x, rgb) in new[] { (-38f, 0xE8583C), (-20f, 0x58B062), (-2f, 0xE4E8F4), (16f, 0x4A86D8), (32f, 0xDCA444) }) { float l = -46 + i2++ % 2 * 8; c.Poly(x - 7, -83, x + 8, -83, x + 9, l, x - 6, l + 4).Shade(Ramp.Of(rgb), 0.4f, true); c.Stroke(1.6f, 1.6f, x + 2, -80, x + 2, l).Within().Fill(Ramp.Of(rgb).Dark); }
            foreach (var (x, rgb) in new[] { (-36f, 0xE2D6BC), (-14f, 0x8A5A72), (10f, 0x6A86A8) }) { c.Oval(x, -36, 11, 6).Shade(Ramp.Of(rgb), 0.6f, true); c.Oval(x + 8, -36, 3, 4).Fill(Ramp.Of(rgb).Dark); }
            Wheel(-26); Wheel(28);
        }, 56);
    }

    static void FeudItems()
    {
        Ramp steel = Ramp.Of(0xD4DEEE);
        Item("weapon_oathblade", c => { c.Set(0, 0, -45); c.Poly(-6, -9, 34, -8, 48, 0, 34, 8, -6, 9).Shade(steel, 0.8f, false, 0.38f, 0.64f, true); c.Stroke(2, 2, -4, 0, 22, 0).Within().Fill(steel.Dark); foreach (float x in new[] { 2f, 9f, 16f }) c.Stroke(1.6f, 1.6f, x, -5, x + 3, -2).Within().Fill(0xC04A5A); c.Box(-12, -15, 7, 30).Shade(Ramp.Of(0x5E6488), 0.5f); c.Stroke(12, 11, -44, 0, -12, 0).Shade(Ramp.Of(0xB89A7A), 0.4f); for (int i = 0; i < 4; i++) c.Stroke(2, 2, -40 + i * 8, -6, -37 + i * 8, 6).Within().Fill(0x6A4A3E); c.Oval(-47, 0, 6, 7).Shade(Brass, 0.7f); });
        Item("belt_cinder", c => { Hoop(c, Ramp.Of(0x6A4436), 14, 0, -4, 41, 24); for (int i = 0; i < 9; i++) { double a = i * 0.36 + 0.3; c.Oval((float)Math.Cos(a) * 41, -4 + (float)Math.Sin(a) * 24, 4, 4).Within().Fill(i % 3 == 0 ? 0xF08A3C : 0x2E2430); } c.Box(-14, 8, 28, 24).Shade(Ramp.Of(0x9A8A7A), 0.4f); c.Oval(0, 20, 8, 7).Fill(0x3A2630); c.Oval(0, 21, 4, 4).Fill(0xFFB04A); });
        Item("charm_fiveflag", c => { c.Stroke(4, 4, -26, 46, -26, -44).Shade(Ramp.Of(0xC9A85C), 0.4f); for (int i = 0; i < 5; i++) { float y = -40 + i * 13, wave = i % 2 * 3; c.Poly(-24, y, 30 + wave, y + 1, 32 - wave, y + 13, -24, y + 13).Shade(Ramp.Of(ElementInk[i]), 0.3f); } c.Stroke(2, 2, -20, 24, 28, 24).Fill(0xFFF6E0); c.Oval(-26, -46, 5, 5).Shade(Brass, 0.8f); });
        Item("ring_stake", c => { Hoop(c, Ramp.Of(0xA8784A), 13, 0, 6, 31, 30); c.Stroke(2, 2, -22, -12, -8, -20, 8, -20).Fill(0x6A4630); c.Stroke(2, 2, 14, 30, 24, 20).Fill(0xD8B07A); c.Poly(-10, -22, 10, -22, 4, -46, -5, -42).Shade(Ramp.Of(0xC8A070), 0.4f); c.Stroke(4, 4, -9, -24, 9, -24).Shade(Ramp.Of(0xE8583C), 0.3f); });
    }

    /// <summary>One array on the ground it stands on, with whoever is in it: "fight", "blade", "cup" or "maker".</summary>
    static void FeudScene(string seed, string what, string file)
    {
        Everything();
        World w = Loaded(seed).World; w.Place = Place.Plain; w.RehearseFeud(); PlainMap m = w.PlainLand;
        const int W = 800, H = 450; bool fight = what == "fight"; int eye = w.RehearseArray(Side.Blade); Vec2[] flags = w.FlagSpots(Place.Plain, eye); Vec2 hub = w.VeinOf(Place.Plain).Eyes[eye];
        Vec2 mid = fight ? hub + new Vec2(0, 0.5f) : w.FeudCamp(what == "blade" ? "swordelder" : what == "cup" ? "pillelder" : "flagmaker") + new Vec2(0, 0.4f);
        PixelCanvas s = Paper(W, H); int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y, bool flip = false) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(flip ? p.C.W - p.X : p.X), Y(y) - (int)Math.Round(p.Y), flip); }
        var things = new List<(float y, Action draw)>();
        void Stand(Look k, Vec2 p, Facing f, float angle = 99) => things.Add((p.Y, () => { PixelCanvas c = Person(k, new Pose { Facing = f, Time = 2.3f, HasBlade = k.Weapon != null, BladeAngle = angle > 90 ? Puppet.RestAngle(f) : angle }); Lay(s, made["shadow"].C, X(p.X) - 17, Y(p.Y) - 7); Lay(s, c, X(p.X) - (int)c.OriginX, Y(p.Y) - (int)c.OriginY); }));
        foreach (PlainTile t in PlainGround.Of(m, w.Plain)) Put(t.Picture, t.At.X, t.At.Y);
        for (int i = 0; i < m.Props.Count; i++) { int k = i; Vec2 p = m.Ground.Solid[k].Position; if (m.Props[k] == "plain_pond") Put("plain_pond", p.X, p.Y); else things.Add((p.Y, () => Put(m.Props[k], p.X, p.Y, k % 2 == 1))); }
        void Ring(Vec2 at, float r, uint ink) { int n = (int)(r * 42 * 6.3f); for (int i = 0; i < n; i++) if (i % 9 < 6) for (int t = 0; t < 2; t++) { double a = i * Math.PI * 2 / n; int x = X(at.X) + (int)Math.Round(Math.Cos(a) * (r * 42 - t)), y = Y(at.Y) + (int)Math.Round(Math.Sin(a) * (r * 42 - t)); if (x >= 0 && y >= 0 && x < W && y < H) s.Put(x, y, ink); } }
        if (fight)
        {
            Put("vein_ring_plain", hub.X, hub.Y); Vec2 me = hub + new Vec2(-0.3f, -0.7f);
            foreach (int k in new[] { -1, 0, 1 }) Ring(me + new Vec2(k * 1.87f, 0.2f * k), 1.1f, 0xFFFFA050);
            for (int k = 0; k < 5; k++) { int e = k; things.Add((flags[e].Y, () => Put(e == 4 ? "flag_stake" : "flag_blade_" + e + (e == 3 ? "_low" : e == 0 ? "_torn" : e == 1 ? "_1" : ""), flags[e].X, flags[e].Y))); }
            Stand(Wardrobe.Self(false, true), me, Facing.Right, 0.3f); Stand(Wardrobe.Disciple(true, 0), flags[4] + new Vec2(-0.7f, 0.1f), Facing.Right); Stand(Wardrobe.Disciple(true, 1), hub + new Vec2(5.2f, 1.2f), Facing.Left);
        }
        else
        {
            string trade = what == "blade" ? "swordelder" : what == "cup" ? "pillelder" : "flagmaker"; Vec2 camp = w.FeudCamp(trade); things.Add((camp.Y + 0.3f, () => Put(what == "maker" ? "feud_cart" : "feud_camp_" + what, camp.X, camp.Y + 0.3f)));
            Stand(Wardrobe.Of(trade).Look, camp + new Vec2(0.2f, -0.9f), Facing.Front); Stand(Wardrobe.Self(true, true), camp + new Vec2(-1.2f, -1.3f), Facing.Right);
            if (what != "maker") { Stand(Wardrobe.Disciple(what == "blade", 0), camp + new Vec2(2.6f, -0.2f), Facing.Front); Stand(Wardrobe.Disciple(what == "blade", 1), camp + new Vec2(3.5f, 0.1f), Facing.Left); }
        }
        things.Sort((a, b) => b.y.CompareTo(a.y)); foreach (var t in things) t.draw();
        Png(file, s.Px, W, H, 2);
    }

    static void FeudSheet(string file)
    {
        FeudArt();
        PixelCanvas s = Paper(12 * 70, 12 * 112, 0xFF6A7A5A); int i = 0;
        foreach (var kv in made) if (kv.Key.StartsWith("flag_")) { Lay(s, kv.Value.C, 4 + i % 12 * 70, 2 + i / 12 * 112); i++; }
        i = 0; foreach (var kv in made) if (!kv.Key.StartsWith("flag_")) { Lay(s, kv.Value.C, 4 + i % 4 * 200, 700 + i / 4 * 190); i++; }
        Png(file, s.Px, s.W, s.H);
    }
}
