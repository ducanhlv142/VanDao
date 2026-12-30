using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The wide land outside the dike. Its fields and roads are laid out once for each world, everything else follows the rules.</summary>
    public sealed partial class StageView
    {
        static readonly Color PlainSky = new Color(0.84f, 0.84f, 0.82f);
        /// <summary>How far the camera may look past the last bund.</summary>
        const float PlainMargin = 5;
        Transform fields;
        PlainMap laidOut;
        readonly List<SpriteRenderer> fieldTiles = new List<SpriteRenderer>(), lairBodies = new List<SpriteRenderer>();

        void MakePlain()
        {
            fields = new GameObject("Fields").transform;
            fields.SetParent(wilds, false);
            PlainDef d = flow.World.Plain;
            SpriteRenderer post = bank.Make("wild_post", landing, OrderAt(d.LandingGate.Y));
            post.transform.localPosition = d.LandingGate.ToUnity() + new Vector2(0.35f, 0.1f);
        }

        void ResetPlain(World w)
        {
            fields.gameObject.SetActive(w.AtPlain);
            ResetCoast(w);
            ResetTown(w);
            ResetSky(w);
            ResetMount(w);
            ResetNether(w);
            foreach (SpriteRenderer r in lairBodies) r.enabled = false;
            if (!w.InLand) return;
            while (lairBodies.Count < w.LandMap.Lairs.Count) lairBodies.Add(bank.Make("foe_boar", wilds, 0));
            if (!w.AtPlain || laidOut == w.PlainLand) return;
            laidOut = w.PlainLand;
            List<PlainTile> tiles = PlainGround.Of(laidOut, w.Plain);
            for (int i = 0; i < tiles.Count; i++)
            {
                if (i == fieldTiles.Count) fieldTiles.Add(bank.Make(tiles[i].Picture, fields, 0));
                SpriteRenderer r = fieldTiles[i];
                r.sprite = bank.Get(tiles[i].Picture);
                r.sortingOrder = GroundOrder + tiles[i].Layer;
                r.transform.localPosition = tiles[i].At.ToUnity();
                r.enabled = true;
            }
            for (int i = tiles.Count; i < fieldTiles.Count; i++) fieldTiles[i].enabled = false;
        }

        /// <summary>Beasts that are not near enough to matter to the rules still lie where they live.</summary>
        void ShowLairs(World w)
        {
            List<(Core.Vec2 at, string foe)> lairs = w.LandMap.Lairs;
            for (int i = 0; i < lairBodies.Count; i++)
            {
                SpriteRenderer r = lairBodies[i];
                r.enabled = i < lairs.Count && !w.IsLairEmpty(i) && !w.IsLairAsleep(i) && !(w.ShadeHere && w.NearLair == i);
                if (!r.enabled) continue;
                (Core.Vec2 at, string foe) = lairs[i];
                r.sprite = bank.Get("foe_" + foe);
                r.transform.localPosition = at.ToUnity();
                r.transform.localScale = new Vector3(1, 1 + 0.03f * Mathf.Sin(time * 1.6f + i), 1);
                r.sortingOrder = OrderAt(at.Y);
                r.color = new Color(0.7f, 0.7f, 0.76f);
            }
        }
    }
}
