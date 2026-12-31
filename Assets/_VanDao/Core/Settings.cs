using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Everything a key can be given to. The names are also the marks in the text: [[Interact]] becomes whatever key does that now.</summary>
    public enum Control
    {
        MoveUp, MoveDown, MoveLeft, MoveRight, Dash, Interact,
        SlotLeft, SlotRight, Slot1, Slot2, Slot3, Slot4, Slot5, Slot6, Slot7, Slot8, Slot9, Slot10,
        Draw, Circuit, Core, Gaze, Ride, Soul, Beast, Steed,
        Inventory, SwapOutfit, Skills, Map, Log, Help, Save, Load, Retry, Mute, Ledger, Realm, Land, Book
    }

    /// <summary>Which key does what. Keys are plain names, the ones the input system uses, plus the mouse buttons.</summary>
    public sealed class Bindings
    {
        /// <summary>A second key for the same thing is allowed.</summary>
        public const int Places = 2;
        public static readonly int Count = Enum.GetValues(typeof(Control)).Length;
        static readonly string[,] Usual = new string[Count, Places];
        static readonly HashSet<string> Fixed = new HashSet<string> { "Escape", "Enter", "NumpadEnter", "Backspace", "Delete", "F2", "F3", "F4", "F11", "LeftMeta", "RightMeta", "ContextMenu", "PrintScreen", "LeftAlt", "RightAlt", "IMESelected" };

        static Bindings()
        {
            void Set(Control c, string first, string second = null) { Usual[(int)c, 0] = first; Usual[(int)c, 1] = second; }
            Set(Control.MoveUp, "W", "UpArrow"); Set(Control.MoveDown, "S", "DownArrow"); Set(Control.MoveLeft, "A", "LeftArrow"); Set(Control.MoveRight, "D", "RightArrow");
            Set(Control.Dash, "Space"); Set(Control.Interact, "E"); Set(Control.SlotLeft, "MouseLeft"); Set(Control.SlotRight, "MouseRight");
            for (int i = 0; i < 10; i++) Set(Control.Slot1 + i, "Digit" + (i + 1) % 10);
            Set(Control.Draw, "F"); Set(Control.Circuit, "X"); Set(Control.Core, "C"); Set(Control.Gaze, "V"); Set(Control.Ride, "G"); Set(Control.Soul, "H"); Set(Control.Beast, "B"); Set(Control.Steed, "Z");
            Set(Control.Inventory, "I"); Set(Control.SwapOutfit, "Tab"); Set(Control.Skills, "K"); Set(Control.Map, "M"); Set(Control.Log, "L"); Set(Control.Help, "F1");
            Set(Control.Save, "F5"); Set(Control.Load, "F9"); Set(Control.Retry, "R"); Set(Control.Mute, "N"); Set(Control.Ledger, "J"); Set(Control.Realm, "U"); Set(Control.Land, "T"); Set(Control.Book, "O");
        }

        readonly string[,] keys = (string[,])Usual.Clone();

        public string this[Control c, int place] => keys[(int)c, place];
        public static bool IsFixed(string key) => Fixed.Contains(key);
        /// <summary>Without these nobody could play, or find the way back here.</summary>
        public static bool IsNeeded(Control c) => c <= Control.SlotLeft;

        /// <summary>The first key that is set, or null.</summary>
        public string First(Control c) => keys[(int)c, 0] ?? keys[(int)c, 1];

        public bool Find(string key, out Control control, out int place)
        {
            for (int c = 0; c < Count; c++)
                for (int p = 0; p < Places; p++)
                    if (keys[c, p] == key) { control = (Control)c; place = p; return true; }
            control = 0; place = -1;
            return false;
        }

        /// <summary>Gives a key to something. Whoever had it takes the old key in exchange, so nothing is left without one by accident.</summary>
        public Control? Put(Control c, int place, string key)
        {
            Control? other = null;
            if (Find(key, out Control had, out int at))
            {
                if (had == c && at == place) return null;
                keys[(int)had, at] = keys[(int)c, place];
                if (had != c) other = had;
            }
            keys[(int)c, place] = key;
            return other;
        }

        public bool Clear(Control c, int place)
        {
            if (IsNeeded(c) && keys[(int)c, 1 - place] == null) return false;
            keys[(int)c, place] = null;
            return true;
        }

        public void Reset() => Array.Copy(Usual, keys, Usual.Length);
        public bool IsUsual(Control c, int place) => keys[(int)c, place] == Usual[(int)c, place];

        /// <summary>Only what the player changed is written down, so a better usual key can still come later.</summary>
        internal Dictionary<string, object> Write()
        {
            var o = new Dictionary<string, object>();
            for (int c = 0; c < Count; c++)
                if (!IsUsual((Control)c, 0) || !IsUsual((Control)c, 1)) o[((Control)c).ToString()] = new List<object> { keys[c, 0], keys[c, 1] };
            return o;
        }

        internal void Read(Dictionary<string, object> o)
        {
            Reset();
            foreach (var kv in o)
            {
                if (!Enum.TryParse(kv.Key, out Control c) || !Enum.IsDefined(typeof(Control), c) || !(kv.Value is List<object> two) || two.Count != Places) continue;
                for (int p = 0; p < Places; p++) keys[(int)c, p] = two[p] is string k && k.Length > 0 && !IsFixed(k) ? k : null;
            }
            // A file somebody edited may name a key twice, or leave a needed thing without one. The later one gives way.
            var seen = new HashSet<string>();
            for (int c = 0; c < Count; c++) for (int p = 0; p < Places; p++) if (keys[c, p] != null && !seen.Add(keys[c, p])) keys[c, p] = null;
            for (int c = 0; c < Count; c++) if (IsNeeded((Control)c) && First((Control)c) == null) { Reset(); return; }
        }
    }

    /// <summary>What the player at this machine likes. Belongs to no character, so it lies beside the saves and not in them.</summary>
    public sealed class Settings
    {
        public const int Full = 10;
        public readonly Bindings Keys = new Bindings();
        public int Master = 10, Effects = 10, Ambient = 10;
        /// <summary>Null until somebody chose: the window stays as it was found.</summary>
        public bool? FullScreen;
        public bool VSync = true, Heavy = true, ShowKeys = true, ShowNames = true, AutoSave = true, Hurts = true;
        public int Shake = 10, FpsCap, TextSpeed = 1, TextSize = 1, Panel = 6;
        public static readonly int[] Caps = { 0, 60, 90, 120, 144, 240 };
        /// <summary>Letters a second for each speed. 0: the whole page at once.</summary>
        public static readonly int[] Speeds = { 28, 48, 90, 0 };

        public string Write() => Json.Write(new Dictionary<string, object>
        {
            ["showKeys"] = ShowKeys, ["showNames"] = ShowNames, ["autoSave"] = AutoSave, ["hurts"] = Hurts, ["master"] = Master, ["effects"] = Effects, ["ambient"] = Ambient,
            ["fullScreen"] = FullScreen.HasValue ? (object)FullScreen.Value : null, ["vSync"] = VSync, ["heavy"] = Heavy, ["shake"] = Shake, ["fpsCap"] = FpsCap,
            ["textSpeed"] = TextSpeed, ["textSize"] = TextSize, ["panel"] = Panel, ["keys"] = Keys.Write()
        });

        /// <summary>Takes what it understands and leaves the rest as it is: settings are never worth stopping the game for.</summary>
        public void Read(string json)
        {
            if (!(Json.Parse(json) is Dictionary<string, object> o)) return;
            void Flag(string key, Action<bool> set) { if (o.TryGetValue(key, out object v) && v is bool b) set(b); }
            void Number(string key, int max, Action<int> set) { if (o.TryGetValue(key, out object v) && v is double d && d >= 0 && d <= max) set((int)d); }
            Flag("showKeys", b => ShowKeys = b); Flag("showNames", b => ShowNames = b); Flag("autoSave", b => AutoSave = b); Flag("hurts", b => Hurts = b); Flag("fullScreen", b => FullScreen = b); Flag("vSync", b => VSync = b); Flag("heavy", b => Heavy = b);
            Number("master", Full, n => Master = n); Number("effects", Full, n => Effects = n); Number("ambient", Full, n => Ambient = n); Number("shake", Full, n => Shake = n); Number("panel", Full, n => Panel = n);
            Number("fpsCap", Caps.Length - 1, n => FpsCap = n); Number("textSpeed", Speeds.Length - 1, n => TextSpeed = n); Number("textSize", 2, n => TextSize = n);
            if (o.TryGetValue("keys", out object k) && k is Dictionary<string, object> keys) Keys.Read(keys);
        }

        public void ResetSound() { Master = Effects = Ambient = Full; }
        public void ResetPicture() { VSync = Heavy = true; Shake = Full; FpsCap = 0; }
        public void ResetPlay() { ShowKeys = ShowNames = AutoSave = Hurts = true; TextSpeed = TextSize = 1; Panel = 6; }
    }

    public enum SettingsTab { Keys, Sound, Picture, Play }

    /// <summary>One line of the settings board.</summary>
    public sealed class SettingRow
    {
        public string Name, Note, Value;
        /// <summary>A headline between the rows. Cannot be chosen.</summary>
        public bool Header;
        /// <summary>For a slider: how full, 0 to 1. Below 0 for anything else.</summary>
        public float Fill = -1;
        public Control? Control;
        /// <summary>Changes the value by one step to the left or right.</summary>
        public Action<int> Step;
        public Action Pick;
    }

    // The settings, the board where they are changed, and the names of keys in every text.
    public sealed partial class GameFlow
    {
        public readonly Settings Settings = new Settings();
        /// <summary>After every change, so the host can turn the sound down or go full screen at once.</summary>
        public event Action SettingsChanged;
        public bool ShowKeys => Settings.ShowKeys;
        public string PauseKeys => Fill(T("ui.pause.keys"), T(ShowKeys ? "ui.on" : "ui.off"));
        string settingsPath;

        void ReadSettings(string savePath)
        {
            settingsPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(savePath)), "settings.json");
            try { if (System.IO.File.Exists(settingsPath)) Settings.Read(System.IO.File.ReadAllText(settingsPath)); }
            catch (Exception e) when (e is DataException || e is System.IO.IOException || e is UnauthorizedAccessException) { } // a broken settings file is not worth stopping for
            NameKeys();
        }

        void Changed()
        {
            NameKeys();
            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(settingsPath));
                System.IO.File.WriteAllText(settingsPath, Settings.Write());
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { Say("ui.settings.failed", 5, " " + e.Message); }
            SettingsChanged?.Invoke();
        }

        void ToggleKeys() { Settings.ShowKeys = !Settings.ShowKeys; Changed(); }
        public void ToggleHeavy() { Settings.Heavy = !Settings.Heavy; Changed(); }
        public void ToggleSound() { Settings.Master = Settings.Master > 0 ? 0 : Settings.Full; Say(Settings.Master > 0 ? "ui.sound.on" : "ui.sound.off", 2); Changed(); }
        /// <summary>The host tells what the window is after it was changed by a key.</summary>
        public void WindowIs(bool full) { if (Settings.FullScreen == full) return; Settings.FullScreen = full; Changed(); }

        // ---- the names of keys ----

        /// <summary>What is printed on a key. The long form is for sentences, the short one for the corner of a slot.</summary>
        public string KeyName(string key, bool brief = false)
        {
            if (key == null) return brief ? "" : T("key.none");
            if (brief && text.TryGetValue("key.short." + key, out string s)) return s;
            if (text.TryGetValue("key." + key, out string named)) return named;
            return key.StartsWith("Digit", StringComparison.Ordinal) ? key.Substring(5) : key.StartsWith("Numpad", StringComparison.Ordinal) ? "Num " + key.Substring(6) : key;
        }

        public string KeyOf(Control c, bool brief = false) => KeyName(Settings.Keys.First(c), brief);
        public static Control ControlOf(int slot) => slot == SkillBar.Left ? Control.SlotLeft : slot == SkillBar.Right ? Control.SlotRight : slot == SkillBar.Swift ? Control.Dash : Control.Slot1 + slot;

        readonly Dictionary<string, string> marked = new Dictionary<string, string>();

        /// <summary>Every line that names a key is written anew with the key it is now.</summary>
        void NameKeys()
        {
            var said = new Dictionary<string, string>();
            foreach (Control c in Enum.GetValues(typeof(Control))) said[c.ToString()] = KeyOf(c);
            string way = "", apart = "";
            foreach (Control c in new[] { Control.MoveUp, Control.MoveLeft, Control.MoveDown, Control.MoveRight }) { string k = said[c.ToString()]; if (k.Length > 1) apart = " "; way += (way == "" ? "" : "\t") + k; }
            said["Move"] = way.Replace("\t", apart);
            foreach (var kv in marked)
            {
                var line = new System.Text.StringBuilder();
                string raw = kv.Value;
                for (int i = 0; i < raw.Length;)
                {
                    int open = raw.IndexOf("[[", i, StringComparison.Ordinal);
                    if (open < 0) { line.Append(raw, i, raw.Length - i); break; }
                    int end = raw.IndexOf("]]", open, StringComparison.Ordinal);
                    string mark = end < 0 ? null : raw.Substring(open + 2, end - open - 2);
                    if (mark == null || !said.TryGetValue(mark, out string key)) throw new DataException("text." + kv.Key + ": no such key mark");
                    line.Append(raw, i, open - i).Append(key);
                    i = end + 2;
                }
                text[kv.Key] = line.ToString();
            }
        }

        // ---- the board ----

        public SettingsTab SettingsPage { get; private set; }
        public int SettingsRow { get; private set; }
        /// <summary>Which of the two keys of a row is meant.</summary>
        public int KeyPlace { get; private set; }
        /// <summary>The next key that is pressed goes to the chosen row.</summary>
        public bool Listening { get; private set; }
        /// <summary>What just happened to the keys, below the list.</summary>
        public string SettingsNote { get; private set; } = "";
        List<SettingRow> settingRows;

        public List<SettingRow> SettingRows => settingRows ?? (settingRows = RowsOf(SettingsPage));

        void OpenSettings()
        {
            Over(GameScreen.Settings);
            TurnTo(SettingsPage);
        }

        public void TurnTo(SettingsTab tab)
        {
            SettingsPage = tab;
            settingRows = null;
            SettingsNote = "";
            Listening = false;
            KeyPlace = 0;
            SettingsRow = SettingRows.FindIndex(r => !r.Header);
        }

        static readonly (string, Control[])[] KeyGroups =
        {
            ("move", new[] { Control.MoveUp, Control.MoveDown, Control.MoveLeft, Control.MoveRight, Control.Dash, Control.Interact }),
            ("slots", new[] { Control.SlotLeft, Control.SlotRight, Control.Slot1, Control.Slot2, Control.Slot3, Control.Slot4, Control.Slot5, Control.Slot6, Control.Slot7, Control.Slot8, Control.Slot9, Control.Slot10 }),
            ("arts", new[] { Control.Draw, Control.Circuit, Control.Core, Control.Land, Control.Gaze, Control.Ride, Control.Soul, Control.Beast, Control.Steed }),
            ("boards", new[] { Control.Inventory, Control.SwapOutfit, Control.Skills, Control.Map, Control.Book, Control.Realm, Control.Ledger, Control.Log, Control.Help }),
            ("game", new[] { Control.Save, Control.Load, Control.Retry, Control.Mute })
        };

        public string ControlName(Control c) => c >= Control.Slot1 && c <= Control.Slot10 ? Fill(T("control.Slot"), c - Control.Slot1 + 1) : T("control." + c);

        List<SettingRow> RowsOf(SettingsTab tab)
        {
            var list = new List<SettingRow>();
            Settings s = Settings;
            void Head(string key) => list.Add(new SettingRow { Name = T(key), Header = true });
            void Row(string key, string value, Action<int> step, float fill = -1) => list.Add(new SettingRow { Name = T("ui.set." + key), Note = T("ui.set." + key + ".note"), Value = value, Fill = fill, Step = step });
            void Flag(string key, bool on, Action flip) => Row(key, T(on ? "ui.set.on" : "ui.set.off"), by => { flip(); Changed(); });
            void Slider(string key, int now, Action<int> set) => Row(key, now * 100 / Settings.Full + "%", by => { set(Math.Max(0, Math.Min(Settings.Full, now + by))); Changed(); }, now / (float)Settings.Full);
            void Pick(string key, int now, int count, Func<int, string> name, Action<int> set) => Row(key, name(now), by => { set((now + by + count) % count); Changed(); });
            void Reset(Action act) => list.Add(new SettingRow { Name = T("ui.set.reset"), Note = T("ui.set.reset.note"), Pick = () => Question(T("ui.set.reset.ask"), T("ui.set.reset"), () => { act(); Changed(); SettingsNote = T("ui.set.reset.done"); }) });
            switch (tab)
            {
                case SettingsTab.Keys:
                    foreach (var (group, controls) in KeyGroups)
                    {
                        Head("ui.set.group." + group);
                        foreach (Control c in controls) list.Add(new SettingRow { Name = ControlName(c), Note = T("ui.set.key.note"), Control = c });
                    }
                    Reset(s.Keys.Reset);
                    break;
                case SettingsTab.Sound:
                    Slider("master", s.Master, n => s.Master = n);
                    Slider("effects", s.Effects, n => s.Effects = n);
                    Slider("ambient", s.Ambient, n => s.Ambient = n);
                    Reset(s.ResetSound);
                    break;
                case SettingsTab.Picture:
                    Flag("full", s.FullScreen == true, () => s.FullScreen = s.FullScreen != true);
                    Flag("vsync", s.VSync, () => s.VSync = !s.VSync);
                    Pick("cap", s.FpsCap, Settings.Caps.Length, i => i == 0 ? T("ui.set.cap.none") : Settings.Caps[i].ToString(), i => s.FpsCap = i);
                    Flag("heavy", s.Heavy, () => s.Heavy = !s.Heavy);
                    Slider("shake", s.Shake, n => s.Shake = n);
                    Reset(s.ResetPicture);
                    break;
                case SettingsTab.Play:
                    Pick("speed", s.TextSpeed, Settings.Speeds.Length, i => T("ui.set.speed." + i), i => s.TextSpeed = i);
                    Pick("size", s.TextSize, 3, i => T("ui.set.size." + i), i => s.TextSize = i);
                    Slider("panel", s.Panel, n => s.Panel = n);
                    Flag("names", s.ShowNames, () => s.ShowNames = !s.ShowNames);
                    Flag("labels", s.ShowKeys, () => s.ShowKeys = !s.ShowKeys);
                    Flag("autosave", s.AutoSave, () => s.AutoSave = !s.AutoSave);
                    Flag("hurts", s.Hurts, () => s.Hurts = !s.Hurts);
                    Reset(s.ResetPlay);
                    break;
            }
            return list;
        }

        void MoveSetting(int by)
        {
            List<SettingRow> rows = SettingRows;
            int at = SettingsRow;
            do at = (at + by + rows.Count) % rows.Count; while (rows[at].Header);
            SettingsRow = at;
        }

        public void PointSetting(int row, int place = 0)
        {
            if (Screen != GameScreen.Settings || Listening || Asking != null || row < 0 || row >= SettingRows.Count || SettingRows[row].Header) return;
            SettingsRow = row;
            KeyPlace = place;
        }

        /// <summary>One step left or right on a row, or the thing a row does.</summary>
        public void TurnSetting(int by)
        {
            if (Screen != GameScreen.Settings || Listening || Asking != null) return;
            SettingRow r = SettingRows[SettingsRow];
            if (r.Control != null) { if (by == 0) { Listening = true; SettingsNote = Fill(T("ui.set.listen"), r.Name); } else KeyPlace = by < 0 ? 0 : 1; }
            else if (r.Step != null) { r.Step(by == 0 ? 1 : by); settingRows = null; }
            else if (by == 0) { r.Pick(); }
        }

        /// <summary>A click somewhere on a slider.</summary>
        public void SlideSetting(int row, float share)
        {
            if (Screen != GameScreen.Settings || Asking != null || row < 0 || row >= SettingRows.Count || SettingRows[row].Fill < 0) return;
            SettingsRow = row;
            int by = (int)Math.Round(share * Settings.Full) - (int)Math.Round(SettingRows[row].Fill * Settings.Full);
            if (by != 0) TurnSetting(by);
        }

        public void ClearKey()
        {
            if (Screen != GameScreen.Settings || Asking != null || !(SettingRows[SettingsRow].Control is Control c)) return;
            Listening = false;
            if (Settings.Keys[c, KeyPlace] == null) { SettingsNote = ""; return; }
            if (!Settings.Keys.Clear(c, KeyPlace)) { SettingsNote = Fill(T("ui.set.needed"), ControlName(c)); return; }
            Changed();
            SettingsNote = Fill(T("ui.set.cleared"), ControlName(c));
        }

        /// <summary>The key somebody pressed while the board was listening.</summary>
        public void Hear(string key)
        {
            if (!Listening) return;
            if (key == "Escape") { Listening = false; SettingsNote = ""; return; }
            if (key == "Backspace" || key == "Delete") { ClearKey(); return; }
            if (Bindings.IsFixed(key)) { SettingsNote = Fill(T("ui.set.fixed"), KeyName(key)); return; }
            Listening = false;
            Control c = SettingRows[SettingsRow].Control.Value;
            Control? other = Settings.Keys.Put(c, KeyPlace, key);
            // a thing that must have a key may only have lost its one
            if (other is Control o && Bindings.IsNeeded(o) && Settings.Keys.First(o) == null)
            {
                Settings.Keys.Clear(c, KeyPlace);
                Settings.Keys.Put(o, 0, key);
                SettingsNote = Fill(T("ui.set.needed"), ControlName(o));
                Changed();
                return;
            }
            Changed();
            SettingsNote = other == null ? Fill(T("ui.set.given"), ControlName(c), KeyName(key)) : Settings.Keys.First(other.Value) == null ? Fill(T("ui.set.taken"), KeyName(key), ControlName(c), ControlName(other.Value)) : Fill(T("ui.set.swapped"), KeyName(key), ControlName(c), ControlName(other.Value));
        }

        void PressSettings(GameAction a)
        {
            if (Listening) { if (a == GameAction.Back) Hear("Escape"); return; }
            switch (a)
            {
                case GameAction.Back: CloseOver(); break;
                case GameAction.Up: MoveSetting(-1); break;
                case GameAction.Down: MoveSetting(1); break;
                case GameAction.Prev: TurnSetting(-1); break;
                case GameAction.Next: TurnSetting(1); break;
                case GameAction.Interact: TurnSetting(0); break;
                case GameAction.SwapOutfit: TurnTo((SettingsTab)(((int)SettingsPage + 1) % 4)); break;
                default: if (a >= GameAction.Choice1 && a <= GameAction.Choice4) TurnTo((SettingsTab)(a - GameAction.Choice1)); break;
            }
        }
    }
}
