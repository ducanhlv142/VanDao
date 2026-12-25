using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace VanDao
{
    public enum Facing { Front, Back, Left, Right }

    /// <summary>Which sprites a person wears. Built from an appearance recipe; holds nothing that affects a fight.</summary>
    public struct Look
    {
        public string Body;      // sprite prefix, e.g. player_wide; a body with a drape sprite has open sleeves
        public string Hair;      // sprite prefix; long hair, a tail and a knot are worn when they exist
        public string Pack;      // carried on the back, or null
        public bool Hat, Pole, Scabbard;
        public string Weapon;    // sword, dao or null
        public float Stance;     // half distance between the feet, figure pixels
        public float Broad;      // shoulder width, 1 for most people
    }

    /// <summary>What the body is doing this frame. Angles are world radians.</summary>
    public struct Pose
    {
        public Facing Facing;
        public float Stride, Time, BladeAngle, Lean, Fallen;
        public bool Moving, HasBlade, Reaching, Tending, Flash;
        public int Wounds;
    }

    /// <summary>
    /// rig.human.base: one set of joints per facing, clothes as sprites hung on the joints.
    /// The right hand always holds the weapon; only the layer order and the joint positions change with facing.
    /// Joint maths is in "figure pixels", 84 per unit, y down, origin between the feet.
    /// </summary>
    public sealed class FigureRig : MonoBehaviour
    {
        const float Px = 1f / 84;

        enum Slot
        {
            Pack, HairLong, Tail, Pole, Scabbard, ThighL, ShinL, BootL, ThighR, ShinR, BootR, Skirt, Torso, Wound0, Wound1, Wound2,
            DrapeL, UpperL, ForeL, HandL, DrapeR, UpperR, Weapon, ForeR, HandR, Head, Hair, Knot, Hat, Count
        }

        // Far to near.
        static readonly Slot[] FrontOrder = { Slot.Pack, Slot.HairLong, Slot.Tail, Slot.Pole, Slot.ThighL, Slot.ShinL, Slot.BootL, Slot.ThighR, Slot.ShinR, Slot.BootR, Slot.Skirt, Slot.Torso, Slot.Wound0, Slot.Wound1, Slot.Wound2, Slot.Scabbard, Slot.UpperL, Slot.DrapeL, Slot.ForeL, Slot.HandL, Slot.UpperR, Slot.DrapeR, Slot.Weapon, Slot.ForeR, Slot.HandR, Slot.Head, Slot.Hair, Slot.Knot, Slot.Hat };
        static readonly Slot[] BackOrder = { Slot.Weapon, Slot.HandR, Slot.DrapeR, Slot.ForeR, Slot.UpperR, Slot.HandL, Slot.DrapeL, Slot.ForeL, Slot.UpperL, Slot.ThighL, Slot.ShinL, Slot.BootL, Slot.ThighR, Slot.ShinR, Slot.BootR, Slot.Skirt, Slot.Torso, Slot.Wound0, Slot.Wound1, Slot.Wound2, Slot.Scabbard, Slot.Pole, Slot.Head, Slot.HairLong, Slot.Tail, Slot.Hair, Slot.Pack, Slot.Knot, Slot.Hat };
        static readonly Slot[] RightOrder = { Slot.UpperL, Slot.DrapeL, Slot.ForeL, Slot.HandL, Slot.Scabbard, Slot.Pack, Slot.Pole, Slot.ThighL, Slot.ShinL, Slot.BootL, Slot.ThighR, Slot.ShinR, Slot.BootR, Slot.Skirt, Slot.Torso, Slot.Wound0, Slot.Wound1, Slot.Wound2, Slot.HairLong, Slot.Tail, Slot.Head, Slot.Hair, Slot.Knot, Slot.Hat, Slot.UpperR, Slot.DrapeR, Slot.Weapon, Slot.ForeR, Slot.HandR };
        static readonly Slot[] LeftOrder = { Slot.UpperR, Slot.DrapeR, Slot.Weapon, Slot.ForeR, Slot.HandR, Slot.Pack, Slot.Pole, Slot.ThighR, Slot.ShinR, Slot.BootR, Slot.ThighL, Slot.ShinL, Slot.BootL, Slot.Skirt, Slot.Torso, Slot.Wound0, Slot.Wound1, Slot.Wound2, Slot.Scabbard, Slot.HairLong, Slot.Tail, Slot.Head, Slot.Hair, Slot.Knot, Slot.Hat, Slot.UpperL, Slot.DrapeL, Slot.ForeL, Slot.HandL };

        readonly SpriteRenderer[] parts = new SpriteRenderer[(int)Slot.Count];
        readonly Vector2[] joints = new Vector2[(int)Slot.Count];
        SpriteBank bank;
        SpriteRenderer shadow;
        SortingGroup group;
        Transform body;
        Look look;
        Facing shownFacing;
        bool dressed, flashing;

        public static FigureRig Create(SpriteBank bank, string figureName, Transform parent)
        {
            var go = new GameObject(figureName);
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<FigureRig>();
            rig.bank = bank;
            rig.shadow = bank.Make("shadow", go.transform, StageView.ShadowOrder, false);
            rig.body = new GameObject("body").transform;
            rig.body.SetParent(go.transform, false);
            rig.group = rig.body.gameObject.AddComponent<SortingGroup>();
            for (int i = 0; i < rig.parts.Length; i++)
            {
                var part = new GameObject(((Slot)i).ToString());
                part.transform.SetParent(rig.body, false);
                rig.parts[i] = part.AddComponent<SpriteRenderer>();
                rig.parts[i].sharedMaterial = bank.lit;
            }
            return rig;
        }

        public void Dress(Look next)
        {
            if (dressed && next.Equals(look)) return;
            look = next;
            dressed = true;
            Sprites(shownFacing);
        }

        SpriteRenderer this[Slot s] => parts[(int)s];
        void Put(Slot s, string sprite) => this[s].sprite = sprite == null ? null : bank.Get(sprite);
        void PutAny(Slot s, string sprite) => this[s].sprite = bank.Find(sprite);

        /// <summary>Swaps sprites for one facing. Joints and timing are untouched, so clothes can change in the middle of a blow.</summary>
        void Sprites(Facing f)
        {
            shownFacing = f;
            bool side = f == Facing.Left || f == Facing.Right;
            string view = side ? "side" : f == Facing.Back ? "back" : "front", b = look.Body + "_", hair = "hair_" + look.Hair + "_";
            Put(Slot.Torso, b + "torso_" + view);
            Put(Slot.Skirt, b + "skirt_" + view);
            Put(Slot.Head, b + "head_" + view);
            foreach (bool left in new[] { true, false })
            {
                Put(left ? Slot.UpperL : Slot.UpperR, b + "upperarm");
                Put(left ? Slot.ForeL : Slot.ForeR, b + "forearm");
                Put(left ? Slot.HandL : Slot.HandR, b + "hand");
                PutAny(left ? Slot.DrapeL : Slot.DrapeR, b + "drape");
                Put(left ? Slot.ThighL : Slot.ThighR, b + "thigh");
                Put(left ? Slot.ShinL : Slot.ShinR, b + "shin");
                Put(left ? Slot.BootL : Slot.BootR, b + (side ? "boot_side" : "boot_front"));
            }
            Put(Slot.Hair, hair + (f == Facing.Back ? "cap" : view));
            PutAny(Slot.HairLong, hair + "long");
            PutAny(Slot.Tail, hair + "tail");
            PutAny(Slot.Knot, look.Hat ? "" : hair + "knot"); // a hat replaces the knot, taking it off brings it back
            Put(Slot.Pack, look.Pack);
            Put(Slot.Hat, look.Hat ? "hat" : null);
            Put(Slot.Pole, look.Pole ? "pole" : null);
            Put(Slot.Weapon, look.Weapon);
            Put(Slot.Scabbard, look.Scabbard ? "scabbard" : null);
            for (int i = 0; i < 3; i++) Put(Slot.Wound0 + i, "wound");

            Slot[] order = f == Facing.Front ? FrontOrder : f == Facing.Back ? BackOrder : f == Facing.Right ? RightOrder : LeftOrder;
            for (int i = 0; i < order.Length; i++) this[order[i]].sortingOrder = i;
            foreach (Slot s in new[] { Slot.Torso, Slot.Skirt, Slot.Head, Slot.Hair, Slot.BootL, Slot.BootR, Slot.Knot }) this[s].flipX = f == Facing.Left;
            this[Slot.Tail].flipX = f == Facing.Left || f == Facing.Front; // it streams behind, and to one side when seen from the front
        }

        void At(Slot s, float x, float y, float degrees = 0, float stretch = 1)
        {
            Transform t = this[s].transform;
            t.localPosition = new Vector3(x * Px, -y * Px, 0);
            t.localRotation = Quaternion.Euler(0, 0, degrees);
            t.localScale = new Vector3(1, stretch, 1);
        }

        /// <summary>Turns a part that hangs down from joint a so that it ends at joint b.</summary>
        void Limb(Slot s, Vector2 a, Vector2 b, float length)
        {
            Vector2 d = b - a;
            At(s, a.x, a.y, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, Mathf.Max(0.35f, d.magnitude / length));
        }

        public void Show(Vector2 ground, int order, in Pose p)
        {
            if (!dressed) return;
            if (p.Facing != shownFacing) Sprites(p.Facing);
            transform.localPosition = ground;
            group.sortingOrder = order;
            if (p.Flash != flashing)
            {
                flashing = p.Flash;
                foreach (SpriteRenderer r in parts) r.sharedMaterial = flashing ? bank.flash : bank.lit;
            }

            bool side = p.Facing == Facing.Left || p.Facing == Facing.Right;
            float dir = p.Facing == Facing.Left ? -1 : 1, sin = Mathf.Sin(p.Stride), cos = Mathf.Cos(p.Stride);
            float breathe = p.Moving ? -2.5f * Mathf.Abs(sin) : 0.9f * Mathf.Sin(p.Time * 2.2f);
            float lean = p.Lean + (side && p.Moving ? 4 * dir : 0);
            var hip = new Vector2(0, -56 + breathe * 0.5f);
            var chest = new Vector2(lean, -89 + breathe);
            var head = new Vector2(lean * 1.35f + (side ? 2 * dir : 0), -111 + breathe);

            // The right hand is on screen left when facing the camera and on screen right when facing away.
            float rx = (p.Facing == Facing.Front ? -10.4f : p.Facing == Facing.Back ? 10.4f : 0) * look.Broad, swing = p.Moving ? sin * 9 : 0;
            var shoulderR = new Vector2(chest.x + (side ? -dir : rx), chest.y - 3);
            var shoulderL = new Vector2(chest.x + (side ? 2 * dir : -rx), chest.y - 3);
            Vector2 handL = side ? new Vector2(chest.x + 5 * dir - swing, -53 + breathe) : new Vector2(shoulderL.x * 1.36f, -53 + breathe + swing * 0.4f);
            Vector2 handR = side ? new Vector2(chest.x + 8 * dir + swing, -54 + breathe) : new Vector2(shoulderR.x * 1.42f, -53 + breathe - swing * 0.4f);
            float bx = Mathf.Cos(p.BladeAngle), by = -Mathf.Sin(p.BladeAngle);
            if (p.HasBlade && p.Reaching) handR = new Vector2(shoulderR.x + bx * 30, shoulderR.y + 7 + by * 26);
            if (p.Tending)
            {
                float flicker = Mathf.Sin(p.Time * 9) * 1.5f, reach = p.Facing == Facing.Back || p.Facing == Facing.Front ? 0 : dir;
                handL = new Vector2(chest.x + reach * 20 - (side ? 0 : 5), chest.y - 9 + flicker);
                handR = new Vector2(chest.x + reach * 22 + (side ? 0 : 7), chest.y - 5 - flicker);
            }
            Arm(Slot.UpperR, Slot.ForeR, Slot.HandR, Slot.DrapeR, shoulderR, handR, chest, side, dir, p);
            Arm(Slot.UpperL, Slot.ForeL, Slot.HandL, Slot.DrapeL, shoulderL, handL, chest, side, dir, p);
            this[Slot.Weapon].enabled = p.HasBlade;
            At(Slot.Weapon, handR.x, handR.y, p.BladeAngle * Mathf.Rad2Deg);
            this[Slot.Weapon].flipY = Mathf.Cos(p.BladeAngle) < 0; // keeps the cutting edge down

            for (int i = -1; i <= 1; i += 2)
            {
                bool right = p.Facing == Facing.Front ? i < 0 : i > 0;
                float step = p.Moving ? sin * i : 0, lift = p.Moving ? Mathf.Max(0, cos * i) * 8 : 0;
                var foot = new Vector2(side ? step * 18 + (p.Moving ? 0 : i * 2.5f) : i * look.Stance, -4 - lift);
                var top = new Vector2(hip.x + (side ? 0 : i * 4.2f), hip.y);
                var knee = new Vector2((top.x + foot.x) / 2 + (side ? (2 + lift) * dir : i), (top.y + foot.y) / 2 - 1);
                Limb(right ? Slot.ThighR : Slot.ThighL, top, knee, 26);
                Limb(right ? Slot.ShinR : Slot.ShinL, knee, foot, 26);
                At(right ? Slot.BootR : Slot.BootL, foot.x, foot.y, side && p.Moving ? -dir * lift * 3 : 0);
            }

            float drag = side && p.Moving ? -dir * (7 + 3 * Mathf.Abs(cos)) : p.Moving ? sin * 3 : Mathf.Sin(p.Time * 1.3f);
            Limb(Slot.Torso, hip, hip + (hip - chest), 28);
            this[Slot.Torso].transform.localScale = Vector3.one;
            At(Slot.Skirt, hip.x, hip.y, drag);
            for (int i = 0; i < 3; i++)
            {
                this[Slot.Wound0 + i].enabled = i < p.Wounds && p.Facing != Facing.Back;
                At(Slot.Wound0 + i, chest.x - (side ? 1 : 6) + i * (side ? 1 : 6), chest.y + 2 + i * 7, i * 24);
            }
            At(Slot.Scabbard, hip.x + (side ? -3 * dir : -rx * 0.62f), hip.y - 1, side ? -dir * 38 : rx > 0 ? -28 : 28);

            At(Slot.Head, head.x, head.y, -lean * 0.6f);
            At(Slot.Hair, head.x, head.y, -lean * 0.6f);
            At(Slot.Knot, head.x - (side ? 2 * dir : 0), head.y - 16, -lean * 0.6f);
            At(Slot.Hat, head.x, head.y - 11, -lean * 0.6f);
            float sway = Mathf.Sin(p.Time * 1.7f + p.Stride) * 2.5f - (side && p.Moving ? dir * 14 : 0);
            At(Slot.HairLong, head.x - (side ? 7 * dir : 0), head.y - 2, sway - (side ? 4 * dir : 0));
            this[Slot.HairLong].transform.localScale = new Vector3(side ? 0.6f : 1, 1, 1);
            At(Slot.Tail, head.x - (side ? 6 * dir : 0), head.y - 14, sway);
            At(Slot.Pack, chest.x - (side ? 13 * dir : 0), chest.y + 5, -lean * 0.4f);
            this[Slot.Pack].transform.localScale = new Vector3(side ? 0.7f : 1, 1, 1);
            At(Slot.Pole, 24, 0);

            body.localRotation = Quaternion.Euler(0, 0, -86 * p.Fallen);
            body.localPosition = new Vector3(-56 * p.Fallen, 6 * p.Fallen, 0) * Px;
            shadow.transform.localScale = new Vector3(1 + 0.9f * p.Fallen, 1, 1);
        }

        void Arm(Slot upper, Slot fore, Slot hand, Slot drape, Vector2 shoulder, Vector2 to, Vector2 chest, bool side, float dir, in Pose p)
        {
            var elbow = new Vector2((shoulder.x + to.x) / 2 + (side ? -3 * dir : Mathf.Sign(shoulder.x - chest.x) * 3.5f), (shoulder.y + to.y) / 2 + 2);
            Limb(upper, shoulder, elbow, 19);
            Limb(fore, elbow, to, 20);
            Vector2 d = to - elbow;
            At(hand, to.x, to.y, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
            Vector2 cuff = Vector2.Lerp(elbow, to, 0.72f);
            At(drape, cuff.x, cuff.y, Mathf.Sin(p.Time * 1.9f + shoulder.x) * 2.5f + (p.Moving && side ? -dir * 12 : 0));
        }

        public static Facing FacingOf(Vector2 v) => Mathf.Abs(v.x) > Mathf.Abs(v.y) ? (v.x > 0 ? Facing.Right : Facing.Left) : v.y > 0 ? Facing.Back : Facing.Front;

        /// <summary>Resting blade angle for a facing, tip low and to the weapon side.</summary>
        public static float RestAngle(Facing f) => f == Facing.Left ? -2.45f : f == Facing.Front ? -2.1f : f == Facing.Back ? -0.95f : -0.7f;
    }
}
