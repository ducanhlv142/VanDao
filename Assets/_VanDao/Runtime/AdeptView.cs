using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>People who cultivate: the signs of their realm round them, what they throw and call up in a fight, the qi round their body and the second one of them. Reads the world, changes nothing.</summary>
    public sealed partial class StageView
    {
        const int MostAdeptShots = 30, MostAdeptFalls = 20, MostAdeptMarks = 14, MostAuras = 12;

        /// <summary>The signs of one person's realm.</summary>
        sealed class Aura { public LineRenderer Ring; public SpriteRenderer Bead, Child; }
        struct AdeptFall { public Vector2 At; public int Element; public float Age; }

        readonly SpriteRenderer[] adeptShots = new SpriteRenderer[MostAdeptShots], adeptFalls = new SpriteRenderer[MostAdeptFalls];
        readonly LineRenderer[] adeptEdges = new LineRenderer[MostAdeptMarks], adeptCounts = new LineRenderer[MostAdeptMarks];
        readonly Aura[] auras = new Aura[MostAuras];
        readonly List<AdeptFall> adeptFallen = new List<AdeptFall>();
        LineRenderer adeptShell, adeptSignal;
        FigureRig adeptDouble;
        float adeptFlow;
        static readonly string[] ElementWords = { "wood", "fire", "earth", "metal", "water" };

        void MakeAdepts(Transform people, Transform fx)
        {
            for (int i = 0; i < MostAdeptShots; i++) adeptShots[i] = bank.Make("adept_shot_wood", fx, ArcOrder, false);
            for (int i = 0; i < MostAdeptFalls; i++) adeptFalls[i] = bank.Make("adept_fall_wood", people, 0, false);
            for (int i = 0; i < MostAdeptMarks; i++) { adeptEdges[i] = Lines.Make("Adept mark", fx, bank.flat, ShadowOrder + 2, true); adeptCounts[i] = Lines.Make("Adept count", fx, bank.flat, ShadowOrder + 3, true); }
            for (int i = 0; i < MostAuras; i++) auras[i] = new Aura { Ring = Lines.Make("Realm ring", fx, bank.flat, ShadowOrder + 1, true), Bead = bank.Make("adept_bead", people, 0, false), Child = bank.Make("adept_child", people, 0, false) };
            adeptShell = Lines.Make("Adept shell", fx, bank.flat, ArcOrder, false);
            adeptSignal = Lines.Make("Adept signal", fx, bank.flat, ShadowOrder + 3, true);
            adeptDouble = FigureRig.Create(bank, "Adept double", people);
            HideAdepts();
        }

        void HideAdepts()
        {
            foreach (SpriteRenderer r in adeptShots) r.enabled = false;
            foreach (SpriteRenderer r in adeptFalls) r.enabled = false;
            foreach (LineRenderer r in adeptEdges) r.enabled = false;
            foreach (LineRenderer r in adeptCounts) r.enabled = false;
            foreach (Aura a in auras) Hide(a);
            adeptShell.enabled = adeptSignal.enabled = false;
            if (adeptDouble.gameObject.activeSelf) adeptDouble.gameObject.SetActive(false);
            adeptFallen.Clear();
        }
        static void Hide(Aura a) => a.Ring.enabled = a.Bead.enabled = a.Child.enabled = false;

        void AdeptEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.FoeArt: Wave(at, 1.5f, ElementInk[e.Amount]); bits.Burst(BitOf(e.Amount), 14, at + Vector2.up * Body, 2.6f, 0.5f, 0.12f); break;
                case EventKind.FoeShotEnded: bits.Burst(BitOf(e.Amount), e.Tag == "hit" ? 12 : 6, at + Vector2.up * 0.6f, e.Tag == "hit" ? 2.8f : 1.5f, 0.35f, 0.10f); break;
                case EventKind.FoeMarkStruck:
                    if (adeptFallen.Count == MostAdeptFalls) adeptFallen.RemoveAt(0);
                    adeptFallen.Add(new AdeptFall { At = at, Element = e.Amount });
                    bits.Burst(BitOf(e.Amount), 10, at + Vector2.up * 0.1f, 2.2f, 0.45f, 0.13f);
                    shake = Mathf.Max(shake, 0.05f);
                    break;
                case EventKind.FoeShieldHit: bits.Burst(Bit.Qi, 6, at + Vector2.up * Body, 1.8f, 0.3f, 0.09f); Hit(0.03f, 0.04f); break;
                case EventKind.FoeShieldBroke: Wave(at, 1.9f, Color.white); bits.Burst(Bit.Qi, 34, at + Vector2.up * Body, 4, 0.7f, 0.13f); Hit(0.07f, 0.13f); break;
                case EventKind.FoeDoubled: Wave(at, 2.6f, SoulQi); bits.Burst(Bit.Qi, 30, at + Vector2.up * Body, 2.4f, 1, 0.13f); Hit(0.06f, 0.08f); break;
            }
        }
        static Bit BitOf(int element) => element == (int)Element.Fire ? Bit.Spark : element == (int)Element.Metal ? Bit.Gold : element == (int)Element.Water ? Bit.Splash : element == (int)Element.Earth ? Bit.Mist : Bit.Qi;

        /// <summary>True when the raised arm is about something no fan can show.</summary>
        bool ShowAdeptDanger(World w)
        {
            adeptSignal.enabled = false;
            AdeptMove m = w.FoeArt;
            if (m == null || !m.Flies && !m.Falls && m.Shape != "nova") return false;
            if (w.Shade != ShadePhase.Telegraph) return true;
            float done = Mathf.Clamp01(w.ShadeElapsedMs / (float)w.Foe.TelegraphMs);
            Color ink = ElementInk[(int)m.Element];
            Vector2 at = w.ShadePos.ToUnity();
            if (m.Shape == "nova")
            {
                Lines.Ellipse(laneEdge, at, m.Range, m.Range, 0.05f + 0.06f * done, new Color(1, 0.7f + 0.25f * done, 0.3f + 0.5f * done));
                Lines.Ellipse(adeptSignal, at, m.Range * done, m.Range * done, 0.05f, Inked(ink, 0.7f));
                return true;
            }
            // Qi gathers in towards the one who calls it.
            float r = Mathf.Lerp(1.5f, 0.35f, done);
            Lines.Ellipse(adeptSignal, at, r, r, 0.05f + 0.04f * done, Inked(ink, 0.35f + 0.6f * done));
            bool ahead = m.Shape == "wave" || m.Shape == "row" || m.Shape == "fan" && m.Arc < 200;
            if (!ahead) return true;
            lane.positionCount = 2;
            lane.SetPosition(0, at);
            lane.SetPosition(1, at + w.ShadeFacing.ToUnity() * m.Range);
            lane.startWidth = 0.5f;
            lane.endWidth = m.Shape == "fan" ? 2 * m.Range * Mathf.Tan(Mathf.Min(1.2f, m.Arc * Mathf.Deg2Rad / 2)) : 2 * Mathf.Max(0.3f, m.Radius);
            lane.startColor = new Color(1, 0.56f, 0.22f, 0.16f + 0.26f * done);
            lane.endColor = new Color(1, 0.56f, 0.22f, 0.04f + 0.10f * done);
            lane.enabled = true;
            return true;
        }

        void ShowAdepts(World w, float dt)
        {
            bool pulse = false;
            for (adeptFlow += dt; adeptFlow > 0.07f; adeptFlow -= 0.07f) pulse = true;
            int n = 0;
            StageBout show = w.Contest?.Show; // two others, while the player looks on
            foreach (FoeShot s in show != null ? show.Shots : w.FoeShots)
            {
                if (n == MostAdeptShots) break;
                bool gathers = (show != null ? show.TimeMs : w.TimeMs) < s.BornMs;
                SpriteRenderer r = adeptShots[n++];
                Put(r, "adept_shot_" + ElementWords[(int)s.Element], s.Position.ToUnity() + Vector2.up * 0.55f, OrderAt(s.Position.Y) + 1);
                r.transform.localRotation = Quaternion.Euler(0, 0, AngleOf(s.Direction) * Mathf.Rad2Deg);
                r.color = new Color(1, 1, 1, gathers ? 0.45f + 0.3f * Mathf.Sin(time * 30) : 1);
                if (pulse && !gathers) bits.Spawn(BitOf((int)s.Element), s.Position.ToUnity() + Vector2.up * 0.55f, -s.Direction.ToUnity() * 0.6f, 0.3f, 0.08f);
            }
            for (int i = n; i < MostAdeptShots; i++) adeptShots[i].enabled = false;

            n = 0;
            foreach (FoeMark m in show != null ? show.Marks : w.FoeMarks)
            {
                if (n == MostAdeptMarks) break;
                long now = show != null ? show.TimeMs : w.TimeMs;
                float done = 1 - Mathf.Clamp01((m.StrikeMs - now) / (float)Mathf.Max(1, m.WarnMs));
                bool near = m.StrikeMs - now < 260;
                Lines.Ellipse(adeptEdges[n], m.Position.ToUnity(), m.Radius, m.Radius, near ? 0.09f : 0.055f, near ? new Color(1, 0.97f, 0.88f) : new Color(1, 0.62f, 0.26f, 0.5f + 0.5f * done));
                Lines.Ellipse(adeptCounts[n], m.Position.ToUnity(), m.Radius * done, m.Radius * done, 0.045f, Inked(ElementInk[(int)m.Element], 0.75f));
                n++;
            }
            for (int i = n; i < MostAdeptMarks; i++) adeptEdges[i].enabled = adeptCounts[i].enabled = false;

            for (int i = 0; i < MostAdeptFalls; i++)
            {
                adeptFalls[i].enabled = false;
                if (i >= adeptFallen.Count) continue;
                AdeptFall f = adeptFallen[i];
                f.Age += dt;
                adeptFallen[i] = f;
                if (f.Age > 0.42f) continue;
                // Swords and fire come from above, the rest out of the ground. The picture itself is never stretched.
                float drop = f.Element == (int)Element.Metal ? Mathf.Max(0, 1 - f.Age / 0.06f) * 1.4f : 0;
                Put(adeptFalls[i], "adept_fall_" + ElementWords[f.Element], f.At + Vector2.up * drop, OrderAt(f.At.y));
                adeptFalls[i].color = new Color(1, 1, 1, Mathf.Clamp01((0.42f - f.Age) / 0.18f));
            }
            adeptFallen.RemoveAll(f => f.Age > 0.42f);

            // Everybody in sight whose realm can be seen, and whoever is being fought.
            n = 0;
            for (int i = 0; i < locals.Count && n < MostAuras; i++)
            {
                if (!locals[i].Rig.gameObject.activeSelf) continue;
                string id = PersonAt(w, i).Def.Id;
                int stage = w.StageOfPerson(id);
                if (stage < 100 || w.IsVeiled(id) || Mathf.Abs(locals[i].Last.x - playerAt.x) > 13 || Mathf.Abs(locals[i].Last.y - playerAt.y) > 9) continue;
                ShowAura(auras[n++], locals[i].Last, stage / 100, (int)w.ElementOfPerson(id), i * 1.7f, 0.75f, pulse);
            }
            bool fights = w.FoeRealm != null && w.ShadeHere;
            if (fights && w.FoeRealm > Realm.Qi && n < MostAuras) ShowAura(auras[n++], w.ShadePos.ToUnity(), (int)w.FoeRealm, (int)w.FoeElement, 0, 1, pulse);
            for (int i = n; i < MostAuras; i++) Hide(auras[i]);

            adeptShell.enabled = false;
            if (fights && w.FoeShield > 0) Lines.Ellipse(adeptShell, w.ShadePos.ToUnity() + Vector2.up * 0.7f, 0.72f, 0.95f, 0.05f, Inked(Color.Lerp(ElementInk[(int)w.FoeElement], Color.white, 0.35f), 0.55f + 0.2f * Mathf.Sin(time * 5)), w.FoeShield / (float)w.FoeShieldMost);

            bool two = fights && w.FoeDoubled;
            if (adeptDouble.gameObject.activeSelf != two) adeptDouble.gameObject.SetActive(two);
            if (!two) return;
            adeptDouble.Dress(w.ArenaFoe != null ? EntrantLook(w, w.ArenaFoe.Id) : w.RoadDuelling ? DressOf(w, w.RoadFighter) : w.RivalId != null ? Wardrobe.Person(w, w.RivalId) : Wardrobe.Lender);
            Vector2 at = w.FoeDouble.ToUnity();
            Core.Vec2 looks = w.PlayerPos - w.FoeDouble;
            adeptDouble.Show(at + Vector2.up * (0.12f + 0.05f * Mathf.Sin(time * 3)), OrderAt(at.y), new Pose { Facing = FigureRig.FacingOf(looks.ToUnity()), Time = time, Reaching = w.Shade == ShadePhase.Telegraph });
            adeptDouble.Tint(new Color(0.66f, 0.92f, 1, 0.5f));
        }

        /// <summary>From the foundation on a ring of qi turns at the feet, from the core on a bead goes round, and above whoever has a soul sits a child of light.</summary>
        void ShowAura(Aura a, Vector2 at, int realm, int element, float phase, float strength, bool pulse)
        {
            Color ink = ElementInk[element];
            float beat = Mathf.Sin(time * 1.8f + phase), size = 0.5f + 0.06f * realm + 0.03f * beat;
            Lines.Ellipse(a.Ring, at, size, size * 0.42f, 0.03f + 0.012f * realm, Inked(ink, (0.30f + 0.10f * realm + 0.08f * beat) * strength));
            if (pulse && bits.Range(0, 1) < 0.05f * realm) bits.Spawn(BitOf(element), at + new Vector2(bits.Range(-size, size), bits.Range(-0.1f, 0.15f)), Vector2.up * bits.Range(0.3f, 0.7f), 0.9f, 0.06f);
            a.Bead.enabled = realm >= (int)Realm.Core;
            if (a.Bead.enabled)
            {
                float turn = time * 1.5f + phase;
                Put(a.Bead, "adept_bead", at + new Vector2(Mathf.Cos(turn) * 0.55f, 0.75f + Mathf.Sin(turn) * 0.16f), OrderAt(at.y) + (Mathf.Sin(turn) > 0 ? -1 : 1));
                a.Bead.color = new Color(1, 1, 1, 0.9f * strength);
            }
            a.Child.enabled = realm >= (int)Realm.Soul;
            if (!a.Child.enabled) return;
            Put(a.Child, (int)(time * 1.6f + phase) % 2 == 0 ? "adept_child" : "adept_child_1", at + Vector2.up * (2.05f + 0.05f * beat), OrderAt(at.y) + 1);
            a.Child.color = new Color(1, 1, 1, 0.8f * strength);
        }
    }
}
