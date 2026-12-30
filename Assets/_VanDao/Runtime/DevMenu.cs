#if VANDAO_DEV
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using VanDao.Core;

namespace VanDao
{
    // -vdmenu <folder>: the title, the boards, the settings and a talk, with real mouse and key events, the way a player meets them. About a minute.
    public sealed partial class DevRun
    {
        Mouse hand;
        IEnumerator Click(Vector2 at, bool right = false)
        {
            InputSystem.QueueStateEvent(hand, new MouseState { position = at, delta = Vector2.one });
            yield return Frames(2);
            InputSystem.QueueStateEvent(hand, new MouseState { position = at }.WithButton(right ? MouseButton.Right : MouseButton.Left));
            yield return Frames(2);
            InputSystem.QueueStateEvent(hand, new MouseState { position = at });
            yield return Frames(2);
        }

        IEnumerator ClickOn(string key, string words = null)
        {
            words = words ?? Flow.T(key);
            bool there = root.hud.Where(words, out Vector2 at);
            Check(there, "something to click: " + words + ", on " + Flow.Screen);
            if (there) yield return Click(at);
        }

        void Fits(string what) => Check(root.hud.MenuProblem() == null, what + " fits: " + root.hud.MenuProblem());

        IEnumerator MenuRun()
        {
            if (Directory.Exists(Path.GetDirectoryName(SavePath))) Directory.Delete(Path.GetDirectoryName(SavePath), true);
            Flow.ToggleSound();
            FixedStep = 1 / 60f;
            UnityEngine.Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            hand = InputSystem.AddDevice<Mouse>("menu mouse");
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>("menu keyboard");
            Flow.Guided = true;
            Flow.GoTitle();
            for (int i = 0; i < 600 && !root.hud.TitleReady; i++) yield return null;
            yield return Frames(80);
            Check(root.hud.TitleReady && Flow.Screen == GameScreen.Title, "the title and its picture");
            Fits("the title");
            yield return Shot("menu-1-title");

            // Settings: every page, one slider, one key.
            yield return ClickOn("ui.menu.settings");
            Check(Flow.Screen == GameScreen.Settings, "the settings");
            foreach (SettingsTab tab in new[] { SettingsTab.Sound, SettingsTab.Picture, SettingsTab.Play, SettingsTab.Keys })
            {
                yield return ClickOn("ui.set.tab." + tab);
                Check(Flow.SettingsPage == tab, "the page " + tab);
                Fits("the page " + tab);
                yield return Shot("menu-2-" + tab);
            }
            for (int i = 0; i < 40; i++) { root.hud.Wheel(-1); yield return null; if (root.hud.MenuProblem() is string wrong) { Check(false, wrong); break; } }
            int row = Flow.SettingRows.FindIndex(r => r.Control == Control.Inventory);
            Flow.PointSetting(row, 0);
            root.hud.KeyPressed();
            yield return Frames(2);
            yield return Click(root.hud.PlaceOfKey(row, 0));
            Check(Flow.Listening, "a click waits for a key");
            yield return Tapped(Key.P);
            Check(!Flow.Listening && Flow.KeyOf(Control.Inventory) == "P", "the bag is on P now: " + Flow.SettingsNote);
            yield return Tapped(Key.Escape);
            Check(Flow.Screen == GameScreen.Title, "back at the title");

            // Somebody new, as far as the boat; then ashore by the short way.
            yield return ClickOn("ui.menu.new");
            for (int i = 0; i < 6 && Flow.Screen != GameScreen.Maker; i++) { Flow.Press(GameAction.Interact); yield return null; }
            Check(Flow.Screen == GameScreen.Maker, "somebody is made, now " + Flow.Screen);
            Flow.Type("Lâm Dạ");
            Flow.Press(GameAction.Interact);
            yield return Frames(3);
            if (Flow.Screen == GameScreen.Help) { Flow.Press(GameAction.Back); yield return null; } // the few keys of the first minutes
            Check(Flow.Screen == GameScreen.Play && Flow.PlayerName == "Lâm Dạ", "on the boat, " + Flow.Screen);
            Flow.Guided = false; // the old steps know only talks without pages
            yield return ComeAshore(null);
            Flow.Autopilot = Still;
            for (int i = 0; i < 6 && Flow.Screen == GameScreen.Talk; i++) { Flow.Press(GameAction.Back); yield return null; }
            yield return Safe();
            Flow.Guided = true;

            // A key counts while another one is held, as it is by everybody who walks.
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W)); yield return Frames(3);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W, Key.P)); yield return Frames(3);
            Check(Flow.Screen == GameScreen.Bag, "a key pressed while walking: " + Flow.Screen);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return Frames(3);
            yield return Tapped(Key.Escape);

            // A talk, a page at a time, with every word in its place; and the name over a head once it is known.
            int talks = 0, pages = 0;
            string trader = null;
            foreach (Villager v in World.Villagers)
            {
                if (World.CanTrade(v.Def.Id)) trader = v.Def.Id;
                if (talks == 4) continue;
                World.RehearseStand(World.WhereIs(v.Def.Id) + new Core.Vec2(-0.5f, -0.6f));
                yield return Frames(3);
                if (World.TalkPartner != v.Def.Id) continue;
                yield return Tapped(Key.E);
                if (Flow.Screen != GameScreen.Talk) continue;
                talks++;
                yield return Frames(40);
                if (talks == 1) yield return Shot("menu-3-talk");
                for (int i = 0; i < 40 && Flow.Screen == GameScreen.Talk && !Flow.CanAnswer; i++) { pages++; Flow.Press(GameAction.Interact); yield return Frames(2); }
                if (Flow.CanAnswer) { yield return Frames(3); Fits("a talk with answers"); if (talks == 1) yield return Shot("menu-4-answers"); }
                yield return Tapped(Key.Escape);
                Check(Flow.Screen == GameScreen.Play, "the talk ends");
            }
            Check(talks > 0 && pages > 0 && root.hud.TallestAnswers < 880, $"{talks} talks, {pages} presses, words up to {root.hud.TallestTalk:0}, answers up to {root.hud.TallestAnswers:0} of 900");
            yield return Frames(3);
            Check(root.hud.NamesShown > 0, "names over heads: " + root.hud.NamesShown);
            yield return Shot("menu-5-names");
            yield return Tapped(Key.L);
            Check(Flow.Screen == GameScreen.Log && Flow.Said.Count > 0, "what was said can be read again");
            yield return Tapped(Key.Escape);

            // The bag: right click, throw away, pick up; every thing has a menu that fits.
            World.RehearseBag(true);
            yield return Tapped(Key.P);
            Check(Flow.Screen == GameScreen.Bag && root.hud.BagProblem() == null, "P opens the bag " + root.hud.BagProblem());
            yield return Frames(2);
            foreach (Item it in World.Bag.ToArray())
            {
                Flow.OpenItemMenu(it);
                yield return null;
                if (Flow.ItemMenu == null || root.hud.MenuProblem() != null) { Check(false, "the menu of " + it.Def.Id + ": " + root.hud.MenuProblem()); break; }
                Flow.CloseItemMenu();
            }
            Item away = Flow.Unworn.Find(i => i.Def.Slot != null && World.WhyNotDrop(i) == null);
            Flow.PointAt(away);
            yield return Frames(2);
            yield return Click(root.hud.PlaceOfItem(away), true);
            Check(Flow.ItemMenu?.Item == away, "a right click opens the menu of " + away.Def.Id);
            yield return Shot("menu-6-bag");
            yield return ClickOn("ui.item.drop");
            Check(World.Dropped.Exists(d => d.Item == away) && !World.Bag.Contains(away), "it lies on the ground: " + Flow.Message);
            foreach (string board in new[] { "look", "skills", "map", "book", "bag" })
            {
                string label = null;
                foreach (Control c in new[] { Control.SwapOutfit, Control.Skills, Control.Map, Control.Book, Control.Inventory }) { string s = Flow.T("ui.boards." + board) + (board == "look" ? "" : "   " + Flow.KeyOf(c, true)); if (root.hud.Where(s, out _)) label = s; }
                Check(label != null, "the board " + board);
                if (label != null) yield return ClickOn(null, label);
                yield return Frames(2);
                Fits("the board " + board);
                if (board == "book") Check(Flow.Screen == GameScreen.Book && root.hud.BookProblem() == null, "the book by its tab: " + Flow.Screen + ", " + root.hud.BookProblem());
                if (board == "skills") { Check(root.hud.SkillsProblem() == null, "the skills fit: " + root.hud.SkillsProblem()); yield return Shot("menu-7-skills"); }
            }
            Check(Flow.Screen == GameScreen.Bag, "round the boards and back, now " + Flow.Screen);
            yield return Tapped(Key.Escape);
            yield return Frames(3);
            yield return Tapped(Key.E);
            Check(World.Bag.Contains(away), "picked up again: " + Flow.Message);

            // A trader.
            Check(trader != null, "somebody trades here");
            if (trader != null)
            {
                World.RehearseStand(World.WhereIs(trader) + new Core.Vec2(-0.5f, -0.6f));
                yield return Frames(3);
                yield return Tapped(Key.E);
                for (int i = 0; i < 40 && Flow.Screen == GameScreen.Talk && !Flow.CanAnswer; i++) { Flow.Press(GameAction.Interact); yield return Frames(2); }
                Pick("talk.ask.wares");
                yield return Frames(3);
                Check(Flow.Screen == GameScreen.Trade, "the board of " + trader);
                foreach (string side in new[] { "ui.trade.sell", "ui.trade.buy" })
                {
                    yield return ClickOn(side);
                    for (int i = 0; i < Flow.TradeLines.Count; i++) { Flow.PointTrade(i); root.hud.KeyPressed(); yield return null; if (root.hud.MenuProblem() is string wrong) { Check(false, side + ": " + wrong); break; } }
                }
                yield return ClickOn("ui.trade.sell");
                yield return Shot("menu-8-trade");
                int coins = World.Coins;
                Flow.Deal(0);
                Check(World.Coins > coins, "sold: " + Flow.TradeNote);
                yield return Tapped(Key.Escape);
                yield return Tapped(Key.Escape);
            }

            World.RehearseBag(false); // one of everything is more than a save believes
            // Kept in a place of the player's own, then the way back in from the title.
            yield return Safe();
            yield return Tapped(Key.Escape);
            Check(Flow.Screen == GameScreen.Pause, "the pause");
            yield return Frames(2);
            Fits("the pause");
            yield return ClickOn("ui.menu.save");
            yield return Frames(3);
            Fits("the saves");
            yield return Shot("menu-9-saves");
            Flow.PickCard(Flow.CardRow);
            yield return Frames(3);
            Check(File.Exists(SavePath), "saved: " + Flow.Message);
            int kept = World.Coins;
            Flow.GoTitle();
            yield return Frames(3);
            Fits("the title with somebody to go on with");
            yield return Shot("menu-10-continue");
            yield return ClickOn("ui.menu.continue");
            Check(Flow.Screen == GameScreen.Play && World.Coins == kept && Flow.PlayerName == "Lâm Dạ", "gone on with " + Flow.PlayerName);
            yield return Frames(20);
        }
    }
}
#endif
