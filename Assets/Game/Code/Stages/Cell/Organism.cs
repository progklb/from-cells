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
        static float BaseSpeed => PoolSettings.Instance.BaseSpeed;
        static float Acceleration => PoolSettings.Instance.Acceleration;
        static float DashImpulse => PoolSettings.Instance.DashImpulse;
        static float DashCooldown => PoolSettings.Instance.DashCooldown;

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
        /// <summary>A cutscene actor: never culled while the scene needs it.</summary>
        public bool Scripted;

        static float RamWindow => PoolSettings.Instance.RamWindow;

        float _dashTimer, _lastCooldown = 1f, _ramTimer;
        /// <summary>Degrees per second of turn from being knocked, fading quickly.</summary>
        float _spin;

        public Vector2 Position => transform.position;
        public Vector2 Forward => transform.right;
        public bool DashedThisFrame { get; private set; }
        /// <summary>True just after a dash: spines and jaws hit harder, and brittle things break.</summary>
        public bool Ramming => _ramTimer > 0f;
        /// <summary>0 just after dashing, 1 when the jets are ready again.</summary>
        public float DashReady => Traits.CanDash ? 1f - Mathf.Clamp01(_dashTimer / _lastCooldown) : 0f;

        public static Organism Spawn(Transform parent, Genome genome, Species species, Traits traits, float radius, ICellBrain brain, Vector2 pos, float z, float tierScale = 1f)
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
            float rel = radius / tierScale;
            o.MaxVigor = o.Vigor = 10f + 30f * rel * rel;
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

            _ramTimer = Mathf.Max(0f, _ramTimer - dt);
            // Everything in the pool moves in proportion to the current size tier, so growing never feels like slowing down.
            float scale = world.Scale;
            float maxSpeed = BaseSpeed * Traits.Speed * slowFactor * scale;
            Vector2 desired = Vector2.ClampMagnitude(intent.Move, 1f) * maxSpeed;
            Velocity = Vector2.MoveTowards(Velocity, desired, Acceleration * maxSpeed * dt * 0.4f);

            DashedThisFrame = false;
            if (intent.Dash && Traits.CanDash && _dashTimer <= 0f)
            {
                float jets = Mathf.Min(Traits.Jets, 3f);
                _dashTimer = DashCooldown / (1f + 0.25f * (jets - 1f));
                _lastCooldown = _dashTimer;
                _ramTimer = RamWindow;
                Vector2 dir = intent.Move.sqrMagnitude > 0.01f ? intent.Move.normalized : Forward;
                Velocity += dir * DashImpulse * scale * Mathf.Lerp(0.7f, 1f, Traits.Speed - 0.5f) * (1f + 0.3f * (jets - 1f));
                Body.Jelly.Punch(1f);
                DashedThisFrame = true;
            }

            // Bleed off above-max speed from dashes smoothly.
            if (Velocity.magnitude > maxSpeed) Velocity = Vector2.Lerp(Velocity, Velocity.normalized * maxSpeed, dt * 3f);

            Vector3 p = transform.position + (Vector3)((Velocity + world.FlowAt(Position)) * dt);
            transform.position = p;

            float speed01 = Mathf.Clamp01(Velocity.magnitude / (BaseSpeed * 1.5f));
            float heading = transform.eulerAngles.z + _spin * dt;
            _spin *= Mathf.Exp(-dt * 5f);
            if (Velocity.sqrMagnitude > 0.05f)
            {
                float target = Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg;
                // Long bodies come round a little more slowly; the bend shows the rest of the turn.
                float reach = Mathf.Lerp(1f, 0.7f, Mathf.InverseLerp(1f, 2.2f, Genome.Length));
                heading = Mathf.MoveTowardsAngle(heading, target, (240f + Traits.Speed * 180f) * reach * dt);
            }
            transform.rotation = Quaternion.Euler(0f, 0f, heading);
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


        /// <summary>
        /// Something shoved this cell: worldPoint is where, worldVelocity how hard and which way. Its body
        /// gives there, and an off-centre shove turns it a little, as a real knock would.
        /// </summary>
        public void Bump(Vector2 worldPoint, Vector2 worldVelocity)
        {
            Body.Knock(worldPoint, worldVelocity);
            Vector2 arm = (worldPoint - Position) / Mathf.Max(0.01f, Radius);
            float torque = arm.x * worldVelocity.y - arm.y * worldVelocity.x;
            _spin = Mathf.Clamp(_spin + torque / Mathf.Max(0.01f, Radius) * 40f, -240f, 240f);
        }
        public void Heal(float amount) => Vigor = Mathf.Min(MaxVigor, Vigor + amount);
    }
}
