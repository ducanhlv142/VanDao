using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>An ox, a cart, what lies on it, and where some of that ends up.</summary>
static partial class ArtGen
{
    static void HaulArt() { OxAndCart(); HaulCamp(); HaulItems(); }

    static readonly Ramp Ox = Ramp.Of(0xB07A4C), OxHorn = Ramp.Of(0xE0D2AE), CrateWood = Ramp.Of(0xBE8E54), Sail = Ramp.Of(0xC9B892), SailDark = Ramp.Of(0x8E7C70);

    static void OxAndCart()
    {
        // Side on, facing right. Two pictures of the legs make the walk.
        for (int step = 0; step < 2; step++)
        {
            int s = step;
            Prop(s == 0 ? "haul_ox" : "haul_ox_1", -64, -92, 70, 12, c =>
            {
                Ramp far = Ox.Darker(0.3f), hoof = Ramp.Of(0x3A2A30);
                void Leg(float x, float swing, Ramp r) { c.Stroke(10, 7, x, -26, x + swing * 0.4f, -12, x + swing, 3).Shade(r, 0.1f); c.Box(x + swing - 5, 1, 10, 6).Shade(hoof, 0); }
                float a = s == 0 ? 6 : -5;
                Leg(-32, -a, far); Leg(26, a, far);
                c.Stroke(4, 3, -52, -56, -60, -40, -57, -18).Shade(far, 0.1f); c.Oval(-57, -14, 4, 6).Shade(hoof, 0.3f);
                c.Blob(-54, -28, -56, -58, -36, -68, 6, -66, 22, -76, 36, -66, 42, -34, 20, -18, -34, -18).Shade(Ox, 0.6f, true, 0.3f, 0.6f);
                c.Blob(-30, -22, 0, -28, 24, -21, 4, -15).Within().Fill(Ox.Lite);
                Leg(-40, a, Ox); Leg(18, -a, Ox);
                c.Blob(28, -62, 48, -70, 62, -52, 67, -36, 57, -28, 42, -40).Shade(Ox, 0.6f, true); c.Oval(62, -35, 7, 7).Shade(Ramp.Of(0xE0B8A0), 0.5f); c.Dot(64, -36, 0xFF3A2430);
                c.Oval(52, -53, 3, 3).Fill(0x2A1820); c.Dot(52, -54, 0xFFFFFFFF);
                c.Stroke(7, 2, 46, -68, 52, -82, 62, -86).Shade(OxHorn, 0.6f); c.Blob(42, -62, 28, -64, 33, -54).Shade(Ox.Darker(0.15f), 0.3f);
                c.Stroke(8, 8, 25, -78, 30, -58, 26, -38).Shade(Wood, 0.4f, true); c.Stroke(5, 5, 20, -42, -64, -38).Shade(Wood, 0.2f, true); // yoke and shaft
                c.Oval(33, -34, 5, 6).Shade(Brass, 1.0f); c.Dot(33, -30, 0xFF4A2A20);
            }, 50);
        }
        Prop("haul_ox_down", -40, -88, 40, 14, c =>
        {
            Ramp hoof = Ramp.Of(0x3A2A30);
            foreach (var (x, l) in new[] { (-14f, 4f), (14f, -3f) }) { c.Stroke(11, 9, x, -26, x, l).Shade(Ox.Darker(0.1f), 0.1f); c.Box(x - 6, l - 1, 12, 7).Shade(hoof, 0); }
            c.Blob(-28, -24, -29, -56, -12, -72, 12, -72, 29, -56, 28, -24, 0, -12).Shade(Ox, 0.6f, true);
            c.Stroke(9, 9, -32, -62, 0, -68, 32, -62).Shade(Wood, 0.4f, true);
            foreach (int m in new[] { -1, 1 }) { c.Stroke(8, 2.5f, m * 10, -56, m * 26, -62, m * 28, -80).Shade(OxHorn, 0.6f); c.Blob(m * 13, -48, m * 28, -50, m * 25, -41).Shade(Ox.Darker(0.15f), 0.3f); }
            c.Blob(-15, -52, 0, -60, 15, -52, 11, -26, 0, -18, -11, -26).Shade(Ramp.Of(0xC08A58), 0.7f, true);
            c.Oval(0, -24, 10, 7).Shade(Ramp.Of(0xE0B8A0), 0.5f); foreach (int m in new[] { -1, 1 }) { c.Dot(m * 4, -25, 0xFF3A2430); c.Oval(m * 9, -42, 2.6f, 3).Fill(0x2A1820); }
            c.Oval(0, -9, 6, 6).Shade(Brass, 1.0f);
        }, 32);
        Prop("haul_ox_up", -40, -88, 40, 14, c =>
        {
            Ramp hoof = Ramp.Of(0x3A2A30);
            foreach (int m in new[] { -1, 1 }) c.Stroke(8, 2.5f, m * 9, -68, m * 25, -72, m * 27, -86).Shade(OxHorn, 0.6f);
            c.Oval(0, -68, 13, 11).Shade(Ox.Darker(0.1f), 0.5f); c.Stroke(9, 9, -32, -62, 0, -68, 32, -62).Shade(Wood, 0.4f, true);
            foreach (var (x, l) in new[] { (-15f, -3f), (15f, 4f) }) { c.Stroke(12, 9, x, -26, x, l).Shade(Ox.Darker(0.1f), 0.1f); c.Box(x - 6, l - 1, 12, 7).Shade(hoof, 0); }
            c.Blob(-29, -22, -30, -50, -14, -64, 14, -64, 30, -50, 29, -22, 0, -14).Shade(Ox, 0.7f, true);
            c.Stroke(4, 3, 0, -52, 5, -34, 1, -14).Shade(Ox.Darker(0.35f), 0.1f); c.Oval(1, -10, 4, 7).Shade(hoof, 0.3f);
        }, 32);

        void Wheel(PixelCanvas c, float x, float y, float r, float turn)
        {
            Hoop(c, OldWood, 7, x, y, r, r);
            for (int i = 0; i < 4; i++) { double a = turn + i * Math.PI / 4; float dx = (float)Math.Cos(a) * (r - 3), dy = (float)Math.Sin(a) * (r - 3); c.Stroke(3.4f, 3.4f, x - dx, y - dy, x + dx, y + dy).Shade(Wood, 0.2f); }
            c.Oval(x, y, 6, 6).Shade(Iron, 0.8f);
        }
        for (int step = 0; step < 2; step++)
        {
            float turn = step * (float)Math.PI / 8;
            Prop(step == 0 ? "haul_cart" : "haul_cart_1", -72, -62, 74, 14, c =>
            {
                c.Stroke(5, 5, 40, -32, 74, -38).Shade(Wood, 0.2f, true);
                c.Box(-60, -46, 112, 10).Shade(OldWood.Darker(0.2f), 0.2f, true); // the far board
                foreach (float x in new[] { -60f, 48f }) c.Stroke(6, 6, x, -56, x, -24).Shade(Wood, 0.2f, true);
                c.Box(-64, -38, 120, 15).Shade(Wood, 0.3f, true); c.Stroke(2, 2, -62, -31, 54, -31).Within().Fill(Wood.Dark);
                for (int i = 0; i < 4; i++) c.Dot(-52 + i * 33, -27, 0xFF4A3A38);
                Wheel(c, -6, -14, 22, turn);
            }, 52);
        }
        Prop("haul_cart_end", -48, -62, 48, 14, c =>
        {
            c.Box(-32, -50, 64, 14).Shade(OldWood.Darker(0.2f), 0.2f, true);
            c.Stroke(6, 6, -40, -14, 40, -14).Shade(Iron, 0.2f);
            c.Box(-34, -38, 68, 18).Shade(Wood, 0.3f, true); c.Stroke(2, 2, -32, -29, 32, -29).Within().Fill(Wood.Dark);
            foreach (int m in new[] { -1, 1 }) { c.Stroke(6, 6, m * 32, -58, m * 32, -20).Shade(Wood, 0.2f, true); c.Blob(m * 38 - 6, -36, m * 38 + 6, -36, m * 38 + 7, -14, m * 38 + 6, 8, m * 38 - 6, 8, m * 38 - 7, -14).Shade(OldWood, 0.4f, true); c.Oval(m * 41, -14, 4, 5).Shade(Iron, 0.7f); }
        }, 42);
        Crate("haul_crate", false);
        Crate("haul_odd", true);
    }

    /// <summary>A box with a stroke of chalk on it. On one of them it stands on its head.</summary>
    static void Crate(string name, bool odd) => Prop(name, -20, -34, 20, 6, c =>
    {
        c.Poly(-16, -24, -12, -31, 18, -31, 16, -24).Shade(Ramp.Of(0xD2A468), 0.3f, true); c.Box(-16, -24, 32, 26).Shade(odd ? CrateWood.Darker(0.25f) : CrateWood, 0.3f, true);
        foreach (float x in new[] { -13f, 13f }) c.Stroke(4, 4, x, -23, x, 1).Shade(Wood, 0.2f); c.Stroke(2, 2, -14, -11, 14, -11).Within().Fill(CrateWood.Dark);
        if (odd) c.Stroke(2.2f, 2.2f, -6, -5, 0, -18, 5, -7).Within().Fill(0xFFF8E8); else c.Stroke(2.2f, 2.2f, -5, -17, 0, -6, 6, -19).Within().Fill(0xFFF8E8);
    }, 15);

    static void HaulCamp()
    {
        void Pot(PixelCanvas c, float x, float y, bool warm)
        {
            foreach (int m in new[] { -1, 1 }) c.Stroke(3, 3, x + m * 15, y + 8, x, y - 34).Shade(Wood, 0.2f);
            for (int i = 0; i < 5; i++) c.Oval(x - 14 + i * 7, y + 7 + (i % 2) * 3, 5, 4).Shade(Rock, 0.5f);
            if (warm) { c.Blob(x - 7, y + 5, x - 5, y - 4, x, y - 10, x + 6, y - 3, x + 7, y + 5).Shade(Ember, 0.6f, false, 0.3f, 0.6f, true); }
            else c.Oval(x, y + 4, 9, 3).Fill(0x4A444E);
            c.Blob(x - 9, y - 18, x + 9, y - 18, x + 8, y - 9, x, y - 6, x - 8, y - 9).Shade(Iron, 0.5f);
        }
        Prop("haul_camp", -104, -112, 104, 24, c =>
        {
            // A sail over a pole, patched with whatever cloth there was.
            c.Stroke(6, 6, -70, 6, -50, -98).Shade(Wood, 0.2f, true); c.Stroke(6, 6, 26, 4, 8, -96).Shade(Wood, 0.2f, true);
            c.Poly(-56, -88, 14, -86, 38, -4, -34, 2).Fill(0x3A2C3C);
            c.Poly(-54, -94, 12, -92, -16, 8, -92, 8).Shade(Sail, 0.35f, true, 0.3f, 0.62f);
            c.Stroke(2, 2, -40, -90, -66, 6).Within().Fill(Sail.Dark); c.Stroke(2, 2, -12, -90, -38, 6).Within().Fill(Sail.Dark);
            c.Poly(-62, -44, -42, -46, -46, -24, -66, -22).Within().Shade(Ramp.Of(0x7A8EA0), 0.2f); c.Poly(-20, -72, -4, -72, -9, -52, -25, -52).Within().Shade(Ramp.Of(0xA86A58), 0.2f);
            c.Stroke(5, 5, -58, -96, 16, -94).Shade(Wood, 0.4f, true);
            // Small shirts on a line.
            c.Stroke(2, 2, 16, -84, 50, -74, 92, -82).Fill(Rope.Base); c.Stroke(5, 5, 94, 2, 94, -88).Shade(Wood, 0.2f, true);
            foreach (var (x, y, rgb) in new[] { (38f, -76f, 0x8AA6A0), (62f, -75f, 0xC08C70) }) { c.Poly(x - 8, y, x + 8, y, x + 13, y + 9, x + 8, y + 12, x + 8, y + 24, x - 8, y + 24, x - 8, y + 12, x - 13, y + 9).Shade(Ramp.Of(rgb), 0.3f); }
            Pot(c, 58, 8, true);
            c.Box(8, -12, 24, 18).Shade(CrateWood, 0.3f, true); c.Stroke(2, 2, 15, -8, 19, -1, 25, -9).Within().Fill(0xFFF8E8);
        }, 78, "lit", true, c => Halo(c, 58, 4, 17, 0xFFA850));
        Prop("haul_camp_left", -104, -112, 104, 24, c =>
        {
            c.Stroke(6, 6, -70, 6, -50, -98).Shade(OldWood, 0.2f, true); c.Stroke(6, 6, 26, 6, 40, -40).Shade(OldWood, 0.2f, true);
            c.Blob(-92, 8, -84, -8, -52, -20, -22, -10, -8, 8, -46, 14).Shade(SailDark, 0.35f, true); c.Stroke(2, 2, -70, -8, -44, 8).Within().Fill(SailDark.Dark);
            c.Stroke(5, 5, 94, 2, 94, -88).Shade(OldWood, 0.2f, true); c.Stroke(2, 2, 94, -82, 90, -40, 78, 6).Fill(Rope.Dark);
            Pot(c, 58, 8, false);
        }, 78);
    }

    static void HaulItems()
    {
        void Load(string id, Action<PixelCanvas> inside) => Item("cargo_" + id, c =>
        {
            inside(c);
            c.Box(-38, -8, 76, 46).Shade(CrateWood, 0.4f, true); c.Stroke(3, 3, -36, 15, 36, 15).Within().Fill(CrateWood.Dark);
            foreach (float x in new[] { -31f, 31f }) c.Stroke(9, 9, x, -7, x, 37).Shade(Wood, 0.3f);
            c.Stroke(4.6f, 4.6f, -11, 5, 0, 27, 13, 1).Within().Fill(0xFFF8E8);
        });
        Load("salt", c => c.Blob(-32, -4, -20, -26, -4, -38, 14, -30, 32, -4).Shade(Ramp.Of(0xE4ECF4), 0.8f, true));
        Load("medicine", c => { foreach (var (x, h, rgb) in new[] { (-22f, 34f, 0x6E9A62), (20f, 30f, 0xA06A8A), (0f, 44f, 0x5FA858) }) { c.Stroke(4, 3, x * 0.7f, 0, x, -h).Shade(Ramp.Of(0x8A6448), 0.2f); c.Blob(x - 12, -h + 14, x - 9, -h - 4, x, -h - 10, x + 10, -h - 3, x + 12, -h + 14).Shade(Ramp.Of(rgb), 0.6f); } });
        Load("rice", c => { c.Blob(-32, 0, -30, -26, -12, -32, 0, -24, 12, -34, 30, -26, 32, 0).Shade(Ramp.Of(0xE2D09C), 0.6f, true); c.Stroke(4, 4, -20, -30, -14, -40).Shade(Rope, 0.4f); c.Stroke(4, 4, 18, -32, 23, -42).Shade(Rope, 0.4f); });
        Item("belt_strap", c => { Hoop(c, Ramp.Of(0x8A5A44), 13, 0, 0, 40, 26); c.Stroke(13, 12, -34, -14, 0, 8, 32, 44).Shade(Ramp.Of(0xA87450), 0.5f); foreach (float x in new[] { -18f, 4f, 20f }) c.Dot(x, x * 0.9f + 12, 0xFFF0DCA8); Hoop(c, Brass, 6, 30, 38, 10, 10); });
        Item("charm_chalk", c => { c.Stroke(3, 3, -14, -24, 0, -48, 14, -24).Fill(0xC04438); c.Set(0, 4, 24); c.Blob(-13, -30, 11, -32, 14, 0, 12, 32, -12, 34, -14, 0).Shade(Ramp.Of(0xF0EADC), 0.6f, true); c.Stroke(7, 7, -14, -14, 14, -14).Within().Fill(0xC04438); c.Reset(); });
    }

    /// <summary>The cart on the road as HaulView puts it together. The offsets are the same as there.</summary>
    static void CartScene(string seed, float share, string file, string what)
    {
        Everything();
        World w = Loaded(seed).World; PlainDef def = w.Plain; PlainMap m = w.PlainLand;
        w.Place = Place.Plain; w.HaulRun = 0; w.Cart = CartPhase.Rolling; w.Aboard = 4; w.CartAlong = w.RouteLength * share;
        const int W = 800, H = 450;
        Vec2 cart = w.CartPos, to = w.CartHeading, mid = what == "camp" ? w.CampAt : cart + new Vec2(0, 0.6f), ox = w.OxAt(out Vec2 oxTo);
        PixelCanvas s = Paper(W, H);
        int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y, bool flip = false) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(flip ? p.C.W - p.X : p.X), Y(y) - (int)Math.Round(p.Y), flip); }
        var things = new List<(float y, Action draw)>();
        void Stand(Look k, Vec2 p, Facing f, float stride, bool crate = false) => things.Add((p.Y, () =>
        {
            PixelCanvas c = Person(k, new Pose { Facing = f, Time = 2.3f, Moving = stride > 0, Stride = stride, Tending = crate, HasBlade = k.Weapon != null, BladeAngle = Puppet.RestAngle(f) });
            Lay(s, made["shadow"].C, X(p.X) - 17, Y(p.Y) - 7); Lay(s, c, X(p.X) - (int)c.OriginX, Y(p.Y) - (int)c.OriginY);
            if (crate) Put("haul_crate", p.X + (f == Facing.Left ? -0.30f : 0.30f), p.Y + 0.62f);
        }));
        foreach (PlainTile t in PlainGround.Of(m, def)) Put(t.Picture, t.At.X, t.At.Y);
        for (int i = 0; i < m.Props.Count; i++) { int k = i; Vec2 p = m.Ground.Solid[k].Position; if (m.Props[k] == "plain_pond") Put("plain_pond", p.X, p.Y); else things.Add((p.Y, () => Put(m.Props[k], p.X, p.Y, k % 2 == 1 && PlainGround.Turns(m.Props[k])))); }

        bool Upright(Vec2 h) => Math.Abs(h.Y) > Math.Abs(h.X) * 1.2f; bool end = Upright(to), left = to.X < 0;
        things.Add((ox.Y, () => Put(Upright(oxTo) ? oxTo.Y > 0 ? "haul_ox_up" : "haul_ox_down" : "haul_ox_1", ox.X, ox.Y, !Upright(oxTo) && oxTo.X < 0)));
        things.Add((cart.Y, () =>
        {
            Put(end ? "haul_cart_end" : "haul_cart", cart.X, cart.Y, !end && left);
            foreach (var (x, y) in end ? new[] { (-0.20f, 0.45f), (0.21f, 0.45f), (0.01f, 0.78f) } : new[] { (-0.50f, 0.43f), (-0.07f, 0.43f), (0.36f, 0.43f), (-0.28f, 0.76f) }) Put("haul_crate", cart.X + (left && !end ? -x : x), cart.Y + y);
        }));
        Facing ahead = end ? to.Y > 0 ? Facing.Back : Facing.Front : left ? Facing.Left : Facing.Right;
        w.CartAlong += 2.05f; Stand(Wardrobe.Of("carter").Look, w.CartPos, ahead, 1.1f); w.CartAlong -= 2.05f;
        if (what == "camp") things.Add((mid.Y + 0.45f, () => { Put("haul_camp", mid.X, mid.Y + 0.45f); Put("haul_odd", mid.X - 1.42f, mid.Y + 0.33f); }));
        else Stand(Wardrobe.Self(false, true), cart + new Vec2(-0.4f, -1.3f), ahead, 0.4f);
        if (what == "raid") { Stand(Wardrobe.Bandit, cart + new Vec2(1.6f, -2.2f), Facing.Left, 0); Stand(Wardrobe.Runner(0), cart + new Vec2(-3, 0.8f), Facing.Left, 0.7f, true); Stand(Wardrobe.Runner(1), cart + new Vec2(3.4f, 1.2f), Facing.Right, 0.2f, true); Stand(Wardrobe.Runner(2), cart + new Vec2(-3.6f, -1.4f), Facing.Right, 0.9f); }
        things.Sort((a, b) => b.y.CompareTo(a.y));
        foreach (var t in things) t.draw();
        Png(file, s.Px, W, H, 2);
    }

    /// <summary>All of it at once, to be looked at by whoever draws it.</summary>
    static void HaulSheet(string file)
    {
        HaulArt();
        PixelCanvas s = Paper(6 * 156, 3 * 156, 0xFF6A7A5A); int i = 0;
        foreach (var kv in made) { Lay(s, kv.Value.C, 6 + i % 6 * 156, 6 + i / 6 * 156); i++; }
        Png(file, s.Px, s.W, s.H);
    }
}
