using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VanDao.Core;

namespace VanDao
{
    /// <summary>
    /// Draws one fight at Ben Tro. Reads the world and its events, never writes to them, and uses its own random numbers.
    /// The still objects are placed in the scene by the editor setup; people, effects and danger signals are made here.
    /// </summary>
    public sealed partial class StageView : MonoBehaviour
    {
        public const int GroundOrder = -1000, RippleOrder = -900, StainOrder = -600, ShadowOrder = -500, DangerFillOrder = -400,
            ArcOrder = 1600, ParticleOrder = 1650, SwordOrder = 1700, WeatherOrder = 1800, DangerEdgeOrder = 2000, ShapeOrder = 2100; // what stands up takes 0 to about 1200, for the plain is that deep
        public const float HalfHeight = 900f / 84 / 2, MarginX = 6, Nearest = 0.5f, Farthest = 1.3f;
        const int MaxStains = 32, Ripples = 46;
        const float StainLife = 25, Body = 0.66f;
        public static readonly Color DuskSky = new Color(0.58f, 0.62f, 0.76f), FogSky = new Color(0.40f, 0.47f, 0.58f), IncenseSky = new Color(0.66f, 0.55f, 0.58f), NightSky = new Color(0.34f, 0.40f, 0.54f);

        public SpriteBank bank;
        public Camera view;
        /// <summary>What stands only at the landing, and only in the reeds. River, boat and weather are shared.</summary>
        public Transform landing, flats, temple;
        public SpriteRenderer[] columns, snags, pillars, nameLamps, nameHalos;
        public Light2D[] nameLights;
        /// <summary>One clump of reeds in front of each place where she can hide, in the order of the data.</summary>
        public Transform[] thickets;
        public SpriteRenderer lamp;
        public Transform lampStrip, boat;
        public Transform[] lanterns, reeds;
        public Light2D sky, lampLight, playerLight;
        public Light2D[] lanternLights;
        Color playerLightColor;
        public SpriteRenderer[] halos, mist;
        public MeshRenderer rain;

        public bool Heavy { get; private set; } = true;
        public bool ShowShapes;
        /// <summary>Seconds the picture holds still after a hit lands. The world waits with it, so nobody gains time.</summary>
        public float Hold { get; private set; }
        public string Bark { get; private set; }
        public Vector2 DuelistHead => duelistAt + new Vector2(0, 1.86f);
        public int Particles => bits.Active;
        public int Stains { get; private set; }

        sealed class Local { public FigureRig Rig; public SpriteRenderer Prop; public Workplace Work; public Core.Vec2 Before; public Vector2 Last; public float Stride; }

        struct Stain { public float Age, Size; public SpriteRenderer View; }

        GameFlow flow;
        CombatTuning tuning;
        PixelScreen screen;
        FigureRig player, duelist, ferryman, sister;
        SpriteRenderer heldLamp, heldStrip;
        Place shownPlace;
        Core.Vec2 prevSister;
        Vector2 lastSister;
        float strideSister;
        readonly List<Local> locals = new List<Local>();
        readonly List<SpriteRenderer> finds = new List<SpriteRenderer>(); // what things lie in, in the order of World.Spots
        ParticlePool bits;
        FanMesh dangerArea, dangerFill, slash, strike;
        LineRenderer dangerShade, dangerEdge, castRing, tendRing;
        LineRenderer[] shapes;
        SpriteRenderer sword;
        readonly HeldBlades blades = new HeldBlades();
        string bladeShown; // the weapon on the pictures of the thrown and the ridden blade
        readonly SpriteRenderer[] ripples = new SpriteRenderer[Ripples];
        readonly Stain[] stains = new Stain[MaxStains];
        readonly Vector3[] outline = new Vector3[FanMesh.Rays + 1];
        MaterialPropertyBlock rainBlock;
        int nextStain;
        Core.Vec2 prevPlayer, prevDuelist, prevSword;
        Vector2 playerAt, duelistAt, lastPlayer, lastDuelist, focus, boatAt;
        float time, stridePlayer, strideDuelist, playerFlash, duelistFlash, slashAge = 9, strikeAge = 9, slashAngle, strikeAngle;
        float fallenPlayer, fallenDuelist, trail, splash, barkLeft, shake, lampGlow = 1, zoom = 1, zoomWanted = 1;
        bool snap = true;

        static Vector2 Turn(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        static float AngleOf(Core.Vec2 v) => Mathf.Atan2(v.Y, v.X);
        /// <summary>Things that stand up are sorted by where they touch the ground.</summary>
        public static int Order(float yardHeight, float y) => Mathf.RoundToInt((yardHeight + 2 - y) * 20);
        int OrderAt(float y) => Order(deep, y);
        /// <summary>How far back the ground goes in the place that is shown.</summary>
        float deep;

        public void Begin(GameFlow gameFlow)
        {
            flow = gameFlow;
            tuning = flow.Tuning;
            deep = tuning.Height;
            if (columns.Length != tuning.Columns.Count) throw new DataException("Scene has " + columns.Length + " columns but the data has " + tuning.Columns.Count + ". Run the menu Van Dao / Rebuild scene.");
            SearchDef search = flow.World.Search;
            if (snags.Length != search.Snags.Count || thickets.Length != search.Spots.Count) throw new DataException("The reeds in the scene do not match the data. Run the menu Van Dao / Rebuild scene.");
            PathsDef paths = flow.World.Paths;
            if (pillars.Length != paths.Columns.Count || nameLamps.Length != paths.Lamps.Count) throw new DataException("The temple in the scene does not match the data. Run the menu Van Dao / Rebuild scene.");
            screen = new PixelScreen(view, bank.crisp, HalfHeight * Farthest);
            boatAt = boat.localPosition;
            var people = new GameObject("People").transform;
            people.SetParent(transform, false);
            player = FigureRig.Create(bank, "Player", people);
            duelist = FigureRig.Create(bank, "Duelist", people);
            ferryman = FigureRig.Create(bank, "Luc Nghi", people);
            sister = FigureRig.Create(bank, "Sister", people);
            sister.Dress(Wardrobe.Sister);
            heldLamp = bank.Make("lantern_lit", people, 0, false);
            heldStrip = bank.Make("strip", people, 0, false);
            duelist.Dress(Wardrobe.Duelist);
            ferryman.Dress(Wardrobe.Ferryman);
            for (int i = 0; i < Everybody(flow.World); i++)
            {
                Villager v = PersonAt(flow.World, i);
                var one = new Local { Rig = FigureRig.Create(bank, v.Def.Trade, people), Work = Wardrobe.Of(v.Def.Trade) };
                one.Rig.Dress(one.Work.Look);
                if (one.Work.Prop != null)
                {
                    Vector2 at = v.Def.Work.ToUnity() + one.Work.PropAt.ToUnity();
                    one.Prop = bank.Make(one.Work.Prop, people, OrderAt(at.y));
                    one.Prop.transform.localPosition = at;
                }
                locals.Add(one);
            }
            foreach (SpotState spot in flow.World.Spots)
            {
                SpriteRenderer prop = spot.Def.Prop == null ? null : bank.Make(spot.Def.Prop, people, OrderAt(spot.Def.Position.Y));
                if (prop != null) prop.transform.localPosition = spot.Def.Position.ToUnity();
                finds.Add(prop);
            }
            banner = bank.Make("banner", people, OrderAt(BannerAt.y));
            banner.transform.localPosition = BannerAt;
            MakeRiver(flow.World.Opening);
            MakeDock(flow.World.Opening.Dock);

            var fx = new GameObject("Effects").transform;
            fx.SetParent(transform, false);
            bits = new ParticlePool(bank, fx);
            dangerArea = new FanMesh("Danger area", fx, bank.flat, DangerFillOrder);
            dangerFill = new FanMesh("Danger fill", fx, bank.flat, DangerFillOrder + 1);
            slash = new FanMesh("Slash", fx, bank.flat, ArcOrder);
            strike = new FanMesh("Strike", fx, bank.flat, ArcOrder + 1);
            dangerShade = Lines.Make("Danger shade", fx, bank.flat, DangerEdgeOrder, true);
            dangerEdge = Lines.Make("Danger edge", fx, bank.flat, DangerEdgeOrder + 1, true);
            castRing = Lines.Make("Cast ring", fx, bank.flat, ShadowOrder + 1, true);
            tendRing = Lines.Make("Tend ring", fx, bank.flat, DangerEdgeOrder - 1, false);
            shapes = new LineRenderer[7 + Mathf.Max(columns.Length, search.Snags.Count, paths.Columns.Count, 30) + World.IceBlocks];
            for (int i = 0; i < shapes.Length; i++) shapes[i] = Lines.Make("Shape", fx, bank.flat, ShapeOrder, true);
            sword = bank.Make("flying_sword", fx, SwordOrder, false);
            for (int i = 0; i < Ripples; i++) ripples[i] = bank.Make("ripple", fx, RippleOrder, false);
            for (int i = 0; i < MaxStains; i++) { stains[i].View = bank.Make("blood_" + i % 4, fx, StainOrder); stains[i].View.enabled = false; }
            playerLightColor = playerLight.color;
            MakeQi(people, fx);
            MakeArts(people, fx);
            MakeWilds(people, fx);
            rainBlock = new MaterialPropertyBlock();

            flow.BeforeTick += () => { World w = flow.World; RememberWatch(w); prevPlayer = w.PlayerPos; prevDuelist = w.DuelistPos; prevSword = w.SwordPos; prevSister = w.SisterBody.Position; for (int i = 0; i < locals.Count; i++) locals[i].Before = PersonAt(w, i).Position; };
            flow.AfterTick += ReadEvents;
            flow.SessionReplaced += ResetView;
            ResetView();
            SetHeavy(flow.Settings.Heavy);
        }

        static readonly Vector2 BannerAt = new Vector2(13.7f, 8.05f);
        SpriteRenderer banner;

        /// <summary>The landing's people, then the temple's, in the same order in every session.</summary>
        static int Everybody(World w) => w.Villagers.Count + w.TempleFolk.Count + w.WildFolk.Count;
        static Villager PersonAt(World w, int i) => i < w.Villagers.Count ? w.Villagers[i] : i < w.Villagers.Count + w.TempleFolk.Count ? w.TempleFolk[i - w.Villagers.Count] : w.WildFolk[i - w.Villagers.Count - w.TempleFolk.Count];

        /// <summary>After a restart or a load. Bodies already on the ground stay down without falling again.</summary>
        void ResetView()
        {
            World w = flow.World;
            shownPlace = w.Place;
            deep = w.InLand ? w.Floor.Y : tuning.Height;
            landing.gameObject.SetActive(w.AtLanding);
            flats.gameObject.SetActive(w.Place == Place.Reeds);
            temple.gameObject.SetActive(w.Place == Place.Temple);
            river.gameObject.SetActive(w.OnRiver);
            boat.gameObject.SetActive(!w.OnRiver);
            foreach (Transform r in reeds) r.gameObject.SetActive(!w.OnRiver);
            duelist.gameObject.SetActive(w.AtLanding && w.DuelistInSight);
            ferryman.Dress(Wardrobe.Person(w, World.FerrymanId));
            for (int i = 0; i < locals.Count; i++) locals[i].Rig.Dress(Wardrobe.Person(w, PersonAt(w, i).Def.Id));
            ResetWilds(w);
            ResetOpening(w);
            prevSister = w.SisterBody.Position;
            Light();
            ResetQi();
            ResetVeins(w);
            bits.Clear();
            for (int i = 0; i < MaxStains; i++) { stains[i].View.enabled = false; stains[i].Size = 0; }
            snap = true;
            barkLeft = playerFlash = duelistFlash = shake = Hold = 0;
            slashAge = strikeAge = 9;
            prevPlayer = w.PlayerPos;
            prevDuelist = w.DuelistPos;
            prevSword = w.SwordPos;
            for (int i = 0; i < locals.Count; i++) locals[i].Before = PersonAt(w, i).Position; // same people in every session, in the same order
            fallenPlayer = w.PlayerAlive ? 0 : 1;
            fallenDuelist = w.DuelistAlive ? 0 : 1;
            if (!w.DuelistAlive && w.DuelistInSight && w.AtLanding) AddStain(w.DuelistPos.ToUnity(), 1.3f);
        }

        void Light() => sky.color = BaseSky();
        Color BaseSky() => !Heavy ? Color.Lerp(new Color(0.86f, 0.90f, 0.98f), PlainNight, flow.World.Darkness) : flow.World.AtLanding ? DuskSky : flow.World.Place == Place.Temple ? IncenseSky : flow.World.OnRiver ? NightSky : flow.World.InWilds ? WildSky(flow.World.Place) : FogSky;

        /// <summary>Clean or full effects. Danger signals and rules are the same in both.</summary>
        public void SetHeavy(bool on)
        {
            Heavy = on;
            rain.enabled = on;
            foreach (SpriteRenderer m in mist) m.enabled = on;
            foreach (Light2D l in lanternLights) l.enabled = on;
            foreach (SpriteRenderer h in halos) h.enabled = on;
            lampLight.enabled = playerLight.enabled = on;
            Light();
        }

        public void Freeze(float dt) => Hold = Mathf.Max(0, Hold - dt);

        void Hit(float hold, float kick) { Hold = Mathf.Max(Hold, hold); shake = Mathf.Max(shake, kick); }

        // ---- events ----

        void ReadEvents()
        {
            World w = flow.World;
            foreach (GameEvent e in w.Events)
            {
                Vector2 at = e.Position.ToUnity();
                switch (e.Kind)
                {
                    case EventKind.PlayerHit: playerFlash = 0.09f; if (e.Tag == "storm" || e.Tag == "shade" || e.Tag.StartsWith("warden.") || e.Tag.StartsWith("great.") || e.Tag.StartsWith("dream.") || e.Tag.StartsWith("art.")) bits.Burst(Bit.Spark, 14, at + Vector2.up * Body, 2.6f, 0.4f, 0.1f); else Bleed(at, 14, (at - w.DuelistPos.ToUnity()).normalized); Hit(0.07f, 0.13f); break;
                    case EventKind.DuelistHit:
                        duelistFlash = 0.08f;
                        Bleed(at, 12, (at - w.PlayerPos.ToUnity()).normalized);
                        Hit(0.045f, 0.06f);
                        if (e.Tag != "slash" && !e.Tag.StartsWith("art.")) Impact(at + Vector2.up * Body);
                        break;
                    case EventKind.PlayerInjured: Bleed(at, e.Tag == "Cut" ? 16 : 5, bits.Range(0, 1) > 0.5f ? Vector2.right : Vector2.left); Hit(0.07f, 0.10f); break;
                    case EventKind.HurtOpened: Bleed(at, 8, Vector2.right); break;
                    case EventKind.HurtDressed: bits.Burst(e.Tag == "water" ? Bit.Mist : Bit.Feather, 7, at + Vector2.up * Body, 0.8f, 0.5f, 0.16f); break;
                    case EventKind.BloodDripped: AddStain(at + new Vector2(bits.Range(-0.15f, 0.15f), bits.Range(-0.1f, 0.1f)), bits.Range(0.2f, 0.34f)); break;
                    case EventKind.FoeMaimed: bits.Burst(Bit.Spark, 16, at + Vector2.up * (e.Tag == "leg" ? 0.25f : Body), 2.6f, 0.35f, 0.11f); Hit(0.09f, 0.10f); break;
                    case EventKind.DuelistDied: AddStain(at, 1.3f); Hit(0.12f, 0.10f); break;
                    case EventKind.PlayerDied: AddStain(at, 1.3f); Hit(0.12f, 0.16f); break;
                    case EventKind.SlashReleased: slashAge = 0; slashAngle = AngleOf(w.PlayerFacing); break;
                    case EventKind.DuelistStruck: strikeAge = 0; strikeAngle = AngleOf(w.DuelistFacing); shake = Mathf.Max(shake, 0.03f); break;
                    case EventKind.DashStarted: bits.Burst(Bit.Mist, 9, at + Vector2.up * 0.15f, 0.7f, 0.45f, 0.16f); break;
                    case EventKind.PlayerEvaded: bits.Burst(Bit.Mist, 8, at + Vector2.up * Body, 1.4f, 0.4f, 0.13f); break;
                    case EventKind.PlayerSlashBlocked: Sparks(w.PlayerPos.ToUnity(), slashAngle, w.SlashRange); break;
                    case EventKind.StrikeBlockedByColumn: Sparks(w.DuelistPos.ToUnity(), strikeAngle, tuning.DuelistRange); shake = Mathf.Max(shake, 0.06f); break;
                    case EventKind.DuelistCaughtBlow: bits.Burst(Bit.Spark, 12, at + Vector2.up * Body, 2.2f, 0.3f, 0.09f); Hit(0.06f, 0.06f); break;
                    case EventKind.WatchCaught: snap = true; prevPlayer = w.PlayerPos; break; // they carried him there, nobody saw the way
                    case EventKind.LampOut: bits.Burst(Bit.Spark, 10, at + new Vector2(0.28f, 0.95f), 1.4f, 0.4f, 0.12f); break;
                    case EventKind.LampLit: bits.Burst(Bit.Spark, 7, at + new Vector2(0.28f, 0.95f), 0.8f, 0.6f, 0.1f); break;
                }
                ReadQi(e, at);
                ReadArt(e, at);
                ReadOpening(e, at);
                string line = flow.BarkFor(e);
                if (line != null) { Bark = line; hisWords = e.Kind != EventKind.FerrymanSpoke && e.Kind != EventKind.Murmured && e.Kind != EventKind.FameMurmured; spokenAt = at; barkLeft = e.Kind == EventKind.DuelistMadePeace ? 6 : Mathf.Clamp(line.Length * 0.065f, 2.6f, 6); }
            }
        }

        void Sparks(Vector2 from, float aim, float range)
        {
            Vector2 at = from + Turn(aim) * Reach(from, aim, range);
            bits.Burst(Bit.Spark, 9, at + Vector2.up * Body, 2.2f, 0.3f, 0.09f);
        }

        void Bleed(Vector2 at, int count, Vector2 away)
        {
            if (!Heavy) count /= 2;
            for (int i = 0; i < count; i++)
            {
                Vector2 v = away * bits.Range(0.4f, 3.2f) + new Vector2(bits.Range(-1.2f, 1.2f), bits.Range(-0.3f, 2.2f));
                bits.Spawn(Bit.Blood, at + Vector2.up * Body, v, bits.Range(0.25f, 0.5f), bits.Range(0.14f, 0.34f));
            }
            AddStain(at + away * 0.35f + new Vector2(bits.Range(-0.2f, 0.2f), bits.Range(-0.15f, 0.15f)), bits.Range(0.5f, 0.75f));
        }

        void AddStain(Vector2 at, float size)
        {
            ref Stain s = ref stains[nextStain];
            nextStain = (nextStain + 1) % MaxStains; // the oldest mark gives up its place
            s.Age = 0;
            s.Size = size;
            s.View.enabled = true;
            s.View.transform.localPosition = at;
            s.View.flipX = bits.Range(0, 1) > 0.5f;
        }

        bool Ink => Wardrobe.SkinOf(flow.Catalog, flow.Session.Appearance).TrailId == "trail.ink_fish";

        void Impact(Vector2 at)
        {
            if (Wardrobe.SkinOf(flow.Catalog, flow.Session.Appearance).ImpactId == "impact.ink_ring") bits.Spawn(Bit.Ring, at, Vector2.zero, 0.45f, 1.7f);
            else bits.Burst(Bit.Feather, 9, at, 1.8f, 0.7f, 0.7f);
        }

        // ---- frame ----

        /// <summary>dt is zero while the fight is not running, which holds every effect where it is.</summary>
        public void Render(float dt)
        {
            World w = flow.World;
            if (shownPlace != w.Place || DreamTurned(w)) { ResetView(); if (w.Dreaming) prevPlayer = w.PlayerPos; }
            CatchArrival(w);
            time += dt;
            float alpha = flow.TickFraction;
            playerAt = Vector2.Lerp(prevPlayer.ToUnity(), w.PlayerPos.ToUnity(), alpha);
            duelistAt = Vector2.Lerp(prevDuelist.ToUnity(), w.DuelistPos.ToUnity(), alpha);
            if (snap) { lastPlayer = playerAt; lastDuelist = duelistAt; }
            stridePlayer += Vector2.Distance(playerAt, lastPlayer) * 4.2f;
            strideDuelist += Vector2.Distance(duelistAt, lastDuelist) * 4.2f;
            lastPlayer = playerAt;
            lastDuelist = duelistAt;
            slashAge += dt;
            strikeAge += dt;
            barkLeft -= dt;
            if (barkLeft <= 0 || hisWords && !w.DuelistAlive) Bark = null;
            playerFlash = Mathf.Max(0, playerFlash - Time.unscaledDeltaTime);
            duelistFlash = Mathf.Max(0, duelistFlash - Time.unscaledDeltaTime);
            if (!w.PlayerAlive) fallenPlayer = Mathf.Min(1, fallenPlayer + dt * 3);
            if (!w.DuelistAlive) fallenDuelist = Mathf.Min(1, fallenDuelist + dt * 3);

            ShowSoul(w, dt);
            MoveCamera(w, dt);
            playerLight.transform.localPosition = SelfAt(w) + Vector2.up * 0.6f; // keeps the player readable away from the lanterns
            float raised = w.Action == PlayerAction.RaiseLamp ? Mathf.Min(1, w.ActionElapsedMs / 400f) : 0;
            bool dim = w.Place == Place.Reeds;
            playerLight.intensity = !dim ? 0.42f : 0.9f + 0.9f * raised; // over there it is the boat's lantern
            playerLight.color = playerLightColor;
            playerLight.pointLightOuterRadius = !dim ? 3.4f : 4.2f + 2.3f * raised;
            ShowPeople(w, dt);
            ShowLamp(w, dt);
            ShowWilds(w);
            ShowFoe(w);
            ShowDanger(w);
            ShowChain(w, dt);
            ShowBlades(w, alpha, dt);
            ShowStains(dt);
            ShowVeins(w, dt);
            ShowHerbs(w, dt);
            ShowDropped(w);
            ShowHaul(w, dt);
            ShowGreats(w, dt);
            ShowFeud(w);
            ShowSpells(w, dt);
            ShowBeasts(w, dt);
            ShowMount(w, dt);
            ShowNether(w);
            ShowDream(w, dt);
            ShowMarket(w);
            ShowArena(w, dt);
            ShowRoad(w, dt);
            ShowAdepts(w, dt);
            ShowTerrain(w, dt);
            ShowSky(w, dt);
            ShowQi(w, dt);
            ShowArts(w, dt);
            ShowPlace(dt);
            bits.Update(dt);
            ShowHitShapes(w);
            snap = false;
        }

        /// <summary>Notches of the wheel: positive looks closer. The rules never see it.</summary>
        public void ZoomBy(float notches) => zoomWanted = Mathf.Clamp(zoomWanted * Mathf.Pow(0.88f, notches), Nearest, Farthest);
        public void ZoomReset() => zoomWanted = 1;

        void MoveCamera(World w, float dt)
        {
            zoom = snap ? zoomWanted : Mathf.Lerp(zoom, zoomWanted, 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime));
            closeUp = snap && !Talking ? 0 : Mathf.MoveTowards(closeUp, Talking ? 1 : 0, Time.unscaledDeltaTime / 0.45f);
            float near = Mathf.SmoothStep(0, 1, closeUp);
            float halfH = HalfHeight * Mathf.Lerp(zoom, Mathf.Min(zoom, TalkZoom), near), halfW = halfH * Screen.width / Mathf.Max(1, Screen.height);
            Vector2 want = SelfAt(w) + (w.SoulOut ? w.SoulFacing : w.PlayerFacing).ToUnity() * 0.6f + new Vector2(0, 0.6f);
            if (Talking) want = TalkFocus(w, halfH);
            float side = w.InLand ? PlainMargin : MarginX, wide = Wide(w);
            want.x = Within(want.x, halfW - side, wide + side - halfW);
            want.y = Within(want.y, halfH - 1, deep + 1.8f - halfH);
            focus = snap ? want : Vector2.Lerp(focus, want, 1 - Mathf.Exp(-6 * (closeUp > 0 ? Mathf.Max(dt, Mathf.Min(0.05f, Time.unscaledDeltaTime)) : dt)));
            shake = Mathf.Max(0, shake - Time.unscaledDeltaTime * 0.55f);
            float t = Time.unscaledTime * 38;
            screen.Look(focus + new Vector2(Mathf.Sin(t), Mathf.Sin(t * 1.31f + 1)) * shake * flow.Settings.Shake / Settings.Full, halfH);
        }

        static float Within(float v, float lo, float hi) => lo > hi ? (lo + hi) / 2 : Mathf.Clamp(v, lo, hi);

        void ShowPeople(World w, float dt)
        {
            Look self = Wardrobe.Player(flow.Catalog, flow.Session.Appearance, w);
            self.Bands = BandsOf(w);
            if (w.AtMarket) self.Mask = w.Night.Mask.ToString().ToLowerInvariant();
            player.Dress(self);
            if (self.Weapon != bladeShown) { bladeShown = self.Weapon; sword.sprite = mount.sprite = blades.Of(bladeShown); }
            float aim = AngleOf(w.PlayerFacing);
            var p = new Pose
            {
                Facing = FigureRig.FacingOf(w.PlayerFacing.ToUnity()), Stride = stridePlayer, Moving = w.PlayerMoving && w.PlayerAlive && !w.Riding && flow.Screen == GameScreen.Play, Time = time, Flash = playerFlash > 0, Wounds = w.Wounds.Count,
                Fallen = Ease(fallenPlayer), HasBlade = w.Sword == SwordLeg.None && w.PlayerAlive && w.Action != PlayerAction.TendLamp && w.Action != PlayerAction.RaiseLamp && !w.Drawing && flight <= 0, Tending = w.Drawing || w.Action == PlayerAction.TendLamp || w.Action == PlayerAction.RaiseLamp
            };
            Swing.Pose(ref p, aim, w.Action == PlayerAction.SlashWindup ? w.ActionElapsedMs / (float)w.SlashWindupMs : -1, w.Action == PlayerAction.SlashRecovery || w.Action == PlayerAction.ArtRecovery && w.Casting.Command == Command.HiddenEdge ? slashAge / 0.12f : -1);
            PoseArt(w, ref p, aim);
            if (w.Action == PlayerAction.CastWindup || w.Action == PlayerAction.CastRecovery) { p.Reaching = true; p.BladeAngle = aim; p.Twist = w.Action == PlayerAction.CastWindup ? -0.7f : 0.8f; }
            if (w.Action == PlayerAction.Dash) p.Lean = Mathf.Sign(w.PlayerPos.X - prevPlayer.X) * 10;
            if (w.Trance != null) { p.HasBlade = false; p.Tending = true; p.Moving = false; }
            if (w.AtMarket) p.HasBlade = false; // nobody draws down there
            if (w.Rod != null) { p.HasBlade = false; p.Tending = true; p.Moving = false; }
            PoseBody(w, ref p);
            PoseSeat(w, ref p);
            Vector2 seat = SeatedAt(w) + new Vector2(0, landLift);
            player.Lift = Aloft + seat.y;
            player.OverNothing = w.OverVoid;
            player.Show(playerAt + seat + new Vector2(0, Aloft - (w.Astride != null && w.Astride.Def.Id == CompanionsDef.Turtle ? 0 : SunkBy(w))), w.Riding ? OrderAt(0) + 1 : OrderAt(w.PlayerAlive ? playerAt.y : playerAt.y + 0.6f), p);
            heldLamp.enabled = heldStrip.enabled = w.Action == PlayerAction.RaiseLamp;
            if (heldLamp.enabled)
            {
                Vector2 hand = playerAt + new Vector2(p.Facing == Facing.Left ? -0.42f : 0.42f, 1.45f);
                heldLamp.transform.localPosition = hand;
                heldStrip.transform.localPosition = hand + new Vector2(0.12f, 0.02f);
                heldLamp.sortingOrder = OrderAt(playerAt.y) + 2;
                heldStrip.sortingOrder = OrderAt(playerAt.y) + 3;
            }

            sister.gameObject.SetActive(w.SisterInSight);
            if (w.SisterInSight)
            {
                Villager she = w.SisterBody;
                Vector2 at = Vector2.Lerp(prevSister.ToUnity(), she.Position.ToUnity(), flow.TickFraction);
                strideSister += snap ? 0 : Vector2.Distance(at, lastSister) * 4.2f;
                lastSister = at;
                sister.Show(at, OrderAt(at.y), new Pose { Facing = FigureRig.FacingOf(she.Facing.ToUnity()), Moving = she.Moving, Stride = strideSister, Time = time + 2.1f });
            }
            ShowCover(w);
            ShowLocals(w);
            ShowNameLamps(w);
            ShowRiver(w, dt);
            ShowStranger(w, dt);
            ShowDock(w, dt);
            banner.enabled = w.AtLanding && w.Sect != null;
            if (w.InWilds) { ferryman.gameObject.SetActive(false); return; }
            if (!w.AtLanding) { ferryman.Show(w.FerrymanAt.ToUnity(), OrderAt(w.FerrymanAt.Y), new Pose { Facing = w.OnRiver ? Facing.Left : Facing.Front, Time = time + 0.6f }); return; }

            aim = AngleOf(w.DuelistFacing);
            p = new Pose
            {
                Facing = FigureRig.FacingOf(w.DuelistFacing.ToUnity()), Stride = strideDuelist, Moving = w.DuelistAlive && Core.Vec2.Distance(prevDuelist, w.DuelistPos) > 1e-4f, Time = time + 1.3f, Flash = duelistFlash > 0,
                Wounds = (tuning.DuelistMaxHp - w.DuelistHp) / 20, Fallen = Ease(fallenDuelist), Tending = w.Duelist == DuelistState.TendLamp,
                HasBlade = w.DuelistAlive && w.Duelist != DuelistState.TendLamp && w.Duelist != DuelistState.Peace
            };
            Swing.Pose(ref p, aim, w.Duelist == DuelistState.Telegraph ? Mathf.Min(1, w.DuelistElapsedMs / 300f) : -1, w.Duelist == DuelistState.Recover && strikeAge < 0.5f ? strikeAge / 0.14f : -1);
            PoseLunge(w, ref p, aim, dt);
            if (w.Duelist == DuelistState.Idle && !w.HasCalled && time % 5 > 3.4f)
            {
                p.Facing = FigureRig.FacingOf(tuning.Lamp.ToUnity() - duelistAt); // the habit Luc Nghi talks about
                p.BladeAngle = FigureRig.RestAngle(p.Facing);
            }
            if (w.DuelistInSight) duelist.Show(duelistAt, OrderAt(w.DuelistAlive ? duelistAt.y : duelistAt.y + 0.6f), p);

            ferryman.Show(tuning.FerrymanSpot.ToUnity(), OrderAt(tuning.FerrymanSpot.Y), new Pose { Facing = Facing.Front, Time = time + 0.6f });
        }

        void ShowNameLamps(World w)
        {
            if (w.Place != Place.Temple) return;
            for (int i = 0; i < nameLamps.Length; i++)
            {
                TempleLamp l = i < w.TempleLamps.Count ? w.TempleLamps[i] : null;
                bool lit = l == null || l.Lit, gutters = lit && l != null && l.Guttering;
                float beat = gutters ? 0.45f + 0.4f * Mathf.Abs(Mathf.Sin(time * 14 + i)) : 0.95f + 0.05f * Mathf.Sin(time * 5 + i * 2);
                nameLamps[i].sprite = bank.Get(lit ? "lantern_lit" : "lantern_dark");
                nameLamps[i].sharedMaterial = lit ? bank.unlit : bank.lit;
                nameLamps[i].color = gutters ? Color.Lerp(new Color(0.45f, 0.40f, 0.42f), Color.white, beat) : Color.white;
                nameLamps[i].transform.localRotation = Quaternion.Euler(0, 0, gutters ? Mathf.Sin(time * 16 + i) * 14 : Mathf.Sin(time * 1.4f + i) * 3);
                nameLights[i].intensity = lit ? 1.2f * beat : 0;
                nameLights[i].enabled = Heavy;
                nameHalos[i].enabled = lit; // tells a guttering lamp from a calm one in the clean scene too
                Color h = nameHalos[i].color;
                h.a = 0.3f * beat;
                nameHalos[i].color = h;
            }
        }

        void ShowLocals(World w)
        {
            for (int i = 0; i < locals.Count; i++)
            {
                Villager v = PersonAt(w, i);
                Local one = locals[i];
                bool here = w.IsHere(v), changed = one.Rig.gameObject.activeSelf != here;
                if (changed) one.Rig.gameObject.SetActive(here);
                if (one.Prop != null) one.Prop.enabled = i < w.Villagers.Count ? w.AtLanding : i < w.Villagers.Count + w.TempleFolk.Count ? w.Place == Place.Temple : w.IsHere(v);
                if (!here) continue;
                if (one.Prop != null && w.InLand) { Vector2 beside = v.Position.ToUnity() + one.Work.PropAt.ToUnity(); one.Prop.transform.localPosition = beside; one.Prop.sortingOrder = OrderAt(beside.y); }
                if (changed) { one.Before = v.Position; one.Last = v.Position.ToUnity(); }
                Vector2 at = Vector2.Lerp(one.Before.ToUnity(), v.Position.ToUnity(), flow.TickFraction);
                one.Stride += snap ? 0 : Vector2.Distance(at, one.Last) * 4.2f;
                one.Last = at;
                bool turnedAway = w.Insight != null && v.Def.Id == w.Insight.Sitter.Id && !w.IsHeir(v.Def.Id), looksUp = turnedAway && w.TeaEnd == "turned"; // he does not look round for anybody
                bool working = turnedAway && !v.Moving || v.AtWork && v.Def.Id != w.StudentId && Core.Vec2.Distance(v.Position, w.PlayerPos) > tuning.TalkRange;
                var pose = new Pose
                {
                    Facing = looksUp && !v.Moving ? Facing.Front : working ? one.Work.Facing : FigureRig.FacingOf(v.Facing.ToUnity()), Moving = v.Moving && flow.Screen == GameScreen.Play, Stride = one.Stride, Time = time + 0.9f * (i + 1), Tending = working && one.Work.HandsBusy
                };
                ArmPupil(w, v, one, ref pose);
                one.Rig.Show(at, OrderAt(at.y), pose);
            }
        }

        /// <summary>Whatever stands in front of somebody turns half clear.</summary>
        void ShowCover(World w)
        {
            if (w.OnRiver) return;
            for (int i = 0; i < finds.Count; i++)
            {
                if (finds[i] == null) continue;
                finds[i].enabled = w.IsHere(w.Spots[i]) && !w.IsSunk(w.SpotAt(w.Spots[i]));
                if (w.InLand && w.Spots[i].Def.OwnerId != null && finds[i].enabled) { Vector2 beside = w.SpotAt(w.Spots[i]).ToUnity(); finds[i].transform.localPosition = beside; finds[i].sortingOrder = OrderAt(beside.y); } // goods go where their owner goes
                finds[i].color = w.Spots[i].Empty ? new Color(0.58f, 0.58f, 0.64f) : Color.white;
            }
            SpriteRenderer[] columns = w.AtLanding ? this.columns : w.Place == Place.Temple ? pillars : w.InWilds ? wildWood : snags;
            for (int i = 0; i < columns.Length && columns[i].enabled; i++)
            {
                Column c = w.Columns[i];
                columns[i].transform.localPosition = c.Position.ToUnity();
                bool flat = w.InLand && CoastGround.IsFlat(w.LandMap.Props[i]);
                columns[i].sortingOrder = flat ? w.AtCoast ? ShoreOrder(CoastGround.Flat) : GroundOrder + 6 : OrderAt(c.Position.Y);
                float tall = w.InLand ? 3.4f : 2.4f, wider = w.InLand ? 0.6f : 0.35f;
                bool Hides(Vector2 q) => !flat && q.y > c.Position.Y && q.y < c.Position.Y + tall && Mathf.Abs(q.x - c.Position.X) < c.Radius + wider;
                Color tint = columns[i].color;
                float burnt = w.Place == Place.Reeds && w.BurntWood.Contains(i) ? 0.35f : 1;
                tint.r = tint.g = tint.b = burnt;
                float want = Hides(playerAt) || w.AtLanding && Hides(duelistAt) ? 0.42f : 1;
                tint.a = snap ? want : Mathf.MoveTowards(tint.a, want, Time.unscaledDeltaTime * 5);
                columns[i].color = tint;
            }
        }

        static float Ease(float k) => k * k * (3 - 2 * k);

        void ShowLamp(World w, float dt)
        {
            bool byPlayer = w.Action == PlayerAction.TendLamp, byDuelist = w.Duelist == DuelistState.TendLamp;
            bool temple = w.Place == Place.Temple;
            float done = byPlayer ? w.ActionElapsedMs / (float)(temple ? Mathf.Max(1, w.TendingLampMs) : w.PlayerTendMs) : byDuelist ? w.DuelistElapsedMs / (float)w.DuelistTendMs : 0;
            float sway = Mathf.Sin(time * 1.6f) * 4, gust = Gust(dt, ref sway);
            lamp.transform.parent.localPosition = tuning.Lamp.ToUnity();
            lamp.sprite = bank.Get(w.LampLit ? "lantern_lit" : "lantern_dark");
            lamp.sharedMaterial = w.LampLit ? bank.unlit : bank.lit;
            lamp.transform.localRotation = Quaternion.Euler(0, 0, sway);
            lampStrip.localRotation = Quaternion.Euler(0, 0, -10 + sway * 3);
            float want = w.LampLit ? 1 : done * (0.35f + 0.25f * Mathf.Sin(time * 30));
            lampGlow = snap ? want : Mathf.MoveTowards(lampGlow, want, dt * 5);
            lampLight.intensity = 1.5f * lampGlow * gust * (0.95f + 0.05f * Mathf.Sin(time * 7.3f));
            Color halo = halos[halos.Length - 1].color;
            halo.a = 0.34f * lampGlow * gust;
            halos[halos.Length - 1].color = halo;
            if (done > 0) Lines.Ellipse(tendRing, (temple && w.TendingLamp >= 0 ? w.Paths.Lamps[w.TendingLamp] : tuning.Lamp).ToUnity() + new Vector2(0.28f, 0.95f), 0.42f, 0.42f, 0.06f, new Color(1, 0.84f, 0.52f, 0.95f), Mathf.Clamp(done, 0.03f, 0.999f));
            else if (w.Action == PlayerAction.RaiseLamp) Lines.Ellipse(tendRing, playerAt, 0.7f, 0.3f, 0.05f, new Color(1, 0.84f, 0.52f, 0.95f), Mathf.Clamp(w.ActionElapsedMs / (float)w.Search.RaiseMs, 0.03f, 0.999f));
            else tendRing.enabled = false;
        }

        // ---- danger and blades ----

        /// <summary>How far a blow from this point gets along one direction before a column stops it.</summary>
        float Reach(Vector2 from, float angle, float range)
        {
            Vector2 d = Turn(angle);
            foreach (Column c in flow.World.Columns)
            {
                Vector2 to = c.Position.ToUnity() - from;
                float along = Vector2.Dot(to, d), off = to.sqrMagnitude - along * along;
                if (along <= 0 || off >= c.Radius * c.Radius) continue;
                range = Mathf.Min(range, Mathf.Max(0, along - Mathf.Sqrt(c.Radius * c.Radius - off)));
            }
            return range;
        }

        void ShowDanger(World w)
        {
            bool own = ShowWildDanger(w), byShade = w.Shade == ShadePhase.Telegraph && !own, lunges = !byShade && ShowLungeLane(w), on = byShade || w.Duelist == DuelistState.Telegraph;
            dangerEdge.enabled = dangerShade.enabled = on;
            if (!on) { dangerArea.Hide(); dangerFill.Hide(); return; }
            bool locked = byShade || w.DuelistLocked; // the shade never turns once it has raised its arm
            dangerShade.startWidth = dangerShade.endWidth = locked ? 0.12f : 0.08f;
            dangerShade.startColor = dangerShade.endColor = new Color(0.08f, 0.04f, 0.04f, 0.65f);
            dangerEdge.startWidth = dangerEdge.endWidth = locked ? 0.065f : 0.038f;
            dangerEdge.startColor = dangerEdge.endColor = locked ? new Color(1, 0.97f, 0.88f) : new Color(1, 0.70f, 0.30f);
            if (lunges) { dangerArea.Hide(); dangerFill.Hide(); return; }
            Vector2 duelistAt = byShade ? w.ShadePos.ToUnity() : this.duelistAt;
            bool his = byShade && w.FightsWarden; // the keeper has more than one blow
            GreatBlow beast = byShade && w.FightsGreat ? w.GreatBlow : null;
            float range = his ? w.Blow.Range : beast != null ? beast.Range : byShade ? w.Foe.Range : tuning.DuelistRange, hollow = his ? w.Blow.Inner : 0;
            float aim = AngleOf(byShade ? w.ShadeFacing : w.DuelistFacing), half = (his ? w.Blow.Arc : beast != null ? beast.Arc : byShade ? w.Foe.Arc : tuning.DuelistArc) * Mathf.Deg2Rad / 2, from = aim - half, to = aim + half;
            float done = byShade ? w.ShadeElapsedMs / (float)w.FoeTelegraphMs : w.DuelistElapsedMs / (float)w.DuelistTelegraphMs;
            outline[0] = duelistAt;
            for (int i = 0; i < FanMesh.Rays; i++)
            {
                float a = FanMesh.Angle(from, to, i), r = Reach(duelistAt, a, range);
                dangerArea.Inner[i] = dangerFill.Inner[i] = Mathf.Min(r, hollow);
                dangerArea.Outer[i] = r;
                dangerFill.Outer[i] = Mathf.Min(r, Mathf.Lerp(hollow, range, done));
                dangerArea.Alpha[i] = 0.20f;
                dangerFill.Alpha[i] = 0.42f;
                outline[i + 1] = duelistAt + Turn(a) * r;
            }
            var warm = new Color(1, 0.56f, 0.22f);
            dangerArea.Show(duelistAt, from, to, warm, warm);
            dangerFill.Show(duelistAt, from, to, warm, new Color(1, 0.42f, 0.16f));
            foreach (LineRenderer line in new[] { dangerShade, dangerEdge }) { line.positionCount = outline.Length; line.SetPositions(outline); }
        }

        void Crescent(FanMesh fan, float age, float life, Vector2 at, float aim, float range, float arc, Color inner, Color outer)
        {
            if (age >= life) { fan.Hide(); return; }
            float k = age / life, head = Mathf.Min(1, k * 2.4f), half = arc * Mathf.Deg2Rad / 2;
            for (int i = 0; i < FanMesh.Rays; i++)
            {
                float q = i / (FanMesh.Rays - 1f), r = Reach(at, FanMesh.Angle(aim + half, aim - half, i), range);
                float body = q > head ? 0 : Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(q / Mathf.Max(head, 0.01f)), 1.7f));
                fan.Outer[i] = r;
                fan.Inner[i] = Mathf.Min(r, range * (1 - 0.44f * body * (1 - 0.5f * k)));
                fan.Alpha[i] = q > head ? 0 : (1 - k) * (0.25f + 0.75f * q / Mathf.Max(head, 0.01f));
            }
            fan.Show(at + Vector2.up * 0.3f, aim + half, aim - half, inner, outer); // drawn at the height of the blade, the reach is unchanged
        }

        void ShowBlades(World w, float alpha, float dt)
        {
            Crescent(slash, slashAge, 0.2f, playerAt, slashAngle, slashRange, slashArc, new Color(0.45f, 0.72f, 0.80f), new Color(0.94f, 1, 1));
            Crescent(strike, w.ShadeHere && (w.FoeArt != null && w.FoeArt.Shape != "cut" && w.FoeArt.Shape != "slam" || w.Foe.Move == "charge" || w.Foe.Move == "burst" || w.FightsGreat && (w.GreatBlow == null || w.GreatBlow.Shape != GreatShape.Fan) || w.FightsWarden && w.Move != WardenMove.Fist) ? 9 : strikeAge, 0.22f, w.ShadeHere ? w.ShadePos.ToUnity() : duelistAt, strikeAngle, w.FightsWarden && w.Move == WardenMove.Fist ? w.Blow.Range : w.FightsGreat && w.GreatBlow != null ? w.GreatBlow.Range : w.ShadeHere ? w.Foe.Range : tuning.DuelistRange, w.FightsWarden && w.Move == WardenMove.Fist ? w.Blow.Arc : w.FightsGreat && w.GreatBlow != null ? w.GreatBlow.Arc : w.ShadeHere ? w.Foe.Arc : tuning.DuelistArc, new Color(0.75f, 0.20f, 0.10f), new Color(1, 0.80f, 0.56f));

            if (w.Action == PlayerAction.CastWindup)
            {
                float r = 0.62f - 0.32f * w.ActionElapsedMs / w.Skill.WindupMs;
                Lines.Ellipse(castRing, playerAt, r, r * 0.42f, 0.035f, new Color(0.62f, 0.92f, 0.86f, 0.85f));
            }
            else castRing.enabled = false;

            sword.enabled = w.Sword != SwordLeg.None;
            if (!sword.enabled) return;
            Vector2 at = w.SwordPos.ToUnity();
            if (Core.Vec2.Distance(prevSword, w.SwordPos) < 1) at = Vector2.Lerp(prevSword.ToUnity(), at, alpha);
            sword.transform.localPosition = at + Vector2.up * Body;
            sword.transform.localRotation = Quaternion.Euler(0, 0, AngleOf(w.SwordDir) * Mathf.Rad2Deg);
            for (trail += dt; trail > 0.018f; trail -= 0.018f)
            {
                Vector2 back = -w.SwordDir.ToUnity();
                if (Ink) bits.Spawn(Bit.Fish, at + Vector2.up * Body + back * 0.3f, new Vector2(-back.y, back.x) * bits.Range(-0.5f, 0.5f) + w.SwordDir.ToUnity() * 0.9f, bits.Range(0.35f, 0.65f), bits.Range(0.8f, 1.4f));
                else bits.Spawn(Bit.Feather, at + Vector2.up * Body + back * 0.3f, new Vector2(bits.Range(-0.5f, 0.5f), bits.Range(-0.7f, 0.1f)), bits.Range(0.4f, 0.7f), bits.Range(0.55f, 0.95f));
            }
        }

        // ---- marks and surroundings ----

        void ShowStains(float dt)
        {
            Stains = 0;
            for (int i = 0; i < MaxStains; i++)
            {
                ref Stain s = ref stains[i];
                if (s.Size <= 0) continue;
                s.Age += dt;
                if (s.Age >= StainLife) { s.Size = 0; s.View.enabled = false; continue; }
                Stains++;
                float dry = Mathf.Clamp01(s.Age / 5), grow = s.Size * Mathf.Min(1, 0.4f + s.Age * 2.5f);
                s.View.transform.localScale = new Vector3(grow, grow, 1);
                s.View.color = new Color(1 - 0.38f * dry, 1 - 0.3f * dry, 1 - 0.3f * dry, 0.92f * Mathf.Min(1, (StainLife - s.Age) / 8));
            }
        }

        void ShowPlace(float dt)
        {
            bool afloat = flow.World.OnRiver;
            float width = Wide(flow.World) + 2 * MarginX;
            for (int i = 0; i < Ripples; i++)
            {
                bool on = (Heavy || i % 3 == 0) && !flow.World.InWilds;
                ripples[i].enabled = on;
                if (!on) continue;
                float y = tuning.WaterEdgeY + 0.3f + i * 2.17f % (tuning.Height + 4 - tuning.WaterEdgeY - 0.5f), x = -MarginX + (i * 7.31f + time * (0.12f + i % 3 * 0.05f) + (afloat ? gone * 0.9f : 0)) % width;
                float beat = 0.5f + 0.5f * Mathf.Sin(time * 1.4f + i);
                if (afloat) { y = -1 + i * 2.17f % (FarY + 1.4f); if (y > 0.9f && y < 7.2f && x > -0.4f && x < 17.2f) ripples[i].enabled = false; } // round the boat, not through it
                ripples[i].transform.localPosition = new Vector3(x, y, 0);
                ripples[i].transform.localScale = new Vector3(0.7f + 0.7f * beat, 1, 1);
                ripples[i].color = new Color(1, 1, 1, 0.25f + 0.4f * beat);
            }
            boat.localPosition = boatAt + Vector2.up * (Mathf.Sin(time * 1.2f) * 0.045f);
            for (int i = 0; i < reeds.Length; i++) reeds[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 0.8f + i * 0.9f) * 2.2f - 1);
            // Nobody says where she is, but the clump she holds on to never lies still.
            World w = flow.World;
            for (int i = 0; i < thickets.Length; i++)
            {
                bool hers = w.Place == Place.Reeds && w.HasStrip && w.Sister == SisterState.Hiding && w.SisterSpot == i;
                thickets[i].localRotation = Quaternion.Euler(0, 0, hers ? Mathf.Sin(time * 13) * (1.2f + Mathf.Sin(time * 2.1f)) : Mathf.Sin(time * 0.8f + i * 1.7f) * 1.6f);
            }
            for (int i = 0; i < lanterns.Length; i++) lanterns[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 1.3f + i * 2) * 4);
            for (int i = 0; i < lanternLights.Length; i++) lanternLights[i].intensity = 1.35f * (0.94f + 0.06f * Mathf.Sin(time * 6.1f + i * 3));
            if (!Heavy) return;

            float halfH = screen.Half.y, halfW = screen.Half.x;
            for (int i = 0; i < mist.Length; i++)
            {
                float span = mist[i].size.x / 5; // the picture itself, so the seam never shows
                mist[i].enabled = !w.InLand && !w.Dreaming && !w.SetApart; // it hangs over the river
                mist[i].transform.localPosition = new Vector3((w.AtLanding ? w.Floor.X : tuning.Width) / 2 + span / 2 - Mathf.Repeat(time * (0.14f + 0.1f * i), span), mist[i].transform.localPosition.y, 0);
            }
            rain.enabled = !w.Dreaming && !w.AtMarket;
            if (!rain.enabled) return; // it does not rain in there
            rain.GetPropertyBlock(rainBlock);
            rainBlock.SetVector("_Box", new Vector4(halfW, halfH, 0, 0));
            rainBlock.SetVector("_Drift", view.transform.position);
            rainBlock.SetFloat("_Fall", time);
            rain.SetPropertyBlock(rainBlock);
            rain.transform.position = new Vector3(view.transform.position.x, view.transform.position.y, 0);
            for (splash += dt; splash > 0.04f; splash -= 0.04f)
                bits.Spawn(Bit.Splash, (Vector2)view.transform.position + new Vector2(bits.Range(-halfW, halfW), bits.Range(-halfH, halfH)), Vector2.zero, 0.3f, bits.Range(0.12f, 0.26f));
        }

        /// <summary>F2: the shapes the rules really use.</summary>
        void ShowHitShapes(World w)
        {
            if (!ShowShapes) { if (shapes[0].enabled) foreach (LineRenderer s in shapes) s.enabled = false; return; }
            int n = 0;
            Color green = new Color(0.4f, 1, 0.4f), cyan = new Color(0.3f, 1, 1);
            void Circle(Core.Vec2 at, float r, Color c) => Lines.Ellipse(shapes[n++], at.ToUnity(), r, r, 0.025f, c);
            Circle(w.PlayerPos, tuning.PlayerRadius, w.PlayerInvulnerable ? cyan : green);
            if (w.AtLanding) { Circle(w.DuelistPos, tuning.DuelistRadius, green); Circle(tuning.Lamp, tuning.LampHitRadius, green); }
            foreach (Column c in w.Columns) if (n < shapes.Length - 3 && (!w.InLand || Core.Vec2.Distance(c.Position, w.PlayerPos) < 12)) Circle(c.Position, c.Radius, green);
            if (w.Sword != SwordLeg.None) Circle(w.SwordPos, w.Skill.Radius, cyan);
            LineRenderer sector = shapes[n++], yard = shapes[n++];
            float aim = AngleOf(w.PlayerFacing), half = w.SlashArc * Mathf.Deg2Rad / 2;
            outline[0] = w.PlayerPos.ToUnity();
            for (int i = 0; i < FanMesh.Rays; i++) { float a = FanMesh.Angle(aim - half, aim + half, i); outline[i + 1] = w.PlayerPos.ToUnity() + Turn(a) * Reach(w.PlayerPos.ToUnity(), a, w.SlashRange); }
            sector.positionCount = outline.Length;
            sector.SetPositions(outline);
            yard.positionCount = 4;
            yard.SetPositions(new Vector3[] { Vector3.zero, new Vector3(w.Floor.X, 0), w.Floor.ToUnity(), new Vector3(0, w.Floor.Y) });
            if (w.OnRiver) { Vector2 a = w.Opening.DeckMin.ToUnity(), b = w.Opening.DeckMax.ToUnity(); yard.SetPositions(new Vector3[] { a, new Vector3(b.x, a.y), b, new Vector3(a.x, b.y) }); }
            foreach (LineRenderer line in new[] { sector, yard }) { line.loop = true; line.startWidth = line.endWidth = 0.025f; line.startColor = line.endColor = green; line.enabled = true; }
            for (; n < shapes.Length; n++) shapes[n].enabled = false;
        }

        /// <summary>Where something in the scene is in the window: as a share of it, and in pixels.</summary>
        public Vector2 ShareOf(Vector2 world) => screen.ToShare(world);
        public Vector2 WindowOf(Vector2 world) => screen.ToWindow(world);

        void OnDestroy() { screen?.Release(); blades.Forget(); frames.Forget(); }

        /// <summary>Where the pointer touches the ground. Pointing at the duelist's body counts as pointing at his feet.</summary>
        public Vector2 AimAt(Vector2 window)
        {
            Vector2 p = screen.ToWorld(window);
            Vector2 d = p - duelistAt;
            return flow.World.AtLanding && flow.World.DuelistAlive && Mathf.Abs(d.x) < 0.45f && d.y > -0.1f && d.y < 1.4f ? duelistAt : p;
        }
    }
}
