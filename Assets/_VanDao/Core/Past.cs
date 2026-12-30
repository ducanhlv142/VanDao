using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Numbers of the player's own story.</summary>
    public sealed class PastDef
    {
        /// <summary>What it costs to keep a lamp oneself, and how much faster somebody learns who owes nobody.</summary>
        public int KeepYears, FreePercent;
        /// <summary>Between two knocks, and from one three to the next.</summary>
        public int KnockMs, KnockEveryMs;

        internal static PastDef Parse(JsonObject o)
        {
            var d = new PastDef { KeepYears = o.Int("keepYears", 0, 40), FreePercent = o.Int("freePercent", 100, 300) };
            int Ticks(string key) { int ms = o.Int(key, World.TickMs, 60000); return ms % World.TickMs == 0 ? ms : throw new DataException(o.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.KnockMs = Ticks("knockMs"); d.KnockEveryMs = Ticks("knockEveryMs");
            if (d.KnockEveryMs <= 4 * d.KnockMs) throw new DataException(o.Where + ".knockEveryMs: no time to answer");
            o.Done();
            return d;
        }
    }

    /// <summary>
    /// What the player finds out about themselves: three things in the three wide lands, in any order, and then the mound behind the store.
    /// Everything that happened is kept in Heard, so a save needs nothing new.
    /// </summary>
    public sealed partial class World
    {
        public const string PastAnswered = "answered", PastKept = "kept", PastGiven = "given";
        public static readonly string[] PastClues = { "past.knock", "past.sea", "past.book" };

        bool SawGrave => Storied && Heard.Contains("saw_grave");
        bool PastEnd(string how) => Heard.Contains("past_end." + how);
        public bool PastEnded => PastEnd(PastAnswered) || PastEnd(PastKept) || PastEnd(PastGiven);
        public string PastHow => PastEnd(PastAnswered) ? PastAnswered : PastEnd(PastKept) ? PastKept : PastEnd(PastGiven) ? PastGiven : null;
        /// <summary>The player took what was left in the lamp, and nobody can come any more.</summary>
        public bool LenderGone => Heard.Contains("named_self");

        public int PastCluesFound { get { int n = 0; foreach (string c in PastClues) if (Heard.Contains(c)) n++; return n; } }
        bool CanLearn(string clue) => Free && SawGrave && !PastEnded && !Heard.Contains(clue);
        /// <summary>By the first eye of any land, whatever has become of the iron in it.</summary>
        public bool CanKnock => CanLearn("past.knock") && EyeBeside == 0;
        public bool CanHearSea => CanLearn("past.sea") && AtCoast && Reaches(CoastDef.Steps);
        public bool CanFindEntry => CanLearn("past.book") && InTown && Reaches(TownDef.Archive) && Hour != TownHour.Night;
        internal void LearnPast(string clue) { if (clue == "past.knock" ? CanKnock || CanKnockThrough(TalkPartner) : clue == "past.sea" ? CanHearSea : CanFindEntry) Heard.Add(clue); }
        /// <summary>Somebody sits where the iron was, and has to be asked.</summary>
        public bool CanKnockThrough(string id) => id != null && VeinSeated && CanLearn("past.knock") && Veins.Rival(id) != null && Veins.Rival(id).Land == Place && SitterAt(Place, 0) == id;

        // ---- the mound ----

        bool GraveSettled => Heard.Contains("grave_took") || Heard.Contains("grave_left");
        public bool PastWaits => Storied && GraveSettled && PastCluesFound == PastClues.Length && !PastEnded;
        /// <summary>How often the player has knocked back since sitting down. It takes three.</summary>
        public int Knocks { get; private set; }
        public const int KnocksNeeded = 3;
        /// <summary>Somebody can be seen sitting beside the mound.</summary>
        public bool SitsByGrave => !LenderGone && (PastWaits && Knocks >= KnocksNeeded || PastEnd(PastAnswered));
        int knockMs;
        bool knocked;

        /// <summary>True once whoever is there has been answered.</summary>
        internal bool KnockBack()
        {
            if (!PastWaits || !AtGrave) return false;
            if (Knocks < KnocksNeeded) { Knocks++; knocked = true; }
            return Knocks >= KnocksNeeded;
        }

        /// <summary>Three knocks from below, then time to answer.</summary>
        void TickPast()
        {
            if (!PastWaits || !AtGrave) { Knocks = 0; knockMs = 0; knocked = false; return; }
            if (knocked) { knocked = false; knockMs = 4 * Opening.Past.KnockMs; Emit(EventKind.Murmured, PlayerPos, 0, "bark.past.knock_back"); return; }
            if (Knocks == 0 && knockMs % Opening.Past.KnockMs == 0 && knockMs / Opening.Past.KnockMs < 3) Emit(EventKind.Murmured, Opening.Dock.Grave, 0, "bark.past.knock_" + (knockMs / Opening.Past.KnockMs + 1));
            knockMs = (knockMs + TickMs) % Opening.Past.KnockEveryMs;
        }

        public bool CanSettlePast(string how) => PastWaits && AtGrave && (how == PastAnswered || how == PastGiven || how == PastKept && Years > Opening.Past.KeepYears);
        internal void SettlePast(string how)
        {
            if (!CanSettlePast(how)) return;
            Heard.Add("past_end." + how);
            Heard.Add("lender");
            if (Heard.Add("lamp_named") && how != PastGiven) Heard.Add("named_lender");
            if (how == PastKept) Years -= Opening.Past.KeepYears;
        }

        // ---- what stays afterwards ----

        /// <summary>Looking at qi costs nothing to somebody it looks back at.</summary>
        public bool GazesFreely => PastEnd(PastAnswered);
        /// <summary>The sea and those who wait in it know their own.</summary>
        bool SeaKnowsMe => PastEnd(PastAnswered);
        int LearnPercent => PastEnd(PastGiven) ? Opening.Past.FreePercent : 100;

        /// <summary>Once between two nights somebody stands up in front of the player, as on the boat.</summary>
        bool StoodUpFor()
        {
            if (!PastEnd(PastKept) || !ShadeHere || !Heard.Add("guard_spent")) return false;
            Vec2 at = ShadePos;
            PlayerHp = Opening.SavedHp;
            ShadePos = Resolve(at + (at - PlayerPos).NormalizedOr(new Vec2(1, 0)) * 2, Tuning.DuelistRadius);
            SetShade(ShadePhase.Recover);
            Emit(EventKind.RiverSaved, at, 0, LenderGone ? "small" : "lender");
            return true;
        }

#if VANDAO_DEV
        /// <summary>For the automatic run only: to one of the three places, at a time when it has something to say.</summary>
        public void RehearsePast(string clue)
        {
            if (clue == "past.sea") while (SpringIn > 0) PassDays(1);
            if (clue == "past.book" && Hour != TownHour.Day) PassDays(1);
            for (int k = 0; k < LandMap.Lairs.Count; k++) LairDays[k] = Day;
            if (InTown) Watch.Clear();
            if (clue == "past.knock") { RehearseEye(0); return; }
            if (AtCoast) WaitTide(TidePhase.Low);
            TickWildFolk();
            RehearseStand(LandMap.Ground.Points[AtCoast ? CoastDef.Steps : TownDef.Archive]);
        }
#endif
    }

    /// <summary>The same in words. Every line has to hold for all three origins, and for lives that began before there was a boat.</summary>
    public sealed partial class GameFlow
    {
        /// <summary>One step at a time, and first whatever is close by.</summary>
        string PastLine => PastStep is string step ? step == "sea_now" ? T("ui.past.todo_sea_now") : step == "sea" ? Fill(T("ui.past.todo_sea"), World.SpringIn) : T("ui.past.todo_" + step) : null;

        /// <summary>Which step comes next: "abbot", "crate", "grave", "sea", "sea_now", "knock", "book", or null.</summary>
        string PastStep
        {
            get
            {
                World w = World;
                if (!w.Storied) return null;
                bool Knows(string s) => w.Heard.Contains(s);
                if (w.PastEnded)
                {
                    if (Knows("past_lead")) return Knows("past_crate") || !w.CampFound ? null : "crate";
                    return w.KnowsTemple ? "abbot" : null;
                }
                if (w.PastWaits) return "grave";
                bool book = !Knows("past.book"), knock = !Knows("past.knock"), sea = !Knows("past.sea");
                if (!Knows("grave_took") && !Knows("grave_left") || !book && !knock && !sea) return null;
                string Sea() => w.SpringIn == 0 ? "sea_now" : "sea";
                if (sea && w.AtCoast) return Sea();
                if (knock && w.Place == Place.Plain) return "knock";
                return book ? "book" : knock ? "knock" : Sea();
            }
        }

        void KnockAtNail()
        {
            World w = World;
            w.LearnPast("past.knock");
            Narrate(EyeKey(w.Place, 0), "ui.past.knock." + (w.VeinPulled ? "pulled" : w.VeinKept ? "kept" : "nailed"));
        }

        /// <summary>Answers for people who only have something to say because of who asks.</summary>
        void PastOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Opening == null || w.OnRiver) return;
            bool heir = w.IsHeir(id);
            void Do(string key, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = T(key), Pick = () => SetLine(act(), next) }); }
            void Once(bool when, string flag, string key, Func<string> reply) { if (when && !w.Heard.Contains(flag)) Do(key, () => { w.Hear(flag); return reply(); }); }

            if (id == VanDao.Core.World.FerrymanId)
            {
                // Whoever rows now was told the old stories too, so a life without a beginning can still get one.
                if (heir && w.Origin == null && w.AtLanding)
                {
                    if (topic == "recall") foreach (OriginDef o in w.Opening.Origins) Do("talk.ask.origin." + o.Id, () => { w.BecomeOrigin(o.Id); return T("talk.heir.recalled"); });
                    else if (topic == null) Do("talk.ask.recall", () => T("talk.heir.recall"), "recall");
                }
                if (topic == null && !heir && w.AtLanding && w.PastEnded && (w.PastHow != VanDao.Core.World.PastGiven || HasOwnName))
                    Once(true, "past_told_her", "talk.ask.past_her", () => { if (PlayerName != null) Introduce(id); return T("talk.luc_nghi.past_" + w.PastHow); });
                return;
            }
            if (id == VanDao.Core.World.DuelistId || id == VanDao.Core.World.SisterId || !w.Storied) return;
            string how = w.PastHow, trade = w.PersonOf(id).Def.Trade;
            if (id == w.Paths?.AbbotId)
            {
                if (topic != "talk") return;
                Once(w.PastEnded, "past_lead", "talk.ask.past_abbot", () => T("talk.abbot.past_" + how) + "\n\n" + T("talk.abbot.past_lead"));
                Once(CanAskOfStrands, "past_strands", "talk.ask.past_strands", () => T("talk.abbot.strands") + " " + T(w.LenderGone ? "talk.abbot.strands_spent" : w.Heard.Contains("rift_saw.0") ? "talk.abbot.strands_seen" : "talk.abbot.strands_pour"));
                return;
            }
            if (topic != null) return;
            if (id == w.Opening.Dock.BookId)
            {
                if (w.CanAskOfGrave) Do("talk.ask.grave", () => { w.Hear("mound_told"); return heir ? T("talk.heir.grave") : T("talk.fisher.grave." + w.Origin.Id) + " " + T("talk.fisher.grave"); });
                Once(w.PastEnded && !heir, "past_told_fisher", "talk.ask.past_fisher", () => T("talk.fisher.past_" + how));
            }
            if (w.CanKnockThrough(id)) Do("talk.ask.past_knock", () => { w.LearnPast("past.knock"); return T("talk.past_seated"); });
            if (heir) return;
            if (trade == "healer") Once(w.Heard.Contains("saw_grave") && !w.PastEnded, "past_pulse", "talk.ask.past_pulse", () => T("talk.healer.past_pulse"));
            if (trade == "tinker")
            {
                Once(w.Heard.Contains("past.knock") && !w.PastEnded, "past_piece", "talk.ask.past_piece", () => T("talk.tinker.past_piece"));
                Once(w.PastEnded, "past_told_tinker", "talk.ask.past_tinker", () => T(w.Heard.Contains("past_piece") ? "talk.tinker.past_after" : "talk.tinker.past_piece_late"));
            }
            if (trade == "talismanist") Once(how == VanDao.Core.World.PastAnswered, "past_told_talismanist", "talk.ask.past_talismanist", () => T("talk.talismanist.past_answered"));
        }

        bool CanAskOfStrands => World.Storied && !World.PastEnded && !World.Heard.Contains("past_strands") && World.PastCluesFound >= 2;
        bool PastWithAbbot => World.Storied && (CanAskOfStrands || World.PastEnded && !World.Heard.Contains("past_lead"));

        // ---- at the mound, in the end ----

        /// <summary>The same words whether somebody says them or has carved them where nobody would look.</summary>
        void OpenPast(int page = 0)
        {
            World w = World;
            string who = w.Origin.Id, there = w.LenderGone ? "gone" : "near";
            var list = new List<TalkOption>();
            void Next(string key) => list.Add(new TalkOption { Text = T(key), Pick = () => OpenPast(page + 1) });
            string text;
            if (page == 0) { text = T(w.LenderGone ? "ui.past.meet.gone" : "ui.past.meet." + who); Next("ui.past.ask_who"); }
            else if (page == 1) { text = T("ui.past.night." + who); Next("ui.past.ask_me"); }
            else if (page == 2) { text = T("ui.past.answer"); Next("ui.past.ask_why"); }
            else
            {
                text = T("ui.past.oil." + there) + "\n\n" + T("ui.past.choose");
                foreach (string how in new[] { VanDao.Core.World.PastAnswered, VanDao.Core.World.PastKept, VanDao.Core.World.PastGiven })
                    if (w.CanSettlePast(how)) list.Add(new TalkOption { Text = Fill(T("ui.past.do_" + how), w.Opening.Past.KeepYears), Pick = () => EndPast(how, there) });
                list.Add(new TalkOption { Text = T("ui.past.do_wait"), Pick = () => Open(GameScreen.Play) });
            }
            Board("ui.grave", Speak(text, null), list);
        }

        void EndPast(string how, string there)
        {
            World.SettlePast(how);
            string text = Speak(T("ui.past.end_" + how) + "\n\n" + T("ui.past.end_" + how + "." + there), null);
            var list = new List<TalkOption>();
            if (how == VanDao.Core.World.PastGiven) list.Add(NameMyself);
            Board("ui.grave", Fill(text, World.Opening.Past.KeepYears), list);
        }

        /// <summary>The grave when it knocks, when it is over, or not at all. False: nothing of this kind to do here.</summary>
        bool TouchPast()
        {
            World w = World;
            if (w.PastWaits) { if (w.KnockBack()) OpenPast(); return true; }
            if (!w.PastEnded) return false;
            if (w.PastHow == VanDao.Core.World.PastGiven && !HasOwnName) Board("ui.grave", T("ui.past.after_nameless"), new List<TalkOption> { NameMyself });
            else Narrate("ui.grave", "ui.past.after_" + w.PastHow);
            return true;
        }

        string GravePrompt => World.PastWaits ? Fill(T("ui.prompt.grave.knock"), World.Knocks, VanDao.Core.World.KnocksNeeded) : T("ui.prompt.grave");

        // ---- a name of one's own ----

        bool namingSelf;
        /// <summary>What the naming board is for.</summary>
        public string NamingTitle => namingBeast != null ? Fill(T("ui.naming.beast"), KindName(namingBeast)) : T(namingSelf ? "ui.naming.self" : "ui.naming");
        public bool HasOwnName => OwnName != null;
        /// <summary>The name somebody chose for themselves after giving the first one back, or null.</summary>
        string OwnName => Session.Names != null && Session.Names.Has(VanDao.Core.World.PlayerId) ? Session.Names.Of(VanDao.Core.World.PlayerId).On(NameKind.Alias, World.Day)?.Text : null;
        TalkOption NameMyself => new TalkOption { Text = T("ui.past.do_name"), Pick = BeginSelfNaming };

        void BeginSelfNaming()
        {
            namingSelf = true;
            namingBeast = null;
            round = 0;
            TypedName = "";
            NamingProblem = null;
            Suggest();
            Open(GameScreen.Naming);
        }

        List<FactionName> OwnNames()
        {
            var book = new NameBook(worldSeed + ".own." + round, words);
            Gender g = Catalog.ResolvePart("sex", Session.Appearance.SexId) == "sex.female" ? Gender.Female : Gender.Male;
            var list = new List<FactionName>();
            for (int i = 0; i < 3; i++) list.Add(new FactionName { Name = book.Generate(new NameRequest { PersonId = "own." + i, RegionId = "region.ben_tro", GroupId = "player", Gender = g }).BirthName, Reason = T("ui.naming.self_reason_" + i) });
            return list;
        }

        void TakeOwnName()
        {
            string name = NameText.Clean(TypedName);
            if (PlayerName != null && NameText.Key(PlayerName) == NameText.Key(name)) { NamingProblem = "given"; return; }
            if (!Session.Names.Has(VanDao.Core.World.PlayerId)) CallPlayer(Session.Names, name);
            Session.Names.Add(VanDao.Core.World.PlayerId, NameKind.Alias, name, World.Day, "chosen after the first one was given back");
            Narrate("ui.grave", "ui.past.named");
        }
    }
}
