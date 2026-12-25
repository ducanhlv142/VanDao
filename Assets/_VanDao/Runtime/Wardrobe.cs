using VanDao.Core;

namespace VanDao
{
    /// <summary>Turns an appearance recipe into sprites. The only place that knows which part id is which picture.</summary>
    public static class Wardrobe
    {
        public static Look Player(CosmeticCatalog catalog, AppearanceRecipe a)
        {
            bool wide = catalog.ResolvePart("outer", a.OuterId) == "outer.wide_sleeve";
            return new Look
            {
                Body = wide ? "player_wide" : "player_short", WideSleeves = wide, Scabbard = true, Weapon = "sword", Stance = 8,
                Hair = catalog.ResolvePart("hair", a.HairId) == "hair.topknot" ? "topknot" : "loose"
            };
        }

        public static readonly Look Duelist = new Look { Body = "duelist", Hair = "topknot", Weapon = "dao", Stance = 11 };
        public static readonly Look Ferryman = new Look { Body = "ferryman", Hair = "loose", Hat = true, Pole = true, Stance = 10 };

        public static SkillSkin SkinOf(CosmeticCatalog catalog, AppearanceRecipe a) => catalog.Skins.Find(s => s.Id == a.ReturningWindSkinId) ?? catalog.Skins[0];
    }
}
