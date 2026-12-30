using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;
using Input = VanDao.Core.GameAction;

namespace VanDao
{
    // The title, the pause menu, the pages of saves, the settings, what was said before, and the questions asked before a loss.
    public sealed partial class Hud
    {
        // ---- things a mouse can press ----

        /// <summary>One place on the screen that answers the mouse. A higher layer hides the lower ones from it.</summary>
        sealed class Hot { public RectTransform Box; public Action Point, Click, Right; public int Layer; }
        readonly List<Hot> hots = new List<Hot>();
        Hot Answer(RectTransform box, Action click, Action point = null, Action right = null, int layer = 0) { var h = new Hot { Box = box, Click = click, Point = point, Right = right, Layer = layer }; hots.Add(h); return h; }
        int TopLayer => flow.Asking != null ? 2 : flow.ItemMenu != null ? 1 : 0;

        Hot Under()
        {
            for (int i = hots.Count - 1; i >= 0; i--) if (hots[i].Layer == TopLayer && hots[i].Box.gameObject.activeInHierarchy && Inside(hots[i].Box)) return hots[i];
            return null;
        }

        /// <summary>The mouse on whatever board is open. True when nothing further should hear of it.</summary>
        public bool Mouse(Vector2 at, bool moved, bool left, bool right, bool held)
        {
            Pointer = at;
            if (flow.Screen == GameScreen.Play) return false;
            int layer = TopLayer;
            if (held && layer == 0 && SlideUnder()) return true;
            Hot h = Under();
            if (h != null && (moved || left || right)) h.Point?.Invoke();
            if (left && h?.Click != null) { h.Click(); return true; }
            if (right && h?.Right != null) { h.Right(); return true; }
            if (layer == 1 && (left || right)) { flow.CloseItemMenu(); return true; } // anywhere else closes the little menu
            return layer > 0 || h != null && (left || right);
        }

        // ---- a column of large lines ----

        sealed class Line { public RectTransform Box; public Image Back, Mark; public Text Name, Hint; }
        const int MostLines = 9;

        Line[] MakeLines(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 at, float wide, float high, int points, TextAnchor align)
        {
            var lines = new Line[MostLines];
            for (int i = 0; i < lines.Length; i++)
            {
                RectTransform r = Box("Line", parent, anchor, pivot, at + new Vector2(0, -i * high), new Vector2(wide, high - 6), Color.white);
                var l = lines[i] = new Line { Box = r, Back = r.GetComponent<Image>() };
                l.Back.sprite = Fade;
                l.Mark = Box("mark", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(4, high - 14), Bright).GetComponent<Image>();
                l.Name = Write("", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(wide - 30, high), points, Paper, align, title);
                l.Hint = Write("", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, -high * 0.36f), new Vector2(wide + 160, 20), 14, new Color(0.80f, 0.78f, 0.70f), TextAnchor.MiddleLeft);
                int row = i;
                Answer(r, () => { sound("ui"); flow.PickMenu(row); }, () => flow.PointMenu(row));
            }
            return lines;
        }

        void ShowLines(Line[] lines)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                Line l = lines[i];
                bool there = i < flow.Menu.Count;
                Show(l.Box.gameObject, there);
                if (!there) continue;
                MenuEntry e = flow.Menu[i];
                bool here = i == flow.MenuRow, two = e.Hint != "";
                l.Back.color = here ? new Color(0.62f, 0.44f, 0.22f, e.Open ? 0.62f : 0.26f) : new Color(0.04f, 0.05f, 0.10f, 0.30f);
                Show(l.Mark.gameObject, here);
                l.Name.color = !e.Open ? new Color(0.66f, 0.67f, 0.73f, 0.78f) : here ? new Color(1, 0.94f, 0.78f) : Paper;
                l.Name.rectTransform.anchoredPosition = new Vector2(here ? 30 : 22, two ? 9 : 0);
                l.Hint.rectTransform.anchoredPosition = new Vector2(here ? 32 : 24, -15);
                Put(l.Name, e.Text);
                Put(l.Hint, e.Hint);
            }
        }

        Sprite fade;
        /// <summary>Solid at the left, nothing at the right.</summary>
        Sprite Fade
        {
            get
            {
                if (fade != null) return fade;
                var t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { name = "fade", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                for (int x = 0; x < 64; x++) t.SetPixel(x, 0, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, Mathf.Max(0, x / 63f - 0.25f) / 0.75f)));
                t.Apply();
                return fade = Sprite.Create(t, new Rect(0, 0, 64, 1), Vector2.one / 2);
            }
        }

        Sprite rise;
        /// <summary>Solid below, nothing above. Lies behind words that stand on the scene itself.</summary>
        Sprite Rise
        {
            get
            {
                if (rise != null) return rise;
                var t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { name = "rise", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                for (int y = 0; y < 64; y++) t.SetPixel(0, y, new Color(1, 1, 1, Mathf.SmoothStep(1, 0, Mathf.Max(0, y / 63f - 0.38f) / 0.62f)));
                t.Apply();
                return rise = Sprite.Create(t, new Rect(0, 0, 1, 64), Vector2.one / 2);
            }
        }

        // ---- the title ----

        GameObject titleScreen;
        RectTransform titleFront, titleDim;
        RawImage titlePicture;
        Texture2D titleTexture;
        TitleArt.Scene scene;
        Task painting;
        Look titleLook;
        SaveCard titleCard;
        bool titleReady;
        float titleShown, titleNext, lean, titleClock;
        uint[] titleRows;
        Line[] titleLines, pauseLines;
        Text pauseWho, titleHint, pauseTitle;
        Action<string> sound = s => { };
        /// <summary>For the small sounds of the boards.</summary>
        public void Ring(Action<string> play) => sound = play;

        void BuildMenus()
        {
            titleScreen = Screen("Title");
            RectTransform night = Box("Night", titleScreen.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.07f));
            Stretch(night, 0);
            titlePicture = Picture(titleScreen.transform, Vector2.zero, new Vector2(TitleArt.W, TitleArt.H) * 2);
            titlePicture.material = stage.bank.crisp;
            Show(titlePicture.gameObject, false);
            titleFront = Box("Front", titleScreen.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(titleFront, 0);
            titleDim = Box("Dim", titleScreen.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.07f, 0.62f));
            Stretch(titleDim, 0);
            RectTransform shade = Box("Shade", titleFront, Vector2.zero, new Vector2(0, 0.5f), Vector2.zero, new Vector2(760, 0), new Color(0.02f, 0.03f, 0.08f, 0.72f));
            shade.anchorMax = new Vector2(0, 1); shade.sizeDelta = new Vector2(760, 0); shade.anchoredPosition = Vector2.zero; shade.pivot = new Vector2(0, 0.5f);
            shade.GetComponent<Image>().sprite = Fade;
            string[] name = flow.T("ui.title").Split('–');
            Write(name[0].Trim(), titleFront, new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -86), new Vector2(620, 110), 92, new Color(1, 0.95f, 0.82f), TextAnchor.MiddleLeft, title);
            if (name.Length > 1) Write(name[1].Trim(), titleFront, new Vector2(0, 1), new Vector2(0, 1), new Vector2(92, -192), new Vector2(620, 50), 36, new Color(0.94f, 0.72f, 0.42f), TextAnchor.MiddleLeft, title);
            Box("Rule", titleFront, new Vector2(0, 1), new Vector2(0, 1), new Vector2(92, -250), new Vector2(300, 2), new Color(0.94f, 0.72f, 0.42f)).GetComponent<Image>().sprite = Fade;
            titleLines = MakeLines(titleFront, new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -306), 430, 66, 29, TextAnchor.MiddleLeft);
            titleHint = Write("", titleFront, Vector2.zero, Vector2.zero, new Vector2(92, 34), new Vector2(700, 24), 15, new Color(0.78f, 0.80f, 0.82f), TextAnchor.MiddleLeft);

            pause = Screen("Pause");
            shade = Box("Shade", pause.transform, Vector2.zero, new Vector2(0, 0.5f), Vector2.zero, new Vector2(820, 0), new Color(0.02f, 0.03f, 0.08f, 0.86f));
            shade.anchorMax = new Vector2(0, 1); shade.sizeDelta = new Vector2(820, 0); shade.anchoredPosition = Vector2.zero; shade.pivot = new Vector2(0, 0.5f);
            shade.GetComponent<Image>().sprite = Fade;
            pauseTitle = Write("", pause.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(92, -92), new Vector2(620, 64), 50, new Color(1, 0.95f, 0.82f), TextAnchor.MiddleLeft, title);
            pauseWho = Write("", pause.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(94, -160), new Vector2(640, 60), 18, new Color(0.94f, 0.80f, 0.56f), TextAnchor.UpperLeft);
            pauseLines = MakeLines(pause.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -244), 430, 60, 27, TextAnchor.MiddleLeft);
        }

        void RenderTitle(float dt)
        {
            bool front = flow.Screen == GameScreen.Title;
            Show(titleFront.gameObject, front);
            Show(titleDim.gameObject, !front);
            if (front) ShowLines(titleLines);
            Put(titleHint, flow.T("ui.menu.keys"));
            titleClock += dt;
            // The latest person stands in the bow; somebody new stands there in what everybody starts in.
            if (titleCard != flow.Latest || titleLook.Hair == null) { titleCard = flow.Latest; titleLook = Wardrobe.Player(flow.Catalog, titleCard?.Look ?? new AppearanceRecipe()); }
            float to = Mathf.Clamp(Pointer.x / Mathf.Max(1, UnityEngine.Screen.width) * 2 - 1, -1, 1);
            lean = Mathf.Lerp(lean, to, 1 - Mathf.Exp(-3 * dt));
            if (painting != null && painting.IsCompleted)
            {
                if (painting.IsFaulted) { Debug.LogException(painting.Exception); titleNext = float.MaxValue; } // the menu works without its picture
                else ShowTitle();
                painting = null;
            }
            if (painting == null && titleClock >= titleNext)
            {
                titleNext = titleClock + 1 / 14f;
                Look look = titleLook;
                float clock = titleClock, side = lean;
                painting = Task.Run(() => { if (scene == null) scene = new TitleArt.Scene(); scene.Paint(look, clock, side); }); // beside the game, so the menu never waits for it
            }
            Show(titlePicture.gameObject, titleReady);
            if (titleReady || titleClock > 2) titleShown = Mathf.Min(1, titleShown + dt / 0.8f); // never waits for the picture for ever
            if (titleShown < 1) { Show(cover.gameObject, true); cover.color = new Color(0.02f, 0.03f, 0.055f, 1 - titleShown); } // it comes up out of the dark
            float k = Mathf.Max(root.rect.height / TitleArt.H, root.rect.width / TitleArt.W);
            titlePicture.rectTransform.sizeDelta = new Vector2(TitleArt.W, TitleArt.H) * k;
        }

        void ShowTitle()
        {
            if (titleTexture == null)
            {
                titleTexture = new Texture2D(TitleArt.W, TitleArt.H, TextureFormat.BGRA32, false) { name = "title", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                titleRows = new uint[TitleArt.W * TitleArt.H];
                titlePicture.texture = titleTexture;
            }
            for (int y = 0; y < TitleArt.H; y++) Array.Copy(scene.Px, y * TitleArt.W, titleRows, (TitleArt.H - 1 - y) * TitleArt.W, TitleArt.W); // a texture starts at its lower edge
            titleTexture.SetPixelData(titleRows, 0);
            titleTexture.Apply(false);
            titleReady = true;
        }

        void RenderPause()
        {
            Put(pauseTitle, flow.T(flow.Screen == GameScreen.Fallen ? "ui.menu.fallen" : "ui.pause"));
            World w = flow.World;
            Put(pauseWho, (flow.PlayerName == null ? "" : flow.PlayerName + "  ·  ") + flow.RealmName(w.Realm) + "\n" + flow.T("place." + w.Place) + "  ·  " + flow.T("ui.slot.day").Replace("{0}", (w.Day + 1).ToString()));
            ShowLines(pauseLines);
        }

        // ---- the pages of saves ----

        sealed class CardView { public RectTransform Box; public Image Back; public Text Slot, Name, Where, Time; }
        GameObject slotsScreen;
        CardView[] cardViews;
        Text slotsTitle, slotsKeys;
        RawImage cardFigure;

        void BuildSlots()
        {
            slotsScreen = Screen("Slots");
            RectTransform board = Panel("Board", slotsScreen.transform, Centre, Centre, Vector2.zero, new Vector2(1080, 756));
            slotsTitle = Write("", board, TopMid, TopMid, new Vector2(0, -14), new Vector2(900, 48), 34, Paper, TextAnchor.MiddleCenter, title);
            slotsKeys = Write("", board, BottomMid, BottomMid, new Vector2(0, 14), new Vector2(1000, 24), 16, Bronze, TextAnchor.MiddleCenter);
            cardFigure = Picture(board, new Vector2(382, -4), new Vector2(330, 470));
            cardFigure.uvRect = new Rect(0.15f, 0, 0.70f, 1);
            cardViews = new CardView[GameFlow.SaveSlots + GameFlow.AutoSlots];
            for (int i = 0; i < cardViews.Length; i++)
            {
                RectTransform r = Box("Card", board, TopLeft, TopLeft, new Vector2(24, -72 - i * 78), new Vector2(700, 72), Color.white);
                cardViews[i] = new CardView
                {
                    Box = r, Back = r.GetComponent<Image>(),
                    Slot = Write("", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(84, 30), 18, Bronze, TextAnchor.MiddleLeft),
                    Name = Write("", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(106, 13), new Vector2(380, 32), 23, Paper, TextAnchor.MiddleLeft, title),
                    Where = Write("", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(107, -15), new Vector2(400, 24), 15, new Color(0.78f, 0.78f, 0.76f), TextAnchor.MiddleLeft),
                    Time = Write("", r, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(200, 48), 15, new Color(0.78f, 0.78f, 0.76f), TextAnchor.MiddleRight)
                };
                int row = i;
                Answer(r, () => { sound("ui"); flow.PickCard(row); }, () => flow.PointCard(row), () => flow.EraseCard(row));
            }
        }

        void RenderSlots()
        {
            Put(slotsTitle, flow.T(flow.SavingNow ? "ui.slots.save" : "ui.slots.load"));
            Put(slotsKeys, flow.T(flow.SavingNow ? "ui.slots.keys.save" : "ui.slots.keys.load"));
            for (int i = 0; i < cardViews.Length; i++)
            {
                CardView v = cardViews[i];
                bool there = i < flow.ShownCards.Count;
                Show(v.Box.gameObject, there);
                if (!there) continue;
                SaveCard c = flow.ShownCards[i];
                v.Back.color = i == flow.CardRow ? new Color(Bronze.r, Bronze.g, Bronze.b, 0.34f) : new Color(1, 1, 1, c.Exists ? 0.07f : 0.03f);
                v.Name.color = !c.Exists || c.Broken ? Dull : Paper;
                Put(v.Slot, flow.CardTitle(c));
                Put(v.Name, flow.CardName(c));
                Put(v.Where, flow.CardWhere(c));
                Put(v.Time, flow.CardTime(c));
                v.Name.rectTransform.anchoredPosition = new Vector2(106, v.Where.text == "" ? 0 : 13);
            }
            SaveCard lit = flow.CardRow < flow.ShownCards.Count ? flow.ShownCards[flow.CardRow] : null;
            bool somebody = lit != null && lit.Exists && !lit.Broken;
            Show(cardFigure.gameObject, somebody);
            if (somebody) { portraits.ShowLook(Wardrobe.Player(flow.Catalog, lit.Look), time); cardFigure.texture = portraits.Picture; }
        }

        // ---- settings ----

        sealed class SetRow { public RectTransform Box, Track, Knob, Less, More; public Image Back; public Text Name, Value; public RectTransform[] Keys; public Image[] KeyBacks; public Text[] KeyTexts; public Text[] Arrows; public int Index; }
        const int SetRows = 14;
        const float SetHigh = 38, SetWide = 940;
        GameObject settingsScreen;
        SetRow[] setRows;
        RectTransform[] setTabs;
        Text[] setTabTexts;
        Text setNote, setKeys;
        int setFirst;
        SettingsTab setPage;
        RectTransform setScroll;

        void BuildSettings()
        {
            settingsScreen = Screen("Settings");
            RectTransform board = Panel("Board", settingsScreen.transform, Centre, Centre, Vector2.zero, new Vector2(1000, 780));
            Write(flow.T("ui.set.title"), board, TopMid, TopMid, new Vector2(0, -12), new Vector2(700, 46), 34, Paper, TextAnchor.MiddleCenter, title);
            setTabs = new RectTransform[4];
            setTabTexts = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                var tab = (SettingsTab)i;
                setTabs[i] = Box("Tab", board, TopLeft, TopLeft, new Vector2(30 + i * 236, -66), new Vector2(230, 42), new Color(1, 1, 1, 0.05f));
                setTabTexts[i] = Write(flow.T("ui.set.tab." + tab), setTabs[i], Centre, Centre, Vector2.zero, new Vector2(220, 40), 21, Paper, TextAnchor.MiddleCenter, title);
                Answer(setTabs[i], () => { sound("ui"); flow.TurnTo(tab); });
            }
            setRows = new SetRow[SetRows];
            for (int i = 0; i < SetRows; i++)
            {
                RectTransform r = Box("Row", board, TopLeft, TopLeft, new Vector2(30, -122 - i * SetHigh), new Vector2(SetWide - 14, SetHigh - 4), Color.white);
                var v = setRows[i] = new SetRow { Box = r, Back = r.GetComponent<Image>(), Keys = new RectTransform[2], KeyBacks = new Image[2], KeyTexts = new Text[2], Arrows = new Text[2] };
                v.Name = Write("", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(400, 30), 19, Paper, TextAnchor.MiddleLeft);
                v.Value = Write("", r, new Vector2(1, 0.5f), Centre, new Vector2(-230, 0), new Vector2(240, 30), 19, new Color(0.96f, 0.86f, 0.66f), TextAnchor.MiddleCenter);
                v.Track = Box("track", r, new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(-400, 0), new Vector2(270, 8), new Color(1, 1, 1, 0.16f));
                v.Knob = Box("full", v.Track, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(100, 8), new Color(0.90f, 0.70f, 0.40f));
                Box("knob", v.Knob, new Vector2(1, 0.5f), Centre, Vector2.zero, new Vector2(10, 20), new Color(1, 0.90f, 0.66f));
                v.Less = Box("less", r, new Vector2(1, 0.5f), Centre, new Vector2(-366, 0), new Vector2(40, 32));
                v.More = Box("more", r, new Vector2(1, 0.5f), Centre, new Vector2(-94, 0), new Vector2(40, 32));
                v.Arrows[0] = Write("‹", v.Less, Centre, Centre, new Vector2(0, 2), new Vector2(40, 34), 28, Bronze, TextAnchor.MiddleCenter);
                v.Arrows[1] = Write("›", v.More, Centre, Centre, new Vector2(0, 2), new Vector2(40, 34), 28, Bronze, TextAnchor.MiddleCenter);
                int row = i;
                Answer(r, () => { if (flow.SettingRows[setRows[row].Index] is SettingRow s && !s.Header && s.Control == null && s.Fill < 0) { sound("ui"); flow.TurnSetting(0); } }, () => { if (!Inside(setRows[row].Keys[0]) && !Inside(setRows[row].Keys[1])) flow.PointSetting(setRows[row].Index, flow.KeyPlace); });
                Answer(v.Less, () => { sound("ui"); flow.TurnSetting(-1); }, () => flow.PointSetting(setRows[row].Index));
                Answer(v.More, () => { sound("ui"); flow.TurnSetting(1); }, () => flow.PointSetting(setRows[row].Index));
                for (int k = 0; k < 2; k++)
                {
                    int place = k;
                    v.Keys[k] = Box("key", r, new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(-418 + k * 204, 0), new Vector2(196, 30), Color.white);
                    v.KeyBacks[k] = v.Keys[k].GetComponent<Image>();
                    v.KeyTexts[k] = Write("", v.Keys[k], Centre, Centre, Vector2.zero, new Vector2(192, 28), 17, Paper, TextAnchor.MiddleCenter);
                    Answer(v.Keys[k], () => { sound("ui"); flow.PointSetting(setRows[row].Index, place); flow.TurnSetting(0); }, () => flow.PointSetting(setRows[row].Index, place), () => flow.ClearKey());
                }
            }
            RectTransform rail = Box("Rail", board, TopLeft, TopLeft, new Vector2(30 + SetWide - 6, -122), new Vector2(4, SetRows * SetHigh - 4), new Color(1, 1, 1, 0.08f));
            setScroll = Box("Here", rail, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(4, 60), Bronze);
            setNote = Write("", board, BottomMid, BottomMid, new Vector2(0, 52), new Vector2(940, 54), 17, new Color(0.96f, 0.86f, 0.66f), TextAnchor.MiddleCenter);
            setKeys = Write("", board, BottomMid, BottomMid, new Vector2(0, 16), new Vector2(940, 24), 15, Bronze, TextAnchor.MiddleCenter);
        }

        void RenderSettings()
        {
            List<SettingRow> all = flow.SettingRows;
            if (setPage != flow.SettingsPage) { setPage = flow.SettingsPage; setFirst = 0; }
            int last = Mathf.Max(0, all.Count - SetRows);
            if (!wheeled) { if (flow.SettingsRow < setFirst + 1) setFirst = Mathf.Max(0, flow.SettingsRow - 1); if (flow.SettingsRow > setFirst + SetRows - 1) setFirst = flow.SettingsRow - SetRows + 1; }
            setFirst = Mathf.Clamp(setFirst, 0, last);
            for (int i = 0; i < 4; i++)
            {
                bool here = (int)flow.SettingsPage == i;
                setTabs[i].GetComponent<Image>().color = here ? new Color(Bronze.r, Bronze.g, Bronze.b, 0.40f) : new Color(1, 1, 1, Inside(setTabs[i]) ? 0.12f : 0.05f);
                setTabTexts[i].color = here ? Bright : Paper;
            }
            for (int i = 0; i < SetRows; i++)
            {
                SetRow v = setRows[i];
                bool there = setFirst + i < all.Count;
                Show(v.Box.gameObject, there);
                if (!there) continue;
                v.Index = setFirst + i;
                SettingRow r = all[v.Index];
                bool here = v.Index == flow.SettingsRow, keys = r.Control != null, slider = r.Fill >= 0, steps = r.Step != null && !slider;
                v.Back.color = r.Header ? Color.clear : here ? new Color(Bronze.r, Bronze.g, Bronze.b, 0.28f) : new Color(1, 1, 1, 0.045f);
                Put(v.Name, r.Name);
                v.Name.color = r.Header ? Bronze : Paper;
                v.Name.fontStyle = r.Header ? FontStyle.Bold : FontStyle.Normal;
                Put(v.Value, r.Value ?? "");
                v.Value.rectTransform.anchoredPosition = new Vector2(slider ? -70 : -230, 0);
                Show(v.Value.gameObject, r.Value != null);
                Show(v.Track.gameObject, slider);
                if (slider) v.Knob.sizeDelta = new Vector2(270 * r.Fill, 8);
                Show(v.Less.gameObject, steps);
                Show(v.More.gameObject, steps);
                if (steps) { v.Arrows[0].color = Inside(v.Less) ? Bright : Bronze; v.Arrows[1].color = Inside(v.More) ? Bright : Bronze; }
                for (int k = 0; k < 2; k++)
                {
                    Show(v.Keys[k].gameObject, keys);
                    if (!keys) continue;
                    bool lit = here && flow.KeyPlace == k, wait = lit && flow.Listening;
                    string key = flow.Settings.Keys[r.Control.Value, k];
                    Put(v.KeyTexts[k], wait ? time % 0.8f < 0.5f ? "..." : "" : key == null ? k == 0 ? flow.KeyName(null) : "" : flow.KeyName(key));
                    v.KeyTexts[k].color = key == null ? Dull : flow.Settings.Keys.IsUsual(r.Control.Value, k) ? Paper : Bright;
                    v.KeyBacks[k].color = wait ? new Color(0.75f, 0.42f, 0.20f, 0.85f) : lit ? new Color(Bronze.r, Bronze.g, Bronze.b, 0.55f) : new Color(0, 0, 0, 0.34f);
                }
            }
            Show(setScroll.parent.gameObject, last > 0);
            float whole = SetRows * SetHigh - 4, part = whole * SetRows / Mathf.Max(SetRows, all.Count);
            setScroll.sizeDelta = new Vector2(4, part);
            setScroll.anchoredPosition = new Vector2(0, last == 0 ? 0 : -(whole - part) * setFirst / last);
            Put(setNote, flow.SettingsNote != "" ? flow.SettingsNote : flow.SettingsRow >= 0 && flow.SettingsRow < all.Count ? all[flow.SettingsRow].Note : "");
            Put(setKeys, flow.T(flow.SettingsPage == SettingsTab.Keys ? "ui.set.keys.keys" : "ui.set.keys"));
        }

        bool wheeled; // the list was turned by the wheel and need not follow the lit row
        /// <summary>The wheel on an open board; up is positive.</summary>
        public void Wheel(int by)
        {
            if (flow.Asking != null) return;
            if (flow.Screen == GameScreen.Settings) { setFirst -= by * 2; wheeled = true; }
            else if (flow.Screen == GameScreen.Log) flow.TurnLog(by);
            else if (flow.Screen == GameScreen.Bag && flow.ItemMenu == null) ScrollBag(-by);
            else if (flow.Screen == GameScreen.Book) { bookFirst -= by; bookWheeled = true; }
            else if (flow.Screen == GameScreen.Trade) { tradeFirst -= by; tradeWheeled = true; }
            else if (flow.Screen == GameScreen.Talk && by > 0) flow.Press(Input.Log);
        }
        /// <summary>After any key the lists follow the lit row again.</summary>
        public void KeyPressed() => wheeled = tradeWheeled = bookWheeled = false;

        bool SlideUnder()
        {
            if (flow.Screen != GameScreen.Settings) return false;
            foreach (SetRow v in setRows)
            {
                if (!v.Track.gameObject.activeInHierarchy) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(v.Track, Pointer, null, out Vector2 at);
                if (Mathf.Abs(at.y) > 17 || at.x < -14 || at.x > 284) continue;
                flow.SlideSetting(v.Index, Mathf.Clamp01(at.x / 270));
                return true;
            }
            return false;
        }

        // ---- what was said ----

        GameObject logScreen;
        Text logText;

        void BuildLog()
        {
            logScreen = Screen("Log");
            RectTransform board = Panel("Board", logScreen.transform, Centre, Centre, Vector2.zero, new Vector2(1000, 780));
            Write(flow.T("ui.log"), board, TopMid, TopMid, new Vector2(0, -12), new Vector2(700, 46), 32, Paper, TextAnchor.MiddleCenter, title);
            RectTransform window = Box("Window", board, BottomMid, BottomMid, new Vector2(0, 50), new Vector2(920, 660));
            window.gameObject.AddComponent<RectMask2D>();
            logText = Write("", window, BottomMid, BottomMid, Vector2.zero, new Vector2(920, 660), 19, Paper, TextAnchor.LowerLeft);
            logText.supportRichText = true;
            Write(flow.T("ui.log.keys"), board, BottomMid, BottomMid, new Vector2(0, 14), new Vector2(900, 24), 15, Bronze, TextAnchor.MiddleCenter);
        }

        void RenderLog()
        {
            var s = new System.Text.StringBuilder();
            int end = flow.Said.Count - flow.LogBack;
            for (int i = Mathf.Max(0, end - 14); i < end; i++)
            {
                Saying one = flow.Said[i];
                if (s.Length > 0) s.Append("\n\n");
                s.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(one.Mine ? MineInk : InkOf(one.WhoId))).Append(">").Append(one.Who).Append("</color>\n").Append(one.WhoId == null ? "<i>" + one.Text + "</i>" : one.Text);
            }
            Put(logText, s.ToString());
        }

        // ---- a question over everything ----

        GameObject askScreen;
        RectTransform askBoard, askYes, askNo;
        Text askText, askYesText;

        void BuildQuestion()
        {
            askScreen = Screen("Question");
            RectTransform dark = Box("Dark", askScreen.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.055f, 0.6f));
            Stretch(dark, 0);
            askBoard = Panel("Board", askScreen.transform, Centre, Centre, Vector2.zero, new Vector2(620, 220));
            askText = Write("", askBoard, TopMid, TopMid, new Vector2(0, -28), new Vector2(550, 90), 21, Paper, TextAnchor.UpperCenter);
            askYes = Box("Yes", askBoard, BottomMid, BottomMid, new Vector2(-135, 24), new Vector2(240, 46), Color.white);
            askNo = Box("No", askBoard, BottomMid, BottomMid, new Vector2(135, 24), new Vector2(240, 46), Color.white);
            askYesText = Write("", askYes, Centre, Centre, Vector2.zero, new Vector2(230, 40), 21, Paper, TextAnchor.MiddleCenter, title);
            Write(flow.T("ui.ask.no"), askNo, Centre, Centre, Vector2.zero, new Vector2(230, 40), 21, Paper, TextAnchor.MiddleCenter, title);
            Answer(askYes, () => { sound("ui"); flow.Answer(true); }, () => flow.PointAnswer(true), null, 2);
            Answer(askNo, () => { sound("ui"); flow.Answer(false); }, () => flow.PointAnswer(false), null, 2);
        }

        void RenderQuestion()
        {
            Show(askScreen, flow.Asking != null);
            if (flow.Asking == null) return;
            Put(askText, flow.Asking.Text);
            Put(askYesText, flow.Asking.Yes);
            askBoard.sizeDelta = new Vector2(620, askText.preferredHeight + 130);
            var lit = flow.Asking.Grave && flow.AnswerYes ? new Color(0.72f, 0.24f, 0.20f, 0.85f) : new Color(Bronze.r, Bronze.g, Bronze.b, 0.55f);
            askYes.GetComponent<Image>().color = flow.AnswerYes ? lit : new Color(1, 1, 1, 0.08f);
            askNo.GetComponent<Image>().color = !flow.AnswerYes ? lit : new Color(1, 1, 1, 0.08f);
        }

        // ---- the names of the boards, side by side ----

        GameObject strip;
        RectTransform[] stripTabs;
        Text[] stripTexts;
        static readonly (string, GameScreen, Control)[] Boards = { ("bag", GameScreen.Bag, Control.Inventory), ("look", GameScreen.Wardrobe, Control.SwapOutfit), ("skills", GameScreen.Skills, Control.Skills), ("map", GameScreen.Map, Control.Map), ("book", GameScreen.Book, Control.Book) };

        void BuildStrip()
        {
            strip = Screen("Boards");
            stripTabs = new RectTransform[Boards.Length];
            stripTexts = new Text[Boards.Length];
            for (int i = 0; i < Boards.Length; i++)
            {
                GameScreen to = Boards[i].Item2;
                stripTabs[i] = Box("Tab", strip.transform, TopMid, TopMid, new Vector2((i - (Boards.Length - 1) / 2f) * 176, -8), new Vector2(170, 36), Color.white);
                stripTexts[i] = Write("", stripTabs[i], Centre, Centre, Vector2.zero, new Vector2(166, 34), 18, Paper, TextAnchor.MiddleCenter);
                Answer(stripTabs[i], () => { sound("ui"); flow.TurnBoard(to); });
            }
        }

        void RenderStrip()
        {
            bool on = flow.Guided && (flow.Screen == GameScreen.Bag || flow.Screen == GameScreen.Wardrobe || flow.Screen == GameScreen.Skills || flow.Screen == GameScreen.Map || flow.Screen == GameScreen.Book);
            Show(strip, on);
            if (!on) return;
            for (int i = 0; i < Boards.Length; i++)
            {
                bool here = flow.Screen == Boards[i].Item2;
                stripTabs[i].GetComponent<Image>().color = here ? new Color(0.50f, 0.36f, 0.20f, 0.95f) : Inside(stripTabs[i]) ? new Color(0.20f, 0.18f, 0.26f, 0.95f) : new Color(0.07f, 0.07f, 0.12f, 0.88f);
                stripTexts[i].color = here ? Bright : Paper;
                Put(stripTexts[i], flow.T("ui.boards." + Boards[i].Item1) + (i == 1 ? "" : "   " + flow.KeyOf(Boards[i].Item3, true)));
            }
        }

        // ---- for the automatic run ----

        /// <summary>The middle of whatever answers the mouse and carries these words.</summary>
        public bool Where(string words, out Vector2 at)
        {
            at = Vector2.zero;
            foreach (Hot h in hots)
            {
                if (h.Layer != TopLayer || !h.Box.gameObject.activeInHierarchy) continue;
                bool says = h.Box.GetComponent<Text>()?.text == words;
                foreach (Text t in h.Box.GetComponentsInChildren<Text>()) says |= t.text == words;
                if (!says) continue;
                at = CentreOf(h.Box);
                return true;
            }
            return false;
        }

        static Vector2 CentreOf(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return RectTransformUtility.WorldToScreenPoint(null, (c[0] + c[2]) / 2); }
        public Vector2 PlaceOfItem(Item i) { foreach (ItemCell c in EveryCell()) if (c.Shown == i && c.Box.gameObject.activeInHierarchy) return CentreOf(c.Box); return Vector2.zero; }
        public Vector2 PlaceOfKey(int row, int place) { foreach (SetRow v in setRows) if (v.Index == row && v.Keys[place].gameObject.activeInHierarchy) return CentreOf(v.Keys[place]); return Vector2.zero; }
        public bool TitleReady => titleReady;

        /// <summary>Null when every word on the open menus has room in its place, and every place is on the window.</summary>
        public string MenuProblem()
        {
            foreach (GameObject s in new[] { titleScreen, pause, slotsScreen, settingsScreen, tradeScreen, askScreen, strip, itemScreen })
            {
                if (!s.activeInHierarchy) continue;
                foreach (Text t in s.GetComponentsInChildren<Text>())
                    if (t.text != "" && t.preferredHeight > t.rectTransform.rect.height + t.fontSize * 0.7f) return s.name + ": no room for: " + t.text;
            }
            Rect window = root.rect;
            foreach (Hot h in hots)
            {
                if (!h.Box.gameObject.activeInHierarchy) continue;
                var c = new Vector3[4];
                h.Box.GetWorldCorners(c);
                foreach (Vector3 p in c) { Vector3 q = root.InverseTransformPoint(p); if (q.x < window.xMin - 2 || q.x > window.xMax + 2 || q.y < window.yMin - 2 || q.y > window.yMax + 2) return h.Box.name + " leaves the window at " + q; }
            }
            return null;
        }

        void OnDestroy() { if (titleTexture != null) Destroy(titleTexture); }
    }
}
