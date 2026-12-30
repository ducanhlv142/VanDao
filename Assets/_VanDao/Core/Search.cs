using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The first three are reached by boat. Everything after the crossing is reached on foot, from the edge of the landing.</summary>
    public enum Place { Landing, Reeds, Temple, Crossing, Forest, Slope, Cave, Rift, Pier, /* asleep on somebody else's pillow */ Dream, Market, Arena, Plain, Coast, Town, Sky, Mount, Nether }

    /// <summary>Where the duelist's sister is in her own story. Fleeing and Coming are the only ones that move her around the reeds.</summary>
    public enum SisterState { Hiding, Fleeing, Coming, Met, Following, Home, Leaving, Gone }

    /// <summary>The flat downriver and how someone who does not want to be found behaves there.</summary>
    public sealed class SearchDef
    {
        public VillagerDef Sister;
        public readonly List<Vec2> Spots = new List<Vec2>();
        public readonly List<Column> Snags = new List<Column>();
        public float FleeSpeed, AlarmRange, CallRange;
        public int RaiseMs, MaxFlights;

        public static SearchDef Parse(JsonObject o, CombatTuning tuning, Func<JsonObject, VillagerDef> person)
        {
            var s = new SearchDef { FleeSpeed = o.Float("fleeSpeed", 0.1f, 20), AlarmRange = o.Float("alarmRange", 0.5f, 20), CallRange = o.Float("callRange", 0.5f, 50), RaiseMs = o.Int("raiseMs", 10, 60000), MaxFlights = o.Int("maxFlights", 0, 20) };
            if (s.RaiseMs % World.TickMs != 0) throw new DataException(o.Where + ".raiseMs: must be a multiple of " + World.TickMs + " ms");
            if (s.CallRange <= s.AlarmRange) throw new DataException(o.Where + ".callRange: a lamp must reach further than the player's steps frighten");
            Vec2 Point(object raw, string where, out JsonObject p)
            {
                p = new JsonObject(raw, where);
                return new Vec2(p.Float("x", 0.3f, tuning.Width - 0.3f), p.Float("y", 0.3f, tuning.WaterEdgeY - 0.3f));
            }
            int n = 0;
            foreach (object raw in o.List("snags"))
            {
                Vec2 at = Point(raw, o.Where + ".snags[" + n++ + "]", out JsonObject p);
                s.Snags.Add(new Column { Position = at, Radius = p.Float("radius", 0.2f, 5) });
                p.Done();
            }
            n = 0;
            foreach (object raw in o.List("spots")) { s.Spots.Add(Point(raw, o.Where + ".spots[" + n++ + "]", out JsonObject p)); p.Done(); }
            if (s.Spots.Count < 2) throw new DataException(o.Where + ".spots: she needs somewhere to run to");
            foreach (Vec2 a in s.Spots)
                foreach (Vec2 b in s.Spots) // she runs in a straight line between any two
                    foreach (Column c in s.Snags)
                        if (Geometry.DistancePointSegment(c.Position, a, b) < c.Radius + 0.3f) throw new DataException(o.Where + ": a snag stands between " + a + " and " + b);
            s.Sister = person(o.Object("sister"));
            o.Done();
            return s;
        }
    }

    /// <summary>The search for the duelist's sister. Everything here waits until there is no fight, so a fight never runs differently because of it.</summary>
    public sealed partial class World
    {
        public const string SisterId = DuelistId + ".sibling";

        /// <summary>Null in a bare fight.</summary>
        public SearchDef Search { get; private set; }
        public Place Place { get; internal set; }
        /// <summary>The white strip from the duelist's hair, given or taken. Carrying it is what makes this the player's errand.</summary>
        public bool HasStrip { get; internal set; }
        /// <summary>Trades of the people who have told the player what they saw of the night boat.</summary>
        public readonly SortedSet<string> Clues = new SortedSet<string>(StringComparer.Ordinal);
        public readonly List<NpcMemory> DuelistMemories = new List<NpcMemory>();

        public SisterState Sister { get; internal set; }
        public Villager SisterBody { get; private set; }
        public int SisterSpot { get; internal set; }
        public int SisterFlights { get; internal set; }

        public bool AtLanding => Place == Place.Landing;
        static readonly List<Column> Nothing = new List<Column>();
        /// <summary>Everything that blocks a step or a blow. What belongs to the place comes first, raised ice after it.</summary>
        public List<Column> Columns => WithIce(Solid);
        List<Column> Solid => OnRiver ? Opening.DeckSolid : AtHome && Home != null ? HomeSolid : InWilds ? Map(Place).Solid : Place == Place.Reeds && Search != null ? Search.Snags : Place == Place.Temple && Paths != null ? Paths.Columns : Opening != null ? Opening.Dock.Solid : Tuning.Columns;
        /// <summary>She is somewhere the player can see her, given a clear day.</summary>
        public bool SisterInSight => SisterBody != null && (AtLanding ? Sister == SisterState.Home : Place == Place.Reeds && Sister != SisterState.Hiding && Sister != SisterState.Home && Sister != SisterState.Gone);
        public bool SisterTalks => SisterInSight && Sister != SisterState.Fleeing && Sister != SisterState.Coming;

        public bool CanTakeStrip => Search != null && !HasStrip && AtLanding && DuelistKilled && !DuelistBuried && PlayerAlive && IsSafePoint && Vec2.Distance(PlayerPos, DuelistPos) <= Tuning.TalkRange;
        public bool CanRaiseLamp => Place == Place.Reeds && HasStrip && !InTrial && Action == PlayerAction.None;
        /// <summary>Two people saw where the red lamp stopped. Either is enough.</summary>
        public bool KnowsWhereToLook => Clues.Contains("fisher") || Clues.Contains("healer");
        public bool CanTravel => CanTravelTo(AtLanding ? Place.Reeds : Place.Landing);
        /// <summary>Every trip starts or ends at the landing, and nobody rows while a man with a sabre holds it.</summary>
        public bool CanTravelTo(Place to) => Search != null && to != Place && to < Place.Crossing && !OnRiver && !InWilds && PlayerAlive && IsSafePoint && Duelist != DuelistState.Idle
            && (to == Place.Landing || AtLanding && (to == Place.Temple ? KnowsTemple : HasStrip && KnowsWhereToLook || KnowsVein));

        public Villager PersonOf(string id) => id == SisterId ? SisterBody : Villagers.Find(v => v.Def.Id == id) ?? TempleFolk.Find(v => v.Def.Id == id) ?? WildFolk.Find(v => v.Def.Id == id);

        public void Settle(FolkCatalog folk)
        {
            Settle(folk.Villagers);
            Search = folk.Search;
            SisterBody = new Villager(Search.Sister) { Position = Search.Spots[0] };
            SettlePaths(folk.Paths);
            Opening = folk.Opening;
            Way = folk.Way;
            SettleWilds(folk.Wilds);
            Arts = folk.Arts;
            SettleItems(folk.Goods);
            Seclusion = folk.Seclusion;
        }

        public static bool Remembers(List<NpcMemory> memories, string kind) => memories.Exists(m => m.Kind == kind);

        void Remember(List<NpcMemory> memories, string owner, string kind, string source, string subject, string about = DuelistId)
        {
            if (!Remembers(memories, kind))
                memories.Add(new NpcMemory { Id = "memory." + owner + "." + (memories.Count + 1), Kind = kind, SubjectId = subject, ObjectId = about, Source = source, TimeMs = TimeMs, Position = PlayerPos });
        }

        // ---- what talking changes ----

        public void AcceptSearch() { if (Search != null && Duelist == DuelistState.Peace && Sister != SisterState.Gone) HasStrip = true; }
        public void TakeStrip() { if (CanTakeStrip) HasStrip = true; }
        public void HearClue(string trade)
        {
            if (!HasStrip) return;
            Clues.Add(trade);
            if (trade == "herbalist") KnowsTemple = true; // he calls it by its proper name
        }

        /// <summary>asked_home, promised_silence, must_tell while her brother lives; confessed or lied_death once he does not.</summary>
        public void TellSister(string kind)
        {
            if (Sister != SisterState.Met) return;
            Remember(SisterBody.Memories, SisterId, kind, "told", PlayerId);
            // She only gets into a boat with someone who called her with the lamp, not with someone who ran her down.
            if (kind == "lied_death" || kind == "asked_home" && Remembers(SisterBody.Memories, "came_to_lamp")) Sister = SisterState.Following;
            else if (kind == "confessed") Sister = SisterState.Leaving;
        }

        /// <summary>told_not_found or told_truth.</summary>
        public void TellDuelist(string kind) { if (Duelist == DuelistState.Peace) Remember(DuelistMemories, DuelistId, kind, "told", PlayerId); }

        /// <summary>Luc Nghi's boat: back to the landing, or from there to the reeds.</summary>
        public void Travel() => TravelTo(AtLanding ? Place.Reeds : Place.Landing);

        public int FareTo(Place to) => AtLanding && to != Place.Landing ? Fare : 0;

        public void TravelTo(Place to, bool byBoat = true)
        {
            if (!CanTravelTo(to)) return;
            if (byBoat && Coins < FareTo(to)) return;
            if (byBoat) Coins -= FareTo(to);
            if (byBoat && DetourDays > 0) PassDays(DetourDays);
            Place = to;
            Flew = false;
            Waves.Clear();
            ClearArts();
            PlayerPos = Resolve(Tuning.FerrymanSpot + new Vec2(0.5f, -1), Tuning.PlayerRadius);
            PlayerFacing = new Vec2(0, -1);
            PlayerMoving = false;
            buffered = Command.None;
            if (!AtLanding) return;
            if (Sister == SisterState.Leaving) Sister = SisterState.Gone;
            else if (Sister == SisterState.Coming || Sister == SisterState.Fleeing) { Sister = SisterState.Hiding; SisterBody.Position = Search.Spots[SisterSpot]; }
            else if (Sister == SisterState.Following)
            {
                Sister = SisterState.Home;
                SisterBody.Position = SisterBody.Def.Work;
                Remember(FerrymanMemories, FerrymanId, "saw_return", "saw", SisterId);
                if (DuelistAlive) Remember(DuelistMemories, DuelistId, "saw_return", "saw", SisterId);
                else AskAround();
            }
        }

        /// <summary>A lie about a death lasts until she meets somebody who saw it. Those who only heard cannot name anyone.</summary>
        void AskAround()
        {
            void Ask(string id, List<NpcMemory> theirs)
            {
                if (theirs.Exists(m => (m.Kind == "saw_kill" || m.Kind == "saw_struck_unready") && m.SubjectId == PlayerId)) Remember(SisterBody.Memories, SisterId, "found_out", "told." + id, PlayerId);
            }
            Ask(FerrymanId, FerrymanMemories);
            foreach (Villager v in Villagers) Ask(v.Def.Id, v.Memories);
        }

        // ---- in the reeds ----

        void TickSister()
        {
            if (Search == null) return;
            if (AtLanding) { if (Sister == SisterState.Home) TickVillager(SisterBody); return; }
            if (Place != Place.Reeds || InTrial) return;
            Villager she = SisterBody;
            Vec2 toPlayer = PlayerPos - she.Position;
            she.Moving = false;
            switch (Sister)
            {
                case SisterState.Hiding:
                    if (!HasStrip) break; // to someone who is not looking for her she is only wind in the reeds
                    if (Action == PlayerAction.RaiseLamp) break; // a light held still is not a threat
                    bool drawn = Sword != SwordLeg.None || Action != PlayerAction.None && Action != PlayerAction.Dash;
                    if (SisterFlights < Search.MaxFlights) { if (toPlayer.Length <= (drawn ? Search.CallRange : AlarmRange)) Flee(); }
                    else if (toPlayer.Length <= AlarmRange) Meet("was_chased"); // nowhere left to run
                    break;
                case SisterState.Fleeing:
                    Vec2 to = Search.Spots[SisterSpot] - she.Position;
                    float step = Search.FleeSpeed * Dt;
                    she.Moving = to.Length > step;
                    if (she.Moving) { she.Facing = to.NormalizedOr(she.Facing); she.Position += she.Facing * step; }
                    else { she.Position += to; Sister = SisterState.Hiding; }
                    break;
                case SisterState.Coming:
                    if (toPlayer.Length <= Tuning.TalkRange * 0.8f) { Meet("came_to_lamp"); break; }
                    she.Moving = true;
                    Vec2 facing = she.Facing;
                    she.Position = StepTowards(she.Position, PlayerPos, she.Def.Speed * Dt, Tuning.PlayerRadius, ref facing);
                    she.Facing = facing;
                    break;
                default:
                    she.Facing = toPlayer.NormalizedOr(she.Facing);
                    break;
            }
        }

        void Flee()
        {
            int best = SisterSpot;
            float score = float.MinValue;
            for (int i = 0; i < Search.Spots.Count; i++)
            {
                if (i == SisterSpot) continue;
                float s = Vec2.Distance(Search.Spots[i], PlayerPos);
                if (Geometry.DistancePointSegment(PlayerPos, SisterBody.Position, Search.Spots[i]) < 1) s -= 100; // not through the player's arms
                if (s > score) { score = s; best = i; }
            }
            SisterSpot = best;
            SisterFlights++;
            Sister = SisterState.Fleeing;
            Emit(EventKind.SisterFled, SisterBody.Position);
        }

        void Meet(string how)
        {
            Sister = SisterState.Met;
            KnowsTemple = true;
            Remember(SisterBody.Memories, SisterId, how, "saw", PlayerId);
            Emit(EventKind.SisterMet, SisterBody.Position, 0, how);
        }

        /// <summary>The strip says who sent the light. Too far away, only the reeds answer, and tell the direction.</summary>
        void LampRaised()
        {
            Emit(EventKind.LampRaised, PlayerPos);
            if (Sister != SisterState.Hiding && Sister != SisterState.Fleeing) return;
            Vec2 d = SisterBody.Position - PlayerPos;
            if (d.Length <= Search.CallRange) { Sister = SisterState.Coming; Emit(EventKind.SisterAnswered, SisterBody.Position); return; }
            Emit(EventKind.ReedsStirred, SisterBody.Position, 0, DirectionTo(SisterBody.Position));
        }
    }
}
