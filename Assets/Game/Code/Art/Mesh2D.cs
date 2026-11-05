using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// Builds faceted 2D meshes: each triangle gets its own flat tone, as though lit from the
    /// upper left, plus an optional thin rim. Colours stay near-white so that one cached mesh can
    /// be tinted per organism. uv.x carries the drift weight used by the shader.
    /// </summary>
    public sealed class Mesh2D
    {
        static readonly Vector2 LightDir = new Vector2(-0.55f, 0.83f);

        readonly List<Vector3> _verts = new List<Vector3>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<Vector2> _uvs = new List<Vector2>();
        readonly List<int> _tris = new List<int>();

        /// <summary>A fan where every triangle is shaded on its own, reading as cut facets.</summary>
        public Mesh2D Facets(IList<Vector2> outline, Vector2 center, float dark = 0.66f, float light = 1f, float rimDrift = 1f)
        {
            int n = outline.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % n];
                Vector2 mid = (a + b) * 0.5f - center;
                float facing = Vector2.Dot(mid.normalized, LightDir) * 0.5f + 0.5f;
                float jitter = (Mathf.Sin(i * 12.9898f) * 43758.5453f) % 1f * 0.05f;
                float shade = Mathf.Clamp01(Mathf.Lerp(dark, light, facing) + jitter);
                Tri(center, 0f, a, rimDrift, b, rimDrift, new Color(shade, shade, shade, 1f));
            }
            return this;
        }

        /// <summary>A soft-edged fan, fading to transparent; only for faint halos.</summary>
        public Mesh2D Halo(IList<Vector2> outline, Vector2 center)
        {
            int c = _verts.Count;
            Add(center, Color.white, 0f);
            for (int i = 0; i < outline.Count; i++) Add(outline[i], new Color(1, 1, 1, 0), 0f);
            for (int i = 0; i < outline.Count; i++)
            {
                _tris.Add(c);
                _tris.Add(c + 1 + i);
                _tris.Add(c + 1 + (i + 1) % outline.Count);
            }
            return this;
        }

        /// <summary>A thin line drawn around a closed outline, offset along its normals.</summary>
        public Mesh2D Stroke(IList<Vector2> outline, float width, Color color, float drift = 1f)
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
                Add(p, color, drift);
                Add(p + outward * width, color, drift);
            }
            for (int i = 0; i < n; i++)
            {
                int a = start + i * 2, b = a + 1, c = start + (i + 1) % n * 2, d = c + 1;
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
            var b = mesh.bounds;
            b.Expand(1f); // The shader displaces vertices; give culling some slack.
            mesh.bounds = b;
            return mesh;
        }

        void Tri(Vector2 a, float wa, Vector2 b, float wb, Vector2 c, float wc, Color color)
        {
            int i = _verts.Count;
            Add(a, color, wa);
            Add(b, color, wb);
            Add(c, color, wc);
            _tris.Add(i); _tris.Add(i + 1); _tris.Add(i + 2);
        }

        void Add(Vector2 p, Color c, float drift)
        {
            _verts.Add(p);
            _colors.Add(c.linear);
            _uvs.Add(new Vector2(drift, 0f));
        }

        // ---- Outlines -------------------------------------------------------------------

        public static Vector2[] Ellipse(float rx, float ry, int segments = 16)
        {
            var pts = new Vector2[segments];
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                pts[i] = new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
            }
            return pts;
        }

        /// <summary>A tapered strip along +x, base at the origin.</summary>
        public static Vector2[] Taper(float length, float baseWidth, float tipWidth, int segments = 10)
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

        /// <summary>A faceted polygon with a given number of sides, radius 1.</summary>
        public static Mesh Gem(int sides = 7) => Cached("gem" + sides, () =>
            new Mesh2D().Facets(Ellipse(1f, 1f, sides), Vector2.zero).Build("Gem"));

        /// <summary>An evenly lit polygon, radius 1.</summary>
        public static Mesh Disc() => Cached("disc", () =>
            new Mesh2D().Facets(Ellipse(1f, 1f, 12), Vector2.zero, 1f, 1f, 0f).Build("Disc"));

        /// <summary>A polygon fading to transparent at its rim. Used for faint halos and clouds.</summary>
        public static Mesh Glow() => Cached("glow", () =>
            new Mesh2D().Halo(Ellipse(1f, 1f, 24), Vector2.zero).Build("Glow"));
    }
}
