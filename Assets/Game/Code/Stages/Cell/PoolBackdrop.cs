using System.Collections.Generic;
using UnityEngine;
using Core;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace LongMemory
{
    /// <summary>
    /// The pool's layered field. From back to front: the instrument grid, slow light shafts, the
    /// silhouettes of much larger life passing far below, parallax particulate, rising bubbles, and a
    /// few out-of-focus motes drifting past the lens. Together they make a flat plane read as deep water.
    /// </summary>
    public sealed class PoolBackdrop : MonoBehaviour
    {
        const int MoteCount = 40;
        const int HazeCount = 9;
        const int ShaftCount = 5;
        static readonly int Deep = Shader.PropertyToID("_Deep");
        static readonly int Shallow = Shader.PropertyToID("_Shallow");
        static readonly int Caustic = Shader.PropertyToID("_Caustic");
        static readonly int DepthId = Shader.PropertyToID("_Depth");

        struct Mote { public Transform T; public Paint P; public Vector2 Pos; public float Depth, Size; }

        sealed class Giant
        {
            public Transform T;
            public Paint P;
            public Vector2 Pos, Velocity;
            public float Parallax, Wave, Alpha;
        }

        GameContext _ctx;
        Material _material;
        Transform _quad;
        Mote[] _motes, _haze, _shafts;
        readonly List<Giant> _giants = new List<Giant>();
        float _bubbleTimer, _giantTimer = 4f;

        /// <summary>0 at the surface film, 1 in the deep. Set by the stage.</summary>
        public float Depth { get; set; }
        /// <summary>The size tier, which decides what kind of giants pass below.</summary>
        public int Tier { get; set; }
        /// <summary>World scale of the current tier.</summary>
        public float Scale { get; set; } = 1f;
        /// <summary>Whether to show the deep-water life layer at all; the title screen keeps it quiet.</summary>
        public bool Giants { get; set; } = true;

        public static PoolBackdrop Create(Transform parent, GameContext ctx)
        {
            var go = new GameObject("PoolBackdrop");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<PoolBackdrop>();
            b._ctx = ctx;
            b.Build();
            return b;
        }

        void Build()
        {
            _material = Materials.New("LongMemory/Dish");
            var quad = new Mesh { name = "BackdropQuad" };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.RecalculateBounds();
            var (go, _) = Sculpt.Make("Field", transform, quad, _material, Color.white);
            _quad = go.transform;

            _shafts = new Mote[ShaftCount];
            for (int i = 0; i < ShaftCount; i++)
            {
                var (m, paint) = Sculpt.Make("Shaft", transform, Mesh2D.Glow(), Materials.Cell, new Color(0.6f, 0.85f, 0.9f, 0.04f));
                paint.Wobble(0f);
                m.transform.rotation = Quaternion.Euler(0f, 0f, 62f);
                _shafts[i] = new Mote { T = m.transform, P = paint, Pos = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)), Depth = Random.Range(0.02f, 0.06f), Size = Random.Range(0.6f, 1.2f) };
            }

            _motes = new Mote[MoteCount];
            for (int i = 0; i < MoteCount; i++)
            {
                var (m, paint) = Sculpt.Make("Mote", transform, Mesh2D.Gem(4), Materials.Cell, new Color(0.6f, 0.8f, 0.85f, Random.Range(0.1f, 0.3f)));
                paint.Wobble(0f);
                float size = Random.Range(0.03f, 0.1f);
                m.transform.localScale = Vector3.one * size;
                _motes[i] = new Mote { T = m.transform, P = paint, Pos = Random.insideUnitCircle * 30f, Depth = Random.Range(0.3f, 0.8f), Size = size };
            }

            _haze = new Mote[HazeCount];
            for (int i = 0; i < HazeCount; i++)
            {
                var (m, paint) = Sculpt.Make("Haze", transform, Mesh2D.Glow(), Materials.Cell, new Color(0.7f, 0.85f, 0.9f, Random.Range(0.01f, 0.025f)));
                paint.Wobble(0f);
                _haze[i] = new Mote { T = m.transform, P = paint, Pos = Random.insideUnitCircle * 30f, Depth = Random.Range(1.3f, 1.7f), Size = Random.Range(0.12f, 0.3f) };
            }
        }

        public void Tick(Camera cam)
        {
            var pool = _ctx.Visuals.CurrentPool();
            _material.SetColor(Deep, pool.Deep);
            _material.SetColor(Shallow, pool.Shallow);
            _material.SetColor(Caustic, pool.Caustic);
            _material.SetFloat(DepthId, Depth);

            Vector3 c = cam.transform.position;
            float h = cam.orthographicSize;
            float w = h * cam.aspect;
            _quad.position = new Vector3(c.x, c.y, 30f);
            _quad.localScale = new Vector3(w * 2.6f, h * 2.6f, 1f);
            float time = Time.time;
            float frost = _ctx.Session.Climate.Frost;

            // Light shafts: broad, very faint, fixed to the view and fading out as you go deeper.
            for (int i = 0; i < _shafts.Length; i++)
            {
                ref var s = ref _shafts[i];
                float x = Mathf.Repeat(s.Pos.x + time * s.Depth * 0.2f + 1f, 2f) - 1f;
                s.T.position = new Vector3(c.x + x * w * 1.4f, c.y + s.Pos.y * h * 0.4f, 26f);
                s.T.localScale = new Vector3(h * 0.35f * s.Size, h * 3f, 1f);
                float a = (0.014f + 0.008f * Mathf.Sin(time * 0.3f + i * 2f)) * (1f - Depth * 0.85f);
                s.P.Tint(new Color(pool.Caustic.r, pool.Caustic.g, pool.Caustic.b, a));
            }

            if (Giants) TickGiants(c, w, h, pool);

            Vector2 extent = new Vector2(w + 2f, h + 2f);
            for (int i = 0; i < _motes.Length; i++)
            {
                ref var m = ref _motes[i];
                // Parallax: deeper motes move less with the camera, wrapped inside the view.
                Vector2 view = m.Pos * Scale - (Vector2)c * m.Depth + new Vector2(Mathf.Sin(time * 0.2f + i), Mathf.Cos(time * 0.15f + i * 2f)) * 0.5f * Scale;
                view.x = Mathf.Repeat(view.x + extent.x, extent.x * 2f) - extent.x;
                view.y = Mathf.Repeat(view.y + extent.y, extent.y * 2f) - extent.y;
                m.T.position = new Vector3(c.x + view.x, c.y + view.y, 20f);
                // In a frost the particulate turns to ice: whiter, larger, slowly turning.
                m.T.localScale = Vector3.one * m.Size * Scale * (1f + frost * 1.2f);
                m.T.rotation = Quaternion.Euler(0f, 0f, time * 20f * frost + i * 37f);
                m.P.Tint(Color.Lerp(new Color(0.6f, 0.8f, 0.85f, 0.2f), new Color(0.9f, 0.96f, 1f, 0.45f), frost));
            }

            // Foreground haze moves faster than the world, as if close to the lens.
            Vector2 wide = new Vector2(w * 1.3f, h * 1.3f);
            for (int i = 0; i < _haze.Length; i++)
            {
                ref var m = ref _haze[i];
                Vector2 view = m.Pos * h * 0.08f - (Vector2)c * (m.Depth - 1f) + new Vector2(Mathf.Sin(time * 0.07f + i), Mathf.Cos(time * 0.05f + i)) * h * 0.1f;
                view.x = Mathf.Repeat(view.x + wide.x, wide.x * 2f) - wide.x;
                view.y = Mathf.Repeat(view.y + wide.y, wide.y * 2f) - wide.y;
                m.T.position = new Vector3(c.x + view.x, c.y + view.y, -20f);
                m.T.localScale = Vector3.one * h * m.Size;
            }

            // Ambient bubbles: fixed world size, so they look smaller the larger you grow.
            _bubbleTimer -= Time.deltaTime;
            if (_bubbleTimer <= 0f)
            {
                _bubbleTimer = Random.Range(0.5f, 1.4f) * (1f + Depth);
                Vector2 at = (Vector2)c + new Vector2(Random.Range(-w, w), Random.Range(-h, h));
                Bubble.Spawn(transform, at, Random.Range(0.25f, 0.7f), new Color(0.85f, 0.95f, 1f, 0.28f));
            }
        }

        // ---- Giants -------------------------------------------------------------------------

        void TickGiants(Vector3 c, float w, float h, Palette.PoolColors pool)
        {
            float dt = Time.deltaTime;
            _giantTimer -= dt;
            int cap = 1 + Mathf.Min(Tier, 2);
            if (_giantTimer <= 0f && _giants.Count < cap)
            {
                _giantTimer = Random.Range(8f, 16f);
                SpawnGiant(c, w, h);
            }

            // Far below: darker than the grid and barely there, so they never read as something you can touch.
            Color tint = Color.Lerp(pool.Deep, pool.Shallow, 0.55f);
            for (int i = _giants.Count - 1; i >= 0; i--)
            {
                var g = _giants[i];
                g.Pos += g.Velocity * dt;
                Vector2 shown = g.Pos + (Vector2)c * (1f - g.Parallax);
                g.T.position = new Vector3(shown.x, shown.y, 25f);
                g.T.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-g.Velocity.y, -g.Velocity.x) * Mathf.Rad2Deg);
                float edge = Mathf.Max(Mathf.Abs(shown.x - c.x) / (w * 1.9f), Mathf.Abs(shown.y - c.y) / (h * 1.9f));
                g.Alpha = Mathf.MoveTowards(g.Alpha, edge < 1f ? 1f : 0f, dt * 0.4f);
                g.P.Tint(new Color(tint.r, tint.g, tint.b, 0.2f * g.Alpha));
                g.P.Wave(g.Wave);
                if (edge > 2.6f)
                {
                    Destroy(g.T.gameObject);
                    _giants.RemoveAt(i);
                }
            }
        }

        void SpawnGiant(Vector3 c, float w, float h)
        {
            Mesh mesh;
            float size, speed, wave;
            float roll = Random.value;
            switch (Tier)
            {
                case 0: mesh = Silhouettes.Cell(); size = Random.Range(5f, 9f); speed = 1.6f; wave = 0.05f; break;
                case 1:
                    if (roll < 0.5f) { mesh = Silhouettes.Jelly(); size = Random.Range(6f, 10f); speed = 1.2f; wave = 0.12f; }
                    else { mesh = Silhouettes.Cell(); size = Random.Range(8f, 12f); speed = 1.8f; wave = 0.05f; }
                    break;
                case 2:
                    if (roll < 0.6f) { mesh = Silhouettes.Fish(); size = Random.Range(10f, 16f); speed = 4f; wave = 0.1f; }
                    else { mesh = Silhouettes.Jelly(); size = Random.Range(9f, 13f); speed = 1.2f; wave = 0.12f; }
                    break;
                default:
                    if (roll < 0.3f) { mesh = Silhouettes.Leviathan(); size = Random.Range(14f, 20f); speed = 3.5f; wave = 0.06f; }
                    else { mesh = Silhouettes.Fish(); size = Random.Range(14f, 22f); speed = 4.5f; wave = 0.1f; }
                    break;
            }
            var (go, paint) = Sculpt.Make("Giant", transform, mesh, Materials.Cell, new Color(1f, 1f, 1f, 0f));
            paint.Wobble(0.01f);
            go.transform.localScale = Vector3.one * size * Scale * 2.4f;

            float parallax = Random.Range(0.35f, 0.6f);
            Vector2 dir = Random.insideUnitCircle.normalized;
            if (Mathf.Abs(dir.x) < 0.4f) dir.x = Mathf.Sign(dir.x + 0.001f) * 0.4f;
            dir.Normalize();
            // Start beyond the edge we're swimming away from, so it crosses the whole view.
            Vector2 start = (Vector2)c - dir * Mathf.Max(w, h) * 1.8f + new Vector2(-dir.y, dir.x) * Random.Range(-h, h) * 0.6f;
            var g = new Giant
            {
                T = go.transform, P = paint, Velocity = dir * speed * Scale, Parallax = parallax, Wave = wave,
                Pos = start - (Vector2)c * (1f - parallax),
            };
            _giants.Add(g);
        }

        void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }

    /// <summary>Flat, single-colour outlines of the larger life that lives deeper than you can yet go. They face -x.</summary>
    public static class Silhouettes
    {
        public static Mesh Cell() => Mesh2D.Cached("sil-cell", () =>
        {
            var m = new ShapeBatch();
            m.Facets(Mesh2D.Ellipse(0.5f, 0.32f, 16), Vector2.zero, 0.85f, 1f, 0.5f);
            m.Facets(Mesh2D.Taper(0.6f, 0.04f, 0.005f), new Vector2(0.75f, 0f), 1f, 1f, 0f);
            return m.ToDriftingMesh("SilCell");
        });

        public static Mesh Jelly() => Mesh2D.Cached("sil-jelly", () =>
        {
            var m = new ShapeBatch();
            m.Facets(Mesh2D.Ellipse(0.32f, 0.32f, 14), Vector2.zero, 0.85f, 1f, 0.5f);
            for (int i = 0; i < 6; i++)
            {
                float y = (i - 2.5f) * 0.06f;
                var thread = Mesh2D.Taper(0.9f, 0.012f, 0.003f);
                for (int k = 0; k < thread.Length; k++) thread[k] += new Vector2(0.1f, y);
                m.Facets(thread, new Vector2(0.4f, y), 1f, 1f, 0f);
            }
            return m.ToDriftingMesh("SilJelly");
        });

        public static Mesh Fish() => Mesh2D.Cached("sil-fish", () =>
        {
            var m = new ShapeBatch();
            // Body from nose (-x) to tail stalk (+x), then a forked tail and two pectoral fins.
            var body = new[] { new Vector2(-0.5f, 0f), new Vector2(-0.35f, 0.12f), new Vector2(0f, 0.15f), new Vector2(0.3f, 0.07f), new Vector2(0.38f, 0.02f), new Vector2(0.38f, -0.02f), new Vector2(0.3f, -0.07f), new Vector2(0f, -0.15f), new Vector2(-0.35f, -0.12f) };
            m.Facets(body, new Vector2(-0.05f, 0f), 0.85f, 1f, 0.3f);
            m.Facets(new[] { new Vector2(0.36f, 0f), new Vector2(0.55f, 0.16f), new Vector2(0.48f, 0f), new Vector2(0.55f, -0.16f) }, new Vector2(0.47f, 0f), 1f, 1f, 0f);
            m.Facets(new[] { new Vector2(-0.18f, 0.12f), new Vector2(-0.02f, 0.3f), new Vector2(0.02f, 0.13f) }, new Vector2(-0.06f, 0.18f), 1f, 1f, 0f);
            m.Facets(new[] { new Vector2(-0.18f, -0.12f), new Vector2(0.02f, -0.13f), new Vector2(-0.02f, -0.3f) }, new Vector2(-0.06f, -0.18f), 1f, 1f, 0f);
            return m.ToDriftingMesh("SilFish");
        });

        public static Mesh Leviathan() => Mesh2D.Cached("sil-leviathan", () =>
        {
            var m = new ShapeBatch();
            var body = new List<Vector2>();
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f;
                body.Add(new Vector2(-0.5f + t, Mathf.Sin(Mathf.Pow(t, 0.7f) * Mathf.PI) * 0.09f + 0.005f));
            }
            for (int i = 12; i >= 0; i--)
            {
                float t = i / 12f;
                body.Add(new Vector2(-0.5f + t, -Mathf.Sin(Mathf.Pow(t, 0.7f) * Mathf.PI) * 0.09f - 0.005f));
            }
            m.Facets(body, new Vector2(-0.15f, 0f), 0.85f, 1f, 0.2f);
            m.Facets(new[] { new Vector2(0.48f, 0f), new Vector2(0.58f, 0.1f), new Vector2(0.54f, 0f), new Vector2(0.58f, -0.1f) }, new Vector2(0.54f, 0f), 1f, 1f, 0f);
            m.Facets(new[] { new Vector2(-0.25f, 0.08f), new Vector2(-0.1f, 0.24f), new Vector2(-0.08f, 0.08f) }, new Vector2(-0.14f, 0.13f), 1f, 1f, 0f);
            m.Facets(new[] { new Vector2(-0.25f, -0.08f), new Vector2(-0.08f, -0.08f), new Vector2(-0.1f, -0.24f) }, new Vector2(-0.14f, -0.13f), 1f, 1f, 0f);
            return m.ToDriftingMesh("SilLeviathan");
        });

    }
}
