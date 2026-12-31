using System;
using System.Collections.Generic;
using VanDao;
using VanDao.Core;

static partial class ArtGen
{
    static void Everything() { Grounds(); Props(); PlainArt(); CoastArt(); TownArt(); VeinArt(); AlchemyArt(); OpeningArt(); HaulArt(); GreatArt(); SkyArt(); FeudArt(); SoulArt(); SpellArt(); BeastArt(); FortuneArt(); MountArt(); NetherArt(); DreamArt(); KarmaArt(); AdeptArt(); TerrainArt(); SteleArt(); MarketArt(); ArenaArt(); HomeArt(); AnglingArt(); FameArt(); HurtArt(); Icons(); SpellIcons(); BeastIcon(); }

    /// <summary>A place put together roughly as the game shows it, without light or weather.</summary>
    static void SceneSheet(string place, string file)
    {
        if (place == "boat" || place == "landing") { OpeningScene(place, file); return; }
        Everything();
        const int W = 800, H = 450;
        PixelCanvas s = Paper(W, H), all = made["ground" + (place == "landing" ? "" : "_" + place)].C;
        const float Cx = 8.6f, Cy = 4.6f; // the middle of the view, in the units of the game
        int X(float x) => (int)Math.Round((x - Cx) * 42) + W / 2;
        int Y(float y) => H / 2 - (int)Math.Round((y - Cy) * 42);
        void Put(string name, float x, float y) { Art p = made[name]; Lay(s, p.C, X(x) - (int)Math.Round(p.X), Y(y) - (int)Math.Round(p.Y)); }
        Put("ground" + (place == "landing" ? "" : "_" + place), 0, 0);
        var things = new List<(float y, Action draw)>();
        void Thing(string name, float x, float y) => things.Add((y, () => Put(name, x, y)));
        void Who(Look k, float x, float y, Facing f, float angle = 99) => things.Add((y, () => { PixelCanvas c = Person(k, new Pose { Facing = f, Time = 2.3f, HasBlade = k.Weapon != null, BladeAngle = angle == 99 ? Puppet.RestAngle(f) : angle }); Lay(s, made["shadow"].C, X(x) - 17, Y(y) - 7); Lay(s, c, X(x) - (int)c.OriginX, Y(y) - (int)c.OriginY); }));
        if (place == "landing")
        {
            Thing("boat", 2.7f, 9.55f); foreach (var (x, y) in new[] { (0.7f, 8.3f), (16.6f, 8.2f) }) { Thing("lamp_post", x, y); things.Add((y - 0.01f, () => Put("lantern_lit", x + 0.285f, y + 1.2f))); }
            for (int i = 0; i < 7; i++) Thing("reeds_" + i % 3, 6.6f + i * 1.65f, 9.6f);
            foreach (var (x, y) in new[] { (5.4f, 4.8f), (8f, 7f), (14.5f, 4.4f) }) Thing("column", x, y);
            Who(Wardrobe.Ferryman, 4.1f, 7.4f, Facing.Front); Who(Wardrobe.Self("sex.female", "face.gentle", "skin_tone.fair", "hair.half_up", "build.even", "outer.wide_sleeve"), 8.6f, 3.6f, Facing.Right, 0.2f); Who(Wardrobe.Duelist, 10.9f, 4.4f, Facing.Left);
            Who(Wardrobe.Of("fisher").Look, 11.6f, 7.3f, Facing.Front); Thing("net_rack", 12.6f, 7.36f); Who(Wardrobe.Of("porter").Look, 2.6f, 3f, Facing.Front); Thing("rice_sacks", 1.7f, 3.3f); Who(Wardrobe.Of("herbalist").Look, 14.2f, 2f, Facing.Front); Who(Wardrobe.Of("healer").Look, 6.4f, 1.2f, Facing.Front); Thing("loot_basket", 9.7f, 1.2f);
        }
        else
        {
            foreach (var (n, x, y) in new[] { ("wild_tree", 2.6f, 5.4f), ("wild_tree_2", 5.4f, 6.4f), ("wild_tree_1", 11.6f, 6f), ("wild_tree", 15.4f, 4.6f), ("wild_tree_2", 14f, 1f), ("wild_tree_1", 1.6f, 1.4f), ("wild_root", 7.4f, 2.2f), ("wild_event_0", 10.7f, 1.4f), ("wild_post", 6.6f, 5.2f), ("foe_wisp", 12.6f, 4.4f), ("foe_boar", 10.8f, 3.4f), ("loot_shrine", 4f, 2.2f) }) Thing(n, x, y);
            Who(Wardrobe.Self("sex.male", "face.sharp", "skin_tone.ivory", "hair.topknot", "build.even", "outer.night"), 8.4f, 3.4f, Facing.Right, 0.3f);
        }
        things.Sort((a, b) => b.y.CompareTo(a.y));
        foreach (var t in things) t.draw();
        Png(file, s.Px, W, H, 2);
    }
}
