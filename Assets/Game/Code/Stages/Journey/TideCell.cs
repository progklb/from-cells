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

        CellBody _cell;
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
            c.Layer();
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

        public float Stance => Lie;
        public float PickHeight => 0f;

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
            var outward = new Vector3(at.x, 0f, at.z);
            var normal = side == 0 || outward.sqrMagnitude < 0.0001f ? Vector3.up : outward.normalized;
            return (at, normal);
        }

        Vector2 ToCell(Vector3 local) => new Vector2(local.z, -local.x) / _scale;

        Vector3 FromCell(Vector2 p) => new Vector3(-p.y, 0f, p.x) * _scale;
    }
}
