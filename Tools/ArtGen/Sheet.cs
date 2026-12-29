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

    static readonly string[] Trades = { "beastkeeper", "swordelder", "pillelder", "flagmaker", "fisher", "herbalist", "porter", "healer", "sister", "abbot", "novice", "wanderer", "collier", "seeker", "dikekeeper", "noodle", "thatcher", "drummer", "peddler", "saltmaker", "lampman", "diver", "shrinekeeper", "innkeeper", "captain", "scribe", "lanternsmith", "fence", "swordsman", "talismanist", "tinker", "anchorer", "cranekeeper", "gatechild", "sweeper", "teaseller", "sitter" };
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

    /// <summary>One thing at a time on the same person: "weapons", "robes", "small" or "sets".</summary>
    static void GearSheet(string what, string file)
    {
        var looks = new List<Look>();
        void Wear(int i, Func<Look, Look> put) => looks.Add(put(i % 2 == 0 ? Wardrobe.Self("sex.male", "face.calm", "skin_tone.ivory", "hair.topknot", "build.even", "outer.ferry_short") : Wardrobe.Self("sex.female", "face.gentle", "skin_tone.fair", "hair.half_up", "build.even", "outer.hemp")));
        int n = 0;
        if (what == "weapons") foreach (string id in Gear.Weapons.Keys) Wear(n++, k => { k.Weapon = id; k.Scabbard = Gear.Weapons[id].Sheath != null; if (!k.Scabbard) k.Habit = Habit.Plain; return k; });
        if (what == "robes") for (int sex = 0; sex < 2; sex++) foreach (string id in Gear.Robes.Keys) Wear(sex, k => { k.Robe = id; return k; });
        if (what == "small")
        {
            foreach (string id in Gear.Heads) Wear(n++, k => { k.Head = id; k.Hat = id == "head.hat"; return k; });
            foreach (string id in Gear.Hands.Keys) Wear(n++, k => { k.Hands = id; return k; });
            foreach (string id in Gear.Belts.Keys) Wear(n++, k => { k.Belt = id; return k; });
            foreach (string id in Gear.Feet.Keys) Wear(n++, k => { k.Feet = id; return k; });
            foreach (string id in Gear.Charms) Wear(n++, k => { k.Charm = id; return k; });
        }
        if (what == "sets")
        {
            Look Set(Look k, string set) { string[] s = set.Split(' '); k.Weapon = "weapon." + s[0]; k.Robe = "robe." + s[1]; k.Head = "head." + s[2]; k.Hands = "hands." + s[3]; k.Belt = "belt." + s[4]; k.Feet = "feet." + s[5]; k.Charm = "charm." + s[6]; k.Hat = s[2] == "hat"; k.Scabbard = Gear.Weapons[k.Weapon].Sheath != null; if (!k.Scabbard) k.Habit = Habit.Plain; return k; }
            foreach (string s in new[] { "harpoon eel diver net floats sedge conch", "sickle bark leaf right vine goat heron", "halberd black band inked clapper cloth redlamp", "spade raincoat hat wrap rope mud toad", "willow disciple pin cinnabar keys felt cup", "tide sail mourning diver chain clogs sealamp", "ladle quilt scholar porter hammer stilts dice", "leech moss hat glove drum field vein" }) Wear(n++, k => Set(k, s));
        }
        int cols = what == "sets" ? 4 : what == "small" ? 13 : 8, rows = (looks.Count + cols - 1) / cols;
        PixelCanvas play = Paper(looks.Count * 74 + 10, 300, 0xFF6E7A92), big = Paper(cols * 250, rows * 350, 0xFF4A5876);
        for (int i = 0; i < looks.Count; i++)
        {
            int x = 42 + i * 74;
            Stand(play, looks[i], Facing.Front, x, 90); Stand(play, looks[i], Facing.Right, x, 184); Stand(play, looks[i], Facing.Back, x, 278);
            Stand(big, looks[i], Facing.Front, 125 + i % cols * 250, 310 + i / cols * 350, true);
        }
        Png(file, play.Px, play.W, play.H, 2);
        Png(file.Replace(".png", "-gan.png"), big.Px, big.W, big.H, 1);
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
