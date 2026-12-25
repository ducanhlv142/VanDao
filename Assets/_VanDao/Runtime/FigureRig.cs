using UnityEngine;
using UnityEngine.Rendering;

namespace VanDao
{
    /// <summary>Shows one Puppet: stiff parts as sprites, limbs, hair and cloth as strips of mesh bent along the puppet's curves.</summary>
    public sealed class FigureRig : MonoBehaviour
    {
        const float Px = 1f / 84;

        /// <summary>One picture on a strip of quads. Takes its texture coordinates from the sprite, so it reads the same atlas.</summary>
        sealed class Strip
        {
            const int Rings = 18;
            public readonly MeshRenderer View;
            readonly Mesh mesh;
            readonly Vector3[] points = new Vector3[Rings * 2];
            readonly Vector2[] uv = new Vector2[Rings * 2];
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            Sprite sprite;
            Bounds box;
            bool flip;

            public Strip(GameObject go, Material material)
            {
                mesh = new Mesh { name = go.name };
                mesh.MarkDynamic();
                var colors = new Color[Rings * 2];
                for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
                var index = new int[(Rings - 1) * 6];
                for (int i = 0, n = 0; i + 1 < Rings; i++)
                {
                    int a = i * 2;
                    index[n++] = a; index[n++] = a + 1; index[n++] = a + 2; index[n++] = a + 2; index[n++] = a + 1; index[n++] = a + 3;
                }
                mesh.vertices = points;
                mesh.colors = colors;
                mesh.triangles = index;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                View = go.AddComponent<MeshRenderer>();
                View.sharedMaterial = material;
                View.shadowCastingMode = ShadowCastingMode.Off;
                View.receiveShadows = false;
            }

            public void Wear(Sprite next, bool flipped)
            {
                flip = flipped;
                View.enabled = next != null;
                if (next == sprite) return;
                sprite = next;
                if (next == null) return;
                box = next.bounds;
                block.SetTexture("_MainTex", next.texture);
                View.SetPropertyBlock(block);
                // The sprite's own mesh says how picture units map to the atlas: independent scales, never rotated.
                Vector2[] v = next.vertices, t = next.uv;
                int left = 0, right = 0, low = 0, high = 0;
                for (int i = 1; i < v.Length; i++)
                {
                    if (v[i].x < v[left].x) left = i;
                    if (v[i].x > v[right].x) right = i;
                    if (v[i].y < v[low].y) low = i;
                    if (v[i].y > v[high].y) high = i;
                }
                for (int i = 0; i < Rings; i++)
                {
                    float y = Mathf.Lerp(t[high].y, t[low].y, i / (Rings - 1f));
                    uv[i * 2] = new Vector2(t[left].x, y);
                    uv[i * 2 + 1] = new Vector2(t[right].x, y);
                }
                mesh.uv = uv;
            }

            public void Follow(Puppet puppet, Slot slot)
            {
                if (sprite == null) return;
                float l = box.min.x / Px, r = box.max.x / Px;
                if (flip) { l = -l; r = -r; }
                for (int i = 0; i < Rings; i++)
                {
                    float y = -Mathf.Lerp(box.max.y, box.min.y, i / (Rings - 1f)) / Px;
                    Core.Vec2 a = puppet.Bend(slot, l, y), b = puppet.Bend(slot, r, y);
                    points[i * 2] = new Vector3(a.X * Px, -a.Y * Px, 0);
                    points[i * 2 + 1] = new Vector3(b.X * Px, -b.Y * Px, 0);
                }
                mesh.vertices = points;
                mesh.RecalculateBounds();
            }

            public void Tint(Color c)
            {
                var colors = new Color[Rings * 2];
                for (int i = 0; i < colors.Length; i++) colors[i] = c;
                mesh.colors = colors;
            }

            public void Destroy() => Object.Destroy(mesh);
        }

        readonly SpriteRenderer[] parts = new SpriteRenderer[(int)Slot.Count]; // null where a strip is used
        readonly Strip[] strips = new Strip[(int)Slot.Count];
        readonly Puppet puppet = new Puppet();
        SpriteBank bank;
        SpriteRenderer shadow;
        SortingGroup group;
        Transform body;
        Look look;
        Sprite face, faceShut;
        Facing shownFacing;
        bool dressed, flashing;
        Color tint = Color.white;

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
                if (Puppet.Bends((Slot)i)) { rig.strips[i] = new Strip(part, bank.limb); continue; }
                rig.parts[i] = part.AddComponent<SpriteRenderer>();
                rig.parts[i].sharedMaterial = bank.lit;
            }
            return rig;
        }

        void OnDestroy() { foreach (Strip s in strips) s?.Destroy(); }

        // Whoever was hidden comes back standing still instead of swinging over from an old pose.
        void OnEnable() => puppet.Snap();

        public void Dress(Look next)
        {
            if (dressed && next.Equals(look)) return;
            look = next;
            dressed = true;
            Sprites(shownFacing);
        }

        /// <summary>Swaps sprites for one facing. Joints and timing are untouched, so clothes can change in the middle of a blow.</summary>
        void Sprites(Facing f)
        {
            shownFacing = f;
            Slot[] order = Puppet.Order(f);
            for (int i = 0; i < order.Length; i++)
            {
                Slot s = order[i];
                string spriteName = Puppet.SpriteOf(s, look, f);
                Sprite sprite = spriteName == null ? null : Puppet.Optional(s) ? bank.Find(spriteName) : bank.Get(spriteName);
                if (strips[(int)s] is Strip strip) { strip.Wear(sprite, Puppet.Flipped(s, look, f)); strip.View.sortingOrder = i; continue; }
                SpriteRenderer r = parts[(int)s];
                r.sprite = sprite;
                r.flipX = Puppet.Flipped(s, look, f);
                r.sortingOrder = i;
            }
            Paint();
            face = parts[(int)Slot.Head].sprite;
            faceShut = f == Facing.Back ? face : bank.Get(Puppet.SpriteOf(Slot.Head, look, f) + "_shut");
        }

        void Paint()
        {
            foreach (SpriteRenderer r in parts) if (r != null) r.color = tint;
            if (look.Skin is Tone skin) foreach (Slot s in new[] { Slot.Head, Slot.HandL, Slot.HandR }) parts[(int)s].color = tint * new Color(skin.R, skin.G, skin.B);
        }

        /// <summary>For somebody who is not really there. </summary>
        public void Tint(Color c)
        {
            if (c == tint) return;
            tint = c;
            Paint();
            foreach (Strip s in strips) s?.Tint(c);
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
                foreach (SpriteRenderer r in parts) if (r != null) r.sharedMaterial = flashing ? bank.flash : bank.lit;
                foreach (Strip s in strips) if (s != null) s.View.sharedMaterial = flashing ? bank.flash : bank.limb;
            }

            puppet.Solve(p, look, ground.x);
            for (int i = 0; i < parts.Length; i++)
            {
                if (strips[i] != null) { strips[i].Follow(puppet, (Slot)i); continue; }
                Placed at = puppet.At[i];
                Transform t = parts[i].transform;
                t.localPosition = new Vector3(at.X * Px, -at.Y * Px, 0);
                t.localRotation = Quaternion.Euler(0, 0, at.Degrees);
                t.localScale = new Vector3(at.ScaleX, at.ScaleY, 1);
            }
            parts[(int)Slot.Weapon].enabled = p.HasBlade;
            for (int i = 0; i < 3; i++) parts[(int)Slot.Wound0 + i].enabled = i < p.Wounds && p.Facing != Facing.Back;
            float beat = Mathf.Repeat(p.Time, 7.3f);
            bool shut = p.Fallen > 0.5f || beat < 0.12f || beat > 3.1f && beat < 3.21f || beat > 3.4f && beat < 3.5f;
            parts[(int)Slot.Head].sprite = shut ? faceShut : face;
            parts[(int)Slot.Eyes].enabled = !shut;

            body.localRotation = Quaternion.Euler(0, 0, -86 * p.Fallen);
            body.localPosition = new Vector3(-56 * p.Fallen, 6 * p.Fallen, 0) * Px;
            shadow.transform.localScale = new Vector3(1 + 0.9f * p.Fallen, 1, 1);
        }

        public static Facing FacingOf(Vector2 v) => Mathf.Abs(v.x) > Mathf.Abs(v.y) ? (v.x > 0 ? Facing.Right : Facing.Left) : v.y > 0 ? Facing.Back : Facing.Front;

        public static float RestAngle(Facing f) => Puppet.RestAngle(f);
    }
}
