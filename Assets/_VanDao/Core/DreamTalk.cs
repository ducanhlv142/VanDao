using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The woman with the pillows, and what is read and chosen in a dream.</summary>
    public sealed partial class GameFlow
    {
        static readonly string[] SandThings = { "guide", "reroll", "fourth" };
        const int NobodyTales = 14;

        static string Lower(object word) => word.ToString().ToLowerInvariant();
        public string BoonName(string id) => T("ui.boon." + id);
        string BoonText(string id) { BoonDef b = World.Dreams.Boon(id); return Fill(T("ui.boon." + id + ".text"), b.A, b.B); }
        string LawName(DreamLaw law) => T("ui.dream.law." + Lower(law));
        string DreamerName(string whose) => whose == DreamDef.Nobody || whose == DreamDef.Own ? T("ui.dream.pillow." + whose) : Fill(T("ui.dream.pillow"), LabelOf(PersonOfTrade(whose)));
        string PersonOfTrade(string trade) => World.Villagers.Find(v => v.Def.Trade == trade)?.Def.Id ?? World.WildFolk.Find(v => v.Def.Trade == trade)?.Def.Id;

        // ---- in there ----

        /// <summary>What the room wants, in one line under the clock.</summary>
        public string DreamGoal
        {
            get
            {
                DreamRun d = World.Dream;
                if (d.Phase == DreamPhase.Start) return T("ui.dream.goal.start");
                if (d.Phase == DreamPhase.Gift) return T(d.Kind == DreamRoom.Quiet ? "ui.dream.goal.quiet" : "ui.dream.goal.gift");
                if (d.Phase == DreamPhase.Doors) return T(d.Doors.Count == 1 ? "ui.dream.goal.last" : "ui.dream.goal.doors");
                if (d.Phase == DreamPhase.End) return T("ui.dream.goal.end");
                int left = (int)Math.Max(0, (d.UntilMs - d.Clock + 999) / 1000);
                switch (d.Kind)
                {
                    case DreamRoom.Waves: return T("ui.dream.goal.waves");
                    case DreamRoom.Lamp: return d.Failed ? Fill(T("ui.dream.goal.lamp_out"), left) : Fill(T("ui.dream.goal.lamp"), left, d.LampHp, d.LampMost);
                    case DreamRoom.Shards: return Fill(T("ui.dream.goal.shards"), d.Caught, World.Dreams.ShardsEnough, World.Dreams.Shards - d.Shard);
                    case DreamRoom.Falling: return Fill(T("ui.dream.goal.falling"), left);
                    default:
                        return d.Knot == KnotKind.Threads ? T(d.Shapes.Exists(s => s.Open) ? "ui.dream.goal.open" : "ui.dream.goal.threads") : d.Knot == KnotKind.Crowd ? Fill(T("ui.dream.goal.crowd"), d.Caught, World.KnotNeeds) : T("ui.dream.goal.giant");
                }
            }
        }

        /// <summary>For the corner where the hour or the tide stands in other places.</summary>
        public string DreamLine
        {
            get
            {
                if (!World.Dreaming) return null;
                DreamRun d = World.Dream;
                string laws = "";
                foreach (DreamLaw law in d.Laws) laws += (laws == "" ? "" : ", ") + LawName(law);
                return Fill(T("ui.dream.line"), Math.Min(d.Room, DreamDef.Rooms + 1), DreamDef.Rooms + 1, laws, d.Sand);
            }
        }

        string DreamPrompt
        {
            get
            {
                string thing = World.DreamThing;
                if (thing == null) return null;
                if (!thing.StartsWith("door.", StringComparison.Ordinal)) return T("ui.prompt.dream." + thing);
                DreamDoor to = World.Dream.Doors[thing[5] - '0'];
                return Fill(T(to.Room == DreamRoom.Knot ? "ui.prompt.dream.knot" : to.Room == DreamRoom.Quiet ? "ui.prompt.dream.quiet" : "ui.prompt.dream.door"), T("ui.dream.room." + Lower(to.Room)), T("ui.dream.family." + Lower(to.Family)));
            }
        }

        void TouchDream()
        {
            World w = World;
            string thing = w.DreamThing;
            if (thing == null) return;
            DreamRun d = w.Dream;
            var list = new List<TalkOption>();
            void Do(string text, Action act, bool meant = false) => list.Add(new TalkOption { Text = text, Meant = meant, Pick = () => { Open(GameScreen.Play); act(); } });
            if (thing.StartsWith("door.", StringComparison.Ordinal)) { w.GoThrough(thing[5] - '0'); return; }
            switch (thing)
            {
                case "light":
                    foreach (string id in d.Offer) { string boon = id; Do(BoonName(boon) + ": " + BoonText(boon), () => { w.TakeBoon(boon); Bar.Meet(w); }); }
                    if (w.CanReroll) list.Add(new TalkOption { Text = T("ui.dream.reroll"), Pick = () => { w.RerollOffer(); TouchDream(); } });
                    if (d.Phase == DreamPhase.Start || d.Offer.Count == 0) Do(T("ui.dream.take_none"), () => w.TakeBoon(null));
                    Board(d.Phase == DreamPhase.Start ? "ui.dream.start" : "ui.dream.gift", d.Phase == DreamPhase.Start ? T("ui.dream.start.text") : DreamTale(d), list);
                    return;
                case "rest":
                    Do(Fill(T("ui.dream.rest.heal"), w.Dreams.QuietHeal), () => { w.RestInDream("heal"); Say("ui.dream.rested.heal", 4); });
                    Do(Fill(T("ui.dream.rest.boon"), w.Dreams.QuietCost), () => { string got = w.RestInDream("boon"); if (w.Dreams.Boon(got) != null) { Message = Fill(T("ui.dream.rested.boon"), BoonName(got)) + " " + BoonText(got); MessageLeft = 7; } });
                    if (d.Sand > 0) Do(Fill(T("ui.dream.rest.sand"), d.Sand), () => Say("ui.dream.rested." + w.RestInDream("sand"), 4));
                    Board("ui.dream.quiet", DreamTale(d) + "\n\n" + T("ui.dream.quiet.text"), list);
                    return;
                case "wake":
                    Do(T("ui.dream.wake.yes"), w.WakeEarly);
                    Do(T("ui.dream.wake.no"), () => { }, true);
                    Board("ui.dream.wake", Fill(T("ui.dream.wake.text"), d.Sand), list);
                    return;
                case "end":
                    string whose = d.Of;
                    if (!w.KnotAsks) { Do(T("ui.dream.end.wake"), w.LeaveKnot); Board("ui.dream.end", whose == DreamDef.Nobody ? T("ui.dream.end.nobody") : T("ui.dream." + whose + ".end"), list); return; }
                    if (whose == DreamDef.Own) { OpenHerDoor(list); return; }
                    Do(T("ui.dream." + whose + ".do_free"), () => { w.SettleDreamer(false); Narrate("ui.dream.end", "ui.dream." + whose + ".free"); }); // the title is the same on both sides
                    Do(T("ui.dream." + whose + ".do_take"), () => { w.SettleDreamer(true); Bar.Meet(w); Board("ui.dream.end", T("ui.dream." + whose + ".take") + "\n\n" + Fill(T("ui.dream.got"), NameOf(w.Goods.Find(w.Dreams.Of(whose).Item))), new List<TalkOption>()); });
                    Board("ui.dream.end", T("ui.dream." + whose + ".end") + "\n\n" + Fill(T("ui.dream.end.choose"), BoonName(w.Dreams.Of(whose).Boon)), list);
                    return;
            }
        }

        void OpenHerDoor(List<TalkOption> list)
        {
            World w = World;
            void Do(string how, DreamEnd end) => list.Add(new TalkOption { Text = Fill(T("ui.dream.own.do_" + how), w.Dreams.SeatYears), Pick = () => { Open(GameScreen.Play); w.SettleHer(end); Bar.Meet(w); Board("ui.dream.end", T("ui.dream.own." + how) + (end == DreamEnd.Told ? "\n\n" + Fill(T("ui.dream.got"), NameOf(w.Goods.Find(w.Dreams.OwnItem))) : ""), new List<TalkOption>()); } });
            if (w.KnowsTheDoor) Do("told", DreamEnd.Told);
            Do("slept", DreamEnd.Slept);
            if (w.Years > w.Dreams.SeatYears) Do("taken", DreamEnd.Taken);
            Board("ui.dream.end", T("ui.dream.own.end") + "\n\n" + T(w.KnowsTheDoor ? "ui.dream.own.end_known" : "ui.dream.own.end_unknown"), list);
        }

        /// <summary>The next piece of what this person dreams. In nobody's dream the pieces belong to nobody.</summary>
        string DreamTale(DreamRun d) => d.Of == DreamDef.Nobody ? T("ui.dream.nobody." + World.NobodyTale(NobodyTales)) : T("ui.dream." + d.Of + "." + Math.Max(1, Math.Min(DreamDef.Rooms, d.Room)));

        /// <summary>The map key opens this in a dream: which rules hold, and what is carried.</summary>
        void DreamBoard()
        {
            DreamRun d = World.Dream;
            string text = "";
            foreach (DreamLaw law in d.Laws) text += LawName(law) + ": " + T("ui.dream.law." + Lower(law) + ".text") + "\n";
            text += "\n" + (d.Boons.Count == 0 ? T("ui.dream.no_boons") : "");
            foreach (string id in d.Boons) text += BoonName(id) + ": " + BoonText(id) + "\n";
            Board("ui.dream.board", text.TrimEnd('\n'), new List<TalkOption> { new TalkOption { Text = T("ui.dream.back"), Pick = () => Open(GameScreen.Play) } });
        }

        void SayFromDream(GameEvent e)
        {
            World w = World;
            switch (e.Kind)
            {
                case EventKind.DreamBegan: Say(e.Tag == DreamDef.Nobody ? "ui.dream.enter" : "ui.dream." + e.Tag + ".enter", 7); break;
                case EventKind.DreamRoomOpened:
                    if (!w.Dreaming) break;
                    if (e.Tag == "knot") Say("ui.dream.open.knot_" + Lower(w.Dream.Knot), 6);
                    else if (w.Dream.Room == 1 || w.Dream.Of == DreamDef.Own) { DreamLaw law = w.Dream.Laws[0]; Message = LawName(law) + ": " + T("ui.dream.law." + Lower(law) + ".text"); MessageLeft = 8; }
                    else if (e.Tag != "quiet") Say("ui.dream.open." + e.Tag, 5);
                    break;
                case EventKind.DreamRoomCleared: Say(e.Tag == "knot" ? "ui.dream.cleared_knot" : "ui.dream.cleared", 4, " " + Fill(T("ui.dream.sand"), e.Amount)); break;
                case EventKind.DreamRoomLost: Say("ui.dream.lost." + e.Tag, 5); break;
                case EventKind.LampHurt: if (e.Amount == 0) Say("ui.dream.lamp_out", 4); break;
                case EventKind.KnotLoosed: Say(e.Tag == "true" ? "ui.dream.found_real" : "ui.dream.untied", 3); break;
                case EventKind.ShapeFell: if (e.Tag == "false") Say("ui.dream.found_false", 2); break;
                case EventKind.DreamWoke: Say("ui.dream.woke." + e.Tag, 7, " " + Fill(T("ui.dream.kept"), e.Amount, w.DreamSand)); break;
            }
        }

        // ---- on this side of it ----

        string PillowLine(string id)
        {
            World w = World;
            if (!w.IsPillowSeller(id) || w.IsHeir(id)) return null;
            return T("talk.pillowseller." + (w.HerEnd != DreamEnd.None ? Lower(w.HerEnd) : w.HerPillowOut ? "own" : w.DreamRuns == 0 ? "waiting" : w.DreamersSettled == 0 ? "again" : "settled"));
        }

        /// <summary>The first thing somebody says after the player was in their dream, once.</summary>
        string AfterDream(string id)
        {
            World w = World;
            if (w.Dreams == null || w.IsHeir(id)) return null;
            string trade = w.PersonOf(id).Def.Trade;
            if (w.Dreams.Of(trade) == null) return null;
            string state = w.DreamerState(trade);
            return (state == "free" || state == "took") && w.Heard.Add("dream_said." + trade) ? T("talk." + trade + ".dream_" + state) : null;
        }

        void PillowOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Dreams == null || w.OnRiver || topic != null || w.IsHeir(id) && !w.IsPillowSeller(id)) return;
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag) && list.Count < MaxOptions) list.Add(new TalkOption { Text = T(key), Pick = () => { w.Hear(flag); SetLine(T(reply)); } }); }
            if (w.IsPillowSeller(id))
            {
                list.Add(new TalkOption { Text = T("talk.ask.pillows"), Pick = OpenPillows, Meant = true });
                if (w.DreamRuns > 0) list.Add(new TalkOption { Text = Fill(T("talk.ask.dream_sand"), w.DreamSand), Pick = OpenSand });
                if (w.IsHeir(id)) return;
                Once(true, "pillow_how", "talk.ask.pillow_how", "talk.pillowseller.how");
                Once(w.DreamRuns > 0, "pillow_whose", "talk.ask.pillow_whose", "talk.pillowseller.whose");
                Once(w.DreamersSettled > 0 && w.HerEnd == DreamEnd.None, "pillow_she", "talk.ask.pillow_she", "talk.pillowseller.she");
                Once(w.Heard.Contains("pillow_she") && w.KnowsTheDoor && w.HerEnd == DreamEnd.None, "pillow_door", "talk.ask.pillow_door", "talk.pillowseller.door");
                Once(w.HerEnd != DreamEnd.None, "pillow_after", "talk.ask.pillow_after", "talk.pillowseller.after_" + Lower(w.HerEnd));
                return;
            }
            string trade = w.PersonOf(id)?.Def.Trade;
            if (trade == "noodle") Once(!w.HasSeen("pillows"), "told.pillows", "talk.ask.told_pillows", "talk.noodle.told_pillows");
            if (trade == null || w.Dreams.Of(trade) == null) return;
            Once(w.DreamerState(trade) == "took", "dream_asked." + trade, "talk.ask.dream_took", "talk." + trade + ".dream_took_more");
        }

        void OpenPillows()
        {
            World w = World;
            var list = new List<TalkOption>();
            void Lie(string whose, int depth) { Open(GameScreen.Play); w.FallAsleep(whose, depth); }
            if (w.HerPillowOut) list.Add(new TalkOption { Text = T("ui.dream.pillow.own"), Pick = () => Lie(DreamDef.Own, 1), Meant = true });
            foreach (string trade in w.PillowsToday) { string whose = trade; list.Add(new TalkOption { Text = Fill(T("ui.pillows.pick"), DreamerName(whose), LawName(w.Dreams.Of(whose).Law), w.DepthOf(whose)), Pick = () => Lie(whose, 1) }); }
            list.Add(new TalkOption { Text = T("ui.dream.pillow.nobody"), Pick = () =>
            {
                if (w.DeepestNow <= 1) { Lie(DreamDef.Nobody, 1); return; }
                var deep = new List<TalkOption>();
                for (int i = w.DeepestNow; i >= 1 && deep.Count < MaxOptions - 1; i--) { int depth = i; deep.Add(new TalkOption { Text = Fill(T(depth > w.DreamDeep ? "ui.pillows.depth_new" : "ui.pillows.depth"), depth), Pick = () => Lie(DreamDef.Nobody, depth) }); }
                deep.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
                Board("ui.pillows", T("ui.pillows.deep"), deep);
            } });
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.pillows", T(w.HerEnd != DreamEnd.None ? "ui.pillows.text_after" : "ui.pillows.text") + "\n\n" + T("ui.pillows.rules"), list);
        }

        void OpenSand()
        {
            World w = World;
            var list = new List<TalkOption>();
            void Buy(string text, bool can, Action act) { if (list.Count < MaxOptions - 1) list.Add(new TalkOption { Text = text, Pick = () => { if (!can) { Say("ui.sand.poor", 3); return; } act(); Bar.Meet(w); OpenSand(); } }); }
            foreach (string up in SandThings) { string what = up; if (!w.HasUpgrade(what)) Buy(Fill(T("ui.sand." + what), w.UpgradeCost(what)), w.CanUpgrade(what), () => w.BuyUpgrade(what)); }
            for (int i = 0; i < w.Dreams.Wares.Count; i++) { int at = i; if (!w.WareSold(at)) Buy(Fill(T("ui.sand.ware"), NameOf(w.Goods.Find(w.Dreams.Wares[at].item)), w.Dreams.Wares[at].sand), w.CanBuyWare(at), () => w.BuyWare(at)); }
            if (w.CanGrow) Buy(Fill(T("ui.sand.burn"), w.Dreams.PracticeSand, Hundredths(w.GiftOf(w.Dreams.Practice))), w.CanBurnSand, w.BurnSand);
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.sand", Fill(T("ui.sand.text"), w.DreamSand), list);
        }
    }
}
