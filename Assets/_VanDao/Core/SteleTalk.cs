using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The stonecutter's talk, the stone on the mountain, and the names that are read out there.</summary>
    public sealed partial class GameFlow
    {
        const string SteleTopic = "stele_ask";
        bool InSteleTopic => topic == SteleTopic;
        static bool IsSteleThing(string thing) => thing == VanDao.Core.World.StubSpot || thing == VanDao.Core.World.SteleSpotId;

        /// <summary>The name on the stone: the player's own, somebody else's, or one that nobody answers to.</summary>
        public string SteleWord
        {
            get
            {
                string target = World.SteleTarget;
                return target == "nobody" ? T("ui.stele.false_name") : target == "him" ? Session.Names.Of(VanDao.Core.World.DuelistId).BirthName : PlayerName ?? T("ui.stele.you");
            }
        }
        /// <summary>A line that may hold the name on the stone. Reading it there teaches nobody whose it is.</summary>
        string Cut(string key) => T(key).Replace("{stele}", SteleWord).Replace("{asked}", PlayerName ?? T("ui.stele.you"));

        string StelePrompt(string thing)
        {
            World w = World;
            if (thing == VanDao.Core.World.StubSpot) return T("ui.prompt.stele.stub");
            return T(w.SteleEnd != null || w.SteleShownDay >= 0 || !w.SteleWaits ? "ui.prompt.stele.stone" : "ui.prompt.stele.cloth");
        }

        // ---- a name that is slipping ----

        string SteleSlip(string id)
        {
            World w = World;
            if (w.Stele == null || w.OnRiver) return null;
            bool him = id == VanDao.Core.World.DuelistId;
            if (him ? !w.DuelistAlive || w.Duelist != DuelistState.Peace : id == VanDao.Core.World.FerrymanId || id == VanDao.Core.World.SisterId || w.PersonOf(id) == null) return null;
            if (!Session.Names.Knows(VanDao.Core.World.PlayerId, w.HolderOf(id)) || w.Shuns(id)) return null; // it takes somebody who knew it before
            return w.SteleSlipOf(him ? "duelist" : w.PersonOf(id).Def.Trade) is string who ? Cut("talk.stele.slip." + who) : null;
        }

        // ---- the man himself ----

        string SteleLine(string id)
        {
            World w = World;
            if (!w.IsStonecutter(id)) return null;
            if (w.SteleEnd is string end) return Cut("talk.stonecutter.after_" + end);
            if (w.SteleFreed) return T("talk.stonecutter.freed");
            if (w.SteleWaits) return Cut(w.SteleShownDay < 0 ? "talk.stonecutter.cloth" : !w.Heard.Contains("stele.told") ? "talk.stonecutter.found" : w.SteleLosses > 0 ? "talk.stonecutter.lost" : "talk.stonecutter.owned");
            if (w.SteleAsks) return T(w.SteleStage == 0 ? "talk.stonecutter.waiting" : w.SteleStage == 1 ? w.SteleTarget == "nobody" ? "talk.stonecutter.coast_worse" : "talk.stonecutter.coast" : w.SteleTarget == "nobody" ? "talk.stonecutter.town_worse" : "talk.stonecutter.town");
            return T("talk.stonecutter.packing_" + w.SteleStage);
        }

        void SteleOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Stele == null || w.OnRiver || topic != null || w.IsHeir(id)) return;
            void Once(bool when, string flag, string key, string reply) { if (when && list.Count < MaxOptions && !w.Heard.Contains(flag)) list.Add(new TalkOption { Text = Cut(key), Pick = () => { w.Hear(flag); SetLine(Cut(reply)); } }); }
            void Ask(string key, string reply) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = T(key), Meant = true, Pick = () => SetLine(T(reply), SteleTopic) }); }
            if (!w.IsStonecutter(id))
            {
                string trade = w.PersonOf(id)?.Def.Trade, over = w.SteleEnd;
                if (trade == "healer")
                {
                    Once(over == null && w.SteleStage >= 1 && w.Heard.Contains("stele.cough"), "stele.lungs", "talk.ask.stele_lungs", "talk.healer.stele_lungs");
                    Once(over == "share" || over == "nameless" || over == "crossed", "stele.heal", "talk.ask.stele_heal", "talk.healer.stele_heal");
                }
                if (trade == "noodle") Once(over == "gone" || over == "missed", "stele.where", "talk.ask.stele_where", "talk.noodle.stele_" + (over ?? "gone"));
                if (trade == "nameclerk") Once(over == "nameless", "stele.wall", "talk.ask.stele_wall", "talk.nameclerk.stele");
                return;
            }
            if (w.SteleEnd is string end)
            {
                Once(true, "stele.later", "talk.ask.stele_later", "talk.stonecutter.later_" + end);
                Once(w.Heard.Contains("stele.later"), "stele.seller", "talk.ask.stele_seller", "talk.stonecutter.seller");
                return;
            }
            if (w.SteleWaits)
            {
                if (w.SteleShownDay < 0) return;
                Once(true, "stele.told", "talk.ask.stele_why", "talk.stonecutter.why_" + w.SteleTarget);
                bool told = w.Heard.Contains("stele.told");
                Once(told, "stele.how", "talk.ask.stele_how", "talk.stonecutter.how");
                Once(told, "stele.chosen", "talk.ask.stele_chosen", "talk.stonecutter.chosen");
                Once(told, "stele.tool", "talk.ask.stele_tool", "talk.stonecutter.tool");
                Once(told, "stele.who", "talk.ask.stele_who", "talk.stonecutter.who");
                return;
            }
            if (!w.SteleAsks) return;
            switch (w.SteleStage)
            {
                case 0:
                    Once(true, "stele.shadow", "talk.ask.stele_shadow", "talk.stonecutter.shadow");
                    Once(true, "stele.cough", "talk.ask.stele_cough", "talk.stonecutter.cough");
                    Once(true, "stele.food", "talk.ask.stele_food", "talk.stonecutter.food");
                    if (w.Heard.Contains("stele.shadow") || w.Heard.Contains("stele.cough")) Ask("talk.ask.stele_help_1", "talk.stonecutter.ask_name");
                    break;
                case 1:
                    Once(true, "stele.breath", "talk.ask.stele_breath", w.SteleTarget == "nobody" ? "talk.stonecutter.breath_worse" : "talk.stonecutter.breath");
                    Once(true, "stele.early", "talk.ask.stele_early", "talk.stonecutter.early");
                    Once(w.Heard.Contains("stele.food"), "stele.food2", "talk.ask.stele_food2", "talk.stonecutter.food2");
                    if (w.Heard.Contains("stele.breath") || w.Heard.Contains("stele.early")) Ask("talk.ask.stele_help_2", "talk.stonecutter.ask_hour");
                    break;
                default:
                    Once(true, "stele.song", "talk.ask.stele_song", w.SteleTarget == "nobody" ? "talk.stonecutter.song_worse" : "talk.stonecutter.song");
                    Once(true, "stele.own", "talk.ask.stele_own", "talk.stonecutter.own");
                    Once(w.SteleClues == 2, "stele.known", "talk.ask.stele_known", "talk.stonecutter.known");
                    if (w.Heard.Contains("stele.song") || w.Heard.Contains("stele.own")) Ask("talk.ask.stele_help_3", w.Heard.Contains("stele.known") ? "talk.stonecutter.ask_thread_known" : "talk.stonecutter.ask_thread");
                    break;
            }
        }

        /// <summary>What can be said to the one thing he asks each time.</summary>
        void SteleAnswers(List<TalkOption> list)
        {
            World w = World;
            void Say(string how, Action<string> tell, string part) => list.Add(new TalkOption { Text = Cut("talk.ask.stele_" + part + "_" + how).Replace("{duelist}", Session.Names.Of(VanDao.Core.World.DuelistId).BirthName), Pick = () => { tell(how); SetLine(Cut("talk.stonecutter." + part + "_" + how)); } });
            switch (w.SteleStage)
            {
                case 0:
                    if (PlayerName != null) Say("true", w.TellSteleName, "name");
                    Say("false", w.TellSteleName, "name");
                    if (w.DuelistAlive && Session.Names.Knows(VanDao.Core.World.PlayerId, VanDao.Core.World.DuelistId)) Say("him", w.TellSteleName, "name");
                    Say("kept", w.TellSteleName, "name");
                    break;
                case 1: foreach (string how in new[] { "true", "false", "kept" }) Say(how, w.TellSteleHour, "hour"); break;
                case 2: foreach (string how in new[] { "own", "cut", "kept" }) Say(how, w.TellSteleThread, "thread"); break;
            }
        }

        // ---- the stones ----

        TalkOption SteleWayOut() => new TalkOption { Text = T("ui.stele.leave"), Pick = () => Open(GameScreen.Play) };

        void TouchStele(string thing)
        {
            World w = World;
            var list = new List<TalkOption>();
            if (thing == VanDao.Core.World.StubSpot)
            {
                w.Hear("stele.stub");
                list.Add(SteleWayOut());
                Board("ui.mark.stelestub", w.SteleEnd == "nameless" ? T("ui.stele.stub_nameless") : Speak(T("ui.stele.stub"), w.Stele.Person.Id), list);
                return;
            }
            string end = w.SteleEnd;
            if (end != null || w.SteleFreed) { SteleBlank(end, list); return; }
            if (!w.SteleWaits) { list.Add(SteleWayOut()); Board("ui.mark.stele", T("ui.stele.covered"), list); return; }
            if (w.SteleShownDay < 0)
            {
                list.Add(new TalkOption { Text = T("ui.stele.do_look"), Pick = () => { w.ShowStele(); TouchStele(thing); } });
                list.Add(SteleWayOut());
                Board("ui.mark.stele", T("ui.stele.cloth"), list);
                return;
            }
            string text = Cut("ui.stele.text_" + w.SteleTarget) + "\n\n" + (w.Day < w.SteleDue ? Fill(T("ui.stele.days"), w.SteleDue - w.Day) : T(w.SteleLosses > 0 ? "ui.stele.again" : "ui.stele.tonight")) + "\n\n" + Cut("ui.stele.rule");
            if (w.CanWaitForReader) list.Add(new TalkOption { Text = Fill(T("ui.stele.do_wait"), w.SteleDue - w.Day), Pick = () => { w.WaitForReader(); TouchStele(thing); } });
            if (w.CanBeginReading) list.Add(new TalkOption { Text = T("ui.stele.do_cut"), Pick = () => { Open(GameScreen.Play); w.BeginReading(); } });
            list.Add(SteleWayOut());
            Board("ui.mark.stele", text, list);
        }

        /// <summary>The letters are gone, and somebody still has to fill in a line.</summary>
        void SteleBlank(string end, List<TalkOption> list)
        {
            World w = World;
            if (end != null) { list.Add(SteleWayOut()); Board("ui.mark.stele", end == "swap" || end == "gone" || end == "missed" ? Speak(Cut("ui.stele.after_" + end), w.Stele.Person.Id) : Cut("ui.stele.after_" + end), list); return; }
            string text = Cut("ui.stele.blank_" + w.SteleTarget) + "\n\n" + T("ui.stele.blank");
            void Ends(string how) { if (w.CanEndStele(how)) list.Add(new TalkOption { Text = Fill(T("ui.stele.do_" + how), w.Stele.ShareYears), Pick = () => { if (w.EndStele(how)) ToldStele(how); else Open(GameScreen.Play); } }); }
            Ends("swap");
            Ends("share");
            Ends("nameless");
            Ends("crossed");
            if (!w.CanStrikeTwice && w.SteleTarget == "self" && w.Origin != null) text += "\n\n" + T("ui.stele.fold");
            if (!w.HasSeen("ntower")) text += "\n\n" + T("ui.stele.tower");
            list.Add(SteleWayOut());
            Board("ui.mark.stele", text, list);
        }

        void ToldStele(string how)
        {
            World w = World;
            SteleDef d = w.Stele;
            string key = how == "crossed" && w.PastHow == VanDao.Core.World.PastGiven ? "ui.stele.end_crossed_new" : "ui.stele.end_" + how, item = how == "swap" ? d.SwapItem : how == "share" ? d.ShareItem : how == "nameless" ? d.NamelessItem : d.CrossedItem;
            string text = how == "nameless" ? T(key) : Speak(T(key), d.Person.Id);
            Board("ui.mark.stele", text.Replace("{stele}", SteleWord) + (w.Goods == null ? "" : "\n\n" + Fill(T("ui.road.got"), NameOf(w.Goods.Find(item)))), new List<TalkOption> { SteleWayOut() });
        }

        // ---- the names that are read ----

        static readonly string[] Tones = { "aàáảãạ", "ăằắẳẵặ", "âầấẩẫậ", "eèéẻẽẹ", "êềếểễệ", "iìíỉĩị", "oòóỏõọ", "ôồốổỗộ", "ơờớởỡợ", "uùúủũụ", "ưừứửữự", "yỳýỷỹỵ" };

        /// <summary>Every name that is one tone away from this one. The first vowel that carries a mark changes, or the first vowel of a word without any.</summary>
        internal static List<string> NearNames(string name)
        {
            var near = new List<string>();
            int from = 0;
            foreach (string word in name.Split(' '))
            {
                int at = -1, tone = 0;
                string row = null;
                for (int i = 0; i < word.Length; i++)
                {
                    char small = char.ToLowerInvariant(word[i]);
                    string r = Array.Find(Tones, x => x.IndexOf(small) >= 0);
                    if (r == null) continue;
                    if (i > 0 && row == null && (small == 'u' && char.ToLowerInvariant(word[i - 1]) == 'q' || small == 'i' && char.ToLowerInvariant(word[i - 1]) == 'g' && i < word.Length - 1)) continue; // part of the consonant
                    int t = r.IndexOf(small);
                    if (row != null && t == 0 && "ăâêôơư".IndexOf(r[0]) < 0) continue;
                    if (row != null && tone > 0) continue;
                    at = i; row = r; tone = t;
                    if (t > 0) break;
                }
                if (row != null)
                    // A word that ends in p, t, c or ch only has two tones.
                    foreach (int t in "ptc".IndexOf(char.ToLowerInvariant(word[word.Length - 1])) >= 0 || word.EndsWith("ch", StringComparison.Ordinal) ? new[] { 2, 5 } : new[] { 0, 1, 2, 3, 4, 5 })
                    {
                        if (t == tone) continue;
                        char c = char.IsUpper(word[at]) ? char.ToUpperInvariant(row[t]) : row[t];
                        near.Add(name.Substring(0, from + at) + c + name.Substring(from + at + 1));
                    }
                from += word.Length + 1;
            }
            return near;
        }

        string namesFor;
        List<string> nearNames;
        string[] otherNames;

        /// <summary>The name that is being read out right now, or null.</summary>
        public string CalledName
        {
            get
            {
                NameReading r = World.Reading;
                if (r == null) return null;
                string own = SteleWord;
                if (r.Own) return own;
                if (namesFor != own) { namesFor = own; nearNames = NearNames(own); otherNames = Array.FindAll(T("ui.stele.names").Split(','), n => n != own); }
                return r.Pick % 5 < 3 && nearNames.Count > 0 ? nearNames[r.Pick / 5 % nearNames.Count] : otherNames[r.Pick / 5 % otherNames.Length];
            }
        }

        string SteleHint
        {
            get
            {
                World w = World;
                NameReading r = w.Reading;
                return Fill(T(w.ReachesStele ? "ui.stele.hint" : "ui.stele.hint_far"), r.Need - r.Cuts, r.CallsLeft, SteleWord);
            }
        }

        /// <summary>What is open with him, for the book.</summary>
        string SteleTodo
        {
            get
            {
                World w = World;
                if (w.Stele == null || w.SteleStage == 0 || w.SteleEnd != null) return null;
                if (w.SteleFreed) return T("ui.stele.todo_blank");
                if (w.SteleShownDay >= 0) return w.Day < w.SteleDue ? Fill(T("ui.stele.todo_days"), w.SteleDue - w.Day) : Fill(T("ui.stele.todo_due"), Math.Max(0, w.SteleDue + w.Stele.LateDays - w.Day));
                if (w.SteleWaits) return T("ui.stele.todo_mount");
                return T(w.SteleAsks ? w.SteleStage == 1 ? "ui.stele.todo_coast" : "ui.stele.todo_town" : "ui.stele.todo_soon");
            }
        }

        IEnumerable<(string id, string name, Vec2 at, bool seen)> SteleMarks()
        {
            World w = World;
            Place land = w.Land.Def.Place;
            if (w.Stele == null) yield break;
            if (w.StonecutterLand == land && !w.HasGone(w.Stele.Person.Id) && (w.HasSeen("stonecutter") || w.HasHeardOf("stonecutter"))) yield return ("stonecutter", T("ui.mark.stonecutter"), w.SteleSpots(land).man, w.HasSeen("stonecutter"));
            if (land == Place.Mount && w.SteleShownDay >= 0) yield return ("stele", T("ui.mark.stele"), w.SteleSpots(land).stone, true);
        }

        void SayFromStele(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.SteleAnswered: Say(e.Amount == 1 ? "ui.stele.answered_first" : "ui.stele.answered", 2.4f); break;
                case EventKind.SteleLeft: Say("ui.stele.left", 5); break;
                case EventKind.SteleFreed: SteleBlank(null, new List<TalkOption>()); break;
                case EventKind.SteleLost: Board("ui.mark.stele", Fill(Cut("ui.stele.lost"), e.Amount), new List<TalkOption> { SteleWayOut() }); break;
            }
        }
    }
}
