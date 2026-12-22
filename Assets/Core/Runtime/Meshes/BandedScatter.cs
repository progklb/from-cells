using System.Collections.Generic;
using UnityEngine;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace Core
{
    /// <summary>
    /// Scatters small decoration (pebbles, grains, tufts) around a moving focus at every scale at once, so a
    /// view that zooms from millimetres to hundreds of metres always has detail of a readable size. The
    /// scatter is split into bands, each a constant factor bigger than the last. Only the bands whose
    /// pieces would be a sensible size on screen exist; each is built lazily in square cells around the
    /// focus, one batched mesh per cell, and the same cell is always decorated the same way.
    /// </summary>
    public sealed class BandedScatter : MonoBehaviour
    {
        /// <summary>Fills one cell. size is the band's typical piece size; the batch is in world space.</summary>
        public delegate void Decorate(MeshBatch batch, System.Random rng, Vector3 cellMin, float cellSize, float size);

        /// <summary>The band's pieces exist while they are between these shares of the view height.</summary>
        public Vector2 VisibleShare = new Vector2(0.008f, 0.22f);
        /// <summary>Cell width, in band piece sizes.</summary>
        public float CellInPieces = 16f;
        /// <summary>Cells are kept within this many view heights of the focus.</summary>
        public float Reach = 2.6f;
        /// <summary>Cells built per frame at most, so a sudden zoom does not stall.</summary>
        public int BuildBudget = 10;
        /// <summary>Whether the pieces cast shadows.</summary>
        public bool CastShadows = true;

        readonly Dictionary<(int band, int x, int z), GameObject> _cells = new Dictionary<(int, int, int), GameObject>();
        readonly List<(int band, int x, int z)> _drop = new List<(int, int, int)>();
        Material _material;
        Decorate _decorate;
        float _smallest, _ratio;
        int _bands, _seed;
        bool _primed;

        public static BandedScatter Create(Transform parent, Material material, Decorate decorate, float smallest, float ratio, int bands, int seed)
        {
            var go = new GameObject("BandedScatter");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<BandedScatter>();
            s._material = material;
            s._decorate = decorate;
            s._smallest = smallest;
            s._ratio = ratio;
            s._bands = bands;
            s._seed = seed;
            return s;
        }

        public int CellCount => _cells.Count;

        /// <summary>The typical piece size of a band.</summary>
        public float BandSize(int band) => _smallest * Mathf.Pow(_ratio, band);

        /// <summary>Keeps the cells around the focus right for a view of the given half-height.</summary>
        public void Tick(Vector3 focus, float view)
        {
            float reach = view * Reach;
            _drop.Clear();
            foreach (var kv in _cells)
            {
                var key = kv.Key;
                float size = BandSize(key.band);
                float cell = size * CellInPieces;
                var centre = new Vector3((key.x + 0.5f) * cell, 0f, (key.z + 0.5f) * cell);
                bool keep = Active(size, view) && Mathf.Max(Mathf.Abs(centre.x - focus.x), Mathf.Abs(centre.z - focus.z)) < reach * 1.25f + cell;
                if (!keep) _drop.Add(key);
            }
            foreach (var key in _drop)
            {
                var go = _cells[key];
                _cells.Remove(key);
                if (go == null) continue;
                Destroy(go.GetComponent<MeshFilter>().sharedMesh);
                Destroy(go);
            }

            int budget = _primed ? BuildBudget : int.MaxValue;
            for (int b = 0; b < _bands && budget > 0; b++)
            {
                float size = BandSize(b);
                if (!Active(size, view)) continue;
                float cell = size * CellInPieces;
                int x0 = Mathf.FloorToInt((focus.x - reach) / cell), x1 = Mathf.FloorToInt((focus.x + reach) / cell);
                int z0 = Mathf.FloorToInt((focus.z - reach) / cell), z1 = Mathf.FloorToInt((focus.z + reach) / cell);
                for (int x = x0; x <= x1 && budget > 0; x++)
                for (int z = z0; z <= z1 && budget > 0; z++)
                {
                    var key = (b, x, z);
                    if (_cells.ContainsKey(key)) continue;
                    _cells[key] = Build(key, cell, size);
                    budget--;
                }
            }
            _primed = true;
        }

        bool Active(float size, float view) => size >= view * VisibleShare.x && size <= view * VisibleShare.y;

        GameObject Build((int band, int x, int z) key, float cell, float size)
        {
            int hash = unchecked(((_seed * 73856093) ^ (key.band * 19349663) ^ (key.x * 83492791) ^ (key.z * 50331653)));
            var rng = new System.Random(hash);
            var batch = new MeshBatch();
            _decorate(batch, rng, new Vector3(key.x * cell, 0f, key.z * cell), cell, size);

            var go = new GameObject($"Scatter{key.band}");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = batch.Build().ToMesh("Scatter");
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _material;
            r.shadowCastingMode = CastShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return go;
        }

        void OnDestroy()
        {
            foreach (var go in _cells.Values)
                if (go != null) Destroy(go.GetComponent<MeshFilter>().sharedMesh);
        }
    }
}
