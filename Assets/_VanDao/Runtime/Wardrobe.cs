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

    /// <summary>Turns an appearance recipe or a trade into what FigurePainter wears. The only place that knows which part id is which clothes.</summary>
    public static class Wardrobe
    {
        public static Look Player(CosmeticCatalog catalog, AppearanceRecipe a) =>
            Self(catalog.ResolvePart("sex", a.SexId), catalog.ResolvePart("face", a.FaceId), catalog.ResolvePart("skin", a.SkinId), catalog.ResolvePart("hair", a.HairId), catalog.ResolvePart("build", a.BuildId), catalog.ResolvePart("outer", a.OuterId));

        /// <summary>The same with what they really wear on top, as far as the player lets it show.</summary>
        public static Look Player(CosmeticCatalog catalog, AppearanceRecipe a, World w)
        {
            Look k = Player(catalog, a);
            if (w.Goods == null) return k;
            string On(GearSlot slot) => w.ShowsGear(slot, a) ? w.Worn(slot).Def.Id : null;
            k.Robe = On(GearSlot.Robe); k.Head = On(GearSlot.Head); k.Hands = On(GearSlot.Hands); k.Belt = On(GearSlot.Belt); k.Feet = On(GearSlot.Feet); k.Ring = On(GearSlot.Ring); k.Charm = On(GearSlot.Charm);
            k.Weapon = On(GearSlot.Weapon) ?? k.Weapon;
            k.Hat = k.Head == "head.hat" || k.Head == "head.angler";
            if (Gear.Weapons[k.Weapon].Sheath == null) { k.Scabbard = false; k.Habit = Habit.Plain; }
            return k;
        }

        public static Look Self(bool wideSleeves, bool topknot) =>
            Self("sex.male", "face.calm", "skin_tone.ivory", topknot ? "hair.topknot" : "hair.loose_long", "build.even", wideSleeves ? "outer.wide_sleeve" : "outer.ferry_short");

        static string Tail(string id) => id.Substring(id.IndexOf('.') + 1);

        /// <summary>The player. Everything here is only how they look: reach and speed are the same for every build.</summary>
        public static Look Self(string sex, string face, string skin, string hair, string build, string outer)
        {
            bool woman = sex == "sex.female";
            float wide = build == "build.slim" ? 0.9f : build == "build.sturdy" ? 1.15f : build == "build.tall" ? 0.94f : 1;
            float tall = build == "build.slim" ? 0.99f : build == "build.sturdy" ? 1.03f : build == "build.tall" ? 1.1f : 1.02f;
            var look = new Look
            {
                Body = outer == "outer.wide_sleeve" ? "player_wide" : outer == "outer.ferry_short" ? "player_short" : "player_" + Tail(outer),
                Hair = hair == "hair.loose_long" ? "loose" : Tail(hair), Scabbard = true, Weapon = "sword", Stance = (woman ? 7 : 8) * wide, Broad = wide * (woman ? 0.9f : 1), Tall = tall * (woman ? 0.96f : 1), Habit = Habit.Scabbard
            };
            look.Face = (woman ? "face_f_" : "face_m_") + Tail(face);
            look.Cut = woman ? "_f" : null;
            look.Girth = wide;
            look.Limbs = (woman ? 0.9f : 1) * (0.4f + 0.6f * wide);
            look.Skin = skin == "skin_tone.fair" ? new Tone(1, 1, 1) : skin == "skin_tone.honey" ? new Tone(0.864f, 0.759f, 0.66f) : skin == "skin_tone.brown" ? new Tone(0.712f, 0.58f, 0.476f) : new Tone(0.96f, 0.929f, 0.893f);
            return look;
        }

        public static readonly Look Duelist = new Look { Body = "duelist", Hair = "duelist", Weapon = "dao", Stance = 12, Broad = 1.14f, Tall = 1.06f, Habit = Habit.Looming };
        public static readonly Look Ferryman = new Look { Body = "ferryman", Hair = "ferryman", Hat = true, Pole = true, Stance = 6, Broad = 0.9f, Tall = 0.95f, Habit = Habit.Pole };

        public static readonly Look Sister = new Look { Body = "sister", Hair = "sister", Stance = 6, Broad = 0.86f, Tall = 0.94f, Habit = Habit.Folded };

        /// <summary>Only ever seen as a shadow in the rain.</summary>
        public static readonly Look Lender = new Look { Body = "abbot", Hair = "wanderer", Weapon = "sword", Stance = 7, Broad = 1, Tall = 1.1f, Habit = Habit.Plain };

        /// <summary>The night watch, broad or narrow, so three of them are not one man three times.</summary>
        public static Look Watchman(int number) => new Look { Body = "watchman", Hair = "watchman", Hat = true, Pole = true, Stance = 8, Broad = 1.04f - number % 3 * 0.07f, Tall = 1.05f - number % 2 * 0.07f, Habit = Habit.Pole };

        /// <summary>The one with the staff, who only ever holds somebody up.</summary>
        public static readonly Look Bandit = new Look { Body = "bandit", Hair = "bandit", Pole = true, Stance = 10, Broad = 1.06f, Tall = 1.02f, Habit = Habit.Pole };

        /// <summary>Whoever runs for the crates: a mother, a grandfather, a boy. Always the same three.</summary>
        /// <summary>The young ones who mind the flags of a house.</summary>
        public static Look Disciple(bool blade, int who) => new Look { Body = blade ? "blade_young" : "cup_young", Hair = (blade ? "blade_young" : "cup_young") + (who % 2 == 0 ? "" : "_1"), Stance = 7, Broad = who % 2 == 0 ? 0.94f : 0.88f, Tall = who % 2 == 0 ? 0.98f : 0.94f, Habit = blade ? Habit.Folded : Habit.Plain };

        public static Look Runner(int who) => who == 0 ? new Look { Body = "runner_mother", Hair = "runner_mother", Stance = 6.5f, Broad = 0.88f, Tall = 0.94f, Habit = Habit.Plain }
            : who == 1 ? new Look { Body = "runner_old", Hair = "runner_old", Stance = 7, Broad = 0.96f, Tall = 0.92f, Habit = Habit.Plain } : new Look { Body = "runner_boy", Hair = "runner_boy", Stance = 6, Broad = 0.8f, Tall = 0.84f, Habit = Habit.Plain };

        /// <summary>Whoever climbs up at night.</summary>
        public static Look Climber(ClimberKind kind, int who) => kind == ClimberKind.Brute ? new Look { Body = "nightbrute", Hair = "nightbrute", Stance = 11, Broad = 1.22f, Tall = 1.1f, Habit = Habit.Akimbo }
            : kind == ClimberKind.Torch ? new Look { Body = "torchman", Hair = "torchman", Pole = true, Stance = 8, Broad = 1, Tall = 1 - who % 2 * 0.05f, Habit = Habit.Pole } : new Look { Body = "nightthief", Hair = "nightthief", Stance = 7, Broad = 0.9f - who % 2 * 0.04f, Tall = 0.95f + who % 3 * 0.03f, Habit = Habit.Plain };

        /// <summary>Five of them, from the tallest to the smallest.</summary>
        public static Look LampKid(int which) => new Look { Body = "lampkid_" + which, Hair = "lampkid_" + which, Stance = 5, Broad = which == 2 ? 0.86f : 0.78f, Tall = 0.78f - which * 0.035f, Habit = Habit.Plain };
        /// <summary>Whoever has no name looks a little like everybody.</summary>
        public static Look Nameless(NamelessKind kind, int look) => new Look { Body = "nameless_" + (int)kind, Hair = "nameless_" + (int)kind, Stance = 6.5f, Broad = kind == NamelessKind.Runner ? 0.8f : 0.88f + look % 3 * 0.05f, Tall = kind == NamelessKind.Runner ? 0.86f : 0.94f + look % 4 * 0.03f, Habit = kind == NamelessKind.Mourner ? Habit.Folded : Habit.Plain };

        /// <summary>What walks in a dream. The six that look alike wear whoever is dreaming.</summary>
        public static Look Dreamt(ShapeKind kind, int look, string dreamer)
        {
            if (kind == ShapeKind.Crowd) { Look k = dreamer == DreamDef.Nobody ? Nameless(NamelessKind.Mourner, 0) : Of(dreamer == DreamDef.Own ? DreamDef.Trade : dreamer).Look; k.Weapon = null; k.Pole = false; k.Pack = null; return k; }
            string body = "dream_" + kind.ToString().ToLowerInvariant();
            float vary = look % 3 * 0.04f;
            switch (kind)
            {
                case ShapeKind.Caller: return new Look { Body = body, Hair = body, Stance = 6, Broad = 0.82f + vary, Tall = 1.02f + vary, Habit = Habit.Folded };
                case ShapeKind.Rusher: return new Look { Body = body, Hair = body, Stance = 9, Broad = 0.94f + vary, Tall = 0.9f + vary, Habit = Habit.Looming };
                case ShapeKind.Heavy: return new Look { Body = body, Hair = body, Stance = 10, Broad = 1.24f, Tall = 1.08f + vary, Habit = Habit.Looming };
                case ShapeKind.Weeper: return new Look { Body = body, Hair = body, Stance = 5.5f, Broad = 0.8f, Tall = 0.9f + vary, Habit = Habit.Folded };
                default: return new Look { Body = body, Hair = body, Stance = 7.5f, Broad = 0.9f + vary, Tall = 0.96f + vary, Habit = Habit.Plain, Weapon = "dao" };
            }
        }

        /// <summary>Whoever is met on the road. The one who wears the player's clothes is dressed by whoever knows what those are.</summary>
        public static Look Wayfarer(string look)
        {
            string id = look.Substring(5);
            Look Of(float stance, float broad, float tall, Habit habit) => new Look { Body = "road_" + id, Hair = "road_" + id, Stance = stance, Broad = broad, Tall = tall, Habit = habit };
            Look Armed(Look k, string weapon) { k.Weapon = weapon; k.Scabbard = weapon == "sword"; return k; }
            Look Staff(Look k) { k.Pole = true; return k; }
            Look Masked(Look k, string mask) { k.Mask = mask; return k; }
            switch (id)
            {
                case "disciple": return Of(6, 0.86f, 0.95f, Habit.Folded);
                case "senior": return Armed(Of(7.5f, 0.98f, 1.06f, Habit.Scabbard), "sword");
                case "trickster": return Of(8, 0.92f, 0.98f, Habit.Akimbo);
                case "hermit": return Of(7, 0.94f, 1.02f, Habit.Folded);
                case "granny": return Staff(Of(6, 0.9f, 0.85f, Habit.Pole));
                case "bandit": return Armed(Of(9, 1, 1, Habit.Akimbo), "dao");
                case "brute": return Of(11, 1.24f, 1.12f, Habit.Plain);
                case "elder": return Staff(Of(8, 1.04f, 0.97f, Habit.Pole));
                case "fruitman": return Of(7.5f, 0.96f, 1, Habit.Folded);
                case "kid": return Of(5.5f, 0.8f, 0.76f, Habit.Plain);
                case "widow": return Of(6, 0.88f, 0.96f, Habit.Folded);
                case "girl": return Of(6, 0.8f, 0.78f, Habit.Strap);
                case "master": return Armed(Of(7, 0.88f, 0.96f, Habit.Folded), "weapon.trainingsword");
                case "plain": return Of(7, 0.96f, 0.99f, Habit.Plain);
                case "talisman": return Of(7, 0.88f, 0.98f, Habit.Akimbo);
                case "spear": return Staff(Of(8.5f, 0.98f, 1.04f, Habit.Pole));
                case "umbrella": return Of(5.5f, 0.86f, 1, Habit.Folded);
                case "courier": return Of(7, 0.94f, 1, Habit.Plain);
                case "porter": return Of(10, 1.12f, 1, Habit.Strap);
                case "collector": return Of(6.5f, 0.9f, 1.06f, Habit.Folded);
                case "hunter": return Staff(Of(8.5f, 1.02f, 1.05f, Habit.Pole));
                case "challenger": return Armed(Of(8, 0.92f, 0.98f, Habit.Scabbard), "sword");
                case "monk": return Of(11, 1.24f, 1.08f, Habit.Akimbo);
                case "runner": return Of(10.5f, 1.14f, 1.03f, Habit.Akimbo);
                // guests of the market under the cellar: the mask is handed down, the coat goes with it
                case "g_fox": return Masked(Of(6, 0.88f, 1.02f, Habit.Folded), "fox");
                case "g_buffalo": return Masked(Armed(Of(11, 1.24f, 1.08f, Habit.Akimbo), "dao"), "buffalo");
                case "g_owl": return Masked(Of(7, 0.98f, 1.04f, Habit.Folded), "owl");
                case "g_carp": return Masked(Of(6.5f, 0.9f, 0.94f, Habit.Folded), "carp");
                case "g_monkey": return Masked(Of(8, 0.88f, 0.9f, Habit.Akimbo), "monkey");
                case "g_tiger": return Masked(Armed(Of(9.5f, 1.12f, 1.04f, Habit.Akimbo), "dao"), "tiger");
                case "g_moon": return Masked(Of(6, 0.86f, 1.05f, Habit.Folded), "moon");
                case "g_crow": return Masked(Of(7, 0.92f, 0.96f, Habit.Strap), "crow");
                case "g_bell": return Masked(Of(7, 0.92f, 1.0f, Habit.Plain), "plain");
                // the regulars of the stage on the plain
                case "a_boy": return Armed(Of(6, 0.82f, 0.82f, Habit.Plain), "weapon.trainingsword");
                case "a_second": return Armed(Of(7.5f, 0.98f, 1.03f, Habit.Scabbard), "sword");
                case "a_drum": return Of(7, 0.98f, 0.93f, Habit.Plain);
                case "a_butcher": return Armed(Of(10, 1.14f, 1.08f, Habit.Akimbo), "dao");
                case "a_monk": return Staff(Of(7.5f, 1, 0.98f, Habit.Pole));
                case "a_twins": return Armed(Of(6, 0.86f, 0.95f, Habit.Akimbo), "sword");
                case "a_poet": return Armed(Of(6.5f, 0.9f, 1.06f, Habit.Folded), "sword");
                case "a_soldier": return Staff(Of(9, 1.06f, 1.02f, Habit.Pole));
                case "a_mask": return Masked(Of(7, 0.94f, 1.02f, Habit.Folded), "plain");
                case "a_cook": return Of(8.5f, 1.08f, 0.97f, Habit.Akimbo);
                case "g_cutter": return Of(8, 1.06f, 0.94f, Habit.Folded);
                default: throw new DataException("Nobody has drawn " + look);
            }
        }

        /// <summary>A pupil holds a wooden sword in the yard, and nothing anywhere else.</summary>
        public static Look InTheYard(string trade) { Look k = Of(trade).Look; k.Weapon = "weapon.trainingsword"; return k; }

        public static Workplace Of(string trade)
        {
            switch (trade)
            {
                case "fisher": return new Workplace { Look = new Look { Body = "fisher", Hair = "fisher", Stance = 6.5f, Broad = 0.88f, Tall = 0.93f, Habit = Habit.Folded }, Prop = "net_rack", PropAt = new Vec2(0.95f, 0.06f), Facing = Facing.Right, HandsBusy = true };
                case "herbalist": return new Workplace { Look = new Look { Body = "herbalist", Hair = "herbalist", Pack = "pack_basket", Stance = 6.5f, Broad = 0.92f, Tall = 1.05f, Habit = Habit.Strap }, Facing = Facing.Front };
                case "porter": return new Workplace { Look = new Look { Body = "porter", Hair = "porter", Stance = 11, Broad = 1.2f, Tall = 0.94f, Habit = Habit.Akimbo }, Prop = "rice_sacks", PropAt = new Vec2(-0.1f, 0.42f), Facing = Facing.Front };
                case "healer": return new Workplace { Look = new Look { Body = "healer", Hair = "healer", Stance = 8, Broad = 0.95f, Tall = 0.97f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "sister": return new Workplace { Look = Sister, Facing = Facing.Front };
                case "abbot": return new Workplace { Look = new Look { Body = "abbot", Hair = "abbot", Stance = 6, Broad = 1, Tall = 1.08f, Habit = Habit.Folded }, Prop = "tea_table", PropAt = new Vec2(1.05f, -0.1f), Facing = Facing.Front };
                case "novice": return new Workplace { Look = new Look { Body = "novice", Hair = "novice", Stance = 6.5f, Broad = 0.86f, Tall = 0.92f, Habit = Habit.Plain }, Facing = Facing.Right, HandsBusy = true };
                case "wanderer": return new Workplace { Look = new Look { Body = "wanderer", Hair = "wanderer", Stance = 10, Broad = 1.02f, Tall = 1, Habit = Habit.Akimbo }, Facing = Facing.Right };
                case "collier": return new Workplace { Look = new Look { Body = "collier", Hair = "collier", Stance = 10, Broad = 1.12f, Tall = 0.96f, Habit = Habit.Akimbo }, Prop = "kiln", PropAt = new Vec2(-1.3f, 0.5f), Facing = Facing.Right };
                case "seeker": return new Workplace { Look = new Look { Body = "seeker", Hair = "seeker", Stance = 7, Broad = 0.98f, Tall = 1.06f, Habit = Habit.Folded }, Facing = Facing.Left };
                case "dikekeeper": return new Workplace { Look = new Look { Body = "dikekeeper", Hair = "dikekeeper", Stance = 7, Broad = 1.02f, Tall = 0.95f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "noodle": return new Workplace { Look = new Look { Body = "noodle", Hair = "noodle", Stance = 7.5f, Broad = 1.02f, Tall = 0.92f, Habit = Habit.Akimbo }, Facing = Facing.Front };
                case "thatcher": return new Workplace { Look = new Look { Body = "thatcher", Hair = "thatcher", Stance = 9, Broad = 1.06f, Tall = 1.05f, Habit = Habit.Strap }, Prop = "plain_bundles", PropAt = new Vec2(-1.1f, 0.3f), Facing = Facing.Left };
                case "drummer": return new Workplace { Look = new Look { Body = "drummer", Hair = "drummer", Stance = 6.5f, Broad = 0.92f, Tall = 0.99f, Habit = Habit.Folded }, Prop = "plain_drum", PropAt = new Vec2(-0.95f, 0.1f), Facing = Facing.Front };
                case "peddler": return new Workplace { Look = new Look { Body = "peddler", Hair = "peddler", Pack = "pack_basket", Stance = 7, Broad = 0.88f, Tall = 0.96f, Habit = Habit.Strap }, Facing = Facing.Front };
                case "carter": return new Workplace { Look = new Look { Body = "carter", Hair = "carter", Hat = true, Stance = 8, Broad = 1.04f, Tall = 0.97f, Habit = Habit.Akimbo }, Facing = Facing.Front };
                case "saltmaker": return new Workplace { Look = new Look { Body = "saltmaker", Hair = "saltmaker", Stance = 7.5f, Broad = 0.95f, Tall = 0.95f, Habit = Habit.Akimbo }, Facing = Facing.Front };
                case "lampman": return new Workplace { Look = new Look { Body = "lampman", Hair = "lampman", Stance = 6.5f, Broad = 0.94f, Tall = 1.04f, Habit = Habit.Folded }, Prop = "coast_oilcan", PropAt = new Vec2(0.8f, 0.15f), Facing = Facing.Left };
                case "diver": return new Workplace { Look = new Look { Body = "diver", Hair = "diver", Stance = 7, Broad = 0.86f, Tall = 0.95f, Habit = Habit.Akimbo }, Prop = "loot_basket", PropAt = new Vec2(-0.8f, 0.15f), Facing = Facing.Right };
                case "shrinekeeper": return new Workplace { Look = new Look { Body = "shrinekeeper", Hair = "shrinekeeper", Stance = 6.5f, Broad = 0.98f, Tall = 0.93f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "innkeeper": return new Workplace { Look = new Look { Body = "innkeeper", Hair = "innkeeper", Stance = 9, Broad = 1.14f, Tall = 0.98f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "captain": return new Workplace { Look = new Look { Body = "captain", Hair = "captain", Weapon = "dao", Stance = 9.5f, Broad = 1.1f, Tall = 1.08f, Habit = Habit.Akimbo }, Facing = Facing.Front };
                case "scribe": return new Workplace { Look = new Look { Body = "scribe", Hair = "scribe", Stance = 6.5f, Broad = 0.92f, Tall = 1.02f, Habit = Habit.Folded }, Facing = Facing.Right };
                case "lanternsmith": return new Workplace { Look = new Look { Body = "lanternsmith", Hair = "lanternsmith", Stance = 7, Broad = 0.9f, Tall = 0.95f, Habit = Habit.Plain }, Facing = Facing.Left, HandsBusy = true };
                case "fence": return new Workplace { Look = new Look { Body = "fence", Hair = "fence", Stance = 7, Broad = 0.88f, Tall = 1.0f, Habit = Habit.Akimbo }, Facing = Facing.Front };
                case "swordsman": return new Workplace { Look = new Look { Body = "swordsman", Hair = "swordsman", Weapon = "sword", Scabbard = true, Stance = 7.5f, Broad = 0.88f, Tall = 1.0f, Habit = Habit.Scabbard }, Facing = Facing.Left };
                case "talismanist": return new Workplace { Look = new Look { Body = "talismanist", Hair = "talismanist", Stance = 6.5f, Broad = 0.94f, Tall = 1.06f, Habit = Habit.Folded }, Facing = Facing.Left };
                case "tinker": return new Workplace { Look = new Look { Body = "tinker", Hair = "tinker", Stance = 8.5f, Broad = 1.08f, Tall = 0.93f, Habit = Habit.Plain }, Prop = "loot_basket", PropAt = new Vec2(0.85f, 0.1f), Facing = Facing.Left, HandsBusy = true };
                case "swordelder": return new Workplace { Look = new Look { Body = "swordelder", Hair = "swordelder", Weapon = "sword", Scabbard = true, Stance = 7, Broad = 0.96f, Tall = 1.04f, Habit = Habit.Scabbard }, Facing = Facing.Front };
                case "pillelder": return new Workplace { Look = new Look { Body = "pillelder", Hair = "pillelder", Stance = 9, Broad = 1.16f, Tall = 0.95f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "flagmaker": return new Workplace { Look = new Look { Body = "flagmaker", Hair = "flagmaker", Stance = 7, Broad = 0.9f, Tall = 0.95f, Habit = Habit.Plain }, Facing = Facing.Front, HandsBusy = true };
                case "teaseller": return new Workplace { Look = new Look { Body = "teaseller", Hair = "teaseller", Stance = 6.5f, Broad = 0.95f, Tall = 0.92f, Habit = Habit.Plain }, Facing = Facing.Front, HandsBusy = true };
                case "beastkeeper": return new Workplace { Look = new Look { Body = "beastkeeper", Hair = "beastkeeper", Stance = 7, Broad = 1.02f, Tall = 0.95f, Habit = Habit.Plain }, Facing = Facing.Front, HandsBusy = false };
                case "sitter": return new Workplace { Look = new Look { Body = "sitter", Hair = "sitter", Stance = 7, Broad = 0.98f, Tall = 0.96f, Habit = Habit.Plain }, Facing = Facing.Back, HandsBusy = true };
                case "borrower": return new Workplace { Look = new Look { Body = "borrower", Hair = "borrower", Stance = 6.5f, Broad = 0.87f, Tall = 0.97f, Habit = Habit.Plain }, Facing = Facing.Front, HandsBusy = true };
                case "anchorer": return new Workplace { Look = new Look { Body = "anchorer", Hair = "anchorer", Stance = 9, Broad = 1.12f, Tall = 0.96f, Habit = Habit.Akimbo }, Facing = Facing.Front };
                case "cranekeeper": return new Workplace { Look = new Look { Body = "cranekeeper", Hair = "cranekeeper", Stance = 6.5f, Broad = 0.86f, Tall = 1.02f, Habit = Habit.Folded }, Facing = Facing.Right };
                case "gatechild": return new Workplace { Look = new Look { Body = "gatechild", Hair = "gatechild", Stance = 5.5f, Broad = 0.8f, Tall = 0.8f, Habit = Habit.Plain }, Facing = Facing.Front };
                case "sweeper": return new Workplace { Look = new Look { Body = "sweeper", Hair = "sweeper", Pole = true, Stance = 6.5f, Broad = 0.94f, Tall = 1.0f, Habit = Habit.Pole }, Facing = Facing.Left };
                case DreamDef.Trade: return new Workplace { Look = new Look { Body = "pillowseller", Hair = "pillowseller", Stance = 6.5f, Broad = 0.96f, Tall = 0.93f, Habit = Habit.Folded }, Prop = "dream_pillows", PropAt = new Vec2(1.0f, 0.2f), Facing = Facing.Front };
                case TerrainDef.Trade: return new Workplace { Look = new Look { Body = "soilbearer", Hair = "soilbearer", Stance = 8, Broad = 1.06f, Tall = 0.9f, Habit = Habit.Akimbo }, Prop = "land_basket", PropAt = new Vec2(0.9f, 0.1f), Facing = Facing.Front };
                case HurtDef.Dresser: return new Workplace { Look = new Look { Body = "dresser", Hair = "dresser", Stance = 8, Broad = 1.08f, Tall = 1.04f, Habit = Habit.Folded }, Prop = "hurt_basin", PropAt = new Vec2(0.75f, 0.1f), Facing = Facing.Front };
                case FameDef.Teller: return new Workplace { Look = new Look { Body = "storyteller", Hair = "storyteller", Stance = 7.5f, Broad = 0.94f, Tall = 1.02f, Habit = Habit.Akimbo }, Prop = "fame_ducks", PropAt = new Vec2(0.1f, -0.95f), Facing = Facing.Front };
                case FameDef.Namesake: return new Workplace { Look = new Look { Body = "namesake", Hair = "namesake", Stance = 6.5f, Broad = 0.9f, Tall = 0.98f, Habit = Habit.Folded }, Prop = "fame_resin", PropAt = new Vec2(0.85f, 0.05f), Facing = Facing.Front };
                case AnglingDef.Trade: return new Workplace { Look = new Look { Body = "angler", Hair = "angler", Hat = true, Stance = 7.5f, Broad = 0.96f, Tall = 0.92f, Habit = Habit.Folded }, Prop = "angler_seat", PropAt = new Vec2(0.1f, -0.45f), Facing = Facing.Front, HandsBusy = true };
                case SteleDef.Trade: return new Workplace { Look = new Look { Body = "stonecutter", Hair = "stonecutter", Stance = 8.5f, Broad = 1.04f, Tall = 0.98f, Habit = Habit.Akimbo }, Prop = "stele_work", PropAt = new Vec2(-0.95f, 0.1f), Facing = Facing.Left, HandsBusy = true };
                case "youngsword": return new Workplace { Look = new Look { Body = "youngsword", Hair = "youngsword", Weapon = "sword", Scabbard = true, Stance = 7.5f, Broad = 0.88f, Tall = 0.96f, Habit = Habit.Scabbard }, Facing = Facing.Front };
                case "umbrellagirl": return new Workplace { Look = new Look { Body = "umbrellagirl", Hair = "umbrellagirl", Stance = 6, Broad = 0.84f, Tall = 0.96f, Habit = Habit.Folded }, Prop = "fellow_umbrella", PropAt = new Vec2(0.95f, 0.1f), Facing = Facing.Front };
                case "mapseller": return new Workplace { Look = new Look { Body = "mapseller", Hair = "mapseller", Pack = "pack_basket", Stance = 7.5f, Broad = 0.98f, Tall = 0.94f, Habit = Habit.Strap }, Prop = "fellow_map", PropAt = new Vec2(0.1f, -0.7f), Facing = Facing.Front };
                case "bellgirl": return new Workplace { Look = new Look { Body = "bellgirl", Hair = "bellgirl", Stance = 5.5f, Broad = 0.8f, Tall = 0.86f, Habit = Habit.Akimbo }, Facing = Facing.Front };
                case "stovebearer": return new Workplace { Look = new Look { Body = "stovebearer", Hair = "stovebearer", Pack = "pack_basket", Stance = 9.5f, Broad = 1.16f, Tall = 0.98f, Habit = Habit.Strap }, Prop = "fellow_stove", PropAt = new Vec2(-0.95f, 0.05f), Facing = Facing.Front };
                case "gourdmonk": return new Workplace { Look = new Look { Body = "gourdmonk", Hair = "gourdmonk", Stance = 9.5f, Broad = 1.18f, Tall = 1.02f, Habit = Habit.Folded }, Prop = "fellow_gourd", PropAt = new Vec2(0.75f, 0.0f), Facing = Facing.Front };
                case "fluteplayer": return new Workplace { Look = new Look { Body = "fluteplayer", Hair = "fluteplayer", Stance = 6, Broad = 0.85f, Tall = 1.0f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "saltwalker": return new Workplace { Look = new Look { Body = "saltwalker", Hair = "saltwalker", Pole = true, Stance = 8, Broad = 0.98f, Tall = 1.0f, Habit = Habit.Pole }, Prop = "fellow_salt", PropAt = new Vec2(-0.9f, 0.0f), Facing = Facing.Front };
                case "chessold": return new Workplace { Look = new Look { Body = "chessold", Hair = "chessold", Stance = 6.5f, Broad = 0.94f, Tall = 0.93f, Habit = Habit.Folded }, Prop = "fellow_board", PropAt = new Vec2(0.0f, -0.75f), Facing = Facing.Front };
                case "blindsword": return new Workplace { Look = new Look { Body = "blindsword", Hair = "blindsword", Weapon = "sword", Scabbard = true, Stance = 6.5f, Broad = 0.87f, Tall = 1.03f, Habit = Habit.Scabbard }, Facing = Facing.Front };
                case "starcounter": return new Workplace { Look = new Look { Body = "starcounter", Hair = "starcounter", Stance = 6.5f, Broad = 0.94f, Tall = 1.08f, Habit = Habit.Folded }, Prop = "fellow_chart", PropAt = new Vec2(0.95f, 0.1f), Facing = Facing.Front };
                case "cloudwalker": return new Workplace { Look = new Look { Body = "cloudwalker", Hair = "cloudwalker", Stance = 6, Broad = 0.88f, Tall = 1.08f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "riceplanter": return new Workplace { Look = new Look { Body = "riceplanter", Hair = "riceplanter", Stance = 9, Broad = 1.04f, Tall = 0.98f, Habit = Habit.Akimbo }, Facing = Facing.Front };
                case "letterrunner": return new Workplace { Look = new Look { Body = "letterrunner", Hair = "letterrunner", Pack = "pack_basket", Stance = 7, Broad = 0.85f, Tall = 0.98f, Habit = Habit.Strap }, Facing = Facing.Front };
                case "operasinger": return new Workplace { Look = new Look { Body = "operasinger", Hair = "operasinger", Stance = 6, Broad = 0.86f, Tall = 1.02f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "carver": return new Workplace { Look = new Look { Body = "carver", Hair = "carver", Stance = 8.5f, Broad = 1.08f, Tall = 0.92f, Habit = Habit.Akimbo }, Facing = Facing.Front };
                case "polewidow": return new Workplace { Look = new Look { Body = "polewidow", Hair = "polewidow", Pole = true, Stance = 8, Broad = 0.96f, Tall = 1.0f, Habit = Habit.Pole }, Facing = Facing.Front };
                case "failedscholar": return new Workplace { Look = new Look { Body = "failedscholar", Hair = "failedscholar", Stance = 6.5f, Broad = 0.88f, Tall = 1.05f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "rower": return new Workplace { Look = new Look { Body = "rower", Hair = "rower", Pole = true, Stance = 7f, Broad = 0.9f, Tall = 0.98f, Habit = Habit.Pole }, Facing = Facing.Front };
                case "lanternmother": return new Workplace { Look = new Look { Body = "lanternmother", Hair = "lanternmother", Stance = 6.5f, Broad = 0.94f, Tall = 0.9f, Habit = Habit.Plain }, Facing = Facing.Front, HandsBusy = true };
                case "dikeson": return new Workplace { Look = new Look { Body = "dikeson", Hair = "dikeson", Stance = 8.5f, Broad = 1.04f, Tall = 0.98f, Habit = Habit.Akimbo }, Facing = Facing.Left };
                case "netmaker": return new Workplace { Look = new Look { Body = "netmaker", Hair = "netmaker", Stance = 6f, Broad = 0.86f, Tall = 0.94f, Habit = Habit.Plain }, Facing = Facing.Right, HandsBusy = true };
                case "nameclerk": return new Workplace { Look = new Look { Body = "nameclerk", Hair = "nameclerk", Stance = 6.5f, Broad = 0.9f, Tall = 1.04f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "lategrown": return new Workplace { Look = new Look { Body = "lategrown", Hair = "lategrown", Stance = 6.5f, Broad = 0.88f, Tall = 0.95f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "latechild": { Workplace late = new Workplace { Look = LampKid(1), Facing = Facing.Front }; return late; }
                case "stepmender": return new Workplace { Look = new Look { Body = "stepmender", Hair = "stepmender", Pole = true, Stance = 7, Broad = 0.98f, Tall = 0.93f, Habit = Habit.Pole }, Facing = Facing.Left };
                case "mountaincook": return new Workplace { Look = new Look { Body = "mountaincook", Hair = "mountaincook", Stance = 7.5f, Broad = 1.02f, Tall = 0.88f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "pupil_ox": return new Workplace { Look = new Look { Body = "pupil_ox", Hair = "pupil_ox", Stance = 8, Broad = 0.94f, Tall = 0.9f, Habit = Habit.Akimbo }, Facing = Facing.Front };
                case "pupil_storm": return new Workplace { Look = new Look { Body = "pupil_storm", Hair = "pupil_storm", Stance = 5.5f, Broad = 0.84f, Tall = 0.93f, Habit = Habit.Folded }, Facing = Facing.Front };
                case "pupil_pot": return new Workplace { Look = new Look { Body = "pupil_pot", Hair = "pupil_pot", Stance = 11, Broad = 1.24f, Tall = 1.12f, Habit = Habit.Plain }, Facing = Facing.Front };
                case "pupil_exam": return new Workplace { Look = new Look { Body = "pupil_exam", Hair = "pupil_exam", Stance = 6.5f, Broad = 0.9f, Tall = 1.05f, Habit = Habit.Folded }, Facing = Facing.Right };
                case "pupil_quiet": return new Workplace { Look = new Look { Body = "pupil_quiet", Hair = "pupil_quiet", Stance = 6, Broad = 0.82f, Tall = 0.96f, Habit = Habit.Plain }, Facing = Facing.Front };
                default: throw new DataException("Nobody has drawn the trade " + trade);
            }
        }

        public static Look Person(World world, string id) =>
            Heir(id == World.FerrymanId ? Ferryman : id == World.DuelistId ? Duelist : Of(world.PersonOf(id).Def.Trade).Look, world.IsHeir(id) ? world.Holdings[id].Nth : 0);

        /// <summary>Whoever takes over a trade wears its clothes on a body of their own.</summary>
        static Look Heir(Look look, int nth)
        {
            if (nth == 0) return look;
            bool odd = nth % 2 == 1;
            look.Tall *= odd ? 1.06f : 0.95f;
            look.Broad *= odd ? 0.93f : 1.06f;
            look.Skin = odd ? new Tone(0.864f, 0.759f, 0.66f) : new Tone(0.96f, 0.929f, 0.893f);
            return look;
        }

        public static SkillSkin SkinOf(CosmeticCatalog catalog, AppearanceRecipe a) => catalog.Skins.Find(s => s.Id == a.ReturningWindSkinId) ?? catalog.Skins[0];
    }
}
