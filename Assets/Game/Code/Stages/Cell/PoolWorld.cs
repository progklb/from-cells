using System;
using System.Collections.Generic;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>How something got hurt. Discoveries listen for these: the line learns from what wounds it.</summary>
    public enum WoundKind { Bite, Thorn, Sting, Toxin, Heat }

    /// <summary>
    /// The population of the pool: who is here, who touches whom, and who dies. Also the physical
    /// pool itself: currents that carry things, formations that block them, and the overall size tier.
    /// </summary>
    public sealed class PoolWorld
    {
        static float PlantHeal => PoolSettings.Instance.PlantHeal;
        static float MeatHeal => PoolSettings.Instance.MeatHeal;
        static float GritHeal => PoolSettings.Instance.GritHeal;
        static float LumenHeal => PoolSettings.Instance.LumenHeal;
        const float SeparationPush = 8f;
        static float RamBonus => PoolSettings.Instance.RamBonus;

        readonly List<Organism> _organisms = new List<Organism>();
        readonly List<Food> _foods = new List<Food>();
        readonly List<ToxinCloud> _clouds = new List<ToxinCloud>();
        readonly List<StingerJelly> _jellies = new List<StingerJelly>();
        readonly List<IObstacle> _obstacles = new List<IObstacle>();
        readonly List<IFlow> _flows = new List<IFlow>();
        readonly List<PoolFeature> _features = new List<PoolFeature>();
        readonly Transform _root;
        readonly GameSession _session;
        readonly Bursts _bursts;
        readonly Hud _hud;
        readonly CameraRig _rig;
        float _cloudTick, _heatNotice;

        public Organism Player { get; set; }
        public IReadOnlyList<Organism> Organisms => _organisms;
        public IReadOnlyList<Food> Foods => _foods;
        public IReadOnlyList<StingerJelly> Jellies => _jellies;
        public IReadOnlyList<PoolFeature> Features => _features;
        public Bursts Bursts => _bursts;
        public Transform Root => _root;
        public GameSession Session => _session;
        /// <summary>The current size tier's scale. Speeds, ranges and new spawns all follow it.</summary>
        public float Scale { get; set; } = 1f;
        /// <summary>The centre of attention (the camera) and how far around it the pool is fully simulated.</summary>
        public Vector2 Focus { get; set; }
        public float ActiveRange { get; set; } = float.MaxValue;

        public bool IsActive(Vector2 p, float pad = 0f) => (p - Focus).sqrMagnitude < (ActiveRange + pad) * (ActiveRange + pad);

        public event Action<Food> PlayerAte;
        public event Action<Organism> PlayerDied;
        /// <summary>The player was hurt, and by what kind of thing.</summary>
        public event Action<WoundKind, Organism> PlayerWounded;
        /// <summary>The player rammed a formation with a dash.</summary>
        public event Action<IObstacle> PlayerRammed;

        public PoolWorld(Transform root, GameSession session, Bursts bursts, Hud hud, CameraRig rig)
        {
            _root = root;
            _session = session;
            _bursts = bursts;
            _hud = hud;
            _rig = rig;
        }

        // ---- Membership ------------------------------------------------------------------

        public void Add(Organism o) => _organisms.Add(o);
        public void Remove(Organism o) => _organisms.Remove(o);
        public void Add(StingerJelly j) => _jellies.Add(j);

        public void Add(PoolFeature f)
        {
            _features.Add(f);
            if (f is IObstacle o) _obstacles.Add(o);
            if (f is IFlow fl) _flows.Add(fl);
        }

        public void Remove(PoolFeature f)
        {
            _features.Remove(f);
            if (f is IObstacle o) _obstacles.Remove(o);
            if (f is IFlow fl) _flows.Remove(fl);
        }

        public Food SpawnFood(FoodKind kind, Vector2 pos, float scale, Species source = null)
        {
            if (IsBlocked(pos, 0.3f * scale)) return null;
            var f = Food.Spawn(_root, kind, pos, scale, source);
            _foods.Add(f);
            return f;
        }

        public int CountWild() => _organisms.Count - (Player != null ? 1 : 0);

        public int CountFood(FoodKind kind)
        {
            int n = 0;
            foreach (var f in _foods) if (f.Kind == kind) n++;
            return n;
        }

        // ---- Queries ---------------------------------------------------------------------


        /// <summary>Whether a thermal vent warms this spot enough to thaw ice.</summary>
        public bool IsWarm(Vector2 at)
        {
            foreach (var f in _features)
                if (f is ThermalVent v && (at - (Vector2)v.transform.position).sqrMagnitude < v.Radius * v.Radius * 2.5f) return true;
            return false;
        }

        /// <summary>A dash cracks the ice off any food it passes close to.</summary>
        public void CrackIce(Vector2 at, float radius)
        {
            foreach (var f in _foods)
                if (f.Frozen && (f.Position - at).sqrMagnitude < radius * radius) f.Thaw(this);
        }
        public Food NearestFood(Organism o, float range)
        {
            Food best = null;
            float bestD = range * range;
            foreach (var f in _foods)
            {
                if (!CanEat(o, f)) continue;
                float d = (f.Position - o.Position).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = f;
                }
            }
            return best;
        }

        public Organism NearestOrganism(Vector2 p, float range)
        {
            Organism best = null;
            float bestD = range * range;
            foreach (var o in _organisms)
            {
                float d = (o.Position - p).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = o;
                }
            }
            return best;
        }

        public Organism NearestOrganismOther(Organism self, float range)
        {
            Organism best = null;
            float bestD = range * range;
            foreach (var o in _organisms)
            {
                if (o == self) continue;
                float d = (o.Position - self.Position).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = o;
                }
            }
            return best;
        }

        public StingerJelly NearestJelly(Vector2 p, float range)
        {
            StingerJelly best = null;
            float bestD = range * range;
            foreach (var j in _jellies)
            {
                float d = (j.Position - p).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = j;
                }
            }
            return best;
        }

        /// <summary>The sum of all currents at a point.</summary>
        public Vector2 FlowAt(Vector2 p)
        {
            Vector2 v = Vector2.zero;
            for (int i = 0; i < _flows.Count; i++) v += _flows[i].FlowAt(p);
            return v;
        }

        public bool IsBlocked(Vector2 p, float pad)
        {
            for (int i = 0; i < _obstacles.Count; i++) if (_obstacles[i].Contains(p, pad)) return true;
            return false;
        }

        // ---- Simulation ------------------------------------------------------------------

        public void Tick(float dt, Func<Organism, float> slowFor)
        {
            for (int i = 0; i < _organisms.Count; i++)
            {
                var o = _organisms[i];
                o.Tick(dt, this, slowFor(o));
                if (o.DashedThisFrame) OnDash(o);
            }
            foreach (var j in _jellies) j.Tick(dt, this);
            foreach (var f in _foods) f.Tick(dt, this);
            for (int i = _features.Count - 1; i >= 0; i--)
                if (IsActive(_features[i].transform.position, 40f * Scale)) _features[i].Tick(dt);
            ResolveTouching(dt);
            ResolveObstacles();
            ResolveJellies();
            ResolveFeeding();
            TickClouds(dt);
            ReapTheDead();
            _heatNotice -= dt;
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
                if (o == Player || o.Scripted || (o.Position - center).sqrMagnitude <= r2) continue;
                UnityEngine.Object.Destroy(o.gameObject);
                _organisms.RemoveAt(i);
            }
            for (int i = _jellies.Count - 1; i >= 0; i--)
            {
                if ((_jellies[i].Position - center).sqrMagnitude <= r2 * 9f) continue;
                UnityEngine.Object.Destroy(_jellies[i].gameObject);
                _jellies.RemoveAt(i);
            }
        }

        /// <summary>Applies damage and reports it, so discoveries can hear about it.</summary>
        public void Wound(Organism target, float amount, Organism attacker, WoundKind kind)
        {
            if (target.Grace > 0f) return;
            target.TakeHit(amount, attacker);
            if (target.IsPlayer) PlayerWounded?.Invoke(kind, attacker);
        }

        /// <summary>Slow, steady harm such as heat. Drains without flinching, and reports now and then.</summary>
        public void Expose(Organism target, float amount, WoundKind kind)
        {
            if (target.Grace > 0f) return;
            target.Vigor -= amount;
            if (!target.IsPlayer || _heatNotice > 0f) return;
            _heatNotice = 1f;
            target.Body.Flash();
            PlayerWounded?.Invoke(kind, null);
        }

        static bool CanEat(Organism o, Food f) => !f.Frozen && Food.CanBeEatenBy(f.Kind, o.Traits);

        void OnDash(Organism o)
        {
            _bursts.Emit(o.Position, 8, Palette.Text, 3f * Scale, 0.2f * o.Radius, 0.45f);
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
                    // Bodies give where they touch: each is shoved by the other's closing speed.
                    Vector2 contact = a.Position + delta / d * a.Radius * (a.Radius / total) * 2f;
                    Vector2 closing = (b.Velocity - a.Velocity) + delta / d * (min - d) * SeparationPush;
                    a.Bump(contact, closing * (b.Radius / total));
                    b.Bump(contact, -closing * (a.Radius / total));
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
                float damage = PartDamage(attacker, part.Kind);
                if (damage <= 0f) continue;
                bool jaw = part.Kind == PartKind.Jaw;
                Wound(target, damage, attacker, jaw ? WoundKind.Bite : WoundKind.Thorn);
                if (jaw) attacker.Body.Snap();
                ImpactFx(tip, target, damage, jaw);
            }
        }

        /// <summary>Vigor and damage are measured relative to the tier, so a fight takes as long at any size. A dash turns spines into a ram.</summary>
        float PartDamage(Organism attacker, PartKind kind)
        {
            float rel = attacker.Radius / Mathf.Max(0.01f, Scale);
            float damage = (kind == PartKind.Jaw ? attacker.Traits.Bite : attacker.Traits.Thorns * 0.5f) * rel;
            if (attacker.Ramming) damage *= RamBonus;
            return damage;
        }

        static bool AreFriendly(Organism a, Organism b)
        {
            if (a.IsPlayer) return b.Species.Attitude >= Attitude.Friendly;
            if (b.IsPlayer) return !a.Species.IsHostile || a.Calm > 0f;
            return a.Species == b.Species || (a.Species.IsAlly && !b.Species.IsHostile);
        }

        void ImpactFx(Vector2 at, Organism target, float damage, bool chomp)
        {
            _bursts.Emit(at, 6 + (int)damage / 2, Color.Lerp(target.Genome.Primary, Palette.Rose, 0.4f), 5f * Scale, 0.2f * Scale, 0.45f);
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

        /// <summary>Formations are solid. A cell that dashes into one strikes it, which is how minerals come loose.</summary>
        void ResolveObstacles()
        {
            if (_obstacles.Count == 0) return;
            foreach (var o in _organisms)
            {
                Vector2 p = o.Position;
                for (int i = 0; i < _obstacles.Count; i++)
                {
                    var ob = _obstacles[i];
                    if (!ob.Resolve(ref p, o.Radius * 0.8f, out Vector2 normal)) continue;
                    // Kill the velocity going into the rock so cells slide along it instead of grinding.
                    float into = Vector2.Dot(o.Velocity, normal);
                    if (into < 0f)
                    {
                        // The body gives where it meets the rock, harder the faster it hit.
                        o.Bump(p - normal * o.Radius, -normal * into);
                        o.Velocity -= normal * into;
                    }
                    if (o.Ramming && ob.Strike(o, this) && o.IsPlayer) PlayerRammed?.Invoke(ob);
                }
                o.transform.position = new Vector3(p.x, p.y, o.transform.position.z);
            }
            foreach (var f in _foods)
            {
                Vector2 p = f.Position;
                bool moved = false;
                for (int i = 0; i < _obstacles.Count; i++) moved |= _obstacles[i].Resolve(ref p, 0.15f * Scale, out _);
                if (moved) f.transform.position = new Vector3(p.x, p.y, 1f);
            }
        }

        void ResolveJellies()
        {
            for (int ji = _jellies.Count - 1; ji >= 0; ji--)
            {
                var jelly = _jellies[ji];
                foreach (var o in _organisms)
                {
                    if (jelly.Stings(o)) Wound(o, jelly.StingDamage, null, WoundKind.Sting);
                    // Cells can fight back: any spine or jaw that reaches the bell does damage.
                    foreach (var part in o.Body.Contacts)
                    {
                        if (part.Cooldown > 0f) continue;
                        Vector2 tip = o.transform.TransformPoint(part.LocalTip);
                        if ((tip - jelly.Position).sqrMagnitude > jelly.Radius * jelly.Radius * 1.2f) continue;
                        part.Cooldown = 0.55f;
                        float damage = PartDamage(o, part.Kind);
                        if (damage <= 0f) continue;
                        jelly.TakeHit(damage, o.IsPlayer);
                        if (part.Kind == PartKind.Jaw) o.Body.Snap();
                        _bursts.Emit(tip, 6, Palette.LumenFood, 4f * Scale, 0.2f * Scale, 0.4f);
                        if (o.IsPlayer)
                        {
                            Sfx.Play(part.Kind == PartKind.Jaw ? Sound.Chomp : Sound.Thud, 0.7f);
                            _hud.Float(tip, Mathf.RoundToInt(damage).ToString(), Palette.Text);
                            _rig.Shake(0.14f);
                        }
                    }
                }
                if (jelly.Vigor > 0f) continue;
                KillJelly(jelly);
                _jellies.RemoveAt(ji);
            }
        }

        void KillJelly(StingerJelly jelly)
        {
            _bursts.Emit(jelly.Position, 26, Palette.LumenFood, 7f * Scale, 0.3f * jelly.Radius, 0.8f);
            for (int i = 0; i < 4; i++) SpawnFood(FoodKind.Lumen, jelly.Position + UnityEngine.Random.insideUnitCircle * jelly.Radius, Scale);
            for (int i = 0; i < 2; i++) SpawnFood(FoodKind.Meat, jelly.Position + UnityEngine.Random.insideUnitCircle * jelly.Radius, Scale);
            if (jelly.KilledByPlayer)
            {
                Sfx.Play(Sound.Death, 0.6f, 1.5f);
                _rig.Shake(0.25f);
            }
            UnityEngine.Object.Destroy(jelly.gameObject);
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
            o.Heal(Heal(f.Kind));
            o.Body.Jelly.Punch(0.35f);
            if (!o.IsPlayer) return;
            o.Body.Snap();
            _bursts.Emit(f.Position, 6, Palette.ForNutrient(f.Nutrient), 3f * Scale, 0.16f * Scale, 0.4f);
            Sfx.Play(f.Kind == FoodKind.Meat ? Sound.Slurp : Sound.Pop, 0.7f, f.Kind == FoodKind.Lumen ? 1.6f : f.Kind == FoodKind.Meat ? 1f : Mathf.Lerp(0.9f, 1.4f, Mathf.PingPong(Time.time * 2f, 1f)));
            PlayerAte?.Invoke(f);
        }

        static float Heal(FoodKind kind)
        {
            switch (kind)
            {
                case FoodKind.Plant: return PlantHeal;
                case FoodKind.Meat: return MeatHeal;
                case FoodKind.Mineral: return GritHeal;
                default: return LumenHeal;
            }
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
                        Wound(o, c.Dps * 0.4f, c.Owner, WoundKind.Toxin);
                        _bursts.Emit(o.Position, 2, new Color(0.65f, 1f, 0.2f), 2f * Scale, 0.15f * Scale, 0.4f);
                    }
                }
                if (c.Owner == null) continue;
                foreach (var j in _jellies)
                    if (Vector2.Distance(c.transform.position, j.Position) < c.CloudRadius + j.Radius) j.TakeHit(c.Dps * 0.4f, c.Owner.IsPlayer);
            }
        }

        void ReapTheDead()
        {
            for (int i = _organisms.Count - 1; i >= 0; i--)
            {
                var o = _organisms[i];
                if (o.Vigor > 0f) continue;

                _bursts.Emit(o.Position, 22, o.Genome.Primary, 7f * Scale, 0.32f * o.Radius, 0.7f);
                if (o == Player)
                {
                    PlayerDied?.Invoke(o);
                    continue;
                }

                // Remains carry the species with them: whoever eats them may learn how that body was built.
                float rel = o.Radius / Scale;
                int chunks = Mathf.Clamp(Mathf.RoundToInt(rel * 4f), 2, 7);
                for (int c = 0; c < chunks; c++)
                    SpawnFood(FoodKind.Meat, o.Position + UnityEngine.Random.insideUnitCircle * o.Radius, Scale, o.Species);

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
