using System;
using VanDao;

/// <summary>The three that own their land, side on and facing right, and what they leave behind them.</summary>
static partial class ArtGen
{
    static void GreatArt()
    {
        string[] pose = { "", "_1", "_wind", "_hit", "_down" };
        for (int i = 0; i < pose.Length; i++) { Tiger("foe_tiger" + pose[i], i); Serpent("foe_serpent" + pose[i], i); LampFox("foe_fox" + pose[i], i, true); }
        for (int i = 0; i < 4; i++) LampFox("foe_fox_image" + pose[i], i, false); // the same animal, and nothing under its feet
        Traces(); GreatItems();
    }

    /// <summary>A soft line through all the points.</summary>
    static float[] Bend(params float[] p)
    {
        int n = p.Length / 2; var o = new float[((n - 1) * 5 + 1) * 2];
        for (int i = 0, k = 0; i < n - 1; i++)
            for (int j = 0; j < (i == n - 2 ? 6 : 5); j++, k += 2)
                for (int a = 0; a < 2; a++)
                {
                    float t = j / 5f, p1 = p[i * 2 + a], p2 = p[i * 2 + 2 + a], p0 = i > 0 ? p[i * 2 - 2 + a] : p1 * 2 - p2, p3 = i < n - 2 ? p[i * 2 + 4 + a] : p2 * 2 - p1;
                    o[k + a] = 0.5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t * t * t);
                }
        return o;
    }

    static readonly Ramp Pelt = Ramp.Of(0xE09A48), PeltPale = Ramp.Of(0xF2E2C0), Stripe = Ramp.Of(0x3A2A3E), Old = Ramp.Of(0xE4E2E4);

    static void Tiger(string name, int pose) => Prop(name, -168, pose == 2 ? -178 : -150, 160, 20, c =>
    {
        // Lying: everything a hand lower. Reaching: the whole body drawn out. Drawn back: the front raised.
        bool down = pose == 4, wind = pose == 2, hit = pose == 3;
        float low = down ? 46 : wind ? 6 : 0, fore = wind ? -26 : hit ? 6 : 0, far = hit ? 18 : wind ? -14 : 0, s = pose == 1 ? -1 : 1;
        Ramp dark = Pelt.Darker(0.28f);
        void Paw(float x, float y, Ramp r) { c.Blob(x - 13, y - 9, x + 6, y - 12, x + 18, y - 3, x + 15, y + 6, x - 13, y + 6).Shade(r, 0.4f, true); foreach (float k in new[] { 4f, 10f }) c.Stroke(2, 2, x + k, y - 2, x + k + 2, y + 5).Within().Fill(r.Line); }
        void Leg(float x, float y, float kneeX, float footX, float footY, float w, Ramp r) { c.Stroke(w, w * 0.62f, x, y, kneeX, (y + footY) / 2 + 4, footX, footY - 4).Shade(r, 0.3f, true); foreach (float t in new[] { 0.3f, 0.55f }) { float px = x + (kneeX - x) * t * 1.4f, py = y + (footY - y) * t; c.Stroke(4, 2, px - w * 0.5f, py, px + w * 0.3f, py + 5).Within().Fill(Stripe.Base); } Paw(footX, footY, r); }
        // The tail speaks for the rest of it.
        float[] tail = down ? new float[] { -96, -28, -130, -10, -150, 2, -120, 8 } : wind ? new float[] { -92, -72, -126, -100, -128, -140, -104, -158 } : hit ? new float[] { -86, -78, -122, -84, -150, -70, -162, -84 } : new float[] { -92, -80, -124, -64, -138, -36 - 8 * s, -160, -44 - 14 * s };
        tail = Bend(tail); c.Stroke(13, 10, tail).Shade(Pelt, 0.4f, true); for (int i = 6; i < tail.Length; i += 6) c.Stroke(5, 5, tail[i] - 6, tail[i + 1] - 7, tail[i] + 4, tail[i + 1] + 7).Within().Fill(Stripe.Base);
        c.Oval(tail[tail.Length - 2], tail[tail.Length - 1], 8, 7).Shade(Stripe, 0.4f, true);
        if (!down)
        {
            Leg(-62, -48 + low, -76, -58 - 16 * s + (hit ? -30 : 0), 4, 27, dark);
            if (wind) Leg(42 + far, -66 + fore, 76, 92, -60, 24, dark); else Leg(44 + far, -48 + fore, 48 + far, 44 + 18 * s + far * 1.6f, 4, 24, dark);
        }
        // Heavy shoulders, a back that has begun to sag.
        c.Blob(-104, -44 + low, -106, -80 + low, -76, -100 + low, -24, -90 + low + fore * 0.3f, 22 + far * 0.5f, -108 + low + fore, 62 + far, -96 + low + fore, 68 + far, -52 + low + fore, 34 + far * 0.5f, -28 + low + fore * 0.7f, -30, -26 + low, -78, -26 + low).Shade(Pelt, 0.6f, true, 0.3f, 0.6f);
        c.Blob(-70, -28 + low, -20, -40 + low, 40 + far, -40 + low + fore * 0.8f, 30 + far, -26 + low + fore * 0.7f, -30, -24 + low).Within().Fill(PeltPale.Lite);
        for (int i = 0; i < 8; i++) { float x = -92 + i * 19 + far * i / 14f, y = -96 + low + fore * i / 8f + (i == 3 || i == 2 ? 6 : 0); c.Stroke(7, 2, x, y - 8, x + 7, y + 18, x + (i % 2 == 0 ? 0 : 10), y + 38 + i % 3 * 6).Within().Fill(Stripe.Base); if (i % 2 == 0) c.Stroke(4, 1.5f, x + 10, y + 52, x + 3, y + 32).Within().Fill(Stripe.Dark); }
        if (down) { c.Stroke(22, 14, 30, -12, 74, -2, 108, 2).Shade(Pelt, 0.3f, true); Paw(112, 4, Pelt); c.Stroke(24, 14, -70, -14, -40, 0, -14, 4).Shade(Pelt, 0.3f, true); Paw(-8, 6, Pelt); }
        else
        {
            Leg(-80, -50 + low, -94, -82 + 14 * s - (hit ? 34 : 0), 6, 31, Pelt);
            if (wind) Leg(34 + far, -70 + fore, 74, 80, -92, 27, Pelt); else if (hit) Leg(56 + far, -74, 104, 134, -52, 27, Pelt); else Leg(34, -50, 38, 34 - 16 * s, 6, 27, Pelt);
            if (hit) foreach (float k in new[] { -5f, 2f, 9f }) c.Stroke(4, 1, 146, -56 + k, 156, -50 + k * 1.3f).Fill(0xFFF8E8);
        }
        // The head. Its muzzle went white long ago.
        float hx = down ? 92 : 84 + far * 1.1f, hy = down ? -34 : -96 + fore * 1.1f + (hit ? 6 : 0);
        foreach (float m in new[] { -24f, 10f }) { c.Oval(hx + m, hy - 27, 11, 11).Shade(Pelt.Darker(0.15f), 0.4f, true); c.Oval(hx + m, hy - 26, 5, 5).Fill(0x5A3A48); }
        c.Blob(hx - 40, hy - 4, hx - 32, hy - 28, hx - 4, hy - 34, hx + 22, hy - 26, hx + 34, hy - 6, hx + 24, hy + 16, hx - 8, hy + 26, hx - 34, hy + 18).Shade(Pelt, 0.6f, true, 0.3f, 0.6f);
        c.Blob(hx - 40, hy + 6, hx - 20, hy + 4, hx - 12, hy + 24, hx - 28, hy + 24).Within().Fill(Old.Lite); // whiskers grown long at the jaw
        foreach (var (x, y, u, v) in new[] { (-6f, -34f, -4f, -18f), (4f, -34f, 4f, -18f), (-14f, -30f, -13f, -20f), (-38f, -14f, -22f, -10f), (-39f, -2f, -24f, 0f) }) c.Stroke(4, 2, hx + x, hy + y, hx + u, hy + v).Within().Fill(Stripe.Base);
        c.Oval(hx + 20, hy + 6, 17, 13).Shade(Old, 0.5f, true); c.Blob(hx + 24, hy - 6, hx + 38, hy - 5, hx + 33, hy + 3).Fill(0xC8707A);
        if (down) { c.Stroke(3, 3, hx + 2, hy - 7, hx + 12, hy - 6).Fill(Stripe.Dark); c.Stroke(2, 2, hx + 18, hy + 12, hx + 32, hy + 11).Fill(Stripe.Base); }
        else
        {
            c.Oval(hx + 8, hy - 9, 6, 5).Fill(0xFFE070); c.Dot(hx + 9, hy - 9, 0xFF201020); c.Stroke(4, 2, hx - 2, hy - 17, hx + 14, hy - 13).Fill(Stripe.Dark);
            if (wind || hit) { c.Blob(hx + 6, hy + 10, hx + 34, hy + 8, hx + 30, hy + 27, hx + 10, hy + 25).Fill(0x7A2434); foreach (float k in new[] { 12f, 28f }) c.Poly(hx + k - 3, hy + 9, hx + k + 4, hy + 9, hx + k + 1, hy + 19).Fill(0xFFF8E8); c.Oval(hx + 19, hy + 24, 6, 3).Fill(0xD8707A); }
            else c.Stroke(2, 2, hx + 16, hy + 14, hx + 26, hy + 13, hx + 33, hy + 9).Fill(Stripe.Base);
        }
        foreach (float k in new[] { -3f, 2f, 7f }) c.Stroke(1.6f, 1, hx + 20, hy + 6 + k * 0.6f, hx + 44, hy + 5 + k * 2).Fill(0xFFFFFF);
    }, pose == 4 ? 120 : 104);

    static readonly Ramp Scale = Ramp.Of(0x3E8A84), Belly = Ramp.Of(0xD8D8A8), Fin = Ramp.Of(0xD86A50);

    static void Serpent(string name, int pose) => Prop(name, -174, pose == 2 ? -236 : -206, pose == 4 ? 212 : 180, 26, c =>
    {
        bool down = pose == 4, wind = pose == 2, hit = pose == 3; float s = pose == 1 ? 6 : 0;
        // One length of it: back, belly, tiles, fins.
        void Body(float w0, float w1, params float[] p)
        {
            p = Bend(p); c.Stroke(w0, w1, p).Shade(Scale, 0.7f, true, 0.3f, 0.58f);
            for (int i = 2; i < p.Length; i += 2)
                for (int k = 0; k < 1; k++)
                {
                    float t = 0, x = p[i - 2] + (p[i] - p[i - 2]) * t, y = p[i - 1] + (p[i + 1] - p[i - 1]) * t, w = w0 + (w1 - w0) * ((i - 2) / 2 + t) / (p.Length / 2 - 1), dx = p[i] - p[i - 2], dy = p[i + 1] - p[i - 1], l = Math.Max(1, (float)Math.Sqrt(dx * dx + dy * dy)), nx = -dy / l, ny = dx / l;
                    foreach (float o in new[] { -0.26f, 0f, 0.26f }) c.Stroke(2, 2, x + nx * w * o - dx / l * 3, y + ny * w * o - dy / l * 3, x + nx * w * o + nx * 3, y + ny * w * o + ny * 3).Within().Fill(i % 4 == 0 ? Scale.Dark : Scale.Shine);
                }
        }
        if (down)
        {
            Body(22, 8, -70, -14, -120, 6, -158, -6); Body(46, 30, 40, -14, -14, -30, -70, -12); Body(38, 44, 110, 2, 84, -22, 40, -14);
        }
        else
        {
            Body(20, 6, -96, -10, -132, -22 - s, -156, -44 + s); c.Poly(-156, -44 + s, -168, -66 + s, -150, -56 + s, -140, -68 + s, -144, -42 + s).Shade(Fin, 0.4f, true);
            Body(44, 40, -100, -18, -40, -44 - s, 24, -30, 72, -8 + s * 0.5f); // the far coil
            Body(50, 46, 70, 2, 10, 8, -52, 2, -98, -16); // the near one
            for (int i = 0; i < 7; i++) c.Stroke(3, 2, -80 + i * 24, 14 + (i == 0 || i == 6 ? -6 : 0), -72 + i * 24, 22 + (i == 0 || i == 6 ? -8 : 0)).Within().Fill(Belly.Base);
        }
        float[] neck = down ? null : wind ? new float[] { -10, -46, -46, -98, -40, -160, 8, -186 } : hit ? new float[] { -20, -46, -8, -112, 48, -132, 106, -96 } : new float[] { -14, -46, -40, -92 + s, -14, -142 + s, 34, -150 + s };
        float hx = down ? 128 : neck[6], hy = down ? 2 : neck[7];
        if (!down)
        {
            for (int i = 2; i < 8; i += 2) { float x = neck[i], y = neck[i + 1]; c.Poly(x - 14, y + 14, x - 34, y - 6, x - 16, y - 12, x - 22, y - 32, x + 2, y - 16).Shade(Fin, 0.5f, true); }
            Body(46, 32, neck); neck = Bend(neck);
            for (int i = 4; i < neck.Length - 2; i += 2) { float dx = neck[i] - neck[i - 2], dy = neck[i + 1] - neck[i - 1], l = Math.Max(1, (float)Math.Sqrt(dx * dx + dy * dy)), x = neck[i], y = neck[i + 1]; c.Stroke(5, 4, x - dy / l * 7, y + dx / l * 7, x - dy / l * 20, y + dx / l * 20).Within().Fill(i % 4 == 0 ? Belly.Base : Belly.Dark); }
        }
        // Half a dragon: the horns never grew out.
        float tilt = hit ? 24 : wind ? -14 : down ? 4 : 2; c.Set(hx, hy, tilt);
        c.Stroke(8, 2, -10, -14, -30, -30, -52, -30).Shade(Ramp.Of(0xE8DCC0), 0.5f, true); c.Stroke(7, 2, -2, -18, -14, -40, -32, -48).Shade(Ramp.Of(0xE8DCC0), 0.5f, true);
        c.Poly(-18, 10, -48, 16, -36, 4, -54, -6, -20, -10).Shade(Fin, 0.5f, true);
        bool open = hit || wind; if (open) { c.Blob(-10, 8, 20, 12, 50, 26, 44, 34, 6, 28, -14, 18).Shade(Scale.Darker(0.15f), 0.4f, true); c.Poly(0, 4, 54, 6, 46, 26, 6, 20).Fill(0x7A2440); c.Stroke(4, 2, 8, 16, 34, 18, 52, 14).Fill(0xE87A8A); }
        c.Blob(-24, 4, -18, -18, 4, -26, 26, -14, 56, -10, 66, 0, 56, 10, 20, 12, -10, 16).Shade(Scale, 0.7f, true, 0.3f, 0.58f); c.Blob(-6, 10, 24, 6, 58, 4, 54, 11, 18, 14).Within().Fill(Belly.Base);
        if (open) foreach (var (x, h) in new[] { (22f, 10f), (36f, 8f), (50f, 13f) }) c.Poly(x - 3, 8, x + 4, 8, x, 8 + h).Fill(0xFFF8E8);
        if (down) c.Stroke(3, 3, 6, -8, 18, -7).Fill(Scale.Line); else { c.Oval(12, -9, 7, 6).Fill(0xFFD850); c.Stroke(3, 3, 12, -13, 12, -5).Fill(0x201828); c.Stroke(5, 3, 0, -19, 22, -13).Fill(Scale.Line); }
        c.Dot(58, -5, Scale.Line); c.Stroke(3, 1, 54, 4, 74, 12, 70, 34).Fill(Fin.Lite); c.Stroke(3, 1, 46, 8, 56, 24, 46, 42).Fill(Fin.Base);
        c.Reset();
    }, pose == 4 ? 130 : 112);

    static readonly Ramp FoxFur = Ramp.Of(0xF0DCC4), FoxDark = Ramp.Of(0x8A4A48);

    static void LampFox(string name, int pose, bool real) => Prop(name, -140, pose == 4 ? -70 : -146, 112, 18, c =>
    {
        bool down = pose == 4, wind = pose == 2, hit = pose == 3; float s = pose == 1 ? -1 : 1, low = down ? 26 : wind ? 10 : 0, on = hit ? 16 : wind ? -10 : 0;
        void Leg(float x, float y, float fx, float fy, Ramp r) { c.Stroke(17, 6, x, y, (x + fx) / 2 + 3, (y + fy) / 2, fx, fy).Shade(r, 0.3f); c.Stroke(7, 6, (x + fx * 2) / 3, (y + fy * 2) / 3, fx, fy).Within().Shade(FoxDark, 0.2f); c.Oval(fx + 3, fy + 1, 7, 4).Shade(FoxDark, 0.3f, true); }
        // A tail as big as the rest, and the last of a lamp at the end of it.
        float[] t = down ? new float[] { -40, -10, -72, 0, -96, -6, -104, -22 } : wind ? new float[] { -40, -40, -76, -62, -88, -92, -74, -118 } : hit ? new float[] { -36, -44, -68, -50, -92, -44, -112, -54 } : new float[] { -42, -42, -76, -44 - 4 * s, -96, -68 - 6 * s, -92, -100 - 4 * s };
        float[] soft = Bend(t); int cut = soft.Length * 5 / 8 / 2 * 2; var root = new float[cut + 2]; Array.Copy(soft, root, cut + 2); var tip = new float[soft.Length - cut]; Array.Copy(soft, cut, tip, 0, tip.Length);
        c.Stroke(16, 38, root).Shade(FoxFur, 0.6f, true); c.Stroke(38, 9, tip).Shade(Ember, 0.4f, false, 0.3f, 0.6f, true); foreach (float k in new[] { -11f, 0f, 11f }) c.Stroke(6, 2, tip[0] + k * 0.8f, tip[1] + k * 0.5f, tip[tip.Length / 4 * 2] + k * 0.5f, tip[tip.Length / 4 * 2 + 1]).Within().Fill(FoxFur.Lite);
        if (!down) { Leg(-30, -32 + low, -34 - 9 * s - (hit ? 12 : 0), 2, FoxFur.Darker(0.25f)); Leg(30 + on, -32 + low, 32 + 10 * s + on * 1.6f, 2, FoxFur.Darker(0.25f)); }
        c.Blob(-48, -26 + low, -50, -46 + low, -28, -58 + low, 10 + on * 0.5f, -58 + low, 38 + on, -64 + low, 50 + on, -42 + low, 34 + on, -22 + low, -6, -17 + low, -36, -16 + low).Shade(FoxFur, 0.6f, false, 0.3f, 0.6f);
        c.Blob(-26, -26 + low, -14, -42 + low, 10, -42 + low, 22, -28 + low, 0, -20 + low).Within().Shade(Ember, 0.6f, false, 0.3f, 0.66f, true); foreach (var (x, y) in new[] { (-10f, -32f), (4f, -36f), (12f, -28f) }) c.Oval(x, y + low, 3, 4).Within().Fill(0xFFF6C8); // what it ate still burns
        if (down) { c.Stroke(12, 7, 26, -4, 50, 2, 66, 4).Shade(FoxFur, 0.3f, true); c.Oval(70, 4, 8, 4).Shade(FoxDark, 0.3f, true); }
        else { Leg(-38, -32 + low, -40 + 8 * s - (hit ? 16 : 0), 5, FoxFur); if (hit) Leg(40 + on, -44, 90, -34, FoxFur); else if (wind) Leg(30 + on, -40 + low, 54, -22, FoxFur); else Leg(24, -32, 24 - 9 * s, 5, FoxFur); }
        float hx = down ? 52 : 56 + on * 1.4f, hy = down ? -26 : wind ? -58 : hit ? -66 : -76;
        c.Stroke(38, 26, 30 + on, -46 + low, hx - 8, hy + 6).Shade(FoxFur, 0.4f); c.Blob(26 + on, -56 + low, 46 + on, -50 + low, 50 + on, -34 + low, 38 + on, -20 + low, 28 + on, -34 + low).Within().Fill(FoxFur.Shine);
        c.Poly(hx - 20, hy - 6, hx - 25, hy - 42, hx - 4, hy - 16).Shade(FoxFur.Darker(0.15f), 0.3f, true); c.Poly(hx - 6, hy - 14, hx - 1, hy - 46, hx + 13, hy - 12).Shade(FoxFur, 0.3f, true); c.Poly(hx - 1, hy - 18, hx + 1, hy - 38, hx + 8, hy - 16).Fill(FoxDark.Base);
        c.Blob(hx - 24, hy + 2, hx - 18, hy - 16, hx + 4, hy - 19, hx + 18, hy - 6, hx + 38, hy + 4, hx + 36, hy + 10, hx + 12, hy + 14, hx - 14, hy + 16).Shade(FoxFur, 0.5f, true, 0.3f, 0.6f); c.Blob(hx + 2, hy + 4, hx + 34, hy + 5, hx + 32, hy + 10, hx + 8, hy + 14).Within().Fill(FoxFur.Shine);
        c.Oval(hx + 37, hy + 4, 4, 4).Fill(0x2A1A28); c.Stroke(3, 2, hx - 4, hy - 16, hx - 1, hy - 8).Within().Fill(0xC84438); // a red stroke on its brow
        if (down) c.Stroke(2.4f, 2.4f, hx + 4, hy - 3, hx + 14, hy - 1).Fill(0x2A1A28); else { c.Poly(hx + 2, hy - 3, hx + 15, hy - 5, hx + 12, hy + 1).Fill(0xFF9A30); c.Dot(hx + 10, hy - 3, 0xFF2A1020); }
        if (wind || hit) { c.Poly(hx + 10, hy + 11, hx + 32, hy + 10, hx + 26, hy + 22, hx + 14, hy + 20).Fill(0x7A2434); c.Oval(hx + 24, hy + 15, 6, 4).Fill(0xFFD060); }
    }, real ? pose == 4 ? 78 : 62 : 0, "lit", true, c =>
    {
        float[] at = pose == 4 ? new float[] { -104, -26 } : pose == 2 ? new float[] { -74, -122 } : pose == 3 ? new float[] { -114, -56 } : new float[] { -92, pose == 0 ? -106 : -98 };
        if (pose != 4 && real) Halo(c, at[0], at[1], 22, 0xFFB050); Halo(c, -2, pose == 4 ? -8 : -32, 20, 0xFFB050);
    });

    static void Traces()
    {
        Ramp mud = Ramp.Of(0x6A5040), sand = Ramp.Of(0xB89A74), soot = Ramp.Of(0x3A3240);
        void Print(PixelCanvas c, float x, float y, float k, float turn, uint rgb) { c.Set(x, y, turn, k, k * 0.7f); c.Blob(-12, 6, -8, -8, 8, -8, 12, 6, 0, 12).Fill(rgb); foreach (var (u, v) in new[] { (-14f, -14f), (-5f, -21f), (6f, -21f), (15f, -13f) }) c.Oval(u, v, 4.6f, 6).Fill(rgb); c.Reset(); }
        Prop("trace_tiger_0", -60, -44, 60, 34, c => { foreach (var (x, y) in new[] { (-32f, 14f), (-8f, -12f), (20f, 12f), (40f, -14f) }) { Print(c, x, y, 1.25f, 78, mud.Dark); c.Oval(x + 1, y + 1, 8, 4).Fill(0x6E8890); } }, 0, "lit", false);
        Prop("trace_tiger_1", -34, -132, 34, 18, c => { c.Stroke(30, 24, 0, 8, 4, -118).Shade(Ramp.Of(0x7A6050), 0.3f, true, 0.28f, 0.6f); c.Oval(5, -119, 12, 6).Shade(Ramp.Of(0xD8B888), 0.3f, true); for (int i = 0; i < 5; i++) c.Stroke(3, 1.6f, -9 + i * 5, -100 + i * 2, -11 + i * 5.4f, -52 - i % 2 * 9).Within().Fill(0xF2D8A8); for (int i = 0; i < 5; i++) c.Stroke(2, 1, -20 + i * 9, 10, -26 + i * 12, 15).Fill(0xD8B888); }, 24);
        Prop("trace_tiger_2", -74, -34, 74, 30, c => { var q = new Random(5); c.Oval(0, 2, 60, 20).Fill(0x5A6A3C); for (int i = 0; i < 90; i++) { double a = q.NextDouble() * 6.28, d = 0.35 + q.NextDouble() * 0.7; float x = (float)(Math.Cos(a) * 58 * d), y = 2 + (float)(Math.Sin(a) * 19 * d); c.Stroke(3, 1, x, y, x + (float)Math.Cos(a) * 14, y + (float)Math.Sin(a) * 6 - 2).Fill(i % 4 == 0 ? 0xC8C070 : i % 3 == 0 ? 0x4A5A34 : 0x8A9A50); } foreach (float x in new[] { -20f, 6f, 24f }) c.Stroke(2, 1, x, 0, x + 9, 4).Fill(0xE8A050); }, 0, "lit", false);
        Prop("trace_serpent_0", -110, -40, 110, 36, c => { c.Stroke(34, 26, Bend(-100, 12, -50, -14, 4, 12, 56, -12, 102, 4)).Fill(sand.Dark); c.Stroke(22, 16, Bend(-98, 13, -50, -11, 4, 14, 56, -9, 100, 6)).Fill(0xA08464); for (int i = 0; i < 14; i++) { float x = -92 + i * 14, y = (float)Math.Sin(i * 0.86 + 1.4) * 11; c.Stroke(2, 1, x, y - 7, x + 5, y + 8).Within().Fill(0xD0B48C); } }, 0, "lit", false);
        Prop("trace_serpent_1", -44, -30, 44, 24, c => { foreach (var (x, y, r) in new[] { (-22f, 4f, 13f), (6f, -6f, 15f), (24f, 10f, 12f) }) { c.Blob(x - r, y + 4, x - r * 0.6f, y - r * 0.8f, x + r * 0.6f, y - r * 0.8f, x + r, y + 4, x, y + r * 0.6f).Shade(Scale, 0.9f, true, 0.3f, 0.6f, true); c.Stroke(2, 1, x, y - r * 0.6f, x, y + 3).Within().Fill(Scale.Shine); } }, 36, "lit", true);
        Prop("trace_serpent_2", -66, -42, 66, 34, c => { for (int i = 0; i < 9; i++) { double a = i * Math.PI * 2 / 9; float x = (float)Math.Cos(a), y = (float)Math.Sin(a); c.Stroke(3, 2, x * 28, y * 15 - 2, x * 52, y * 27 - 2).Fill(0xF4EEDC); c.Oval(x * 26, y * 14 - 2, 5, 4).Fill(0xF4EEDC); c.Dot(x * 25, y * 14 - 2, 0xFF3A3040); for (int k = 0; k < 3; k++) { float t = 34 + k * 6; c.Stroke(1.6f, 1, x * t - y * 5, y * t * 0.53f + x * 4 - 2, x * t + y * 5, y * t * 0.53f - x * 4 - 2).Fill(0xE0D8C4); } } }, 0, "lit", false);
        Prop("trace_fox_0", -34, -50, 34, 16, c => { c.Set(0, -8, 24); c.Blob(-20, -18, 0, -26, 20, -18, 23, 0, 18, 16, 0, 22, -18, 16, -23, 0).Shade(Scarlet, 0.5f, true, 0.3f, 0.6f); foreach (float x in new[] { -11f, 0f, 11f }) c.Stroke(2, 2, x, -22, x * 1.3f, 0, x, 18).Within().Fill(Scarlet.Line); c.Box(-9, -30, 18, 7).Shade(Brass, 0.4f, true); c.Blob(4, -10, 16, -12, 24, 2, 14, 10, 8, 4).Fill(0x1E1422); foreach (var (x, y) in new[] { (6f, -10f), (12f, -11f), (10f, 6f) }) c.Poly(x - 3, y, x + 3, y, x, y + 5).Fill(0xF0E0C0); c.Reset(); }, 26);
        Prop("trace_fox_1", -64, -26, 64, 24, c => { for (int i = 0; i < 6; i++) Print(c, -50 + i * 20, i % 2 == 0 ? 7 : -6, 0.62f, 84, soot.Dark); }, 0, "lit", false);
        Prop("trace_fox_2", -64, -26, 64, 20, c => { var q = new Random(8); for (int i = 0; i < 22; i++) { float x = -54 + i * 5, y = (float)Math.Sin(i * 0.5) * 7 + q.Next(6); c.Oval(x, y, 3 + q.Next(3), 2.4f).Fill(i % 3 == 0 ? 0xFFB84A : i % 3 == 1 ? 0xD8542C : 0x4A3A44); } }, 0, "lit", false, c => { foreach (float x in new[] { -38f, -8f, 26f }) Halo(c, x, 2, 13, 0xFF9A40); });
        // What shows of something that does not show itself.
        Prop("great_ripple", -70, -34, 70, 34, c => { foreach (var (r, rgb) in new[] { (64f, 0x9CC8D0), (44f, 0xC8E4E8), (24f, 0xF0FAFA) }) { c.Oval(0, 0, r, r * 0.42f).Fill((x, y, old) => ((uint)0xC0 << 24) | (uint)rgb); c.Oval(0, 0, r - 5, r * 0.42f - 4).Erase(); } }, 0, "lit", false);
        Prop("great_rustle", -44, -64, 44, 14, c => { Ramp g = Ramp.Of(0x7E9A48); for (int i = 0; i < 24; i++) { float x = -32 + i * 2.8f, h = 30 + i * 17 % 26, lean = i < 12 ? -13 : 13; c.Stroke(4, 1.4f, x * 0.8f, 8, x + lean * 0.4f, -h * 0.6f, x + lean, -h).Fill(i % 4 == 0 ? g.Shine : i % 3 == 0 ? g.Dark : i % 2 == 0 ? g.Lite : g.Base); } }, 30, "lit", true);
        Prop("great_flame", -34, -92, 34, 14, c => { c.Blob(-24, 4, -28, -22, -12, -42, -10, -74, 8, -52, 12, -84, 26, -40, 26, -8, 14, 8, -10, 8).Shade(Ember, 0.4f, false, 0.3f, 0.6f, true); c.Blob(-10, 4, -12, -18, 0, -40, 12, -18, 10, 4).Fill(0xFFF6C8); }, 0, "lit", false, c => Halo(c, 0, -24, 40, 0xFFA040));
    }

    static void GreatItems()
    {
        Item("hands_tiger", c => { c.Poly(Mitt).Shade(Pelt, 0.4f); foreach (float y in new[] { -8f, 8f, 24f }) c.Stroke(6, 2, -24, y, 0, y + 4, 14, y - 3).Within().Fill(Stripe.Base); c.Stroke(9, 9, -19, 36, 19, 36).Shade(PeltPale, 0.2f); foreach (float x in new[] { -18f, -5f, 8f, 21f }) c.Stroke(7, 1.5f, x, -30, x + 3, -42, x - 2, -52).Shade(Ramp.Of(0xF4EEDC), 0.5f); });
        Item("belt_serpent", c => { Hoop(c, Scale, 15, 0, 0, 40, 26); for (int i = 0; i < 9; i++) { double a = 0.2 + i * 0.34; float x = (float)Math.Cos(a) * 40, y = (float)Math.Sin(a) * 26; c.Blob(x - 8, y - 5, x + 8, y - 5, x + 6, y + 6, x, y + 11, x - 6, y + 6).Shade(i % 2 == 0 ? Scale : Scale.Darker(0.2f), 0.7f, true, 0.3f, 0.6f, true); } c.Oval(0, 28, 11, 11).Shade(Fin, 0.7f); c.Oval(0, 28, 4, 4).Fill(0xFFE8A0); });
        Item("charm_foxfire", c => { c.Stroke(3, 3, -12, -30, 0, -50, 12, -30).Fill(0xC04438); c.Box(-9, -32, 18, 9).Shade(Brass, 0.4f); c.Blob(-9, -22, 9, -22, 21, 8, 10, 30, -12, 28, -21, 4).Shade(FoxFur, 0.6f); c.Blob(-15, 8, -4, 16, 4, 6, 15, 12, 12, 34, 2, 50, -10, 36).Shade(Ember, 0.5f, false, 0.3f, 0.6f, true); c.Oval(2, 28, 4, 7).Fill(0xFFF6C8); });
    }

    /// <summary>All of it at once, with somebody next to it for the size.</summary>
    static void GreatSheet(string file)
    {
        GreatArt();
        const int W = 1010, H = 720;
        PixelCanvas s = Paper(W, H, 0xFF6A7A5A);
        void Put(string n, int x, int y) { Art a = made[n]; Lay(s, a.C, x - (int)a.X, y - (int)a.Y); }
        string[] pose = { "", "_1", "_wind", "_hit", "_down" }; int row = 110;
        foreach (string id in new[] { "tiger", "serpent", "fox" }) { for (int i = 0; i < 5; i++) Put("foe_" + id + pose[i], 185 + i * 178, row); Stand(s, VanDao.Wardrobe.Self(false, true), Facing.Right, 56, row); row += 125; }
        for (int i = 0; i < 4; i++) Put("foe_fox_image" + pose[i], 185 + i * 178, row - 5);
        row += 75; int k = 0; foreach (string id in new[] { "tiger", "serpent", "fox" }) for (int i = 0; i < 3; i++) Put("trace_" + id + "_" + i, 66 + k++ * 103, row);
        Put("great_ripple", 80, row + 60); Put("great_rustle", 190, row + 68); Put("great_flame", 280, row + 68); k = 0; foreach (string n in new[] { "item_hands_tiger", "item_belt_serpent", "item_charm_foxfire" }) Lay(s, made[n].C, 360 + k++ * 90, row + 30);
        Png(file, s.Px, W, H, 2);
    }
}
