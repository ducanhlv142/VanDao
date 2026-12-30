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

        static readonly (Key, GameAction)[] Keys =
        {
            (Key.Space, GameAction.SlotSwift), (Key.E, GameAction.Interact), (Key.I, GameAction.Inventory), (Key.Tab, GameAction.SwapOutfit), (Key.R, GameAction.Retry), (Key.F5, GameAction.Save), (Key.F9, GameAction.Load),
            (Key.F1, GameAction.Help), (Key.Escape, GameAction.Back), (Key.Q, GameAction.Quit), (Key.Digit1, GameAction.Choice1), (Key.Digit2, GameAction.Choice2), (Key.Digit3, GameAction.Choice3),
            (Key.Digit4, GameAction.Choice4), (Key.Digit5, GameAction.Choice5), (Key.Digit6, GameAction.Choice6), (Key.Digit7, GameAction.Choice7), (Key.Digit8, GameAction.Choice8), (Key.Digit9, GameAction.Choice9), (Key.Digit0, GameAction.Choice10), (Key.Enter, GameAction.Interact),
            (Key.X, GameAction.Circuit), (Key.C, GameAction.Core), (Key.K, GameAction.Skills), (Key.M, GameAction.Map), (Key.V, GameAction.Gaze), (Key.G, GameAction.Ride), (Key.H, GameAction.Soul), (Key.B, GameAction.Beast), (Key.Z, GameAction.Steed),
            (Key.UpArrow, GameAction.Up), (Key.DownArrow, GameAction.Down), (Key.LeftArrow, GameAction.Prev), (Key.RightArrow, GameAction.Next)
        };

        static readonly Key[] NumberKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9, Key.Digit0 };

        /// <summary>While a name is being written every letter belongs to the name.</summary>
        static readonly (Key, GameAction)[] WritingKeys =
        {
            (Key.Enter, GameAction.Interact), (Key.NumpadEnter, GameAction.Interact), (Key.Escape, GameAction.Back), (Key.Tab, GameAction.SwapOutfit), (Key.Digit1, GameAction.Choice1), (Key.Digit2, GameAction.Choice2), (Key.Digit3, GameAction.Choice3)
        };

        /// <summary>While somebody is being made: arrows for the rows, letters for the name. No digits, a VNI typist needs them.</summary>
        static readonly (Key, GameAction)[] MakerKeys =
        {
            (Key.UpArrow, GameAction.Up), (Key.DownArrow, GameAction.Down), (Key.LeftArrow, GameAction.Prev), (Key.RightArrow, GameAction.Next), (Key.Tab, GameAction.SwapOutfit),
            (Key.Enter, GameAction.Interact), (Key.NumpadEnter, GameAction.Interact), (Key.Escape, GameAction.Back), (Key.F9, GameAction.Load)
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
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 1;
            Time.maximumDeltaTime = 1;
            string save = Path.Combine(Application.persistentDataPath, "slot1.json");
#if VANDAO_DEV
            save = DevRun.SavePath ?? save; // checks never touch the player's own save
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
            if (Screen.fullScreen) { Screen.SetResolution(1600, 900, FullScreenMode.Windowed); StartCoroutine(FitWindow()); }
            else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        }

        public void Open(string savePath)
        {
            Flow = new GameFlow(new GameData { Combat = combat.text, Abilities = abilities.text, Cosmetics = cosmetics.text, Text = text.text, Names = names.text, Folk = folk.text, Items = items.text }, savePath);
#if VANDAO_DEV
            if (!DevRun.Wanted)
#endif
            { Flow.Luck = Environment.TickCount; Flow.NextSeed = () => Guid.NewGuid().ToString("N").Substring(0, 12); Flow.NewLife(); } // the automatic runs start at the landing, or ask for the boat themselves
            stage.Begin(Flow);
            portraits.Begin();
            hud.Begin(Flow, stage, portraits, Meter);
            sfx.Begin(Flow, stage);
#if VANDAO_DEV
            if (DevRun.Wanted) gameObject.AddComponent<DevRun>().root = this;
#endif
        }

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
            stage.Render(Flow.Screen == GameScreen.Play ? Mathf.Min(run, 0.1f) : 0);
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
            if (k != null)
            {
                bool alt = k.leftAltKey.isPressed || k.rightAltKey.isPressed;
                if (k.f2Key.wasPressedThisFrame) stage.ShowShapes = !stage.ShowShapes;
                if (k.f3Key.wasPressedThisFrame) hud.ShowStats = !hud.ShowStats;
                if (k.f4Key.wasPressedThisFrame && !alt) { stage.SetHeavy(!stage.Heavy); Meter.Reset(); }
                if (k.nKey.wasPressedThisFrame) sfx.ToggleMute();
                bool any = false;
                GameScreen before = Flow.Screen;
                foreach ((Key key, GameAction action) in Keys)
                    if (k[key].wasPressedThisFrame && !(alt && key == Key.Enter)) { Flow.Press(action); any = true; }
                if (!any && before == GameScreen.Help && k.anyKey.wasPressedThisFrame && !k.f2Key.wasPressedThisFrame && !k.f3Key.wasPressedThisFrame && !k.f4Key.wasPressedThisFrame && !k.nKey.wasPressedThisFrame && !k.f11Key.wasPressedThisFrame && !alt) Flow.Press(GameAction.Back);
                Flow.Draw = k.fKey.isPressed;
                for (int i = 0; i < NumberKeys.Length; i++) if (k[NumberKeys[i]].isPressed) Flow.HeldSlots |= 1 << i;
                if (k.spaceKey.isPressed) Flow.HeldSlots |= 1 << SkillBar.Swift;
                if (k.f11Key.wasPressedThisFrame) ToggleFullScreen();
                float Axis(bool plus, bool minus) => (plus ? 1 : 0) - (minus ? 1 : 0);
                Flow.Move = new Core.Vec2(Axis(k.dKey.isPressed, k.aKey.isPressed), Axis(k.wKey.isPressed, k.sKey.isPressed));
            }
            if (m != null)
            {
                Flow.AimPoint = stage.AimAt(m.position.ReadValue()).ToCore();
                if (m.leftButton.isPressed) Flow.HeldSlots |= 1 << SkillBar.Left;
                if (m.rightButton.isPressed) Flow.HeldSlots |= 1 << SkillBar.Right;
                hud.Pointer = m.position.ReadValue();
                if (Flow.Screen == GameScreen.Skills)
                {
                    hud.Hit(hud.Pointer, out BarSkill listed, out int slot);
                    if (m.leftButton.wasPressedThisFrame) Flow.Grab(listed, slot);
                    if (m.leftButton.wasReleasedThisFrame) Flow.Drop(slot);
                    if (m.rightButton.wasPressedThisFrame) Flow.Empty(slot);
                    return;
                }
                if (Flow.Screen == GameScreen.Bag || Flow.Screen == GameScreen.Wardrobe)
                {
                    float turned = m.scroll.ReadValue().y;
                    if (Flow.Screen == GameScreen.Bag && turned != 0) hud.ScrollBag(turned > 0 ? -1 : 1);
                    Item under = hud.HitBag(out bool otherPage);
                    if (under != null && (m.delta.ReadValue() != Vector2.zero || m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame)) Flow.PointAt(under); // a mouse left lying does not fight the arrow keys
                    if (!m.leftButton.wasPressedThisFrame && !m.rightButton.wasPressedThisFrame) return;
                    if (otherPage) Flow.Press(GameAction.SwapOutfit);
                    else if (under != null) Flow.UsePicked();
                    return;
                }
                if (m.leftButton.wasPressedThisFrame) Flow.Press(GameAction.SlotLeft);
                float wheel = m.scroll.ReadValue().y;
                if (Flow.Screen == GameScreen.Play && wheel != 0) stage.ZoomBy(Mathf.Sign(wheel) * Mathf.Clamp(Mathf.Abs(wheel), 1, 3)); // some mice report 120 a notch, some 1
                if (m.middleButton.wasPressedThisFrame) stage.ZoomReset();
                if (m.rightButton.wasPressedThisFrame) Flow.Press(GameAction.SlotRight);
            }
        }
    }
}
