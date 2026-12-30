using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Qi as the player sees it when they look for it: the vein under the wide lands, where it comes up, what lies buried, and other people passing over on their swords.</summary>
    public sealed partial class StageView
    {
        const int MostBuried = 10;
        const float RideHigh = 0.62f, PassHigh = 4.2f, PassSpeed = 7.5f;
        static readonly Color VeinSky = new Color(0.36f, 0.46f, 0.56f), DullQi = new Color(0.62f, 0.58f, 0.70f);

        readonly List<LineRenderer> threadWide = new List<LineRenderer>(), threadThin = new List<LineRenderer>();
        SpriteRenderer[] eyeRings, eyeGlows, buried;
        SpriteRenderer eyeNail, passMount;
        FigureRig passer;
        VeinMap veinShown;
        Transform veinRoot;
        float gaze, veinFlow, passIn = 9;
        int arrivals;
        Vector2 passAt, passWay;
        bool passing;

        void MakeVeins(Transform people, Transform fx)
        {
            veinRoot = new GameObject("Vein").transform;
            veinRoot.SetParent(fx, false);
            int n = flow.World.Veins.Eyes;
            eyeRings = new SpriteRenderer[n];
            eyeGlows = new SpriteRenderer[n];
            for (int i = 0; i < n; i++)
            {
                eyeRings[i] = bank.Make("vein_ring_plain", wilds, StainOrder + 1);
                eyeGlows[i] = bank.Make("vein_glow", fx, ShadowOrder - 2, false);
            }
            buried = new SpriteRenderer[MostBuried];
            for (int i = 0; i < MostBuried; i++) buried[i] = bank.Make("vein_glow", fx, ArcOrder - 2, false);
            eyeNail = bank.Make("vein_nail", people, 0);
            passer = FigureRig.Create(bank, "Passer", people);
            passMount = bank.Make("flying_sword", people, 0, false);
            HideVeins();
        }

        void HideVeins()
        {
            foreach (SpriteRenderer r in eyeRings) r.enabled = false;
            foreach (SpriteRenderer r in eyeGlows) r.enabled = false;
            foreach (SpriteRenderer r in buried) r.enabled = false;
            for (int i = 0; i < threadWide.Count; i++) threadWide[i].enabled = threadThin[i].enabled = false;
            eyeNail.enabled = passMount.enabled = false;
            if (passer.gameObject.activeSelf) passer.gameObject.SetActive(false);
        }

        /// <summary>After the place or the world has changed.</summary>
        void ResetVeins(World w)
        {
            HideVeins();
            HideHerbs();
            HideHaul();
            HideGreats();
            HideFeud();
            HideSoul();
            HideSpells();
            HideAdepts();
            HideBeasts();
            gaze = 0;
            passing = false;
            passIn = 9;
            arrivals = w.VeinArrivals;
            veinShown = null;
        }

        /// <summary>Whoever comes up somewhere else did not walk there.</summary>
        void CatchArrival(World w)
        {
            if (arrivals == w.VeinArrivals) return;
            arrivals = w.VeinArrivals;
            snap = true;
            prevPlayer = w.PlayerPos;
        }

        /// <summary>Lays the threads along the ground. They only change with the map.</summary>
        void LayThreads(VeinMap m)
        {
            veinShown = m;
            while (threadWide.Count < m.Threads.Count)
            {
                threadWide.Add(Lines.Make("Thread", veinRoot, bank.flat, ShadowOrder - 4, false));
                threadThin.Add(Lines.Make("Thread light", veinRoot, bank.flat, ShadowOrder - 3, false));
            }
            for (int i = 0; i < m.Threads.Count; i++)
            {
                Core.Vec2[] way = m.Threads[i].way;
                foreach (LineRenderer line in new[] { threadWide[i], threadThin[i] })
                {
                    line.positionCount = way.Length;
                    for (int k = 0; k < way.Length; k++) line.SetPosition(k, way[k].ToUnity());
                }
            }
        }

        void ShowVeins(World w, float dt)
        {
            if (!w.InLand || w.Veins == null) return;
            gaze = Mathf.MoveTowards(gaze, w.Gazing ? 1 : 0, Time.unscaledDeltaTime * 3);
            if (!w.OverVein) { ShowBuried(w); ShowPasser(w, dt); return; } // no vein runs up here
            Place land = w.Place;
            VeinMap m = w.VeinOf(land);
            if (veinShown != m) LayThreads(m);
            bool nailed = !w.VeinPulled && !w.VeinSeated;
            float beat = 0.5f + 0.5f * Mathf.Sin(time * 1.8f);
            for (int i = 0; i < threadWide.Count; i++)
            {
                bool on = gaze > 0 && i < m.Threads.Count;
                threadWide[i].enabled = threadThin[i].enabled = on;
                if (!on) continue;
                bool dull = m.Threads[i].past && nailed; // whatever runs through the nail runs thin
                Color c = dull ? DullQi : JadeQi;
                c.a = gaze * (dull ? 0.10f : 0.16f + 0.06f * beat);
                threadWide[i].startColor = threadWide[i].endColor = c;
                threadWide[i].startWidth = threadWide[i].endWidth = dull ? 0.30f : 0.55f;
                c.a = gaze * (dull ? 0.30f : 0.62f);
                threadThin[i].startColor = threadThin[i].endColor = c;
                threadThin[i].startWidth = threadThin[i].endWidth = dull ? 0.05f : 0.09f;
            }
            if (gaze > 0.5f && dt > 0)
                for (veinFlow += dt; veinFlow > 0.03f; veinFlow -= 0.03f)
                {
                    (Core.Vec2[] way, bool past) = m.Threads[(int)bits.Range(0, m.Threads.Count - 0.01f)];
                    int k = (int)bits.Range(0, way.Length - 1.01f);
                    Vector2 a = way[k].ToUnity(), b = way[k + 1].ToUnity();
                    if ((a - playerAt).sqrMagnitude < 170 && !(past && nailed && bits.Range(0, 1) < 0.7f)) bits.Spawn(Bit.Qi, Vector2.Lerp(a, b, bits.Range(0, 1)), (b - a).normalized * 1.4f, 1.1f, 0.09f);
                }

            for (int i = 0; i < eyeRings.Length; i++)
            {
                Vector2 at = m.Eyes[i].ToUnity();
                EyeState state = w.StateOfEye(land, i);
                bool sunk = state == EyeState.Sunk;
                eyeRings[i].enabled = w.HasFound(land, i) && !sunk;
                if (eyeRings[i].enabled)
                {
                    eyeRings[i].sprite = bank.Get("vein_ring_" + land.ToString().ToLowerInvariant());
                    eyeRings[i].transform.localPosition = at;
                    eyeRings[i].color = state == EyeState.Resting ? new Color(0.78f, 0.74f, 0.70f) : Color.white;
                }
                eyeGlows[i].enabled = gaze > 0;
                if (gaze <= 0) continue;
                bool open = state == EyeState.Open;
                Color c = open ? JadeQi : DullQi;
                c.a = gaze * (open ? 0.65f + 0.3f * beat : 0.4f);
                eyeGlows[i].color = c;
                eyeGlows[i].transform.localPosition = at;
            }
            Vector2 hub = m.Eyes[0].ToUnity();
            eyeNail.enabled = nailed && w.StateOfEye(land, 0) != EyeState.Sunk && !(w.AtCoast && w.WaterLevel - w.LandMap.Tide.HeightAt(m.Eyes[0]) > w.Coast.Deep);
            if (eyeNail.enabled)
            {
                eyeNail.sprite = bank.Get(w.VeinKept ? "vein_nail_deep" : "vein_nail");
                eyeNail.transform.localPosition = hub;
                eyeNail.sortingOrder = OrderAt(hub.y);
            }
            ShowBuried(w);
            ShowPasser(w, dt);
        }

        /// <summary>Things that have lain in the ground for long give off a little of their own.</summary>
        void ShowBuried(World w)
        {
            int n = 0;
            if (gaze > 0)
                for (int i = 0; i < w.Spots.Count && n < MostBuried; i++)
                {
                    SpotState s = w.Spots[i];
                    if (s.Def.Nook < 0 || s.Def.Place != w.Place || s.Empty) continue;
                    Vector2 at = w.SpotAt(s).ToUnity();
                    float far = Vector2.Distance(at, playerAt);
                    if (far > w.Veins.Glow) continue;
                    SpriteRenderer r = buried[n++];
                    r.enabled = true;
                    r.transform.localPosition = at + new Vector2(0, 0.25f);
                    r.color = new Color(GoldQi.r, GoldQi.g, GoldQi.b, gaze * (0.35f + 0.25f * Mathf.Sin(time * 2.6f + i)) * (1 - far / w.Veins.Glow * 0.7f));
                }
            for (; n < MostBuried; n++) buried[n].enabled = false;
        }

        /// <summary>Now and then somebody crosses on a sword, on business of their own. The town does not allow it.</summary>
        void ShowPasser(World w, float dt)
        {
            if (w.InTown || dt <= 0) return;
            if (!passing)
            {
                passIn -= dt;
                if (passIn > 0) return;
                passing = true;
                float side = bits.Range(0, 1) < 0.5f ? -1 : 1;
                passAt = playerAt + new Vector2(-side * 21, bits.Range(-5, 4));
                passWay = new Vector2(side, bits.Range(-0.18f, 0.18f)).normalized;
                int who = (int)bits.Range(0, 3.99f);
                passer.gameObject.SetActive(true);
                passer.Dress(who == 0 ? Wardrobe.Self("sex.female", "face.gentle", "skin_tone.fair", "hair.half_up", "build.slim", "outer.wide_sleeve") : who == 1 ? Wardrobe.Self("sex.male", "face.calm", "skin_tone.ivory", "hair.topknot", "build.tall", "outer.wide_sleeve")
                    : who == 2 ? Wardrobe.Self("sex.female", "face.sharp", "skin_tone.honey", "hair.braid", "build.even", "outer.night") : Wardrobe.Self("sex.male", "face.bold", "skin_tone.brown", "hair.short", "build.sturdy", "outer.hemp"));
            }
            passAt += passWay * (PassSpeed * dt);
            Vector2 up = passAt + new Vector2(0, PassHigh + 0.08f * Mathf.Sin(time * 2));
            passer.Lift = PassHigh;
            passer.Show(up, ArcOrder - 4, new Pose { Facing = FigureRig.FacingOf(passWay), Time = time, Lean = passWay.x * -6 });
            passMount.enabled = true;
            passMount.transform.localPosition = up - new Vector2(0, 0.02f);
            passMount.flipX = passWay.x < 0;
            passMount.sortingOrder = ArcOrder - 5;
            bits.Spawn(Bit.Qi, up - passWay * 0.6f, passWay * -0.5f, 0.7f, 0.08f);
            if (Mathf.Abs(passAt.x - playerAt.x) < 26 && Mathf.Abs(passAt.y - playerAt.y) < 24) return;
            passing = false;
            passIn = bits.Range(16, 40) * (w.VeinPulled ? 0.4f : w.VeinKept ? 2 : 1); // people go where the qi is
            passMount.enabled = false;
            passer.gameObject.SetActive(false);
        }
    }
}
