using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// The player as a cell, for the first sizes of the tide: the pool's own flat cell body, membrane, nucleus,
    /// cilia and all, laid on its back on the floor of the pool and scaled to one body length. The same genome
    /// draws it as drew the cells of the pool, so the first creature of the tide looks like the first creature
    /// of the game.
    /// </summary>
    public sealed class TideCell : MonoBehaviour, ITideBody
    {
        /// <summary>How far above the floor the cell lies, in body lengths.</summary>
        const float Lie = 0.03f;
        /// <summary>The body's thickness at its rim and at its middle, in body lengths: a thin lens, not a sheet.</summary>
        const float RimHeight = 0.045f, Crown = 0.13f;
        const int RimSteps = 36;

        CellBody _cell;
        Mesh _bodyMesh;
        Genome _genome;
        float _scale;

        public static TideCell Create(Transform parent, Genome genome)
        {
            var go = new GameObject("TideCell");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<TideCell>();
            c._genome = genome;

            // The cell is drawn in its own XY plane, facing +X. Lay it flat: +X forward, +Y to the left, and
            // its layers (-Z is nearer the viewer) stacked upwards.
            var flat = new GameObject("Flat").transform;
            flat.SetParent(go.transform, false);
            flat.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.left);
            c._scale = 0.5f / Mathf.Pow(Mathf.Max(0.1f, genome.Length), 0.75f);
            flat.localScale = Vector3.one * c._scale;
            c._cell = CellBody.Create(flat, genome, false);
            // The drawn cell lies on top of a solid body, so it has some thickness seen from the side.
            flat.localPosition = Vector3.up * (Crown + 0.005f);
            c.Layer();
            c.BuildBody();
            return c;
        }

        /// <summary>
        /// The cell's pieces are transparent and drawn in order, so lying flat they must be told which is on
        /// top: anything with a lower Z in the cell's plane draws later.
        /// </summary>
        void Layer()
        {
            foreach (var r in _cell.GetComponentsInChildren<Renderer>(true))
            {
                float z = _cell.transform.InverseTransformPoint(r.transform.position).z;
                r.sortingOrder = Mathf.RoundToInt(-z * 1000f);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }


        /// <summary>
        /// The solid lens under the drawn cell: its own outline, a little inside the membrane so the wobbling
        /// rim still covers it, rising from a low edge to a gentle crown. Flat-shaded, in a darker shade of the
        /// body's colour, so the membrane reads as the skin over it.
        /// </summary>
        void BuildBody()
        {
            var verts = new System.Collections.Generic.List<Vector3>();
            var rim = new Vector3[RimSteps];
            var mid = new Vector3[RimSteps];
            for (int i = 0; i < RimSteps; i++)
            {
                float a = -1f + 2f * i / RimSteps;
                var p = FromCell(_cell.RimPoint(Mathf.Abs(a), a < 0f ? -1f : 1f)) * 0.94f;
                rim[i] = p;
                mid[i] = p * 0.6f;
            }
            var bottom = new Vector3[RimSteps];
            for (int i = 0; i < RimSteps; i++)
            {
                bottom[i] = rim[i] * 0.97f;
                rim[i].y = RimHeight;
                mid[i].y = Crown * 0.85f;
            }
            var top = Vector3.up * Crown;
            void Tri(Vector3 x, Vector3 y, Vector3 z) { verts.Add(x); verts.Add(y); verts.Add(z); }
            for (int i = 0; i < RimSteps; i++)
            {
                int j = (i + 1) % RimSteps;
                // The side wall, the shoulder and the crown.
                Tri(bottom[i], rim[i], rim[j]); Tri(bottom[i], rim[j], bottom[j]);
                Tri(rim[i], mid[i], mid[j]); Tri(rim[i], mid[j], rim[j]);
                Tri(mid[i], top, mid[j]);
            }
            var tris = new int[verts.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            var mesh = new Mesh { name = "CellBody" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            // Wind every face outward, whichever way the outline runs.
            var n = mesh.vertices;
            for (int t = 0; t < tris.Length; t += 3)
            {
                var c = (n[t] + n[t + 1] + n[t + 2]) / 3f;
                var normal = Vector3.Cross(n[t + 1] - n[t], n[t + 2] - n[t]);
                var outward = new Vector3(c.x, c.y + 0.02f, c.z);
                if (Vector3.Dot(normal, outward) < 0f) (tris[t + 1], tris[t + 2]) = (tris[t + 2], tris[t + 1]);
            }
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _bodyMesh = mesh;
            Sculpt.Make("Body", transform, mesh, Materials.Creature, Palette.Darken(_genome.Primary, 0.72f));
        }

        void OnDestroy()
        {
            if (_bodyMesh != null) Destroy(_bodyMesh);
        }

        public float Stance => Lie;
        public float PickHeight => Crown;

        public void Punch(float amount) => _cell.Jelly.Punch(amount * 0.35f);

        public void Flash(float amount)
        {
            if (amount > 0.5f) _cell.Flash();
        }

        public void Snap() => _cell.Snap();

        public void Animate(float dt, float pace)
        {
            // The tide turns the body about the vertical; seen from above, that is the cell's own heading.
            _cell.Animate(dt, Mathf.Clamp01(pace), Vector2.zero, -transform.eulerAngles.y);
        }

        float Rx => Mathf.Pow(_genome.Length, 0.75f);
        float Ry => Mathf.Pow(_genome.Length, -0.25f);

        public float HalfWidth(float along) => Mathf.Abs(_cell.RimPoint(along, 1f).y) * _scale;

        public (float along, float lift, int side) Locate(Vector3 local)
        {
            var p = ToCell(local);
            float along = _cell.AlongFromPoint(p, out float side);
            float girth = _genome.GirthAt(along);
            float lift = Mathf.Abs(p.y) < Ry * girth * 0.45f ? 1f : 0f;
            return (along, lift, side > 0f ? 1 : -1);
        }

        public (Vector3 at, Vector3 normal) Surface(float along, float lift, int side)
        {
            // Paired genes sit on the rim; single ones on the body's axis, as the cell places them.
            Vector2 p = side == 0 ? new Vector2(Mathf.Cos(along * Mathf.PI) * Rx, 0f) : _cell.RimPoint(along, side);
            var at = FromCell(p);
            at.y = Crown;
            var outward = new Vector3(at.x, 0f, at.z);
            var normal = side == 0 || outward.sqrMagnitude < 0.0001f ? Vector3.up : outward.normalized;
            return (at, normal);
        }

        Vector2 ToCell(Vector3 local) => new Vector2(local.z, -local.x) / _scale;

        Vector3 FromCell(Vector2 p) => new Vector3(-p.y, 0f, p.x) * _scale;
    }
}
