using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>The young beasts that walk along, in three ages and four poses each, and what lies about in their story.</summary>
static partial class ArtGen
{
    static void BeastArt() { YoungBeasts(); LaterBeasts(); BeastThings(); BeastItems(); }

    /// <summary>How one kind is built. All lengths for a grown one, in the units everything here is drawn in: 84 to a step of the world.</summary>
    sealed class Hide
    {
        public Ramp Coat, Belly, Dark;
        public float Long, Tall, Thick, Head, Snout, Tail, TailWide;
        public int Eye, Nose = 0x2A1E28;
        public Action<PixelCanvas, float, float, float, int> Ears, Mark;
        public Action<PixelCanvas, float, float, float, int> TailEnd;
        /// <summary>0 hangs, 1 stands up.</summary>
        public float TailUp;
    }

    static readonly string[] AgeNames = { "0", "1", "2", "3" };
    static void YoungBeasts()
    {
        foreach (var kv in Hides()) for (int age = 0; age < 4; age++) foreach (string pose in new[] { "sit", "walk_0", "walk_1", "act" }) PaintBeast(kv.Key, kv.Value, age, pose);
    }

    static Dictionary<string, Hide> Hides()
    {
        Ramp straw = Ramp.Of(0xC8964E), cream = Ramp.Of(0xF4E4C0), wet = Ramp.Of(0x7A5A4C), pale = Ramp.Of(0xE0CCB0), night = Ramp.Of(0x3A3450), dusk = Ramp.Of(0x5A5274), ochre = Ramp.Of(0xB8803E), bone = Ramp.Of(0xE8CC98);
        void Round(PixelCanvas c, float x, float y, float s, Ramp r, Ramp inside, float w, float h) { foreach (int m in new[] { 0, 1 }) { c.Oval(x - (m == 0 ? 9 : 1) * s, y - 10 * s, w * s, h * s).Shade(m == 0 ? r.Darker(0.1f) : r, 0.5f, true); if (m == 1) c.Oval(x - 1 * s, y - 9.4f * s, w * 0.5f * s, h * 0.55f * s).Within().Fill(inside.Base); } }
        return new Dictionary<string, Hide>
        {
            [CompanionsDef.Weasel] = new Hide
            {
                Coat = straw, Belly = cream, Dark = straw.Darker(0.25f), Long = 50, Tall = 8, Thick = 11, Head = 12, Snout = 8, Tail = 34, TailWide = 9, TailUp = 0.45f, Eye = 0x2A1E28,
                Ears = (c, x, y, s, age) => Round(c, x, y, s, straw, cream, 4.4f, 4.6f),
                Mark = (c, x, y, s, age) => { if (age >= 2) c.Poly(x + 2 * s, y - 11 * s, x + 7 * s, y - 6 * s, x + 2 * s, y - 2 * s, x - 1 * s, y - 6 * s).Within().Fill(0xFFE070); },
                TailEnd = (c, x, y, s, age) => c.Oval(x, y, 5.4f * s, 5 * s).Shade(straw.Darker(0.45f), 0.5f, true)
            },
            [CompanionsDef.Otter] = new Hide
            {
                Coat = wet, Belly = pale, Dark = wet.Darker(0.2f), Long = 56, Tall = 8, Thick = 15, Head = 14, Snout = 7, Tail = 42, TailWide = 13, TailUp = 0.05f, Eye = 0x1E1822,
                Ears = (c, x, y, s, age) => Round(c, x + 1 * s, y + 1 * s, s, wet, pale, 3.4f, 3.2f),
                Mark = (c, x, y, s, age) => { for (int i = 0; i < 3; i++) c.Stroke(1.2f, 1.2f, x + 12 * s, y + (2 + i * 1.6f) * s, x + 18 * s, y + (0 + i * 3) * s).Fill(age >= 2 ? 0xC8F0FF : 0xE8DCCC); if (age >= 2) foreach (var (u, v) in new[] { (22f, -1f), (22f, 6f) }) c.Oval(x + u * s, y + v * s, 2.2f, 2.2f).Fill(0x9CE0FF); }
            },
            [CompanionsDef.Cat] = new Hide
            {
                Coat = night, Belly = dusk, Dark = night.Darker(0.2f), Long = 40, Tall = 19, Thick = 11, Head = 13, Snout = 3, Tail = 42, TailWide = 5, TailUp = 1.1f, Eye = 0xF6D860, Nose = 0xC87A8A,
                Ears = (c, x, y, s, age) => { foreach (int m in new[] { 0, 1 }) { float u = x + (m == 0 ? -9 : 1) * s; c.Poly(u - 4 * s, y - 7 * s, u + 1 * s, y - 20 * s, u + 7 * s, y - 8 * s).Shade(m == 0 ? night.Darker(0.1f) : night, 0.5f, true); if (m == 1) c.Poly(u - 1 * s, y - 9 * s, u + 1.4f * s, y - 15 * s, u + 4 * s, y - 9 * s).Within().Fill(0xB87A98); } },
                Mark = (c, x, y, s, age) => { },
                TailEnd = (c, x, y, s, age) => { int a = age >= 2 ? 0x6AE0C8 : 0xFFB040, b = age >= 2 ? 0xE4FFF6 : 0xFFF2B0; float r = (age == 0 ? 3 : age == 1 ? 5 : 6) * s; if (age >= 2) c.Blob(x - r, y + 2, x - r * 0.7f, y - r, x + 1, y - r * 2.6f, x + r * 0.8f, y - r, x + r, y + 2, x, y + r).Fill(a); else c.Oval(x, y, r, r).Fill(a); c.Oval(x, y, r * 0.55f, r * 0.55f).Fill(b); }
            },
            [CompanionsDef.Dog] = new Hide
            {
                Coat = ochre, Belly = bone, Dark = ochre.Darker(0.25f), Long = 60, Tall = 27, Thick = 16, Head = 16, Snout = 14, Tail = 28, TailWide = 9, TailUp = 0.9f, Eye = 0x2A1E28,
                Ears = (c, x, y, s, age) => { c.Poly(x - 14 * s, y - 8 * s, x - 12 * s, y - 24 * s, x - 3 * s, y - 13 * s).Shade(ochre.Darker(0.15f), 0.5f, true); c.Poly(x - 5 * s, y - 11 * s, x - 1 * s, y - 25 * s, x + 2 * s, y - 20 * s, x + 6 * s, y - 21 * s, x + 6 * s, y - 9 * s).Shade(ochre, 0.5f, true); }, // a piece of this one is gone
                Mark = (c, x, y, s, age) => { int white = age >= 2 ? 0xF8F0E4 : 0xE8D8C0; c.Oval(x + 15 * s, y + 5 * s, 8 * s, 5 * s).Within().Fill(white); if (age >= 2) c.Stroke(3, 2, x + 1 * s, y - 8 * s, x + 8 * s, y - 7 * s).Within().Fill(white); }
            }
        };
    }

    static void PaintBeast(string id, Hide h, int age, string pose)
    {
        float s = age == 0 ? 0.74f : age == 1 ? 1 : age == 2 ? 1.18f : 1.3f, big = age == 0 ? 1.18f : 1; // a small one is mostly head
        bool cat = id == CompanionsDef.Cat, dog = id == CompanionsDef.Dog;
        float L = h.Long * s, T = h.Tall * s, W = h.Thick * s, H = h.Head * s * big;
        void Face(PixelCanvas c, float x, float y, bool open)
        {
            float hs = H / 13f;
            h.Ears(c, x, y, hs, age);
            c.Oval(x, y, H, H * 0.86f).Shade(h.Coat, 0.8f, true);
            float snout = h.Snout * s * big;
            if (open) c.Poly(x + H * 0.4f, y + H * 0.2f, x + H * 0.8f + snout, y + H * 0.72f, x + H * 0.5f, y + H * 0.95f).Fill(0x7A2A38);
            c.Blob(x + H * 0.2f, y - H * 0.18f, x + H * 0.7f + snout * 0.8f, y + (open ? -0.1f : 0.02f) * H, x + H * 0.72f + snout, y + H * (open ? 0.18f : 0.3f), x + H * 0.55f + snout * 0.5f, y + H * (open ? 0.36f : 0.62f), x + H * 0.1f, y + H * 0.7f).Shade(h.Belly, 0.5f, true);
            c.Oval(x + H * 0.76f + snout, y + H * (open ? 0.04f : 0.16f), 2.6f, 2.4f).Fill(h.Nose);
            float ex = x + H * 0.34f, ey = y - H * 0.16f;
            if (cat) { c.Oval(ex, ey, 3.6f, 3.6f).Fill(h.Eye); c.Stroke(1.6f, 1.6f, ex + 0.6f, ey - 2, ex + 0.6f, ey + 2).Fill(0x1A1624); }
            else { c.Oval(ex, ey, 3, 3.2f).Fill(h.Eye); c.Oval(ex + 1, ey - 1.2f, 1.2f, 1.2f).Fill(0xFFFFFF); }
            h.Mark(c, x, y, hs, age);
            if (age == 3) Pearl(c, x + H * 0.12f, y - H * 0.5f, 3.4f);
        }
        void Tail(PixelCanvas c, float x, float y, float up)
        {
            float t = h.Tail * s, ex = x - t * (1 - 0.55f * Math.Min(1, up)), ey = y + 4 - t * up;
            c.Stroke(h.TailWide * s, h.TailWide * s * (id == CompanionsDef.Otter ? 0.45f : cat ? 0.9f : 0.8f), x + 4, y, x - t * 0.4f, y + 3 - t * up * 0.15f, ex, ey).Shade(h.Coat.Darker(0.06f), 0.5f, true);
            h.TailEnd?.Invoke(c, ex, ey, s, age); if (cat && age == 3) h.TailEnd(c, ex - 15 * s, ey + 5 * s, s * 0.8f, age);
        }
        void Leg(PixelCanvas c, float x, float y, float foot, bool far) { c.Stroke(W * 0.5f + 2, W * 0.36f + 2, x, y, x + foot * 0.4f, y + T * 0.55f, x + foot, 0).Shade(far ? h.Dark : h.Coat, 0.4f, true); c.Oval(x + foot + 2, 0, W * 0.24f + 1.6f, 2.6f).Fill(far ? h.Dark.Base : h.Coat.Lite); }
        Action<PixelCanvas> glow = null;
        if (cat) glow = c => { }; // the lamp is a light of its own in the game
        float room = L + h.Tail * s + H + 34;
        Prop("beast_" + id + "_" + age + "_" + pose, -room * 0.62f, -(T + W * 2 + H * 3 + 40), room * 0.62f, 12, c =>
        {
            if (pose == "sit")
            {
                float up = dog ? 1.15f : cat ? 1.2f : 1.05f, chest = W * 1.5f * up + T * 0.8f;
                Tail(c, -W * 0.9f, -4, id == CompanionsDef.Otter ? 0.02f : cat ? 0.55f : 0.12f);
                c.Oval(-W * 0.35f, -W * 0.8f, W * 1.05f, W * 0.86f).Shade(h.Coat, 0.7f, true);
                c.Blob(-W * 0.9f, -W * 0.6f, -W * 0.4f, -chest * 0.9f, W * 0.5f, -chest - 4, W * 1.0f, -chest * 0.7f, W * 0.95f, -4, 0, -2).Shade(h.Coat, 0.7f, true, 0.3f, 0.66f);
                c.Blob(W * 0.4f, -chest * 0.94f, W * 0.96f, -chest * 0.66f, W * 0.92f, -W * 0.4f, W * 0.5f, -W * 0.4f).Within().Fill(h.Belly.Base);
                if (cat || dog) foreach (float x in new[] { 0.45f, 0.95f }) { c.Stroke(W * 0.4f, W * 0.34f, W * x, -chest * 0.5f, W * (x + 0.08f), -1).Shade(x < 0.5f ? h.Dark : h.Coat, 0.4f, true); c.Oval(W * (x + 0.2f), 0, W * 0.26f, 2.6f).Fill(h.Coat.Lite); }
                else { c.Stroke(W * 0.34f, W * 0.28f, W * 0.7f, -chest * 0.66f, W * 1.15f, -chest * 0.42f).Shade(h.Coat, 0.4f, true); c.Oval(W * 0.5f, 0, W * 0.5f, 3).Fill(h.Coat.Lite); if (id == CompanionsDef.Otter) c.Oval(W * 1.3f, -chest * 0.46f, 4, 3.4f).Fill(0xC8D4E0); }
                Face(c, W * 0.55f, -chest - H * 0.55f, false);
                return;
            }
            if (pose == "act" && id != CompanionsDef.Dog)
            {
                if (id == CompanionsDef.Weasel)
                {
                    // Out of the ground to the waist, arms up.
                    float up = W * 3.2f;
                    c.Blob(-W * 0.8f, 2, -W * 0.75f, -up * 0.7f, 0, -up, W * 0.85f, -up * 0.7f, W * 0.8f, 2).Shade(h.Coat, 0.7f, true); c.Blob(0, -up * 0.85f, W * 0.7f, -up * 0.6f, W * 0.66f, 0, W * 0.1f, 0).Within().Fill(h.Belly.Base);
                    foreach (int m in new[] { -1, 1 }) c.Stroke(W * 0.42f, W * 0.3f, m * W * 0.6f, -up * 0.72f, m * W * 1.3f + 4, -up * 1.05f).Shade(h.Coat, 0.4f, true);
                    Face(c, W * 0.2f, -up - H * 0.4f, true);
                    foreach (var (x, y, r) in new[] { (-1.5f, 3f, 8f), (1.6f, 4f, 8f), (-0.6f, 7f, 9f), (0.7f, 7f, 9f) }) c.Oval(x * W, y, r * s, r * 0.55f * s).Shade(Loam, 0.6f, true); foreach (var (x, y) in new[] { (-2f, -14f), (2.2f, -18f), (-1.4f, -30f) }) c.Oval(x * W, y * s, 2.6f, 2.4f).Fill(Loam.Dark);
                }
                else if (cat)
                {
                    // Stretched out in the air.
                    Tail(c, -L * 0.5f, -T - W * 1.6f, 0.8f); c.Stroke(W * 0.55f, W * 0.3f, -L * 0.4f, -T - W, -L * 0.72f, -T * 0.6f).Shade(h.Dark, 0.4f, true); c.Stroke(W * 0.55f, W * 0.3f, L * 0.36f, -T - W * 1.6f, L * 0.78f, -T - W * 1.3f).Shade(h.Dark, 0.4f, true);
                    c.Blob(-L * 0.56f, -T - W * 0.8f, -L * 0.3f, -T - W * 1.9f, L * 0.2f, -T - W * 2.4f, L * 0.54f, -T - W * 1.9f, L * 0.4f, -T - W * 1.1f, -L * 0.1f, -T - W * 0.8f).Shade(h.Coat, 0.7f, true);
                    c.Stroke(W * 0.55f, W * 0.32f, L * 0.3f, -T - W * 1.4f, L * 0.72f, -T - W * 0.8f).Shade(h.Coat, 0.4f, true); c.Stroke(W * 0.55f, W * 0.32f, -L * 0.34f, -T - W, -L * 0.6f, -T * 0.3f).Shade(h.Coat, 0.4f, true); Face(c, L * 0.56f, -T - W * 2.4f, false);
                }
                else
                {
                    // Turned round, the broad tail coming down hard.
                    c.Stroke(h.TailWide * s, h.TailWide * s * 1.1f, L * 0.2f, -T - 2, L * 0.62f, -T - W * 0.9f, L * 0.98f, -T * 0.4f).Shade(h.Coat.Darker(0.06f), 0.5f, true); Leg(c, -L * 0.2f, -T - 2, -4, true); Leg(c, L * 0.18f, -T - 2, 3, false);
                    c.Blob(-L * 0.42f, -T - 2, -L * 0.36f, -T - W * 1.7f, 0, -T - W * 1.5f, L * 0.34f, -T - W * 0.9f, L * 0.3f, -T + 2, 0, -T + 4).Shade(h.Coat, 0.7f, true); Face(c, -L * 0.2f, -T - W * 2.1f, true); Leg(c, -L * 0.3f, -T - 2, 4, false);
                    foreach (var (x, y) in new[] { (0.9f, -20f), (1.05f, -10f), (1.12f, -24f), (0.78f, -30f) }) c.Oval(L * x, y * s, 3, 3.4f).Fill(0xC0ECFF);
                }
                return;
            }
            float step = pose == "walk_1" ? -1 : 1, reach = T * 0.5f, lift = pose == "walk_1" ? 2 : 0;
            if (pose == "act") { reach = T * 0.32f; step = 1; }
            Tail(c, -L * 0.42f, -T - W * 0.7f - lift, h.TailUp);
            Leg(c, L * 0.30f, -T - W * 0.3f, -step * reach, true); Leg(c, -L * 0.30f, -T - W * 0.3f, step * reach, true);
            float arch = id == CompanionsDef.Weasel || id == CompanionsDef.Otter ? W * (0.5f - 0.35f * step) : 0; // long ones go in waves
            c.Blob(-L * 0.48f, -T - W * 0.4f, -L * 0.40f, -T - W * 1.4f - lift, 0, -T - W * 1.35f - arch - lift, L * 0.40f, -T - W * 1.5f - lift, L * 0.48f, -T - W * 0.5f, 0, -T + W * 0.1f - arch * 0.6f).Shade(h.Coat, 0.7f, true, 0.3f, 0.66f);
            c.Stroke(W * 0.5f, W * 0.4f, -L * 0.24f, -T - W * 0.1f - arch * 0.4f, L * 0.3f, -T - W * 0.1f).Within().Fill(h.Belly.Base);
            if (age == 3) c.Stroke(5, 4, -L * 0.40f, -T - W * 1.25f - lift, 0, -T - W * 1.2f - arch * 0.8f - lift, L * 0.40f, -T - W * 1.35f - lift).Within().Fill(id == CompanionsDef.Weasel ? 0xFFE070 : id == CompanionsDef.Cat ? 0x7A6EB0 : h.Coat.Lite);
            Leg(c, -L * 0.34f, -T - W * 0.4f, -step * reach, false); Leg(c, L * 0.34f, -T - W * 0.4f, step * reach, false);
            float hx = L * 0.5f + H * 0.35f, hy = -T - W * (dog ? 2.0f : cat ? 1.9f : 1.5f) - H * 0.2f - lift; if (pose == "act") { hx += 5 * s; hy += 3 * s; }
            c.Stroke(W * 1.1f, H * 1.05f, L * 0.36f, -T - W * 1.0f - lift, hx - H * 0.15f, hy + H * 0.2f).Shade(h.Coat, 0.5f, true);
            if (dog && age == 3) c.Stroke(4, 4, hx - H * 0.9f, hy + H * 0.2f, hx - H * 0.2f, hy + H * 1.0f).Within().Fill(0xFFE9A8);
            Face(c, hx, hy, pose == "act");
        }, 0, "lit", true, glow);
    }

    static void BeastThings()
    {
        Prop("beast_pebble", -7, -7, 7, 7, c => { c.Blob(-5, 1, -3, -4, 3, -4, 5, 1, 0, 4).Shade(Ramp.Of(0xC8D4E0), 0.7f); c.Oval(-1.4f, -2, 1.6f, 1.2f).Fill(0xFFFFFF); });
        Prop("beast_mound", -26, -12, 26, 10, c => { foreach (var (x, y, r) in new[] { (-14f, 2f, 9f), (13f, 3f, 9f), (0f, -2f, 12f), (-3f, 5f, 10f) }) c.Oval(x, y, r, r * 0.6f).Shade(Loam, 0.7f, true); foreach (var (x, y) in new[] { (-20f, -4f), (18f, -5f), (4f, -9f) }) c.Oval(x, y, 2.4f, 2).Fill(Loam.Lite); });
        // A low house with its door wide open, a trough, a jar with a lid, and a row of empty nests.
        Prop("beast_yard", -170, -150, 130, 30, c =>
        {
            Ramp wall = Ramp.Of(0xB08A62), thatch = Ramp.Of(0xC8A45E), post = Ramp.Of(0x7A5642), jar = Ramp.Of(0x8A5648), hay = Ramp.Of(0xE0C070);
            c.Poly(-120, 6, -118, -66, 34, -66, 36, 6).Shade(wall, 0.5f, true, 0.3f, 0.7f); for (int i = 0; i < 9; i++) c.Stroke(2, 2, -112 + i * 17, -62, -113 + i * 17, 4).Within().Fill(wall.Line);
            c.Poly(-28, 6, -28, -52, 12, -52, 12, 6).Within().Fill(0x2C2030); c.Poly(12, 7, 13, -53, 30, -46, 30, 13).Shade(post, 0.6f, true); c.Stroke(5, 5, -30, 7, 14, 7).Shade(post, 0.5f, true); c.Oval(-8, -26, 6, 3).Within().Fill(0x5A4438); // the sill is worn, the table inside is not
            c.Blob(-140, -56, -120, -92, -80, -136, 0, -138, 42, -92, 56, -56, 20, -62, -40, -58, -100, -62).Shade(thatch, 0.7f, true, 0.3f, 0.66f); var r = new Random(5); for (int i = 0; i < 38; i++) { float x = r.Next(-122, 40), y = r.Next(-126, -64); c.Stroke(2, 1.6f, x, y, x + (x < -40 ? -5 : 5), y + 13).Within().Fill(i % 3 == 0 ? thatch.Lite : thatch.Line); }
            c.Stroke(6, 5, -92, -136, -40, -146, 12, -137).Shade(post, 0.5f, true);
            c.Blob(58, 8, 52, -16, 60, -34, 84, -34, 92, -16, 86, 8).Shade(jar, 0.8f, true); c.Oval(72, -35, 16, 6).Shade(jar.Darker(0.2f), 0.5f, true); c.Oval(72, -40, 4, 3).Shade(jar, 0.5f, true);
            foreach (float x in new[] { -160f, 116f }) c.Stroke(6, 5, x, 16, x + 1, -34).Shade(post, 0.5f, true); c.Stroke(4, 4, -160, -22, -122, -18).Shade(post, 0.4f, true); c.Stroke(4, 4, 92, -18, 117, -24).Shade(post, 0.4f, true);
            foreach (var (x, y) in new[] { (-146f, 14f), (-118f, 20f), (-88f, 18f) }) { c.Oval(x, y, 14, 7).Shade(hay, 0.6f, true); c.Oval(x, y - 1, 8, 3).Within().Fill(hay.Dark); }
            c.Poly(44, 16, 50, 26, 104, 26, 110, 16).Shade(post, 0.6f, true); c.Poly(50, 16, 104, 16, 101, 20, 53, 20).Within().Fill(0x6EA8C8);
        }, 0, "lit", true, null, 1.6f);
        Prop("beast_bowl", -26, -14, 26, 12, c => { c.Oval(0, 5, 22, 6).Shade(Loam, 0.5f, true); c.Blob(-16, -6, -12, 5, 12, 5, 16, -6).Shade(Ramp.Of(0xB87A5A), 0.8f, true); c.Oval(0, -6, 16, 4.6f).Shade(Ramp.Of(0x8A5644), 0.3f); c.Stroke(1.6f, 1.6f, -9, 0, -4, 1.4f, 0, 0, 5, 1.6f, 9, 0).Within().Fill(0x5A3230); });
        Prop("beast_leash", -34, -34, 34, 12, c =>
        {
            c.Stroke(8, 7, -18, 8, -15, -26).Shade(Bark, 0.6f, true); c.Poly(-20, -24, -16, -33, -12, -25).Fill(Bark.Lite); foreach (float y in new[] { -10f, -5f }) c.Stroke(4, 4, -23, y, -11, y + 1).Shade(Rope, 0.3f, true);
            c.Stroke(4, 3, -12, -6, 0, 2, 12, -4, 24, 5).Shade(Rope, 0.4f, true); foreach (var (x, y) in new[] { (31f, 1f), (32f, 6f), (29f, 10f) }) c.Stroke(1.6f, 1.4f, 23, 5, x, y).Fill(Rope.Lite); foreach (var (x, y) in new[] { (-28f, 8f), (4f, 9f), (16f, 10f) }) c.Stroke(4, 2, x, y, x + 8, y - 5, x + 15, y).Shade(Green, 0.4f, true);
        });
    }

    static void BeastItems()
    {
        Item("charm_dogbowl", c => { c.Blob(-40, -8, -32, 24, -16, 32, 16, 32, 32, 24, 40, -8).Shade(Ramp.Of(0xB87A5A), 0.9f); c.Oval(0, -9, 40, 12).Shade(Ramp.Of(0x9A6450), 0.4f); c.Oval(0, -7, 32, 7).Fill(0x6A4038); c.Stroke(3, 3, -22, 12, -14, 16, -8, 10).Within().Fill(0x5A3230); c.Stroke(3, 3, -2, 10, 2, 18, 8, 11).Within().Fill(0x5A3230); c.Stroke(3, 3, 14, 16, 20, 9, 24, 14).Within().Fill(0x5A3230); });
        Item("ring_shortleash", c => { Hoop(c, Rope, 10, 0, 2, 31, 29); for (int i = 0; i < 14; i++) { double a = i * Math.PI / 7; float x = (float)Math.Cos(a) * 31, y = 2 + (float)Math.Sin(a) * 29; c.Stroke(2.6f, 2.6f, x - 4, y + 4, x + 4, y - 4).Within().Fill(0x8A6A48); } c.Oval(0, 32, 10, 8).Shade(Rope, 0.7f); foreach (float x in new[] { -9f, 0f, 9f }) c.Stroke(4, 2, 0, 36, x, 48).Shade(Rope, 0.3f); });
        Item("belt_oldcollar", c => { Hoop(c, Ramp.Of(0x9A5A3E), 15, 0, 0, 41, 26); foreach (float x in new[] { -26f, -13f, 13f, 26f }) c.Oval(x, 24 - Math.Abs(x) * 0.18f, 2.6f, 2.6f).Fill(0x3A2028); c.Box(-9, 12, 18, 22).Shade(Brass, 0.8f); c.Box(-4, 17, 8, 12).Within().Fill(0x5A3230); c.Stroke(3, 3, 0, 18, 0, 30).Fill(Brass.Lite); });
    }

    static void BeastIcon()
    {
        Icon("beast", 0x8A6A3A, c => c.Oval(0, 6, 42, 34).Fill(0xC89A50), c =>
        {
            c.Blob(-20, 30, -17, 8, 0, -2, 17, 8, 20, 30, 8, 36, 0, 31, -8, 36).Shade(Ramp.Of(0xF4E4C0), 0.8f); foreach (var (x, y, a) in new[] { (-28f, 0f, 8f), (-11f, -20f, 9f), (11f, -20f, 9f), (28f, 0f, 8f) }) c.Oval(x, y, a, a * 1.3f).Shade(Ramp.Of(0xF4E4C0), 0.8f);
        });
    }

    static void BeastSheet(string file, bool all)
    {
        BeastArt(); BeastIcon();
        PixelCanvas s = Paper(560, all ? 560 : 330, 0xFF6E7E62); int x = 4, y = 4, tall = 0;
        foreach (var kv in made) { if (!all && kv.Key.StartsWith("beast_") && !kv.Key.Contains("_0_") && !kv.Key.Contains("_1_") && !kv.Key.Contains("_2_")) continue; PixelCanvas c = kv.Value.C; if (x + c.W + 4 > s.W) { x = 4; y += tall + 4; tall = 0; } if (y + c.H > s.H) break; Lay(s, c, x, y); x += c.W + 4; tall = Math.Max(tall, c.H); }
        Png(file, s.Px, s.W, s.H, 2);
    }

    /// <summary>A walk over the plain with three young ones. Shows no place and nobody to talk to.</summary>
    static void BeastScene(string seed, string file, bool later = false)
    {
        Everything();
        World w = Loaded(seed).World; w.Place = Place.Plain; PlainMap m = w.PlainLand;
        const int W = 640, H = 360;
        Vec2 mid = new Vec2(0, 0); float best = -1;
        for (float x = 14; x < w.Plain.Width - 14; x += 0.7f) for (float y = 9; y < w.Plain.Height - 9; y += 0.7f)
        {
            var at = new Vec2(x, y); if (w.Plain.Landmarks.Exists(l => Vec2.Distance(m.Ground.Points[l.Id], at) < 13) || Vec2.Distance(w.CampAt, at) < 13 || Vec2.Distance(w.BeastSpot(Place.Plain, CompanionsDef.Hut), at) < 14) continue;
            float near = 99; foreach (var c in m.Ground.Solid) near = Math.Min(near, Vec2.Distance(c.Position, at) - c.Radius);
            if (near > best) { best = near; mid = at; }
        }
        PixelCanvas s = Paper(W, H); int X(float x) => (int)Math.Round((x - mid.X) * 42) + W / 2; int Y(float y) => H / 2 - (int)Math.Round((y - mid.Y) * 42);
        void Put(string n, float x, float y, bool flip = false) { Art p = made[n]; Lay(s, p.C, X(x) - (int)Math.Round(flip ? p.C.W - p.X : p.X), Y(y) - (int)Math.Round(p.Y), flip); }
        foreach (PlainTile t in PlainGround.Of(m, w.Plain)) Put(t.Picture, t.At.X, t.At.Y);
        var things = new List<(float y, Action draw)>();
        for (int i = 0; i < m.Props.Count; i++) { int k = i; Vec2 p = m.Ground.Solid[k].Position; if (m.Props[k] == "plain_pond") Put("plain_pond", p.X, p.Y); else things.Add((p.Y, () => Put(m.Props[k], p.X, p.Y, k % 2 == 1))); }
        Vec2 me = mid + new Vec2(0.5f, -0.4f);
        if (later)
        {
            void Beast(string n, float x, float y, bool flip = false) => things.Add((me.Y + y, () => Put(n, me.X + x, me.Y + y, flip)));
            void Ride(string id, int age, string pose, float x, float y, float air, bool flip = false) => things.Add((me.Y + y, () =>
            {
                Lay(s, made["shadow"].C, X(me.X + x) - 17, Y(me.Y + y) - 7); Put("beast_" + id + "_" + age + "_" + pose, me.X + x, me.Y + y + air, flip);
                PixelCanvas c = Person(Wardrobe.Self(true, true), new Pose { Facing = flip ? Facing.Left : Facing.Right, Time = 1.3f, Lean = Mounts.Stands(id) ? 0 : flip ? -4 : 4 });
                Lay(s, c, X(me.X + x + Mounts.SeatOf(id) * (flip ? -1 : 1)) - (int)c.OriginX, Y(me.Y + y + air + Mounts.LiftOf(id, age)) - (int)c.OriginY);
            }));
            Ride(CompanionsDef.Horse, 1, "run_0", -4.6f, -0.9f, 0); Ride(CompanionsDef.Deer, 2, "run_1", 0.4f, 1.2f, 0); Ride(CompanionsDef.Turtle, 2, "walk_0", -2.6f, -2.9f, 0); Ride(CompanionsDef.Carp, 3, "walk_0", -3.9f, 0.9f, 1.1f);
            Beast("beast_raintoad_3_sit", 1.8f, -1.6f); Beast("beast_rooster_1_walk_1", 0.1f, -1.5f); Beast("beast_pangolin_2_walk_0", 3.0f, 0.4f, true); Beast("beast_cloudcarp_0_walk_1", -1.4f, 0.1f); Beast("beast_reedhorse_0_sit", 3.4f, 2.4f, true); Beast("beast_mossdeer_0_sit", -6.4f, 0.6f);
        }
        else
        {
        things.Add((me.Y, () => { PixelCanvas c = Person(Wardrobe.Self(true, true), new Pose { Facing = Facing.Right, Time = 1.3f, Moving = true, Stride = 0.6f }); Lay(s, made["shadow"].C, X(me.X) - 17, Y(me.Y) - 7); Lay(s, c, X(me.X) - (int)c.OriginX, Y(me.Y) - (int)c.OriginY); }));
        void Pet(string n, float x, float y, bool flip = false) => things.Add((me.Y + y, () => Put(n, me.X + x, me.Y + y, flip)));
        Pet("beast_weasel_1_walk_0", -1.4f, -0.5f); Pet("beast_otter_1_sit", 1.6f, -0.7f, true); Pet("beast_lampcat_1_walk_0", -1.7f, 0.7f); Pet("beast_weasel_0_act", 3.4f, 0.4f, true); Pet("beast_mound", 3.0f, 1.1f); Pet("beast_otter_0_walk_1", -3.2f, 0.1f); Pet("beast_lampcat_2_sit", 2.6f, 1.6f, true);
        }
        things.Sort((a, b) => b.y.CompareTo(a.y)); foreach (var t in things) t.draw();
        Png(file, s.Px, W, H, 2);
    }
}
