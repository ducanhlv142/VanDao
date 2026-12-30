using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace VanDao
{
    /// <summary>Pictures of the beasts that the game draws by itself. One is painted at a time and never on the thread that shows the game, so nobody waits for a dragon.</summary>
    public sealed class BeastFrames
    {
        const int Each = 4;
        readonly Dictionary<string, Action<PixelCanvas, int, string, float>> painters = new Dictionary<string, Action<PixelCanvas, int, string, float>>();
        readonly Dictionary<(string kind, int age, string gait, int frame), Sprite> made = new Dictionary<(string, int, string, int), Sprite>();
        readonly HashSet<(string, int, string)> asked = new HashSet<(string, int, string)>();
        readonly List<(string kind, int age, string gait, int frame)> waiting = new List<(string, int, string, int)>();
        readonly ConcurrentQueue<((string kind, int age, string gait, int frame) key, PixelCanvas c, int x, int y)> painted = new ConcurrentQueue<((string, int, string, int), PixelCanvas, int, int)>();
        Task painting;

        public BeastFrames()
        {
            foreach (var some in new[] { Divine.Legends(), Divine.Wardens9(), Divine.Little(), Divine.Plainly(), Divine.Apart() }) foreach (var kv in some) painters[kv.Key] = kv.Value;
        }

        public bool Has(string kind) => painters.ContainsKey(kind);

        /// <summary>The picture, or the nearest one there is while it is still being painted, or null the first moment anybody sees one.</summary>
        public Sprite Of(string kind, int age, string gait, int frame)
        {
            Ask(kind, age, gait);
            if (made.TryGetValue((kind, age, gait, frame), out Sprite s)) return s;
            for (int i = 0; i < Each; i++) if (made.TryGetValue((kind, age, gait, i), out s)) return s;
            foreach (string other in Divine.Gaits) for (int i = 0; i < Each; i++) if (made.TryGetValue((kind, age, other, i), out s)) return s;
            return null;
        }

        /// <summary>Whatever is asked for last is what is on the screen now, so it goes first, standing before everything else.</summary>
        void Ask(string kind, int age, string gait)
        {
            if (!asked.Add((kind, age, gait))) return;
            for (int i = Each - 1; i >= 0; i--) waiting.Add((kind, age, gait, i));
        }

        /// <summary>Asks for all it can do, before it does it.</summary>
        public void Expect(string kind, int age)
        {
            if (!Has(kind) || asked.Contains((kind, age, "stand"))) return;
            foreach (string gait in new[] { "act", "run", "walk", "stand" }) Ask(kind, age, gait);
        }

        /// <summary>Once a picture frame: takes what is dry and gives the painter the next one.</summary>
        public void Tick()
        {
            if (painted.TryDequeue(out var done))
            {
                PixelCanvas c = done.c;
                var rows = new uint[c.W * c.H];
                for (int y = 0; y < c.H; y++) Array.Copy(c.Px, y * c.W, rows, (c.H - 1 - y) * c.W, c.W); // a texture starts at the bottom
                var picture = new Texture2D(c.W, c.H, TextureFormat.BGRA32, false) { name = "beast " + done.key.kind, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                picture.SetPixelData(rows, 0);
                picture.Apply(false, true);
                made[done.key] = Sprite.Create(picture, new Rect(0, 0, c.W, c.H), new Vector2(done.x / (float)c.W, 1 - done.y / (float)c.H), 42, 0, SpriteMeshType.FullRect);
            }
            if (waiting.Count == 0 || painting != null && !painting.IsCompleted) return;
            if (painting != null && painting.IsFaulted) Debug.LogException(painting.Exception);
            var next = waiting[waiting.Count - 1];
            waiting.RemoveAt(waiting.Count - 1);
            var paint = painters[next.kind];
            painting = Task.Run(() => { var (c, x, y) = Divine.Legend(paint, next.age, next.gait, next.frame / (float)Each); painted.Enqueue((next, c, x, y)); });
        }

        public void Forget()
        {
            foreach (Sprite s in made.Values) { UnityEngine.Object.Destroy(s.texture); UnityEngine.Object.Destroy(s); }
            made.Clear(); asked.Clear(); waiting.Clear();
        }
    }
}
