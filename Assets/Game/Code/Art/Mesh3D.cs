using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>Generates and caches the low-poly primitives every 3D organism and prop is built from.</summary>
    public static class Mesh3D
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (!Cache.TryGetValue(key, out var m) || m == null) Cache[key] = m = make();
            return m;
        }

        /// <summary>A coarse sphere of radius 1; the flat shader turns its quads into facets.</summary>
        public static Mesh Ball() => Cached("ball", () => Lathe("Ball", 5, 7, t =>
        {
            float a = t * Mathf.PI;
            return new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
        }));

        /// <summary>A cone, base at the origin, tip at +Y (length 1, base radius 0.5).</summary>
        public static Mesh Cone() => Cached("cone", () => Lathe("Cone", 3, 6, t => new Vector2(0.5f * (1f - t), t)));

        /// <summary>A limb segment from origin to +Y (length 1), slightly thicker at the root.</summary>
        public static Mesh Limb() => Cached("limb", () => Lathe("Limb", 4, 6, t =>
        {
            float r = t <= 0f || t >= 1f ? 0.02f : Mathf.Lerp(0.5f, 0.32f, t);
            return new Vector2(r, t);
        }));

        /// <summary>A unit cube centred on the origin.</summary>
        public static Mesh Box() => Cached("box", () =>
        {
            var b = new MeshBatch();
            b.AddBox(Matrix4x4.identity, Color.white);
            return b.Build("Box");
        });

        /// <summary>Solid of revolution around +Y; profile(t) returns (radius, height).</summary>
        static Mesh Lathe(string name, int rings, int sides, System.Func<float, Vector2> profile)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                Vector2 p = profile(r / (float)rings);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), d = Mathf.Sin(a);
                    verts.Add(new Vector3(c * p.x, p.y, d * p.x));
                    normals.Add(new Vector3(c, 0.2f, d).normalized);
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

    /// <summary>Accumulates coloured geometry into one static mesh, so a whole forest is one draw call.</summary>
    public sealed class MeshBatch
    {
        static readonly Vector3[] Corners =
        {
            new Vector3(-.5f, -.5f, -.5f), new Vector3(.5f, -.5f, -.5f), new Vector3(.5f, -.5f, .5f), new Vector3(-.5f, -.5f, .5f),
            new Vector3(-.5f, .5f, -.5f), new Vector3(.5f, .5f, -.5f), new Vector3(.5f, .5f, .5f), new Vector3(-.5f, .5f, .5f),
        };
        static readonly int[,] Faces = { { 4, 7, 6, 5 }, { 0, 1, 2, 3 }, { 0, 4, 5, 1 }, { 2, 6, 7, 3 }, { 1, 5, 6, 2 }, { 3, 7, 4, 0 } };
        static readonly Vector3[] FaceNormals = { Vector3.up, Vector3.down, Vector3.back, Vector3.forward, Vector3.right, Vector3.left };

        readonly List<Vector3> _verts = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<int> _tris = new List<int>();

        public void AddBox(Matrix4x4 m, Color color)
        {
            Color c = color.linear;
            for (int f = 0; f < 6; f++)
            {
                int start = _verts.Count;
                Vector3 n = m.MultiplyVector(FaceNormals[f]).normalized;
                for (int i = 0; i < 4; i++)
                {
                    _verts.Add(m.MultiplyPoint3x4(Corners[Faces[f, i]]));
                    _normals.Add(n);
                    _colors.Add(c);
                }
                _tris.Add(start); _tris.Add(start + 1); _tris.Add(start + 2);
                _tris.Add(start); _tris.Add(start + 2); _tris.Add(start + 3);
            }
        }

        /// <summary>An upward quad at a given height, with its own colour.</summary>
        public void AddQuadUp(Vector3 center, float halfSize, Color color)
        {
            int s = _verts.Count;
            Color c = color.linear;
            _verts.Add(center + new Vector3(-halfSize, 0f, -halfSize));
            _verts.Add(center + new Vector3(-halfSize, 0f, halfSize));
            _verts.Add(center + new Vector3(halfSize, 0f, halfSize));
            _verts.Add(center + new Vector3(halfSize, 0f, -halfSize));
            for (int i = 0; i < 4; i++) { _normals.Add(Vector3.up); _colors.Add(c); }
            _tris.Add(s); _tris.Add(s + 1); _tris.Add(s + 2);
            _tris.Add(s); _tris.Add(s + 2); _tris.Add(s + 3);
        }

        /// <summary>A vertical wall given its top edge, facing along normal.</summary>
        public void AddWall(Vector3 a, Vector3 b, float drop, Vector3 normal, Color color)
        {
            int s = _verts.Count;
            Color c = color.linear;
            _verts.Add(a); _verts.Add(b); _verts.Add(b + Vector3.down * drop); _verts.Add(a + Vector3.down * drop);
            for (int i = 0; i < 4; i++) { _normals.Add(normal); _colors.Add(c); }
            // Winding is irrelevant to look but must face outward for culling.
            Vector3 cross = Vector3.Cross(b - a, Vector3.down);
            if (Vector3.Dot(cross, normal) > 0f)
            {
                _tris.Add(s); _tris.Add(s + 2); _tris.Add(s + 1);
                _tris.Add(s); _tris.Add(s + 3); _tris.Add(s + 2);
            }
            else
            {
                _tris.Add(s); _tris.Add(s + 1); _tris.Add(s + 2);
                _tris.Add(s); _tris.Add(s + 2); _tris.Add(s + 3);
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(_verts);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
