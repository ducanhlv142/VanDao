using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>What only a soul can see, and the four things that are given for having looked.</summary>
static partial class ArtGen
{
    static void SoulArt() { SoulThings(); SoulItems(); }

    static void SoulThings()
    {
        Ramp mist = Ramp.Of(0x6A5A9A), pale = Ramp.Of(0xB8E8F0), crow = Ramp.Of(0x3A3252);
        for (int k = 0; k < 2; k++)
        {
            float w = k * 4 - 2;
            Prop("soul_wraith" + (k == 0 ? "" : "_1"), -34, -84, 34, 16, c =>
            {
                // A coat with nobody in it: the sleeves reach first.
                c.Blob(-13, -62, 0, -76, 13, -62, 19, -34, 15 + w, -8, 8 - w, -14, 2 + w, 2, -5 - w, -12, -12 + w, -4, -19, -34).Shade(mist, 0.6f, true, 0.3f, 0.62f);
                c.Stroke(9, 5, 13, -52, 24, -46 + w, 30, -30 - w).Shade(mist.Darker(0.1f), 0.4f, true); c.Stroke(9, 5, -13, -52, -23, -42 - w, -29, -24 + w).Shade(mist.Darker(0.15f), 0.4f, true);
                c.Blob(-8, -60, 0, -70, 8, -60, 6, -50, 0, -46, -6, -50).Fill(0x1E1838); c.Oval(-3.4f, -59, 2, 2.6f).Fill(0xD8F4FF); c.Oval(3.6f, -59, 2, 2.6f).Fill(0xD8F4FF);
                c.Stroke(2, 2, -8, -36, 6, -38).Within().Fill(mist.Lite); c.Stroke(2, 2, -6, -24, 9, -26).Within().Fill(mist.Dark);
            }, 0, "unlit", true, c => Halo(c, 0, -40, 30, 0x8A7AD0));
            Prop("soul_crow" + (k == 0 ? "" : "_1"), -38, -34, 38, 20, c =>
            {
                float up = k == 0 ? -24 : 10;
                c.Poly(-4, -6, -20, up * 0.6f - 4, -35, up, -27, up * 0.5f + 5, -12, 5).Shade(crow, 0.5f, true); c.Poly(4, -6, 20, up * 0.6f - 4, 35, up, 27, up * 0.5f + 5, 12, 5).Shade(crow.Darker(0.1f), 0.5f, true);
                c.Blob(-14, 0, -8, -8, 6, -9, 14, -4, 9, 5, -6, 7, -20, 9).Shade(crow, 0.6f, true); c.Oval(13, -8, 6, 5.4f).Shade(crow, 0.6f, true); c.Poly(17, -9, 27, -6, 17, -4).Fill(0xC8A060); c.Oval(14, -9, 1.6f, 1.6f).Fill(0xFF6A5A);
            }, 0, "unlit");
            Prop("soul_note" + (k == 0 ? "" : "_1"), -26, -30, 26, 24, c =>
            {
                float r = k == 0 ? 9 : 14;
                c.Stroke(2.4f, 2.4f, Arc(0, -4, r, r, 200, 340)).Fill(0xBFF4F0); c.Stroke(2.4f, 2.4f, Arc(0, -4, r + 6, r + 6, 215, 325)).Fill(0x86D8E0); c.Stroke(2.4f, 2.4f, Arc(0, -4, r, r, 20, 160)).Fill(0xBFF4F0);
                c.Oval(0, -4, 4, 4).Fill(0xFFFFFF);
            }, 0, "unlit", false, c => Halo(c, 0, -4, 20, 0x7FE4EC));
        }
        Prop("soul_shard", -24, -30, 24, 22, c => { c.Poly(-2, -18, 8, -5, 3, 12, -7, 5, -9, -8).Shade(pale, 0.9f, false, 0.3f, 0.6f, true); c.Poly(-2, -18, 1, -4, -7, 5, -9, -8).Within().Fill(0xF6FFFF); }, 0, "unlit", true, c => Halo(c, 0, -3, 22, 0x9CF0FF));
        // The one on the lid is drawn up to the places it has not decided on.
        Prop("soul_crate_child", -26, -66, 26, 12, c =>
        {
            Ramp cloth = Ramp.Of(0xC8D8E8), hair = Ramp.Of(0x7A86A8);
            c.Stroke(6, 5, -6, -14, -7, 4).Shade(pale, 0.4f, true); c.Stroke(6, 5, 6, -14, 9, 2).Shade(pale, 0.4f, true); c.Blob(-13, -10, -10, -34, 0, -38, 10, -34, 13, -10).Shade(cloth, 0.5f, true); c.Stroke(5, 4, -10, -30, -16, -14).Shade(cloth.Darker(0.1f), 0.4f, true); c.Stroke(5, 4, 10, -30, 16, -14).Shade(cloth.Darker(0.1f), 0.4f, true);
            c.Oval(0, -46, 12, 11.4f).Shade(Ramp.Of(0xE4F0F4), 0.5f, true); c.Blob(-13, -44, -12, -58, 0, -62, 12, -57, 13, -44, 7, -52, -5, -53).Shade(hair, 0.5f, true); c.Oval(-4.4f, -45, 1.8f, 2.4f).Fill(0x4A5A8A); // one eye so far
        }, 0, "unlit", true, c => Halo(c, 0, -32, 26, 0xA8DCF0));
        Prop("soul_incense", -12, -76, 14, 8, c =>
        {
            c.Oval(0, 2, 8, 4).Shade(Ramp.Of(0xB89A7A), 0.4f, true); c.Stroke(2.4f, 2, 0, 0, 1, -26).Fill(0xB0503A); c.Oval(1, -27, 2, 2).Fill(0xFFC860);
            c.Stroke(2, 2, 1, -32, 5, -40, 0, -48, 5, -57, 2, -68).Fill(0xB8D8DCE8u);
        });
    }

    static void SoulItems()
    {
        Ramp steel = Ramp.Of(0xE4ECF6), thread = Ramp.Of(0xD8484A), cloth = Ramp.Of(0xDCE4F4);
        Item("charm_doublethread", c => { c.Oval(0, -6, 30, 28).Shade(Ramp.Of(0xE8D8BC), 0.5f); foreach (float d in new[] { -5f, 5f }) { c.Stroke(5, 5, -30, -14 + d, -10, 6 + d, 8, -16 + d, 30, 0 + d).Within().Shade(thread, 0.5f); } c.Stroke(4, 4, -6, 20, -14, 34, -6, 46).Shade(thread, 0.4f); c.Stroke(4, 4, 6, 20, 12, 32, 6, 44).Shade(thread, 0.4f); c.Oval(0, 20, 7, 6).Shade(thread, 0.7f); });
        Item("ring_calledname", c => { Hoop(c, Ramp.Of(0x86B060), 11, 0, 8, 30, 29); for (int i = 0; i < 9; i++) { double a = i * Math.PI / 4.5; float x = (float)Math.Cos(a) * 30, y = 8 + (float)Math.Sin(a) * 29; c.Stroke(3, 3, x - 4, y - 5, x + 4, y + 5).Within().Fill(0x5E8444); } c.Blob(-9, -24, -4, -36, 4, -36, 9, -24, 0, -18).Shade(Ramp.Of(0xF4E8F0), 0.6f); c.Oval(0, -28, 3.4f, 3.4f).Fill(0xF0C050); foreach (int m in new[] { -1, 1 }) c.Stroke(3, 3, Arc(m * 20, -32, 9, 9, m < 0 ? 130 : -50, m < 0 ? 230 : 50)).Fill(0xF0C860); });
        Item("weapon_soulneedle", c => { c.Set(0, 0, 45); c.Poly(-30, -4, 30, -3, 58, 0, 30, 3, -30, 4).Shade(steel, 1.2f, false, 0.4f, 0.6f, true); c.Oval(-38, 0, 15, 8).Shade(steel, 0.9f); c.Oval(-38, 0, 9, 3.4f).Fill(0x2A2440); c.Stroke(4, 4, -38, 0, -30, 18, -8, 16, 4, 26, 22, 18).Shade(thread, 0.5f); });
        Item("head_ninesouls", c => { c.Blob(-42, -2, -34, -24, 0, -34, 34, -24, 42, -2, 30, 8, 0, -4, -30, 8).Shade(cloth, 0.6f); int[] ink = { 0x7FC8E8, 0xF0C860, 0xE88A8A, 0x9AD890, 0xC8A0E8, 0xF0A868, 0x80E0D0, 0xF4F0E0, 0x90A8F0 }; for (int i = 0; i < 9; i++) { float x = -32 + i * 8; c.Stroke(2.6f, 2.6f, x, -12 - (32 - Math.Abs(x)) * 0.4f, x + 1, 2 + i % 3 * 4).Fill(ink[i]); c.Stroke(2.6f, 2.6f, x + 1, 2 + i % 3 * 4, x + (i % 2 == 0 ? 4 : -3), 26 + i % 3 * 6).Fill(ink[i]); } });
    }

    static void SoulSheet(string file)
    {
        SoulArt();
        PixelCanvas s = Paper(8 * 46, 130, 0xFF31344E); int i = 0;
        foreach (var kv in made) { Lay(s, kv.Value.C, 4 + i % 8 * 46, 4 + i / 8 * 62); i++; }
        Png(file, s.Px, s.W, s.H, 3);
    }

    /// <summary>A soul out over the plain at the edge of the road, with something drifting towards the body. Shows no landmark and nobody who is lost.</summary>
    static void SoulScene(string seed, string file)
    {
        Everything();
        World w = Loaded(seed).World; w.Place = Place.Plain; PlainMap m = w.PlainLand;
        const int W = 640, H = 360;
        Vec2 body = new Vec2(0, 0); float best = 99;
        for (float x = 12; x < w.Plain.Width - 12; x += 0.7f) for (float y = 8; y < w.Plain.Height - 8; y += 0.7f)
        {
            var at = new Vec2(x, y); bool free = !m.Ground.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 1.2f) && !w.Plain.Landmarks.Exists(l => Vec2.Distance(m.Ground.Points[l.Id], at) < 13) && Vec2.Distance(w.CampAt, at) > 13;
            if (free && Math.Abs(m.FromRoad(at) - 2) < best) { best = Math.Abs(m.FromRoad(at) - 2); body = at; }
        }
        Vec2 mid = body + new Vec2(1.6f, 0.9f);
        PixelCanvas s = Paper(W, H); int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y, bool flip = false) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(flip ? p.C.W - p.X : p.X), Y(y) - (int)Math.Round(p.Y), flip); }
        foreach (PlainTile t in PlainGround.Of(m, w.Plain)) Put(t.Picture, t.At.X, t.At.Y);
        var things = new List<(float y, Action draw)>();
        for (int i = 0; i < m.Props.Count; i++) { int k = i; Vec2 p = m.Ground.Solid[k].Position; if (m.Props[k] == "plain_pond") Put("plain_pond", p.X, p.Y); else things.Add((p.Y, () => Put(m.Props[k], p.X, p.Y, k % 2 == 1))); }
        things.Add((body.Y, () => { PixelCanvas c = Person(Wardrobe.Self(true, true), new Pose { Facing = Facing.Front, Time = 1, Tending = true }); Lay(s, made["shadow"].C, X(body.X) - 17, Y(body.Y) - 7); Lay(s, c, X(body.X) - (int)c.OriginX, Y(body.Y) - (int)c.OriginY); Put("soul_incense", body.X + 0.7f, body.Y - 0.1f); }));
        things.Sort((a, b) => b.y.CompareTo(a.y)); foreach (var t in things) t.draw();
        for (int i = 0; i < s.Px.Length; i++) { uint p = s.Px[i]; s.Px[i] = Ink.Mix(p, 0xFF2A3A72, 0.38f); } // the way it looks from outside
        Vec2 soul = body + new Vec2(3.4f, 1.5f);
        for (int i = 0; i <= 160; i++) { float k = i / 160f; int x = X(body.X + (soul.X - body.X) * k), y = Y(body.Y + 0.9f + (soul.Y + 0.1f - body.Y) * k + (float)Math.Sin(k * 9) * 0.14f); if (x > 0 && y > 0 && x < W - 1 && y < H - 1) { s.Put(x, y, 0xFFBFF6FF); s.Put(x, y + 1, 0xFF6FC4E0); } }
        PixelCanvas ghost = Person(Wardrobe.Self(true, true), new Pose { Facing = Facing.Right, Moving = true, Stride = 1.2f, Time = 2 });
        for (int i = 0; i < ghost.Px.Length; i++) if (ghost.Px[i] >> 24 != 0) ghost.Px[i] = 0xC8000000u | Ink.Mix(ghost.Px[i], 0xFFB4F0FF, 0.6f) & 0xFFFFFF;
        Lay(s, ghost, X(soul.X) - (int)ghost.OriginX, Y(soul.Y) - (int)ghost.OriginY - 8);
        Put("soul_wraith", body.X - 3.3f, body.Y + 1.3f); Put("soul_wraith_1", body.X - 5.2f, body.Y - 1.2f); Put("soul_crow", soul.X + 3.2f, soul.Y + 1.9f, true);
        Png(file, s.Px, W, H, 2);
    }
}
