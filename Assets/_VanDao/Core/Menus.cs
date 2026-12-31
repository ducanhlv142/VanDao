using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace VanDao.Core
{
    public sealed class MenuEntry
    {
        public string Text, Hint = "";
        public Action Pick;
        /// <summary>Why it cannot be chosen, or null when it can.</summary>
        public string Why;
        public bool Open => Why == null;
    }

    /// <summary>Something that is asked before it is done.</summary>
    public sealed class Question
    {
        public string Text, Yes;
        public Action Act;
        /// <summary>Something would be lost, so the careful answer is the one that is lit.</summary>
        public bool Grave;
    }

    /// <summary>What one save says about itself without being opened.</summary>
    public sealed class SaveCard
    {
        /// <summary>1 and up for the player's own, 0 and below for the ones the game writes.</summary>
        public int Slot;
        public string Path;
        public bool Exists, Broken;
        public string Name, Seed;
        public Realm Realm;
        public Place Place;
        public int Day;
        public long PlayedMs;
        public DateTime Written;
        /// <summary>How they look without their gear.</summary>
        public AppearanceRecipe Look = new AppearanceRecipe();
        public bool IsAuto => Slot <= 0;
        /// <summary>One life is one person in one world.</summary>
        public string Life => Seed + "/" + Name;
    }

    // The title, the pause menu, the pages of saves, and what is asked before something is lost.
    public sealed partial class GameFlow
    {
        public const int SaveSlots = 6, AutoSlots = 2;
        const long AutoEveryMs = 5 * 60 * 1000, AutoRestMs = 60 * 1000;

        /// <summary>Set by the host for a person at the keyboard: menus, pages of talk, questions before a loss, and saves the game writes by itself. Tests of the rules go without.</summary>
        public bool Guided;

        readonly Stack<GameScreen> behind = new Stack<GameScreen>();
        /// <summary>Opens a board on top of another, so that closing it leads back.</summary>
        /// <summary>The title is open, or a board that was opened from it.</summary>
        public bool AtTitle => Screen == GameScreen.Title || Screen != GameScreen.Play && behind.Contains(GameScreen.Title);
        /// <summary>The open board lies over another one and closes back to it.</summary>
        public bool Returns => behind.Count > 0;
        void Over(GameScreen s) { behind.Push(Screen); Open(s); }
        void CloseOver()
        {
            GameScreen to = behind.Count > 0 ? behind.Pop() : GameScreen.Play;
            Open(to);
            if (HasMenu) Refresh();
        }

        // ---- menus ----

        public List<MenuEntry> Menu { get; private set; } = new List<MenuEntry>();
        public int MenuRow { get; private set; }
        public bool HasMenu => Screen == GameScreen.Title || Screen == GameScreen.Pause || Screen == GameScreen.Fallen;

        void OpenMenu(GameScreen s) { Open(s); MenuRow = 0; Refresh(); }

        void Refresh()
        {
            var m = new List<MenuEntry>();
            void Add(string key, Action pick, string hint = "", string why = null) => m.Add(new MenuEntry { Text = T("ui.menu." + key), Hint = hint, Pick = pick, Why = why });
            SaveCard last = Latest;
            string none = last == null ? T("ui.load.none") : null;
            switch (Screen)
            {
                case GameScreen.Title:
                    if (last != null) Add("continue", () => LoadCard(last), CardLine(last));
                    Add("new", NewGame);
                    Add("load", () => OpenSlots(false), "", none);
                    Add("settings", OpenSettings);
                    Add("help", OpenHelp);
                    Add("quit", () => Question(T("ui.ask.quit"), T("ui.menu.quit"), () => QuitRequested = true));
                    break;
                case GameScreen.Pause:
                    Add("resume", () => Open(GameScreen.Play));
                    Add("save", () => OpenSlots(true), "", WhyNotSave);
                    Add("load", () => OpenSlots(false), "", none);
                    Add("log", OpenLog, "", Said.Count == 0 ? T("ui.log.none") : null);
                    Add("settings", OpenSettings);
                    Add("help", OpenHelp);
                    Add("title", () => Leave(GoTitle));
                    Add("quit", () => Leave(() => QuitRequested = true));
                    break;
                case GameScreen.Fallen:
                    Add("rise", Restart, T("ui.menu.rise.hint"));
                    Add("last", () => LoadCard(last), last == null ? "" : CardLine(last), none);
                    Add("load", () => OpenSlots(false), "", none);
                    Add("title", GoTitle);
                    break;
            }
            Menu = m;
            if (MenuRow >= m.Count) MenuRow = 0;
        }

        void OpenHelp() => Over(GameScreen.Help);

        void PressMenu(GameAction a)
        {
            if (a == GameAction.Up || a == GameAction.Down) MenuRow = (MenuRow + (a == GameAction.Up ? Menu.Count - 1 : 1)) % Menu.Count;
            else if (a == GameAction.Interact || a == GameAction.SlotSwift) PickMenu(MenuRow);
            else if (a == GameAction.Back && Screen == GameScreen.Pause) Open(GameScreen.Play);
            else if (a == GameAction.Retry && Screen == GameScreen.Fallen) Restart();
        }

        public void PointMenu(int row) { if (HasMenu && Asking == null && row >= 0 && row < Menu.Count) MenuRow = row; }
        public void PickMenu(int row)
        {
            if (!HasMenu || Asking != null || row < 0 || row >= Menu.Count) return;
            MenuRow = row;
            if (Menu[row].Open) Menu[row].Pick(); else Say2(Menu[row].Why);
        }

        void Say2(string line, float seconds = 3) { Message = line; MessageLeft = seconds; }

        // ---- questions ----

        public Question Asking { get; private set; }
        public bool AnswerYes { get; private set; }

        void Question(string text, string yes, Action act, bool grave = false)
        {
            if (!Guided) { act(); return; }
            Asking = new Question { Text = text, Yes = yes, Act = act, Grave = grave };
            AnswerYes = !grave;
        }

        public void PointAnswer(bool yes) { if (Asking != null) AnswerYes = yes; }
        public void Answer(bool yes)
        {
            Question q = Asking;
            Asking = null;
            if (yes) q?.Act();
            else if (HasMenu) Refresh();
        }

        void PressQuestion(GameAction a)
        {
            if (a == GameAction.Back) Answer(false);
            else if (a == GameAction.Interact || a == GameAction.SlotSwift) Answer(AnswerYes);
            else if (a == GameAction.Prev || a == GameAction.Next || a == GameAction.Up || a == GameAction.Down) AnswerYes = !AnswerYes;
        }

        // ---- coming and going ----

        /// <summary>Where a player who just started the program stands.</summary>
        public void GoTitle()
        {
            behind.Clear();
            cards = null;
            saveWaiting = false;
            Message = "";
            OpenMenu(GameScreen.Title);
        }

        void NewGame()
        {
            slot = 0; // the first save finds it an empty place
            keptAtMs = -1;
            behind.Clear();
            Said.Clear();
            Session = NewSession(new AppearanceRecipe(), new SkillBar()); // somebody new, not the last one in other clothes
            NewLife();
            Open(GameScreen.Title); // so that turning back in the next step leads here
            OpenMaker();
        }

        /// <summary>Whether nothing would be lost by leaving this very moment.</summary>
        bool Kept => World.TimeMs == keptAtMs || !World.PlayerAlive;

        void Leave(Action go)
        {
            if (Kept) { Question(T("ui.ask.leave"), T("ui.ask.leave.yes"), go); return; }
            if (WhyNotSave != null || !Settings.AutoSave) { Question(T("ui.ask.leave.lost") + (WhyNotSave == null ? "" : "\n" + WhyNotSave), T("ui.ask.leave.yes"), go, true); return; }
            Question(T("ui.ask.leave.saved"), T("ui.ask.leave.yes"), () => { if (AutoSaveNow()) go(); });
        }

        /// <summary>For the window being closed from outside: writes what can be written and asks nothing.</summary>
        public void Closing() { SettleCatch(); if (Guided && Settings.AutoSave && Screen != GameScreen.Title && Screen != GameScreen.Maker && !Kept && WhyNotSave == null) AutoSaveNow(); }

        // ---- saves ----

        /// <summary>Which of the player's own saves this life is kept in. 0 before the first.</summary>
        int slot;
        long keptAtMs = -1, autoAtMs;
        Place autoPlace;
        List<SaveCard> cards;
        string firstPath;

        public IReadOnlyList<SaveCard> Cards => cards ?? (cards = ReadCards());
        public bool SavingNow { get; private set; }
        public int CardRow { get; private set; }

        string PathOf(int n) => n == 1 ? firstPath : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(firstPath)), n > 0 ? "slot" + n + ".json" : n == 0 ? "auto.json" : "auto" + (1 - n) + ".json");
        SaveStore StoreOf(int n) => new SaveStore(PathOf(n), Tuning, Skill, people, words);

        /// <summary>Why this is no moment to save, or null.</summary>
        string WhyNotSave => !World.PlayerAlive ? T("ui.save.dead") : World.OnRiver ? T("ui.save.river") : World.AtMarket ? T("ui.save.market") : World.AtArena ? T("ui.save.arena") : World.Dreaming ? T("ui.save.dream") : !World.IsSafePoint ? T("ui.save.busy") : null;

        List<SaveCard> ReadCards()
        {
            var list = new List<SaveCard>();
            for (int n = 0; n > -AutoSlots; n--) { SaveCard c = ReadCard(n); if (c.Exists) list.Add(c); }
            for (int n = 1; n <= SaveSlots; n++) list.Add(ReadCard(n));
            return list;
        }

        SaveCard ReadCard(int n)
        {
            var c = new SaveCard { Slot = n, Path = PathOf(n) };
            string path = File.Exists(c.Path) ? c.Path : c.Path + ".bak";
            if (!File.Exists(path)) return c;
            c.Exists = true;
            try
            {
                c.Written = File.GetLastWriteTime(path);
                object root = Json.Parse(File.ReadAllText(path));
                object At(params string[] way) { object o = root; foreach (string w in way) o = o is Dictionary<string, object> d && d.TryGetValue(w, out object next) ? next : null; return o; }
                c.PlayedMs = At("timeMs") is double ms ? (long)ms : 0;
                c.Day = At("paths", "day") is double day ? (int)day : 0;
                c.Seed = At("names", "worldSeed") as string ?? "";
                Enum.TryParse(At("cultivation", "realm") as string, out c.Realm);
                Enum.TryParse(At("search", "place") as string, out c.Place);
                if (At("names", "people") is List<object> folk)
                    foreach (object p in folk)
                        if (p is Dictionary<string, object> one && one.TryGetValue("id", out object id) && (id as string) == VanDao.Core.World.PlayerId && one.TryGetValue("names", out object names) && names is List<object> all)
                            foreach (object raw in all)
                                if (raw is Dictionary<string, object> name && name.TryGetValue("text", out object written)) c.Name = written as string; // the last one is the one they go by
                foreach (string slot in CosmeticCatalog.Slots) if (At("appearance", slot + "Id") is string part) c.Look[slot] = Catalog.ResolvePart(slot, part);
                if (!(At("schema") is double)) c.Broken = true;
            }
            catch (Exception e) when (e is DataException || e is IOException || e is UnauthorizedAccessException) { c.Broken = true; }
            return c;
        }

        /// <summary>The save that going on would open, or null.</summary>
        public SaveCard Latest
        {
            get
            {
                SaveCard best = null;
                foreach (SaveCard c in Cards) if (c.Exists && !c.Broken && (best == null || c.Written > best.Written)) best = c;
                return best;
            }
        }

        public string CardTitle(SaveCard c) => c.IsAuto ? T("ui.slot.auto") : Fill(T("ui.slot"), c.Slot);
        public string CardName(SaveCard c) => !c.Exists ? T("ui.slot.empty_place") : c.Broken ? T("ui.slot.broken") : c.Name ?? T("ui.slot.nameless");
        string CardLine(SaveCard c) => CardName(c) + "  ·  " + CardWhere(c);
        public string CardWhere(SaveCard c) => !c.Exists || c.Broken ? "" : RealmName(c.Realm) + "  ·  " + T("place." + c.Place) + "  ·  " + Fill(T("ui.slot.day"), c.Day + 1);
        public string CardTime(SaveCard c)
        {
            if (!c.Exists) return "";
            string when = c.Written.ToString("HH:mm  dd/MM/yyyy", CultureInfo.InvariantCulture);
            long minutes = c.PlayedMs / 60000;
            return c.Broken ? when : when + "\n" + (minutes >= 60 ? Fill(T("ui.slot.hours"), minutes / 60, minutes % 60) : Fill(T("ui.slot.minutes"), Math.Max(1, minutes)));
        }

        List<SaveCard> shownCards = new List<SaveCard>();
        public IReadOnlyList<SaveCard> ShownCards => shownCards;

        void OpenSlots(bool saving)
        {
            SavingNow = saving;
            cards = null;
            shownCards = new List<SaveCard>();
            foreach (SaveCard c in Cards) if (!saving || !c.IsAuto) shownCards.Add(c);
            SaveCard last = Latest;
            CardRow = Math.Max(0, saving ? shownCards.FindIndex(c => slot > 0 ? c.Slot == slot : !c.Exists) : shownCards.IndexOf(last));
            if (Screen != GameScreen.Slots) Over(GameScreen.Slots);
        }

        public void PointCard(int row) { if (Screen == GameScreen.Slots && Asking == null && row >= 0 && row < shownCards.Count) CardRow = row; }

        public void PickCard(int row)
        {
            if (Screen != GameScreen.Slots || Asking != null || row < 0 || row >= shownCards.Count) return;
            CardRow = row;
            SaveCard c = shownCards[row];
            if (!SavingNow)
            {
                if (!c.Exists) Say("ui.load.empty", 2);
                else if (c.Broken && !File.Exists(c.Path + ".bak")) Say("ui.slot.broken", 3);
                else if (behind.Contains(GameScreen.Title) || behind.Contains(GameScreen.Fallen) || Kept) LoadCard(c);
                else Question(T("ui.ask.load"), T("ui.ask.load.yes"), () => LoadCard(c), true);
                return;
            }
            void Write() { slot = c.Slot; behind.Clear(); Open(GameScreen.Play); RequestSave(); }
            if (!c.Exists || c.Slot == slot && c.Life == World.Seed + "/" + PlayerName) Write();
            else Question(Fill(T("ui.ask.over"), CardTitle(c), CardName(c)), T("ui.ask.over.yes"), Write, true);
        }

        /// <summary>Throws a save away, backup and all, after asking.</summary>
        public void EraseCard(int row)
        {
            if (Screen != GameScreen.Slots || Asking != null || row < 0 || row >= shownCards.Count || !shownCards[row].Exists) return;
            CardRow = row;
            SaveCard c = shownCards[row];
            Question(Fill(T("ui.ask.erase"), CardTitle(c), CardName(c)), T("ui.ask.erase.yes"), () =>
            {
                try { File.Delete(c.Path); File.Delete(c.Path + ".bak"); Say("ui.slot.erased", 2); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Say("ui.slot.stuck", 5, " " + e.Message); }
                if (c.Slot == slot) keptAtMs = -1;
                OpenSlots(SavingNow);
                CardRow = Math.Min(row, shownCards.Count - 1);
            }, true);
        }

        void PressSlots(GameAction a)
        {
            if (a == GameAction.Back) CloseOver();
            else if (a == GameAction.Up || a == GameAction.Down) CardRow = (CardRow + (a == GameAction.Up ? shownCards.Count - 1 : 1)) % shownCards.Count;
            else if (a == GameAction.Interact || a == GameAction.SlotSwift) PickCard(CardRow);
            else if (a == GameAction.Erase) EraseCard(CardRow);
        }

        void LoadCard(SaveCard c)
        {
            if (!LoadFrom(StoreOf(c.Slot))) return;
            behind.Clear();
            Said.Clear();
            string life = World.Seed + "/" + PlayerName;
            cards = null;
            slot = c.Slot;
            if (c.IsAuto) { slot = 0; foreach (SaveCard own in Cards) if (!own.IsAuto && own.Exists && own.Life == life) slot = own.Slot; }
            WasKept();
        }

        void WasKept() { keptAtMs = autoAtMs = World.TimeMs; autoPlace = World.Place; }

        /// <summary>Two are kept, so that a second life does not push out the first one's.</summary>
        bool AutoSaveNow()
        {
            try
            {
                Bar.Meet(World);
                SaveCard now = ReadCard(0);
                if (now.Exists && !now.Broken && now.Life != World.Seed + "/" + PlayerName) File.Copy(now.Path, PathOf(-1), true);
                StoreOf(0).Save(Session, false);
                cards = null;
                WasKept();
                return true;
            }
            catch (NewerSaveException) { Say("ui.save.newer", 6); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Say("ui.save.failed", 8, " " + e.Message); }
            return false;
        }

        /// <summary>After walking into another land, and every few minutes, whenever nothing is going on.</summary>
        void WatchAutoSave()
        {
            if (!Guided || !Settings.AutoSave || Autopilot != null) return;
            long since = World.TimeMs - autoAtMs;
            if (since < 0) { autoAtMs = World.TimeMs; return; }
            if (since < AutoRestMs || autoPlace == World.Place && since < AutoEveryMs || WhyNotSave != null || World.Hunted) return;
            if (AutoSaveNow()) Say("ui.save.auto", 2);
        }
    }
}
