using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Five flags round an eye, what they are about to do, who minds them, and the camps the houses came from.</summary>
    public sealed partial class StageView
    {
        static readonly Color[] ElementQi = { new Color(0.45f, 0.86f, 0.48f), new Color(1, 0.46f, 0.30f), new Color(0.96f, 0.76f, 0.36f), new Color(0.93f, 0.95f, 1), new Color(0.40f, 0.68f, 1) };
        const int MostHands = 14;
        readonly List<SpriteRenderer> flags = new List<SpriteRenderer>();
        SpriteRenderer[] feudCamps;
        FigureRig[] hands, idlers;
        Vector2[] handLast;
        float[] handStride;
        LineRenderer flagThread, flagLit, flagOpen, flagHeld, rootRing, metalEdgeA, metalEdgeB;
        LineRenderer[] flagRings, flagRingFill;
        FanMesh flagFan, flagFanFill;
        Transform feudRoot;
        readonly Vector3[] threadAt = new Vector3[5];
        bool feudShown;

        void MakeFeud(Transform people, Transform fx)
        {
            feudRoot = people;
            feudCamps = new[] { bank.Make("feud_camp_blade", people, 0), bank.Make("feud_camp_cup", people, 0), bank.Make("feud_cart", people, 0) };
            hands = new FigureRig[MostHands];
            handLast = new Vector2[MostHands];
            handStride = new float[MostHands];
            for (int i = 0; i < hands.Length; i++) hands[i] = FigureRig.Create(bank, "Flag hand " + i, people);
            idlers = new FigureRig[4];
            for (int i = 0; i < idlers.Length; i++) idlers[i] = FigureRig.Create(bank, "Camp hand " + i, people);
            flagThread = Lines.Make("Flag thread", fx, bank.flat, StainOrder + 2, true);
            flagLit = Lines.Make("Flag lit", fx, bank.flat, DangerEdgeOrder, true);
            flagOpen = Lines.Make("Flag open", fx, bank.flat, DangerEdgeOrder, true);
            flagHeld = Lines.Make("Eye held", fx, bank.flat, DangerEdgeOrder, true);
            rootRing = Lines.Make("Roots", fx, bank.flat, DangerEdgeOrder, true);
            metalEdgeA = Lines.Make("Metal edge", fx, bank.flat, DangerEdgeOrder + 1, false);
            metalEdgeB = Lines.Make("Metal edge", fx, bank.flat, DangerEdgeOrder + 1, false);
            flagRings = new LineRenderer[3];
            flagRingFill = new LineRenderer[3];
            for (int i = 0; i < 3; i++) { flagRings[i] = Lines.Make("Flag strike " + i, fx, bank.flat, DangerEdgeOrder + 1, true); flagRingFill[i] = Lines.Make("Flag strike fill " + i, fx, bank.flat, DangerEdgeOrder, true); }
            flagFan = new FanMesh("Flag sweep", fx, bank.flat, DangerFillOrder);
            flagFanFill = new FanMesh("Flag sweep fill", fx, bank.flat, DangerFillOrder + 1);
            HideFeud();
        }

        void HideFeud()
        {
            foreach (SpriteRenderer r in flags) r.enabled = false;
            foreach (SpriteRenderer r in feudCamps) r.enabled = false;
            foreach (FigureRig r in hands) if (r.gameObject.activeSelf) r.gameObject.SetActive(false);
            foreach (FigureRig r in idlers) if (r.gameObject.activeSelf) r.gameObject.SetActive(false);
            flagThread.enabled = false;
            HideStrikes();
            feudShown = false;
        }

        void HideStrikes()
        {
            flagLit.enabled = flagOpen.enabled = flagHeld.enabled = rootRing.enabled = metalEdgeA.enabled = metalEdgeB.enabled = false;
            foreach (LineRenderer r in flagRings) r.enabled = false;
            foreach (LineRenderer r in flagRingFill) r.enabled = false;
            flagFan.Hide();
            flagFanFill.Hide();
        }

        void ShowFeud(World w)
        {
            if (w.Feud == null || !w.InLand || !w.OverVein || !w.FeudBegun) { if (feudShown) HideFeud(); return; }
            feudShown = true;
            ShowCamps(w);
            int n = 0;
            for (int eye = 1; eye < w.Veins.Eyes; eye++)
            {
                Side side = w.FlagsAt(w.Place, eye);
                if (side == Side.None || w.IsEyeSunk(w.Place, eye)) continue;
                bool live = w.ArrayOn && w.ArrayEye == eye;
                Core.Vec2[] at = w.FlagSpots(w.Place, eye);
                for (int k = 0; k < 5; k++)
                {
                    if (n == flags.Count) flags.Add(bank.Make("flag_stake", feudRoot, 0));
                    string cloth = "flag_" + side.ToString().ToLowerInvariant() + "_" + k;
                    string pose = !live && side != Side.Player && w.SitterAt(w.Place, eye) != null ? "_low" : !live ? (int)(time * 1.6f + k * 0.7f) % 2 == 0 ? "" : "_1" : w.OpenFlag == k ? "_low" : w.FlagTorn[k] ? "_torn" : (int)(time * (w.Lit == k ? 7 : 2.2f) + k * 0.7f) % 2 == 0 ? "" : "_1";
                    Put(flags[n++], live && !w.FlagUp[k] ? "flag_stake" : cloth + pose, at[k].ToUnity(), OrderAt(at[k].Y));
                }
            }
            for (int i = n; i < flags.Count; i++) flags[i].enabled = false;
            ShowHands(w);
            ShowArray(w);
        }

        void ShowCamps(World w)
        {
            bool here = w.AtPlain;
            for (int k = 0; k < 3; k++)
            {
                feudCamps[k].enabled = here;
                if (!here) continue;
                Vector2 at = w.FeudCamp(FeudDef.Trades[k]).ToUnity() + new Vector2(0, 0.3f);
                Put(feudCamps[k], k == 0 ? "feud_camp_blade" : k == 1 ? "feud_camp_cup" : "feud_cart", at, OrderAt(at.y));
            }
            for (int i = 0; i < idlers.Length; i++)
            {
                if (idlers[i].gameObject.activeSelf != here) idlers[i].gameObject.SetActive(here);
                if (!here) continue;
                bool blade = i < 2, left = i % 2 == 0;
                Vector2 at = w.FeudCamp(FeudDef.Trades[blade ? 0 : 1]).ToUnity() + (left ? new Vector2(-1.75f, -0.55f) : new Vector2(1.75f, -0.75f));
                idlers[i].Dress(Wardrobe.Disciple(blade, i % 2));
                idlers[i].Show(at, OrderAt(at.y), new Pose { Facing = Vector2.Distance(playerAt, at) < 2.6f ? FigureRig.FacingOf(playerAt - at) : left ? Facing.Front : Facing.Left, Time = time + i * 1.3f, Tending = !blade && left });
            }
        }

        void ShowHands(World w)
        {
            // Whoever minds the flags wears the house's coat. Whoever comes to pull them up wears the other one.
            Side own = w.ArraySide;
            for (int i = 0; i < hands.Length; i++)
            {
                FlagHand h = w.ArrayOn && i < w.Hands.Count ? w.Hands[i] : null;
                bool here = h != null && !h.Gone, came = here && !hands[i].gameObject.activeSelf;
                if (hands[i].gameObject.activeSelf != here) hands[i].gameObject.SetActive(here);
                if (!here) continue;
                Vector2 at = h.Position.ToUnity();
                if (came || snap) handLast[i] = at;
                Vector2 before = handLast[i];
                handLast[i] = Vector2.Lerp(before, at, came || snap ? 1 : 1 - Mathf.Exp(-22 * Time.deltaTime));
                float gone = Vector2.Distance(before, handLast[i]);
                handStride[i] += gone * 4.2f;
                bool blade = h.Pulls ? RaiderSide(w, own) == Side.Blade : own == Side.Blade;
                hands[i].Dress(Wardrobe.Disciple(blade, h.Who));
                bool dazed = w.TimeMs < h.StunnedUntilMs;
                Facing facing = FigureRig.FacingOf(h.Facing.ToUnity());
                hands[i].Show(handLast[i], OrderAt(handLast[i].y), new Pose { Facing = facing, Moving = gone > 1e-4f, Stride = handStride[i], Time = time + i, Lean = dazed ? 14 * (facing == Facing.Left ? 1 : -1) : 0, Tending = h.WorkMs > 0 && !dazed });
            }
        }

        /// <summary>The flags of the player are contested by whoever is next, the flags of a house by the other house.</summary>
        static Side RaiderSide(World w, Side own) => own == Side.Blade ? Side.Cup : own == Side.Cup ? Side.Blade : w.Plan(w.NextTurn) is (Side side, Place _, int _) ? side : Side.Blade;

        void ShowArray(World w)
        {
            HideStrikes();
            flagThread.enabled = w.ArrayOn || w.Phase == ArrayPhase.Waking;
            if (!flagThread.enabled) return;
            Core.Vec2[] at = w.FlagSpots(w.Place, w.ArrayEye);
            // The thread runs in the order in which they burn: a star for one house, a ring for the other.
            int step = w.ArraySide == Side.Blade ? 2 : 1;
            for (int k = 0; k < 5; k++) threadAt[k] = at[k * step % 5].ToUnity();
            flagThread.positionCount = 5;
            flagThread.SetPositions(threadAt);
            bool waking = w.Phase == ArrayPhase.Waking;
            float beat = 0.5f + 0.5f * Mathf.Sin(time * (waking ? 14 : 3));
            flagThread.startWidth = flagThread.endWidth = 0.05f;
            flagThread.startColor = flagThread.endColor = w.ArraySide == Side.Blade ? new Color(0.78f, 0.82f, 1, 0.22f + 0.3f * beat) : new Color(1, 0.90f, 0.62f, 0.22f + 0.3f * beat);
            if (waking) { Lines.Ellipse(flagHeld, playerAt, 0.6f, 0.4f, 0.05f, new Color(1, 0.8f, 0.4f, beat)); return; }

            if (w.Rooted) Lines.Ellipse(rootRing, playerAt, 0.46f, 0.28f, 0.09f, ElementQi[0]);
            if (w.Lit >= 0) Lines.Ellipse(flagLit, at[w.Lit].ToUnity(), 0.5f + 0.06f * beat, 0.32f + 0.04f * beat, 0.06f, ElementQi[w.Lit]);
            if (w.OpenFlag >= 0) { float r = 0.62f + 0.12f * Mathf.Sin(time * 11); Lines.Ellipse(flagOpen, at[w.OpenFlag].ToUnity(), r, r * 0.66f, 0.08f, new Color(1, 0.96f, 0.72f)); }
            if (w.Phase == ArrayPhase.Holding)
            {
                // It closes as the time runs out.
                Vector2 eye = w.VeinOf(w.Place).Eyes[w.ArrayEye].ToUnity();
                Lines.Ellipse(flagHeld, eye, 1.15f, 0.8f, 0.07f, JadeQi, Mathf.Clamp(1 - w.ArrayMs / (float)w.Feud.HoldMs, 0.02f, 1));
            }
            int rings = 0;
            foreach (FlagStrike s in w.FlagStrikes)
            {
                if (s.Done) continue;
                bool locked = w.TimeMs >= s.LockMs;
                float done = Mathf.Clamp01((w.TimeMs - s.FromMs) / (float)(s.HitMs - s.FromMs));
                Color own = ElementQi[(int)s.Element], edge = locked ? new Color(1, 0.97f, 0.88f) : own;
                Vector2 from = s.From.ToUnity(), dir = s.Dir.ToUnity();
                float wide = locked ? 0.085f : 0.05f;
                switch (s.Element)
                {
                    case Element.Metal:
                        Vector2 side = new Vector2(-dir.y, dir.x) * s.Wide, end = from + dir * s.Reach;
                        Edge(metalEdgeA, from + side, end + side, wide, edge);
                        Edge(metalEdgeB, from - side, end - side, wide, edge);
                        break;
                    case Element.Water: Sweep(from, AngleOf(s.Dir), s.Wide * Mathf.Deg2Rad / 2, 0, s.Reach, done, own); break;
                    case Element.Earth:
                        Vector2 mid = s.At.ToUnity();
                        Sweep(mid, 0, Mathf.PI, s.Wide, s.Reach, done, own);
                        Lines.Ellipse(flagRings[0], mid, s.Wide, s.Wide, wide + 0.02f, new Color(0.62f, 1, 0.74f)); // the only place that stays still
                        Lines.Ellipse(flagRings[1], mid, s.Reach, s.Reach, wide, edge);
                        break;
                    default:
                        if (rings >= flagRings.Length) break;
                        Vector2 on = s.At.ToUnity();
                        Lines.Ellipse(flagRings[rings], on, s.Reach, s.Reach, wide, edge);
                        Lines.Ellipse(flagRingFill[rings++], on, s.Reach * done, s.Reach * done, 0.035f, new Color(own.r, own.g, own.b, 0.8f));
                        break;
                }
            }
        }

        static void Edge(LineRenderer line, Vector2 a, Vector2 b, float width, Color color)
        {
            line.positionCount = 2;
            line.SetPosition(0, a);
            line.SetPosition(1, b);
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            line.enabled = true;
        }

        void Sweep(Vector2 at, float aim, float half, float inner, float outer, float done, Color color)
        {
            for (int i = 0; i < FanMesh.Rays; i++)
            {
                flagFan.Inner[i] = flagFanFill.Inner[i] = inner;
                flagFan.Outer[i] = outer;
                flagFanFill.Outer[i] = Mathf.Lerp(inner, outer, done);
                flagFan.Alpha[i] = 0.30f;
                flagFanFill.Alpha[i] = 0.42f;
            }
            flagFan.Show(at, aim - half, aim + half, color, color);
            flagFanFill.Show(at, aim - half, aim + half, color, color);
        }

        void FeudEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.ArrayWakes:
                    if (e.Tag == "warn") { shake = Mathf.Max(shake, 0.03f); break; }
                    Wave(at, 4, e.Tag == "hold" ? JadeQi : GoldQi);
                    foreach (Core.Vec2 f in w.FlagSpots(w.Place, w.ArrayEye)) bits.Burst(Bit.Qi, 8, f.ToUnity() + Vector2.up, 1.4f, 0.7f, 0.11f);
                    shake = Mathf.Max(shake, 0.1f);
                    break;
                case EventKind.FlagLit: bits.Burst(Bit.Spark, 6, at + Vector2.up * 1.4f, 1.6f, 0.4f, 0.12f); break;
                case EventKind.FlagStruck: Struck((Element)e.Amount, at, w); break;
                case EventKind.FlagCut:
                    bits.Burst(Bit.Spark, e.Tag == "torn" ? 12 : 24, at + Vector2.up * 1.2f, 3, 0.5f, 0.14f);
                    if (e.Tag != "torn") { bits.Burst(Bit.Mist, 14, at, 2, 0.6f, 0.2f); Wave(at, 1.4f, ElementQi[e.Amount]); }
                    Hit(e.Tag == "torn" ? 0.05f : 0.09f, e.Tag == "torn" ? 0.07f : 0.13f);
                    break;
                case EventKind.FlagRaised: bits.Burst(Bit.Qi, 14, at + Vector2.up, 1.4f, 0.7f, 0.11f); break;
                case EventKind.FlagRebound: Wave(at, 1.2f, Color.white); Sparks(at + Vector2.up * 0.7f, slashAngle + Mathf.PI, 0.5f); shake = Mathf.Max(shake, 0.09f); break;
                case EventKind.HandStruck: bits.Burst(e.Tag == "flag" ? Bit.Gold : Bit.Spark, 10, at + Vector2.up * Body, 2, 0.45f, 0.2f); if (e.Tag != "flag") Hit(0.04f, 0.06f); break;
                case EventKind.ArrayEnded:
                    if (e.Tag == "broken" || e.Tag == "kept") { Wave(at, 5, GoldQi); bits.Burst(Bit.Gold, 50, at + Vector2.up * 0.3f, 4, 1.2f, 0.13f); shake = Mathf.Max(shake, 0.14f); }
                    else if (e.Tag == "down") { snap = true; bits.Burst(Bit.Mist, 20, at, 2, 0.8f, 0.24f); }
                    break;
            }
        }

        void Struck(Element element, Vector2 at, World w)
        {
            Color qi = ElementQi[(int)element];
            switch (element)
            {
                case Element.Wood: Wave(at, 1.3f, qi); bits.Burst(Bit.Qi, 16, at, 1.8f, 0.6f, 0.13f); break;
                case Element.Fire: Flame(at, true); break;
                case Element.Earth: for (int i = 0; i < 14; i++) bits.Burst(Bit.Mist, 3, at + Turn(i * Mathf.PI / 7) * 3, 1.6f, 0.6f, 0.24f); Wave(at, 4.6f, qi); shake = Mathf.Max(shake, 0.16f); break;
                case Element.Metal: case Element.Water:
                    foreach (FlagStrike s in w.FlagStrikes)
                    {
                        if (s.Element != element) continue;
                        Vector2 dir = s.Dir.ToUnity();
                        for (int i = 1; i < 10; i++) bits.Burst(element == Element.Metal ? Bit.Spark : Bit.Splash, 3, at + dir * (s.Reach * i / 10), element == Element.Metal ? 1.2f : 2, 0.4f, 0.16f);
                    }
                    shake = Mathf.Max(shake, 0.07f);
                    break;
            }
        }
    }
}
