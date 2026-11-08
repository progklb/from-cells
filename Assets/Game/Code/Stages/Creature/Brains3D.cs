using UnityEngine;
using UnityEngine.InputSystem;
using Core;

namespace LongMemory
{
    /// <summary>Camera-relative WASD. Attack, jump, and the rest are polled here too.</summary>
    public sealed class PlayerCreatureBrain : ICreatureBrain
    {
        readonly Camera _camera;
        public PlayerCreatureBrain(Camera camera) => _camera = camera;

        public CreatureIntent Think(Creature self, LandWorld world, float dt)
        {
            var i = new CreatureIntent();
            var kb = Keyboard.current;
            if (kb != null)
            {
                float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                float z = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                Vector3 f = _camera.transform.forward;
                f.y = 0f;
                f.Normalize();
                Vector3 r = new Vector3(f.z, 0f, -f.x);
                i.Move = f * z + r * x;
                i.Jump = kb.spaceKey.wasPressedThisFrame;
            }
            var mouse = Mouse.current;
            if (mouse != null) i.Attack = mouse.leftButton.wasPressedThisFrame && !Ui.PointerOverUi;
            return i;
        }
    }

    /// <summary>
    /// Wild behaviour, driven by niche and by what the species remembers about you.
    /// A companion follows and fights; a grudge attacks on sight; the rest get on with living.
    /// </summary>
    public sealed class WildCreatureBrain : ICreatureBrain
    {
        const float ScanInterval = 0.4f;
        static float BaseSight => ShoreSettings.Instance.WildSight;
        static float FollowDistance => ShoreSettings.Instance.FollowDistance;

        Creature _target;
        Vector3 _flee, _wander;
        float _scan, _wanderTimer;
        bool _fleeing;

        public CreatureIntent Think(Creature self, LandWorld world, float dt)
        {
            _scan -= dt;
            if (_scan <= 0f)
            {
                _scan = ScanInterval * Random.Range(0.8f, 1.2f);
                Scan(self, world);
            }

            var i = new CreatureIntent();
            if (self.Calm > 0f)
            {
                i.Move = Vector3.zero;
                return i;
            }

            Vector3 p = self.Position;
            if (_fleeing)
            {
                i.Move = (p - _flee).normalized;
            }
            else if (_target != null)
            {
                Vector3 to = _target.Position - p;
                to.y = 0f;
                i.Move = to.normalized;
                i.Attack = to.magnitude < self.Reach + _target.Size * 0.5f;
            }
            else if (self.IsCompanion && world.Player != null)
            {
                Vector3 to = world.Player.Position - p;
                to.y = 0f;
                if (to.magnitude > FollowDistance) i.Move = to.normalized;
            }
            else
            {
                _wanderTimer -= dt;
                if (_wanderTimer <= 0f)
                {
                    _wanderTimer = Random.Range(2f, 6f);
                    var c = Random.insideUnitCircle;
                    _wander = Random.value < 0.35f ? Vector3.zero : new Vector3(c.x, 0f, c.y).normalized * 0.4f;
                }
                i.Move = _wander;
            }
            return i;
        }

        void Scan(Creature self, LandWorld world)
        {
            _target = null;
            _fleeing = false;
            float sight = BaseSight * self.Traits.Sight;
            float best = float.MaxValue;
            bool armed = self.Traits.Bite > 0f || self.Traits.Thorns > 0f;
            var kin = self.Species;

            // Retaliation overrides everything for those able to fight back.
            if (self.LastAttacker != null && self.LastAttacker.Vigor > 0f && armed)
            {
                _target = self.LastAttacker;
                return;
            }
            if (self.LastAttacker != null && !armed && self.LastAttacker.Vigor > 0f)
            {
                _fleeing = true;
                _flee = self.LastAttacker.Position;
                return;
            }

            foreach (var other in world.Creatures)
            {
                if (other == self || other.Vigor <= 0f) continue;
                float d = Vector3.Distance(self.Position, other.Position);
                if (d > sight) continue;

                if (other.IsPlayer)
                {
                    if (kin.IsHostile && armed && !self.IsCompanion && d < best)
                    {
                        best = d;
                        _target = other;
                    }
                    else if (kin.Attitude == Attitude.Grudge && !armed && d < sight * 0.5f)
                    {
                        _fleeing = true;
                        _flee = other.Position;
                    }
                    continue;
                }
                if (other.Species == kin) continue;

                if (self.IsCompanion)
                {
                    if (other.Species.IsHostile && armed && d < best)
                    {
                        best = d;
                        _target = other;
                    }
                    continue;
                }
                if (kin.Niche == Niche.Grazer && other.Species.Niche == Niche.Hunter && d < sight * 0.45f)
                {
                    _fleeing = true;
                    _flee = other.Position;
                }
                else if (kin.Niche == Niche.Hunter && other.Species.Niche == Niche.Grazer && other.Size < self.Size && d < sight * 0.6f && d < best)
                {
                    best = d;
                    _target = other;
                }
            }
        }
    }
}
