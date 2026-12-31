using System;
using System.Collections.Generic;
using System.IO;

namespace VanDao.Core
{
    public enum GameScreen { Help, Play, Pause, Wardrobe, Talk, Naming, Skills, Maker, Bag, Map, Title, Slots, Settings, Log, Trade, Fallen, Stone, Book }

    /// <summary>Things a player can ask for, whatever key they are bound to.</summary>
    public enum GameAction { SlotLeft, SlotRight, SlotSwift, Interact, Inventory, SwapOutfit, Retry, Save, Load, Help, Back, Quit, Choice1, Choice2, Choice3, Choice4, Choice5, Choice6, Choice7, Choice8, Choice9, Choice10, Circuit, Core, Skills, Up, Down, Prev, Next, Map, Gaze, Ride, Soul, Beast, Steed, Log, Mute, Erase, Ledger, Realm, Land, Book }

    /// <summary>Text of the data files, however the host loads them.</summary>
    public sealed class GameData
    {
        public string Combat, Abilities, Cosmetics, Text, Names, Folk, Items;
    }

    /// <summary>Something the player can say. Picking it may change the world, then the talk goes on or ends.</summary>
    public sealed class TalkOption
    {
        public string Text;
        public Action Pick;
        /// <summary>What most people come for, so it is the one that is lit.</summary>
        public bool Meant;
    }

    /// <summary>Screens, input gating, retry and saving around one session. Has no idea how anything is drawn.</summary>
    public sealed partial class GameFlow
    {
        public readonly CombatTuning Tuning;
        public readonly AbilityDef Skill;
        public readonly CosmeticCatalog Catalog;
        readonly Dictionary<string, string> text = new Dictionary<string, string>();
        readonly SaveStore store;
        readonly NameCatalog words;
        readonly FolkCatalog people;
        string worldSeed;
        /// <summary>Set by the host to give every new life a world of its own. Without it every world is the one the constructor names, which is what tests want.</summary>
        public Func<string> NextSeed;
        void FreshWorld() { if (NextSeed != null) worldSeed = NextSeed(); }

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
        public bool Draw;
        /// <summary>Replaces the player's hands in automatic runs.</summary>
        public Func<World, PlayerInput> Autopilot;

        public event Action BeforeTick, AfterTick, SessionReplaced;

        Command press;
        double carryMs;
        bool saveWaiting;
        FightResult ending;

        /// <summary>The seed decides who lives here and what they are called. A retry keeps it; a save remembers it.</summary>
        public GameFlow(GameData data, string savePath, string worldSeed = "ben-tro")
        {
            this.worldSeed = worldSeed;
            Tuning = CombatTuning.Parse(data.Combat);
            Dictionary<string, AbilityDef> abilities = AbilityDef.ParseAll(data.Abilities);
            if (!abilities.TryGetValue("sword.returning_wind", out Skill)) throw new DataException("abilities: sword.returning_wind is missing");
            Catalog = CosmeticCatalog.Parse(data.Cosmetics, abilities);
            foreach (var kv in Json.Parse(data.Text) as Dictionary<string, object> ?? throw new DataException("text: expected an object"))
            {
                string line = kv.Value as string ?? throw new DataException("text." + kv.Key + ": expected text");
                text[kv.Key] = line;
                if (line.Contains("[[")) marked[kv.Key] = line;
            }
            words = NameCatalog.Parse(data.Names);
            people = FolkCatalog.Parse(data.Folk, Tuning, words);
            people.Goods = ItemCatalog.Parse(data.Items, Tuning, people);
            people.Arts = ArtCatalog.Parse(data.Abilities, people);
            store = new SaveStore(savePath, Tuning, Skill, people, words);
            firstPath = savePath;
            Session = NewSession(new AppearanceRecipe(), new SkillBar());
            Bar.Meet(World);
            ReadSettings(savePath);
        }

        GameSession NewSession(AppearanceRecipe look, SkillBar bar, string name = null)
        {
            var s = new GameSession { World = new World(Tuning, Skill), Appearance = look, Bar = bar, Names = NewNames() };
            s.World.Settle(people);
            s.World.Seed = worldSeed;
            if (name != null) CallPlayer(s.Names, name);
            return s;
        }

        NameBook NewNames()
        {
            NameBook book = people.NewBook(worldSeed, words);
            book.Learn(World.PlayerId, World.FerrymanId, NameKind.Birth, book.Of(World.FerrymanId).BirthName, "asked for the way to her boat", 0);
            return book;
        }

        public string T(string key)
        {
            if (text.TryGetValue(key, out string v)) return v;
            // What nobody wrote of a red dragon is what is written of dragons.
            if (World?.Beasts != null) foreach (CompanionDef k in World.Beasts.Kinds) if (k.Of != null && key.IndexOf(k.Id, StringComparison.Ordinal) is int at && at > 0 && key[at - 1] == '.') return T(key.Substring(0, at) + k.Of.Id + key.Substring(at + k.Id.Length));
            return "[" + key + "]";
        }
        public bool HasText(string key) => text.ContainsKey(key);

        void Say(string key, float seconds = 3, string detail = "") { Message = T(key) + detail; MessageLeft = seconds; }

        public bool FightEnded => !World.PlayerAlive || !World.DuelistAlive || World.Duelist == DuelistState.Peace;

        /// <summary>A retry is the same landing with the same people and clothes, before anything happened.</summary>
        public void Restart()
        {
            GameSession s = NewSession(Session.Appearance, Bar, PlayerName);
            CarryOver(World, s.World);
            if (SheKnowsMe) LearnMe(s.Names, VanDao.Core.World.FerrymanId);
            Replace(s);
        }

        void Replace(GameSession next)
        {
            Session = next;
            Bar.Meet(World);
            press = Command.None;
            drawSlot = -1;
            carryMs = 0;
            saveWaiting = false;
            EndedFor = 0;
            Asking = null;
            Screen = GameScreen.Play;
            autoAtMs = World.TimeMs;
            autoPlace = World.Place;
            SessionReplaced?.Invoke();
        }

        void RequestSave()
        {
            if (!World.PlayerAlive) { Say("ui.save.dead"); return; }
            if (World.OnRiver) { Say("ui.save.river"); return; }
            if (Guided && slot == 0)
            {
                cards = null;
                foreach (SaveCard c in Cards) if (!c.IsAuto && !c.Exists && !File.Exists(c.Path + ".bak")) { slot = c.Slot; break; }
                if (slot == 0) { OpenSlots(true); Say("ui.slot.full", 6); return; } // nothing of the player's is written over without asking
            }
            if (World.Dreaming || World.SetApart) { Say(World.AtMarket ? "ui.save.market" : World.AtArena ? "ui.save.arena" : "ui.save.dream", 4); return; }
            if (!World.IsSafePoint) { saveWaiting = true; Say("ui.save.waiting", 60); return; }
            saveWaiting = false;
            Bar.Meet(World); // something may have been learned on this very tick
            try
            {
                if (!Guided) { store.Save(Session); Say("ui.save.done"); return; }
                StoreOf(slot).Save(Session);
                cards = null;
                WasKept();
                Say("ui.save.done_in", 3, Fill(T("ui.slot"), slot) + ".");
            }
            catch (NewerSaveException) { Say("ui.save.newer", 6); }
            catch (Exception e) when (e is DataException || e is IOException || e is UnauthorizedAccessException) { Say("ui.save.failed", 8, " " + e.Message); }
        }

        /// <summary>The quick key: the save this life is kept in, or the newest.</summary>
        void Load()
        {
            if (!Guided) { LoadFrom(store); return; }
            cards = null;
            SaveCard c = null;
            foreach (SaveCard own in Cards) if (own.Slot == slot && slot > 0 && own.Exists) c = own;
            c = c ?? Latest;
            if (c == null) { Say("ui.load.none"); return; }
            if (Kept) LoadCard(c); else Question(T("ui.ask.load"), T("ui.ask.load.yes"), () => LoadCard(c), true);
        }

        bool LoadFrom(SaveStore from)
        {
            try
            {
                LoadResult r = from.Load();
                if (r == null) { Say("ui.load.none"); return false; }
                if (r.Session.Names == null) { r.Session.Names = NewNames(); r.Session.World.Seed = worldSeed; } // saved before anyone here had a name
                worldSeed = r.Session.World.Seed; // a retry stays in the world that was loaded
                Replace(r.Session);
                if (r.FromBackup) Say("ui.load.backup", 8); else Say("ui.load.done");
                return true;
            }
            catch (NewerSaveException) { Say("ui.load.newer", 6); }
            catch (Exception e) when (e is DataException || e is IOException || e is UnauthorizedAccessException) { Say("ui.load.failed", 8, " " + e.Message); }
            return false;
        }

        void Open(GameScreen s) { if (s == GameScreen.Play) SettleCatch(); Screen = s; press = Command.None; drawSlot = -1; Dragged = null; draggedFrom = -1; ItemMenu = null; if (s == GameScreen.Play) behind.Clear(); }

        public void FocusLost()
        {
            press = Command.None;
            Move = Vec2.Zero;
            Draw = false;
            HeldSlots = 0;
            if (Screen == GameScreen.Play && Autopilot == null) OpenMenu(GameScreen.Pause);
        }

        /// <summary>One key press. Gameplay commands only get through while the fight is on screen.</summary>
        public void Press(GameAction a)
        {
            if (Asking != null) { PressQuestion(a); return; }
            bool lives = Screen != GameScreen.Title && Screen != GameScreen.Maker && Screen != GameScreen.Slots && Screen != GameScreen.Settings && Screen != GameScreen.Fallen && !behind.Contains(GameScreen.Title);
            if (a == GameAction.Save) { if (lives || !Guided) RequestSave(); return; }
            if (a == GameAction.Load) { if (lives || !Guided) Load(); return; }
            AppearanceRecipe look = Session.Appearance;
            switch (Screen)
            {
                case GameScreen.Help:
                    if (behind.Count > 0) CloseOver();
                    else if (asksWho && World.OnRiver && PlayerName == null) OpenMaker(); else Open(GameScreen.Play);
                    break;
                case GameScreen.Maker:
                    PressMaker(a);
                    break;
                case GameScreen.Play:
                    if (World.SoulOut) { PressAsSoul(a); break; }
                    if (World.Trance != null) { if (a == GameAction.Interact) World.RiseUp(); else if (a == GameAction.Back) OpenMenu(GameScreen.Pause); else if (a == GameAction.SlotSwift) press = Command.Dash; break; }
                    if (PressMarket(a) || PressArena(a) || PressHome(a) || PressAngling(a)) break;
                    if (a >= GameAction.Choice1 && a <= GameAction.Choice10) { UseSlot(a - GameAction.Choice1); break; }
                    switch (a)
                    {
                        case GameAction.SlotLeft: UseSlot(SkillBar.Left); break;
                        case GameAction.SlotRight: UseSlot(SkillBar.Right); break;
                        case GameAction.SlotSwift: UseSlot(SkillBar.Swift); break;
                        case GameAction.Circuit: press = Command.Circuit; break;
                        case GameAction.Core: press = Command.Core; break;
                        case GameAction.Interact:
                            if (World.Dreaming) TouchDream();
                            else if (World.Batch != null) World.LiftLid();
                            else if (World.Riding) PressRide();
                            else if (World.Saddled) GetDownAndTouch();
                            else if (World.NightOn) World.RingNow();
                            else if (World.Leading) AskTurnBack();
                            else if (World.Reading != null) World.Chisel();
                            else if (World.ThingInReach != RiverThing.None && !NearerToHer) TouchRiver();
                            else if (World.AtGrave) TouchGrave();
                            else if (World.CanTendLamp || World.LampInNeed >= 0) press = Command.Tend;
                            else if (RoadInReach) TouchRoad();
                            else if (DropBefore) PickUpDropped();
                            else if (SpotBefore is SpotState near) OpenSpot(near);
                            else if (CrateBefore) TouchHaul(World.WildThing);
                            else if (World.TalkPartner is string who) TalkTo(who);
                            else if (World.CanTakeStrip) TakeStrip();
                            else if (World.SpotInReach is SpotState spot) OpenSpot(spot);
                            else if (World.WildThing is string thing) TouchWild(thing);
                            else if (VeinHasChoices) OpenVein();
                            else if (World.CanSitAtVein) SitAtVein();
                            else if (World.CanFly) OpenFlight();
                            else if (World.CanRaiseLamp) press = Command.Tend;
                            break;
                        case GameAction.Inventory:
                            if (World.Riding) PressRide(); else if (World.Saddled) PressSteed();
                            OpenBag();
                            break;
                        case GameAction.SwapOutfit:
                            NextCoat(look);
                            look.HairId = Catalog.NextPart("hair", look.HairId);
                            break;
                        case GameAction.Retry: if (FightEnded && !Settled) Restart(); break;
                        case GameAction.Skills: if (World.PlayerAlive) OpenSkills(); break;
                        case GameAction.Gaze: if (World.Batch == null) PressGaze(); break;
                        case GameAction.Ride: PressRide(); break;
                        case GameAction.Soul: PressSoulKey(); break;
                        case GameAction.Beast: PressBeast(); break;
                        case GameAction.Steed: PressSteed(); break;
                        case GameAction.Map: if (World.Dreaming) DreamBoard(); else Open(GameScreen.Map); break;
                        case GameAction.Back: OpenMenu(GameScreen.Pause); break;
                        case GameAction.Help: Open(GameScreen.Help); break;
                        case GameAction.Log: OpenLog(); break;
                        case GameAction.Land: PressLand(); break;
                        case GameAction.Ledger: if (!World.Dreaming) OpenRoadBook(); break;
                        case GameAction.Book: OpenBook(); break;
                        case GameAction.Realm: if (!World.Dreaming) OpenRealm(); break;
                    }
                    break;
                case GameScreen.Pause:
                    if (Guided) PressMenu(a);
                    else if (a == GameAction.Back) Open(GameScreen.Play);
                    else if (a == GameAction.Retry) { if (asksWho) OpenMaker(); else if (storyMode) BeginStory(); else Restart(); }
                    else if (a == GameAction.Help) Open(GameScreen.Help);
                    else if (a == GameAction.Quit) QuitRequested = true;
                    else if (a == GameAction.Choice1) ToggleKeys();
                    break;
                case GameScreen.Wardrobe:
                    if (a == GameAction.Choice1) NextCoat(look);
                    else if (a == GameAction.Choice2) look.HairId = Catalog.NextPart("hair", look.HairId);
                    else if (a == GameAction.Choice3) look.ReturningWindSkinId = Catalog.NextSkin(look.ReturningWindSkinId);
                    else if (a == GameAction.Choice4) { if (World.HasOwnLook(GearSlot.Robe)) look.CoversRobe = !look.CoversRobe; }
                    else if (a == GameAction.Choice5) { if (World.HasOwnLook(GearSlot.Head)) look.HidesHead = !look.HidesHead; }
                    else if (a == GameAction.Choice6 && PlayerName == null) OpenMaker();
                    else if (a == GameAction.SwapOutfit) OpenBag();
                    else if (a == GameAction.Inventory || a == GameAction.Back) Open(GameScreen.Play);
                    else if (Guided && a == GameAction.Skills) TurnBoard(GameScreen.Skills);
                    else if (Guided && a == GameAction.Map) TurnBoard(GameScreen.Map);
                    else if (Guided && a == GameAction.Book) TurnBoard(GameScreen.Book);
                    break;
                case GameScreen.Talk:
                    PressTalk(a);
                    break;
                case GameScreen.Naming:
                    PressNaming(a);
                    break;
                case GameScreen.Skills:
                    PressSkills(a);
                    break;
                case GameScreen.Bag:
                    PressBag(a);
                    break;
                case GameScreen.Title: case GameScreen.Fallen: PressMenu(a); break;
                case GameScreen.Slots: PressSlots(a); break;
                case GameScreen.Settings: PressSettings(a); break;
                case GameScreen.Log: PressLog(a); break;
                case GameScreen.Trade: PressTrade(a); break;
                case GameScreen.Stone: PressStone(a); break;
                case GameScreen.Book: PressBook(a); break;
                case GameScreen.Map:
                    if (a == GameAction.Map || a == GameAction.Back || a == GameAction.Interact) Open(GameScreen.Play);
                    else if (Guided && a == GameAction.Inventory) TurnBoard(GameScreen.Bag);
                    else if (Guided && a == GameAction.Book) TurnBoard(GameScreen.Book);
                    else if (Guided && a == GameAction.Skills) TurnBoard(GameScreen.Skills);
                    break;
            }
        }

        /// <summary>Who changes coats wants to see the coat, so it goes over the robe that is worn.</summary>
        void NextCoat(AppearanceRecipe look)
        {
            look.OuterId = Catalog.NextPart("outer", look.OuterId);
            look.CoversRobe = World.HasOwnLook(GearSlot.Robe);
        }

        /// <summary>What the page of clothes says about the robe and the head: the worn thing shows, or it is covered.</summary>
        public string ShownLine(GearSlot slot)
        {
            if (!World.HasOwnLook(slot)) return T("ui.wardrobe.shown.none");
            return T(World.ShowsGear(slot, Session.Appearance) ? "ui.wardrobe.shown.yes" : "ui.wardrobe.shown.no") + NameOf(World.Worn(slot).Def);
        }

        public void Update(double seconds)
        {
            seconds = Math.Max(0, Math.Min(seconds, 0.1)); // after a long stall the fight continues instead of jumping ahead
            MessageLeft -= (float)seconds;
            if (Screen == GameScreen.Play) TellMountNews();
            Bar.Meet(World);
            if (Guided) TypeOn(seconds);
            RunRoad();
            KeepBook(seconds);
            if (Screen == GameScreen.Play && World.Landed != null) OpenCatch(); // something else had the word when it came ashore
            if (Screen != GameScreen.Play) return;
            carryMs += seconds * 1000;
            while (carryMs >= VanDao.Core.World.TickMs && Screen == GameScreen.Play)
            {
                carryMs -= VanDao.Core.World.TickMs;
                BeforeTick?.Invoke();
                PlayerInput input = Autopilot != null ? Autopilot(World) : new PlayerInput { Move = Move, AimPoint = AimPoint, Press = press, Draw = Draw || DrawingFromSlot || World.Rod != null && (HeldSlots >> SkillBar.Left & 1) != 0 };
                press = Command.None;
                World.Tick(input);
                foreach (GameEvent e in World.Events)
                {
                    NoteBark(e);
                    if (e.Kind == EventKind.CommandRefused) Say("ui.refused." + e.Tag, 1.2f);
                    else if (e.Kind == EventKind.WatchEnded) Say("ui.path.watch_" + e.Tag, 6, " " + Fill(T("ui.path.lamps"), e.Amount, World.TempleLamps.Count));
                    else SayFromReeds(e);
                }
                AfterTick?.Invoke();
            }
            TickFraction = (float)(carryMs / VanDao.Core.World.TickMs);
            // A truce can be broken and won afterwards: every ending counts from its own start, and a fight that goes on has none.
            if (!FightEnded || !ReferenceEquals(ending, World.LastFight)) EndedFor = 0;
            else EndedFor += (float)seconds;
            ending = World.LastFight;
            if (saveWaiting && !World.PlayerAlive) { saveWaiting = false; Say("ui.save.cancelled"); }
            if (saveWaiting && World.IsSafePoint) RequestSave();
            if (Guided && Autopilot == null && Screen == GameScreen.Play && !World.PlayerAlive && !Settled && EndedFor > 1.8f) OpenMenu(GameScreen.Fallen);
            if (Screen == GameScreen.Play) WatchAutoSave();
        }

        // ---- talking ----

        public string TalkingTo { get; private set; }
        /// <summary>For the talk screen: "Lục Nghi, chủ đò", or only the trade while the name is not known.</summary>
        public string TalkTitle => TalkingTo == null ? narration : TitleOf(TalkingTo);

        string RoleOf(string id) =>
            id == VanDao.Core.World.FerrymanId ? T("role.ferryman") : id == VanDao.Core.World.DuelistId ? T("role.duelist")
            : T("role." + World.PersonOf(id).Def.Trade);

        /// <summary>What the player would call this person.</summary>
        public string LabelOf(string id) => World.SteleEnd == "nameless" && World.IsStonecutter(id) ? RoleOf(id) : Session.Names.CallBy(VanDao.Core.World.PlayerId, World.HolderOf(id), RoleOf(id));

        /// <summary>The same for one particular person, who may no longer be the one at that trade.</summary>
        public string PersonLabel(string person) => Session.Names.CallBy(VanDao.Core.World.PlayerId, person, RoleOf(VanDao.Core.World.PostOf(person)));

        public string TitleOf(string id)
        {
            string label = LabelOf(id), role = RoleOf(id);
            return label == role ? char.ToUpper(role[0]) + role.Substring(1) : label + ", " + role;
        }

        void TalkTo(string id)
        {
            TalkingTo = id;
            Villager v = id == VanDao.Core.World.FerrymanId || id == VanDao.Core.World.DuelistId ? null : World.PersonOf(id);
            string line;
            if (World.IsHeir(id)) line = HeirLine(id);
            else if (AfterLine(id) is string after) line = after;
            else if (id == VanDao.Core.World.FerrymanId) line = World.OnRiver ? RiverLine() : T(FerrymanLine());
            else if (id == VanDao.Core.World.DuelistId) line = T(DuelistLine());
            else if (id == VanDao.Core.World.SisterId) line = T(SisterLine());
            else
            {
                line = PathLine(id) ?? WildLine(id) ?? KinLine(id) ?? T(TalkLines.Key(v.Def.Trade, v.Memories));
                bool keepsName = v.Memories.Exists(m => v.Def.KeepsNameAfter.Contains(m.Kind));
                if (!Session.Names.Knows(VanDao.Core.World.PlayerId, id) && !(World.IsNamesake(id) && World.NamesakeEnd != "own")) line = T("talk." + v.Def.Trade + (keepsName ? ".no_name" : ".name")) + " " + line;
            }
            SetLine((World.IsHeir(id) ? null : SteleSlip(id) ?? ItemLine(id)) ?? FameGreeting(id) + HurtGreeting(id) + line);
            Open(GameScreen.Talk);
        }

        void SetLine(string line, string next = null)
        {
            topic = next;
            TalkLine = Speak(line, TalkingTo);
            TalkOptions = OptionsFor(TalkingTo);
        }

        string Speak(string line, string id)
        {
            // The player learns exactly the names that were said, and from whom.
            foreach (var (mark, who) in new[] { ("{self}", World.HolderOf(id)), ("{duelist}", VanDao.Core.World.DuelistId), ("{sibling}", VanDao.Core.World.DuelistId + ".sibling"), ("{student}", World.HolderOf(World.StudentId)), ("{lender}", World.Origin?.LenderId), ("{borrower}", World.Souls?.Borrower.Id), ("{swordelder}", World.Feud?.Who("swordelder")), ("{pillelder}", World.Feud?.Who("pillelder")), ("{flagmaker}", World.Feud?.Who("flagmaker")), ("{teaseller}", World.Insight?.TeaSeller.Id), ("{sitter}", World.Insight?.Sitter.Id), ("{beastkeeper}", World.Beasts?.Keeper.Id), ("{mender}", World.Mount?.Who(MountDef.Mender)), ("{rower}", World.Nether?.Who(NetherDef.Rower)) })
            {
                if (who == null || !line.Contains(mark)) continue;
                string name = Session.Names.Of(who).BirthName;
                line = line.Replace(mark, name);
                Session.Names.Learn(VanDao.Core.World.PlayerId, who, NameKind.Birth, name, id ?? "read", 0); // a save needs to know from where
            }
            if (PlayerName != null) line = line.Replace("{me}", PlayerName);
            if (line.Contains("{blade}")) line = line.Replace("{blade}", HouseName(Side.Blade));
            if (line.Contains("{cup}")) line = line.Replace("{cup}", HouseName(Side.Cup));
            if (World.Sect != null) line = line.Replace("{sect}", World.Sect.Name);
            if (World.Paths != null && World.TempleRenamed) line = line.Replace(World.Paths.TempleName, World.TempleName);
            return line;
        }

        /// <summary>What somebody says out loud at an event, or null.</summary>
        public string BarkFor(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.DuelistLeftForLamp: return T("bark.duelist.lamp_out");
                case EventKind.DuelistBetrayed: return T("bark.duelist.betrayed");
                case EventKind.DuelistMadePeace: return T("bark.duelist.peace");
                case EventKind.DuelistCaughtBlow: return T("bark.duelist.guard");
                case EventKind.FerrymanSpoke: case EventKind.Murmured: return Speak(T(e.Tag), null);
                case EventKind.FameMurmured: return MurmurOf(e);
                case EventKind.DuelistCalled: return T("bark.duelist." + e.Tag);
                case EventKind.LampLit when e.Tag == VanDao.Core.World.DuelistId && World.DuelistAlive: return T("bark.duelist.lamp_relit");
                default: return null;
            }
        }

        /// <summary>On a small boat everything is within reach, so the nearer one is meant.</summary>
        bool NearerToHer => World.OnRiver && World.TalkPartner != null && Vec2.Distance(World.PlayerPos, World.FerrymanAt) < 1;

        /// <summary>The prompt for the interact key, or null.</summary>
        public string InteractPrompt =>
            Screen != GameScreen.Play ? null
            : World.SoulOut ? World.Borrower == BorrowerState.Kneeling ? T("ui.soul.prompt") : null
            : World.Trance != null ? T("ui.insight.rise")
            : World.Dreaming ? DreamPrompt
            : World.AtMarket ? MarketPrompt
            : World.AtArena ? ArenaPrompt
            : World.HomeHeld != null || World.HomeWatch != null ? HomePrompt(null)
            : World.Rod != null ? AnglingPrompt
            : World.Batch != null ? World.Batch.Turns > 0 ? T("ui.prompt.lid") : null
            : World.Astride != null ? T("ui.prompt.dismount") : World.OnWild ? T("ui.prompt.jump_off") : World.Riding ? T("ui.prompt.alight")
            : World.NightOn ? World.CanRingNow ? T("ui.prompt.ring_now") : null
            : World.Leading ? T("ui.prompt.turn_back")
            : World.Reading != null ? World.ReachesStele ? T("ui.prompt.stele.cut") : null
            : World.ThingInReach != RiverThing.None && !NearerToHer ? RiverPrompt
            : World.AtGrave ? GravePrompt
            : World.CanTendLamp && World.Action == PlayerAction.None ? T("ui.prompt.lamp")
            : World.LampInNeed is int lamp && lamp >= 0 ? World.Action != PlayerAction.None ? null : T(World.TempleLamps[lamp].Lit ? "ui.prompt.steady" : "ui.prompt.relight")
            : RoadInReach ? RoadPrompt
            : DropBefore ? DropPrompt
            : SpotBefore is SpotState near ? SpotPrompt(near)
            : CrateBefore ? HaulPrompt(World.WildThing)
            : World.TalkPartner is string who ? T("ui.prompt.talk") + LabelOf(who)
            : World.CanTakeStrip ? T("ui.prompt.strip") : World.SpotInReach is SpotState spot ? SpotPrompt(spot) : World.WildThing is string thing ? WildPrompt(thing) : VeinHasChoices ? T("ui.prompt.vein_board") : World.CanSitAtVein ? T("ui.prompt.vein") : World.CanFly ? T("ui.prompt.fly") : World.CanRaiseLamp ? T("ui.prompt.raise") : null;

        public string EndBanner =>
            Screen != GameScreen.Play || EndedFor < 0.8f || Settled ? null
            : !World.PlayerAlive ? T("ui.end.lost")
            : EndedFor > 8 ? null
            : World.DuelistAlive ? T("ui.end.peace") : T("ui.end.won");
    }
}
