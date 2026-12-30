using UnityEngine;
using UnityEngine.Rendering;

namespace VanDao
{
    /// <summary>
    /// Shows one Puppet. FigurePainter draws the whole person in whole pixels a dozen times a second, like hand-made animation,
    /// and one sprite shows the result; walking itself stays as smooth as the screen.
    /// </summary>
    public sealed class FigureRig : MonoBehaviour
    {
        const float Px = 1f / 84, Calm = 1 / 12f, Busy = 1 / 24f;

        readonly Puppet puppet = new Puppet();
        FigurePainter painter;
        Texture2D picture;
        Sprite sprite;
        uint[] rows;
        SpriteBank bank;
        SpriteRenderer shadow, view;
        SortingGroup group;
        Look look;
        bool dressed, flashing, stale = true, shutBefore, armedBefore, seatedBefore;
        int woundsBefore;
        Facing facingBefore;
        float next, timeBefore = -1, strideBefore, bladeBefore, fallenBefore;

        /// <summary>scale is FigurePainter.PlayScale for somebody in the scene, larger for a close-up.</summary>
        public static FigureRig Create(SpriteBank bank, string figureName, Transform parent, float scale = FigurePainter.PlayScale)
        {
            var go = new GameObject(figureName);
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<FigureRig>();
            rig.bank = bank;
            rig.shadow = bank.Make("shadow", go.transform, StageView.ShadowOrder, false);
            rig.painter = new FigurePainter(scale);
            PixelCanvas c = rig.painter.Canvas;
            rig.rows = new uint[c.W * c.H];
            rig.picture = new Texture2D(c.W, c.H, TextureFormat.BGRA32, false) { name = figureName, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            rig.sprite = Sprite.Create(rig.picture, new Rect(0, 0, c.W, c.H), new Vector2(c.OriginX / c.W, 1 - c.OriginY / c.H), scale / Px, 0, SpriteMeshType.FullRect);
            var body = new GameObject("body");
            body.transform.SetParent(go.transform, false);
            rig.group = body.AddComponent<SortingGroup>();
            rig.view = body.AddComponent<SpriteRenderer>();
            rig.view.sprite = rig.sprite;
            rig.view.sharedMaterial = bank.lit;
            rig.next = Random.value * Calm; // so that a crowd is not repainted in one frame
            return rig;
        }

        void OnDestroy() { Destroy(sprite); Destroy(picture); }

        // Whoever was hidden comes back standing still instead of swinging over from an old pose.
        void OnEnable() { puppet.Snap(); stale = true; }

        /// <summary>Joints and timing are untouched, so clothes can change in the middle of a blow.</summary>
        public void Dress(Look to)
        {
            if (dressed && to.Equals(look)) return;
            look = to;
            dressed = stale = true;
        }

        /// <summary>How high above the ground they are, so that the shadow stays down there.</summary>
        public float Lift;
        /// <summary>Nothing under them for a shadow to fall on.</summary>
        public bool OverNothing;

        /// <summary>For somebody who is not really there. </summary>
        public void Tint(Color c) => view.color = c;

        public void Show(Vector2 ground, int order, in Pose p)
        {
            if (!dressed) return;
            transform.localPosition = ground;
            group.sortingOrder = order;
            if (p.Flash != flashing) { flashing = p.Flash; view.sharedMaterial = flashing ? bank.flash : bank.lit; }
            shadow.transform.localPosition = new Vector3(0, -Lift, 0);
            shadow.enabled = !OverNothing;
            shadow.transform.localScale = new Vector3(1 + 0.9f * p.Fallen, 1, 1);

            puppet.Solve(p, look, ground.x);
            float beat = Mathf.Repeat(p.Time, 7.3f), now = Time.unscaledTime;
            bool shut = p.Fallen > 0.5f || beat < 0.12f || beat > 3.1f && beat < 3.21f || beat > 3.4f && beat < 3.5f;
            bool turned = stale || p.Facing != facingBefore || p.Seated != seatedBefore || p.HasBlade != armedBefore || p.Wounds != woundsBefore || shut != shutBefore;
            bool busy = p.Moving || p.Reaching || p.Stride != strideBefore || p.BladeAngle != bladeBefore || p.Fallen != fallenBefore;
            if (!turned && (now < next || !view.isVisible || p.Time == timeBefore && !busy)) return;
            next = now + (busy ? Busy : Calm);
            stale = false;
            facingBefore = p.Facing; seatedBefore = p.Seated; armedBefore = p.HasBlade; woundsBefore = p.Wounds; shutBefore = shut;
            timeBefore = p.Time; strideBefore = p.Stride; bladeBefore = p.BladeAngle; fallenBefore = p.Fallen;

            painter.Paint(puppet, look, p, shut);
            PixelCanvas c = painter.Canvas;
            for (int y = 0; y < c.H; y++) System.Array.Copy(c.Px, y * c.W, rows, (c.H - 1 - y) * c.W, c.W); // a texture starts at the bottom
            picture.SetPixelData(rows, 0);
            picture.Apply(false);
        }

        public static Facing FacingOf(Vector2 v) => Mathf.Abs(v.x) > Mathf.Abs(v.y) ? (v.x > 0 ? Facing.Right : Facing.Left) : v.y > 0 ? Facing.Back : Facing.Front;

        public static float RestAngle(Facing f) => Puppet.RestAngle(f);
    }
}
