using VanDao.Core;

// No UnityEngine here, see Puppet.cs.
namespace VanDao
{
    /// <summary>How a trade looks at its work, so it can be told apart before anyone gives a name.</summary>
    public struct Workplace
    {
        public Look Look;
        public string Prop;       // something standing on the ground beside them, or null
        public Vec2 PropAt;    // from where they work
        public Facing Facing;     // while nobody is talking to them
        public bool HandsBusy;
    }

    /// <summary>Turns an appearance recipe or a trade into sprites. The only place that knows which part id is which picture.</summary>
    public static class Wardrobe
    {
        /// <summary>False: people are drawn by Tools/ArtGen alone. True: they are cut from the paintings in Tools/ArtGen/Source. Run Tools/art.ps1 after changing it.</summary>
        public static readonly bool FromPaintings = false;

        public static Look Player(CosmeticCatalog catalog, AppearanceRecipe a) =>
            Self(catalog.ResolvePart("outer", a.OuterId) == "outer.wide_sleeve", catalog.ResolvePart("hair", a.HairId) == "hair.topknot");

        public static Look Self(bool wideSleeves, bool topknot) => new Look
        {
            Painted = FromPaintings, Body = wideSleeves ? "player_wide" : "player_short", Hair = topknot ? "topknot" : "loose", Scabbard = true, Weapon = "sword", Stance = 8, Broad = 1, Tall = 1.02f, Habit = Habit.Scabbard
        };

        public static readonly Look Duelist = new Look { Painted = FromPaintings, Body = "duelist", Hair = "duelist", Weapon = "dao", Stance = 12, Broad = 1.14f, Tall = 1.06f, Habit = Habit.Looming };
        public static readonly Look Ferryman = new Look { Painted = FromPaintings, Body = "ferryman", Hair = "ferryman", Hat = true, Pole = true, Stance = 6, Broad = 0.9f, Tall = 0.95f, Habit = Habit.Pole };

        public static readonly Look Sister = new Look { Body = "sister", Hair = "sister", Stance = 6, Broad = 0.86f, Tall = 0.94f, Habit = Habit.Folded };

        /// <summary>Only ever seen as a shadow in the rain.</summary>
        public static readonly Look Lender = new Look { Body = "abbot", Hair = "wanderer", Weapon = "sword", Stance = 7, Broad = 1, Tall = 1.1f, Habit = Habit.Plain };

        public static Workplace Of(string trade)
        {
            switch (trade)
            {
                case "fisher": return new Workplace { Look = new Look { Painted = FromPaintings, Body = "fisher", Hair = "fisher", Stance = 6.5f, Broad = 0.88f, Tall = 0.93f, Habit = Habit.Folded }, Prop = "net_rack", PropAt = new Vec2(0.95f, 0.06f), Facing = Facing.Right, HandsBusy = true };
                case "herbalist": return new Workplace { Look = new Look { Painted = FromPaintings, Body = "herbalist", Hair = "herbalist", Pack = "pack_basket", Stance = 6.5f, Broad = 0.92f, Tall = 1.05f, Habit = Habit.Strap }, Facing = Facing.Front };
                case "porter": return new Workplace { Look = new Look { Painted = FromPaintings, Body = "porter", Hair = "porter", Stance = 11, Broad = 1.2f, Tall = 0.94f, Habit = Habit.Akimbo }, Prop = "rice_sacks", PropAt = new Vec2(-0.1f, 0.42f), Facing = Facing.Front };
                case "healer": return new Workplace { Look = new Look { Painted = FromPaintings, Body = "healer", Hair = "healer", Stance = 8, Broad = 0.95f, Tall = 0.97f, Hips = FromPaintings ? 68 : 0, Back = FromPaintings ? 25 : 0, Habit = Habit.Folded }, Facing = Facing.Front };
                case "sister": return new Workplace { Look = Sister, Facing = Facing.Front };
                case "abbot": return new Workplace { Look = new Look { Body = "abbot", Hair = "abbot", Stance = 6, Broad = 1, Tall = 1.08f, Habit = Habit.Folded }, Prop = "tea_table", PropAt = new Vec2(1.05f, -0.1f), Facing = Facing.Front };
                case "novice": return new Workplace { Look = new Look { Body = "novice", Hair = "novice", Stance = 6.5f, Broad = 0.86f, Tall = 0.92f, Habit = Habit.Plain }, Facing = Facing.Right, HandsBusy = true };
                case "wanderer": return new Workplace { Look = new Look { Body = "wanderer", Hair = "wanderer", Stance = 10, Broad = 1.02f, Tall = 1, Habit = Habit.Akimbo }, Facing = Facing.Right };
                default: throw new DataException("Nobody has drawn the trade " + trade);
            }
        }

        public static Look Person(World world, string id) =>
            id == World.FerrymanId ? Ferryman : id == World.DuelistId ? Duelist : Of(world.PersonOf(id).Def.Trade).Look;

        public static SkillSkin SkinOf(CosmeticCatalog catalog, AppearanceRecipe a) => catalog.Skins.Find(s => s.Id == a.ReturningWindSkinId) ?? catalog.Skins[0];
    }
}
