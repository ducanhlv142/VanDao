using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    // What is being called out in the market, and the stone on the bench.
    public sealed partial class Hud
    {
        // ---- the sale ----

        GameObject salePanel;
        Image saleIcon;
        Text saleName, saleWorth, salePrice, saleLeader;
        Image[] saleCalls, guestMarks;
        Text[] guestNames;
        RectTransform saleLower, saleTime;
        const float SaleWide = 540, SaleTimeWide = 414;
        static readonly Color CalledOut = new Color(0.95f, 0.36f, 0.28f), Greenish = new Color(0.56f, 0.94f, 0.70f);

        void BuildSale(Transform play)
        {
            RectTransform p = Panel("Sale", play, TopMid, TopMid, new Vector2(40, -14), new Vector2(SaleWide, 186));
            salePanel = p.gameObject;
            Image plate = Art("slot_plate", p, Vector2.zero, 84);
            saleIcon = Art("item_weapon_plain", p, Vector2.zero, 72);
            foreach (Image one in new[] { plate, saleIcon }) { one.rectTransform.anchorMin = one.rectTransform.anchorMax = TopLeft; one.rectTransform.anchoredPosition = new Vector2(58, -58); }
            saleName = Write("", p, TopLeft, TopLeft, new Vector2(112, -12), new Vector2(260, 28), 20, Bright, TextAnchor.MiddleLeft, title);
            saleWorth = Write("", p, TopLeft, TopLeft, new Vector2(112, -42), new Vector2(260, 46), 13, Paper);
            salePrice = Write("", p, TopRight, TopRight, new Vector2(-16, -10), new Vector2(150, 32), 24, Bright, TextAnchor.MiddleRight, title);
            saleLeader = Write("", p, TopRight, TopRight, new Vector2(-16, -42), new Vector2(150, 24), 15, Paper, TextAnchor.MiddleRight);
            saleCalls = new Image[3];
            for (int i = 0; i < 3; i++) saleCalls[i] = Box("Call", p, TopRight, TopRight, new Vector2(-16 - (2 - i) * 22, -72), new Vector2(16, 16), Color.white).GetComponent<Image>();
            saleLower = Box("Lower", p, TopLeft, TopLeft, Vector2.zero, new Vector2(SaleWide, 90)); // sinks when a thing does a lot
            Box("Track", saleLower, TopLeft, TopLeft, new Vector2(110, 0), new Vector2(SaleTimeWide, 8), new Color(0, 0, 0, 0.4f));
            saleTime = Box("Time", saleLower, TopLeft, TopLeft, new Vector2(110, 0), new Vector2(SaleTimeWide, 8), Bronze);
            guestMarks = new Image[World.MarketSeats.Length];
            guestNames = new Text[guestMarks.Length];
            for (int i = 0; i < guestMarks.Length; i++)
            {
                float x = 18 + i * 102;
                guestMarks[i] = Box("Guest", saleLower, TopLeft, TopLeft, new Vector2(x, -18), new Vector2(96, 54), Color.white).GetComponent<Image>();
                guestNames[i] = Write("", guestMarks[i].transform, Centre, Centre, Vector2.zero, new Vector2(94, 50), 14, Paper, TextAnchor.MiddleCenter);
            }
        }

        void RenderSale(float dt)
        {
            World w = flow.World;
            Show(salePanel, w.SaleOn);
            if (!w.SaleOn) return;
            MarketNight n = w.Night;
            MarketLot l = n.Lot;
            saleIcon.sprite = stage.bank.Get(l.Def.Icon);
            Put(saleName, flow.LotName(l));
            Put(saleWorth, flow.LotShort(l));
            float low = Mathf.Max(100, 50 + saleWorth.preferredHeight);
            saleLower.anchoredPosition = new Vector2(0, -low);
            ((RectTransform)salePanel.transform).sizeDelta = new Vector2(SaleWide, low + 86);
            bool sold = n.Phase == SalePhase.Sold, mine = n.Leader == World.PlayerId;
            Put(salePrice, flow.T("ui.trade.purse").Replace("{0}", (n.Leader == null ? l.Base : n.Price).ToString()));
            Put(saleLeader, n.Leader == null ? flow.T(sold ? "ui.market.hud.unsold" : "ui.market.hud.from") : flow.GuestName(n.Leader));
            saleLeader.color = mine ? Greenish : Paper;
            for (int i = 0; i < 3; i++) saleCalls[i].color = sold || i < n.Calls ? CalledOut : new Color(1, 1, 1, 0.14f);
            // How long until nobody may say anything any more.
            float left = n.Phase == SalePhase.Open ? 1 - Mathf.Clamp01((w.TimeMs - n.LastBidMs) / (3f * w.Market.CallMs)) : sold ? 0 : 1;
            saleTime.sizeDelta = new Vector2(SaleTimeWide * left, 8);
            saleTime.GetComponent<Image>().color = n.Calls >= 2 ? CalledOut : Bronze;
            for (int i = 0; i < guestMarks.Length; i++)
            {
                Show(guestMarks[i].gameObject, i < n.Guests.Count);
                if (i >= n.Guests.Count) continue;
                MarketGuest g = n.Guests[i];
                bool leads = n.Leader == g.Def.Id;
                int sign = w.SignOf(g);
                Put(guestNames[i], flow.GuestName(g.Def.Id) + "\n" + flow.T(leads ? "ui.market.sign.lead" : "ui.market.sign." + sign));
                guestNames[i].color = leads ? Bright : sign == 0 ? Dull : Paper;
                guestMarks[i].color = leads ? new Color(0.72f, 0.26f, 0.22f, 0.75f) : new Color(Bronze.r, Bronze.g, Bronze.b, 0.06f + 0.16f * sign);
            }
        }

        // ---- the bench ----

        sealed class StoneView { public Image Skin, Ink, Edge; public Text Number; }
        const int MostCells = 54;
        const float CellSize = 78;
        GameObject stoneScreen;
        RectTransform stoneBoard, stoneGrid, stoneButton;
        StoneView[] stoneViews;
        Text stoneStrokes, stoneMarks, stoneNote, stoneKeys, stoneButtonText;
        static readonly Color[] DustInk = { new Color(0.62f, 0.58f, 0.66f, 0.5f), new Color(0.80f, 0.90f, 0.82f), new Color(0.62f, 0.94f, 0.74f), new Color(0.99f, 0.90f, 0.52f), new Color(1, 0.70f, 0.40f), new Color(1, 0.50f, 0.42f) };

        void BuildStone()
        {
            stoneScreen = Screen("Stone");
            stoneBoard = Panel("Board", stoneScreen.transform, Centre, Centre, Vector2.zero, new Vector2(760, 720));
            Write(flow.T("ui.market.stone"), stoneBoard, TopLeft, TopLeft, new Vector2(30, -14), new Vector2(400, 44), 28, Paper, TextAnchor.MiddleLeft, title);
            stoneStrokes = Write("", stoneBoard, TopRight, TopRight, new Vector2(-30, -18), new Vector2(300, 36), 21, Bright, TextAnchor.MiddleRight, title);
            stoneMarks = Write("", stoneBoard, TopMid, TopMid, new Vector2(0, -62), new Vector2(700, 26), 17, Paper, TextAnchor.MiddleCenter);
            stoneGrid = Box("Stone", stoneBoard, TopMid, TopMid, new Vector2(0, -98), new Vector2(8 * CellSize, 5 * CellSize));
            stoneViews = new StoneView[MostCells];
            for (int i = 0; i < MostCells; i++)
            {
                RectTransform r = Box("Cell", stoneGrid, TopLeft, TopLeft, Vector2.zero, Vector2.one * CellSize, new Color(0, 0, 0, 0));
                var v = stoneViews[i] = new StoneView { Edge = r.GetComponent<Image>() };
                v.Skin = Art("stone_skin_0", r, Vector2.zero, CellSize - 6);
                v.Ink = Art("stone_ink", r, Vector2.zero, CellSize - 6);
                v.Number = Write("", r, Centre, Centre, Vector2.zero, Vector2.one * CellSize, 32, Paper, TextAnchor.MiddleCenter, title);
                int cell = i;
                Answer(r, () => flow.ChipStone(cell), () => flow.PointStone(cell), () => { sound("ui"); flow.MarkStone(cell); });
            }
            stoneNote = Write("", stoneBoard, BottomMid, BottomMid, new Vector2(0, 104), new Vector2(700, 74), 18, new Color(0.96f, 0.86f, 0.66f), TextAnchor.MiddleCenter);
            stoneButton = Box("Saw", stoneBoard, BottomMid, BottomMid, new Vector2(0, 50), new Vector2(330, 46), Color.white);
            stoneButtonText = Write("", stoneButton, Centre, Centre, Vector2.zero, new Vector2(320, 42), 20, Paper, TextAnchor.MiddleCenter, title);
            Answer(stoneButton, () => { sound("ui"); flow.SawStone(); });
            stoneKeys = Write("", stoneBoard, BottomMid, BottomMid, new Vector2(0, 14), new Vector2(740, 24), 14, Bronze, TextAnchor.MiddleCenter);
        }

        void RenderStone()
        {
            StoneCut s = flow.World.Night?.Stone;
            if (s == null) return;
            stoneGrid.sizeDelta = new Vector2(s.Wide * CellSize, s.High * CellSize);
            for (int i = 0; i < stoneViews.Length; i++)
            {
                StoneView v = stoneViews[i];
                bool there = i < s.Cells;
                Show(v.Edge.gameObject, there);
                if (!there) continue;
                v.Edge.rectTransform.anchoredPosition = new Vector2(i % s.Wide * CellSize, -(i / s.Wide) * CellSize);
                bool open = s.IsOpen(i), jade = s.ShowsJade(i), marked = s.IsMarked(i), wrong = s.Sawn && marked && !jade;
                int near = open && !jade ? s.Around(i) : 0;
                v.Skin.sprite = stage.bank.Get(jade ? open ? "stone_cracked" : "stone_jade" : open ? near > 0 ? "stone_green" : "stone_dust" : "stone_skin_" + (i * 7 + i / s.Wide) % 3);
                v.Skin.color = s.Sawn && jade && !open && !marked ? new Color(0.6f, 0.6f, 0.6f) : Color.white; // what was in there and nobody said so
                v.Ink.enabled = marked;
                if (marked) v.Ink.sprite = stage.bank.Get(wrong ? "stone_wrong" : "stone_ink");
                Put(v.Number, open && !jade ? near == 0 ? "·" : near.ToString() : "");
                v.Number.color = DustInk[Mathf.Min(near, DustInk.Length - 1)];
                v.Edge.color = !s.Sawn && i == flow.StoneCell ? Bright : new Color(0, 0, 0, 0);
            }
            Put(stoneStrokes, flow.T("ui.market.stone.strokes").Replace("{0}", s.Strokes.ToString()));
            Put(stoneMarks, flow.T("ui.market.stone.marks").Replace("{0}", s.Marks.ToString()).Replace("{1}", s.Def.Least.ToString()).Replace("{2}", s.Def.Most.ToString()));
            Put(stoneNote, flow.StoneNote);
            Put(stoneButtonText, flow.T(s.Sawn ? "ui.market.stone.close" : "ui.market.stone.saw"));
            stoneButton.GetComponent<Image>().color = Inside(stoneButton) ? new Color(0.72f, 0.52f, 0.28f, 0.95f) : new Color(0.50f, 0.36f, 0.20f, 0.95f);
            Put(stoneKeys, flow.T("ui.market.stone.keys"));
        }
    }
}
