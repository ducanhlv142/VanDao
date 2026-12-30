using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    // The player's own book: four pages, the line being read, and the arrow toward the line being followed.
    public sealed partial class Hud
    {
        sealed class BookRowView { public RectTransform Box; public Image Back, Mark; public Text Words; public int Index; }
        const int BookRows = 11;
        const float BookWide = 1080, BookTall = 700, RowWide = 392, RowTall = 42, ReadWide = 588, ReadTall = 340;

        GameObject bookScreen;
        RectTransform[] pageTabs;
        Text[] pageTexts;
        BookRowView[] bookRows;
        RectTransform bookRail, bookThumb, followButton;
        Text bookEmpty, bookTitle, bookBody, bookWay, followText;
        int bookFirst;
        BookPage bookPageShown;
        bool bookWheeled;

        RectTransform guide, guideSpot, mapGoal;
        Text mapGoalName;

        static readonly Color BookNew = new Color(0.56f, 0.94f, 0.82f), BookPin = new Color(1, 0.84f, 0.42f);

        void BuildBook()
        {
            bookScreen = Screen("Book");
            RectTransform board = Panel("Board", bookScreen.transform, Centre, Centre, new Vector2(0, -8), new Vector2(BookWide, BookTall));
            Write(flow.T("ui.book"), board, TopMid, TopMid, new Vector2(0, -12), new Vector2(BookWide - 60, 48), 32, Paper, TextAnchor.MiddleCenter, title);
            pageTabs = new RectTransform[4];
            pageTexts = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                var page = (BookPage)i;
                pageTabs[i] = Box("Page", board, TopMid, TopMid, new Vector2((i - 1.5f) * 254, -68), new Vector2(246, 36), Color.white);
                pageTexts[i] = Write("", pageTabs[i], Centre, Centre, Vector2.zero, new Vector2(240, 34), 18, Paper, TextAnchor.MiddleCenter);
                Answer(pageTabs[i], () => { sound("ui"); bookWheeled = false; flow.TurnPage(page); });
            }

            bookRows = new BookRowView[BookRows];
            for (int i = 0; i < BookRows; i++)
            {
                RectTransform r = Box("Line", board, TopLeft, TopLeft, new Vector2(28, -122 - i * (RowTall + 4)), new Vector2(RowWide, RowTall), Color.white);
                var v = bookRows[i] = new BookRowView { Box = r, Back = r.GetComponent<Image>() };
                v.Mark = Box("mark", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), Vector2.one * 8, BookNew).GetComponent<Image>();
                v.Words = Write("", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(RowWide - 36, RowTall), 17, Paper, TextAnchor.MiddleLeft);
                v.Words.lineSpacing = 0.9f;
                // A click reads the line and a second one follows it. Pointing alone changes nothing: the way to the button leads across other lines.
                Answer(r, () => { sound("ui"); if (flow.BookRow == v.Index) flow.FollowLine(); else flow.PointLine(v.Index); });
            }
            float railTall = BookRows * (RowTall + 4) - 4;
            bookRail = Box("Rail", board, TopLeft, TopLeft, new Vector2(28 + RowWide + 6, -122), new Vector2(4, railTall), new Color(1, 1, 1, 0.08f));
            bookThumb = Box("Here", bookRail, TopLeft, TopLeft, Vector2.zero, new Vector2(4, 60), Bronze);
            Box("fold", board, TopLeft, TopLeft, new Vector2(446, -122), new Vector2(2, railTall), new Color(Bronze.r, Bronze.g, Bronze.b, 0.35f));

            bookEmpty = Write("", board, Centre, Centre, new Vector2(0, 0), new Vector2(620, 200), 20, new Color(0.80f, 0.78f, 0.70f), TextAnchor.MiddleCenter);
            bookTitle = Write("", board, TopLeft, TopLeft, new Vector2(466, -122), new Vector2(ReadWide, 34), 24, Bright, TextAnchor.UpperLeft, title);
            bookBody = Write("", board, TopLeft, TopLeft, new Vector2(466, -166), new Vector2(ReadWide, ReadTall), 19, Paper);
            bookWay = Write("", board, TopLeft, TopLeft, new Vector2(466, -166), new Vector2(ReadWide, 50), 18, Jade * 1.35f);
            followButton = Box("Follow", board, BottomLeft, BottomLeft, new Vector2(466, 66), new Vector2(300, 42), Color.white);
            followText = Write("", followButton, Centre, Centre, Vector2.zero, new Vector2(292, 38), 18, Paper, TextAnchor.MiddleCenter);
            Answer(followButton, () => { sound("ui"); flow.FollowLine(); });
            Write(flow.T("ui.book.keys"), board, BottomMid, BottomMid, new Vector2(0, 14), new Vector2(BookWide - 60, 26), 15, Bronze, TextAnchor.MiddleCenter);
        }

        void RenderBook()
        {
            if (bookPageShown != flow.BookPage) { bookPageShown = flow.BookPage; bookFirst = 0; bookWheeled = false; }
            for (int i = 0; i < 4; i++)
            {
                bool here = (int)flow.BookPage == i;
                pageTabs[i].GetComponent<Image>().color = here ? new Color(0.50f, 0.36f, 0.20f, 0.95f) : Inside(pageTabs[i]) ? new Color(0.20f, 0.18f, 0.26f, 0.95f) : new Color(0.07f, 0.07f, 0.12f, 0.88f);
                pageTexts[i].color = here ? Bright : Paper;
                int count = flow.CountOf((BookPage)i);
                Put(pageTexts[i], flow.T("ui.book.page." + ((BookPage)i).ToString().ToLowerInvariant()) + (count > 0 ? "   " + count : ""));
            }

            int n = flow.BookLines.Count;
            if (!bookWheeled)
            {
                if (flow.BookRow < bookFirst) bookFirst = flow.BookRow;
                if (flow.BookRow >= bookFirst + BookRows) bookFirst = flow.BookRow - BookRows + 1;
            }
            int last = Mathf.Max(0, n - BookRows);
            bookFirst = Mathf.Clamp(bookFirst, 0, last);
            string pinned = flow.World.Pinned;
            for (int i = 0; i < BookRows; i++)
            {
                BookRowView v = bookRows[i];
                v.Index = bookFirst + i;
                Show(v.Box.gameObject, v.Index < n);
                if (v.Index >= n) continue;
                BookEntry e = flow.BookLines[v.Index];
                bool here = v.Index == flow.BookRow, followed = e.Id == pinned;
                v.Back.color = here ? new Color(Bronze.r, Bronze.g, Bronze.b, 0.42f) : new Color(1, 1, 1, Inside(v.Box) ? 0.12f : 0.05f);
                Show(v.Mark.gameObject, followed || e.Fresh);
                v.Mark.color = followed ? BookPin : BookNew;
                v.Words.color = followed ? BookPin : here ? Bright : Paper;
                Put(v.Words, e.Title);
            }
            Show(bookRail.gameObject, last > 0);
            if (last > 0)
            {
                float whole = bookRail.sizeDelta.y, part = whole * BookRows / n;
                bookThumb.sizeDelta = new Vector2(4, part);
                bookThumb.anchoredPosition = new Vector2(0, -(whole - part) * bookFirst / last);
            }

            BookEntry read = flow.BookEntry;
            Show(bookEmpty.gameObject, read == null);
            Show(bookTitle.gameObject, read != null);
            Show(bookBody.gameObject, read != null);
            Show(bookWay.gameObject, read != null);
            Show(followButton.gameObject, flow.CanFollow(read));
            if (read == null) { Put(bookEmpty, flow.T("ui.book.empty." + flow.BookPage.ToString().ToLowerInvariant())); return; }
            Put(bookTitle, read.Title);
            Put(bookBody, read.Body);
            Put(bookWay, flow.GuideTo(read) ?? "");
            float y = -122 - bookTitle.preferredHeight - 12;
            bookBody.rectTransform.anchoredPosition = new Vector2(466, y);
            y -= bookBody.preferredHeight + 16;
            bookWay.rectTransform.anchoredPosition = new Vector2(466, y);
            bool on = read.Id == pinned;
            followButton.GetComponent<Image>().color = Inside(followButton) ? new Color(0.62f, 0.44f, 0.22f, 0.95f) : on ? new Color(0.20f, 0.18f, 0.26f, 0.95f) : new Color(0.50f, 0.36f, 0.20f, 0.85f);
            Put(followText, flow.T(on ? "ui.book.unfollow" : "ui.book.follow") + "   " + flow.KeyOf(Control.Interact, true));
        }

        // ---- the arrow ----

        void BuildGuide(Transform play)
        {
            guide = Mark("Guide", play, "#....|##...|###..|####.|#####|####.|###..|##...|#....", 5);
            guideSpot = Mark("GuideSpot", play, "#########|.#######.|..#####..|...###...|....#....", 4);
            Show(guide.gameObject, false);
            Show(guideSpot.gameObject, false);
        }

        /// <summary>A small sign of square dots with a dark rim, so that it reads on snow and at night.</summary>
        RectTransform Mark(string name, Transform parent, string dots, int size)
        {
            string[] rows = dots.Split('|');
            int wide = rows[0].Length + 2, tall = rows.Length + 2;
            var texture = new Texture2D(wide, tall, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            bool Dot(int x, int y) => x >= 0 && y >= 0 && y < rows.Length && x < rows[0].Length && rows[y][x] == '#';
            for (int y = 0; y < tall; y++)
                for (int x = 0; x < wide; x++)
                {
                    int c = x - 1, r = tall - 2 - y; // a texture starts at its lower edge
                    texture.SetPixel(x, y, Dot(c, r) ? Color.white : Dot(c - 1, r) || Dot(c + 1, r) || Dot(c, r - 1) || Dot(c, r + 1) ? new Color(0.10f, 0.07f, 0.10f, 0.9f) : Color.clear);
                }
            texture.Apply(false);
            RectTransform box = Box(name, parent, Centre, Centre, Vector2.zero, new Vector2(wide, tall) * size, BookPin);
            box.GetComponent<Image>().sprite = Sprite.Create(texture, new Rect(0, 0, wide, tall), Centre, 1);
            return box;
        }

        /// <summary>Over the spot while it is in sight, otherwise on a ring around the middle of the window, clear of the words and the globes.</summary>
        void RenderGuide()
        {
            Core.Vec2? to = flow.Screen == GameScreen.Play && !flow.World.InTrial ? flow.GuidePoint : null;
            bool seen = false;
            if (to is Core.Vec2 at)
            {
                Vector2 size = root.rect.size, s = stage.ShareOf(at.ToUnity()) - Centre;
                seen = Mathf.Abs(s.x) < 0.44f && s.y < 0.40f && s.y > -0.34f;
                var here = new Vector2(s.x * size.x, s.y * size.y);
                if (seen) guideSpot.anchoredPosition = here + new Vector2(0, 74 + Mathf.Round(Mathf.Sin(time * 4) * 2) * 3);
                else
                {
                    Vector2 way = here.sqrMagnitude < 1 ? Vector2.up : here.normalized;
                    float a = size.x * 0.36f, b = size.y * 0.29f, reach = 1 / Mathf.Sqrt(way.x * way.x / (a * a) + way.y * way.y / (b * b));
                    guide.anchoredPosition = way * (reach + Mathf.Round(Mathf.Sin(time * 4) * 2) * 2);
                    guide.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                }
            }
            Show(guide.gameObject, to != null && !seen);
            Show(guideSpot.gameObject, to != null && seen);
        }

        // ---- on the map ----

        void BuildMapGoal()
        {
            mapGoal = Mark("Goal", mapPaper, "#########|.#######.|..#####..|...###...|....#....", 3);
            mapGoal.anchorMin = mapGoal.anchorMax = Vector2.zero;
            mapGoal.pivot = BottomMid;
            mapGoalName = Write(flow.T("ui.book.map"), mapGoal, TopMid, BottomMid, new Vector2(0, 0), new Vector2(200, 22), 15, BookPin, TextAnchor.MiddleCenter);
        }

        void RenderMapGoal()
        {
            Core.Vec2? to = flow.GuideOnMap;
            Show(mapGoal.gameObject, to != null);
            if (!(to is Core.Vec2 at)) return;
            Vector2 p = at.ToUnity() * MapScale;
            mapGoal.SetAsLastSibling();
            mapGoal.anchoredPosition = p + new Vector2(0, 10 + (time % 1 < 0.5f ? 3 : 0));
            float half = mapGoalName.preferredWidth / 2 + 4;
            mapGoalName.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(p.x, half, Mathf.Max(half, mapPaper.sizeDelta.x - half)) - p.x, p.y + 50 > mapPaper.sizeDelta.y ? -62 : 0);
        }

        /// <summary>Null when every word of the open page has room.</summary>
        public string BookProblem()
        {
            foreach (BookRowView v in bookRows) if (v.Box.gameObject.activeInHierarchy && v.Words.preferredHeight > RowTall + 4) return "no room for the line: " + v.Words.text;
            if (bookWay.gameObject.activeInHierarchy && -bookWay.rectTransform.anchoredPosition.y + bookWay.preferredHeight > BookTall - 112) return "no room for: " + bookTitle.text;
            return null;
        }
    }
}
