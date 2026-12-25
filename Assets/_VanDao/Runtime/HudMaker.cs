using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    // The board where a name is written and a body chosen: a narrow list, the person beside it, the boat behind both.
    public sealed partial class Hud
    {
        const float MakerWidth = 372, MakerLine = 38, MakerTop = 60;

        sealed class Choice { public RectTransform Box, Less, More; public Image Back; public Text Value; public Text[] Arrows; }

        GameObject maker;
        RectTransform makerBoard;
        RawImage makerBody, makerFace;
        Text makerProblem, makerKeys;
        Choice[] choices;

        /// <summary>Letters the input method has not finished yet. Set by the host.</summary>
        public string Composing = "";

        void BuildMaker()
        {
            maker = Screen("Maker");
            makerBody = Picture(maker.transform, new Vector2(-214, 0), new Vector2(660, 440));
            RectTransform frame = Panel("Face", maker.transform, Centre, new Vector2(0, 0.5f), new Vector2(136, 178), new Vector2(148, 148));
            makerFace = Picture(frame, Vector2.zero, new Vector2(144, 144));
            makerBoard = Panel("Board", maker.transform, Centre, new Vector2(0, 1), new Vector2(136, 96), new Vector2(MakerWidth, 400));
            Write(flow.T("ui.maker"), makerBoard, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(MakerWidth, 40), 28, Paper, TextAnchor.MiddleCenter, title);
            choices = new Choice[GameFlow.MakerRows];
            for (int i = 0; i < choices.Length; i++)
            {
                RectTransform r = Box("Row", makerBoard, TopLeft, TopLeft, new Vector2(10, -MakerTop - i * MakerLine), new Vector2(MakerWidth - 20, MakerLine - 4), new Color(1, 1, 1, 0.05f));
                var c = choices[i] = new Choice { Box = r, Back = r.GetComponent<Image>(), Arrows = new Text[2] };
                Write(flow.T("ui.maker." + (i == 0 ? "name" : CosmeticCatalog.Slots[i - 1])), r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(110, 28), 18, Bronze, TextAnchor.MiddleLeft);
                c.Value = Write("", r, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(i == 0 ? -10 : -40, 0), new Vector2(i == 0 ? 240 : 170, 28), i == 0 ? 20 : 18, Paper, TextAnchor.MiddleCenter);
                c.Value.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (i == 0) continue;
                c.Less = Box("less", r, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-210, 0), new Vector2(34, 34));
                c.More = Box("more", r, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-4, 0), new Vector2(34, 34));
                c.Arrows[0] = Write("‹", c.Less, Centre, Centre, new Vector2(0, 2), new Vector2(34, 34), 26, Bronze, TextAnchor.MiddleCenter);
                c.Arrows[1] = Write("›", c.More, Centre, Centre, new Vector2(0, 2), new Vector2(34, 34), 26, Bronze, TextAnchor.MiddleCenter);
            }
            float y = MakerTop + choices.Length * MakerLine + 4;
            makerProblem = Write("", makerBoard, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -y), new Vector2(MakerWidth - 20, 22), 15, new Color(0.95f, 0.55f, 0.50f), TextAnchor.MiddleCenter);
            makerKeys = Write("", makerBoard, TopLeft, TopLeft, new Vector2(20, -y - 26), new Vector2(MakerWidth - 30, 70), 15, Bronze);
        }

        void RenderMaker()
        {
            portraits.ShowMaker(flow, time);
            makerBody.texture = makerFace.texture = portraits.Picture;
            makerFace.uvRect = portraits.MakerFace;
            for (int i = 0; i < choices.Length; i++)
            {
                Choice c = choices[i];
                bool here = flow.MakerRow == i;
                c.Back.color = here ? new Color(Bronze.r, Bronze.g, Bronze.b, 0.30f) : Inside(c.Box) ? new Color(1, 1, 1, 0.11f) : new Color(1, 1, 1, 0.05f);
                if (i > 0)
                {
                    Put(c.Value, flow.MakerValue(i));
                    c.Arrows[0].color = Inside(c.Less) ? Bright : Bronze;
                    c.Arrows[1].color = Inside(c.More) ? Bright : Bronze;
                    continue;
                }
                string name = flow.TypedName + Composing, caret = time % 1 < 0.5f ? "|" : "<color=#00000000>|</color>"; // the hidden one keeps the name from moving
                Put(c.Value, name == "" ? (time % 1 < 0.5f ? "|" : "") + flow.T("ui.maker.empty") : name + caret);
                float room = c.Value.rectTransform.sizeDelta.x;
                c.Value.fontSize = 20;
                if (c.Value.preferredWidth > room) c.Value.fontSize = Mathf.FloorToInt(19 * room / c.Value.preferredWidth);
                c.Value.color = name == "" ? Dull : new Color(0.96f, 0.86f, 0.66f);
            }
            Put(makerProblem, flow.NamingProblem == null ? "" : flow.T("ui.naming." + flow.NamingProblem));
            string keys = flow.T("ui.maker.keys").Replace("{0}", flow.T(flow.MakesNewLife ? "ui.maker.begin" : "ui.maker.done"));
            if (makerKeys.text == keys) return;
            makerKeys.text = keys;
            makerBoard.sizeDelta = new Vector2(MakerWidth, MakerTop + choices.Length * MakerLine + 30 + makerKeys.preferredHeight + 14);
        }

        /// <summary>An arrow under the mouse, or the row itself, which goes one step on. The name row is only clicked to write in.</summary>
        public bool HitMaker(out int row, out int step)
        {
            step = 1;
            for (row = 1; row < choices.Length; row++)
            {
                if (!Inside(choices[row].Box)) continue;
                if (Inside(choices[row].Less)) step = -1;
                return true;
            }
            return false;
        }

        /// <summary>The last line under the list says Enter; it can be clicked as well.</summary>
        public bool HitMakerEnd()
        {
            RectTransform r = makerKeys.rectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(r, Pointer, null, out Vector2 at);
            float bottom = r.rect.yMax - makerKeys.preferredHeight;
            return at.x > r.rect.xMin && at.x < r.rect.xMax && at.y > bottom - 4 && at.y < bottom + 22;
        }

        /// <summary>For the automatic run: null when the board stays on the narrowest window and no word runs over its row.</summary>
        public string MakerProblem()
        {
            float low = 96 - makerBoard.sizeDelta.y;
            if (low < -440) return "the board ends at " + low;
            if (136 + MakerWidth > 590) return "the board is off to the right";
            foreach (Choice c in choices) if (c.Value.preferredWidth > c.Value.rectTransform.sizeDelta.x) return "too wide: " + c.Value.text;
            return null;
        }
    }
}
