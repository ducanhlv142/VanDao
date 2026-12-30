using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>Sheets of the beasts that the game draws by itself, to look at them without the game.</summary>
static partial class ArtGen
{
    static void LegendSheet(string file, string only)
    {
        PixelCanvas s = Paper(900, only == "all" ? 1700 : only is "west" or "keepers" ? 720 : 760, 0xFF5E7058); int x = 4, y = 4, tall = 0; foreach (var kv in only == "keepers" || Divine.Wardens9().ContainsKey(only) ? Divine.Wardens9() : Divine.Legends())
        {
            if (only != "all" && only != "west" && only != "keepers" && only != kv.Key) continue; if (only == "west" && !(kv.Key is "kunpeng" or "pegasus" or "griffin" or "sleipnir")) continue; bool many = only is "all" or "west" or "keepers"; if (many) x = 4; var want = new List<(int, string, float)>(); if (many) want.AddRange(new[] { (0, "stand", 0f), (0, "walk", 0.25f), (1, "stand", 0f), (1, "run", 0.25f), (3, "act", 0.25f) }); else { foreach (string g in Divine.Gaits) for (int i = 0; i < 4; i++) want.Add((1, g, i / 4f)); want.Add((0, "stand", 0)); want.Add((0, "run", 0)); want.Add((3, "stand", 0)); }
            foreach (var (age, gait, t) in want) { if (age == 0 && Divine.Wardens9().ContainsKey(kv.Key)) continue; var (c, _, _) = Divine.Legend(kv.Value, age, gait, t); if (x + c.W > s.W) { x = 4; y += tall + 4; tall = 0; } Lay(s, c, x, y); x += c.W + 4; tall = Math.Max(tall, c.H); }
            y += tall + 4; tall = 0;
        }
        Png(file, s.Px, s.W, s.H, 2);
    }
    static void LittleSheet(string file)
    {
        PixelCanvas s = Paper(640, 860, 0xFF5E7058); int y = 6; foreach (var kv in Divine.Little()) { int x = 6, tall = 0; foreach (var (age, gait, t) in new[] { (0, "stand", 0f), (1, "stand", 0f), (1, "stand", 0.75f), (1, "walk", 0.25f), (1, "run", 0.25f), (1, "run", 0.75f), (1, "act", 0.25f), (3, "stand", 0f) }) { var (c, _, _) = Divine.Legend(kv.Value, age, gait, t); Lay(s, c, x, y); x += c.W + 10; tall = Math.Max(tall, c.H); } y += tall + 6; }
        foreach (var kv in Divine.Plainly()) { int x = 6, tall = 0; foreach (var (gait, t) in new[] { ("stand", 0f), ("walk", 0.25f), ("run", 0f), ("run", 0.5f), ("act", 0f) }) { var (c, _, _) = Divine.Legend(kv.Value, 1, gait, t); Lay(s, c, x, y); x += c.W + 8; tall = Math.Max(tall, c.H); } y += tall + 4; }
        Png(file, s.Px, s.W, s.H, 2);
    }
    /// <summary>Every colour and shape of one of them, a grown one standing and running, and the cub.</summary>
    static void FormSheet(string file, string[] ids)
    {
        PixelCanvas s = Paper(1020, 190 * ((ids.Length + 1) / 2) + 10, 0xFF5E7058); var all = Divine.Legends(); int n = 0; foreach (string id in ids) { int x = 6 + n % 2 * 510, y = 8 + n / 2 * 190; foreach (var (age, gait, t) in new[] { (0, "stand", 0f), (1, "stand", 0f), (1, "run", 0.3f) }) { var (c, _, _) = Divine.Legend(all[id], age, gait, t); Lay(s, c, x, y + Math.Max(0, 176 - c.H)); x += c.W + 2; } n++; }
        Png(file, s.Px, s.W, s.H, 2);
    }
    static void ApartSheet(string file)
    {
        PixelCanvas s = Paper(620, 760, 0xFF5E7058); int y = 6; foreach (var kv in Divine.Apart()) { int x = 6, tall = 0; foreach (var (gait, t) in kv.Key == "sphinx" ? new[] { ("stand", 0f), ("stand", 0.75f), ("act", 0f) } : new[] { ("stand", 0f), ("stand", 0.5f) }) { var (c, _, _) = Divine.Legend(kv.Value, 1, gait, t); Lay(s, c, x, y); x += c.W + 8; tall = Math.Max(tall, c.H); } y += tall + 8; }
        Png(file, s.Px, s.W, s.H, 2);
    }
    static void FortuneArt()
    {
        Ramp stone = Ramp.Of(0x9AA2B0), moss = Ramp.Of(0x7A9A5C), jade = Ramp.Of(0x7CD4B0);
        void Altar(PixelCanvas c, bool open)
        {
            c.Blob(-62, 6, -56, -8, 0, -14, 56, -8, 62, 6, 0, 16).Shade(stone.Darker(0.2f), 0.4f, true);
            c.Box(-44, -30, 88, 26).Shade(stone, 0.3f, true); foreach (int x in new[] { -26, 0, 26 }) c.Stroke(3, 3, x - 7, -10, x - 7, -22, x + 7, -22, x + 7, -14, x, -14).Within().Fill(stone.Dark);
            c.Blob(-54, -30, -50, -42, 0, -46, 50, -42, 54, -30, 0, -26).Shade(Ramp.Of(0xB8C0CC), 0.6f, true);
            foreach (var (x, y) in new[] { (-48f, -6f), (-34f, 4f), (40f, 2f), (50f, -8f), (-40f, -36f) }) c.Oval(x, y, 9, 5).Within().Shade(moss, 0.4f);
            if (open) { c.Blob(-26, -40, 26, -40, 22, -46, -22, -46).Fill(0x3A3452); c.Set(38, -52, 0.5f, 1, 1); c.Blob(-20, -6, 0, -14, 20, -6, 18, 4, -18, 4).Shade(jade, 0.7f, true); c.Reset(); return; }
            c.Blob(-24, -42, -26, -60, -12, -72, 12, -72, 26, -60, 24, -42).Shade(jade, 0.9f, true); c.Stroke(4, 4, -25, -58, 0, -54, 25, -58).Within().Shade(Brass, 0.6f); c.Oval(0, -56, 7, 7).Shade(Brass, 0.8f, true); c.Dot(0, -56, 0xFFF6C8); c.Oval(0, -76, 6, 5).Shade(Brass, 0.8f, true);
        }
        Prop("fortune_altar", -66, -88, 66, 18, c => Altar(c, false), 56, "lit", true, c => Halo(c, 0, -58, 44, 0xFFE08A));
        Prop("fortune_open", -66, -88, 66, 18, c => Altar(c, true), 56);
        Ramp bronze = Ramp.Of(0x5E9A80), venom = Ramp.Of(0x9CCC64), scale = Ramp.Of(0x2E6A48), iron = Ramp.Of(0xA8B2C4), rock = Ramp.Of(0xA8A4B4);
        Item("charm_bronzemaw", c => { c.Blob(-34, -20, -40, -44, -20, -32, 0, -36, 20, -32, 40, -44, 34, -20, 36, 14, 20, 38, -20, 38, -36, 14).Shade(bronze, 0.8f, true); foreach (int m in new[] { -1, 1 }) { c.Stroke(5, 3, m * 8, -16, m * 18, -24, m * 28, -16).Within().Fill(bronze.Lite); c.Oval(m * 17, -8, 8, 7).Shade(Brass, 0.9f, true); c.Oval(m * 16, -8, 3, 4).Fill(0x1E2A34); c.Stroke(4, 2, m * 24, 6, m * 32, 10, m * 26, 18).Within().Fill(bronze.Dark); } c.Stroke(6, 6, 0, -30, 0, 4).Within().Shade(bronze.Darker(-0.2f), 0.6f); c.Blob(-24, 14, 24, 14, 18, 32, -18, 32).Fill(0x241828); foreach (float x in new[] { -18f, -8f, 2f, 12f }) c.Poly(x, 13, x + 8, 13, x + 4, 25).Fill(0xF4EEDC); });
        Item("charm_lernapearl", c => { c.Oval(0, -2, 24, 24).Shade(venom, 1.2f, true, 0.3f, 0.64f, true); c.Oval(-8, -12, 6, 5).Fill(0xF4FFE0); c.Stroke(9, 3, -30, -20, -34, 4, -20, 26, 8, 30, 32, 16, 34, -6).Shade(scale, 0.7f, true); c.Stroke(8, 6, 34, 20, 12, 38, -14, 38).Shade(scale.Darker(-0.1f), 0.6f, true); c.Blob(-42, -22, -36, -36, -20, -38, -16, -28, -28, -16).Shade(scale.Darker(-0.2f), 0.7f, true); c.Oval(-28, -30, 3, 3).Fill(0xFF5A48); });
        Item("charm_tyrhand", c => { c.Poly(-18, 44, 18, 44, 16, 14, -16, 14).Shade(iron.Darker(0.2f), 0.6f, true); c.Blob(-20, 18, -24, -8, 22, -10, 20, 18).Shade(iron, 0.7f, true); foreach (var (x, h) in new[] { (-18f, -34f), (-6f, -44f), (6f, -44f), (18f, -36f) }) c.Stroke(9, 7, x, -6, x * 1.05f, h).Shade(iron.Darker(-0.15f), 0.7f, true); c.Stroke(9, 7, -20, 10, -36, -4, -38, -14).Shade(iron, 0.7f, true); c.Stroke(5, 5, -17, 26, 17, 26).Within().Shade(Brass, 0.7f); c.Stroke(4, 3, 0, 10, 0, -4, 0, 0, -9, -2, 9, -2).Within().Fill(0x5A6A9A); });
        Item("charm_stonelyre", c => { foreach (int m in new[] { -1, 1 }) c.Stroke(10, 7, m * 12, 32, m * 34, 10, m * 24, -20, m * 32, -42).Shade(rock, 0.7f, true); c.Stroke(8, 8, -30, -26, 30, -26).Shade(rock.Darker(-0.2f), 0.6f, true); c.Oval(0, 32, 24, 13).Shade(rock.Darker(0.1f), 0.7f, true); foreach (float x in new[] { -12f, -4f, 4f, 12f }) c.Stroke(2.4f, 2.4f, x, -24, x * 0.8f, 26).Fill(0xFFDC8A); c.Oval(0, 34, 6, 4).Within().Shade(Brass, 0.7f); });
    }
    /// <summary>Somebody on the back of each, to see whether they sit there. The ruler has a mark every ten pixels.</summary>
    static void SeatSheet(string file, int age, string gait)
    {
        PixelCanvas s = Paper(1290, 1400, 0xFF5E7058); int n = 0;
        foreach (var kv in Divine.Legends())
        {
            int x = 90 + n % 6 * 215, y = 175 + n++ / 6 * 275; var (c, px, py) = Divine.Legend(kv.Value, age, gait, 0.25f); Lay(s, c, x - px, y - py);
            PixelCanvas me = Person(Wardrobe.Self(true, true), new Pose { Facing = Facing.Right, Time = 1.3f, Lean = Mounts.Stands(kv.Key) ? 0 : 4 });
            Lay(s, me, x + (int)(Mounts.SeatOf(kv.Key, age) * 42) - (int)me.OriginX, y - (int)(Mounts.LiftOf(kv.Key, age) * 42) - (int)me.OriginY);
            if (!file.Contains("seat")) continue; // no ruler on a picture for people
            for (int i = 0; i < 12; i++) for (int k = 0; k < (i % 5 == 0 ? 8 : 4); k++) s.Put(x - 86 + k, y - i * 10, 0xFFFFFFFF);
            for (int i = -6; i <= 9; i++) for (int k = 0; k < (i == 0 ? 8 : 4); k++) s.Put(x + i * 10, y + 18 + k, 0xFFFFFFFF);
        }
        Png(file, s.Px, s.W, s.H, 1);
    }
    static void FortuneSheet(string file)
    {
        FortuneArt(); PixelCanvas s = Paper(420, 150, 0xFF5E7058); int x = 10; foreach (string n in new[] { "fortune_altar", "fortune_open", "item_charm_bronzemaw", "item_charm_lernapearl", "item_charm_tyrhand", "item_charm_stonelyre" }) { Lay(s, made[n].C, x, 30); x += made[n].C.W + 8; }
        Png(file, s.Px, s.W, s.H, 3);
    }
    static void TimeThem()
    {
        var watch = new System.Diagnostics.Stopwatch(); foreach (var kv in Divine.Legends()) { Divine.Legend(kv.Value, 1, "run", 0); watch.Restart(); for (int i = 0; i < 4; i++) Divine.Legend(kv.Value, 1, "run", i / 4f); Console.Write(kv.Key + " " + watch.ElapsedMilliseconds / 4f + "  "); } Console.WriteLine();
    }
}
