using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The way up the mountain. Every world has another map, so nothing of it is in the scene: it is laid out here whenever the place changes.</summary>
    public sealed partial class StageView
    {
        static readonly Color WoodSky = new Color(0.52f, 0.62f, 0.58f), HighSky = new Color(0.72f, 0.76f, 0.84f), CaveSky = new Color(0.42f, 0.40f, 0.50f), RiftSky = new Color(0.56f, 0.56f, 0.86f);
        Transform wilds;
        readonly Dictionary<Place, SpriteRenderer> wildGround = new Dictionary<Place, SpriteRenderer>();
        readonly Dictionary<string, SpriteRenderer> wildThings = new Dictionary<string, SpriteRenderer>();
        SpriteRenderer[] wildWood;
        SpriteRenderer foeBody, landingPost;
        LineRenderer lane, laneEdge;

        void MakeWilds(Transform people, Transform fx)
        {
            wilds = new GameObject("Wilds only").transform;
            wilds.SetParent(transform, false);
            WildsDef d = flow.World.Wilds;
            int most = 0;
            foreach (var kv in d.Places) { wildGround[kv.Key] = bank.Make("ground_" + kv.Key.ToString().ToLowerInvariant(), wilds, GroundOrder); most = Mathf.Max(most, kv.Value.Columns); }
            wildWood = new SpriteRenderer[most];
            for (int i = 0; i < most; i++) wildWood[i] = bank.Make("wild_tree", wilds, 0);
            landingPost = bank.Make("wild_post", landing, OrderAt(d.LandingGate.Y));
            landingPost.transform.localPosition = d.LandingGate.ToUnity() + new Vector2(0.35f, 0.25f);
            foeBody = bank.Make("foe_boar", people, 0);
            foeBody.enabled = false;
            lane = Lines.Make("Charge lane", fx, bank.flat, DangerFillOrder + 1, false);
            laneEdge = Lines.Make("Where it bursts", fx, bank.flat, DangerEdgeOrder + 1, true);
            lane.enabled = laneEdge.enabled = false;
            MakePier(fx);
            MakePlain();
            MakeCoast(people);
            MakeTown(people, fx);
            MakeSky(fx);
            MakeVeins(people, fx);
            MakeHerbs(people, fx);
            MakeHaul(people);
            MakeGreats(people, fx);
            MakeFeud(people, fx);
            MakeSoul(people, fx);
            MakeSpells(people, fx);
            MakeBeasts(people, fx);
            MakeMount(people, fx);
            MakeNether(people, fx);
            MakeDream(people, fx);
            MakeMarket(people);
            MakeArena(people, fx);
            MakeRoad(people); MakeTent(people);
            MakeAdepts(people, fx);
            MakeTerrain(people, fx);
            MakeStele(people);
            MakeHome(people);
            MakeAngling();
        }

        /// <summary>Never stretched: a wide foot gets a picture of its own.</summary>
        static string WoodOf(Place p, int i, float radius) =>
            p == Place.Forest ? i % 3 == 0 ? "wild_tree" : "wild_tree_" + i % 3 : p == Place.Slope ? radius > 0.7f ? "wild_rock_1" : "wild_rock" : p == Place.Pier ? "wild_mooring" : p == Place.Dream ? "dream_post_" + i % 4 : (p == Place.Cave ? "wild_stone" : "wild_shard") + (i % 2 == 1 ? "_1" : "");
        Color WildSky(Place p) => p == Place.Dream ? DreamSky : p == Place.Market ? DenSky : p == Place.Arena ? PlainSky : p == Place.Forest ? WoodSky : p == Place.Slope ? HighSky : p == Place.Cave ? CaveSky : p == Place.Plain ? PlainSky : p == Place.Coast ? CoastSky : p == Place.Town ? TownLight(flow.World.Darkness) : p == Place.Sky ? CloudSky : p == Place.Mount ? Color.Lerp(HillSky, HillNight, hillDark) : p == Place.Nether ? NetherSky : p == Place.Pier ? PierSky : RiftSky;

        /// <summary>Called after the place or the whole world has changed.</summary>
        void ResetWilds(World w)
        {
            wilds.gameObject.SetActive(w.InWilds);
            HidePier();
            ResetPlain(w);
            boat.gameObject.SetActive(!w.OnRiver && !w.InWilds);
            if (w.InWilds) foreach (Transform r in reeds) r.gameObject.SetActive(false);
            foeBody.enabled = lane.enabled = laneEdge.enabled = false;
            ferryman.gameObject.SetActive(!w.InWilds);
            for (int i = 0; i < finds.Count; i++)
            {
                if (finds[i] == null || w.Spots[i].Def.Nook < 0) continue;
                Vector2 at = w.SpotAt(w.Spots[i]).ToUnity();
                finds[i].transform.localPosition = at;
                finds[i].sortingOrder = OrderAt(at.y);
            }
            if (!w.InWilds) return;
            foreach (var g in wildGround) g.Value.enabled = g.Key == w.Place;
            WildMap m = w.Map(w.Place);
            for (int i = wildWood.Length; i < m.Solid.Count; i++) { System.Array.Resize(ref wildWood, m.Solid.Count); wildWood[i] = bank.Make("wild_tree", wilds, 0); }
            for (int i = 0; i < wildWood.Length; i++)
            {
                wildWood[i].enabled = i < m.Solid.Count && !w.SetApart; // down there everything solid has a picture of its own
                if (!wildWood[i].enabled) continue;
                wildWood[i].sprite = bank.Get(w.InLand ? w.LandMap.Props[i] : WoodOf(w.Place, i, m.Solid[i].Radius));
                wildWood[i].flipX = w.InLand && w.LandMap.Props[i] == "sky_gatepost" ? m.Solid[i].Position.X > w.LandMap.Ground.Points[SkyDef.Gate].X : i % 2 == 1 && (!w.InLand || (w.AtCoast ? CoastGround.Turns(w.LandMap.Props[i]) : w.InTown ? TownGround.Turns(w.LandMap.Props[i]) : w.AtSky ? IslePainter.Turns(w.LandMap.Props[i]) : w.AtMount ? MountGround.Turns(w.LandMap.Props[i]) : w.AtNether ? NetherGround.Turns(w.LandMap.Props[i]) : PlainGround.Turns(w.LandMap.Props[i])));
            }
            foreach (SpriteRenderer r in wildThings.Values) r.enabled = false;
            if (w.SetApart) return;
            foreach (var g in m.Gates) Thing("gate." + g.Key, g.Value);
            if (!w.InLand) foreach (var p in m.Points) if (p.Key != "lair") Thing(p.Key, p.Value);
            ShowWilds(w);
        }

        void Thing(string id, Core.Vec2 at)
        {
            if (!wildThings.TryGetValue(id, out SpriteRenderer r)) wildThings[id] = r = bank.Make("wild_post", wilds, 0);
            r.transform.localPosition = at.ToUnity() + new Vector2(0, 0.2f);
            r.sortingOrder = id == "seat" ? StainOrder + 1 : OrderAt(at.Y + 0.2f);
            r.enabled = true;
        }

        void ShowWilds(World w)
        {
            if (!w.InWilds) return;
            if (w.AtPier) { ShowPier(w); return; }
            if (w.SetApart) return; // see MarketView and ArenaView
            if (w.Dreaming) { wildThings["gate.Plain"].enabled = false; return; } // its ways on are drawn by ShowDream
            WildMap m = w.Map(w.Place);
            foreach (Place to in m.Gates.Keys)
                wildThings["gate." + to].sprite = bank.Get(to == Place.Cave ? w.CaveOpen ? "wild_door_open" : "wild_door" : to == Place.Rift ? w.RiftOpen ? "wild_rift" : "wild_rift_shut" : w.AtSky ? "sky_updraft" + Frame(3, 7) : "wild_post");
            if (w.InLand) { ShowLairs(w); ShowCoast(w); ShowTown(w); return; } // its landmarks are made of solid things, drawn with the rest
            foreach (string p in m.Points.Keys)
            {
                if (p == "lair") continue;
                SpriteRenderer r = wildThings[p];
                r.sprite = bank.Get(p == "root" && w.Root != RootState.Growing ? "wild_root_gone" : p == "event" ? "wild_event_" + w.ForestEvent : "wild_" + p);
                if (p == "event") r.enabled = !w.EventDone || w.ForestEvent == 1;
                if (p == "heart") { r.enabled = !w.Heard.Contains("rift_gift") && !(w.InTrial && w.InRift); r.transform.localScale = Vector3.one * (1 + 0.04f * Mathf.Sin(time * 2)); }
            }
        }

        /// <summary>A beast or the guardian. One's own reflection is drawn as a person, see ShowShade.</summary>
        void ShowFoe(World w)
        {
            string body = w.ShadeHere && w.Foe.Id != "shade" && w.Foe.Id != "mirror" && w.Foe.Id != World.Bandit && !w.RoadDuelling && w.ArenaFoe == null && w.RivalId == null && !w.Foe.Id.StartsWith("rival.", System.StringComparison.Ordinal) ? "foe_" + w.Foe.Id.Replace('.', '_') : null;
            foeBody.enabled = body != null;
            if (body == null) return;
            if (w.FightsGreat) { ShowGreatBody(w); return; }
            foeBody.flipX = false;
            foeBody.sprite = bank.Get(w.FightsWarden ? WardenBody(w) : body);
            Vector2 at = w.ShadePos.ToUnity();
            float left = Mathf.Abs(w.ShadeFacing.X) > 0.1f ? Mathf.Sign(w.ShadeFacing.X) : 1, breath = Mathf.Sin(time * (w.Shade == ShadePhase.Idle ? 1.6f : 5));
            bool raised = w.Shade == ShadePhase.Telegraph, floats = w.Foe.Move == "burst";
            foeBody.transform.localPosition = at + new Vector2(raised ? Mathf.Sin(time * 60) * 0.03f : 0, floats ? 0.12f + 0.08f * breath : 0);
            foeBody.transform.localScale = new Vector3(left, 1 + 0.03f * breath + (raised ? 0.08f : 0), 1);
            foeBody.sortingOrder = OrderAt(at.y);
            foeBody.color = w.Shade == ShadePhase.Idle ? new Color(0.7f, 0.7f, 0.76f) : w.Shade == ShadePhase.Recover ? new Color(0.82f, 0.82f, 0.9f) : Color.white;
        }

        /// <summary>The lane of a charge, or the circle of a burst. Returns false for a blow that is a fan like any other.</summary>
        bool ShowWildDanger(World w)
        {
            lane.enabled = laneEdge.enabled = false;
            if (w.FightsWarden) return ShowWardenDanger(w);
            thread.enabled = tide.enabled = floodView.enabled = false;
            if (w.FightsGreat) return ShowGreatDanger(w);
            foreach (LineRenderer r in aimRings) r.enabled = false;
            if (ShowAdeptDanger(w)) return true;
            if (w.Shade != ShadePhase.Telegraph && w.Shade != ShadePhase.Rush || w.Foe.Move != "charge" && w.Foe.Move != "burst") return false;
            float done = w.Shade == ShadePhase.Rush ? 1 : Mathf.Clamp01(w.ShadeElapsedMs / (float)w.Foe.TelegraphMs);
            var warm = new Color(1, 0.56f, 0.22f);
            if (w.Foe.Move == "charge")
            {
                if (w.Shade == ShadePhase.Rush) return true;
                lane.positionCount = 2;
                lane.SetPosition(0, w.ShadePos.ToUnity());
                lane.SetPosition(1, w.ShadePos.ToUnity() + w.ShadeFacing.ToUnity() * w.Foe.Range);
                lane.startWidth = lane.endWidth = 2 * (w.RushReach - tuning.PlayerRadius);
                lane.startColor = lane.endColor = new Color(warm.r, warm.g, warm.b, 0.18f + 0.3f * done);
                lane.enabled = true;
                return true;
            }
            Lines.Ellipse(laneEdge, w.ShadeAim.ToUnity(), w.Foe.Range, w.Foe.Range, 0.04f + 0.06f * done, new Color(1, 0.7f + 0.25f * done, 0.3f + 0.5f * done));
            return true;
        }
    }
}
