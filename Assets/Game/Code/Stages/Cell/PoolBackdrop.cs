using UnityEngine;

namespace LongMemory
{
    /// <summary>The pool's field, plus sparse parallax particulate so that movement reads clearly.</summary>
    public sealed class PoolBackdrop : MonoBehaviour
    {
        const int MoteCount = 36;
        static readonly int Deep = Shader.PropertyToID("_Deep");
        static readonly int Shallow = Shader.PropertyToID("_Shallow");
        static readonly int Caustic = Shader.PropertyToID("_Caustic");

        struct Mote { public Transform T; public Vector2 Pos; public float Depth; }

        GameContext _ctx;
        Material _material;
        Transform _quad;
        Mote[] _motes;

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

            _motes = new Mote[MoteCount];
            for (int i = 0; i < MoteCount; i++)
            {
                var (m, paint) = Sculpt.Make("Mote", transform, Mesh2D.Gem(4), Materials.Cell, new Color(0.6f, 0.8f, 0.85f, Random.Range(0.1f, 0.3f)));
                paint.Wobble(0f);
                m.transform.localScale = Vector3.one * Random.Range(0.03f, 0.1f);
                _motes[i] = new Mote { T = m.transform, Pos = Random.insideUnitCircle * 30f, Depth = Random.Range(0.3f, 0.8f) };
            }
        }

        public void Tick(Camera cam)
        {
            var pool = _ctx.Visuals.CurrentPool();
            _material.SetColor(Deep, pool.Deep);
            _material.SetColor(Shallow, pool.Shallow);
            _material.SetColor(Caustic, pool.Caustic);

            Vector3 c = cam.transform.position;
            float h = cam.orthographicSize;
            float w = h * cam.aspect;
            _quad.position = new Vector3(c.x, c.y, 30f);
            _quad.localScale = new Vector3(w * 2.6f, h * 2.6f, 1f);

            Vector2 extent = new Vector2(w + 2f, h + 2f);
            float time = Time.time;
            for (int i = 0; i < _motes.Length; i++)
            {
                ref var m = ref _motes[i];
                // Parallax: deeper motes move less with the camera, wrapped inside the view.
                Vector2 view = m.Pos - (Vector2)c * m.Depth + new Vector2(Mathf.Sin(time * 0.2f + i), Mathf.Cos(time * 0.15f + i * 2f)) * 0.5f;
                view.x = Mathf.Repeat(view.x + extent.x, extent.x * 2f) - extent.x;
                view.y = Mathf.Repeat(view.y + extent.y, extent.y * 2f) - extent.y;
                m.T.position = new Vector3(c.x + view.x, c.y + view.y, 20f);
            }
        }

        void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
