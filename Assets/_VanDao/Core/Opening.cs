using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Where the player comes from. Each one opens something, costs something, and has one person at the landing tied to it.</summary>
    public sealed class OriginDef
    {
        public string Id, KinId, LenderId;
        public Vec2 Start;
        public int Coins, Years, Pages, RoomPercent, VeinPercent;
        public bool KnowsVein;
        /// <summary>What saying yes to that person costs, and what they hand over for it.</summary>
        public int YesCoins, YesHp, YesGain;
    }

    /// <summary>The night boat to Ben Tro and the people who could be sitting in it.</summary>
    public sealed class OpeningDef
    {
        public readonly List<OriginDef> Origins = new List<OriginDef>();
        public Vec2 DeckMin, DeckMax, Start, Ferryman, Bundle, Mark, Seat, Lantern, Bow;
        public float Reach;
        public int RedAfterMs, RedPassMs, HiddenCoins, LampYears;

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
            d.DeckMin = Spot(o, "deckMin"); d.DeckMax = Spot(o, "deckMax");
            Vec2 OnDeck(string key)
            {
                Vec2 v = Spot(o, key);
                return v.X >= d.DeckMin.X && v.X <= d.DeckMax.X && v.Y >= d.DeckMin.Y && v.Y <= d.DeckMax.Y ? v : throw new DataException(o.Where + "." + key + ": is in the water");
            }
            d.Start = OnDeck("start"); d.Ferryman = OnDeck("ferryman"); d.Bundle = OnDeck("bundle"); d.Mark = OnDeck("mark"); d.Seat = OnDeck("seat"); d.Lantern = OnDeck("lantern"); d.Bow = OnDeck("bow");
            d.Reach = o.Float("reach", 0.3f, 3);
            d.RedAfterMs = Ticks("redAfterMs"); d.RedPassMs = Ticks("redPassMs");
            d.HiddenCoins = o.Int("hiddenCoins", 0, 1000); d.LampYears = o.Int("lampYears", 0, 1000);
            int n = 0;
            foreach (object raw in o.List("origins"))
            {
                var p = new JsonObject(raw, o.Where + ".origins[" + n++ + "]");
                var x = new OriginDef
                {
                    Id = p.String("id"), KinId = p.String("kinId"), LenderId = p.String("lenderId"), Start = Spot(p, "start"),
                    Coins = p.Int("coins", -1000, 1000), Years = p.Int("years", -1000, 1000), Pages = p.Int("pages", 0, World.FullPages), KnowsVein = p.Bool("knowsVein"),
                    RoomPercent = p.Int("roomPercent", 1, 1000), VeinPercent = p.Int("veinPercent", 1, 1000),
                    YesCoins = p.Int("yesCoins", 0, 1000), YesHp = p.Int("yesHp", 0, tuning.PlayerMaxHp - 1), YesGain = p.Int("yesGain", 0, 1000)
                };
                p.Done();
                if (d.Origin(x.Id) != null) throw new DataException(p.Where + ".id: duplicate " + x.Id);
                if (!livesHere(x.KinId)) throw new DataException(p.Where + ".kinId: nobody at the landing is " + x.KinId);
                if (!isNamed(x.LenderId)) throw new DataException(p.Where + ".lenderId: " + x.LenderId + " has no name");
                if (Vec2.Distance(x.Start, tuning.DuelistSpawn) <= tuning.DuelistSight) throw new DataException(p.Where + ".start: in plain sight of the duelist");
                d.Origins.Add(x);
            }
            if (d.Origins.Count == 0) throw new DataException(o.Where + ".origins: nobody to be");
            o.Done();
            return d;
        }
    }

    /// <summary>Things on the boat a hand can reach.</summary>
    public enum RiverThing { None, Bundle, Mark, Seat, Lantern, Shore }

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
        long redFromMs = -1;
        /// <summary>How far the red boat is on its way past, 0..1. Below 0 it is not in sight yet, from 1 on it is gone.</summary>
        public float RedBoat => redFromMs < 0 || TimeMs < redFromMs ? -1 : (TimeMs - redFromMs) / (float)Opening.RedPassMs;
        public bool RedInSight => OnRiver && RedBoat >= 0 && RedBoat < 1;
        public bool CanLand => OnRiver && RedBoat >= 1;

        internal void Embark()
        {
            Place = Place.Crossing;
            PlayerPos = Opening.Start;
            PlayerFacing = new Vec2(1, 0);
        }

        /// <summary>Always on top of what the world gives everybody, so it does not matter when the player tells it.</summary>
        internal void BecomeOrigin(string id)
        {
            if (Origin != null || Opening == null) return;
            Origin = Opening.Origin(id) ?? throw new ArgumentException("no origin " + id);
            Coins = Math.Max(0, Coins + Origin.Coins);
            Years = Math.Max(1, Years + Origin.Years);
            Pages = Math.Min(FullPages, Pages + Origin.Pages);
            KnowsVein |= Origin.KnowsVein;
            if (OnRiver) redFromMs = TimeMs + Opening.RedAfterMs;
        }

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
                if (RedInSight) Try(RiverThing.Lantern, Opening.Lantern);
                if (CanLand) Try(RiverThing.Shore, Opening.Bow);
                return what;
            }
        }

        public void CoverLantern() { if (ThingInReach == RiverThing.Lantern) LanternCovered = !LanternCovered; }

        void TickRiver()
        {
            if (!OnRiver || redFromMs < 0) return;
            if (TimeMs == redFromMs) Emit(EventKind.RedBoatCame, PlayerPos);
            if (TimeMs == redFromMs + Opening.RedPassMs / 2 / TickMs * TickMs) MeetRedBoat(LanternCovered);
            if (TimeMs == redFromMs + Opening.RedPassMs) { LanternCovered = false; Emit(EventKind.RedBoatGone, PlayerPos, 0, Heard.Contains("red_hid") ? "red_hid" : "red_saw"); }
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
            if (Origin != null) PlayerPos = Origin.Start;
            PlayerFacing = new Vec2(1, 0);
            PlayerMoving = false;
            buffered = Command.None;
        }

        // ---- the person at the landing who is tied to where the player comes from ----

        public bool KinPending => Origin != null && !Heard.Contains("kin_yes") && !Heard.Contains("kin_no");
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
        public bool CanHearOfLender => Origin != null && !KinPending && !Heard.Contains("lender") && (Heard.Contains("kin_yes") || Heard.Contains("nameless_lamp"));

        // ---- the lamp without a name ----

        public bool CanNameLamp => Free && Origin != null && Heard.Contains("lamp_paid") && !Heard.Contains("lamp_named");
        public bool CanNameLender => CanNameLamp && Heard.Contains("lender");
        /// <summary>Somebody keeps watch while the player sits, so the qi does not turn.</summary>
        public bool Watched => Heard.Contains("named_lender");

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
            GameSession s = NewSession(Session.Appearance, Bar);
            s.World.Embark();
            Replace(s);
            if (before == GameScreen.Help) Screen = before;
        }

        /// <summary>The same person on the same afternoon.</summary>
        void CarryOver(World from, World to)
        {
            if (from.Origin == null) return;
            to.BecomeOrigin(from.Origin.Id);
            if (from.Heard.Contains("red_hid")) to.MeetRedBoat(true);
            else if (from.Heard.Contains("red_saw")) to.MeetRedBoat(false);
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
            if (e.Kind == EventKind.RedBoatCame) Say("ui.river.red_came", 6);
            else if (e.Kind == EventKind.RedBoatGone) Say("ui.river." + e.Tag, 7);
        }

        /// <summary>What the player's own story asks for next, or null.</summary>
        string StoryLine
        {
            get
            {
                World w = World;
                if (w.OnRiver) return T(w.Origin == null ? "ui.story.tell" : w.RedInSight ? "ui.story.red" : w.CanLand ? "ui.story.land" : "ui.story.wait");
                if (w.Origin == null || !w.PlayerAlive) return null;
                if (w.KinPending) return T("ui.story.kin." + w.Origin.Id);
                return w.CanNameLamp ? T(w.Heard.Contains("lender") ? "ui.story.lamp" : "ui.story.lender") : null;
            }
        }

        string RiverLine() => T(World.Origin == null ? "talk.river.who" : World.RedInSight ? "talk.river.red" : World.CanLand ? "talk.river.near" : "talk.river.quiet");

        /// <summary>The first words of someone who has been waiting for the player, unless they have seen something that matters more.</summary>
        string KinLine(string id) => World.KinPending && World.Origin.KinId == id && World.PersonOf(id).Memories.Count == 0 ? T("talk.kin." + World.Origin.Id + ".meet") : null;

        bool InStoryTopic => topic == "kin" || topic == "recall" || topic == "wick";

        void StoryOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Opening == null) return;
            void Do(string key, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = Speak(T(key), null), Pick = () => SetLine(act(), next) }); }
            string Become(string origin) { w.BecomeOrigin(origin); return T((w.OnRiver ? "talk.river.told." : "talk.luc_nghi.recall.") + origin); }
            void Origins() { foreach (OriginDef o in w.Opening.Origins) Do("talk.ask.origin." + o.Id, () => Become(o.Id)); }

            if (id == VanDao.Core.World.FerrymanId)
            {
                if (topic == "recall") { Origins(); return; }
                if (w.OnRiver)
                {
                    if (w.Origin == null) { Origins(); Do("talk.ask.origin.silent", () => T("talk.river.told.silent") + " " + Become(w.OriginByChance())); }
                    else if (w.Heard.Contains("saw_mark") && !w.Heard.Contains("asked_mark")) Do("talk.ask.mark", () => { w.Hear("asked_mark"); return T("talk.river.mark"); });
                    return;
                }
                if (!w.AtLanding) return;
                if (w.Origin == null) Do("talk.ask.recall", () => T("talk.luc_nghi.recall"), "recall");
                if (w.Heard.Contains("red_saw") && !w.KnowsTemple) Do("talk.ask.red_paper", () => { w.LearnOfTemple(); return T("talk.luc_nghi.red_paper"); });
                if (w.Heard.Contains("lamp_named") && !w.Heard.Contains("boat_now"))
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
                    Do("talk.ask.name_self", () => { w.NameLamp(false); return Fill(T("talk.abbot.named_self"), w.Years); });
                    Do("talk.ask.name_later", () => T("talk.abbot.name_later"));
                }
                else if (topic == "talk" && w.CanNameLamp) Do("talk.ask.wick", () => T(w.CanNameLender ? "talk.abbot.wick" : "talk.abbot.wick_unknown"), "wick");
            }
        }
    }
}
