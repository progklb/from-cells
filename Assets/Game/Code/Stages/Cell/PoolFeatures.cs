using System.Collections.Generic;
using Groundwork.Motion;
using UnityEngine;
using Core;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace LongMemory
{
    /// <summary>Something solid in the pool. Cells slide around it; a dash into it is a strike.</summary>
    public interface IObstacle
    {
        /// <summary>Pushes a circle out of the obstacle. Returns true if they touched, with the push direction.</summary>
        bool Resolve(ref Vector2 center, float radius, out Vector2 normal);
        bool Contains(Vector2 p, float pad);
        /// <summary>A dashing cell hit this. Returns true if anything came of it.</summary>
        bool Strike(Organism by, PoolWorld world);
    }

    /// <summary>Something that moves water.</summary>
    public interface IFlow
    {
        Vector2 FlowAt(Vector2 p);
    }

    /// <summary>A fixed part of the pool's layout, generated per chunk and removed when its chunk unloads.</summary>
    public abstract class PoolFeature : MonoBehaviour
    {
        protected PoolWorld World { get; private set; }
        /// <summary>The tier scale at which this feature was made. It keeps that size even after you grow.</summary>
        protected float Scale { get; private set; }
        protected System.Random Rng { get; private set; }
        protected Vector2 Center => transform.position;

        readonly List<Food> _crop = new List<Food>();
        float _regrow;

        public static T Create<T>(PoolWorld world, Vector2 at, float scale, System.Random rng) where T : PoolFeature
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(world.Root, false);
            go.transform.position = new Vector3(at.x, at.y, 2f);
            var f = go.AddComponent<T>();
            f.World = world;
            f.Scale = scale;
            f.Rng = rng;
            f.Build();
            world.Add(f);
            return f;
        }

        protected abstract void Build();

        public virtual void Tick(float dt) { }

        public void Retire()
        {
            World.Remove(this);
            Destroy(gameObject);
        }

        /// <summary>Keeps up to `cap` items of food growing nearby, one every `interval` seconds.</summary>
        protected void Cultivate(float dt, FoodKind kind, int cap, float interval, System.Func<Vector2> where)
        {
            _regrow -= dt;
            if (_regrow > 0f || !World.IsActive(Center)) return;
            _regrow = interval * Random.Range(0.7f, 1.3f);
            _crop.RemoveAll(f => f == null);
            if (_crop.Count >= cap) return;
            var food = World.SpawnFood(kind, where(), Scale);
            if (food != null) _crop.Add(food);
        }

        protected float Range(float a, float b) => Mathf.Lerp(a, b, (float)Rng.NextDouble());

        /// <summary>A deterministic unit direction, so a chunk looks the same each time it is generated.</summary>
        protected Vector2 Ring()
        {
            float a = Range(0f, Mathf.PI * 2f);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        protected (GameObject go, Paint paint) Piece(string name, Mesh mesh, Color tint, Vector2 local, float z, Vector3 scale, float degrees = 0f)
        {
            var (go, paint) = Sculpt.Make(name, transform, mesh, Materials.Cell, tint);
            go.transform.localPosition = new Vector3(local.x, local.y, z);
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
            paint.Wobble(0f);
            return (go, paint);
        }

        protected static Color Planet(PoolWorld w, Color c, float k = 0.18f) => Color.Lerp(c, w.Session.Planet.Tint, k);
    }

    /// <summary>A circle-based obstacle; shared by rocks and ice.</summary>
    public abstract class SolidFeature : PoolFeature, IObstacle
    {
        protected readonly List<(Vector2 c, float r)> Blockers = new List<(Vector2, float)>();

        Vector2 _boundCenter;
        float _boundRadius = -1f;
        int _boundCount;

        /// <summary>A circle around all the blockers, for a cheap first rejection.</summary>
        bool Near(Vector2 p, float pad)
        {
            if (_boundCount != Blockers.Count)
            {
                _boundCount = Blockers.Count;
                _boundCenter = Vector2.zero;
                foreach (var (c, _) in Blockers) _boundCenter += c;
                if (Blockers.Count > 0) _boundCenter /= Blockers.Count;
                _boundRadius = 0f;
                foreach (var (c, r) in Blockers) _boundRadius = Mathf.Max(_boundRadius, (c - _boundCenter).magnitude + r);
            }
            float reach = _boundRadius + pad;
            return (p - _boundCenter).sqrMagnitude < reach * reach;
        }

        public bool Resolve(ref Vector2 center, float radius, out Vector2 normal)
        {
            normal = Vector2.zero;
            if (!Near(center, radius)) return false;
            bool hit = false;
            foreach (var (c, r) in Blockers)
            {
                Vector2 d = center - c;
                float min = r + radius;
                float sq = d.sqrMagnitude;
                if (sq >= min * min) continue;
                float len = Mathf.Sqrt(sq);
                normal = len > 0.0001f ? d / len : Vector2.up;
                center = c + normal * min;
                hit = true;
            }
            return hit;
        }

        public bool Contains(Vector2 p, float pad)
        {
            if (!Near(p, pad)) return false;
            foreach (var (c, r) in Blockers)
                if ((p - c).sqrMagnitude < (r + pad) * (r + pad)) return true;
            return false;
        }

        public abstract bool Strike(Organism by, PoolWorld world);
    }

    /// <summary>Broken basalt. Solid; mineral grit settles around it, and a dash chips more loose.</summary>
    public sealed class RockCluster : SolidFeature
    {
        float _chipCooldown;

        protected override void Build()
        {
            int count = Rng.Next(2, 6);
            Color stone = Planet(World, new Color(0.24f, 0.26f, 0.31f), 0.12f);
            for (int i = 0; i < count; i++)
            {
                float r = Range(1.2f, 3.4f) * Scale;
                Vector2 at = i == 0 ? Vector2.zero : Ring() * Range(1.5f, 3.5f) * Scale;
                Blockers.Add((Center + at, r * 0.92f));
                var (_, p) = Piece("Boulder", Mesh2D.Gem(Rng.Next(5, 9)), Color.Lerp(stone, Palette.Stone, Range(0f, 0.25f)), at, -0.01f * i, new Vector3(r, r * Range(0.8f, 1.05f), 1f), Range(0f, 360f));
                // A paler cap on each boulder, as though lit from above.
                Piece("Cap", Mesh2D.Gem(6), Color.Lerp(stone, Palette.PaleStone, 0.2f), at + new Vector2(-0.18f, 0.2f) * r, -0.05f - 0.01f * i, new Vector3(r * 0.5f, r * 0.42f, 1f), Range(0f, 360f));
            }
            for (int i = 0; i < 3; i++) World.SpawnFood(FoodKind.Mineral, GritSpot(), Scale);
        }

        Vector2 GritSpot()
        {
            var (c, r) = Blockers[Rng.Next(Blockers.Count)];
            return c + Random.insideUnitCircle.normalized * (r + Range(0.4f, 1.6f) * Scale);
        }

        public override void Tick(float dt)
        {
            _chipCooldown -= dt;
            Cultivate(dt, FoodKind.Mineral, 3, 14f, GritSpot);
        }

        public override bool Strike(Organism by, PoolWorld world)
        {
            if (_chipCooldown > 0f) return false;
            _chipCooldown = 2.5f;
            Vector2 from = by.Position;
            world.Bursts.Emit(from, 10, Palette.Stone, 5f * Scale, 0.2f * Scale, 0.5f);
            for (int i = 0; i < 2; i++) world.SpawnFood(FoodKind.Mineral, from + Random.insideUnitCircle * by.Radius, Scale);
            if (by.IsPlayer) Sfx.Play(Sound.Thud, 0.8f, 0.7f);
            return true;
        }
    }

    /// <summary>Hexagonal ice. Solid until something dashes into it, then it shatters into minerals.</summary>
    public sealed class IceSpire : SolidFeature
    {
        readonly List<Paint> _shards = new List<Paint>();
        bool _broken;
        float _glint;
        Color _ice;

        protected override void Build()
        {
            int count = Rng.Next(3, 7);
            // Ice, salt or glass, by the pool; its glints and shards share the colour.
            Color ice = _ice = Planet(World, World.Session.Planet.Biome.Crystal, 0.1f);
            for (int i = 0; i < count; i++)
            {
                float len = Range(1.4f, 3.6f) * Scale;
                float width = len * Range(0.22f, 0.32f);
                float angle = Range(0f, 360f);
                Vector2 dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                Vector2 at = dir * len * 0.35f;
                var (_, p) = Piece("Crystal", CrystalMesh(), new Color(ice.r, ice.g, ice.b, 0.85f), at, -0.01f * i, new Vector3(len, width, 1f), angle);
                _shards.Add(p);
                Blockers.Add((Center + at, width * 1.1f));
                Blockers.Add((Center + at + dir * len * 0.3f, width * 0.8f));
            }
        }

        static Mesh CrystalMesh() => Mesh2D.Cached("crystal", () =>
        {
            var outline = new[] { new Vector2(-0.5f, 0f), new Vector2(-0.3f, 0.5f), new Vector2(0.3f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0.3f, -0.5f), new Vector2(-0.3f, -0.5f) };
            return new ShapeBatch().Facets(outline, new Vector2(-0.1f, 0.12f), 0.55f, 1.1f, 0f).Stroke(outline, 0.03f, new Color(1f, 1f, 1f, 0.9f), 0f).ToDriftingMesh("Crystal");
        });

        public override void Tick(float dt)
        {
            if (_broken) return;
            _glint -= dt;
            if (_glint > 0f) return;
            _glint = Random.Range(0.6f, 2.4f);
            var p = _shards[Random.Range(0, _shards.Count)];
            p.Glow(_ice * 0.6f);
            StartCoroutine(Fade(p));
        }

        System.Collections.IEnumerator Fade(Paint p)
        {
            for (float t = 1f; t > 0f; t -= Time.deltaTime * 2.5f)
            {
                p.Glow(_ice * (0.6f * t));
                yield return null;
            }
            p.Glow(Color.clear);
        }

        public override bool Strike(Organism by, PoolWorld world)
        {
            if (_broken) return false;
            _broken = true;
            world.Bursts.Emit(Center, 40, Color.Lerp(_ice, Color.white, 0.5f), 9f * Scale, 0.3f * Scale, 0.9f);
            int grit = 4 + Rng.Next(3);
            for (int i = 0; i < grit; i++) world.SpawnFood(FoodKind.Mineral, Center + Random.insideUnitCircle * 2.5f * Scale, Scale);
            if (by.IsPlayer)
            {
                Sfx.Play(Sound.Sparkle, 0.9f, 0.6f);
                Sfx.Play(Sound.Thud, 0.8f, 1.3f);
            }
            Retire();
            return true;
        }
    }

    /// <summary>Kelp: long fronds that sway, and grow sugar at their tips.</summary>
    public sealed class KelpStand : PoolFeature
    {
        readonly List<Vector2> _tips = new List<Vector2>();

        protected override void Build()
        {
            int strands = Rng.Next(3, 7);
            Color kelp = Planet(World, new Color(0.34f, 0.5f, 0.26f), 0.15f);
            float baseAngle = Range(0f, 360f);
            // The holdfast: a dark knot the fronds grow from.
            Piece("Holdfast", Mesh2D.Gem(7), Palette.Darken(kelp, 0.5f), Vector2.zero, -0.02f, Vector3.one * 0.7f * Scale);
            for (int i = 0; i < strands; i++)
            {
                float length = Range(4f, 9f) * Scale;
                float angle = baseAngle + Range(-50f, 50f);
                var (_, p) = Piece("Frond", FrondMesh(), Color.Lerp(kelp, Palette.Sage, Range(0f, 0.4f)), Vector2.zero, 0.01f * i, new Vector3(length, Scale * Range(2.6f, 3.4f), 1f), angle);
                p.Wave(0.08f);
                float rad = angle * Mathf.Deg2Rad;
                _tips.Add(new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * length * 0.85f);
            }
        }

        static Mesh FrondMesh() => Mesh2D.Cached("frond", () =>
        {
            var m = new ShapeBatch();
            m.Facets(Mesh2D.Taper(1f, 0.05f, 0.012f, 12), new Vector2(0.3f, 0f), 0.6f, 0.95f, 0.3f);
            // Leaf blades along the stem.
            for (int i = 1; i < 6; i++)
            {
                float x = i / 6f;
                float side = i % 2 == 0 ? 1f : -1f;
                var leaf = new[] { new Vector2(x - 0.04f, 0f), new Vector2(x + 0.05f, side * 0.16f), new Vector2(x + 0.12f, side * 0.02f) };
                m.Facets(leaf, new Vector2(x + 0.04f, side * 0.06f), 0.7f, 1f, 0.6f);
            }
            return m.ToDriftingMesh("Frond");
        });

        public override void Tick(float dt) =>
            Cultivate(dt, FoodKind.Plant, _tips.Count, 4.5f, () => Center + _tips[Rng.Next(_tips.Count)] + Random.insideUnitCircle * 0.8f * Scale);
    }

    /// <summary>A loose colony of algae cells. Grazers' pasture.</summary>
    public sealed class AlgaeMat : PoolFeature
    {
        readonly List<Transform> _cells = new List<Transform>();
        float _radius;

        protected override void Build()
        {
            _radius = Range(2.5f, 5f) * Scale;
            int n = Rng.Next(10, 18);
            Color algae = Planet(World, new Color(0.42f, 0.6f, 0.32f), 0.15f);
            for (int i = 0; i < n; i++)
            {
                Vector2 at = Ring() * Range(0f, 1f) * _radius;
                float s = Range(0.25f, 0.6f) * Scale;
                var (go, _) = Piece("Algae", Mesh2D.Gem(Rng.Next(5, 8)), new Color(algae.r, algae.g, algae.b, Range(0.35f, 0.65f)), at, 0.02f, Vector3.one * s, Range(0f, 360f));
                _cells.Add(go.transform);
            }
        }

        public override void Tick(float dt)
        {
            for (int i = 0; i < _cells.Count; i++) _cells[i].Rotate(0f, 0f, dt * (i % 2 == 0 ? 6f : -4f));
            Cultivate(dt, FoodKind.Plant, 6, 3f, () => Center + Random.insideUnitCircle * _radius);
        }
    }

    /// <summary>A loose bloom of glowing plankton. Invisible in itself: it keeps a few lumen motes drifting nearby.</summary>
    public sealed class PlanktonSwarm : PoolFeature
    {
        float _radius;

        protected override void Build() => _radius = Range(2.5f, 4f) * Scale;

        public override void Tick(float dt) =>
            Cultivate(dt, FoodKind.Lumen, 6, 2.5f, () => Center + Random.insideUnitCircle * _radius);
    }

    /// <summary>A hot spring in the dark. Scalds anything without heat tolerance; rich in minerals.</summary>
    public sealed class ThermalVent : PoolFeature
    {
        static float Heat => PoolSettings.Instance.VentHeat;
        float _radius, _bubble;
        Paint _core, _haze;

        public float Radius => _radius;

        protected override void Build()
        {
            _radius = Range(3.5f, 5.5f) * Scale;
            Color rock = Planet(World, new Color(0.18f, 0.15f, 0.16f), 0.1f);
            Piece("Rim", Mesh2D.Gem(9), rock, Vector2.zero, 0f, Vector3.one * 1.6f * Scale, Range(0f, 360f));
            _core = Piece("Core", Mesh2D.Gem(7), new Color(0.95f, 0.45f, 0.18f), Vector2.zero, -0.02f, Vector3.one * 0.8f * Scale).paint;
            _haze = Piece("Haze", Mesh2D.Glow(), new Color(1f, 0.45f, 0.15f, 0.16f), Vector2.zero, 0.05f, Vector3.one * _radius).paint;
        }

        public override void Tick(float dt)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.1f + Center.x);
            _core.Glow(new Color(1.4f, 0.55f, 0.15f) * (0.4f + 0.6f * pulse));
            _haze.Tint(new Color(1f, 0.45f, 0.15f, 0.1f + 0.08f * pulse));

            _bubble -= dt;
            if (_bubble <= 0f)
            {
                _bubble = Random.Range(0.08f, 0.25f);
                Bubble.Spawn(World.Root, Center + Random.insideUnitCircle * 0.8f * Scale, Random.Range(0.2f, 0.5f) * Scale, new Color(1f, 0.8f, 0.6f, 0.6f));
            }

            Cultivate(dt, FoodKind.Mineral, 6, 1.6f, () => Center + Random.insideUnitCircle.normalized * Range(1.2f, _radius) );

            foreach (var o in World.Organisms)
            {
                float d = Vector2.Distance(o.Position, Center);
                if (d > _radius + o.Radius * 0.5f) continue;
                float closeness = 1f - Mathf.Clamp01(d / (_radius + o.Radius * 0.5f));
                float guard = Mathf.Clamp01(o.Traits.HeatGuard);
                World.Expose(o, Heat * (0.4f + closeness) * (1f - guard) * dt, WoundKind.Heat);
            }
        }
    }

    /// <summary>A band of moving water. Carries cells, food and jellies alike.</summary>
    public sealed class CurrentBand : PoolFeature, IFlow
    {
        const int Streaks = 22;

        Vector2 _dir;
        float _length, _width, _strength;
        readonly List<(Transform t, Paint p, float along, float across, float speed)> _streaks = new List<(Transform, Paint, float, float, float)>();

        public float Strength => _strength;

        protected override void Build()
        {
            float angle = Range(0f, 360f) * Mathf.Deg2Rad;
            _dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            _length = Range(28f, 46f) * Scale;
            _width = Range(5f, 9f) * Scale;
            _strength = Range(2.2f, 3.6f) * Scale;
            float degrees = angle * Mathf.Rad2Deg;
            for (int i = 0; i < Streaks; i++)
            {
                var (go, p) = Piece("Streak", StreakMesh(), new Color(0.7f, 0.9f, 1f, 0f), Vector2.zero, -0.5f, new Vector3(Range(1.5f, 3.5f) * Scale, Scale * 0.6f, 1f), degrees);
                _streaks.Add((go.transform, p, Range(-0.5f, 0.5f), Range(-1f, 1f), Range(0.8f, 1.3f)));
            }
        }

        public static Mesh StreakMesh() => Mesh2D.Cached("streak", () =>
            new ShapeBatch().Facets(Mesh2D.Taper(1f, 0.02f, 0.004f, 4), new Vector2(0.3f, 0f), 1f, 1f, 0f).ToDriftingMesh("Streak"));

        public Vector2 FlowAt(Vector2 p)
        {
            Vector2 d = p - Center;
            float along = Vector2.Dot(d, _dir) / (_length * 0.5f);
            float across = (d.x * -_dir.y + d.y * _dir.x) / (_width * 0.5f);
            if (Mathf.Abs(along) >= 1f || Mathf.Abs(across) >= 1f) return Vector2.zero;
            float falloff = (1f - across * across) * (1f - along * along * along * along);
            return _dir * _strength * falloff;
        }

        public override void Tick(float dt)
        {
            Vector2 side = new Vector2(-_dir.y, _dir.x);
            for (int i = 0; i < _streaks.Count; i++)
            {
                var s = _streaks[i];
                s.along += dt * _strength * s.speed / _length;
                if (s.along > 0.5f) { s.along -= 1f; s.across = Random.Range(-1f, 1f); }
                _streaks[i] = s;
                float fade = (1f - s.across * s.across) * Mathf.Clamp01((0.5f - Mathf.Abs(s.along)) * 6f);
                Vector2 pos = _dir * s.along * _length + side * s.across * _width * 0.5f;
                s.t.localPosition = new Vector3(pos.x, pos.y, -0.5f);
                s.p.Tint(new Color(0.7f, 0.9f, 1f, 0.16f * fade));
            }
        }
    }

    /// <summary>A slow whirlpool: water turns around a centre and drags inward.</summary>
    public sealed class Eddy : PoolFeature, IFlow
    {
        const int Streaks = 18;
        float _radius, _strength, _spin;
        readonly List<(Transform t, Paint p, float angle, float dist)> _streaks = new List<(Transform, Paint, float, float)>();

        protected override void Build()
        {
            _radius = Range(9f, 14f) * Scale;
            _strength = Range(2.4f, 3.4f) * Scale;
            _spin = Rng.NextDouble() < 0.5 ? 1f : -1f;
            for (int i = 0; i < Streaks; i++)
            {
                var (go, p) = Piece("Swirl", CurrentBand.StreakMesh(), new Color(0.7f, 0.9f, 1f, 0f), Vector2.zero, -0.5f, new Vector3(Range(1.5f, 3f) * Scale, Scale * 0.6f, 1f));
                _streaks.Add((go.transform, p, Range(0f, Mathf.PI * 2f), Range(0.2f, 1f)));
            }
        }

        public Vector2 FlowAt(Vector2 p)
        {
            Vector2 d = p - Center;
            float dist = d.magnitude;
            if (dist >= _radius || dist < 0.01f) return Vector2.zero;
            float k = 1f - dist / _radius;
            Vector2 tangent = new Vector2(-d.y, d.x) / dist * _spin;
            return (tangent * 1f - d / dist * 0.35f) * _strength * Mathf.Sqrt(k);
        }

        public override void Tick(float dt)
        {
            for (int i = 0; i < _streaks.Count; i++)
            {
                var s = _streaks[i];
                float r = s.dist * _radius;
                s.angle += dt * _spin * _strength / Mathf.Max(1f, r) * 1.2f;
                s.dist -= dt * 0.04f;
                if (s.dist < 0.15f) s.dist = 1f;
                _streaks[i] = s;
                Vector2 pos = new Vector2(Mathf.Cos(s.angle), Mathf.Sin(s.angle)) * r;
                s.t.localPosition = new Vector3(pos.x, pos.y, -0.5f);
                s.t.localRotation = Quaternion.Euler(0f, 0f, s.angle * Mathf.Rad2Deg + 90f * _spin);
                float fade = Mathf.Sin(s.dist * Mathf.PI);
                s.p.Tint(new Color(0.7f, 0.9f, 1f, 0.18f * fade));
            }
        }
    }

    /// <summary>
    /// The emptied membrane of an older lineage, long dead. Touching it lets your line read what that
    /// body knew how to build: a random undiscovered part, plus a few nutrients.
    /// </summary>
    public sealed class AncestralHusk : PoolFeature
    {
        Paint _shell;
        Transform _body;
        bool _taken;
        float _absorb;

        public event System.Action<AncestralHusk> Touched;

        protected override void Build()
        {
            _body = new GameObject("Husk").transform;
            _body.SetParent(transform, false);
            _body.localScale = Vector3.one * 1.4f * Scale;
            _body.localRotation = Quaternion.Euler(0f, 0f, Range(0f, 360f));
            var outline = Mesh2D.Ellipse(1.1f, 0.8f, 16);
            var mesh = Mesh2D.Cached("husk", () =>
            {
                // A broken membrane: the stroke skips a few segments.
                var m = new ShapeBatch();
                var pts = new List<Vector2>();
                for (int i = 0; i < 13; i++) pts.Add(outline[i]);
                m.Stroke(pts, 0.05f, Color.white, 0f);
                return m.ToDriftingMesh("Husk");
            });
            var (s, sp) = Sculpt.Make("Membrane", _body, mesh, Materials.Cell, new Color(0.85f, 0.82f, 0.74f, 0.75f));
            sp.Wobble(0.01f);
            _shell = sp;
            var (core, cp) = Sculpt.Make("Remnant", _body, Mesh2D.Gem(6), Materials.Cell, new Color(0.7f, 0.65f, 0.55f, 0.5f));
            core.transform.localPosition = new Vector3(-0.2f, 0.05f, -0.01f);
            core.transform.localScale = Vector3.one * 0.25f;
            cp.Wobble(0f);
        }

        public override void Tick(float dt)
        {
            if (_taken)
            {
                _absorb += dt * 1.6f;
                var player = World.Player;
                if (player != null) transform.position = Vector3.Lerp(transform.position, new Vector3(player.Position.x, player.Position.y, 2f), dt * 6f);
                _body.localScale = Vector3.one * 1.4f * Scale * (1f - Ease.OutCubic(_absorb));
                if (_absorb >= 1f) Retire();
                return;
            }
            _body.Rotate(0f, 0f, dt * 3f);
            transform.position += (Vector3)(World.FlowAt(Center) * 0.5f * dt);
            _shell.Glow(new Color(0.25f, 0.22f, 0.15f) * (0.5f + 0.5f * Mathf.Sin(Time.time * 1.7f)));
            var p = World.Player;
            if (p != null && Vector2.Distance(p.Position, Center) < p.Radius + 1.2f * Scale)
            {
                _taken = true;
                Touched?.Invoke(this);
            }
        }
    }

    /// <summary>A rising bubble, seen from above: it swells as it nears the surface, then pops.</summary>
    public sealed class Bubble : MonoBehaviour
    {
        float _age, _life, _size;
        Color _color;
        Paint _ring;
        Vector2 _drift;

        public static void Spawn(Transform parent, Vector2 at, float size, Color color)
        {
            var mesh = Mesh2D.Cached("bubble", () =>
            {
                var m = new ShapeBatch().Stroke(Mesh2D.Ellipse(1f, 1f, 20), -0.06f, Color.white, 0f);
                // A small glint up and to the left, where the light catches the surface.
                var glint = Mesh2D.Ellipse(0.2f, 0.11f, 6);
                for (int i = 0; i < glint.Length; i++) glint[i] = new Vector2(glint[i].x * 0.8f - glint[i].y * 0.6f, glint[i].x * 0.6f + glint[i].y * 0.8f) + new Vector2(-0.45f, 0.5f);
                m.Facets(glint, new Vector2(-0.45f, 0.5f), 1f, 1f, 0f);
                return m.ToDriftingMesh("Bubble");
            });
            var (go, paint) = Sculpt.Make("Bubble", parent, mesh, Materials.Cell, color);
            paint.Wobble(0.02f);
            go.transform.position = new Vector3(at.x, at.y, -6f);
            var b = go.AddComponent<Bubble>();
            b._ring = paint;
            b._size = size;
            b._color = color;
            b._life = Random.Range(1.4f, 2.6f);
            b._drift = Random.insideUnitCircle * size * 0.6f;
        }

        void Update()
        {
            _age += Time.deltaTime;
            float n = _age / _life;
            if (n >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            transform.position += (Vector3)(_drift * Time.deltaTime);
            transform.localScale = Vector3.one * _size * (0.4f + n * 0.8f);
            _ring.Tint(new Color(_color.r, _color.g, _color.b, _color.a * Mathf.Sin(n * Mathf.PI)));
        }
    }
}
