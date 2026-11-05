using UnityEngine;

namespace LongMemory
{
    /// <summary>What a brain wants to do this frame.</summary>
    public struct CellIntent
    {
        public Vector2 Move;
        public Vector2 Look;
        public bool Dash;
    }

    /// <summary>A living cell. Player and wild cells are identical apart from their brain.</summary>
    public sealed class Organism : MonoBehaviour
    {
        const float BaseSpeed = 5.2f;
        const float Acceleration = 7f;
        const float DashImpulse = 15f;
        const float DashCooldown = 1.1f;

        public Genome Genome { get; private set; }
        public Species Species { get; private set; }
        public Traits Traits;
        public CellBody Body { get; private set; }
        public ICellBrain Brain;
        public float Radius { get; private set; } = 1f;
        public float Vigor;
        public float MaxVigor;
        public Vector2 Velocity;
        public bool IsPlayer => Species == null;
        /// <summary>Set by Pulse to freeze aggression for a moment.</summary>
        public float Calm;
        /// <summary>Seconds of invulnerability, e.g. just after hatching.</summary>
        public float Grace;
        public bool LastHitByPlayer;
        public Organism LastAttacker;
        /// <summary>A wild cell only rewards the first kindness.</summary>
        public bool Pulsed;

        float _dashTimer, _spin;

        public Vector2 Position => transform.position;
        public Vector2 Forward => transform.right;
        public bool DashedThisFrame { get; private set; }

        public static Organism Spawn(Transform parent, Genome genome, Species species, Traits traits, float radius, ICellBrain brain, Vector2 pos, float z)
        {
            var go = new GameObject(species?.Name ?? "Player");
            go.transform.SetParent(parent, false);
            var o = go.AddComponent<Organism>();
            o.Genome = genome;
            o.Species = species;
            o.Traits = traits;
            o.Brain = brain;
            o.Body = CellBody.Create(go.transform, genome, species != null && species.IsHostile);
            go.transform.position = new Vector3(pos.x, pos.y, z);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            o.SetRadius(radius);
            o.MaxVigor = o.Vigor = 10f + 30f * radius * radius;
            return o;
        }

        public void SetRadius(float radius)
        {
            Radius = radius;
            transform.localScale = Vector3.one * radius;
        }

        public void Rebuild(Genome genome, Traits traits)
        {
            Genome = genome;
            Traits = traits;
            Body.Rebuild(genome, false);
        }

        /// <summary>Advances motion and animation; slowFactor comes from the planet's mood.</summary>
        public void Tick(float dt, PoolWorld world, float slowFactor)
        {
            var intent = Brain.Think(this, world, dt);
            _dashTimer -= dt;
            Calm = Mathf.Max(0f, Calm - dt);
            Grace = Mathf.Max(0f, Grace - dt);
            foreach (var c in Body.Contacts) c.Cooldown -= dt;

            float maxSpeed = BaseSpeed * Traits.Speed * slowFactor;
            Vector2 desired = Vector2.ClampMagnitude(intent.Move, 1f) * maxSpeed;
            Velocity = Vector2.MoveTowards(Velocity, desired, Acceleration * maxSpeed * dt * 0.4f);

            DashedThisFrame = false;
            if (intent.Dash && _dashTimer <= 0f)
            {
                _dashTimer = DashCooldown;
                Vector2 dir = intent.Move.sqrMagnitude > 0.01f ? intent.Move.normalized : Forward;
                Velocity += dir * DashImpulse * Mathf.Lerp(0.7f, 1f, Traits.Speed - 0.5f);
                Body.Jelly.Punch(1f);
                DashedThisFrame = true;
            }

            // Bleed off above-max speed from dashes smoothly.
            if (Velocity.magnitude > maxSpeed) Velocity = Vector2.Lerp(Velocity, Velocity.normalized * maxSpeed, dt * 3f);

            Vector3 p = transform.position + (Vector3)(Velocity * dt);
            transform.position = p;

            float speed01 = Mathf.Clamp01(Velocity.magnitude / (BaseSpeed * 1.5f));
            if (Velocity.sqrMagnitude > 0.05f)
            {
                float target = Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg;
                float angle = Mathf.MoveTowardsAngle(transform.eulerAngles.z, target, (240f + Traits.Speed * 180f) * dt);
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
            Body.Animate(dt, speed01, intent.Look);
        }

        public void TakeHit(float amount, Organism attacker)
        {
            if (Grace > 0f) return;
            Vigor -= amount * (1f - Traits.Armor);
            LastAttacker = attacker;
            if (attacker != null && attacker.IsPlayer) LastHitByPlayer = true;
            Body.Flash();
        }

        public void Heal(float amount) => Vigor = Mathf.Min(MaxVigor, Vigor + amount);
    }
}
