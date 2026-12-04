using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// The life around the player, kept at the player's scale: motes of food, and creatures smaller,
    /// equal and bigger, each wearing whichever life form is nearest its size. Things spawn just out of
    /// view and are forgotten once far behind. Reports what the player eats and what bites the player.
    /// </summary>
    public sealed class Wilds : MonoBehaviour
    {
        sealed class Mote
        {
            public Transform T;
            public float Size, Phase, Growth;
            public Color Colour;
        }

        static JourneySettings Tuning => JourneySettings.Instance;

        readonly List<Mote> _motes = new List<Mote>();
        readonly List<Denizen> _denizens = new List<Denizen>();
        readonly List<LifeForm> _bodies = new List<LifeForm>();
        TideLand _land;
        SpeciesRegistry _species;
        Wanderer _player;
        LifeCycle _life;
        System.Random _rng;
        float _clock;

        /// <summary>The player swallowed a mote: where, its growth, its colour.</summary>
        public event Action<Vector3, float, Color> AteMote;
        /// <summary>The player ate a creature, by touch or by claw.</summary>
        public event Action<Denizen> AteCreature;
        /// <summary>A hunter bit the player.</summary>
        public event Action<Denizen> Bit;
        /// <summary>A claw hit something too big to kill.</summary>
        public event Action<Denizen> Clanged;

        public static Wilds Create(Transform parent, TideLand land, SpeciesRegistry species, Wanderer player, LifeCycle life, int seed)
        {
            var go = new GameObject("Wilds");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<Wilds>();
            w._land = land;
            w._species = species;
            w._player = player;
            w._life = life;
            w._rng = new System.Random(seed);
            foreach (var f in Tuning.Forms) if (f != null) w._bodies.Add(f);
            foreach (var f in Tuning.Wildlife) if (f != null) w._bodies.Add(f);
            return w;
        }

        public IReadOnlyList<Denizen> Denizens => _denizens;
        public int MoteCount => _motes.Count;

        public void Tick(float dt, float view)
        {
            _clock += dt;
            Populate(view);
            TickMotes(dt, view);
            TickDenizens(dt, view);
        }

        // ---- Population --------------------------------------------------------------------------

        void Populate(float view)
        {
            var t = Tuning;
            bool ashore = !_player.InWater;
            int motes = ashore ? t.Motes / 3 : t.Motes;
            // Fill the view at once when empty (the start, a new form); otherwise trickle in from the edges.
            int budget = 4;
            while (_motes.Count < motes && budget-- > 0) SpawnMote(view, _motes.Count < motes / 2);

            int prey = 0, peers = 0, hunters = 0;
            foreach (var d in _denizens)
            {
                if (d.Kind == Denizen.Role.Prey) prey++;
                else if (d.Kind == Denizen.Role.Peer) peers++;
                else hunters++;
            }
            if (prey < t.Prey) SpawnDenizen(Denizen.Role.Prey, view);
            if (peers < t.Peers) SpawnDenizen(Denizen.Role.Peer, view);
            bool huntersDue = _life.Index > 0 || _life.Progress >= t.HuntersFrom;
            if (hunters < t.Hunters && huntersDue && !ashore) SpawnDenizen(Denizen.Role.Hunter, view);
        }

        void SpawnMote(float view, bool inView)
        {
            float size = _life.Form.Size * Range(0.16f, 0.28f);
            if (!Place(view, inView ? 0.15f : 1.05f, inView ? 1.3f : 1.6f, true, out var at)) return;
            bool wet = _land.IsWater(at);
            if (!wet && _land.Inland(at) > Tuning.BeachWidth * 1.6f) return;
            bool lumen = wet && _rng.NextDouble() < 0.25;
            Color colour = !wet ? Palette.Forest : lumen ? Palette.LumenFood : Palette.PlantFood;
            var (go, paint) = Sculpt.Make("Mote", transform, Mesh3D.Ball(), Materials.Creature, colour);
            paint.Glow(colour * (lumen ? 0.9f : 0.35f));
            go.transform.position = _land.Surface(at);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<PopIn>();
            _motes.Add(new Mote { T = go.transform, Size = size, Phase = Range(0f, 6f), Colour = colour, Growth = Tuning.MoteGrowth * (lumen ? 1.6f : 1f) });
        }

        void SpawnDenizen(Denizen.Role role, float view)
        {
            float k = role == Denizen.Role.Prey ? Range(0.3f, 0.6f) : role == Denizen.Role.Peer ? Range(0.85f, 1.15f) : Range(1.6f, 2.4f);
            float size = _player.Size * k;
            if (!Place(view, 1.05f, 1.7f, false, out var at)) return;
            bool wet = _land.IsWater(at);
            var form = BodyFor(size, wet);
            if (form == null) return;
            var niche = role == Denizen.Role.Hunter ? Niche.Hunter : Niche.Grazer;
            var species = _species.Pick(_rng, s => s.Niche == niche);
            var paints = Palette.Paints;
            Color tint = species != null && paints.Length > 0 ? paints[Mathf.Abs(species.Seed) % paints.Length] : form.Body;
            _denizens.Add(Denizen.Create(transform, form, size, role, species, _land.Surface(at), tint));
        }

        /// <summary>The life form whose size is nearest, that can live where it would spawn.</summary>
        LifeForm BodyFor(float size, bool wet)
        {
            LifeForm best = null;
            float bestGap = float.MaxValue;
            foreach (var f in _bodies)
            {
                if (!wet && !f.CanWalk) continue;
                float mid = f.Size * Mathf.Sqrt(f.GrowsTo);
                float gap = Mathf.Abs(Mathf.Log(size / mid));
                if (gap < bestGap) { bestGap = gap; best = f; }
            }
            return bestGap < 1.6f ? best : null;
        }

        /// <summary>A point in a ring around the player, between two multiples of the view height.</summary>
        bool Place(float view, float near, float far, bool anywhere, out Vector3 at)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = Range(0f, Mathf.PI * 2f);
                float r = view * Range(near, far);
                at = _player.Position + new Vector3(Mathf.Cos(a) * r * 1.4f, 0f, Mathf.Sin(a) * r * 1.4f);
                if (new Vector2(at.x, at.z).magnitude > Tuning.PoolRadius * 1.1f && _land.Inland(at) < 0f) continue;
                if (anywhere || _land.IsWater(at) || !_player.InWater) return true;
            }
            at = default;
            return false;
        }

        // ---- Motes and creatures -----------------------------------------------------------------

        void TickMotes(float dt, float view)
        {
            float forget = view * Tuning.ForgetBeyond;
            float reach = _player.Size * 0.5f;
            var p = _player.Centre;
            for (int i = _motes.Count - 1; i >= 0; i--)
            {
                var m = _motes[i];
                if (m.T == null) { _motes.RemoveAt(i); continue; }
                var pos = m.T.position;
                float ground = _land.Height(pos);
                pos.y = ground + m.Size * 0.8f + (_land.IsWater(pos) ? Mathf.Sin(_clock * 1.6f + m.Phase) * m.Size * 0.4f : 0f);
                m.T.position = pos;

                float dx = pos.x - p.x, dz = pos.z - p.z;
                float d2 = dx * dx + dz * dz;
                float pull = _player.Size * 1.8f;
                if (_player.Alive && d2 < pull * pull && d2 > 0.0001f)
                {
                    // Close food is drawn in, so feeding is a sweep rather than a needle-threading.
                    float d = Mathf.Sqrt(d2);
                    float step = Mathf.Min(d, _player.Size * 4f * dt * (1f - d / pull + 0.3f));
                    pos.x -= dx / d * step;
                    pos.z -= dz / d * step;
                    m.T.position = pos;
                    dx = pos.x - p.x; dz = pos.z - p.z;
                    d2 = dx * dx + dz * dz;
                }
                if (_player.Alive && d2 < (reach + m.Size) * (reach + m.Size))
                {
                    AteMote?.Invoke(pos, m.Growth, m.Colour);
                    Destroy(m.T.gameObject);
                    _motes.RemoveAt(i);
                }
                else if (d2 > forget * forget || m.Size < _player.Size * 0.06f)
                {
                    Destroy(m.T.gameObject);
                    _motes.RemoveAt(i);
                }
            }
        }

        void TickDenizens(float dt, float view)
        {
            float forget = view * Tuning.ForgetBeyond;
            var p = _player.Position;
            for (int i = _denizens.Count - 1; i >= 0; i--)
            {
                var d = _denizens[i];
                if (d == null) { _denizens.RemoveAt(i); continue; }
                if (d.Tick(dt, _player, _land)) Bit?.Invoke(d);

                var pos = d.transform.position;
                float dx = pos.x - p.x, dz = pos.z - p.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                if (_player.Alive && dist < (_player.Size + d.Size) * 0.4f && SizeRules.CanEat(_player.Size, d.Size))
                {
                    Eat(i);
                    continue;
                }
                // Same-sized bodies jostle rather than overlap.
                if (_player.Alive && d.Kind == Denizen.Role.Peer && dist < (_player.Size + d.Size) * 0.45f)
                    d.Knock(new Vector3(dx, 0f, dz) / Mathf.Max(dist, 0.001f) * d.Size * 2f, 0f);

                if (dist > forget || d.Size < _player.Size * 0.12f)
                {
                    Destroy(d.gameObject);
                    _denizens.RemoveAt(i);
                }
            }
        }

        void Eat(int index)
        {
            var d = _denizens[index];
            _denizens.RemoveAt(index);
            AteCreature?.Invoke(d);
            Destroy(d.gameObject);
        }

        /// <summary>A claw strike in front of the player. Kills what it can and shoves the rest.</summary>
        public void Strike(Vector3 at, Vector3 dir, float reach, float damage)
        {
            for (int i = _denizens.Count - 1; i >= 0; i--)
            {
                var d = _denizens[i];
                var to = d.transform.position - at;
                to.y = 0f;
                if (to.magnitude > reach + d.Size * 0.4f) continue;
                if (SizeRules.CanSnap(_player.Size, d.Size))
                {
                    d.Health -= damage;
                    if (d.Health <= 0f) { Eat(i); continue; }
                    d.Knock(dir * d.Size * 3f, 0.8f);
                }
                else
                {
                    d.Knock(dir * d.Size * 0.8f, 0.3f);
                    Clanged?.Invoke(d);
                }
            }
        }

        /// <summary>Sends everything near a point bolting away, as when the player changes form.</summary>
        public void Startle(Vector3 at, float radius)
        {
            foreach (var d in _denizens)
            {
                var to = d.transform.position - at;
                to.y = 0f;
                if (to.magnitude >= radius) continue;
                d.Knock(to.normalized * d.Size * 4f, 0.4f);
                d.Frighten(3f);
            }
        }

        static float RangeStatic(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        float Range(float a, float b) => RangeStatic(_rng, a, b);
    }
}
