using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

/// <summary>Pictures for people to judge. They pose and paint people with the very code the game runs.</summary>
static partial class ArtGen
{
    static readonly FigurePainter small = new FigurePainter(FigurePainter.PlayScale), large = new FigurePainter(FigurePainter.CloseScale);

    static PixelCanvas Person(Look k, Pose p, bool close = false, float settle = 1.5f, float speed = 0)
    {
        var puppet = new Puppet();
        float end = p.Time;
        for (float t = Math.Max(0, end - settle), x = 0; t < end; t += 1 / 60f, x += speed / 60)
        {
            Pose q = p; q.Time = t; q.Stride = p.Stride - (end - t) * Math.Abs(speed) * 4.2f;
            puppet.Solve(q, k, x);
        }
        puppet.Solve(p, k, speed * settle);
        FigurePainter f = close ? large : small;
        f.Paint(puppet, k, p, false);
        return f.Canvas;
    }

    static readonly string[] Trades = { "fisher", "herbalist", "porter", "healer", "sister", "abbot", "novice", "wanderer", "collier", "seeker", "dikekeeper", "noodle", "thatcher", "drummer", "peddler", "saltmaker", "lampman", "diver", "shrinekeeper", "innkeeper", "captain", "scribe", "lanternsmith", "fence", "swordsman", "talismanist", "tinker" };
    static List<Look> Everyone()
    {
        var all = new List<Look> { Wardrobe.Self(false, false), Wardrobe.Self(true, true), Wardrobe.Duelist, Wardrobe.Ferryman };
        foreach (string t in Trades) all.Add(Wardrobe.Of(t).Look);
        all.Add(Wardrobe.Watchman(0));
        return all;
    }

    static void Stand(PixelCanvas sheet, Look k, Facing f, int x, int y, bool close = false, float speed = 0, float stride = 0)
    {
        PixelCanvas c = Person(k, new Pose { Facing = f, Time = 2.3f, HasBlade = k.Weapon != null, BladeAngle = Puppet.RestAngle(f), Moving = speed != 0, Stride = stride }, close, 1.5f, speed);
        Lay(sheet, c, x - (int)c.OriginX, y - (int)c.OriginY);
    }

    static PixelCanvas Paper(int w, int h, uint c = 0xFF7F8AA0) { var s = new PixelCanvas(w, h); s.Box(0, 0, w, h).Fill(c); return s; }

    static void SheetOf(string file)
    {
        List<Look> all = Everyone();
        PixelCanvas s = Paper(all.Count * 54 + 10, 260);
        for (int i = 0; i < all.Count; i++)
        {
            int x = 30 + i * 54;
            Stand(s, all[i], Facing.Front, x, 84); Stand(s, all[i], Facing.Right, x, 166); Stand(s, all[i], Facing.Back, x, 248);
        }
        Png(file, s.Px, s.W, s.H, 3);
        PixelCanvas big = Paper(7 * 180, (all.Count + 6) / 7 * 190, 0xFF3A4660);
        for (int i = 0; i < all.Count; i++)
        {
            var one = Paper(176, 186, 0xFF4A5876);
            Stand(one, all[i], Facing.Front, 84, 186 + 100 + (int)((all[i].Tall - 1) * 170), true);
            Lay(big, one, 2 + i % 7 * 180, 2 + i / 7 * 190);
        }
        Png(file.Replace(".png", "-gan.png"), big.Px, big.W, big.H, 1);
    }

    static void SelfSheet(string file)
    {
        string[] hair = { "hair.loose_long", "hair.topknot", "hair.half_up", "hair.bun", "hair.braid", "hair.twin_buns", "hair.short" }, coat = { "outer.ferry_short", "outer.wide_sleeve", "outer.hemp", "outer.night" };
        string[] face = { "face.calm", "face.sharp", "face.gentle", "face.bold" }, tone = { "skin_tone.fair", "skin_tone.ivory", "skin_tone.honey", "skin_tone.brown" }, build = { "build.even", "build.slim", "build.sturdy", "build.tall" };
        PixelCanvas s = Paper(8 * 180, 2 * 330, 0xFF4A5876);
        for (int i = 0; i < 16; i++)
        {
            Look k = Wardrobe.Self(i % 2 == 0 ? "sex.male" : "sex.female", face[(i / 2 + i / 8) % 4], tone[i * 3 % 4], hair[i % 7], build[i / 2 % 4], coat[i % 4 ^ i / 8]);
            Stand(s, k, i < 12 ? Facing.Front : i % 2 == 0 ? Facing.Right : Facing.Back, 90 + i % 8 * 180, 310 + i / 8 * 330, true);
        }
        Png(file, s.Px, s.W, s.H, 1);
    }

    static void MoveSheet(string file)
    {
        PixelCanvas s = Paper(12 * 70, 6 * 84);
        Look me = Wardrobe.Self(false, true), foe = Wardrobe.Duelist;
        for (int i = 0; i < 12; i++)
        {
            Stand(s, me, Facing.Right, 35 + i * 70, 78, false, 4, i * (float)Math.PI / 6);
            Stand(s, me, Facing.Front, 35 + i * 70, 162, false, 0.01f, i * (float)Math.PI / 6);
            Stand(s, foe, Facing.Left, 35 + i * 70, 246, false, -3, i * (float)Math.PI / 6);
            foreach (int row in new[] { 0, 1 })
            {
                var p = new Pose { Facing = row == 0 ? Facing.Right : Facing.Front, Time = 2, HasBlade = true };
                Swing.Pose(ref p, row == 0 ? 0.1f : -1.5f, i < 5 ? i / 4f : -1, i >= 5 ? (i - 5) / 3f : -1);
                PixelCanvas c = Person(row == 0 ? me : foe, p, false, 0.3f);
                Lay(s, c, 35 + i * 70 - (int)c.OriginX, 330 + row * 84 - (int)c.OriginY);
            }
            var fall = new Pose { Facing = Facing.Front, Time = 2, Fallen = Math.Min(1, i / 8f), Wounds = 3 };
            PixelCanvas d = Person(i % 2 == 0 ? me : foe, fall, false, 0.3f);
            Lay(s, d, 35 + i * 70 - (int)d.OriginX, 494 - (int)d.OriginY);
        }
        Png(file, s.Px, s.W, s.H, 2);
    }
}
