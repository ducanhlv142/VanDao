using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The one entry point: loads data, turns keys into requests, advances the rules, then lets the views draw.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        public TextAsset combat, abilities, cosmetics, text, names, folk, items;
        public StageView stage;
        public PortraitStage portraits;
        public Hud hud;
        public Sfx sfx;

        public GameFlow Flow { get; private set; }
        public FrameMeter Meter { get; set; } = new FrameMeter(3600);

        /// <summary>While a name is being written every letter belongs to the name.</summary>
        static readonly (Key, GameAction)[] WritingKeys =
        {
            (Key.Enter, GameAction.Interact), (Key.NumpadEnter, GameAction.Interact), (Key.Escape, GameAction.Back), (Key.Tab, GameAction.SwapOutfit), (Key.Digit1, GameAction.Choice1), (Key.Digit2, GameAction.Choice2), (Key.Digit3, GameAction.Choice3)
        };

        /// <summary>While somebody is being made: arrows for the rows, letters for the name. No digits, a VNI typist needs them.</summary>
        static readonly (Key, GameAction)[] MakerKeys =
        {
            (Key.UpArrow, GameAction.Up), (Key.DownArrow, GameAction.Down), (Key.LeftArrow, GameAction.Prev), (Key.RightArrow, GameAction.Next), (Key.Tab, GameAction.SwapOutfit),
            (Key.Enter, GameAction.Interact), (Key.NumpadEnter, GameAction.Interact), (Key.Escape, GameAction.Back)
        };

        /// <summary>Letters an input method of Windows is still holding. Unikey never holds any: it sends backspaces and finished letters.</summary>
        string composing = "";
        bool writing;
        void OnComposing(UnityEngine.InputSystem.LowLevel.IMECompositionString s) => composing = s.ToString();
        void Write(Keyboard k, bool on)
        {
            if (writing == on) return;
            writing = on;
            composing = "";
            k.SetIMEEnabled(on); // off in play, so that W, A, S and D stay keys
        }

        Keyboard listening;
        void OnLetter(char c) => Flow?.Type(c.ToString()); // what an input method sends arrives here too
        void Listen(Keyboard k)
        {
            if (listening == k) return;
            if (listening != null) { listening.onTextInput -= OnLetter; listening.onIMECompositionChange -= OnComposing; }
            if (k != null) { k.onTextInput += OnLetter; k.onIMECompositionChange += OnComposing; }
            listening = k;
        }
        void OnDestroy() => Listen(null);

        void Awake()
        {
            Time.maximumDeltaTime = 1;
            string save = Path.Combine(Application.persistentDataPath, "slot1.json");
#if VANDAO_DEV
            save = DevRun.SavePath ?? save; // checks never touch the player's own save
            if (DevRun.Wanted) AudioListener.volume = 0; // nor are they heard: somebody may be at the machine
#endif
#if VANDAO_DEV
            if (!DevRun.Wanted)
#endif
            StartCoroutine(FitWindow());
            try { Open(save); }
            catch (Exception e) when (e is DataException || e is IOException)
            {
                Debug.LogError(e);
                hud.ShowFault(e.Message);
                enabled = false;
            }
        }

        /// <summary>A window taller than the desktop hides its own bottom edge, and the bar with it. Such a window is made smaller and put in the middle.</summary>
        static IEnumerator FitWindow()
        {
            yield return null;
            if (Screen.fullScreen) yield break;
            DisplayInfo display = Screen.mainWindowDisplayInfo;
            RectInt area = display.workArea;
            if (area.width < 640 || area.height < 480) yield break;
            const int Title = 40, Edge = 16; // what Windows draws around the picture
            float k = Mathf.Min(1, (area.width - Edge) / (float)Screen.width, (area.height - Title - Edge) / (float)Screen.height);
            int w = Mathf.FloorToInt(Screen.width * k), h = Mathf.FloorToInt(Screen.height * k);
            if (k < 1) { Screen.SetResolution(w, h, FullScreenMode.Windowed); for (int i = 0; i < 3; i++) yield return null; }
            Screen.MoveMainWindowTo(display, new Vector2Int((area.width - w) / 2, Mathf.Max(0, (area.height - h - Title) / 2)));
        }

        void ToggleFullScreen()
        {
            SetFullScreen(!Screen.fullScreen);
            Flow?.WindowIs(!fullScreen.HasValue ? Screen.fullScreen : fullScreen.Value);
        }

        bool? fullScreen; // what was asked for last: Unity takes a moment to follow
        void SetFullScreen(bool on)
        {
            fullScreen = on;
            if (!on) { Screen.SetResolution(1600, 900, FullScreenMode.Windowed); StartCoroutine(FitWindow()); }
            else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        }

        public void Open(string savePath)
        {
            Flow = new GameFlow(new GameData { Combat = combat.text, Abilities = abilities.text, Cosmetics = cosmetics.text, Text = text.text, Names = names.text, Folk = folk.text, Items = items.text }, savePath);
#if VANDAO_DEV
            if (!DevRun.Wanted)
#endif
            { Flow.Luck = Environment.TickCount; Flow.NextSeed = () => Guid.NewGuid().ToString("N").Substring(0, 12); Flow.Guided = true; Flow.GoTitle(); } // the automatic runs start at the landing, or ask for the boat themselves
            stage.Begin(Flow);
            portraits.Begin();
            hud.Begin(Flow, stage, portraits, Meter);
            sfx.Begin(Flow, stage);
            hud.Ring(sfx.Play);
            Flow.SettingsChanged += Apply;
#if VANDAO_DEV
            if (!DevRun.Wanted)
#endif
            if (Flow.Settings.FullScreen == null) Flow.Settings.FullScreen = Screen.fullScreen; // as it was found, until somebody chooses
            fullScreen = Flow.Settings.FullScreen;
            Apply();
#if VANDAO_DEV
            if (DevRun.Wanted) gameObject.AddComponent<DevRun>().root = this;
#endif
        }

        bool wasHeavy = true;
        /// <summary>Everything the settings say about sound and picture.</summary>
        void Apply()
        {
            Settings s = Flow.Settings;
            AudioListener.volume = s.Master / (float)Settings.Full;
#if VANDAO_DEV
            if (DevRun.Wanted) AudioListener.volume = 0;
#endif
            QualitySettings.vSyncCount = s.VSync ? 1 : 0;
            Application.targetFrameRate = s.VSync || Settings.Caps[s.FpsCap] == 0 ? -1 : Settings.Caps[s.FpsCap];
            if (s.Heavy != wasHeavy || s.Heavy != stage.Heavy) { wasHeavy = s.Heavy; stage.SetHeavy(s.Heavy); Meter.Reset(); }
            if (s.FullScreen is bool full && full != fullScreen) SetFullScreen(full);
            hud.Relabel();
        }

        void OnApplicationQuit() => Flow?.Closing();

        void OnApplicationFocus(bool focused)
        {
#if VANDAO_DEV
            if (DevRun.Wanted) return;
#endif
            if (!focused && Flow != null) Flow.FocusLost();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
#if VANDAO_DEV
            if (DevRun.FixedStep > 0) dt = DevRun.FixedStep;
#endif
            Meter.Add(Time.unscaledDeltaTime * 1000.0);
            ReadInput();
            float run = Mathf.Max(0, dt - stage.Hold); // a hit holds the whole fight still, the world included
            stage.Freeze(dt);
            Flow.Update(run);
            stage.Render(Flow.Screen == GameScreen.Play || Flow.Guided && (Flow.Screen == GameScreen.Talk || Flow.Screen == GameScreen.Trade) ? Mathf.Min(run, 0.1f) : 0); // people go on breathing while they talk
            hud.Render(dt);
            if (Flow.QuitRequested) Application.Quit();
        }

        void ReadInput()
        {
            Keyboard k = Keyboard.current;
            Mouse m = Mouse.current;
            Listen(k);
            Flow.HeldSlots = 0;
            bool making = Flow.Screen == GameScreen.Maker;
            if (k != null) Write(k, making || Flow.Screen == GameScreen.Naming);
            hud.Composing = composing;
            if (k != null && writing)
            {
                Flow.Move = Core.Vec2.Zero;
                Flow.Draw = false;
                if (making && m != null)
                {
                    hud.Pointer = m.position.ReadValue();
                    if (m.leftButton.wasPressedThisFrame && hud.HitMaker(out int row, out int step)) Flow.Turn(row, step);
                    else if (m.leftButton.wasPressedThisFrame && hud.HitMakerEnd()) Flow.Press(GameAction.Interact);
                }
                if (k.f11Key.wasPressedThisFrame) ToggleFullScreen();
                if (composing != "") return; // Enter and the arrows belong to the unfinished word
                foreach ((Key key, GameAction action) in making ? MakerKeys : WritingKeys)
                    if (k[key].wasPressedThisFrame && !(k.leftAltKey.isPressed || k.rightAltKey.isPressed)) { Flow.Press(action); break; }
                return;
            }
            bool alt = k != null && (k.leftAltKey.isPressed || k.rightAltKey.isPressed);
            bool listeningForKey = Flow.Listening;
            if (k != null)
            {
                if (k.f2Key.wasPressedThisFrame) stage.ShowShapes = !stage.ShowShapes;
                if (k.f3Key.wasPressedThisFrame) hud.ShowStats = !hud.ShowStats;
                if (k.f4Key.wasPressedThisFrame && !alt) Flow.ToggleHeavy();
                if (k.f11Key.wasPressedThisFrame) ToggleFullScreen();
                if (!alt) // anyKey is no help here: it stays down while somebody walks, and every other key would be lost
                    foreach (UnityEngine.InputSystem.Controls.KeyControl key in k.allKeys)
                    {
                        if (key == null || !key.wasPressedThisFrame || OwnKey(key.keyCode)) continue;
                        hud.KeyPressed();
                        Flow.PressKey(key.keyCode.ToString());
                        if (Flow.Screen == GameScreen.Maker || Flow.Screen == GameScreen.Naming) break; // the rest of the letters belong to the name
                    }
            }
            Flow.Hold(IsDown);
            if (m == null) return;
            Vector2 at = m.position.ReadValue();
            Flow.AimPoint = stage.AimAt(at).ToCore();
            bool left = m.leftButton.wasPressedThisFrame, right = m.rightButton.wasPressedThisFrame;
            if (listeningForKey && Flow.Listening)
            {
                hud.Pointer = at;
                foreach (string b in Buttons) if (ButtonOf(m, b).wasPressedThisFrame) { Flow.PressKey(b); return; }
                return;
            }
            float turned = m.scroll.ReadValue().y;
            bool took = hud.Mouse(at, m.delta.ReadValue() != Vector2.zero, left, right, m.leftButton.isPressed);
            if (Flow.Screen == GameScreen.Play)
            {
                if (took) return; // the click that closed a board is not a blow as well
                if (turned != 0) stage.ZoomBy(Mathf.Sign(turned) * Mathf.Clamp(Mathf.Abs(turned), 1, 3)); // some mice report 120 a notch, some 1
                foreach (string b in Buttons)
                {
                    if (!ButtonOf(m, b).wasPressedThisFrame) continue;
                    if (b == "MouseMiddle" && !Flow.Settings.Keys.Find(b, out _, out _)) stage.ZoomReset();
                    else Flow.PressKey(b);
                }
                return;
            }
            if (turned != 0) hud.Wheel(turned > 0 ? 1 : -1);
            if (took || Flow.Screen != GameScreen.Skills) return;
            hud.Hit(at, out BarSkill listed, out int slot);
            if (left) Flow.Grab(listed, slot);
            if (m.leftButton.wasReleasedThisFrame) Flow.Drop(slot);
            if (right) Flow.Empty(slot);
        }

        /// <summary>Keys the program keeps for itself, whatever the player chose.</summary>
        static bool OwnKey(Key k) => k == Key.F2 || k == Key.F3 || k == Key.F4 || k == Key.F11 || k == Key.LeftAlt || k == Key.RightAlt || k == Key.LeftMeta || k == Key.RightMeta;

        static readonly string[] Buttons = { "MouseLeft", "MouseRight", "MouseMiddle", "MouseBack", "MouseForward" };
        static UnityEngine.InputSystem.Controls.ButtonControl ButtonOf(Mouse m, string name) => name == "MouseLeft" ? m.leftButton : name == "MouseRight" ? m.rightButton : name == "MouseMiddle" ? m.middleButton : name == "MouseBack" ? m.backButton : m.forwardButton;

        readonly System.Collections.Generic.Dictionary<string, Key> keyNames = new System.Collections.Generic.Dictionary<string, Key>();
        /// <summary>Whether a key or a mouse button, named as in the settings, is held down.</summary>
        bool IsDown(string name)
        {
            if (name.StartsWith("Mouse", StringComparison.Ordinal)) return Mouse.current != null && ButtonOf(Mouse.current, name).isPressed;
            if (Keyboard.current == null) return false;
            if (!keyNames.TryGetValue(name, out Key key)) keyNames[name] = key = Enum.TryParse(name, out Key found) ? found : Key.None;
            return key != Key.None && Keyboard.current[key].isPressed;
        }
    }
}
