using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    // Where everybody's head is, for the names over them; the things that were put down; and how near the camera comes to a talk.
    public sealed partial class StageView
    {
        public struct Head { public string Id; public Vector2 Top; public float Far; }
        /// <summary>Everybody who stands in sight, with the place just over their head.</summary>
        public readonly List<Head> Heads = new List<Head>();

        void Crown(World w, string id, Vector2 feet)
        {
            Heads.Add(new Head { Id = id, Top = feet + new Vector2(0, 1.74f + (Wardrobe.Person(w, id).Tall - 1) * 1.06f), Far = Vector2.Distance(feet, SelfAt(w)) });
        }

        public void FindHeads()
        {
            World w = flow.World;
            Heads.Clear();
            if (ferryman.gameObject.activeSelf) Crown(w, World.FerrymanId, ferryman.transform.localPosition);
            if (w.AtLanding && w.DuelistAlive && w.DuelistInSight && duelist.gameObject.activeSelf) Crown(w, World.DuelistId, duelistAt);
            if (w.SisterInSight) Crown(w, World.SisterId, lastSister);
            for (int i = 0; i < locals.Count; i++) if (locals[i].Rig.gameObject.activeSelf) Crown(w, PersonAt(w, i).Def.Id, locals[i].Last);
            if (homeGuest.gameObject.activeSelf && w.GuestId is string guest) Crown(w, guest, homeGuestAt);
            foreach (var (id, at) in arenaHeads) Heads.Add(new Head { Id = id, Top = at + new Vector2(0, 1.74f + (EntrantLook(w, id).Tall - 1) * 1.06f), Far = Mathf.Min(5, Vector2.Distance(at, SelfAt(w))) }); // up there everybody has to know who is who
        }

        // ---- what lies on the ground ----

        readonly List<SpriteRenderer> droppedViews = new List<SpriteRenderer>();

        void ShowDropped(World w)
        {
            int n = 0;
            foreach (DroppedThing d in w.Dropped)
            {
                if (d.Place != w.Place || w.IsSunk(d.Position)) continue;
                if (n == droppedViews.Count) droppedViews.Add(bank.Make("loot_bundle", transform, 0));
                SpriteRenderer r = droppedViews[n++];
                Vector2 at = d.Position.ToUnity();
                r.enabled = true;
                r.transform.localPosition = at;
                r.sortingOrder = OrderAt(at.y);
            }
            for (int i = n; i < droppedViews.Count; i++) droppedViews[i].enabled = false;
        }

        // ---- the camera in a talk ----

        const float TalkZoom = 0.60f;
        float closeUp;
        bool Talking => (flow.Screen == GameScreen.Talk || flow.Screen == GameScreen.Trade || flow.Screen == GameScreen.Log) && (flow.TalkingTo != null || OnRoadTalk(flow.World)) && !flow.World.SoulOut;
        bool OnRoadTalk(World w) => flow.Screen == GameScreen.Talk && w.Road != null && w.Road.Land == w.Place && Vector2.Distance(w.Road.At.ToUnity(), SelfAt(w)) < 4;

        /// <summary>Between the two who talk, and higher than the middle, because the words take the lower part of the window.</summary>
        Vector2 TalkFocus(World w, float halfH)
        {
            Vector2 me = SelfAt(w), them = flow.TalkingTo == null ? w.Road.At.ToUnity() : flow.TalkingTo == World.DuelistId ? duelistAt : w.WhereIs(flow.TalkingTo).ToUnity();
            if (Vector2.Distance(me, them) > 5) them = me; // over a line, or already gone
            return (me + them) / 2 + new Vector2(0, 0.9f - halfH * 0.30f);
        }
    }
}
