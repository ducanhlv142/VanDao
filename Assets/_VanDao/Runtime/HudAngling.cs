using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    // How far the arm is back, and then how tight the line is, how much fight is left in the fish, and which way the rod should lean.
    public sealed partial class Hud
    {
        const float RodBar = 250, LeanHigh = 104;
        GameObject rodPanel, rodPower;
        Bar rodTension, rodVigour, rodOut, rodWind;
        RectTransform leanGood, leanNeedle;
        Image leanGoodImage, leanNeedleImage, tensionImage;
        static readonly Color RodCalm = new Color(0.56f, 0.84f, 0.74f), RodTight = new Color(1, 0.42f, 0.32f), RodGold = new Color(1, 0.84f, 0.42f), RodSpent = new Color(0.94f, 0.62f, 0.44f);

        void BuildAngling(Transform play)
        {
            RectTransform p = Panel("Fishing", play, Centre, Centre, new Vector2(0, 238), new Vector2(RodBar + 210, LeanHigh + 28));
            rodPanel = p.gameObject;
            Bar Row(string key, float y, Color c) { Write(flow.T(key), p, TopLeft, TopLeft, new Vector2(18, y), new Vector2(84, 24), 16, Paper); return MakeBar(p, TopLeft, TopLeft, new Vector2(104, y - 4), new Vector2(RodBar, 12), c); }
            rodTension = Row("ui.fish.tension", -16, RodCalm);
            tensionImage = rodTension.Fill.GetComponent<Image>();
            // Past this mark the line begins to give.
            Box("mark", p, TopLeft, TopLeft, new Vector2(107 + RodBar * 0.85f / 1.15f, -17), new Vector2(3, 22), RodTight);
            rodVigour = Row("ui.fish.vigour", -54, RodSpent);
            rodOut = Row("ui.fish.line_out", -92, new Color(0.70f, 0.80f, 0.94f));
            RectTransform track = Box("lean", p, TopRight, TopRight, new Vector2(-30, -14), new Vector2(26, LeanHigh), new Color(0.12f, 0.10f, 0.17f));
            leanGood = Box("good", track, Centre, Centre, Vector2.zero, new Vector2(22, LeanHigh * 0.42f), RodGold);
            leanGoodImage = leanGood.GetComponent<Image>();
            leanNeedle = Box("needle", track, Centre, Centre, Vector2.zero, new Vector2(36, 6), Color.white);
            leanNeedleImage = leanNeedle.GetComponent<Image>();
            Show(rodPanel, false);
            RectTransform q = Panel("Casting", play, Centre, Centre, new Vector2(0, 120), new Vector2(RodBar + 36, 34));
            rodPower = q.gameObject;
            rodWind = MakeBar(q, Centre, Centre, Vector2.zero, new Vector2(RodBar, 12), RodGold);
            Show(rodPower, false);
        }

        void RenderAngling()
        {
            Angling r = flow.World.Rod;
            bool on = r != null && flow.Screen == GameScreen.Play;
            Show(rodPower, on && r.Step == AnglingStep.Wind);
            Show(rodPanel, on && r.Step == AnglingStep.Fight);
            if (!on) return;
            if (r.Step == AnglingStep.Wind) Set(rodWind, r.Power);
            if (r.Step != AnglingStep.Fight) return;
            World w = flow.World;
            Set(rodTension, r.Tension / 1.15f);
            tensionImage.color = Color.Lerp(RodCalm, RodTight, Mathf.Clamp01(r.Strain + (r.Tension > 0.85f ? 0.35f : 0)));
            Set(rodVigour, r.Vigour);
            Set(rodOut, r.Reach / w.Angler.LineMost);
            float good = r.Run * (r.Water.Trick == "yield" ? 1 : -1);
            leanGood.anchoredPosition = new Vector2(0, good * LeanHigh * 0.29f);
            leanGoodImage.color = new Color(RodGold.r, RodGold.g, RodGold.b, r.Run == 0 ? 0 : r.Warned ? 0.45f : 0.9f);
            leanNeedle.anchoredPosition = new Vector2(0, Mathf.Clamp(r.Lean + r.Drift, -1, 1) * LeanHigh * 0.46f);
            leanNeedleImage.color = r.Run != 0 && w.Hold > 0.4f ? RodCalm : Color.white;
        }
    }
}
