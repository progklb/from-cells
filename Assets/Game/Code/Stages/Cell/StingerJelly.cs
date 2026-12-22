using System.Collections.Generic;
using UnityEngine;
using Core;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace LongMemory
{
    /// <summary>
    /// A drifting bell that trails stinging threads. Not a species with a memory, just a hazard with
    /// a pulse: it rows slowly through the deeper pool, and anything that brushes its threads is stung.
    /// Killing one spills lumen.
    /// </summary>
    public sealed class StingerJelly : MonoBehaviour
    {
        const int Threads = 7;
        static float StingCooldown => PoolSettings.Instance.StingCooldown;
        static float BaseSting => PoolSettings.Instance.BaseSting;

        readonly Dictionary<Organism, float> _stung = new Dictionary<Organism, float>();
        readonly List<Paint> _threads = new List<Paint>();
        Transform _bell;
        Paint _bellPaint, _glow;
        Vector2 _velocity, _heading;
        float _scale, _pulse, _turn, _hurt;

        public Vector2 Position => transform.position;
        public float Radius { get; private set; }
        public float Vigor { get; private set; }
        public bool KilledByPlayer { get; private set; }
        public float StingDamage => BaseSting;
        public Vector2 Heading => _heading;

        public static StingerJelly Spawn(Transform parent, Vector2 at, float scale, Color planetTint)
        {
            var go = new GameObject("StingerJelly");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(at.x, at.y, -0.6f);
            var j = go.AddComponent<StingerJelly>();
            j._scale = scale;
            j.Radius = Random.Range(1.5f, 2.3f) * scale;
            j.Vigor = 40f;
            float a = Random.Range(0f, Mathf.PI * 2f);
            j._heading = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            j._pulse = Random.value * 3f;
            j.Build(Color.Lerp(new Color(0.72f, 0.6f, 0.95f), planetTint, 0.2f));
            go.AddComponent<PopIn>();
            return j;
        }

        void Build(Color tint)
        {
            for (int i = 0; i < Threads; i++)
            {
                var (t, p) = Sculpt.Make("Thread", transform, CellPartMeshes.Taper("thread", 1f, 0.03f, 0.006f), Materials.Cell, new Color(tint.r, tint.g, tint.b, 0.55f));
                t.transform.localPosition = new Vector3(0f, 0f, 0.02f);
                t.transform.localScale = new Vector3(Radius * Random.Range(1.8f, 2.6f), Radius * 0.9f, 1f);
                p.Wave(0.12f);
                _threads.Add(p);
            }
            _bell = new GameObject("Bell").transform;
            _bell.SetParent(transform, false);
            _bell.localScale = Vector3.one * Radius;
            var mesh = Mesh2D.Cached("bell", () =>
            {
                var outline = Mesh2D.Ellipse(1f, 1f, 14);
                return new ShapeBatch().Facets(outline, new Vector2(-0.15f, 0.1f), 0.7f, 1f).Stroke(outline, 0.04f, new Color(1f, 1f, 1f, 0.8f)).ToDriftingMesh("Bell");
            });
            var (_, bp) = Sculpt.Make("Bell", _bell, mesh, Materials.Cell, new Color(tint.r, tint.g, tint.b, 0.55f));
            bp.Wobble(0.03f);
            _bellPaint = bp;
            // The four radial gonads that make a jelly read as a jelly from above.
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f + 45f;
                var (g, gp) = Sculpt.Make("Gonad", _bell, Mesh2D.Gem(5), Materials.Cell, Color.Lerp(tint, Color.white, 0.4f));
                float r = ang * Mathf.Deg2Rad;
                g.transform.localPosition = new Vector3(Mathf.Cos(r) * 0.4f, Mathf.Sin(r) * 0.4f, -0.01f);
                g.transform.localScale = new Vector3(0.24f, 0.12f, 1f);
                g.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                gp.Wobble(0f);
                if (i == 0) _glow = gp;
            }
        }

        public void Tick(float dt, PoolWorld world)
        {
            // Rowing: a contraction every couple of seconds pushes the bell along its heading.
            _pulse += dt;
            float cycle = 2.4f;
            float phase = (_pulse % cycle) / cycle;
            if (phase < dt / cycle) _velocity += _heading * 2.6f * _scale;
            _velocity *= Mathf.Exp(-dt * 0.9f);

            _turn -= dt;
            if (_turn <= 0f)
            {
                _turn = Random.Range(3f, 7f);
                float a = Mathf.Atan2(_heading.y, _heading.x) + Random.Range(-0.9f, 0.9f);
                _heading = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            }

            Vector2 p = Position + (_velocity + world.FlowAt(Position)) * dt;
            transform.position = new Vector3(p.x, p.y, -0.6f);

            float squeeze = phase < 0.18f ? Mathf.Sin(phase / 0.18f * Mathf.PI) : 0f;
            _bell.localScale = new Vector3(Radius * (1f - squeeze * 0.18f), Radius * (1f - squeeze * 0.18f), 1f);
            // Threads trail opposite the direction of travel.
            Vector2 back = _velocity.sqrMagnitude > 0.01f ? -_velocity.normalized : -_heading;
            float baseAngle = Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg;
            for (int i = 0; i < _threads.Count; i++)
            {
                float spread = (i - (Threads - 1) * 0.5f) * 9f;
                var tr = transform.GetChild(i);
                tr.localRotation = Quaternion.Slerp(tr.localRotation, Quaternion.Euler(0f, 0f, baseAngle + spread), dt * 2f);
            }

            _hurt = Mathf.Max(0f, _hurt - dt * 4f);
            _bellPaint.Glow(new Color(0.25f, 0.2f, 0.4f) * (0.4f + squeeze) + new Color(1f, 0.85f, 0.85f) * _hurt * 0.6f);
            _glow.Glow(Palette.LumenFood * (0.3f + 0.4f * Mathf.Sin(_pulse * 3f)));

            var keys = new List<Organism>(_stung.Keys);
            foreach (var k in keys)
            {
                if (k == null) _stung.Remove(k);
                else _stung[k] -= dt;
            }
        }

        /// <summary>True when the organism is in the bell or threads and the jelly can sting it again.</summary>
        public bool Stings(Organism o)
        {
            if (_stung.TryGetValue(o, out float wait) && wait > 0f) return false;
            Vector2 d = o.Position - Position;
            float reach = Radius + o.Radius * 0.6f;
            bool inBell = d.sqrMagnitude < reach * reach;
            Vector2 back = _velocity.sqrMagnitude > 0.01f ? -_velocity.normalized : -_heading;
            float along = Vector2.Dot(d, back);
            float across = Mathf.Abs(d.x * -back.y + d.y * back.x);
            bool inThreads = along > 0f && along < Radius * 2.6f && across < Radius * 0.7f + o.Radius * 0.5f;
            if (!inBell && !inThreads) return false;
            _stung[o] = StingCooldown;
            return true;
        }

        public void TakeHit(float damage, bool byPlayer)
        {
            Vigor -= damage;
            _hurt = 1f;
            if (byPlayer) KilledByPlayer = true;
            _velocity += Random.insideUnitCircle * 1.5f * _scale;
        }
    }
}
