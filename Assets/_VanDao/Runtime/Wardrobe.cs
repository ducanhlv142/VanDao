using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>How a trade looks at its work, so it can be told apart before anyone gives a name.</summary>
    public struct Workplace
    {
        public Look Look;
        public string Prop;       // something standing on the ground beside them, or null
        public Vector2 PropAt;    // from where they work
        public Facing Facing;     // while nobody is talking to them
        public bool HandsBusy;
    }

    /// <summary>Turns an appearance recipe or a trade into sprites. The only place that knows which part id is which picture.</summary>
    public static class Wardrobe
    {
        public static Look Player(CosmeticCatalog catalog, AppearanceRecipe a) => new Look
        {
            Body = catalog.ResolvePart("outer", a.OuterId) == "outer.wide_sleeve" ? "player_wide" : "player_short", Scabbard = true, Weapon = "sword", Stance = 8, Broad = 1,
            Hair = catalog.ResolvePart("hair", a.HairId) == "hair.topknot" ? "topknot" : "loose"
        };

        public static readonly Look Duelist = new Look { Body = "duelist", Hair = "duelist", Weapon = "dao", Stance = 11, Broad = 1.12f };
        public static readonly Look Ferryman = new Look { Body = "ferryman", Hair = "ferryman", Hat = true, Pole = true, Stance = 7, Broad = 1 };

        public static Workplace Of(string trade)
        {
            switch (trade)
            {
                case "fisher": return new Workplace { Look = new Look { Body = "fisher", Hair = "fisher", Stance = 7, Broad = 1 }, Prop = "net_rack", PropAt = new Vector2(0.95f, 0.06f), Facing = Facing.Right, HandsBusy = true };
                case "herbalist": return new Workplace { Look = new Look { Body = "herbalist", Hair = "herbalist", Pack = "pack_basket", Stance = 8, Broad = 1 }, Facing = Facing.Front };
                case "porter": return new Workplace { Look = new Look { Body = "porter", Hair = "porter", Stance = 10, Broad = 1.16f }, Prop = "rice_sacks", PropAt = new Vector2(-0.1f, 0.42f), Facing = Facing.Front };
                default: throw new DataException("Nobody has drawn the trade " + trade);
            }
        }

        public static Look Person(World world, string id) =>
            id == World.FerrymanId ? Ferryman : id == World.DuelistId ? Duelist : Of(world.Villagers.Find(v => v.Def.Id == id).Def.Trade).Look;

        public static SkillSkin SkinOf(CosmeticCatalog catalog, AppearanceRecipe a) => catalog.Skins.Find(s => s.Id == a.ReturningWindSkinId) ?? catalog.Skins[0];
    }
}
