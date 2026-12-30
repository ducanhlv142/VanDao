using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    // A talk: the words stand on the scene itself, low and in the middle, the speaker's name in their own colour above them.
    // And in play, the names over the heads of everybody the player has come to know.
    public sealed partial class Hud
    {
        static readonly Color MineInk = new Color(0.60f, 0.93f, 0.86f), TellingInk = new Color(0.86f, 0.80f, 0.70f);
        static readonly Color[] Inks =
        {
            new Color(1, 0.62f, 0.55f), new Color(1, 0.76f, 0.42f), new Color(0.96f, 0.88f, 0.48f), new Color(0.72f, 0.90f, 0.50f), new Color(0.52f, 0.90f, 0.66f),
            new Color(0.48f, 0.84f, 0.96f), new Color(0.62f, 0.75f, 1), new Color(0.80f, 0.70f, 1), new Color(0.98f, 0.68f, 0.90f), new Color(0.95f, 0.66f, 0.70f)
        };
        static readonly int[] TalkSizes = { 21, 24, 28 };
        const float WordsLow = 62, WordsLeast = 190, AnswerWide = 470, BustSize = 290;
        const int MostAnswers = 12;

        /// <summary>Everybody keeps one colour, in the talk, in the log and over the head.</summary>
        static Color InkOf(string id)
        {
            if (id == null) return TellingInk;
            if (id == World.PlayerId) return MineInk;
            int h = 17;
            foreach (char c in id) h = unchecked(h * 31 + c);
            return Inks[(h & 0x7fffffff) % Inks.Length];
        }

        sealed class AnswerView { public RectTransform Box, Mark; public Image Back; public Text Number, Words; }

        Image talkShade;
        Text talkWho, talkWords, talkNext, talkHint;
        AnswerView[] answers;
        RawImage bust;
        string shownPage;
        int shownTyped = -1, shownSize = -1;
        float shownWide;

        static void Outline(Text t, float thick, float strength)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.02f, 0.02f, 0.05f, strength);
            o.effectDistance = new Vector2(thick, -thick);
        }

        void BuildTalk()
        {
            talk = Screen("Talk");
            RectTransform shade = Box("Shade", talk.transform, Vector2.zero, new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 430), Color.black);
            shade.anchorMax = new Vector2(1, 0);
            shade.sizeDelta = new Vector2(0, 430);
            talkShade = shade.GetComponent<Image>();
            talkShade.sprite = Rise;
            bust = Picture(talk.transform, Vector2.zero, Vector2.one * BustSize);
            bust.rectTransform.anchorMin = bust.rectTransform.anchorMax = bust.rectTransform.pivot = Vector2.zero;
            talkWho = Write("", talk.transform, BottomMid, BottomMid, Vector2.zero, new Vector2(1000, 40), 28, Paper, TextAnchor.LowerCenter, title, false);
            talkWho.supportRichText = true;
            Outline(talkWho, 1.6f, 0.95f);
            talkWords = Write("", talk.transform, BottomMid, new Vector2(0.5f, 1), Vector2.zero, new Vector2(1000, 120), 24, Paper, TextAnchor.UpperCenter, null, false);
            talkWords.supportRichText = true;
            talkWords.lineSpacing = 1.12f;
            Outline(talkWords, 1.4f, 0.95f);
            talkNext = Write("▼", talk.transform, BottomMid, BottomMid, new Vector2(0, 40), new Vector2(40, 24), 16, Bright, TextAnchor.MiddleCenter);
            talkHint = Write("", talk.transform, BottomMid, BottomMid, new Vector2(0, 12), new Vector2(1100, 24), 15, new Color(0.84f, 0.80f, 0.72f, 0.85f), TextAnchor.MiddleCenter);
            Answer((RectTransform)talk.transform, () => flow.TalkOn()); // anywhere
            answers = new AnswerView[MostAnswers];
            for (int i = 0; i < answers.Length; i++)
            {
                RectTransform r = Box("Answer", talk.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(AnswerWide, 42), Color.white);
                var v = answers[i] = new AnswerView { Box = r, Back = r.GetComponent<Image>() };
                v.Mark = Box("mark", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(4, 30), Bright);
                v.Number = Write("", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(34, 28), 17, Bronze, TextAnchor.MiddleLeft);
                v.Words = Write("", r, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(48, 0), new Vector2(AnswerWide - 62, 30), 19, Paper, TextAnchor.MiddleLeft);
                int row = i;
                Answer(r, () => { sound("ui"); flow.PickAnswer(row); }, () => flow.PointAnswerRow(row));
            }
        }

        void RenderTalk(World w)
        {
            float wide = root.rect.width;
            bool someone = flow.TalkingTo != null, room = wide >= 1500; // on a narrow window the words need the whole width, and the people are in sight anyway
            Show(bust.gameObject, someone && room);
            if (someone && room)
            {
                portraits.ShowTalker(w, flow.TalkingTo, time);
                bust.texture = portraits.Picture;
                bust.rectTransform.anchoredPosition = new Vector2(24, 0);
            }
            else if (portraits.view.enabled) portraits.Hide();

            float across = Mathf.Min(1060, wide - (room ? 2 * (BustSize + 40) : 120));
            string page = flow.TalkPage;
            int size = TalkSizes[flow.Settings.TextSize], typed = flow.TalkTyped;
            if (shownPage != page || shownSize != size || shownWide != across)
            {
                shownPage = page;
                shownSize = size;
                shownWide = across;
                shownTyped = -1;
                talkWords.fontSize = size;
                talkWords.fontStyle = someone ? FontStyle.Normal : FontStyle.Italic;
                talkWords.rectTransform.sizeDelta = new Vector2(across, 100);
                talkWords.text = page;
                float tall = talkWords.preferredHeight, top = Mathf.Max(WordsLeast, tall + WordsLow);
                talkWords.rectTransform.sizeDelta = new Vector2(across, tall);
                talkWords.rectTransform.anchoredPosition = new Vector2(0, top);
                talkWho.rectTransform.anchoredPosition = new Vector2(0, top + 8);
                ((RectTransform)talkShade.transform).sizeDelta = new Vector2(0, (top + 50) * 1.45f);
                LowestTalk = Mathf.Min(LowestTalk, top + 48);
                TallestTalk = Mathf.Max(TallestTalk, top + 48);
            }
            if (shownTyped != typed)
            {
                shownTyped = typed;
                // The letters still to come hold their place unseen, so that no word jumps to the next line while it is told.
                talkWords.text = typed >= page.Length ? page : page.Substring(0, typed) + "<color=#00000000>" + page.Substring(typed) + "</color>";
            }
            Color dark = new Color(0.02f, 0.02f, 0.05f, 0.95f * flow.Settings.Panel / Settings.Full);
            talkShade.color = dark;
            string who = flow.SpeakerName ?? "", role = flow.SpeakerRole;
            talkWho.color = InkOf(flow.TalkingTo);
            Put(talkWho, role == null ? who : who + "  <size=17><color=#D8CDB8>" + role + "</color></size>");

            bool ask = flow.AnswerRows > 0 && (flow.CanAnswer || !flow.Guided);
            float y = talkWho.rectTransform.anchoredPosition.y + 48;
            for (int i = answers.Length - 1; i >= 0; i--)
            {
                AnswerView v = answers[i];
                bool there = ask && i < flow.AnswerRows;
                Show(v.Box.gameObject, there);
                if (!there) continue;
                Put(v.Words, flow.AnswerText(i));
                Put(v.Number, i < 10 ? ((i + 1) % 10).ToString() : "");
                float tall = Mathf.Max(38, v.Words.preferredHeight + 14);
                v.Words.rectTransform.sizeDelta = new Vector2(AnswerWide - 62, tall);
                v.Box.sizeDelta = new Vector2(AnswerWide, tall);
                v.Box.anchoredPosition = new Vector2(-Mathf.Max(30, (wide - 1700) / 2), y);
                y += tall + 5;
                bool here = i == flow.AnswerRow;
                v.Back.color = here ? new Color(0.42f, 0.29f, 0.16f, 0.94f) : new Color(0.05f, 0.05f, 0.10f, 0.80f);
                v.Words.color = here ? new Color(1, 0.94f, 0.78f) : Paper;
                Show(v.Mark.gameObject, here);
                v.Mark.sizeDelta = new Vector2(4, tall - 10);
            }
            TallestAnswers = Mathf.Max(TallestAnswers, ask ? y : 0);
            bool more = flow.PageWhole && !ask;
            Show(talkNext.gameObject, more);
            talkNext.rectTransform.anchoredPosition = new Vector2(0, 38 + 3 * Mathf.Sin(time * 5));
            Put(talkNext, flow.LastPage ? "■" : "▼");
            Put(talkHint, flow.T(ask ? "ui.talk.hint.answer" : "ui.talk.hint"));
        }

        /// <summary>For the automatic run: how high the words, and the answers over them, have reached.</summary>
        public float LowestTalk { get; private set; } = 999;
        public float TallestTalk { get; private set; }
        public float TallestAnswers { get; private set; }

        // ---- names over heads ----

        GameObject namesScreen;
        readonly List<Text> nameViews = new List<Text>();
        readonly List<Rect> namesPlaced = new List<Rect>();
        /// <summary>How many names stand over heads now.</summary>
        public int NamesShown { get; private set; }

        void RenderNames()
        {
            bool on = flow.Screen == GameScreen.Play && flow.Settings.ShowNames;
            Show(namesScreen, on);
            int n = 0;
            namesPlaced.Clear();
            if (on)
            {
                stage.FindHeads();
                Vector2 size = root.rect.size;
                bool barking = barkPanel.activeSelf;
                Vector2 bark = barking ? stage.BarkAt : Vector2.zero;
                stage.Heads.Sort((a, b) => a.Far.CompareTo(b.Far)); // the nearest keeps its place
                foreach (StageView.Head h in stage.Heads)
                {
                    float clear = 1 - Mathf.Clamp01((h.Far - 6) / 5); // a crowd far off is only a crowd
                    if (clear <= 0.02f || barking && Vector2.Distance(bark, h.Top) < 1.2f) continue;
                    string name = flow.NameOver(h.Id);
                    if (name == null) continue;
                    if (n == nameViews.Count)
                    {
                        Text made = Write("", namesScreen.transform, Centre, BottomMid, Vector2.zero, new Vector2(300, 24), 17, Paper, TextAnchor.LowerCenter, null, false);
                        made.horizontalOverflow = HorizontalWrapMode.Overflow;
                        Outline(made, 1.2f, 0.9f);
                        nameViews.Add(made);
                    }
                    Text t = nameViews[n];
                    Vector2 s = stage.ShareOf(h.Top);
                    if (s.x < -0.05f || s.x > 1.05f || s.y < 0 || s.y > 1.05f) continue;
                    n++;
                    Show(t.gameObject, true);
                    Put(t, name);
                    Color ink = InkOf(h.Id);
                    ink.a = 0.35f + 0.65f * clear;
                    if (clear < 0.4f) ink.a = clear / 0.4f * 0.59f;
                    t.color = ink;
                    float half = t.preferredWidth / 2 + 3;
                    var at = new Vector2(Mathf.Round((s.x - 0.5f) * size.x), Mathf.Round((s.y - 0.5f) * size.y));
                    for (int tries = 0; tries < 4; tries++)
                    {
                        var mine = new Rect(at.x - half, at.y, half * 2, 21);
                        int hit = namesPlaced.FindIndex(r => r.Overlaps(mine));
                        if (hit < 0) break;
                        at.y = namesPlaced[hit].yMax + 1;
                    }
                    namesPlaced.Add(new Rect(at.x - half, at.y, half * 2, 21));
                    t.rectTransform.anchoredPosition = at;
                }
            }
            NamesShown = n;
            for (int i = n; i < nameViews.Count; i++) Show(nameViews[i].gameObject, false);
        }
    }
}
