using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Whoever is met on the road, what they have with them, and what comes at them. Reads the meeting and changes nothing in it.</summary>
    public sealed partial class StageView
    {
        static readonly Color GraceLight = new Color(1, 0.84f, 0.46f), GrudgeLight = new Color(0.92f, 0.32f, 0.34f), DebtLight = new Color(0.62f, 0.70f, 0.86f), BondLight = new Color(1, 0.62f, 0.72f);
        FigureRig[] wayfarers;
        Vector2[] wayfarerLast;
        float[] wayfarerStride;
        Transform roadRoot;
        readonly List<SpriteRenderer> roadThings = new List<SpriteRenderer>();
        int roadUsed;
        float roadAir;
        RoadMeeting roadOf;

        void MakeRoad(Transform people)
        {
            roadRoot = people;
            wayfarers = new FigureRig[3];
            wayfarerLast = new Vector2[wayfarers.Length];
            wayfarerStride = new float[wayfarers.Length];
            for (int i = 0; i < wayfarers.Length; i++) { wayfarers[i] = FigureRig.Create(bank, "Wayfarer " + i, people); wayfarers[i].gameObject.SetActive(false); }
        }

        SpriteRenderer RoadThing(string picture, Vector2 at, int order, bool lit = true)
        {
            if (roadUsed == roadThings.Count) roadThings.Add(bank.Make(picture, roadRoot, 0));
            SpriteRenderer r = roadThings[roadUsed++];
            r.sharedMaterial = lit ? bank.lit : bank.unlit;
            r.color = Color.white;
            Put(r, picture, at, order);
            return r;
        }

        Look DressOf(World w, string look) => look == "player" ? Wardrobe.Player(flow.Catalog, flow.Session.Appearance, w) : Wardrobe.Wayfarer(look);

        void ShowRoad(World w, float dt)
        {
            roadUsed = 0;
            RoadMeeting m = w.Road != null && w.Road.Land == w.Place ? w.Road : null;
            bool other = m != roadOf;
            roadOf = m;
            for (int i = 0; i < wayfarers.Length; i++)
            {
                RoadPerson p = m != null && i < m.People.Count ? m.People[i] : null;
                bool here = p != null && !p.Hidden, came = here && !wayfarers[i].gameObject.activeSelf;
                if (wayfarers[i].gameObject.activeSelf != here) wayfarers[i].gameObject.SetActive(here);
                if (!here) continue;
                Vector2 at = p.Position.ToUnity();
                bool jump = came || snap || other;
                Vector2 before = jump ? at : wayfarerLast[i];
                wayfarerLast[i] = Vector2.Lerp(before, at, jump ? 1 : 1 - Mathf.Exp(-22 * Time.deltaTime));
                float gone = Vector2.Distance(before, wayfarerLast[i]);
                wayfarerStride[i] += gone * 4.2f;
                Look look = DressOf(w, p.Def.Look);
                wayfarers[i].Dress(look);
                bool down = p.Down || p.Def.Pose == "lie", sits = !down && !p.Moving && (p.Def.Pose == "sit" || p.Def.Pose == "deal");
                Facing facing = FigureRig.FacingOf(p.Facing.ToUnity());
                wayfarers[i].Show(wayfarerLast[i], OrderAt(wayfarerLast[i].y), new Pose
                {
                    Facing = facing, Moving = p.Moving && gone > 1e-4f, Stride = wayfarerStride[i], Time = time + i * 1.7f, Fallen = p.Def.Pose == "lie" ? 1 : 0, Seated = sits || p.Down,
                    HasBlade = look.Weapon != null && !down && !sits, BladeAngle = Puppet.RestAngle(facing), Tending = !p.Moving && (p.Def.Pose == "busy" || p.Def.Pose == "deal")
                });
            }
            if (m != null) { ShowBelongings(w, m); ShowMotes(w, m, dt); }
            for (int i = roadUsed; i < roadThings.Count; i++) roadThings[i].enabled = false;
        }

        void ShowBelongings(World w, RoadMeeting m)
        {
            Vector2 first = m.People[0].Def.Pose == "stand" && m.Phase != RoadPhase.Waiting ? m.At.ToUnity() : wayfarerLast[0];
            void Beside(string picture, float x, float y) => RoadThing(picture, first + new Vector2(x, y), OrderAt(first.y + y));
            switch (m.Story.Id + "." + m.Act.Id)
            {
                case "cups.1": case "cups.2": case "cups.3": case "cupsagain.1": ShowBowls(w, m); break;
                case "sitter.1": Beside("road_sign", 0.95f, -0.1f); Beside("road_parcel", -0.7f, 0.05f); break;
                case "sitter.2l": first = wayfarerLast[1]; Beside("road_sign", 0.95f, -0.1f); break;
                case "sitter.2p": Beside("road_tea", 0.9f, 0.05f); break;
                case "fruit.1": Beside("road_baskets", 0, -0.42f); break;
                case "fruit.2c": Beside("road_baskets_empty", 0, -0.42f); break;
                case "fruit.late": Beside("road_baskets_last", 0, -0.42f); break;
                case "kid.2w": Beside("road_mound", 0.95f, 0.15f); break;
                case "bag.1": Beside("road_parcel", 0.75f, 0.12f); break;
                case "face.late": Beside("road_shrine", 1.05f, 0.15f); break;
                case "umbrella.1":
                    if (m.Phase == RoadPhase.Waiting) RoadThing("road_umbrella", wayfarerLast[0] + new Vector2(0.12f, 1.05f), OrderAt(wayfarerLast[0].y) + 1);
                    break;
                case "umbrella.3":
                    if (m.Phase == RoadPhase.Waiting && bits.Range(0, 1) < 0.35f) bits.Spawn(Bit.Splash, first + new Vector2(bits.Range(-3.4f, 3.4f), bits.Range(0.6f, 3.6f)), new Vector2(-0.6f, -5), 0.4f, 0.09f);
                    break;
            }
        }

        void ShowBowls(World w, RoadMeeting m)
        {
            Vector2 middle = m.People[0].Position.ToUnity() + new Vector2(0, -0.95f);
            bool played = m.Doing != null && m.Doing.Play == RoadPlay.Cups;
            RoadThing("road_mat", middle, GroundOrder + 2);
            int at = OrderAt(middle.y) + 1;
            if (!played) { for (int i = 0; i < 3; i++) RoadThing("road_bowl", middle + new Vector2((i - 1) * 0.8f, 0), at); RoadThing("road_pebble", middle + new Vector2(0.4f, -0.12f), at + 1); return; }
            for (int i = 0; i < 3; i++)
            {
                Vector2 p = w.BowlAt(i).ToUnity();
                bool has = m.Bowls[i] == m.Pebble, up = m.Lifted == i || w.PebbleShown && has;
                if (has && (up || w.Gazing)) { SpriteRenderer s = RoadThing("road_pebble", p + new Vector2(0, -0.05f), up ? at : at + 3); if (!up) s.color = new Color(0.7f, 1, 0.9f, 0.55f); }
                RoadThing("road_bowl", p + new Vector2(0, up ? 0.36f : 0), at + 1 + (p.y < middle.y - 0.02f ? 1 : 0));
            }
            if (m.Pebble < 0 && (m.Lifted == 3 || w.Gazing)) RoadThing("road_pebble", m.People[0].Position.ToUnity() + new Vector2(m.Lifted == 3 ? -0.35f : -0.2f, m.Lifted == 3 ? -0.3f : 0.42f), at + 4).color = m.Lifted == 3 ? Color.white : new Color(0.7f, 1, 0.9f, 0.55f);
        }

        void ShowMotes(World w, RoadMeeting m, float dt)
        {
            foreach (RoadMote o in m.Motes)
            {
                float gone = o.GoneMs == 0 ? 0 : Mathf.Clamp01((w.TimeMs - o.GoneMs) / 350f);
                Vector2 at = o.Position.ToUnity() + new Vector2(0, 0.5f + 0.06f * Mathf.Sin(time * 6 + o.Position.X));
                SpriteRenderer r = RoadThing("road_mote", at, OrderAt(o.Position.Y) + 2, false);
                r.color = new Color(1, 1, 1, 1 - gone);
                if (dt > 0 && gone == 0 && bits.Range(0, 1) < 0.25f) bits.Spawn(Bit.Shade, at, new Vector2(bits.Range(-0.2f, 0.2f), 0.5f), 0.5f, 0.2f);
            }
            if (dt <= 0 || m.Story.Id != "sitter" || m.Phase == RoadPhase.Over || m.Act.Id != "1" && m.Act.Id != "2l") return;
            for (roadAir += dt * 9; roadAir > 1; roadAir--) { float a = bits.Range(0, Mathf.PI * 2); bits.Spawn(Bit.Qi, wayfarerLast[m.Act.Id == "1" ? 0 : 1] + new Vector2(Mathf.Cos(a) * 0.8f, 0.2f + Mathf.Sin(a) * 0.35f), new Vector2(-Mathf.Cos(a) * 0.4f, 0.7f), 0.9f, 0.08f); }
        }

        static Color LightOf(string kind) => kind == "grace" ? GraceLight : kind == "grudge" ? GrudgeLight : kind == "debt" ? DebtLight : BondLight;

        void RoadEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity(), body = at + Vector2.up * Body;
            switch (e.Kind)
            {
                case EventKind.RoadStumbled: bits.Burst(Bit.Mist, 8, at, 1.2f, 0.5f, 0.16f); break;
                case EventKind.RoadCut: bits.Burst(Bit.Spark, 8, body, 1.6f, 0.4f, 0.2f); shake = Mathf.Max(shake, 0.05f); break;
                case EventKind.MoteCame: bits.Burst(Bit.Shade, 5, at + Vector2.up * 0.5f, 0.8f, 0.6f, 0.2f); break;
                case EventKind.MoteCut: bits.Burst(Bit.Shade, 10, at + Vector2.up * 0.5f, 2, 0.4f, 0.18f); bits.Burst(Bit.Qi, 6, at + Vector2.up * 0.5f, 1.6f, 0.6f, 0.09f); break;
                case EventKind.MoteStruck: Wave(at, 1.4f, GrudgeLight); bits.Burst(Bit.Shade, 14, body, 1.4f, 0.7f, 0.26f); shake = Mathf.Max(shake, 0.07f); break;
                case EventKind.BowlLifted: bits.Burst(Bit.Mist, 4, at, 0.6f, 0.4f, 0.1f); break;
                case EventKind.ThreadTied: Wave(at, 1.6f, LightOf(e.Tag)); break;
                case EventKind.ThreadLoosed: Wave(at, 2.6f, LightOf(e.Tag)); if (e.Tag == "grace") bits.Burst(Bit.Gold, 14, body, 1.6f, 0.9f, 0.1f); break;
                case EventKind.GraceShielded: Wave(at, 2.4f, GraceLight); bits.Burst(Bit.Gold, 24, body, 2.4f, 0.9f, 0.12f); break;
            }
        }
    }
}
