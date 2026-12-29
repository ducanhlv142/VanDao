using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace VanDao
{
    /// <summary>
    /// The scene is drawn small, one dot for each pixel of the art, and then enlarged to the window behind the interface.
    /// The camera only ever stands on whole pixels, so nothing shimmers; what is left over moves the enlarged picture instead.
    /// </summary>
    public sealed class PixelScreen
    {
        public const int PerUnit = 42;
        const int Spare = 4;
        readonly Camera view;
        readonly RawImage image;
        readonly float farthest;
        RenderTexture picture;
        Vector2 middle;

        /// <summary>Half of what the window shows, in units.</summary>
        public Vector2 Half { get; private set; } = Vector2.one;

        public PixelScreen(Camera view, Material crisp, float farthestHalf)
        {
            this.view = view;
            farthest = farthestHalf;
            view.allowMSAA = false;
            // Something must own the window itself, or nobody clears it.
            var back = new GameObject("Window camera").AddComponent<Camera>();
            back.orthographic = true;
            back.cullingMask = 0;
            back.clearFlags = CameraClearFlags.SolidColor;
            back.backgroundColor = Color.black;
            back.depth = view.depth + 1;
            back.GetUniversalAdditionalCameraData().renderShadows = false;

            var canvas = new GameObject("Scene picture").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -10;
            image = new GameObject("picture", typeof(RectTransform)).AddComponent<RawImage>();
            image.transform.SetParent(canvas.transform, false);
            image.raycastTarget = false;
            image.material = crisp;
            RectTransform r = image.rectTransform;
            r.anchorMin = r.offsetMin = r.offsetMax = Vector2.zero;
            r.anchorMax = Vector2.one;
        }

        public void Look(Vector2 at, float halfHeight)
        {
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            int w = Even(farthest * aspect), h = Even(farthest);
            if (picture == null || picture.width != w || picture.height != h)
            {
                Release();
                picture = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "scene", antiAliasing = 1, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; // the shader keeps the dots sharp
                view.targetTexture = picture;
                image.texture = picture;
            }
            Half = new Vector2(halfHeight * aspect, halfHeight);
            middle = at;
            var whole = new Vector2(Mathf.Round(at.x * PerUnit) / PerUnit, Mathf.Round(at.y * PerUnit) / PerUnit);
            view.orthographicSize = h / (2f * PerUnit);
            view.transform.position = new Vector3(whole.x, whole.y, -10);
            var size = new Vector2(2 * Half.x * PerUnit / w, 2 * Half.y * PerUnit / h);
            Vector2 off = (at - whole) * PerUnit;
            image.uvRect = new Rect(0.5f + off.x / w - size.x / 2, 0.5f + off.y / h - size.y / 2, size.x, size.y);
        }

        static int Even(float halfUnits) => 2 * (Mathf.CeilToInt(halfUnits * PerUnit) + Spare);

        /// <summary>From a place in the window, in pixels from its lower left corner, to the ground and back.</summary>
        public Vector2 ToWorld(Vector2 window) => middle + new Vector2((window.x / Screen.width * 2 - 1) * Half.x, (window.y / Screen.height * 2 - 1) * Half.y);
        public Vector2 ToWindow(Vector2 world) => Vector2.Scale(ToShare(world), new Vector2(Screen.width, Screen.height));
        /// <summary>The same as a share of the window, 0 to 1.</summary>
        public Vector2 ToShare(Vector2 world) => new Vector2((world.x - middle.x) / Half.x + 1, (world.y - middle.y) / Half.y + 1) / 2;

        public void Release()
        {
            if (picture == null) return;
            if (view != null) view.targetTexture = null; // when the game closes the camera may be gone first
            picture.Release();
            Object.Destroy(picture);
            picture = null;
        }
    }
}
