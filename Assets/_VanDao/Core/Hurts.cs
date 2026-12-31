using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    /// <summary>Cut: it bleeds until it is dressed. Bone: a leg that will not spring. Channel: qi comes back slowly. Burn: there is less of the body to stand on.</summary>
    public enum HurtKind { Cut, Bone, Channel, Burn }

    /// <summary>One thing that is wrong with the player's body, never two of a kind.</summary>
    public sealed class Hurt
    {
        public HurtKind Kind;
        public bool Severe, Dressed, Festered, Tended;
        public int Day, Left, Part;
        /// <summary>Whose blow it was, as the word after "ui.foe.", or what the blow was called.</summary>
        public string By = "";
        /// <summary>Something will stay of it.</summary>
        public bool Scars => Severe || Festered;
        public Hurt Copy() => (Hurt)MemberwiseClone();
    }

    /// <summary>What stays when it has healed.</summary>
    public sealed class Scar { public HurtKind Kind; public int Part, Day; public string By = ""; }

    /// <summary>Somebody on a mat: what is wrong with them, and which of the four things to do about it helps.</summary>
    public sealed class PatientCase { public string Id, Look, Cure; }

    /// <summary>How bodies break and mend, and the tent by the road where both are looked after.</summary>
    public sealed class HurtDef
    {
        public const string Dresser = "dresser";
        public static readonly string[] Cures = { "press", "splint", "rub", "water" };
        public static readonly string[] Ends = { "spent", "carry", "learn" };
        public VillagerDef Person;
        public int StrainPercent, BlowPercent, ReopenPercent, CalmMs, BleedFloor, DressMs, SevereDressMs, OpeningMs, ScarPercent, ScarsCount, LegPercent, ArmPercent, FesterDays;
        /// <summary>Mild and severe: tenths of a percent of health a second for a cut, percent of dash, of returning qi and of health for the others.</summary>
        public readonly int[][] Loss = new int[4][], Days = new int[4][];
        public int Notches, Crossed, GivenDays, QuietDays, CaseDays, CaseLearn, CaseCoins, HandsAt, MendAt, LearnAt, GuestDays, GuestCoins, HealerCoins, CarryYears, LiveYears;
        public readonly List<PatientCase> Cases = new List<PatientCase>();
        public readonly SortedDictionary<string, string> EndItems = new SortedDictionary<string, string>(StringComparer.Ordinal);
        public IEnumerable<string> Items => EndItems.Values;

        public static HurtDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person)
        {
            var d = new HurtDef { Person = person(o.Object("dresser")) };
            if (d.Person.Trade != Dresser) throw new DataException(o.Where + ".dresser: is not the " + Dresser);
            JsonObject t = o.Object("body");
            int Ticks(string key) { int ms = t.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(t.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.StrainPercent = t.Int("strainPercent", 1, 100); d.BlowPercent = t.Int("blowPercent", 1, 100); d.ReopenPercent = t.Int("reopenPercent", 1, 100); d.BleedFloor = t.Int("bleedFloor", 1, 99);
            d.CalmMs = Ticks("calmMs"); d.DressMs = Ticks("dressMs"); d.SevereDressMs = Ticks("severeDressMs"); d.OpeningMs = Ticks("openingMs");
            d.ScarPercent = t.Int("scarPercent", 0, 20); d.ScarsCount = t.Int("scarsCount", 1, 5); d.LegPercent = t.Int("legPercent", 1, 90); d.ArmPercent = t.Int("armPercent", 1, 90); d.FesterDays = t.Int("festerDays", 0, 30);
            t.Done();
            foreach (HurtKind k in Kinds)
            {
                t = o.Object(k.ToString().ToLowerInvariant());
                d.Loss[(int)k] = new[] { t.Int("mild", 1, 90), t.Int("severe", 1, 90) };
                d.Days[(int)k] = new[] { t.Int("mildDays", 1, 100), t.Int("severeDays", 1, 100) };
                t.Done();
            }
            t = o.Object("tent");
            d.Notches = t.Int("notches", 1, 100); d.Crossed = t.Int("crossed", 0, d.Notches - 1); d.GivenDays = t.Int("givenDays", 1, 30); d.QuietDays = t.Int("quietDays", 0, 30); d.CaseDays = t.Int("caseDays", 1, 30);
            d.CaseLearn = t.Int("caseLearn", 0, 1000); d.CaseCoins = t.Int("caseCoins", 0, 100); d.HandsAt = t.Int("handsAt", 1, 100); d.MendAt = t.Int("mendAt", 1, 100); d.LearnAt = t.Int("learnAt", 1, 100);
            d.GuestDays = t.Int("guestDays", 1, 100); d.GuestCoins = t.Int("guestCoins", 0, 100); d.HealerCoins = t.Int("healerCoins", 0, 1000); d.CarryYears = t.Int("carryYears", 0, 50); d.LiveYears = t.Int("liveYears", 1, 100);
            t.Done();
            foreach (object item in o.List("cases"))
            {
                var c = new JsonObject(item, o.Where + ".cases[" + d.Cases.Count + "]");
                var p = new PatientCase { Id = c.String("id"), Look = c.String("look"), Cure = c.String("cure") };
                if (Array.IndexOf(Cures, p.Cure) < 0) throw new DataException(c.Where + ".cure: nobody knows how to " + p.Cure);
                if (d.Cases.Exists(x => x.Id == p.Id)) throw new DataException(c.Where + ".id: twice " + p.Id);
                c.Done();
                d.Cases.Add(p);
            }
            if (d.Cases.Count < 3) throw new DataException(o.Where + ".cases: needs one for every mat");
            t = o.Object("ends");
            foreach (string end in Ends) d.EndItems[end] = t.String(end);
            t.Done();
            o.Done();
            return d;
        }
        public static readonly HurtKind[] Kinds = { HurtKind.Cut, HurtKind.Bone, HurtKind.Channel, HurtKind.Burn };
    }

    /// <summary>
    /// What a blow leaves behind, what a dodge opens in the other one, and the tent by the road. All of it is marks in Heard, so older saves open as they are.
    /// Only somebody who really plays gets hurt this way: a rehearsed fight stays the same fight.
    /// </summary>
    public sealed partial class World
    {
        public HurtDef HurtRules => Wilds?.Hurts;
        /// <summary>Off by the player's own choice: blows cost health and nothing else.</summary>
        public bool HurtsOn = true;

        readonly List<Hurt> hurts = new List<Hurt>();
        readonly List<Scar> scars = new List<Scar>();
        public IReadOnlyList<Hurt> Hurts => hurts;
        public IReadOnlyList<Scar> Scars => scars;
        public Hurt HurtOf(HurtKind k) => hurts.Find(h => h.Kind == k);
        public bool Bleeding => HurtOf(HurtKind.Cut) is Hurt h && !h.Dressed;
        public bool NeedsDressing => hurts.Exists(h => !h.Dressed);

        /// <summary>What it takes now, in the measure of its kind.</summary>
        int LossOf(HurtKind k)
        {
            if (hurts.Count == 0 || !(HurtOf(k) is Hurt h) || HurtRules == null) return 0;
            int n = HurtRules.Loss[(int)k][h.Severe ? 1 : 0];
            return !h.Dressed ? n : k == HurtKind.Cut ? 0 : (n + 1) / 2;
        }
        public int DashLoss => LossOf(HurtKind.Bone);
        public int QiLoss => LossOf(HurtKind.Channel);
        int WithBurn(int hp) { int n = hurts.Count == 0 ? 0 : LossOf(HurtKind.Burn); return n == 0 ? hp : Math.Max(1, hp - hp * n / 100); }
        int LessQi(int rate) { int n = hurts.Count == 0 ? 0 : QiLoss; return n == 0 ? rate : rate * (100 - n) / 100; }

        // ---- kept as words ----

        void ResetHurts() { tent = null; strainMs = 0; dressing = null; DressedMs = 0; maimed = null; softUntilMs = -1; ReadHurts(); }

        /// <summary>Bodies out of words. A word nobody can read any more is somebody's wound that has healed.</summary>
        internal void ReadHurts()
        {
            hurts.Clear();
            scars.Clear();
            foreach (string s in Heard)
            {
                bool now = s.StartsWith("hurts.now.", StringComparison.Ordinal);
                if (!now && !s.StartsWith("hurts.scar.", StringComparison.Ordinal)) continue;
                string[] p = s.Split('|');
                if (p.Length < 6 || !Enum.TryParse(p[1], out HurtKind kind) || !Enum.IsDefined(typeof(HurtKind), kind) || !Whole(p[2], out int part) || !Whole(p[3], out int day)) continue;
                if (!now) { scars.Add(new Scar { Kind = kind, Part = part, Day = day, By = p[4] }); continue; }
                if (hurts.Exists(h => h.Kind == kind) || !Whole(p[5], out int left)) continue;
                string how = p.Length > 6 ? p[6] : "";
                hurts.Add(new Hurt { Kind = kind, Part = part, Day = day, By = p[4], Left = Math.Max(1, left), Severe = how.Contains("s"), Dressed = how.Contains("d"), Festered = how.Contains("f"), Tended = how.Contains("t") });
            }
            hurts.Sort((a, b) => a.Kind.CompareTo(b.Kind));
            scars.Sort((a, b) => a.Day != b.Day ? a.Day.CompareTo(b.Day) : a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : a.Part.CompareTo(b.Part));
        }
        static bool Whole(string s, out int n) => int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n);
        void KeepHurts()
        {
            Heard.RemoveWhere(s => s.StartsWith("hurts.now.", StringComparison.Ordinal));
            foreach (Hurt h in hurts) Heard.Add("hurts.now.|" + h.Kind + "|" + h.Part + "|" + h.Day + "|" + h.By + "|" + h.Left + "|" + (h.Severe ? "s" : "") + (h.Dressed ? "d" : "") + (h.Festered ? "f" : "") + (h.Tended ? "t" : ""));
            PlayerHp = Math.Min(PlayerHp, MaxHp);
        }
        void KeepScar(Hurt h)
        {
            var s = new Scar { Kind = h.Kind, Part = h.Part, Day = Day, By = h.By };
            if (Heard.Add("hurts.scar.|" + s.Kind + "|" + s.Part + "|" + s.Day + "|" + s.By + "|")) scars.Add(s);
        }
        /// <summary>The player would rather not have any of this.</summary>
        internal void ForgetHurts() { if (hurts.Count == 0) return; hurts.Clear(); KeepHurts(); }

        // ---- being hurt ----

        readonly int[] strain = new int[4]; // thousandths of the whole body, since the fight began
        int strainMs, bled;
        Element? struckBy;
        bool HurtsCount => HurtRules != null && HurtsOn && Wayfarers && !Dreaming && !Storming && !Sparring && !ArrayOn && !OnRiver && !AtLanding;

        /// <summary>What a blow of this name does to a body, or null when it leaves nothing.</summary>
        HurtKind? BlowKind(string cause)
        {
            if (cause == "shade" && struckBy is Element e) return e == Element.Fire ? HurtKind.Burn : e == Element.Water ? HurtKind.Channel : e == Element.Earth ? HurtKind.Bone : HurtKind.Cut;
            if (cause == "shade") switch (Foe.Move) { case "charge": case "slam": return HurtKind.Bone; case "burst": return Foe.Id == "wisp" ? HurtKind.Burn : HurtKind.Channel; case "nova": return HurtKind.Channel; default: return HurtKind.Cut; }
            int dot = cause.IndexOf('.');
            string what = cause.Substring(dot + 1);
            switch (dot < 0 ? cause : cause.Substring(0, dot))
            {
                case "fauna": return HurtKind.Cut;
                case "cloud": return HurtKind.Channel;
                case "climber": return HurtKind.Bone;
                case "art": return what == "lightning" ? HurtKind.Channel : what == "ice" ? HurtKind.Cut : HurtKind.Burn;
                case "warden": return what == "burn" ? HurtKind.Burn : what == "flood" ? HurtKind.Channel : what == "fist" || what == "pull" ? HurtKind.Bone : HurtKind.Cut;
                case "great":
                    switch (what)
                    {
                        case "flame": case "breath": return HurtKind.Burn;
                        case "roar": case "howl": case "venom": case "jet": return HurtKind.Channel;
                        case "coil": case "stomp": case "swallow": case "bound": case "rise": return HurtKind.Bone;
                        default: return HurtKind.Cut;
                    }
                default: return null;
            }
        }

        /// <summary>A body that has met this kind of blow before knows how to take it.</summary>
        public int ScarsOf(HurtKind k) => scars.Count == 0 || HurtRules == null ? 0 : Math.Min(HurtRules.ScarsCount, scars.FindAll(s => s.Kind == k).Count);
        int Toughened(int amount, string cause)
        {
            if (amount <= 0) return amount;
            if (FoeArm && (cause == "shade" || cause.StartsWith("great.", StringComparison.Ordinal) || cause.StartsWith("warden.", StringComparison.Ordinal))) amount = Math.Max(1, amount * (100 - HurtRules.ArmPercent) / 100);
            if (scars.Count == 0 || HurtRules == null || !(BlowKind(cause) is HurtKind k)) return amount;
            return Math.Max(1, amount * (100 - HurtRules.ScarPercent * ScarsOf(k)) / 100);
        }

        void HurtBy(int amount, string cause)
        {
            if (PlayerHp <= 0 || amount <= 0 || !HurtsCount || !(BlowKind(cause) is HurtKind k)) return;
            HurtDef d = HurtRules;
            strainMs = 0;
            dressing = null;
            DressedMs = 0;
            int whole = Math.Max(1, MaxHp), share = amount * 1000 / whole;
            Hurt had = HurtOf(k);
            if (had != null && had.Dressed && share >= d.ReopenPercent * 10) { had.Dressed = had.Tended = false; KeepHurts(); Emit(EventKind.HurtOpened, PlayerPos, (int)k, k.ToString()); return; }
            if ((strain[(int)k] += share) < d.StrainPercent * 10 || had != null && had.Severe) return;
            strain[(int)k] = 0;
            string by = cause == "shade" || cause.StartsWith("great.", StringComparison.Ordinal) || cause.StartsWith("warden.", StringComparison.Ordinal) ? Foe.Id : cause;
            GetHurt(k, had != null || share >= d.BlowPercent * 10, by ?? "");
        }

        void GetHurt(HurtKind k, bool severe, string by)
        {
            Hurt h = HurtOf(k);
            bool worse = h != null;
            if (!worse) hurts.Add(h = new Hurt { Kind = k, Part = new StableRandom(Seed, "hurts", "part." + k + "." + TimeMs).Next(3) });
            h.Severe = severe;
            h.Dressed = h.Tended = false;
            h.Day = Day;
            h.By = by.Replace("|", "");
            h.Left = HurtRules.Days[(int)k][severe ? 1 : 0];
            hurts.Sort((a, b) => a.Kind.CompareTo(b.Kind));
            KeepHurts();
            Emit(EventKind.PlayerInjured, PlayerPos, severe ? 1 : 0, k.ToString());
        }

        // ---- seeing to it ----

        Hurt dressing;
        /// <summary>How long the player has been winding cloth, and how long this one takes.</summary>
        public int DressedMs { get; private set; }
        public int DressNeedMs => dressing == null ? 0 : DressTime(dressing);
        public Hurt Dressing => dressing;
        int DressTime(Hurt h) => Quicker((h.Severe ? HurtRules.SevereDressMs : HurtRules.DressMs) * (HasHands ? 60 : 100) / 100 / TickMs * TickMs);

        void TickHurts()
        {
            if (HurtRules == null) return;
            if (TimeMs % 500 == 0) SeeTent();
            if (strainMs < HurtRules.CalmMs && (strainMs += TickMs) >= HurtRules.CalmMs) Array.Clear(strain, 0, 4);
            if (hurts.Count == 0 || !PlayerAlive || Dreaming || Storming) { dressing = null; DressedMs = 0; return; }
            if (AtCoast && Depth > 0 && HurtOf(HurtKind.Burn) is Hurt hot && !hot.Dressed) Dress(hot, "water"); // the sea does it for nothing
            if (Drawing)
            {
                if (dressing == null || dressing.Dressed || !hurts.Contains(dressing)) { dressing = NextToDress; DressedMs = 0; }
                if (dressing != null && (DressedMs += TickMs) >= DressTime(dressing)) { Dress(dressing, "hand"); dressing = null; DressedMs = 0; }
            }
            else { dressing = null; DressedMs = 0; }
            if (!Bleeding || Sparring || Riding) return;
            int pace = Action == PlayerAction.Dash ? 300 : Drawing ? 0 : PlayerMoving ? 100 : 40;
            int floor = MaxHp * HurtRules.BleedFloor / 100;
            if (PlayerHp <= floor || pace == 0) return;
            bled += MaxHp * LossOf(HurtKind.Cut) * pace / 100 * TickMs; // tenths of a percent a second, so a million is one
            if (bled < 1000000) return;
            bled -= 1000000;
            PlayerHp--;
            if (PlayerHp % 3 == 0) Emit(EventKind.BloodDripped, PlayerPos);
        }
        Hurt NextToDress { get { Hurt best = null; foreach (Hurt h in hurts) if (!h.Dressed && (best == null || h.Severe && !best.Severe)) best = h; return best; } }

        void Dress(Hurt h, string how)
        {
            h.Dressed = true;
            if (HurtsRight >= HurtRules.MendAt && !h.Tended) { h.Left = Math.Max(1, h.Left * 2 / 3); h.Tended = true; }
            KeepHurts();
            Emit(EventKind.HurtDressed, PlayerPos, (int)h.Kind, how);
        }
        /// <summary>Whoever picks the player up ties up what is open first.</summary>
        void DressAll() { if (hurts.Count == 0) return; foreach (Hurt h in hurts) h.Dressed = true; KeepHurts(); }

        void DaysOfHurts(int days)
        {
            if (HurtRules == null || days <= 0) return;
            if (Day > HurtRules.LiveYears * YearDays && DresserEnd == null) Heard.Add("gone." + HurtRules.Person.Id);
            Heard.RemoveWhere(s => s.StartsWith("hurts.guest.", StringComparison.Ordinal) && Whole(s.Substring(s.LastIndexOf('.') + 1), out int since) && Day - since >= HurtRules.GuestDays
                || s.StartsWith("hurts.done.", StringComparison.Ordinal) && !s.StartsWith("hurts.done." + CaseRound + ".", StringComparison.Ordinal));
            if (hurts.Count == 0) return;
            for (int i = hurts.Count - 1; i >= 0; i--)
            {
                Hurt h = hurts[i];
                if (!h.Dressed) { h.Dressed = h.Festered = true; h.Left += HurtRules.FesterDays; }
                h.Left -= days;
                if (h.Left > 0) continue;
                hurts.RemoveAt(i);
                if (h.Scars) KeepScar(h);
                Emit(EventKind.HurtHealed, PlayerPos, h.Scars ? 1 : 0, h.Kind.ToString());
            }
            KeepHurts();
        }

        /// <summary>The healer at the landing, for coins: everything tied up, and half the days off what is left.</summary>
        public bool CanBeMended => HurtRules != null && hurts.Exists(h => !h.Tended);
        public bool MendAll(int coins)
        {
            if (!CanBeMended || Coins < coins) return false;
            Coins -= coins;
            foreach (Hurt h in hurts) { h.Dressed = true; if (!h.Tended) h.Left = Math.Max(1, h.Left / 2); h.Tended = true; }
            KeepHurts();
            return true;
        }
        void MendChannel(int days)
        {
            if (!(HurtOf(HurtKind.Channel) is Hurt h)) return;
            h.Dressed = true;
            if ((h.Left -= days) <= 0) hurts.Remove(h); // taken from the inside, so nothing stays of it
            KeepHurts();
        }

        // ---- the soft places of the other one ----

        long softUntilMs = -1;
        FoeDef maimed;
        /// <summary>They drag a leg, or cannot swing as they would.</summary>
        public bool FoeLeg { get; private set; }
        public bool FoeArm { get; private set; }
        public bool FoeSoft => HurtsOn && Wayfarers && HurtRules != null && !Dreaming && TimeMs <= softUntilMs && ShadeHere;
        void OpensUp() { if (HurtRules != null) softUntilMs = TimeMs + HurtRules.OpeningMs; }
        void FoeForgets() { FoeLeg = FoeArm = false; maimed = null; softUntilMs = -1; }

        /// <summary>The first cut after a dodge that was close goes where it hurts: from behind the leg, from the front the arm.</summary>
        void StrikeSoft()
        {
            if (!FoeSoft || ShadeHp <= 0 || FoeShield > 0) return;
            if (!ReferenceEquals(maimed, Foe)) { FoeLeg = FoeArm = false; maimed = Foe; }
            softUntilMs = -1;
            bool behind = Vec2.Dot(ShadeFacing, (PlayerPos - ShadePos).NormalizedOr(ShadeFacing)) < 0.1f;
            if (behind ? FoeLeg : FoeArm) behind = !behind;
            if (behind ? FoeLeg : FoeArm) return;
            if (behind) FoeLeg = true; else FoeArm = true;
            Emit(EventKind.FoeMaimed, ShadePos, 0, behind ? "leg" : "arm");
        }
        float FoeLimp => FoeLeg ? (100 - HurtRules.LegPercent) / 100f : 1;

        // ---- where the tent stands ----

        public const string PoleSpot = "hurts.pole", LineSpot = "hurts.line", MatSpot = "hurts.mat.";
        public const int Mats = 3;
        (PlainMap map, Vec2 at)? tent;
        public static readonly Vec2 PoleFromTent = new Vec2(-3.1f, 0.5f), LineFromTent = new Vec2(3.2f, 0.7f), DresserFromTent = new Vec2(1.0f, -0.15f);
        public static Vec2 MatFromTent(int i) => new Vec2(-2.1f + 2.1f * i, i == 1 ? -1.9f : -1.5f);

        /// <summary>The middle of the tent's front, on the plain. Drawn last and from dice of its own, so nothing in an older world moves.</summary>
        public Vec2 TentAt
        {
            get
            {
                PlainMap m = MapOf(StateOf(Place.Plain));
                if (tent != null && ReferenceEquals(tent.Value.map, m)) return tent.Value.at;
                LandDef def = StateOf(Place.Plain).Def;
                var floor = new Vec2(def.Width, def.Height);
                var r = new StableRandom(Seed, "hurts", def.Key);
                List<(Vec2 at, float far)> busy = LateGround(Place.Plain);
                for (int i = 0; i < CampsInLand; i++) busy.Add((CampSpotIn(Place.Plain, i), 5));
                if (Stele != null) { var (man, stone) = SteleSpots(Place.Plain); busy.Add((man, 5.5f)); busy.Add((stone, 5.5f)); }
                if (Arena != null) busy.Add((ArenaAt, 8));
                if (Angler?.In(Place.Plain) != null) { busy.Add((PoolIn(Place.Plain).stand, 6)); busy.Add((PoolMiddle(Place.Plain), 7.5f)); }
                if (Fame != null) { var (man, board) = PosterIn(Place.Plain); busy.Add((man, 6)); busy.Add((board, 6)); }
                List<List<Vec2>> carts = CartsIn(Place.Plain);
                for (int n = 0; ; n++)
                {
                    float slack = (float)Math.Pow(0.997, Math.Max(0, n - 2500)); // whatever is asked for, it ends
                    var p = new Vec2(5.5f + r.Cm(floor.X - 11), 5 + r.Cm(floor.Y - 10));
                    float road = m.FromRoad(p);
                    if (road > 9 / slack || road < 3.2f * slack || busy.Exists(b => Vec2.Distance(b.at, p) < b.far * slack)) continue;
                    if (!IsRoomAt(m, floor, p + new Vec2(0, 0.7f), 2.1f * slack) || !IsRoomAt(m, floor, p + DresserFromTent, 0.8f * slack) || !IsRoomAt(m, floor, p + PoleFromTent, 0.8f * slack) || !IsRoomAt(m, floor, p + LineFromTent, 1.4f * slack)) continue;
                    bool lies = true;
                    for (int i = 0; i < Mats; i++) lies &= IsRoomAt(m, floor, p + MatFromTent(i), 1.0f * slack);
                    if (!lies) continue;
                    if (carts.Exists(way => { for (int k = 1; k < way.Count; k++) if (Geometry.DistancePointSegment(p, way[k - 1], way[k]) < 4.6f * slack) return true; return false; })) continue;
                    var spots = new List<Vec2> { p + DresserFromTent, p + PoleFromTent + new Vec2(0, -0.6f), p + LineFromTent + new Vec2(0, -0.6f) };
                    for (int i = 0; i < Mats; i++) spots.Add(p + MatFromTent(i) + new Vec2(0, -0.7f));
                    if (!m.Ground.AllReached(spots, floor, Tuning.PlayerRadius)) continue;
                    tent = (m, p);
                    return p;
                }
            }
        }
        public bool HasTent => HurtRules != null && AtPlain;
        Vec2 DresserSpot => TentAt + DresserFromTent;
        public bool IsDresser(string id) => HurtRules != null && id == HurtRules.Person.Id;
        public bool DresserHere => HurtRules != null && DresserEnd != "spent" && !HasGone(HurtRules.Person.Id);
        void ReachForTent(Action<string, Vec2> reach)
        {
            if (!HasTent) return;
            Vec2 at = TentAt;
            if (Vec2.Distance(at, PlayerPos) > 8) return;
            for (int i = 0; i < Mats; i++) reach(MatSpot + i, at + MatFromTent(i));
            reach(PoleSpot, at + PoleFromTent);
            reach(LineSpot, at + LineFromTent);
        }
        void SeeTent()
        {
            if (!HasTent || Heard.Contains("seen." + HurtDef.Dresser) || Vec2.Distance(TentAt, PlayerPos) > 6.5f) return;
            Heard.Add("seen." + HurtDef.Dresser);
            Emit(EventKind.PlaceFound, TentAt, 0, HurtDef.Dresser);
        }

        // ---- who lies there ----

        int CaseRound => Day / HurtRules.CaseDays;
        /// <summary>Somebody the player knocked down on the road, as the word for how they look, and since when.</summary>
        public string Guest { get { string s = MarkedWord("hurts.guest."); return s == null ? null : s.Substring(0, s.LastIndexOf('.')); } }
        public bool GuestSpoken => Heard.Contains("hurts.guestword");
        void LayDown(string look)
        {
            if (HurtRules == null || !Wayfarers || look == "road.mirror" || look == "road.mask") return;
            Heard.RemoveWhere(s => s.StartsWith("hurts.guest.", StringComparison.Ordinal));
            Heard.Remove("hurts.guestword");
            Heard.Add("hurts.guest." + look + "." + Day);
        }
        /// <summary>What was left there for them, or nothing but a word.</summary>
        public bool MakeUp(string how)
        {
            if (Guest == null || GuestSpoken || how == "pay" && Coins < HurtRules.GuestCoins) return false;
            Heard.Add("hurts.guestword");
            if (how == "pay") Coins -= HurtRules.GuestCoins;
            if (how != "ask") Take("deed", how == "pay" ? 40 : 15);
            return true;
        }

        /// <summary>Who lies on that mat today, or null: somebody the player beat has the last one.</summary>
        public PatientCase CaseOn(int mat)
        {
            if (HurtRules == null || mat < 0 || mat >= Mats || mat == Mats - 1 && Guest != null) return null;
            int n = HurtRules.Cases.Count, first = new StableRandom(Seed, "hurts", "case." + CaseRound).Next(n);
            return HurtRules.Cases[(first + mat * 3 % n) % n];
        }
        public string CaseResult(int mat) => MarkedWord("hurts.done." + CaseRound + "." + mat + ".");
        public int HurtsRight => Tally("hurts.right.");
        /// <summary>Hands that have done it before.</summary>
        public bool HasHands => HurtRules != null && HurtsRight >= HurtRules.HandsAt;
        /// <summary>True when that was what they needed.</summary>
        public bool Treat(int mat, string cure)
        {
            PatientCase c = CaseOn(mat);
            if (c == null || CaseResult(mat) != null || Array.IndexOf(HurtDef.Cures, cure) < 0) return false;
            bool right = c.Cure == cure;
            Heard.Add("hurts.done." + CaseRound + "." + mat + "." + (right ? "right" : "wrong"));
            Heard.Add("hurts.met." + c.Id);
            if (!right) return false;
            SetTally("hurts.right.", HurtsRight + 1);
            Coins += HurtRules.CaseCoins;
            Take("deed", HurtRules.CaseLearn);
            return true;
        }

        // ---- the one who looks after them ----

        /// <summary>How often he has done it for the player.</summary>
        public int TimesGiven => Tally("hurts.given.");
        public int NotchesCrossed => DresserEnd == "carry" || DresserEnd == "spent" ? HurtRules.Notches : Math.Min(HurtRules.Notches, HurtRules.Crossed + TimesGiven);
        public string DresserEnd => MarkedWord("hurts.end.");
        public bool HurtSaid(string what) => Heard.Contains("hurts.said." + what);
        /// <summary>What he goes about with himself these days.</summary>
        public HurtKind? HeBears
        {
            get
            {
                if (HurtRules == null || DresserEnd != null || !(MarkedWord("hurts.bears.") is string s)) return null;
                string[] p = s.Split('.');
                return p.Length == 2 && Enum.TryParse(p[0], out HurtKind k) && Whole(p[1], out int until) && Day <= until ? k : (HurtKind?)null;
            }
        }
        public int TentOpensIn => Math.Max(0, Tally("hurts.next.") - Day);
        Hurt Worst { get { Hurt best = null; foreach (Hurt h in hurts) if (best == null || h.Severe && !best.Severe || h.Severe == best.Severe && h.Left > best.Left) best = h; return best; } }
        public Hurt WorstHurt => Worst;
        public bool CanBeTreated => DresserHere && HasTent && Free && hurts.Count > 0 && (DresserEnd != null || TentOpensIn == 0);

        /// <summary>One night in the tent. What it was, or null.</summary>
        public Hurt LieInTent()
        {
            if (!CanBeTreated) return null;
            Hurt h = Worst;
            if (DresserEnd != null)
            {
                Hurt was = h.Copy();
                foreach (Hurt x in hurts) { x.Dressed = true; if (!x.Tended) x.Left = Math.Max(2, x.Left / 2); x.Tended = true; }
                KeepHurts();
                PassDays(1);
                return was;
            }
            hurts.Remove(h);
            foreach (Hurt x in hurts) x.Dressed = true;
            KeepHurts();
            SetTally("hurts.given.", TimesGiven + 1);
            Heard.RemoveWhere(s => s.StartsWith("hurts.bears.", StringComparison.Ordinal));
            Heard.Add("hurts.bears." + h.Kind + "." + (Day + 1 + HurtRules.GivenDays));
            PassDays(1);
            SetTally("hurts.next.", Day + HurtRules.QuietDays);
            if (HurtRules.Crossed + TimesGiven >= HurtRules.Notches) { Heard.Add("hurts.end.spent"); Heard.Add("hurts.wake"); Heard.Add("gone." + HurtRules.Person.Id); }
            return h;
        }
        /// <summary>With nobody there any more, the cloth is still where it was.</summary>
        public bool CanHelpThemselves => HasTent && !DresserHere && Free && hurts.Exists(h => !h.Tended);
        public bool HelpThemselves()
        {
            if (!CanHelpThemselves) return false;
            foreach (Hurt h in hurts) { h.Dressed = true; if (!h.Tended) h.Left = Math.Max(1, h.Left * 2 / 3); h.Tended = true; }
            KeepHurts();
            PassDays(1);
            return true;
        }

        /// <summary>Two of the three things that do not add up.</summary>
        public bool KnowsHisWay => (HurtSaid("pole") ? 1 : 0) + (HurtSaid("line") ? 1 : 0) + (HurtSaid("bears") ? 1 : 0) >= 2;
        public bool CanEndDresser(string how) => DresserHere && DresserEnd == null && HurtSaid("truth") && (how == "carry" || how == "learn" && HurtsRight >= HurtRules.LearnAt);
        public bool EndDresser(string how)
        {
            if (!CanEndDresser(how)) return false;
            Heard.Add("hurts.end." + how);
            Heard.RemoveWhere(s => s.StartsWith("hurts.bears.", StringComparison.Ordinal));
            if (how == "carry")
            {
                foreach (HurtKind k in new[] { HurtKind.Cut, HurtKind.Bone, HurtKind.Channel })
                {
                    Hurt h = HurtOf(k);
                    if (h == null) hurts.Add(h = new Hurt { Kind = k, Part = (int)k });
                    h.Severe = h.Dressed = h.Tended = true; h.Festered = false; h.Day = Day; h.By = "carried"; h.Left = HurtRules.Days[(int)k][1];
                }
                hurts.Sort((a, b) => a.Kind.CompareTo(b.Kind));
                KeepHurts();
                Years = Math.Max(1, Years - HurtRules.CarryYears);
            }
            Gain(HurtRules.EndItems[how], "given", HurtRules.Person.Id);
            Take("deed", 200);
            return true;
        }
        /// <summary>What was under the folded cloth, once.</summary>
        public bool TakeWhatHeLeft()
        {
            if (DresserEnd != "spent" || !Heard.Remove("hurts.wake")) return false;
            Gain(HurtRules.EndItems["spent"], "given", HurtRules.Person.Id);
            return true;
        }

        public void RehearseHurt(HurtKind k, bool severe, string by = "boar") => GetHurt(k, severe, by);
        /// <summary>After the words were put back as they had been.</summary>
        public void RehearseBody() => ReadHurts();
        public void RehearseFoe() { if (ShadeHere) ShadeHp = Foe.Hp; }
        public void RehearseGuest(string look) => LayDown(look);
        public void RehearseCraft(int right) => SetTally("hurts.right.", right);
    }
}
