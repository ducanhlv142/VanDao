using System;
using System.Collections.Generic;
using UnityEngine;

namespace VanDao
{
    /// <summary>Every sprite the scene draws, by name, plus the shared materials. Filled by the editor setup.</summary>
    public sealed class SpriteBank : ScriptableObject
    {
        public Sprite[] sprites = Array.Empty<Sprite>();
        public Material lit, unlit, flat, flash, rain, crisp, mask;
        Dictionary<string, Sprite> byName;

        public Sprite Get(string spriteName) => Find(spriteName) ?? throw new KeyNotFoundException("SpriteBank has no sprite named " + spriteName);

        /// <summary>For parts that only some people have. Null when there is no such picture.</summary>
        public Sprite Find(string spriteName)
        {
            if (byName == null)
            {
                byName = new Dictionary<string, Sprite>();
                foreach (Sprite s in sprites) if (s != null) byName[s.name] = s;
            }
            return byName.TryGetValue(spriteName, out Sprite found) ? found : null;
        }

        public SpriteRenderer Make(string spriteName, Transform parent, int order, bool isLit = true)
        {
            var go = new GameObject(spriteName);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = Get(spriteName);
            r.sharedMaterial = isLit ? lit : unlit;
            r.sortingOrder = order;
            return r;
        }
    }

    static class Convert2D
    {
        public static Vector2 ToUnity(this Core.Vec2 v) => new Vector2(v.X, v.Y);
        public static Core.Vec2 ToCore(this Vector2 v) => new Core.Vec2(v.x, v.y);
    }
}
