using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    /// <summary>All screens and the fight HUD, laid out on a 900 unit high canvas. Shows what GameFlow says and decides nothing.</summary>
    public sealed partial class Hud : MonoBehaviour
    {
        static readonly Color Paper = new Color(0.94f, 0.91f, 0.83f), Ink = new Color(0.055f, 0.065f, 0.10f, 0.84f), Bronze = new Color(0.80f, 0.65f, 0.40f), Jade = new Color(0.30f, 0.67f, 0.65f), Blood = new Color(0.72f, 0.17f, 0.17f), Dull = new Color(0.55f, 0.56f, 0.60f);

        Font body, title;
        RectTransform root;
        GameFlow flow;
        StageView stage;
        PortraitStage portraits;
        FrameMeter meter;

        sealed class Bar { public RectTransform Fill; public float Width; }

        Bar foe;
        GameObject face, foePanel, dim, help, pause, wardrobe, talk, naming, stats, endPanel, notePanel, barkPanel;
        Text wounds, note, end, bark, statsText, wardrobeText, talkText, talkName, foeName;
        RawImage fitting, portrait;
        RectTransform talkBoard, pauseBoard, wardrobeBoard;
        Text errand, pauseText, talkEnd, talkOptions, typed, offers, problem;
        Image cover, dimmer;
        Place placeShown;
        float covered;
        float statsAge = 9, time;
        public bool ShowStats;

        // ---- building blocks ----

        RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = at;
            r.sizeDelta = size;
            if (color.HasValue) { var image = go.AddComponent<Image>(); image.color = color.Value; image.raycastTarget = false; }
            return r;
        }

        /// <summary>A dark panel with a thin bronze edge, like old lacquer.</summary>
        RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size)
        {
            RectTransform r = Box(name, parent, anchor, pivot, at, size, new Color(Bronze.r, Bronze.g, Bronze.b, 0.55f));
            RectTransform inner = Box("fill", r, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(Ink.r, Ink.g, Ink.b, 0.94f));
            Stretch(inner, 1.5f);
            return r;
        }

        static void Stretch(RectTransform r, float inset)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.one * inset;
            r.offsetMax = -Vector2.one * inset;
        }

        Text Write(string s, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size, int points, Color color, TextAnchor align = TextAnchor.UpperLeft, Font font = null, bool shade = true)
        {
            RectTransform r = Box("text", parent, anchor, pivot, at, size);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font != null ? font : body;
            t.fontSize = points;
            t.color = color;
            t.alignment = align;
            t.text = s;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.08f;
            if (shade) { var shadow = r.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0.02f, 0.03f, 0.05f, 0.85f); shadow.effectDistance = new Vector2(1.4f, -1.4f); }
            return t;
        }

        Bar MakeBar(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size, Color color)
        {
            RectTransform back = Box("bar", parent, anchor, pivot, at, size + Vector2.one * 6, Ink);
            RectTransform fill = Box("fill", back, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(3, 0), size, color);
            return new Bar { Fill = fill, Width = size.x };
        }

        static void Set(Bar bar, float share) => bar.Fill.sizeDelta = new Vector2(bar.Width * Mathf.Clamp01(share), bar.Fill.sizeDelta.y);

        GameObject Screen(string name)
        {
            RectTransform r = Box(name, root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(r, 0);
            return r.gameObject;
        }

        static readonly Vector2 Centre = new Vector2(0.5f, 0.5f), BottomLeft = Vector2.zero, BottomMid = new Vector2(0.5f, 0), TopMid = new Vector2(0.5f, 1), TopRight = Vector2.one, TopLeft = new Vector2(0, 1);

        public void Prepare()
        {
            if (root != null) return;
            body = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Tahoma", "Arial" }, 20);
            title = Font.CreateDynamicFontFromOSFont(new[] { "Palatino Linotype", "Georgia", "Segoe UI" }, 48);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1200, 900); // the least that is always there; a wider window only shows more scene
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root = (RectTransform)transform;
        }

        /// <summary>Shown instead of the game when the data cannot be read.</summary>
        public void ShowFault(string message)
        {
            Prepare();
            RectTransform p = Panel("Fault", root, Centre, Centre, Vector2.zero, new Vector2(1000, 260));
            Write("Không mở được dữ liệu\n\n" + message, p, Centre, Centre, Vector2.zero, new Vector2(940, 220), 20, Paper);
        }

        public void Begin(GameFlow gameFlow, StageView stageView, PortraitStage portraitStage, FrameMeter frameMeter)
        {
            flow = gameFlow;
            stage = stageView;
            portraits = portraitStage;
            meter = frameMeter;
            Prepare();

            GameObject play = Screen("Fight");
            foePanel = Box("Foe", play.transform, TopMid, TopMid, new Vector2(0, -20), new Vector2(400, 50)).gameObject;
            foeName = Write("", foePanel.transform, TopLeft, TopLeft, Vector2.zero, new Vector2(400, 24), 17, Paper);
            foe = MakeBar(foePanel.transform, TopLeft, TopLeft, new Vector2(-3, -26), new Vector2(400, 14), new Color(0.82f, 0.47f, 0.22f));

            errand = Write("", play.transform, TopLeft, TopLeft, new Vector2(25, -20), new Vector2(430, 80), 18, new Color(0.96f, 0.86f, 0.66f));
            barkPanel = Panel("Bark", play.transform, Centre, BottomMid, Vector2.zero, new Vector2(200, 40)).gameObject;
            bark = Write("", barkPanel.transform, Centre, Centre, Vector2.zero, new Vector2(900, 34), 20, new Color(0.99f, 0.92f, 0.78f), TextAnchor.MiddleCenter);
            endPanel = Panel("End", play.transform, TopMid, TopMid, new Vector2(0, -110), new Vector2(800, 58)).gameObject;
            end = Write("", endPanel.transform, Centre, Centre, Vector2.zero, new Vector2(1200, 40), 23, Paper, TextAnchor.MiddleCenter);

            dim = Box("Dim", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.055f, 0.62f)).gameObject;
            Stretch((RectTransform)dim.transform, 0);
            dimmer = dim.GetComponent<Image>();

            MakeBar();

            help = Screen("Help");
            Write(flow.T("ui.title"), help.transform, Centre, Centre, new Vector2(0, 285), new Vector2(900, 70), 52, Paper, TextAnchor.MiddleCenter, title);
            Write(flow.T("ui.help.note"), help.transform, Centre, Centre, new Vector2(0, 236), new Vector2(900, 30), 18, Bronze, TextAnchor.MiddleCenter);
            RectTransform board = Panel("Board", help.transform, Centre, Centre, new Vector2(0, 0), new Vector2(800, 416));
            Fit(board, Write(flow.T("ui.help"), board, Centre, Centre, Vector2.zero, new Vector2(750, 380), 19, Paper));
            Write(flow.T("ui.help.start"), help.transform, Centre, Centre, new Vector2(0, -244), new Vector2(900, 40), 24, Paper, TextAnchor.MiddleCenter);

            pause = Screen("Pause");
            Write(flow.T("ui.pause"), pause.transform, Centre, Centre, new Vector2(0, 170), new Vector2(560, 64), 46, Paper, TextAnchor.MiddleCenter, title);
            pauseBoard = Panel("Board", pause.transform, Centre, new Vector2(0.5f, 1), new Vector2(0, 120), new Vector2(430, 260));
            pauseText = Write("", pauseBoard, Centre, Centre, Vector2.zero, new Vector2(380, 224), 19, Paper);

            wardrobe = Screen("Wardrobe");
            Write(flow.T("ui.wardrobe"), wardrobe.transform, Centre, Centre, new Vector2(0, 372), new Vector2(560, 60), 44, Paper, TextAnchor.MiddleCenter, title);
            fitting = Picture(wardrobe.transform, new Vector2(0, 100), new Vector2(1120, 480));
            string[] sides = { "front", "back", "left", "right" };
            for (int i = 0; i < 4; i++) Write(flow.T("ui.facing." + sides[i]), wardrobe.transform, Centre, Centre, new Vector2((i - 1.5f) * 266, -160), new Vector2(200, 26), 17, Bronze, TextAnchor.MiddleCenter);
            wardrobeBoard = Panel("Board", wardrobe.transform, Centre, new Vector2(0.5f, 1), new Vector2(0, -196), new Vector2(700, 190));
            wardrobeText = Write("", wardrobeBoard, Centre, Centre, Vector2.zero, new Vector2(650, 158), 19, Paper);

            talk = Screen("Talk");
            RectTransform frame = Panel("Portrait", talk.transform, BottomMid, BottomLeft, new Vector2(-517, 24), new Vector2(196, 196));
            face = frame.gameObject;
            portrait = Picture(frame, Vector2.zero, new Vector2(192, 192));
            talkBoard = Panel("Board", talk.transform, BottomMid, BottomLeft, new Vector2(-307, 24), new Vector2(TalkWidth, 200));
            talkName = Write("", talkBoard, TopLeft, TopLeft, new Vector2(22, -10), new Vector2(700, 30), 22, Bronze, TextAnchor.MiddleLeft, title);
            talkText = Write("", talkBoard, TopLeft, TopLeft, new Vector2(22, -44), new Vector2(TalkWidth - 44, 60), 19, Paper);
            talkOptions = Write("", talkBoard, TopLeft, TopLeft, new Vector2(22, -110), new Vector2(TalkWidth - 44, 60), 19, new Color(0.96f, 0.86f, 0.66f));
            talkEnd = Write(flow.T("ui.talk.end"), talkBoard, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -12), new Vector2(200, 26), 16, Bronze, TextAnchor.UpperRight);

            naming = Screen("Naming");
            Write(flow.T("ui.naming"), naming.transform, Centre, Centre, new Vector2(0, 300), new Vector2(900, 64), 44, Paper, TextAnchor.MiddleCenter, title);
            board = Panel("Name", naming.transform, Centre, Centre, new Vector2(0, 215), new Vector2(760, 76));
            typed = Write("", board, Centre, Centre, Vector2.zero, new Vector2(720, 60), 36, new Color(0.96f, 0.86f, 0.66f), TextAnchor.MiddleCenter, title);
            problem = Write("", naming.transform, Centre, Centre, new Vector2(0, 155), new Vector2(900, 30), 19, new Color(0.95f, 0.55f, 0.50f), TextAnchor.MiddleCenter);
            board = Panel("Board", naming.transform, Centre, Centre, new Vector2(0, -40), new Vector2(860, 320));
            offers = Write("", board, TopLeft, TopLeft, new Vector2(30, -20), new Vector2(800, 200), 21, Paper);
            Write(flow.T("ui.naming.keys"), board, BottomLeft, BottomLeft, new Vector2(30, 16), new Vector2(800, 60), 18, Bronze, TextAnchor.LowerLeft);

            BuildMaker();

            RectTransform dark = Box("Crossing", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.055f, 1));
            Stretch(dark, 0);
            cover = dark.GetComponent<Image>();
            placeShown = flow.World.Place;

            notePanel = Panel("Note", root, BottomMid, BottomMid, new Vector2(0, 128), new Vector2(400, 48)).gameObject;
            note = Write("", notePanel.transform, Centre, Centre, Vector2.zero, new Vector2(1300, 36), 18, Paper, TextAnchor.MiddleCenter);

            stats = Panel("Stats", root, TopRight, TopRight, new Vector2(-16, -184), new Vector2(480, 168)).gameObject;
            statsText = Write("", stats.transform, Centre, Centre, Vector2.zero, new Vector2(450, 146), 15, Paper);
        }

        RawImage Picture(Transform parent, Vector2 at, Vector2 size)
        {
            var image = Box("picture", parent, Centre, Centre, at, size).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        static void Show(GameObject go, bool on) { if (go.activeSelf != on) go.SetActive(on); }

        float widest;

        void Say(GameObject panel, Text text, string s)
        {
            Show(panel, !string.IsNullOrEmpty(s));
            if (string.IsNullOrEmpty(s)) return;
            float most = root.rect.width - 80; // a long line wraps before it leaves the window
            if (text.text == s && widest == most) return;
            if (widest != most) { widest = most; note.text = end.text = bark.text = ""; }
            text.text = s;
            text.rectTransform.sizeDelta = new Vector2(Mathf.Min(text.preferredWidth + 2, most), 34);
            ((RectTransform)panel.transform).sizeDelta = new Vector2(text.rectTransform.sizeDelta.x + 34, text.preferredHeight + 18);
        }

        /// <summary>A board is as tall as its words.</summary>
        static void Fit(RectTransform board, Text words)
        {
            float tall = words.preferredHeight;
            words.rectTransform.sizeDelta = new Vector2(words.rectTransform.sizeDelta.x, tall);
            board.sizeDelta = new Vector2(board.sizeDelta.x, tall + 36);
        }

        const float TalkWidth = 824;
        string talkFitted;
        /// <summary>For the automatic run.</summary>
        public float LowestTalk { get; private set; } = 999;
        public float TallestTalk { get; private set; }

        /// <summary>Two lines get a two-line box low on the screen; answers make it grow upwards.</summary>
        void FitTalk()
        {
            string now = talkText.text + "\n" + talkOptions.text + (flow.TalkingTo != null);
            if (talkFitted == now) return;
            talkFitted = now;
            float y = 44 + talkText.preferredHeight;
            talkText.rectTransform.sizeDelta = new Vector2(TalkWidth - 44, talkText.preferredHeight);
            if (talkOptions.text != "")
            {
                y += 10;
                talkOptions.rectTransform.anchoredPosition = new Vector2(22, -y);
                y += talkOptions.preferredHeight;
            }
            talkBoard.sizeDelta = new Vector2(TalkWidth, y + 14);
            LowestTalk = Mathf.Min(LowestTalk, y + 14);
            TallestTalk = Mathf.Max(TallestTalk, y + 14);
            talkBoard.anchoredPosition = new Vector2(flow.TalkingTo != null ? -307 : -TalkWidth / 2, 24);
        }

        // ---- frame ----

        public void Render(float dt)
        {
            time += dt;
            World w = flow.World;
            CombatTuning t = flow.Tuning;
            bool fighting = w.DuelistAlive && w.Duelist != DuelistState.Idle && w.Duelist != DuelistState.Peace;
            Show(foePanel, fighting || w.ShadeHere);
            if (w.ShadeHere) { Set(foe, w.ShadeHp / (float)w.Way.ShadeHp); Put(foeName, flow.T("ui.shade.name")); }
            else if (fighting)
            {
                Set(foe, w.DuelistHp / (float)t.DuelistMaxHp);
                string who = flow.TitleOf(World.DuelistId); // his name, once the player has heard it
                if (foeName.text != who) foeName.text = who;
            }

            Say(notePanel, note, flow.MessageLeft > 0 ? flow.Message : flow.InteractPrompt);
            ((RectTransform)notePanel.transform).anchoredPosition = new Vector2(0, flow.Screen == GameScreen.Talk || flow.Screen == GameScreen.Wardrobe || flow.Screen == GameScreen.Skills || flow.Screen == GameScreen.Maker ? root.rect.height - 60 : 182); // clear of the boards and the globes
            Say(endPanel, end, flow.EndBanner);
            Say(barkPanel, bark, flow.Screen == GameScreen.Play ? stage.Bark : null);
            if (barkPanel.activeSelf)
            {
                Vector3 s = stage.view.WorldToViewportPoint(stage.DuelistHead);
                Vector2 size = root.rect.size;
                var r = (RectTransform)barkPanel.transform;
                float half = r.sizeDelta.x / 2 + 10;
                r.anchoredPosition = new Vector2(Mathf.Clamp((s.x - 0.5f) * size.x, half - size.x / 2, size.x / 2 - half), Mathf.Min((s.y - 0.5f) * size.y, size.y / 2 - 130));
            }

            string todo = flow.ErrandLine ?? "", standing = flow.StandingLine;
            if (standing != null) todo += (todo == "" ? "" : "\n\n") + standing;
            todo = flow.TrialLine ?? todo;
            if (errand.text != todo) errand.text = todo;
            // The row across is a moment of dark: one place goes, the other comes up out of it.
            if (placeShown != w.Place) { placeShown = w.Place; covered = 1; }
            covered = Mathf.Max(0, covered - Mathf.Min(dt, 0.05f) / 0.9f);
            Show(cover.gameObject, covered > 0);
            cover.color = new Color(0.02f, 0.03f, 0.055f, Mathf.Clamp01(covered * 1.6f));

            GameScreen screen = flow.Screen;
            Show(dim, screen != GameScreen.Play);
            dimmer.color = new Color(0.02f, 0.03f, 0.055f, screen == GameScreen.Talk ? 0.18f : screen == GameScreen.Maker ? 0.4f : 0.62f); // the people talking stay in sight
            RenderBar(dt);
            Show(help, screen == GameScreen.Help);
            Show(pause, screen == GameScreen.Pause);
            Show(wardrobe, screen == GameScreen.Wardrobe);
            Show(talk, screen == GameScreen.Talk);
            Show(naming, screen == GameScreen.Naming);
            Show(maker, screen == GameScreen.Maker);
            if (screen == GameScreen.Pause && pauseText.text != flow.PauseKeys) { pauseText.text = flow.PauseKeys; Fit(pauseBoard, pauseText); }
            if (screen == GameScreen.Naming)
            {
                string shown = flow.TypedName + Composing + (time % 1 < 0.5f ? "|" : " ");
                if (typed.text != shown) typed.text = shown;
                string wrong = flow.NamingProblem == null ? "" : flow.T("ui.naming." + flow.NamingProblem), list = "";
                if (problem.text != wrong) problem.text = wrong;
                for (int i = 0; i < flow.Suggestions.Count; i++) list += (i > 0 ? "\n" : "") + (i + 1) + "   " + flow.Suggestions[i].Name + "\n      " + flow.Suggestions[i].Reason;
                if (offers.text != list) offers.text = list;
            }
            if (screen == GameScreen.Wardrobe)
            {
                portraits.ShowWardrobe(flow, time);
                fitting.texture = portraits.Picture;
                AppearanceRecipe a = flow.Session.Appearance;
                string s = (flow.PlayerName == null ? "" : flow.T("ui.wardrobe.name") + flow.PlayerName + "\n") + flow.T("ui.wardrobe.outer") + flow.T("part." + flow.Catalog.ResolvePart("outer", a.OuterId)) + "\n" + flow.T("ui.wardrobe.hair") + flow.T("part." + flow.Catalog.ResolvePart("hair", a.HairId))
                    + "\n" + flow.T("ui.wardrobe.skin") + flow.T(Wardrobe.SkinOf(flow.Catalog, a).Id) + (flow.PlayerName == null ? "\n" + flow.T("ui.wardrobe.nameless") : "") + "\n\n" + flow.T("ui.wardrobe.note");
                if (wardrobeText.text != s) { wardrobeText.text = s; Fit(wardrobeBoard, wardrobeText); }
            }
            else if (screen == GameScreen.Maker) RenderMaker();
            else if (screen == GameScreen.Talk)
            {
                Show(face, flow.TalkingTo != null); // things that are only looked at have no face
                if (flow.TalkingTo != null)
                {
                    portraits.ShowTalker(w, flow.TalkingTo, time);
                    portrait.texture = portraits.Picture;
                }
                else if (portraits.view.enabled) portraits.Hide();
                if (talkName.text != flow.TalkTitle) talkName.text = flow.TalkTitle;
                if (talkText.text != flow.TalkLine) talkText.text = flow.TalkLine;
                string answers = "";
                for (int i = 0; i < flow.TalkOptions.Count; i++) answers += (i > 0 ? "\n" : "") + (i + 1) + "   " + flow.TalkOptions[i].Text;
                if (talkOptions.text != answers) talkOptions.text = answers;
                FitTalk();
            }
            else if (portraits.view.enabled) portraits.Hide();

            Show(stats, ShowStats);
            statsAge += dt;
            if (!ShowStats || statsAge < 0.5f) return;
            statsAge = 0;
            FrameReport f = meter.Read();
            statsText.text = $"FPS trung bình {f.Fps:0.0}    1% low {f.Low1:0.0}    ({f.Frames} khung)\nKhung hình p95 {f.P95:0.0} ms    p99 {f.P99:0.0} ms    chậm nhất {f.Worst:0.0} ms\nQuá 33,3 ms: {f.Over33}\n"
                + (f.HasCpuGpu ? $"CPU {f.Cpu:0.0} ms    GPU {f.Gpu:0.0} ms\n" : "CPU, GPU: máy không báo số đo\n")
                + $"Cảnh {(stage.Heavy ? "nhiều hiệu ứng" : "sạch")}    {UnityEngine.Screen.width}×{UnityEngine.Screen.height}\nHạt {stage.Particles}    vệt máu {stage.Stains}    bộ nhớ C# {System.GC.GetTotalMemory(false) / 1048576} MB";
        }

        static void Put(Text t, string s) { if (t.text != s) t.text = s; }

    }
}
