using UnityEngine;

namespace LongMemory
{
    /// <summary>What a land brain wants this frame.</summary>
    public struct CreatureIntent
    {
        public Vector3 Move;
        public bool Attack;
        public bool Jump;
    }

    public interface ICreatureBrain
    {
        CreatureIntent Think(Creature self, LandWorld world, float dt);
    }

    /// <summary>A living animal on the surface. The player is the same class with a different brain.</summary>
    public sealed class Creature : MonoBehaviour
    {
        static float BaseSpeed => ShoreSettings.Instance.BaseSpeed;
        static float LeglessPenalty => ShoreSettings.Instance.LeglessPenalty;
        static float WaterPenalty => ShoreSettings.Instance.WaterPenalty;
        static float Acceleration => ShoreSettings.Instance.Acceleration;
        static float TurnRate => ShoreSettings.Instance.TurnRate;
        static float AttackCooldown => ShoreSettings.Instance.AttackCooldown;
        static float LungeSpeed => ShoreSettings.Instance.LungeSpeed;
        static float JumpSpeed => ShoreSettings.Instance.JumpSpeed;
        static float Gravity => ShoreSettings.Instance.Gravity;

        public Genome Genome { get; private set; }
        public Species Species { get; private set; }
        public Traits Traits;
        public CreatureRig Rig { get; private set; }
        public ICreatureBrain Brain;
        public float Size { get; private set; }
        public float Vigor, MaxVigor;
        public Vector3 Facing = Vector3.forward;
        public Vector3 Velocity;
        public float Calm;
        public float Grace;
        public bool LastHitByPlayer;
        public Creature LastAttacker;
        /// <summary>A befriended animal that travels with you.</summary>
        public bool IsCompanion;

        float _lift, _liftVelocity, _attackTimer;
        Vector3 _position;
        IGround _ground;

        public Vector3 Position => _position;
        public bool IsPlayer => Species == null;
        public float Reach => Size * 1.9f;
        public bool Attacking { get; private set; }

        public static Creature Spawn(Transform parent, Genome genome, Species species, Traits traits, float size, IGround ground, Vector3 at, ICreatureBrain brain)
        {
            var go = new GameObject(species?.Name ?? "Player");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Creature>();
            c.Genome = genome;
            c.Species = species;
            c.Traits = traits;
            c.Size = size;
            c.Brain = brain;
            c._ground = ground;
            c._position = at;
            c.Facing = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            c.MaxVigor = c.Vigor = 25f + 40f * size * size;
            c.Rig = CreatureRig.Create(go.transform, genome, ground, size, at, c.Facing);
            return c;
        }

        public void Rebuild(Genome genome, Traits traits)
        {
            Genome = genome;
            Traits = traits;
            Rig.Rebuild(genome, _ground, Size, _position, Facing);
        }

        public void Teleport(Vector3 at)
        {
            _position = at;
            Velocity = Vector3.zero;
            Rig.Rebuild(Genome, _ground, Size, at, Facing);
        }

        public void Tick(float dt, LandWorld world, float slow)
        {
            var intent = Brain.Think(this, world, dt);
            Calm = Mathf.Max(0f, Calm - dt);
            Grace = Mathf.Max(0f, Grace - dt);
            _attackTimer -= dt;

            float speed = BaseSpeed * Traits.Speed * slow * (Rig.Legless ? LeglessPenalty : 1f);
            if (world.Field.IsWater(_position.x, _position.z)) speed *= WaterPenalty;
            Vector3 desired = Vector3.ClampMagnitude(intent.Move, 1f) * speed;
            Velocity = Vector3.MoveTowards(Velocity, desired, Acceleration * dt);

            Attacking = false;
            if (intent.Attack && _attackTimer <= 0f)
            {
                _attackTimer = AttackCooldown;
                Attacking = true;
                Velocity += Facing * LungeSpeed;
                Rig.Snap();
                Rig.Punch(1.4f);
            }

            if (intent.Jump && _lift <= 0f)
            {
                _liftVelocity = JumpSpeed;
                Rig.Punch(1.2f);
            }
            if (_lift > 0f || _liftVelocity > 0f)
            {
                _liftVelocity -= Gravity * dt;
                _lift += _liftVelocity * dt;
                if (_lift <= 0f)
                {
                    _lift = 0f;
                    _liftVelocity = 0f;
                    Rig.Punch(-1.6f);
                    if (IsPlayer) world.OnPlayerLanded(_position);
                }
            }

            _position += Velocity * dt;
            _position = WorldField.Clamp(_position);
            _position.y = _ground.Height(_position.x, _position.z);

            Vector3 flat = new Vector3(Velocity.x, 0f, Velocity.z);
            if (flat.sqrMagnitude > 0.05f)
                Facing = Vector3.Slerp(Facing, flat.normalized, 1f - Mathf.Exp(-dt * TurnRate)).normalized;

            Rig.Drive(_position, Facing, flat.magnitude, _lift, dt);
        }

        public void Nudge(Vector3 offset) => _position += offset;

        public void TakeHit(float amount, Creature attacker)
        {
            if (Grace > 0f) return;
            Vigor -= amount * (1f - Traits.Armor);
            LastAttacker = attacker;
            if (attacker != null && attacker.IsPlayer) LastHitByPlayer = true;
            Rig.Flash();
        }

        public void Heal(float amount) => Vigor = Mathf.Min(MaxVigor, Vigor + amount);
    }
}
