using UnityEngine;

namespace VanDao
{
    public enum Bit { Blood, Fish, Feather, Ring, Mist, Splash, Spark, Qi, Gold, Shade, Count }

    /// <summary>A fixed budget of small moving sprites. When it is full the oldest one makes room.</summary>
    sealed class ParticlePool
    {
        struct Particle { public Bit Kind; public Vector2 Position, Velocity; public float Age, Life, Size, Turn; }

        const int Budget = 320;
        readonly Particle[] all = new Particle[Budget];
        readonly SpriteRenderer[] views = new SpriteRenderer[Budget];
        readonly Sprite[] sprites = new Sprite[(int)Bit.Count];
        readonly System.Random rng = new System.Random(7);
        int next;
        public int Active { get; private set; }

        public ParticlePool(SpriteBank bank, Transform parent)
        {
            string[] names = { "dot", "ink_fish", "feather", "ring", "glow", "ring", "dot", "dot", "dot", "glow" };
            for (int i = 0; i < names.Length; i++) sprites[i] = bank.Get(names[i]);
            for (int i = 0; i < Budget; i++) { views[i] = bank.Make("dot", parent, StageView.ParticleOrder, false); views[i].enabled = false; }
        }

        public float Range(float a, float b) => a + (b - a) * (float)rng.NextDouble();

        public void Clear()
        {
            for (int i = 0; i < Budget; i++) { all[i].Life = 0; views[i].enabled = false; }
            Active = 0;
        }

        public void Spawn(Bit kind, Vector2 at, Vector2 velocity, float life, float size)
        {
            all[next] = new Particle { Kind = kind, Position = at, Velocity = velocity, Life = life, Size = size, Turn = Range(-180, 180) };
            SpriteRenderer v = views[next];
            v.sprite = sprites[(int)kind];
            v.sortingOrder = kind == Bit.Splash ? StageView.ShadowOrder - 1 : StageView.ParticleOrder;
            v.enabled = true;
            next = (next + 1) % Budget;
        }

        public void Burst(Bit kind, int count, Vector2 at, float speed, float life, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Range(0, Mathf.PI * 2), s = speed * Range(0.3f, 1.3f);
                Spawn(kind, at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, life * Range(0.7f, 1.3f), size);
            }
        }

        public void Update(float dt)
        {
            Active = 0;
            for (int i = 0; i < Budget; i++)
            {
                if (all[i].Life <= 0) continue;
                ref Particle p = ref all[i];
                p.Age += dt;
                SpriteRenderer v = views[i];
                if (p.Age >= p.Life) { p.Life = 0; v.enabled = false; continue; }
                Active++;
                if (p.Kind == Bit.Blood || p.Kind == Bit.Spark) p.Velocity.y -= 6 * dt;
                p.Position += p.Velocity * dt;
                float k = 1 - p.Age / p.Life, size = p.Size, angle = 0;
                Color c = Color.white;
                switch (p.Kind)
                {
                    case Bit.Blood: c = new Color(0.62f, 0.05f, 0.07f, Mathf.Min(1, k * 2)); break;
                    case Bit.Spark: c = new Color(1, 0.86f, 0.55f, k); break;
                    case Bit.Qi: c = new Color(0.55f, 1, 0.86f, 0.8f * k); break;
                    case Bit.Gold: c = new Color(1, 0.84f, 0.42f, k); break;
                    case Bit.Shade: c = new Color(0.10f, 0.07f, 0.17f, 0.5f * k); size *= 1.4f - k * 0.5f; break;
                    case Bit.Fish: c.a = k * 0.9f; angle = Mathf.Atan2(p.Velocity.y, p.Velocity.x) * Mathf.Rad2Deg; break;
                    case Bit.Feather: c.a = k; angle = p.Turn + p.Age * 160; break;
                    case Bit.Ring: c.a = k; size *= 1.15f - k * 0.8f; break;
                    case Bit.Mist: c = new Color(0.8f, 0.88f, 0.92f, 0.15f * k); size *= 1.3f - k * 0.6f; break;
                    case Bit.Splash: c = new Color(2.2f, 2.0f, 1.7f, 0.5f * k); size *= 1.1f - k; break;
                }
                v.color = c;
                Transform t = v.transform;
                t.localPosition = p.Position;
                t.localRotation = Quaternion.Euler(0, 0, angle);
                t.localScale = new Vector3(size, size, 1);
            }
        }
    }
}
