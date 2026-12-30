using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Trust, riding and a beast's own lightning in words, and the book of all that could come along.</summary>
    public sealed partial class GameFlow
    {
        static readonly Place[] BeastLands = { Place.Plain, Place.Coast, Place.Town, Place.Sky, Place.Mount };

        string KinLines(Companion c)
        {
            World w = World;
            int hearts = w.HeartsOf(c);
            string text = Fill(T("ui.kin.trust"), T("ui.kin.heart_" + hearts), c.Trust, w.NextHeart(c)) + (hearts < 4 ? " " + T("ui.kin.next_" + (hearts + 1)) : "");
            if (w.KnowsSitting(c))
            {
                string why = w.WhyNotCross(c);
                text += "\n" + (why == "done" ? T("ui.kin.formed") : Fill(T("ui.kin.dao"), c.Dao, w.Beasts.Kin.DaoNeed) + (why == "dao" ? "" : " " + T("ui.kin.why_" + (why ?? "ready"))));
            }
            if (c.Def.Steed != null) text += "\n" + T("ui.steed.does." + c.Def.Id);
            return text;
        }

        // ---- the book ----

        void OpenBeastBook()
        {
            World w = World;
            string text = "";
            int have = 0, all = 0;
            foreach (Place land in BeastLands)
            {
                string line = "";
                foreach (CompanionDef k in w.Beasts.Kinds)
                {
                    if (k.Bond == BondKind.Story || k.Land != land || k.Roams) continue;
                    all++;
                    Companion c = w.CompanionOf(k.Id);
                    if (c != null) have++;
                    line += (line == "" ? "" : "; ") + (c != null ? Capital(CallOf(c)) + (c.Name == null ? "" : ", " + KindName(c)) + " (" + T("ui.kin.age_" + w.StageOf(c)) + ", " + T("ui.kin.heart_" + w.HeartsOf(c)) + ")"
                        : w.HasMet(k.Id) ? Fill(T("ui.kin.seen"), T("ui.beast.kind." + k.Id)) : w.HasHeardOfBeast(k.Id) ? Fill(T("ui.kin.told"), T("ui.beast.kind." + k.Id)) : T("ui.kin.rumour." + k.Id));
                }
                text += "\n" + T("ui.kin.land." + land.ToString().ToLowerInvariant()) + " " + line + ".";
            }
            foreach (bool rare in new[] { true, false })
            {
                string line = "";
                int unseen = 0, told = 0, from = w.Day % 7;
                foreach (CompanionDef k in w.Beasts.Kinds)
                {
                    if (!k.Roams || k.Rare != rare) continue;
                    all++;
                    Companion c = w.CompanionOf(k.Id);
                    if (c != null) have++;
                    string word = c != null ? Capital(CallOf(c)) + (c.Name == null ? "" : ", " + KindName(c)) + " (" + T("ui.kin.age_" + w.StageOf(c)) + ")" : w.HasMet(k.Id) || !rare ? T("ui.beast.kind." + k.Id) : null;
                    if (word == null) { if (unseen++ < from || told == 3) continue; told++; word = T("ui.kin.rumour." + k.Id); } // people only ever tell a few at a time
                    line += (line == "" ? "" : "; ") + word;
                }
                if (unseen > told) line += "; " + Fill(T("ui.kin.rare_left"), unseen - told);
                text += "\n" + T(rare ? "ui.kin.land.rare" : "ui.kin.land.pets") + " " + line + ".";
            }
            if (w.Foretold.HasValue) text += "\n" + FillForetold("ui.sphinx.booked");
            var list = new List<TalkOption>();
            if (w.Companions.Count > 0) list.Add(new TalkOption { Text = T("ui.kin.back"), Pick = OpenBeasts });
            Board("ui.beast.title", Fill(T("ui.kin.book"), have, all) + "\n" + text, list);
            narration = T("ui.beast.book");
        }

        // ---- riding ----

        void PressSteed()
        {
            World w = World;
            if (w.Astride == null && w.Companions.Count == 0) { Say("ui.refused.steed_none", 4); return; }
            if (w.Astride != null) { if (w.ToggleSteed() is string stuck) Say("ui.refused." + stuck, 3); return; }
            MountUp(null);
        }
        void MountUp(Companion c)
        {
            if (World.ToggleSteed(c) is string why) { Say("ui.refused." + why, 4); return; }
            if (!World.Heard.Contains("steed_ridden")) { World.Hear("steed_ridden"); Say("ui.steed.first", 9); }
            else Say("ui.steed.up." + World.Astride.Def.Id, 3);
        }

        /// <summary>One press gets off and does what the press was for. Through a gate the beast comes along.</summary>
        void GetDownAndTouch()
        {
            Companion c = World.Astride;
            Place from = World.Place;
            if (World.ToggleSteed() is string why) { Say("ui.refused." + why, 3); return; }
            string near = World.WildThing;
            if (near == null || !near.StartsWith("gate.", StringComparison.Ordinal)) return;
            Press(GameAction.Interact);
            if (Screen == GameScreen.Play && World.Place != from && World.InLand && c.Def.Steed.Flies == false) World.ToggleSteed(c);
        }

        // ---- lightning for somebody else ----

        void OpenCrossing(Companion c)
        {
            KinDef d = World.Beasts.Kin;
            Board("ui.beast.title", Fill(T("ui.kin.cross_text"), Capital(CallOf(c)), d.Bolts, d.BoltHits, d.DaoLost), new List<TalkOption>
            {
                new TalkOption { Text = T("ui.kin.cross_yes"), Pick = () => { Open(GameScreen.Play); World.Cross(c); } },
                new TalkOption { Text = T("ui.kin.cross_no"), Pick = () => OpenBeast(c) }
            });
            narration = Capital(CallOf(c));
        }

        void SayFromKin(GameEvent e)
        {
            World w = World;
            string name = w.Walking == null ? "" : Capital(CallOf(w.Walking));
            void Tell(string key, float seconds, params object[] more) { Message = Fill(T(key), more); MessageLeft = seconds; }
            switch (e.Kind)
            {
                case EventKind.TameSlip: Tell("ui.kin.slip." + (w.Beasts.Of(e.Tag).Rare ? "rare" : e.Tag), 3, e.Amount); break;
                case EventKind.BeastTrusts: if (w.CompanionOf(e.Tag) is Companion c) Tell("ui.kin.trusts_" + e.Amount, 6, Capital(CallOf(c))); break;
                case EventKind.BeastShields: Tell("ui.kin.shields", 6, name); break;
                case EventKind.BeastMends: if (e.Amount > 0) Tell("ui.kin.mends", 3, name, e.Amount); break;
                case EventKind.KinStormCame: Tell("ui.kin.storm", 8, name); break;
                case EventKind.KinBoltHurt: Tell("ui.kin.storm_hurt", 3, name, e.Amount); break;
                case EventKind.SteedLeft: if (e.Tag == "hit") Say("ui.steed.thrown", 3); break;
                case EventKind.KinStormEnded:
                    if (e.Tag != "done") { Tell("ui.kin.storm_" + e.Tag, 8, name); break; }
                    Companion risen = w.Walking;
                    if (risen == null) break;
                    Board("ui.beast.title", Fill(T("ui.kin.storm_done"), name) + "\n\n" + T("ui.kin.risen." + risen.Def.Id), new List<TalkOption>());
                    narration = name;
                    break;
            }
        }

        /// <summary>One line on top while one of the later kinds is making up its mind.</summary>
        string KinHint(Wildling b)
        {
            KinDef d = World.Beasts.Kin;
            string id = "ui.kin.hint." + (b.Def.Rare ? "rare_" + b.Def.Bond.ToString().ToLowerInvariant() : b.Def.Id);
            switch (b.Def.Bond)
            {
                case BondKind.Buck: return Fill(T(b.Mood == WildMood.Hop ? id + "_" + b.Way : id), b.Score, d.BuckHits, d.BuckSlips - b.Slips);
                case BondKind.Breathe: return Fill(T(b.Mood == WildMood.Play ? id + "_in" : id + "_out"), b.Score, d.Breaths, d.BreathSlips - b.Slips);
                case BondKind.Push: return Fill(T(id), T("ui.dir." + World.DirectionFrom(b.Position, b.Mark)), b.PatienceMs / 1000);
                case BondKind.Chase: return Fill(T(id), b.Score, World.TouchesFor(b.Def), b.PatienceMs / 1000);
                case BondKind.Echo: return Fill(T(b.Mood == WildMood.Watch ? id + "_you" : id + "_look"), b.Score + 1, d.Rounds, d.EchoSlips - b.Slips);
                case BondKind.Dodge: return Fill(T(id), b.Score, d.Rolls, d.RollHits - b.Slips);
                default:
                    float far = Vec2.Distance(b.Position, World.PlayerPos);
                    return T(far < d.SwimNear ? id + "_near" : far > d.SwimFar ? id + "_far" : id) + " " + Fill(T("ui.beast.hint.way"), 100 * b.Score / d.SwimMs);
            }
        }

        string KinStormHint => World.KinStorm is KinTrial t ? Fill(T("ui.kin.storm_hint"), t.Left(World.Beasts.Kin), World.Beasts.Kin.BoltHits - t.Hits) : null;
    }
}
