using System;
using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>The population of the pool: who is here, who touches whom, and who dies.</summary>
    public sealed class PoolWorld
    {
        const float PlantBiomass = 1f, MeatBiomass = 3f;
        const float PlantHeal = 3f, MeatHeal = 7f;
        const float SeparationPush = 8f;

        readonly List<Organism> _organisms = new List<Organism>();
        readonly List<Food> _foods = new List<Food>();
        readonly List<ToxinCloud> _clouds = new List<ToxinCloud>();
        readonly Transform _root;
        readonly GameSession _session;
        readonly Bursts _bursts;
        readonly Hud _hud;
        readonly CameraRig _rig;
        float _cloudTick;

        public Organism Player { get; set; }
        public IReadOnlyList<Organism> Organisms => _organisms;
        public IReadOnlyList<Food> Foods => _foods;
        public Bursts Bursts => _bursts;

        /// <summary>Raised when the player earns biomass by feeding.</summary>
        public event Action<int> BiomassEarned;
        public event Action<Organism> PlayerDied;

        public PoolWorld(Transform root, GameSession session, Bursts bursts, Hud hud, CameraRig rig)
        {
            _root = root;
            _session = session;
            _bursts = bursts;
            _hud = hud;
            _rig = rig;
        }

        public void Add(Organism o) => _organisms.Add(o);
        public void Remove(Organism o) => _organisms.Remove(o);

        public void SpawnFood(FoodKind kind, Vector2 pos, float scale) => _foods.Add(Food.Spawn(_root, kind, pos, scale));

        public Food NearestFood(Organism o, float range)
        {
            Food best = null;
            float bestD = range * range;
            foreach (var f in _foods)
            {
                if (f.Kind == FoodKind.Plant && !o.Traits.EatsPlants) continue;
                if (f.Kind == FoodKind.Meat && !o.Traits.EatsMeat) continue;
                float d = (f.Position - o.Position).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = f;
                }
            }
            return best;
        }

        public void Tick(float dt, Func<Organism, float> slowFor)
        {
            for (int i = 0; i < _organisms.Count; i++)
            {
                var o = _organisms[i];
                o.Tick(dt, this, slowFor(o));
                if (o.DashedThisFrame) OnDash(o);
            }
            foreach (var f in _foods) f.Tick(dt, Player != null && CanEat(Player, f) ? Player : null);
            ResolveTouching(dt);
            ResolveFeeding();
            TickClouds(dt);
            ReapTheDead();
        }

        public void Cull(Vector2 center, float range)
        {
            float r2 = range * range;
            for (int i = _foods.Count - 1; i >= 0; i--)
            {
                if ((_foods[i].Position - center).sqrMagnitude <= r2) continue;
                UnityEngine.Object.Destroy(_foods[i].gameObject);
                _foods.RemoveAt(i);
            }
            for (int i = _organisms.Count - 1; i >= 0; i--)
            {
                var o = _organisms[i];
                if (o == Player || (o.Position - center).sqrMagnitude <= r2) continue;
                UnityEngine.Object.Destroy(o.gameObject);
                _organisms.RemoveAt(i);
            }
        }

        public int CountWild() => _organisms.Count - (Player != null ? 1 : 0);

        static bool CanEat(Organism o, Food f) => f.Kind == FoodKind.Plant ? o.Traits.EatsPlants : o.Traits.EatsMeat;

        void OnDash(Organism o)
        {
            _bursts.Emit(o.Position, 8, Palette.Text, 3f, 0.2f * o.Radius, 0.45f);
            if (o.IsPlayer) Sfx.Play(Sound.Dash, 0.7f);
            if (o.Traits.Venom > 0f) _clouds.Add(ToxinCloud.Spawn(_root, o, o.Position, o.Traits.Venom));
        }

        void ResolveTouching(float dt)
        {
            for (int i = 0; i < _organisms.Count; i++)
            for (int j = i + 1; j < _organisms.Count; j++)
            {
                var a = _organisms[i];
                var b = _organisms[j];
                Vector2 delta = b.Position - a.Position;
                float reach = (a.Radius + b.Radius) * 1.8f;
                if (delta.sqrMagnitude > reach * reach) continue;

                TryParts(a, b);
                TryParts(b, a);

                float min = (a.Radius + b.Radius) * 0.85f;
                float d = delta.magnitude;
                if (d < min && d > 0.001f)
                {
                    Vector2 push = delta / d * (min - d) * SeparationPush * dt;
                    float total = a.Radius + b.Radius;
                    a.transform.position -= (Vector3)(push * (b.Radius / total));
                    b.transform.position += (Vector3)(push * (a.Radius / total));
                }
            }
        }

        /// <summary>Parts are physical: a jaw must actually reach you. Which way you face matters.</summary>
        void TryParts(Organism attacker, Organism target)
        {
            if (AreFriendly(attacker, target)) return;
            foreach (var part in attacker.Body.Contacts)
            {
                if (part.Cooldown > 0f) continue;
                Vector2 tip = attacker.transform.TransformPoint(part.LocalTip);
                if ((tip - target.Position).sqrMagnitude > target.Radius * target.Radius * 1.2f) continue;

                part.Cooldown = 0.55f;
                float scale = attacker.Radius;
                bool jaw = part.Kind == PartKind.Jaw;
                float damage = (jaw ? attacker.Traits.Bite : attacker.Traits.Thorns * 0.5f) * scale;
                if (damage <= 0f) continue;
                target.TakeHit(damage, attacker);
                if (jaw) attacker.Body.Snap();
                ImpactFx(tip, target, damage, jaw);
            }
        }

        static bool AreFriendly(Organism a, Organism b)
        {
            if (a.IsPlayer) return b.Species.Attitude >= Attitude.Friendly;
            if (b.IsPlayer) return !a.Species.IsHostile || a.Calm > 0f;
            return a.Species == b.Species || (a.Species.IsAlly && !b.Species.IsHostile);
        }

        void ImpactFx(Vector2 at, Organism target, float damage, bool chomp)
        {
            _bursts.Emit(at, 6 + (int)damage / 2, Color.Lerp(target.Genome.Primary, Palette.Rose, 0.4f), 5f, 0.2f, 0.45f);
            bool involvesPlayer = target.IsPlayer || target.LastHitByPlayer;
            if (!involvesPlayer) return;
            Sfx.Play(chomp ? Sound.Chomp : Sound.Thud, target.IsPlayer ? 1f : 0.7f);
            _hud.Float(at, Mathf.RoundToInt(damage).ToString(), target.IsPlayer ? Palette.Rose : Palette.Text);
            _rig.Shake(target.IsPlayer ? 0.32f : 0.16f);
            _rig.HitStop(target.IsPlayer ? 0.07f : 0.035f);
            if (target.IsPlayer)
            {
                _rig.Pulse(0.4f);
                Sfx.Play(Sound.Hurt, 0.6f);
            }
        }

        void ResolveFeeding()
        {
            foreach (var o in _organisms)
            {
                float r = o.Radius * 1.25f;
                for (int i = _foods.Count - 1; i >= 0; i--)
                {
                    var f = _foods[i];
                    if (!CanEat(o, f) || (f.Position - o.Position).sqrMagnitude > r * r) continue;
                    Feed(o, f);
                    UnityEngine.Object.Destroy(f.gameObject);
                    _foods.RemoveAt(i);
                }
            }
        }

        void Feed(Organism o, Food f)
        {
            bool plant = f.Kind == FoodKind.Plant;
            o.Heal(plant ? PlantHeal : MeatHeal);
            o.Body.Jelly.Punch(0.35f);
            if (!o.IsPlayer) return;

            int biomass = Mathf.RoundToInt(plant ? PlantBiomass : MeatBiomass);
            if (plant) _session.Lineage.PlantsEaten++;
            else _session.Lineage.MeatEaten++;
            BiomassEarned?.Invoke(biomass);
            o.Body.Snap();
            _bursts.Emit(f.Position, 6, plant ? Palette.PlantFood : Palette.MeatFood, 3f, 0.16f, 0.4f);
            _hud.Float(f.Position, $"+{biomass}", Palette.Mint, plant ? 26 : 34);
            Sfx.Play(plant ? Sound.Pop : Sound.Slurp, 0.7f, plant ? Mathf.Lerp(0.9f, 1.4f, Mathf.PingPong(Time.time * 2f, 1f)) : 1f);
        }

        void TickClouds(float dt)
        {
            _cloudTick -= dt;
            bool damaging = _cloudTick <= 0f;
            if (damaging) _cloudTick = 0.4f;
            for (int i = _clouds.Count - 1; i >= 0; i--)
            {
                var c = _clouds[i];
                if (c.Expired)
                {
                    UnityEngine.Object.Destroy(c.gameObject);
                    _clouds.RemoveAt(i);
                    continue;
                }
                if (!damaging) continue;
                foreach (var o in _organisms)
                {
                    if (o == c.Owner || c.Owner == null) continue;
                    if (Vector2.Distance(c.transform.position, o.Position) < c.CloudRadius + o.Radius)
                    {
                        o.TakeHit(c.Dps * 0.4f, c.Owner);
                        _bursts.Emit(o.Position, 2, new Color(0.65f, 1f, 0.2f), 2f, 0.15f, 0.4f);
                    }
                }
            }
        }

        void ReapTheDead()
        {
            for (int i = _organisms.Count - 1; i >= 0; i--)
            {
                var o = _organisms[i];
                if (o.Vigor > 0f) continue;

                _bursts.Emit(o.Position, 22, o.Genome.Primary, 7f, 0.32f * o.Radius, 0.7f);
                if (o == Player)
                {
                    PlayerDied?.Invoke(o);
                    continue;
                }

                int chunks = Mathf.Clamp(Mathf.RoundToInt(o.Radius * 4f), 2, 7);
                for (int c = 0; c < chunks; c++)
                    SpawnFood(FoodKind.Meat, o.Position + UnityEngine.Random.insideUnitCircle * o.Radius, 1f);

                if (o.LastHitByPlayer)
                {
                    _session.Lineage.Kills++;
                    _session.Species.RecordKill(o.Species);
                    _session.Climate.AddStrain(0.01f);
                    Sfx.Play(Sound.Death, 0.6f, 1.3f);
                    _rig.Shake(0.25f);
                }
                UnityEngine.Object.Destroy(o.gameObject);
                _organisms.RemoveAt(i);
            }
        }
    }
}
