using System.Collections.Generic;
using Core;
using Groundwork.Motion;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// A creature built from a <see cref="LifeForm"/>'s body plan, one body length long, facing +Z: a chain
    /// of segments that sways as it swims, with beating cilia, rowing legs, spines, antennae, claws, a tail
    /// fan and eyes. The owner scales it to its size and tells it how hard it is moving.
    /// </summary>
    public sealed class FormBody : MonoBehaviour
    {
        sealed class Swing
        {
            public Transform Pivot;
            public Quaternion Rest;
            public Vector3 Axis;
            public float Phase, Amplitude, Rate;
            public bool Stroke;
        }

        readonly List<Transform> _segments = new List<Transform>();
        readonly List<Transform> _shells = new List<Transform>();
        readonly List<Vector3> _shellScales = new List<Vector3>();
        readonly List<Swing> _swings = new List<Swing>();
        readonly List<Paint> _paints = new List<Paint>();
        readonly List<(Transform pivot, Quaternion rest, float side, Transform upper, Transform lower)> _claws = new List<(Transform, Quaternion, float, Transform, Transform)>();
        LifeForm _form;
        float _segmentLength, _t, _snap, _flash, _shownFlash, _pace;
        Spring _punch;

        public LifeForm Form => _form;

        public static FormBody Create(Transform parent, LifeForm form, Color body, Color accent)
        {
            var go = new GameObject(form.Title);
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<FormBody>();
            b._form = form;
            b.Build(body, accent);
            return b;
        }

        public static FormBody Create(Transform parent, LifeForm form) => Create(parent, form, form.Body, form.Accent);

        /// <summary>How tall the body stands off the ground, in body lengths, legs included.</summary>
        public float Stance => _form.Height * 0.5f + (_form.LegPairs > 0 ? _form.LegLength * 0.55f : 0.08f);

        public void Punch(float amount) => _punch.Velocity += amount * 6f;

        public void Flash(float amount) => _flash = Mathf.Max(_flash, amount);

        /// <summary>Lunges the claws forward and closes them.</summary>
        public void Snap() => _snap = 1f;

        /// <summary>Advances the swimming and walking cycles. pace is 0 at rest and 1 at top speed.</summary>
        public void Animate(float dt, float pace)
        {
            _pace = Mathf.Lerp(_pace, Mathf.Clamp01(pace), 1f - Mathf.Exp(-dt * 8f));
            _t += dt * (0.6f + _pace * 2.2f);
            _snap = Mathf.MoveTowards(_snap, 0f, dt * 3.5f);
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 5f);
            _punch.Update(0f, 220f, 12f, dt);

            PoseSegments();
            foreach (var s in _swings)
            {
                float amp = s.Stroke ? s.Amplitude * (0.25f + _pace) : s.Amplitude;
                s.Pivot.localRotation = Quaternion.AngleAxis(Mathf.Sin(_t * s.Rate + s.Phase) * amp, s.Axis) * s.Rest;
            }
            foreach (var c in _claws)
            {
                float reach = Ease.OutCubic(_snap);
                c.pivot.localRotation = Quaternion.AngleAxis(-c.side * 32f * reach, Vector3.up) * c.rest;
                float open = 22f * (1f - reach) + 4f;
                c.upper.localRotation = Quaternion.Euler(0f, 0f, -open);
                c.lower.localRotation = Quaternion.Euler(0f, 0f, open);
            }
            if (_form.Segments == 1 && _shells.Count > 0)
            {
                float w = 1f + Mathf.Sin(_t * 5f) * 0.05f;
                _shells[0].localScale = Vector3.Scale(_shellScales[0], new Vector3(w, 1f, 2f - w));
            }
            transform.localScale = Vector3.one * (1f + Mathf.Clamp(_punch.Value, -0.4f, 0.6f));

            if (!Mathf.Approximately(_flash, _shownFlash))
            {
                _shownFlash = _flash;
                foreach (var p in _paints) p.Flash(_flash);
            }
        }

        void PoseSegments()
        {
            float heading = 0f;
            Vector3 joint = new Vector3(0f, 0f, 0.5f);
            for (int i = 0; i < _segments.Count; i++)
            {
                if (i > 0) heading += Mathf.Sin(_t * 6f - i * 0.9f) * _form.Undulation * (0.3f + _pace);
                var dir = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
                var centre = joint - dir * _segmentLength * 0.5f;
                _segments[i].localPosition = centre;
                _segments[i].localRotation = Quaternion.Euler(0f, heading, 0f);
                joint -= dir * _segmentLength;
            }
        }

        // ---- Building ----------------------------------------------------------------------------

        void Build(Color body, Color accent)
        {
            int n = Mathf.Max(1, _form.Segments);
            _segmentLength = 1f / n;
            for (int i = 0; i < n; i++)
            {
                float k = n == 1 ? 0f : i / (float)(n - 1);
                float w = _form.Width * Mathf.Lerp(1f, 1f - _form.Taper, k) * (i == 0 && n > 2 ? 0.92f : 1f);
                float h = _form.Height * Mathf.Lerp(1f, 1f - _form.Taper * 0.7f, k);
                var seg = new GameObject("Segment" + i).transform;
                seg.SetParent(transform, false);
                var (shell, paint) = Sculpt.Make("Shell", seg, Mesh3D.Ball(), Materials.Creature, Shade(body, 1f - k * 0.12f), true);
                var scale = new Vector3(w * 0.5f, h * 0.5f, n == 1 ? 0.5f : _segmentLength * 0.68f);
                shell.transform.localScale = scale;
                _segments.Add(seg);
                _shells.Add(shell.transform);
                _shellScales.Add(scale);
                _paints.Add(paint);
            }
            PoseSegments();

            AddCilia(accent);
            AddSpines(accent);
            AddLegs(accent);
            AddAntennae(accent);
            AddClaws(accent);
            AddTailFan(accent);
            AddEyes();
            AddGlow();
        }

        float WidthAt(int i) => _shellScales[i].x * 2f;
        float HeightAt(int i) => _shellScales[i].y * 2f;

        void AddCilia(Color accent)
        {
            int count = _form.Cilia;
            for (int k = 0; k < count; k++)
            {
                float a = k / (float)count * Mathf.PI * 2f;
                var rim = new Vector3(Mathf.Cos(a) * WidthAt(0) * 0.48f, 0f, Mathf.Sin(a) * (_form.Segments == 1 ? 0.48f : _segmentLength * 0.6f));
                var dir = new Vector3(rim.x, 0.08f, rim.z).normalized;
                var tangent = Vector3.Cross(Vector3.up, dir).normalized;
                var pivot = Limb("Cilium", _segments[0], rim, dir, 0.26f, 0.035f, accent);
                _swings.Add(new Swing { Pivot = pivot, Rest = pivot.localRotation, Axis = tangent, Phase = k * 1.3f, Amplitude = 28f, Rate = 9f });
            }
        }

        void AddSpines(Color accent)
        {
            int count = _form.Spines;
            for (int k = 0; k < count; k++)
            {
                Transform seg;
                Vector3 at, dir;
                if (_form.Segments == 1)
                {
                    float a = (k + 0.5f) / count * Mathf.PI * 2f;
                    dir = new Vector3(Mathf.Cos(a), 0.12f, Mathf.Sin(a)).normalized;
                    at = new Vector3(dir.x * WidthAt(0) * 0.42f, 0f, dir.z * 0.42f);
                    seg = _segments[0];
                }
                else
                {
                    int i = Mathf.Min(_segments.Count - 1, k * _segments.Count / count);
                    seg = _segments[i];
                    float side = k % 2 == 0 ? 1f : -1f;
                    dir = new Vector3(side * 0.5f, 1f, -0.6f).normalized;
                    at = new Vector3(side * WidthAt(i) * 0.2f, HeightAt(i) * 0.4f, 0f);
                }
                var pivot = Cone("Spine", seg, at, dir, _form.SpineLength, 0.07f, accent);
                _swings.Add(new Swing { Pivot = pivot, Rest = pivot.localRotation, Axis = Vector3.up, Phase = k, Amplitude = 3f, Rate = 2f });
            }
        }

        void AddLegs(Color accent)
        {
            int pairs = _form.LegPairs;
            int n = _segments.Count;
            for (int j = 0; j < pairs; j++)
            {
                float along = (j + 0.5f) / pairs;
                int i = n == 1 ? 0 : Mathf.Min(n - 1, Mathf.FloorToInt(along * n * 0.8f));
                float z = n == 1 ? Mathf.Lerp(0.25f, -0.25f, along) : 0f;
                for (int s = -1; s <= 1; s += 2)
                {
                    var at = new Vector3(s * WidthAt(i) * 0.3f, -HeightAt(i) * 0.25f, z);
                    var dir = new Vector3(s * 1f, -1.1f, 0.15f).normalized;
                    var pivot = Limb("Leg", _segments[i], at, dir, _form.LegLength, 0.06f, accent);
                    _swings.Add(new Swing
                    {
                        Pivot = pivot, Rest = pivot.localRotation, Axis = Vector3.up, Stroke = true,
                        Phase = j * 0.9f + (s > 0 ? Mathf.PI : 0f), Amplitude = 30f, Rate = 7f,
                    });
                }
            }
        }

        void AddAntennae(Color accent)
        {
            if (_form.AntennaLength <= 0f) return;
            for (int s = -1; s <= 1; s += 2)
            {
                var at = new Vector3(s * WidthAt(0) * 0.15f, HeightAt(0) * 0.2f, _segmentLength * 0.35f);
                var dir = new Vector3(s * 0.35f, 0.22f, 1f).normalized;
                var pivot = Limb("Antenna", _segments[0], at, dir, _form.AntennaLength, 0.025f, accent);
                _swings.Add(new Swing { Pivot = pivot, Rest = pivot.localRotation, Axis = Vector3.up, Phase = s, Amplitude = 9f, Rate = 2.5f });
            }
        }

        void AddClaws(Color accent)
        {
            if (!_form.Claws) return;
            for (int s = -1; s <= 1; s += 2)
            {
                var at = new Vector3(s * WidthAt(0) * 0.35f, -HeightAt(0) * 0.1f, _segmentLength * 0.3f);
                var dir = new Vector3(s * 0.6f, -0.05f, 1f).normalized;
                var pivot = Limb("Claw", _segments[0], at, dir, 0.3f, 0.08f, accent);
                var hand = new GameObject("Hand").transform;
                hand.SetParent(pivot, false);
                hand.localPosition = Vector3.up * 0.3f;
                var upper = Cone("Finger", hand, Vector3.zero, Vector3.up, 0.22f, 0.14f, accent);
                var lower = Cone("Finger", hand, Vector3.zero, Vector3.up, 0.18f, 0.11f, accent);
                _claws.Add((pivot, pivot.localRotation, s, upper, lower));
            }
        }

        void AddTailFan(Color accent)
        {
            if (!_form.TailFan) return;
            var tail = _segments[_segments.Count - 1];
            var holder = new GameObject("Fan").transform;
            holder.SetParent(tail, false);
            holder.localPosition = new Vector3(0f, 0f, -_segmentLength * 0.4f);
            holder.localScale = new Vector3(1f, 0.3f, 1f);
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.Lerp(-42f, 42f, k / 4f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a));
                var pivot = Cone("Fin", holder, Vector3.zero, dir, 0.26f, 0.16f, accent);
                _swings.Add(new Swing { Pivot = pivot, Rest = pivot.localRotation, Axis = Vector3.right, Phase = k * 0.4f, Amplitude = 6f, Rate = 6f, Stroke = true });
            }
        }

        void AddEyes()
        {
            if (!_form.Eyes) return;
            var dark = new Color(0.06f, 0.07f, 0.09f);
            float front = _form.Segments == 1 ? 0.36f : _segmentLength * 0.3f;
            for (int s = -1; s <= 1; s += 2)
            {
                Transform host = _segments[0];
                var at = new Vector3(s * WidthAt(0) * 0.3f, HeightAt(0) * 0.25f, front);
                if (_form.EyeStalks)
                {
                    var stalk = Limb("Stalk", host, at, new Vector3(s * 0.4f, 1f, 0.4f).normalized, 0.16f, 0.04f, Shade(_form.Accent, 0.8f));
                    var end = new GameObject("Tip").transform;
                    end.SetParent(stalk, false);
                    end.localPosition = Vector3.up * 0.16f;
                    host = end;
                    at = Vector3.zero;
                }
                var (eye, paint) = Sculpt.Make("Eye", host, Mesh3D.Ball(), Materials.Creature, dark);
                eye.transform.localPosition = at;
                eye.transform.localScale = Vector3.one * 0.065f;
                paint.Glow(new Color(0.05f, 0.06f, 0.07f));
                _paints.Add(paint);
            }
        }

        void AddGlow()
        {
            if (_form.Glow.maxColorComponent < 0.02f) return;
            for (int i = 0; i < _segments.Count; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                var (spot, paint) = Sculpt.Make("Light", _segments[i], Mesh3D.Ball(), Materials.Creature, _form.Glow);
                spot.transform.localPosition = new Vector3(s * WidthAt(i) * 0.44f, -HeightAt(i) * 0.1f, 0f);
                spot.transform.localScale = Vector3.one * 0.045f;
                paint.Glow(_form.Glow * 1.6f);
                _paints.Add(paint);
            }
        }

        /// <summary>A limb from a point in a direction. Returns its pivot, which can be swung.</summary>
        Transform Limb(string name, Transform parent, Vector3 at, Vector3 dir, float length, float thickness, Color colour) =>
            Part(name, parent, at, dir, Mesh3D.Limb(), new Vector3(thickness * 2f, length, thickness * 2f), colour);

        Transform Cone(string name, Transform parent, Vector3 at, Vector3 dir, float length, float width, Color colour) =>
            Part(name, parent, at, dir, Mesh3D.Cone(), new Vector3(width, length, width), colour);

        Transform Part(string name, Transform parent, Vector3 at, Vector3 dir, Mesh mesh, Vector3 scale, Color colour)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = at;
            pivot.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
            var (shape, paint) = Sculpt.Make("Shape", pivot, mesh, Materials.Creature, colour);
            shape.transform.localScale = scale;
            _paints.Add(paint);
            return pivot;
        }

        static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }
}
