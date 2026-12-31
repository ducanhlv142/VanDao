using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Something that was said, for reading again.</summary>
    public struct Saying
    {
        /// <summary>Null for the telling itself.</summary>
        public string WhoId;
        public string Who, Text;
        /// <summary>The player's own answer.</summary>
        public bool Mine;
    }

    // How a talk is told: a page at a time, letter by letter, and the answers after the last page.
    public sealed partial class GameFlow
    {
        public const int PageLetters = 230, PageLines = 4, LineLetters = 78, SaidMost = 300;

        string talkLine = "";
        public string TalkLine { get => talkLine; private set { talkLine = value; StartPages(value); } }

        List<string> pages = new List<string> { "" };
        int page;
        double typed;
        double breath;
        readonly HashSet<string> read = new HashSet<string>();
        public readonly List<Saying> Said = new List<Saying>();

        /// <summary>The part of what is being said that stands on the screen now.</summary>
        public string TalkPage => pages[page];
        /// <summary>How many letters of it have been told so far.</summary>
        public int TalkTyped => (int)Math.Min(typed, TalkPage.Length);
        public bool PageWhole => TalkTyped >= TalkPage.Length;
        public bool LastPage => page == pages.Count - 1;
        public int PagesLeft => pages.Count - 1 - page;
        /// <summary>Only when everything was told may the player answer.</summary>
        public bool CanAnswer => Screen == GameScreen.Talk && LastPage && PageWhole && AnswerRows > 0;

        /// <summary>The name above the words: a person's, or what the player would call them. For the telling itself, its title.</summary>
        public string SpeakerName => TalkingTo == null ? narration : Capital(LabelOf(TalkingTo));
        /// <summary>The trade beside the name, or null while the trade is all there is.</summary>
        public string SpeakerRole { get { if (TalkingTo == null) return null; string role = RoleOf(TalkingTo); return LabelOf(TalkingTo) == role ? null : role; } }

        /// <summary>The name to show over somebody's head: only one the player has learned.</summary>
        public string NameOver(string id)
        {
            if (!Settings.ShowNames || Session.Names == null) return null;
            if (id.StartsWith("hand.", StringComparison.Ordinal)) return ArenaName(id);
            string label = LabelOf(id), sense = SenseLine(id);
            if (label == RoleOf(id)) return sense;
            return sense == null ? label : label + " · " + sense;
        }

        void StartPages(string text)
        {
            if (Guided) pages = PagesOf(text); else pages = new List<string> { text };
            page = 0;
            StartPage();
            if (text.Length > 0) Note(TalkingTo, TalkingTo == null ? narration : SpeakerName, text);
        }

        void StartPage()
        {
            breath = 0;
            // What was read before is not spelled out again.
            typed = !Guided || Settings.Speeds[Settings.TextSpeed] == 0 || read.Contains(TalkPage) ? TalkPage.Length : 0;
        }

        void Note(string id, string who, string text, bool mine = false)
        {
            if (Said.Count > 0 && Said[Said.Count - 1].Text == text && Said[Said.Count - 1].WhoId == id) return;
            Said.Add(new Saying { WhoId = id, Who = who, Text = text, Mine = mine });
            if (Said.Count > SaidMost) Said.RemoveAt(0);
        }

        /// <summary>Cuts at blank lines, then between sentences, so that no page is longer than an eye takes in at once.</summary>
        public static List<string> PagesOf(string text)
        {
            var list = new List<string>();
            foreach (string part in text.Replace("\r", "").Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                string now = "";
                foreach (string line in part.Split('\n'))
                {
                    bool first = true;
                    foreach (string piece in Sentences(line))
                    {
                        string next = now == "" ? piece : now + (first ? "\n" : " ") + piece;
                        if (now != "" && !Fits(next)) { list.Add(now); next = piece; }
                        now = next;
                        first = false;
                    }
                }
                if (now.Trim() != "") list.Add(now);
            }
            if (list.Count == 0) list.Add("");
            return list;
        }

        static bool Fits(string s)
        {
            if (s.Length > PageLetters) return false;
            int lines = 0;
            foreach (string l in s.Split('\n')) lines += Math.Max(1, (l.Length + LineLetters - 1) / LineLetters);
            return lines <= PageLines;
        }

        static IEnumerable<string> Sentences(string line)
        {
            int from = 0;
            for (int i = 0; i < line.Length; i++)
            {
                bool end = ".!?…".IndexOf(line[i]) >= 0 || i - from > PageLetters * 3 / 4 && ",;:".IndexOf(line[i]) >= 0;
                if (!end) continue;
                int to = i + 1;
                while (to < line.Length && ".!?…\"”’)".IndexOf(line[to]) >= 0) to++;
                if (to < line.Length && line[to] != ' ') { i = to - 1; continue; }
                yield return line.Substring(from, to - from).Trim();
                from = i = to;
            }
            string rest = from < line.Length ? line.Substring(from).Trim() : "";
            if (rest != "") yield return rest;
        }

        void TypeOn(double seconds)
        {
            if (Screen != GameScreen.Talk || Asking != null || PageWhole) return;
            int speed = Settings.Speeds[Settings.TextSpeed];
            if (speed == 0) { typed = TalkPage.Length; }
            while (seconds > 0 && !PageWhole)
            {
                if (breath > 0) { double rest = Math.Min(breath, seconds); breath -= rest; seconds -= rest; continue; }
                double step = Math.Min(seconds, 1.0 / speed);
                int before = (int)typed;
                typed += step * speed + 1e-9;
                seconds -= step;
                if ((int)typed == before || PageWhole) continue;
                char c = TalkPage[(int)typed - 1];
                if (TalkPage[(int)typed] == ' ' || TalkPage[(int)typed] == '\n') breath = (".!?…:".IndexOf(c) >= 0 ? 10.0 : c == ',' || c == ';' ? 4.0 : 0) / speed; // a voice stops for breath
            }
            if (PageWhole) read.Add(TalkPage);
        }

        // ---- answers ----

        static readonly string[] WaysOut = { "ui.wild.leave", "ui.vein.leave", "ui.fly.stay", "ui.beast.name_later", "ui.great.do_later", "ui.past.do_wait", "ui.seclude.leave", "ui.out.stand", "ui.chron.close", "ui.road.ledger.back", "ui.land.leave", "ui.stele.leave", "ui.home.leave", "ui.fish.leave", "ui.poster.leave", "ui.fame.close", "ui.tent.leave" };
        /// <summary>Some boards end with a way out of their own.</summary>
        bool HasOwnWayOut => TalkOptions.Count > 0 && Array.Exists(WaysOut, k => T(k) == TalkOptions[TalkOptions.Count - 1].Text);
        /// <summary>The answers, and going away as the last of them. None when there is nothing to answer.</summary>
        public int AnswerRows => TalkOptions.Count == 0 ? 0 : TalkOptions.Count + (HasOwnWayOut ? 0 : 1);
        public string AnswerText(int row) => row < TalkOptions.Count ? TalkOptions[row].Text : T(TalkingTo == null ? "ui.talk.step_back" : "ui.talk.leave");
        int answerRow;
        IReadOnlyList<TalkOption> answersOf;
        /// <summary>The lit answer. Going away unless a board says that something else is meant.</summary>
        public int AnswerRow
        {
            get
            {
                if (answersOf != TalkOptions) { answersOf = TalkOptions; int meant = -1; for (int i = 0; i < TalkOptions.Count; i++) if (TalkOptions[i].Meant && meant < 0) meant = i; answerRow = meant >= 0 ? meant : AnswerRows - 1; }
                return answerRow;
            }
        }

        public void PointAnswerRow(int row) { if (CanAnswer && Asking == null && row >= 0 && row < AnswerRows && AnswerRow != row) answerRow = row; }

        public void PickAnswer(int row)
        {
            if (!CanAnswer || Asking != null || row < 0 || row >= AnswerRows) return;
            if (row >= TalkOptions.Count) { Open(GameScreen.Play); return; }
            TalkOption o = TalkOptions[row];
            if (TalkingTo != null) Note(VanDao.Core.World.PlayerId, PlayerName ?? T("ui.log.me"), o.Text, true);
            o.Pick();
        }

        /// <summary>One press: the page is told to its end, then the next one, then the talk is over.</summary>
        public void TalkOn()
        {
            if (Screen != GameScreen.Talk || Asking != null) return;
            if (!PageWhole) { typed = TalkPage.Length; read.Add(TalkPage); }
            else if (!LastPage) { page++; StartPage(); }
            else if (AnswerRows == 0) Open(GameScreen.Play);
        }

        void PressTalk(GameAction a)
        {
            if (!Guided)
            {
                if (a == GameAction.Interact || a == GameAction.Back) Open(GameScreen.Play);
                else if (a >= GameAction.Choice1 && a <= GameAction.Choice6 && a - GameAction.Choice1 < TalkOptions.Count) TalkOptions[a - GameAction.Choice1].Pick();
                return;
            }
            if (a == GameAction.Back) Open(GameScreen.Play);
            else if (a == GameAction.Log) OpenLog();
            else if (a >= GameAction.Choice1 && a <= GameAction.Choice10)
            {
                if (CanAnswer) PickAnswer(a - GameAction.Choice1);
                else { page = pages.Count - 1; typed = TalkPage.Length; } // somebody in a hurry still sees what they are asked
            }
            else if (CanAnswer && (a == GameAction.Up || a == GameAction.Down)) { int now = AnswerRow; answerRow = (now + (a == GameAction.Up ? AnswerRows - 1 : 1)) % AnswerRows; }
            else if (a == GameAction.Interact || a == GameAction.SlotSwift || a == GameAction.SlotLeft)
            {
                if (!CanAnswer) TalkOn();
                else if (a == GameAction.Interact) PickAnswer(AnswerRow);
            }
        }

        // ---- reading again ----

        /// <summary>How many sayings the page is turned back from the newest.</summary>
        public int LogBack { get; private set; }
        void OpenLog() { if (Said.Count == 0) { Say("ui.log.none", 2); return; } LogBack = 0; Over(GameScreen.Log); }
        public void TurnLog(int by) { if (Screen == GameScreen.Log) LogBack = Math.Max(0, Math.Min(Said.Count - 1, LogBack + by)); }

        void PressLog(GameAction a)
        {
            if (a == GameAction.Back || a == GameAction.Log || a == GameAction.Interact) CloseOver();
            else if (a == GameAction.Up) TurnLog(1);
            else if (a == GameAction.Down) TurnLog(-1);
            else if (a == GameAction.Prev) TurnLog(5);
            else if (a == GameAction.Next) TurnLog(-5);
        }

        /// <summary>What is called out in passing goes by fast, so it can be read again too.</summary>
        void NoteBark(GameEvent e)
        {
            if (!Guided || !(BarkFor(e) is string line)) return;
            bool hers = e.Kind == EventKind.FerrymanSpoke, his = e.Kind.ToString().StartsWith("Duelist", StringComparison.Ordinal) || e.Kind == EventKind.LampLit;
            string id = hers ? VanDao.Core.World.FerrymanId : his ? VanDao.Core.World.DuelistId : null;
            if (id != null) Note(id, Capital(LabelOf(id)), line);
        }

        // ---- keys ----

        /// <summary>What a key means on the screen that is open, or null. Answers and lists always hear the numbers and the arrows, whatever else those keys do in play.</summary>
        public GameAction? ActionOf(string key)
        {
            if (key == "Escape") return GameAction.Back;
            if (key == "Enter" || key == "NumpadEnter") return GameAction.Interact;
            bool play = Screen == GameScreen.Play;
            if (!play)
            {
                switch (key)
                {
                    case "UpArrow": return GameAction.Up;
                    case "DownArrow": return GameAction.Down;
                    case "LeftArrow": return GameAction.Prev;
                    case "RightArrow": return GameAction.Next;
                    case "Delete": return GameAction.Erase;
                }
                if (Screen != GameScreen.Skills && key.StartsWith("Digit", StringComparison.Ordinal)) return GameAction.Choice1 + (key[5] - '0' + 9) % 10;
            }
            if (!Settings.Keys.Find(key, out Control c, out _)) return null;
            if (c >= Control.Slot1 && c <= Control.Slot10) return play || Screen == GameScreen.Skills ? GameAction.Choice1 + (c - Control.Slot1) : (GameAction?)null;
            switch (c)
            {
                case Control.MoveUp: return play ? (GameAction?)null : GameAction.Up;
                case Control.MoveDown: return play ? (GameAction?)null : GameAction.Down;
                case Control.MoveLeft: return play ? (GameAction?)null : GameAction.Prev;
                case Control.MoveRight: return play ? (GameAction?)null : GameAction.Next;
                case Control.Dash: return GameAction.SlotSwift;
                case Control.SlotLeft: return GameAction.SlotLeft;
                case Control.SlotRight: return GameAction.SlotRight;
                case Control.Interact: return GameAction.Interact;
                case Control.Circuit: return GameAction.Circuit;
                case Control.Core: return GameAction.Core;
                case Control.Gaze: return GameAction.Gaze;
                case Control.Ride: return GameAction.Ride;
                case Control.Soul: return GameAction.Soul;
                case Control.Beast: return GameAction.Beast;
                case Control.Steed: return GameAction.Steed;
                case Control.Inventory: return GameAction.Inventory;
                case Control.SwapOutfit: return GameAction.SwapOutfit;
                case Control.Skills: return GameAction.Skills;
                case Control.Map: return GameAction.Map;
                case Control.Log: return GameAction.Log;
                case Control.Ledger: return GameAction.Ledger;
                case Control.Book: return GameAction.Book;
                case Control.Land: return GameAction.Land;
                case Control.Realm: return GameAction.Realm;
                case Control.Help: return GameAction.Help;
                case Control.Save: return GameAction.Save;
                case Control.Load: return GameAction.Load;
                case Control.Retry: return GameAction.Retry;
                case Control.Mute: return GameAction.Mute;
                default: return null; // drawing qi is held, not pressed
            }
        }

        public void PressKey(string key)
        {
            if (Listening) { Hear(key); return; }
            if (ActionOf(key) is GameAction a) { if (a == GameAction.Mute) ToggleSound(); else Press(a); }
            else if (Screen == GameScreen.Help) Press(GameAction.Back); // any key goes on from there
        }

        /// <summary>Every frame: which keys are down. In a menu they move nobody.</summary>
        public void Hold(Func<string, bool> down)
        {
            bool Is(Control c) { for (int p = 0; p < Bindings.Places; p++) if (Settings.Keys[c, p] is string k && down(k)) return true; return false; }
            float Axis(Control plus, Control minus) => (Is(plus) ? 1 : 0) - (Is(minus) ? 1 : 0);
            Move = new Vec2(Axis(Control.MoveRight, Control.MoveLeft), Axis(Control.MoveUp, Control.MoveDown));
            Draw = Is(Control.Draw);
            HeldSlots = 0;
            for (int i = 0; i < SkillBar.Count; i++) if (Is(ControlOf(i))) HeldSlots |= 1 << i;
        }
    }
}
