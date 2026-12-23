using System.Collections.Generic;
using Core;
using UnityEngine;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace LongMemory
{
    /// <summary>
    /// Shows the <see cref="TideLand"/>: the ground in flat-shaded chunks, the water over it, sunbeams
    /// on the pool floor, the cairn on the dunes where the journey ends, and the pebbles, grains and tufts
    /// that keep every scale of the view full of detail.
    /// </summary>
    public sealed class TideWorld : MonoBehaviour
    {
        const float Min = TideLand.Min, Max = TideLand.Max, GroundStep = 4f, WaterStep = 8f;
        const int ChunkQuads = 70;
        /// <summary>The beacon over the cairn rises high enough to be seen from far down the shore.</summary>
        const float BeaconHeight = 80f;
        static readonly int IsoViewId = Shader.PropertyToID("_IsoView");
        static readonly int TideSeaId = Shader.PropertyToID("_TideSea");
        static readonly int ShallowId = Shader.PropertyToID("_Shallow");
        static readonly int DeepId = Shader.PropertyToID("_Deep");
        static readonly int SunbeamsId = Shader.PropertyToID("_Sunbeams");
        static readonly int SunbeamCountId = Shader.PropertyToID("_SunbeamCount");
        static readonly int SunbeamLightId = Shader.PropertyToID("_SunbeamLight");
        static readonly int SunbeamClearingId = Shader.PropertyToID("_SunbeamClearing");
        static readonly int SunbeamCausticsId = Shader.PropertyToID("_SunbeamCaustics");
        /// <summary>How many sunbeams the shaders light at once; matches LM_MAX_SUNBEAMS in LMSunbeams.hlsl.</summary>
        const int LitBeams = 16;

        static JourneySettings Tuning => JourneySettings.Instance;

        readonly List<Mesh> _meshes = new List<Mesh>();
        TideLand _land;
        BandedScatter _scatter;
        Transform _beacon;
        Material _water;
        readonly Vector4[] _lit = new Vector4[LitBeams];
        readonly float[] _litDistance = new float[LitBeams];

        public TideLand Land => _land;

        public static TideWorld Create(Transform parent, TideLand land, int seed)
        {
            var go = new GameObject("TideWorld");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<TideWorld>();
            w._land = land;
            Shader.SetGlobalFloat(TideSeaId, 1f);
            w.BuildGround();
            w.BuildWater();
            w.BuildGoal();
            w._scatter = BandedScatter.Create(go.transform, Materials.Flat, w.Decorate, 0.02f, 2f, 14, seed);
            w._scatter.VisibleShare = new Vector2(0.028f, 0.2f);
            return w;
        }

        /// <summary>Keeps the detail around the focus right for the view, sizes the ripples to it, and colours the water for the mood.</summary>
        public void Tick(Vector3 focus, float view, Palette.PoolColors pool)
        {
            _scatter.Tick(focus, view);
            LightBeams(focus);
            Shader.SetGlobalFloat(IsoViewId, view);
            _water.SetColor(ShallowId, new Color(pool.Shallow.r, pool.Shallow.g, pool.Shallow.b, 0.5f));
            _water.SetColor(DeepId, new Color(pool.Deep.r, pool.Deep.g, pool.Deep.b, 0.93f));
            float width = Mathf.Max(1.5f, view * 0.025f);
            if (_beacon != null) _beacon.localScale = new Vector3(width, BeaconHeight, width);
        }

        // ---- Ground ------------------------------------------------------------------------------

        void BuildGround()
        {
            int quads = Mathf.CeilToInt((Max - Min) / GroundStep);
            for (int cx = 0; cx < quads; cx += ChunkQuads)
            for (int cz = 0; cz < quads; cz += ChunkQuads)
            {
                int nx = Mathf.Min(ChunkQuads, quads - cx), nz = Mathf.Min(ChunkQuads, quads - cz);
                var mesh = Grid(cx, cz, nx, nz, GroundStep, (x, z, h) => Ground(x, z, h), h => h);
                mesh.RecalculateNormals();
                var (go, _) = Sculpt.Make("Ground", transform, mesh, Materials.Flat, Color.white, true);
                go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _meshes.Add(mesh);
            }
        }

        Color Ground(float x, float z, float h)
        {
            var p = new Vector3(x, 0f, z);
            float inland = _land.Inland(p);
            float blotch = Mathf.PerlinNoise(x * 0.045f + 7f, z * 0.045f + 3f);
            Color c;
            if (h < 0f)
            {
                // Pool floor: sand with algae, fading to the abyss in the open sea. The water darkens it further.
                Color floor = Color.Lerp(Palette.TideFloor, Palette.TideAlgae, Mathf.SmoothStep(0.35f, 0.75f, blotch));
                c = Color.Lerp(floor, Palette.TideAbyss, Mathf.Clamp01(-h / 16f));
                c = Color.Lerp(c, Palette.WetSand, Mathf.Clamp01(1f + h / 1.2f) * 0.6f);
            }
            else if (inland < Tuning.BeachWidth)
            {
                // Beach: wet and dark at the waterline, pale above it.
                c = Color.Lerp(Palette.WetSand, Palette.Sand, Mathf.Clamp01(h / 1.5f));
                c = Color.Lerp(c, Palette.PaleStone, blotch * 0.2f);
            }
            else
            {
                // Dunes: pale sand with grass taking hold in the hollows.
                float grass = Mathf.SmoothStep(0.45f, 0.8f, blotch) * Mathf.Clamp01((inland - Tuning.BeachWidth) / 60f);
                c = Color.Lerp(Color.Lerp(Palette.Sand, Palette.PaleStone, 0.35f), Palette.Sage * 0.85f, grass);
            }
            return c.linear;
        }

        // ---- Water -------------------------------------------------------------------------------

        void BuildWater()
        {
            int quads = Mathf.CeilToInt((Max - Min) / WaterStep);
            // Red carries depth to the shader; the plane itself is flat at sea level.
            var mesh = Grid(0, 0, quads, quads, WaterStep, (x, z, h) => new Color(Mathf.Clamp01(-h / 40f), 0f, 0f, 1f), h => 0f);
            var go = new GameObject("Water");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            // Drawn after the ground but before the creatures, so it darkens the floor and never the life on it.
            _water = Materials.New("LongMemory/Shallows");
            _water.renderQueue = 2050;
            r.sharedMaterial = _water;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _meshes.Add(mesh);

            foreach (var p in _land.Puddles) BuildPuddle(p);
        }

        /// <summary>A puddle's own water: a disc at its level, deepest in the middle.</summary>
        void BuildPuddle(TideLand.Puddle p)
        {
            const int sides = 20;
            var verts = new List<Vector3> { Vector3.zero };
            var colours = new List<Color> { new Color((p.Depth + 0.25f) / 40f, 0f, 0f, 1f) };
            var tris = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * p.WaterRadius);
                colours.Add(Color.clear);
                if (i < sides) { tris.Add(0); tris.Add(i + 2); tris.Add(i + 1); }
            }
            var mesh = new Mesh { name = "Puddle" };
            mesh.SetVertices(verts);
            mesh.SetColors(colours);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            _meshes.Add(mesh);
            var go = new GameObject("Puddle");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(p.Centre.x, p.Level, p.Centre.y);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _water;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        Mesh Grid(int cx, int cz, int nx, int nz, float step, System.Func<float, float, float, Color> colour, System.Func<float, float> lift)
        {
            var verts = new List<Vector3>((nx + 1) * (nz + 1));
            var colours = new List<Color>(verts.Capacity);
            var tris = new List<int>(nx * nz * 6);
            for (int i = 0; i <= nx; i++)
            for (int j = 0; j <= nz; j++)
            {
                float x = Min + (cx + i) * step, z = Min + (cz + j) * step;
                float h = _land.Height(x, z);
                verts.Add(new Vector3(x, lift(h), z));
                colours.Add(colour(x, z, h));
            }
            for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                int a = i * (nz + 1) + j, b = a + nz + 1;
                tris.Add(a); tris.Add(a + 1); tris.Add(b);
                tris.Add(b); tris.Add(a + 1); tris.Add(b + 1);
            }
            var mesh = new Mesh { name = "TideGrid", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            mesh.SetColors(colours);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---- Sunbeams and the goal ---------------------------------------------------------------

        /// <summary>
        /// Sends the sunbeams nearest the focus to the shaders, which light the floor and everything in the
        /// beams, and clear the water over them. Drawn as light rather than as a mesh, so they follow the
        /// floor over any slope.
        /// </summary>
        void LightBeams(Vector3 focus)
        {
            var beams = _land.Beams;
            int count = 0;
            for (int b = 0; b < beams.Count; b++)
            {
                var beam = beams[b];
                float d = Vector2.Distance(beam.Centre, new Vector2(focus.x, focus.z)) - beam.Radius;
                // Insertion into the nearest few, kept in order.
                int at = count < LitBeams ? count : LitBeams;
                while (at > 0 && _litDistance[at - 1] > d) at--;
                if (at >= LitBeams) continue;
                for (int k = Mathf.Min(count, LitBeams - 1); k > at; k--)
                {
                    _lit[k] = _lit[k - 1];
                    _litDistance[k] = _litDistance[k - 1];
                }
                _lit[at] = new Vector4(beam.Centre.x, beam.Centre.y, beam.Radius, b * 1.7f);
                _litDistance[at] = d;
                if (count < LitBeams) count++;
            }
            var t = Tuning;
            Shader.SetGlobalVectorArray(SunbeamsId, _lit);
            Shader.SetGlobalFloat(SunbeamCountId, count);
            Shader.SetGlobalColor(SunbeamLightId, Palette.TideSunlight.linear * t.SunbeamBrightness);
            Shader.SetGlobalFloat(SunbeamClearingId, t.SunbeamClearing);
            Shader.SetGlobalFloat(SunbeamCausticsId, t.SunbeamCaustics);
        }

        void BuildGoal()
        {
            Vector3 g = _land.Goal;
            var root = new GameObject("Cairn").transform;
            root.SetParent(transform, false);
            root.position = g;
            var batch = new MeshBatch();
            var rng = new System.Random(11);
            float y = 0f;
            for (int i = 0; i < 7; i++)
            {
                float s = Mathf.Lerp(5f, 1.6f, i / 6f);
                float h = s * 0.45f;
                var m = Matrix4x4.TRS(new Vector3(((float)rng.NextDouble() - 0.5f) * 0.6f, y + h * 0.5f, ((float)rng.NextDouble() - 0.5f) * 0.6f),
                    Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 10f, (float)rng.NextDouble() * 360f, ((float)rng.NextDouble() - 0.5f) * 10f),
                    new Vector3(s, h, s * 0.85f));
                batch.AddStone(m, Color.Lerp(Palette.Stone, Palette.PaleStone, (float)rng.NextDouble()));
                y += h * 0.9f;
            }
            var cairn = batch.Build().ToMesh("Cairn");
            _meshes.Add(cairn);
            Sculpt.Make("Stones", root, cairn, Materials.Flat, Color.white, true);

            var (ring, _) = Sculpt.Make("Ring", root, TideMeshes.Ring(), Materials.Glow, new Color(Palette.Amber.r, Palette.Amber.g, Palette.Amber.b, 0.55f));
            ring.transform.localPosition = Vector3.up * 0.2f;
            ring.transform.localScale = Vector3.one * Tuning.GoalRadius;
            var (beacon, _) = Sculpt.Make("Beacon", root, TideMeshes.Shaft(), Materials.Glow, new Color(Palette.Amber.r, Palette.Amber.g, Palette.Amber.b, 0.35f));
            beacon.transform.localPosition = Vector3.up * y;
            _beacon = beacon.transform;
            _beacon.localScale = new Vector3(2f, BeaconHeight, 2f);
        }

        // ---- Detail at every scale ---------------------------------------------------------------

        void Decorate(MeshBatch batch, System.Random rng, Vector3 min, float cell, float size)
        {
            int count = 3 + rng.Next(5);
            for (int i = 0; i < count; i++)
            {
                var p = min + new Vector3((float)rng.NextDouble() * cell, 0f, (float)rng.NextDouble() * cell);
                float h = _land.Height(p.x, p.z);
                if (h < -14f && rng.NextDouble() < 0.7) continue;
                float inland = _land.Inland(p);
                float s = size * Mathf.Lerp(0.6f, 1.5f, (float)rng.NextDouble());
                float roll = (float)rng.NextDouble();
                p.y = h;

                if (h < 0f)
                {
                    if (roll < 0.55f) Pebble(batch, rng, p, s, Jitter(rng, Color.Lerp(Palette.Stone, Palette.Sand, (float)rng.NextDouble() * 0.6f) * 0.8f));
                    else if (roll < 0.8f) Fleck(batch, rng, p, s, Jitter(rng, rng.NextDouble() < 0.6 ? Palette.Sage * 0.8f : Palette.PaleStone));
                    else Tuft(batch, rng, p, s, Jitter(rng, Color.Lerp(Palette.Sage, Palette.Forest, 0.4f)), 1.6f);
                }
                else if (inland < Tuning.BeachWidth)
                {
                    if (roll < 0.5f) Pebble(batch, rng, p, s, Jitter(rng, Color.Lerp(Palette.Stone, Palette.PaleStone, (float)rng.NextDouble())));
                    else if (roll < 0.8f) Fleck(batch, rng, p, s, Jitter(rng, Color.Lerp(Palette.PaleStone, Color.white, 0.3f)));
                    else Pebble(batch, rng, p, s * 1.2f, Jitter(rng, Palette.Forest * 0.7f), 0.25f);
                }
                else
                {
                    if (roll < 0.6f) Tuft(batch, rng, p, s, Jitter(rng, Color.Lerp(Palette.Sage, Palette.Forest, (float)rng.NextDouble() * 0.5f)), 2.2f);
                    else Pebble(batch, rng, p, s, Jitter(rng, Color.Lerp(Palette.Stone, Palette.PaleStone, (float)rng.NextDouble())));
                }
            }
        }

        static void Pebble(MeshBatch batch, System.Random rng, Vector3 p, float s, Color c, float flat = 0.45f)
        {
            var scale = new Vector3(s * Range(rng, 0.7f, 1.3f), s * Range(rng, 0.25f, 0.6f) * (flat / 0.45f), s * Range(rng, 0.6f, 1.1f));
            var rot = Quaternion.Euler(Range(rng, -12f, 12f), Range(rng, 0f, 360f), Range(rng, -12f, 12f));
            batch.AddStone(Matrix4x4.TRS(p + Vector3.up * scale.y * 0.2f, rot, scale), c);
        }

        static void Fleck(MeshBatch batch, System.Random rng, Vector3 p, float s, Color c)
        {
            var rot = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f);
            batch.AddBox(Matrix4x4.TRS(p, rot, new Vector3(s * 0.9f, s * 0.05f, s * 0.5f)), c);
        }

        static void Tuft(MeshBatch batch, System.Random rng, Vector3 p, float s, Color c, float tall)
        {
            int blades = 2 + rng.Next(3);
            for (int b = 0; b < blades; b++)
            {
                float h = s * tall * Range(rng, 0.6f, 1.2f);
                var rot = Quaternion.Euler(Range(rng, -18f, 18f), Range(rng, 0f, 360f), Range(rng, -18f, 18f));
                var off = new Vector3(Range(rng, -0.3f, 0.3f) * s, h * 0.45f, Range(rng, -0.3f, 0.3f) * s);
                batch.AddBox(Matrix4x4.TRS(p + off, rot, new Vector3(s * 0.12f, h, s * 0.12f)), c);
            }
        }

        static Color Jitter(System.Random rng, Color c)
        {
            float k = Range(rng, 0.88f, 1.1f);
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        static float Range(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        void OnDestroy()
        {
            foreach (var m in _meshes) if (m != null) Destroy(m);
            if (_water != null) Destroy(_water);
            Shader.SetGlobalFloat(TideSeaId, 0f);
            Shader.SetGlobalFloat(SunbeamCountId, 0f);
        }
    }
}
