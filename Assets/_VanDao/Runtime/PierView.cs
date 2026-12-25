using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The old pier and its keeper: the chain, the thread, the water and the fire. Reads the world and changes nothing in it.</summary>
    public sealed partial class StageView
    {
        static readonly Color PierSky = new Color(0.46f, 0.52f, 0.70f), Iron = new Color(0.62f, 0.64f, 0.72f), Thread = new Color(0.96f, 0.98f, 1f), River = new Color(0.24f, 0.44f, 0.60f);
        const int ChainLinks = 14;
        SpriteRenderer guideLamp, wardenRest, pierPost;
        LineRenderer chain, thread, tide;
        Mesh flood;
        MeshRenderer floodView;
        readonly Vector3[] floodCorners = new Vector3[4], chainPoints = new Vector3[ChainLinks];
        readonly Color[] floodColors = new Color[4];
        float chainAge = 9, chainAngle, waveAge = 9;
        bool chainPulls;

        void MakePier(Transform fx)
        {
            PierDef d = flow.World.Pier;
            wildGround[Place.Pier] = bank.Make("ground_pier", wilds, GroundOrder);
            pierPost = bank.Make("wild_post", landing, OrderAt(d.LandingGate.Y));
            pierPost.transform.localPosition = d.LandingGate.ToUnity() + new Vector2(-0.3f, 0.25f);
            pierPost.flipX = true;
            guideLamp = bank.Make("pier_lamp", wilds, OrderAt(d.Lamp.Y));
            guideLamp.transform.localPosition = d.Lamp.ToUnity();
            wardenRest = bank.Make("warden_kneel", wilds, 0);
            chain = Lines.Make("Chain", fx, bank.flat, OrderAt(0) + 1, false);
            chain.positionCount = ChainLinks;
            thread = Lines.Make("Thread", fx, bank.flat, OrderAt(0) + 2, false);
            thread.positionCount = 2;
            tide = Lines.Make("Tide line", fx, bank.flat, DangerEdgeOrder + 2, false);
            tide.positionCount = 2;
            var go = new GameObject("Flood");
            go.transform.SetParent(fx, false);
            flood = new Mesh { name = "flood", vertices = floodCorners, colors = floodColors, triangles = new[] { 0, 1, 2, 2, 1, 3 } };
            flood.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = flood;
            floodView = go.AddComponent<MeshRenderer>();
            floodView.sharedMaterial = bank.flat;
            floodView.sortingOrder = DangerFillOrder + 2;
            HidePier();
        }

        void HidePier()
        {
            chain.enabled = thread.enabled = tide.enabled = floodView.enabled = wardenRest.enabled = guideLamp.enabled = false;
            chainAge = waveAge = 9;
        }

        /// <summary>What stands on the steps. Called every frame, because the stones light up and the lamp goes out.</summary>
        void ShowPier(World w)
        {
            PierDef d = w.Pier;
            wildThings["gate.Landing"].sprite = bank.Get("wild_post");
            wildThings["stele"].sprite = bank.Get("wild_stele");
            for (int i = 0; i < d.Seals.Count; i++) wildThings["seal_" + i].sprite = bank.Get(w.SealLit(i) || w.Warden == WardenState.Sealed ? "pier_seal_lit" : "pier_seal");
            guideLamp.enabled = w.Warden != WardenState.Taken || w.Heard.Contains("pier_by_wanderer");
            guideLamp.sprite = bank.Get(w.GuideLampBroken || w.Warden == WardenState.Dead ? "pier_lamp_out" : "pier_lamp");
            wardenRest.enabled = w.Warden == WardenState.Kneeling || w.Warden == WardenState.Sealed;
            if (!wardenRest.enabled) return;
            wardenRest.sprite = bank.Get(w.Warden == WardenState.Sealed ? "warden_stone" : "warden_kneel");
            wardenRest.transform.localPosition = w.WardenAt.ToUnity();
            wardenRest.sortingOrder = OrderAt(w.WardenAt.Y);
        }

        string WardenBody(World w) => w.Shade == ShadePhase.Telegraph && w.Move == WardenMove.Burn ? "foe_warden_open" : "foe_warden";

        /// <summary>The marks on the ground for everything that is not a fan. False when the blow is a fan like any other.</summary>
        bool ShowWardenDanger(World w)
        {
            bool raised = w.Shade == ShadePhase.Telegraph;
            thread.enabled = tide.enabled = false;
            floodView.enabled = waveAge < 0.7f;
            if (floodView.enabled) Water(w, 0.75f * (1 - waveAge / 0.7f));
            if (!raised) return false;
            BlowDef b = w.Blow;
            float done = Mathf.Clamp01(w.ShadeElapsedMs / (float)b.TelegraphMs);
            Vector2 him = w.ShadePos.ToUnity(), hand = him + Vector2.up * 0.8f;
            switch (w.Move)
            {
                case WardenMove.Pull:
                    lane.positionCount = 2;
                    lane.SetPosition(0, him);
                    lane.SetPosition(1, him + w.ShadeFacing.ToUnity() * b.Range);
                    lane.startWidth = lane.endWidth = 2 * b.Inner;
                    lane.startColor = lane.endColor = new Color(1, 0.56f, 0.22f, 0.2f + 0.4f * done);
                    lane.enabled = true;
                    return true;
                case WardenMove.Claim:
                    thread.SetPosition(0, hand);
                    thread.SetPosition(1, playerAt + Vector2.up * Body);
                    thread.startWidth = 0.03f + 0.07f * done;
                    thread.endWidth = 0.02f + 0.12f * done * (1 + 0.3f * Mathf.Sin(time * (8 + 24 * done)));
                    thread.startColor = thread.endColor = new Color(Thread.r, Thread.g, Thread.b, 0.55f + 0.45f * done);
                    thread.enabled = true;
                    Lines.Ellipse(laneEdge, playerAt, 0.75f - 0.45f * done, 0.34f - 0.2f * done, 0.05f, Thread);
                    return true;
                case WardenMove.Flood:
                    floodView.enabled = tide.enabled = true;
                    Water(w, 0.16f + 0.26f * done);
                    tide.SetPosition(0, new Vector3(-6, w.FloodEdge(0)));
                    tide.SetPosition(1, new Vector3(tuning.Width + 6, w.FloodEdge(tuning.Width)));
                    tide.startWidth = tide.endWidth = 0.05f + 0.05f * done;
                    tide.startColor = tide.endColor = Color.Lerp(new Color(0.55f, 0.82f, 0.95f), Color.white, done);
                    return true;
                case WardenMove.Burn:
                    Lines.Ellipse(laneEdge, him, b.Range, b.Range, 0.05f + 0.07f * done, new Color(1, 0.62f + 0.3f * done, 0.25f + 0.5f * done));
                    return true;
            }
            return false;
        }

        void Water(World w, float strength)
        {
            float left = -6, right = tuning.Width + 6, top = tuning.WaterEdgeY + 0.2f;
            floodCorners[0] = new Vector3(left, top); floodCorners[1] = new Vector3(right, top);
            floodCorners[2] = new Vector3(left, w.FloodEdge(0)); floodCorners[3] = new Vector3(right, w.FloodEdge(tuning.Width));
            for (int i = 0; i < 4; i++) floodColors[i] = new Color(River.r, River.g, River.b, strength);
            flood.vertices = floodCorners;
            flood.colors = floodColors;
            flood.RecalculateBounds();
        }

        /// <summary>From his hand: trailing on the stone, stretched for a blow, or round a post.</summary>
        void ShowChain(World w, float dt)
        {
            chainAge += dt;
            waveAge += dt;
            chain.enabled = w.FightsWarden && w.ShadeHere && !w.ChainLost;
            if (!chain.enabled) return;
            Vector2 him = w.ShadePos.ToUnity(), hand = him + new Vector2(0.24f * (w.ShadeFacing.X < 0 ? -1 : 1), 0.37f);
            bool sweeps = w.Shade == ShadePhase.Telegraph && w.Move == WardenMove.Sweep, flying = chainAge < 0.24f;
            float range = w.Pier.Blows[(int)WardenMove.Sweep].Range, half = w.Pier.Blows[(int)WardenMove.Sweep].Arc * Mathf.Deg2Rad / 2;
            float angle = flying ? chainPulls ? chainAngle : chainAngle + Mathf.Lerp(half, -half, chainAge / 0.24f) : sweeps ? AngleOf(w.ShadeFacing) + half : AngleOf(w.ShadeFacing) + Mathf.PI * 0.86f;
            float length = flying ? chainPulls ? w.Pier.Blows[(int)WardenMove.Pull].Range : range : sweeps ? Mathf.Lerp(1.4f, range, w.ShadeElapsedMs / (float)w.Blow.TelegraphMs) : 1.5f;
            for (int i = 0; i < ChainLinks; i++)
            {
                float k = i / (ChainLinks - 1f), slack = flying || sweeps ? 0.05f : 0.12f;
                Vector2 p = Vector2.Lerp(hand, him, Mathf.Min(1, k * 2.5f)) + Turn(angle - (flying && !chainPulls ? 0.5f * k : 0)) * (length * k);
                chainPoints[i] = p + new Vector2(0, Mathf.Sin(k * 9 + time * 3) * slack * k);
            }
            chain.SetPositions(chainPoints);
            chain.startWidth = 0.09f; chain.endWidth = 0.13f;
            chain.startColor = chain.endColor = Iron;
            chain.sortingOrder = OrderAt(him.y) + 1;
        }

        void PierEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.ShadeStruck when w.Pier != null && w.AtPier:
                    if (e.Tag == "sweep" || e.Tag == "pull") { chainAge = 0; chainAngle = AngleOf(w.ShadeFacing); chainPulls = e.Tag == "pull"; }
                    if (e.Tag == "flood") { waveAge = 0; for (int i = 0; i < 9; i++) bits.Burst(Bit.Splash, 5, new Vector2(1 + i * 2, w.FloodEdge(1 + i * 2) + 0.4f), 2.6f, 0.6f, 0.2f); Hit(0.03f, 0.16f); }
                    if (e.Tag == "burn") { bits.Burst(Bit.Gold, 40, at + Vector2.up * Body, 6, 0.6f, 0.22f); Hit(0.05f, 0.20f); }
                    if (e.Tag == "claim") bits.Burst(Bit.Qi, 16, playerAt + Vector2.up * Body, 1.6f, 0.6f, 0.14f);
                    break;
                case EventKind.ThreadCut: bits.Burst(Bit.Qi, 14, at + Vector2.up * 0.8f, 2.4f, 0.4f, 0.12f); Hit(0.04f, 0.05f); break;
                case EventKind.ChainWrapped: bits.Burst(Bit.Spark, 14, at + Vector2.up * 0.5f, 2.6f, 0.4f, 0.1f); Hit(0.05f, 0.10f); break;
                case EventKind.ChainBroke: bits.Burst(Bit.Spark, 34, at + Vector2.up * 0.8f, 4.4f, 0.6f, 0.12f); Hit(0.09f, 0.16f); break;
                case EventKind.GuideLampHit: bits.Burst(Bit.Gold, 12, at + new Vector2(0.12f, 0.6f), 2.2f, 0.5f, 0.12f); Hit(0.04f, 0.06f); break;
                case EventKind.SealLit: bits.Burst(Bit.Qi, 22, at + Vector2.up * 0.3f, 1.8f, 0.8f, 0.14f); break;
            }
        }
    }
}
