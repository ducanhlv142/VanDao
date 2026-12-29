using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Where the player comes from: a reason to be here and one person at the landing tied to it. Everybody starts with the same means.</summary>
    public sealed class OriginDef
    {
        public string Id, KinId, LenderId;
        public Vec2 Start;
        /// <summary>What saying yes to that person costs, and what they hand over for it.</summary>
        public int YesCoins, YesHp, YesGain;
    }

    /// <summary>The night boat to Ben Tro and the people who could be sitting in it.</summary>
    public sealed class OpeningDef
    {
        public readonly List<OriginDef> Origins = new List<OriginDef>();
        public Vec2 DeckMin, DeckMax, Start, Ferryman, Bundle, Mark, Seat, Lantern, Bow;
        /// <summary>What stands on the deck, and the places where something can pull itself over the side.</summary>
        public readonly List<Column> DeckSolid = new List<Column>();
        public readonly List<Vec2> Climbs = new List<Vec2>();
        /// <summary>The one that comes first and is slow, and the one that comes when there is no light.</summary>
        public FoeDef Climber, DarkClimber;
        public float Reach;
        public int AskAfterMs, GripAfterMs, EchoAfterMs, ClimbAfterMs, CalmMinMs, CalmMs, RedPassMs, LandAfterMs, SavedHp, HiddenCoins, LampYears;
        public DockDef Dock;
        public PastDef Past;

        public OriginDef Origin(string id) => Origins.Find(o => o.Id == id);

        public static OpeningDef Parse(JsonObject o, CombatTuning tuning, Predicate<string> livesHere, Predicate<string> isNamed)
        {
            var d = new OpeningDef();
            Vec2 Spot(JsonObject from, string key)
            {
                JsonObject p = from.Object(key);
                var v = new Vec2(p.Float("x", 0.3f, tuning.Width - 0.3f), p.Float("y", 0.3f, tuning.WaterEdgeY - 0.3f));
                p.Done();
                return v;
            }
            int Ticks(string key) { int ms = o.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(o.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            Column Solid(object raw, string where)
            {
                var p = new JsonObject(raw, where);
                var c = new Column { Position = new Vec2(p.Float("x", 0.3f, 99), p.Float("y", 0, tuning.WaterEdgeY)), Radius = p.Float("radius", 0.2f, 3) };
                p.Done();
                return c;
            }
            d.DeckMin = Spot(o, "deckMin"); d.DeckMax = Spot(o, "deckMax");
            Vec2 OnDeck(string key)
            {
                Vec2 v = Spot(o, key);
                return v.X >= d.DeckMin.X && v.X <= d.DeckMax.X && v.Y >= d.DeckMin.Y && v.Y <= d.DeckMax.Y ? v : throw new DataException(o.Where + "." + key + ": is in the water");
            }
            foreach (object raw in o.List("deckSolid")) d.DeckSolid.Add(Solid(raw, o.Where + ".deckSolid[" + d.DeckSolid.Count + "]"));
            foreach (object raw in o.List("climbs")) { var p = new JsonObject(raw, o.Where + ".climbs[" + d.Climbs.Count + "]"); d.Climbs.Add(new Vec2(p.Float("x", d.DeckMin.X, d.DeckMax.X), p.Float("y", d.DeckMin.Y, d.DeckMax.Y))); p.Done(); }
            if (d.Climbs.Count == 0) throw new DataException(o.Where + ".climbs: nowhere to come aboard");
            FoeDef Drowned(string key) { JsonObject f = o.Object(key); FoeDef x = FoeDef.Read(f); f.Done(); return x; }
            d.Climber = Drowned("climber"); d.DarkClimber = Drowned("darkClimber");
            d.Start = OnDeck("start"); d.Ferryman = OnDeck("ferryman"); d.Bundle = OnDeck("bundle"); d.Mark = OnDeck("mark"); d.Seat = OnDeck("seat"); d.Lantern = OnDeck("lantern"); d.Bow = OnDeck("bow");
            d.Reach = o.Float("reach", 0.3f, 3);
            d.AskAfterMs = Ticks("askAfterMs"); d.GripAfterMs = Ticks("gripAfterMs"); d.EchoAfterMs = Ticks("echoAfterMs"); d.ClimbAfterMs = Ticks("climbAfterMs"); d.CalmMinMs = Ticks("calmMinMs"); d.CalmMs = Ticks("calmMs"); d.RedPassMs = Ticks("redPassMs"); d.LandAfterMs = Ticks("landAfterMs");
            d.SavedHp = o.Int("savedHp", 1, tuning.PlayerMaxHp);
            d.Dock = DockDef.Parse(o.Object("dock"), tuning, Solid, livesHere);
            d.Past = PastDef.Parse(o.Object("past"));
            d.HiddenCoins = o.Int("hiddenCoins", 0, 1000); d.LampYears = o.Int("lampYears", 0, 1000);
            int n = 0;
            foreach (object raw in o.List("origins"))
            {
                var p = new JsonObject(raw, o.Where + ".origins[" + n++ + "]");
                var x = new OriginDef
                {
                    Id = p.String("id"), KinId = p.String("kinId"), LenderId = p.String("lenderId"), Start = d.Dock.Point(p, "start"),
                    YesCoins = p.Int("yesCoins", 0, 1000), YesHp = p.Int("yesHp", 0, tuning.PlayerMaxHp - 1), YesGain = p.Int("yesGain", 0, 1000)
                };
                p.Done();
                if (d.Origin(x.Id) != null) throw new DataException(p.Where + ".id: duplicate " + x.Id);
                if (!livesHere(x.KinId)) throw new DataException(p.Where + ".kinId: nobody at the landing is " + x.KinId);
                if (!isNamed(x.LenderId)) throw new DataException(p.Where + ".lenderId: " + x.LenderId + " has no name");
                if (Vec2.Distance(x.Start, tuning.DuelistSpawn) <= tuning.DuelistSight || x.Start.X <= d.Dock.LineX) throw new DataException(p.Where + ".start: in plain sight of the duelist");
                d.Origins.Add(x);
            }
            if (d.Origins.Count == 0) throw new DataException(o.Where + ".origins: nobody to be");
            o.Done();
            return d;
        }
    }

    /// <summary>Things on the boat a hand can reach.</summary>
    public enum RiverThing { None, Bundle, Mark, Seat, Lantern, Shore }

    /// <summary>The crossing, one thing after another. Dark only comes to a boat that hid its light.</summary>
    public enum RiverBeat { Boarding, Drifting, Gripped, Climbed, Calm, Red, Dark, Near }

    /// <summary>The crossing at night, who the player is, and the lamp somebody paid for thirty years ago.</summary>
    public sealed partial class World
    {
        /// <summary>Null in a bare fight.</summary>
        public OpeningDef Opening { get; private set; }
        /// <summary>Null for a world saved before anybody asked.</summary>
        public OriginDef Origin { get; private set; }

        public bool OnRiver => Place == Place.Crossing;
        public Vec2 FerrymanAt => OnRiver ? Opening.Ferryman : Tuning.FerrymanSpot;

        public bool LanternCovered { get; private set; }
        long redFromMs = -1, beatMs;
        /// <summary>What the river is doing. It never waits for a clock while the player has nothing to do.</summary>
        public RiverBeat Beat { get; private set; }
        public long BeatElapsedMs => TimeMs - beatMs;
        /// <summary>Hands under the hull: nothing on the banks moves.</summary>
        public bool BoatHeld => OnRiver && (Beat == RiverBeat.Gripped || Beat == RiverBeat.Climbed || Beat == RiverBeat.Dark && ShadeHere);
        readonly HashSet<RiverThing> looked = new HashSet<RiverThing>();
        bool asked;
        static readonly string[] RiverFlags = { "red_hid", "red_saw", "saw_mark", "asked_mark", "river_saved" };
        /// <summary>How far the red boat is on its way past, 0..1. Below 0 it is not in sight yet, from 1 on it is gone.</summary>
        public float RedBoat => redFromMs < 0 || TimeMs < redFromMs ? -1 : (TimeMs - redFromMs) / (float)Opening.RedPassMs;
        public bool RedInSight => OnRiver && RedBoat >= 0 && RedBoat < 1;
        public bool CanLand => OnRiver && Beat == RiverBeat.Near && BeatElapsedMs >= Opening.LandAfterMs;

        internal void Embark()
        {
            Place = Place.Crossing;
            PlayerPos = Opening.Start;
            PlayerFacing = new Vec2(1, 0);
        }

        internal void BecomeOrigin(string id)
        {
            if (Origin != null || Opening == null) return;
            Origin = Opening.Origin(id) ?? throw new ArgumentException("no origin " + id);
            if (OnRiver) SetBeat(RiverBeat.Drifting);
        }

        void SetBeat(RiverBeat b) { Beat = b; beatMs = TimeMs; }
        /// <summary>Words said out loud, while everything goes on.</summary>
        void SheSays(string key) => Emit(EventKind.FerrymanSpoke, FerrymanAt, 0, "bark.river." + key);

        /// <summary>What a save already counted is not counted again.</summary>
        internal void RestoreOrigin(string id) => Origin = Opening?.Origin(id) ?? throw new DataException("save.origin: nobody comes from " + id);

        /// <summary>For someone who will not say: the river decides, and the same moment always decides the same.</summary>
        internal string OriginByChance() => Opening.Origins[new StableRandom(Seed, "origin", TimeMs.ToString(System.Globalization.CultureInfo.InvariantCulture)).Next(Opening.Origins.Count)].Id;

        public RiverThing ThingInReach
        {
            get
            {
                if (!OnRiver || !PlayerAlive || !IsSafePoint) return RiverThing.None;
                RiverThing what = RiverThing.None;
                float best = Opening.Reach;
                void Try(RiverThing t, Vec2 at) { float d = Vec2.Distance(PlayerPos, at); if (d <= best) { best = d; what = t; } }
                Try(RiverThing.Bundle, Opening.Bundle);
                Try(RiverThing.Mark, Opening.Mark);
                Try(RiverThing.Seat, Opening.Seat);
                if (RedInSight || LanternCovered) Try(RiverThing.Lantern, Opening.Lantern);
                if (CanLand) Try(RiverThing.Shore, Opening.Bow);
                return what;
            }
        }

        public void CoverLantern() { if (ThingInReach == RiverThing.Lantern) LanternCovered = !LanternCovered; }

        internal void LookedAt(RiverThing what) { if (Origin != null) looked.Add(what); }

        void TickRiver()
        {
            if (!OnRiver) return;
            switch (Beat)
            {
                case RiverBeat.Boarding:
                    if (asked || TimeMs < Opening.AskAfterMs) break;
                    asked = true;
                    Emit(EventKind.FerrymanAsks, FerrymanAt);
                    break;
                case RiverBeat.Drifting when BeatElapsedMs >= Opening.GripAfterMs:
                    SetBeat(RiverBeat.Gripped);
                    Emit(EventKind.BoatSeized, PlayerPos);
                    SheSays("grip");
                    break;
                case RiverBeat.Gripped when BeatElapsedMs == Opening.EchoAfterMs:
                    Emit(EventKind.Murmured, new Vec2(PlayerPos.X, Opening.DeckMin.Y - 1.6f), 0, "bark.river.echo." + Origin.Id); // their own words, in their own voice
                    break;
                case RiverBeat.Gripped when BeatElapsedMs >= Opening.ClimbAfterMs:
                    SetBeat(RiverBeat.Climbed);
                    ClimbAboard(Opening.Climber);
                    break;
                case RiverBeat.Calm when BeatElapsedMs >= Opening.CalmMs || looked.Count >= 2 && BeatElapsedMs >= Opening.CalmMinMs:
                    SetBeat(RiverBeat.Red);
                    redFromMs = TimeMs;
                    Emit(EventKind.RedBoatCame, PlayerPos);
                    break;
                case RiverBeat.Red when TimeMs == redFromMs + Opening.RedPassMs / 2 / TickMs * TickMs:
                    MeetRedBoat(LanternCovered);
                    if (!LanternCovered) { SheSays("let_go"); break; }
                    // Nobody rows past a boat without a light, and nobody under it is afraid of one.
                    SetBeat(RiverBeat.Dark);
                    SheSays("dark");
                    ClimbAboard(Opening.DarkClimber);
                    break;
                case RiverBeat.Red when RedBoat >= 1:
                case RiverBeat.Dark when RedBoat >= 1 && !ShadeHere:
                    LanternCovered = false;
                    SetBeat(RiverBeat.Near);
                    Emit(EventKind.RedBoatGone, PlayerPos, 0, Heard.Contains("red_hid") ? "red_hid" : "red_saw");
                    break;
                case RiverBeat.Near when BeatElapsedMs == Opening.LandAfterMs:
                    SheSays("near");
                    break;
            }
        }

        /// <summary>Over the side that is a few steps away from the player, never next to them.</summary>
        void ClimbAboard(FoeDef who)
        {
            Vec2 at = Opening.Climbs[0];
            foreach (Vec2 c in Opening.Climbs) if (Math.Abs(Vec2.Distance(c, PlayerPos) - 4) < Math.Abs(Vec2.Distance(at, PlayerPos) - 4)) at = c;
            beast = who;
            ShadeHp = who.Hp;
            ShadePos = Resolve(at, Tuning.DuelistRadius);
            ShadeFacing = (PlayerPos - ShadePos).NormalizedOr(new Vec2(-1, 0));
            TrialHits = Charge = 0;
            SetShade(ShadePhase.Recover); // still getting up
            Emit(EventKind.ShadeCame, ShadePos, 0, "beast." + who.Id);
        }

        void ClimberDown()
        {
            Hunted = false;
            beast = null;
            Charge = 0;
            if (Beat != RiverBeat.Climbed) return;
            SetBeat(RiverBeat.Calm);
            SheSays("seat");
        }

        /// <summary>Nobody drowns on this crossing. Somebody the player cannot see stands up first.</summary>
        void RiverDown()
        {
            Vec2 at = ShadePos;
            EndTrial();
            Heard.Add("river_saved");
            PlayerHp = Opening.SavedHp;
            Emit(EventKind.RiverSaved, at);
            ClimberDown();
        }

        /// <summary>Hidden, Luc Nghi gives the fare back. Seen, something is thrown across.</summary>
        internal void MeetRedBoat(bool hidden)
        {
            if (Heard.Contains("red_hid") || Heard.Contains("red_saw")) return;
            Heard.Add(hidden ? "red_hid" : "red_saw");
            if (hidden) Coins += Opening.HiddenCoins;
        }

        /// <summary>From the boat, or straight here on a retry: the afternoon after the crossing.</summary>
        internal void Arrive()
        {
            Place = Place.Landing;
            PlayerHp = MaxHp; // a night's sleep lies between
            QiMilli = MaxQi * 1000;
            Wounds.Clear();
            LanternCovered = false;
            if (Origin != null) PlayerPos = Origin.Start;
            PlayerFacing = new Vec2(-1, 0);
            DuelistFacing = new Vec2(1, 0);
            PlayerMoving = false;
            buffered = Command.None;
        }

        internal void RememberRiver(World from)
        {
            if (from.Heard.Contains("red_hid") || from.Heard.Contains("red_saw")) MeetRedBoat(from.Heard.Contains("red_hid"));
            foreach (string f in RiverFlags) if (from.Heard.Contains(f)) Heard.Add(f);
        }

        // ---- the person at the landing who is tied to where the player comes from ----

        public bool KinPending => Origin != null && !IsHeir(Origin.KinId) && !Heard.Contains("kin_yes") && !Heard.Contains("kin_no");
        public bool CanSayYes => KinPending && Coins >= Origin.YesCoins && PlayerHp > Origin.YesHp;

        public void AnswerKin(bool yes)
        {
            if (!KinPending || yes && !CanSayYes) return;
            Heard.Add(yes ? "kin_yes" : "kin_no");
            if (yes)
            {
                Coins += Origin.YesGain - Origin.YesCoins;
                PlayerHp -= Origin.YesHp;
            }
            List<NpcMemory> theirs = PersonOf(Origin.KinId).Memories;
            Remember(theirs, Origin.KinId, yes ? "kin_yes" : "kin_no", "saw", PlayerId, PlayerId);
        }

        /// <summary>Told at once to someone who said yes; to the other, only once there is a lamp to ask about.</summary>
        public bool CanHearOfLender => Origin != null && !IsHeir(Origin.KinId) && !KinPending && !Heard.Contains("lender") && (Heard.Contains("kin_yes") || Heard.Contains("nameless_lamp"));

        // ---- the lamp without a name ----

        public bool CanNameLamp => Free && Origin != null && Heard.Contains("lamp_paid") && !Heard.Contains("lamp_named");
        public bool CanNameLender => CanNameLamp && Heard.Contains("lender");
        /// <summary>Somebody keeps watch while the player sits, so the qi does not turn.</summary>
        public bool Watched => (Heard.Contains("named_lender") || PastEnd(PastAnswered) || PastEnd(PastKept)) && !PastEnd(PastGiven);

        /// <summary>The lender's name keeps them near. The player's own takes back what is left in the lamp.</summary>
        public void NameLamp(bool lender)
        {
            if (lender ? !CanNameLender : !CanNameLamp) return;
            Heard.Add("lamp_named");
            Heard.Add(lender ? "named_lender" : "named_self");
            if (!lender) Years += Opening.LampYears;
            TempleRemembers(lender ? "named_lender" : "named_self");
        }
    }

    /// <summary>What is said on the boat and about it afterwards.</summary>
    public sealed partial class GameFlow
    {
        bool storyMode;
        string narration = "";

        /// <summary>A new life begins on the boat. Without this call a session starts at the landing with nobody asking who you are.</summary>
        public void BeginStory()
        {
            storyMode = true;
            GameScreen before = Screen;
            FreshWorld();
            GameSession s = NewSession(Session.Appearance, Bar, PlayerName);
            s.World.Embark();
            Replace(s);
            if (before == GameScreen.Help) Screen = before;
        }

        /// <summary>The same person on the same afternoon.</summary>
        void CarryOver(World from, World to)
        {
            if (from.Origin == null) return;
            to.BecomeOrigin(from.Origin.Id);
            to.RememberRiver(from);
            to.Arrive();
        }

        /// <summary>Something seen rather than said. Same board as a talk, nobody in the frame.</summary>
        void Narrate(string titleKey, string key)
        {
            narration = T(titleKey);
            TalkingTo = null;
            topic = null;
            TalkLine = Speak(T(key), null);
            TalkOptions = new TalkOption[0];
            Open(GameScreen.Talk);
        }

        static string ThingKey(RiverThing t) => t.ToString().ToLowerInvariant();

        void TouchRiver()
        {
            World w = World;
            w.LookedAt(w.ThingInReach);
            switch (w.ThingInReach)
            {
                case RiverThing.Bundle: Narrate("ui.river.bundle", "ui.river.bundle." + (w.Origin?.Id ?? "none")); break;
                case RiverThing.Mark: w.Heard.Add("saw_mark"); Narrate("ui.river.mark", "ui.river.mark.text"); break;
                case RiverThing.Seat: Narrate("ui.river.seat", "ui.river.seat.text"); break;
                case RiverThing.Lantern: w.CoverLantern(); Say(w.LanternCovered ? "ui.river.covered" : "ui.river.uncovered", 3); break;
                case RiverThing.Shore: w.Arrive(); Narrate("region.ben_tro", "ui.river.arrive." + w.Origin.Id); break;
            }
        }

        string RiverPrompt
        {
            get
            {
                RiverThing t = World.ThingInReach;
                return t == RiverThing.None ? null : T("ui.prompt.river." + (t == RiverThing.Lantern && World.LanternCovered ? "uncover" : ThingKey(t)));
            }
        }

        void SayFromRiver(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.FerrymanAsks: if (Screen == GameScreen.Play && World.Origin == null) TalkTo(VanDao.Core.World.FerrymanId); break;
                case EventKind.BoatSeized: Say("ui.river.seized", 4); break;
                case EventKind.RiverSaved: Say(e.Tag == "" ? "ui.river.saved" : "ui.past.stood." + e.Tag, 8); break;
                case EventKind.RedBoatCame: Say("ui.river.red_came", 6); break;
                case EventKind.RedBoatGone: Say("ui.river." + e.Tag, 7); break;
                case EventKind.LampGutters: Say("ui.dock.gutters", 3); break;
                case EventKind.DuelistLeftForLamp: if (World.LampBlownOut) Say("ui.dock.turned", 6); break;
            }
        }

        /// <summary>What the player's own story asks for next, or null.</summary>
        string StoryLine
        {
            get
            {
                World w = World;
                if (w.OnRiver) return T(w.Origin == null ? "ui.story.tell" : w.RedInSight ? "ui.story.red" : w.CanLand ? "ui.story.land" : w.BoatHeld ? "ui.story.held" : "ui.story.wait");
                if (!w.PlayerAlive) return null;
                if (DockLine is string dock) return dock;
                if (w.Origin == null) return WildTodo ?? (w.Opening != null && w.KnowsPlain ? T("ui.story.recall") : null);
                string outside = w.KnowsPlain || w.Plain == null ? null : T("ui.story.outside");
                if (w.KinPending) return T("ui.story.kin." + w.Origin.Id) + (outside == null ? "" : "\n" + outside);
                if (w.CanNameLamp) return T(w.Heard.Contains("lender") || w.IsHeir(w.Origin.KinId) ? "ui.story.lamp" : "ui.story.lender");
                // Their own story stays in sight while other people's go on.
                string mine = GraveLine ?? PastLine, others = WildTodo ?? outside;
                return mine == null || others == null ? mine ?? others : mine + "\n" + others;
            }
        }

        string RiverLine() => T(World.Origin == null ? "talk.river.who" : World.Beat == RiverBeat.Calm ? "talk.river.calm" : World.RedInSight ? "talk.river.red" : World.CanLand ? SheKnowsMe ? "talk.river.near.name" : "talk.river.near" : "talk.river.quiet");

        /// <summary>The first words of someone who has been waiting for the player, unless they have seen something that matters more.</summary>
        string KinLine(string id) => World.KinPending && World.Origin.KinId == id && !World.PersonOf(id).Memories.Exists(m => Array.IndexOf(TalkLines.Kinds, m.Kind) >= 0) ? T("talk.kin." + World.Origin.Id + ".meet") : null;

        bool InStoryTopic => topic == "kin" || topic == "recall" || topic == "wick" || topic == "hold" || InHold;

        void StoryOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Opening == null) return;
            void Do(string key, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = Speak(T(key), null), Pick = () => SetLine(act(), next) }); }
            void TellName() { if (PlayerName != null && !SheKnowsMe) Do("talk.ask.my_name", () => { Introduce(id); return T("talk.luc_nghi.my_name"); }); }
            string Become(string origin) { w.BecomeOrigin(origin); return T((w.OnRiver ? "talk.river.told." : "talk.luc_nghi.recall.") + origin); }
            if (id == VanDao.Core.World.DuelistId) { HoldOptions(Do); return; }
            void Origins() { foreach (OriginDef o in w.Opening.Origins) Do("talk.ask.origin." + o.Id, () => Become(o.Id)); }

            if (id == VanDao.Core.World.FerrymanId)
            {
                if (topic == "recall") { Origins(); return; }
                if (w.OnRiver)
                {
                    if (w.Origin == null) { Origins(); Do("talk.ask.origin.silent", () => T("talk.river.told.silent") + " " + Become(w.OriginByChance())); }
                    else if (w.Heard.Contains("saw_mark") && !w.Heard.Contains("asked_mark")) Do("talk.ask.mark", () => { w.Hear("asked_mark"); return T("talk.river.mark"); });
                    if (w.Origin != null) TellName();
                    return;
                }
                if (!w.AtLanding) return;
                TellName();
                if (w.Origin == null) Do("talk.ask.recall", () => T("talk.luc_nghi.recall"), "recall");
                if (w.Heard.Contains("red_saw") && !w.KnowsTemple) Do("talk.ask.red_paper", () => { w.LearnOfTemple(); return T("talk.luc_nghi.red_paper"); });
                if (w.Heard.Contains("lamp_named") && !w.PastEnded && !w.Heard.Contains("boat_now"))
                    Do("talk.ask.boat_now", () => { w.Hear("boat_now"); return T(w.Watched ? "talk.luc_nghi.boat_two." + w.Origin.Id : "talk.luc_nghi.boat_one"); });
                return;
            }
            if (w.Paths == null || w.Origin == null) return;
            if (id == w.Origin.KinId)
            {
                string key = "talk.kin." + w.Origin.Id;
                if (topic == "kin")
                {
                    if (w.CanSayYes) Do(key + ".say_yes", () => { w.AnswerKin(true); return T(key + ".yes"); });
                    Do(key + ".say_no", () => { w.AnswerKin(false); return T(key + ".no"); });
                    return;
                }
                if (w.KinPending) Do(key + ".open", () => T(key + ".ask"), "kin");
                if (w.CanHearOfLender) Do("talk.ask.lender." + w.Origin.Id, () => { w.Hear("lender"); return T(key + ".lender"); });
            }
            if (id == w.Paths.NoviceId && w.Heard.Contains("red_hid") && !w.Heard.Contains("red_talk")) Do("talk.ask.red_boat", () => { w.Hear("red_talk"); return T("talk.novice.red_boat"); });
            if (id == w.Paths.AbbotId)
            {
                if (topic == "wick")
                {
                    if (w.CanNameLender) Do("talk.ask.name_lender", () => { w.NameLamp(true); return T("talk.abbot.named_lender"); });
                    Do("talk.ask.name_self", () => { w.NameLamp(false); Introduce(id); return Fill(T(PlayerName == null ? "talk.abbot.named_self" : "talk.abbot.named_self.name"), w.Years); });
                    Do("talk.ask.name_later", () => T("talk.abbot.name_later"));
                }
                else if (topic == "talk" && w.CanNameLamp) Do("talk.ask.wick", () => T(w.CanNameLender ? "talk.abbot.wick" : "talk.abbot.wick_unknown"), "wick");
            }
        }
    }
}
