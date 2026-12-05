using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// The life around the player, kept at the player's scale: motes of sugar, lumen and grit, and creatures
    /// smaller, equal and bigger, each wearing whichever body is nearest its size. Hunters feed on smaller
    /// creatures as well as on you. Things spawn just out of view and are forgotten once far behind. What the
    /// player can eat depends on its mouth: a filter takes motes, jaws take creatures, and any mouth takes grit.
    /// </summary>
    public sealed class Wilds : MonoBehaviour
    {
        sealed class Mote
        {
            public Transform T;
            public float Size, Phase;
            public Nutrient Nutrient;
            public Color Colour;
        }

        static JourneySettings Tuning => JourneySettings.Instance;

        readonly List<Mote> _motes = new List<Mote>();
        readonly List<Denizen> _denizens = new List<Denizen>();
        readonly List<LifeForm> _bodies = new List<LifeForm>();
        TideLand _land;
        SpeciesRegistry _species;
        Wanderer _player;
        System.Random _rng;
        float _clock;
        int _eaten;

        /// <summary>The player swallowed a mote: where, what it held, its colour.</summary>
        public event Action<Vector3, Nutrient, Color> AteMote;
        /// <summary>The player ate a creature, by touch, by claw or by venom.</summary>
        public event Action<Denizen> AteCreature;
        /// <summary>The player killed a creature it cannot eat.</summary>
        public event Action<Denizen> Killed;
        /// <summary>A hunter bit the player.</summary>
        public event Action<Denizen> Bit;
        /// <summary>A strike hit something too big to kill.</summary>
        public event Action<Denizen> Clanged;
        /// <summary>A hunter caught and ate another creature, at this point.</summary>
        public event Action<Denizen, Vector3> Fed;

        public static Wilds Create(Transform parent, TideLand land, SpeciesRegistry species, Wanderer player, int seed)
        {
            var go = new GameObject("Wilds");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<Wilds>();
            w._land = land;
            w._species = species;
            w._player = player;
            w._rng = new System.Random(seed);
            foreach (var f in Tuning.Bodies) if (f != null) w._bodies.Add(f);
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

        /// <summary>Whether a creature about the player's size is within this distance, and none of them is fleeing.</summary>
        public bool InCompany(float range)
        {
            var p = _player.Position;
            foreach (var d in _denizens)
            {
                if (d.Kind != Denizen.Role.Peer || d.Afraid) continue;
                var to = d.transform.position - p;
                to.y = 0f;
                if (to.magnitude < range) return true;
            }
            return false;
        }

        // ---- Population --------------------------------------------------------------------------

        void Populate(float view)
        {
            var t = Tuning;
            bool ashore = !_player.InWater;
            int motes = ashore ? t.Motes / 3 : t.Motes;
            // Fill the view at once when empty (the start, a new size); otherwise trickle in from the edges.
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
            bool huntersDue = _eaten >= t.HuntersAfter;
            int hunterCap = _player.Size <= t.Sizes[0].Size ? Mathf.Min(t.Hunters, t.FirstSizeHunters) : t.Hunters;
            if (hunters < hunterCap && huntersDue && !ashore) SpawnDenizen(Denizen.Role.Hunter, view);
        }

        void SpawnMote(float view, bool inView)
        {
            float size = _player.Size * Range(0.16f, 0.28f);
            if (!Place(view, inView ? 0.15f : 1.05f, inView ? 1.3f : 1.6f, true, out var at)) return;
            bool wet = _land.IsWater(at);
            if (!wet && _land.Inland(at) > Tuning.BeachWidth * 1.6f) return;
            var nutrient = Pick(at, wet);
            Color colour = !wet && nutrient == Nutrient.Sugar ? Palette.Forest : Palette.ForNutrient(nutrient);
            var mesh = nutrient == Nutrient.Mineral ? Mesh3D.Box() : Mesh3D.Ball();
            var (go, paint) = Sculpt.Make("Mote", transform, mesh, Materials.Creature, colour);
            paint.Glow(colour * (nutrient == Nutrient.Lumen ? 0.9f : nutrient == Nutrient.Mineral ? 0.1f : 0.35f));
            go.transform.position = _land.Surface(at);
            go.transform.localScale = nutrient == Nutrient.Mineral ? Vector3.one * size * 0.8f : Vector3.one * size;
            if (nutrient == Nutrient.Mineral) go.transform.rotation = Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), 0f);
            go.AddComponent<PopIn>();
            _motes.Add(new Mote { T = go.transform, Size = size, Phase = Range(0f, 6f), Colour = colour, Nutrient = nutrient });
        }

        /// <summary>What a new mote holds: lumen gathers in the sunbeams, grit lies everywhere, the rest is sugar.</summary>
        Nutrient Pick(Vector3 at, bool wet)
        {
            var t = Tuning;
            double roll = _rng.NextDouble();
            if (!wet) return roll < t.GritShare ? Nutrient.Mineral : Nutrient.Sugar;
            if (_land.InSunbeam(at, out _) && roll < 0.7) return Nutrient.Lumen;
            if (roll < t.GritShare) return Nutrient.Mineral;
            if (roll < t.GritShare + t.LumenShare) return Nutrient.Lumen;
            return Nutrient.Sugar;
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

        /// <summary>The body whose size is nearest, that can live where it would spawn.</summary>
        LifeForm BodyFor(float size, bool wet)
        {
            LifeForm best = null;
            float bestGap = float.MaxValue;
            foreach (var f in _bodies)
            {
                if (!wet && !f.CanWalk) continue;
                float gap = Mathf.Abs(Mathf.Log(size / Mathf.Max(0.01f, f.Size * 1.3f)));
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

        // ---- Motes -------------------------------------------------------------------------------

        /// <summary>A filter mouth takes everything that drifts; any mouth at all can take grit.</summary>
        bool CanTake(Nutrient n) => n == Nutrient.Mineral || _player.Kit.EatsMotes;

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
                bool edible = _player.Alive && CanTake(m.Nutrient);
                float pull = _player.Size * 1.8f;
                if (edible && d2 < pull * pull && d2 > 0.0001f)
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
                if (edible && d2 < (reach + m.Size) * (reach + m.Size))
                {
                    _eaten++;
                    AteMote?.Invoke(pos, m.Nutrient, m.Colour);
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

        // ---- Creatures ---------------------------------------------------------------------------

        void TickDenizens(float dt, float view)
        {
            float forget = view * Tuning.ForgetBeyond;
            var p = _player.Position;
            var kit = _player.Kit;
            for (int i = _denizens.Count - 1; i >= 0; i--)
            {
                var d = _denizens[i];
                if (d == null) { _denizens.RemoveAt(i); continue; }
                var quarry = d.Kind == Denizen.Role.Hunter ? QuarryFor(d) : null;
                if (d.Tick(dt, _player, _land, quarry)) Bit?.Invoke(d);
                if (quarry != null && Touching(d, quarry)) { HunterFeeds(d, quarry); continue; }

                var pos = d.transform.position;
                float dx = pos.x - p.x, dz = pos.z - p.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                bool touching = _player.Alive && dist < (_player.Size + d.Size) * 0.42f;
                if (touching && kit.EatsCreatures && SizeRules.CanEat(_player.Size, d.Size))
                {
                    Eat(i);
                    continue;
                }
                // A dash with spines is a ram: whatever it hits is pricked.
                if (touching && _player.Dashing && kit.HasSpines && d.Guard <= 0f)
                {
                    d.Guard = 0.5f;
                    var away = new Vector3(dx, 0f, dz) / Mathf.Max(dist, 0.001f);
                    if (Hurt(i, Tuning.SpineDamage * kit.Traits.Thorns / 7f, away * d.Size * 3f)) continue;
                }
                // Bodies that can't be eaten jostle rather than overlap.
                if (touching && d.Kind != Denizen.Role.Hunter)
                    d.Knock(new Vector3(dx, 0f, dz) / Mathf.Max(dist, 0.001f) * d.Size * 2f, 0f);

                if (dist > forget || d.Size < _player.Size * 0.12f)
                {
                    Destroy(d.gameObject);
                    _denizens.RemoveAt(i);
                }
            }
        }

        /// <summary>The nearest creature a hunter could eat, within its sense.</summary>
        Denizen QuarryFor(Denizen hunter)
        {
            Denizen best = null;
            float bestD = Tuning.Sense * hunter.Size;
            var at = hunter.transform.position;
            foreach (var d in _denizens)
            {
                if (d == hunter || d.Kind == Denizen.Role.Hunter || !SizeRules.CanEat(hunter.Size, d.Size)) continue;
                var to = d.transform.position - at;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist < bestD) { bestD = dist; best = d; }
            }
            return best;
        }

        static bool Touching(Denizen a, Denizen b)
        {
            var to = a.transform.position - b.transform.position;
            to.y = 0f;
            return to.magnitude < (a.Size + b.Size) * 0.4f;
        }

        void HunterFeeds(Denizen hunter, Denizen prey)
        {
            var at = prey.Centre;
            _denizens.Remove(prey);
            hunter.Body.Snap();
            hunter.Body.Punch(0.7f);
            hunter.Frighten(0f);
            Fed?.Invoke(hunter, at);
            Destroy(prey.gameObject);
        }

        void Eat(int index)
        {
            var d = _denizens[index];
            _denizens.RemoveAt(index);
            _eaten++;
            AteCreature?.Invoke(d);
            Destroy(d.gameObject);
        }

        /// <summary>Wounds a creature. Returns true if that killed it, in which case the player eats it if it can.</summary>
        bool Hurt(int index, float damage, Vector3 push)
        {
            var d = _denizens[index];
            d.Health -= damage;
            if (d.Health > 0f)
            {
                d.Knock(push, 0.8f);
                return false;
            }
            if (_player.Kit.EatsCreatures) { Eat(index); return true; }
            _denizens.RemoveAt(index);
            Killed?.Invoke(d);
            Destroy(d.gameObject);
            return true;
        }

        /// <summary>A jaw strike in front of the player. Kills what it can and shoves the rest.</summary>
        public void Strike(Vector3 at, Vector3 dir, float reach, float damage)
        {
            for (int i = _denizens.Count - 1; i >= 0; i--)
            {
                var d = _denizens[i];
                var to = d.transform.position - at;
                to.y = 0f;
                if (to.magnitude > reach + d.Size * 0.4f) continue;
                if (SizeRules.CanSnap(_player.Size, d.Size)) Hurt(i, damage, dir * d.Size * 3f);
                else
                {
                    d.Knock(dir * d.Size * 0.8f, 0.3f);
                    Clanged?.Invoke(d);
                }
            }
        }

        /// <summary>A cloud of venom: everything inside it is poisoned, whatever its size.</summary>
        public void Poison(Vector3 at, float radius, float damage)
        {
            for (int i = _denizens.Count - 1; i >= 0; i--)
            {
                var d = _denizens[i];
                var to = d.transform.position - at;
                to.y = 0f;
                if (to.magnitude > radius + d.Size * 0.4f) continue;
                d.Frighten(3f);
                Hurt(i, damage, to.normalized * d.Size * 2f);
            }
        }

        /// <summary>Sends everything near a point bolting away, as when the player changes size.</summary>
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

        /// <summary>Hides or shows every creature, as the genome editor does so nothing stands between the camera and the body.</summary>
        public void Show(bool visible)
        {
            foreach (var d in _denizens) if (d != null) d.gameObject.SetActive(visible);
        }

        /// <summary>Clears every mote and creature, so the world refills at a new scale.</summary>
        public void Clear()
        {
            foreach (var m in _motes) if (m.T != null) Destroy(m.T.gameObject);
            foreach (var d in _denizens) if (d != null) Destroy(d.gameObject);
            _motes.Clear();
            _denizens.Clear();
        }

        float Range(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
    }
}
