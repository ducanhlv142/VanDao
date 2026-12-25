using System;
using System.Collections.Generic;
using System.IO;

namespace VanDao.Core
{
    public enum GameScreen { Help, Play, Pause, Wardrobe, Talk }

    /// <summary>Things a player can ask for, whatever key they are bound to.</summary>
    public enum GameAction { Slash, Skill, Dash, Interact, Inventory, SwapOutfit, Retry, Save, Load, Help, Back, Quit, Choice1, Choice2, Choice3 }

    /// <summary>Text of the data files, however the host loads them.</summary>
    public sealed class GameData
    {
        public string Combat, Abilities, Cosmetics, Text;
    }

    /// <summary>Screens, input gating, retry and saving around one session. Has no idea how anything is drawn.</summary>
    public sealed class GameFlow
    {
        public readonly CombatTuning Tuning;
        public readonly AbilityDef Skill;
        public readonly CosmeticCatalog Catalog;
        readonly Dictionary<string, string> text = new Dictionary<string, string>();
        readonly SaveStore store;

        public GameSession Session { get; private set; }
        public World World => Session.World;
        public GameScreen Screen { get; private set; } = GameScreen.Help;
        public bool QuitRequested { get; private set; }
        public string Message { get; private set; } = "";
        public float MessageLeft { get; private set; }
        /// <summary>Seconds since the fight ended, by death, victory or peace.</summary>
        public float EndedFor { get; private set; }
        /// <summary>How far real time is into the next tick, 0..1, for smooth drawing.</summary>
        public float TickFraction { get; private set; } = 1;

        /// <summary>Set by the host every frame.</summary>
        public Vec2 Move, AimPoint;
        /// <summary>Replaces the player's hands in automatic runs.</summary>
        public Func<World, PlayerInput> Autopilot;

        public event Action BeforeTick, AfterTick, SessionReplaced;

        Command press;
        double carryMs;
        bool saveWaiting;
        FightResult ending;

        public GameFlow(GameData data, string savePath)
        {
            Tuning = CombatTuning.Parse(data.Combat);
            Dictionary<string, AbilityDef> abilities = AbilityDef.ParseAll(data.Abilities);
            if (!abilities.TryGetValue("sword.returning_wind", out Skill)) throw new DataException("abilities: sword.returning_wind is missing");
            Catalog = CosmeticCatalog.Parse(data.Cosmetics, abilities);
            foreach (var kv in Json.Parse(data.Text) as Dictionary<string, object> ?? throw new DataException("text: expected an object"))
                text[kv.Key] = kv.Value as string ?? throw new DataException("text." + kv.Key + ": expected text");
            store = new SaveStore(savePath, Tuning, Skill);
            Session = new GameSession { World = new World(Tuning, Skill) };
        }

        public string T(string key) => text.TryGetValue(key, out string v) ? v : "[" + key + "]";
        public bool HasText(string key) => text.ContainsKey(key);

        void Say(string key, float seconds = 3, string detail = "") { Message = T(key) + detail; MessageLeft = seconds; }

        public bool FightEnded => !World.PlayerAlive || !World.DuelistAlive || World.Duelist == DuelistState.Peace;

        /// <summary>A retry is a new world with the same clothes. Nothing from the old fight is carried over.</summary>
        public void Restart() => Replace(new GameSession { World = new World(Tuning, Skill), Appearance = Session.Appearance });

        void Replace(GameSession next)
        {
            Session = next;
            press = Command.None;
            carryMs = 0;
            saveWaiting = false;
            EndedFor = 0;
            Screen = GameScreen.Play;
            SessionReplaced?.Invoke();
        }

        void RequestSave()
        {
            if (!World.PlayerAlive) { Say("ui.save.dead"); return; }
            if (!World.IsSafePoint) { saveWaiting = true; Say("ui.save.waiting", 60); return; }
            saveWaiting = false;
            try { store.Save(Session); Say("ui.save.done"); }
            catch (NewerSaveException) { Say("ui.save.newer", 6); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Say("ui.save.failed", 8, " " + e.Message); }
        }

        void Load()
        {
            try
            {
                LoadResult r = store.Load();
                if (r == null) { Say("ui.load.none"); return; }
                Replace(r.Session);
                if (r.FromBackup) Say("ui.load.backup", 8); else Say("ui.load.done");
            }
            catch (NewerSaveException) { Say("ui.load.newer", 6); }
            catch (Exception e) when (e is DataException || e is IOException || e is UnauthorizedAccessException) { Say("ui.load.failed", 8, " " + e.Message); }
        }

        void Open(GameScreen s) { Screen = s; press = Command.None; }

        public void FocusLost()
        {
            press = Command.None;
            Move = Vec2.Zero;
            if (Screen == GameScreen.Play && Autopilot == null) Open(GameScreen.Pause);
        }

        /// <summary>One key press. Gameplay commands only get through while the fight is on screen.</summary>
        public void Press(GameAction a)
        {
            if (a == GameAction.Save) { RequestSave(); return; }
            if (a == GameAction.Load) { Load(); return; }
            AppearanceRecipe look = Session.Appearance;
            switch (Screen)
            {
                case GameScreen.Help:
                    Open(GameScreen.Play);
                    break;
                case GameScreen.Play:
                    switch (a)
                    {
                        case GameAction.Slash: press = Command.Slash; break;
                        case GameAction.Skill: press = Command.Skill; break;
                        case GameAction.Dash: press = Command.Dash; break;
                        case GameAction.Interact:
                            if (World.CanTendLamp) press = Command.Tend;
                            else if (World.CanTalkToFerryman) Open(GameScreen.Talk);
                            break;
                        case GameAction.Inventory:
                            if (!World.PlayerAlive) break;
                            if (World.IsSafePoint) Open(GameScreen.Wardrobe); else Say("ui.wardrobe.fighting");
                            break;
                        case GameAction.SwapOutfit:
                            look.OuterId = Catalog.NextPart("outer", look.OuterId);
                            look.HairId = Catalog.NextPart("hair", look.HairId);
                            break;
                        case GameAction.Retry: if (FightEnded) Restart(); break;
                        case GameAction.Back: Open(GameScreen.Pause); break;
                        case GameAction.Help: Open(GameScreen.Help); break;
                    }
                    break;
                case GameScreen.Pause:
                    if (a == GameAction.Back) Open(GameScreen.Play);
                    else if (a == GameAction.Retry) Restart();
                    else if (a == GameAction.Help) Open(GameScreen.Help);
                    else if (a == GameAction.Quit) QuitRequested = true;
                    break;
                case GameScreen.Wardrobe:
                    if (a == GameAction.Choice1) look.OuterId = Catalog.NextPart("outer", look.OuterId);
                    else if (a == GameAction.Choice2) look.HairId = Catalog.NextPart("hair", look.HairId);
                    else if (a == GameAction.Choice3) look.ReturningWindSkinId = Catalog.NextSkin(look.ReturningWindSkinId);
                    else if (a == GameAction.Inventory || a == GameAction.Back) Open(GameScreen.Play);
                    break;
                case GameScreen.Talk:
                    if (a == GameAction.Interact || a == GameAction.Back) Open(GameScreen.Play);
                    break;
            }
        }

        public void Update(double seconds)
        {
            seconds = Math.Max(0, Math.Min(seconds, 0.1)); // after a long stall the fight continues instead of jumping ahead
            MessageLeft -= (float)seconds;
            if (Screen != GameScreen.Play) return;
            carryMs += seconds * 1000;
            while (carryMs >= VanDao.Core.World.TickMs)
            {
                carryMs -= VanDao.Core.World.TickMs;
                BeforeTick?.Invoke();
                PlayerInput input = Autopilot != null ? Autopilot(World) : new PlayerInput { Move = Move, AimPoint = AimPoint, Press = press };
                press = Command.None;
                World.Tick(input);
                foreach (GameEvent e in World.Events)
                    if (e.Kind == EventKind.CommandRefused) Say("ui.refused." + e.Tag, 1.2f);
                AfterTick?.Invoke();
            }
            TickFraction = (float)(carryMs / VanDao.Core.World.TickMs);
            // A truce can be broken and won afterwards: every ending counts from its own start, and a fight that goes on has none.
            if (!FightEnded || !ReferenceEquals(ending, World.LastFight)) EndedFor = 0;
            else EndedFor += (float)seconds;
            ending = World.LastFight;
            if (saveWaiting && !World.PlayerAlive) { saveWaiting = false; Say("ui.save.cancelled"); }
            if (saveWaiting && World.IsSafePoint) RequestSave();
        }

        public string FerrymanLine => T(FerrymanTalk.LineKey(World.FerrymanMemories));

        /// <summary>What the duelist says out loud at an event, or null.</summary>
        public string BarkFor(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.DuelistLeftForLamp: return T("bark.duelist.lamp_out");
                case EventKind.DuelistBetrayed: return T("bark.duelist.betrayed");
                case EventKind.DuelistMadePeace: return T("bark.duelist.peace");
                case EventKind.DuelistCaughtBlow: return T("bark.duelist.guard");
                case EventKind.LampLit when e.Tag == VanDao.Core.World.DuelistId && World.DuelistAlive: return T("bark.duelist.lamp_relit");
                default: return null;
            }
        }

        /// <summary>The prompt for the interact key, or null.</summary>
        public string InteractPrompt =>
            Screen != GameScreen.Play ? null
            : World.CanTendLamp && World.Action == PlayerAction.None ? T("ui.prompt.lamp")
            : World.CanTalkToFerryman ? T("ui.prompt.talk") : null;

        public string EndBanner =>
            Screen != GameScreen.Play || EndedFor < 0.8f ? null
            : !World.PlayerAlive ? T("ui.end.lost")
            : EndedFor > 8 ? null
            : World.DuelistAlive ? T("ui.end.peace") : T("ui.end.won");
    }
}
