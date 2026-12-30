using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    // The little menu of one thing in the bag, and the board of a trader.
    public sealed partial class Hud
    {
        // ---- the menu of one thing ----

        sealed class EntryView { public RectTransform Box; public Image Back; public Text Words, Why; }
        const float EntryWide = 290;
        GameObject itemScreen;
        RectTransform itemBoard;
        Text itemName;
        EntryView[] entryViews;
        ItemMenu menuShown;

        void BuildItemMenu()
        {
            itemScreen = Screen("Item");
            itemBoard = Panel("Menu", itemScreen.transform, BottomLeft, TopLeft, Vector2.zero, new Vector2(EntryWide + 16, 200));
            itemName = Write("", itemBoard, TopLeft, TopLeft, new Vector2(16, -8), new Vector2(EntryWide - 14, 26), 18, Bright, TextAnchor.MiddleLeft, title);
            entryViews = new EntryView[5];
            for (int i = 0; i < entryViews.Length; i++)
            {
                RectTransform r = Box("Entry", itemBoard, TopLeft, TopLeft, Vector2.zero, new Vector2(EntryWide, 32), Color.white);
                entryViews[i] = new EntryView
                {
                    Box = r, Back = r.GetComponent<Image>(),
                    Words = Write("", r, TopLeft, TopLeft, new Vector2(10, -5), new Vector2(EntryWide - 20, 24), 17, Paper),
                    Why = Write("", r, TopLeft, TopLeft, new Vector2(10, -28), new Vector2(EntryWide - 20, 20), 13, new Color(0.78f, 0.70f, 0.62f))
                };
                int row = i;
                Answer(r, () => { sound("ui"); flow.PickItemMenu(row); }, () => flow.PointItemMenu(row), null, 1);
            }
        }

        void RenderItemMenu()
        {
            ItemMenu m = flow.ItemMenu;
            Show(itemScreen, m != null);
            if (m == null) { menuShown = null; return; }
            Put(itemName, flow.NameOf(m.Item.Def));
            float y = 8 + itemName.preferredHeight + 6;
            itemName.rectTransform.sizeDelta = new Vector2(EntryWide - 14, itemName.preferredHeight);
            for (int i = 0; i < entryViews.Length; i++)
            {
                EntryView v = entryViews[i];
                Show(v.Box.gameObject, i < m.Entries.Count);
                if (i >= m.Entries.Count) continue;
                MenuEntry e = m.Entries[i];
                Put(v.Words, e.Text);
                Put(v.Why, e.Open ? "" : e.Why);
                float tall = Mathf.Max(24, v.Words.preferredHeight) + (e.Open ? 0 : v.Why.preferredHeight) + 9;
                v.Why.rectTransform.anchoredPosition = new Vector2(10, -5 - Mathf.Max(22, v.Words.preferredHeight));
                v.Words.rectTransform.sizeDelta = new Vector2(EntryWide - 20, Mathf.Max(24, v.Words.preferredHeight));
                if (!e.Open) v.Why.rectTransform.sizeDelta = new Vector2(EntryWide - 20, v.Why.preferredHeight);
                v.Box.anchoredPosition = new Vector2(8, -y);
                v.Box.sizeDelta = new Vector2(EntryWide, tall);
                v.Back.color = i == m.Row ? new Color(Bronze.r, Bronze.g, Bronze.b, 0.42f) : new Color(1, 1, 1, 0.05f);
                v.Words.color = e.Open ? Paper : Dull;
                y += tall + 3;
            }
            itemBoard.sizeDelta = new Vector2(EntryWide + 16, y + 6);
            if (menuShown == m) return;
            menuShown = m;
            // Beside the thing itself, whether the mouse or the keyboard asked.
            Vector2 at = root.rect.size / 2;
            foreach (ItemCell c in EveryCell()) if (c.Box.gameObject.activeInHierarchy && c.Shown == m.Item)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, RectTransformUtility.WorldToScreenPoint(null, c.Box.position), null, out at);
                at += root.rect.size / 2 + new Vector2(c.Box.rect.width * 0.8f, -c.Box.rect.height * 0.8f);
            }
            at.x = Mathf.Clamp(at.x, 10, root.rect.width - itemBoard.sizeDelta.x - 10);
            at.y = Mathf.Clamp(at.y, itemBoard.sizeDelta.y + 10, root.rect.height - 10);
            itemBoard.anchoredPosition = at;
        }

        IEnumerable<ItemCell> EveryCell()
        {
            foreach (ItemCell c in wornCells.Values) yield return c;
            foreach (ItemCell c in bagCells) yield return c;
        }

        /// <summary>A thing to wear is put on or off at once; what would be used up asks first, through its menu.</summary>
        void ClickCell(ItemCell c)
        {
            if (c.Shown == null) return;
            sound("ui");
            flow.PointAt(c.Shown);
            if (c.Shown.Def.Slot != null) flow.UsePicked(); else flow.OpenItemMenu(c.Shown);
        }

        // ---- a trader ----

        sealed class TradeView { public RectTransform Box; public Image Back, Icon; public Text Name, Why, Price; }
        const int TradeRows = 9;
        const float TradeHigh = 60;
        GameObject tradeScreen;
        RectTransform[] tradeTabs;
        Text[] tradeTabTexts;
        TradeView[] tradeViews;
        Text tradeTitle, tradePurse, tradeNone, tradeKeys, tradeNote, tradeName, tradeDetail;
        RectTransform tradeButton;
        Text tradeButtonText;
        int tradeFirst;
        bool tradeWheeled;

        void BuildTrade()
        {
            tradeScreen = Screen("Trade");
            RectTransform board = Panel("Board", tradeScreen.transform, Centre, Centre, Vector2.zero, new Vector2(1060, 770));
            tradeTitle = Write("", board, TopLeft, TopLeft, new Vector2(28, -14), new Vector2(620, 44), 30, Paper, TextAnchor.MiddleLeft, title);
            tradePurse = Write("", board, TopRight, TopRight, new Vector2(-28, -18), new Vector2(300, 36), 23, Bright, TextAnchor.MiddleRight, title);
            tradeTabs = new RectTransform[2];
            tradeTabTexts = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                bool selling = i == 1;
                tradeTabs[i] = Box("Tab", board, TopLeft, TopLeft, new Vector2(28 + i * 156, -68), new Vector2(150, 38), Color.white);
                tradeTabTexts[i] = Write(flow.T(selling ? "ui.trade.sell" : "ui.trade.buy"), tradeTabs[i], Centre, Centre, Vector2.zero, new Vector2(146, 36), 20, Paper, TextAnchor.MiddleCenter, title);
                Answer(tradeTabs[i], () => { sound("ui"); flow.TurnTrade(selling); });
            }
            tradeViews = new TradeView[TradeRows];
            for (int i = 0; i < TradeRows; i++)
            {
                RectTransform r = Box("Row", board, TopLeft, TopLeft, new Vector2(28, -116 - i * TradeHigh), new Vector2(600, TradeHigh - 5), Color.white);
                var v = tradeViews[i] = new TradeView { Box = r, Back = r.GetComponent<Image>() };
                Image plate = Art("slot_plate", r, Vector2.zero, 48);
                v.Icon = Art("item_weapon_plain", r, Vector2.zero, 42);
                foreach (Image one in new[] { plate, v.Icon }) { one.rectTransform.anchorMin = one.rectTransform.anchorMax = new Vector2(0, 0.5f); one.rectTransform.anchoredPosition = new Vector2(32, 0); }
                v.Name = Write("", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(66, 0), new Vector2(390, 26), 19, Paper, TextAnchor.MiddleLeft);
                v.Why = Write("", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(66, -13), new Vector2(400, 20), 13, new Color(0.82f, 0.66f, 0.56f), TextAnchor.MiddleLeft);
                v.Price = Write("", r, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(130, 26), 19, Bright, TextAnchor.MiddleRight);
                int row = i;
                Answer(r, () => { if (flow.TradeRow == tradeFirst + row) return; flow.PointTrade(tradeFirst + row); }, () => flow.PointTrade(tradeFirst + row), () => { sound("ui"); flow.Deal(tradeFirst + row); });
            }
            tradeNone = Write("", board, TopLeft, TopLeft, new Vector2(28, -150), new Vector2(600, 40), 19, Dull, TextAnchor.MiddleCenter);
            RectTransform side = Box("Side", board, TopLeft, TopLeft, new Vector2(646, -68), new Vector2(386, 586), new Color(0, 0, 0, 0.26f));
            tradeName = Write("", side, TopLeft, TopLeft, new Vector2(18, -14), new Vector2(350, 60), 23, Bright, TextAnchor.UpperLeft, title);
            tradeDetail = Write("", side, TopLeft, TopLeft, new Vector2(18, -56), new Vector2(350, 440), 16, Paper);
            tradeButton = Box("Deal", side, BottomMid, BottomMid, new Vector2(0, 16), new Vector2(350, 48), Color.white);
            tradeButtonText = Write("", tradeButton, Centre, Centre, Vector2.zero, new Vector2(340, 44), 21, Paper, TextAnchor.MiddleCenter, title);
            Answer(tradeButton, () => { sound("ui"); flow.Deal(flow.TradeRow); });
            tradeNote = Write("", board, BottomMid, BottomMid, new Vector2(0, 44), new Vector2(1000, 50), 17, new Color(0.96f, 0.86f, 0.66f), TextAnchor.MiddleCenter);
            tradeKeys = Write("", board, BottomMid, BottomMid, new Vector2(0, 14), new Vector2(1000, 24), 15, Bronze, TextAnchor.MiddleCenter);
        }

        void RenderTrade()
        {
            IReadOnlyList<TradeLine> all = flow.TradeLines;
            Put(tradeTitle, flow.SpeakerName + (flow.SpeakerRole == null ? "" : ", " + flow.SpeakerRole));
            Put(tradePurse, flow.T("ui.trade.purse").Replace("{0}", flow.World.Coins.ToString()));
            for (int i = 0; i < 2; i++)
            {
                bool here = flow.Selling == (i == 1);
                tradeTabs[i].GetComponent<Image>().color = here ? new Color(Bronze.r, Bronze.g, Bronze.b, 0.40f) : new Color(1, 1, 1, Inside(tradeTabs[i]) ? 0.12f : 0.05f);
                tradeTabTexts[i].color = here ? Bright : Paper;
            }
            if (!tradeWheeled) { if (flow.TradeRow < tradeFirst) tradeFirst = flow.TradeRow; if (flow.TradeRow > tradeFirst + TradeRows - 1) tradeFirst = flow.TradeRow - TradeRows + 1; }
            tradeFirst = Mathf.Clamp(tradeFirst, 0, Mathf.Max(0, all.Count - TradeRows));
            for (int i = 0; i < TradeRows; i++)
            {
                TradeView v = tradeViews[i];
                bool there = tradeFirst + i < all.Count;
                Show(v.Box.gameObject, there);
                if (!there) continue;
                TradeLine l = all[tradeFirst + i];
                bool here = tradeFirst + i == flow.TradeRow;
                v.Back.color = here ? new Color(Bronze.r, Bronze.g, Bronze.b, 0.32f) : new Color(1, 1, 1, 0.05f);
                v.Icon.sprite = stage.bank.Get(l.Def.Icon);
                v.Icon.color = l.Why == null ? Color.white : new Color(1, 1, 1, 0.45f);
                Put(v.Name, flow.NameOf(l.Def) + (l.Count > 1 ? "  ×" + l.Count : "") + (l.Item != null && flow.World.IsWorn(l.Item) ? "  · " + flow.T("ui.bag.worn").ToLower() : ""));
                Put(v.Why, l.Why ?? "");
                v.Name.color = l.Why == null ? Paper : Dull;
                v.Name.rectTransform.anchoredPosition = new Vector2(66, l.Why == null ? 0 : 9);
                Put(v.Price, l.Price > 0 ? l.Price.ToString() : "");
                v.Price.color = l.Why == null ? Bright : Dull;
            }
            Show(tradeNone.gameObject, all.Count == 0);
            Put(tradeNone, flow.T(flow.Selling ? "ui.trade.none.sell" : "ui.trade.none.buy") + (all.Count > TradeRows ? "" : ""));
            TradeLine lit = flow.TradeRow < all.Count ? all[flow.TradeRow] : null;
            Put(tradeName, lit == null ? "" : flow.NameOf(lit.Def));
            Put(tradeDetail, lit == null ? "" : flow.TradeDetail(lit));
            tradeDetail.rectTransform.anchoredPosition = new Vector2(18, -22 - tradeName.preferredHeight);
            Show(tradeButton.gameObject, lit != null);
            string verb = flow.T(flow.Selling ? "ui.trade.sell" : "ui.trade.buy");
            if (lit != null)
            {
                tradeButton.GetComponent<Image>().color = lit.Why != null ? new Color(1, 1, 1, 0.05f) : Inside(tradeButton) ? new Color(0.72f, 0.52f, 0.28f, 0.95f) : new Color(0.50f, 0.36f, 0.20f, 0.95f);
                tradeButtonText.color = lit.Why == null ? Paper : Dull;
                Put(tradeButtonText, verb + (lit.Price > 0 ? "   " + flow.T("ui.trade.purse").Replace("{0}", lit.Price.ToString()) : ""));
            }
            Put(tradeNote, flow.TradeNote);
            Put(tradeKeys, flow.T("ui.trade.keys").Replace("{0}", verb));
        }
    }
}
