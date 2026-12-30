using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Everything about days, money and belonging that is said rather than done, and the screen where a sect gets its name.</summary>
    public sealed partial class GameFlow
    {
        const int MaxOptions = 6;
        string topic;

        static string Fill(string s, params object[] values)
        {
            for (int i = 0; i < values.Length; i++) s = s.Replace("{" + i + "}", Convert.ToString(values[i], System.Globalization.CultureInfo.InvariantCulture));
            return s;
        }

        /// <summary>Someone with a life under way does not lose it to one key.</summary>
        bool Settled => World.PlayerAlive && (OnErrand || World.KnowsTemple || World.CarriesFinds || World.RootDay >= 0);

        public string StandingLine
        {
            get
            {
                World w = World;
                if (w.Paths == null || !w.KnowsTemple && w.Day == 0) return null;
                if (w.Watching) return Fill(T("ui.path.watch"), (w.WatchLeftMs + 999) / 1000, w.LampsLit, w.TempleLamps.Count);
                string s = RealmAndStage + (w.Realm > Realm.Qi ? ", " + T("grade." + w.Grades[(int)w.Realm - 1].ToString().ToLowerInvariant()) : "") + "\n" + Fill(T("ui.path.standing"), w.Day + 1, w.Coins, w.Years, w.Progress / 1000, w.Pages, VanDao.Core.World.FullPages);
                if (w.Disciple) s += "\n" + Fill(T("ui.path.disciple"), w.TempleName, w.Merit);
                if (w.Sect != null) s += "\n" + Fill(T(w.LeadsSect ? "ui.path.sect" : "ui.path.founder"), w.Sect.Name, w.Sect.Treasury, w.Sect.Trust);
                string hint = PathHint;
                return hint == null ? s : s + "\n" + hint;
            }
        }

        string PathHint
        {
            get
            {
                World w = World;
                if (!w.CanGrow) return T("ui.path.summit");
                if (w.Realm == Realm.Soul && !w.KnowsWayUp) return T("ui.path.way_up");
                if (!w.KnowsWayOut && w.Progress >= VanDao.Core.World.FullProgress / 2) return Fill(T("ui.path.lands"), w.LandsOpened, w.Souls.Lands);
                if (w.ReadyToAscend) return T(w.KnowsVein ? "ui.path.ready" : "ui.path.ready_where");
                if (w.StudentId != null && w.Sect == null) return Fill(T("ui.path.found"), w.Paths.FoundCoins);
                if (w.Disciple) return T("ui.path.serve");
                if (w.Pages >= VanDao.Core.World.FullPages && w.Progress >= VanDao.Core.World.FullProgress / 2 && GateHint is string gate) return gate;
                if (w.Pages < VanDao.Core.World.FullPages) return w.KnowsVein || w.RulesRead ? T("ui.path.pages") : T("ui.path.go");
                return T("ui.path.sit");
            }
        }

        // ---- lines ----

        bool Recalls(string id, string kind) => VanDao.Core.World.Remembers(World.PersonOf(id).Memories, kind);

        /// <summary>For people whose words depend on where the player stands with them, or null for an ordinary villager.</summary>
        string PathLine(string id)
        {
            World w = World;
            if (w.Paths == null) return null;
            if (id == w.StudentId)
                return T(w.Sect == null ? "talk.student.waiting" : !w.LeadsSect ? "talk.student.leader" : w.Sect.Trust < w.Paths.WarnTrust ? "talk.student.unhappy" : !w.Sect.Taught ? "talk.student.untaught" : "talk.student.steady");
            if (id == w.Paths.AbbotId && w.TempleRenamed && !w.ReadyToAscend) return T(w.IsHeir(w.Paths.WandererId) ? "talk.abbot.alone" : "talk.abbot.renamed");
            if (id == w.Paths.AbbotId)
                return T(w.Disciple ? (w.ReadyToAscend ? "talk.abbot.ready" : "talk.abbot.disciple") : w.LeadsSect ? "talk.abbot.founder" : Recalls(id, "left") ? "talk.abbot.left" : w.TrialPassed ? "talk.abbot.passed" : Recalls(id, "sold_years") ? "talk.abbot.seller" : w.Heard.Contains("red_saw") && !w.RulesRead ? "talk.abbot.expected" : "talk.abbot.waiting");
            if (id == w.Paths.NoviceId) return T(Recalls(id, "went_unpaid") ? "talk.novice.unpaid" : w.Disciple ? "talk.novice.fellow" : "talk.novice.waiting");
            if (id == w.Paths.WandererId) return T(w.Heard.Contains("told_abbot") ? "talk.wanderer.tea" : w.Disciple ? "talk.wanderer.disciple" : w.Sect != null ? "talk.wanderer.founder" : w.Pages >= VanDao.Core.World.FullPages ? "talk.wanderer.complete" : "talk.wanderer.waiting");
            return null;
        }

        // ---- answers ----

        void PathOptions(string id, List<TalkOption> list)
        {
            World w = World;
            PathsDef p = w.Paths;
            if (p == null || w.OnRiver) return;
            void Do(string label, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = label, Pick = () => SetLine(act()) }); }
            bool heir = w.IsHeir(id);
            void Ask(string key, Action does, string reply) => Do(T(key), () => { does(); return T(reply); });
            void Turn(string key, string to, string line) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = T(key), Pick = () => SetLine(T(line), to) }); }

            if (id == Her) { if (w.HasHerLamp) Ask("talk.ask.give_lamp", w.GiveHerLamp, "talk.sister.given_lamp"); return; }
            void Matter(string after, string done, string key, string reply) { if (!heir && w.Heard.Contains(after) && !w.Heard.Contains(done)) Ask(key, () => w.Hear(done), reply); }
            if (id == VanDao.Core.World.FerrymanId)
            {
                Matter("nameless_lamp", "lamp_night", "talk.ask.that_night", "talk.luc_nghi.that_night");
                Matter("half_paid", "her_brother", "talk.ask.half_paid", "talk.luc_nghi.half_paid");
                return;
            }
            if (id == Him) return;

            string trade = w.PersonOf(id).Def.Trade;
            if (trade == "herbalist" && !w.KnowsTemple) Ask("talk.ask.temple", w.LearnOfTemple, heir ? "talk.heir.temple" : "talk.herbalist.temple");
            if (id == p.AbbotId) AbbotOptions();
            if (id == p.WandererId)
            {
                if (w.CanBuyPage) Do(Fill(T("talk.ask.buy_page"), p.PageCoins), () => { w.BuyPage(); if (w.Pages >= 2) w.Hear("crossed_line"); return T(heir ? "talk.heir.page" : "talk.wanderer.page_" + w.Pages); });
                if (!w.KnowsVein) Ask("talk.ask.vein", w.LearnOfVein, heir ? "talk.heir.vein" : "talk.wanderer.vein");
                Do(T("talk.ask.founding"), () => { w.LearnOfFounding(); return Fill(T(heir ? "talk.heir.founding" : "talk.wanderer.founding"), p.FoundCoins); });
                Matter("crossed_line", "line_writer", "talk.ask.crossed_line", "talk.wanderer.crossed_line");
            }
            if (id == p.NoviceId && !heir && id != w.StudentId) Ask("talk.ask.novice_age", () => w.Hear("nameless_lamp"), "talk.novice.age");
            if (id == p.NoviceId) Matter("first_redeemer", "half_paid", "talk.ask.first_redeemer", "talk.novice.first_redeemer");
            if (trade == "porter") Do(T("talk.ask.haul"), () => Fill(T(heir ? "talk.heir.haul" : "talk.porter.haul"), w.Haul()));
            if ((trade == "porter" || id == p.NoviceId) && w.CanTakeStudent)
                Do(T("talk.ask.recruit"), () => T(w.TakeStudent(id) ? (heir ? "talk.heir.follows" : "talk." + trade + ".follows") : heir ? "talk.heir.refuses" : "talk." + trade + ".refuses"));
            if (id == w.StudentId) StudentOptions();

            void AbbotOptions()
            {
                if (topic == "leave")
                {
                    if (w.CanLeave(false)) Do(Fill(T("talk.ask.leave_coins"), p.LeaveCoins), () => { w.Leave(false); return T("talk.abbot.left_coins"); });
                    if (w.CanLeave(true)) Do(Fill(T("talk.ask.leave_years"), p.LeaveYears), () => { w.Leave(true); return T("talk.abbot.left_years"); });
                    Ask("talk.ask.stay", () => { }, "talk.abbot.stay");
                    return;
                }
                if (topic == "years")
                {
                    if (w.CanSellYear) Do(Fill(T("talk.ask.sell_year"), p.YearCoins), () => { w.SellYear(); return Fill(T("talk.abbot.sold"), w.Years); });
                    Ask("talk.ask.keep_years", () => { }, "talk.abbot.keep");
                    return;
                }
                bool Pending(string after, string done) => w.Heard.Contains(after) && !w.Heard.Contains(done);
                if (topic == "talk")
                {
                    if (w.Disciple && w.CanSellYear) Turn("talk.ask.years", "years", "talk.abbot.years");
                    Matter("line_writer", "told_abbot", "talk.ask.tell_writer", "talk.abbot.told_writer");
                    Matter("nameless_lamp", "lamp_paid", "talk.ask.nameless_lamp", "talk.abbot.nameless_lamp");
                    Ask("talk.ask.nothing", () => { }, "talk.abbot.keep");
                    return;
                }
                if (!w.Disciple && !w.LeadsSect)
                {
                    if (!w.RulesRead) Do(T("talk.ask.rules"), () => { w.ReadRules(); return Fill(T("talk.abbot.rules"), p.RoomMerit, p.PageMerit, p.InnerWatches, p.LeaveCoins, p.LeaveYears, p.PassLamps); });
                    else if (w.CanJoin) Ask("talk.ask.join", w.Join, "talk.abbot.joined");
                }
                if (w.CanWatch) list.Add(new TalkOption { Text = T(w.Disciple ? "talk.ask.watch" : "talk.ask.trial"), Pick = () => { w.StartWatch(); Open(GameScreen.Play); Say("ui.path.watch_start", 6); } });
                if (w.CanUseRoom) Do(Fill(T(w.Disciple ? "talk.ask.room_merit" : "talk.ask.room_coins"), w.Disciple ? p.RoomMerit : p.RoomCoins), () => { w.UseRoom(); return Fill(T("talk.abbot.room"), w.Progress / 1000); });
                if (w.Disciple && w.Pages < VanDao.Core.World.FullPages && w.Merit >= p.PageMerit)
                    Do(Fill(T("talk.ask.copy_page"), p.PageMerit), () => { if (w.PageIsKeptBack) return Fill(T("talk.abbot.kept_back"), p.InnerWatches - w.Watches); w.CopyPage(); w.Hear("crossed_line"); return T("talk.abbot.copied"); });
                if (w.CanRedeemLamp) Do(Fill(T(w.Disciple ? "talk.ask.lamp_merit" : "talk.ask.lamp_coins"), w.Disciple ? p.LampMerit : p.LampCoins), () => { w.RedeemLamp(); w.Hear("first_redeemer"); return T("talk.abbot.lamp"); });
                if (!w.Disciple && w.CanSellYear) Turn("talk.ask.years", "years", "talk.abbot.years");
                if (w.Disciple || Pending("line_writer", "told_abbot") || Pending("nameless_lamp", "lamp_paid") || Pending("shard_writer", "shard_abbot") || w.CanNameLamp || PastWithAbbot || w.LessonsFrom(id).Count > 0) Turn("talk.ask.matters", "talk", "talk.abbot.matters");
                if (w.Disciple) Turn("talk.ask.leave", "leave", "talk.abbot.leaving");
            }

            void StudentOptions()
            {
                if (w.Sect == null)
                {
                    if (w.CanFound) list.Add(new TalkOption { Text = Fill(T("talk.ask.found"), p.FoundCoins), Pick = BeginNaming });
                    Ask("talk.ask.release", w.ReleaseStudent, "talk.student.released");
                    return;
                }
                if (list.Count < MaxOptions) list.Add(new TalkOption { Text = T("talk.ask.ledger"), Pick = OpenLedger });
                if (!w.LeadsSect) return;
                if (w.CanHelpSect) Do(Fill(T("talk.ask.help_sect"), w.Seclusion.HelpCoins), () => { w.HelpSect(); return T("talk.student.helped"); });
                string Told(PeriodResult r, string paid) => Fill(T(r == PeriodResult.Paid ? paid : r == PeriodResult.Unpaid ? "talk.student.unpaid" : "talk.student.gone"), w.Sect.Treasury, w.Progress / 1000);
                if (w.CanTeach) Ask("talk.ask.teach", w.Teach, "talk.student.taught");
                Do(Fill(T("talk.ask.period"), p.PeriodDays), () => Told(w.RunPeriod(), "talk.student.paid"));
                if (w.CanRetreat) Do(T("talk.ask.retreat"), () => { PeriodResult r = w.Retreat(out int days); return Fill(T("talk.student.after"), days) + " " + Told(r, "talk.student.kept"); });
                if (w.Sect.Taught) Do(Speak(T("talk.ask.hand_over"), null), () => { w.HandOver(); return T("talk.student.leads"); });
            }
        }

        void SitAtVein()
        {
            if (!World.SitAtVein(out bool backlash)) return;
            Say(backlash ? "ui.path.backlash" : World.Watched ? "ui.path.sat_watched" : "ui.path.sat", 4, " " + Fill(T("ui.path.progress"), World.Progress / 1000));
        }

        // ---- naming a sect ----

        static readonly string[] NamingKinds = { "dao", "sword", "river" };
        string typedRaw = "";
        /// <summary>What has been written so far, on the naming board or in the first line of the maker.</summary>
        public string TypedName { get => typedRaw.Normalize(System.Text.NormalizationForm.FormC); private set => typedRaw = value; }
        public string NamingProblem { get; private set; }
        public IReadOnlyList<FactionName> Suggestions { get; private set; } = new FactionName[0];
        int round;

        IEnumerable<string> TakenNames { get { yield return World.Paths.TempleName; yield return World.Seclusion.NewTempleName; if (World.BladeName != null) yield return World.BladeName; if (World.CupName != null) yield return World.CupName; } }

        void BeginNaming()
        {
            if (!World.CanFound) return;
            namingSelf = false;
            namingBeast = null;
            round = 0;
            TypedName = "";
            NamingProblem = null;
            Suggest();
            Open(GameScreen.Naming);
        }

        void Suggest()
        {
            if (namingBeast != null) { Suggestions = BeastNames(); return; }
            if (namingSelf) { Suggestions = OwnNames(); return; }
            var list = new List<FactionName>();
            var taken = new List<string>(TakenNames);
            NameRegion here = words.Region("region.ben_tro");
            foreach (string kind in NamingKinds)
            {
                FactionName f = words.Factions.Generate(Session.Names.WorldSeed, Sect.Id, kind, here, taken, round);
                if (f == null) continue;
                list.Add(f);
                taken.Add(f.Name);
            }
            Suggestions = list;
        }

        /// <summary>Characters as the keyboard or an input method sends them. '\b' takes one back.</summary>
        public void Type(string typed)
        {
            if (Screen != GameScreen.Naming && Screen != GameScreen.Maker) return;
            foreach (char c in typed)
            {
                // Kept exactly as sent: Unikey counts its own characters when it takes some back to put a tone on them.
                bool mark = char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark;
                if (c == '\b') { if (typedRaw.Length > 0) typedRaw = typedRaw.Substring(0, typedRaw.Length - 1); }
                else if (char.IsLetter(c) || c == ' ' || mark && typedRaw.Length > 0 && typedRaw[typedRaw.Length - 1] != ' ')
                {
                    string next = typedRaw + c;
                    if (next.Normalize(System.Text.NormalizationForm.FormC).Length <= (Screen == GameScreen.Maker || namingSelf || namingBeast != null ? MaxNameLetters : FactionCatalog.MaxLetters)) typedRaw = next;
                }
                NamingProblem = null;
            }
        }

        void PressNaming(GameAction a)
        {
            if (a == GameAction.Back) Open(GameScreen.Play);
            else if (a == GameAction.SwapOutfit) { round++; Suggest(); }
            else if (a >= GameAction.Choice1 && a <= GameAction.Choice3)
            {
                int i = a - GameAction.Choice1;
                bool offered = TypedName == "";
                foreach (FactionName f in Suggestions) offered |= f.Name == TypedName;
                if (!offered) return; // in the middle of a word a digit may be a VNI tone
                if (i < Suggestions.Count) { TypedName = Suggestions[i].Name; NamingProblem = null; }
            }
            else if (a == GameAction.Interact)
            {
                NamingProblem = FactionCatalog.Problem(TypedName, namingSelf || namingBeast != null ? new string[0] : TakenNames);
                if (NamingProblem != null) return;
                if (namingBeast != null) { TakeBeastName(); return; }
                if (namingSelf) { TakeOwnName(); return; }
                string name = NameText.Clean(TypedName);
                FactionName chosen = null;
                foreach (FactionName f in Suggestions) if (f.Name == name) chosen = f;
                World.Found(name, chosen?.KindId ?? words.Factions.KindOf(name, "dao"), chosen?.Reason ?? T("ui.naming.own_reason"));
                TalkTo(World.StudentId);
                SetLine(T("talk.student.founded"));
            }
        }
    }
}
