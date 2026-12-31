#if VANDAO_DEV
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using VanDao.Core;
using PlayerInput = VanDao.Core.PlayerInput;

namespace VanDao
{
    /// <summary>
    /// Automatic runs of the real player build, chosen on the command line. Compiled only with VANDAO_DEV.
    /// -vdcheck DIR   plays through every screen, takes screenshots, writes check.txt
    /// -vdresume DIR  a second process that loads what -vdcheck saved
    /// -vdload DIR    opens a copy of any save at DIR/check-save/slot1.json, looks round, then saves and opens it again. Also without a picture.
    /// -vdstart DIR   opens every place and screen without taking a picture, so it also runs with -batchmode -nographics
    /// -vdstory DIR   three new lives, one for each origin, each through its own story to a different end. Also without a picture.
    /// -vdbench DIR   warm-up, then timed laps of the clean and the heavy scene. -vdtime warm,lap,laps and -vdvsync 0|1 change it.
    /// </summary>
    public sealed partial class DevRun : MonoBehaviour
    {
        public GameRoot root;
        public static float FixedStep { get; private set; }

        static readonly string Mode = Array.Find(new[] { "-vdcheck", "-vdresume", "-vdbench", "-vdstart", "-vdstory", "-vdload", "-vdmenu" }, m => Arg(m) != null), Folder = Mode == null ? null : Path.GetFullPath(Arg(Mode));
        public static bool Wanted => Mode != null;
        public static string SavePath => Mode == null ? null : Path.Combine(Folder, "check-save", "slot1.json");

        static string Arg(string name)
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        readonly StringBuilder report = new StringBuilder();
        int failed;
        GameFlow Flow => root.Flow;
        World World => Flow.World;

        void Check(bool ok, string what) { report.AppendLine((ok ? "PASS  " : "FAIL  ") + what); if (!ok) failed++; }

        IEnumerator Start()
        {
            Directory.CreateDirectory(Folder);
            Application.runInBackground = true;
            Application.logMessageReceived += (message, trace, type) => { if (type != LogType.Log && type != LogType.Warning) Check(false, "Unity: " + message); };
            IEnumerator run = Mode == "-vdcheck" ? CheckRun() : Mode == "-vdresume" ? ResumeRun() : Mode == "-vdstart" ? StartRun() : Mode == "-vdstory" ? StoryRun() : Mode == "-vdload" ? LoadRun() : Mode == "-vdmenu" ? MenuRun() : BenchRun();
            // Steps inside steps are run from here too: Unity would swallow an error in one and wait for ever.
            var steps = new System.Collections.Generic.Stack<IEnumerator>();
            steps.Push(run);
            while (steps.Count > 0)
            {
                object step;
                try { if (!steps.Peek().MoveNext()) { steps.Pop(); continue; } step = steps.Peek().Current; }
                catch (Exception e) { Check(false, e.ToString()); break; }
                if (step is IEnumerator inner && !(step is CustomYieldInstruction)) { steps.Push(inner); continue; }
                yield return step;
            }
            Check(AudioListener.volume == 0, "nobody heard this run");
            report.AppendLine(failed == 0 ? "\nTất cả đạt" : "\nKhông đạt: " + failed);
            File.WriteAllText(Path.Combine(Folder, Mode.Substring(3) + ".txt"), report.ToString(), new UTF8Encoding(false));
            Application.Quit(failed == 0 ? 0 : 1);
        }

        /// <summary>From the first moment on the boat until he puts his sabre down. Null: the first answer she offers.</summary>
        IEnumerator ComeAshore(string origin)
        {
            Flow.Autopilot = Crossing;
            for (int i = 0; i < 200 && Flow.Screen != GameScreen.Talk; i++) yield return null;
            Check(Flow.Screen == GameScreen.Talk && Flow.TalkOptions.Count > 1, "somebody asks on the boat");
            if (origin == null) Flow.Press(GameAction.Choice1); else Pick("talk.ask.origin." + origin);
            yield return null;
            Flow.Press(GameAction.Interact);
            for (int i = 0; i < 3000 && World.ThingInReach != RiverThing.Shore; i++) yield return null;
            Flow.Press(GameAction.Interact);
            yield return null;
            Check(World.AtLanding && World.Origin != null && (origin == null || World.Origin.Id == origin) && Flow.Screen == GameScreen.Talk && Flow.TalkingTo == null, "ashore as " + World.Origin?.Id);
            Flow.Press(GameAction.Interact);
            Flow.Autopilot = Truce;
            for (int i = 0; i < 3000 && World.Duelist != DuelistState.Peace; i++) yield return null;
            Check(World.Duelist == DuelistState.Peace, "the landing");
        }

        bool Offers(string key) { foreach (TalkOption o in Flow.TalkOptions) if (o.Text.StartsWith(Flow.T(key).Split('{')[0])) return true; return false; }
        void Pick(string key)
        {
            foreach (TalkOption o in Flow.TalkOptions) if (o.Text.StartsWith(Flow.T(key).Split('{')[0])) { o.Pick(); return; }
            var had = new StringBuilder();
            foreach (TalkOption o in Flow.TalkOptions) had.Append(" | ").Append(o.Text);
            Check(false, "an answer: " + key + " among" + had + ", " + Flow.Screen);
        }
        IEnumerator CloseBoards() { for (int i = 0; i < 6 && Flow.Screen == GameScreen.Talk; i++) { Flow.Press(GameAction.Back); yield return null; } Check(Flow.Screen == GameScreen.Play, "back from the board, now " + Flow.Screen); }
        IEnumerator Safe() { for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null; }
        IEnumerator Ask(string who, params string[] keys)
        {
            yield return Safe();
            World.RehearseStand(World.WhereIs(who) + (who == Core.World.FerrymanId ? new Core.Vec2(0, -0.9f) : new Core.Vec2(-0.5f, -0.6f)));
            yield return Frames(3);
            yield return Tapped(Key.E);
            Check(Flow.TalkingTo == who, "talking to " + who + ", not " + Flow.TalkingTo);
            foreach (string key in keys) { Pick(key); yield return Frames(3); }
            Check(Flow.Screen == GameScreen.Talk, "an answer from " + who);
            yield return CloseBoards();
        }
        IEnumerator ToGrave()
        {
            yield return Safe();
            World.RehearseStand(World.Opening.Dock.Grave + new Core.Vec2(-0.3f, 0.5f));
            yield return Frames(3);
            Check(World.AtGrave, "beside it");
        }
        IEnumerator Walk(params Place[] way)
        {
            foreach (Place to in way)
            {
                yield return Safe();
                World.RehearseGate(to);
                yield return Frames(2);
                yield return Tapped(Key.E);
                yield return Frames(10);
                Check(World.Place == to, "on foot to " + to + ", now " + World.Place + ", " + Flow.Screen);
            }
        }

        IEnumerator StoryRun()
        {
            FixedStep = 0.05f;
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>("story keyboard");
            string[] ends = { Core.World.PastAnswered, Core.World.PastKept, Core.World.PastGiven };
            for (int life = 0; life < 3; life++)
            {
                if (life == 0) Flow.NewLife();
                Flow.Press(GameAction.Back);
                if (life > 0) { yield return null; Flow.Press(GameAction.Retry); } // from the pause page, as a player does it
                yield return null;
                Check(Flow.Screen == GameScreen.Maker, "asked who it is, on " + Flow.Screen);
                string end = ends[life], name = "Nguyễn Vạn " + new[] { "Một", "Hai", "Ba" }[life], origin = World.Opening.Origins[life].Id;
                Flow.Type(new string('\b', 30) + name);
                Flow.Press(GameAction.Interact);
                yield return null;
                Check(Flow.Screen == GameScreen.Play && World.OnRiver && Flow.PlayerName == name, "life " + (life + 1) + ", " + origin + ", to the end " + end);
                yield return ComeAshore(origin);
                if (!World.AtLanding) yield break;
                Flow.Autopilot = Still;
                yield return Frames(60);

                yield return ToGrave();
                yield return Tapped(Key.E);
                Check(World.Heard.Contains("saw_grave") && Flow.Screen == GameScreen.Talk, "looked at once");
                yield return CloseBoards();
                yield return Ask(World.Opening.Dock.BookId, "talk.ask.grave");
                yield return ToGrave();
                yield return Tapped(Key.E);
                Pick(life == 1 ? "ui.grave.do_leave" : "ui.grave.do_take");
                yield return Frames(3);
                Check(World.Heard.Contains(life == 1 ? "grave_left" : "grave_took"), "settled there");
                yield return CloseBoards();
                World.LearnOfTemple();

                // The three places, in another order and at another eye each time.
                Place knock = new[] { Place.Plain, Place.Coast, Place.Town }[life];
                yield return Walk(Place.Plain);
                foreach (Place land in life == 1 ? new[] { Place.Town, Place.Plain, Place.Coast, Place.Plain } : new[] { Place.Plain, Place.Coast, Place.Plain, Place.Town, Place.Plain })
                {
                    if (land != World.Place) yield return Walk(land);
                    foreach (string clue in new[] { "past.knock", land == Place.Coast ? "past.sea" : land == Place.Town ? "past.book" : null })
                    {
                        if (clue == null || World.Heard.Contains(clue) || clue == "past.knock" && land != knock) continue;
                        yield return Safe();
                        World.RehearsePast(clue);
                        yield return Frames(3);
                        yield return Tapped(Key.E);
                        Pick(clue == "past.knock" ? "ui.past.do_knock" : clue == "past.sea" ? "ui.past.do_sea" : "ui.past.do_book");
                        yield return Frames(3);
                        Check(World.Heard.Contains(clue) && Flow.Screen == GameScreen.Talk, clue + " in " + land + ", " + World.PastCluesFound + " of 3");
                        yield return CloseBoards();
                        Check(Flow.ErrandLine != null, "a next step after " + clue);
                    }
                }
                yield return Walk(Place.Landing);

                Check(World.PastWaits, "it waits");
                yield return ToGrave();
                yield return Frames(40);
                for (int i = 0; i < Core.World.KnocksNeeded; i++) { Check(World.Knocks == i && Flow.Screen == GameScreen.Play, "knock " + (i + 1)); yield return Tapped(Key.E); }
                Check(Flow.Screen == GameScreen.Talk && World.SitsByGrave, "an answer");
                yield return Frames(40);
                foreach (string ask in new[] { "who", "me", "why" }) { Pick("ui.past.ask_" + ask); yield return Frames(3); }
                foreach (string how in ends) Check(Offers("ui.past.do_" + how), "a way out: " + how);
                Pick("ui.past.do_" + end);
                yield return Frames(3);
                Check(World.PastHow == end && Flow.Screen == GameScreen.Talk, "ended as " + World.PastHow);
                if (end == Core.World.PastGiven)
                {
                    Pick("ui.past.do_name");
                    yield return Frames(3);
                    Check(Flow.Screen == GameScreen.Naming && Flow.Suggestions.Count == 3, "a board to write on");
                    name = "Trần Lại Gần";
                    Flow.Type(new string('\b', 30) + name);
                    yield return Frames(2);
                    Flow.Press(GameAction.Interact);
                    yield return Frames(3);
                    Check(Flow.HasOwnName && Flow.PlayerName == name, "written: " + Flow.PlayerName + ", " + Flow.NamingProblem);
                }
                yield return CloseBoards();
                yield return Frames(40);
                yield return ToGrave();
                yield return Tapped(Key.E);
                Check(Flow.Screen == GameScreen.Talk, "afterwards");
                yield return CloseBoards();
                yield return Ask(Core.World.FerrymanId, "talk.ask.past_her");
                yield return Ask(World.Opening.Dock.BookId, "talk.ask.past_fisher");
                World.TravelTo(Place.Temple);
                yield return Frames(20);
                yield return Ask(World.Paths.AbbotId, "talk.ask.matters", "talk.ask.past_abbot");
                World.TravelTo(Place.Landing);
                yield return Frames(20);

                World before = World;
                Flow.Press(GameAction.Save);
                yield return Frames(5);
                Flow.Press(GameAction.Load);
                yield return Frames(20);
                Check(World != before && World.PastHow == end && World.Origin?.Id == origin && Flow.PlayerName == name, "saved and opened again: " + World.PastHow + ", " + World.Origin?.Id + ", " + Flow.PlayerName + ", " + Flow.Message);
                yield return Frames(20);
            }
            // Here a whole talk is one page. In play it is cut into pages, which -vdmenu looks at.
            Check(root.hud.LowestTalk > 70 && root.hud.TallestTalk < 800, $"talk boxes from {root.hud.LowestTalk:0} to {root.hud.TallestTalk:0} high out of 900");
        }

        /// <summary>Only asks whether everything opens without an error. Nobody looks at the picture.</summary>
        IEnumerator StartRun()
        {
            FixedStep = 0.05f;
            Flow.NewLife();
            Flow.Press(GameAction.Back);
            yield return null;
            // Letters go in through the keyboard device, as Unikey sends them: some taken back, then the finished ones.
            Keyboard board = Keyboard.current ?? InputSystem.AddDevice<Keyboard>("start keyboard");
            yield return null;
            foreach (char c in "Nguye\bên\b\bễn Van\b\bạn D\bĐao\b\bạo") { InputSystem.QueueTextEvent(board, c); yield return null; }
            yield return null;
            Check(Flow.TypedName == "Nguyễn Vạn Đạo", "typed through the keyboard: " + Flow.TypedName);
            for (int row = 1; row < GameFlow.MakerRows; row++)
                for (int i = 0; i < 9; i++) { Flow.Turn(row, 1); yield return null; if (root.hud.MakerProblem() is string wrong) Check(false, "the maker: " + wrong); }
            Flow.Type(new string('\b', 30) + new string('M', 20));
            yield return null;
            Check(root.hud.MakerProblem() == null, "the widest name fits: " + root.hud.MakerProblem());
            Flow.Type(new string('\b', 30) + "Nguyễn Vạn Đạo");
            Flow.Press(GameAction.Interact);
            yield return null;
            World.RehearsePeace(); // nobody shuts an eye until the walk with the flags
            Check(Flow.Screen == GameScreen.Play && World.OnRiver && Flow.PlayerName == "Nguyễn Vạn Đạo", "a new life");
            yield return ComeAshore(null);
            Flow.Autopilot = Still;
            for (int i = 0; i < 60; i++) yield return null;
            // One chest opened by hand, then the bag with one of everything in it.
            SpotState chest = World.Spots.Find(s => s.Def.Id == "landing.crate");
            Flow.Autopilot = w => new PlayerInput { AimPoint = chest.Def.Position, Move = Toward(w, chest.Def.Position, 0.8f) };
            for (int i = 0; i < 1200 && World.SpotInReach != chest; i++) yield return null;
            Flow.Autopilot = Still;
            Flow.Press(GameAction.Interact);
            yield return null;
            Check(Flow.Screen == GameScreen.Talk && Flow.TalkOptions.Count == 4, "a chest opens");
            Flow.Press(GameAction.Choice1);
            Check(chest.Empty && World.Bag.Count == 5, "what was in it");
            World.RehearseBag(true);
            Flow.Press(GameAction.Inventory);
            yield return null;
            Check(Flow.Screen == GameScreen.Bag, "the bag opens");
            foreach (Item it in World.Bag.ToArray())
            {
                Flow.PointAt(it);
                yield return null;
                if (root.hud.BagProblem() is string wrong) Check(false, "the bag: " + wrong);
                if (it.Def.Slot != null && !World.IsWorn(it)) { Flow.UsePicked(); yield return null; Check(World.IsWorn(it), "put on " + it.Def.Id); }
                if (it.Def.Slot != GearSlot.Robe && it.Def.Slot != GearSlot.Head || !World.HasOwnLook(it.Def.Slot.Value)) continue;
                // The page of clothes names it, covers it and shows it again.
                Flow.Press(GameAction.SwapOutfit);
                foreach (bool shown in new[] { true, false, true })
                {
                    yield return null;
                    Check(World.ShowsGear(it.Def.Slot.Value, Flow.Session.Appearance) == shown && root.hud.BagProblem() == null, it.Def.Id + (shown ? " shows" : " is covered") + ", the page is " + root.hud.BagHeight + " tall " + root.hud.BagProblem());
                    if (shown != (Flow.Screen == GameScreen.Wardrobe && World.ShowsGear(it.Def.Slot.Value, Flow.Session.Appearance))) break;
                    Flow.Press(it.Def.Slot == GearSlot.Robe ? GameAction.Choice4 : GameAction.Choice5);
                }
                yield return null;
                Flow.Press(it.Def.Slot == GearSlot.Robe ? GameAction.Choice4 : GameAction.Choice5); // three presses covered it, the fourth shows it
                Flow.Press(GameAction.SwapOutfit);
                yield return null;
            }
            Flow.Press(GameAction.SwapOutfit);
            for (int i = 0; i < 140; i++) yield return null; // once round
            Check(Flow.Screen == GameScreen.Wardrobe && root.hud.BagProblem() == null, "the page of clothes: " + root.hud.BagProblem());
            Flow.Press(GameAction.Inventory);
            yield return null;
            // The rest of the run is about something else: back to what the chest gave.
            World.RehearseBag(false);
            World.LearnOfTemple();
            World.LearnOfVein();
            foreach (Place to in new[] { Place.Temple, Place.Landing, Place.Reeds, Place.Landing, Place.Temple })
            {
                World.TravelTo(to);
                for (int i = 0; i < 20; i++) yield return null;
                Check(World.Place == to, "reached " + to);
            }
            // Through both storms, saved in between, and one crossing by sword.
            foreach (Realm to in new[] { Realm.Foundation, Realm.Core })
            {
                if (World.Place != Place.Reeds) { World.TravelTo(Place.Landing); World.TravelTo(Place.Reeds); }
                World.Rehearse(false);
                Flow.Press(GameAction.Interact);
                Check(Flow.Screen == GameScreen.Talk, "the board at the vein");
                Flow.Press(GameAction.Choice1);
                for (int i = 0; i < 20 && Flow.Screen == GameScreen.Talk; i++)
                {
                    // A question has three answers, what comes after it two.
                    bool asked = Flow.TalkOptions.Count == 3 && World.HeartAsk != null;
                    Flow.Press(asked && !World.RehearseTruth(World.HeartAsk) ? GameAction.Choice2 : GameAction.Choice1);
                    yield return null;
                }
                Check(World.Storming, "a storm");
                Flow.Autopilot = Dodge;
                for (int i = 0; i < 6000 && World.InTrial; i++) yield return null;
                yield return null;
                Check(World.Realm == to && Flow.Screen == GameScreen.Talk, "reached " + to);
                Flow.Press(GameAction.Interact);
                Flow.Autopilot = Still;
            }
            Flow.Autopilot = w => new PlayerInput { AimPoint = w.PlayerPos + w.PlayerFacing, Press = w.Circuit == Circuit.Edge ? Command.Circuit : Command.None };
            for (int i = 0; i < 5; i++) yield return null;
            Check(World.Circuit == Circuit.Shell, "the circuit turns");
            World.Spar();
            Flow.Autopilot = Dodge;
            for (int i = 0; i < 6000 && World.InTrial; i++) yield return null;
            Check(!World.InTrial, "sparring ends");
            // Every art once against one's own shadow, so every effect is drawn and every sound is asked for.
            var used = new System.Collections.Generic.HashSet<string>();
            void Note() { foreach (GameEvent e in World.Events) if (e.Kind == EventKind.ArtReleased || e.Kind == EventKind.BraceHeld || e.Kind == EventKind.ArtStarted && e.Tag == "body.sink_mountain") used.Add(e.Kind == EventKind.BraceHeld ? "braced" : e.Tag); }
            Flow.AfterTick += Note;
            var order = new[] { Command.HiddenEdge, Command.HiddenEdge, Command.ShadowSwap, Command.ShadowSwap, Command.ThreeStars, Command.ThreeStars, Command.ThreeStars, Command.Water, Command.Reverse, Command.IceMirror, Command.Water, Command.Lightning, Command.SinkMountain, Command.BreakGate, Command.QuakeStep, Command.MendBlood,
                Command.Snare, Command.Lotus, Command.Sapling, Command.Tide, Command.Crows, Command.Slash, Command.Slash, Command.Pillar, Command.Pillar, Command.Weight, Command.Needles, Command.Bell, Command.Moon };
            int turn = 0;
            bool watered = false;
            Flow.Autopilot = w =>
            {
                if (Array.TrueForAll(ArtCatalog.Ids, used.Contains)) return new PlayerInput { AimPoint = w.ShadePos, Press = w.Action == PlayerAction.None ? Command.SinkMountain : Command.None }; // only a blow taken in the stance is left, and with so many spells between it may never fall together by itself
                var side = new Core.Vec2(w.TimeMs / 400 % 3 - 1, w.TimeMs / 700 % 3 - 1);
                if (w.TimeMs % 800 != 0) return new PlayerInput { AimPoint = w.ShadePos + side * 0.7f };
                // Twice round, then only what is still missing, and only with free hands: at a fixed beat one press can fall into the same recovery for ever.
                if (turn >= order.Length * 2)
                {
                    if (w.Action != PlayerAction.None) return new PlayerInput { AimPoint = w.ShadePos };
                    for (int k = 0; k < order.Length && (order[turn % order.Length] < ArtCatalog.First || used.Contains(ArtCatalog.Ids[order[turn % order.Length] - ArtCatalog.First])); k++) turn++;
                    if (order[turn % order.Length] == Command.Reverse && !watered) { watered = true; return new PlayerInput { AimPoint = w.ShadePos, Press = Command.Water }; } // it turns something over, so something has to lie there
                    watered = false;
                }
                return new PlayerInput { AimPoint = w.ShadePos + side * 0.7f, Press = order[turn++ % order.Length] };
            };
            int bouts = 0;
            for (int i = 0; i < 12000 && !(Array.TrueForAll(ArtCatalog.Ids, used.Contains) && used.Contains("braced")); i++)
            {
                if (!World.InTrial) { World.RehearseStand(World.Paths.Vein); World.Spar(); if (World.InTrial) bouts++; } // the last bout may have ended too far from the vein to begin another
                World.RehearseArts();
                yield return null;
            }
            Flow.AfterTick -= Note;
            Check(bouts > 0, "a second sparring begins");
            Check(Array.TrueForAll(ArtCatalog.Ids, used.Contains) && used.Contains("braced"), "arts used, missing: " + string.Join(", ", Array.FindAll(ArtCatalog.Ids, x => !used.Contains(x))) + (used.Contains("braced") ? "" : " braced"));
            Flow.Autopilot = Dodge;
            for (int i = 0; i < 6000 && World.InTrial; i++) yield return null;
            Check(!World.InTrial, "the second sparring ends");
            Flow.Autopilot = Still;
            for (int i = 0; i < 20; i++) yield return null; // nobody steps on a sword in the middle of a blow
            yield return TheLaterStorms();
            World.Rehearse(true);
            World.FlyTo(Place.Landing);
            for (int i = 0; i < 40; i++) yield return null;
            Check(World.AtLanding && World.Flew, "across on a sword");
            World.TravelTo(Place.Temple);
            int day = World.Day;
            World.ReadRules();
            World.StartWatch();
            for (int i = 0; i < 1200 && World.Watching; i++) yield return null;
            Check(!World.Watching && World.Day == day + 1, "a night at the temple");
            // The bar: every realm's skill has found a slot, and the board opens and rearranges.
            Check(Flow.SkillAt(1)?.Id == SkillBook.Circuit && Flow.SkillAt(2)?.Id == SkillBook.Core, "new skills are on the bar");
            Flow.Press(GameAction.Skills);
            yield return null;
            Flow.Press(GameAction.Choice9);
            yield return null;
            Check(Flow.Bar[8] == SkillBook.Slash, "the board of skills");
            Check(root.hud.SkillsProblem() == null, "the board fits: " + root.hud.SkillsProblem());
            Flow.Press(GameAction.Next);
            yield return null;
            Check(Flow.SpellPage && root.hud.SkillsProblem() == null, "the page of spells fits: " + root.hud.SkillsProblem());
            Flow.Press(GameAction.Prev);
            yield return null;
            Check(root.hud.LowestTalk > 70 && root.hud.LowestTalk < 300 && root.hud.TallestTalk < 800, $"talk boxes from {root.hud.LowestTalk:0} to {root.hud.TallestTalk:0} high out of 900");
            Check(root.hud.BarProblem() == null, "the bar fits: " + root.hud.BarProblem());
            Flow.Press(GameAction.Skills);
            yield return null;
            Flow.Press(GameAction.Save);
            Flow.Press(GameAction.Load);
            for (int i = 0; i < 20; i++) yield return null;
            Check(World.Place == Place.Temple && World.Day == day + 1 && World.Realm == Realm.Core, "saved and loaded there");
            World.RehearsePeace(); // what came out of the save knows nothing of it
            // Up the mountain: every place is laid out, every board opens, and what lives there is met once.
            World.TravelTo(Place.Landing);
            for (int i = 0; i < 5; i++) yield return null;
            World.RehearseWilds();
            foreach (Place to in new[] { Place.Forest, Place.Slope, Place.Cave, Place.Slope, Place.Rift })
            {
                World.RehearseGate(to);
                yield return null;
                Check(World.WildThing == "gate." + to, "a gate to " + to);
                Flow.Press(GameAction.Interact);
                for (int i = 0; i < 10; i++) yield return null;
                Check(World.Place == to, "on foot to " + to);
                if (to == Place.Cave) yield return LivedIn();
                foreach (string thing in new System.Collections.Generic.List<string>(World.Map(to).Points.Keys))
                {
                    World.RehearseStand(World.Map(to).Points[thing]);
                    for (int i = 0; i < 6; i++) yield return null;
                    if (thing == "lair" && World.Slain.ContainsKey(to)) continue;
                    if (thing == "lair")
                    {
                        Check(World.Hunted, "something lives in " + to);
                        Flow.Autopilot = Dodge;
                        for (int i = 0; i < 6000 && World.InTrial; i++) { World.RehearseHealth(); yield return null; }
                        Check(World.Place == to && !World.InTrial, "beaten in " + to);
                        Flow.Autopilot = Still;
                        for (int i = 0; i < 30; i++) yield return null;
                        continue;
                    }
                    Check(World.WildThing == thing, thing + " is in reach in " + to);
                    Flow.Press(GameAction.Interact);
                    yield return null;
                    Check(Flow.Screen == GameScreen.Talk, "the board of " + thing);
                    if (thing == "heart") break;
                    Flow.Press(GameAction.Back);
                    yield return null;
                    if (thing != "seat" || World.Retreats > 0) continue;
                    // Ten years behind the door, then the boards that tell what they did.
                    Flow.Press(GameAction.Interact);
                    void Answer(string key) { foreach (TalkOption o in Flow.TalkOptions) if (o.Text.StartsWith(Flow.T(key).Split('{')[0])) { o.Pick(); return; } Check(false, "an answer: " + key); }
                    Answer("ui.seat.seclude");
                    yield return null;
                    Check(Flow.TalkOptions.Count > 1, "the board before the door closes");
                    if (Flow.TalkOptions.Count > 2) Flow.TalkOptions[1].Pick();
                    yield return null;
                    Answer("ui.seclude.shut");
                    for (int i = 0; i < 6; i++) yield return null;
                    Check(World.Retreats == 1 && Flow.Screen == GameScreen.Talk, "the door opens again");
                    Flow.Press(GameAction.Back);
                    yield return null;
                }
            }
            Flow.Press(GameAction.Choice1);
            Check(World.InTrial, "the rift answers");
            Flow.Autopilot = Dodge;
            for (int i = 0; i < 6000 && World.InTrial; i++) { World.RehearseHealth(); yield return null; }
            for (int i = 0; i < 5; i++) yield return null;
            Check(World.RiftGiftWaits && Flow.Screen == GameScreen.Talk, "the rift gives");
            // The old pier: every board, every one of his moves on screen once, and his knee on the stone.
            Flow.Press(GameAction.Choice1);
            yield return null;
            if (Flow.Screen == GameScreen.Talk) Flow.Press(GameAction.Back);
            Flow.Autopilot = Still;
            for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
            Check(Flow.Screen == GameScreen.Play && World.IsSafePoint, "free to leave the rift");
            var walked = new System.Collections.Generic.HashSet<Place>();
            foreach (Place to in new[] { Place.Slope, Place.Plain, Place.Coast, Place.Plain, Place.Town, Place.Plain, Place.Landing, Place.Pier })
            {
                World.RehearseGate(to);
                yield return null;
                if (!walked.Contains(to)) DrawnApart(to);
                float last = Time.realtimeSinceStartup, longest = 0;
                Flow.Press(GameAction.Interact);
                for (int i = 0; i < 10; i++) { yield return null; float now = Time.realtimeSinceStartup; longest = Mathf.Max(longest, now - last); last = now; }
                report.AppendLine($"      through the gate to {to}, {(walked.Contains(to) ? "again" : "the first time")}: the longest frame took {longest * 1000:0} ms");
                Check(World.Place == to, "on foot to " + to + ", from " + World.Place + ", " + Flow.Screen);
                if (World.Place != to) yield break;
                if (to != Place.Plain && to != Place.Coast && to != Place.Town || !walked.Add(to)) continue;
                // Every landmark once, every board that opens there, one beast, and the map over all of it.
                foreach (LandmarkDef l in World.Land.Def.Landmarks)
                {
                    World.RehearseStand(World.LandMap.Ground.Points[l.Id]);
                    for (int i = 0; i < 10; i++) yield return null;
                    Check(World.HasSeen(l.Id), "found " + l.Id);
                    Flow.Press(GameAction.Interact);
                    yield return null;
                    if (Flow.Screen == GameScreen.Talk) Flow.Press(GameAction.Back);
                    yield return null;
                    if (l.Id == "roof") yield return LookAtMap();
                }
                if (to == Place.Town)
                {
                    // No beasts there. One look at the night with the watch out, from under the eaves where nobody asks.
                    yield return WhereTheGroundListens();
                    yield return UnderTheCellar();
                    yield return AtTheWater();
                    yield return AtTheBoard();
                    yield return InTheTent();
                    World.RehearseStand(World.LandMap.Ground.Points[TownDef.Inn]);
                    World.WaitHour(TownHour.Night);
                    for (int i = 0; i < 60; i++) yield return null;
                    Check(World.CurfewOn && World.Watch.Count == World.Town.Watchmen, "the watch is out");
                    yield return AlongTheVein();
                    yield return AtTheFurnace();
                    yield return HuntTheGreat(false);
                    yield return WhereSomebodySat();
                    yield return WithTheYoung();
                    yield return LookAtMap();
                    yield return LookInTheBook();
                    continue;
                }
                if (to == Place.Coast) World.WaitTide(TidePhase.High); // every sheet of water once
                for (int i = 0; i < 10; i++) yield return null;
                if (to == Place.Coast) World.WaitTide(TidePhase.Low);
                int awake = 0;
                while (World.IsLairAsleep(awake) || World.IsLairEmpty(awake)) awake++;
                World.RehearseStand(World.LandMap.Lairs[awake].at + new Core.Vec2(1.5f, 0));
                for (int i = 0; i < 10; i++) yield return null;
                Check(World.Hunted, "a beast in " + to);
                Flow.Autopilot = Dodge;
                for (int i = 0; i < 6000 && World.InTrial; i++) { World.RehearseHealth(); yield return null; }
                Check(World.InLand && !World.InTrial, "beaten in " + to);
                Flow.Autopilot = Still;
                for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
                yield return AlongTheVein();
                yield return AtTheFurnace();
                if (to == Place.Plain) yield return BesideTheCart();
                if (to == Place.Plain) yield return AmongTheFlags();
                yield return HuntTheGreat(to == Place.Plain);
                if (to == Place.Plain) yield return AmongTheIslands();
                if (to == Place.Plain) yield return OnTheMountain();
                if (to == Place.Plain) yield return OnTheFarBank();
                if (to == Place.Plain) yield return OnThePillows();
                if (to == Place.Plain) yield return MetOnTheRoad();
                if (to == Place.Plain) yield return OthersOnTheWay();
                yield return WhereTheGroundListens();
                yield return NamesOnTheStone();
                yield return OnTheStage();
                yield return AtTheWater();
                yield return AtTheBoard();
                yield return InTheTent();
                yield return OutOfTheBody();
                yield return WhereSomebodySat();
                yield return WithTheYoung();
                yield return LookAtMap();
                yield return LookInTheBook();
            }
            foreach (string thing in new[] { "stele", "seal_2" })
            {
                World.RehearseStand(World.Map(Place.Pier).Points[thing]);
                for (int i = 0; i < 6; i++) yield return null;
                Check(World.WildThing == thing, thing + " is in reach");
                Flow.Press(GameAction.Interact);
                yield return null;
                Check(Flow.Screen == GameScreen.Talk, "the board of " + thing);
                Flow.Press(GameAction.Back);
                yield return null;
            }
            World.RehearseStand(World.Pier.Stand + new Core.Vec2(0, -1.4f));
            for (int i = 0; i < 6; i++) yield return null;
            Check(World.Hunted && World.FightsWarden, "he wakes");
            foreach (WardenMove m in System.Enum.GetValues(typeof(WardenMove)))
            {
                if (m == WardenMove.None) continue;
                World.RehearseHealth();
                World.RehearseStand(World.ShadePos + new Core.Vec2(World.ShadePos.X > 9 ? -1.8f : 1.8f, World.ShadePos.Y > 4 ? -0.6f : 0.6f));
                World.RehearseMove(m);
                for (int i = 0; i < 1200 && World.Shade == ShadePhase.Telegraph; i++) { World.RehearseHealth(); yield return null; }
                for (int i = 0; i < 20; i++) yield return null;
            }
            World.RehearseWarden(1);
            Flow.Autopilot = Dodge;
            for (int i = 0; i < 6000 && World.InTrial; i++) { World.RehearseHealth(); yield return null; }
            for (int i = 0; i < 5; i++) yield return null;
            Check(World.Warden == WardenState.Kneeling && Flow.Screen == GameScreen.Talk, "on his knee");
        }

        // ---- helpers ----

        /// <summary>A repeatable fight: depends only on the world clock.</summary>
        static PlayerInput Fight(World w)
        {
            long t = w.TimeMs;
            float gap = Core.Vec2.Distance(w.PlayerPos, w.DuelistPos);
            Command c = t % 2800 == 300 ? Command.Skill : t % 1700 == 900 ? Command.Dash : t % 1400 == 700 && gap < 1.6f ? Command.Slash : Command.None;
            Core.Vec2 to = (w.DuelistPos - w.PlayerPos).NormalizedOr(Core.Vec2.Zero);
            return new PlayerInput { AimPoint = w.DuelistPos, Press = c, Move = gap > 2.4f ? to : new Core.Vec2(-to.Y, to.X) * 0.8f };
        }

        /// <summary>The board of the furnace, one batch tended to the end, and what came of it swallowed.</summary>
        IEnumerator Tapped(Key key)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key)); yield return null; yield return null;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return null; yield return null;
        }

        /// <summary>Every bed of the land at its own hour, by the key.</summary>
        IEnumerator EveryHerb()
        {
            Place land = World.Place;
            World.RehearseLairs();
            for (int bed = 0; bed < World.HerbsOf(land).Beds.Count; bed++)
            {
                HerbDef herb = World.HerbsOf(land).Beds[bed].herb;
                string what = herb.Id + " (bed " + bed + ") in " + land;
                for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
                World.RehearseBed(bed);
                for (int day = 0; day < 40 && World.GreatIsHome && Core.Vec2.Distance(World.GreatDen(land), World.PlayerPos) <= World.Greats.NearAt; day++) { World.RehearseDays(1); World.RehearseBed(bed); } // the great one of this land sleeps beside it, and moves on in a few days
                yield return null;
                if (herb.Need == HerbNeed.Gaze) yield return Tapped(Key.V);
                int had = World.CountHerb(herb.Id);
                Check(World.BedHere == bed && World.StateOfBed(bed) == BedState.Open, what + " is open and in reach: " + World.StateOfBed(bed) + ", " + World.WildThing + ", " + World.RehearseWhyBusy() + (World.Hunted ? " by " + (World.Fought?.Def.Id ?? "a beast of a lair") : ""));
                yield return Tapped(Key.E);
                Check(World.CountHerb(herb.Id) == had + 1 && World.StateOfBed(bed) == BedState.Picked, "E picks " + what + ": " + Flow.Message);
                if (World.Gazing) yield return Tapped(Key.V);
            }
        }

        /// <summary>The seven pills, shared out over the three furnaces. The first of each fire goes over the board and by the real keys to the third turn, the others come out after one.</summary>
        static readonly string[][] Batches = { new[] { "pill.mend", "pill.fury" }, new[] { "pill.tide", "pill.hush" }, new[] { "pill.origin", "pill.barrier", "pill.form" } };

        IEnumerator AtTheFurnace()
        {
            Place land = World.Place;
            Keyboard board = Keyboard.current;
            bool Choose(string text) { foreach (TalkOption o in Flow.TalkOptions) if (o.Text.StartsWith(text)) { o.Pick(); return true; } Check(false, "an answer at the furnace in " + land + ": " + text); return false; }
            IEnumerator Close() { for (int i = 0; i < 6 && Flow.Screen == GameScreen.Talk; i++) { Flow.Press(GameAction.Back); yield return null; } }

            yield return EveryHerb();
            int visit = World.MarksRead;
            foreach (string id in Batches[Mathf.Min(visit, 2)])
            {
                PillDef def = World.Alchemy.Pill(id);
                bool first = id == Batches[Mathf.Min(visit, 2)][0];
                string what = id + " in " + land;
                for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
                World.RehearseFurnace();
                for (int i = 0; i < 10; i++) yield return null;
                Check(World.WildThing == "furnace", "the furnace is in reach in " + land + ", not " + World.WildThing);
                if (first)
                {
                    yield return Tapped(Key.E);
                    Check(Flow.Screen == GameScreen.Talk, "the board of the furnace");
                    Choose(Flow.T("ui.furnace.marks"));
                    yield return null;
                    yield return Close();
                    Check(World.MarksRead == visit + 1, "the marks in " + land);
                    yield return Tapped(Key.E);
                    if (Choose(Flow.T("ui.furnace.brew"))) { yield return null; if (Choose(Flow.NameOf(World.Goods.Find(def.First)))) { yield return null; Choose(Flow.NameOf(World.Goods.Find(def.Second))); } }
                    Check(World.Batch != null && Flow.Screen == GameScreen.Play, "a fire from the board for " + what);
                }
                else Check(World.BeginBrew(def.First, def.Second), "a fire for " + what);

                Flow.Autopilot = null; // F is the real key from here on
                bool held = false;
                int turns = 0;
                for (int i = 0; i < 12000 && World.Batch != null; i++)
                {
                    Brewing b = World.Batch;
                    turns = b.Turns;
                    bool wanted = b.Heat + b.Speed * 0.15f < b.Center, open = !first && b.Turns > 0;
                    if (open) { InputSystem.QueueStateEvent(board, new KeyboardState(Key.E)); held = false; }
                    else if (wanted != held) { InputSystem.QueueStateEvent(board, wanted ? new KeyboardState(Key.F) : new KeyboardState()); held = wanted; }
                    if (Flow.Screen != GameScreen.Play) { Check(false, "the fire is interrupted by " + Flow.Screen); break; }
                    yield return null;
                }
                InputSystem.QueueStateEvent(board, new KeyboardState());
                Flow.Autopilot = Still;
                yield return null;
                yield return null;
                Item pill = World.Bag.Find(i => i.Def.Id == id && i.Turns > 0);
                Check(World.Batch == null && pill != null && pill.Turns == (first ? 3 : 1), "F and E make " + what + ": " + (pill == null ? "nothing after " + turns + " turns" : pill.Turns + " turns") + ", " + Flow.Message);
                if (pill == null) continue;

                for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
                bool younger = def.Ward || def.Practice > 0;
                if (younger) World.RehearseYounger(true);
                Flow.Press(GameAction.Inventory);
                yield return null;
                Flow.PointAt(pill);
                yield return null;
                yield return null;
                string why = World.WhyNotSwallow(pill);
                Flow.Press(GameAction.Interact);
                yield return null;
                yield return null;
                Check(!World.Bag.Contains(pill), "taking " + what + ": " + (why ?? "taken") + ", " + Flow.Message);
                Check(!def.Ward || World.HasPill, "it stands before the next storm");
                Check(def.Practice == 0 || World.Progress > 0, "it adds to the practice");
                Flow.Press(GameAction.Back);
                for (int i = 0; i < 20; i++) yield return null;
                if (younger) World.RehearseYounger(false);
                Check(Flow.Screen == GameScreen.Play && (def.LastMs == 0 || World.ActivePill == def), id + " is at work: " + Flow.PillLine);
            }
        }

        static PlayerInput Beside(World w)
        {
            Core.Vec2 to = w.CartPos + new Core.Vec2(0, -1.6f) - w.PlayerPos;
            return new PlayerInput { AimPoint = w.CartPos, Move = to.Length > 0.6f ? to.NormalizedOr(Core.Vec2.Zero) : Core.Vec2.Zero };
        }
        /// <summary>A tree in the way is no reason to miss the rest of the trip.</summary>
        void KeepUp() { if (Core.Vec2.Distance(World.PlayerPos, World.CartPos) > 6) World.RehearseStand(World.CartPos + new Core.Vec2(0, -1.6f)); }

        /// <summary>The great beast of this land: its signs, the map, every blow, its trick, and one of the two ends.</summary>
        IEnumerator HuntTheGreat(bool slay)
        {
            GreatState beast = World.GreatHere;
            string id = beast.Def.Id;
            yield return Safe();
            Flow.Autopilot = Still;
            int marks = World.GreatTraces(World.Place).Count;
            for (int i = 0; i < marks; i++)
            {
                World.RehearseTrace(i);
                yield return Frames(3);
                yield return Safe();
                yield return Tapped(Key.E);
                Check(World.TracesRead(World.Place) == i + 1, "sign " + (i + 1) + " of the " + id + ": " + Flow.Message);
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            }
            yield return LookAtMap();
            Check(World.KnowsDen(World.Place), "they lead to where it lies");

            World.RehearseHealth();
            World.RehearseGreat(5);
            yield return Frames(20); // it is seen lying there before it gets up
            if (World.Shade == ShadePhase.Idle) World.RehearseGreat(1.5f);
            for (int i = 0; i < 600 && World.Shade == ShadePhase.Idle; i++) yield return null;
            yield return Frames(3);
            Check(World.FightsGreat && Flow.TrialLine != null, "the " + id + " gets up");
            foreach (GreatBlow b in beast.Def.Blows)
            {
                for (int i = 0; i < 600 && World.Shade != ShadePhase.Chase; i++) { World.RehearseHealth(); yield return null; }
                World.RehearseBlow(b.Id);
                yield return null;
                Check(World.Shade == ShadePhase.Telegraph && World.GreatBlow == b, "raises for " + b.Id);
                for (int i = 0; i < 600 && World.Shade == ShadePhase.Telegraph; i++) { World.RehearseHealth(); yield return null; }
            }
            for (int i = 0; i < 600 && World.Shade != ShadePhase.Chase; i++) { World.RehearseHealth(); yield return null; }
            World.RehearseTrick();
            bool tricked = false;
            for (int i = 0; i < 300; i++) { tricked |= World.GreatHidden || World.Images.Count > 0 || World.GreatStranded; World.RehearseHealth(); yield return null; }
            if (!tricked) Debug.Log("[start] the " + id + " had no room for its trick here");
            World.RehearseWound(1);
            Flow.Autopilot = CloseIn;
            for (int i = 0; i < 3600 && World.Hunted; i++) { World.RehearseHealth(); yield return null; }
            Flow.Autopilot = Still;
            yield return Frames(3);
            Check(beast.Phase == GreatPhase.Down && Flow.Screen == GameScreen.Talk, "it is beaten: " + beast.Phase + ", " + Flow.Screen);
            Pick("ui.great." + id + (slay ? ".do_end" : ".do_spare"));
            yield return Frames(3);
            Check(beast.Phase == (slay ? GreatPhase.Slain : GreatPhase.Friend) && World.Bag.Exists(x => x.Def.Id == beast.Def.PrizeId) == slay, "settled: " + beast.Phase);
            yield return CloseBoards();
            yield return Frames(60);
        }

        static PlayerInput CloseIn(World w) => new PlayerInput
        {
            AimPoint = w.ShadePos,
            Move = Core.Vec2.Distance(w.ShadePos, w.PlayerPos) > 1.2f ? (w.ShadePos - w.PlayerPos).NormalizedOr(Core.Vec2.Zero) : Core.Vec2.Zero,
            Press = w.Action == PlayerAction.None && Core.Vec2.Distance(w.ShadePos, w.PlayerPos) < w.Tuning.SlashRange ? Command.Slash : Command.None
        };

        /// <summary>The three who came with the flags, one array of each house broken from inside, and one held against whoever comes to pull it up.</summary>
        IEnumerator AmongTheFlags()
        {
            yield return Safe();
            World.RehearseFeud();
            yield return Frames(10);
            foreach (string trade in FeudDef.Trades)
            {
                string who = World.Feud.Who(trade);
                World.RehearseStand(World.PersonOf(who).Position + new Core.Vec2(0.7f, 0));
                yield return Frames(20);
                yield return Safe();
                Flow.Press(GameAction.Interact);
                yield return null;
                Check(Flow.TalkingTo == who, "somebody to talk to: " + trade);
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            }
            yield return LookAtMap();
            yield return LookInTheBook();
            foreach (Side side in new[] { Side.Blade, Side.Cup })
            {
                World.RehearseHealth();
                int eye = World.RehearseArray(side), broken = World.BrokenOf(side);
                Core.Vec2 hub = World.VeinOf(World.Place).Eyes[eye];
                World.RehearseStand(hub);
                Flow.Autopilot = Still;
                for (int i = 0; i < 900 && World.Phase != ArrayPhase.Fighting; i++) yield return null;
                Check(World.Phase == ArrayPhase.Fighting && World.InTrial, "the flags of " + side + " wake: " + World.Phase);
                Flow.Autopilot = CutFlags;
                for (int i = 0; i < 9000 && World.ArrayOn; i++) { World.RehearseHealth(); yield return null; }
                Flow.Autopilot = Still;
                Check(World.BrokenOf(side) == broken + 1 && World.FlagsAt(World.Place, eye) == Side.None, "the flags of " + side + " fall after " + World.ArrayMs);
                yield return Frames(60);
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            }
            World.RehearseHold();
            yield return Frames(3);
            Check(World.Phase == ArrayPhase.Holding, "standing by one's own flags: " + World.Phase);
            Flow.Autopilot = Still;
            for (int i = 0; i < 9000 && World.ArrayOn; i++) { World.RehearseHealth(); yield return null; }
            Check(!World.ArrayOn && World.Phase != ArrayPhase.Holding, "it is over one way or the other");
            yield return Frames(60);
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            World.RehearsePeace();
            World.RehearseHealth();
        }

        /// <summary>Out by the key, everybody who is lost here brought home, a stranger cut off the body, and on the plain the one who wears it.</summary>
        IEnumerator OutOfTheBody()
        {
            yield return Safe();
            World.RehearseSoul();
            World.RehearseHealth();
            Flow.Autopilot = Still;
            foreach (LostDef l in World.Souls.Lost)
            {
                if (l.Land != World.Place || World.IsHelped(l)) continue;
                for (int go = 0; go < 6 && !World.IsHelped(l); go++) // whoever is hurt or runs dry goes home and starts again
                {
                    World.RehearseLairs(); // the days before this may have filled them again
                    yield return Safe();
                    World.RehearseSoul();
                    World.RehearseStand(World.SpotsOf(l)[0] + new Core.Vec2(0.8f, 0));
                    yield return Frames(4);
                    if (!World.SoulOut) yield return Tapped(Key.H);
                    if (!World.SoulOut) { Debug.Log("[RUN] stayed in: " + World.WhyNotLeave + ", " + World.RehearseWhyBusy() + ", at " + World.PlayerPos); continue; }
                    Flow.Autopilot = w => ForTheLost(w, l);
                    for (int i = 0; i < 6000 && World.SoulOut && !World.IsHelped(l) && Flow.Screen == GameScreen.Play; i++) yield return null;
                    Flow.Autopilot = Still;
                    if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
                    if (World.SoulOut) { Flow.Press(GameAction.Soul); for (int i = 0; i < 300 && World.SoulOut; i++) yield return null; }
                }
                Check(World.IsHelped(l), "brought home: " + l.Id);
            }
            if (!World.AtPlain || World.BorrowEnd != null) yield break;
            World.RehearseBorrower();
            for (int go = 0; go < 4 && World.BorrowEnd == null; go++)
            {
                yield return Safe();
                World.RehearseSoul();
                World.RehearseStand(World.CampAt + new Core.Vec2(-6, -1));
                yield return Frames(4);
                if (!World.SoulOut) yield return Tapped(Key.H);
                Flow.Autopilot = AgainstTheBorrower;
                for (int i = 0; i < 9000 && World.SoulOut && Flow.Screen == GameScreen.Play; i++) yield return null;
                Flow.Autopilot = Still;
                if (World.Borrower == BorrowerState.Kneeling) { Flow.Press(GameAction.Choice1); yield return null; }
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
                yield return Frames(30);
            }
            Check(World.BorrowEnd != null && !World.SoulOut, "the coat is back: " + World.BorrowEnd);
            World.RehearseHealth();
        }

        /// <summary>What a wide land is made of, drawn one after another before going in, to see which part takes the time. The frame at the gate is then only the scenery.</summary>
        void DrawnApart(Place land)
        {
            if (land != Place.Plain && land != Place.Coast && land != Place.Town) return;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            string said = "";
            void Part(string name, Action draw) { long from = clock.ElapsedMilliseconds; draw(); said += $", {name} {clock.ElapsedMilliseconds - from}"; }
            Part("ground and veins", () => World.VeinOf(land));
            Part("herbs", () => World.HerbsOf(land));
            if (land == Place.Plain) Part("camps and wind", () => { _ = World.CampAt; _ = World.UpdraftAt; foreach (string t in FeudDef.Trades) World.FeudCamp(t); });
            if (land == Place.Plain) Part("cart route", () => _ = World.RouteLength);
            Part("great beast", () => World.GreatMapOf(land));
            if (World.Insight != null) Part("insight", () => World.InsightSpot(land, World.Insight.Places.Find(p => p.Land == land).Id));
            report.AppendLine($"      drawing {land} took {clock.ElapsedMilliseconds} ms" + said);
        }

        /// <summary>The young beast of this land is won over by hands that see it as the player does. Then it eats, goes where it is sent, and on the plain the yard gets a visit.</summary>
        IEnumerator WithTheYoung()
        {
            if (World.Beasts == null || !World.InLand || !World.OverVein) yield break;
            CompanionDef kind = World.Beasts.Kinds.Find(k => k.Bond != BondKind.Story && k.Land == World.Place);
            if (World.CompanionOf(kind.Id) == null)
            {
                if (World.InTown) World.WaitHour(TownHour.Night);
                for (int go = 0; go < 3 && World.CompanionOf(kind.Id) == null; go++)
                {
                    yield return Safe();
                    World.RehearseHealth();
                    World.RehearseNoShy();
                    World.RehearseStand(World.BeastSpot(World.Place, kind.Id) + new Core.Vec2(-4, 0));
                    yield return Frames(6);
                    if (World.Wild == null) { Debug.Log("[RUN] nothing small about in " + World.Place); break; }
                    var crumbs = new System.Collections.Generic.Queue<Core.Vec2>();
                    Flow.Autopilot = w =>
                    {
                        Wildling b = w.Wild;
                        if (b == null) return Still(w);
                        Core.Vec2 to = Core.Vec2.Zero;
                        if (b.Def.Bond == BondKind.Creep) to = b.Mood == WildMood.Calm ? b.Position - w.PlayerPos : Core.Vec2.Zero;
                        else if (!b.Engaged) to = b.Position - w.PlayerPos;
                        else if (b.Def.Bond == BondKind.Catch) to = b.Thrown ? b.Mark - w.PlayerPos : Core.Vec2.Zero;
                        else
                        {
                            crumbs.Enqueue(b.Position);
                            while (crumbs.Count > 1 && Core.Vec2.Distance(crumbs.Peek(), w.PlayerPos) < 0.3f) crumbs.Dequeue();
                            if (Core.Vec2.Distance(b.Position, w.PlayerPos) > 3.2f) to = crumbs.Peek() - w.PlayerPos;
                        }
                        return new PlayerInput { AimPoint = b.Position, Move = to.Length < 0.15f ? Core.Vec2.Zero : to.NormalizedOr(Core.Vec2.Zero) };
                    };
                    for (int i = 0; i < 6000 && World.CompanionOf(kind.Id) == null && !World.IsShy(kind.Id); i++) yield return null;
                    Flow.Autopilot = Still;
                    yield return Frames(2);
                    if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
                }
                if (World.CompanionOf(kind.Id) == null) Debug.Log("[RUN] it would not come along: " + kind.Id);
            }
            // Every age and every pose of it once, whether or not it came by itself.
            foreach (int growth in new[] { 0, World.Beasts.Grow[0], World.Beasts.Grow[1] })
            {
                World.RehearseCompanion(kind.Id, growth);
                foreach (AllyAct act in new[] { AllyAct.Point, AllyAct.Dive, AllyAct.Splash, AllyAct.Taunt, AllyAct.Bark }) { World.RehearseAlly(act); yield return Frames(3); }
                Check(World.AllyHere, "it walks along: " + kind.Id);
            }
            World.RehearseAlly(AllyAct.Follow);
            yield return Safe();
            // The order to it has a row of its own on the board of skills only now.
            Flow.Press(GameAction.Skills);
            yield return Frames(2);
            Check(World.Companions.Count > 0 && root.hud.SkillsProblem() == null, "the board fits with the order to a beast: " + root.hud.SkillsProblem());
            Flow.Press(GameAction.Skills);
            yield return null;
            Flow.Press(GameAction.Beast);
            yield return null;
            if (World.CanTendBeasts) Check(Flow.Screen == GameScreen.Talk, "the board of " + kind.Id);
            yield return CloseBoards();
            yield return KinHere();
            if (!World.AtPlain) yield break;
            World.RehearseStand(World.BeastSpot(Place.Plain, CompanionsDef.Hut) + new Core.Vec2(0, -1.5f));
            yield return Frames(10);
        }

        /// <summary>What lives here without a story, a cub out of the old ones, and what keeps something: seen, fought, and what it kept is taken.</summary>
        IEnumerator FaunaHere()
        {
            yield return Safe();
            World.RehearseHealth();
            Flow.Autopilot = Still;
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (Critter c in World.Critters.ToArray())
            {
                if (World.AtSky || c.Def.Fierce || !seen.Add(c.Def.Id)) continue;
                World.RehearseStand(c.Position + new Core.Vec2(-2, 0));
                for (int i = 0; i < 40; i++) { World.RehearseHealth(); yield return null; }
            }
            Debug.Log("[RUN] living in " + World.Place + ": " + string.Join(", ", seen));
            CompanionDef rare = World.Beasts.Kinds.Find(k => k.Rare && k.Land == World.Place && World.CompanionOf(k.Id) == null);
            if (rare != null && !World.AtSky)
            {
                yield return Safe();
                World.RehearseRare(rare.Id, false);
                World.RehearseStand(World.BeastSpot(World.Place, rare.Id) + new Core.Vec2(-3, 0));
                yield return Frames(60);
                Check(World.Wild != null && World.Wild.Def == rare, "a cub is here: " + rare.Id);
                yield return CloseBoards();
            }
            if (World.SphinxHere)
            {
                yield return Safe();
                World.RehearseSphinx();
                yield return Frames(40);
                yield return Tapped(Key.E);
                yield return Frames(4);
                Check(Flow.Screen == GameScreen.Talk && Flow.TalkOptions.Count == 2, "somebody asks: " + Flow.Message);
                if (Flow.TalkOptions.Count == 2) Flow.TalkOptions[0].Pick();
                for (int i = 0; i < World.Fauna.RiddlesAsked && Flow.TalkOptions.Count == 4; i++) { yield return Frames(20); Flow.TalkOptions[World.RiddleSeat].Pick(); }
                Check(World.SphinxOwes && Flow.TalkOptions.Count == 3, "three right answers");
                if (World.SphinxOwes) Flow.TalkOptions[0].Pick();
                yield return Frames(20);
                Debug.Log("[RUN] it said: " + Flow.TalkLine);
                yield return CloseBoards();
            }
            GreatState keeper = World.KeeperHere;
            if (keeper == null || keeper.Phase != GreatPhase.Abroad) yield break;
            string id = keeper.Def.Id;
            World.RehearseHealth();
            World.RehearseKeeper(5);
            yield return Frames(20);
            if (World.Shade == ShadePhase.Idle) World.RehearseKeeper(1.5f);
            for (int i = 0; i < 600 && World.Shade == ShadePhase.Idle; i++) yield return null;
            yield return Frames(3);
            Check(World.FightsGreat && World.Fought == keeper && Flow.TrialLine != null, "the " + id + " gets up");
            if (!World.FightsGreat) yield break;
            foreach (GreatBlow b in keeper.Def.Blows)
            {
                for (int i = 0; i < 600 && World.Shade != ShadePhase.Chase; i++) { World.RehearseHealth(); yield return null; }
                World.RehearseBlow(b.Id);
                yield return null;
                Check(World.Shade == ShadePhase.Telegraph && World.GreatBlow == b, "raises for " + b.Id);
                for (int i = 0; i < 600 && World.Shade == ShadePhase.Telegraph; i++) { World.RehearseHealth(); yield return null; }
            }
            for (int i = 0; i < 600 && World.Shade != ShadePhase.Chase; i++) { World.RehearseHealth(); yield return null; }
            World.RehearseTrick();
            for (int i = 0; i < 260; i++) { World.RehearseHealth(); yield return null; }
            World.RehearseWound(1);
            Flow.Autopilot = CloseIn;
            for (int i = 0; i < 3600 && World.Hunted; i++) { World.RehearseHealth(); yield return null; }
            Flow.Autopilot = Still;
            yield return Safe();
            Check(keeper.Phase == GreatPhase.Down, "it is beaten: " + id + " " + keeper.Phase);
            yield return CloseBoards();
            World.RehearseStand(World.FortuneAt + new Core.Vec2(0.3f, -0.4f));
            yield return Frames(4);
            yield return Tapped(Key.E);
            yield return Frames(4);
            Check(keeper.Phase == GreatPhase.Slain && Flow.Screen == GameScreen.Talk, "what the " + id + " kept is taken: " + Flow.Message);
            yield return CloseBoards();
        }

        /// <summary>The later kinds of this land play for a while with somebody who answers as well as they can. On the plain every steed is ridden, and a beast sits under its own storm.</summary>
        IEnumerator KinHere()
        {
            foreach (CompanionDef kind in World.Beasts.Kinds)
            {
                if (!kind.IsLater || kind.Roams || kind.Land != World.Place || World.CompanionOf(kind.Id) != null) continue;
                yield return Safe();
                World.RehearseHealth();
                World.RehearseNoShy();
                if (World.InTown) World.WaitHour(TownHour.Day);
                Core.Vec2 home = World.BeastSpot(World.Place, kind.Id);
                if (World.AtSky) { Flow.Press(GameAction.Ride); yield return Frames(4); Check(World.Riding, "up to swim with it: " + Flow.Message); if (!World.Riding) continue; }
                else World.RehearseStand(home + new Core.Vec2(-1.6f, 0));
                yield return Frames(6);
                Debug.Log("[RUN] " + kind.Id + " is " + (World.Wild == null ? "not about" : World.Wild.Def.Id == kind.Id ? "here" : "behind " + World.Wild.Def.Id));
                Flow.Autopilot = w =>
                {
                    Wildling b = w.Wild;
                    if (b == null) return Still(w);
                    if (w.AtSky) w.RehearseQi();
                    Core.Vec2 to = b.Position - w.PlayerPos, move = to;
                    if (b.Engaged) switch (b.Def.Bond)
                    {
                        case BondKind.Buck: move = b.Mood == WildMood.Hop && b.Way >= 0 ? World.FourWays[(b.Way + 2) % 4] : Core.Vec2.Zero; break;
                        case BondKind.Breathe: return new PlayerInput { AimPoint = b.Position, Draw = b.Mood == WildMood.Play };
                        case BondKind.Push: { Core.Vec2 behind = b.Position - (b.Mark - b.Position).NormalizedOr(Core.Vec2.Zero) * 0.85f; move = Core.Vec2.Distance(behind, w.PlayerPos) > 0.25f ? behind - w.PlayerPos : to; break; }
                        case BondKind.Echo: move = b.Mood == WildMood.Watch && w.TimeMs - b.MoodFromMs > 300 && b.Heard < b.Calls.Count ? World.FourWays[b.Calls[b.Heard]] : Core.Vec2.Zero; break;
                        case BondKind.Dodge: move = b.Mood == WildMood.Hop || b.Mood == WildMood.Perk && w.TimeMs - b.MoodFromMs > w.Beasts.Kin.LockMs ? new Core.Vec2(-b.Facing.Y, b.Facing.X) : Core.Vec2.Zero; break;
                        case BondKind.Swim: if (to.Length < 2) move = Core.Vec2.Zero; break;
                    }
                    return new PlayerInput { AimPoint = b.Position, Move = move.Length < 0.1f ? Core.Vec2.Zero : move.NormalizedOr(Core.Vec2.Zero) };
                };
                for (int i = 0; i < 3000 && World.CompanionOf(kind.Id) == null && !World.IsShy(kind.Id); i++) yield return null;
                Flow.Autopilot = Still;
                yield return Frames(2);
                Debug.Log("[RUN] " + kind.Id + (World.CompanionOf(kind.Id) != null ? " comes along" : " does not come along"));
                yield return CloseBoards();
                if (World.AtSky && World.Riding) { World.RehearseStand(World.LandMap.Ground.Points[SkyDef.Cranes]); yield return Tapped(Key.G); }
            }
            yield return FaunaHere();
            if (!World.AtPlain) yield break;
            foreach (CompanionDef kind in World.Beasts.Kinds)
            {
                if (!kind.IsLater) continue;
                foreach (int growth in kind.Rare ? new[] { World.Beasts.Need(kind, 1) } : new[] { 0, World.Beasts.Grow[0], World.Beasts.Grow[1], -1 })
                {
                    yield return Safe();
                    World.RehearseHealth();
                    World.RehearseKin(kind.Id, growth < 0 ? World.Beasts.Grow[1] : growth, 60, growth < 0);
                    foreach (AllyAct act in new[] { AllyAct.Ram, AllyAct.Rain, AllyAct.Shield, AllyAct.Crow, AllyAct.Mend, AllyAct.Roll, AllyAct.Wave, AllyAct.Blaze }) { World.RehearseAlly(act); yield return Frames(2); }
                    World.RehearseAlly(AllyAct.Follow);
                    if (kind.Steed == null || growth == 0) continue;
                    World.RehearseStand(World.LandMap.Ground.Gates[Place.Coast]);
                    yield return Frames(2);
                    yield return Tapped(Key.Z);
                    Check(World.Astride != null && World.Astride.Def == kind, "Z sits on " + kind.Id + ": " + Flow.Message);
                    Flow.Autopilot = w => new PlayerInput { AimPoint = w.PlayerPos, Move = new Core.Vec2(Mathf.Cos(w.TimeMs / 700f), Mathf.Sin(w.TimeMs / 700f)) };
                    yield return Frames(20);
                    yield return Tapped(Key.Space);
                    yield return Frames(30);
                    Flow.Autopilot = Still;
                    if (World.Astride != null) yield return Tapped(Key.Z);
                    Check(World.Astride == null && !World.Riding, "Z again comes down from " + kind.Id);
                    yield return Frames(4);
                }
            }
            // Nobody stands in for this one, so it ends badly and soon.
            yield return Safe();
            World.RehearseHealth();
            Companion last = World.RehearseKin(CompanionsDef.Toad, World.Beasts.Grow[1], 60, false, World.Beasts.Kin.DaoNeed);
            World.RehearseStand(World.LandMap.Ground.Gates[Place.Coast] + new Core.Vec2(0, -1));
            yield return Frames(3);
            World.Cross(last);
            Check(World.KinStorm != null, "its storm comes: " + World.WhyNotCross(last));
            for (int i = 0; i < 1800 && World.KinStorm != null; i++) { World.RehearseHealth(); yield return null; }
            Check(World.KinStorm == null, "its storm passes");
            yield return CloseBoards();
        }

        /// <summary>Every place of this land where a spell can be understood: its board opens, and where the hour is right somebody sits down and follows the light. On the plain, the stall.</summary>
        IEnumerator WhereSomebodySat()
        {
            if (World.Insight == null || !World.InLand || !World.OverVein) yield break;
            foreach (InsightPlace p in World.Insight.Places)
            {
                if (p.Land != World.Place) continue;
                yield return Safe();
                World.RehearseHealth();
                Core.Vec2 at = World.SpotOf(p);
                if (World.IsSunk(at)) { Debug.Log("[RUN] under water now: " + p.Id); continue; }
                World.RehearseStand(at);
                yield return Frames(6);
                Check(World.HasFound(p) && World.WildThing == "insight." + p.Id, "a place found: " + p.Id);
                Flow.Press(GameAction.Interact);
                yield return null;
                Check(Flow.Screen == GameScreen.Talk, "the board of " + p.Id);
                yield return CloseBoards();
                World.RehearseSpell(p.Command, 0); // known since the sparring, so this is the second sitting
                if (World.WhyNotSit(p, 1) != null) continue;
                Flow.Autopilot = w => new PlayerInput { AimPoint = w.Trance == null ? w.PlayerPos + w.PlayerFacing : w.Trance.Spark };
                World.SitDown(p, 1);
                for (int i = 0; i < 6000 && World.Trance != null; i++) yield return null;
                Flow.Autopilot = Still;
                if (World.InTown && World.BranchOf(p.Command) != 1) Debug.Log("[RUN] disturbed at " + p.Id); // the watch goes where it likes
                else Check(World.BranchOf(p.Command) == 1, "grown its own way: " + p.ArtId);
                yield return Frames(2);
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            }
            if (!World.AtPlain) yield break;
            yield return Safe();
            foreach (string spot in new[] { InsightDef.Stall, InsightDef.Seat })
            {
                World.RehearseStand(World.InsightSpot(Place.Plain, spot) + new Core.Vec2(0, -0.9f));
                yield return Frames(10);
            }
        }

        static PlayerInput ForTheLost(World w, LostDef l)
        {
            LostSoul s = w.Lost.Find(x => x.Def == l);
            if (s == null) return Still(w);
            Crow c = w.Crows.Find(x => Core.Vec2.Distance(x.Position, w.SoulPos) < 6);
            Wraith g = w.Wraiths.Find(x => !x.Leaving && Core.Vec2.Distance(x.Position, w.PlayerPos) < 3);
            Core.Vec2 goal = g != null ? g.Position : c != null ? c.Position : s.Following ? w.LandMap.Ground.Points[l.Home] : s.Position, to = goal - w.SoulPos;
            bool wait = l.Kind == LostKind.Hide && g == null && to.Length <= w.Souls.ChildSees + 1 && (w.ChildLooks || w.ChildLooksIn < 120) || s.Following && g == null && c == null && Core.Vec2.Distance(s.Position, w.SoulPos) > 2.6f;
            bool strike = (g != null || c != null) && to.Length <= w.Souls.BladeRange;
            return new PlayerInput { AimPoint = goal, Move = wait || strike ? Core.Vec2.Zero : to.NormalizedOr(Core.Vec2.Zero), Press = strike ? Command.Slash : Command.None };
        }

        static PlayerInput AgainstTheBorrower(World w)
        {
            Core.Vec2 to = w.PlayerPos - w.SoulPos;
            bool open = w.Borrower == BorrowerState.Open, near = w.Borrower == BorrowerState.Winding && w.BorrowerWind - w.BorrowerMs < 170;
            float keep = w.Borrower == BorrowerState.None ? 8 : w.Borrower == BorrowerState.Walking ? 0 : 3.2f;
            Core.Vec2 move = open ? to.Length > 1.6f ? to : Core.Vec2.Zero : near ? new Core.Vec2(-to.Y, to.X) : to.Length < keep ? to * -1 : to;
            return new PlayerInput { AimPoint = w.PlayerPos, Move = move.NormalizedOr(Core.Vec2.Zero), Press = open && to.Length <= w.Souls.BladeRange ? Command.Slash : near ? Command.Dash : Command.None };
        }

        static PlayerInput CutFlags(World w)
        {
            if (!w.ArrayOn) return Still(w);
            Core.Vec2 to = w.OpenFlag >= 0 ? w.FlagSpots(w.Place, w.ArrayEye)[w.OpenFlag] : w.NextOpen >= 0 ? w.FlagSpots(w.Place, w.ArrayEye)[w.NextOpen] : w.VeinOf(w.Place).Eyes[w.ArrayEye];
            float far = Core.Vec2.Distance(to, w.PlayerPos);
            return new PlayerInput { AimPoint = to, Move = far > 1 ? (to - w.PlayerPos).NormalizedOr(Core.Vec2.Zero) : Core.Vec2.Zero, Press = w.OpenFlag >= 0 && far <= w.Tuning.SlashRange && w.Action == PlayerAction.None ? Command.Slash : Command.None };
        }

        /// <summary>A whole trip beside the cart from gate to gate: asked for in words, stopped on the way, whatever fell picked up and put back, paid at the end. Then the camp once from close by.</summary>
        IEnumerator BesideTheCart()
        {
            for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
            World.RehearseRun();
            Flow.Autopilot = Still;
            for (int i = 0; i < 6; i++) yield return null;
            yield return Tapped(Key.E);
            string ask = Flow.T("talk.ask.escort").Split('{')[0];
            TalkOption along = null;
            foreach (TalkOption o in Flow.TalkOptions) if (o.Text.StartsWith(ask)) along = o;
            Check(Flow.TalkingTo == World.CarterId && along != null, "the carter wants company: " + Flow.TalkingTo + ", " + World.WildThing);
            along?.Pick();
            yield return null;
            for (int i = 0; i < 6 && Flow.Screen == GameScreen.Talk; i++) { Flow.Press(GameAction.Back); yield return null; }
            Check(World.Escorting && World.Cart == CartPhase.Rolling, "the cart leaves: " + World.Cart);
            Flow.Autopilot = Beside;
            for (int i = 0; i < 9000 && World.Cart == CartPhase.Rolling && World.Escorting; i++) { KeepUp(); yield return null; }
            Check(World.RaidOn && World.Runners.Count == 2 && World.Foe.Id == World.Bandit, "somebody stops the cart: " + World.Cart);
            Flow.Autopilot = w =>
            {
                Runner r = w.Runners.Find(x => x.Carries && !x.Gone);
                return r == null ? Dodge(w) : new PlayerInput { AimPoint = r.Position, Move = (r.Position - w.PlayerPos).NormalizedOr(Core.Vec2.Zero) };
            };
            for (int i = 0; i < 6000 && World.RaidOn; i++) { World.RehearseHealth(); yield return null; }
            Flow.Autopilot = Still;
            Check(World.Cart == CartPhase.Standing && !World.InTrial, "they are gone again: " + World.Cart);
            if (World.Loose.Count > 0)
            {
                World.RehearseStand(World.Loose[0]);
                for (int i = 0; i < 6; i++) yield return null;
                int lying = World.Loose.Count, aboard = World.Aboard;
                yield return Tapped(Key.E);
                Check(World.Loose.Count == lying - 1 && World.CratesHeld == 1, "E picks up a crate: " + Flow.Message);
                Flow.Press(GameAction.Inventory);
                for (int i = 0; i < 3; i++) yield return null;
                Check(Flow.Screen == GameScreen.Bag, "the bag with a crate in it");
                Flow.Press(GameAction.Back);
                yield return null;
                World.RehearseStand(World.CartPos + new Core.Vec2(0, -1.0f));
                for (int i = 0; i < 6; i++) yield return null;
                yield return Tapped(Key.E);
                if (Flow.Screen == GameScreen.Talk) { Flow.TalkOptions[0].Pick(); yield return null; }
                Check(World.Aboard == aboard + 1 && World.CratesHeld == 0, "it is back on the cart: " + Flow.Message);
                for (int i = 0; i < 6 && Flow.Screen == GameScreen.Talk; i++) { Flow.Press(GameAction.Back); yield return null; }
            }
            int coins = World.Coins;
            Flow.Autopilot = Beside;
            for (int i = 0; i < 12000 && World.Cart != CartPhase.Done; i++) { KeepUp(); yield return null; }
            Flow.Autopilot = Still;
            Check(World.Cart == CartPhase.Done && World.Coins > coins, "the cart gets there and pays: " + World.Cart + ", " + coins + " to " + World.Coins + ", " + Flow.Message);
            for (int i = 0; i < 20; i++) yield return null;
            World.RehearseStand(World.CampAt + new Core.Vec2(0, -0.6f));
            for (int i = 0; i < 20; i++) yield return null;
            Check(World.CampFound, "the camp is seen");
        }

        /// <summary>Qi sight and the sword by their own keys, the nail, both open eyes, the way between them, and a bout with whoever lives there.</summary>
        IEnumerator AlongTheVein()
        {
            Place land = World.Place;
            Keyboard board = Keyboard.current;
            void Answer(string key) { foreach (TalkOption o in Flow.TalkOptions) if (o.Text.StartsWith(Flow.T(key).Split('{')[0])) { o.Pick(); return; } var had = new StringBuilder(); foreach (TalkOption o in Flow.TalkOptions) had.Append(" | ").Append(o.Text); Check(false, "an answer in " + land + ": " + key + " among" + had + " (hour " + World.Hour + ", safe " + World.IsSafePoint + ", " + (Flow.TalkingTo is string id ? id + ", heir " + World.IsHeir(id) + ", shuns " + World.Shuns(id) : "nobody") + ")"); }
            IEnumerator Close() { for (int i = 0; i < 6 && Flow.Screen == GameScreen.Talk; i++) { Flow.Press(GameAction.Back); yield return null; } Check(Flow.Screen == GameScreen.Play, "back to the land from " + Flow.Screen); }

            World.RehearseEye(0);
            for (int i = 0; i < 10; i++) yield return null;
            yield return Tapped(Key.V);
            Check(World.Gazing, "V looks at qi in " + land + ": " + Flow.Message);
            Flow.Autopilot = w => new PlayerInput { AimPoint = w.PlayerPos + new Core.Vec2(1, 0), Move = new Core.Vec2(1, 0) };
            for (int i = 0; i < 40; i++) yield return null;
            Flow.Autopilot = Still;
            yield return Tapped(Key.V);
            Check(!World.Gazing, "V again looks away");

            World.RehearseQi();
            for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
            yield return Tapped(Key.G);
            if (land == Place.Town) Check(!World.Riding, "nobody rides in the town: " + Flow.Message);
            else
            {
                Check(World.Riding, "G rides in " + land + ": " + Flow.Message);
                Core.Vec2 from = World.PlayerPos;
                Flow.Autopilot = w => new PlayerInput { AimPoint = w.Floor * 0.5f, Move = (w.Floor * 0.5f - w.PlayerPos).NormalizedOr(new Core.Vec2(1, 0)) };
                for (int i = 0; i < 40; i++) yield return null;
                Flow.Autopilot = Still;
                Check(Core.Vec2.Distance(from, World.PlayerPos) > 1, "it goes somewhere");
                yield return Tapped(Key.G);
                Check(!World.Riding, "G again comes down");
            }

            if (land == Place.Plain) yield return EveryBlade();
            for (int eye = 0; eye < World.Veins.Eyes; eye++)
            {
                World.RehearseEye(eye);
                for (int i = 0; i < 6; i++) yield return null;
                Check(World.WildThing == "eye." + eye, "eye " + eye + " is in reach in " + land + ", not " + World.WildThing);
                Flow.Press(GameAction.Interact);
                yield return null;
                Check(Flow.Screen == GameScreen.Talk, "the board of eye " + eye);
                if (eye > 0) { Answer("ui.eye.sit"); for (int i = 0; i < 6; i++) yield return null; Check(World.HasOpened(land, eye), "sat at eye " + eye); }
                yield return Close();
            }

            // Once within the land, and from the town also down to the flats and back.
            foreach (Place to in land == Place.Town ? new[] { Place.Town, Place.Coast, Place.Town } : new[] { land })
            {
                World.RehearseQi();
                for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
                if (World.AtCoast) World.WaitTide(TidePhase.Low);
                int before = World.VeinArrivals;
                Flow.Press(GameAction.Interact);
                yield return null;
                Answer("ui.eye.go");
                yield return null;
                Answer("ui.eye.ways." + to.ToString().ToLowerInvariant());
                yield return null;
                Check(Flow.TalkOptions.Count > 1, "an eye to come up at in " + to);
                Flow.TalkOptions[0].Pick();
                for (int i = 0; i < 20; i++) yield return null;
                Check(World.VeinArrivals == before + 1 && World.Place == to && Flow.Screen == GameScreen.Play, "along the vein to " + to + ", now " + World.Place);
                if (World.Place != to) yield break;
            }

            string rival = World.Veins.Rivals.Find(r => r.Land == land).Person.Id;
            World.RehearseEye(1); // whoever lives here is at the other one, and nobody is under curfew
            for (int i = 0; i < 6; i++) yield return null;
            World.RehearseStand(World.PersonOf(rival).Position + new Core.Vec2(0.7f, 0));
            for (int i = 0; i < 6; i++) yield return null;
            Flow.Press(GameAction.Interact);
            yield return null;
            Check(Flow.TalkingTo == rival, "somebody to talk to at the vein in " + land);
            if (World.IsHeir(rival)) Check(!World.CanChallenge(rival), "after ten years somebody else lives there, who does not fight"); // the run shut itself in the cave before
            else if (Flow.TalkingTo == rival)
            {
                Answer("talk.ask.bout");
                yield return null;
                Check(World.RivalId == rival && World.InTrial, "a bout in " + land);
                Flow.Autopilot = Dodge;
                for (int i = 0; i < 6000 && World.InTrial; i++) { World.RehearseHealth(); yield return null; }
                Check(!World.InTrial && World.HasWon(rival), "the bout ends");
                Flow.Autopilot = Still;
                for (int i = 0; i < 60; i++) yield return null;
            }
            yield return Close();
        }

        /// <summary>Every weapon thrown once and ridden once, so that every picture of a blade out of the hand is painted.</summary>
        IEnumerator EveryBlade()
        {
            World.RehearseBag(true);
            foreach (Item it in World.Bag.FindAll(i => i.Def.Slot == GearSlot.Weapon))
            {
                Flow.Autopilot = Still;
                for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
                if (!World.IsWorn(it))
                {
                    Flow.Press(GameAction.Inventory);
                    Flow.PointAt(it);
                    Flow.UsePicked();
                    yield return null;
                    Flow.Press(GameAction.Inventory);
                }
                World.RehearseQi();
                bool thrown = false;
                Flow.Autopilot = w => new PlayerInput { AimPoint = w.PlayerPos + new Core.Vec2(3, 0), Press = thrown ? Command.None : Command.Skill };
                for (int i = 0; i < 400 && !(thrown && World.Sword == SwordLeg.None); i++) { thrown |= World.Sword != SwordLeg.None; yield return null; }
                Flow.Autopilot = Still;
                for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
                World.RehearseQi();
                Flow.Press(GameAction.Ride);
                for (int i = 0; i < 5; i++) yield return null;
                bool rode = World.Riding;
                Flow.Press(GameAction.Ride);
                yield return null;
                Check(World.IsWorn(it) && thrown && rode, it.Def.Id + (World.IsWorn(it) ? " in hand" : " NOT in hand") + (thrown ? ", thrown" : ", NOT thrown") + (rode ? ", ridden" : ", NOT ridden: " + Flow.Message));
            }
            World.RehearseBag(false);
            yield return null;
        }

        /// <summary>Up the old steps, every landmark, one lesson for each pupil, the stones, and one night on the mountain. Then down again.</summary>
        IEnumerator OnTheMountain()
        {
            if (World.Mount == null || !World.AtPlain) yield break;
            yield return Safe();
            World.RehearseHealth();
            World.RehearseStand(World.StairAt);
            yield return Frames(10);
            Flow.Press(GameAction.Interact);
            yield return null;
            Check(World.WildThing == "stair" && Flow.Screen == GameScreen.Talk, "the foot of the steps: " + World.WildThing + ", " + Flow.Screen);
            TalkOption up = null;
            foreach (TalkOption o in Flow.TalkOptions) if (o.Text == Flow.T("ui.mount.climb")) up = o;
            if (up == null) { yield return CloseBoards(); yield break; }
            up.Pick();
            float last = Time.realtimeSinceStartup, longest = 0;
            for (int i = 0; i < 40; i++) { yield return null; float now = Time.realtimeSinceStartup; longest = Mathf.Max(longest, now - last); last = now; }
            report.AppendLine($"      going up the steps, the longest frame took {longest * 1000:0} ms");
            Check(World.AtMount, "on the mountain, not " + World.Place);
            if (!World.AtMount) yield break;
            World.RehearsePupils(3);
            yield return AtTheWater();
            yield return AtTheBoard();
            yield return InTheTent();
            foreach (LandmarkDef l in World.Mount.Landmarks)
            {
                yield return Safe();
                World.RehearseStand(World.LandMap.Ground.Points[l.Id]);
                yield return Frames(10);
                Check(World.HasSeen(l.Id), "found " + l.Id);
                Flow.Press(GameAction.Interact);
                yield return null;
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            }
            foreach (Pupil p in World.Pupils)
            {
                yield return Safe();
                World.RehearseStand(World.LandMap.Ground.Points[MountDef.Yard]);
                yield return Frames(4);
                World.BeginLesson(p.Def.Id);
                Check(World.Lesson != null, "a lesson with " + p.Def.Key);
                int good = 0;
                long of = -1;
                Core.Vec2 side = Core.Vec2.Zero;
                Flow.Autopilot = w =>
                {
                    var input = new PlayerInput { AimPoint = w.PlayerPos + w.PlayerFacing };
                    World.LessonState l = w.Lesson;
                    if (l == null) return input;
                    good = Mathf.Max(good, l.Good);
                    if (l.Phase != BeatPhase.Aim && l.Phase != BeatPhase.Lock || l.HitMs - w.TimeMs > (w.TimeMs < w.DashReadyMs ? 460 : 280)) return input;
                    if (of != l.HitMs)
                    {
                        of = l.HitMs;
                        Core.Vec2 to = (w.PlayerPos - l.With.Position).NormalizedOr(new Core.Vec2(1, 0)), yard = w.LandMap.Ground.Points[MountDef.Yard] + new Core.Vec2(0, -1.2f);
                        side = new Core.Vec2(-to.Y, to.X);
                        if (Core.Vec2.Distance(w.PlayerPos + side, yard) > Core.Vec2.Distance(w.PlayerPos - side, yard)) side = side * -1;
                    }
                    input.Move = side;
                    input.Press = Command.Dash;
                    return input;
                };
                for (int i = 0; i < 6000 && World.Lesson != null; i++) yield return null;
                Flow.Autopilot = Still;
                Check(World.Lesson == null && good >= 2, "out of the way of " + good + " thrusts from " + p.Def.Key);
            }
            yield return KinHere();
            yield return WhereTheGroundListens();
            if (World.AtMount) yield return NamesOnTheStone();
            World.RehearsePupils(3); // that took days, and whoever had no rice has left
            for (int i = 0; i < World.StoneSpots; i++) World.RehearseStone(i, i < 3 ? WardStone.None : (WardStone)(i - 2));
            World.RehearseNightDue();
            yield return Safe();
            World.RehearseStand(World.LandMap.Ground.Points[MountDef.Bell]);
            yield return Frames(6);
            World.BeginNight();
            Check(World.NightOn, "a night on the mountain, " + World.RehearseWhyBusy() + ", due " + World.RaidDue + ", pupils " + World.PupilsHome.Count + ", in reach " + World.WildThing);
            int lost = World.NightsLost, seen = 0;
            Flow.Autopilot = w =>
            {
                Climber c = null;
                foreach (Climber x in w.Climbing) if (!x.Gone && !x.Leaving && (c == null || w.LeftFor(x) < w.LeftFor(c))) c = x;
                Core.Vec2 goal = c == null ? w.StepAt(0, w.StepFar(0) * 0.7f, out _) : c.Position, to = goal - w.PlayerPos;
                Climber slam = w.Climbing.Find(x => x.SlamAtMs >= 0 && x.SlamAtMs - w.TimeMs < 260 && Core.Vec2.Distance(x.Position, w.PlayerPos) < w.Mount.SlamReach + 0.2f);
                if (slam != null) return new PlayerInput { AimPoint = goal, Move = (w.PlayerPos - slam.Position).NormalizedOr(new Core.Vec2(1, 0)), Press = Command.Dash };
                Core.Vec2 step = to;
                if (to.Length > 1.2f) { var way = w.Streets.Find(w.PlayerPos, goal); if (way.Count > 0) step = way[0] - w.PlayerPos; }
                return new PlayerInput { AimPoint = goal, Move = to.Length > 1.2f ? step.NormalizedOr(Core.Vec2.Zero) : Core.Vec2.Zero, Press = c != null && to.Length < 1.7f ? Command.Slash : Command.None };
            };
            for (int i = 0; i < 12000 && World.NightOn; i++) { World.RehearseHealth(); seen = Mathf.Max(seen, World.Climbing.Count); yield return null; }
            Flow.Autopilot = Still;
            Check(!World.NightOn && World.NightsLost == lost && seen > 5, "the night is held, " + World.NightTaken + " of " + World.NightCame + " got through");
            yield return Frames(30);
            yield return Safe();
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            yield return LookAtMap();
            yield return Safe();
            World.RehearseStand(World.LandMap.Ground.Gates[Place.Plain]);
            yield return Frames(10);
            Flow.Press(GameAction.Interact);
            yield return Frames(10);
            Check(World.AtPlain, "down on the plain again, not " + World.Place);
        }

        /// <summary>Everybody who can be met stands there once, and each thing that can be done for them is done to its end.</summary>
        IEnumerator MetOnTheRoad()
        {
            if (World.Karma == null || !World.AtPlain) yield break;
            yield return Safe();
            Flow.RoadsAlive = true;
            Flow.Autopilot = Still;
            var held = new List<KarmaThread>(World.Ties);
            Core.Vec2 field = World.PillowsAt + new Core.Vec2(-3, -3);
            foreach (RoadStory s in World.Karma.Stories)
                foreach (RoadAct a in s.Acts)
                {
                    World.RehearseHealth();
                    World.RehearseStand(field);
                    World.RehearseRoad(s.Id, a.Id);
                    World.RehearseStand(World.Road.People[0].Position + new Core.Vec2(0, -1.1f));
                    yield return Frames(6);
                    Check(Flow.InteractPrompt != null, "somebody to talk to: " + a.Text);
                    Flow.Press(GameAction.Interact);
                    yield return Frames(2);
                    Check(Flow.Screen == GameScreen.Talk && Flow.TalkOptions.Count > 0, "they say something: " + a.Text);
                    if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
                }
            foreach (var (story, act, play) in new[] { ("granny", "2t", RoadPlay.Duel), ("fruit", "1", RoadPlay.Chase), ("sitter", "1", RoadPlay.Guard), ("granny", "1", RoadPlay.Escort), ("cups", "3", RoadPlay.Cups) })
            {
                World.RehearseHealth();
                World.RehearseStand(field);
                World.RehearseRoad(story, act);
                World.RehearseStand(World.Road.People[0].Position + new Core.Vec2(0, -1.1f));
                yield return Frames(4);
                World.Answer(World.Road.Act.Options.Find(o => o.Play == play));
                Check(World.RoadPlaying && World.Road.Doing.Play == play, "it is played: " + play);
                for (int i = 0; i < 240 && World.RoadPlaying; i++) { World.RehearseHealth(); yield return null; }
                Check(Flow.ErrandLine != null || !World.RoadPlaying, "what to do is said: " + play);
                World.RehearseRoadEnd("good");
                for (int i = 0; i < 400 && Flow.Screen == GameScreen.Play; i++) yield return null;
                Check(Flow.Screen == GameScreen.Talk, "what came of it is told: " + play);
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            }
            Flow.Press(GameAction.Ledger);
            yield return Frames(3);
            Check(Flow.Screen == GameScreen.Talk && Flow.TalkLine.Length > 20, "the book of what is owed");
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            World.Ties.Clear();
            World.Ties.AddRange(held);
            Flow.RoadsAlive = false;
            World.RehearseStand(field);
            for (int i = 0; i < 1200 && World.Road != null; i++) yield return null;
            yield return Safe();
        }

        /// <summary>Everybody else who is on the way up sits here once. One is talked to and fought, and one of each element shows what a high realm can do.</summary>
        /// <summary>Every mask once, a whole night of lots, a stone from the first stroke to the saw, and up again at dawn.</summary>
        IEnumerator UnderTheCellar()
        {
            if (World.Market == null || !World.InTown) yield break;
            yield return Safe();
            Flow.Autopilot = Still;
            int coins = World.Coins;
            foreach (MarketMask mask in new[] { MarketMask.Fox, MarketMask.Ogre, MarketMask.Blank })
            {
                World.WaitHour(TownHour.Night);
                World.RehearseStand(World.LandMap.Ground.Points[TownDef.Cellar]);
                World.RehearseMarket(mask);
                yield return Frames(20);
                Check(World.AtMarket && World.Night.Guests.Count == World.Market.Seats && Flow.MarketLine != null, "under the cellar behind " + mask);
                if (!World.AtMarket) yield break;
                World.RehearseCoins(400);
                foreach (string thing in new[] { "goods", "box", "bell", "stone" })
                {
                    World.RehearseStand(World.Map(Place.Market).Points[thing]);
                    yield return Frames(4);
                    Check(World.MarketThing == thing, thing + " is in reach, not " + World.MarketThing);
                    Flow.Press(GameAction.Interact);
                    yield return Frames(2);
                    Check(Flow.Screen == GameScreen.Talk, "the board of " + thing);
                    if (thing == "stone" && Flow.TalkOptions.Count > 1)
                    {
                        Flow.TalkOptions[0].Pick();
                        yield return Frames(3);
                        Check(Flow.Screen == GameScreen.Stone && World.Night.Stone != null, "a stone on the bench");
                        for (int i = 0; i < 6; i++) { Flow.ChipStone(i * 7 % World.Night.Stone.Cells); yield return Frames(2); }
                        for (int i = 0; i < World.Night.Stone.Cells; i++) if (World.Night.Stone.IsJade(i)) Flow.MarkStone(i);
                        yield return Frames(3);
                        yield return Shot("market_stone_" + mask);
                        Flow.SawStone();
                        yield return Frames(3);
                        Check(World.Night.Stone.Sawn, "sawn");
                    }
                    for (int i = 0; i < 4 && Flow.Screen != GameScreen.Play; i++) { Flow.Press(GameAction.Back); yield return null; }
                }
                World.RehearseStand(new Core.Vec2(9.9f, 1.6f));
                World.BeginSale();
                yield return Frames(20);
                yield return Shot("market_" + mask);
                for (int i = 0; i < 30000 && World.SaleOn; i++) { if (World.Night.Phase == SalePhase.Open && World.CanBid(false) && World.NextPrice() < World.Night.Lot.Worth) World.Bid(i % 5 == 0); yield return null; }
                Check(World.Night.Phase == SalePhase.Over && World.Night.Lots.TrueForAll(l => l.Winner != null), "every lot is gone");
                World.GoUp();
                yield return Frames(20);
                Check(World.InTown && World.Hour == TownHour.Day, "up again at dawn");
            }
            World.RehearseCoins(coins);
        }

        IEnumerator OthersOnTheWay()
        {
            if (World.FellowBook == null || !World.AtPlain) yield break;
            void Answer(string key) { foreach (TalkOption o in Flow.TalkOptions) if (o.Text == Flow.T(key)) { o.Pick(); return; } Check(false, "an answer: " + key); }
            yield return Safe();
            Flow.Autopilot = Still;
            foreach (FellowDef d in World.FellowBook.All)
            {
                World.RehearseHealth();
                World.RehearseFellow(d.Person.Trade);
                World.RehearseStand(World.PersonOf(d.Person.Id).Position + new Core.Vec2(0.5f, -0.8f));
                yield return Frames(8);
                Flow.Press(GameAction.Interact);
                yield return Frames(2);
                Check(Flow.TalkingTo == d.Person.Id, "sits by the road: " + d.Person.Trade);
                if (Flow.Screen != GameScreen.Talk) continue;
                if (d == World.FellowBook.All[0])
                {
                    Answer("talk.ask.debate");
                    yield return Frames(2);
                    Check(Flow.TalkOptions.Count >= 3, "a question with three answers");
                    Flow.TalkOptions[0].Pick();
                    yield return Frames(2);
                }
                if (d == World.FellowBook.All[0] || System.Array.IndexOf(new[] { "riceplanter", "letterrunner", "operasinger", "carver", "polewidow", "failedscholar" }, d.Person.Trade) >= 0)
                {
                    Answer("talk.ask.bout");
                    yield return Frames(2);
                    Check(World.RivalId == d.Person.Id && World.InTrial, "a bout with somebody on the road: " + d.Person.Trade);
                    Flow.Autopilot = Dodge;
                    for (int i = 0; i < 300 && World.InTrial; i++) { World.RehearseHealth(); yield return null; }
                    World.RehearseBoutEnd();
                    Flow.Autopilot = Still;
                    yield return Frames(30);
                }
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            }
            World.RehearseFellow(null);
            yield return Safe();
            Flow.Press(GameAction.Realm);
            yield return Frames(2);
            Check(Flow.Screen == GameScreen.Talk && Flow.TalkOptions.Count > 0, "the page of the realm: " + Flow.Screen);
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            foreach (string who in new[] { "wanderer", "pillelder", "tinker", "swordelder", "cranekeeper" }) // one for each element
            {
                yield return Safe();
                World.RehearseHealth();
                World.RehearseBout(who, Realm.Soul);
                Flow.Autopilot = Dodge;
                for (int i = 0; i < 500 && World.InTrial; i++) { World.RehearseHealth(); yield return null; }
                World.RehearseBoutEnd();
                Flow.Autopilot = Still;
                yield return Frames(20);
                Check(!World.InTrial && World.FoeShots.Count == 0 && World.FoeMarks.Count == 0, "nothing is left flying after " + who);
            }
            yield return Safe();
        }

        /// <summary>The third and the fourth storm, with the soul outside, the great bolts and the last one. Kept before and loaded after: the rest of the run belongs to the third realm.</summary>
        IEnumerator TheLaterStorms()
        {
            yield return Safe();
            World.RehearseStand(World.Paths.Vein);
            Flow.Press(GameAction.Save);
            yield return Frames(5);
            Check(File.Exists(SavePath), "kept before the later storms: " + Flow.Message);
            Realm kept = World.Realm;
            int great = 0, last = 0, struck = 0, caught = 0, outside = 0;
            void Count() { foreach (GameEvent e in World.Events) { if (e.Kind == EventKind.BoltMarked && e.Amount == 1) great++; if (e.Kind == EventKind.BoltMarked && e.Amount == 2) last++; if (e.Kind == EventKind.BoltStruck) struck++; if (e.Kind == EventKind.LandCaught) caught++; } }
            Flow.AfterTick += Count;
            foreach (Realm to in new[] { Realm.Soul, Realm.Spirit })
            {
                great = last = struck = caught = outside = 0;
                World.Rehearse(false);
                if (to == Realm.Spirit)
                {
                    World.RehearseBorrowing(); // nobody the ground trusts has never borrowed
                    World.Hear("way_told");
                    World.Hear("ground_breathed");
                    World.LandsOwed.Clear();
                    foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Mount, Place.Nether }) World.RehearseTrust(land, World.Terrain.TrustedAt);
                }
                yield return Safe();
                Flow.Press(GameAction.Interact);
                Check(Flow.Screen == GameScreen.Talk && World.CanBreakThrough, "the board at the vein before " + to + ", missing: " + string.Join(", ", World.GateNeeds.FindAll(n => n.Must && !n.Met).ConvertAll(n => n.Id)));
                Flow.Press(GameAction.Choice1);
                for (int i = 0; i < 20 && Flow.Screen == GameScreen.Talk; i++) { yield return null; if (Flow.Screen == GameScreen.Talk) Flow.Press(GameAction.Choice1); }
                Check(World.Storming, "the storm before " + to);
                if (!World.Storming) break;
                Flow.Autopilot = w =>
                {
                    if (w.SoulOut) { Core.Vec2 home = w.PlayerPos - w.SoulPos; return new PlayerInput { AimPoint = w.PlayerPos, Move = home.Length > 0.5f ? home.NormalizedOr(Core.Vec2.Zero) : Core.Vec2.Zero }; }
                    Bolt big = w.Bolts.Find(b => b.Size != BoltSize.Plain && b.Locked);
                    if (big != null && w.StormAids > 0 && (big.Size == BoltSize.Last || w.StormAids > 1)) w.LooseLands(); // one land is kept for the last
                    return Dodge(w);
                };
                for (int i = 0; i < 12000 && World.InTrial; i++) { World.RehearseHealth(); if (World.SoulOut) outside++; yield return null; }
                yield return Frames(3);
                Check(World.Realm == to && Flow.Screen == GameScreen.Talk, "reached " + to + ", now " + World.Realm + ", " + struck + " bolts");
                if (to == Realm.Soul) Check(outside > 0, "the soul was outside in the third storm");
                else Check(great > 0 && last == 1 && caught > 0, "great bolts " + great + ", last " + last + ", caught by the ground " + caught);
                Flow.Autopilot = Still;
                yield return CloseBoards();
                yield return Frames(60); // what the ascent leaves in the air
            }
            Flow.AfterTick -= Count;
            Flow.Autopilot = Still;
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            World before = World;
            Flow.Press(GameAction.Load);
            yield return Frames(10);
            Check(World != before && World.Realm == kept, "back before the later storms: " + World.Realm + ", " + Flow.Message);
            Flow.Autopilot = Still;
        }

        /// <summary>Up the steps, two others looked at, three bouts of the player's own, and out again with everything as it was.</summary>
        IEnumerator OnTheStage()
        {
            if (World.Arena == null || !World.AtPlain) yield break;
            yield return Safe();
            Flow.Autopilot = Still;
            World.RehearseHealth();
            var kept = new List<string>(World.Heard);
            int coins = World.Coins;
            World.RehearseStand(World.ArenaAt + new Core.Vec2(0, -1));
            yield return Frames(30);
            foreach (ArenaRule rule in System.Enum.GetValues(typeof(ArenaRule)))
            {
                World.RehearseArena(rule);
                Check(World.AtArena, "the stage is entered, rule " + rule);
                yield return Frames(20);
                if (!World.AtArena) yield break;
                for (int i = 0; i < 9 && !World.CanStepUp; i++) { World.WatchBout(); yield return Frames(i == 0 ? 240 : 30); World.LookAway(); }
                World.StepUp();
                Check(World.Contest.Phase == ArenaPhase.Fight && World.ArenaFoe != null, "somebody stands across: " + World.Contest.Phase);
                Flow.Autopilot = Dodge;
                for (int i = 0; i < 300 && World.ArenaFoe != null; i++) { World.RehearseHealth(); yield return null; }
                World.RehearseArenaEnd();
                Flow.Autopilot = Still;
                Check(World.ArenaFoe == null, "the bout is over");
                yield return Frames(30);
                World.LeaveArena();
                Check(!World.AtArena && World.AtPlain, "back on the plain");
                if (!World.AtPlain) yield break;
                yield return Safe();
                Flow.Autopilot = Still;
            }
            World.Heard.RemoveWhere(s => s.StartsWith("arena", System.StringComparison.Ordinal));
            foreach (string s in kept) if (s.StartsWith("arena", System.StringComparison.Ordinal)) World.Heard.Add(s);
            World.RehearseCoins(coins);
            yield return Safe();
        }

        /// <summary>A wound is got and dressed, and somebody on a mat is looked after. In the end the body is as whole as it was.</summary>
        IEnumerator InTheTent()
        {
            if (!World.HasTent) yield break;
            yield return Safe();
            Flow.Autopilot = Still;
            World.RehearseHealth();
            var kept = new List<string>(World.Heard);
            World.RehearseStand(World.TentAt + Core.World.MatFromTent(0) + new Core.Vec2(0, -0.7f));
            yield return Frames(30);
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            World.RehearseHurt(HurtKind.Cut, true);
            yield return Frames(30);
            Check(World.Bleeding && Flow.HurtLine != null, "bleeding, and told so");
            Flow.Autopilot = w => new PlayerInput { AimPoint = w.PlayerPos + new Core.Vec2(1, 0), Draw = true };
            yield return Frames(300);
            Flow.Autopilot = Still;
            Check(!World.NeedsDressing && World.Hurts.Count == 1, "dressed by holding still");
            Check(World.WildThing == Core.World.MatSpot + "0", "a mat in reach: " + World.WildThing);
            Flow.Press(GameAction.Interact);
            yield return Frames(40);
            Check(Flow.Screen == GameScreen.Talk && Flow.TalkLine.Length > 0, "somebody lies there");
            yield return CloseBoards();
            World.Heard.RemoveWhere(s => s.StartsWith("hurts.", System.StringComparison.Ordinal));
            foreach (string s in kept) if (s.StartsWith("hurts.", System.StringComparison.Ordinal)) World.Heard.Add(s);
            World.RehearseBody();
            World.RehearseHealth();
            yield return Safe();
        }

        /// <summary>A notice goes up, other things are put on, whoever hunts for coins is talked to, and the debt is paid. The bag is put back as it was.</summary>
        IEnumerator InOtherClothes()
        {
            Villager owner = World.WildFolk.Find(v => v.Def.Trade == "noodle");
            Check(owner != null, "somebody to owe");
            if (owner == null) yield break;
            Item Other(GearSlot slot) => World.Bag.Find(i => i.Def.Slot == slot && i != World.Worn(slot) && i.Def != World.Worn(slot)?.Def);
            Core.Vec2 board = World.PosterIn(World.Place).board + new Core.Vec2(0, -0.7f);
            int coins = World.Coins;
            World.RehearseBag(true);
            World.Wear(Other(GearSlot.Head));
            World.RehearseWanted(owner.Def.Id, 20);
            yield return Frames(30);
            Check(World.Wanted.Count == 1 && World.Recognised, "a notice, and everybody knows the face: " + World.Wanted.Count);
            World.Wear(Other(GearSlot.Head));
            World.Wear(Other(GearSlot.Weapon));
            yield return Frames(30);
            Check(World.Wanted.Count == 1 && !World.Recognised, "nobody knows them in other clothes");
            World.RehearseFame("hunter");
            Check(World.Road != null, "somebody comes for the coins");
            if (World.Road != null)
            {
                World.RehearseStand(World.Road.People[0].Position + new Core.Vec2(0, -1.1f));
                yield return Frames(20);
                Flow.Press(GameAction.Interact);
                yield return Frames(2);
                Check(Flow.Screen == GameScreen.Talk && Flow.TalkOptions.Count > 1, "the hunter asks: " + Flow.Screen);
                foreach (TalkOption o in Flow.TalkOptions) if (o.Text.StartsWith(Flow.T("road.fame.hunter.do_deny").Split('{')[0])) { o.Pick(); break; }
                yield return Frames(4);
                yield return CloseBoards();
                World.RehearseStand(board);
                for (int i = 0; i < 1200 && World.Road != null; i++) yield return null;
            }
            yield return Safe();
            World.RehearseStand(board);
            World.RehearseCoins(400);
            yield return Frames(10);
            foreach (WantedCase c in World.Wanted) World.PayNotice(c);
            Check(World.Wanted.Count == 0, "paid, and the notice is down");
            World.RehearseBag(false);
            World.RehearseCoins(coins);
        }

        /// <summary>One board by the road with a notice on it, and in the end nothing is held against anybody.</summary>
        IEnumerator AtTheBoard()
        {
            if (!World.HasPoster) yield break;
            yield return Safe();
            Flow.Autopilot = Still;
            World.RehearseHealth();
            var kept = new List<string>(World.Heard);
            World.RehearseStand(World.PosterIn(World.Place).board + new Core.Vec2(0, -0.7f));
            yield return Frames(30);
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            Check(World.WildThing == Core.World.PosterSpot, "a board in reach: " + World.WildThing + " in " + World.Place);
            Flow.Press(GameAction.Interact);
            yield return Frames(40);
            Check(Flow.Screen == GameScreen.Talk && Flow.TalkLine.Length > 0, "the board can be read in " + World.Place);
            yield return CloseBoards();
            if (World.AtPlain) yield return InOtherClothes();
            World.Heard.RemoveWhere(s => s.StartsWith("fame.", System.StringComparison.Ordinal));
            foreach (string s in kept) if (s.StartsWith("fame.", System.StringComparison.Ordinal)) World.Heard.Add(s);
            yield return Safe();
        }

        /// <summary>One water: the rod up, a cast, a fish on the line, one in the hand. What was in the book stays as it was.</summary>
        IEnumerator AtTheWater()
        {
            if (World.Angler?.In(World.Place) == null) yield break;
            yield return Safe();
            Flow.Autopilot = Still;
            World.RehearseHealth();
            var kept = new List<string>(World.Heard);
            World.RehearseStand(World.PoolIn(World.Place).stand);
            yield return Frames(20);
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            Check(World.WildThing == Core.World.PoolSpot, "a water in reach: " + World.WildThing + " in " + World.Place);
            Check(World.BeginAngling(AnglingDef.Rice), "the rod is up in " + World.Place);
            bool draw = false;
            Flow.Autopilot = w =>
            {
                Angling r = w.Rod;
                if (r == null) return Still(w);
                draw = r.Step == AnglingStep.Ready ? !draw : r.Step == AnglingStep.Wind ? r.Power < 0.5f : r.Step == AnglingStep.Bite ? !draw : r.Step == AnglingStep.Fight && r.Run == 0;
                return new PlayerInput { AimPoint = r.Stand, Draw = draw, Move = new Core.Vec2(0, r.Step == AnglingStep.Fight ? r.Run * (r.Water.Trick == "yield" ? 1 : -1) : 0) };
            };
            for (int i = 0; i < 2400 && World.Rod != null; i++) yield return null;
            if (World.Rod != null) World.PutDownRod();
            Flow.Autopilot = Still;
            yield return Frames(30);
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            World.RehearseLanding(World.Angler.In(World.Place).Fish[1], 30);
            yield return Frames(40);
            Check(Flow.Screen == GameScreen.Talk && World.Landed != null, "what came up in " + World.Place + ": " + Flow.Screen);
            World.FreeCatch(); // before the board shuts, or it would go into the bag
            yield return CloseBoards();
            World.Heard.RemoveWhere(s => s.StartsWith("fish.", System.StringComparison.Ordinal));
            foreach (string s in kept) if (s.StartsWith("fish.", System.StringComparison.Ordinal)) World.Heard.Add(s);
            yield return Safe();
        }

        /// <summary>The cave with everything in it: laid out, looked at, carried about, and one night in the corner. Put back as it was.</summary>
        IEnumerator LivedIn()
        {
            if (World.Home == null) yield break;
            yield return Safe();
            Flow.Autopilot = Still;
            var kept = new List<string>(World.Heard);
            World.Heard.Add("cave_open");
            Core.Vec2 floor = World.Floor;
            foreach (PieceDef p in World.Home.Pieces)
                for (float y = 1; y < floor.Y - 0.8f && World.PieceAt(p.Id) == null; y += 0.4f)
                    for (float x = 1; x < floor.X - 1 && World.PieceAt(p.Id) == null; x += 0.4f)
                        World.RehearsePiece(p.Id, new Core.Vec2(x, y));
            Check(World.HomePieces.Count == World.Home.Pieces.Count, "everything finds a place: " + World.HomePieces.Count);
            yield return Frames(40);
            World.RehearseStand(World.CornerAt);
            yield return Frames(6);
            Check(World.WildThing == Core.World.HomeCorner, "the corner is in reach: " + World.WildThing);
            Flow.Press(GameAction.Interact);
            yield return Frames(6);
            Check(Flow.Screen == GameScreen.Talk, "the board of the corner");
            yield return CloseBoards();
            World.LiftPiece(HomeDef.Lantern);
            Check(World.HomeHeld != null, "something is in the hands");
            yield return Frames(40);
            World.DropHeld();
            World.RehearseTraces(2);
            World.SeeOffGuest(); // nobody hides while there is a guest
            World.WatchHome();
            Check(World.HomeWatch != null, "hidden in the corner");
            for (int i = 0; i < 6000 && World.HomeWatch != null; i++) yield return null;
            Check(World.HomeWatch == null, "the night is over");
            World.RehearsePuppet("stay");
            yield return Frames(30);
            World.Heard.RemoveWhere(s => s.StartsWith("home.", System.StringComparison.Ordinal));
            foreach (string s in kept) if (s.StartsWith("home.", System.StringComparison.Ordinal)) World.Heard.Add(s);
            if (!kept.Contains("cave_open")) World.Heard.Remove("cave_open");
            World.ForgetHomeLayout();
            yield return Safe();
        }

        /// <summary>The man who cuts names: a word with him in the field, and on the mountain one night of names, cut through to the end.</summary>
        IEnumerator NamesOnTheStone()
        {
            Place land = World.Place;
            if (World.Stele == null || land != Place.Plain && land != Place.Mount) yield break;
            yield return Safe();
            Flow.Autopilot = Still;
            World.RehearseHealth();
            var (man, stone) = World.SteleSpots(land);
            if (land == Place.Plain)
            {
                World.RehearseStele(0);
                World.RehearseStand(man + new Core.Vec2(0, -1));
                yield return Frames(20);
                Flow.Press(GameAction.Interact);
                yield return null;
                Check(World.TalkPartner == World.Stele.Person.Id && Flow.Screen == GameScreen.Talk, "the stonecutter: " + World.TalkPartner + ", " + Flow.Screen);
                yield return Frames(20);
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
                yield break;
            }
            var kept = new List<string>(World.Heard);
            World.RehearseDays(20); // nothing here may happen before the first day
            World.RehearseStele(3);
            World.RehearseStand(stone + new Core.Vec2(0, -0.7f));
            yield return Frames(30);
            Check(World.WildThing == Core.World.SteleSpotId, "the stone is in reach: " + World.WildThing);
            World.ShowStele();
            World.RehearseDays(World.SteleDue - World.Day);
            yield return Frames(30);
            Flow.Press(GameAction.Interact);
            yield return Frames(20);
            Check(Flow.Screen == GameScreen.Talk && Flow.TalkOptions.Count > 1, "the stone can be cut: " + Flow.Screen);
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            World.BeginReading();
            NameReading r = World.Reading;
            Check(r != null, "names are read");
            for (int i = 0; i < 9000 && World.Reading != null; i++)
            {
                World.RehearseHealth();
                if (!r.Own || World.PartOf(r) == ReadingPart.Gap) Flow.Press(GameAction.Interact);
                yield return null;
            }
            Check(World.SteleFreed, "the letters are gone after " + r.Calls + " names, " + r.Slips + " answered");
            yield return Frames(30);
            Check(Flow.Screen == GameScreen.Talk && Flow.TalkOptions.Count > 1, "somebody waits for a name: " + Flow.Screen);
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            World.Heard.RemoveWhere(s => s.StartsWith("stele", System.StringComparison.Ordinal));
            foreach (string s in kept) if (s.StartsWith("stele", System.StringComparison.Ordinal)) World.Heard.Add(s);
            yield return Safe();
        }

        /// <summary>The ground of this land is asked for its force, it is let go at something, given back, and whoever collects is sent away.</summary>
        IEnumerator WhereTheGroundListens()
        {
            if (World.Terrain == null || !World.InLand) yield break;
            yield return Safe();
            Flow.Autopilot = Still;
            Place land = World.Place;
            World.RehearseHealth();
            if (land == Place.Plain)
            {
                World.RehearseStand(World.LieSpot(land, World.TeacherSpot) + new Core.Vec2(0, -1.1f));
                yield return Frames(10);
                Flow.Press(GameAction.Interact);
                yield return null;
                Check(World.TalkPartner == World.Terrain.Teacher.Id && Flow.Screen == GameScreen.Talk, "the woman with the soil: " + World.TalkPartner + ", " + Flow.Screen);
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            }
            World.RehearseBorrowing(); // the other lands may come before hers
            var held = new List<Place>(World.LandsHeld);
            World.LandsHeld.Clear();
            World.LandsOwed.Remove(land);
            foreach (bool back in new[] { false, true })
            {
                World.RehearseLie(back ? 1 : 0);
                World.RehearseQi();
                yield return Frames(20);
                Check(World.HasFoundLie(land, back ? 1 : 0), "the place shows itself in " + land);
                Flow.Press(GameAction.Interact);
                yield return Frames(2);
                Check(Flow.Screen == GameScreen.Talk && Flow.TalkOptions.Count > 1, "it can be asked in " + land);
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
                World.RehearseQi();
                if (back) World.RepayLand(); else World.Borrow();
                Check(World.Tread != null, (back ? "given back in " : "borrowed in ") + land);
                for (int i = 0; i < 150 && World.Tread != null; i++) { World.RehearseHealth(); yield return null; }
                if (World.Tread != null) World.RehearseTreadDone();
                yield return Frames(10);
                Check(World.LandsHeld.Contains(land) != back || World.Tread == null, "trodden to the end in " + land);
                if (back) break;
                if (!World.LandsHeld.Contains(land)) World.RehearseHeld(land);
                Flow.Press(GameAction.Land);
                yield return Frames(4);
                Check(World.LandWorks.Count > 0 && World.LandsOwed.ContainsKey(land), "let go in " + land);
                for (int i = 0; i < 700 && World.LandWorks.Count > 0; i++) yield return null;
            }
            World.LandsOwed.Clear();
            World.LandsHeld.Clear();
            World.LandsHeld.AddRange(held);
            Flow.Autopilot = Still;
            yield return Safe();
        }

        /// <summary>To sleep on a pillow: every kind of room, everything that walks there, every law, all three knots, one thing taken and one door gone through.</summary>
        IEnumerator OnThePillows()
        {
            if (World.Dreams == null || !World.AtPlain) yield break;
            yield return Safe();
            World.RehearseHealth();
            World.RehearseStand(World.PillowsAt + new Core.Vec2(-0.5f, -0.6f));
            yield return Frames(10);
            Flow.Press(GameAction.Interact);
            yield return null;
            Check(World.HasSeen("pillows") && World.TalkPartner == World.Dreams.Seller.Id && Flow.Screen == GameScreen.Talk, "the woman with the pillows: " + World.TalkPartner + ", " + Flow.Screen);
            if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            yield return Safe();
            float longest = 0;
            int number = 1;
            foreach (string whose in new[] { "nobody", "lampman", "noodle", "lanternsmith" })
            {
                World.RehearseDream(whose, 3, number++);
                float last = Time.realtimeSinceStartup;
                for (int i = 0; i < 20; i++) { yield return null; float now = Time.realtimeSinceStartup; longest = Mathf.Max(longest, now - last); last = now; }
                Check(World.Dreaming && World.Place == Place.Dream, "asleep on the pillow of " + whose);
                if (!World.Dreaming) yield break;
                Flow.Autopilot = w =>
                {
                    Shape near = null;
                    foreach (Shape s in w.Dream.Shapes) if (s.Alive && (near == null || Core.Vec2.Distance(s.Position, w.PlayerPos) < Core.Vec2.Distance(near.Position, w.PlayerPos))) near = s;
                    Core.Vec2 to = near == null ? Core.Vec2.Zero : near.Position - w.PlayerPos;
                    return new PlayerInput { AimPoint = near == null ? World.DreamMiddle : near.Position, Move = to.Length > 1 ? to.NormalizedOr(Core.Vec2.Zero) : Core.Vec2.Zero, Press = near != null && to.Length < 1.4f ? Command.Slash : w.TimeMs % 1500 < 20 ? Command.Dash : Command.None };
                };
                if (whose == "nobody")
                    foreach (DreamRoom room in new[] { DreamRoom.Waves, DreamRoom.Lamp, DreamRoom.Shards, DreamRoom.Falling, DreamRoom.Quiet })
                    {
                        World.RehearseRoom(room);
                        World.Dream.Laws.Clear();
                        World.Dream.Laws.Add((DreamLaw)(1 + (int)room));
                        if (room == DreamRoom.Falling) World.Dream.Laws.Add(DreamLaw.Mirror);
                        foreach (string boon in DreamBoons.All) World.RehearseBoon(boon);
                        if (room == DreamRoom.Waves) foreach (ShapeKind kind in new[] { ShapeKind.Cutter, ShapeKind.Caller, ShapeKind.Rusher, ShapeKind.Heavy, ShapeKind.Weeper }) World.RehearseShape(kind, new Core.Vec2(3 + 3 * (int)kind, 6));
                        for (int i = 0; i < 240 && World.Dreaming; i++) { World.RehearseHealth(); yield return null; }
                        Check(World.Dreaming && World.Dream.Kind == room, "a room of " + room);
                        if (!World.Dreaming) yield break;
                    }
                World.RehearseRoom(DreamRoom.Knot);
                for (int i = 0; i < 420 && World.Dreaming; i++) { World.RehearseHealth(); yield return null; }
                Flow.Autopilot = Still;
                Check(World.Dreaming && World.Dream.Kind == DreamRoom.Knot, "the knot of " + whose);
                if (!World.Dreaming) yield break;
                World.RehearseRoom(DreamRoom.Waves);
                yield return Frames(4);
                World.Dream.Room = 1;
                World.RehearseClear();
                World.RehearseStand(World.DreamMiddle);
                yield return Frames(6);
                Flow.Press(GameAction.Interact);
                yield return Frames(4);
                Check(Flow.Screen == GameScreen.Talk, "what the light holds: " + Flow.Screen);
                Flow.Press(GameAction.Choice1);
                yield return Frames(4);
                Check(World.Dream.Phase == DreamPhase.Doors && World.Dream.Doors.Count == 2, "two doors: " + World.Dream.Phase);
                Flow.Press(GameAction.Map);
                yield return Frames(4);
                Check(Flow.Screen == GameScreen.Talk, "the rules of this night on a board");
                yield return CloseBoards();
                World.RehearseStand(World.DreamDoorway);
                yield return Frames(6);
                World.WakeEarly();
                yield return Frames(10);
                Check(!World.Dreaming && World.AtPlain, "awake again, not in " + World.Place);
                yield return Safe();
            }
            report.AppendLine($"      falling asleep, the longest frame took {longest * 1000:0} ms");
        }

        /// <summary>Over in the red boat: every place, every lamp, one of each kind that has no name, and the road with those who follow a light.</summary>
        IEnumerator OnTheFarBank()
        {
            if (World.Nether == null || !World.AtPlain) yield break;
            yield return Safe();
            World.RehearseHealth();
            World.RehearseStand(World.FordAt);
            yield return Frames(10);
            Flow.Press(GameAction.Interact);
            yield return null;
            Check(World.WildThing == "ford" && Flow.Screen == GameScreen.Talk, "the red boat: " + World.WildThing + ", " + Flow.Screen);
            yield return CloseBoards();
            World.RehearseNether();
            float last = Time.realtimeSinceStartup, longest = 0;
            for (int i = 0; i < 40; i++) { yield return null; float now = Time.realtimeSinceStartup; longest = Mathf.Max(longest, now - last); last = now; }
            report.AppendLine($"      going over, the longest frame took {longest * 1000:0} ms");
            Check(World.AtNether, "on the far bank, not " + World.Place);
            if (!World.AtNether) yield break;
            World.RehearseWarmth();
            yield return AtTheWater();
            yield return AtTheBoard();
            yield return InTheTent();
            foreach (LandmarkDef l in World.Nether.Landmarks)
            {
                yield return Safe();
                World.RehearseWarmth();
                World.RehearseStand(World.LandMap.Ground.Points[l.Id]);
                yield return Frames(10);
                Check(World.HasSeen(l.Id), "found " + l.Id);
                Flow.Press(GameAction.Interact);
                yield return null;
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            }
            for (int i = 0; i < World.Nether.Posts; i++)
            {
                yield return Safe();
                World.RehearseStand(World.PostAt[i]);
                yield return Frames(6);
                Flow.Press(GameAction.Interact);
                yield return Frames(6);
                Check(World.IsPostLit(i), "lamp " + i + " by the path: " + World.WildThing);
                if (Flow.Screen == GameScreen.Talk) yield return CloseBoards();
            }
            Core.Vec2 dark = World.LandMap.Ground.Points[NetherDef.Bridge];
            foreach (NamelessKind kind in new[] { NamelessKind.Drifter, NamelessKind.Mourner, NamelessKind.Runner })
            {
                yield return Safe();
                World.RehearseWarmth();
                World.RehearseStand(dark);
                Nameless x = World.RehearseNameless(kind, World.PlayerPos + new Core.Vec2(2.3f, 0));
                int called = World.NamesCalled;
                Flow.Autopilot = w => new PlayerInput { AimPoint = x.Position, Press = w.ClingingNow > 0 ? Command.Dash : Command.None };
                for (int i = 0; i < 1500 && World.NamesCalled == called && World.AtNether; i++) { World.RehearseHealth(); yield return null; }
                Check(World.NamesCalled > called, kind + " remembers a name");
                Flow.Autopilot = Still;
            }
            World.RehearseWarmth();
            yield return FaunaHere();
            World.RehearseWarmth();
            yield return WhereTheGroundListens();
            World.RehearseWarmth();
            World.CoverLamp();
            yield return Frames(30);
            Check(World.LampCovered, "a sleeve over the lamp");
            World.CoverLamp();
            yield return LookAtMap();
            yield return Safe();
            World.Crowd.Clear();
            World.RehearseWarmth();
            World.RehearseStand(World.LandMap.Ground.Gates[Place.Plain]);
            yield return Frames(10);
            Flow.Press(GameAction.Interact);
            yield return Frames(10);
            Check(World.AtPlain, "back over the water, not " + World.Place);
        }

        /// <summary>Up out of the plain, over the edge on the sword, one of everything that is met up there, and down again.</summary>
        IEnumerator AmongTheIslands()
        {
            for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
            Flow.Autopilot = Still;
            World.RehearseQi();
            World.RehearseStand(World.UpdraftAt);
            for (int i = 0; i < 10; i++) yield return null;
            Flow.Press(GameAction.Interact);
            yield return null;
            Check(World.WildThing == "updraft" && Flow.Screen == GameScreen.Talk, "the wind out of the field: " + World.WildThing + ", " + Flow.Screen);
            TalkOption up = null;
            foreach (TalkOption o in Flow.TalkOptions) if (o.Text == Flow.T("ui.sky.rise")) up = o;
            Check(up != null, "it carries: " + World.WhyNotRise);
            if (up == null) { Flow.Press(GameAction.Back); yield return null; yield break; }
            up.Pick();
            float last = Time.realtimeSinceStartup, longest = 0;
            for (int i = 0; i < 40; i++) { yield return null; float now = Time.realtimeSinceStartup; longest = Mathf.Max(longest, now - last); last = now; }
            report.AppendLine($"      going up, the longest frame took {longest * 1000:0} ms");
            Check(World.AtSky, "up among the islands, not " + World.Place);
            if (!World.AtSky) yield break;
            SkyDef sky = World.Sky;
            yield return AtTheWater();
            yield return AtTheBoard();
            yield return InTheTent();
            foreach (LandmarkDef l in sky.Landmarks)
            {
                World.RehearseStand(World.LandMap.Ground.Points[l.Id]);
                for (int i = 0; i < 10; i++) yield return null;
                Check(World.HasSeen(l.Id), "found " + l.Id);
                Flow.Press(GameAction.Interact);
                yield return null;
                if (Flow.Screen == GameScreen.Talk) Flow.Press(GameAction.Back);
                yield return null;
            }
            // One round against the crane: every ring, the streams, the clouds and the push.
            World.RehearseStand(World.LandMap.Ground.Points[SkyDef.Cranes]);
            for (int i = 0; i < 10; i++) yield return null;
            World.BeginRace();
            Check(World.Racing && World.Riding, "the race begins: " + World.WhyNotRise);
            Flow.Autopilot = w =>
            {
                Core.Vec2 to = w.Racing ? w.RaceRings[w.RaceRing] - w.PlayerPos : Core.Vec2.Zero;
                bool struck = w.SkyMarks.Exists(m => Core.Vec2.Distance(m.At, w.PlayerPos) < w.Sky.CloudReach + 1);
                return new PlayerInput { AimPoint = w.PlayerPos + w.PlayerFacing, Move = to.NormalizedOr(Core.Vec2.Zero), Press = struck ? Command.Dash : Command.None };
            };
            int rings = 0;
            for (int i = 0; i < 9000 && World.Racing && World.AtSky; i++) { World.RehearseQi(); World.RehearseHealth(); rings = Mathf.Max(rings, World.RaceRing); yield return null; }
            Check(World.AtSky && !World.Racing && rings > 2, "flown past " + rings + " rings");
            Flow.Autopilot = Still;
            if (World.Riding) World.RehearseStand(World.LandMap.Ground.Points[SkyDef.Cranes]);
            for (int i = 0; i < 10; i++) yield return null;
            if (World.Riding) yield return Tapped(Key.G);
            Check(!World.Riding, "down on the island");
            // After a kite until it tires.
            yield return Safe();
            World.RehearseQi();
            yield return Tapped(Key.G);
            Check(World.Riding && World.Kites.Count == 3, "off after a kite: " + Flow.Message);
            Flow.Autopilot = w => new PlayerInput { AimPoint = w.Kites[0].At, Move = (w.Kites[0].At - w.PlayerPos).NormalizedOr(new Core.Vec2(1, 0)), Press = w.SkyMarks.Exists(m => Core.Vec2.Distance(m.At, w.PlayerPos) < w.Sky.CloudReach + 1) ? Command.Dash : Command.None };
            for (int i = 0; i < 1800 && World.AtSky && !World.HasCaught(0); i++) { World.RehearseQi(); World.RehearseHealth(); yield return null; }
            Check(World.HasCaught(0), "the kite is caught: " + Flow.Message);
            Flow.Autopilot = Still;
            World.RehearseStand(World.LandMap.Ground.Points[SkyDef.Cranes]);
            yield return Frames(10);
            if (World.Riding) yield return Tapped(Key.G);
            yield return Safe();
            int awake = 0;
            while (awake < World.LandMap.Lairs.Count - 1 && (World.IsLairAsleep(awake) || World.IsLairEmpty(awake))) awake++;
            World.RehearseStand(World.LandMap.Lairs[awake].at + new Core.Vec2(1.5f, 0));
            for (int i = 0; i < 10; i++) yield return null;
            Check(World.Hunted, "a beast among the islands");
            Flow.Autopilot = CloseIn;
            for (int i = 0; i < 6000 && World.InTrial; i++) { World.RehearseHealth(); yield return null; }
            Check(World.AtSky && !World.InTrial, "beaten among the islands");
            Flow.Autopilot = Still;
            for (int i = 0; i < 600 && !World.IsSafePoint; i++) yield return null;
            yield return KinHere();
            yield return WhereTheGroundListens();
            if (World.AtMount) yield return NamesOnTheStone();
            yield return LookAtMap();
            World.RehearseGate(Place.Plain);
            yield return null;
            Flow.Press(GameAction.Interact);
            for (int i = 0; i < 10; i++) yield return null;
            Check(World.AtPlain, "back on the plain, not " + World.Place);
            // And once the short way: out over nothing with no qi left.
            yield return Safe();
            World.RehearseRise();
            yield return Frames(10);
            yield return Tapped(Key.G);
            Check(World.AtSky && World.Riding, "out over the edge: " + Flow.Message);
            Flow.Autopilot = w => new PlayerInput { AimPoint = w.PlayerPos + new Core.Vec2(1, 0), Move = new Core.Vec2(1, 0) };
            for (int i = 0; i < 600 && World.AtSky && World.Riding; i++) { World.RehearseHealth(); if (World.OverVoid) World.RehearseEmpty(); else World.RehearseQi(); yield return null; }
            Flow.Autopilot = Still;
            yield return Frames(20);
            Check(World.AtPlain && !World.Riding && World.PlayerAlive, "dug out down there: " + World.Place + ", " + Flow.Message);
            World.RehearseHealth();
        }

        IEnumerator LookAtMap()
        {
            Flow.Press(GameAction.Map);
            yield return null;
            Check(Flow.Screen == GameScreen.Map, "the map opens");
            Flow.Press(GameAction.Map);
            yield return null;
            Check(Flow.Screen == GameScreen.Play, "the map closes");
        }

        /// <summary>Every page of the book, a line followed, and the arrow that comes of it.</summary>
        IEnumerator LookInTheBook()
        {
            Flow.Press(GameAction.Book);
            yield return null;
            Check(Flow.Screen == GameScreen.Book, "the book opens, not " + Flow.Screen);
            for (int page = 0; page < 4 && Flow.Screen == GameScreen.Book; page++)
            {
                Flow.TurnPage((BookPage)page);
                for (int i = 0; i < Mathf.Max(1, Flow.BookLines.Count); i++)
                {
                    Flow.PointLine(i);
                    yield return null;
                    string wrong = root.hud.BookProblem();
                    if (wrong != null) Check(false, "the book, page " + (BookPage)page + ": " + wrong);
                }
            }
            Check(Flow.CountOf(BookPage.Learned) > 0, "something was learned by now");
            Flow.TurnPage(BookPage.Open);
            int far = -1;
            for (int i = 0; i < Flow.BookLines.Count; i++) if (Flow.BookLines[i].Where != null) { far = i; break; }
            if (far >= 0)
            {
                Flow.PointLine(far);
                Flow.FollowLine();
                yield return null;
                Check(World.Pinned != null, "a line is followed");
            }
            Flow.Press(GameAction.Book);
            yield return Frames(4);
            Check(Flow.Screen == GameScreen.Play, "the book closes");
            if (World.Pinned != null) World.FollowLine(null);
            yield return null;
        }

        /// <summary>Whatever climbs aboard is fought; after that, to the bow.</summary>
        static PlayerInput Crossing(World w)
        {
            if (!w.ShadeHere) return new PlayerInput { AimPoint = w.PlayerPos + w.PlayerFacing, Move = Toward(w, w.CanLand ? w.Opening.Bow : w.Opening.Start, 0.6f) };
            Core.Vec2 to = w.ShadePos - w.PlayerPos;
            bool raised = w.Shade == ShadePhase.Telegraph && to.Length < w.Foe.Range + 0.5f;
            return new PlayerInput { AimPoint = w.ShadePos, Move = raised ? to * -1 : to.Length > 1.2f ? to : Core.Vec2.Zero, Press = raised ? w.ShadeElapsedMs > 500 ? Command.Dash : Command.None : to.Length < 1.5f && w.Action == PlayerAction.None ? Command.Slash : Command.None };
        }

        /// <summary>Past his line and round his blows, puts the lamp out with the sword and lights it again for him.</summary>
        static PlayerInput Truce(World w)
        {
            Core.Vec2 lamp = w.Tuning.Lamp, away = w.PlayerPos - w.DuelistPos, side = new Core.Vec2(-w.DuelistFacing.Y, w.DuelistFacing.X);
            var input = new PlayerInput { AimPoint = lamp };
            if (w.Duelist == DuelistState.Peace) return input;
            bool swings = w.Duelist == DuelistState.Telegraph || w.Duelist == DuelistState.Lunge;
            if (swings && away.Length < 5)
            {
                input.Move = away.X * side.X + away.Y * side.Y >= 0 ? side : side * -1;
                if (w.Duelist == DuelistState.Lunge || w.DuelistElapsedMs > w.DuelistTelegraphMs - 80) input.Press = Command.Dash;
                return input;
            }
            if (w.Action != PlayerAction.TendLamp) input.Move = Toward(w, lamp, 1);
            input.Press = w.CanTendLamp ? Command.Tend : w.LampLit && Core.Vec2.Distance(w.PlayerPos, lamp) < 7 ? Command.Skill : Command.None;
            return input;
        }

        /// <summary>Out of marked ground, then at the shade while it recovers.</summary>
        static PlayerInput Dodge(World w)
        {
            var input = new PlayerInput { AimPoint = w.ShadeHere ? w.ShadePos : w.PlayerPos + new Core.Vec2(1, 0) };
            Bolt near = w.Bolts.Find(b => b.Locked && Core.Vec2.Distance(b.Position, w.PlayerPos) < w.Way.BoltRadius + 0.25f);
            float gap = Core.Vec2.Distance(w.ShadePos, w.PlayerPos);
            if (near != null)
            {
                // The side with the most room, away from every mark: from some bolt on they come in twos.
                float best = float.MinValue;
                for (int i = 0; i < 16; i++)
                {
                    var way = new Core.Vec2(Mathf.Cos(i * Mathf.PI / 8), Mathf.Sin(i * Mathf.PI / 8));
                    Core.Vec2 to = w.PlayerPos + way * 1.5f;
                    float room = 3;
                    foreach (Bolt b in w.Bolts) if (b.Locked) room = Mathf.Min(room, Core.Vec2.Distance(b.Position, to));
                    room = room * 4 - Core.Vec2.Distance(new Core.Vec2(10, 3), to) * 0.3f;
                    if (room > best) { best = room; input.Move = way; }
                }
            }
            else if (w.Shade == ShadePhase.Telegraph && gap < w.Foe.Range + 0.3f)
            {
                input.Move = (w.PlayerPos - w.ShadePos).NormalizedOr(new Core.Vec2(1, 0));
                if (w.ShadeElapsedMs > w.Foe.TelegraphMs - 80) input.Press = Command.Dash;
            }
            else if (w.ShadeHere && gap < w.Tuning.SlashRange) input.Press = w.Action == PlayerAction.None ? Command.Slash : Command.None;
            else if (w.Shade == ShadePhase.Recover) input.Move = (w.ShadePos - w.PlayerPos).NormalizedOr(Core.Vec2.Zero);
            else input.Draw = w.Sparks.Exists(s => Core.Vec2.Distance(s.Position, w.PlayerPos) < w.Way.SparkReach);
            return input;
        }

        static PlayerInput Still(World w) => new PlayerInput { AimPoint = w.PlayerPos + w.PlayerFacing };
        static Core.Vec2 Toward(World w, Core.Vec2 spot, float near) => Core.Vec2.Distance(w.PlayerPos, spot) > near ? (spot - w.PlayerPos).NormalizedOr(Core.Vec2.Zero) : Core.Vec2.Zero;

        IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        /// <summary>Holds the picture on the frame where the condition became true.</summary>
        IEnumerator Until(Func<World, bool> stop, int frames = 3600) { for (int i = 0; i < frames && !stop(World); i++) yield return null; }

        IEnumerator Shot(string name)
        {
            if (Application.isBatchMode) yield break; // without a window no frame ever ends
            yield return new WaitForEndOfFrame();
            Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }

        void Tap(GameAction a) => Flow.Press(a);

        // ---- check ----

        IEnumerator CheckRun()
        {
            if (Directory.Exists(Path.GetDirectoryName(SavePath))) Directory.Delete(Path.GetDirectoryName(SavePath), true);
            Flow.ToggleSound();
            FixedStep = 1 / 60f;
            QualitySettings.vSyncCount = 0;
            UnityEngine.Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keys = InputSystem.AddDevice<Keyboard>("check keyboard");
            var mouse = InputSystem.AddDevice<Mouse>("check mouse");
            void Hold(params Key[] down) => InputSystem.QueueStateEvent(keys, new KeyboardState(down));
            void Point(Vector2 world, bool left = false, bool right = false)
            {
                var s = new MouseState { position = root.stage.WindowOf(world) };
                if (left) s = s.WithButton(MouseButton.Left);
                if (right) s = s.WithButton(MouseButton.Right);
                InputSystem.QueueStateEvent(mouse, s);
            }

            yield return Frames(10);
            Check(UnityEngine.Screen.width == 1600 && UnityEngine.Screen.height == 900, "Cửa sổ 1600×900 (" + UnityEngine.Screen.width + "×" + UnityEngine.Screen.height + ")");
            yield return Shot("01-huong-dan");

            // Real key and mouse events, through the same bindings a player uses.
            Hold(Key.Enter);
            yield return Frames(2);
            Hold();
            yield return Frames(2);
            Check(Flow.Screen == GameScreen.Play, "Phím bất kỳ rời màn hướng dẫn");
            Core.Vec2 from = World.PlayerPos;
            Hold(Key.D);
            yield return Frames(30);
            Hold();
            yield return Frames(2);
            Check(Mathf.Abs(World.PlayerPos.X - from.X - 2) < 0.2f, "Giữ phím D nửa giây đi khoảng 2 đơn vị (" + (World.PlayerPos.X - from.X).ToString("0.00") + ")");
            Point(World.PlayerPos.ToUnity() + Vector2.left * 2);
            yield return Frames(2);
            Check(World.PlayerFacing.X < -0.9f, "Trỏ chuột sang trái thì nhân vật quay trái");
            Point(World.PlayerPos.ToUnity() + Vector2.left * 2, left: true);
            yield return Frames(2);
            Check(World.Action == PlayerAction.SlashWindup, "Chuột trái ra đòn chém");
            Point(World.PlayerPos.ToUnity() + Vector2.left * 2);
            yield return Frames(6);
            yield return Shot("02-chem");
            yield return Frames(40);
            Hold(Key.Space);
            yield return Frames(2);
            Check(World.Action == PlayerAction.Dash, "Space ra lướt");
            Hold();
            yield return Frames(40);
            Hold(Key.Escape);
            yield return Frames(2);
            Hold(Key.D);
            Core.Vec2 paused = World.PlayerPos;
            yield return Frames(20);
            Check(Flow.Screen == GameScreen.Pause && World.PlayerPos.Equals(paused), "Tạm dừng khóa di chuyển");
            yield return Shot("03-tam-dung");
            Hold();
            yield return Frames(2);
            Tap(GameAction.Back);
            Flow.Restart(); // out of his sight again, or the wardrobe stays shut
            Tap(GameAction.Inventory);
            Tap(GameAction.SwapOutfit);
            Tap(GameAction.SlotLeft);
            Tap(GameAction.Choice1);
            Tap(GameAction.Choice2);
            yield return Frames(3);
            yield return Shot("04-tu-do");
            AppearanceRecipe look = Flow.Session.Appearance;
            Check(look.OuterId == "outer.wide_sleeve" && look.HairId == "hair.topknot", "Tủ đồ đổi áo và tóc");
            Tap(GameAction.Inventory);
            yield return Frames(3);
            Check(Flow.Screen == GameScreen.Play && World.Action == PlayerAction.None, "Bấm chém trong tủ đồ không gây chém");
            InputSystem.RemoveDevice(keys);
            InputSystem.RemoveDevice(mouse);

            // The same fight in the clean and in the heavy scene, with clothes changing all the way through the second one.
            string[] logs = new string[2];
            for (int heavy = 0; heavy < 2; heavy++)
            {
                Flow.Restart();
                Flow.Session.Appearance.ReturningWindSkinId = "skin.returning_wind.ink_tide";
                root.stage.SetHeavy(heavy == 1);
                Flow.Autopilot = Fight;
                var log = new StringBuilder();
                Action read = () => { foreach (GameEvent e in World.Events) log.AppendLine(e.ToString()); };
                Flow.AfterTick += read;
                yield return Until(w => w.Duelist == DuelistState.Telegraph && w.DuelistElapsedMs >= 300);
                yield return Shot(heavy == 1 ? "06-bao-don-nhieu-hieu-ung" : "05-bao-don-canh-sach");
                yield return Until(w => w.DuelistLocked);
                if (heavy == 1) yield return Shot("07-khoa-huong");
                for (int i = 0; i < 2400 && !Flow.FightEnded; i++) { if (heavy == 1 && i % 7 == 0) Tap(GameAction.SwapOutfit); yield return null; }
                Flow.AfterTick -= read;
                logs[heavy] = log.ToString();
            }
            Check(logs[0].Length > 200 && logs[0] == logs[1], "Cảnh sạch và cảnh nhiều hiệu ứng, đồ đổi liên tục: nhật ký đòn giống hệt nhau");

            foreach (string skin in new[] { "skin.returning_wind.ink_tide", "skin.returning_wind.snow_crane" })
            {
                Flow.Autopilot = Fight;
                Flow.Restart();
                Flow.Session.Appearance.ReturningWindSkinId = skin;
                yield return Until(w => w.Sword == SwordLeg.Back);
                yield return Frames(9);
                yield return Shot(skin.EndsWith("ink_tide") ? "08-skin-mac-trieu" : "09-skin-hac-tuyet");
            }

            // A column between the two: the danger shape must show the safe gap behind it.
            Flow.Restart();
            var behind = new Core.Vec2(6.35f, 5.2f);
            Flow.Autopilot = w => new PlayerInput { AimPoint = w.DuelistPos, Move = w.Duelist == DuelistState.Idle ? new Core.Vec2(1, 0.1f) : Toward(w, behind, 0.12f) };
            yield return Until(w => w.Duelist == DuelistState.Telegraph && w.DuelistLocked && Mathf.Abs(w.DuelistPos.X - 7) < 2.2f && w.PlayerPos.X < 6.8f, 2400);
            yield return Shot("10-cot-chan-don");

            // Lose three times standing still: the same events every time, and one duelist.
            string first = null;
            bool same = true;
            for (int round = 0; round < 3; round++)
            {
                Flow.Autopilot = w => new PlayerInput { AimPoint = w.DuelistPos, Move = w.Duelist == DuelistState.Idle ? new Core.Vec2(1, 0) : Core.Vec2.Zero };
                Flow.Restart();
                var log = new StringBuilder();
                Action read = () => { foreach (GameEvent e in World.Events) log.AppendLine(e.ToString()); };
                Flow.AfterTick += read;
                yield return Until(w => !w.PlayerAlive);
                Flow.AfterTick -= read;
                Check(!World.PlayerAlive && World.Wounds.Count == 4, "Lần " + (round + 1) + ": đứng yên thua sau bốn lần trúng");
                first = first ?? log.ToString();
                same &= first == log.ToString();
            }
            Check(same, "Ba lần chơi lại cho cùng nhật ký");
            Check(FindObjectsByType<FigureRig>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 8, "Chơi lại không nhân đôi nhân vật trong cảnh");
            yield return Frames(90);
            yield return Shot("11-thua");
            Tap(GameAction.Retry);
            Check(World.PlayerAlive && World.TimeMs == 0 && World.DuelistHp == Flow.Tuning.DuelistMaxHp, "R sau khi thua mở trận mới");

            // The lamp: put it out with the flying sword, then light it again before he does.
            Flow.Restart();
            var spot = new Core.Vec2(8.6f, 7.4f);
            Core.Vec2 lamp = Flow.Tuning.Lamp;
            Flow.Autopilot = w => new PlayerInput
            {
                AimPoint = lamp, Move = Toward(w, spot, 0.15f),
                Press = w.LampLit && w.Duelist != DuelistState.Peace && Core.Vec2.Distance(w.PlayerPos, lamp) < 5.5f ? Command.Skill : w.CanTendLamp ? Command.Tend : Command.None
            };
            yield return Until(w => !w.LampLit, 1200);
            yield return Frames(8);
            yield return Shot("12-den-tat");
            yield return Until(w => w.Action == PlayerAction.TendLamp && w.ActionElapsedMs > 600, 1200);
            yield return Shot("13-thap-lai-den");
            yield return Until(w => w.Duelist == DuelistState.Peace, 1200);
            yield return Frames(30);
            yield return Shot("14-ha-dao");
            Check(World.Duelist == DuelistState.Peace && World.TimeMs < 60000, "Thắp lại đèn làm kẻ chặn bến thôi đánh, thử được dưới một phút (" + (World.TimeMs / 1000f).ToString("0.0") + " giây)");

            // Win in front of Luc Nghi after one wound, walk over, talk, save.
            Flow.Autopilot = w =>
            {
                float gap = Core.Vec2.Distance(w.PlayerPos, w.DuelistPos);
                if (w.Duelist == DuelistState.Idle) return new PlayerInput { AimPoint = w.DuelistPos, Move = new Core.Vec2(1, 0) };
                if (w.PlayerPos.X > 4.5f && w.Wounds.Count == 0) return new PlayerInput { AimPoint = w.DuelistPos, Move = new Core.Vec2(-1, 0.45f) };
                bool ready = w.Wounds.Count > 0;
                return new PlayerInput { AimPoint = w.DuelistPos, Move = gap > 1.3f && ready ? (w.DuelistPos - w.PlayerPos).NormalizedOr(Core.Vec2.Zero) : Core.Vec2.Zero, Press = ready && gap < 1.5f && w.Action == PlayerAction.None ? Command.Slash : Command.None };
            };
            Flow.Restart();
            yield return Until(w => w.Duelist != DuelistState.Idle);
            Tap(GameAction.Save);
            yield return null;
            Check(!File.Exists(SavePath), "F5 giữa trận chờ điểm an toàn");
            yield return Until(w => !w.DuelistAlive);
            yield return Until(w => w.IsSafePoint);
            yield return Frames(3);
            Check(File.Exists(SavePath), "Tự lưu khi trận kết thúc");
            yield return Frames(60);
            yield return Shot("15-thang");
            var beside = new Core.Vec2(3.2f, 7.4f);
            Flow.Autopilot = w => new PlayerInput { AimPoint = Flow.Tuning.FerrymanSpot, Move = Toward(w, beside, 0.1f) };
            yield return Until(w => w.CanTalkToFerryman && Core.Vec2.Distance(w.PlayerPos, beside) < 0.15f, 900);
            yield return Shot("16-ben-luc-nghi");
            Tap(GameAction.Interact);
            yield return Frames(3);
            Check(Flow.Screen == GameScreen.Talk && TalkLines.Key("luc_nghi", World.FerrymanMemories) == "talk.luc_nghi.saw_kill", "Lục Nghi nói theo điều đã thấy");
            yield return Shot("17-luc-nghi");
            Tap(GameAction.Interact);
            Flow.Autopilot = Still;
            Tap(GameAction.Save);
            File.WriteAllText(Path.Combine(Folder, "expected.json"), SaveCodec.Write(Flow.Session));
            Check(World.Wounds.Count == 1, "Bản lưu có một vết thương");
            root.hud.ShowStats = true;
            yield return Frames(70);
            yield return Shot("18-so-do");
            root.hud.ShowStats = false;
            yield return Sheet();

            foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(1900, 940) })
            {
                UnityEngine.Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
                yield return Frames(10);
                Flow.Autopilot = Fight;
                Flow.Restart();
                yield return Until(w => w.Duelist == DuelistState.Telegraph && w.DuelistElapsedMs >= 200);
                yield return Shot("20-" + UnityEngine.Screen.width + "x" + UnityEngine.Screen.height);
            }
        }

        /// <summary>Four facings, both outfits and both hair styles while standing, running, slashing, hurt and falling.</summary>
        IEnumerator Sheet()
        {
            const int Cols = 14, Rows = 8;
            var place = new GameObject("Sheet").transform;
            place.position = new Vector3(400, 0, 0);
            for (int row = 0; row < Rows; row++)
                for (int col = 0; col < Cols; col++)
                {
                    var f = (Facing)(row % 4);
                    var recipe = new AppearanceRecipe { OuterId = row < 4 ? "outer.ferry_short" : "outer.wide_sleeve", HairId = row % 4 < 2 == row < 4 ? "hair.loose_long" : "hair.topknot" };
                    int act = col / 2, step = col % 2;
                    float aim = f == Facing.Front ? -Mathf.PI / 2 : f == Facing.Back ? Mathf.PI / 2 : f == Facing.Left ? Mathf.PI : 0;
                    var p = new Pose { Facing = f, HasBlade = act != 4, Stride = col * 1.57f, Moving = act == 1 || act == 2, Time = col, Fallen = act == 6 ? 0.5f + 0.5f * step : 0, Wounds = act >= 5 ? 3 : 0, Flash = act == 5 && step == 1, Tending = act == 4 };
                    if (act == 3) { p.Reaching = true; p.BladeAngle = aim + 1 - 2 * step; } else p.BladeAngle = FigureRig.RestAngle(f);
                    FigureRig rig = FigureRig.Create(root.stage.bank, "sheet", place);
                    rig.Dress(Wardrobe.Player(Flow.Catalog, recipe));
                    rig.Show(new Vector2(col * 1.5f, -row * 1.72f), row, p);
                }
            var cam = new GameObject("Sheet camera").AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 1.72f * Rows / 2;
            cam.transform.position = new Vector3(400 + (Cols - 1) * 0.75f, -1.72f * (Rows - 1) / 2 + 0.72f, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.33f, 0.36f, 0.46f);
            var rt = new RenderTexture(2100, 1376, 24);
            cam.targetTexture = rt;
            yield return null;
            yield return new WaitForEndOfFrame();
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(Folder, "19-phuc-trang-bon-huong.png"), t.EncodeToPNG());
            Destroy(place.gameObject);
            Destroy(cam.gameObject);
            Destroy(t);
            rt.Release();
        }

        // ---- second process ----

        /// <summary>From the title: going on opens the old save, and somebody new finds a place of their own and leaves the old save alone.</summary>
        IEnumerator FromTheTitle(byte[] old)
        {
            foreach (string f in Directory.GetFiles(Path.GetDirectoryName(SavePath))) File.Delete(f);
            File.WriteAllBytes(SavePath, old);
            bool Same() { byte[] now = File.ReadAllBytes(SavePath); return Convert.ToBase64String(now) == Convert.ToBase64String(old); }
            void Choose(string key) { int row = Flow.Menu.FindIndex(e => e.Text == Flow.T("ui.menu." + key)); Check(row >= 0 && Flow.Menu[row].Open, "the title offers " + key); if (row >= 0) Flow.PickMenu(row); }
            Flow.Autopilot = null;
            Flow.Guided = true;
            Flow.GoTitle();
            yield return Frames(3);
            World before = World;
            Choose("continue");
            yield return Frames(5);
            Check(World != before && Flow.Screen == GameScreen.Play, "gone on with: " + World.Place + ", day " + World.Day + ", " + Flow.PlayerName + ", " + Flow.Message);
            Check(Same(), "opening it changed nothing in it");
            Flow.GoTitle();
            yield return Frames(3);
            Choose("new");
            for (int i = 0; i < 6 && Flow.Screen != GameScreen.Maker; i++) { Flow.Press(GameAction.Interact); yield return null; }
            Flow.Type("Lâm Dạ");
            Flow.Press(GameAction.Interact);
            yield return Frames(3);
            if (Flow.Screen == GameScreen.Help) { Flow.Press(GameAction.Back); yield return null; } // the few keys of the first minutes
            Check(Flow.Screen == GameScreen.Play && Flow.PlayerName == "Lâm Dạ", "somebody new, " + Flow.Screen);
            Flow.Guided = false;
            FixedStep = 0.05f;
            yield return ComeAshore(null);
            for (int i = 0; i < 6 && Flow.Screen == GameScreen.Talk; i++) { Flow.Press(GameAction.Back); yield return null; }
            yield return Safe();
            Flow.Autopilot = null;
            Flow.Guided = true;
            Tap(GameAction.Save);
            yield return Frames(60);
            Flow.Closing();
            string[] kept = Array.ConvertAll(Directory.GetFiles(Path.GetDirectoryName(SavePath), "*.json"), Path.GetFileName);
            Check(kept.Length > 1 && Array.Exists(kept, f => f != "slot1.json" && f != "settings.json"), "the new one is kept in a place of its own: " + string.Join(", ", kept) + ", " + Flow.Message);
            Check(Same(), "the old save is as it was");
        }

        IEnumerator LoadRun()
        {
            byte[] old = File.ReadAllBytes(SavePath);
            yield return null;
            Tap(GameAction.Back);
            Flow.Autopilot = Still;
            for (int turn = 0; turn < 2; turn++)
            {
                World before = World;
                Tap(GameAction.Load);
                yield return null;
                Check(World != before, (turn == 0 ? "opened: " : "opened again: ") + World.Place + ", day " + World.Day + ", " + World.Bag.Count + " things, " + Flow.PlayerName + ", " + Flow.Message);
                if (World == before) yield break;
                string kept = Encoding.UTF8.GetString(old), realm = System.Text.RegularExpressions.Regex.Match(kept, "\"realm\": *\"(\\w+)\"").Groups[1].Value, grown = System.Text.RegularExpressions.Regex.Match(kept, "\"progress\": *(\\d+)").Groups[1].Value;
                Check((realm == "" || World.Realm.ToString() == realm) && (grown == "" || World.Progress.ToString(CultureInfo.InvariantCulture) == grown), "still the same realm and progress: " + World.Realm + " " + World.Progress + ", was " + realm + " " + grown);
                for (int i = 0; i < 30; i++) yield return null;
                foreach (GameAction page in new[] { GameAction.Inventory, GameAction.Back })
                {
                    Tap(page);
                    for (int i = 0; i < 5; i++) yield return null;
                }
                Tap(GameAction.Save);
                string now = "\"schema\": " + SaveCodec.Schema + ",";
                for (int i = 0; i < 600 && !File.ReadAllText(SavePath).Contains(now); i++) yield return null;
                Check(File.ReadAllText(SavePath).Contains(now), "saved as schema " + SaveCodec.Schema + ", " + Flow.Screen + ", " + Flow.Message);
            }
            yield return FromTheTitle(old);
        }

        IEnumerator ResumeRun()
        {
            yield return Frames(5);
            Tap(GameAction.Back);
            Flow.Autopilot = Still;
            Tap(GameAction.Load);
            yield return Frames(3);
            string saved = File.ReadAllText(Path.Combine(Folder, "expected.json"));
            // The world clock runs on after a load, so compare a fresh reading of the file as well as the live state.
            LoadResult again = new SaveStore(SavePath, Flow.Tuning, Flow.Skill).Load();
            Check(again != null && !again.FromBackup && SaveCodec.Write(again.Session) == saved, "Tiến trình mới đọc lại đúng bản đã lưu");
            Check(!World.DuelistAlive && World.Wounds.Count == 1 && World.LastFight != null, "Vết thương và kết quả trận còn nguyên");
            Check(Flow.Session.Appearance.OuterId == again.Session.Appearance.OuterId && Flow.Session.Appearance.HairId == again.Session.Appearance.HairId, "Trang phục còn nguyên (" + Flow.Session.Appearance.OuterId + ", " + Flow.Session.Appearance.HairId + ")");
            Check(TalkLines.Key("luc_nghi", World.FerrymanMemories) == "talk.luc_nghi.saw_kill", "Lục Nghi vẫn nhớ điều đã thấy");
            yield return Frames(20);
            yield return Shot("21-tien-trinh-moi-nap-lai");
        }

        // ---- benchmark ----

        IEnumerator BenchRun()
        {
            string[] time = (Arg("-vdtime") ?? "30,60,3").Split(',');
            float warm = float.Parse(time[0], CultureInfo.InvariantCulture), lap = float.Parse(time[1], CultureInfo.InvariantCulture);
            int laps = int.Parse(time[2]);
            Flow.ToggleSound();
            int vsync = Arg("-vdvsync") == "0" ? 0 : 1;
            QualitySettings.vSyncCount = vsync;
            UnityEngine.Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            root.Meter = new FrameMeter(200000);
            Tap(GameAction.Back);
            Flow.Autopilot = Fight;
            yield return Frames(20);
            report.AppendLine($"{SystemInfo.processorType} | {SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceType} | RAM {SystemInfo.systemMemorySize} MB | VRAM {SystemInfo.graphicsMemorySize} MB");
            report.AppendLine($"{SystemInfo.operatingSystem} | nguồn: {SystemInfo.batteryStatus}, pin {SystemInfo.batteryLevel * 100:0}%");
            report.AppendLine($"{UnityEngine.Screen.width}×{UnityEngine.Screen.height} trong cửa sổ, màn hình {UnityEngine.Screen.currentResolution.refreshRateRatio.value:0} Hz, VSync {vsync}, Unity {Application.unityVersion}, {(Debug.isDebugBuild ? "bản phát triển" : "bản không gắn profiler")}");
            report.AppendLine($"Làm nóng {warm:0} giây, {laps} lượt × {lap:0} giây mỗi cảnh. 1% low = tốc độ trung bình của 1% khung chậm nhất.\n");
            ProfilerRecorder used = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory"), gfx = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory");
            ProfilerRecorder draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"), garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            string Mb(ProfilerRecorder r) => r.Valid && r.LastValue > 0 ? (r.LastValue / 1048576.0).ToString("0") + " MB" : "chưa đo được";
            string Number(ProfilerRecorder r) => r.Valid ? r.LastValue.ToString() : "chưa đo được";
            foreach (bool heavy in new[] { false, true })
            {
                root.stage.SetHeavy(heavy);
                Flow.Restart();
                yield return Loop(warm);
                for (int i = 1; i <= laps; i++)
                {
                    root.Meter.Reset();
                    int gc = GC.CollectionCount(0);
                    yield return Loop(lap);
                    FrameReport f = root.Meter.Read();
                    report.AppendLine($"{(heavy ? "Nhiều hiệu ứng" : "Cảnh sạch     ")} lượt {i}: TB {f.Fps:0.0} FPS | 1% low {f.Low1:0.0} | p95 {f.P95:0.00} ms | p99 {f.P99:0.00} ms | chậm nhất {f.Worst:0.0} ms | >33,3 ms: {f.Over33}/{f.Frames} | "
                        + (f.HasCpuGpu ? $"CPU {f.Cpu:0.00} ms, GPU {f.Gpu:0.00} ms" : "CPU/GPU chưa đo được") + $" | GC {GC.CollectionCount(0) - gc} lần, cấp phát mỗi khung {Number(garbage)} B | C# {GC.GetTotalMemory(false) / 1048576} MB, tổng {Mb(used)}, đồ họa {Mb(gfx)} | draw call {Number(draws)} | hạt {root.stage.Particles}, vệt máu {root.stage.Stains}");
                }
            }
            used.Dispose(); gfx.Dispose(); draws.Dispose(); garbage.Dispose();
        }

        IEnumerator Loop(float seconds)
        {
            for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;)
            {
                if (Flow.FightEnded && Flow.EndedFor > 1) Flow.Restart();
                yield return null;
            }
        }
    }
}
#endif
