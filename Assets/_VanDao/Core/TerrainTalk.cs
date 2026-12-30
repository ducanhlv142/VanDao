using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The places where the ground listens, the woman who carries soil, and what is said while something heavy is borrowed.</summary>
    public sealed partial class GameFlow
    {
        static bool IsTerrainThing(string thing) => thing.StartsWith("lie.", StringComparison.Ordinal) || thing == VanDao.Core.World.MoundSpot || thing == VanDao.Core.World.StoneSpot || thing == VanDao.Core.World.HollowSpot;
        string LandName(Place land) => T("ui.land.force." + land.ToString().ToLowerInvariant());
        string LandList(IEnumerable<Place> lands) { string s = ""; foreach (Place p in lands) s += (s == "" ? "" : ", ") + LandName(p); return s; }

        string TerrainPrompt(string thing)
        {
            World w = World;
            if (thing == VanDao.Core.World.MoundSpot && w.HillEnd == "lifted") return T("ui.prompt.land.hamlet");
            if (!thing.StartsWith("lie.", StringComparison.Ordinal)) return T("ui.prompt.land." + thing);
            return T(w.LandsOwed.ContainsKey(w.Place) ? "ui.prompt.land.owed" : "ui.prompt.land.lie");
        }

        void PressLand()
        {
            World w = World;
            if (w.Terrain == null || w.OnRiver) return;
            if (!w.KnowsBorrowing && !w.DrawsGround) { Say("ui.land.unknown", 3); return; }
            w.LooseLands();
        }

        void TouchTerrain(string thing)
        {
            World w = World;
            if (thing == VanDao.Core.World.MoundSpot) { TouchMound(); return; }
            if (thing == VanDao.Core.World.StoneSpot || thing == VanDao.Core.World.HollowSpot)
            {
                string clue = thing == VanDao.Core.World.StoneSpot ? "stone" : "hollow";
                w.Hear("hill." + clue);
                Board("ui.mark." + thing, T("ui.hill." + clue + (w.HillEnd == "lifted" ? ".lifted" : "")), new List<TalkOption> { LandWayOut() });
                return;
            }
            Place land = w.Place;
            string key = land.ToString().ToLowerInvariant(), why = w.WhyNotBorrow;
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            string told = T("ui.land.text." + key) + "\n\n" + T("ui.land.steps." + key) + "\n\n" + Fill(T("ui.land.trust"), w.TrustOf(land), w.Terrain.TrustMost) + " " + (why == null ? Fill(T("ui.land.room"), w.LandRoom - w.LandsHeld.Count) : why == "owed" ? Fill(T(w.DueHere ? "ui.land.why.due" : "ui.land.why.owed"), w.DaysOwed(land), w.Terrain.DueDays, w.Terrain.ReturnQi) : T("ui.land.why." + why));
            if (w.CanBreatheAlong) { told += "\n\n" + T("ui.land.breath"); Do(T("ui.land.do_breath"), w.BreatheAlong); }
            if (w.CanBorrow) Do(Fill(T("ui.land.do_borrow"), LandName(land)), w.Borrow);
            if (w.CanRepayLand) Do(Fill(T("ui.land.do_return"), w.Terrain.ReturnQi), w.RepayLand);
            list.Add(LandWayOut());
            Board("ui.mark.lie", told, list);
        }
        TalkOption LandWayOut() => new TalkOption { Text = T("ui.land.leave"), Pick = () => Open(GameScreen.Play) };

        void TouchMound()
        {
            World w = World;
            var list = new List<TalkOption>();
            string end = w.HillEnd;
            if (end == "lifted")
            {
                if (w.CanSup) list.Add(new TalkOption { Text = T("ui.hill.do_sup"), Pick = () => { w.Sup(); Narrate("ui.hill.hamlet", "ui.hill.sup"); } });
                list.Add(LandWayOut());
                Board("ui.hill.hamlet", T("ui.hill.hamlet.text"), list);
                return;
            }
            if (end == null) w.Hear("hill.mound");
            string text = T(end == null ? "ui.hill.mound" : "ui.hill.mound." + end);
            void Ends(string how) => list.Add(new TalkOption { Text = T("ui.hill.do_" + how), Pick = () => { if (w.EndHill(how)) ToldHill(how); else Open(GameScreen.Play); } });
            if (end == null && w.HillOwned)
            {
                text += "\n\n" + T(w.CanLiftHill ? "ui.hill.can_lift" : "ui.hill.cannot_lift");
                if (w.CanLiftHill) Ends("lifted");
                if (w.CanEnterHill) { text += "\n\n" + Fill(T("ui.hill.can_enter"), w.Terrain.EnterYears); Ends("entered"); }
            }
            list.Add(LandWayOut());
            Board("ui.mark.bmound", text, list);
        }

        void ToldHill(string how)
        {
            World w = World;
            string item = how == "lifted" ? w.Terrain.LiftItem : how == "entered" ? w.Terrain.EnterItem : w.Terrain.WaitItem;
            Board("ui.mark.bmound", T("ui.hill.end." + how) + (w.Goods == null ? "" : "\n\n" + Fill(T("ui.road.got"), NameOf(w.Goods.Find(item)))), new List<TalkOption> { LandWayOut() });
        }

        // ---- the woman who carries soil ----

        string SoilLine(string id)
        {
            World w = World;
            if (!w.IsSoilBearer(id) || w.IsHeir(id)) return null;
            if (w.HillEnd is string end) return T("talk.soilbearer.after_" + end);
            if (w.HillOwned) return T("talk.soilbearer.owned");
            if (w.Realm >= Realm.Spirit) return T("talk.soilbearer.spirit");
            if (!w.KnowsBorrowing) return T(w.CanLearnBorrowing ? "talk.soilbearer.waiting" : "talk.soilbearer.too_light");
            if (w.LandsOwed.Count > 0) return Fill(T("talk.soilbearer.owing"), LandList(w.LandsOwed.Keys));
            return T(w.TrustingLands >= w.Terrain.TrustedLands ? "talk.soilbearer.trusted" : w.LandTrust.Count == 0 ? "talk.soilbearer.taught" : "talk.soilbearer.walking");
        }

        void SoilOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Terrain == null || w.OnRiver || topic != null) return;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }
            if (!w.IsSoilBearer(id))
            {
                if (w.IsHeir(id)) return;
                string trade = w.PersonOf(id)?.Def.Trade;
                if (trade == "noodle") Once(w.HasCircuit && !w.HasSeen("soilbearer"), "told.soilbearer", "talk.ask.told_soil", "talk.noodle.told_soil");
                if (trade == "dikekeeper") Once(w.Heard.Contains("hill.mound") && w.HillEnd == null, "hill_dike", "talk.ask.hill_dike", "talk.dikekeeper.hill");
                return;
            }
            bool heir = w.IsHeir(id);
            if (w.CanLearnBorrowing) list.Add(new TalkOption { Text = T("talk.ask.learn_land"), Meant = true, Pick = () => { w.Hear("land_taught"); SetLine(T(heir ? "talk.heir.soil" : "talk.soilbearer.teach")); } });
            if (w.KnowsBorrowing) Do(T("talk.ask.land_state"), LandState);
            if (heir) return;
            Once(w.KnowsBorrowing, "land_debt_told", "talk.ask.land_debt", "talk.soilbearer.debt");
            // Whoever has got that far asks about the way on, and she says no more than she knows.
            Once(w.Realm == Realm.Soul && w.KnowsBorrowing, "way_told", "talk.ask.land_way", "talk.soilbearer.way");
            Once(w.Realm == Realm.Soul && w.Heard.Contains("way_told") && w.TrustingLands >= w.Terrain.TrustedLands && !w.Heard.Contains("ground_breathed"), "breath_told", "talk.ask.land_breath", "talk.soilbearer.breath");
            if (w.HillEnd == null)
            {
                Once(w.KnowsBorrowing, "hill_basket", "talk.ask.basket", "talk.soilbearer.basket");
                foreach (string clue in new[] { "mound", "stone", "hollow" }) Once(w.Heard.Contains("hill_basket") && w.Heard.Contains("hill." + clue) && !w.HillOwned, "hill_asked." + clue, "talk.ask.hill_" + clue, "talk.soilbearer." + clue);
                Once(w.HillClues == 3 && w.Heard.Contains("hill_asked.mound") && w.Heard.Contains("hill_asked.stone") && w.Heard.Contains("hill_asked.hollow"), "hill_owned", "talk.ask.hill_whole", "talk.soilbearer.whole");
                if (w.CanWaitHill) list.Add(new TalkOption { Text = T("talk.ask.hill_wait"), Pick = () => { if (w.EndHill("waited")) ToldHill("waited"); } });
            }
            else Once(w.HillEnd != "entered", "hill_later", "talk.ask.hill_later", "talk.soilbearer.later_" + w.HillEnd);
        }

        string LandState()
        {
            World w = World;
            string s = T("ui.land.state");
            foreach (Place p in VanDao.Core.World.LendingLands)
                s += "\n" + Fill(T("ui.land.state_line"), LandName(p), w.TrustOf(p), w.Terrain.TrustMost) + (w.LandsOwed.ContainsKey(p) ? ", " + Fill(T("ui.land.state_owed"), w.DaysOwed(p)) : "") + (w.LandsHeld.Contains(p) ? ", " + T("ui.land.state_held") : "");
            return s;
        }

        // ---- what is said on the way ----

        /// <summary>What the steps want right now, or what a storm still lets the ground take.</summary>
        string TerrainHint
        {
            get
            {
                World w = World;
                if (w.Tread is Treading t) return Fill(T("ui.land.hint." + (t.Showing(w.TimeMs) ? "show" : t.Land.ToString().ToLowerInvariant())), t.Next, t.Steps.Count, t.FaultsLeft - t.Faults);
                if (w.CreditorOn) return T("ui.foe." + w.Foe.Id + ".hint");
                return w.AscendsToSpirit ? Fill(T("ui.trial.fourth"), w.BoltsLeft + w.Bolts.Count, w.SparksTaken, w.StormAids) : null;
            }
        }

        /// <summary>What is carried, what is owed and whether the ground is ready, for the corner of the screen. Null when there is nothing to say.</summary>
        public string LandLine
        {
            get
            {
                World w = World;
                if (w.Terrain == null || w.Dreaming || w.OnRiver) return null;
                string s = w.LandsHeld.Count > 0 ? Fill(T(w.DrawsGround && w.LandsHeld.Count > 1 ? "ui.land.held_all" : "ui.land.held"), LandList(w.DrawsGround ? w.LandsHeld : w.LandsHeld.GetRange(0, 1))) + (w.DrawsGround || w.LandsHeld.Count < 2 ? "" : " " + Fill(T("ui.land.held_next"), LandList(w.LandsHeld.GetRange(1, w.LandsHeld.Count - 1))))
                    : w.DrawsGround ? w.LandWaitMs > 0 ? Fill(T("ui.land.wait"), (w.LandWaitMs + 999) / 1000) : Fill(T("ui.land.draw"), LandName(w.GroundOf(w.Place)), w.Terrain.DrawQi) : null;
                if (w.LandsOwed.Count == 0) return s;
                bool due = false;
                foreach (Place p in w.LandsOwed.Keys) due |= w.DaysOwed(p) >= w.Terrain.DueDays;
                return (s == null ? "" : s + "\n") + Fill(T(due ? "ui.land.owed_due" : "ui.land.owed"), LandList(w.LandsOwed.Keys));
            }
        }

        /// <summary>What is still missing on the way from the fourth realm to the fifth.</summary>
        string WayUpHint
        {
            get
            {
                World w = World;
                if (w.Terrain == null || !w.Heard.Contains("way_told")) return T(w.Terrain != null && w.HasSeen("soilbearer") ? "ui.path.way_up_ask" : "ui.path.way_up");
                if (w.TrustingLands < w.Terrain.TrustedLands) return Fill(T("ui.path.way_up_trust"), w.TrustingLands, w.Terrain.TrustedLands, w.Terrain.TrustedAt);
                if (w.LandsOwed.Count > 0) return Fill(T("ui.path.way_up_debt"), LandList(w.LandsOwed.Keys));
                return T(w.Heard.Contains("breath_told") ? "ui.path.way_up_breath" : "ui.path.way_up_last");
            }
        }

        void SayFromTerrain(GameEvent e)
        {
            World w = World;
            switch (e.Kind)
            {
                case EventKind.LieFound: Say("ui.land.found", 6); break;
                case EventKind.TreadBegan: Say("ui.land.began_" + e.Tag, 4); break;
                case EventKind.TreadFault: Say("ui.land.fault." + e.Tag, 2.5f); break;
                case EventKind.TreadBroken: Say("ui.land.broken." + e.Tag, 5); break;
                case EventKind.LandLent: Say("ui.land.lent." + e.Tag, 7); break;
                case EventKind.LandRepaid: if (e.Tag == "again") Say("ui.land.repaid_again", 5); else Say(e.Amount == w.Terrain.TrustedAt ? "ui.land.repaid_trusted" : "ui.land.repaid", 6); break;
                case EventKind.LandLoosed: Say("ui.land.loosed." + e.Tag, 2.5f); break;
                case EventKind.LandsMixed: Message = Fill(T("ui.land.mixed"), e.Amount); MessageLeft = 3; break;
                case EventKind.LandCaught: Message = Fill(T(e.Amount > 1 ? "ui.land.caught_last" : "ui.land.caught"), LandName(w.GroundOf((Place)Enum.Parse(typeof(Place), e.Tag, true)))); MessageLeft = 4; break;
                case EventKind.GroundStirs: Say("ui.land.stirs", 8); break;
                case EventKind.GroundBreathed: Narrate("ui.land.breathed", "ui.land.breathed.text"); break;
                case EventKind.CreditorSettled: Message = Fill(T("ui.land.settled_" + e.Tag), e.Amount); MessageLeft = 7; break;
            }
        }
    }
}
