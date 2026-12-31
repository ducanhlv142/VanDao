using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>What people say about the missing sister, and what the player can answer. The world decides what an answer does.</summary>
    public sealed partial class GameFlow
    {
        const string Him = VanDao.Core.World.DuelistId, Her = VanDao.Core.World.SisterId;

        public IReadOnlyList<TalkOption> TalkOptions { get; private set; } = new TalkOption[0];

        /// <summary>With the strip in hand there is something to lose, so a retry has to go through the pause screen.</summary>
        bool OnErrand => World.HasStrip && World.PlayerAlive;

        bool SheHeard(string kind) => VanDao.Core.World.Remembers(World.SisterBody.Memories, kind);
        bool HeHeard(string kind) => VanDao.Core.World.Remembers(World.DuelistMemories, kind);
        bool SheIsAnswered => !World.DuelistKilled ? SheHeard("promised_silence") || SheHeard("must_tell") || World.Sister == SisterState.Following : SheHeard("confessed") || SheHeard("lied_death");

        /// <summary>What to do next, in one line, or null.</summary>
        public string ErrandLine
        {
            get
            {
                if (World.Dreaming) return DreamGoal;
                if (World.AtMarket) return MarketGoal;
                if (World.AtArena) return ArenaGoal;
                if (RoadTodo is string road) return road;
                if (TailTodo is string tail) return tail;
                if (World.AtNether && NetherTodo is string far) return far; // nothing on this side can be done from there
                if (World.Escorting && HaulTodo is string load) return load; // it is going on now, whatever else is being followed
                if (!OnErrand) return PinLine ?? StoryLine;
                if (PinLine is string pinned) return pinned;
                if (World.Place == Place.Reeds)
                    return World.Sister < SisterState.Met ? T("ui.errand.search") : World.Sister == SisterState.Met && !SheIsAnswered ? T("ui.errand.talk") + LabelOf(Her) : T("ui.errand.back");
                if (World.Sister >= SisterState.Home) return StoryLine;
                if (World.Sister == SisterState.Met && SheIsAnswered) return World.DuelistAlive && !HeHeard("told_truth") && !HeHeard("told_not_found") ? T("ui.errand.report") + LabelOf(Him) : StoryLine;
                return T(World.KnowsWhereToLook ? "ui.errand.boat" : "ui.errand.ask");
            }
        }

        string FerrymanLine()
        {
            if (World.OnRiver) return null;
            string key = TalkLines.Key("luc_nghi", World.FerrymanMemories);
            if (World.Place == Place.Temple) return "talk.luc_nghi.temple";
            if (!World.AtLanding) return World.Sister == SisterState.Following ? "talk.luc_nghi.reeds_together" : "talk.luc_nghi.reeds";
            if (BrotherLine is string told) return told;
            return (key == "talk.luc_nghi.saw_peace" || key == "talk.luc_nghi.saw_flight") && VanDao.Core.World.Remembers(World.FerrymanMemories, "saw_return") ? "talk.luc_nghi.saw_return" : key;
        }

        string DuelistLine() =>
            World.Duelist == DuelistState.Idle ? HoldLine : HeHeard("saw_return") ? "talk.duelist.home" : World.Sister == SisterState.Gone && World.Retreats > 0 ? "talk.duelist.gave_up" : HeHeard("told_truth") ? "talk.duelist.truth" : HeHeard("told_not_found") ? "talk.duelist.not_found"
            : World.HasStrip ? "talk.duelist.waiting" : "talk.duelist.peace";

        /// <summary>From her own memories only, the heaviest first.</summary>
        string SisterLine()
        {
            foreach (string kind in new[] { "saw_struck_unready", "saw_kill" })
                if (World.SisterBody.Memories.Exists(m => m.Kind == kind && m.SubjectId == VanDao.Core.World.PlayerId)) return "talk.sister.saw_kill";
            if (SheHeard("found_out")) return "talk.sister.found_out";
            if (SheHeard("given_lamp")) return "talk.sister.kept_lamp";
            if (SheHeard("confessed")) return "talk.sister.confessed";
            if (World.Sister == SisterState.Home) return SheHeard("lied_death") || SheHeard("heard_fight") ? "talk.sister.mourning" : "talk.sister.home";
            if (World.Sister == SisterState.Following) return SheHeard("lied_death") ? "talk.sister.lied_death" : "talk.sister.asked_home";
            if (World.DuelistAlive && SheHeard("must_tell")) return "talk.sister.must_tell";
            if (World.DuelistAlive && SheHeard("promised_silence")) return "talk.sister.promised_silence";
            return SheHeard("came_to_lamp") ? "talk.sister.came_to_lamp" : "talk.sister.was_chased";
        }

        List<TalkOption> OptionsFor(string id)
        {
            List<TalkOption> list = topic == null && !InHold ? ErrandOptions(id) : new List<TalkOption>();
            if (topic == "lessons") { LessonOptions(id, list); return list; }
            if (topic == "verdict") { VerdictOptions(list); return list; }
            if (topic == "letters") { LetterOptions(id, list); return list; }
            if (topic == "pupil_job") { PupilJobOptions(id, list); return list; }
            if (topic == "nether_child") { NetherChildOptions(id, list); return list; }
            if (topic == "pupil_road") { PupilRoadOptions(id, list); return list; }
            if (topic == DebateTopic) { DebateOptions(id, list); return list; }
            if (topic == TellerTopic) { TellerOptions(list); return list; }
            if (topic == NamesakeTopic) { NamesakeEnds(list); return list; }
            if (topic == DresserTopic) { DresserEnds(list); return list; }
            if (topic == AnglerTopic) { AnglerEnds(list); return list; }
            if (InSteleTopic) { SteleAnswers(list); return list; }
            if (InBrewTopic) { AlchemyOptions(id, list); return list; }
            if (InItemTopic) { ItemOptions(id, list); return list; }
            if (!World.IsHeir(id)) StoryOptions(id, list);
            PastOptions(id, list);
            if (InStoryTopic) return list;
            ItemOptions(id, list);
            if (!World.Shuns(id)) CrateOptions(id, list);
            if (World.IsHeir(id)) SeclusionOptions(id, list);
            // Whoever was robbed does no favours. Carrying is not a favour, and it is how the debt gets paid.
            if (World.Shuns(id) && TradeOf(id) != "porter") return list;
            FellowOptions(id, list);
            GateOptions(id, list);
            WildOptions(id, list);
            PlainOptions(id, list);
            CoastOptions(id, list);
            TownOptions(id, list);
            MarketOptions(id, list);
            SkyOptions(id, list);
            MountOptions(id, list);
            NetherOptions(id, list);
            PillowOptions(id, list);
            SoilOptions(id, list);
            SteleOptions(id, list);
            ArenaOptions(id, list);
            HomeOptions(id, list);
            AnglerOptions(id, list);
            FameOptions(id, list);
            HurtOptions(id, list);
            AlchemyOptions(id, list);
            VeinOptions(id, list);
            PierOptions(id, list);
            WayOptions(id, list);
            PathOptions(id, list);
            LessonOptions(id, list);
            HaulOptions(id, list);
            GreatOptions(id, list);
            SoulOptions(id, list);
            TeaOptions(id, list);
            BeastOptions(id, list);
            FeudOptions(id, list);
            if (!World.IsHeir(id)) SeclusionOptions(id, list);
            NewsOptions(id, list);
            return list;
        }

        List<TalkOption> ErrandOptions(string id)
        {
            var list = new List<TalkOption>();
            // Each answer changes the world first and then hears what the other person makes of it.
            void Offer(string key, Action does, Func<string> reply) => list.Add(new TalkOption { Text = Speak(T(key), null), Pick = () => { does(); SetLine(reply()); } });
            void Row(string key, Place to)
            {
                if (!World.CanTravelTo(to)) return;
                int fare = World.FareTo(to);
                list.Add(new TalkOption { Text = Speak(T(key), null) + (fare > 0 ? " " + Fill(T("talk.ask.fare"), fare) : ""), Pick = () =>
                {
                    if (World.Coins < fare) { SetLine(T("talk.heir.no_fare")); return; }
                    World.TravelTo(to);
                    Open(GameScreen.Play);
                    if (World.DetourDays > 0) Say("ui.pier.detour", 4);
                } });
            }

            if (id == VanDao.Core.World.FerrymanId)
            {
                if (World.AtLanding && World.HasStrip && !World.IsHeir(id) && World.Sister != SisterState.Gone) Offer("talk.ask.night", () => World.HearClue("ferryman"), () => T("talk.luc_nghi.night"));
                Row("talk.ask.landing", Place.Landing);
                Row("talk.ask.reeds", Place.Reeds);
                Row("talk.ask.to_temple", Place.Temple);
            }
            else if (id == Him)
            {
                if (World.Sister == SisterState.Gone) return list;
                if (!World.HasStrip) Offer("talk.ask.accept", World.AcceptSearch, () => T("talk.duelist.strip"));
                else if (World.Sister == SisterState.Met && !HeHeard("told_truth"))
                {
                    if (!HeHeard("told_not_found")) Offer("talk.ask.not_found", () => World.TellDuelist("told_not_found"), () => T("talk.duelist.not_found"));
                    Offer("talk.ask.truth", () => World.TellDuelist("told_truth"), () => T("talk.duelist.truth"));
                }
            }
            else if (id == Her)
            {
                if (World.Sister != SisterState.Met || SheIsAnswered) return list;
                void Say(string kind) => Offer("talk.ask." + kind, () => World.TellSister(kind), () => T(kind == "asked_home" && World.Sister != SisterState.Following ? "talk.sister.refused" : "talk.sister." + kind));
                if (!World.DuelistAlive) { Say("confessed"); if (!SheHeard("knows_sabre")) Say("lied_death"); return list; }
                if (!SheHeard("asked_home")) Say("asked_home");
                Say("promised_silence");
                Say("must_tell");
            }
            else if (!World.IsHeir(id) && World.HasStrip && World.Sister < SisterState.Met && World.Villagers.Exists(x => x.Def.Id == id))
            {
                Villager v = World.PersonOf(id);
                string trade = v.Def.Trade;
                bool cold = v.Memories.Exists(m => v.Def.KeepsNameAfter.Contains(m.Kind));
                Offer("talk.ask.night", () => World.HearClue(trade), () => (cold ? T("talk.night.cold") + " " : "") + T("talk." + trade + ".night"));
            }
            return list;
        }

        void TakeStrip()
        {
            World.TakeStrip();
            Message = Speak(T("ui.search.strip"), "strip");
            MessageLeft = 7;
        }

        void SayFromReeds(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.ReedsStirred: Say("ui.search.stirred", 4, " " + T("ui.dir." + e.Tag) + "."); break;
                case EventKind.SisterFled: Say("ui.search.fled", 3); break;
                case EventKind.SisterAnswered: Say("ui.search.answered", 4); break;
                case EventKind.SisterMet: Say("ui.search." + e.Tag, 5); break;
                default: SayFromRiver(e); SayFromStorm(e); SayFromGear(e); SayFromArts(e); break;
            }
        }
    }
}
