using System.Collections.Generic;
using UnityEngine;

namespace Gloop
{
    /// <summary>
    /// Builds soft 2D meshes: gradient fans with inked outlines. Colours are near-white so
    /// a single cached mesh can be tinted per-organism. uv.x carries wobble weight.
    /// </summary>
    public sealed class Mesh2D
    {
        readonly List<Vector3> _verts = new List<Vector3>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<Vector2> _uvs = new List<Vector2>();
        readonly List<int> _tris = new List<int>();

        public Mesh2D Fan(IList<Vector2> outline, Vector2 center, Color inner, Color outer, float centerWobble = 0f, float rimWobble = 1f)
        {
            int c = _verts.Count;
            Add(center, inner, centerWobble);
            for (int i = 0; i < outline.Count; i++) Add(outline[i], outer, rimWobble);
            for (int i = 0; i < outline.Count; i++)
            {
                _tris.Add(c);
                _tris.Add(c + 1 + i);
                _tris.Add(c + 1 + (i + 1) % outline.Count);
            }
            return this;
        }

        /// <summary>An inked line stroked around a closed outline, offset along its normals.</summary>
        public Mesh2D Stroke(IList<Vector2> outline, Vector2 _, float width, Color color, float wobble = 1f)
        {
            int start = _verts.Count;
            int n = outline.Count;
            float area = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % n];
                area += a.x * b.y - b.x * a.y;
            }
            float winding = area >= 0f ? 1f : -1f;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = outline[i];
                Vector2 tangent = (outline[(i + 1) % n] - outline[(i + n - 1) % n]).normalized;
                Vector2 outward = new Vector2(tangent.y, -tangent.x) * winding;
                Add(p, color, wobble);
                Add(p + outward * width, color, wobble);
            }
            for (int i = 0; i < outline.Count; i++)
            {
                int a = start + i * 2, b = a + 1, c = start + (i + 1) % outline.Count * 2, d = c + 1;
                _tris.Add(a); _tris.Add(b); _tris.Add(c);
                _tris.Add(c); _tris.Add(b); _tris.Add(d);
            }
            return this;
        }

        public Mesh Build(string name = "Mesh2D")
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_verts);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateBounds();
            // The shader wobbles vertices; give culling a little slack.
            var b = mesh.bounds;
            b.Expand(1f);
            mesh.bounds = b;
            return mesh;
        }

        void Add(Vector2 p, Color c, float wobble)
        {
            _verts.Add(p);
            _colors.Add(c.linear);
            _uvs.Add(new Vector2(wobble, 0f));
        }

        // ---- Outlines -------------------------------------------------------------------

        public static Vector2[] Ellipse(float rx, float ry, int segments = 32)
        {
            var pts = new Vector2[segments];
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                pts[i] = new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
            }
            return pts;
        }

        /// <summary>A rounded tapered tentacle along +x, base at origin.</summary>
        public static Vector2[] Taper(float length, float baseWidth, float tipWidth, int segments = 16)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                pts.Add(new Vector2(t * length, Mathf.Lerp(baseWidth, tipWidth, t)));
            }
            for (int i = segments; i >= 0; i--)
            {
                float t = i / (float)segments;
                pts.Add(new Vector2(t * length, -Mathf.Lerp(baseWidth, tipWidth, t)));
            }
            return pts.ToArray();
        }

        // ---- Common shapes --------------------------------------------------------------

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (!Cache.TryGetValue(key, out var m) || m == null) Cache[key] = m = make();
            return m;
        }

        public static readonly Color OutlineShade = new Color(0.22f, 0.2f, 0.28f);

        public static Mesh SoftCircle() => Cached("softCircle", () =>
        {
            var outline = Ellipse(1f, 1f);
            return new Mesh2D().Fan(outline, Vector2.zero, Color.white, new Color(0.82f, 0.82f, 0.85f)).Stroke(outline, Vector2.zero, 0.09f, OutlineShade).Build("SoftCircle");
        });

        /// <summary>A flat circle with no outline; for pupils, highlights and shadows.</summary>
        public static Mesh FlatCircle() => Cached("flatCircle", () =>
            new Mesh2D().Fan(Ellipse(1f, 1f, 20), Vector2.zero, Color.white, Color.white, 0f, 0f).Build("FlatCircle"));

        /// <summary>A circle fading to transparent at its rim. Used for glows and clouds.</summary>
        public static Mesh GlowCircle() => Cached("glowCircle", () =>
            new Mesh2D().Fan(Ellipse(1f, 1f, 28), Vector2.zero, Color.white, new Color(1, 1, 1, 0), 0f, 0.5f).Build("GlowCircle"));
    }
}
