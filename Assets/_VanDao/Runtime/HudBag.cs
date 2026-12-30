using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    // One narrow panel at the right with two pages: what is worn and carried, and how it looks. The scene stays in sight beside it.
    public sealed partial class Hud
    {
        const float BagWidth = 500, BagLow = 196, Cell = 52, SmallCell = 46, CellStep = 51, WornTop = 58, WornStep = 62, BagTop = 336;
        const int BagRows = 5;

        sealed class ItemCell { public RectTransform Box; public Image Icon, Empty, Glow; public Text Count; public Item Shown; }

        static readonly GearSlot[] LeftSlots = { GearSlot.Head, GearSlot.Robe, GearSlot.Hands, GearSlot.Belt }, RightSlots = { GearSlot.Feet, GearSlot.Ring, GearSlot.Charm };

        GameObject bagScreen, gearPage;
        RectTransform bagPanel, detail;
        RawImage figure;
        Text gearTab, looksTab, bodyText, bagKeys, bagEmpty, looksText, detailName, detailText;
        readonly Dictionary<GearSlot, ItemCell> wornCells = new Dictionary<GearSlot, ItemCell>();
        RectTransform bagSort;
        const float WornTopLine = -WornTop - 4 * WornStep - 4;
        int bagRow; // the first row in sight, when there are more than fit
        Item bagFollowed;
        readonly ItemCell[] bagCells = new ItemCell[BagRows * GameFlow.BagColumns];

        ItemCell MakeCell(Transform parent, Vector2 at, string empty, float size = Cell)
        {
            RectTransform r = Box("Cell", parent, TopLeft, TopLeft, at, Vector2.one * size);
            var c = new ItemCell { Box = r };
            Answer(r, () => ClickCell(c), () => { if (c.Shown != null) flow.PointAt(c.Shown); }, () => { sound("ui"); flow.OpenItemMenu(c.Shown); });
            Art("slot_plate", r, Vector2.zero, size);
            if (empty != null) { c.Empty = Art(empty, r, Vector2.zero, size * 0.52f); c.Empty.color = new Color(1, 1, 1, 0.13f); }
            c.Icon = Art("item_weapon_plain", r, Vector2.zero, size - 8);
            c.Glow = Art("slot_glow", r, Vector2.zero, size);
            c.Glow.color = Bright;
            c.Count = Write("", r, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-6, 3), new Vector2(40, 18), 14, Paper, TextAnchor.LowerRight);
            return c;
        }

        void BuildBag()
        {
            bagScreen = Screen("Bag");
            bagPanel = Panel("Board", bagScreen.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18, BagLow), new Vector2(BagWidth, 560));
            gearTab = Write(flow.T("ui.bag"), bagPanel, TopLeft, TopLeft, new Vector2(20, -8), new Vector2(225, 40), 26, Paper, TextAnchor.MiddleCenter, title);
            looksTab = Write(flow.T("ui.wardrobe"), bagPanel, TopLeft, TopLeft, new Vector2(255, -8), new Vector2(225, 40), 26, Paper, TextAnchor.MiddleCenter, title);
            Answer(gearTab.rectTransform, () => { sound("ui"); flow.TurnBoard(GameScreen.Bag); });
            Answer(looksTab.rectTransform, () => { sound("ui"); flow.TurnBoard(GameScreen.Wardrobe); });
            figure = Picture(bagPanel, Vector2.zero, new Vector2(190, 206));
            figure.rectTransform.anchorMin = figure.rectTransform.anchorMax = figure.rectTransform.pivot = new Vector2(0.5f, 1);
            RectTransform page = Box("Gear", bagPanel, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(page, 0);
            gearPage = page.gameObject;
            bodyText = Write("", page, TopLeft, TopLeft, new Vector2(20, -WornTop), new Vector2(104, 260), 13, Paper);
            bodyText.lineSpacing = 0.94f;
            for (int i = 0; i < LeftSlots.Length; i++) AddWorn(page, LeftSlots[i], new Vector2(136, -WornTop - i * WornStep));
            for (int i = 0; i < RightSlots.Length; i++) AddWorn(page, RightSlots[i], new Vector2(BagWidth - 24 - Cell, -WornTop - i * WornStep));
            AddWorn(page, GearSlot.Weapon, new Vector2(FigureX - Cell / 2, -WornTop - 3 * WornStep - 6));
            for (int i = 0; i < bagCells.Length; i++) bagCells[i] = MakeCell(page, new Vector2(21 + i % GameFlow.BagColumns * CellStep, -BagTop - i / GameFlow.BagColumns * CellStep), null, SmallCell);
            bagEmpty = Write(flow.T("ui.bag.empty"), page, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -WornTop - 4 * WornStep - 6), new Vector2(400, 22), 14, Dull, TextAnchor.MiddleCenter);
            bagSort = Box("Sort", page, TopRight, TopRight, new Vector2(-24, WornTopLine), new Vector2(84, 24), Color.white);
            Write(flow.T("ui.bag.sort"), bagSort, Centre, Centre, Vector2.zero, new Vector2(82, 22), 14, Paper, TextAnchor.MiddleCenter);
            Answer(bagSort, () => { sound("ui"); flow.SortBag(); });
            bagKeys = Write("", bagPanel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(BagWidth - 40, 44), 15, Bronze, TextAnchor.LowerCenter);
            looksText = Write("", bagPanel, TopLeft, TopLeft, new Vector2(34, -340), new Vector2(BagWidth - 68, 100), 18, Paper);

            detail = Panel("Detail", bagScreen.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18 - BagWidth - 8, BagLow), new Vector2(316, 200));
            detailName = Write("", detail, TopLeft, TopLeft, new Vector2(16, -12), new Vector2(284, 30), 21, Bright, TextAnchor.UpperLeft, title);
            detailText = Write("", detail, TopLeft, TopLeft, new Vector2(16, -44), new Vector2(284, 100), 15, Paper);
        }

        /// <summary>Middle of the figure on the page of gear, between the two rows of slots.</summary>
        const float FigureX = (136 + Cell + BagWidth - 24 - Cell) / 2;

        void AddWorn(Transform page, GearSlot s, Vector2 at) => wornCells[s] = MakeCell(page, at, "slot_" + s.ToString().ToLowerInvariant());

        void Fill(ItemCell c, Item i, int count)
        {
            if (c.Shown != i)
            {
                c.Shown = i;
                if (i != null) c.Icon.sprite = stage.bank.Get(i.Def.Icon);
            }
            Show(c.Icon.gameObject, i != null);
            if (c.Empty != null) Show(c.Empty.gameObject, i == null);
            Show(c.Glow.gameObject, i != null && i == flow.PickedItem);
            Put(c.Count, count > 1 ? count.ToString() : "");
        }

        void RenderBag()
        {
            bool gear = flow.Screen == GameScreen.Bag;
            Show(gearPage, gear);
            Show(looksText.gameObject, !gear);
            gearTab.color = gear ? Bright : Inside(gearTab.rectTransform) ? Paper : Dull;
            looksTab.color = !gear ? Bright : Inside(looksTab.rectTransform) ? Paper : Dull;
            portraits.ShowSelf(flow, time, !gear);
            figure.texture = portraits.Picture;
            figure.rectTransform.anchoredPosition = new Vector2(gear ? FigureX - BagWidth / 2 : 0, -WornTop + 2);
            figure.rectTransform.sizeDelta = gear ? new Vector2(190, 190) : new Vector2(270, 270);

            if (!gear)
            {
                Show(detail.gameObject, false);
                AppearanceRecipe a = flow.Session.Appearance;
                Put(looksText, (flow.PlayerName == null ? "" : flow.T("ui.wardrobe.name") + flow.PlayerName + "\n") + flow.T("ui.wardrobe.outer") + flow.T("part." + flow.Catalog.ResolvePart("outer", a.OuterId)) + "\n" + flow.T("ui.wardrobe.hair") + flow.T("part." + flow.Catalog.ResolvePart("hair", a.HairId))
                    + "\n" + flow.T("ui.wardrobe.skin") + flow.T(Wardrobe.SkinOf(flow.Catalog, a).Id)
                    + "\n" + flow.T("ui.wardrobe.robe") + flow.ShownLine(GearSlot.Robe) + "\n" + flow.T("ui.wardrobe.head") + flow.ShownLine(GearSlot.Head) + (flow.PlayerName == null ? "\n" + flow.T("ui.wardrobe.nameless") : ""));
                Put(bagKeys, flow.T("ui.wardrobe.note"));
                bagPanel.sizeDelta = new Vector2(BagWidth, 340 + looksText.preferredHeight + 16 + bagKeys.preferredHeight + 14);
                return;
            }

            Put(bodyText, flow.BodyLine);
            foreach (KeyValuePair<GearSlot, ItemCell> kv in wornCells) Fill(kv.Value, flow.World.Worn(kv.Key), 1);
            List<Item> carried = flow.Unworn;
            int rows = (carried.Count + GameFlow.BagColumns - 1) / GameFlow.BagColumns, rowsUsed = Mathf.Clamp(rows, 2, BagRows);
            if (bagFollowed != flow.PickedItem)
            {
                bagFollowed = flow.PickedItem;
                int row = carried.IndexOf(bagFollowed) / GameFlow.BagColumns;
                if (carried.Contains(bagFollowed)) bagRow = Mathf.Clamp(bagRow, row - BagRows + 1, row);
            }
            bagRow = Mathf.Clamp(bagRow, 0, Mathf.Max(0, rows - BagRows));
            int first = bagRow * GameFlow.BagColumns;
            for (int i = 0; i < bagCells.Length; i++)
            {
                bool there = i < rowsUsed * GameFlow.BagColumns;
                Show(bagCells[i].Box.gameObject, there);
                if (there) Fill(bagCells[i], first + i < carried.Count ? carried[first + i] : null, first + i < carried.Count ? flow.CountOf(carried[first + i]) : 0);
            }
            Show(bagEmpty.gameObject, carried.Count == 0 || rows > BagRows);
            Put(bagEmpty, carried.Count == 0 ? flow.T("ui.bag.empty") : flow.T("ui.bag.more") + (bagRow + 1) + "–" + (bagRow + BagRows) + " / " + rows);
            bagSort.GetComponent<Image>().color = new Color(1, 1, 1, Inside(bagSort) ? 0.18f : 0.07f);
            Put(bagKeys, flow.T(flow.Guided ? "ui.bag.keys.menu" : "ui.bag.keys"));
            bagPanel.sizeDelta = new Vector2(BagWidth, BagTop + rowsUsed * CellStep + 8 + bagKeys.preferredHeight + 14);

            Item picked = flow.PickedItem;
            Show(detail.gameObject, picked != null);
            if (picked == null) return;
            Put(detailName, flow.NameOf(picked.Def));
            Put(detailText, flow.DetailOf(picked));
            float name = detailName.preferredHeight;
            detailText.rectTransform.anchoredPosition = new Vector2(16, -14 - name);
            detail.sizeDelta = new Vector2(316, 14 + name + detailText.preferredHeight + 16);
        }

        /// <summary>By whole rows; down is positive.</summary>
        public void ScrollBag(int rows) => bagRow += rows; // kept within the bag when it is drawn

        public float BagHeight => bagPanel.sizeDelta.y;

        /// <summary>For the automatic run: null when both boxes stay on the narrowest window and no word leaves its place.</summary>
        public string BagProblem()
        {
            if (BagLow + bagPanel.sizeDelta.y > 890) return "the panel is " + bagPanel.sizeDelta.y + " tall";
            if (flow.Screen != GameScreen.Bag) return null;
            if (BagLow + detail.sizeDelta.y > 890) return "the words about " + flow.PickedItem.Def.Id + " are " + detail.sizeDelta.y + " tall";
            if (18 + BagWidth + 8 + 316 > 1190) return "too wide for the window";
            if (flow.Unworn.Contains(flow.PickedItem) && !System.Array.Exists(bagCells, c => c.Box.gameObject.activeSelf && c.Shown == flow.PickedItem)) return flow.PickedItem.Def.Id + " is out of sight";
            return bodyText.preferredHeight > BagTop - WornTop ? "the numbers are " + bodyText.preferredHeight + " tall" : null;
        }
    }
}
