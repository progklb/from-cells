using System.Collections.Generic;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>
    /// A faceted planet drawn as a camera-facing disc. A sphere looks the same from every angle, so
    /// a flat fan of triangles, each shaded from the 3D point it stands for, reads as a lit globe
    /// with a terminator and continents, and costs one small mesh. The colours are recomputed each
    /// frame so the planet can turn and the sun can move.
    /// </summary>
    public sealed class GlobeImpostor : MonoBehaviour
    {
        const int Rings = 13;

        readonly List<Vector3> _verts = new List<Vector3>();
        readonly List<Color> _colors = new List<Color>();
        readonly List<Vector2> _centroids = new List<Vector2>();
        Mesh _mesh;
        Transform _halo;
        Paint _haloPaint;
        PlanetIdentity _planet;
        float _seed;

        /// <summary>World-space direction the light comes from.</summary>
        public Vector3 SunDirection = new Vector3(-0.6f, 0.4f, -0.7f);
        /// <summary>The camera the disc faces; null keeps it facing -z, for orthographic 2D use.</summary>
        public Camera Facing;
        public float Spin;
        /// <summary>Where meteors have struck: glowing scars on the surface, as world-space normals.</summary>
        public readonly List<(Vector3 normal, float heat)> Scars = new List<(Vector3, float)>();

        public static GlobeImpostor Create(Transform parent, PlanetIdentity planet, float radius)
        {
            var go = new GameObject("Globe");
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * radius;
            var g = go.AddComponent<GlobeImpostor>();
            g._planet = planet;
            g._seed = (planet.Name.GetHashCode() & 0xffff) * 0.013f;
            g.Build();
            return g;
        }

        void Build()
        {
            // Atmosphere: a soft halo slightly larger than the disc, drawn behind it.
            var (halo, hp) = Sculpt.Make("Atmosphere", transform, Mesh2D.Glow(), Materials.Cell, Color.clear);
            hp.Wobble(0f);
            halo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            halo.transform.localScale = Vector3.one * 1.22f;
            _halo = halo.transform;
            _haloPaint = hp;

            var tris = new List<int>();
            // Concentric rings of triangles; each triangle gets its own three vertices so it can be flat-shaded.
            for (int r = 0; r < Rings; r++)
            {
                float r0 = Radius(r), r1 = Radius(r + 1);
                int no = (r + 1) * 6;
                if (r == 0)
                {
                    for (int j = 0; j < no; j++) AddTri(tris, Vector2.zero, Polar(r1, j / (float)no), Polar(r1, (j + 1) / (float)no));
                    continue;
                }
                // Stitch two rings of different counts by always advancing whichever side is behind.
                int ni = r * 6, a = 0, b = 0;
                while (a < ni || b < no)
                {
                    float nextInner = (a + 1) / (float)ni, nextOuter = (b + 1) / (float)no;
                    if (b < no && (a >= ni || nextOuter <= nextInner))
                    {
                        AddTri(tris, Polar(r0, a / (float)ni), Polar(r1, b / (float)no), Polar(r1, (b + 1) / (float)no));
                        b++;
                    }
                    else
                    {
                        AddTri(tris, Polar(r0, a / (float)ni), Polar(r1, b / (float)no), Polar(r0, (a + 1) / (float)ni));
                        a++;
                    }
                }
            }
            _mesh = new Mesh { name = "Globe" };
            _mesh.SetVertices(_verts);
            _mesh.SetColors(_colors);
            _mesh.SetUVs(0, new List<Vector2>(new Vector2[_verts.Count]));
            _mesh.SetTriangles(tris, 0);
            _mesh.RecalculateBounds();
            var (disc, dp) = Sculpt.Make("Surface", transform, _mesh, Materials.Cell, Color.white);
            dp.Wobble(0f);
        }

        // Rings are spaced so that facets are roughly even in size once projected onto the sphere.
        static float Radius(int r) => Mathf.Sin(r / (float)Rings * Mathf.PI * 0.5f);
        static Vector2 Polar(float r, float t) => new Vector2(Mathf.Cos(t * Mathf.PI * 2f), Mathf.Sin(t * Mathf.PI * 2f)) * r;

        void AddTri(List<int> tris, Vector2 a, Vector2 b, Vector2 c)
        {
            // Wind consistently for a disc facing -z.
            if ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) > 0f) { var t = b; b = c; c = t; }
            int i = _verts.Count;
            _verts.Add(a); _verts.Add(b); _verts.Add(c);
            _colors.Add(Color.white); _colors.Add(Color.white); _colors.Add(Color.white);
            _centroids.Add((a + b + c) / 3f);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        void LateUpdate()
        {
            var t = transform;
            if (Facing != null) t.rotation = Quaternion.LookRotation(t.position - Facing.transform.position, Facing.transform.up);
            Vector3 right = t.right, up = t.up, toViewer = -t.forward;
            Vector3 sun = SunDirection.normalized;
            Quaternion spin = Quaternion.Euler(0f, Spin, 0f);
            Color ocean = _planet.Ocean, land = _planet.Land, ice = new Color(0.86f, 0.9f, 0.94f);
            Color night = new Color(0.02f, 0.03f, 0.06f);

            for (int k = 0; k < _centroids.Count; k++)
            {
                Vector2 p = _centroids[k];
                float z = Mathf.Sqrt(Mathf.Max(0f, 1f - p.sqrMagnitude));
                Vector3 n = right * p.x + up * p.y + toViewer * z;
                Vector3 surface = Quaternion.Inverse(spin) * n;
                float lat = Mathf.Abs(surface.y);
                float height = Noise(surface * 2.1f) * 0.65f + Noise(surface * 5.3f) * 0.35f;
                Color c = height > 0.56f ? Color.Lerp(land, Palette.PaleStone, (height - 0.56f) * 1.8f) : Color.Lerp(ocean * 0.7f, ocean, height / 0.56f);
                if (lat > 0.82f) c = Color.Lerp(c, ice, 0.85f);

                float light = Vector3.Dot(n, sun);
                float lit = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(light * 2.2f + 0.15f));
                float jitter = Mathf.Repeat(Mathf.Sin(k * 12.9898f) * 43758.5453f, 1f) * 0.06f;
                Color shaded = Color.Lerp(night, c * (0.62f + 0.45f * Mathf.Clamp01(light) + jitter), lit);
                // Limb darkening, and a little scattered light on the dark side's edge.
                shaded *= Mathf.Lerp(0.7f, 1f, z);
                foreach (var (scar, heat) in Scars)
                {
                    float d = Vector3.Dot(n, scar);
                    if (d > 0.985f) shaded = Color.Lerp(shaded, new Color(1.5f, 0.55f, 0.18f), Mathf.Clamp01((d - 0.985f) * 90f) * heat);
                }
                shaded.a = 1f;
                Color lin = shaded.linear;
                _colors[k * 3] = _colors[k * 3 + 1] = _colors[k * 3 + 2] = lin;
            }
            _mesh.SetColors(_colors);

            Color tint = _planet.Tint;
            float rim = Mathf.Clamp01(Vector3.Dot(toViewer, sun) * 0.5f + 0.7f);
            _haloPaint.Tint(new Color(tint.r, tint.g, tint.b, 0.55f * rim));
        }

        float Noise(Vector3 p)
        {
            p += Vector3.one * _seed;
            float a = Mathf.PerlinNoise(p.x + 11.3f, p.y + 3.1f);
            float b = Mathf.PerlinNoise(p.y + 7.7f, p.z + 19.9f);
            float c = Mathf.PerlinNoise(p.z + 2.2f, p.x + 5.5f);
            return (a + b + c) / 3f * 1.2f - 0.05f;
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
