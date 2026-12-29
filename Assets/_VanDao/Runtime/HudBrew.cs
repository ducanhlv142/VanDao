using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The gauge over a furnace: how hot it is, how hot the pill wants it, how far the turn has come and how foul the smoke is.</summary>
    public sealed partial class Hud
    {
        const float GaugeWide = 420, GaugeHigh = 26;
        static readonly Color FireCold = new Color(0.40f, 0.52f, 0.66f), FireHot = new Color(0.96f, 0.42f, 0.22f), FireRight = new Color(1, 0.84f, 0.42f);

        GameObject brewPanel;
        RectTransform brewBand, brewNeedle;
        Image brewBandImage, brewNeedleImage;
        readonly Image[] brewTurns = new Image[3];
        Bar brewTurn, brewFoul;
        Text brewLine, brewName;

        void BuildBrew(Transform play)
        {
            RectTransform p = Panel("Brew", play, Centre, Centre, new Vector2(0, 225), new Vector2(GaugeWide + 48, 142));
            brewPanel = p.gameObject;
            brewName = Write("", p, TopLeft, TopLeft, new Vector2(24, -10), new Vector2(300, 26), 18, Bronze);
            for (int i = 0; i < 3; i++) brewTurns[i] = Box("turn", p, TopRight, Centre, new Vector2(-34 - (2 - i) * 24, -23), new Vector2(15, 15), Color.white).GetComponent<Image>();
            RectTransform back = Box("gauge", p, TopMid, TopMid, new Vector2(0, -42), new Vector2(GaugeWide, GaugeHigh), new Color(0.12f, 0.10f, 0.17f));
            Box("too hot", back, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(GaugeWide * 0.08f, GaugeHigh), new Color(0.55f, 0.13f, 0.12f));
            brewBand = Box("wanted", back, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, GaugeHigh - 4), Color.white);
            brewBandImage = brewBand.GetComponent<Image>();
            RectTransform shade = Box("needle edge", back, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, GaugeHigh + 12), new Color(0.055f, 0.045f, 0.10f));
            brewNeedle = shade;
            brewNeedleImage = Box("needle", shade, Centre, Centre, Vector2.zero, new Vector2(6, GaugeHigh + 8), Color.white).GetComponent<Image>();
            Write(flow.T("ui.brew.turns"), p, TopLeft, TopLeft, new Vector2(24, -78), new Vector2(80, 22), 14, Paper);
            brewTurn = MakeBar(p, TopLeft, TopLeft, new Vector2(86, -80), new Vector2(120, 9), FireRight);
            Write(flow.T("ui.brew.foul"), p, TopLeft, TopLeft, new Vector2(238, -78), new Vector2(80, 22), 14, Paper);
            brewFoul = MakeBar(p, TopLeft, TopLeft, new Vector2(308, -80), new Vector2(120, 9), new Color(0.55f, 0.40f, 0.62f));
            brewLine = Write("", p, BottomMid, BottomMid, new Vector2(0, 9), new Vector2(GaugeWide + 20, 26), 18, Paper, TextAnchor.MiddleCenter);
            Show(brewPanel, false);
        }

        void RenderBrew()
        {
            Brewing b = flow.World.Batch;
            bool on = b != null && flow.Screen == GameScreen.Play;
            Show(brewPanel, on);
            if (!on) return;
            const float Unit = GaugeWide / Brewing.Burst;
            Put(brewName, flow.NameOf(flow.World.Goods.Find(b.Pill.Id)));
            brewBand.anchoredPosition = new Vector2(b.Center * Unit, 0);
            brewBand.sizeDelta = new Vector2(b.Half * 2 * Unit, GaugeHigh - 4);
            brewBandImage.color = new Color(FireRight.r, FireRight.g, FireRight.b, b.InBand ? 0.85f : 0.42f);
            brewNeedle.anchoredPosition = new Vector2(Mathf.Clamp(b.Heat, 0, Brewing.Burst) * Unit, 0);
            brewNeedleImage.color = b.InBand ? Color.white : b.Heat > b.Center ? FireHot : FireCold;
            for (int i = 0; i < 3; i++) brewTurns[i].color = i < b.Turns ? FireRight : new Color(0.28f, 0.24f, 0.34f);
            Set(brewTurn, b.InBandMs / (float)flow.World.Alchemy.TurnMs);
            Set(brewFoul, b.FoulMs / (float)b.FoulLimit);
            Put(brewLine, flow.BrewLine);
            brewLine.color = b.Gust != 0 ? FireRight : Paper;
        }
    }
}
