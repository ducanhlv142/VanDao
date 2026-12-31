using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The boards at the six waters, the book of fish, and the old man who has never caught any of the six.</summary>
    public sealed partial class GameFlow
    {
        const string AnglerTopic = "angler_end";
        static readonly Place[] Waters = { Place.Plain, Place.Coast, Place.Town, Place.Mount, Place.Sky, Place.Nether };

        public string FishName(FishDef f) => T(f.Old ? "ui.fish.old." + f.Id : "item.fish." + f.Id);
        static string WaterKey(Place land) => land.ToString().ToLowerInvariant();
        string BaitName(string bait) => T("ui.fish.bait." + bait);

        // ---- at the bank ----

        string PoolPrompt => T(World.CatchesLeft(World.Place) > 0 ? "ui.prompt.fish" : "ui.prompt.fish_done");

        void OpenPool()
        {
            World w = World;
            Place land = w.Place;
            WaterDef water = w.Angler.In(land);
            var list = new List<TalkOption>();
            string text = T("ui.fish.water." + WaterKey(land)) + "\n\n";
            int left = w.CatchesLeft(land);
            if (left == 0) text += T("ui.fish.rest");
            else
            {
                text += Fill(T("ui.fish.left"), left) + " " + T("ui.fish.which");
                foreach (string bait in AnglingDef.Baits)
                {
                    if (!w.CanBait(bait)) continue;
                    string b = bait;
                    list.Add(new TalkOption { Text = Fill(T("ui.fish.do." + b), w.Angler.DropQi), Meant = true, Pick = () => { Open(GameScreen.Play); w.BeginAngling(b); } });
                }
            }
            if (w.HasTag(land)) text += "\n\n" + T(w.AnglerEnd == "again" ? "ui.fish.mark_again" : "ui.fish.mark");
            else if (w.OldMayCome(water)) text += "\n\n" + T("ui.fish.stirs");
            list.Add(new TalkOption { Text = T("ui.fish.book"), Meant = true, Pick = () => OpenFishBook(Array.IndexOf(Waters, land)) });
            list.Add(new TalkOption { Text = T("ui.fish.leave"), Meant = true, Pick = () => Open(GameScreen.Play) });
            Board("ui.mark.pool." + WaterKey(land), text, list);
        }

        /// <summary>One water to a page: what was caught, how long the longest was, and what little can be told of the rest.</summary>
        void OpenFishBook(int page)
        {
            World w = World;
            Place land = Waters[page];
            WaterDef water = w.Angler.In(land);
            string text = T("ui.fish.trick." + water.Trick);
            foreach (FishDef f in water.Fish)
                text += "\n\n" + (w.BestOf(f) == 0 ? "???  " + T("ui.fish.guess." + f.Id) : Fill(T("ui.fish.line"), FishName(f), w.BestOf(f), w.CountOf(f), T("ui.fish.likes." + f.Bait)) + (f.When == "any" ? "" : " " + T("ui.fish.when." + f.When)));
            text += "\n\n" + (w.HasTag(land) ? Fill(T(w.BestOf(water.Old) > 0 ? "ui.fish.old_line" : "ui.fish.old_lost"), FishName(water.Old), w.BestOf(water.Old)) : T(w.OldMayCome(water) ? "ui.fish.old_near" : "ui.fish.old_far"));
            var list = new List<TalkOption>
            {
                new TalkOption { Text = T("ui.fish.next"), Meant = true, Pick = () => OpenFishBook((page + 1) % Waters.Length) },
                new TalkOption { Text = T("ui.fish.prev"), Meant = true, Pick = () => OpenFishBook((page + Waters.Length - 1) % Waters.Length) }
            };
            if (w.Tags > 0) list.Add(new TalkOption { Text = Fill(T("ui.fish.tags"), w.Tags), Meant = true, Pick = () => OpenTags(page) });
            list.Add(new TalkOption { Text = T("ui.fish.leave"), Meant = true, Pick = () => Open(GameScreen.Play) });
            Board("ui.mark.pool." + WaterKey(land), Fill(T("ui.fish.kinds"), w.KindsCaught, 18) + " " + text, list);
        }

        void OpenTags(int page)
        {
            string text = T(World.AnglerEnd == "instead" ? "ui.fish.tags_instead" : "ui.fish.tags_text");
            foreach (Place land in Waters) if (World.HasTag(land)) text += "\n\n" + T("ui.fish.tag." + WaterKey(land));
            Board("ui.fish.tags_title", text, new List<TalkOption>
            {
                new TalkOption { Text = T("ui.fish.book"), Meant = true, Pick = () => OpenFishBook(page) },
                new TalkOption { Text = T("ui.fish.leave"), Meant = true, Pick = () => Open(GameScreen.Play) }
            });
        }

        /// <summary>What came out of the water, and what becomes of it.</summary>
        void OpenCatch()
        {
            World w = World;
            Catch c = w.Landed;
            if (c == null) return;
            var list = new List<TalkOption>();
            string text = Fill(T("ui.fish.got"), FishName(c.Def), c.Cm) + " " + T(c.Before == 0 ? "ui.fish.first" : c.Cm > c.Before ? "ui.fish.longest" : "ui.fish.shorter").Replace("{0}", c.Before.ToString());
            if (c.Def.Old)
            {
                bool had = w.HasTag(c.Land);
                text += "\n\n" + T("ui.fish.old." + c.Def.Id + ".story") + "\n\n" + (had ? T(w.AnglerEnd == "again" ? "ui.fish.old_new_tag" : "ui.fish.old_bare") : T("ui.fish.tag." + WaterKey(c.Land)));
                list.Add(new TalkOption { Text = T(had ? "ui.fish.do_free_old" : "ui.fish.do_tag"), Meant = true, Pick = () => Open(GameScreen.Play) });
                Board("ui.fish.caught", text, list);
                return;
            }
            text += "\n\n" + T("item." + c.Def.Item + ".story");
            bool again = w.CanBait(c.Bait);
            void Then(string key, bool keep, bool more) => list.Add(new TalkOption
            {
                Text = Fill(T(key), BaitName(c.Bait)), Meant = true,
                Pick = () =>
                {
                    if (keep) w.KeepCatch(); else w.FreeCatch();
                    Open(GameScreen.Play);
                    if (more && w.BeginAngling(c.Bait)) return;
                    Say(more || w.CatchesLeft(c.Land) == 0 ? "ui.fish.rest" : keep ? "ui.fish.kept" : "ui.fish.freed", 4);
                }
            });
            if (again && w.CatchesLeft(c.Land) > 1) Then("ui.fish.do_keep_more", true, true);
            if (again) Then("ui.fish.do_free_more", false, true);
            Then("ui.fish.do_keep", true, false);
            Then("ui.fish.do_free", false, false);
            Board("ui.fish.caught", text, list);
        }

        /// <summary>Whoever turns away from the board has not thrown anything away: the fish goes into the bag, and the tag comes off the old one.</summary>
        void SettleCatch()
        {
            World w = Session?.World;
            if (!(w?.Landed is Catch c)) return;
            if (c.Def.Old)
            {
                bool had = w.HasTag(c.Land);
                if (had) w.FreeCatch(); else w.TakeTag();
                Say(had ? "ui.fish.freed" : w.Tags == 6 ? "ui.fish.tag_last" : "ui.fish.tag_taken", 6);
                return;
            }
            bool keep = w.CatchesLeft(c.Land) > 0;
            if (keep) w.KeepCatch(); else w.FreeCatch();
            Say(keep ? "ui.fish.kept" : "ui.fish.freed", 4);
        }

        // ---- with the rod in hand ----

        string AnglingPrompt
        {
            get
            {
                AnglingStep s = World.Rod.Step;
                return s == AnglingStep.Bite ? T("ui.prompt.fish_strike") : null;
            }
        }

        /// <summary>One line on what the hands should be doing.</summary>
        public string AnglingHint
        {
            get
            {
                Angling r = World.Rod;
                if (r == null) return null;
                switch (r.Step)
                {
                    case AnglingStep.Ready: return T("ui.fish.hint.ready");
                    case AnglingStep.Wind: return T("ui.fish.hint.wind");
                    case AnglingStep.Fly: case AnglingStep.Wait: return T("ui.fish.hint.wait");
                    case AnglingStep.Nibble: return T("ui.fish.hint.nibble");
                    case AnglingStep.Bite: return T("ui.fish.hint.bite");
                }
                if (r.Tension > 0.85f) return T("ui.fish.hint.tight");
                if (r.Vigour <= 0) return T("ui.fish.hint.tired");
                if (r.Run == 0) return T("ui.fish.hint.reel");
                return T("ui.fish.hint." + (r.Water.Trick == "yield" ? "with_" : "against_") + (r.Run > 0 ? "up" : "down"));
            }
        }

        /// <summary>True when the key was for the rod, or for nothing at all while both hands hold it.</summary>
        bool PressAngling(GameAction a)
        {
            World w = World;
            if (w.Rod == null) return false;
            if (a == GameAction.Back || a == GameAction.SlotSwift) w.PutDownRod();
            else if (a == GameAction.Interact) w.Strike();
            return a != GameAction.Help;
        }

        void SayFromAngling(GameEvent e)
        {
            if (e.Kind == EventKind.FishFled) Say("ui.fish.fled." + e.Tag, 3);
            else if (e.Kind == EventKind.RodLowered) { if (e.Tag == "landed" || e.Tag == "old") OpenCatch(); else Say("ui.fish.end." + e.Tag, 4); }
        }

        // ---- the old man ----

        string AnglerLine(string id)
        {
            World w = World;
            if (!w.IsAngler(id)) return null;
            if (w.AnglerEnd is string end) return T("talk.angler.after_" + end);
            return T(w.Tags == 6 ? "talk.angler.waiting_six" : w.Tags > 0 ? "talk.angler.waiting_tag" : w.Heard.Contains("fish.told.tale") ? "talk.angler.waiting_again" : "talk.angler.waiting");
        }

        /// <summary>The next old one he could tell of: somewhere the player has been, and not caught yet.</summary>
        Place? NextOld { get { foreach (Place p in Waters) if (!World.HasTag(p) && World.HasBeen(p)) return p; return null; } }

        void AnglerOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (!w.IsAngler(id) || topic != null) return;
            void Do(string text, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Meant = next != null, Pick = () => SetLine(act(), next) }); }
            void Once(bool when, string flag, string key) { if (when && !w.Heard.Contains("fish.told." + flag)) Do(T("talk.ask.fish_" + key), () => { w.Hear("fish.told." + flag); return T("talk.angler." + key); }); }
            if (w.PrizeDue is int n && n > 0) Do(T("talk.ask.fish_prize"), () => { string got = w.TakePrize(); return T("talk.angler.prize_" + n) + "\n\n" + Fill(T("ui.road.got"), NameOf(w.Goods.Find(got))); });
            if (w.AnglerEnd is string end) { Once(true, "later_" + end, "later_" + end); return; }
            if (w.CanEndAngler) Do(T("talk.ask.fish_six"), () => T("talk.angler.six"), AnglerTopic);
            Once(true, "learn", "learn");
            Once(true, "tale", "tale");
            bool told = w.Heard.Contains("fish.told.tale");
            Once(told, "ever", "ever");
            Once(told, "who", "who");
            Once(w.Tags >= 1, "show", "show");
            Once(w.Tags >= 3 && w.Heard.Contains("fish.told.show"), "hand", "hand");
            if (told && NextOld is Place p) Do(Fill(T("talk.ask.fish_hint"), FishName(w.Angler.In(p).Old)), () => T("talk.angler.hint_" + WaterKey(p)));
        }

        /// <summary>What can be done with the sixth tag.</summary>
        void AnglerEnds(List<TalkOption> list)
        {
            World w = World;
            foreach (string how in AnglingDef.Ends)
            {
                string h = how;
                list.Add(new TalkOption
                {
                    Text = T("talk.ask.fish_" + h),
                    Pick = () =>
                    {
                        if (!w.EndAngler(h)) { Open(GameScreen.Play); return; }
                        SetLine(T("talk.angler.end_" + h) + "\n\n" + Fill(T("ui.road.got"), NameOf(w.Goods.Find(w.Angler.EndItems[h]))));
                    }
                });
            }
            list.Add(new TalkOption { Text = T("talk.ask.fish_not_yet"), Pick = () => SetLine(T("talk.angler.not_yet")) });
        }

        // ---- the book and the map ----

        string AnglerTodo
        {
            get
            {
                World w = World;
                if (w.Angler == null || !w.Heard.Contains("fish.tried") || w.AnglerEnd != null && w.PrizeDue == 0) return null;
                if (w.PrizeDue > 0) return T(w.AnglerAway ? "ui.fish.todo_away" : "ui.fish.todo_prize");
                if (w.Tags == 6) return T("ui.fish.todo_six");
                foreach (Place p in Waters) if (!w.HasTag(p) && w.HasBeen(p) && w.OldMayCome(w.Angler.In(p))) return Fill(T("ui.fish.todo_old"), T("ui.mark.pool." + WaterKey(p)));
                return Fill(T("ui.fish.todo"), w.KindsCaught, 18);
            }
        }
        /// <summary>Where to go for it: to him, or to the first water with something left in it.</summary>
        Place AnglerTodoAt
        {
            get
            {
                World w = World;
                if (w.PrizeDue > 0 || w.Tags == 6) return Place.Coast;
                foreach (Place p in Waters) if (!w.HasTag(p) && w.HasBeen(p) && w.OldMayCome(w.Angler.In(p))) return p;
                foreach (Place p in Waters) if (w.HasBeen(p) && w.KindsIn(w.Angler.In(p)) < 3) return p;
                return Place.Coast;
            }
        }

        IEnumerable<(string id, string name, Vec2 at, bool seen)> PoolMarks()
        {
            World w = World;
            Place land = w.Land.Def.Place;
            if (w.Angler?.In(land) != null && w.KnowsPool(land)) yield return ("pool", T("ui.mark.pool." + WaterKey(land)), w.PoolIn(land).stand, true);
        }
    }
}
