using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>What the player is told about their own body, and everything that is said in the tent by the road.</summary>
    public sealed partial class GameFlow
    {
        const string DresserTopic = "dresser_end";
        static string Word(HurtKind k) => k.ToString().ToLowerInvariant();

        /// <summary>"Rách da ở bắp tay", and how it stands.</summary>
        public string HurtName(Hurt h) => T("ui.hurt." + Word(h.Kind) + (h.Severe ? ".severe" : ".mild")) + " " + T("ui.hurt.part." + Word(h.Kind) + "." + h.Part);
        string ByWhom(string by) => text.ContainsKey("ui.foe." + by) ? T("ui.foe." + by) : by == "carried" ? T("ui.hurt.by_carried") : T("ui.hurt.by_someone");

        /// <summary>For the corner of the screen: the worst of it first, or null for a whole body.</summary>
        public string HurtLine
        {
            get
            {
                World w = World;
                if (w.Hurts.Count == 0) return null;
                if (w.Dressing != null) return T("ui.hurt.dressing") + " " + Math.Min(100, w.DressedMs * 100 / Math.Max(1, w.DressNeedMs)) + "%";
                string s = "";
                foreach (Hurt h in w.Hurts) if (!h.Dressed) s += (s == "" ? "" : "\n") + T("ui.hurt." + Word(h.Kind) + (h.Severe ? ".severe" : ".mild")) + ": " + T("ui.hurt.open." + Word(h.Kind));
                if (s != "") return s + "\n" + T("ui.hurt.how");
                foreach (Hurt h in w.Hurts) s += (s == "" ? "" : ", ") + (s == "" ? T("ui.hurt." + Word(h.Kind) + (h.Severe ? ".severe" : ".mild")) : Lower(T("ui.hurt." + Word(h.Kind) + (h.Severe ? ".severe" : ".mild"))));
                return T("ui.hurt.dressed") + ": " + s;
            }
        }
        static string Lower(string s) => char.ToLower(s[0]) + s.Substring(1);
        /// <summary>What is wrong with the one across, or an empty string.</summary>
        public string FoeHurtLine => World.FoeSoft ? T("ui.hurt.foe_open") : World.FoeLeg && World.FoeArm ? T("ui.hurt.foe_both") : World.FoeLeg ? T("ui.hurt.foe_leg") : World.FoeArm ? T("ui.hurt.foe_arm") : "";

        void SayFromHurts(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.PlayerInjured: Say("ui.hurt.got." + e.Tag.ToLowerInvariant() + (e.Amount > 0 ? ".severe" : ".mild"), 5); break;
                case EventKind.HurtOpened: Say("ui.hurt.reopened", 4); break;
                case EventKind.HurtDressed: Say(e.Tag == "water" ? "ui.hurt.cooled" : "ui.hurt.done." + Word((HurtKind)e.Amount), 4); break;
                case EventKind.HurtHealed: Say(e.Amount > 0 ? "ui.hurt.scarred" : "ui.hurt.healed", 5); break;
                case EventKind.FoeMaimed: Say("ui.hurt.foe_" + e.Tag, 2.5f); break;
            }
        }

        // ---- the page about the body ----

        string BodyText()
        {
            World w = World;
            var lines = new List<string>();
            foreach (Hurt h in w.Hurts) lines.Add(HurtName(h) + ". " + Capital(Fill(T(h.Dressed ? h.Scars ? "ui.hurt.page_scar" : "ui.hurt.page_heals" : "ui.hurt.page_open"), h.Left, ByWhom(h.By))));
            string s = lines.Count == 0 ? T("ui.hurt.page_whole") : string.Join("\n", lines);
            if (w.Scars.Count > 0)
            {
                lines.Clear();
                for (int i = Math.Max(0, w.Scars.Count - 6); i < w.Scars.Count; i++) { Scar c = w.Scars[i]; lines.Add(Fill(T("ui.scar." + Word(c.Kind)), T("ui.hurt.part." + Word(c.Kind) + "." + c.Part), c.Day + 1, ByWhom(c.By))); }
                s += "\n\n" + T("ui.scar.title") + "\n" + string.Join("\n", lines);
                if (w.Scars.Count > 6) s += "\n" + Fill(T("ui.scar.more"), w.Scars.Count - 6);
                foreach (HurtKind k in HurtDef.Kinds) if (w.ScarsOf(k) > 0) s += "\n" + Fill(T("ui.scar.worth." + Word(k)), w.ScarsOf(k) * w.HurtRules.ScarPercent);
            }
            return s;
        }

        /// <summary>Whoever sees somebody bleed says something about it, once a day.</summary>
        string HurtGreeting(string id)
        {
            World w = World;
            if (!w.Wayfarers || w.HurtRules == null || w.OnRiver || w.IsHeir(id) || !w.NeedsDressing || w.PersonOf(id) == null) return "";
            if (bledFor != w.Day) { bledFor = w.Day; bledBefore.Clear(); }
            Hurt h = null;
            foreach (Hurt x in w.Hurts) if (!x.Dressed) { h = x; break; }
            return bledBefore.Add(id) ? T("talk.hurt.see_" + (w.IsDresser(id) ? "dresser" : w.PersonOf(id).Def.Trade == "healer" ? "healer" : Word(h.Kind))) + "\n\n" : "";
        }
        int bledFor = -1;
        readonly HashSet<string> bledBefore = new HashSet<string>();

        // ---- things round the tent ----

        static bool IsTentThing(string thing) => thing == VanDao.Core.World.PoleSpot || thing == VanDao.Core.World.LineSpot || thing.StartsWith(VanDao.Core.World.MatSpot, StringComparison.Ordinal);
        string TentPrompt(string thing) => T(thing == VanDao.Core.World.PoleSpot ? "ui.prompt.tent.pole" : thing == VanDao.Core.World.LineSpot ? "ui.prompt.tent.line" : World.CaseOn(thing[thing.Length - 1] - '0') == null ? "ui.prompt.tent.guest" : "ui.prompt.tent.mat");

        void TouchTent(string thing)
        {
            World w = World;
            var list = new List<TalkOption>();
            void Again(string said) => Board("ui.mark.dresser", said, list);
            void Leave() => list.Add(new TalkOption { Text = T("ui.tent.leave"), Pick = () => Open(GameScreen.Play) });
            if (thing == VanDao.Core.World.PoleSpot)
            {
                string pole = Fill(T(w.DresserEnd == "learn" ? "ui.tent.pole_learn" : w.NotchesCrossed >= w.HurtRules.Notches ? "ui.tent.pole_full" : "ui.tent.pole"), w.HurtRules.Notches, w.NotchesCrossed);
                if (!w.HurtSaid("pole")) list.Add(new TalkOption { Text = T("ui.tent.do_count"), Pick = () => { w.Hear("hurts.said.pole"); list.Clear(); Leave(); Again(pole); } });
                else { Leave(); Board("ui.mark.dresser", pole, list); return; }
                Leave();
                Board("ui.mark.dresser", T("ui.tent.pole_far"), list);
                return;
            }
            if (thing == VanDao.Core.World.LineSpot)
            {
                if (w.DresserHere && w.DresserEnd == null && !w.HurtSaid("line")) list.Add(new TalkOption { Text = T("ui.tent.do_line"), Pick = () => { w.Hear("hurts.said.line"); list.Clear(); Leave(); Again(T("ui.tent.line_count")); } });
                if (w.CanHelpThemselves) list.Add(new TalkOption { Text = T("ui.tent.do_self"), Pick = () => { bool did = w.HelpThemselves(); Open(GameScreen.Play); if (did) Say("ui.tent.self_done", 6); } });
                Leave();
                Board("ui.mark.dresser", T(w.DresserHere ? w.HurtSaid("line") && w.DresserEnd == null ? "ui.tent.line_count" : "ui.tent.line" : "ui.tent.line_alone"), list);
                return;
            }
            OpenMat(thing[thing.Length - 1] - '0');
        }

        void OpenMat(int mat)
        {
            World w = World;
            var list = new List<TalkOption>();
            void Leave() => list.Add(new TalkOption { Text = T("ui.tent.leave"), Pick = () => Open(GameScreen.Play) });
            void Then(string said) { list.Clear(); Leave(); Board("ui.mark.dresser", said, list); }
            PatientCase c = w.CaseOn(mat);
            if (c == null)
            {
                string who = w.Guest == null ? T("ui.hurt.by_someone") : ByWhom(w.Guest);
                if (w.Guest != null && !w.GuestSpoken)
                {
                    void Say2(string how, string label, bool can = true) { if (can) list.Add(new TalkOption { Text = label, Pick = () => { w.MakeUp(how); Then(T("ui.tent.guest_" + how)); } }); }
                    Say2("sorry", T("ui.tent.do_sorry"));
                    Say2("pay", Fill(T("ui.tent.do_pay"), w.HurtRules.GuestCoins), w.Coins >= w.HurtRules.GuestCoins);
                    Say2("ask", T("ui.tent.do_ask"));
                }
                Leave();
                Board("ui.mark.dresser", Capital(Fill(T(w.GuestSpoken ? "ui.tent.guest_spoken" : "ui.tent.guest"), who)), list);
                return;
            }
            if (w.CaseResult(mat) is string done) { Leave(); Board("ui.mark.dresser", T("ui.case." + c.Id + (done == "right" ? ".after" : ".after_wrong")), list); return; }
            foreach (string cure in HurtDef.Cures)
            {
                string how = cure;
                list.Add(new TalkOption
                {
                    Text = T("ui.tent.do_" + how),
                    Pick = () =>
                    {
                        int before = w.HurtsRight;
                        bool right = w.Treat(mat, how);
                        string said = right ? T("ui.case." + c.Id + ".right") : T(w.DresserHere ? "ui.tent.wrong" : "ui.tent.wrong_alone") + " " + T("ui.case." + c.Id + ".why");
                        if (right && w.HurtRules.CaseCoins > 0) said += "\n\n" + Fill(T("ui.tent.thanks"), w.HurtRules.CaseCoins);
                        if (right && before < w.HurtRules.HandsAt && w.HasHands) said += "\n\n" + T("ui.tent.hands");
                        else if (right && before < w.HurtRules.MendAt && w.HurtsRight >= w.HurtRules.MendAt) said += "\n\n" + T("ui.tent.mend");
                        Then(said);
                    }
                });
            }
            Leave();
            Board("ui.mark.dresser", T("ui.case." + c.Id) + "\n\n" + T(w.Heard.Contains("hurts.met." + c.Id) ? "ui.tent.known" : "ui.tent.what"), list);
        }

        IEnumerable<(string id, string name, Vec2 at, bool seen)> TentMarks()
        {
            World w = World;
            if (w.HurtRules != null && w.Land.Def.Place == Place.Plain && (w.HasSeen(HurtDef.Dresser) || w.HasHeardOf(HurtDef.Dresser))) yield return (HurtDef.Dresser, T("ui.mark.dresser"), w.TentAt, w.HasSeen(HurtDef.Dresser));
        }

        string HurtTodo { get { World w = World; return w.HurtRules == null || w.Hurts.Count == 0 ? null : T(w.NeedsDressing ? "ui.hurt.todo_open" : w.HasSeen(HurtDef.Dresser) && w.DresserHere ? w.TentOpensIn == 0 || w.DresserEnd != null ? "ui.hurt.todo_tent" : "ui.hurt.todo_wait" : "ui.hurt.todo_rest"); } }
        string DresserTodo { get { World w = World; return w.HurtRules == null || !w.DresserHere || w.DresserEnd != null || !(w.HurtSaid("pole") || w.HurtSaid("line") || w.HurtSaid("bears")) ? null : T(w.HurtSaid("truth") ? "ui.tent.todo_choose" : w.KnowsHisWay ? "ui.tent.todo_ask" : "ui.tent.todo_look"); } }

        // ---- the one who looks after them ----

        string DresserLine(string id)
        {
            World w = World;
            if (!w.IsDresser(id)) return null;
            if (w.DresserEnd is string end) return T("talk.dresser.after_" + end);
            string s = T(w.HeBears is HurtKind k ? "talk.dresser.bears_" + Word(k) : w.TimesGiven > 0 ? "talk.dresser.again" : "talk.dresser.waiting");
            return w.TimesGiven >= w.HurtRules.Notches - w.HurtRules.Crossed - 2 ? s + "\n\n" + T("talk.dresser.fading") : s;
        }

        void HurtOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.HurtRules == null || topic != null || w.IsHeir(id) || w.OnRiver) return;
            void Do(string label, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = label, Meant = next != null, Pick = () => SetLine(act(), next) }); }
            void Once(bool when, string key) { if (when && !w.HurtSaid(key)) Do(T("talk.ask.hurt_" + key), () => { w.Hear("hurts.said." + key); return T("talk.dresser." + key); }); }
            if (!w.IsDresser(id))
            {
                if (w.PersonOf(id)?.Def.Trade != "healer") return;
                int price = w.HurtRules.HealerCoins;
                if (w.CanBeMended) Do(Fill(T("talk.ask.hurt_healer"), price), () => T(w.MendAll(price) ? "talk.healer.hurt" : "talk.poor"));
                if (w.HurtSaid("line") || w.HurtSaid("bears")) Once(w.DresserEnd == null, "tao");
                return;
            }
            if (w.CanBeTreated) Do(T(w.DresserEnd == null ? "talk.ask.hurt_treat" : "talk.ask.hurt_treat_plain"), () =>
            {
                string end = w.DresserEnd;
                Hurt h = w.LieInTent();
                if (h == null) return T("talk.dresser.full");
                if (end != null) return T("talk.dresser.treated_plain");
                string said = Fill(T("talk.dresser.treated_" + Word(h.Kind)), HurtName(h));
                if (w.DresserEnd != "spent") return said + (w.HurtRules.Notches - w.NotchesCrossed <= 2 ? "\n\n" + T("talk.dresser.treated_last") : "");
                w.TakeWhatHeLeft();
                return T("talk.dresser.end_spent") + "\n\n" + Fill(T("ui.road.got"), NameOf(w.Goods.Find(w.HurtRules.EndItems["spent"])));
            });
            else if (w.Hurts.Count > 0 && w.DresserEnd == null) Do(T("talk.ask.hurt_treat"), () => Fill(T("talk.dresser.full"), Math.Max(1, w.TentOpensIn)));
            Once(true, "who");
            Once(true, "learnhow");
            if (w.DresserEnd != null) { Once(true, "later_" + w.DresserEnd); return; }
            Once(w.HeBears != null, "bears");
            Once(w.HurtSaid("pole"), "notches");
            Once(w.HurtSaid("line"), "cloth");
            Once(w.KnowsHisWay, "truth");
            if (w.HurtSaid("truth")) Do(T("talk.ask.hurt_decide"), () => T("talk.dresser.decide"), DresserTopic);
        }

        void DresserEnds(List<TalkOption> list)
        {
            World w = World;
            foreach (string end in HurtDef.Ends)
            {
                string how = end;
                if (!w.CanEndDresser(how)) continue;
                list.Add(new TalkOption
                {
                    Text = T("talk.ask.hurt_end_" + how),
                    Pick = () =>
                    {
                        if (!w.EndDresser(how)) { Open(GameScreen.Play); return; }
                        SetLine(T("talk.dresser.end_" + how) + "\n\n" + Fill(T("ui.road.got"), NameOf(w.Goods.Find(w.HurtRules.EndItems[how]))));
                    }
                });
            }
            if (!w.CanEndDresser("learn")) list.Add(new TalkOption { Text = T("talk.ask.hurt_other"), Pick = () => SetLine(T("talk.dresser.other")) });
            list.Add(new TalkOption { Text = T("talk.ask.hurt_not_yet"), Pick = () => SetLine(T("talk.dresser.not_yet")) });
        }
    }
}
