using Groundwork.Motion;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>
    /// A cell's flexible midline. Instead of turning as one rigid shape, a body bends along its length:
    /// it curves into a turn as if following its own head, ripples as it swims, and gives where it is
    /// knocked, then springs back. The longer the body, the more it bends; a round cell barely does.
    ///
    /// The bend is the sum of a few smooth shapes, each a damped spring, laid sideways across the body
    /// (local +x is forward; u runs from -1 at the tail to +1 at the head):
    ///   curl  — a C: both ends to one side, the shape of a turn;
    ///   kink  — an S: head and tail to opposite sides, the shape of a knock near one end;
    ///   swim  — a wave that travels from head to tail, growing towards the tail.
    /// </summary>
    public sealed class CellSpine
    {
        static float Stiffness => PoolSettings.Instance.Stiffness;
        static float Damping => PoolSettings.Instance.Damping;
        static float MaxCurl => PoolSettings.Instance.MaxCurl;
        static float MaxKink => PoolSettings.Instance.MaxKink;
        /// <summary>How much curl a turn of one radian per second asks for.</summary>
        static float TurnCurl => PoolSettings.Instance.TurnCurl;
        /// <summary>How readily a shove bends the body. Shoves arrive every frame two bodies overlap, so they are scaled by time.</summary>
        static float KnockGain => PoolSettings.Instance.KnockGain;

        Spring _curl, _kink;
        float _swim, _phase, _lastAngle;
        bool _hasAngle;

        /// <summary>Half the body's length in local units: the head is at +HalfLength.</summary>
        public float HalfLength { get; private set; } = 1f;
        /// <summary>0 for a round cell that never bends, up to 1 for the longest bodies.</summary>
        public float Flex { get; private set; }
        /// <summary>True while the body is visibly bent, so the mesh needs updating.</summary>
        public bool Bent => Mathf.Abs(_curl.Value) + Mathf.Abs(_kink.Value) + _swim > 0.002f;

        /// <summary>Fits the spine to a body. genomeLength is the gene value (about 0.9 to 2.2).</summary>
        public void Fit(float halfLength, float genomeLength)
        {
            HalfLength = Mathf.Max(0.1f, halfLength);
            // Even the roundest cell gives a little; long ones are properly supple.
            Flex = Mathf.Lerp(0.2f, 1f, Mathf.InverseLerp(1f, 2f, genomeLength));
        }

        /// <summary>
        /// Advances the springs. angleDegrees is the body's current heading in the world; speed01 its
        /// swimming effort.
        /// </summary>
        public void Tick(float dt, float angleDegrees, float speed01)
        {
            if (dt <= 0f) return;
            float turn = 0f;
            if (_hasAngle) turn = Mathf.DeltaAngle(_lastAngle, angleDegrees) * Mathf.Deg2Rad / dt;
            _lastAngle = angleDegrees;
            _hasAngle = true;

            // Turning left curls the body left: it lies along the curve its head has just swum.
            float curlTarget = Mathf.Clamp(turn * TurnCurl * Flex, -MaxCurl, MaxCurl);
            _curl.Update(curlTarget, Stiffness, Damping, dt);
            _kink.Update(0f, Stiffness * 1.4f, Damping, dt);
            _curl.Value = Mathf.Clamp(_curl.Value, -MaxCurl * 1.25f, MaxCurl * 1.25f);
            _kink.Value = Mathf.Clamp(_kink.Value, -MaxKink, MaxKink);

            float swimTarget = 0.07f * Flex * speed01;
            _swim = Mathf.MoveTowards(_swim, swimTarget, dt * 0.3f);
            _phase += dt * (4f + 7f * speed01);
        }

        /// <summary>
        /// A sideways shove at one point of the body. localPoint is where (in body space), and
        /// localVelocity how hard and which way (body units per second).
        /// </summary>
        public void Knock(Vector2 localPoint, Vector2 localVelocity, float dt)
        {
            float u = Mathf.Clamp(localPoint.x / HalfLength, -1f, 1f);
            float side = localVelocity.y * KnockGain * Flex * dt;
            // Split the shove across the two shapes by how much each moves that point.
            _curl.Velocity += side * CurlShape(u);
            _kink.Velocity += side * KinkShape(u);
        }

        /// <summary>Sideways offset of the midline at u, in local units.</summary>
        float Offset(float u)
        {
            float wave = _swim * Mathf.Lerp(0.35f, 1f, (1f - u) * 0.5f) * Mathf.Sin(2.6f * u + _phase);
            return HalfLength * (_curl.Value * CurlShape(u) + _kink.Value * KinkShape(u)) + wave;
        }

        static float CurlShape(float u) => u * u - 1f / 3f;
        static float KinkShape(float u) => u * u * u - 0.6f * u;

        /// <summary>Where an unbent body-space point sits on the bent body, and how far it has turned (degrees).</summary>
        public Vector2 Map(Vector2 p, out float degrees)
        {
            float u = p.x / HalfLength;
            const float h = 0.02f;
            float slope = (Offset(u + h) - Offset(u - h)) / (2f * h * HalfLength);
            float angle = Mathf.Atan(slope);
            degrees = angle * Mathf.Rad2Deg;
            float s = Mathf.Sin(angle), c = Mathf.Cos(angle);
            // The point keeps its distance from the midline, measured square to the bent midline.
            return new Vector2(p.x - p.y * s, Offset(u) + p.y * c);
        }

        public Vector2 Map(Vector2 p) => Map(p, out _);
    }
}
