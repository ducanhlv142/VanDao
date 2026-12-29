using System.Collections.Generic;
using UnityEngine;

namespace VanDao
{
    /// <summary>Pictures of the player's own weapon when it leaves the hand, painted the first time each is needed.</summary>
    public sealed class HeldBlades
    {
        readonly Dictionary<string, Sprite> made = new Dictionary<string, Sprite>();

        public Sprite Of(string id)
        {
            if (made.TryGetValue(id, out Sprite s)) return s;
            PixelCanvas c = FigurePainter.Flying(id);
            var rows = new uint[c.W * c.H];
            for (int y = 0; y < c.H; y++) System.Array.Copy(c.Px, y * c.W, rows, (c.H - 1 - y) * c.W, c.W); // a texture starts at the bottom
            var picture = new Texture2D(c.W, c.H, TextureFormat.BGRA32, false) { name = "flying " + id, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            picture.SetPixelData(rows, 0);
            picture.Apply(false);
            return made[id] = Sprite.Create(picture, new Rect(0, 0, c.W, c.H), new Vector2(c.OriginX / c.W, 1 - c.OriginY / c.H), 42, 0, SpriteMeshType.FullRect);
        }

        public void Forget()
        {
            foreach (Sprite s in made.Values) { Object.Destroy(s.texture); Object.Destroy(s); }
            made.Clear();
        }
    }
}
