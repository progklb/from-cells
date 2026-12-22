using Groundwork.Motion;
using UnityEngine;

namespace Core
{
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
