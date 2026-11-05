using UnityEngine;

namespace Gloop
{
    public enum FoodKind { Plant, Meat }

    /// <summary>A drifting morsel. Gets pulled towards hungry mouths at close range.</summary>
    public sealed class Food : MonoBehaviour
    {
        public FoodKind Kind { get; private set; }
        public Vector2 Position => transform.position;
        Vector2 _drift;
        float _phase;

        public static Food Spawn(Transform parent, FoodKind kind, Vector2 pos, float scale)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 1f);
            go.transform.localScale = Vector3.one * scale * Random.Range(0.8f, 1.2f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            var f = go.AddComponent<Food>();
            f.Kind = kind;
            f._phase = Random.value * 10f;
            f._drift = Random.insideUnitCircle * 0.3f;
            f.BuildView();
            go.AddComponent<PopIn>();
            return f;
        }

        void BuildView()
        {
            Color c = Kind == FoodKind.Plant ? Palette.PlantFood : Palette.MeatFood;
            int lobes = Kind == FoodKind.Plant ? 3 : 2;
            for (int i = 0; i < lobes; i++)
            {
                float a = i / (float)lobes * Mathf.PI * 2f;
                var (go, p) = Sculpt.Make("Lobe", transform, Mesh2D.SoftCircle(), Materials.Blob, Color.Lerp(c, Color.white, i * 0.1f));
                go.At(new Vector3(Mathf.Cos(a) * 0.14f, Mathf.Sin(a) * 0.14f, 0f), Vector3.one * (0.24f - i * 0.02f));
                p.Wobble(0.015f);
            }
            var (halo, hp) = Sculpt.Make("Halo", transform, Mesh2D.GlowCircle(), Materials.Blob, new Color(c.r, c.g, c.b, 0.3f));
            halo.At(new Vector3(0f, 0f, 0.1f), Vector3.one * 0.7f);
            hp.Wobble(0f);
        }

        public void Tick(float dt, Organism attractor)
        {
            Vector2 p = transform.position;
            p += (_drift + new Vector2(Mathf.Sin(Time.time + _phase), Mathf.Cos(Time.time * 0.8f + _phase)) * 0.12f) * dt;
            if (attractor != null)
            {
                Vector2 to = attractor.Position - p;
                float range = attractor.Radius * 2.6f;
                if (to.sqrMagnitude < range * range)
                    p += to.normalized * (1f - to.magnitude / range) * 14f * dt;
            }
            transform.position = new Vector3(p.x, p.y, 1f);
            transform.Rotate(0f, 0f, dt * 25f);
        }
    }

    /// <summary>The puff left behind by a venomous dash. Hurts everyone but its owner.</summary>
    public sealed class ToxinCloud : MonoBehaviour
    {
        const float Life = 3.5f;
        public Organism Owner { get; private set; }
        public float Dps { get; private set; }
        public float CloudRadius { get; private set; }
        float _age;
        Paint _paint;

        public bool Expired => _age >= Life;

        public static ToxinCloud Spawn(Transform parent, Organism owner, Vector2 pos, float dps)
        {
            var (go, paint) = Sculpt.Make("ToxinCloud", parent, Mesh2D.GlowCircle(), Materials.Blob, new Color(0.65f, 1f, 0.2f, 0.5f));
            go.transform.position = new Vector3(pos.x, pos.y, 0.5f);
            var c = go.AddComponent<ToxinCloud>();
            c.Owner = owner;
            c.Dps = dps;
            c.CloudRadius = owner.Radius * 2f;
            c._paint = paint;
            return c;
        }

        void Update()
        {
            _age += Time.deltaTime;
            float n = _age / Life;
            transform.localScale = Vector3.one * CloudRadius * Ease.OutCubic(n * 4f) * (1f + Mathf.Sin(Time.time * 4f) * 0.05f);
            _paint.Tint(new Color(0.65f, 1f, 0.2f, 0.5f * (1f - n)));
        }
    }
}
