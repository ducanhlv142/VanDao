using UnityEngine;

namespace VanDao
{
    /// <summary>A fan of thin quads around a point, rebuilt each frame it is shown.</summary>
    sealed class FanMesh
    {
        public const int Rays = 49;
        readonly Mesh mesh = new Mesh { name = "fan" };
        readonly MeshRenderer renderer;
        readonly Vector3[] vertices = new Vector3[Rays * 2];
        readonly Color[] colors = new Color[Rays * 2];
        /// <summary>Fill these for every ray, then call Show.</summary>
        public readonly float[] Inner = new float[Rays], Outer = new float[Rays], Alpha = new float[Rays];

        public FanMesh(string name, Transform parent, Material material, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            renderer.enabled = false;
            var index = new int[(Rays - 1) * 6];
            for (int i = 0, n = 0; i < Rays - 1; i++)
            {
                int a = i * 2;
                index[n++] = a; index[n++] = a + 1; index[n++] = a + 2;
                index[n++] = a + 2; index[n++] = a + 1; index[n++] = a + 3;
            }
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.triangles = index;
        }

        public static float Angle(float from, float to, int ray) => Mathf.Lerp(from, to, ray / (Rays - 1f));

        public void Show(Vector2 centre, float from, float to, Color inner, Color outer)
        {
            for (int i = 0; i < Rays; i++)
            {
                float a = Angle(from, to, i);
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                vertices[i * 2] = centre + d * Inner[i];
                vertices[i * 2 + 1] = centre + d * Outer[i];
                inner.a = outer.a = 1;
                colors[i * 2] = inner;
                colors[i * 2 + 1] = outer;
                colors[i * 2].a = Alpha[i] * 0.15f;
                colors[i * 2 + 1].a = Alpha[i];
            }
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.RecalculateBounds();
            renderer.enabled = true;
        }

        public void Hide() => renderer.enabled = false;
    }

    static class Lines
    {
        public static LineRenderer Make(string name, Transform parent, Material material, int order, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.sortingOrder = order;
            line.useWorldSpace = true;
            line.loop = loop;
            line.numCornerVertices = 2;
            line.textureMode = LineTextureMode.Stretch;
            line.enabled = false;
            return line;
        }

        static readonly Vector3[] ring = new Vector3[40];

        public static void Ellipse(LineRenderer line, Vector2 at, float rx, float ry, float width, Color color, float share = 1)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt(ring.Length * share));
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI / 2 - Mathf.PI * 2 * share * i / (share < 1 ? n - 1 : n);
                ring[i] = at + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
            }
            line.loop = share >= 1;
            line.positionCount = n;
            line.SetPositions(ring);
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            line.enabled = true;
        }
    }
}
