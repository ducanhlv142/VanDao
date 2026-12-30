using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The great beasts: what they leave, how they stand, and what shows of them when they do not show.</summary>
    public sealed partial class StageView
    {
        SpriteRenderer[] traceMarks, foxSmoke;
        SpriteRenderer greatLying, greatStir;
        LineRenderer[] aimRings;
        Vector2 greatLast;
        float greatWalked, greatHitAge = 9, stirAge = 9;

        void MakeGreats(Transform people, Transform fx)
        {
            traceMarks = new SpriteRenderer[flow.World.Greats == null ? 0 : flow.World.Greats.Traces];
            for (int i = 0; i < traceMarks.Length; i++) traceMarks[i] = bank.Make("trace_tiger_0", people, 0);
            foxSmoke = new SpriteRenderer[2];
            for (int i = 0; i < foxSmoke.Length; i++) foxSmoke[i] = bank.Make("foe_fox_image", people, 0);
            greatLying = bank.Make("foe_tiger_down", people, 0);
            greatStir = bank.Make("great_rustle", people, 0);
            aimRings = new LineRenderer[3];
            for (int i = 0; i < aimRings.Length; i++) aimRings[i] = Lines.Make("Where it falls " + i, fx, bank.flat, DangerEdgeOrder + 1, true);
            HideGreats();
        }

        void HideGreats()
        {
            foreach (SpriteRenderer r in traceMarks) r.enabled = false;
            foreach (SpriteRenderer r in foxSmoke) r.enabled = false;
            foreach (LineRenderer r in aimRings) r.enabled = false;
            greatLying.enabled = greatStir.enabled = false;
            greatHitAge = stirAge = 9;
        }

        void ShowGreats(World w, float dt)
        {
            GreatState g = w.Greats == null ? null : w.GreatHere;
            greatHitAge += dt;
            stirAge += dt;
            if (g == null)
            {
                foreach (SpriteRenderer r in traceMarks) r.enabled = false;
                foreach (SpriteRenderer r in foxSmoke) r.enabled = false;
                greatLying.enabled = greatStir.enabled = false;
                return;
            }
            string id = g.Def.Id;
            System.Collections.Generic.List<Core.Vec2> traces = w.GreatTraces(w.Place);
            for (int i = 0; i < traceMarks.Length; i++)
            {
                traceMarks[i].enabled = false;
                if (i >= traces.Count || w.IsSunk(traces[i])) continue;
                bool stands = id == "tiger" && i == 1 || id == "fox" && i == 0; // the rest lies flat and is walked over
                Put(traceMarks[i], "trace_" + id + "_" + Mathf.Min(i, 2), traces[i].ToUnity() + new Vector2(0, stands ? 0.25f : 0), stands ? OrderAt(traces[i].Y + 0.25f) : StainOrder + 1);
                traceMarks[i].color = i < w.TracesRead(w.Place) ? new Color(0.72f, 0.72f, 0.76f) : Color.white;
            }
            greatLying.enabled = false;
            if (g.Phase == GreatPhase.Down) { Vector2 at = g.At.ToUnity(); Put(greatLying, "foe_" + id + "_down", at, OrderAt(at.y), w.PlayerPos.X < g.At.X); }

            greatStir.enabled = w.FightsGreat && w.GreatHidden && stirAge < 0.3f;
            bool smoke = w.FightsGreat && w.Images.Count > 0;
            for (int i = 0; i < foxSmoke.Length; i++)
            {
                foxSmoke[i].enabled = smoke && i < w.Images.Count;
                if (!foxSmoke[i].enabled) continue;
                Vector2 at = w.Images[i].ToUnity();
                Put(foxSmoke[i], "foe_fox_image" + GreatPose(w), at, OrderAt(at.y), w.PlayerPos.X < w.Images[i].X);
            }
        }

        string GreatPose(World w)
        {
            if (w.Shade == ShadePhase.Telegraph) return "_wind";
            if (w.Shade == ShadePhase.Recover && greatHitAge < 0.28f) return "_hit";
            return w.Shade == ShadePhase.Chase && (int)(greatWalked * 1.7f) % 2 == 1 ? "_1" : "";
        }

        /// <summary>In whole pictures, one for each thing it does, never stretched.</summary>
        void ShowGreatBody(World w)
        {
            Vector2 at = w.ShadePos.ToUnity();
            float gone = Vector2.Distance(at, greatLast);
            greatLast = at;
            greatWalked = gone < 1 ? greatWalked + gone : 0;
            if (w.Fought.Def.Keeps) { ShowKeeperBody(w, at); return; }
            foeBody.enabled = !w.GreatHidden;
            if (w.GreatHidden) return;
            foeBody.transform.localScale = Vector3.one;
            bool raised = w.Shade == ShadePhase.Telegraph;
            // The nearer the blow, the more it shakes: by whole pixels.
            float shiver = raised && w.ShadeElapsedMs > w.FoeTelegraphMs * 0.6f ? (int)(time * 30) % 2 / 42f : 0;
            float left = Mathf.Abs(w.ShadeFacing.X) > 0.1f ? w.ShadeFacing.X : foeBody.flipX ? -1 : 1;
            Put(foeBody, "foe_" + w.Foe.Id + (w.Shade == ShadePhase.Idle ? "" : GreatPose(w)), at + new Vector2(shiver, 0), OrderAt(at.y), left < 0);
            foeBody.color = w.Shade == ShadePhase.Idle ? new Color(0.78f, 0.78f, 0.84f) : w.FoeHeld ? new Color(0.76f, 0.78f, 0.92f) : w.GreatStranded ? new Color(0.94f, 0.88f, 0.76f) : w.GreatAngry ? new Color(1, 0.88f, 0.84f) : Color.white;
        }

        /// <summary>False for a fan, which is drawn like everybody else's.</summary>
        bool ShowGreatDanger(World w)
        {
            foreach (LineRenderer r in aimRings) r.enabled = false;
            GreatBlow b = w.GreatBlow;
            if (w.Shade != ShadePhase.Telegraph || b == null || b.Shape == GreatShape.Fan) return false;
            float done = Mathf.Clamp01(w.ShadeElapsedMs / (float)b.TelegraphMs);
            if (b.Shape == GreatShape.Lane)
            {
                Vector2 from = w.ShadePos.ToUnity(), to = w.ShadeFacing.ToUnity();
                lane.positionCount = 2;
                lane.SetPosition(0, from);
                lane.SetPosition(1, from + to * Reach(from, AngleOf(w.ShadeFacing), b.Range));
                lane.startWidth = lane.endWidth = 2 * b.Inner;
                lane.startColor = lane.endColor = new Color(0.42f, 0.86f, 0.94f, 0.22f + 0.4f * done);
                lane.enabled = true;
                return true;
            }
            var edge = new Color(1, 0.7f + 0.25f * done, 0.3f + 0.5f * done);
            Lines.Ellipse(laneEdge, w.ShadeAim.ToUnity(), b.Range, b.Range, 0.05f + 0.05f * done, edge);
            Lines.Ellipse(aimRings[0], w.ShadeAim.ToUnity(), b.Range * done, b.Range * done, 0.035f, new Color(1, 0.56f, 0.22f, 0.8f));
            // Smoke aims too. What it aims at is thinner, for whoever looks twice.
            for (int i = 0; i < w.Images.Count && i + 1 < aimRings.Length; i++) Lines.Ellipse(aimRings[i + 1], w.ImageAim(i).ToUnity(), b.Range, b.Range, 0.03f, new Color(edge.r, edge.g, edge.b, 0.55f));
            return true;
        }

        void GreatEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.GreatNear: bits.Burst(Bit.Mist, 10, playerAt + Vector2.up * 0.2f, 2.4f, 1.2f, 0.2f); break;
                case EventKind.GreatWarns: shake = Mathf.Max(shake, 0.03f); break;
                case EventKind.Rustle:
                    stirAge = 0;
                    Put(greatStir, e.Tag == "water" ? "great_ripple" : "great_rustle", at, OrderAt(at.y));
                    bits.Burst(e.Tag == "water" ? Bit.Splash : Bit.Mist, 4, at + Vector2.up * 0.1f, 1, 0.4f, 0.12f);
                    break;
                case EventKind.ShadeStruck:
                    greatHitAge = 0;
                    if (w.GreatBlow == null) break;
                    if (w.GreatBlow.Shape == GreatShape.Leap) { bits.Burst(Bit.Mist, 22, at, 3, 0.6f, 0.26f); shake = Mathf.Max(shake, 0.12f); }
                    else if (w.GreatBlow.Shape == GreatShape.Rise) { bits.Burst(Bit.Splash, 40, at, 4, 0.8f, 0.2f); Wave(at, w.GreatBlow.Range, new Color(0.7f, 0.92f, 1)); shake = Mathf.Max(shake, 0.14f); }
                    else if (w.GreatBlow.Shape == GreatShape.Ring) { Flame(at, true); for (int i = 0; i < w.Images.Count; i++) Flame(w.ImageAim(i).ToUnity(), false); }
                    else if (w.GreatBlow.Shape == GreatShape.Lane) for (int i = 1; i < 12; i++) bits.Burst(Bit.Splash, 3, at + w.ShadeFacing.ToUnity() * (w.GreatBlow.Range * i / 12f), 1.2f, 0.45f, 0.18f);
                    else if (w.GreatBlow.Arc >= 360) { Wave(at, w.GreatBlow.Range, new Color(1, 0.86f, 0.6f)); shake = Mathf.Max(shake, 0.16f); }
                    break;
                case EventKind.GreatTricks:
                    if (e.Tag == "crash") { Sparks(at, AngleOf(w.ShadeFacing), 0.6f); bits.Burst(Bit.Mist, 24, at, 2.6f, 0.7f, 0.26f); shake = Mathf.Max(shake, 0.18f); }
                    else if (e.Tag == "caught" || e.Tag == "found" || e.Tag == "broken") { bits.Burst(Bit.Gold, 22, at + Vector2.up * Body, 3, 0.6f, 0.12f); Hit(0.08f, 0.1f); }
                    else if (e.Tag == "image" || e.Tag == "faded") bits.Burst(Bit.Shade, 18, at + Vector2.up * 0.5f, 1.4f, 0.8f, 0.34f);
                    else if (e.Tag == "images") bits.Burst(Bit.Shade, 30, at + Vector2.up * 0.5f, 2.6f, 0.9f, 0.36f);
                    else bits.Burst(e.Tag == "dive" ? Bit.Splash : Bit.Mist, 24, at, 2.2f, 0.7f, 0.24f);
                    break;
            }
        }

        void Flame(Vector2 at, bool real) { bits.Burst(real ? Bit.Gold : Bit.Shade, real ? 26 : 10, at + Vector2.up * 0.2f, 2.4f, 0.6f, real ? 0.13f : 0.24f); if (real) { Wave(at, 1.3f, new Color(1, 0.7f, 0.34f)); shake = Mathf.Max(shake, 0.06f); } }
    }
}
