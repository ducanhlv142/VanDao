using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The mountain in words: the old gate, the house behind it, the five who come up, and two who never left.</summary>
    public sealed partial class GameFlow
    {
        /// <summary>What the house is called. Until the player has a sect of their own it is only a mountain.</summary>
        public string HouseCalled => World.Sect != null && World.LeadsSect ? World.Sect.Name : T("ui.mount.nameless");
        static readonly Place[] PupilRoads = { Place.Plain, Place.Coast, Place.Town };

        /// <summary>How a lesson or a night is going, or null.</summary>
        public string MountLine
        {
            get
            {
                World w = World;
                if (w.Lesson is World.LessonState l) return Fill(T("ui.mount.lesson_line"), Math.Min(w.Mount.Beats, l.Beat + (l.Phase == BeatPhase.Rest ? 0 : 1)), w.Mount.Beats, l.Good);
                if (!w.NightOn) return null;
                int on = 0;
                foreach (Climber c in w.Climbing) if (!c.Gone && !c.Leaving) on++;
                return Fill(T("ui.mount.night_line"), w.NightTotal - w.NightCame + on, w.NightTaken, w.Mount.RaidAllowed + 1) + (w.BellRings && !w.BellUsed ? "\n" + T("ui.mount.night_bell") : "");
            }
        }

        void SayFromMount(GameEvent e)
        {
            World w = World;
            switch (e.Kind)
            {
                case EventKind.LessonBegan: Say("ui.mount.lesson_begin", 5); break;
                case EventKind.ThrustLanded: if (e.Tag != "first") Say("ui.mount.thrust_" + e.Tag, 1.4f); break;
                case EventKind.ThrustFeigned: if (w.Heard.Add("feint_seen")) Say("ui.mount.feint", 4); break;
                case EventKind.LessonEnded: Say("ui.mount.lesson_" + e.Tag, 6, e.Amount > 0 ? " " + Fill(T("ui.mount.lesson_gain"), e.Amount) : ""); break;
                case EventKind.NightBegan: Say("ui.mount.night_begin", 6); break;
                case EventKind.ClimberCame: if (e.Tag == "first" && e.Amount + w.NightCame > 1) Say("ui.mount.from_" + VanDao.Core.World.NightFrom[e.Amount], 2.5f); break;
                case EventKind.ClimberThrough: Say("ui.mount.through_" + e.Tag, 3); break;
                case EventKind.MountBell: Say("ui.mount.bell_rings", 4); break;
                case EventKind.NightEnded: Say("ui.mount.night_" + e.Tag, 9, e.Amount > 0 ? " " + Fill(T("ui.mount.night_paid"), e.Amount) : ""); break;
            }
        }

        /// <summary>What went on while the player was looking elsewhere, one thing after the other.</summary>
        void TellMountNews()
        {
            World w = World;
            if (!w.AtMount || w.MountNews.Count == 0 || MessageLeft > 0.2f || w.Lesson != null || w.NightOn) return;
            (string key, string who, string what) = w.MountNews[0];
            w.MountNews.RemoveAt(0);
            Message = Fill(T("ui.mount.news." + key), who == null ? "" : Capital(LabelOf(who)), what == null ? "" : T("ui.mark." + what));
            MessageLeft = 5;
        }

        void TouchStair()
        {
            World w = World;
            w.Hear("seen.stair");
            Board("ui.mark.stair", T("ui.mount.stair"), new List<TalkOption>
            {
                new TalkOption { Text = T("ui.mount.climb"), Pick = () => { Open(GameScreen.Play); w.ClimbStair(); if (w.AtMount) Say("ui.wild.enter.mount", 7); } },
                new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) }
            });
        }

        void TouchMount(string thing)
        {
            World w = World;
            MountDef d = w.Mount;
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            if (thing.StartsWith("mstone.", StringComparison.Ordinal))
            {
                int i = thing[7] - '0';
                WardStone was = w.Stones[i], now = w.TurnStone(i);
                if (was == WardStone.None && now == WardStone.None) Say("ui.mount.stone_full", 3, " " + Fill(T("ui.mount.stone_count"), w.StonesSet, d.Stones));
                else Say("ui.mount.stone_" + now.ToString().ToLowerInvariant(), 4, " " + Fill(T("ui.mount.stone_count"), w.StonesSet, d.Stones));
                return;
            }
            string title = "ui.mark." + thing, body = "ui.mount." + thing, end = w.MountEnd;
            string text = T(body + (w.GateRaised && HasText(body + ".raised") ? ".raised" : ".text"));
            if (end != null && HasText(body + "." + end)) text = T(body + "." + end);
            switch (thing)
            {
                case MountDef.Gate:
                    if (w.GateRaised) text = Fill(text, HouseCalled);
                    if (w.AtGate != null) text += "\n\n" + T("ui.mount.somebody_waits");
                    break;
                case MountDef.Hall:
                    if (!w.GateRaised)
                    {
                        string why = w.WhyNotRaise;
                        text += "\n\n" + Fill(T(why == null ? "ui.mount.can_raise" : "ui.mount.cannot_" + why), d.RaiseCoins);
                        if (w.CanRaise) Do(Fill(T("ui.mount.raise"), d.RaiseCoins), () => { w.RaiseGate(); Narrate(title, "ui.mount.raised"); });
                        break;
                    }
                    text = Fill(text, HouseCalled) + "\n\n" + HouseBook();
                    if (w.CanTakeRobe) Do(T("ui.mount.robe"), () => { w.TakeRobe(); Narrate(title, "ui.mount.robe_given"); });
                    break;
                case MountDef.Yard:
                    bool any = false;
                    foreach (Pupil p in w.Pupils)
                    {
                        if (!w.CanTeachAtYard(p.Def.Id) || list.Count >= MaxOptions - 1) continue;
                        any = true;
                        string id = p.Def.Id;
                        Do(Fill(T("ui.mount.teach"), Capital(LabelOf(id)), T("ui.mount.stage_" + p.Stage)), () => { w.BeginLesson(id); });
                    }
                    if (w.GateRaised) text += "\n\n" + T(any ? "ui.mount.yard_how" : w.PupilsHome.Count == 0 ? "ui.mount.yard_nobody" : "ui.mount.yard_done");
                    if (any && w.Insights >= d.LessonInsight) text += " " + T("ui.mount.yard_insight");
                    break;
                case MountDef.Rooms:
                    w.Hear("clue." + thing);
                    if (w.CanRestAtRooms) Do(T("ui.mount.rest"), () => { w.RestAtRooms(); Say("ui.mount.rested", 4); });
                    break;
                case MountDef.Books:
                    if (w.GateRaised) text += "\n\n" + Fill(T("ui.mount.insight"), w.Insights, d.InsightMost, d.LessonInsight);
                    break;
                case MountDef.Spring:
                    if (w.CanTakeHerbs) Do(Fill(T("ui.mount.take_herbs"), w.HerbShelf), () => { int n = w.TakeHerbs(); Say("ui.mount.took_herbs", 4, " " + n + "."); });
                    break;
                case MountDef.Field:
                    if (w.GateRaised) text += "\n\n" + Fill(T("ui.mount.rice"), w.Rice, w.PupilsHome.Count);
                    break;
                case MountDef.Bell:
                    w.Hear("clue." + thing);
                    if (w.RaidDue)
                    {
                        text += "\n\n" + Fill(T("ui.mount.night_due"), w.ClimbersOf(w.NightsHeld), w.StonesSet, d.Stones);
                        if (w.CanBeginNight) Do(T("ui.mount.night_start"), w.BeginNight);
                    }
                    else if (w.NextRaidDay >= 0 && w.PupilsHome.Count >= d.RaidPupils) text += "\n\n" + Fill(T("ui.mount.night_in"), Math.Max(1, w.NextRaidDay - w.Day));
                    break;
                case MountDef.Shrine:
                    w.Hear("clue." + thing);
                    break;
            }
            Do(T("ui.wild.leave"), () => { });
            Board(title, text, list);
        }

        /// <summary>Who is here, what they do, how far along they are, and what is in the pot.</summary>
        string HouseBook()
        {
            World w = World;
            string s = Fill(T("ui.mount.book_house"), w.Rice, w.Insights, w.NightsHeld);
            foreach (Pupil p in w.Pupils)
            {
                if (p.State == PupilState.Unseen || p.State == PupilState.Away) continue;
                string doing = p.State == PupilState.Waiting ? T("ui.mount.at_gate") : p.State == PupilState.Errand ? Fill(T("ui.mount.on_errand"), T("ui.map.land." + PlaceKey(p.ErrandTo)), Math.Max(1, p.ErrandDay - w.Day)) : p.State == PupilState.Stuck ? Fill(T("ui.mount.is_stuck"), T("ui.mark." + p.ErrandAt)) : T("ui.mount.job_" + p.Job.ToString().ToLowerInvariant());
                s += "\n" + Capital(LabelOf(p.Def.Id)) + ": " + doing + (p.State == PupilState.Waiting ? "" : ", " + T("ui.mount.stage_" + p.Stage) + ", " + T("ui.mount.trust_" + (p.Trust <= 2 ? "low" : p.Trust >= 8 ? "high" : "fair")));
            }
            return s;
        }

        string MountTodo => MountTodoFrom(World.AtMount);
        /// <summary>What waits on the mountain, told to somebody who stands there, or who only thinks of it.</summary>
        string MountTodoFrom(bool there)
        {
            {
                World w = World;
                if (w.Mount == null) return null;
                Pupil lost = w.Pupils.Find(p => p.State == PupilState.Stuck);
                if (lost != null) return Fill(T("ui.mount.todo_stuck"), Capital(LabelOf(lost.Def.Id)), T("ui.mark." + lost.ErrandAt), T("ui.map.land." + PlaceKey(lost.ErrandTo)));
                if (w.RaidDue) return Fill(T("ui.mount.todo_night"), Math.Max(0, w.NextRaidDay + w.Mount.RaidWaitDays - w.Day));
                if (!there) return null;
                if (!w.GateRaised) return w.HasSeen(MountDef.Hall) ? null : T("ui.mount.todo_hall");
                if (w.AtGate != null) return T("ui.mount.todo_gate");
                if (w.PupilsHome.Count > 0 && w.Rice < w.PupilsHome.Count * 2) return Fill(T("ui.mount.todo_rice"), w.Rice);
                if (w.MountEnd == null && w.MenderOwned) return T("ui.mount.todo_end");
                if (w.MountEnd == null && w.MountCluesFound == 3) return T("ui.mount.todo_mender");
                return null;
            }
        }

        // ---- the people ----

        string MountPersonLine(string id)
        {
            World w = World;
            if (w.Mount == null) return null;
            if (w.PupilOf(id) is Pupil p)
            {
                string key = "talk." + p.Def.Person.Trade + ".";
                if (p.State == PupilState.Waiting) return T(key + (p.Since >= 0 ? "back" : "waiting"));
                if (p.State == PupilState.Stuck) return T(key + "stuck");
                if (w.Rice == 0) return T("talk.pupil.hungry");
                if (p.Trust <= 2) return T("talk.pupil.cold");
                return T(key + "home_" + p.Stage);
            }
            if (!w.Mount.People.Exists(v => v.Id == id)) return null;
            string trade = w.PersonOf(id).Def.Trade;
            if (w.MountEnd != null && HasText("talk." + trade + "." + w.MountEnd)) return T("talk." + trade + "." + w.MountEnd);
            if (trade == MountDef.Mender && w.MenderOwned) return T("talk.stepmender.owned");
            return T("talk." + trade + (w.GateRaised ? ".raised" : ".waiting"));
        }

        void PupilJobOptions(string id, List<TalkOption> list)
        {
            World w = World;
            foreach (PupilJob job in Enum.GetValues(typeof(PupilJob)))
            {
                PupilJob j = job;
                list.Add(new TalkOption { Text = T("talk.ask.job_" + j.ToString().ToLowerInvariant()), Pick = () => { w.SetJob(id, j); SetLine(T("talk.pupil.job_" + j.ToString().ToLowerInvariant())); } });
            }
            list.Add(new TalkOption { Text = T("talk.ask.never_mind"), Pick = () => TalkTo(id) });
        }

        void PupilRoadOptions(string id, List<TalkOption> list)
        {
            World w = World;
            foreach (Place place in PupilRoads)
            {
                Place to = place;
                list.Add(new TalkOption { Text = T("ui.map.land." + PlaceKey(to)), Pick = () => { w.Send(id, to); SetLine(Fill(T("talk.pupil.sent"), w.Mount.ErrandDays)); } });
            }
            list.Add(new TalkOption { Text = T("talk.ask.never_mind"), Pick = () => TalkTo(id) });
        }

        void MountOptions(string id, List<TalkOption> list)
        {
            World w = World;
            MountDef d = w.Mount;
            if (d == null || w.OnRiver || topic != null) return;
            void Do(string text, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act(), next) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }
            if (id == w.Plain.Who("peddler") && !w.IsHeir(id)) { Once(!w.HasSeen("stair"), "told.stair", "talk.ask.stair", "talk.peddler.stair"); return; }
            if (id == w.Plain.Who("dikekeeper") && !w.IsHeir(id)) { Once(w.MenderOwned, "mount_told_him", "talk.ask.mount_dike", "talk.dikekeeper.mount"); return; }
            if (id == w.Paths?.AbbotId && !w.IsHeir(id)) { Once(w.MountEnd != null, "mount_told_abbot", "talk.ask.mount_end", "talk.abbot.mount_" + w.MountEnd); return; }
            if (w.PupilOf(id) is Pupil p) { PupilOptions(p, Do, Once); return; }
            if (!d.People.Exists(v => v.Id == id)) return;
            string trade = w.PersonOf(id).Def.Trade;
            if (trade == MountDef.Cook)
            {
                if (w.GateRaised) Do(Fill(T("talk.ask.rice"), d.RiceBag, d.RiceCoins), () => { bool can = w.CanBuyRice; w.BuyRice(); return can ? Fill(T("talk.mountaincook.rice"), w.Rice) : T(w.Coins < d.RiceCoins ? "talk.poor" : "talk.mountaincook.rice_full"); });
                if (w.IsHeir(id) || w.MountEnd != null) return;
                Once(true, "cook_house", "talk.ask.mount_house", "talk.mountaincook.house");
                Once(w.Heard.Contains("cook_house"), "cook_last", "talk.ask.mount_mender", "talk.mountaincook.last");
                Once(w.Heard.Contains("clue." + MountDef.Rooms), "cook_shoes", "talk.ask.mount_shoes", "talk.mountaincook.shoes");
                Once(w.MenderOwned, "cook_knew", "talk.ask.mount_knew", "talk.mountaincook.knew");
                return;
            }
            if (w.CanEndMount("swept"))
            {
                Once(w.CurfewLifted, "mender_dike", "talk.ask.mount_cut", "talk.stepmender.cut");
                foreach (string how in new[] { "rung", "taught", "swept" })
                    if (w.CanEndMount(how) && list.Count < MaxOptions) list.Add(new TalkOption { Text = T("talk.ask.mount_" + how), Pick = () =>
                    {
                        string gift = NameOf(w.Goods.Find(VanDao.Core.World.PrizeOfMount(how)));
                        w.EndMount(how);
                        Bar.Meet(w);
                        TalkLine = Speak(T("talk.stepmender.end_" + how) + "\n\n" + Fill(T("ui.mount.gift"), gift), id);
                        TalkOptions = new List<TalkOption>();
                    } });
                if (!w.CanEndMount("rung")) Do(T("talk.ask.mount_wait_rung"), () => T("talk.stepmender.wait_rung"));
                if (!w.CanEndMount("taught")) Do(T("talk.ask.mount_wait_taught"), () => T("talk.stepmender.wait_taught"));
                return;
            }
            if (w.MountEnd != null) return;
            Once(true, "mender_steps", "talk.ask.mount_steps", "talk.stepmender.steps");
            Once(w.GateRaised, "mender_climbers", "talk.ask.mount_climbers", "talk.stepmender.climbers");
            Once(w.Heard.Contains("clue." + MountDef.Bell), "mender_bell", "talk.ask.mount_bell", "talk.stepmender.bell");
            Once(w.PupilsHome.Exists(x => x.Stage > 0), "mender_watch", "talk.ask.mount_watch", "talk.stepmender.watch");
            Once(w.MountCluesFound == 3 && w.Heard.Contains("mender_bell"), "mender_owned", "talk.ask.mount_owned", "talk.stepmender.owns");
        }

        void PupilOptions(Pupil p, Action<string, Func<string>, string> Do, Action<bool, string, string, string> Once)
        {
            World w = World;
            string id = p.Def.Id, key = "talk." + p.Def.Person.Trade + ".";
            switch (p.State)
            {
                case PupilState.Waiting:
                    Do(T("talk.ask.take_in"), () => { w.TakeIn(id, true); return T(key + "taken"); }, null);
                    Do(T("talk.ask.turn_away"), () => { w.TakeIn(id, false); return T(key + "turned"); }, null);
                    Once(true, "why." + p.Def.Key, "talk.ask.why_come", key + "why");
                    return;
                case PupilState.Stuck:
                    Do(T("talk.ask.fetch"), () => { w.Fetch(id); return T(key + "fetched"); }, null);
                    return;
                case PupilState.Home:
                    Do(T("talk.ask.job"), () => Fill(T("talk.pupil.which_job"), T("ui.mount.job_" + p.Job.ToString().ToLowerInvariant())), "pupil_job");
                    if (w.CanSend(id)) Do(T("talk.ask.errand"), () => T("talk.pupil.which_road"), "pupil_road");
                    for (int i = 0; i <= p.Stage; i++) Once(true, "tale." + p.Def.Key + "." + i, "talk.ask.pupil_tale_" + i, key + "tale_" + i);
                    Once(w.MenderOwned && w.MountEnd == null, "asked." + p.Def.Key, "talk.ask.pupil_mender", key + "mender");
                    return;
            }
        }
    }
}
