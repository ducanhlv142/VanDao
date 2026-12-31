using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    // The stage: how a bout stands, and who is still on the list.
    public sealed partial class Hud
    {
        GameObject boutPanel, treePanel;
        Text boutLeft, boutRight, boutMiddle;
        RectTransform[] boutBars;
        Image[] boutFills;
        Text[] treeNames;
        Image[] treeBoxes;
        const float BoutWide = 640, BarWide = 270, TreeStep = 34;

        void BuildArena(Transform play)
        {
            RectTransform p = Panel("Bout", play, TopMid, TopMid, new Vector2(0, -76), new Vector2(BoutWide, 78));
            boutPanel = p.gameObject;
            boutLeft = Write("", p, TopLeft, TopLeft, new Vector2(16, -8), new Vector2(BarWide, 26), 18, Bright, TextAnchor.MiddleLeft, title);
            boutRight = Write("", p, TopRight, TopRight, new Vector2(-16, -8), new Vector2(BarWide, 26), 18, Bright, TextAnchor.MiddleRight, title);
            boutMiddle = Write("", p, BottomMid, BottomMid, new Vector2(0, 6), new Vector2(BoutWide - 20, 24), 15, Paper, TextAnchor.MiddleCenter);
            boutBars = new RectTransform[2];
            boutFills = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                Vector2 corner = i == 0 ? TopLeft : TopRight, at = new Vector2(i == 0 ? 16 : -16, -36);
                boutBars[i] = Box("Track", p, corner, corner, at, new Vector2(BarWide, 9), new Color(0, 0, 0, 0.45f));
                RectTransform fill = Box("Left", p, corner, corner, at, new Vector2(BarWide, 9), Bronze);
                boutFills[i] = fill.GetComponent<Image>();
            }
            // Eight, four, two, one. It stands where the errand line does not.
            RectTransform t = Panel("Tree", play, TopRight, TopRight, new Vector2(-16, -230), new Vector2(560, 8 * TreeStep + 20));
            treePanel = t.gameObject;
            treeNames = new Text[15];
            treeBoxes = new Image[15];
            for (int i = 0; i < 15; i++)
            {
                int round = i < 8 ? 0 : i < 12 ? 1 : i < 14 ? 2 : 3, nth = i - (round == 0 ? 0 : round == 1 ? 8 : round == 2 ? 12 : 14), span = 1 << round;
                treeBoxes[i] = Box("Name", t, TopLeft, TopLeft, new Vector2(10 + round * 136, -10 - (nth * span + (span - 1) / 2f) * TreeStep), new Vector2(130, TreeStep - 5), Color.white).GetComponent<Image>();
                treeNames[i] = Write("", treeBoxes[i].transform, Centre, Centre, Vector2.zero, new Vector2(126, TreeStep - 6), 14, Paper, TextAnchor.MiddleCenter);
            }
        }

        void RenderArena()
        {
            World w = flow.World;
            ArenaDay c = w.AtArena ? w.Contest : null;
            StageBout show = c?.Show;
            bool own = c != null && c.Phase == ArenaPhase.Fight, counts = c != null && c.Rule == ArenaRule.Touch;
            Show(boutPanel, own || show != null);
            if (boutPanel.activeSelf)
            {
                var r = (RectTransform)boutPanel.transform; // the one who faces the player has a bar of their own above
                r.anchoredPosition = new Vector2(0, own ? -74 : -16);
                r.sizeDelta = new Vector2(own ? 300 : BoutWide, own ? 34 : 78);
                foreach (Text name in new[] { boutLeft, boutRight }) Show(name.gameObject, !own);
                for (int i = 0; i < 2; i++) { Show(boutBars[i].gameObject, !own); Show(boutFills[i].gameObject, !own); }
            }
            if (show != null)
            {
                Put(boutLeft, flow.ArenaName(show.A.Who.Id));
                Put(boutRight, flow.ArenaName(show.B.Who.Id));
                Fill(0, show.A.Left);
                Fill(1, show.B.Left);
                ArenaMatch m = c.Now;
                string line = Score(counts ? show.A.Touches : show.B.Outs, counts ? show.B.Touches : show.A.Outs, counts);
                if (m != null && m.Stake > 0) line += "   ·   " + flow.T("ui.arena.bet.on").Replace("{0}", m.Stake.ToString()).Replace("{1}", flow.ArenaName(m.StakeOn.Id));
                Put(boutMiddle, line);
            }
            else if (own) Put(boutMiddle, Score(counts ? c.MyTouches : c.FoeOuts, counts ? c.FoeTouches : c.MyOuts, counts));
            bool tree = c != null && !own && show == null && flow.Screen == GameScreen.Play && Core.Vec2.Distance(w.PlayerPos, World.RollAt) < 3.2f;
            Show(treePanel, tree);
            if (!tree) return;
            for (int i = 0; i < 15; i++)
            {
                int round = i < 8 ? 0 : i < 12 ? 1 : i < 14 ? 2 : 3, nth = i - (round == 0 ? 0 : round == 1 ? 8 : round == 2 ? 12 : 14);
                ArenaEntrant e = Standing(c, round, nth);
                bool beaten = e != null && round < 3 && e.Wins <= round && e.Out;
                Put(treeNames[i], e == null ? "" : flow.ArenaName(e.Id));
                treeNames[i].color = e == null ? Dull : beaten ? Dull : e.IsPlayer ? Greenish : Bright;
                treeBoxes[i].color = new Color(Bronze.r, Bronze.g, Bronze.b, e == null ? 0.05f : beaten ? 0.08f : 0.24f);
            }
        }
        void Fill(int i, float share) { share = Mathf.Clamp01(share); boutFills[i].rectTransform.sizeDelta = new Vector2(BarWide * share, 9); boutFills[i].color = share < 0.3f ? CalledOut : Bronze; }
        string Score(int left, int right, bool touches) => flow.T(touches ? "ui.arena.hud.touches" : "ui.arena.hud.outs").Replace("{0}", left.ToString()).Replace("{1}", right.ToString());

        /// <summary>Who stood in that place when that round began: the order of the list never changes, so nobody jumps about.</summary>
        static ArenaEntrant Standing(ArenaDay c, int round, int nth)
        {
            if (round == 0) return c.List[nth];
            int span = 1 << round;
            for (int i = nth * span; i < (nth + 1) * span; i++) if (c.List[i].Wins >= round) return c.List[i];
            return null;
        }
    }
}
