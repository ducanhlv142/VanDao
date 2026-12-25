using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    /// <summary>All screens and the fight HUD, laid out on a 900 unit high canvas. Shows what GameFlow says and decides nothing.</summary>
    public sealed class Hud : MonoBehaviour
    {
        static readonly Color Paper = new Color(0.94f, 0.91f, 0.83f), Ink = new Color(0.055f, 0.065f, 0.10f, 0.84f), Bronze = new Color(0.80f, 0.65f, 0.40f), Jade = new Color(0.30f, 0.67f, 0.65f), Blood = new Color(0.72f, 0.17f, 0.17f), Dull = new Color(0.55f, 0.56f, 0.60f);

        Font body, title;
        RectTransform root;
        GameFlow flow;
        StageView stage;
        PortraitStage portraits;
        FrameMeter meter;

        sealed class Bar { public RectTransform Fill; public Text Label; public float Width; public int Shown = -1, Of; }
        sealed class Slot { public RectTransform Box; public RectTransform Cover; public Text Name; }

        Bar hp, qi, foe;
        GameObject face, foePanel, dim, help, pause, wardrobe, talk, naming, stats, endPanel, notePanel, barkPanel;
        readonly Slot[] slots = new Slot[6];
        Text wounds, note, end, bark, statsText, wardrobeText, talkText, talkName, foeName;
        RawImage fitting, portrait;
        Text errand, talkOptions, typed, offers, problem;
        Image cover;
        Place placeShown;
        float covered;
        int woundsShown = -1;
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

        Bar MakeBar(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 at, Vector2 size, Color color, int points)
        {
            RectTransform back = Box("bar", parent, anchor, pivot, at, size + Vector2.one * 6, Ink);
            RectTransform fill = Box("fill", back, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(3, 0), size, color);
            return new Bar { Fill = fill, Width = size.x, Label = Write("", back, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(11, 0), new Vector2(size.x, size.y), points, Paper, TextAnchor.MiddleLeft) };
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
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 1;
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
            hp = MakeBar(play.transform, BottomLeft, BottomLeft, new Vector2(25, 65), new Vector2(320, 22), Blood, 16);
            qi = MakeBar(play.transform, BottomLeft, BottomLeft, new Vector2(25, 34), new Vector2(260, 18), Jade, 14);
            wounds = Write("", play.transform, BottomLeft, BottomLeft, new Vector2(25, 98), new Vector2(200, 24), 16, new Color(0.95f, 0.55f, 0.50f));
            string[] keys = { "slash", "skill", "dash", "draw", "circuit", "core" };
            string[] names = { flow.T("ui.slash"), flow.T(flow.Skill.NameKey), flow.T("ui.dash"), flow.T("ui.draw"), "", "" };
            for (int i = 0; i < slots.Length; i++)
            {
                RectTransform r = Panel("Slot " + keys[i], play.transform, BottomMid, BottomMid, new Vector2((i - 1) * 142, 30), new Vector2(132, 60));
                RectTransform cover = Box("cooldown", r, BottomLeft, BottomLeft, Vector2.one * 1.5f, new Vector2(0, 57), new Color(0.42f, 0.48f, 0.60f, 0.5f));
                Write(flow.T("ui.key." + keys[i]), r, TopLeft, TopLeft, new Vector2(10, -5), new Vector2(116, 20), 14, Bronze);
                slots[i] = new Slot { Box = r, Cover = cover, Name = Write(names[i], r, BottomLeft, BottomLeft, new Vector2(10, 7), new Vector2(120, 24), 16, Paper) };
            }
            foePanel = Box("Foe", play.transform, TopMid, TopMid, new Vector2(0, -20), new Vector2(400, 50)).gameObject;
            foeName = Write("", foePanel.transform, TopLeft, TopLeft, Vector2.zero, new Vector2(400, 24), 17, Paper);
            foe = MakeBar(foePanel.transform, TopLeft, TopLeft, new Vector2(-3, -26), new Vector2(400, 14), new Color(0.82f, 0.47f, 0.22f), 12);

            errand = Write("", play.transform, TopLeft, TopLeft, new Vector2(25, -20), new Vector2(430, 80), 18, new Color(0.96f, 0.86f, 0.66f));
            barkPanel = Panel("Bark", play.transform, Centre, BottomMid, Vector2.zero, new Vector2(200, 40)).gameObject;
            bark = Write("", barkPanel.transform, Centre, Centre, Vector2.zero, new Vector2(900, 34), 20, new Color(0.99f, 0.92f, 0.78f), TextAnchor.MiddleCenter);
            endPanel = Panel("End", play.transform, TopMid, TopMid, new Vector2(0, -110), new Vector2(800, 58)).gameObject;
            end = Write("", endPanel.transform, Centre, Centre, Vector2.zero, new Vector2(1200, 40), 23, Paper, TextAnchor.MiddleCenter);

            dim = Box("Dim", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.055f, 0.62f)).gameObject;
            Stretch((RectTransform)dim.transform, 0);

            help = Screen("Help");
            Write(flow.T("ui.title"), help.transform, Centre, Centre, new Vector2(0, 285), new Vector2(900, 70), 52, Paper, TextAnchor.MiddleCenter, title);
            Write(flow.T("ui.help.note"), help.transform, Centre, Centre, new Vector2(0, 236), new Vector2(900, 30), 18, Bronze, TextAnchor.MiddleCenter);
            RectTransform board = Panel("Board", help.transform, Centre, Centre, new Vector2(0, 12), new Vector2(760, 416));
            Write(flow.T("ui.help"), board, Centre, Centre, new Vector2(0, -4), new Vector2(700, 380), 20, Paper);
            Write(flow.T("ui.help.start"), help.transform, Centre, Centre, new Vector2(0, -222), new Vector2(900, 40), 24, Paper, TextAnchor.MiddleCenter);

            pause = Screen("Pause");
            Write(flow.T("ui.pause"), pause.transform, Centre, Centre, new Vector2(0, 170), new Vector2(560, 64), 46, Paper, TextAnchor.MiddleCenter, title);
            board = Panel("Board", pause.transform, Centre, Centre, new Vector2(0, -10), new Vector2(440, 260));
            Write(flow.T("ui.pause.keys"), board, Centre, Centre, new Vector2(0, -4), new Vector2(380, 224), 21, Paper);

            wardrobe = Screen("Wardrobe");
            Write(flow.T("ui.wardrobe"), wardrobe.transform, Centre, Centre, new Vector2(0, 372), new Vector2(560, 60), 44, Paper, TextAnchor.MiddleCenter, title);
            fitting = Picture(wardrobe.transform, new Vector2(0, 100), new Vector2(1120, 480));
            string[] sides = { "front", "back", "left", "right" };
            for (int i = 0; i < 4; i++) Write(flow.T("ui.facing." + sides[i]), wardrobe.transform, Centre, Centre, new Vector2((i - 1.5f) * 266, -160), new Vector2(200, 26), 17, Bronze, TextAnchor.MiddleCenter);
            board = Panel("Board", wardrobe.transform, Centre, Centre, new Vector2(0, -285), new Vector2(860, 190));
            wardrobeText = Write("", board, Centre, Centre, new Vector2(0, -2), new Vector2(800, 158), 20, Paper);

            talk = Screen("Talk");
            RectTransform frame = Panel("Portrait", talk.transform, BottomMid, BottomLeft, new Vector2(-640, 120), new Vector2(320, 320));
            face = frame.gameObject;
            portrait = Picture(frame, Vector2.zero, new Vector2(314, 314));
            talkName = Write("", talk.transform, BottomMid, BottomLeft, new Vector2(-292, 530), new Vector2(700, 40), 27, Bronze, TextAnchor.MiddleLeft, title);
            board = Panel("Board", talk.transform, BottomMid, BottomLeft, new Vector2(-300, 120), new Vector2(940, 400));
            talkText = Write("", board, TopLeft, TopLeft, new Vector2(30, -18), new Vector2(880, 160), 22, Paper);
            talkOptions = Write("", board, BottomLeft, BottomLeft, new Vector2(30, 16), new Vector2(720, 176), 21, new Color(0.96f, 0.86f, 0.66f), TextAnchor.LowerLeft);
            Write(flow.T("ui.talk.end"), board, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-22, 12), new Vector2(200, 26), 17, Bronze, TextAnchor.LowerRight);

            naming = Screen("Naming");
            Write(flow.T("ui.naming"), naming.transform, Centre, Centre, new Vector2(0, 300), new Vector2(900, 64), 44, Paper, TextAnchor.MiddleCenter, title);
            board = Panel("Name", naming.transform, Centre, Centre, new Vector2(0, 215), new Vector2(760, 76));
            typed = Write("", board, Centre, Centre, Vector2.zero, new Vector2(720, 60), 36, new Color(0.96f, 0.86f, 0.66f), TextAnchor.MiddleCenter, title);
            problem = Write("", naming.transform, Centre, Centre, new Vector2(0, 155), new Vector2(900, 30), 19, new Color(0.95f, 0.55f, 0.50f), TextAnchor.MiddleCenter);
            board = Panel("Board", naming.transform, Centre, Centre, new Vector2(0, -40), new Vector2(860, 320));
            offers = Write("", board, TopLeft, TopLeft, new Vector2(30, -20), new Vector2(800, 200), 21, Paper);
            Write(flow.T("ui.naming.keys"), board, BottomLeft, BottomLeft, new Vector2(30, 16), new Vector2(800, 60), 18, Bronze, TextAnchor.LowerLeft);

            RectTransform dark = Box("Crossing", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.055f, 1));
            Stretch(dark, 0);
            cover = dark.GetComponent<Image>();
            placeShown = flow.World.Place;

            notePanel = Panel("Note", root, BottomMid, BottomMid, new Vector2(0, 128), new Vector2(400, 48)).gameObject;
            note = Write("", notePanel.transform, Centre, Centre, Vector2.zero, new Vector2(1300, 36), 20, Paper, TextAnchor.MiddleCenter);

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

        static void Say(GameObject panel, Text text, string s)
        {
            Show(panel, !string.IsNullOrEmpty(s));
            if (string.IsNullOrEmpty(s) || text.text == s) return;
            text.text = s;
            var r = (RectTransform)panel.transform;
            r.sizeDelta = new Vector2(text.preferredWidth + 44, r.sizeDelta.y);
        }

        void Fill(Bar bar, string label, int value, int max)
        {
            if (bar.Shown == value && bar.Of == max) return;
            bar.Shown = value;
            bar.Of = max;
            Set(bar, value / (float)max);
            bar.Label.text = label + " " + value + "/" + max;
        }

        // ---- frame ----

        public void Render(float dt)
        {
            time += dt;
            World w = flow.World;
            CombatTuning t = flow.Tuning;
            Fill(hp, flow.T("ui.hp"), w.PlayerHp, w.MaxHp);
            Fill(qi, flow.T("ui.qi"), w.QiMilli / 1000, w.MaxQi);
            if (woundsShown != w.Wounds.Count) { woundsShown = w.Wounds.Count; wounds.text = woundsShown == 0 ? "" : flow.T("ui.wounds") + ": " + woundsShown; }
            Slide(0, 0, w.Sword == SwordLeg.None);
            Slide(1, (w.SkillReadyMs - w.TimeMs) / (float)w.Skill.CooldownMs, w.QiMilli >= w.Skill.QiCost * 1000);
            Slide(2, (w.DashReadyMs - w.TimeMs) / (float)t.DashCooldownMs, true);
            Slide(3, 0, w.Drawing || w.InCurrent);
            Show(slots[4].Box.gameObject, w.HasCircuit);
            Show(slots[5].Box.gameObject, w.HasCore);
            if (w.HasCircuit) { Slide(4, 0, true); Put(slots[4].Name, flow.T(w.Circuit == Circuit.Edge ? "ui.circuit.name.edge" : "ui.circuit.name.shell")); }
            if (w.HasCore) { Slide(5, 0, w.Charge > 0); Put(slots[5].Name, flow.T("ui.core") + " " + w.Charge + "/" + w.Way.MaxCharge); }
            int shownSlots = w.HasCore ? 6 : w.HasCircuit ? 5 : 4;
            float middle = Mathf.Max(0, 370 + shownSlots * 71 - root.rect.width / 2); // never over the bars
            for (int i = 0; i < shownSlots; i++) slots[i].Box.anchoredPosition = new Vector2(middle + (i - (shownSlots - 1) / 2f) * 142, 30);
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
            ((RectTransform)notePanel.transform).anchoredPosition = new Vector2(0, flow.Screen == GameScreen.Talk || flow.Screen == GameScreen.Wardrobe ? 842 : 128); // clear of the boards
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
            Show(help, screen == GameScreen.Help);
            Show(pause, screen == GameScreen.Pause);
            Show(wardrobe, screen == GameScreen.Wardrobe);
            Show(talk, screen == GameScreen.Talk);
            Show(naming, screen == GameScreen.Naming);
            if (screen == GameScreen.Naming)
            {
                string shown = flow.TypedName + (time % 1 < 0.5f ? "|" : " ");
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
                string s = flow.T("ui.wardrobe.outer") + flow.T("part." + flow.Catalog.ResolvePart("outer", a.OuterId)) + "\n" + flow.T("ui.wardrobe.hair") + flow.T("part." + flow.Catalog.ResolvePart("hair", a.HairId))
                    + "\n" + flow.T("ui.wardrobe.skin") + flow.T(Wardrobe.SkinOf(flow.Catalog, a).Id) + "\n\n" + flow.T("ui.wardrobe.note");
                if (wardrobeText.text != s) wardrobeText.text = s;
            }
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

        void Slide(int i, float cooling, bool ready)
        {
            slots[i].Cover.sizeDelta = new Vector2(129 * Mathf.Clamp01(cooling), 57);
            slots[i].Name.color = ready && cooling <= 0 ? Paper : Dull;
        }
    }
}
