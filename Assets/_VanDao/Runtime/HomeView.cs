using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VanDao.Core;

namespace VanDao
{
    /// <summary>One's own cave as it is lived in: what stands where, what it does to its neighbours, who came to see it. Reads all of it and changes nothing.</summary>
    public sealed partial class StageView
    {
        static readonly Color FeedsInk = new Color(0.62f, 0.95f, 0.70f), HurtsInk = new Color(1, 0.42f, 0.36f), DoorInk = new Color(1, 0.90f, 0.62f);
        readonly List<LineRenderer> homeLines = new List<LineRenderer>();
        readonly List<Pelt> homePelts = new List<Pelt>();
        FigureRig homeGuest;
        Light2D homeLamp, homeFire;
        Vector2 homeGuestAt;
        int homeLinesUsed;
        float homeShiver, homeSmoke;

        void MakeHome(Transform people)
        {
            homeGuest = FigureRig.Create(bank, "Guest", people);
            homeGuest.gameObject.SetActive(false);
            homeLamp = Instantiate(playerLight, people);
            homeFire = Instantiate(playerLight, people);
            homeLamp.enabled = homeFire.enabled = false;
        }

        void HomeLine(Vector2 a, Vector2 b, float width, Color from, Color to)
        {
            if (homeLinesUsed == homeLines.Count) homeLines.Add(Lines.Make("Home link", landFx, bank.flat, ShadowOrder + 2, false));
            LineRenderer l = homeLines[homeLinesUsed++];
            l.positionCount = 2;
            l.SetPosition(0, a);
            l.SetPosition(1, b);
            l.startWidth = width * 0.6f; l.endWidth = width; // it widens towards the one it goes to
            l.startColor = from; l.endColor = to;
            l.enabled = true;
        }

        static string PictureOf(World w, HomePiece p) =>
            !p.Def.IsBed ? p.Def.Id == HomeDef.Lantern && !w.LanternLit ? "home_lantern_off" : "home_" + p.Def.Id
            : w.PlantIn(p.Def.Id) == null ? "home_bed" : w.BedLeft(p.Def.Id) == 0 ? "home_bed_ripe" : "home_bed_sprout";
        static bool LiesFlat(PieceDef d) => d.Radius <= 0;

        void ShowHome(World w, float dt)
        {
            homeLinesUsed = 0;
            bool here = w.AtHome && w.Home != null && !w.Dreaming && !w.OnRiver;
            homeLamp.enabled = homeFire.enabled = false;
            string guest = here ? w.GuestId : null;
            if (homeGuest.gameObject.activeSelf != (guest != null)) homeGuest.gameObject.SetActive(guest != null);
            int pelts = 0;
            if (here)
            {
                homeShiver = Mathf.Max(0, homeShiver - dt);
                Vector2 corner = w.CornerAt.ToUnity();
                LandThing("home_corner", corner, StainOrder + 2);
                foreach (HomePiece p in w.HomePieces)
                {
                    if (p.Def == w.HomeHeld) continue; // drawn where it would go
                    Vector2 at = p.At.ToUnity();
                    ShowPiece(w, p, at, dt);
                }
                ShowHeld(w);
                if (guest != null)
                {
                    homeGuestAt = w.GuestAt.ToUnity();
                    Vector2 table = w.PieceAt(HomeDef.Table).At.ToUnity();
                    homeGuest.Dress(Wardrobe.Person(w, guest));
                    homeGuest.Show(homeGuestAt, OrderAt(homeGuestAt.y), new Pose { Facing = table.x > homeGuestAt.x ? Facing.Right : Facing.Left, Time = time, Seated = true });
                }
                ShowKeeper(w);
                if (w.PieceAt(HomeDef.Nest) is HomePiece nest)
                    foreach (Companion c in w.AtNest)
                    {
                        if (pelts == 2) break; // more would only be a heap
                        if (pelts == homePelts.Count) homePelts.Add(new Pelt { View = bank.Make("beast_weasel_0_sit", landRoot, 0), Shade = bank.Make("shadow", landRoot, ShadowOrder, false) });
                        Draw(homePelts[pelts], c.Def.Id, w.StageOf(c), null, nest.At.ToUnity() + new Vector2(pelts == 0 ? -0.2f : 0.3f, pelts == 0 ? 0 : 0.12f), new Core.Vec2(pelts == 0 ? 1 : -1, 0), false, 0, dt);
                        pelts++;
                    }
            }
            for (int i = pelts; i < homePelts.Count; i++) Hide(homePelts[i]);
            for (int i = homeLinesUsed; i < homeLines.Count; i++) homeLines[i].enabled = false;
        }

        void ShowPiece(World w, HomePiece p, Vector2 at, float dt)
        {
            string id = p.Def.Id;
            Vector2 shown = id == HomeDef.Chimes && homeShiver > 0 ? at + new Vector2(0.02f * Mathf.Sin(time * 40), 0) : at;
            LandThing(PictureOf(w, p), shown, LiesFlat(p.Def) ? StainOrder + 2 : OrderAt(at.y));
            if (id == HomeDef.Rack && w.OnRack != null) LandThing("home_rack_blade", at, OrderAt(at.y) + 1);
            if (id == HomeDef.Lantern && w.LanternLit) Glow(homeLamp, at + new Vector2(0.24f, 1.4f), new Color(1, 0.78f, 0.46f), 0.62f + 0.04f * Mathf.Sin(time * 3), 3.8f);
            if (id == HomeDef.Hearth) Glow(homeFire, at + new Vector2(0, 0.1f), new Color(1, 0.55f, 0.28f), 0.45f + 0.08f * Mathf.Sin(time * 9), 2.2f);
            if (id != HomeDef.Incense || dt <= 0) return;
            for (homeSmoke += dt * 2.2f; homeSmoke > 1; homeSmoke--) bits.Spawn(Bit.Mist, at + new Vector2(0, 1.12f), new Vector2(bits.Range(-0.06f, 0.06f), 0.4f), 1.8f, 0.09f);
        }

        void Glow(Light2D l, Vector2 at, Color ink, float strength, float reach)
        {
            l.enabled = true;
            l.color = ink;
            l.intensity = strength;
            l.pointLightOuterRadius = reach;
            l.transform.localPosition = at;
        }

        /// <summary>What is in the hands, and every link as it would be if it were put down here.</summary>
        void ShowHeld(World w)
        {
            string near = w.WildThing;
            HomePiece looked = w.HomeHeld == null && near != null && near.StartsWith("home.", System.StringComparison.Ordinal) ? w.PieceAt(near.Substring(5)) : null;
            if (w.HomeHeld == null && looked == null) return;
            List<HomeLink> links = w.HomeLinks();
            foreach (HomeLink l in links)
            {
                if (looked != null && l.From != looked && l.To != looked) continue; // standing beside one shows only what it has to do with
                Color ink = l.Feeds ? FeedsInk : HurtsInk;
                float beat = 0.55f + 0.25f * Mathf.Sin(time * (l.Feeds ? 3 : 9)), share = looked != null ? 0.6f : 1;
                HomeLine(l.From.At.ToUnity(), l.To.At.ToUnity(), l.Feeds ? 0.09f : 0.06f, new Color(ink.r, ink.g, ink.b, 0.35f * share), new Color(ink.r, ink.g, ink.b, beat * share));
            }
            if (w.HomeHeld == null) return;
            HomeBreath b = w.BreathOf(links);
            if (b.Door != null) HomeLine(b.Door.At.ToUnity(), w.Map(Place.Cave).Points["seat"].ToUnity(), b.Level > 0 ? 0.05f + 0.03f * b.Level : 0.03f, new Color(DoorInk.r, DoorInk.g, DoorInk.b, 0.3f), new Color(DoorInk.r, DoorInk.g, DoorInk.b, b.Choked ? 0.15f : 0.75f));
            Vector2 ghost = w.HomeGhost.ToUnity();
            bool fits = w.GhostFits;
            SpriteRenderer r = LandThing(PictureOf(w, new HomePiece { Def = w.HomeHeld }), ghost, LiesFlat(w.HomeHeld) ? StainOrder + 3 : OrderAt(ghost.y) + 1);
            r.color = fits ? new Color(1, 1, 1, 0.8f) : new Color(1, 0.5f, 0.45f, 0.55f);
            LandRing(ghost, Mathf.Max(0.3f, w.HomeHeld.Radius + 0.1f), 0.05f, fits ? FeedsInk : HurtsInk);
        }

        void ShowKeeper(World w)
        {
            Vector2 crack = w.CrackAt.ToUnity();
            if (w.PuppetMet || w.HomeTraces >= 3) LandThing("home_crack", crack, StainOrder + 1);
            if (w.HomeNews == "cups" && w.HomePieces.Count > 0) LandThing("home_cups", w.Map(Place.Cave).Points["seat"].ToUnity() + new Vector2(0.55f, -0.3f), StainOrder + 3);
            HomeWatch h = w.HomeWatch;
            Vector2 at;
            string picture;
            bool flip = false;
            if (h != null)
            {
                at = h.Position.ToUnity();
                flip = h.Facing.X < 0;
                picture = h.Step == WatchStep.Hush || h.Step == WatchStep.Listen ? "home_puppet_hark" : h.Step == WatchStep.Walk ? "home_puppet_walk_" + (int)(time * 7) % 2 : "home_puppet_walk_" + (int)(time * (h.Step == WatchStep.Slow ? 1.5f : 4)) % 2;
                // It listens: the ring closes while one may still stop, and then stands white until it is over.
                if (h.Step == WatchStep.Hush) LandRing(at, Mathf.Lerp(2.2f, 0.7f, Mathf.Clamp01((w.TimeMs - h.StepMs) / (float)w.Home.HushMs)), 0.07f, RockOrange);
                else if (h.Step == WatchStep.Listen) LandRing(at, 0.7f, 0.08f, RingWhite, 1 - Mathf.Clamp01((w.TimeMs - h.StepMs) / (float)w.Home.ListenMs));
                else if (h.Step == WatchStep.Slow) LandRing(at, 0.9f, 0.06f, DoorInk, 1 - Mathf.Clamp01((w.TimeMs - h.StepMs) / (float)w.Home.LastWorkMs));
            }
            else if (w.PuppetHere) { at = w.PuppetAt.ToUnity(); picture = w.PuppetStopped ? "home_puppet_still" : "home_puppet"; }
            else return;
            SpriteRenderer r = LandThing(picture, at, OrderAt(at.y));
            r.flipX = flip;
        }

        void HomeEvent(GameEvent e)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.HomePlaced: bits.Burst(Bit.Mist, 10, at + Vector2.up * 0.05f, 1.4f, 0.4f, 0.14f); shake = Mathf.Max(shake, 0.02f); break;
                case EventKind.HomeCut: bits.Burst(Bit.Qi, 14, at + Vector2.up * 0.3f, 1.8f, 0.7f, 0.1f); break;
                case EventKind.HomeStirred: homeShiver = 1.6f; break;
                case EventKind.HomeHeard: bits.Burst(Bit.Mist, 16, at + Vector2.up * 0.2f, 2, 0.5f, 0.18f); homeShiver = 1; break;
                case EventKind.HomeWound: bits.Burst(Bit.Gold, 14, at + Vector2.up * 0.6f, 1.6f, 0.9f, 0.09f); break;
            }
        }
    }
}
