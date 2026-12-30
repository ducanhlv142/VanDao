using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    // The name that is being read out, how long until it counts, and how much is left on the stone.
    public sealed partial class Hud
    {
        const float CallWide = 560, ReadBar = 480;
        GameObject readPanel;
        Text readName, readOwn, readCough;
        RectTransform readTime, readCuts;
        static readonly Color ReadCalm = new Color(0.70f, 0.74f, 0.86f), ReadOpen = new Color(1, 0.86f, 0.46f), ReadStone = new Color(0.72f, 0.68f, 0.62f);

        void BuildReading(Transform play)
        {
            RectTransform p = Panel("Reading", play, TopMid, TopMid, new Vector2(40, -14), new Vector2(CallWide, 138));
            readPanel = p.gameObject;
            readName = Write("", p, TopMid, TopMid, new Vector2(0, -8), new Vector2(CallWide - 20, 56), 38, Bright, TextAnchor.MiddleCenter, title);
            Box("Track", p, TopMid, TopMid, new Vector2(0, -68), new Vector2(ReadBar, 10), new Color(0, 0, 0, 0.45f));
            readTime = Box("Time", p, TopMid, TopMid, new Vector2(0, -68), new Vector2(ReadBar, 10), ReadCalm);
            readOwn = Write("", p, TopLeft, TopLeft, new Vector2(20, -82), new Vector2(340, 26), 17, Paper, TextAnchor.MiddleLeft);
            readCough = Write("", p, TopRight, TopRight, new Vector2(-20, -82), new Vector2(220, 26), 17, Greenish, TextAnchor.MiddleRight);
            Box("Stone track", p, TopMid, TopMid, new Vector2(0, -114), new Vector2(ReadBar, 8), new Color(0, 0, 0, 0.45f));
            readCuts = Box("Stone", p, TopMid, TopMid, new Vector2(0, -114), new Vector2(ReadBar, 8), ReadStone);
        }

        void RenderReading()
        {
            World w = flow.World;
            NameReading r = w.Reading;
            Show(readPanel, r != null);
            if (r == null) return;
            ReadingPart part = w.PartOf(r);
            float since = w.TimeMs - r.CallMs;
            Put(readName, part == ReadingPart.Gap ? "" : flow.CalledName);
            readName.color = part == ReadingPart.Open ? ReadOpen : Bright;
            // It runs in from both ends while the name is only being said, and stands full while it counts.
            readTime.sizeDelta = new Vector2(ReadBar * (part == ReadingPart.Warn ? since / w.Stele.WarnMs : part == ReadingPart.Open ? 1 : 0), 10);
            readTime.GetComponent<Image>().color = part == ReadingPart.Open ? ReadOpen : ReadCalm;
            Put(readOwn, flow.T("ui.stele.hud.ours").Replace("{0}", flow.SteleWord));
            Put(readCough, r.Helped && r.Own && part != ReadingPart.Gap ? flow.T("ui.stele.hud.cough") : "");
            readCuts.sizeDelta = new Vector2(ReadBar * (1 - r.Cuts / (float)r.Need), 8);
        }
    }
}
