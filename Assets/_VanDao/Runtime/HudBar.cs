using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    // The two globes, the slots between them, and the board where the slots are arranged.
    public sealed partial class Hud
    {
        const float SlotSize = 56, SlotGap = 6, GroupGap = 16, GlobeSize = 150, GlobeGap = 12, SlotY = 38;
        const float GlobeInner = GlobeSize * 128 / 150; // the glass inside the bronze ring

        sealed class Globe { public Image Fill; public RectTransform Line; public Text Percent, Amount; public float Level = -1; public int Shown = -1, Of; }

        sealed class SlotView
        {
            public RectTransform Box;
            public Image Icon, Shade, Glow;
            public Text Time, Count, Key;
            public string IconName, KeyText;
            public int Tenths = -1, Charges = -1;
        }

        sealed class Row { public RectTransform Box; public Image Edge, Icon; public Text Name, Note, Where; public BarSkill Skill; }

        static readonly Color CoolShade = new Color(0.03f, 0.04f, 0.09f, 0.74f), DryShade = new Color(0.05f, 0.12f, 0.32f, 0.66f), IdleShade = new Color(0.05f, 0.05f, 0.08f, 0.55f), Bright = new Color(1, 0.88f, 0.56f);

        GameObject bar, skills;
        Globe hpGlobe, qiGlobe;
        readonly SlotView[] slotViews = new SlotView[SkillBar.Count];
        Row[] rows;
        RectTransform skillBoard;
        Image dragged;
        float hurtShownFor;

        /// <summary>Where the mouse is, in screen pixels. Set by the host.</summary>
        public Vector2 Pointer;

        Image Art(string sprite, Transform parent, Vector2 at, float size)
        {
            var image = Box(sprite, parent, Centre, Centre, at, Vector2.one * size, Color.white).GetComponent<Image>();
            image.sprite = stage.bank.Get(sprite);
            return image;
        }

        /// <summary>Middle of a slot, counted from the middle of the screen: mouse buttons and dash first, then the numbers.</summary>
        static float SlotX(int slot)
        {
            const float Step = SlotSize + SlotGap, Whole = 13 * SlotSize + 11 * SlotGap + GroupGap;
            float left = -Whole / 2 + SlotSize / 2;
            return slot >= SkillBar.Numbers ? left + (slot - SkillBar.Numbers) * Step : left + 2 * Step + SlotSize + GroupGap + slot * Step;
        }

        void MakeBar()
        {
            bar = Screen("Bar");
            float side = SlotX(9) + SlotSize / 2 + GlobeGap + GlobeSize / 2;
            hpGlobe = MakeGlobe("globe_hp", -side);
            qiGlobe = MakeGlobe("globe_qi", side);
            wounds = Write("", bar.transform, BottomMid, BottomMid, new Vector2(-side, 164), new Vector2(300, 24), 15, new Color(0.95f, 0.55f, 0.50f), TextAnchor.LowerCenter);
            for (int i = 0; i < slotViews.Length; i++)
            {
                RectTransform r = Box("Slot " + i, bar.transform, BottomMid, BottomMid, new Vector2(SlotX(i), SlotY), Vector2.one * SlotSize);
                var v = slotViews[i] = new SlotView { Box = r };
                Art("slot_plate", r, Vector2.zero, SlotSize);
                v.Icon = Art("icon_slash", r, Vector2.zero, SlotSize - 8);
                v.Shade = Art("slot_shade", r, Vector2.zero, SlotSize - 8);
                v.Shade.type = Image.Type.Filled;
                v.Shade.fillMethod = Image.FillMethod.Radial360;
                v.Shade.fillOrigin = (int)Image.Origin360.Top;
                v.Shade.fillClockwise = false;
                v.Glow = Art("slot_glow", r, Vector2.zero, SlotSize);
                v.Time = Write("", r, Centre, Centre, Vector2.zero, new Vector2(SlotSize, 26), 19, Paper, TextAnchor.MiddleCenter);
                v.Count = Write("", r, TopRight, TopRight, new Vector2(-6, -3), new Vector2(40, 18), 13, Bright, TextAnchor.UpperRight);
                v.Key = Write("", r, BottomMid, new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(SlotSize + SlotGap, 18), 13, Bronze, TextAnchor.UpperCenter);
                Show(v.Glow.gameObject, false);
            }

            skills = Screen("Skills");
            skillBoard = Panel("Board", skills.transform, BottomMid, BottomMid, new Vector2(0, 196), new Vector2(880, 400));
            skillTitle = Write(flow.T("ui.skills"), skillBoard, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(700, 40), 30, Paper, TextAnchor.MiddleCenter, title);
            skillKeys = Write(flow.T("ui.skills.keys"), skillBoard, BottomMid, BottomMid, new Vector2(0, 12), new Vector2(840, 48), 16, Bronze, TextAnchor.LowerCenter);
            skillTabs = new RectTransform[2];
            skillTabTexts = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                bool spells = i == 1;
                skillTabs[i] = Box("Tab", skillBoard, TopLeft, TopLeft, new Vector2(16 + i * 146, -14), new Vector2(140, 34), Color.white);
                skillTabTexts[i] = Write(flow.T(spells ? "ui.skills.spells.tab" : "ui.skills.arts"), skillTabs[i], Centre, Centre, Vector2.zero, new Vector2(138, 32), 17, Paper, TextAnchor.MiddleCenter);
                Answer(skillTabs[i], () => { sound("ui"); flow.TurnSkills(spells); });
            }
            skillUsual = Box("Usual", skillBoard, TopRight, TopRight, new Vector2(-16, -14), new Vector2(150, 34), Color.white);
            Write(flow.T("ui.skills.usual"), skillUsual, Centre, Centre, Vector2.zero, new Vector2(148, 32), 16, Paper, TextAnchor.MiddleCenter);
            Answer(skillUsual, () => { sound("ui"); flow.UsualBar(); });
            rows = new Row[SkillBook.All.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                RectTransform r = Box("Row", skillBoard, TopLeft, TopLeft, Vector2.zero, new Vector2(421, RowHeight - 6), new Color(1, 1, 1, 0.05f));
                rows[i] = new Row
                {
                    Box = r, Edge = r.GetComponent<Image>(), Icon = Art("icon_slash", r, Vector2.zero, 62),
                    Name = Write("", r, TopLeft, TopLeft, new Vector2(82, -6), new Vector2(330, 24), 18, Paper),
                    Note = Write("", r, TopLeft, TopLeft, new Vector2(82, -30), new Vector2(332, 50), 14, new Color(0.78f, 0.78f, 0.76f)),
                    Where = Write("", r, TopRight, TopRight, new Vector2(-8, -8), new Vector2(120, 20), 13, Bronze, TextAnchor.UpperRight)
                };
            }
            dragged = Art("icon_slash", skills.transform, Vector2.zero, SlotSize);
        }

        Globe MakeGlobe(string liquid, float x)
        {
            RectTransform r = Box(liquid, bar.transform, BottomMid, BottomMid, new Vector2(x, 10), Vector2.one * GlobeSize);
            Art("globe_back", r, Vector2.zero, GlobeSize);
            var g = new Globe { Fill = Art(liquid, r, Vector2.zero, GlobeInner) };
            g.Fill.type = Image.Type.Filled;
            g.Fill.fillMethod = Image.FillMethod.Vertical;
            Image line = Art("globe_line", r, Vector2.zero, 10);
            line.color = new Color(1, 1, 1, 0.5f);
            g.Line = line.rectTransform;
            Art("globe_glass", r, Vector2.zero, GlobeInner);
            g.Percent = Write("", r, Centre, Centre, new Vector2(0, 5), new Vector2(GlobeSize, 40), 30, Paper, TextAnchor.MiddleCenter);
            g.Amount = Write("", r, Centre, Centre, new Vector2(0, -21), new Vector2(GlobeSize, 20), 14, Paper, TextAnchor.MiddleCenter);
            return g;
        }

        void Pour(Globe g, int value, int max, float dt)
        {
            float to = Mathf.Clamp01(value / (float)max);
            g.Level = g.Level < 0 ? to : Mathf.MoveTowards(g.Level, to, dt * Mathf.Max(0.25f, Mathf.Abs(to - g.Level) * 7)); // it runs out or rises, it does not jump
            g.Fill.fillAmount = g.Level;
            float r = GlobeInner / 2, y = (2 * g.Level - 1) * r, half = Mathf.Sqrt(Mathf.Max(0, r * r - y * y));
            g.Line.anchoredPosition = new Vector2(0, y);
            g.Line.sizeDelta = new Vector2(2 * half, half * (0.17f + 0.02f * Mathf.Sin(time * 2.1f)));
            if (g.Shown == value && g.Of == max) return;
            g.Shown = value;
            g.Of = max;
            g.Percent.text = Mathf.CeilToInt(100f * value / max) + "%"; // never 0% while anything is left
            g.Amount.text = value + "/" + max;
        }

        void RenderBar(float dt)
        {
            GameScreen screen = flow.Screen;
            Show(bar, screen == GameScreen.Play || screen == GameScreen.Skills || screen == GameScreen.Bag || screen == GameScreen.Wardrobe);
            Show(skills, screen == GameScreen.Skills);
            if (!bar.activeSelf) return;
            World w = flow.World;
            Pour(hpGlobe, w.PlayerHp, w.MaxHp, dt);
            Pour(qiGlobe, w.QiMilli / 1000, w.MaxQi, dt);
            if ((hurtShownFor -= dt) <= 0)
            {
                hurtShownFor = 0.1f;
                string sore = flow.HurtLine ?? (w.Wounds.Count == 0 ? "" : flow.T("ui.wounds") + ": " + w.Wounds.Count);
                if (wounds.text != sore) { wounds.text = sore; wounds.color = w.NeedsDressing ? new Color(1, 0.46f, 0.40f) : w.Hurts.Count > 0 ? new Color(0.93f, 0.88f, 0.76f) : new Color(0.95f, 0.55f, 0.50f); }
            }
            for (int i = 0; i < slotViews.Length; i++) RenderSlot(i, slotViews[i]);
            if (screen == GameScreen.Skills) RenderSkills();
        }

        string KeyOf(int slot, BarSkill s)
        {
            if (!flow.ShowKeys) return "";
            string key = flow.SlotKey(slot), letter = s == null ? "" : s.Id == SkillBook.Draw ? flow.KeyOf(Control.Draw, true) : s.Command == Command.Circuit ? flow.KeyOf(Control.Circuit, true) : s.Command == Command.Core ? flow.KeyOf(Control.Core, true) : "";
            return key == "" ? letter : letter == "" ? key : key + " · " + letter;
        }
        /// <summary>After the keys were changed, every slot is labelled anew.</summary>
        public void Relabel() { foreach (SlotView v in slotViews) if (v != null) v.KeyText = null; }

        void RenderSlot(int i, SlotView v)
        {
            BarSkill s = flow.SkillAt(i);
            string icon = s == null ? null : flow.IconOf(s), was = v.IconName;
            if (v.IconName != icon || v.KeyText == null)
            {
                v.IconName = icon;
                v.Key.text = v.KeyText = KeyOf(i, s);
                if (icon != null && icon != was) { v.Icon.sprite = stage.bank.Get(icon); v.Charges = -2; }
            }
            Show(v.Icon.gameObject, s != null);
            bool picked = s != null && flow.Screen == GameScreen.Skills && s == flow.Picked;
            if (s == null)
            {
                Show(v.Shade.gameObject, false);
                Show(v.Glow.gameObject, false);
                Put(v.Time, "");
                Put(v.Count, "");
                v.Tenths = v.Charges = -1;
                return;
            }
            SkillFace f = flow.FaceOf(s);
            Show(v.Shade.gameObject, !f.Ready);
            v.Shade.color = f.LeftMs > 0 ? CoolShade : f.NoQi ? DryShade : IdleShade;
            v.Shade.fillAmount = f.LeftMs > 0 ? f.Cooling : 1;
            int tenths = f.LeftMs > 0 ? (int)((f.LeftMs + 99) / 100) : 0;
            if (v.Tenths != tenths) { v.Tenths = tenths; v.Time.text = tenths == 0 ? "" : tenths / 10 + "," + tenths % 10; }
            if (v.Charges != f.Charges) { v.Charges = f.Charges; v.Count.text = f.Charges < 0 ? "" : f.Charges + "/" + f.MaxCharges; }
            Show(v.Glow.gameObject, picked || f.Active || f.Charges > 0);
            bool fed = !picked && f.Charges <= 0 && flow.World.IsFed(s.Command); // the last spell feeds this one
            if (fed) Show(v.Glow.gameObject, true);
            v.Glow.color = fed ? Color.Lerp(StageView.ElementInk[(int)World.ElementOf(s.Command)], Color.white, 0.25f + 0.25f * Mathf.Sin(time * 8)) : picked || f.Charges > 0 ? Bright : new Color(0.45f, 0.92f, 0.84f, 0.65f + 0.3f * Mathf.Sin(time * 6));
        }

        void RenderSkills()
        {
            for (int i = 0; i < 2; i++)
            {
                Show(skillTabs[i].gameObject, flow.HasPages);
                bool here = flow.SpellPage == (i == 1);
                skillTabs[i].GetComponent<Image>().color = here ? new Color(Bronze.r, Bronze.g, Bronze.b, 0.40f) : new Color(1, 1, 1, Inside(skillTabs[i]) ? 0.14f : 0.06f);
                skillTabTexts[i].color = here ? Bright : Paper;
            }
            skillUsual.GetComponent<Image>().color = new Color(1, 1, 1, Inside(skillUsual) ? 0.16f : 0.06f);
            int n = 0;
            foreach (BarSkill s in SkillBook.All)
            {
                if (!s.Known(flow.World) || !flow.OnPage(s)) continue;
                Row r = rows[n++];
                r.Edge.color = s == flow.Picked ? new Color(Bronze.r, Bronze.g, Bronze.b, 0.34f) : Inside(r.Box) ? new Color(1, 1, 1, 0.12f) : new Color(1, 1, 1, 0.05f);
                int placed = flow.Bar.SlotOf(s.Id);
                Put(r.Where, placed < 0 ? flow.T("ui.skills.no_slot") : flow.T("ui.skills.in_slot").Replace("{0}", flow.SlotKey(placed) == "" ? "·" : flow.SlotKey(placed)));
                r.Where.color = placed < 0 ? Dull : Bronze;
                if (r.Skill == s && r.Name.text == flow.NameOf(s) && r.Note.text == Noted(s)) continue; // gear changes the numbers
                r.Skill = s;
                r.Icon.sprite = stage.bank.Get(flow.IconOf(s));
                r.Name.text = flow.NameOf(s);
                r.Note.text = Noted(s);
            }
            for (int i = 0; i < rows.Length; i++) { Show(rows[i].Box.gameObject, i < n); if (i >= n) rows[i].Skill = null; }
            float tall = flow.SpellPage ? 108 : RowHeight;
            if (rowsLaid != n || rowTall != tall) { rowTall = tall; LayRows(n); }
            Put(skillKeys, flow.T("ui.skills.hint"));
            Put(skillTitle, flow.T("ui.skills"));

            Show(dragged.gameObject, flow.Dragged != null);
            if (flow.Dragged == null) return;
            dragged.sprite = stage.bank.Get(flow.IconOf(flow.Dragged));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, Pointer, null, out Vector2 at);
            dragged.rectTransform.anchoredPosition = at - root.rect.center;
        }

        const float RowHeight = 90;
        int rowsLaid = -1;
        float rowTall = RowHeight;
        Text skillTitle, skillKeys;
        RectTransform[] skillTabs;
        Text[] skillTabTexts;
        RectTransform skillUsual;
        /// <summary>A spell also says how far it has ripened.</summary>
        string Noted(BarSkill s) => (flow.RipeLine(s) is string ripe ? ripe + "\n" : "") + flow.NoteOf(s);

        /// <summary>Two columns while they are enough, three for somebody who has learned a lot.</summary>
        void LayRows(int n)
        {
            rowsLaid = n;
            int columns = n > 10 ? 3 : 2;
            float board = columns == 3 ? 1180 : 880, wide = (board - 32 - (columns - 1) * 6) / columns;
            for (int i = 0; i < n; i++)
            {
                Row r = rows[i];
                r.Box.anchoredPosition = new Vector2(16 + i % columns * (wide + 6), -58 - i / columns * rowTall);
                r.Box.sizeDelta = new Vector2(wide, rowTall - 6);
                r.Icon.rectTransform.anchoredPosition = new Vector2(39 - wide / 2, 0);
                r.Name.rectTransform.sizeDelta = new Vector2(wide - 88 - 92, 24);
                r.Note.rectTransform.sizeDelta = new Vector2(wide - 88, rowTall - 36);
            }
            skillBoard.sizeDelta = new Vector2(board, 58 + (n + columns - 1) / columns * rowTall + 66);
        }

        /// <summary>For the automatic run: null when the open board stays on the screen and every note fits its row.</summary>
        public string SkillsProblem()
        {
            if (skillBoard.sizeDelta.x > 1200 || skillBoard.sizeDelta.y + 196 > 900) return "the board is " + skillBoard.sizeDelta;
            foreach (Row r in rows) if (r.Skill != null && r.Note.preferredHeight > rowTall - 36) return r.Skill.Id + " needs " + r.Note.preferredHeight + " for its note";
            return null;
        }

        bool Inside(RectTransform r) => RectTransformUtility.RectangleContainsScreenPoint(r, Pointer, null);

        /// <summary>What lies under the mouse on the board of skills: a skill of the list, a slot of the bar (-1 for none), or neither.</summary>
        public void Hit(Vector2 pointer, out BarSkill listed, out int slot)
        {
            Pointer = pointer;
            listed = null;
            slot = -1;
            foreach (Row r in rows) if (r.Skill != null && r.Box.gameObject.activeInHierarchy && Inside(r.Box)) listed = r.Skill;
            for (int i = 0; i < slotViews.Length; i++) if (Inside(slotViews[i].Box)) slot = i;
        }

        /// <summary>For the automatic run: null when the row of slots and both globes keep apart and fit the narrowest canvas.</summary>
        public string BarProblem()
        {
            float edge = SlotX(9) + SlotSize / 2 + GlobeGap + GlobeSize;
            if (edge > 600) return "wider than the canvas: " + edge;
            for (int i = 0; i < slotViews.Length; i++)
                for (int k = 0; k < i; k++)
                    if (Mathf.Abs(SlotX(i) - SlotX(k)) < SlotSize) return "slots " + k + " and " + i + " overlap";
            foreach (SlotView v in slotViews) if (v.Icon.sprite == null || v.Shade.sprite == null) return "a slot has no picture";
            return null;
        }
    }
}
