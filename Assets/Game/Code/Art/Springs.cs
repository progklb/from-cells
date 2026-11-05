using UnityEngine;

namespace LongMemory
{
    /// <summary>A damped spring. The single most useful tool for making things feel alive.</summary>
    public struct Spring
    {
        public float Value, Velocity;

        public void Update(float target, float stiffness, float damping, float dt)
        {
            // Sub-step so large timesteps stay stable.
            float step = Mathf.Min(dt, 1f / 60f);
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / Mathf.Max(step, 1e-4f)), 1, 4);
            step = dt / n;
            for (int i = 0; i < n; i++)
            {
                Velocity += (target - Value) * stiffness * step;
                Velocity *= Mathf.Exp(-damping * step);
                Value += Velocity * step;
            }
        }
    }

    /// <summary>
    /// Volume-preserving squash and stretch on a transform.
    /// Punch() it whenever anything happens and things get jelly-like for free.
    /// </summary>
    public sealed class Jelly : MonoBehaviour
    {
        public float Stiffness = 170f;
        public float Damping = 11f;
        public Vector3 BaseScale = Vector3.one;

        Spring _squash;
        Vector3 _stretchAxis = Vector3.right;

        void Awake() => BaseScale = transform.localScale;

        public void Punch(float amount) => _squash.Velocity += amount * 18f;

        /// <summary>Directly push the squash, e.g. proportional to movement speed.</summary>
        public void Lean(float amount) => _squash.Value = Mathf.Lerp(_squash.Value, amount, 0.1f);

        void LateUpdate()
        {
            _squash.Update(0f, Stiffness, Damping, Time.unscaledDeltaTime);
            float s = Mathf.Clamp(_squash.Value, -0.6f, 1.2f);
            float along = 1f + s;
            float across = 1f / Mathf.Sqrt(Mathf.Max(0.2f, along));
            transform.localScale = new Vector3(BaseScale.x * along, BaseScale.y * across, BaseScale.z * across);
        }
    }

    /// <summary>Small easing helpers that show up across the UI and spawn animations.</summary>
    public static class Ease
    {
        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c = 1.70158f;
            float u = t - 1f;
            return 1f + (c + 1f) * u * u * u + c * u * u;
        }

        public static float OutCubic(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 1f - u * u * u;
        }
    }

    /// <summary>Pops an object into existence with overshoot; removes itself once done.</summary>
    public sealed class PopIn : MonoBehaviour
    {
        public float Duration = 0.35f;
        Vector3 _target;
        float _t;

        void Awake()
        {
            _target = transform.localScale;
            transform.localScale = Vector3.zero;
        }

        void Update()
        {
            _t += Time.deltaTime / Duration;
            transform.localScale = _target * Ease.OutBack(_t);
            if (_t >= 1f)
            {
                transform.localScale = _target;
                Destroy(this);
            }
        }
    }
}
