using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The town by day and by night: its streets, its lamps, and the men of the watch with what they can see. TownGround says what lies where.</summary>
    public sealed partial class StageView
    {
        static readonly Color TownSky = new Color(0.86f, 0.85f, 0.84f), TownDusk = new Color(0.78f, 0.58f, 0.56f), TownNight = new Color(0.27f, 0.32f, 0.54f), PlainNight = new Color(0.50f, 0.56f, 0.76f);
        static readonly Color LampFire = new Color(1, 0.74f, 0.42f), RedFire = new Color(1, 0.30f, 0.20f);
        const int StreetLights = 14;
        /// <summary>How high somebody holds a lamp.</summary>
        static readonly Vector2 AtHand = new Vector2(0, 0.7f);

        sealed class Beat
        {
            public FigureRig Rig;
            public FanMesh Sight;
            public Light2D Lamp;
            public SpriteRenderer Mark;
            public Vector2 Before, Last;
            public float Stride;
            public bool Here;
        }

        Transform streets;
        PlainMap townOf;
        readonly List<SpriteRenderer> townTiles = new List<SpriteRenderer>();
        readonly List<(Vector2 at, float radius)> lampsHung = new List<(Vector2, float)>();
        readonly List<Light2D> streetLights = new List<Light2D>();
        readonly List<Beat> beats = new List<Beat>();
        SpriteRenderer redLampHeld;

        void MakeTown(Transform people, Transform fx)
        {
            streets = new GameObject("Streets").transform;
            streets.SetParent(wilds, false);
            streets.gameObject.SetActive(false);
            for (int i = 0; i < StreetLights; i++) streetLights.Add(LightAt(streets, LampFire));
            redLampHeld = bank.Make("town_redlamp", people, 0, false);
            redLampHeld.enabled = false;
            for (int i = 0; i < flow.World.Town.Watchmen; i++)
            {
                var b = new Beat { Rig = FigureRig.Create(bank, "Watchman " + i, people), Sight = new FanMesh("Sight " + i, fx, bank.flat, DangerFillOrder), Lamp = LightAt(streets, LampFire), Mark = bank.Make("town_mark_ask", fx, ArcOrder, false) };
                b.Rig.Dress(Wardrobe.Watchman(i));
                b.Rig.gameObject.SetActive(false);
                b.Mark.enabled = false;
                beats.Add(b);
            }
        }

        Light2D LightAt(Transform parent, Color c)
        {
            Light2D l = Instantiate(playerLight, parent);
            l.color = c;
            l.enabled = false;
            return l;
        }

        Color TownLight(float dark) => dark < 0.5f ? Color.Lerp(TownSky, TownDusk, dark * 2) : Color.Lerp(TownDusk, TownNight, dark * 2 - 1);

        void ResetTown(World w)
        {
            streets.gameObject.SetActive(w.InTown);
            redLampHeld.enabled = false;
            foreach (Beat b in beats) Dismiss(b);
            if (!w.InTown || townOf == w.LandMap) return;
            townOf = w.LandMap;
            List<PlainTile> tiles = TownGround.Of(townOf, w.Town);
            for (int i = 0; i < tiles.Count; i++)
            {
                if (i == townTiles.Count) townTiles.Add(bank.Make(tiles[i].Picture, streets, 0));
                SpriteRenderer r = townTiles[i];
                r.sprite = bank.Get(tiles[i].Picture);
                r.sortingOrder = GroundOrder + tiles[i].Layer;
                r.transform.localPosition = tiles[i].At.ToUnity();
                r.enabled = true;
            }
            for (int i = tiles.Count; i < townTiles.Count; i++) townTiles[i].enabled = false;
            lampsHung.Clear();
            for (int i = 0; i < townOf.Props.Count; i++)
            {
                (Core.Vec2 at, float radius) = TownGround.LampOf(townOf.Props[i]);
                if (radius <= 0) continue;
                bool flip = i % 2 == 1 && TownGround.Turns(townOf.Props[i]); // the same as in ResetWilds
                lampsHung.Add((townOf.Ground.Solid[i].Position.ToUnity() + new Vector2(flip ? -at.X : at.X, at.Y), radius));
            }
        }

        static void Dismiss(Beat b)
        {
            b.Here = b.Lamp.enabled = b.Mark.enabled = false;
            b.Sight.Hide();
            if (b.Rig.gameObject.activeSelf) b.Rig.gameObject.SetActive(false);
        }

        /// <summary>Before each tick, so that walking stays as smooth as the screen.</summary>
        void RememberWatch(World w)
        {
            for (int i = 0; i < beats.Count && i < w.Watch.Count; i++) beats[i].Before = w.Watch[i].Position.ToUnity();
        }

        void ShowTown(World w)
        {
            if (!w.InTown) return;
            float dark = w.Darkness;
            // Only the nearest lamps are lit for real. The picture is never wide enough to notice.
            if (dark > 0) lampsHung.Sort((a, b) => (a.at - playerAt).sqrMagnitude.CompareTo((b.at - playerAt).sqrMagnitude));
            for (int i = 0; i < streetLights.Count; i++)
            {
                Light2D l = streetLights[i];
                l.enabled = dark > 0.02f && i < lampsHung.Count;
                if (!l.enabled) continue;
                l.transform.localPosition = lampsHung[i].at;
                l.pointLightOuterRadius = lampsHung[i].radius;
                l.intensity = dark * (1.05f + 0.05f * Mathf.Sin(time * 5.3f + lampsHung[i].at.x * 7)); // by the place, for the order in the list changes
            }
            bool red = w.Bag.Exists(i => i.Def.Id == World.RedLamp && w.IsWorn(i));
            playerLight.intensity = Mathf.Lerp(0.42f, red ? 1.1f : 0.6f, dark);
            playerLight.color = red ? Color.Lerp(playerLightColor, RedFire, dark) : playerLightColor;
            redLampHeld.enabled = red && dark > 0.3f && w.PlayerAlive;
            if (redLampHeld.enabled)
            {
                redLampHeld.transform.localPosition = playerAt + new Vector2(FigureRig.FacingOf(w.PlayerFacing.ToUnity()) == Facing.Left ? -0.5f : 0.5f, 0.75f);
                redLampHeld.sortingOrder = OrderAt(playerAt.y) + 2;
            }
            for (int i = 0; i < beats.Count; i++)
            {
                if (i < w.Watch.Count) ShowWatchman(w, w.Watch[i], beats[i], i);
                else if (beats[i].Here) Dismiss(beats[i]);
            }
        }

        void ShowWatchman(World w, Watchman m, Beat b, int number)
        {
            Vector2 now = m.Position.ToUnity();
            if (!b.Here) { b.Here = true; b.Before = b.Last = now; b.Rig.gameObject.SetActive(true); }
            Vector2 at = Vector2.Lerp(b.Before, now, flow.TickFraction);
            b.Stride += Vector2.Distance(at, b.Last) * 4.2f;
            b.Last = at;
            Vector2 facing = m.Facing.ToUnity();
            b.Rig.Show(at, OrderAt(at.y), new Pose { Facing = FigureRig.FacingOf(facing), Moving = m.Moving, Stride = b.Stride, Time = time + number * 1.7f });
            b.Lamp.enabled = true;
            b.Lamp.transform.localPosition = at + AtHand + facing * 0.7f;
            b.Lamp.pointLightOuterRadius = 3.2f;
            b.Lamp.intensity = 1.2f;

            // What he sees is drawn exactly as the rules have it: as far, as wide, and cut off by the same walls.
            bool chase = m.State == WatchState.Chase, passes = w.Excuse != null && !chase;
            float aim = Mathf.Atan2(facing.y, facing.x), half = w.Town.SeeArc * Mathf.Deg2Rad / 2, range = w.SightOf(m);
            Color ink = passes ? new Color(0.55f, 0.85f, 0.75f) : Color.Lerp(new Color(1, 0.88f, 0.56f), new Color(1, 0.34f, 0.22f), chase ? 1 : m.Notice);
            for (int i = 0; i < FanMesh.Rays; i++)
            {
                b.Sight.Inner[i] = 0;
                b.Sight.Outer[i] = Reach(at, FanMesh.Angle(aim - half, aim + half, i), range);
                b.Sight.Alpha[i] = passes ? 0.12f : 0.2f + 0.14f * m.Notice;
            }
            b.Sight.Show(at, aim - half, aim + half, ink, ink);

            b.Mark.enabled = chase || m.State != WatchState.Walk || m.Notice > 0.05f;
            if (!b.Mark.enabled) return;
            b.Mark.sprite = bank.Get(chase ? "town_mark_see" : "town_mark_ask");
            b.Mark.transform.localPosition = at + new Vector2(0, 2.75f + (chase ? 0.05f * Mathf.Abs(Mathf.Sin(time * 9)) : 0));
            b.Mark.color = new Color(1, 1, 1, chase || m.State != WatchState.Walk ? 1 : 0.35f + 0.65f * m.Notice);
        }
    }
}
