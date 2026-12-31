using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The stonecutter's stones, whoever sits there with a ledger, and the letters that go away stroke by stroke. Reads all of it and changes nothing.</summary>
    public sealed partial class StageView
    {
        static readonly Color InkGrey = new Color(0.78f, 0.80f, 0.90f), DustWhite = new Color(0.94f, 0.92f, 0.86f), EarLight = new Color(1, 0.94f, 0.72f);
        FigureRig collector;
        float steleBump;

        void MakeStele(Transform people) { collector = FigureRig.Create(bank, "Collector", people); collector.gameObject.SetActive(false); }

        /// <summary>He sits across from the man who cut the stone, never in his way.</summary>
        static Vector2 ReaderAt(World w) { var (man, stone) = w.SteleSpots(Place.Mount); Vector2 s = stone.ToUnity(), away = (s - man.ToUnity()).normalized; return s + new Vector2(away.x >= 0 ? 1.55f : -1.55f, 0.35f); }

        // Called between the first and the last thing of a land, so it shares their pool.
        void ShowStele(World w)
        {
            bool reads = w.Stele != null && w.AtMount && !w.OnRiver && !w.Dreaming && w.SteleEnd == null && w.SteleShownDay >= 0 && w.Day >= w.SteleDue;
            if (collector.gameObject.activeSelf != reads) collector.gameObject.SetActive(reads);
            steleBump = Mathf.MoveTowards(steleBump, 0, Time.deltaTime * 5);
            if (w.Stele == null || w.OnRiver) return;
            if (w.AtPlain && w.StubStands)
            {
                Vector2 stub = w.SteleSpots(Place.Plain).stone.ToUnity();
                if (Vector2.Distance(stub, playerAt) < 18) LandThing("stele_stub", stub, OrderAt(stub.y));
                return;
            }
            if (!w.AtMount) return;
            Vector2 at = w.SteleSpots(Place.Mount).stone.ToUnity();
            if (Vector2.Distance(at, playerAt) > 20) return;
            string end = w.SteleEnd;
            int order = OrderAt(at.y);
            if (end == null && w.SteleShownDay < 0) { LandThing("stele_cloth", at, order); return; }
            Vector2 shaken = at + new Vector2(0.03f * steleBump * Mathf.Sin(time * 60), 0);
            LandThing("stele_blank", shaken, order);
            float letters = end == "nameless" || end == "crossed" || end == null && w.SteleFreed ? 0 : w.Reading is NameReading r ? 1 - r.Cuts / (float)r.Need : 1;
            if (letters > 0) LandThing("stele_cut", shaken, order + 1).color = new Color(1, 1, 1, letters);
            if (end == "crossed") LandThing("stele_seal", at, order + 2);
            if (end == "gone") LandThing("stele_thread", at, order + 2);
            if (!reads) return;
            Vector2 sits = ReaderAt(w);
            Look look = Wardrobe.Wayfarer("road.collector");
            collector.Dress(look);
            collector.Show(sits, OrderAt(sits.y), new Pose { Facing = FigureRig.FacingOf(at - sits), Time = time, Seated = true, Tending = w.Reading != null });
            LandThing("stele_book", sits + new Vector2(0, -0.32f), OrderAt(sits.y - 0.32f));
            if (!(w.Reading is NameReading read)) return;
            LandRing(at, w.Stele.Leave, 0.04f, new Color(InkGrey.r, InkGrey.g, InkGrey.b, 0.55f));
            // The ear opens round the player: until the ring has closed a name is only being said.
            float since = w.TimeMs - read.CallMs;
            ReadingPart part = w.PartOf(read);
            if (part == ReadingPart.Warn) LandRing(playerAt, 0.45f + 1.4f * (1 - since / w.Stele.WarnMs), 0.04f, new Color(InkGrey.r, InkGrey.g, InkGrey.b, 0.8f));
            else if (part == ReadingPart.Open) LandRing(playerAt, 0.45f, 0.09f, EarLight);
            if (bits.Range(0, 1) < 0.12f) bits.Spawn(Bit.Mist, at + new Vector2(bits.Range(-4f, 4f), bits.Range(-2.6f, 2.6f)), new Vector2(0.15f, 0.12f), 1.6f, 0.3f);
        }

        void SteleEvent(GameEvent e, World w)
        {
            Vector2 at = e.Position.ToUnity();
            switch (e.Kind)
            {
                case EventKind.SteleBegan: Wave(at, 5, InkGrey); bits.Burst(Bit.Mist, 24, at, 3, 1.4f, 0.3f); break;
                case EventKind.SteleChipped: steleBump = 1; bits.Burst(Bit.Mist, 6, at + new Vector2(0, 0.8f), 1.4f, 0.4f, 0.12f); bits.Burst(Bit.Spark, 4, at + new Vector2(0, 0.8f), 2, 0.25f, 0.1f); shake = Mathf.Max(shake, 0.025f); break;
                case EventKind.SteleAnswered: Wave(at, 2.2f, EarLight); bits.Burst(Bit.Shade, 16, at + Vector2.up * Body, 1.6f, 0.7f, 0.24f); Hit(0.05f, 0.12f); break;
                case EventKind.SteleFreed: Wave(at, 6, EarLight); bits.Burst(Bit.Gold, 40, at + Vector2.up * 0.8f, 3, 1.4f, 0.12f); shake = Mathf.Max(shake, 0.08f); break;
                case EventKind.SteleLost: Wave(at, 3, InkGrey); bits.Burst(Bit.Shade, 22, at + Vector2.up * Body, 1.4f, 1.1f, 0.26f); break;
            }
        }
    }
}
