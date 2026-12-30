using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Six waters, the rod in the hands and whatever is on the other end of it. Reads all of it and changes nothing.</summary>
    public sealed partial class StageView
    {
        static readonly Color CaneInk = new Color(0.62f, 0.47f, 0.24f), LineInk = new Color(0.92f, 0.94f, 0.98f, 0.85f), TightInk = new Color(1, 0.45f, 0.36f), RippleInk = new Color(0.90f, 0.97f, 1);
        LineRenderer rodStick, rodLine;
        readonly Vector3[] rodPoints = new Vector3[9], linePoints = new Vector3[11];
        float rippleAge = 9, rippleSize, floatDip, landedAge;
        Vector2 rippleAt;

        void MakeAngling()
        {
            rodStick = Lines.Make("Rod", landFx, bank.flat, ArcOrder, false);
            rodLine = Lines.Make("Fishing line", landFx, bank.flat, ArcOrder + 1, false);
            rodStick.numCapVertices = 1;
        }

        static string WaterPicture(Place p) => p == Place.Plain ? "pool" : p == Place.Coast ? "pool_salt" : p == Place.Town ? "pool_dark" : p == Place.Mount ? "pool_clear" : p == Place.Nether ? "pool_nether" : null;

        void ShowAngling(World w, float dt)
        {
            rodStick.enabled = rodLine.enabled = false;
            rippleAge += dt;
            floatDip = Mathf.MoveTowards(floatDip, w.Rod != null && w.Rod.Step == AnglingStep.Bite ? 1 : 0, dt * 7);
            landedAge = w.Landed != null ? landedAge + dt : 0;
            if (w.Angler == null || !w.InLand || w.OnRiver || w.Angler.In(w.Place) == null) return;
            var (stand, side) = w.PoolIn(w.Place);
            Vector2 at = stand.ToUnity();
            if (Vector2.Distance(at, playerAt) > 20) return;
            string water = WaterPicture(w.Place);
            if (water != null) LandThing(water, w.PoolMiddle(w.Place).ToUnity(), StainOrder + 2);
            string swims = w.InTown || w.AtNether ? "fish_glint_" : "fish_shadow_";
            if (w.Rod == null)
            {
                LandThing("rod_bank", at + new Vector2(side * 0.35f, 0.1f), OrderAt(at.y + 0.1f)).flipX = side < 0;
                // Something is always moving down there, or nobody would think of stopping.
                for (int i = 0; i < 2; i++)
                {
                    float t = time * (0.35f + i * 0.13f) + i * 2.4f;
                    LandThing(swims + i, at + new Vector2(side * (3.2f + Mathf.Sin(t) * 1.3f), 0.55f * Mathf.Sin(t * 0.6f + i * 3)), StainOrder + 3).flipX = Mathf.Cos(t) * side < 0;
                }
                if (w.Landed != null) ShowLanded(w, at, side);
                return;
            }
            Angling r = w.Rod;
            foreach (FishShadow s in r.Shadows)
            {
                if (s.Scared || r.Step == AnglingStep.Fight && s == r.On) continue;
                float turn = Mathf.Cos(time * 0.7f + s.Phase);
                Vector2 there = w.OnWater(w.ShadowAt(s)).ToUnity();
                LandThing(swims + (s.Def.Old ? 2 : s.Share > 0.45f || s.Def.Most > 70 ? 1 : 0), there, StainOrder + 3).flipX = (r.On == s ? -1 : turn) * side < 0;
            }
            ShowRod(w, r, at, side);
        }

        void ShowRod(World w, Angling r, Vector2 at, int side)
        {
            bool fights = r.Step == AnglingStep.Fight;
            Vector2 hand = playerAt + new Vector2(side * 0.27f, 0.88f + Aloft);
            float up = r.Step == AnglingStep.Wind ? Mathf.Lerp(48, 135, r.Power) : r.Step == AnglingStep.Fly ? Mathf.Lerp(100, 34, r.Share(w) * 2) : fights ? 58 + 26 * (r.Lean + r.Drift) : r.Step == AnglingStep.Ready ? 62 : 44;
            float bend = fights ? Mathf.Clamp01(r.Tension) : r.Step == AnglingStep.Fly ? 0.3f : 0.12f;
            var along = new Vector2(Mathf.Cos(up * Mathf.Deg2Rad) * side, Mathf.Sin(up * Mathf.Deg2Rad));
            bool wet = r.Step != AnglingStep.Ready && r.Step != AnglingStep.Wind;
            Vector2 end = wet ? w.FloatAt.ToUnity() : hand + along * 1.55f + new Vector2(side * 0.12f, -0.75f);
            for (int i = 0; i < rodPoints.Length; i++)
            {
                float t = i / (rodPoints.Length - 1f);
                Vector2 p = hand + along * (1.7f * t - 0.2f);
                if (wet) p += (end - p).normalized * (bend * 0.75f * t * t);
                rodPoints[i] = p;
            }
            rodStick.positionCount = rodPoints.Length;
            rodStick.SetPositions(rodPoints);
            rodStick.startWidth = 0.075f; rodStick.endWidth = 0.03f;
            rodStick.startColor = CaneInk * 0.8f; rodStick.endColor = CaneInk;
            rodStick.startColor = new Color(rodStick.startColor.r, rodStick.startColor.g, rodStick.startColor.b, 1);
            rodStick.enabled = true;

            Vector2 tip = rodPoints[rodPoints.Length - 1];
            if (r.Step == AnglingStep.Fly) { float t = r.Share(w); end = Vector2.Lerp(tip, end, t) + new Vector2(0, Mathf.Sin(t * Mathf.PI) * 0.9f); }
            float slack = fights ? 0.5f * (1 - Mathf.Clamp01(r.Tension * 1.6f)) : r.Step == AnglingStep.Fly ? 0 : wet ? 0.45f : 0.05f;
            for (int i = 0; i < linePoints.Length; i++) { float t = i / (linePoints.Length - 1f); linePoints[i] = Vector2.Lerp(tip, end, t) + new Vector2(0, -Mathf.Sin(t * Mathf.PI) * slack); }
            rodLine.positionCount = linePoints.Length;
            rodLine.SetPositions(linePoints);
            rodLine.startWidth = rodLine.endWidth = 0.028f;
            rodLine.startColor = rodLine.endColor = Color.Lerp(LineInk, TightInk, fights ? Mathf.Clamp01(r.Strain * 1.4f + (r.Tension > 0.85f ? 0.3f : 0)) : 0);
            rodLine.enabled = true;

            if (!fights)
            {
                float bob = wet && r.Step != AnglingStep.Fly ? 0.025f * Mathf.Sin(time * 2.6f) - 0.16f * floatDip : 0;
                if (floatDip < 0.9f) LandThing("fish_float", end + new Vector2(0, bob), wet ? OrderAt(end.y) : ArcOrder + 2);
                if (r.Step == AnglingStep.Bite) LandRing(end, 0.42f + 0.06f * Mathf.Sin(time * 26), 0.07f, StepGold);
            }
            else
            {
                // Which way it is about to go shows before it goes.
                LandRing(end, 0.24f + 0.05f * Mathf.Sin(time * 14), 0.05f, RippleInk);
                if (r.Run != 0)
                {
                    float far = r.Warned ? 0.45f : 0.75f;
                    LandRing(end + new Vector2(0, r.Run * far), r.Warned ? 0.12f : 0.17f, 0.06f, r.Warned ? StepGold : RockOrange);
                    LandRing(end + new Vector2(0, r.Run * far * 1.6f), r.Warned ? 0.07f : 0.11f, 0.05f, r.Warned ? StepGold : RockOrange);
                }
            }
            if (rippleAge < 0.7f) { float t = rippleAge / 0.7f; LandRing(rippleAt, 0.1f + rippleSize * t, 0.05f * (1 - t) + 0.01f, new Color(RippleInk.r, RippleInk.g, RippleInk.b, 1 - t)); }
        }

        /// <summary>Out of the water in one arc, and then held up to be looked at.</summary>
        void ShowLanded(World w, Vector2 at, int side)
        {
            float t = Mathf.Clamp01(landedAge / 0.45f);
            Vector2 held = playerAt + new Vector2(side * (w.Landed.Def.Old ? 1.5f : 0.75f), 1.25f), from = at + new Vector2(side * 1.4f, 0);
            Vector2 here = Vector2.Lerp(from, held, t) + new Vector2(0, Mathf.Sin(t * Mathf.PI) * 0.7f + (t < 1 ? 0 : 0.03f * Mathf.Sin(time * 5)));
            LandThing("fish_" + w.Landed.Def.Id, here, OrderAt(playerAt.y) + 6).flipX = side < 0;
        }

        void AnglingEvent(GameEvent e)
        {
            Vector2 at = e.Position.ToUnity();
            void Ripple(float size) { rippleAt = at; rippleSize = size; rippleAge = 0; }
            switch (e.Kind)
            {
                case EventKind.LineSplashed: Ripple(0.5f); bits.Burst(Bit.Splash, 5, at, 1.2f, 0.4f, 0.09f); break;
                case EventKind.FishNibbled: Ripple(0.28f); break;
                case EventKind.FishBit: Ripple(0.7f); bits.Burst(Bit.Splash, 9, at, 1.8f, 0.45f, 0.11f); break;
                case EventKind.FishFled: Ripple(0.9f); bits.Burst(Bit.Splash, 12, at, 2, 0.5f, 0.11f); break;
                case EventKind.FishHooked: bits.Burst(Bit.Splash, 16, at, 2.6f, 0.6f, 0.13f); shake = Mathf.Max(shake, 0.02f); break;
                case EventKind.FishRan: bits.Burst(Bit.Splash, 8, at, 2.2f, 0.4f, 0.11f); break;
                case EventKind.RodLowered: if (e.Tag == "landed" || e.Tag == "old") { bits.Burst(Bit.Splash, 22, at + new Vector2(e.Tag == "old" ? 0.6f : 0, 0.3f), 3, 0.7f, 0.14f); shake = Mathf.Max(shake, e.Tag == "old" ? 0.06f : 0.02f); } break;
            }
        }
    }
}
