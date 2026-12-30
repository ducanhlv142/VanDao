using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>How long somebody lasts, counted in years from the first day of this world, and whether anybody takes their place.</summary>
    public sealed class LifeDef
    {
        public string Id, RegionId;
        public Gender Gender;
        public int Least, Most;
        public bool Heirs;
    }

    public sealed class SeclusionDef
    {
        public int Density, FoodCoins, HeirLeast, HeirMost, ShortLeast, ShortMost, TreasuryKept, HelpCoins, SabreCoins, FareBrother, FareHired, FareTemple, QiTen, QiHundred;
        public string NewTempleName;
        public readonly List<LifeDef> Lives = new List<LifeDef>();
        public LifeDef Life(string id) => Lives.Find(l => l.Id == id);

        public static SeclusionDef Parse(JsonObject o, NameCatalog words, Func<string, bool> lives)
        {
            var d = new SeclusionDef
            {
                Density = o.Int("density", 1, 100), FoodCoins = o.Int("foodCoins", 0, 100000), TreasuryKept = o.Int("treasuryKept", 0, 100000), HelpCoins = o.Int("helpCoins", 0, 100000), SabreCoins = o.Int("sabreCoins", 0, 100000),
                QiTen = o.Int("qiTen", 0, 1000), QiHundred = o.Int("qiHundred", 0, 1000), NewTempleName = o.String("newTempleName")
            };
            (int, int) Span(JsonObject p, string from, string to) { int least = p.Int(from, 1, 200); return (least, p.Int(to, least, 200)); }
            (d.HeirLeast, d.HeirMost) = Span(o, "heirLeast", "heirMost");
            (d.ShortLeast, d.ShortMost) = Span(o, "shortLeast", "shortMost");
            JsonObject f = o.Object("fares");
            d.FareBrother = f.Int("brother", 0, 1000); d.FareHired = f.Int("hired", 0, 1000); d.FareTemple = f.Int("temple", 0, 1000);
            f.Done();
            int n = 0;
            foreach (object raw in o.List("lives"))
            {
                var p = new JsonObject(raw, o.Where + ".lives[" + n++ + "]");
                string sex = p.String("gender");
                var l = new LifeDef { Id = p.String("id"), RegionId = words.Region(p.String("regionId")).Id, Heirs = p.Bool("heirs"), Gender = sex == "m" ? Gender.Male : sex == "f" ? Gender.Female : throw new DataException(p.Where + ".gender: expected m or f") };
                (l.Least, l.Most) = Span(p, "least", "most");
                if (!lives(l.Id) || d.Life(l.Id) != null) throw new DataException(p.Where + ".id: nobody new is called " + l.Id);
                p.Done();
                d.Lives.Add(l);
            }
            o.Done();
            return d;
        }
    }

    /// <summary>One line of the history of this world: what came of what, to whom, and on which day.</summary>
    public sealed class Happening { public int Day; public string Kind, PersonId, OtherId; }

    /// <summary>Who holds a trade now. The trade keeps its id; the person in it is somebody of their own, with their own name and memories.</summary>
    public sealed class Holding { public string PersonId; public int Nth, Since; }

    /// <summary>
    /// A year, ten or a hundred behind a stone door. Time runs from one event to the next and everything quiet in between is added up.
    /// What falls due is worked out from the state of the world each time, so a thing that can no longer happen never does.
    /// </summary>
    public sealed partial class World
    {
        public const int YearDays = 360;
        public const string Sabre = "weapon.keeper";
        public static readonly int[] Spans = { 1, 10, 100 };
        /// <summary>Everything history can say. The heaviest come first: they are what somebody hears about on the way out.</summary>
        public static readonly string[] HappeningKinds =
        {
            "raid.woke", "raid.slept", "sect.left", "sect.called", "sect.short", "sect.paid_alone", "died.sister_short", "died.sister", "died.duelist", "died.seeker",
            "heir.brother", "heir.temple", "heir.hired", "temple.renamed", "heir.gate", "heir.inside", "sect.leads", "sect.passes", "sect.heir", "sabre.taken", "sabre.sister", "sabre.porter", "sabre.from_sister", "sister.fetched", "sister.lost", "sister.left",
            "lamp.dark", "her_lamp.out", "patient.dead", "pier.taken", "raid.kept", "sabre.passed", "buried", "seeker.left", "heir.kin", "heir.apprentice", "root.herbalist", "root.seeker", "in.1", "in.10", "in.100", "out.done", "out.woken"
        };

        /// <summary>Null in a bare fight.</summary>
        public SeclusionDef Seclusion { get; private set; }
        public readonly List<Happening> Chronicle = new List<Happening>();
        public readonly SortedDictionary<string, Holding> Holdings = new SortedDictionary<string, Holding>(StringComparer.Ordinal);
        /// <summary>Whole years of the longest time spent inside. Only the longest counts for the body.</summary>
        public int LongestRetreat { get; internal set; }
        public int Retreats { get; internal set; }
        /// <summary>What the boat costs away from the landing. The way back is always free.</summary>
        public int Fare { get; internal set; }
        /// <summary>Who keeps the dead man's sabre, or null while it is somewhere a hand can take it.</summary>
        public string SabreWith { get; internal set; }
        public bool DuelistBuried { get; internal set; }

        public bool DuelistKilled => Duelist == DuelistState.Dead;
        public bool DuelistInSight => DuelistAlive || DuelistKilled && !DuelistBuried;
        public bool TempleRenamed => Heard.Contains("temple_renamed");
        public string TempleName => TempleRenamed ? Seclusion.NewTempleName : Paths.TempleName;
        int RetreatQi => Seclusion == null ? 0 : LongestRetreat >= 100 ? Seclusion.QiHundred : LongestRetreat >= 10 ? Seclusion.QiTen : 0;

        /// <summary>The person behind a trade today. For everybody who never changed it is the id itself.</summary>
        public string HolderOf(string post) => post != null && Holdings.TryGetValue(post, out Holding h) ? h.PersonId : post;
        public bool IsHeir(string post) => HolderOf(post) != post;
        public static string PostOf(string person) { int i = person == null ? -1 : person.IndexOf(".heir", StringComparison.Ordinal); return i < 0 ? person : person.Substring(0, i); }
        string PorterId => Villagers.Find(v => v.Def.Trade == "porter")?.Def.Id;

        // ---- going in ----

        public string DoorKeeper => Heard.Contains("seeker_in") ? Wilds.SeekerId : null;
        public int FoodFor(int years) => Realm == Realm.Qi ? Seclusion.FoodCoins : 0;
        /// <summary>Why not, or null: place, realm, years, food.</summary>
        public string SeclusionProblem(int years) =>
            Seclusion == null || !AtSeat ? "place" : years > 1 && Realm == Realm.Qi ? "realm" : Years - years < Paths.LeastYears ? "years" : Coins < FoodFor(years) ? "food" : null;
        public bool CanSeclude(int years) => Array.IndexOf(Spans, years) >= 0 && SeclusionProblem(years) == null;

        /// <summary>What the last time inside came to. Not saved: the chronicle is.</summary>
        public sealed class RetreatResult { public int From, Until, Planned, First; public string Woken, KeptBy; public bool Disturbed, Refined; }
        public RetreatResult LastRetreat { get; private set; }

        sealed class Due { public int Day, Rank; public string Id; public Action Act; public string Trouble; }

        /// <param name="wake">Whether trouble may open the door. Without it nothing does.</param>
        public void Seclude(int years, bool wake)
        {
            if (!CanSeclude(years)) return;
            Coins -= FoodFor(years);
            var r = LastRetreat = new RetreatResult { From = Day, Planned = years, First = Chronicle.Count, KeptBy = HolderOf(DoorKeeper) };
            int end = Day + years * YearDays;
            var said = new HashSet<string>();
            Record("in." + years, PlayerId);
            sitting = true;
            while (r.Woken == null)
            {
                Due next = null;
                foreach (Due d in DuesUntil(end, r, wake, said))
                    if (next == null || d.Day < next.Day || d.Day == next.Day && (d.Rank < next.Rank || d.Rank == next.Rank && string.CompareOrdinal(d.Id, next.Id) < 0)) next = d;
                SitQuietly((next?.Day ?? end) - Day, r.Disturbed);
                if (next == null) break;
                next.Act?.Invoke();
                if (wake) r.Woken = next.Trouble;
            }
            sitting = false;
            MountAlone(r.From, Day);
            r.Until = Day;
            Retreats++;
            LongestRetreat = Math.Max(LongestRetreat, (r.Until - r.From) / YearDays);
            if (r.Woken == null && !r.Disturbed && years >= 10 && Way != null)
                for (int i = 0; i < (int)Realm; i++)
                {
                    if (Grades[i] == Grade.Perfect || years < 100 && i < (int)Realm - 1) continue;
                    Grades[i] = years >= 100 ? Grade.Perfect : Grades[i] + 1;
                    r.Refined = true;
                }
            QiMilli = MaxQi * 1000;
            Record(r.Woken == null ? "out.done" : "out.woken", PlayerId);
            if (r.Woken == "raid") Raided();
        }

        /// <summary>Whoever broke in is still there when the door opens.</summary>
        void Raided()
        {
            if (Way == null) return;
            beast = Wilds.Foe("boar");
            ShadeHp = beast.Hp;
            Vec2 gate = GatesHere[Place.Slope];
            ShadePos = Resolve(gate + (PlayerPos - gate).NormalizedOr(new Vec2(1, 0)) * 0.6f, Tuning.DuelistRadius);
            WakeBeast();
        }

        /// <summary>Behind the door. Whoever keeps house outside is on their own.</summary>
        bool sitting;
        void Record(string kind, string person = null, string other = null) => Chronicle.Add(new Happening { Day = Day, Kind = kind, PersonId = person, OtherId = other });

        /// <summary>Days in which nothing is decided. What the season decides by itself is written down with its own day.</summary>
        void SitQuietly(int days, bool disturbed)
        {
            RootState root = Root;
            PatientState patient = Patient;
            WardenState warden = Warden;
            if (CanGrow) Practise(Seclusion.Density, days, disturbed ? 50 : 100);
            PassDays(days);
            BookQuietPeriods(days / Paths.PeriodDays);
            if (Root != root) Record(Root == RootState.Seeker ? "root.seeker" : "root.herbalist", HolderOf(Root == RootState.Seeker ? Wilds.SeekerId : Herbalist));
            if (Patient != patient) Record("patient.dead");
            if (Warden != warden) Record("pier.taken");
        }

        // ---- what falls due ----

        List<Due> DuesUntil(int end, RetreatResult r, bool wake, HashSet<string> said)
        {
            var list = new List<Due>();
            int from = r.From;
            void Add(int day, int rank, string id, Action act, string trouble = null)
            {
                day = Math.Max(day, Day + 1); // whoever should have gone while the player was looking goes now
                if (day <= end) list.Add(new Due { Day = day, Rank = rank, Id = id, Act = act, Trouble = trouble });
            }

            // The season decides these on its own day; the clock only has to stop there.
            if (Root == RootState.Growing && RootDay > Day) Add(RootDay, 0, "root", null);
            if (Patient == PatientState.Waiting && PatientDay > Day) Add(PatientDay, 0, "patient", null);
            if (Pier != null && PierDay >= 0 && (Warden == WardenState.Standing || Warden == WardenState.Kneeling)) Add(PierDay + Pier.OthersDays, 0, "pier", null);

            if (DuelistKilled && !DuelistBuried) Add(from + 20, 1, "burial", Bury);
            if (Search != null && Sister != SisterState.Home && Sister != SisterState.Gone) Add(from + 60 + Fate("sister.waits", 200), 1, "sister", SisterDecides);
            if (Heard.Contains("told_abbot") && !TempleRenamed && !IsHeir(Paths.WandererId)) Add(from + 100 + Fate("temple.tea", 200), 1, "temple", RenameTemple);
            if (Wilds != null && !Heard.Contains("seeker_in") && !Heard.Contains("seeker_gone")) Add(from + 300, 1, "seeker", () => { Heard.Add("seeker_gone"); Record("seeker.left", Wilds.SeekerId); });

            foreach (LifeDef l in Seclusion.Lives)
                if (Lives(l)) Add(EndOf(l), 2, l.Id, () => PassAway(l));

            if (LeadsSect && StudentId != null)
            {
                int gap = Paths.Upkeep - (Sect.Taught ? Paths.TaughtIncome : Paths.RawIncome);
                if (gap > 0) Add(Day + (Sect.Treasury / gap + 1) * Paths.PeriodDays, 3, "sect.short", () => RunShort(said), "short");
                if (Sect.Taught && r.Planned >= 10)
                {
                    bool ignored = Heard.Contains("sect_called") && !Heard.Contains("sect_helped");
                    if (ignored) Add(from + 30, 3, "sect.calls", PayAlone);
                    else if (!Heard.Contains("sect_called")) Add(from + YearDays * (3 + Fate("calls." + from, 4)), 3, "sect.calls", wake ? CallOut : (Action)PayAlone, "calls");
                    Add(from + YearDays * 8, 3, "sect.leads", () => { Sect.LeaderId = StudentId; Record("sect.leads", HolderOf(StudentId)); });
                }
            }

            if (r.Planned >= 10 && !said.Contains("raid"))
                Add(from + YearDays * (2 + Fate("raid." + from, 5)), 4, "raid", () =>
                {
                    said.Add("raid");
                    if (DoorKeeper != null) { Record("raid.kept", HolderOf(DoorKeeper)); return; }
                    r.Disturbed = !wake;
                    Record(wake ? "raid.woke" : "raid.slept");
                }, DoorKeeper == null ? "raid" : null);
            return list;
        }

        /// <summary>Whether time counts for this person at all right now.</summary>
        bool Lives(LifeDef l) =>
            l.Id == DuelistId ? Duelist == DuelistState.Peace : HasGone(l.Id) ? false : l.Id == SisterId ? Sister == SisterState.Home : l.Id == Wilds?.SeekerId ? Heard.Contains("seeker_in")
            : l.Id != Paths.NoviceId || TempleRenamed; // she was paid in years, until the house stopped buying them

        int EndOf(LifeDef l)
        {
            Holdings.TryGetValue(l.Id, out Holding h);
            int least = IsHeir(l.Id) ? Seclusion.HeirLeast : l.Least, most = IsHeir(l.Id) ? Seclusion.HeirMost : l.Most;
            if (l.Id == SisterId && !HerLampGiven) { least = Seclusion.ShortLeast; most = Seclusion.ShortMost; }
            return (h?.Since ?? 0) + least * YearDays + Fate("life." + HolderOf(l.Id), (most - least) * YearDays + 1);
        }

        void PassAway(LifeDef l)
        {
            if (l.Id == DuelistId)
            {
                Duelist = DuelistState.Gone;
                Record("died.duelist", DuelistId);
                PassSabre(Sister == SisterState.Home ? SisterId : PorterId, Sister == SisterState.Home ? "sabre.sister" : "sabre.porter", DuelistId);
                TendShoreLamp();
            }
            else if (l.Id == SisterId)
            {
                Sister = SisterState.Gone;
                Record(HerLampGiven ? "died.sister" : "died.sister_short", SisterId);
                if (HasHerLamp) { HasHerLamp = false; Record("her_lamp.out", SisterId); }
                if (SabreWith == SisterId) { SabreWith = PorterId; Record("sabre.from_sister", HolderOf(PorterId), SisterId); }
                TendShoreLamp();
            }
            else if (l.Id == Wilds?.SeekerId)
            {
                Heard.Remove("seeker_in");
                Heard.Add("seeker_gone");
                Record("died.seeker", l.Id);
            }
            else Succeed(l);
        }

        /// <summary>The next one takes over the trade, the debts, and one story about the player: the heaviest.</summary>
        void Succeed(LifeDef l)
        {
            string post = l.Id, old = HolderOf(post);
            Holdings.TryGetValue(post, out Holding before);
            int nth = (before?.Nth ?? 0) + 1;
            string next = post + ".heir" + nth;
            string how = post == FerrymanId && nth == 1 ? Patient == PatientState.Well ? "brother" : TempleRenamed ? "hired" : "temple"
                : post == Paths.WandererId && nth == 1 ? TempleRenamed ? "inside" : "gate" : Fate("heir." + next, 3) == 0 ? "apprentice" : "kin";
            if (post == FerrymanId)
            {
                Fare = nth > 1 ? Fare + 1 : how == "brother" ? Seclusion.FareBrother : how == "hired" ? Seclusion.FareHired : Seclusion.FareTemple;
                Heard.Remove("ferry_comes");
            }
            if (PersonOf(post)?.Def.Trade == "healer" && Patient != PatientState.Waiting) Heard.Add("patient_told"); // the one who had news to tell has gone

            List<NpcMemory> memories = MemoriesOf(post);
            string tale = null;
            foreach (string kind in TalkLines.Kinds)
                if (tale == null && kind != "heard_fight" && memories.Exists(m => m.SubjectId == PlayerId && (m.Kind == kind || m.Kind == "tale_" + kind))) tale = "tale_" + kind;
            bool robbed = Accuses(post, post);
            memories.Clear();
            void Told(string kind, string about) => memories.Add(new NpcMemory { Id = "memory." + next + "." + (memories.Count + 1), Kind = kind, Source = "told." + old, SubjectId = PlayerId, ObjectId = about, TimeMs = TimeMs, Position = PlayerPos });
            if (tale != null) Told(tale, DuelistId);
            if (robbed) Told("told_theft", post); else Owed.Remove(post); // what nobody spoke of is forgotten with them

            Holdings[post] = new Holding { PersonId = next, Nth = nth, Since = Day };
            Record("heir." + how, next, old);
            if (SabreWith == post) Record("sabre.passed", next, old);
            if (StudentId != post) return;
            if (Sect == null) { StudentId = null; PlaceStudent(); return; }
            Record(LeadsSect ? "sect.passes" : "sect.heir", next, old);
            Sect.LeaderId = post;
        }

        // ---- the landing ----

        /// <summary>The man on the ground is buried by whoever carries things here, and what he held goes with them.</summary>
        void Bury()
        {
            DuelistBuried = true;
            if (!PassSabre(PorterId, "sabre.taken", DuelistId)) Record("buried", HolderOf(PorterId), DuelistId);
            TendShoreLamp();
        }

        bool PassSabre(string to, string kind, string from)
        {
            SpotState body = Spots.Find(s => s.Def.Id == ItemCatalog.Body);
            if (body == null) return false;
            bool there = body.Items.Contains(Sabre) && to != null;
            body.Items.Clear();
            body.Coins = 0;
            if (!there) return false;
            SabreWith = to;
            Record(kind, HolderOf(to), from);
            return true;
        }

        /// <summary>A lamp burns as long as somebody has a reason to fill it.</summary>
        void TendShoreLamp()
        {
            if (DuelistAlive || Sister == SisterState.Home || Duelist == DuelistState.Gone && SabreWith != null || !LampLit) return;
            LampLit = false;
            Record("lamp.dark");
        }

        void SisterDecides()
        {
            if (Sister == SisterState.Met && DuelistAlive && Remembers(DuelistMemories, "told_truth"))
            {
                Sister = SisterState.Home;
                SisterBody.Position = SisterBody.Def.Work;
                Remember(FerrymanMemories, FerrymanId, "saw_return", "saw", SisterId);
                Remember(DuelistMemories, DuelistId, "saw_return", "saw", SisterId);
                Record("sister.fetched", SisterId, DuelistId);
                return;
            }
            Record(Sister < SisterState.Met ? "sister.lost" : "sister.left", SisterId);
            Sister = SisterState.Gone;
        }

        void RenameTemple()
        {
            Heard.Add("temple_renamed");
            Holdings[Paths.NoviceId] = new Holding { PersonId = Paths.NoviceId, Since = Day };
            Record("temple.renamed", Paths.WandererId, Paths.AbbotId);
        }

        /// <summary>The man's sabre is given to somebody he would have given it to, sold to a stranger, and kept from whoever killed him.</summary>
        public bool CanAskSabre(string post) => Free && Goods != null && SabreWith != null && SabreWith == post;
        public bool KnowsKiller(string post) => MemoriesOf(post).Exists(m => m.SubjectId == PlayerId && (m.Kind.EndsWith("saw_kill", StringComparison.Ordinal) || m.Kind.EndsWith("saw_struck_unready", StringComparison.Ordinal)));
        public bool AskForSabre(string post, bool pays)
        {
            if (!CanAskSabre(post) || post == SisterId || KnowsKiller(post) || pays != DuelistKilled || pays && Coins < Seclusion.SabreCoins) return false;
            if (pays) Coins -= Seclusion.SabreCoins;
            SabreWith = null;
            Gain(Sabre, pays ? "bought" : "given", post);
            return true;
        }

        // ---- the player's own house while nobody is watching ----

        /// <summary>Every period that pays for itself, in two lines, and a third for what a house does not hoard.</summary>
        void BookQuietPeriods(int periods)
        {
            if (periods <= 0 || !LeadsSect || StudentId == null) return;
            int income = Sect.Taught ? Paths.TaughtIncome : Paths.RawIncome, gap = Paths.Upkeep - income, keep = Math.Max(Seclusion.TreasuryKept, Sect.Treasury);
            if (gap > 0) periods = Math.Min(periods, Sect.Treasury / gap);
            if (periods <= 0) return;
            Sect.Periods += periods;
            Book("years_income", periods * income);
            Book("years_upkeep", -periods * Paths.Upkeep);
            if (Sect.Treasury > keep) Book("years_shared", keep - Sect.Treasury);
            Sect.Trust = Math.Min(100, Sect.Trust + periods * Paths.PaidTrust);
        }

        void RunShort(HashSet<string> said)
        {
            string student = StudentId;
            Sect.Periods++;
            Book("income", Sect.Taught ? Paths.TaughtIncome : Paths.RawIncome);
            if (Sect.Treasury > 0) Book("upkeep_part", -Sect.Treasury);
            Sect.Trust = Math.Max(0, Sect.Trust - Paths.UnpaidTrust);
            if (said.Add("short")) Record("sect.short", HolderOf(student));
            if (Sect.Trust > 0) return;
            Remember(PersonOf(student).Memories, student, "went_unpaid", "saw", PlayerId, PlayerId);
            StudentId = null;
            Sect.Taught = false;
            PlaceStudent();
            Record("sect.left", HolderOf(student));
        }

        void CallOut() { Heard.Add("sect_called"); Record("sect.called", HolderOf(StudentId)); }

        void PayAlone()
        {
            Heard.Add("sect_called");
            Heard.Add("sect_helped");
            if (Sect.Treasury > 1) Book("years_ransom", -(Sect.Treasury / 2));
            Sect.Trust = Math.Max(1, Sect.Trust - 30);
            Record("sect.paid_alone", HolderOf(StudentId));
        }

        public bool CanHelpSect => Runs && Heard.Contains("sect_called") && !Heard.Contains("sect_helped") && Coins >= Seclusion.HelpCoins;
        public void HelpSect()
        {
            if (!CanHelpSect) return;
            Coins -= Seclusion.HelpCoins;
            Heard.Add("sect_helped");
            Book("help", Seclusion.HelpCoins);
            Book("help_paid", -Seclusion.HelpCoins);
            Sect.Trust = Math.Min(100, Sect.Trust + 30);
        }
    }

    /// <summary>The board before the door closes, what is heard when it opens, the history of the world, and the people who came after.</summary>
    public sealed partial class GameFlow
    {
        const int LinesPerPage = 7, LinesOnWaking = 5;

        /// <summary>The name of one particular person, living or dead, as it stands in the book of the landing.</summary>
        string PersonName(string person, int day) => person == null ? "" : person == VanDao.Core.World.PlayerId ? PlayerName ?? T("ui.chron.you") : Session.Names != null && Session.Names.Has(person) ? Session.Names.InJournal(person, day) : RoleOf(VanDao.Core.World.PostOf(person));

        /// <summary>Whoever took over a trade gets a name of their own: a child or brother shares the family, anybody else does not.</summary>
        void NameHeirs()
        {
            if (Session.Names == null) return;
            foreach (Happening h in World.Chronicle)
            {
                if (!h.Kind.StartsWith("heir.", StringComparison.Ordinal) || Session.Names.Has(h.PersonId)) continue;
                LifeDef l = World.Seclusion.Life(VanDao.Core.World.PostOf(h.PersonId));
                // A temple's hired man is no kin of the one before. Neither is an apprentice.
                var q = new NameRequest { PersonId = h.PersonId, RegionId = l.RegionId, GroupId = people.GroupId, Gender = h.Kind == "heir.brother" ? Gender.Male : l.Gender, BornOnDay = 0 };
                if (h.Kind == "heir.kin") Session.Names.GenerateKin(q, h.OtherId, 1);
                else if (h.Kind == "heir.brother") Session.Names.GenerateKin(q, h.OtherId, 0);
                else Session.Names.Generate(q);
            }
        }

        // ---- before ----

        void OpenSeclusion()
        {
            World w = World;
            var list = new List<TalkOption>();
            string text = Fill(T("ui.seclude.text"), w.Years) + "\n" + (w.DoorKeeper == null ? T("ui.seclude.alone") : Fill(T("ui.seclude.kept"), LabelOf(w.DoorKeeper)));
            if (w.CanGrow) text += "\n" + (w.IsWornOut("sit") ? T("ui.seclude.worn") : Fill(T("ui.seclude.most"), w.EndOf("sit") / 1000));
            foreach (string s in Unfinished) text += "\n" + s;
            foreach (int years in VanDao.Core.World.Spans)
            {
                string no = w.SeclusionProblem(years);
                if (no == null) list.Add(new TalkOption { Text = Fill(T("ui.seclude.years"), years) + (w.FoodFor(years) > 0 ? " " + Fill(T("ui.seclude.food"), w.FoodFor(years)) : ""), Pick = () => AskRule(years) });
                else text += "\n" + Fill(T("ui.seclude.no"), years) + " " + Fill(T("ui.seclude.no." + no), w.FoodFor(years), years + w.Paths.LeastYears);
            }
            list.Add(new TalkOption { Text = T("ui.seclude.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.seclude", text, list);
        }

        /// <summary>What is still open outside and will not wait. Said before the choice, never after.</summary>
        List<string> Unfinished
        {
            get
            {
                World w = World;
                var list = new List<string>();
                void Say(bool when, string key) { if (when && list.Count < 4) list.Add(T("ui.seclude.open." + key)); }
                Say(w.LeadsSect && w.StudentId != null && !w.Sect.Taught, "untaught");
                Say(w.LeadsSect && w.StudentId != null && w.Sect.Taught, "sect");
                Say(w.HasStrip && w.Sister < SisterState.Home, "sister");
                Say(w.HasHerLamp && w.Sister == SisterState.Home, "her_lamp");
                Say(w.Heard.Contains("root_asked") && w.Patient == PatientState.Waiting, "patient");
                Say(w.KinPending, "kin");
                Say(w.Arts != null && w.Arts.Lessons.Exists(l => !w.KnowsArt(l.Art.Command)), "lessons");
                return list;
            }
        }

        void AskRule(int years)
        {
            var list = new List<TalkOption>();
            foreach (bool wake in new[] { true, false })
                list.Add(new TalkOption { Text = T(wake ? "ui.seclude.wake" : "ui.seclude.shut"), Pick = () => { World.Seclude(years, wake); NameHeirs(); ComeOut(); } });
            list.Add(new TalkOption { Text = T("ui.seclude.back"), Pick = OpenSeclusion });
            Board("ui.seclude", Fill(T("ui.seclude.rule"), years), list);
        }

        // ---- after ----

        void ComeOut()
        {
            World w = World;
            World.RetreatResult r = w.LastRetreat;
            int days = r.Until - r.From, years = days / VanDao.Core.World.YearDays;
            string text = r.Woken == null ? Fill(T("ui.out.done"), years) : Fill(T("ui.out.woken." + r.Woken), years, days % VanDao.Core.World.YearDays);
            text += " " + (r.Refined ? T("ui.out.refined") : r.Disturbed ? T("ui.out.disturbed") : T("ui.out.quiet"));
            var lines = new List<Happening>();
            for (int i = r.First; i < w.Chronicle.Count; i++) if (w.Chronicle[i].PersonId != VanDao.Core.World.PlayerId) lines.Add(w.Chronicle[i]);
            int all = lines.Count;
            if (all > LinesOnWaking)
            {
                var heavy = new List<Happening>(lines);
                int Weight(Happening h) => Array.IndexOf(VanDao.Core.World.HappeningKinds, h.Kind);
                heavy.Sort((a, b) => Weight(a) != Weight(b) ? Weight(a).CompareTo(Weight(b)) : lines.IndexOf(a).CompareTo(lines.IndexOf(b)));
                heavy.RemoveRange(LinesOnWaking, all - LinesOnWaking);
                lines.RemoveAll(h => !heavy.Contains(h));
            }
            text += "\n\n" + T(all == 0 ? "ui.out.nothing" : r.KeptBy != null && w.HolderOf(w.DoorKeeper) == r.KeptBy ? "ui.out.by_keeper" : r.KeptBy != null ? "ui.out.by_lost_keeper" : "ui.out.by_wall");
            foreach (Happening h in lines) text += "\n" + HistoryLine(h);
            var list = new List<TalkOption>();
            if (all > lines.Count)
            {
                text += "\n" + Fill(T("ui.out.more"), all - lines.Count);
                list.Add(new TalkOption { Text = T("ui.out.read_all"), Pick = () => OpenHistory(r.First / LinesPerPage) });
            }
            list.Add(new TalkOption { Text = T("ui.out.stand"), Pick = () => Open(GameScreen.Play) });
            Board("ui.out", text, list);
        }

        string HistoryLine(Happening h) => Fill(T("ui.chron.year"), h.Day / VanDao.Core.World.YearDays + 1) + " " + Fill(T("chron." + h.Kind), PersonName(h.PersonId, h.Day), PersonName(h.OtherId, h.Day), h.PersonId == null || h.PersonId == VanDao.Core.World.PlayerId ? "" : RoleOf(VanDao.Core.World.PostOf(h.PersonId)), World.TempleName);

        /// <summary>Everything that was ever written down, a page at a time.</summary>
        void OpenHistory(int page)
        {
            List<Happening> all = World.Chronicle;
            int pages = Math.Max(1, (all.Count + LinesPerPage - 1) / LinesPerPage);
            page = Math.Max(0, Math.Min(pages - 1, page));
            string text = Fill(T("ui.chron.page"), page + 1, pages);
            for (int i = page * LinesPerPage; i < Math.Min(all.Count, (page + 1) * LinesPerPage); i++) text += "\n" + HistoryLine(all[i]);
            var list = new List<TalkOption>();
            if (page + 1 < pages) list.Add(new TalkOption { Text = T("ui.chron.next"), Pick = () => OpenHistory(page + 1) });
            if (page > 0) list.Add(new TalkOption { Text = T("ui.chron.prev"), Pick = () => OpenHistory(page - 1) });
            list.Add(new TalkOption { Text = T("ui.chron.close"), Pick = () => Open(GameScreen.Play) });
            Board("ui.chron", text, list);
        }

        /// <summary>The last things that came into the treasury or left it, and what they add up to.</summary>
        void OpenLedger()
        {
            List<LedgerEntry> all = World.Sect.Ledger;
            string text = Fill(T("ui.ledger.sum"), World.Sect.Treasury);
            for (int i = Math.Max(0, all.Count - LinesPerPage); i < all.Count; i++) text += "\n" + Fill(T("ui.chron.year"), all[i].Day / VanDao.Core.World.YearDays + 1) + " " + T("ledger." + all[i].Kind) + ": " + (all[i].Amount > 0 ? "+" : "") + all[i].Amount;
            var list = new List<TalkOption>();
            if (World.CanDeposit) list.Add(new TalkOption { Text = Fill(T("talk.ask.deposit"), World.Paths.DepositCoins), Pick = () => { World.Deposit(); OpenLedger(); } });
            list.Add(new TalkOption { Text = T("ui.chron.close"), Pick = () => Open(GameScreen.Play) });
            Board("ui.ledger", text, list);
        }

        // ---- the people who were there, and those who came after ----

        /// <summary>Someone who knew the player before says once what the years did, or null.</summary>
        string AfterLine(string id)
        {
            World w = World;
            if (w.Retreats == 0 || w.IsHeir(id) || !w.Heard.Add("after." + id + "." + w.Retreats)) return null;
            if (id == Him && w.Sister == SisterState.Gone && !HeHeard("saw_return")) return T("talk.duelist.gave_up");
            Happening last = w.Chronicle.FindLast(h => h.Kind.StartsWith("in.", StringComparison.Ordinal)), back = w.Chronicle.FindLast(h => h.Kind.StartsWith("out.", StringComparison.Ordinal));
            int years = back.Day / VanDao.Core.World.YearDays - last.Day / VanDao.Core.World.YearDays;
            return years == 0 ? null : Fill(T("talk.after." + TradeOf(id)), years);
        }

        /// <summary>An heir has never met the player. What they know is what they were told, and they say so.</summary>
        string HeirLine(string id)
        {
            World w = World;
            if (w.Shuns(id)) return T("talk.heir.theft");
            if (w.Sect != null && w.Sect.LeaderId == id) return T("talk.heir.leader");
            if (id == w.StudentId) return PathLine(id);
            string trade = TradeOf(id), kind = null;
            foreach (NpcMemory m in w.MemoriesOf(id)) if (m.Kind.StartsWith("tale_", StringComparison.Ordinal)) kind = m.Kind.Substring(5);
            string tale = kind == null ? "talk.tale.none" : (w.Holdings[id].Nth > 1 ? "talk.legend." : "talk.tale.") + kind;
            string name = Session.Names.Knows(VanDao.Core.World.PlayerId, w.HolderOf(id)) ? "" : T("talk.heir.name") + " ";
            return name + T("talk.heir." + trade) + " " + T(tale);
        }

        /// <summary>What can be asked because time has passed. Heirs answer for the one before them.</summary>
        void SeclusionOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Seclusion == null || w.OnRiver || topic != null) return;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            if (w.IsHeir(id) && w.Chronicle.FindLast(h => h.PersonId == w.HolderOf(id) && h.Kind.StartsWith("heir.", StringComparison.Ordinal)) is Happening came)
                Do(Fill(T("talk.ask.before"), PersonName(came.OtherId, came.Day)), () => HistoryLine(came));
            if (id == VanDao.Core.World.FerrymanId && w.AtLanding && w.Chronicle.Count > 0 && list.Count < MaxOptions) list.Add(new TalkOption { Text = T("talk.ask.chronicle"), Pick = () => OpenHistory(int.MaxValue / LinesPerPage) });
            if (!w.CanAskSabre(id)) return;
            if (id == Her) Do(T("talk.ask.sabre"), () => T("talk.sabre.sister"));
            else if (w.KnowsKiller(id)) Do(T("talk.ask.sabre"), () => T("talk.sabre.refused"));
            else if (w.DuelistKilled) Do(Fill(T("talk.ask.sabre_buy"), w.Seclusion.SabreCoins), () => T(w.AskForSabre(id, true) ? "talk.sabre.sold" : "talk.sabre.poor"));
            else Do(T("talk.ask.sabre"), () => { w.AskForSabre(id, false); return T("talk.sabre.given"); });
        }
    }
}
