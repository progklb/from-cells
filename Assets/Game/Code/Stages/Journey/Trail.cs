using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// Where the lineage has been: a breadcrumb of positions, each in the colour of the form that made it.
    /// At the end of the journey it is drawn across the ground as one glowing line.
    /// </summary>
    public sealed class Trail
    {
        readonly List<Vector3> _points = new List<Vector3>();
        readonly List<Color> _colours = new List<Color>();
        Mesh _mesh;

        public int Count => _points.Count;

        /// <summary>Adds a point if it is far enough from the last one.</summary>
        public void Record(Vector3 at, float step, Color colour)
        {
            if (_points.Count > 0 && (at - _points[_points.Count - 1]).sqrMagnitude < step * step) return;
            _points.Add(at);
            _colours.Add(colour);
        }

        /// <summary>The middle of everywhere the lineage has been.</summary>
        public Vector3 Centre
        {
            get
            {
                if (_points.Count == 0) return Vector3.zero;
                var b = new Bounds(_points[0], Vector3.zero);
                foreach (var p in _points) b.Encapsulate(p);
                return b.center;
            }
        }

        /// <summary>Builds the line as a flat ribbon over the first share of the trail.</summary>
        public Mesh Draw(float width, float lift, float share)
        {
            if (_mesh == null) _mesh = new Mesh { name = "Trail", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            _mesh.Clear();
            int n = Mathf.Clamp(Mathf.CeilToInt(_points.Count * Mathf.Clamp01(share)), 0, _points.Count);
            if (n < 2) return _mesh;
            var verts = new List<Vector3>(n * 2);
            var colours = new List<Color>(n * 2);
            var tris = new List<int>(n * 6);
            for (int i = 0; i < n; i++)
            {
                var a = _points[Mathf.Max(0, i - 1)];
                var b = _points[Mathf.Min(n - 1, i + 1)];
                var dir = b - a;
                dir.y = 0f;
                var side = Vector3.Cross(Vector3.up, dir.sqrMagnitude > 0f ? dir.normalized : Vector3.forward) * width * 0.5f;
                var p = _points[i] + Vector3.up * lift;
                verts.Add(p - side);
                verts.Add(p + side);
                var c = _colours[i];
                c.a = 1f;
                colours.Add(c);
                colours.Add(c);
                if (i == 0) continue;
                int k = i * 2;
                tris.Add(k - 2); tris.Add(k); tris.Add(k - 1);
                tris.Add(k - 1); tris.Add(k); tris.Add(k + 1);
            }
            _mesh.SetVertices(verts);
            _mesh.SetColors(colours);
            _mesh.SetTriangles(tris, 0);
            _mesh.RecalculateBounds();
            return _mesh;
        }

        public void Dispose()
        {
            if (_mesh != null) Object.Destroy(_mesh);
        }
    }
}
