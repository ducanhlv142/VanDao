using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>What the learned arts leave on the ground and around the body. Reads the world, changes nothing.</summary>
    public sealed partial class StageView
    {
        const int MostCalls = 3;
        static readonly Color WaterBlue = new Color(0.30f, 0.62f, 0.86f), IcePale = new Color(0.78f, 0.93f, 1), ForceRed = new Color(1, 0.50f, 0.30f);

        readonly SpriteRenderer[] stakes = new SpriteRenderer[4], forceBeads = new SpriteRenderer[World.MaxForce];
        readonly LineRenderer[] stakeRing = new LineRenderer[4], water = new LineRenderer[World.MaxStrips], waterShine = new LineRenderer[World.MaxStrips], ice = new LineRenderer[World.IceBlocks], callEdge = new LineRenderer[MostCalls], callDone = new LineRenderer[MostCalls];
        LineRenderer starEdge, stance, foeRing;
        readonly Vector3[] corners = new Vector3[3];
        float slashRange, slashArc, artFlow;

        void MakeArts(Transform people, Transform fx)
        {
            LineRenderer Line(string n, Transform parent, int order, bool loop, int caps = 0) { LineRenderer l = Lines.Make(n, parent, bank.flat, order, loop); l.numCapVertices = caps; return l; }
            for (int i = 0; i < stakes.Length; i++)
            {
                stakes[i] = bank.Make("flying_sword", people, 0, false);
                stakes[i].transform.localRotation = Quaternion.Euler(0, 0, -90);
                stakes[i].enabled = false;
                stakeRing[i] = Line("Stake ring", fx, ShadowOrder + 1, true);
            }
            for (int i = 0; i < forceBeads.Length; i++) { forceBeads[i] = bank.Make("dot", fx, ShadowOrder + 4, false); forceBeads[i].transform.localScale = Vector3.one * 0.12f; forceBeads[i].enabled = false; }
            for (int i = 0; i < water.Length; i++) { water[i] = Line("Water", fx, ShadowOrder - 4, false, 6); waterShine[i] = Line("Water shine", fx, ShadowOrder - 3, false, 4); }
            for (int i = 0; i < ice.Length; i++) ice[i] = Line("Ice", people, 0, false);
            for (int i = 0; i < MostCalls; i++) { callDone[i] = Line("Call closing", fx, DangerEdgeOrder - 3, true); callEdge[i] = Line("Call edge", fx, DangerEdgeOrder - 2, true); }
            starEdge = Line("Stars", fx, DangerEdgeOrder - 4, true);
            stance = Line("Stance", fx, ArcOrder - 2, false);
            foeRing = Line("Foe held", fx, ShadowOrder + 3, true);
        }

        void ReadArt(GameEvent e, Vector2 at)
        {
            World w = flow.World;
            switch (e.Kind)
            {
                case EventKind.SlashReleased: slashRange = w.SlashRange; slashArc = w.SlashArc; break;
                case EventKind.ArtReleased: ShowRelease(w, e, at); break;
                case EventKind.StarsClosed: Wave(at, 1.6f, GoldQi); Hit(0.04f, 0.06f); break;
                case EventKind.StarBroken: bits.Burst(Bit.Spark, 12, at + Vector2.up * 0.4f, 2.4f, 0.35f, 0.1f); break;
                case EventKind.LightningFell: Lightning(at); break;
                case EventKind.IceBroken: bits.Burst(Bit.Mist, 14, at + Vector2.up * 0.5f, 2.2f, 0.5f, 0.2f); bits.Burst(Bit.Qi, 16, at + Vector2.up * 0.5f, 3.4f, 0.4f, 0.12f); Hit(0.04f, 0.10f); break;
                case EventKind.BraceHeld: Wave(at, 0.9f, ForceRed); bits.Burst(Bit.Spark, 12, at + Vector2.up * Body, 2.4f, 0.3f, 0.1f); break;
                case EventKind.FoeHeld: bits.Burst(Bit.Spark, 8, at + Vector2.up * 1.3f, 1.4f, 0.4f, 0.09f); break;
                case EventKind.ArtLearned: Wave(at, 1.8f, GoldQi); break;
            }
        }

        void ShowRelease(World w, GameEvent e, Vector2 at)
        {
            Command cast = w.Arts.Find(e.Tag).Command;
            if (World.IsSpell(cast))
            {
                if (cast == Command.Needles) ThrowNeedles(w);
                bits.Burst(Bit.Qi, 8, playerAt + Vector2.up * Body, 1.6f, 0.35f, 0.1f);
                return;
            }
            switch (cast)
            {
                case Command.HiddenEdge:
                    ArtDef a = w.Arts[Command.HiddenEdge];
                    slashAge = 0;
                    slashAngle = AngleOf(w.PlayerFacing);
                    slashRange = a.Range + w.Fx(Effect.SlashRangeCm) / 100f;
                    slashArc = a.Arc;
                    if (e.Amount > 0) { Wave(at, 1.3f, GoldQi); Hit(0.09f, 0.12f); }
                    break;
                case Command.ShadowSwap:
                    bits.Burst(Bit.Qi, 14, at + Vector2.up * Body, 1.6f, 0.4f, 0.12f);
                    bits.Burst(Bit.Mist, 8, w.PlayerPos.ToUnity() + Vector2.up * 0.3f, 1.2f, 0.4f, 0.15f);
                    break;
                case Command.ThreeStars: bits.Burst(Bit.Spark, 7, at + Vector2.up * 0.2f, 1.6f, 0.3f, 0.09f); break;
                case Command.Water: bits.Burst(Bit.Qi, 12, at + Vector2.up * Body, 2, 0.45f, 0.12f); break;
                case Command.IceMirror: bits.Burst(Bit.Mist, 14, at + Vector2.up * 0.4f, 1.3f, 0.6f, 0.2f); break;
                case Command.Reverse: Wave(at, 1.1f, Violet); break;
                case Command.BreakGate: Vector2 hand = at + Turn(AngleOf(w.PlayerFacing)) * 0.9f; Wave(hand, 0.8f, ForceRed); bits.Burst(Bit.Spark, 14, hand + Vector2.up * Body, 3, 0.35f, 0.11f); Hit(0.05f, 0.10f); break;
                case Command.QuakeStep: Wave(at, w.Arts[Command.QuakeStep].Radius, ForceRed); bits.Burst(Bit.Mist, 18, at + Vector2.up * 0.1f, 2.4f, 0.5f, 0.2f); Hit(0.04f, 0.14f); break;
                case Command.MendBlood: Wave(at, 0.8f, ForceRed); bits.Burst(Bit.Gold, 12, at + Vector2.up * Body, 0.9f, 0.7f, 0.1f); break;
            }
        }

        /// <summary>How the body stands while an art is under way.</summary>
        void PoseArt(World w, ref Pose p, float aim)
        {
            bool wind = w.Action == PlayerAction.ArtWindup, after = w.Action == PlayerAction.ArtRecovery;
            if (w.Action == PlayerAction.Sheathed) { p.HasBlade = false; p.Twist = -0.6f; return; }
            if (w.Action == PlayerAction.Braced) { p.HasBlade = false; p.Lean = -Mathf.Sign(w.PlayerFacing.X) * 7; p.Twist = 0.35f; return; }
            if (!wind && !after) return;
            switch (w.Casting.Command)
            {
                case Command.HiddenEdge: return; // the swing itself, see ShowPeople
                case Command.Reverse: case Command.MendBlood: p.HasBlade = false; p.Tending = true; return;
                case Command.QuakeStep: p.Lean = wind ? -6 : 6; p.Twist = wind ? -0.4f : 0.4f; return;
                default: p.Reaching = true; p.BladeAngle = aim; p.Twist = wind ? -0.7f : 0.8f; return;
            }
        }

        void ShowArts(World w, float dt)
        {
            if (w.Arts == null) return;
            bool pulse = false;
            for (artFlow += dt; artFlow > 0.06f; artFlow -= 0.06f) pulse = true;

            for (int i = 0; i < stakes.Length; i++)
            {
                Stake s = i == 0 ? w.Marker : i - 1 < w.Stars.Count ? w.Stars[i - 1] : null;
                stakes[i].enabled = s != null;
                stakeRing[i].enabled = false;
                if (s == null) continue;
                Vector2 at = s.Position.ToUnity();
                float left = (s.GoneMs - w.TimeMs) / 1000f, beat = left < 1 ? 0.45f + 0.4f * Mathf.Abs(Mathf.Sin(time * 14)) : 0.9f; // flickers before it goes
                Color c = i == 0 ? JadeQi : GoldQi;
                stakes[i].transform.localPosition = at + Vector2.up * 0.5f;
                stakes[i].sortingOrder = OrderAt(at.y);
                stakes[i].color = new Color(c.r, c.g, c.b, beat);
                Lines.Ellipse(stakeRing[i], at, 0.3f, 0.13f, 0.035f, new Color(c.r, c.g, c.b, 0.7f * beat));
            }
            starEdge.enabled = w.StarsClosed;
            if (w.StarsClosed)
            {
                for (int i = 0; i < 3; i++) corners[i] = w.Stars[i].Position.ToUnity();
                starEdge.positionCount = 3;
                starEdge.SetPositions(corners);
                starEdge.startWidth = starEdge.endWidth = 0.05f + 0.02f * Mathf.Sin(time * 9);
                starEdge.startColor = starEdge.endColor = new Color(GoldQi.r, GoldQi.g, GoldQi.b, 0.85f);
            }

            for (int i = 0; i < water.Length; i++)
            {
                bool on = i < w.Strips.Count;
                water[i].enabled = waterShine[i].enabled = on;
                if (!on) continue;
                WaterStrip s = w.Strips[i];
                Vector2 from = s.From.ToUnity(), to = s.To.ToUnity();
                float fade = Mathf.Clamp01((s.GoneMs - w.TimeMs) / 800f);
                Color c = s.Frozen ? IcePale : s.Reversed ? Color.Lerp(WaterBlue, Violet, 0.5f) : WaterBlue;
                Stretch(water[i], from, to, w.StripHalf * 2, new Color(c.r, c.g, c.b, (s.Frozen ? 0.55f : 0.42f) * fade));
                Stretch(waterShine[i], from, to, s.Frozen ? 0.5f : 0.22f + 0.08f * Mathf.Sin(time * 3 + i), new Color(1, 1, 1, (s.Frozen ? 0.30f : 0.16f) * fade));
                if (!pulse || s.Frozen) continue;
                Vector2 run = (s.Reversed ? from - to : to - from).normalized, side = new Vector2(-run.y, run.x) * bits.Range(-0.4f, 0.4f);
                bits.Spawn(Bit.Qi, Vector2.Lerp(from, to, bits.Range(0, 1)) + side, run * (s.Reversed ? 2.2f : 0.8f), 0.5f, 0.08f); // shows which way it runs
            }

            for (int i = 0; i < ice.Length; i++)
            {
                bool on = w.Ice != null && i < w.Ice.Blocks.Count;
                ice[i].enabled = on;
                if (!on) continue;
                Vector2 at = w.Ice.Blocks[i].Position.ToUnity();
                Stretch(ice[i], at + Vector2.down * 0.1f, at + Vector2.up * (1.35f + 0.25f * (i % 2)), 0.62f, IcePale);
                ice[i].endWidth = 0.16f;
                ice[i].startColor = new Color(0.55f, 0.80f, 0.96f, 0.75f);
                ice[i].endColor = new Color(IcePale.r, IcePale.g, IcePale.b, 0.62f);
                ice[i].sortingOrder = OrderAt(at.y);
            }

            for (int i = 0; i < MostCalls; i++)
            {
                bool on = i < w.Calls.Count;
                callEdge[i].enabled = callDone[i].enabled = on;
                if (!on) continue;
                ArtDef a = w.Arts[Command.Lightning];
                float r = a.Radius, left = Mathf.Clamp01((w.Calls[i].StrikeMs - w.TimeMs) / (float)a.LastMs);
                Vector2 at = w.Calls[i].Position.ToUnity();
                // One's own mark is violet: orange and white stay the colours of what can hurt from outside.
                Lines.Ellipse(callEdge[i], at, r, r, 0.045f, Violet);
                Lines.Ellipse(callDone[i], at, r * (1 - left) + 0.02f, r * (1 - left) + 0.02f, 0.04f, new Color(Violet.r, Violet.g, Violet.b, 0.6f));
            }

            for (int i = 0; i < forceBeads.Length; i++)
            {
                forceBeads[i].enabled = i < w.Force && w.PlayerAlive;
                forceBeads[i].color = ForceRed;
                forceBeads[i].transform.localPosition = playerAt + new Vector2((i - (w.Force - 1) / 2f) * 0.17f, -0.27f);
            }
            ShowStance(w);
            ShowFoe(w, pulse);
        }

        static void Stretch(LineRenderer line, Vector2 from, Vector2 to, float width, Color c)
        {
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = c;
        }

        void ShowStance(World w)
        {
            stance.enabled = false;
            if (w.Action == PlayerAction.Sheathed)
            {
                float full = Mathf.Clamp01(w.ActionElapsedMs / (float)World.GatherMs);
                Lines.Ellipse(stance, playerAt, 0.62f, 0.27f, full < 1 ? 0.05f : 0.08f, full < 1 ? JadeQi : GoldQi, Mathf.Clamp(full, 0.03f, 1));
            }
            else if (w.Action == PlayerAction.ArtWindup)
            {
                float r = 0.66f - 0.32f * w.ActionElapsedMs / Mathf.Max(1, w.Casting.WindupMs);
                Lines.Ellipse(stance, playerAt, r, r * 0.42f, 0.04f, World.IsSpell(w.Casting.Command) ? ElementInk[(int)World.ElementOf(w.Casting.Command)] : w.Casting.Id.StartsWith("body") ? ForceRed : w.Casting.Id.StartsWith("sword") ? JadeQi : Violet);
            }
            else if (w.Action == PlayerAction.Braced)
            {
                float aim = AngleOf(w.PlayerFacing), half = w.Casting.Arc * Mathf.Deg2Rad / 2;
                for (int k = 0; k < arc.Length; k++) arc[k] = playerAt + Vector2.up * 0.45f + Turn(aim + Mathf.Lerp(-half, half, k / (arc.Length - 1f))) * 0.8f;
                stance.loop = false;
                stance.positionCount = arc.Length;
                stance.SetPositions(arc);
                stance.startWidth = stance.endWidth = 0.10f;
                stance.startColor = stance.endColor = new Color(ForceRed.r, ForceRed.g, ForceRed.b, 0.85f);
                stance.enabled = true;
            }
        }

        void ShowFoe(World w, bool pulse)
        {
            foeRing.enabled = false;
            if (!w.ShadeHere && !(w.AtLanding && w.DuelistAlive)) return;
            Vector2 at = w.ShadeHere ? w.ShadePos.ToUnity() : duelistAt;
            if (w.FoeRooted) Lines.Ellipse(foeRing, at, 0.46f, 0.2f, 0.09f, IcePale);
            else if (w.FoeHeld) Lines.Ellipse(foeRing, at + Vector2.up * 1.75f, 0.24f, 0.09f, 0.04f, GoldQi);
            if (w.FoeWet && pulse) bits.Spawn(Bit.Qi, at + new Vector2(bits.Range(-0.25f, 0.25f), bits.Range(0.5f, 1.1f)), new Vector2(0, -1.4f), 0.35f, 0.07f);
        }
    }
}
