using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The far bank in words: the boat, the market where nobody speaks loudly, and those who still have something to say.</summary>
    public sealed partial class GameFlow
    {
        /// <summary>How warm the hand still is, whether the lamp is covered, and how many have remembered. Null on this side.</summary>
        public string NetherLine
        {
            get
            {
                World w = World;
                if (!w.AtNether) return null;
                string s = Fill(T(w.LampCovered ? "ui.nether.line_covered" : "ui.nether.line_open"), (w.WarmthMilli + 999) / 1000, w.WarmthMost / 1000, w.NamesCalled);
                if (w.Leading) s += "\n" + Fill(T("ui.nether.line_kids"), w.KidsWithMe, VanDao.Core.World.KidCount);
                else if (w.ClingingNow > 0) s += "\n" + T("ui.nether.line_cling");
                return s;
            }
        }

        void SayFromNether(GameEvent e)
        {
            World w = World;
            switch (e.Kind)
            {
                case EventKind.LampShaded: case EventKind.LampBared: if (w.Heard.Add(e.Kind == EventKind.LampShaded ? "lamp_shaded" : "lamp_bared")) Say(e.Kind == EventKind.LampShaded ? "ui.nether.shaded" : "ui.nether.bared", 5); break;
                case EventKind.ColdNear: Say("ui.nether.cold", 4); break;
                case EventKind.NetherFaint: Say("ui.nether.faint", 9); break;
                case EventKind.NamelessNear: Say("ui.nether.first", 9); break;
                case EventKind.NamelessClings: if (w.Heard.Add("clung_once")) Say("ui.nether.clings", 5); break;
                case EventKind.NameRemembered:
                    Say("ui.nether.name_" + Math.Abs(e.Amount * 7 + e.Tag.Length) % 8, 4);
                    if (w.NameReward >= 0 && Array.IndexOf(w.Nether.Rewards, e.Amount) >= 0) Message += " " + T("ui.nether.reward_waits");
                    break;
                case EventKind.EscortBegan: Say("ui.nether.escort_begin", 8); break;
                case EventKind.KidHeld: Say("ui.nether.kid_held", 3); break;
                case EventKind.KidRan: Say("ui.nether.kid_ran", 5); break;
                case EventKind.KidBack: Say("ui.nether.kid_back", 3); break;
                case EventKind.KidsMissing: Say("ui.nether.kids_missing", 5); break;
                case EventKind.EscortEnded:
                    if (e.Tag == "back") { Say("ui.nether.escort_back", 5); break; }
                    Bar.Meet(w);
                    Board("ui.nether.over", Speak(T("ui.nether.end_" + e.Tag), null) + "\n\n" + Fill(T("ui.nether.gift"), NameOf(w.Goods.Find(VanDao.Core.World.PrizeOfNether(e.Tag)))), new List<TalkOption>());
                    break;
            }
        }

        void TouchFord()
        {
            World w = World;
            w.Hear("seen.ford");
            var list = new List<TalkOption>();
            if (w.CanCross) list.Add(new TalkOption { Text = w.FareOver == 0 ? T("ui.nether.cross_free") : Fill(T("ui.nether.cross"), w.FareOver), Pick = () => { Open(GameScreen.Play); w.CrossOver(); if (w.AtNether) Say(w.Heard.Add("nether_first") ? "ui.nether.enter_first" : "ui.wild.enter.nether", 9); } });
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.mark.ford", T("ui.nether.ford") + (w.FareOver == 0 ? "\n\n" + T("ui.nether.ford_lamp") : w.Coins < w.FareOver ? "\n\n" + T("ui.nether.ford_poor") : ""), list);
        }

        void AskTurnBack()
        {
            World w = World;
            Board("ui.nether.kids", T("ui.nether.turn_back"), new List<TalkOption>
            {
                new TalkOption { Text = T("ui.nether.do_turn_back"), Pick = () => { Open(GameScreen.Play); w.SendThemHome(); Say("ui.nether.escort_back", 5); } },
                new TalkOption { Text = T("ui.nether.go_on"), Pick = () => Open(GameScreen.Play) }
            });
        }

        void TouchNether(string thing)
        {
            World w = World;
            NetherDef d = w.Nether;
            if (thing.StartsWith("npost.", StringComparison.Ordinal))
            {
                bool all = w.LightPost(thing[6] - '0');
                Bar.Meet(w);
                if (all) Say("ui.nether.post_all", 9, " " + Fill(T("ui.nether.gift"), NameOf(w.Goods.Find(VanDao.Core.World.HandLamp))));
                else Say("ui.nether.post", 5, " " + Fill(T("ui.nether.post_count"), w.PostsLit, d.Posts));
                return;
            }
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            string title = "ui.mark." + thing, body = "ui.nether." + thing, end = w.NetherEnd;
            string text = T(body + (end != null && HasText(body + "." + end) ? "." + end : ".text"));
            switch (thing)
            {
                case NetherDef.Market:
                    if (w.CanSipBroth) Do(Fill(T("ui.nether.broth"), d.BrothCoins), () => { w.SipBroth(); Say("ui.nether.sipped", 4); });
                    break;
                case NetherDef.Well: case NetherDef.Field: case NetherDef.Bridge:
                    w.Hear("clue." + thing);
                    break;
                case NetherDef.Dike:
                    if (w.DikeEmpty) text = T(body + ".rung");
                    break;
                case NetherDef.Tower:
                    text += "\n\n" + Fill(T("ui.nether.names"), w.NamesCalled) + (w.NameReward < 0 && w.NamesCalled < d.Rewards[2] ? " " + Fill(T("ui.nether.names_next"), Array.Find(d.Rewards, x => x > w.NamesCalled)) : "");
                    break;
                case NetherDef.Hill:
                    if (!w.HeWaitsHere) break;
                    text = Speak(T("ui.nether.nhill.him"), null);
                    foreach (bool sorry in new[] { true, false })
                        Do(T(sorry ? "ui.nether.nhill.do_sorry" : "ui.nether.nhill.do_proud"), () =>
                        {
                            bool learned = w.SettleWithHim(sorry);
                            Bar.Meet(w);
                            Board(title, Speak(T(sorry ? "ui.nether.nhill.sorry" : "ui.nether.nhill.proud"), null) + (learned ? "\n\n" + T("ui.nether.nhill.learned") : ""), new List<TalkOption>());
                        });
                    break;
                case NetherDef.House:
                    if (end != null) break;
                    if (!w.RowerOwned) { text = T(body + (w.NetherCluesFound == 0 ? ".text" : ".hush")); break; }
                    if (!w.KidsMet) { text = T(body + ".knock"); Do(T("ui.nether.do_open"), () => { w.Hear("kids_told"); Narrate(title, "ui.nether.nhouse.open"); }); break; }
                    text = T(body + ".choose");
                    if (w.CanLead("home")) Do(T("ui.nether.do_home"), () => Sure(title, "home"));
                    if (w.CanLead("spread")) Do(Fill(T("ui.nether.do_spread"), d.SpreadYears), () => Sure(title, "spread"));
                    else text += "\n\n" + Fill(T("ui.nether.cannot_spread"), d.SpreadYears);
                    if (w.CanEndNether("stay")) Do(T("ui.nether.do_stay"), () => { w.StayThere(); Bar.Meet(w); Board(title, Speak(T("ui.nether.end_stay"), null) + "\n\n" + Fill(T("ui.nether.gift"), NameOf(w.Goods.Find(VanDao.Core.World.ChalkPin))), new List<TalkOption>()); });
                    else text += "\n\n" + Fill(T("ui.nether.cannot_stay"), d.StayPosts, w.PostsLit);
                    break;
            }
            Do(T("ui.wild.leave"), () => { });
            Board(title, text, list);
        }

        /// <summary>Once more before it starts, because after the ferry nothing can be taken back.</summary>
        void Sure(string title, string how)
        {
            World w = World;
            Board(title, Fill(T("ui.nether.sure_" + how), w.Nether.SpreadYears), new List<TalkOption>
            {
                new TalkOption { Text = T("ui.nether.do_lead"), Pick = () => { Open(GameScreen.Play); w.LeadThem(how); } },
                new TalkOption { Text = T("ui.nether.not_yet"), Pick = () => Open(GameScreen.Play) }
            });
        }

        string NetherTodo => NetherTodoFrom(World.AtNether);
        string NetherTodoFrom(bool there)
        {
            {
                World w = World;
                if (w.Nether == null) return null;
                if (w.Leading) return T("ui.nether.todo_escort");
                foreach (var m in VanDao.Core.World.Messages)
                {
                    if (w.MessageState(m.dead) == "asked" && !there && w.LivingFor(m.dead) is string id) return Fill(T("ui.nether.todo_tell"), Capital(LabelOf(id)));
                    if (w.MessageState(m.dead) == "told" && there) return Fill(T("ui.nether.todo_reply"), Capital(T("role." + m.dead)));
                }
                if (!there) return null;
                if (w.NameReward >= 0) return T("ui.nether.todo_names");
                if (w.NetherEnd == null)
                {
                    if (w.KidsMet) return T("ui.nether.todo_choose");
                    if (w.RowerOwned) return T("ui.nether.todo_house");
                    if (w.NetherCluesFound == 3) return T("ui.nether.todo_rower");
                }
                return w.PostsLit < w.Nether.Posts ? Fill(T("ui.nether.todo_posts"), w.PostsLit, w.Nether.Posts) : null;
            }
        }

        // ---- the people ----

        string NetherPersonLine(string id)
        {
            World w = World;
            if (!w.IsNetherFolk(id)) return null;
            string trade = w.PersonOf(id).Def.Trade, key = "talk." + trade + ".";
            if (Array.Exists(VanDao.Core.World.Messages, m => m.dead == trade))
            {
                string state = w.MessageState(trade);
                if (state != "done" && w.LivingFor(trade) == null) return T(key + "late");
                return T(key + (state == "none" ? "waiting" : state));
            }
            if (trade == NetherDef.Rower) return T(key + (w.NetherEnd ?? (w.RowerOwned ? "owned" : "waiting")));
            return T(key + "waiting");
        }

        void NetherChildOptions(string id, List<TalkOption> list)
        {
            for (int i = 0; i < VanDao.Core.World.KidCount; i++) { int k = i; list.Add(new TalkOption { Text = T("ui.nether.kid_" + k), Pick = () => SetLine(T("talk.latechild.kid_" + k), "nether_child") }); }
            list.Add(new TalkOption { Text = T("talk.ask.never_mind"), Pick = () => TalkTo(id) });
        }

        void NetherOptions(string id, List<TalkOption> list)
        {
            World w = World;
            NetherDef d = w.Nether;
            if (d == null || w.OnRiver || topic != null) return;
            void Do(string text, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act(), next) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }

            // Words from over there, to whoever they are for.
            foreach (var m in VanDao.Core.World.Messages)
            {
                string dead = m.dead;
                if (w.MessageState(dead) == "asked" && w.LivingFor(dead) == id) Do(T("talk.ask.nmsg_" + dead), () => { w.TellMessage(dead); return T("talk." + m.living + ".nmsg"); });
            }
            string end = w.NetherEnd;
            if (!w.IsHeir(id))
            {
                if (id == w.Plain.Who("peddler")) { Once(!w.HasSeen("ford"), "told.ford", "talk.ask.ford", "talk.peddler.ford"); return; }
                if (id == w.Plain.Who("dikekeeper")) { Once(end != null, "nether_told_dike", "talk.ask.nether_end", "talk.dikekeeper.nether_" + end); return; }
                if (id == w.Town.Who("captain")) { Once(end != null, "nether_told_captain", "talk.ask.nether_end", "talk.captain.nether_" + end); return; }
                if (id == w.Paths?.AbbotId) { Once(end != null, "nether_told_abbot", "talk.ask.nether_end", "talk.abbot.nether_" + end); return; }
            }
            if (!w.IsNetherFolk(id)) return;
            string trade = w.PersonOf(id).Def.Trade;
            switch (trade)
            {
                case NetherDef.LanternMother: case NetherDef.DikeSon: case NetherDef.NetMaker:
                    string state = w.MessageState(trade);
                    if (w.LivingFor(trade) != null && state == "none") Do(T("talk.ask.nmsg_take"), () => { w.TakeMessage(trade); return T("talk." + trade + ".asks"); });
                    if (state == "told") Do(T("talk.ask.nmsg_reply"), () => { w.BringReply(trade); return T("talk." + trade + ".hears") + "\n\n" + Fill(T("ui.nether.warmer"), d.ReplyWarmMs / 1000); });
                    Once(true, "nwhat." + trade, "talk.ask.nwhat_" + trade, "talk." + trade + ".what");
                    if (trade == NetherDef.LanternMother) Once(w.RowerOwned || w.NetherCluesFound > 1, "nmother_red", "talk.ask.nmother_red", "talk.lanternmother.red");
                    return;
                case NetherDef.Clerk:
                    if (w.NameReward >= 0) Do(T("talk.ask.nname_take"), () => { int i = w.TakeNameReward(); Bar.Meet(w); return T("talk.nameclerk.reward_" + i); });
                    Once(true, "nclerk_how", "talk.ask.nclerk_how", "talk.nameclerk.how");
                    Once(true, "nclerk_cut", "talk.ask.nclerk_cut", "talk.nameclerk.cut");
                    Once(w.NetherCluesFound > 0 && end == null, "nclerk_five", "talk.ask.nclerk_five", "talk.nameclerk.five");
                    return;
                case NetherDef.Rower:
                    if (end != null) { Once(true, "rower_knew", "talk.ask.rower_knew", "talk.rower.knew_" + end); return; }
                    Once(true, "rower_who", "talk.ask.rower_who", "talk.rower.who");
                    Once(true, "rower_lamp", "talk.ask.rower_lamp", "talk.rower.lamp");
                    Once(w.NetherCluesFound > 0, "rower_smoke", "talk.ask.rower_smoke", "talk.rower.smoke");
                    Once(w.NetherCluesFound == 3, "rower_owned", "talk.ask.rower_owned", "talk.rower.owns");
                    return;
                case NetherDef.LateGrown:
                    Once(true, "late_first", "talk.ask.late_first", "talk.lategrown.first");
                    Once(true, "late_others", "talk.ask.late_others", "talk.lategrown.others");
                    Once(w.Heard.Contains("late_others"), "late_her", "talk.ask.late_her", "talk.lategrown.her");
                    return;
                case NetherDef.LateChild:
                    Do(T("talk.ask.late_kids"), () => T("talk.latechild.which"), "nether_child");
                    Once(true, "late_school", "talk.ask.late_school", "talk.latechild.school");
                    Once(true, "late_her", "talk.ask.late_her", "talk.latechild.her");
                    return;
            }
        }
    }
}
