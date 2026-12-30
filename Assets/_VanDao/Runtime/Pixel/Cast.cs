using System;
using System.Collections.Generic;

namespace VanDao
{
    public enum Sleeve { Fitted, Wide, Rolled, Bare }
    public enum Bangs { Parted, Side, Jagged, Swept, Blunt }
    public enum Top { None, Bun, PinnedBun, Crown, Twin, Tuft, NapeBun }

    /// <summary>Things worn over the coat. Each one is a mark that tells somebody apart from far away.</summary>
    [Flags]
    public enum Worn
    {
        None = 0, Pelt = 1, Straw = 2, Net = 4, Apron = 8, Towel = 16, Fern = 32, Vials = 64, Beads = 128, Strap = 256, Patches = 512,
        Token = 1024, Tassel = 2048, Waves = 4096, Cape = 8192, Mantle = 16384, Coins = 32768, Scarf = 65536, Panel = 131072, Soot = 262144, Glove = 524288
    }

    /// <summary>The clothes of one body: a shared cut, and what makes it theirs.</summary>
    public sealed class Garb
    {
        public Ramp Coat, Trim, Under, Sash, Cord, Pants, Boots, Wrap, Over, Skin = Cast.Fair;
        public Sleeve Sleeve;
        public float Hem = 40;
        public bool Torn, Woman;
        public Worn Worn;
        public Visage Face = new Visage();
        public HandWear Gloves;   // real things over the clothes, null for none. See Gear.
        public FootWear Shoes;
        public Garb Copy() => (Garb)MemberwiseClone();
    }

    public sealed class Visage
    {
        public int Eyes = 0x4A5F8A;
        public float Tilt = 0.4f, Brow = 1, Frown, Smile = 0.4f;
        public bool Stubble, Old, Scar, Freckles, Lashes;
        public uint Brows = 0xFF2A2436;
    }

    public sealed class HairLook
    {
        public Ramp Color, Band;
        public Bangs Bangs;
        public Top Top;
        public float Locks = 14;   // how far the strands before the ears hang
        public bool Long, Tail, Braid, Banded, Streak, Headscarf, Loose; // Loose: tips that stand away from the head
        public int Pin;            // colour of a hairpin, 0 for none
        public HairLook Copy() => (HairLook)MemberwiseClone();
    }

    /// <summary>Everybody's clothes, hair and faces by the names Wardrobe uses. Nothing here touches the rules.</summary>
    public static class Cast
    {
        static Ramp R(int rgb, float contrast = 1) => Ramp.Of(rgb, contrast);

        /// <summary>The palest skin. Look.Skin darkens it.</summary>
        public static readonly Ramp Fair = new Ramp(0xFF7C4352, 0xFFD69A8A, 0xFFF7D7BE, 0xFFFFEAD6, 0xFFFFF6E8);
        static readonly Ramp Tan = new Ramp(0xFF6A3540, 0xFFB97460, 0xFFE0A67E, 0xFFF3C49A, 0xFFFFDDB8), Umber = new Ramp(0xFF4A2632, 0xFF83503F, 0xFFAE7550, 0xFFC9936A, 0xFFE3B488), Pale = new Ramp(0xFF6A4A66, 0xFFC09CA4, 0xFFECD6D0, 0xFFFAEBE4, 0xFFFFFFFF);
        static readonly Ramp Leather = R(0x6E4A36), Dark = R(0x3C3648), Gold = R(0xD9A94A), Red = R(0xB93A3E), Bone = R(0xE9DFC8), Black = R(0x34304A);

        static readonly Dictionary<string, Garb> garbs = new Dictionary<string, Garb>
        {
            ["player_short"] = new Garb { Coat = R(0x4F6FA6), Trim = R(0xE4CF9A), Under = R(0x2C2E50), Sash = R(0x343052), Cord = Red, Pants = R(0x3B3F5E), Boots = Black, Wrap = R(0x4B4358), Over = Red, Worn = Worn.Token | Worn.Tassel | Worn.Waves },
            ["player_wide"] = new Garb { Coat = R(0xDCEBEA), Trim = R(0x2E7F86), Under = R(0x2A5563), Sash = R(0x245A68), Cord = Red, Pants = R(0x5E8E9A), Boots = Black, Wrap = R(0xB8D4D6), Over = R(0x7CC0C2), Sleeve = Sleeve.Wide, Hem = 45, Worn = Worn.Token | Worn.Tassel | Worn.Panel },
            ["player_hemp"] = new Garb { Coat = R(0xB3955F), Trim = R(0x6B4F3A), Under = R(0x59442F), Sash = R(0x5F7F55), Cord = R(0x9DBB78), Pants = R(0x6A573F), Boots = Leather, Wrap = R(0x7A5F47), Over = R(0x8FA56B), Hem = 34, Worn = Worn.Patches | Worn.Scarf },
            ["player_night"] = new Garb { Coat = R(0x363A6E), Trim = R(0xC8413E), Under = R(0x7A2A3E), Sash = R(0x7E2636), Cord = Gold, Pants = R(0x29294A), Boots = Black, Wrap = R(0x33304C), Over = R(0x262748), Hem = 42, Worn = Worn.Tassel | Worn.Cape },
            ["duelist"] = new Garb { Coat = R(0x9E2F35), Trim = R(0x4A2A34), Under = R(0x332A3C), Sash = R(0x2E2838), Cord = Bone, Pants = R(0x4B2C38), Boots = Leather, Wrap = R(0x55404A), Over = R(0x4C4657), Skin = Tan, Torn = true, Hem = 42, Worn = Worn.Pelt | Worn.Strap, Face = new Visage { Eyes = 0x8A5A34, Tilt = 0.9f, Brow = 1.7f, Frown = 1.2f, Smile = -0.3f, Scar = true, Stubble = true } },
            ["ferryman"] = new Garb { Coat = R(0x5F8A6C), Trim = R(0xD8C07C), Under = R(0x3C5148), Sash = R(0x5E4634), Cord = R(0xC79A52), Pants = R(0x44584E), Boots = Leather, Wrap = R(0x6B5040), Over = R(0xCFAE66), Skin = R(0xEDBE98), Woman = true, Hem = 40, Worn = Worn.Straw | Worn.Coins, Face = new Visage { Eyes = 0x4E7F5A, Tilt = 0.3f, Old = true, Smile = 0.6f } },
            ["fisher"] = new Garb { Coat = R(0x3F8390), Trim = R(0xD98E5E), Under = R(0x8A3F3A), Sash = R(0x70503C), Cord = Gold, Pants = R(0x5B6470), Boots = Leather, Wrap = Bone, Over = R(0xE3D3AC), Skin = Tan, Woman = true, Sleeve = Sleeve.Rolled, Hem = 32, Worn = Worn.Net | Worn.Apron, Face = new Visage { Eyes = 0x6A4632, Freckles = true, Smile = 0.8f } },
            ["herbalist"] = new Garb { Coat = R(0x3D7B4F), Trim = R(0x8D6A3E), Under = R(0xD8D09A), Sash = R(0x5D4130), Cord = Gold, Pants = R(0x4C5540), Boots = Leather, Wrap = R(0x76573E), Over = R(0x86B85A), Hem = 46, Worn = Worn.Strap | Worn.Fern, Face = new Visage { Eyes = 0x3F8A62, Smile = 0.5f, Lashes = true } },
            ["porter"] = new Garb { Coat = R(0xCF7E36), Trim = R(0x6D4430), Under = R(0x8A4A30), Sash = R(0x7A4F38), Cord = Bone, Pants = R(0x66606E), Boots = R(0x5C5560), Wrap = Bone, Over = Bone, Skin = Tan, Sleeve = Sleeve.Bare, Hem = 20, Worn = Worn.Towel, Face = new Visage { Eyes = 0x5A4030, Brow = 1.5f, Smile = 1.2f } },
            ["healer"] = new Garb { Coat = R(0x2F6650), Trim = R(0xE0B454), Under = R(0x24403E), Sash = R(0xB24A34), Cord = Gold, Pants = R(0x3C4E48), Boots = R(0xA8413A), Wrap = R(0xA0402F), Over = R(0xF0CF6A), Skin = R(0xF0C4A0), Woman = true, Hem = 42, Worn = Worn.Fern | Worn.Vials, Face = new Visage { Eyes = 0x6B4A34, Smile = 0.6f, Lashes = true } },
            ["sister"] = new Garb { Coat = R(0x7389B4), Trim = R(0x3E4668), Under = R(0xC9D2E6), Sash = Bone, Cord = Red, Pants = R(0x4C5470), Boots = Black, Wrap = R(0x545A78), Over = R(0x9DB0D2), Skin = Pale, Woman = true, Torn = true, Hem = 42, Worn = Worn.Patches | Worn.Scarf, Face = new Visage { Eyes = 0x5A78B8, Tilt = 0.1f, Smile = 0.1f, Lashes = true } },
            ["abbot"] = new Garb { Coat = R(0x5A2A3E), Trim = R(0xE2B252), Under = R(0xE8DCC4), Sash = R(0xA8303A), Cord = Gold, Pants = R(0x3A2434), Boots = Black, Wrap = R(0x7C3A4C), Over = R(0x332238), Skin = R(0xF0CDB0), Sleeve = Sleeve.Wide, Hem = 49, Worn = Worn.Beads | Worn.Mantle | Worn.Panel, Face = new Visage { Eyes = 0x54403A, Old = true, Smile = 0.9f, Brows = 0xFF8C8894 } },
            ["novice"] = new Garb { Coat = R(0x9A8F94), Trim = R(0x74323E), Under = R(0x5A2E3C), Sash = R(0x5C4A54), Cord = Red, Pants = R(0x5A5462), Boots = R(0x4A4048), Wrap = R(0xC7BCB0), Over = R(0xD8C49A), Sleeve = Sleeve.Rolled, Hem = 36, Worn = Worn.Apron, Face = new Visage { Eyes = 0x4E4A5C, Tilt = 0, Smile = 0 } },
            ["wanderer"] = new Garb { Coat = R(0x7C8A54), Trim = R(0x6A3040), Under = R(0xC2B48C), Sash = R(0x8A4436), Cord = Gold, Pants = R(0x55503E), Boots = Leather, Wrap = R(0x5A4A3C), Over = R(0x5E3E48), Skin = Tan, Torn = true, Hem = 40, Worn = Worn.Patches | Worn.Cape | Worn.Coins, Face = new Visage { Eyes = 0x4A7080, Stubble = true, Smile = 0.7f } },
            ["collier"] = new Garb { Coat = R(0x57484A), Trim = R(0x9A5A34), Under = R(0x2E2830), Sash = R(0x3E3238), Cord = R(0xD0803C), Pants = R(0x3E3A44), Boots = Black, Wrap = R(0x6A5A50), Over = R(0x8A5630), Skin = Umber, Sleeve = Sleeve.Rolled, Hem = 24, Worn = Worn.Apron | Worn.Soot | Worn.Towel, Face = new Visage { Eyes = 0x3C2C28, Brow = 1.4f, Old = true, Brows = 0xFF77737E } },
            ["seeker"] = new Garb { Coat = R(0x3B3F9C), Trim = R(0xC44A4E), Under = R(0x24224A), Sash = R(0x8C2E3C), Cord = Gold, Pants = R(0x2C2C4C), Boots = Black, Wrap = R(0x6A2E38), Over = R(0x7E3440), Torn = true, Hem = 44, Worn = Worn.Glove | Worn.Strap | Worn.Scarf, Face = new Visage { Eyes = 0x7A5CB0, Tilt = 1, Brow = 1.2f, Frown = 0.6f, Smile = 0.2f } },
            ["dikekeeper"] = new Garb { Coat = R(0x8A7A5C), Trim = R(0x3E5468), Under = R(0xD8CCB0), Sash = R(0x3E5468), Cord = Gold, Pants = R(0x4E4A44), Boots = Leather, Wrap = R(0x6A5A48), Over = R(0xB89A58), Skin = Tan, Hem = 44, Worn = Worn.Straw | Worn.Patches | Worn.Token, Face = new Visage { Eyes = 0x4A4238, Old = true, Stubble = true, Frown = 0.3f, Smile = 0.1f, Brows = 0xFFB4B0B8 } },
            ["noodle"] = new Garb { Coat = R(0xC8606A), Trim = R(0xF0DCB4), Under = R(0x7A3248), Sash = R(0x5A3446), Cord = Gold, Pants = R(0x4A3E58), Boots = Leather, Wrap = Bone, Over = R(0xF0E6D0), Skin = R(0xF0C4A0), Woman = true, Sleeve = Sleeve.Rolled, Hem = 36, Worn = Worn.Apron | Worn.Towel, Face = new Visage { Eyes = 0x6A4632, Smile = 1.1f, Brow = 1.1f } },
            ["thatcher"] = new Garb { Coat = R(0xB8A268), Trim = R(0x5E6E3E), Under = R(0x6E5A3C), Sash = R(0x5E6E3E), Cord = R(0xE0C878), Pants = R(0x5E5648), Boots = R(0x7A6248), Wrap = R(0x9A8658), Over = R(0xD8BE74), Skin = Tan, Sleeve = Sleeve.Bare, Hem = 28, Worn = Worn.Strap | Worn.Glove, Face = new Visage { Eyes = 0x5A6A3C, Brow = 1.3f, Smile = 0.5f, Stubble = true } },
            ["drummer"] = new Garb { Coat = R(0x4A4E7E), Trim = R(0xE0B454), Under = R(0x9A3A4A), Sash = Red, Cord = Gold, Pants = R(0x33344E), Boots = Black, Wrap = R(0x6A3A4C), Over = R(0x8A3A48), Skin = Pale, Hem = 46, Worn = Worn.Tassel | Worn.Panel | Worn.Coins, Face = new Visage { Eyes = 0x6A6E8A, Tilt = 0.2f, Smile = 0.7f, Lashes = true } },
            ["peddler"] = new Garb { Coat = R(0x5E9A94), Trim = R(0xD87A4A), Under = R(0x3A4E62), Sash = R(0xD8A84A), Cord = Red, Pants = R(0x5A4A62), Boots = Leather, Wrap = R(0x8A6A50), Over = R(0xC8506A), Skin = Tan, Woman = true, Hem = 34, Worn = Worn.Scarf | Worn.Vials | Worn.Patches, Face = new Visage { Eyes = 0x3F7A72, Tilt = 0.7f, Freckles = true, Smile = 0.9f } },
            ["carter"] = new Garb { Coat = R(0x6E7E5A), Trim = R(0xC86A3E), Under = R(0xE0D2AC), Sash = R(0x8A4A34), Cord = Bone, Pants = R(0x5A4E48), Boots = Leather, Wrap = R(0x7A6248), Over = R(0xC8A468), Skin = Tan, Sleeve = Sleeve.Rolled, Hem = 33, Worn = Worn.Strap | Worn.Towel | Worn.Patches, Face = new Visage { Eyes = 0x54603C, Brow = 1.2f, Smile = 0.8f, Stubble = true, Tilt = 0.1f } },
            ["bandit"] = new Garb { Coat = R(0x5C5248), Trim = R(0x8A7A5C), Under = R(0x3A3436), Sash = R(0x7A4A3A), Cord = R(0xC2A878), Pants = R(0x46403E), Boots = Leather, Wrap = R(0x8A7A62), Over = R(0x6E5E4A), Skin = Tan, Sleeve = Sleeve.Rolled, Torn = true, Hem = 30, Worn = Worn.Scarf | Worn.Patches, Face = new Visage { Eyes = 0x5A4A3A, Brow = 1.3f, Frown = 0.5f, Smile = 0, Stubble = true } },
            ["runner_mother"] = new Garb { Coat = R(0x8A6A6E), Trim = R(0xB89A7A), Under = R(0x5A4650), Sash = R(0x6A5A4A), Cord = Bone, Pants = R(0x544A52), Boots = Leather, Wrap = R(0x8A7262), Over = R(0xA88A74), Skin = Tan, Woman = true, Torn = true, Hem = 34, Worn = Worn.Patches | Worn.Towel, Face = new Visage { Eyes = 0x6A5040, Tilt = 0.3f, Smile = 0 } },
            ["runner_old"] = new Garb { Coat = R(0x7A7A70), Trim = R(0x9A8A6A), Under = R(0x4A4A4C), Sash = R(0x5E5040), Cord = Bone, Pants = R(0x4E4C50), Boots = Leather, Wrap = R(0x7E7260), Over = R(0x968A70), Skin = Umber, Torn = true, Hem = 38, Worn = Worn.Straw | Worn.Patches, Face = new Visage { Eyes = 0x4A4640, Old = true, Smile = 0.1f, Brows = 0xFFB4B0B8 } },
            ["runner_boy"] = new Garb { Coat = R(0x9A7E4E), Trim = R(0x6A5A3E), Under = R(0x54483A), Sash = R(0x4E6A5E), Cord = Red, Pants = R(0x5A5048), Boots = Leather, Wrap = R(0x7A6248), Over = R(0xB89A62), Skin = Tan, Sleeve = Sleeve.Bare, Torn = true, Hem = 22, Worn = Worn.Patches, Face = new Visage { Eyes = 0x5A6A3C, Tilt = 0.5f, Freckles = true, Smile = 0.3f } },
            ["saltmaker"] = new Garb { Coat = R(0xE6DCC8), Trim = R(0x4E8AA8), Under = R(0x6A8CA0), Sash = R(0x4E8AA8), Cord = Red, Pants = R(0x7A8494), Boots = Leather, Wrap = Bone, Over = R(0xD8E4EA), Skin = Tan, Woman = true, Sleeve = Sleeve.Rolled, Hem = 32, Worn = Worn.Apron | Worn.Straw, Face = new Visage { Eyes = 0x4A7A94, Tilt = 0.4f, Freckles = true, Smile = 0.6f } },
            ["lampman"] = new Garb { Coat = R(0x3A4468), Trim = R(0xC8A04A), Under = R(0xC8CCD8), Sash = R(0x5A4A3E), Cord = Gold, Pants = R(0x33364C), Boots = Black, Wrap = R(0x5A5468), Over = R(0x4C5880), Skin = Pale, Hem = 46, Worn = Worn.Cape | Worn.Token | Worn.Towel, Face = new Visage { Eyes = 0x6A7488, Old = true, Tilt = 0.1f, Smile = 0 } },
            ["diver"] = new Garb { Coat = R(0x2E6E7E), Trim = R(0xE8875A), Under = R(0x1E3E54), Sash = R(0xE8875A), Cord = Bone, Pants = R(0x274A5C), Boots = Leather, Wrap = R(0x3E8A8E), Over = R(0x5AB0A8), Skin = Umber, Woman = true, Sleeve = Sleeve.Bare, Hem = 20, Worn = Worn.Strap | Worn.Net | Worn.Glove, Face = new Visage { Eyes = 0x3E9A92, Tilt = 0.8f, Smile = 0.9f } },
            ["shrinekeeper"] = new Garb { Coat = R(0x4A4650), Trim = R(0xE8E4DC), Under = R(0xE8E4DC), Sash = R(0xC24A3C), Cord = Bone, Pants = R(0x3A3844), Boots = Black, Wrap = R(0x6A6670), Over = R(0x6E8AA8), Skin = Tan, Sleeve = Sleeve.Wide, Hem = 47, Worn = Worn.Beads | Worn.Panel | Worn.Waves, Face = new Visage { Eyes = 0x4A4A5A, Old = true, Smile = 0.6f } },
            ["innkeeper"] = new Garb { Coat = R(0x8E4A3A), Trim = R(0xE4CF9A), Under = R(0xE8DCC4), Sash = R(0x4A5A48), Cord = Gold, Pants = R(0x574A50), Boots = Black, Wrap = R(0x6A4A40), Over = R(0xE8DCC4), Skin = Tan, Sleeve = Sleeve.Rolled, Hem = 36, Worn = Worn.Apron | Worn.Towel, Face = new Visage { Eyes = 0x5A4030, Tilt = 0, Smile = 1.1f, Stubble = true } },
            ["captain"] = new Garb { Coat = R(0x2E4262), Trim = R(0xC8A04A), Under = R(0x8A3A36), Sash = R(0x6A3038), Cord = Gold, Pants = R(0x2C3248), Boots = Black, Wrap = R(0x4A4454), Over = R(0x5A6070), Skin = Tan, Hem = 42, Worn = Worn.Strap | Worn.Token | Worn.Mantle, Face = new Visage { Eyes = 0x4A5468, Old = true, Scar = true, Brow = 1.5f, Frown = 0.4f, Smile = 0, Brows = 0xFF7C7886 } },
            ["scribe"] = new Garb { Coat = R(0xC8CCC0), Trim = R(0x3E4468), Under = R(0x6A7488), Sash = R(0x3E4468), Cord = R(0x8A5A3E), Pants = R(0x5E6472), Boots = Black, Wrap = R(0x2E3050), Over = R(0x4A5478), Skin = Pale, Sleeve = Sleeve.Wide, Hem = 47, Worn = Worn.Panel | Worn.Soot, Face = new Visage { Eyes = 0x5A6A94, Tilt = 0.1f, Smile = 0.1f } },
            ["lanternsmith"] = new Garb { Coat = R(0xD88A4A), Trim = R(0x7A3A44), Under = R(0xF0E0C0), Sash = R(0x3E7A78), Cord = Red, Pants = R(0x5A4A5E), Boots = Leather, Wrap = R(0x9A6A4A), Over = R(0xB8584A), Woman = true, Sleeve = Sleeve.Rolled, Hem = 33, Worn = Worn.Apron | Worn.Glove | Worn.Tassel, Face = new Visage { Eyes = 0x7A4A34, Tilt = 0.5f, Smile = 0.7f, Lashes = true } },
            ["fence"] = new Garb { Coat = R(0x4A3E62), Trim = R(0xA8783E), Under = R(0x7E4A5A), Sash = R(0x2E2A44), Cord = Gold, Pants = R(0x34304A), Boots = Black, Wrap = R(0x5A4A5E), Over = R(0x2E3450), Skin = Umber, Woman = true, Hem = 40, Worn = Worn.Cape | Worn.Coins | Worn.Vials, Face = new Visage { Eyes = 0xB08A3E, Tilt = 0.9f, Smile = 0.9f, Lashes = true } },
            ["swordsman"] = new Garb { Coat = R(0xEAE6F2), Trim = R(0xC04A5A), Under = R(0x3A4470), Sash = R(0xC04A5A), Cord = Gold, Pants = R(0x4A5482), Boots = Black, Wrap = R(0x3E4668), Over = R(0x8FB4DC), Woman = true, Hem = 40, Worn = Worn.Tassel | Worn.Panel | Worn.Token, Face = new Visage { Eyes = 0xB04A5A, Tilt = 0.8f, Brow = 1.2f, Smile = 0.8f, Lashes = true } },
            ["talismanist"] = new Garb { Coat = R(0x5E5A86), Trim = R(0xE4D28A), Under = R(0xE8E0CC), Sash = R(0x3A3458), Cord = Red, Pants = R(0x3E3A58), Boots = Black, Wrap = R(0x4A4468), Over = R(0x46426E), Skin = Pale, Sleeve = Sleeve.Wide, Hem = 48, Worn = Worn.Mantle | Worn.Strap | Worn.Vials, Face = new Visage { Eyes = 0x7A6AA8, Tilt = -0.1f, Brow = 0.8f, Frown = 0.6f, Smile = 0 } },
            ["tinker"] = new Garb { Coat = R(0x7E6A52), Trim = R(0x4E5E6A), Under = R(0xB8A488), Sash = R(0x8A4434), Cord = Bone, Pants = R(0x54505A), Boots = Leather, Wrap = R(0x6A5040), Over = R(0x5A4A40), Skin = Tan, Sleeve = Sleeve.Rolled, Hem = 30, Worn = Worn.Apron | Worn.Patches | Worn.Soot, Face = new Visage { Eyes = 0x5A6A7A, Brow = 1.6f, Smile = 0.5f, Old = true, Stubble = true, Brows = 0xFFB4AEB4 } },
            ["watchman"] = new Garb { Coat = R(0x3A4E72), Trim = R(0xC8A04A), Under = R(0x8A3A36), Sash = R(0x7A3038), Cord = Bone, Pants = R(0x343A50), Boots = Black, Wrap = R(0x55505E), Over = R(0x8A3A36), Skin = Tan, Hem = 34, Worn = Worn.Panel | Worn.Token, Face = new Visage { Eyes = 0x4A4A5A, Brow = 1.2f, Frown = 0.2f, Smile = 0 } },
            ["swordelder"] = new Garb { Coat = R(0x4E5580), Trim = R(0xC04A5A), Under = R(0xE8E4F0), Sash = R(0x3A3450), Cord = R(0xD4DEEE), Pants = R(0x3A3E5E), Boots = Black, Wrap = R(0x34304A), Over = R(0x343A60), Woman = true, Hem = 44, Worn = Worn.Mantle | Worn.Token | Worn.Panel, Face = new Visage { Eyes = 0x5A6A9A, Tilt = 0.9f, Brow = 1.4f, Frown = 0.8f, Smile = 0, Old = true, Brows = 0xFF8E90A8 } },
            ["pillelder"] = new Garb { Coat = R(0xD8C08E), Trim = R(0x3E8A80), Under = R(0xF4ECD8), Sash = R(0x3E8A80), Cord = Gold, Pants = R(0x7A6450), Boots = Leather, Wrap = R(0x9A6A48), Over = R(0x8A5A3C), Skin = Tan, Sleeve = Sleeve.Wide, Hem = 40, Worn = Worn.Vials | Worn.Soot | Worn.Apron, Face = new Visage { Eyes = 0x6A5A3A, Tilt = -0.2f, Brow = 1.6f, Smile = 1, Old = true, Stubble = true, Brows = 0xFFB8B0A8 } },
            ["teaseller"] = new Garb { Coat = R(0x6E8E6A), Trim = R(0xE8D8B0), Under = R(0xE8E0CC), Sash = R(0x8A5A48), Cord = R(0xD8A84A), Pants = R(0x5A5648), Boots = Leather, Wrap = R(0x8A7A60), Over = R(0xE8E0CC), Skin = Tan, Woman = true, Sleeve = Sleeve.Rolled, Hem = 40, Worn = Worn.Apron | Worn.Towel | Worn.Patches, Face = new Visage { Eyes = 0x5A6A48, Old = true, Tilt = 0.2f, Smile = 0.9f, Brows = 0xFFB8B4BC } },
            ["beastkeeper"] = new Garb { Coat = R(0xB8803E), Trim = R(0x8A5A34), Under = R(0xE8CC98), Sash = R(0x5A4438), Cord = R(0xCBB07A), Pants = R(0x6A5644), Boots = Leather, Wrap = R(0x9A7A5A), Over = R(0x8A6A4A), Skin = Tan, Torn = true, Sleeve = Sleeve.Rolled, Hem = 36, Worn = Worn.Patches | Worn.Fern, Face = new Visage { Eyes = 0x8A5A2A, Old = true, Tilt = -0.2f, Smile = 0.4f, Brows = 0xFFB89A6A } },
            ["sitter"] = new Garb { Coat = R(0x8E92A2), Trim = R(0x5A6070), Under = R(0xC8C4BC), Sash = R(0x5A6070), Cord = Bone, Pants = R(0x5E6270), Boots = Black, Wrap = R(0x7A7E8C), Over = R(0x7A8A5E), Skin = Pale, Torn = true, Sleeve = Sleeve.Wide, Hem = 48, Worn = Worn.Mantle | Worn.Fern, Face = new Visage { Eyes = 0x6A6E7A, Old = true, Tilt = 0, Smile = -0.1f, Brows = 0xFFD0D0D8 } },
            ["borrower"] = new Garb { Coat = R(0xE6E0D2), Trim = R(0xD8484A), Under = R(0x8AA0B8), Sash = R(0xD8484A), Cord = R(0xF0C860), Pants = R(0x7A8298), Boots = R(0x6A5A5E), Wrap = R(0xC8BCA8), Over = R(0xB8C8D8), Skin = Pale, Woman = true, Sleeve = Sleeve.Rolled, Hem = 38, Worn = Worn.Apron | Worn.Patches | Worn.Towel, Face = new Visage { Eyes = 0x5A7AA8, Tilt = 0.1f, Smile = 0.6f, Lashes = true } },
            ["flagmaker"] = new Garb { Coat = R(0xB8606E), Trim = R(0xF0DDB4), Under = R(0x5A7A9A), Sash = R(0x5A7A9A), Cord = R(0xE8B44E), Pants = R(0x5A4A5E), Boots = R(0x6A5040), Wrap = R(0x8A6A72), Over = R(0xE8DCC0), Woman = true, Sleeve = Sleeve.Rolled, Hem = 34, Worn = Worn.Patches | Worn.Strap | Worn.Scarf, Face = new Visage { Eyes = 0x7A5A4A, Tilt = 0.3f, Smile = 0.2f, Lashes = true, Freckles = true } },
            ["blade_young"] = new Garb { Coat = R(0x6E78A8), Trim = R(0xC04A5A), Under = R(0xE8E4F0), Sash = R(0xC04A5A), Cord = R(0xD4DEEE), Pants = R(0x4A5078), Boots = Black, Wrap = R(0x3E4668), Over = R(0x4E5580), Hem = 32, Worn = Worn.Token, Face = new Visage { Eyes = 0x4A5F8A, Tilt = 0.6f, Brow = 1.1f, Smile = 0.1f } },
            ["cup_young"] = new Garb { Coat = R(0xE8D6AC), Trim = R(0x3E8A80), Under = R(0x3E8A80), Sash = R(0x8A5A3C), Cord = Gold, Pants = R(0x8A7458), Boots = Leather, Wrap = R(0xB89468), Over = R(0xD8B688), Sleeve = Sleeve.Rolled, Hem = 30, Worn = Worn.Apron | Worn.Soot, Face = new Visage { Eyes = 0x5A7A5A, Smile = 0.7f } },
            ["anchorer"] = new Garb { Coat = R(0x6A86A8), Trim = R(0xD8B87A), Under = R(0x3E4A66), Sash = R(0xB07A4A), Cord = R(0xCBB07A), Pants = R(0x4E4A5E), Boots = Leather, Wrap = R(0xCBB07A), Over = R(0xCBB07A), Skin = Tan, Sleeve = Sleeve.Rolled, Hem = 28, Worn = Worn.Strap | Worn.Towel | Worn.Glove, Face = new Visage { Eyes = 0x4A6A84, Old = true, Stubble = true, Brow = 1.4f, Smile = 0.5f, Brows = 0xFF9A96A4 } },
            ["cranekeeper"] = new Garb { Coat = R(0xF0F0F4), Trim = R(0xC8403E), Under = R(0x3A3650), Sash = R(0x3A3650), Cord = Red, Pants = R(0x54587A), Boots = Black, Wrap = R(0xC8CCDC), Over = R(0x2E2A44), Skin = Pale, Woman = true, Sleeve = Sleeve.Wide, Hem = 47, Worn = Worn.Panel | Worn.Tassel | Worn.Fern, Face = new Visage { Eyes = 0xA85A4A, Tilt = 0.5f, Smile = 0.2f, Lashes = true } },
            ["gatechild"] = new Garb { Coat = R(0x9ACAC4), Trim = R(0xE8875A), Under = R(0xF0E8D4), Sash = R(0xE8875A), Cord = Gold, Pants = R(0x5E7E8E), Boots = Black, Wrap = R(0xE4ECE8), Over = R(0x5AA09E), Hem = 38, Worn = Worn.Token | Worn.Scarf, Face = new Visage { Eyes = 0x4A8A8E, Tilt = 0.1f, Brow = 0.8f, Smile = 0.7f } },
            ["sweeper"] = new Garb { Coat = R(0xB4B0C0), Trim = R(0x6A6484), Under = R(0xE4E0E4), Sash = R(0x6A6484), Cord = Bone, Pants = R(0x6A6A7E), Boots = R(0x8A7A6A), Wrap = R(0x9A96A8), Over = R(0x8E8AA4), Sleeve = Sleeve.Wide, Torn = true, Hem = 48, Worn = Worn.Patches | Worn.Cape, Face = new Visage { Eyes = 0x7A7A94, Old = true, Tilt = -0.1f, Smile = 0.3f, Brows = 0xFFE4E2EA } },
            ["stepmender"] = new Garb { Coat = R(0x7A8478), Trim = R(0x4E5650), Under = R(0xDCD6C6), Sash = R(0x5A4A40), Cord = Bone, Pants = R(0x5A5C58), Boots = Leather, Wrap = R(0x8A8474), Over = R(0x9AA08E), Skin = Tan, Sleeve = Sleeve.Rolled, Torn = true, Hem = 38, Worn = Worn.Patches | Worn.Towel, Face = new Visage { Eyes = 0x5A6E7A, Old = true, Smile = 0.3f, Tilt = 0, Brow = 1.4f, Brows = 0xFFC8CCD8 } },
            ["mountaincook"] = new Garb { Coat = R(0xA8705A), Trim = R(0xE8D8B8), Under = R(0xF0E6D0), Sash = R(0x6A7A5E), Cord = R(0xD8A84A), Pants = R(0x5E4E50), Boots = Leather, Wrap = R(0x8E6E5A), Over = R(0xEEE4CE), Skin = Tan, Woman = true, Sleeve = Sleeve.Rolled, Hem = 42, Worn = Worn.Apron, Face = new Visage { Eyes = 0xA8B4C0, Old = true, Lashes = true, Smile = 0.8f, Tilt = -0.2f, Brow = 0.8f, Brows = 0xFFB8B4BC } },
            ["pupil_ox"] = new Garb { Coat = R(0xB8803E), Trim = R(0x7E9A5E), Under = R(0xE0D0A8), Sash = R(0x5E7A4E), Cord = R(0xCBB07A), Pants = R(0x6E5A44), Boots = Leather, Wrap = R(0x9A7E58), Over = R(0xD8BE74), Skin = Tan, Sleeve = Sleeve.Bare, Hem = 26, Worn = Worn.None, Face = new Visage { Eyes = 0x5A4A34, Smile = 1.3f, Tilt = 0, Freckles = true } },
            ["pupil_storm"] = new Garb { Coat = R(0x6E7EB0), Trim = R(0xE8C86A), Under = R(0xE8E4F4), Sash = R(0x4A5484), Cord = R(0xE8C86A), Pants = R(0x4E567A), Boots = Black, Wrap = R(0xA8AECA), Over = R(0x8E9CC8), Woman = true, Hem = 36, Worn = Worn.Scarf, Face = new Visage { Eyes = 0x7A6AA8, Lashes = true, Smile = 0.1f, Tilt = -0.4f, Brow = 0.7f } },
            ["pupil_pot"] = new Garb { Coat = R(0xA84E44), Trim = R(0x4A3A44), Under = R(0xE8D0A8), Sash = R(0x3E3648), Cord = Bone, Pants = R(0x54464E), Boots = Leather, Wrap = R(0x7E5A4E), Over = R(0xD8C4A0), Skin = Umber, Sleeve = Sleeve.Rolled, Hem = 28, Worn = Worn.Apron, Face = new Visage { Eyes = 0x6A4A34, Smile = 0.9f, Tilt = -0.1f, Brow = 1.6f, Stubble = true } },
            ["pupil_exam"] = new Garb { Coat = R(0xE8E0CC), Trim = R(0x3E4A6E), Under = R(0x9AA8BE), Sash = R(0x3E4A6E), Cord = Red, Pants = R(0x6A7084), Boots = Black, Wrap = R(0x7A8098), Over = R(0x5A6A92), Skin = Pale, Sleeve = Sleeve.Wide, Hem = 48, Worn = Worn.Token | Worn.Panel, Face = new Visage { Eyes = 0x3E5A6E, Smile = 0.2f, Frown = 0.5f, Tilt = 0.2f } },
            ["pupil_quiet"] = new Garb { Coat = R(0x5E8E6A), Trim = R(0xD8DCC4), Under = R(0x3A5048), Sash = R(0x3A5048), Cord = R(0xD8DCC4), Pants = R(0x4A5A52), Boots = Leather, Wrap = R(0x8AA08E), Over = R(0x7EB08A), Woman = true, Torn = true, Hem = 33, Worn = Worn.Strap, Face = new Visage { Eyes = 0x6EB0A0, Lashes = true, Smile = 0, Tilt = 0.5f, Brow = 0.8f } },
            ["nightthief"] = new Garb { Coat = R(0x4A4E66), Trim = R(0x8A7A5C), Under = R(0x2E3044), Sash = R(0x6A4A3E), Cord = R(0xC2A878), Pants = R(0x363A50), Boots = Black, Wrap = R(0x6E6A72), Over = R(0x34384E), Skin = Tan, Hem = 24, Worn = Worn.Scarf, Face = new Visage { Eyes = 0x6A6A5A, Tilt = 0.9f, Smile = 0, Frown = 0.6f } },
            ["nightbrute"] = new Garb { Coat = R(0x6E4A44), Trim = R(0xA8905E), Under = R(0x3E3038), Sash = R(0x3E3038), Cord = Bone, Pants = R(0x463A44), Boots = Leather, Wrap = R(0x8E7A64), Over = R(0x54484E), Skin = Umber, Sleeve = Sleeve.Bare, Torn = true, Hem = 26, Worn = Worn.Pelt, Face = new Visage { Eyes = 0x7A4A34, Tilt = 1, Brow = 2, Frown = 1.2f, Smile = 0, Stubble = true, Scar = true } },
            ["road_disciple"] = new Garb { Coat = R(0x9CB8CE), Trim = R(0x3E5E86), Under = R(0xF0E6D2), Sash = R(0x3E5E86), Cord = Red, Pants = R(0x5C6E88), Boots = Black, Wrap = R(0x6E7E96), Over = R(0xC4D6E2), Woman = true, Torn = true, Hem = 38, Worn = Worn.Panel | Worn.Tassel, Face = new Visage { Eyes = 0x3E6E9A, Lashes = true, Brow = 1.1f, Tilt = 0.5f, Smile = 0.1f } },
            ["road_senior"] = new Garb { Coat = R(0x7C9CBA), Trim = R(0x2E4A72), Under = R(0xF0E6D2), Sash = R(0x2E4A72), Cord = Bone, Pants = R(0x46587A), Boots = Black, Wrap = R(0x556A8A), Over = R(0x2E4A72), Sleeve = Sleeve.Wide, Hem = 46, Worn = Worn.Panel | Worn.Token, Face = new Visage { Eyes = 0x44587A, Brow = 1.4f, Frown = 0.4f, Smile = 0, Tilt = 0.6f } },
            ["road_trickster"] = new Garb { Coat = R(0xC8503C), Trim = R(0xF0C050), Under = R(0x3E7A72), Sash = R(0x5A3A78), Cord = Gold, Pants = R(0x7A6A3E), Boots = Leather, Wrap = R(0xB08A5A), Over = R(0x3E7A72), Skin = Tan, Sleeve = Sleeve.Wide, Hem = 30, Worn = Worn.Patches | Worn.Coins | Worn.Scarf, Face = new Visage { Eyes = 0x7A6A2A, Brow = 1.2f, Tilt = 0.9f, Smile = 1, Stubble = true } },
            ["road_hermit"] = new Garb { Coat = R(0xD6CFBC), Trim = R(0x8A7A5C), Under = R(0x7E8E78), Sash = R(0x7E8E78), Cord = Bone, Pants = R(0x9A907A), Boots = R(0x9A8460), Wrap = R(0xC0B498), Over = R(0xA8A088), Skin = Tan, Sleeve = Sleeve.Wide, Torn = true, Hem = 46, Worn = Worn.Beads | Worn.Patches, Face = new Visage { Eyes = 0x5A6A5A, Brow = 1.3f, Smile = 0.1f, Tilt = 0.1f, Old = true, Brows = 0xFF6E6A66 } },
            ["road_granny"] = new Garb { Coat = R(0x7A4E5E), Trim = R(0xC8A878), Under = R(0x4E3E4A), Sash = R(0x4E3E4A), Cord = Bone, Pants = R(0x4A4450), Boots = Leather, Wrap = R(0x8E7268), Over = R(0xB89878), Skin = Tan, Woman = true, Hem = 40, Worn = Worn.Towel | Worn.Strap, Face = new Visage { Eyes = 0x5A4A40, Old = true, Smile = 0.6f, Tilt = 0.1f, Brows = 0xFFB8B0AC } },
            ["road_bandit"] = new Garb { Coat = R(0x5E6A46), Trim = R(0x8E7A4E), Under = R(0x38402E), Sash = R(0x8A4236), Cord = Bone, Pants = R(0x46402E), Boots = Leather, Wrap = R(0x7C6A4C), Over = R(0x6E5A40), Skin = Tan, Sleeve = Sleeve.Rolled, Torn = true, Hem = 30, Worn = Worn.Fern | Worn.Scarf, Face = new Visage { Eyes = 0x5A5A30, Brow = 1.5f, Frown = 0.6f, Smile = 0, Stubble = true, Tilt = 0.7f } },
            ["road_brute"] = new Garb { Coat = R(0x7E6E48), Trim = R(0x5E4A34), Under = R(0x46503A), Sash = R(0x8A4236), Cord = Bone, Pants = R(0x4C4634), Boots = Leather, Wrap = R(0x7C6A4C), Over = R(0x5E6A46), Skin = Tan, Sleeve = Sleeve.Bare, Torn = true, Hem = 24, Worn = Worn.Fern | Worn.Strap, Face = new Visage { Eyes = 0x5A4A30, Brow = 1.8f, Tilt = -0.2f, Smile = 0, Stubble = true } },
            ["road_elder"] = new Garb { Coat = R(0x8A8468), Trim = R(0x5E5640), Under = R(0xD6CBB0), Sash = R(0x5E5640), Cord = Bone, Pants = R(0x5C5848), Boots = R(0x8E7650), Wrap = R(0xA8987A), Over = R(0xB0A484), Skin = Tan, Hem = 42, Worn = Worn.Patches | Worn.Towel, Face = new Visage { Eyes = 0x5A5040, Old = true, Smile = 0.8f, Brow = 1.6f, Tilt = 0, Brows = 0xFFD0C8C0 } },
            ["road_fruitman"] = new Garb { Coat = R(0x8E3E4E), Trim = R(0xE8B07A), Under = R(0x5A2E3E), Sash = R(0x3E5A46), Cord = Gold, Pants = R(0x5A4A46), Boots = Leather, Wrap = R(0x9A7258), Over = R(0x5E8A56), Sleeve = Sleeve.Rolled, Hem = 32, Worn = Worn.Apron | Worn.Strap, Face = new Visage { Eyes = 0x6E3E3E, Brow = 0.9f, Smile = 0, Tilt = 0.1f, Stubble = true } },
            ["road_kid"] = new Garb { Coat = R(0xD69A4A), Trim = R(0x8A5A34), Under = R(0x6A4A3A), Sash = R(0x4E6A7A), Cord = Bone, Pants = R(0x6A6256), Boots = Leather, Wrap = R(0xA88660), Over = R(0xE8C890), Skin = Tan, Sleeve = Sleeve.Bare, Torn = true, Hem = 26, Worn = Worn.Patches, Face = new Visage { Eyes = 0x5A3E2E, Freckles = true, Smile = 0.2f, Tilt = 0.2f } },
            ["road_widow"] = new Garb { Coat = R(0xE6E0D4), Trim = R(0x9A9088), Under = R(0x6E6A70), Sash = R(0x9A9088), Cord = Bone, Pants = R(0x7E7A80), Boots = Black, Wrap = R(0xC8C0B4), Over = R(0xD0C8BC), Woman = true, Hem = 44, Worn = Worn.Mantle, Face = new Visage { Eyes = 0x5A4A56, Lashes = true, Brow = 0.7f, Smile = 0.1f, Tilt = 0 } },
            ["road_girl"] = new Garb { Coat = R(0xE07A5E), Trim = R(0xF4DDB0), Under = R(0x3E6A6E), Sash = R(0x3E6A6E), Cord = R(0xF4DDB0), Pants = R(0x5E5A66), Boots = Leather, Wrap = R(0xB8906A), Over = R(0xF0B488), Woman = true, Sleeve = Sleeve.Rolled, Hem = 28, Worn = Worn.Strap, Face = new Visage { Eyes = 0x7A4A2A, Freckles = true, Brow = 1.2f, Smile = 0.8f, Tilt = 0.5f } },
            ["road_master"] = new Garb { Coat = R(0xC8604A), Trim = R(0xF4DDB0), Under = R(0x2E4E54), Sash = R(0x2E4E54), Cord = Gold, Pants = R(0x46424E), Boots = Black, Wrap = R(0x8E6A54), Over = R(0x2E4E54), Woman = true, Sleeve = Sleeve.Wide, Hem = 46, Worn = Worn.Strap | Worn.Cape, Face = new Visage { Eyes = 0x7A4A2A, Old = true, Freckles = true, Brow = 1.2f, Smile = 0.8f, Tilt = 0.5f, Brows = 0xFFD8D0D0 } },
            ["road_plain"] = new Garb { Coat = R(0x8A6A4C), Trim = R(0x5E4836), Under = R(0xC8B698), Sash = R(0x5E4836), Cord = Bone, Pants = R(0x5A5048), Boots = Leather, Wrap = Bone, Over = R(0xA08262), Sleeve = Sleeve.Rolled, Hem = 34, Worn = Worn.Towel, Face = new Visage { Eyes = 0x5A4A3A, Brow = 0.8f, Smile = 0.6f, Tilt = 0 } },
            ["road_talisman"] = new Garb { Coat = R(0xD8B44A), Trim = R(0xA03A30), Under = R(0x6A2E34), Sash = R(0xA03A30), Cord = Red, Pants = R(0x5E4038), Boots = Black, Wrap = R(0xC09A5A), Over = R(0xF0DC98), Woman = true, Sleeve = Sleeve.Wide, Hem = 40, Worn = Worn.Panel | Worn.Soot, Face = new Visage { Eyes = 0xA0602A, Lashes = true, Brow = 1.1f, Smile = 0.3f, Tilt = 0.4f } },
            ["road_spear"] = new Garb { Coat = R(0x3E6E86), Trim = R(0xD8D0B8), Under = R(0x8A3E36), Sash = R(0x8A3E36), Cord = Red, Pants = R(0x3A4656), Boots = Leather, Wrap = R(0x6A6A70), Over = R(0x8A3E36), Skin = Tan, Sleeve = Sleeve.Fitted, Hem = 34, Worn = Worn.Tassel | Worn.Scarf, Face = new Visage { Eyes = 0x3A6A7A, Brow = 1.2f, Smile = 0.7f, Tilt = 0.6f } },
            ["road_umbrella"] = new Garb { Coat = R(0x8C86B8), Trim = R(0xDCD6EC), Under = R(0x4A4676), Sash = R(0x4A4676), Cord = R(0xDCD6EC), Pants = R(0x5E5A86), Boots = R(0x4A4676), Wrap = R(0xA49EC8), Over = R(0xBCB6DA), Skin = Pale, Woman = true, Sleeve = Sleeve.Wide, Hem = 48, Worn = Worn.Waves, Face = new Visage { Eyes = 0x5A5AA0, Lashes = true, Brow = 0.7f, Smile = 0.4f, Tilt = 0.1f } },
            ["road_courier"] = new Garb { Coat = R(0x7A7E72), Trim = R(0x5A5C52), Under = R(0xA8A48E), Sash = R(0x6A4E3A), Cord = Bone, Pants = R(0x5E5C54), Boots = R(0x8A7050), Wrap = R(0x9A8E74), Over = R(0x8E8A78), Skin = Pale, Torn = true, Hem = 36, Worn = Worn.Strap | Worn.Patches, Face = new Visage { Eyes = 0x5A5A5A, Smile = 0.1f, Tilt = 0 } },
            ["road_porter"] = new Garb { Coat = R(0x5A8A92), Trim = R(0xE8D8A8), Under = R(0x7A4A34), Sash = R(0x7A4A34), Cord = Bone, Pants = R(0x5E5A5E), Boots = Leather, Wrap = Bone, Over = R(0xE8D8A8), Skin = Umber, Sleeve = Sleeve.Bare, Hem = 24, Worn = Worn.Towel | Worn.Strap, Face = new Visage { Eyes = 0x4A3A2A, Brow = 1.3f, Smile = 1, Tilt = 0 } },
            ["road_monk"] = new Garb { Coat = R(0xD88A3A), Trim = R(0x8A3E2A), Under = R(0xF0D8A0), Sash = R(0x8A3E2A), Cord = Bone, Pants = R(0x9A7A52), Boots = R(0x9A7E58), Wrap = R(0xC8A878), Over = R(0x8A3E2A), Skin = Tan, Sleeve = Sleeve.Rolled, Hem = 40, Worn = Worn.Beads | Worn.Mantle, Face = new Visage { Eyes = 0x5A3A2A, Brow = 2, Smile = 1, Tilt = 0.2f } },
            ["road_runner"] = new Garb { Coat = R(0xB06A4A), Trim = R(0xE8C878), Under = R(0x7A3A30), Sash = R(0xC8403A), Cord = Red, Pants = R(0x7E7058), Boots = Leather, Wrap = R(0xC8403A), Over = R(0xE8C878), Skin = Umber, Sleeve = Sleeve.Bare, Hem = 20, Worn = Worn.None, Face = new Visage { Eyes = 0x5A3A22, Brow = 1.5f, Smile = 1, Tilt = 0.3f, Scar = true } },
            ["torchman"] = new Garb { Coat = R(0x7E5A3A), Trim = R(0xC8603E), Under = R(0x3E343C), Sash = R(0x9A3A36), Cord = R(0xC2A878), Pants = R(0x4A4044), Boots = Leather, Wrap = R(0x7E6A54), Over = R(0x5E4A3E), Skin = Tan, Sleeve = Sleeve.Rolled, Torn = true, Hem = 32, Worn = Worn.Soot | Worn.Strap, Face = new Visage { Eyes = 0x8A5A34, Tilt = 0.7f, Frown = 0.8f, Smile = 0.1f } },
            ["rower"] = new Garb { Coat = R(0x4A5874), Trim = R(0xC8463E), Under = R(0xDCD8CC), Sash = R(0x7E2F36), Cord = R(0xE8C8A0), Pants = R(0x3A4258), Boots = Black, Wrap = R(0x6A7890), Over = R(0xB8A070), Skin = Pale, Woman = true, Sleeve = Sleeve.Rolled, Hem = 44, Worn = Worn.Straw | Worn.Waves, Face = new Visage { Eyes = 0x5A7A9A, Lashes = true, Smile = 0.3f, Tilt = -0.2f, Brow = 0.8f } },
            ["lanternmother"] = new Garb { Coat = R(0x8A5A6E), Trim = R(0xF0C878), Under = R(0xF0E4D4), Sash = R(0x5E3E54), Cord = R(0xF0C878), Pants = R(0x54425A), Boots = Black, Wrap = R(0xA8808E), Over = R(0xE4D4BC), Skin = Pale, Woman = true, Sleeve = Sleeve.Rolled, Hem = 47, Worn = Worn.Apron, Face = new Visage { Eyes = 0x8A6A5A, Old = true, Lashes = true, Smile = 0.6f, Tilt = -0.2f, Brow = 0.8f, Brows = 0xFF7E7484 } },
            ["dikeson"] = new Garb { Coat = R(0x6E7E70), Trim = R(0x4A544E), Under = R(0xC8C4AE), Sash = R(0x8A7450), Cord = Bone, Pants = R(0x4E5A56), Boots = Leather, Wrap = R(0x7A7460), Over = R(0xA89E7E), Skin = Pale, Sleeve = Sleeve.Bare, Torn = true, Hem = 26, Worn = Worn.Towel, Face = new Visage { Eyes = 0x5E7A6E, Smile = 0.7f, Tilt = 0, Brow = 1.1f } },
            ["netmaker"] = new Garb { Coat = R(0x4E8088), Trim = R(0xD8C49A), Under = R(0xE4E0D0), Sash = R(0x6A5A4A), Cord = R(0xC2A878), Pants = R(0x46606A), Boots = Leather, Wrap = Bone, Over = R(0xC8BC98), Skin = Pale, Woman = true, Sleeve = Sleeve.Rolled, Hem = 36, Worn = Worn.Net, Face = new Visage { Eyes = 0x4E8E9A, Lashes = true, Smile = 0.1f, Tilt = 0.3f, Brow = 0.8f } },
            ["nameclerk"] = new Garb { Coat = R(0x4E4A6E), Trim = R(0xD8D0E0), Under = R(0xF0ECF0), Sash = R(0x34304E), Cord = R(0xC8B4E0), Pants = R(0x3E3A58), Boots = Black, Wrap = R(0x7A7498), Over = R(0x8E88B0), Skin = Pale, Sleeve = Sleeve.Wide, Hem = 49, Worn = Worn.Panel | Worn.Token | Worn.Beads, Face = new Visage { Eyes = 0x8A7AB0, Old = true, Smile = 0, Frown = 0.3f, Tilt = 0.2f, Brows = 0xFFC8C4D8 } },
            ["lategrown"] = new Garb { Coat = R(0xC87A6A), Trim = R(0xF0DCC0), Under = R(0xF4ECDC), Sash = R(0x5E7A8E), Cord = R(0xE8C8A0), Pants = R(0x6A5A62), Boots = Leather, Wrap = R(0xC8A898), Over = R(0xE8C8A8), Woman = true, Sleeve = Sleeve.Rolled, Hem = 38, Worn = Worn.Scarf | Worn.Patches, Face = new Visage { Eyes = 0x5A6E9A, Lashes = true, Smile = 0.9f, Tilt = -0.1f, Freckles = true } },
            ["lampkid_0"] = new Garb { Coat = R(0x7E8E5A), Trim = R(0x4E5A3E), Under = R(0xE0D8BC), Sash = R(0x5E4A3A), Cord = Bone, Pants = R(0x5A5648), Boots = Leather, Wrap = R(0x8A7A5E), Over = R(0xA8A878), Skin = Tan, Sleeve = Sleeve.Rolled, Torn = true, Hem = 26, Worn = Worn.Patches, Face = new Visage { Eyes = 0x5A6A4A, Smile = 0.2f, Tilt = 0.2f, Brow = 1.2f } },
            ["lampkid_1"] = new Garb { Coat = R(0x9A5A7E), Trim = R(0xF0D8B0), Under = R(0xF0E8DC), Sash = R(0x6A3E5A), Cord = R(0xF0D8B0), Pants = R(0x6A5264), Boots = Leather, Wrap = R(0xC8A0B0), Over = R(0xD8B0B8), Woman = true, Sleeve = Sleeve.Fitted, Hem = 34, Worn = Worn.Apron, Face = new Visage { Eyes = 0x7A4A6A, Lashes = true, Smile = 0.4f, Tilt = 0 } },
            ["lampkid_2"] = new Garb { Coat = R(0xD8C8A8), Trim = R(0x8A6A4E), Under = R(0xF4F0E4), Sash = R(0xA8703E), Cord = Bone, Pants = R(0x8A7A66), Boots = Leather, Wrap = R(0xC8B898), Over = R(0xE8DCC4), Sleeve = Sleeve.Bare, Hem = 24, Worn = Worn.Towel, Face = new Visage { Eyes = 0x7A5A3A, Smile = 1.2f, Tilt = 0, Freckles = true } },
            ["lampkid_3"] = new Garb { Coat = R(0xD8A84A), Trim = R(0x5E7A5E), Under = R(0xF0E4C0), Sash = R(0x5E7A5E), Cord = R(0x8AA06A), Pants = R(0x7A6A4A), Boots = Leather, Wrap = R(0xB89A6A), Over = R(0xE8C87A), Skin = Tan, Sleeve = Sleeve.Rolled, Hem = 28, Worn = Worn.Straw, Face = new Visage { Eyes = 0x6A5A2A, Smile = 0.8f, Tilt = -0.2f } },
            ["lampkid_4"] = new Garb { Coat = R(0x6A9AB0), Trim = R(0xF0E4D0), Under = R(0xF4F0E8), Sash = R(0xC8605A), Cord = Red, Pants = R(0x5A6E80), Boots = Black, Wrap = R(0xA8C4D0), Over = R(0xC8605A), Woman = true, Hem = 32, Worn = Worn.Scarf, Face = new Visage { Eyes = 0x4A6A9A, Lashes = true, Smile = 0.6f, Tilt = 0.1f } },
            ["nameless_0"] = new Garb { Coat = R(0x9AA0B4), Trim = R(0x7E849C), Under = R(0xB4B8C8), Sash = R(0x7E849C), Cord = R(0xA8AEC0), Pants = R(0x80869C), Boots = R(0x747A92), Wrap = R(0x9AA0B4), Over = R(0xA8AEC0), Skin = Pale, Hem = 46, Worn = Worn.None, Face = new Visage { Eyes = 0xC8D0E0, Smile = 0, Tilt = 0, Brow = 0.3f, Brows = 0xFFC0C4D4 } },
            ["nameless_1"] = new Garb { Coat = R(0x8E8AA4), Trim = R(0x74708C), Under = R(0xACA8BC), Sash = R(0x74708C), Cord = R(0x9C98B0), Pants = R(0x74708C), Boots = R(0x6A6682), Wrap = R(0x8E8AA4), Over = R(0x9C98B0), Skin = Pale, Woman = true, Sleeve = Sleeve.Wide, Hem = 51, Worn = Worn.Cape, Face = new Visage { Eyes = 0xC8C4DC, Smile = 0, Frown = 0.3f, Tilt = -0.3f, Brow = 0.3f, Brows = 0xFFC0BCD0 } },
            ["nameless_2"] = new Garb { Coat = R(0x8EA4A8), Trim = R(0x728A90), Under = R(0xACC0C0), Sash = R(0x728A90), Cord = R(0x9CB0B4), Pants = R(0x728A90), Boots = R(0x687E86), Wrap = R(0x8EA4A8), Over = R(0x9CB0B4), Skin = Pale, Sleeve = Sleeve.Bare, Torn = true, Hem = 28, Worn = Worn.None, Face = new Visage { Eyes = 0xC4DCE0, Smile = 0, Tilt = 0.2f, Brow = 0.3f, Brows = 0xFFBCD0D4 } },
            // She sells sleep and has none: quilted sleeves, a scarf over it all, eyes that have been open too long.
            ["pillowseller"] = new Garb { Coat = R(0x6A5A86), Trim = R(0xE8C8A8), Under = R(0xF0E4D4), Sash = R(0xB8707A), Cord = R(0xF0D088), Pants = R(0x4A4260), Boots = Leather, Wrap = R(0x9A8AB0), Over = R(0xD8A8A0), Skin = Pale, Woman = true, Sleeve = Sleeve.Wide, Hem = 46, Worn = Worn.Patches | Worn.Scarf | Worn.Tassel, Face = new Visage { Eyes = 0x7E6AA0, Old = true, Lashes = true, Smile = 0.5f, Tilt = -0.5f, Brow = 0.7f, Brows = 0xFF8A86A0 } },
            // Sixty years of carrying have gone into the shoulders: earth up to the knees, sleeves tied back, a pad where the pole lies.
            ["soilbearer"] = new Garb { Coat = R(0x8A5E3C), Trim = R(0xC89A5A), Under = R(0xE4D4B4), Sash = R(0x5E7A46), Cord = R(0xD8B870), Pants = R(0x5A4636), Boots = R(0x6E4A30), Wrap = R(0xB08A5A), Over = R(0x6E8A4E), Skin = Tan, Woman = true, Sleeve = Sleeve.Rolled, Hem = 30, Worn = Worn.Patches | Worn.Scarf, Face = new Visage { Eyes = 0x5A4A2A, Old = true, Smile = 0.6f, Tilt = -0.1f, Brow = 0.6f, Brows = 0xFFB8B0A0 } },
            // What walks in dreams: night in the cut of a person, and one bright thing to tell each kind by.
            ["dream_cutter"] = new Garb { Coat = R(0x3E3A6E), Trim = R(0xF08A6A), Under = R(0x2A2850), Sash = R(0xF08A6A), Cord = R(0xFFD0A0), Pants = R(0x2E2C56), Boots = R(0x24224A), Wrap = R(0x4E4A86), Over = R(0x5A5698), Skin = R(0x7A78B0), Torn = true, Hem = 36, Worn = Worn.Scarf, Face = new Visage { Eyes = 0xFFB890, Smile = 0, Frown = 0.4f, Tilt = 0.6f, Brow = 0.4f, Brows = 0xFF5A5698 } },
            ["dream_caller"] = new Garb { Coat = R(0x2E5A7A), Trim = R(0x9AE8F0), Under = R(0x1E3A56), Sash = R(0x9AE8F0), Cord = R(0xE0FCFF), Pants = R(0x24466A), Boots = R(0x1E3A56), Wrap = R(0x3E7298), Over = R(0x4A86A8), Skin = R(0x7AA8C0), Woman = true, Sleeve = Sleeve.Wide, Hem = 50, Worn = Worn.Cape | Worn.Waves, Face = new Visage { Eyes = 0xD0FFFF, Smile = 0, Tilt = 0, Brow = 0.3f, Brows = 0xFF4A86A8 } },
            ["dream_rusher"] = new Garb { Coat = R(0x6A2E56), Trim = R(0xFF7AA0), Under = R(0x44203E), Sash = R(0xFF7AA0), Cord = R(0xFFC8D8), Pants = R(0x52264A), Boots = R(0x3A1C38), Wrap = R(0x8A3E6A), Over = R(0x9A4678), Skin = R(0xA8709A), Sleeve = Sleeve.Bare, Torn = true, Hem = 22, Worn = Worn.Strap, Face = new Visage { Eyes = 0xFFB0C8, Smile = 0, Frown = 0.8f, Tilt = 0.9f, Brows = 0xFF9A4678 } },
            ["dream_heavy"] = new Garb { Coat = R(0x4A4A52), Trim = R(0xF0C850), Under = R(0x303038), Sash = R(0xF0C850), Cord = R(0xFFE8A0), Pants = R(0x3A3A42), Boots = R(0x2C2C34), Wrap = R(0x62626C), Over = R(0x74747E), Skin = R(0x90909C), Sleeve = Sleeve.Rolled, Hem = 40, Worn = Worn.Mantle | Worn.Pelt, Face = new Visage { Eyes = 0xFFE080, Smile = 0, Frown = 0.6f, Tilt = 0, Brow = 1.3f, Brows = 0xFF74747E } },
            ["dream_weeper"] = new Garb { Coat = R(0xC8C8E8), Trim = R(0x8AA8F0), Under = R(0xE8E8FC), Sash = R(0x8AA8F0), Cord = R(0xFFFFFF), Pants = R(0xA0A0C8), Boots = R(0x9090BC), Wrap = R(0xC8C8E8), Over = R(0xD8D8F4), Skin = R(0xD0D0EC), Woman = true, Sleeve = Sleeve.Wide, Hem = 52, Worn = Worn.Cape, Face = new Visage { Eyes = 0x6A90F0, Smile = -0.6f, Frown = 0.5f, Tilt = -0.8f, Lashes = true, Brow = 0.5f, Brows = 0xFF9090BC } }
        };

        static readonly Ramp Raven = new Ramp(0xFF14122A, 0xFF1F1D3C, 0xFF2F2E52, 0xFF4C5184, 0xFF8C9BCB), Brown = R(0x6B4836), Silver = new Ramp(0xFF4C4C6C, 0xFF8E93B4, 0xFFC9CEDF, 0xFFE8ECF5, 0xFFFFFFFF), Grey = R(0x8B8794), Ash = R(0x55505E), Tea = R(0x44303A);

        static readonly Dictionary<string, HairLook> hairs = new Dictionary<string, HairLook>
        {
            ["loose"] = new HairLook { Color = Raven, Band = Red, Bangs = Bangs.Side, Long = true, Locks = 20, Loose = true },
            ["topknot"] = new HairLook { Color = Raven, Band = Red, Bangs = Bangs.Parted, Tail = true, Top = Top.PinnedBun, Pin = 0xE2B252, Locks = 12 },
            ["half_up"] = new HairLook { Color = Raven, Band = R(0x3FA58C), Bangs = Bangs.Parted, Long = true, Top = Top.PinnedBun, Pin = 0x6FD6B4, Locks = 18 },
            ["bun"] = new HairLook { Color = Raven, Band = R(0x4A6FA0), Bangs = Bangs.Swept, Top = Top.Crown, Pin = 0xB9C6D8, Locks = 0 },
            ["braid"] = new HairLook { Color = Raven, Band = Red, Bangs = Bangs.Parted, Braid = true, Locks = 6 },
            ["twin_buns"] = new HairLook { Color = Raven, Band = Red, Bangs = Bangs.Blunt, Top = Top.Twin, Locks = 18 },
            ["short"] = new HairLook { Color = Raven, Band = Red, Bangs = Bangs.Jagged, Locks = 9, Loose = true },
            ["duelist"] = new HairLook { Color = Tea, Band = Bone, Bangs = Bangs.Jagged, Tail = true, Banded = true, Top = Top.Tuft, Locks = 10, Loose = true },
            ["ferryman"] = new HairLook { Color = Ash, Band = R(0xC79A52), Bangs = Bangs.Parted, Braid = true, Streak = true, Locks = 8 },
            ["fisher"] = new HairLook { Color = Tea, Band = R(0xD5613E), Bangs = Bangs.Parted, Headscarf = true, Top = Top.NapeBun, Locks = 13 },
            ["herbalist"] = new HairLook { Color = Brown, Band = R(0x6FA04A), Bangs = Bangs.Side, Long = true, Pin = 0x8FCB5A, Locks = 18, Loose = true },
            ["porter"] = new HairLook { Color = R(0x3A2C34), Band = Red, Bangs = Bangs.Jagged, Banded = true, Top = Top.Tuft, Locks = 5 },
            ["healer"] = new HairLook { Color = R(0x3E2E3C), Band = R(0xE0B454), Bangs = Bangs.Parted, Top = Top.NapeBun, Pin = 0xF0CF6A, Streak = true, Locks = 12 },
            ["sister"] = new HairLook { Color = Silver, Band = Bone, Bangs = Bangs.Blunt, Long = true, Locks = 24 },
            ["abbot"] = new HairLook { Color = Grey, Band = Red, Bangs = Bangs.Swept, Top = Top.Crown, Pin = 0xE2B252, Locks = 14 },
            ["novice"] = new HairLook { Color = Raven, Band = Red, Bangs = Bangs.Blunt, Banded = true, Top = Top.Bun, Locks = 8 },
            ["wanderer"] = new HairLook { Color = Brown, Band = R(0x6A3040), Bangs = Bangs.Side, Long = true, Locks = 15, Loose = true },
            ["collier"] = new HairLook { Color = Grey, Band = R(0x9A5A34), Bangs = Bangs.Swept, Banded = true, Top = Top.Bun, Locks = 6 },
            ["seeker"] = new HairLook { Color = R(0x3B2A50), Band = Red, Bangs = Bangs.Jagged, Long = true, Locks = 22, Loose = true },
            ["dikekeeper"] = new HairLook { Color = Silver, Band = R(0x3E5468), Bangs = Bangs.Swept, Banded = true, Top = Top.Bun, Locks = 8 },
            ["noodle"] = new HairLook { Color = R(0x35263A), Band = R(0xE8C25A), Bangs = Bangs.Side, Top = Top.NapeBun, Headscarf = true, Locks = 9 },
            ["thatcher"] = new HairLook { Color = Tea, Band = R(0xE0C878), Bangs = Bangs.Jagged, Tail = true, Banded = true, Locks = 7, Loose = true },
            ["drummer"] = new HairLook { Color = Ash, Band = Red, Bangs = Bangs.Parted, Long = true, Top = Top.PinnedBun, Pin = 0xE2B252, Locks = 16 },
            ["peddler"] = new HairLook { Color = Brown, Band = R(0xC8506A), Bangs = Bangs.Blunt, Braid = true, Banded = true, Locks = 10 },
            ["carter"] = new HairLook { Color = Ash, Band = R(0xC86A3E), Bangs = Bangs.Swept, Top = Top.Bun, Banded = true, Locks = 7 },
            ["bandit"] = new HairLook { Color = Tea, Band = R(0x7A4A3A), Bangs = Bangs.Jagged, Tail = true, Banded = true, Locks = 9, Loose = true },
            ["runner_mother"] = new HairLook { Color = Tea, Band = R(0xB89A7A), Bangs = Bangs.Parted, Headscarf = true, Top = Top.NapeBun, Locks = 10 },
            ["runner_old"] = new HairLook { Color = Silver, Band = Bone, Bangs = Bangs.Swept, Banded = true, Top = Top.Bun, Locks = 6 },
            ["runner_boy"] = new HairLook { Color = Brown, Band = Red, Bangs = Bangs.Jagged, Top = Top.Tuft, Locks = 5, Loose = true },
            ["saltmaker"] = new HairLook { Color = Brown, Band = R(0x4E8AA8), Bangs = Bangs.Parted, Headscarf = true, Braid = true, Locks = 9 },
            ["lampman"] = new HairLook { Color = Grey, Band = R(0xC8A04A), Bangs = Bangs.Side, Long = true, Tail = true, Locks = 16 },
            ["diver"] = new HairLook { Color = R(0x2E3A4C), Band = R(0xE8875A), Bangs = Bangs.Swept, Banded = true, Top = Top.NapeBun, Locks = 6, Loose = true },
            ["shrinekeeper"] = new HairLook { Color = Silver, Band = R(0xC24A3C), Bangs = Bangs.Swept, Top = Top.PinnedBun, Pin = 0xE9DFC8, Locks = 10 },
            ["innkeeper"] = new HairLook { Color = Brown, Band = R(0x4A5A48), Bangs = Bangs.Swept, Banded = true, Top = Top.Tuft, Locks = 6 },
            ["captain"] = new HairLook { Color = Grey, Band = R(0x6A3038), Bangs = Bangs.Swept, Top = Top.Crown, Pin = 0xD9A94A, Locks = 9 },
            ["scribe"] = new HairLook { Color = Raven, Band = R(0x3E4468), Bangs = Bangs.Parted, Top = Top.PinnedBun, Pin = 0x8A5A3E, Locks = 15, Loose = true },
            ["lanternsmith"] = new HairLook { Color = R(0x6A3A34), Band = R(0x3E7A78), Bangs = Bangs.Jagged, Headscarf = true, Top = Top.NapeBun, Locks = 9 },
            ["fence"] = new HairLook { Color = Raven, Band = Gold, Bangs = Bangs.Side, Long = true, Tail = true, Streak = true, Locks = 16 },
            ["swordsman"] = new HairLook { Color = R(0x3A2438), Band = R(0xD85A68), Bangs = Bangs.Side, Tail = true, Banded = true, Top = Top.Tuft, Locks = 17 },
            ["talismanist"] = new HairLook { Color = Ash, Band = R(0xE4D28A), Bangs = Bangs.Parted, Long = true, Top = Top.PinnedBun, Pin = 0xC04438, Streak = true, Locks = 20 },
            ["tinker"] = new HairLook { Color = Silver, Band = R(0x8A4434), Bangs = Bangs.Jagged, Banded = true, Top = Top.Bun, Locks = 5, Loose = true },
            ["watchman"] = new HairLook { Color = Raven, Band = R(0x8A3A36), Bangs = Bangs.Blunt, Top = Top.Bun, Locks = 6 },
            ["swordelder"] = new HairLook { Color = Silver, Band = R(0x3A3450), Bangs = Bangs.Swept, Top = Top.Crown, Banded = true, Locks = 10, Streak = true, Pin = 0xC04A5A },
            ["pillelder"] = new HairLook { Color = Ash, Band = R(0x3E8A80), Bangs = Bangs.Jagged, Top = Top.Bun, Banded = true, Locks = 4, Loose = true },
            ["teaseller"] = new HairLook { Color = Silver, Band = R(0x8A5A48), Bangs = Bangs.Parted, Top = Top.NapeBun, Pin = 0xB08848, Locks = 7, Loose = true },
            ["beastkeeper"] = new HairLook { Color = R(0xB08A5A), Band = R(0x9A5A3E), Bangs = Bangs.Swept, Top = Top.Bun, Locks = 16, Loose = true },
            ["sitter"] = new HairLook { Color = Silver, Band = R(0x5A6070), Bangs = Bangs.Swept, Long = true, Top = Top.Bun, Locks = 24, Loose = true },
            ["borrower"] = new HairLook { Color = R(0x8A93B4), Band = R(0xD8484A), Bangs = Bangs.Blunt, Top = Top.NapeBun, Locks = 17, Loose = true, Pin = 0xE4E8F4 },
            ["flagmaker"] = new HairLook { Color = R(0x4A2C30), Band = R(0xE8B44E), Bangs = Bangs.Side, Top = Top.NapeBun, Headscarf = true, Locks = 12, Pin = 0xE4E8F4 },
            ["blade_young"] = new HairLook { Color = R(0x2E2A40), Band = R(0xC04A5A), Bangs = Bangs.Parted, Top = Top.Tuft, Banded = true, Tail = true, Locks = 9 },
            ["blade_young_1"] = new HairLook { Color = R(0x4A3240), Band = R(0xD4DEEE), Bangs = Bangs.Blunt, Top = Top.None, Tail = true, Banded = true, Locks = 15 },
            ["cup_young"] = new HairLook { Color = R(0x5A3C30), Band = R(0x3E8A80), Bangs = Bangs.Jagged, Top = Top.Bun, Banded = true, Locks = 7, Loose = true },
            ["cup_young_1"] = new HairLook { Color = R(0x3A2830), Band = R(0xE8B44E), Bangs = Bangs.Side, Top = Top.Twin, Locks = 12 },
            ["anchorer"] = new HairLook { Color = Ash, Band = R(0xD8B87A), Bangs = Bangs.Swept, Banded = true, Top = Top.Tuft, Locks = 6, Loose = true },
            ["cranekeeper"] = new HairLook { Color = Raven, Band = R(0xC8403E), Bangs = Bangs.Parted, Long = true, Top = Top.PinnedBun, Pin = 0xF4F4F8, Streak = true, Locks = 22 },
            ["gatechild"] = new HairLook { Color = Raven, Band = R(0xE8875A), Bangs = Bangs.Blunt, Top = Top.Twin, Locks = 9 },
            ["sweeper"] = new HairLook { Color = Silver, Band = R(0x6A6484), Bangs = Bangs.Side, Long = true, Top = Top.Bun, Locks = 20, Loose = true },
            ["stepmender"] = new HairLook { Color = Silver, Band = R(0x4E5650), Bangs = Bangs.Swept, Banded = true, Top = Top.Bun, Locks = 9, Loose = true },
            ["mountaincook"] = new HairLook { Color = Grey, Band = R(0x6A7A5E), Bangs = Bangs.Parted, Headscarf = true, Top = Top.NapeBun, Streak = true, Locks = 6 },
            ["pupil_ox"] = new HairLook { Color = R(0x3E2E2A), Band = R(0x7E9A5E), Bangs = Bangs.Jagged, Top = Top.Tuft, Banded = true, Locks = 4, Loose = true },
            ["pupil_storm"] = new HairLook { Color = R(0x3A3A5E), Band = R(0xE8C86A), Bangs = Bangs.Blunt, Top = Top.Twin, Long = true, Locks = 17 },
            ["pupil_pot"] = new HairLook { Color = R(0x2E2428), Band = Bone, Bangs = Bangs.Swept, Top = Top.Bun, Banded = true, Locks = 3 },
            ["pupil_exam"] = new HairLook { Color = Raven, Band = R(0x3E4A6E), Bangs = Bangs.Parted, Top = Top.Crown, Pin = 0xE9DFC8, Locks = 13, Loose = true },
            ["pupil_quiet"] = new HairLook { Color = R(0x4A5A50), Band = R(0xD8DCC4), Bangs = Bangs.Side, Braid = true, Locks = 19 },
            ["nightthief"] = new HairLook { Color = R(0x2E2A34), Band = R(0x34384E), Bangs = Bangs.Jagged, Headscarf = true, Locks = 4 },
            ["nightbrute"] = new HairLook { Color = Tea, Band = R(0xA8905E), Bangs = Bangs.Jagged, Top = Top.Tuft, Banded = true, Locks = 6, Loose = true },
            ["road_disciple"] = new HairLook { Color = Raven, Band = R(0x3E5E86), Bangs = Bangs.Parted, Top = Top.Bun, Tail = true, Banded = true, Locks = 13 },
            ["road_senior"] = new HairLook { Color = Raven, Band = R(0x2E4A72), Bangs = Bangs.Swept, Top = Top.Crown, Long = true, Streak = true, Locks = 15 },
            ["road_trickster"] = new HairLook { Color = Tea, Band = R(0xF0C050), Bangs = Bangs.Jagged, Top = Top.Tuft, Banded = true, Loose = true, Locks = 9 },
            ["road_hermit"] = new HairLook { Color = R(0x7E7A78), Band = R(0x8A7A5C), Bangs = Bangs.Parted, Top = Top.Bun, Long = true, Loose = true, Locks = 16 },
            ["road_granny"] = new HairLook { Color = R(0xC4BEBC), Band = R(0xC8A878), Bangs = Bangs.Parted, Top = Top.NapeBun, Headscarf = true, Locks = 6 },
            ["road_bandit"] = new HairLook { Color = Tea, Band = R(0x8A4236), Bangs = Bangs.Jagged, Banded = true, Loose = true, Locks = 9 },
            ["road_brute"] = new HairLook { Color = Tea, Band = R(0x8A4236), Bangs = Bangs.Blunt, Top = Top.Tuft, Locks = 5 },
            ["road_elder"] = new HairLook { Color = R(0xDCD6D2), Band = R(0x5E5640), Bangs = Bangs.Swept, Top = Top.Bun, Locks = 8 },
            ["road_fruitman"] = new HairLook { Color = R(0x4A3440), Band = R(0xE8B07A), Bangs = Bangs.Side, Top = Top.NapeBun, Locks = 8 },
            ["road_kid"] = new HairLook { Color = R(0x5A3E30), Band = R(0x4E6A7A), Bangs = Bangs.Jagged, Loose = true, Locks = 6 },
            ["road_widow"] = new HairLook { Color = Raven, Band = R(0xE6E0D4), Bangs = Bangs.Parted, Top = Top.NapeBun, Headscarf = true, Locks = 12 },
            ["road_girl"] = new HairLook { Color = R(0x6A3E2E), Band = R(0xF4DDB0), Bangs = Bangs.Blunt, Top = Top.Twin, Banded = true, Locks = 8 },
            ["road_master"] = new HairLook { Color = R(0xE4DEE0), Band = R(0xF4DDB0), Bangs = Bangs.Swept, Top = Top.Twin, Tail = true, Banded = true, Locks = 12 },
            ["road_plain"] = new HairLook { Color = R(0x5E4636), Band = R(0x5E4836), Bangs = Bangs.Side, Top = Top.Bun, Locks = 7 },
            ["road_talisman"] = new HairLook { Color = R(0x6E2E30), Band = R(0xD8B44A), Bangs = Bangs.Jagged, Top = Top.PinnedBun, Pin = 0xD8B44A, Loose = true, Locks = 12 },
            ["road_spear"] = new HairLook { Color = Raven, Band = R(0x8A3E36), Bangs = Bangs.Swept, Tail = true, Banded = true, Locks = 10 },
            ["road_umbrella"] = new HairLook { Color = R(0x3E3A66), Band = R(0xDCD6EC), Bangs = Bangs.Side, Top = Top.PinnedBun, Long = true, Pin = 0xDCD6EC, Locks = 18 },
            ["road_courier"] = new HairLook { Color = R(0x4E463E), Band = R(0x5A5C52), Bangs = Bangs.Parted, Top = Top.Bun, Locks = 8 },
            ["road_porter"] = new HairLook { Color = Raven, Band = R(0xE8D8A8), Bangs = Bangs.Jagged, Banded = true, Locks = 6 },
            ["road_monk"] = new HairLook { Color = R(0x8E7060), Band = R(0x8A3E2A), Bangs = Bangs.Blunt, Headscarf = true, Locks = 4 },
            ["road_runner"] = new HairLook { Color = R(0x6A4028), Band = R(0xC8403A), Bangs = Bangs.Swept, Top = Top.Tuft, Banded = true, Loose = true, Locks = 7 },
            ["torchman"] = new HairLook { Color = Brown, Band = R(0x9A3A36), Bangs = Bangs.Swept, Tail = true, Banded = true, Locks = 8, Loose = true },
            ["rower"] = new HairLook { Color = Raven, Band = R(0xC8463E), Bangs = Bangs.Side, Long = true, Top = Top.NapeBun, Pin = 0xF2EEE4, Locks = 18, Loose = true },
            ["lanternmother"] = new HairLook { Color = Grey, Band = R(0xF0C878), Bangs = Bangs.Parted, Top = Top.PinnedBun, Pin = 0xE8A048, Streak = true, Locks = 7 },
            ["dikeson"] = new HairLook { Color = R(0x3E4644), Band = R(0x8A7450), Bangs = Bangs.Jagged, Top = Top.Tuft, Banded = true, Locks = 7, Loose = true },
            ["netmaker"] = new HairLook { Color = R(0x34485A), Band = R(0xD8C49A), Bangs = Bangs.Swept, Braid = true, Locks = 16 },
            ["nameclerk"] = new HairLook { Color = Silver, Band = R(0x4E4A6E), Bangs = Bangs.Parted, Top = Top.Crown, Pin = 0xC8B4E0, Long = true, Locks = 19 },
            ["lategrown"] = new HairLook { Color = Raven, Band = R(0xC8605A), Bangs = Bangs.Side, Top = Top.NapeBun, Streak = true, Locks = 12, Loose = true },
            ["lampkid_0"] = new HairLook { Color = Brown, Band = R(0x4E5A3E), Bangs = Bangs.Jagged, Top = Top.Tuft, Banded = true, Locks = 4, Loose = true },
            ["lampkid_1"] = new HairLook { Color = Raven, Band = R(0xF0D8B0), Bangs = Bangs.Parted, Braid = true, Locks = 10 },
            ["lampkid_2"] = new HairLook { Color = Tea, Band = R(0xA8703E), Bangs = Bangs.Blunt, Locks = 5 },
            ["lampkid_3"] = new HairLook { Color = R(0x5A4028), Band = R(0x8AA06A), Bangs = Bangs.Swept, Top = Top.Tuft, Locks = 3, Loose = true },
            ["lampkid_4"] = new HairLook { Color = Raven, Band = Red, Bangs = Bangs.Blunt, Top = Top.Twin, Locks = 8 },
            ["nameless_0"] = new HairLook { Color = R(0x868CA2), Band = R(0x9AA0B4), Bangs = Bangs.Side, Long = true, Locks = 22, Loose = true },
            ["nameless_1"] = new HairLook { Color = R(0x7A7692), Band = R(0x8E8AA4), Bangs = Bangs.Parted, Long = true, Locks = 26, Loose = true },
            ["nameless_2"] = new HairLook { Color = R(0x78909A), Band = R(0x8EA4A8), Bangs = Bangs.Jagged, Locks = 9, Loose = true },
            ["pillowseller"] = new HairLook { Color = R(0xA8A0B8), Band = R(0xB8707A), Bangs = Bangs.Side, Top = Top.PinnedBun, Pin = 0xF4F0E8, Long = true, Locks = 14, Loose = true },
            ["soilbearer"] = new HairLook { Color = R(0xC0B8AC), Band = R(0x6E8A4E), Bangs = Bangs.Swept, Top = Top.Bun, Banded = true, Locks = 7, Loose = true },
            ["dream_cutter"] = new HairLook { Color = R(0x2A2656), Band = R(0xF08A6A), Bangs = Bangs.Jagged, Top = Top.Tuft, Locks = 12, Loose = true },
            ["dream_caller"] = new HairLook { Color = R(0x1E4666), Band = R(0x9AE8F0), Bangs = Bangs.Parted, Long = true, Locks = 26, Loose = true },
            ["dream_rusher"] = new HairLook { Color = R(0x561E46), Band = R(0xFF7AA0), Bangs = Bangs.Swept, Banded = true, Tail = true, Long = true, Locks = 14 },
            ["dream_heavy"] = new HairLook { Color = R(0x34343C), Band = R(0xF0C850), Bangs = Bangs.Blunt, Top = Top.Bun, Locks = 8 },
            ["dream_weeper"] = new HairLook { Color = R(0xB0B0DC), Band = R(0x8AA8F0), Bangs = Bangs.Side, Long = true, Locks = 28, Loose = true }
        };

        static readonly Dictionary<string, Visage> faces = new Dictionary<string, Visage>
        {
            ["face_m_calm"] = new Visage { Eyes = 0x4A6FA8 },
            ["face_m_sharp"] = new Visage { Eyes = 0x9A6A34, Tilt = 1.1f, Brow = 1.4f, Frown = 0.9f, Smile = 0.1f },
            ["face_m_gentle"] = new Visage { Eyes = 0x5F7F54, Tilt = -0.1f, Brow = 0.9f, Smile = 0.9f },
            ["face_m_bold"] = new Visage { Eyes = 0x3F8A74, Tilt = 0.6f, Brow = 1.9f, Frown = 0.4f, Smile = 0.7f, Stubble = true },
            ["face_f_calm"] = new Visage { Eyes = 0x4F74B8, Lashes = true, Brow = 0.8f },
            ["face_f_sharp"] = new Visage { Eyes = 0xA8683A, Lashes = true, Tilt = 1.2f, Brow = 0.9f, Frown = 0.8f, Smile = 0.1f },
            ["face_f_gentle"] = new Visage { Eyes = 0x6E8F5E, Lashes = true, Tilt = 0, Brow = 0.7f, Smile = 0.9f },
            ["face_f_bold"] = new Visage { Eyes = 0x3F9A82, Lashes = true, Tilt = 0.7f, Brow = 1.1f, Smile = 1.2f }
        };

        public static bool Knows(in Look k) => garbs.ContainsKey(k.Body) && hairs.ContainsKey(k.Hair) && (k.Face == null || faces.ContainsKey(k.Face)) && (k.Weapon == null || Gear.Weapons.ContainsKey(k.Weapon)) && (k.Robe == null || Gear.Robes.ContainsKey(k.Robe)) && (k.Head == null || Gear.Heads.Contains(k.Head))
            && (k.Hands == null || Gear.Hands.ContainsKey(k.Hands)) && (k.Belt == null || Gear.Belts.ContainsKey(k.Belt)) && (k.Feet == null || Gear.Feet.ContainsKey(k.Feet)) && (k.Ring == null || Gear.Rings.ContainsKey(k.Ring)) && (k.Charm == null || Gear.Charms.Contains(k.Charm));
        public static Garb GarbOf(in Look k) => Gear.Over(garbs[k.Body], k);
        public static HairLook HairOf(in Look k) => Gear.Over(hairs[k.Hair], k);
        public static Visage FaceOf(in Look k) => k.Face == null ? garbs[k.Body].Face : faces[k.Face];
        public static bool IsWoman(in Look k) => k.Cut != null || garbs[k.Body].Woman;
        public static bool Drapes(in Look k) => (k.Robe == null ? garbs[k.Body] : Gear.Robes[k.Robe]).Sleeve == Sleeve.Wide;
    }
}
