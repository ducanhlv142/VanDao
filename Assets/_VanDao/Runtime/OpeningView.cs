using UnityEngine;
using UnityEngine.Rendering.Universal;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The night crossing and the long dock after it. The boat stands still and the river goes past; nothing here decides anything.</summary>
    public sealed partial class StageView
    {
        const float WaterTile = 24, BankTile = 48, FarY = 7.5f, RedY = 7.5f;
        static readonly Vector2 NoWhere = new Vector2(0, -90);
        /// <summary>What stands on the longer part of the dock, in the order of the data.</summary>
        static readonly string[] DockWood = { "dock_crates", "dock_crates", "dock_hoist", "dock_post", "dock_post" }, DeckWood = { "ferry_mast", "ferry_crates", "ferry_barrel" };
        static readonly Vector2 StoreAt = new Vector2(25.3f, 8.5f), SecondBoat = new Vector2(20.4f, 9.7f);

        Transform river, redBoat, pier, dockBoat;
        readonly Transform[] stream = new Transform[3], farBank = new Transform[2], nearBank = new Transform[2];
        SpriteRenderer deckLamp, redLamp, line, grave, sitter;
        Light2D deckLight, redLight;
        FigureRig stranger;
        float gone, drift = 1, foam, sits, strangerFor, gutters, lungeDust;
        Vector2 strangerAt, spokenAt;
        bool hisWords;

        /// <summary>Over the head of whoever is speaking.</summary>
        public Vector2 BarkAt => hisWords ? DuelistHead : spokenAt + new Vector2(0, 1.86f);
        /// <summary>How wide the ground is that the picture may show.</summary>
        float Wide(World w) => w.InLand || w.AtLanding ? w.Floor.X : tuning.Width;
        static float OnPixel(float v) => Mathf.Round(v * PixelScreen.PerUnit) / PixelScreen.PerUnit;

        void MakeRiver(OpeningDef o)
        {
            if (o.DeckSolid.Count != DeckWood.Length) throw new DataException("The deck has " + o.DeckSolid.Count + " solid things but " + DeckWood.Length + " pictures.");
            river = new GameObject("River only").transform;
            river.SetParent(transform, false);
            for (int i = 0; i < stream.Length; i++) stream[i] = bank.Make("river_water", river, GroundOrder).transform;
            for (int i = 0; i < 2; i++) { farBank[i] = bank.Make("river_far", river, GroundOrder + 2).transform; nearBank[i] = bank.Make("river_near", river, OrderAt(-2.2f)).transform; }
            pier = bank.Make("river_pier", river, GroundOrder + 10).transform;
            bank.Make("ferry", river, GroundOrder + 20);
            for (int i = 0; i < DeckWood.Length; i++) bank.Make(DeckWood[i], river, OrderAt(o.DeckSolid[i].Position.Y)).transform.localPosition = o.DeckSolid[i].Position.ToUnity();
            bank.Make("ferry_rail", river, OrderAt(2.6f)).transform.localPosition = new Vector2(9, 2.6f);

            Vector2 lamp = o.Lantern.ToUnity() + new Vector2(0, 0.25f);
            deckLamp = Lamp(river, lamp, OrderAt(lamp.y));
            deckLight = Glow(river, lamp + new Vector2(0.28f, 0.7f), 6.4f, new Color(1, 0.72f, 0.40f));
            Lamp(pier, new Vector2(-1.1f, 1.7f), OrderAt(6));
            Glow(pier, new Vector2(-0.82f, 2.4f), 5, new Color(1, 0.72f, 0.40f)).intensity = 1.3f;
            redBoat = new GameObject("Red boat").transform;
            redBoat.SetParent(river, false);
            bank.Make("boat", redBoat, GroundOrder + 12).color = new Color(0.55f, 0.45f, 0.50f);
            redLamp = Lamp(redBoat, new Vector2(0.1f, -0.1f), GroundOrder + 13);
            redLamp.color = new Color(1, 0.36f, 0.30f);
            redLight = Glow(redBoat, new Vector2(0.4f, 0.7f), 4.6f, new Color(1, 0.22f, 0.16f));
            stranger = FigureRig.Create(bank, "Nobody", transform);
            stranger.Dress(Wardrobe.Self("sex.male", "face.gentle", "skin_tone.fair", "hair.half_up", "build.even", "outer.wide_sleeve"));
            stranger.gameObject.SetActive(false);
        }

        SpriteRenderer Lamp(Transform parent, Vector2 at, int order)
        {
            bank.Make("lamp_post", parent, order).transform.localPosition = at;
            SpriteRenderer l = bank.Make("lantern_lit", parent, order + 1, false);
            l.transform.localPosition = at + new Vector2(0.285f, 1.2f);
            return l;
        }

        Light2D Glow(Transform parent, Vector2 at, float radius, Color c)
        {
            Light2D l = Instantiate(playerLight, parent);
            l.transform.localPosition = at;
            l.pointLightOuterRadius = radius;
            l.color = c;
            return l;
        }

        /// <summary>The yard's columns come with the scene. Everything further along the dock is put here, so both kinds stand in one list, in the order of the data.</summary>
        void MakeDock(DockDef d)
        {
            int first = tuning.Columns.Count;
            if (d.Solid.Count != first + DockWood.Length) throw new DataException("The dock has " + (d.Solid.Count - first) + " solid things but " + DockWood.Length + " pictures.");
            System.Array.Resize(ref columns, d.Solid.Count);
            for (int i = first; i < columns.Length; i++) columns[i] = bank.Make(DockWood[i - first], landing, OrderAt(d.Solid[i].Position.Y));
            line = bank.Make("dock_line", landing, GroundOrder + 3);
            line.transform.localPosition = new Vector2(OnPixel(d.LineX), 0.3f);
            bank.Make("dock_store", landing, OrderAt(StoreAt.y)).transform.localPosition = StoreAt;
            grave = bank.Make("dock_grave", landing, OrderAt(d.Grave.Y));
            grave.transform.localPosition = d.Grave.ToUnity();
            sitter = bank.Make("past_father", landing, OrderAt(d.Grave.Y + 0.1f));
            sitter.transform.localPosition = d.Grave.ToUnity() + new Vector2(1.15f, 0.1f);
            dockBoat = bank.Make("boat", landing, OrderAt(SecondBoat.y)).transform;
            Vector2 post = new Vector2(21.7f, 8.2f);
            Lamp(landing, post, OrderAt(post.y));
            Glow(landing, post + new Vector2(0.28f, 0.7f), 5.2f, new Color(1, 0.72f, 0.40f)).intensity = 1.35f;
        }

        void ResetOpening(World w)
        {
            strangerFor = gutters = sits = 0;
            stranger.gameObject.SetActive(false);
            drift = w.BoatHeld ? 0 : 1;
            pier.localPosition = NoWhere;
        }

        void ReadOpening(GameEvent e, Vector2 at)
        {
            World w = flow.World;
            switch (e.Kind)
            {
                case EventKind.BoatSeized: shake = Mathf.Max(shake, 0.22f); for (int i = 0; i < 26; i++) Spray(new Vector2(2 + i * 0.55f, i % 2 == 0 ? 1.6f : 6.8f), 3); break;
                case EventKind.ShadeCame when w.OnRiver: for (int i = 0; i < 12; i++) Spray(at + new Vector2(bits.Range(-0.5f, 0.5f), 0), 2); shake = Mathf.Max(shake, 0.08f); break;
                case EventKind.RiverSaved:
                    strangerAt = Vector2.Lerp(w.PlayerPos.ToUnity(), at, 0.4f);
                    strangerFor = e.Tag == "small" ? 0 : 1.5f; // too small to be seen over the water it throws up
                    Hit(0.16f, 0.2f);
                    for (int i = 0; i < 16; i++) Spray(at + new Vector2(bits.Range(-0.7f, 0.7f), 0), 2);
                    break;
                case EventKind.LampGutters: gutters = w.Opening.Dock.GutterMs / 1000f; break;
                case EventKind.LampOut: gutters = 0; break;
                case EventKind.DuelistLunged: bits.Burst(Bit.Mist, 10, at + Vector2.up * 0.15f, 1.1f, 0.4f, 0.16f); shake = Mathf.Max(shake, 0.03f); break;
            }
        }

        void Spray(Vector2 at, int drops) { for (int i = 0; i < drops; i++) bits.Spawn(Bit.Splash, at + new Vector2(bits.Range(-0.3f, 0.3f), bits.Range(-0.1f, 0.35f)), Vector2.zero, bits.Range(0.25f, 0.6f), bits.Range(0.2f, 0.5f)); }

        void ShowRiver(World w, float dt)
        {
            if (!w.OnRiver) return;
            // She rows, hands hold on, and at last she lets it run in.
            float near = w.Beat == RiverBeat.Near ? Mathf.Clamp01(w.BeatElapsedMs / (float)w.Opening.LandAfterMs) : 0;
            drift = Mathf.MoveTowards(drift, w.BoatHeld ? 0 : 1 - near, dt * (w.BoatHeld ? 4 : 0.6f));
            gone += drift * dt;
            for (int i = 0; i < stream.Length; i++) stream[i].localPosition = new Vector3(OnPixel(Mathf.Repeat(gone * 0.9f, WaterTile) + (i - 1) * WaterTile - 8), 0, 0);
            for (int i = 0; i < 2; i++)
            {
                farBank[i].localPosition = new Vector3(OnPixel(Mathf.Repeat(gone * 0.45f + 24, BankTile) + (i - 1) * BankTile - 8), FarY, 0);
                nearBank[i].localPosition = new Vector3(OnPixel(Mathf.Repeat(gone * 1.9f, BankTile) + (i - 1) * BankTile - 8), -2.2f, 0);
            }
            pier.localPosition = w.Beat == RiverBeat.Near ? new Vector3(OnPixel(Mathf.Lerp(-8, 0.1f, 1 - (1 - near) * (1 - near))), 4.1f, 0) : (Vector3)NoWhere;
            for (foam += dt * drift; foam > 0.05f; foam -= 0.05f) Spray(new Vector2(bits.Range(0.4f, 3.2f), bits.Range(0, 1) > 0.4f ? 1.9f : 6.7f), 1);
            if (w.Beat == RiverBeat.Gripped && Heavy && bits.Range(0, 1) < dt * 9) Spray(w.Opening.Climbs[(int)bits.Range(0, w.Opening.Climbs.Count - 0.01f)].ToUnity(), 2); // somebody feels along the side

            deckLamp.sprite = bank.Get(w.LanternCovered ? "lantern_dark" : "lantern_lit");
            deckLamp.sharedMaterial = w.LanternCovered ? bank.lit : bank.unlit;
            deckLamp.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 1.3f) * 7);
            deckLight.intensity = w.LanternCovered ? 0 : 1.4f * (0.94f + 0.06f * Mathf.Sin(time * 6.1f));
            deckLight.enabled = redLight.enabled = Heavy;
            redBoat.gameObject.SetActive(w.RedInSight);
            if (w.RedInSight) redBoat.localPosition = new Vector3(Mathf.Lerp(tuning.Width + MarginX + 2, -MarginX - 2, w.RedBoat), RedY + Mathf.Sin(time * 1.1f) * 0.05f, 0);
            redLight.intensity = 1.5f;
        }

        /// <summary>Whoever stood up, on the river or anywhere else.</summary>
        void ShowStranger(World w, float dt)
        {
            strangerFor -= dt;
            stranger.gameObject.SetActive(strangerFor > 0);
            if (strangerFor <= 0) return;
            stranger.Tint(new Color(0.02f, 0.03f, 0.07f, Mathf.Clamp01(strangerFor / 0.7f) * 0.85f)); // an outline and nothing more
            stranger.Show(strangerAt, OrderAt(strangerAt.y), new Pose { Facing = FigureRig.FacingOf(w.ShadePos.ToUnity() - strangerAt), Time = 1 });
        }

        void ShowDock(World w, float dt)
        {
            if (!w.AtLanding) return;
            line.enabled = w.Storied;
            line.color = new Color(1, 1, 1, w.HoldsDock ? 1 : 0.45f);
            grave.enabled = w.Storied;
            grave.sprite = bank.Get(w.PastHow != null ? "dock_grave_" + w.PastHow : w.Heard.Contains("grave_took") ? "dock_grave_bare" : "dock_grave");
            // Whoever sits beside it comes and goes slowly, and is never quite there.
            sits = Mathf.MoveTowards(sits, w.SitsByGrave ? 1 : 0, dt * 0.7f);
            sitter.enabled = sits > 0 && w.Origin != null;
            if (sitter.enabled)
            {
                sitter.sprite = bank.Get(w.Origin.Id switch { "boat_child" => "past_father", "fallen_disciple" => "past_master", _ => "past_mother" });
                sitter.color = new Color(1, 1, 1, sits * (0.62f + 0.08f * Mathf.Sin(time * 1.7f)));
            }
            dockBoat.localPosition = SecondBoat + Vector2.up * (Mathf.Sin(time * 1.1f + 2) * 0.045f);
        }

        /// <summary>How much of the light is left while the wind has hold of it, and how far the lantern is thrown.</summary>
        float Gust(float dt, ref float sway)
        {
            if (gutters <= 0) return 1;
            gutters -= dt;
            sway = -22 + Mathf.Sin(time * 17) * 16;
            if (bits.Range(0, 1) < dt * 30) bits.Spawn(Bit.Mist, tuning.Lamp.ToUnity() + new Vector2(bits.Range(-0.4f, 1.2f), bits.Range(0.3f, 1.8f)), new Vector2(-2.6f, -0.2f), 0.5f, 0.2f);
            return 0.45f + 0.4f * Mathf.Abs(Mathf.Sin(time * 23));
        }

        /// <summary>He points along his sabre, then he is behind it.</summary>
        void PoseLunge(World w, ref Pose p, float aim, float dt)
        {
            bool raises = w.Duelist == DuelistState.Telegraph && w.HisMove == DuelistMove.Lunge, runs = w.Duelist == DuelistState.Lunge;
            if (!raises && !runs) return;
            float k = raises ? Mathf.Min(1, w.DuelistElapsedMs / 300f) : 1;
            p.Reaching = true;
            p.BladeAngle = aim;
            p.Twist = raises ? -0.8f * k : 0.9f;
            p.Lean = Mathf.Sign(w.DuelistFacing.X) * (raises ? -6 * k : 14);
            for (lungeDust += runs ? dt : 0; lungeDust > 0.03f; lungeDust -= 0.03f) bits.Spawn(Bit.Mist, duelistAt + new Vector2(0, 0.1f), -w.DuelistFacing.ToUnity() * 0.6f, 0.4f, 0.16f);
        }

        /// <summary>The way he is going to come, as wide as he is dangerous. True when he is about to.</summary>
        bool ShowLungeLane(World w)
        {
            if (w.Duelist != DuelistState.Telegraph || w.HisMove != DuelistMove.Lunge) return false;
            float done = Mathf.Clamp01(w.DuelistElapsedMs / (float)w.DuelistTelegraphMs), half = w.RushReach - tuning.PlayerRadius;
            Vector2 ahead = w.DuelistFacing.ToUnity(), side = new Vector2(-ahead.y, ahead.x) * half, end = duelistAt + ahead * Reach(duelistAt, AngleOf(w.DuelistFacing), w.Opening.Dock.LungeRange);
            lane.positionCount = 2;
            lane.SetPosition(0, duelistAt);
            lane.SetPosition(1, end);
            lane.startWidth = lane.endWidth = 2 * half;
            lane.startColor = lane.endColor = new Color(1, 0.56f, 0.22f, 0.18f + 0.3f * done);
            lane.enabled = true;
            foreach (LineRenderer edge in new[] { dangerShade, dangerEdge }) { edge.positionCount = 4; edge.SetPositions(new Vector3[] { duelistAt + side, end + side, end - side, duelistAt - side }); }
            return true;
        }
    }
}
