using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The cart on its way over the plain, whoever comes for it, and what lies about afterwards.</summary>
    public sealed partial class StageView
    {
        // Where crates lie on the cart, the lower ones first. Seen from the side, and from the front or behind.
        static readonly Vector2[] LoadSide = { new Vector2(-0.50f, 0.43f), new Vector2(-0.07f, 0.43f), new Vector2(0.36f, 0.43f), new Vector2(-0.28f, 0.76f), new Vector2(0.15f, 0.76f) };
        static readonly Vector2[] LoadEnd = { new Vector2(-0.20f, 0.45f), new Vector2(0.21f, 0.45f), new Vector2(0.01f, 0.78f), new Vector2(-0.20f, 0.78f), new Vector2(0.21f, 0.78f) };
        SpriteRenderer oxBody, cartBody, campBody, oddCrate;
        SpriteRenderer[] load, armful;
        readonly System.Collections.Generic.List<SpriteRenderer> fallen = new System.Collections.Generic.List<SpriteRenderer>();
        FigureRig[] runners;
        Vector2[] runnerLast;
        float[] runnerStride;
        Vector2 cartLast, oxLast;
        float cartRolled, campSmoke;
        Transform haulRoot;

        void MakeHaul(Transform people)
        {
            haulRoot = people;
            oxBody = bank.Make("haul_ox", people, 0);
            cartBody = bank.Make("haul_cart", people, 0);
            campBody = bank.Make("haul_camp", people, 0);
            oddCrate = bank.Make("haul_odd", people, 0);
            load = new SpriteRenderer[LoadSide.Length];
            for (int i = 0; i < load.Length; i++) load[i] = bank.Make("haul_crate", people, 0);
            runners = new FigureRig[2];
            armful = new SpriteRenderer[runners.Length];
            runnerLast = new Vector2[runners.Length];
            runnerStride = new float[runners.Length];
            for (int i = 0; i < runners.Length; i++) { runners[i] = FigureRig.Create(bank, "Runner " + i, people); armful[i] = bank.Make("haul_crate", people, 0); }
            HideHaul();
        }

        void HideHaul()
        {
            oxBody.enabled = cartBody.enabled = campBody.enabled = oddCrate.enabled = false;
            foreach (SpriteRenderer r in load) r.enabled = false;
            foreach (SpriteRenderer r in armful) r.enabled = false;
            foreach (SpriteRenderer r in fallen) r.enabled = false;
            foreach (FigureRig r in runners) if (r.gameObject.activeSelf) r.gameObject.SetActive(false);
        }

        void Put(SpriteRenderer r, string picture, Vector2 at, int order, bool flip = false)
        {
            r.enabled = true;
            r.sprite = bank.Get(picture);
            r.flipX = flip;
            r.transform.localPosition = at;
            r.sortingOrder = order;
        }

        void ShowHaul(World w, float dt)
        {
            if (!w.AtPlain || w.Carting == null) { if (campBody.enabled) HideHaul(); return; }
            ShowCart(w);
            ShowRunners(w);
            for (int i = 0; i < Mathf.Max(fallen.Count, w.Loose.Count); i++)
            {
                if (i == fallen.Count) fallen.Add(bank.Make("haul_crate", haulRoot, 0));
                fallen[i].enabled = i < w.Loose.Count;
                if (i < w.Loose.Count) Put(fallen[i], "haul_crate", w.Loose[i].ToUnity(), OrderAt(w.Loose[i].Y));
            }

            Vector2 camp = w.CampAt.ToUnity() + new Vector2(0, 0.45f); // whoever comes stands before it
            Put(campBody, w.HaulTold ? "haul_camp_left" : "haul_camp", camp, OrderAt(camp.y));
            Put(oddCrate, "haul_odd", camp + new Vector2(-1.42f, -0.12f), OrderAt(camp.y - 0.12f));
            if (dt <= 0 || w.HaulTold) return;
            for (campSmoke += dt * 3; campSmoke > 1; campSmoke--) bits.Spawn(Bit.Mist, camp + new Vector2(0.69f + bits.Range(-0.08f, 0.08f), 0.5f), new Vector2(bits.Range(0.05f, 0.3f), 0.8f), 1.6f, 0.16f);
        }

        void ShowCart(World w)
        {
            bool here = w.CartHere;
            oxBody.enabled = cartBody.enabled = here;
            if (!here) { foreach (SpriteRenderer r in load) r.enabled = false; return; }
            Vector2 at = w.CartPos.ToUnity(), ahead = w.OxAt(out Core.Vec2 oxTo).ToUnity();
            // The rules move it by the tick. A picture that follows closely does not stutter.
            float follow = snap || Vector2.Distance(at, cartLast) > 1.5f ? 1 : 1 - Mathf.Exp(-14 * Time.deltaTime);
            Vector2 before = cartLast;
            cartLast = Vector2.Lerp(cartLast, at, follow);
            oxLast = Vector2.Lerp(oxLast, ahead, follow);
            if (follow < 1) cartRolled += Vector2.Distance(before, cartLast);
            int step = (int)(cartRolled * 2.4f) % 2;
            bool still = w.Cart != CartPhase.Rolling;

            bool upright = Upright(oxTo);
            Put(oxBody, upright ? oxTo.Y > 0 ? "haul_ox_up" : "haul_ox_down" : step == 0 || still ? "haul_ox" : "haul_ox_1", oxLast, OrderAt(oxLast.y), upright ? step == 1 && !still : oxTo.X < 0);
            Core.Vec2 cartTo = w.CartHeading;
            upright = Upright(cartTo);
            bool left = cartTo.X < 0;
            int order = OrderAt(cartLast.y);
            Put(cartBody, upright ? "haul_cart_end" : step == 0 ? "haul_cart" : "haul_cart_1", cartLast, order, !upright && left);
            for (int i = 0; i < load.Length; i++)
            {
                load[i].enabled = i < w.Aboard;
                if (i >= w.Aboard) continue;
                Vector2 on = upright ? LoadEnd[i] : LoadSide[i];
                if (!upright && left) on.x = -on.x;
                Put(load[i], "haul_crate", cartLast + on, order + 1 + i);
            }
        }
        static bool Upright(Core.Vec2 to) => Mathf.Abs(to.Y) > Mathf.Abs(to.X) * 1.2f;

        void ShowRunners(World w)
        {
            for (int i = 0; i < runners.Length; i++)
            {
                Runner r = i < w.Runners.Count ? w.Runners[i] : null;
                bool here = r != null && !r.Gone, came = here && !runners[i].gameObject.activeSelf;
                if (runners[i].gameObject.activeSelf != here) runners[i].gameObject.SetActive(here);
                armful[i].enabled = here && r.Carries;
                if (!here) continue;
                Vector2 at = r.Position.ToUnity();
                if (came || snap) runnerLast[i] = at;
                Vector2 before = runnerLast[i];
                runnerLast[i] = Vector2.Lerp(before, at, came || snap ? 1 : 1 - Mathf.Exp(-22 * Time.deltaTime));
                float gone = Vector2.Distance(before, runnerLast[i]);
                runnerStride[i] += gone * 4.2f;
                runners[i].Dress(Wardrobe.Runner(r.Who));
                Facing facing = FigureRig.FacingOf(r.Facing.ToUnity());
                int order = OrderAt(runnerLast[i].y);
                runners[i].Show(runnerLast[i], order, new Pose { Facing = facing, Moving = gone > 1e-4f, Stride = runnerStride[i], Time = time + i, Lean = facing == Facing.Left ? -6 : facing == Facing.Right ? 6 : 0, Tending = r.Carries });
                if (r.Carries) Put(armful[i], "haul_crate", runnerLast[i] + new Vector2(facing == Facing.Left ? -0.30f : facing == Facing.Right ? 0.30f : 0, 0.62f), facing == Facing.Back ? order - 1 : order + 1);
            }
        }

        void HaulEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.RaidBegan: shake = Mathf.Max(shake, 0.12f); bits.Burst(Bit.Mist, 18, at, 2.4f, 0.7f, 0.24f); break;
                case EventKind.CrateTaken: bits.Burst(Bit.Mist, 6, at, 1.2f, 0.5f, 0.16f); break;
                case EventKind.CrateFell: bits.Burst(Bit.Mist, 12, at, 1.8f, 0.6f, 0.2f); shake = Mathf.Max(shake, 0.05f); break;
                case EventKind.CrateLost: bits.Burst(Bit.Mist, 8, at, 1, 0.8f, 0.2f); break;
                case EventKind.CartRobbed: if (e.Tag == "quiet") bits.Burst(Bit.Mist, 8, at, 1, 0.7f, 0.18f); break;
                case EventKind.CartArrived: if (e.Tag == "paid") { Wave(at, 1.8f, GoldQi); bits.Burst(Bit.Gold, 16, at + Vector2.up * 0.6f, 2, 0.8f, 0.1f); } break;
                case EventKind.CampFound: Wave(at, 2.2f, Smoke); break;
            }
        }
    }
}
