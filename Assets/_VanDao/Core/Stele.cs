using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>A man who cuts names into stone, where he goes, and how fast names are read out.</summary>
    public sealed class SteleDef
    {
        public const string Trade = "stonecutter";
        public VillagerDef Person;
        public int MoveDays, DueDays, LateDays, MissedDays, ShareYears, LiveDays;
        public int Strokes, ClueStrokes, CutMs, Calls, HelpCalls, WarnMs, OpenMs, GapMs, GraceMs, StunMs, OwnPercent, SlipStrokes, HurtPercent, LostYears;
        public float Reach, Leave;
        public string SwapItem, ShareItem, NamelessItem, CrossedItem;
        public string[] Items => new[] { SwapItem, ShareItem, NamelessItem, CrossedItem };

        public static SteleDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person)
        {
            var d = new SteleDef { Person = person(o.Object("person")) };
            if (d.Person.Trade != Trade) throw new DataException(o.Where + ".person: is not the " + Trade);
            JsonObject t = o.Object("days");
            d.MoveDays = t.Int("move", 1, 100); d.DueDays = t.Int("due", 1, 100); d.LateDays = t.Int("late", 1, 1000); d.MissedDays = t.Int("missed", 30, 10000); d.ShareYears = t.Int("shareYears", 0, 100); d.LiveDays = t.Int("live", 360, 100000);
            t.Done();
            t = o.Object("reading");
            int Ticks(string key) { int ms = t.Int(key, World.TickMs, 60000); return ms % World.TickMs == 0 ? ms : throw new DataException(t.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.Strokes = t.Int("strokes", 1, 200); d.ClueStrokes = t.Int("clueStrokes", 0, 50); d.CutMs = Ticks("cutMs"); d.Calls = t.Int("calls", 2, 100); d.HelpCalls = t.Int("helpCalls", 0, 20);
            d.WarnMs = Ticks("warnMs"); d.OpenMs = Ticks("openMs"); d.GapMs = Ticks("gapMs"); d.GraceMs = Ticks("graceMs"); d.StunMs = Ticks("stunMs");
            d.OwnPercent = t.Int("ownPercent", 0, 100); d.SlipStrokes = t.Int("slipStrokes", 0, 50); d.HurtPercent = t.Int("hurtPercent", 0, 100); d.LostYears = t.Int("lostYears", 0, 50);
            d.Reach = t.Float("reach", 0.5f, 5); d.Leave = t.Float("leave", 1, 20);
            if (d.CutMs >= d.WarnMs) throw new DataException(t.Where + ".cutMs: a stroke begun before a name was heard has to end before it counts");
            t.Done();
            t = o.Object("ends");
            d.SwapItem = t.String("swapItem"); d.ShareItem = t.String("shareItem"); d.NamelessItem = t.String("namelessItem"); d.CrossedItem = t.String("crossedItem");
            t.Done();
            o.Done();
            return d;
        }
    }

    public enum ReadingPart { Warn, Open, Gap }
    /// <summary>One night at the stone: names are read out, and somebody cuts letters away in between. Never saved.</summary>
    public sealed class NameReading
    {
        public int Need, Cuts, CallsLeft, Calls, Slips;
        /// <summary>Which name is being read: the one on the stone, or some other, chosen by Pick.</summary>
        public bool Own;
        public int Pick;
        /// <summary>After a first loss somebody coughs before the name that matters.</summary>
        public bool Helped;
        public long CallMs, CutMs = -1, StunnedUntilMs;
        internal bool wantsCut, answered;
        internal long wantedMs;
        internal int ownInRow, sinceOwn;
        internal StableRandom dice;
        public bool Cutting => CutMs >= 0;
    }

    /// <summary>
    /// The stonecutter goes from land to land and stands somewhere else each time. All that happened with him is a handful of marks in Heard, so older saves open as they are.
    /// </summary>
    public sealed partial class World
    {
        public const string StubSpot = "stelestub", SteleSpotId = "stele";
        public static readonly Place[] SteleLands = { Place.Plain, Place.Coast, Place.Town, Place.Mount, Place.Nether };
        public SteleDef Stele => Wilds?.Stele;
        public bool IsStonecutter(string id) => Stele != null && id == Stele.Person.Id;
        public NameReading Reading { get; private set; }

        // ---- what is remembered ----

        int MarkedDay(string mark)
        {
            foreach (string s in Heard) if (s.StartsWith(mark, StringComparison.Ordinal) && int.TryParse(s.Substring(mark.Length), out int day)) return day;
            return -1;
        }
        string MarkedWord(string mark) { foreach (string s in Heard) if (s.StartsWith(mark, StringComparison.Ordinal)) return s.Substring(mark.Length); return null; }

        /// <summary>The day he was last spoken to in that part of the way, 1 to 3, or -1.</summary>
        public int SteleDay(int part) => MarkedDay("stele.at" + part + ".");
        /// <summary>How many of the three answers have been given.</summary>
        public int SteleStage => SteleDay(3) >= 0 ? 3 : SteleDay(2) >= 0 ? 2 : SteleDay(1) >= 0 ? 1 : 0;
        /// <summary>true, false, him or kept. What was answered when he asked how a name is written.</summary>
        public string SteleName => MarkedWord("stele.name.");
        public string SteleHour => MarkedWord("stele.hour.");
        public string SteleThread => MarkedWord("stele.thread.");
        /// <summary>Whose name went onto the stone: self, him or nobody. Null before he was told anything.</summary>
        public string SteleTarget => SteleName == null ? null : SteleName == "him" ? "him" : SteleName == "false" ? "nobody" : "self";
        /// <summary>What was put into his hand of free will.</summary>
        public int SteleGiven => (SteleName == "true" ? 1 : 0) + (SteleHour == "true" ? 1 : 0) + (SteleThread == "own" ? 1 : 0);
        public int SteleClues => (Heard.Contains("stele.stub") ? 1 : 0) + (Heard.Contains("stele.lungs") ? 1 : 0);
        public int SteleShownDay => MarkedDay("stele.shown.");
        public bool SteleFreed => Heard.Contains("stele.freed");
        public int SteleLosses { get { int n = 0; foreach (string s in Heard) if (s.StartsWith("stele.lost.", StringComparison.Ordinal)) n++; return n; } }
        /// <summary>The day cut into the stone, or -1 while nobody has looked.</summary>
        public int SteleDue => SteleShownDay < 0 ? -1 : SteleShownDay + Stele.DueDays;
        /// <summary>swap, share, nameless, crossed; gone or missed when nobody came. Null while it is open.</summary>
        public string SteleEnd => MarkedWord("stele_end.");

        // ---- where he is ----

        /// <summary>The land he stands in today, or null when he stands nowhere any more.</summary>
        public Place? StonecutterLand
        {
            get
            {
                if (Stele == null) return null;
                switch (SteleEnd)
                {
                    case "swap": return Place.Nether;
                    case "gone": case "missed": return null;
                    case null: break;
                    default: return Place.Plain;
                }
                int stage = SteleStage;
                Place at = stage == 0 || stage == 1 ? Place.Plain : stage == 2 ? Place.Coast : Place.Town;
                return stage > 0 && Day - SteleDay(stage) >= Stele.MoveDays ? stage == 1 ? Place.Coast : stage == 2 ? Place.Town : Place.Mount : at;
            }
        }
        /// <summary>The next question is waiting where he stands now.</summary>
        public bool SteleAsks => SteleEnd == null && SteleStage < 3 && (SteleStage == 0 || Day - SteleDay(SteleStage) >= Stele.MoveDays);
        /// <summary>He has gone up the mountain to finish one stone.</summary>
        public bool SteleWaits => SteleEnd == null && StonecutterLand == Place.Mount;
        /// <summary>What he left standing in the field when he went on.</summary>
        public bool StubStands => Stele != null && SteleStage > 0 && !(SteleEnd == null && StonecutterLand == Place.Plain);

        readonly Dictionary<Place, (PlainMap map, Vec2 man, Vec2 stone)> steleSpots = new Dictionary<Place, (PlainMap, Vec2, Vec2)>();
        void ResetStele() { steleSpots.Clear(); Reading = null; }

        /// <summary>Where he stands in a land, and where his stone does. Drawn after everything else and apart, so nothing in an older world moves.</summary>
        public (Vec2 man, Vec2 stone) SteleSpots(Place land)
        {
            PlainMap m = MapOf(StateOf(land));
            if (steleSpots.TryGetValue(land, out var known) && ReferenceEquals(known.map, m)) return (known.man, known.stone);
            LandDef def = StateOf(land).Def;
            var floor = new Vec2(def.Width, def.Height);
            var r = new StableRandom(Seed, "stele", def.Key);
            List<(Vec2 at, float far)> busy = TakenGround(land);
            foreach (string lie in LieNames(land)) busy.Add((LieSpot(land, lie), 5));
            for (int i = 0; i < CampsInLand; i++) busy.Add((CampSpotIn(land, i), 4));
            List<List<Vec2>> carts = CartsIn(land);
            for (int n = 0; ; n++)
            {
                float slack = (float)Math.Pow(0.994, Math.Max(0, n - 300)); // whatever is asked for, it ends
                bool Good(Vec2 p, float room) => p.X > 2.5f && p.Y > 2.5f && p.X < floor.X - 2.5f && p.Y < floor.Y - 2.5f && !busy.Exists(b => Vec2.Distance(b.at, p) < b.far * slack) && (m.Tide == null || m.Tide.HeightAt(p) >= 1 - (1 - slack) * 0.1f) && IsRoomAt(m, floor, p, room * slack)
                    && !carts.Exists(way => { for (int k = 1; k < way.Count; k++) if (Geometry.DistancePointSegment(p, way[k - 1], way[k]) < 3.2f * slack) return true; return false; });
                var stone = new Vec2(3.5f + r.Cm(floor.X - 7), 3.5f + r.Cm(floor.Y - 7));
                if (!Good(stone, 1.2f) || land != Place.Sky && land != Place.Nether && m.FromRoad(stone) > 9 / slack) continue;
                // He stays far enough from it that both can be spoken to.
                for (int k = 0; k < 8; k++)
                {
                    Vec2 man = stone + Turned(new Vec2(2.9f, 0), (float)(k * Math.PI / 4));
                    if (!Good(man, 0.7f) || !m.Ground.AllReached(new List<Vec2> { stone, man }, floor, Tuning.PlayerRadius)) continue;
                    steleSpots[land] = (m, man, stone);
                    return (man, stone);
                }
            }
        }
        Vec2 StonecutterSpot => SteleSpots(StonecutterLand ?? Place.Plain).man;

        void ReachForStele(Action<string, Vec2> reach)
        {
            if (Stele == null) return;
            if (AtPlain && StubStands) reach(StubSpot, SteleSpots(Place.Plain).stone);
            if (AtMount) reach(SteleSpotId, SteleSpots(Place.Mount).stone);
        }

        void SeeStonecutter()
        {
            if (Stele == null || !InLand || Hunted || Heard.Contains("seen.stonecutter") || StonecutterLand != Place || HasGone(Stele.Person.Id) || InTown && CurfewOn) return;
            Vec2 at = SteleSpots(Place).man;
            if (Vec2.Distance(at, PlayerPos) > 5) return;
            Heard.Add("seen.stonecutter");
            Emit(EventKind.PlaceFound, at, 0, "stonecutter");
        }

        // ---- what he is told ----

        public void TellSteleName(string how) => Tell(1, "stele.name.", how, "true", "false", "him", "kept");
        public void TellSteleHour(string how) => Tell(2, "stele.hour.", how, "true", "false", "kept");
        public void TellSteleThread(string how) => Tell(3, "stele.thread.", how, "own", "cut", "kept");
        void Tell(int part, string mark, string how, params string[] ways)
        {
            if (!SteleAsks || SteleStage != part - 1 || Array.IndexOf(ways, how) < 0) return;
            Heard.Add(mark + how);
            Heard.Add("stele.at" + part + "." + Day);
        }

        /// <summary>The cloth comes off. From then on there is a day.</summary>
        public void ShowStele() { if (SteleWaits && SteleShownDay < 0) Heard.Add("stele.shown." + Day); }

        /// <summary>Who has lost hold of a name today, told once each: somebody the player talks to anyway.</summary>
        public string SteleSlipOf(string trade)
        {
            if (Stele == null || SteleStage == 0) return null;
            if (SteleEnd is string end)
                return trade == "noodle" && end != "gone" && end != "missed" && SteleTarget == "self" && Heard.Contains("stele.slip.noodle") && Heard.Add("stele.slip.back") ? "back" : null;
            if (SteleFreed) return null;
            int part = trade == "noodle" || trade == "duelist" ? 1 : trade == "innkeeper" || trade == "healer" ? 2 : trade == "fisher" ? 3 : 0;
            if (part == 0 || SteleTarget != (trade == "duelist" ? "him" : "self") || SteleDay(part) < 0 || SteleDay(part) >= Day) return null;
            return Heard.Add("stele.slip." + trade) ? trade : null;
        }

        // ---- the days go on without the player ----

        void DaysOfStele()
        {
            if (Stele == null) return;
            if (SteleEnd is string end)
            {
                if (end != "swap" && MarkedDay("stele.ended.") is int since && since >= 0 && Day - since > Stele.LiveDays) Heard.Add("gone." + Stele.Person.Id);
                return;
            }
            if (SteleShownDay >= 0 ? Day > SteleDue + Stele.LateDays : SteleStage > 0 && Day - SteleDay(SteleStage) > Stele.MissedDays) CloseStele(SteleShownDay >= 0 ? "gone" : "missed");
        }

        void CloseStele(string how)
        {
            Heard.Add("stele_end." + how);
            Heard.Add("stele.ended." + Day);
            if (how == "gone" || how == "missed") Heard.Add("gone." + Stele.Person.Id);
        }

        // ---- at the stone ----

        public bool AtStele => AtMount && Free && Reaches(SteleSpotId);
        public bool CanWaitForReader => AtStele && SteleEnd == null && !SteleFreed && SteleShownDay >= 0 && Day < SteleDue;
        public void WaitForReader() { if (CanWaitForReader) PassDays(SteleDue - Day); }
        public bool CanBeginReading => AtStele && SteleEnd == null && !SteleFreed && SteleShownDay >= 0 && Day >= SteleDue;
        /// <summary>Whoever has found the old scar and knows what it is for has less to cut.</summary>
        public int SteleStrokes => Math.Max(1, Stele.Strokes - SteleClues * Stele.ClueStrokes);

        public void BeginReading()
        {
            if (!CanBeginReading) return;
            int lost = SteleLosses;
            Reading = new NameReading { Need = SteleStrokes, CallsLeft = Stele.Calls - SteleGiven + Math.Min(3, lost) * Stele.HelpCalls, Helped = lost > 0, dice = new StableRandom(Seed, "stele", "reading." + Day) };
            PlayerMoving = false;
            NextCall(Reading, true);
            Emit(EventKind.SteleBegan, SteleSpots(Place.Mount).stone);
        }

        void NextCall(NameReading r, bool first = false)
        {
            r.CallMs = TimeMs;
            r.Calls++;
            r.answered = false;
            r.Own = !first && r.ownInRow < 2 && (r.sinceOwn >= 3 || r.dice.Next(100) < Stele.OwnPercent);
            r.ownInRow = r.Own ? r.ownInRow + 1 : 0;
            r.sinceOwn = r.Own ? 0 : r.sinceOwn + 1;
            r.Pick = r.dice.Next(100000);
        }

        /// <summary>Which part of a call it is now.</summary>
        public ReadingPart PartOf(NameReading r) { long t = TimeMs - r.CallMs; return t < Stele.WarnMs ? ReadingPart.Warn : t < Stele.WarnMs + Stele.OpenMs && !r.answered ? ReadingPart.Open : ReadingPart.Gap; }
        /// <summary>Close enough to put the chisel to it.</summary>
        public bool ReachesStele => AtMount && Vec2.Distance(PlayerPos, SteleSpots(Place.Mount).stone) <= Stele.Reach;

        /// <summary>One more stroke, now or as soon as this one is done.</summary>
        public void Chisel() { if (Reading == null) return; Reading.wantsCut = true; Reading.wantedMs = TimeMs; }

        void TickReading(ref PlayerInput input)
        {
            NameReading r = Reading;
            if (r == null) return;
            if (!PlayerAlive || !AtMount || Vec2.Distance(PlayerPos, SteleSpots(Place.Mount).stone) > Stele.Leave) { LeaveReading(); return; }
            bool moves = input.Move.LengthSq > 0.01f, acts = moves || input.Press != Command.None || input.Draw || r.wantsCut || r.Cutting && r.CutMs + Stele.CutMs > TimeMs;
            if (r.Cutting && TimeMs - r.wantedMs > Stele.GraceMs) r.wantsCut = false; // a press too early is no order for later
            input.Press = Command.None; // nothing else is in these hands
            input.Draw = false;
            if (r.Cutting && TimeMs >= r.CutMs + Stele.CutMs)
            {
                r.CutMs = -1;
                r.Cuts++;
                Emit(EventKind.SteleChipped, SteleSpots(Place.Mount).stone, r.Need - r.Cuts);
                if (r.Cuts >= r.Need) { Reading = null; Heard.Add("stele.freed"); Emit(EventKind.SteleFreed, SteleSpots(Place.Mount).stone); return; }
            }
            if (moves) r.CutMs = -1;
            if (r.Own && !r.answered && PartOf(r) == ReadingPart.Open && acts && TimeMs - r.CallMs >= Stele.WarnMs + Stele.GraceMs)
            {
                // Whoever moves when the name is read has answered to it.
                r.answered = true;
                r.wantsCut = false;
                r.CutMs = -1;
                r.Slips++;
                r.Cuts = Math.Max(0, r.Cuts - Stele.SlipStrokes);
                r.CallsLeft--;
                r.StunnedUntilMs = TimeMs + Stele.StunMs;
                PlayerHp = Math.Max(1, PlayerHp - MaxHp * Stele.HurtPercent / 100);
                r.CallMs = TimeMs - Stele.WarnMs - Stele.OpenMs; // that name is done
                Emit(EventKind.SteleAnswered, PlayerPos, r.Slips);
            }
            if (TimeMs < r.StunnedUntilMs) { input.Move = Vec2.Zero; r.wantsCut = false; }
            else if (r.wantsCut && !r.Cutting)
            {
                r.wantsCut = false;
                if (!moves && ReachesStele) { r.CutMs = TimeMs; PlayerFacing = (SteleSpots(Place.Mount).stone - PlayerPos).NormalizedOr(PlayerFacing); }
            }
            if (TimeMs - r.CallMs < Stele.WarnMs + Stele.OpenMs + Stele.GapMs) return;
            if (--r.CallsLeft > 0) { NextCall(r); Emit(EventKind.SteleCalled, SteleSpots(Place.Mount).stone, 0, r.Own ? "own" : "other"); return; }
            Reading = null;
            Heard.Add("stele.lost." + Day);
            Years = Math.Max(1, Years - Stele.LostYears);
            PassDays(1);
            Emit(EventKind.SteleLost, PlayerPos, Stele.LostYears);
        }

        /// <summary>Walking away costs nothing. He waits, and the letters close again.</summary>
        void LeaveReading() { if (Reading == null) return; Reading = null; Emit(EventKind.SteleLeft, PlayerPos); }

        // ---- a stone without a name ----

        public bool CanEndStele(string how)
        {
            if (!AtStele || !SteleFreed || SteleEnd != null) return false;
            return how == "swap" || how == "share" && Years > Stele.ShareYears + 1 || how == "nameless" && HasSeen("ntower") || how == "crossed" && CanStrikeTwice;
        }
        /// <summary>A name that has been struck out once before cannot be collected again.</summary>
        public bool CanStrikeTwice => SteleTarget == "self" && Origin != null && PastEnded;

        public bool EndStele(string how)
        {
            if (!CanEndStele(how)) return false;
            CloseStele(how);
            if (how == "share") Years -= Stele.ShareYears;
            Gain(how == "swap" ? Stele.SwapItem : how == "share" ? Stele.ShareItem : how == "nameless" ? Stele.NamelessItem : Stele.CrossedItem, "given", Stele.Person.Id);
            if (CanGrow) Take("deed", 400);
            return true;
        }

        // ---- for tests and for the run that plays by itself ----

        public void RehearseStele(int stage, string name = "true", string hour = "true", string thread = "own")
        {
            Heard.RemoveWhere(s => s.StartsWith("stele", StringComparison.Ordinal));
            int day = Day - stage * Stele.MoveDays;
            if (stage > 0) { Heard.Add("stele.name." + name); Heard.Add("stele.at1." + Math.Max(0, day)); }
            if (stage > 1) { Heard.Add("stele.hour." + hour); Heard.Add("stele.at2." + Math.Max(0, day + Stele.MoveDays)); }
            if (stage > 2) { Heard.Add("stele.thread." + thread); Heard.Add("stele.at3." + Math.Max(0, day + 2 * Stele.MoveDays)); }
        }
    }
}
