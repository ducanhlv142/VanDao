using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VanDao.Core;

namespace VanDao
{
    // The map of the wide land. PlainPaper draws it, this only puts names on it and shows where the player stands.
    public sealed partial class Hud
    {
        const float MapWide = 960;
        GameObject mapScreen;
        RectTransform mapPaper, mapDot;
        RawImage mapPicture;
        Text mapNote, mapLegend;
        Texture2D mapTexture;
        World mapWorld;
        int mapKey;
        readonly List<Text> mapNames = new List<Text>();

        /// <summary>The lands are not all of one shape: each is as large as fits the board.</summary>
        float MapScale => Mathf.Min(MapWide / flow.World.Land.Def.Width, mapHigh / flow.World.Land.Def.Height);
        float mapHigh = 540;

        void BuildMap()
        {
            mapScreen = Screen("Map");
            if (flow.World.Plain != null) mapHigh = MapWide * flow.World.Plain.Height / flow.World.Plain.Width;
            float high = mapHigh;
            RectTransform board = Panel("Board", mapScreen.transform, Centre, Centre, new Vector2(0, 0), new Vector2(MapWide + 48, high + 196));
            Write(flow.T("ui.map"), board, TopMid, TopMid, new Vector2(0, -10), new Vector2(MapWide, 48), 32, Paper, TextAnchor.MiddleCenter, title);
            mapNote = Write("", board, TopMid, TopMid, new Vector2(0, -58), new Vector2(MapWide, 48), 17, Bronze, TextAnchor.UpperCenter);
            mapPicture = Picture(board, new Vector2(0, -22), new Vector2(MapWide, high));
            mapPaper = mapPicture.rectTransform;
            mapDot = Box("You", mapPaper, Vector2.zero, Centre, Vector2.zero, Vector2.one * 16, new Color(0.10f, 0.07f, 0.10f));
            Box("light", mapDot, Centre, Centre, Vector2.zero, Vector2.one * 10, new Color(0.62f, 1, 0.92f));
            mapLegend = Write(flow.T("ui.map.legend"), board, BottomMid, BottomMid, new Vector2(0, 36), new Vector2(MapWide, 24), 15, Paper, TextAnchor.MiddleCenter);
            Write(flow.T("ui.map.close"), board, BottomMid, BottomMid, new Vector2(0, 10), new Vector2(MapWide, 24), 15, Bronze, TextAnchor.MiddleCenter);
        }

        void RenderMap()
        {
            World w = flow.World;
            bool any = w.Plain != null && w.KnowsLand;
            Put(mapNote, flow.MapNote);
            Put(mapLegend, flow.T("ui.map.legend") + (w.InTown && w.KnowsRounds ? " " + flow.T("ui.map.legend.rounds") : ""));
            Show(mapPicture.gameObject, any);
            Show(mapLegend.gameObject, any);
            if (!any) return;
            int key = PlainPaper.Key(w);
            if (mapWorld != w || mapKey != key || mapTexture == null) { mapWorld = w; mapKey = key; DrawMap(w); }
            Show(mapDot.gameObject, w.InLand);
            RenderMapGoal();
            mapDot.SetAsLastSibling();
            mapDot.anchoredPosition = (w.SoulOut ? w.SoulPos : w.PlayerPos).ToUnity() * MapScale;
            mapDot.localScale = Vector3.one * (time % 1 < 0.5f ? 1 : 0.75f);
        }

        void DrawMap(World w)
        {
            var marks = new List<(string id, string name, Core.Vec2 at, bool seen)>(flow.Marks());
            PixelCanvas c = PlainPaper.Paint(w, marks);
            if (mapTexture != null && (mapTexture.width != c.W || mapTexture.height != c.H)) { Object.Destroy(mapTexture); mapTexture = null; }
            mapPaper.sizeDelta = new Vector2(w.Land.Def.Width, w.Land.Def.Height) * MapScale;
            if (mapTexture == null) mapTexture = new Texture2D(c.W, c.H, TextureFormat.RGBA32, false) { name = "map", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var dots = new Color32[c.Px.Length];
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    uint p = c.Px[(c.H - 1 - y) * c.W + x]; // a texture starts at its lower edge
                    dots[y * c.W + x] = new Color32((byte)(p >> 16), (byte)(p >> 8), (byte)p, 255);
                }
            mapTexture.SetPixels32(dots);
            mapTexture.Apply(false);
            mapPicture.texture = mapTexture;

            int n = 0;
            void Name(string s, Core.Vec2 at, Color ink)
            {
                if (n == mapNames.Count) mapNames.Add(Write("", mapPaper, Vector2.zero, Centre, Vector2.zero, new Vector2(300, 24), 16, Paper, TextAnchor.MiddleCenter));
                Text t = mapNames[n++];
                Show(t.gameObject, true);
                Put(t, s);
                t.color = ink;
                float half = t.preferredWidth / 2 + 6, x = Mathf.Clamp(at.X * MapScale, half, mapPaper.sizeDelta.x - half), y = at.Y * MapScale;
                t.rectTransform.anchoredPosition = new Vector2(x, y > 50 ? y - 28 : y + 28);
            }
            foreach (var m in marks) Name(m.name, m.at, m.seen ? Paper : Dull);
            foreach (var e in flow.EyeMarks()) Name(e.name, e.at, e.nailed ? new Color(0.74f, 0.68f, 0.80f) : new Color(0.56f, 0.94f, 0.82f));
            foreach (var h in flow.HerbMarks()) if (h.furnace) Name(h.name, h.at, new Color(1, 0.74f, 0.46f)); // herbs are only a leaf on the paper
            if (w.AtPlain) foreach (var h in flow.HaulMarks()) Name(h.name, h.at, new Color(0.93f, 0.82f, 0.60f));
            foreach (var f in flow.FeudMarks()) Name(f.name, f.at, f.side == Side.Blade ? new Color(0.74f, 0.79f, 1) : f.side == Side.Cup ? new Color(1, 0.88f, 0.62f) : new Color(0.94f, 0.80f, 0.72f));
            foreach (var p in flow.BeastMarks()) Name(p.name, p.at, p.found ? new Color(0.94f, 0.78f, 0.56f) : new Color(0.70f, 0.60f, 0.48f));
            foreach (var p in flow.InsightMarks()) Name(p.name, p.at, p.found ? new Color(0.98f, 0.90f, 0.56f) : new Color(0.72f, 0.67f, 0.50f));
            foreach (var s in flow.SoulMarks()) Name(s.name, s.at, new Color(0.72f, 0.94f, 1));
            foreach (var m in flow.FaunaMarks()) Name(m.name, m.at, m.rare ? new Color(1, 0.90f, 0.56f) : new Color(1, 0.56f, 0.42f));
            if (w.Greats != null) foreach (var g in flow.GreatMarks()) Name(g.name, g.at, g.den ? new Color(1, 0.56f, 0.42f) : new Color(1, 0.78f, 0.52f));
            foreach (var g in w.LandMap.Ground.Gates) Name(flow.T("ui.map.gate." + g.Key.ToString().ToLowerInvariant()), g.Value, new Color(0.62f, 0.88f, 0.84f));
            for (int i = n; i < mapNames.Count; i++) Show(mapNames[i].gameObject, false);
        }
    }
}
