using Groundwork.Motion;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>Plant matter needs a filter, meat needs a jaw; minerals and lumen are fine enough for any mouth.</summary>
    public enum FoodKind { Plant, Meat, Mineral, Lumen }

    /// <summary>A drifting morsel. Gets pulled towards hungry mouths at close range; lumen motes dart away.</summary>
    public sealed class Food : MonoBehaviour
    {
        static float LumenShyness => PoolSettings.Instance.LumenShyness;

        public FoodKind Kind { get; private set; }
        /// <summary>For meat: whose body this was. Eating it can teach your line their parts.</summary>
        public Species Source { get; private set; }
        public Vector2 Position => transform.position;
        public Nutrient Nutrient => ToNutrient(Kind);

        Vector2 _drift;
        float _phase, _scale;
        Paint _paint;

        /// <summary>Locked in ice: nothing can eat it until a scorch, a vent or a dash frees it.</summary>
        public bool Frozen => _ice != null;

        GameObject _ice;
        float _thawCheck;

        public void Freeze()
        {
            if (Frozen) return;
            var (go, _) = Sculpt.Make("Ice", transform, Mesh2D.Gem(6), Materials.Cell, new Color(0.78f, 0.9f, 1f, 0.55f));
            go.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            go.transform.localScale = Vector3.one * 0.5f;
            _ice = go;
        }

        public void Thaw(PoolWorld world)
        {
            if (!Frozen) return;
            Destroy(_ice);
            _ice = null;
            world.Bursts.Emit(Position, 5, new Color(0.8f, 0.92f, 1f), 2.5f * _scale, 0.1f * _scale, 0.35f);
        }

        /// <summary>Ice drifts slowly and checks now and then for warmth: the planet scorching, or a vent nearby.</summary>
        void TickFrozen(float dt, PoolWorld world, Vector2 p)
        {
            p += world.FlowAt(p) * 0.3f * dt;
            transform.position = new Vector3(p.x, p.y, 1f);
            _thawCheck -= dt;
            if (_thawCheck > 0f) return;
            _thawCheck = Random.Range(0.4f, 0.8f);
            if (world.Session.Climate.Scorch > 0.5f || world.IsWarm(p)) Thaw(world);
        }

        public static Food Spawn(Transform parent, FoodKind kind, Vector2 pos, float scale, Species source = null)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 1f);
            go.transform.localScale = Vector3.one * scale * Random.Range(0.8f, 1.2f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            var f = go.AddComponent<Food>();
            f.Kind = kind;
            f.Source = source;
            f._scale = scale;
            f._phase = Random.value * 10f;
            f._drift = Random.insideUnitCircle * 0.3f;
            f.BuildView();
            go.AddComponent<PopIn>();
            return f;
        }

        public static Nutrient ToNutrient(FoodKind kind)
        {
            switch (kind)
            {
                case FoodKind.Plant: return Nutrient.Sugar;
                case FoodKind.Meat: return Nutrient.Protein;
                case FoodKind.Mineral: return Nutrient.Mineral;
                default: return Nutrient.Lumen;
            }
        }

        public static bool CanBeEatenBy(FoodKind kind, Traits t)
        {
            switch (kind)
            {
                case FoodKind.Plant: return t.EatsPlants;
                case FoodKind.Meat: return t.EatsMeat;
                default: return t.EatsPlants || t.EatsMeat;
            }
        }

        void BuildView()
        {
            Color c = Palette.ForNutrient(Nutrient);
            switch (Kind)
            {
                case FoodKind.Mineral:
                {
                    // A sharp grain of grit.
                    var (go, p) = Sculpt.Make("Grit", transform, Mesh2D.Gem(3), Materials.Cell, c);
                    go.transform.localScale = new Vector3(0.24f, 0.15f, 1f);
                    p.Wobble(0f);
                    _paint = p;
                    break;
                }
                case FoodKind.Lumen:
                {
                    var (halo, hp) = Sculpt.Make("Halo", transform, Mesh2D.Glow(), Materials.Cell, new Color(c.r, c.g, c.b, 0.35f));
                    halo.transform.localScale = Vector3.one * 0.55f;
                    hp.Wobble(0f);
                    var (go, p) = Sculpt.Make("Mote", transform, Mesh2D.Gem(6), Materials.Cell, c);
                    go.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                    go.transform.localScale = Vector3.one * 0.15f;
                    p.Wobble(0f);
                    _paint = p;
                    break;
                }
                default:
                {
                    var (go, p) = Sculpt.Make("Stone", transform, Mesh2D.Gem(Kind == FoodKind.Plant ? 5 : 4), Materials.Cell, c);
                    go.transform.localScale = Vector3.one * 0.22f;
                    p.Wobble(0f);
                    _paint = p;
                    break;
                }
            }
        }

        public void Tick(float dt, PoolWorld world)
        {
            Vector2 p = transform.position;
            if (Frozen) { TickFrozen(dt, world, p); return; }
            p += (_drift + new Vector2(Mathf.Sin(Time.time + _phase), Mathf.Cos(Time.time * 0.8f + _phase)) * 0.12f) * _scale * dt;
            p += world.FlowAt(p) * 0.8f * dt;

            var player = world.Player;
            if (player != null && CanBeEatenBy(Kind, player.Traits))
            {
                Vector2 to = player.Position - p;
                float range = player.Radius * 2.6f;
                bool shy = Kind == FoodKind.Lumen && to.sqrMagnitude > player.Radius * player.Radius * 2.2f;
                if (!shy && to.sqrMagnitude < range * range)
                    p += to.normalized * (1f - to.magnitude / range) * 14f * world.Scale * dt;
            }

            if (Kind == FoodKind.Lumen)
            {
                // Plankton: they flit away from anything big, so they're caught with a dash or by cornering them.
                var threat = world.NearestOrganism(p, LumenShyness * world.Scale * 1.6f);
                if (threat != null)
                {
                    Vector2 away = p - threat.Position;
                    float d = Mathf.Max(0.01f, away.magnitude);
                    float reach = LumenShyness * world.Scale + threat.Radius;
                    if (d < reach) p += away / d * (1f - d / reach) * 7f * world.Scale * dt;
                }
                _paint.Glow(Palette.LumenFood * (0.5f + 0.4f * Mathf.Sin(Time.time * 4f + _phase)));
            }

            transform.position = new Vector3(p.x, p.y, 1f);
            transform.Rotate(0f, 0f, dt * 25f);
        }
    }

    /// <summary>The puff left behind by a venomous dash. Hurts everyone but its owner.</summary>
    public sealed class ToxinCloud : MonoBehaviour
    {
        static float Life => PoolSettings.Instance.ToxinLife;
        public Organism Owner { get; private set; }
        public float Dps { get; private set; }
        public float CloudRadius { get; private set; }
        float _age;
        Paint _paint;

        public bool Expired => _age >= Life;

        public static ToxinCloud Spawn(Transform parent, Organism owner, Vector2 pos, float dps)
        {
            var (go, paint) = Sculpt.Make("ToxinCloud", parent, Mesh2D.Glow(), Materials.Cell, new Color(0.65f, 1f, 0.2f, 0.5f));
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
