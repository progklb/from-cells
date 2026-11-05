using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>Generates and caches the soft primitives that every 3D organism and prop is built from.</summary>
    public static class Mesh3D
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (!Cache.TryGetValue(key, out var m) || m == null) Cache[key] = m = make();
            return m;
        }

        public static Mesh Sphere() => Cached("sphere", () => Lathe("Sphere", 14, 18, t =>
        {
            float a = t * Mathf.PI;
            return new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
        }));

        /// <summary>Teardrop cone, base at origin, tip at +Y (length 1, base radius 0.5).</summary>
        public static Mesh Cone() => Cached("cone", () => Lathe("Cone", 10, 12, t =>
            new Vector2(0.5f * Mathf.Pow(Mathf.Sin(Mathf.Min(t * 3f, 1f) * Mathf.PI * 0.5f), 0.7f) * (1f - t * t), t)));

        /// <summary>Capsule-like limb from origin to +Y (length 1); rounded ends so joints look fleshy.</summary>
        public static Mesh Limb() => Cached("limb", () => Lathe("Limb", 12, 10, t =>
        {
            float a = t * Mathf.PI;
            return new Vector2(Mathf.Pow(Mathf.Sin(a), 0.35f) * 0.5f, t);
        }));

        /// <summary>Solid of revolution around +Y, profile(t) returns (radius, height).</summary>
        static Mesh Lathe(string name, int rings, int sides, System.Func<float, Vector2> profile)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                Vector2 p = profile(t);
                Vector2 q = profile(Mathf.Min(1f, t + 0.01f)) - profile(Mathf.Max(0f, t - 0.01f));
                Vector2 outward = new Vector2(q.y, -q.x).normalized;
                if (r == 0) outward = new Vector2(0f, -1f);
                if (r == rings) outward = new Vector2(0f, 1f);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), d = Mathf.Sin(a);
                    verts.Add(new Vector3(c * p.x, p.y, d * p.x));
                    normals.Add(new Vector3(c * outward.x, outward.y, d * outward.x).normalized);
                    colors.Add(Color.white);
                }
            }
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < sides; s++)
            {
                int a = r * (sides + 1) + s, b = a + sides + 1;
                tris.Add(a); tris.Add(b); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
