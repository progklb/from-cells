using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// One wild creature in the tide, wearing one of the bodies of the wild at its own size. Prey flee from
    /// you once you could eat them, peers keep to themselves, and hunters come for you once they are big
    /// enough, from further off if their species bears a grudge and less readily if you carry a lure. A
    /// hunter with nothing better to do chases smaller creatures.
    /// </summary>
    public sealed class Denizen : MonoBehaviour
    {
        public enum Role { Prey, Peer, Hunter }

        static JourneySettings Tuning => JourneySettings.Instance;

        Vector3 _velocity;
        float _heading, _wander, _seed, _cool, _stun, _afraid, _bob;
        Transform _holder;
        HuntPatience _patience;

        public LifeForm Form { get; private set; }
        public FormBody Body { get; private set; }
        public float Size { get; private set; }
        public Role Kind { get; private set; }
        public Species Species { get; private set; }
        public float Health { get; set; }
        public Color Colour { get; private set; }
        public Vector3 Centre => _holder.position;
        /// <summary>Seconds before the player can ram this creature again.</summary>
        public float Guard { get; set; }
        public bool Afraid => _afraid > 0f;
        /// <summary>A hunter that has given up on you, for now.</summary>
        public bool Resting => _patience.Resting;
        /// <summary>True for the one frame in which a hunter gives up the chase.</summary>
        public bool GaveUp { get; private set; }
        /// <summary>A hunter that is after you right now.</summary>
        public bool Chasing { get; private set; }

        public static Denizen Create(Transform parent, LifeForm form, float size, Role role, Species species, Vector3 at, Color tint)
        {
            var go = new GameObject("Denizen");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var d = go.AddComponent<Denizen>();
            d.Form = form;
            d.Size = size;
            d.Kind = role;
            d.Species = species;
            d.Colour = Color.Lerp(form.Body, tint, 0.35f);
            d.Health = form.Vigor * 0.6f;
            d._holder = new GameObject("Body").transform;
            d._holder.SetParent(go.transform, false);
            d._holder.localScale = Vector3.one * size;
            d.Body = FormBody.Create(d._holder, form, d.Colour, Color.Lerp(form.Accent, tint, 0.2f));
            d._heading = Random.Range(0f, 360f);
            d._wander = d._heading * Mathf.Deg2Rad;
            d._seed = Random.Range(0f, 100f);
            d._bob = Random.Range(0f, 6f);
            d._patience = new HuntPatience(new System.Random(Random.Range(0, int.MaxValue)));
            return d;
        }

        /// <summary>Stuns and shoves the creature, as when a claw hits it.</summary>
        public void Knock(Vector3 push, float stun)
        {
            _velocity += push;
            _stun = Mathf.Max(_stun, stun);
            _afraid = Mathf.Max(_afraid, 2f);
            Body.Flash(1f);
            Body.Punch(-0.5f);
        }

        /// <summary>Makes it bolt away from the player for a while.</summary>
        public void Frighten(float seconds) => _afraid = Mathf.Max(_afraid, seconds);

        /// <summary>Moves and thinks for one frame. Returns true if it bites the player this frame.</summary>
        public bool Tick(float dt, Wanderer player, TideLand land, Denizen quarry = null)
        {
            _cool -= dt;
            Guard -= dt;
            _stun -= dt;
            _afraid -= dt;
            float speed = Form.Speed * Size * Tuning.WildPace;
            var pos = transform.position;

            _wander += (Mathf.PerlinNoise(_seed, Time.time * 0.35f) - 0.5f) * 5f * dt;
            Vector3 desire = new Vector3(Mathf.Sin(_wander), 0f, Mathf.Cos(_wander)) * speed * 0.45f;

            bool bites = false;
            var to = player.Position - pos;
            to.y = 0f;
            float dist = to.magnitude;
            float sense = Tuning.Sense * Size;
            if (Kind == Role.Hunter && Species != null && Species.IsHostile) sense *= Tuning.GrudgeSense;
            if (Kind == Role.Hunter) sense *= 1f - Mathf.Clamp01(player.Kit.Traits.Charm * Tuning.CharmStealth);
            bool hunter = Kind == Role.Hunter;
            bool threat = hunter && SizeRules.Threatens(Size, player.Size) && !_patience.Resting;
            // In water too shallow for it, you are out of its reach, and it soon loses interest.
            bool stranded = hunter && !land.DeepEnough(player.Position, Size);
            Chasing = threat && player.Alive && _afraid <= 0f && dist < sense;
            GaveUp = hunter && _patience.Tick(dt, Chasing, stranded);
            if (GaveUp) TurnAway(to);

            if (player.Alive && dist < sense)
            {
                if (_afraid > 0f || SizeRules.CanEat(player.Size, Size)) desire = -to / Mathf.Max(dist, 0.001f) * speed * 1.15f;
                else if (threat) desire = to / Mathf.Max(dist, 0.001f) * speed * 1.2f;
            }
            else if (_afraid > 0f) desire = -to / Mathf.Max(dist, 0.001f) * speed;
            else if (quarry != null)
            {
                var chase = quarry.transform.position - pos;
                chase.y = 0f;
                desire = chase.normalized * speed * 1.1f;
            }

            if (_stun > 0f) desire *= 0.15f;
            _velocity = Vector3.Lerp(_velocity, desire, 1f - Mathf.Exp(-dt * 3f));

            if (threat && player.Alive && _afraid <= 0f && _stun <= 0f && _cool <= 0f && dist < (Size + player.Size) * 0.42f)
            {
                _cool = Tuning.BiteCooldown;
                _velocity += to / Mathf.Max(dist, 0.001f) * speed * 0.8f;
                Body.Snap();
                Body.Punch(0.6f);
                bites = true;
                if (_patience.Lunged())
                {
                    GaveUp = true;
                    TurnAway(to);
                }
            }

            var next = pos + _velocity * dt;
            bool wet = land.IsWater(next);
            // Hunters keep to water deep enough for them; the shallows stop them as the shore stops a swimmer.
            bool blocked = (!Form.CanWalk && !wet) || (hunter && !land.DeepEnough(next, Size) && land.DeepEnough(pos, Size));
            if (blocked)
            {
                _velocity = -_velocity * 0.5f;
                _wander += Mathf.PI;
                next = pos;
                wet = true;
            }
            transform.position = land.Surface(next);

            float v = _velocity.magnitude;
            if (v > Size * 0.1f)
                _heading = Mathf.MoveTowardsAngle(_heading, Mathf.Atan2(_velocity.x, _velocity.z) * Mathf.Rad2Deg, Form.TurnRate * 0.7f * dt);
            _bob += dt * 2f;
            float hover = wet ? Size * (0.18f + Mathf.Sin(_bob) * 0.05f) : 0f;
            _holder.localPosition = Vector3.up * (Size * Body.Stance + hover);
            _holder.localRotation = Quaternion.Euler(0f, _heading, 0f);
            Body.Animate(dt, v / Mathf.Max(0.001f, speed));
            return bites;
        }

        /// <summary>Gives up the chase: it turns and swims off the way it was facing away from you.</summary>
        void TurnAway(Vector3 toPlayer)
        {
            _wander = Mathf.Atan2(-toPlayer.x, -toPlayer.z);
            _afraid = Mathf.Max(_afraid, 3f);
        }
    }
}
