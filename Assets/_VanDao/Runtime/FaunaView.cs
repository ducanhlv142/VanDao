using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>What lives out there without anything being the matter with it, what is kept by something, and what keeps it. Reads the world, changes nothing.</summary>
    public sealed partial class StageView
    {
        const float SeenWide = 17, SeenHigh = 12, WingsUp = 1.5f;
        static readonly Color RareGlow = new Color(1, 0.90f, 0.62f);

        readonly BeastFrames frames = new BeastFrames();
        readonly Dictionary<Critter, Pelt> herd = new Dictionary<Critter, Pelt>();
        readonly List<Pelt> freePelts = new List<Pelt>();
        readonly List<Critter> goneCritters = new List<Critter>();
        Transform herdIn;
        SpriteRenderer altar, sphinx, overhead;
        /// <summary>How long until something passes high above, and which one it is.</summary>
        float overIn = 45, sphinxLooks;
        int overKind = -1;
        Vector2 overAt, overWay;
        LineRenderer pounceLane, pounceEdge, pullRing;

        void MakeFauna(Transform people, Transform fx)
        {
            herdIn = people;
            altar = bank.Make("fortune_altar", people, 0);
            sphinx = bank.Make("fortune_altar", people, 0);
            overhead = bank.Make("shadow", people, ShadowOrder, false);
            sphinx.enabled = overhead.enabled = false;
            pounceLane = Lines.Make("Pounce lane", fx, bank.flat, DangerFillOrder, false);
            pounceEdge = Lines.Make("Pounce done", fx, bank.flat, DangerEdgeOrder, false);
            pullRing = Lines.Make("Mouth", fx, bank.flat, DangerEdgeOrder, true);
        }

        void HideFauna()
        {
            foreach (Pelt p in herd.Values) { Hide(p); freePelts.Add(p); }
            herd.Clear();
            overKind = -1;
            altar.enabled = sphinx.enabled = overhead.enabled = pounceLane.enabled = pounceEdge.enabled = pullRing.enabled = false;
        }

        /// <summary>One picture of a beast. The older kinds have theirs in the bank, two to a gait; the others are painted as they are needed, four to a gait.</summary>
        void PutBeast(SpriteRenderer r, string kind, int age, string pose, float step, Vector2 at, int order, bool flip)
        {
            if (!frames.Has(kind)) { Put(r, "beast_" + kind + "_" + age + "_" + pose, at, order, flip); return; }
            string gait = pose == "act" ? "act" : pose.StartsWith("run", System.StringComparison.Ordinal) ? "run" : pose.StartsWith("walk", System.StringComparison.Ordinal) ? "walk" : "stand";
            Sprite s = frames.Of(kind, age, gait, (int)(gait == "act" ? time * 7 : gait == "stand" ? time * 3.5f : step) & 3);
            r.enabled = s != null;
            if (s == null) return;
            r.sprite = s;
            r.flipX = flip;
            r.transform.localPosition = at;
            r.sortingOrder = order;
        }

        void ShowFauna(World w, float dt)
        {
            frames.Tick();
            if (w.Beasts == null || !w.InLand) { if (herd.Count > 0 || altar.enabled || sphinx.enabled || overKind >= 0) HideFauna(); return; }
            if (w.Wild != null) frames.Expect(w.Wild.Def.Id, w.WildAge);
            if (w.AllyHere) frames.Expect(w.Walking.Def.Id, w.StageOf(w.Walking));
            ShowHerd(w, dt);
            ShowKept(w, dt);
            ShowSphinx(w, dt);
            ShowPassing(w, dt);
        }

        void ShowHerd(World w, float dt)
        {
            goneCritters.Clear();
            foreach (var kv in herd) if (!Near(kv.Key) || !w.Critters.Contains(kv.Key)) goneCritters.Add(kv.Key);
            foreach (Critter c in goneCritters) { Hide(herd[c]); freePelts.Add(herd[c]); herd.Remove(c); }
            Critter hunter = null;
            foreach (Critter c in w.Critters)
            {
                if (!Near(c)) continue;
                if (!herd.TryGetValue(c, out Pelt p))
                {
                    if (freePelts.Count == 0) p = new Pelt { View = bank.Make("beast_weasel_0_sit", herdIn, 0), Shade = bank.Make("shadow", herdIn, ShadowOrder, false) };
                    else { p = freePelts[freePelts.Count - 1]; freePelts.RemoveAt(freePelts.Count - 1); }
                    herd[c] = p;
                    p.View.color = Color.white;
                }
                ShowCritter(w, c, p, dt);
                if (c.Mood == FaunaMood.Crouch) hunter = c;
            }
            pounceLane.enabled = pounceEdge.enabled = hunter != null;
            if (hunter == null) return;
            // As long and as wide as the leap, and it fills while it waits.
            float done = Mathf.Clamp01((w.TimeMs - hunter.FromMs) / (float)w.Fauna.CrouchMs);
            Vector2 from = hunter.Position.ToUnity(), way = hunter.Facing.ToUnity() * w.Fauna.PounceFar;
            Strip(pounceLane, from, from + way, w.Fauna.PounceWide * 2, new Color(1, 0.62f, 0.28f, 0.20f));
            Strip(pounceEdge, from, from + way * done, w.Fauna.PounceWide * 2, done > 0.5f ? new Color(1, 0.94f, 0.80f, 0.34f) : new Color(1, 0.62f, 0.28f, 0.26f));
        }

        bool Near(Critter c) => Mathf.Abs(c.Position.X - playerAt.x) < SeenWide && Mathf.Abs(c.Position.Y - playerAt.y) < SeenHigh;

        static void Strip(LineRenderer l, Vector2 from, Vector2 to, float wide, Color c)
        {
            l.positionCount = 2;
            l.SetPosition(0, from);
            l.SetPosition(1, to);
            l.startWidth = l.endWidth = wide;
            l.startColor = l.endColor = c;
        }

        void ShowCritter(World w, Critter c, Pelt p, float dt)
        {
            string id = c.Def.Id;
            bool own = frames.Has(id), runs = own || Mounts.Carries(id);
            float since = (w.TimeMs - c.FromMs) / 1000f, lift = c.Def.Air ? WingsUp + 0.12f * Mathf.Sin(time * 1.7f + c.Pack) : 0;
            if (c.Mood == FaunaMood.Pounce) lift = Mathf.Sin(Mathf.Clamp01(since * 1000 / w.Fauna.PounceMs) * Mathf.PI) * 0.5f;
            bool quick = c.Mood == FaunaMood.Flee || c.Mood == FaunaMood.Pounce || c.Def.Air || c.Def.Fierce && c.Moving && c.Mood == FaunaMood.Stalk && Vector2.Distance(p.At, playerAt) > w.Fauna.StalkAt * 1.7f;
            string pose = c.Mood == FaunaMood.Crouch ? "act" : (quick || c.Mood == FaunaMood.Pounce) && runs && (c.Moving || c.Def.Air) ? "run_" + (int)p.Step % 2 : null;
            if (c.Def.Air && !c.Moving) p.Step += dt * 7;
            Draw(p, id, 1, pose, c.Position.ToUnity(), c.Facing, c.Moving, lift, dt);
            if (c.Def.Air) { p.View.sortingOrder = OrderAt(c.Position.Y - 1); if (w.AtSky) p.Shade.enabled = false; }
            Color tint = c.Mood == FaunaMood.Rest && since < 0.16f ? new Color(1, 0.72f, 0.68f) : Color.white;
            if (c.Mood == FaunaMood.Down) tint = new Color(0.7f, 0.7f, 0.78f, Mathf.Clamp01(1.6f - since));
            p.View.color = tint;
            if (c.Mood == FaunaMood.Curious && !c.Moving && w.WildThing == "critter." + c.Def.Kind && Vector2.Distance(p.At, playerAt) < 1.6f) Lines.Ellipse(peltRing, p.At, 0.55f + 0.05f * Mathf.Sin(time * 4), 0.27f + 0.025f * Mathf.Sin(time * 4), 0.05f, PerkGold);
        }

        void ShowKept(World w, float dt)
        {
            GreatState k = w.KeeperHere;
            altar.enabled = pullRing.enabled = false;
            if (k == null) return;
            Vector2 at = w.FortuneAt.ToUnity();
            if (Vector2.Distance(at, playerAt) > SeenWide * 1.3f) return;
            if (k.Phase != GreatPhase.Slain) frames.Expect(k.Def.Id, 1);
            Put(altar, k.Phase == GreatPhase.Slain ? "fortune_open" : "fortune_altar", at, OrderAt(at.y));
            if (k.Phase == GreatPhase.Down && dt > 0 && bits.Range(0, 1) < 0.25f) bits.Spawn(Bit.Gold, at + new Vector2(bits.Range(-0.6f, 0.6f), 0.9f), new Vector2(0, 0.8f), 0.9f, 0.08f);
            float pull = w.FightsGreat ? w.GreatPulls01 : 0;
            if (pull <= 0) return;
            Vector2 mouth = w.ShadePos.ToUnity();
            bool eats = w.Fought.Def.Trick == GreatTrick.Swallow;
            float wide = eats ? 5 : 1.6f, turn = 1 - Mathf.Repeat(time * (eats ? 1.4f : -0.8f), 1);
            Lines.Ellipse(pullRing, mouth, 0.5f + wide * turn, 0.3f + wide * 0.6f * turn, 0.06f, Inked(eats ? WatchRed : BreathJade, 0.7f * (1 - Mathf.Abs(turn * 2 - 1))));
            if (dt <= 0) return;
            float a = bits.Range(0, 6.2832f);
            var far = new Vector2(Mathf.Cos(a) * wide, Mathf.Sin(a) * wide * 0.6f);
            if (eats) bits.Spawn(Bit.Mist, mouth + far + Vector2.up * 0.4f, -far * 1.6f, 0.55f, 0.2f);
            else bits.Spawn(Bit.Qi, mouth + far * 0.6f + Vector2.up * 0.2f, new Vector2(0, 1.6f), 0.8f, 0.12f);
        }

        void ShowSphinx(World w, float dt)
        {
            sphinx.enabled = false;
            sphinxLooks -= dt;
            if (!w.SphinxHere) return;
            Vector2 at = w.SphinxAt.ToUnity();
            if (Vector2.Distance(at, playerAt) > SeenWide * 1.3f) return;
            PutBeast(sphinx, "sphinx", 1, sphinxLooks > 0 ? "act" : "sit", 0, at, OrderAt(at.y), playerAt.x < at.x - 0.3f);
            sphinx.color = w.SphinxSleeps ? new Color(0.78f, 0.78f, 0.86f) : Color.white;
        }

        static readonly string[] Passing = { "shade_whale", "shade_dragon", "shade_phoenix" };
        /// <summary>Now and then something very large goes over, and nobody down here ever learns where to. Only its shadow is seen.</summary>
        void ShowPassing(World w, float dt)
        {
            overhead.enabled = false;
            if (w.AtNether || w.Dreaming || w.AtMarket || w.Hunted || w.InTrial) { overKind = -1; return; }
            if (overKind < 0)
            {
                overIn -= dt;
                if (overIn > 0) return;
                overIn = Random.Range(110f, 230f);
                overKind = Random.Range(0, Passing.Length);
                float side = Random.value < 0.5f ? -1 : 1;
                overAt = playerAt + new Vector2(-side * 20, Random.Range(-3f, 3f));
                overWay = new Vector2(side * 3.6f, Random.Range(-0.35f, 0.35f));
            }
            overAt += overWay * dt;
            if (Mathf.Abs(overAt.x - playerAt.x) > 24 || Mathf.Abs(overAt.y - playerAt.y) > 16) { overKind = -1; return; }
            Sprite s = frames.Of(Passing[overKind], 1, "stand", (int)(time * 3) & 3);
            if (s == null) return;
            overhead.enabled = true;
            overhead.sprite = s;
            overhead.flipX = overWay.x < 0;
            overhead.transform.localPosition = overAt;
            overhead.sortingOrder = ShadowOrder;
            overhead.color = new Color(1, 1, 1, 0.26f * Mathf.Clamp01((22 - Mathf.Abs(overAt.x - playerAt.x)) / 6));
        }

        /// <summary>The ones that keep something, painted as they move. They have no hiding place.</summary>
        void ShowKeeperBody(World w, Vector2 at)
        {
            foeBody.transform.localScale = Vector3.one;
            bool raised = w.Shade == ShadePhase.Telegraph, asleep = w.Shade == ShadePhase.Idle, pulls = w.GreatPulls01 > 0;
            float shiver = raised && w.ShadeElapsedMs > w.FoeTelegraphMs * 0.6f ? (int)(time * 30) % 2 / 42f : 0;
            float left = Mathf.Abs(w.ShadeFacing.X) > 0.1f ? w.ShadeFacing.X : foeBody.flipX ? -1 : 1;
            string pose = raised || pulls ? "act" : w.Shade == ShadePhase.Chase && !w.FoeHeld ? w.GreatAngry ? "run" : "walk" : "sit";
            PutBeast(foeBody, w.Foe.Id, 1, pose, greatWalked * 3, at + new Vector2(shiver, 0), OrderAt(at.y), left < 0);
            foeBody.color = asleep ? new Color(0.78f, 0.78f, 0.84f) : greatHitAge < 0.1f ? new Color(1, 0.86f, 0.80f) : w.FoeHeld ? new Color(0.76f, 0.78f, 0.92f) : w.GreatAngry ? new Color(1, 0.88f, 0.84f) : Color.white;
        }

        void FaunaEvent(GameEvent e)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.CritterCurious: Wave(at, 0.7f, PerkGold); break;
                case EventKind.CritterFled: bits.Burst(Bit.Mist, 8, at + Vector2.up * 0.1f, 1.8f, 0.4f, 0.15f); break;
                case EventKind.CritterHowls: Wave(at + Vector2.up * 0.6f, 2.4f, WatchRed); break;
                case EventKind.CritterCrouches: bits.Burst(Bit.Mist, 6, at + Vector2.up * 0.05f, 1.2f, 0.4f, 0.14f); break;
                case EventKind.CritterHit: bits.Burst(Bit.Spark, 9, at + Vector2.up * 0.5f, 2.4f, 0.35f, 0.1f); Hit(0.03f, 0.05f); break;
                case EventKind.CritterDown: bits.Burst(Bit.Mist, 18, at + Vector2.up * 0.2f, 1.8f, 0.6f, 0.2f); break;
                case EventKind.RareOmen: boltFlash = Mathf.Max(boltFlash, 0.4f); bits.Burst(Bit.Gold, 30, playerAt + Vector2.up * 2.4f, 3, 1.6f, 0.1f); break;
                case EventKind.SphinxWakes: Wave(at + Vector2.up, 2.4f, RareGlow); sphinxLooks = 2.5f; break;
                case EventKind.SphinxNods: Wave(at + Vector2.up, 1.2f, RareGlow); sphinxLooks = 1.2f; break;
                case EventKind.SphinxShuts: bits.Burst(Bit.Mist, 14, at + Vector2.up * 0.4f, 1.6f, 0.7f, 0.2f); break;
                case EventKind.SphinxGives: Wave(at + Vector2.up, 3, RareGlow); bits.Burst(Bit.Gold, 34, at + Vector2.up * 1.4f, 2.6f, 1.4f, 0.1f); sphinxLooks = 3; break;
                case EventKind.RareProud: Wave(at, 3, RareGlow); break;
                case EventKind.KeeperPulls: shake = Mathf.Max(shake, 0.06f); break;
                case EventKind.KeeperGrows: Wave(at, 1.6f, BreathJade); break;
            }
        }
    }
}
