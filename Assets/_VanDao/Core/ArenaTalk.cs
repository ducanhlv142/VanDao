using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The stage in words: the steps up to it, the drum, the roll of names, and everybody who waits their turn.</summary>
    public sealed partial class GameFlow
    {
        public string ArenaName(string id) => id == VanDao.Core.World.PlayerId ? T("ui.arena.you") : id.StartsWith("hand.", StringComparison.Ordinal) ? T("ui.arena.who." + id.Substring(5)) : Capital(LabelOf(id));
        string ArenaName(ArenaEntrant e) => ArenaName(e.Id);
        static string RuleKey(ArenaRule r) => "ui.arena.rule." + r.ToString().ToLowerInvariant();

        // ---- on the plain ----

        string ArenaSpotPrompt => T(World.ArenaOpen ? "ui.prompt.arena.open" : "ui.prompt.arena.shut");

        void TouchArenaSpot()
        {
            World w = World;
            var list = new List<TalkOption>();
            void Do(string text, Action act, bool meant = false) => list.Add(new TalkOption { Text = text, Meant = meant, Pick = () => { Open(GameScreen.Play); act(); } });
            string end = w.DrumEnd, text;
            if (w.ArenaOpen)
            {
                text = T(w.ArenaVisits == 0 ? "ui.arena.gate.first" : "ui.arena.gate.again") + "\n\n" + T(RuleKey(w.RuleOf(w.ArenaCycle)));
                if (w.CanEnterArena) Do(T("ui.arena.enter"), w.EnterArena);
                else if (!w.CanStandInRing) text += "\n\n" + T("ui.arena.gate.not_now");
            }
            else
            {
                text = Fill(T(w.ArenaDone ? "ui.arena.gate.done" : "ui.arena.gate.shut"), w.DaysToArena);
                if (end != null) text += "\n\n" + T("ui.arena.gate.end_" + end);
                if (w.CanWaitForArena) Do(Fill(T("ui.arena.wait"), w.DaysToArena, w.Arena.WaitCoins), () => { w.WaitForArena(); Say("ui.arena.waited", 5); });
            }
            Do(T("ui.wild.leave"), () => { }, true);
            Board("ui.arena", text, list);
        }

        IEnumerable<(string id, string name, Vec2 at, bool seen)> ArenaMarks()
        {
            World w = World;
            const string id = VanDao.Core.World.ArenaSpot;
            if (w.Arena != null && w.Land.Def.Place == Place.Plain && (w.HasSeen(id) || w.HasHeardOf(id))) yield return (id, T("ui.mark.arena"), w.ArenaAt, w.HasSeen(id));
        }
        string ArenaTodo
        {
            get
            {
                World w = World;
                if (w.Arena == null || !w.HasSeen(VanDao.Core.World.ArenaSpot)) return null;
                string text = w.ArenaOpen ? T("ui.arena.todo.open") : Fill(T("ui.arena.todo.days"), w.DaysToArena);
                return w.CanEndDrum ? text + " " + T("ui.arena.todo.both") : w.DrumEnd == null && (w.Heard.Contains("arena.hers") || w.Heard.Contains("arena.his")) ? text + " " + T("ui.arena.todo.half") : text;
            }
        }

        /// <summary>People who heard how it went.</summary>
        void ArenaOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Arena == null || w.ArenaVisits == 0 || w.OnRiver || topic != null || w.IsHeir(id) || list.Count >= MaxOptions) return;
            string trade = w.PersonOf(id)?.Def.Trade;
            if (trade != "noodle" && trade != "healer" && trade != "porter" && trade != "dikekeeper") return;
            string how = w.ArenaTitles > 0 ? "won" : w.ArenaLast > 0 ? "some" : "none", flag = "arena.said." + trade + "." + how;
            if (!w.Heard.Contains(flag)) list.Add(new TalkOption { Text = T("talk.ask.arena_" + how), Pick = () => { w.Hear(flag); SetLine(T("talk." + trade + ".arena_" + how)); } });
        }

        // ---- up there ----

        public string ArenaLine => !World.AtArena || World.Contest == null ? null : Fill(T("ui.arena.line"), T("ui.arena.round_" + World.Contest.Round), World.Coins);

        string ArenaGoal
        {
            get
            {
                ArenaDay c = World.Contest;
                switch (c.Phase)
                {
                    case ArenaPhase.Watch: return Fill(T("ui.arena.goal.watch"), ArenaName(c.Now.A), ArenaName(c.Now.B));
                    case ArenaPhase.Over: return T(World.CanTakePrize ? "ui.arena.goal.prize" : "ui.arena.goal.over");
                    case ArenaPhase.Rest: return c.Now.Mine ? Fill(T("ui.arena.goal.mine"), ArenaName(c.Now.Foe)) : c.Me.Out ? T("ui.arena.goal.out") : Fill(T("ui.arena.goal.wait"), ArenaName(c.Now.A), ArenaName(c.Now.B));
                    default: return null;
                }
            }
        }
        string ArenaHint
        {
            get
            {
                World w = World;
                if (w.FoeOpen) return T("ui.arena.hint.open");
                if (w.OutShare > 0) return T("ui.arena.hint.out");
                return T("ui.arena.hint." + w.Contest.Rule.ToString().ToLowerInvariant());
            }
        }

        string ArenaPrompt
        {
            get
            {
                World w = World;
                if (w.Contest.Phase == ArenaPhase.Watch) return T("ui.prompt.arena.skip");
                string thing = w.ArenaThing;
                if (thing == null) return null;
                if (thing.StartsWith("one.", StringComparison.Ordinal)) return T("ui.prompt.arena.one") + ArenaName(thing.Substring(4));
                if (thing == "drum") return T(w.CanStepUp ? "ui.prompt.arena.step" : w.CanTakePrize ? "ui.prompt.arena.prize" : "ui.prompt.arena.drum");
                return T("ui.prompt.arena." + thing);
            }
        }

        /// <summary>True when the key was for the stage and nothing else.</summary>
        bool PressArena(GameAction a)
        {
            World w = World;
            if (!w.AtArena || w.Contest == null) return false;
            if (w.Contest.Phase == ArenaPhase.Fight) return a == GameAction.Interact || a == GameAction.Map;
            if (a == GameAction.Interact) { if (w.Contest.Phase == ArenaPhase.Watch) w.LookAway(); else TouchArena(); return true; }
            if (a == GameAction.Map) { Board("ui.arena.rules", T("ui.arena.rules.text") + "\n\n" + T(RuleKey(w.Contest.Rule)), new List<TalkOption>()); return true; }
            // The bag, the menu and the help work as everywhere. No blade before the drum.
            return a != GameAction.Back && a != GameAction.Help && a != GameAction.Inventory && a != GameAction.Log && a != GameAction.SlotSwift;
        }

        void TouchArena()
        {
            World w = World;
            string thing = w.ArenaThing;
            if (thing == null) return;
            var list = new List<TalkOption>();
            void Do(string text, Action act, bool meant = false) => list.Add(new TalkOption { Text = text, Meant = meant, Pick = () => { Open(GameScreen.Play); act(); } });
            if (thing.StartsWith("one.", StringComparison.Ordinal)) { OpenEntrant(w.Contest.Of(thing.Substring(4))); return; }
            switch (thing)
            {
                case "door":
                    bool early = w.Contest.Phase != ArenaPhase.Over;
                    Do(T("ui.arena.leave"), w.LeaveArena);
                    Do(T("ui.arena.stay"), () => { }, true);
                    Board("ui.arena", T(!early ? w.CanTakePrize ? "ui.arena.door.prize" : "ui.arena.door.over" : w.Contest.Me.Out ? "ui.arena.door.out" : "ui.arena.door.early"), list);
                    return;
                case "bench":
                    if (w.CanWatchBout) Do(T("ui.arena.rest"), () => { w.RestThrough(); });
                    Do(T("ui.wild.leave"), () => { }, true);
                    Board("ui.arena.bench", T(w.CanWatchBout ? w.Contest.Me.Out ? "ui.arena.bench.out" : "ui.arena.bench.text" : "ui.arena.bench.none"), list);
                    return;
                case "roll": OpenRoll(); return;
                case "drum": OpenDrum(); return;
            }
        }

        // ---- the drum ----

        string DrumTitle => World.DrumEnd == "late" ? World.BoyWay == null ? "ui.arena.drum.heir" : "ui.arena.drum.boy" : "ui.arena.drum";

        void OpenDrum()
        {
            World w = World;
            ArenaDay c = w.Contest;
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            string text;
            if (c.Phase == ArenaPhase.Over)
            {
                text = Fill(T(c.Champion.IsPlayer ? "ui.arena.drum.you" : "ui.arena.drum.over"), ArenaName(c.Champion));
                if (w.PurseOf(c.Me.Wins) > 0) text += "\n\n" + Fill(T("ui.arena.drum.purse"), w.PurseOf(c.Me.Wins));
                if (w.CanTakePrize) list.Add(new TalkOption { Text = T("ui.arena.prize"), Pick = () => OpenPrizes(0) });
                else if (c.Champion.IsPlayer && !c.PrizeTaken && w.PrizesLeft.Count == 0) text += "\n\n" + T("ui.arena.prize.none");
            }
            else if (c.Now.Mine)
            {
                ArenaEntrant e = c.Now.Foe;
                text = Fill(T(c.Round == 2 ? "ui.arena.drum.final" : "ui.arena.drum.mine"), ArenaName(e)) + "\n\n" + AboutEntrant(e);
                Do(T("ui.arena.step"), w.StepUp);
                list.Add(new TalkOption { Text = T("ui.arena.give"), Pick = () => Question(T("ui.arena.give.ask"), T("ui.arena.give.yes"), () => { Open(GameScreen.Play); w.GiveIn(); }, true) });
            }
            else
            {
                ArenaMatch m = c.Now;
                text = Fill(T("ui.arena.drum.next"), ArenaName(m.A), ArenaName(m.B)) + "\n\n" + AboutEntrant(m.A) + "\n" + AboutEntrant(m.B);
                if (m.Stake > 0) text += "\n\n" + Fill(T("ui.arena.bet.on"), m.Stake, ArenaName(m.StakeOn));
                Do(T(c.Me.Out ? "ui.arena.watch.out" : "ui.arena.watch"), w.WatchBout);
                if (w.CanStake(w.Arena.Stakes[0])) list.Add(new TalkOption { Text = T("ui.arena.bet"), Pick = OpenBets });
            }
            foreach (TalkOption o in DrumTalk()) if (list.Count < MaxOptions - 1) list.Add(o);
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Meant = true, Pick = () => Open(GameScreen.Play) });
            Board(DrumTitle, text, list);
        }

        /// <summary>What anybody can see: where the qi comes from, and how much of them is left.</summary>
        string AboutEntrant(ArenaEntrant e)
        {
            int seen = e.Aches && !e.Spoken ? 100 : e.Fit;
            return Fill(T("ui.arena.about"), ArenaName(e), T("ui.element." + e.Element.ToString().ToLowerInvariant()), T(e.Aches && e.Spoken ? "ui.arena.fit.ache" : seen >= 95 ? "ui.arena.fit.full" : seen >= 75 ? "ui.arena.fit.some" : "ui.arena.fit.low")) + (e.Read ? " " + T("ui.arena.about.read") : "");
        }

        void OpenBets()
        {
            World w = World;
            ArenaMatch m = w.Contest.Now;
            var list = new List<TalkOption>();
            foreach (ArenaEntrant e in new[] { m.A, m.B })
            {
                ArenaEntrant on = e;
                list.Add(new TalkOption { Text = Fill(T("ui.arena.bet.who"), ArenaName(e), Times(e == m.A ? m.PayA : m.PayB)), Pick = () => OpenStake(on) });
            }
            list.Add(new TalkOption { Text = T("ui.market.back"), Meant = true, Pick = OpenDrum });
            Board("ui.arena.bet.title", T("ui.arena.bet.text") + "\n\n" + AboutEntrant(m.A) + "\n" + AboutEntrant(m.B), list);
        }
        static string Times(int pay) => (pay / 100) + "," + (pay % 100 / 10) + (pay % 10);

        void OpenStake(ArenaEntrant on)
        {
            World w = World;
            ArenaMatch m = w.Contest.Now;
            var list = new List<TalkOption>();
            foreach (int coins in w.Arena.Stakes)
            {
                int c = coins;
                if (w.CanStake(c)) list.Add(new TalkOption { Text = Fill(T("ui.arena.bet.coins"), c, c * (on == m.A ? m.PayA : m.PayB) / 100), Pick = () => { w.Stake(on, c); OpenDrum(); } });
            }
            list.Add(new TalkOption { Text = T("ui.market.back"), Meant = true, Pick = OpenBets });
            Board("ui.arena.bet.title", Fill(T("ui.arena.bet.how"), ArenaName(on), w.Coins), list);
        }

        void OpenPrizes(int from)
        {
            World w = World;
            var list = new List<TalkOption>();
            List<string> left = w.PrizesLeft;
            foreach (string id in left)
            {
                string one = id;
                ItemDef d = w.Goods.Find(id);
                if (list.Count < MaxOptions - 1) list.Add(new TalkOption { Text = NameOf(d), Pick = () => Board("ui.arena.prize.title", NameOf(d) + "\n" + string.Join("\n", EffectsOf(d)) + "\n\n" + T("item." + d.Id + ".story"), new List<TalkOption>
                {
                    new TalkOption { Text = T("ui.arena.prize.take"), Pick = () => { Open(GameScreen.Play); if (w.TakePrize(one) != null) Say2(Fill(T("ui.road.got"), NameOf(d))); } },
                    new TalkOption { Text = T("ui.market.back"), Meant = true, Pick = () => OpenPrizes(0) }
                }) });
            }
            list.Add(new TalkOption { Text = T("ui.arena.prize.later"), Meant = true, Pick = () => Open(GameScreen.Play) });
            Board("ui.arena.prize.title", T("ui.arena.prize.text"), list);
        }

        // ---- the roll ----

        void OpenRoll()
        {
            World w = World;
            string text = T("ui.arena.roll.today");
            for (int r = 0; r < 3; r++)
            {
                if (w.Contest.Rounds[r].Count == 0) break;
                text += "\n" + T("ui.arena.round_" + r) + ": ";
                var parts = new List<string>();
                foreach (ArenaMatch m in w.Contest.Rounds[r]) parts.Add(m.Winner == null ? ArenaName(m.A) + " - " + ArenaName(m.B) : Fill(T("ui.arena.roll.beat"), ArenaName(m.Winner), ArenaName(m.Loser)));
                text += string.Join("; ", parts) + ".";
            }
            List<(int cycle, string who)> old = w.ArenaRoll;
            if (old.Count > 0) { var names = new List<string>(); foreach (var o in old) names.Add(ArenaName(o.who)); text += "\n\n" + T("ui.arena.roll.before") + " " + string.Join(", ", names) + "."; }
            string end = w.DrumEnd;
            text += "\n\n" + T(end == null ? "ui.arena.roll.second" : "ui.arena.roll.second_" + end);
            if (end == null) w.Hear("arena.roll");
            Board("ui.arena.roll", text, new List<TalkOption>());
        }

        // ---- those who wait ----

        void OpenEntrant(ArenaEntrant e)
        {
            World w = World;
            ArenaDay c = w.Contest;
            var list = new List<TalkOption>();
            string key = e.Hand == null ? "ui.arena.guest" : "ui.arena.one." + e.Hand.Id;
            bool next = !e.Out && c.Now != null && c.Now.Mine && c.Now.Foe == e, first = !e.Spoken;
            e.Spoken = true;
            string line = T(key + (e.Out ? ".out" : next ? ".next" : ".text"));
            if (e.Is(ArenaDef.Boy)) line = BoyBoard(e, next, line, list);
            else if (e.Is(ArenaDef.Second)) line = SecondBoard(e, line, list);
            else if (e.Aches && !e.Out) line += "\n\n" + T(key + ".ache");
            if (first && e.Hand != null) line = T(key + ".look") + "\n\n" + line;
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Meant = true, Pick = () => Open(GameScreen.Play) });
            Board(e.Hand == null ? "ui.arena.guest" : "ui.arena.who." + e.Hand.Id, (e.Hand == null ? ArenaName(e) + "\n\n" : "") + line, list);
        }

        string BoyBoard(ArenaEntrant e, bool next, string line, List<TalkOption> list)
        {
            World w = World;
            const string key = "ui.arena.one.boy.";
            if (w.BoyPleads)
            {
                list.Add(new TalkOption { Text = T(key + "do_yes"), Pick = () => { w.PromiseBoy(); Narrate("ui.arena.who.boy", key + "yes"); } });
                list.Add(new TalkOption { Text = T(key + "do_no"), Pick = () => Narrate("ui.arena.who.boy", key + "no") });
                return T(key + "plea");
            }
            if (w.Contest.Promised) return T(key + "promised");
            if (w.BoyWay == null) return line;
            if (w.Heard.Contains("arena.boy.done") || w.Contest.Cycle == w.BoyCycle) return T(key + "after_" + w.BoyWay);
            void Answer(string text, string reply, bool honest) => list.Add(new TalkOption { Text = T(text), Pick = () => { bool gave = w.SettleBoy(honest); Board("ui.arena.who.boy", T(reply) + (gave ? "\n\n" + Fill(T("ui.road.got"), NameOf(w.Goods.Find(w.Arena.BoyItem))) : ""), new List<TalkOption>()); } });
            if (w.BoyWay == "gave") { Answer(key + "do_admit", key + "admit", true); Answer(key + "do_deny", key + "deny", false); }
            else Answer(key + "do_back", key + "back_" + w.BoyWay, true);
            return T(key + "again_" + w.BoyWay);
        }

        // ---- the two who say nothing ----

        string SecondBoard(ArenaEntrant e, string line, List<TalkOption> list)
        {
            World w = World;
            const string key = "ui.arena.one.second.";
            string end = w.DrumEnd;
            if (end != null) return T(key + end);
            void Ask(string ask, string reply, string flag) => list.Add(new TalkOption { Text = T(key + ask), Pick = () => { if (flag != null) w.Hear(flag); Narrate("ui.arena.who.second", key + reply); } });
            Ask("do_why", "why", null);
            if (w.Heard.Contains("arena.open") && !w.CanHearHim) Ask("do_open", w.Heard.Contains("arena.struck") ? "open_struck" : "open", null);
            if (w.CanHearHim && !w.Heard.Contains("arena.his")) Ask("do_his", w.Heard.Contains("arena.waited") ? "his" : "his_told", "arena.his");
            else if (w.Heard.Contains("arena.his")) return T(key + "known");
            return line;
        }

        List<TalkOption> DrumTalk()
        {
            World w = World;
            var list = new List<TalkOption>();
            if (w.DrumEnd is string end)
            {
                list.Add(new TalkOption { Text = T("ui.arena.drum.do_after"), Pick = () => Narrate(DrumTitle, "ui.arena.drum.after_" + (end == "late" ? w.BoyWay == null ? "heir" : "boy" : end)) });
                return list;
            }
            if (w.CanEndDrum)
            {
                list.Add(new TalkOption
                {
                    Text = T("ui.arena.end.ask"), Pick = () =>
                    {
                        var ways = new List<TalkOption>();
                        foreach (string how in new[] { "told", "kept", "named" })
                        {
                            string h = how;
                            ways.Add(new TalkOption { Text = T("ui.arena.end.do_" + h), Pick = () => { w.EndDrum(h); Board(DrumTitle, T("ui.arena.end." + h) + "\n\n" + Fill(T("ui.road.got"), NameOf(w.Goods.Find(h == "told" ? w.Arena.ToldItem : w.Arena.KeptItem))), new List<TalkOption>()); } });
                        }
                        ways.Add(new TalkOption { Text = T("ui.arena.end.not_yet"), Meant = true, Pick = () => Open(GameScreen.Play) });
                        Board(DrumTitle, T("ui.arena.end.text"), ways);
                    }
                });
                return list;
            }
            if (w.CanHearHer && !w.Heard.Contains("arena.hers")) list.Add(new TalkOption { Text = T("ui.arena.drum.do_hers"), Pick = () => { w.Hear("arena.hers"); Narrate(DrumTitle, "ui.arena.drum.hers"); } });
            else if (w.Heard.Contains("arena.hers")) list.Add(new TalkOption { Text = T("ui.arena.drum.do_after"), Pick = () => Narrate(DrumTitle, "ui.arena.drum.half") });
            else if (w.Heard.Contains("arena.beat")) list.Add(new TalkOption { Text = T("ui.arena.drum.do_beat"), Pick = () => Narrate(DrumTitle, "ui.arena.drum.beat") });
            else list.Add(new TalkOption { Text = T("ui.arena.drum.do_who"), Pick = () => Narrate(DrumTitle, "ui.arena.drum.who") });
            return list;
        }

        // ---- what is said on the way ----

        void SayFromArena(GameEvent e)
        {
            World w = World;
            void Bark(string key, float seconds, params object[] with) { Message = Fill(T(key), with); MessageLeft = seconds; }
            string Side(string tag) => tag == "a" ? ArenaName(w.Contest.Show.A.Who) : ArenaName(w.Contest.Show.B.Who);
            switch (e.Kind)
            {
                case EventKind.ArenaEntered: Say("ui.arena.entered", 6, " " + T("ui.arena.rule." + e.Tag)); break;
                case EventKind.ArenaLeft: Say(e.Amount == 3 ? "ui.arena.left_won" : "ui.arena.left", 6); break;
                case EventKind.ArenaDrum: if (e.Amount == 3 && w.Contest != null) Say("ui.arena.say.round_" + w.Contest.Round, 5); break;
                case EventKind.ArenaOut:
                    if (e.Tag == "player" || e.Tag == "foe") Bark("ui.arena.say.out_" + e.Tag, 3, e.Amount, w.Arena.Outs);
                    else if (w.Contest?.Show != null) Bark("ui.arena.say.out", 3, Side(e.Tag));
                    break;
                case EventKind.ArenaGust: Say("ui.arena.say.gust", 1.5f); break;
                case EventKind.ArenaOpened: Say(w.ArenaFoe != null ? "ui.arena.say.open" : "ui.arena.say.beat", w.ArenaFoe != null ? 2.6f : 5); break;
                case EventKind.ArenaStands: Say("ui.arena.say.stands", 5); break;
                case EventKind.ArenaPaid: Bark("ui.arena.say.paid_" + e.Tag, 6, e.Amount); break;
                case EventKind.ArenaDecided: Say("ui.arena.say." + (e.Tag == "out" ? "out_twice" : e.Tag == "open" ? "beat" : e.Tag), 5); break;
                case EventKind.ArenaOver: Bark(e.Tag == VanDao.Core.World.PlayerId ? "ui.arena.say.champion" : "ui.arena.say.over", 8, ArenaName(e.Tag)); break;
            }
        }
    }
}
