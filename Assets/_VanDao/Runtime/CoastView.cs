using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>
    /// The flats and the tide over them. Nothing is repainted when the water moves: one picture of how low the ground lies is cut at another height
    /// for each sheet of water, and each sheet is seen only inside its cut. CoastGround says what lies where.
    /// </summary>
    public sealed partial class StageView
    {
        static readonly Color CoastSky = new Color(0.86f, 0.88f, 0.9f);
        /// <summary>Where the calf lies, from the landmark.</summary>
        static readonly Vector2 CalfAt = new Vector2(0, 1.5f);
        /// <summary>Room between two layers of the shore, so no mask reaches into the next one.</summary>
        static int ShoreOrder(int layer) => GroundOrder + layer * 10;

        Transform shore;
        PlainMap shoreOf;
        Texture2D lowness;
        Sprite cut;
        SpriteMask sandCut, foamCut, shallowCut, deepCut;
        Transform shallowSheet, deepSheet;
        readonly List<SpriteRenderer> shoreTiles = new List<SpriteRenderer>();
        SpriteRenderer calfBody, stepGlow, wade;

        void MakeCoast(Transform people)
        {
            shore = new GameObject("Shore").transform;
            shore.SetParent(wilds, false);
            shore.gameObject.SetActive(false);
            CoastDef d = flow.World.Coast;
            SpriteMask Cut(string name, int layer)
            {
                SpriteMask m = new GameObject(name).AddComponent<SpriteMask>();
                m.transform.SetParent(shore, false);
                m.transform.localPosition = new Vector3(-CoastGround.Margin, -CoastGround.Margin, 0);
                if (bank.mask != null) m.sharedMaterial = bank.mask;
                m.isCustomRangeActive = true;
                m.frontSortingOrder = ShoreOrder(layer) + 4;
                m.backSortingOrder = ShoreOrder(layer) - 4;
                return m;
            }
            sandCut = Cut("Sand", CoastGround.Sand);
            foamCut = Cut("Foam", CoastGround.Foam);
            shallowCut = Cut("Shallow", CoastGround.Shallow);
            deepCut = Cut("Deep", CoastGround.Deep);
            sandCut.alphaCutoff = CoastGround.CutOf(CoastGround.SandFrom);
            // The water drifts, so its sheets are one tile wider than the ground on the side they come from.
            Transform Sheet(string picture, int layer)
            {
                Transform sheet = new GameObject(picture).transform;
                sheet.SetParent(shore, false);
                for (float y = -CoastGround.Margin - CoastGround.TileSize; y < d.Height + CoastGround.Margin; y += CoastGround.TileSize)
                    for (float x = -CoastGround.Margin - CoastGround.TileSize; x < d.Width + CoastGround.Margin; x += CoastGround.TileSize)
                    {
                        SpriteRenderer r = bank.Make(picture, sheet, ShoreOrder(layer));
                        r.transform.localPosition = new Vector3(x, y, 0);
                        r.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                    }
                return sheet;
            }
            Sheet("coast_foam", CoastGround.Foam);
            shallowSheet = Sheet("coast_shallow", CoastGround.Shallow);
            deepSheet = Sheet("coast_deep", CoastGround.Deep);
            stepGlow = bank.Make("coast_glow", shore, ShoreOrder(CoastGround.Deep + 1), false);
            calfBody = bank.Make("coast_calf", shore, 0);
            wade = bank.Make("coast_ring", people, 0);
            wade.enabled = false;
        }

        void ResetCoast(World w)
        {
            shore.gameObject.SetActive(w.AtCoast);
            wade.enabled = false;
            if (!w.AtCoast || shoreOf == w.LandMap) return;
            shoreOf = w.LandMap;
            CutHeights(shoreOf, w.Coast);
            List<PlainTile> tiles = CoastGround.Of(shoreOf, w.Coast);
            for (int i = 0; i < tiles.Count; i++)
            {
                if (i == shoreTiles.Count) shoreTiles.Add(bank.Make(tiles[i].Picture, shore, 0));
                SpriteRenderer r = shoreTiles[i];
                r.sprite = bank.Get(tiles[i].Picture);
                r.sortingOrder = ShoreOrder(tiles[i].Layer);
                // The cut holds the low ground, and sand lies where that is not.
                r.maskInteraction = tiles[i].Layer == CoastGround.Sand ? SpriteMaskInteraction.VisibleOutsideMask : SpriteMaskInteraction.None;
                r.transform.localPosition = tiles[i].At.ToUnity();
                r.enabled = true;
            }
            for (int i = tiles.Count; i < shoreTiles.Count; i++) shoreTiles[i].enabled = false;
            Vector2 calf = shoreOf.Ground.Points["mangrove"].ToUnity() + CalfAt;
            calfBody.transform.localPosition = calf;
            calfBody.sortingOrder = OrderAt(calf.y);
            stepGlow.transform.localPosition = shoreOf.Ground.Points[CoastDef.Steps].ToUnity() + new Vector2(0, 1.9f);
        }

        /// <summary>The whole land in one small picture. The lower the ground, the more solid the dot.</summary>
        void CutHeights(PlainMap m, CoastDef d)
        {
            const int Dots = CoastGround.HeightDots, Margin = CoastGround.Margin;
            int wide = Mathf.CeilToInt(d.Width + 2 * Margin) * Dots, high = Mathf.CeilToInt(d.Height + 2 * Margin) * Dots;
            if (lowness == null)
            {
                lowness = new Texture2D(wide, high, TextureFormat.RGBA32, false, true) { name = "lowness", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                cut = Sprite.Create(lowness, new Rect(0, 0, wide, high), Vector2.zero, Dots, 0, SpriteMeshType.FullRect);
                sandCut.sprite = foamCut.sprite = shallowCut.sprite = deepCut.sprite = cut;
            }
            var dots = new Color32[wide * high];
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                    dots[y * wide + x] = new Color32(255, 255, 255, CoastGround.MaskOf(CoastGround.Shown(m, d, (x + 0.5f) / Dots - Margin, (y + 0.5f) / Dots - Margin)));
            lowness.SetPixels32(dots);
            lowness.Apply(false);
        }

        void ShowCoast(World w)
        {
            if (!w.AtCoast) return;
            float level = w.WaterLevel + 0.004f * Mathf.Sin(time * 0.9f); // it never lies quite still
            foamCut.alphaCutoff = CoastGround.CutOf(level + CoastGround.FoamOver);
            shallowCut.alphaCutoff = CoastGround.CutOf(level);
            deepCut.alphaCutoff = CoastGround.CutOf(level - w.Coast.Deep);
            shallowSheet.localPosition = Drift(0.35f, 0.12f);
            deepSheet.localPosition = Drift(0.2f, 0.3f);
            stepGlow.enabled = !w.SeaSettled && w.IsSunk(shoreOf.Ground.Points[CoastDef.Steps]);
            stepGlow.color = new Color(1, 1, 1, 0.75f + 0.25f * Mathf.Sin(time * 1.7f));
            calfBody.enabled = w.CalfState == "stranded";
            calfBody.transform.localScale = new Vector3(1, 1 + 0.02f * Mathf.Sin(time * 1.3f), 1);
            string beacon = w.BeaconLit ? "coast_beacon_lit" : "coast_beacon";
            for (int i = 0; i < shoreOf.Props.Count; i++) if (shoreOf.Props[i] == "coast_beacon") wildWood[i].sprite = bank.Get(beacon);
            bool above = w.StandsOnWater || Aloft > 0.05f;
            wade.enabled = w.PlayerAlive && !above && w.Depth > 0.03f;
            if (!wade.enabled) return;
            wade.sprite = bank.Get(w.IsSunk(w.PlayerPos) ? "coast_waist" : "coast_ring");
            wade.transform.localPosition = playerAt;
            wade.sortingOrder = OrderAt(playerAt.y) + 4;
        }

        /// <summary>By whole dots, and back to the start after one tile, where the picture repeats.</summary>
        Vector3 Drift(float right, float up)
        {
            const int Ppu = PixelScreen.PerUnit;
            return new Vector3(Mathf.Floor(Mathf.Repeat(time * right, CoastGround.TileSize) * Ppu) / Ppu, Mathf.Floor(Mathf.Repeat(time * up, CoastGround.TileSize) * Ppu) / Ppu, 0);
        }

        /// <summary>How far somebody has gone down into deep water, in the picture only.</summary>
        static float SunkBy(World w) => w.IsSunk(w.PlayerPos) && !w.StandsOnWater ? 12f / PixelScreen.PerUnit : 0;
    }
}
