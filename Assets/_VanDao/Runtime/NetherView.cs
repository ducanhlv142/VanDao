using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The far bank: the dark, the lamp in the hand, the posts, those without a name and whoever follows the light. NetherGround says what lies where.</summary>
    public sealed partial class StageView
    {
        static readonly Color NetherSky = new Color(0.30f, 0.33f, 0.56f), PostLamp = new Color(1, 0.76f, 0.44f), ColdLamp = new Color(0.50f, 0.80f, 1), HandLamp = new Color(1, 0.80f, 0.52f), ColdHand = new Color(0.62f, 0.72f, 1), BoatLamp = new Color(1, 0.46f, 0.36f), NameLight = new Color(1, 0.90f, 0.62f);
        const int NetherLights = 14;

        sealed class DimBody { public FigureRig Rig; public Vector2 Last; public float Stride; public object Who; }

        Transform farSide, farPeople;
        PlainMap farOf;
        readonly List<SpriteRenderer> farTiles = new List<SpriteRenderer>(), farPosts = new List<SpriteRenderer>();
        readonly List<(Vector2 at, float radius, Color color)> farLamps = new List<(Vector2, float, Color)>(), farLit = new List<(Vector2, float, Color)>();
        readonly List<Light2D> farLights = new List<Light2D>();
        readonly List<DimBody> crowd = new List<DimBody>(), kidBodies = new List<DimBody>();
        readonly List<LineRenderer> nameRings = new List<LineRenderer>();
        SpriteRenderer farBoat, fordBoat, handLamp;
        Transform farFx;
        bool farShown;

        void MakeNether(Transform people, Transform fx)
        {
            farPeople = people;
            farFx = fx;
            farSide = new GameObject("Far bank").transform;
            farSide.SetParent(wilds, false);
            farSide.gameObject.SetActive(false);
            fordBoat = bank.Make("nether_ford", wilds, 0, false);
            farBoat = bank.Make("nether_boat", farSide, 0);
            handLamp = bank.Make("nether_handlamp", people, 0, false);
            for (int i = 0; i < NetherLights; i++) farLights.Add(LightAt(farSide, PostLamp));
            HideNether();
        }

        void HideNether()
        {
            handLamp.enabled = false;
            foreach (DimBody b in crowd) Away(b);
            foreach (DimBody b in kidBodies) Away(b);
            foreach (LineRenderer r in nameRings) r.enabled = false;
            farShown = false;
        }
        static void Away(DimBody b) { b.Who = null; if (b.Rig.gameObject.activeSelf) b.Rig.gameObject.SetActive(false); }

        /// <summary>After the place or the world has changed.</summary>
        void ResetNether(World w)
        {
            HideNether();
            farSide.gameObject.SetActive(w.AtNether);
            fordBoat.enabled = w.AtPlain && w.Nether != null;
            if (fordBoat.enabled) { Vector2 at = w.FordAt.ToUnity() + new Vector2(0, 0.7f); fordBoat.transform.localPosition = at; fordBoat.sortingOrder = OrderAt(at.y); }
            if (!w.AtNether || farOf == w.LandMap) return;
            farOf = w.LandMap;
            List<PlainTile> tiles = NetherGround.Of(farOf, w.Nether);
            for (int i = 0; i < tiles.Count; i++)
            {
                if (i == farTiles.Count) farTiles.Add(bank.Make(tiles[i].Picture, farSide, 0));
                SpriteRenderer r = farTiles[i];
                r.sprite = bank.Get(tiles[i].Picture);
                r.sortingOrder = GroundOrder + tiles[i].Layer;
                r.transform.localPosition = tiles[i].At.ToUnity();
                r.enabled = true;
            }
            for (int i = tiles.Count; i < farTiles.Count; i++) farTiles[i].enabled = false;
            Vector2 boat = w.Nether.Entry.ToUnity() + new Vector2(0, -0.1f);
            farBoat.transform.localPosition = boat;
            farBoat.sortingOrder = OrderAt(boat.y);
            while (farPosts.Count < w.Nether.Posts) farPosts.Add(bank.Make("nether_post", farSide, 0));
            farLamps.Clear();
            farLamps.Add((boat + new Vector2(1.16f, 0.95f), 2.8f, BoatLamp));
            for (int i = 0; i < farOf.Props.Count; i++)
            {
                (Core.Vec2 at, float radius, bool cold) = NetherGround.LampOf(farOf.Props[i]);
                if (radius > 0) farLamps.Add((farOf.Ground.Solid[i].Position.ToUnity() + at.ToUnity(), radius, cold ? ColdLamp : PostLamp));
            }
        }

        void ShowNether(World w)
        {
            if (!w.AtNether) { if (farShown) HideNether(); return; }
            farShown = true;
            farLit.Clear();
            for (int i = 0; i < farPosts.Count; i++)
            {
                Vector2 at = w.PostAt[i].ToUnity();
                bool lit = w.IsPostLit(i);
                Put(farPosts[i], lit ? "nether_post_lit_" + ((int)(time * 6) + i) % 3 : "nether_post", at, OrderAt(at.y));
                if (lit) farLit.Add((at + new Vector2(0, 1.25f), w.Nether.PostLight + 0.6f, PostLamp));
            }
            float warm = Mathf.Clamp01(w.WarmthMilli / (float)w.WarmthMost), cold = Mathf.Clamp01(1 - w.WarmthMilli / (float)w.Nether.ColdMs);
            // The lamp in the hand is all one has: it shrinks, turns pale and shivers before it goes out.
            handLamp.enabled = w.PlayerAlive;
            float side = w.PlayerFacing.X < -0.1f ? -1 : 1;
            Vector2 hand = playerAt + new Vector2(0.42f * side, 0.55f);
            Put(handLamp, w.LampCovered ? "nether_handlamp_shut" : "nether_handlamp", hand, OrderAt(playerAt.y) + (w.PlayerFacing.Y > 0.5f ? -1 : 1));
            float shiver = cold * 0.25f * Mathf.Sin(time * 23) + 0.04f * Mathf.Sin(time * 6.1f);
            playerLight.transform.localPosition = hand;
            playerLight.color = Color.Lerp(HandLamp, ColdHand, cold * 0.8f);
            playerLight.intensity = (w.LampCovered ? 0.5f : 1.15f - 0.35f * cold) + shiver;
            playerLight.pointLightOuterRadius = w.LampCovered ? 1.7f : Mathf.Lerp(3.2f, 5.4f, warm);
            ShowCrowd(w);
            ShowKids(w);
            farLit.AddRange(farLamps);
            farLit.Sort((a, b) => (a.at - playerAt).sqrMagnitude.CompareTo((b.at - playerAt).sqrMagnitude));
            for (int i = 0; i < farLights.Count; i++)
            {
                Light2D l = farLights[i];
                l.enabled = i < farLit.Count;
                if (!l.enabled) continue;
                l.transform.localPosition = farLit[i].at;
                l.pointLightOuterRadius = farLit[i].radius;
                l.color = farLit[i].color;
                l.intensity = 1 + 0.06f * Mathf.Sin(time * 5.3f + farLit[i].at.x * 7);
            }
        }

        /// <summary>One more body when there is none to spare, dressed and put where it stands.</summary>
        DimBody BodyFor(List<DimBody> all, int i, object who, string name, Look look, Vector2 at, out float gone)
        {
            if (i == all.Count) all.Add(new DimBody { Rig = FigureRig.Create(bank, name + " " + i, farPeople) });
            DimBody b = all[i];
            if (!b.Rig.gameObject.activeSelf) b.Rig.gameObject.SetActive(true);
            bool came = b.Who != who;
            if (came) { b.Who = who; b.Rig.Dress(look); }
            if (came || snap) b.Last = at;
            Vector2 before = b.Last;
            b.Last = Vector2.Lerp(before, at, 1 - Mathf.Exp(-22 * Time.deltaTime));
            gone = Vector2.Distance(before, b.Last);
            b.Stride += gone * 4.2f;
            return b;
        }

        void ShowCrowd(World w)
        {
            int n = 0;
            foreach (Nameless x in w.Crowd)
            {
                Vector2 at = x.Position.ToUnity();
                DimBody b = BodyFor(crowd, n, x, "Nameless", Wardrobe.Nameless(x.Kind, x.Look), at, out float gone);
                float full = w.Nether.Kinds[(int)x.Kind].NameMs, known = Mathf.Clamp01(x.LitMs / full), left = x.State == NamelessState.Gone ? Mathf.Clamp01((w.TimeMs - x.GoneMs) / 1100f) : 0;
                // Nobody sees them well until a light has rested on them.
                Color c = Color.Lerp(new Color(0.78f, 0.82f, 0.96f, x.State == NamelessState.Drift ? 0.42f : 0.66f), new Color(1, 0.94f, 0.82f, 0.96f), x.Named ? 1 : known);
                c.a *= 1 - left;
                b.Rig.Tint(c);
                b.Rig.Lift = x.Named ? left * 0.9f : 0.05f + 0.04f * Mathf.Sin(time * 1.7f + n);
                bool holds = x.State == NamelessState.Cling;
                Facing facing = FigureRig.FacingOf((holds ? w.PlayerPos - x.Position : x.Facing).ToUnity());
                b.Rig.Show(b.Last + new Vector2(0, b.Rig.Lift), OrderAt(b.Last.y), new Pose { Facing = facing, Moving = gone > 1e-4f, Stride = b.Stride, Time = time + n * 0.7f, Reaching = holds || x.State == NamelessState.Come, Tending = x.State == NamelessState.Drift, Lean = x.State == NamelessState.Stunned ? 14 * Mathf.Sin(time * 18) : 0 });
                if (n == nameRings.Count) nameRings.Add(Lines.Make("Name " + n, farFx, bank.flat, DangerEdgeOrder + 1, true));
                LineRenderer ring = nameRings[n++];
                ring.enabled = known > 0.02f && x.State != NamelessState.Gone;
                if (!ring.enabled) continue;
                float r = Mathf.Lerp(0.85f, 0.32f, known);
                Lines.Ellipse(ring, b.Last, r, r * 0.71f, 0.04f + 0.04f * known, new Color(NameLight.r, NameLight.g, NameLight.b, 0.35f + 0.6f * known));
            }
            for (int i = n; i < crowd.Count; i++) { Away(crowd[i]); nameRings[i].enabled = false; }
        }

        void ShowKids(World w)
        {
            int n = 0;
            foreach (LampKid k in w.Kids)
            {
                if (k.Away) { if (n < kidBodies.Count) Away(kidBodies[n]); else BodyFor(kidBodies, n, k, "Kid", Wardrobe.LampKid(k.Which), k.Position.ToUnity(), out _).Rig.gameObject.SetActive(false); n++; continue; }
                DimBody b = BodyFor(kidBodies, n, k, "Kid", Wardrobe.LampKid(k.Which), k.Position.ToUnity(), out float gone);
                b.Rig.Tint(k.Held ? Color.Lerp(Color.white, ColdLamp, 0.5f + 0.4f * Mathf.Sin(time * 14)) : Color.white);
                b.Rig.Show(b.Last, OrderAt(b.Last.y), new Pose { Facing = FigureRig.FacingOf(k.Facing.ToUnity()), Moving = k.Moving && gone > 1e-4f, Stride = b.Stride, Time = time + n * 0.5f, Reaching = k.Held, Lean = k.Held ? 5 * Mathf.Sin(time * 20) : 0 });
                n++;
            }
            for (int i = n; i < kidBodies.Count; i++) Away(kidBodies[i]);
        }

        void NetherEvent(GameEvent e)
        {
            Vector2 at = e.Position.ToUnity(), chest = at + Vector2.up * Body;
            switch (e.Kind)
            {
                case EventKind.LampShaded: bits.Burst(Bit.Mist, 5, chest, 0.6f, 0.4f, 0.1f); break;
                case EventKind.LampBared: Wave(at, 1.2f, NameLight); break;
                case EventKind.PostLit: Wave(at, 3.4f, NameLight); bits.Burst(Bit.Gold, 30, at + Vector2.up * 1.25f, 1.8f, 1.1f, 0.12f); break;
                case EventKind.ColdNear: bits.Burst(Bit.Mist, 14, chest, 1, 0.8f, 0.18f); break;
                case EventKind.NetherFaint: bits.Burst(Bit.Mist, 30, chest, 1.4f, 1.1f, 0.24f); break;
                case EventKind.NamelessClings: case EventKind.KidHeld: bits.Burst(Bit.Mist, 12, chest, 1, 0.6f, 0.18f); shake = Mathf.Max(shake, 0.04f); break;
                case EventKind.NamelessShaken: bits.Burst(Bit.Mist, 12, chest, 2, 0.5f, 0.18f); break;
                case EventKind.NamelessCut: bits.Burst(Bit.Mist, 22, chest, 2.4f, 0.7f, 0.2f); Hit(0.03f, 0.04f); break;
                case EventKind.NameRemembered: Wave(at, 1.8f, NameLight); bits.Burst(Bit.Gold, 26, chest, 1.4f, 1.3f, 0.11f); break;
                case EventKind.KidFreed: bits.Burst(Bit.Gold, 8, chest, 1.2f, 0.5f, 0.1f); break;
                case EventKind.KidRan: bits.Burst(Bit.Mist, 14, chest, 1.8f, 0.6f, 0.16f); break;
                case EventKind.EscortEnded: Wave(at, 4, NameLight); break;
            }
        }
    }
}
