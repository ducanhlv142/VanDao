using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>What grows in the wide lands, open or waiting, and the furnace with whatever burns in it.</summary>
    public sealed partial class StageView
    {
        static readonly Color FireLight = new Color(1, 0.62f, 0.30f), Smoke = new Color(1, 0.90f, 0.62f);
        SpriteRenderer[] beds;
        SpriteRenderer kiln, kilnGlow;
        float kilnHeat, kilnBits;

        void MakeHerbs(Transform people, Transform fx)
        {
            int most = 0;
            foreach (Place land in new[] { Place.Plain, Place.Coast, Place.Town }) most = Mathf.Max(most, flow.World.HerbsOf(land).Beds.Count);
            beds = new SpriteRenderer[most];
            for (int i = 0; i < most; i++) beds[i] = bank.Make("herb_dike", people, 0);
            kiln = bank.Make("furnace_plain", people, 0);
            kilnGlow = bank.Make("furnace_glow", fx, ShadowOrder - 1, false);
            HideHerbs();
        }

        void HideHerbs()
        {
            foreach (SpriteRenderer r in beds) r.enabled = false;
            kiln.enabled = kilnGlow.enabled = false;
        }

        void ShowHerbs(World w, float dt)
        {
            if (!w.OverVein || w.Alchemy == null) { if (kiln.enabled) HideHerbs(); return; }
            HerbMap m = w.HerbsOf(w.Place);
            for (int i = 0; i < beds.Length; i++)
            {
                BedState state = i < m.Beds.Count ? w.StateOfBed(i) : BedState.Unseen;
                bool on = i < m.Beds.Count && state != BedState.Picked && state != BedState.Unseen && !w.IsSunk(m.Beds[i].at);
                beds[i].enabled = on;
                if (!on) continue;
                (HerbDef herb, Core.Vec2 at) = m.Beds[i];
                beds[i].sprite = bank.Get(herb.Id.Replace('.', '_') + (state == BedState.Open ? "" : "_shut"));
                beds[i].transform.localPosition = at.ToUnity();
                beds[i].sortingOrder = OrderAt(at.Y);
                beds[i].color = herb.Need == HerbNeed.Gaze ? new Color(1, 1, 1, gaze) : Color.white; // it comes with the sight and goes with it
                if (state == BedState.Open && herb.Need == HerbNeed.Lair && dt > 0 && bits.Range(0, 1) < dt * 2) bits.Spawn(Bit.Spark, at.ToUnity() + new Vector2(bits.Range(-0.2f, 0.2f), 0.3f), new Vector2(0, 1.2f), 0.6f, 0.05f);
            }

            Vector2 place = m.Furnace.ToUnity();
            kiln.enabled = kilnGlow.enabled = true;
            kiln.sprite = bank.Get("furnace_" + w.Place.ToString().ToLowerInvariant());
            kiln.transform.localPosition = place + new Vector2(0, 0.55f); // whoever tends it stands before it, not in it
            kiln.sortingOrder = OrderAt(place.y + 0.55f);
            Brewing b = w.Batch;
            float heat = b == null ? 0.18f : b.Heat / Brewing.Burst;
            kilnHeat = Mathf.MoveTowards(kilnHeat, heat, Time.unscaledDeltaTime * 1.5f);
            kilnGlow.transform.localPosition = place + new Vector2(0, 0.7f);
            Color c = FireLight;
            c.a = Mathf.Clamp01(kilnHeat * 0.9f + 0.05f * Mathf.Sin(time * (3 + 9 * kilnHeat)));
            kilnGlow.color = c;
            if (b == null || dt <= 0) return;
            Vector2 mouth = place + new Vector2(0, 1.9f);
            for (kilnBits += dt * (6 + 30 * kilnHeat); kilnBits > 1; kilnBits--)
            {
                float side = bits.Range(-0.3f, 0.3f);
                bits.Spawn(kilnHeat > 0.5f && bits.Range(0, 1) < 0.5f ? Bit.Spark : b.InBand ? Bit.Gold : Bit.Mist, mouth + new Vector2(side, 0), new Vector2(side + b.Gust * 1.6f, 0.8f + kilnHeat * 1.6f), 0.7f, b.InBand ? 0.08f : 0.14f);
                if (b.Feeding) bits.Spawn(Bit.Qi, playerAt + new Vector2(side, 0.7f), (place + new Vector2(0, 0.8f) - playerAt - new Vector2(side, 0.7f)) * 2, 0.45f, 0.09f);
                if (b.FoulMs > b.FoulLimit / 2) bits.Spawn(Bit.Shade, mouth + new Vector2(side, 0.1f), new Vector2(side, 0.9f), 0.9f, 0.26f);
            }
        }

        void HerbEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.FurnaceFound: Wave(at, 2.2f, FireLight); break;
                case EventKind.BrewBegan: bits.Burst(Bit.Mist, 14, at + Vector2.up * 0.9f, 1.4f, 0.7f, 0.2f); break;
                case EventKind.PillTurned: Wave(at, 1.4f + 0.6f * e.Amount, GoldQi); bits.Burst(Bit.Gold, 14 + 10 * e.Amount, at + Vector2.up, 2.4f, 0.8f, 0.1f); break;
                case EventKind.BrewEnded:
                    Vector2 fire = w.OverVein ? w.HerbsOf(w.Place).Furnace.ToUnity() + Vector2.up : at;
                    if (e.Amount > 0) { Wave(fire, 1.2f + e.Amount, Smoke); bits.Burst(Bit.Gold, 20 * e.Amount, fire, 2.6f, 1, 0.11f); }
                    else if (e.Tag == "burst") { shake = Mathf.Max(shake, 0.22f); bits.Burst(Bit.Spark, 40, fire, 5, 0.7f, 0.13f); bits.Burst(Bit.Shade, 16, fire, 2, 1, 0.4f); }
                    else bits.Burst(Bit.Shade, 18, fire, 1.2f, 1.1f, 0.32f);
                    break;
                case EventKind.PillTaken: Wave(at, 1.1f, GoldQi); bits.Burst(Bit.Gold, 14, at + Vector2.up * Body, 1.4f, 0.7f, 0.09f); break;
                case EventKind.PillFaded: bits.Burst(Bit.Mist, 8, at + Vector2.up * Body, 0.8f, 0.7f, 0.16f); break;
            }
        }
    }
}
