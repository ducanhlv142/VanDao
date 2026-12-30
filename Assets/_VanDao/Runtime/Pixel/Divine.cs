using System;
using System.Collections.Generic;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The great kinds of legend. Drawn pixel for pixel at their own size, with light that follows the body and tails, manes and flames that move through four pictures of every gait.</summary>
    public static partial class Divine
    {
        // ---- tools: smooth lines that swell and thin, and light on a round body ----

        static List<Vec2> Through(params float[] p)
        {
            int n = p.Length / 2; Vec2 At(int i) { i = Math.Max(0, Math.Min(n - 1, i)); return new Vec2(p[i * 2], p[i * 2 + 1]); }
            var list = new List<Vec2>();
            for (int i = 0; i < n - 1; i++)
            {
                Vec2 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2); int steps = Math.Max(3, (int)(Vec2.Distance(b, c) / 2));
                for (int k = 0; k < steps; k++) { float t = k / (float)steps, t2 = t * t, t3 = t2 * t; list.Add((b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t2 + (b * 3 - a - c * 3 + d) * t3) * 0.5f); }
            }
            list.Add(At(n - 1)); return list;
        }
        static float Along(float[] w, float t) { float x = t * (w.Length - 1); int i = Math.Min(w.Length - 2, (int)x); float k = x - i; k = k * k * (3 - 2 * k); return w[i] + (w[i + 1] - w[i]) * k; }
        static PixelCanvas Swell(this PixelCanvas c, List<Vec2> path, params float[] w)
        {
            for (int i = 0; i + 1 < path.Count; i++) { Vec2 a = path[i], b = path[i + 1]; c.Stroke(Along(w, i / (path.Count - 1f)), Along(w, (i + 1) / (path.Count - 1f)), a.X, a.Y, b.X, b.Y); }
            return c;
        }

        static uint[] Tones(params int[] rgb) { var t = new uint[rgb.Length]; for (int i = 0; i < t.Length; i++) t[i] = Ink.Rgb(rgb[i]); return t; }
        static uint[] Dim(uint[] t, float k, int to = 0x1C1A3A) { var r = new uint[t.Length]; for (int i = 0; i < r.Length; i++) r[i] = Ink.Mix(t[i], Ink.Rgb(to), k); return r; }
        static float Grain(int x, int y) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 255) / 255f; } }

        /// <summary>Lights the gathered shape as something round. Tones go from the darkest to the brightest. Hair breaks the edges between tones along its lie.</summary>
        static void Round(PixelCanvas c, uint[] tones, float deep = 9, float hair = 0.12f, float lieX = 1, float lieY = 0.4f, float lift = 0, Func<int, int, float, uint, uint> tint = null)
        {
            int W = c.W, H = c.H; var d = new float[W * H]; var px = new List<int>(); c.Fill((x, y, old) => { d[y * W + x] = 99; px.Add(y * W + x); return old; }); if (px.Count == 0) return;
            float D(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? 0 : d[y * W + x];
            foreach (int i in px) { int x = i % W, y = i / W; d[i] = Math.Min(d[i], Math.Min(Math.Min(D(x - 1, y), D(x, y - 1)) + 1, Math.Min(D(x - 1, y - 1), D(x + 1, y - 1)) + 1.4f)); }
            for (int k = px.Count - 1; k >= 0; k--) { int i = px[k], x = i % W, y = i / W; d[i] = Math.Min(d[i], Math.Min(Math.Min(D(x + 1, y), D(x, y + 1)) + 1, Math.Min(D(x + 1, y + 1), D(x - 1, y + 1)) + 1.4f)); }
            var h = new float[W * H]; foreach (int i in px) { float q = Math.Min(1, d[i] / deep); h[i] = deep * (float)Math.Sqrt(1 - (1 - q) * (1 - q)); }
            var s = new float[W * H]; for (int pass = 0; pass < 2; pass++) { foreach (int i in px) { int x = i % W, y = i / W; float sum = 0, n = 0; for (int v = -2; v <= 2; v++) for (int u = -2; u <= 2; u++) { if (x + u < 0 || y + v < 0 || x + u >= W || y + v >= H) continue; sum += h[(y + v) * W + x + u]; n++; } s[i] = sum / n; } foreach (int i in px) h[i] = s[i]; }
            foreach (int i in px)
            {
                int x = i % W, y = i / W; float G(int u, int v) => x + u < 0 || y + v < 0 || x + u >= W || y + v >= H ? 0 : h[(y + v) * W + x + u];
                float gx = (G(1, 0) - G(-1, 0)) * 0.5f, gy = (G(0, 1) - G(0, -1)) * 0.5f, l = 1 / (float)Math.Sqrt(gx * gx + gy * gy + 0.8f), lit = (gx * 0.42f + gy * 0.78f + 0.52f) * l;
                lit = 0.44f + 0.5f * lit + lift + hair * (Grain((int)Math.Floor((x * lieY - y * lieX) * 0.9f), (int)Math.Floor((x * lieX + y * lieY) * 0.22f)) - 0.5f);
                if (d[i] <= 1.01f) lit -= gy < 0 || gx < 0 ? 0.26f : 0.06f;
                uint tone = tones[Math.Max(0, Math.Min(tones.Length - 1, (int)(lit * tones.Length)))]; c.Put(x, y, tint == null ? tone : tint(x, y, lit, tone));
            }
        }
        static void Glow(PixelCanvas c, float x, float y, float r, int rgb, float most) { if (r > 40) return; /* the big light is a real one in the game */ for (int v = (int)(y - r); v <= y + r; v++) for (int u = (int)(x - r); u <= x + r; u++) { int px = u + (int)c.OriginX, py = v + (int)c.OriginY; float q = (float)Math.Sqrt((u - x) * (u - x) + (v - y) * (v - y)) / r; if (q >= 1 || px < 0 || py < 0 || px >= c.W || py >= c.H) continue; float a = most * (1 - q) * (1 - q); a = (float)Math.Floor(a * 7) / 7; if (a <= 0.02f) continue; uint old = c.At(px, py); c.Put(px, py, old >> 24 == 0 ? Ink.Alpha(Ink.Rgb(rgb), a) : old >> 24 == 255 ? Ink.Mix(old, Ink.Rgb(rgb), a * 0.6f) : Ink.Alpha(Ink.Rgb(rgb), Math.Min(1, a + (old >> 24) / 255f))); } }
        /// <summary>A tongue of fire: outside, middle, heart.</summary>
        static void Tongue(PixelCanvas c, float x, float y, float dx, float dy, float w, float sway, int a, int b, int heart)
        {
            float nx = -dy, ny = dx, l = Math.Max(1, (float)Math.Sqrt(dx * dx + dy * dy)); nx = nx / l * sway; ny = ny / l * sway; var p = Through(x, y, x + dx * 0.4f + nx, y + dy * 0.4f + ny, x + dx * 0.75f - nx * 0.6f, y + dy * 0.75f - ny * 0.6f, x + dx, y + dy);
            c.Swell(p, w * 0.7f, w, w * 0.55f, 1).Fill(a); c.Swell(p.GetRange(0, p.Count * 3 / 4), w * 0.45f, w * 0.62f, 1).Fill(b); c.Swell(p.GetRange(0, Math.Max(2, p.Count / 2)), w * 0.25f, w * 0.34f, 1).Fill(heart);
        }
        static float Wave(float phase, float shift, float turns = 1) => (float)Math.Sin((phase * turns + shift) * Math.PI * 2);

        // ---- a body on four legs ----

        sealed class Frame
        {
            public PixelCanvas C; public int Age; public string Gait; public float T; public bool Cub, Risen, Run, Act, Limb;
            public Vec2 Hip, Chest, Neck, Head; public float K, HeadK, Bob, Wind;
            public float W(float shift, float turns = 1) => Wave(T, shift, turns);
        }
        sealed class Beast
        {
            public uint[] Coat, Under; public float Long = 27, LegF = 40, LegH = 41, ChestR = 14.5f, WaistR = 10.5f, HipR = 12, NeckX = 20, NeckY = -26, NeckR = 9, LimbF = 9.5f, LimbH = 14, FootR = 5.4f, Hair = 0.14f; public float Big = 1; public bool Hoofs, Eight, Talons; public int FootInk = 0x2A2438;
            public Func<int, int, float, uint, uint> Skin; public Action<Frame> Behind, Over, Head; public Func<Frame, int, int, float, uint, uint> Marks;
        }

        static Frame Quad(PixelCanvas c, Beast b, int age, string gait, float t)
        {
            bool cub = age == 0, run = gait == "run", act = gait == "act", walk = gait == "walk"; float k = (cub ? 0.47f : age == 1 ? 1 : age == 2 ? 1.06f : 1.12f) * b.Big, hk = cub ? 0.84f : k, legk = cub ? 0.31f : k;
            var f = new Frame { C = c, Age = age, Gait = gait, T = t, Cub = cub, Risen = age == 3, Run = run, Act = act, K = k, HeadK = hk, Wind = run ? 1 : walk ? 0.35f : act ? 0.6f : 0.12f };
            float bob = run ? Wave(t, 0.1f) * 3.4f * k : walk ? Math.Abs(Wave(t, 0)) * -1.2f : Wave(t, 0) * 0.6f; f.Bob = bob; float tilt = run ? Wave(t, 0.35f) * 4 * k : act ? 9 * k : 0;
            float L = b.Long * k, yh = -(b.LegH + 5) * legk - b.HipR * k * 0.35f + bob + (run ? 3 : 0) + (act ? 5 * k : 0), yc = -(b.LegF + 6) * legk - b.ChestR * k * 0.35f + bob - tilt * 0.6f + (run ? 3 : 0);
            f.Hip = new Vec2(-L, yh); f.Chest = new Vec2(L * 0.86f, yc); f.Neck = new Vec2(L * 0.95f, yc - 5 * k); f.Head = new Vec2(f.Neck.X + b.NeckX * (cub ? 0.6f : hk) * (run ? 1.25f : 1), f.Neck.Y + b.NeckY * (cub ? 0.62f : hk) * (run ? 0.72f : 1) + (walk ? Wave(t, 0.25f) * 1.2f : 0) - (act ? 3 * k : 0));
            b.Behind?.Invoke(f);
            // Which foot is where: a walk goes corner by corner, a run gathers and stretches.
            float gap = 0, turn = 0;
            (float x, float up) Foot(int leg) // 0 far front, 1 near front, 2 far back, 3 near back
            {
                bool front = leg < 2; float off = walk ? new[] { 0.5f, 0, 0.25f, 0.75f }[leg] : new[] { 0.10f, 0, 0.56f, 0.46f }[leg], a = (t + off + turn) * (float)Math.PI * 2;
                if (walk) return ((float)Math.Cos(a) * 11 * legk, Math.Max(0, -(float)Math.Sin(a)) * 7 * legk);
                if (run) return ((front ? 6 : -4) * legk + (float)Math.Cos(a) * 30 * legk, 4 * legk + Math.Max(0, -(float)Math.Sin(a)) * 17 * legk);
                if (act && front) return leg == 1 ? (24 * legk, (18 + 5 * Wave(t, 0)) * legk) : (10 * legk, (8 + 4 * Wave(t, 0.3f)) * legk);
                return (new[] { 5f, -2f, 6f, -4f }[leg] * legk, 0);
            }
            void Leg(int leg)
            {
                f.Limb = true; bool front = leg < 2, far = leg % 2 == 0; (float dx, float up) = Foot(leg); Vec2 top = front ? new Vec2(f.Chest.X - gap - 1 * k + (far ? 4 * k : 0), f.Chest.Y + 3 * k) : new Vec2(f.Hip.X + gap + 2 * k + (far ? 4 * k : 0), f.Hip.Y + 2 * k); var foot = new Vec2(top.X + dx + (front ? 2 : -1) * k, -up - b.FootR * 0.45f * (cub ? 0.7f : k));
                Vec2 mid = (top + foot) * 0.5f; float w = (front ? b.LimbF : b.LimbH) * (cub ? 0.56f : k), thin = Math.Max(cub ? 4 : 0, w * (front ? 0.52f : 0.34f)); uint[] coat = far ? Dim(b.Coat, 0.30f) : b.Coat;
                List<Vec2> path = front ? Through(top.X, top.Y, mid.X + (up > 2 ? 6 * legk : 1.6f * legk), mid.Y + 1, foot.X - (up > 2 ? 3 * legk : 0), foot.Y - 5 * legk, foot.X, foot.Y) : Through(top.X, top.Y, top.X + (foot.X - top.X) * 0.3f + 8 * legk, top.Y + (foot.Y - top.Y) * 0.36f, top.X + (foot.X - top.X) * 0.72f - 7.5f * legk, top.Y + (foot.Y - top.Y) * 0.70f, foot.X, foot.Y);
                c.Swell(path, front ? new[] { w * 1.5f, w, thin, thin * 1.05f } : new[] { w * 1.45f, w * 1.15f, thin * 1.1f, thin }); float r = b.FootR * (cub ? 0.74f : k); if (b.Talons && front) { foreach (float o in new[] { -0.6f, 0.4f, 1.3f }) c.Swell(Through(foot.X, foot.Y - r * 0.4f, foot.X + o * r, foot.Y + r * 0.1f, foot.X + (o + 0.3f) * r, foot.Y + r * 0.7f), r * 0.7f, 1.4f); coat = far ? Dim(Sun, 0.3f) : Sun; } else if (!b.Hoofs) c.Oval(foot.X + r * 0.35f, foot.Y + r * 0.1f, r, r * 0.62f);
                Round(c, coat, 6, b.Hair, 0.2f, 1, 0, b.Marks == null ? null : (Func<int, int, float, uint, uint>)((x, y, l, tone) => b.Marks(f, x - (int)c.OriginX, y - (int)c.OriginY, l, tone)));
                if (b.Hoofs) { c.Poly(foot.X - r * 0.62f, foot.Y - r * 0.9f, foot.X + r * 0.5f, foot.Y - r * 0.9f, foot.X + r * 0.95f, foot.Y + r * 0.42f, foot.X - r * 0.7f, foot.Y + r * 0.42f).Fill(b.FootInk); c.Dot(foot.X - r * 0.2f, foot.Y - r * 0.5f, 0xFFE8C878); }
                else for (int i = 0; i < 3; i++) c.Dot(foot.X + r * (0.2f + i * 0.4f), foot.Y + r * 0.45f, Ink.Rgb(b.FootInk));
            }
            if (b.Eight) { gap = 13 * k; turn = 0.13f; Leg(0); Leg(2); gap = 0; turn = 0; }
            Leg(0); Leg(2);
            f.Limb = false; // One outline for the trunk and the neck, so that nothing looks bolted on.
            float arch = run ? Wave(t, 0.35f) * 4 * k : 0; c.Swell(Through(f.Hip.X - 3 * k, f.Hip.Y + 1, f.Hip.X + 9 * k, f.Hip.Y - 1.5f * k - arch, -1 * k, (yh + yc) / 2 - 1 * k - arch, f.Chest.X - 7 * k, f.Chest.Y, f.Chest.X + 2 * k, f.Chest.Y), b.HipR * 1.7f * k, b.HipR * 2.05f * k, b.WaistR * 2 * k, b.ChestR * 2.08f * k, b.ChestR * 1.85f * k);
            Vec2 h = f.Head; float nr = b.NeckR * (cub ? 0.62f : k); c.Swell(Through(f.Chest.X - 3 * k, f.Chest.Y - 3 * k, (f.Neck.X * 0.62f + h.X * 0.38f), f.Neck.Y * 0.5f + h.Y * 0.5f, h.X - 3 * hk, h.Y + 2 * hk), b.ChestR * 1.9f * k, nr * 2.2f, nr * 1.8f);
            Round(c, b.Coat, 11 * (cub ? 0.7f : 1), b.Hair, 1, 0.35f, 0, b.Marks == null ? null : (Func<int, int, float, uint, uint>)((x, y, l, tone) => b.Marks(f, x - (int)c.OriginX, y - (int)c.OriginY, l, tone)));
            if (b.Eight) { gap = 13 * k; turn = 0.13f; Leg(3); Leg(1); gap = 0; turn = 0; }
            Leg(3); Leg(1);
            b.Over?.Invoke(f); b.Head?.Invoke(f); return f;
        }

        static void Gaze(PixelCanvas c, float x, float y, int iris, bool cub, bool fierce = false)
        {
            if (cub) { c.Box(x - 1, y - 2, 3, 4).Fill(0x1E1426); c.Dot(x + 1, y + 1, Ink.Rgb(iris)); c.Dot(x - 0.5f, y + 1, Ink.Rgb(iris)); c.Dot(x + 1, y - 1, 0xFFFFFFFF); return; }
            c.Dot(x - 1, y, 0xFF1E1426); c.Dot(x, y, Ink.Rgb(iris)); c.Dot(x + 1, y, Ink.Rgb(iris)); c.Dot(x + 2, y, 0xFF1E1426); c.Dot(x, y - 1, 0xFF1E1426); c.Dot(x + 1, y - 1, 0xFF1E1426); if (fierce) c.Dot(x - 1, y - 2, 0xFF1E1426); c.Dot(x + 1, y, 0xFFFFFFFF);
        }

        // ---- the nine-tailed fox ----

        static readonly uint[] Snow = Tones(0x7A6A98, 0xA896C0, 0xCFC2DC, 0xEAE2F0, 0xF8F4FA, 0xFFFFFF), Flame9 = Tones(0x7A1E4E, 0xB42C58, 0xE04A5E, 0xF8805E, 0xFFC07A, 0xFFF0B8);
        /// <summary>How the tails end: in fire, in ice, in down, in rings, or long as a sash.</summary>
        enum FoxTail { Flame, Crystal, Plume, Ringed, Ribbon }
        sealed class FoxLook { public uint[] Coat = Snow, Tip = Flame9; public int Sock = 0x9A2A50, Halo = 0xF06A90, Halo3 = 0xFFB060, Ear = 0xE06A80, Eye = 0xF0A030, Paint = 0xD0304E, Wisp = 0x7AE0FF, WispDark = 0x3A7AF0; public FoxTail Tail; }
        static readonly Dictionary<string, FoxLook> Foxes = new Dictionary<string, FoxLook>
        {
            ["ninetails"] = new FoxLook(),
            ["emberfox"] = new FoxLook { Coat = Tones(0x4A0E1C, 0x801A22, 0xB42820, 0xDC4426, 0xFA763A, 0xFFBC78), Tip = Tones(0xC03A18, 0xF06C1C, 0xFFA028, 0xFFD04A, 0xFFF08C, 0xFFFFE0), Sock = 0x2A1018, Halo = 0xFF8030, Halo3 = 0xFFE060, Ear = 0x3A1420, Eye = 0xFFE060, Paint = 0xFFE890, Wisp = 0xFFC040, WispDark = 0xE04A1A },
            ["nightfox"] = new FoxLook { Coat = Tones(0x08060F, 0x120E22, 0x201A3A, 0x34295A, 0x54467E, 0x8E7CBC), Tip = Tones(0x3A1A8A, 0x6A30D0, 0x9A54F4, 0xC88AFF, 0xEAC8FF, 0xFFFFFF), Sock = 0x7A40D0, Halo = 0x8A50F0, Halo3 = 0xE0A0FF, Ear = 0x9A54F4, Eye = 0xF070FF, Paint = 0xD08AFF, Wisp = 0xC88AFF, WispDark = 0x6A30D0, Tail = FoxTail.Ribbon },
            ["frostfox"] = new FoxLook { Coat = Tones(0x2A5A8A, 0x4A8ABC, 0x7ABCE0, 0xB0E0F4, 0xE0F8FF, 0xFFFFFF), Tip = Tones(0x2A6AC0, 0x4A9AE8, 0x7ACCFF, 0xB4ECFF, 0xE8FEFF, 0xFFFFFF), Sock = 0x3A6AB0, Halo = 0x80D0FF, Halo3 = 0xD0F8FF, Ear = 0x5A9AD8, Eye = 0x30A0F0, Paint = 0x3A7AD8, Wisp = 0xB4ECFF, WispDark = 0x4A9AE8, Tail = FoxTail.Crystal },
            ["blossomfox"] = new FoxLook { Coat = Tones(0x8A4A6A, 0xC07A94, 0xE8A8B8, 0xF8CCD4, 0xFFE8EA, 0xFFFFFF), Tip = Tones(0xB83A70, 0xE0608E, 0xF88CAC, 0xFFB4C8, 0xFFDCE4, 0xFFFFFF), Sock = 0xD05A88, Halo = 0xFF9ABC, Halo3 = 0xFFD8A0, Ear = 0xE8608C, Eye = 0x60B080, Paint = 0xD03A70, Wisp = 0xFFB4C8, WispDark = 0xE0608E, Tail = FoxTail.Plume },
            ["jadefox"] = new FoxLook { Coat = Tones(0x0E4A4A, 0x1A7468, 0x34A288, 0x6CCCA4, 0xB0ECC8, 0xF0FFF0), Tip = Tones(0x8A6A1E, 0xC09830, 0xE8C450, 0xFBE488, 0xFFF8C4, 0xFFFFFF), Sock = 0xD8B048, Halo = 0x60E0A8, Halo3 = 0xE8FFB0, Ear = 0xE8C450, Eye = 0xFFD860, Paint = 0xF0D060, Wisp = 0xA0FFC8, WispDark = 0x2AA078, Tail = FoxTail.Ringed },
            ["goldfox"] = new FoxLook { Coat = Tones(0x7A4416, 0xB4761E, 0xE4A82E, 0xFCD254, 0xFFF098, 0xFFFFE8), Tip = Tones(0xA8A0B8, 0xD0CCDC, 0xEEECF4, 0xFFFFFF, 0xFFFFFF, 0xFFFFFF), Sock = 0xFFFFF0, Halo = 0xFFD860, Halo3 = 0xFFF8B0, Ear = 0xE07848, Eye = 0x4080E0, Paint = 0xC83A2A, Wisp = 0xFFF0A0, WispDark = 0xE8A020 }
        };
        static void NineTails(PixelCanvas c, int age, string gait, float t, FoxLook o)
        {
            var b = new Beast { Coat = o.Coat, Long = 25, LegF = 37, LegH = 38, ChestR = 11.5f, WaistR = 8.6f, HipR = 10, NeckX = 13, NeckY = -20, NeckR = 7, LimbF = 7.4f, LimbH = 11.5f, FootR = 4.4f, Hair = 0.2f };
            b.Marks = (f, x, y, l, tone) => y > -9 * f.K ? Ink.Mix(tone, Ink.Rgb(o.Sock), 0.72f * Math.Min(1, (y + 9 * f.K) / (5 * f.K))) : tone; // red stockings
            b.Behind = f =>
            {
                int tails = age == 0 ? 3 : 9; if (!f.Cub) Glow(c, f.Hip.X - 34 * f.K, f.Hip.Y - 28 * f.K, 52 * f.K, age == 3 ? o.Halo3 : o.Halo, age == 3 ? 0.34f : 0.2f);
                for (int n = 0; n < tails; n++)
                {
                    // The outer ones first, so that they open like a hand.
                    int i = n % 2 == 0 ? n / 2 : tails - 1 - n / 2; float q = tails == 1 ? 0.5f : i / (tails - 1f), sway = f.W(q * 0.8f) * 0.11f, a = (f.Run ? -0.18f + q * 0.95f : 0.06f + q * 1.62f) + sway, len = (f.Cub ? 25 : 62 + 10 * (float)Math.Sin(q * Math.PI)) * (f.Cub ? 1 : f.K);
                    float cx = (float)Math.Cos(a), sy = (float)Math.Sin(a), curl = (q - 0.35f) * 0.5f + f.W(q + 0.25f) * 0.12f; float bx = f.Hip.X - 3 * f.K, by = f.Hip.Y - 1 * f.K; float X(float u, float v) => bx - (cx * u - sy * v) * len; float Y(float u, float v) => by - (sy * u + cx * v) * len;
                    var p = Through(bx, by, X(0.33f, -0.10f), Y(0.33f, -0.10f), X(0.68f, 0.02f + curl * 0.2f), Y(0.68f, 0.02f + curl * 0.2f), X(1, 0.22f + curl * 0.5f), Y(1, 0.22f + curl * 0.5f)); float w = (f.Cub ? 8 : 14.5f) * (f.Cub ? 1 : f.K);
                    if (o.Tail == FoxTail.Ribbon) { p = Through(bx, by, X(0.3f, -0.12f), Y(0.3f, -0.12f), X(0.62f, 0.12f + curl * 0.3f), Y(0.62f, 0.12f + curl * 0.3f), X(0.95f, -0.06f + curl * 0.5f), Y(0.95f, -0.06f + curl * 0.5f), X(1.22f, 0.2f + curl * 0.6f), Y(1.22f, 0.2f + curl * 0.6f)); c.Swell(p, w * 0.3f, w * 0.52f, w * 0.6f, w * 0.5f, w * 0.34f, 1); }
                    else if (o.Tail == FoxTail.Crystal) { c.Swell(p, w * 0.34f, w * 0.62f, w * 0.7f, w * 0.6f, 1); for (int m = 0; m < 5; m++) { Vec2 g0 = p[(int)((0.45f + m * 0.12f) * (p.Count - 1))]; float g1 = (m % 2 == 0 ? 1 : -1) * w * 0.75f, g2 = w * 0.9f; c.Poly(g0.X + sy * 2, g0.Y - cx * 2, g0.X - cx * g2 + sy * g1, g0.Y - sy * g2 - cx * g1, g0.X - cx * 4, g0.Y - sy * 4); } }
                    else if (o.Tail == FoxTail.Plume) c.Swell(p, w * 0.3f, w * 0.62f, w * 1.0f, w * 1.5f, w * 1.1f);
                    else c.Swell(p, w * 0.34f, w * 0.8f, w * 1.08f, w * 0.9f, 1.5f);
                    int ox = (int)c.OriginX, oy = (int)c.OriginY; float dim = n < tails / 2 ? 0.12f : 0;
                    Round(c, dim > 0 ? Dim(o.Coat, dim, 0x6A3A7A) : o.Coat, 7, 0.22f, -cx, -sy, 0, (x, y, l, tone) =>
                    {
                        if (o.Tail == FoxTail.Ringed) { float w0 = ((bx - (x - ox)) * cx + (by - (y - oy)) * sy) / len + (Grain(x / 2 + i * 9, y / 2) - 0.5f) * 0.05f; return w0 > 0.3f && (int)(w0 * 9) % 2 == 1 ? o.Tip[Math.Max(0, Math.Min(5, (int)(l * 6)))] : tone; }
                        float u = ((bx - (x - ox)) * cx + (by - (y - oy)) * sy) / len, e = u * 1.02f + (Grain(x / 2 + i * 9, y / 2) - 0.5f) * 0.1f; if (e < 0.62f) return tone; uint hot = o.Tip[Math.Max(0, Math.Min(5, (int)((l * 0.55f + (e - 0.62f) * 1.0f) * 6)))]; return Ink.Mix(tone, hot, Math.Min(1, (e - 0.62f) * 6));
                    });
                }
            };
            b.Over = f => { float x = f.Chest.X, y = f.Chest.Y, k = f.K; for (int i = 0; i < 5; i++) c.Swell(Through(x - 4 * k + i * 1.8f * k, y - 11 * k + i * 1.4f * k, x + (1 + i * 1.5f) * k, y - 3 * k + i * k, x + (1 + i * 2f) * k - f.Wind * 5, y + (6 + i % 2 * 4) * k), 5 * k, 5 * k, 1.4f); Round(c, o.Coat, 6, 0.3f, 0.2f, 1, 0.08f); };
            b.Head = f =>
            {
                float k = f.HeadK, x = f.Head.X, y = f.Head.Y;
                foreach (int m in new[] { 0, 1 }) { float u = x - 6 * k + m * 6 * k; c.Poly(u - 4 * k, y - 4 * k, u - 5.5f * k - f.Wind * 3, y - 21 * k, u + 1 * k, y - 15 * k, u + 5 * k, y - 4 * k); Round(c, m == 0 ? Dim(o.Coat, 0.2f) : o.Coat, 4, 0.1f); if (m == 1) c.Poly(u - 2 * k, y - 6 * k, u - 4 * k - f.Wind * 3, y - 17 * k, u + 2 * k, y - 7 * k).Within().Fill(o.Ear); }
                c.Oval(x - 1 * k, y, 9 * k, 8 * k).Swell(Through(x + 2 * k, y + 1.5f * k, x + 9 * k, y + 3.4f * k, x + (f.Cub ? 12 : 17) * k, y + 5 * k), 11 * k, 8 * k, 2.6f * k); c.Poly(x - 9 * k, y, x - 13 * k - f.Wind * 3, y + 8 * k, x - 3 * k, y + 8 * k); Round(c, o.Coat, 7, 0.1f, 1, 0.3f, 0.06f);
                float nose = x + (f.Cub ? 12.5f : 17.5f) * k; c.Oval(nose, y + 4.6f * k, 1.6f, 1.4f).Fill(0x3A1A30); c.Stroke(1, 1, nose - 1, y + 7 * k, x + 7 * k, y + 7.4f * k).Within().Fill(0xA07898);
                Gaze(c, x + 4 * k, y + 0.5f * k, age == 3 ? 0xFFD050 : o.Eye, f.Cub); // painted lids and a flame on the brow
                c.Stroke(1, 1, x + 6 * k, y - 1.6f * k, x + 1 * k, y - 3.2f * k).Within().Fill(o.Paint); c.Stroke(1, 1, x + 1 * k, y + 2 * k, x - 3 * k, y + 3.6f * k).Within().Fill(o.Paint); if (!f.Cub) { c.Stroke(2, 1, x - 1 * k, y - 4.4f * k, x - 3 * k, y - 8 * k).Within().Fill(o.Paint); c.Dot(x + 1 * k, y - 6 * k, Ink.Rgb(o.Paint)); c.Dot(x - 4 * k, y - 5 * k, Ink.Rgb(o.Paint)); }
            };
            Frame z = Quad(c, b, age, gait, t);
            if (age >= 1) for (int i = 0; i < (age == 3 ? 5 : 3); i++) { float a = (t + i / (age == 3 ? 5f : 3f)) * 6.283f, x = z.Hip.X + 6 + (float)Math.Cos(a) * 46 * z.K, y = z.Hip.Y - 34 * z.K + (float)Math.Sin(a) * 15 * z.K; Glow(c, x, y, 9, o.Wisp, 0.6f); if (o.Tail == FoxTail.Plume) { c.Oval(x, y, 2.4f, 1.6f).Fill(o.Wisp); c.Dot(x + 1, y - 1, 0xFFFFFFFF); } else if (o.Tail == FoxTail.Crystal) { c.Poly(x, y - 5, x + 2.4f, y, x, y + 5, x - 2.4f, y).Fill(o.Wisp); c.Dot(x, y - 1, 0xFFFFFFFF); } else Tongue(c, x, y + 3, -2, -9, 5, Wave(t, i * 0.3f, 2) * 2, o.WispDark, o.Wisp, 0xF4FFFF); }
        }

        // ---- the unicorn that treads on clouds ----

        static readonly uint[] JadeHide = Tones(0x123A4A, 0x1A5A62, 0x248078, 0x3AA88C, 0x74D0A4, 0xC4F0C8), GoldHide = Tones(0x7A3A1E, 0xB0642A, 0xDC9438, 0xF6C050, 0xFFE288, 0xFFF8D0), Fire = Tones(0x8A1E2A, 0xC83A2A, 0xF0682C, 0xFF9C3A, 0xFFD060, 0xFFF6B8), Horn = Tones(0x6A4A3A, 0xA07A4A, 0xD0AC68, 0xF0D898, 0xFFF4D0);
        static void Antlers(PixelCanvas c, float x, float y, float k, float wind)
        {
            foreach (int m in new[] { 0, 1 }) { float u = x + m * 3.4f * k; uint[] t = m == 0 ? Dim(Horn, 0.25f) : Horn; c.Swell(Through(u, y, u - 5 * k, y - 9 * k, u - 12 * k - wind * 3, y - 17 * k, u - 13 * k - wind * 4, y - 26 * k), 4 * k, 3 * k, 1.2f).Swell(Through(u - 4 * k, y - 8 * k, u + 1 * k, y - 14 * k, u + 1 * k, y - 20 * k), 2.6f * k, 1).Swell(Through(u - 9 * k, y - 14 * k, u - 17 * k, y - 17 * k, u - 21 * k - wind * 3, y - 16 * k), 2.4f * k, 1); Round(c, t, 2.4f, 0, 1, 0, 0.05f); }
        }
        static void Cloudlet(PixelCanvas c, float x, float y, float s, int rgb = 0xEAF4FF) { Ramp r = Ramp.Of(rgb); foreach (var (u, v, q) in new[] { (-5f, 0f, 3f), (5f, 0f, 3f), (0f, -1.5f, 4.4f) }) c.Oval(x + u * s, y + v * s, q * s, q * 0.62f * s); c.Shade(r, 0.9f); }
        static uint Scales(int x, int y, uint tone, uint edge, float k = 0.45f) { int row = y / 4; int u = x + row % 2 * 3; return ((u % 6 + 6) % 6 == 0 || (y % 4 + 4) % 4 == 3 && (u % 6 + 6) % 6 is 1 or 5) ? Ink.Mix(tone, edge, k) : tone; }
        static void Unicorn(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = JadeHide, Long = 28, LegF = 43, LegH = 44, ChestR = 15, WaistR = 11, HipR = 12.5f, NeckX = 17, NeckY = -27, NeckR = 8, LimbF = 9, LimbH = 14, FootR = 5, Hoofs = true, FootInk = 0xC8923A, Hair = 0.05f };
            b.Marks = (f, x, y, l, tone) =>
            {
                float under = f.Chest.Y + 8 * f.K; if (!f.Limb && y > under && y < under + 14 * f.K && x > f.Hip.X && x < f.Chest.X + 9 * f.K && y < f.Hip.Y + 17 * f.K) return GoldHide[Math.Max(0, Math.Min(5, (int)(l * 6)))];
                return y > -11 * f.K && y < -7 * f.K ? GoldHide[Math.Max(1, Math.Min(5, (int)(l * 6)))] : f.Cub ? tone : Scales(x + 900, y + 900, tone, 0xFF0E3444);
            };
            void FlameHair(Frame f, List<Vec2> root, int count, float len, float spread)
            {
                for (int i = 0; i < count; i++) { float q = i / (count - 1f); Vec2 p = root[(int)(q * (root.Count - 1))]; float w = (f.Cub ? 5 : 8.5f) * f.K; Tongue(c, p.X, p.Y, -(len * (0.75f + 0.35f * Grain(i, 3)) + f.Wind * 9) * f.K, (-len * 0.5f * (1 - q * spread) + f.Wind * 6) * f.K, w, f.W(i * 0.23f) * 3.4f * f.K, 0xD8482C, 0xFF9A36, 0xFFE888); }
            }
            b.Behind = f =>
            {
                if (!f.Cub) Glow(c, 0, f.Hip.Y, 62 * f.K, age == 3 ? 0xFFE080 : 0x7AF0C0, age == 3 ? 0.34f : 0.18f);
                float x = f.Hip.X - 9 * f.K, y = f.Hip.Y - 3 * f.K, s = f.W(0) * 5 * f.K, k = f.K; var p = Through(x + 5 * k, y, x - 9 * k, y + 3 * k - f.Wind * 9, x - 19 * k, y + 12 * k + s - f.Wind * 14, x - 26 * k - f.Wind * 8, y + 7 * k + s - f.Wind * 12); c.Swell(p, 6 * k, 4 * k, 4 * k); Round(c, JadeHide, 3, 0); Vec2 e = p[p.Count - 1];
                for (int i = 0; i < 5; i++) Tongue(c, e.X + 3 * k, e.Y, (-19 + i * 2) * k, (-13 + i * 7) * k, 8 * k, f.W(i * 0.2f) * 3 * k, 0xD8482C, 0xFF9A36, 0xFFE888);
            };
            b.Over = f =>
            {
                float k = f.K; // plates along the back, fire down the neck and at the joints
                for (int i = 0; i < 7; i++) { float q = i / 6f, x = f.Hip.X + (f.Chest.X - f.Hip.X) * q, y = f.Hip.Y + (f.Chest.Y - f.Hip.Y) * q - (12.5f - 3 * (float)Math.Sin(q * Math.PI)) * k; if (!f.Cub) { c.Poly(x - 3 * k, y + 2 * k, x - 4 * k, y - 4 * k, x + 3 * k, y + 2 * k); Round(c, GoldHide, 2, 0, 1, 0, 0.1f); } }
                FlameHair(f, Through(f.Chest.X - 8 * k, f.Chest.Y - 12 * k, (f.Neck.X + f.Head.X) / 2 - 8 * k, (f.Neck.Y + f.Head.Y) / 2 - 3 * k, f.Head.X - 7 * f.HeadK, f.Head.Y - 7 * f.HeadK), f.Cub ? 5 : 9, 17, 0.5f);
                if (!f.Cub) { Tongue(c, f.Chest.X - 4 * k, f.Chest.Y + 7 * k, -15 * k, -7 * k, 7 * k, f.W(0.2f) * 3, 0xD8482C, 0xFF9A36, 0xFFE888); Tongue(c, f.Hip.X + 2 * k, f.Hip.Y + 6 * k, -15 * k, -6 * k, 7 * k, f.W(0.6f) * 3, 0xD8482C, 0xFF9A36, 0xFFE888); }
            };
            b.Head = f =>
            {
                float k = f.HeadK, x = f.Head.X, y = f.Head.Y; if (f.Cub) { foreach (int m in new[] { 0, 1 }) c.Swell(Through(x - 2 * k + m * 3, y - 5 * k, x - 5 * k + m * 3, y - 12 * k), 3.4f * k, 2).Fill(m == 0 ? 0xC09A58 : 0xF0D898); } else Antlers(c, x - 2 * k, y - 5 * k, k * 0.95f, f.Wind);
                c.Poly(x - 7 * k, y - 2 * k, x - 19 * k - f.Wind * 3, y - 5 * k, x - 9 * k, y + 5 * k); Round(c, JadeHide, 3, 0);
                c.Oval(x - 1 * k, y, 8.5f * k, 8 * k).Swell(Through(x + 1 * k, y + 1 * k, x + 9 * k, y + 1.5f * k, x + 17 * k, y + 4 * k), 14 * k, 9.5f * k, 8 * k); Round(c, JadeHide, 6, 0.04f, 1, 0, 0.05f); c.Oval(x + 17 * k, y + 1 * k, 3.4f * k, 2.6f * k); Round(c, JadeHide, 2.4f, 0, 1, 0, 0.16f); c.Dot(x + 18 * k, y + 1.4f * k, 0xFF0E2A34);
                c.Swell(Through(x + 3 * k, y + 8 * k, x + 10 * k, y + 8.6f * k, x + 17 * k, y + 8 * k), 5 * k, 4 * k, 3 * k); Round(c, GoldHide, 3, 0); c.Stroke(1, 1, x + 5 * k, y + 6.4f * k, x + 19 * k, y + 6.4f * k).Within().Fill(0x3A1A1E); c.Dot(x + 13 * k, y + 6.4f * k, 0xFFFFFFFF); c.Dot(x + 16 * k, y + 7 * k, 0xFFFFFFFF);
                for (int i = 0; i < 4; i++) Tongue(c, x + (1 - i * 2) * k, y + (7 + i) * k, (-3 - f.Wind * 8) * k, 11 * k, 4.4f * k, f.W(i * 0.2f) * 2, 0xD8482C, 0xFF9A36, 0xFFE888); c.Swell(Through(x + 1 * k, y - 4 * k, x + 6 * k, y - 5 * k, x + 10 * k, y - 2.4f * k), 2.6f * k, 2.4f * k, 1).Fill(0xFFC050); Gaze(c, x + 5 * k, y - 0.6f * k, 0xFF5030, f.Cub, true);
                if (!f.Cub) foreach (float o in new[] { 0f, 3f }) c.Swell(Through(x + 17 * k, y + 3 * k, x + 24 * k, y + (6 + o) * k, x + 21 * k - f.Wind * 14, y + (13 + o) * k + f.W(o * 0.1f) * 2), 1.4f, 1).Fill(0xFFD870);
            };
            Frame z = Quad(c, b, age, gait, t);
            if (!z.Cub) for (int i = 0; i < 4; i++) Cloudlet(c, (i < 2 ? z.Chest.X - 1 : z.Hip.X) + (i % 2 == 0 ? 10 : -8) + Wave(t, i * 0.25f) * 3 - (z.Run ? 10 : 0), 1 + i % 2, 0.95f);
        }

        // ---- the white tiger of the west ----

        static readonly uint[] TigerCoat = Tones(0x4A5078, 0x8088AC, 0xB4BED2, 0xDCE4EE, 0xF6FAFC, 0xFFFFFF); const uint InkStripe = 0xFF242A48;
        static void WhiteTiger(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = TigerCoat, Long = 31, LegF = 35, LegH = 36, ChestR = 16.5f, WaistR = 12.5f, HipR = 13.5f, NeckX = 17, NeckY = -11, NeckR = 11, LimbF = 12, LimbH = 16, FootR = 7, Hair = 0.12f };
            b.Marks = (f, x, y, l, tone) =>
            {
                float k = f.K, d = y > f.Hip.Y + 15 * k ? (y + x * 0.12f) / (6.6f * k) : (x + (y - f.Hip.Y) * 0.42f + 1.8f * k * (float)Math.Sin(y * 0.21f / k + x * 0.05f)) / (9.4f * k), s = Math.Abs(d - (float)Math.Round(d)); float high = (y - f.Hip.Y) / (14 * k), wide = y > f.Hip.Y + 15 * k ? 0.15f : (0.21f - 0.15f * Math.Max(0, high)) * (0.7f + 0.6f * Grain((int)Math.Round(d), 7)); if (y > -7 * k) return tone;
                return s < wide ? Ink.Mix(tone, InkStripe, 0.92f) : tone;
            };
            b.Behind = f =>
            {
                if (!f.Cub) Glow(c, 0, f.Hip.Y - 4, 62 * f.K, age == 3 ? 0x90C8FF : 0xB8D8FF, age == 3 ? 0.36f : 0.18f); float k = f.K, x = f.Hip.X - 10 * k, y = f.Hip.Y - 3 * k, s = f.W(0) * 6 * k; var p = Through(x + 6 * k, y, x - 11 * k, y + 5 * k - f.Wind * 10, x - 25 * k, y + 2 * k + s - f.Wind * 12, x - 32 * k, y - 14 * k + s, x - 26 * k, y - 25 * k + s); c.Swell(p, 8 * k, 7 * k, 7 * k, 7 * k, 5 * k); int n = 0; float ox = c.OriginX, oy = c.OriginY; Round(c, TigerCoat, 4, 0.1f, 1, 0, 0, (u, v, l, tone) => { int near = 0; float best = 1e9f; for (int i = 0; i < p.Count; i += 2) { float q = (p[i].X - u + ox) * (p[i].X - u + ox) + (p[i].Y - v + oy) * (p[i].Y - v + oy); if (q < best) { best = q; near = i; } } return near > p.Count - 6 || near % 9 < 4 && near > 5 ? Ink.Mix(tone, InkStripe, 0.92f) : tone; }); n++;
            };
            b.Over = f => { float x = f.Chest.X, y = f.Chest.Y, k = f.K; if (f.Cub) return; for (int i = 0; i < 6; i++) c.Swell(Through(x - 7 * k + i * 3.4f * k, y - 13 * k + i * 1.6f * k, x - 4 * k + i * 3 * k, y - 2 * k + i * k, x - (4 - i * 3) * k - f.Wind * 5, y + (6 + i % 2 * 4) * k), 6 * k, 6 * k, 1.5f); Round(c, TigerCoat, 7, 0.28f, 0.2f, 1, 0.05f); };
            b.Head = f =>
            {
                float k = f.HeadK, x = f.Head.X, y = f.Head.Y; foreach (int m in new[] { 0, 1 }) { float u = x - 9 * k + m * 10 * k; c.Oval(u, y - 9 * k, 4.6f * k, 4.6f * k); Round(c, m == 0 ? Dim(TigerCoat, 0.2f) : TigerCoat, 3, 0); c.Oval(u + 0.6f * k, y - 8.4f * k, 2.4f * k, 2.6f * k).Fill(0x3A3E60); }
                c.Oval(x - 1 * k, y, 12 * k, 11 * k).Oval(x + 9 * k, y + 5 * k, 7 * k, 5.6f * k); c.Poly(x - 11 * k, y - 1 * k, x - 15 * k, y + 10 * k, x - 3 * k, y + 12 * k); Round(c, TigerCoat, 8, 0.08f, 1, 0.2f, 0.06f);
                foreach (var p in new[] { new[] { -4f, -9f, 5f, -9f }, new[] { -3f, -6.6f, 4f, -6.6f }, new[] { -4f, -4.2f, 5f, -4.2f }, new[] { 0.5f, -9f, 0.5f, -4.2f } }) c.Stroke(1, 1, x + p[0] * k, y + p[1] * k, x + p[2] * k, y + p[3] * k).Within().Fill(InkStripe);
                foreach (var p in new[] { new[] { -11f, -2f, -4f, 0f }, new[] { -11f, 3f, -5f, 3.4f }, new[] { -10f, 7.6f, -4f, 6.6f } }) c.Swell(Through(x + p[0] * k, y + p[1] * k, x + p[2] * k, y + p[3] * k), 2.6f * k, 1).Within().Fill(InkStripe);
                c.Poly(x + 11 * k, y + 1.4f * k, x + 16.4f * k, y + 2 * k, x + 14 * k, y + 4.6f * k).Fill(0xE07A90); c.Stroke(1, 1, x + 14 * k, y + 5 * k, x + 13 * k, y + 7.6f * k, x + 6 * k, y + 8.6f * k).Within().Fill(0x3A3E60); if (f.Act) { c.Blob(x + 5 * k, y + 8 * k, x + 15 * k, y + 7 * k, x + 13 * k, y + 14 * k, x + 7 * k, y + 14 * k).Fill(0x8A2438); c.Dot(x + 13 * k, y + 8.6f * k, 0xFFFFFFFF); c.Dot(x + 13 * k, y + 9.6f * k, 0xFFFFFFFF); c.Dot(x + 9 * k, y + 13 * k, 0xFFFFFFFF); }
                Gaze(c, x + 5 * k, y - 0.6f * k, 0x50D8FF, f.Cub, true); if (!f.Cub) foreach (float o in new[] { 0f, 2f }) c.Stroke(1, 1, x + 12 * k, y + (5 + o) * k, x + 20 * k, y + (4 + o * 2) * k).Fill(0xF4F8FF);
            };
            Frame z = Quad(c, b, age, gait, t);
            if (!z.Cub) for (int i = 0; i < (age == 3 ? 5 : 3); i++) { float a = (t + i * 0.27f) % 1, x = 50 - a * 112, y = z.Hip.Y - 22 + i * 13 + Wave(t, i * 0.3f) * 4; c.Swell(Through(x + 16, y, x + 6, y - 3, x - 6, y + 1, x - 16, y - 2), 1, 2, 1).Fill((u, v, old) => old >> 24 == 0 ? 0xC0D8F0FFu : Ink.Mix(old, 0xFFD8F0FF, 0.35f)); }
        }

        // ---- the wolf that swallowed a moon ----

        static readonly uint[] NightCoat = Tones(0x121430, 0x20244C, 0x343C72, 0x50609E, 0x86A0D0, 0xCCE4FA), MoonFur = Tones(0x40508A, 0x6A80B8, 0x9AB4DC, 0xC4DCF2, 0xE8F6FF, 0xFFFFFF);
        static void MoonWolf(PixelCanvas c, int age, string gait, float t) => Wolf(c, age, gait, t, NightCoat, MoonFur, 0x8AF4FF, 0);
        static readonly uint[] AshCoat = Tones(0x0A0810, 0x161420, 0x262430, 0x3C3844, 0x5C5662, 0x928A90), AshFur = Tones(0x2A2632, 0x4A444E, 0x76707A, 0xA8A0A4, 0xDCD4D0, 0xFFFFFF), Coal = Tones(0x08060C, 0x120E18, 0x1E1824, 0x322632, 0x503840, 0x8A5A50), CoalFur = Tones(0x3A1018, 0x6A1C1E, 0xA83420, 0xE0622A, 0xFFA040, 0xFFE890), GreyCoat = Tones(0x3A3640, 0x5C5660, 0x807A80, 0xA49E9E, 0xC8C2BC, 0xE8E4DC), GreyFur = Tones(0x6A6468, 0x96908E, 0xBCB6B0, 0xDCD6CE, 0xF2EEE6, 0xFFFFFF);
        /// <summary>The binding that did not hold.</summary>
        static void Chain(PixelCanvas c, List<Vec2> p) { for (int i = 0; i + 3 < p.Count; i += 4) { Vec2 a = p[i], b = p[i + 3]; if (i / 4 % 2 == 0) { c.Oval((a.X + b.X) / 2, (a.Y + b.Y) / 2, 3.4f, 2.4f).Fill(0xE8C060); c.Oval((a.X + b.X) / 2, (a.Y + b.Y) / 2, 1.4f, 0.8f).Fill(0x4A3020); } else c.Stroke(2, 2, a.X, a.Y, b.X, b.Y).Fill(0xA87830); } }
        static void WolfHead(Frame f, uint[] coat, uint[] fur, int eye, int style)
        {
            PixelCanvas c = f.C;
            float k = f.HeadK, x = f.Head.X, y = f.Head.Y; foreach (int m in new[] { 0, 1 }) { float u = x - 6 * k + m * 6 * k; c.Poly(u - 4 * k, y - 4 * k, u - 3 * k - f.Wind * 4, y - 17 * k, u + 4.6f * k, y - 5 * k); Round(c, m == 0 ? Dim(coat, 0.3f) : coat, 3, 0.1f); if (m == 1) c.Poly(u - 1.6f * k, y - 6 * k, u - 2 * k - f.Wind * 3.4f, y - 13 * k, u + 2 * k, y - 6 * k).Within().Fill(0x6A80B8); }
            c.Oval(x - 1 * k, y, 9.6f * k, 8.6f * k).Swell(Through(x + 2 * k, y + 1 * k, x + 10 * k, y + 2.6f * k, x + (f.Cub ? 14 : 18) * k, y + 4 * k), 12 * k, 8 * k, 5 * k); c.Poly(x - 8 * k, y - 1 * k, x - 14 * k - f.Wind * 3, y + 9 * k, x - 1 * k, y + 10 * k); float oy = c.OriginY, ox2 = c.OriginX; Round(c, coat, 7, 0.16f, 1, 0.3f, 0.04f, (u, v, l, tone) => v - oy > y + 3 * k - (u - ox2 - x) * 0.05f ? fur[Math.Max(0, Math.Min(5, (int)(l * 5.6f)))] : tone);
            float nose = x + (f.Cub ? 14.5f : 18.5f) * k; c.Oval(nose, y + 2.8f * k, 2, 1.6f).Fill(0x0E1024); if (f.Act) { c.Poly(x + 6 * k, y + 6.4f * k, x + 18 * k, y + 5.6f * k, x + 14 * k, y + 12 * k, x + 7 * k, y + 10 * k).Fill(0x5A2050); foreach (float o in new[] { 9f, 13f, 16f }) c.Dot(x + o * k, y + 6.6f * k, 0xFFFFFFFF); } else c.Stroke(1, 1, nose - 1, y + 6 * k, x + 6 * k, y + 6.6f * k).Within().Fill(0x343C72);
            Gaze(c, x + 4.4f * k, y - 0.6f * k, eye, f.Cub, true); if (!f.Cub) Glow(c, x + 5 * k, y - 0.6f * k, 6, eye, 0.5f); if (style == 0) { c.Oval(x - 1 * k, y - 5.6f * k, 2.6f * k, 2.6f * k).Fill(0xF4FBFF); c.Oval(x + 0.4f * k, y - 6.2f * k, 2 * k, 2 * k).Fill(0x50609E); }
        }
        /// <summary>style 0 the moon, 1 the one with the broken chain, 2 three heads, 3 an ordinary one.</summary>
        static void Wolf(PixelCanvas c, int age, string gait, float t, uint[] coat, uint[] fur, int eye, int style)
        {
            var b = new Beast { Coat = coat, Long = 27, LegF = 40, LegH = 41, ChestR = 14, WaistR = 9.6f, HipR = 11, NeckX = 17, NeckY = -14, NeckR = 9, LimbF = 8.6f, LimbH = 13, FootR = 5.4f, Hair = 0.26f, Big = style is 1 or 2 ? 1.42f : style == 3 ? 0.66f : 1 };
            b.Marks = (f, x, y, l, tone) => y > -10 * f.K ? fur[Math.Max(0, Math.Min(5, (int)(l * 5.4f)))] : style == 0 && !f.Cub && Grain(x * 7, y * 5) > 0.988f ? 0xFFF4FCFF : style == 2 && Grain((x + y) / 5, (x - y) / 7) > 0.80f && Grain(x / 2, y / 2) > 0.45f ? CoalFur[3 + (int)(l * 2.4f) % 3] : tone;
            b.Behind = f =>
            {
                float k = f.K, x = f.Hip.X - 7 * k, y = f.Hip.Y - 4 * k; if (!f.Cub) { float mx = f.Hip.X + 22 * k, my = f.Hip.Y - 40 * k; Glow(c, 0, f.Hip.Y, 60 * k, 0x5A8AF0, age == 3 ? 0.34f : 0.2f); if (age == 3 && style == 0) { Glow(c, mx, my, 30, 0xE8F4FF, 0.5f); c.Oval(mx, my, 13, 13).Fill(0xF6FBFF); c.Oval(mx + 6, my - 3, 11, 11).Erase(); } }
                for (int i = 0; i < 4; i++) { float a = i * 5 * k, s = f.W(i * 0.13f) * 5 * k; c.Swell(Through(x + 7 * k, y + 1, x - 10 * k, y + (2 + i * 2) * k - f.Wind * 9, x - 25 * k, y + (8 + a / k) * k + s - f.Wind * 22, x - (39 - i * 3) * k, y + (3 + a / k * 1.3f) * k + s - f.Wind * 20), 6 * k, 12 * k, 11 * k, 1.5f); }
                float ox = c.OriginX, tip = x - 24 * k; Round(c, coat, 7, 0.3f, 1, 0.2f, 0, (u, v, l, tone) => { float q = (tip - (u - ox)) / (13 * k) + (Grain(u / 2, v / 2) - 0.5f) * 0.5f; return q < 0 ? tone : fur[Math.Max(0, Math.Min(5, (int)(l * 5.4f)))]; });
            };
            b.Over = f =>
            {
                float x = f.Chest.X, y = f.Chest.Y, k = f.K; int n = f.Cub ? 5 : 10; for (int i = 0; i < n; i++) { float q = i / (n - 1f), rx = x - 12 * k + (f.Head.X - 4 * f.HeadK - x + 12 * k) * q, ry = y - 12 * k + (f.Head.Y - 5 * f.HeadK - y + 12 * k) * q; c.Swell(Through(rx + 4 * k, ry + 5 * k, rx - 5 * k, ry - 2 * k, rx - (13 + 5 * Grain(i, 1)) * k - f.Wind * 5, ry + (-5 + 4 * f.W(i * 0.17f) * 0.5f) * k), 9 * k, 8 * k, 1.4f); }
                Round(c, coat, 7, 0.32f, 1, 0.4f, 0.04f);
                if (style == 2)
                {
                    // Two more of them on necks of their own.
                    Vec2 mid = f.Head; foreach (int m in new[] { 0, 1 }) { Vec2 to = m == 0 ? new Vec2(mid.X - 13 * k, mid.Y - 15 * k + f.W(0.3f) * 2) : new Vec2(mid.X + 3 * k, mid.Y + 17 * k + f.W(0.6f) * 2); c.Swell(Through(x - 4 * k, y - 4 * k, (x + to.X) / 2, (y + to.Y) / 2 - 2 * k, to.X - 3 * k, to.Y + 2 * k), 20 * k, 17 * k, 13 * k); Round(c, m == 0 ? Dim(coat, 0.25f) : coat, 7, 0.3f); f.Head = to; WolfHead(f, m == 0 ? Dim(coat, 0.2f) : coat, fur, eye, style); f.Head = mid; if (m == 0) { c.Swell(Through(x - 2 * k, y - 4 * k, (x + mid.X) / 2, (y + mid.Y) / 2, mid.X - 3 * k, mid.Y + 2 * k), 20 * k, 17 * k, 13 * k); Round(c, coat, 7, 0.3f); } }
                    for (int i = 0; i < 7; i++) Tongue(c, x - 16 * k + i * 3 * k, y - 11 * k, (-12 - f.Wind * 8) * k, -9 * k, 7 * k, f.W(i * 0.2f) * 3, 0xC83A20, 0xFF8A30, 0xFFE890);
                }
                for (int i = 0; i < 6; i++) c.Swell(Through(x - 3 * k + i * 2.4f * k, y - 9 * k + i * k, x + i * 2 * k, y, x + (i * 2 - 1) * k - f.Wind * 5, y + (9 + i % 2 * 4) * k), 5 * k, 5 * k, 1.4f); Round(c, fur, 6, 0.3f, 0.2f, 1);
            };
            b.Head = f =>
            {
                WolfHead(f, coat, fur, eye, style);
            };
            Frame z = Quad(c, b, age, gait, t);
            if (style == 1) { Vec2 n = z.Neck; float g = z.K; Chain(c, Through(n.X - 14 * g, n.Y - 5 * g, n.X - 3 * g, n.Y + 9 * g, n.X + 8 * g, n.Y + 4 * g)); Chain(c, Through(n.X - 3 * g, n.Y + 9 * g, n.X - 6 * g - z.Wind * 10, n.Y + 22 * g, n.X - 2 * g - z.Wind * 22, n.Y + 32 * g + Wave(t, 0) * 3)); }
            if (style == 0 && !z.Cub) for (int i = 0; i < 6; i++) { float a = (t + i / 6f) % 1; c.Dot(z.Hip.X - 20 + i * 15 + Wave(t, i * 0.4f) * 3, -8 - a * 60, Ink.Alpha(0xFFD0F0FF, 1 - a * 0.7f)); }
        }

        // ---- the azure dragon ----

        static readonly uint[] Azure = Tones(0x0E2450, 0x15447E, 0x1E70A8, 0x38A0C8, 0x7CD4DC, 0xD4FAF0), Belly2 = Tones(0x8A5A34, 0xC08C44, 0xE8BC60, 0xFBE096, 0xFFF6D0), ManeD = Tones(0x3A2A7A, 0x5A44B0, 0x8468DC, 0xB49CF6, 0xE4DAFF);
        sealed class DragonLook { public uint[] Hide = Azure, Belly = Belly2, Mane = ManeD; public int Halo = 0x60D8F0, Edge = 0x0C2A5A, Eye = 0xFFD040, Cloud = 0xDCEEFF; public int[] Fire = { 0x5A44B0, 0x9C80F0, 0xF0E8FF }; public bool Wings, Plumed; }
        static readonly Dictionary<string, DragonLook> Longs = new Dictionary<string, DragonLook>
        {
            ["azuredragon"] = new DragonLook(),
            ["golddragon"] = new DragonLook { Hide = Tones(0x5A2A0E, 0x8A4C12, 0xBC7C1A, 0xE6AC2C, 0xFCDA62, 0xFFF8C4), Belly = Tones(0xA03A2A, 0xD0583A, 0xF08858, 0xFFB890, 0xFFE0C4), Mane = Tones(0x7A1420, 0xB4242A, 0xE4483A, 0xFF7C54, 0xFFC09A), Halo = 0xFFE070, Edge = 0x7A3A0C, Eye = 0x40E0D0, Cloud = 0xFFF0C8, Fire = new[] { 0xC83A2A, 0xFFA040, 0xFFF8C0 } },
            ["whitedragon"] = new DragonLook { Hide = Tones(0x5A6090, 0x949EC4, 0xC8D0E6, 0xE8EEF8, 0xFCFEFF, 0xFFFFFF), Belly = Tones(0x8AB0D0, 0xB4D4EA, 0xD8EEFA, 0xF4FCFF, 0xFFFFFF), Mane = Tones(0x9A5A7A, 0xD08AA4, 0xF0B4C4, 0xFFD8E0, 0xFFF4F6), Halo = 0xE8F0FF, Edge = 0x8088B8, Eye = 0xF04A6A, Cloud = 0xFFFFFF, Fire = new[] { 0xD08AA4, 0xFFC8D8, 0xFFFFFF } },
            ["reddragon"] = new DragonLook { Hide = Tones(0x3A0818, 0x680E1E, 0x981820, 0xCA2A26, 0xF04E38, 0xFFA878), Belly = Tones(0x8A5A1E, 0xC88C2A, 0xF4C044, 0xFFE684, 0xFFFAD0), Mane = Tones(0xA83A10, 0xE8701C, 0xFFA42E, 0xFFD45C, 0xFFF8B8), Halo = 0xFF7A3A, Edge = 0x4A0A14, Eye = 0xFFF070, Cloud = 0xFFC8A0, Fire = new[] { 0xD8482C, 0xFF9A36, 0xFFE888 } },
            ["blackdragon"] = new DragonLook { Hide = Tones(0x050508, 0x0C0E16, 0x181B28, 0x2A2F40, 0x485068, 0x8E9AB4), Belly = Tones(0x3A1A5A, 0x5A2E8C, 0x8250C0, 0xB080EC, 0xE0C4FF), Mane = Tones(0x3A1A8A, 0x6A30D0, 0x9A54F4, 0xC88AFF, 0xF0D8FF), Halo = 0x8A60F0, Edge = 0x02020A, Eye = 0xFF50A0, Cloud = 0x8A88B0, Fire = new[] { 0x5A2AC0, 0xA868FF, 0xF4E0FF } },
            ["yinglong"] = new DragonLook { Hide = Tones(0x0E3A2E, 0x1A6A48, 0x329A5A, 0x6CC870, 0xB8EC9C, 0xF4FFDC), Belly = Tones(0x9A6A20, 0xD0982E, 0xF4C64C, 0xFFE88C, 0xFFFBD4), Mane = Tones(0x0E5A7A, 0x1E8CB0, 0x40BCD8, 0x8CE4F0, 0xDCFCFF), Halo = 0x90F0A0, Edge = 0x0C3A24, Eye = 0xFF9030, Cloud = 0xE4FFF0, Fire = new[] { 0x1E8CB0, 0x60DCE8, 0xF0FFFF }, Wings = true }
        };
        static void LongDragon(PixelCanvas c, int age, string gait, float t, DragonLook o)
        {
            bool cub = age == 0, run = gait == "run", act = gait == "act"; float k = cub ? 0.44f : age == 1 ? 1 : age == 2 ? 1.06f : 1.12f, hk = cub ? 0.68f : k, amp = (run ? 12 : 16) * k, base0 = (cub ? -24 : -50), wind = run ? 1 : 0.4f;
            // It swims through the air; the wave travels from the head to the tail.
            int N = 11; var p = new float[N * 2]; for (int i = 0; i < N; i++) { float q = i / (N - 1f); p[i * 2] = (46 - q * (run ? 136 : 118)) * k; p[i * 2 + 1] = base0 + Wave(-t, q * 1.35f + 0.1f) * amp * (0.35f + 0.9f * q) - (1 - q) * (act ? 14 : 5) * k - q * 9 * k; }
            var path = Through(p); Vec2 At(float q) => path[Math.Max(0, Math.Min(path.Count - 1, (int)(q * (path.Count - 1))))]; Vec2 Way(float q) => (At(Math.Min(1, q + 0.03f)) - At(Math.Max(0, q - 0.03f))).NormalizedOr(new Vec2(1, 0));
            if (!cub) Glow(c, -8, base0, 64 * k, age == 3 ? 0xFFE890 : o.Halo, age == 3 ? 0.34f : 0.2f);
            void Claw(float q, bool far, float shift) { if (o.Plumed) return; Vec2 a = At(q); float s = Wave(t, shift) * 4 * k, r = cub ? 0.6f : 1; uint[] tn = far ? Dim(o.Hide, 0.35f) : o.Hide; var l = Through(a.X, a.Y + 4 * k, a.X + 7 * k * r - wind * 6, a.Y + 14 * k, a.X - 3 * k - wind * 9 + s, a.Y + 22 * k, a.X + 2 * k - wind * 9 + s, a.Y + 27 * k); c.Swell(l, 11 * k, 7 * k, 4.4f * k, 4 * k); Round(c, tn, 4, 0); Vec2 e = l[l.Count - 1]; foreach (float z in new[] { -3f, 1f, 5f }) c.Swell(Through(e.X, e.Y, e.X + z * k, e.Y + 3 * k, e.X + (z + 1.6f) * k, e.Y + 6 * k), 2.4f * k, 1).Fill(far ? 0xB08A50 : 0xFFE8A0); if (!cub && !far) Tongue(c, a.X - 3 * k, a.Y + 5 * k, -13 * k, -3 * k, 6 * k, s * 0.5f, o.Fire[0], o.Fire[1], o.Fire[2]); }
            if (o.Wings) { Vec2 r = At(0.26f); FeatherWing(c, r.X + 5 * k, r.Y - 5 * k, k * (cub ? 1.2f : 1), act ? 0.95f : 0.35f + Wave(t, 0) * 0.6f, true, o.Mane, o.Belly, cub ? 30 : 74); }
            Claw(0.24f, true, 0.1f); Claw(0.66f, true, 0.6f);
            // Tail like a flame.
            Vec2 end = At(1), ew = Way(1); for (int i = 0; i < 5; i++) c.Swell(Through(end.X - ew.X * 6 * k, end.Y - ew.Y * 6 * k, end.X + (ew.X * 9) * k, end.Y + (ew.Y * 9 + (i - 2) * 3) * k, end.X + (ew.X * 21 - 2) * k, end.Y + (ew.Y * 21 + (i - 2) * 8 + Wave(t, i * 0.15f) * 3) * k), 5 * k, 6 * k, 1.2f); Round(c, o.Mane, 4, 0.2f);
            // The fin along the back.
            for (float q = 0.06f; q < 0.97f; q += cub ? 0.075f : 0.042f) { Vec2 a = At(q), w = Way(q); float nx = w.Y, ny = -w.X; if (ny > 0) { nx = -nx; ny = -ny; } float r = (9 - q * 5) * k; c.Swell(Through(a.X + nx * r * 0.7f, a.Y + ny * r * 0.7f, a.X + nx * (r + 6 * k) + w.X * 5 * k, a.Y + ny * (r + 6 * k) + w.Y * 5 * k), 5.4f * k, 1.2f); } Round(c, o.Mane, 3, 0.1f, 1, 0, 0.1f);
            c.Swell(path, 15 * k, 19 * k, 20 * k, 18 * k, 14 * k, 9 * k, 4.5f * k); float ox = c.OriginX, oy = c.OriginY; Round(c, o.Hide, 8 * (cub ? 0.7f : 1), 0.03f, 1, 0, 0.02f, (x, y, l, tone) => { float best = 1e9f; int near = 0; for (int i = 0; i < path.Count; i += 2) { float u = path[i].X - x + ox, v = path[i].Y - y + oy, d = u * u + v * v; if (d < best) { best = d; near = i; } } float q = near / (path.Count - 1f), thick = Along(new[] { 15f, 19, 20, 18, 14, 9, 4.5f }, q) * k * 0.5f, side = (y - oy - path[near].Y) / thick; if (side > 0.42f) return near % 5 == 0 ? o.Belly[1] : o.Belly[Math.Max(0, Math.Min(4, (int)(l * 5.4f)))]; return cub ? tone : Scales(near * 2 + 60, (int)((side + 2) * 9), tone, Ink.Rgb(o.Edge), 0.5f); });
            Claw(0.17f, false, 0); Claw(0.60f, false, 0.5f);
            if (o.Wings) { Vec2 r = At(0.26f); FeatherWing(c, r.X, r.Y - 3 * k, k * (cub ? 1.2f : 1), act ? 0.95f : 0.35f + Wave(t, 0) * 0.6f, false, o.Mane, o.Belly, cub ? 32 : 80); }
            // Mane, antlers, head.
            Vec2 n0 = At(0); float hx = n0.X + 14 * hk, hy = n0.Y - 17 * hk; c.Swell(Through(n0.X - 6 * k, n0.Y + 1, n0.X + 5 * hk, n0.Y - 6 * hk, hx - 3 * hk, hy + 2 * hk), 16 * k, 15 * hk, 13 * hk); Round(c, o.Hide, 7, 0.03f);
            for (int i = 0; i < (cub ? 6 : 11); i++) { float q = i / (cub ? 5f : 10f), rx = hx - 5 * hk - q * 11 * hk, ry = hy - 7 * hk + q * 21 * hk; c.Swell(Through(rx + 5 * hk, ry, rx - 7 * hk, ry - 3 * hk, rx - (17 + 7 * Grain(i, 2)) * hk - wind * 9, ry + (-7 + 6 * q) * hk + Wave(t, i * 0.13f) * 3 * hk), 7 * hk, 7 * hk, 1.3f); } Round(c, o.Mane, 6, 0.3f, 1, 0.2f);
            if (o.Plumed) for (int i = 0; i < 9; i++) { float a = 0.35f + i * 0.34f + Wave(t, i * 0.1f) * 0.05f, l = (cub ? 13 : 25) * hk * (i % 2 == 0 ? 1 : 0.8f), fx = hx - 5 * hk, fy = hy + 1 * hk; c.Swell(Through(fx, fy, fx - (float)Math.Sin(a) * l * 0.6f + 2 * hk, fy - (float)Math.Cos(a) * l * 0.7f, fx - (float)Math.Sin(a) * l, fy - (float)Math.Cos(a) * l), 5 * hk, 7 * hk, 3 * hk); Round(c, i % 3 == 0 ? o.Belly : i % 3 == 1 ? o.Mane : o.Hide, 3, 0.14f, 1, 0, 0.04f); }
            else if (cub) foreach (int m in new[] { 0, 1 }) c.Swell(Through(hx - 3 * hk + m * 4, hy - 6 * hk, hx - 7 * hk + m * 4, hy - 13 * hk), 3.4f * hk, 2).Fill(m == 0 ? 0xC09A58 : 0xF0D898); else Antlers(c, hx - 3 * hk, hy - 6 * hk, hk * 1.05f, wind);
            c.Oval(hx - 1 * hk, hy, 9 * hk, 8 * hk).Swell(Through(hx + 1 * hk, hy + 0.5f * hk, hx + 10 * hk, hy + 0.5f * hk, hx + (cub ? 15 : 21) * hk, hy + 2.6f * hk), 14 * hk, 9 * hk, 8 * hk); Round(c, o.Hide, 6, 0.03f, 1, 0, 0.06f); float sn = hx + (cub ? 15 : 21) * hk; c.Oval(sn, hy - 0.4f * hk, 3.6f * hk, 3 * hk); Round(c, o.Hide, 2.6f, 0, 1, 0, 0.18f); c.Dot(sn + 1, hy + 0.4f, 0xFF0A1C40);
            c.Swell(Through(hx + 2 * hk, hy + 8 * hk, hx + 10 * hk, hy + (act ? 12 : 8.4f) * hk, sn - 2 * hk, hy + (act ? 13 : 7.8f) * hk), 6 * hk, 4.4f * hk, 3 * hk); Round(c, o.Belly, 3, 0); c.Stroke(1, 1, hx + 5 * hk, hy + 6 * hk, sn + 1, hy + 6 * hk).Within().Fill(0x3A1430); foreach (float z in new[] { 10f, 14f, 18f }) if (!cub) { c.Dot(hx + z * hk, hy + 6.6f * hk, 0xFFFFFFFF); c.Dot(hx + z * hk, hy + 7.6f * hk, 0xFFFFFFFF); }
            c.Swell(Through(hx, hy - 4 * hk, hx + 6 * hk, hy - 5.4f * hk, hx + 11 * hk, hy - 2.6f * hk), 3 * hk, 2.6f * hk, 1).Fill(o.Fire[1]); Gaze(c, hx + 5.6f * hk, hy - 0.8f * hk, o.Eye, cub, true); foreach (float z in new[] { 0f, 1f }) c.Swell(Through(sn - 1, hy + 2 * hk, sn + 9 * hk, hy + (3 + z * 5) * hk, sn + (7 - z * 6) * hk - wind * 18, hy + (13 + z * 6) * hk + Wave(t, z * 0.3f) * 4 * hk, sn - (4 + z * 8) * hk - wind * 26, hy + (12 + z * 9) * hk + Wave(t, 0.4f + z * 0.3f) * 4 * hk), 2 * hk, 1.6f * hk, 1).Fill(0xFFE090);
            if (!cub) { for (int i = 0; i < 5; i++) Cloudlet(c, -58 + i * 27 + Wave(t, i * 0.2f) * 4, base0 + 34 * k + i % 2 * 5, 0.9f + i % 3 * 0.2f, o.Cloud); float px = sn + 15, py = hy + 9 + Wave(t, 0) * 3; if (age >= 2) { Glow(c, px, py, 13, 0xFFF0A0, 0.8f); c.Oval(px, py, 4.4f, 4.4f).Fill(0xFFE070); c.Oval(px - 1, py - 1, 2.4f, 2.4f).Fill(0xFFFFF0); } }
            else Cloudlet(c, -4, 0, 1);
        }

        // ---- dragons of the other end of the world: four legs, wings of skin, and a hoard ----

        static readonly uint[] Moss9 = Tones(0x122418, 0x22442A, 0x3C6E3C, 0x649C50, 0x9CCB70, 0xDCF4A8), MossSkin = Tones(0x4A1A20, 0x7A2C2C, 0xB04A3A, 0xDC7A50, 0xF8B47C), Rime = Tones(0x1C3462, 0x305E98, 0x5490C8, 0x8CC4E8, 0xCCEEFA, 0xFFFFFF), RimeSkin = Tones(0x3A3A8A, 0x5C60C0, 0x8C94E8, 0xC0C8FF, 0xF0F4FF);
        static void SkinWing(PixelCanvas c, float x, float y, float k, float lift, bool far, uint[] bone, uint[] skin, float reach)
        {
            if (far) { bone = Dim(bone, 0.3f); skin = Dim(skin, 0.3f); x += 7 * k; }
            float ea = lift + 0.75f; Vec2 elbow = new Vec2(x - (float)Math.Cos(ea) * reach * 0.36f * k, y - (float)Math.Sin(ea) * reach * 0.42f * k), wrist = new Vec2(elbow.X + (0.10f - lift * 0.1f) * reach * k, elbow.Y - (0.30f + lift * 0.16f) * reach * k);
            var tips = new Vec2[5]; for (int i = 0; i < 5; i++) { float a = lift * 0.95f + 0.62f - i * 0.46f, l = reach * (1 - i * 0.09f) * k; tips[i] = new Vec2(wrist.X - (float)Math.Cos(a) * l, wrist.Y - (float)Math.Sin(a) * l * 0.92f); }
            var edge = new List<float> { x, y, elbow.X, elbow.Y, wrist.X, wrist.Y }; for (int i = 0; i < 5; i++) { edge.Add(tips[i].X); edge.Add(tips[i].Y); if (i < 4) { edge.Add((tips[i].X + tips[i + 1].X) * 0.5f * 0.72f + wrist.X * 0.28f); edge.Add((tips[i].Y + tips[i + 1].Y) * 0.5f * 0.72f + wrist.Y * 0.28f); } } edge.Add(x - 13 * k); edge.Add(y + 9 * k);
            c.Poly(edge.ToArray()); float ox = c.OriginX, oy = c.OriginY; Round(c, skin, 10, 0.06f, 1, 0.3f, 0, (u, v, l, tone) => { float dx = u - ox - wrist.X, dy = v - oy - wrist.Y, d = (float)Math.Sqrt(dx * dx + dy * dy) / (reach * k); return skin[Math.Max(0, Math.Min(4, (int)((l * 0.55f + 0.45f - d * 0.3f) * 5 + (Grain(u / 2, v / 2) - 0.5f) * 0.4f)))]; });
            for (int i = 0; i < 5; i++) c.Swell(Through(wrist.X, wrist.Y, (wrist.X + tips[i].X) / 2, (wrist.Y + tips[i].Y) / 2 - 3 * k, tips[i].X, tips[i].Y), 3.6f * k, 2.4f * k, 1); Round(c, bone, 2, 0, 1, 0, 0.05f);
            c.Swell(Through(x + 3 * k, y + 3 * k, elbow.X, elbow.Y, wrist.X, wrist.Y), 10 * k, 6 * k, 4.4f * k); Round(c, bone, 4, 0.05f); c.Swell(Through(wrist.X, wrist.Y, wrist.X + 5 * k, wrist.Y - 7 * k), 3.4f * k, 1).Fill(0xF0E0C0);
        }
        static void Drake(PixelCanvas c, int age, string gait, float t, uint[] hide, uint[] skin, int[] fire, int eye, int halo, bool crystals)
        {
            var b = new Beast { Coat = hide, Long = 29, LegF = 33, LegH = 35, ChestR = 17, WaistR = 12.5f, HipR = 14.5f, NeckX = 25, NeckY = -31, NeckR = 8.4f, LimbF = 11.5f, LimbH = 17, FootR = 7, Hair = 0.04f, FootInk = 0xF4E4C0 };
            b.Marks = (f, x, y, l, tone) => { float under = f.Chest.Y + 7 * f.K; if (!f.Limb && y > under && y < under + 16 * f.K && x > f.Hip.X && x < f.Chest.X + 11 * f.K && y < f.Hip.Y + 17 * f.K) return y % 4 == 0 ? skin[1] : skin[Math.Max(0, Math.Min(4, (int)(l * 5.4f)))]; return f.Cub ? tone : Scales(x + 900, y + 900, tone, hide[0], 0.42f); };
            void Spine(Vec2 a, float r, float lean) { if (crystals) { c.Poly(a.X - r * 0.4f, a.Y + 1, a.X - r * (0.5f + lean), a.Y - r * 1.7f, a.X + r * 0.45f, a.Y + 1); Round(c, RimeSkin, 2.4f, 0, 1, 0, 0.1f); } else { c.Poly(a.X - r * 0.6f, a.Y + 1, a.X - r * (0.7f + lean), a.Y - r * 1.25f, a.X + r * 0.5f, a.Y + 1); Round(c, skin, 2.4f, 0, 1, 0, 0.05f); } }
            b.Behind = f =>
            {
                float k = f.K, x = f.Hip.X - 10 * k, y = f.Hip.Y - 1 * k, s = f.W(0) * 6 * k; if (!f.Cub) Glow(c, 0, f.Hip.Y, 60 * k, halo, 0.2f); SkinWing(c, f.Chest.X - 6 * k, f.Chest.Y - 11 * k, k, f.Run ? 0.25f + f.W(0) * 0.75f : f.Act ? 0.9f + f.W(0) * 0.1f : 0.40f + f.W(0) * 0.04f, true, hide, skin, f.Cub ? 42 : 62);
                var p = Through(x + 9 * k, y, x - 14 * k, y + 5 * k - f.Wind * 5, x - 34 * k, y + 15 * k + s * 0.6f - f.Wind * 16, x - 56 * k, y + 9 * k + s - f.Wind * 14, x - 68 * k, y - 3 * k + s * 1.4f - f.Wind * 12); if (f.Cub) p = Through(x + 5 * k, y, x - 13 * k, y + 5 * k, x - 27 * k, y + 1 * k + s); c.Swell(p, 20 * k, 13 * k, 8 * k, 5 * k, 3 * k); Round(c, hide, 7, 0.04f, 1, 0, 0, (u, v, l, tone) => f.Cub ? tone : Scales(u, v, tone, hide[0], 0.42f));
                for (int i = 1; i < 7; i++) { Vec2 a = p[Math.Min(p.Count - 1, i * p.Count / 8)]; Spine(new Vec2(a.X, a.Y - (6.4f - i * 0.6f) * k), (5.4f - i * 0.4f) * k, 0.4f); } Vec2 e = p[p.Count - 1]; if (crystals) { foreach (float a in new[] { -5f, 0f, 5f }) c.Poly(e.X + 4 * k, e.Y - 2 * k, e.X - 13 * k, e.Y + (a - 3) * 1.4f * k, e.X + 4 * k, e.Y + 2 * k); Round(c, RimeSkin, 3, 0, 1, 0, 0.08f); } else { c.Poly(e.X + 5 * k, e.Y, e.X - 1 * k, e.Y - 8 * k, e.X - 15 * k, e.Y - 3 * k, e.X - 2 * k, e.Y + 7 * k); Round(c, skin, 4, 0); }
            };
            b.Over = f =>
            {
                float k = f.K; for (int i = 0; i < 6; i++) { float q = i / 5f; Spine(new Vec2(f.Hip.X + (f.Chest.X - f.Hip.X) * q - 2 * k, f.Hip.Y + (f.Chest.Y - f.Hip.Y) * q - (12.5f + q * 2) * k), 6 * k, 0.35f); } for (int i = 0; i < 6; i++) { float q = i / 5f; Vec2 a = new Vec2(f.Chest.X + (f.Head.X - f.Chest.X) * q - (12 - 5 * q) * k, f.Chest.Y + (f.Head.Y - f.Chest.Y) * q - (12 - 7 * q) * k); Spine(a, 5.4f * k, 0.9f); }
                for (int i = 0; i < 5; i++) { float q = i / 4f; c.Swell(Through(f.Chest.X + (9 + q * 6) * k, f.Chest.Y - (-3 + q * 17) * k, f.Chest.X + (16 + q * 6) * k, f.Chest.Y - (-2 + q * 17) * k), 6 * k, 5 * k); } c.Within(); Round(c, skin, 4, 0, 1, 0, 0.06f);
                SkinWing(c, f.Chest.X - 12 * k, f.Chest.Y - 9 * k, k, f.Run ? 0.25f + f.W(0) * 0.75f : f.Act ? 0.9f + f.W(0) * 0.1f : 0.40f + f.W(0) * 0.04f, false, hide, skin, f.Cub ? 44 : 68);
            };
            b.Head = f =>
            {
                float k = f.HeadK * (f.Cub ? 0.9f : 1), x = f.Head.X, y = f.Head.Y; int horn = 0; foreach (int m in new[] { 0, 1 }) { float u = x - 5 * k + m * 4 * k; c.Swell(Through(u, y - 5 * k, u - 8 * k, y - 11 * k, u - 17 * k, y - 12 * k, u - (f.Cub ? 12 : 24) * k - f.Wind * 2, y - (f.Cub ? 12 : 19) * k), 5.4f * k, 4.4f * k, 3 * k, 1); Round(c, crystals ? RimeSkin : m == 0 ? Dim(Horn, 0.3f) : Horn, 3, 0, 1, 0, 0.05f); horn++; }
                foreach (float a in new[] { 0f, 1f }) c.Poly(x - 5 * k, y + (1 + a * 4) * k, x - (15 - a * 3) * k - f.Wind * 2, y + (0 + a * 8) * k, x - 3 * k, y + (5 + a * 4) * k); Round(c, skin, 3, 0);
                float gape = f.Act ? 6 : 0; c.Swell(Through(x + 1 * k, y + 6 * k, x + 10 * k, y + (8 + gape) * k, x + 18 * k, y + (7.4f + gape * 1.3f) * k), 7 * k, 5 * k, 3 * k); Round(c, hide, 3, 0, 1, 0, -0.05f); if (f.Act) { c.Poly(x + 5 * k, y + 5 * k, x + 20 * k, y + 6 * k, x + 16 * k, y + 13 * k).Fill(0x4A1020); foreach (float a in new[] { 11f, 15f, 18f }) c.Poly(x + (a - 1) * k, y + 13 * k, x + (a + 1) * k, y + 13 * k, x + a * k, y + 9 * k).Fill(0xFFFFFF); }
                c.Oval(x - 1 * k, y, 9 * k, 7.6f * k).Swell(Through(x + 1 * k, y - 0.5f * k, x + 10 * k, y + 1 * k, x + (f.Cub ? 14 : 21) * k, y + 3 * k), 14 * k, 10 * k, 7 * k); Round(c, hide, 6, 0.03f, 1, 0, 0.06f); float sn = x + (f.Cub ? 14 : 21) * k; c.Poly(sn - 3 * k, y, sn + 1 * k, y - 5 * k, sn + 2 * k, y + 1 * k); Round(c, crystals ? RimeSkin : Horn, 2, 0); c.Dot(sn + 1 * k, y + 2 * k, 0xFF140A14);
                c.Stroke(1, 1, x + 5 * k, y + 5.6f * k, sn + 1, y + 6 * k).Within().Fill(0x2A1018); if (!f.Cub) foreach (float a in new[] { 9f, 13f, 17f }) c.Poly(x + (a - 1) * k, y + 5.6f * k, x + (a + 1) * k, y + 5.6f * k, x + a * k, y + 8.6f * k).Fill(0xFFFFFF); c.Swell(Through(x, y - 3.4f * k, x + 6 * k, y - 4.6f * k, x + 11 * k, y - 2 * k), 3 * k, 2.6f * k, 1); Round(c, hide, 2, 0, 1, 0, 0.2f); Gaze(c, x + 5 * k, y - 0.6f * k, eye, f.Cub, true); if (!f.Cub) Glow(c, x + 6 * k, y, 6, eye, 0.5f);
                if (f.Act) for (int i = 0; i < 4; i++) Tongue(c, sn - 1 * k + i * 3, y + 9 * k, (13 + i * 3) * k, (-3 + i * 3) * k, 7 * k, f.W(i * 0.2f) * 4, fire[0], fire[1], fire[2]);
            };
            Quad(c, b, age, gait, t);
        }

        // ---- the phoenix ----

        static readonly uint[] Crimson = Tones(0x5A1232, 0x94203A, 0xD03A36, 0xF26A34, 0xFFA648, 0xFFE28C), Sun = Tones(0xA04A1E, 0xDC8428, 0xF8B43C, 0xFFDA68, 0xFFF4B4, 0xFFFFF0);
        static void Phoenix(PixelCanvas c, int age, string gait, float t)
        {
            bool cub = age == 0, fly = gait == "run", act = gait == "act", walk = gait == "walk"; float k = cub ? 0.5f : age == 1 ? 1 : age == 2 ? 1.06f : 1.12f, hk = cub ? 1.05f : k, beat = Wave(t, 0), y0 = cub ? -15 : fly ? -54 - beat * 5 : -45 + (walk ? Math.Abs(beat) * -1.5f : beat * 0.6f), wind = fly ? 1 : 0.2f;
            if (!cub) Glow(c, -12, y0 + 4, 68 * k, age == 3 ? 0xFFF0A0 : 0xFF9040, age == 3 ? 0.42f : 0.26f);
            // Long feathers with an eye at the end of each.
            int trails = cub ? 3 : 7; for (int i = 0; i < trails; i++)
            {
                float q = i / (trails - 1f), s = Wave(t, q * 0.5f) * (fly ? 7 : 4) * k, len = (cub ? 18 : 78 + 12 * (float)Math.Sin(q * Math.PI)) * k * (cub ? 1.5f : 1), a = fly ? -0.16f + q * 0.52f : -0.42f + q * 0.92f, cx = (float)Math.Cos(a), sy = -(float)Math.Sin(a), bx = -13 * k, by = y0 + 3 * k; var p = Through(bx, by, bx - cx * len * 0.35f, by + sy * len * 0.35f - 7 * k, bx - cx * len * 0.72f, by + sy * len * 0.72f + s, bx - cx * len, by + sy * len + s * 1.4f + 8 * k);
                c.Swell(p, 7 * k, 6 * k, 5 * k, 5 * k); Round(c, i % 2 == 0 ? Crimson : Sun, 3.4f, 0.2f, 1, 0.2f, i % 2 == 0 ? 0.04f : -0.06f); if (cub) continue; Vec2 e = p[p.Count - 1]; for (int m = 0; m < 3; m++) Tongue(c, e.X + 4 * k, e.Y, (-13 - m) * k, (m - 1) * 7 * k, 8 * k, s * 0.3f, 0xD03A36, 0xFF9A3A, 0xFFE890); c.Oval(e.X, e.Y, 4.4f * k, 4.4f * k).Fill(0xFFE070); c.Oval(e.X, e.Y, 3 * k, 3 * k).Fill(0x1E8A9A); c.Oval(e.X, e.Y, 1.4f * k, 1.4f * k).Fill(0x142050);
            }
            void Wing(bool far)
            {
                uint[] a = far ? Dim(Crimson, 0.28f) : Crimson, g = far ? Dim(Sun, 0.28f) : Sun; bool open = fly || act; float sx = (far ? 7 : 1) * k, syy = y0 - 5 * k;
                if (!open) { for (int i = 4; i >= 0; i--) { c.Swell(Through(sx + 6 * k, syy + 1 * k, sx - 9 * k, syy + (2 + i * 2.4f) * k, sx - (25 - i * 2.6f) * k, syy + (8 + i * 3) * k), 9 * k, 8 * k, 2); Round(c, i % 2 == 0 ? g : a, 4, 0.16f, 1, 0.4f); } c.Swell(Through(sx + 9 * k, syy + 2 * k, sx - 2 * k, syy + 4 * k, sx - 13 * k, syy + 8 * k), 12 * k, 12 * k, 4 * k); Round(c, a, 5, 0.3f, 1, 0.4f, 0.06f); return; }
                FeatherWing(c, sx, syy, cub ? 0.5f : k, act ? 0.95f + beat * 0.12f : 0.3f + beat * 0.8f, false, a, g, cub ? 56 : 82);
            }
            Wing(true);
            if (!fly) foreach (int m in new[] { 0, 1 }) { float dx = walk ? (m == 0 ? beat : -beat) * 7 * k : m * 4 * k, up = walk ? Math.Max(0, m == 0 ? Wave(t, 0.25f) : -Wave(t, 0.25f)) * 6 * k : 0, x = (m == 0 ? 3 : -3) * k; c.Swell(Through(x, y0 + 9 * k, x + 2 * k + dx * 0.4f, y0 * 0.45f, x + dx, -1 - up), 9 * k, 4 * k, 2.6f * k); Round(c, m == 0 ? Dim(Sun, 0.3f) : Sun, 3, 0); foreach (float o in new[] { -4f, 3f, 7f }) c.Swell(Through(x + dx, -2 - up, x + dx + o * k, 1 - up), 2, 1).Fill(m == 0 ? 0xA87030 : 0xF0B040); }
            float hx = (cub ? 9 : fly ? 34 : 21) * k, hy = y0 - (cub ? 13 : fly ? 17 : 33) * k; c.Swell(Through(-15 * k, y0 + 4 * k, -3 * k, y0 + 3 * k, 9 * k, y0 - 1 * k, 14 * k, y0 - 13 * k, hx - 2 * hk, hy + 3 * hk), 10 * k, 27 * k, 25 * k, 12 * k, 9 * hk); float oy = c.OriginY; Round(c, Crimson, 9, 0.24f, 0.6f, 1, 0.04f, (x, y, l, tone) => { float q = (y - oy - y0 + 3 * k) / (9 * k) + (Grain(x / 2, y / 3) - 0.5f) * 0.7f; return q < 0 ? tone : Ink.Mix(tone, Sun[Math.Max(0, Math.Min(5, (int)(l * 6)))], Math.Min(1, q)); });
            for (int i = 0; i < (cub ? 2 : 5); i++) { var p = Through(hx - 2 * hk, hy - 4 * hk, hx - (6 + i * 2) * hk, hy - (12 - i * 2) * hk, hx - (13 + i * 3) * hk - wind * 9, hy - (15 - i * 4) * hk + Wave(t, i * 0.2f) * 2.4f); c.Swell(p, 2.6f * hk, 2 * hk, 1).Fill(0xF26A34); Vec2 e = p[p.Count - 1]; c.Oval(e.X, e.Y, 2.4f * hk, 2.4f * hk).Fill(0xFFE070); c.Dot(e.X, e.Y, 0xFF1E8A9A); }
            c.Oval(hx, hy, 6.4f * hk, 6 * hk); Round(c, Crimson, 5, 0.1f, 1, 0, 0.12f); c.Swell(Through(hx + 4 * hk, hy, hx + 10 * hk, hy + 0.6f * hk, hx + 13 * hk, hy + 4 * hk), 5.4f * hk, 3.6f * hk, 1.2f); Round(c, Sun, 2.4f, 0, 1, 0, 0.05f); c.Oval(hx + 2.4f * hk, hy + 0.4f * hk, 3.4f * hk, 2.4f * hk).Within().Fill(0xFFE28C); Gaze(c, hx + 2 * hk, hy, 0x30D0E8, cub);
            Wing(false);
            if (!cub) for (int i = 0; i < (age == 3 ? 9 : 5); i++) { float a = (t + i * 0.21f) % 1; float x = -70 + i * 17 + Wave(t, i * 0.3f) * 4, y = y0 + 26 - a * 62; c.Oval(x, y, a < 0.5f ? 1.6f : 0.9f, a < 0.5f ? 2 : 0.9f).Fill(a < 0.4f ? 0xFFF0A0 : a < 0.7f ? 0xFF9A3A : 0xD8482C); }
        }

        // ---- wings for whoever has them ----

        static void FeatherWing(PixelCanvas c, float x, float y, float k, float lift, bool far, uint[] big, uint[] small, float reach = 66, bool folded = false)
        {
            if (far) { big = Dim(big, 0.28f); small = Dim(small, 0.28f); }
            if (folded) { for (int i = 5; i >= 0; i--) { c.Swell(Through(x + 5 * k, y + i * 1.3f * k, x - 12 * k, y + (1 + i * 2.4f) * k, x - (38 - i * 4) * k, y + (-6 + i * 5) * k), 8 * k, 9 * k, 2); Round(c, big, 4, 0.14f, 1, 0.2f, i % 2 == 0 ? 0.04f : -0.05f); } c.Swell(Through(x + 9 * k, y + 3 * k, x - 3 * k, y + 1 * k, x - 16 * k, y + 1 * k), 13 * k, 13 * k, 5 * k); Round(c, small, 5, 0.3f, 1, 0.2f, 0.05f); return; }
            for (int row = 0; row < 2; row++)
            {
                int n = row == 0 ? 10 : 8; for (int i = 0; i < n; i++) { float q = i / (n - 1f), an = lift + 0.55f - q * 1.35f, l = reach * k * (row == 0 ? 1 : 0.62f) * (1 - 0.42f * q) * (0.95f + 0.1f * Grain(i, row)), ex = x - (float)Math.Cos(an) * l * (far ? 0.72f : 0.88f), ey = y - (float)Math.Sin(an) * l; c.Swell(Through(x, y, (x + ex) / 2 + 2 * k, (y + ey) / 2 - 9 * k * (1 - q), ex, ey), 7 * k, 10 * k, 8 * k, 1.5f); Round(c, row == 0 ? big : small, 4, 0.14f, (float)Math.Cos(an), (float)Math.Sin(an), i % 2 == 0 ? 0.03f : -0.07f); }
            }
            float al = lift + 0.5f; c.Swell(Through(x + 5 * k, y + 3 * k, x - (float)Math.Cos(al) * reach * k * 0.28f, y - (float)Math.Sin(al) * reach * k * 0.34f - 3 * k, x - (float)Math.Cos(al) * reach * k * 0.6f, y - (float)Math.Sin(al) * reach * k * 0.66f), 13 * k, 12 * k, 5 * k); Round(c, small, 5, 0.28f, 1, 0.4f, 0.08f);
        }
        static float Beat(Frame f) => f.Run ? 0.35f + f.W(0) * 0.85f : f.Act ? 0.95f + f.W(0) * 0.12f : 0;

        // ---- horses of other skies ----

        static readonly uint[] Pearl9 = Tones(0x5A6A9A, 0x92A4CC, 0xC2D0E8, 0xE4ECF6, 0xFAFCFF, 0xFFFFFF), GoldHair = Tones(0x8A5A24, 0xC08A34, 0xE8BC50, 0xFFE084, 0xFFF4C0, 0xFFFFFF), Storm = Tones(0x1E2436, 0x343E58, 0x54607E, 0x7E8CA8, 0xB0BCD0, 0xE4ECF4), Rune = Tones(0x1A3A8A, 0x2E6AD0, 0x4AA0F4, 0x84D4FF, 0xD0F6FF, 0xFFFFFF);
        static void Horse9(PixelCanvas c, int age, string gait, float t, uint[] coat, uint[] hair, bool wings)
        {
            var b = new Beast { Coat = coat, Long = wings ? 29 : 32, LegF = 46, LegH = 47, ChestR = 15.5f, WaistR = 12, HipR = 14, NeckX = 21, NeckY = -30, NeckR = 9, LimbF = 9.5f, LimbH = 15.5f, FootR = 5.6f, Hoofs = true, FootInk = wings ? 0xD8A040 : 0x3A66B0, Hair = 0.05f, Eight = !wings };
            void Hair(Frame f, List<Vec2> root, int n, float len) { for (int i = 0; i < n; i++) { float q = i / (n - 1f); Vec2 p = root[(int)(q * (root.Count - 1))]; float s = f.W(i * 0.14f) * 3 * f.K; c.Swell(Through(p.X + 2 * f.K, p.Y - 1, p.X - 7 * f.K - f.Wind * 5, p.Y + 1 * f.K, p.X - (12 + f.Wind * 16) * f.K, p.Y + (len * 0.55f - f.Wind * 9) * f.K + s, p.X - (13 + f.Wind * 24) * f.K, p.Y + (len - f.Wind * 14) * f.K + s), 5 * f.K, 7 * f.K, 5 * f.K, 1.2f); } Round(c, hair, 5, 0.3f, 0.5f, 1, 0.04f); }
            b.Marks = (f, x, y, l, tone) => { if (y > -14 * f.K && !wings) return Rune[Math.Max(0, Math.Min(5, (int)(l * 5.6f)))]; if (y > -9 * f.K) return hair[Math.Max(0, Math.Min(5, (int)(l * 5.6f)))]; return tone; };
            b.Behind = f => { float k = f.K, x = f.Hip.X - 10 * k, y = f.Hip.Y - 6 * k; if (wings) FeatherWing(c, f.Chest.X - 4 * k, f.Chest.Y - 8 * k, k, Beat(f), true, coat, hair, 66, !f.Run && !f.Act); Hair(f, Through(x + 5 * k, y - 1 * k, x, y + 1 * k, x - 1 * k, y + 5 * k), 7, 38); };
            b.Over = f =>
            {
                float k = f.K; Hair(f, Through(f.Chest.X - 8 * k, f.Chest.Y - 13 * k, (f.Neck.X + f.Head.X) / 2 - 9 * k, (f.Neck.Y + f.Head.Y) / 2 - 4 * k, f.Head.X - 6 * f.HeadK, f.Head.Y - 8 * f.HeadK), f.Cub ? 6 : 11, 21);
                if (!wings && !f.Cub) { foreach (var (u, v, w) in new[] { (-20f, -2f, 0), (-9f, 1f, 1), (3f, -1f, 2), (14f, 2f, 0) }) { float x = u * k, y = (f.Hip.Y + f.Chest.Y) / 2 + v * k; if (w == 0) c.Stroke(1, 1, x, y - 5 * k, x, y + 5 * k).Stroke(1, 1, x, y - 5 * k, x + 4 * k, y - 1 * k, x, y + 1 * k); else if (w == 1) c.Stroke(1, 1, x - 3 * k, y + 4 * k, x, y - 5 * k, x + 3 * k, y + 4 * k).Stroke(1, 1, x - 2 * k, y, x + 2 * k, y); else c.Stroke(1, 1, x, y - 5 * k, x, y + 5 * k).Stroke(1, 1, x - 3 * k, y - 3 * k, x + 3 * k, y + 3 * k); c.Within().Fill(0xA0F0FF); } for (int i = 0; i < 3; i++) { float a = (t + i / 3f) % 1, x = (-34 + i * 30) * k; c.Stroke(1, 1, x, -6 - a * 6, x - 5, -14 - a * 6, x - 1, -17 - a * 6, x - 6, -26 - a * 6).Fill(0xC0F4FF); } }
                if (wings) FeatherWing(c, f.Chest.X - 9 * k, f.Chest.Y - 6 * k, k, Beat(f), false, coat, hair, 72, !f.Run && !f.Act);
            };
            b.Head = f =>
            {
                float k = f.HeadK, x = f.Head.X, y = f.Head.Y; foreach (int m in new[] { 0, 1 }) { c.Poly(x + (-6 + m * 4) * k, y - 4 * k, x + (-5 + m * 4) * k - f.Wind * 3, y - 15 * k, x + m * 4 * k, y - 4 * k); Round(c, m == 0 ? Dim(coat, 0.25f) : coat, 2, 0); }
                c.Oval(x - 1 * k, y, 8 * k, 8.4f * k).Swell(Through(x, y, x + 9 * k, y + 5.6f * k, x + (f.Cub ? 13 : 18) * k, y + 11 * k), 15 * k, 11 * k, 9 * k); Round(c, coat, 7, 0.04f, 1, 0.6f, 0.05f); float sx = x + (f.Cub ? 14 : 19) * k; c.Dot(sx + 1, y + 10 * k, 0xFF2A2840); c.Stroke(1, 1, sx - 1, y + 14 * k, sx - 5 * k, y + 13 * k).Within().Fill(0x4A4A68); Gaze(c, x + 3 * k, y - 0.4f * k, wings ? 0x50A0F0 : 0x9AF0FF, f.Cub); c.Swell(Through(x - 4 * k, y - 8 * k, x + 2 * k, y - 7 * k, x + 6 * k, y - 1 * k), 5 * k, 5 * k, 1.4f); Round(c, hair, 3, 0.2f);
                if (!f.Cub && wings) { c.Stroke(2, 2, x + 7 * k, y - 4 * k, x + 5 * k, y + 11 * k).Within().Fill(0xE8B040); c.Dot(x + 8 * k, y - 3 * k, 0xFF50C0F0); }
            };
            Quad(c, b, age, gait, t);
        }
        static void Pegasus(PixelCanvas c, int age, string gait, float t) => Horse9(c, age, gait, t, Pearl9, GoldHair, true);
        static void Sleipnir(PixelCanvas c, int age, string gait, float t) => Horse9(c, age, gait, t, Storm, Rune, false);

        // ---- the lion with an eagle's head ----

        static readonly uint[] Lion = Tones(0x5A2E1E, 0x8E5228, 0xC08038, 0xE4AC58, 0xF8D490, 0xFFF2C8), Eagle = Tones(0x3A2430, 0x5E3A38, 0x8A5C48, 0xB88A62, 0xE4C090, 0xFFF0D0), WhiteCap = Tones(0x7A6A72, 0xB0A09C, 0xDCD0C4, 0xF4ECE0, 0xFFFCF4, 0xFFFFFF);
        static void Griffin(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = Lion, Long = 28, LegF = 37, LegH = 39, ChestR = 15.5f, WaistR = 11, HipR = 13, NeckX = 12, NeckY = -23, NeckR = 9, LimbF = 9.5f, LimbH = 15, FootR = 6.4f, Hair = 0.1f, Talons = true };
            b.Marks = (f, x, y, l, tone) => x > f.Chest.X - (16 + 5 * Grain(y / 3, 5)) * f.K && y < f.Chest.Y + 17 * f.K ? Eagle[Math.Max(0, Math.Min(5, (int)(l * 6)))] : tone;
            b.Behind = f => { float k = f.K, x = f.Hip.X - 9 * k, y = f.Hip.Y - 3 * k, s = f.W(0) * 5 * k; FeatherWing(c, f.Chest.X - 4 * k, f.Chest.Y - 8 * k, k, Beat(f), true, Eagle, Lion, 74, !f.Run && !f.Act); var p = Through(x + 5 * k, y, x - 11 * k, y + 6 * k - f.Wind * 9, x - 23 * k, y + s - f.Wind * 9, x - 28 * k, y - 13 * k + s); c.Swell(p, 6 * k, 4.4f * k, 4 * k); Round(c, Lion, 3, 0.1f); Vec2 e = p[p.Count - 1]; for (int i = 0; i < 4; i++) c.Swell(Through(e.X + 2 * k, e.Y + 4 * k, e.X + (i * 3 - 6) * k, e.Y - 4 * k, e.X + (i * 5 - 9) * k, e.Y - (11 - i) * k), 5 * k, 6 * k, 1.4f); Round(c, Eagle, 4, 0.2f); };
            b.Over = f => { float x = f.Chest.X, y = f.Chest.Y, k = f.K; for (int row = 3; row >= 0; row--) for (int i = 0; i < 4; i++) { float q = row / 3f, u = (f.Head.X - 5 * f.HeadK) + (x - 6 * k - f.Head.X + 5 * f.HeadK) * q + i * 5 * k, v = (f.Head.Y + 6 * f.HeadK) + (y - 2 * k - f.Head.Y - 6 * f.HeadK) * q + i * 1.6f * k; c.Swell(Through(u, v - 4 * k, u - 2 * k, v + 2 * k, u - 5 * k - f.Wind * 3, v + 8 * k), 6 * k, 6 * k, 1.5f); Round(c, row < 2 ? WhiteCap : Eagle, 3, 0.1f, 0.3f, 1, 0.04f); } FeatherWing(c, x - 9 * k, y - 7 * k, k, Beat(f), false, Eagle, Lion, 82, !f.Run && !f.Act); };
            b.Head = f =>
            {
                float k = f.HeadK, x = f.Head.X, y = f.Head.Y; for (int i = 0; i < 4; i++) c.Swell(Through(x - 2 * k, y - 4 * k, x - (8 + i * 2) * k, y - (9 - i * 3) * k, x - (14 + i) * k - f.Wind * 5, y - (12 - i * 6) * k), 6 * k, 5 * k, 1.3f); Round(c, WhiteCap, 5, 0.2f);
                c.Oval(x, y, 9.6f * k, 9 * k); Round(c, WhiteCap, 7, 0.1f, 1, 0, 0.05f); c.Swell(Through(x + 6 * k, y - 0.5f * k, x + 14 * k, y - 0.5f * k, x + 19 * k, y + 4 * k, x + 18 * k, y + 9 * k), 9.4f * k, 8 * k, 5 * k, 1.4f); Round(c, Sun, 4, 0, 1, 0, 0.02f); c.Swell(Through(x + 5 * k, y + 5 * k, x + (f.Act ? 11 : 13) * k, y + (f.Act ? 9 : 5.6f) * k), 4 * k, 2 * k); Round(c, Sun, 2, 0, 1, 0, -0.12f); c.Dot(x + 12 * k, y - 1.4f * k, 0xFF6A3A1A); c.Swell(Through(x - 1 * k, y - 4.4f * k, x + 5 * k, y - 4 * k, x + 9 * k, y - 2 * k), 3 * k, 2.4f * k, 1).Fill(0x8A5C48); Gaze(c, x + 3 * k, y - 0.6f * k, 0xFFB020, f.Cub, true);
            };
            Quad(c, b, age, gait, t);
        }

        // ---- the fish that becomes a bird ----

        static readonly uint[] Deep = Tones(0x0C1440, 0x142660, 0x1E4488, 0x3074B0, 0x64B4D4, 0xC0F0F4), Mist = Tones(0x5A78B4, 0x86A8D8, 0xB4D0F0, 0xD8ECFC, 0xF4FCFF, 0xFFFFFF);
        static void Kunpeng(PixelCanvas c, int age, string gait, float t)
        {
            bool cub = age == 0, run = gait == "run", act = gait == "act"; float k = cub ? 0.44f : age == 1 ? 1 : age == 2 ? 1.06f : 1.12f, y0 = (cub ? -24 : -58) + Wave(t, 0.25f) * 2.4f, beat = Wave(t, 0), lift = act ? 0.95f + beat * 0.1f : (run ? 0.35f : 0.42f) + beat * (run ? 0.8f : 0.32f), sw = Wave(t, 0.4f) * 6 * k; if (act) c.Set(0, 0, 10);
            FeatherWing(c, 12 * k, y0 - 9 * k, k, lift, true, Deep, Mist, cub ? 50 : 84);
            // Tail: half fin, half feathers.
            for (int i = 0; i < 6; i++) { float q = i / 5f; c.Swell(Through(-44 * k, y0 + 2 * k + sw * 0.4f, -62 * k, y0 + (-12 + q * 26) * k + sw, -(92 - 8 * Math.Abs(q - 0.5f) * 2) * k, y0 + (-32 + q * 62) * k + sw * 1.5f), 8 * k, 10 * k, 1.5f); Round(c, i % 2 == 0 ? Mist : Deep, 5, 0.14f, 1, 0.2f); }
            c.Swell(Through(-54 * k, y0 + 3 * k + sw * 0.5f, -32 * k, y0 + 1 * k, -4 * k, y0, 26 * k, y0 + 1 * k, 47 * k, y0 + 4 * k), 9 * k, 24 * k, 40 * k, 38 * k, 17 * k); float oy = c.OriginY, ox = c.OriginX;
            Round(c, Deep, 15 * (cub ? 0.5f : 1), 0.05f, 1, 0, 0.02f, (x, y, l, tone) => { float v = (y - oy - y0) / k, u = (x - ox) / k; if (v > 5 + (u > 20 ? 0 : (20 - u) * 0.06f)) return ((int)Math.Round(v * 0.9f + u * 0.05f)) % 3 == 0 && u > -26 ? Mist[1] : Mist[Math.Max(0, Math.Min(5, (int)(l * 6)))]; if (Grain(x * 3, y * 5) > 0.975f) return 0xFFF0FCFF; return v < -10 && Math.Abs(((u * 0.13f + v * 0.05f) % 1 + 1) % 1 - 0.5f) < 0.12f ? Ink.Mix(tone, Deep[5], 0.5f) : tone; });
            for (int i = 0; i < 6; i++) { float u = (22 - i * 12) * k; c.Swell(Through(u, y0 - (19 - i * i * 0.5f) * k, u - 7 * k, y0 - (26 - i * i * 0.6f) * k, u - 14 * k - (run ? 5 : 0), y0 - (27 - i * i * 0.8f) * k), 5 * k, 5 * k, 1.2f); } Round(c, Mist, 3, 0.1f, 1, 0, 0.02f);
            c.Stroke(1, 1, 30 * k, y0 + 9 * k, 42 * k, y0 + 10 * k, 53 * k, y0 + 6 * k).Within().Fill(0x142660); float hk = cub ? 0.9f : k; Gaze(c, 37 * k, y0 + 1 * k, 0xFFE070, cub); if (!cub) { c.Swell(Through(31 * k, y0 - 5 * k, 39 * k, y0 - 5 * k, 46 * k, y0 - 1 * k), 2, 2, 1).Within().Fill(0xC0F0F4); c.Stroke(1, 1, 22 * k, y0 - 13 * k, 18 * k, y0, 23 * k, y0 + 12 * k).Within().Fill(0x0C1440); } foreach (float o in new[] { 0f, 1f }) c.Swell(Through(51 * k, y0 + 5 * k, 60 * k, y0 + (8 + o * 4) * k, 57 * k - (run ? 14 : 0), y0 + (18 + o * 5) * k + Wave(t, o * 0.3f) * 3), 2 * k, 1).Fill(0xB4D0F0);
            FeatherWing(c, 7 * k, y0 - 4 * k, k, lift, false, Deep, Mist, cub ? 54 : 96); c.Reset();
            if (!cub) for (int i = 0; i < 6; i++) Cloudlet(c, -66 + i * 25 + Wave(t, i * 0.17f) * 5, -10 + i % 2 * 6, 1 + i % 3 * 0.25f, 0xDCEEFF);
        }

        // ---- those that keep things ----

        static readonly uint[] Venom = Tones(0x122A24, 0x1E4A34, 0x347044, 0x5C9C50, 0x9CCC64, 0xE4F6A0), VenomB = Tones(0x5A4A2A, 0x94803C, 0xC8B45C, 0xECDC90, 0xFFF8D0), Bronze9 = Tones(0x1C1620, 0x362A28, 0x5A4230, 0x82603A, 0xAE8850, 0xE4C484), Verdigris = Tones(0x123A3A, 0x1E6258, 0x36907C, 0x68BC9C, 0xB0E4C4, 0xF0FFE8);
        static void Hydra(PixelCanvas c, int age, string gait, float t)
        {
            bool act = gait == "act", run = gait == "run"; float k = 1.2f; for (int i = 0; i < 1; i++) { float s = Wave(t, 0) * 5; var p = Through(-26 * k, -20 * k, -50 * k, -10 * k, -76 * k, -5 * k + s * 0.3f, -96 * k, -13 * k + s, -90 * k, -26 * k + s); c.Swell(p, 30 * k, 22 * k, 13 * k, 7 * k, 2); Round(c, Venom, 9, 0.03f, 1, 0, 0, (x, y, l, tone) => Scales(x, y, tone, 0xFF10241E)); }
            void Neck(int i, int n, bool far)
            {
                float q = n == 1 ? 0.5f : i / (n - 1f), s = Wave(t, i * 0.17f) * 5, a = 1.95f - q * 1.75f + Wave(t, i * 0.31f) * 0.05f, l = (80 - 16 * Math.Abs(q - 0.4f)) * k * (far ? 0.94f : 1), hx = 8 * k + (float)Math.Cos(a) * l + (act ? 12 : 0), hy = -30 * k - (float)Math.Sin(a) * l * 0.92f + s; uint[] skin = far ? Dim(Venom, 0.3f) : Venom, bel = far ? Dim(VenomB, 0.3f) : VenomB; float bx = (6 + (q - 0.3f) * 16) * k, by = -30 * k; var p = Through(bx, by, bx + (hx - bx) * 0.15f - (12 - q * 26) * k, by + (hy - by) * 0.42f, bx + (hx - bx) * 0.55f - (9 - q * 12) * k, by + (hy - by) * 0.86f, hx - 5 * k, hy - 1 * k); c.Swell(p, 19 * k, 12 * k, 9.4f * k, 9 * k); float ox = c.OriginX, oy = c.OriginY; Round(c, skin, 6, 0.03f, 1, 0, 0, (x, y, lt, tone) => { int near = 0; float best = 1e9f; for (int m = 0; m < p.Count; m += 2) { float d = (p[m].X - x + ox) * (p[m].X - x + ox) + (p[m].Y - y + oy) * (p[m].Y - y + oy); if (d < best) { best = d; near = m; } } Vec2 w = (p[Math.Min(p.Count - 1, near + 2)] - p[Math.Max(0, near - 2)]).NormalizedOr(new Vec2(1, 0)); float side = -(w.X * (y - oy - p[near].Y) - w.Y * (x - ox - p[near].X)) / k; return side < -2.4f ? near % 6 == 0 ? bel[1] : bel[Math.Max(0, Math.Min(4, (int)(lt * 5.4f)))] : Scales(x, y, tone, 0xFF10241E); });
                float hk = k * (far ? 0.9f : 1); foreach (float o in new[] { -1f, 0f, 1f }) c.Swell(Through(hx - 4 * hk, hy - 1, hx - 11 * hk, hy + (o * 5 - 5) * hk, hx - 17 * hk, hy + (o * 8 - 7) * hk), 5 * hk, 4 * hk, 1); Round(c, far ? Dim(Crimson, 0.3f) : Crimson, 3, 0.1f); bool bite = act || (i + (int)(t * 4)) % 5 == 0; c.Oval(hx - 1 * hk, hy, 8 * hk, 6.4f * hk).Swell(Through(hx, hy - 1 * hk, hx + 9 * hk, hy - 0.4f * hk, hx + 16 * hk, hy + 2 * hk), 11 * hk, 8 * hk, 4.4f * hk); Round(c, skin, 5, 0.03f, 1, 0, 0.06f); if (bite) { c.Poly(hx + 2 * hk, hy + 4 * hk, hx + 15 * hk, hy + 4 * hk, hx + 11 * hk, hy + 11 * hk, hx + 1 * hk, hy + 8 * hk).Fill(0x7A2038); foreach (float o in new[] { 8f, 12f }) c.Stroke(1, 1, hx + o * hk, hy + 4 * hk, hx + o * hk, hy + 7 * hk).Fill(0xFFFFF0); c.Swell(Through(hx, hy + 7 * hk, hx + 11 * hk, hy + 11 * hk), 4 * hk, 2 * hk); Round(c, bel, 2, 0); } else { c.Swell(Through(hx, hy + 5 * hk, hx + 14 * hk, hy + 5 * hk), 4 * hk, 2 * hk); Round(c, bel, 2, 0); } Gaze(c, hx + 3 * hk, hy - 1.4f * hk, far ? 0xB08020 : 0xFFE030, false, true);
            }
            Neck(0, 7, true); Neck(2, 7, true); Neck(4, 7, true); Neck(6, 7, true);
            void Leg(float x, bool far, float sh) { float s = run || gait == "walk" ? Wave(t, sh) * 9 : 0, u = run || gait == "walk" ? Math.Max(0, Wave(t, sh + 0.25f)) * 6 : 0; c.Swell(Through(x, -26 * k, x + 7 * k + s * 0.5f, -14 * k, x + s, -3 * k - u), 20 * k, 13 * k, 10 * k).Oval(x + s + 5 * k, -2.4f * k - u, 9 * k, 4 * k); Round(c, far ? Dim(Venom, 0.3f) : Venom, 6, 0.03f, 1, 0, 0, (a, b, l, tone) => Scales(a, b, tone, 0xFF10241E)); foreach (float o in new[] { 4f, 9f, 13f }) c.Swell(Through(x + s + o * k, -2 * k - u, x + s + (o + 3) * k, 1 - u), 2.6f, 1).Fill(0xF4ECC0); }
            Leg(22 * k, true, 0.5f); Leg(-20 * k, true, 0); c.Swell(Through(-34 * k, -21 * k, -10 * k, -28 * k, 14 * k, -28 * k, 28 * k, -30 * k), 30 * k, 40 * k, 38 * k, 26 * k); float oy2 = c.OriginY; Round(c, Venom, 14, 0.03f, 1, 0, 0.02f, (x, y, l, tone) => y - oy2 > -18 * k ? VenomB[Math.Max(0, Math.Min(4, (int)(l * 5.4f)))] : Scales(x, y, tone, 0xFF10241E)); Leg(12 * k, false, 0); Leg(-28 * k, false, 0.5f); Neck(1, 7, false); Neck(3, 7, false); Neck(5, 7, false);
        }
        static void Taotie(PixelCanvas c, int age, string gait, float t)
        {
            var b = new Beast { Coat = Bronze9, Long = 28, LegF = 24, LegH = 27, ChestR = 21, WaistR = 16, HipR = 16, NeckX = 16, NeckY = -4, NeckR = 16, LimbF = 15, LimbH = 18, FootR = 9, Hair = 0.12f, Big = 1.36f, FootInk = 0xF0E0B0 };
            b.Marks = (f, x, y, l, tone) => { float k = f.K; int u = (int)Math.Floor(x / (9 * k)), v = (int)Math.Floor(y / (9 * k)); float a = x / (9 * k) - u - 0.5f, q = y / (9 * k) - v - 0.5f, m = Math.Max(Math.Abs(a), Math.Abs(q)); return y < -14 * k && (m > 0.30f && m < 0.42f && !(a > 0.1f && q > 0) || m < 0.10f) ? Verdigris[Math.Max(0, Math.Min(5, (int)(l * 5.6f)))] : tone; }; // the pattern on old bronze
            b.Behind = f => { float k = f.K, x = f.Hip.X - 13 * k, y = f.Hip.Y - 6 * k, s = f.W(0) * 4 * k; for (int i = 0; i < 5; i++) Tongue(c, x + 5 * k, y, (-20 + i * 2) * k, (-20 + i * 7) * k + s, 9 * k, f.W(i * 0.2f) * 4, 0x1E6258, 0x36B090, 0xD8FFE4); };
            b.Over = f => { float k = f.K; for (int i = 0; i < 9; i++) { float q = i / 8f, x = f.Hip.X + (f.Chest.X - f.Hip.X + 8 * k) * q, y = f.Hip.Y + (f.Chest.Y - f.Hip.Y) * q - 17 * k; Tongue(c, x, y + 4 * k, (-11 - f.Wind * 5) * k, -13 * k, 8 * k, f.W(i * 0.2f) * 3, 0x1E6258, 0x36B090, 0xD8FFE4); } };
            b.Head = f =>
            {
                // Mostly a mouth.
                float k = f.K, x = f.Head.X, y = f.Head.Y + 2 * k, gape = f.Act ? 1 : f.Run ? 0.6f : 0.35f + 0.1f * f.W(0); c.Oval(x + 1 * k, y - 2 * k, 21 * k, 20 * k); Round(c, Bronze9, 12, 0.1f, 1, 0.3f, 0.02f);
                c.Blob(x - 8 * k, y + 1 * k, x + 8 * k, y - 4 * k, x + 24 * k, y + 1 * k, x + 22 * k, y + (8 + 14 * gape) * k, x + 6 * k, y + (12 + 14 * gape) * k, x - 7 * k, y + (8 + 7 * gape) * k).Fill(0x3A0E20); c.Oval(x + 9 * k, y + (8 + 7 * gape) * k, 8 * k, 4 * k).Within().Fill(0xC04058); c.Oval(x + 9 * k, y + 5 * k, 7 * k, 4 * k).Within().Fill(0x5A1428);
                for (int i = 0; i < 6; i++) { float u = x + (-5 + i * 5) * k; bool fang = i is 1 or 4; c.Poly(u - 2 * k, y - 1 * k, u + 2 * k, y - 1 * k, u, y + (fang ? 8 : 4.4f) * k); c.Poly(u - 1 * k, y + (10 + 13 * gape) * k, u + 3 * k, y + (10 + 13 * gape) * k, u + 1 * k, y + ((fang ? 3 : 6) + 13 * gape) * k); } Round(c, WhiteCap, 2, 0);
                c.Swell(Through(x - 9 * k, y + (7 + 7 * gape) * k, x + 5 * k, y + (14 + 14 * gape) * k, x + 23 * k, y + (9 + 13 * gape) * k), 6 * k, 6 * k, 4 * k); Round(c, Bronze9, 3, 0.05f, 1, 0, 0.02f); c.Swell(Through(x - 6 * k, y - 4 * k, x + 8 * k, y - 7 * k, x + 24 * k, y - 2 * k), 7 * k, 9 * k, 5 * k); Round(c, Bronze9, 4, 0.05f, 1, 0, 0.1f); c.Oval(x + 23 * k, y - 4 * k, 2, 1.4f).Fill(0x1A0A14);
                foreach (int m in new[] { 0, 1 }) { float u = x + (-8 + m * 9) * k; c.Swell(Through(u, y - 14 * k, u - 9 * k, y - 25 * k, u - 23 * k, y - 23 * k, u - 26 * k, y - 11 * k, u - 17 * k, y - 6 * k, u - 13 * k, y - 11 * k), 9 * k, 8.4f * k, 7 * k, 5 * k, 3 * k, 1.4f); Round(c, m == 0 ? Dim(Horn, 0.3f) : Horn, 5, 0.04f, 1, 0, 0, (px, py, l, tone) => (px + py * 2) % 7 == 0 ? Ink.Mix(tone, 0xFF5A3A2A, 0.5f) : tone); }
                c.Swell(Through(x - 3 * k, y - 11 * k, x + 7 * k, y - 13 * k, x + 15 * k, y - 8 * k), 5 * k, 4 * k, 1.4f); Round(c, Verdigris, 2, 0, 1, 0, 0.05f); c.Oval(x + 6 * k, y - 8.4f * k, 3.6f * k, 2.8f * k).Fill(0xFF5A20); c.Oval(x + 7 * k, y - 8.6f * k, 1.8f * k, 1.6f * k).Fill(0xFFF0A0); c.Oval(x + 7.4f * k, y - 8.4f * k, 0.7f, 1.6f).Fill(0x1A0A14);
            };
            Quad(c, b, Math.Max(1, age), gait, t);
        }

        // ---- all of them ----

        public static readonly string[] Gaits = { "stand", "walk", "run", "act" };
        static Dictionary<string, Action<PixelCanvas, int, string, float>> Plains9() => new Dictionary<string, Action<PixelCanvas, int, string, float>> { ["unicorn"] = Unicorn, ["whitetiger"] = WhiteTiger, ["moonwolf"] = MoonWolf, ["phoenix"] = Phoenix, ["kunpeng"] = Kunpeng, ["pegasus"] = Pegasus, ["griffin"] = Griffin, ["sleipnir"] = Sleipnir, ["xuanwu"] = Xuanwu, ["ninetusk"] = NineTusks, ["ninemane"] = NineManes, ["nghe"] = Nghe, ["lacbird"] = LacBird, ["ninedeer"] = NineDeer, ["quetzal"] = (c, a, g, t) => LongDragon(c, a, g, t, Quetzal) };
        public static Dictionary<string, Action<PixelCanvas, int, string, float>> Legends()
        {
            var all = Plains9(); foreach (var kv in Foxes) { FoxLook o = kv.Value; all[kv.Key] = (c, a, g, t) => NineTails(c, a, g, t, o); } foreach (var kv in Longs) { DragonLook o = kv.Value; all[kv.Key] = (c, a, g, t) => LongDragon(c, a, g, t, o); }
            all["wyrm"] = (c, a, g, t) => Drake(c, a, g, t, Moss9, MossSkin, new[] { 0xD8482C, 0xFF9A36, 0xFFF0A0 }, 0xFFD040, 0xA0E070, false); all["frostwyrm"] = (c, a, g, t) => Drake(c, a, g, t, Rime, RimeSkin, new[] { 0x4A9AE8, 0xB4ECFF, 0xFFFFFF }, 0x80F0FF, 0x90D0FF, true); return all;
        }
        /// <summary>These never carry anybody.</summary>
        public static Dictionary<string, Action<PixelCanvas, int, string, float>> Wardens9() => new Dictionary<string, Action<PixelCanvas, int, string, float>> { ["cerberus"] = (c, a, g, t) => Wolf(c, 1, g, t, Coal, CoalFur, 0xFFD040, 2), ["fenrir"] = (c, a, g, t) => Wolf(c, 1, g, t, AshCoat, AshFur, 0xFF5030, 1), ["hydra"] = Hydra, ["taotie"] = Taotie };
        public static (PixelCanvas c, int x, int y) Legend(Action<PixelCanvas, int, string, float> paint, int age, string gait, float t)
        {
            int l = age == 0 ? 70 : 150, r = age == 0 ? 64 : 130, up = age == 0 ? 90 : 205, down = age == 0 ? 10 : 20; var big = new PixelCanvas(l + r, up + down, 1, l, up); paint(big, age, gait, t); big.Reset(); big.Outline(); int x0 = big.W, y0 = big.H, x1 = 0, y1 = 0; for (int y = 0; y < big.H; y++) for (int x = 0; x < big.W; x++) if (big.At(x, y) >> 24 != 0) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            x0 = Math.Max(0, x0 - 1); y0 = Math.Max(0, y0 - 1); x1 = Math.Min(big.W - 1, x1 + 1); y1 = Math.Min(big.H - 1, y1 + 1); var c = new PixelCanvas(x1 - x0 + 1, y1 - y0 + 1, 1, l - x0, up - y0); for (int y = 0; y < c.H; y++) for (int x = 0; x < c.W; x++) c.Put(x, y, big.At(x + x0, y + y0)); return (c, l - x0, up - y0);
        }
    }
}
