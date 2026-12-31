using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>Six waters, what swims in them, and what an old man needs to sit beside one all day.</summary>
static partial class ArtGen
{
    static readonly Ramp CaneRod = Ramp.Of(0xB8944E), Wicker = Ramp.Of(0xB88A54), Copper = Ramp.Of(0xC8743C);

    static void AnglingArt() { Pools(); FishAll(); AnglingThings(); AnglingItems(); }

    static void Pool(string name, uint[] water, int rim, int rimLite, int seed, Action<PixelCanvas, Random> more) => Prop(name, -238, -132, 238, 132, c =>
    {
        List<float> Edge(float rx, float ry, int s) { var l = new List<float>(); for (int i = 0; i < 36; i++) { double a = i * Math.PI / 18; float d = 1 + ((i * 29 + s) % 13 - 6) * 0.006f; l.Add((float)Math.Cos(a) * rx * d); l.Add((float)Math.Sin(a) * ry * d); } return l; }
        c.Blob(Edge(231, 122, seed).ToArray()).Fill((x, y, old) => Noise(x / 9f, y / 6f, seed) > 0.55f ? Ink.Rgb(rimLite) : Ink.Rgb(rim));
        c.Blob(Edge(217, 108, seed).ToArray()).Fill((x, y, old) => water[0]); // the shade under the bank
        c.Blob(Edge(214, 102, seed + 3).ToArray()).Fill((x, y, old) => Pick(water, 0.12f + Hills(x / 26f, y / 8f, seed) * 0.72f, x, y));
        more(c, new Random(seed));
    }, 0, "lit", false);

    static void Pools()
    {
        void Pads(PixelCanvas c, Random q, int n, Ramp pad) { for (int i = 0; i < n; i++) { double a = q.NextDouble() * 6.28; float d = 0.72f + 0.2f * (float)q.NextDouble(), x = (float)Math.Cos(a) * 212 * d, y = (float)Math.Sin(a) * 100 * d, s = 10 + q.Next(9); c.Oval(x + 2, y + 3, s, s * 0.6f).Fill(0x22405C); c.Oval(x, y, s, s * 0.6f).Shade(i % 3 == 0 ? pad.Darker(0.15f) : pad, 0.5f); c.Poly(x, y, x + s, y - s * 0.3f, x + s, y + s * 0.1f).Fill(0x31547C); } }
        void Reeds(PixelCanvas c, Random q, int n, Ramp green, bool heads) { for (int i = 0; i < n; i++) { double a = Math.PI + q.NextDouble() * Math.PI; float x = (float)Math.Cos(a) * 222, y = (float)Math.Sin(a) * 112, tall = 16 + q.Next(16); if (y < -96) tall = Math.Min(tall, y + 130); c.Stroke(3, 1.4f, x, y + 4, x + q.Next(-5, 6), y - tall).Fill(q.Next(3) == 0 ? green.Lite : q.Next(2) == 0 ? green.Base : green.Dark); if (heads && i % 4 == 0) c.Stroke(4, 4, x + 1, y - tall + 2, x + 1, y - tall + 9).Fill(0xFF7A4E34); } }
        void Stones(PixelCanvas c, Random q, int n, Ramp r) { for (int i = 0; i < n; i++) { double a = q.NextDouble() * 6.28; float x = (float)Math.Cos(a) * 222, y = (float)Math.Sin(a) * 113, s = 7 + q.Next(9); c.Oval(x, y, s, s * 0.62f).Shade(i % 3 == 0 ? r.Darker(0.12f) : r, 0.7f); } }
        void Glints(PixelCanvas c, Random q, int n, uint ink) { for (int i = 0; i < n; i++) { float x = q.Next(-170, 171), y = q.Next(-70, 71); if (x * x / 28900f + y * y / 4900f > 1) continue; c.Stroke(1.4f, 1.4f, x - 5 - q.Next(8), y, x + 5 + q.Next(8), y).Fill(ink); } }
        Pool("pool", Steps(0x27506A, 0x36708A, 0x4A90A4, 0x6AB4BC), 0x6A5C44, 0x7E8A4E, 31, (c, q) => { Glints(c, q, 16, 0xFFA8DCDC); Pads(c, q, 15, Ramp.Of(0x5EA060)); Reeds(c, q, 46, Leaf, true); });
        Pool("pool_salt", Steps(0x35606A, 0x4A8286, 0x68A29C, 0x92C4B4), 0xB49A70, 0xD8C49A, 32, (c, q) => { Glints(c, q, 22, 0xFFE4F4E4); Stones(c, q, 20, Rock); for (int i = 0; i < 12; i++) { double a = q.NextDouble() * 6.28; c.Oval((float)Math.Cos(a) * 224, (float)Math.Sin(a) * 114, 4, 3).Fill(i % 2 == 0 ? 0xFFF4E8DC : 0xFFE8B49A); } });
        Pool("pool_dark", Steps(0x141A34, 0x1C2644, 0x263458, 0x34486E), 0x5A5A6A, 0x74748A, 33, (c, q) =>
        {
            Stones(c, q, 44, Ramp.Of(0x8A8A9C)); // a town pond has a kerb
            foreach (var (x, y) in new[] { (-120f, -40f), (-40f, 22f), (64f, -52f), (138f, 8f), (18f, 66f), (-96f, 48f) }) { c.Oval(x, y, 9, 5).Fill(0xFFE8964A); c.Oval(x, y, 4, 2.4f).Fill(0xFFFFE09A); for (int k = 1; k < 5; k++) c.Stroke(1.6f, 1.6f, x - 7 + k, y + 4 + k * 5, x + 6 - k, y + 4 + k * 5).Fill(k % 2 == 0 ? 0xFFB06A48 : 0xFFE8964A); }
        });
        Pool("pool_clear", Steps(0x5A9AAE, 0x7ABAC4, 0x9AD2D4, 0xC4ECE8), 0x7E848E, 0xA0A8AE, 34, (c, q) =>
        {
            for (int i = 0; i < 70; i++) { double a = q.NextDouble() * 6.28; float d = (float)Math.Sqrt(q.NextDouble()) * 0.88f; c.Oval((float)Math.Cos(a) * 206 * d, (float)Math.Sin(a) * 94 * d, 3 + q.Next(6), 2 + q.Next(4)).Fill(i % 4 == 0 ? 0xFFB8C4B4 : i % 2 == 0 ? 0xFF6E9CA2 : 0xFF88B0AC); } // every pebble can be counted
            for (int i = 0; i < 26; i++) { float y = -80 + i * 6.4f, w = 206 * (float)Math.Sqrt(Math.Max(0, 1 - y * y / 10000)); float x = q.Next(-(int)w, (int)w + 1) * 0.8f; c.Stroke(1.6f, 1.6f, x - 14, y, x, y + 1.6f, x + 16, y).Fill(0xFFE8FCF8); } Stones(c, q, 34, Rock);
        });
        Pool("pool_nether", Steps(0x1A1E34, 0x222A46, 0x2E3A58, 0x3E4E6C), 0x4A4658, 0x5E5870, 35, (c, q) => { Reeds(c, q, 30, Ramp.Of(0x7A7490), false); Stones(c, q, 12, Ramp.Of(0x6A6680)); });
    }

    // ---- fish ----

    sealed class FishLook { public Ramp Body, Fin; public float Long = 40, High = 15; public string Tail = "fork"; public bool Eel; public Action<PixelCanvas> More; }

    /// <summary>Swims to the right, its middle at 0, 0.</summary>
    static void DrawFish(PixelCanvas c, FishLook f)
    {
        float L = f.Long, H = f.High;
        if (f.Eel)
        {
            var bend = new List<float>(); for (int i = 0; i <= 14; i++) { float q = i / 14f; bend.Add(-L + 2 * L * q); bend.Add((float)Math.Sin(q * 7.4f + 0.6f) * 9 * (1 - q * 0.3f) - 3); } c.Stroke(H * 0.4f, H * 1.15f, bend.ToArray()).Shade(f.Body, 0.6f, true); 
            c.Oval(L - 1, 1, 2.4f, 2.4f).Fill(0xFFF8F0D0); c.Oval(L, 1, 1.3f, 1.3f).Fill(0xFF1E1A28); f.More?.Invoke(c); return;
        }
        float t = -L * 0.72f;
        if (f.Tail == "fork") c.Poly(t, -3, -L * 1.12f, -H * 0.95f, -L * 0.98f, 0, -L * 1.12f, H * 0.95f, t, 3).Shade(f.Fin, 0.4f, true);
        else if (f.Tail == "fan") c.Blob(t, -3, -L * 0.98f, -H * 0.8f, -L * 1.12f, 0, -L * 0.98f, H * 0.8f, t, 3).Shade(f.Fin, 0.4f, true);
        else if (f.Tail == "veil") { c.Blob(t, -4, -L * 1.0f, -H, -L * 1.3f, -H * 0.7f, -L * 1.1f, 0, -L * 1.36f, H * 1.1f, -L * 0.96f, H * 0.9f, t, 4).Shade(f.Fin, 0.6f, true); }
        c.Blob(-L * 0.42f, -H * 0.7f, -L * 0.1f, -H * 1.45f, L * 0.34f, -H * 1.3f, L * 0.4f, -H * 0.6f).Shade(f.Fin, 0.4f, true);
        c.Blob(-L * 0.05f, H * 0.7f, -L * 0.22f, H * 1.4f, L * 0.1f, H * 1.2f, L * 0.2f, H * 0.6f).Shade(f.Fin.Darker(0.1f), 0.4f, true);
        c.Blob(-L * 0.82f, -H * 0.22f, -L * 0.3f, -H * 0.8f, L * 0.3f, -H, L * 0.82f, -H * 0.5f, L, 1, L * 0.8f, H * 0.6f, L * 0.2f, H, -L * 0.36f, H * 0.7f, -L * 0.82f, H * 0.22f).Shade(f.Body, 0.75f, true);
        c.Stroke(H * 0.4f, 2, L * 0.7f, H * 0.62f, L * 0.1f, H * 0.86f, -L * 0.5f, H * 0.42f).Within().Fill(f.Body.Shine);
        for (int i = 0; i < 4; i++) c.Stroke(1.2f, 1.2f, Arc(L * (0.3f - i * 0.22f), -1, 5, H * 0.45f, -80, 80, 0, 6)).Within().Fill(f.Body.Dark);
        c.Stroke(1.6f, 1.6f, Arc(L * 0.54f, 0, 5, H * 0.6f, -80, 80, 0, 6)).Within().Fill(f.Body.Line);
        f.More?.Invoke(c);
        c.Oval(L * 0.74f, -H * 0.2f, 3.6f, 3.6f).Fill(0xFFF8F0D0); c.Oval(L * 0.77f, -H * 0.2f, 2, 2).Fill(0xFF1E1A28);
    }

    static Dictionary<string, FishLook> FishLooks()
    {
        void Spots(PixelCanvas c, uint ink, float s, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) c.Oval(xy[i], xy[i + 1], s, s).Within().Fill(ink); }
        void Bars(PixelCanvas c, uint ink, float w, float h, params float[] xs) { foreach (float x in xs) c.Stroke(w, w * 0.6f, x, -h, x - 2, h * 0.5f).Within().Fill(ink); }
        void Scars(PixelCanvas c, float x, float y) { for (int i = 0; i < 4; i++) c.Stroke(1.4f, 1.4f, x - i * 4, y - 2, x - i * 4 + 1, y + 3).Within().Fill(0xFFF4D8D0); }
        void Tag(PixelCanvas c, float x, float y) { c.Stroke(1.2f, 1.2f, x, y, x + 2, y + 8).Fill(0xFFE8DCC0); c.Box(x - 3, y + 8, 10, 7).Shade(Copper, 0.8f, true); c.Stroke(1, 1, x - 1, y + 11, x + 5, y + 11).Fill(Copper.Line); }
        var d = new Dictionary<string, FishLook>
        {
            ["perch"] = new FishLook { Body = Ramp.Of(0x7E8A4A), Fin = Ramp.Of(0x5E6A3E), Long = 32, High = 16, Tail = "fan", More = c => { Spots(c, 0xFF3A4030, 4, -18, 0); for (int i = 0; i < 6; i++) c.Stroke(2, 1, -10 + i * 4, -18, -13 + i * 4, -27).Fill(0xFF4A5434); } },
            ["carp"] = new FishLook { Body = Ramp.Of(0xE08A3C), Fin = Ramp.Of(0xC8503A), Long = 40, High = 17, More = c => { foreach (float y in new[] { 5f, 8f }) c.Stroke(1.6f, 1, 38, y - 2, 44, y + 5).Fill(0xFF8A4A30); Spots(c, 0xFFF8E8C8, 6, -4, -8, 12, -10); } },
            ["eel"] = new FishLook { Body = Ramp.Of(0xC89A3E), Fin = Ramp.Of(0xE8CC78), Long = 44, High = 9, Eel = true },
            ["goby"] = new FishLook { Body = Ramp.Of(0x8A7460), Fin = Ramp.Of(0x6E5A4C), Long = 35, High = 12, Tail = "fan", More = c => { Spots(c, 0xFF5A4840, 3.4f, -14, -4, -2, 2, 8, -5, -22, 3); c.Oval(28, -11, 5, 5).Shade(Ramp.Of(0x8A7460), 0.6f, true); } },
            ["mullet"] = new FishLook { Body = Ramp.Of(0x8EA4B8), Fin = Ramp.Of(0x6A8098), Long = 42, High = 11, More = c => { for (int i = -1; i < 2; i++) c.Stroke(1.4f, 1.4f, -30, i * 3.6f - 2, 18, i * 4 - 3).Within().Fill(0xFF5E7890); } },
            ["scat"] = new FishLook { Body = Ramp.Of(0xB09A5A), Fin = Ramp.Of(0x7A6A4A), Long = 30, High = 23, Tail = "fan", More = c => Spots(c, 0xFF3E3428, 3.4f, -12, -10, -2, -14, 8, -8, -8, 2, 4, 3, -16, 6, 0, 12, 12, 8) },
            ["goldfish"] = new FishLook { Body = Ramp.Of(0xF0783C), Fin = Ramp.Of(0xF8B06A), Long = 27, High = 17, Tail = "veil", More = c => { c.Poly(-40, 4, -34, 8, -40, 14).Erase(); c.Poly(-36, -14, -30, -9, -38, -8).Erase(); } },
            ["snakehead"] = new FishLook { Body = Ramp.Of(0x5A5E4A), Fin = Ramp.Of(0x44483C), Long = 45, High = 11, Tail = "fan", More = c => { Bars(c, 0xFF2E3230, 6, 10, -24, -12, 0, 12); c.Stroke(5, 3, -26, -10, 0, -14, 22, -11).Shade(Ramp.Of(0x44483C), 0.4f, true); } },
            ["lampfish"] = new FishLook { Body = Ramp.Of(0x4E4A86), Fin = Ramp.Of(0x6E6AB0), Long = 34, High = 14, More = c => { c.Blob(-12, 2, 4, 0, 20, 4, 8, 13, -8, 12).Within().Fill(0xFFF8B84A); c.Oval(4, 7, 7, 4).Within().Fill(0xFFFFF0B0); } },
            ["stonecling"] = new FishLook { Body = Ramp.Of(0x8C9094), Fin = Ramp.Of(0x6E747C), Long = 32, High = 11, Tail = "fan", More = c => { Spots(c, 0xFF5E646C, 4, -16, -3, -4, -6, 8, -2, 2, 4); c.Oval(30, 7, 7, 4).Shade(Ramp.Of(0xC89A94), 0.4f, true); } },
            ["frost"] = new FishLook { Body = new Ramp(0xFF6A9AB4, 0xFF9CC8DC, 0xFFC8E8F4, 0xFFE4F8FC, 0xFFFFFFFF), Fin = Ramp.Of(0xBCE4F0), Long = 39, High = 12, More = c => { c.Stroke(1.6f, 1.6f, -26, 0, 20, -1).Within().Fill(0xFF7AA8C0); for (int i = 0; i < 7; i++) c.Stroke(1.2f, 1.2f, -20 + i * 6, -6, -23 + i * 6, 5).Within().Fill(0xFF8AB8CC); } },
            ["pinefish"] = new FishLook { Body = Ramp.Of(0x4A7A58), Fin = Ramp.Of(0x355E48), Long = 42, High = 9, More = c => { for (int i = 0; i < 9; i++) c.Stroke(1.4f, 1, -28 + i * 6, -6, -33 + i * 6, -16).Fill(i % 2 == 0 ? 0xFF6EA06E : 0xFF3E6A4E); } },
            ["cloudfish"] = new FishLook { Body = Ramp.Of(0xE4E8F8), Fin = Ramp.Of(0xC4D0F0), Long = 31, High = 17, Tail = "veil", More = c => { foreach (var (x, y, r) in new[] { (-14f, -14f, 8f), (0f, -19f, 9f), (13f, -14f, 7f) }) c.Oval(x, y, r, r * 0.8f).Shade(Ramp.Of(0xF4F6FF), 0.7f, true); } },
            ["kitefish"] = new FishLook { Body = Ramp.Of(0xE87A4A), Fin = Ramp.Of(0xF4C860), Long = 36, High = 11, More = c => { c.Poly(-18, -4, 4, -36, 20, -6).Shade(Ramp.Of(0xF4C860), 0.5f, true); c.Poly(-14, 6, 6, 30, 20, 5).Shade(Ramp.Of(0xE8A848), 0.5f, true); c.Stroke(1.6f, 1.6f, -40, 2, -47, 12, -40, 20, -46, 28).Fill(0xFFF4ECD8); } },
            ["bellfish"] = new FishLook { Body = Ramp.Of(0xD9A648), Fin = Ramp.Of(0xB07A34), Long = 29, High = 20, Tail = "fan", More = c => { c.Stroke(2, 2, -14, -10, -12, 12).Within().Fill(0xFF8A5A28); c.Stroke(3, 3, 6, 10, 6, 20).Fill(0xFF6A4424); c.Oval(6, 22, 4, 4).Shade(Rock, 0.6f, true); } },
            ["paperfish"] = new FishLook { Body = Ramp.Of(0xF0E6CC), Fin = Ramp.Of(0xE0D0AC), Long = 34, High = 14, More = c => { c.Stroke(1.4f, 1.4f, -24, 0, 0, -11, 24, -4).Within().Fill(0xFFB8A47C); c.Stroke(1.4f, 1.4f, 0, -11, 2, 12).Within().Fill(0xFFB8A47C); c.Stroke(2, 2, 10, 6, 16, 9).Within().Fill(0xFFC8483A); } },
            ["letterfish"] = new FishLook { Body = Ramp.Of(0xD8CCB4), Fin = Ramp.Of(0x7A7490), Long = 40, High = 13, More = c => { for (int i = 0; i < 6; i++) { float x = -24 + i * 7; c.Stroke(1.4f, 1.4f, x, -6, x + 3, -4, x, -1).Within().Fill(0xFF3A3450); c.Stroke(1.4f, 1.4f, x + 1, 2, x + 1, 6).Within().Fill(0xFF3A3450); } } },
            ["sighfish"] = new FishLook { Body = Ramp.Of(0x6E8098), Fin = Ramp.Of(0x9CB0C4), Long = 36, High = 17, Tail = "veil", More = c => { c.Stroke(1.6f, 1.6f, 23, -8, 28, -6).Within().Fill(0xFF2E3448); foreach (var (x, y, r) in new[] { (44f, -8f, 4f), (50f, -16f, 3f) }) c.Oval(x, y, r, r).Fill(0xFFDCE8F4); } },
            // The old ones.
            ["moss"] = new FishLook { Body = Ramp.Of(0x6A6248), Fin = Ramp.Of(0x4E5A3A), Long = 46, High = 21, Tail = "fan", More = c => { Mossy(c, -6, -12, 34, 11, 311); c.Blob(-30, -12, -10, -24, 14, -22, 26, -12, 0, -8).Within().Shade(Ramp.Of(0x7E9A48), 0.5f); Scars(c, 40, 8); Tag(c, 43, 5); } },
            ["brine"] = new FishLook { Body = Ramp.Of(0xC4C8CC), Fin = Ramp.Of(0x8E9AA4), Long = 47, High = 17, More = c => { var q = new Random(7); for (int i = 0; i < 26; i++) c.Oval(q.Next(-36, 32), q.Next(-14, 6), 2, 1.6f).Within().Fill(0xFFFFFFFF); Scars(c, 40, 7); Tag(c, 44, 4); } },
            ["bare"] = new FishLook { Body = Ramp.Of(0x5A3E56), Fin = Ramp.Of(0xB0503E), Long = 42, High = 24, Tail = "veil", More = c => { c.Oval(2, 10, 24, 11).Within().Shade(Ramp.Of(0xE8C89A), 0.8f); c.Stroke(1.6f, 1.6f, -20, 8, 24, 6).Within().Fill(0xFFB0503E); Scars(c, 38, 9); Tag(c, 40, 5); } },
            ["mist"] = new FishLook { Body = new Ramp(0xFF8AA4BC, 0xFFB4CCDC, 0xFFD4E4EE, 0xFFECF6FA, 0xFFFFFFFF), Fin = new Ramp(0xFF9CB4C8, 0xFFBCD0E0, 0xFFD8E6F0, 0xFFEEF6FA, 0xFFFFFFFF), Long = 47, High = 18, Tail = "veil", More = c => { foreach (int i in new[] { 0, 1, 2 }) c.Stroke(2, 1, -34, -8 + i * 7, 0, -10 + i * 8, 24, -6 + i * 6).Within().Fill(0xFFF8FCFF); Scars(c, 41, 7); Tag(c, 44, 4); } },
            ["mutebell"] = new FishLook { Body = Ramp.Of(0x8A8A5A), Fin = Ramp.Of(0x6A5A3A), Long = 38, High = 27, Tail = "fan", More = c => { c.Stroke(3, 3, -22, -18, -20, 20).Within().Fill(0xFF5A5234); c.Stroke(3, 3, -14, -22, -12, 23).Within().Fill(0xFFB8A860); Mossy(c, 4, -14, 24, 12, 313); c.Stroke(4, 4, 8, 22, 8, 32).Fill(0xFF4A3A2A); c.Stroke(1.6f, 1.6f, 2, 30, 14, 26, 2, 34).Fill(0xFFE8DCC0); Tag(c, 36, 6); } },
            ["nameless"] = new FishLook { Body = new Ramp(0xFF1A1A2C, 0xFF262842, 0xFF34385A, 0xFF4A5278, 0xFF7A88B0), Fin = new Ramp(0xFF1A1A2C, 0xFF22243A, 0xFF2C304E, 0xFF3E4668, 0xFF5A668C), Long = 48, High = 20, Tail = "veil", More = c => { c.Oval(20, -3, 14, 12).Within().Fill((x, y, old) => Noise(x / 3f, y / 3f, 314) > 0.5f ? 0xFF1A1A2C : 0xFF2A2C46); Tag(c, 44, 6); } }
        };
        return d;
    }

    static void FishAll()
    {
        var olds = new HashSet<string> { "moss", "brine", "bare", "mist", "mutebell", "nameless" };
        foreach (var kv in FishLooks())
        {
            FishLook f = kv.Value; bool old = olds.Contains(kv.Key);
            Prop("fish_" + kv.Key, -66, -42, 58, 38, c => DrawFish(c, f), 0, "lit", true, null, old ? 1.7f : 0.8f);
            if (!old) Item("fish_" + kv.Key, c => { c.Set(0, 0, 16); DrawFish(c, f); c.Reset(); });
        }
        // Seen from above, and only just.
        for (int k = 0; k < 3; k++)
        {
            float s = new[] { 0.55f, 0.85f, 1.35f }[k];
foreach (bool pale in new[] { false, true }) { uint ink = pale ? 0x80A4C0E8 : 0xA0101C30; Prop((pale ? "fish_glint_" : "fish_shadow_") + k, -62, -20, 50, 20, c => { c.Blob(-34, -3, -8, -11, 22, -10, 42, 0, 22, 10, -8, 11, -34, 3).Fill(ink); c.Poly(-32, -2, -56, -13, -48, 0, -56, 13, -32, 2).Fill(ink); }, 0, "lit", false, null, s); } // pale ones for black water
        }
        Prop("fish_float", -8, -20, 8, 8, c => { c.Stroke(2, 2, 0, -8, 0, -18).Fill(0xFFE8DCC0); c.Oval(0, 0, 6, 7).Shade(Cloth, 0.7f, true); c.Oval(0, -4, 6, 4).Within().Fill(0xFFD8483A); }, 0);
    }

    static void AnglingThings()
    {
        // The rod somebody left, leaning out over the water to the right.
        Prop("rod_bank", -26, -150, 112, 14, c =>
        {
            c.Stroke(5, 1.6f, -8, 8, 30, -62, 70, -116, 100, -142).Shade(CaneRod, 0.5f, true); for (int i = 1; i < 6; i++) { float t = i / 6f; c.Stroke(2, 2, -8 + t * 96, 5 - t * 134, -5 + t * 96, 8 - t * 134).Fill(CaneRod.Dark); }
            c.Oval(-8, 8, 11, 5).Shade(Ramp.Of(0x7A6448), 0.5f, true); foreach (var (x, y) in new[] { (-16f, 6f), (0f, 9f) }) c.Oval(x, y, 6, 4).Shade(Rock, 0.6f, true); for (int i = 0; i < 4; i++) c.Stroke(1.6f, 1.6f, -4 + i * 3, -2 - i * 5, 0 + i * 3, 1 - i * 5).Fill(0xFF8A3A34); // four notches near the butt
            c.Stroke(1, 1, 100, -142, 106, -96, 104, -58).Fill(0xFFD8DCE4);
        }, 14);
        Prop("angler_seat", -58, -60, 58, 18, c =>
        {
            // Two stools, and only one of them is ever sat on. A basket with nothing in it.
            foreach (int m in new[] { -1, 1 }) { float x = m * 30; foreach (int k in new[] { -1, 1 }) c.Stroke(5, 4, x + k * 12, -14, x + k * 15, 8).Shade(HomeWood.Darker(0.25f), 0.4f, true); c.Oval(x, -16, 20, 7).Shade(m < 0 ? HomeWood.Darker(-0.1f) : HomeWood.Darker(0.1f), 0.6f, true); c.Oval(x, -17, 11, 3).Within().Fill(HomeWood.Lite); }
            c.Blob(-12, 10, -16, -10, -9, -20, 9, -20, 16, -10, 12, 10).Shade(Wicker, 0.7f, true); for (int i = 0; i < 4; i++) c.Stroke(1.4f, 1.4f, -14, -12 + i * 6, 0, -10 + i * 6, 14, -12 + i * 6).Within().Fill(Wicker.Dark); c.Oval(0, -20, 9, 3).Fill(0xFF3A2A28); c.Stroke(2.4f, 2.4f, Arc(0, -20, 12, 16, 180, 360)).Shade(Wicker.Darker(0.2f), 0.4f, true);
        }, 44);
    }

    static void AnglingItems()
    {
        Item("head_angler", c => { foreach (int i in new[] { 1, 0 }) c.Poly(0, -34 + i * 9, 6, -30 + i * 9, 44, 10 + i * 8, 36, 17 + i * 8, 0, 22 + i * 8, -36, 17 + i * 8, -44, 10 + i * 8, -6, -30 + i * 9).Shade(i == 1 ? Ramp.Of(0x7E8A4A) : Ramp.Of(0xC8B468), 0.5f, true); for (int i = -2; i <= 2; i++) c.Stroke(1.4f, 1.4f, i * 2, -28, i * 17, 18).Within().Fill(0xFF8A7A40); c.Stroke(3, 3, 20, 20, 24, 34, 20, 40).Fill(0xFFC8383A); });
        Item("hands_linecut", c => { c.Blob(-22, 40, -26, 4, -22, -18, 16, -20, 24, 2, 22, 40).Shade(Ramp.Of(0xB89A74), 0.6f, true); for (int i = 0; i < 4; i++) c.Stroke(11, 9, -17 + i * 11, -14, -19 + i * 12, -36 + Math.Abs(i - 1) * 4).Shade(Ramp.Of(0xB89A74), 0.4f, true); c.Stroke(12, 9, 20, 6, 36, -8).Shade(Ramp.Of(0xB89A74), 0.4f, true); foreach (var (y, k) in new[] { (-6f, 5f), (2f, -4f), (10f, 6f), (17f, -3f) }) c.Stroke(1.8f, 1.8f, -22, y, 20, y + k).Within().Fill(0xFF6A5038); c.Box(-12, 20, 20, 14).Within().Shade(Ramp.Of(0x7E9AA8), 0.4f, true); for (int i = 0; i < 5; i++) c.Stroke(1.4f, 1.4f, -12 + i * 5, 18, -10 + i * 5, 22).Fill(0xFFF4ECD8); });
        Item("charm_goosefloat", c => { c.Set(0, 0, 18); c.Blob(0, -44, 9, -26, 8, 4, 3, 20, -3, 20, -8, 4, -9, -26).Shade(Ramp.Of(0xF0E8CC), 0.5f, true); c.Stroke(1.6f, 1.6f, 0, -40, 0, 20).Within().Fill(0xFFB8A880); for (int i = 0; i < 6; i++) foreach (int m in new[] { -1, 1 }) c.Stroke(1.2f, 1.2f, 0, -28 + i * 7, m * 8, -34 + i * 7).Within().Fill(0xFFD0C4A0); c.Oval(0, 18, 8, 8).Shade(Scarlet, 0.7f, true); c.Stroke(2.4f, 2.4f, 0, 26, 0, 42).Fill(0xFF6A4A34); c.Reset(); });
        Item("charm_straighthook", c => { c.Set(0, 0, 35); c.Stroke(5, 2, 0, -30, 0, 40).Shade(Iron.Darker(-0.3f), 0.9f, true); c.Stroke(4, 4, Arc(0, -36, 6, 6, 0, 360)).Shade(Iron.Darker(-0.2f), 0.7f, true); c.Stroke(2, 1, 1, 30, 8, 20).Fill(Iron.Lite); c.Reset(); c.Stroke(1.6f, 1.6f, 18, -30, 34, -20, 22, -6, 38, 6).Fill(0xFFE8DCC0); });
        Item("ring_lineknot", c => { Hoop(c, Ramp.Of(0xE4DCC4), 7, 0, 6, 28, 28); Hoop(c, Ramp.Of(0xC8BC9C), 5, 3, 9, 28, 28); c.Stroke(6, 6, Arc(-7, -24, 9, 7, 0, 360)).Shade(Ramp.Of(0xE4DCC4), 0.7f, true); c.Stroke(6, 6, Arc(8, -24, 9, 7, 0, 360)).Shade(Ramp.Of(0xE4DCC4), 0.7f, true); c.Stroke(3, 2, 12, -30, 24, -42).Fill(0xFFE4DCC4); });
        Item("belt_emptybook", c => { c.Stroke(9, 9, -44, 16, 0, 24, 44, 14).Shade(Leather0, 0.5f, true); c.Set(0, -2, -8); c.Box(-24, -30, 48, 54).Shade(Ramp.Of(0x4E6E7A), 0.4f, true); c.Box(-18, -26, 40, 48).Shade(Ramp.Of(0xF0EADC), 0.2f, true); for (int i = 0; i < 6; i++) c.Stroke(1.2f, 1.2f, -12, -18 + i * 7, 14 - i % 3 * 6, -18 + i * 7).Within().Fill(0xFFDCD4C0); c.Reset(); c.Stroke(3, 3, 0, -34, 4, 30).Fill(0xFFC8743C); });
    }
    static readonly Ramp Leather0 = Ramp.Of(0x7A5038);

    /// <summary>things: every fish and thing on one sheet. pool: somebody at the water, a file.</summary>
    static void AnglingScene(string what, string file)
    {
        Everything();
        if (what == "things")
        {
            PixelCanvas t = Paper(760, 700, 0xFF8A8496); int x = 8, y = 8, row = 0; foreach (var kv in made) { string k = kv.Key; if (!(k.StartsWith("fish_") || k.StartsWith("item_fish_") || k.StartsWith("pool") || k == "rod_bank" || k == "angler_seat" || k == "item_head_angler" || k == "item_hands_linecut" || k == "item_charm_goosefloat" || k == "item_charm_straighthook" || k == "item_ring_lineknot" || k == "item_belt_emptybook")) continue; if (kv.Value.C.W > 200) continue; if (x + kv.Value.C.W > 752) { x = 8; y += row + 8; row = 0; } Lay(t, kv.Value.C, x, y); x += kv.Value.C.W + 10; row = Math.Max(row, kv.Value.C.H); } Png(file, t.Px, t.W, t.H, 2); return;
        }
        var lands = new[] { ("plain_floor", "pool", 0xFF8A9A5A), ("coast", "pool_salt", 0xFFC8B48A), ("town", "pool_dark", 0xFF6A6678), ("mount", "pool_clear", 0xFF8E9A8E), ("nether", "pool_nether", 0xFF4E4A62) };
        const int W = 420, H = 230; PixelCanvas s = Paper(W * 2, H * 3, 0xFF2A2436); int n = 0; var looks = FishLooks(); string[] shown = { "carp", "scat", "lampfish", "pinefish", "sighfish", "kitefish" };
        for (n = 0; n < 6; n++)
        {
            int ox = n % 2 * W, oy = n / 2 * H; uint floor = n < 5 ? lands[n].Item3 : 0xFFB8CCE8; for (int py = 0; py < H - 4; py++) for (int px = 0; px < W - 4; px++) { float v = Noise(px / 14f, py / 8f, 50 + n); s.Put(ox + px, oy + py, Ink.Mix(floor, n == 5 ? 0xFFFFFFFF : 0xFF2A2A30, v * (n == 5 ? 0.7f : 0.22f) + (n == 5 && px < 130 ? 0 : 0))); }
            int Sx(float px) => ox + 96 + (int)(px * Ppu); int Sy(float py) => oy + 136 - (int)(py * Ppu); void Lay2(string name, float px, float py) { Art p = made[name]; Lay(s, p.C, Sx(px) - (int)p.X, Sy(py) - (int)p.Y); }
            if (n < 5) Lay2(lands[n].Item2, World.PoolOff, 0); else for (int py = 0; py < H - 4; py++) for (int px = 0; px < 128 + (int)(Noise(py / 9f, 1, 9) * 16); px++) s.Put(ox + px, oy + py, Ink.Mix(0xFF8AA06A, 0xFF4A5A4A, Noise(px / 14f, py / 8f, 77) * 0.5f));
            string ink = n == 2 || n == 4 ? "fish_glint_" : "fish_shadow_"; Lay2(ink + "0", 2.4f, 0.5f); Lay2(ink + "1", 4.1f, -0.4f); Lay2(ink + "2", 3.3f, 0.1f); Lay2("fish_float", 3.7f, 0.1f); Lay2("fish_" + shown[n], 1.6f, 1.35f);
            if (n == 1) { Lay2("angler_seat", -0.9f, -1.2f); }
            PixelCanvas b = Person(Wardrobe.Self("sex." + (n % 2 == 0 ? "female" : "male"), "face.gentle", "skin_tone.fair", n % 2 == 0 ? "hair.half_up" : "hair.topknot", "build.even", "outer.wide_sleeve"), new Pose { Facing = Facing.Right, Time = 1 }); Lay(s, b, Sx(0) - b.W / 2, Sy(0) - b.H + 12);
            float hx = Sx(0.28f), hy = Sy(0.78f), tx = Sx(1.55f), ty = Sy(2.0f), fx = Sx(3.7f), fy = Sy(0.35f);
            for (int i = 0; i <= 200; i++) { float t = i / 200f; float x = hx + (tx - hx) * t, y = hy + (ty - hy) * (1 - (1 - t) * (1 - t * 0.4f)); s.Put((int)x, (int)y, 0xFF8A6A38); if (t < 0.5f) s.Put((int)x, (int)y + 1, 0xFF5A4228); s.Put((int)(tx + (fx - tx) * t), (int)(ty + (fy - ty) * t + Math.Sin(t * Math.PI) * 12), 0xFFE4E8F0); }
        }
        Png(file, s.Px, s.W, s.H, 2);
    }
}
