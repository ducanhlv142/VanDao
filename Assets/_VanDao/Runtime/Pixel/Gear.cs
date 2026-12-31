using System.Collections.Generic;

namespace VanDao
{
    /// <summary>What is on the hands: how far up it goes, and which hands wear it.</summary>
    public sealed class HandWear { public Ramp Color; public bool Left = true, Right = true, Arm = true, Palm = true; }

    /// <summary>Shoes. Shin is what shows between the knee and the ankle, null for the shoe itself.</summary>
    public sealed class FootWear { public Ramp Shoe, Sole; public Ramp? Shin; public float Thick; public bool Bare; }

    /// <summary>How a weapon is kept. Without a sheath it is only ever in the hand.</summary>
    public sealed class WeaponWear { public Ramp? Sheath; public float Length = 48; }

    /// <summary>
    /// How real things look on a body, by the ids of items.p1.json. The rules never read this, and this never reads what a thing does.
    /// What everybody starts with has no look of its own: then the clothes that were chosen are what shows.
    /// </summary>
    public static class Gear
    {
        static Ramp R(int rgb, float contrast = 1) => Ramp.Of(rgb, contrast);
        static readonly Ramp Gold = R(0xD9A94A), Black = R(0x34304A), Leather = R(0x6E4A36), Bone = R(0xE9DFC8), Red = R(0xB93A3E), Hemp = R(0xC2A878), Iron = R(0x7E8AA0);

        public static readonly Dictionary<string, Garb> Robes = new Dictionary<string, Garb>
        {
            ["robe.disciple"] = new Garb { Coat = R(0x9A8F9C), Trim = R(0x7C2E40), Under = R(0xE8DCC4), Sash = R(0x7C2E40), Cord = Gold, Pants = R(0x4E4658), Boots = Black, Wrap = R(0xC7BCB0), Over = R(0x5A2E3C), Hem = 45, Worn = Worn.Panel | Worn.Tassel },
            ["robe.eel"] = new Garb { Coat = R(0x46585A, 1.15f), Trim = R(0x9DB09A), Under = R(0x2C3A40), Sash = R(0x5A4636), Cord = Hemp, Pants = R(0x3A4650), Boots = Leather, Wrap = R(0x5E7270), Over = R(0x62787A), Hem = 34, Worn = Worn.Mantle },
            ["robe.moss"] = new Garb { Coat = R(0x55603A), Trim = R(0x7E9A48), Under = R(0x3E4630), Sash = R(0x5A4A32), Cord = R(0x9DBB78), Pants = R(0x4A4C38), Boots = Leather, Wrap = R(0x6A6A44), Over = R(0x7F9C46), Torn = true, Hem = 42, Worn = Worn.Straw },
            ["robe.bark"] = new Garb { Coat = R(0x7A583C), Trim = R(0xB08E5C), Under = R(0x4A3628), Sash = R(0x5E7A3E), Cord = R(0x9DBB78), Pants = R(0x4E4034), Boots = Leather, Wrap = R(0x8C6A48), Over = R(0x96734E), Hem = 38, Worn = Worn.Mantle },
            ["robe.raincoat"] = new Garb { Coat = R(0xA48A52), Trim = R(0x6E5A34), Under = R(0x59442F), Sash = R(0x6E5638), Cord = R(0xE0C878), Pants = R(0x5E5648), Boots = Leather, Wrap = R(0x7A5F47), Over = R(0xD8B862), Hem = 38, Worn = Worn.Straw },
            ["robe.sail"] = new Garb { Coat = R(0xE6DCC2), Trim = R(0xB0603C), Under = R(0x4E7A92), Sash = R(0xB0603C), Cord = Bone, Pants = R(0x5E6E80), Boots = Leather, Wrap = R(0xCDBE9C), Over = R(0xD2C096), Hem = 40, Worn = Worn.Cape },
            ["robe.quilt"] = new Garb { Coat = R(0xB8705A), Trim = R(0xF0E0C0), Under = R(0x6A4A5E), Sash = R(0x4E6A7E), Cord = R(0xF0CF6A), Pants = R(0x54506A), Boots = Leather, Wrap = R(0x8A6A72), Over = R(0xE0B868), Sleeve = Sleeve.Wide, Hem = 38 },
            ["robe.black"] = new Garb { Coat = R(0x2C2A40), Trim = R(0x504A68), Under = R(0x1E1C2C), Sash = R(0x3E3850), Cord = R(0x7A7494), Pants = R(0x24222F), Boots = R(0x24222F), Wrap = R(0x3A3650), Over = R(0x38344E), Hem = 26, Worn = Worn.Scarf },
            ["robe.plume"] = new Garb { Coat = R(0xEEF0F6), Trim = R(0x34304A), Under = R(0xC8D4E6), Sash = R(0xC86A70), Cord = Bone, Pants = R(0x5A6484), Boots = Black, Wrap = R(0xD4DCEA), Over = R(0xF8F8FC), Sleeve = Sleeve.Wide, Hem = 46, Worn = Worn.Pelt | Worn.Panel },
            ["robe.skein"] = new Garb { Coat = R(0xE4D8C4), Trim = R(0xD8604A), Under = R(0x4E6A94), Sash = R(0xE8B848), Cord = R(0x5A8CC0), Pants = R(0x5E5470), Boots = Black, Wrap = R(0x7AA870), Over = R(0xB07AB8), Hem = 44, Worn = Worn.Net | Worn.Scarf | Worn.Tassel },
            ["robe.hundredpatch"] = new Garb { Coat = R(0x7E8A7A), Trim = R(0xC8A468), Under = R(0xE0D6BC), Sash = R(0x8A5A44), Cord = Hemp, Pants = R(0x5A5648), Boots = Leather, Wrap = R(0x8E7E62), Over = R(0xA86E56), Hem = 36, Worn = Worn.Patches | Worn.Scarf },
            ["robe.sonmon"] = new Garb { Coat = R(0x4A6E8E), Trim = R(0xF0E4C8), Under = R(0xF4EEDC), Sash = R(0xC2543E), Cord = Gold, Pants = R(0x3E4C62), Boots = Black, Wrap = R(0xD8CFB8), Over = R(0x6E9AB4), Sleeve = Sleeve.Wide, Hem = 47, Worn = Worn.Panel },
            ["robe.namecloth"] = new Garb { Coat = R(0x5E5A86), Trim = R(0xE8DCC8), Under = R(0xF0ECE4), Sash = R(0x3E3A5E), Cord = R(0xE8C878), Pants = R(0x44405E), Boots = Black, Wrap = R(0xA8A2C4), Over = R(0x8A84B0), Sleeve = Sleeve.Wide, Hem = 48, Worn = Worn.Panel },
            ["robe.lanternskin"] = new Garb { Coat = R(0xD8483A), Trim = R(0xF4C860), Under = R(0xFCE6B0), Sash = R(0x7E2A34), Cord = Gold, Pants = R(0x6A2E3E), Boots = Black, Wrap = R(0xF0A060), Over = R(0xF09048), Sleeve = Sleeve.Wide, Hem = 43 },
            ["robe.sevenowners"] = new Garb { Coat = R(0x5E7E6E), Trim = R(0xE0C080), Under = R(0xE8DCC4), Sash = R(0x9A4650), Cord = Gold, Pants = R(0x4E4A5E), Boots = Leather, Wrap = R(0xC09A70), Over = R(0x7E6A9A), Sleeve = Sleeve.Fitted, Hem = 41, Worn = Worn.Patches | Worn.Mantle }
        };

        public static readonly Dictionary<string, HandWear> Hands = new Dictionary<string, HandWear>
        {
            ["hands.wrap"] = new HandWear { Color = R(0xF0E8D8), Palm = false },
            ["hands.glove"] = new HandWear { Color = R(0x8A4E36), Right = false },
            ["hands.right"] = new HandWear { Color = R(0x8A4E36), Left = false },
            ["hands.porter"] = new HandWear { Color = R(0xB08A54) },
            ["hands.cinnabar"] = new HandWear { Color = R(0xC8362E), Arm = false },
            ["hands.tiger"] = new HandWear { Color = R(0xE09A48) },
            ["hands.thimble"] = new HandWear { Color = R(0xE0A850), Arm = false, Palm = false },
            ["hands.net"] = new HandWear { Color = R(0xCDB98A) },
            ["hands.diver"] = new HandWear { Color = R(0x5C7F8C), Arm = false },
            ["hands.inked"] = new HandWear { Color = R(0xD8D4CC) },
            ["hands.towline"] = new HandWear { Color = R(0xB08A64) },
            ["hands.bellrope"] = new HandWear { Color = R(0x6A4438) },
            ["hands.rower"] = new HandWear { Color = R(0x8A9AAC) },
            ["hands.dreamstrap"] = new HandWear { Color = R(0x6E3A2E) },
            ["hands.goldbeater"] = new HandWear { Color = R(0xF0D070), Arm = false },
            ["hands.wrapped"] = new HandWear { Color = R(0xEEE4CE) },
            ["hands.linecut"] = new HandWear { Color = R(0xB89A74) }
        };

        public static readonly Dictionary<string, FootWear> Feet = new Dictionary<string, FootWear>
        {
            ["feet.clogs"] = new FootWear { Bare = true, Sole = R(0xA9763F), Thick = 4 },
            ["feet.stilts"] = new FootWear { Bare = true, Sole = R(0xC79A5A), Thick = 9 },
            ["feet.sedge"] = new FootWear { Bare = true, Sole = R(0xB4BC6A), Thick = 2.4f },
            ["feet.felt"] = new FootWear { Shoe = R(0x7A7490), Sole = R(0xB9B4C6), Thick = 2.6f, Shin = R(0x5A5570) },
            ["feet.field"] = new FootWear { Shoe = R(0xD0B888), Sole = R(0x8A6A48), Thick = 1.2f, Shin = R(0xE6DCC4) },
            ["feet.goat"] = new FootWear { Shoe = R(0x5E4636), Sole = R(0x34283A), Thick = 2, Shin = R(0xDCCDB0) },
            ["feet.mud"] = new FootWear { Shoe = R(0x7E5E40), Sole = R(0x5A4230), Thick = 3 },
            ["feet.cloth"] = new FootWear { Shoe = R(0x34304A), Sole = R(0xF0EADC), Thick = 2.8f, Shin = R(0xE6DFD0) },
            ["feet.cloudsole"] = new FootWear { Shoe = R(0x7AA0CC), Sole = R(0xF4F4F8), Thick = 4.4f, Shin = R(0xDCE4F0) },
            ["feet.crane"] = new FootWear { Shoe = R(0xF4F4F8), Sole = R(0x34304A), Thick = 2.2f, Shin = R(0xD8504A) },
            ["feet.thirtysix"] = new FootWear { Bare = true, Sole = R(0xE8C868), Thick = 3.2f },
            ["feet.noprint"] = new FootWear { Shoe = R(0xC8CCDC), Sole = R(0x8A90AA), Thick = 1.4f, Shin = R(0xA8AEC4) },
            ["feet.fiveprints"] = new FootWear { Shoe = R(0xC8605A), Sole = R(0xF4ECDC), Thick = 2.6f, Shin = R(0xE8D0A8) },
            ["feet.onesided"] = new FootWear { Shoe = R(0x9A6E48), Sole = R(0x6E8A4A), Thick = 3.4f, Shin = R(0xD8C49A) },
            ["feet.chalked"] = new FootWear { Shoe = R(0x5E7E8E), Sole = R(0xF4F0E4), Thick = 2, Shin = R(0xE8DCC0) },
            ["feet.nightsocks"] = new FootWear { Shoe = R(0x8E8C9E), Sole = R(0xB8B6C8), Thick = 1, Shin = R(0x7A7890) }
        };

        /// <summary>Colours of the sash and of what ties it. What hangs from it is drawn by the painter.</summary>
        public static readonly Dictionary<string, (Ramp Sash, Ramp Cord)> Belts = new Dictionary<string, (Ramp, Ramp)>
        {
            ["belt.rope"] = (Hemp, R(0x8E744A)), ["belt.keys"] = (R(0x5A2A3E), Gold), ["belt.hammer"] = (Leather, R(0xC79A5A)), ["belt.vine"] = (R(0x4E7A3E), R(0x9CCB5A)), ["belt.chain"] = (R(0x3C3648), Iron),
            ["belt.drum"] = (R(0x8A4A34), Bone), ["belt.floats"] = (R(0x8E744A), R(0xE09050)), ["belt.actor"] = (R(0xC23A66), R(0xF0C85A)), ["belt.clapper"] = (R(0x4A4458), Bone), ["belt.serpent"] = (R(0x3E8A84), R(0xD86A50)), ["belt.strap"] = (R(0x8A5A34), R(0xE0B070)), ["belt.medicine"] = (R(0x9A6A48), R(0x7FA87A)), ["belt.kitecord"] = (R(0xF0E4CC), R(0xD8604A)), ["belt.anchor"] = (R(0x5A4A5E), R(0x8A94B0)), ["belt.cinder"] = (R(0x4A2E30), R(0xF08A3C)), ["belt.oldcollar"] = (R(0x9A5A3E), R(0xD9A648)), ["belt.teacloth"] = (R(0xE8E0CC), R(0x6A92A8)),
            ["belt.fortyknots"] = (R(0x5E5148), R(0xE4DCC8)), ["belt.ownname"] = (R(0x4A6A7E), R(0xF0D8A0)), ["belt.emptybook"] = (R(0x7A5038), R(0xF0EADC)), ["belt.ricebag"] = (R(0x8A6E4A), R(0xE6DCC4)), ["belt.oldmaster"] = (R(0x3A2C30), R(0xC2A878)),
            ["belt.champion"] = (R(0xC2443C), R(0xF0C870)), ["belt.linen"] = (R(0xE4E0D4), R(0xA8A498)), ["belt.fiveknots"] = (R(0xB83E42), R(0xF0D8A8)), ["belt.endlessnet"] = (R(0x2E4A66), R(0x8AC4D8)), ["belt.basketrope"] = (R(0xC8A468), R(0x7A4E30)), ["belt.fourpockets"] = (R(0x4E6E7A), R(0xE8C478))
        };

        public static readonly HashSet<string> Heads = new HashSet<string> { "head.hat", "head.band", "head.pin", "head.leaf", "head.mourning", "head.diver", "head.scholar", "head.gauze", "head.ninesouls", "head.novicecap", "head.nightwatch", "head.untied", "head.chalkpin", "head.onetoomany", "head.papershawl", "head.sweatband", "head.angler" };

        /// <summary>The colour of a stone or a band, all a hand has room for.</summary>
        public static readonly Dictionary<string, uint> Rings = new Dictionary<string, uint>
        {
            ["ring.copper"] = 0xFFD98A4E, ["ring.brother"] = 0xFFE6EDF4, ["ring.nail"] = 0xFF8E9AB4, ["ring.stone"] = 0xFFA8A49C, ["ring.straw"] = 0xFFE8D078,
            ["ring.buffalo"] = 0xFF4A3C46, ["ring.knot"] = 0xFFC8B078, ["ring.coral"] = 0xFFF0705E, ["ring.seal"] = 0xFFD83A3A, ["ring.ink"] = 0xFF2C2C54, ["ring.spoon"] = 0xFFC8E4F0, ["ring.mutebell"] = 0xFFF0C860, ["ring.stake"] = 0xFFA8784A, ["ring.calledname"] = 0xFF86B060, ["ring.sittinggrass"] = 0xFFC4B44A, ["ring.shortleash"] = 0xFFD2B884,
            ["ring.secondplace"] = 0xFFB8C0CC, ["ring.cogring"] = 0xFFD2A878, ["ring.halfname"] = 0xFFC88A4A, ["ring.splint"] = 0xFFC8B86A, ["ring.lineknot"] = 0xFFF4F0DC, ["ring.lamphook"] = 0xFFF0A048, ["ring.fare"] = 0xFFC8D0B0, ["ring.namecord"] = 0xFFE4DCF4, ["ring.lastbowl"] = 0xFFF8F0E0, ["ring.halfstone"] = 0xFFA8A0A0, ["ring.cateye"] = 0xFFB8E048, ["ring.bellcord"] = 0xFFB05038
        };

        /// <summary>Hangs from the sash on the side away from the scabbard. The painter knows each shape.</summary>
        public static readonly HashSet<string> Charms = new HashSet<string>
        {
            "charm.drumstick", "charm.bamboowhistle", "charm.windkey", "charm.goosefloat", "charm.straighthook", "charm.blanksheet", "charm.lastroll", "charm.burnt", "charm.scale", "charm.coin", "charm.cup", "charm.vein", "charm.bell", "charm.rift", "charm.heron", "charm.toad", "charm.sluice", "charm.kite",
            "charm.saltbag", "charm.conch", "charm.compass", "charm.sealamp", "charm.dice", "charm.redlamp", "charm.nightpass", "charm.puppet", "charm.cauldron", "charm.chalk", "charm.foxfire",
            "charm.raindrop", "charm.vane", "charm.letterash", "charm.lastpage", "charm.fiveflag", "charm.doublethread", "charm.teacup", "charm.dogbowl", "charm.inkstone", "charm.papercoin", "charm.handlamp",
            "charm.bronzemaw", "charm.lernapearl", "charm.tyrhand", "charm.stonelyre", "charm.darkhour", "charm.threeknocks", "charm.pebble", "charm.incense", "charm.umbrella", "charm.ledger", "charm.secondbowl", "charm.candleend", "charm.wholetally", "charm.ownmask", "charm.leftchisel", "charm.blankstone", "charm.redseal"
        };

        static readonly Ramp Usual = R(0x4A3040);
        /// <summary>"sword" and "dao" are what people carry who own no item. The rest is by item.</summary>
        public static readonly Dictionary<string, WeaponWear> Weapons = new Dictionary<string, WeaponWear>
        {
            ["sword"] = new WeaponWear { Sheath = Usual }, ["dao"] = new WeaponWear { Sheath = Usual },
            ["weapon.keeper"] = new WeaponWear { Sheath = R(0x5E4634) }, ["weapon.tide"] = new WeaponWear { Sheath = R(0x2E6E7E) }, ["weapon.leech"] = new WeaponWear { Sheath = R(0x5A3A30) }, ["weapon.willow"] = new WeaponWear { Sheath = R(0x5F8A5A) },
            ["weapon.saltknife"] = new WeaponWear { Sheath = R(0xCFC4AE), Length = 26 }, ["weapon.paperknife"] = new WeaponWear { Sheath = R(0x34304A), Length = 28 },
            ["weapon.oar"] = new WeaponWear(), ["weapon.ladle"] = new WeaponWear(), ["weapon.sickle"] = new WeaponWear(), ["weapon.flail"] = new WeaponWear(), ["weapon.spade"] = new WeaponWear(), ["weapon.harpoon"] = new WeaponWear(), ["weapon.halberd"] = new WeaponWear(),
            ["weapon.featheredge"] = new WeaponWear { Sheath = R(0x4E7296) }, ["weapon.anchorhook"] = new WeaponWear(), ["weapon.soulneedle"] = new WeaponWear(), ["weapon.oathblade"] = new WeaponWear { Sheath = R(0x5E6488), Length = 30 },
            ["weapon.trainingsword"] = new WeaponWear(), ["weapon.carrypole"] = new WeaponWear(), ["weapon.pestle"] = new WeaponWear(), ["weapon.halfoar"] = new WeaponWear(), ["weapon.pillowneedle"] = new WeaponWear(), ["weapon.scalebeam"] = new WeaponWear()
        };

        /// <summary>Whether a thing has a picture on the body. False for what everybody starts with.</summary>
        public static bool Shows(string id) => Robes.ContainsKey(id) || Hands.ContainsKey(id) || Feet.ContainsKey(id) || Belts.ContainsKey(id) || Heads.Contains(id) || Rings.ContainsKey(id) || Charms.Contains(id) || Weapons.ContainsKey(id);

        /// <summary>The clothes with everything worn over them. The shared ones are never changed.</summary>
        public static Garb Over(Garb cut, in Look k)
        {
            if (k.Robe != null) { Garb own = cut; cut = Robes[k.Robe].Copy(); cut.Skin = own.Skin; cut.Woman = own.Woman; cut.Face = own.Face; }
            if (k.Hands == null && k.Feet == null && k.Belt == null && k.Charm == null) return cut;
            if (k.Robe == null) cut = cut.Copy();
            if (k.Belt != null) { cut.Sash = Belts[k.Belt].Sash; cut.Cord = Belts[k.Belt].Cord; cut.Worn &= ~(Worn.Token | Worn.Vials | Worn.Tassel | Worn.Coins); }
            if (k.Charm != null) cut.Worn &= ~Worn.Coins;
            if (k.Hands != null) { cut.Gloves = Hands[k.Hands]; cut.Worn &= ~Worn.Glove; }
            if (k.Feet != null) cut.Shoes = Feet[k.Feet];
            return cut;
        }

        /// <summary>A band goes round the hair and a pin through it; the rest lies on top and the painter draws it.</summary>
        public static HairLook Over(HairLook hair, in Look k)
        {
            if (k.Head != "head.band" && k.Head != "head.sweatband" && k.Head != "head.mourning" && k.Head != "head.pin") return hair;
            hair = hair.Copy();
            if (k.Head == "head.pin")
            {
                if (hair.Top == Top.None || hair.Top == Top.Bun || hair.Top == Top.PinnedBun) { hair.Top = Top.PinnedBun; hair.Pin = 0xD08A6A; }
            }
            else { hair.Banded = true; hair.Headscarf = false; hair.Band = k.Head == "head.band" ? R(0x8A6A52) : k.Head == "head.sweatband" ? R(0x4E8A9A) : R(0xF4F0E6); }
            return hair;
        }
    }
}
