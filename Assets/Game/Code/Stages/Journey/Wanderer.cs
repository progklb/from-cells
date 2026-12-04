using System;
using Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LongMemory
{
    /// <summary>
    /// The player across the whole journey: one creature that changes body but keeps its controls. Moves
    /// relative to the camera (WASD, or hold the left mouse button), uses whichever knacks its forms have
    /// taught it, keeps its vigor, and dries out on land.
    /// </summary>
    public sealed class Wanderer : MonoBehaviour
    {
        static JourneySettings Tuning => JourneySettings.Instance;

        LifeCycle _life;
        TideLand _land;
        Camera _camera;
        Transform _holder, _marker;
        FormBody _body;
        Vector3 _velocity;
        float _heading, _vigor = 1f, _mercy, _dash, _dashCool, _snapCool, _dead, _shownSize, _bob;
        Vector3 _dashDir;

        public event Action<Vector3, Vector3> Snapped;
        public event Action Dashed, Died, Revived;
        public event Action<Vector3> Hurt;

        public static Wanderer Create(Transform parent, LifeCycle life, TideLand land, Camera camera, Vector3 at)
        {
            var go = new GameObject("Wanderer");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<Wanderer>();
            w._life = life;
            w._land = land;
            w._camera = camera;
            w._holder = new GameObject("Body").transform;
            w._holder.SetParent(go.transform, false);
            w._shownSize = life.Size;
            var (marker, _) = Sculpt.Make("Marker", go.transform, TideMeshes.Ring(), Materials.Glow, new Color(Palette.Accent.r, Palette.Accent.g, Palette.Accent.b, 0.35f));
            w._marker = marker.transform;
            w.transform.position = land.Surface(at);
            w.Wear(life.Form);
            return w;
        }

        public FormBody Body => _body;
        public float Size => _life.Size;
        public bool Alive => _dead <= 0f;
        public float Vigor => _vigor;
        public Vector3 Position => transform.position;
        /// <summary>The middle of the body, for effects and contact.</summary>
        public Vector3 Centre => _holder.position;
        public Vector3 Velocity => _velocity;
        public Vector3 Forward => Quaternion.Euler(0f, _heading, 0f) * Vector3.forward;
        public bool InWater { get; private set; } = true;
        /// <summary>0 out of the light, up to 1 at the middle of a sunbeam, if this form can bask.</summary>
        public float Basking { get; private set; }
        /// <summary>While held, the wanderer ignores input: for cutscenes and metamorphosis.</summary>
        public bool Held { get; set; }
        public bool Dashing => _dash > 0f;

        /// <summary>Puts on a new body and returns the old one, detached, for the caller to dissolve.</summary>
        public FormBody Wear(LifeForm form)
        {
            var old = _body;
            if (old != null) old.transform.SetParent(transform.parent, true);
            _body = FormBody.Create(_holder, form);
            _body.transform.localRotation = Quaternion.identity;
            return old;
        }

        public void Mend(float share) => _vigor = Mathf.Clamp01(_vigor + share);

        /// <summary>Takes a hit unless still recovering from the last. Returns whether it landed.</summary>
        public bool Bite(float damage, Vector3 from)
        {
            if (!Alive || _mercy > 0f || DevSettings.God) return false;
            _mercy = Tuning.Mercy;
            _vigor -= damage / Mathf.Max(0.5f, _life.Form.Vigor);
            var away = Flat(transform.position - from).normalized;
            _velocity += away * Size * 6f;
            _body.Flash(1f);
            _body.Punch(-0.6f);
            Hurt?.Invoke(from);
            if (_vigor <= 0f) Die();
            return true;
        }

        void Die()
        {
            _vigor = 0f;
            _dead = Tuning.RespawnDelay;
            _holder.gameObject.SetActive(false);
            Died?.Invoke();
        }

        public void Tick(float dt)
        {
            _mercy -= dt;
            _dashCool -= dt;
            _snapCool -= dt;
            if (!Alive)
            {
                _dead -= dt;
                if (_dead <= 0f) Revive();
                return;
            }

            var form = _life.Form;
            float top = form.Speed * Size * (InWater ? 1f : 0.75f);
            Vector3 wish = Held ? Vector3.zero : ReadMove() * top;

            if (!Held) ReadKnacks(wish);
            if (_dash > 0f)
            {
                _dash -= dt;
                wish = _dashDir * top * Tuning.DashSpeed;
            }

            float k = 1f - Mathf.Exp(-dt / Mathf.Max(0.02f, _dash > 0f ? 0.05f : form.Acceleration));
            _velocity = Vector3.Lerp(_velocity, wish, k);
            Move(dt);

            float speed = _velocity.magnitude;
            if (speed > Size * 0.2f)
            {
                float want = Mathf.Atan2(_velocity.x, _velocity.z) * Mathf.Rad2Deg;
                _heading = Mathf.MoveTowardsAngle(_heading, want, form.TurnRate * dt * (_dash > 0f ? 3f : 1f));
            }

            UpdateVitals(dt);
            Pose(dt, speed / Mathf.Max(0.001f, top));
        }

        void Revive()
        {
            _vigor = 1f;
            _mercy = 2f;
            _velocity = Vector3.zero;
            _holder.gameObject.SetActive(true);
            _body.Punch(1f);
            Revived?.Invoke();
        }

        Vector3 ReadMove()
        {
            var kb = Keyboard.current;
            var cam = _camera.transform;
            Vector3 fwd = Flat(cam.forward).normalized, right = Flat(cam.right).normalized;
            Vector3 move = Vector3.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move += fwd;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move -= fwd;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += right;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move -= right;
            }
            var mouse = Mouse.current;
            if (move == Vector3.zero && mouse != null && mouse.leftButton.isPressed && !PauseMenu.IsOpen && Aim(mouse, out var target))
            {
                var to = Flat(target - transform.position);
                move = to / Mathf.Max(to.magnitude, Size * 2.5f);
            }
            return Vector3.ClampMagnitude(move, 1f);
        }

        bool Aim(Mouse mouse, out Vector3 point)
        {
            var ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
            var plane = new Plane(Vector3.up, transform.position);
            point = default;
            if (!plane.Raycast(ray, out float d)) return false;
            point = ray.GetPoint(d);
            return true;
        }

        void ReadKnacks(Vector3 wish)
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool dash = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame);
            if (dash && _life.Has(Knack.Dash) && _dashCool <= 0f)
            {
                _dash = Tuning.DashTime;
                _dashCool = Tuning.DashCooldown;
                _dashDir = wish.sqrMagnitude > 0.001f ? wish.normalized : Forward;
                _body.Punch(0.8f);
                Dashed?.Invoke();
            }
            bool snap = (mouse != null && mouse.rightButton.wasPressedThisFrame) || (kb != null && kb.fKey.wasPressedThisFrame);
            if (snap && _life.Has(Knack.Snap) && _snapCool <= 0f)
            {
                _snapCool = Tuning.SnapCooldown;
                _body.Snap();
                _velocity += Forward * Size * 4f;
                Snapped?.Invoke(Centre + Forward * Size * 0.6f, Forward);
            }
        }

        void Move(float dt)
        {
            var pos = transform.position;
            var next = pos + _velocity * dt;
            if (!_life.Form.CanWalk && !_land.IsWater(next))
            {
                // Water forms slide along the waterline instead of crossing it.
                var alongX = new Vector3(next.x, 0f, pos.z);
                var alongZ = new Vector3(pos.x, 0f, next.z);
                if (_land.IsWater(alongX)) { next = alongX; _velocity.z = 0f; }
                else if (_land.IsWater(alongZ)) { next = alongZ; _velocity.x = 0f; }
                else { next = pos; _velocity = -_velocity * 0.3f; }
            }
            // The open sea beyond the pool is too cold and too deep: a gentle current pushes back.
            float r = new Vector2(next.x, next.z).magnitude, limit = Tuning.PoolRadius * 1.1f;
            if (r > limit && _land.Inland(next) < 0f) next -= new Vector3(next.x, 0f, next.z).normalized * (r - limit) * Mathf.Min(1f, dt * 4f);
            transform.position = _land.Surface(TideLand.Contain(next, 60f));
            InWater = _land.IsWater(next);
        }

        void UpdateVitals(float dt)
        {
            var t = Tuning;
            Basking = 0f;
            if (_life.Has(Knack.Bask) && InWater && _land.InSunbeam(transform.position, out float light)) Basking = light;

            if (!InWater) _vigor -= t.Drying * dt;
            else if (_life.Form.CanWalk) _vigor += t.Soaking * dt;
            else _vigor += t.Regeneration * dt;
            _vigor += Basking * t.BaskMending * dt;
            if (DevSettings.God) _vigor = 1f;
            _vigor = Mathf.Min(1f, _vigor);
            if (_vigor <= 0f) Die();
        }

        void Pose(float dt, float pace)
        {
            _shownSize = Mathf.Lerp(_shownSize, Size, 1f - Mathf.Exp(-dt * 6f));
            _bob += dt * 2.2f;
            float hover = InWater ? _shownSize * (0.18f + Mathf.Sin(_bob) * 0.04f) : 0f;
            _holder.localPosition = Vector3.up * (_shownSize * _body.Stance + hover);
            _holder.localScale = Vector3.one * _shownSize;
            _marker.localPosition = Vector3.up * _shownSize * 0.03f;
            _marker.localScale = Vector3.one * _shownSize * 0.75f;

            // Lean into turns and tip with the slope of the ground.
            var slope = _land.Gradient(transform.position, Mathf.Max(0.5f, _shownSize));
            var fwd = Forward;
            float pitch = -Mathf.Atan(Vector3.Dot(slope, fwd)) * Mathf.Rad2Deg * (InWater ? 0.3f : 0.8f);
            _holder.localRotation = Quaternion.Euler(pitch, _heading, 0f);
            _body.Animate(dt, _dash > 0f ? 1f : pace);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
