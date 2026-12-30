using UnityEngine;
using UnityEngine.Rendering.Universal;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The young beast that lives in a land, the one that walks along, and the yard on the plain. Reads the world, changes nothing.</summary>
    public sealed partial class StageView
    {
        const float DiveSeconds = 0.45f;
        static readonly Color CatLamp = new Color(1, 0.72f, 0.36f), CatFlame = new Color(0.46f, 0.94f, 0.82f), WatchRed = new Color(1, 0.42f, 0.34f), PerkGold = new Color(1, 0.84f, 0.40f);

        /// <summary>One small animal: its picture, its shadow, and where it was drawn last.</summary>
        sealed class Pelt { public SpriteRenderer View, Shade; public Vector2 At; public bool Left, Shown; public float Step; }

        Pelt wildPelt, allyPelt;
        SpriteRenderer pebble, beastYard, oldThing, doorBowl, earth;
        LineRenderer peltRing, pebbleRing, trailRing;
        Light2D peltLight;
        PlainMap yardOn;
        float peltFlow;

        void MakeBeasts(Transform people, Transform fx)
        {
            Pelt One() => new Pelt { View = bank.Make("beast_weasel_0_sit", people, 0), Shade = bank.Make("shadow", people, ShadowOrder, false) };
            wildPelt = One();
            allyPelt = One();
            pebble = bank.Make("beast_pebble", fx, WeatherOrder, false);
            beastYard = bank.Make("beast_yard", people, 0);
            oldThing = bank.Make("beast_mound", people, 0);
            doorBowl = bank.Make("beast_bowl", people, 0);
            earth = bank.Make("beast_mound", people, 0);
            peltRing = Lines.Make("Beast ring", fx, bank.flat, ShadowOrder + 1, true);
            pebbleRing = Lines.Make("Pebble ring", fx, bank.flat, ShadowOrder + 2, true);
            trailRing = Lines.Make("Trail ring", fx, bank.flat, ShadowOrder + 1, false);
            peltLight = Instantiate(playerLight, people);
            MakeKin(fx);
            MakeFauna(people, fx);
            HideBeasts();
        }

        void HideBeasts()
        {
            foreach (Pelt p in new[] { wildPelt, allyPelt }) Hide(p);
            pebble.enabled = beastYard.enabled = oldThing.enabled = doorBowl.enabled = earth.enabled = false;
            peltRing.enabled = pebbleRing.enabled = trailRing.enabled = false;
            peltLight.enabled = false;
            yardOn = null;
            HideKin();
            HideFauna();
        }

        static void Hide(Pelt p) { p.View.enabled = p.Shade.enabled = p.Shown = false; }

        void BeastEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.BeastFound: Wave(at, 1.4f, PerkGold); break;
                case EventKind.BeastStartled: bits.Burst(Bit.Mist, 10, at + Vector2.up * 0.1f, 1.8f, 0.4f, 0.16f); break;
                case EventKind.PebbleCaught: Wave(at, 0.8f, PerkGold); bits.Burst(Bit.Gold, 8, at + Vector2.up * 0.8f, 1.6f, 0.4f, 0.09f); break;
                case EventKind.PebbleMissed: bits.Burst(Bit.Mist, 6, at + Vector2.up * 0.05f, 1.1f, 0.35f, 0.13f); break;
                case EventKind.BeastFled: bits.Burst(Bit.Mist, 16, at + Vector2.up * 0.1f, 2, 0.5f, 0.2f); break;
                case EventKind.BeastJoined: Wave(at, 2, PerkGold); bits.Burst(Bit.Gold, 26, at + Vector2.up * 0.4f, 1.8f, 1.1f, 0.1f); break;
                case EventKind.BeastSmells: Wave(at, 1, Inked(PerkGold, 0.6f)); break;
                case EventKind.BeastOrdered: bits.Burst(e.Tag == CompanionsDef.Weasel ? Bit.Mist : Bit.Qi, 10, at + Vector2.up * 0.15f, 1.8f, 0.4f, 0.14f); if (e.Tag == CompanionsDef.Dog) Wave(at + Vector2.up * 0.4f, 2.6f, Color.white); break;
                case EventKind.BeastStruck:
                    if (e.Tag == CompanionsDef.Otter) bits.Burst(Bit.Splash, 24, at + Vector2.up * 0.4f, 3, 0.5f, 0.14f);
                    else if (e.Tag == CompanionsDef.Weasel) bits.Burst(Bit.Mist, 16, at + Vector2.up * 0.1f, 2.4f, 0.5f, 0.2f);
                    else if (e.Amount > 0) bits.Burst(Bit.Spark, 10, at + Vector2.up * Body, 2.4f, 0.35f, 0.1f);
                    Hit(0.03f, 0.05f);
                    break;
            }
        }

        /// <summary>Small paws are not worth a jump between two ticks, so the picture runs after the rules a little.</summary>
        void Draw(Pelt p, string kind, int age, string pose, Vector2 to, Core.Vec2 facing, bool moving, float lift, float dt)
        {
            bool fresh = !p.Shown || (p.At - to).sqrMagnitude > 9;
            p.At = fresh ? to : Vector2.Lerp(p.At, to, 1 - Mathf.Exp(-28 * dt));
            p.Shown = true;
            p.View.flipY = false;
            if (Mathf.Abs(facing.X) > 0.25f || fresh) p.Left = facing.X < 0;
            p.Step += moving ? dt * 9 : 0;
            string picture = pose ?? (moving ? "walk_" + (int)p.Step % 2 : "sit");
            bool turned = pose == "act" && kind == CompanionsDef.Otter; // it strikes with the end it is not looking with
            PutBeast(p.View, kind, age, picture, p.Step, p.At + Vector2.up * lift, OrderAt(p.At.y), p.Left != turned);
            p.Shade.enabled = true;
            p.Shade.transform.localPosition = p.At;
            p.Shade.color = new Color(1, 1, 1, lift > 0.05f ? 0.35f : 0.6f);
        }

        void ShowBeasts(World w, float dt)
        {
            if (w.Beasts == null) return;
            wildPelt.View.color = allyPelt.View.color = Color.white;
            bool pulse = false;
            burstAt01 += dt;
            kinArrow.enabled = kinPath.enabled = kinRing.enabled = kinPool.enabled = false;
            for (peltFlow += dt; peltFlow > 0.1f; peltFlow -= 0.1f) pulse = true;
            ShowYard(w);
            ShowWild(w, dt, pulse);
            ShowAlly(w, dt, pulse);
            ShowKinStorm(w, dt);
            ShowFauna(w, dt);
            // Only one light goes round: a lamp for the cat, and what comes off a beast out of the old stories.
            bool Shines(CompanionDef d) => d.Id == CompanionsDef.Cat || d.Rare;
            Pelt lamp = w.Wild != null && Shines(w.Wild.Def) ? wildPelt : w.AllyHere && Shines(w.Walking.Def) ? allyPelt : null;
            peltLight.enabled = lamp != null && lamp.Shown;
            if (lamp == null) return;
            bool rare = (lamp == wildPelt ? w.Wild.Def : w.Walking.Def).Rare, awake = lamp == allyPelt && w.StageOf(w.Walking) >= 2;
            peltLight.color = rare ? RareGlow : awake ? CatFlame : CatLamp;
            peltLight.intensity = (rare ? 0.32f : 0.5f) + 0.08f * Mathf.Sin(time * (rare ? 2 : 5));
            peltLight.transform.localPosition = lamp.At + new Vector2(rare ? 0 : lamp.Left ? 0.4f : -0.4f, 0.8f);
            if (rare && lamp == wildPelt && pulse && bits.Range(0, 1) < 0.5f) bits.Spawn(Bit.Gold, lamp.At + new Vector2(bits.Range(-1.1f, 1.1f), bits.Range(0.1f, 1.2f)), new Vector2(0, 0.5f), 1.1f, 0.08f);
        }

        void ShowWild(World w, float dt, bool pulse)
        {
            Wildling b = w.Wild;
            peltRing.enabled = trailRing.enabled = pebbleRing.enabled = pebble.enabled = false;
            if (b == null) { Hide(wildPelt); return; }
            if (b.Def.IsLater) { ShowLaterWild(w, b, dt); return; }
            Vector2 at = b.Position.ToUnity();
            float since = (w.TimeMs - b.MoodFromMs) / 1000f;
            bool digs = b.Def.Bond == BondKind.Creep && b.Mood == WildMood.Calm, hops = b.Mood == WildMood.Hop;
            Draw(wildPelt, b.Def.Id, w.WildAge, digs ? "walk_" + (int)(time * 10) % 2 : null, at, b.Facing, b.Moving, hops ? Mathf.Sin(Mathf.Clamp01(since / 0.42f) * Mathf.PI) * 0.8f : 0, dt);
            if (digs && pulse) bits.Spawn(Bit.Mist, at + new Vector2(b.Facing.X < 0 ? -0.3f : 0.3f, 0.08f), new Vector2(b.Facing.X < 0 ? 1.1f : -1.1f, 0.9f), 0.35f, 0.12f);
            if (!b.Engaged) return;
            if (b.Def.Bond == BondKind.Creep && (b.Mood == WildMood.Perk || b.Mood == WildMood.Watch))
            {
                // The ring closes while its head comes up. Red means it is looking.
                bool looks = b.Mood == WildMood.Watch;
                Lines.Ellipse(peltRing, at, looks ? 0.7f : 1.5f - 0.8f * Mathf.Clamp01(since * 1000 / w.Beasts.PerkMs), looks ? 0.34f : 0.72f - 0.38f * Mathf.Clamp01(since * 1000 / w.Beasts.PerkMs), looks ? 0.08f : 0.05f, looks ? WatchRed : PerkGold);
            }
            else if (b.Def.Bond == BondKind.Trail)
            {
                float far = Vector2.Distance(at, playerAt);
                bool near = far < w.Beasts.TrailNear, late = far > w.Beasts.TrailFar;
                Lines.Ellipse(peltRing, wildPelt.At, w.Beasts.TrailNear, w.Beasts.TrailNear, near ? 0.07f : 0.03f, Inked(near ? WatchRed : PerkGold, near ? 0.9f : 0.35f));
                float share = Mathf.Clamp01(b.Score / (float)w.Beasts.TrailMs);
                if (share > 0.03f) Lines.Ellipse(trailRing, playerAt, 0.6f, 0.28f, 0.07f, Inked(late ? WatchRed : PerkGold, 0.85f), Mathf.Min(share, 0.99f));
            }
            else if (b.Thrown)
            {
                float k = Mathf.Clamp01(since * 1000 / b.SpanMs);
                Vector2 mark = b.Mark.ToUnity(), hand = at + new Vector2(b.Facing.X < 0 ? -0.2f : 0.2f, 0.5f);
                bool under = Vector2.Distance(playerAt, mark) <= w.Beasts.CatchReach;
                Put(pebble, "beast_pebble", Vector2.Lerp(hand, mark + Vector2.up * 0.9f, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * 2.4f), WeatherOrder);
                Lines.Ellipse(pebbleRing, mark, w.Beasts.CatchReach, w.Beasts.CatchReach, under ? 0.08f : 0.05f, under ? Color.white : PerkGold);
                Lines.Ellipse(peltRing, mark, w.Beasts.CatchReach * (1 - k) + 0.04f, w.Beasts.CatchReach * (1 - k) + 0.04f, 0.04f, Inked(PerkGold, 0.8f));
            }
        }

        void ShowAlly(World w, float dt, bool pulse)
        {
            earth.enabled = false;
            if (!w.AllyHere || w.SoulOut && w.Walking.Def.Id != CompanionsDef.Dog) { Hide(allyPelt); return; } // the others sleep while nobody is at home
            Vector2 at = w.AllyPos.ToUnity();
            string kind = w.Walking.Def.Id;
            int age = w.StageOf(w.Walking);
            float ms = w.AllyActMs / 1000f, lift = w.Riding ? Aloft : 0;
            if (w.Astride != null) { DrawSteed(w, allyPelt, kind, age, w.SteedFacing, dt); return; }
            if (age == 3 && pulse && bits.Range(0, 1) < 0.35f) bits.Spawn(Bit.Gold, at + new Vector2(bits.Range(-0.4f, 0.4f), 0.2f + lift), new Vector2(0, 0.7f), 0.8f, 0.07f);
            if (w.AllyUnder)
            {
                Hide(allyPelt);
                Put(earth, "beast_mound", at, StainOrder + 3);
                if (pulse) bits.Burst(Bit.Mist, 3, at + Vector2.up * 0.05f, 0.9f, 0.4f, 0.14f);
                return;
            }
            string pose = w.Ally == AllyAct.Dive ? "act" : w.Ally == AllyAct.Splash && ms > 0.2f ? "act" : w.Ally == AllyAct.Bark ? "act" : w.Ally == AllyAct.Taunt && ms % 0.7f < 0.4f ? "act" : w.Ally == AllyAct.Ram ? "run_" + (int)(time * 12) % 2 : w.Ally >= AllyAct.Rain ? "act" : null;
            if (w.Ally == AllyAct.Dive && ms < DiveSeconds + 0.12f) lift = -0.12f;
            if (w.Ally == AllyAct.Taunt && pose != null) lift = Mathf.Sin(ms % 0.7f / 0.4f * Mathf.PI) * 0.4f;
            Draw(allyPelt, kind, age, pose, at, w.AllyFacing, w.AllyMoving, lift, dt);
            if (w.Ally == AllyAct.Blaze && ms > 0.4f && pulse && w.ShadeHere) bits.Burst(Bit.Gold, 7, w.ShadePos.ToUnity() + Vector2.up * 0.4f, 1.6f, 0.5f, 0.14f);
            if (w.Riding) { allyPelt.View.sortingOrder = OrderAt(0) + 2; allyPelt.Shade.enabled = false; }
            if (w.Ally == AllyAct.Point && !w.AllyMoving) Lines.Ellipse(peltRing, at, 0.6f + 0.1f * Mathf.Sin(time * 6), 0.3f + 0.05f * Mathf.Sin(time * 6), 0.05f, PerkGold); // here
        }

        void ShowYard(World w)
        {
            if (!w.AtPlain) { beastYard.enabled = doorBowl.enabled = false; yardOn = null; }
            else
            {
                Vector2 hut = w.BeastSpot(Place.Plain, CompanionsDef.Hut).ToUnity();
                if (!ReferenceEquals(yardOn, w.LandMap)) { yardOn = w.LandMap; Put(beastYard, "beast_yard", hut, OrderAt(hut.y)); beastYard.color = Color.white; }
                bool hides = playerAt.y > hut.y && playerAt.y < hut.y + 3 && Mathf.Abs(playerAt.x - hut.x) < 2.2f;
                Color c = beastYard.color;
                c.a = Mathf.MoveTowards(c.a, hides ? 0.42f : 1, Time.unscaledDeltaTime * 5);
                beastYard.color = c;
                doorBowl.enabled = false;
                if (w.Heard.Contains("keeper_bowl") && w.KeeperEnd != "rest") Put(doorBowl, "beast_bowl", hut + new Vector2(-0.75f, -0.35f), OrderAt(hut.y - 0.35f));
            }
            string clue = w.OldThing;
            oldThing.enabled = false;
            if (clue == null) return;
            Vector2 at = w.BeastSpot(w.Place, clue).ToUnity();
            Put(oldThing, clue == CompanionsDef.Bowl ? "beast_mound" : "beast_leash", at, OrderAt(at.y));
        }
    }
}
