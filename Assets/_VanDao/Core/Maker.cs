using System;

namespace VanDao.Core
{
    /// <summary>The screen where a new life gets a name and a body. Nothing chosen here changes a number in the world.</summary>
    public sealed partial class GameFlow
    {
        public const int MaxNameLetters = 20;
        /// <summary>The name is row 0, then one row for every slot of the catalog.</summary>
        public static readonly int MakerRows = CosmeticCatalog.Slots.Length + 1;

        bool asksWho;
        int offered;
        GameScreen makerFrom;

        /// <summary>Any number. The host sets it so that two players are not offered the same names in the same order.</summary>
        public int Luck;
        public AppearanceRecipe Draft { get; private set; } = new AppearanceRecipe();
        public int MakerRow { get; private set; }
        /// <summary>False for somebody from an old save who only never had a name.</summary>
        public bool MakesNewLife => makerFrom != GameScreen.Wardrobe;

        /// <summary>Null for a session that never asked.</summary>
        public string PlayerName => Session.Names != null && Session.Names.Has(VanDao.Core.World.PlayerId) ? OwnName ?? Session.Names.Of(VanDao.Core.World.PlayerId).BirthName : null;

        /// <summary>The way a player starts: the first key asks who they are, and only then the boat leaves.</summary>
        public void NewLife()
        {
            asksWho = true;
            BeginStory();
        }

        static void CallPlayer(NameBook book, string name) => book.Reserve(new NameRequest { PersonId = VanDao.Core.World.PlayerId, RegionId = "region.ben_tro", GroupId = "player" }, "", name);

        // Nobody knows the name until it is said to them.
        void LearnMe(NameBook book, string listener) => book.Learn(listener, VanDao.Core.World.PlayerId, NameKind.Birth, PlayerName, VanDao.Core.World.PlayerId, 0);
        void Introduce(string listener) { if (PlayerName != null) LearnMe(Session.Names, listener); }
        bool SheKnowsMe => Session.Names != null && Session.Names.Knows(VanDao.Core.World.FerrymanId, VanDao.Core.World.PlayerId);

        void OpenMaker()
        {
            makerFrom = Screen;
            Draft = Session.Appearance.Clone();
            TypedName = PlayerName ?? "";
            NamingProblem = null;
            MakerRow = 0;
            Open(GameScreen.Maker);
        }

        public string MakerValue(int row)
        {
            string slot = CosmeticCatalog.Slots[row - 1], id = Catalog.ResolvePart(slot, Draft[slot]);
            return T(Catalog.Parts.Find(p => p.Id == id).NameKey);
        }

        /// <summary>One step along a row. On the name row it offers another name.</summary>
        public void Turn(int row, int step)
        {
            if (Screen != GameScreen.Maker || row < 0 || row >= MakerRows) return;
            MakerRow = row;
            if (row == 0) { OfferName(); return; }
            string slot = CosmeticCatalog.Slots[row - 1];
            Draft[slot] = Catalog.NextPart(slot, Draft[slot], step);
        }

        void OfferName()
        {
            var book = new NameBook(worldSeed + "." + Luck, words);
            Gender g = Catalog.ResolvePart("sex", Draft.SexId) == "sex.female" ? Gender.Female : Gender.Male;
            TypedName = book.Generate(new NameRequest { PersonId = "offer." + offered++, RegionId = "region.ben_tro", GroupId = "player", Gender = g }).BirthName;
            NamingProblem = null;
        }

        void PressMaker(GameAction a)
        {
            switch (a)
            {
                case GameAction.Back: Open(makerFrom); break;
                case GameAction.Up: MakerRow = (MakerRow + MakerRows - 1) % MakerRows; break;
                case GameAction.Down: MakerRow = (MakerRow + 1) % MakerRows; break;
                case GameAction.Prev: Turn(MakerRow, -1); break;
                case GameAction.Next: Turn(MakerRow, 1); break;
                case GameAction.SwapOutfit: OfferName(); break;
                case GameAction.Interact:
                    NamingProblem = FactionCatalog.Problem(TypedName, new string[0]);
                    if (NamingProblem != null) { MakerRow = 0; break; }
                    string name = NameText.Clean(TypedName);
                    if (MakesNewLife)
                    {
                        if (!World.OnRiver) FreshWorld(); // somebody else, somewhere else
                        GameSession s = NewSession(Draft, Bar, name);
                        s.World.Embark();
                        Replace(s);
                        keptAtMs = -1;
                        if (Guided) Open(GameScreen.Help); // the few keys of the first minutes, then the boat
                        break;
                    }
                    CopyLook(Draft, Session.Appearance);
                    CallPlayer(Session.Names, name);
                    Open(makerFrom);
                    break;
            }
        }

        static void CopyLook(AppearanceRecipe from, AppearanceRecipe to) { foreach (string slot in CosmeticCatalog.Slots) to[slot] = from[slot]; }
    }
}
