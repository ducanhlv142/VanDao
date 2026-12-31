using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The words that go round about the player, the boards by the road, and the two who live off both.</summary>
    public sealed partial class GameFlow
    {
        const string TellerTopic = "teller_tales", NamesakeTopic = "namesake_end";

        /// <summary>A line about somebody's by-name. {name}: the by-name itself, {tale}: what is told, {hero}: the player's own name.</summary>
        string Told(string key, Deed d)
        {
            string s = T(key).Replace("{hero}", PlayerName ?? T("ui.fame.you"));
            return d == null ? s : s.Replace("{name}", FameName(d)).Replace("{tale}", TaleOf(d, true)).Replace("{Name}", Capital(FameName(d)));
        }
        public string FameName(Deed d) => T("fame." + d.Id + ".name");
        /// <summary>The story as it is told in a land: near where it happened they still know how it was.</summary>
        string TaleOf(Deed d, bool far) => T("fame." + d.Id + (World.ToldAs(d) == "true" ? ".near" : World.ToldAs(d) == "grand" || far ? ".far" : ".near"));
        /// <summary>The words of a road story, with whatever it is about.</summary>
        string RoadWords(string key) => World.Road?.Story.Id == VanDao.Core.World.FameStory || key.StartsWith("road.fame.", StringComparison.Ordinal) ? Told(key, World.RoadDeed ?? World.NameIn(World.Place)).Replace("{sum}", World.WantedSum.ToString()).Replace("{days}", World.Fame == null ? "" : World.WantedWork.ToString()) : T(key);

        string MurmurOf(GameEvent e) { Deed d = VanDao.Core.World.DeedOf(e.Tag); return d == null ? null : e.Amount % 3 == 0 ? T("fame." + d.Id + ".murmur") : Told("bark.fame." + World.ToneOf(d).ToString().ToLowerInvariant() + "_" + e.Amount % 3, d); }

        /// <summary>The first time somebody meets the player under a new name, they say so.</summary>
        string FameGreeting(string id)
        {
            World w = World;
            if (w.Fame == null || !w.Wayfarers || !w.InLand || w.OnRiver || w.IsHeir(id) || w.IsTeller(id) || w.IsNamesake(id) || w.Shuns(id) || w.IsFellow(id) || w.IsPupil(id) || !(w.NameIn(w.Place) is Deed d) || w.PersonOf(id) == null) return "";
            return w.Heard.Contains("fame.called." + w.Place + "." + d.Id) && w.Heard.Add("fame.met." + d.Id + "." + id) ? Told("talk.fame.greet_" + w.ToneOf(d).ToString().ToLowerInvariant(), d) + "\n\n" : "";
        }

        // ---- what they say, land by land ----

        void OpenFame()
        {
            World w = World;
            if (w.Fame == null) return;
            string text = "";
            foreach (Place land in VanDao.Core.World.FameLands)
            {
                if (!w.HasBeen(land)) continue;
                Deed d = w.NameIn(land);
                int percent = w.FamePercent(land);
                text += (text == "" ? "" : "\n") + T("place." + land) + ": " + (d == null ? T("ui.fame.nobody") : FameName(d) + ". " + T("ui.fame.tone." + w.ToneOf(d).ToString().ToLowerInvariant()))
                    + (percent == 100 ? "" : " " + Fill(T(percent < 100 ? "ui.fame.cheaper" : "ui.fame.dearer"), Math.Abs(100 - percent)));
            }
            if (text == "") text = T("ui.fame.nowhere");
            if (w.StuckName is Deed stuck) text += "\n\n" + Told("ui.fame.stuck", stuck);
            if (w.NameIn(w.Place) is Deed here) text += "\n\n" + Told("ui.fame.here", here).Replace("{here}", TaleOf(here, w.Place != here.Land));
            if (w.Wanted.Count > 0) text += "\n\n" + Fill(T(w.Recognised ? "ui.fame.wanted_like" : "ui.fame.wanted_unlike"), w.Wanted.Count, w.WantedSum);
            Board("ui.fame.title", text, new List<TalkOption>
            {
                new TalkOption { Text = T("ui.fame.back"), Pick = () => OpenRoadBook() },
                new TalkOption { Text = T("ui.fame.close"), Meant = true, Pick = () => Open(GameScreen.Play) }
            });
        }

        void SayFromFame(GameEvent e)
        {
            if (e.Kind == EventKind.FameHeard && VanDao.Core.World.DeedOf(e.Tag) is Deed d) { Message = Told("ui.fame.called", d).Replace("{land}", T("place." + World.Place)); MessageLeft = 7; }
            else if (e.Kind == EventKind.NoticePosted) { Message = Fill(T("ui.fame.posted"), LabelOf(e.Tag)); MessageLeft = 6; }
        }

        // ---- the board ----

        string WoreWords(WantedCase c)
        {
            string Thing(int i, string none) => c.Wore[i] == "" || World.Goods.Find(c.Wore[i]) == null ? T("ui.poster." + none) : NameOf(World.Goods.Find(c.Wore[i]));
            return Fill(T("ui.poster.wore"), Thing(1, "no_robe"), Thing(2, "no_head"), Thing(0, "no_weapon"));
        }

        void OpenPoster(string first = null)
        {
            World w = World;
            string text = first;
            void Line(string s) => text = text == null ? s : text + "\n\n" + s;
            List<WantedCase> cases = w.Wanted;
            if (cases.Count == 0 && first == null) Line(T("ui.poster.empty." + w.Place.ToString().ToLowerInvariant()));
            int shown = 0;
            foreach (WantedCase c in cases)
            {
                if (++shown > 2) { Line(Fill(T("ui.poster.more"), cases.Count - 2)); break; }
                int like = w.Likeness(c);
                Line(Fill(T("ui.poster.case"), Capital(LabelOf(c.Owner)), c.Owed, c.Fine) + "\n" + WoreWords(c) + " " + T("ui.poster.like_" + like));
            }
            var list = new List<TalkOption>();
            if (w.NoteWaits(w.Place)) list.Add(new TalkOption { Text = T("ui.poster.do_note"), Pick = () => { Deed d = w.NameIn(w.Place); w.Hear("fame.note." + w.Place); OpenPoster(Told("ui.poster.note." + w.Place.ToString().ToLowerInvariant(), d).Replace("{name}", T("ui.fame.you")) + (w.NotesRead == 2 ? "\n\n" + T("ui.poster.note.where") : "")); } });
            foreach (WantedCase c in cases)
            {
                if (list.Count >= 4) break;
                WantedCase mine = c;
                if (w.Coins >= c.Sum) list.Add(new TalkOption { Text = Fill(T("ui.poster.do_pay"), LabelOf(c.Owner), c.Sum), Pick = () => OpenPoster(T(w.PayNotice(mine) ? "ui.poster.paid" : "talk.poor")) });
            }
            if (first == null || !w.Heard.Contains("fame.sheet")) list.Add(new TalkOption { Text = T("ui.poster.do_old"), Pick = () => { w.Hear("fame.sheet"); OpenPoster(T(w.NamesakeEnd == "own" ? "ui.poster.old_after" : "ui.poster.old")); } });
            list.Add(new TalkOption { Text = T("ui.poster.leave"), Meant = true, Pick = () => Open(GameScreen.Play) });
            Board("ui.mark.poster", text, list);
        }

        IEnumerable<(string id, string name, Vec2 at, bool seen)> PosterMarks()
        {
            World w = World;
            Place land = w.Land.Def.Place;
            if (w.Fame != null && w.Heard.Contains("seen.poster." + land)) yield return ("poster", T("ui.mark.poster"), w.PosterIn(land).board, true);
        }

        string WantedTodo { get { World w = World; return w.Wanted.Count == 0 ? null : Fill(T(w.Recognised ? "ui.fame.todo_like" : "ui.fame.todo_unlike"), w.WantedSum); } }
        (string, Place)? NamesakeTodo
        {
            get
            {
                World w = World;
                if (w.Fame == null || w.NotesRead == 0 || w.NamesakeEnd != null || w.HasGone(w.Fame.NamesakePerson.Id)) return null;
                if (w.NotesRead < 2) return (T("ui.fame.todo_note"), w.Heard.Contains("fame.note.Plain") ? Place.Coast : Place.Plain);
                if (!w.FameSaid("why")) return (T("ui.fame.todo_her"), Place.Coast);
                return w.KnowsTheWords ? (T("ui.fame.todo_choose"), Place.Coast) : (T("ui.fame.todo_ask"), Place.Plain);
            }
        }

        // ---- the one who tells ----

        string FameLine(string id)
        {
            World w = World;
            if (w.IsTeller(id)) return T(w.NamesakeEnd == "own" ? "talk.storyteller.after_own" : w.NameIn(Place.Plain) != null ? "talk.storyteller.knows" : "talk.storyteller.waiting");
            if (!w.IsNamesake(id)) return null;
            if (w.NamesakeEnd is string end) return Told("talk.namesake.after_" + end, null);
            if (w.MetNamesake()) return Told("talk.namesake.first", null);
            return Told(w.FameSaid("why") ? "talk.namesake.waiting_why" : "talk.namesake.waiting", null);
        }

        void FameOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Fame == null || topic != null || w.IsHeir(id) || w.OnRiver) return;
            void Do(string text, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Meant = next != null, Pick = () => SetLine(act(), next) }); }
            void Once(bool when, string flag, string key) { if (when && !w.FameSaid(flag)) Do(T("talk.ask.fame_" + key), () => { w.Hear("fame.said." + flag); return Told("talk.fame." + key, null); }); }
            string trade = w.PersonOf(id)?.Def.Trade;
            bool open = w.NamesakeEnd == null && w.FameSaid("why");
            if (w.IsTeller(id))
            {
                if (w.NameIn(Place.Plain) is Deed d) Do(T("talk.ask.fame_mine"), () => Told("talk.fame.mine", d).Replace("{told}", TaleOf(d, true)), TellerTopic);
                Once(true, "how", "how");
                Once(true, "oldtale", "oldtale");
                Once(w.NotesRead > 0 && w.NamesakeEnd == null, "notes", "notes");
                Once(open && w.Heard.Contains("fame.sheet") && w.FameSaid("oldtale"), "same", "same");
                Once(w.NamesakeEnd == "own", "later_own", "later_own");
                Once(w.NamesakeEnd == "lend", "later_teller", "later_teller");
            }
            else if (w.IsNamesake(id))
            {
                if (w.NamesakeEnd is string end) { Once(true, "later_" + end + "_her", "later_" + end + "_her"); return; }
                Once(true, "name", "name");
                Once(w.FameSaid("name"), "why", "why");
                Once(w.FameSaid("why"), "night", "night");
                if (w.FameSaid("why")) Do(T("talk.ask.fame_decide"), () => Told(w.KnowsTheWords ? "talk.fame.decide_known" : "talk.fame.decide", null), NamesakeTopic);
            }
            else if (trade == "scribe") Once(w.Heard.Contains("fame.sheet") && w.NotesRead >= 2, "scribe", "scribe");
            else if (trade == "dikekeeper") Once(open, "lightning", "lightning");
        }

        void TellerOptions(List<TalkOption> list)
        {
            World w = World;
            Deed d = w.NameIn(Place.Plain);
            if (d == null) return;
            void Way(string how, int coins)
            {
                if (w.ToldAs(d) == how) return;
                list.Add(new TalkOption
                {
                    Text = Fill(T("talk.ask.fame_as_" + how), coins),
                    Pick = () =>
                    {
                        if (w.Coins < coins) { SetLine(T("talk.fame.as_poor")); return; }
                        w.PayTeller(coins);
                        w.TellAs(d, how);
                        SetLine(Told("talk.fame.as_" + how, d));
                    }
                });
            }
            Way("true", 0);
            if (w.NamesakeEnd != "own") Way("grand", 0); // he does not do that any more
            Way("hush", w.Fame.HushCoins);
            list.Add(new TalkOption { Text = T("talk.ask.fame_as_is"), Pick = () => SetLine(T("talk.fame.as_is")) });
        }

        void NamesakeEnds(List<TalkOption> list)
        {
            World w = World;
            foreach (string end in FameDef.Ends)
            {
                string how = end;
                if (!w.CanEndNamesake(how)) continue;
                list.Add(new TalkOption
                {
                    Text = T("talk.ask.fame_end_" + how),
                    Pick = () =>
                    {
                        if (!w.EndNamesake(how)) { Open(GameScreen.Play); return; }
                        SetLine(Told("talk.fame.end_" + how, null) + "\n\n" + Fill(T("ui.road.got"), NameOf(w.Goods.Find(w.Fame.EndItems[how]))));
                    }
                });
            }
            list.Add(new TalkOption { Text = T("talk.ask.fame_not_yet"), Pick = () => SetLine(T("talk.fame.not_yet")) });
        }
    }
}
