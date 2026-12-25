using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The one entry point: loads data, turns keys into requests, advances the rules, then lets the views draw.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        public TextAsset combat, abilities, cosmetics, text, names, folk;
        public StageView stage;
        public PortraitStage portraits;
        public Hud hud;
        public Sfx sfx;

        public GameFlow Flow { get; private set; }
        public FrameMeter Meter { get; set; } = new FrameMeter(3600);

        static readonly (Key, GameAction)[] Keys =
        {
            (Key.Space, GameAction.Dash), (Key.E, GameAction.Interact), (Key.I, GameAction.Inventory), (Key.Tab, GameAction.SwapOutfit), (Key.R, GameAction.Retry), (Key.F5, GameAction.Save), (Key.F9, GameAction.Load),
            (Key.F1, GameAction.Help), (Key.Escape, GameAction.Back), (Key.Q, GameAction.Quit), (Key.Digit1, GameAction.Choice1), (Key.Digit2, GameAction.Choice2), (Key.Digit3, GameAction.Choice3),
            (Key.Digit4, GameAction.Choice4), (Key.Digit5, GameAction.Choice5), (Key.Digit6, GameAction.Choice6), (Key.Enter, GameAction.Interact),
            (Key.X, GameAction.Circuit), (Key.C, GameAction.Core)
        };

        /// <summary>While a name is being written every letter belongs to the name.</summary>
        static readonly (Key, GameAction)[] WritingKeys =
        {
            (Key.Enter, GameAction.Interact), (Key.NumpadEnter, GameAction.Interact), (Key.Escape, GameAction.Back), (Key.Tab, GameAction.SwapOutfit), (Key.Digit1, GameAction.Choice1), (Key.Digit2, GameAction.Choice2), (Key.Digit3, GameAction.Choice3)
        };

        Keyboard listening;
        void OnLetter(char c) => Flow?.Type(c.ToString()); // what an input method sends arrives here too
        void Listen(Keyboard k)
        {
            if (listening == k) return;
            if (listening != null) listening.onTextInput -= OnLetter;
            if (k != null) k.onTextInput += OnLetter;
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
            try { Open(save); }
            catch (Exception e) when (e is DataException || e is IOException)
            {
                Debug.LogError(e);
                hud.ShowFault(e.Message);
                enabled = false;
            }
        }

        public void Open(string savePath)
        {
            Flow = new GameFlow(new GameData { Combat = combat.text, Abilities = abilities.text, Cosmetics = cosmetics.text, Text = text.text, Names = names.text, Folk = folk.text }, savePath);
#if VANDAO_DEV
            if (!DevRun.Wanted)
#endif
            Flow.BeginStory(); // the automatic runs start at the landing, or ask for the boat themselves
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
            if (k != null && Flow.Screen == GameScreen.Naming)
            {
                Flow.Move = Core.Vec2.Zero;
                Flow.Draw = false;
                foreach ((Key key, GameAction action) in WritingKeys)
                    if (k[key].wasPressedThisFrame && !(k.leftAltKey.isPressed || k.rightAltKey.isPressed)) { Flow.Press(action); break; }
                return;
            }
            if (k != null)
            {
                bool alt = k.leftAltKey.isPressed || k.rightAltKey.isPressed;
                if (k.f2Key.wasPressedThisFrame) stage.ShowShapes = !stage.ShowShapes;
                if (k.f3Key.wasPressedThisFrame) hud.ShowStats = !hud.ShowStats;
                if (k.f4Key.wasPressedThisFrame && !alt) { stage.SetHeavy(!stage.Heavy); Meter.Reset(); }
                if (k.mKey.wasPressedThisFrame) sfx.ToggleMute();
                bool any = false;
                GameScreen before = Flow.Screen;
                foreach ((Key key, GameAction action) in Keys)
                    if (k[key].wasPressedThisFrame && !(alt && key == Key.Enter)) { Flow.Press(action); any = true; }
                if (!any && before == GameScreen.Help && k.anyKey.wasPressedThisFrame && !k.f2Key.wasPressedThisFrame && !k.f3Key.wasPressedThisFrame && !k.f4Key.wasPressedThisFrame && !k.mKey.wasPressedThisFrame && !alt) Flow.Press(GameAction.Back);
                Flow.Draw = k.fKey.isPressed;
                float Axis(bool plus, bool minus) => (plus ? 1 : 0) - (minus ? 1 : 0);
                Flow.Move = new Core.Vec2(Axis(k.dKey.isPressed, k.aKey.isPressed), Axis(k.wKey.isPressed, k.sKey.isPressed));
            }
            if (m != null)
            {
                Flow.AimPoint = stage.AimAt(m.position.ReadValue()).ToCore();
                if (m.leftButton.wasPressedThisFrame) Flow.Press(GameAction.Slash);
                float wheel = m.scroll.ReadValue().y;
                if (Flow.Screen == GameScreen.Play && wheel != 0) stage.ZoomBy(Mathf.Sign(wheel) * Mathf.Clamp(Mathf.Abs(wheel), 1, 3)); // some mice report 120 a notch, some 1
                if (m.middleButton.wasPressedThisFrame) stage.ZoomReset();
                if (m.rightButton.wasPressedThisFrame) Flow.Press(GameAction.Skill);
            }
        }
    }
}
