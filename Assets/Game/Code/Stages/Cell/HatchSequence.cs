using System;
using System.Collections.Generic;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>
    /// The pool's first seconds, continuing the impact from orbit. Meteorite fragments fall into the
    /// water (from above they shrink as they sink), splash, and settle. The last one lands at the
    /// centre, glows along its cracks, and breaks open: inside is the first cell of your line.
    /// </summary>
    public sealed class HatchSequence
    {
        const int Fragments = 5;
        const float CrackTime = 1.6f;

        sealed class Falling
        {
            public Transform T;
            public Vector2 From, To;
            public float Delay, Duration, Size, Spin;
            public bool Landed, Egg;
        }

        readonly PoolWorld _world;
        readonly CameraRig _rig;
        readonly Bursts _bursts;
        readonly Action<Vector2> _hatch;
        readonly List<Falling> _falling = new List<Falling>();
        readonly List<Paint> _cracks = new List<Paint>();
        Falling _egg;
        float _time, _crack = -1f;

        public bool Done { get; private set; }
        public Vector2 Site { get; }

        public HatchSequence(PoolWorld world, CameraRig rig, Bursts bursts, Vector2 site, Action<Vector2> hatch)
        {
            _world = world;
            _rig = rig;
            _bursts = bursts;
            _hatch = hatch;
            Site = site;
            for (int i = 0; i < Fragments; i++)
            {
                bool egg = i == Fragments - 1;
                Vector2 to = egg ? site : site + UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(7f, 15f);
                var f = new Falling
                {
                    To = to,
                    From = to + new Vector2(UnityEngine.Random.Range(-6f, 6f), UnityEngine.Random.Range(4f, 9f)),
                    Delay = egg ? 1.5f : i * 0.32f,
                    Duration = egg ? 1.3f : UnityEngine.Random.Range(0.8f, 1.1f),
                    Size = egg ? 1.3f : UnityEngine.Random.Range(1.4f, 2.6f),
                    Spin = UnityEngine.Random.Range(-90f, 90f),
                    Egg = egg,
                };
                f.T = Rock(f.Egg);
                f.T.gameObject.SetActive(false);
                _falling.Add(f);
                if (egg) _egg = f;
            }
        }

        Transform Rock(bool egg)
        {
            var root = new GameObject(egg ? "MeteorEgg" : "Meteor").transform;
            root.SetParent(_world.Root, false);
            Color stone = Color.Lerp(new Color(0.22f, 0.2f, 0.22f), _world.Session.Planet.Tint, 0.1f);
            var (_, p) = Sculpt.Make("Rock", root, Mesh2D.Gem(7), Materials.Cell, stone);
            p.Wobble(0f);
            var (cap, cp) = Sculpt.Make("Cap", root, Mesh2D.Gem(5), Materials.Cell, Color.Lerp(stone, Palette.PaleStone, 0.2f));
            cap.transform.localPosition = new Vector3(-0.2f, 0.22f, -0.01f);
            cap.transform.localScale = Vector3.one * 0.48f;
            cp.Wobble(0f);
            // Glowing seams: hot on landing, cooling over a few seconds.
            int seams = UnityEngine.Random.Range(2, 5);
            float start = UnityEngine.Random.Range(0f, 360f);
            for (int i = 0; i < seams; i++)
            {
                var (crack, crp) = Sculpt.Make("Seam", root, CellPartMeshes.Taper("seam", 0.8f, 0.035f, 0.01f), Materials.Cell, new Color(1f, 0.55f, 0.2f, 0.9f));
                crack.transform.localPosition = new Vector3(UnityEngine.Random.Range(-0.15f, 0.15f), UnityEngine.Random.Range(-0.15f, 0.15f), -0.02f);
                crack.transform.localScale = new Vector3(UnityEngine.Random.Range(0.5f, 1.1f), UnityEngine.Random.Range(0.6f, 1.2f), 1f);
                crack.transform.localRotation = Quaternion.Euler(0f, 0f, start + i * 360f / seams + UnityEngine.Random.Range(-35f, 35f));
                crp.Wobble(0f);
                crp.Glow(new Color(1.2f, 0.45f, 0.1f));
                if (egg) _cracks.Add(crp);
            }
            return root;
        }

        /// <summary>Where the camera should look during the sequence.</summary>
        public Vector2 Focus => Site;

        public void Tick(float dt)
        {
            if (Done) return;
            _time += dt;
            foreach (var f in _falling)
            {
                float t = (_time - f.Delay) / f.Duration;
                if (t < 0f || f.Landed) continue;
                f.T.gameObject.SetActive(true);
                if (t >= 1f)
                {
                    Land(f);
                    continue;
                }
                // Falling away from the viewer: large and close, then small on the bottom.
                float e = t * t;
                Vector2 p = Vector2.Lerp(f.From, f.To, e);
                f.T.position = new Vector3(p.x, p.y, -8f + 9.5f * e);
                f.T.localScale = Vector3.one * f.Size * Mathf.Lerp(6f, 1f, e);
                f.T.rotation = Quaternion.Euler(0f, 0f, f.Spin * t);
                if (UnityEngine.Random.value < dt * 30f) _bursts.Emit(p, 1, new Color(1f, 0.6f, 0.3f), 1f, 0.25f * f.Size * (1f + 3f * (1f - e)), 0.4f);
            }

            if (_crack >= 0f)
            {
                _crack += dt;
                float n = _crack / CrackTime;
                foreach (var c in _cracks) c.Glow(new Color(1.6f, 0.75f, 0.25f) * (0.6f + n * 1.4f + Mathf.Sin(_crack * 30f) * 0.2f * n));
                _egg.T.localScale = Vector3.one * _egg.Size * (1f + Mathf.Sin(_crack * 40f) * 0.02f * n);
                if (n >= 1f) Break();
            }
        }

        void Land(Falling f)
        {
            f.Landed = true;
            f.T.position = new Vector3(f.To.x, f.To.y, 1.5f);
            f.T.localScale = Vector3.one * f.Size;
            ExpandingRing.Spawn(_world.Root, f.To, f.Size * 4f, new Color(0.75f, 0.9f, 1f, 0.8f));
            for (int i = 0; i < 6; i++) Bubble.Spawn(_world.Root, f.To + UnityEngine.Random.insideUnitCircle * f.Size, UnityEngine.Random.Range(0.3f, 0.8f), new Color(0.85f, 0.95f, 1f, 0.6f));
            _bursts.Emit(f.To, 14, new Color(0.7f, 0.85f, 1f), 7f, 0.25f, 0.6f);
            _rig.Shake(f.Egg ? 0.45f : 0.25f);
            Sfx.Play(Sound.Thud, 0.9f, UnityEngine.Random.Range(0.6f, 0.8f));
            if (!f.Egg)
            {
                // Spent fragments become part of the pool, and give off minerals.
                var shard = PoolFeature.Create<MeteorShard>(_world, f.To, 1f, new System.Random(f.To.GetHashCode()));
                shard.Adopt(f.T, f.Size);
            }
            else _crack = 0f;
        }

        void Break()
        {
            _crack = -1f;
            Vector2 at = _egg.To;
            UnityEngine.Object.Destroy(_egg.T.gameObject);
            _bursts.Emit(at, 30, new Color(0.35f, 0.32f, 0.34f), 9f, 0.35f, 0.8f);
            _bursts.Emit(at, 18, new Color(1f, 0.7f, 0.35f), 5f, 0.2f, 0.6f);
            ExpandingRing.Spawn(_world.Root, at, 6f, Palette.Amber);
            for (int i = 0; i < 4; i++) _world.SpawnFood(FoodKind.Mineral, at + UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(2f, 3.5f), 1f);
            _rig.Shake(0.5f);
            _rig.Pulse(0.6f);
            Done = true;
            _hatch(at);
        }

        /// <summary>Fast-forwards everything, for players who have seen it before.</summary>
        public void Skip()
        {
            if (Done) return;
            foreach (var f in _falling)
            {
                if (f.Landed) continue;
                f.T.gameObject.SetActive(true);
                Land(f);
            }
            Break();
        }
    }

    /// <summary>A fragment of the meteorite that seeded the pool. Solid, slowly cooling, and shedding minerals.</summary>
    public sealed class MeteorShard : SolidFeature
    {
        readonly List<Paint> _seams = new List<Paint>();
        float _age;

        protected override void Build() { }

        public void Adopt(Transform rock, float size)
        {
            rock.SetParent(transform, true);
            Blockers.Add((Center, size * 0.9f));
            foreach (Transform child in rock)
                if (child.name == "Seam") _seams.Add(new Paint(child.GetComponent<MeshRenderer>(), new Color(1f, 0.55f, 0.2f, 0.9f)));
            for (int i = 0; i < 2; i++) World.SpawnFood(FoodKind.Mineral, Center + UnityEngine.Random.insideUnitCircle.normalized * (size + 1f), 1f);
        }

        public override void Tick(float dt)
        {
            _age += dt;
            float heat = Mathf.Clamp01(1f - _age / 25f);
            foreach (var s in _seams) s.Glow(new Color(1.2f, 0.45f, 0.1f) * heat);
            Cultivate(dt, FoodKind.Mineral, 2, 12f, () => Center + UnityEngine.Random.insideUnitCircle.normalized * Range(1.5f, 3f));
        }

        public override bool Strike(Organism by, PoolWorld world) => false;
    }
}
