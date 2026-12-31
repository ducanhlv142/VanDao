using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>What is said on the road, and the book of what is owed.</summary>
    public sealed partial class GameFlow
    {
        static string KindOf(ThreadKind k) => k.ToString().ToLowerInvariant();

        string RoadPrompt => World.BowlInReach is int bowl && bowl >= 0 ? T(bowl == 3 ? "ui.road.sleeve" : "ui.road.bowl") : T("ui.road.talk") + T(World.Road.Act.Text + ".who");
        bool RoadInReach => World.BowlInReach >= 0 || World.RoadNear >= 0;

        void TouchRoad() { if (World.BowlInReach >= 0) World.LiftBowl(); else OpenRoad(); }

        /// <summary>The one who stands there, or what has come of it so far when there is still something to answer.</summary>
        void OpenRoad() { RoadMeeting m = World.Road; RoadBoard(m, RoadWords(m.End == null ? m.Act.Text : m.End.Text), m.End == null ? m.Act.Options : m.End.Options); }

        void RoadBoard(RoadMeeting m, string text, List<RoadOption> options)
        {
            World w = World;
            var list = new List<TalkOption>();
            foreach (RoadOption x in options)
            {
                if (!w.CanAnswer(x)) continue;
                RoadOption picked = x;
                list.Add(new TalkOption { Text = T(x.Text), Pick = () => { Before now = Now; Open(GameScreen.Play); RoadEnd e = w.Answer(picked); if (e != null) ShowRoadEnd(m, e, now); } });
            }
            Board(m.Act.Text + ".who", text, list);
        }

        struct Before { public int Coins, Years, Day, Progress; }
        Before Now => new Before { Coins = World.Coins, Years = World.Years, Day = World.Day, Progress = World.Progress };

        void ShowRoadEnd(RoadMeeting m, RoadEnd e, Before was)
        {
            World w = World;
            string text = RoadWords(e.Text), got = "";
            void Got(string line) => got += (got == "" ? "" : " ") + line;
            if (e.Item != null) Got(Fill(T("ui.road.got"), NameOf(w.Goods.Find(e.Item))));
            if (e.Takes != null) Got(Fill(T("ui.road.lost"), NameOf(w.Goods.Find(e.Takes))));
            void By(int by, string key) { if (by != 0) Got(Fill(T("ui.road." + key + (by > 0 ? ".more" : ".less")), Math.Abs(by))); }
            By(w.Coins - was.Coins, "coins");
            By(e.Years, "years");
            if (e.Days > 0) Got(Fill(T("ui.road.days"), e.Days));
            if (w.Progress > was.Progress) Got(T("ui.road.practice"));
            if (got != "") text += "\n\n" + got;
            if (e.Options.Count == 0 && !m.Story.Repeats)
            {
                text += "\n\n" + T("ui.road." + (e.Next != null ? "tied." : "closed.") + KindOf(e.Kind));
                if (w.Heard.Add("ledger_known")) text += "\n\n" + T("ui.road.first");
            }
            RoadBoard(m, text, e.Options);
        }

        /// <summary>Whatever was just played is told as soon as nobody is in the middle of a blow.</summary>
        void RunRoad()
        {
            World.Wayfarers = Guided || RoadsAlive;
            if (!(World.HurtsOn = Settings.Hurts)) World.ForgetHurts();
            if (Screen != GameScreen.Play || !World.RoadWantsTelling) return;
            RoadMeeting m = World.Road;
            bool away = World.Place != m.Land;
            Before was = Now;
            RoadEnd e = World.HearRoad();
            ShowRoadEnd(m, e, was);
            if (away) { TalkLine = T("ui.road.elsewhere") + "\n\n" + TalkLine; }
        }
        /// <summary>For automatic runs that want to meet somebody.</summary>
        public bool RoadsAlive;

        string RoadTodo
        {
            get
            {
                World w = World;
                if (!w.RoadPlaying) return null;
                RoadMeeting m = w.Road;
                switch (m.Doing.Play)
                {
                    case RoadPlay.Duel: return w.ShadeHere ? Fill(T("ui.road.todo.duel"), T("ui.foe." + w.Foe.Id)) : null;
                    case RoadPlay.Chase: return Fill(T("ui.road.todo.chase"), Math.Max(0, (w.Karma.ChaseMs - (w.TimeMs - m.PhaseMs) + 999) / 1000));
                    case RoadPlay.Guard: return Fill(T("ui.road.todo.guard"), m.MotesLeft + m.Motes.FindAll(o => o.GoneMs == 0).Count, m.Harm);
                    case RoadPlay.Escort: return Fill(T("ui.road.todo.escort"), T("ui.mark." + m.GoalId), T("ui.dir." + w.DirectionTo(m.Goal)));
                    default: return T(w.BowlsStill ? "ui.road.todo.cups" : "ui.road.todo.cups_wait");
                }
            }
        }

        void SayFromRoad(GameEvent e)
        {
            World w = World;
            switch (e.Kind)
            {
                case EventKind.RoadNoticed: Message = RoadWords(e.Tag + ".bark"); MessageLeft = 6; break;
                case EventKind.RoadPlayed: if (e.Tag != "duel") Say("ui.road.play." + e.Tag, 6); break;
                case EventKind.RoadCalled: Say("ui.road.called", 3); break;
                case EventKind.RoadCut: Say("ui.road.cut", 3); break;
                case EventKind.MoteStruck: Say("ui.road.struck", 2); break;
                case EventKind.GraceShielded:
                    int nth = w.GracesSpent;
                    foreach (var kv in w.Closed) if (kv.Value == ThreadKind.Grace && --nth == 0) { Message = Fill(T("ui.road.grace_shield"), T("road." + kv.Key + ".name")); MessageLeft = 5; }
                    break;
            }
        }

        // ---- the book ----

        void OpenRoadBook(bool closed = false)
        {
            World w = World;
            if (w.Karma == null) return;
            if (w.TakeLastPage()) { Board("ui.road.ledger", T("ui.road.ledger.full") + "\n\n" + Fill(T("ui.road.got"), NameOf(w.Goods.Find(w.Karma.LastItem))), new List<TalkOption> { LedgerWay(true) }); return; }
            string text;
            if (closed)
            {
                text = "";
                foreach (var kv in w.Closed) text += (text == "" ? "" : "\n\n") + T("road." + kv.Key + ".name") + " (" + T("ui.road.kind." + KindOf(kv.Value)) + ")\n" + T("road." + kv.Key + ".closed");
            }
            else
            {
                text = w.RoadCount == 0 ? T("ui.road.ledger.empty") : T(w.Ties.Count == 0 ? "ui.road.ledger.none_open" : "ui.road.ledger.open");
                foreach (KarmaThread t in w.Ties) text += "\n\n" + T("ui.road.kind." + KindOf(t.Kind)) + ": " + T("road." + t.Story + "." + t.Act + ".owed");
                if (w.RoadCount > 0) text += "\n\n" + Fill(T("ui.road.ledger.count"), w.RoadCount) + " " + Fill(T("ui.road.ledger.closed"), w.Closed.Count, w.StoriesToClose);
                if (w.KarmaBolts > 0) text += "\n\n" + Fill(T("ui.road.storm"), w.Grudges, w.KarmaBolts);
                if (w.GracesLeft > 0) text += (w.KarmaBolts > 0 ? " " : "\n\n") + Fill(T("ui.road.storm_grace"), w.GracesLeft);
            }
            var list = new List<TalkOption>();
            if (closed || w.Closed.Count > 0) list.Add(LedgerWay(!closed));
            if (w.Fame != null) list.Add(new TalkOption { Text = T("ui.fame.open"), Pick = OpenFame });
            list.Add(new TalkOption { Text = T("ui.road.ledger.back"), Meant = true, Pick = () => Open(GameScreen.Play) });
            Board("ui.road.ledger", text, list);
        }
        TalkOption LedgerWay(bool closed) => new TalkOption { Text = T(closed ? "ui.road.ledger.see_closed" : "ui.road.ledger.see_open"), Pick = () => OpenRoadBook(closed) };
    }
}
