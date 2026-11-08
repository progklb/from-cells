using System;
using System.Collections.Generic;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>The surface's population and its rules: who hits whom, what gets eaten, who dies.</summary>
    public sealed class LandWorld
    {
        const float SeparationPush = 6f;
        static float EatRange => ShoreSettings.Instance.EatRange;
        static float FossilRange => ShoreSettings.Instance.FossilRange;
        static float BaseHit => ShoreSettings.Instance.BaseHit;
        static float ThornReturn => ShoreSettings.Instance.ThornReturn;

        readonly List<Creature> _creatures = new List<Creature>();
        readonly List<Browse> _browse = new List<Browse>();
        readonly List<Carrion> _carrion = new List<Carrion>();
        readonly List<Fossil> _fossils = new List<Fossil>();
        readonly Transform _root;
        readonly GameSession _session;
        readonly Hud _hud;
        readonly CameraRig _rig;

        public WorldField Field { get; }
        public Bursts Bursts { get; }
        public Creature Player { get; set; }
        public IReadOnlyList<Creature> Creatures => _creatures;
        public IReadOnlyList<Fossil> Fossils => _fossils;

        public event Action<int, bool> BiomassEarned;
        public event Action<Creature> PlayerDied;

        public LandWorld(Transform root, GameSession session, WorldField field, Bursts bursts, Hud hud, CameraRig rig)
        {
            _root = root;
            _session = session;
            Field = field;
            Bursts = bursts;
            _hud = hud;
            _rig = rig;
        }

        public void Add(Creature c) => _creatures.Add(c);
        public void Remove(Creature c) => _creatures.Remove(c);
        public void AddBrowse(Browse b) => _browse.Add(b);
        public void AddFossil(Fossil f) => _fossils.Add(f);

        public int CountWild()
        {
            int n = 0;
            foreach (var c in _creatures) if (!c.IsPlayer && !c.IsCompanion) n++;
            return n;
        }

        public void OnPlayerLanded(Vector3 at)
        {
            Bursts.Emit(at + Vector3.up * 0.2f, 12, Palette.Sand, 4f, 0.12f, 0.5f, planar: false);
            Sfx.Play(Sound.Thud, 0.7f);
            _rig.Shake(0.1f);
        }

        public void Tick(float dt, Func<Creature, float> slowFor, float regrowRate)
        {
            for (int i = 0; i < _creatures.Count; i++)
            {
                var c = _creatures[i];
                c.Tick(dt, this, slowFor(c));
                if (c.Attacking) ResolveAttack(c);
            }
            Separate(dt);
            foreach (var b in _browse) b.Tick(dt, regrowRate);
            if (Player != null) FeedPlayer();
            for (int i = _carrion.Count - 1; i >= 0; i--)
            {
                if (!_carrion[i].Spent) continue;
                UnityEngine.Object.Destroy(_carrion[i].gameObject);
                _carrion.RemoveAt(i);
            }
            ReapTheDead();
        }

        /// <summary>Removes wildlife that has wandered far from the player, to be replaced nearer.</summary>
        public void Cull(Vector3 center, float range)
        {
            float r2 = range * range;
            for (int i = _creatures.Count - 1; i >= 0; i--)
            {
                var c = _creatures[i];
                if (c.IsPlayer || c.IsCompanion || (c.Position - center).sqrMagnitude <= r2) continue;
                UnityEngine.Object.Destroy(c.gameObject);
                _creatures.RemoveAt(i);
            }
        }

        void Separate(float dt)
        {
            for (int i = 0; i < _creatures.Count; i++)
            for (int j = i + 1; j < _creatures.Count; j++)
            {
                var a = _creatures[i];
                var b = _creatures[j];
                Vector3 d = b.Position - a.Position;
                d.y = 0f;
                float min = (a.Size + b.Size) * 1.1f;
                float mag = d.magnitude;
                if (mag >= min || mag < 0.001f) continue;
                Vector3 push = d / mag * (min - mag) * SeparationPush * dt * 0.5f;
                a.Nudge(-push);
                b.Nudge(push);
            }
        }

        void ResolveAttack(Creature attacker)
        {
            foreach (var target in _creatures)
            {
                if (target == attacker || !Hostile(attacker, target)) continue;
                Vector3 to = target.Position - attacker.Position;
                to.y = 0f;
                float reach = attacker.Reach + target.Size;
                if (to.sqrMagnitude > reach * reach) continue;
                if (Vector3.Dot(to.normalized, attacker.Facing) < 0.25f) continue;

                float damage = (attacker.Traits.Bite + attacker.Traits.Thorns * 0.4f + BaseHit) * attacker.Size * DamageScale(attacker);
                target.TakeHit(damage, attacker);
                if (target.Traits.Thorns > 0f) attacker.TakeHit(target.Traits.Thorns * ThornReturn, target);
                ImpactFx(attacker, target, damage);
            }
        }

        static float DamageScale(Creature c) => c.IsPlayer ? 1f : 0.28f;

        static bool Hostile(Creature a, Creature b)
        {
            if (a.IsCompanion && b.IsPlayer) return false;
            if (a.IsPlayer && b.IsCompanion) return false;
            if (a.IsPlayer || b.IsPlayer) return true;
            return a.Species != b.Species;
        }

        void ImpactFx(Creature attacker, Creature target, float damage)
        {
            Vector3 at = target.Position + Vector3.up * target.Rig.RideHeight;
            Bursts.Emit(at, 8 + (int)damage / 2, Color.Lerp(target.Genome.Primary, Palette.Rose, 0.5f), 6f, 0.13f * target.Size, 0.45f, planar: false);
            if (!attacker.IsPlayer && !target.IsPlayer) return;
            _hud.Float(at, Mathf.RoundToInt(damage).ToString(), target.IsPlayer ? Palette.Rose : Palette.Text);
            Sfx.Play(Sound.Chomp, target.IsPlayer ? 1f : 0.8f);
            _rig.Shake(target.IsPlayer ? 0.3f : 0.14f);
            _rig.HitStop(target.IsPlayer ? 0.06f : 0.035f);
            if (target.IsPlayer)
            {
                _rig.Pulse(0.3f);
                Sfx.Play(Sound.Hurt, 0.5f);
            }
        }

        void FeedPlayer()
        {
            Vector3 p = Player.Position;
            if (Player.Traits.EatsPlants)
            {
                foreach (var b in _browse)
                {
                    if (!b.Ripe || Flat(b.Position, p) > EatRange) continue;
                    b.Strip();
                    Fed(b.Position + Vector3.up, 2, 10f, Palette.PlantFood, true);
                    _session.Lineage.PlantsEaten++;
                }
            }
            if (Player.Traits.EatsMeat)
            {
                for (int i = _carrion.Count - 1; i >= 0; i--)
                {
                    var c = _carrion[i];
                    if (Flat(c.Position, p) > EatRange) continue;
                    Fed(c.Position, 4, 18f, Palette.MeatFood, false);
                    _session.Lineage.MeatEaten++;
                    UnityEngine.Object.Destroy(c.gameObject);
                    _carrion.RemoveAt(i);
                }
            }
            for (int i = _fossils.Count - 1; i >= 0; i--)
            {
                var f = _fossils[i];
                if (Flat(f.Position, p) > FossilRange) continue;
                _hud.Log("Fossil: " + f.Epitaph);
                _session.Chronicle.Write("Unearthed: " + f.Epitaph);
                if (f.Ancient) Unearth();
                Fed(f.Position + Vector3.up, 5, 0f, Palette.Violet, false);
                Sfx.Play(Sound.Sparkle, 0.7f);
                UnityEngine.Object.Destroy(f.gameObject);
                _fossils.RemoveAt(i);
            }
        }

        /// <summary>An ancient form teaches the line one adaptation it never found in the water.</summary>
        void Unearth()
        {
            var learned = _session.Lineage.DiscoverAny(_session.Rng);
            if (!learned.HasValue)
            {
                _hud.Log("Nothing in it your line doesn't already know.");
                return;
            }
            string name = PartCatalog.Info(learned.Value).CreatureName;
            _hud.Log($"DISCOVERY. {name}. Evolve it at the nest.");
            _hud.Banner(name, "Remembered from the rock");
            _session.Chronicle.Write($"The line remembered the {name.ToLowerInvariant()}.");
            Sfx.Play(Sound.Levelup, 0.6f);
        }

        void Fed(Vector3 at, int biomass, float heal, Color color, bool plant)
        {
            Player.Heal(heal);
            Player.Rig.Snap();
            Player.Rig.Punch(1f);
            Bursts.Emit(at, 10, color, 4f, 0.12f, 0.5f, planar: false);
            _hud.Float(at, "+" + biomass, Palette.Mint, 24);
            Sfx.Play(plant ? Sound.Pop : Sound.Slurp, 0.7f);
            BiomassEarned?.Invoke(biomass, plant);
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        void ReapTheDead()
        {
            for (int i = _creatures.Count - 1; i >= 0; i--)
            {
                var c = _creatures[i];
                if (c.Vigor > 0f) continue;

                Vector3 at = c.Position + Vector3.up * c.Rig.RideHeight;
                Bursts.Emit(at, 26, c.Genome.Primary, 8f, 0.2f * c.Size, 0.8f, planar: false);
                if (c == Player)
                {
                    PlayerDied?.Invoke(c);
                    continue;
                }
                _carrion.Add(Carrion.Spawn(_root, c.Position, c.Size));
                if (c.LastHitByPlayer)
                {
                    _session.Lineage.Kills++;
                    _session.Species.RecordKill(c.Species);
                    _session.Climate.AddStrain(0.015f);
                    BiomassEarned?.Invoke(3, false);
                    Sfx.Play(Sound.Death, 0.6f, 1.2f);
                    _rig.Shake(0.22f);
                }
                UnityEngine.Object.Destroy(c.gameObject);
                _creatures.RemoveAt(i);
            }
        }
    }
}
